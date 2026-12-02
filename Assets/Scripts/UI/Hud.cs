using UnityEngine;

namespace Kirvana
{
    /// <summary>Dokunmatik kontroller (cok parmak), klavye destegi ve OnGUI ile tum ekran arayuzu.</summary>
    [DefaultExecutionOrder(-100)]
    public class Hud : MonoBehaviour
    {
        public static Vector2 move, look;
        public static bool gas, brake, handbrake, horn, sprint;
        public static bool enterTap, jumpTap, punchTap, menuTap;

        float S, W, H;
        int joyFinger = -1, lookFinger = -1;
        Vector2 joyBase, joyPos;
        Vector3 lastMouse;
        bool mouseLook;
        // dugmeler: merkez + yaricap (GUI koordinatlari, y asagi)
        Vector3 bGas, bBrake, bHand, bHorn, bJump, bPunch, bSprint, bEnter, bMenu;
        Texture2D tCircle, tRing, tStar, tArrow, tWhite, tDisc;
        GUIStyle sLabel, sBig, sSmall, sBtn, sMoney, sCenter;
        bool showCredits;
        Vector2 creditScroll;
        int quality;

        void Start()
        {
            tCircle = MakeCircle(128, false);
            tRing = MakeCircle(128, true);
            tDisc = MakeCircle(64, false);
            tStar = MakeStar(64);
            tArrow = MakeArrow(64);
            tWhite = new Texture2D(2, 2);
            tWhite.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tWhite.Apply();
            quality = PlayerPrefs.GetInt("kalite", 1);
        }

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
            t.filterMode = FilterMode.Bilinear;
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
            Vector2[] pts = { new Vector2(n * 0.5f, n * 0.95f), new Vector2(n * 0.85f, n * 0.1f), new Vector2(n * 0.5f, n * 0.3f), new Vector2(n * 0.15f, n * 0.1f) };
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

        void Layout()
        {
            W = Screen.width; H = Screen.height;
            S = H / 720f;
            bGas = new Vector3(W - 135 * S, H - 145 * S, 80 * S);
            bBrake = new Vector3(W - 300 * S, H - 100 * S, 62 * S);
            bHand = new Vector3(W - 135 * S, H - 330 * S, 56 * S);
            bHorn = new Vector3(W - 290 * S, H - 255 * S, 46 * S);
            bJump = new Vector3(W - 135 * S, H - 145 * S, 72 * S);
            bPunch = new Vector3(W - 300 * S, H - 100 * S, 62 * S);
            bSprint = new Vector3(W - 290 * S, H - 255 * S, 50 * S);
            bEnter = new Vector3(W - 135 * S, H - 470 * S, 58 * S);
            bMenu = new Vector3(W - 55 * S, 55 * S, 38 * S);
        }

        static bool In(Vector2 p, Vector3 b) { return (p - new Vector2(b.x, b.y)).sqrMagnitude <= b.z * b.z * 1.25f; }

        bool OnButton(Vector2 p, bool car)
        {
            if (In(p, bEnter) || In(p, bMenu)) return true;
            if (car) return In(p, bGas) || In(p, bBrake) || In(p, bHand) || In(p, bHorn);
            return In(p, bJump) || In(p, bPunch) || In(p, bSprint);
        }

        void Update()
        {
            Layout();
            enterTap = jumpTap = punchTap = menuTap = false;
            gas = brake = handbrake = horn = sprint = false;
            look = Vector2.zero;
            Game g = Game.I;
            bool car = g != null && g.inCar;
            bool playing = g != null && g.state == GameState.Playing;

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
                        else if (!car && In(p, bJump)) jumpTap = true;
                        else if (!car && In(p, bPunch)) punchTap = true;
                        else if (!OnButton(p, car))
                        {
                            if (p.x < W * 0.45f && p.y > H * 0.3f && joyFinger < 0)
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
                        }
                        else if (In(p, bSprint)) sprint = true;
                    }
                }
                // bırakılmış parmak kimliklerini temizle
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
            else
            {
                joyFinger = -1; lookFinger = -1;
            }

