#!/usr/bin/env bash

set -uo pipefail
cd "$(dirname "$0")"

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 ASPNETCORE_ENVIRONMENT=Development
export NVM_DIR="$HOME/.nvm"; [ -s "$NVM_DIR/nvm.sh" ] && . "$NVM_DIR/nvm.sh"
if [ -f .env.local ]; then set -a; . ./.env.local; set +a; fi
mkdir -p .logs
PIDS=()

cleanup() { echo; echo "stopping…"; for pid in "${PIDS[@]}"; do kill "$pid" 2>/dev/null; done; wait 2>/dev/null; exit 0; }
trap cleanup INT TERM

need() { command -v "$1" >/dev/null || { echo "missing: $1"; exit 1; }; }
need dotnet; need node; need pg_isready
pg_isready -q -h localhost || { echo "PostgreSQL is not running: sudo systemctl start postgresql"; exit 1; }
need redis-cli
redis-cli ping >/dev/null 2>&1 || { echo "Redis is not running: sudo systemctl start redis-server"; exit 1; }

start_service() {
  local name=$1 project=$2 url=$3
  echo "  $name  →  $url"
  ASPNETCORE_URLS="$url" dotnet run --project "$project" --no-build --no-launch-profile > ".logs/$name.log" 2>&1 &
  PIDS+=($!)
}

echo "building…"
if ! dotnet build Ayence.sln -v q --nologo > .logs/build.log 2>&1; then echo "build failed — see .logs/build.log"; tail -20 .logs/build.log; exit 1; fi

echo "starting services:"
start_service library  services/library/Ayence.Library.csproj   http://localhost:5101
start_service learning services/learning/Ayence.Learning.csproj http://localhost:5102
start_service identity services/identity/Ayence.Identity.csproj http://localhost:5103
start_service material services/material/Ayence.Material.csproj http://localhost:5104
start_service mcp      services/mcp/Ayence.Mcp.csproj           http://localhost:5105
start_service gateway  services/gateway/Ayence.Gateway.csproj   http://localhost:8080

printf "waiting for gateway"
for _ in $(seq 1 60); do curl -sf -o /dev/null http://localhost:8080/health && { echo " — up"; break; }; printf "."; sleep 0.5; done

echo "  frontend →  http://localhost:5173"
( cd frontend && [ -d node_modules ] || npm install --no-fund --no-audit >/dev/null 2>&1; npm run dev > ../.logs/frontend.log 2>&1 ) &
PIDS+=($!)

echo; echo "ready. http://localhost:5173    (Ctrl+C stops everything; logs in .logs/)"
wait
