-- Yawa çevrimiçi pazarı, 3/6: "Bağla Sat" elini yeniden oynatma.
-- LinkGame.cs ve DeterministicRandom.cs'in birebir karşılığıdır. Kurallar orada değişirse burada da
-- değişmeli; OnlineTests aynı eli iki tarafta oynatıp sonucu karşılaştırır.

create function yawa.new_seed() returns numeric
language sql volatile as $$
    select ('x' || left(replace(gen_random_uuid()::text, '-', ''), 12) || right(replace(gen_random_uuid()::text, '-', ''), 4))::bit(64)::bigint::numeric
        + 9223372036854775808;
$$;

-- C# ulong'un karşılığı yoktur; değerler numeric tutulur, XOR için işaretli bigint'e çevrilir.
create function yawa.xor_u64(p_a numeric, p_b numeric) returns numeric
language sql immutable as $$
    select case when x < 0 then x::numeric + 18446744073709551616 else x::numeric end
    from (select (case when p_a >= 9223372036854775808 then p_a - 18446744073709551616 else p_a end)::bigint
        # (case when p_b >= 9223372036854775808 then p_b - 18446744073709551616 else p_b end)::bigint as x) v;
$$;

-- SplitMix64: durumu ilerletir ve 0 ile p_max (hariç) arasında sayı verir.
create function yawa.next_int(inout p_state numeric, p_max int, out p_value int)
language plpgsql immutable as $$
declare
    c_range constant numeric := 18446744073709551616;
    v_mixed numeric;
begin
    p_state := mod(p_state + 11400714819323198485, c_range);
    v_mixed := mod(yawa.xor_u64(p_state, div(p_state, 1073741824)) * 13787848793156543929, c_range);
    v_mixed := mod(yawa.xor_u64(v_mixed, div(v_mixed, 134217728)) * 10723151780598845931, c_range);
    p_value := mod(yawa.xor_u64(v_mixed, div(v_mixed, 2147483648)), p_max);
end;
$$;

create function yawa.link_neighbors(p_first int, p_second int) returns boolean
language sql immutable as $$
    select p_first <> p_second and abs(p_first % 6 - p_second % 6) <= 1 and abs(p_first / 6 - p_second / 6) <= 1;
$$;

-- Tahtada üçlü bir zincir var mı? Üçlünün ortasındaki kareye ve komşularına bakmak yeter.
create function yawa.link_has_move(p_board int[]) returns boolean
language plpgsql immutable as $$
declare
    v_counts int[];
    v_total  int;
    v_other  int;
begin
    for v_middle in 0 .. 35 loop
        v_counts := array[0, 0, 0, 0, 0, 0];
        for v_row in greatest(0, v_middle / 6 - 1) .. least(5, v_middle / 6 + 1) loop
            for v_column in greatest(0, v_middle % 6 - 1) .. least(5, v_middle % 6 + 1) loop
                v_other := v_row * 6 + v_column;
                if v_other <> v_middle then
                    v_counts[p_board[v_other + 1] + 1] := v_counts[p_board[v_other + 1] + 1] + 1;
                end if;
            end loop;
        end loop;

        -- 5 numaralı mal sandıktır ve her mala uyar.
        if p_board[v_middle + 1] <> 5 then
            v_total := v_counts[p_board[v_middle + 1] + 1] + v_counts[6];
        else
            v_total := greatest(v_counts[1], v_counts[2], v_counts[3], v_counts[4], v_counts[5]) + v_counts[6];
        end if;
        if v_total >= 2 then
            return true;
        end if;
    end loop;
    return false;
end;
$$;

create function yawa.link_deal(inout p_state numeric, out p_board int[])
language plpgsql immutable as $$
declare
    v_kind int;
begin
    loop
        p_board := '{}';
        for i in 1 .. 36 loop
            select n.p_state, n.p_value into p_state, v_kind from yawa.next_int(p_state, 5) n;
            p_board := p_board || v_kind;
        end loop;
        exit when yawa.link_has_move(p_board);
    end loop;
end;
$$;

-- Hamleler geçerli ve el bitmişse 0 ile 1 arasında başarı, değilse null.
create function yawa.replay_link_game(p_seed numeric, p_moves jsonb) returns numeric
language plpgsql immutable as $$
declare
    c_moves  constant int := 12;
    c_chest  constant int := 5;
    v_state  numeric := p_seed;
    v_board  int[];
    v_kinds  int[] := array[0, 1, 2, 3, 4];
    v_wanted int[] := array[null, null, null, null, null, null]::int[];
    v_needed int := 0;
    v_left   int := 0;
    v_picked int;
    v_count  int;
    v_moves  int := c_moves;
    v_chain  int[];
    v_kind   int;
    v_burst  boolean[];
    v_cell   int;
    v_target int;
begin
    if jsonb_typeof(p_moves) is distinct from 'array' or jsonb_array_length(p_moves) > c_moves then
        return null;
    end if;

    select d.p_state, d.p_board into v_state, v_board from yawa.link_deal(v_state) d;
    for i in 1 .. 3 loop
        select n.p_state, n.p_value into v_state, v_picked from yawa.next_int(v_state, cardinality(v_kinds)) n;
        select n.p_state, n.p_value into v_state, v_count from yawa.next_int(v_state, 4) n;
        v_wanted[v_kinds[v_picked + 1] + 1] := 5 + v_count;
        v_needed := v_needed + 5 + v_count;
        v_kinds := v_kinds[: v_picked] || v_kinds[v_picked + 2 :];
    end loop;
    v_left := v_needed;

    for m in 0 .. jsonb_array_length(p_moves) - 1 loop
        if v_left = 0 or jsonb_typeof(p_moves -> m) <> 'array' or jsonb_array_length(p_moves -> m) not between 3 and 36 then
            return null;
        end if;
        select array_agg(value::int order by ordinality) into v_chain
        from jsonb_array_elements_text(p_moves -> m) with ordinality;

        v_kind := c_chest;
        for i in 1 .. cardinality(v_chain) loop
            v_cell := v_chain[i];
            if v_cell is null or v_cell not between 0 and 35 or v_cell = any (v_chain[: i - 1])
                or (i > 1 and not yawa.link_neighbors(v_chain[i - 1], v_cell))
                or (v_board[v_cell + 1] <> c_chest and v_kind <> c_chest and v_board[v_cell + 1] <> v_kind) then
                return null;
            end if;
            if v_kind = c_chest then
                v_kind := v_board[v_cell + 1];
            end if;
        end loop;

        -- Zincir ve zincirdeki sandıkların çevresi patlar.
        v_burst := array_fill(false, array[36]);
        foreach v_cell in array v_chain loop
            v_burst[v_cell + 1] := true;
            if v_board[v_cell + 1] = c_chest then
                for other in 0 .. 35 loop
                    v_burst[other + 1] := v_burst[other + 1] or yawa.link_neighbors(v_cell, other);
                end loop;
            end if;
        end loop;
        for i in 1 .. 36 loop
            continue when not v_burst[i];
            -- Sandık zincirin malı sayılır.
            v_picked := case when v_board[i] = c_chest then v_kind else v_board[i] end;
            v_board[i] := null;
            if v_wanted[v_picked + 1] > 0 then
                v_wanted[v_picked + 1] := v_wanted[v_picked + 1] - 1;
                v_left := v_left - 1;
            end if;
        end loop;
        if cardinality(v_chain) >= 6 then
            v_board[v_chain[cardinality(v_chain)] + 1] := c_chest;
        end if;

        -- Mallar aşağı düşer, boşalan yerlere üstten yenisi gelir.
        for v_column in 0 .. 5 loop
            v_target := 5;
            for v_row in reverse 5 .. 0 loop
                v_picked := v_board[v_row * 6 + v_column + 1];
                if v_picked is not null then
                    v_board[v_target * 6 + v_column + 1] := v_picked;
                    v_target := v_target - 1;
                end if;
            end loop;
            for v_row in reverse v_target .. 0 loop
                select n.p_state, n.p_value into v_state, v_picked from yawa.next_int(v_state, 5) n;
                v_board[v_row * 6 + v_column + 1] := v_picked;
            end loop;
        end loop;

        v_moves := v_moves - 1;
        if not yawa.link_has_move(v_board) then
            select d.p_state, d.p_board into v_state, v_board from yawa.link_deal(v_state) d;
        end if;
    end loop;

    if v_left > 0 and v_moves > 0 then
        return null;
    end if;
    return (v_needed - v_left)::numeric / v_needed * 0.8
        + case when v_left = 0 then v_moves::numeric / c_moves * 0.2 else 0 end;
end;
$$;
