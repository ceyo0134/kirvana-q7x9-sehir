"""Gercekci araba GLB -> Unity icin .bytes (KCR2) + kontrol icin debug GLB.

- Tekerlekleri geometriden otomatik bulur (4 adet, her biri ayri parca, pivot = aks merkezi)
- Logolari siyaha boyar: malzeme adi, dugum adi, doku (tamamen ya da bolge) ve
  on/arka orta hattaki kucuk parcalar (amblem sezgisi)
- Cikti eksenleri (glTF uzayi): Y yukari, on = +Z, tekerlek tabani y=0, aks ortasi x=z=0
  Unity'ye yazarken x aynalanir (sol el koordinat).
"""
import json, struct, io, os, re, sys
import numpy as np
from PIL import Image

CT = {5126: np.float32, 5123: np.uint16, 5125: np.uint32, 5121: np.uint8, 5122: np.int16, 5120: np.int8}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


class GLB:
    def __init__(self, path):
        b = open(path, 'rb').read()
        jl = struct.unpack('<I', b[12:16])[0]
        self.j = json.loads(b[20:20 + jl])
        o = 20 + jl
        bl = struct.unpack('<I', b[o:o + 4])[0]
        self.bin = b[o + 8:o + 8 + bl]

    def acc(self, i):
        j = self.j; a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]
        dt = np.dtype(CT[a['componentType']]).newbyteorder('<'); n = NC[a['type']]
        off = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        isz = dt.itemsize * n; stride = bv.get('byteStride', 0) or isz
        cnt = a['count']
        raw = np.frombuffer(self.bin, dtype=np.uint8, count=stride * (cnt - 1) + isz, offset=off)
        if stride == isz:
            out = np.frombuffer(raw.tobytes(), dtype=dt).reshape(cnt, n)
        else:
            idx = (np.arange(cnt)[:, None] * stride + np.arange(isz)[None, :])
            out = np.frombuffer(raw[idx].tobytes(), dtype=dt).reshape(cnt, n)
        out = out.astype(np.float64)
        if a.get('normalized'):
            out = out / float(np.iinfo(dt).max)
        return out if n > 1 else out[:, 0]

    def image_bytes(self, idx):
        im = self.j['images'][idx]; bv = self.j['bufferViews'][im['bufferView']]
        o = bv.get('byteOffset', 0)
        return self.bin[o:o + bv['byteLength']]


def qmat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def nodemat(n):
    if 'matrix' in n:
        return np.array(n['matrix'], dtype=np.float64).reshape(4, 4).T
    M = np.eye(4); M[:3, :3] = qmat(n.get('rotation', [0, 0, 0, 1])) @ np.diag(n.get('scale', [1, 1, 1]))
    M[:3, 3] = n.get('translation', [0, 0, 0]); return M


def world_mats(j):
    W = {}; parent = {}
    for i, n in enumerate(j['nodes']):
        for c in n.get('children', []): parent[c] = i
    def get(i):
        if i in W: return W[i]
        M = nodemat(j['nodes'][i])
        if i in parent: M = get(parent[i]) @ M
        W[i] = M; return M
    for i in range(len(j['nodes'])): get(i)
    return W, parent


def ancestors(i, parent):
    out = []
    while i in parent:
        i = parent[i]; out.append(i)
    return out


