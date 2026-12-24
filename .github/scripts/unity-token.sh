#!/usr/bin/env bash
# source edilir: sahibin Unity hesabiyla girer, UTOK (servis anahtari), UGEN (genesis), P, ENV degiskenlerini doldurur
P=a9a9fe92-8dd1-4bf4-9736-ab8dbd269b3a
body=$(jq -n --arg u "$UNITY_EMAIL" --arg p "$UNITY_PASSWORD" '{grant_type:"password",username:$u,password:$p}')
UGEN=$(curl -s -H 'Content-Type: application/json' -d "$body" https://api.unity.com/v1/core/api/login | jq -r '.access_token // empty')
[ -n "$UGEN" ] && echo "::add-mask::$UGEN"
UTOK=$(curl -s -H 'Content-Type: application/json' -d "{\"token\":\"$UGEN\"}" https://services.unity.com/api/auth/v1/genesis-token-exchange/unity | jq -r '.token // empty')
[ -n "$UTOK" ] && echo "::add-mask::$UTOK"
ENV=$(curl -s -H "Authorization: Bearer $UTOK" "https://services.api.unity.com/unity/v1/projects/$P/environments" | jq -r '.results[]? | select(.name=="production") | .id' | head -1)
ORG=$(curl -s -H "Authorization: Bearer $UGEN" "https://api.unity.com/v1/core/api/projects/$P" | jq -r '.org_foreign_key // .orgId // .organization_id // empty')
echo "giris: genesis=${UGEN:+var} servis=${UTOK:+var} ortam=$ENV org=$ORG"
