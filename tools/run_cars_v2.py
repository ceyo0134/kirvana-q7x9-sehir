import sys, os, json, numpy as np
sys.path.insert(0, '/home/claude/tools')
import carconv as cc
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection
D = '/home/claude/dl/sf2/'
def S(u): 
    import glob; return glob.glob(D + u + '*.glb')[0]
CFG = {
  'taurino_furia':   dict(src=S('d679af35'), rotY=0, length=4.92, tire_mat=r'TIRE32|pneu', black_mats=r'^LOGO$'),
  'corvallo_rosso':  dict(src=S('d12eab5e'), rotY=0, length=4.53, wheel_node_re=r'Tire_High'),
  'nisora_kaze':     dict(src=S('2cfa2833'), rotY=180, length=4.71, tire_mat=r'Tire', black_mats=r'Badge'),
  'arrow_strale':    dict(src=S('73872799'), rotY=0, length=4.54, wheel_node_re=r'3DWheel', black_mats=r'SBadge|SManufacturerPlate'),
  'merk_kurier':     dict(src=S('5788a290'), rotY=0, length=5.93, tire_mat=r'^Tires$'),
  'sehir_otobus':    dict(src=S('14fe03d7'), rotY=90, length=12.0, emblems=False, wheel_color=[0.1, 0.1, 0.11]),
  'g_stanier_polis': dict(src=S('795fa062'), rotY=0, length=5.39, wheel_node_re=r'CrownVic\.Wheel\.'),
  'g_interceptor':   dict(src=S('9166b13b'), rotY=0, length=5.39, wheel_node_re=r'CrownVic\.Wheel\.'),
  'g_interceptor_sivil': dict(src=S('9166b13b'), rotY=0, length=5.39, wheel_node_re=r'CrownVic\.Wheel\.', drop_mats=r'roof_light'),
  'g_stanier_taksi': dict(src=S('7da68ec2'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=5.3, tire_mat=r'Tire', emblems=False),
  'g_stanier':       dict(src=S('e2678da9'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=5.3, tire_mat=r'Tire', emblems=False),
  'g_stanier_sivil': dict(src=S('436ee962'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=5.2, tire_mat=r'Tire', emblems=False, drop_nodes=r'Taxibeacon|Bullbar|Taxi_Numberplate|80Taxi_Numberplate'),
  't_sedan':         dict(src=S('78f76d38'), rotY=180, length=5.3, tire_mat=r'M_Wheel', black_mats=r'M_Badge', drop_mats=r'M_Dome'),
  'g_granger':       dict(src=S('44bdb831'), rotY=180, length=5.5, force_opaque=r'^(?!.*(?i:glass|window|windshield|lens|light)).*$'),
  'g_sandking':      dict(src=S('67beae18'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=5.0, tire_mat=r'Tire', emblems=False),
  't_pikap':         dict(src=S('30700a84'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=5.0, tire_mat=r'Tire', emblems=False),
  't_hatch':         dict(src=S('b9604dd7'), rotY=0, length=4.18, wheel_node_re=r'^Wheel_'),
  't_kompakt':       dict(src=S('97b15b06'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=3.9, tire_mat=r'Tire', emblems=False),
  'g_dominator_gtx': dict(src=S('955edc73'), rotY=90, auto_front=(r'Headlight', r'Brakelight|Taillight'), length=4.95, tire_mat=r'Tire', emblems=False),
  'g_dominator':     dict(src=S('38a1fd57'), rotY=0, length=5.03),
  't_coupe':         dict(src=S('de1ffd34'), rotY=0, length=4.29),
  'g_alpha':         dict(src=S('1cc15628'), rotY=0, length=4.4, wheel_r=0.31),
  't_minivan':       dict(src=S('ed2a0b37'), rotY=0, length=5.7, wheel_r=0.37),
  'g_entity':        dict(src=S('c657f51f'), rotY=0, length=4.61, wheel_node_re=r'TYRE'),
  'g_carbonizzare':  dict(src=S('29bb8dfd'), rotY=0, length=4.91, wheel_node_re=r'M_Tire_High'),
  'g_baller':        dict(src=S('5462d65a'), rotY=0, length=4.88, tire_mat=r'^tyre$', drop_mats=r'^rM_Badge_Max1$', black_mats=r'RimBadge'),
  't_arazi':         dict(src=S('4528c95e'), rotY=0, length=4.1, wheels_manual=[(0.835, 0.493, 1.35, 0.535, 0.3), (0.80, 0.493, 1.396, 0.535, 0.29)]),
  'g_granger_polis': dict(src=S('74583036'), rotY=90, length=4.75, tire_mat=r'Tire', emblems=False, auto_front=(r'Headlight', r'Brakelight|Taillight')),
  't_steyson':       dict(src=S('aa0becb6'), rotY=90, length=5.2, tire_mat=r'Tire', emblems=False, auto_front=(r'Headlight', r'Brakelight|Taillight')),
  'g_bison':         dict(src=S('b7e63d37'), rotY=180, length=5.6, wheel_node_re=r'^Wheel00', black_mats=r'Badge'),
  't_spor':          dict(src=S('d316c7fe'), rotY=90, length=4.52, tire_mat=r'^Roues$', auto_front=(r'GlowAvant', r'GlowBack'), auto_front_mat=True),
  't_suv':           dict(src=S('de74fe4e'), rotY=0, length=4.6, tire_mat=r'^Tires$'),
}
OUT = sys.argv[1]; only = sys.argv[2:]
def check(key, res, parts):
    T = res['T']; part = res['part']
    P = T['P']
    cols = np.array([[0.75,0.75,0.78],[0.9,0.2,0.2],[0.2,0.8,0.2],[0.2,0.4,0.95],[0.95,0.8,0.1]])
    C = cols[np.clip(part,0,4)]
    blk = res['black']; C[blk] = [0.05,0.05,0.05]
    fig, axs = plt.subplots(1, 3, figsize=(18, 4))
    fn = np.cross(P[:,1]-P[:,0], P[:,2]-P[:,0]); fn /= np.maximum(np.linalg.norm(fn,axis=1,keepdims=True),1e-12)
    sh = 0.4 + 0.6*np.abs(fn @ np.array([0.4,0.8,0.45]))
    k = np.arange(len(P))
    if len(P) > 250000: k = np.random.RandomState(0).choice(len(P), 250000, replace=False)
    for ax, (a, b, dd, nm) in zip(axs, [(2,1,0,'yan (+Z sag=on)'),(0,1,2,'on'),(0,2,1,'ust')]):
        Q = P[k]; o = np.argsort(Q[:,:,dd].mean(1) * (1 if nm!='on' else 1))
        ax.add_collection(PolyCollection(Q[o][:,:,[a,b]], facecolors=np.clip(C[k][o]*sh[k][o,None],0,1), edgecolors='none'))
        ax.autoscale(); ax.set_aspect('equal'); ax.set_title(key+' '+nm, fontsize=9)
    plt.tight_layout(); plt.savefig(f'/tmp/chk_{key}.png', dpi=50); plt.close()
for key, cfg in CFG.items():
    if only and key not in only: continue
    try:
        res = cc.process(key, cfg, OUT, None)
        parts, mats = cc.build_parts(res)
        cc.write_outputs(key, res, parts, mats, OUT, None)
        ext = np.vstack([s['P'] + p['pivot'] for p in parts for s in p['subs']])
        print(key, 'ucgen', cc.stats(parts), 'mat', len(mats), 'siyah', int(res['black'].sum()), 'boyut', np.round(ext.max(0)-ext.min(0),2).tolist(),
              'teker', [(np.round(w['c'],2).tolist(), round(w['r'],2)) for w in res['wheels']], flush=True)
        check(key, res, parts)
    except Exception as e:
        import traceback; print(key, 'HATA', e); traceback.print_exc(limit=2)
