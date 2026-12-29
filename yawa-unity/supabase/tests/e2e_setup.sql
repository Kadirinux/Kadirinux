-- Uçtan uca testin iki yardımcısı. Yalnızca test veritabanına kurulur.
create function public.test_sign_up() returns uuid language sql security definer as $$
    insert into auth.users default values returning id;
$$;
create function public.test_replay(p_seed text, p_moves jsonb) returns numeric language sql security definer as $$
    select yawa.replay_link_game(p_seed::numeric, p_moves);
$$;
