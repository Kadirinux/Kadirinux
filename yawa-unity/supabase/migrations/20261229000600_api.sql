-- Yawa çevrimiçi pazarı, 6/6: oyunun çağırabildiği kapılar, izinler, başlangıç verisi ve zamanlama.
-- Her kapı oyuncuyu yalnızca oturumundan (auth.uid) tanır; kimlik hiçbir zaman parametre değildir.
-- jit kapalı: sorguyu makine koduna derlemek 6 ms'lik görüntüyü 1,3 saniyeye çıkarıyordu.

create function yawa.my_trader() returns uuid
language sql stable as $$
    select id from yawa.traders where user_id = auth.uid();
$$;

create function public.yawa_register(p_name text) returns jsonb
language plpgsql security definer set search_path = '' set jit = off as $$
declare
    v_user uuid := auth.uid();
begin
    -- Silinmiş hesabın oturumu süresi dolana dek geçerli görünür.
    if v_user is null or not exists (select 1 from auth.users where id = v_user) then
        return jsonb_build_object('ok', false, 'error', 'NotSignedIn');
    end if;
    perform yawa.lock_market();
    if yawa.my_trader() is null then
        perform yawa.add_trader(v_user, null, p_name);
        perform yawa.refresh_scores(yawa.my_trader());
    end if;
    return jsonb_build_object('ok', true, 'id', yawa.my_trader());
exception when sqlstate 'YW001' then
    return jsonb_build_object('ok', false, 'error', sqlerrm);
end;
$$;

create function public.yawa_command(p_request_id uuid, p_command text, p_args jsonb default '{}') returns jsonb
language plpgsql security definer set search_path = '' set jit = off as $$
declare
    v_trader uuid := yawa.my_trader();
    v_result jsonb;
begin
    if v_trader is null then
        return jsonb_build_object('ok', false, 'error', 'NotSignedIn');
    end if;
    if p_request_id is null then
        return jsonb_build_object('ok', false, 'error', 'InvalidRequest');
    end if;

    perform yawa.lock_market();
    select result into v_result from yawa.command_log where trader_id = v_trader and request_id = p_request_id;
    if found then
        return v_result;
    end if;
    if (select count(*) from yawa.command_log
        where trader_id = v_trader and created_at > clock_timestamp() - interval '1 minute') >= yawa.setting('max_commands_per_minute') then
        return jsonb_build_object('ok', false, 'error', 'TooFast');
    end if;

    v_result := yawa.execute_command(v_trader, p_command, p_args);
    insert into yawa.command_log (trader_id, request_id, result) values (v_trader, p_request_id, v_result);
    return v_result;
end;
$$;

-- Ekranın ihtiyacı olan her şey tek istekte. Başkalarının bakiyesi ve deposu yer almaz.
create function public.yawa_snapshot(p_after_event bigint default null) returns jsonb
language plpgsql stable security definer set search_path = '' set jit = off as $$
declare
    v_me     uuid := yawa.my_trader();
    v_trader yawa.traders;
    v_world  yawa.world;
    v_events jsonb;
    v_traders int := yawa.count_active_traders();
    v_shown  uuid[];
