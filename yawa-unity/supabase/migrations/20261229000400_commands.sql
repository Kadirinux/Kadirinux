-- Yawa çevrimiçi pazarı, 4/6: komutlar. Oyuncular ve botlar aynı komutları kullanır.
-- Buradaki fonksiyonlar kimlik denetlemez; kimin adına çalışacağını çağıran belirler.

create function yawa.arg_text(p_args jsonb, p_key text) returns text
language plpgsql immutable as $$
begin
    if p_args ->> p_key is null then
        perform yawa.fail('InvalidRequest');
    end if;
    return p_args ->> p_key;
end;
$$;

create function yawa.arg_quantity(p_args jsonb) returns int
language plpgsql stable as $$
declare
    v_quantity int := yawa.arg_text(p_args, 'quantity')::int;
begin
    if v_quantity < 1 or v_quantity > yawa.setting('max_quantity_per_command') then
        perform yawa.fail('InvalidQuantity');
    end if;
    return v_quantity;
end;
$$;

create function yawa.arg_price(p_args jsonb, p_key text) returns numeric
language plpgsql immutable as $$
declare
    v_price numeric := yawa.arg_text(p_args, p_key)::numeric;
begin
    -- numeric NaN ve sonsuzu kabul eder ve onları her sayıdan büyük sayar; üst sınır ikisini de eler.
    if v_price <= 0 or v_price > 1000000000 or v_price <> round(v_price, 2) then
        perform yawa.fail('InvalidPrice');
    end if;
    return v_price;
end;
$$;

create function yawa.find_product(p_id text) returns yawa.products
language plpgsql stable as $$
declare
    v_product yawa.products;
begin
    select * into v_product from yawa.products where id = p_id;
    if not found then
        perform yawa.fail('ProductNotFound');
    end if;
    return v_product;
end;
$$;

create function yawa.find_listing(p_id uuid) returns yawa.listings
language plpgsql stable as $$
declare
    v_listing yawa.listings;
begin
    select * into v_listing from yawa.listings where id = p_id;
    if not found then
        perform yawa.fail('ListingNotFound');
    end if;
    return v_listing;
end;
$$;

create function yawa.check_not_blocked(p_actor uuid, p_other uuid) returns void
language plpgsql stable as $$
begin
    if exists (select 1 from yawa.blocks where blocker_id = p_other and blocked_id = p_actor) then
        perform yawa.fail('Blocked');
    end if;
end;
$$;

