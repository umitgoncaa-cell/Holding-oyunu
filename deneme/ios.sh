#!/bin/bash
# Kullanım: ios.sh <kucuk|buyuk> <sonuç klasörü>
set -e; BOY=$1; D=$2; K=$(cd "$(dirname "$0")" && pwd); A=/tmp/Deneme.app; mkdir -p "$D"
if [ ! -d $A ]; then mkdir -p $A; cp "$K/ios/Info.plist" $A/; xcrun --sdk iphonesimulator swiftc -sdk "$(xcrun --sdk iphonesimulator --show-sdk-path)" -target "$(uname -m)-apple-ios16.0-simulator" -O "$K/ios/main.swift" -o $A/Deneme; codesign -f -s - $A; fi
ID=$(python3 - "$BOY" <<'P'
import json, re, subprocess, sys
d = json.loads(subprocess.check_output(['xcrun', 'simctl', 'list', '-j'])); l = []
for r in d['runtimes']:
    if not r.get('isAvailable') or 'iOS' not in r['identifier']: continue
    v = tuple(int(x) for x in r['version'].split('.')[:2])
    for t in r.get('supportedDeviceTypes') or d['devicetypes']:
        n = re.fullmatch(r'iPhone (?:(\d+)(e| Pro Max| Pro)?|SE \(3rd generation\))', t['name'])
        if n: l.append((v, int(n[1] or 14), n[2] or ('' if n[1] else 'se'), t['name'], t['identifier'], r['identifier']))
v = max(x[0] for x in l); l = [x for x in l if x[0] == v]
s = sorted(l, key=lambda x: (x[2] != 'se', x[2] != 'e', -x[1]))[0] if sys.argv[1] == 'kucuk' else max([x for x in l if x[2] == ' Pro'] or l)
print('SECILEN', s[3], 'iOS', '.'.join(map(str, v)), file=sys.stderr)
print(subprocess.check_output(['xcrun', 'simctl', 'create', 'deneme-' + sys.argv[1], s[4], s[5]], text=True).strip())
P
)
xcrun simctl boot "$ID"; xcrun simctl bootstatus "$ID" -b > /dev/null; xcrun simctl install "$ID" $A
python3 "$K/sunucu.py" ios "$ID" "$D" & S=$!; sleep 2
xcrun simctl launch "$ID" com.umitgonca.telefondeneme
for i in $(seq 1 90); do [ -f "$D/bitti" ] && break; sleep 4; done
kill $S; xcrun simctl shutdown "$ID" || true; [ -f "$D/bitti" ] && echo "TUR BITTI $BOY" || echo "TUR YARIM $BOY"
