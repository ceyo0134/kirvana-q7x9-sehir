import io, sys, random, numpy as np
sys.path.insert(0, '/home/claude/tools')
from PIL import Image, ImageDraw, ImageFilter
import carconv as cc
OUT = '/home/claude/out_tex'
rng = np.random.default_rng(7); random.seed(7)
def noise(w, h, scale, amp):
    n = rng.normal(0, 1, (h // scale + 2, w // scale + 2))
    im = Image.fromarray(((n - n.min()) / (n.max() - n.min()) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return (np.array(im).astype(np.float32) / 255 - 0.5) * amp
# yol (VX-Designs Road [Free], CC-BY 4.0)
g = cc.GLB('/home/claude/uploads_glb/aadf34ae-road_free.glb')
road = Image.open(io.BytesIO(g.image_bytes(0))).convert('RGB').resize((1024, 1024), Image.LANCZOS)
road.save(f'{OUT}/road.jpg', quality=88)
a = np.array(road)[300:724, :, :]
asp = Image.fromarray(a).resize((512, 512), Image.LANCZOS)
asp.save(f'{OUT}/asphalt.jpg', quality=88)
# kaldirim
w = 512; im = np.zeros((w, w, 3), np.float32) + np.array([168, 166, 160])
im += noise(w, w, 8, 18)[..., None] + rng.normal(0, 5, (w, w, 1))
img = Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
for k in range(0, w + 1, 128):
    d.line([(k, 0), (k, w)], fill=(118, 116, 112), width=3); d.line([(0, k), (w, k)], fill=(118, 116, 112), width=3)
img.filter(ImageFilter.GaussianBlur(0.6)).save(f'{OUT}/sidewalk.jpg', quality=88)
# cim
im = np.zeros((w, w, 3), np.float32) + np.array([72, 112, 48])
im += noise(w, w, 16, 40)[..., None] * np.array([0.6, 1.0, 0.5]) + noise(w, w, 2, 30)[..., None] * np.array([0.5, 1, 0.4])
Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)).save(f'{OUT}/grass.jpg', quality=88)
# cati
im = np.zeros((w, w, 3), np.float32) + np.array([92, 92, 96]); im += noise(w, w, 4, 26)[..., None] + rng.normal(0, 7, (w, w, 1))
img = Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
for _ in range(5):
    x, y = rng.integers(20, 400, 2); d.rectangle([x, y, x + 70, y + 50], fill=(150, 150, 155), outline=(80, 80, 85), width=3)
img.save(f'{OUT}/roof.jpg', quality=88)
# cepheler: doku = 2 kat x 2 pencere (UV: u=genislik/6m, v=yukseklik/6.4m)
def facade(name, wall, win, frame, style):
    W = 512; img = Image.new('RGB', (W, W), wall); d = ImageDraw.Draw(img)
    arr = np.array(img).astype(np.float32) + noise(W, W, 8, 14)[..., None]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
    for fy in range(2):
        y0 = fy * 256
        if style == 'band':
            d.rectangle([0, y0 + 40, W, y0 + 200], fill=win); d.line([(0, y0 + 40), (W, y0 + 40)], fill=frame, width=6)
            for k in range(0, W, 128): d.line([(k, y0 + 40), (k, y0 + 200)], fill=frame, width=5)
            continue
        if style == 'glass':
            d.rectangle([0, y0 + 6, W, y0 + 250], fill=win)
            for k in range(0, W, 64): d.line([(k, y0), (k, y0 + 256)], fill=frame, width=4)
            d.line([(0, y0 + 3), (W, y0 + 3)], fill=frame, width=8); continue
        for fx in range(2):
            x0 = fx * 256
            if style == 'brick':
                d.rectangle([x0 + 70, y0 + 60, x0 + 186, y0 + 210], fill=frame); d.rectangle([x0 + 78, y0 + 68, x0 + 178, y0 + 202], fill=win)
                d.line([(x0 + 128, y0 + 68), (x0 + 128, y0 + 202)], fill=frame, width=6); d.rectangle([x0 + 62, y0 + 210, x0 + 194, y0 + 222], fill=(200, 196, 186))
            else:
                d.rectangle([x0 + 40, y0 + 50, x0 + 216, y0 + 196], fill=frame); d.rectangle([x0 + 48, y0 + 58, x0 + 208, y0 + 188], fill=win)
                d.line([(x0 + 128, y0 + 58), (x0 + 128, y0 + 188)], fill=frame, width=6)
                if style == 'balcony': d.rectangle([x0 + 30, y0 + 186, x0 + 226, y0 + 236], outline=(70, 70, 74), width=5)
    if style == 'brick':
        a = np.array(img).astype(np.int32)
        for yy in range(0, W, 16):
            a[yy:yy + 2] = (a[yy:yy + 2] * 0.75).astype(np.int32)
            off = 0 if (yy // 16) % 2 == 0 else 16
            for xx in range(off, W, 32): a[yy:yy + 16, xx:xx + 2] = (a[yy:yy + 16, xx:xx + 2] * 0.8).astype(np.int32)
        img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    # cama hafif gradyan/yansima
    a = np.array(img).astype(np.float32); win_mask = np.all(np.abs(a - np.array(win)) < 30, axis=2)
    grad = np.linspace(1.15, 0.85, W)[:, None]
    a[win_mask] *= np.repeat(grad, W, 1)[win_mask][:, None]
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(f'{OUT}/{name}.jpg', quality=88)
facade('facade_ofis', (70, 90, 110), (60, 110, 150), (40, 48, 58), 'glass')
facade('facade_tugla', (150, 72, 52), (52, 66, 80), (232, 228, 218), 'brick')
facade('facade_apart', (214, 200, 170), (64, 84, 100), (240, 236, 226), 'balcony')
facade('facade_modern', (88, 90, 96), (40, 58, 74), (30, 32, 36), 'band')
facade('facade_beyaz', (226, 226, 220), (70, 96, 120), (190, 190, 186), 'window')
facade('facade_yesil', (60, 90, 80), (70, 140, 130), (36, 52, 48), 'glass')
# uygulama ikonu
I = Image.new('RGB', (512, 512), (18, 20, 28)); d = ImageDraw.Draw(I)
for k in range(512):
    c = int(30 + 90 * k / 512); d.line([(0, k), (512, k)], fill=(c, int(c * 0.55), int(c * 1.4)))
for (x, h, col) in [(30, 260, (40, 44, 60)), (110, 330, (30, 34, 48)), (200, 220, (50, 54, 70)), (290, 380, (34, 38, 52)), (380, 280, (44, 48, 64))]:
    d.rectangle([x, 512 - h, x + 95, 512], fill=col)
    for yy in range(512 - h + 15, 500, 28):
        for xx in range(x + 10, x + 85, 22): d.rectangle([xx, yy, xx + 10, yy + 14], fill=(250, 210, 90) if (xx + yy) % 3 else (90, 100, 120))
d.polygon([(256, 40), (282, 120), (366, 120), (298, 170), (324, 252), (256, 202), (188, 252), (214, 170), (146, 120), (230, 120)], fill=(255, 196, 30), outline=(40, 20, 0))
d.rectangle([0, 420, 512, 512], fill=(20, 20, 24)); d.rectangle([0, 462, 512, 470], fill=(240, 200, 40))
I.save(f'{OUT}/icon.png')
print('ok')
