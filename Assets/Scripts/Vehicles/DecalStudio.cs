using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Dokunmatik cikartma studyosu: tam ekran araba; arabaya dokun = ekle, cikartmayi surukle = tasi,
    /// iki parmak = buyut/dondur (secili yoksa yakinlastir), bosta kaydir = arabayi cevir.
    /// Cikartmanin yeri parmagin altindaki govde noktasindan bulunur (gorunmez carpisma kalibi).
    /// </summary>
    public static class DecalStudio
    {
        public static bool open;
        public static List<Decal> list = new List<Decal>();
        public static int sel = -1;
        public static int shape = 0;
        public static Color color = Color.white;
        public static float yaw = 90f, pitch = 10f, zoom = 1f;
        public static readonly List<Rect> ui = new List<Rect>();   // GUI koordinati (sol ust): buralara dokunus studyoya gitmez
        public static Vector3 selLocal;     // secili cikartmanin govdedeki yeri (isaretci icin)
        public static bool selKnown;
        public static string lastHit = "";

        public const int HitLayer = 30;
        static GameObject hitGo;
        static MeshCollider hitCol;
        static Transform body;
        static MeshFilter bodyMf;
        static float applyT;
        static bool dirty;

        // dokunus durumu: 0 yok, -1 arayuzde, 1 bekliyor (dokun/kaydir), 2 kamera, 3 cikartma surukle, 4 iki parmak
        static int mode;
        static Vector2 startPos;
        static float startT;
        static bool startOnCar;
        static Vector2 startGuiPos;
        static float pinchD0, pinchA0, size0, rot0, zoom0;

        public static void Open()
        {
            Vehicle car = ModShop.car;
            if (car == null || ModShop.pending == null) return;
            list = Decals.Parse(ModShop.pending.decals);
            sel = -1; selKnown = false; mode = 0;
            yaw = 90f; pitch = 10f; zoom = 1f;
            open = true;
            EnsureCollider();
        }

        public static void Close()
        {
            Commit(true);
            if (hitGo != null) Object.Destroy(hitGo);
            hitGo = null; hitCol = null; body = null; bodyMf = null;
            open = false; mode = 0;
        }

        static void EnsureCollider()
        {
            Vehicle car = ModShop.car;
            if (car == null) return;
            if (body == null) { body = car.transform.Find("body"); bodyMf = body != null ? body.GetComponent<MeshFilter>() : null; }
            if (bodyMf == null || bodyMf.sharedMesh == null) return;
            if (hitGo == null)
            {
                hitGo = new GameObject("cikartma_hedef");
                hitGo.layer = HitLayer;
                for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(HitLayer, i, true);   // arabayi itmesin
                hitCol = hitGo.AddComponent<MeshCollider>();
            }
            if (hitCol.sharedMesh != bodyMf.sharedMesh)
            {
                try { hitCol.sharedMesh = bodyMf.sharedMesh; } catch (System.Exception e) { Debug.LogWarning("cikartma kalibi: " + e.Message); }
            }
            hitGo.transform.SetPositionAndRotation(body.position, body.rotation);
            hitGo.transform.localScale = body.lossyScale;
        }

        /// <summary>Ekran noktasi (Input koordinati, sol alt) -> govde uzerinde cikartma yeri.</summary>
        public static bool Hit(Vector2 screen, out int side, out float u, out float v, out Vector3 local)
        {
            side = 0; u = v = 0f; local = Vector3.zero;
            Game g = Game.I;
            if (g == null || g.cam == null || hitCol == null || body == null || bodyMf == null) return false;
            Physics.SyncTransforms();
            Ray ray = g.cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            RaycastHit h;
            if (!Physics.Raycast(ray, out h, 60f, 1 << HitLayer, QueryTriggerInteraction.Collide)) return false;
            Vector3 p = body.InverseTransformPoint(h.point);
            Vector3 n = body.InverseTransformDirection(h.normal).normalized;
            Vector3 vd = body.InverseTransformDirection(-ray.direction).normalized;
            if (Vector3.Dot(n, vd) < 0f) n = -n;   // cift yuzlu govdede ice bakan yuz
            Bounds b = bodyMf.sharedMesh.bounds;
            Vector3 c = b.center, e = b.extents;
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ay > 0.62f && n.y > 0f) side = 2;
            else if (ax >= az) side = n.x < 0f ? 0 : 1;
            else side = n.z > 0f ? 3 : 4;
            switch (side)
            {
                case 0: case 1: u = (p.z - c.z) / e.z; v = (p.y - c.y) / e.y; break;
                case 2: u = (p.z - c.z) / e.z; v = -(p.x - c.x) / e.x; break;
                case 3: u = -(p.x - c.x) / e.x; v = (p.y - c.y) / e.y; break;
                default: u = (p.x - c.x) / e.x; v = (p.y - c.y) / e.y; break;
            }
            u = Mathf.Clamp(u, -1.2f, 1.2f); v = Mathf.Clamp(v, -1.2f, 1.2f);
            local = p;
            lastHit = "taraf=" + side + " u=" + u.ToString("0.00") + " v=" + v.ToString("0.00");
            return true;
        }

        static int FindAt(int side, float u, float v)
        {
            if (bodyMf == null) return -1;
            Vector3 e = bodyMf.sharedMesh.bounds.extents;
            int best = -1; float bd = 1e9f;
            for (int i = 0; i < list.Count; i++)
            {
                Decal d = list[i];
                if (d.side != side) continue;
                float su = side == 3 || side == 4 ? e.x : e.z, sv = side == 2 ? e.x : e.y;
                float du = (u - d.u) * su, dv = (v - d.v) * sv;
                float dist = Mathf.Sqrt(du * du + dv * dv);
                float lim = Mathf.Max(0.14f, d.size * 0.5f * Mathf.Max(1f, d.aspect * 0.7f));
                if (dist < lim && dist < bd) { bd = dist; best = i; }
            }
            return best;
        }

        public static void Apply(bool force)
        {
            dirty = true;
            if (!force && Time.unscaledTime - applyT < 0.06f) return;
            Commit(false);
        }

        public static void Commit(bool full)
        {
            if (ModShop.pending == null || ModShop.car == null) return;
            if (!dirty && !full) return;
            dirty = false;
            applyT = Time.unscaledTime;
            string js = Decals.Join(list);
            if (js == ModShop.pending.decals) return;
            ModShop.pending.decals = js;
            ModRig rig = ModShop.car.GetComponent<ModRig>();
            if (rig != null) rig.DecalsApply(ModShop.pending); else ModShop.Preview();
        }

        /// <summary>Ekrandaki noktaya yeni cikartma ekle (secili sekil/renk).</summary>
        public static bool AddAt(Vector2 screen)
        {
            int side; float u, v; Vector3 lp;
            if (!Hit(screen, out side, out u, out v, out lp)) return false;
            if (list.Count >= Decals.Max) return false;
            Decal nd = new Decal { shape = shape, color = color, side = side, u = u, v = v, size = 0.45f, aspect = shape == 18 ? 1.5f : (shape == 2 || shape == 3 ? 4f : 1f) };
            list.Add(nd);
            sel = list.Count - 1; selLocal = lp; selKnown = true;
            Apply(true);
            Sfx.UI(Sfx.pickup, 0.25f);
            return true;
        }

        /// <summary>Secili cikartmayi ekran noktasinin altina tasi.</summary>
        public static bool DragTo(Vector2 screen)
        {
            if (sel < 0 || sel >= list.Count) return false;
            int side; float u, v; Vector3 lp;
            if (!Hit(screen, out side, out u, out v, out lp)) return false;
            Decal d = list[sel];
            d.side = side; d.u = Mathf.Clamp(u, -1f, 1f); d.v = Mathf.Clamp(v, -1f, 1f);
            selLocal = lp; selKnown = true;
            Apply(false);
            return true;
        }

        static bool InUI(Vector2 screen)
        {
            Vector2 gp = new Vector2(screen.x, Screen.height - screen.y);
            foreach (Rect r in ui) if (r.Contains(gp)) return true;
            return false;
        }

        public static void Tick()
        {
            if (!open) return;
            if (ModShop.car == null || !ModShop.active) { Close(); return; }
            EnsureCollider();
            int n = Input.touchCount;
            if (n >= 2)
            {
                Touch t0 = Input.GetTouch(0), t1 = Input.GetTouch(1);
                Vector2 d = t1.position - t0.position;
                float dist = Mathf.Max(10f, d.magnitude), ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (mode != 4)
                {
                    if (InUI(t0.position) && InUI(t1.position)) return;
                    mode = 4; pinchD0 = dist; pinchA0 = ang;
                    if (sel >= 0 && sel < list.Count) { size0 = list[sel].size; rot0 = list[sel].rot; }
                    zoom0 = zoom;
                }
                float ratio = dist / pinchD0;
                if (sel >= 0 && sel < list.Count)
                {
                    list[sel].size = Mathf.Clamp(size0 * ratio, 0.06f, 4f);
                    list[sel].rot = Mathf.Repeat(rot0 - Mathf.DeltaAngle(pinchA0, ang), 360f);
                    Apply(false);
                }
                else zoom = Mathf.Clamp(zoom0 / ratio, 0.4f, 2.2f);
                return;
            }
            bool down, held, up; Vector2 pos;
            if (n == 1)
            {
                Touch t = Input.GetTouch(0);
                pos = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = !down && !up;
            }
            else
            {
                pos = Input.mousePosition;
                down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); held = Input.GetMouseButton(0) && !down;
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.01f && !InUI(pos))
                {
                    if (sel >= 0 && sel < list.Count) { list[sel].size = Mathf.Clamp(list[sel].size * (1f + wheel * 0.08f), 0.06f, 4f); Apply(true); }
                    else zoom = Mathf.Clamp(zoom * (1f - wheel * 0.08f), 0.4f, 2.2f);
                }
                if (!down && !held && !up)
                {
                    if (mode == 4 || mode == 3) Commit(true);
                    mode = 0; return;
                }
            }
            if (down)
            {
                if (InUI(pos)) { mode = -1; return; }
                startPos = pos; startT = Time.unscaledTime; mode = 1; startOnCar = false; lastMouse = Input.mousePosition;
                int side; float u, v; Vector3 lp;
                if (Hit(pos, out side, out u, out v, out lp))
                {
                    int idx = FindAt(side, u, v);
                    if (idx >= 0) { sel = idx; selLocal = lp; selKnown = true; mode = 3; Sfx.UI(Sfx.pickup, 0.15f); }
                    else startOnCar = true;
                }
                return;
            }
            if (held)
            {
                if (mode == 4) { mode = 0; return; }   // iki parmaktan teke donus: yeni hareket beklenir
                if (mode == 1 && (pos - startPos).magnitude > Screen.height * 0.02f) mode = 2;
                if (mode == 2)
                {
                    Vector2 dlt = n == 1 ? Input.GetTouch(0).deltaPosition : (Vector2)(Input.mousePosition) - lastMouse;
                    yaw += dlt.x * 180f / Mathf.Max(400f, Screen.width);
                    pitch = Mathf.Clamp(pitch - dlt.y * 90f / Mathf.Max(300f, Screen.height), -4f, 70f);
                }
                else if (mode == 3) DragTo(pos);
                lastMouse = Input.mousePosition;
                return;
            }
            if (up)
            {
                if (mode == 1 && Time.unscaledTime - startT < 0.6f)
                {
                    if (startOnCar) AddAt(pos);
                    else { sel = -1; selKnown = false; }
                }
                if (mode == 3) Commit(true);
                mode = 0;
            }
            lastMouse = Input.mousePosition;
        }
        static Vector2 lastMouse;

        // ---------------------------------------------------------------- secili cikartma islemleri
        public static void Delete()
        {
            if (sel < 0 || sel >= list.Count) return;
            list.RemoveAt(sel); sel = -1; selKnown = false; Apply(true);
        }

        public static void Duplicate()
        {
            if (sel < 0 || sel >= list.Count || list.Count >= Decals.Max) return;
            Decal c = list[sel].Clone();
            c.u = Mathf.Clamp(c.u + 0.15f, -1f, 1f);
            list.Add(c); sel = list.Count - 1; selKnown = false; Apply(true);
        }

        /// <summary>Karsi tarafa ayni cikartma (sol &lt;-&gt; sag; on/arka/ust icin yatay ayna).</summary>
        public static void MirrorSide()
        {
            if (sel < 0 || sel >= list.Count || list.Count >= Decals.Max) return;
            Decal c = list[sel].Clone();
            if (c.side == 0) c.side = 1; else if (c.side == 1) c.side = 0; else { c.u = -c.u; c.mirror = !c.mirror; }
            list.Add(c); sel = list.Count - 1; selKnown = false; Apply(true);
        }

        public static void SetShape(int s)
        {
            shape = s;
            if (sel >= 0 && sel < list.Count) { list[sel].shape = s; Apply(true); }
        }

        public static void SetColor(Color c)
        {
            color = c;
            if (sel >= 0 && sel < list.Count) { list[sel].color = c; Apply(false); }
        }

        /// <summary>Secili cikartmanin ekrandaki yeri (isaretci icin, GUI koordinati).</summary>
        public static bool SelScreen(out Vector2 gp)
        {
            gp = Vector2.zero;
            Game g = Game.I;
            if (!selKnown || sel < 0 || sel >= list.Count || body == null || g == null || g.cam == null) return false;
            Vector3 sp = g.cam.WorldToScreenPoint(body.TransformPoint(selLocal));
            if (sp.z <= 0f) return false;
            gp = new Vector2(sp.x, Screen.height - sp.y);
            return true;
        }
    }
}
