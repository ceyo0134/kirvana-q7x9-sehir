using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// GTA Online tarzi garajlar: satin al, arabani iceri koy, iceride yan yana dizili arabalarinin arasinda yuru,
    /// birine bin ve cikis kapisindan surerek cik.
    /// </summary>
    public class Garages : MonoBehaviour
    {
        public static Garages I;
        public static readonly string[] Names = { "Sanayi Garajı", "Liman Garajı", "Lüks Garaj" };
        public static readonly int[] Price = { 40000, 90000, 200000 };
        public static readonly int[] Slots = { 4, 6, 10 };
        public static readonly Vector3 Room = new Vector3(-1250f, 0f, -1250f);   // ortak ic mekan (dunya kosesinde)

        public int inside = -1;           // hangi garajin icindeyiz
        readonly List<Vehicle> shown = new List<Vehicle>();
        GameObject room;
        float exitCd;

        void Awake() { I = this; }

        public static bool Owned(int i) { return PlayerPrefs.GetInt("garaj_al_" + i, 0) == 1; }
        public static int OwnedCount() { int n = 0; for (int i = 0; i < Names.Length; i++) if (Owned(i)) n++; return n; }

        public static List<string> Stored(int i)
        {
            List<string> l = new List<string>();
            string s = PlayerPrefs.GetString("garaj_" + i, "");
            foreach (string m in s.Split(',')) if (m.Length > 0 && CarLib.Find(m) != null && Shops.Owned(m) && !l.Contains(m)) l.Add(m);
            return l;
        }

        static void SaveStored(int i, List<string> l) { PlayerPrefs.SetString("garaj_" + i, string.Join(",", l.ToArray())); PlayerPrefs.Save(); }

        /// <summary>Model baska bir garajda kayitliysa oradan cikar (ayni araba iki yerde olmasin).</summary>
        static void Unstore(string model)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                List<string> l = Stored(i);
                if (l.Remove(model)) SaveStored(i, l);
            }
        }

        public string Buy(int i)
        {
            Game g = Game.I;
            if (Owned(i)) return "Bu garaj zaten senin.";
            if (g.money < Price[i]) return "Yetersiz para! (" + Util.Money(Price[i] - g.money) + " eksik)";
            g.AddMoney(-Price[i]);
            PlayerPrefs.SetInt("garaj_al_" + i, 1);
            PlayerPrefs.Save();
            if (Account.I != null) Account.I.SaveNow();
            Sfx.UI(Sfx.cash, 0.9f);
            return null;
        }

        public bool CanStore(int i, Vehicle v, out string why)
        {
            why = null;
            if (v == null || v.def == null) { why = "Araç yok."; return false; }
            if (!Shops.Owned(v.def.model)) { why = "Bu araba senin değil, garaja konmaz."; return false; }
            if (Stored(i).Contains(v.def.model)) { why = "Bu araba zaten garajda."; return false; }
            if (Stored(i).Count >= Slots[i]) { why = "Garaj dolu (" + Slots[i] + " yer)."; return false; }
            return true;
        }

        // ---------------------------------------------------------------- ic mekan
        void BuildRoom()
        {
            if (room != null) return;
            room = new GameObject("garaj_ic");
            Vector3 c = Room;
            Material floor = Mats.Color(new Color(0.22f, 0.23f, 0.26f), 0.1f, 0.75f);
            Material wall = Mats.Color(new Color(0.78f, 0.79f, 0.83f), 0f, 0.3f);
            Material line = Mats.Color(new Color(0.95f, 0.8f, 0.15f), 0f, 0.4f);
            Material lamp = Mats.Emit(new Color(1f, 0.97f, 0.9f), 1.6f);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(0f, 0.05f, 0f), new Vector3(48f, 0.1f, 30f), floor, true);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(0f, 4f, 15f), new Vector3(48f, 8f, 0.5f), wall, true);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(0f, 4f, -15f), new Vector3(48f, 8f, 0.5f), wall, true);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(-24f, 4f, 0f), new Vector3(0.5f, 8f, 30f), wall, true);
            // kapi tarafi: ortasi acik (cikis)
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(24f, 4f, 10f), new Vector3(0.5f, 8f, 10f), wall, true);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(24f, 4f, -10f), new Vector3(0.5f, 8f, 10f), wall, true);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(24f, 7f, 0f), new Vector3(0.5f, 2f, 10f), wall, true);
            Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(26.5f, 0.02f, 0f), new Vector3(5f, 0.04f, 10f), Mats.Emit(new Color(0.2f, 1f, 0.4f), 1.2f));
            for (int i = 0; i < 6; i++)
            {
                float x = -20f + i * 8f;
                Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(x - 4f, 0.11f, 9f), new Vector3(0.15f, 0.02f, 9f), line);
                Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(x - 4f, 0.11f, -9f), new Vector3(0.15f, 0.02f, 9f), line);
                Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(x, 7.6f, 14.6f), new Vector3(5f, 0.3f, 0.3f), lamp);
                Prims.Part(PrimitiveType.Cube, room.transform, c + new Vector3(x, 7.6f, -14.6f), new Vector3(5f, 0.3f, 0.3f), lamp);
            }
        }

        Vector3 SlotPos(int k, out float yaw)
        {
            int row = k % 2, col = k / 2;
            yaw = row == 0 ? 180f : 0f;
            return Room + new Vector3(-16f + col * 8f, 0.45f, row == 0 ? 9f : -9f);
        }

        public static Vector3 ExteriorSpawn(int i)
        {
            Shops sh = Shops.I;
            if (sh == null) return Vector3.zero;
            int seen = 0;
            for (int k = 0; k < sh.kinds.Count; k++)
                if (sh.kinds[k] == ShopKind.Garaj) { if (seen == i) return sh.pos[k]; seen++; }
            return Vector3.zero;
        }

        /// <summary>Garaja gir. storeCar: icinde oldugun arabayi garaja koy.</summary>
        public void Enter(int i, bool storeCar)
        {
            Game g = Game.I;
            if (!Owned(i) || g == null) return;
            if (g.inCar && g.car != null)
            {
                Vehicle v = g.car;
                string why;
                bool store = storeCar && CanStore(i, v, out why);
                g.ExitCar(true);
                if (store)
                {
                    Unstore(v.def.model);
                    List<string> l = Stored(i); l.Add(v.def.model); SaveStored(i, l);
                    Destroy(v.gameObject);
                }
            }
            if (Shops.I != null && Shops.I.open >= 0) Shops.I.Close();
            BuildRoom();
            inside = i;
            ShowCars();
            g.player.Teleport(Room + new Vector3(19f, 0.3f, 0f), 270f);
            g.rig.SnapBehind();
            exitCd = 2f;
            if (Wanted.I != null) Wanted.I.Clear();
            g.Message(Names[i] + "  (" + Stored(i).Count + "/" + Slots[i] + ")\nArabana bin, yeşil kapıdan sürerek çık.", 3.5f);
        }

        void ShowCars()
        {
            ClearCars(null);
            List<string> l = Stored(inside);
            for (int k = 0; k < l.Count && k < Slots[inside]; k++)
            {
                CarDef d = CarLib.Find(l[k]);
                if (d == null) continue;
                float yaw;
                Vector3 p = SlotPos(k, out yaw);
                Vehicle v = CarLib.Spawn(d, p, yaw);
                v.isParked = true; v.handbrake = 1f; v.brake = 1f;
                CarMods.ApplySaved(v);
                if (Population.I != null) Population.I.Release(v);
                shown.Add(v);
            }
        }

        void ClearCars(Vehicle keep)
        {
            foreach (Vehicle v in shown) if (v != null && v != keep) Destroy(v.gameObject);
            shown.Clear();
        }

        public bool InRoom(Vector3 p) { return Mathf.Abs(p.x - Room.x) < 30f && Mathf.Abs(p.z - Room.z) < 18f; }

        void Update()
        {
            Game g = Game.I;
            if (g == null || inside < 0 || g.state != GameState.Playing) return;
            exitCd -= Time.deltaTime;
            Vector3 pp = g.PlayerPos;
            if (!InRoom(pp) && Util.FlatDist(pp, Room) > 60f) { inside = -1; ClearCars(null); return; }
            if (exitCd > 0f) return;
            bool atDoor = pp.x > Room.x + 22f && Mathf.Abs(pp.z - Room.z) < 6f;
            if (!atDoor) return;
            int gi = inside;
            Vector3 ext = ExteriorSpawn(gi);
            inside = -1;
            if (g.inCar && g.car != null)
            {
                Vehicle v = g.car;
                List<string> l = Stored(gi);
                if (v.def != null && l.Remove(v.def.model)) SaveStored(gi, l);
                shown.Remove(v);
                ClearCars(null);
                Vector3 f = Vector3.forward;
                v.Teleport(ext + Vector3.up * 0.5f + f * 6f, Quaternion.LookRotation(f));
                if (Shops.I != null) Shops.I.Track(v);
                g.rig.SnapBehind();
                g.Message(v.def.name + " garajdan çıktı.", 2f);
            }
            else
            {
                ClearCars(null);
                g.player.Teleport(ext + new Vector3(3f, 0.3f, 3f), 0f);
                g.rig.SnapBehind();
            }
            if (Shops.I != null) Shops.I.SuppressReopen(ext);
        }
    }
}
