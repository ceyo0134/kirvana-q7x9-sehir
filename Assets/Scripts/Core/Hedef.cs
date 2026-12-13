using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Gorev / ehliyet / bolum hedef isareti: zemine oturan sinyal halkasi, ince isik huzmesi ve uzerinde donen elmas.
    /// Tek parca, renk ve boyut gorev turune gore ayarlanir.
    /// </summary>
    public class Hedef : MonoBehaviour
    {
        const int N = 20;
        Transform[] seg = new Transform[N];
        Transform beam, gem, gem2, disc;
        Renderer[] segR = new Renderer[N];
        Renderer beamR, gemR, gem2R, discR;
        float radius = 3f, bob;
        Color col = Color.yellow;

        public static Hedef Build(Transform parent)
        {
            GameObject root = new GameObject("hedef");
            root.transform.SetParent(parent, false);
            Hedef h = root.AddComponent<Hedef>();
            h.Make();
            return h;
        }

        void Make()
        {
            Material m = Mats.Emit(Color.yellow, 1.4f), f = Mats.Fade(new Color(1f, 0.85f, 0.1f, 0.25f));
            for (int i = 0; i < N; i++)
            {
                GameObject s = Prims.Part(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(1f, 0.12f, 0.4f), m, false);
                seg[i] = s.transform; segR[i] = s.GetComponent<Renderer>();
            }
            GameObject d = Prims.Part(PrimitiveType.Cylinder, transform, new Vector3(0, 0.06f, 0), new Vector3(6f, 0.02f, 6f), f, false);
            disc = d.transform; discR = d.GetComponent<Renderer>();
            GameObject b = Prims.Part(PrimitiveType.Cylinder, transform, new Vector3(0, 30f, 0), new Vector3(0.7f, 30f, 0.7f), f, false);
            beam = b.transform; beamR = b.GetComponent<Renderer>();
            GameObject gm = Prims.Part(PrimitiveType.Cube, transform, new Vector3(0, 7f, 0), new Vector3(1.3f, 1.3f, 1.3f), m, false);
            gem = gm.transform; gemR = gm.GetComponent<Renderer>();
            gem.rotation = Quaternion.Euler(45f, 0f, 45f);
            GameObject g2 = Prims.Part(PrimitiveType.Cube, transform, new Vector3(0, 7f, 0), new Vector3(0.9f, 0.9f, 0.9f), Mats.Emit(Color.white, 1.2f), false);
            gem2 = g2.transform; gem2R = g2.GetComponent<Renderer>();
        }

        public void Set(Vector3 p, float r, Color c)
        {
            transform.position = p;
            radius = Mathf.Max(1f, r);
            col = c;
            Material m = Mats.Emit(c, 1.5f), f = Mats.Fade(new Color(c.r, c.g, c.b, 0.22f)), fb = Mats.Fade(new Color(c.r, c.g, c.b, 0.3f));
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                seg[i].localPosition = new Vector3(Mathf.Sin(a) * radius, 0.1f, Mathf.Cos(a) * radius);
                seg[i].localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f);
                seg[i].localScale = new Vector3(radius * Mathf.PI * 2f / N * 1.05f, 0.12f, Mathf.Clamp(radius * 0.12f, 0.2f, 0.5f));
                segR[i].sharedMaterial = m;
            }
            disc.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            discR.sharedMaterial = f;
            beamR.sharedMaterial = fb;
            gemR.sharedMaterial = m;
            gem2R.sharedMaterial = Mats.Emit(Color.Lerp(c, Color.white, 0.6f), 1.2f);
            float gs = Mathf.Clamp(0.9f + radius * 0.12f, 1f, 2.2f);
            gem.localScale = Vector3.one * gs; gem2.localScale = Vector3.one * gs * 0.65f;
        }

        void Update()
        {
            bob += Time.deltaTime;
            float y = 6f + radius * 0.3f + Mathf.Sin(bob * 2.4f) * 0.5f;
            gem.localPosition = new Vector3(0, y, 0); gem2.localPosition = new Vector3(0, y, 0);
            gem.rotation = Quaternion.Euler(45f, bob * 110f, 45f);
            gem2.rotation = Quaternion.Euler(0f, -bob * 150f, 0f);
            float pulse = 1f + 0.06f * Mathf.Sin(bob * 4f);
            if (Ayarlar.reduceMotion || Ayarlar.epi) pulse = 1f;
            disc.localScale = new Vector3(radius * 2f * pulse, 0.02f, radius * 2f * pulse);
        }
    }
}
