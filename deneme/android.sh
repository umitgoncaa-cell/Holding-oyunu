#!/bin/bash
# Kullanım: android.sh <cihaz profili> <sonuç klasörü>
set -e; P=$1; D=$2; K=$(cd "$(dirname "$0")" && pwd); mkdir -p "$D"; SDK=${ANDROID_HOME:-$ANDROID_SDK_ROOT}; export PATH="$SDK/platform-tools:$SDK/emulator:$(ls -d $SDK/cmdline-tools/*/bin | tail -1):$PATH"
export ANDROID_AVD_HOME="$HOME/.android/avd"; mkdir -p "$ANDROID_AVD_HOME"
IMG="system-images;android-35;google_apis;x86_64"; yes | sdkmanager --licenses > /dev/null 2>&1 || true; sdkmanager "platform-tools" "emulator" "$IMG" > /dev/null
echo no | avdmanager create avd -f -n deneme -k "$IMG" -d "$P"; printf 'hw.ramSize=4096\nhw.keyboard=no\n' >> ~/.android/avd/deneme.avd/config.ini || true
emulator -avd deneme -no-window -no-audio -no-boot-anim -no-snapshot -gpu swiftshader_indirect > "$D/emulator.txt" 2>&1 & E1=$!
timeout 240 adb wait-for-device; for i in $(seq 1 120); do [ "$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = 1 ] && break; sleep 4; done; sleep 15
adb shell settings put system accelerometer_rotation 0; adb shell settings put system user_rotation 1; adb shell settings put global window_animation_scale 1
adb shell 'echo "chrome --disable-fre --no-first-run --no-default-browser-check" > /data/local/tmp/chrome-command-line'; adb shell am set-debug-app --persistent com.android.chrome || true; adb shell pm grant com.android.chrome android.permission.POST_NOTIFICATIONS || true
adb reverse tcp:8791 tcp:8791; ID=$(adb get-serialno); adb shell dumpsys package com.android.chrome | grep -m1 versionName | tee "$D/chrome.txt"
python3 "$K/sunucu.py" android "$ID" "$D" & S=$!; sleep 2
adb shell am start -a android.intent.action.VIEW -d "http://localhost:8791/oyun.html" -n com.android.chrome/com.google.android.apps.chrome.Main
for i in $(seq 1 100); do [ -f "$D/bitti" ] && break; [ $i = 20 ] && adb exec-out screencap -p > "$D/00-bekleme.png"; sleep 4; done
kill $S; [ -f "$D/bitti" ] && echo "TUR BITTI $P" || echo "TUR YARIM $P"; adb emu kill || true
