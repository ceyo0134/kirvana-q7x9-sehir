# Gercek Windows makinesinde: yayindaki launcher'i fareyle kullanir, sonra oyunu gercek klavye/fare girisiyle oynatir ve videoya ceker.
import ctypes as C, os, subprocess as sp, time, json, winreg, glob, math
from ctypes import wintypes as WT
u = C.windll.user32; u.SetProcessDPIAware()
V = os.path.abspath('v'); os.makedirs(V, exist_ok=True); isaret = {}

class KI(C.Structure): _fields_ = [('vk', WT.WORD), ('sc', WT.WORD), ('fl', WT.DWORD), ('t', WT.DWORD), ('x', C.c_void_p)]
class MI(C.Structure): _fields_ = [('dx', WT.LONG), ('dy', WT.LONG), ('d', WT.DWORD), ('fl', WT.DWORD), ('t', WT.DWORD), ('x', C.c_void_p)]
class UU(C.Union): _fields_ = [('k', KI), ('m', MI)]
class IN(C.Structure): _fields_ = [('type', WT.DWORD), ('u', UU)]
def yolla(i): u.SendInput(1, C.byref(i), C.sizeof(IN))
SC = dict(w=0x11, a=0x1E, s=0x1F, d=0x20, f=0x21, c=0x2E, h=0x23, m=0x32, t=0x14, esc=0x01, shift=0x2A, bosluk=0x39, f1=0x3B, alt=0x38)
def tus(k, bas):
    i = IN(type=1); i.u.k = KI(0, SC[k], 0x8 | (0 if bas else 0x2), 0, None); yolla(i)
def fare(dx, dy):
    i = IN(type=0); i.u.m = MI(int(dx), int(dy), 0, 0x1, 0, None); yolla(i)
def tik():
    for f in (0x2, 0x4):
        i = IN(type=0); i.u.m = MI(0, 0, 0, f, 0, None); yolla(i); time.sleep(0.12)
def git(x, y, sn=0.8):
    p = WT.POINT(); u.GetCursorPos(C.byref(p)); n = max(2, int(sn * 60))
    for k in range(1, n + 1):
        e = k / n; e = e * e * (3 - 2 * e); u.SetCursorPos(int(p.x + (x - p.x) * e), int(p.y + (y - p.y) * e)); time.sleep(1 / 60)
def pencere(ad, sn=60):
    s = time.time()
    while time.time() - s < sn:
        h = u.FindWindowW(None, ad)
        if h and u.IsWindowVisible(h): return h
        time.sleep(0.3)
    print('pencere yok:', ad); return 0

# ---------------------------------------------------------------- 1) launcher
def hsh(k):
    h = 5381
    for c in k: h = ((h * 33) & 0xffffffff) ^ ord(c)
    return f'{k}_h{h}'
