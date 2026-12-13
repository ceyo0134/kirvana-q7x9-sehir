using System.Text;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Gizli super araba avi: haritaya saklanmis 5 klasik araba. Her birinin kendine ozel kaplamasi var;
    /// modifiyede rengi ve cikartmasi degistirilemez. Bulup binince senin olur.
    /// </summary>
    public class SuperAv : MonoBehaviour
    {
        public static SuperAv I;
        public class Av { public CarDef def; public int paint, finish; public Vector3 pos; public float yaw; public string hint; }
        public static readonly Av[] Avlar =
        {
            new Av { def = Make("av_altin", "Altın Lodos '72", "t_coupe"), paint = 4, finish = 4, pos = new Vector3(2008f, 0.8f, -332f), yaw = 200f, hint = "Deniz fenerinin gölgesinde parlayan bir şey var..." },
            new Av { def = Make("av_inci", "İnci Klasik '68", "t_sedan"), paint = 12, finish = 3, pos = new Vector3(1150f, 0.8f, -690f), yaw = 90f, hint = "Plajın en ucunda, dalgaların yanında..." },
            new Av { def = Make("av_gece", "Gece Kasırgası '70", "g_dominator"), paint = 15, finish = 1, pos = new Vector3(-1000f, 0.8f, 225f), yaw = 160f, hint = "Akrobasi parkının arka köşesinde..." },
            new Av { def = Make("av_zumrut", "Zümrüt Poyraz '75", "g_alpha"), paint = 5, finish = 3, pos = new Vector3(1120f, 0.8f, 175f), yaw = 0f, hint = "Liman iskelesinin kuzey ucunda..." },
            new Av { def = Make("av_yakut", "Yakut Rüzgar '79", "t_spor"), paint = 1, finish = 4, pos = new Vector3(-1250f, 0.8f, -1250f), yaw = 45f, hint = "Haritanın güneybatı köşesinde, kimsenin gitmediği yerde..." },
        };

        static CarDef Make(string model, string name, string baseModel)
        {
            CarDef b = CarLib.Find(baseModel) ?? CarLib.Civil[0];
            CarDef d = b.Clone();
            d.model = model; d.name = name; d.price = 0; d.hero = true; d.prefab = baseModel;
            d.accel *= 1.15f; d.maxSpeed *= 1.08f;
            return d;
        }

        public static bool Is(string model) { return model != null && model.StartsWith("av_"); }
        public static Av Get(string model) { foreach (Av a in Avlar) if (a.def.model == model) return a; return null; }
        public static bool Found(string model) { return Shops.Owned(model); }
        public static int FoundCount { get { int n = 0; foreach (Av a in Avlar) if (Found(a.def.model)) n++; return n; } }

        /// <summary>Kaplama sabit: renk, cila ve cikartma degistirilemez.</summary>
        public static void Force(string model, ModData m)
        {
            Av a = Get(model);
            if (a == null) return;
            m.paint = a.paint; m.finish = a.finish; m.decals = "";
        }

        readonly Vehicle[] spawned = new Vehicle[5];

        void Awake() { I = this; }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null || g.state == GameState.Title) return;
            Vector3 pp = g.PlayerPos;
            for (int i = 0; i < Avlar.Length; i++)
            {
                Av a = Avlar[i];
                if (Found(a.def.model)) { spawned[i] = null; continue; }
                float d = Util.FlatDist(pp, a.pos);
                if (spawned[i] == null && d < 220f)
                {
                    spawned[i] = CarLib.Spawn(a.def, a.pos, a.yaw);
                    spawned[i].isParked = true;
                    ModData m = new ModData(); Force(a.def.model, m);
                    CarModsApply(spawned[i], m);
                }
                if (spawned[i] != null && g.inCar && g.car == spawned[i])
                {
                    PlayerPrefs.SetInt("own_" + a.def.model, 1);
                    spawned[i].owned = true;
                    PlayerPrefs.Save();
                    Basarim.Add("av", 1);
                    g.Big(Loc.T("GİZLİ SÜPER ARABA!"), new Color(1f, 0.8f, 0.2f), 3f);
                    g.Message(a.def.name + " " + Loc.T("artık senin! Garajına gönderildi."), 3.5f);
                    if (Account.I != null) Account.I.MarkDirty();
                    spawned[i] = null;
                }
                if (spawned[i] != null && d > 320f && !(g.inCar && g.car == spawned[i])) { Destroy(spawned[i].gameObject); spawned[i] = null; }
            }
        }

        static void CarModsApply(Vehicle v, ModData m)
        {
            CarMods.Apply(v, m);
        }

        public static string Export()
        {
            StringBuilder b = new StringBuilder();
            foreach (Av a in Avlar) if (Found(a.def.model)) b.Append(a.def.model).Append(',');
            return b.ToString();
        }

        public static void Import(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            foreach (string m in s.Split(',')) if (m.Length > 0) PlayerPrefs.SetInt("own_" + m, 1);
        }
    }
}
