# Uygulamayı açar, tur.js'in yazdığı işaretleri izler ve her işarette ekran görüntüsü alır. Yalnızca deneme derlemesi.
import re, subprocess, sys, time
ID, BOY, APP, D = sys.argv[1], sys.argv[2], 'com.umitgonca.holdingarenasi', '/tmp/shots/'
def cek(ad):
    r = subprocess.run(['xcrun', 'simctl', 'io', ID, 'screenshot', D + ad + '.png'], capture_output=True, text=True)
    print(('resim ' if r.returncode == 0 else 'RESIM ALINAMADI ') + ad, flush=True); return r.returncode == 0
f = open(D + 'konsol-' + BOY + '.txt', 'wb')
p = subprocess.Popen(['xcrun', 'simctl', 'launch', '--console-pty', ID, APP], stdin=subprocess.DEVNULL, stdout=f, stderr=subprocess.STDOUT)
bas = son = time.time(); gor = set(); yaz = set(); bitti = False
while time.time() - bas < 540 and not bitti:
    t = open(D + 'konsol-' + BOY + '.txt', encoding='utf-8', errors='replace').read()
    for m in re.findall(r'TURNOT:([^\r\n]+)', t):
        if m not in yaz: yaz.add(m); print('  not', m, flush=True)
    for m in re.findall(r'TUR:([a-z0-9-]+):', t):
        if m not in gor: gor.add(m); son = time.time(); cek(BOY + '-' + m)
    bitti = 'TURBITTI:' in t
    if time.time() - son > 130: break
    time.sleep(0.4)
if not gor:
    print('ISARET GELMEDI, sureli cekim', flush=True)
    for i in range(1, 9): cek(f'{BOY}-sureli-{i}'); time.sleep(6)
subprocess.run(['xcrun', 'simctl', 'terminate', ID, APP], capture_output=True)
p.terminate(); print('TUR BITTI' if bitti else 'TUR YARIM KALDI', len(gor), 'ekran', flush=True)
