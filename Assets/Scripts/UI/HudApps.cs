using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Telefon uygulamalari: Arkadaslar, Mesajlar, Telefon (sesli arama), ZipHat, ZipMarket, Kurucuya Yaz, Cenox gonder, kurucu paneli.</summary>
    public partial class Hud
    {
        string selId = "", selName = "", smsText = "", addName = "", cenoxText = "", letterText = "", replyText = "", annText = "", banReason = "";
        int friendTab, founderTab, mktApp = -1;
        bool newMsgPick;
        Vector2 smsScroll;
        Kurucu.Mektup replyTo;
        RemotePlayer founderSel;
        Kurucu.Yasak founderBanSel;
        string founderSelPid = "", founderSelName = "", friendMenuId = "", friendMenuName = "";

        bool sharePick;

        /// <summary>Galeri > Paylas: kisi sec, fotograf dogrudan gitsin.</summary>
        void SharePicker(string path, float x, float y, float w, float h)
        {
            RoundBox(new Rect(x, y, w, h), new Color(0.06f, 0.07f, 0.1f, 0.97f));
            Shadow(new Rect(x + 12 * S, y + 6 * S, w - 24 * S, 30 * S), "Kime gönderilsin?", St(sLeft, 19), Color.white);
            List<Arkadas.Kisi> cs = Arkadas.Contacts();
            if (cs.Count == 0) { Shadow(new Rect(x + 12 * S, y + 44 * S, w - 24 * S, 80 * S), "Gönderebileceğin kimse yok. Arkadaş ekle ya da bir odaya gir.", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f)); return; }
            float yy = y + 44 * S;
            foreach (Arkadas.Kisi k in cs)
            {
                if (yy > y + h - 60 * S) break;
                if (Btn(new Rect(x + 12 * S, yy, w - 24 * S, 52 * S), k.name + (k.online ? "" : "  (" + Loc.T("çevrimdışı") + ")"), St(sBtn, 17)))
                {
                    string r = Telefon.I != null ? Telefon.I.SharePhoto(path, k.id, k.name) : null;
                    Msg(r ?? Loc.T("Fotoğraf gönderiliyor..."));
                    sharePick = false;
                }
                yy += 58 * S;
            }
        }

        GUIStyle TF(float size)
        {
            GUIStyle s = new GUIStyle(GUI.skin.textField) { fontSize = (int)(size * S * Ayarlar.TextScale), alignment = TextAnchor.MiddleLeft };
            return s;
        }

        /// <summary>Market'ten yuklenen uygulamalar ana ekrana eklenir.</summary>
        void ExtraApps(Game g, List<PhoneApp> l)
        {
            for (int i = 0; i < ZipMarket.Apps.Length; i++)
            {
                ZipMarket.App ap = ZipMarket.Apps[i];
                if (!ZipMarket.Installed(ap.id)) continue;
                int idx = i;
                l.Add(new PhoneApp { id = "app_" + ap.id, label = ap.name, glyph = ap.glyph, c = ap.color, page = 16, open = () => mktApp = idx });
            }
        }

        /// <summary>Geri tusu sayfa icinde bir sey kapatiyorsa true (alt ekranlar).</summary>
        bool PhoneBackInPage()
        {
            if (phonePage == 12 && newMsgPick) { newMsgPick = false; return true; }
            if (phonePage == 5 && replyTo != null) { replyTo = null; return true; }
            if (phonePage == 5 && (founderSel != null || founderBanSel != null || founderSelPid != "")) { founderSel = null; founderBanSel = null; founderSelPid = ""; return true; }
            return false;
        }

        /// <summary>Bildirimden acilan sayfaya ozel anahtar (ornek: sohbet kimligi).</summary>
        void OpenKey(int page, string key)
        {
            if (page == 17) { selId = key; selName = Arkadas.NameFor(key) ?? (Telefon.I != null && Telefon.I.GetConv(key, null, false) != null ? Telefon.I.GetConv(key, null, false).name : "?"); smsScroll = new Vector2(0, 1e6f); }
        }

        void NewPages(Game g, int pg, float x, float y, float w, Rect a)
        {
            switch (pg)
            {
                case 11: FriendsPage(g, x, y, w, a); break;
                case 12: MessagesPage(g, x, y, w, a); break;
                case 13: CallPage(g, x, y, w, a); break;
                case 14: ZipHatPage(g, x, y, w, a); break;
                case 15: MarketPage(g, x, y, w, a); break;
                case 16: MarketAppPage(g, x, y, w, a); break;
                case 17: ConvPage(g, x, y, w, a); break;
                case 18: LetterPage(g, x, y, w, a); break;
                case 19: RecentPage(g, x, y, w, a); break;
                case 20: CenoxPage(g, x, y, w, a); break;
                case 21: JobsPage(g, x, y, w, a); break;
                case 22: ProfilePage(g, x, y, w, a); break;
                case 23: EventPage(g, x, y, w, a); break;
                case 24: YeniPage(g, x, y, w, a); break;
                case 25: KarakterPage(g, x, y, w, a); break;
            }
        }

        float Bottom(Rect a) { return a.yMax - 60 * S; }

        bool NeedSignIn(float x, float y, float w)
        {
            if (Account.I != null && Account.I.signedIn) return false;
            Shadow(new Rect(x, y + 10 * S, w, 90 * S), "Bu uygulama için önce Hesap'tan giriş yap.", St(sLeft, 19, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.85f));
            if (Btn(new Rect(x, y + 110 * S, w, 58 * S), "HESABA GİT", St(sBtn, 20))) phonePage = 4;
            return true;
        }

        void Status(string s, float x, float y, float w)
        {
            if (!string.IsNullOrEmpty(s)) Shadow(new Rect(x, y, w, 44 * S), s, St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1f, 0.85f, 0.35f));
        }

        // ---------------------------------------------------------------- Arkadaslar
        void FriendsPage(Game g, float x, float y, float w, Rect a)
        {
            if (NeedSignIn(x, y, w)) return;
            Arkadas ak = Arkadas.I;
            if (ak == null) return;
            if (!ak.ready)
            {
                Shadow(new Rect(x, y, w, 60 * S), string.IsNullOrEmpty(ak.status) ? "Bağlanıyor..." : ak.status, St(sLeft, 18, -1, (int)FontStyle.Normal, 1), Color.white);
                return;
            }
            Shadow(new Rect(x, y, w * 0.7f, 28 * S), Loc.T("Adın:") + " " + ak.myName, St(sLeft, 16), new Color(1f, 0.8f, 0.4f));
            if (Btn(new Rect(x + w * 0.72f, y - 2 * S, w * 0.28f, 32 * S), "KOPYALA", St(sBtn, 14))) { GUIUtility.systemCopyBuffer = ak.myName; Msg("Adın kopyalandı, arkadaşına gönder."); }
            y += 34 * S;
            addName = GUI.TextField(new Rect(x, y, w - 130 * S, 46 * S), addName ?? "", 40, TF(18));
            if (Btn(new Rect(x + w - 124 * S, y, 124 * S, 46 * S), "EKLE", St(sBtn, 18))) { ak.AddByName(addName); addName = ""; }
            y += 52 * S;
            Status(ak.status, x, y, w); y += 30 * S;
            string[] tabs = { "ARKADAŞ", "İSTEK" + (ak.incoming.Count > 0 ? " (" + ak.incoming.Count + ")" : ""), "ODADAKİ", "ENGELLİ" };
            float tw = w / 4f;
            for (int i = 0; i < 4; i++)
            {
                Rect tr = new Rect(x + i * tw + 2 * S, y, tw - 4 * S, 42 * S);
                if (friendTab == i) RoundBox(new Rect(tr.x - 2 * S, tr.y - 2 * S, tr.width + 4 * S, tr.height + 4 * S), new Color(1f, 0.55f, 0.15f));
                if (Btn(tr, tabs[i], St(sBtn, 13))) { friendTab = i; scrollP = Vector2.zero; }
            }
            y += 50 * S;
            List<Arkadas.Kisi> list = new List<Arkadas.Kisi>();
            if (friendTab == 0) list = ak.friends;
            else if (friendTab == 1) { list = new List<Arkadas.Kisi>(ak.incoming); foreach (Arkadas.Kisi k in ak.outgoing) list.Add(new Arkadas.Kisi { id = k.id, name = k.name, activity = "giden" }); }
            else if (friendTab == 2) { if (Online.InRoom && Online.I != null) foreach (RemotePlayer r in Online.I.remotes.Values) if (!string.IsNullOrEmpty(r.pid)) list.Add(new Arkadas.Kisi { id = r.pid, name = r.name, online = true }); }
            else list = ak.blocked;
            float rowH = 74 * S;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, list.Count) * rowH);
            scrollP = DragScroll(view, scrollP, content);
            if (list.Count == 0)
            {
                string e = friendTab == 0 ? "Henüz arkadaşın yok. Arkadaşının adını yukarı yazıp EKLE'ye bas, ya da online odadakileri ekle." : friendTab == 1 ? "Bekleyen istek yok." : friendTab == 2 ? "Bir online odada değilsin." : "Engellediğin kimse yok.";
                Shadow(new Rect(0, 0, content.width, rowH * 1.4f), e, St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
            }
            for (int i = 0; i < list.Count; i++)
            {
                Arkadas.Kisi k = list[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                RoundBox(row, new Color(1, 1, 1, 0.07f));
                GUI.color = k.online ? new Color(0.3f, 0.95f, 0.45f) : new Color(1, 1, 1, 0.3f);
                GUI.DrawTexture(new Rect(row.x + 10 * S, row.center.y - 7 * S, 14 * S, 14 * S), tDisc); GUI.color = Color.white;
                Shadow(new Rect(row.x + 32 * S, row.y + 4 * S, row.width * 0.45f, 30 * S), k.name, St(sLeft, 18, -1, -1, 0), Color.white);
                string sub = friendTab == 0 ? (k.online ? (string.IsNullOrEmpty(k.activity) ? Loc.T("Çevrimiçi") : Loc.T(k.activity)) : Loc.T("Çevrimdışı")) : friendTab == 1 ? (k.activity == "giden" ? Loc.T("İstek gönderdin") : Loc.T("Seni eklemek istiyor")) : "";
                Shadow(new Rect(row.x + 32 * S, row.y + 34 * S, row.width * 0.45f, 26 * S), sub, St(sLeft, 14, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.6f));
                float bx = row.xMax, bw = 64 * S, bh = row.height - 12 * S, by = row.y + 6 * S;
                GUIStyle bs = St(sBtn, 17);
                if (friendTab == 0)
                {
                    bx -= bw + 4 * S; if (Btn(new Rect(bx, by, bw, bh), "⋯", bs)) { friendMenuId = k.id; friendMenuName = k.name; }
                    bx -= bw + 4 * S; if (Btn(new Rect(bx, by, bw, bh), "₵", bs)) { selId = k.id; selName = k.name; cenoxText = ""; phonePage = 20; }
                    bx -= bw + 4 * S; if (Btn(new Rect(bx, by, bw, bh), "☎", bs)) { string r = Telefon.I != null ? Telefon.I.Dial(k.id, k.name) : null; if (r != null) Msg(r); else phonePage = 13; }
                    bx -= bw + 4 * S; if (Btn(new Rect(bx, by, bw, bh), "✉", bs)) { selId = k.id; selName = k.name; smsScroll = new Vector2(0, 1e6f); phonePage = 17; }
                }
                else if (friendTab == 1)
                {
                    if (k.activity != "giden")
                    {
                        bx -= 96 * S; if (Btn(new Rect(bx, by, 92 * S, bh), "RED", St(sBtn, 15))) ak.Decline(k.id);
                        bx -= 116 * S; if (Btn(new Rect(bx, by, 112 * S, bh), "KABUL", St(sBtn, 15))) ak.Accept(k.id);
                    }
                }
                else if (friendTab == 2)
                {
                    if (!ak.IsFriend(k.id)) { bx -= 116 * S; if (Btn(new Rect(bx, by, 112 * S, bh), "EKLE", St(sBtn, 15))) ak.AddById(k.id); }
                    bx -= bw + 4 * S; if (Btn(new Rect(bx, by, bw, bh), "✉", bs)) { selId = k.id; selName = k.name; smsScroll = new Vector2(0, 1e6f); phonePage = 17; }
                    bx -= bw + 4 * S; if (Btn(new Rect(bx, by, bw, bh), "☎", bs)) { string r = Telefon.I != null ? Telefon.I.Dial(k.id, k.name) : null; if (r != null) Msg(r); else phonePage = 13; }
                }
                else { bx -= 150 * S; if (Btn(new Rect(bx, by, 146 * S, bh), "ENGELİ AÇ", St(sBtn, 14))) ak.Unblock(k.id); }
            }
            GUI.EndScrollView();
            // secili arkadas: sil / engelle
            if (friendMenuId != "" && phonePage == 11)
            {
                Rect m = new Rect(x, Bottom(a) - 150 * S, w, 146 * S);
                RoundBox(m, new Color(0.1f, 0.1f, 0.14f, 0.98f));
                Shadow(new Rect(m.x + 14 * S, m.y + 8 * S, m.width - 28 * S, 30 * S), friendMenuName, St(sLeft, 19), Color.white);
                float hw = (m.width - 42 * S) / 3f;
                if (Btn(new Rect(m.x + 14 * S, m.y + 50 * S, hw, 80 * S), "ARKADAŞLIKTAN\nÇIKAR", St(sBtn, 13))) { ak.Remove(friendMenuId); friendMenuId = ""; }
                if (Btn(new Rect(m.x + 21 * S + hw, m.y + 50 * S, hw, 80 * S), "ENGELLE", St(sBtn, 15))) { ak.Block(friendMenuId); friendMenuId = ""; }
                if (Btn(new Rect(m.x + 28 * S + hw * 2, m.y + 50 * S, hw, 38 * S), "GARAJ", St(sBtn, 14)) && OnlineSosyal.I != null) { OnlineSosyal.I.VisitGarage(friendMenuId, friendMenuName); friendMenuId = ""; phonePage = 23; evTab = 3; }
                if (Btn(new Rect(m.x + 28 * S + hw * 2, m.y + 92 * S, hw, 38 * S), "VAZGEÇ", St(sBtn, 14))) friendMenuId = "";
            }
        }

        // ---------------------------------------------------------------- Mesajlar
        static string Ago(long ts)
        {
            long s = Telefon.Now() - ts;
            if (s < 60) return Loc.T("şimdi");
            if (s < 3600) return (s / 60) + " " + Loc.T("dk");
            if (s < 86400) return (s / 3600) + " " + Loc.T("sa");
            return (s / 86400) + " " + Loc.T("gün");
        }

        void MessagesPage(Game g, float x, float y, float w, Rect a)
        {
            if (NeedSignIn(x, y, w) || Telefon.I == null) return;
            Shadow(new Rect(x, y, w * 0.6f, 30 * S), Telefon.Unlimited ? Loc.T("SMS: sınırsız") : Loc.T("Kalan SMS:") + " " + Telefon.Sms, St(sLeft, 16), new Color(1f, 0.8f, 0.4f));
            if (Btn(new Rect(x + w - 150 * S, y - 4 * S, 150 * S, 40 * S), newMsgPick ? "LİSTE" : "+ YENİ", St(sBtn, 16))) { newMsgPick = !newMsgPick; scrollP = Vector2.zero; }
            y += 44 * S;
            float rowH = 76 * S;
            if (newMsgPick)
            {
                List<Arkadas.Kisi> cs = Arkadas.Contacts();
                Rect view = new Rect(x, y, w, Bottom(a) - y);
                Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, cs.Count) * rowH);
                scrollP = DragScroll(view, scrollP, content);
                if (cs.Count == 0) Shadow(new Rect(0, 0, content.width, 90 * S), "Mesaj atabileceğin kimse yok. Önce arkadaş ekle ya da bir online odaya gir.", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
                for (int i = 0; i < cs.Count; i++)
                {
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    RoundBox(row, new Color(1, 1, 1, 0.07f));
                    Shadow(new Rect(row.x + 14 * S, row.y, row.width - 20 * S, row.height), cs[i].name + (cs[i].online ? "" : "  (" + Loc.T("çevrimdışı") + ")"), St(sLeft, 19, (int)TextAnchor.MiddleLeft), Color.white);
                    if (GUI.Button(row, "", GUIStyle.none)) { selId = cs[i].id; selName = cs[i].name; newMsgPick = false; smsScroll = new Vector2(0, 1e6f); phonePage = 17; }
                }
                GUI.EndScrollView();
                return;
            }
            List<Telefon.Conv> cv = Telefon.I.Convs;
            Rect v2 = new Rect(x, y, w, Bottom(a) - y);
            Rect c2 = new Rect(0, 0, w - 20 * S, Mathf.Max(1, cv.Count) * rowH);
            scrollP = DragScroll(v2, scrollP, c2);
            if (cv.Count == 0) Shadow(new Rect(0, 0, c2.width, 90 * S), "Henüz mesaj yok. + YENİ ile mesaj at.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
            for (int i = 0; i < cv.Count; i++)
            {
                Telefon.Conv c = cv[i];
                Rect row = new Rect(0, i * rowH, c2.width, rowH - 6 * S);
                RoundBox(row, new Color(1, 1, 1, 0.07f));
                GUI.color = new Color(0.25f, 0.55f, 0.95f); GUI.DrawTexture(new Rect(row.x + 10 * S, row.y + 10 * S, 50 * S, 50 * S), tDisc); GUI.color = Color.white;
                Shadow(new Rect(row.x + 10 * S, row.y + 10 * S, 50 * S, 50 * S), string.IsNullOrEmpty(c.name) ? "?" : c.name.Substring(0, 1).ToUpperInvariant(), St(sCenter, 22), Color.white);
                Shadow(new Rect(row.x + 72 * S, row.y + 6 * S, row.width - 170 * S, 28 * S), c.name, St(sLeft, 18, -1, -1, 0), Color.white);
                string last = c.m.Count > 0 ? (c.m[c.m.Count - 1].me ? Loc.T("Sen:") + " " : "") + c.m[c.m.Count - 1].text : "";
                Shadow(new Rect(row.x + 72 * S, row.y + 36 * S, row.width - 170 * S, 26 * S), last, St(sLeft, 15, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.65f));
                Shadow(new Rect(row.xMax - 96 * S, row.y + 6 * S, 88 * S, 26 * S), Ago(c.last), St(sLeft, 14, (int)TextAnchor.UpperRight, (int)FontStyle.Normal), new Color(1, 1, 1, 0.55f));
                if (GUI.Button(row, "", GUIStyle.none) && !dragMoved) { selId = c.id; selName = c.name; smsScroll = new Vector2(0, 1e6f); phonePage = 17; }
            }
            GUI.EndScrollView();
        }

        void ConvPage(Game g, float x, float y, float w, Rect a)
        {
            if (NeedSignIn(x, y, w) || Telefon.I == null) return;
            Shadow(new Rect(x, y, w - 150 * S, 34 * S), selName, St(sLeft, 22), Color.white);
            if (Btn(new Rect(x + w - 140 * S, y - 4 * S, 140 * S, 40 * S), "☎ ARA", St(sBtn, 16))) { string r = Telefon.I.Dial(selId, selName); if (r != null) Msg(r); else phonePage = 13; }
            y += 42 * S;
            Telefon.Conv c = Telefon.I.GetConv(selId, null, false);
            float inputY = Bottom(a) - 86 * S;
            Rect view = new Rect(x, y, w, inputY - y - 6 * S);
            GUIStyle bs = St(sLeft, 17, -1, (int)FontStyle.Normal, 1);
            float bw = w * 0.72f;
            List<float> hs = new List<float>();
            float total = 0f;
            if (c != null) foreach (Telefon.Sm m in c.m) { float h = bs.CalcHeight(new GUIContent(m.text.StartsWith(Telefon.VoiceTag) ? "▶ Sesli mesaj" : m.text), bw - 24 * S) + 22 * S; hs.Add(h); total += h + 8 * S; }
            Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(total, 10));
            smsScroll.y = Mathf.Min(smsScroll.y, Mathf.Max(0, total - view.height));
            smsScroll = GUI.BeginScrollView(view, smsScroll, content);
            float yy = 0f;
            if (c != null)
                for (int i = 0; i < c.m.Count; i++)
                {
                    Telefon.Sm m = c.m[i];
                    Rect br = new Rect(m.me ? content.width - bw : 0, yy, bw, hs[i]);
                    RoundBox(br, m.me ? new Color(0.95f, 0.5f, 0.15f, 0.9f) : new Color(1, 1, 1, 0.14f));
                    if (m.text.StartsWith(Telefon.VoiceTag))
                    {
                        string[] vp = m.text.Substring(Telefon.VoiceTag.Length).Split(':');
                        Shadow(new Rect(br.x + 12 * S, br.y + 6 * S, br.width - 24 * S, br.height - 18 * S), "▶ " + Loc.T("Sesli mesaj") + (vp.Length > 1 ? " (" + vp[1] + " " + Loc.T("sn") + ")" : ""), bs, Color.white);
                        if (GUI.Button(br, "", GUIStyle.none) && !dragMoved && Telefon.I != null) Telefon.I.PlayVoice(vp[0]);
                    }
                    else Shadow(new Rect(br.x + 12 * S, br.y + 6 * S, br.width - 24 * S, br.height - 18 * S), m.text, bs, Color.white);
                    Shadow(new Rect(br.x + 12 * S, br.yMax - 18 * S, br.width - 24 * S, 16 * S), Ago(m.ts), St(sLeft, 11, (int)TextAnchor.LowerRight, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
                    yy += hs[i] + 8 * S;
                }
            else Shadow(new Rect(0, 0, content.width, 60 * S), "İlk mesajı sen yaz!", St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
            GUI.EndScrollView();
            Shadow(new Rect(x, inputY, w, 24 * S), Telefon.Unlimited ? Loc.T("Sınırsız paket") : Telefon.Sms > 0 ? Loc.T("Kalan SMS:") + " " + Telefon.Sms : Loc.T("Paketin yok: her SMS") + " " + Util.Money(Telefon.SmsPrice), St(sLeft, 14, -1, (int)FontStyle.Normal), new Color(1f, 0.8f, 0.4f));
            Telefon tl = Telefon.I;
            if (tl.Recording && tl.RecSeconds >= Telefon.VoiceMax) { string er = tl.StopRecord(selId, selName, true); if (er != null) Msg(er); else smsScroll = new Vector2(0, 1e6f); }
            smsText = GUI.TextField(new Rect(x, inputY + 28 * S, w - 290 * S, 52 * S), smsText ?? "", 300, TF(18));
            if (tl.Recording)
            {
                GUI.color = new Color(1f, 0.4f, 0.4f);
                if (Btn(new Rect(x + w - 284 * S, inputY + 28 * S, 144 * S, 52 * S), "GÖNDER " + Mathf.CeilToInt(tl.RecSeconds) + "sn", St(sBtn, 14))) { string er = tl.StopRecord(selId, selName, true); if (er != null) Msg(er); else smsScroll = new Vector2(0, 1e6f); }
                GUI.color = Color.white;
            }
            else if (Btn(new Rect(x + w - 284 * S, inputY + 28 * S, 144 * S, 52 * S), "SES", St(sBtn, 16))) { string er = tl.StartRecord(); if (er != null) Msg(er); }
            if (Btn(new Rect(x + w - 134 * S, inputY + 28 * S, 134 * S, 52 * S), "GÖNDER", St(sBtn, 17)))
            {
                string r = Telefon.I.SendSms(selId, selName, smsText);
                if (r != null) Msg(r); else { smsText = ""; smsScroll = new Vector2(0, 1e6f); }
            }
        }

        // ---------------------------------------------------------------- Telefon (arama)
        static string Dur(float s) { int t = (int)s; return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }

        void CallPage(Game g, float x, float y, float w, Rect a)
        {
            Telefon t = Telefon.I;
            if (t == null) return;
            if (t.call != Telefon.CallState.Idle)
            {
                // arama ekrani
                float cy = y + 30 * S;
                GUI.color = new Color(0.2f, 0.75f, 0.35f); GUI.DrawTexture(new Rect(a.center.x - 70 * S, cy, 140 * S, 140 * S), tDisc); GUI.color = Color.white;
                Shadow(new Rect(a.center.x - 70 * S, cy, 140 * S, 140 * S), string.IsNullOrEmpty(t.callName) ? "?" : t.callName.Substring(0, 1).ToUpperInvariant(), St(sCenter, 60), Color.white);
                cy += 156 * S;
                Shadow(new Rect(x, cy, w, 44 * S), t.callName, St(sCenter, 30), Color.white); cy += 46 * S;
                string st = t.call == Telefon.CallState.Active ? Dur(t.callT) : t.call == Telefon.CallState.Incoming ? Loc.T("arıyor...") : Loc.T("Çalıyor...");
                Shadow(new Rect(x, cy, w, 34 * S), st, St(sCenter, 22, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.8f)); cy += 40 * S;
                if (!string.IsNullOrEmpty(Sesli.error)) { Shadow(new Rect(x, cy, w, 50 * S), Sesli.error, St(sCenter, 16, -1, (int)FontStyle.Normal, 1), new Color(1f, 0.6f, 0.4f)); cy += 52 * S; }
                else if ((t.call == Telefon.CallState.Active || t.call == Telefon.CallState.Outgoing) && !string.IsNullOrEmpty(Sesli.durum)) { Shadow(new Rect(x, cy, w, 50 * S), Sesli.durum, St(sCenter, 16, -1, (int)FontStyle.Normal, 1), Sesli.joined ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.85f, 0.4f)); cy += 52 * S; }
                Shadow(new Rect(x, cy, w, 44 * S), "gönderilen: " + (string.IsNullOrEmpty(Arkadas.lastCtl) ? "-" : Arkadas.lastCtl) + "  |  gelen(" + t.rxCount + "): " + (string.IsNullOrEmpty(t.rxInfo) ? "-" : t.rxInfo), St(sCenter, 13, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.45f)); cy += 46 * S;
                if (t.call == Telefon.CallState.Active && t.callerPays)
                    Shadow(new Rect(x, cy, w, 30 * S), Telefon.Unlimited ? Loc.T("Sınırsız paket") : Telefon.Seconds > 0 ? Loc.T("Kalan dakika:") + " " + Mathf.CeilToInt(Telefon.Seconds / 60f) : Loc.T("Dakikası") + " " + Util.Money(Telefon.MinutePrice), St(sCenter, 15, -1, (int)FontStyle.Normal), new Color(1f, 0.8f, 0.4f));
                float by = Bottom(a) - 120 * S;
                if (t.call == Telefon.CallState.Incoming)
                {
                    if (Btn(new Rect(x, by, w * 0.48f, 100 * S), "AÇ", St(sBtn, 26))) t.Answer();
                    if (Btn(new Rect(x + w * 0.52f, by, w * 0.48f, 100 * S), "REDDET", St(sBtn, 24))) t.Reject();
                }
                else
                {
                    float bw = (w - 20 * S) / 3f;
                    if (t.call == Telefon.CallState.Active)
                    {
                        if (Btn(new Rect(x, by, bw, 100 * S), t.muted ? "SESİ\nAÇ" : "SESSİZ", St(sBtn, 18))) t.ToggleMute();
                        if (Btn(new Rect(x + bw + 10 * S, by, bw, 100 * S), t.speaker ? "HOPARLÖR\nAÇIK" : "HOPARLÖR\nKAPALI", St(sBtn, 16))) t.ToggleSpeaker();
                    }
                    GUI.color = new Color(1f, 0.45f, 0.45f);
                    if (Btn(new Rect(x + (bw + 10 * S) * 2, by, bw, 100 * S), "KAPAT", St(sBtn, 22))) t.HangUp();
                    GUI.color = Color.white;
                }
                return;
            }
            if (NeedSignIn(x, y, w)) return;
            // rehber
            Shadow(new Rect(x, y, w * 0.62f, 30 * S), Telefon.Unlimited ? Loc.T("Dakika: sınırsız") : Loc.T("Kalan dakika:") + " " + Mathf.FloorToInt(Telefon.Seconds / 60f), St(sLeft, 16), new Color(1f, 0.8f, 0.4f));
            if (Btn(new Rect(x + w * 0.62f, y - 4 * S, w * 0.38f, 40 * S), Telefon.CallsOn ? "ARAMALAR: AÇIK" : "ARAMALAR: KAPALI", St(sBtn, 13))) Telefon.CallsOn = !Telefon.CallsOn;
            y += 44 * S;
            if (!string.IsNullOrEmpty(t.callMsg)) { Status(t.callMsg, x, y, w); y += 34 * S; }
            Shadow(new Rect(x, y, w, 40 * S), "Sadece arkadaşlarını ve aynı odadaki oyuncuları arayabilirsin. Arayan öder.", St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.6f));
            y += 44 * S;
            List<Arkadas.Kisi> cs = Arkadas.Contacts();
            float rowH = 70 * S;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, cs.Count) * rowH);
            scrollP = DragScroll(view, scrollP, content);
            if (cs.Count == 0) Shadow(new Rect(0, 0, content.width, 80 * S), "Rehberin boş. Arkadaşlar uygulamasından arkadaş ekle.", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
            for (int i = 0; i < cs.Count; i++)
            {
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                RoundBox(row, new Color(1, 1, 1, 0.07f));
                GUI.color = cs[i].online ? new Color(0.3f, 0.95f, 0.45f) : new Color(1, 1, 1, 0.3f);
                GUI.DrawTexture(new Rect(row.x + 10 * S, row.center.y - 7 * S, 14 * S, 14 * S), tDisc); GUI.color = Color.white;
                Shadow(new Rect(row.x + 32 * S, row.y, row.width - 160 * S, row.height), cs[i].name, St(sLeft, 19, (int)TextAnchor.MiddleLeft), Color.white);
                if (Btn(new Rect(row.xMax - 120 * S, row.y + 6 * S, 116 * S, row.height - 12 * S), "☎ ARA", St(sBtn, 16))) { string r = t.Dial(cs[i].id, cs[i].name); if (r != null) Msg(r); }
            }
            GUI.EndScrollView();
        }

        /// <summary>Gelen arama karti ve kucuk arama gostergesi (telefon kapaliyken).</summary>
        void CallOverlay(Game g)
        {
            Telefon t = Telefon.I;
            Telefon.cardRect = new Rect(-1, -1, 0, 0);
            if (t == null || g.state == GameState.Title) return;
            if (t.call == Telefon.CallState.Incoming && g.state != GameState.Phone)
            {
                Rect r = new Rect(W * 0.5f - 320 * S, H * 0.14f, 640 * S, 150 * S);
                Telefon.cardRect = r; FareGerek();
                RoundBox(r, new Color(0.06f, 0.08f, 0.1f, 0.95f));
                Shadow(new Rect(r.x + 20 * S, r.y + 10 * S, r.width - 40 * S, 40 * S), t.callName, St(sLeft, 28), Color.white);
                Shadow(new Rect(r.x + 20 * S, r.y + 48 * S, r.width - 40 * S, 30 * S), Loc.T("arıyor...") + "  (ZıpHat)", St(sLeft, 18, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.75f));
                if (Btn(new Rect(r.x + 20 * S, r.y + 86 * S, r.width * 0.45f - 20 * S, 54 * S), "AÇ", St(sBtn, 22))) { t.Answer(); phonePage = 13; g.SetState(GameState.Phone); }
                if (Btn(new Rect(r.x + r.width * 0.55f, r.y + 86 * S, r.width * 0.45f - 20 * S, 54 * S), "REDDET", St(sBtn, 22))) t.Reject();
                return;
            }
            if ((t.call == Telefon.CallState.Active || t.call == Telefon.CallState.Outgoing) && g.state != GameState.Phone)
            {
                Rect r = new Rect(W * 0.5f - 200 * S, 10 * S, 400 * S, 58 * S);
                Telefon.cardRect = r; DugmeVar();
                RoundBox(r, new Color(0.15f, 0.6f, 0.3f, 0.92f));
                string st = t.call == Telefon.CallState.Active ? Dur(t.callT) : Loc.T("Çalıyor...");
                Shadow(new Rect(r.x + 16 * S, r.y, r.width - 140 * S, r.height), "☎ " + t.callName + "  " + st, St(sLeft, 18, (int)TextAnchor.MiddleLeft, -1, 0), Color.white);
                if (Btn(new Rect(r.xMax - 118 * S, r.y + 6 * S, 110 * S, r.height - 12 * S), "KAPAT", St(sBtn, 16))) t.HangUp();
                else if (GUI.Button(new Rect(r.x, r.y, r.width - 124 * S, r.height), "", GUIStyle.none)) { phonePage = 13; g.SetState(GameState.Phone); }
                return;
            }
            if (t.call == Telefon.CallState.Idle && !string.IsNullOrEmpty(t.callMsg) && g.state == GameState.Playing)
            {
                Rect r = new Rect(W * 0.5f - 260 * S, 10 * S, 520 * S, 50 * S);
                RoundBox(r, new Color(0.08f, 0.09f, 0.12f, 0.9f));
                Shadow(r, "☎ " + Loc.T(t.callMsg), St(sCenter, 17), Color.white);
            }
        }

        // ---------------------------------------------------------------- ZipHat
        void ZipHatPage(Game g, float x, float y, float w, Rect a)
        {
            ZipBars(new Rect(x + 4 * S, y + 4 * S, 50 * S, 44 * S), 4, true);
            Shadow(new Rect(x + 70 * S, y, w - 70 * S, 52 * S), "ZıpHat", St(sLeft, 38), new Color(1f, 0.6f, 0.2f));
            y += 60 * S;
            RoundBox(new Rect(x, y, w, 110 * S), new Color(1, 1, 1, 0.08f));
            if (Telefon.Unlimited)
                Shadow(new Rect(x + 14 * S, y + 8 * S, w - 28 * S, 30 * S), Loc.T("Sınırsız paket aktif, kalan:") + " " + Kurucu.Kalan(Telefon.UnlimitedUntil), St(sLeft, 17), new Color(0.5f, 1f, 0.6f));
            Shadow(new Rect(x + 14 * S, y + 40 * S, w - 28 * S, 30 * S), Loc.T("Dakika:") + " " + Mathf.FloorToInt(Telefon.Seconds / 60f) + "     SMS: " + Telefon.Sms, St(sLeft, 20), Color.white);
            Shadow(new Rect(x + 14 * S, y + 74 * S, w - 28 * S, 30 * S), Loc.T("Cebindeki:") + " " + Util.Money(g.money), St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.75f));
            y += 120 * S;
            for (int i = 0; i < Telefon.Paketler.Length; i++)
            {
                Telefon.Paket p = Telefon.Paketler[i];
                Rect r = new Rect(x, y, w, 72 * S);
                RoundBox(r, new Color(0.95f, 0.45f, 0.15f, 0.18f));
                Shadow(new Rect(r.x + 14 * S, r.y + 4 * S, r.width * 0.6f, 32 * S), p.name, St(sLeft, 20), Color.white);
                string d = p.unlimited ? Loc.T("24 saat sınırsız dakika ve SMS") : (p.min > 0 ? p.min + " " + Loc.T("dk") + " + " : "") + p.sms + " SMS";
                Shadow(new Rect(r.x + 14 * S, r.y + 36 * S, r.width * 0.6f, 30 * S), d, St(sLeft, 15, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.75f));
                if (Btn(new Rect(r.xMax - 190 * S, r.y + 10 * S, 180 * S, r.height - 20 * S), Util.Money(p.price), St(sBtn, 16))) Msg(Telefon.Buy(i));
                y += 80 * S;
                if (y > Bottom(a) - 70 * S) break;
            }
            Shadow(new Rect(x, y, w, 60 * S), "Paketsiz: SMS " + Util.Money(Telefon.SmsPrice) + ", arama dakikası " + Util.Money(Telefon.MinutePrice) + ". Arayan ve mesajı atan öder. Oda sohbeti bedava.", St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.6f));
        }

        // ---------------------------------------------------------------- ZipMarket
        void MarketPage(Game g, float x, float y, float w, Rect a)
        {
            RoundBox(new Rect(x, y, w, 60 * S), new Color(1f, 0.3f, 0.2f, 0.25f));
            Shadow(new Rect(x + 12 * S, y + 2 * S, w - 24 * S, 56 * S), "⚠ Para isteyen, \"paranı katlarız\" diyen uygulamalara gerçek hayatta da asla güvenme!", St(sLeft, 14, (int)TextAnchor.MiddleLeft, -1, 1), new Color(1f, 0.85f, 0.75f));
            y += 68 * S;
            float rowH = 84 * S;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            Rect content = new Rect(0, 0, w - 20 * S, ZipMarket.Apps.Length * rowH);
            scrollP = DragScroll(view, scrollP, content);
            for (int i = 0; i < ZipMarket.Apps.Length; i++)
            {
                ZipMarket.App ap = ZipMarket.Apps[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 8 * S);
                RoundBox(row, new Color(1, 1, 1, 0.07f));
                Rect ic = new Rect(row.x + 8 * S, row.y + 8 * S, row.height - 16 * S, row.height - 16 * S);
                RoundBox(ic, ap.color);
                Shadow(ic, ap.glyph, St(sCenter, 26), Color.white);
                Shadow(new Rect(ic.xMax + 12 * S, row.y + 4 * S, row.width - ic.width - 200 * S, 30 * S), ap.name, St(sLeft, 18, -1, -1, 0), Color.white);
                Shadow(new Rect(ic.xMax + 12 * S, row.y + 34 * S, row.width - ic.width - 200 * S, 40 * S), ap.desc + "  ★" + ap.stars.ToString("0.0"), St(sLeft, 13, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f));
                bool inst = ZipMarket.Installed(ap.id);
                if (!inst) { if (Btn(new Rect(row.xMax - 150 * S, row.y + 16 * S, 140 * S, row.height - 32 * S), "YÜKLE", St(sBtn, 16))) { ZipMarket.Install(ap.id); Msg(Loc.T(ap.name) + " " + Loc.T("yüklendi, ana ekranda.")); } }
                else
                {
                    if (Btn(new Rect(row.xMax - 150 * S, row.y + 6 * S, 140 * S, 32 * S), "AÇ", St(sBtn, 14))) { mktApp = i; phonePage = 16; }
                    if (Btn(new Rect(row.xMax - 150 * S, row.y + 42 * S, 140 * S, 30 * S), "KALDIR", St(sBtn, 12))) ZipMarket.Uninstall(ap.id);
                }
            }
            GUI.EndScrollView();
        }

        void MarketAppPage(Game g, float x, float y, float w, Rect a)
        {
            if (mktApp < 0 || mktApp >= ZipMarket.Apps.Length) { phonePage = 15; return; }
            ZipMarket.App ap = ZipMarket.Apps[mktApp];
            Shadow(new Rect(x, y, w, 36 * S), ap.name, St(sLeft, 24), ap.color);
            y += 44 * S;
            ZipMarket.Draw(this, g, ap, new Rect(x, y, w, Bottom(a) - y));
        }

        // ZipMarket uygulamalarinin cizimi icin yardimcilar
        public float Sc { get { return S; } }
        public void UiText(Rect r, string t, float size, Color c, bool bold = false) { Shadow(r, t, St(sLeft, size, -1, bold ? (int)FontStyle.Bold : (int)FontStyle.Normal, 1), c); }
        public void UiCenter(Rect r, string t, float size, Color c) { Shadow(r, t, St(sCenter, size), c); }
        public bool UiBtn(Rect r, string t, float size) { return Btn(r, t, St(sBtn, size)); }
        public void UiBox(Rect r, Color c) { RoundBox(r, c); }
        public string UiField(Rect r, string v, int max) { return GUI.TextField(r, v ?? "", max, TF(20)); }
        public void UiMsg(string m) { Msg(m); }

        // ---------------------------------------------------------------- Kurucuya Yaz
        void LetterPage(Game g, float x, float y, float w, Rect a)
        {
            if (NeedSignIn(x, y, w)) return;
            Kurucu k = Kurucu.I;
            if (k == null) return;
            Shadow(new Rect(x, y, w, 64 * S), "Oyunun yapımcısına (ceyo0134) arkadaş olmadan yaz: hata, fikir, şikâyet. Günde en fazla 3 mesaj.", St(sLeft, 15, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.75f));
            y += 66 * S;
            letterText = GUI.TextArea(new Rect(x, y, w, 110 * S), letterText ?? "", 400, new GUIStyle(GUI.skin.textArea) { fontSize = (int)(18 * S * Ayarlar.TextScale), wordWrap = true });
            y += 116 * S;
            if (Btn(new Rect(x, y, w, 54 * S), k.busy ? "GÖNDERİLİYOR..." : "GÖNDER", St(sBtn, 19)) && !k.busy) { k.Write(letterText); if (k.status == "Gönderiliyor...") letterText = ""; }
            y += 60 * S;
            Status(k.status, x, y, w); y += 40 * S;
            Shadow(new Rect(x, y, w, 28 * S), "Mesajların", St(sLeft, 18), Color.white); y += 32 * S;
            float rowH = 92 * S;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, k.myLetters.Count) * rowH);
            scrollP = DragScroll(view, scrollP, content);
            if (k.myLetters.Count == 0) Shadow(new Rect(0, 0, content.width, 40 * S), "Henüz mesaj göndermedin.", St(sLeft, 15, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
            for (int i = 0; i < k.myLetters.Count; i++)
            {
                Kurucu.Mektup m = k.myLetters[k.myLetters.Count - 1 - i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                RoundBox(row, new Color(1, 1, 1, 0.07f));
                Shadow(new Rect(row.x + 10 * S, row.y + 4 * S, row.width - 20 * S, 40 * S), m.text, St(sLeft, 14, -1, (int)FontStyle.Normal, 1), Color.white);
                Shadow(new Rect(row.x + 10 * S, row.y + 46 * S, row.width - 20 * S, 40 * S), string.IsNullOrEmpty(m.cevap) ? Loc.T("Cevap bekleniyor...") : Loc.T("Kurucu:") + " " + m.cevap, St(sLeft, 14, -1, -1, 1), string.IsNullOrEmpty(m.cevap) ? new Color(1, 1, 1, 0.5f) : new Color(1f, 0.85f, 0.35f));
            }
            GUI.EndScrollView();
        }

        // ---------------------------------------------------------------- Profil karti + basarimlar
        int profTab;

        /// <summary>Profil karti: ad, seviye, istatistik, rozetler. Ana menude de kullanilir.</summary>
        public void ProfileCard(Rect r, Game g)
        {
            RoundBox(r, new Color(0.06f, 0.07f, 0.1f, 0.92f));
            RoundBox(new Rect(r.x, r.y, r.width, 6 * S), new Color(1f, 0.55f, 0.15f));
            string nm = Account.SignedIn ? Account.I.username : Loc.T("Misafir");
            float s = r.height / (160 * S);
            GUI.color = new Color(1f, 0.55f, 0.15f); GUI.DrawTexture(new Rect(r.x + 14 * S, r.y + 18 * S * s, 70 * S * s, 70 * S * s), tDisc); GUI.color = Color.white;
            Shadow(new Rect(r.x + 14 * S, r.y + 18 * S * s, 70 * S * s, 70 * S * s), Basarim.Level.ToString(), St(sCenter, 30 * s), Color.white);
            Shadow(new Rect(r.x + 98 * S, r.y + 14 * S * s, r.width - 110 * S, 34 * S * s), (Account.SignedIn && Account.I.IsFounder ? "★ " : "") + nm, St(sLeft, 22 * s, -1, -1, 0), Color.white);
            Shadow(new Rect(r.x + 98 * S, r.y + 46 * S * s, r.width - 110 * S, 24 * S * s), Loc.T("Seviye") + " " + Basarim.Level + "  ·  " + Basarim.Unlocked + "/" + Basarim.All.Length + " " + Loc.T("başarım"), St(sLeft, 14 * s, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.75f));
            Box(new Rect(r.x + 98 * S, r.y + 74 * S * s, r.width - 112 * S, 8 * S * s), new Color(1, 1, 1, 0.12f));
            Box(new Rect(r.x + 98 * S, r.y + 74 * S * s, (r.width - 112 * S) * Basarim.LevelProgress, 8 * S * s), new Color(1f, 0.7f, 0.2f));
            string fav = Basarim.Favorite();
            Shadow(new Rect(r.x + 14 * S, r.y + 100 * S * s, r.width - 28 * S, 24 * S * s), Loc.T("Favori:") + " " + (fav == "" ? "-" : fav) + (Atolye.Licensed ? "  ·  " + Loc.T("Ehliyetli") : ""), St(sLeft, 14 * s, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.75f));
            Shadow(new Rect(r.x + 14 * S, r.y + 124 * S * s, r.width - 28 * S, 24 * S * s), Mathf.RoundToInt(Basarim.Value("km")) + " km  ·  ★ " + Bolumler.TotalStars + "  ·  " + Util.Money(g != null ? g.money : 0), St(sLeft, 14 * s, -1, (int)FontStyle.Normal, 0), new Color(1f, 0.85f, 0.4f));
        }

        void ProfilePage(Game g, float x, float y, float w, Rect a)
        {
            ProfileCard(new Rect(x, y, w, 160 * S), g);
            y += 170 * S;
            string[] tabs = { "BAŞARIMLAR", "GİZLİ ARABALAR" };
            float tw = w / 2f;
            for (int i = 0; i < 2; i++)
            {
                Rect tr = new Rect(x + i * tw + 2 * S, y, tw - 4 * S, 40 * S);
                if (profTab == i) RoundBox(new Rect(tr.x - 2 * S, tr.y - 2 * S, tr.width + 4 * S, tr.height + 4 * S), new Color(1f, 0.55f, 0.15f));
                if (Btn(tr, tabs[i], St(sBtn, 14))) { profTab = i; scrollP = Vector2.zero; }
            }
            y += 48 * S;
            float rowH = 62 * S;
            int n = profTab == 0 ? Basarim.All.Length : SuperAv.Avlar.Length;
            Rect view = new Rect(x, y, w, Bottom(a) - y);
            Rect content = new Rect(0, 0, w - 20 * S, n * rowH);
            scrollP = DragScroll(view, scrollP, content);
            for (int i = 0; i < n; i++)
            {
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                if (profTab == 0)
                {
                    Basarim.B b = Basarim.All[i];
                    bool has = Basarim.Has(b.id);
                    RoundBox(row, has ? new Color(1f, 0.7f, 0.2f, 0.22f) : new Color(1, 1, 1, 0.05f));
                    Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 130 * S, 28 * S), (has ? "★ " : "☆ ") + Loc.T(b.name), St(sLeft, 17, -1, -1, 0), has ? new Color(1f, 0.85f, 0.4f) : Color.white);
                    Shadow(new Rect(row.x + 10 * S, row.y + 30 * S, row.width - 130 * S, 24 * S), Loc.T(b.desc), St(sLeft, 13, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.6f));
                    float pr = Mathf.Clamp01(Basarim.Value(b.key) / b.need);
                    Shadow(new Rect(row.xMax - 120 * S, row.y, 110 * S, row.height), has ? Loc.T("TAMAM") : "%" + Mathf.FloorToInt(pr * 100), St(sCenter, 15), has ? new Color(0.5f, 1f, 0.6f) : new Color(1, 1, 1, 0.6f));
                }
                else
                {
                    SuperAv.Av av = SuperAv.Avlar[i];
                    bool f = SuperAv.Found(av.def.model);
                    RoundBox(row, f ? new Color(0.3f, 0.9f, 0.4f, 0.2f) : new Color(1, 1, 1, 0.05f));
                    Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 20 * S, 28 * S), f ? av.def.name : "? ? ?", St(sLeft, 17, -1, -1, 0), f ? new Color(0.6f, 1f, 0.7f) : Color.white);
                    Shadow(new Rect(row.x + 10 * S, row.y + 30 * S, row.width - 20 * S, 24 * S), f ? Loc.T("Bulundu! Garajında.") : Loc.T(av.hint), St(sLeft, 13, -1, (int)FontStyle.Normal, 0), new Color(1, 1, 1, 0.65f));
                }
            }
            GUI.EndScrollView();
        }

        // ---------------------------------------------------------------- Etkinlik (online sosyal)
        int evTab, aucIdx, aucPrice = 10000;

        void EventPage(Game g, float x, float y, float w, Rect a)
        {
            OnlineSosyal o = OnlineSosyal.I;
            if (o == null) return;
            string[] tabs = { "KONVOY", "YARIŞMA", "BAHİS/MÜZ.", "GARAJ" };
            float tw = w / 4f;
            for (int i = 0; i < 4; i++)
            {
                Rect tr = new Rect(x + i * tw + 2 * S, y, tw - 4 * S, 40 * S);
                if (evTab == i) RoundBox(new Rect(tr.x - 2 * S, tr.y - 2 * S, tr.width + 4 * S, tr.height + 4 * S), new Color(0.9f, 0.3f, 0.55f));
                if (Btn(tr, tabs[i], St(sBtn, 12))) evTab = i;
            }
            y += 50 * S;
            GUIStyle info = St(sLeft, 15, -1, (int)FontStyle.Normal, 1);
            if (evTab != 3 && !Online.InRoom) { Shadow(new Rect(x, y, w, 60 * S), "Bu etkinlikler için bir online odaya gir.", info, new Color(1, 1, 1, 0.8f)); return; }
            if (evTab == 0)
            {
                Shadow(new Rect(x, y, w, 70 * S), "Konvoy kur, odadakiler katılsın. Liderin 90 m yakınında birlikte sürdükçe her dakika Cenox kazanırsınız.", info, new Color(1, 1, 1, 0.75f)); y += 76 * S;
                if (o.convoyLeader == "") { if (Btn(new Rect(x, y, w, 60 * S), "KONVOY KUR", St(sBtn, 20))) o.StartConvoy(); }
                else
                {
                    Shadow(new Rect(x, y, w, 30 * S), o.convoyLeader == Account.I.playerId ? Loc.T("Lider sensin. Üye:") + " " + o.convoyMembers.Count : Loc.T("Lider:") + " " + o.convoyLeaderName, St(sLeft, 18), Color.white); y += 40 * S;
                    if (Btn(new Rect(x, y, w, 60 * S), o.convoyLeader == Account.I.playerId ? "KONVOYU DAĞIT" : "KONVOYDAN AYRIL", St(sBtn, 18))) o.LeaveConvoy();
                }
            }
            else if (evTab == 1)
            {
                Shadow(new Rect(x, y, w, 70 * S), "Araba güzellik yarışması: herkes buluşma alanına gelsin, 75 saniye boyunca arabalara 1-5 yıldız verin. Kazanan 2.000 Cenox alır.", info, new Color(1, 1, 1, 0.75f)); y += 76 * S;
                if (!o.votingOpen && Btn(new Rect(x, y, w, 60 * S), "YARIŞMAYI BAŞLAT", St(sBtn, 20))) { o.StartContest(); g.SetState(GameState.Playing); return; }
                if (o.votingOpen) Shadow(new Rect(x, y, w, 30 * S), Loc.T("Oylama sürüyor:") + " " + Mathf.CeilToInt(o.voteT) + " sn", St(sLeft, 18), new Color(1f, 0.8f, 0.4f));
                y += 70 * S;
                if (!string.IsNullOrEmpty(o.lastResult)) Shadow(new Rect(x, y, w, 120 * S), o.lastResult, info, Color.white);
            }
            else if (evTab == 2)
            {
                Shadow(new Rect(x, y, w, 30 * S), Loc.T("Yarış bahsi · Havuz:") + " " + Util.Money(o.pot), St(sLeft, 18), Color.white); y += 34 * S;
                Shadow(new Rect(x, y, w, 40 * S), "Online yarışın geri sayımında bahis yap; yarışı kazanan havuzu alır.", info, new Color(1, 1, 1, 0.7f)); y += 44 * S;
                int[] bets = { 1000, 5000, 20000 };
                float bw2 = (w - 20 * S) / 3f;
                for (int i = 0; i < 3; i++) if (Btn(new Rect(x + i * (bw2 + 10 * S), y, bw2, 50 * S), Util.Money(bets[i]).Replace(" Cenox", ""), St(sBtn, 16))) Msg(o.Bet(bets[i]));
                y += 66 * S;
                Shadow(new Rect(x, y, w, 30 * S), "Müzayede (arabanı sat)", St(sLeft, 18), Color.white); y += 34 * S;
                List<CarDef> own = Shops.OwnedCars();
                own.RemoveAll(d => SuperAv.Is(d.model));
                if (own.Count == 0) { Shadow(new Rect(x, y, w, 30 * S), "Satacak araban yok.", info, Color.white); return; }
                aucIdx = Mathf.Clamp(aucIdx, 0, own.Count - 1);
                if (Btn(new Rect(x, y, 60 * S, 46 * S), "<", St(sBtn, 18))) aucIdx = (aucIdx - 1 + own.Count) % own.Count;
                Shadow(new Rect(x + 66 * S, y, w - 132 * S, 46 * S), own[aucIdx].name, St(sCenter, 16), Color.white);
                if (Btn(new Rect(x + w - 60 * S, y, 60 * S, 46 * S), ">", St(sBtn, 18))) aucIdx = (aucIdx + 1) % own.Count;
                y += 52 * S;
                if (Btn(new Rect(x, y, 60 * S, 46 * S), "−", St(sBtn, 18))) aucPrice = Mathf.Max(1000, aucPrice - 5000);
                Shadow(new Rect(x + 66 * S, y, w - 132 * S, 46 * S), Loc.T("Başlangıç:") + " " + Util.Money(aucPrice), St(sCenter, 16), new Color(1f, 0.85f, 0.4f));
                if (Btn(new Rect(x + w - 60 * S, y, 60 * S, 46 * S), "+", St(sBtn, 18))) aucPrice += 5000;
                y += 52 * S;
                if (Btn(new Rect(x, y, w, 56 * S), "MÜZAYEDEYİ BAŞLAT", St(sBtn, 18))) { string r = o.StartAuction(own[aucIdx].model, aucPrice); Msg(r ?? Loc.T("Müzayede başladı! 60 saniye.")); }
            }
            else
            {
                Shadow(new Rect(x, y, w, 30 * S), string.IsNullOrEmpty(o.visitName) ? Loc.T("Arkadaşlar > ⋯ > GARAJ ile bir arkadaşının garajını aç.") : o.visitName + " " + Loc.T("garajı"), St(sLeft, 18, -1, -1, 1), Color.white); y += 40 * S;
                if (!string.IsNullOrEmpty(o.visitStatus)) { Shadow(new Rect(x, y, w, 40 * S), o.visitStatus, info, new Color(1f, 0.8f, 0.4f)); y += 44 * S; }
                foreach (string c in o.visitCars)
                {
                    if (y > Bottom(a) - 40 * S) break;
                    RoundBox(new Rect(x, y, w, 40 * S), new Color(1, 1, 1, 0.07f));
                    Shadow(new Rect(x + 12 * S, y, w - 24 * S, 40 * S), c, St(sLeft, 15, (int)TextAnchor.MiddleLeft, -1, 0), Color.white);
                    y += 46 * S;
                }
            }
        }

        // ---------------------------------------------------------------- Isler
        void JobsPage(Game g, float x, float y, float w, Rect a)
        {
            Isler j = Isler.I;
            if (j == null) return;
            if (j.job != Isler.Job.None)
            {
                Shadow(new Rect(x, y, w, 34 * S), Isler.Names[(int)j.job], St(sLeft, 24), new Color(1f, 0.85f, 0.35f)); y += 40 * S;
                Shadow(new Rect(x, y, w, 30 * S), Loc.T("Tamamlanan:") + " " + j.done + "    " + Loc.T("Kazanç:") + " " + Util.Money(j.earned), St(sLeft, 18), Color.white); y += 40 * S;
                Shadow(new Rect(x, y, w, 60 * S), Missions.I != null ? Missions.I.objective : "", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.8f)); y += 70 * S;
                if (Btn(new Rect(x, y, w, 60 * S), "İŞİ BIRAK", St(sBtn, 20))) j.Quit();
                return;
            }
            {
                Rect kr = new Rect(x, y, w, 96 * S);
                RoundBox(kr, new Color(0.2f, 0.6f, 1f, 0.2f));
                Shadow(new Rect(kr.x + 12 * S, kr.y + 4 * S, kr.width - 160 * S, 30 * S), Loc.T("Ehliyet kursu") + (Atolye.Licensed ? " ✓" : ""), St(sLeft, 20), Color.white);
                Shadow(new Rect(kr.x + 12 * S, kr.y + 36 * S, kr.width - 160 * S, 56 * S), Loc.T("Slalom, park ve hız sınavı. Bedava, 5.000 Cenox ödül. Mavi ışık huzmesini takip et."), St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
                if (Btn(new Rect(kr.xMax - 140 * S, kr.y + 18 * S, 130 * S, 60 * S), "GPS", St(sBtn, 18)))
                {
                    g.waypoint = Atolye.KursC; g.hasWaypoint = true; g.wpDirectPt = Atolye.KursC; g.wpLabel = Loc.T("Ehliyet kursu");
                    g.SetState(GameState.Playing); g.Message(Loc.T("GPS: Ehliyet kursu"), 2f); return;
                }
                y += 104 * S;
            }
            Shadow(new Rect(x, y, w, 50 * S), "Bir meslek seç: iş aracı yanına gelir, hedefler haritada görünür.", St(sLeft, 15, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
            y += 54 * S;
            for (int i = 1; i < Isler.Names.Length; i++)
            {
                Rect r = new Rect(x, y, w, 108 * S);
                RoundBox(r, new Color(0.35f, 0.7f, 0.3f, 0.18f));
                Shadow(new Rect(r.x + 12 * S, r.y + 4 * S, r.width - 150 * S, 30 * S), Isler.Names[i], St(sLeft, 20), Color.white);
                Shadow(new Rect(r.x + 12 * S, r.y + 36 * S, r.width - 150 * S, 68 * S), Isler.Descs[i], St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
                if (Btn(new Rect(r.xMax - 130 * S, r.y + 24 * S, 120 * S, 60 * S), "BAŞLA", St(sBtn, 18)))
                {
                    string res = j.Start_((Isler.Job)i);
                    if (res != null) Msg(res); else { g.SetState(GameState.Playing); return; }
                }
                y += 116 * S;
                if (y > Bottom(a) - 110 * S) break;
            }
        }

        // ---------------------------------------------------------------- Cenox gonder
        void CenoxPage(Game g, float x, float y, float w, Rect a)
        {
            if (NeedSignIn(x, y, w)) return;
            Shadow(new Rect(x, y, w, 34 * S), Loc.T("Alıcı:") + " " + selName, St(sLeft, 22), Color.white); y += 40 * S;
            Shadow(new Rect(x, y, w, 30 * S), Loc.T("Cebindeki:") + " " + Util.Money(g.money), St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1f, 0.8f, 0.4f)); y += 40 * S;
            cenoxText = GUI.TextField(new Rect(x, y, w, 56 * S), cenoxText ?? "", 7, TF(24));
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (char ch in cenoxText) if (char.IsDigit(ch)) sb.Append(ch);
            cenoxText = sb.ToString();
            y += 64 * S;
            int[] pre = { 1000, 10000, 100000 };
            float pw = (w - 20 * S) / 3f;
            for (int i = 0; i < 3; i++) if (Btn(new Rect(x + i * (pw + 10 * S), y, pw, 52 * S), Util.Money(pre[i]).Replace(" Cenox", ""), St(sBtn, 16))) cenoxText = pre[i].ToString();
            y += 62 * S;
            int n; int.TryParse(cenoxText, out n);
            if (Btn(new Rect(x, y, w, 64 * S), Loc.T("GÖNDER") + "  " + Util.Money(n), St(sBtn, 20))) { string r = Telefon.SendCenox(selId, selName, n); Msg(r); if (r != null && r.Contains(Loc.T("gönderildi."))) cenoxText = ""; }
            y += 74 * S;
            Shadow(new Rect(x, y, w, 60 * S), "Cenox cebinden gider. Gönderilen para geri alınamaz; sadece güvendiğin arkadaşlarına gönder.", St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.6f));
        }

        // ---------------------------------------------------------------- Kurucu paneli
        static readonly string[] durNames = { "1 SAAT", "1 GÜN", "7 GÜN", "KALICI" };
        static readonly long[] durSecs = { 3600, 86400, 7 * 86400, -1 };

        void FounderPanel(Game g, float x, float y, float w, Rect a)
        {
            Kurucu k = Kurucu.I;
            Account ac = Account.I;
            if (ac == null || !ac.IsFounder || k == null) return;
            string[] tabs = { "HİLE", "GELEN", "OYUNCU", "YASAK", "SUNUCU" };
            float tw = w / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                Rect tr = new Rect(x + i * tw + 2 * S, y, tw - 4 * S, 40 * S);
                if (founderTab == i) RoundBox(new Rect(tr.x - 2 * S, tr.y - 2 * S, tr.width + 4 * S, tr.height + 4 * S), new Color(0.95f, 0.7f, 0.15f));
                if (Btn(tr, tabs[i], St(sBtn, 13))) { founderTab = i; scrollP = Vector2.zero; replyTo = null; founderSel = null; founderBanSel = null; founderSelPid = ""; if (i == 1 || i == 3) k.LoadInbox(); }
            }
            y += 48 * S;
            Status(k.status, x, y, w); y += 30 * S;
            if (founderTab == 0) { FounderPage(x, y, w, a); return; }
            if (founderSelPid != "") { PunishBox(k, founderSelPid, founderSelName, x, y, w, a); return; }
            if (founderTab == 1)
            {
                if (replyTo != null)
                {
                    Shadow(new Rect(x, y, w, 30 * S), replyTo.name, St(sLeft, 19), new Color(1f, 0.85f, 0.35f)); y += 32 * S;
                    Shadow(new Rect(x, y, w, 90 * S), replyTo.text, St(sLeft, 16, -1, (int)FontStyle.Normal, 1), Color.white); y += 96 * S;
                    replyText = GUI.TextArea(new Rect(x, y, w, 100 * S), replyText ?? "", 300, new GUIStyle(GUI.skin.textArea) { fontSize = (int)(18 * S), wordWrap = true }); y += 108 * S;
                    if (Btn(new Rect(x, y, w * 0.48f, 54 * S), "CEVAPLA", St(sBtn, 17))) { k.Reply(replyTo, replyText); replyText = ""; replyTo = null; }
                    if (Btn(new Rect(x + w * 0.52f, y, w * 0.48f, 54 * S), "CEZA VER", St(sBtn, 17))) { founderSelPid = replyTo.pid; founderSelName = replyTo.name; replyTo = null; }
                    return;
                }
                if (Btn(new Rect(x, y, w, 40 * S), "YENİLE", St(sBtn, 15))) k.LoadInbox();
                y += 46 * S;
                float rowH = 86 * S;
                Rect view = new Rect(x, y, w, Bottom(a) - y);
                Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, k.inbox.Count) * rowH);
                scrollP = DragScroll(view, scrollP, content);
                if (k.inbox.Count == 0) Shadow(new Rect(0, 0, content.width, 40 * S), "Gelen kutusu boş.", St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
                for (int i = 0; i < k.inbox.Count; i++)
                {
                    Kurucu.Mektup m = k.inbox[i];
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    RoundBox(row, string.IsNullOrEmpty(m.cevap) ? new Color(1f, 0.7f, 0.2f, 0.15f) : new Color(1, 1, 1, 0.06f));
                    Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 130 * S, 26 * S), m.name + "  ·  " + Ago(m.ts), St(sLeft, 15, -1, -1, 0), new Color(1f, 0.85f, 0.4f));
                    Shadow(new Rect(row.x + 10 * S, row.y + 28 * S, row.width - 130 * S, 50 * S), m.text, St(sLeft, 14, -1, (int)FontStyle.Normal, 1), Color.white);
                    if (Btn(new Rect(row.xMax - 116 * S, row.y + 8 * S, 110 * S, 34 * S), "AÇ", St(sBtn, 14))) { replyTo = m; replyText = m.cevap ?? ""; }
                    if (Btn(new Rect(row.xMax - 116 * S, row.y + 46 * S, 110 * S, 30 * S), "SİL", St(sBtn, 12))) k.DeleteLetter(m);
                }
                GUI.EndScrollView();
            }
            else if (founderTab == 2)
            {
                if (!Online.InRoom || Online.I == null) { Shadow(new Rect(x, y, w, 80 * S), "Oyuncuları yönetmek için bir online odaya gir. Gelen kutusundaki mesajlardan da ceza verebilirsin.", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.75f)); return; }
                float rowH = 66 * S;
                List<RemotePlayer> rs = new List<RemotePlayer>(Online.I.remotes.Values);
                Rect view = new Rect(x, y, w, Bottom(a) - y);
                Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, rs.Count) * rowH);
                scrollP = DragScroll(view, scrollP, content);
                for (int i = 0; i < rs.Count; i++)
                {
                    RemotePlayer r = rs[i];
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    RoundBox(row, new Color(1, 1, 1, 0.07f));
                    Shadow(new Rect(row.x + 12 * S, row.y, row.width * 0.5f, row.height), r.name, St(sLeft, 18, (int)TextAnchor.MiddleLeft), Color.white);
                    if (Btn(new Rect(row.xMax - 236 * S, row.y + 6 * S, 110 * S, row.height - 12 * S), "AT", St(sBtn, 15))) Online.I.Kick(r.id);
                    if (Btn(new Rect(row.xMax - 120 * S, row.y + 6 * S, 114 * S, row.height - 12 * S), "CEZA", St(sBtn, 15))) { founderSelPid = r.pid; founderSelName = r.name; }
                }
                GUI.EndScrollView();
            }
            else if (founderTab == 3)
            {
                if (Btn(new Rect(x, y, w, 40 * S), "YENİLE", St(sBtn, 15))) k.LoadInbox();
                y += 46 * S;
                float rowH = 78 * S;
                Rect view = new Rect(x, y, w, Bottom(a) - y);
                Rect content = new Rect(0, 0, w - 20 * S, Mathf.Max(1, k.bans.Count) * rowH);
                scrollP = DragScroll(view, scrollP, content);
                if (k.bans.Count == 0) Shadow(new Rect(0, 0, content.width, 40 * S), "Yasaklı ya da susturulmuş kimse yok.", St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
                for (int i = 0; i < k.bans.Count; i++)
                {
                    Kurucu.Yasak b = k.bans[i];
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    RoundBox(row, new Color(1, 1, 1, 0.07f));
                    Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 140 * S, 28 * S), b.name, St(sLeft, 17, -1, -1, 0), Color.white);
                    string d = "";
                    if (b.ban != 0) d += (b.ban < 0 ? Loc.T("Kalıcı yasak") : Loc.T("Yasak:") + " " + Kurucu.Kalan(b.ban)) + "  ";
                    if (b.muteChat != 0) d += Loc.T("Sohbet") + " ";
                    if (b.muteSms != 0) d += "SMS ";
                    if (b.muteCall != 0) d += Loc.T("Arama") + " ";
                    Shadow(new Rect(row.x + 10 * S, row.y + 30 * S, row.width - 140 * S, 40 * S), d + (string.IsNullOrEmpty(b.sebep) ? "" : "· " + b.sebep), St(sLeft, 13, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f));
                    if (Btn(new Rect(row.xMax - 126 * S, row.y + 10 * S, 120 * S, row.height - 20 * S), "DÜZENLE", St(sBtn, 13))) { founderSelPid = b.pid; founderSelName = b.name; }
                }
                GUI.EndScrollView();
            }
            else
            {
                bool on = k.bakim.on;
                Shadow(new Rect(x, y, w, 30 * S), Loc.T("Sunucu durumu:") + " " + (on ? Loc.T("BAKIMDA") : Loc.T("AÇIK")), St(sLeft, 20), on ? new Color(1f, 0.5f, 0.4f) : new Color(0.5f, 1f, 0.6f)); y += 38 * S;
                Shadow(new Rect(x, y, w, 50 * S), "Bakımdayken oyuncular online'a giremez (sen girebilirsin). Oyunun kendisi ve kayıtlar çalışmaya devam eder.", St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
                if (Btn(new Rect(x, y, w, 58 * S), on ? "SUNUCUYU AÇ" : "SUNUCUYU BAKIMA AL", St(sBtn, 18))) k.SetMaintenance(!on, "Kurucu bakım yapıyor, biraz sonra tekrar dene.");
                y += 76 * S;
                Shadow(new Rect(x, y, w, 30 * S), "Duyuru (herkese bildirim gider)", St(sLeft, 18), Color.white); y += 34 * S;
                annText = GUI.TextArea(new Rect(x, y, w, 100 * S), annText ?? "", 200, new GUIStyle(GUI.skin.textArea) { fontSize = (int)(18 * S), wordWrap = true }); y += 108 * S;
                if (Btn(new Rect(x, y, w, 54 * S), "DUYURUYU YAYINLA", St(sBtn, 18))) { k.Announce(annText); annText = ""; }
            }
        }

        void PunishBox(Kurucu k, string pid, string name, float x, float y, float w, Rect a)
        {
            Shadow(new Rect(x, y, w, 34 * S), name, St(sLeft, 22), new Color(1f, 0.85f, 0.35f)); y += 40 * S;
            Shadow(new Rect(x, y, w * 0.3f, 40 * S), "Sebep:", St(sLeft, 16, (int)TextAnchor.MiddleLeft), Color.white);
            banReason = GUI.TextField(new Rect(x + w * 0.3f, y, w * 0.7f, 40 * S), banReason ?? "", 80, TF(16)); y += 48 * S;
            string[] kinds = { "ban", "chat", "sms", "arama" };
            string[] titles = { "ONLINE YASAĞI", "SOHBET SUSTUR", "SMS SUSTUR", "ARAMA SUSTUR" };
            float bw = (w - 40 * S) / 5f;
            for (int i = 0; i < 4; i++)
            {
                Shadow(new Rect(x, y, w, 26 * S), titles[i], St(sLeft, 15), Color.white); y += 28 * S;
                for (int d = 0; d < 4; d++)
                    if (Btn(new Rect(x + d * (bw + 10 * S), y, bw, 44 * S), durNames[d], St(sBtn, 12))) k.Punish(pid, name, kinds[i], durSecs[d], banReason);
                if (Btn(new Rect(x + 4 * (bw + 10 * S), y, bw, 44 * S), "KALDIR", St(sBtn, 12))) k.Punish(pid, name, kinds[i], 0, "");
                y += 52 * S;
                if (y > Bottom(a) - 60 * S) break;
            }
        }
    }
}
