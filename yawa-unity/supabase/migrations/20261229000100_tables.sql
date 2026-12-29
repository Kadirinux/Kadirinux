-- Yawa çevrimiçi pazarı, 1/6: tablolar.
-- Bütün tablolar dışarı kapalı "yawa" şemasındadır. Oyun yalnızca 6. dosyadaki public
-- fonksiyonları çağırabilir; tabloları ne okuyabilir ne değiştirebilir.

create schema if not exists yawa;
revoke all on schema yawa from public;

-- Denge sayıları. Adları EconomyConfig.cs ile eştir; değerlerin aynı kaldığını OnlineTests denetler.
create table yawa.settings (
    key   text primary key,
    value numeric not null
);

create table yawa.world (
    only_row      boolean primary key default true check (only_row),
    season        integer not null default 1,
    season_starts timestamptz not null,
    season_ends   timestamptz not null,
    tax_rounds    integer not null default 0,
    last_tick     timestamptz not null,
    last_hour     timestamptz not null,
    last_news     timestamptz not null,
    -- Testlerde zamanı ileri sarmak içindir; canlıda sıfır kalır.
    clock_offset  interval not null default interval '0',
    check (season_ends > season_starts)
);

create table yawa.bots (
    name                text primary key,
    activity_per_hour   numeric not null,
    ask_ratio           numeric not null,
    spend_ratio         numeric not null,
    news_trust          numeric not null,
    brand_appetite      numeric not null,
    max_brands          integer not null,
    favorite_price      numeric not null,
    brand_product_name  text not null
);

create table yawa.traders (
    id           uuid primary key default gen_random_uuid(),
    -- Botlarda boştur. Dışarıya verilmez; oyuncular birbirini id ile tanır.
    user_id      uuid unique references auth.users (id) on delete cascade,
    bot_name     text unique references yawa.bots (name),
    name         text not null,
    name_key     text not null unique,
    balance      numeric(14, 2) not null default 0 check (balance >= 0),
    season_score numeric(16, 2) not null default 0,
    last_day     date,
    -- Sıradaki yan oyun elinin tohumu. El bitmeden değişmez; çıkıp girerek iyi tahta aranamaz.
    side_game_seed numeric(20, 0) not null,
    last_seen    timestamptz not null,
    created_at   timestamptz not null,
    check ((user_id is null) <> (bot_name is null))
);
create index traders_score on yawa.traders (season_score desc, id);
create index traders_seen on yawa.traders (last_seen);

create table yawa.products (
    id              text primary key,
    name            text not null,
    name_key        text not null unique,
    category        text not null check (category in ('basic', 'brand', 'collectible')),
    base_price      numeric(14, 2) not null check (base_price > 0),
    current_price   numeric(14, 2) not null check (current_price > 0),
    daily_customers numeric not null default 0,
    daily_quota     integer not null default 0,
    creator_id      uuid references yawa.traders (id) on delete set null,
    icon_key        text not null default '',
    recent_supply   numeric not null default 0 check (recent_supply >= 0),
    recent_demand   numeric not null default 0 check (recent_demand >= 0),
    sort_order      serial
);
create index products_creator on yawa.products (creator_id);

create table yawa.price_history (
    product_id  text not null references yawa.products (id) on delete cascade,
    recorded_at timestamptz not null,
    price       numeric(14, 2) not null,
    primary key (product_id, recorded_at)
);

create table yawa.inventory (
    trader_id    uuid not null references yawa.traders (id) on delete cascade,
    product_id   text not null references yawa.products (id) on delete cascade,
    quantity     integer not null check (quantity > 0),
    average_cost numeric(18, 6) not null check (average_cost >= 0),
    primary key (trader_id, product_id)
);
create index inventory_product on yawa.inventory (product_id);

create table yawa.quota_usage (
    trader_id  uuid not null references yawa.traders (id) on delete cascade,
    product_id text not null references yawa.products (id) on delete cascade,
    day        date not null,
    used       integer not null check (used > 0),
    primary key (trader_id, product_id, day)
);

-- Eski sezonun tacı yeni sezonun sıralamasına katılmasın diye alımlar sezonuyla tutulur.
create table yawa.season_collectibles (
    trader_id  uuid not null references yawa.traders (id) on delete cascade,
    season     integer not null,
    product_id text not null references yawa.products (id) on delete cascade,
    quantity   integer not null check (quantity >= 0),
    primary key (trader_id, season, product_id)
);

create table yawa.listings (
    id         uuid primary key default gen_random_uuid(),
    seller_id  uuid not null references yawa.traders (id) on delete cascade,
    product_id text not null references yawa.products (id) on delete cascade,
    quantity   integer not null check (quantity > 0),
    unit_price numeric(14, 2) not null check (unit_price > 0),
    unit_cost  numeric(18, 6) not null,
    unit_fee   numeric(18, 6) not null,
    created_at timestamptz not null
);
create index listings_product_price on yawa.listings (product_id, unit_price);
create index listings_seller on yawa.listings (seller_id);

-- Para teklif verilirken değil kabul anında çekilir; alıcı beklerken ticarete devam eder.
create table yawa.offers (
    id         uuid primary key default gen_random_uuid(),
    listing_id uuid not null references yawa.listings (id) on delete cascade,
    buyer_id   uuid not null references yawa.traders (id) on delete cascade,
    quantity   integer not null check (quantity > 0),
    unit_price numeric(14, 2) not null check (unit_price > 0),
    created_at timestamptz not null,
    unique (listing_id, buyer_id)
);
create index offers_buyer on yawa.offers (buyer_id);