begin
    if auth.uid() is null then
        return jsonb_build_object('ok', false, 'error', 'NotSignedIn');
    end if;
    if v_me is null then
        return jsonb_build_object('ok', true, 'registered', false);
    end if;
    select * into v_trader from yawa.traders where id = v_me;
    select * into v_world from yawa.world;

    select jsonb_agg(jsonb_build_object('id', e.id, 'type', e.type, 'productId', e.product_id, 'quantity', e.quantity,
        'amount', e.amount, 'profit', e.profit, 'traderId', e.counterparty_id, 'traderName', t.name, 'note', e.note) order by e.id)
    into v_events
    from (
        (select * from yawa.events where trader_id = v_me and id > p_after_event order by id limit 100)
        union all
        (select * from yawa.events where trader_id is null and id > p_after_event order by id limit 100)
        order by id limit 100
    ) e left join yawa.traders t on t.id = e.counterparty_id;

    -- Ürün başına en ucuz 20 ilan, oyuncunun kendi ilanları ve teklif verdiği ilanlar.
    select coalesce(array_agg(l.id), '{}') into v_shown
    from yawa.products p
    cross join lateral (
        (select id from yawa.listings where product_id = p.id and seller_id <> v_me order by unit_price, id limit 20)
        union
        (select id from yawa.listings where product_id = p.id and seller_id = v_me)
        union
        (select x.id from yawa.listings x join yawa.offers o on o.listing_id = x.id where x.product_id = p.id and o.buyer_id = v_me)
    ) l;

    return jsonb_build_object(
        'ok', true,
        'registered', true,
        'needsCheckIn', v_trader.last_day is distinct from yawa.today(),
        'me', jsonb_build_object('id', v_me, 'name', v_trader.name, 'balance', v_trader.balance,
            'totalAssets', v_trader.season_score,
            'rank', (select count(*) + 1 from yawa.traders
                where season_score > v_trader.season_score or (season_score = v_trader.season_score and id < v_me)),
            'isNew', yawa.is_new_trader(v_me)),
        -- Tohum JSON sayısına sığmaz, metin olarak gider.
        'sideGame', jsonb_build_object('seed', v_trader.side_game_seed::text, 'remaining', yawa.side_game_left(v_me),
            'limit', yawa.side_game_limit(v_me)),
        'season', jsonb_build_object('number', v_world.season,
            'hoursPassed', extract(epoch from yawa.clock() - v_world.season_starts) / 3600,
            'hoursTotal', extract(epoch from v_world.season_ends - v_world.season_starts) / 3600,
            'isShowcaseOpen', yawa.showcase_open()),
        'settings', (select jsonb_object_agg(key, value) from yawa.settings where key in (
            'listing_fee_rate', 'min_listing_fee', 'min_listing_price_ratio', 'max_listing_price_ratio', 'min_offer_ratio',
            'always_buy_price_ratio', 'never_buy_price_ratio', 'new_trader_min_ratio', 'new_trader_max_ratio',
            'brand_required_balance', 'brand_fee', 'min_brand_price', 'max_brand_price')),
        'products', (select jsonb_agg(jsonb_build_object('id', p.id, 'name', p.name, 'category', p.category,
                'iconKey', p.icon_key, 'price', p.current_price, 'supplyPrice', s.unit_price, 'supplyLeft', s.remaining,
                'marketSupply', (select coalesce(sum(quantity), 0) from yawa.listings where product_id = p.id),
                'dailyDemand', round(yawa.daily_demand(p, v_traders)),
                'history', (select jsonb_agg(h.price order by h.recorded_at) from (
                    select price, recorded_at from yawa.price_history
                    where product_id = p.id order by recorded_at desc limit 48) h)) order by p.sort_order)
            from yawa.products p left join lateral yawa.supply_offer(v_me, p) s on true
            -- Marka sayısı büyüyebilir: oyuncunun işine yarayanlar ve satışta olanlar gelir.
            where p.category <> 'brand' or p.creator_id = v_me
                or exists (select 1 from yawa.inventory where trader_id = v_me and product_id = p.id)
                or exists (select 1 from yawa.listings where product_id = p.id)),
        'listings', (select coalesce(jsonb_agg(jsonb_build_object('id', l.id, 'productId', l.product_id, 'sellerId', l.seller_id,
                'sellerName', t.name, 'quantity', l.quantity, 'unitPrice', l.unit_price) order by l.unit_price, l.id), '[]')
            from yawa.listings l join yawa.traders t on t.id = l.seller_id where l.id = any (v_shown)),
        'comments', (select coalesce(jsonb_agg(jsonb_build_object('id', c.id, 'listingId', c.listing_id, 'authorId', c.author_id,
                'authorName', t.name, 'text', c.body, 'replyToId', c.reply_to) order by c.created_at, c.id), '[]')
            from (
                select * from yawa.comments
                where listing_id = any (v_shown) and not is_hidden and not exists (select 1 from yawa.blocks
                    where (blocker_id, blocked_id) in ((v_me, author_id), (author_id, v_me)))
                order by created_at desc limit 300
            ) c join yawa.traders t on t.id = c.author_id),
        'inventory', (select coalesce(jsonb_agg(jsonb_build_object('productId', product_id, 'quantity', quantity,
                'averageCost', round(average_cost, 2)) order by product_id), '[]')
            from yawa.inventory where trader_id = v_me),
        'orders', (select coalesce(jsonb_agg(jsonb_build_object('id', id, 'productId', product_id, 'quantity', quantity,
                'reward', reward, 'isCompleted', is_completed) order by reward, id), '[]')
            from yawa.orders where trader_id = v_me and day = yawa.today()),
        'offers', (select coalesce(jsonb_agg(jsonb_build_object('id', o.id, 'listingId', o.listing_id, 'productId', l.product_id,
                'buyerName', buyer.name, 'sellerName', seller.name, 'quantity', o.quantity, 'unitPrice', o.unit_price,
                'isMine', o.buyer_id = v_me, 'hoursLeft', greatest(0, ceil(yawa.setting('offer_lifetime_hours')
                    - extract(epoch from yawa.clock() - o.created_at) / 3600))) order by o.created_at, o.id), '[]')
            from yawa.offers o join yawa.listings l on l.id = o.listing_id
            join yawa.traders buyer on buyer.id = o.buyer_id
            join yawa.traders seller on seller.id = l.seller_id
            where v_me in (o.buyer_id, l.seller_id)),
        'traders', (select jsonb_agg(jsonb_build_object('id', t.id, 'name', t.name, 'totalAssets', t.season_score,
                'isFollowed', exists (select 1 from yawa.follows where follower_id = v_me and followed_id = t.id),
                'isFollower', exists (select 1 from yawa.follows where follower_id = t.id and followed_id = v_me),
                'isBlocked', exists (select 1 from yawa.blocks where blocker_id = v_me and blocked_id = t.id),
                'isBot', t.bot_name is not null) order by t.season_score desc, t.id)
            from yawa.traders t
            where t.id = v_me
                or t.id in (select id from yawa.traders order by season_score desc, id limit 20)
                or t.id in (select followed_id from yawa.follows where follower_id = v_me)
                or t.id in (select follower_id from yawa.follows where followed_id = v_me limit 50)
                or t.id in (select blocked_id from yawa.blocks where blocker_id = v_me limit 50)),
        'news', (select coalesce(jsonb_agg(jsonb_build_object('headline', headline, 'productId', product_id, 'kind', kind)
                order by created_at desc), '[]')
            from yawa.news where created_at > yawa.clock() - make_interval(hours => yawa.setting('news_duration_hours')::int)),
        'events', coalesce(v_events, '[]'),
        'lastEventId', coalesce((v_events -> -1 ->> 'id')::bigint, p_after_event, (select max(id) from yawa.events), 0));
