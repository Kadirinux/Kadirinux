-- Yawa çevrimiçi pazarı, 2/6: ortak kurallar.
-- Kural ihlali YW001 koduyla fırlatılır; ileti EconomyError.cs içindeki adla aynıdır.

create function yawa.setting(p_key text) returns numeric
language plpgsql stable as $$
declare
    v_value numeric;
begin
    select value into v_value from yawa.settings where key = p_key;
    if v_value is null then
        raise exception 'Eksik ayar: %', p_key;
    end if;
    return v_value;
end;
$$;

create function yawa.clock() returns timestamptz
language sql stable as $$
    select now() + clock_offset from yawa.world;
$$;

-- Gün ve sezon Türkiye saatine göre döner.
create function yawa.today() returns date
language sql stable as $$
    select (yawa.clock() at time zone 'Europe/Istanbul')::date;
$$;

create function yawa.fail(p_error text) returns void
language plpgsql as $$
begin
    raise exception using errcode = 'YW001', message = p_error;
end;
$$;

-- Pazarı değiştiren her iş (komut ve saat başı işleri) bu tek kilitle sıraya girer. Böylece son elmayı
-- iki kişi alamaz ve kilitlenme olmaz. İşler birkaç milisaniye sürdüğü için sıra oyuncuya yansımaz.
create function yawa.lock_market() returns void
language sql as $$
    select pg_advisory_xact_lock(947261001);
$$;

create function yawa.showcase_open() returns boolean
language sql stable as $$
    select yawa.clock() >= season_ends - make_interval(days => yawa.setting('collectible_window_days')::int)
    from yawa.world;
$$;

-- Adlar büyük-küçük harfe ve i/ı farkına bakmadan karşılaştırılır; "KAYA" ile Kaya taklit edilemez.
create function yawa.fold_name(p_name text) returns text
language sql immutable as $$
    select lower(translate(p_name, 'İIıÇĞÖŞÜ', 'iiiçğöşü'));
$$;

-- Metni temizler. '<' engellenir çünkü UI Toolkit etiketi biçim komutu sayar; görünmez ve yön
-- değiştiren karakterler ad taklidine yarar.
create function yawa.clean_text(p_text text, p_min int, p_max int, p_error text) returns text
language plpgsql immutable as $$
declare
    v_text text := btrim(regexp_replace(coalesce(p_text, ''), ' +', ' ', 'g'));
begin
    if char_length(v_text) not between p_min and p_max
        or v_text ~ '[<>\u0001-\u001F\u007F-\u00A0\u00AD\u061C\u115F\u1160\u180E\u2000-\u200F\u2028-\u202F\u205F-\u206F\u3000\u3164\uFEFF]' then
        perform yawa.fail(p_error);
    end if;
    return v_text;
end;
$$;

create function yawa.clean_name(p_name text) returns text
language sql stable as $$
    select yawa.clean_text(p_name, yawa.setting('min_name_length')::int, yawa.setting('max_name_length')::int, 'InvalidName');
$$;

create function yawa.emit(
    p_trader uuid, p_type text, p_product text default null, p_quantity int default 0, p_amount numeric default 0,
    p_profit numeric default 0, p_counterparty uuid default null, p_note text default null) returns void
language plpgsql as $$
declare
    v_now timestamptz := yawa.clock();
begin
    -- Botların haber kutusuna kimse bakmaz.
    if exists (select 1 from yawa.traders where id = p_trader and bot_name is not null) then
        return;
    end if;

    -- Müşteriler teker teker alır; aynı anda satılan üç elma tek haber olsun.
    if p_type = 'ListingSold' and p_counterparty is null then
        update yawa.events
        set quantity = quantity + p_quantity, amount = amount + p_amount, profit = profit + p_profit
        where trader_id = p_trader and type = p_type and product_id = p_product
            and counterparty_id is null and created_at = v_now;
        if found then
            return;
        end if;
    end if;

    insert into yawa.events (trader_id, type, product_id, quantity, amount, profit, counterparty_id, note, created_at)
    values (p_trader, p_type, p_product, p_quantity, p_amount, p_profit, p_counterparty, p_note, v_now);
end;
$$;

-- Bakiyeyi değiştiren tek yer. Eksi tutar kasadan çıkar.
create function yawa.move_money(p_trader uuid, p_flow text, p_amount numeric) returns void
language plpgsql as $$
begin
    if p_amount = 0 then
        return;
    end if;

    update yawa.traders set balance = balance + p_amount where id = p_trader and balance + p_amount >= 0;
    if not found then
        perform yawa.fail('NotEnoughBalance');
    end if;

    insert into yawa.ledger as l (trader_id, season, flow, total)
    select p_trader, w.season, p_flow, p_amount from yawa.world w
    on conflict (trader_id, season, flow) do update set total = l.total + excluded.total;
end;
$$;

