using UnityEngine;

namespace Kirvana
{
    /// <summary>Dokunmatik kontroller ve tum ekran arayuzu (HUD, harita, dukkan, menu, diyalog).</summary>
    [DefaultExecutionOrder(-100)]
    public partial class Hud : MonoBehaviour
    {
        public static Vector2 move, look;
        public static float steer;
        public static bool gas, brake, handbrake, horn, sprint, nitro, fire;
        public static bool enterTap, jumpTap, punchTap, menuTap, mapTap, phoneTap;
        public static int phonePage;
        Vector2 scrollP;
        public static bool forceWalk;   // test turu

        float S, W, H;
        int joyFinger = -1, lookFinger = -1;
        Vector2 joyBase, joyPos;
        Vector3 lastMouse;
        bool mouseLook;
        Vector3 bCam, bGas, bBrake, bHand, bHorn, bNitro, bLeft, bRight, bJump, bPunch, bFire, bSprint, bEnter, bMenu, bPhone;
        Rect miniRect;
        Rect chatBtnRect, chatBarRect;
        bool chatOpen;
        string chatText = "";
        Texture2D tCircle, tRing, tStar, tArrow, tWhite, tDisc;
        GUIStyle sLabel, sBig, sSmall, sBtn, sMoney, sCenter, sLeft;
        Vector2 scroll;
        int quality;
        bool showFps;
        float fpsAcc, fpsShown;
        int fpsN;
        string shopMsg = "";
        float shopMsgT;

        void Start()
        {
            useGUILayout = false;
            tCircle = MakeCircle(128, false);
            tRing = MakeCircle(128, true);
            tDisc = MakeCircle(64, false);
            tStar = MakeStar(64);
            tArrow = MakeArrow(64);
            tWhite = new Texture2D(2, 2);
            tWhite.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tWhite.Apply();
            quality = Game.QualityLevel();
            showFps = PlayerPrefs.GetInt("fpsgoster", 0) == 1;
        }

