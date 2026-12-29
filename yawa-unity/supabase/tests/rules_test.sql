-- Kurallar ve güvenlik. Oyuncu adımları gerçek "authenticated" rolüyle, Supabase'in yaptığı gibi çalışır.
-- Her blok bir senaryodur; ASSERT düşerse psql hata koduyla çıkar. Sonunda her şey geri alınır.
\set ON_ERROR_STOP on
\set QUIET on
begin;

create schema t;
grant usage on schema t to authenticated, anon;
create table t.ids (name text primary key, user_id uuid);
grant select on t.ids to authenticated;

create function t.act(p_name text) returns void language sql as $$
    select set_config('request.jwt.claims', coalesce((select json_build_object('sub', user_id, 'role', 'authenticated')::text
        from t.ids where name = p_name), '{}'), true);
$$;
create function t.run(p_name text, p_command text, p_args jsonb default '{}', p_request uuid default gen_random_uuid())
returns jsonb language plpgsql as $$
declare
    v_result jsonb;
begin
    perform t.act(p_name);
    set local role authenticated;
    v_result := public.yawa_command(p_request, p_command, p_args);
    reset role;
    return v_result;
end;
$$;
create function t.snap(p_name text, p_after bigint default null) returns jsonb language plpgsql as $$
declare
    v_result jsonb;
begin
    perform t.act(p_name);
    set local role authenticated;
    v_result := public.yawa_snapshot(p_after);
    reset role;
    return v_result;
end;
$$;
create function t.join_game(p_name text, p_is_new boolean default false) returns uuid language plpgsql as $$
declare
    v_user uuid;
    v_result jsonb;
begin
    insert into auth.users default values returning id into v_user;
    insert into t.ids values (p_name, v_user);
    perform t.act(p_name);
    set local role authenticated;
    v_result := public.yawa_register(p_name);
    reset role;
    assert (v_result ->> 'ok')::boolean, 'kayıt: ' || v_result::text;
    if not p_is_new then
        update yawa.traders set created_at = created_at - interval '10 days' where user_id = v_user;
    end if;
    return (v_result ->> 'id')::uuid;
end;
$$;
create function t.id(p_name text) returns uuid language sql as $$
    select tr.id from yawa.traders tr join t.ids i on i.user_id = tr.user_id where i.name = p_name;
$$;
create function t.balance(p_name text) returns numeric language sql as $$ select balance from yawa.traders where id = t.id(p_name); $$;
create function t.stock(p_name text, p_product text) returns int language sql as $$
    select coalesce((select quantity from yawa.inventory where trader_id = t.id(p_name) and product_id = p_product), 0);
$$;
create function t.give(p_name text, p_amount numeric) returns void language sql as $$ select yawa.move_money(t.id(p_name), 'test', p_amount); $$;
create function t.expect(p_result jsonb, p_error text) returns void language plpgsql as $$
begin
    assert p_result ->> 'error' = p_error, format('beklenen %s, gelen %s', p_error, p_result);
end;
$$;
create function t.ok(p_result jsonb) returns jsonb language plpgsql as $$
begin
    assert (p_result ->> 'ok')::boolean, 'başarısız: ' || p_result::text;
    return p_result;
end;
$$;

-- Sınama belirli olsun: botlar ve haberler dışarıda.
delete from yawa.traders where bot_name is not null;
select setseed(0.42);
do $$ begin perform t.join_game('Ali'); perform t.join_game('Ayşe'); perform t.join_game('Can'); end $$;

\echo '- istemci tablolara ve iç fonksiyonlara dokunamaz'
do $$
declare
    v_sql text;
    v_role text;