create table yawa.follows (
    follower_id uuid not null references yawa.traders (id) on delete cascade,
    followed_id uuid not null references yawa.traders (id) on delete cascade,
    primary key (follower_id, followed_id),
    check (follower_id <> followed_id)
);
create index follows_followed on yawa.follows (followed_id);

create table yawa.blocks (
    blocker_id uuid not null references yawa.traders (id) on delete cascade,
    blocked_id uuid not null references yawa.traders (id) on delete cascade,
    primary key (blocker_id, blocked_id),
    check (blocker_id <> blocked_id)
);
create index blocks_blocked on yawa.blocks (blocked_id);

create table yawa.comments (
    id         uuid primary key default gen_random_uuid(),
    listing_id uuid not null references yawa.listings (id) on delete cascade,
    author_id  uuid not null references yawa.traders (id) on delete cascade,
    reply_to   uuid references yawa.comments (id) on delete cascade,
    body       text not null,
    is_hidden  boolean not null default false,
    created_at timestamptz not null
);
create index comments_listing on yawa.comments (listing_id, created_at);
create index comments_reply on yawa.comments (reply_to);
create index comments_author on yawa.comments (author_id, created_at);

create table yawa.comment_reports (
    comment_id  uuid not null references yawa.comments (id) on delete cascade,
    reporter_id uuid not null references yawa.traders (id) on delete cascade,
    primary key (comment_id, reporter_id)
);
create index comment_reports_reporter on yawa.comment_reports (reporter_id);

create table yawa.orders (
    id           uuid primary key default gen_random_uuid(),
    trader_id    uuid not null references yawa.traders (id) on delete cascade,
    day          date not null,
    product_id   text not null references yawa.products (id) on delete cascade,
    quantity     integer not null check (quantity > 0),
    reward       numeric(14, 2) not null check (reward > 0),
    is_completed boolean not null default false
);
create index orders_trader_day on yawa.orders (trader_id, day);

create table yawa.side_game_days (
    trader_id uuid not null references yawa.traders (id) on delete cascade,
    day       date not null,
    earned    numeric(14, 2) not null check (earned >= 0),
    primary key (trader_id, day)
);

create table yawa.news_templates (
    headline   text primary key,
    product_id text references yawa.products (id) on delete cascade,
    kind       text not null check (kind in ('scarcity', 'glut', 'demand_boom', 'demand_drop', 'neutral'))
);

create table yawa.news (
    id         uuid primary key default gen_random_uuid(),
    headline   text not null,
    product_id text references yawa.products (id) on delete cascade,
    kind       text not null,
    impact     numeric not null,
    created_at timestamptz not null
);

-- Oyuncuya gösterilecek haberler: satış, teklif, takipçi, vergi. trader_id boşsa herkese.
create table yawa.events (
    id              bigint generated always as identity primary key,
    trader_id       uuid references yawa.traders (id) on delete cascade,
    type            text not null,
    product_id      text references yawa.products (id) on delete set null,
    quantity        integer not null default 0,
    amount          numeric(14, 2) not null default 0,
    profit          numeric(14, 2) not null default 0,
    counterparty_id uuid references yawa.traders (id) on delete set null,
    note            text,
    created_at      timestamptz not null
);
create index events_trader on yawa.events (trader_id, id);
create index events_created on yawa.events (created_at);

-- Paranın nereden gelip nereye gittiği. Bir sezondaki satırların toplamı her zaman bakiyeye eşittir;
-- eşit değilse biri bakiyeyi kurallar dışında değiştirmiştir (yawa.health denetler).
create table yawa.ledger (
    trader_id uuid not null references yawa.traders (id) on delete cascade,
    season    integer not null,
    flow      text not null,
    total     numeric(16, 2) not null,
    primary key (trader_id, season, flow)
);

-- Bağlantı kopunca telefon aynı isteği yeniden yollar; kimliği burada varsa iş ikinci kez yapılmaz.
create table yawa.command_log (
    trader_id  uuid not null references yawa.traders (id) on delete cascade,
    request_id uuid not null,
    result     jsonb not null,
    created_at timestamptz not null default clock_timestamp(),
    primary key (trader_id, request_id)
);
create index command_log_recent on yawa.command_log (trader_id, created_at);

create table yawa.season_results (
    season    integer not null,
    rank      integer not null,
    trader_id uuid references yawa.traders (id) on delete set null,
    score     numeric(16, 2) not null,
    primary key (season, rank)
);
create index season_results_trader on yawa.season_results (trader_id);

create table yawa.bot_errors (
    id         bigint generated always as identity primary key,
    bot_name   text not null,
    message    text not null,
    created_at timestamptz not null default clock_timestamp()
);

-- İkinci kilit: şema yanlışlıkla dışarı açılsa bile politikasız RLS hiçbir satırı göstermez.
do $$
declare
    v_table text;
begin
    for v_table in select tablename from pg_catalog.pg_tables where schemaname = 'yawa' loop
        execute format('alter table yawa.%I enable row level security', v_table);
    end loop;
end;
$$;
