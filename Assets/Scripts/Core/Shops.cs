using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public enum ShopKind { Galeri, Tamirci, Silahci, Hurdaci, Cekici, Modifiye, Garaj, Pazar }

    /// <summary>Para harcanan yerler: galeri, tamirci (polisi sifirlar), silahci, hurdaci (araba sat).</summary>
    public class Shops : MonoBehaviour
    {
        public static Shops I;
        public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<ShopKind> kinds = new List<ShopKind>();
        readonly List<Vector3> spawnPos = new List<Vector3>();
        readonly List<float> spawnYaw = new List<float>();
        public int open = -1;
        int lastClosed = -1;
        float sellCd;
        public static readonly string[] Names = { "GALERİ", "TAMİRCİ", "SİLAHÇI", "HURDACI", "ÇEKİCİ", "MODİFİYE", "GARAJ", "OTO PAZARI" };
        public static readonly Color[] Colors = { new Color(0.3f, 0.85f, 1f), new Color(1f, 0.55f, 0.1f), new Color(0.85f, 0.2f, 0.2f), new Color(0.6f, 0.6f, 0.6f), new Color(1f, 0.85f, 0.15f), new Color(0.85f, 0.3f, 1f), new Color(0.35f, 0.9f, 0.55f), new Color(1f, 0.45f, 0.7f) };
        public static bool AnyMode(ShopKind k) { return k == ShopKind.Garaj || k == ShopKind.Pazar; }   // yaya ya da arabayla girilir
        public int GarageIndex(int marker) { int n = 0; for (int k = 0; k < marker && k < kinds.Count; k++) if (kinds[k] == ShopKind.Garaj) n++; return n; }
        public void SuppressReopen(Vector3 p) { int b = -1; float bd = 30f; for (int k = 0; k < pos.Count; k++) { float d = Util.FlatDist(pos[k], p); if (d < bd) { bd = d; b = k; } } lastClosed = b; }

        void Awake() { I = this; }

        public bool NeedsCar(ShopKind k) { return k == ShopKind.Tamirci || k == ShopKind.Hurdaci || k == ShopKind.Modifiye; }

        public void Init()
        {
            float c = City.CURB;
            // Galeri: blok (2,3) kuzey kaldirimi; araba kuzeydeki yolda dogar
            Add(ShopKind.Galeri, new Vector3(City.BC(2) + 10f, c, City.BC(3) + 30.3f), new Vector3(City.BC(2) + 10f, 0.4f, City.R(4) - 5.25f), 90f);
            // Tamirci (Baran'in garaji): blok (4,1) bati yolu
            Add(ShopKind.Tamirci, new Vector3(City.R(4) + 5.25f, 0f, City.BC(1) + 6f), Vector3.zero, 0f);
            Add(ShopKind.Tamirci, new Vector3(City.R(2) - 5.25f, 0f, City.BC(5) - 6f), Vector3.zero, 0f);
            // Silahci: blok (3,5) guney kaldirimi
            Add(ShopKind.Silahci, new Vector3(City.BC(3) - 8f, c, City.BC(5) - 30.3f), Vector3.zero, 0f);
            Add(ShopKind.Silahci, new Vector3(City.BC(5) + 30.3f, c, City.BC(1) + 8f), Vector3.zero, 0f);
            // Hurdaci: blok (6,3) dogu yolu
            Add(ShopKind.Hurdaci, new Vector3(City.R(6) + 5.25f, 0f, City.BC(3) + 10f), Vector3.zero, 0f);
            // Modifiye: iki garaj (blok ortalarinda, yolun kenari)
            Add(ShopKind.Modifiye, new Vector3(City.R(2) + 5.25f, 0f, City.BC(2) + 8f), Vector3.zero, 0f);
            Add(ShopKind.Modifiye, new Vector3(City.R(5) - 5.25f, 0f, City.BC(4) - 8f), Vector3.zero, 0f);
            // Cekici: baslangic yakini kaldirim; satin alinan arabalar burada listelenir, secince yanina gelir
            Add(ShopKind.Cekici, new Vector3(City.BC(3) + 16f, c, City.BC(3) - 30.3f), Vector3.zero, 0f);
            // sehir disi: Liman Kasabasi tamircisi ve pist garaji
            Add(ShopKind.Tamirci, new Vector3(City.TownR(2) + 3f, 0f, City.TownZ(2) - 16f), Vector3.zero, 0f);
            Add(ShopKind.Tamirci, new Vector3(-60f, 0f, -783f), Vector3.zero, 0f);
            // garajlar (satin alinir) ve online oto pazari
            Add(ShopKind.Garaj, new Vector3(City.R(1) + 5.25f, 0f, City.BC(1) + 10f), Vector3.zero, 0f);
            Add(ShopKind.Garaj, new Vector3(City.TownR(1) - 3f, 0f, City.TownZ(2) - 16f), Vector3.zero, 0f);
            Add(ShopKind.Garaj, new Vector3(-39f + 3.5f, 0f, 520f), Vector3.zero, 0f);
        }

        readonly List<GameObject[]> markers = new List<GameObject[]>();

        void Add(ShopKind k, Vector3 p, Vector3 sp, float yaw)
        {
            pos.Add(p); kinds.Add(k); spawnPos.Add(sp); spawnYaw.Add(yaw);
            Color col = Colors[(int)k];
            float r = NeedsCar(k) || AnyMode(k) ? 4.5f : 1.6f;
            GameObject g = Prims.Part(PrimitiveType.Cylinder, transform, p + Vector3.up * 0.06f, new Vector3(r * 2f, 0.05f, r * 2f), Mats.Fade(new Color(col.r, col.g, col.b, 0.45f)));
            g.name = "dukkan_" + Names[(int)k];
            GameObject pole = Prims.Part(PrimitiveType.Cylinder, transform, p + Vector3.up * 1.4f, new Vector3(0.08f, 1.4f, 0.08f), Mats.Color(new Color(0.2f, 0.2f, 0.22f)));
            GameObject sign = Prims.Part(PrimitiveType.Cube, transform, p + Vector3.up * 3f, new Vector3(1.4f, 0.8f, 0.12f), Mats.Emit(col, 1.4f));
            markers.Add(new[] { g, pole, sign });
        }

        /// <summary>Dukkan isaretini gizle/goster (modifiye dukkaninda araba net gorunsun diye).</summary>
        public void ShowMarker(int i, bool on)
        {
            if (i < 0 || i >= markers.Count) return;
            foreach (GameObject g in markers[i]) if (g != null) g.SetActive(on);
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing) return;
            sellCd -= Time.deltaTime;
            Vector3 pp = g.PlayerPos;
            for (int i = 0; i < pos.Count; i++)
            {
                float d = Util.FlatDist(pos[i], pp);
                if (lastClosed == i) { if (d > 7f) lastClosed = -1; continue; }
                bool need = NeedsCar(kinds[i]), any = AnyMode(kinds[i]);
                float r = need || any ? 4.5f : 1.8f;
                bool ok = any ? (!g.inCar || (g.car != null && g.car.Speed < 5f)) : ((!need || (g.inCar && g.car != null && g.car.Speed < 5f)) && (need || !g.inCar));
                if (d < r && ok)
                {
                    open = i;
                    if (g.inCar && g.car != null) { g.car.throttle = 0; g.car.brake = 1; }
                    g.SetState(GameState.Shop);
                    if (kinds[i] == ShopKind.Modifiye) { ModShop.Begin(g.car); ShowMarker(i, false); }
                    Sfx.UI(Sfx.pickup, 0.5f);
                    return;
                }
            }
        }

        void LateUpdate()
        {
            if (ModShop.active) { DecalStudio.Tick(); ModShop.CamTick(Time.unscaledDeltaTime); }
            if (galCar != null && open >= 0) GalleryCam(Time.unscaledDeltaTime);
        }

        // ---------------------------------------------------------------- galeri vitrini: secilen araba donen platformda
        public static readonly Vector3 Showroom = new Vector3(-905f, 0f, -405f);
        GameObject stage;
        public Vehicle galCar;
        public CarDef galDef;
        public float galYaw, galUserYaw, galUserPitch;

        void BuildStage()
        {
            if (stage != null) return;
            stage = new GameObject("galeri_vitrin");
            Vector3 c = Showroom;
            Prims.Part(PrimitiveType.Cylinder, stage.transform, c + new Vector3(0f, 0.08f, 0f), new Vector3(11f, 0.08f, 11f), Mats.Color(new Color(0.16f, 0.17f, 0.2f), 0.5f, 0.85f), true);
            Prims.Part(PrimitiveType.Cylinder, stage.transform, c + new Vector3(0f, 0.03f, 0f), new Vector3(13f, 0.03f, 13f), Mats.Emit(new Color(0.85f, 0.3f, 1f), 1.2f));
            Material wall = Mats.Color(new Color(0.9f, 0.9f, 0.92f), 0f, 0.2f);
            Prims.Part(PrimitiveType.Cube, stage.transform, c + new Vector3(0f, 4f, 12f), new Vector3(30f, 8f, 0.4f), wall);
            Prims.Part(PrimitiveType.Cube, stage.transform, c + new Vector3(-12f, 4f, 0f), new Vector3(0.4f, 8f, 30f), wall);
            Prims.Part(PrimitiveType.Cube, stage.transform, c + new Vector3(12f, 4f, 0f), new Vector3(0.4f, 8f, 30f), wall);
            Prims.Part(PrimitiveType.Cube, stage.transform, c + new Vector3(0f, 0.01f, 0f), new Vector3(30f, 0.02f, 30f), Mats.Color(new Color(0.75f, 0.76f, 0.8f), 0f, 0.6f));
        }

        public void GalleryShow(CarDef d)
        {
            Game g = Game.I;
            if (d == null || g == null) return;
            BuildStage();
            if (galCar != null) Destroy(galCar.gameObject);
            galDef = d;
            galCar = CarLib.Spawn(d, Showroom + Vector3.up * 0.25f, galYaw);
            galCar.remote = true;
            galCar.rb.isKinematic = true;
            galCar.lodPinned = true;
            LODGroup lg = galCar.GetComponent<LODGroup>();
            if (lg != null) lg.ForceLOD(0);
            if (Owned(d.model)) CarMods.ApplySaved(galCar);
            if (g.rig != null) g.rig.manual = true;
        }

        void GalleryCam(float dt)
        {
            Game g = Game.I;
            if (g == null || g.cam == null || galCar == null) return;
            galYaw += dt * 14f;
            galCar.transform.rotation = Quaternion.Euler(0f, galYaw, 0f);
            float dist = galCar.length * 0.95f + 2.6f;
            Quaternion q = Quaternion.Euler(10f + galUserPitch, 215f + galUserYaw, 0f);
            Vector3 tgt = Showroom + Vector3.up * 0.75f;
            Vector3 p = tgt + q * Vector3.back * dist;
            g.cam.transform.position = p;
            float vf = g.cam.fieldOfView * Mathf.Deg2Rad * 0.5f, hf = Mathf.Atan(Mathf.Tan(vf) * g.cam.aspect);
            float off = Mathf.Atan((0.5f - 0.3f) * 2f * Mathf.Tan(hf)) * Mathf.Rad2Deg;
            g.cam.transform.rotation = Quaternion.LookRotation(tgt - p) * Quaternion.Euler(0f, off, 0f);
        }

        void GalleryEnd()
        {
            if (galCar != null) Destroy(galCar.gameObject);
            galCar = null; galDef = null;
            Game g = Game.I;
            if (g != null && g.rig != null && !ModShop.active) { g.rig.manual = false; g.rig.SnapBehind(); }
        }

        public void Close()
        {
            GalleryEnd();
            if (ModShop.active) { ModShop.End(); ShowMarker(open, true); }
            lastClosed = open;
            open = -1;
            Game.I.SetState(GameState.Playing);
        }

        public ShopKind OpenKind { get { return kinds[Mathf.Max(0, open)]; } }

        public static bool Owned(string model) { return PlayerPrefs.GetInt("own_" + model, (model == CarLib.Starter.model || model == "g_stanier") ? 1 : 0) == 1; }

        /// <summary>Sahip olunan arabalar (liste: fiyata gore).</summary>
        public static List<CarDef> OwnedCars()
        {
            List<CarDef> l = new List<CarDef>();
            foreach (CarDef d in CarLib.Heroes) if (Owned(d.model)) l.Add(d);
            foreach (CarDef d in CarLib.Civil) if (Owned(d.model)) l.Add(d);
            foreach (CarDef d in OzelArac.All) if (Owned(d.model)) l.Add(d);
            foreach (SuperAv.Av a in SuperAv.Avlar) if (Owned(a.def.model)) l.Add(a.def);
            l.Sort((a, b) => b.price.CompareTo(a.price));
            return l;
        }

        public void Track(Vehicle v) { if (v != null && v.def != null) called[v.def.model] = v; }

        readonly Dictionary<string, Vehicle> called = new Dictionary<string, Vehicle>();

        // oyuncunun yakininda, yolun kenarinda bos bir park yeri bul
        bool FindSpot(out Vector3 spot, out float yaw)
        {
            Game g = Game.I;
            Vector3 pp = g.PlayerPos;
            Vector3 f = g.inCar && g.car != null ? Util.Flat(g.car.transform.forward) : Util.Flat(g.player.transform.forward);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            f.Normalize();
            float[] dists = { 10f, 15f, 22f, 30f, 40f, 55f };
            float[] angs = { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 180f };
            foreach (float dist in dists)
                foreach (float a in angs)
                {
                    Vector3 c = pp + Quaternion.Euler(0, a, 0) * f * dist;
                    if (!City.OnRoad(c)) continue;
                    int ix = City.NearestIndex(c.x), iz = City.NearestIndex(c.z);
                    float dx = c.x - City.R(ix), dz = c.z - City.R(iz);
                    bool alongZ = Mathf.Abs(dx) < Mathf.Abs(dz);
                    // kavsakta degil, duz yol kesitinde olmali
                    float other = alongZ ? Mathf.Abs(dz) : Mathf.Abs(dx);
                    if (other < City.ROAD_HALF + 6f) continue;
                    Vector3 p;
                    Vector3 dir;
                    if (alongZ) { p = new Vector3(City.R(ix) + (dx >= 0 ? 5.25f : -5.25f), 0.5f, c.z); dir = Vector3.forward; }
                    else { p = new Vector3(c.x, 0.5f, City.R(iz) + (dz >= 0 ? 5.25f : -5.25f)); dir = Vector3.right; }
                    if (Vector3.Dot(dir, f) < 0f) dir = -dir;
                    if (!Util.Free(p, 2.8f)) continue;
                    spot = p;
                    yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    return true;
                }
            // sehir disi (otoban, dag, kasaba...): en yakin yolun sag seridi
            if (Roads.FreeLaneSpot(pp, 120f, f, out spot, out yaw)) return true;
            // yol yok ya da dolu: oyuncunun hemen yanina (on/yan/arka) birak
            float[] side = { 90f, -90f, 0f, 180f, 45f, -45f };
            foreach (float dist in new[] { 5f, 8f, 12f })
                foreach (float a in side)
                {
                    Vector3 c = pp + Quaternion.Euler(0, a, 0) * f * dist;
                    c.y = Roads.GroundAt(c) + 0.5f;
                    if (Mathf.Abs(c.y - 0.5f - pp.y) > 3f) continue;      // ucurum / duvar ustu degil
                    if (!Util.Free(c, 2.6f)) continue;
                    spot = c;
                    yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                    return true;
                }
            spot = Vector3.zero; yaw = 0f;
            return false;
        }

        /// <summary>Cekici / telefon: sahip olunan arabayi oyuncunun yanina getirir (ucretsiz).</summary>
        public string CallCar(CarDef d)
        {
            Game g = Game.I;
            if (!Owned(d.model)) return "Bu araba senin değil.";
            if (g.inCar && g.car != null && g.car.def.model == d.model) return "Zaten bu arabadasın.";
            Vector3 sp; float yaw;
            if (!FindSpot(out sp, out yaw)) return "Yanında araba bırakacak boş yer yok, biraz açık alana çık ve tekrar dene.";
            bool scrap;
            string pay = Economy.PayRebuild(d, out scrap);
            if (pay != null) return pay;
            Vehicle old;
            if (called.TryGetValue(d.model, out old) && old != null && (old.exploded || scrap) && old != g.car) { Destroy(old.gameObject); called.Remove(d.model); old = null; }
            if (called.TryGetValue(d.model, out old) && old != null && old != g.car)
            {
                // eski kopyayi (hasarli haliyle) yeni yere tasi
                old.transform.SetPositionAndRotation(sp, Quaternion.Euler(0, yaw, 0));
                Rigidbody orb = old.GetComponent<Rigidbody>();
                if (orb != null) { orb.velocity = Vector3.zero; orb.angularVelocity = Vector3.zero; }
                Population.I.Release(old);
            }
            else
            {
                Vehicle v = CarLib.Spawn(d, sp, yaw);
                Population.I.Release(v);
                CarMods.ApplySaved(v);
                called[d.model] = v;
            }
            Sfx.UI(Sfx.pickup, 0.8f);
            if (open >= 0) Close(); else g.SetState(GameState.Playing);
            g.Message(d.name + " çekiciyle yanına getirildi." + (scrap ? "\n(Hurdadan yeniden yapıldı)" : "\n(Ücretsiz)"), 3.5f);
            return null;
        }

        public string BuyCar(CarDef d)
        {
            Game g = Game.I;
            if (!Owned(d.model))
            {
                if (g.money < d.price) return "Yetersiz para!";
                g.AddMoney(-d.price);
                PlayerPrefs.SetInt("own_" + d.model, 1);
                PlayerPrefs.Save();
                Sfx.UI(Sfx.cash, 0.9f);
            }
            Vector3 sp = spawnPos[open];
            if (!Util.Free(sp, 2.4f)) sp += Vector3.right * 9f;
            Vehicle v = CarLib.Spawn(d, sp, spawnYaw[open]);
            Population.I.Release(v);
            CarMods.ApplySaved(v);
            Track(v);
            Close();
            g.EnterCar(v);
            g.Big(d.name.ToUpper(), new Color(0.4f, 0.9f, 1f), 2.5f);
            return null;
        }

        public int RepairPrice()
        {
            Game g = Game.I;
            return 250 + Wanted.I.stars * 600;
        }

        public string Repair()
        {
            Game g = Game.I;
            if (g.car == null) return "Araç yok";
            foreach (PoliceAI p in PoliceAI.All)
                if (p != null && !p.leaving && p.hasLos && Util.FlatDist(p.transform.position, g.PlayerPos) < 60f)
                    return "Polis seni görüyor! Önce onları atlat.";
            int price = RepairPrice();
            if (g.money < price) return "Yetersiz para!";
            g.AddMoney(-price);
            g.car.health = 1000f;
            g.car.engineOn = true;
            g.car.nitro = 1f;
            Wanted.I.Clear();
            Sfx.UI(Sfx.cash, 0.9f);
            Close();
            g.Message("Motor tamir edildi" + (price > 250 ? ", polis seni artık aramıyor!" : "."), 2.5f);
            return null;
        }

        // kaporta: sadece dis ezilmeler, motor tamirinden ayri
        public static float Dent(Vehicle v) { CarDents d = v != null ? v.GetComponent<CarDents>() : null; return d != null ? d.total : 0f; }
        public int BodyPrice(Vehicle v) { return 100 + Mathf.Min(40, Mathf.RoundToInt(Dent(v) * 10f)) * 50; }

        public string RepairBody(Vehicle v)
        {
            Game g = Game.I;
            if (v == null) return "Araç yok";
            if (Dent(v) < 0.01f) return "Kaportada ezik yok.";
            int price = BodyPrice(v);
            if (g.money < price) return "Yetersiz para! (" + Util.Money(price) + ")";
            g.AddMoney(-price);
            CarDents.Repair(v, v.isPlayer);
            Sfx.UI(Sfx.cash, 0.9f);
            g.Message("Kaporta düzeltildi! (-" + Util.Money(price) + ")", 2.5f);
            return null;
        }

        // telefondan gezici tamirci: nerede olursan ol para ver, tamir ettir (polis aramasini silmez)
        public Vehicle PhoneRepairCar()
        {
            Game g = Game.I;
            if (g == null) return null;
            if (g.inCar && g.car != null) return g.car;
            if (g.nearCar != null && !g.nearCar.exploded && Util.FlatDist(g.nearCar.transform.position, g.PlayerPos) < 8f) return g.nearCar;
            return null;
        }

        public int PhoneRepairPrice(Vehicle v)
        {
            if (v == null) return 0;
            float lost = Mathf.Clamp01((1000f - v.health) / 1500f);
            return 400 + Mathf.RoundToInt(lost * 2600f / 50f) * 50;
        }

        public string PhoneRepair()
        {
            Game g = Game.I;
            Vehicle v = PhoneRepairCar();
            if (v == null) return "Arabanın içinde ya da yanında olmalısın.";
            if (v.exploded) return "Bu araba yanmış, tamir edilemez.";
            if (v.health >= 1000f && v.engineOn) return "Araban zaten sağlam.";
            if (Wanted.I != null && Wanted.I.stars > 0) return "Polis peşindeyken tamirci gelmez!";
            int price = PhoneRepairPrice(v);
            if (g.money < price) return "Yetersiz para! (" + Util.Money(price) + ")";
            g.AddMoney(-price);
            v.health = 1000f;
            v.engineOn = true;
            Sfx.UI(Sfx.cash, 0.9f);
            g.SetState(GameState.Playing);
            g.Message("Gezici tamirci geldi, motor tamir edildi! (-" + Util.Money(price) + ")", 3f);
            return null;
        }

        public string BuyGun()
        {
            Game g = Game.I;
            if (g.hasGun) return "Zaten tabancan var.";
            if (g.money < 1500) return "Yetersiz para!";
            g.AddMoney(-1500);
            g.hasGun = true;
            g.ammo += 36;
            g.SaveGear();
            Sfx.UI(Sfx.cash, 0.9f);
            return "Tabanca alındı!";
        }

        public string BuyAmmo()
        {
            Game g = Game.I;
            if (g.money < 250) return "Yetersiz para!";
            g.AddMoney(-250);
            g.ammo += 36;
            g.SaveGear();
            Sfx.UI(Sfx.cash, 0.9f);
            return "+36 mermi";
        }

        public string BuyArmor()
        {
            Game g = Game.I;
            if (g.armor >= 100f) return "Zırhın dolu.";
            if (g.money < 600) return "Yetersiz para!";
            g.AddMoney(-600);
            g.armor = 100f;
            g.SaveGear();
            Sfx.UI(Sfx.cash, 0.9f);
            return "Zırh giyildi!";
        }

        public int SellPrice()
        {
            Game g = Game.I;
            if (g.car == null) return 0;
            CarDef d = g.car.def;
            int basePrice = d.role == CarRole.Police ? 4000 : Mathf.Max(700, (int)(d.price * 0.12f));
            if (d.mass > 5000f) basePrice = 0;
            float cond = Mathf.Clamp(g.car.health / 1000f, 0.3f, 1f);
            return Mathf.RoundToInt(basePrice * cond / 10f) * 10;
        }

        public string SellCar()
        {
            Game g = Game.I;
            if (g.car == null) return "Araç yok";
            if (sellCd > 0f) return "Hurdacı meşgul, biraz sonra gel.";
            if (Story.I != null && Story.I.Protected(g.car)) return "Bu görev aracı, satamazsın!";
            int p = SellPrice();
            if (p <= 0) return "Bunu almam.";
            Vehicle v = g.car;
            Close();
            g.ExitCar(true);
            Destroy(v.gameObject);
            g.AddMoney(p);
            sellCd = 90f;
            Sfx.UI(Sfx.cash, 1f);
            g.Big("+" + Util.Money(p), new Color(0.4f, 1f, 0.4f), 2f);
            return null;
        }
    }
}