begin
    perform t.act('Ali');
    foreach v_role in array array['authenticated', 'anon'] loop
        foreach v_sql in array array[
            'select * from yawa.traders', 'update yawa.traders set balance = 1000000', 'insert into yawa.ledger values (null)',
            'select yawa.run_tick()', 'select yawa.finish_season()', 'select yawa.collect_tax()',
            'select yawa.move_money(null, ''x'', 5)', 'select yawa.execute_command(null, ''check_in'', null)',
            'select * from auth.users'] loop
            begin
                execute format('set local role %I', v_role);
                execute v_sql;
                assert false, v_role || ' çalıştırabildi: ' || v_sql;
            exception when insufficient_privilege then null;
            end;
        end loop;
    end loop;
    reset role;
    assert not has_function_privilege('anon', 'public.yawa_command(uuid,text,jsonb)', 'execute'), 'anon komut verebiliyor';
    assert not has_function_privilege('anon', 'public.yawa_snapshot(bigint)', 'execute'), 'anon okuyabiliyor';
    assert (select bool_and(relrowsecurity) from pg_class c join pg_namespace n on n.oid = c.relnamespace
        where n.nspname = 'yawa' and relkind = 'r'), 'RLS kapalı tablo var';
    assert (select bool_and(prosecdef and proconfig @> array['search_path=""']) from pg_proc
        where proname like 'yawa\_%'), 'search_path sabitlenmemiş fonksiyon var';
end $$;

\echo '- kapılar arama yolunu ve jit ayarını sabitler'
do $$
begin
    assert (select count(*) = 4 and bool_and(proconfig @> array['search_path=""', 'jit=off'])
        from pg_proc where proname like 'yawa\_%' and pronamespace = 'public'::regnamespace), 'kapı ayarı eksik';
end $$;

\echo '- oturumsuz ve kayıtsız kullanıcı'
do $$
declare v jsonb;
begin
    perform t.expect(t.run('yok', 'check_in'), 'NotSignedIn');
    insert into auth.users default values;
    insert into t.ids select 'Kayıtsız', id from auth.users where id not in (select user_id from t.ids);
    v := t.snap('Kayıtsız');
    assert v ->> 'registered' = 'false', v::text;
    perform t.expect(t.run('Kayıtsız', 'check_in'), 'NotSignedIn');
end $$;

\echo '- ad kuralları ve taklit'
do $$
declare v_name text; v jsonb;
begin
    foreach v_name in array array['a', repeat('x', 21), 'Al<b>', E'Al\u200bi', E'\tAli', '   '] loop
        perform t.act('Kayıtsız');
        v := public.yawa_register(v_name);
        perform t.expect(v, 'InvalidName');
    end loop;
    foreach v_name in array array['ALİ', 'alı', ' Ali ', 'Sistem'] loop
        perform t.expect(public.yawa_register(v_name), 'NameAlreadyUsed');
    end loop;
end $$;

\echo '- toptancı, kota ve bakiye'
do $$
declare v jsonb;
begin
    assert t.balance('Ali') = 100 and t.stock('Ali', 'elma') = 5 and t.stock('Ali', 'ekmek') = 5;
    v := t.ok(t.run('Ali', 'restock', '{"productId":"elma","quantity":2}'));
    assert (v ->> 'amount')::numeric = 17.60 and t.balance('Ali') = 82.40 and t.stock('Ali', 'elma') = 7, v::text;
    perform t.expect(t.run('Ali', 'restock', '{"productId":"ekmek","quantity":41}'), 'QuotaExceeded');
    perform t.expect(t.run('Ali', 'restock', '{"productId":"elma","quantity":14}'), 'NotEnoughBalance');
    perform t.expect(t.run('Ali', 'restock', '{"productId":"altin_tac","quantity":1}'), 'CollectiblesClosed');
    perform t.expect(t.run('Ali', 'restock', '{"productId":"yok","quantity":1}'), 'ProductNotFound');
end $$;

\echo '- bozuk ve kötü niyetli girdiler'
do $$
declare v_args text;
begin
    foreach v_args in array array['{}', '{"productId":"elma"}', '{"productId":"elma","quantity":"x"}',
        '{"productId":"elma","quantity":99999999999}', '{"productId":"elma","quantity":null}'] loop
        perform t.expect(t.run('Ali', 'restock', v_args::jsonb), 'InvalidRequest');
    end loop;
    foreach v_args in array array['0', '-3', '1000'] loop
        perform t.expect(t.run('Ali', 'restock', format('{"productId":"elma","quantity":%s}', v_args)::jsonb), 'InvalidQuantity');
    end loop;
    foreach v_args in array array['-5', '0', '10.001', '"NaN"', '"Infinity"', '2.49', '30.01'] loop
        perform t.expect(t.run('Ali', 'create_listing', format('{"productId":"elma","quantity":1,"unitPrice":%s}', v_args)::jsonb), 'InvalidPrice');
    end loop;
    perform t.expect(t.run('Ali', 'drop_table'), 'InvalidRequest');
    perform t.expect(t.run('Ali', 'restock', '[]'), 'InvalidRequest');
    assert t.balance('Ali') = 82.40;