with winreg.CreateKey(winreg.HKEY_CURRENT_USER, r'Software\ceyo0134\Ceyo City') as k: winreg.SetValueEx(k, hsh('a_dil'), 0, winreg.REG_DWORD, 0)
sp.run(['powershell', '-c', '(New-Object -ComObject Shell.Application).MinimizeAll()']); time.sleep(2); u.SetCursorPos(1500, 850)
ff = sp.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'gdigrab', '-framerate', '30', '-i', 'desktop', '-vf', 'scale=1280:720:flags=lanczos', '-c:v', 'libx264', '-preset', 'ultrafast', '-crf', '18', '-pix_fmt', 'yuv420p', V + r'\launcher.mkv'], stdin=sp.PIPE)
time.sleep(2.5); t0 = time.time(); yaz = lambda n: (isaret.__setitem__(n, round(time.time() - t0, 2)), print(n, isaret[n]))
yaz('acilis')
sp.Popen([os.path.expandvars(r'%USERPROFILE%\Desktop\Ceyo Launcher\CeyoLauncher.exe')])
h = pencere('Ceyo Launcher'); time.sleep(1.5); yaz('launcher')
r = WT.RECT(); u.GetWindowRect(h, C.byref(r)); w0, h0 = r.right - r.left, r.bottom - r.top
u.SetWindowPos(h, 0, (1920 - w0) // 2, (1040 - h0) // 2, 0, 0, 0x1 | 0x4); u.SetForegroundWindow(h); time.sleep(3)
o = WT.POINT(0, 0); u.ClientToScreen(h, C.byref(o)); L = lambda x, y: (o.x + x, o.y + y); print('istemci', o.x, o.y, w0, h0)
git(*L(1036, 619)); time.sleep(0.6); tik(); yaz('indir')
b = os.path.expandvars(r'%LOCALAPPDATA%\Ceyo City\surumler')
s = time.time()
while time.time() - s < 420 and not glob.glob(b + r'\*\bilgi.json'): time.sleep(0.5)
time.sleep(1.5); yaz('kuruldu'); time.sleep(1.5)
while [d for d in glob.glob(b + r'\*.tmp')]: time.sleep(0.5)
git(*L(175, 619)); time.sleep(0.4); tik(); yaz('liste'); time.sleep(2.5)
git(*L(800, 300), 0.6); tik(); time.sleep(0.6)
git(*L(1036, 619)); time.sleep(0.5); tik(); yaz('oyna')
g = pencere('Ceyo City', 60); yaz('oyun')
time.sleep(40); yaz('uyari')
git(1920 * .5 + 330, 1080 * .18 + 540, 1.0); time.sleep(0.8); tik(); yaz('giris'); time.sleep(9); yaz('son')
ff.communicate(b'q', timeout=60)
sp.run('taskkill /f /im CeyoCity.exe & taskkill /f /im CeyoLauncher.exe', shell=True)
json.dump(isaret, open(V + r'\isaret.json', 'w')); time.sleep(4)

# ---------------------------------------------------------------- 2) oynanis
p = sp.Popen([r'oyun\CeyoCity.exe', '-tour', '-pcoyna', '-shotdir', V, '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0', '-logFile', V + r'\oyun.log'])
s = time.time()
while not os.path.exists(V + r'\hazir.txt') and time.time() - s < 240 and p.poll() is None: time.sleep(0.5)
g = pencere('Ceyo City'); u.ShowWindow(g, 9); u.SetForegroundWindow(g)
r = WT.RECT(); u.GetWindowRect(g, C.byref(r)); u.SetCursorPos((r.left + r.right) // 2, r.top + 12); time.sleep(0.3); tik(); time.sleep(1.5)
print('one gelen pencere oyun mu:', u.GetForegroundWindow() == g)
open(V + r'\basla.txt', 'w').write('1')
kare = lambda: len(os.listdir(V + r'\kare'))
bas0 = time.time()
def bekle(sn):          # oyun saatine gore bekle (kareler sabit 30 fps, makine yavas olsa da)
    h = kare() + int(sn * 30); s = time.time()
    while kare() < h and p.poll() is None and time.time() - s < 200: time.sleep(0.01)
def tut(sn, *k):
    for x in k: tus(x, True)
    bekle(sn)
    for x in reversed(k): tus(x, False)
def vur(k): tut(0.12, k)
def bak(dx, dy, sn):
    n = max(1, int(sn * 30))
    for i in range(n): fare(round(dx * (i + 1) / n) - round(dx * i / n), round(dy * (i + 1) / n) - round(dy * i / n)); bekle(1 / 30)
adim = lambda ad: print(f'{kare() / 30:6.1f} sn  {ad}')
adim('basla'); bekle(1.2); bak(260, 20, 1.6); bak(-420, -20, 2.0); bak(160, 0, 1.0)
adim('yuru'); tut(1.6, 'w'); tut(1.2, 'w', 'shift'); bekle(0.8)
adim('bin'); vur('f'); bekle(3.2)
adim('sur'); tut(4.0, 'w'); tut(3.0, 'w', 'shift')
adim('kivril'); tus('w', True); tut(0.35, 'd'); bekle(0.5); tut(0.35, 'a'); bekle(1.6); adim('ic kamera'); vur('c'); bekle(3.5); vur('c'); bekle(0.6); tus('w', False)
adim('el freni'); tut(1.4, 'bosluk', 'a'); bekle(1.2); vur('h'); bekle(0.8)
adim('etrafa bak'); bak(700, 0, 2.2); bak(-700, 0, 1.6)
adim('harita'); vur('m'); bekle(2.8); vur('esc'); bekle(0.7)
adim('telefon'); vur('t'); bekle(2.8); vur('esc'); bekle(0.7)
adim('gece'); open(V + r'\gece.txt', 'w').write('1'); bekle(4.0); isaret['gece'] = kare()
tut(6.0, 'w'); tut(2.0, 'w', 'shift'); tut(1.6, 's'); bekle(1.0)
adim('in'); vur('f'); bekle(1.6); bak(-500, 10, 2.0); adim('menu'); vur('esc'); bekle(2.5)
open(V + r'\dur.txt', 'w').write('1'); print('kare', kare(), 'gercek sure', round(time.time() - bas0))
try: p.wait(60)
except Exception: p.kill()
json.dump(isaret, open(V + r'\isaret.json', 'w'))
sp.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', '30', '-i', V + r'\kare\%05d.jpg', '-c:v', 'libx264', '-preset', 'fast', '-crf', '18', '-pix_fmt', 'yuv420p', V + r'\oyna.mp4'])
