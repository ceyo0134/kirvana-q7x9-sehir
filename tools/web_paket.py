#!/usr/bin/env python3
# Unity WebGL ciktisini siteye cevirir: dosyalari gzip'ler, 18 MB parcalara boler, dosyalar.json yazar.
# web_paket.py <site klasoru> <surum> astc=<Build klasoru> [dxt=<Build klasoru>]
import sys, os, glob, json, zlib, hashlib, shutil
site, surum = sys.argv[1], sys.argv[2]; PARCA = 18 * 1024 * 1024
os.makedirs(site + '/d', exist_ok=True); m = {'surum': surum, 'tur': {}}; toplam = 0
def paketle(yol):
    global toplam
    c = zlib.compressobj(9, zlib.DEFLATED, 31); b = bytearray(); boy = 0
    with open(yol, 'rb') as f:
        while (x := f.read(1 << 22)): b += c.compress(x); boy += len(x)
    b += c.flush(); ps = []
    for i in range(0, len(b), PARCA):
        p = bytes(b[i:i + PARCA]); ad = hashlib.sha256(p).hexdigest()[:20] + '.bin'
        open(f'{site}/d/{ad}', 'wb').write(p); ps.append([ad, len(p)])
    toplam += len(b); return {'p': ps, 'boy': boy}
for a in sys.argv[3:]:
    tur, k = a.split('=', 1)
    bul = lambda e: [f for f in glob.glob(k + '/*' + e)][0]
    m['tur'][tur] = {'data': paketle(bul('.data')), 'framework': paketle(bul('.framework.js')), 'code': paketle(bul('.wasm'))}
    ld = open(bul('.loader.js'), 'rb').read(); ad = 'yukleyici-' + hashlib.sha256(ld).hexdigest()[:12] + '.js'
    open(f'{site}/d/{ad}', 'wb').write(ld); m['tur'][tur]['loader'] = 'd/' + ad
json.dump(m, open(site + '/dosyalar.json', 'w'), separators=(',', ':'))
for f in os.listdir('web'): shutil.copy('web/' + f, site)
print('site:', surum, round(toplam / 1048576, 1), 'MB', {t: {q: round(sum(z[1] for z in v[q]['p']) / 1048576, 1) for q in ('data', 'framework', 'code')} for t, v in m['tur'].items()})
