"""Yol, asfalt, cim, kaldirim ve gurultu dokularini uretir (kendi yapimimiz, 1024 piksel, kenarsiz tekrar eder).
Kullanim: python3 tools/doku_uret.py Assets/Resources/Tex"""
import sys
import numpy as np
from PIL import Image
D = sys.argv[1].rstrip('/') + '/'
N = 1024

def per(n, f, seed=0):
    r = np.random.default_rng(seed).random((f, f)); t = np.arange(n) * f / n; i = t.astype(int); u = t - i
    u = u * u * u * (u * (u * 6 - 15) + 10); j = (i + 1) % f
    a = r[np.ix_(i, i)] * (1 - u)[None] + r[np.ix_(i, j)] * u[None]
    b = r[np.ix_(j, i)] * (1 - u)[None] + r[np.ix_(j, j)] * u[None]
    return a * (1 - u)[:, None] + b * u[:, None]

def fb(n, f, o, s, g=.5):
    v = 0; a = 1
    for k in range(o): v = v + a * per(n, min(n, f * 2 ** k), s + k); a *= g
    return (v - v.min()) / (v.max() - v.min())

def esit(v): return np.argsort(np.argsort(v.ravel())).reshape(v.shape) / v.size
def kaydet(c, ad): Image.fromarray((np.clip(c, 0, 1) * 255).astype('uint8')).save(D + ad, **({} if ad.endswith('png') else {'quality': 93}))

kaydet(np.stack([esit(fb(512, 4, 7, 11, .55)), esit(fb(512, 8, 6, 40)), esit(fb(512, 24, 4, 80))], -1), 'gurultu.png')

def asfalt(seed, serit):
    r = np.random.default_rng(seed)
    b = .262 + .02 * (fb(N, 6, 3, seed) - .5) + .035 * (fb(N, 24, 3, seed + 9) - .5)
    tas = r.normal(0, 1, (N, N)); tas = (tas + np.roll(tas, 1, 0) + np.roll(tas, 1, 1)) / 1.73
    b = b + .034 * tas
    b[r.random((N, N)) > .986] += .15; b[r.random((N, N)) > .985] -= .09
    if serit:   # enine: 14 m yol, dort seridin teker izleri
        v = (np.arange(N) + .5) / N * 14 - 7; z = np.zeros(N)
        for l in (-5.25, -1.75, 1.75, 5.25):
            for t in (-.82, .82): z += np.exp(-((v - l - t) / .36) ** 2) * .034
            z -= np.exp(-((v - l) / .4) ** 2) * .010
        b = b - z[:, None] * (.75 + .5 * fb(N, 5, 3, seed + 50))
        for e in (-6.7, 6.7): b = b - (np.exp(-((v - e) / .3) ** 2) * .04)[:, None]
    for _ in range(6):
        x, y = r.random(2) * N; a = r.random() * 6.28
        for k in range(130):
            a += r.normal(0, .28); x = (x + np.cos(a) * 1.5) % N; y = (y + np.sin(a) * 1.5) % N
            b[int(y), int(x)] *= .62; b[int(y), (int(x) + 1) % N] *= .82
    return np.stack([b, b * 1.003, b * 1.02], -1)
kaydet(asfalt(3, 1), 'road.jpg'); kaydet(asfalt(21, 0), 'asphalt.jpg')

def gec(v, A):
    A = np.array(A) / 255.; k = np.clip(v, 0, .9999) * (len(A) - 1); i = k.astype(int); f = (k - i)[..., None]
    return A[i] * (1 - f) + A[i + 1] * f
r = np.random.default_rng(5)
v = .20 * fb(N, 16, 3, 60) + .38 * fb(N, 72, 3, 70) + .42 * r.random((N, N)); bl = v
for s in (1, 2, 3): bl = np.maximum(bl * .93, np.roll(v, s, 0) * (.98 - .05 * s))
bl = (bl - bl.min()) / (bl.max() - bl.min())
kaydet(gec(bl * 1.7 - .55, [[48, 66, 26], [70, 95, 38], [95, 122, 50], [128, 144, 72]]), 'grass.jpg')

n = 8; q = N // n; im = np.zeros((N, N)); r = np.random.default_rng(8)
for y in range(n):
    for x in range(n): im[y * q:(y + 1) * q, x * q:(x + 1) * q] = .60 + r.normal(0, .026)
im += .05 * (fb(N, 6, 4, 90) - .5) + r.normal(0, .022, (N, N))
yy, xx = np.mgrid[0:N, 0:N]; e = np.minimum(np.minimum(xx % q, q - 1 - xx % q), np.minimum(yy % q, q - 1 - yy % q))
im *= np.where(e < 2, .62, np.where(e < 4, .88, 1)); im += np.where((e >= 4) & (e < 6), .03, 0)
kaydet(np.stack([im, im * .99, im * .965], -1), 'sidewalk.jpg')

# kaya: katmanli, catlakli dag tasi
w = fb(N, 5, 5, 120); k = np.arange(N)[:, None] / N
kat = .5 + .5 * np.sin((k * 9 + w * 1.6) * 2 * np.pi)
cat = np.abs(fb(N, 7, 5, 140) - .5) * 2; cat2 = np.abs(fb(N, 18, 4, 150) - .5) * 2
v = .34 * fb(N, 10, 6, 130, .62) + .16 * kat + .30 * np.clip(cat * 2.2, 0, 1) + .20 * np.clip(cat2 * 2, 0, 1)
v += np.random.default_rng(4).normal(0, .03, (N, N)); v = (v - v.min()) / (v.max() - v.min())
kaydet(gec(v * 1.15 - .05, [[58, 52, 46], [96, 88, 78], [134, 125, 112], [168, 160, 147]]), 'kaya.jpg')
