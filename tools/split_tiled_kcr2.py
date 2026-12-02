"""KCR2: govde parcasi, malzeme M'de UV'si 0..1 disina tasan (kaplama dokulu izgara) ucgenleri baska malzemeye (T) tasir.
Kullanim: python3 split_tiled_kcr2.py dosya.bytes M T"""
import struct, sys, numpy as np

def rstr(b, o):
    n = struct.unpack_from('<i', b, o)[0]
    return b[o:o + 4 + n], o + 4 + n

def run(path, M, T):
    b = open(path, 'rb').read()
    out = bytearray(b[:4]); o = 4
    nm = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
    for i in range(nm):
        s, o = rstr(b, o); out += s; out += b[o:o + 40]; o += 40
        s, o = rstr(b, o); out += s
    npart = struct.unpack_from('<i', b, o)[0]; out += b[o:o + 4]; o += 4
    for p in range(npart):
        s, o = rstr(b, o); out += s; out += b[o:o + 12]; o += 12
        ns = struct.unpack_from('<i', b, o)[0]; o += 4
        subs = []
        for _ in range(ns):
            mi, nv = struct.unpack_from('<2i', b, o); o += 8
            P = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12
            N = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12
            U = np.frombuffer(b, '<f4', nv * 2, o).reshape(-1, 2); o += nv * 8
            ni = struct.unpack_from('<i', b, o)[0]; o += 4
            I = np.frombuffer(b, '<i4', ni, o).reshape(-1, 3); o += ni * 4
            if p == 0 and mi == M:
                u = U[I]
                tiled = (np.abs(u).max((1, 2)) > 1.05) | (u.min((1, 2)) < -0.05)
                print('tiled', tiled.sum(), 'of', len(I))
                subs.append((mi, P, N, U, I[~tiled]))
                if tiled.any(): subs.append((T, P, N, U, I[tiled]))
            else:
                subs.append((mi, P, N, U, I))
        out += struct.pack('<i', len(subs))
        for mi, P, N, U, I in subs:
            out += struct.pack('<2i', mi, len(P)) + np.asarray(P, '<f4').tobytes() + np.asarray(N, '<f4').tobytes() + np.asarray(U, '<f4').tobytes()
            out += struct.pack('<i', I.size) + np.asarray(I, '<i4').tobytes()
    open(path, 'wb').write(bytes(out))

if __name__ == '__main__':
    run(sys.argv[1], int(sys.argv[2]), int(sys.argv[3]))
