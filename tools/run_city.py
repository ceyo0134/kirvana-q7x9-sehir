import sys, os, glob, numpy as np
sys.path.insert(0, '/home/claude/tools')
import carconv as cc
D = '/home/claude/dl/city2/'
def S(u): return glob.glob(D + u + '*.glb')[0]
C = {}
exec(open('/home/claude/scr/city_cfg.py').read())
OUT = sys.argv[1]; only = sys.argv[2:]
os.makedirs(OUT, exist_ok=True)
for key, cfg in C.items():
    if only and key not in only: continue
    cfg = dict(cfg); cfg['prop'] = True; cfg.setdefault('maxtex', 2048 if key.startswith('r_b') else 1024)
    try:
        res = cc.process(key, cfg, OUT, None)
        parts, mats = cc.build_parts(res)
        cc.write_outputs(key, res, parts, mats, OUT, None)
        ext = np.vstack([s['P'] + p['pivot'] for p in parts for s in p['subs']])
        print(key, 'ucgen', cc.stats(parts), 'mat', len(mats), 'boyut', np.round(ext.max(0) - ext.min(0), 1).tolist(), flush=True)
    except Exception as e:
        import traceback; print(key, 'HATA', e); traceback.print_exc(limit=3)
