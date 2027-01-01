using UnityEngine;

namespace Kirvana
{
    /// <summary>Ucuncu sahis kamera: aracin arkasindan takip, parmakla dondurme, duvara carpmama.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public float yaw, pitch = 14f;
        public bool manual;
        public static bool inside = PlayerPrefs.GetInt("ic_kam", 0) == 1;
        float inYaw, inPitch;
        Vehicle glassCar;
        public static void ToggleInside() { inside = !inside; PlayerPrefs.SetInt("ic_kam", inside ? 1 : 0); }
        float lookIdle = 10f;
        float dist = 5f;
        Vector3 smoothPivot;
        bool init;

        public void Init(Camera c)
        {
            cam = c;
        }

        public void SnapBehind()
        {
            Vehicle cv = Game.I.inCar && Game.I.car != null ? Game.I.car : Game.I.rideCar;
            Transform t = cv != null ? cv.transform : Game.I.player.transform;
            yaw = t.eulerAngles.y;
            pitch = cv != null ? 12f : 14f;
            init = false;
        }

        /// <summary>Kamera arabanin icinde mi (ses boguklasir).</summary>
        public static bool Icerde { get { return Game.I != null && Game.I.rig != null && Game.I.rig.glassCar != null; } }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || cam == null || manual) return;
            float dt = Time.deltaTime;
            Vehicle cv = g.inCar && g.car != null ? g.car : g.rideCar;
            bool car = cv != null;
            if (car) Direksiyon.Ensure(cv);
            bool wantIn = car && inside && !Galerici.Active;
            if (glassCar != null && (glassCar != cv || !wantIn)) { glassCar.InteriorView(false); glassCar = null; cam.nearClipPlane = 0.3f; }
            if (wantIn)
            {
                if (glassCar != cv) { cv.InteriorView(true); glassCar = cv; }
                cam.nearClipPlane = 0.03f;      // her karede: tavan goze 8 cm, daha buyuk deger tavani keser
                Vector2 lk = Hud.look;
                if (lk.sqrMagnitude > 0.0001f) { inYaw = Mathf.Clamp(inYaw + lk.x * 0.22f * Ayarlar.sens, -120f, 120f); inPitch = Mathf.Clamp(inPitch - lk.y * 0.18f * Ayarlar.sens, -45f, 40f); lookIdle = 0f; }
                else { lookIdle += dt; if (lookIdle > 1.2f) { inYaw = Mathf.MoveTowards(inYaw, 0f, dt * 160f); inPitch = Mathf.MoveTowards(inPitch, 0f, dt * 80f); } }
                IcGoz.Kayit kg = IcGoz.Bul(cv.VisualModel);
                Vector3 eye = kg != null ? kg.goz : new Vector3(-cv.width * 0.21f, Mathf.Clamp(cv.roofY * 0.66f, 0.7f, 1.35f) + 0.34f, cv.body.center.z + cv.length * 0.10f - 0.6f);
                // govde yaylanmasi: goz de arabanin icinde kalir (gosterge / direksiyon kaymaz)
                Transform gv = cv.Govde;
                if (gv != null) eye = gv.localPosition + gv.localRotation * eye;
                cam.transform.position = cv.transform.TransformPoint(eye);
                cam.transform.rotation = cv.transform.rotation * Quaternion.Euler(inPitch + 8f, inYaw, 0f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Ayarlar.fov + 8f, dt * 8f);
                init = false;
                return;
            }
            Vector2 look = Hud.look;
            if (look.sqrMagnitude > 0.0001f)
            {
                yaw += look.x * 0.22f * Ayarlar.sens;
                pitch = Mathf.Clamp(pitch - look.y * 0.18f * Ayarlar.sens, -10f, 65f);
                lookIdle = 0f;
            }
            else lookIdle += dt;

            Vector3 pivot;
            float wantDist, height;
            if (car)
            {
                Vehicle v = cv;
                pivot = v.transform.position + Vector3.up * (v.roofY * 0.75f + 0.5f + Ayarlar.camHeight);
                float sp = v.Speed;
                wantDist = (v.length * 0.75f + 3.2f) * Ayarlar.camDist + Mathf.Clamp(sp * 0.06f, 0f, 2.5f);
                height = 0f;
                if (lookIdle > 1.6f && Ayarlar.autoCenter)
                {
                    Vector3 vel = Util.Flat(v.rb.velocity);
                    Vector3 f = Util.Flat(v.transform.forward);
                    Vector3 dirv = (sp > 3f && Vector3.Dot(vel, f) > 0f) ? vel : f;
                    if (v.ForwardSpeed < -2f) dirv = f;
                    float targetYaw = Mathf.Atan2(dirv.x, dirv.z) * Mathf.Rad2Deg;
                    yaw = Mathf.LerpAngle(yaw, targetYaw, dt * (Ayarlar.CalmCamera ? 0.9f + sp * 0.03f : 1.5f + sp * 0.08f));
                    pitch = Mathf.Lerp(pitch, 11f - Ayarlar.camHeight * 2f, dt * 1.5f);
                }
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Ayarlar.fov + (Ayarlar.speedFov && !Ayarlar.CalmCamera ? Mathf.Clamp(sp * 0.25f, 0f, 14f) : 0f), dt * (Ayarlar.CalmCamera ? 0.8f : 2f));
            }
            else
            {
                pivot = g.player.transform.position + Vector3.up * (1.6f + Ayarlar.camHeight * 0.5f);
                wantDist = 4.4f * Ayarlar.camDist;
                height = 0f;
                if (lookIdle > 2.5f && g.player.body.speed > 2f && Ayarlar.autoCenter)
                {
                    float targetYaw = g.player.transform.eulerAngles.y;
                    yaw = Mathf.LerpAngle(yaw, targetYaw, dt * 1.2f);
                }
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Ayarlar.fov - 2f, dt * 2f);
            }
            if (!init) { smoothPivot = pivot; dist = wantDist; init = true; }
            smoothPivot = Vector3.Lerp(smoothPivot, pivot, 1f - Mathf.Exp(-dt * (Ayarlar.CalmCamera ? 9f : 18f)));
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            // carpisma kontrolu
            float allowed = wantDist;
            RaycastHit[] hits = Physics.SphereCastAll(smoothPivot, 0.3f, back, wantDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit h in hits)
            {
                if (h.rigidbody != null) continue;
                if (h.collider is CharacterController) continue;
                if (h.distance > 0f && h.distance < allowed) allowed = h.distance;
            }
            allowed = Mathf.Max(allowed, 1.0f);
            dist = allowed < dist ? allowed : Mathf.Lerp(dist, allowed, dt * 3f);
            Vector3 p = smoothPivot + back * dist + Vector3.up * height;
            if (p.y < 0.4f) p.y = 0.4f;
            cam.transform.position = p;
            cam.transform.rotation = Quaternion.LookRotation(smoothPivot - p + Vector3.up * 0.2f);
        }
    }
}
