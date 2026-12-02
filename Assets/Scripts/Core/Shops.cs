using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public enum ShopKind { Galeri, Tamirci, Silahci, Hurdaci }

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
        public static readonly string[] Names = { "GALERİ", "TAMİRCİ", "SİLAHÇI", "HURDACI" };
        public static readonly Color[] Colors = { new Color(0.3f, 0.85f, 1f), new Color(1f, 0.55f, 0.1f), new Color(0.85f, 0.2f, 0.2f), new Color(0.6f, 0.6f, 0.6f) };

        void Awake() { I = this; }

        public bool NeedsCar(ShopKind k) { return k == ShopKind.Tamirci || k == ShopKind.Hurdaci; }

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
        }

        void Add(ShopKind k, Vector3 p, Vector3 sp, float yaw)
        {
            pos.Add(p); kinds.Add(k); spawnPos.Add(sp); spawnYaw.Add(yaw);
            Color col = Colors[(int)k];
            float r = NeedsCar(k) ? 4.5f : 1.6f;
            GameObject g = Prims.Part(PrimitiveType.Cylinder, transform, p + Vector3.up * 0.06f, new Vector3(r * 2f, 0.05f, r * 2f), Mats.Fade(new Color(col.r, col.g, col.b, 0.45f)));
            g.name = "dukkan_" + Names[(int)k];
            Prims.Part(PrimitiveType.Cylinder, transform, p + Vector3.up * 1.4f, new Vector3(0.08f, 1.4f, 0.08f), Mats.Color(new Color(0.2f, 0.2f, 0.22f)));
            Prims.Part(PrimitiveType.Cube, transform, p + Vector3.up * 3f, new Vector3(1.4f, 0.8f, 0.12f), Mats.Emit(col, 1.4f));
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
                bool need = NeedsCar(kinds[i]);
                float r = need ? 4.5f : 1.8f;
                if (d < r && (!need || (g.inCar && g.car != null && g.car.Speed < 5f)) && (need || !g.inCar))
                {
                    open = i;
                    if (g.inCar && g.car != null) { g.car.throttle = 0; g.car.brake = 1; }
                    g.SetState(GameState.Shop);
                    Sfx.UI(Sfx.pickup, 0.5f);
                    return;
                }
            }
        }

        public void Close()
        {
            lastClosed = open;
            open = -1;
            Game.I.SetState(GameState.Playing);
        }

        public ShopKind OpenKind { get { return kinds[Mathf.Max(0, open)]; } }

        public static bool Owned(string model) { return PlayerPrefs.GetInt("own_" + model, model == CarLib.Starter.model ? 1 : 0) == 1; }

        public string BuyCar(CarDef d)
        {
            Game g = Game.I;
            if (!Owned(d.model))
            {
                if (g.money < d.price) return "Yetersiz para!";
                g.AddMoney(-d.price);
                PlayerPrefs.SetInt("own_" + d.model, 1);
                Sfx.UI(Sfx.cash, 0.9f);
            }
            Vector3 sp = spawnPos[open];
            if (Physics.CheckSphere(sp + Vector3.up * 1.2f, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) sp += Vector3.right * 9f;
            Vehicle v = CarLib.Spawn(d, sp, spawnYaw[open]);
            Population.I.Release(v);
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
            g.Message("Araba tamir edildi" + (price > 250 ? ", polis seni artık aramıyor!" : "."), 2.5f);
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
