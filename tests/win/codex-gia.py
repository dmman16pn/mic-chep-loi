# Codex giả cho test Windows: nói chuyện như `codex app-server`. CODEX_GIA = ok | hong | tat
import json, os, sys, time
che_do = os.environ.get('CODEX_GIA', 'ok')
def ra(o): sys.stdout.write(json.dumps(o) + '\n'); sys.stdout.flush()
for dong in sys.stdin.buffer:
    try: e = json.loads(dong.decode('utf-8'))
    except ValueError: continue   # dòng BOM / dòng trống đầu tiên
    m = e.get('method')
    if m == 'initialize': ra({'id': e['id'], 'result': {}})
    elif m == 'account/read':
        json.dump({'tokens': {'access_token': 'tk', 'account_id': 'acc'}}, open(os.environ['MIC_CODEX_AUTH'], 'w')); ra({'id': e['id'], 'result': {}})
    elif m == 'account/login/start':
        if che_do == 'tat': sys.stderr.write('loi gia: khong mo duoc cong 1455\n'); sys.stderr.flush(); sys.exit(1)
        ra({'id': e['id'], 'result': {'type': 'chatgpt', 'loginId': 'x', 'authUrl': 'https://auth.openai.com/gia'}}); time.sleep(0.3)
        if che_do == 'ok': json.dump({'tokens': {'access_token': 'tk', 'account_id': 'acc'}}, open(os.environ['MIC_CODEX_AUTH'], 'w'))
        ra({'method': 'account/login/completed', 'params': {'loginId': 'x', 'success': che_do == 'ok', 'error': None if che_do == 'ok' else 'nguoi dung huy'}})