create function yawa.add_stock(p_trader uuid, p_product text, p_quantity int, p_unit_cost numeric) returns void
language sql as $$
    -- Farklı fiyatlardan alınan mallar tek yığında durduğu için ağırlıklı ortalama tutulur.
    insert into yawa.inventory as i (trader_id, product_id, quantity, average_cost)
    values (p_trader, p_product, p_quantity, p_unit_cost)
    on conflict (trader_id, product_id) do update
    set average_cost = (i.average_cost * i.quantity + excluded.average_cost * excluded.quantity)
            / (i.quantity + excluded.quantity),
        quantity = i.quantity + excluded.quantity;
$$;

-- Stoku düşer ve malın birim maliyetini döndürür.
create function yawa.take_stock(p_trader uuid, p_product text, p_quantity int) returns numeric
language plpgsql as $$
declare
    v_item yawa.inventory;
begin
    select * into v_item from yawa.inventory where trader_id = p_trader and product_id = p_product;
    if coalesce(v_item.quantity, 0) < p_quantity then
        perform yawa.fail('NotEnoughStock');
    end if;

    if v_item.quantity = p_quantity then
        delete from yawa.inventory where trader_id = p_trader and product_id = p_product;
    else
        update yawa.inventory set quantity = quantity - p_quantity
        where trader_id = p_trader and product_id = p_product;
    end if;
    return v_item.average_cost;
end;
$$;

create function yawa.count_collectible(p_trader uuid, p_product text, p_change int) returns void
language sql as $$
    insert into yawa.season_collectibles as c (trader_id, season, product_id, quantity)
    select p_trader, w.season, p_product, greatest(0, p_change) from yawa.world w
    on conflict (trader_id, season, product_id) do update set quantity = greatest(0, c.quantity + p_change);
$$;

create function yawa.give_starter_goods(p_trader uuid) returns void
language sql as $$
    -- Hediyenin maliyeti piyasa değeridir; sıfır olsaydı ucuza satış da "kâr" görünürdü.
    select yawa.add_stock(p_trader, p.id, yawa.setting(g.key)::int, p.current_price)
    from (values ('elma', 'starter_apples'), ('ekmek', 'starter_breads')) as g (product_id, key)
    join yawa.products p on p.id = g.product_id;
$$;

-- Sezon puanı: nakit, depo, tezgâh ve bu sezon alınan koleksiyon.
create function yawa.refresh_scores(p_trader uuid default null) returns void
language sql as $$
    update yawa.traders t
    set season_score = t.balance
        + coalesce((select sum(i.quantity * p.current_price) from yawa.inventory i
            join yawa.products p on p.id = i.product_id
            where i.trader_id = t.id and p.category <> 'collectible'), 0)
        + coalesce((select sum(l.quantity * p.current_price) from yawa.listings l
            join yawa.products p on p.id = l.product_id
            where l.seller_id = t.id and p.category <> 'collectible'), 0)
        + coalesce((select sum(c.quantity * p.current_price) from yawa.season_collectibles c
            join yawa.products p on p.id = c.product_id
            where c.trader_id = t.id and c.season = (select season from yawa.world)), 0)
    where p_trader is null or t.id = p_trader;
$$;

create function yawa.active_news(p_product text) returns setof yawa.news
language sql stable as $$
    select * from yawa.news
    where product_id = p_product
        and created_at > yawa.clock() - make_interval(hours => yawa.setting('news_duration_hours')::int);
$$;

-- Haberin fiyatı götürdüğü yön: 1 etkisiz, 1.3 fiyat %30 yukarı çekiliyor.
create function yawa.news_factor(p_product text) returns numeric
language sql stable as $$
    select least(yawa.setting('max_news_factor'), greatest(yawa.setting('min_news_factor'),
        1 + coalesce(sum(case when kind in ('scarcity', 'demand_boom') then impact
                              when kind in ('glut', 'demand_drop') then -impact else 0 end), 0)))
    from yawa.active_news(p_product);
$$;

-- Tüccarın ürünü kaynağından alma fiyatı ve bugün kalan hakkı; alamıyorsa satır dönmez.
create function yawa.supply_offer(p_trader uuid, p_product yawa.products, out unit_price numeric, out remaining int)
returns setof record
language plpgsql stable as $$
declare
    v_quota int := p_product.daily_quota;
begin
    if p_product.category = 'collectible' then
        if yawa.showcase_open() then
            unit_price := p_product.current_price;
            remaining := 1;
            return next;
        end if;
        return;
    elsif p_product.category = 'basic' then
        unit_price := round(p_product.current_price * yawa.setting('wholesale_price_ratio'), 2);
    elsif p_product.creator_id = p_trader then
        unit_price := round(p_product.base_price * yawa.setting('brand_production_cost_ratio'), 2);
    else
        return;
    end if;

    if exists (select 1 from yawa.active_news(p_product.id) where kind = 'scarcity') then
        v_quota := greatest(1, floor(v_quota * yawa.setting('scarcity_quota_ratio')));
    end if;
    remaining := greatest(0, v_quota - coalesce((select used from yawa.quota_usage
        where trader_id = p_trader and product_id = p_product.id and day = yawa.today()), 0));
    return next;
end;
$$;

