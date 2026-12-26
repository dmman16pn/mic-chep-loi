#!/bin/bash
# Test lõi Mic Chép Lời: máy chủ giả (python) + whisper giả + Codex giả; không gọi mạng thật, không gửi thông báo thật.
set -euo pipefail
cd "$(dirname "$0")/.."
T=$(mktemp -d); trap 'kill $PID 2>/dev/null; rm -rf "$T"' EXIT
echo '{"tokens":{"access_token":"tk","account_id":"acc"}}' > "$T/auth.json"
printf '#!/bin/sh\necho " kiều my ơi, whisper đây"\n' > "$T/whisper"; chmod +x "$T/whisper"
printf '#!/bin/sh\nexit 1\n' > "$T/codex"; chmod +x "$T/codex"
python3 tests/may-chu-gia.py > "$T/port" & PID=$!
for i in $(seq 50); do [ -s "$T/port" ] && break; sleep 0.1; done
P=$(cat "$T/port")
swiftc app/Loi.swift app/Phim.swift app/ChonPhim.swift tests/cua-so/main.swift -o "$T/cua-so" 2>&1 | grep -v warning || true
"$T/cua-so"
swiftc -O app/Loi.swift app/Phim.swift tests/swift/main.swift -o "$T/test" 2>&1 | grep -v warning || true
MIC_BO_MAY=chatgpt MIC_CLAUDE_TOKEN="" MIC_CLAUDE_URL="ws://127.0.0.1:$P/ws-ok" MIC_URL_WS_LOI="ws://127.0.0.1:$P/ws-loi" \
MIC_DU_LIEU="$T" MIC_CODEX_AUTH="$T/auth.json" MIC_CODEX_BIN="$T/codex" MIC_WHISPER_BIN="$T/whisper" \
MIC_TRANSCRIBE_URL="http://127.0.0.1:$P/ok" MIC_URL_LOI="http://127.0.0.1:$P/loi" "$T/test"
