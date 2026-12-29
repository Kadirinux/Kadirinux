#!/usr/bin/env bash
# Oyunun C# istemcisini gerçek SQL'e karşı dener: PostgreSQL + PostgREST + .NET 8.
#   PGHOST=localhost PGUSER=postgres PGPASSWORD=postgres POSTGREST=/yol/postgrest ./run_e2e.sh
# Yalnızca yawa_test_e2e veritabanını silip kurar; canlı projede çalıştırma.
set -euo pipefail
cd "$(dirname "$0")"
database=yawa_test_e2e
port="${E2E_PORT:-3917}"

psql -q -d postgres -c "drop database if exists $database" -c "create database $database"
cat supabase_stub.sql ../migrations/*.sql e2e_setup.sql | psql -q -o /dev/null -v ON_ERROR_STOP=1 -1 -d "$database"

# Anahtar her koşuda yeniden üretilir ve hiçbir yere yazılmaz.
YAWA_E2E_JWT_SECRET="$(head -c 32 /dev/urandom | base64 | tr -d '\n')"
export YAWA_E2E_JWT_SECRET YAWA_E2E_URL="http://127.0.0.1:$port"
PGDATABASE="$database" PGRST_DB_SCHEMAS=public PGRST_DB_ANON_ROLE=anon PGRST_JWT_SECRET="$YAWA_E2E_JWT_SECRET" \
    PGRST_SERVER_HOST=127.0.0.1 PGRST_SERVER_PORT="$port" PGRST_LOG_LEVEL=crit PGRST_DB_URI="postgresql://" \
    "${POSTGREST:-postgrest}" & server=$!
trap 'kill "$server" 2>/dev/null || true' EXIT
for _ in $(seq 50); do
    curl -sf --noproxy 127.0.0.1 -o /dev/null -X POST "$YAWA_E2E_URL/rpc/test_sign_up" && break
    sleep 0.2
done

dotnet test "../../Assets/Features/Online/Tests~/Yawa.Online.Tests.csproj" --nologo --filter TestCategory=EndToEnd
