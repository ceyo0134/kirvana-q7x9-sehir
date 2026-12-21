"""Sketchfab'de indirilebilir, CC lisansli araba modellerini arar; sonuclari JSON + kucuk resim panosu olarak kaydeder.
Kullanim: python3 sf_search.py cikti_klasoru"""
import json, os, sys, io, urllib.request, urllib.parse
from PIL import Image, ImageDraw

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
Q = {
    'bavaro_m': 'BMW M3 G80',
    'taurino_furia': 'Lamborghini Aventador',
    'corvallo_rosso': 'Ferrari 458 Italia',
    'nisora_kaze': 'Nissan GTR R35',
    'arrow_strale': 'McLaren 720S',
    'merk_kurier': 'Mercedes Sprinter van',
    'sehir_otobus': 'city bus',
    'polis': 'police car',
    'taksi': 'taxi car',
    'sedan': 'sedan car',
    'suv': 'SUV car',
    'pikap': 'pickup truck',
    'hatch': 'hatchback car',
    'muscle': 'muscle car',
    'coupe': 'sports coupe car',
    'minivan': 'minivan',
}
if len(sys.argv) > 2 and sys.argv[2].strip():
    Q = json.loads(sys.argv[2])   # istege bagli: {"anahtar": "arama"}
LIC = ['by', 'cc0', 'by-sa', 'by-nc', 'by-nc-sa']

def get(url):
    req = urllib.request.Request(url, headers={'User-Agent': 'ceyo-city-asset-search'})
    with urllib.request.urlopen(req, timeout=40) as r:
        return r.read()

summary = {}
for key, q in Q.items():
    res = []
    cat = 'cars-vehicles'
    if isinstance(q, list): q, cat = q[0], q[1]   # ["arama", "kategori"] ("" = kategorisiz)
    for lic in LIC:
        params = dict(type='models', q=q, downloadable='true', license=lic, count=24, sort_by='-likeCount')
        if cat: params['categories'] = cat
        try:
            d = json.loads(get('https://api.sketchfab.com/v3/search?' + urllib.parse.urlencode(params)))
        except Exception as e:
            print(key, lic, 'hata', e); continue
        for m in d.get('results', []):
            arch = (m.get('archives') or {}).get('gltf') or {}
            res.append(dict(uid=m['uid'], name=m['name'], user=m['user']['username'], license=(m.get('license') or {}).get('label', lic),
                            faces=m.get('faceCount'), likes=m.get('likeCount'), gltf_size=arch.get('size'), tex=arch.get('textureCount'),
                            tex_max=arch.get('textureMaxResolution'), url=m.get('viewerUrl'),
                            thumb=max(((t['width'], t['url']) for t in m['thumbnails']['images'] if t['width'] <= 640), default=(0, None))[1]))
    seen = set(); uniq = []
    for r in res:
        if r['uid'] in seen: continue
        seen.add(r['uid']); uniq.append(r)
    uniq = uniq[:24]
    summary[key] = uniq
    # pano: 4x4
    W, H = 320, 240
    board = Image.new('RGB', (W * 4, (H + 40) * 4), (20, 20, 24))
    dr = ImageDraw.Draw(board)
    for i, r in enumerate(uniq):
        x, y = (i % 4) * W, (i // 4) * (H + 40)
        try:
            im = Image.open(io.BytesIO(get(r['thumb']))).convert('RGB'); im.thumbnail((W, H)); board.paste(im, (x, y))
        except Exception: pass
        dr.text((x + 4, y + H + 2), '%d) %s' % (i, r['name'][:38]), fill=(255, 255, 255))
        dr.text((x + 4, y + H + 18), '%sk ucgen  doku %s  %s' % ((r['faces'] or 0) // 1000, r['tex_max'], r['license'][:14]), fill=(200, 200, 120))
    board.save(os.path.join(OUT, key + '.jpg'), quality=82)
    print(key, len(uniq), 'sonuc')
json.dump(summary, open(os.path.join(OUT, 'sonuc.json'), 'w'), indent=1, ensure_ascii=False)