def load_tris(g, node_filter=None):
    """Tum ucgenleri dunya uzayinda topla. Donus: dict of arrays (tri bazli)."""
    j = g.j; W, parent = world_mats(j)
    P = []; N = []; U = []; MI = []; NI = []; COMP = []
    comp_base = 0
    roots = set()
    for s in j['scenes'][j.get('scene', 0)]['nodes']: roots.add(s)
    for ni, n in enumerate(j['nodes']):
        if 'mesh' not in n: continue
        if node_filter is not None and not node_filter(ni): continue
        M = W[ni]
        skin = j['skins'][n['skin']] if 'skin' in n else None
        for p in j['meshes'][n['mesh']]['primitives']:
            if p.get('mode', 4) != 4: continue
            a = p['attributes']
            pos = g.acc(a['POSITION'])
            nrm = g.acc(a['NORMAL']) if 'NORMAL' in a else None
            uv = g.acc(a['TEXCOORD_0']) if 'TEXCOORD_0' in a else np.zeros((len(pos), 2))
            if skin is not None and 'JOINTS_0' in a:
                jo = g.acc(a['JOINTS_0']).astype(int); we = g.acc(a['WEIGHTS_0'])
                ibm = g.acc(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
                JM = np.stack([W[jn] @ ibm[k] for k, jn in enumerate(skin['joints'])])
                Ms = np.einsum('vk,vkab->vab', we, JM[jo])
                pos = np.einsum('vab,vb->va', Ms[:, :3, :3], pos) + Ms[:, :3, 3]
                if nrm is not None: nrm = np.einsum('vab,vb->va', Ms[:, :3, :3], nrm)
            else:
                pos = (M[:3, :3] @ pos.T).T + M[:3, 3]
                if nrm is not None:
                    nm = np.linalg.inv(M[:3, :3]).T; nrm = (nm @ nrm.T).T
            idx = g.acc(p['indices']).astype(np.int64) if 'indices' in p else np.arange(len(pos))
            T = idx.reshape(-1, 3)
            tp = pos[T]
            if nrm is None:
                fn = np.cross(tp[:, 1] - tp[:, 0], tp[:, 2] - tp[:, 0])
                tn = np.repeat(fn[:, None, :], 3, axis=1)
            else:
                tn = nrm[T]
            tn = tn / (np.linalg.norm(tn, axis=2, keepdims=True) + 1e-12)
            mat = p.get('material', -1)
            # KHR_texture_transform (offset/scale)
            if mat >= 0:
                bt = j['materials'][mat].get('pbrMetallicRoughness', {}).get('baseColorTexture', {})
                tt = bt.get('extensions', {}).get('KHR_texture_transform')
                if tt:
                    uv = uv * np.array(tt.get('scale', [1, 1])) + np.array(tt.get('offset', [0, 0]))
            # baglantili bilesenler (union-find on vertex idx)
            par = np.arange(len(pos))
            def find(x):
                r = x
                while par[r] != r: r = par[r]
                while par[x] != r: par[x], x = r, par[x]
                return r
            for t in T:
                a0, a1, a2 = find(t[0]), find(t[1]), find(t[2])
                par[a1] = a0; par[find(a2)] = a0
            roots_v = np.array([find(t[0]) for t in T])
            _, comp = np.unique(roots_v, return_inverse=True)
            P.append(tp); N.append(tn); U.append(uv[T]); MI.append(np.full(len(T), mat)); NI.append(np.full(len(T), ni))
            COMP.append(comp + comp_base); comp_base += comp.max() + 1 if len(comp) else 0
    return dict(P=np.concatenate(P), N=np.concatenate(N), U=np.concatenate(U), M=np.concatenate(MI),
                NODE=np.concatenate(NI), COMP=np.concatenate(COMP))


def rot_y(deg):
    r = np.radians(deg); c, s = np.cos(r), np.sin(r)
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def comp_boxes(T):
    comp = T['COMP']; P = T['P'].reshape(-1, 3); cv = np.repeat(comp, 3)
    n = comp.max() + 1
    mn = np.full((n, 3), np.inf); mx = np.full((n, 3), -np.inf)
    np.minimum.at(mn, cv, P); np.maximum.at(mx, cv, P)
    return mn, mx


def find_wheels_by_mat(T, cfg):
    sel = T['MATNAME_MATCH']
    allP = T['P'].reshape(-1, 3)
    cz = (np.percentile(allP[:, 2], 1) + np.percentile(allP[:, 2], 99)) / 2
    wheels = []
    for sx in (1, -1):
        for sz in (1, -1):
            tc = T['P'].mean(1)
            q = sel & (tc[:, 0] * sx > 0.05) & ((tc[:, 2] - cz) * sz > 0.2)
            Q = T['P'][q].reshape(-1, 3)
            if len(Q) == 0: raise RuntimeError('lastik malzemesi bos')
            bmn = np.percentile(Q, 0.5, axis=0); bmx = np.percentile(Q, 99.5, axis=0)
            c = (bmn + bmx) / 2; r = max(bmx[1] - bmn[1], bmx[2] - bmn[2]) / 2
            wheels.append(dict(name=('wheel-' + ('front' if sz > 0 else 'back') + '-' + ('left' if sx > 0 else 'right')),
                               c=c, r=r, x0=bmn[0], x1=bmx[0]))
    return wheels


def find_wheels(T, cfg):
    if cfg.get('tire_mat'):
        return find_wheels_by_mat(T, cfg)
    mn, mx = comp_boxes(T)
    size = mx - mn; cen = (mn + mx) / 2
    allP = T['P'].reshape(-1, 3)
    ground = np.percentile(allP[:, 1], 0.5)
    halfw = np.percentile(np.abs(allP[:, 0]), 99)
    zmin, zmax = np.percentile(allP[:, 2], [1, 99])
    wheels = []
    for sx in (1, -1):
        for sz in (1, -1):
            cand = (size[:, 1] > 0.40) & (size[:, 1] < cfg.get('wheel_d_max', 1.25)) & (np.abs(size[:, 2] - size[:, 1]) < 0.3 * size[:, 1]) \
                   & (size[:, 0] > 0.04) & (size[:, 0] < cfg.get('wheel_w_max', 0.55)) & (mn[:, 1] < ground + 0.15) \
                   & (cen[:, 0] * sx > 0.35 * halfw) & (cen[:, 2] * sz > 0.12 * (zmax - zmin))
            if cfg.get('wheel_x_min'):
                cand &= np.abs(cen[:, 0]) > cfg['wheel_x_min']
            ids = np.where(cand)[0]
            if len(ids) == 0:
                raise RuntimeError(f'tekerlek bulunamadi sx={sx} sz={sz}')
            # en buyuk capli bilesen = lastik; ayni merkeze yakin olanlari birlestir
            big = ids[np.argmax(size[ids, 1])]
            c0 = cen[big]
            near = ids[(np.abs(cen[ids, 1] - c0[1]) < 0.12) & (np.abs(cen[ids, 2] - c0[2]) < 0.12) & (np.abs(cen[ids, 0] - c0[0]) < 0.4)]
            bmn = mn[near].min(0); bmx = mx[near].max(0)
            c = (bmn + bmx) / 2; r = max(bmx[1] - bmn[1], bmx[2] - bmn[2]) / 2
            wheels.append(dict(name=('wheel-' + ('front' if sz > 0 else 'back') + '-' + ('left' if sx > 0 else 'right')),
                               c=c, r=r, x0=bmn[0], x1=bmx[0]))
    return wheels


def assign_wheels(T, wheels, pad=0.035):
    P = T['P']; part = np.zeros(len(P), dtype=int)
    for k, w in enumerate(wheels):
        d = np.sqrt((P[:, :, 1] - w['c'][1]) ** 2 + (P[:, :, 2] - w['c'][2]) ** 2)
        inside = (d <= w['r'] * 1.04) & (P[:, :, 0] >= w['x0'] - pad) & (P[:, :, 0] <= w['x1'] + pad)
        part[inside.all(1)] = k + 1
    return part


def emblem_mask(T, part, cfg):
    """on/arka orta hattaki kucuk parcalar -> logo. Parcalanmis amblemler icin bolge genisletme."""
    mn, mx = comp_boxes(T); size = mx - mn; cen = (mn + mx) / 2
    allP = T['P'].reshape(-1, 3)
    zmin, zmax = allP[:, 2].min(), allP[:, 2].max(); ymax = allP[:, 1].max()
    lim = cfg.get('emblem_size', 0.24); zone = cfg.get('emblem_zone', 0.55)
    small = (size.max(1) < lim)
    center = np.abs(cen[:, 0]) < cfg.get('emblem_x', 0.13)
    frontback = (cen[:, 2] > zmax - zone) | (cen[:, 2] < zmin + zone)
    high = (cen[:, 1] > 0.18) & (cen[:, 1] < ymax * 0.85)
    seed = small & (size.max(1) > 0.015) & center & frontback & high
    m = seed[T['COMP']]
    if seed.any():
        tc = T['P'].mean(1); smallt = small[T['COMP']]
        pad = cfg.get('emblem_pad', 0.03)
        for c in np.where(seed)[0]:
            lo = mn[c] - pad; hi = mx[c] + pad
            m |= smallt & np.all((tc >= lo) & (tc <= hi), axis=1)
    return m


def mat_info(g, mi):
    if mi < 0:
        return dict(name='default', color=[0.8, 0.8, 0.8, 1], metal=0.0, rough=0.6, emis=[0, 0, 0], alpha='OPAQUE', tex=None)
    m = g.j['materials'][mi]; pb = m.get('pbrMetallicRoughness', {})
    ext = m.get('extensions', {})
    col = list(pb.get('baseColorFactor', [1, 1, 1, 1]))
    alpha = m.get('alphaMode', 'OPAQUE')
    tex = None
    if 'baseColorTexture' in pb:
        tex = g.j['textures'][pb['baseColorTexture']['index']].get('source')
    if 'KHR_materials_transmission' in ext and ext['KHR_materials_transmission'].get('transmissionFactor', 0) > 0.3:
        alpha = 'BLEND'; col = [min(col[0], 0.25), min(col[1], 0.25), min(col[2], 0.27), 0.35]
    if 'KHR_materials_pbrSpecularGlossiness' in ext:
        sg = ext['KHR_materials_pbrSpecularGlossiness']
        col = list(sg.get('diffuseFactor', col))
        if 'diffuseTexture' in sg: tex = g.j['textures'][sg['diffuseTexture']['index']].get('source')
    emis = list(m.get('emissiveFactor', [0, 0, 0]))
    if 'emissiveTexture' in m: emis = [0, 0, 0]
    es = ext.get('KHR_materials_emissive_strength', {}).get('emissiveStrength', 1.0)
    emis = [min(1.0, e * min(es, 2.0)) for e in emis]
    return dict(name=m.get('name', f'm{mi}'), color=col, metal=float(pb.get('metallicFactor', 1.0)),
                rough=float(pb.get('roughnessFactor', 1.0)), emis=emis, alpha=alpha, tex=tex)


BLACK = dict(name='LOGO_BLACK', color=[0.012, 0.012, 0.012, 1], metal=0.0, rough=0.9, emis=[0, 0, 0], alpha='OPAQUE', tex=None)


def process(key, cfg, outdir, dbgdir):
    g = GLB(cfg['src'])
    j = g.j
    nf = None
    if cfg.get('only_nodes') is not None:
        W, parent = world_mats(j)
        allowed = cfg['only_nodes']
        nf = lambda ni: (ni in allowed) or any(a in allowed for a in ancestors(ni, parent))
    T = load_tris(g, nf)
    # yalniz adi eslesen dugumler (paketten tek model ayirmak icin)
    if cfg.get('only_re'):
        rxo = re.compile(cfg['only_re'], re.I)
        W_, par_ = world_mats(j)
        nmo = [nd.get('name', '') for nd in j['nodes']]
        keep = np.array([bool(rxo.search(nmo[n])) or any(rxo.search(nmo[a]) for a in ancestors(n, par_)) for n in T['NODE']])
        for k in T: T[k] = T[k][keep]
    # disari atilacak dugumler (ornegin taksi lambasi)
    if cfg.get('drop_nodes'):
        rxn = re.compile(cfg['drop_nodes'], re.I)
        nmn = [nd.get('name', '') for nd in j['nodes']]
        dropn = np.array([bool(rxn.search(nmn[n])) for n in T['NODE']])
        for k in T: T[k] = T[k][~dropn]
    # disari atilacak malzemeler
    if cfg.get('drop_mats'):
        names = [mat_info(g, m)['name'] for m in range(len(j.get('materials', [])))]
        drop = np.array([bool(m >= 0 and re.search(cfg['drop_mats'], names[m])) for m in T['M']])
        for k in T: T[k] = T[k][~drop]
    # donus + olcek + merkez
    R = rot_y(cfg.get('rotY', 0))
    T['P'] = T['P'] @ R.T; T['N'] = T['N'] @ R.T
    # on/arka otomatik: far dugumleri +Z tarafinda olmali
    if cfg.get('auto_front'):
        fr, rr = cfg['auto_front']
        nmn = [nd.get('name', '') for nd in j['nodes']]
        rf = re.compile(fr, re.I); rb = re.compile(rr, re.I)
        if cfg.get('auto_front_mat'):
            mn_ = [mat_info(g, m)['name'] for m in range(len(j.get('materials', [])))]
            mf = np.array([bool(m >= 0 and rf.search(mn_[m])) for m in T['M']]); mb = np.array([bool(m >= 0 and rb.search(mn_[m])) for m in T['M']])
        else:
            mf = np.array([bool(rf.search(nmn[n])) for n in T['NODE']]); mb = np.array([bool(rb.search(nmn[n])) for n in T['NODE']])
        if mf.any() and mb.any():
            zf = T['P'][mf][:, :, 2].mean(); zb = T['P'][mb][:, :, 2].mean()
            if zf < zb:
                T['P'][:, :, 0] *= -1; T['P'][:, :, 2] *= -1; T['N'][:, :, 0] *= -1; T['N'][:, :, 2] *= -1
                print('  auto_front: 180 derece cevrildi')
    # kirpma: ucgen merkezi kutu icinde olanlar (ham, donmus koordinat): (x0, x1, z0, z1)
    if cfg.get('crop'):
        x0, x1, z0, z1 = cfg['crop']
        cen = T['P'].mean(1)
        keep = (cen[:, 0] >= x0) & (cen[:, 0] <= x1) & (cen[:, 2] >= z0) & (cen[:, 2] <= z1)
        for k in T: T[k] = T[k][keep]
    allP = T['P'].reshape(-1, 3)
    lo = np.percentile(allP, 0.2, axis=0); hi = np.percentile(allP, 99.8, axis=0)
    s = cfg['length'] / (hi[2] - lo[2]) if cfg.get('length') else cfg.get('scale', 1.0)
    if cfg.get('fit'):
        ax_, size_ = cfg['fit']; ai = 'xyz'.index(ax_)
        mn_, mx_ = allP.min(0), allP.max(0)
        s = size_ / max(1e-6, mx_[ai] - mn_[ai])
    T['P'] = T['P'] * s
    allP = T['P'].reshape(-1, 3)
    lo = np.percentile(allP, 0.2, axis=0); hi = np.percentile(allP, 99.8, axis=0)
    T['P'] -= np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2])
    if cfg.get('prop'):
        allP = T['P'].reshape(-1, 3)
        lo = allP.min(0); hi = allP.max(0)
        T['P'] -= np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2])
        if cfg.get('shift'):
            T['P'] += np.array([cfg['shift'][0], 0.0, cfg['shift'][1]])
        part = np.zeros(len(T['P']), dtype=int)
        infos = [mat_info(g, m) for m in range(len(j.get('materials', [])))]
        return dict(g=g, T=T, part=part, wheels=[], infos=infos, black=np.zeros(len(part), dtype=bool), img_override={}, scale=s)
    if cfg.get('wheel_node_re'):
        W_, par_ = world_mats(j); rx = re.compile(cfg['wheel_node_re'], re.I)
        nm = [nd.get('name', '') for nd in j['nodes']]
        T['MATNAME_MATCH'] = np.array([bool(rx.search(nm[n])) or any(rx.search(nm[a]) for a in ancestors(n, par_)) for n in T['NODE']])
        cfg = dict(cfg); cfg['tire_mat'] = 'x'
    elif cfg.get('wheel_nodes'):
        W_, par_ = world_mats(j); wn = cfg['wheel_nodes']
        T['MATNAME_MATCH'] = np.array([(n in wn) or any(a in wn for a in ancestors(n, par_)) for n in T['NODE']])
        cfg = dict(cfg); cfg['tire_mat'] = 'x'
    elif cfg.get('tire_mat'):
        rx = re.compile(cfg['tire_mat'])
        tn = [mat_info(g, m)['name'] for m in range(len(j.get('materials', [])))]
        T['MATNAME_MATCH'] = np.array([bool(m >= 0 and rx.search(tn[m])) for m in T['M']])
    if cfg.get('wheels_manual'):
        wheels = []
        wm = cfg['wheels_manual']
        if len(wm) == 2:   # [(on: cx,cy,cz,r,hw), (arka: cx,cy,cz,r,hw)] -> arka cz pozitif yazilir
            wm_list = [(wm[0], 1), (wm[1], -1)]
        else:
            wm_list = [(wm[0], 1), (wm[0], -1)]
        for (cx, cy, cz, r, hw), sz in wm_list:
            for sx in (1, -1):
                if True:
                    wheels.append(dict(name='wheel-' + ('front' if sz > 0 else 'back') + '-' + ('left' if sx > 0 else 'right'),
                                       c=np.array([cx * sx, cy, cz * sz]), r=r, x0=min(cx * sx - hw, cx * sx + hw), x1=max(cx * sx - hw, cx * sx + hw)))
        # sira: front-left, front-right, back-left, back-right ile uyumlu (find_wheels sirasi: sx 1,-1 dis dongu)
        order = {}
        wheels = [w for sx in (1, -1) for sz in (1, -1) for w in wheels if w['name'] == 'wheel-' + ('front' if sz > 0 else 'back') + '-' + ('left' if sx > 0 else 'right')]
    else:
        wheels = find_wheels(T, cfg)
    T.pop('MATNAME_MATCH', None)
    if cfg.get('wheel_r'):
        for w in wheels:
            if w['r'] < cfg['wheel_r']:
                grow = cfg['wheel_r'] - w['r']
                w['r'] = cfg['wheel_r']
                # lastik altini zemine indir: merkez ayni kalir, yaricap buyur
                w['x0'] -= 0.02; w['x1'] += 0.02
    # merkez: tekerlek ortasi, taban: lastik alti
    wc = np.mean([w['c'] for w in wheels], axis=0); wbot = np.mean([w['c'][1] - w['r'] for w in wheels])
    off = np.array([wc[0], wbot, wc[2]])
    T['P'] -= off
    for w in wheels: w['c'] = w['c'] - off; w['x0'] -= off[0]; w['x1'] -= off[0]
    part = assign_wheels(T, wheels)
    # malzemeler
    nm = len(j.get('materials', []))
    infos = [mat_info(g, m) for m in range(nm)]
    if cfg.get('force_opaque'):
        for inf in infos:
            if re.search(cfg['force_opaque'], inf['name']): inf['alpha'] = cfg.get('force_alpha', 'OPAQUE'); inf['color'] = list(cfg.get('force_color', inf['color'][:3] + [1.0]))
    black = np.zeros(len(T['M']), dtype=bool)
    if cfg.get('black_mats'):
        rx = re.compile(cfg['black_mats'])
        bm = np.array([bool(rx.search(infos[m]['name'])) if m >= 0 else False for m in T['M']])
        black |= bm
    if cfg.get('black_nodes'):
        rx = re.compile(cfg['black_nodes'])
        black |= np.array([bool(rx.search(j['nodes'][n].get('name', ''))) for n in T['NODE']])
    if cfg.get('emblems', True):
        black |= emblem_mask(T, part, cfg) & (part == 0)
    cap = cfg.get('cap_frac', 0.22)
    if cap:
        P = T['P']
        for k, w in enumerate(wheels):
            sel = part == k + 1
            d = np.sqrt((P[:, :, 1] - w['c'][1]) ** 2 + (P[:, :, 2] - w['c'][2]) ** 2)
            outer = np.abs(P[:, :, 0]) > (min(abs(w['x0']), abs(w['x1'])) + 0.35 * abs(w['x1'] - w['x0']))
            black |= sel & (d < cap * w['r']).all(1) & outer.all(1)
    # doku karartma
    img_override = {}
    for ii in cfg.get('black_images', []):
        img_override[ii] = 'all'
    for ii, rects in cfg.get('black_rects', {}).items():
        img_override[ii] = rects
    if cfg.get('wheel_color'):
        infos.append(dict(name='wheel_plain', color=list(cfg['wheel_color']) + [1.0], metal=0.25, rough=0.55, emis=[0, 0, 0], alpha='OPAQUE', tex=None))
        T['M'] = T['M'].copy(); T['M'][(part > 0) & (~black)] = len(infos) - 1
    return dict(g=g, T=T, part=part, wheels=wheels, infos=infos, black=black, img_override=img_override, scale=s, maxtex=cfg.get('maxtex', 4096))


