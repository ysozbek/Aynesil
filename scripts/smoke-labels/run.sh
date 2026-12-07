#!/usr/bin/env bash
# Referans etiketi denetimi: API yanıtlarında etiket/ad alanlarına ref_value kodu sızmış mı?
#   scripts/smoke-labels/run.sh                     # demo_a yöneticisiyle
#   scripts/smoke-labels/run.sh koordinator@demo-a.test
# Gereksinim: çalışan API + DB (docker compose), demo verisi (scripts/demo-seed), node ≥ 20. Veri yazmaz.
set -euo pipefail
cd "$(dirname "$0")/../.."
API_PORT=$(grep -E '^API_PORT=' .env 2>/dev/null | cut -d= -f2 || true); API_PORT=${API_PORT:-5000}
API="${SMOKE_API:-http://localhost:${API_PORT}/api}"
USER_NAME="${1:-admin@demo-a.test}"; PASS="${DEMO_PASSWORD:-DemoSifre!2026}"
CODES=$(mktemp); trap 'rm -f "$CODES"' EXIT
docker exec aynesil-db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -At -F"|" -c "select rt.code, v.code from ref.ref_value v join ref.ref_type rt on rt.id = v.ref_type_id"' > "$CODES"
node scripts/smoke-labels/scan.mjs scripts/smoke-api/endpoints.json "$CODES" "$API" "$USER_NAME" "$PASS"
