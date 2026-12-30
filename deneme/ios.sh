#!/bin/bash
# Kullanım: ios.sh <kucuk|buyuk> <sonuç klasörü> <eski|yeni>  (eski: iOS 18.x, yoksa 26.4 öncesi)
set -e; BOY=$1; D=$2; SUR=${3:-yeni}; K=$(cd "$(dirname "$0")" && pwd); A=/tmp/Deneme.app; mkdir -p "$D"
if [ ! -d $A ]; then mkdir -p $A; cp "$K/ios/Info.plist" $A/; xcrun --sdk iphonesimulator swiftc -sdk "$(xcrun --sdk iphonesimulator --show-sdk-path)" -target "$(uname -m)-apple-ios16.0-simulator" -O "$K/ios/main.swift" -o $A/Deneme; codesign -f -s - $A; fi
ID=$(python3 - "$BOY" "$SUR" "$D" <<'P'
import json, re, subprocess, sys
d = json.loads(subprocess.check_output(['xcrun', 'simctl', 'list', '-j'])); l = []
for r in d['runtimes']:
    if not r.get('isAvailable') or 'iOS' not in r['identifier']: continue
    v = tuple(int(x) for x in r['version'].split('.')[:2])
    for t in r.get('supportedDeviceTypes') or d['devicetypes']:
        n = re.fullmatch(r'iPhone (?:(\d+)(e| Pro Max| Pro)?|SE \(3rd generation\))', t['name'])
        if n: l.append((v, int(n[1] or 14), n[2] or ('' if n[1] else 'se'), t['name'], t['identifier'], r['identifier']))
hep = sorted({x[0] for x in l}); print('KURULU iOS', hep, file=sys.stderr)
v = hep[-1]
if sys.argv[2] == 'eski': v = ([x for x in hep if x[0] <= 18] or [x for x in hep if x < (26, 4)] or hep)[-1]
l = [x for x in l if x[0] == v]
s = sorted(l, key=lambda x: (x[2] not in ('se', 'e'), x[2] != ('se' if sys.argv[2] == 'eski' else 'e'), -x[1]))[0] if sys.argv[1] == 'kucuk' else max([x for x in l if x[2] == ' Pro'] or l)
print('SECILEN', s[3], 'iOS', '.'.join(map(str, v)), file=sys.stderr); open(sys.argv[3] + '/cihaz.txt', 'w').write(s[3] + ' iOS ' + '.'.join(map(str, v)) + '\n')
print(subprocess.check_output(['xcrun', 'simctl', 'create', 'deneme-' + sys.argv[1], s[4], s[5]], text=True).strip())
P
)
xcrun simctl boot "$ID"; xcrun simctl bootstatus "$ID" -b > /dev/null; xcrun simctl install "$ID" $A
python3 "$K/sunucu.py" ios "$ID" "$D" & S=$!; sleep 2
xcrun simctl launch "$ID" com.umitgonca.telefondeneme
for i in $(seq 1 180); do [ -f "$D/bitti" ] && break; sleep 4; done
kill $S; xcrun simctl shutdown "$ID" || true; [ -f "$D/bitti" ] && echo "TUR BITTI $BOY" || echo "TUR YARIM $BOY"
