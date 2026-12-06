"""KCR2 teker duzeltici:
 - (istege bagli) govdedeki silindir icindeki ucgenleri teker parcasina tasir (on teker lastigi govdeye yapismis modeller)
 - teker parcasindaki tasan (yaricapin cok disindaki) ucgenleri atar
 - teker parcasini lastigin gercek merkezine (y,z sinir kutusu) yeniden ortalar -> donerken yalpalamaz
 - dort tekerin alt noktasini ortak zemine indirir -> araba duz durur
Kullanim: python3 fix_wheels_kcr2.py dosya.bytes [--front-from-body cz cy r xmin]"""
import struct, sys, numpy as np

def rstr(b, o):
    n = struct.unpack_from('<i', b, o)[0]
    return b[o:o + 4 + n], o + 4 + n

def load(path):
    b = open(path, 'rb').read()
    head = bytearray(b[:4]); o = 4
    nm = struct.unpack_from('<i', b, o)[0]; head += b[o:o + 4]; o += 4
    for i in range(nm):
        s, o = rstr(b, o); head += s; head += b[o:o + 40]; o += 40
        s, o = rstr(b, o); head += s
    npart = struct.unpack_from('<i', b, o)[0]; o += 4
    parts = []
    for p in range(npart):
        n = struct.unpack_from('<i', b, o)[0]; name = b[o + 4:o + 4 + n].decode(); o += 4 + n
        piv = np.array(struct.unpack_from('<3f', b, o), np.float64); o += 12
        ns = struct.unpack_from('<i', b, o)[0]; o += 4
        subs = []
        for _ in range(ns):
            mi, nv = struct.unpack_from('<2i', b, o); o += 8
            P = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3).astype(np.float64); o += nv * 12
            N = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3).copy(); o += nv * 12
            U = np.frombuffer(b, '<f4', nv * 2, o).reshape(-1, 2).copy(); o += nv * 8
            ni = struct.unpack_from('<i', b, o)[0]; o += 4
            I = np.frombuffer(b, '<i4', ni, o).reshape(-1, 3).copy(); o += ni * 4
            subs.append([mi, P, N, U, I])
        parts.append([name, piv, subs])
    return head, parts

def save(path, head, parts):
    out = bytearray(head)
    out += struct.pack('<i', len(parts))
    for name, piv, subs in parts:
        nb = name.encode(); out += struct.pack('<i', len(nb)) + nb + struct.pack('<3f', *piv)
        subs = [s for s in subs if len(s[4]) > 0]
        out += struct.pack('<i', len(subs))
        for mi, P, N, U, I in subs:
            used = np.unique(I); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
            out += struct.pack('<2i', mi, len(used)) + P[used].astype('<f4').tobytes() + N[used].astype('<f4').tobytes() + U[used].astype('<f4').tobytes()
            I2 = remap[I]
            out += struct.pack('<i', I2.size) + I2.astype('<i4').tobytes()
    open(path, 'wb').write(bytes(out))

def main():
    path = sys.argv[1]
    head, parts = load(path)
    byname = {p[0]: p for p in parts}
    body = parts[0]
    if '--front-from-body' in sys.argv:
        k = sys.argv.index('--front-from-body')
        cz, cy, r, xmin = map(float, sys.argv[k + 1:k + 5])
        for wn, sx in (('wheel-front-left', -1), ('wheel-front-right', 1)):
            w = byname[wn]
            newsubs = []
            for s in body[2]:
                mi, P, N, U, I = s
                Pw = P + body[1]
                c = Pw[I].mean(1)
                m = (np.hypot(c[:, 1] - cy, c[:, 2] - cz) < r) & (c[:, 0] * sx > xmin)
                if m.any():
                    newsubs.append([mi, Pw - 0, N, U, I[m]])
                    s[4] = I[~m]
            cx = np.mean([ (s[1][s[4].ravel()][:, 0]).mean() for s in newsubs])
            newpiv = np.array([cx, cy, cz])
            for s in newsubs: s[1] = s[1] - newpiv
            print(wn, 'govdeden', sum(len(s[4]) for s in newsubs), 'ucgen alindi; eski icerik', sum(len(s[4]) for s in w[2]), 'atildi')
            w[1] = newpiv; w[2] = newsubs
    if '--mirror' in sys.argv:
        k = sys.argv.index('--mirror'); src, dst = sys.argv[k + 1], sys.argv[k + 2]
        S = byname[src]; D = byname[dst]
        subs = []
        for mi, P, N, U, I in S[2]:
            P2 = P.copy(); P2[:, 0] *= -1; N2 = N.copy(); N2[:, 0] *= -1
            subs.append([mi, P2, N2, U.copy(), I[:, ::-1].copy()])
        D[2] = subs
        D[1] = np.array([-S[1][0], S[1][1], S[1][2] * 0 + D[1][2]])
        print(dst, '<-', src, 'aynalandi')
    scale_ground = None
    if '--scale-to-ground' in sys.argv:
        scale_ground = float(sys.argv[sys.argv.index('--scale-to-ground') + 1])
    wheels = [p for p in parts if p[0].startswith('wheel')]
    for w in wheels:
        live = [s for s in w[2] if len(s[4])]
        def ext(s):
            Q = s[1][s[4].ravel()]; return Q.min(0), Q.max(0)
        hs = [ext(s)[1][1] - ext(s)[0][1] for s in live]
        big = [s for s, h in zip(live, hs) if h >= 0.8 * max(hs)]
        if '--allbbox' in sys.argv:
            Q = np.concatenate([s[1][s[4].ravel()] for s in live]); lo, hi = Q.min(0), Q.max(0)
        else:
            tire = max(big, key=lambda s: len(np.unique(s[4])))
            Q = tire[1][np.unique(tire[4])]
            lo, hi = np.percentile(Q, 0.05, axis=0), np.percentile(Q, 99.95, axis=0)
        off = np.array([0.0, (lo[1] + hi[1]) / 2, (lo[2] + hi[2]) / 2])
        for s in w[2]: s[1] = s[1] - off
        w[1] = w[1] + off
        rt = max(hi[1] - lo[1], hi[2] - lo[2]) / 2
        drop = 0
        for s in w[2]:
            if not len(s[4]): continue
            T = s[1][s[4]]
            tr = np.hypot(T[:, :, 1], T[:, :, 2]).max(1)
            m = tr > rt * 1.03
            drop += m.sum(); s[4] = s[4][~m]
        if scale_ground is not None:
            sc = (w[1][1] - scale_ground) / rt
            for s in w[2]: s[1] = s[1] * sc
            rt *= sc
        w.append(rt)
        print('%-18s tasan %4d  merkez kaydi y%+.3f z%+.3f  yaricap %.3f  alt %+.3f' % (w[0], drop, off[1], off[2], w[3], w[1][1] - w[3]))
    g = np.mean([w[1][1] - w[3] for w in wheels])
    for w in wheels: w[1][1] = g + w[3]
    print('ortak zemin %+.3f' % g)
    for w in wheels: del w[3:]
    save(path, head, parts)

main()