def build_parts(res):
    T = res['T']; part = res['part']; infos = res['infos']; black = res['black']
    mats = []; mkey = {}
    def mat_id(mi, blk):
        info = BLACK if blk else (infos[mi] if mi >= 0 else mat_info(res['g'], -1))
        key = 'BLACK' if blk else (mi if info['tex'] is not None else json.dumps([round(c, 3) for c in info['color']] + [round(info['metal'], 2), round(info['rough'], 2), info['alpha']] + [round(e, 2) for e in info['emis']]))
        if key not in mkey:
            mkey[key] = len(mats); mats.append(info)
        return mkey[key]
    tri_mat = np.array([mat_id(m, b) for m, b in zip(T['M'], black)])
    names = ['body'] + [w['name'] for w in res['wheels']]
    pivots = [np.zeros(3)] + [w['c'].copy() for w in res['wheels']]
    parts = []
    for k in range(len(names)):
        sel = part == k
        subs = []
        for mid in np.unique(tri_mat[sel]):
            ss = sel & (tri_mat == mid)
            P = T['P'][ss].reshape(-1, 3) - pivots[k]
            N = T['N'][ss].reshape(-1, 3); U = T['U'][ss].reshape(-1, 2)
            # tepe paylasimi: ayni (P,N,U) olanlari birlestir
            key = np.round(np.hstack([P, N * 0.5, U]), 5)
            uk, inv = np.unique(key, axis=0, return_inverse=True)
            inv = inv.reshape(-1)
            first = np.zeros(len(uk), dtype=int); first[inv[::-1]] = np.arange(len(inv))[::-1]
            subs.append(dict(mat=int(mid), P=P[first], N=N[first], U=U[first], I=inv.astype(np.int64)))
        parts.append(dict(name=names[k], pivot=pivots[k], subs=subs))
    return parts, mats


