\set ON_ERROR_STOP on
do $$
declare v_commands int; v_accepted int;
begin
    select count(*), count(*) filter (where (result ->> 'ok')::boolean) into v_commands, v_accepted from yawa.command_log;
    raise notice '% komut, % tanesi kabul edildi', v_commands, v_accepted;
    assert v_accepted > 100, 'yarış testi iş yapmadı';
    assert not exists (select 1 from yawa.bot_errors), 'bot hatası';
    assert (select bool_and(tamam) from yawa.health() where kontrol = 'Para defteri'), 'eşzamanlı istekler parayı bozdu';
    assert (select sum(total) from yawa.ledger where flow in ('market_purchase', 'market_sale', 'royalty_paid', 'royalty_received')) = 0,
        'oyuncular arası ticarette para doğdu ya da kayboldu';
end $$;
