# Sanal Android telefonda launcher denemesi: indir + dogrula + kur, eski surumu ustune kur, oyunu ac.
import subprocess as sp, time, re, os, sys
P, OY = 'com.ceyo.launcher', 'com.ceyo.ceyocity'; os.makedirs('shots', exist_ok=True)
def adb(*a, bayt=False):
    r = sp.run(['adb', *a], capture_output=True, timeout=180); return r.stdout if bayt else (r.stdout + r.stderr).decode(errors='replace').strip()
sh = lambda c: adb('shell', c)
def cek(ad): open(f'shots/{ad}.png', 'wb').write(adb('exec-out', 'screencap', '-p', bayt=True))
surum = lambda: (re.search(r'versionName=(\S+)', sh(f'dumpsys package {OY}')) or [0, None])[1]
ust = lambda: (re.search(r'(?:topResumedActivity|mResumedActivity)[^\n]*? (\S+/\S+)', sh('dumpsys activity activities')) or [0, '?'])[1]
def bas(x, y): sh(f'input tap {int(x)} {int(y)}')
def yazi_bas(*adlar, sn=30):
    s = time.time()
    while time.time() - s < sn:
        x = sh('uiautomator dump /sdcard/u.xml >/dev/null 2>&1; cat /sdcard/u.xml')
        for ad in adlar:
            m = re.search(r'text="%s"[^>]*?bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"' % ad, x, re.I)
            if m: a = list(map(int, m.groups())); bas((a[0] + a[2]) / 2, (a[1] + a[3]) / 2); print('basildi:', ad); return True
        time.sleep(1)
    print('YOK:', adlar, 'ekran:', ust()); return False
def bekle(f, sn, ne):
    s = time.time()
    while time.time() - s < sn:
        if f(): print(f'{ne}: tamam ({time.time() - s:.0f} sn)'); return True
        time.sleep(1)
    print(f'{ne}: OLMADI, ekran', ust()); return False
sonuc = []; kontrol = lambda ad, ok: (sonuc.append((ad, ok)), print(('OK   ' if ok else 'HATA ') + ad))
w = sp.Popen([sys.executable, '-m', 'http.server', '8077', '--directory', 'web'], stdout=sp.DEVNULL, stderr=sp.DEVNULL)
adb('reverse', 'tcp:8077', 'tcp:8077'); print(adb('install', '-r', 'CeyoLauncher.apk')[-200:]); sh('settings put system accelerometer_rotation 0; settings put system user_rotation 1; svc power stayon true; settings put secure immersive_mode_confirmations confirmed; settings put global hide_error_dialogs 1')
ac = lambda: sh(f'am start -n {P}/com.unity3d.player.UnityPlayerActivity -e unity "-kaynak http://localhost:8077"')
time.sleep(45)      # sanal telefon acilista cok yavas
for d in range(6):
    print(ac()[-160:]); time.sleep(20)
    if P in ust(): break
time.sleep(8); cek('1_ilk'); print('ekran', sh('wm size'), ust())
# px = birim * 2 (yukseklik 540 birim, 1080 px)
ANA, SURUM = (2088, 968), (334, 968)
bas(*ANA); kontrol('izin ekrani acildi', bekle(lambda: 'settings' in ust().lower(), 60, 'izin ekrani')); time.sleep(2); cek('2_izin')
sh(f'appops set {P} REQUEST_INSTALL_PACKAGES allow'); sh('input keyevent 4'); 
kontrol('kurulum ekrani', bekle(lambda: 'packageinstaller' in ust().lower(), 40, 'kurulum ekrani')); time.sleep(2); cek('3_kurulum'); yazi_bas('Install', 'Update')
bekle(lambda: surum() == '3.2', 60, 'kurulum'); time.sleep(2); cek('4_kuruldu'); yazi_bas('Done', sn=15); time.sleep(5); cek('5_hazir'); kontrol('3.2 kuruldu', surum() == '3.2')
bas(*SURUM); time.sleep(2); cek('6_liste'); bas(400, 352); time.sleep(2); cek('7_eski_secili')
bas(*ANA); time.sleep(3); cek('8_iniyor'); bekle(lambda: 'packageinstaller' in ust().lower(), 90, 'kurulum ekrani 2'); time.sleep(2); cek('9_kurulum_eski'); yazi_bas('Update', 'Install', 'Update anyway')
bekle(lambda: surum() == '3.1', 60, 'eskiye gecis'); yazi_bas('Done', sn=15); time.sleep(5); cek('10_eski_hazir'); kontrol('eski surum (3.1) yeninin ustune kuruldu', surum() == '3.1')
bas(*ANA); time.sleep(5); kontrol('oyun acildi', OY in ust()); cek('11_oyun')
L = adb('logcat', '-d', '-s', 'Unity:*', 'AndroidRuntime:E'); open('shots/log.txt', 'w').write(L[-200000:]); print('\n'.join(x[-220:] for x in L.splitlines() if re.search('xception|rror|imza|FATAL', x))[:4000])
print('SONUC', 'HEPSI TAMAM' if all(o for _, o in sonuc) else 'EKSIK VAR', sonuc); w.kill()
