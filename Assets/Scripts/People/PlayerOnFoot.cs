using UnityEngine;

namespace Kirvana
{
    /// <summary>Yaya oyuncu: kos, zipla, yumruk, tabanca ile ates (hedefe otomatik nisan).</summary>
    public class PlayerOnFoot : MonoBehaviour
    {
        public CharacterController cc;
        public Person body;
        float vy;
        public float knockT;
        Vector3 push;
        float punchCd, fireCd, armedT;

        public void Init()
        {
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0, 0.92f, 0);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 55f;
            cc.skinWidth = 0.04f;
            body = Person.Create(transform, new System.Random(42), "player");
        }

        string bodyKod = "~";
        /// <summary>Oyuncunun gorunusu: herkeste kendi ozellestirmesi, kurucuda karakter dolabindan sectigi karakter.</summary>
        void CheckBody()
        {
            bool fnd = Account.I != null && Account.I.IsFounder;
            string want = (fnd ? "K" : "O") + Karakter.Ben;
            if (want == bodyKod && body != null) return;
            bodyKod = want;
            bool vis = body == null || body.gameObject.activeSelf;
            if (body != null) Destroy(body.gameObject);
            body = Karakter.Yap(transform, Karakter.Ben, fnd, 42);
            body.gameObject.SetActive(vis);
        }