-- Toptancıdan alım, kendi markanı üretme ve sezon vitrini: ürünün türü hangisi olduğunu belirler.
create function yawa.cmd_restock(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_product  yawa.products := yawa.find_product(yawa.arg_text(p_args, 'productId'));
    v_quantity int := yawa.arg_quantity(p_args);
    v_price    numeric;
    v_left     int;
    v_total    numeric;
begin
    select unit_price, remaining into v_price, v_left from yawa.supply_offer(p_trader, v_product);
    if v_price is null then
        perform yawa.fail(case v_product.category when 'collectible' then 'CollectiblesClosed' else 'NotOwner' end);
    end if;
    if v_product.category = 'collectible' and v_quantity <> 1 then
        perform yawa.fail('InvalidQuantity');
    end if;
    if v_quantity > v_left then
        perform yawa.fail('QuotaExceeded');
    end if;

    v_total := v_price * v_quantity;
    perform yawa.move_money(p_trader, case v_product.category when 'basic' then 'wholesale_purchase'
        when 'brand' then 'production' else 'collectible_purchase' end, -v_total);
    perform yawa.add_stock(p_trader, v_product.id, v_quantity, v_price);
    if v_product.category = 'collectible' then
        perform yawa.count_collectible(p_trader, v_product.id, 1);
    else
        insert into yawa.quota_usage as q (trader_id, product_id, day, used)
        values (p_trader, v_product.id, yawa.today(), v_quantity)
        on conflict (trader_id, product_id, day) do update set used = q.used + excluded.used;
    end if;
    return jsonb_build_object('amount', v_total);
end;
$$;

create function yawa.cmd_create_listing(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_product  yawa.products := yawa.find_product(yawa.arg_text(p_args, 'productId'));
    v_quantity int := yawa.arg_quantity(p_args);
    v_price    numeric := yawa.arg_price(p_args, 'unitPrice');
    v_fee      numeric;
    v_cost     numeric;
    v_id       uuid;
begin
    if v_product.category = 'collectible' and not yawa.showcase_open() then
        perform yawa.fail('CollectiblesClosed');
    end if;
    if v_price < round(v_product.current_price * yawa.setting('min_listing_price_ratio'), 2)
        or v_price > round(v_product.current_price * yawa.setting('max_listing_price_ratio'), 2) then
        perform yawa.fail('InvalidPrice');
    end if;
    perform yawa.check_new_trader_price(v_price, v_product.current_price, null, p_trader);
    if (select count(*) from yawa.listings where seller_id = p_trader) >= yawa.setting('max_listings_per_trader') then
        perform yawa.fail('TooManyListings');
    end if;

    v_cost := yawa.take_stock(p_trader, v_product.id, v_quantity);

    -- Bütün parasını mala yatıran oyuncu kilitlenmesin diye bakiyeden fazla ücret istenmez.
    select least(balance, greatest(yawa.setting('min_listing_fee'), round(v_quantity * v_price * yawa.setting('listing_fee_rate'), 2)))
    into v_fee from yawa.traders where id = p_trader;
    perform yawa.move_money(p_trader, 'listing_fee', -v_fee);

    insert into yawa.listings (seller_id, product_id, quantity, unit_price, unit_cost, unit_fee, created_at)
    values (p_trader, v_product.id, v_quantity, v_price, v_cost, v_fee / v_quantity, yawa.clock())
    returning id into v_id;
    update yawa.products set recent_supply = recent_supply + v_quantity where id = v_product.id;

    -- Takipçiler piyasanın altındaki ilanı haber alır; aynı satıcıdan altı saatte en çok bir kez.
    if v_price < v_product.current_price then
        insert into yawa.events (trader_id, type, product_id, quantity, amount, counterparty_id, created_at)
        select f.follower_id, 'BargainListed', v_product.id, v_quantity, v_price, p_trader, yawa.clock()
        from yawa.follows f
        join yawa.traders t on t.id = f.follower_id and t.bot_name is null
        where f.followed_id = p_trader and not exists (
            select 1 from yawa.events e
            where e.trader_id = f.follower_id and e.type = 'BargainListed'
                and e.counterparty_id = p_trader and e.created_at > yawa.clock() - interval '6 hours');
    end if;
    return jsonb_build_object('amount', v_fee, 'id', v_id);
end;
$$;

create function yawa.cmd_cancel_listing(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_listing yawa.listings := yawa.find_listing(yawa.arg_text(p_args, 'listingId')::uuid);
begin
    if v_listing.seller_id <> p_trader then
        perform yawa.fail('NotOwner');
    end if;
    update yawa.products set recent_supply = greatest(0, recent_supply - v_listing.quantity) where id = v_listing.product_id;
    perform yawa.add_stock(p_trader, v_listing.product_id, v_listing.quantity, v_listing.unit_cost);
    perform yawa.reduce_listing(v_listing.id, v_listing.quantity);
    return '{}'::jsonb;
end;
$$;

create function yawa.cmd_buy(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_listing  yawa.listings := yawa.find_listing(yawa.arg_text(p_args, 'listingId')::uuid);
    v_quantity int := yawa.arg_quantity(p_args);
    v_product  yawa.products := yawa.find_product(v_listing.product_id);
    v_total    numeric := v_listing.unit_price * v_quantity;
begin
    if v_listing.seller_id = p_trader then
        perform yawa.fail('OwnListing');
    end if;
    if v_quantity > v_listing.quantity then
        perform yawa.fail('InvalidQuantity');
    end if;
    if v_product.category = 'collectible' and not yawa.showcase_open() then
        perform yawa.fail('CollectiblesClosed');
    end if;
    perform yawa.check_new_trader_price(v_listing.unit_price, v_product.current_price, p_trader, v_listing.seller_id);

    perform yawa.move_money(p_trader, 'market_purchase', -v_total);
    perform yawa.add_stock(p_trader, v_listing.product_id, v_quantity, v_listing.unit_price);
    perform yawa.settle_sale(v_listing, v_quantity, v_listing.unit_price, p_trader);
    return jsonb_build_object('amount', v_total);
end;
$$;

create function yawa.cmd_make_offer(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_listing  yawa.listings := yawa.find_listing(yawa.arg_text(p_args, 'listingId')::uuid);
    v_quantity int := yawa.arg_quantity(p_args);
    v_price    numeric := yawa.arg_price(p_args, 'unitPrice');
    v_product  yawa.products := yawa.find_product(v_listing.product_id);
    v_id       uuid;
begin
    if v_listing.seller_id = p_trader then
        perform yawa.fail('OwnListing');
    end if;
    perform yawa.check_not_blocked(p_trader, v_listing.seller_id);
    if v_quantity > v_listing.quantity then
        perform yawa.fail('InvalidQuantity');
    end if;
    if v_product.category = 'collectible' and not yawa.showcase_open() then
        perform yawa.fail('CollectiblesClosed');
    end if;
    -- İlan fiyatını verecek olan doğrudan satın alır.
    if v_price >= v_listing.unit_price or v_price < round(v_listing.unit_price * yawa.setting('min_offer_ratio'), 2) then
        perform yawa.fail('InvalidPrice');
    end if;
    perform yawa.check_new_trader_price(v_price, v_product.current_price, p_trader, v_listing.seller_id);
    if exists (select 1 from yawa.offers where listing_id = v_listing.id and buyer_id = p_trader) then
        perform yawa.fail('OfferAlreadyMade');
    end if;
    if (select count(*) from yawa.offers where buyer_id = p_trader) >= yawa.setting('max_open_offers_per_trader') then
        perform yawa.fail('TooManyOffers');
    end if;

    if (select balance from yawa.traders where id = p_trader) < v_price * v_quantity then
        perform yawa.fail('NotEnoughBalance');
    end if;

    insert into yawa.offers (listing_id, buyer_id, quantity, unit_price, created_at)
    values (v_listing.id, p_trader, v_quantity, v_price, yawa.clock())
    returning id into v_id;
    perform yawa.emit(v_listing.seller_id, 'OfferReceived', v_listing.product_id, v_quantity, v_price * v_quantity, 0, p_trader);
    return jsonb_build_object('amount', v_price * v_quantity, 'id', v_id);
end;
$$;

create function yawa.cmd_answer_offer(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_offer   yawa.offers;
    v_listing yawa.listings;
    v_total   numeric;
begin
    select * into v_offer from yawa.offers where id = yawa.arg_text(p_args, 'offerId')::uuid;
    if not found then
        perform yawa.fail('OfferNotFound');
    end if;
    v_listing := yawa.find_listing(v_offer.listing_id);
    if v_listing.seller_id <> p_trader then
        perform yawa.fail('NotOwner');
    end if;
    if not yawa.arg_text(p_args, 'accept')::boolean then
        perform yawa.close_offer(v_offer, 'OfferRejected');
        return '{}'::jsonb;
    end if;

    v_total := v_offer.unit_price * v_offer.quantity;
    if (select balance from yawa.traders where id = v_offer.buyer_id) < v_total then
        -- Alıcı arada parasını harcamış: teklif düşer, mal satıcıda kalır. Hata fırlatılmaz ki silme geri alınmasın.
        perform yawa.close_offer(v_offer, 'OfferClosed');
        return jsonb_build_object('ok', false, 'error', 'BuyerCannotPay');
    end if;

    delete from yawa.offers where id = v_offer.id;
    perform yawa.move_money(v_offer.buyer_id, 'market_purchase', -v_total);
    perform yawa.add_stock(v_offer.buyer_id, v_listing.product_id, v_offer.quantity, v_offer.unit_price);
    perform yawa.settle_sale(v_listing, v_offer.quantity, v_offer.unit_price, v_offer.buyer_id);
    perform yawa.emit(v_offer.buyer_id, 'OfferAccepted', v_listing.product_id, v_offer.quantity, v_total, 0, p_trader);
    return jsonb_build_object('amount', v_total);
end;
$$;

create function yawa.cmd_withdraw_offer(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_buyer uuid;
begin
    select buyer_id into v_buyer from yawa.offers where id = yawa.arg_text(p_args, 'offerId')::uuid;
    if v_buyer is null then
        perform yawa.fail('OfferNotFound');
    end if;
    if v_buyer <> p_trader then
        perform yawa.fail('NotOwner');
    end if;
    delete from yawa.offers where id = yawa.arg_text(p_args, 'offerId')::uuid;
    return '{}'::jsonb;
end;
$$;

create function yawa.cmd_complete_order(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_order yawa.orders;
begin
    select * into v_order from yawa.orders
    where id = yawa.arg_text(p_args, 'orderId')::uuid and trader_id = p_trader and day = yawa.today();
    if not found then
        perform yawa.fail('OrderNotFound');
    end if;
    if v_order.is_completed then
        perform yawa.fail('OrderAlreadyCompleted');
    end if;
    perform yawa.take_stock(p_trader, v_order.product_id, v_order.quantity);
    update yawa.orders set is_completed = true where id = v_order.id;
    perform yawa.move_money(p_trader, 'order_reward', v_order.reward);
    return jsonb_build_object('amount', v_order.reward);
end;
$$;

create function yawa.cmd_create_brand(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_name      text := yawa.clean_name(p_args ->> 'productName') || ' (' || yawa.clean_name(p_args ->> 'brandName') || ')';
    v_price     numeric := yawa.arg_price(p_args, 'basePrice');
    v_icon      text := coalesce(p_args ->> 'iconKey', '');
    v_customers numeric;
    v_id        text := 'brand_' || replace(gen_random_uuid()::text, '-', '');
begin
    if v_icon !~ '^[a-z0-9_]{0,32}$' then
        perform yawa.fail('InvalidRequest');
    end if;
    if v_price not between yawa.setting('min_brand_price') and yawa.setting('max_brand_price') then
        perform yawa.fail('InvalidPrice');
    end if;
    if exists (select 1 from yawa.products where name_key = yawa.fold_name(v_name)) then
        perform yawa.fail('NameAlreadyUsed');
    end if;
    if (select count(*) from yawa.products where creator_id = p_trader) >= yawa.setting('max_brands_per_trader') then
        perform yawa.fail('BrandLimitReached');
    end if;
    if (select balance from yawa.traders where id = p_trader) < yawa.setting('brand_required_balance') then
        perform yawa.fail('NotEnoughBalance');
    end if;

    perform yawa.move_money(p_trader, 'brand_fee', -yawa.setting('brand_fee'));
    v_customers := yawa.setting('brand_daily_customer_budget') / v_price;
    insert into yawa.products (id, name, name_key, category, base_price, current_price, daily_customers, daily_quota, creator_id, icon_key)
    values (v_id, v_name, yawa.fold_name(v_name), 'brand', v_price, v_price, v_customers, ceil(v_customers), p_trader, v_icon);
    insert into yawa.price_history values (v_id, yawa.clock(), v_price);
    perform yawa.add_stock(p_trader, v_id, 1, 0);
    return jsonb_build_object('amount', yawa.setting('brand_fee'), 'id', v_id);
end;
$$;

create function yawa.find_other(p_trader uuid, p_args jsonb) returns uuid
language plpgsql stable as $$
declare
    v_other uuid := yawa.arg_text(p_args, 'traderId')::uuid;
begin
    if v_other = p_trader or not exists (select 1 from yawa.traders where id = v_other) then
        perform yawa.fail('TraderNotFound');
    end if;
    return v_other;
end;
$$;

create function yawa.cmd_follow(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_other uuid := yawa.find_other(p_trader, p_args);
begin
    if not yawa.arg_text(p_args, 'on')::boolean then
        delete from yawa.follows where follower_id = p_trader and followed_id = v_other;
        return '{}'::jsonb;
    end if;

    perform yawa.check_not_blocked(p_trader, v_other);
    if (select count(*) from yawa.follows where follower_id = p_trader) >= yawa.setting('max_followed_traders') then
        perform yawa.fail('TooManyFollows');
    end if;
    insert into yawa.follows values (p_trader, v_other) on conflict do nothing;

    -- Bırakıp yeniden takip ederek haber yağdırılamasın.
    if found and not exists (select 1 from yawa.events
        where trader_id = v_other and type = 'FollowerGained' and counterparty_id = p_trader) then
        perform yawa.emit(v_other, 'FollowerGained', p_counterparty => p_trader);
    end if;
    return '{}'::jsonb;
end;
$$;

-- Engellenen kişi teklif, yorum ve takip yapamaz; iki taraf birbirinin yorumunu görmez.
create function yawa.cmd_block(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_other uuid := yawa.find_other(p_trader, p_args);
    v_offer yawa.offers;
begin
    if not yawa.arg_text(p_args, 'on')::boolean then
        delete from yawa.blocks where blocker_id = p_trader and blocked_id = v_other;
        return '{}'::jsonb;
    end if;

    insert into yawa.blocks values (p_trader, v_other) on conflict do nothing;
    delete from yawa.follows
    where (follower_id, followed_id) in ((p_trader, v_other), (v_other, p_trader));
    for v_offer in
        select o.* from yawa.offers o join yawa.listings l on l.id = o.listing_id
        where o.buyer_id = v_other and l.seller_id = p_trader
    loop
        perform yawa.close_offer(v_offer, 'OfferRejected');
    end loop;
    return '{}'::jsonb;
end;
$$;

create function yawa.cmd_comment(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_listing yawa.listings := yawa.find_listing(yawa.arg_text(p_args, 'listingId')::uuid);
    v_body    text := yawa.clean_text(p_args ->> 'text', 1, yawa.setting('max_comment_length')::int, 'InvalidComment');
    v_reply   uuid := nullif(p_args ->> 'replyToId', '')::uuid;
    v_reader  uuid := v_listing.seller_id;
    v_id      uuid;
begin
    if v_reply is not null then
        select author_id into v_reader from yawa.comments where id = v_reply and listing_id = v_listing.id and not is_hidden;
        if not found then
            perform yawa.fail('CommentNotFound');
        end if;
        if v_reader <> p_trader then
            perform yawa.check_not_blocked(p_trader, v_reader);
        end if;
    end if;
    perform yawa.check_not_blocked(p_trader, v_listing.seller_id);

    -- Satıcı her soruya yanıt verebilsin diye ilan başına sınır yalnızca ziyaretçileredir.
    if p_trader <> v_listing.seller_id and (select count(*) from yawa.comments
        where author_id = p_trader and listing_id = v_listing.id) >= yawa.setting('max_comments_per_listing') then
        perform yawa.fail('TooManyComments');
    end if;
    if (select count(*) from yawa.comments
        where author_id = p_trader and created_at > yawa.clock() - interval '1 minute') >= yawa.setting('max_comments_per_minute') then
        perform yawa.fail('TooFast');
    end if;

    insert into yawa.comments (listing_id, author_id, reply_to, body, created_at)
    values (v_listing.id, p_trader, v_reply, v_body, yawa.clock()) returning id into v_id;
    if v_reader <> p_trader then
        perform yawa.emit(v_reader, 'CommentReceived', v_listing.product_id, p_counterparty => p_trader, p_note => v_body);
    end if;
    return jsonb_build_object('id', v_id);
end;
$$;

create function yawa.cmd_delete_comment(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
begin
    delete from yawa.comments c using yawa.listings l
    where c.id = yawa.arg_text(p_args, 'commentId')::uuid and l.id = c.listing_id
        and p_trader in (c.author_id, l.seller_id);
    if not found then
        perform yawa.fail('CommentNotFound');
    end if;
    return '{}'::jsonb;
end;
$$;

-- Yeterince ayrı oyuncu bildirince yorum herkese kapanır.
create function yawa.cmd_report_comment(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_comment uuid := yawa.arg_text(p_args, 'commentId')::uuid;
begin
    if not exists (select 1 from yawa.comments where id = v_comment and author_id <> p_trader) then
        perform yawa.fail('CommentNotFound');
    end if;
    insert into yawa.comment_reports values (v_comment, p_trader) on conflict do nothing;
    update yawa.comments set is_hidden = true
    where id = v_comment
        and (select count(*) from yawa.comment_reports where comment_id = v_comment) >= yawa.setting('reports_to_hide');
    return '{}'::jsonb;
end;
$$;

-- Yan oyundan bir günde kazanılabilecek en çok para: varlığın küçük bir payı.
create function yawa.side_game_limit(p_trader uuid) returns numeric
language sql stable as $$
    select round(least(yawa.setting('max_side_game_daily'),
        greatest(yawa.setting('min_side_game_daily'), season_score * yawa.setting('side_game_daily_share'))), 2)
    from yawa.traders where id = p_trader;
$$;

create function yawa.side_game_left(p_trader uuid) returns numeric
language sql stable as $$
    select greatest(0, yawa.side_game_limit(p_trader) - coalesce(
        (select earned from yawa.side_game_days where trader_id = p_trader and day = yawa.today()), 0));
$$;

-- Biten elin hamlelerini sunucunun verdiği tohumla yeniden oynatır; telefonun söylediği puana güvenilmez.
create function yawa.cmd_side_game(p_trader uuid, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_performance numeric;
    v_paid        numeric;
begin
    v_performance := yawa.replay_link_game((select side_game_seed from yawa.traders where id = p_trader), p_args -> 'moves');
    if v_performance is null then
        perform yawa.fail('SideGameUnfinished');
    end if;

    update yawa.traders set side_game_seed = yawa.new_seed() where id = p_trader;
    v_paid := least(yawa.side_game_left(p_trader),
        round(yawa.side_game_limit(p_trader) / yawa.setting('side_game_plays_per_day') * v_performance, 2));
    if v_paid > 0 then
        insert into yawa.side_game_days as d (trader_id, day, earned) values (p_trader, yawa.today(), v_paid)
        on conflict (trader_id, day) do update set earned = d.earned + excluded.earned;
        perform yawa.move_money(p_trader, 'side_game', v_paid);
    end if;
    return jsonb_build_object('amount', v_paid);
end;
$$;

-- Tüccarın gününü başlatır: gerekiyorsa destek, sonra varlığına göre altından kalkabileceği siparişler.
create function yawa.start_day(p_trader uuid) returns void
language plpgsql as $$
declare
    v_trader yawa.traders;
    v_today  date := yawa.today();
    v_target numeric;
begin
    update yawa.traders set last_seen = yawa.clock() where id = p_trader returning * into v_trader;
    if v_trader.last_day = v_today then
        return;
    end if;

    perform yawa.refresh_scores(p_trader);
    select * into v_trader from yawa.traders where id = p_trader;
    if v_trader.last_day is not null and v_trader.season_score < yawa.setting('aid_net_worth_threshold') then
        perform yawa.give_starter_goods(p_trader);
        perform yawa.emit(p_trader, 'AidReceived');
    end if;

    v_target := least(yawa.setting('max_order_value'),
        greatest(yawa.setting('min_order_value'), v_trader.season_score * yawa.setting('order_size_of_net_worth')));
    insert into yawa.orders (trader_id, day, product_id, quantity, reward)
    select p_trader, v_today, picked.id, picked.quantity, round(picked.quantity * picked.current_price * yawa.setting('order_price_ratio'), 2)
    from (
        -- Kotanın yarısını aşmaz ki sipariş tek günde hazırlanabilsin.
        select p.id, p.current_price,
            least(greatest(1, p.daily_quota / 2), greatest(1, floor(v_target / p.current_price)))::int as quantity
        from yawa.products p
        where p.category = 'basic' and p.current_price <= v_target
        order by random()
        limit yawa.setting('daily_order_count')::int
    ) picked;
    update yawa.traders set last_day = v_today where id = p_trader;
end;
$$;

create function yawa.add_trader(p_user uuid, p_bot text, p_name text) returns uuid
language plpgsql as $$
declare
    v_name text := yawa.clean_name(p_name);
    v_id   uuid;
begin
    if exists (select 1 from yawa.traders where name_key = yawa.fold_name(v_name))
        or yawa.fold_name(v_name) in ('yawa', 'sistem', 'admin', 'toptancı', 'toptanci', 'müşteri', 'musteri') then
        perform yawa.fail('NameAlreadyUsed');
    end if;
    insert into yawa.traders (user_id, bot_name, name, name_key, side_game_seed, last_seen, created_at)
    values (p_user, p_bot, v_name, yawa.fold_name(v_name), yawa.new_seed(), yawa.clock(), yawa.clock())
    returning id into v_id;
    perform yawa.move_money(v_id, 'starting_grant', yawa.setting('starting_balance'));
    perform yawa.give_starter_goods(v_id);
    perform yawa.start_day(v_id);
    return v_id;
end;
$$;

-- Tek bir komutu çalıştırır. Kural ihlalinde yarım kalan her şey geri alınır ve hata adı döner.
create function yawa.execute_command(p_trader uuid, p_command text, p_args jsonb) returns jsonb
language plpgsql as $$
declare
    v_result jsonb;
    v_args   jsonb := coalesce(p_args, '{}'::jsonb);
begin
    if (select yawa.clock() >= season_ends from yawa.world) then
        perform yawa.fail('SeasonClosing');
    end if;
    perform yawa.start_day(p_trader);
    case p_command
        when 'check_in' then v_result := '{}'::jsonb;
        when 'restock' then v_result := yawa.cmd_restock(p_trader, v_args);
        when 'create_listing' then v_result := yawa.cmd_create_listing(p_trader, v_args);
        when 'cancel_listing' then v_result := yawa.cmd_cancel_listing(p_trader, v_args);
        when 'buy' then v_result := yawa.cmd_buy(p_trader, v_args);
        when 'make_offer' then v_result := yawa.cmd_make_offer(p_trader, v_args);
        when 'answer_offer' then v_result := yawa.cmd_answer_offer(p_trader, v_args);
        when 'withdraw_offer' then v_result := yawa.cmd_withdraw_offer(p_trader, v_args);
        when 'complete_order' then v_result := yawa.cmd_complete_order(p_trader, v_args);
        when 'create_brand' then v_result := yawa.cmd_create_brand(p_trader, v_args);
        when 'follow' then v_result := yawa.cmd_follow(p_trader, v_args);
        when 'block' then v_result := yawa.cmd_block(p_trader, v_args);
        when 'comment' then v_result := yawa.cmd_comment(p_trader, v_args);
        when 'delete_comment' then v_result := yawa.cmd_delete_comment(p_trader, v_args);
        when 'report_comment' then v_result := yawa.cmd_report_comment(p_trader, v_args);
        when 'side_game' then v_result := yawa.cmd_side_game(p_trader, v_args);
        else perform yawa.fail('InvalidRequest');
    end case;
    perform yawa.refresh_scores(p_trader);
    return jsonb_build_object('ok', true) || v_result;
exception
    when sqlstate 'YW001' then
        return jsonb_build_object('ok', false, 'error', sqlerrm);
    when invalid_text_representation or numeric_value_out_of_range then
        return jsonb_build_object('ok', false, 'error', 'InvalidRequest');
end;
$$;
