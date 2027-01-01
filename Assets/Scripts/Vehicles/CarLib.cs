using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public enum CarRole { Normal, Police, Taxi }

    public class CarDef
    {
        public string model, name;
        public float mass, accel, maxSpeed, grip, steer, brake;
        public int drive; // 0 arkadan, 1 dort ceker, 2 onden
        public bool hero, livery;
        public string prefab;   // farkli model adi ama ayni gorunum (gizli super arabalar)
        public int price;
        public CarRole role;

        public CarDef Clone() { return (CarDef)MemberwiseClone(); }

        public CarDef(string model, string name, int price, float mass, float accel, float maxKmh, float grip, float steer, int drive, bool hero = false, CarRole role = CarRole.Normal, bool livery = false)
        {
            this.model = model; this.name = name; this.price = price; this.mass = mass; this.accel = accel; maxSpeed = maxKmh / 3.6f;
            this.grip = grip; this.steer = steer; brake = 11f; this.drive = drive; this.hero = hero; this.role = role; this.livery = livery;
        }
    }

    public static class CarLib
    {
        // Super arabalar: pahali ve nadir
        public static readonly CarDef[] Heroes =
        {
            new CarDef("taurino_furia", "Taurino Furia", 250000, 1600, 10.5f, 330, 1.55f, 34, 1, true),
            new CarDef("arrow_strale", "Arrow Strale", 240000, 1450, 10.5f, 335, 1.55f, 34, 0, true),
            new CarDef("corvallo_rosso", "Corvallo Rosso", 220000, 1500, 10f, 320, 1.5f, 34, 0, true),
            new CarDef("g_entity", "Stella Vortex XF", 195000, 1400, 10.5f, 325, 1.55f, 34, 0, true),
            new CarDef("nisora_kaze", "Nisora Kaze GT", 120000, 1700, 9.5f, 310, 1.5f, 34, 1, true),
            new CarDef("g_carbonizzare", "Corvallo Fiamma", 98000, 1450, 9.2f, 300, 1.48f, 34, 0, true),
            new CarDef("bavaro_m", "Bavaro M-Spor", 90000, 1650, 8.5f, 290, 1.4f, 35, 0, true),
        };

        // Siradan / orta arabalar (trafikte gorunur, galeride ucuz)
        public static readonly CarDef[] Civil =
        {
            new CarDef("g_stanier", "Kervan Sedan", 9000, 1700, 5.2f, 180, 1.2f, 35, 0),
            new CarDef("g_stanier_sivil", "Kervan Sedan LX", 11000, 1700, 5.6f, 185, 1.22f, 35, 0),
            new CarDef("g_interceptor_sivil", "Kervan Pursuit", 16000, 1800, 6.5f, 205, 1.28f, 35, 0),
            new CarDef("g_dominator", "Kasırga", 35000, 1600, 7.5f, 240, 1.32f, 35, 0),
            new CarDef("g_dominator_gtx", "Kasırga GTX", 55000, 1650, 8.2f, 255, 1.36f, 35, 0),
            new CarDef("g_alpha", "Poyraz Coupe", 60000, 1600, 7.8f, 250, 1.38f, 35, 0),
            new CarDef("g_granger", "Bozkurt SUV", 30000, 2400, 5.5f, 185, 1.18f, 34, 1),
            new CarDef("g_bison", "Bizon Pikap", 26000, 2300, 5.4f, 180, 1.18f, 34, 0),
            new CarDef("g_baller", "Saray SUV", 42000, 2200, 6.5f, 210, 1.25f, 34, 1),
            new CarDef("g_sandking", "Kumkral XL", 36000, 2600, 5.6f, 175, 1.2f, 33, 1),
            new CarDef("t_kompakt", "Pikolo", 5000, 1000, 5f, 160, 1.25f, 38, 2),
            new CarDef("t_hatch", "Serçe Hatch", 6500, 1100, 5.5f, 175, 1.25f, 38, 2),
            new CarDef("t_sedan", "Sedan Klasik", 8000, 1400, 5.5f, 190, 1.25f, 36, 0),
            new CarDef("t_steyson", "Yolcu Steyşın", 9000, 1500, 5.5f, 185, 1.25f, 36, 0),
            new CarDef("t_minivan", "Aile Van", 10000, 1700, 4.5f, 165, 1.15f, 36, 2),
            new CarDef("t_coupe", "Lodos Coupe", 14000, 1250, 6.5f, 210, 1.3f, 36, 0),
            new CarDef("t_pikap", "Bozkır Pikap", 12000, 2000, 5f, 175, 1.2f, 35, 0),
            new CarDef("t_arazi", "Dağcı 4x4", 15000, 1800, 5f, 170, 1.25f, 36, 1),
            new CarDef("t_suv", "Patron SUV", 18000, 2100, 5.5f, 190, 1.2f, 35, 1),
            new CarDef("t_spor", "Rüzgar GT", 24000, 1300, 8f, 250, 1.4f, 35, 0),
            new CarDef("merk_kurier", "Ulak Van", 15000, 2600, 3.8f, 150, 1.1f, 34, 0),
        };

        public static readonly CarDef Bus = new CarDef("sehir_otobus", "Şehir Otobüsü", 0, 11000, 2.4f, 95, 1.05f, 32, 0);
        public static readonly CarDef Taxi = new CarDef("g_stanier_taksi", "Taksi", 9000, 1700, 5.4f, 185, 1.22f, 35, 0, false, CarRole.Taxi, true);
        public static readonly CarDef[] PoliceCars =
        {
            new CarDef("g_interceptor", "Polis Takip", 0, 1800, 6.3f, 195, 1.3f, 36, 1, false, CarRole.Police, true),
            new CarDef("g_stanier_polis", "Polis Cruiser", 0, 1750, 6.0f, 185, 1.28f, 36, 1, false, CarRole.Police, true),
            new CarDef("g_granger_polis", "Polis SUV", 0, 2400, 5.6f, 175, 1.22f, 34, 1, false, CarRole.Police, true),
        };
        public static CarDef Police { get { return PoliceCars[0]; } }
        public static CarDef Starter { get { return Find("bavaro_m") ?? Civil[0]; } }

        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        public static CarDef PoliceFor(int stars, System.Random r)
        {
            if (stars >= 3 && r.NextDouble() < 0.35) return PoliceCars[2];
            return PoliceCars[r.Next(0, 2)];
        }

        public static CarDef RandomTraffic(System.Random r)
        {
            double x = r.NextDouble();
            if (x < 0.035) return PoliceCars[r.Next(0, 2)];
            if (x < 0.09) return Taxi;
            if (x < 0.11) return Bus;
            if (x < 0.122) return Heroes[r.Next(Heroes.Length)];
            int n = Civil.Length;
            int i = (int)(Mathf.Pow((float)r.NextDouble(), 1.3f) * n);
            return Civil[Mathf.Clamp(i, 0, n - 1)];
        }

        /// <summary>Galeride satilanlar: siradan + super + motosiklet/scooter/bisiklet/tir/cekici.</summary>
        static CarDef[] forSale;
        public static CarDef[] ForSale()
        {
            if (forSale != null) return (CarDef[])forSale.Clone();
            CarDef[] all = new CarDef[Civil.Length + Heroes.Length + OzelArac.All.Length + KCars.All.Length];
            Civil.CopyTo(all, 0);
            Heroes.CopyTo(all, Civil.Length);
            OzelArac.All.CopyTo(all, Civil.Length + Heroes.Length);
            KCars.All.CopyTo(all, Civil.Length + Heroes.Length + OzelArac.All.Length);
            forSale = all;
            return (CarDef[])all.Clone();
        }

        public static CarDef RandomParked(System.Random r)
        {
            double pb = r.NextDouble();
            if (pb < 0.05) return OzelArac.Scooter;
            if (pb < 0.08) return OzelArac.Bisiklet;
            if (pb < 0.1) return OzelArac.Motor;
            if (r.NextDouble() < 0.05) return Heroes[r.Next(Heroes.Length)];
            if (r.NextDouble() < 0.3) return KCars.All[r.Next(KCars.All.Length)];
            return Civil[r.Next(Civil.Length)];
        }

        public static CarDef Find(string model)
        {
            foreach (CarDef d in Heroes) if (d.model == model) return d;
            foreach (CarDef d in Civil) if (d.model == model) return d;
            foreach (CarDef d in PoliceCars) if (d.model == model) return d;
            if (model != null && model.StartsWith("k_")) foreach (CarDef d in KCars.All) if (d.model == model) return d;
            if (Taxi.model == model) return Taxi;
            foreach (CarDef d in OzelArac.All) if (d.model == model) return d;
            if (model != null && model.StartsWith("av_")) foreach (SuperAv.Av a in SuperAv.Avlar) if (a.def.model == model) return a.def;
            if (Bus.model == model) return Bus;
            return null;
        }

        public static GameObject Prefab(string model)
        {
            GameObject p;
            if (!prefabs.TryGetValue(model, out p))
            {
                p = Resources.Load<GameObject>("Cars/" + model);
                prefabs[model] = p;
            }
            return p;
        }

        public static Vehicle Spawn(CarDef d, Vector3 pos, float yaw)
        {
            GameObject prefab = OzelArac.Is(d.model) ? null : Prefab(d.prefab ?? d.model);
            GameObject go;
            if (prefab != null) go = Object.Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0));
            else if (OzelArac.Is(d.model)) go = OzelArac.Build(d.model, pos, yaw);
            else go = FallbackCar(pos, yaw);
            go.name = d.name;
            Vehicle v = go.AddComponent<Vehicle>();
            v.Init(d);
            if (OzelArac.TwoWheel(d.model)) go.AddComponent<IkiTeker>();
            return v;
        }

        static GameObject FallbackCar(Vector3 pos, float yaw)
        {
            GameObject go = new GameObject("car");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            GameObject body = new GameObject("body");
            body.transform.SetParent(go.transform, false);
            MeshBuilder mb = new MeshBuilder(1);
            mb.Box(new Vector3(-0.9f, 0.35f, -2.1f), new Vector3(0.9f, 1.1f, 2.1f), 0, 0, 1, 1, 1);
            mb.Box(new Vector3(-0.8f, 1.1f, -1f), new Vector3(0.8f, 1.55f, 0.9f), 0, 0, 1, 1, 1);
            body.AddComponent<MeshFilter>().sharedMesh = mb.Build("fb");
            body.AddComponent<MeshRenderer>().sharedMaterial = Mats.Color(new Color(0.7f, 0.1f, 0.1f), 0.3f, 0.6f);
            string[] names = { "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right" };
            for (int i = 0; i < 4; i++)
            {
                GameObject w = new GameObject(names[i]);
                w.transform.SetParent(go.transform, false);
                w.transform.localPosition = new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 0.33f, i < 2 ? 1.3f : -1.3f);
                GameObject t = Prims.Part(PrimitiveType.Cylinder, w.transform, Vector3.zero, new Vector3(0.66f, 0.12f, 0.66f), Mats.Color(Color.black));
                t.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            return go;
        }
    }
}
