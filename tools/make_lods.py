"""Arac LOD1 uretici: KCR2 -> tek mesh (malzeme no u koordinatinda) -> gltf-transform weld+simplify (meshoptimizer) -> KLD1.
Uzak gorunumde vertex kumelemenin yaptigi delikli/lekeli goruntu yerine duzgun sadelestirme."""
import struct, json, sys, os, subprocess, glob
import numpy as np

def rs(b, o):
    n = struct.unpack_from('<i', b, o)[0]; o += 4
    return b[o:o + n].decode('utf8', 'replace'), o + n

def read_kcr2(path):
    b = open(path, 'rb').read()
    assert b[:4] == b'KCR2'
    o = 4
    nm = struct.unpack_from('<i', b, o)[0]; o += 4
    for i in range(nm):
        _, o = rs(b, o); o += 16 + 8 + 12 + 4; _, o = rs(b, o)
    np_ = struct.unpack_from('<i', b, o)[0]; o += 4
    P, N, M, I = [], [], [], []
    base = 0
    for p in range(np_):
        _, o = rs(b, o)
        piv = np.array(struct.unpack_from('<3f', b, o)); o += 12
        ns = struct.unpack_from('<i', b, o)[0]; o += 4
        for s in range(ns):
            mi, nv = struct.unpack_from('<2i', b, o); o += 8
            pos = np.frombuffer(b, '<f4', nv * 3, o).reshape(nv, 3) + piv; o += nv * 12
            nrm = np.frombuffer(b, '<f4', nv * 3, o).reshape(nv, 3); o += nv * 12
            o += nv * 8
            ni = struct.unpack_from('<i', b, o)[0]; o += 4
            idx = np.frombuffer(b, '<i4', ni, o); o += ni * 4
            P.append(pos); N.append(nrm); M.append(np.full(nv, mi, np.float32)); I.append(idx + base)
            base += nv
    return nm, np.vstack(P).astype(np.float32), np.vstack(N).astype(np.float32), np.concatenate(M), np.concatenate(I).astype(np.uint32)

def write_glb(path, P, N, M, I):
    uv = np.stack([M + 0.5, np.zeros_like(M)], 1).astype(np.float32)
    bufs = [P.tobytes(), uv.tobytes(), I.tobytes()]
    offs, blob = [], b''
    for x in bufs:
        offs.append(len(blob)); blob += x
        while len(blob) % 4: blob += b'\0'
    n = len(P)
    j = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"mesh": 0}],
         "meshes": [{"primitives": [{"attributes": {"POSITION": 0, "TEXCOORD_0": 1}, "indices": 2}]}],
         "buffers": [{"byteLength": len(blob)}],
         "bufferViews": [{"buffer": 0, "byteOffset": offs[0], "byteLength": len(bufs[0])},
                         {"buffer": 0, "byteOffset": offs[1], "byteLength": len(bufs[1])},
                         {"buffer": 0, "byteOffset": offs[2], "byteLength": len(bufs[2]), "target": 34963}],
         "accessors": [{"bufferView": 0, "componentType": 5126, "count": n, "type": "VEC3", "min": P.min(0).tolist(), "max": P.max(0).tolist()},
                       {"bufferView": 1, "componentType": 5126, "count": n, "type": "VEC2"},
                       {"bufferView": 2, "componentType": 5125, "count": len(I), "type": "SCALAR"}]}
    js = json.dumps(j).encode()
    while len(js) % 4: js += b' '
    out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(blob))
    out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(blob), 0x004E4942) + blob
    open(path, 'wb').write(out)

