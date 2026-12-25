"""Bina ve agac modelleri icin uzak hal (LOD) + 'arkasini kapatir' kutusu.
KCR2 -> <ad>.lod  ("KPL1", kademe sayisi, [malzeme sayisi, [mi, nv, P, N, U, ni, I]...]..., kutu 5 float: cx cz hx hz h (h=0 yok))
Kademe 0: gorunmeyecek kadar kucuk ayrintisi temizlenmis yakin model, 1: ~45 m, 2: ~120 m sonrasi."""
import struct, glob, os, sys, json, subprocess, tempfile
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy import ndimage
D = 'Assets/PropData/'

def oku(p):
    b = open(p, 'rb').read(); o = 4
    def rs(o):
        n = struct.unpack_from('<i', b, o)[0]; return b[o + 4:o + 4 + n].decode('utf8', 'replace'), o + 4 + n
    nm = struct.unpack_from('<i', b, o)[0]; o += 4; M = []
    for i in range(nm):
        n, o = rs(o); f = struct.unpack_from('<9f', b, o); o += 36; am = struct.unpack_from('<i', b, o)[0]; o += 4; t, o = rs(o); M.append((n, f, am, t))
    npc = struct.unpack_from('<i', b, o)[0]; o += 4; S = {}
    for _ in range(npc):
        _, o = rs(o); piv = np.array(struct.unpack_from('<3f', b, o), 'f'); o += 12; ns = struct.unpack_from('<i', b, o)[0]; o += 4
        for s in range(ns):
            mi, nv = struct.unpack_from('<2i', b, o); o += 8
            P = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3) + piv; o += nv * 12
            N = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12
            U = np.frombuffer(b, '<f4', nv * 2, o).reshape(-1, 2); o += nv * 8
            ni = struct.unpack_from('<i', b, o)[0]; o += 4
            I = np.frombuffer(b, '<i4', ni, o).reshape(-1, 3); o += ni * 4
            S.setdefault(mi, []).append((P, N, U, I))
    out = {}
    for mi, l in S.items():
        base = np.cumsum([0] + [len(x[0]) for x in l])
        out[mi] = tuple(np.vstack([x[k] for x in l]).astype('f4') for k in range(3)) + (np.vstack([x[3] + base[i] for i, x in enumerate(l)]).astype('u4'),)
    return M, out

def kaynak(P, N, U, I):
    """Ayni kose noktalarini birlestir, bozuk ucgenleri at."""
    key = np.hstack([np.round(P * 2000), np.round(N * 50), np.round(U * 4096)]).astype(np.int64)
    _, ix, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    inv = inv.reshape(-1); I = inv[I]
    I = I[(I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2])]
    return P[ix], N[ix], U[ix], I.astype('u4')

def alan(P, I): return np.linalg.norm(np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]), axis=1) / 2

def bilesen(P, I):
    """Konuma gore bagli parcalar (ucgen basina parca no) ve boylari."""
    _, inv = np.unique(np.round(P * 500).astype(np.int64), axis=0, return_inverse=True); inv = inv.reshape(-1); J = inv[I]
    n = inv.max() + 1
    g = coo_matrix((np.ones(len(J) * 2), (np.r_[J[:, 0], J[:, 1]], np.r_[J[:, 1], J[:, 2]])), shape=(n, n))
    _, lab = connected_components(g, directed=False)
    tl = lab[J[:, 0]]; u, tl = np.unique(tl, return_inverse=True); tl = tl.reshape(-1)
    mn = np.full((len(u), 3), 1e9); mx = -mn
    for k in range(3): np.minimum.at(mn, tl, P[I[:, k]]); np.maximum.at(mx, tl, P[I[:, k]])
    return tl, mn, mx

def topla(P, N, U, I):
    u, inv = np.unique(I.reshape(-1), return_inverse=True)
    return P[u], N[u], U[u], inv.reshape(-1, 3).astype('u4')

ISLER = []
def sade(P, N, U, I, err, kad):
    """Kuyruga atar; sonuc doldurulacak liste dondurur."""
    ISLER.append((P, N, U, I, err, kad, r := [])); return r

