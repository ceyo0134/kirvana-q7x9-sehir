using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Dyno test merkezi (beygir/tork olcumu, havali suspansiyon takma), havali suspansiyon (arabada yukselt/alcalt)
    /// ve ehliyet kursu (slalom, park, hiz siniri sinavlari).
    /// </summary>
    public class Atolye : MonoBehaviour
    {
        public static Atolye I;
        public static readonly Vector3 DynoC = new Vector3(62f, 0f, 548f);
        public static Vector3 KursC { get { return City.MeetC + new Vector3(58f, 0f, 46f); } }
        public const int DynoPrice = 500, AirPrice = 8000;

        // ---- dyno
        float dynoT = -1f;
        float hp, nm, top, zeroTo100;
        bool dynoShow;
        // ---- havali suspansiyon
        Vehicle airCar;
        Vector3[] airBase;
        float airH, airTarget;
        // ---- ehliyet
        public int kursStage;     // 0 yok, 1 slalom, 2 park, 3 hiz
        float kursT;
        readonly List<GameObject> cones = new List<GameObject>();
        readonly List<Vector3> gates = new List<Vector3>();
        int gateIdx, hits;
        Vector3 parkBox; float parkYaw;
        Vehicle kursCar;
        bool kursPanel;
        readonly List<GameObject> decor = new List<GameObject>();
        readonly List<GameObject[]> gateCones = new List<GameObject[]>();
        static readonly Color KursCol = new Color(0.3f, 0.7f, 1f);

        GameObject Decor(Vector3 p, Vector3 scale, Material m, float yaw)
        {
            GameObject o = Prims.Part(PrimitiveType.Cube, transform, p, scale, m, false);
            o.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            decor.Add(o);
            return o;
        }

        // kapi cifti: siradaki kapi yesil, digerleri turuncu
        void HighlightGate(int idx)
        {
            for (int i = 0; i < gateCones.Count; i++)
            {
                Material m = Mats.Color(i == idx ? new Color(0.2f, 0.95f, 0.35f) : i < idx ? new Color(0.5f, 0.5f, 0.5f) : new Color(1f, 0.45f, 0.05f));
                foreach (GameObject c in gateCones[i]) if (c != null) c.GetComponent<Renderer>().sharedMaterial = m;
            }
        }

        // ehliyete ozel hedef + GPS: slalom/park yol agi disinda oldugu icin dogrudan yon oku, hiz sinavi yollarda
        void KursTarget()
        {
            Missions m = Missions.I;
            if (kursStage == 1) m.SetTarget(gates[gateIdx], 3f, KursCol, true, Loc.T("Ehliyet · Slalom") + " " + (gateIdx + 1) + "/" + gates.Count);
            else if (kursStage == 2) m.SetTarget(parkBox, 1.6f, KursCol, true, Loc.T("Ehliyet · Park"));
            else if (kursStage == 3) m.SetTarget(gates[gateIdx], 7f, KursCol, false, Loc.T("Ehliyet · Hız sınavı") + " " + (gateIdx + 1) + "/" + gates.Count);
        }

        void Awake() { I = this; }

        public static bool HasAir(string model) { return PlayerPrefs.GetInt("havasusp_" + model, 0) == 1; }
        public static bool Licensed { get { return PlayerPrefs.GetInt("ehliyet", 0) == 1; } }

        void Start()
        {
            // dyno binasi ve silindirler
            Material grey = Mats.Color(new Color(0.55f, 0.57f, 0.6f)), dark = Mats.Color(new Color(0.15f, 0.15f, 0.17f), 0.6f, 0.6f), sign = Mats.Emit(new Color(0.95f, 0.3f, 0.1f), 1.2f);
            Transform t = transform;
            Prims.Part(PrimitiveType.Cube, t, DynoC + new Vector3(0, 0.02f, 0), new Vector3(14f, 0.04f, 18f), grey, false);
            Prims.Part(PrimitiveType.Cube, t, DynoC + new Vector3(-7.2f, 3f, 0), new Vector3(0.4f, 6f, 18f), grey, true);
            Prims.Part(PrimitiveType.Cube, t, DynoC + new Vector3(7.2f, 3f, 0), new Vector3(0.4f, 6f, 18f), grey, true);
            Prims.Part(PrimitiveType.Cube, t, DynoC + new Vector3(0, 6.2f, 0), new Vector3(14.8f, 0.4f, 18f), dark, true);
            Prims.Part(PrimitiveType.Cube, t, DynoC + new Vector3(0, 7f, -9f), new Vector3(8f, 1.4f, 0.2f), sign, false);
            for (int i = 0; i < 2; i++)
            {
                GameObject r = Prims.Part(PrimitiveType.Cylinder, t, DynoC + new Vector3(0, 0.08f, -1.2f + i * 0.6f), new Vector3(0.3f, 1.2f, 0.3f), dark, false);
                r.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
            // ehliyet kursu tabelasi
            Prims.Part(PrimitiveType.Cube, t, KursC + new Vector3(0, 1.6f, 0), new Vector3(0.2f, 3.2f, 0.2f), dark, true);
            Prims.Part(PrimitiveType.Cube, t, KursC + new Vector3(0, 3.6f, 0), new Vector3(3.6f, 1.4f, 0.2f), Mats.Emit(new Color(0.2f, 0.6f, 1f), 1.2f), false);
            // uzaktan gorunen isik huzmesi + buyuk tabela
            Prims.Part(PrimitiveType.Cylinder, t, KursC + new Vector3(0, 40f, 0), new Vector3(1.2f, 40f, 1.2f), Mats.Emit(new Color(0.2f, 0.6f, 1f), 1.5f), false);
            Prims.Part(PrimitiveType.Cube, t, KursC + new Vector3(0, 6.5f, 0), new Vector3(9f, 3f, 0.4f), Mats.Emit(new Color(0.2f, 0.6f, 1f), 1.2f), false);
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            Air(g);
            Dyno(g);
            Kurs(g);
        }

        // ---------------------------------------------------------------- havali suspansiyon
        void Air(Game g)
        {
            Vehicle v = g.inCar ? g.car : null;
            if (v != airCar)
            {
                airCar = v; airH = 0f; airTarget = 0f;
                airBase = v != null ? (Vector3[])v.wheelPos.Clone() : null;
            }
            if (v == null || airBase == null || v.def == null || !HasAir(v.def.model)) return;
            airH = Mathf.MoveTowards(airH, airTarget, Time.deltaTime * 0.12f);
            for (int i = 0; i < 4 && i < airBase.Length; i++) v.wheelPos[i] = airBase[i] + Vector3.up * (-airH);
        }

        public void AirStep(float d)
        {
            float old = airTarget;
            airTarget = Mathf.Clamp(airTarget + d, -0.06f, 0.1f);   // pozitif = alcalt
            if (old != airTarget && Sfx.pass != null) Sfx.UI(Sfx.pass, 0.3f);
        }

        // ---------------------------------------------------------------- dyno
        void Dyno(Game g)
        {
            if (dynoT < 0f) return;
            Vehicle v = g.car;
            if (v == null || !g.inCar) { dynoT = -1f; return; }
            dynoT += Time.deltaTime;
            v.Teleport(DynoC + new Vector3(0, 0.5f, 0), Quaternion.identity);
            if (v.rb != null) { v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero; }
            if (dynoT > 6f) { dynoT = -1f; dynoShow = true; }
        }

        void Measure(Vehicle v)
        {
            CarDef d = v.def;
            float kw = d.mass * d.accel * d.maxSpeed * 0.25f / 1000f;
            hp = kw * 1.341f;
            nm = kw * 1000f / (5200f * 2f * Mathf.PI / 60f);
            top = d.maxSpeed * 3.6f;
            zeroTo100 = Mathf.Clamp(27.8f / (d.accel * 0.62f), 2.2f, 25f);
        }

        // ---------------------------------------------------------------- ehliyet kursu
        void ClearCones()
        {
            foreach (GameObject c in cones) if (c != null) Destroy(c);
            cones.Clear(); gates.Clear(); gateCones.Clear();
            foreach (GameObject d in decor) if (d != null) Destroy(d);
            decor.Clear();
        }

        GameObject Cone(Vector3 p)
        {
            GameObject c = Prims.Part(PrimitiveType.Cylinder, transform, p + Vector3.up * 0.4f, new Vector3(0.45f, 0.4f, 0.45f), Mats.Color(new Color(1f, 0.45f, 0.05f)), false);
            cones.Add(c);
            return c;
        }

        public string StartKurs()
        {
            Game g = Game.I;
            if (kursStage != 0) return null;
            if (Online.InRoom) return "Ehliyet kursu online odada kapalı.";
            if ((Missions.I != null && (Missions.I.Busy || Missions.I.external)) || (Isler.I != null && Isler.I.job != Isler.Job.None)) return "Önce görevi / işi bitir.";
            Vector3 spot = City.MeetC + new Vector3(-60f, 0.6f, 10f);
            if (g.inCar) g.ExitCar(true);
            kursCar = CarLib.Spawn(CarLib.Find("t_kompakt") ?? CarLib.Civil[0], spot, 90f);
            g.EnterCar(kursCar);
            Missions.I.external = true;
            BeginSlalom();
            return null;
        }

        void BeginSlalom()
        {
            ClearCones();
            kursStage = 1; kursT = 45f; gateIdx = 0; hits = 0;
            Material white = Mats.Color(new Color(0.95f, 0.95f, 0.95f)), yel = Mats.Color(new Color(1f, 0.85f, 0.1f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 c = City.MeetC + new Vector3(-40f + i * 14f, 0f, (i % 2 == 0 ? 4f : 16f));
                GameObject a = Cone(c + new Vector3(0, 0, -3f)), b = Cone(c + new Vector3(0, 0, 3f));
                gateCones.Add(new[] { a, b });
                gates.Add(c);
                // kapi sirasini gosteren zemin cizgisi
                Decor(c + new Vector3(0, 0.05f, 0), new Vector3(0.35f, 0.03f, 6f), yel, 0f);
            }
            // baslangic cizgisi ve noktali yol cizgisi
            Vector3 s0 = City.MeetC + new Vector3(-60f, 0.05f, 10f);
            Decor(s0 + new Vector3(4f, 0, 0), new Vector3(0.6f, 0.03f, 8f), white, 0f);
            Vector3 prev = s0 + new Vector3(4f, 0, 0);
            for (int i = 0; i < gates.Count; i++)
            {
                Vector3 to = new Vector3(gates[i].x, 0.05f, gates[i].z);
                float dist = Vector3.Distance(prev, to);
                int n = Mathf.Max(1, (int)(dist / 3f));
                float yaw = Mathf.Atan2(to.x - prev.x, to.z - prev.z) * Mathf.Rad2Deg;
                for (int k = 0; k < n; k++) Decor(Vector3.Lerp(prev, to, (k + 0.5f) / n), new Vector3(0.25f, 0.03f, 1.4f), white, yaw);
                prev = to;
            }
            HighlightGate(0);
            KursTarget();
            Missions.I.objective = Loc.T("Ehliyet 1/3: Slalom - turuncu kapılardan geç");
        }

        void BeginPark()
        {
            ClearCones();
            kursStage = 2; kursT = 60f;
            parkBox = City.MeetC + new Vector3(30f, 0f, 60f); parkYaw = 0f;
            Cone(parkBox + new Vector3(-1.6f, 0, -3f)); Cone(parkBox + new Vector3(1.6f, 0, -3f));
            Cone(parkBox + new Vector3(-1.6f, 0, 3f)); Cone(parkBox + new Vector3(1.6f, 0, 3f));
            // boyali park yeri: beyaz cizgiler + yesil dolgu
            Material white = Mats.Color(new Color(0.95f, 0.95f, 0.95f));
            Decor(parkBox + new Vector3(0, 0.04f, 0), new Vector3(3.2f, 0.02f, 6f), Mats.Fade(new Color(0.2f, 0.9f, 0.4f, 0.35f)), 0f);
            Decor(parkBox + new Vector3(-1.7f, 0.05f, 0), new Vector3(0.12f, 0.03f, 6.2f), white, 0f);
            Decor(parkBox + new Vector3(1.7f, 0.05f, 0), new Vector3(0.12f, 0.03f, 6.2f), white, 0f);
            Decor(parkBox + new Vector3(0, 0.05f, 3.1f), new Vector3(3.5f, 0.03f, 0.12f), white, 0f);
            Decor(parkBox + new Vector3(0, 0.05f, -3.1f), new Vector3(3.5f, 0.03f, 0.12f), white, 0f);
            KursTarget();
            Missions.I.objective = Loc.T("Ehliyet 2/3: Arabayı konilerin arasına düz park et ve dur");
        }

        void BeginSpeed()
        {
            ClearCones();
            kursStage = 3; kursT = 120f; gateIdx = 0;
            gates.Add(City.Node(1, 3) + new Vector3(City.PITCH * 0.5f, 0f, 2f));
            gates.Add(City.Node(2, 4) + new Vector3(2f, 0f, City.PITCH * 0.5f));
            gates.Add(City.MeetC + new Vector3(0f, 0f, 20f));
            KursTarget();
            Missions.I.objective = Loc.T("Ehliyet 3/3: 50 km/s'yi geçmeden noktalara git");
        }

        void EndKurs(bool pass, string why)
        {
            Game g = Game.I;
            ClearCones();
            kursStage = 0;
            Missions.I.external = false; Missions.I.objective = ""; Missions.I.ClearTarget();
            if (pass)
            {
                bool first = !Licensed;
                PlayerPrefs.SetInt("ehliyet", 1); PlayerPrefs.Save();
                if (first) { g.money += 5000; if (Account.I != null) Account.I.MarkDirty(); }
                g.Big(Loc.T("EHLİYETİ ALDIN!"), new Color(0.3f, 0.9f, 0.4f), 3f);
                g.Message(first ? Loc.T("Ödül:") + " " + Util.Money(5000) : Loc.T("Tekrar geçtin, tebrikler!"), 3f);
            }
            else g.Message(Loc.T("Sınavdan kaldın:") + " " + Loc.T(why), 3f);
            if (kursCar != null && g.car != kursCar) Destroy(kursCar.gameObject);
            kursCar = null;
        }

        void Kurs(Game g)
        {
            if (kursStage == 0) return;
            if (g.state == GameState.Dead || Online.InRoom) { EndKurs(false, "sınav yarıda kaldı"); return; }
            if (!g.inCar || g.car != kursCar) { EndKurs(false, "arabadan indin"); return; }
            Vehicle v = kursCar;
            kursT -= Time.deltaTime;
            Missions.I.timeLeft = kursT;
            if (kursT <= 0f) { EndKurs(false, "süre doldu"); return; }
            Vector3 p = v.transform.position;
            foreach (GameObject c in cones)
                if (c != null && c.activeSelf && Util.FlatDist(c.transform.position, p) < 1.3f) { c.SetActive(false); hits++; }
            if (kursStage == 1)
            {
                if (hits > 1) { EndKurs(false, "konilere çarptın"); return; }
                if (Util.FlatDist(p, gates[gateIdx]) < 3f)
                {
                    gateIdx++;
                    if (gateIdx >= gates.Count) { BeginPark(); return; }
                    HighlightGate(gateIdx);
                    KursTarget();
                    Sfx.UI(Sfx.pass, 0.6f);
                }
            }
            else if (kursStage == 2)
            {
                if (hits > 0) { EndKurs(false, "konilere çarptın"); return; }
                float ang = Mathf.Abs(Mathf.DeltaAngle(v.transform.eulerAngles.y, parkYaw));
                ang = Mathf.Min(ang, 180f - ang);
                if (Util.FlatDist(p, parkBox) < 1.2f && ang < 12f && v.Speed < 0.3f) BeginSpeed();
            }
            else if (kursStage == 3)
            {
                if (v.Speed * 3.6f > 55f) { EndKurs(false, "hız sınırını aştın"); return; }
                if (Util.FlatDist(p, gates[gateIdx]) < 7f)
                {
                    gateIdx++;
                    if (gateIdx >= gates.Count) { EndKurs(true, null); return; }
                    KursTarget();
                    Sfx.UI(Sfx.pass, 0.6f);
                }
            }
        }

        // ---------------------------------------------------------------- dugmeler
        GUIStyle bs, ls;

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing || Hud.hideAll) return;
            float S = Screen.height / 720f, W = Screen.width, H = Screen.height;
            if (bs == null || bs.fontSize != (int)(20 * S * Ayarlar.TextScale))
            {
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(20 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold };
                ls = new GUIStyle(GUI.skin.label) { fontSize = (int)(20 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            }
            Vehicle v = g.inCar ? g.car : null;
            // havali suspansiyon dugmeleri
            if (v != null && v.def != null && HasAir(v.def.model) && dynoT < 0f)
            {
                Rect up = new Rect(W - 470 * S, H - 200 * S, 64 * S, 56 * S), dn = new Rect(W - 470 * S, H - 140 * S, 64 * S, 56 * S);
                airBtns = new Rect(up.x, up.y, up.width, up.height * 2 + 4 * S);
                if (GUI.Button(up, "▲", bs)) AirStep(-0.03f);
                if (GUI.Button(dn, "▼", bs)) AirStep(0.03f);
            }
            else airBtns = new Rect(-1, -1, 0, 0);
            Rect br = new Rect(W * 0.5f - 230 * S, H * 0.62f, 460 * S, 70 * S);
            // dyno sonucu
            if (dynoShow)
            {
                Hud.FareGerek();
                Rect r = new Rect(W * 0.5f - 300 * S, H * 0.16f, 600 * S, 380 * S);
                GUI.color = new Color(0, 0, 0, 0.85f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 20 * S, r.y + 10 * S, r.width, 40 * S), Loc.T("DYNO SONUCU") + " · " + (v != null ? v.def.name : ""), ls);
                // guc egrisi
                Rect gr = new Rect(r.x + 20 * S, r.y + 60 * S, r.width - 40 * S, 160 * S);
                GUI.color = new Color(1, 1, 1, 0.1f); GUI.DrawTexture(gr, Texture2D.whiteTexture);
                for (int i = 0; i < 60; i++)
                {
                    float u = i / 59f, pw = Mathf.Sin(u * Mathf.PI * 0.85f + 0.2f) * (0.75f + 0.25f * u);
                    float tq = Mathf.Sin(u * Mathf.PI * 0.75f + 0.45f);
                    GUI.color = new Color(1f, 0.45f, 0.1f); GUI.DrawTexture(new Rect(gr.x + u * gr.width, gr.yMax - pw * gr.height, 5 * S, 5 * S), Texture2D.whiteTexture);
                    GUI.color = new Color(0.3f, 0.7f, 1f); GUI.DrawTexture(new Rect(gr.x + u * gr.width, gr.yMax - tq * gr.height * 0.85f, 4 * S, 4 * S), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
                float y = gr.yMax + 14 * S;
                GUI.Label(new Rect(r.x + 20 * S, y, r.width, 30 * S), Loc.T("Güç:") + " " + Mathf.RoundToInt(hp) + " " + Loc.T("beygir") + "   " + Loc.T("Tork:") + " " + Mathf.RoundToInt(nm) + " Nm", ls); y += 34 * S;
                GUI.Label(new Rect(r.x + 20 * S, y, r.width, 30 * S), "0-100 km/s: " + zeroTo100.ToString("0.0") + " sn   " + Loc.T("Azami:") + " " + Mathf.RoundToInt(top) + " km/s", ls); y += 44 * S;
                if (GUI.Button(new Rect(r.x + 20 * S, y, r.width - 40 * S, 56 * S), Loc.T("TAMAM"), bs)) dynoShow = false;
                return;
            }
            if (dynoT >= 0f)
            {
                GUI.Label(new Rect(W * 0.5f - 200 * S, H * 0.25f, 400 * S, 40 * S), Loc.T("Dyno ölçüyor...") + " " + Mathf.RoundToInt(1000 + dynoT * 1200) + " rpm", ls);
                return;
            }
            Vector3 pp = g.PlayerPos;
            if (v != null && v.Speed < 2f && Util.FlatDist(pp, DynoC) < 7f)
            {
                Hud.DugmeVar();
                if (GUI.Button(br, Loc.T("DYNO TESTİ") + "  " + Util.Money(DynoPrice), bs))
                {
                    if (g.money < DynoPrice) g.Message(Loc.T("Yetersiz Cenox!"), 2f);
                    else { g.money -= DynoPrice; Measure(v); dynoT = 0f; v.throttle = 1f; }
                }
                if (!HasAir(v.def.model) && GUI.Button(new Rect(br.x, br.yMax + 10 * S, br.width, br.height), Loc.T("HAVALI SÜSPANSİYON TAK") + "  " + Util.Money(AirPrice), bs))
                {
                    if (!v.owned) g.Message(Loc.T("Sadece kendi arabana takabilirsin."), 2.5f);
                    else if (g.money < AirPrice) g.Message(Loc.T("Yetersiz Cenox!"), 2f);
                    else { g.money -= AirPrice; PlayerPrefs.SetInt("havasusp_" + v.def.model, 1); PlayerPrefs.Save(); airCar = null; g.Message(Loc.T("Havalı süspansiyon takıldı! ▲▼ ile yükselt / alçalt."), 3f); }
                }
                return;
            }
            if (kursStage == 0 && Util.FlatDist(pp, KursC) < 14f)
            {
                Hud.DugmeVar();
                if (GUI.Button(br, Licensed ? Loc.T("EHLİYET SINAVINI TEKRARLA") : Loc.T("EHLİYET KURSU (bedava)"), bs)) { string r = StartKurs(); if (r != null) g.Message(r, 2.5f); }
            }
        }

        public static Rect airBtns = new Rect(-1, -1, 0, 0);
    }
}