def read_glb(path):
    b = open(path, 'rb').read()
    jl = struct.unpack_from('<I', b, 12)[0]
    j = json.loads(b[20:20 + jl])
    bo = 20 + jl + 8
    bin_ = b[bo:]
    def acc(i):
        a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]
        off = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        dt = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}[a['componentType']]
        nc = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        stride = bv.get('byteStride', 0)
        itemsize = np.dtype(dt).itemsize * nc
        if stride and stride != itemsize:
            ln = (a['count'] - 1) * stride + itemsize
            raw = np.frombuffer(bin_, np.uint8, ln, off)
            rows = np.lib.stride_tricks.as_strided(raw, shape=(a['count'], itemsize), strides=(stride, 1))
            arr = np.frombuffer(np.ascontiguousarray(rows).tobytes(), dt)
            return arr.reshape(a['count'], nc) if nc > 1 else arr
        arr = np.frombuffer(bin_, dt, a['count'] * nc, off)
        return arr.reshape(a['count'], nc) if nc > 1 else arr
    P, N, U, I = [], [], [], []
    base = 0
    for m in j['meshes']:
        for pr in m['primitives']:
            p = acc(pr['attributes']['POSITION']); u = acc(pr['attributes']['TEXCOORD_0'])
            n = acc(pr['attributes']['NORMAL']) if 'NORMAL' in pr['attributes'] else np.zeros_like(p)
            ii = acc(pr['indices']).astype(np.uint32)
            P.append(p); N.append(n); U.append(u); I.append(ii + base); base += len(p)
    return np.vstack(P).astype(np.float32), np.vstack(N).astype(np.float32), np.vstack(U).astype(np.float32), np.concatenate(I).astype(np.uint32)

def read_mats(path):
    b = open(path, 'rb').read(); o = 4
    nm = struct.unpack_from('<i', b, o)[0]; o += 4
    cols = []
    for i in range(nm):
        _, o = rs(b, o); c = struct.unpack_from('<4f', b, o); o += 16 + 8 + 12 + 4; t, o = rs(b, o)
        cols.append((c, t))
    return cols

def simplify_groups(P, M, I, target, keep_border, keep_mats=()):
    import pyfqmr
    T = I.reshape(-1, 3)
    fm = M[T[:, 0]].astype(np.int32)
    total = len(T)
    outV, outF, outM = [], [], []
    base = 0
    for mi in np.unique(fm):
        F = T[fm == mi]
        used, inv = np.unique(F.ravel(), return_inverse=True)
        V = P[used]
        F2 = inv.reshape(-1, 3)
        # 1 mm kaynak
        q = np.round(V / 1e-3).astype(np.int64)
        u, inv2, = np.unique(q, axis=0, return_inverse=True)[1:3] if False else (None, None)
        uq, first, inv2 = np.unique(q, axis=0, return_index=True, return_inverse=True)
        V = V[first]
        F2 = inv2.reshape(-1)[F2]
        F2 = F2[(F2[:, 0] != F2[:, 1]) & (F2[:, 1] != F2[:, 2]) & (F2[:, 0] != F2[:, 2])]
        n = len(F2)
        if n == 0: continue
        tgt = max(8, int(round(n * target / total)))
        if mi in keep_mats: tgt = n          # cam vb. saydam parcalar oldugu gibi (pencere deligi olmasin)
        if n > tgt + 8:
            sp = pyfqmr.Simplify()
            sp.setMesh(V.astype(np.float64), F2.astype(np.int32))
            sp.simplify_mesh(target_count=tgt, aggressiveness=6, preserve_border=keep_border, verbose=0)
            V, F2, _ = sp.getMesh()
        if len(F2) == 0: continue
        outV.append(np.asarray(V, np.float32)); outF.append(np.asarray(F2, np.int64) + base); outM.append(np.full(len(V), mi, np.int32))
        base += len(V)
    return np.vstack(outV), np.concatenate(outM), np.vstack(outF).astype(np.uint32).ravel()