        // ---------------------------------------------------------------- dokular
        static Texture2D MakeCircle(int n, bool ring)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float r = n / 2f;
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);
                    if (ring) a *= Mathf.Clamp01(d - (r - 6f));
                    px[y * n + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeStar(int n)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(n / 2f, n / 2f);
            Vector2[] pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float rr = (i % 2 == 0 ? 0.48f : 0.2f) * n;
                pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
            }
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int inside = 0;
                    for (int sx = 0; sx < 2; sx++)
                        for (int sy = 0; sy < 2; sy++)
                            if (InPoly(new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f), pts)) inside++;
                    px[y * n + x] = new Color(1, 1, 1, inside / 4f);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeArrow(int n)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Vector2[] pts = { new Vector2(n * 0.5f, n * 0.95f), new Vector2(n * 0.88f, n * 0.1f), new Vector2(n * 0.5f, n * 0.3f), new Vector2(n * 0.12f, n * 0.1f) };
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color(1, 1, 1, InPoly(new Vector2(x + 0.5f, y + 0.5f), pts) ? 1f : 0f);
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
            return c;
        }

        // ---------------------------------------------------------------- yerlesim
        void Layout()
        {
            W = Screen.width; H = Screen.height;
            S = H / 720f;
            bLeft = new Vector3(115 * S, H - 125 * S, 72 * S);
            bRight = new Vector3(285 * S, H - 125 * S, 72 * S);
            bGas = new Vector3(W - 130 * S, H - 145 * S, 82 * S);
            bBrake = new Vector3(W - 300 * S, H - 100 * S, 64 * S);
            bHand = new Vector3(W - 130 * S, H - 330 * S, 56 * S);
            bNitro = new Vector3(W - 290 * S, H - 260 * S, 54 * S);
            bHorn = new Vector3(W - 440 * S, H - 90 * S, 44 * S);
            bCam = new Vector3(W * 0.30f, H - 90 * S, 40 * S);
            if (Ayarlar.oneHand)
            {
                // tek el: her sey sagda, gaz otomatik
                bRight = new Vector3(W - 130 * S, H - 140 * S, 78 * S);
                bLeft = new Vector3(W - 320 * S, H - 140 * S, 78 * S);
                bBrake = new Vector3(W - 225 * S, H - 300 * S, 62 * S);
                bHand = new Vector3(W - 395 * S, H - 300 * S, 54 * S);
                bNitro = new Vector3(W - 80 * S, H - 300 * S, 50 * S);
                bHorn = new Vector3(W - 480 * S, H - 90 * S, 40 * S);
                bGas = new Vector3(W - 600 * S, H - 90 * S, 0f);
            }
            float bs = Mathf.Clamp(Ayarlar.btnScale, 0.8f, 1.4f);
            bLeft = Adj(bLeft, 0, bs); bRight = Adj(bRight, 1, bs); bGas = Adj(bGas, 2, bs); bBrake = Adj(bBrake, 3, bs);
            bHand = Adj(bHand, 4, bs); bNitro = Adj(bNitro, 5, bs); bHorn = Adj(bHorn, 6, bs);
            carBtns[0] = bLeft; carBtns[1] = bRight; carBtns[2] = bGas; carBtns[3] = bBrake; carBtns[4] = bHand; carBtns[5] = bNitro; carBtns[6] = bHorn;
            bJump = new Vector3(W - 130 * S, H - 145 * S, 72 * S);
            bPunch = new Vector3(W - 300 * S, H - 100 * S, 62 * S);
            bFire = new Vector3(W - 290 * S, H - 260 * S, 62 * S);
            bSprint = new Vector3(W - 130 * S, H - 330 * S, 52 * S);
            bEnter = new Vector3(W - 130 * S, H - 470 * S, 58 * S);
            bMenu = new Vector3(W - 55 * S, 55 * S, 38 * S);
            bPhone = new Vector3(W - 55 * S, 150 * S, 34 * S);
            miniRect = new Rect(18 * S, 18 * S, 230 * S, 230 * S);
        }

        static readonly Vector3[] carBtns = new Vector3[7];
        /// <summary>Araba dugmeleri (duzenleme ekrani icin): sol, sag, gaz, fren, el freni, nitro, korna.</summary>
        public static Vector3[] CarButtons() { return carBtns; }

        Vector3 Adj(Vector3 b, int i, float scale)
        {
            Vector2 o = Erisim.Offset(i) * H;
            return new Vector3(Mathf.Clamp(b.x + o.x, 40 * S, W - 40 * S), Mathf.Clamp(b.y + o.y, 40 * S, H - 40 * S), b.z * scale);
        }

        static bool nitroLatch;

        static bool In(Vector2 p, Vector3 b) { return (p - new Vector2(b.x, b.y)).sqrMagnitude <= b.z * b.z * 1.3f; }

        bool OnButton(Vector2 p, bool car)
        {
            if (In(p, bEnter) || In(p, bMenu) || In(p, bPhone) || miniRect.Contains(p) || Telefon.cardRect.Contains(p) || Radyo.btnRect.Contains(p) || Atolye.airBtns.Contains(p) || Beta.trailerBtn.Contains(p) || Otopilot.btnRect.Contains(p)) return true;
            if (Online.InRoom && (chatBtnRect.Contains(p) || (chatOpen && chatBarRect.Contains(p)))) return true;
            if (car && In(p, bCam)) return true;
            if (car) return In(p, bGas) || In(p, bBrake) || In(p, bHand) || In(p, bHorn) || In(p, bNitro) || In(p, bLeft) || In(p, bRight);
            return In(p, bJump) || In(p, bPunch) || In(p, bSprint) || In(p, bFire);
        }

        // ---------------------------------------------------------------- girdi
        void Update()
        {
            fpsAcc += Time.unscaledDeltaTime;
            fpsN++;
            if (fpsAcc >= 0.5f) { fpsShown = fpsN / fpsAcc; fpsAcc = 0f; fpsN = 0; }
            Layout();
            enterTap = jumpTap = punchTap = menuTap = mapTap = phoneTap = false;
            gas = brake = handbrake = horn = sprint = nitro = fire = false;
            look = Vector2.zero;
            steer = 0f;
            Game g = Game.I;
            if (g == null) return;
            bool car = g.inCar;

            if (g.state == GameState.Cutscene)
            {
                bool tap = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
                for (int i = 0; i < Input.touchCount; i++) if (Input.GetTouch(i).phase == TouchPhase.Began) tap = true;
                if (tap && Story.I != null) Story.I.tapNext = true;
                FareBirak();
                joyFinger = lookFinger = -1;
                move = Vector2.zero;
                return;
            }
            bool playing = g.state == GameState.Playing;
            bool left = false, right = false;

            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    Vector2 p = new Vector2(t.position.x, H - t.position.y);
                    bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                    if (t.phase == TouchPhase.Began && playing && Calls.card.Contains(p) && Calls.I != null) { Calls.I.Tap(); continue; }
                    if (t.phase == TouchPhase.Began && playing)
                    {
                        if (In(p, bEnter)) enterTap = true;
                        else if (car && In(p, bCam)) CameraRig.ToggleInside();
                        else if (In(p, bMenu)) menuTap = true;
                        else if (In(p, bPhone) && !Galerici.Active) phoneTap = true;
                        else if (miniRect.Contains(p)) mapTap = true;
                        else if (!car && In(p, bJump)) jumpTap = true;
                        else if (!car && In(p, bPunch)) punchTap = true;
                        else if (!OnButton(p, car))
                        {
                            if (!car && p.x < W * 0.45f && p.y > H * 0.3f && joyFinger < 0)
                            {
                                joyFinger = t.fingerId; joyBase = p; joyPos = p;
                            }
                            else if (lookFinger < 0) lookFinger = t.fingerId;
                        }
                    }
                    if (t.fingerId == joyFinger)
                    {
                        joyPos = p;
                        if (ended) joyFinger = -1;
                    }
                    else if (t.fingerId == lookFinger)
                    {
                        if (t.phase == TouchPhase.Moved) look += new Vector2(t.deltaPosition.x, t.deltaPosition.y) / S * 1.15f;
                        if (ended) lookFinger = -1;
                    }
                    else if (!ended)
                    {
                        if (car)
                        {
                            if (In(p, bGas)) gas = true;
                            if (In(p, bBrake)) brake = true;
                            if (In(p, bHand)) handbrake = true;
                            if (In(p, bHorn)) horn = true;
                            if (In(p, bNitro))
                            {
                                if (!Ayarlar.nitroToggle) nitro = true;
                                else if (t.phase == TouchPhase.Began) nitroLatch = !nitroLatch;
                            }
                            if (In(p, bLeft)) left = true;
                            if (In(p, bRight)) right = true;
                        }
                        else
                        {
                            if (In(p, bSprint)) sprint = true;
                            if (In(p, bFire)) fire = true;
                        }
                    }
                }
                bool jf = false, lf = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    int id = Input.GetTouch(i).fingerId;
                    if (id == joyFinger) jf = true;
                    if (id == lookFinger) lf = true;
                }
                if (!jf) joyFinger = -1;
                if (!lf) lookFinger = -1;
            }
            else { joyFinger = -1; lookFinger = -1; }

            Vector2 jm = Vector2.zero;
            if (joyFinger >= 0)
            {
                float R = 90f * S;
                Vector2 d = joyPos - joyBase;
                if (d.magnitude > R) { joyBase = joyPos - d.normalized * R; d = joyPos - joyBase; }
                jm = new Vector2(d.x, -d.y) / R;
            }
            // klavye (bilgisayar)
            bool yazi = Yaziyor;
            bool kl = !yazi && (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)), kr = !yazi && (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow));
            bool ku = !yazi && (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)), kd = !yazi && (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow));
            Vector2 km = new Vector2((kr ? 1 : 0) - (kl ? 1 : 0), (ku ? 1 : 0) - (kd ? 1 : 0));
            move = km.sqrMagnitude > 0 ? km : jm;
            if (forceWalk) move = new Vector2(0f, 1f);
            steer = (right || kr ? 1f : 0f) - (left || kl ? 1f : 0f);
            if (!car) nitroLatch = false;
            else if (Ayarlar.nitroToggle && nitroLatch) nitro = true;
            if (playing && !yazi)
            {
                if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E)) enterTap = true;
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) menuTap = true;
                if (Input.GetKeyDown(KeyCode.M)) mapTap = true;
                if (Input.GetKeyDown(KeyCode.T) && !Galerici.Active) phoneTap = true;
                if (!car && Input.GetKeyDown(KeyCode.Space)) jumpTap = true;
                if (!car && Input.GetKeyDown(KeyCode.Q)) punchTap = true;
                if (!car && Input.GetKey(KeyCode.R)) fire = true;
                if (Input.GetKey(KeyCode.LeftShift)) { sprint = true; nitro = true; }
                if (car)
                {
                    if (Input.GetKey(KeyCode.Space)) handbrake = true;
                    if (Input.GetKey(KeyCode.H)) horn = true;
                    if (ku) gas = true;
                    if (kd) brake = true;
                }
            }
            PcGirdi(g, car, playing);
            if (Input.touchCount == 0 && !Application.isMobilePlatform && !kilitli)
            {
                if (Input.GetMouseButton(1))
                {
                    if (mouseLook) look += (Vector2)(Input.mousePosition - lastMouse) * 1.2f;
                    mouseLook = true;
                }
                else mouseLook = false;
                lastMouse = Input.mousePosition;
            }
        }

        // ---------------------------------------------------------------- cizim yardimcilari
        readonly System.Collections.Generic.Dictionary<long, GUIStyle> stCache = new System.Collections.Generic.Dictionary<long, GUIStyle>();

        /// <summary>Onbellekli stil: her karede yeni GUIStyle uretip cop toplayiciyi yormamak icin.</summary>
        GUIStyle St(GUIStyle b, float size, int align = -1, int fstyle = -1, int wrap = -1)
        {
            int fs = Mathf.Max(1, (int)(size * S * Ayarlar.TextScale));
            long k = ((((long)b.GetHashCode() * 397L + fs) * 31L + align) * 31L + fstyle) * 31L + wrap;
            GUIStyle st;
            if (stCache.TryGetValue(k, out st)) return st;
            st = new GUIStyle(b) { fontSize = fs };
            if (align >= 0) st.alignment = (TextAnchor)align;
            if (fstyle >= 0) st.fontStyle = (FontStyle)fstyle;
            if (wrap >= 0) st.wordWrap = wrap == 1;
            stCache[k] = st;
            return st;
        }

        void Styles()
        {
            if (sLabel != null && sLabel.fontSize == (int)(24 * S * Ayarlar.TextScale)) return;
            stCache.Clear();
            sLabel = new GUIStyle(GUI.skin.label) { fontSize = (int)(24 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold };
            sLabel.normal.textColor = Color.white;
            sSmall = St(sLabel, 17);
            sBig = St(sLabel, 60, (int)TextAnchor.MiddleCenter);
            Font anton = Resources.Load<Font>("Font/Anton");
            if (anton != null) { sBig = new GUIStyle(sBig) { font = anton, fontStyle = FontStyle.Normal }; }
            sCenter = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sLeft = new GUIStyle(sLabel) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            sMoney = St(sLabel, 34, (int)TextAnchor.UpperRight);
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = (int)(26 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold };
        }

        void Shadow(Rect r, string text, GUIStyle st, Color c)
        {
            text = Loc.T(text);
            if (Ayarlar.contrast) c = new Color(Mathf.Max(c.r, 0.15f), Mathf.Max(c.g, 0.15f), Mathf.Max(c.b, 0.15f), c.a > 0.05f ? 1f : c.a);
            Color old = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, c.a * 0.85f);
            GUI.Label(new Rect(r.x + 2 * S, r.y + 2 * S, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        static bool Btn(Rect r, string t, GUIStyle st)
        {
            bool b = GUI.Button(r, Loc.T(t), st);
            if (b) Erisim.Speak(Loc.T(t));
            return b;
        }

        void Box(Rect r, Color c)
        {
            if (Ayarlar.contrast && c.a > 0.3f && c.r + c.g + c.b < 0.6f) c = new Color(0f, 0f, 0f, 1f);
            GUI.color = c;
            GUI.DrawTexture(r, tWhite);
            GUI.color = Color.white;
        }

        void Circle(Vector3 b, Color c, string label, bool pressed, float arrowRot = -1f)
        {
            Rect r = new Rect(b.x - b.z, b.y - b.z, b.z * 2, b.z * 2);
            GUI.color = new Color(c.r, c.g, c.b, pressed ? 0.78f : 0.4f);
            GUI.DrawTexture(r, tCircle);
            GUI.color = new Color(1, 1, 1, 0.7f);
            GUI.DrawTexture(r, tRing);
            GUI.color = Color.white;
            if (arrowRot >= 0f)
            {
                Matrix4x4 old = GUI.matrix;
                Vector2 c2 = new Vector2(b.x, b.y);
                GUIUtility.RotateAroundPivot(arrowRot, c2);
                GUI.DrawTexture(new Rect(b.x - b.z * 0.5f, b.y - b.z * 0.5f, b.z, b.z), tArrow);
                GUI.matrix = old;
                if (string.IsNullOrEmpty(label)) return;
                GUIStyle st2 = St(sCenter, 14);
                Shadow(new Rect(r.x, r.y + r.height * 0.62f, r.width, r.height * 0.35f), label, st2, Color.white);
                return;
            }
            GUIStyle st = St(sCenter, Mathf.Min(22f, b.z / S * 0.36f));
            Shadow(r, label, st, Color.white);
        }

        void Bar(Rect r, float v, Color c)
        {
            Box(r, new Color(0, 0, 0, 0.55f));
            Box(new Rect(r.x + 2 * S, r.y + 2 * S, (r.width - 4 * S) * Mathf.Clamp01(v), r.height - 4 * S), c);
        }

        void Blip(Rect r, Vector2 p, Color c, float size, string letter = null)
        {
            c = Ayarlar.CB(c);
            float s = size * S;
            GUI.color = new Color(0, 0, 0, 0.85f);
            GUI.DrawTexture(new Rect(p.x - s / 2 - 2 * S, p.y - s / 2 - 2 * S, s + 4 * S, s + 4 * S), tDisc);
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - s / 2, p.y - s / 2, s, s), tDisc);
            GUI.color = Color.white;
            if (!string.IsNullOrEmpty(letter))
            {
                GUIStyle st = St(sCenter, s * 0.62f / S, -1, -1, 0);
                st.normal.textColor = Color.black;
                GUI.Label(new Rect(p.x - s / 2, p.y - s / 2, s, s), letter, st);
            }
        }

        // ---------------------------------------------------------------- ana cizim
        public static bool hideAll;   // test fotograflari icin tum arayuzu gizle

        void OnGUI()
        {
            if (hideAll) return;
            Game g = Game.I;
            if (g == null || g.city == null) return;
            Layout();
            Styles();
            if (Erisim.editing) return;   // dugme duzenleme ekrani ustte; alttaki dugmeler dokunma almasin
            if (Galerici.PanelOpen) return;
            Event ev = Event.current;
            // oyun HUD'u sadece cizimde calisir; sohbet dugmesi/yazma cubugu dokunma olaylarini da almali, en once cizilir
            if (g.state == GameState.Playing && Online.InRoom) ChatWidgets();
            if (g.state != GameState.Title && g.state != GameState.Photo) { CallOverlay(g); NotifToast(g); }
            if (g.state == GameState.Playing) { RaceWidgets(g); MarketWidgets(g); }
            if ((g.state == GameState.Playing || g.state == GameState.Cutscene || g.state == GameState.Dead || g.state == GameState.Busted || g.state == GameState.Taxi) && ev.type != EventType.Repaint) return;
            switch (g.state)
            {
                case GameState.Title: TitleMenu(g); RefreshOverlay(g); return;
                case GameState.Photo: return;
                case GameState.Editor: HarEditor(g); return;
                case GameState.Replay: return;
                case GameState.Paused: Menu(g); return;
                case GameState.Map: BigMap(g); return;
                case GameState.Shop: ShopMenu(g); return;
                case GameState.Phone: PhoneMenu(g); return;
                case GameState.Taxi: TaxiFade(g); return;
            }
            bool car = g.inCar;
            if (HaritaYap.Active) HarPlayUi(g);
            if (Galerici.Active || HaritaYap.Active) miniRect = new Rect(14 * S, 70 * S, 300 * S, 0f); else Minimap(g);
            GpsHint();
            Names(g);
            Stats(g);
            if (car && g.car != null) CarInfo(g.car);
            Objective(g);
            if (g.msgT > 0f)
            {
                float a = Mathf.Clamp01(g.msgT * 2f);
                Rect r = new Rect(W * 0.5f - 420 * S, H * 0.2f, 840 * S, 100 * S);
                Box(new Rect(r.x + 50 * S, r.y + 8 * S, r.width - 100 * S, r.height - 16 * S), new Color(0, 0, 0, 0.45f * a));
                Shadow(r, g.msg, sCenter, new Color(1, 1, 1, a));
            }
            if (g.bigT > 0f)
            {
                float a = Mathf.Clamp01(g.bigT);
                Box(new Rect(0, H * 0.36f, W, H * 0.24f), new Color(0, 0, 0, 0.5f * a));
                Shadow(new Rect(0, H * 0.36f, W, H * 0.24f), g.bigText, sBig, new Color(g.bigColor.r, g.bigColor.g, g.bigColor.b, a));
            }
            MarketOverlay(g);
            OnlineOverlay(g);
            RaceOverlay(g);
            PartyOverlay(g);
            if (g.state == GameState.Cutscene) { Dialogue(); return; }
            CallCard();
            if (g.state != GameState.Playing) return;
            Controls(g, car);
        }

        /// <summary>Gelen arama karti (sag ust) ve konusma altyazisi.</summary>
        void CallCard()
        {
            Calls c = Calls.I;
            if (c == null || (!c.ringing && !c.inCall)) { Calls.card = new Rect(-1, -1, 0, 0); return; }
            Rect r = new Rect(W * 0.5f - 330 * S, H * 0.13f, 660 * S, c.inCall ? 132 * S : 86 * S);
            Calls.card = r;
            Box(r, new Color(0.03f, 0.06f, 0.05f, 0.82f));
            Box(new Rect(r.x, r.y, 8 * S, r.height), new Color(0.3f, 0.95f, 0.5f));
            float pulse = c.ringing ? 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 12f) : 1f;
            GUI.color = new Color(0.3f, 0.95f, 0.5f, pulse);
            GUI.DrawTexture(new Rect(r.x + 22 * S, r.y + 18 * S, 50 * S, 50 * S), tDisc);
            GUI.color = Color.white;
            Shadow(new Rect(r.x + 22 * S, r.y + 18 * S, 50 * S, 50 * S), "TEL", St(sCenter, 15), Color.black);
            if (c.ringing)
            {
                Shadow(new Rect(r.x + 90 * S, r.y + 10 * S, r.width - 100 * S, 36 * S), c.who, St(sLeft, 26), Story.ColorOf(c.who));
                Shadow(new Rect(r.x + 90 * S, r.y + 44 * S, r.width - 100 * S, 32 * S), Pc ? "arıyor...  (açmak için Y)" : "arıyor...  (açmak için dokun)", St(sLeft, 20, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.8f));
            }
            else
            {
                Shadow(new Rect(r.x + 90 * S, r.y + 8 * S, r.width - 100 * S, 34 * S), c.speaker + "  (" + Loc.T("telefonda") + ")", St(sLeft, 23), Story.ColorOf(c.speaker));
                Shadow(new Rect(r.x + 90 * S, r.y + 42 * S, r.width - 110 * S, 86 * S), c.line, St(sLeft, 21, -1, (int)FontStyle.Normal), Color.white);
            }
        }

        void Names(Game g)
        {
            Story st = Story.I;
            if (st == null) return;
            GUIStyle ns = St(sCenter, 17, -1, -1, 0);
            foreach (Story.Npc n in st.npcs)
            {
                if (n.root == null || !n.root.gameObject.activeInHierarchy) continue;
                Vector3 hp = n.root.position + Vector3.up * 2.15f;
                float d = Vector3.Distance(hp, g.cam.transform.position);
                if (d > 28f) continue;
                Vector3 sp = g.cam.WorldToScreenPoint(hp);
                if (sp.z <= 0f) continue;
                float a = Mathf.Clamp01((28f - d) / 8f);
                Shadow(new Rect(sp.x - 120 * S, H - sp.y - 16 * S, 240 * S, 28 * S), n.name, ns, new Color(n.color.r, n.color.g, n.color.b, a));
            }
        }

        void Stats(Game g)
        {
            if (showFps)
                Shadow(new Rect(miniRect.x, H - 34 * S, 200 * S, 30 * S), Mathf.RoundToInt(fpsShown) + " FPS", St(sLeft, 20), fpsShown >= 55f ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.6f, 0.3f));
            float rx = W - 450 * S;
            if (Galerici.Active) Shadow(new Rect(rx, 16 * S, 360 * S, 44 * S), Util.Money(Galerici.I.d.cash), sMoney, new Color(0.4f, 0.85f, 1f));
            else Shadow(new Rect(rx, 16 * S, 360 * S, 44 * S), Util.Money(g.money), sMoney, new Color(0.45f, 0.95f, 0.45f));
            int hh = (14 + (int)(Time.time / 60f)) % 24, mm = (int)(Time.time % 60f);
            GUIStyle clock = St(sMoney, 22);
            Shadow(new Rect(rx, 58 * S, 360 * S, 30 * S), hh.ToString("00") + ":" + mm.ToString("00"), clock, Color.white);
            if (Account.I != null && Account.I.IsFounder) Shadow(new Rect(rx + 60 * S, 58 * S, 200 * S, 30 * S), "★ KURUCU", St(sLeft, 20), new Color(1f, 0.8f, 0.2f));
            Bar(new Rect(W - 390 * S, 92 * S, 300 * S, 14 * S), g.health / 100f, g.health > 30 ? new Color(0.35f, 0.85f, 0.35f) : new Color(0.95f, 0.25f, 0.2f));
            float y = 110 * S;
            if (g.armor > 0f) { Bar(new Rect(W - 390 * S, y, 300 * S, 10 * S), g.armor / 100f, new Color(0.35f, 0.6f, 1f)); y += 14 * S; }
            for (int i = 0; i < 5; i++)
            {
                Rect sr = new Rect(W - 90 * S - (5 - i) * 46 * S, y + 4 * S, 40 * S, 40 * S);
                bool on = i < Wanted.I.stars;
                bool flash = on && !Wanted.I.seen && !Ayarlar.epi && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f;
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(new Rect(sr.x + 2 * S, sr.y + 2 * S, sr.width, sr.height), tStar);
                GUI.color = on ? (flash ? new Color(1f, 1f, 1f, 0.5f) : new Color(1f, 0.85f, 0.2f)) : new Color(1f, 1f, 1f, 0.22f);
                GUI.DrawTexture(sr, tStar);
            }
            GUI.color = Color.white;
            if (g.hasGun && !g.inCar)
                Shadow(new Rect(rx, y + 46 * S, 360 * S, 30 * S), "TABANCA  " + g.ammo, St(sMoney, 20), g.ammo > 0 ? Color.white : new Color(1f, 0.4f, 0.3f));
        }

        void CarInfo(Vehicle v)
        {
            int kmh = Mathf.RoundToInt((v.Drifting ? v.Speed : Mathf.Abs(v.ForwardSpeed)) * 3.6f);   // driftte yana kayarken de gercek hiz
            Gauge(v, kmh);
            Bar(new Rect(W * 0.5f - 85 * S, H - 22 * S, 80 * S, 9 * S), v.health / 1000f, new Color(0.95f, 0.6f, 0.15f));
            Bar(new Rect(W * 0.5f + 5 * S, H - 22 * S, 80 * S, 9 * S), v.nitro, new Color(0.3f, 0.6f, 1f));
            if (v.driftScore > 12f)
                Shadow(new Rect(W * 0.5f - 200 * S, H * 0.62f, 400 * S, 50 * S), "DRİFT  " + Mathf.RoundToInt(v.driftScore), St(sCenter, 34), new Color(1f, 0.85f, 0.25f));
            if (v.airT > 0.6f)
                Shadow(new Rect(W * 0.5f - 200 * S, H * 0.55f, 400 * S, 50 * S), "HAVADA! " + v.airT.ToString("0.0") + " sn", St(sCenter, 30), Color.white);
        }

        /// <summary>Hiz gostergesi: 5 tema (Ayarlar > Grafik).</summary>
        void Gauge(Vehicle v, int kmh)
        {
            float ratio = Mathf.Clamp01(Mathf.Abs(v.ForwardSpeed) / Mathf.Max(1f, v.def.maxSpeed));
            switch (Ayarlar.gauge)
            {
                case 1:   // neon: yay seklinde noktalar
                    {
                        Vector2 c = new Vector2(W * 0.5f, H - 40 * S);
                        for (int i = 0; i < 24; i++)
                        {
                            float u = i / 23f, ang = Mathf.Lerp(200f, -20f, u) * Mathf.Deg2Rad;
                            Vector2 p = c + new Vector2(Mathf.Cos(ang), -Mathf.Sin(ang)) * 92 * S;
                            GUI.color = u <= ratio ? Color.Lerp(new Color(0.1f, 1f, 0.95f), new Color(1f, 0.2f, 0.9f), u) : new Color(1, 1, 1, 0.15f);
                            GUI.DrawTexture(new Rect(p.x - 6 * S, p.y - 6 * S, 12 * S, 12 * S), tDisc);
                        }
                        GUI.color = Color.white;
                        Shadow(new Rect(W * 0.5f - 120 * S, H - 100 * S, 240 * S, 50 * S), kmh.ToString(), St(sCenter, 44), new Color(0.5f, 1f, 1f));
                        Shadow(new Rect(W * 0.5f - 120 * S, H - 56 * S, 240 * S, 24 * S), "km/h", St(sCenter, 16), new Color(1f, 0.5f, 1f));
                        break;
                    }
                case 2:   // spor: buyuk rakam + devir cubugu
                    {
                        Rect bar = new Rect(W * 0.5f - 160 * S, H - 112 * S, 320 * S, 12 * S);
                        Box(bar, new Color(0, 0, 0, 0.5f));
                        float rpm = Mathf.Repeat(ratio * 5.5f, 1f) * 0.85f + 0.15f;
                        Box(new Rect(bar.x, bar.y, bar.width * rpm, bar.height), rpm > 0.85f ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.75f, 0.1f));
                        Shadow(new Rect(W * 0.5f - 160 * S, H - 98 * S, 320 * S, 56 * S), kmh.ToString(), St(sCenter, 50), new Color(1f, 0.25f, 0.2f));
                        Shadow(new Rect(W * 0.5f + 70 * S, H - 66 * S, 100 * S, 24 * S), "KM/H", St(sLeft, 15), Color.white);
                        break;
                    }
                case 3:   // retro: amber dijital
                    {
                        Rect r = new Rect(W * 0.5f - 110 * S, H - 100 * S, 220 * S, 62 * S);
                        Box(r, new Color(0.08f, 0.04f, 0f, 0.85f));
                        Shadow(r, kmh.ToString("000") + " km/h", St(sCenter, 36), new Color(1f, 0.65f, 0.1f));
                        break;
                    }
                case 4:   // sade
                    Shadow(new Rect(W * 0.5f - 100 * S, H - 74 * S, 200 * S, 30 * S), kmh + " km/h", St(sCenter, 24), new Color(1, 1, 1, 0.85f));
                    return;
                default:
                    Shadow(new Rect(W * 0.5f - 160 * S, H - 96 * S, 320 * S, 50 * S), kmh + " km/h", St(sCenter, 40), Color.white);
                    break;
            }
            Shadow(new Rect(W * 0.5f - 220 * S, H - 52 * S, 440 * S, 28 * S), v.def.name, St(sCenter, 19), new Color(1, 1, 1, 0.85f));
        }

        void Objective(Game g)
        {
            Missions m = Missions.I;
            bool hasObj = m != null && !string.IsNullOrEmpty(m.objective);
            if (hasObj)
            {
                string txt = m.objective + (m.timeLeft > 0 ? "   " + Mathf.CeilToInt(m.timeLeft) + " sn" : "");
                Rect or = new Rect(W * 0.5f - 360 * S, 14 * S, 720 * S, 42 * S);
                Box(or, new Color(0, 0, 0, 0.4f));
                Shadow(or, txt, sCenter, new Color(1f, 0.92f, 0.3f));
            }
            Vector3 tgt = Vector3.zero;
            bool show = false;
            if (m != null && m.hasTarget) { tgt = m.target; show = true; }
            else if (g.hasWaypoint) { tgt = g.waypoint; show = true; }
            if (!show) return;
            Vector3 to = Util.Flat(tgt - g.PlayerPos);
            float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - g.cam.transform.eulerAngles.y;
            Vector2 c = new Vector2(W * 0.5f, (hasObj ? 92 : 50) * S);
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, c);
            GUI.color = m != null && m.hasTarget ? new Color(1f, 0.85f, 0.1f, 0.95f) : new Color(0.8f, 0.4f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(c.x - 22 * S, c.y - 22 * S, 44 * S, 44 * S), tArrow);
            GUI.matrix = old;
            GUI.color = Color.white;
            Shadow(new Rect(W * 0.5f - 100 * S, c.y + 20 * S, 200 * S, 30 * S), Mathf.RoundToInt(to.magnitude) + " m", St(sCenter, 20), Color.white);
        }

        void Dialogue()
        {
            Story st = Story.I;
            if (st == null || !st.talking) return;
            Rect r = new Rect(W * 0.5f - 520 * S, H - 210 * S, 1040 * S, 170 * S);
            Box(r, new Color(0, 0, 0, 0.72f));
            Shadow(new Rect(r.x + 24 * S, r.y + 14 * S, r.width - 48 * S, 36 * S), st.speaker, St(sLeft, 26), Story.ColorOf(st.speaker));
            Shadow(new Rect(r.x + 24 * S, r.y + 54 * S, r.width - 48 * S, 100 * S), st.line, St(sLeft, 25, -1, (int)FontStyle.Normal), Color.white);
            Shadow(new Rect(r.xMax - 210 * S, r.yMax - 34 * S, 200 * S, 30 * S), Pc ? "BOŞLUK ›" : "dokun ›", St(sSmall, 17, (int)TextAnchor.MiddleRight), new Color(1, 1, 1, 0.6f));
        }

        void Controls(Game g, bool car)
        {
            if (Pc) { PcEkran(g, car); return; }
            if (g.Riding)
            {
                Circle(bEnter, new Color(0.95f, 0.85f, 0.2f), "İN", false);
                Circle(bMenu, new Color(0.2f, 0.2f, 0.25f), "II", false);
                if (!Galerici.Active) Circle(bPhone, new Color(0.15f, 0.55f, 0.35f), "TEL", false);
                return;
            }
            if (car)
            {
                Circle(bLeft, new Color(0.25f, 0.25f, 0.3f), "", steer < -0.5f, 270f);
                Circle(bRight, new Color(0.25f, 0.25f, 0.3f), "", steer > 0.5f, 90f);
                Circle(bGas, new Color(0.2f, 0.85f, 0.3f), "GAZ", gas, 0f);
                Circle(bBrake, new Color(0.9f, 0.25f, 0.2f), "FREN", brake, 180f);
                Circle(bHand, new Color(0.95f, 0.7f, 0.15f), "EL\nFRENİ", handbrake);
                Circle(bNitro, new Color(0.25f, 0.55f, 1f), "NİTRO", nitro);
                Circle(bHorn, new Color(0.6f, 0.6f, 0.7f), "KORNA", horn);
                Circle(bCam, new Color(0.45f, 0.65f, 0.8f), CameraRig.inside ? "DIŞ\nKAM" : "İÇ\nKAM", false);
            }
            else
            {
                if (joyFinger >= 0)
                {
                    float R = 90f * S;
                    GUI.color = new Color(1, 1, 1, 0.25f);
                    GUI.DrawTexture(new Rect(joyBase.x - R, joyBase.y - R, 2 * R, 2 * R), tCircle);
                    GUI.color = new Color(1, 1, 1, 0.6f);
                    GUI.DrawTexture(new Rect(joyPos.x - R * 0.45f, joyPos.y - R * 0.45f, R * 0.9f, R * 0.9f), tCircle);
                    GUI.color = Color.white;
                }
                else
                {
                    float R = 90f * S;
                    GUI.color = new Color(1, 1, 1, 0.12f);
                    GUI.DrawTexture(new Rect(150 * S - R, H - 170 * S - R, 2 * R, 2 * R), tCircle);
                    GUI.color = Color.white;
                    Shadow(new Rect(150 * S - R, H - 182 * S, 2 * R, 24 * S), "HAREKET", St(sCenter, 15), new Color(1, 1, 1, 0.45f));
                }
                Circle(bJump, new Color(0.3f, 0.6f, 1f), "ZIPLA", false);
                Circle(bPunch, new Color(0.9f, 0.5f, 0.25f), "VUR", false);
                if (g.hasGun) Circle(bFire, new Color(0.9f, 0.15f, 0.15f), "ATEŞ", fire);
                Circle(bSprint, new Color(0.3f, 0.85f, 0.5f), "KOŞ", sprint);
            }
            if (car || g.nearCar != null)
                Circle(bEnter, new Color(0.95f, 0.85f, 0.2f), car ? "İN" : "BİN", false);
            else if (g.nearRemote != null)
                Circle(bEnter, new Color(0.3f, 0.8f, 1f), "YOLCU\nBİN", false);
            Circle(bMenu, new Color(0.2f, 0.2f, 0.25f), "II", false);
            if (!Galerici.Active) Circle(bPhone, new Color(0.15f, 0.55f, 0.35f), "TEL", false);
        }

        // ---------------------------------------------------------------- mini harita
        Vector2 ToMini(Vector3 w, Vector3 pp, float k)
        {
            return miniRect.center + new Vector2(w.x - pp.x, -(w.z - pp.z)) * k;
        }

        void MiniBlip(Vector3 w, Vector3 pp, float k, Color c, float size, bool clamp, string letter = null)
        {
            c = Ayarlar.CB(c);
            Vector2 p = ToMini(w, pp, k);
            float s = size * S;
            if (!miniRect.Contains(p))
            {
                if (!clamp) return;
                p.x = Mathf.Clamp(p.x, miniRect.xMin + s / 2, miniRect.xMax - s / 2);
                p.y = Mathf.Clamp(p.y, miniRect.yMin + s / 2, miniRect.yMax - s / 2);
            }
            Blip(miniRect, p, c, size, letter);
        }

        void Minimap(Game g)
        {
            Rect r = miniRect;
            Box(new Rect(r.x - 4 * S, r.y - 4 * S, r.width + 8 * S, r.height + 8 * S), new Color(0, 0, 0, 0.65f));
            Vector3 pp = g.PlayerPos;
            float range = g.inCar ? 230f : 150f;
            City.DrawMap(r, pp.x, pp.z, range / 2f);
            float k = r.width / range;
            if (Wanted.I.stars > 0 && !Wanted.I.seen)
            {
                Vector2 p = ToMini(Wanted.I.lastSeen, pp, k);
                float rad = Wanted.I.SearchRadius * k;
                GUI.BeginGroup(r);
                GUI.color = new Color(1f, 0.2f, 0.2f, 0.18f + 0.08f * Mathf.Sin(Time.time * 4f));
                GUI.DrawTexture(new Rect(p.x - r.x - rad, p.y - r.y - rad, rad * 2, rad * 2), tDisc);
                GUI.EndGroup();
                GUI.color = Color.white;
            }
            // GPS rotasi (yollar uzerinden)
            if (Gps.active && Gps.route.Count > 1)
            {
                Color rc = Gps.mission ? Gps.color : new Color(0.75f, 0.35f, 1f);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 1; i < Gps.route.Count; i++)
                    {
                        Vector2 a = ToMini(Gps.route[i - 1], pp, k), b = ToMini(Gps.route[i], pp, k);
                        if (ClipSeg(ref a, ref b, miniRect))
                            Line(a, b, pass == 0 ? 9f * S : 5.5f * S, pass == 0 ? new Color(0f, 0f, 0f, 0.55f) : rc);
                    }
                GUI.color = Color.white;
            }
            foreach (PoliceAI p in PoliceAI.All)
                if (p != null && !p.leaving) MiniBlip(p.transform.position, pp, k, Mathf.Repeat(Time.time * 3, 1) < 0.5f ? new Color(1f, 0.15f, 0.15f) : new Color(0.2f, 0.4f, 1f), 9, false);
            foreach (Gunman gm in Gunman.All)
                if (gm != null && !gm.dead && (gm.faction == Faction.Gang ? gm.hostile || gm.mission : true)) MiniBlip(gm.transform.position, pp, k, gm.faction == Faction.Gang ? new Color(1f, 0.25f, 0.2f) : new Color(0.3f, 0.5f, 1f), 7, false);
            Missions m = Missions.I;
            Shops sh = Shops.I;
            if (sh != null)
                for (int i = 0; i < sh.pos.Count; i++) MiniBlip(sh.pos[i], pp, k, Shops.Colors[(int)sh.kinds[i]], 13, false, Shops.Names[(int)sh.kinds[i]].Substring(0, 1));
            if (m != null && !m.external && !m.Busy)
                foreach (Vector3 s in m.startPoints) MiniBlip(s, pp, k, new Color(1f, 0.8f, 0.1f), 11, false, "C");
            Story st = Story.I;
            if (st != null && st.giverVisible) MiniBlip(st.giverPos, pp, k, st.giverColor, 17, true, st.giverLetter);
            if (m != null && m.raceCps != null)
                for (int i = m.raceCps.Count - 1; i > m.raceIdx; i--)
                    MiniBlip(m.raceCps[i], pp, k, new Color(1f, 0.8f, 0.15f, 0.85f), 12, false, (i + 1).ToString());
            if (m != null && m.hasTarget) MiniBlip(m.target, pp, k, new Color(1f, 0.95f, 0.2f), Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? 18 : 15, true, m.raceCps != null ? (m.raceIdx + 1).ToString() : null);
            else if (g.hasWaypoint) MiniBlip(g.waypoint, pp, k, new Color(0.8f, 0.4f, 1f), 13, true);
            MiniBlip(City.LotCenter, pp, k, Shops.Colors[(int)ShopKind.Pazar], 13, false, "O");
            if (Race.I != null && Race.I.Active) MiniBlip(Race.I.NextCp, pp, k, new Color(1f, 0.85f, 0.15f), 18, true, (Race.I.cp + 1).ToString());
            if (Online.InRoom && Online.I != null && Online.I.partyKind == Online.PartyChase && !Online.I.IAmKacak && Online.I.partyT > Online.HeadStart)
            {
                Vector3 kpos;
                if (Online.I.KacakPos(out kpos)) MiniBlip(kpos, pp, k, Mathf.Repeat(Time.time * 3f, 1f) < 0.5f ? new Color(1f, 0.15f, 0.15f) : new Color(1f, 0.6f, 0.2f), 20, true, "K");
            }
            foreach (City.MtnSite ms in City.mtnSites) MiniBlip(ms.c, pp, k, MtnColor(ms.kind), 12, false, MtnLetter(ms.kind));
            if (Economy.I != null) foreach (Vector3 am in Economy.I.Atms) MiniBlip(am, pp, k, new Color(0.2f, 0.6f, 1f), 11, false, "B");
            if (Online.InRoom && Online.I != null)
                foreach (RemotePlayer rp in Online.I.remotes.Values)
                    if (rp.placed) MiniBlip(rp.drawPos, pp, k, new Color(1f, 0.35f, 0.75f), 16, true, string.IsNullOrEmpty(rp.name) ? "?" : rp.name.Substring(0, 1).ToUpperInvariant());
            float yaw = g.inCar && g.car != null ? g.car.transform.eulerAngles.y : g.player.transform.eulerAngles.y;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, r.center);
            GUI.DrawTexture(new Rect(r.center.x - 11 * S, r.center.y - 11 * S, 22 * S, 22 * S), tArrow);
            GUI.matrix = old;
            Shadow(new Rect(r.x, r.yMax - 24 * S, r.width, 22 * S), Pc ? "HARİTA: M" : "HARİTA için dokun", St(sCenter, 13), new Color(1, 1, 1, 0.6f));
        }

        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            GUI.color = c;
            GUI.DrawTexture(new Rect(a.x - w / 2, a.y - w / 2, w, w), tDisc);
            GUI.DrawTexture(new Rect(b.x - w / 2, b.y - w / 2, w, w), tDisc);
            if (len < 0.5f) return;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.DrawTexture(new Rect(a.x, a.y - w / 2, len, w), tWhite);
            GUI.matrix = old;
        }

        /// <summary>Liang-Barsky: parcayi dikdortgene kirpar.</summary>
        static bool ClipSeg(ref Vector2 a, ref Vector2 b, Rect r)
        {
            float t0 = 0f, t1 = 1f;
            Vector2 d = b - a;
            float[] p = { -d.x, d.x, -d.y, d.y };
            float[] q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(p[i]) < 1e-6f) { if (q[i] < 0f) return false; continue; }
                float t = q[i] / p[i];
                if (p[i] < 0f) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            Vector2 na = a + d * t0, nb = a + d * t1;
            a = na; b = nb;
            return true;
        }

        void GpsHint()
        {
            if (!Gps.active || string.IsNullOrEmpty(Gps.hint)) return;
            Rect r = new Rect(miniRect.x - 4 * S, miniRect.yMax + 8 * S, miniRect.width + 8 * S, 46 * S);
            Box(r, new Color(0f, 0f, 0f, 0.6f));
            Color rc = Gps.mission ? Gps.color : new Color(0.8f, 0.45f, 1f);
            Vector2 c = new Vector2(r.x + 26 * S, r.center.y);
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(Gps.turn * 90f, c);
            GUI.color = rc;
            GUI.DrawTexture(new Rect(c.x - 15 * S, c.y - 15 * S, 30 * S, 30 * S), tArrow);
            GUI.matrix = old;
            GUI.color = Color.white;
            Shadow(new Rect(r.x + 50 * S, r.y, r.width - 54 * S, r.height), Gps.hint, St(sLeft, 17, (int)TextAnchor.MiddleLeft), Color.white);
        }

        void RouteDots(Game g, Vector3 pp, float k)
        {
            int ai, aj, bi, bj;
            City.NearestNode(pp, out ai, out aj);
            City.NearestNode(g.waypoint, out bi, out bj);
            Vector3 prev = pp;
            int ci = ai, cj = aj;
            int guard = 0;
            GUI.color = new Color(0.8f, 0.4f, 1f, 0.9f);
            while (guard++ < 30)
            {
                Vector3 n = City.Node(ci, cj);
                DotLine(prev, n, pp, k);
                prev = n;
                if (ci == bi && cj == bj) break;
                if (ci != bi) ci += ci < bi ? 1 : -1; else cj += cj < bj ? 1 : -1;
            }
            DotLine(prev, g.waypoint, pp, k);
            GUI.color = Color.white;
        }

        void DotLine(Vector3 a, Vector3 b, Vector3 pp, float k)
        {
            float len = Util.FlatDist(a, b);
            for (float t = 0; t < len; t += 9f)
            {
                Vector2 p = ToMini(Vector3.Lerp(a, b, t / len), pp, k);
                if (miniRect.Contains(p)) GUI.DrawTexture(new Rect(p.x - 2.5f * S, p.y - 2.5f * S, 5 * S, 5 * S), tDisc);
            }
        }

        // ---------------------------------------------------------------- buyuk harita
        public static bool bmInit, bmLegend = true, bmMoved, bmDown;
        static float bmLegH, bmPingT;
        static Vector3 bmPing;
        public static float bmCx = -5300f, bmCz = 0f, bmHalf = 6900f;
        static Vector2 bmLegScroll, bmDownPos;

        void BBlip(Rect r, Vector2 p, Color c, float size, string letter = null)
        {
            if (p.x < -40f || p.x > W + 40f || p.y < -40f || p.y > H + 40f) return;
            Blip(r, p, c, size, letter);
        }

        void BigMap(Game g)
        {
            if (!bmInit) { bmInit = true; bmCx = g.PlayerPos.x; bmCz = g.PlayerPos.z; bmHalf = 1100f; }
            Event ev0 = Event.current;
            Box(new Rect(0, 0, W, H), new Color(0.43f, 0.58f, 0.75f, 1f));
            float L = Mathf.Max(W, H);
            Rect r = new Rect((W - L) / 2f, (H - L) / 2f, L, L);
            // iki parmakla yakinlastirma
            if (ev0.type == EventType.Repaint && Input.touchCount == 2)
            {
                Touch ta = Input.GetTouch(0), tb = Input.GetTouch(1);
                float d1 = (ta.position - tb.position).magnitude, d0 = ((ta.position - ta.deltaPosition) - (tb.position - tb.deltaPosition)).magnitude;
                if (d0 > 2f && d1 > 2f) bmHalf *= d0 / d1;
            }
            bmHalf = Mathf.Clamp(bmHalf, 220f, 9500f);
            float MR = bmHalf;
            // UI alanlari (haritaya dokunma/surukleme bunlarin ustunde sayilmaz)
            float bh = 70 * S, by0 = H - bh - 16 * S;
            Rect legR = new Rect(W - 500 * S, 96 * S, 484 * S, by0 - 96 * S - 12 * S);
            Rect barR = new Rect(0, by0 - 8 * S, W, bh + 24 * S);
            Rect topR = new Rect(0, 0, W, 90 * S);
            // kaydir / dokununca GPS
            if (ev0.type == EventType.MouseDown) { bmDown = !barR.Contains(ev0.mousePosition) && !topR.Contains(ev0.mousePosition) && !(bmLegend && legR.Contains(ev0.mousePosition)); bmMoved = false; bmDownPos = ev0.mousePosition; }
            else if (ev0.type == EventType.MouseDrag && bmDown && Input.touchCount < 2)
            {
                if ((ev0.mousePosition - bmDownPos).magnitude > 14f * S) bmMoved = true;
                if (bmMoved) { float k0 = 2f * MR / L; bmCx -= ev0.delta.x * k0; bmCz += ev0.delta.y * k0; }
            }
            bmCx = Mathf.Clamp(bmCx, -12000f, 2300f); bmCz = Mathf.Clamp(bmCz, -2000f, 2000f);
            City.DrawMap(r, bmCx, bmCz, MR);
            System.Func<Vector3, Vector2> P = w => new Vector2(r.x + (w.x - bmCx + MR) / (2 * MR) * r.width, r.y + (1f - (w.z - bmCz + MR) / (2 * MR)) * r.height);
            bool bigZoom = false;
            if (bmHalf < 4200f)
            {
                BBlip(r, P(City.townCenter), new Color(0.3f, 0.75f, 1f), 22, "L");
                BBlip(r, P(new Vector3(-120f, 0, -800f)), new Color(1f, 0.3f, 0.3f), 22, "R");
                BBlip(r, P(City.summit), new Color(0.9f, 0.9f, 0.95f), 20, "Z");
                BBlip(r, P(City.LotCenter), Shops.Colors[(int)ShopKind.Pazar], 20, "O");
                foreach (City.MtnSite ms in City.mtnSites) BBlip(r, P(ms.c), MtnColor(ms.kind), 18, MtnLetter(ms.kind));
                if (Economy.I != null) foreach (Vector3 am in Economy.I.Atms) BBlip(r, P(am), new Color(0.2f, 0.6f, 1f), 16, "B");
                if (City.mtnGrid.Count > 0) BBlip(r, P(City.mtnGrid[0]), new Color(1f, 0.85f, 0.15f), 18, "Y");
                BBlip(r, P(City.IslandC), new Color(0.95f, 0.85f, 0.5f), 20, "A");
                BBlip(r, P(City.FerryMain), new Color(1f, 1f, 1f), 16, "F");
                BBlip(r, P(City.FerryIsland), new Color(1f, 1f, 1f), 16, "F");
                BBlip(r, P(City.GarageC), new Color(0.6f, 0.62f, 0.7f), 16, "O");
                BBlip(r, P(City.MeetC), new Color(1f, 0.5f, 0.1f), 16, "M");
                BBlip(r, P(City.CinemaC), new Color(0.7f, 0.3f, 0.9f), 16, "S");
                BBlip(r, P(City.ThruC), new Color(0.95f, 0.35f, 0.2f), 16, "Y");
                BBlip(r, P(City.WashC), new Color(0.2f, 0.7f, 0.95f), 16, "W");
                BBlip(r, P(Atolye.DynoC), new Color(0.95f, 0.3f, 0.1f), 16, "D");
                BBlip(r, P(Atolye.KursC), new Color(0.2f, 0.6f, 1f), 16, "E");
            }
            Shops sh = Shops.I;
            if (sh != null)
                for (int i = 0; i < sh.pos.Count; i++) BBlip(r, P(sh.pos[i]), Shops.Colors[(int)sh.kinds[i]], 20, Shops.Names[(int)sh.kinds[i]].Substring(0, 1));
            Missions m = Missions.I;
            if (m != null && !m.external && !m.Busy)
                foreach (Vector3 s in m.startPoints) BBlip(r, P(s), new Color(1f, 0.8f, 0.1f), 18, "C");
            BBlip(r, P(g.city.policeSpawn), new Color(0.3f, 0.5f, 1f), 16, "P");
            BBlip(r, P(g.city.hospitalSpawn), new Color(1f, 0.35f, 0.35f), 16, "+");
            foreach (PoliceAI p in PoliceAI.All) if (p != null && !p.leaving) BBlip(r, P(p.transform.position), new Color(1f, 0.15f, 0.15f), 10);
            if (Gps.active && Gps.route.Count > 1)
            {
                Color rc = Gps.mission ? Gps.color : new Color(0.75f, 0.35f, 1f);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 1; i < Gps.route.Count; i++)
                        Line(P(Gps.route[i - 1]), P(Gps.route[i]), pass == 0 ? 8f * S : 4.5f * S, pass == 0 ? new Color(0f, 0f, 0f, 0.6f) : rc);
                GUI.color = Color.white;
                Shadow(new Rect(r.x + 8 * S, r.yMax - 34 * S, r.width, 30 * S), "Rota: " + Mathf.RoundToInt(Gps.total) + " m", St(sLeft, 18), Color.white);
            }
            Story st = Story.I;
            if (st != null && st.giverVisible) BBlip(r, P(st.giverPos), st.giverColor, 28, st.giverLetter);
            if (m != null && m.raceCps != null)
            {
                for (int i = Mathf.Max(1, m.raceIdx + 1); i < m.raceCps.Count; i++)
                    Line(P(m.raceCps[i - 1]), P(m.raceCps[i]), 5f * S, new Color(1f, 0.8f, 0.15f, 0.8f));
                GUI.color = Color.white;
                for (int i = m.raceIdx + 1; i < m.raceCps.Count; i++) BBlip(r, P(m.raceCps[i]), new Color(1f, 0.8f, 0.15f), 18, (i + 1).ToString());
            }
            if (m != null && m.hasTarget) BBlip(r, P(m.target), new Color(1f, 0.95f, 0.2f), 24, m.raceCps != null ? (m.raceIdx + 1).ToString() : null);
            if (g.hasWaypoint) BBlip(r, P(g.waypoint), new Color(0.8f, 0.4f, 1f), 20, "X");
            Vector2 pp = P(g.PlayerPos);
            float yaw = g.inCar && g.car != null ? g.car.transform.eulerAngles.y : g.player.transform.eulerAngles.y;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, pp);
            GUI.DrawTexture(new Rect(pp.x - 14 * S, pp.y - 14 * S, 28 * S, 28 * S), tArrow);
            GUI.matrix = old;

            if (ev0.type == EventType.MouseUp && bmDown && !bmMoved)
            {
                float u = (ev0.mousePosition.x - r.x) / r.width, v = 1f - (ev0.mousePosition.y - r.y) / r.height;
                g.waypoint = new Vector3(u * 2 * MR - MR + bmCx, 0f, v * 2 * MR - MR + bmCz);
                g.hasWaypoint = true;
                bmDown = false;
            }
            if (ev0.type == EventType.MouseUp) bmDown = false;

            // baslik
            Shadow(new Rect(20 * S, 14 * S, W * 0.6f, 50 * S), "CEYO CITY HARİTASI", St(sLeft, 32), Color.white);
            Shadow(new Rect(20 * S, 56 * S, W * 0.6f, 30 * S), "Kaydır: sürükle  •  Yakınlaştır: iki parmak / + −  •  Dokun: GPS hedefi", St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.8f));
            // lejant paneli (sagda; satira dokun = haritada orayi goster)
            if (bmLegend)
            {
                Box(legR, new Color(0.05f, 0.06f, 0.09f, 0.92f));
                Shadow(new Rect(legR.x + 12 * S, legR.y + 4 * S, legR.width - 24 * S, 30 * S), "Dokun: haritada nerede olduğunu göster", St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1f, 0.85f, 0.3f));
                Rect view = new Rect(legR.x + 8 * S, legR.y + 36 * S, legR.width - 16 * S, legR.height - 44 * S);
                Rect content = new Rect(0, 0, view.width - 24 * S, bmLegH > 0f ? bmLegH : 2000 * S);
                bmLegScroll = DragScroll(view, bmLegScroll, content);
                float ly = 0f, lw = content.width;
                System.Collections.Generic.List<Vector3> one = new System.Collections.Generic.List<Vector3>();
                System.Func<Vector3, System.Collections.Generic.List<Vector3>> L1 = v => { System.Collections.Generic.List<Vector3> l = new System.Collections.Generic.List<Vector3>(1); l.Add(v); return l; };
                LegRow(ref ly, lw, new Color(0.3f, 0.75f, 1f), "L", "Liman Kasabası", "Sahil kasabası", L1(City.townCenter), g);
                LegRow(ref ly, lw, new Color(1f, 0.3f, 0.3f), "R", "Ceyo Ring", "Yarış pisti", L1(new Vector3(-120f, 0, -800f)), g);
                LegRow(ref ly, lw, new Color(0.9f, 0.9f, 0.95f), "Z", "Dağ zirvesi", "Dağ yolunun en tepesi", L1(City.summit), g);
                if (City.mtnGrid.Count > 0) LegRow(ref ly, lw, new Color(1f, 0.85f, 0.15f), "Y", "Dağ yarışı", "Dağ yarışının başladığı yer", L1(City.mtnGrid[0]), g);
                if (Economy.I != null) LegRow(ref ly, lw, new Color(0.2f, 0.6f, 1f), "B", "ATM", "Bankadaki parana bak / çek", new System.Collections.Generic.List<Vector3>(Economy.I.Atms), g);
                LegRow(ref ly, lw, new Color(0.95f, 0.85f, 0.5f), "A", "Zıp Adası", "Feribotla (F) gidilen ada", L1(City.IslandC), g);
                LegRow(ref ly, lw, Color.white, "F", "Feribot", "Adaya geçiş iskelesi", L1(City.FerryMain), g);
                LegRow(ref ly, lw, new Color(1f, 0.5f, 0.1f), "M", "Buluşma alanı", "Araba buluşması", L1(City.MeetC), g);
                LegRow(ref ly, lw, new Color(0.6f, 0.62f, 0.7f), "O", "Otopark", "Arabanı park et", L1(City.GarageC), g);
                LegRow(ref ly, lw, new Color(0.7f, 0.3f, 0.9f), "S", "Sinema", "Film izle", L1(City.CinemaC), g);
                LegRow(ref ly, lw, new Color(0.95f, 0.35f, 0.2f), "Y", "Burger", "Arabadan yemek al", L1(City.ThruC), g);
                LegRow(ref ly, lw, new Color(0.2f, 0.7f, 0.95f), "W", "Oto yıkama", "Arabanı yıka", L1(City.WashC), g);
                LegRow(ref ly, lw, new Color(0.95f, 0.3f, 0.1f), "D", "Dyno", "Arabanın gücünü ölç", L1(Atolye.DynoC), g);
                LegRow(ref ly, lw, new Color(0.2f, 0.6f, 1f), "E", "Ehliyet kursu", "Sürüş sınavları", L1(Atolye.KursC), g);
                System.Collections.Generic.List<Vector3> dr = new System.Collections.Generic.List<Vector3>(), cp = new System.Collections.Generic.List<Vector3>();
                foreach (City.MtnSite ms in City.mtnSites) { if (ms.kind == City.SiteDrift) dr.Add(ms.c); else if (ms.kind == City.SiteCamp) cp.Add(ms.c); }
                if (dr.Count > 0) LegRow(ref ly, lw, MtnColor(City.SiteDrift), "D", "Dağ Drift Parkı", "Rampalı drift alanı", dr, g);
                if (cp.Count > 0) LegRow(ref ly, lw, MtnColor(City.SiteCamp), "K", "Kamp / Kulübe", "Göl ve seyir noktası", cp, g);
                if (st != null && st.progress < Story.Count && st.giverVisible)
                    LegRow(ref ly, lw, st.giverColor, st.giverLetter, "Hikâye " + (st.progress + 1) + "/" + Story.Count, "Sıradaki hikâye görevi", L1(st.giverPos), g);
                if (m != null && !m.external && !m.Busy && m.startPoints.Count > 0)
                    LegRow(ref ly, lw, new Color(1f, 0.8f, 0.1f), "C", "Yan görevler", "Taksi, teslimat, yarış", new System.Collections.Generic.List<Vector3>(m.startPoints), g);
                string[] shopDesc = { "Araba satın al", "Arabanı tamir et, aranmayı sil", "Silah ve mermi al", "Arabanı sat / hurdaya ver", "Arabanı çektir", "Spoiler, kit, boya, jant", "Arabalarını sakla", "Oyuncuların arabaları" };
                if (sh != null)
                    for (int i = 0; i < Shops.Names.Length; i++)
                    {
                        System.Collections.Generic.List<Vector3> sp = new System.Collections.Generic.List<Vector3>();
                        for (int k = 0; k < sh.pos.Count; k++) if ((int)sh.kinds[k] == i) sp.Add(sh.pos[k]);
                        if (sp.Count > 0) LegRow(ref ly, lw, Shops.Colors[i], Shops.Names[i].Substring(0, 1), Shops.Names[i], i < shopDesc.Length ? shopDesc[i] : "", sp, g);
                    }
                LegRow(ref ly, lw, new Color(0.3f, 0.5f, 1f), "P", "Polis merkezi", "Tutuklanınca buraya gelirsin", L1(g.city.policeSpawn), g);
                LegRow(ref ly, lw, new Color(1f, 0.35f, 0.35f), "+", "Hastane", "Ölünce buradan başlarsın", L1(g.city.hospitalSpawn), g);
                if (g.hasWaypoint) LegRow(ref ly, lw, new Color(0.8f, 0.4f, 1f), "X", "GPS hedefi", "Haritaya dokunarak koyduğun yer", L1(g.waypoint), g);
                bmLegH = ly + 10 * S;
                GUI.EndScrollView();
            }
            // secilen yeri yanip sonen halkayla goster
            if (Time.unscaledTime < bmPingT)
            {
                Vector2 pp2 = P(bmPing);
                float a2 = Mathf.Repeat(Time.unscaledTime * 2f, 1f);
                float rr2 = (30f + 40f * a2) * S;
                GUI.color = new Color(1f, 1f, 1f, 1f - a2);
                GUI.DrawTexture(new Rect(pp2.x - rr2, pp2.y - rr2, rr2 * 2, rr2 * 2), tRing);
                GUI.color = Color.white;
            }
            // alt cubuk: her zaman gorunur
            Box(new Rect(0, by0 - 8 * S, W, bh + 24 * S), new Color(0.04f, 0.05f, 0.07f, 0.78f));
            float bx = 16 * S, bw2 = 190 * S;
            if (Btn(new Rect(bx, by0, bw2, bh), "KAPAT", sBtn)) { bmInit = false; g.SetState(GameState.Playing); return; }
            bx += bw2 + 10 * S;
            if (Btn(new Rect(bx, by0, bw2, bh), "BENİM YERİM", St(sBtn, 20))) { bmCx = g.PlayerPos.x; bmCz = g.PlayerPos.z; bmHalf = 1100f; }
            bx += bw2 + 10 * S;
            if (Btn(new Rect(bx, by0, bw2, bh), bmLegend ? "LEJANTI GİZLE" : "LEJANT", St(sBtn, 20))) bmLegend = !bmLegend;
            bx += bw2 + 10 * S;
            if (g.hasWaypoint && Btn(new Rect(bx, by0, bw2, bh), "GPS SİL", St(sBtn, 20))) g.hasWaypoint = false;
            if (Btn(new Rect(W - 96 * S, by0, 80 * S, bh), "+", St(sBtn, 34))) bmHalf *= 0.6f;
            if (Btn(new Rect(W - 186 * S, by0, 80 * S, bh), "−", St(sBtn, 34))) bmHalf *= 1.6f;
            if (Btn(new Rect(W - 86 * S, 14 * S, 72 * S, 64 * S), "X", St(sBtn, 26))) { bmInit = false; g.SetState(GameState.Playing); }
        }

        void LegRow(ref float y, float w, Color c, string letter, string title, string desc, System.Collections.Generic.List<Vector3> spots, Game g)
        {
            float rh = 52 * S;
            Rect row = new Rect(0, y, w, rh - 4 * S);
            Box(row, new Color(1, 1, 1, 0.04f));
            Blip(new Rect(), new Vector2(18 * S, y + rh * 0.45f), c, 24, letter);
            Shadow(new Rect(42 * S, y + 2 * S, w - 46 * S, 26 * S), title + (spots != null && spots.Count > 1 ? "  (" + spots.Count + ")" : ""), St(sLeft, 19), Color.white);
            Shadow(new Rect(42 * S, y + 25 * S, w - 46 * S, 22 * S), desc, St(sLeft, 15, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.7f));
            if (spots != null && spots.Count > 0 && GUI.Button(row, "", GUIStyle.none) && !dragMoved)
            {
                // en yakin olani goster
                Vector3 pp = g.PlayerPos, best = spots[0];
                float bd = float.MaxValue;
                foreach (Vector3 v in spots) { float d = (v - pp).sqrMagnitude; if (d < bd) { bd = d; best = v; } }
                bmCx = best.x; bmCz = best.z; bmHalf = Mathf.Min(bmHalf, 700f);
                bmPing = best; bmPingT = Time.unscaledTime + 3f;
            }
            y += rh;
        }

        void LegendRow(float x, ref float y, float w, Color c, string letter, string text, GUIStyle st)
        {
            Blip(new Rect(), new Vector2(x + 14 * S, y + 15 * S), c, 22, letter);
            Shadow(new Rect(x + 36 * S, y, w - 36 * S, 30 * S), text, st, Color.white);
            y += 31 * S;
        }

        // ---------------------------------------------------------------- dukkan
        void Msg(string s)
        {
            shopMsg = s ?? "";
            shopMsgT = Time.realtimeSinceStartup + 2.5f;
        }

        // ---------------------------------------------------------------- galeri: secilen araba vitrinde donerek gorunur
        Vector2 galScroll;
        void GalleryMenu(Game g, Shops sh)
        {
            Event ev = Event.current;
            Rect panel = new Rect(W - 640 * S, 14 * S, 626 * S, H - 28 * S);
            if (ev.type == EventType.MouseDrag && ev.mousePosition.x < panel.x)
            {
                sh.galUserYaw += ev.delta.x * 0.35f;
                sh.galUserPitch = Mathf.Clamp(sh.galUserPitch + ev.delta.y * 0.15f, -8f, 45f);
                ev.Use();
            }
            CarDef[] all = CarLib.ForSale();
            System.Array.Sort(all, (a, b) => a.price.CompareTo(b.price));
            if (sh.galCar == null) sh.GalleryShow(all[0]);
            CarDef cur = sh.galDef ?? all[0];
            bool own = Shops.Owned(cur.model);
            // sol: secili arabanin bilgisi
            Shadow(new Rect(24 * S, 16 * S, panel.x - 48 * S, 46 * S), cur.name, St(sLeft, 34), Color.white);
            Shadow(new Rect(24 * S, 60 * S, panel.x - 48 * S, 34 * S), own ? "SENİN ARABAN" : Util.Money(cur.price), St(sLeft, 26), own ? new Color(0.5f, 1f, 0.5f) : (g.money >= cur.price ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.5f, 0.4f)));
            Shadow(new Rect(24 * S, 96 * S, panel.x - 48 * S, 28 * S), "Kaydırarak arabayı döndür", St(sLeft, 17), new Color(1, 1, 1, 0.6f));
            string[] sn = { "HIZ", "İVME", "FREN", "YOL TUTUŞ" };
            float[] sv = { Mathf.Clamp01(cur.maxSpeed * 3.6f / 380f), Mathf.Clamp01(cur.accel / 14f), Mathf.Clamp01(cur.brake / 20f), Mathf.Clamp01(cur.grip / 1.9f) };
            float sy = H - 250 * S;
            for (int i = 0; i < 4; i++)
            {
                Shadow(new Rect(24 * S, sy, 200 * S, 34 * S), sn[i], St(sLeft, 20), Color.white);
                Box(new Rect(230 * S, sy + 8 * S, 360 * S, 18 * S), new Color(1, 1, 1, 0.15f));
                Box(new Rect(230 * S, sy + 8 * S, 360 * S * sv[i], 18 * S), Color.white);
                sy += 40 * S;
            }
            Shadow(new Rect(24 * S, sy, 600 * S, 30 * S), Mathf.RoundToInt(cur.maxSpeed * 3.6f) + " km/h", St(sLeft, 18), new Color(1, 1, 1, 0.7f));
            // sag: liste
            Box(panel, new Color(0.05f, 0.055f, 0.075f, 0.9f));
            Shadow(new Rect(panel.x + 20 * S, panel.y + 10 * S, 360 * S, 50 * S), "GALERİ", St(sLeft, 36), Shops.Colors[(int)ShopKind.Galeri]);
            Shadow(new Rect(panel.xMax - 300 * S, panel.y + 16 * S, 280 * S, 44 * S), Util.Money(g.money), St(sMoney, 28), new Color(0.45f, 0.95f, 0.45f));
            Rect view = new Rect(panel.x + 12 * S, panel.y + 70 * S, panel.width - 24 * S, panel.height - 70 * S - 100 * S);
            float rowH = 60 * S;
            Rect content = new Rect(0, 0, view.width - 26 * S, all.Length * rowH);
            galScroll = DragScroll(view, galScroll, content);
            GUIStyle info = St(sLeft, 19, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold);
            for (int i = 0; i < all.Length; i++)
            {
                CarDef d = all[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                bool sel = d == cur;
                Box(row, sel ? new Color(0.3f, 0.8f, 1f, 0.45f) : (i % 2 == 0 ? new Color(1, 1, 1, 0.06f) : new Color(1, 1, 1, 0.03f)));
                bool o2 = Shops.Owned(d.model);
                Shadow(new Rect(row.x + 12 * S, row.y, row.width * 0.6f, row.height), d.name, info, Color.white);
                Shadow(new Rect(row.x + row.width * 0.6f, row.y, row.width * 0.38f, row.height), o2 ? "SENİN" : Util.Money(d.price), St(sLeft, 18, (int)TextAnchor.MiddleRight, (int)FontStyle.Normal), o2 ? new Color(0.5f, 1f, 0.5f) : (g.money >= d.price ? Color.white : new Color(1f, 0.5f, 0.4f)));
                if (GUI.Button(row, "", GUIStyle.none) && !sel) { sh.GalleryShow(d); Sfx.UI(Sfx.pickup, 0.3f); }
            }
            GUI.EndScrollView();
            float bw = (panel.width - 36 * S) / 2f;
            Rect buyR = new Rect(panel.x + 12 * S, panel.yMax - 84 * S, bw, 70 * S);
            if (Btn(buyR, own ? "ÇAĞIR" : "SATIN AL", sBtn)) { string r2 = sh.BuyCar(cur); if (r2 != null) Msg(r2); return; }
            if (Btn(new Rect(buyR.xMax + 12 * S, buyR.y, bw, 70 * S), "ÇIK", sBtn)) { sh.Close(); return; }
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(24 * S, H * 0.45f, panel.x - 48 * S, 50 * S), shopMsg, St(sLeft, 24), new Color(1f, 0.85f, 0.3f));
        }

        // ---------------------------------------------------------------- garaj
        void GarageMenu(Game g, Shops sh, float x, float y, float w, Rect panel)
        {
            int gi = sh.GarageIndex(sh.open);
            Garages ga = Garages.I;
            GUIStyle info = St(sLeft, 22, -1, (int)FontStyle.Normal, 1);
            Shadow(new Rect(x, y, w, 40 * S), Garages.Names[gi] + "  •  " + Garages.Slots[gi] + " araçlık", St(sLeft, 26), Color.white);
            y += 50 * S;
            if (!Garages.Owned(gi))
            {
                Shadow(new Rect(x, y, w, 110 * S), "GTA Online gibi: garajı satın al, arabalarını içeri koy. İçeride arabalarının arasında gez, birine bin ve kapıdan sürerek çık.\nFiyat: " + Util.Money(Garages.Price[gi]), info, new Color(1, 1, 1, 0.85f));
                y += 130 * S;
                if (Btn(new Rect(x, y, w, 74 * S), "SATIN AL  " + Util.Money(Garages.Price[gi]), sBtn)) { string r = ga.Buy(gi); Msg(r ?? "Garaj senin! Artık arabalarını buraya koyabilirsin."); }
            }
            else
            {
                System.Collections.Generic.List<string> st = Garages.Stored(gi);
                string names = "";
                foreach (string m in st) { CarDef d = CarLib.Find(m); names += (names.Length > 0 ? ", " : "") + (d != null ? d.name : m); }
                Shadow(new Rect(x, y, w, 90 * S), "İçeride: " + st.Count + "/" + Garages.Slots[gi] + (names.Length > 0 ? "\n" + names : "\nHenüz araba yok."), info, new Color(1, 1, 1, 0.85f));
                y += 110 * S;
                string why;
                if (g.inCar && g.car != null && ga.CanStore(gi, g.car, out why))
                {
                    if (Btn(new Rect(x, y, w, 70 * S), "ARABAYI GARAJA KOY VE GİR", sBtn)) { ga.Enter(gi, true); return; }
                    y += 80 * S;
                }
                else if (g.inCar && g.car != null)
                {
                    ga.CanStore(gi, g.car, out why);
                    Shadow(new Rect(x, y, w, 40 * S), why, St(sLeft, 19), new Color(1f, 0.8f, 0.4f)); y += 46 * S;
                }
                if (Btn(new Rect(x, y, w, 70 * S), g.inCar ? "ARABAYI DIŞARIDA BIRAK, GARAJA GİR" : "GARAJA GİR", sBtn)) { ga.Enter(gi, false); return; }
            }
            if (Btn(new Rect(panel.xMax - 220 * S, panel.yMax - 90 * S, 196 * S, 70 * S), "ÇIK", sBtn)) sh.Close();
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(x, panel.yMax - 160 * S, w, 44 * S), shopMsg, St(sLeft, 20), new Color(1f, 0.85f, 0.3f));
        }

        // ---------------------------------------------------------------- online oto pazari (3B park yerleri)
        int mktPrice = 50000;
        string mktDesc = "";

        /// <summary>Dokunmatik paneller: park yerinde ilana koy / ilani kaldir / baskasinin arabasini satin al.</summary>
        void MarketWidgets(Game g)
        {
            Online o = Online.I;
            if (o == null || !Online.InRoom || !o.Connected) return;
            Vector3 pp = g.PlayerPos;
            if (Util.FlatDist(pp, City.LotCenter) > 70f) return;
            Rect pr = new Rect(W - 590 * S, 175 * S, 570 * S, 0f);
            GUIStyle t1 = St(sLeft, 22), t2 = St(sLeft, 18, -1, (int)FontStyle.Normal, 1);
            // 1) kendi ilanim yakinda: kaldir
            foreach (Listing l in Market.list)
            {
                if (l.seller != o.MyId || Util.FlatDist(pp, City.StallCenter(l.stall)) > 12f) continue;
                pr.height = 150 * S;
                Box(pr, new Color(0.05f, 0.06f, 0.08f, 0.85f));
                Shadow(new Rect(pr.x + 16 * S, pr.y + 8 * S, pr.width, 34 * S), "İLANDA  •  " + Util.Money(l.price), t1, new Color(0.45f, 1f, 0.5f));
                Shadow(new Rect(pr.x + 16 * S, pr.y + 44 * S, pr.width - 32 * S, 40 * S), string.IsNullOrEmpty(l.desc) ? "Arabadan inebilirsin, ilan durur. Park yerinden çıkarsan ilan kalkar." : l.desc, t2, Color.white);
                if (Btn(new Rect(pr.x + 16 * S, pr.y + 90 * S, pr.width - 32 * S, 50 * S), "İLANI KALDIR", St(sBtn, 18))) Market.Unlist(l, "İlan kaldırıldı.");
                return;
            }
            // 2) arabamla bos park yerindeyim: ilana koy
            if (g.inCar && g.car != null && g.car.def != null && Shops.Owned(g.car.def.model) && g.car.Speed < 1f)
            {
                int st = City.StallAt(g.car.transform.position, 0f);
                if (st >= 0 && Market.AtStall(st) == null)
                {
                    pr.height = 290 * S;
                    Box(pr, new Color(0.05f, 0.06f, 0.08f, 0.88f));
                    Shadow(new Rect(pr.x + 16 * S, pr.y + 8 * S, pr.width, 34 * S), "PARK YERİ " + (st + 1) + "  •  " + g.car.def.name, t1, Shops.Colors[(int)ShopKind.Pazar]);
                    Shadow(new Rect(pr.x + 16 * S, pr.y + 46 * S, pr.width, 34 * S), "Fiyat: " + Util.Money(mktPrice), St(sLeft, 24), new Color(1f, 0.9f, 0.4f));
                    int[] steps = { -10000, -1000, 1000, 10000, 100000 };
                    string[] sl = { "-10B", "-1B", "+1B", "+10B", "+100B" };
                    float bw = (pr.width - 32 * S - 4 * 6 * S) / 5f;
                    for (int i = 0; i < 5; i++)
                        if (Btn(new Rect(pr.x + 16 * S + i * (bw + 6 * S), pr.y + 84 * S, bw, 48 * S), sl[i], St(sBtn, 16))) mktPrice = Mathf.Clamp(mktPrice + steps[i], 1000, 50000000);
                    Shadow(new Rect(pr.x + 16 * S, pr.y + 138 * S, pr.width, 28 * S), "Açıklama:", St(sLeft, 17), new Color(1, 1, 1, 0.8f));
                    GUIStyle tf = new GUIStyle(GUI.skin.textField) { fontSize = (int)(20 * S), alignment = TextAnchor.MiddleLeft };
                    mktDesc = GUI.TextField(new Rect(pr.x + 16 * S, pr.y + 168 * S, pr.width - 32 * S, 50 * S), mktDesc ?? "", 80, tf);
                    if (Btn(new Rect(pr.x + 16 * S, pr.y + 228 * S, pr.width - 32 * S, 54 * S), "İLANA KOY", St(sBtn, 20)))
                    {
                        string r = Market.Sell(g.car, st, mktPrice, mktDesc);
                        g.Message(r ?? "İlana kondu! Fiyat arabanın üstünde herkese görünüyor. İnebilirsin.", 3f);
                    }
                    return;
                }
            }
            // 3) baskasinin ilani yakinda: satin al
            Listing near = null; float nd = 8f;
            foreach (Listing l in Market.list)
            {
                if (l.seller == o.MyId || l.stall < 0) continue;
                float d = Util.FlatDist(pp, City.StallCenter(l.stall));
                if (d < nd) { nd = d; near = l; }
            }
            if (near != null)
            {
                CarDef d = near.Def;
                pr.height = 200 * S;
                Box(pr, new Color(0.05f, 0.06f, 0.08f, 0.88f));
                Shadow(new Rect(pr.x + 16 * S, pr.y + 8 * S, pr.width, 34 * S), (d != null ? d.name : near.model) + "  •  " + Util.Money(near.price), t1, new Color(1f, 0.9f, 0.4f));
                Shadow(new Rect(pr.x + 16 * S, pr.y + 44 * S, pr.width - 32 * S, 56 * S), (string.IsNullOrEmpty(near.desc) ? "" : near.desc + "\n") + "Satıcı: " + near.sellerName, t2, Color.white);
                if (Btn(new Rect(pr.x + 16 * S, pr.y + 106 * S, pr.width - 32 * S, 54 * S), "SATIN AL  " + Util.Money(near.price), St(sBtn, 20)))
                {
                    string r = Market.Buy(near);
                    if (r != null) g.Message(r, 2.5f);
                }
                if (!string.IsNullOrEmpty(Market.status)) Shadow(new Rect(pr.x + 16 * S, pr.y + 164 * S, pr.width - 32 * S, 30 * S), Market.status, St(sLeft, 15, -1, (int)FontStyle.Normal, 1), new Color(1f, 0.85f, 0.3f));
            }
        }

        /// <summary>Park yerlerinin ustunde fiyat/aciklama tabelasi (herkes gorur).</summary>
        void MarketOverlay(Game g)
        {
            Camera cam = g.cam;
            if (cam == null || Util.FlatDist(cam.transform.position, City.LotCenter) > 160f) return;
            bool room = Online.InRoom;
            for (int i = 0; i < City.StallCount; i++)
            {
                Listing l = Market.AtStall(i);
                Vector3 wp = City.StallCenter(i) + Vector3.up * (l != null ? 3.1f : 1.6f);
                Vector3 sp = cam.WorldToScreenPoint(wp);
                float dist = Vector3.Distance(cam.transform.position, wp);
                if (sp.z <= 0f || dist > 120f) continue;
                float k = Mathf.Clamp(1.4f - dist / 90f, 0.55f, 1.2f);
                Rect r = new Rect(sp.x - 150 * S * k, H - sp.y - 40 * S * k, 300 * S * k, 80 * S * k);
                if (l == null)
                {
                    Shadow(new Rect(r.x, r.y + 30 * S * k, r.width, 30 * S * k), (i + 1) + "  •  " + (room ? "BOŞ" : "online"), St(sCenter, 16 * k), new Color(1, 1, 1, 0.55f));
                    continue;
                }
                Box(r, new Color(0f, 0f, 0f, 0.6f));
                Shadow(new Rect(r.x, r.y + 2 * S * k, r.width, 36 * S * k), Util.Money(l.price), St(sCenter, 26 * k), new Color(0.45f, 1f, 0.5f));
                CarDef d = l.Def;
                string line = string.IsNullOrEmpty(l.desc) ? (d != null ? d.name : l.model) : l.desc;
                if (line.Length > 34) line = line.Substring(0, 33) + "…";
                Shadow(new Rect(r.x + 6 * S, r.y + 38 * S * k, r.width - 12 * S, 22 * S * k), line, St(sCenter, 15 * k, -1, (int)FontStyle.Normal), Color.white);
                Shadow(new Rect(r.x, r.y + 58 * S * k, r.width, 20 * S * k), l.sellerName, St(sCenter, 13 * k, -1, (int)FontStyle.Normal), Shops.Colors[(int)ShopKind.Pazar]);
            }
        }

        static string ExtractDecals(string mods)
        {
            if (string.IsNullOrEmpty(mods)) return "";
            try { ModData m = JsonUtility.FromJson<ModData>(mods); return m != null ? m.decals : ""; } catch { return ""; }
        }

        void ShopMenu(Game g)
        {
            Shops sh = Shops.I;
            if (sh == null || sh.open < 0) { g.SetState(GameState.Playing); return; }
            ShopKind k = sh.OpenKind;
            if (k == ShopKind.Modifiye) { ModShopMenu(g); return; }
            if (k == ShopKind.Galeri) { GalleryMenu(g, sh); return; }
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.75f));
            Rect panel = new Rect(W * 0.5f - 500 * S, 30 * S, 1000 * S, H - 60 * S);
            Box(panel, new Color(0.08f, 0.09f, 0.12f, 0.95f));
            Shadow(new Rect(panel.x + 24 * S, panel.y + 14 * S, 600 * S, 50 * S), Shops.Names[(int)k], St(sLeft, 38), Shops.Colors[(int)k]);
            Shadow(new Rect(panel.xMax - 400 * S, panel.y + 18 * S, 376 * S, 44 * S), Util.Money(g.money), St(sMoney, 30), new Color(0.45f, 0.95f, 0.45f));
            float x = panel.x + 24 * S, y = panel.y + 80 * S, w = panel.width - 48 * S;
            float bh = 70 * S;
            GUIStyle info = St(sLeft, 22, -1, (int)FontStyle.Normal);
            if (k == ShopKind.Galeri)
            {
                Rect view = new Rect(x, y, w, panel.yMax - y - 110 * S);
                CarDef[] all = CarLib.ForSale();
                System.Array.Sort(all, (a, b) => a.price.CompareTo(b.price));
                float rowH = 64 * S;
                Rect content = new Rect(0, 0, w - 30 * S, all.Length * rowH);
                scroll = DragScroll(view, scroll, content);
                for (int i = 0; i < all.Length; i++)
                {
                    CarDef d = all[i];
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.05f) : new Color(1, 1, 1, 0.02f));
                    bool own = Shops.Owned(d.model);
                    Shadow(new Rect(row.x + 12 * S, row.y + 12 * S, row.width * 0.45f, 40 * S), d.name, info, Color.white);
                    Shadow(new Rect(row.x + row.width * 0.47f, row.y + 12 * S, row.width * 0.25f, 40 * S), own ? "SENİN" : Util.Money(d.price) + "  " + Mathf.RoundToInt(d.maxSpeed * 3.6f) + "km/h", info, own ? new Color(0.5f, 1f, 0.5f) : (g.money >= d.price ? Color.white : new Color(1f, 0.5f, 0.4f)));
                    if (Btn(new Rect(row.xMax - 190 * S, row.y + 4 * S, 180 * S, row.height - 8 * S), own ? "ÇAĞIR" : "SATIN AL", sBtn))
                    {
                        string r2 = sh.BuyCar(d);
                        if (r2 != null) Msg(r2);
                        GUI.EndScrollView();
                        return;
                    }
                }
                GUI.EndScrollView();
            }
            else if (k == ShopKind.Garaj) { GarageMenu(g, sh, x, y, w, panel); return; }
            else if (k == ShopKind.Cekici)
            {
                Shadow(new Rect(x, y, w, 40 * S), "Satın aldığın arabalar. Seç, çekici yanına getirsin (ücretsiz).", info, new Color(1, 1, 1, 0.85f));
                CarDef pick = OwnedList(g, new Rect(x, y + 50 * S, w, panel.yMax - y - 170 * S));
                if (pick != null) Msg(sh.CallCar(pick));
            }
            else if (k == ShopKind.Tamirci)
            {
                Vehicle v = g.car;
                Shadow(new Rect(x, y, w, 40 * S), "Araç: " + (v != null ? v.def.name : "-") + "   Motor: %" + (v != null ? Mathf.RoundToInt(Mathf.Clamp01(v.health / 1000f) * 100f) : 0) + "   Kaporta ezik: %" + (v != null ? Mathf.RoundToInt(Mathf.Clamp01(Shops.Dent(v) / 3f) * 100f) : 0), info, Color.white);
                y += 44 * S;
                Shadow(new Rect(x, y, w, 70 * S), Wanted.I.stars > 0 ? "Boya + tamir: polis seni tanıyamaz, aranma sıfırlanır." : "Tam tamir, nitro dolumu.", info, new Color(1, 1, 1, 0.8f));
                y += 80 * S;
                if (Btn(new Rect(x, y, w, bh), "MOTOR TAMİR" + (Wanted.I.stars > 0 ? " + BOYA" : "") + "  (" + Util.Money(sh.RepairPrice()) + ")", sBtn)) Msg(sh.Repair());
                y += bh + 14 * S;
                if (v != null && Btn(new Rect(x, y, w, bh), "KAPORTA DÜZELT  (" + Util.Money(sh.BodyPrice(v)) + ")", sBtn)) Msg(sh.RepairBody(v));
            }
            else if (k == ShopKind.Silahci)
            {
                Shadow(new Rect(x, y, w, 40 * S), "Tabanca: " + (g.hasGun ? "VAR" : "YOK") + "    Mermi: " + g.ammo + "    Zırh: %" + Mathf.RoundToInt(g.armor), info, Color.white);
                y += 60 * S;
                if (!g.hasGun && Btn(new Rect(x, y, w, bh), "TABANCA + 36 MERMİ  ($1.500)", sBtn)) Msg(sh.BuyGun());
                if (!g.hasGun) y += bh + 14 * S;
                if (Btn(new Rect(x, y, w, bh), "MERMİ x36  ($250)", sBtn)) Msg(sh.BuyAmmo());
                y += bh + 14 * S;
                if (Btn(new Rect(x, y, w, bh), "ÇELİK YELEK  ($600)", sBtn)) Msg(sh.BuyArmor());
            }
            else
            {
                Vehicle v = g.car;
                Shadow(new Rect(x, y, w, 80 * S), "Araç: " + (v != null ? v.def.name : "-") + "\nTeklif: " + Util.Money(sh.SellPrice()), info, Color.white);
                y += 100 * S;
                if (Btn(new Rect(x, y, w, bh), "ARABAYI SAT", sBtn)) Msg(sh.SellCar());
            }
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(panel.x, panel.yMax - 170 * S, panel.width, 50 * S), shopMsg, sCenter, new Color(1f, 0.85f, 0.3f));
            if (Shops.I.open >= 0 && Btn(new Rect(panel.x + panel.width * 0.5f - 160 * S, panel.yMax - 96 * S, 320 * S, 76 * S), "ÇIK", sBtn)) sh.Close();
        }

        // ---------------------------------------------------------------- modifiye dukkani
        Vector2 modCatScroll, modOptScroll;

        // ---------------------------------------------------------------- cikartma editoru
        int sliderId = -1;
        float decalApplyT;
        System.Collections.Generic.List<Decal> decalWork;
        string decalWorkSrc;

        /// <summary>Kaydirilabilir listede calisan surgu (yatay surukleme listeyi kaydirmaz).</summary>
        float Slider(Rect r, int id, float val, float min, float max, Texture2D bg = null)
        {
            Event e = Event.current;
            Rect hit = new Rect(r.x, r.y - 10 * S, r.width, r.height + 20 * S);
            if (bg != null) GUI.DrawTexture(r, bg); else Box(r, new Color(1, 1, 1, 0.15f));
            float t = Mathf.InverseLerp(min, max, val);
            Box(new Rect(r.x, r.y, r.width * t, r.height), bg != null ? new Color(0, 0, 0, 0f) : new Color(0.85f, 0.3f, 1f, 0.8f));
            float kx = r.x + r.width * t;
            Box(new Rect(kx - 9 * S, r.y - 8 * S, 18 * S, r.height + 16 * S), Color.white);
            if (e.type == EventType.MouseDown && hit.Contains(e.mousePosition)) { sliderId = id; dragOn = false; e.Use(); }
            if (sliderId == id && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown))
            {
                val = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - r.x) / r.width));
                if (e.type == EventType.MouseDrag) e.Use();
            }
            if (sliderId == id && e.type == EventType.MouseUp) { sliderId = -1; decalApplyT = -1f; }
            return val;
        }

        void DecalCommit(bool force)
        {
            if (decalWork == null || ModShop.pending == null) return;
            string js = Decals.Join(decalWork);
            if (js == ModShop.pending.decals) return;
            if (!force && Time.unscaledTime - decalApplyT < 0.25f) return;
            decalApplyT = Time.unscaledTime;
            ModShop.pending.decals = js;
            decalWorkSrc = js;
            ModRig rig = ModShop.car != null ? ModShop.car.GetComponent<ModRig>() : null;
            if (rig != null) rig.DecalsApply(ModShop.pending); else ModShop.Preview();
        }

        static Texture2D hueTex, svTex;
        int stShapePage;

        /// <summary>Tam ekran dokunmatik cikartma studyosu.</summary>
        void DecalStudioUI(Game g)
        {
            System.Collections.Generic.List<Rect> ui = DecalStudio.ui;
            ui.Clear();
            System.Collections.Generic.List<Decal> dl = DecalStudio.list;
            bool has = DecalStudio.sel >= 0 && DecalStudio.sel < dl.Count;
            Decal d = has ? dl[DecalStudio.sel] : null;
            // ust cubuk
            Rect top = new Rect(0, 0, W, 78 * S); ui.Add(top);
            Box(top, new Color(0.04f, 0.045f, 0.065f, 0.82f));
            if (Btn(new Rect(12 * S, 10 * S, 170 * S, 58 * S), "◀ TAMAM", sBtn)) { DecalStudio.Close(); decalWork = null; return; }
            Shadow(new Rect(200 * S, 6 * S, W * 0.5f, 36 * S), "ÇIKARTMA STÜDYOSU", St(sLeft, 26), new Color(0.95f, 0.5f, 1f));
            Shadow(new Rect(200 * S, 40 * S, W * 0.6f, 30 * S), dl.Count + " çıkartma  •  tanesi " + Util.Money(Decals.Price) + "  •  sepet: " + Util.Money(ModShop.Total()), St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1f, 0.9f, 0.5f));
            Shadow(new Rect(W * 0.52f, 8 * S, W * 0.46f, 64 * S), has ? "Sürükle: taşı  •  iki parmak: büyüt / döndür  •  boşa dokun: bırak" : "Arabaya dokun: ekle  •  çıkartmaya dokun: seç  •  boşlukta kaydır: arabayı çevir  •  iki parmak: yakınlaş",
                St(sLeft, 15, (int)TextAnchor.MiddleRight, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.8f));
            // secili cikartma isaretcisi
            Vector2 sp;
            if (DecalStudio.SelScreen(out sp))
            {
                float rr = 26 * S;
                GUI.color = new Color(1f, 0.4f, 1f, 0.9f);
                GUI.DrawTexture(new Rect(sp.x - rr, sp.y - rr, rr * 2f, rr * 2f), Decals.Shape(6));
                GUI.color = Color.white;
            }
            // sag: secili cikartma islemleri
            if (has)
            {
                float bx = W - 180 * S, by = 92 * S, bw = 168 * S, bh = 56 * S;
                Rect side = new Rect(bx - 8 * S, by - 8 * S, bw + 16 * S, 5 * (bh + 8 * S) + 70 * S); ui.Add(side);
                Box(side, new Color(0.04f, 0.045f, 0.065f, 0.7f));
                if (Btn(new Rect(bx, by, bw, bh), "SİL", St(sBtn, 18))) { DecalStudio.Delete(); return; }
                by += bh + 8 * S;
                if (Btn(new Rect(bx, by, bw, bh), "KOPYALA", St(sBtn, 18))) DecalStudio.Duplicate();
                by += bh + 8 * S;
                if (Btn(new Rect(bx, by, bw, bh), "AYNALA ↔", St(sBtn, 18))) DecalStudio.MirrorSide();
                by += bh + 8 * S;
                if (Btn(new Rect(bx, by, bw, bh), d.mirror ? "TERS: AÇIK" : "TERS: KAPALI", St(sBtn, 16))) { d.mirror = !d.mirror; DecalStudio.Apply(true); }
                by += bh + 8 * S;
                if (Btn(new Rect(bx, by, bw, bh), "DÜZ YAP", St(sBtn, 16))) { d.rot = 0f; DecalStudio.Apply(true); }
                by += bh + 10 * S;
                Shadow(new Rect(bx, by, bw, 24 * S), "GENİŞLİK x" + d.aspect.ToString("0.0"), St(sLeft, 15), Color.white);
                float na = Slider(new Rect(bx + 6 * S, by + 28 * S, bw - 12 * S, 26 * S), 300, d.aspect, 0.2f, 6f);
                if (na != d.aspect) { d.aspect = na; DecalStudio.Apply(false); }
            }
            // alt panel: sekiller + renk
            float ph = 196 * S;
            Rect bot = new Rect(0, H - ph, W, ph); ui.Add(bot);
            Box(bot, new Color(0.04f, 0.045f, 0.065f, 0.86f));
            int ns = Decals.ShapeNames.Length;
            float shW = W * 0.55f;
            int cols = Mathf.CeilToInt(ns / 2f);
            float cs = Mathf.Min((shW - 20 * S) / cols - 6 * S, (ph - 34 * S) / 2f - 6 * S);
            Shadow(new Rect(12 * S, bot.y + 2 * S, shW, 26 * S), has ? "ŞEKİL (seçili çıkartma)" : "ŞEKİL (yeni çıkartma)", St(sLeft, 15), new Color(1, 1, 1, 0.75f));
            int curShape = has ? d.shape : DecalStudio.shape;
            Color curCol = has ? d.color : DecalStudio.color;
            for (int i = 0; i < ns; i++)
            {
                Rect c = new Rect(12 * S + (i % cols) * (cs + 6 * S), bot.y + 30 * S + (i / cols) * (cs + 6 * S), cs, cs);
                Box(c, i == curShape ? new Color(0.85f, 0.3f, 1f, 0.7f) : new Color(1, 1, 1, 0.08f));
                GUI.color = i == curShape ? curCol : Color.white;
                GUI.DrawTexture(new Rect(c.x + 5 * S, c.y + 5 * S, cs - 10 * S, cs - 10 * S), Decals.Shape(i));
                GUI.color = Color.white;
                if (GUI.Button(c, "", GUIStyle.none)) DecalStudio.SetShape(i);
            }
            // renk: ton + parlaklik/doygunluk surguleri + hazir renkler (sinirsiz renk)
            float cx = shW + 10 * S, cw = W - cx - 16 * S;
            Shadow(new Rect(cx, bot.y + 2 * S, cw - 70 * S, 26 * S), "RENK", St(sLeft, 15), new Color(1, 1, 1, 0.75f));
            Box(new Rect(cx + cw - 64 * S, bot.y + 4 * S, 64 * S, 24 * S), curCol);
            if (hueTex == null)
            {
                hueTex = new Texture2D(64, 1, TextureFormat.RGB24, false);
                for (int i = 0; i < 64; i++) hueTex.SetPixel(i, 0, Color.HSVToRGB(i / 63f, 1f, 1f));
                hueTex.wrapMode = TextureWrapMode.Clamp; hueTex.Apply();
            }
            float h, sat, vv;
            Color.RGBToHSV(curCol, out h, out sat, out vv);
            float nh = Slider(new Rect(cx + 8 * S, bot.y + 36 * S, cw - 16 * S, 28 * S), 301, h, 0f, 1f, hueTex);
            // tek surgu: soldan beyaza, ortada saf renk, saga siyaha
            float tone = sat < 0.999f ? (1f - sat) * -1f : (1f - vv);
            float nt = Slider(new Rect(cx + 8 * S, bot.y + 80 * S, cw - 16 * S, 28 * S), 302, tone, -1f, 1f);
            if (nh != h || nt != tone)
            {
                float s2 = nt < 0f ? 1f + nt : 1f, v2 = nt > 0f ? 1f - nt : 1f;
                DecalStudio.SetColor(Color.HSVToRGB(nh, s2, v2));
            }
            Shadow(new Rect(cx + 8 * S, bot.y + 108 * S, cw, 18 * S), "beyaz  ◀  açık  •  koyu  ▶  siyah", St(sLeft, 12, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.5f));
            int pc = Mathf.Min(CarMods.Colors.Length, 12);
            float pw = (cw - (pc - 1) * 5 * S) / pc;
            for (int i = 0; i < pc; i++)
            {
                Rect c = new Rect(cx + i * (pw + 5 * S), bot.y + 130 * S, pw, 52 * S);
                Box(c, CarMods.Colors[i]);
                if (GUI.Button(c, "", GUIStyle.none)) DecalStudio.SetColor(CarMods.Colors[i]);
            }
            if (Event.current.type == EventType.Repaint && sliderId < 0) DecalStudio.Commit(false);
        }
        void DecalPanel(ref float y, float ow, ModData p, ModData sv)
        {
            if (decalWork == null || decalWorkSrc != p.decals) { decalWork = Decals.Parse(p.decals); decalWorkSrc = p.decals; }
            System.Collections.Generic.List<Decal> dl = decalWork;
            float rh = 52 * S, gp = 6 * S;
            if (Btn(new Rect(0, y, ow, 70 * S), "✋  ÇIKARTMA STÜDYOSU (dokunmatik)", St(sBtn, 20))) { DecalStudio.Open(); return; }
            y += 80 * S;
            GUIStyle sub = St(sLeft, 19, -1, (int)FontStyle.Bold);
            GUIStyle small = St(sLeft, 16, -1, (int)FontStyle.Normal, 1);
            Shadow(new Rect(0, y, ow, 44 * S), "Tanesi " + Util.Money(Decals.Price) + " • sınırsız çıkartma • sınırsız renk • istediğin boyut  (şu an " + dl.Count + ")", small, new Color(1f, 0.9f, 0.5f)); y += 48 * S;
            float bw = (ow - 12 * S) / 3f;
            if (Btn(new Rect(0, y, bw, 54 * S), "+ YENİ", St(sBtn, 18)) && dl.Count < Decals.Max)
            {
                Decal nd = new Decal { shape = 0, color = Color.white, side = 0, size = 0.5f };
                if (ModShop.decalSel >= 0 && ModShop.decalSel < dl.Count) { nd = dl[ModShop.decalSel].Clone(); nd.u = Mathf.Clamp(nd.u - 0.25f, -1f, 1f); }
                dl.Add(nd); ModShop.decalSel = dl.Count - 1; DecalCommit(true); Sfx.UI(Sfx.pickup, 0.25f);
            }
            bool has = ModShop.decalSel >= 0 && ModShop.decalSel < dl.Count;
            if (has && Btn(new Rect(bw + 6 * S, y, bw, 54 * S), "AYNA YANA", St(sBtn, 16)) && dl.Count < Decals.Max)
            {
                Decal md = dl[ModShop.decalSel].Clone();
                if (md.side == 0) md.side = 1; else if (md.side == 1) md.side = 0; else md.u = -md.u;
                dl.Add(md); ModShop.decalSel = dl.Count - 1; DecalCommit(true);
            }
            if (has && Btn(new Rect(2 * (bw + 6 * S), y, bw, 54 * S), "SİL", St(sBtn, 18)))
            {
                dl.RemoveAt(ModShop.decalSel); ModShop.decalSel = Mathf.Min(ModShop.decalSel, dl.Count - 1); DecalCommit(true);
                has = ModShop.decalSel >= 0 && ModShop.decalSel < dl.Count;
            }
            y += 62 * S;
            if (dl.Count == 0) { Shadow(new Rect(0, y, ow, 60 * S), "Henüz çıkartma yok. + YENİ ile ekle.", St(sLeft, 18, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.75f)); y += 64 * S; return; }
            for (int i = 0; i < dl.Count; i++)
            {
                Rect r = new Rect(0, y, ow, 44 * S);
                bool sel = i == ModShop.decalSel;
                Box(r, sel ? new Color(0.85f, 0.3f, 1f, 0.5f) : new Color(1, 1, 1, 0.06f));
                GUI.color = dl[i].color; GUI.DrawTexture(new Rect(r.x + 6 * S, r.y + 4 * S, 36 * S, 36 * S), Decals.Shape(dl[i].shape)); GUI.color = Color.white;
                Shadow(new Rect(r.x + 50 * S, r.y, ow - 60 * S, r.height), (i + 1) + ". " + Decals.ShapeNames[dl[i].shape] + "  •  " + Decals.SideNames[dl[i].side], St(sLeft, 17, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), Color.white);
                if (GUI.Button(r, "", GUIStyle.none)) { ModShop.decalSel = i; Sfx.UI(Sfx.pickup, 0.2f); }
                y += 48 * S;
            }
            y += 8 * S;
            if (!has) { Shadow(new Rect(0, y, ow, 40 * S), "Düzenlemek için bir çıkartma seç.", small, new Color(1, 1, 1, 0.7f)); y += 44 * S; return; }
            Decal d = dl[ModShop.decalSel];
            // sekil
            Shadow(new Rect(0, y, ow, 30 * S), "ŞEKİL", sub, new Color(1, 1, 1, 0.8f)); y += 34 * S;
            int cols = 6; float cs = (ow - (cols - 1) * 6 * S) / cols;
            for (int i = 0; i < Decals.ShapeNames.Length; i++)
            {
                Rect c = new Rect((i % cols) * (cs + 6 * S), y + (i / cols) * (cs + 6 * S), cs, cs);
                Box(c, i == d.shape ? new Color(0.85f, 0.3f, 1f, 0.6f) : new Color(1, 1, 1, 0.08f));
                GUI.color = d.color; GUI.DrawTexture(new Rect(c.x + 6 * S, c.y + 6 * S, cs - 12 * S, cs - 12 * S), Decals.Shape(i)); GUI.color = Color.white;
                if (GUI.Button(c, "", GUIStyle.none)) { d.shape = i; DecalCommit(true); }
            }
            y += ((Decals.ShapeNames.Length + cols - 1) / cols) * (cs + 6 * S) + 6 * S;
            // yer
            Shadow(new Rect(0, y, ow, 30 * S), "YERİ", sub, new Color(1, 1, 1, 0.8f)); y += 34 * S;
            float sw = (ow - 4 * 6 * S) / 5f;
            for (int i = 0; i < 5; i++)
            {
                Rect c = new Rect(i * (sw + 6 * S), y, sw, 48 * S);
                Box(c, i == d.side ? new Color(0.85f, 0.3f, 1f, 0.6f) : new Color(1, 1, 1, 0.08f));
                Shadow(c, Decals.SideNames[i], St(sCenter, 14), Color.white);
                if (GUI.Button(c, "", GUIStyle.none)) { d.side = i; DecalCommit(true); }
            }
            y += 56 * S;
            // surguler
            string[] ln = { "İleri / geri", "Yukarı / aşağı", "Boyut", "Genişlik", "Açı" };
            for (int k = 0; k < 5; k++)
            {
                float val = k == 0 ? d.u : k == 1 ? d.v : k == 2 ? d.size : k == 3 ? d.aspect : d.rot;
                string vs = k == 2 ? Mathf.RoundToInt(val * 100f) + " cm" : k == 3 ? "x" + val.ToString("0.0") : k == 4 ? Mathf.RoundToInt(val) + "°" : Mathf.RoundToInt(val * 100f).ToString();
                Shadow(new Rect(0, y, ow, 28 * S), ln[k] + ":  " + vs, St(sLeft, 17), Color.white); y += 32 * S;
                float mn = k <= 1 ? -1f : k == 2 ? 0.08f : k == 3 ? 0.2f : 0f, mx = k <= 1 ? 1f : k == 2 ? 3f : k == 3 ? 6f : 360f;
                float nv = Slider(new Rect(14 * S, y, ow - 28 * S, 26 * S), 100 + k, val, mn, mx);
                if (nv != val)
                {
                    if (k == 0) d.u = nv; else if (k == 1) d.v = nv; else if (k == 2) d.size = nv; else if (k == 3) d.aspect = nv; else d.rot = nv;
                    DecalCommit(false);
                }
                y += 46 * S;
            }
            if (Btn(new Rect(0, y, ow * 0.48f, 50 * S), d.mirror ? "AYNALI: AÇIK" : "AYNALI: KAPALI", St(sBtn, 16))) { d.mirror = !d.mirror; DecalCommit(true); }
            if (Btn(new Rect(ow * 0.52f, y, ow * 0.48f, 50 * S), "ORTALA", St(sBtn, 16))) { d.u = 0f; d.v = 0f; d.rot = 0f; DecalCommit(true); }
            y += 60 * S;
            // renk (HSV: sinirsiz renk)
            Shadow(new Rect(0, y, ow, 30 * S), "RENK", sub, new Color(1, 1, 1, 0.8f));
            Box(new Rect(ow - 90 * S, y - 2 * S, 90 * S, 34 * S), d.color);
            y += 40 * S;
            float h, sat, vv;
            Color.RGBToHSV(d.color, out h, out sat, out vv);
            if (hueTex == null)
            {
                hueTex = new Texture2D(64, 1, TextureFormat.RGB24, false);
                for (int i = 0; i < 64; i++) hueTex.SetPixel(i, 0, Color.HSVToRGB(i / 63f, 1f, 1f));
                hueTex.wrapMode = TextureWrapMode.Clamp; hueTex.Apply();
            }
            string[] cn = { "Ton", "Doygunluk", "Parlaklık" };
            float[] cv = { h, sat, vv };
            for (int k = 0; k < 3; k++)
            {
                Shadow(new Rect(0, y, ow, 26 * S), cn[k], St(sLeft, 16), new Color(1, 1, 1, 0.85f)); y += 28 * S;
                float nv = Slider(new Rect(14 * S, y, ow - 28 * S, 26 * S), 200 + k, cv[k], 0f, 1f, k == 0 ? hueTex : null);
                if (nv != cv[k]) { cv[k] = nv; d.color = Color.HSVToRGB(cv[0], cv[1], cv[2]); DecalCommit(false); }
                y += 44 * S;
            }
            // hazir renkler
            int pc = 8; float pw = (ow - (pc - 1) * 6 * S) / pc;
            for (int i = 0; i < CarMods.Colors.Length; i++)
            {
                Rect c = new Rect((i % pc) * (pw + 6 * S), y + (i / pc) * (pw * 0.7f + 6 * S), pw, pw * 0.7f);
                Box(c, CarMods.Colors[i]);
                if (GUI.Button(c, "", GUIStyle.none)) { d.color = CarMods.Colors[i]; DecalCommit(true); }
            }
            y += ((CarMods.Colors.Length + pc - 1) / pc) * (pw * 0.7f + 6 * S) + 10 * S;
            if (Event.current.type == EventType.Repaint && sliderId < 0) DecalCommit(true);
        }

        void ModSet(System.Action<ModData> f)
        {
            if (ModShop.pending == null) return;
            f(ModShop.pending);
            ModShop.Preview();
            Sfx.UI(Sfx.pickup, 0.25f);
        }

        string PriceTag(bool owned, bool stock, int price)
        {
            if (owned) return "TAKILI";
            if (stock) return "STOK";
            return Util.Money(price);
        }

        // satir: secili / takili gosterimi + fiyat
        bool ModRow(Rect r, string label, string tag, bool selected, bool owned)
        {
            Box(r, selected ? new Color(0.85f, 0.3f, 1f, 0.35f) : new Color(1, 1, 1, 0.06f));
            if (selected) Box(new Rect(r.x, r.y, 6 * S, r.height), new Color(0.85f, 0.3f, 1f, 1f));
            GUIStyle st = St(sLeft, 21, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold);
            Shadow(new Rect(r.x + 16 * S, r.y, r.width * 0.62f, r.height), label, st, Color.white);
            Shadow(new Rect(r.x + r.width * 0.6f, r.y, r.width * 0.38f, r.height), tag, St(sLeft, 19, (int)TextAnchor.MiddleRight, (int)FontStyle.Bold), owned ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.9f, 0.5f));
            return GUI.Button(r, "", GUIStyle.none);
        }

        // renk izgarasi: -1 = stok/yok hucresi
        void ColorGrid(Rect area, ref float y, int cur, int saved, string stockLabel, int price, System.Action<int> set)
        {
            int cols = 4;
            float gap = 8 * S, cw = (area.width - gap * (cols - 1)) / cols, ch = 58 * S;
            for (int i = -1; i < CarMods.Colors.Length; i++)
            {
                int ix = i + 1;
                Rect c = new Rect(area.x + (ix % cols) * (cw + gap), y + (ix / cols) * (ch + gap), cw, ch);
                bool sel = cur == i;
                if (sel) Box(new Rect(c.x - 3 * S, c.y - 3 * S, c.width + 6 * S, c.height + 6 * S), Color.white);
                if (i < 0)
                {
                    Box(c, new Color(0.2f, 0.2f, 0.22f, 1f));
                    Shadow(c, stockLabel, St(sCenter, 17), Color.white);
                }
                else
                {
                    Box(c, CarMods.Colors[i]);
                    if (saved == i) Shadow(new Rect(c.x, c.yMax - 22 * S, c.width, 20 * S), "✓", St(sCenter, 16), Color.white);
                }
                if (GUI.Button(c, "", GUIStyle.none)) set(i);
            }
            int rows = (CarMods.Colors.Length + 1 + cols - 1) / cols;
            y += rows * (ch + gap);
            string nm = cur >= 0 ? CarMods.ColorNames[cur] : stockLabel;
            Shadow(new Rect(area.x, y, area.width, 30 * S), nm + "   " + (cur == saved ? "(takılı)" : (cur < 0 ? "" : Util.Money(price))), St(sLeft, 19), new Color(1f, 0.9f, 0.5f));
            y += 36 * S;
        }

        void ModShopMenu(Game g)
        {
            Shops sh = Shops.I;
            Event ev = Event.current;
            if (DecalStudio.open) { DecalStudioUI(g); return; }
            Rect panel = new Rect(W - 620 * S, 14 * S, 606 * S, H - 28 * S);
            // arac goruntusunde parmakla kaydirinca kamera doner
            if (ev.type == EventType.MouseDrag && ev.mousePosition.x < panel.x)
            {
                ModShop.userYaw += ev.delta.x * 0.35f;
                ModShop.userPitch = Mathf.Clamp(ModShop.userPitch + ev.delta.y * 0.15f, -12f, 40f);
                ev.Use();
            }
            Box(panel, new Color(0.05f, 0.055f, 0.075f, 0.9f));
            Shadow(new Rect(panel.x + 20 * S, panel.y + 10 * S, 360 * S, 50 * S), "MODİFİYE", St(sLeft, 36), Shops.Colors[(int)ShopKind.Modifiye]);
            Shadow(new Rect(panel.xMax - 300 * S, panel.y + 16 * S, 280 * S, 44 * S), Util.Money(g.money), St(sMoney, 28), new Color(0.45f, 0.95f, 0.45f));
            Rect exitR = new Rect(panel.xMax - 196 * S, panel.yMax - 78 * S, 180 * S, 64 * S);
            if (ModShop.pending == null || ModShop.car == null)
            {
                Shadow(new Rect(panel.x + 24 * S, panel.y + 90 * S, panel.width - 48 * S, 200 * S),
                    ModShop.car != null && ModShop.car.def.role != CarRole.Normal ? "Polis, taksi ve otobüse modifiye yapılmaz." : "Bu araba senin değil.\nGaleriden satın aldığın arabalara modifiye yapabilirsin.", St(sLeft, 23), Color.white);
                if (Btn(exitR, "ÇIK", sBtn)) sh.Close();
                return;
            }
            ModData p = ModShop.pending, sv = ModShop.saved;
            Shadow(new Rect(20 * S, 16 * S, panel.x - 40 * S, 40 * S), ModShop.car.def.name, St(sLeft, 30), Color.white);
            Shadow(new Rect(20 * S, 56 * S, panel.x - 40 * S, 30 * S), "Kaydırarak arabayı döndür", St(sLeft, 17), new Color(1, 1, 1, 0.6f));

            // kategoriler
            Rect catV = new Rect(panel.x + 12 * S, panel.y + 66 * S, 200 * S, panel.height - 66 * S - 200 * S);
            float rowH = 52 * S;
            Rect catC = new Rect(0, 0, catV.width - 18 * S, ModShop.Cats.Length * (rowH + 4 * S));
            modCatScroll = DragScroll(catV, modCatScroll, catC);
            for (int i = 0; i < ModShop.Cats.Length; i++)
            {
                Rect r = new Rect(0, i * (rowH + 4 * S), catC.width, rowH);
                bool sel = ModShop.cat == i;
                Box(r, sel ? new Color(0.85f, 0.3f, 1f, 0.55f) : new Color(1, 1, 1, 0.07f));
                Shadow(new Rect(r.x + 10 * S, r.y, r.width - 12 * S, r.height), ModShop.Cats[i], St(sLeft, 18, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), Color.white);
                if (GUI.Button(r, "", GUIStyle.none) && !sel) { ModShop.cat = i; ModShop.userYaw = 0f; ModShop.userPitch = 0f; modOptScroll = Vector2.zero; if (ModShop.Cats[i] == "ÇIKARTMA") DecalStudio.Open(); }
            }
            GUI.EndScrollView();

            // secenekler
            Rect optV = new Rect(catV.xMax + 10 * S, catV.y, panel.xMax - catV.xMax - 22 * S, catV.height);
            float ow = optV.width - 22 * S;
            Rect optC = new Rect(0, 0, ow, modOptH > 0 ? modOptH : optV.height);
            modOptScroll = DragScroll(optV, modOptScroll, optC);
            Rect a = new Rect(0, 0, ow, 0);
            float y = 0f, rh = 56 * S, gp = 6 * S;
            string c = ModShop.Cats[ModShop.cat];
            GUIStyle sub = St(sLeft, 19, -1, (int)FontStyle.Bold);
            CarMeta cm = ModShop.car.GetComponent<CarMeta>();
            if (c == "BOYA" && (cm == null || string.IsNullOrEmpty(cm.paint)))
            {
                Shadow(new Rect(0, y, ow, 80 * S), "Bu arabanın boyası değiştirilemiyor.", St(sLeft, 20, -1, (int)FontStyle.Normal, 1), Color.white);
                y += 90 * S;
            }
            else if (c == "BOYA")
            {
                ColorGrid(a, ref y, p.paint, sv.paint, "STOK", 1500, i => ModSet(m => m.paint = i));
                Shadow(new Rect(0, y, ow, 30 * S), "KAPLAMA", sub, new Color(1, 1, 1, 0.8f)); y += 34 * S;
                for (int i = 0; i < CarMods.FinishNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.FinishNames[i], PriceTag(sv.finish == i, i == 0, CarMods.FinishPrice[i]), p.finish == i, sv.finish == i)) ModSet(m => m.finish = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 60 * S), "Polis seni ararken boyatırsan aranma silinir.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 64 * S;
            }
            else if (c == "JANT")
            {
                for (int i = 0; i <= CarMods.RimDonors.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.RimName(i), PriceTag(sv.rim == i, i == 0, i > 0 ? CarMods.RimPrice[i - 1] : 0), p.rim == i, sv.rim == i)) ModSet(m => m.rim = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 30 * S), "JANT RENGİ", sub, new Color(1, 1, 1, 0.8f)); y += 34 * S;
                ColorGrid(a, ref y, p.rimColor, sv.rimColor, "STOK", 900, i => ModSet(m => m.rimColor = i));
            }
            else if (c == "KALİPER")
                ColorGrid(a, ref y, p.caliper, sv.caliper, "YOK", 700, i => ModSet(m => m.caliper = i));
            else if (c == "SPOYLER" && ModShop.car != null && CarMods.NoSpoiler(ModShop.car.def.model))
            {
                Shadow(new Rect(0, y, ow, 60 * S), "Spoyler sadece spor arabalara takılabilir.", sub, new Color(1f, 0.85f, 0.4f));
                y += 64 * S;
            }
            else if (c == "SPOYLER" && ModShop.car != null && p.kit == 4 && CarMods.HasSpecialKit(ModShop.car.def.model))
            {
                Shadow(new Rect(0, y, ow, 90 * S), "Bu arabada ÖZEL KİT takılı. Özel kitin kendi kanadı var, o yüzden spoyler değişmez.\nSpoyler takmak için özel kiti çıkar:", sub, new Color(1f, 0.85f, 0.4f));
                y += 96 * S;
                if (Btn(new Rect(0, y, ow, 60 * S), "ÖZEL KİTİ ÇIKAR, SPOYLER SEÇ", St(sBtn, 18))) ModSet(m => { m.kit = 0; if (m.spoiler == 0) m.spoiler = 3; });
                y += 70 * S;
            }
            else if (c == "SPOYLER")
            {
                for (int i = 0; i < CarMods.SpoilerNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.SpoilerNames[i], PriceTag(sv.spoiler == i, i == 0, CarMods.SpoilerPrice[i]), p.spoiler == i, sv.spoiler == i)) ModSet(m => m.spoiler = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 30 * S), "MALZEME", sub, new Color(1, 1, 1, 0.8f)); y += 34 * S;
                for (int i = 0; i < CarMods.SpoilerMatNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.SpoilerMatNames[i], i == 1 ? "+" + Util.Money(1200) : "-", p.spoilerMat == i, sv.spoilerMat == i)) ModSet(m => m.spoilerMat = ii);
                    y += rh + gp;
                }
            }
            else if (c == "KAMBER")
            {
                for (int i = 0; i < CarMods.CamberNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.CamberNames[i], PriceTag(sv.camber == i, i == 0, CarMods.CamberPrice[i]), p.camber == i, sv.camber == i)) ModSet(m => m.camber = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), "Tekerlerin üstü içe yatar (stance görünüm).", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "BODY KIT" && ModShop.car != null && CarMods.NoKit(ModShop.car.def.model))
            {
                Shadow(new Rect(0, y, ow, 60 * S), "Body kit sadece spor arabalara takılabilir.", sub, new Color(1f, 0.85f, 0.4f));
                y += 64 * S;
            }
            else if (c == "BODY KIT")
            {
                for (int i = 0; i < CarMods.KitNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.KitNames[i], PriceTag(sv.kit == i, i == 0, CarMods.KitPrice[i]), p.kit == i, sv.kit == i)) ModSet(m => m.kit = ii);
                    y += rh + gp;
                }
                if (CarMods.HasSpecialKit(ModShop.car.def.model))
                {
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.SpecialKitName(ModShop.car.def.model), PriceTag(sv.kit == 4, false, CarMods.KitPrice[4]), p.kit == 4, sv.kit == 4)) ModSet(m => m.kit = 4);
                    y += rh + gp;
                    Shadow(new Rect(0, y, ow, 50 * S), "Özel kit arabanın gövdesini değiştirir; kendi kanadı olduğu için spoyler takılmaz.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
                }
                Shadow(new Rect(0, y, ow, 50 * S), "Ön lip, yan marşpiyel; yarış kitinde arka difüzör.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "SÜSPANSİYON")
            {
                Shadow(new Rect(0, y, ow, 30 * S), "YÜKSEKLİK", sub, new Color(1, 1, 1, 0.8f)); y += 34 * S;
                for (int h = -3; h <= 2; h++)
                {
                    int hh = h;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.HeightNames[h + 3], PriceTag(sv.height == h, h == 0, 1200), p.height == h, sv.height == h)) ModSet(m => m.height = hh);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), "Spor süspansiyon (yol tutuş) PERFORMANS bölümünde.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "CAM FİLMİ")
            {
                for (int i = 0; i < CarMods.TintNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.TintNames[i], PriceTag(sv.tint == i, i == 0, CarMods.TintPrice[i]), p.tint == i, sv.tint == i)) ModSet(m => m.tint = ii);
                    y += rh + gp;
                }
            }
            else if (c == "NEON")
                ColorGrid(a, ref y, p.neon, sv.neon, "KAPALI", 3000, i => ModSet(m => m.neon = i));
            else if (c == "FARLAR")
            {
                for (int i = 0; i < CarMods.HeadNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.HeadNames[i], PriceTag(sv.head == i, i == 0, 900), p.head == i, sv.head == i)) ModSet(m => m.head = ii);
                    y += rh + gp;
                }
            }
            else if (c == "LASTİK DUMANI")
                ColorGrid(a, ref y, p.smoke - 1, sv.smoke - 1, "BEYAZ", 1200, i => ModSet(m => m.smoke = i + 1));
            else if (c == "PLAKA")
            {
                Shadow(new Rect(0, y, ow, 30 * S), "Plaka yazısı (en fazla 8 harf/rakam)", sub, new Color(1, 1, 1, 0.8f)); y += 36 * S;
                GUIStyle tf = new GUIStyle(GUI.skin.textField) { fontSize = (int)(30 * S), alignment = TextAnchor.MiddleCenter };
                string cur = p.plate ?? "";
                string nw = GUI.TextField(new Rect(0, y, ow, 70 * S), cur, 12, tf);
                if (nw != cur) { string cl = CarMods.CleanPlate(nw); ModSet(m => m.plate = cl); }
                y += 80 * S;
                if (ModRow(new Rect(0, y, ow, rh), "Plakayı kaldır", "-", string.IsNullOrEmpty(p.plate), string.IsNullOrEmpty(sv.plate))) ModSet(m => m.plate = "");
                y += rh + gp;
                if (ModRow(new Rect(0, y, ow, rh), "CEYO 34", Util.Money(500), p.plate == "CEYO 34", sv.plate == "CEYO 34")) ModSet(m => m.plate = "CEYO 34");
                y += rh + gp;
                Shadow(new Rect(0, y, ow, 30 * S), "Fiyat: " + Util.Money(500), St(sLeft, 19), new Color(1f, 0.9f, 0.5f)); y += 36 * S;
            }
            else if (c == "EGZOZ")
            {
                for (int i = 0; i < CarMods.ExhaustNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.ExhaustNames[i], PriceTag(sv.exhaust == i, i == 0, CarMods.ExhaustPrice[i]), p.exhaust == i, sv.exhaust == i)) ModSet(m => m.exhaust = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), "Yarış egzozu gazı bırakınca alev ve patlama yapar.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "KORNA")
            {
                for (int i = 0; i < CarMods.HornNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.HornNames[i], PriceTag(sv.horn == i, i == 0, CarMods.HornPrice[i]), p.horn == i, sv.horn == i)) { ModSet(m => m.horn = ii); PreviewHorn(ii); }
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), "Seçince korna sesi bir kez çalar.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "LASTİK")
            {
                for (int i = 0; i < CarMods.TireNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.TireNames[i], PriceTag(sv.tire == i, i == 0, CarMods.TirePrice[i]), p.tire == i, sv.tire == i)) ModSet(m => m.tire = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), CarMods.TireInfo[Mathf.Clamp(p.tire, 0, CarMods.TireInfo.Length - 1)], St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "ŞANZIMAN")
            {
                for (int i = 0; i < CarMods.GearNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.GearNames[i], PriceTag(sv.gear == i, i == 0, CarMods.GearPrice[i]), p.gear == i, sv.gear == i)) ModSet(m => m.gear = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), CarMods.GearInfo[Mathf.Clamp(p.gear, 0, CarMods.GearInfo.Length - 1)], St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "HAFİFLETME")
            {
                for (int i = 0; i < CarMods.LightNames.Length; i++)
                {
                    int ii = i;
                    if (ModRow(new Rect(0, y, ow, rh), CarMods.LightNames[i], PriceTag(sv.light == i, i == 0, CarMods.LightPrice[i]), p.light == i, sv.light == i)) ModSet(m => m.light = ii);
                    y += rh + gp;
                }
                Shadow(new Rect(0, y, ow, 50 * S), "İç döşeme ve gereksiz parçalar çıkar: biraz daha hızlı ivme ve fren.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.65f)); y += 56 * S;
            }
            else if (c == "YARIŞ NO")
            {
                float bw = 90 * S;
                Box(new Rect(0, y, ow, 80 * S), new Color(1, 1, 1, 0.06f));
                Shadow(new Rect(0, y, ow, 80 * S), p.number > 0 ? "#" + p.number : "YOK", St(sCenter, 36), Color.white);
                if (Btn(new Rect(6 * S, y + 6 * S, bw, 68 * S), "−", sBtn)) ModSet(m => m.number = Mathf.Max(0, m.number - 1));
                if (Btn(new Rect(ow - bw - 6 * S, y + 6 * S, bw, 68 * S), "+", sBtn)) ModSet(m => m.number = Mathf.Min(99, m.number + 1));
                y += 90 * S;
                if (Btn(new Rect(0, y, ow * 0.48f, 60 * S), "+10", sBtn)) ModSet(m => m.number = Mathf.Min(99, m.number + 10));
                if (Btn(new Rect(ow * 0.52f, y, ow * 0.48f, 60 * S), "KALDIR", sBtn)) ModSet(m => m.number = 0);
                y += 70 * S;
                Shadow(new Rect(0, y, ow, 30 * S), "Fiyat: " + Util.Money(600), St(sLeft, 19), new Color(1f, 0.9f, 0.5f)); y += 36 * S;
            }
            else if (c == "ÇIKARTMA") DecalPanel(ref y, ow, p, sv);
            else if (c == "PERFORMANS")
            {
                int[] cur = { p.engine, p.brakes, p.turbo, p.susp, p.nitro }, own = { sv.engine, sv.brakes, sv.turbo, sv.susp, sv.nitro };
                for (int i = 0; i < 5; i++)
                {
                    Rect r = new Rect(0, y, ow, 96 * S);
                    Box(r, new Color(1, 1, 1, 0.06f));
                    Shadow(new Rect(r.x + 14 * S, r.y + 6 * S, ow, 34 * S), CarMods.PerfNames[i], St(sLeft, 21, -1, (int)FontStyle.Bold), Color.white);
                    int mx = CarMods.PerfMax[i];
                    for (int lv = 1; lv <= mx; lv++)
                    {
                        Rect d = new Rect(r.x + 14 * S + (lv - 1) * 46 * S, r.y + 50 * S, 38 * S, 30 * S);
                        Box(d, lv <= cur[i] ? (lv <= own[i] ? new Color(0.45f, 1f, 0.45f) : new Color(1f, 0.85f, 0.3f)) : new Color(1, 1, 1, 0.15f));
                    }
                    string nxt = cur[i] < mx ? "Sonraki: " + Util.Money(CarMods.PerfPrice[i][cur[i] + 1]) : "EN ÜST";
                    Shadow(new Rect(r.x + 14 * S + mx * 46 * S + 10 * S, r.y + 48 * S, 220 * S, 34 * S), nxt, St(sLeft, 17), new Color(1f, 0.9f, 0.5f));
                    int ii = i;
                    if (Btn(new Rect(r.xMax - 150 * S, r.y + 18 * S, 64 * S, 60 * S), "−", sBtn) && cur[i] > 0) ModSet(m => SetPerf(m, ii, -1));
                    if (Btn(new Rect(r.xMax - 78 * S, r.y + 18 * S, 64 * S, 60 * S), "+", sBtn) && cur[i] < mx) ModSet(m => SetPerf(m, ii, 1));
                    y += 96 * S + gp;
                }
            }
            GUI.EndScrollView();
            modOptH = Mathf.Max(y + 10 * S, optV.height);

            // sepet
            Rect bot = new Rect(panel.x + 12 * S, panel.yMax - 196 * S, panel.width - 24 * S, 104 * S);
            Box(bot, new Color(1, 1, 1, 0.05f));
            System.Collections.Generic.List<CarMods.Line> cart = CarMods.Cart(sv, p);
            int total = ModShop.Total();
            string lines = "";
            for (int i = 0; i < cart.Count && i < 2; i++) lines += cart[i].name + "  " + Util.Money(cart[i].price) + "\n";
            if (cart.Count > 2) lines += "+" + (cart.Count - 2) + " parça daha";
            if (cart.Count == 0) lines = "Sepet boş. Bir parça seç, arabada gör.";
            Shadow(new Rect(bot.x + 12 * S, bot.y + 6 * S, bot.width - 24 * S, bot.height), lines, St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.85f));
            bool changed = JsonUtility.ToJson(sv) != JsonUtility.ToJson(p);
            Rect buyR = new Rect(panel.x + 16 * S, panel.yMax - 78 * S, panel.width - 228 * S, 64 * S);
            GUI.color = changed ? (g.money >= total ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 0.55f, 0.5f)) : new Color(1, 1, 1, 0.5f);
            if (Btn(buyR, changed ? "SATIN AL  " + Util.Money(total) : "SATIN AL", sBtn) && changed) Msg(ModShop.Buy());
            GUI.color = Color.white;
            if (Btn(exitR, "ÇIK", sBtn)) sh.Close();
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(20 * S, H * 0.36f, panel.x - 40 * S, 90 * S), shopMsg, St(sCenter, 26), new Color(1f, 0.85f, 0.3f));

            // performans cubuklari (sol alt): beyaz = takili, yesil/kirmizi = secilen
            float[] s0 = ModShop.Stats(sv), s1 = ModShop.Stats(p);
            string[] sn = { "HIZ", "İVME", "FREN", "YOL TUTUŞ" };
            float bx = 24 * S, bw2 = Mathf.Min(380 * S, panel.x - 220 * S), by = H - 4 * 40 * S - 20 * S;
            for (int i = 0; i < 4; i++)
            {
                float yy = by + i * 40 * S;
                Shadow(new Rect(bx, yy, 150 * S, 32 * S), sn[i], St(sLeft, 18, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), Color.white);
                Rect br = new Rect(bx + 150 * S, yy + 6 * S, bw2, 20 * S);
                Box(br, new Color(0, 0, 0, 0.55f));
                float lo = Mathf.Min(s0[i], s1[i]), hi = Mathf.Max(s0[i], s1[i]);
                Box(new Rect(br.x, br.y, br.width * lo, br.height), new Color(0.92f, 0.92f, 0.95f));
                if (hi > lo) Box(new Rect(br.x + br.width * lo, br.y, br.width * (hi - lo), br.height), s1[i] > s0[i] ? new Color(0.4f, 1f, 0.45f) : new Color(1f, 0.4f, 0.35f));
            }
        }

        float modOptH;

        static void PreviewHorn(int mode)
        {
            Vehicle cv = Game.I != null ? Game.I.car : null;
            if (cv == null) return;
            float pt = mode > 0 && mode < CarMods.HornPitch.Length ? CarMods.HornPitch[mode] : 1f;
            Sfx.PlayPitch(mode == 4 ? Sfx.hornAir : Sfx.horn, cv.transform.position, 0.9f, mode == 4 ? 0.85f : pt);
            if (mode == 3) Sfx.PlayPitch(Sfx.horn, cv.transform.position, 0.8f, 1.26f);
        }

        static void SetPerf(ModData m, int i, int d)
        {
            switch (i)
            {
                case 0: m.engine = Mathf.Clamp(m.engine + d, 0, CarMods.PerfMax[0]); break;
                case 1: m.brakes = Mathf.Clamp(m.brakes + d, 0, CarMods.PerfMax[1]); break;
                case 2: m.turbo = Mathf.Clamp(m.turbo + d, 0, CarMods.PerfMax[2]); break;
                case 3: m.susp = Mathf.Clamp(m.susp + d, 0, CarMods.PerfMax[3]); break;
                default: m.nitro = Mathf.Clamp(m.nitro + d, 0, CarMods.PerfMax[4]); break;
            }
        }

        // ---------------------------------------------------------------- parmakla surukleyerek kaydirma
        // Cubuk yerine listenin kendisi surukleniyor; birakinca biraz kaymaya devam eder. Surukleme sirasinda dugmeye basilmis sayilmaz.
        Rect dragView;
        bool dragOn, dragMoved;
        Vector2 dragStart;
        float dragVel, flingVel;
        Rect flingView;
        float lastScrollT;

        Vector2 DragScroll(Rect view, Vector2 scroll, Rect content)
        {
            Event e = Event.current;
            float maxY = Mathf.Max(0f, content.height - view.height);
            bool inside = view.Contains(e.mousePosition);
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (inside) { dragView = view; dragOn = true; dragMoved = false; dragStart = e.mousePosition; dragVel = 0f; flingVel = 0f; }
                    break;
                case EventType.MouseDrag:
                    if (dragOn && dragView == view)
                    {
                        if (!dragMoved && Mathf.Abs(e.mousePosition.y - dragStart.y) > 12f * S) { dragMoved = true; GUIUtility.hotControl = 0; GUIUtility.keyboardControl = 0; }
                        if (dragMoved)
                        {
                            scroll.y = Mathf.Clamp(scroll.y - e.delta.y, 0f, maxY);
                            dragVel = Mathf.Lerp(dragVel, -e.delta.y / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.5f);
                            GUIUtility.hotControl = 0;
                            e.Use();
                        }
                    }
                    break;
                case EventType.MouseUp:
                    if (dragOn && dragView == view)
                    {
                        dragOn = false;
                        if (dragMoved) { flingVel = dragVel; flingView = view; dragMoved = false; e.Use(); }
                    }
                    break;
                case EventType.Repaint:
                    if (!dragOn && flingView == view && Mathf.Abs(flingVel) > 5f)
                    {
                        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                        scroll.y = Mathf.Clamp(scroll.y + flingVel * dt, 0f, maxY);
                        flingVel *= Mathf.Exp(-dt * 4f);
                        if (scroll.y <= 0f || scroll.y >= maxY) flingVel = 0f;
                    }
                    break;
            }
            scroll.y = Mathf.Clamp(scroll.y, 0f, maxY);
            Vector2 r = GUI.BeginScrollView(view, scroll, content, false, false, GUIStyle.none, GUIStyle.none);
            // ince konum cizgisi (sag kenar)
            if (maxY > 1f && e.type == EventType.Repaint)
            {
                GUI.EndScrollView();
                float bh = Mathf.Max(30f * S, view.height * view.height / content.height);
                float by = view.y + (view.height - bh) * (scroll.y / maxY);
                Box(new Rect(view.xMax - 5f * S, by, 4f * S, bh), new Color(1f, 1f, 1f, 0.35f));
                r = GUI.BeginScrollView(view, scroll, content, false, false, GUIStyle.none, GUIStyle.none);
            }
            return new Vector2(r.x, scroll.y);
        }

        // sahip olunan arabalar listesi (cekici + telefon); secilen CarDef doner
        CarDef OwnedList(Game g, Rect view)
        {
            System.Collections.Generic.List<CarDef> l = Shops.OwnedCars();
            float rowH = 64 * S;
            GUIStyle info = St(sLeft, 22, -1, (int)FontStyle.Normal);
            Rect content = new Rect(0, 0, view.width - 30 * S, Mathf.Max(1, l.Count) * rowH);
            CarDef picked = null;
            scrollP = DragScroll(view, scrollP, content);
            for (int i = 0; i < l.Count; i++)
            {
                CarDef d = l[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.05f) : new Color(1, 1, 1, 0.02f));
                bool here = g.inCar && g.car != null && g.car.def.model == d.model;
                Shadow(new Rect(row.x + 12 * S, row.y + 12 * S, row.width * 0.5f, 40 * S), d.name, info, Color.white);
                Shadow(new Rect(row.x + row.width * 0.5f, row.y + 12 * S, row.width * 0.2f, 40 * S), Mathf.RoundToInt(d.maxSpeed * 3.6f) + " km/h", info, new Color(1, 1, 1, 0.7f));
                if (here) Shadow(new Rect(row.xMax - 190 * S, row.y + 12 * S, 180 * S, 40 * S), "İÇİNDESİN", info, new Color(0.5f, 1f, 0.5f));
                else if (Btn(new Rect(row.xMax - 190 * S, row.y + 4 * S, 180 * S, row.height - 8 * S), "GETİR", sBtn)) picked = d;
            }
            GUI.EndScrollView();
            return picked;
        }

        // ---------------------------------------------------------------- telefon
        struct Dest { public string name; public Vector3 pos; }

        System.Collections.Generic.List<Dest> TaxiDests(Game g)
        {
            System.Collections.Generic.List<Dest> l = new System.Collections.Generic.List<Dest>();
            if (g.hasWaypoint) l.Add(new Dest { name = "Haritada işaretlediğim yer", pos = g.waypoint });
            Shops sh = Shops.I;
            int[] cnt = new int[Shops.Names.Length];
            int[] tot = new int[Shops.Names.Length];
            if (sh != null) for (int i = 0; i < sh.pos.Count; i++) tot[(int)sh.kinds[i]]++;
            if (sh != null)
                for (int i = 0; i < sh.pos.Count; i++)
                {
                    int k = (int)sh.kinds[i];
                    cnt[k]++;
                    string n = Shops.Names[k] + (tot[k] > 1 ? " " + cnt[k] : "");
                    if (sh.kinds[i] == ShopKind.Tamirci && cnt[k] == 1) n += " (Baran'ın garajı)";
                    l.Add(new Dest { name = n, pos = sh.pos[i] });
                }
            l.Add(new Dest { name = "OTO PAZARI (park yerleri)", pos = City.LotCenter + new Vector3(0f, 0f, -14f) });
            l.Add(new Dest { name = "CEYO RING YARIŞ PİSTİ", pos = new Vector3(-150f, 0f, -786f) });
            l.Add(new Dest { name = "LİMAN KASABASI", pos = new Vector3(City.TownR(1) + 8f, 0f, City.TownZ(1) + 9f) });
            l.Add(new Dest { name = "DAĞ ZİRVESİ", pos = City.summit + Vector3.up * 0.5f });
            l.Add(new Dest { name = "ZIP ADASI (feribot iskelesi)", pos = City.FerryIsland + new Vector3(30f, 0f, 0f) });
            l.Add(new Dest { name = "CEYO PLAJI", pos = new Vector3(1100f, 0.2f, -440f) });
            l.Add(new Dest { name = "FERİBOT (liman)", pos = City.FerryMain + new Vector3(-8f, 0f, 0f) });
            l.Add(new Dest { name = "ÇOK KATLI OTOPARK", pos = City.GarageC + new Vector3(0f, 0f, 34f) });
            l.Add(new Dest { name = "ARABA BULUŞMA ALANI", pos = City.MeetC });
            l.Add(new Dest { name = "ARABALI SİNEMA", pos = City.CinemaC + new Vector3(-50f, 0f, 0f) });
            l.Add(new Dest { name = "CEYO BURGER (drive-thru)", pos = City.ThruC + new Vector3(40f, 0f, 30f) });
            l.Add(new Dest { name = "OTO YIKAMA", pos = City.WashC + new Vector3(0f, 0f, -24f) });
            l.Add(new Dest { name = "HASTANE", pos = g.city.hospitalSpawn });
            l.Add(new Dest { name = "POLİS KARAKOLU", pos = g.city.policeSpawn });
            Missions m = Missions.I;
            if (m != null && !m.external)
                for (int i = 0; i < m.startPoints.Count; i++) l.Add(new Dest { name = "GÖREV NOKTASI " + (i + 1) + " ($)", pos = m.startPoints[i] });
            return l;
        }

        // ---------------------------------------------------------------- telefon (uygulamali)
        int galIdx = -1;
        Texture2D galTex;
        string galPath;

        void AppIcon(Rect r, Color c, string label, string glyph, System.Action act)
        {
            float isz = Mathf.Min(r.width, r.height - 30 * S);
            Rect ic = new Rect(r.center.x - isz / 2, r.y, isz, isz);
            Box(new Rect(ic.x + 3 * S, ic.y + 4 * S, ic.width, ic.height), new Color(0, 0, 0, 0.35f));
            Box(ic, c);
            Box(new Rect(ic.x, ic.y, ic.width, ic.height * 0.45f), new Color(1, 1, 1, 0.12f));
            Shadow(ic, glyph, St(sCenter, isz / S * 0.42f), Color.white);
            Shadow(new Rect(r.x - 10 * S, ic.yMax + 2 * S, r.width + 20 * S, 28 * S), label, St(sCenter, 17), Color.white);
            if (GUI.Button(new Rect(ic.x, ic.y, ic.width, ic.height + 28 * S), "", GUIStyle.none)) act();
        }

        void PhoneMenu(Game g)
        {
            Rect a = PhoneFrame(g);
            float x = a.x, y = a.y, w = a.width;
            GUIStyle info = St(sLeft, 19, -1, (int)FontStyle.Normal);
            string res = null;
            string[] titles = { "", "TAKSİ  (BEDAVA)", "ÇEKİCİ  (ARABALARIM)", "GALERİ", "HESAP", "KURUCU PANELİ", "ONLINE", "ODA KUR", "GEZİCİ TAMİRCİ", "KAYITLAR", "BANKA",
                "ARKADAŞLAR", "MESAJLAR", "TELEFON", "", "ZıpMarket", "", "", "KURUCUYA YAZ", "SON UYGULAMALAR", "CENOX GÖNDER", "İŞLER", "PROFİL", "ETKİNLİK", "YENİLİKLER", Account.I != null && Account.I.IsFounder ? "KARAKTERLERİM" : "KARAKTER" };
            int pg = Mathf.Clamp(phonePage, 0, 25);
            if (pg == 5 && (Account.I == null || !Account.I.IsFounder)) { pg = 0; phonePage = 0; }
            if (pg > 0 && titles[pg] != "")
            {
                Shadow(new Rect(x, y, w, 40 * S), titles[pg], St(sLeft, 26), new Color(1f, 0.7f, 0.35f));
                y += 46 * S;
            }
            if (pg == 0) { HomeScreen(g, a); }
            else if (pg >= 11) NewPages(g, pg, x, y, w, a);
            else if (pg == 1)
            {
                System.Collections.Generic.List<Dest> ds = TaxiDests(g);
                Rect view = new Rect(x, y, w, a.yMax - y - 84 * S);
                float rowH = 62 * S;
                Rect content = new Rect(0, 0, w - 26 * S, ds.Count * rowH);
                scrollP = DragScroll(view, scrollP, content);
                for (int i = 0; i < ds.Count; i++)
                {
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.07f) : new Color(1, 1, 1, 0.03f));
                    Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 130 * S, 30 * S), ds[i].name, St(sLeft, 18, -1, (int)FontStyle.Bold, 0), Color.white);
                    Shadow(new Rect(row.x + 10 * S, row.y + 28 * S, row.width - 130 * S, 26 * S), Mathf.RoundToInt(Util.FlatDist(g.PlayerPos, ds[i].pos)) + " m", St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
                    if (Btn(new Rect(row.xMax - 116 * S, row.y + 4 * S, 110 * S, row.height - 8 * S), "GİT", St(sBtn, 20)))
                    {
                        res = g.StartTaxi(ds[i].pos, ds[i].name);
                        if (res == null) { GUI.EndScrollView(); return; }
                    }
                }
                GUI.EndScrollView();
            }
            else if (pg == 2)
            {
                Shadow(new Rect(x, y - 4 * S, w, 30 * S), "Seç, çekici arabanı yakındaki yola bıraksın.", St(sLeft, 17, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.8f));
                CarDef pick = OwnedList(g, new Rect(x, y + 30 * S, w, a.yMax - y - 114 * S));
                if (pick != null)
                {
                    if (Shops.I != null) res = Shops.I.CallCar(pick);
                    if (res == null) return;
                }
            }
            else if (pg == 4) AccountPage(x, y, w, a);
            else if (pg == 5) FounderPanel(g, x, y, w, a);
            else if (pg == 6) OnlinePage(x, y, w, a);
            else if (pg == 7) CreateRoomPage(x, y, w, a);
            else if (pg == 9) { if (ReplayPage(g, x, y, w, a)) return; }
            else if (pg == 10) BankPage(g, x, y, w, a);
            else if (pg == 8)
            {
                Vehicle rv = Shops.I != null ? Shops.I.PhoneRepairCar() : null;
                if (rv == null)
                    Shadow(new Rect(x, y, w, 90 * S), "Tamirci çağırmak için arabanın içinde ya da yanında ol.", St(sLeft, 20, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.85f));
                else
                {
                    float hp = Mathf.Clamp01((rv.health + 500f) / 1500f);
                    string dn = rv.def != null ? rv.def.name : "Araba";
                    Shadow(new Rect(x, y, w, 34 * S), dn, St(sLeft, 22), Color.white); y += 40 * S;
                    Shadow(new Rect(x, y, w, 28 * S), "Durum: %" + Mathf.RoundToInt(hp * 100f) + (rv.engineOn ? "" : "  •  MOTOR BOZUK"), info, rv.engineOn ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.45f, 0.4f)); y += 32 * S;
                    Box(new Rect(x, y, w, 18 * S), new Color(1, 1, 1, 0.12f));
                    Box(new Rect(x, y, w * hp, 18 * S), Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(0.3f, 0.9f, 0.4f), hp)); y += 30 * S;
                    Shadow(new Rect(x, y, w, 60 * S), "Gezici tamirci bulunduğun yere gelir, arabayı anında tamir eder. Polis aramasını silmez (onun için tamirci dükkanına git).", St(sLeft, 16, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.7f)); y += 70 * S;
                    int pr = Shops.I.PhoneRepairPrice(rv);
                    if (Btn(new Rect(x, y, w, 64 * S), "MOTOR TAMİR  " + Util.Money(pr), St(sBtn, 22))) { res = Shops.I.PhoneRepair(); if (res == null) return; }
                    y += 72 * S;
                    if (Btn(new Rect(x, y, w, 64 * S), "KAPORTA DÜZELT  " + Util.Money(Shops.I.BodyPrice(rv)), St(sBtn, 22))) { res = Shops.I.RepairBody(rv); if (res == null) return; }
                }
            }
            else
            {
                string[] f = PhotoMode.Files();
                if (f.Length == 0)
                    Shadow(new Rect(x, y + 20 * S, w, 120 * S), "Henüz fotoğraf yok.\nKamera uygulamasıyla fotoğraf çek; telefonunun galerisine de kaydolur.", St(sLeft, 19, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.8f));
                else
                {
                    if (galIdx < 0 || galIdx >= f.Length) galIdx = 0;
                    if (galPath != f[galIdx])
                    {
                        if (galTex != null) Destroy(galTex);
                        galTex = PhotoMode.LoadPhoto(f[galIdx]);
                        galPath = f[galIdx];
                    }
                    Rect pr = new Rect(x, y, w, a.yMax - y - 160 * S);
                    if (galTex != null) GUI.DrawTexture(pr, galTex, ScaleMode.ScaleToFit);
                    float by2 = pr.yMax + 8 * S;
                    if (Btn(new Rect(x, by2, w * 0.3f, 56 * S), "<", sBtn)) galIdx = (galIdx + 1) % f.Length;
                    Shadow(new Rect(x + w * 0.3f, by2, w * 0.4f, 56 * S), (galIdx + 1) + " / " + f.Length, St(sCenter, 20), Color.white);
                    if (Btn(new Rect(x + w * 0.7f, by2, w * 0.3f, 56 * S), ">", sBtn)) galIdx = (galIdx - 1 + f.Length) % f.Length;
                    if (Btn(new Rect(x, by2 + 62 * S, w, 50 * S), sharePick ? "VAZGEÇ" : "PAYLAŞ", St(sBtn, 18))) sharePick = !sharePick;
                    if (sharePick) SharePicker(f[galIdx], x, pr.y, w, pr.height);
                }
            }
            if (res != null) Msg(res);
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(x, a.yMax - 130 * S, w, 44 * S), shopMsg, St(sCenter, 19), new Color(1f, 0.85f, 0.3f));
            if (g.state != GameState.Phone) return;
            NavBar(g);
            Shade(g);
        }

        /// <summary>Telefon > Banka: bakiye, ATM'deysen yatir/cek, sigorta.</summary>
        void BankPage(Game g, float x, float y, float w, Rect a)
        {
            Economy e = Economy.I;
            if (e == null) return;
            GUIStyle big = St(sLeft, 26), info = St(sLeft, 17, -1, (int)FontStyle.Normal, 1);
            Box(new Rect(x, y, w, 120 * S), new Color(0.1f, 0.3f, 0.6f, 0.55f));
            Shadow(new Rect(x + 14 * S, y + 8 * S, w, 30 * S), "Banka hesabın", info, new Color(1, 1, 1, 0.75f));
            Shadow(new Rect(x + 14 * S, y + 36 * S, w, 40 * S), Util.Money(e.Bank), big, Color.white);
            Shadow(new Rect(x + 14 * S, y + 80 * S, w, 30 * S), Loc.T("Cebindeki: ") + Util.Money(g.money), info, new Color(1, 1, 1, 0.75f));
            y += 132 * S;
            if (e.atmOpen)
            {
                float bw = (w - 16 * S) / 3f;
                int[] amts = { 1000, 10000, -1 };
                string[] lab = { "1.000", "10.000", "HEPSİ" };
                Shadow(new Rect(x, y, w, 28 * S), "YATIR (cepten bankaya)", info, new Color(0.6f, 1f, 0.6f));
                y += 30 * S;
                for (int i = 0; i < 3; i++)
                    if (Btn(new Rect(x + i * (bw + 8 * S), y, bw, 52 * S), lab[i], St(sBtn, 17))) { string r = e.Deposit(amts[i] < 0 ? g.money : amts[i]); if (r != null) Msg(r); }
                y += 60 * S;
                Shadow(new Rect(x, y, w, 28 * S), "ÇEK (bankadan cebe)", info, new Color(1f, 0.85f, 0.5f));
                y += 30 * S;
                for (int i = 0; i < 3; i++)
                    if (Btn(new Rect(x + i * (bw + 8 * S), y, bw, 52 * S), lab[i], St(sBtn, 17))) { string r = e.Withdraw(amts[i] < 0 ? e.Bank : amts[i]); if (r != null) Msg(r); }
                y += 64 * S;
            }
            else
            {
                Shadow(new Rect(x, y, w, 60 * S), "Para yatırıp çekmek için şehirdeki bir ATM'ye git (haritada B). Ölünce ya da yakalanınca cebindekinin %25'i gider, bankadaki güvende.", info, new Color(1, 1, 1, 0.8f));
                y += 66 * S;
            }
            Shadow(new Rect(x, y, w, 26 * S), "Günlük faiz: %1 (en fazla 5.000 Cenox)", info, new Color(1, 1, 1, 0.6f));
            y += 34 * S;
            // sigorta
            Box(new Rect(x, y, w, 110 * S), new Color(1, 1, 1, 0.06f));
            Shadow(new Rect(x + 12 * S, y + 6 * S, w, 30 * S), "ARABA SİGORTASI", St(sLeft, 20), new Color(0.5f, 0.85f, 1f));
            Shadow(new Rect(x + 12 * S, y + 36 * S, w - 24 * S, 44 * S), e.Insured ? Loc.T("Aktif, kalan gün: ") + e.InsuranceDaysLeft + Loc.T(". Araban patlarsa çekiciyle ücretsiz yenisi gelir.") : Loc.T("Yok. Araban patlarsa yeniden yaptırmak araba fiyatının %20'si."), info, Color.white);
            if (Btn(new Rect(x + w - 230 * S, y + 64 * S, 220 * S, 40 * S), Loc.T("7 GÜN  ") + Util.Money(Economy.InsurancePrice), St(sBtn, 15))) { string r = e.BuyInsurance(); Msg(r ?? Loc.T("Sigorta alındı!")); }
        }

        string delAsk = "";

        /// <summary>Telefon > Kayitlar: BeamNG tarzi oyun kayitlari (video degil). true donerse telefon kapandi.</summary>
        bool ReplayPage(Game g, float x, float y, float w, Rect a)
        {
            Replay rp = Replay.I;
            if (rp == null) return false;
            GUIStyle info = St(sLeft, 17, -1, (int)FontStyle.Normal, 1);
            Shadow(new Rect(x, y - 4 * S, w, 48 * S), "Video değil, oyunun kendisi kaydedilir. Açınca kamerayı istediğin gibi gezdirirsin. Online'da da çalışır: izlerken yerinde beklersin.", info, new Color(1, 1, 1, 0.75f));
            y += 50 * S;
            if (rp.Recording)
            {
                if (Btn(new Rect(x, y, w, 58 * S), "KAYDI DURDUR  " + Replay.Fmt(rp.RecTime), St(sBtn, 20))) { string e = rp.StopRec(); if (e != null) Msg(e); }
            }
            else if (Btn(new Rect(x, y, w, 58 * S), "KAYDA BAŞLA", St(sBtn, 20)))
            {
                string e = rp.StartRec();
                if (e != null) Msg(e); else { g.SetState(GameState.Playing); return true; }
            }
            y += 66 * S;
            System.Collections.Generic.List<Replay.Header> l = rp.List();
            if (l.Count == 0)
            {
                Shadow(new Rect(x, y + 10 * S, w, 90 * S), "Henüz kayıt yok. Oyunda sol üstteki KAYIT düğmesine bas, sonra DURDUR.", St(sLeft, 18, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.8f));
                return false;
            }
            Rect view = new Rect(x, y, w, a.yMax - y - 84 * S);
            float rowH = 70 * S;
            Rect content = new Rect(0, 0, w - 26 * S, l.Count * rowH);
            scrollP = DragScroll(view, scrollP, content);
            for (int i = 0; i < l.Count; i++)
            {
                Replay.Header h = l[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.07f) : new Color(1, 1, 1, 0.03f));
                Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 230 * S, 32 * S), h.date, St(sLeft, 18, -1, (int)FontStyle.Bold, 0), Color.white);
                Shadow(new Rect(row.x + 10 * S, row.y + 32 * S, row.width - 230 * S, 28 * S), Replay.Fmt(h.len) + "   •   " + h.kb + " KB" + (h.online ? "   •   online" : ""), St(sLeft, 15, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.6f));
                if (Btn(new Rect(row.xMax - 222 * S, row.y + 4 * S, 116 * S, row.height - 8 * S), "İZLE", St(sBtn, 19)))
                {
                    string e = rp.Play(h.path);
                    if (e == null) { GUI.EndScrollView(); return true; }
                    Msg(e);
                }
                bool ask = delAsk == h.path;
                if (Btn(new Rect(row.xMax - 100 * S, row.y + 4 * S, 96 * S, row.height - 8 * S), ask ? "EMİN?" : "SİL", St(sBtn, ask ? 16 : 19)))
                {
                    if (ask) { rp.Delete(h.path); delAsk = ""; GUI.EndScrollView(); return false; }
                    delAsk = h.path;
                }
            }
            GUI.EndScrollView();
            return false;
        }

        string accUser = "", accPass = "";

        void AccountPage(float x, float y, float w, Rect a)
        {
            Account ac = Account.I;
            GUIStyle info = St(sLeft, 18, -1, (int)FontStyle.Normal, 1);
            if (ac == null) return;
            if (ac.signedIn && ac.needName)
            {
                Shadow(new Rect(x, y, w, 60 * S), "E-postanla hesap açıldı. Oyunda görünecek kullanıcı adını ve şifreni seç (sonra bunlarla da girebilirsin).", info, new Color(1, 1, 1, 0.85f));
                y += 66 * S;
                GUIStyle tf2 = new GUIStyle(GUI.skin.textField) { fontSize = (int)(24 * S), alignment = TextAnchor.MiddleLeft };
                Shadow(new Rect(x, y, w, 26 * S), "Kullanıcı adı", St(sLeft, 16), new Color(1, 1, 1, 0.7f)); y += 26 * S;
                accUser = GUI.TextField(new Rect(x, y, w, 54 * S), accUser ?? "", 20, tf2).ToLowerInvariant();
                y += 60 * S;
                Shadow(new Rect(x, y, w, 26 * S), "Şifre", St(sLeft, 16), new Color(1, 1, 1, 0.7f)); y += 26 * S;
                accPass = GUI.PasswordField(new Rect(x, y, w, 54 * S), accPass ?? "", '*', 30, tf2);
                y += 64 * S;
                GUI.enabled = !ac.busy;
                if (Btn(new Rect(x, y, w * 0.6f, 62 * S), "TAMAM", sBtn)) ac.ChooseName(accUser, accPass);
                if (Btn(new Rect(x + w * 0.64f, y, w * 0.36f, 62 * S), "VAZGEÇ", sBtn)) ac.SignOut();
                GUI.enabled = true;
                y += 72 * S;
            }
            else if (ac.signedIn)
            {
                Shadow(new Rect(x, y, w, 36 * S), ac.username, St(sLeft, 28), Color.white);
                y += 40 * S;
                if (ac.IsFounder) { Box(new Rect(x, y, 150 * S, 34 * S), new Color(0.9f, 0.7f, 0.15f)); Shadow(new Rect(x, y, 150 * S, 34 * S), "★ KURUCU", St(sCenter, 18), Color.white); y += 44 * S; }
                Shadow(new Rect(x, y, w, 60 * S), "İlerlemen (para, arabalar, modifiyeler, hikâye) her dakika buluta kaydediliyor.", info, new Color(1, 1, 1, 0.8f));
                y += 70 * S;
                if (Btn(new Rect(x, y, w, 62 * S), "ŞİMDİ KAYDET", sBtn) && !ac.busy) ac.SaveNow();
                y += 72 * S;
                if (ac.emailLinked) { Shadow(new Rect(x, y, w, 40 * S), "✓ E-posta bağlı (e-postanla da girebilirsin)", St(sLeft, 19), new Color(0.5f, 1f, 0.6f)); y += 48 * S; }
                else { if (Btn(new Rect(x, y, w, 62 * S), "E-POSTA BAĞLA", sBtn) && !ac.busy) ac.EmailStart(true); y += 72 * S; }
                if (Btn(new Rect(x, y, w, 62 * S), "ÇIKIŞ YAP", sBtn)) { ac.SignOut(); if (Game.I != null && Game.I.state != GameState.Title && !TourBot.Active) { if (Online.InRoom) Online.I.Leave(); Game.I.ToTitle(); } }
                y += 72 * S;
                bool silEmin = Time.unscaledTime < silT;
                if (silEmin) { Shadow(new Rect(x, y, w, 44 * S), "Paran, arabaların ve tüm kaydın KALICI silinir, geri gelmez!", St(sLeft, 16, -1, (int)FontStyle.Bold, 1), new Color(1f, 0.5f, 0.4f)); y += 46 * S; }
                if (!ac.IsFounder && Btn(new Rect(x, y, w, 46 * S), silEmin ? "EVET, HESABIMI SİL" : "HESABIMI SİL", St(sBtn, 16)) && !ac.busy)
                {
                    if (silEmin) { silT = 0f; ac.DeleteAccount(); } else silT = Time.unscaledTime + 6f;
                }
                y += 52 * S;
            }
            else
            {
                Shadow(new Rect(x, y, w, 50 * S), "Hesap açarsan ilerlemen buluta kaydedilir, online oynayabilirsin.", info, new Color(1, 1, 1, 0.8f));
                y += 56 * S;
                GUIStyle tf = new GUIStyle(GUI.skin.textField) { fontSize = (int)(24 * S), alignment = TextAnchor.MiddleLeft };
                Shadow(new Rect(x, y, w, 26 * S), "Kullanıcı adı", St(sLeft, 16), new Color(1, 1, 1, 0.7f)); y += 26 * S;
                accUser = GUI.TextField(new Rect(x, y, w, 54 * S), accUser ?? "", 20, tf).ToLowerInvariant();
                y += 60 * S;
                Shadow(new Rect(x, y, w, 26 * S), "Şifre", St(sLeft, 16), new Color(1, 1, 1, 0.7f)); y += 26 * S;
                accPass = GUI.PasswordField(new Rect(x, y, w, 54 * S), accPass ?? "", '*', 30, tf);
                y += 64 * S;
                GUI.enabled = !ac.busy;
                if (Btn(new Rect(x, y, w * 0.48f, 62 * S), "GİRİŞ YAP", sBtn)) ac.SignIn(accUser, accPass);
                if (Btn(new Rect(x + w * 0.52f, y, w * 0.48f, 62 * S), "KAYIT OL", sBtn)) ac.SignUp(accUser, accPass);
                y += 70 * S;
                if (Btn(new Rect(x, y, w, 62 * S), "✉  E-POSTA İLE GİR / KAYIT OL", sBtn)) ac.EmailStart(false);
                GUI.enabled = true;
                y += 70 * S;
                Shadow(new Rect(x, y, w, 50 * S), "Şifre: en az 8 karakter, büyük + küçük harf, rakam ve sembol (ör: Araba.2027)", St(sLeft, 15, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.6f));
                y += 54 * S;
            }
            if (!string.IsNullOrEmpty(ac.status))
                Shadow(new Rect(x, y, w, 60 * S), ac.status, St(sLeft, 18, -1, (int)FontStyle.Bold, 1), new Color(1f, 0.85f, 0.3f));
        }

        string bildirPid = ""; float bildirT, silT;
        string onCode = "", onPass = "", newName = "", newPass = "";
        int newMax = 8, newMode;
        static readonly string[] QuickChat = { "Selam!", "Yarışalım mı?", "Beni takip et", "Buluşalım", "GG", "Haha" };

        string QuotaLine()
        {
            if (OnlineQuota.Unlimited) return "Online süre: sınırsız (kurucu)";
            return "Kalan online süre: " + OnlineQuota.WaitText((long)OnlineQuota.Remaining);
        }

        void OnlinePage(float x, float y, float w, Rect a)
        {
            Online o = Online.I;
            if (o == null) return;
            GUIStyle info = St(sLeft, 17, -1, (int)FontStyle.Normal, 1);
            GUIStyle tf = new GUIStyle(GUI.skin.textField) { fontSize = (int)(22 * S), alignment = TextAnchor.MiddleLeft };
            float bottom = a.yMax - 130 * S;
            if (Account.I != null && Account.I.OfflineMode)
            {
                bool od = Account.I.outdated;
                Shadow(new Rect(x, y, w, 50 * S), od ? "GÜNCELLEME GEREKLİ" : "BULUT BAKIMDA", St(sLeft, 30), new Color(1f, 0.7f, 0.25f));
                Shadow(new Rect(x, y + 56 * S, w, 160 * S), (od ? Account.OutdatedText + "\nSenin sürümün: " + Application.version + "  •  Yeni sürüm: " + Account.I.latestVersion : Account.DownText), St(sLeft, 19, -1, (int)FontStyle.Normal, 1), Color.white);
                return;
            }
            if (!string.IsNullOrEmpty(o.newerSeen) && !Online.InRoom)
            {
                Shadow(new Rect(x, y, w, 40 * S), "Yeni sürüm (" + o.newerSeen + ") çıktı! Güncelleyince o odaları da görürsün.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1f, 0.8f, 0.3f));
                y += 44 * S;
            }
            if (Online.Maintenance && !Online.InRoom)
            {
                Shadow(new Rect(x, y, w, 50 * S), "ONLINE BAKIMDA", St(sLeft, 30), new Color(1f, 0.7f, 0.25f));
                Shadow(new Rect(x, y + 56 * S, w, 120 * S), Online.MaintenanceText + "\nKalan: " + Mathf.CeilToInt((Online.maintenanceUntil - Time.realtimeSinceStartup) / 60f) + " dk", St(sLeft, 19, -1, (int)FontStyle.Normal, 1), Color.white);
                return;
            }
            if (Account.I == null || !Account.I.signedIn)
            {
                Shadow(new Rect(x, y, w, 80 * S), "Online oynamak için önce Hesap uygulamasından giriş yap ya da kayıt ol.", St(sLeft, 19, -1, (int)FontStyle.Normal, 1), Color.white);
                y += 90 * S;
                if (Btn(new Rect(x, y, w, 60 * S), "HESAP", sBtn)) Go(4);
                return;
            }
            if (Online.InRoom)
            {
                Shadow(new Rect(x, y, w, 30 * S), o.roomName, St(sLeft, 22), Color.white); y += 32 * S;
                Shadow(new Rect(x, y, w, 40 * S), "Oda kodu: " + o.roomCode, St(sLeft, 26), new Color(1f, 0.85f, 0.3f)); y += 40 * S;
                Shadow(new Rect(x, y, w, 24 * S), o.mode + "   •   " + (o.IsHost ? "Oda sahibi sensin" : "Katılımcı"), info, new Color(1, 1, 1, 0.75f)); y += 26 * S;
                Shadow(new Rect(x, y, w, 24 * S), QuotaLine(), info, new Color(0.6f, 1f, 0.7f)); y += 30 * S;
                if (o.IsHost && o.PartyActive)
                {
                    if (Btn(new Rect(x, y, w, 50 * S), "ETKİNLİĞİ DURDUR", St(sBtn, 17))) { o.StopParty(); return; }
                    y += 56 * S;
                }
                else if (o.IsHost && Race.I != null && !Race.I.Active)
                {
                    float hw2 = (w - 8 * S) / 2f;
                    if (Btn(new Rect(x, y, hw2, 48 * S), "PİST YARIŞI", St(sBtn, 16))) { o.StartRace(Race.CourseRing); Game.I.SetState(GameState.Playing); return; }
                    if (Btn(new Rect(x + hw2 + 8 * S, y, hw2, 48 * S), "DAĞ YARIŞI", St(sBtn, 16))) { o.StartRace(Race.CourseMountain); Game.I.SetState(GameState.Playing); return; }
                    y += 54 * S;
                    if (Btn(new Rect(x, y, hw2, 48 * S), "POLİS-KAÇAK", St(sBtn, 16))) { string er = o.StartChase(); if (er != null) Msg(er); else Game.I.SetState(GameState.Playing); return; }
                    if (Btn(new Rect(x + hw2 + 8 * S, y, hw2, 48 * S), "DRİFT KAPIŞMASI", St(sBtn, 16))) { string er = o.StartDriftBattle(); if (er != null) Msg(er); else Game.I.SetState(GameState.Playing); return; }
                    y += 56 * S;
                }
                else if (!o.IsHost && !o.PartyActive && (Race.I == null || !Race.I.Active))
                {
                    Shadow(new Rect(x, y, w, 26 * S), "Oda sahibi yarış, polis-kaçak ya da drift kapışması başlatabilir.", info, new Color(1f, 0.85f, 0.3f));
                    y += 30 * S;
                }
                float listH = Mathf.Max(80 * S, bottom - y - 204 * S);
                Rect view = new Rect(x, y, w, listH);
                float rowH = 52 * S;
                Rect content = new Rect(0, 0, w - 26 * S, (o.remotes.Count + 1) * rowH);
                scrollP = DragScroll(view, scrollP, content);
                Rect me = new Rect(0, 0, content.width, rowH - 4 * S);
                Box(me, new Color(1, 1, 1, 0.08f));
                Shadow(new Rect(me.x + 10 * S, me.y, me.width, me.height), (Account.I.IsFounder ? "★ " : "") + Account.I.username + "  (sen)", St(sLeft, 18, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), Color.white);
                int ri = 1;
                foreach (RemotePlayer r in o.remotes.Values)
                {
                    Rect row = new Rect(0, ri * rowH, content.width, rowH - 4 * S);
                    Box(row, new Color(1, 1, 1, 0.05f));
                    Shadow(new Rect(row.x + 10 * S, row.y, row.width * 0.5f, row.height), (r.founder ? "★ " : "") + (string.IsNullOrEmpty(r.name) ? "..." : r.name) + (r.id == 0 ? "  (oda sahibi)" : ""), St(sLeft, 17, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), r.founder ? new Color(1f, 0.8f, 0.2f) : Color.white);
                    float bx = row.xMax;
                    if (o.CanKick(r) && r.id != 0) { bx -= 74 * S; if (Btn(new Rect(bx, row.y + 4 * S, 70 * S, row.height - 8 * S), "AT", St(sBtn, 17))) o.Kick(r.id); }
                    if (Account.I.IsFounder) { bx -= 104 * S; if (Btn(new Rect(bx, row.y + 4 * S, 100 * S, row.height - 8 * S), "+10 BİN", St(sBtn, 16))) o.Give(r.id, 10000); }
                    if (r.lastT > 0f) { bx -= 134 * S; if (Btn(new Rect(bx, row.y + 4 * S, 130 * S, row.height - 8 * S), "YANINA GİT", St(sBtn, 15))) { o.GoTo(r); if (Game.I != null && Game.I.state == GameState.Phone) Game.I.SetState(GameState.Playing); } }
                    else { bx -= 134 * S; Shadow(new Rect(bx, row.y, 130 * S, row.height), "bağlanıyor...", St(sCenter, 14), new Color(1f, 0.85f, 0.3f)); }
                    if (!r.founder && !string.IsNullOrEmpty(r.pid) && Kurucu.I != null)
                    {
                        bx -= 94 * S;
                        bool sus = Kurucu.Susturuldu(r.pid), emin = bildirPid == r.pid && Time.unscaledTime < bildirT;
                        if (Btn(new Rect(bx, row.y + 4 * S, 90 * S, row.height - 8 * S), sus ? "BİLDİRİLDİ" : emin ? "EMİN MİSİN?" : "BİLDİR", St(sBtn, sus || emin ? 12 : 15)) && !sus)
                        {
                            if (emin) { Kurucu.I.Bildir(r); bildirPid = ""; }
                            else { bildirPid = r.pid; bildirT = Time.unscaledTime + 4f; }
                        }
                    }
                    ri++;
                }
                GUI.EndScrollView();
                y += listH + 6 * S;
                chatText = GUI.TextField(new Rect(x, y, w - 150 * S, 48 * S), chatText ?? "", 120, tf);
                if (Btn(new Rect(x + w - 144 * S, y, 144 * S, 48 * S), "GÖNDER", St(sBtn, 17))) SendChat(o);
                y += 54 * S;
                float qw = (w - 10 * S) / 3f;
                for (int i = 0; i < QuickChat.Length; i++)
                    if (Btn(new Rect(x + (i % 3) * (qw + 5 * S), y + (i / 3) * 50 * S, qw, 44 * S), QuickChat[i], St(sBtn, 15))) o.Say(QuickChat[i]);
                y += 104 * S;
                if (Btn(new Rect(x, Mathf.Min(y, bottom), w, 54 * S), "ODADAN ÇIK", sBtn)) o.Leave();
                return;
            }
            if (o.state == 1)
            {
                Shadow(new Rect(x, y, w, 40 * S), "Bağlanıyor...", St(sLeft, 22), Color.white);
                Shadow(new Rect(x, y + 44 * S, w, 60 * S), o.status, info, new Color(1f, 0.85f, 0.3f));
                return;
            }
            Shadow(new Rect(x, y, w, 24 * S), QuotaLine(), info, new Color(0.6f, 1f, 0.7f)); y += 28 * S;
            if (Btn(new Rect(x, y, w * 0.58f, 54 * S), "ODA KUR", sBtn)) { Go(7); if (string.IsNullOrEmpty(newName)) newName = Account.I.username + " odası"; }
            if (Btn(new Rect(x + w * 0.62f, y, w * 0.38f, 54 * S), o.listing ? "..." : "YENİLE", sBtn)) o.Refresh();
            y += 62 * S;
            onCode = GUI.TextField(new Rect(x, y, w * 0.58f, 50 * S), onCode ?? "", 6, tf).ToUpperInvariant();
            if (Btn(new Rect(x + w * 0.62f, y, w * 0.38f, 50 * S), "KODLA GİR", St(sBtn, 18)) && onCode.Length >= 4) o.Join(null, onCode, onPass);
            y += 56 * S;
            Shadow(new Rect(x, y, w, 22 * S), "Oda şifresi (şifreli odalar için)", St(sLeft, 15), new Color(1, 1, 1, 0.6f)); y += 22 * S;
            onPass = GUI.TextField(new Rect(x, y, w, 46 * S), onPass ?? "", 30, tf);
            y += 52 * S;
            Rect lv = new Rect(x, y, w, Mathf.Max(60 * S, bottom - y - 40 * S));
            float rh = 64 * S;
            Rect lc = new Rect(0, 0, w - 26 * S, Mathf.Max(1, o.rooms.Count) * rh);
            scrollP = DragScroll(lv, scrollP, lc);
            for (int i = 0; i < o.rooms.Count; i++)
            {
                Unity.Services.Lobbies.Models.Lobby l = o.rooms[i];
                Rect row = new Rect(0, i * rh, lc.width, rh - 6 * S);
                Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.07f) : new Color(1, 1, 1, 0.03f));
                int cnt = l.MaxPlayers - l.AvailableSlots;
                Unity.Services.Lobbies.Models.DataObject md = null;
                string mname = l.Data != null && l.Data.TryGetValue("mod", out md) && md != null ? md.Value : "";
                Shadow(new Rect(row.x + 10 * S, row.y + 2 * S, row.width - 120 * S, 30 * S), (l.HasPassword ? "[ŞİFRELİ] " : "") + l.Name, St(sLeft, 17, -1, (int)FontStyle.Bold, 0), Color.white);
                Shadow(new Rect(row.x + 10 * S, row.y + 30 * S, row.width - 120 * S, 26 * S), cnt + "/" + l.MaxPlayers + " oyuncu   " + mname, St(sLeft, 15, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.65f));
                if (l.AvailableSlots > 0 && Btn(new Rect(row.xMax - 104 * S, row.y + 4 * S, 100 * S, row.height - 8 * S), "GİR", St(sBtn, 19))) o.Join(l.Id, null, onPass);
            }
            GUI.EndScrollView();
            if (!string.IsNullOrEmpty(o.status)) Shadow(new Rect(x, bottom - 34 * S, w, 34 * S), o.status, St(sLeft, 16, -1, (int)FontStyle.Bold, 1), new Color(1f, 0.85f, 0.3f));
        }

        void SendChat(Online o)
        {
            string t = (chatText ?? "").Trim();
            if (t.Length == 0) return;
            o.Say(t);
            chatText = "";
        }

        void CreateRoomPage(float x, float y, float w, Rect a)
        {
            Online o = Online.I;
            if (o == null) return;
            GUIStyle tf = new GUIStyle(GUI.skin.textField) { fontSize = (int)(22 * S), alignment = TextAnchor.MiddleLeft };
            GUIStyle lab = St(sLeft, 16);
            Shadow(new Rect(x, y, w, 22 * S), "Oda adı", lab, new Color(1, 1, 1, 0.7f)); y += 22 * S;
            newName = GUI.TextField(new Rect(x, y, w, 50 * S), newName ?? "", 30, tf); y += 58 * S;
            Shadow(new Rect(x, y, w, 22 * S), "Şifre (isteğe bağlı, en az 4 karakter)", lab, new Color(1, 1, 1, 0.7f)); y += 22 * S;
            newPass = GUI.TextField(new Rect(x, y, w, 50 * S), newPass ?? "", 30, tf); y += 60 * S;
            Shadow(new Rect(x, y, w * 0.5f, 52 * S), "Kişi sayısı: " + newMax, St(sLeft, 20, (int)TextAnchor.MiddleLeft), Color.white);
            if (Btn(new Rect(x + w - 136 * S, y, 64 * S, 52 * S), "−", sBtn)) newMax = Mathf.Max(2, newMax - 1);
            if (Btn(new Rect(x + w - 66 * S, y, 64 * S, 52 * S), "+", sBtn)) newMax = Mathf.Min(8, newMax + 1);
            y += 62 * S;
            Shadow(new Rect(x, y, w, 22 * S), "Mod", lab, new Color(1, 1, 1, 0.7f)); y += 24 * S;
            for (int i = 0; i < Online.Modes.Length; i++)
            {
                Rect r = new Rect(x, y, w, 50 * S);
                Box(r, newMode == i ? new Color(0.85f, 0.25f, 0.45f, 0.6f) : new Color(1, 1, 1, 0.07f));
                Shadow(new Rect(r.x + 12 * S, r.y, r.width, r.height), Online.Modes[i], St(sLeft, 19, (int)TextAnchor.MiddleLeft, (int)FontStyle.Bold), Color.white);
                if (GUI.Button(r, "", GUIStyle.none)) newMode = i;
                y += 56 * S;
            }
            Shadow(new Rect(x, y, w, 44 * S), "Odada oda sahibi: pist/dağ yarışı, polis-kaçak ve drift kapışması başlatabilir.", St(sLeft, 15, -1, (int)FontStyle.Normal, 1), new Color(1, 1, 1, 0.55f)); y += 46 * S;
            if (Btn(new Rect(x, y, w, 60 * S), "ODAYI KUR", sBtn)) { o.Create(newName, newPass, newMax, newMode); Go(6); }
            y += 66 * S;
            if (!string.IsNullOrEmpty(o.status)) Shadow(new Rect(x, y, w, 50 * S), o.status, St(sLeft, 16, -1, (int)FontStyle.Bold, 1), new Color(1f, 0.85f, 0.3f));
        }

        static Color MtnColor(int kind)
        {
            switch (kind)
            {
                case City.SiteDrift: return new Color(1f, 0.5f, 0.15f);
                case City.SiteCamp: return new Color(0.35f, 0.8f, 0.35f);
                case City.SiteLake: return new Color(0.3f, 0.6f, 1f);
                case City.SiteCabin: return new Color(0.75f, 0.5f, 0.3f);
                default: return new Color(0.85f, 0.85f, 0.95f);
            }
        }
        static string MtnLetter(int kind)
        {
            switch (kind)
            {
                case City.SiteDrift: return "D";
                case City.SiteCamp: return "K";
                case City.SiteLake: return "G";
                case City.SiteCabin: return "E";
                default: return "S";
            }
        }

        // ---------------------------------------------------------------- online etkinlik (polis-kacak, drift kapismasi)
        void PartyOverlay(Game g)
        {
            Online o = Online.I;
            if (o == null || !Online.InRoom) return;
            float bw = 640 * S, bx = W * 0.5f - bw / 2f, by = 40 * S;
            if (o.partyKind == Online.PartyChase)
            {
                float left = Mathf.Max(0f, o.partyDur - o.partyT);
                string t;
                Color c;
                if (o.partyT < Online.HeadStart)
                {
                    int cd = Mathf.CeilToInt(Online.HeadStart - o.partyT);
                    t = o.IAmKacak ? "KAÇ!  Polisler " + cd + " sn sonra çıkıyor" : "Bekle... " + cd + " sn sonra " + o.kacakName + " peşine düş";
                    c = new Color(1f, 0.85f, 0.3f);
                }
                else if (o.IAmKacak) { t = "KAÇAK SENSİN  •  " + Race.Fmt(left); c = new Color(1f, 0.45f, 0.4f); }
                else
                {
                    Vector3 kp; string dist = "";
                    if (o.KacakPos(out kp)) dist = "  •  " + Mathf.RoundToInt(Util.FlatDist(kp, g.PlayerPos)) + " m";
                    t = "YAKALA: " + o.kacakName + "  •  " + Race.Fmt(left) + dist;
                    c = new Color(0.5f, 0.75f, 1f);
                }
                Box(new Rect(bx, by, bw, 50 * S), new Color(0, 0, 0, 0.55f));
                Shadow(new Rect(bx, by, bw, 50 * S), t, St(sCenter, 22), c);
                if (o.catchK > 0.01f)
                {
                    Rect cr = new Rect(bx + 40 * S, by + 54 * S, bw - 80 * S, 16 * S);
                    Box(cr, new Color(0, 0, 0, 0.6f));
                    Box(new Rect(cr.x, cr.y, cr.width * o.catchK, cr.height), new Color(1f, 0.25f, 0.2f, 0.9f));
                    Shadow(new Rect(cr.x, cr.y + 16 * S, cr.width, 24 * S), o.IAmKacak ? "Yakalanıyorsun! Uzaklaş!" : "Yakalıyorsun, yanında kal!", St(sCenter, 15), Color.white);
                }
                if (o.IsHost && Btn(new Rect(W * 0.5f - 90 * S, by + 96 * S, 180 * S, 40 * S), "DURDUR", St(sBtn, 14))) o.StopParty();
            }
            else if (o.partyKind == Online.PartyDrift)
            {
                float left = Mathf.Max(0f, o.partyDur - o.partyT);
                Box(new Rect(bx, by, bw, 50 * S), new Color(0, 0, 0, 0.55f));
                Shadow(new Rect(bx, by, bw, 50 * S), "DRİFT KAPIŞMASI  •  " + Race.Fmt(left) + "  •  Puanın: " + Mathf.RoundToInt(o.myDrift), St(sCenter, 22), new Color(1f, 0.7f, 0.3f));
                if (o.IsHost && Btn(new Rect(W * 0.5f - 90 * S, by + 56 * S, 180 * S, 40 * S), "DURDUR", St(sBtn, 14))) o.StopParty();
            }
            if (o.partyResultT > 0f && o.partyResults.Count > 0)
            {
                float w = 400 * S, x = W * 0.5f - w / 2f, y = 110 * S;
                Box(new Rect(x - 8 * S, y - 6 * S, w + 16 * S, (o.partyResults.Count + 1) * 32 * S + 12 * S), new Color(0, 0, 0, 0.6f));
                Shadow(new Rect(x, y, w, 30 * S), o.partyResultTitle, St(sLeft, 19), new Color(1f, 0.85f, 0.25f)); y += 32 * S;
                for (int i = 0; i < o.partyResults.Count; i++)
                {
                    Shadow(new Rect(x, y, w, 30 * S), (i + 1) + ". " + o.partyResults[i].Key, St(sLeft, 18, -1, (int)FontStyle.Bold, 0), Color.white);
                    Shadow(new Rect(x, y, w, 30 * S), Mathf.RoundToInt(o.partyResults[i].Value).ToString(), St(sLeft, 18, (int)TextAnchor.MiddleRight, (int)FontStyle.Normal, 0), Color.white);
                    y += 32 * S;
                }
            }
        }

        // ---------------------------------------------------------------- pist yarisi
        Rect RaceBtnRect { get { return new Rect(W * 0.5f - 230 * S, 100 * S, 460 * S, 58 * S); } }

        void RaceWidgets(Game g)
        {
            Race rc = Race.I;
            if (rc == null) return;
            if (rc.Active)
            {
                if (Btn(new Rect(W * 0.5f - 105 * S, 96 * S, 210 * S, 44 * S), "YARIŞTAN ÇIK", St(sBtn, 15))) rc.Stop("Yarıştan çıktın.");
                return;
            }
            if (rc.state == 3 || !g.inCar || g.car == null) return;
            if (Online.InRoom && Online.I.PartyActive) return;
            bool ring = Race.NearStart(g.car.transform.position), mtn = Race.NearMtnStart(g.car.transform.position);
            if (!ring && !mtn) return;
            int course = mtn ? Race.CourseMountain : Race.CourseRing;
            if (Online.InRoom)
            {
                if (Online.I.IsHost && Btn(RaceBtnRect, (mtn ? "ONLINE DAĞ YARIŞI  (" : "ONLINE YARIŞ BAŞLAT  (") + (Online.I.remotes.Count + 1) + " kişi)", St(sBtn, 19))) Online.I.StartRace(course);
            }
            else if (Btn(RaceBtnRect, mtn ? "DAĞ YARIŞI BAŞLAT  (zirveden geçiş)" : "PİST YARIŞI BAŞLAT  (" + Race.Laps + " tur)", St(sBtn, 20))) rc.Begin(false, 0, course);
        }

        void RaceOverlay(Game g)
        {
            Race rc = Race.I;
            if (rc == null) return;
            bool nearAny = g.inCar && g.car != null && (Race.NearStart(g.car.transform.position) || Race.NearMtnStart(g.car.transform.position));
            if (rc.state == 0 && Online.InRoom && !Online.I.IsHost && nearAny)
                Shadow(new Rect(0, 104 * S, W, 40 * S), "Oda sahibi yarışı başlatınca hepiniz başlangıçta dizileceksiniz.", St(sCenter, 18), new Color(1f, 0.85f, 0.3f));
            if (rc.state == 0 && !Online.InRoom && g.inCar && g.car != null)
            {
                float bst = Race.NearMtnStart(g.car.transform.position) ? Race.MtnBest : (Race.NearStart(g.car.transform.position) ? Race.Best : 0f);
                if (bst > 0f) Shadow(new Rect(0, 160 * S, W, 30 * S), "Rekorun: " + Race.Fmt(bst), St(sCenter, 17), Color.white);
            }
            if (rc.state == 0) return;
            if (rc.Active)
            {
                string l = (rc.LapCount > 1 ? "TUR " + Mathf.Min(rc.lap + 1, rc.LapCount) + "/" + rc.LapCount + "   •   " : rc.CourseName.ToUpperInvariant() + "   •   ") + "NOKTA " + (rc.cp + 1) + "/" + rc.Cps.Count + "   •   " + Race.Fmt(rc.raceT);
                Box(new Rect(W * 0.5f - 300 * S, 40 * S, 600 * S, 50 * S), new Color(0, 0, 0, 0.5f));
                Shadow(new Rect(W * 0.5f - 300 * S, 40 * S, 600 * S, 50 * S), l, St(sCenter, 24), new Color(1f, 0.9f, 0.3f));
            }
            if (rc.results.Count > 0 && (rc.state == 3 || rc.online))
            {
                float w = 380 * S, x = W * 0.5f - w / 2f, y = rc.Active ? 150 * S : 100 * S;
                Box(new Rect(x - 8 * S, y - 6 * S, w + 16 * S, (rc.results.Count + 1) * 32 * S + 12 * S), new Color(0, 0, 0, 0.55f));
                Shadow(new Rect(x, y, w, 30 * S), "SONUÇLAR", St(sLeft, 20), new Color(1f, 0.85f, 0.25f)); y += 32 * S;
                for (int i = 0; i < rc.results.Count; i++)
                {
                    Shadow(new Rect(x, y, w, 30 * S), (i + 1) + ". " + rc.results[i].Key, St(sLeft, 18, -1, (int)FontStyle.Bold, 0), Color.white);
                    Shadow(new Rect(x, y, w, 30 * S), Race.Fmt(rc.results[i].Value), St(sLeft, 18, (int)TextAnchor.MiddleRight, (int)FontStyle.Normal, 0), Color.white);
                    y += 32 * S;
                }
            }
        }

        void ChatWidgets()
        {
            Online o = Online.I;
            // SOHBET dugmesi + ust tarafta yazma cubugu (klavye alttan acilir)
            chatBtnRect = new Rect(miniRect.x, miniRect.yMax + 8 * S, 150 * S, 40 * S);
            chatBarRect = new Rect(W * 0.5f - 380 * S, 40 * S, 760 * S, 54 * S);
            if (!chatOpen) { if (Btn(chatBtnRect, Pc ? "SOHBET (ENTER)" : "SOHBET", St(sBtn, Pc ? 14 : 16))) { chatOpen = true; chatText = ""; } }
            else
            {
                Box(chatBarRect, new Color(0, 0, 0, 0.55f));
                GUIStyle tf = new GUIStyle(GUI.skin.textField) { fontSize = (int)(22 * S), alignment = TextAnchor.MiddleLeft };
                bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
                GUI.SetNextControlName("sohbet");
                chatText = GUI.TextField(new Rect(chatBarRect.x + 6 * S, chatBarRect.y + 5 * S, chatBarRect.width - 250 * S, 44 * S), chatText ?? "", 120, tf);
                if (Pc && Time.frameCount <= sohbetKare + 2) { enter = false; GUI.FocusControl("sohbet"); }   // ENTER ile acildi: ayni basis gondermesin
                if (Btn(new Rect(chatBarRect.xMax - 238 * S, chatBarRect.y + 5 * S, 150 * S, 44 * S), "GÖNDER", St(sBtn, 17)) || enter) { SendChat(o); if (enter && Pc) SohbetKapat(); }
                if (Btn(new Rect(chatBarRect.xMax - 82 * S, chatBarRect.y + 5 * S, 76 * S, 44 * S), "X", St(sBtn, 18))) { chatOpen = false; GUI.FocusControl(null); }
            }
        }

        void OnlineOverlay(Game g)
        {
            if (Account.I != null && Account.I.OfflineMode && !TourBot.Active)
                Shadow(new Rect(W * 0.5f - 330 * S, 4 * S, 660 * S, 26 * S), Account.I.outdated ? "YENİ SÜRÜM ÇIKTI • online ve bulut için güncelle • şimdilik çevrimdışı" : "BULUT BAKIMDA • yerel kayıt • oyunu silme, açılınca otomatik kaydolacak", St(sCenter, 15), new Color(1f, 0.75f, 0.35f));
            Online o = Online.I;
            if (o == null || !Online.InRoom) return;
            // ust orta: oda bilgisi
            string line = !o.Connected ? "ONLINE  •  " + o.roomCode + "  •  oda sahibine bağlanılıyor..." : "ONLINE  •  " + o.roomCode + "  •  " + (o.remotes.Count + 1) + " oyuncu  •  " + (OnlineQuota.Unlimited ? "sınırsız" : OnlineQuota.WaitText((long)OnlineQuota.Remaining));
            Shadow(new Rect(W * 0.5f - 300 * S, 6 * S, 600 * S, 28 * S), line, St(sCenter, 17), new Color(1f, 0.6f, 0.75f));
            // sohbet gecmisi (haritanin altinda); yazarken son 12 mesaj hep gorunur
            int shown = chatOpen ? 12 : 6;
            int c0 = Mathf.Max(0, o.chat.Count - shown);
            float cy = chatBtnRect.yMax + 8 * S;
            if (chatOpen && o.chat.Count > 0) Box(new Rect(miniRect.x - 6 * S, cy - 4 * S, 640 * S, (o.chat.Count - c0) * 26 * S + 8 * S), new Color(0, 0, 0, 0.35f));
            for (int i = c0; i < o.chat.Count; i++)
            {
                System.Collections.Generic.KeyValuePair<float, string> c = o.chat[i];
                float al = chatOpen ? 1f : Mathf.Clamp01((14f - (Time.unscaledTime - c.Key)) * 0.8f);
                if (al <= 0f) continue;
                Shadow(new Rect(miniRect.x, cy, 630 * S, 26 * S), c.Value, St(sLeft, 17, -1, (int)FontStyle.Bold, 0), new Color(1, 1, 1, al));
                cy += 26 * S;
            }
            // isim etiketleri
            Camera cam = g.cam;
            if (cam == null) return;
            foreach (RemotePlayer r in o.remotes.Values)
            {
                if (!r.placed) continue;
                Vector3 wp = o.TagPos(r);
                Vector3 sp = cam.WorldToScreenPoint(wp);
                float d = Vector3.Distance(cam.transform.position, wp);
                if (sp.z <= 0f || d > 220f) continue;
                float sz = Mathf.Lerp(20f, 14f, d / 220f);
                string nm = (r.founder ? "★ " : "") + r.name;
                Shadow(new Rect(sp.x - 200 * S, H - sp.y - 16 * S, 400 * S, 30 * S), nm, St(sCenter, sz), r.founder ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.95f, 0.95f));
            }
        }

        void FounderPage(float x, float y, float w, Rect a)
        {
            Account ac = Account.I;
            if (ac == null || !ac.IsFounder) return;
            string[] labels = { "+$100.000 PARA", "+$1.000.000 PARA", "TÜM GÖREVLERİ BİTİR", "ARANMAYI SİL", "TÜM ARABALAR BENİM", "CAN + ZIRH + SİLAH", "GÖREVLERİ SIFIRLA" };
            Shadow(new Rect(x, y, w * 0.66f, 30 * S), "Kurucu ID: " + ac.playerId, St(sLeft, 15, -1, (int)FontStyle.Normal), new Color(1f, 0.85f, 0.3f));
            if (Btn(new Rect(x + w * 0.68f, y - 4 * S, w * 0.32f, 38 * S), "ID KOPYALA", St(sBtn, 14))) { GUIUtility.systemCopyBuffer = ac.playerId; Msg("Kurucu ID kopyalandı."); }
            y += 42 * S;
            float bh = Mathf.Min(62 * S, (a.yMax - y - 150 * S) / labels.Length - 8 * S);
            for (int i = 0; i < labels.Length; i++)
            {
                if (Btn(new Rect(x, y, w, bh), labels[i], St(sBtn, 20))) Msg(ac.FounderAction(i));
                y += bh + 8 * S;
            }
        }

        void TaxiFade(Game g)
        {
            float u = g.rideDur > 0f ? Mathf.Clamp01(g.rideT / g.rideDur) : 1f;
            float a = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f);
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, a));
            Shadow(new Rect(0, H * 0.4f, W, 80 * S), g.rideTitle, St(sBig, 48), new Color(1f, 0.85f, 0.2f, a));
            Shadow(new Rect(0, H * 0.4f + 80 * S, W, 50 * S), "Hedef: " + g.rideName, sCenter, new Color(1, 1, 1, a));
        }

        // ---------------------------------------------------------------- menuler
        static readonly string[] qNames = { "DÜŞÜK", "ORTA", "YÜKSEK", "ULTRA" };
        static readonly string[] qDesc =
        {
            "Sade araba modelleri, 512 doku, gölge yok. En akıcı.",
            "Yakında tam model, 1K doku, sert gölge.",
            "Tam model, 2K doku, parlak boya ve yansıma, yumuşak gölge.",
            "En detaylı model, 4K doku, en keskin yansıma, 4x kenar yumuşatma.",
        };
        public static int menuPage;   // 0 ana, 1 ayarlar, 2 yapimcilar
        public static int setTab;

        void Menu(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.75f));
            if (menuPage == 1) { SettingsPage(g); return; }
            if (menuPage == 2) { CreditsPage(); return; }
            Shadow(new Rect(0, 26 * S, W, 90 * S), "CEYO CITY", St(sBig, 62), new Color(1f, 0.82f, 0.2f));
            float bw = 440 * S, bh = 64 * S, x = W * 0.5f - bw / 2, y = 124 * S;
            if (Btn(new Rect(x, y, bw, bh), "DEVAM ET", sBtn)) g.Pause(false);
            y += bh + 14 * S;
            if (Btn(new Rect(x, y, bw, bh), "HARİTA", sBtn)) g.SetState(GameState.Map);
            y += bh + 14 * S;
            if (Btn(new Rect(x, y, bw, bh), "AYARLAR", sBtn)) { menuPage = 1; }
            y += bh + 14 * S;
            if (Btn(new Rect(x, y, bw * 0.49f, bh), "YENİDEN DOĞ", St(sBtn, 22))) { g.Pause(false); g.Respawn(g.city.hospitalSpawn, ""); }
            if (Btn(new Rect(x + bw * 0.51f, y, bw * 0.49f, bh), "ANA MENÜ", St(sBtn, 22))) g.ToTitle();
            y += bh + 22 * S;
            Story st = Story.I;
            string prog = st != null ? (st.progress >= Story.Count ? Loc.T("Hikâye: TAMAMLANDI") : Loc.T("Hikâye: ") + st.progress + "/" + Story.Count) : "";
            Shadow(new Rect(0, y, W, 40 * S), prog + "     " + Loc.T("Para: ") + Util.Money(g.money) + "     " + Loc.T("Görev: ") + g.missionsDone, sCenter, Color.white);
            Shadow(new Rect(0, H - 40 * S, W, 30 * S), "© 2026 ceyo0134 • Tüm hakları saklıdır", St(sCenter, 14, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.5f));
        }

        // telefon sayfa numarasi -> ana menude ayni sayfa (hesap 3, online 4, oda kur 5)
        void Go(int phonePg)
        {
            Game g = Game.I;
            if (g != null && g.state == GameState.Title) menuPage = phonePg == 4 ? 3 : (phonePg == 6 ? 4 : 5);
            else phonePage = phonePg;
            scrollP = Vector2.zero;
        }

        void TitlePanel(Game g, string title)
        {
            Rect p = new Rect(50 * S, 24 * S, Mathf.Min(700 * S, W * 0.48f), H - 48 * S);
            Box(p, new Color(0.04f, 0.09f, 0.1f, 0.95f));
            Shadow(new Rect(p.x + 24 * S, p.y + 14 * S, p.width, 40 * S), title, St(sLeft, 30), new Color(0.45f, 1f, 0.65f));
            Rect a = new Rect(p.x + 24 * S, p.y + 64 * S, p.width - 48 * S, p.height - 64 * S - 20 * S);
            if (menuPage == 3) AccountPage(a.x, a.y, a.width, a);
            else if (menuPage == 4) OnlinePage(a.x, a.y, a.width, a);
            else if (menuPage == 8) { if (phonePage == 17) ConvPage(g, a.x, a.y, a.width, a); else { phonePage = 11; FriendsPage(g, a.x, a.y, a.width, a); } }
            else CreateRoomPage(a.x, a.y, a.width, a);
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(a.x, a.yMax - 120 * S, a.width, 40 * S), shopMsg, St(sCenter, 19), new Color(1f, 0.85f, 0.3f));
            float by = a.yMax - 60 * S;
            if (Btn(new Rect(a.x, by, a.width * 0.48f, 58 * S), "GERİ", sBtn)) { if (menuPage == 8 && phonePage == 17) phonePage = 11; else menuPage = menuPage == 5 ? 4 : 0; scrollP = Vector2.zero; }
        }

        // ana menudeki Discord dugmesi (bos ise dugme gorunmez)
        public const string DiscordUrl = "https://discord.gg/u8y9trJrpX";
        bool foreignPopup;
        int seenRefresh;

        /// <summary>Hesap yuklenince oyun yenilenirken kisa kararma + yazi.</summary>
        void RefreshOverlay(Game g)
        {
            if (g.refreshT <= 0f) return;
            if (Event.current.type == EventType.Repaint) g.refreshT -= Time.unscaledDeltaTime * 0.5f;
            float a = Mathf.Clamp01(g.refreshT < 0.4f ? g.refreshT / 0.4f : 1f);
            Box(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.04f, a));
            Shadow(new Rect(0, H * 0.5f - 40 * S, W, 50 * S), "HESAP YÜKLENİYOR...", St(sBig, 40, (int)TextAnchor.MiddleCenter), new Color(1f, 0.8f, 0.18f, a));
            Shadow(new Rect(0, H * 0.5f + 14 * S, W, 34 * S), "Paran, arabaların ve modifiyelerin buluttan geliyor", St(sLeft, 20, (int)TextAnchor.MiddleCenter, (int)FontStyle.Normal), new Color(1f, 1f, 1f, a * 0.85f));
        }
        void ForeignSavePopup(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.8f));
            Rect p = new Rect(W * 0.5f - 520 * S, H * 0.5f - 250 * S, 1040 * S, 500 * S);
            Box(p, new Color(0.12f, 0.05f, 0.05f, 0.97f));
            Shadow(new Rect(p.x, p.y + 24 * S, p.width, 70 * S), "HAZIR SAVE OLMAZ ÇAKAL!", St(sBig, 52), new Color(1f, 0.75f, 0.2f));
            Shadow(new Rect(p.x, p.y + 92 * S, p.width, 40 * S), "Nice try, buddy! No ready-made saves here.", St(sCenter, 26), new Color(1f, 0.9f, 0.6f));
            Shadow(new Rect(p.x + 40 * S, p.y + 150 * S, p.width - 80 * S, 150 * S),
                "Bu kayıt bu telefona ait değil. Başkasının save'ini atmak yok; sıfırdan başlıyorsun, emeğinle kazan!\nThis save doesn't belong to this phone. Copying someone else's save won't work — start fresh and earn it!",
                St(sCenter, 20, -1, (int)FontStyle.Normal, 1), Color.white);
            if (Btn(new Rect(p.center.x - 300 * S, p.yMax - 110 * S, 600 * S, 80 * S), "TAMAM, SIFIRDAN BAŞLA / OK, START FRESH", St(sBtn, 22)))
            {
                foreignPopup = false;
                menuPage = 0;
                g.RejectForeignSave();
            }
        }

        void TitleMenu(Game g)
        {
            if (foreignPopup) { ForeignSavePopup(g); return; }
            Box(new Rect(0, 0, W * 0.5f, H), new Color(0, 0, 0, 0.55f));
            Box(new Rect(W * 0.5f, 0, W * 0.12f, H), new Color(0, 0, 0, 0.25f));
            Account acc0 = Account.I;
            bool needLogin = !TourBot.Active && (acc0 == null || !(acc0.Ready || acc0.OfflineMode));
            if (acc0 != null && acc0.OfflineMode && !TourBot.Active)
            {
                bool od = acc0.outdated;
                Box(new Rect(W * 0.5f, 0, W * 0.5f, 150 * S), new Color(0.35f, 0.08f, 0.05f, 0.85f));
                Shadow(new Rect(W * 0.5f + 20 * S, 8 * S, W * 0.5f - 40 * S, 36 * S), od ? "YENİ SÜRÜM ÇIKTI! (" + acc0.latestVersion + ")" : "BULUT SİSTEMLERİ BAKIMDA", St(sLeft, 24), new Color(1f, 0.75f, 0.3f));
                Shadow(new Rect(W * 0.5f + 20 * S, 44 * S, W * 0.5f - 40 * S, 104 * S), od ? Account.OutdatedText : Account.DownText, St(sLeft, 17, -1, (int)FontStyle.Normal, 1), Color.white);
            }
            if (needLogin && menuPage != 1 && menuPage != 2) menuPage = 3;     // hesap zorunlu
            if (g.refreshCount != seenRefresh) { seenRefresh = g.refreshCount; if (menuPage == 3 && !needLogin) { menuPage = 0; scrollP = Vector2.zero; } }   // giris bitti: ana menu
            if (Online.InRoom && !needLogin) { menuPage = 0; g.StartPlay(); return; }     // ana menuden odaya girildi: oyuna gec
            if (menuPage == 1) { SettingsPage(g); return; }
            if (menuPage == 2) { CreditsPage(); return; }
            if (menuPage == 3)
            {
                TitlePanel(g, needLogin ? "GİRİŞ ZORUNLU" : "HESAP");
                if (needLogin)
                {
                    Rect nr = new Rect(W * 0.52f, 60 * S, W * 0.44f, 260 * S);
                    Shadow(new Rect(nr.x, nr.y, nr.width, 110 * S), "CEYO CITY", St(sBig, 70, (int)TextAnchor.MiddleLeft), new Color(1f, 0.8f, 0.18f));
                    Shadow(new Rect(nr.x, nr.y + 110 * S, nr.width, 150 * S), "Oynamak için hesap gerekli.\nParan, arabaların, modifiyelerin ve garajların hesabına (buluta) kaydedilir; telefon değişse de kaybolmaz.", St(sLeft, 21, -1, (int)FontStyle.Normal, 1), Color.white);
                    if (acc0 != null && acc0.signedIn && !acc0.synced && !acc0.syncing && !acc0.needName)
                    {
                        Shadow(new Rect(nr.x, nr.y + 270 * S, nr.width, 40 * S), "Hesabın yüklenemedi. İnternetini kontrol et.", St(sLeft, 20), new Color(1f, 0.6f, 0.4f));
                        if (Btn(new Rect(nr.x, nr.y + 316 * S, 360 * S, 62 * S), "TEKRAR DENE", sBtn)) acc0.RetrySync();
                    }
                    else if (acc0 != null && acc0.syncing) Shadow(new Rect(nr.x, nr.y + 270 * S, nr.width, 40 * S), "Hesap yükleniyor...", St(sLeft, 20), new Color(0.6f, 1f, 0.7f));
                }
                return;
            }
            if (menuPage == 4) { TitlePanel(g, "ONLINE"); return; }
            if (menuPage == 6) { LevelSelect(g); return; }
            if (menuPage == 7) { TitleGarage(g); return; }
            if (menuPage == 8) { TitlePanel(g, "ARKADAŞLAR"); return; }
            if (menuPage == 9) { HarMenu(g); return; }
            if (menuPage == 5) { TitlePanel(g, "ODA KUR"); return; }
            NfsMenu(g);
        }

        void CreditsPage()
        {
            Rect p = new Rect(W * 0.5f - 460 * S, 40 * S, 920 * S, H - 80 * S);
            Box(p, new Color(0.05f, 0.06f, 0.08f, 0.95f));
            Shadow(new Rect(p.x, p.y + 16 * S, p.width, 60 * S), "YAPIMCILAR", St(sBig, 44), new Color(1f, 0.82f, 0.2f));
            Shadow(new Rect(p.x, p.y + 100 * S, p.width, p.height - 200 * S), "ceyo0134", St(sBig, 64), Color.white);
            if (Btn(new Rect(p.center.x - 160 * S, p.yMax - 84 * S, 320 * S, 64 * S), "GERİ", sBtn)) menuPage = 0;
        }

        void SettingRow(Rect a, ref float y, string label, string value, System.Action minus, System.Action plus)
        {
            float rh = 58 * S;
            Box(new Rect(a.x, y, a.width, rh - 6 * S), new Color(1, 1, 1, 0.05f));
            Shadow(new Rect(a.x + 16 * S, y, a.width * 0.45f, rh - 6 * S), label, St(sLeft, 21, (int)TextAnchor.MiddleLeft), Color.white);
            Shadow(new Rect(a.x + a.width * 0.45f, y, a.width * 0.2f, rh - 6 * S), value, St(sCenter, 21), new Color(1f, 0.85f, 0.3f));
            if (minus != null && Btn(new Rect(a.xMax - 230 * S, y + 4 * S, 105 * S, rh - 14 * S), "−", sBtn)) { minus(); Ayarlar.Save(); }
            if (plus != null && Btn(new Rect(a.xMax - 115 * S, y + 4 * S, 105 * S, rh - 14 * S), "+", sBtn)) { plus(); Ayarlar.Save(); }
            y += rh;
        }

        void ToggleRow(Rect a, ref float y, string label, bool on, System.Action flip)
        {
            float rh = 58 * S;
            Box(new Rect(a.x, y, a.width, rh - 6 * S), new Color(1, 1, 1, 0.05f));
            Shadow(new Rect(a.x + 16 * S, y, a.width * 0.6f, rh - 6 * S), label, St(sLeft, 21, (int)TextAnchor.MiddleLeft), Color.white);
            if (Btn(new Rect(a.xMax - 230 * S, y + 4 * S, 220 * S, rh - 14 * S), on ? "AÇIK" : "KAPALI", St(sBtn, 21))) { flip(); Ayarlar.Save(); }
            y += rh;
        }

        static readonly string[] cbNames = { "KAPALI", "KIRMIZI-YEŞİL", "MAVİ-SARI" };
        static readonly string[] tsNames = { "NORMAL", "BÜYÜK", "ÇOK BÜYÜK" };
        static readonly string[] slowNames = { "%100", "%75", "%50" };
        Vector2 accScroll;

        /// <summary>Erisilebilirlik ayarlari: iki sutun, kaydirilabilir.</summary>
        void AccessPage(Rect a)
        {
            float colW = (a.width - 20 * S) / 2f;
            float rows = 9;
            Rect view = new Rect(0, 0, a.width - 24 * S, rows * 58 * S + 80 * S);
            accScroll = GUI.BeginScrollView(a, accScroll, view);
            Rect c1 = new Rect(0, 0, colW, view.height), c2 = new Rect(colW + 20 * S, 0, colW - 24 * S, view.height);
            float y = 0;
            ToggleRow(c1, ref y, "Epilepsi güvenli modu", Ayarlar.epi, () => Ayarlar.epi = !Ayarlar.epi);
            SettingRow(c1, ref y, "Renk körlüğü", cbNames[Ayarlar.colorBlind], () => Ayarlar.colorBlind = (Ayarlar.colorBlind + 2) % 3, () => Ayarlar.colorBlind = (Ayarlar.colorBlind + 1) % 3);
            SettingRow(c1, ref y, "Yazı boyutu", tsNames[Ayarlar.textSize], () => Ayarlar.textSize = Mathf.Max(0, Ayarlar.textSize - 1), () => Ayarlar.textSize = Mathf.Min(2, Ayarlar.textSize + 1));
            ToggleRow(c1, ref y, "Yüksek kontrast", Ayarlar.contrast, () => Ayarlar.contrast = !Ayarlar.contrast);
            ToggleRow(c1, ref y, "Sesli menü", Ayarlar.reader, () => Ayarlar.reader = !Ayarlar.reader);
            ToggleRow(c1, ref y, "Ses göstergeleri", Ayarlar.soundInd, () => Ayarlar.soundInd = !Ayarlar.soundInd);
            ToggleRow(c1, ref y, "Altyazı", Ayarlar.subs, () => Ayarlar.subs = !Ayarlar.subs);
            ToggleRow(c1, ref y, "Titreşim", Ayarlar.vibrate, () => Ayarlar.vibrate = !Ayarlar.vibrate);
            ToggleRow(c1, ref y, "Mono ses", Ayarlar.mono, () => Ayarlar.mono = !Ayarlar.mono);
            y = 0;
            ToggleRow(c2, ref y, "Tek el modu", Ayarlar.oneHand, () => Ayarlar.oneHand = !Ayarlar.oneHand);
            SettingRow(c2, ref y, "Düğme boyutu", "%" + Mathf.RoundToInt(Ayarlar.btnScale * 100f), () => Ayarlar.btnScale -= 0.1f, () => Ayarlar.btnScale += 0.1f);
            ToggleRow(c2, ref y, "Otomatik gaz", Ayarlar.autoGas, () => Ayarlar.autoGas = !Ayarlar.autoGas);
            ToggleRow(c2, ref y, "Nitro: dokun aç/kapat", Ayarlar.nitroToggle, () => Ayarlar.nitroToggle = !Ayarlar.nitroToggle);
            ToggleRow(c2, ref y, "Sürüş yardımı", Ayarlar.assist, () => Ayarlar.assist = !Ayarlar.assist);
            ToggleRow(c2, ref y, "Hareketi azalt", Ayarlar.reduceMotion, () => Ayarlar.reduceMotion = !Ayarlar.reduceMotion);
            SettingRow(c2, ref y, "Yavaş mod (offline)", slowNames[Ayarlar.slow], () => Ayarlar.slow = Mathf.Max(0, Ayarlar.slow - 1), () => Ayarlar.slow = Mathf.Min(2, Ayarlar.slow + 1));
            ToggleRow(c2, ref y, "Canım gitmesin (offline)", Ayarlar.godHealth, () => Ayarlar.godHealth = !Ayarlar.godHealth);
            ToggleRow(c2, ref y, "Araba bozulmasın (offline)", Ayarlar.godCar, () => Ayarlar.godCar = !Ayarlar.godCar);
            if (Btn(new Rect(c2.x, y + 6 * S, c2.width, 56 * S), "DÜĞMELERİ DÜZENLE", St(sBtn, 21))) Erisim.editing = true;
            GUI.EndScrollView();
        }

        string bugText = "";

        /// <summary>BETA ozellikler: sadece offline. Hata bildirimi kurucuya gider.</summary>
        void BetaPage(Rect a)
        {
            float y = a.y;
            Shadow(new Rect(a.x, y, a.width, 50 * S), "Bu özellikler deneme aşamasında: bozuk olabilir! Online odada da çalışır; bazıları (römork, ragdoll) sadece senin ekranında görünür.", St(sLeft, 17, -1, (int)FontStyle.Normal, 1), new Color(1f, 0.75f, 0.35f));
            y += 56 * S;
            ToggleRow(a, ref y, "Kokpit kamerası", PlayerPrefs.GetInt("beta_kokpit", 0) == 1, () => Beta.Toggle("beta_kokpit"));
            ToggleRow(a, ref y, "Ragdoll (sert kazada fırlama)", PlayerPrefs.GetInt("beta_ragdoll", 0) == 1, () => Beta.Toggle("beta_ragdoll"));
            ToggleRow(a, ref y, "Su fiziği (denize girebilme)", PlayerPrefs.GetInt("beta_su", 0) == 1, () => Beta.Toggle("beta_su"));
            ToggleRow(a, ref y, "Römork", PlayerPrefs.GetInt("beta_romork", 0) == 1, () => Beta.Toggle("beta_romork"));
            ToggleRow(a, ref y, "Ceyo Fiziği (yeni sürüş modeli)", PlayerPrefs.GetInt("beta_ceyofizik", 0) == 1, () => Beta.Toggle("beta_ceyofizik"));
            y += 6 * S;
            bugText = GUI.TextField(new Rect(a.x, y, a.width - 250 * S, 52 * S), bugText ?? "", 300, new GUIStyle(GUI.skin.textField) { fontSize = (int)(18 * S), alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(a.xMax - 240 * S, y, 240 * S, 52 * S), "HATA BİLDİR", St(sBtn, 18)) && Kurucu.I != null)
            {
                Kurucu.I.Write("[BETA HATA] " + bugText);
                bugText = "";
            }
            y += 58 * S;
            if (Kurucu.I != null && !string.IsNullOrEmpty(Kurucu.I.status)) Shadow(new Rect(a.x, y, a.width, 30 * S), Kurucu.I.status, St(sLeft, 16, -1, (int)FontStyle.Normal), new Color(1f, 0.85f, 0.35f));
        }

        void SettingsPage(Game g)
        {
            Rect p = new Rect(W * 0.5f - 520 * S, 24 * S, 1040 * S, H - 48 * S);
            Box(p, new Color(0.05f, 0.06f, 0.08f, 0.96f));
            Shadow(new Rect(p.x + 24 * S, p.y + 10 * S, 400 * S, 50 * S), "AYARLAR", St(sLeft, 34), new Color(1f, 0.82f, 0.2f));
            string[] tabs = { "GRAFİK", "KAMERA", "SES & DİL", "ERİŞİM", "BETA" };
            float tw = 128 * S;
            for (int i = 0; i < 5; i++)
            {
                Rect tr = new Rect(p.xMax - (5 - i) * (tw + 8 * S) - 16 * S, p.y + 12 * S, tw, 52 * S);
                if (i == setTab) Box(new Rect(tr.x - 3 * S, tr.y - 3 * S, tr.width + 6 * S, tr.height + 6 * S), new Color(1f, 0.82f, 0.2f, 0.9f));
                if (Btn(tr, tabs[i], St(sBtn, 20))) setTab = i;
            }
            Rect a = new Rect(p.x + 24 * S, p.y + 80 * S, p.width - 48 * S, p.height - 170 * S);
            float y = a.y;
            if (setTab == 0)
            {
                Shadow(new Rect(a.x, y, a.width, 34 * S), "Grafik kalitesi", St(sLeft, 22), Color.white);
                y += 38 * S;
                float qw = (a.width - 30 * S) / 4f;
                for (int i = 0; i < 4; i++)
                {
                    Rect qr = new Rect(a.x + i * (qw + 10 * S), y, qw, 62 * S);
                    if (i == quality) Box(new Rect(qr.x - 3 * S, qr.y - 3 * S, qr.width + 6 * S, qr.height + 6 * S), new Color(1f, 0.82f, 0.2f, 0.9f));
                    if (Btn(qr, qNames[i], St(sBtn, 22)) && quality != i)
                    {
                        quality = i;
                        PlayerPrefs.SetInt("kalite2", quality); PlayerPrefs.DeleteKey("cozK" + quality);
                        g.ApplyQuality(quality);
                    }
                }
                y += 70 * S;
                Shadow(new Rect(a.x, y, a.width, 34 * S), qDesc[quality], St(sLeft, 19, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.75f));
                y += 46 * S;
                int fps = PlayerPrefs.GetInt("fps", 90);
                SettingRow(a, ref y, "FPS sınırı", fps.ToString(), () => g.ApplyFps(fps == 120 ? 90 : 60), () => g.ApplyFps(fps == 60 ? 90 : 120));
                if (Btn(new Rect(a.x, y + 4 * S, 420 * S, 56 * S), "PERFORMANS TEŞHİSİ", St(sBtn, 21))) Teshis.Begin();
                y += 66 * S;
                ToggleRow(a, ref y, "FPS sayacı", showFps, () => { showFps = !showFps; PlayerPrefs.SetInt("fpsgoster", showFps ? 1 : 0); });
                ToggleRow(a, ref y, "Drift dumanı", Ayarlar.smoke, () => Ayarlar.smoke = !Ayarlar.smoke);
                ToggleRow(a, ref y, "Hep gündüz", Ayarlar.alwaysDay, () => Ayarlar.alwaysDay = !Ayarlar.alwaysDay);
                SettingRow(a, ref y, "Gösterge teması", Ayarlar.GaugeNames[Ayarlar.gauge], () => Ayarlar.gauge--, () => Ayarlar.gauge++);
            }
            else if (setTab == 1)
            {
                SettingRow(a, ref y, "Kamera uzaklığı", Ayarlar.camDist.ToString("0.0") + "x", () => Ayarlar.camDist -= 0.1f, () => Ayarlar.camDist += 0.1f);
                SettingRow(a, ref y, "Kamera yüksekliği", Ayarlar.camHeight.ToString("0.0") + " m", () => Ayarlar.camHeight -= 0.25f, () => Ayarlar.camHeight += 0.25f);
                SettingRow(a, ref y, "Görüş açısı (FOV)", Mathf.RoundToInt(Ayarlar.fov) + "°", () => Ayarlar.fov -= 5f, () => Ayarlar.fov += 5f);
                SettingRow(a, ref y, "Dokunma hassasiyeti", Ayarlar.sens.ToString("0.0"), () => Ayarlar.sens -= 0.1f, () => Ayarlar.sens += 0.1f);
                ToggleRow(a, ref y, "Kamera kendiliğinden arkaya dönsün", Ayarlar.autoCenter, () => Ayarlar.autoCenter = !Ayarlar.autoCenter);
                ToggleRow(a, ref y, "Hızlanınca görüş açısı genişlesin", Ayarlar.speedFov, () => Ayarlar.speedFov = !Ayarlar.speedFov);
                if (Btn(new Rect(a.x, y + 6 * S, 320 * S, 56 * S), "VARSAYILAN", St(sBtn, 21))) Ayarlar.ResetCamera();
            }
            else if (setTab == 3) AccessPage(a);
            else if (setTab == 4) BetaPage(a);
            else
            {
                SettingRow(a, ref y, "Ses düzeyi", "%" + Mathf.RoundToInt(Ayarlar.volume * 100f), () => Ayarlar.volume -= 0.1f, () => Ayarlar.volume += 0.1f);
                ToggleRow(a, ref y, "Müzik (menü, oyun, yarış)", Muzik.on, () => { Muzik.on = !Muzik.on; Muzik.Save(); });
                SettingRow(a, ref y, "Müzik düzeyi", "%" + Mathf.RoundToInt(Muzik.level * 100f), () => { Muzik.level = Mathf.Clamp01(Muzik.level - 0.1f); Muzik.Save(); }, () => { Muzik.level = Mathf.Clamp01(Muzik.level + 0.1f); Muzik.Save(); });
                y += 12 * S;
                Shadow(new Rect(a.x, y, a.width, 34 * S), "Dil / Language", St(sLeft, 22), Color.white);
                y += 40 * S;
                float lw = (a.width - 10 * S) / 2f;
                Rect l1 = new Rect(a.x, y, lw, 64 * S), l2 = new Rect(a.x + lw + 10 * S, y, lw, 64 * S);
                Box(new Rect((Ayarlar.en ? l2 : l1).x - 3 * S, y - 3 * S, lw + 6 * S, 70 * S), new Color(1f, 0.82f, 0.2f, 0.9f));
                if (GUI.Button(l1, "TÜRKÇE", sBtn)) { Ayarlar.en = false; Ayarlar.Save(); }
                if (GUI.Button(l2, "ENGLISH", sBtn)) { Ayarlar.en = true; Ayarlar.Save(); }
            }
            if (Btn(new Rect(p.center.x - 170 * S, p.yMax - 80 * S, 340 * S, 64 * S), "GERİ", sBtn)) menuPage = 0;
        }
    }
}
