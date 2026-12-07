#!/usr/bin/env bash
# Sahibin Unity hesabiyla girer, Cloud Save > Custom "surum"/"en_dusuk" = $V yazar (V bos ise sadece okur).
set +e
P=a9a9fe92-8dd1-4bf4-9736-ab8dbd269b3a
[ -n "$UNITY_EMAIL" ] && [ -n "$UNITY_PASSWORD" ] || { echo "UNITY_EMAIL / UNITY_PASSWORD yok"; exit 1; }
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
U="https://services.api.unity.com/cloud-save/v1/data/projects/$P/environments/$ENV/custom/surum/items"
echo "onceki: $(curl -s -H "$A" "$U" | jq -c '[.results[]? | {key,value}]')"
[ -n "$V" ] || { echo "surum verilmedi, yazilmadi"; exit 0; }
curl -s -o /tmp/out.json -w "yazma HTTP %{http_code}\n" -H "$A" -H 'Content-Type: application/json' -d "{\"key\":\"en_dusuk\",\"value\":\"$V\"}" "$U"
echo "simdi: $(curl -s -H "$A" "$U" | jq -c '[.results[]? | {key,value}]')"
