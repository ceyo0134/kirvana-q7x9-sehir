// Araba modellerini derlemeden hemen once hafifletir (depodaki orijinaller degismez, sadece sanal makinedeki kopya).
// - Gozle secilmeyen fazla ucgenleri siler (350 bin -> ~80 bin): FPS artar, APK kuculur. Malzemeler, parcalar, adlar aynen kalir.
// - Birebir ayni dokulari teke indirir.
// Kullanim: node tools/hafiflet.mjs [Assets/CarData] [cikti klasoru]
import fs from 'fs';
import path from 'path';
import crypto from 'crypto';
import {createRequire} from 'module';
const req = createRequire(process.env.MESHOPT_YOL ? process.env.MESHOPT_YOL + '/x.js' : import.meta.url);
const {MeshoptSimplifier: S} = req('meshoptimizer');
await S.ready;
S.useExperimentalFeatures = true;

const DIR = process.argv[2] || 'Assets/CarData', OUT = process.argv[3] || DIR;
const GOVDE = 95000, TEKER = 7000, DIREK = 9000, HATA_G = 0.003, HATA_T = 0.006;

function read(b) {
  let o = 4;
  const i = () => { const v = b.readInt32LE(o); o += 4; return v; };
  const fa = n => { const a = new Float32Array(n); for (let k = 0; k < n; k++, o += 4) a[k] = b.readFloatLE(o); return a; };
  const s = () => { const n = i(), v = b.toString('utf8', o, o + n); o += n; return v; };
  const mats = [], parts = [];
  for (let n = i(); n--;) mats.push({name: s(), f: fa(9), alpha: i(), tex: s()});
  for (let n = i(); n--;) {
    const p = {name: s(), pivot: fa(3), subs: []};
    for (let q = i(); q--;) {
      const mi = i(), nv = i(), V = fa(nv * 3), N = fa(nv * 3), U = fa(nv * 2), ni = i(), I = new Uint32Array(ni);
      for (let k = 0; k < ni; k++, o += 4) I[k] = b.readInt32LE(o);
      p.subs.push({mi, V, N, U, I});
    }
    parts.push(p);
  }
  return {mats, parts, son: b.subarray(o)};
}

function write(d) {
  const L = [Buffer.from('KCR2')];
  const i = v => { const b = Buffer.alloc(4); b.writeInt32LE(v); L.push(b); };
  const f = a => L.push(Buffer.from(a.buffer, a.byteOffset, a.byteLength));
  const s = v => { const b = Buffer.from(v, 'utf8'); i(b.length); L.push(b); };
  i(d.mats.length);
  for (const m of d.mats) { s(m.name); f(m.f); i(m.alpha); s(m.tex); }
  i(d.parts.length);
  for (const p of d.parts) {
    s(p.name); f(p.pivot); i(p.subs.length);
    for (const q of p.subs) { i(q.mi); i(q.V.length / 3); f(q.V); f(q.N); f(q.U); i(q.I.length); f(Int32Array.from(q.I)); }
  }
  L.push(d.son);
  return Buffer.concat(L);
}

function compact(q) {
  const nv = q.V.length / 3, map = new Int32Array(nv).fill(-1);
  let n = 0;
  for (const v of q.I) if (map[v] < 0) map[v] = n++;
  const V = new Float32Array(n * 3), N = new Float32Array(n * 3), U = new Float32Array(n * 2);
  for (let k = 0; k < nv; k++) {
    const j = map[k];
    if (j < 0) continue;
    for (let c = 0; c < 3; c++) { V[j * 3 + c] = q.V[k * 3 + c]; N[j * 3 + c] = q.N[k * 3 + c]; }
    U[j * 2] = q.U[k * 2]; U[j * 2 + 1] = q.U[k * 2 + 1];
  }
  return {mi: q.mi, V, N, U, I: q.I.map(v => map[v])};
}

function weld(q) {
  const h = new Map(), nv = q.V.length / 3, map = new Uint32Array(nv), r = Math.round;
  for (let k = 0; k < nv; k++) {
    const key = r(q.V[k * 3] * 1e4) + ',' + r(q.V[k * 3 + 1] * 1e4) + ',' + r(q.V[k * 3 + 2] * 1e4) + ',' + r(q.N[k * 3] * 40) + ',' + r(q.N[k * 3 + 1] * 40) + ',' + r(q.N[k * 3 + 2] * 40) + ',' + (q.doku ? r(q.U[k * 2] * 4096) + ',' + r(q.U[k * 2 + 1] * 4096) : '');
    const j = h.get(key);
    if (j === undefined) { h.set(key, k); map[k] = k; } else map[k] = j;
  }
  const I = [];
  for (let k = 0; k + 2 < q.I.length; k += 3) {
    const a = map[q.I[k]], b = map[q.I[k + 1]], c = map[q.I[k + 2]];
    if (a !== b && b !== c && a !== c) I.push(a, b, c);
  }
  return compact({...q, I: Uint32Array.from(I)});
}

