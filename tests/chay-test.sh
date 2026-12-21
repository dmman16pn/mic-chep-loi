#!/bin/bash
# Test lõi Mic Chép Lời: máy chủ giả (python) + whisper giả + Codex giả; không gọi mạng thật, không gửi thông báo thật.
set -euo pipefail
cd "$(dirname "$0")/.."
T=$(mktemp -d); trap 'kill $PID 2>/dev/null; rm -rf "$T"' EXIT
echo '{"tokens":{"access_token":"tk","account_id":"acc"}}' > "$T/auth.json"
printf '#!/bin/sh\necho " kiều my ơi, whisper đây"\n' > "$T/whisper"; chmod +x "$T/whisper"
printf '#!/bin/sh\nexit 1\n' > "$T/codex"; chmod +x "$T/codex"
cat > "$T/srv.py" <<'PY'
import http.server, json, sys
class H(http.server.BaseHTTPRequestHandler):
    def do_POST(s):
        s.rfile.read(int(s.headers.get('Content-Length', 0)))
        ok = s.path == '/ok' and s.headers.get('Authorization') == 'Bearer tk' and s.headers.get('ChatGPT-Account-Id') == 'acc' and 'multipart/form-data' in s.headers.get('Content-Type', '')
        b = json.dumps({'text': 'Kiều My ơi, gọi shin su.'}).encode() if ok else b'{}'
        s.send_response(200 if ok else 401); s.send_header('Content-Length', str(len(b))); s.end_headers(); s.wfile.write(b)
    def log_message(s, *a): pass
srv = http.server.HTTPServer(('127.0.0.1', 0), H); print(srv.server_port, flush=True); srv.serve_forever()
PY
python3 "$T/srv.py" > "$T/port" & PID=$!
for i in $(seq 50); do [ -s "$T/port" ] && break; sleep 0.1; done
P=$(cat "$T/port")
swiftc -O app/Loi.swift tests/swift/main.swift -o "$T/test" 2>&1 | grep -v warning || true
MIC_DU_LIEU="$T" MIC_CODEX_AUTH="$T/auth.json" MIC_CODEX_BIN="$T/codex" MIC_WHISPER_BIN="$T/whisper" \
MIC_TRANSCRIBE_URL="http://127.0.0.1:$P/ok" MIC_URL_LOI="http://127.0.0.1:$P/loi" "$T/test"
