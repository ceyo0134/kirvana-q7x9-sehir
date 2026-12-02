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
        public bool hero;
        public CarRole role;

        public CarDef(string model, string name, float mass, float accel, float maxKmh, float grip, float steer, int drive, bool hero = false, CarRole role = CarRole.Normal)
        {
            this.model = model; this.name = name; this.mass = mass; this.accel = accel; maxSpeed = maxKmh / 3.6f;
            this.grip = grip; this.steer = steer; brake = 11f; this.drive = drive; this.hero = hero; this.role = role;
        }
    }

    /// <summary>Arac listesi. Isimler uydurma markalardir (gercek marka/logo yok).</summary>
    public static class CarLib
    {
        public static readonly CarDef[] Heroes =
        {
            new CarDef("taurino_furia", "Taurino Furia", 1600, 10.5f, 330, 1.55f, 34, 1, true),
            new CarDef("corvallo_rosso", "Corvallo Rosso", 1500, 10f, 320, 1.5f, 34, 0, true),
            new CarDef("nisora_kaze", "Nisora Kaze GT", 1700, 9.5f, 310, 1.5f, 34, 1, true),
            new CarDef("bavaro_m", "Bavaro M-Spor", 1650, 8.5f, 290, 1.4f, 35, 0, true),
            new CarDef("arrow_strale", "Arrow Strale", 1450, 10.5f, 335, 1.55f, 34, 0, true),
        };

        public static readonly CarDef[] Traffic =
        {
            new CarDef("t_kompakt", "Pikolo", 1000, 5f, 160, 1.25f, 38, 2),
            new CarDef("t_coupe", "Vento Coupe", 1250, 6.5f, 210, 1.3f, 36, 0),
            new CarDef("t_hatch", "Brio Hatch", 1100, 5.5f, 175, 1.25f, 38, 2),
            new CarDef("t_minivan", "Aile Van", 1700, 4.5f, 165, 1.15f, 36, 2),
            new CarDef("t_arazi", "Dağcı 4x4", 1800, 5f, 170, 1.25f, 36, 1),
            new CarDef("t_pikap", "Bozkır Pikap", 2000, 5f, 175, 1.2f, 35, 0),
            new CarDef("t_sedan", "Sedan Klasik", 1400, 5.5f, 190, 1.25f, 36, 0),
            new CarDef("t_spor", "Rüzgar GT", 1300, 8f, 250, 1.4f, 35, 0),
            new CarDef("t_suv", "Patron SUV", 2100, 5.5f, 190, 1.2f, 35, 1),
            new CarDef("t_steyson", "Yolcu Steyşın", 1500, 5.5f, 185, 1.25f, 36, 0),
            new CarDef("merk_kurier", "Merk Kurier", 2600, 3.8f, 150, 1.1f, 34, 0),
            new CarDef("sehir_otobus", "Şehir Otobüsü", 11000, 2.4f, 95, 1.05f, 32, 0),
        };

        public static readonly CarDef Police = new CarDef("t_sedan", "Polis Ekip Aracı", 1500, 8.5f, 230, 1.45f, 36, 1, false, CarRole.Police);
        public static readonly CarDef Taxi = new CarDef("t_sedan", "Taksi", 1400, 5.5f, 190, 1.25f, 36, 0, false, CarRole.Taxi);

        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        public static CarDef RandomTraffic(System.Random r)
        {
            double x = r.NextDouble();
            if (x < 0.035) return Police;
            if (x < 0.09) return Taxi;
            if (x < 0.12) return Traffic[10];
            if (x < 0.14) return Traffic[11];
            return Traffic[r.Next(0, 10)];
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
            GameObject prefab = Prefab(d.model);
            GameObject go;
            if (prefab != null) go = Object.Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0));
            else go = FallbackCar(pos, yaw);
            go.name = d.name;
            Vehicle v = go.AddComponent<Vehicle>();
            v.Init(d);
            return v;
        }

        /// <summary>Prefab bulunamazsa kutu araba (guvenlik agi).</summary>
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
