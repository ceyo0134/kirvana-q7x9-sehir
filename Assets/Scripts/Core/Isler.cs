using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Meslekler (telefon > Isler): taksi soforlugu, otobus soforlugu, cekici, tir ile yuk tasima.
    /// Is araci oyuncunun yanina gelir; hedefler GPS'te gorunur, her teslimatta Cenox kazanilir.
    /// </summary>
    public class Isler : MonoBehaviour
    {
        public static Isler I;
        public enum Job { None, Taksi, Otobus, Cekici, Tir }
        public static readonly string[] Names = { "", "Taksi şoförlüğü", "Otobüs şoförlüğü", "Çekici", "Tır ile yük taşıma" };
        public static readonly string[] Descs =
        {
            "",
            "Yolcuyu al, gideceği yere bırak. Yol uzadıkça kazanç artar, hızlı olursan bahşiş.",
            "Şehir hattındaki 8 durağı sırayla gez. Her durakta dur, yolcular binsin.",
            "Bozulan arabayı bul, kasaya bağla, tamirciye ya da hurdacıya götür.",
            "Limandaki depodan yükü al, uzak bir yere teslim et. En çok kazandıran iş.",
        };
        public Job job;
        public int stage, earned, done;
        Vehicle jobCar, towed;
        Vector3 target;
        float radius = 7f, stopT, startT, legDist;
        readonly List<Vector3> stops = new List<Vector3>();
        string destName = "";
        public string status = "";
        float awayT;
        string objText = "";

        void Awake() { I = this; }

        public string Start_(Job j)
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Phone && g.state != GameState.Playing) return "Şimdi olmaz.";
            if (job != Job.None) return "Önce şu anki işi bırak.";
            if (Online.InRoom) return "Meslekler online odada kapalı.";
            if ((Story.I != null && Story.I.active) || (Missions.I != null && (Missions.I.Busy || Missions.I.external))) return "Önce görevi bitir.";
            if (Wanted.I != null && Wanted.I.stars > 0) return "Polis seni arıyor, önce onları atlat.";
            CarDef d = j == Job.Taksi ? CarLib.Taxi : j == Job.Otobus ? CarLib.Bus : j == Job.Cekici ? OzelArac.CekiciKamyon : OzelArac.Tir;
            Vector3 from = j == Job.Tir ? City.FerryMain + new Vector3(-30f, 0f, 60f) : g.PlayerPos;
            Vector3 spot; float yaw;
            if (!Roads.FreeLaneSpot(from, 400f, Vector3.zero, out spot, out yaw)) return "Araç için yer bulunamadı.";
            if (g.inCar) g.ExitCar(true);
            jobCar = CarLib.Spawn(d, spot, yaw);
            g.EnterCar(jobCar);
            job = j; stage = 0; earned = 0; done = 0; stops.Clear();
            Missions.I.external = true;
            g.Big(Loc.T(Names[(int)j]).ToUpper(), new Color(1f, 0.85f, 0.25f), 2.2f);
            Next(g);
            return null;
        }

        public void Quit(string why = null)
        {
            if (job == Job.None) return;
            Game g = Game.I;
            if (towed != null) { Destroy(towed.gameObject); towed = null; }
            job = Job.None;
            Missions m = Missions.I;
            m.external = false; m.objective = ""; m.ClearTarget();
            if (g != null) g.Message(Loc.T(why ?? "İş bitti.") + "\n" + Loc.T("Kazanç:") + " " + Util.Money(earned), 3.5f);
            if (jobCar != null && (g == null || g.car != jobCar)) Destroy(jobCar.gameObject);
            jobCar = null;
        }

        static Vector3 RandomRoadPoint(Vector3 near, float min, float max)
        {
            for (int k = 0; k < 20; k++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(min, max);
                Vector3 q = near + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                if (!City.InWorld(q, -60f) || City.OnIsland(q)) continue;
                Vector3 p, dir; float hw;
                if (Roads.Nearest(q, 120f, out p, out dir, out hw, true)) { p += new Vector3(dir.z, 0, -dir.x) * (hw * 0.6f); p.y = Roads.GroundAt(p); return p; }
            }
            return near + Vector3.forward * 100f;
        }

        void SetT(Vector3 p, float r, string obj)
        {
            target = p; radius = r;
            Missions.I.SetTarget(p, r);
            objText = Loc.T(obj);
            Missions.I.objective = objText;
            stopT = 0f;
        }

        void Next(Game g)
        {
            Vector3 pp = g.PlayerPos;
            switch (job)
            {
                case Job.Taksi:
                    if (stage % 2 == 0) SetT(RandomRoadPoint(pp, 200f, 600f), 7f, "Yolcuyu al (yanında dur)");
                    else { Vector3 d = RandomRoadPoint(pp, 400f, 1300f); legDist = Util.FlatDist(pp, d); startT = Time.time; SetT(d, 7f, "Yolcuyu gideceği yere bırak"); }
                    break;
                case Job.Otobus:
                    if (stops.Count == 0)
                    {
                        // sehir icinde 8 durak: kaldirim kenari
                        for (int i = 0; i < 8; i++)
                        {
                            int a = 1 + (i * 3) % 6, b = 1 + (i * 5 + 2) % 6;
                            Vector3 n = City.Node(a, b) + new Vector3(City.PITCH * 0.5f, 0f, City.ROAD_HALF - 1.6f);
                            stops.Add(n);
                        }
                    }
                    if (stage >= stops.Count) { Pay(g, 500, "Hat tamamlandı! Bonus"); stage = 0; }
                    SetT(stops[stage], 7f, Loc.T("Durak") + " " + (stage + 1) + "/8: " + Loc.T("durakta dur"));
                    break;
                case Job.Cekici:
                    if (stage % 2 == 0)
                    {
                        if (towed != null) { Destroy(towed.gameObject); towed = null; }
                        Vector3 p = RandomRoadPoint(pp, 300f, 800f);
                        Vector3 rp, rd; float hw;
                        float yaw = Roads.Nearest(p, 50f, out rp, out rd, out hw, true) ? Mathf.Atan2(rd.x, rd.z) * Mathf.Rad2Deg : 0f;
                        towed = CarLib.Spawn(CarLib.Civil[Random.Range(0, 11)], p + Vector3.up * 0.6f, yaw);
                        towed.engineOn = false; towed.health = 80f;
                        SetT(p, 10f, "Bozulan arabayı bul (yanında yavaşla)");
                    }
                    else
                    {
                        Vector3 best = pp; float bd = 1e9f;
                        if (Shops.I != null)
                            for (int i = 0; i < Shops.I.pos.Count; i++)
                                if (Shops.I.kinds[i] == ShopKind.Tamirci || Shops.I.kinds[i] == ShopKind.Hurdaci)
                                {
                                    float d = Util.FlatDist(pp, Shops.I.pos[i]);
                                    if (d < bd && d > 150f) { bd = d; best = Shops.I.pos[i]; }
                                }
                        legDist = bd; startT = Time.time;
                        SetT(best, 9f, "Arabayı tamirciye / hurdacıya götür");
                    }
                    break;
                case Job.Tir:
                    if (stage % 2 == 0) SetT(City.FerryMain + new Vector3(-40f, 0f, 90f), 12f, "Limandaki depodan yükü al");
                    else
                    {
                        Vector3[] dests = { new Vector3(-150f, 0f, -786f), City.LotCenter, City.MeetC, City.ThruC + new Vector3(40f, 0, 30f), City.FerryIsland + new Vector3(60f, 0, 0), City.GarageC + new Vector3(0, 0, 40f), City.summit };
                        string[] dn = { "Ceyo Ring", "Oto Pazarı", "Buluşma Alanı", "Ceyo Burger", "Zıp Adası", "Çok Katlı Otopark", "Dağ Zirvesi" };
                        int k = Random.Range(0, dests.Length);
                        Vector3 p, dir; float hw;
                        Vector3 d = Roads.Nearest(dests[k], 150f, out p, out dir, out hw, true) ? p : dests[k];
                        destName = dn[k];
                        legDist = Util.FlatDist(pp, d); startT = Time.time;
                        SetT(d, 14f, Loc.T("Yükü teslim et:") + " " + Loc.T(destName));
                    }
                    break;
            }
        }

        void Pay(Game g, int n, string why)
        {
            n = Mathf.Max(10, n);
            g.money += n; earned += n; done++;
            Basarim.Add("is", 1); Basarim.AddXp(15);
            g.Message(Loc.T(why) + "  +" + Util.Money(n), 2.5f);
            Sfx.UI(Sfx.cash, 0.7f);
            if (Account.I != null) Account.I.MarkDirty();
        }

        void Update()
        {
            if (job == Job.None) return;
            Game g = Game.I;
            if (g == null) return;
            if (g.state == GameState.Dead || g.state == GameState.Busted) { Quit("İş yarıda kaldı."); return; }
            if (Online.InRoom) { Quit("Online'a girdin, iş bitti."); return; }
            if (jobCar == null) { Quit("Araç kayboldu, iş bitti."); return; }
            bool inJobCar = g.inCar && g.car == jobCar;
            if (!inJobCar)
            {
                awayT += Time.deltaTime;
                Missions.I.objective = Loc.T("İş aracına geri dön") + " (" + Mathf.CeilToInt(60f - awayT) + ")";
                if (awayT > 60f) Quit("İş aracını bıraktın.");
                return;
            }
            if (awayT > 0f) { awayT = 0f; Missions.I.SetTarget(target, radius); Next(g); }
            // cekilen araba kasada
            if (job == Job.Cekici && stage % 2 == 1 && towed != null)
                towed.Teleport(jobCar.transform.TransformPoint(new Vector3(0f, 1.25f, -1.3f)), jobCar.transform.rotation);
            float dist = Util.FlatDist(jobCar.transform.position, target);
            if (dist > radius || jobCar.Speed > 2.5f) { stopT = 0f; Missions.I.objective = objText; return; }
            stopT += Time.deltaTime;
            float wait = job == Job.Otobus ? 2.5f : job == Job.Tir ? 2f : 1.2f;
            Missions.I.objective = Loc.T("Bekle...") + " " + Mathf.CeilToInt(wait - stopT);
            if (stopT < wait) return;
            switch (job)
            {
                case Job.Taksi:
                    if (stage % 2 == 0) g.Message(Loc.T("Yolcu bindi!"), 1.5f);
                    else
                    {
                        float secs = Time.time - startT, par = legDist / 14f;
                        int tip = secs < par ? Mathf.RoundToInt((par - secs) * 4f) : 0;
                        Pay(g, 150 + Mathf.RoundToInt(legDist * 0.6f) + tip, tip > 0 ? "Yolcu bırakıldı (bahşiş var!)" : "Yolcu bırakıldı");
                    }
                    break;
                case Job.Otobus: Pay(g, 120, "Yolcular indi-bindi"); break;
                case Job.Cekici:
                    if (stage % 2 == 0)
                    {
                        if (towed != null && towed.rb != null) { towed.rb.isKinematic = true; foreach (Collider c in towed.GetComponentsInChildren<Collider>()) c.enabled = false; }
                        g.Message(Loc.T("Araba kasaya bağlandı!"), 1.5f);
                    }
                    else { Pay(g, 600 + Mathf.RoundToInt(legDist * 0.8f), "Araba teslim edildi"); if (towed != null) { Destroy(towed.gameObject); towed = null; } }
                    break;
                case Job.Tir:
                    if (stage % 2 == 0) g.Message(Loc.T("Yük alındı!"), 1.5f);
                    else
                    {
                        float hp = Mathf.Clamp01((jobCar.health + 200f) / 1200f);
                        Pay(g, Mathf.RoundToInt((1500 + legDist * 1.6f) * Mathf.Lerp(0.5f, 1f, hp)), hp < 0.8f ? "Yük teslim edildi (hasarlı)" : "Yük teslim edildi");
                    }
                    break;
            }
            stage++;
            Next(g);
        }
    }
}
