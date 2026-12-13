// Oyuncu kurucuya (ceyo0134) arkadas olmadan yazar. Gunde en fazla 3 mesaj. Yasakli oyuncu yazamaz.
const { DataApi } = require("@unity-services/cloud-save-1.4");

module.exports = async ({ params, context, logger }) => {
  const api = new DataApi(context);
  const P = context.projectId, pid = context.playerId;
  const text = String(params.text || "").trim().slice(0, 400);
  const name = String(params.name || "?").trim().slice(0, 30);
  if (text.length < 3) throw new Error("bos mesaj");
  const key = "m_" + pid;
  const r = await api.getCustomItems(P, "yonetim", [key, "b_" + pid]);
  let list = { l: [] }, ban = null;
  for (const it of (r.data.results || [])) {
    try {
      const v = typeof it.value === "string" ? JSON.parse(it.value) : it.value;
      if (it.key === key) list = v; else ban = v;
    } catch (e) { }
  }
  const now = Math.floor(Date.now() / 1000);
  if (ban && ban.ban && (ban.ban < 0 || ban.ban > now)) throw new Error("yasakli");
  const today = Math.floor(now / 86400);
  const n = (list.l || []).filter(m => Math.floor(m.ts / 86400) === today).length;
  if (n >= 3) throw new Error("gunluk limit");
  list.l = (list.l || []).concat([{ pid, name, text, ts: now, cevap: "" }]).slice(-10);
  await api.setCustomItem(P, "yonetim", { key, value: JSON.stringify(list) });
  return "ok";
};
