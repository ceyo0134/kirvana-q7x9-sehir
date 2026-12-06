"""Sketchfab'den model indirir (GLB tercih, yoksa glTF zip). Kullanim: python3 sf_download.py TOKEN uid1,uid2 cikti
429 (cok fazla istek) gelirse bekleyip tekrar dener."""
import json, os, sys, time, urllib.request, urllib.error
tok, uids, out = sys.argv[1], sys.argv[2].split(','), sys.argv[3]
os.makedirs(out, exist_ok=True)

def get_info(uid):
    req = urllib.request.Request('https://api.sketchfab.com/v3/models/%s/download' % uid, headers={'Authorization': 'Token ' + tok, 'User-Agent': 'ceyo-city'})
    for t in range(8):
        try:
            return json.loads(urllib.request.urlopen(req, timeout=60).read())
        except urllib.error.HTTPError as e:
            if e.code == 429:
                w = 45 * (t + 1)
                ra = e.headers.get('Retry-After')
                if ra and ra.isdigit(): w = max(w, int(ra) + 2)
                print(uid, '429, bekleniyor', w, 'sn', flush=True)
                time.sleep(w)
                continue
            raise
    raise Exception('429 bitmedi')

for uid in uids:
    uid = uid.strip()
    if not uid: continue
    try:
        d = get_info(uid)
    except Exception as e:
        print(uid, 'HATA', e, flush=True); continue
    kind = 'glb' if 'glb' in d else 'gltf'
    url = d[kind]['url']
    fn = os.path.join(out, uid + ('.glb' if kind == 'glb' else '.zip'))
    urllib.request.urlretrieve(url, fn)
    print(uid, kind, os.path.getsize(fn) // 1048576, 'MB', flush=True)
    time.sleep(6)