function simplify(q, hedef, hata) {
  if (q.I.length / 3 <= Math.max(hedef, 60)) return q;
  const nv = q.V.length / 3, A = new Float32Array(nv * 5);
  for (let k = 0; k < nv; k++) { A.set(q.N.subarray(k * 3, k * 3 + 3), k * 5); A[k * 5 + 3] = q.U[k * 2]; A[k * 5 + 4] = q.U[k * 2 + 1]; }
  const [I] = S.simplifyWithAttributes(q.I, q.V, 3, A, 5, [0.35, 0.35, 0.35, q.doku ? 0.6 : 0, q.doku ? 0.6 : 0], null, Math.floor(hedef) * 3, hata, ['Prune']);
  return I.length >= 3 ? compact({...q, I}) : q;
}

const ucgen = l => l.reduce((a, q) => a + q.I.length / 3, 0);
const DIS = /paint|body|carros|kaross|colou?r|clr|metallic|lack|coat|exterior|glass|window|light|lamp|chrom|grill/i;

function azalt(subs, hedef, hata) {
  const T = ucgen(subs);
  if (T <= hedef) return subs;
  subs = subs.map(q => ({...weld(q), dis: q.dis, doku: q.doku}));
  if (ucgen(subs) <= hedef) return subs;
  let t = 0;
  const w = subs.map(q => { const v = Math.pow(q.I.length / 3, 0.8) * (q.dis ? 1.8 : 0.8); t += v; return v; });
  return subs.map((q, k) => simplify(q, hedef * w[k] / t, q.dis ? hata : hata * 2.5));
}

// 1) ayni dokular
const files = fs.readdirSync(DIR), canon = {}, sil = [];
{
  const seen = new Map();
  for (const f of files.filter(f => /\.(png|jpg)$/.test(f)).sort()) {
    const h = crypto.createHash('md5').update(fs.readFileSync(path.join(DIR, f))).digest('hex'), b = f.replace(/\.(png|jpg)$/, '');
    if (seen.has(h)) { canon[b] = seen.get(h); sil.push(f); } else seen.set(h, b);
  }
}
// 2) modeller
let once = 0, sonra = 0, mb0 = 0, mb1 = 0;
for (const f of files.filter(f => f.endsWith('.bytes') && !f.endsWith('.lod.bytes')).sort()) {
  const b = fs.readFileSync(path.join(DIR, f));
  if (b.toString('latin1', 0, 4) !== 'KCR2') continue;
  const d = read(b);
  for (const m of d.mats) if (canon[m.tex]) m.tex = canon[m.tex];
  const t0 = d.parts.reduce((a, p) => a + ucgen(p.subs), 0);
  for (const p of d.parts) {
    const teker = p.name.startsWith('wheel');
    p.subs.forEach(q => { const m = d.mats[q.mi]; q.dis = m && (DIS.test(m.name) || m.alpha === 2); q.doku = !!(m && m.tex); });
    p.subs = azalt(p.subs, teker ? TEKER : p.name === 'direksiyon' ? DIREK : p.name === 'vites' || p.name === 'elfren' ? 2500 : GOVDE, teker ? HATA_T : HATA_G);
  }
  const t1 = d.parts.reduce((a, p) => a + ucgen(p.subs), 0), o = write(d);
  fs.writeFileSync(path.join(OUT, f), o);
  once += t0; sonra += t1; mb0 += b.length; mb1 += o.length;
  if (t1 < t0 * 0.8) console.log(f.replace('.bytes', '').padEnd(22), t0, '->', t1);
}
if (OUT === DIR) for (const f of sil) { fs.unlinkSync(path.join(DIR, f)); try { fs.unlinkSync(path.join(DIR, f + '.meta')); } catch (e) {} }
console.log(`TOPLAM ucgen ${once} -> ${sonra}   model ${(mb0 / 1048576).toFixed(0)} -> ${(mb1 / 1048576).toFixed(0)} MB   ayni doku ${sil.length}`);
