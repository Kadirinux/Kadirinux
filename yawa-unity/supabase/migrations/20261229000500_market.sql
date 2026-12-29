-- Yawa çevrimiçi pazarı, 5/6: kendi kendine işleyen pazar. yawa.run_tick() 10 dakikada bir çalışır.

-- Sezon ay sonunda biter. Ayın bitmesine bir haftadan az varsa sonraki ayın sonu alınır.
create function yawa.next_season_end(p_from timestamptz) returns timestamptz
language sql stable as $$
    select case when month_end - p_from < interval '7 days' then
            (date_trunc('month', p_from at time zone 'Europe/Istanbul') + interval '2 months') at time zone 'Europe/Istanbul'
        else month_end end
    from (select (date_trunc('month', p_from at time zone 'Europe/Istanbul') + interval '1 month')
        at time zone 'Europe/Istanbul' as month_end) m;
$$;

create function yawa.chance(p_probability numeric) returns boolean
language sql volatile as $$
    select random() < p_probability;
$$;

create function yawa.serve_customers(p_hours numeric) returns void
language plpgsql as $$
declare
    v_product  yawa.products;
    v_listing  yawa.listings;
    v_traders  int := yawa.count_active_traders();
    v_expected numeric;
begin
    for v_product in select * from yawa.products where category <> 'collectible' order by sort_order loop
        v_expected := yawa.daily_demand(v_product, v_traders) * p_hours / 24;

        -- 2,3 müşteri beklentisi iki kesin müşteri ve %30 ihtimalle üçüncüsü demektir.
        for i in 1 .. floor(v_expected)::int + yawa.chance(v_expected - floor(v_expected))::int loop
            -- Müşteri rastgele iki satıcıya bakıp ucuzunu seçer. Yalnızca en ucuz ilan satsaydı tek
            -- tüccar bütün pazarı kapardı; satıcı üzerinden seçmek de ilanı bölerek pay artırmayı önler.
            select * into v_listing from (
                select * from (
                    select distinct on (seller_id) * from yawa.listings
                    where product_id = v_product.id order by seller_id, unit_price, id
                ) cheapest order by random() limit 2
            ) seen order by unit_price limit 1;

            if v_listing.id is null then
                -- Boş tezgâh da taleptir: fiyat yükselir ve biri mal getirmeye değer bulur.
                update yawa.products set recent_demand = recent_demand + 1 where id = v_product.id;
            elsif yawa.chance((yawa.setting('never_buy_price_ratio') - v_listing.unit_price / v_product.current_price)
                    / (yawa.setting('never_buy_price_ratio') - yawa.setting('always_buy_price_ratio'))) then
                perform yawa.settle_sale(v_listing, 1, v_listing.unit_price, null);
            end if;
        end loop;
    end loop;
end;
$$;

-- Arz-talep fiyatı: talep arzı geçerse yükselir, arz geçerse düşer. Ayrıca haberlerle değişen gerçek
-- değere yavaşça çekilir; yoksa fiyat alt ya da üst sınıra yapışıp kalırdı.
create function yawa.update_prices() returns void
language plpgsql as $$
begin
    update yawa.products p
    set current_price = round(least(p.base_price * yawa.setting('max_price_ratio'),
            greatest(p.base_price * yawa.setting('min_price_ratio'), p.current_price * (1 + c.change))), 2),
        recent_supply = round(p.recent_supply * 0.5, 4),
        recent_demand = round(p.recent_demand * 0.5, 4)
    from (
        select id, least(yawa.setting('max_hourly_price_change'), greatest(-yawa.setting('max_hourly_price_change'),
            yawa.setting('pressure_strength') * (recent_demand - recent_supply) / (recent_demand + recent_supply + 1)
            + yawa.setting('fair_value_pull') * (base_price * yawa.news_factor(id) / current_price - 1)
            + yawa.setting('price_noise') * (random() * 2 - 1)::numeric)) as change
        from yawa.products where category <> 'collectible'
    ) c
    where c.id = p.id;

    -- Koleksiyonun fiyatı değişmez ama grafiği boş kalmasın diye o da yazılır.
    insert into yawa.price_history (product_id, recorded_at, price)
    select id, yawa.clock(), current_price from yawa.products
    on conflict do nothing;