end $$;

\echo '- ilan, satın alma, ücret ve kâr haberi'
do $$
declare v jsonb; v_id text; v_from bigint;
begin
    v_from := (t.snap('Ali') ->> 'lastEventId')::bigint;
    v := t.ok(t.run('Ali', 'create_listing', '{"productId":"elma","quantity":5,"unitPrice":12}'));
    v_id := v ->> 'id';
    assert (v ->> 'amount')::numeric = 1.20 and t.stock('Ali', 'elma') = 2 and t.balance('Ali') = 81.20, v::text;
    perform t.expect(t.run('Ali', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 1)), 'OwnListing');
    perform t.expect(t.run('Ayşe', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 6)), 'InvalidQuantity');
    perform t.expect(t.run('Ayşe', 'cancel_listing', jsonb_build_object('listingId', v_id)), 'NotOwner');
    perform t.ok(t.run('Ayşe', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 3)));
    assert t.balance('Ayşe') = 64 and t.balance('Ali') = 117.20 and t.stock('Ayşe', 'elma') = 8;
    v := t.snap('Ali', v_from) -> 'events' -> 0;
    assert v ->> 'type' = 'ListingSold' and (v ->> 'amount')::numeric = 36 and v ->> 'traderName' = 'Ayşe'
        -- maliyet (5*10 + 2*8.80)/7 = 9.657, ücret 0.24
        and (v ->> 'profit')::numeric = 6.31, v::text;
    assert jsonb_array_length(t.snap('Ali', (v ->> 'id')::bigint) -> 'events') = 0, 'haber iki kez geldi';
    perform t.ok(t.run('Ali', 'cancel_listing', jsonb_build_object('listingId', v_id)));
    assert t.stock('Ali', 'elma') = 4;
    perform t.expect(t.run('Ayşe', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 1)), 'ListingNotFound');
end $$;

\echo '- aynı istek iki kez gelirse iş bir kez yapılır'
do $$
declare v_request uuid := gen_random_uuid(); v1 jsonb; v2 jsonb; v_before numeric := t.balance('Can');
begin
    v1 := t.run('Can', 'restock', '{"productId":"ekmek","quantity":10}', v_request);
    v2 := t.run('Can', 'restock', '{"productId":"ekmek","quantity":10}', v_request);
    assert v1 = v2 and t.stock('Can', 'ekmek') = 15 and t.balance('Can') = v_before - 17.60;
end $$;

\echo '- teklif: kabul, ret, geri çekme, küçülme, parası biten alıcı'
do $$
declare v_id text; v_offer text; v jsonb; v_from bigint;
begin
    v_id := t.ok(t.run('Ali', 'create_listing', '{"productId":"elma","quantity":4,"unitPrice":15}')) ->> 'id';
    perform t.expect(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 2, 'unitPrice', 15)), 'InvalidPrice');
    perform t.expect(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 2, 'unitPrice', 7.49)), 'InvalidPrice');
    v_offer := t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 2, 'unitPrice', 10))) ->> 'id';
    assert t.balance('Can') = 82.40, 'teklif para çekti';
    perform t.expect(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 11)), 'OfferAlreadyMade');
    perform t.expect(t.run('Can', 'answer_offer', jsonb_build_object('offerId', v_offer, 'accept', true)), 'NotOwner');
    v := t.snap('Ali');
    assert not (v #>> '{offers,0,isMine}')::boolean and v #>> '{offers,0,buyerName}' = 'Can' and v #>> '{offers,0,hoursLeft}' = '24', v ->> 'offers';
    assert jsonb_array_length(t.snap('Ayşe') -> 'offers') = 0, 'başkasının teklifi görünüyor';
    perform t.ok(t.run('Ali', 'answer_offer', jsonb_build_object('offerId', v_offer, 'accept', true)));
    assert t.stock('Can', 'elma') = 7 and t.balance('Can') = 62.40;
    perform t.expect(t.run('Ali', 'answer_offer', jsonb_build_object('offerId', v_offer, 'accept', true)), 'OfferNotFound');

    v_offer := t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 9))) ->> 'id';
    perform t.ok(t.run('Ali', 'answer_offer', jsonb_build_object('offerId', v_offer, 'accept', false)));
    v_offer := t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 9))) ->> 'id';
    perform t.expect(t.run('Ayşe', 'withdraw_offer', jsonb_build_object('offerId', v_offer)), 'NotOwner');
    perform t.ok(t.run('Can', 'withdraw_offer', jsonb_build_object('offerId', v_offer)));

    v_offer := t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 2, 'unitPrice', 9))) ->> 'id';
    perform t.ok(t.run('Ayşe', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 1)));
    assert (select quantity from yawa.offers where id = v_offer::uuid) = 1, 'teklif kalan adedi aşıyor';

    v_from := (t.snap('Can') ->> 'lastEventId')::bigint;
    perform t.give('Can', -60);
    perform t.expect(t.run('Ali', 'answer_offer', jsonb_build_object('offerId', v_offer, 'accept', true)), 'BuyerCannotPay');
    assert not exists (select 1 from yawa.offers) and t.balance('Can') = 2.40, 'parası biten alıcının teklifi düşmedi';
    assert t.snap('Can', v_from) #>> '{events,0,type}' = 'OfferClosed';
    perform t.give('Can', 60);

    perform t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 9)));
    perform t.ok(t.run('Ayşe', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 1)));
    assert not exists (select 1 from yawa.offers), 'biten ilanda teklif kaldı';
