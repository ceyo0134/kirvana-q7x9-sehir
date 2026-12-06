"""Sketchfab'den model indirir (GLB tercih, yoksa glTF zip). Kullanim: python3 sf_download.py TOKEN uid1,uid2 cikti"""
import json, os, sys, urllib.request
tok, uids, out = sys.argv[1], sys.argv[2].split(','), sys.argv[3]
os.makedirs(out, exist_ok=True)
for uid in uids:
    uid = uid.strip()
    if not uid: continue
    req = urllib.request.Request('https://api.sketchfab.com/v3/models/%s/download' % uid, headers={'Authorization': 'Token ' + tok, 'User-Agent': 'ceyo-city'})
    try:
        d = json.loads(urllib.request.urlopen(req, timeout=60).read())
    except Exception as e:
        print(uid, 'HATA', e); continue
    kind = 'glb' if 'glb' in d else 'gltf'
    url = d[kind]['url']
    fn = os.path.join(out, uid + ('.glb' if kind == 'glb' else '.zip'))
    urllib.request.urlretrieve(url, fn)
    print(uid, kind, os.path.getsize(fn) // 1048576, 'MB')