-- Bir günde beklenen müşteri. Kayıp hesaplar talep yaratmasın diye son günlerde uğrayan tüccarlar sayılır.
create function yawa.count_active_traders() returns int
language sql stable as $$
    select count(*)::int from yawa.traders
    where bot_name is not null
        or last_seen > yawa.clock() - make_interval(days => yawa.setting('active_trader_days')::int);
$$;

create function yawa.daily_demand(p_product yawa.products, p_traders int) returns numeric
language sql stable as $$
    select p_product.daily_customers * case p_product.category when 'basic' then p_traders else 1 end
        * coalesce(exp(sum(ln(1 + case kind when 'demand_boom' then impact when 'demand_drop' then -impact else 0 end))), 1)
    from yawa.active_news(p_product.id);
$$;

create function yawa.is_new_trader(p_trader uuid) returns boolean
language sql stable as $$
    select bot_name is null and created_at > yawa.clock() - make_interval(days => yawa.setting('new_trader_days')::int)
    from yawa.traders where id = p_trader;
$$;

-- Yeni hesapların piyasadan uzak fiyatla mal ya da para aktarması yasaktır. Yoksa biri onlarca
-- hesap açıp başlangıç paralarını kendine toplayabilirdi. Yeni oyuncuyu kazıklanmaktan da korur.
create function yawa.check_new_trader_price(p_price numeric, p_market_price numeric, p_buyer uuid, p_seller uuid) returns void
language plpgsql stable as $$
begin
    if exists (select 1 from yawa.traders where id in (p_buyer, p_seller) and bot_name is not null) then
        return;
    end if;

    if (coalesce(yawa.is_new_trader(p_buyer), false) or coalesce(yawa.is_new_trader(p_seller), false))
        and (p_price < p_market_price * yawa.setting('new_trader_min_ratio')
            or p_price > p_market_price * yawa.setting('new_trader_max_ratio')) then
        perform yawa.fail('NewTraderLimit');
    end if;
end;
$$;

create function yawa.close_offer(p_offer yawa.offers, p_type text) returns void
language plpgsql as $$
declare
    v_listing yawa.listings;
begin
    select * into v_listing from yawa.listings where id = p_offer.listing_id;
    delete from yawa.offers where id = p_offer.id;
    perform yawa.emit(p_offer.buyer_id, p_type, v_listing.product_id, p_offer.quantity,
        p_offer.unit_price * p_offer.quantity, 0, v_listing.seller_id);
end;
$$;

-- İlandan mal düşer. Teklifler kalan adedi aşmayacak biçimde küçülür; biten ilanla birlikte düşerler.
create function yawa.reduce_listing(p_listing uuid, p_quantity int) returns void
language plpgsql as $$
declare
    v_left  int;
    v_offer yawa.offers;
begin
    select quantity - p_quantity into v_left from yawa.listings where id = p_listing;
    if v_left > 0 then
        update yawa.listings set quantity = v_left where id = p_listing;
        update yawa.offers set quantity = v_left where listing_id = p_listing and quantity > v_left;
        return;
    end if;

    for v_offer in select * from yawa.offers where listing_id = p_listing loop
        perform yawa.close_offer(v_offer, 'OfferClosed');
    end loop;
    delete from yawa.listings where id = p_listing;
end;
$$;

-- Satılan malın parasını satıcıya, telifini marka sahibine verir. Alıcının ödemesini ve malını çağıran
-- işler; p_buyer boşsa alıcı halktan bir müşteridir ve para yeni doğar.
create function yawa.settle_sale(p_listing yawa.listings, p_quantity int, p_unit_price numeric, p_buyer uuid) returns void
language plpgsql as $$
declare
    v_product yawa.products;
    v_total   numeric := p_unit_price * p_quantity;
    v_royalty numeric := 0;
begin
    select * into v_product from yawa.products where id = p_listing.product_id;
    if v_product.creator_id is not null and v_product.creator_id <> p_listing.seller_id then
        v_royalty := round(v_total * yawa.setting('royalty_rate'), 2);
    end if;

    perform yawa.move_money(p_listing.seller_id, case when p_buyer is null then 'customer_sale' else 'market_sale' end, v_total);
    if v_royalty > 0 then
        perform yawa.move_money(p_listing.seller_id, 'royalty_paid', -v_royalty);
        perform yawa.move_money(v_product.creator_id, 'royalty_received', v_royalty);
        perform yawa.emit(v_product.creator_id, 'RoyaltyReceived', v_product.id, p_quantity, v_royalty, v_royalty, p_listing.seller_id);
    end if;

    if v_product.category = 'collectible' then
        perform yawa.count_collectible(p_listing.seller_id, v_product.id, -p_quantity);
        perform yawa.count_collectible(p_buyer, v_product.id, p_quantity);
    end if;

    update yawa.products set recent_demand = recent_demand + p_quantity where id = v_product.id;
    perform yawa.emit(p_listing.seller_id, 'ListingSold', v_product.id, p_quantity, v_total - v_royalty,
        round(v_total - v_royalty - (p_listing.unit_cost + p_listing.unit_fee) * p_quantity, 2), p_buyer);
    perform yawa.reduce_listing(p_listing.id, p_quantity);
end;
$$;