end $$;

\echo '- yeni hesapla para aktarma engeli'
do $$
declare v_id text;
begin
    perform t.join_game('Yeni', true);
    v_id := t.ok(t.run('Ali', 'create_listing', '{"productId":"ekmek","quantity":5,"unitPrice":6}')) ->> 'id';
    perform t.expect(t.run('Yeni', 'buy', jsonb_build_object('listingId', v_id, 'quantity', 5)), 'NewTraderLimit');
    perform t.expect(t.run('Yeni', 'create_listing', '{"productId":"elma","quantity":5,"unitPrice":2.50}'), 'NewTraderLimit');
    perform t.expect(t.run('Yeni', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 5, 'unitPrice', 5)), 'NewTraderLimit');
    perform t.ok(t.run('Yeni', 'create_listing', '{"productId":"elma","quantity":5,"unitPrice":10}'));
    perform t.ok(t.run('Ali', 'cancel_listing', jsonb_build_object('listingId', v_id)));
end $$;

\echo '- marka, üretim ve telif'
do $$
declare v_id text; v_listing text; v_before numeric;
begin
    perform t.expect(t.run('Ali', 'create_brand', '{"brandName":"Çınar","productName":"Kahve","basePrice":100}'), 'NotEnoughBalance');
    perform t.give('Ali', 6000);
    perform t.expect(t.run('Ali', 'create_brand', '{"brandName":"Çınar","productName":"Kahve","basePrice":10}'), 'InvalidPrice');
    perform t.expect(t.run('Ali', 'create_brand', '{"brandName":"<b>","productName":"Kahve","basePrice":100}'), 'InvalidName');
    v_id := t.ok(t.run('Ali', 'create_brand', '{"brandName":"Çınar","productName":"Kahve","basePrice":100}')) ->> 'id';
    perform t.ok(t.run('Ali', 'restock', jsonb_build_object('productId', v_id, 'quantity', 5)));
    perform t.expect(t.run('Ayşe', 'restock', jsonb_build_object('productId', v_id, 'quantity', 1)), 'NotOwner');
    v_listing := t.ok(t.run('Ali', 'create_listing', jsonb_build_object('productId', v_id, 'quantity', 1, 'unitPrice', 100))) ->> 'id';
    perform t.give('Ayşe', 500);
    perform t.ok(t.run('Ayşe', 'buy', jsonb_build_object('listingId', v_listing, 'quantity', 1)));
    v_listing := t.ok(t.run('Ayşe', 'create_listing', jsonb_build_object('productId', v_id, 'quantity', 1, 'unitPrice', 120))) ->> 'id';
    v_before := t.balance('Ali');
    perform t.give('Can', 200);
    perform t.ok(t.run('Can', 'buy', jsonb_build_object('listingId', v_listing, 'quantity', 1)));
    assert t.balance('Ali') = v_before + 6, 'telif ödenmedi';
end $$;

