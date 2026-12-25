#!/usr/bin/env bash
# Android launcher'inin kendi imza anahtari (oyunun APK anahtarindan ve PC imzasindan ayri). Depoda durmaz:
# Unity Cloud Save > Custom "pc_imza" > private "launcher_ks" / "launcher_sifre". Yoksa bir kez uretilir.
# Kullanim: launcher-anahtar.sh <keystore dosyasi>   -> sifre ayni adla .sifre dosyasina yazilir (ikisi de .gitignore'da)
set -euo pipefail
OUT="$1"; umask 077; P=a9a9fe92-8dd1-4bf4-9736-ab8dbd269b3a
body=$(jq -n --arg u "$UNITY_EMAIL" --arg p "$UNITY_PASSWORD" '{grant_type:"password",username:$u,password:$p}')
TOK=$(curl -s -H 'Content-Type: application/json' -d "$body" https://api.unity.com/v1/core/api/login | jq -r '.access_token // empty'); [ -n "$TOK" ] || { echo "Unity girisi olmadi"; exit 1; }
echo "::add-mask::$TOK"
TOK=$(curl -s -H 'Content-Type: application/json' -d "{\"token\":\"$TOK\"}" https://services.unity.com/api/auth/v1/genesis-token-exchange/unity | jq -r '.token // empty'); [ -n "$TOK" ] || { echo "anahtar degisimi olmadi"; exit 1; }
echo "::add-mask::$TOK"; A="Authorization: Bearer $TOK"
ENV=$(curl -s -H "$A" "https://services.api.unity.com/unity/v1/projects/$P/environments" | jq -r '.results[]? | select(.name=="production") | .id' | head -1); [ -n "$ENV" ] || { echo "ortam yok"; exit 1; }
U="https://services.api.unity.com/cloud-save/v1/data/projects/$P/environments/$ENV/custom/pc_imza/private/items"
R=$(mktemp); trap 'rm -f "$R" "$R.g"' EXIT
oku() { C=$(curl -s -o "$R" -w '%{http_code}' -H "$A" "$U"); [ "$C" = 200 ] || { echo "anahtar okunamadi (HTTP $C)"; exit 1; }; }
al() { jq -r --arg k "$1" '.results[]? | select(.key==$k) | .value' "$R"; }
yaz() { jq -n --arg k "$1" --arg v "$2" '{key:$k,value:$v}' > "$R.g"; W=$(curl -s -o /dev/null -w '%{http_code}' -H "$A" -H 'Content-Type: application/json' --data-binary @"$R.g" "$U"); echo "$1 yazildi (HTTP $W)"; [ "$W" = 200 ]; }
oku; S=$(al launcher_sifre); K=$(al launcher_ks)
if [ -z "$S" ] || [ -z "$K" ]; then
  [ -z "$K" ] || { echo "anahtar var, sifre yok: elle bakilmali"; exit 1; }
  S=$(openssl rand -hex 24); echo "::add-mask::$S"; rm -f "$OUT"
  keytool -genkeypair -keystore "$OUT" -storetype PKCS12 -alias ceyolauncher -keyalg RSA -keysize 4096 -validity 18250 -dname "CN=ceyo0134, O=ceyo0134" -storepass "$S" -keypass "$S" 2>/dev/null
  yaz launcher_sifre "$S"; yaz launcher_ks "$(base64 -w0 "$OUT")"; oku; S=$(al launcher_sifre); K=$(al launcher_ks)
fi
echo "::add-mask::$S"; echo "$K" | base64 -d > "$OUT"
keytool -list -v -keystore "$OUT" -storepass "$S" 2>/dev/null | grep "SHA256:" | head -1
printf %s "$S" > "${OUT%.keystore}.sifre"      # Unity kabi ortam degiskenlerini almiyor; derleme sonunda silinir
chmod 644 "$OUT" "${OUT%.keystore}.sifre"
