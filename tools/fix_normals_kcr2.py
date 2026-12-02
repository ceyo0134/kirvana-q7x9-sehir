"""KCR2 govde normallerini geometriden yeniden hesaplar ve kenarlardaki koseleri boler
(kaynak normaller dalgali/ters -> lekeli, ezik gibi gorunen boya).
Kullanim: python3 fix_normals_kcr2.py Assets/CarData/bavaro_m.bytes [crease_derece]"""
import struct, sys, numpy as np

def rstr(b, o):
    n = struct.unpack_from('<i', b, o)[0]
    return b[o:o + 4 + n], o + 4 + n

def angs(T):
    out = []
    for a, b_, c in ((0, 1, 2), (1, 2, 0), (2, 0, 1)):
        u = T[:, b_] - T[:, a]; v = T[:, c] - T[:, a]
        out.append(np.arccos(np.clip((u * v).sum(1) / np.maximum(np.linalg.norm(u, axis=1) * np.linalg.norm(v, axis=1), 1e-12), -1, 1)))
    return np.stack(out, 1)

def split_sub(P, U, I, ct):
    T = P[I]
    fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    ar = np.linalg.norm(fn, axis=1)
    fu = np.where(ar[:, None] > 1e-12, fn / np.maximum(ar[:, None], 1e-12), 0)
    w = angs(T).ravel()
    key = np.round(P * 1000).astype(np.int64)
    _, wid = np.unique(key, axis=0, return_inverse=True)
    wid = wid.ravel()
    corners = I.ravel()
    cw = wid[corners]
    order = np.argsort(cw, kind='stable')
    bnd = np.searchsorted(cw[order], np.arange(cw.max() + 2))
    cf = np.repeat(np.arange(len(I)), 3)
    cn = np.zeros((len(corners), 3))
    for g in range(len(bnd) - 1):
        cs = order[bnd[g]:bnd[g + 1]]
        if len(cs) == 0: continue
        fv = fu[cf[cs]]
        acc = ((fv @ fv.T > ct) * w[cs][None, :]) @ fv
        l = np.linalg.norm(acc, axis=1, keepdims=True)
        cn[cs] = np.where(l > 1e-9, acc / np.maximum(l, 1e-12), fv)
    qn = np.round(cn * 50).astype(np.int64)
    k2 = np.concatenate([corners[:, None], qn], 1)
    uk, first, inv = np.unique(k2, axis=0, return_index=True, return_inverse=True)
    inv = inv.ravel()
    src = corners[first]
    return P[src], cn[first] / np.maximum(np.linalg.norm(cn[first], axis=1, keepdims=True), 1e-12), U[src], inv.reshape(-1, 3)

def fix(path, crease=50.0):
    b = open(path, 'rb').read()
    ct = np.cos(np.radians(crease))
    out = bytearray(b[:4])
    o = 4
    nm = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
    for i in range(nm):
        s, o = rstr(b, o); out += s
        out += b[o:o + 40]; o += 40
        s, o = rstr(b, o); out += s
    npart = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
    for p in range(npart):
        s, o = rstr(b, o); out += s
        out += b[o:o + 12]; o += 12
        ns = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
        for s_ in range(ns):
            mi, nv = struct.unpack_from('<2i', b, o); o += 8
            P = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3).astype(np.float64); o += nv * 12
            o += nv * 12
            U = np.frombuffer(b, '<f4', nv * 2, o).reshape(-1, 2); o += nv * 8
            ni = struct.unpack_from('<i', b, o)[0]; o += 4
            I = np.frombuffer(b, '<i4', ni, o).reshape(-1, 3).astype(np.int64); o += ni * 4
            if p == 0 and len(I) >= 20:
                P, N, U, I = split_sub(P, U, I, ct)
            else:
                N = np.frombuffer(b, '<f4', nv * 3, o - ni * 4 - 4 - nv * 8 - nv * 12).reshape(-1, 3)
            out += struct.pack('<2i', mi, len(P))
            out += np.asarray(P, '<f4').tobytes() + np.asarray(N, '<f4').tobytes() + np.asarray(U, '<f4').tobytes()
            out += struct.pack('<i', I.size) + np.asarray(I, '<i4').tobytes()
    open(path, 'wb').write(bytes(out))

if __name__ == '__main__':
    fix(sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 50.0)
