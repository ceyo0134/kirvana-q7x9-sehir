#!/usr/bin/env bash
# PC surumunun imza anahtari. APK'nin anahtarindan (Keystore/) tamamen ayridir ve depoda DURMAZ:
# Unity Cloud Save > Custom "pc_imza" > private "anahtar" icinde saklanir (oyuncular okuyamaz, sadece sahibin Unity hesabi).
# Kullanim: pc-imza.sh <gizli anahtarin yazilacagi dosya>   (URET=1: anahtar hic yoksa bir kez uretir)
set -euo pipefail
OUT="$1"; umask 077
P=a9a9fe92-8dd1-4bf4-9736-ab8dbd269b3a
body=$(jq -n --arg u "$UNITY_EMAIL" --arg p "$UNITY_PASSWORD" '{grant_type:"password",username:$u,password:$p}')
TOK=$(curl -s -H 'Content-Type: application/json' -d "$body" https://api.unity.com/v1/core/api/login | jq -r '.access_token // empty')
[ -n "$TOK" ] || { echo "Unity girisi olmadi"; exit 1; }
echo "::add-mask::$TOK"
TOK=$(curl -s -H 'Content-Type: application/json' -d "{\"token\":\"$TOK\"}" https://services.unity.com/api/auth/v1/genesis-token-exchange/unity | jq -r '.token // empty')
[ -n "$TOK" ] || { echo "anahtar degisimi olmadi"; exit 1; }
echo "::add-mask::$TOK"
A="Authorization: Bearer $TOK"
ENV=$(curl -s -H "$A" "https://services.api.unity.com/unity/v1/projects/$P/environments" | jq -r '.results[]? | select(.name=="production") | .id' | head -1)
[ -n "$ENV" ] || { echo "ortam bulunamadi"; exit 1; }
U="https://services.api.unity.com/cloud-save/v1/data/projects/$P/environments/$ENV/custom/pc_imza/private/items"
R="$(mktemp)"; trap 'rm -f "$R"' EXIT
oku() { curl -s -o "$R" -w '%{http_code}' -H "$A" "$U?keys=anahtar"; }
C=$(oku)
case "$C" in 200|404) ;; *) echo "anahtar okunamadi (HTTP $C)"; exit 1;; esac   # baska hata: yeni anahtar URETME
jq -r '.results[]? | select(.key=="anahtar") | .value' "$R" 2>/dev/null | base64 -d > "$OUT" 2>/dev/null || true
if [ ! -s "$OUT" ]; then
  [ "${URET:-}" = "1" ] || { echo "PC imza anahtari yok"; exit 1; }
  openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$OUT" 2>/dev/null
  jq -n --arg v "$(base64 -w0 "$OUT")" '{key:"anahtar",value:$v}' > "$R.g"
  W=$(curl -s -o /dev/null -w '%{http_code}' -H "$A" -H 'Content-Type: application/json' --data-binary @"$R.g" "$U"); rm -f "$R.g"
  echo "yeni PC imza anahtari yazildi (HTTP $W)"
  cp "$OUT" "$OUT.y"; C=$(oku); jq -r '.results[]? | select(.key=="anahtar") | .value' "$R" | base64 -d > "$OUT"
  cmp "$OUT" "$OUT.y" && echo "geri okuma tamam"; rm -f "$OUT.y"
fi
openssl pkey -in "$OUT" -noout -check >/dev/null 2>&1 || { echo "anahtar bozuk"; exit 1; }
echo "PC imza anahtari hazir. Acik anahtar parmak izi: $(openssl pkey -in "$OUT" -pubout -outform DER | sha256sum | cut -c1-32)"
# herkes okuyabilen veride gorunmedigini dogrula
echo "acik veride: $(curl -s -H "$A" "${U/\/private/}" | jq -c '[.results[]?.key]')"