def calistir():
    t = tempfile.mkdtemp(); L = []
    for i, (P, N, U, I, e, kd, r) in enumerate(ISLER):
        with open(f'{t}/{i}.a', 'wb') as f:
            f.write(struct.pack('<iif', len(P), I.size, e)); f.write(P.astype('<f4').tobytes())
            f.write(np.hstack([N, U]).astype('<f4').tobytes()); f.write(I.astype('<u4').tobytes())
        L.append(json.dumps({'dosya': f'{t}/{i}.a', 'kademe': kd, 'cikti': f'{t}/{i}.b'}))
    subprocess.run(['node', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sade.mjs')], input='\n'.join(L).encode(), check=True)
    for i, (P, N, U, I, e, kd, r) in enumerate(ISLER): r.append(topla(P, N, U, np.fromfile(f'{t}/{i}.b', '<u4').reshape(-1, 3)))
    ISLER.clear()

def yaprak(P, N, U, I, oran, rng):
    """Agac: yaprak kartlarinin bir kismi kalir, kalanlar buyur (doluluk ayni gorunur)."""
    tl, mn, mx = bilesen(P, I); n = len(mn)
    if n < 60: return P, N, U, I
    say = max(8, int(n * oran)); sec = np.zeros(n, bool); sec[rng.permutation(n)[:say]] = True
    m = sec[tl]; P2, N2, U2, I2 = topla(P, N, U, I[m]); tl2, mn2, mx2 = bilesen(P2, I2)
    vk = np.zeros(len(P2), int); vk[I2.reshape(-1)] = np.repeat(tl2, 3); c = (mn2 + mx2) / 2
    s = min(1.9, (n / say) ** 0.5 * 0.97)
    return (c[vk] + (P2 - c[vk]) * s).astype('f4'), N2, U2, I2

def kutu(S):
    """Duvarlarin icinde kalan en genis kutu: bu kutudan gecen her bakis mutlaka duvara carpar."""
    P = np.vstack([v[0][v[3]].reshape(-1, 3, 3) for v in S.values()])
    mn, mx = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0); sz = mx - mn
    c = max(0.2, max(sz[0], sz[2]) / 260); w, d = int(sz[0] / c) + 5, int(sz[2] / c) + 5
    dolu = None; en = (0, None)
    H = np.arange(0.5, sz[1] - 0.3, max(0.7, sz[1] / 60))
    for h in H:
        y = mn[1] + h; a = P[(P[:, :, 1].min(1) <= y) & (P[:, :, 1].max(1) >= y)]
        g = np.zeros((w, d), bool)
        if len(a):
            ps = []
            for i, j in ((0, 1), (1, 2), (2, 0)):
                p, q = a[:, i], a[:, j]; dy = q[:, 1] - p[:, 1]; ok = (p[:, 1] - y) * (q[:, 1] - y) <= 0
                t = np.where(np.abs(dy) > 1e-6, (y - p[:, 1]) / np.where(np.abs(dy) > 1e-6, dy, 1), 0)
                ps.append((p + (q - p) * t[:, None], ok))
            for (p, o1), (q, o2) in ((ps[0], ps[1]), (ps[1], ps[2]), (ps[2], ps[0])):
                m = o1 & o2
                if not m.any(): continue
                p, q = p[m], q[m]; L = np.linalg.norm((q - p)[:, [0, 2]], axis=1); n = int(L.max() / c * 2) + 2
                for t in np.linspace(0, 1, n):
                    r = p + (q - p) * t; g[((r[:, 0] - mn[0]) / c + 2).astype(int), ((r[:, 2] - mn[2]) / c + 2).astype(int)] = True
        # disaridan ulasilamayan = duvarla cevrili
        lab, _ = ndimage.label(~g); ic = (lab != lab[0, 0])
        ic &= ~g; ic = ndimage.binary_dilation(ic, iterations=1)
        dolu = ic if dolu is None else dolu & ic
        if not dolu.any(): break
        # en buyuk dikdortgen (yigin yontemi)
        hh = np.zeros(d, int); best = (0, None)
        for x in range(w):
            hh = np.where(dolu[x], hh + 1, 0); st = []
            for z in range(d + 1):
                cur = hh[z] if z < d else 0; s0 = z
                while st and st[-1][1] >= cur:
                    s0, q = st.pop(); A = q * (z - s0)
                    if A > best[0]: best = (A, (x - q + 1, x + 1, s0, z))
                st.append((s0, cur))
        if best[1] is None: break
        x0, x1, z0, z1 = best[1]; ex, ez = (x1 - x0) * c, (z1 - z0) * c
        skor = (ex + ez) * h
        if ex > 2 and ez > 2 and h > 2 and skor > en[0]:
            en = (skor, (mn[0] + ((x0 + x1) / 2 - 2) * c, mn[2] + ((z0 + z1) / 2 - 2) * c, ex / 2, ez / 2, y))
    return en[1] or (0, 0, 0, 0, 0)

def yaz(p, lods, k):
    with open(p, 'wb') as f:
        f.write(b'KPL1' + struct.pack('<i', len(lods)))
        for S in lods:
            S = {m: v for m, v in S.items() if len(v[3])}
            f.write(struct.pack('<i', len(S)))
            for m, (P, N, U, I) in sorted(S.items()):
                f.write(struct.pack('<2i', m, len(P)) + P.astype('<f4').tobytes() + N.astype('<f4').tobytes() + U.astype('<f4').tobytes())
                f.write(struct.pack('<i', I.size) + I.astype('<i4').tobytes())
        f.write(struct.pack('<5f', *[float(x) for x in k]))

if __name__ == '__main__':
    W = []
    for p in sorted(glob.glob(D + 'r_*.bytes')):
        k = os.path.basename(p)[:-6]
        agac = k.startswith(('r_tree', 'r_bush')); bina = k.startswith(('r_bs_', 'r_bh_', 'r_bi_', 'r_bt_', 'r_watertower'))
        if not (agac or bina): continue
        M, S = oku(p); S = {m: kaynak(*v) for m, v in S.items()}; t0 = sum(len(v[3]) for v in S.values())
        rng = np.random.default_rng(7); L = [{}, {}, {}]
        top = sum(alan(v[0], v[3]).sum() for v in S.values())
        for m, v in S.items():
            P, N, U, I = v; yap = agac and M[m][2] != 0
            if yap:
                L[0][m] = [v]; L[1][m] = [yaprak(*v, 0.5, rng)]; L[2][m] = [yaprak(*v, 0.22, rng)]; continue
            tl, mn, mx = bilesen(P, I); srt = np.sort(mx - mn, 1); boy = srt[:, 2][tl]; ince = srt[:, 1][tl]; A = alan(P, I)
            for i, (kucuk, inc, hata) in enumerate(((0.05, 0, 0.006), (0.2, 0.06, 0.06), (0.7, 0.2, 0.25))):
                sec = (boy >= kucuk) & (ince >= inc)
                if A[~sec].sum() > top * 0.05: sec[:] = (boy >= kucuk * 0.4) & (ince >= inc * 0.4)
                if i == 2 and A[sec].sum() < top * 0.004: sec[:] = False    # goz secmeyecek kadar az yer kaplayan malzeme: cizim cagrisi da gider
                J = I[sec]
                if len(J) == 0: continue
                L[i][m] = sade(*topla(P, N, U, J), hata, i)
        W.append((k, t0, L, kutu(S) if bina else (0,) * 5, len(S)))
    calistir()
    for k, t0, L, kt, nm in W:
        L = [{m: r[0] for m, r in x.items()} for x in L]
        yaz(D + k + '.lod', L, kt)
        print('%-14s %6d ->' % (k, t0), ' '.join('%6d(%2d)' % (sum(len(v[3]) for v in x.values()), sum(1 for v in x.values() if len(v[3]))) for x in L), ' kutu %.1fx%.1f h=%.1f' % (kt[2] * 2, kt[3] * 2, kt[4]))
