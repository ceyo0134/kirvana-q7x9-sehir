"""Arabalarin uzak (~45 m sonrasi) modeli: <ad>.lod.bytes (KLD2) -> <ad>.lod2, govde + 4 teker tek parca, ~2 bin ucgen."""
import struct, glob, os, json, subprocess, tempfile, sys
import numpy as np
sys.path.insert(0, 'tools')
from make_lods import split_normals
D = 'Assets/CarData/'
def oku(p):
    b = open(p, 'rb').read(); o = 4; R = []
    if b[:4] != b'KLD2': return R
    n = struct.unpack_from('<i', b, o)[0]; o += 4
    for _ in range(n):
        l = struct.unpack_from('<i', b, o)[0]; o += 4; ad = b[o:o + l].decode(); o += l
        piv = np.array(struct.unpack_from('<3f', b, o), 'f'); o += 12
        nv = struct.unpack_from('<i', b, o)[0]; o += 4
        P = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12
        N = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12
        M = np.frombuffer(b, '<i4', nv, o); o += nv * 4
        ni = struct.unpack_from('<i', b, o)[0]; o += 4
        I = np.frombuffer(b, '<i4', ni, o).reshape(-1, 3); o += ni * 4
        R.append((ad, P if ad == 'body' else P + piv, N, M, I))
    return R
def hazir(l):
    base = np.cumsum([0] + [len(x[1]) for x in l]); P = np.vstack([x[1] for x in l]); N = np.vstack([x[2] for x in l]); M = np.concatenate([x[3] for x in l]); I = np.vstack([x[4] + base[i] for i, x in enumerate(l)])
    k = np.hstack([np.round(P * 500).astype(np.int64), M[:, None]]); _, ix, inv = np.unique(k, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); I = inv[I]
    I = I[(I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2])]
    n = np.zeros((len(ix), 3)); np.add.at(n, inv, N); ln = np.linalg.norm(n, axis=1, keepdims=True); n = np.where(ln > 1e-3, n / np.maximum(ln, 1e-3), N[ix])
    return P[ix], n.astype('f4'), M[ix], I.astype('u4')
t = tempfile.mkdtemp(); L = []; W = []
for p in sorted(glob.glob(D + '*.lod.bytes')):
    R = oku(p)
    if not R: continue
    k = os.path.basename(p)[:-10]; parca = [[r for r in R if r[0] == 'body']] + [[r] for r in R if r[0] != 'body']; ids = []
    for l in parca:
        if not l or not len(l[0][4]): continue
        P, N, M, I = hazir(l); i = len(L); hedef = 1900 if l[0][0] == 'body' else 90
        with open(f'{t}/{i}.a', 'wb') as f:
            f.write(struct.pack('<iif', len(P), I.size, 0.12) + P.astype('<f4').tobytes() + np.hstack([N, np.zeros((len(P), 2))]).astype('<f4').tobytes() + I.astype('<u4').tobytes())
        L.append(json.dumps({'dosya': f'{t}/{i}.a', 'cikti': f'{t}/{i}.b', 'kademe': 2, 'hedef': hedef})); ids.append((i, P, N, M))
    W.append((k, sum(len(r[4]) for r in R), ids))
subprocess.run(['node', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sade.mjs')], input='\n'.join(L).encode(), check=True)
for k, t0, ids in W:
    b = 0; VP = []; VN = []; VM = []; VI = []
    for i, P, N, M in ids:
        I = np.fromfile(f'{t}/{i}.b', '<u4').reshape(-1, 3); u, inv = np.unique(I, return_inverse=True); I = inv.reshape(-1, 3)
        VP.append(P[u]); VN.append(N[u]); VM.append(M[u]); VI.append(I + b); b += len(u)
    P, N, M, I = np.vstack(VP), np.vstack(VN), np.concatenate(VM), np.vstack(VI)
    P, N, M, I = split_normals(P, M, I.reshape(-1), 50.0); I = I.reshape(-1, 3)
    open(D + k + '.lod2', 'wb').write(struct.pack('<i', len(P)) + P.astype('<f4').tobytes() + N.astype('<f4').tobytes() + M.astype('<i4').tobytes() + struct.pack('<i', I.size) + I.astype('<i4').tobytes())
    print(k, t0, '->', len(I), end=' | ')