end;
$$;

-- Hesabı ve bütün verisini siler. Markaları pazarda sahipsiz kalır, geçmiş sıralamada adı görünmez.
create function public.yawa_delete_account() returns jsonb
language plpgsql security definer set search_path = '' set jit = off as $$
begin
    if auth.uid() is null then
        return jsonb_build_object('ok', false, 'error', 'NotSignedIn');
    end if;
    perform yawa.lock_market();
    delete from auth.users where id = auth.uid();
    return jsonb_build_object('ok', true);
end;
$$;

-- Supabase yeni fonksiyonları kendiliğinden anon ve authenticated'a açabildiği için önce hepsi kapatılır.
revoke all on all functions in schema yawa from public;
revoke all on function public.yawa_register(text), public.yawa_command(uuid, text, jsonb), public.yawa_snapshot(bigint),
    public.yawa_delete_account() from public, anon, authenticated;
grant execute on function public.yawa_register(text), public.yawa_command(uuid, text, jsonb), public.yawa_snapshot(bigint),
    public.yawa_delete_account() to authenticated;

-- ---------------------------------------------------------------------------
-- Başlangıç verisi

-- EconomyConfig.cs'ten gelen sayılar
insert into yawa.settings (key, value) values
    ('tax_interval_days', 7),
    ('collectible_window_days', 3),
    ('starting_balance', 100),
    ('starter_apples', 5),
    ('starter_breads', 5),
    ('wholesale_price_ratio', 0.88),
    ('scarcity_quota_ratio', 0.5),
    ('listing_fee_rate', 0.02),
    ('min_listing_fee', 0.10),
    ('min_listing_price_ratio', 0.25),
    ('max_listing_price_ratio', 3),
    ('max_listings_per_trader', 12),
    ('max_quantity_per_command', 999),
    ('always_buy_price_ratio', 0.95),
    ('never_buy_price_ratio', 1.25),
    ('min_price_ratio', 0.5),
    ('max_price_ratio', 5),
    ('max_hourly_price_change', 0.15),
    ('pressure_strength', 0.02),
    ('fair_value_pull', 0.06),
    ('price_noise', 0.005),
    ('price_history_hours', 168),
    ('news_interval_hours', 12),
    ('news_duration_hours', 48),
    ('min_news_impact', 0.15),
    ('max_news_impact', 0.40),
    ('min_news_factor', 0.6),
    ('max_news_factor', 2),
    ('daily_order_count', 3),
    ('order_price_ratio', 1.25),
    ('order_size_of_net_worth', 0.15),
    ('min_order_value', 15),
    ('max_order_value', 1000),
    ('aid_net_worth_threshold', 25),
    ('min_offer_ratio', 0.5),
    ('offer_lifetime_hours', 24),
    ('max_open_offers_per_trader', 5),
    ('max_comment_length', 140),
    ('max_comments_per_listing', 3),
    ('side_game_daily_share', 0.03),
    ('min_side_game_daily', 3),
    ('max_side_game_daily', 60),
    ('side_game_plays_per_day', 3),
    ('brand_required_balance', 5000),
    ('brand_fee', 2000),
    ('royalty_rate', 0.05),
    ('min_brand_price', 20),
    ('max_brand_price', 500),
    ('brand_production_cost_ratio', 0.6),
    ('brand_daily_customer_budget', 600),
    ('max_brands_per_trader', 3),
    ('min_name_length', 2),
    ('max_name_length', 20),
    ('tax_rate', 0.01),
    ('tax_exemption', 1000),
    ('taxed_trader_count', 10);

