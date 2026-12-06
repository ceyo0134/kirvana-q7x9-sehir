using UnityEngine;

namespace Kirvana
{
    /// <summary>Dokunmatik kontroller ve tum ekran arayuzu (HUD, harita, dukkan, menu, diyalog).</summary>
    [DefaultExecutionOrder(-100)]
    public class Hud : MonoBehaviour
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
        Vector3 bGas, bBrake, bHand, bHorn, bNitro, bLeft, bRight, bJump, bPunch, bFire, bSprint, bEnter, bMenu, bPhone;
        Rect miniRect;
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
            bJump = new Vector3(W - 130 * S, H - 145 * S, 72 * S);
            bPunch = new Vector3(W - 300 * S, H - 100 * S, 62 * S);
            bFire = new Vector3(W - 290 * S, H - 260 * S, 62 * S);
            bSprint = new Vector3(W - 130 * S, H - 330 * S, 52 * S);
            bEnter = new Vector3(W - 130 * S, H - 470 * S, 58 * S);
            bMenu = new Vector3(W - 55 * S, 55 * S, 38 * S);
            bPhone = new Vector3(W - 55 * S, 150 * S, 34 * S);
            miniRect = new Rect(18 * S, 18 * S, 230 * S, 230 * S);
        }

        static bool In(Vector2 p, Vector3 b) { return (p - new Vector2(b.x, b.y)).sqrMagnitude <= b.z * b.z * 1.3f; }

        bool OnButton(Vector2 p, bool car)
        {
            if (In(p, bEnter) || In(p, bMenu) || In(p, bPhone) || miniRect.Contains(p)) return true;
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
                    if (t.phase == TouchPhase.Began && playing)
                    {
                        if (In(p, bEnter)) enterTap = true;
                        else if (In(p, bMenu)) menuTap = true;
                        else if (In(p, bPhone)) phoneTap = true;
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
                            if (In(p, bNitro)) nitro = true;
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
            // klavye (bilgisayarda test)
            bool kl = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow), kr = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool ku = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow), kd = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            Vector2 km = new Vector2((kr ? 1 : 0) - (kl ? 1 : 0), (ku ? 1 : 0) - (kd ? 1 : 0));
            move = km.sqrMagnitude > 0 ? km : jm;
            if (forceWalk) move = new Vector2(0f, 1f);
            steer = (right || kr ? 1f : 0f) - (left || kl ? 1f : 0f);
            if (playing)
            {
                if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E)) enterTap = true;
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) menuTap = true;
                if (Input.GetKeyDown(KeyCode.M)) mapTap = true;
                if (Input.GetKeyDown(KeyCode.T)) phoneTap = true;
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
            if (Input.touchCount == 0 && !Application.isMobilePlatform)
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
            int fs = Mathf.Max(1, (int)(size * S));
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
            if (sLabel != null && sLabel.fontSize == (int)(24 * S)) return;
            stCache.Clear();
            sLabel = new GUIStyle(GUI.skin.label) { fontSize = (int)(24 * S), fontStyle = FontStyle.Bold };
            sLabel.normal.textColor = Color.white;
            sSmall = St(sLabel, 17);
            sBig = St(sLabel, 60, (int)TextAnchor.MiddleCenter);
            sCenter = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sLeft = new GUIStyle(sLabel) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            sMoney = St(sLabel, 34, (int)TextAnchor.UpperRight);
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = (int)(26 * S), fontStyle = FontStyle.Bold };
        }

        void Shadow(Rect r, string text, GUIStyle st, Color c)
        {
            Color old = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, c.a * 0.85f);
            GUI.Label(new Rect(r.x + 2 * S, r.y + 2 * S, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        void Box(Rect r, Color c)
        {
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
        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            Layout();
            Styles();
            Event ev = Event.current;
            if ((g.state == GameState.Playing || g.state == GameState.Cutscene || g.state == GameState.Dead || g.state == GameState.Busted || g.state == GameState.Taxi) && ev.type != EventType.Repaint) return;
            switch (g.state)
            {
                case GameState.Paused: Menu(g); return;
                case GameState.Map: BigMap(g); return;
                case GameState.Shop: ShopMenu(g); return;
                case GameState.Phone: PhoneMenu(g); return;
                case GameState.Taxi: TaxiFade(g); return;
            }
            bool car = g.inCar;
            Minimap(g);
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
            if (g.state == GameState.Cutscene) { Dialogue(); return; }
            if (g.state != GameState.Playing) return;
            Controls(g, car);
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
            Shadow(new Rect(rx, 16 * S, 360 * S, 44 * S), Util.Money(g.money), sMoney, new Color(0.45f, 0.95f, 0.45f));
            int hh = (14 + (int)(Time.time / 60f)) % 24, mm = (int)(Time.time % 60f);
            GUIStyle clock = St(sMoney, 22);
            Shadow(new Rect(rx, 58 * S, 360 * S, 30 * S), hh.ToString("00") + ":" + mm.ToString("00"), clock, Color.white);
            Bar(new Rect(W - 390 * S, 92 * S, 300 * S, 14 * S), g.health / 100f, g.health > 30 ? new Color(0.35f, 0.85f, 0.35f) : new Color(0.95f, 0.25f, 0.2f));
            float y = 110 * S;
            if (g.armor > 0f) { Bar(new Rect(W - 390 * S, y, 300 * S, 10 * S), g.armor / 100f, new Color(0.35f, 0.6f, 1f)); y += 14 * S; }
            for (int i = 0; i < 5; i++)
            {
                Rect sr = new Rect(W - 90 * S - (5 - i) * 46 * S, y + 4 * S, 40 * S, 40 * S);
                bool on = i < Wanted.I.stars;
                bool flash = on && !Wanted.I.seen && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f;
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
            int kmh = Mathf.RoundToInt(Mathf.Abs(v.ForwardSpeed) * 3.6f);
            Shadow(new Rect(W * 0.5f - 160 * S, H - 96 * S, 320 * S, 50 * S), kmh + " km/h", St(sCenter, 40), Color.white);
            Shadow(new Rect(W * 0.5f - 220 * S, H - 52 * S, 440 * S, 28 * S), v.def.name, St(sCenter, 19), new Color(1, 1, 1, 0.85f));
            Bar(new Rect(W * 0.5f - 85 * S, H - 22 * S, 80 * S, 9 * S), v.health / 1000f, new Color(0.95f, 0.6f, 0.15f));
            Bar(new Rect(W * 0.5f + 5 * S, H - 22 * S, 80 * S, 9 * S), v.nitro, new Color(0.3f, 0.6f, 1f));
            if (v.driftScore > 12f)
                Shadow(new Rect(W * 0.5f - 200 * S, H * 0.62f, 400 * S, 50 * S), "DRİFT  " + Mathf.RoundToInt(v.driftScore), St(sCenter, 34), new Color(1f, 0.85f, 0.25f));
            if (v.airT > 0.6f)
                Shadow(new Rect(W * 0.5f - 200 * S, H * 0.55f, 400 * S, 50 * S), "HAVADA! " + v.airT.ToString("0.0") + " sn", St(sCenter, 30), Color.white);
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
            Shadow(new Rect(r.xMax - 210 * S, r.yMax - 34 * S, 200 * S, 30 * S), "dokun ›", St(sSmall, 17, (int)TextAnchor.MiddleRight), new Color(1, 1, 1, 0.6f));
        }

        void Controls(Game g, bool car)
        {
            if (car)
            {
                Circle(bLeft, new Color(0.25f, 0.25f, 0.3f), "", steer < -0.5f, 270f);
                Circle(bRight, new Color(0.25f, 0.25f, 0.3f), "", steer > 0.5f, 90f);
                Circle(bGas, new Color(0.2f, 0.85f, 0.3f), "GAZ", gas, 0f);
                Circle(bBrake, new Color(0.9f, 0.25f, 0.2f), "FREN", brake, 180f);
                Circle(bHand, new Color(0.95f, 0.7f, 0.15f), "EL\nFRENİ", handbrake);
                Circle(bNitro, new Color(0.25f, 0.55f, 1f), "NİTRO", nitro);
                Circle(bHorn, new Color(0.6f, 0.6f, 0.7f), "KORNA", horn);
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
            Circle(bMenu, new Color(0.2f, 0.2f, 0.25f), "II", false);
            Circle(bPhone, new Color(0.15f, 0.55f, 0.35f), "TEL", false);
        }

        // ---------------------------------------------------------------- mini harita
        Vector2 ToMini(Vector3 w, Vector3 pp, float k)
        {
            return miniRect.center + new Vector2(w.x - pp.x, -(w.z - pp.z)) * k;
        }

        void MiniBlip(Vector3 w, Vector3 pp, float k, Color c, float size, bool clamp, string letter = null)
        {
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
            float w = range / (2f * City.MAP_RANGE);
            Vector2 c = City.MapUV(pp);
            GUI.DrawTextureWithTexCoords(r, g.city.mapTex, new Rect(c.x - w / 2f, c.y - w / 2f, w, w));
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
                Color rc = Gps.mission ? new Color(1f, 0.82f, 0.1f) : new Color(0.75f, 0.35f, 1f);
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
                foreach (Vector3 s in m.startPoints) MiniBlip(s, pp, k, new Color(1f, 0.8f, 0.1f), 11, false, "$");
            Story st = Story.I;
            if (st != null && st.giverVisible) MiniBlip(st.giverPos, pp, k, st.giverColor, 17, true, st.giverLetter);
            if (m != null && m.raceCps != null)
                for (int i = m.raceCps.Count - 1; i > m.raceIdx; i--)
                    MiniBlip(m.raceCps[i], pp, k, new Color(1f, 0.8f, 0.15f, 0.85f), 12, false, (i + 1).ToString());
            if (m != null && m.hasTarget) MiniBlip(m.target, pp, k, new Color(1f, 0.95f, 0.2f), Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? 18 : 15, true, m.raceCps != null ? (m.raceIdx + 1).ToString() : null);
            else if (g.hasWaypoint) MiniBlip(g.waypoint, pp, k, new Color(0.8f, 0.4f, 1f), 13, true);
            float yaw = g.inCar && g.car != null ? g.car.transform.eulerAngles.y : g.player.transform.eulerAngles.y;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, r.center);
            GUI.DrawTexture(new Rect(r.center.x - 11 * S, r.center.y - 11 * S, 22 * S, 22 * S), tArrow);
            GUI.matrix = old;
            Shadow(new Rect(r.x, r.yMax - 24 * S, r.width, 22 * S), "HARİTA için dokun", St(sCenter, 13), new Color(1, 1, 1, 0.6f));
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
            Color rc = Gps.mission ? new Color(1f, 0.82f, 0.1f) : new Color(0.8f, 0.45f, 1f);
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
        void BigMap(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0.05f, 0.06f, 0.08f, 0.94f));
            float size = Mathf.Min(H - 40 * S, W * 0.62f);
            Rect r = new Rect(20 * S, (H - size) / 2f, size, size);
            GUI.DrawTexture(r, g.city.mapTex);
            System.Func<Vector3, Vector2> P = w => new Vector2(r.x + (w.x + City.MAP_RANGE) / (2 * City.MAP_RANGE) * r.width, r.y + (1f - (w.z + City.MAP_RANGE) / (2 * City.MAP_RANGE)) * r.height);
            Shops sh = Shops.I;
            if (sh != null)
                for (int i = 0; i < sh.pos.Count; i++) Blip(r, P(sh.pos[i]), Shops.Colors[(int)sh.kinds[i]], 20, Shops.Names[(int)sh.kinds[i]].Substring(0, 1));
            Missions m = Missions.I;
            if (m != null && !m.external && !m.Busy)
                foreach (Vector3 s in m.startPoints) Blip(r, P(s), new Color(1f, 0.8f, 0.1f), 18, "$");
            Blip(r, P(g.city.policeSpawn), new Color(0.3f, 0.5f, 1f), 16, "P");
            Blip(r, P(g.city.hospitalSpawn), new Color(1f, 0.35f, 0.35f), 16, "+");
            foreach (PoliceAI p in PoliceAI.All) if (p != null && !p.leaving) Blip(r, P(p.transform.position), new Color(1f, 0.15f, 0.15f), 10);
            if (Gps.active && Gps.route.Count > 1)
            {
                Color rc = Gps.mission ? new Color(1f, 0.82f, 0.1f) : new Color(0.75f, 0.35f, 1f);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 1; i < Gps.route.Count; i++)
                        Line(P(Gps.route[i - 1]), P(Gps.route[i]), pass == 0 ? 8f * S : 4.5f * S, pass == 0 ? new Color(0f, 0f, 0f, 0.6f) : rc);
                GUI.color = Color.white;
                Shadow(new Rect(r.x + 8 * S, r.yMax - 34 * S, r.width, 30 * S), "Rota: " + Mathf.RoundToInt(Gps.total) + " m", St(sLeft, 18), Color.white);
            }
            Story st = Story.I;
            if (st != null && st.giverVisible) Blip(r, P(st.giverPos), st.giverColor, 28, st.giverLetter);
            if (m != null && m.raceCps != null)
            {
                for (int i = Mathf.Max(1, m.raceIdx + 1); i < m.raceCps.Count; i++)
                    Line(P(m.raceCps[i - 1]), P(m.raceCps[i]), 5f * S, new Color(1f, 0.8f, 0.15f, 0.8f));
                GUI.color = Color.white;
                for (int i = m.raceIdx + 1; i < m.raceCps.Count; i++) Blip(r, P(m.raceCps[i]), new Color(1f, 0.8f, 0.15f), 18, (i + 1).ToString());
            }
            if (m != null && m.hasTarget) Blip(r, P(m.target), new Color(1f, 0.95f, 0.2f), 24, m.raceCps != null ? (m.raceIdx + 1).ToString() : null);
            if (g.hasWaypoint) Blip(r, P(g.waypoint), new Color(0.8f, 0.4f, 1f), 20, "X");
            Vector2 pp = P(g.PlayerPos);
            float yaw = g.inCar && g.car != null ? g.car.transform.eulerAngles.y : g.player.transform.eulerAngles.y;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, pp);
            GUI.DrawTexture(new Rect(pp.x - 14 * S, pp.y - 14 * S, 28 * S, 28 * S), tArrow);
            GUI.matrix = old;

            // dokununca GPS
            Event e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                float u = (e.mousePosition.x - r.x) / r.width, v = 1f - (e.mousePosition.y - r.y) / r.height;
                g.waypoint = new Vector3(u * 2 * City.MAP_RANGE - City.MAP_RANGE, 0f, v * 2 * City.MAP_RANGE - City.MAP_RANGE);
                g.hasWaypoint = true;
                e.Use();
            }

            // lejant
            float lx = r.xMax + 24 * S, ly = 30 * S, lw = W - lx - 20 * S;
            Shadow(new Rect(lx, ly, lw, 44 * S), "CEYO CITY HARİTASI", St(sLeft, 30), new Color(1f, 0.85f, 0.25f));
            ly += 56 * S;
            GUIStyle ls = St(sLeft, 19, -1, (int)FontStyle.Normal);
            if (st != null && st.progress < Story.Count)
            {
                LegendRow(lx, ref ly, lw, st.giverColor, st.giverLetter, "Hikâye: " + (st.progress + 1) + "/" + Story.Count + (st.active ? " (devam ediyor)" : ""), ls);
            }
            else LegendRow(lx, ref ly, lw, new Color(1f, 0.85f, 0.25f), "★", "Hikâye tamamlandı!", ls);
            LegendRow(lx, ref ly, lw, new Color(1f, 0.8f, 0.1f), "$", "Yan görevler (taksi, teslimat, yarış)", ls);
            for (int i = 0; i < Shops.Names.Length; i++) LegendRow(lx, ref ly, lw, Shops.Colors[i], Shops.Names[i].Substring(0, 1), Shops.Names[i], ls);
            LegendRow(lx, ref ly, lw, new Color(0.3f, 0.5f, 1f), "P", "Polis merkezi", ls);
            LegendRow(lx, ref ly, lw, new Color(1f, 0.35f, 0.35f), "+", "Hastane", ls);
            LegendRow(lx, ref ly, lw, new Color(0.8f, 0.4f, 1f), "X", "GPS hedefi (haritaya dokun)", ls);
            ly += 10 * S;
            float bw = Mathf.Min(lw, 320 * S);
            if (g.hasWaypoint && GUI.Button(new Rect(lx, ly, bw, 64 * S), "GPS SİL", sBtn)) g.hasWaypoint = false;
            ly += 76 * S;
            if (GUI.Button(new Rect(lx, ly, bw, 74 * S), "KAPAT", sBtn)) g.SetState(GameState.Playing);
        }

        void LegendRow(float x, ref float y, float w, Color c, string letter, string text, GUIStyle st)
        {
            Blip(new Rect(), new Vector2(x + 14 * S, y + 15 * S), c, 22, letter);
            Shadow(new Rect(x + 36 * S, y, w - 36 * S, 30 * S), text, st, Color.white);
            y += 36 * S;
        }

        // ---------------------------------------------------------------- dukkan
        void Msg(string s)
        {
            shopMsg = s ?? "";
            shopMsgT = Time.realtimeSinceStartup + 2.5f;
        }

        void ShopMenu(Game g)
        {
            Shops sh = Shops.I;
            if (sh == null || sh.open < 0) { g.SetState(GameState.Playing); return; }
            ShopKind k = sh.OpenKind;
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
                CarDef[] all = new CarDef[CarLib.Heroes.Length + CarLib.Civil.Length];
                CarLib.Civil.CopyTo(all, 0);
                CarLib.Heroes.CopyTo(all, CarLib.Civil.Length);
                System.Array.Sort(all, (a, b) => a.price.CompareTo(b.price));
                float rowH = 64 * S;
                Rect content = new Rect(0, 0, w - 30 * S, all.Length * rowH);
                scroll = GUI.BeginScrollView(view, scroll, content);
                for (int i = 0; i < all.Length; i++)
                {
                    CarDef d = all[i];
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.05f) : new Color(1, 1, 1, 0.02f));
                    bool own = Shops.Owned(d.model);
                    Shadow(new Rect(row.x + 12 * S, row.y + 12 * S, row.width * 0.45f, 40 * S), d.name, info, Color.white);
                    Shadow(new Rect(row.x + row.width * 0.47f, row.y + 12 * S, row.width * 0.25f, 40 * S), own ? "SENİN" : Util.Money(d.price) + "  " + Mathf.RoundToInt(d.maxSpeed * 3.6f) + "km/h", info, own ? new Color(0.5f, 1f, 0.5f) : (g.money >= d.price ? Color.white : new Color(1f, 0.5f, 0.4f)));
                    if (GUI.Button(new Rect(row.xMax - 190 * S, row.y + 4 * S, 180 * S, row.height - 8 * S), own ? "ÇAĞIR" : "SATIN AL", sBtn))
                    {
                        string r2 = sh.BuyCar(d);
                        if (r2 != null) Msg(r2);
                        GUI.EndScrollView();
                        return;
                    }
                }
                GUI.EndScrollView();
            }
            else if (k == ShopKind.Cekici)
            {
                Shadow(new Rect(x, y, w, 40 * S), "Satın aldığın arabalar. Seç, çekici yanına getirsin (ücretsiz).", info, new Color(1, 1, 1, 0.85f));
                CarDef pick = OwnedList(g, new Rect(x, y + 50 * S, w, panel.yMax - y - 170 * S));
                if (pick != null) Msg(sh.CallCar(pick));
            }
            else if (k == ShopKind.Tamirci)
            {
                Vehicle v = g.car;
                Shadow(new Rect(x, y, w, 40 * S), "Araç: " + (v != null ? v.def.name : "-") + "   Durum: %" + (v != null ? Mathf.RoundToInt(Mathf.Clamp01(v.health / 1000f) * 100f) : 0), info, Color.white);
                y += 44 * S;
                Shadow(new Rect(x, y, w, 70 * S), Wanted.I.stars > 0 ? "Boya + tamir: polis seni tanıyamaz, aranma sıfırlanır." : "Tam tamir, nitro dolumu.", info, new Color(1, 1, 1, 0.8f));
                y += 80 * S;
                if (GUI.Button(new Rect(x, y, w, bh), "TAMİR ET" + (Wanted.I.stars > 0 ? " + BOYA" : "") + "  (" + Util.Money(sh.RepairPrice()) + ")", sBtn)) Msg(sh.Repair());
            }
            else if (k == ShopKind.Silahci)
            {
                Shadow(new Rect(x, y, w, 40 * S), "Tabanca: " + (g.hasGun ? "VAR" : "YOK") + "    Mermi: " + g.ammo + "    Zırh: %" + Mathf.RoundToInt(g.armor), info, Color.white);
                y += 60 * S;
                if (!g.hasGun && GUI.Button(new Rect(x, y, w, bh), "TABANCA + 36 MERMİ  ($1.500)", sBtn)) Msg(sh.BuyGun());
                if (!g.hasGun) y += bh + 14 * S;
                if (GUI.Button(new Rect(x, y, w, bh), "MERMİ x36  ($250)", sBtn)) Msg(sh.BuyAmmo());
                y += bh + 14 * S;
                if (GUI.Button(new Rect(x, y, w, bh), "ÇELİK YELEK  ($600)", sBtn)) Msg(sh.BuyArmor());
            }
            else
            {
                Vehicle v = g.car;
                Shadow(new Rect(x, y, w, 80 * S), "Araç: " + (v != null ? v.def.name : "-") + "\nTeklif: " + Util.Money(sh.SellPrice()), info, Color.white);
                y += 100 * S;
                if (GUI.Button(new Rect(x, y, w, bh), "ARABAYI SAT", sBtn)) Msg(sh.SellCar());
            }
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(panel.x, panel.yMax - 170 * S, panel.width, 50 * S), shopMsg, sCenter, new Color(1f, 0.85f, 0.3f));
            if (Shops.I.open >= 0 && GUI.Button(new Rect(panel.x + panel.width * 0.5f - 160 * S, panel.yMax - 96 * S, 320 * S, 76 * S), "ÇIK", sBtn)) sh.Close();
        }

        // sahip olunan arabalar listesi (cekici + telefon); secilen CarDef doner
        CarDef OwnedList(Game g, Rect view)
        {
            System.Collections.Generic.List<CarDef> l = Shops.OwnedCars();
            float rowH = 64 * S;
            GUIStyle info = St(sLeft, 22, -1, (int)FontStyle.Normal);
            Rect content = new Rect(0, 0, view.width - 30 * S, Mathf.Max(1, l.Count) * rowH);
            CarDef picked = null;
            scrollP = GUI.BeginScrollView(view, scrollP, content);
            for (int i = 0; i < l.Count; i++)
            {
                CarDef d = l[i];
                Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.05f) : new Color(1, 1, 1, 0.02f));
                bool here = g.inCar && g.car != null && g.car.def.model == d.model;
                Shadow(new Rect(row.x + 12 * S, row.y + 12 * S, row.width * 0.5f, 40 * S), d.name, info, Color.white);
                Shadow(new Rect(row.x + row.width * 0.5f, row.y + 12 * S, row.width * 0.2f, 40 * S), Mathf.RoundToInt(d.maxSpeed * 3.6f) + " km/h", info, new Color(1, 1, 1, 0.7f));
                if (here) Shadow(new Rect(row.xMax - 190 * S, row.y + 12 * S, 180 * S, 40 * S), "İÇİNDESİN", info, new Color(0.5f, 1f, 0.5f));
                else if (GUI.Button(new Rect(row.xMax - 190 * S, row.y + 4 * S, 180 * S, row.height - 8 * S), "GETİR", sBtn)) picked = d;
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
            l.Add(new Dest { name = "HASTANE", pos = g.city.hospitalSpawn });
            l.Add(new Dest { name = "POLİS KARAKOLU", pos = g.city.policeSpawn });
            Missions m = Missions.I;
            if (m != null && !m.external)
                for (int i = 0; i < m.startPoints.Count; i++) l.Add(new Dest { name = "GÖREV NOKTASI " + (i + 1) + " ($)", pos = m.startPoints[i] });
            return l;
        }

        void PhoneMenu(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.75f));
            Rect panel = new Rect(W * 0.5f - 420 * S, 24 * S, 840 * S, H - 48 * S);
            Box(panel, new Color(0.07f, 0.1f, 0.09f, 0.97f));
            string[] titles = { "TELEFON", "TAKSİ ÇAĞIR  (BEDAVA)", "ÇEKİCİ  (ARABALARIM)" };
            Shadow(new Rect(panel.x + 24 * S, panel.y + 12 * S, 600 * S, 50 * S), titles[Mathf.Clamp(phonePage, 0, 2)], St(sLeft, 34), new Color(0.4f, 1f, 0.6f));
            float x = panel.x + 24 * S, y = panel.y + 76 * S, w = panel.width - 48 * S;
            float bh = 78 * S;
            GUIStyle info = St(sLeft, 22, -1, (int)FontStyle.Normal);
            string res = null;
            if (phonePage == 0)
            {
                if (GUI.Button(new Rect(x, y, w, bh), "TAKSİ ÇAĞIR  (istediğin yere, bedava)", sBtn)) { phonePage = 1; scrollP = Vector2.zero; }
                y += bh + 16 * S;
                if (GUI.Button(new Rect(x, y, w, bh), "ÇEKİCİ ÇAĞIR  (arabanı yanına getirsin)", sBtn)) { phonePage = 2; scrollP = Vector2.zero; }
                y += bh + 24 * S;
                Shadow(new Rect(x, y, w, 120 * S), "Haritaya dokunup bir yer işaretlersen taksiyle oraya da gidebilirsin.\nArabana taksi ile gidersen araban orada kalır; çekici ile geri çağırabilirsin.", info, new Color(1, 1, 1, 0.7f));
            }
            else if (phonePage == 1)
            {
                System.Collections.Generic.List<Dest> ds = TaxiDests(g);
                Rect view = new Rect(x, y, w, panel.yMax - y - 120 * S);
                float rowH = 64 * S;
                Rect content = new Rect(0, 0, w - 30 * S, ds.Count * rowH);
                scrollP = GUI.BeginScrollView(view, scrollP, content);
                for (int i = 0; i < ds.Count; i++)
                {
                    Rect row = new Rect(0, i * rowH, content.width, rowH - 6 * S);
                    Box(row, i % 2 == 0 ? new Color(1, 1, 1, 0.05f) : new Color(1, 1, 1, 0.02f));
                    Shadow(new Rect(row.x + 12 * S, row.y + 12 * S, row.width * 0.55f, 40 * S), ds[i].name, info, Color.white);
                    Shadow(new Rect(row.x + row.width * 0.55f, row.y + 12 * S, row.width * 0.17f, 40 * S), Mathf.RoundToInt(Util.FlatDist(g.PlayerPos, ds[i].pos)) + " m", info, new Color(1, 1, 1, 0.65f));
                    if (GUI.Button(new Rect(row.xMax - 170 * S, row.y + 4 * S, 160 * S, row.height - 8 * S), "GİT", sBtn))
                    {
                        res = g.StartTaxi(ds[i].pos, ds[i].name);
                        if (res == null) { GUI.EndScrollView(); return; }
                    }
                }
                GUI.EndScrollView();
            }
            else
            {
                Shadow(new Rect(x, y - 6 * S, w, 36 * S), "Seç, çekici arabanı yakındaki yola bıraksın (ücretsiz).", info, new Color(1, 1, 1, 0.8f));
                CarDef pick = OwnedList(g, new Rect(x, y + 36 * S, w, panel.yMax - y - 156 * S));
                if (pick != null)
                {
                    if (Shops.I != null) res = Shops.I.CallCar(pick);
                    if (res == null) return;
                }
            }
            if (res != null) Msg(res);
            if (!string.IsNullOrEmpty(shopMsg) && Time.realtimeSinceStartup < shopMsgT)
                Shadow(new Rect(panel.x, panel.yMax - 168 * S, panel.width, 44 * S), shopMsg, sCenter, new Color(1f, 0.85f, 0.3f));
            float by = panel.yMax - 92 * S;
            if (phonePage != 0 && GUI.Button(new Rect(panel.x + 24 * S, by, 300 * S, 72 * S), "GERİ", sBtn)) { phonePage = 0; scrollP = Vector2.zero; }
            if (GUI.Button(new Rect(panel.xMax - 324 * S, by, 300 * S, 72 * S), "KAPAT", sBtn)) g.SetState(GameState.Playing);
        }

        void TaxiFade(Game g)
        {
            float u = g.rideDur > 0f ? Mathf.Clamp01(g.rideT / g.rideDur) : 1f;
            float a = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f);
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, a));
            Shadow(new Rect(0, H * 0.4f, W, 80 * S), "TAKSİ YOLDA...", St(sBig, 48), new Color(1f, 0.85f, 0.2f, a));
            Shadow(new Rect(0, H * 0.4f + 80 * S, W, 50 * S), "Hedef: " + g.rideName, sCenter, new Color(1, 1, 1, a));
        }

        // ---------------------------------------------------------------- menu
        static readonly string[] qNames = { "DÜŞÜK", "ORTA", "YÜKSEK", "ULTRA" };

        void Menu(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.75f));
            Shadow(new Rect(0, 26 * S, W, 90 * S), "CEYO CITY", St(sBig, 62), new Color(1f, 0.82f, 0.2f));
            float bw = 440 * S, bh = 64 * S, x = W * 0.5f - bw / 2, y = 120 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "DEVAM ET", sBtn)) g.Pause(false);
            y += bh + 14 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "HARİTA", sBtn)) g.SetState(GameState.Map);
            y += bh + 14 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "GRAFİK: " + qNames[quality], sBtn))
            {
                quality = (quality + 1) % 4;
                PlayerPrefs.SetInt("kalite2", quality);
                g.ApplyQuality(quality);
            }
            y += bh + 14 * S;
            int fps = PlayerPrefs.GetInt("fps", 90);
            if (GUI.Button(new Rect(x, y, bw * 0.62f, bh), "FPS: " + fps, sBtn))
                g.ApplyFps(fps == 60 ? 90 : (fps == 90 ? 120 : 60));
            if (GUI.Button(new Rect(x + bw * 0.65f, y, bw * 0.35f, bh), showFps ? "SAYAÇ ✓" : "SAYAÇ", St(sBtn, 20)))
            {
                showFps = !showFps;
                PlayerPrefs.SetInt("fpsgoster", showFps ? 1 : 0);
            }
            y += bh + 14 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "YENİDEN DOĞ", sBtn)) { g.Pause(false); g.Respawn(g.city.hospitalSpawn, ""); }
            y += bh + 22 * S;
            Story st = Story.I;
            string prog = st != null ? (st.progress >= Story.Count ? "Hikâye: TAMAMLANDI" : "Hikâye: " + st.progress + "/" + Story.Count) : "";
            Shadow(new Rect(0, y, W, 40 * S), prog + "     Para: " + Util.Money(g.money) + "     Görev: " + g.missionsDone, sCenter, Color.white);
            Shadow(new Rect(0, H - 40 * S, W, 30 * S), "Geliştirici: ceyo0134   •   İnsan modelleri: Quaternius (CC0). Diğer model bilgileri proje sayfasında.", St(sCenter, 14, -1, (int)FontStyle.Normal), new Color(1, 1, 1, 0.5f));
        }
    }
}
