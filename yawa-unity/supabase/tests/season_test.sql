-- Hızlandırılmış bir ay: botlar ve düzenli oynayan üç oyuncu. Pazar boşalmamalı, fiyatlar sınıra yapışmamalı,
-- oyuncu ticaretten kazanmalı, para defteri tutmalı.
\set ON_ERROR_STOP on
\set QUIET on
-- Her tik canlıdaki gibi ayrı işlemdir. Tek işlemde aynı satırın binlerce eski kopyası birikir ve test dakikalar sürer.
-- Başka bir ay denemek için: psql -v seed=0.3
\if :{?seed}
\else
    \set seed 0.7
\endif
select setseed(:seed) \g /dev/null

create function pg_temp.play(p_trader uuid) returns void language plpgsql as $$
declare v record;
begin
    -- Sade bir oyuncu: siparişini verir, toptandan alır, piyasa fiyatına satar, gelen iyi teklifi kabul eder.
    perform yawa.execute_command(p_trader, 'check_in', null);
    for v in select o.id from yawa.offers o join yawa.listings l on l.id = o.listing_id join yawa.products p on p.id = l.product_id
        where l.seller_id = p_trader and o.unit_price > p.current_price * 0.93
    loop
        perform yawa.execute_command(p_trader, 'answer_offer', jsonb_build_object('offerId', v.id, 'accept', true));
    end loop;
    perform yawa.bot_fill_orders(p_trader);
    perform yawa.bot_restock(p_trader, (select balance * 0.8 from yawa.traders where id = p_trader), false);
    perform yawa.bot_list_goods(p_trader, 1.02, false);
end $$;

create temp table samples (day int, listings int, empty_products int, offers int, min_ratio numeric, max_ratio numeric);

do $$
declare
    v_players uuid[] := '{}'; v_user uuid; v_player uuid; v_tick int; v_start timestamptz := clock_timestamp();
begin
    update yawa.world set season_ends = season_starts + interval '30 days';
    for i in 1 .. 3 loop
        insert into auth.users default values returning id into v_user;
        v_players := v_players || yawa.add_trader(v_user, null, 'Oyuncu ' || i);
    end loop;

    for v_tick in 1 .. 30 * 144 - 1 loop
        update yawa.world set clock_offset = v_tick * interval '10 minutes';
        -- Oyuncular gündüz üç kez uğrar.
        if v_tick % 144 in (50, 80, 120) then
            foreach v_player in array v_players loop perform pg_temp.play(v_player); end loop;
        end if;
        perform yawa.run_tick();
        commit;
        if v_tick % 12 = 0 then
            insert into samples select (v_tick - 1) / 144 + 1, (select count(*) from yawa.listings),
                (select count(*) from yawa.products p where category = 'basic' and not exists (select 1 from yawa.listings where product_id = p.id)),
                (select count(*) from yawa.offers), min(current_price / base_price), max(current_price / base_price)
            from yawa.products where category = 'basic';
        end if;
    end loop;
    perform yawa.refresh_scores();
    raise notice '30 gün % saniyede işlendi', round(extract(epoch from clock_timestamp() - v_start)::numeric, 1);

end $$;

select day, min(listings) as en_az_ilan, round(avg(empty_products), 1) as bos_urun, max(offers) as teklif,
    round(min(min_ratio), 2) as min_fiyat, round(max(max_ratio), 2) as max_fiyat
from samples where day % 5 = 0 or day <= 3 group by day order by day;

do $$
declare
    v_bot_offers bigint; v_comments bigint; v_sales bigint;
    v_players uuid[] := array(select id from yawa.traders where name like 'Oyuncu %');
begin
    select count(*) filter (where type = 'OfferReceived'), count(*) filter (where type = 'CommentReceived'), count(*) filter (where type = 'ListingSold')
    into v_bot_offers, v_comments, v_sales
    from yawa.events where trader_id = any (v_players);
    raise notice 'Son 14 günde oyunculara % teklif, % yorum, % satış haberi geldi', v_bot_offers, v_comments, v_sales;
    assert v_bot_offers > 10, 'botlar oyuncularla etkileşmiyor';
    assert not exists (select 1 from yawa.bot_errors), 'bot hatası: ' || (select message from yawa.bot_errors limit 1);
    assert (select min(listings) from samples) >= 10, 'pazar boşaldı';
    -- İlk günlerde kimsenin pahalı mala parası yetmez; sonrasında her üründen ilan bulunmalı.
    assert (select avg(empty_products) from samples where day > 10) < 2, 'ürünlerin çoğu satışta değil';
    assert (select min(min_ratio) > 0.5 and max(max_ratio) < 3 from samples), 'fiyat sınıra yapıştı';
    assert (select min(season_score) from yawa.traders where id = any (v_players)) > 300, 'düzenli oynayan kazanamıyor';
    assert (select tax_rounds from yawa.world) = 4, 'haftalık vergi sayısı yanlış';
    assert (select bool_and(tamam) from yawa.health() where kontrol = 'Para defteri'), 'defter bakiyeyi tutmuyor';
    perform yawa.lock_market();
    update yawa.world set clock_offset = season_ends - now();
    perform yawa.run_tick();
    assert (select season from yawa.world) = 2 and (select count(*) from yawa.season_results) = 8, 'sezon dönmedi';
    assert (select bool_and(tamam) from yawa.health() where kontrol = 'Para defteri'), 'yeni sezonda defter bozuk';
end $$;

select r.rank, t.name, r.score from yawa.season_results r join yawa.traders t on t.id = r.trader_id order by rank;