        void Update()
        {
            CheckBody();
            Game g = Game.I;
            if (g == null || g.inCar || g.Riding || g.state != GameState.Playing) { if (body != null) body.speed = 0; return; }
            float dt = Time.deltaTime;
            if (knockT > 0f)
            {
                knockT -= dt;
                push.y -= 18f * dt;
                cc.Move(push * dt);
                push.x *= 0.96f; push.z *= 0.96f;
                if (knockT <= 0f) body.down = false;
                return;
            }
            Vector2 m = Hud.move;
            Transform ct = g.cam.transform;
            Vector3 f = Util.Flat(ct.forward).normalized, r = Util.Flat(ct.right).normalized;
            Vector3 dir = f * m.y + r * m.x;
            float mag = Mathf.Clamp01(dir.magnitude);
            float sp = mag < 0.12f ? 0f : (mag > 0.85f || Hud.sprint ? 6.8f : 3.1f);
            if (cc.isGrounded)
            {
                vy = -2f;
                if (Hud.jumpTap) vy = 5.6f;
            }
            else vy -= 19f * dt;
            Vector3 mv = (mag > 0.01f ? dir.normalized * sp : Vector3.zero) + Vector3.up * vy;
            cc.Move(mv * dt);
            armedT -= dt;
            if (mag > 0.12f && armedT <= 2.5f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), dt * 12f);
            body.speed = sp;
            body.armed = g.hasGun && armedT > 0f;
            punchCd -= dt;
            fireCd -= dt;
            if (Hud.punchTap && punchCd <= 0f) Punch();
            if (Hud.fire && fireCd <= 0f) Fire();
            if (transform.position.y < -20f) g.Respawn(g.city.hospitalSpawn, "");
        }

        void Punch()
        {
            punchCd = 0.45f;
            body.Punch();
            Vector3 c = transform.position + transform.forward * 0.8f + Vector3.up;
            Collider[] hits = Physics.OverlapSphere(c, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            bool any = false;
            foreach (Collider h in hits)
            {
                Pedestrian p = h.GetComponent<Pedestrian>();
                if (p != null && !p.knocked) { p.Punched(transform.forward); any = true; }
                Gunman gm = h.GetComponent<Gunman>();
                if (gm != null && !gm.dead) { gm.Shot(35f, transform.forward, true); any = true; }
            }
            Sfx.Play(Sfx.punch, c, any ? 1f : 0.3f);
        }

        /// <summary>En iyi hedefi sec: kameranin baktigi yone en yakin, gorus acisi icindeki dusman/yaya/arac.</summary>
        Transform PickTarget(out int kind)
        {
            kind = 0;
            Game g = Game.I;
            Vector3 eye = transform.position + Vector3.up * 1.4f;
            Vector3 cf = Util.Flat(g.cam.transform.forward).normalized;
            float best = 1e9f;
            Transform bt = null;
            foreach (Gunman gm in Gunman.All)
            {
                if (gm == null || gm.dead) continue;
                float s = Score(eye, cf, gm.transform.position, 40f, gm.hostile ? 0.6f : 1f);
                if (s < best) { best = s; bt = gm.transform; kind = 1; }
            }
            foreach (Pedestrian p in Pedestrian.All)
            {
                if (p == null || p.knocked) continue;
                float s = Score(eye, cf, p.transform.position, 25f, 1.6f);
                if (s < best) { best = s; bt = p.transform; kind = 2; }
            }
            Collider[] cs = Physics.OverlapSphere(transform.position, 35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (Collider c in cs)
            {
                Rigidbody rb = c.attachedRigidbody;
                if (rb == null) continue;
                Vehicle v = rb.GetComponent<Vehicle>();
                if (v == null || v.exploded) continue;
                float s = Score(eye, cf, v.transform.position, 35f, 1.3f);
                if (s < best) { best = s; bt = v.transform; kind = 3; }
            }
            return bt;
        }

        float Score(Vector3 eye, Vector3 cf, Vector3 p, float range, float w)
        {
            Vector3 to = p - eye;
            float d = Util.Flat(to).magnitude;
            if (d > range || d < 0.3f) return 1e9f;
            float ang = Vector3.Angle(cf, Util.Flat(to));
            if (ang > 38f) return 1e9f;
            RaycastHit h;
            if (Physics.Linecast(eye, p + Vector3.up * 1.0f, out h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null && h.collider.GetComponent<CharacterController>() == null)
                return 1e9f;
            return (ang * 1.5f + d) * w;
        }

        void Fire()
        {
            Game g = Game.I;
            if (!g.hasGun) { g.Message("Silahın yok! Silahçıdan al.", 1.5f); fireCd = 0.6f; return; }
            if (g.ammo <= 0) { g.Message("Mermi bitti! Silahçıdan mermi al.", 1.5f); fireCd = 0.6f; return; }
            fireCd = 0.28f;
            g.ammo--;
            armedT = 4f;
            body.armed = true;
            int kind;
            Transform t = PickTarget(out kind);
            Vector3 eye = transform.position + Vector3.up * 1.4f;
            Vector3 dir = t != null ? Util.Flat(t.position - transform.position).normalized : Util.Flat(g.cam.transform.forward).normalized;
            transform.rotation = Quaternion.LookRotation(dir);
            body.Shoot();
            Vector3 muzzle = eye + dir * 0.6f;
            FX.Flash(muzzle);
            Sfx.Play(Sfx.gun, muzzle, 0.9f);
            if (!Story.MissionTarget(t)) Wanted.I.Crime(0.12f, transform.position);
            Vector3 hitPoint = muzzle + dir * 30f;
            if (t != null)
            {
                hitPoint = t.position + Vector3.up * (kind == 3 ? 0.8f : 1.2f);
                float d = Vector3.Distance(eye, hitPoint);
                bool hit = Game.I.rnd.NextDouble() < Mathf.Lerp(0.95f, 0.6f, d / 40f);
                if (hit)
                {
                    if (kind == 1) t.GetComponent<Gunman>().Shot(50f, dir, true);
                    else if (kind == 2) t.GetComponent<Pedestrian>().Shot(dir, true);
                    else if (kind == 3) t.GetComponent<Vehicle>().Damage(140f, hitPoint, true);
                }
                else hitPoint += Random.insideUnitSphere * 1.5f;
            }
            else
            {
                RaycastHit h;
                if (Physics.Raycast(muzzle, dir, out h, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) hitPoint = h.point;
            }
            FX.Tracer(muzzle, hitPoint);
            // yakindakiler kacar
            foreach (Pedestrian p in Pedestrian.All)
                if (p != null && !p.knocked && Vector3.Distance(p.transform.position, transform.position) < 30f) p.Flee(transform.position);
        }

        public void HitByCar(Vector3 vel, Vehicle by)
        {
            if (knockT > 0f || Game.I.inCar || Game.I.Riding) return;
            float s = vel.magnitude;
            Game.I.HurtPlayer(s * 3.5f);
            knockT = 1.4f;
            body.down = true;
            push = vel * 0.6f + Vector3.up * (3f + s * 0.1f);
            Sfx.Play(Sfx.punch, transform.position, 1f);
        }

        public void Teleport(Vector3 p, float yaw)
        {
            cc.enabled = false;
            transform.position = p;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cc.enabled = true;
            vy = 0;
            knockT = 0;
            body.down = false;
        }
    }
}
