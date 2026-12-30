#!/bin/bash
# Kullanım: android.sh <cihaz profili> <sonuç klasörü>
# Sanal telefonun yazılım çizicisi 30 Aralık 2026'da çöktü; bu yüzden çiziciler sırayla denenir, turu bitiren ilki yeter. 3B (WebGL) kapalıdır.
P=$1; ANA=$2; K=$(cd "$(dirname "$0")" && pwd); mkdir -p "$ANA"; SDK=${ANDROID_HOME:-$ANDROID_SDK_ROOT}; export PATH="$SDK/platform-tools:$SDK/emulator:$(ls -d $SDK/cmdline-tools/*/bin | tail -1):$PATH"
export ANDROID_AVD_HOME="$HOME/.android/avd"; mkdir -p "$ANDROID_AVD_HOME"
IMG="system-images;android-35;google_apis;x86_64"; yes 2> /dev/null | sdkmanager --licenses > /dev/null 2>&1; sdkmanager "platform-tools" "emulator" "$IMG" > /dev/null
echo no | avdmanager create avd -f -n deneme -k "$IMG" -d "$P" > /dev/null
a() { timeout 60 adb "$@"; }
dene() { # <çizici> <klasör>
  local D=$2 E S i; mkdir -p "$D"; echo "== çizici $1"
  emulator -avd deneme -no-window -no-audio -no-boot-anim -no-snapshot -wipe-data -cores 4 -memory 4096 -gpu "$1" > "$D/emulator.txt" 2>&1 & E=$!
  timeout 180 adb wait-for-device; for i in $(seq 1 60); do kill -0 $E 2> /dev/null || { echo "emülatör öldü (açılış)"; return 1; }; [ "$(timeout 10 adb shell getprop sys.boot_completed 2> /dev/null | tr -d '\r')" = 1 ] && break; sleep 4; done; sleep 15
  a shell settings put system accelerometer_rotation 0; a shell settings put system user_rotation 1; a shell settings put secure immersive_mode_confirmations confirmed
  a shell 'echo "chrome --disable-3d-apis --disable-fre --no-first-run --no-default-browser-check" > /data/local/tmp/chrome-command-line'; a shell am set-debug-app --persistent com.android.chrome; a shell pm grant com.android.chrome android.permission.POST_NOTIFICATIONS
  a reverse tcp:8791 tcp:8791; a shell dumpsys package com.android.chrome | grep -m1 versionName | tee "$D/chrome.txt"
  python3 "$K/sunucu.py" android "$(a get-serialno)" "$D" > /dev/null & S=$!; sleep 2
  a shell am start -a android.intent.action.VIEW -d "http://localhost:8791/oyun.html" -n com.android.chrome/com.google.android.apps.chrome.Main
  for i in $(seq 1 90); do [ -f "$D/bitti" ] && break; kill -0 $E 2> /dev/null || { echo "emülatör öldü ($i)"; break; }; [ $((i % 12)) = 0 ] && ! timeout 15 adb shell true && { echo "telefon dondu ($i)"; break; }; sleep 5; done
  kill $S; kill $E; sleep 5; kill -9 $E 2> /dev/null; sleep 2; [ -f "$D/bitti" ]
}
for c in lavapipe swangle_indirect swiftshader_indirect; do dene $c "$ANA/$c" && { echo "TUR BITTI $c"; exit 0; }; echo "TUR YARIM $c"; done
