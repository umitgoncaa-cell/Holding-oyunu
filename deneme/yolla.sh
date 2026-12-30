#!/bin/bash
# Sonuçları (resim ve ölçümler; veri sahtedir) ayrı bir dala koyar
set -e; cd "$RUNNER_TEMP/s"; which sips > /dev/null 2>&1 && find . -name '*.png' -exec sh -c 'sips -s format jpeg -s formatOptions 75 -Z 1600 "$1" --out "${1%.png}.jpg" > /dev/null && rm "$1"' _ {} \; || find . -name '*.png' -exec sh -c 'convert "$1" -resize 1600x1600\> -quality 75 "${1%.png}.jpg" && rm "$1" || true' _ {} \;
git init -q -b "$1"; git config user.name deneme; git config user.email deneme@users.noreply.github.com; git add -A; git commit -qm "telefon denemesi $GITHUB_RUN_ID"
git push -qf "https://x-access-token:$T@github.com/$GITHUB_REPOSITORY" "$1"
