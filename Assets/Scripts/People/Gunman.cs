using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public enum Faction { Police, Gang }

    /// <summary>Silahli yaya: yaya polis ya da cete uyesi. Oyuncuya yaklasir, gorurse ates eder.</summary>
    public class Gunman : MonoBehaviour
    {
        public static readonly List<Gunman> All = new List<Gunman>();
        public Faction faction;
        public Person body;
        public Rigidbody rb;
        CapsuleCollider col;
        public float hp = 100f;
        public bool dead, hostile = true, leaving;
        public float deadT, leaveT;
        public bool mission;
        float fireT, groundY, losT, strafe;
        bool los;
        public float accuracy = 0.32f, range = 26f, damage = 7f;

        public static Gunman Spawn(Vector3 pos, Faction f, float yaw = 0f)
        {
            GameObject go = new GameObject(f == Faction.Police ? "polis_yaya" : "cete");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Gunman g = go.AddComponent<Gunman>();
            g.faction = f;
            g.body = Person.Create(go.transform, Game.I.rnd, f == Faction.Police ? "cop" : "ped");
            g.body.armed = true;
            g.rb = go.AddComponent<Rigidbody>();
            g.rb.isKinematic = true;
            g.rb.mass = 80f;
            g.col = go.AddComponent<CapsuleCollider>();
            g.col.isTrigger = true;
            g.col.height = 1.8f;
            g.col.radius = 0.32f;
            g.col.center = new Vector3(0, 0.9f, 0);
            g.groundY = pos.y;
            g.fireT = 1f + (float)Game.I.rnd.NextDouble();
            g.strafe = (float)Game.I.rnd.NextDouble() < 0.5f ? 1f : -1f;
            if (f == Faction.Gang) { g.accuracy = 0.26f; g.damage = 6f; }
            All.Add(g);
            return g;
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        bool ShouldAttack()
        {
            if (faction == Faction.Gang) return hostile;
            return Wanted.I != null && Wanted.I.stars >= 2;
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null) return;
            float dt = Time.deltaTime;
            if (dead) { deadT += dt; return; }
            if (g.state != GameState.Playing) { body.speed = 0f; return; }
            Vector3 p = transform.position;
            if (leaving || (faction == Faction.Police && Wanted.I.stars == 0 && !mission))
            {
                leaving = true;
                leaveT += dt;
                Move(Util.Flat(p - g.PlayerPos).normalized, 1.4f, dt);
                return;
            }
            if (faction == Faction.Gang && !hostile)
            {
                // tetiklenene kadar mekanda bekle
                body.speed = 0f;
                return;
            }
            Vector3 tp = g.PlayerPos;
            float d = Util.FlatDist(p, tp);
            losT -= dt;
            if (losT <= 0f)
            {
                losT = 0.35f;
                RaycastHit h;
                los = !Physics.Linecast(p + Vector3.up * 1.5f, tp + Vector3.up * 1.2f, out h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.rigidbody != null || h.collider.GetComponent<CharacterController>() != null;
            }
            Vector3 to = Util.Flat(tp - p);
            bool attack = ShouldAttack();
            if (attack && los && d < range)
            {
                // dur, hedefe don, yana kay, ates et
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), dt * 8f);
                if (d > 9f) Move(to.normalized, 2.2f, dt);
                else Move(Vector3.Cross(Vector3.up, to.normalized) * strafe, 1.2f, dt);
                fireT -= dt;
                if (fireT <= 0f)
                {
                    fireT = faction == Faction.Police ? 1.1f : 1.35f;
                    Fire(tp, d);
                }
            }
            else if (d > 2f)
            {
                Move(to.normalized, faction == Faction.Police ? 5.2f : 4f, dt);
            }
            else
            {
                body.speed = 0f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized + transform.forward * 0.01f), dt * 8f);
            }
        }

        void Move(Vector3 dir, float sp, float dt)
        {
            Vector3 p = transform.position;
            if (Physics.Raycast(p + Vector3.up, dir, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                dir = Quaternion.Euler(0, 70f * strafe, 0) * dir;
                if (Physics.Raycast(p + Vector3.up, dir, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { strafe = -strafe; body.speed = 0; return; }
            }
            p += dir * sp * dt;
            RaycastHit h;
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null)
                groundY = h.point.y;
            p.y = Mathf.MoveTowards(p.y, groundY, dt * 3f);
            transform.position = p;
            if (sp > 2.5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 8f);
            body.speed = sp;
        }

        void Fire(Vector3 tp, float d)
        {
            Game g = Game.I;
            body.Shoot();
            Vector3 muzzle = transform.position + Vector3.up * 1.4f + transform.forward * 0.5f;
            float acc = accuracy * Mathf.Lerp(1.3f, 0.5f, d / range);
            if (g.inCar) acc *= 0.75f;
            bool hit = g.rnd.NextDouble() < acc;
            Vector3 aim = tp + Vector3.up * 1.1f + (hit ? Vector3.zero : Random.insideUnitSphere * 1.5f);
            FX.Flash(muzzle);
            FX.Tracer(muzzle, aim);
            Sfx.Play(Sfx.gun, muzzle, 0.6f);
            if (hit)
            {
                if (g.inCar && g.car != null) { g.car.Damage(30f, aim, false); g.HurtPlayer(damage * 0.35f); }
                else g.HurtPlayer(damage);
            }
        }

        public void Shot(float dmg, Vector3 dir, bool byPlayer)
        {
            if (dead) return;
            hp -= dmg;
            FX.Blood(transform.position + Vector3.up * 1.3f);
            hostile = true;
            if (faction == Faction.Gang)
                foreach (Gunman o in All)
                    if (o != null && o != this && !o.dead && o.faction == Faction.Gang && Vector3.Distance(o.transform.position, transform.position) < 20f) o.hostile = true;
            if (hp <= 0f) Kill(dir * 2f, byPlayer);
            else body.Hit();
        }

        public void Kill(Vector3 vel, bool byPlayer)
        {
            if (dead) return;
            dead = true;
            body.down = true;
            body.armed = false;
            col.isTrigger = false;
            rb.isKinematic = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.velocity = vel * 0.6f + Vector3.up * Mathf.Min(4f, 1.5f + vel.magnitude * 0.1f);
            if (byPlayer && Wanted.I != null && !mission) Wanted.I.Crime(faction == Faction.Police ? 1.5f : 0.4f, transform.position);
            if (byPlayer && Story.I != null) Story.I.OnKill(this);
        }

        void OnTriggerEnter(Collider other)
        {
            if (dead) return;
            Rigidbody orb = other.attachedRigidbody;
            if (orb == null) return;
            Vehicle v = orb.GetComponent<Vehicle>();
            if (v != null && orb.velocity.magnitude > 4f) Kill(orb.velocity, v.isPlayer);
        }
    }
}
