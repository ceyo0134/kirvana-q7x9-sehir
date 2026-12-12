using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Animasyonlu insan (Quaternius CC0 modelleri, legacy Animation). Model yoksa kutu figure duser.</summary>
    public class Person : MonoBehaviour
    {
        public Animation anim;
        public GameObject pistol;
        public Humanoid legacy;
        public float speed;
        public bool down, armed;
        [System.NonSerialized] public string prefabName = "";   // tekrar oynatma (replay) ayni modeli kursun
        string cur = "";
        float actionT;
        float walkRef = 1.45f, runRef = 5.2f;

        static bool loaded;
        static readonly List<GameObject> peds = new List<GameObject>();
        static GameObject playerPrefab, copPrefab, ozelPrefab;
        public static bool HasOzel { get { Load(); return ozelPrefab != null; } }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            foreach (GameObject g in Resources.LoadAll<GameObject>("People"))
            {
                if (g.name == "oyuncu") playerPrefab = g;
                else if (g.name == "ozel_kiz") ozelPrefab = g;   // sadece kurucu (ceyo0134)
                else if (g.name == "polis") copPrefab = g;
                else peds.Add(g);
            }
        }

        public static Person Create(Transform parent, System.Random r, string kind)
        {
            Load();
            GameObject prefab = null;
            bool ozel = kind == "ozel" && ozelPrefab != null;
            if (kind == "ozel") { prefab = ozelPrefab != null ? ozelPrefab : playerPrefab; kind = "player"; }
            else if (kind == "player") prefab = playerPrefab;
            else if (kind == "cop") prefab = copPrefab;
            else if (peds.Count > 0) prefab = peds[r.Next(peds.Count)];
            if (prefab == null && peds.Count > 0) prefab = peds[0];
            Person made = Make(prefab, parent, r, kind);
            if (ozel && made != null)
                foreach (SkinnedMeshRenderer smr in made.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { smr.quality = SkinQuality.Bone4; smr.updateWhenOffscreen = false; }
            return made;
        }

        /// <summary>Belirli bir modelle (ornegin hikaye karakterleri) insan olusturur.</summary>
        public static Person CreateNamed(Transform parent, string prefabName, System.Random r)
        {
            Load();
            GameObject prefab = null;
            if (prefabName == "polis") prefab = copPrefab;
            else if (prefabName == "oyuncu") prefab = playerPrefab;
            else if (prefabName == "ozel_kiz" && ozelPrefab != null) prefab = ozelPrefab;
            else foreach (GameObject g in peds) if (g.name == prefabName) { prefab = g; break; }
            if (prefab == null && peds.Count > 0) prefab = peds[r.Next(peds.Count)];
            Person p = Make(prefab, parent, r, "npc");
            p.transform.localScale = Vector3.one;
            return p;
        }

        static Person Make(GameObject prefab, Transform parent, System.Random r, string kind)
        {
            if (prefab == null)
            {
                GameObject h = new GameObject("govde");
                h.transform.SetParent(parent, false);
                Person lp = h.AddComponent<Person>();
                lp.legacy = Humanoid.Build(h.transform, r, kind == "player" ? (Color?)new Color(0.95f, 0.95f, 0.93f) : null, kind == "player" ? (Color?)new Color(0.16f, 0.24f, 0.45f) : null);
                return lp;
            }
            GameObject g = Object.Instantiate(prefab, parent);
            g.name = "govde";
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = City.LayerPeople;
            Person p = g.AddComponent<Person>();
            p.prefabName = prefab.name;
            p.anim = g.GetComponentInChildren<Animation>();
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                if (t.name == "Pistol") { p.pistol = t.gameObject; break; }
            if (p.pistol != null) p.pistol.SetActive(false);
            if (p.anim != null)
            {
                p.anim.cullingType = kind == "player" ? AnimationCullingType.AlwaysAnimate : AnimationCullingType.BasedOnRenderers;
                foreach (AnimationState s in p.anim)
                {
                    bool loop = s.name == "Idle" || s.name == "Walk" || s.name == "Run" || s.name == "Idle_Gun" || s.name == "Run_Shoot" || s.name == "Wave" || s.name == "Idle_Neutral";
                    s.wrapMode = loop ? WrapMode.Loop : (s.name == "Death" ? WrapMode.ClampForever : WrapMode.Once);
                }
                p.Play("Idle", 0f);
                if (p.anim["Idle"] != null) p.anim["Idle"].time = (float)r.NextDouble() * 2f;
            }
            float sc = 0.94f + (float)r.NextDouble() * 0.12f;
            if (kind != "player") g.transform.localScale = Vector3.one * sc;
            return p;
        }

        public void Play(string c, float fade = 0.15f)
        {
            if (anim == null || cur == c) return;
            AnimationState s = anim[c];
            if (s == null) return;
            if (s.wrapMode != WrapMode.Loop) s.time = 0f;
            if (fade <= 0f) anim.Play(c); else anim.CrossFade(c, fade);
            cur = c;
        }

        void Action(string c, float dur)
        {
            if (legacy != null) return;
            if (anim == null || anim[c] == null) return;
            cur = "";
            Play(c, 0.06f);
            actionT = dur;
        }

        public void Punch()
        {
            if (legacy != null) { legacy.Punch(); return; }
            Action("Punch_Right", 0.45f);
        }

        public void Shoot()
        {
            Action(speed > 3.5f ? "Run_Shoot" : "Gun_Shoot", 0.3f);
        }

        public void Hit()
        {
            Action("HitRecieve", 0.4f);
        }

        public void Wave()
        {
            Action("Wave", 1.6f);
        }

        void Update()
        {
            if (legacy != null)
            {
                legacy.speed = speed;
                legacy.down = down;
                return;
            }
            if (anim == null) return;
            if (pistol != null && pistol.activeSelf != (armed && !down)) pistol.SetActive(armed && !down);
            if (down) { Play("Death", 0.1f); return; }
            if (cur == "Death") cur = "";
            if (actionT > 0f) { actionT -= Time.deltaTime; return; }
            if (speed < 0.25f) Play(armed ? "Idle_Gun" : "Idle", 0.2f);
            else if (speed < 3.6f)
            {
                Play("Walk", 0.2f);
                AnimationState s = anim["Walk"];
                if (s != null) s.speed = Mathf.Clamp(speed / walkRef, 0.5f, 2f);
            }
            else
            {
                string c = armed ? "Run_Shoot" : "Run";
                if (anim[c] == null) c = "Run";
                Play(c, 0.2f);
                AnimationState s = anim[c];
                if (s != null) s.speed = Mathf.Clamp(speed / runRef, 0.7f, 1.6f);
            }
        }
    }
}