def split_normals(P, M, I, crease_deg=60.0):
    """Kaynakta (weld) ust uste binen on/arka yuzler ayni koseyi paylasiyor; duz toplamada normal sifirlanip
    shader'da NaN/sonsuz parlaklik (ekranda beyaz leke) yapiyordu. Her koseyi, yuz normali kume yonune
    crease_deg'den yakin olan yuzlere gore boler: iki yuzlu parcalar ve keskin kenarlar ayri normal alir."""
    import math
    T = np.asarray(I, np.int64).reshape(-1, 3)
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]).astype(np.float64)
    ar = np.linalg.norm(fn, axis=1)
    ok = ar > 1e-12
    T, fn, ar = T[ok], fn[ok], ar[ok]
    fu = (fn / ar[:, None]).tolist()
    fnl = fn.tolist()
    ct = math.cos(math.radians(crease_deg))
    corners = T.ravel()
    order = np.argsort(corners, kind='stable')
    bnd = np.searchsorted(corners[order], np.arange(len(P) + 1)).tolist()
    order = order.tolist()
    src, newN = [], []
    cidx = np.empty(len(corners), np.int64)
    for v in range(len(P)):
        a, b = bnd[v], bnd[v + 1]
        if a == b: continue
        cl = []
        for c in order[a:b]:
            f = c // 3
            ux, uy, uz = fu[f]
            hit = None
            for k in cl:
                if k[3] * ux + k[4] * uy + k[5] * uz > ct: hit = k; break
            if hit is None:
                hit = [0.0, 0.0, 0.0, ux, uy, uz, len(src)]
                cl.append(hit); src.append(v)
            w = fnl[f]
            hit[0] += w[0]; hit[1] += w[1]; hit[2] += w[2]
            cidx[c] = hit[6]
        for k in cl:
            l = math.sqrt(k[0] * k[0] + k[1] * k[1] + k[2] * k[2])
            newN.append((k[0] / l, k[1] / l, k[2] / l) if l > 1e-12 else (k[3], k[4], k[5]))
    src = np.array(src, np.int64)
    return P[src].astype(np.float32), np.array(newN, np.float32), np.asarray(M)[src].astype(np.int32), cidx.astype(np.uint32)

def write_kld(out, sP, sN, mi, sI):
    with open(out, 'wb') as fo:
        fo.write(b'KLD1'); fo.write(struct.pack('<i', len(sP)))
        fo.write(sP.astype('<f4').tobytes()); fo.write(sN.astype('<f4').tobytes()); fo.write(mi.astype('<i4').tobytes())
        fo.write(struct.pack('<i', len(sI))); fo.write(sI.astype('<i4').tobytes())

def read_kld(path):
    b = open(path, 'rb').read(); assert b[:4] == b'KLD1'
    nv = struct.unpack_from('<i', b, 4)[0]; o = 8
    P = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3).copy(); o += nv * 24
    M = np.frombuffer(b, '<i4', nv, o).copy(); o += nv * 4
    ni = struct.unpack_from('<i', b, o)[0]; o += 4
    return P, M, np.frombuffer(b, '<i4', ni, o).copy()

