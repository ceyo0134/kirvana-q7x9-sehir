using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Yeni ana menu (NFS tarzi): arkada ana araba donerken sinematik kamera, solda koyu panel ve neon dugmeler,
    /// sagda profil karti ve haberler, altta surum ve online bilgisi. Bolum secme ekrani ve garaj da burada.
    /// </summary>
    public partial class Hud
    {
        float menuIntro;

        /// <summary>Neon cizgili buyuk menu dugmesi.</summary>
        bool NeonBtn(Rect r, string text, Color accent, string badge = null, bool big = false)
        {
            Box(r, new Color(0.03f, 0.035f, 0.05f, 0.82f));
            Box(new Rect(r.x, r.y, 6 * S, r.height), accent);
            Box(new Rect(r.x, r.yMax - 2 * S, r.width, 2 * S), new Color(accent.r, accent.g, accent.b, 0.45f));
            GUIStyle st = St(sBig, big ? 40 : 30, (int)TextAnchor.MiddleLeft);
            Shadow(new Rect(r.x + 26 * S, r.y, r.width - 40 * S, r.height), text, st, Color.white);
            if (!string.IsNullOrEmpty(badge))
            {
                Rect br = new Rect(r.xMax - 92 * S, r.y + r.height * 0.5f - 15 * S, 80 * S, 30 * S);
                Box(br, accent);
                Shadow(br, badge, St(sCenter, 15), Color.black);
            }
            bool b = GUI.Button(r, "", GUIStyle.none);
            if (b) Erisim.Speak(Loc.T(text));
            return b;
        }

        void NfsMenu(Game g)
        {
            menuIntro = Mathf.MoveTowards(menuIntro, 1f, Time.unscaledDeltaTime * (Ayarlar.CalmCamera ? 0.8f : 2.2f));
            float slide = (1f - menuIntro) * -120f * S;
            // sol panel: soldan saga kararan gecis
            for (int i = 0; i < 12; i++)
            {
                float u = i / 11f;
                Box(new Rect(i * W * 0.045f, 0, W * 0.045f + 1, H), new Color(0, 0, 0, Mathf.Lerp(0.78f, 0.05f, u)));
            }
            // logo
            Color neon = new Color(1f, 0.55f, 0.12f), cyan = new Color(0.25f, 0.85f, 1f);
            float glow = Ayarlar.epi ? 0.5f : 0.5f + 0.25f * Mathf.Sin(Time.unscaledTime * 1.4f);   // yavas nefes (flas yok)
            Rect lr = new Rect(48 * S + slide, 26 * S, W * 0.5f, 100 * S);
            Shadow(new Rect(lr.x + 3 * S, lr.y + 3 * S, lr.width, lr.height), "CEYO CITY", St(sBig, 86, (int)TextAnchor.MiddleLeft), new Color(neon.r, neon.g, neon.b, glow * 0.6f));
            Shadow(lr, "CEYO CITY", St(sBig, 84, (int)TextAnchor.MiddleLeft), new Color(1f, 0.85f, 0.35f));
            float sweep = Ayarlar.CalmCamera ? 1f : Mathf.Repeat(Time.unscaledTime * 0.25f, 1f);
            Box(new Rect(lr.x + 4 * S, lr.yMax - 4 * S, 420 * S, 3 * S), new Color(1, 1, 1, 0.12f));
            Box(new Rect(lr.x + 4 * S, lr.yMax - 4 * S, 420 * S * sweep, 3 * S), neon);
            Shadow(new Rect(lr.x + 6 * S, lr.yMax + 2 * S, W * 0.5f, 28 * S), "açık dünya • yarış • online", St(sLeft, 18, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.7f));

            Account ac = Account.I;
            Story st = Story.I;
            bool cont = st != null && (st.progress > 0 || g.money != 500);
            float bw = Mathf.Min(470 * S, W * 0.4f), bh = 66 * S, x = 48 * S + slide, y = 168 * S, gap = 10 * S;
            if (NeonBtn(new Rect(x, y, bw, bh + 8 * S), cont ? "OYNA" : "YENİ OYUN", neon, null, true))
            {
                if (SaveGuard.Foreign && !TourBot.Active) { foreignPopup = true; return; }
                menuPage = 0; g.StartPlay(); return;
            }
            y += bh + 8 * S + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "ONLINE", cyan)) { menuPage = 4; scrollP = Vector2.zero; if (Online.I != null && Online.I.rooms.Count == 0 && ac != null && ac.signedIn) Online.I.Refresh(); }
            y += bh + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "BÖLÜMLER", new Color(0.4f, 1f, 0.5f), Bolumler.DoneCount + "/45")) { menuPage = 6; scrollP = Vector2.zero; }
            y += bh + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "GALERİCİ", new Color(0.3f, 0.85f, 1f), "BETA"))
            {
                string r = Galerici.I != null ? Galerici.I.Enter() : "Hazır değil.";
                if (r != null) Msg(r); else menuPage = 0;
                return;
            }
            y += bh + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "GARAJ", new Color(1f, 0.35f, 0.6f))) { menuPage = 7; scrollP = Vector2.zero; }
            y += bh + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "HARİTALAR", new Color(0.45f, 0.9f, 1f), "YENİ")) { menuPage = 9; scrollP = Vector2.zero; harTab = 0; HarReload(); }
            y += bh + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "ARKADAŞLAR", new Color(1f, 0.8f, 0.25f))) { menuPage = 8; phonePage = 11; friendTab = 0; scrollP = Vector2.zero; }
            y += bh + gap;
            if (NeonBtn(new Rect(x, y, bw, bh), "AYARLAR", new Color(0.7f, 0.7f, 0.78f))) menuPage = 1;
            y += bh + gap * 1.5f;
            float sw = Pc && !Web.Var ? (bw - 3 * gap) / 4f : (bw - 2 * gap) / 3f;
            if (Pc && !Web.Var && Btn(new Rect(x + (sw + gap) * 3, y, sw, 46 * S), "ÇIKIŞ", St(sBtn, 16))) { if (Game.I != null) Game.I.SaveAll(); Application.Quit(); }
            if (Btn(new Rect(x, y, sw, 46 * S), ac != null && ac.signedIn ? "HESAP" : "GİRİŞ", St(sBtn, 16))) menuPage = 3;
            if (Btn(new Rect(x + sw + gap, y, sw, 46 * S), "YAPIMCILAR", St(sBtn, Pc ? 12 : 16))) menuPage = 2;
            if (!string.IsNullOrEmpty(DiscordUrl) && Btn(new Rect(x + (sw + gap) * 2, y, sw, 46 * S), "DISCORD", St(sBtn, 16))) Application.OpenURL(DiscordUrl);

            // oyun ici guncelleme
            if (Updater.available || Updater.busy || !string.IsNullOrEmpty(Updater.status))
            {
                Rect ur = new Rect(x, 12 * S, bw, 56 * S);
                if (Updater.busy)
                {
                    RoundBox(ur, new Color(0.05f, 0.06f, 0.09f, 0.92f));
                    Box(new Rect(ur.x + 6 * S, ur.yMax - 14 * S, (ur.width - 12 * S) * Updater.progress, 8 * S), new Color(0.3f, 0.9f, 0.5f));
                    Shadow(new Rect(ur.x + 12 * S, ur.y + 6 * S, ur.width, 30 * S), Updater.status, St(sLeft, 17), Color.white);
                }
                else if (Updater.available)
                {
                    if (Btn(ur, "GÜNCELLE  (v" + Updater.latest + ")", St(sBtn, 20)) && Updater.I != null) Updater.I.StartUpdate();
                    if (!string.IsNullOrEmpty(Updater.status)) Shadow(new Rect(ur.x, ur.yMax + 2 * S, bw * 1.6f, 26 * S), Updater.status, St(sLeft, 14, -1, (int)FontStyle.Normal), new Color(1f, 0.85f, 0.4f));
                }
            }

            // sag: profil karti + haberler
            float rw = Mathf.Min(420 * S, W * 0.32f), rx = W - rw - 24 * S - slide;
            ProfileCard(new Rect(rx, 24 * S, rw, 160 * S), g);
            Rect nr = new Rect(rx, H - 250 * S, rw, 190 * S);
            RoundBox(nr, new Color(0.05f, 0.06f, 0.09f, 0.88f));
            Shadow(new Rect(nr.x + 14 * S, nr.y + 8 * S, nr.width, 28 * S), "HABERLER", St(sLeft, 18), neon);
            float ny = nr.y + 40 * S;
            int shownN = 0;
            foreach (string n in Haberler.Items)
            {
                if (shownN++ >= 3) break;
                Shadow(new Rect(nr.x + 14 * S, ny, nr.width - 28 * S, 46 * S), "• " + Loc.T(n), St(sLeft, 14, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.85f));
                ny += 48 * S;
            }
            // alt: surum + online
            int rooms = Online.I != null ? Online.I.rooms.Count : 0;
            string ol = Online.Maintenance || Kurucu.InMaintenance ? Loc.T("Online: bakımda") : Loc.T("Açık oda:") + " " + rooms;
            Shadow(new Rect(x, H - 36 * S, W * 0.6f, 30 * S), "v" + Application.version + "   •   " + ol + "   •   © 2026 ceyo0134", St(sLeft, 15, (int)TextAnchor.MiddleLeft, (int)FontStyle.Normal), new Color(1, 1, 1, 0.55f));
        }

        // ---------------------------------------------------------------- bolum secme
        void LevelSelect(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.05f, 0.94f));
            Shadow(new Rect(40 * S, 16 * S, W, 60 * S), "BÖLÜMLER", St(sBig, 48, (int)TextAnchor.MiddleLeft), new Color(0.4f, 1f, 0.5f));
            Shadow(new Rect(40 * S, 72 * S, W - 80 * S, 30 * S), Loc.T("Geçilen:") + " " + Bolumler.DoneCount + "/45   ★ " + Bolumler.TotalStars + "/135" + (Bolumler.ParkAll ? "" : "   •   " + Loc.T("Park etme bölümlerinin hepsini geçince diğer kategoriler açılır.")), St(sLeft, 17, -1, (int)FontStyle.Normal), Color.white);
            if (Btn(new Rect(W - 230 * S, 20 * S, 200 * S, 56 * S), "GERİ", sBtn)) { menuPage = 0; return; }
            Rect view = new Rect(30 * S, 110 * S, W - 60 * S, H - 130 * S);
            float rowH = 96 * S, cell = 84 * S;
            Rect content = new Rect(0, 0, view.width - 24 * S, Bolumler.Cats.Length * rowH);
            scrollP = DragScroll(view, scrollP, content);
            for (int c = 0; c < Bolumler.Cats.Length; c++)
            {
                float ry = c * rowH;
                Color cc = Bolumler.CatColors[c];
                Box(new Rect(0, ry, 6 * S, rowH - 10 * S), cc);
                Shadow(new Rect(16 * S, ry, 260 * S, rowH - 10 * S), Bolumler.Cats[c], St(sLeft, 19, (int)TextAnchor.MiddleLeft, -1, 1), cc);
                for (int l = 0; l < Bolumler.Counts[c]; l++)
                {
                    Rect r = new Rect(290 * S + l * (cell + 8 * S), ry + 4 * S, cell, cell);
                    bool un = Bolumler.Unlocked(c, l);
                    int stars = Bolumler.Stars(c, l);
                    RoundBox(r, un ? (stars > 0 ? new Color(cc.r * 0.5f, cc.g * 0.5f, cc.b * 0.5f, 0.95f) : new Color(0.12f, 0.13f, 0.17f, 0.95f)) : new Color(0.06f, 0.06f, 0.08f, 0.9f));
                    Shadow(new Rect(r.x, r.y + 4 * S, r.width, r.height * 0.55f), un ? (l + 1).ToString() : "🔒", St(sCenter, un ? 28 : 22), un ? Color.white : new Color(1, 1, 1, 0.35f));
                    if (un) Shadow(new Rect(r.x, r.y + r.height * 0.55f, r.width, r.height * 0.4f), new string('★', stars) + new string('☆', 3 - stars), St(sCenter, 16), new Color(1f, 0.82f, 0.2f));
                    if (un && GUI.Button(r, "", GUIStyle.none) && !dragMoved)
                    {
                        if (SaveGuard.Foreign && !TourBot.Active) { foreignPopup = true; menuPage = 0; GUI.EndScrollView(); return; }
                        menuPage = 0;
                        string res = Bolumler.I != null ? Bolumler.I.Begin(c, l) : "Hazır değil.";
                        if (res != null) Msg(res);
                        GUI.EndScrollView();
                        return;
                    }
                }
                int glob = Bolumler.Global(c, 0);
                Shadow(new Rect(290 * S + Bolumler.Counts[c] * (cell + 8 * S), ry, 260 * S, rowH - 10 * S), Loc.T("Ödül:") + " " + Util.Money(Bolumler.Reward(glob)) + "+", St(sLeft, 14, (int)TextAnchor.MiddleLeft, (int)FontStyle.Normal), new Color(1, 1, 1, 0.55f));
            }
            GUI.EndScrollView();
        }

        // ---------------------------------------------------------------- garaj (ana araba sec)
        void TitleGarage(Game g)
        {
            float pw = Mathf.Min(520 * S, W * 0.42f);
            Box(new Rect(0, 0, pw + 60 * S, H), new Color(0.02f, 0.03f, 0.05f, 0.9f));
            Shadow(new Rect(30 * S, 16 * S, pw, 60 * S), "GARAJ", St(sBig, 48, (int)TextAnchor.MiddleLeft), new Color(1f, 0.35f, 0.6f));
            Shadow(new Rect(30 * S, 74 * S, pw, 30 * S), "Arabana dokun: ana araban olsun, oyuna onunla başla.", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), Color.white);
            List<CarDef> own = Shops.OwnedCars();
            string cur = PlayerPrefs.GetString("ana_araba", "");
            Rect view = new Rect(30 * S, 112 * S, pw, H - 200 * S);
            float rowH = 70 * S;
            Rect content = new Rect(0, 0, pw - 24 * S, Mathf.Max(1, own.Count) * rowH);
            scrollP = DragScroll(view, scrollP, content);
            for (int i = 0; i < own.Count; i++)
            {
                CarDef d = own[i];
                Rect r = new Rect(0, i * rowH, content.width, rowH - 8 * S);
                bool sel = d.model == cur;
                RoundBox(r, sel ? new Color(1f, 0.35f, 0.6f, 0.35f) : new Color(1, 1, 1, 0.07f));
                Shadow(new Rect(r.x + 14 * S, r.y, r.width - 140 * S, r.height), (SuperAv.Is(d.model) ? "★ " : "") + d.name, St(sLeft, 20, (int)TextAnchor.MiddleLeft, -1, 0), Color.white);
                Shadow(new Rect(r.xMax - 130 * S, r.y, 120 * S, r.height), Mathf.RoundToInt(d.maxSpeed * 3.6f) + " km/s", St(sCenter, 15, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.65f));
                if (GUI.Button(r, "", GUIStyle.none) && !dragMoved) g.SetMainCar(d.model);
            }
            GUI.EndScrollView();
            if (Btn(new Rect(30 * S, H - 80 * S, pw, 60 * S), "GERİ", sBtn)) menuPage = 0;
        }
    }
}
