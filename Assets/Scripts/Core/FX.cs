using UnityEngine;

namespace Kirvana
{
    /// <summary>Basit efektler: mermi izi, namlu parlamasi, patlama ve duman.</summary>
    public class FxLife : MonoBehaviour
    {
        public float life = 0.1f, grow = 0f, rise = 0f;
        float t;

        void Update()
        {
            t += Time.deltaTime;
            if (grow != 0f) transform.localScale += Vector3.one * grow * Time.deltaTime;
            if (rise != 0f) transform.position += Vector3.up * rise * Time.deltaTime;
            if (t >= life) Destroy(gameObject);
        }
    }

    public static class FX
    {
        static GameObject Make(PrimitiveType t, Vector3 p, Vector3 s, Material m, float life, float grow = 0f, float rise = 0f)
        {
            GameObject g = Prims.Part(t, null, p, s, m);
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            FxLife l = g.AddComponent<FxLife>();
            l.life = life; l.grow = grow; l.rise = rise;
            return g;
        }

        public static void Tracer(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.1f) return;
            GameObject g = Make(PrimitiveType.Cube, (a + b) * 0.5f, new Vector3(0.025f, 0.025f, len), Mats.Emit(new Color(1f, 0.85f, 0.4f), 2.5f), 0.05f);
            g.transform.rotation = Quaternion.LookRotation(d);
        }

        public static void Flash(Vector3 p)
        {
            if (!Erisim.AllowFlash()) return;
            Make(PrimitiveType.Sphere, p, Vector3.one * 0.18f, Mats.Emit(new Color(1f, 0.75f, 0.3f), 3f), 0.05f);
        }

        public static void Blood(Vector3 p)
        {
            Make(PrimitiveType.Sphere, p, Vector3.one * 0.12f, Mats.Color(new Color(0.5f, 0.02f, 0.02f)), 0.25f, 0.6f);
        }

        public static void Explosion(Vector3 p)
        {
            if (Erisim.AllowFlash())
            {
                Make(PrimitiveType.Sphere, p + Vector3.up, Vector3.one * 1.5f, Mats.Emit(new Color(1f, 0.55f, 0.1f), 3f), 0.45f, 14f);
                Make(PrimitiveType.Sphere, p + Vector3.up * 1.5f, Vector3.one * 1f, Mats.Emit(new Color(1f, 0.85f, 0.3f), 3f), 0.3f, 10f);
            }
            else
            {
                // epilepsi guvenli / flas siniri: parlama yok, yavas buyuyen koyu turuncu bulut
                Make(PrimitiveType.Sphere, p + Vector3.up, Vector3.one * 1.2f, Mats.Fade(new Color(0.55f, 0.28f, 0.1f, 0.5f)), 1.4f, 2.5f, 3f);
            }
            Material smoke = Mats.Color(new Color(0.12f, 0.12f, 0.13f), 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 o = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(1f, 2.5f), Random.Range(-1.5f, 1.5f));
                Make(PrimitiveType.Sphere, p + o, Vector3.one * Random.Range(1f, 2f), Mats.Fade(new Color(0.18f, 0.18f, 0.19f, 0.45f)), Random.Range(1.8f, 3f), 1.2f, Random.Range(2f, 4f));
            }
        }

        public static void Smoke(Vector3 p)
        {
            Make(PrimitiveType.Sphere, p + Random.insideUnitSphere * 0.2f, Vector3.one * 0.4f, Mats.Fade(new Color(0.32f, 0.32f, 0.34f, 0.32f)), 1.4f, 1.6f, 2.2f);
        }
    }
}