end;
$$;

create function yawa.publish_news() returns void
language plpgsql as $$
declare
    v_template yawa.news_templates;
    v_min      numeric := yawa.setting('min_news_impact');
begin
    select * into v_template from yawa.news_templates order by random() limit 1;
    if not found then
        return;
    end if;
    insert into yawa.news (headline, product_id, kind, impact, created_at)
    values (v_template.headline, v_template.product_id, v_template.kind,
        case v_template.kind when 'neutral' then 0
            else round(v_min + random()::numeric * (yawa.setting('max_news_impact') - v_min), 2) end, yawa.clock());
    perform yawa.emit(null, 'NewsPublished', v_template.product_id, p_note => v_template.headline);
end;
$$;

-- En zengin tüccarlardan, muafiyetin üstündeki varlığın %1'i.
create function yawa.collect_tax() returns void
language plpgsql as $$
declare
    v_trader yawa.traders;
    v_tax    numeric;
begin
    for v_trader in
        select * from yawa.traders order by season_score desc, id limit yawa.setting('taxed_trader_count')::int
    loop
        v_tax := least(v_trader.balance,
            round(greatest(0, v_trader.season_score - yawa.setting('tax_exemption')) * yawa.setting('tax_rate'), 2));
        if v_tax > 0 then
            perform yawa.move_money(v_trader.id, 'tax', -v_tax);
            perform yawa.emit(v_trader.id, 'TaxPaid', p_amount => v_tax);
        end if;
    end loop;
end;
$$;

-- Sonuçları kaydeder ve pazarı baştan kurar. Koleksiyon, marka ve takipler kalır.
create function yawa.finish_season() returns void
language plpgsql as $$
declare
    v_trader uuid;
    v_season int;
begin
    select season into v_season from yawa.world;
    perform yawa.refresh_scores();
    insert into yawa.season_results (season, rank, trader_id, score)
    select v_season, row_number() over (order by season_score desc, id), id, season_score from yawa.traders;

    insert into yawa.events (trader_id, type, quantity, amount, note, created_at)
    select r.trader_id, 'SeasonEnded', r.rank, r.score, v_season::text, yawa.clock()
    from yawa.season_results r join yawa.traders t on t.id = r.trader_id and t.bot_name is null
    where r.season = v_season;

    perform yawa.add_stock(l.seller_id, l.product_id, l.quantity, l.unit_cost)
    from yawa.listings l join yawa.products p on p.id = l.product_id where p.category = 'collectible';
    -- Teklifler ve yorumlar ilanla birlikte silinir.
    delete from yawa.listings;
    delete from yawa.orders;
    delete from yawa.quota_usage;
    delete from yawa.news;
    delete from yawa.price_history;
    delete from yawa.inventory i using yawa.products p where p.id = i.product_id and p.category <> 'collectible';
    update yawa.products set current_price = base_price, recent_supply = 0, recent_demand = 0;
    insert into yawa.price_history select id, yawa.clock(), base_price from yawa.products;

    update yawa.world
    set season = season + 1, season_starts = yawa.clock(), season_ends = yawa.next_season_end(yawa.clock()), tax_rounds = 0;

    -- Defter sezonluktur: bakiye sıfırlanır, yeni sezonun ilk satırı başlangıç parasıdır.
    delete from yawa.ledger where season < v_season;
    update yawa.traders set balance = 0, last_day = null;
    for v_trader in select id from yawa.traders loop
        perform yawa.move_money(v_trader, 'starting_grant', yawa.setting('starting_balance'));
        perform yawa.give_starter_goods(v_trader);
    end loop;
    perform yawa.refresh_scores();
end;
$$;

create function yawa.expire_offers() returns void
language plpgsql as $$
declare
    v_offer yawa.offers;
begin
    for v_offer in
        select * from yawa.offers
        where created_at < yawa.clock() - make_interval(hours => yawa.setting('offer_lifetime_hours')::int)
    loop
        perform yawa.close_offer(v_offer, 'OfferClosed');
    end loop;
end;
$$;