\echo '- takip, yorum, bildirme, engelleme'
do $$
declare v_id text; v_comment text; v jsonb; v_from bigint; i int;
begin
    v_from := (t.snap('Ayşe') ->> 'lastEventId')::bigint;
    for i in 1 .. 2 loop
        perform t.ok(t.run('Can', 'follow', jsonb_build_object('traderId', t.id('Ayşe'), 'on', true)));
        perform t.ok(t.run('Can', 'follow', jsonb_build_object('traderId', t.id('Ayşe'), 'on', i = 1)));
    end loop;
    perform t.ok(t.run('Can', 'follow', jsonb_build_object('traderId', t.id('Ayşe'), 'on', true)));
    perform t.expect(t.run('Can', 'follow', jsonb_build_object('traderId', t.id('Can'), 'on', true)), 'TraderNotFound');
    v := t.snap('Ayşe', v_from) -> 'events';
    assert jsonb_array_length(v) = 1 and v #>> '{0,type}' = 'FollowerGained', v::text;

    v_from := (t.snap('Can') ->> 'lastEventId')::bigint;
    v_id := t.ok(t.run('Ayşe', 'create_listing', '{"productId":"ekmek","quantity":3,"unitPrice":1.9}')) ->> 'id';
    assert t.snap('Can', v_from) #>> '{events,0,type}' = 'BargainListed';

    perform t.expect(t.run('Can', 'comment', jsonb_build_object('listingId', v_id, 'text', '  ')), 'InvalidComment');
    perform t.expect(t.run('Can', 'comment', jsonb_build_object('listingId', v_id, 'text', repeat('a', 141))), 'InvalidComment');
    v_comment := t.ok(t.run('Can', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Taze mi?'))) ->> 'id';
    v := t.snap('Ayşe') -> 'comments';
    assert v #>> '{0,text}' = 'Taze mi?' and v #>> '{0,authorName}' = 'Can', v::text;
    perform t.expect(t.run('Ayşe', 'comment', jsonb_build_object('listingId', v_id, 'text', 'x', 'replyToId', gen_random_uuid())), 'CommentNotFound');
    perform t.ok(t.run('Ayşe', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Bu sabah çıktı', 'replyToId', v_comment)));
    assert t.snap('Can', v_from) -> 'events' @> '[{"type":"CommentReceived","note":"Bu sabah çıktı"}]', 'yanıt haberi gelmedi';
    perform t.expect(t.run('Ali', 'delete_comment', jsonb_build_object('commentId', v_comment)), 'CommentNotFound');

    perform t.join_game('Ece');
    foreach v_id in array array['Ali', 'Ali', 'Ayşe', 'Ece'] loop
        perform t.ok(t.run(v_id, 'report_comment', jsonb_build_object('commentId', v_comment)));
        if v_id = 'Ayşe' then
            assert not (select is_hidden from yawa.comments where id = v_comment::uuid), 'aynı kişinin iki bildirimi iki sayıldı';
        end if;
    end loop;
    assert (select is_hidden from yawa.comments where id = v_comment::uuid), 'bildirilen yorum kapanmadı';

    v_id := (select listing_id from yawa.comments where id = v_comment::uuid);
    perform t.ok(t.run('Ayşe', 'block', jsonb_build_object('traderId', t.id('Can'), 'on', true)));
    perform t.expect(t.run('Can', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Merhaba')), 'Blocked');
    perform t.expect(t.run('Can', 'follow', jsonb_build_object('traderId', t.id('Ayşe'), 'on', true)), 'Blocked');
    perform t.expect(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 1.5)), 'Blocked');
    assert jsonb_array_length(t.snap('Can') -> 'comments') = 0, 'engellenenler birbirinin yorumunu görüyor';
    assert not exists (select 1 from yawa.follows), 'engellenen takipte kaldı';
    for i in 1 .. 3 loop
        perform t.ok(t.run('Ece', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Yorum ' || i)));
    end loop;
    perform t.expect(t.run('Ece', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Dördüncü')), 'TooManyComments');
    for i in 1 .. 4 loop
        perform t.ok(t.run('Ayşe', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Yanıt ' || i)));
    end loop;
    perform t.expect(t.run('Ayşe', 'comment', jsonb_build_object('listingId', v_id, 'text', 'Altıncı')), 'TooFast');
end $$;

\echo '- günlük sipariş ve yan oyun sınırı'
do $$
declare v_moves text; v_order yawa.orders; v_before numeric := t.balance('Ece'); v jsonb;
begin
    select * into v_order from yawa.orders where trader_id = t.id('Ece') order by reward limit 1;
    perform yawa.add_stock(t.id('Ece'), v_order.product_id, v_order.quantity, 1);
    perform t.expect(t.run('Can', 'complete_order', jsonb_build_object('orderId', v_order.id)), 'OrderNotFound');
    perform t.ok(t.run('Ece', 'complete_order', jsonb_build_object('orderId', v_order.id)));
    assert t.balance('Ece') = v_before + v_order.reward;
    perform t.expect(t.run('Ece', 'complete_order', jsonb_build_object('orderId', v_order.id)), 'OrderAlreadyCompleted');

    -- Gerçek eller C# istemcisiyle ServerEndToEndTests içinde oynanır; burada yalnızca uydurma hamleler var.
    foreach v_moves in array array['null', '5', '[]', '[[0,1]]', '[[0,35,1]]', '[[0,0,0]]', '[[-1,0,1]]', '[["a","b","c"]]', '{"amount":999}'] loop
        v := t.run('Ece', 'side_game', format('{"moves":%s,"amount":999}', v_moves)::jsonb);
        assert v ->> 'error' in ('SideGameUnfinished', 'InvalidRequest'), v_moves || ' ' || v::text;
    end loop;
end $$;

\echo '- görüntüde başkasının bakiyesi ve kimliği yok'
do $$
declare v text := t.snap('Can')::text;
begin
    assert strpos(v, (select user_id::text from t.ids where name = 'Ali')) = 0, 'auth kimliği sızıyor';
    assert strpos(v, t.balance('Ali')::text) = 0, 'başkasının bakiyesi sızıyor';
end $$;

\echo '- bot teklifi yanıtlar ve soruya gerçek son fiyatını söyler'
do $$
declare v_bot uuid; v_listing uuid; v_low jsonb; v_reply text;
begin
    v_bot := yawa.add_trader(null, 'Demir', 'Demir');
    perform t.ok(yawa.execute_command(v_bot, 'create_listing', '{"productId":"elma","quantity":5,"unitPrice":12}'));
    select id into v_listing from yawa.listings where seller_id = v_bot;
    perform t.ok(t.run('Can', 'comment', jsonb_build_object('listingId', v_listing, 'text', 'Son fiyat?')));
    perform t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_listing, 'quantity', 1, 'unitPrice', 8)));
    perform yawa.bots_answer();
    perform yawa.bots_answer();
    assert not exists (select 1 from yawa.offers where listing_id = v_listing), 'bot yanıtlamadı';
    select string_agg(body, '|') into v_reply from yawa.comments where listing_id = v_listing and author_id = v_bot;
    assert v_reply ~ '^Son fiyatım [0-9]+(,[0-9]+)? Yawa\.$', v_reply;
    perform t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_listing, 'quantity', 1,
        'unitPrice', replace(substring(v_reply from '[0-9,]+'), ',', '.')::numeric)));
    perform yawa.bots_answer();
    assert (select quantity from yawa.listings where id = v_listing) = 4, 'bot söylediği fiyatı kabul etmedi';
    delete from yawa.traders where id = v_bot;
end $$;

\echo '- arz ve talep fiyatı oynatır'
do $$
begin
    update yawa.settings set value = 0 where key = 'price_noise';
    delete from yawa.news;
    update yawa.products set current_price = base_price, recent_supply = 0, recent_demand = 0;
    update yawa.products set recent_demand = 50 where id = 'telefon';
    update yawa.products set recent_supply = 50 where id = 'altin';
    perform yawa.update_prices();
    assert (select current_price > 100 from yawa.products where id = 'telefon'), 'talep fiyatı artırmadı';
    assert (select current_price < 500 from yawa.products where id = 'altin'), 'arz fiyatı düşürmedi';
    assert (select current_price = 200 from yawa.products where id = 'bilgisayar');
    insert into yawa.news (headline, product_id, kind, impact, created_at) values ('Kıtlık', 'araba', 'scarcity', 0.4, yawa.clock());
    perform yawa.update_prices();
    assert (select current_price > 1000 from yawa.products where id = 'araba'), 'kıtlık fiyatı artırmadı';
    assert (select remaining = 1 from yawa.products p, yawa.supply_offer(t.id('Ali'), p) where p.id = 'araba'), 'kıtlık kotayı düşürmedi';
end $$;

\echo '- vergi yalnızca muafiyetin üstünden'
do $$
declare v_poor numeric := t.balance('Ece'); v_rich numeric := t.balance('Ali'); v_score numeric;
begin
    perform yawa.refresh_scores();
    select season_score into v_score from yawa.traders where id = t.id('Ali');
    perform yawa.collect_tax();
    assert t.balance('Ece') = v_poor and t.balance('Ali') = v_rich - round((v_score - 1000) * 0.01, 2);
end $$;

\echo '- süresi dolan teklif düşer, vitrin son üç günde açılır'
do $$
declare v_id text;
begin
    v_id := t.ok(t.run('Ali', 'create_listing', '{"productId":"ekmek","quantity":2,"unitPrice":2.2}')) ->> 'id';
    perform t.ok(t.run('Can', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 2)));
    update yawa.world set clock_offset = interval '25 hours';
    perform yawa.expire_offers();
    assert not exists (select 1 from yawa.offers), 'süresi dolan teklif düşmedi';

    update yawa.world set clock_offset = season_ends - now() - interval '2 days';
    perform t.give('Ali', 20000);
    perform t.ok(t.run('Ali', 'restock', '{"productId":"altin_tac","quantity":1}'));
    perform t.ok(t.run('Ali', 'create_listing', '{"productId":"altin_tac","quantity":1,"unitPrice":16000}'));
    perform yawa.refresh_scores();
    assert (select season_score > 15000 from yawa.traders where id = t.id('Ali')), 'ilandaki taç puandan düştü';
end $$;

\echo '- sezon sonu: sıfırlama, koleksiyon iadesi, sonuçlar'
do $$
declare v jsonb; v_from bigint;
begin
    v_from := (t.snap('Ali') ->> 'lastEventId')::bigint;
    update yawa.world set clock_offset = season_ends - now() + interval '1 minute';
    perform t.expect(t.run('Ali', 'check_in'), 'SeasonClosing');
    perform yawa.run_tick();
    v := t.snap('Ali', v_from);
    assert (v #>> '{season,number}')::int = 2 and (v #>> '{me,balance}')::numeric = 100, v ->> 'me';
    assert t.stock('Ali', 'altin_tac') = 1 and t.stock('Ali', 'elma') = 5 and t.stock('Ali', 'ekmek') = 5;
    assert (v #>> '{me,totalAssets}')::numeric = 160, 'eski taç yeni sezona sayıldı: ' || (v ->> 'me');
    assert not exists (select 1 from yawa.listings) and not exists (select 1 from yawa.offers);
    assert v -> 'events' @> '[{"type":"SeasonEnded","quantity":1,"note":"1"}]', v ->> 'events';
    assert (v ->> 'needsCheckIn')::boolean;
    perform t.ok(t.run('Ali', 'check_in'));
    assert jsonb_array_length(t.snap('Ali') -> 'orders') > 0;
    assert (select season_ends - season_starts >= interval '7 days' from yawa.world);
end $$;

\echo '- hesap silme'
do $$
declare v_id text;
begin
    v_id := t.ok(t.run('Ayşe', 'create_listing', '{"productId":"elma","quantity":2,"unitPrice":10}')) ->> 'id';
    perform t.ok(t.run('Ali', 'make_offer', jsonb_build_object('listingId', v_id, 'quantity', 1, 'unitPrice', 9)));
    perform t.act('Ayşe');
    set local role authenticated;
    perform t.ok(public.yawa_delete_account());
    reset role;
    assert jsonb_array_length(t.snap('Ali') -> 'offers') = 0, 'silinen satıcıdaki teklif kaldı';
    assert not exists (select 1 from yawa.traders where name = 'Ayşe');
    perform t.act('Ayşe');
    perform t.expect(public.yawa_register('Ayşe'), 'NotSignedIn');
end $$;

\echo '- komut hız sınırı ve para defteri'
do $$
declare i int; v jsonb;
begin
    for i in 1 .. 61 loop
        v := t.run('Can', 'check_in');
    end loop;
    perform t.expect(v, 'TooFast');
    assert (select bool_and(tamam) from yawa.health() where kontrol = 'Para defteri'), 'defter bakiyeyi tutmuyor';
end $$;
rollback;
\echo 'Kural testleri geçti.'
