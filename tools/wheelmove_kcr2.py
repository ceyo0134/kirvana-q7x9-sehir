# Govdede teker silindiri icinde kalan ucgenleri teker parcasina tasir (donmeyen jant/lastik parcalari)
# kullanim: wheelmove.py dosya.bytes [--xin 0.0] [--rk 0.98] [--only front|back] [--dry]
import sys, numpy as np, types
src = open('/home/claude/kirvana-q7x9-sehir/tools/fix_wheels_kcr2.py').read().split('def main():')[0]
fw = types.ModuleType('fw'); exec(src, fw.__dict__)
path = sys.argv[1]
def arg(k, d):
    return float(sys.argv[sys.argv.index(k) + 1]) if k in sys.argv else d
xin = arg('--xin', 0.0); rk = arg('--rk', 0.98)
only = sys.argv[sys.argv.index('--only') + 1] if '--only' in sys.argv else ''
dry = '--dry' in sys.argv
head, parts = fw.load(path)
body = parts[0]
moved_total = 0
for wp in parts:
    name, piv, subs = wp
    if not name.startswith('wheel'): continue
    if only and only not in name: continue
    WP = np.vstack([s[1][s[4]].reshape(-1, 3) for s in subs]) + piv
    r = np.percentile(np.hypot(WP[:, 1] - piv[1], WP[:, 2] - piv[2]), 99.5) * rk
    xl, xh = np.percentile(WP[:, 0], [0.5, 99.5])
    if piv[0] > 0: xl -= xin
    else: xh += xin
    xl -= 0.04; xh += 0.04
    moved = 0
    for bs in body[2]:
        mi, P, N, U, I = bs
        W = P[I] + body[1]                      # (t,3,3)
        rr = np.hypot(W[:, :, 1] - piv[1], W[:, :, 2] - piv[2])
        inside = ((W[:, :, 0] > xl) & (W[:, :, 0] < xh) & (rr < r)).all(1)
        if not inside.any(): continue
        sel = I[inside]
        moved += len(sel)
        if dry: continue
        # teker parcasina ekle (yerel koordinat)
        used = np.unique(sel); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
        subs.append([mi, (P[used] + body[1] - piv), N[used].copy(), U[used].copy(), remap[sel]])
        bs[4] = I[~inside]
    print(name, 'tasinan', moved, 'r=%.2f x=[%.2f,%.2f]' % (r, xl, xh))
    moved_total += moved
if not dry and moved_total: fw.save(path, head, parts)
