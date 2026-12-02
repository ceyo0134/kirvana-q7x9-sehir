import sys, os, json, numpy as np
sys.path.insert(0, '/home/claude/tools')
import carconv as cc
PROC = '/home/claude/proc'; OUT = sys.argv[1]; DBG = sys.argv[2]; only = sys.argv[3:]
os.makedirs(DBG, exist_ok=True)
HERO = {
  'taurino_furia':  dict(src=f'{PROC}/b_aventador.glb', rotY=0,   length=4.94, black_mats=r'Emblem|Gold|Tires_2'),
  'corvallo_rosso': dict(src=f'{PROC}/b_ferrari.glb',   rotY=180, length=4.53, black_mats=r'Ferrari_Yellow'),
  'nisora_kaze':    dict(src=f'{PROC}/b_gtr.glb',       rotY=0,   length=4.71, black_mats=r'r35_badges', black_nodes=r'lettering|logo'),
  'bavaro_m':       dict(src=f'{PROC}/b_m3cs.glb',      rotY=0,   length=4.80, black_images=[1,3,6,11,12,15,16,25,29],
                         black_rects={30: [(0,0.75,0.27,1.0),(0,0,0.27,0.16)]}),
  'arrow_strale':   dict(src=f'{PROC}/b_mclaren.glb',   rotY=0,   length=4.54),
  'merk_kurier':    dict(src=f'{PROC}/b_sprinter.glb',  rotY=-90, length=6.70, tire_mat=r'^tire$'),
  'sehir_otobus':   dict(src=f'{PROC}/t_bus.glb',       rotY=180, force_alpha='MASK', force_color=[0.95,0.93,0.88,1.0],   length=12.0, drop_mats=r'Shadow', emblems=False, force_opaque=r'^RoAZ_5236$'),
}
PROPS = {
  'yol_konisi': dict(src='/home/claude/uploads_glb/99e7be88-yol_konisi.glb', rotY=0, length=0.36, prop=True),
}
TRAFFIC = ['Compact Body','Coupe Body','Hatchback Body','minivan body','Offroad Body','Pickup Body','Sedan Body','Sport body','SUV Body','Wagon Body']
TNAME = {'Compact Body':'t_kompakt','Coupe Body':'t_coupe','Hatchback Body':'t_hatch','minivan body':'t_minivan','Offroad Body':'t_arazi',
         'Pickup Body':'t_pikap','Sedan Body':'t_sedan','Sport body':'t_spor','SUV Body':'t_suv','Wagon Body':'t_steyson'}
def traffic_cfgs():
    g = cc.GLB(f'{PROC}/t_cars.glb'); j = g.j; W, parent = cc.world_mats(j)
    names = {i: n.get('name', '') for i, n in enumerate(j['nodes'])}
    bodies = {n: i for i, n in names.items() if n in TRAFFIC}
    wheels = [i for i, n in names.items() if n.startswith('Wheel_') and not any(p for p in cc.ancestors(i, parent) if names[p].startswith('Wheel_'))]
    bc = {b: W[i][:3, 3] for b, i in bodies.items()}
    groups = {b: [i] for b, i in bodies.items()}
    for w in wheels:
        p = W[w][:3, 3]; b = min(bc, key=lambda k: np.linalg.norm((bc[k] - p)[[0, 2]])); groups[b].append(w)
    cfgs = {}
    for b, nodes in groups.items():
        # yon: govde dugumunun dunya donusu; yerel eksenlerden yatay ve en uzun olani
        T = cc.load_tris(g, lambda ni, s=set(nodes): ni in s or any(a in s for a in cc.ancestors(ni, parent)))
        P = T['P'].reshape(-1, 3); c = P.mean(0); X = P[:, [0, 2]] - c[[0, 2]]
        ev, evec = np.linalg.eigh(X.T @ X); ax = evec[:, 1]
        radial = c[[0, 2]] / (np.linalg.norm(c[[0, 2]]) + 1e-9)
        if ax @ radial < 0: ax = -ax
        ang = np.degrees(np.arctan2(ax[0], ax[1]))
        cfgs[TNAME[b]] = dict(src=f'{PROC}/t_cars.glb', only_nodes=set(nodes), wheel_nodes=set(nodes[1:]), rotY=-ang + 180, length=None, scale=1.0, kind='traffic')
    return cfgs
ALL = dict(HERO); ALL.update(PROPS); ALL.update(traffic_cfgs())
report = {}
for key, cfg in ALL.items():
    if only and key not in only: continue
    res = cc.process(key, cfg, OUT, DBG)
    parts, mats = cc.build_parts(res)
    cc.write_outputs(key, res, parts, mats, OUT, os.path.join(DBG, key + '.glb'))
    ext = np.vstack([s['P'] + p['pivot'] for p in parts for s in p['subs']])
    report[key] = dict(tris=cc.stats(parts), mats=len(mats), black_tris=int(res['black'].sum()),
                       size=np.round(ext.max(0) - ext.min(0), 2).tolist(), parts=len(parts), wheels=[(w['name'], np.round(w['c'], 2).tolist(), round(w['r'], 2)) for w in res['wheels']])
    print(key, json.dumps(report[key]))
