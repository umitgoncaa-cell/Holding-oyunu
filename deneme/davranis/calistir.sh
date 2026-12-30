#!/bin/bash
# Kullanım: calistir.sh <sonuç klasörü> <boy...>   boylar: kucuk pro max
K=$(cd "$(dirname "$0")" && pwd); S=$1; shift; mkdir -p "$S" /tmp/dvr; X=/tmp/dvr/proje; A=/tmp/Davranis.app; mkdir -p $A
{ xcodebuild -version; uname -m; xcrun simctl list runtimes; } | tee "$S/makine.txt"
cp "$K/Uygulama.plist" $A/Info.plist
xcrun --sdk iphonesimulator swiftc -sdk "$(xcrun --sdk iphonesimulator --show-sdk-path)" -target "$(uname -m)-apple-ios16.0-simulator" -O "$K/uygulama.swift" -o $A/Davranis 2>&1 | tee "$S/derleme-uygulama.txt"; codesign -f -s - $A
defaults write com.apple.iphonesimulator ConnectHardwareKeyboard -bool false
python3 "$K/proje.py" $X "$K/Davranis.swift"
xcodebuild build-for-testing -project $X/Davranis.xcodeproj -scheme Davranis -sdk iphonesimulator -destination 'generic/platform=iOS Simulator' -derivedDataPath /tmp/dvr/dd ARCHS="$(uname -m)" > "$S/derleme-test.txt" 2>&1 || { grep -E 'error|FAILED' "$S/derleme-test.txt" | head -30; tail -20 "$S/derleme-test.txt"; exit 1; }
tail -3 "$S/derleme-test.txt"; T=$(ls /tmp/dvr/dd/Build/Products/*.xctestrun | head -1)
for BOY in "$@"; do
  D="$S/$BOY"; mkdir -p "$D"; rm -rf /tmp/dvr/komut /tmp/dvr/cevap /tmp/dvr/makine
  ID=$(python3 - "$BOY" 2> "$D/cihaz.txt" <<'P'
import json, re, subprocess, sys
d = json.loads(subprocess.check_output(['xcrun', 'simctl', 'list', '-j'])); l = []
sdk = tuple(int(x) for x in subprocess.check_output(['xcrun', '--sdk', 'iphonesimulator', '--show-sdk-version'], text=True).strip().split('.')[:2])
for r in d['runtimes']:
    if not r.get('isAvailable') or 'iOS' not in r['identifier']: continue
    v = tuple(int(x) for x in r['version'].split('.')[:2])
    if v > sdk: continue
    for t in r.get('supportedDeviceTypes') or d['devicetypes']:
        n = re.fullmatch(r'iPhone (?:(\d+)(e| Pro Max| Pro)?|SE \(3rd generation\))', t['name'])
        if n: l.append((v, int(n[1] or 14), n[2] or ('' if n[1] else 'se'), t['name'], t['identifier'], r['identifier']))
on = lambda v: (2, v) if v[0] == 18 else (1, v) if v <= (26, 3) else (0, tuple(-i for i in v))  # önce iOS 18.x, sonra 26.3 ve altı
v = max({x[0] for x in l}, key=on); l = [x for x in l if x[0] == v]; b = sys.argv[1]
s = sorted(l, key=lambda x: (x[2] != 'se', x[2] != 'e', -x[1]))[0] if b == 'kucuk' else max([x for x in l if x[2] == (' Pro Max' if b == 'max' else ' Pro')] or l)
print('SECILEN', s[3], 'iOS', '.'.join(map(str, v)), file=sys.stderr)
print(subprocess.check_output(['xcrun', 'simctl', 'create', 'davranis-' + b, s[4], s[5]], text=True).strip())
P
)
  cat "$D/cihaz.txt"; xcrun simctl boot "$ID"; xcrun simctl bootstatus "$ID" -b > /dev/null
  xcrun simctl spawn "$ID" defaults write com.apple.keyboard.preferences DidShowContinuousPathIntroduction -bool true
  xcrun simctl install "$ID" $A
  python3 "$K/sunucu.py" "$ID" /tmp/dvr 8791 > "$D/sunucu.txt" 2>&1 & P=$!; sleep 2
  curl -s -o /dev/null -w 'sunucu %{http_code}\n' http://localhost:8791/oyun.html
  TEST_RUNNER_SONUC="$D" xcodebuild test-without-building -xctestrun "$T" -destination "id=$ID" -derivedDataPath /tmp/dvr/dd2 -resultBundlePath "/tmp/dvr/$BOY.xcresult" > "$D/test.txt" 2>&1 & X1=$!
  for i in $(seq 1 150); do kill -0 $X1 2>/dev/null || break; sleep 10; done; kill $X1 2>/dev/null && echo "SURE DOLDU $BOY"; wait $X1 2>/dev/null
  grep -E 'KAYIT|Test Case|error:' "$D/test.txt" | cut -c1-300 | tail -40; tail -60 "$D/test.txt" | cut -c1-400 > "$D/test-son.txt"; rm "$D/test.txt"
  [ -d /tmp/dvr/sonuc ] && mv /tmp/dvr/sonuc "$D/yedek"
  kill $P; wait $P 2>/dev/null; xcrun simctl shutdown "$ID"; ls "$D" | wc -l
done
