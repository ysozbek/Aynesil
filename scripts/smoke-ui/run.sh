#!/usr/bin/env bash
# Arayüz duman testi: ortak bileşenleri gerçek Chrome'da (başsız) dener. Şimdilik: DateInput (tarih / saat alanı).
#   scripts/smoke-ui/run.sh                           # demo_a yöneticisiyle, http://localhost:$FRONTEND_PORT
#   SMOKE_WEB=http://localhost:5173 scripts/smoke-ui/run.sh koordinator@demo-a.test
# Gereksinim: çalışan web + API (docker compose; ön yüz değiştiyse: docker compose up -d --build aynesil-web),
# demo verisi (scripts/demo-seed), Google Chrome, node ≥ 22 (yerleşik WebSocket). Ek paket kurmaz, veri yazmaz.
# Ekran görüntüleri: scripts/smoke-ui/out/.
set -euo pipefail
cd "$(dirname "$0")/../.."
WEB_PORT=$(grep -E '^FRONTEND_PORT=' .env 2>/dev/null | cut -d= -f2 || true); WEB_PORT=${WEB_PORT:-5173}
export SMOKE_WEB="${SMOKE_WEB:-http://localhost:${WEB_PORT}}"
export SMOKE_USER="${1:-admin@demo-a.test}"
export SMOKE_PASSWORD="${DEMO_PASSWORD:-DemoSifre!2026}"
export CHROME_BIN="${CHROME_BIN:-/Applications/Google Chrome.app/Contents/MacOS/Google Chrome}"
node scripts/smoke-ui/date-input.mjs
