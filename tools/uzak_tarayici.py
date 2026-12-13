"""Uzaktan kumandali tarayici (GitHub Actions'ta calisir).

'tarayici-komut' dalindaki komut.json'u izler; her yeni komut kimliginde eylemleri uygular,
ekran goruntusu + sayfadaki tiklanabilir ogelerin listesini 'tarayici-sonuc' dalina gonderir.
Gizli bilgiler (e-posta/sifre) yalnizca ortam degiskenlerinden okunur, dosyaya yazilmaz.

komut.json ornegi:
{"id": 3, "actions": [{"goto": "https://cloud.unity.com"}, {"fill_secret": ["input[type=email]", "email"]},
 {"click_text": "Next"}, {"wait": 2000}]}
"""
import json, os, subprocess, sys, time, traceback
from playwright.sync_api import sync_playwright

REPO = os.environ['REPO_URL']
OUT = '/tmp/sonuc'
HAM = '/tmp/ham'  # duz ciktilar; depoya asla girmez
CERT = os.path.abspath(os.path.join(os.path.dirname(__file__), 'tarayici_acik.pem'))
SECRETS = {'email': os.environ.get('U_EMAIL', ''), 'password': os.environ.get('U_PASS', '')}
DEADLINE = time.time() + float(os.environ.get('SURE_DK', '40')) * 60


def sh(*a, cwd=None, check=True):
    return subprocess.run(a, cwd=cwd, check=check, capture_output=True, text=True)


def setup_out():
    os.makedirs(OUT, exist_ok=True)
    sh('git', 'init', '-q', cwd=OUT)
    sh('git', 'config', 'user.email', 'bot@ceyo', cwd=OUT)
    sh('git', 'config', 'user.name', 'bot', cwd=OUT)
    r = sh('git', 'fetch', '-q', REPO, 'tarayici-sonuc', cwd=OUT, check=False)
    if r.returncode == 0:
        sh('git', 'checkout', '-q', '-B', 'tarayici-sonuc', 'FETCH_HEAD', cwd=OUT)
    else:
        sh('git', 'checkout', '-q', '--orphan', 'tarayici-sonuc', cwd=OUT)


def publish(msg):
    sh('git', 'add', '-A', cwd=OUT)
    sh('git', 'commit', '-q', '--allow-empty', '-m', msg, cwd=OUT)
    for _ in range(5):
        if sh('git', 'push', '-q', REPO, 'HEAD:tarayici-sonuc', cwd=OUT, check=False).returncode == 0:
            return
        time.sleep(3)


def read_cmd():
    d = '/tmp/komut'
    os.makedirs(d, exist_ok=True)
    if not os.path.exists(d + '/.git'):
        sh('git', 'init', '-q', cwd=d)
    if sh('git', 'fetch', '-q', REPO, 'tarayici-komut', cwd=d, check=False).returncode != 0:
        return None
    r = sh('git', 'show', 'FETCH_HEAD:komut.json', cwd=d, check=False)
    if r.returncode != 0:
        return None
    try:
        return json.loads(r.stdout)
    except Exception:
        return None


ELEMS_JS = r"""
() => {
  const out = [];
  const sel = 'a,button,input,select,textarea,[role=button],[role=tab],[role=menuitem],[role=option],[role=link],[role=checkbox],[role=switch],[role=combobox],label,h1,h2,h3';
  for (const e of document.querySelectorAll(sel)) {
    const r = e.getBoundingClientRect();
    if (r.width < 2 || r.height < 2) continue;
    const st = getComputedStyle(e);
    if (st.visibility === 'hidden' || st.display === 'none') continue;
    let t = (e.innerText || e.value || '').trim().replace(/\s+/g, ' ').slice(0, 80);
    if (e.type === 'password') t = '';
    const a = e.getAttribute('aria-label') || '';
    out.push([e.tagName.toLowerCase(), e.getAttribute('role') || e.type || '', t, a, e.id || '', e.name || '', e.placeholder || '',
              Math.round(r.x + r.width / 2), Math.round(r.y + r.height / 2)].join(' | '));
  }
  return out.join('\n');
}
"""


