"""KCR2 yazilim render'i (dokulu): kullanim rast.py cikti.png klasor anahtar1 [anahtar2 ...]
Her model icin: on-capraz (oyunda sokaktan bakis, +Z on) ve ust gorunum."""
import sys, os, struct, numpy as np
from PIL import Image, ImageDraw
import types
src = open('/home/claude/kirvana-q7x9-sehir/tools/fix_wheels_kcr2.py').read().split('def main():')[0]
fw = types.ModuleType('fw'); exec(src, fw.__dict__)

def mats_of(path):
    b = open(path, 'rb').read(); o = 4
    nm = struct.unpack_from('<i', b, o)[0]; o += 4; out = []
    for i in range(nm):
        n = struct.unpack_from('<i', b, o)[0]; name = b[o+4:o+4+n].decode('utf8','replace'); o += 4 + n
        col = struct.unpack_from('<4f', b, o); o += 16 + 8 + 12
        a = struct.unpack_from('<i', b, o)[0]; o += 4
        n = struct.unpack_from('<i', b, o)[0]; tex = b[o+4:o+4+n].decode(); o += 4 + n
        out.append((name, col, a, tex))
    return out

def render(folder, key, W=420, H=320, view='front'):
    path = os.path.join(folder, key + '.bytes')
    head, parts = fw.load(path); mats = mats_of(path)
    texc = {}
    def tex(mi):
        if mi in texc: return texc[mi]
        t = None
        nm = mats[mi][3] if mi < len(mats) else ''
        for ext in ('.png', '.jpg'):
            f = os.path.join(folder, nm + ext)
            if nm and os.path.exists(f):
                im = Image.open(f).convert('RGBA'); im.thumbnail((512, 512)); t = np.asarray(im).astype(np.float32) / 255.; break
        texc[mi] = t; return t
    tris = []
    for name, piv, subs in parts:
        for mi, P, N, U, I in subs:
            tris.append((mi, P[I] + piv, U[I]))
    allP = np.vstack([t[1].reshape(-1, 3) for t in tris])
    lo, hi = allP.min(0), allP.max(0); c = (lo + hi) / 2; ext = np.linalg.norm(hi - lo)
    views = {'front': [-0.45, -0.32, -1.0], 'pz': [0, -0.25, -1.0], 'nz': [0, -0.25, 1.0], 'px': [-1.0, -0.25, 0], 'nx': [1.0, -0.25, 0], 'top': [0.0, -1.0, -0.001]}
    d = np.array(views[view], float)
    d /= np.linalg.norm(d)
    up = np.array([0, 0, -1]) if view == 'top' else np.array([0, 1, 0])
    rgt = np.cross(d, up); rgt /= np.linalg.norm(rgt); upv = np.cross(rgt, d)
    sc = min(W, H) * 0.9 / ext
    img = np.zeros((H, W, 3), np.float32); img[:] = (0.62, 0.7, 0.8)
    zb = np.full((H, W), 1e9, np.float32)
    L = np.array([0.4, 0.8, 0.5]); L /= np.linalg.norm(L)
    for mi, Wt, Ut in tris:
        col = np.array(mats[mi][1][:3]) if mi < len(mats) else np.array([0.8, 0.8, 0.8])
        alpha = mats[mi][2] if mi < len(mats) else 0
        tx = tex(mi)
        Q = Wt - c
        sx = Q @ rgt * sc + W / 2; sy = -(Q @ upv) * sc + H / 2; sz = Q @ d
        fn = np.cross(Wt[:, 1] - Wt[:, 0], Wt[:, 2] - Wt[:, 0]); fn /= np.maximum(np.linalg.norm(fn, axis=1, keepdims=True), 1e-9)
        shade = 0.45 + 0.55 * np.abs(fn @ L)
        for t in range(len(Wt)):
            x0, x1 = int(max(0, np.floor(sx[t].min()))), int(min(W - 1, np.ceil(sx[t].max())))
            y0, y1 = int(max(0, np.floor(sy[t].min()))), int(min(H - 1, np.ceil(sy[t].max())))
            if x1 < x0 or y1 < y0: continue
            xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            ax, ay, bx, by, cx, cy = sx[t][0], sy[t][0], sx[t][1], sy[t][1], sx[t][2], sy[t][2]
            den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
            if abs(den) < 1e-9: continue
            w0 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / den
            w1 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / den
            w2 = 1 - w0 - w1
            m = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
            if not m.any(): continue
            z = w0 * sz[t][0] + w1 * sz[t][1] + w2 * sz[t][2]
            zz = zb[y0:y1 + 1, x0:x1 + 1]
            m &= z < zz
            if not m.any(): continue
            if tx is not None:
                u = w0 * Ut[t][0, 0] + w1 * Ut[t][1, 0] + w2 * Ut[t][2, 0]
                v = w0 * Ut[t][0, 1] + w1 * Ut[t][1, 1] + w2 * Ut[t][2, 1]
                th, tw = tx.shape[:2]
                px = (np.mod(u, 1.0) * tw).astype(int).clip(0, tw - 1); py = (np.mod(v, 1.0) * th).astype(int).clip(0, th - 1)
                s = tx[py, px]
                if alpha: m &= s[..., 3] > 0.5
                rgb = s[..., :3] * col[None, None, :]
            else:
                rgb = np.broadcast_to(col, z.shape + (3,))
            if not m.any(): continue
            zz[m] = z[m]
            img[y0:y1 + 1, x0:x1 + 1][m] = rgb[m] * shade[t]
    out = Image.fromarray((np.clip(img, 0, 1) ** (1 / 1.0) * 255).astype(np.uint8))
    dr = ImageDraw.Draw(out); dr.text((4, 4), '%s %s  %.1fx%.1fx%.1f m' % (key, view, *(hi - lo)), fill=(0, 0, 0))
    return out

if __name__ == '__main__' and sys.argv[1] == '--4':
    outp, folder, keys = sys.argv[2], sys.argv[3], sys.argv[4:]
    sheet = Image.new('RGB', (4 * 300, 230 * len(keys)), 'white')
    for r, k in enumerate(keys):
        for c, v in enumerate(['pz', 'px', 'nz', 'nx']):
            sheet.paste(render(folder, k, W=300, H=230, view=v), (c * 300, r * 230))
    sheet.save(outp); sys.exit()
if __name__ == '__main__':
    outp, folder, keys = sys.argv[1], sys.argv[2], sys.argv[3:]
    ims = []
    for k in keys:
        ims.append(render(folder, k, view='front')); ims.append(render(folder, k, view='top', W=220))
    rows = len(keys)
    Wt = 420 + 220; sheet = Image.new('RGB', (Wt * 2, 320 * ((rows + 1) // 2)), 'white')
    for i, k in enumerate(keys):
        x = (i % 2) * Wt; y = (i // 2) * 320
        sheet.paste(ims[2 * i], (x, y)); sheet.paste(ims[2 * i + 1], (x + 420, y))
    sheet.save(outp)
