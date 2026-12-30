#!/bin/bash
# Sonuçları telefon-sonuc-iphone-2 dalında makine adlı klasöre koyar; öteki makinenin klasörünü korur
set -e; cd "$RUNNER_TEMP/s"; find . -name '*.png' | while read -r p; do sips -s format jpeg -s formatOptions 75 -Z 1600 "$p" --out "${p%.png}.jpg" > /dev/null && rm "$p"; done
U="https://x-access-token:$T@github.com/$GITHUB_REPOSITORY"; B=telefon-sonuc-iphone-2; G="$RUNNER_TEMP/g"
for i in 1 2 3 4 5; do
  rm -rf "$G"; git clone -q --depth 1 -b $B "$U" "$G" 2>/dev/null || { mkdir -p "$G"; git -C "$G" init -q -b $B; }
  rm -rf "$G/$1"; mkdir -p "$G/$1"; cp -R . "$G/$1/"; cd "$G"; git config user.name deneme; git config user.email deneme@users.noreply.github.com; git add -A; git commit -qm "davranış denemesi $1 $GITHUB_RUN_ID"
  git push -q "$U" $B && exit 0; cd "$RUNNER_TEMP/s"; sleep 7
done; exit 1
