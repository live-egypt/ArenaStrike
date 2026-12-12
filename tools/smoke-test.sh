#!/usr/bin/env bash
# Start the real server, run the real wire-protocol smoke test, stop the server.
# Used by CI and by developers. Exit code is the smoke test's exit code.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build src/ArenaStrike.Server/ArenaStrike.Server.csproj -c Release --nologo -v q
WebSocket__AllowedOrigins=https://allowed.example dotnet run --project src/ArenaStrike.Server/ArenaStrike.Server.csproj -c Release --no-build > /tmp/arenastrike-server.log 2>&1 &
SERVER_PID=$!
cleanup() {
  status=$?
  kill "$SERVER_PID" 2>/dev/null || true
  if [ "$status" -ne 0 ]; then
    echo "SMOKE DIAGNOSTICS: server log (last 100 lines)"
    tail -n 100 /tmp/arenastrike-server.log || true
  fi
}
trap cleanup EXIT
# Wait for /health (max 30 s).
for i in $(seq 1 30); do
  if ! kill -0 "$SERVER_PID" 2>/dev/null; then
    echo "SMOKE FAIL: server process exited unexpectedly"
    cat /tmp/arenastrike-server.log
    exit 1
  fi
  if curl -fsS http://localhost:8080/health > /dev/null 2>&1; then
    break
  fi
  sleep 1
done
curl -fsS http://localhost:8080/health > /dev/null
curl -fsS http://localhost:8080/api/info
echo ""
python3 tools/smoke-test.py
echo "Smoke test passed. Server log:"
tail -n 20 /tmp/arenastrike-server.log
