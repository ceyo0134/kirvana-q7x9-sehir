"""Kenney/KayKit (CC0) sehir modellerini KCR2 prop bicimine cevirir: Assets/PropData/<anahtar>.bytes"""
import sys, os, subprocess, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import carconv as cc
D = '/home/claude/kits/dl'
OUT = sys.argv[1]; DBG = sys.argv[2]; only = sys.argv[3:]
COM = f'{D}/kenney-city-kit-commercial/3D/city/Models/GLB format'
SUB = f'{D}/kenney-city-kit-suburban/3D/city/Models/GLB format'
IND = f'{D}/kenney-city-kit-industrial/3D/city/Models/GLB format'
KAY = f'{D}/kaykit-city-builder/3D/city/Assets/gltf'
P = {}
for c in 'abcdefghijklmn': P['kc_' + c] = (f'{COM}/building-{c}.glb', 10)
for c in 'abcde': P['ks_' + c] = (f'{COM}/building-skyscraper-{c}.glb', 12)
for c in 'abcdefghijklmnopqrstu': P['ksub_' + c] = (f'{SUB}/building-type-{c}.glb', 9)
for c in 'abcdefghijklmnopqrst': P['kind_' + c] = (f'{IND}/building-{c}.glb', 10)
P['p_tree_tall'] = (f'{SUB}/tree-large.glb', 7); P['p_tree_small'] = (f'{SUB}/tree-small.glb', 7)
P['p_planter'] = (f'{SUB}/planter.glb', 5); P['p_fence'] = (f'{SUB}/fence.glb', 5)
for c in 'ABCDEFGH': P['kay_' + c.lower()] = (f'{KAY}/building_{c}_withoutBase.gltf', 10)
for n, s in [('bench', 8), ('bush_A', 6), ('bush_B', 6), ('bush_C', 6), ('dumpster', 7), ('firehydrant', 5), ('streetlight', 8), ('streetlight_old_double', 7),
             ('trafficlight_A', 6), ('trafficlight_B', 6), ('trafficlight_C', 6), ('trash_A', 6), ('trash_B', 6), ('tree_A', 6), ('tree_B', 6), ('tree_C', 6),
             ('tree_D', 6), ('tree_E', 6), ('watertower', 10), ('box_A', 5), ('box_B', 5)]:
    P['p_' + n.lower()] = (f'{KAY}/{n}.gltf', s)
os.makedirs('/tmp/props', exist_ok=True)
for key, (src, sc) in P.items():
    if only and key not in only: continue
    glb = f'/tmp/props/{key}.glb'
    if not os.path.exists(glb):
        r = subprocess.run(['gltf-transform', 'copy', src, glb], capture_output=True, text=True)
        if r.returncode: print(key, 'COPY FAIL', r.stderr[-300:]); continue
    try:
        res = cc.process(key, dict(src=glb, prop=True, scale=sc), OUT, DBG)
        parts, mats = cc.build_parts(res)
        cc.write_outputs(key, res, parts, mats, OUT, os.path.join(DBG, key + '.glb'))
        ext = np.vstack([s['P'] + p['pivot'] for p in parts for s in p['subs']])
        print(key, 'OK', cc.stats(parts), 'mats', len(mats), 'size', np.round(ext.max(0) - ext.min(0), 2).tolist())
    except Exception as e:
        print(key, 'FAIL', repr(e)[:300])
