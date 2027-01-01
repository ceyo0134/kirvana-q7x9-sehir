using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Gorsel gocme (Car Parking / mobil oyunlardaki gibi): carpma aninda govde modelinin carpma noktasina yakin noktalari
    /// carpma yonunde iceri itilir. Sadece gorsel: carpisma kutusu, surus ve hiz degismez (motor hasari ayrica Vehicle.health ile).
    /// Hesap sadece carpma aninda yapilir, her karede degil. Online: kendi arabanin gocukleri digerlerine gonderilir.
    /// </summary>
    public class CarDents : MonoBehaviour
    {
        class Part
        {
            public MeshFilter mf;
            public Mesh mesh;
            public Vector3[] orig, cur, norm0, norm;
        }

        readonly List<Part> parts = new List<Part>();
        Vehicle v;
        float lastT = -1f;
        bool setup;
        public float total;                 // toplam gocme (oyun mantigi/istatistik icin)

        const float MaxDisp = 0.5f;        // bir nokta en fazla bu kadar iceri girer

        public static bool Has(Vehicle v) { return v != null && v.GetComponent<CarDents>() != null; }

        /// <summary>Carpma: dunya koordinatinda nokta, carpma normali (arabaya dogru), siddet (impuls/kutle).</summary>
        public static void Hit(Vehicle v, Vector3 worldPt, Vector3 worldNormal, float imp, bool send)
        {
            if (v == null || imp < 2.5f) return;
            Camera cam = Game.I != null ? Game.I.cam : null;
            if (!v.isPlayer && !v.remote && cam != null && (cam.transform.position - worldPt).sqrMagnitude > 90f * 90f) return;
            CarDents d = v.GetComponent<CarDents>();
            if (d == null) d = v.gameObject.AddComponent<CarDents>();
            if (Time.time - d.lastT < 0.12f) return;
            d.lastT = Time.time;
            Vector3 lp = v.transform.InverseTransformPoint(worldPt);
            Vector3 ln = v.transform.InverseTransformDirection(worldNormal).normalized;
            float s = Mathf.Clamp(imp, 0f, 40f);
            d.Apply(lp, ln, s);
            if (send && v.isPlayer && Online.InRoom && Online.I != null) Online.I.SendDent(lp, ln, s);
        }

        void Setup()
        {
            setup = true;
            v = GetComponent<Vehicle>();
            parts.Clear();
            foreach (string n in new[] { "body", "lod1" })
            {
                Transform t = transform.Find(n);
                if (t == null) continue;
                MeshFilter mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                Mesh m = Instantiate(mf.sharedMesh);
                m.name = mf.sharedMesh.name + "_ezik";
                m.MarkDynamic();
                mf.sharedMesh = m;
                Part p = new Part { mf = mf, mesh = m, orig = m.vertices, norm0 = m.normals };
                p.cur = (Vector3[])p.orig.Clone();
                p.norm = p.norm0 != null && p.norm0.Length == p.orig.Length ? (Vector3[])p.norm0.Clone() : null;
                parts.Add(p);
            }
        }

        /// <summary>Arabanin kendi koordinatinda: lp nokta, ln iceri yon, s siddet. Her cihazda ayni sonucu verir.</summary>
        public void Apply(Vector3 lp, Vector3 ln, float s)
        {
            if (!setup) Setup();
            // siddete gore yaricap ve derinlik: surtunme kucuk, kafa kafaya buyuk
            float radius = Mathf.Clamp(0.4f + s * 0.06f, 0.4f, 1.6f);
            float depth = Mathf.Clamp((s - 2f) * 0.032f, 0f, 0.42f);
            if (depth <= 0f) return;
            total += depth;
            foreach (Part p in parts)
            {
                if (p.mf == null) continue;
                Transform t = p.mf.transform;
                // arabanin koordinatindan parcanin kendi koordinatina
                Vector3 mp = t.InverseTransformPoint(transform.TransformPoint(lp));
                Vector3 md = t.InverseTransformDirection(transform.TransformDirection(ln)).normalized;
                float r2 = radius * radius;
                // surucunun cevresi ezilmez: tavan / gogus ic kameranin icine girmesin
                IcGoz.Kayit kg = IcGoz.Bul(v != null && v.def != null ? v.VisualModel : null);
                Vector3 goz = kg != null ? kg.goz : Vector3.zero;
                bool any = false;
                Vector3[] cur = p.cur, org = p.orig;
                for (int i = 0; i < cur.Length; i++)
                {
                    Vector3 dv = cur[i] - mp;
                    float d2 = dv.sqrMagnitude;
                    if (d2 > r2) continue;
                    float k = 1f - Mathf.Sqrt(d2) / radius;
                    k *= k;
                    if (kg != null)
                    {
                        float gu = (org[i] - goz).magnitude;
                        if (gu < 1.3f) k *= Mathf.SmoothStep(0f, 1f, (gu - 0.75f) / 0.55f);
                        if (k <= 0f) continue;
                    }
                    // kucuk, her cihazda ayni "kirisiklik": nokta numarasina gore
                    float wob = 0.8f + 0.4f * Hash(i);
                    Vector3 nv = cur[i] + md * (depth * k * wob);
                    Vector3 off = nv - org[i];
                    if (off.sqrMagnitude > MaxDisp * MaxDisp) nv = org[i] + off.normalized * MaxDisp;
                    cur[i] = nv;
                    if (p.norm != null) p.norm[i] = Vector3.Normalize(Vector3.Lerp(p.norm[i], -md + p.norm[i] * 0.5f, k * 0.35f));
                    any = true;
                }
                if (!any) continue;
                p.mesh.vertices = cur;
                if (p.norm != null) p.mesh.normals = p.norm;
                p.mesh.RecalculateBounds();
            }
        }

        static float Hash(int i)
        {
            uint x = (uint)i * 2654435761u;
            x ^= x >> 13; x *= 1274126177u; x ^= x >> 16;
            return (x & 0xffff) / 65535f;
        }

        /// <summary>Tamir: butun gocukler duzelir.</summary>
        public void RepairAll()
        {
            total = 0f;
            foreach (Part p in parts)
            {
                if (p.mesh == null) continue;
                System.Array.Copy(p.orig, p.cur, p.orig.Length);
                p.mesh.vertices = p.cur;
                if (p.norm != null) { System.Array.Copy(p.norm0, p.norm, p.norm0.Length); p.mesh.normals = p.norm; }
                p.mesh.RecalculateBounds();
            }
        }

        public static void Repair(Vehicle v, bool send)
        {
            if (v == null) return;
            CarDents d = v.GetComponent<CarDents>();
            if (d != null) d.RepairAll();
            if (send && v.isPlayer && Online.InRoom && Online.I != null) Online.I.SendDent(Vector3.zero, Vector3.zero, -1f);
        }

        /// <summary>Gorunus degisti (body kit vb.): eski gocuk verisini birak, yeni modelde yeniden kurulur.</summary>
        public void ResetVisual()
        {
            foreach (Part p in parts) if (p.mesh != null) Destroy(p.mesh);
            parts.Clear();
            setup = false;
            total = 0f;
        }

        void OnDestroy()
        {
            foreach (Part p in parts) if (p.mesh != null) Destroy(p.mesh);
        }
    }
}
