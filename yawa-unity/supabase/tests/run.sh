#!/usr/bin/env bash
# Sunucu testleri. Bağlantı PG* ortam değişkenlerinden gelir, örneğin:
#   PGHOST=localhost PGUSER=postgres PGPASSWORD=postgres ./run.sh
# Yalnızca yawa_test_* veritabanlarını silip kurar; canlı projede çalıştırma.
set -euo pipefail
cd "$(dirname "$0")"

fresh_database() {
    psql -q -d postgres -c "drop database if exists $1" -c "create database $1"
    cat supabase_stub.sql ../migrations/*.sql | psql -q -o /dev/null -v ON_ERROR_STOP=1 -1 -d "$1"
}

run_rules() { fresh_database yawa_test_rules && psql -o /dev/null -d yawa_test_rules -f rules_test.sql; }
run_season() { fresh_database yawa_test_season && psql -d yawa_test_season -f season_test.sql; }
run_race() {
    fresh_database yawa_test_race
    psql -q -d yawa_test_race -f race_setup.sql
    # Kilitlenme ya da beklenmeyen hata pgbench'i hata koduyla bitirir.
    pgbench -n -c 12 -j 4 -T "${RACE_SECONDS:-15}" -f race.pgbench yawa_test_race | grep -E 'tps|failed|latency average'
    psql -d yawa_test_race -f race_check.sql
}

# Roller kümede ortaktır; ilk kurulum tek başına koşar ki üçü birden aynı rolü yaratmaya çalışmasın.
run_rules
run_race & race=$!
run_season & season=$!
wait "$race"
wait "$season"
echo "Sunucu testleri geçti."