def texture_png(res, img_idx, maxsize=512):
    g = res['g']; data = g.image_bytes(img_idx)
    im = Image.open(io.BytesIO(data)); im.load()
    has_alpha = im.mode in ('RGBA', 'LA') or (im.mode == 'P' and 'transparency' in im.info)
    im = im.convert('RGBA' if has_alpha else 'RGB')
    if max(im.size) > maxsize:
        r = maxsize / max(im.size); im = im.resize((max(4, int(im.size[0] * r)), max(4, int(im.size[1] * r))), Image.LANCZOS)
    ov = res['img_override'].get(img_idx)
    if ov == 'all':
        blk = Image.new(im.mode, im.size, (8, 8, 8, 255) if im.mode == 'RGBA' else (8, 8, 8))
        if im.mode == 'RGBA': blk.putalpha(im.getchannel('A'))
        im = blk
    elif ov:
        from PIL import ImageDraw
        d = ImageDraw.Draw(im)
        for (x0, y0, x1, y1) in ov:
            d.rectangle([x0 * im.size[0], y0 * im.size[1], x1 * im.size[0], y1 * im.size[1]], fill=(8, 8, 8, 255) if im.mode == 'RGBA' else (8, 8, 8))
    return im, has_alpha


def write_outputs(key, res, parts, mats, unity_dir, dbg_path):
    os.makedirs(unity_dir, exist_ok=True)
    texfiles = {}
    for m in mats:
        if m['tex'] is not None and m['tex'] not in texfiles:
            im, ha = texture_png(res, m['tex'], res.get('maxtex', 4096))
            if ha:
                fn = f'{key}_t{m["tex"]}.png'
                im.save(os.path.join(unity_dir, fn), optimize=True)
            else:
                fn = f'{key}_t{m["tex"]}.jpg'
                im.convert('RGB').save(os.path.join(unity_dir, fn), quality=90, optimize=True)
            texfiles[m['tex']] = (fn, im, ha)
    # --- Unity .bytes (KCR2), x aynali, ucgen sirasi ters, v=1-v
    with open(os.path.join(unity_dir, key + '.bytes'), 'wb') as f:
        f.write(b'KCR2')
        f.write(struct.pack('<i', len(mats)))
        for m in mats:
            nb = m['name'].encode()[:60]; f.write(struct.pack('<i', len(nb))); f.write(nb)
            f.write(struct.pack('<4f', *[float(c) for c in m['color']]))
            f.write(struct.pack('<2f', m['metal'], 1.0 - m['rough']))
            f.write(struct.pack('<3f', *[float(e) for e in m['emis']]))
            f.write(struct.pack('<i', {'OPAQUE': 0, 'MASK': 1, 'BLEND': 2}.get(m['alpha'], 0)))
            tn = (texfiles[m['tex']][0][:-4] if m['tex'] is not None else '').encode()
            f.write(struct.pack('<i', len(tn))); f.write(tn)
        f.write(struct.pack('<i', len(parts)))
        for p in parts:
            nb = p['name'].encode(); f.write(struct.pack('<i', len(nb))); f.write(nb)
            pv = p['pivot'].copy(); pv[0] *= -1
            f.write(struct.pack('<3f', *pv))
            f.write(struct.pack('<i', len(p['subs'])))
            for s in p['subs']:
                P = s['P'].copy(); P[:, 0] *= -1; N = s['N'].copy(); N[:, 0] *= -1
                U = s['U'].copy(); U[:, 1] = 1 - U[:, 1]
                I = s['I'].reshape(-1, 3)[:, [0, 2, 1]].reshape(-1)
                f.write(struct.pack('<ii', s['mat'], len(P)))
                f.write(P.astype('<f4').tobytes()); f.write(N.astype('<f4').tobytes()); f.write(U.astype('<f4').tobytes())
                f.write(struct.pack('<i', len(I))); f.write(I.astype('<i4').tobytes())
    # --- debug GLB (glTF uzayi)
    if dbg_path:
        write_debug_glb(dbg_path, parts, mats, texfiles)


