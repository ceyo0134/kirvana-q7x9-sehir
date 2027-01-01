using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Yeni mekanlarin etkilesimleri: feribot (ana kara - ada), drive-thru (Ceyo Burger), oto yikama,
    /// arabali sinema, bulusma alani. Arabanin kirlenmesi de burada (yol + arazi + yagmur).
    /// </summary>
    public class Mekanlar : MonoBehaviour
    {
        public static Mekanlar I;
        public const int FerryPrice = 300, WashPrice = 150;
        Transform[] boats = new Transform[2];
        float washT = -1f;
        Vector3 lastPos;
        Vehicle lastCar;
        float dirtApplyT;
        bool thruOpen;
        string label = "";
        public static readonly string[] Menu = { "Ceyo Burger", "Zıp Pizza", "Dürüm", "Patates", "Kola" };
        public static readonly int[] MenuPrice = { 60, 90, 45, 30, 20 };
        public static readonly int[] MenuHeal = { 35, 50, 30, 15, 8 };

        void Awake() { I = this; }
        public bool Washing { get { return washT >= 0f; } }
        public void TestWash() { washT = 0f; }

        void Start()
        {
            Material hull = Mats.Color(new Color(0.9f, 0.9f, 0.92f), 0.2f, 0.4f), deck = Mats.Color(new Color(0.85f, 0.25f, 0.2f)), cab = Mats.Color(new Color(0.2f, 0.3f, 0.45f), 0.3f, 0.7f);
            for (int i = 0; i < 2; i++)
            {
                GameObject b = new GameObject("feribot");
                b.transform.SetParent(transform, false);
                Prims.Part(PrimitiveType.Cube, b.transform, new Vector3(0, 0.6f, 0), new Vector3(12f, 2.2f, 34f), hull);
                Prims.Part(PrimitiveType.Cube, b.transform, new Vector3(0, 1.8f, 0), new Vector3(11f, 0.2f, 32f), deck);
                Prims.Part(PrimitiveType.Cube, b.transform, new Vector3(0, 4f, 10f), new Vector3(8f, 4f, 7f), cab);
                Prims.Part(PrimitiveType.Cylinder, b.transform, new Vector3(0, 7.5f, 10f), new Vector3(1.2f, 2f, 1.2f), deck);
                boats[i] = b.transform;
            }
        }

        static float Cycle(float phase)
        {
            // 80 sn gidis, 20 sn bekleme, 80 sn donus, 20 sn bekleme (UTC'ye bagli: online'da herkes ayni yerde gorur)
            double t = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0 + phase;
            float u = (float)(t % 200.0);
            if (u < 80f) return Mathf.SmoothStep(0f, 1f, u / 80f);
            if (u < 100f) return 1f;
            if (u < 180f) return 1f - Mathf.SmoothStep(0f, 1f, (u - 100f) / 80f);
            return 0f;
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            // feribotlar (gorsel)
            Vector3 a = City.FerryMain + new Vector3(30f, -0.4f, 0f), b = City.FerryIsland + new Vector3(-30f, -0.5f, 0f);
            for (int i = 0; i < 2; i++)
            {
                if (boats[i] == null) continue;
                float u = Cycle(i * 100f);
                Vector3 p = Vector3.Lerp(a, b, u);
                p.y = -0.6f;
                boats[i].position = p;
                boats[i].rotation = Quaternion.LookRotation(Util.Flat(b - a));
            }
            if (City.washBrushes != null)
                foreach (Transform t in City.washBrushes) if (t != null) t.Rotate(0f, (washT >= 0f ? 400f : 30f) * Time.deltaTime, 0f, Space.World);
            if (g.state != GameState.Playing) { thruOpen = false; return; }
            Vector3 pp = g.PlayerPos;
            label = "";
            if (Util.FlatDist(pp, City.CinemaScreen) < 140f && pp.x < City.CinemaScreen.x && Mathf.Abs(pp.z - City.CinemaC.z) < 85f) label = Loc.T("Arabalı Sinema · Şimdi:") + " " + SinemaEkrani.NowShowing;
            else if (Mathf.Abs(pp.x - City.MeetC.x) < 80f && pp.z > -32f && pp.z < City.MeetC.z + 76f) label = Loc.T("Araba Buluşma Alanı") + (Online.InRoom ? "" : "  ·  " + Loc.T("arkadaşlarınla online'da buluş!"));
            else if (Mathf.Abs(pp.x - City.GarageC.x) < 28f && Mathf.Abs(pp.z - City.GarageC.z) < 28f) label = Loc.T("Çok Katlı Otopark") + "  ·  " + Loc.T("Kat") + " " + Mathf.Clamp(Mathf.FloorToInt((pp.y + 1f) / 4f), 0, 3);
            else if (City.OnIsland(pp)) label = Loc.T("Zıp Adası");
            else if (pp.x > 1088f && pp.z > City.BEACH_Z0 && pp.z < City.BEACH_Z1) label = Loc.T("Ceyo Plajı");
            Dirt(g);
            Wash(g);
            Flips(g);
        }

        // ---------------------------------------------------------------- kirlenme
        void Dirt(Game g)
        {
            Vehicle v = g.inCar ? g.car : null;
            if (v == null) { lastPos = Vector3.zero; return; }
            Vector3 p = v.transform.position;
            if (v != lastCar)
            {
                lastCar = v; lastPos = Vector3.zero;
                if (v.owned && v.def != null && v.dirt <= 0f) v.dirt = PlayerPrefs.GetFloat("kir_" + v.def.model, 0f);
                v.dirtShown = -1f;
            }
            if (lastPos != Vector3.zero)
            {
                float d = Util.FlatDist(p, lastPos);
                if (d < 20f)
                {
                    Vector3 rp, rd; float hw;
                    bool offRoad = !City.OnRoad(p) && !(Roads.Nearest(p, 14f, out rp, out rd, out hw, false) && Util.FlatDist(rp, p) < hw + 1f);
                    float rate = 1f / 30000f * (offRoad ? 5f : 1f) * (Hava.Rain > 0.3f ? 2.5f : 1f);
                    v.dirt = Mathf.Clamp01(v.dirt + d * rate);
                    Basarim.Add("km", d / 1000f);
                    if (Hava.Rain > 0.6f && !offRoad) v.dirt = Mathf.Max(0f, v.dirt - d * 0.000004f);
                }
            }
            lastPos = p;
            if ((dirtApplyT -= Time.deltaTime) <= 0f) { dirtApplyT = 1.5f; ApplyDirt(v); }
        }

        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        public static void ApplyDirt(Vehicle v)
        {
            if (v == null) return;
            if (Mathf.Abs(v.dirt - v.dirtShown) < 0.02f) return;
            v.dirtShown = v.dirt;
            // Kir rengi, malzemenin KENDI rengiyle carpilir. (Eskiden duz renk yaziliyordu: boyali arabalar surerken beyaza donuyordu.)
            bool kirli = v.dirt > 0.02f;
            Color kir = Color.Lerp(Color.white, new Color(0.62f, 0.55f, 0.45f), v.dirt * 0.65f);
            foreach (MeshRenderer r in v.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material m = ms[i];
                    if (!kirli || m == null || !m.HasProperty("_Color") || m.color.a < 0.99f) { r.SetPropertyBlock(null, i); continue; }   // temiz ya da cam: dokunma
                    Color c = m.color * kir; c.a = m.color.a;
                    mpb.Clear();
                    mpb.SetColor("_Color", c);
                    r.SetPropertyBlock(mpb, i);
                }
            }
            if (v.owned && v.def != null) PlayerPrefs.SetFloat("kir_" + v.def.model, v.dirt);
        }

        // ---------------------------------------------------------------- takla (akrobasi)
        Vector3 lastUp; float flipAcc;

        void Flips(Game g)
        {
            Vehicle v = g.inCar ? g.car : null;
            if (v == null) { flipAcc = 0f; return; }
            Vector3 up = v.transform.up;
            if (v.airT > 0.05f) flipAcc += Vector3.Angle(lastUp, up);
            else
            {
                if (flipAcc > 300f && up.y > 0.5f)
                {
                    int n = Mathf.FloorToInt((flipAcc + 40f) / 360f);
                    Basarim.Add("takla", Mathf.Max(1, n));
                    g.money += 500 * Mathf.Max(1, n);
                    g.Big(n >= 2 ? n + "x " + Loc.T("TAKLA!") : Loc.T("TAKLA!"), new Color(1f, 0.6f, 0.15f), 1.8f);
                }
                flipAcc = 0f;
            }
            lastUp = up;
        }

        // ---------------------------------------------------------------- oto yikama
        void Wash(Game g)
        {
            if (washT < 0f) return;
            Vehicle v = g.car;
            if (v == null || !g.inCar) { washT = -1f; return; }
            washT += Time.deltaTime;
            float u = Mathf.Clamp01(washT / 5f);
            Vector3 p = Vector3.Lerp(City.WashIn, City.WashOut, u);
            v.Teleport(p + Vector3.up * 0.45f, Quaternion.LookRotation(Vector3.forward));
            if (v.rb != null) { v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero; }
            v.dirt = Mathf.Max(0f, v.dirt - Time.deltaTime * 0.3f);
            if (Random.value < 0.6f) FX.Smoke(p + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(1f, 3f), Random.Range(-2f, 2f)));
            if (u >= 1f) { washT = -1f; v.dirt = 0f; Basarim.Add("yika", 1); ApplyDirt(v); g.Message(Loc.T("Araban pırıl pırıl!"), 2.5f); }
        }

        // ---------------------------------------------------------------- dugmeler
        GUIStyle bs, ls;

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing || Hud.hideAll) return;
            float S = Screen.height / 720f;
            if (bs == null || bs.fontSize != (int)(22 * S * Ayarlar.TextScale))
            {
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(22 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold };
                ls = new GUIStyle(GUI.skin.label) { fontSize = (int)(18 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            float W = Screen.width;
            if (!string.IsNullOrEmpty(label))
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.Label(new Rect(W * 0.5f - 300 * S + 2, 92 * S + 2, 600 * S, 30 * S), label, ls);
                GUI.color = Color.white; GUI.Label(new Rect(W * 0.5f - 300 * S, 92 * S, 600 * S, 30 * S), label, ls);
            }
            Vector3 pp = g.PlayerPos;
            Rect br = new Rect(W * 0.5f - 210 * S, Screen.height * 0.62f, 420 * S, 74 * S);
            bool slow = !g.inCar || (g.car != null && g.car.Speed < 3f);
            // feribot
            if (slow && Util.FlatDist(pp, City.FerryMain) < 14f)
            {
                if (GUI.Button(br, Loc.T("FERİBOT: ZIP ADASI") + "  " + Util.Money(FerryPrice), bs)) Res(g, g.StartFerry(City.FerryIsland, Vector3.right, Loc.T("Zıp Adası"), FerryPrice));
                return;
            }
            if (slow && Util.FlatDist(pp, City.FerryIsland) < 14f)
            {
                if (GUI.Button(br, Loc.T("FERİBOT: LİMAN") + "  " + Util.Money(FerryPrice), bs)) Res(g, g.StartFerry(City.FerryMain, Vector3.left, Loc.T("Liman Kasabası"), FerryPrice));
                return;
            }
            // oto yikama
            if (g.inCar && slow && washT < 0f && Util.FlatDist(pp, City.WashIn - Vector3.forward * 10f) < 14f)
            {
                if (GUI.Button(br, Loc.T("YIKAT") + "  " + Util.Money(WashPrice), bs))
                {
                    if (g.money < WashPrice) g.Message(Loc.T("Yetersiz Cenox!"), 2f);
                    else { g.money -= WashPrice; washT = 0f; }
                }
                return;
            }
            // drive-thru
            if (g.inCar && slow && Util.FlatDist(pp, City.ThruWindow) < 6f)
            {
                if (!thruOpen) { if (GUI.Button(br, Loc.T("SİPARİŞ VER (Ceyo Burger)"), bs)) thruOpen = true; return; }
                Rect m = new Rect(W * 0.5f - 260 * S, Screen.height * 0.22f, 520 * S, (Menu.Length + 1) * 70 * S + 20 * S);
                GUI.color = new Color(0, 0, 0, 0.8f); GUI.DrawTexture(m, Texture2D.whiteTexture); GUI.color = Color.white;
                for (int i = 0; i < Menu.Length; i++)
                {
                    if (GUI.Button(new Rect(m.x + 10 * S, m.y + 10 * S + i * 70 * S, m.width - 20 * S, 62 * S), Loc.T(Menu[i]) + "  " + Util.Money(MenuPrice[i]) + "  (+" + MenuHeal[i] + " " + Loc.T("can") + ")", bs))
                    {
                        if (g.money < MenuPrice[i]) g.Message(Loc.T("Yetersiz Cenox!"), 2f);
                        else { g.money -= MenuPrice[i]; g.health = Mathf.Min(100f, g.health + MenuHeal[i]); g.Message(Loc.T("Afiyet olsun!"), 2f); Sfx.UI(Sfx.cash, 0.6f); }
                    }
                }
                if (GUI.Button(new Rect(m.x + 10 * S, m.y + 10 * S + Menu.Length * 70 * S, m.width - 20 * S, 62 * S), Loc.T("KAPAT"), bs)) thruOpen = false;
                return;
            }
            thruOpen = false;
        }

        static void Res(Game g, string r) { if (r != null) g.Message(r, 2.5f); }
    }
}