def run_actions(page, actions, log):
    for act in actions:
        k = list(act.keys())[0]
        v = act[k]
        log.append('> %s %s' % (k, '***' if k == 'fill_secret' else json.dumps(v)[:200]))
        try:
            if k == 'goto':
                page.goto(v, wait_until='domcontentloaded', timeout=60000)
            elif k == 'click_text':
                page.get_by_text(v, exact=False).first.click(timeout=15000)
            elif k == 'click_role':
                page.get_by_role(v[0], name=v[1]).first.click(timeout=15000)
            elif k == 'click':
                page.locator(v).first.click(timeout=15000)
            elif k == 'click_xy':
                page.mouse.click(v[0], v[1])
            elif k == 'fill':
                page.locator(v[0]).first.fill(v[1], timeout=15000)
            elif k == 'fill_secret':
                page.locator(v[0]).first.fill(SECRETS[v[1]], timeout=15000)
            elif k == 'type':
                page.keyboard.type(v, delay=40)
            elif k == 'press':
                page.keyboard.press(v)
            elif k == 'wait':
                page.wait_for_timeout(int(v))
            elif k == 'wait_url':
                page.wait_for_url(v, timeout=60000)
            elif k == 'scroll':
                page.mouse.wheel(0, int(v))
            elif k == 'eval':
                res = page.evaluate(v)
                log.append('  = ' + json.dumps(res)[:4000])
            elif k == 'select':
                page.locator(v[0]).first.select_option(v[1])
            else:
                log.append('  ? bilinmeyen eylem')
        except Exception as e:
            log.append('  ! HATA: ' + str(e).split('\n')[0][:300])
            if act.get('stop_on_error', True) is not False:
                break


def snapshot(page, cid, log):
    os.makedirs(HAM, exist_ok=True)
    for d in (OUT, HAM):
        for f in os.listdir(d):
            if f != '.git':
                os.remove(os.path.join(d, f))
    try:
        page.wait_for_timeout(1200)
        page.screenshot(path=HAM + '/ekran.png', full_page=False)
        page.screenshot(path=HAM + '/tam.png', full_page=True)
    except Exception as e:
        log.append('ekran hatasi: ' + str(e)[:200])
    try:
        el = page.evaluate(ELEMS_JS)
    except Exception as e:
        el = 'oge listesi alinamadi: ' + str(e)[:200]
    try:
        body = page.evaluate("() => document.body ? document.body.innerText.slice(0, 6000) : ''")
    except Exception:
        body = ''
    for s in SECRETS.values():
        if s:
            el = el.replace(s, '***'); body = body.replace(s, '***')
    open(HAM + '/ogeler.txt', 'w').write(el)
    open(HAM + '/metin.txt', 'w').write(body)
    open(HAM + '/durum.txt', 'w').write('komut %s\nurl %s\nbaslik %s\n\n%s\n' % (cid, page.url, page.title(), '\n'.join(log)))
    # sonuclar yalnizca ozel anahtarla acilabilecek sekilde sifrelenir
    sh('tar', '-czf', '/tmp/sonuc.tgz', '-C', HAM, '.')
    sh('openssl', 'cms', '-encrypt', '-binary', '-aes-256-cbc', '-in', '/tmp/sonuc.tgz', '-outform', 'DER', '-out', OUT + '/sonuc.enc', CERT)


def main():
    setup_out()
    with sync_playwright() as p:
        br = p.chromium.launch(headless=False, args=['--disable-blink-features=AutomationControlled'])
        ctx = br.new_context(viewport={'width': 1366, 'height': 900}, locale='en-US',
                             user_agent='Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36')
        ctx.add_init_script("Object.defineProperty(navigator, 'webdriver', {get: () => undefined})")
        page = ctx.new_page()
        eski = read_cmd()
        last = eski.get('id') if eski else None  # onceki oturumun komutunu tekrar calistirma
        snapshot(page, 'hazir', ['tarayici hazir'])
        publish('hazir')
        while time.time() < DEADLINE:
            c = read_cmd()
            if c and c.get('id') != last:
                last = c.get('id')
                if c.get('quit'):
                    break
                log = []
                try:
                    run_actions(page, c.get('actions', []), log)
                except Exception:
                    log.append(traceback.format_exc()[-800:])
                snapshot(page, last, log)
                publish('komut %s' % last)
            time.sleep(4)
        br.close()


if __name__ == '__main__':
    main()
