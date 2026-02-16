#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
API_URL="http://localhost:5013"
LOG_FILE="${ROOT_DIR}/.smoke-api.log"

cleanup() {
  if [[ -n "${API_PID:-}" ]] && kill -0 "$API_PID" 2>/dev/null; then
    kill "$API_PID" || true
    wait "$API_PID" 2>/dev/null || true
  fi
}

trap cleanup EXIT

cd "$ROOT_DIR"

echo "[1/6] Starting Elasticsearch + Redis..."
docker info >/dev/null
docker compose up -d --quiet-pull >/dev/null

echo "[2/6] Waiting for Elasticsearch..."
for _ in $(seq 1 60); do
  if curl -fsS "http://localhost:9200" >/dev/null 2>&1; then
    break
  fi
  sleep 2
done

if ! curl -fsS "http://localhost:9200" >/dev/null 2>&1; then
  echo "Elasticsearch did not become ready in time" >&2
  exit 1
fi

echo "[3/6] Waiting for Redis..."
for _ in $(seq 1 30); do
  if docker exec zgjedhjet-redis redis-cli ping | grep -q PONG; then
    break
  fi
  sleep 1
done

if ! docker exec zgjedhjet-redis redis-cli ping | grep -q PONG; then
  echo "Redis did not become ready in time" >&2
  exit 1
fi

docker exec zgjedhjet-redis redis-cli DEL zgjedhjet:suggestions:komuna >/dev/null

echo "[4/6] Building API..."
dotnet build Zgjedhjet.Api/Zgjedhjet.Api.csproj >/dev/null

echo "[5/6] Starting API..."
ASPNETCORE_ENVIRONMENT=Development dotnet run --project Zgjedhjet.Api/Zgjedhjet.Api.csproj --no-build --urls "$API_URL" >"$LOG_FILE" 2>&1 &
API_PID=$!

for _ in $(seq 1 40); do
  if curl -fsS "$API_URL/openapi/v1.json" >/dev/null 2>&1; then
    break
  fi
  sleep 1
done

if ! curl -fsS "$API_URL/openapi/v1.json" >/dev/null 2>&1; then
  echo "API did not become ready in time" >&2
  tail -n 80 "$LOG_FILE" || true
  exit 1
fi

echo "[6/6] Running endpoint checks..."

IMPORT_RESULT="$(curl -fsS -X POST "$API_URL/api/ZgjedhjetElasticSearch/importo")"
echo "Import result: $IMPORT_RESULT"

SEARCH_RESULT="$(curl -fsS "$API_URL/api/ZgjedhjetElasticSearch/te-dhenat")"
TOTAL_RECORDS="$(echo "$SEARCH_RESULT" | jq -r '.totalRecords')"
if [[ "$TOTAL_RECORDS" == "null" || "$TOTAL_RECORDS" -le 0 ]]; then
  echo "Search endpoint failed. Response: $SEARCH_RESULT" >&2
  exit 1
fi
echo "Search totalRecords: $TOTAL_RECORDS"

SUGGEST_RESULT="$(curl -fsS "$API_URL/api/ZgjedhjetElasticSearch/sugjero-komuna?query=pri&top=5")"
SUGGEST_COUNT="$(echo "$SUGGEST_RESULT" | jq 'length')"
if [[ "$SUGGEST_COUNT" -lt 1 ]]; then
  echo "Suggest endpoint failed. Response: $SUGGEST_RESULT" >&2
  exit 1
fi
echo "Suggest result: $SUGGEST_RESULT"

STATS_RESULT="$(curl -fsS "$API_URL/api/ZgjedhjetElasticSearch/statistika-komuna?top=5")"
STATS_COUNT="$(echo "$STATS_RESULT" | jq 'length')"
if [[ "$STATS_COUNT" -lt 1 ]]; then
  echo "Stats endpoint failed. Response: $STATS_RESULT" >&2
  exit 1
fi
echo "Stats result: $STATS_RESULT"

echo "Smoke test passed."
