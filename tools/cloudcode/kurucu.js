// Kurucu (ceyo0134) yonetimi. Sadece kurucunun oyuncu kimligi calistirabilir (yonetim/kurucu_id).
const { DataApi } = require("@unity-services/cloud-save-1.4");

async function all(api, P) {
  const out = {};
  let after = undefined;
  for (let i = 0; i < 50; i++) {
    const r = await api.getCustomItems(P, "yonetim", undefined, after);
    const res = r.data.results || [];
    for (const it of res) out[it.key] = it.value;
    if (!r.data.links || !r.data.links.next || res.length === 0) break;
    after = res[res.length - 1].key;
  }
  return out;
}

function parse(v) { try { return typeof v === "string" ? JSON.parse(v) : v; } catch (e) { return null; } }

module.exports = async ({ params, context, logger }) => {
  const api = new DataApi(context);
  const P = context.projectId;
  const k = await api.getCustomItems(P, "yonetim", ["kurucu_id"]);
  const fid = (k.data.results || []).length ? String(parse(k.data.results[0].value) || k.data.results[0].value) : "";
  if (!fid || context.playerId !== fid) throw new Error("yetki yok");
  const now = Math.floor(Date.now() / 1000);
  const op = String(params.op || "");
  const set = (key, obj) => api.setCustomItem(P, "yonetim", { key, value: JSON.stringify(obj) });

  if (op === "liste") {
    const items = await all(api, P);
    const gelen = [], yasak = [];
    for (const key of Object.keys(items)) {
      const v = parse(items[key]);
      if (!v) continue;
      if (key.startsWith("m_")) for (const m of (v.l || [])) gelen.push(m);
      if (key.startsWith("b_")) {
        const act = t => t && (t < 0 || t > now);
        if (act(v.ban) || act(v.muteChat) || act(v.muteSms) || act(v.muteCall))
          yasak.push({ pid: key.slice(2), name: v.name || "?", sebep: v.sebep || "", ban: act(v.ban) ? v.ban : 0, muteChat: act(v.muteChat) ? v.muteChat : 0, muteSms: act(v.muteSms) ? v.muteSms : 0, muteCall: act(v.muteCall) ? v.muteCall : 0 });
      }
    }
    gelen.sort((a, b) => b.ts - a.ts);
    return JSON.stringify({ gelen: gelen.slice(0, 100), yasak });
  }
  if (op === "cevap" || op === "sil") {
    const key = "m_" + params.pid;
    const r = await api.getCustomItems(P, "yonetim", [key]);
    const v = (r.data.results || []).length ? parse(r.data.results[0].value) : null;
    if (!v) return "yok";
    if (op === "cevap") { for (const m of v.l) if (m.ts === Number(params.ts)) m.cevap = String(params.text || "").slice(0, 300); }
    else v.l = v.l.filter(m => m.ts !== Number(params.ts));
    await set(key, v);
    return "ok";
  }
  if (op === "ceza") {
    const pid = String(params.pid || "");
    if (!pid || pid === fid) throw new Error("gecersiz");
    const key = "b_" + pid;
    const r = await api.getCustomItems(P, "yonetim", [key]);
    const v = ((r.data.results || []).length ? parse(r.data.results[0].value) : null) || { ban: 0, sebep: "", muteChat: 0, muteSms: 0, muteCall: 0 };
    const sure = Number(params.sure || 0);
    const until = sure === 0 ? 0 : (sure < 0 ? -1 : now + sure);
    const kind = String(params.kind || "");
    if (kind === "ban") v.ban = until; else if (kind === "chat") v.muteChat = until; else if (kind === "sms") v.muteSms = until; else if (kind === "arama") v.muteCall = until;
    if (params.sebep) v.sebep = String(params.sebep).slice(0, 80);
    v.name = String(params.name || v.name || "?").slice(0, 30);
    await set(key, v);
    return "ok";
  }
  if (op === "bakim") { await set("bakim", { on: !!params.on, msg: String(params.msg || "").slice(0, 120) }); return "ok"; }
  if (op === "duyuru") { await set("duyuru", { id: now, text: String(params.text || "").slice(0, 200) }); return "ok"; }
  throw new Error("bilinmeyen islem");
};