def fix_normals(cardir):
    for f in sorted(glob.glob(os.path.join(cardir, '*.lod.bytes'))):
        P, M, I = read_kld(f)
        sP, sN, mi, sI = split_normals(P, M, I)
        write_kld(f, sP, sN, mi, sI)
        print('%-28s v %6d -> %6d  ucgen %6d' % (os.path.basename(f), len(P), len(sP), len(sI) // 3))

def read_kcr2_parts(path):
    """KCR2 -> [(ad, pivot, P(yerel), N, M, I)] parca parca."""
    b = open(path, 'rb').read()
    assert b[:4] == b'KCR2'
    o = 4
    nm = struct.unpack_from('<i', b, o)[0]; o += 4
    for i in range(nm):
        _, o = rs(b, o); o += 16 + 8 + 12 + 4; _, o = rs(b, o)
    np_ = struct.unpack_from('<i', b, o)[0]; o += 4
    out = []
    for p in range(np_):
        name, o = rs(b, o)
        piv = np.array(struct.unpack_from('<3f', b, o), np.float32); o += 12
        ns = struct.unpack_from('<i', b, o)[0]; o += 4
        P, N, M, I = [], [], [], []; base = 0
        for s in range(ns):
            mi, nv = struct.unpack_from('<2i', b, o); o += 8
            P.append(np.frombuffer(b, '<f4', nv * 3, o).reshape(nv, 3)); o += nv * 12
            N.append(np.frombuffer(b, '<f4', nv * 3, o).reshape(nv, 3)); o += nv * 12
            o += nv * 8
            ni = struct.unpack_from('<i', b, o)[0]; o += 4
            I.append(np.frombuffer(b, '<i4', ni, o) + base); o += ni * 4
            M.append(np.full(nv, mi, np.float32)); base += nv
        if not P: continue
        out.append((name, piv, np.vstack(P).astype(np.float32), np.vstack(N).astype(np.float32), np.concatenate(M), np.concatenate(I).astype(np.uint32)))
    return out

def write_kld2(out, items):
    """KLD2: parca listesi (ad, pivot, KLD1 govdesi). Tekerler ayri: uzak modelde de donerler."""
    with open(out, 'wb') as fo:
        fo.write(b'KLD2'); fo.write(struct.pack('<i', len(items)))
        for name, piv, sP, sN, mi, sI in items:
            nb = name.encode(); fo.write(struct.pack('<i', len(nb)) + nb + struct.pack('<3f', *piv))
            fo.write(struct.pack('<i', len(sP)))
            fo.write(sP.astype('<f4').tobytes()); fo.write(sN.astype('<f4').tobytes()); fo.write(mi.astype('<i4').tobytes())
            fo.write(struct.pack('<i', len(sI))); fo.write(sI.astype('<i4').tobytes())

def main(cardir, target=12000, wheel_target=520):
    for f in sorted(glob.glob(os.path.join(cardir, '*.bytes'))):
        if f.endswith('.lod.bytes'): continue
        key = os.path.basename(f)[:-6]
        parts = read_kcr2_parts(f)
        tris = sum(len(p[5]) // 3 for p in parts)
        if tris < 3000: print(key, 'kucuk, atlandi', tris); continue
        cols = read_mats(f)
        glass = [i for i, (c, t) in enumerate(cols) if c[3] < 0.95]
        body = [p for p in parts if not p[0].startswith('wheel')]
        wheels = [p for p in parts if p[0].startswith('wheel')]
        # cam oldugu gibi kalir (pencere deligi olmasin) ama cok ucgenli saydam malzeme (izgara, far ici) sadelestirilir
        cnt = {}
        for name, piv, pP, pN, pM, pI in body:
            fm = pM[pI.reshape(-1, 3)[:, 0]].astype(int)
            for mi_, c_ in zip(*np.unique(fm, return_counts=True)): cnt[mi_] = cnt.get(mi_, 0) + c_
        glass = [i for i in glass if cnt.get(i, 0) < 2500]
        # govde: teker disi tum parcalar tek mesh (pivot eklenmis)
        P, M, I, base = [], [], [], 0
        for name, piv, pP, pN, pM, pI in body:
            P.append(pP + piv); M.append(pM); I.append(pI + base); base += len(pP)
        items = []
        bt = target - wheel_target * len(wheels)
        aP, aM, aI = np.vstack(P), np.concatenate(M), np.concatenate(I).astype(np.uint32)
        sP, mi, sI = simplify_groups(aP, aM, aI, bt, True, glass)

        sP, sN, mi, sI = split_normals(sP, mi, sI)
        items.append(('body', np.zeros(3, np.float32), sP, sN, mi, sI))
        wt = 0
        for name, piv, pP, pN, pM, pI in wheels:
            n = len(pI) // 3
            if n > wheel_target * 1.3:
                wP, wmi, wI = simplify_groups(pP, pM, pI, wheel_target, False)
            else:
                wP, wmi, wI = pP, pM.astype(np.int32), pI
            wP, wN, wmi, wI = split_normals(np.asarray(wP, np.float32), wmi, wI)
            items.append((name, piv, wP, wN, wmi, wI)); wt += len(wI) // 3
        write_kld2(os.path.join(cardir, key + '.lod.bytes'), items)
        print('%-22s %6d -> govde %5d + teker %4d ucgen' % (key, tris, len(sI) // 3, wt))

if __name__ == '__main__':
    if len(sys.argv) > 2 and sys.argv[2] == 'normal': fix_normals(sys.argv[1]); sys.exit()
    main(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 11000)
