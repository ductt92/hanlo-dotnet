#!/usr/bin/env bash
# Vercel chạy script này: build app React Hán Lộ và giao diện Vue của mini-erp vào deploy/out
#   /                    trang giới thiệu (deploy/site)
#   /hoc-tieng-trung/    Hán Lộ (React)
#   /mini-erp/           Mini ERP (Vue 3)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/deploy/out"
rm -rf "$OUT" && mkdir -p "$OUT"
cp -r "$ROOT/deploy/site/." "$OUT/"

(cd "$ROOT/frontend" && npm ci --no-audit --no-fund && npm run build)
cp -r "$ROOT/frontend/app/dist" "$OUT/hoc-tieng-trung"

TMP="$(mktemp -d)"
git clone --depth 1 https://github.com/ductt92/mini-erp-inventory.git "$TMP/mini-erp"
(cd "$TMP/mini-erp/frontend" && npm ci --no-audit --no-fund && VITE_BASE=/mini-erp/ npm run build)
cp -r "$TMP/mini-erp/frontend/dist" "$OUT/mini-erp"