def write_debug_glb(path, parts, mats, texfiles):
    binb = bytearray(); bvs = []; accs = []
    def add(arr, target, comp, typ, mm=False):
        arr = np.ascontiguousarray(arr); off = len(binb); binb.extend(arr.tobytes())
        while len(binb) % 4: binb.append(0)
        bvs.append(dict(buffer=0, byteOffset=off, byteLength=arr.nbytes, **({'target': target} if target else {})))
        a = dict(bufferView=len(bvs) - 1, componentType=comp, count=len(arr), type=typ)
        if mm: a['min'] = arr.min(0).tolist(); a['max'] = arr.max(0).tolist()
        accs.append(a); return len(accs) - 1
    images = []; textures = []; texmap = {}
    for ti, (fn, im, ha) in texfiles.items():
        bio = io.BytesIO(); im.save(bio, 'PNG'); d = bio.getvalue(); off = len(binb); binb.extend(d)
        while len(binb) % 4: binb.append(0)
        bvs.append(dict(buffer=0, byteOffset=off, byteLength=len(d)))
        images.append(dict(bufferView=len(bvs) - 1, mimeType='image/png')); textures.append(dict(source=len(images) - 1))
        texmap[ti] = len(textures) - 1
    gm = []
    for m in mats:
        d = dict(name=m['name'], pbrMetallicRoughness=dict(baseColorFactor=[float(c) for c in m['color']], metallicFactor=m['metal'], roughnessFactor=m['rough']),
                 emissiveFactor=[float(e) for e in m['emis']], doubleSided=bool(m.get('dbl_dbg', False)))
        if m['alpha'] != 'OPAQUE': d['alphaMode'] = m['alpha']
        if m['tex'] is not None: d['pbrMetallicRoughness']['baseColorTexture'] = dict(index=texmap[m['tex']])
        gm.append(d)
    meshes = []; nodes = []
    for p in parts:
        prims = []
        for s in p['subs']:
            prims.append(dict(attributes=dict(POSITION=add(s['P'].astype('<f4'), 34962, 5126, 'VEC3', True),
                                              NORMAL=add(s['N'].astype('<f4'), 34962, 5126, 'VEC3'),
                                              TEXCOORD_0=add(s['U'].astype('<f4'), 34962, 5126, 'VEC2')),
                              indices=add(s['I'].astype('<u4'), 34963, 5125, 'SCALAR'), material=s['mat']))
        meshes.append(dict(name=p['name'], primitives=prims))
        nodes.append(dict(name=p['name'], mesh=len(meshes) - 1, translation=[float(v) for v in p['pivot']]))
    j = dict(asset=dict(version='2.0'), scene=0, scenes=[dict(nodes=list(range(len(nodes))))], nodes=nodes, meshes=meshes,
             materials=gm, accessors=accs, bufferViews=bvs, buffers=[dict(byteLength=len(binb))])
    if images: j['images'] = images; j['textures'] = textures; j['samplers'] = []
    js = json.dumps(j).encode()
    while len(js) % 4: js += b' '
    out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(binb))
    out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(binb), 0x004E4942) + bytes(binb)
    open(path, 'wb').write(out)


def stats(parts):
    return sum(len(s['I']) // 3 for p in parts for s in p['subs'])