-- Yalnızca çevrimiçi pazarın sayıları
insert into yawa.settings (key, value) values
    ('max_followed_traders', 200),
    ('max_comments_per_minute', 5),
    ('max_commands_per_minute', 60),
    ('reports_to_hide', 3),
    ('active_trader_days', 3),
    ('new_trader_days', 3),
    ('new_trader_min_ratio', 0.8),
    ('new_trader_max_ratio', 1.25),
    ('bot_fade_players', 50),
    ('bot_min_activity', 0.2),
    ('bot_min_listings', 20),
    ('bot_follow_chance', 0.1);

insert into yawa.products (id, name, name_key, category, base_price, current_price, daily_customers, daily_quota, icon_key)
select id, name, yawa.fold_name(name), category, price, price, customers, quota, id
from (values
    ('ekmek', 'Ekmek', 'basic', 2, 30, 40),
    ('elma', 'Elma', 'basic', 10, 12, 16),
    ('telefon', 'Telefon', 'basic', 100, 5, 7),
    ('bilgisayar', 'Bilgisayar', 'basic', 200, 3, 4),
    ('altin', 'Altın Külçe', 'basic', 500, 1.5, 2),
    ('araba', 'Araba', 'basic', 1000, 1, 2),
    ('elmas_kilic', 'Elmas Kılıç', 'collectible', 10000, 0, 0),
    ('altin_tac', 'Altın Taç', 'collectible', 15000, 0, 0),
    ('ejderha_yumurtasi', 'Ejderha Yumurtası', 'collectible', 25000, 0, 0)
) as p (id, name, category, price, customers, quota);

