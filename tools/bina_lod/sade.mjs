// stdin: is listesi (json satiri: {dosya, cikti}); dosya: [nv,ni,hata(f4), P,N,U,I] -> sadelesmis indeksler
import fs from 'fs';
import { createRequire } from 'module';
const req = createRequire(process.env.MESHOPT || import.meta.url);
const { MeshoptSimplifier: S } = req('meshoptimizer');
await S.ready;
for (const l of fs.readFileSync(0, 'utf8').split('\n')) {
  if (!l) continue;
  const { dosya, cikti, kademe } = JSON.parse(l);
  const b = fs.readFileSync(dosya), ab = b.buffer.slice(b.byteOffset, b.byteOffset + b.length);
  const [nv, ni] = new Int32Array(ab, 0, 2); const err = new Float32Array(ab, 8, 1)[0];
  let o = 12;
  const P = new Float32Array(ab, o, nv * 3); o += nv * 12;
  const A = new Float32Array(ab, o, nv * 5); o += nv * 20;
  const I = new Uint32Array(ab, o, ni);
  const wn = [0.1, 0.05, 0.03][kademe], w = [wn, wn, wn, 0.6, 0.6];
  const [r] = S.simplifyWithAttributes(I, P, 3, A, 5, w, null, 0, err, kademe ? ['ErrorAbsolute', 'Permissive', 'Prune'] : ['ErrorAbsolute']);
  fs.writeFileSync(cikti, Buffer.from(r.buffer, r.byteOffset, r.byteLength));
}
