using UnityEngine;

namespace Kirvana
{
    /// <summary>Yaya oyuncu: kos, zipla, yumruk at, arabaya bin.</summary>
    public class PlayerOnFoot : MonoBehaviour
    {
        public CharacterController cc;
        public Humanoid body;
        float vy;
        public float knockT;
        Vector3 push;
        float punchCd;

        public void Init()
        {
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0, 0.92f, 0);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 55f;
            cc.skinWidth = 0.04f;
            body = Humanoid.Build(transform, new System.Random(42), new Color(0.95f, 0.95f, 0.93f), new Color(0.16f, 0.24f, 0.45f));
        }

        void Update()
        {
            if (Game.I == null || Game.I.inCar || Game.I.state != GameState.Playing) { if (body != null) body.speed = 0; return; }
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
            Transform ct = Game.I.cam.transform;
            Vector3 f = Util.Flat(ct.forward).normalized, r = Util.Flat(ct.right).normalized;
            Vector3 dir = f * m.y + r * m.x;
            float mag = Mathf.Clamp01(dir.magnitude);
            float sp = mag < 0.12f ? 0f : (mag > 0.85f || Hud.sprint ? 7f : 3.2f);
            if (cc.isGrounded)
            {
                vy = -2f;
                if (Hud.jumpTap) vy = 5.6f;
            }
            else vy -= 19f * dt;
            Vector3 mv = (mag > 0.01f ? dir.normalized * sp : Vector3.zero) + Vector3.up * vy;
            cc.Move(mv * dt);
            if (mag > 0.12f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), dt * 12f);
            body.speed = sp;
            punchCd -= dt;
            if (Hud.punchTap && punchCd <= 0f) Punch();
            if (transform.position.y < -20f) Game.I.Respawn(Game.I.city.hospitalSpawn, "");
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
                if (p != null && !p.knocked)
                {
                    p.Knock(transform.forward * 5f, true);
                    any = true;
                }
            }
            Sfx.Play(Sfx.punch, c, any ? 1f : 0.3f);
        }

        public void HitByCar(Vector3 vel, Vehicle by)
        {
            if (knockT > 0f || Game.I.inCar) return;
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
