\set ON_ERROR_STOP on
create schema race;
create table race.users (n int primary key, user_id uuid);
create function race.act(p_who bigint, p_what bigint, p_quantity bigint) returns void language plpgsql as $$
declare v_result jsonb; v_command text; v_args jsonb; v_listing yawa.listings; v_offer uuid;
begin
    perform set_config('request.jwt.claims', json_build_object('sub', (select user_id from race.users where n = p_who))::text, true);
    -- Hep en ucuz ilana gidilir ki istekler çakışsın.
    select * into v_listing from yawa.listings order by unit_price limit 1;
    if p_what <= 45 then
        v_command := 'buy'; v_args := jsonb_build_object('listingId', v_listing.id, 'quantity', p_quantity);
    elsif p_what <= 65 then
        v_command := 'create_listing'; v_args := jsonb_build_object('productId', 'ekmek', 'quantity', p_quantity, 'unitPrice', 2);
    elsif p_what <= 75 then
        v_command := 'make_offer'; v_args := jsonb_build_object('listingId', v_listing.id, 'quantity', 1, 'unitPrice', 1.5);
    elsif p_what <= 85 then
        select id into v_offer from yawa.offers order by created_at limit 1;
        v_command := 'answer_offer'; v_args := jsonb_build_object('offerId', v_offer, 'accept', p_quantity <> 1);
    elsif p_what <= 95 then
        v_command := 'cancel_listing'; v_args := jsonb_build_object('listingId', v_listing.id);
    else
        update yawa.world set clock_offset = clock_offset + interval '10 minutes' where pg_try_advisory_xact_lock(947261001);
        perform yawa.run_tick();
        return;
    end if;
    v_result := public.yawa_command(gen_random_uuid(), v_command, v_args);
end $$;
do $$
declare v_user uuid;
begin
    update yawa.settings set value = 1000000 where key = 'max_commands_per_minute';
    for i in 1 .. 12 loop
        insert into auth.users default values returning id into v_user;
        insert into race.users values (i, v_user);
        perform yawa.add_trader(v_user, null, 'Yarışçı ' || i);
        perform yawa.add_stock((select id from yawa.traders where user_id = v_user), 'ekmek', 100, 2);
    end loop;
    update yawa.traders set created_at = created_at - interval '10 days';
    create table race.goods as select sum(q) as bread from (select sum(quantity) q from yawa.inventory where product_id = 'ekmek'
        union all select sum(quantity) from yawa.listings where product_id = 'ekmek') s;
end $$;