insert into yawa.news_templates (product_id, kind, headline) values
    ('ekmek', 'scarcity', 'Buğday tarlaları yandı, fırınlar un bulamıyor.'),
    ('ekmek', 'glut', 'Rekor buğday hasadı! Un çuvalları depoya sığmıyor.'),
    ('ekmek', 'demand_boom', 'Ekşi maya modası başladı, fırınlarda kuyruk var.'),
    ('ekmek', 'demand_drop', 'Herkes diyette, ekmek raflarda kalıyor.'),
    ('elma', 'scarcity', 'Don vurdu, elma bahçelerinde hasat yarıya indi.'),
    ('elma', 'glut', 'Dallar elmadan kırılıyor, kasalar dolup taştı.'),
    ('elma', 'demand_boom', 'Doktorlar günde bir elma öneriyor, satışlar uçtu.'),
    ('elma', 'demand_drop', 'Çocuklar armuda döndü, elmaya ilgi azaldı.'),
    ('telefon', 'scarcity', 'Ekran fabrikası durdu, telefon sevkiyatı gecikiyor.'),
    ('telefon', 'glut', 'Depolar telefon dolu, üreticiler stok eritiyor.'),
    ('telefon', 'demand_boom', 'Yeni telefon tanıtıldı, mağaza önünde sabahladılar.'),
    ('telefon', 'demand_drop', 'Bataryalar ısınıyor, alıcılar telefondan kaçıyor.'),
    ('bilgisayar', 'scarcity', 'Çip krizi büyüdü, bilgisayar üretimi yavaşladı.'),
    ('bilgisayar', 'glut', 'Çip bolluğu yaşanıyor, bilgisayar üretimi ikiye katlandı.'),
    ('bilgisayar', 'demand_boom', 'Okullar açılıyor, herkes bilgisayar peşinde.'),
    ('bilgisayar', 'demand_drop', 'Yeni model yolda, kimse eski bilgisayarı almıyor.'),
    ('altin', 'scarcity', 'Madenciler grevde, külçe altın bulunmuyor.'),
    ('altin', 'glut', 'Dev altın madeni bulundu, piyasaya külçe yağıyor.'),
    ('altin', 'demand_boom', 'Düğün sezonu açıldı, kuyumcular dolup taşıyor.'),
    ('altin', 'demand_drop', 'Yatırımcı borsaya koştu, altın gözden düştü.'),
    ('araba', 'scarcity', 'Limanda grev var, araba gemileri bekliyor.'),
    ('araba', 'glut', 'Fabrika hedefi aştı, bayiler araba dolu.'),
    ('araba', 'demand_boom', 'Taşıt kredisi ucuzladı, bayilere akın var.'),
    ('araba', 'demand_drop', 'Akaryakıt pahalandı, arabalar bayide kaldı.'),
    (null, 'neutral', 'Pazarda sakin bir gün, esnaf çay molasında.'),
    (null, 'neutral', 'Belediye pazarın tentelerini yeniledi.'),
    (null, 'neutral', 'Pazarın kedisi beş yavru doğurdu.');

insert into yawa.bots values
    ('Kaya', 0.15, 1.10, 0.50, 0.3, 0.10, 1, 60, 'Gözlük'),
    ('Yıldız', 0.25, 1.06, 0.60, 0.5, 0.60, 3, 150, 'Akıllı Saat'),
    ('Demir', 0.25, 1.03, 0.90, 0.2, 0.10, 2, 80, 'Kulaklık'),
    ('Akarsu', 0.35, 0.97, 0.70, 0.4, 0.05, 2, 20, 'Meyve Suyu'),
    ('Ateş', 0.30, 1.12, 1.00, 1.0, 0.20, 2, 300, 'Kaykay');

insert into yawa.world (season_starts, season_ends, last_tick, last_hour, last_news)
values (now(), yawa.next_season_end(now()), now(), now(), now() - interval '1 day');
insert into yawa.price_history select id, yawa.clock(), base_price from yawa.products;

-- İlk oyuncu boş pazara girmesin: botlar kurulumda birer kez uğrar.
select yawa.add_trader(null, name, name) from yawa.bots;
select yawa.bot_visit(id) from yawa.traders where bot_name is not null;

-- Zamanlama. Yerel testte pg_cron yoktur, tik elle çalıştırılır.
do $$
begin
    if exists (select 1 from pg_available_extensions where name = 'pg_cron') then
        create extension if not exists pg_cron;
        perform cron.schedule('yawa-pazar', '*/10 * * * *', 'select yawa.run_tick()');
    else
        raise notice 'pg_cron yok: yawa.run_tick() kendiliğinden çalışmaz.';
    end if;
end;
$$;