create function yawa.prune() returns void
language sql as $$
    delete from yawa.price_history where recorded_at < yawa.clock() - make_interval(hours => yawa.setting('price_history_hours')::int);
    delete from yawa.news where created_at < yawa.clock() - interval '7 days';
    delete from yawa.events where created_at < yawa.clock() - interval '14 days';
    delete from yawa.orders where day < yawa.today() - 1;
    delete from yawa.quota_usage where day < yawa.today() - 1;
    delete from yawa.side_game_days where day < yawa.today() - 1;
    delete from yawa.command_log where created_at < clock_timestamp() - interval '2 days';
    delete from yawa.bot_errors where created_at < clock_timestamp() - interval '14 days';
$$;

-- ---------------------------------------------------------------------------
-- Botlar. Oyuncularla aynı komutları kullanır, hile yapmazlar (BotTrader.cs'in karşılığı).

-- Botun razı olacağı en düşük fiyat. Beklemiş ilanda daha yumuşaktır; zararına satmaz.
create function yawa.bot_lowest_price(p_listing yawa.listings) returns numeric
language sql stable as $$
    select least(p_listing.unit_price, ceil(100 * greatest(p_listing.unit_cost + p_listing.unit_fee, current_price
        * case when p_listing.created_at < yawa.clock() - interval '8 hours' then 0.89 else 0.94 end)) / 100)
    from yawa.products where id = p_listing.product_id;
$$;

-- Her tikte yapılır: teklif ya da soru bekleyen oyuncu botun bir sonraki uğrayışını beklemez.
create function yawa.bots_answer() returns void
language plpgsql as $$
declare
    v_row    record;
    v_lowest numeric;
begin
    for v_row in
        select o.id, o.unit_price, l as listing from yawa.offers o
        join yawa.listings l on l.id = o.listing_id
        join yawa.traders t on t.id = l.seller_id and t.bot_name is not null
        order by o.unit_price desc
    loop
        -- Önceki kabul bu ilanı bitirmiş olabilir; o zaman komut zararsızca reddedilir.
        perform yawa.execute_command((v_row.listing).seller_id, 'answer_offer', jsonb_build_object('offerId', v_row.id,
            'accept', v_row.unit_price >= yawa.bot_lowest_price(v_row.listing)));
    end loop;

    -- Yanıt işe yarar bilgi taşır: botun gerçekten kabul edeceği fiyat.
    for v_row in
        select c.id, l as listing from yawa.comments c
        join yawa.listings l on l.id = c.listing_id and l.seller_id <> c.author_id
        join yawa.traders t on t.id = l.seller_id and t.bot_name is not null
        where not c.is_hidden and not exists (select 1 from yawa.comments r where r.reply_to = c.id)
    loop
        v_lowest := yawa.bot_lowest_price(v_row.listing);
        perform yawa.execute_command((v_row.listing).seller_id, 'comment', jsonb_build_object('listingId', (v_row.listing).id,
            'replyToId', v_row.id, 'text', case when v_lowest < (v_row.listing).unit_price
                then 'Son fiyatım ' || replace(trim_scale(v_lowest)::text, '.', ',') || ' Yawa.'
                else 'Bu fiyattan aşağı inemem.' end));
    end loop;
end;
$$;

-- Uğrayışın sonunda üç ayrı tüccarın tezgâhına bakar; teklif verir, fikrini yazar, beğendiğini takip eder.
create function yawa.bot_mingle(p_bot uuid, p_spend_ratio numeric) returns void
language plpgsql as $$
declare
    v_look    record;
    v_price   numeric;
    v_budget  numeric;
    v_ratio   numeric;
begin
    for v_look in
        select * from (
            select distinct on (l.seller_id) l.id, l.seller_id, l.quantity, l.unit_price, p.current_price, p.daily_customers,
                t.bot_name is null as is_player,
                exists (select 1 from yawa.follows where follower_id = p_bot and followed_id = l.seller_id) as is_followed
            from yawa.listings l
            join yawa.products p on p.id = l.product_id and p.category <> 'collectible'
            join yawa.traders t on t.id = l.seller_id
            where l.seller_id <> p_bot
            order by l.seller_id, random()
        ) shelves order by random() limit 3
    loop
        v_ratio := v_look.unit_price / v_look.current_price;
        -- Takip ettiği tüccara daha sık teklif verir; takipçi kazanmanın karşılığı budur.
        if v_ratio <= 1.3 and yawa.chance(case when v_look.is_followed then 0.6 else 0.3 end) then
            v_price := round(v_look.current_price * (0.88 + 0.10 * random())::numeric, 2);
            select balance * p_spend_ratio into v_budget from yawa.traders where id = p_bot;
            if v_price > 0 and v_budget >= v_price then
                -- İlan zaten daha ucuzsa ya da teklif bekliyorsa komut reddedilir.
                perform yawa.execute_command(p_bot, 'make_offer', jsonb_build_object('listingId', v_look.id, 'unitPrice', v_price,
                    'quantity', least(v_look.quantity, floor(v_budget / v_price), greatest(1, ceil(v_look.daily_customers / 2)))::int));
            end if;
        end if;

        if yawa.chance(0.2) and not exists (select 1 from yawa.comments where listing_id = v_look.id and author_id = p_bot) then
            perform yawa.execute_command(p_bot, 'comment', jsonb_build_object('listingId', v_look.id, 'text',
                case when v_ratio >= 1.12 then 'Biraz pahalı. Fiyatı indirirsen alırım.'
                    when v_ratio <= 0.98 then 'Bu fiyata çok gitmez, kaçar.'
                    else 'Fiyatı makul görünüyor.' end));
        end if;

        if v_look.is_player and v_ratio <= 1 and yawa.chance(yawa.setting('bot_follow_chance')) then
            perform yawa.execute_command(p_bot, 'follow', jsonb_build_object('traderId', v_look.seller_id, 'on', true));
        end if;
    end loop;
end;
$$;

create function yawa.bot_invest(p_bot uuid, p_type yawa.bots) returns void
language plpgsql as $$
declare
    v_balance numeric;
    v_brands  int;
    v_best    text;
begin
    select balance into v_balance from yawa.traders where id = p_bot;
    if yawa.showcase_open() then
        select id into v_best from yawa.products
        where category = 'collectible' and current_price <= v_balance order by current_price desc limit 1;
        if v_best is not null then
            perform yawa.execute_command(p_bot, 'restock', jsonb_build_object('productId', v_best, 'quantity', 1));
        end if;
        return;
    end if;

    -- Son haftada kurulan marka parasını çıkaramaz.
    select count(*) into v_brands from yawa.products where creator_id = p_bot;
    if (select season_ends - yawa.clock() > interval '7 days' from yawa.world)
        and v_brands < p_type.max_brands and v_balance >= yawa.setting('brand_required_balance')
        and yawa.chance(p_type.brand_appetite) then
        perform yawa.execute_command(p_bot, 'create_brand', jsonb_build_object('brandName', p_type.name || ' ' || v_brands + 1,
            'productName', p_type.brand_product_name, 'basePrice', p_type.favorite_price, 'iconKey', 'brand_default'));
    end if;
end;
$$;

create function yawa.bot_fill_orders(p_bot uuid) returns void
language plpgsql as $$
declare
    v_order record;
begin
    for v_order in
        select o.id, o.product_id, o.quantity - coalesce(i.quantity, 0) as missing
        from yawa.orders o left join yawa.inventory i on i.trader_id = o.trader_id and i.product_id = o.product_id
        where o.trader_id = p_bot and o.day = yawa.today() and not o.is_completed
    loop
        if v_order.missing > 0 then
            perform yawa.execute_command(p_bot, 'restock', jsonb_build_object('productId', v_order.product_id, 'quantity', v_order.missing));
        end if;
        perform yawa.execute_command(p_bot, 'complete_order', jsonb_build_object('orderId', v_order.id));
    end loop;
end;
$$;

create function yawa.bot_restock(p_bot uuid, p_budget numeric, p_follows_news boolean) returns void
language plpgsql as $$
declare
    v_product  yawa.products;
    v_supply   record;
    v_budget   numeric := p_budget;
    v_news     numeric;
    v_target   int;
    v_quantity int;
    v_result   jsonb;
begin
    -- Önce kendi markası (kârı yüksek), sonra pahalıdan ucuza.
    for v_product in
        select * from yawa.products where category = 'basic' or creator_id = p_bot
        order by (category = 'brand') desc, current_price desc
    loop
        v_news := case when p_follows_news then yawa.news_factor(v_product.id) else 1 end;
        continue when v_product.category = 'basic' and v_news < 0.9;
        select * into v_supply from yawa.supply_offer(p_bot, v_product);
        v_target := greatest(1, ceil(v_product.daily_customers)) * case when v_news > 1.1 then 2 else 1 end;
        v_quantity := least(v_supply.remaining, floor(v_budget / v_supply.unit_price), v_target
            - coalesce((select quantity from yawa.inventory where trader_id = p_bot and product_id = v_product.id), 0)
            - coalesce((select sum(quantity) from yawa.listings where seller_id = p_bot and product_id = v_product.id), 0));
        if v_quantity > 0 then
            v_result := yawa.execute_command(p_bot, 'restock', jsonb_build_object('productId', v_product.id, 'quantity', v_quantity));
            v_budget := v_budget - coalesce((v_result ->> 'amount')::numeric, 0);
        end if;
    end loop;
end;
$$;

create function yawa.bot_list_goods(p_bot uuid, p_ask_ratio numeric, p_follows_news boolean) returns void
language plpgsql as $$
declare
    v_item record;
    v_news numeric;
begin
    for v_item in
        select p.id, p.base_price, p.current_price, i.quantity
        from yawa.inventory i join yawa.products p on p.id = i.product_id
        where i.trader_id = p_bot and p.category <> 'collectible'
        order by p.current_price desc, p.id
    loop
        v_news := case when p_follows_news then yawa.news_factor(v_item.id) else 1 end;
        -- Fiyat yükselirken malı elinde tutar.
        continue when v_news > 1.1 and v_item.current_price < v_item.base_price * v_news * 0.94;
        exit when (select count(*) from yawa.listings where seller_id = p_bot) >= yawa.setting('max_listings_per_trader') - 2;
        perform yawa.execute_command(p_bot, 'create_listing', jsonb_build_object('productId', v_item.id, 'quantity', v_item.quantity,
            'unitPrice', round(v_item.current_price * case when v_news < 0.9 then 0.94 else p_ask_ratio end
                * (0.98 + 0.04 * random())::numeric, 2)));
    end loop;
end;
$$;

create function yawa.bot_visit(p_bot uuid) returns void
language plpgsql as $$
declare
    v_type         yawa.bots;
    v_row          record;
    v_follows_news boolean;
    v_budget       numeric;
begin
    select b.* into v_type from yawa.bots b join yawa.traders t on t.bot_name = b.name where t.id = p_bot;
    v_follows_news := yawa.chance(v_type.news_trust);
    perform yawa.execute_command(p_bot, 'check_in', null);

    for v_row in
        select l.id from yawa.listings l join yawa.products p on p.id = l.product_id
        where l.seller_id = p_bot and l.created_at < yawa.clock() - interval '18 hours' and l.unit_price > p.current_price * 1.15
    loop
        perform yawa.execute_command(p_bot, 'cancel_listing', jsonb_build_object('listingId', v_row.id));
    end loop;

    perform yawa.bot_invest(p_bot, v_type);
    perform yawa.bot_fill_orders(p_bot);

    -- Kelepir ilanları toplar.
    for v_row in
        select l.id, l.quantity, l.unit_price from yawa.listings l
        join yawa.products p on p.id = l.product_id and p.category <> 'collectible'
        where l.seller_id <> p_bot and l.unit_price <= p.current_price * 0.85
    loop
        select balance * v_type.spend_ratio into v_budget from yawa.traders where id = p_bot;
        if v_budget >= v_row.unit_price then
            perform yawa.execute_command(p_bot, 'buy', jsonb_build_object('listingId', v_row.id,
                'quantity', least(v_row.quantity, floor(v_budget / v_row.unit_price))::int));
        end if;
    end loop;

    select balance * v_type.spend_ratio into v_budget from yawa.traders where id = p_bot;
    perform yawa.bot_restock(p_bot, v_budget, v_follows_news);
    perform yawa.bot_list_goods(p_bot, v_type.ask_ratio, v_follows_news);
    perform yawa.bot_mingle(p_bot, v_type.spend_ratio);
end;
$$;

-- Oyuncu arttıkça botlar geri çekilir, pazar gerçek insanlara kalır.
create function yawa.run_bots(p_hours numeric) returns void
language plpgsql as $$
declare
    v_bot  record;
    v_fade numeric;
    v_is_thin boolean;
begin
    select greatest(yawa.setting('bot_min_activity'),
        1 - (yawa.count_active_traders() - (select count(*) from yawa.traders where bot_name is not null)) / yawa.setting('bot_fade_players'))
    into v_fade;
    for v_bot in
        select t.id, b.name, b.activity_per_hour from yawa.traders t join yawa.bots b on b.name = t.bot_name order by random()
    loop
        -- İlk günlerde herkesin parası az, ilanlar çabuk biter. Tezgâhlar seyrelince botlar uğrama sırasını beklemez.
        select count(*) < yawa.setting('bot_min_listings') into v_is_thin from yawa.listings;
        continue when not v_is_thin and not yawa.chance(v_bot.activity_per_hour * p_hours * v_fade);
        begin
            perform yawa.bot_visit(v_bot.id);
        exception when others then
            -- Bozuk bir bot pazarı durdurmasın; sebep yawa.bot_errors tablosunda kalır.
            insert into yawa.bot_errors (bot_name, message) values (v_bot.name, sqlstate || ' ' || sqlerrm);
        end;
    end loop;
end;
$$;

create function yawa.run_tick() returns void
language plpgsql set jit = off as $$
declare
    v_world yawa.world;
    v_now   timestamptz := yawa.clock();
    v_hours numeric;
    v_taxes int;
begin
    perform yawa.lock_market();
    select * into v_world from yawa.world;

    if v_now >= v_world.season_ends then
        perform yawa.finish_season();
        update yawa.world set last_tick = v_now, last_hour = v_now;
        return;
    end if;

    -- Sunucu bir süre durduysa kaçan saatler toplu işlenmez, oyuncular yokken pazar koşmaz.
    v_hours := least(0.5, extract(epoch from v_now - v_world.last_tick) / 3600);
    if v_hours <= 0 then
        return;
    end if;
    perform yawa.bots_answer();
    perform yawa.run_bots(v_hours);
    perform yawa.expire_offers();
    perform yawa.serve_customers(v_hours);
    update yawa.world set last_tick = v_now;

    if date_trunc('hour', v_now) > date_trunc('hour', v_world.last_hour) then
        update yawa.world set last_hour = v_now;
        perform yawa.update_prices();
        perform yawa.refresh_scores();
        if v_now >= v_world.last_news + make_interval(hours => yawa.setting('news_interval_hours')::int) then
            update yawa.world set last_news = date_trunc('hour', v_now);
            perform yawa.publish_news();
        end if;
        v_taxes := floor(extract(epoch from v_now - v_world.season_starts) / 86400 / yawa.setting('tax_interval_days'));
        if v_taxes > v_world.tax_rounds then
            update yawa.world set tax_rounds = v_taxes;
            perform yawa.collect_tax();
        end if;
        perform yawa.prune();
    end if;
end;
$$;

-- Kurulum denetimi: select * from yawa.health();
create function yawa.health() returns table (kontrol text, durum text, tamam boolean)
language plpgsql stable as $$
declare
    v_world yawa.world;
    v_wrong int;
begin
    select * into v_world from yawa.world;
    kontrol := 'Pazar saati (10 dakikada bir)';
    durum := 'son çalışma ' || to_char(v_world.last_tick at time zone 'Europe/Istanbul', 'DD.MM.YYYY HH24:MI');
    tamam := yawa.clock() - v_world.last_tick < interval '25 minutes';
    return next;

    kontrol := 'Botlar';
    durum := (select count(*) from yawa.traders where bot_name is not null) || ' bot, '
        || (select count(*) from yawa.listings) || ' ilan, ' || (select count(*) from yawa.bot_errors) || ' bot hatası';
    tamam := not exists (select 1 from yawa.bot_errors where created_at > now() - interval '1 day');
    return next;

    select count(*) into v_wrong from yawa.traders t
    where t.balance <> coalesce((select sum(total) from yawa.ledger where trader_id = t.id and season = v_world.season), 0);
    kontrol := 'Para defteri';
    durum := v_wrong || ' hesapta fark';
    tamam := v_wrong = 0;
    return next;
end;
$$;
