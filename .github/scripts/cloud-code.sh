#!/usr/bin/env bash
# Cloud Code betiklerini (tools/cloudcode/*.js) yukler ve yayinlar; KURUCU_ID verilirse yonetim/kurucu_id yazar.
set +e
source .github/scripts/unity-token.sh
[ -n "$UTOK" ] && [ -n "$ENV" ] || { echo "Unity girisi olmadi"; exit 1; }
A="Authorization: Bearer $UTOK"
B="https://services.api.unity.com/cloud-code/v1/projects/$P/environments/$ENV/scripts"
for f in tools/cloudcode/*.js; do
  n=$(basename "$f" .js)
  if [ "$n" = "kurucu" ]; then
    prm='[{"name":"op","type":"STRING","required":true},{"name":"pid","type":"STRING","required":false},{"name":"name","type":"STRING","required":false},{"name":"kind","type":"STRING","required":false},{"name":"sebep","type":"STRING","required":false},{"name":"text","type":"STRING","required":false},{"name":"msg","type":"STRING","required":false},{"name":"sure","type":"NUMERIC","required":false},{"name":"ts","type":"NUMERIC","required":false},{"name":"on","type":"BOOLEAN","required":false}]'
  else
    prm='[{"name":"text","type":"STRING","required":true},{"name":"name","type":"STRING","required":false}]'
  fi
  body=$(jq -n --arg n "$n" --rawfile c "$f" --argjson p "$prm" '{name:$n,type:"API",language:"JS",code:$c,params:$p}')
  code=$(curl -s -o /tmp/cc.json -w "%{http_code}" -H "$A" -H 'Content-Type: application/json' -d "$body" "$B")
  echo "$n olustur: HTTP $code $(head -c 300 /tmp/cc.json)"
  if [ "$code" != "200" ] && [ "$code" != "201" ]; then
    up=$(jq -n --rawfile c "$f" --argjson p "$prm" '{code:$c,params:$p}')
    code=$(curl -s -o /tmp/cc.json -w "%{http_code}" -X PATCH -H "$A" -H 'Content-Type: application/json' -d "$up" "$B/$n")
    echo "$n guncelle: HTTP $code $(head -c 300 /tmp/cc.json)"
  fi
  code=$(curl -s -o /tmp/cc.json -w "%{http_code}" -X POST -H "$A" -H 'Content-Type: application/json' -d '{}' "$B/$n/publish")
  echo "$n yayinla: HTTP $code $(head -c 300 /tmp/cc.json)"
done
if [ -n "$KURUCU_ID" ]; then
  U="https://services.api.unity.com/cloud-save/v1/data/projects/$P/environments/$ENV/custom/yonetim/items"
  curl -s -o /tmp/cs.json -w "kurucu_id yaz: HTTP %{http_code}\n" -H "$A" -H 'Content-Type: application/json' -d "{\"key\":\"kurucu_id\",\"value\":\"$KURUCU_ID\"}" "$U"
fi
echo "liste: $(curl -s -H "$A" "$B" | jq -c '[.results[]? | {name,published,lastPublishedVersion}]')"
