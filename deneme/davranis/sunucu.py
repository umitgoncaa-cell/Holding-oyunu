# Davranış denemesi sunucusu: sahte veriyle çalışan oyunu sunar; XCUITest ile sayfa arasında dosya üzerinden komut taşır.
import json, os, subprocess, sys, threading, time
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs, unquote
KIM, K, PORT = sys.argv[1], sys.argv[2], int(sys.argv[3])  # simülatör kimliği (ya da yerel), haberleşme klasörü, kapı
BU = os.path.dirname(os.path.abspath(__file__)); OYUN = os.path.dirname(BU) + '/oyun'; DEPO = os.path.dirname(os.path.dirname(BU))
for d in ('komut', 'cevap', 'makine'): os.makedirs(f'{K}/{d}', exist_ok=True)
SON, L = {}, threading.Lock()  # her sayfa türü için en son açılan sayfa
def oku(p):
    try: return json.load(open(p, encoding='utf-8'))
    except Exception: return None
def makine():  # testin bilgisayarda yapılmasını istediği tek iş: adresi Safari'de açmak
    while True:
        for f in sorted(os.listdir(K + '/makine')):
            if not f.endswith('.json'): continue
            o = oku(f'{K}/makine/{f}'); os.remove(f'{K}/makine/{f}')
            if o and o.get('ac', '').startswith(f'http://localhost:{PORT}/'):
                r = subprocess.run(['xcrun', 'simctl', 'openurl', KIM, o['ac']], capture_output=True, text=True); print('openurl', r.returncode, r.stderr[:200], flush=True)
        time.sleep(.3)
class H(SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
    def translate_path(self, path):
        p = unquote(urlparse(path).path).lstrip('/')
        if '..' in p: return BU + '/yok'
        for k in (BU, OYUN):
            if p and os.path.isfile(f'{k}/{p}'): return f'{k}/{p}'
        return f'{DEPO}/{p}'
    def ver(self, s, tur='text/plain'):
        b = s.encode(); self.send_response(200); self.send_header('Content-Type', tur + '; charset=utf-8'); self.send_header('Cache-Control', 'no-store'); self.send_header('Content-Length', str(len(b))); self.end_headers(); self.wfile.write(b)
    def do_GET(self):
        u = urlparse(self.path); q = {k: v[0] for k, v in parse_qs(u.query).items()}
        if u.path == '/oyun.html':
            s = open(OYUN + '/oyun.html', encoding='utf-8').read(); assert s.count('src="tur.js"') == 1
            return self.ver(s.replace('src="tur.js"', 'src="kopru.js"'), 'text/html')
        if u.path == '/sira':
            k, sid = q.get('k', ''), q.get('sid', '')
            with L:
                if q.get('ilk'): SON[k] = sid
            t = time.time()
            while time.time() - t < 8 and SON.get(k) == sid:
                for f in sorted(os.listdir(K + '/komut')):
                    if not f.endswith('.json') or os.path.exists(f'{K}/cevap/{f}'): continue
                    o = oku(f'{K}/komut/{f}')
                    if o and o['k'] == k and f != q.get('son'): return self.ver(json.dumps({'id': f, 'kod': o['kod']}), 'application/json')
                time.sleep(.05)
            return self.ver('{}' if SON.get(k) == sid else '{"dur":1}', 'application/json')
        return super().do_GET()
    def do_POST(self):
        b = self.rfile.read(int(self.headers.get('Content-Length', 0))); f = os.path.basename(parse_qs(urlparse(self.path).query).get('id', ['x'])[0])
        open(f'{K}/cevap/{f}.y', 'wb').write(b); os.rename(f'{K}/cevap/{f}.y', f'{K}/cevap/{f}'); self.ver('tamam')
threading.Thread(target=makine, daemon=True).start()
ThreadingHTTPServer.daemon_threads = True; ThreadingHTTPServer(('0.0.0.0', PORT), H).serve_forever()
