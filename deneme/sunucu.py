# Telefon denemesi: oyunun sahte veriyle çalışan kopyasını sunar; sayfadaki tur işaret verince telefonun ekran görüntüsünü alır.
import json, os, subprocess, sys, threading, time
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs, unquote
TUR, KIM, D = sys.argv[1], sys.argv[2], sys.argv[3]  # ios|android|yerel, telefonun kimliği, sonuç klasörü
KOK = os.path.dirname(os.path.abspath(__file__)); DEPO = os.path.dirname(KOK); os.makedirs(D, exist_ok=True); KAYIT = open(f'{D}/kayit.txt', 'a', encoding='utf-8'); L = threading.Lock(); N = [0]
adb = lambda *a: subprocess.run(['adb', '-s', KIM, *a], capture_output=True, timeout=60)
def yaz(s):
    print(s, flush=True); KAYIT.write(s + '\n'); KAYIT.flush()
def resim(ad):
    with L:
        N[0] += 1; p = f'{D}/{N[0]:02d}-{ad}.png'
        try:
            if TUR == 'ios': subprocess.run(['xcrun', 'simctl', 'io', KIM, 'screenshot', p], capture_output=True, timeout=60)
            elif TUR == 'android': open(p, 'wb').write(adb('exec-out', 'screencap', '-p').stdout)
        except Exception as e: yaz('RESIM ALINAMADI ' + ad + ' ' + str(e)[:80])
def yap(q):
    is_, x, y = q.get('is', [''])[0], q.get('x', ['0'])[0], q.get('y', ['0'])[0]
    if TUR != 'android': return 'yok'
    if is_ == 'dokun': adb('shell', 'input', 'tap', x, y)
    elif is_ == 'geri': adb('shell', 'input', 'keyevent', '4')
    elif is_ == 'dik': adb('shell', 'settings', 'put', 'system', 'user_rotation', '0')
    elif is_ == 'yatay': adb('shell', 'settings', 'put', 'system', 'user_rotation', '1')
    elif is_ == 'arka': adb('shell', 'input', 'keyevent', '3'); time.sleep(5); adb('shell', 'am', 'start', '-n', 'com.android.chrome/com.google.android.apps.chrome.Main')
    else: return 'yok'
    return 'tamam'
class H(SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
    def translate_path(self, path):
        p = unquote(urlparse(path).path).lstrip('/')
        if '..' in p: return KOK + '/yok'
        a = f'{KOK}/oyun/{p}'; return a if p and os.path.exists(a) else f'{DEPO}/{p}'
    def cevap(self, s):
        b = s.encode(); self.send_response(200); self.send_header('Content-Type', 'text/plain; charset=utf-8'); self.send_header('Content-Length', str(len(b))); self.end_headers(); self.wfile.write(b)
    def do_GET(self):
        u = urlparse(self.path)
        if u.path == '/yap': return self.cevap(yap(parse_qs(u.query)))
        if u.path == '/oyun.html' and not N[0]:
            for s in (1.2, 4): threading.Timer(s, resim, [f'acilis-{s}'.replace('.', '-')]).start()
        return super().do_GET()
    def do_POST(self):
        b = json.loads(self.rfile.read(int(self.headers.get('Content-Length', 0))) or '{}'); yaz('%6.1f sn  %s' % (time.time() - T0, json.dumps(b, ensure_ascii=False)))
        if b.get('resim'): resim(b['resim'])
        self.cevap('tamam')
        if b.get('bitti'): open(f'{D}/bitti', 'w').write('1')
T0 = time.time(); ThreadingHTTPServer(('0.0.0.0', 8791), H).serve_forever()
