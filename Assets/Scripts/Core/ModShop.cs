using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Modifiye dukkani oturumu: secilen parca hemen arabada gorunur (onizleme), "Satin Al" ile para duser ve kaydedilir,
    /// dukkandan cikinca alinmayan parcalar eski haline doner. Kamera arabanin etrafinda doner, kategoriye gore odaklanir.
    /// </summary>
    public static class ModShop
    {
        public static readonly string[] Cats = { "BOYA", "JANT", "KALİPER", "SPOYLER", "BODY KIT", "SÜSPANSİYON", "KAMBER", "CAM FİLMİ", "NEON", "FARLAR", "LASTİK DUMANI", "PLAKA", "EGZOZ", "KORNA", "LASTİK", "ŞANZIMAN", "HAFİFLETME", "YARIŞ NO", "ÇIKARTMA", "PERFORMANS" };
        public static int decalSel = -1;
        public static Vehicle car;
        public static ModData saved, pending;
        public static int cat;
        public static bool active;
        public static float userYaw, userPitch;
        static float camYaw, camPitch = 14f, camDist = 6f;
        static Vector3 camTarget;
        static bool camInit;
        static CarDef baseDef;

        public static bool CanMod(Vehicle v) { return v != null && v.def != null && Shops.Owned(v.def.model) && v.def.role == CarRole.Normal; }

        public static void Begin(Vehicle v)
        {
            car = v;
            active = true;
            cat = 0;
            decalSel = -1;
            userYaw = 0f; userPitch = 0f;
            camInit = false;
            if (!CanMod(v)) { saved = pending = null; return; }
            v.owned = true;
            saved = CarMods.Load(v.def.model);
            pending = saved.Clone();
            CarMods.Apply(v, pending);
            ModRig r = v.GetComponent<ModRig>();
            baseDef = CarLib.Find(v.def.model) ?? v.def;
            if (Game.I != null && Game.I.rig != null) Game.I.rig.manual = true;
        }

        public static void End()
        {
            if (DecalStudio.open) DecalStudio.Close();
            if (car != null && saved != null) CarMods.Apply(car, saved);
            active = false;
            car = null;
            if (Game.I != null && Game.I.rig != null) { Game.I.rig.manual = false; Game.I.rig.SnapBehind(); }
        }

        public static void Preview()
        {
            if (car != null && pending != null) CarMods.Apply(car, pending);
        }

        public static int Total() { return saved == null ? 0 : CarMods.Total(saved, pending); }

        public static string Buy()
        {
            Game g = Game.I;
            if (car == null || pending == null) return "Araç yok";
            int t = Total();
            List<CarMods.Line> cart = CarMods.Cart(saved, pending);
            bool changed = JsonUtility.ToJson(saved) != JsonUtility.ToJson(pending);
            if (!changed) return "Değişiklik yok.";
            if (g.money < t) return "Yetersiz para! (" + Util.Money(t - g.money) + " eksik)";
            g.AddMoney(-t);
            bool repaint = pending.paint != saved.paint || pending.finish != saved.finish;
            saved = pending.Clone();
            CarMods.Save(car.def.model, saved);
            Sfx.UI(Sfx.cash, 0.9f);
            string msg = t > 0 ? "Satın alındı! " + cart.Count + " parça, " + Util.Money(t) : "Kaydedildi.";
            if (repaint && Wanted.I != null && Wanted.I.stars > 0)
            {
                bool seen = false;
                foreach (PoliceAI p in PoliceAI.All)
                    if (p != null && !p.leaving && p.hasLos && Util.FlatDist(p.transform.position, car.transform.position) < 60f) { seen = true; break; }
                if (!seen) { Wanted.I.Clear(); msg += "\nYeni boya: polis seni tanımıyor!"; }
            }
            return msg;
        }

        /// <summary>Performans cubuklari icin: 0..1 degerler (hiz, ivme, fren, yol tutus).</summary>
        public static float[] Stats(ModData m)
        {
            CarDef b = baseDef ?? (car != null ? car.def : null);
            if (b == null) return new float[4];
            CarDef d = CarMods.Perf(b, m);
            return new[] { Mathf.Clamp01(d.maxSpeed * 3.6f / 380f), Mathf.Clamp01(d.accel / 14f), Mathf.Clamp01(d.brake / 20f), Mathf.Clamp01(d.grip / 1.9f) };
        }

        // ---------------------------------------------------------------- kamera
        public static void CamTick(float dt)
        {
            Game g = Game.I;
            if (!active || car == null || g == null || g.cam == null) return;
            Transform ct = car.transform;
            float carYaw = ct.eulerAngles.y;
            float yaw = carYaw + 145f, pitch = 13f, dist = car.length * 0.95f + 2.4f;
            Vector3 tgt = ct.TransformPoint(new Vector3(car.body.center.x, Mathf.Max(0.55f, car.roofY * 0.45f), car.body.center.z));
            string c = Cats[cat];
            if (c == "SPOYLER" || c == "PLAKA" || c == "EGZOZ") { yaw = carYaw + 20f; pitch = 16f; dist = car.length * 0.7f + 2.2f; tgt = ct.TransformPoint(new Vector3(0f, car.roofY * 0.55f, car.body.min.z + 0.4f)); }
            else if (c == "FARLAR") { yaw = carYaw + 200f; pitch = 9f; dist = car.length * 0.65f + 2.2f; tgt = ct.TransformPoint(new Vector3(0f, car.roofY * 0.45f, car.body.max.z - 0.4f)); }
            else if (c == "JANT" || c == "KALİPER") { yaw = carYaw - 120f; pitch = 6f; dist = 2.9f; tgt = ct.TransformPoint(car.wheelPos[1] + new Vector3(0f, 0.05f, 0f)); }
            else if (c == "NEON" || c == "SÜSPANSİYON") { yaw = carYaw + 95f; pitch = 3f; dist = car.length * 0.9f + 2.2f; tgt = ct.TransformPoint(new Vector3(0f, 0.45f, car.body.center.z)); }
            else if (c == "KAMBER") { yaw = carYaw + 180f; pitch = 4f; dist = car.length * 0.55f + 2.6f; tgt = ct.TransformPoint(new Vector3(0f, 0.45f, car.body.min.z + 0.3f)); }
            else if (c == "BODY KIT") { yaw = carYaw + 215f; pitch = 6f; dist = car.length * 0.8f + 2.4f; tgt = ct.TransformPoint(new Vector3(0f, 0.4f, car.body.center.z + car.length * 0.15f)); }
            else if (c == "YARIŞ NO") { yaw = carYaw + 92f; pitch = 8f; dist = car.length * 0.8f + 2f; }
            else if (c == "CAM FİLMİ") { yaw = carYaw + 130f; pitch = 10f; }
            else if (c == "ÇIKARTMA")
            {
                int side = 0;
                List<Decal> dl = pending != null ? Decals.Parse(pending.decals) : null;
                if (dl != null && decalSel >= 0 && decalSel < dl.Count) side = dl[decalSel].side;
                dist = car.length * 0.85f + 2.4f;
                if (side == 0) { yaw = carYaw + 90f; pitch = 6f; }
                else if (side == 1) { yaw = carYaw - 90f; pitch = 6f; }
                else if (side == 2) { yaw = carYaw + 150f; pitch = 52f; }
                else if (side == 3) { yaw = carYaw + 180f; pitch = 8f; dist = car.length * 0.6f + 2.4f; }
                else { yaw = carYaw; pitch = 8f; dist = car.length * 0.6f + 2.4f; }
            }
            if (DecalStudio.open)
            {
                // cikartma studyosu: parmakla cevrilen tam ekran araba
                yaw = carYaw + DecalStudio.yaw; pitch = DecalStudio.pitch;
                dist = (car.length * 0.75f + 2.2f) * DecalStudio.zoom;
                tgt = ct.TransformPoint(new Vector3(car.body.center.x, Mathf.Max(0.5f, car.roofY * 0.42f), car.body.center.z));
            }
            else
            {
                yaw += userYaw;
                pitch = Mathf.Clamp(pitch + userPitch, -2f, 60f);
            }
            if (!camInit) { camYaw = yaw; camPitch = pitch; camDist = dist; camTarget = tgt; camInit = true; }
            float k = 1f - Mathf.Exp(-dt * 5f);
            camYaw = Mathf.LerpAngle(camYaw, yaw, k);
            camPitch = Mathf.Lerp(camPitch, pitch, k);
            camDist = Mathf.Lerp(camDist, dist, k);
            camTarget = Vector3.Lerp(camTarget, tgt, k);
            Vector3 back = Quaternion.Euler(camPitch, camYaw, 0f) * Vector3.back;
            float allowed = camDist;
            RaycastHit[] hits = Physics.SphereCastAll(camTarget, 0.25f, back, camDist, Physics.DefaultRaycastLayers & ~(1 << DecalStudio.HitLayer), QueryTriggerInteraction.Ignore);
            foreach (RaycastHit h in hits)
            {
                if (h.rigidbody != null) continue;
                if (h.distance > 0f && h.distance < allowed) allowed = h.distance;
            }
            Vector3 p = camTarget + back * Mathf.Max(1.2f, allowed - 0.1f);
            if (p.y < 0.25f) p.y = 0.25f;
            g.cam.transform.position = p;
            // sag tarafta panel var: arabayi ekranin sol kismina al (kamerayi biraz saga cevir)
            float vf = g.cam.fieldOfView * Mathf.Deg2Rad * 0.5f;
            float hf = Mathf.Atan(Mathf.Tan(vf) * g.cam.aspect);
            float off = Mathf.Atan((0.5f - 0.3f) * 2f * Mathf.Tan(hf)) * Mathf.Rad2Deg;
            g.cam.transform.rotation = Quaternion.LookRotation(camTarget - p) * Quaternion.Euler(0f, off, 0f);
            g.cam.fieldOfView = Mathf.Lerp(g.cam.fieldOfView, 55f, k);
        }
    }
}
