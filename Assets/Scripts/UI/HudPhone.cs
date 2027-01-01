using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Android tarzi telefon: durum cubugu (ZipHat sinyali, saat, pil), bildirim perdesi, ana ekran
    /// (4 sutun simge, sayfalar, rozetler), alt dock ve gezinme cubugu (geri / ana ekran / son uygulamalar).
    /// Simgeler oyunun kendi cizimi; gercek marka logosu yok.
    /// </summary>
    public partial class Hud
    {
        Texture2D tRound, tGrad;
        Rect phoneScr;
        public static int homePage;
        bool shadeOpen;
        float shadeAnim;
        static readonly List<int> recentApps = new List<int>();
        Vector2 homeDragStart; bool homeDragging;

        public class PhoneApp
        {
            public string id, label, glyph;
            public Color c;
            public int page;
            public System.Action open;
        }

        static Texture2D MakeRound(int n, float rad)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = Mathf.Max(0f, Mathf.Max(rad - (x + 0.5f), (x + 0.5f) - (n - rad)));
                    float fy = Mathf.Max(0f, Mathf.Max(rad - (y + 0.5f), (y + 0.5f) - (n - rad)));
                    float d = Mathf.Sqrt(fx * fx + fy * fy);
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(rad - d + 0.5f));
                }
            t.SetPixels(px);
            t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static Texture2D MakeGrad()
        {
            // duvar kagidi: koyu mor -> lacivert -> turuncu parilti
            Texture2D t = new Texture2D(1, 128, TextureFormat.RGBA32, false);
            for (int i = 0; i < 128; i++)
            {
                float u = i / 127f;
                Color top = new Color(0.32f, 0.12f, 0.42f), mid = new Color(0.07f, 0.08f, 0.2f), bot = new Color(0.55f, 0.22f, 0.08f);
                t.SetPixel(0, i, u > 0.5f ? Color.Lerp(mid, top, (u - 0.5f) * 2f) : Color.Lerp(bot, mid, u * 2f));
            }
            t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void RoundBox(Rect r, Color c)
        {
            if (tRound == null) tRound = MakeRound(64, 16f);
            if (Ayarlar.contrast && c.a > 0.3f && c.r + c.g + c.b < 0.6f) c = new Color(0, 0, 0, 1);
            GUI.color = c;
            GUI.DrawTexture(r, tRound);
            GUI.color = Color.white;
        }

        /// <summary>Oyun saati (telefonda gorunen). Gece-gunduz eklenince ona baglanir.</summary>
        public static string PhoneTime()
        {
            int m = Game.I != null ? Game.I.ClockMinutes() : 0;
            return (m / 60 % 24).ToString("00") + ":" + (m % 60).ToString("00");
        }

        /// <summary>ZipHat logosu: turuncudan mora dogru zipleyen 4 sinyal cubugu.</summary>
        void ZipBars(Rect r, int strength, bool bounce)
        {
            float bw = r.width / 5.2f;
            for (int i = 0; i < 4; i++)
            {
                float h = r.height * (0.35f + 0.65f * (i + 1) / 4f);
                float hop = bounce && !Ayarlar.CalmCamera ? Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 5f - i * 0.8f)) * r.height * 0.18f : 0f;
                Color c = Color.Lerp(new Color(1f, 0.55f, 0.1f), new Color(0.6f, 0.25f, 0.95f), i / 3f);
                if (i >= strength) c = new Color(1, 1, 1, 0.25f);
                Box(new Rect(r.x + i * bw * 1.35f, r.yMax - h - hop, bw, h), c);
            }
        }

        Rect PhoneFrame(Game g)
        {
            if (tGrad == null) tGrad = MakeGrad();
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            float ph = H - 36 * S, pw = Mathf.Min(600 * S, ph * 0.66f);
            Rect body = new Rect(W * 0.5f - pw / 2, 18 * S, pw, ph);
            RoundBox(new Rect(body.x - 3 * S, body.y - 3 * S, body.width + 6 * S, body.height + 6 * S), new Color(0.25f, 0.25f, 0.28f, 1f));
            RoundBox(body, new Color(0.02f, 0.02f, 0.025f, 1f));
            Rect scr = new Rect(body.x + 10 * S, body.y + 10 * S, body.width - 20 * S, body.height - 20 * S);
            phoneScr = scr;
            GUI.DrawTexture(scr, tGrad);
            if (phonePage != 0) Box(scr, new Color(0.06f, 0.07f, 0.09f, 0.94f));
            // on kamera deligi
            GUI.color = Color.black; GUI.DrawTexture(new Rect(scr.center.x - 7 * S, scr.y + 6 * S, 14 * S, 14 * S), tDisc); GUI.color = Color.white;
            // durum cubugu
            GUIStyle sb = St(sLeft, 16, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold);
            Rect bar = new Rect(scr.x, scr.y, scr.width, 30 * S);
            Shadow(new Rect(scr.x + 14 * S, scr.y + 3 * S, 80 * S, 24 * S), PhoneTime(), sb, Color.white);
            // bildirim simgeleri
            int nb = Bildirim.TotalUnread();
            if (nb > 0) Shadow(new Rect(scr.x + 76 * S, scr.y + 3 * S, 60 * S, 24 * S), "● " + nb, St(sLeft, 14, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), new Color(1f, 0.6f, 0.2f));
            // sag: ZipHat + sinyal + pil
            Shadow(new Rect(scr.xMax - 230 * S, scr.y + 3 * S, 110 * S, 24 * S), "ZıpHat", St(sLeft, 15, (int)TextAnchor.MiddleRight, (int)FontStyle.Bold), new Color(1f, 0.75f, 0.4f));
            if (!shadeOpen && GUI.Button(new Rect(scr.xMax - 235 * S, scr.y, 150 * S, 30 * S), "", GUIStyle.none)) { phonePage = 14; scrollP = Vector2.zero; Erisim.Speak("ZıpHat"); }
            ZipBars(new Rect(scr.xMax - 112 * S, scr.y + 8 * S, 26 * S, 15 * S), Online.InRoom || Account.SignedIn ? 4 : 2, false);
            Rect bat = new Rect(scr.xMax - 74 * S, scr.y + 10 * S, 26 * S, 12 * S);
            Box(bat, new Color(1, 1, 1, 0.85f));
            Box(new Rect(bat.x + 2 * S, bat.y + 2 * S, bat.width - 4 * S, bat.height - 4 * S), new Color(0.1f, 0.1f, 0.1f));
            Box(new Rect(bat.x + 2 * S, bat.y + 2 * S, (bat.width - 4 * S) * 0.87f, bat.height - 4 * S), new Color(0.4f, 0.95f, 0.5f));
            Box(new Rect(bat.xMax, bat.y + 3 * S, 2 * S, 6 * S), new Color(1, 1, 1, 0.85f));
            Shadow(new Rect(scr.xMax - 44 * S, scr.y + 3 * S, 40 * S, 24 * S), "87", St(sLeft, 14, (int)TextAnchor.MiddleLeft), Color.white);
            // durum cubuguna dokun / asagi kaydir: bildirim perdesi
            if (Event.current.type == EventType.MouseDown && bar.Contains(Event.current.mousePosition)) { shadeOpen = !shadeOpen; Event.current.Use(); }
            // telefonun yaninda kapat dugmesi
            Rect cl = new Rect(body.xMax + 18 * S, body.y + 20 * S, 84 * S, 84 * S);
            if (cl.xMax > W - 4 * S) cl.x = body.x - 102 * S;
            GUI.color = new Color(0.85f, 0.2f, 0.2f, 0.95f); GUI.DrawTexture(cl, tDisc); GUI.color = Color.white;
            Shadow(cl, "✕", St(sCenter, 36), Color.white);
            if (GUI.Button(cl, "", GUIStyle.none)) { Erisim.Speak(Loc.T("KAPAT")); g.SetState(GameState.Playing); shadeOpen = false; }
            return new Rect(scr.x + 16 * S, scr.y + 36 * S, scr.width - 32 * S, scr.height - 52 * S);
        }

        static readonly Color cTaxi = new Color(0.95f, 0.75f, 0.1f);

        /// <summary>Ana ekran uygulamalari (dock haric).</summary>
        List<PhoneApp> HomeApps(Game g)
        {
            List<PhoneApp> l = new List<PhoneApp>();
            bool fnd = Account.I != null && Account.I.IsFounder;
            l.Add(new PhoneApp { id = "taksi", label = "Taksi", glyph = "T", c = cTaxi, page = 1 });
            l.Add(new PhoneApp { id = "cekici", label = "Çekici", glyph = "Ç", c = new Color(0.95f, 0.45f, 0.15f), page = 2 });
            l.Add(new PhoneApp { id = "galeri", label = "Galeri", glyph = "G", c = new Color(0.6f, 0.3f, 0.85f), page = 3, open = () => galIdx = -1 });
            l.Add(new PhoneApp { id = "harita", label = "Harita", glyph = "H", c = new Color(0.2f, 0.7f, 0.35f), page = -1, open = () => g.SetState(GameState.Map) });
            l.Add(new PhoneApp { id = "arkadas", label = "Arkadaşlar", glyph = "☺", c = new Color(0.2f, 0.6f, 0.95f), page = 11 });
            l.Add(new PhoneApp { id = "banka", label = "Banka", glyph = "B", c = new Color(0.15f, 0.45f, 0.8f), page = 10, open = () => { if (Economy.I != null) Economy.I.atmOpen = false; } });
            l.Add(new PhoneApp { id = "yenilik", label = "Yenilikler", glyph = "✦", c = new Color(0.15f, 0.7f, 0.85f), page = 24 });
            l.Add(new PhoneApp { id = "karakter", label = fnd ? "Karakterlerim" : "Karakter", glyph = "♟", c = fnd ? new Color(0.9f, 0.7f, 0.15f) : new Color(0.2f, 0.65f, 0.6f), page = 25 });
            l.Add(new PhoneApp { id = "etkinlik", label = "Etkinlik", glyph = "♫", c = new Color(0.9f, 0.3f, 0.55f), page = 23 });
            l.Add(new PhoneApp { id = "profil", label = "Profil", glyph = "★", c = new Color(0.85f, 0.55f, 0.15f), page = 22 });
            l.Add(new PhoneApp { id = "isler", label = "İşler", glyph = "₺", c = new Color(0.35f, 0.7f, 0.3f), page = 21 });
            l.Add(new PhoneApp { id = "ziphat", label = "ZıpHat", glyph = "Z", c = new Color(0.95f, 0.45f, 0.2f), page = 14 });
            l.Add(new PhoneApp { id = "online", label = "Online", glyph = "O", c = new Color(0.85f, 0.25f, 0.45f), page = 6, open = () => { if (Online.I != null && Online.I.rooms.Count == 0 && !Online.InRoom) Online.I.Refresh(); } });
            l.Add(new PhoneApp { id = "tamirci", label = "Tamirci", glyph = "+", c = new Color(0.85f, 0.2f, 0.2f), page = 8 });
            l.Add(new PhoneApp { id = "kayit", label = "Kayıtlar", glyph = "●", c = new Color(0.8f, 0.15f, 0.25f), page = 9, open = () => delAsk = "" });
            l.Add(new PhoneApp { id = "hesap", label = "Hesap", glyph = "@", c = new Color(0.1f, 0.6f, 0.65f), page = 4 });
            l.Add(new PhoneApp { id = "ayar", label = "Ayarlar", glyph = "⚙", c = new Color(0.4f, 0.42f, 0.48f), page = -1, open = () => { menuPage = 1; g.SetState(GameState.Paused); } });
            if (fnd) l.Add(new PhoneApp { id = "kurucu", label = "Kurucu", glyph = "★", c = new Color(0.9f, 0.7f, 0.15f), page = 5 });
            else l.Add(new PhoneApp { id = "kurucuyaz", label = "Kurucuya Yaz", glyph = "✉", c = new Color(0.9f, 0.7f, 0.15f), page = 18 });
            ExtraApps(g, l);
            return l;
        }

        List<PhoneApp> DockApps(Game g)
        {
            List<PhoneApp> l = new List<PhoneApp>();
            l.Add(new PhoneApp { id = "telefon", label = "Telefon", glyph = "☎", c = new Color(0.2f, 0.75f, 0.35f), page = 13 });
            l.Add(new PhoneApp { id = "mesaj", label = "Mesajlar", glyph = "✉", c = new Color(0.25f, 0.55f, 0.95f), page = 12 });
            l.Add(new PhoneApp { id = "kamera", label = "Kamera", glyph = "◉", c = new Color(0.3f, 0.32f, 0.38f), page = -1, open = () => { if (PhotoMode.I != null) PhotoMode.I.Enter(); } });
            l.Add(new PhoneApp { id = "market", label = "ZıpMarket", glyph = "▶", c = new Color(0.55f, 0.25f, 0.9f), page = 15 });
            return l;
        }

        public void OpenPhoneApp(PhoneApp p)
        {
            Bildirim.Read(p.id);
            Erisim.Speak(Loc.T(p.label));
            if (p.open != null) p.open();
            if (p.page >= 0)
            {
                phonePage = p.page;
                scrollP = Vector2.zero;
                recentApps.Remove(p.page);
                recentApps.Insert(0, p.page);
                if (recentApps.Count > 6) recentApps.RemoveAt(recentApps.Count - 1);
            }
        }

        void AppIconA(Rect r, PhoneApp p, bool label = true)
        {
            float isz = Mathf.Min(r.width * 0.78f, r.height - (label ? 30 * S : 4 * S));
            Rect ic = new Rect(r.center.x - isz / 2, r.y, isz, isz);
            RoundBox(new Rect(ic.x + 2 * S, ic.y + 3 * S, ic.width, ic.height), new Color(0, 0, 0, 0.35f));
            RoundBox(ic, p.c);
            Box(new Rect(ic.x + isz * 0.12f, ic.y + 2 * S, ic.width * 0.76f, ic.height * 0.4f), new Color(1, 1, 1, 0.1f));
            Shadow(ic, p.glyph, St(sCenter, isz / S * 0.44f), Color.white);
            if (label) Shadow(new Rect(r.x - 8 * S, ic.yMax + 2 * S, r.width + 16 * S, 26 * S), p.label, St(sCenter, 15), Color.white);
            int n = Bildirim.Unread(p.id);
            if (n > 0)
            {
                Rect b = new Rect(ic.xMax - 16 * S, ic.y - 8 * S, 26 * S, 26 * S);
                GUI.color = new Color(0.95f, 0.2f, 0.2f); GUI.DrawTexture(b, tDisc); GUI.color = Color.white;
                Shadow(b, n > 9 ? "9+" : n.ToString(), St(sCenter, 13), Color.white);
            }
            if (!shadeOpen && GUI.Button(new Rect(ic.x, ic.y, ic.width, ic.height + (label ? 26 * S : 0)), "", GUIStyle.none)) OpenPhoneApp(p);
        }

        /// <summary>Ana ekran: saat bileseni, simge izgarasi (sayfali), dock.</summary>
        void HomeScreen(Game g, Rect a)
        {
            float x = a.x, y = a.y, w = a.width;
            // saat bileseni
            Shadow(new Rect(x, y + 6 * S, w, 70 * S), PhoneTime(), St(sCenter, 60), Color.white);
            string sub = Missions.I != null && !string.IsNullOrEmpty(Missions.I.objective) ? Missions.I.objective : Loc.T("Merhaba") + " " + (Account.SignedIn && Account.I != null ? Account.I.username : "Ceyo");
            Shadow(new Rect(x, y + 74 * S, w, 44 * S), sub, St(sCenter, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.8f));
            y += 126 * S;
            List<PhoneApp> apps = HomeApps(g);
            const int cols = 4, rows = 4;
            int per = cols * rows, pages = Mathf.Max(1, (apps.Count + per - 1) / per);
            homePage = Mathf.Clamp(homePage, 0, pages - 1);
            float dockH = 104 * S, navH = 56 * S;
            Rect grid = new Rect(x, y, w, a.yMax - y - dockH - navH - 24 * S);
            float cw = w / cols, ch = Mathf.Min(cw + 26 * S, grid.height / rows);
            // sayfa kaydirma
            Event e = Event.current;
            if (e.type == EventType.MouseDown && grid.Contains(e.mousePosition)) { homeDragStart = e.mousePosition; homeDragging = true; }
            if (e.type == EventType.MouseUp && homeDragging)
            {
                homeDragging = false;
                float dx = e.mousePosition.x - homeDragStart.x;
                if (dx < -70 * S && homePage < pages - 1) homePage++;
                else if (dx > 70 * S && homePage > 0) homePage--;
            }
            for (int i = homePage * per; i < Mathf.Min(apps.Count, (homePage + 1) * per); i++)
            {
                int k = i - homePage * per;
                AppIconA(new Rect(x + (k % cols) * cw + 4 * S, y + (k / cols) * ch, cw - 8 * S, ch), apps[i]);
            }
            // sayfa noktalari
            float dy = grid.yMax + 4 * S;
            if (pages > 1)
                for (int p = 0; p < pages; p++)
                {
                    Rect d = new Rect(a.center.x - pages * 11 * S + p * 22 * S, dy, 12 * S, 12 * S);
                    GUI.color = p == homePage ? Color.white : new Color(1, 1, 1, 0.35f); GUI.DrawTexture(d, tDisc); GUI.color = Color.white;
                    if (GUI.Button(new Rect(d.x - 6 * S, d.y - 8 * S, 24 * S, 28 * S), "", GUIStyle.none)) homePage = p;
                }
            // dock
            Rect dock = new Rect(x - 4 * S, a.yMax - dockH - navH, w + 8 * S, dockH - 8 * S);
            RoundBox(dock, new Color(1, 1, 1, 0.16f));
            List<PhoneApp> da = DockApps(g);
            float dw = dock.width / da.Count;
            for (int i = 0; i < da.Count; i++) AppIconA(new Rect(dock.x + i * dw + 6 * S, dock.y + 10 * S, dw - 12 * S, dock.height - 14 * S), da[i], false);
        }

        static int ParentPage(int pg)
        {
            switch (pg)
            {
                case 7: return 6;
                case 16: return 15;
                case 17: return 12;
                case 20: return 11;
                default: return 0;
            }
        }

        void NavBar(Game g)
        {
            Rect scr = phoneScr;
            float nh = 52 * S, y = scr.yMax - nh;
            Box(new Rect(scr.x, y, scr.width, nh), new Color(0, 0, 0, 0.35f));
            float bw = scr.width / 3f;
            string[] gl = { "◁", "○", "□" };
            for (int i = 0; i < 3; i++)
            {
                Rect r = new Rect(scr.x + i * bw, y, bw, nh);
                Shadow(r, gl[i], St(sCenter, 26), new Color(1, 1, 1, 0.85f));
                if (GUI.Button(r, "", GUIStyle.none))
                {
                    if (shadeOpen) { shadeOpen = false; continue; }
                    if (i == 0)
                    {
                        Erisim.Speak(Loc.T("Geri"));
                        if (!PhoneBackInPage()) { if (phonePage == 0) g.SetState(GameState.Playing); else { phonePage = ParentPage(phonePage); scrollP = Vector2.zero; } }
                    }
                    else if (i == 1) { Erisim.Speak(Loc.T("Ana ekran")); phonePage = 0; scrollP = Vector2.zero; }
                    else { Erisim.Speak(Loc.T("Son uygulamalar")); phonePage = 19; }
                }
            }
        }

        /// <summary>Son uygulamalar: kart listesi.</summary>
        void RecentPage(Game g, float x, float y, float w, Rect a)
        {
            if (recentApps.Count == 0) { Shadow(new Rect(x, y + 20 * S, w, 60 * S), "Son kullanılan uygulama yok.", St(sCenter, 19, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.75f)); return; }
            List<PhoneApp> all = HomeApps(g); all.AddRange(DockApps(g));
            float ch = 86 * S;
            for (int i = 0; i < recentApps.Count; i++)
            {
                PhoneApp p = all.Find(q => q.page == recentApps[i]);
                if (p == null) continue;
                Rect r = new Rect(x, y, w, ch - 10 * S);
                RoundBox(r, new Color(1, 1, 1, 0.08f));
                AppIconA(new Rect(r.x + 8 * S, r.y + 8 * S, 64 * S, 64 * S), p, false);
                Shadow(new Rect(r.x + 90 * S, r.y, r.width - 200 * S, r.height), p.label, St(sLeft, 21, (int)TextAnchor.MiddleLeft), Color.white);
                if (Btn(new Rect(r.xMax - 100 * S, r.y + 14 * S, 90 * S, r.height - 28 * S), "✕", St(sBtn, 20))) { recentApps.RemoveAt(i); return; }
                if (GUI.Button(new Rect(r.x, r.y, r.width - 110 * S, r.height), "", GUIStyle.none)) OpenPhoneApp(p);
                y += ch;
                if (y > a.yMax - 80 * S) break;
            }
        }

        /// <summary>Bildirim perdesi: durum cubuguna dokununca ustten iner.</summary>
        void Shade(Game g)
        {
            shadeAnim = Mathf.MoveTowards(shadeAnim, shadeOpen ? 1f : 0f, Time.unscaledDeltaTime * (Ayarlar.CalmCamera ? 3f : 6f));
            if (shadeAnim <= 0.001f) return;
            Rect scr = phoneScr;
            float hgt = scr.height * 0.72f * shadeAnim;
            Rect r = new Rect(scr.x, scr.y, scr.width, hgt);
            Box(r, new Color(0.08f, 0.09f, 0.12f, 0.97f));
            if (shadeAnim < 0.95f) return;
            float x = r.x + 14 * S, y = r.y + 34 * S, w = r.width - 28 * S;
            // hizli ayarlar
            string[] q = { "Aramalar", "Titreşim", "Sesli menü", "Güvenli mod" };
            bool[] on = { Telefon.CallsOn, Ayarlar.vibrate, Ayarlar.reader, Ayarlar.epi };
            float qw = w / 4f;
            for (int i = 0; i < 4; i++)
            {
                Rect qr = new Rect(x + i * qw + 4 * S, y, qw - 8 * S, 70 * S);
                RoundBox(qr, on[i] ? new Color(1f, 0.55f, 0.15f, 0.95f) : new Color(1, 1, 1, 0.12f));
                Shadow(qr, q[i], St(sCenter, 14), Color.white);
                if (GUI.Button(qr, "", GUIStyle.none))
                {
                    if (i == 0) Telefon.CallsOn = !Telefon.CallsOn;
                    else if (i == 1) Ayarlar.vibrate = !Ayarlar.vibrate;
                    else if (i == 2) Ayarlar.reader = !Ayarlar.reader;
                    else Ayarlar.epi = !Ayarlar.epi;
                    Ayarlar.Save();
                }
            }
            y += 82 * S;
            Shadow(new Rect(x, y, w * 0.6f, 30 * S), "Bildirimler", St(sLeft, 19), Color.white);
            if (Bildirim.Items.Count > 0 && Btn(new Rect(x + w - 150 * S, y - 2 * S, 150 * S, 34 * S), "TEMİZLE", St(sBtn, 15))) Bildirim.Clear();
            y += 38 * S;
            if (Bildirim.Items.Count == 0) Shadow(new Rect(x, y, w, 40 * S), "Bildirim yok", St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
            for (int i = 0; i < Bildirim.Items.Count && y < r.yMax - 70 * S; i++)
            {
                Bildirim.Item it = Bildirim.Items[i];
                Rect ir = new Rect(x, y, w, 64 * S);
                RoundBox(ir, new Color(1, 1, 1, 0.08f));
                Shadow(new Rect(ir.x + 12 * S, ir.y + 4 * S, ir.width - 24 * S, 26 * S), it.title, St(sLeft, 16), new Color(1f, 0.8f, 0.4f));
                Shadow(new Rect(ir.x + 12 * S, ir.y + 30 * S, ir.width - 24 * S, 30 * S), it.text, St(sLeft, 15, -1, (int)FontStyle.Normal, 0), Color.white);
                if (GUI.Button(ir, "", GUIStyle.none))
                {
                    shadeOpen = false;
                    if (it.page > 0) { phonePage = it.page; Bildirim.Read(it.app); if (it.key != null) OpenKey(it.page, it.key); }
                }
                y += 72 * S;
            }
            // kapatma cizgisi
            Rect hb = new Rect(r.center.x - 40 * S, r.yMax - 22 * S, 80 * S, 6 * S);
            Box(hb, new Color(1, 1, 1, 0.5f));
            if (GUI.Button(new Rect(r.x, r.yMax - 50 * S, r.width, 50 * S), "", GUIStyle.none)) shadeOpen = false;
        }

        /// <summary>Telefon kapaliyken gelen bildirim icin ustte kisa afis.</summary>
        void NotifToast(Game g)
        {
            float age = Time.unscaledTime - Bildirim.lastPush;
            if (age > 3.5f || string.IsNullOrEmpty(Bildirim.toast) || g.state == GameState.Phone) return;
            float a = Mathf.Clamp01(Mathf.Min(age * 4f, (3.5f - age) * 3f));
            float tw = Mathf.Min(620 * S, W - 300 * S);
            Rect r = new Rect(W * 0.5f - tw / 2, 12 * S - (1f - a) * 40 * S, tw, 62 * S);
            RoundBox(r, new Color(0.08f, 0.09f, 0.12f, 0.92f * a));
            ZipBars(new Rect(r.x + 14 * S, r.y + 20 * S, 24 * S, 22 * S), 4, false);
            Shadow(new Rect(r.x + 52 * S, r.y, r.width - 64 * S, r.height), Bildirim.toast, St(sLeft, 17, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold, 0), new Color(1, 1, 1, a));
            if (GUI.Button(r, "", GUIStyle.none) && g.state == GameState.Playing && Bildirim.Items.Count > 0)
            {
                Bildirim.Item it = Bildirim.Items[0];
                phonePage = it.page; Bildirim.Read(it.app);
                if (it.key != null) OpenKey(it.page, it.key);
                g.SetState(GameState.Phone);
                Bildirim.lastPush = -10f;
            }
        }
    }
}