            Vector2 jm = Vector2.zero;
            if (joyFinger >= 0)
            {
                float R = 90f * S;
                Vector2 d = joyPos - joyBase;
                if (d.magnitude > R) { joyBase = joyPos - d.normalized * R; d = joyPos - joyBase; }
                jm = new Vector2(d.x, -d.y) / R;
            }
            // klavye / fare (bilgisayarda test)
            Vector2 km = new Vector2((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                                     (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            move = km.sqrMagnitude > 0 ? km : jm;
            if (playing)
            {
                if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E)) enterTap = true;
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) menuTap = true;
                if (!car && Input.GetKeyDown(KeyCode.Space)) jumpTap = true;
                if (!car && (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Mouse0) && Input.touchCount == 0 && !Application.isMobilePlatform)) punchTap = true;
                if (Input.GetKey(KeyCode.LeftShift)) sprint = true;
                if (car)
                {
                    if (Input.GetKey(KeyCode.Space)) handbrake = true;
                    if (Input.GetKey(KeyCode.H)) horn = true;
                    if (move.y > 0.5f) gas = true;
                    if (move.y < -0.5f) brake = true;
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

        void Styles()
        {
            if (sLabel != null && sLabel.fontSize == (int)(24 * S)) return;
            sLabel = new GUIStyle(GUI.skin.label) { fontSize = (int)(24 * S), fontStyle = FontStyle.Bold };
            sLabel.normal.textColor = Color.white;
            sSmall = new GUIStyle(sLabel) { fontSize = (int)(17 * S) };
            sBig = new GUIStyle(sLabel) { fontSize = (int)(64 * S), alignment = TextAnchor.MiddleCenter };
            sCenter = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sMoney = new GUIStyle(sLabel) { fontSize = (int)(34 * S), alignment = TextAnchor.UpperRight };
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = (int)(28 * S), fontStyle = FontStyle.Bold };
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

        void Circle(Vector3 b, Color c, string label, bool pressed)
        {
            Rect r = new Rect(b.x - b.z, b.y - b.z, b.z * 2, b.z * 2);
            GUI.color = new Color(c.r, c.g, c.b, pressed ? 0.75f : 0.38f);
            GUI.DrawTexture(r, tCircle);
            GUI.color = new Color(1, 1, 1, 0.7f);
            GUI.DrawTexture(r, tRing);
            GUI.color = Color.white;
            GUIStyle st = new GUIStyle(sCenter) { fontSize = (int)(Mathf.Min(22f, b.z / S * 0.36f) * S) };
            Shadow(r, label, st, Color.white);
        }

        void Box(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, tWhite);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            Layout();
            Styles();
            bool car = g.inCar;

            if (g.state == GameState.Paused) { Menu(g); return; }

            // ---- mini harita
            Minimap(g);

            // ---- sag ust: para, saat, can, yildizlar
            float rx = W - 360 * S - 90 * S;
            Shadow(new Rect(rx, 18 * S, 360 * S, 44 * S), Util.Money(g.money), sMoney, new Color(0.45f, 0.95f, 0.45f));
            int hh = (14 + (int)(Time.time / 60f)) % 24, mm = (int)(Time.time % 60f);
            GUIStyle clock = new GUIStyle(sMoney) { fontSize = (int)(24 * S) };
            Shadow(new Rect(rx, 60 * S, 360 * S, 34 * S), hh.ToString("00") + ":" + mm.ToString("00"), clock, Color.white);
            Rect hb = new Rect(W - 300 * S - 90 * S, 98 * S, 300 * S, 14 * S);
            Box(hb, new Color(0, 0, 0, 0.55f));
            Box(new Rect(hb.x + 2 * S, hb.y + 2 * S, (hb.width - 4 * S) * Mathf.Clamp01(g.health / 100f), hb.height - 4 * S), g.health > 30 ? new Color(0.35f, 0.85f, 0.35f) : new Color(0.95f, 0.25f, 0.2f));
            for (int i = 0; i < 5; i++)
            {
                Rect sr = new Rect(W - 90 * S - (5 - i) * 46 * S, 120 * S, 40 * S, 40 * S);
                bool on = i < Wanted.I.stars;
                bool flash = on && !Wanted.I.seen && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f;
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(new Rect(sr.x + 2 * S, sr.y + 2 * S, sr.width, sr.height), tStar);
                GUI.color = on ? (flash ? new Color(1f, 1f, 1f, 0.5f) : new Color(1f, 0.85f, 0.2f)) : new Color(1f, 1f, 1f, 0.22f);
                GUI.DrawTexture(sr, tStar);
            }
            GUI.color = Color.white;

            // ---- arac bilgisi
            if (car && g.car != null)
            {
                Vehicle v = g.car;
                int kmh = Mathf.RoundToInt(Mathf.Abs(v.ForwardSpeed) * 3.6f);
                Rect sp = new Rect(W * 0.5f - 160 * S, H - 92 * S, 320 * S, 50 * S);
                Shadow(sp, kmh + " km/h", new GUIStyle(sCenter) { fontSize = (int)(40 * S) }, Color.white);
                Shadow(new Rect(W * 0.5f - 200 * S, H - 48 * S, 400 * S, 30 * S), v.def.name, new GUIStyle(sCenter) { fontSize = (int)(20 * S) }, new Color(1, 1, 1, 0.85f));
                Rect cb = new Rect(W * 0.5f - 80 * S, H - 18 * S, 160 * S, 8 * S);
                Box(cb, new Color(0, 0, 0, 0.5f));
                Box(new Rect(cb.x, cb.y, cb.width * Mathf.Clamp01(v.health / 1000f), cb.height), new Color(0.95f, 0.6f, 0.15f));
            }

            // ---- gorev metni + ok
            Missions m = Missions.I;
            if (m != null && !string.IsNullOrEmpty(m.objective))
            {
                string txt = m.objective + (m.timeLeft > 0 ? "   " + Mathf.CeilToInt(m.timeLeft) + " sn" : "");
                Rect or = new Rect(W * 0.5f - 330 * S, 16 * S, 660 * S, 40 * S);
                Box(new Rect(or.x, or.y, or.width, or.height), new Color(0, 0, 0, 0.35f));
                Shadow(or, txt, sCenter, new Color(1f, 0.92f, 0.3f));
                if (m.hasTarget)
                {
                    Vector3 to = Util.Flat(m.target - g.PlayerPos);
                    float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - g.cam.transform.eulerAngles.y;
                    Vector2 c = new Vector2(W * 0.5f, 92 * S);
                    Matrix4x4 old = GUI.matrix;
                    GUIUtility.RotateAroundPivot(ang, c);
                    GUI.color = new Color(1f, 0.85f, 0.1f, 0.95f);
                    GUI.DrawTexture(new Rect(c.x - 22 * S, c.y - 22 * S, 44 * S, 44 * S), tArrow);
                    GUI.matrix = old;
                    GUI.color = Color.white;
                    Shadow(new Rect(W * 0.5f - 100 * S, 112 * S, 200 * S, 30 * S), Mathf.RoundToInt(to.magnitude) + " m", new GUIStyle(sCenter) { fontSize = (int)(20 * S) }, Color.white);
                }
            }

            // ---- mesaj
            if (g.msgT > 0f)
            {
                float a = Mathf.Clamp01(g.msgT * 2f);
                Rect r = new Rect(W * 0.5f - 400 * S, H * 0.2f, 800 * S, 90 * S);
                Box(new Rect(r.x + 60 * S, r.y + 10 * S, r.width - 120 * S, r.height - 20 * S), new Color(0, 0, 0, 0.45f * a));
                Shadow(r, g.msg, sCenter, new Color(1, 1, 1, a));
            }
            // ---- buyuk yazi
            if (g.bigT > 0f)
            {
                float a = Mathf.Clamp01(g.bigT);
                Box(new Rect(0, H * 0.4f, W, H * 0.2f), new Color(0, 0, 0, 0.5f * a));
                Shadow(new Rect(0, H * 0.4f, W, H * 0.2f), g.bigText, sBig, new Color(g.bigColor.r, g.bigColor.g, g.bigColor.b, a));
            }

            if (g.state != GameState.Playing) return;

            // ---- kontroller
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
                GUI.color = new Color(1, 1, 1, 0.12f);
                float R = 90f * S;
                GUI.DrawTexture(new Rect(150 * S - R, H - 170 * S - R, 2 * R, 2 * R), tCircle);
                GUI.color = Color.white;
                Shadow(new Rect(150 * S - R, H - 170 * S - 12 * S, 2 * R, 24 * S), car ? "DİREKSİYON" : "HAREKET", new GUIStyle(sCenter) { fontSize = (int)(15 * S) }, new Color(1, 1, 1, 0.45f));
            }
            if (car)
            {
                Circle(bGas, new Color(0.2f, 0.85f, 0.3f), "GAZ", gas);
                Circle(bBrake, new Color(0.9f, 0.25f, 0.2f), "FREN\nGERİ", brake);
                Circle(bHand, new Color(0.95f, 0.7f, 0.15f), "EL\nFRENİ", handbrake);
                Circle(bHorn, new Color(0.5f, 0.6f, 0.95f), "KORNA", horn);
            }
            else
            {
                Circle(bJump, new Color(0.3f, 0.6f, 1f), "ZIPLA", false);
                Circle(bPunch, new Color(0.9f, 0.3f, 0.25f), "VUR", false);
                Circle(bSprint, new Color(0.3f, 0.85f, 0.5f), "KOŞ", sprint);
            }
            if (car || g.nearCar != null)
                Circle(bEnter, new Color(0.95f, 0.85f, 0.2f), car ? "İN" : "BİN", false);
            Circle(bMenu, new Color(0.2f, 0.2f, 0.25f), "II", false);
        }

        void Minimap(Game g)
        {
            float sz = 230 * S;
            Rect r = new Rect(18 * S, 18 * S, sz, sz);
            Box(new Rect(r.x - 4 * S, r.y - 4 * S, r.width + 8 * S, r.height + 8 * S), new Color(0, 0, 0, 0.65f));
            Vector3 pp = g.PlayerPos;
            float range = g.inCar ? 230f : 150f;
            float w = range / (2f * City.MAP_RANGE);
            Vector2 c = City.MapUV(pp);
            GUI.DrawTextureWithTexCoords(r, g.city.mapTex, new Rect(c.x - w / 2f, c.y - w / 2f, w, w));
            float k = sz / range;
            Vector2 center = r.center;
            // arama alani
            if (Wanted.I.stars > 0 && !Wanted.I.seen)
            {
                Vector3 d = Wanted.I.lastSeen - pp;
                float rad = Wanted.I.SearchRadius * k;
                Vector2 p = center + new Vector2(d.x, -d.z) * k;
                GUI.BeginGroup(r);
                GUI.color = new Color(1f, 0.2f, 0.2f, 0.18f + 0.08f * Mathf.Sin(Time.time * 4f));
                GUI.DrawTexture(new Rect(p.x - r.x - rad, p.y - r.y - rad, rad * 2, rad * 2), tDisc);
                GUI.EndGroup();
            }
            // nesneler
            foreach (PoliceAI p in PoliceAI.All)
                if (p != null && !p.leaving) Blip(r, pp, k, p.transform.position, Mathf.Repeat(Time.time * 3, 1) < 0.5f ? new Color(1f, 0.15f, 0.15f) : new Color(0.2f, 0.4f, 1f), 9, false);
            Missions m = Missions.I;
            if (m != null)
            {
                foreach (Vector3 s in m.startPoints) Blip(r, pp, k, s, new Color(1f, 0.8f, 0.1f), 13, true);
                if (m.hasTarget) Blip(r, pp, k, m.target, new Color(1f, 0.95f, 0.2f), 14, true);
            }
            Blip(r, pp, k, g.city.policeSpawn, new Color(0.3f, 0.5f, 1f), 9, false);
            Blip(r, pp, k, g.city.hospitalSpawn, new Color(1f, 0.3f, 0.3f), 9, false);
            // oyuncu oku
            float yaw = g.inCar && g.car != null ? g.car.transform.eulerAngles.y : g.player.transform.eulerAngles.y;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, center);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(center.x - 11 * S, center.y - 11 * S, 22 * S, 22 * S), tArrow);
            GUI.matrix = old;
            // kuzey isareti
            Shadow(new Rect(r.x, r.y - 2 * S, r.width, 24 * S), "K", new GUIStyle(sCenter) { fontSize = (int)(16 * S) }, Color.white);
        }

        void Blip(Rect r, Vector3 pp, float k, Vector3 w, Color c, float size, bool clampEdge)
        {
            Vector2 p = r.center + new Vector2(w.x - pp.x, -(w.z - pp.z)) * k;
            float s = size * S;
            if (!r.Contains(p))
            {
                if (!clampEdge) return;
                p.x = Mathf.Clamp(p.x, r.xMin + s / 2, r.xMax - s / 2);
                p.y = Mathf.Clamp(p.y, r.yMin + s / 2, r.yMax - s / 2);
            }
            GUI.color = new Color(0, 0, 0, 0.8f);
            GUI.DrawTexture(new Rect(p.x - s / 2 - 2 * S, p.y - s / 2 - 2 * S, s + 4 * S, s + 4 * S), tDisc);
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - s / 2, p.y - s / 2, s, s), tDisc);
            GUI.color = Color.white;
        }

        static readonly string[] qNames = { "DÜŞÜK", "ORTA", "YÜKSEK" };

        void Menu(Game g)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.72f));
            GUIStyle title = new GUIStyle(sBig) { fontSize = (int)(58 * S) };
            Shadow(new Rect(0, 30 * S, W, 90 * S), "KIRVANA CITY", title, new Color(1f, 0.82f, 0.2f));
            if (showCredits)
            {
                Rect area = new Rect(W * 0.5f - 470 * S, 130 * S, 940 * S, H - 250 * S);
                Box(area, new Color(0.1f, 0.1f, 0.12f, 0.9f));
                GUIStyle cs = new GUIStyle(sSmall) { wordWrap = true };
                GUILayout.BeginArea(new Rect(area.x + 16 * S, area.y + 10 * S, area.width - 32 * S, area.height - 20 * S));
                creditScroll = GUILayout.BeginScrollView(creditScroll);
                GUILayout.Label(Credits.Text, cs);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                if (GUI.Button(new Rect(W * 0.5f - 150 * S, H - 100 * S, 300 * S, 70 * S), "GERİ", sBtn)) showCredits = false;
                return;
            }
            float bw = 420 * S, bh = 74 * S, x = W * 0.5f - bw / 2, y = 150 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "DEVAM ET", sBtn)) g.Pause(false);
            y += bh + 16 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "GRAFİK: " + qNames[quality], sBtn))
            {
                quality = (quality + 1) % 3;
                PlayerPrefs.SetInt("kalite", quality);
                g.ApplyQuality(quality);
            }
            y += bh + 16 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "EMEĞİ GEÇENLER", sBtn)) showCredits = true;
            y += bh + 16 * S;
            if (GUI.Button(new Rect(x, y, bw, bh), "YENİDEN DOĞ", sBtn)) { g.Pause(false); g.Respawn(g.city.hospitalSpawn, ""); }
            y += bh + 26 * S;
            Shadow(new Rect(0, y, W, 60 * S), "Para: " + Util.Money(g.money) + "    Ezilen yaya: " + g.peopleHit + "    Tamamlanan görev: " + g.missionsDone, sCenter, Color.white);
        }
    }
}
