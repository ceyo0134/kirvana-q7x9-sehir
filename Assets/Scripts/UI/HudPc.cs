using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Bilgisayar (Windows) kontrolleri: fareyle bakis, klavye kisayollari, tus ipuclari.
    /// Dokunmatik dugmeler PC'de cizilmez. ALT: fare imlecini ac/kapat (ekrandaki dugmelere basmak icin).
    /// </summary>
    public partial class Hud
    {
        public static bool pcZorla;          // test turu: PC ekranini goster
        static bool dokunmatikPc;            // dokunmatik ekranli bilgisayar: parmak degerse dugmeler gelir
        static int fareKare = -10, dugmeKare = -10;
        bool altAcik, ipucuAcik = true, kilitli;
        int kilitKare, sohbetKare = -10;
        float ipucuT;
        bool ipucuAraba;

        public static bool Pc
        {
            get
            {
                if (pcZorla) return true;
                return !Application.isMobilePlatform && !TourBot.Active && !dokunmatikPc;
            }
        }

        /// <summary>Ekranda mutlaka fareyle cevaplanacak bir pencere var (OnGUI'den her karede cagrilir): imlec serbest kalir.</summary>
        public static void FareGerek() { fareKare = Time.frameCount; }

        /// <summary>Ekranda basilabilecek bir dugme var: PC'de "ALT ile fareyi ac" yazisi cikar.</summary>
        public static void DugmeVar() { dugmeKare = Time.frameCount; }

        /// <summary>Sohbete yazarken WASD gibi tuslar oyunu oynatmasin.</summary>
        bool Yaziyor { get { return chatOpen && !Application.isMobilePlatform; } }

        void PcGirdi(Game g, bool car, bool playing)
        {
            if (Application.isMobilePlatform) return;
            if (Input.touchCount > 0) dokunmatikPc = true;
            else if (dokunmatikPc && Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1)) dokunmatikPc = false;
            if (!Pc) { FareBirak(); return; }

            if (Input.GetKeyDown(KeyCode.F11) && !Web.Var)
            {
                if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            }
            if (Input.GetKeyDown(KeyCode.F1)) { ipucuAcik = !ipucuAcik; ipucuT = 0f; }

            if (playing)
            {
                if (chatOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Escape)) SohbetKapat();
                }
                else
                {
                    if (Online.InRoom && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                    { chatOpen = true; chatText = ""; sohbetKare = Time.frameCount; }
                    if (car && Input.GetKeyDown(KeyCode.C)) CameraRig.ToggleInside();
                    if (Input.GetKeyDown(KeyCode.Y) && Calls.I != null) Calls.I.Tap();
                    if (Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.RightAlt)) altAcik = !altAcik;
                }
            }
            else if (Input.GetKeyDown(KeyCode.Escape)) GeriTusu(g);

            // galericide ekranda cok dugme var: orada fare normalde serbest, ALT ile kilitlenir
            bool serbest = Galerici.Active ? !altAcik : altAcik;
            bool kilit = playing && !serbest && !chatOpen && Application.isFocused && fareKare < Time.frameCount - 2 && !Erisim.editing && !pcZorla;
            if (Web.Var)
            {
                // tarayici: fare kilidi ancak tiklamayla acilir; ESC'ye tarayici basar, o zaman menu acilsin
                bool gercek = Cursor.lockState == CursorLockMode.Locked;
                if (kilit && kilitli && !gercek && Time.frameCount > kilitKare + 40) { kilitli = false; kilitKare = 0; Cursor.visible = true; menuTap = true; return; }
                if (kilit && !kilitli)
                {
                    if (!Input.GetMouseButtonDown(0) || fareKare >= Time.frameCount - 2) return;
                }
            }
            if (kilit)
            {
                if (!kilitli) { kilitli = true; kilitKare = Time.frameCount; }
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                if (Time.frameCount > kilitKare + 2)   // imlec ortaya cekilirken olusan sicrama sayilmaz
                {
                    look += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 4f;
                    if (!car)
                    {
                        if (g.hasGun) { if (Input.GetMouseButton(0)) fire = true; }
                        else if (Input.GetMouseButtonDown(0)) punchTap = true;
                    }
                }
            }
            else FareBirak();
        }

        void FareBirak()
        {
            if (!kilitli) return;
            kilitli = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnApplicationFocus(bool f) { if (!f) FareBirak(); }

        void SohbetKapat() { chatOpen = false; GUIUtility.keyboardControl = 0; }

        /// <summary>ESC: acik pencereden bir adim geri.</summary>
        void GeriTusu(Game g)
        {
            switch (g.state)
            {
                case GameState.Title: if (menuPage != 0) { menuPage = 0; scrollP = Vector2.zero; } break;
                case GameState.Paused:
                    if (Galerici.Active) break;               // galerici pencerelerinin kendi KAPAT dugmesi var
                    if (menuPage != 0) { menuPage = 0; scrollP = Vector2.zero; } else g.Pause(false);
                    break;
                case GameState.Map: bmInit = false; g.SetState(GameState.Playing); break;
                case GameState.Phone: shadeOpen = false; g.SetState(GameState.Playing); break;
                case GameState.Shop: if (Shops.I != null && Shops.I.open >= 0) Shops.I.Close(); break;
            }
        }

        // ---------------------------------------------------------------- PC ekrani
        void PcEkran(Game g, bool car)
        {
            float cy = H * 0.66f;
            if (Web.Var && !kilitli && !altAcik && !Galerici.Active && !car) Tus(new Vector2(W * 0.5f, H * 0.93f), "TIKLA", "Fareyle etrafa bak", 0.95f, true);
            string bin = car || g.Riding ? null : (g.nearCar != null ? "BİN" : g.nearRemote != null ? "YOLCU BİN" : null);
            if (bin != null) Tus(new Vector2(W * 0.5f, cy), "F", bin, 1.25f, true);
            else if (dugmeKare >= Time.frameCount - 2 && !altAcik && !Galerici.Active) Tus(new Vector2(W * 0.5f, H * 0.86f), "ALT", "Düğmeye basmak için fareyi aç", 1f, true);

            if (car != ipucuAraba) { ipucuAraba = car; ipucuT = 0f; }
            ipucuT += Time.unscaledDeltaTime;
            string[] k = car
                ? new[] { "W A S D", "Sür", "BOŞLUK", "El freni", "SHIFT", "Nitro", "H", "Korna", "C", "İç kamera", "F", "İn", "M", "Harita", "T", "Telefon", "ALT", "Fareyi aç", "ESC", "Menü" }
                : new[] { "W A S D", "Yürü", "SHIFT", "Koş", "BOŞLUK", "Zıpla", "SOL TIK", g.hasGun ? "Ateş" : "Vur", "F", "Bin", "M", "Harita", "T", "Telefon", "ALT", "Fareyi aç", "ESC", "Menü" };
            float x = W - 18 * S, y = H - 30 * S;
            float a = ipucuAcik ? Mathf.Clamp01(14f - ipucuT) : 0f;   // 14 sn gorunur, sonra sadece F1 hatirlatmasi kalir
            Tus(new Vector2(x, y), "F1", ipucuAcik && a > 0f ? "Gizle" : "Tuşlar", 0.8f, false, 0.7f);
            if (a <= 0f) return;
            // aciklamalar ayni hizada baslasin: en uzun yaziya gore sutun
            GUIStyle ls = St(sLeft, 17 * 0.9f, (int)TextAnchor.MiddleLeft, (int)FontStyle.Normal, 0), ts = St(sCenter, 16 * 0.9f, (int)TextAnchor.MiddleCenter, (int)FontStyle.Bold, 0);
            float lw = 0f, tw = 0f, sat = 32 * S;
            for (int i = 0; i < k.Length; i += 2) { lw = Mathf.Max(lw, ls.CalcSize(new GUIContent(Loc.T(k[i + 1]))).x); tw = Mathf.Max(tw, ts.CalcSize(new GUIContent(Loc.T(k[i]))).x + 15 * S); }
            float boy = sat * (k.Length / 2) + 16 * S, ust = y - 24 * S - boy;
            Box(new Rect(x - lw - tw - 32 * S, ust, lw + tw + 42 * S, boy), new Color(0.03f, 0.04f, 0.07f, 0.62f * a));
            for (int i = 0; i < k.Length; i += 2) Tus(new Vector2(x - lw - 10 * S, ust + 8 * S + sat * (i / 2 + 0.5f)), k[i], k[i + 1], 0.9f, false, a, true);
        }

        /// <summary>Klavye tusu + aciklama. orta: p ortasi, sutun: p aciklamanin basi, digerinde p sag ucu.</summary>
        void Tus(Vector2 p, string tus, string ad, float b, bool orta, float a = 1f, bool sutun = false)
        {
            GUIStyle ts = St(sCenter, 16 * b, (int)TextAnchor.MiddleCenter, (int)FontStyle.Bold, 0), ls = St(sLeft, 17 * b, (int)TextAnchor.MiddleLeft, (int)FontStyle.Normal, 0);
            ad = Loc.T(ad); tus = Loc.T(tus);
            float h = 28 * S * b, tw = Mathf.Max(h, ts.CalcSize(new GUIContent(tus)).x + 16 * S * b), lw = ls.CalcSize(new GUIContent(ad)).x, gap = 10 * S * b;
            float tot = tw + gap + lw, x = orta ? p.x - tot * 0.5f : sutun ? p.x - gap - tw + 10 * S : p.x - tot;
            Rect r = new Rect(x, p.y - h * 0.5f, tw, h);
            if (orta) RoundBox(new Rect(x - 14 * S, r.y - 10 * S, tot + 28 * S, h + 20 * S), new Color(0.03f, 0.04f, 0.07f, 0.72f * a));
            RoundBox(new Rect(r.x, r.y + 2.5f * S, r.width, r.height), new Color(0f, 0f, 0f, 0.6f * a));
            RoundBox(r, new Color(0.93f, 0.94f, 0.97f, 0.92f * a));
            Color old = ts.normal.textColor;
            ts.normal.textColor = new Color(0.07f, 0.08f, 0.12f, a);
            GUI.Label(r, tus, ts);
            ts.normal.textColor = old;
            Shadow(new Rect(r.xMax + gap, r.y, lw + 6 * S, h), ad, ls, new Color(1f, 1f, 1f, 0.92f * a));
        }
    }
}
