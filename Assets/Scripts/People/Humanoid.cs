using UnityEngine;

namespace Kirvana
{
    /// <summary>Basit insan govdesi (kutular + kure) ve yurume animasyonu.</summary>
    public class Humanoid : MonoBehaviour
    {
        public Transform legL, legR, armL, armR, torso, head;
        public float speed;
        public bool down;
        public bool punching;
        float phase, punchT;

        static readonly Color[] shirts = {
            new Color(0.8f, 0.15f, 0.15f), new Color(0.15f, 0.35f, 0.75f), new Color(0.9f, 0.9f, 0.88f), new Color(0.15f, 0.55f, 0.3f),
            new Color(0.95f, 0.7f, 0.15f), new Color(0.3f, 0.3f, 0.32f), new Color(0.55f, 0.25f, 0.6f), new Color(0.1f, 0.1f, 0.12f), new Color(0.9f, 0.45f, 0.6f) };
        static readonly Color[] pants = { new Color(0.15f, 0.2f, 0.4f), new Color(0.12f, 0.12f, 0.13f), new Color(0.45f, 0.38f, 0.28f), new Color(0.35f, 0.35f, 0.38f) };
        static readonly Color[] skins = { new Color(0.96f, 0.8f, 0.68f), new Color(0.85f, 0.65f, 0.5f), new Color(0.62f, 0.44f, 0.32f), new Color(0.42f, 0.29f, 0.2f) };
        static readonly Color[] hairs = { new Color(0.1f, 0.08f, 0.06f), new Color(0.35f, 0.22f, 0.1f), new Color(0.75f, 0.6f, 0.35f), new Color(0.5f, 0.5f, 0.5f) };

        public static Humanoid Build(Transform parent, System.Random r, Color? shirt = null, Color? pant = null)
        {
            Color sh = shirt ?? shirts[r.Next(shirts.Length)];
            Color pa = pant ?? pants[r.Next(pants.Length)];
            Color sk = skins[r.Next(skins.Length)];
            Color hr = hairs[r.Next(hairs.Length)];
            float s = 0.92f + (float)r.NextDouble() * 0.16f;
            GameObject g = new GameObject("govde");
            g.transform.SetParent(parent, false);
            g.transform.localScale = Vector3.one * s;
            Humanoid h = g.AddComponent<Humanoid>();
            Material mSh = Mats.Color(sh, 0f, 0.15f), mPa = Mats.Color(pa, 0f, 0.1f), mSk = Mats.Color(sk, 0f, 0.3f), mHr = Mats.Color(hr, 0f, 0.2f);
            Material mShoe = Mats.Color(new Color(0.08f, 0.08f, 0.08f), 0f, 0.3f);
            h.torso = Prims.Part(PrimitiveType.Cube, g.transform, new Vector3(0, 1.2f, 0), new Vector3(0.44f, 0.6f, 0.24f), mSh).transform;
            Prims.Part(PrimitiveType.Cube, g.transform, new Vector3(0, 0.95f, 0), new Vector3(0.4f, 0.14f, 0.22f), mPa);
            h.head = Prims.Part(PrimitiveType.Sphere, g.transform, new Vector3(0, 1.67f, 0), new Vector3(0.25f, 0.28f, 0.26f), mSk).transform;
            Prims.Part(PrimitiveType.Sphere, h.head, new Vector3(0, 0.22f, -0.06f), new Vector3(1.05f, 0.65f, 1.05f), mHr);
            Prims.Part(PrimitiveType.Cube, g.transform, new Vector3(0, 1.5f, 0), new Vector3(0.12f, 0.1f, 0.12f), mSk);
            h.legL = Limb(g.transform, new Vector3(-0.11f, 0.9f, 0), new Vector3(0.16f, 0.88f, 0.18f), mPa, mShoe);
            h.legR = Limb(g.transform, new Vector3(0.11f, 0.9f, 0), new Vector3(0.16f, 0.88f, 0.18f), mPa, mShoe);
            h.armL = Limb(g.transform, new Vector3(-0.29f, 1.47f, 0), new Vector3(0.12f, 0.62f, 0.13f), mSh, mSk);
            h.armR = Limb(g.transform, new Vector3(0.29f, 1.47f, 0), new Vector3(0.12f, 0.62f, 0.13f), mSh, mSk);
            return h;
        }

        static Transform Limb(Transform parent, Vector3 pivot, Vector3 size, Material m, Material endMat)
        {
            GameObject p = new GameObject("eklem");
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pivot;
            Prims.Part(PrimitiveType.Cube, p.transform, new Vector3(0, -size.y * 0.42f, 0), new Vector3(size.x, size.y * 0.84f, size.z), m);
            Prims.Part(PrimitiveType.Cube, p.transform, new Vector3(0, -size.y * 0.92f, size.z * 0.15f), new Vector3(size.x * 1.05f, size.y * 0.16f, size.z * 1.4f), endMat);
            return p.transform;
        }

        public void Punch()
        {
            punchT = 0.35f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (down)
            {
                legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(10, 0, 8), dt * 6);
                legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(-15, 0, -6), dt * 6);
                armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(0, 0, -100), dt * 6);
                armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(0, 0, 110), dt * 6);
                return;
            }
            float sp = Mathf.Min(speed, 8f);
            phase += dt * (2.2f + sp * 1.6f);
            float amp = Mathf.Clamp01(sp / 2f) * (sp > 4f ? 42f : 30f);
            float a = Mathf.Sin(phase) * amp;
            legL.localRotation = Quaternion.Euler(a, 0, 0);
            legR.localRotation = Quaternion.Euler(-a, 0, 0);
            armL.localRotation = Quaternion.Euler(-a * 0.8f, 0, -4);
            if (punchT > 0f)
            {
                punchT -= dt;
                float k = Mathf.Sin((0.35f - punchT) / 0.35f * Mathf.PI);
                armR.localRotation = Quaternion.Euler(-90f * k, 0, 4);
            }
            else armR.localRotation = Quaternion.Euler(a * 0.8f, 0, 4);
            torso.localRotation = Quaternion.Euler(sp > 4f ? 8f : 2f, Mathf.Sin(phase) * 4f * Mathf.Clamp01(sp / 2f), 0);
        }
    }
}
