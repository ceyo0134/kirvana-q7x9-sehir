#!/usr/bin/env bash
# PC surumunun kimligini (surum, boyut, sha256, notlar) yazar ve PC anahtariyla imzalar -> pc.json
# Kullanim: pc-paketle.sh <no> <CeyoCity-PC.zip | CeyoCity.apk> <gizli anahtar> <cikti pc.json | apk.json>
set -euo pipefail
NO="$1"; ZIP="$2"; KEY="$3"; OUT="$4"
AD=Surum; ACIK=$(unzip -Zt "$ZIP" | awk '{print $3}')
case "$ZIP" in *.apk) AD=SurumAndroid; ACIK=$(stat -c %s "$ZIP");; esac
LS=$(sed -n "s/.*public const string $AD = \"\([^\"]*\)\".*/\1/p" Launcher/Assets/Editor/LauncherBuild.cs)
NOTLAR=$(grep -v '^[[:space:]]*$' SURUM-NOTLARI.txt | head -7 | jq -R . | jq -s .)
T=$(mktemp -d)
jq -cj -n --argjson no "$NO" --arg s "3.$NO" --argjson b "$(stat -c %s "$ZIP")" --argjson a "$ACIK" --arg h "$(sha256sum "$ZIP" | cut -d' ' -f1)" \
  --arg t "$(TZ=Europe/Istanbul date +%d.%m.%Y)" --arg l "$LS" --argjson n "$NOTLAR" \
  '{no:$no,surum:$s,boyut:$b,acik:$a,sha256:$h,tarih:$t,launcher:$l,notlar:$n}' > "$T/b"
openssl dgst -sha256 -sign "$KEY" -out "$T/i" "$T/b"
# launcher'in icindeki acik anahtarla dogrula: anahtar degismisse yayin dursun
openssl dgst -sha256 -verify Launcher/pc_acik.pem -signature "$T/i" "$T/b"
jq -n --arg b "$(base64 -w0 "$T/b")" --arg i "$(base64 -w0 "$T/i")" '{bilgi:$b,imza:$i}' > "$OUT"
cat "$T/b"; echo; rm -rf "$T"
