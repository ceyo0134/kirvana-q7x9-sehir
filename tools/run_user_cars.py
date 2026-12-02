import sys, os, json, numpy as np
sys.path.insert(0, '/home/claude/tools')
import carconv as cc
U = '/home/claude/proc/u'; OUT = sys.argv[1]; DBG = sys.argv[2]; only = sys.argv[3:]
os.makedirs(DBG, exist_ok=True)
EDGE = r'^edge_color'
BADGE = r'badge|plate|logo|emblem'
W = r'^wheel'
CARS = {
  'g_dominator':      dict(src=f'{U}/a_vapid_dominator.glb', rotY=0, length=4.9),
  'g_dominator_gtx':  dict(src=f'{U}/a_vapid_dominator_gtx_720.glb', rotY=0, length=4.95),
  'g_sandking':       dict(src=f'{U}/a_vapid_sandking_xl.glb', rotY=0, length=5.9, tire_mat=r'^tire'),
  'g_stanier':        dict(src=f'{U}/a_vapid_stanier_2013.glb', rotY=0, length=5.3, wheel_node_re=r'^Wheel__'),
  'g_stanier_taksi':  dict(src=f'{U}/a_vapid_stanier_taxi.glb', rotY=0, length=5.3, wheel_node_re=r'^wheel_|^wheelmesh_'),
  'g_stanier_sivil':  dict(src=f'{U}/a_vapid_stanier-fake_cop_version.glb', rotY=0, length=5.3, tire_mat=r'^tire'),
  'g_stanier_polis':  dict(src=f'{U}/a_stanier_2011_cop.glb', rotY=0, length=5.3, wheel_node_re=W),
  'g_interceptor':    dict(src=f'{U}/a_lspd_police_interceptor.glb', rotY=0, length=5.1, wheel_node_re=W),
  'g_interceptor_sivil': dict(src=f'{U}/a_2013_vapid_interceptor-unmarked.glb', rotY=0, length=5.1, wheel_node_re=W),
  'g_granger':        dict(src=f'{U}/a_declasse_granger.glb', rotY=0, length=5.5, wheel_node_re=W),
  'g_granger_polis':  dict(src=f'{U}/a_declasse_granger-fake_cop.glb', rotY=0, length=5.5, wheel_node_re=W),
  'g_bison':          dict(src=f'{U}/a_bravado_bison.glb', rotY=0, length=5.6, wheel_node_re=W),
  'g_baller':         dict(src=f'{U}/a_gallivanter_baller.glb', rotY=0, length=5.0, wheel_node_re=W),
  'g_alpha':          dict(src=f'{U}/a_albany_alpha.glb', rotY=0, length=4.7, wheel_node_re=W),
  'g_carbonizzare':   dict(src=f'{U}/a_groti_carbonizzre.glb', rotY=0, length=4.6, wheel_node_re=W),
  'g_entity':         dict(src=f'{U}/a_entinity_xf.glb', rotY=0, length=4.6, wheel_node_re=W),
}
ov = {}
if os.path.exists('/home/claude/tools/user_cars_override.json'):
    ov = json.load(open('/home/claude/tools/user_cars_override.json'))
for key, cfg in CARS.items():
    if only and key not in only: continue
    cfg = dict(cfg); cfg.update(ov.get(key, {}))
    cfg.setdefault('drop_mats', EDGE); cfg.setdefault('black_mats', BADGE)
    try:
        res = cc.process(key, cfg, OUT, DBG)
        parts, mats = cc.build_parts(res)
        cc.write_outputs(key, res, parts, mats, OUT, os.path.join(DBG, key + '.glb'))
        ext = np.vstack([s['P'] + p['pivot'] for p in parts for s in p['subs']])
        print(key, 'OK tris', cc.stats(parts), 'mats', len(mats), 'black', int(res['black'].sum()), 'size', np.round(ext.max(0)-ext.min(0),2).tolist(),
              'wheels', [(w['name'][6:], np.round(w['c'],2).tolist(), round(w['r'],2)) for w in res['wheels']])
    except Exception as e:
        print(key, 'FAIL', repr(e)[:200])
