using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Kaldirimda blok cevresinde yuruyen, bazen karsiya gecen yaya.</summary>
    public class Pedestrian : MonoBehaviour
    {
        public static readonly List<Pedestrian> All = new List<Pedestrian>();
        public Person body;
        public Rigidbody rb;
        CapsuleCollider col;
        int bx, bz, ci, dirSign;
        float speed, groundY;
        bool crossing;
        Vector3 target;
        public bool knocked;
        public bool keep;
        public bool angry;
        int hits;
        float atkT, angryT;
        public float knockT;
        float fleeT;
        Vector3 fleeDir;
        const float RING = 29.6f;

        public static Pedestrian Spawn(System.Random r, int bx, int bz, int corner, float t)
        {
            GameObject go = new GameObject("yaya");
            Pedestrian p = go.AddComponent<Pedestrian>();
            p.body = Person.Create(go.transform, r, "ped");
            p.rb = go.AddComponent<Rigidbody>();
            p.rb.isKinematic = true;
            p.rb.mass = 75f;
            p.col = go.AddComponent<CapsuleCollider>();
            p.col.isTrigger = true;
            p.col.height = 1.8f;
            p.col.radius = 0.3f;
            p.col.center = new Vector3(0, 0.9f, 0);
            p.bx = bx; p.bz = bz;
            p.dirSign = r.NextDouble() < 0.5 ? 1 : -1;
            p.speed = 1.1f + (float)r.NextDouble() * 0.6f;
            p.ci = corner & 3;
            Vector3 a = p.Corner(bx, bz, p.ci), b = p.Corner(bx, bz, (p.ci + p.dirSign + 4) & 3);
            go.transform.position = Vector3.Lerp(a, b, t);
            p.ci = (p.ci + p.dirSign + 4) & 3;
            p.target = b;
            All.Add(p);
            return p;
        }

        Vector3 Corner(int x, int z, int c)
        {
            float sx = (c == 2 || c == 3) ? 1f : -1f;
            float sz = (c == 1 || c == 2) ? 1f : -1f;
            return new Vector3(City.BC(x) + sx * RING, City.CURB, City.BC(z) + sz * RING);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        void NextTarget()
        {
            if (crossing)
            {
                crossing = false;
            }
            else if (Game.I.rnd.NextDouble() < 0.28)
            {
                // karsiya gec
                float sx = (ci == 2 || ci == 3) ? 1f : -1f;
                float sz = (ci == 1 || ci == 2) ? 1f : -1f;
                bool alongX = Game.I.rnd.NextDouble() < 0.5;
                int nx = bx + (alongX ? (int)sx : 0), nz = bz + (alongX ? 0 : (int)sz);
                if (nx >= 0 && nx < City.N && nz >= 0 && nz < City.N)
                {
                    float nsx = alongX ? -sx : sx, nsz = alongX ? sz : -sz;
                    int nc = nsx < 0 ? (nsz < 0 ? 0 : 1) : (nsz > 0 ? 2 : 3);
                    bx = nx; bz = nz; ci = nc;
                    target = Corner(bx, bz, ci);
                    crossing = true;
                    return;
                }
            }
            ci = (ci + dirSign + 4) & 3;
            target = Corner(bx, bz, ci);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (knocked)
            {
                knockT += dt;
                return;
            }
            if (angry) { AngryUpdate(dt); return; }
            Vector3 p = transform.position;
            Vector3 move;
            float sp;
            if (fleeT > 0f)
            {
                fleeT -= dt;
                sp = 5.2f;
                if (Physics.Raycast(p + Vector3.up, fleeDir, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    fleeDir = Quaternion.Euler(0, 90, 0) * fleeDir;
                move = fleeDir;
                if (fleeT <= 0f) target = Corner(bx, bz, ci);
            }
            else
            {
                Vector3 to = Util.Flat(target - p);
                if (to.magnitude < 0.6f) { NextTarget(); to = Util.Flat(target - p); }
                move = to.normalized;
                sp = crossing ? speed * 1.35f : speed;
            }
            p += move * sp * dt;
            RaycastHit h;
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null)
                groundY = h.point.y;
            p.y = Mathf.MoveTowards(p.y, groundY, dt * 3f);
            transform.position = p;
            if (move.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), dt * 8f);
            body.speed = sp;
        }

        /// <summary>Oyuncu yumruk atinca: bazi yayalar karsilik verir.</summary>
        public void Punched(Vector3 dir)
        {
            if (knocked) return;
            Game g = Game.I;
            if (!angry && body != null && body.legacy == null && g.rnd.NextDouble() < 0.4)
            {
                angry = true;
                hits = 0;
                angryT = 0f;
                atkT = 0.6f;
                fleeT = 0f;
                body.Hit();
                Sfx.Play(Sfx.punch, transform.position, 0.8f);
                Wanted.I.Crime(0.25f, transform.position);
                foreach (Pedestrian o in All)
                    if (o != this && !o.knocked && !o.angry && Vector3.Distance(o.transform.position, transform.position) < 14f) o.Flee(transform.position);
                return;
            }
            hits++;
            if (!angry || hits >= 2) { angry = false; Knock(dir * 5f, true); }
            else { body.Hit(); Sfx.Play(Sfx.punch, transform.position, 0.8f); }
        }

        void AngryUpdate(float dt)
        {
            Game g = Game.I;
            Vector3 p = transform.position;
            Vector3 pp = g.PlayerPos;
            float d = Util.FlatDist(p, pp);
            angryT += dt;
            if (g.inCar || d > 25f || angryT > 30f || g.state != GameState.Playing && g.state != GameState.Cutscene)
            {
                angry = false;
                if (g.state == GameState.Playing) Flee(pp);
                return;
            }
            if (g.state != GameState.Playing) { body.speed = 0f; return; }
            Vector3 to = Util.Flat(pp - p);
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 10f);
            if (d > 1.15f)
            {
                p += to.normalized * 4.4f * dt;
                RaycastHit h;
                if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null)
                    groundY = h.point.y;
                p.y = Mathf.MoveTowards(p.y, groundY, dt * 3f);
                transform.position = p;
                body.speed = 4.4f;
            }
            else body.speed = 0f;
            atkT -= dt;
            if (atkT <= 0f && d < 1.6f)
            {
                atkT = 0.95f;
                body.Punch();
                if (d < 1.45f)
                {
                    g.HurtPlayer(6f);
                    Sfx.Play(Sfx.punch, pp + Vector3.up, 1f);
                }
            }
        }

        public void Flee(Vector3 from)
        {
            if (knocked) return;
            Vector3 d = Util.Flat(transform.position - from);
            if (d.sqrMagnitude < 0.01f) d = transform.right;
            fleeDir = d.normalized;
            fleeT = 4f + (float)Game.I.rnd.NextDouble() * 3f;
        }

        public void Knock(Vector3 vel, bool byPlayer)
        {
            if (knocked) return;
            knocked = true;
            knockT = 0f;
            body.down = true;
            col.isTrigger = false;
            col.radius = 0.35f;
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.drag = 0.2f;
            rb.angularDrag = 1f;
            rb.velocity = vel * 0.75f + Vector3.up * (2.5f + vel.magnitude * 0.12f);
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            Sfx.Play(Sfx.punch, transform.position, 0.8f);
            if (byPlayer)
            {
                Wanted.I.Crime(vel.magnitude > 6f ? 1f : 0.5f, transform.position);
                Game.I.peopleHit++;
            }
            foreach (Pedestrian o in All)
                if (o != this && !o.knocked && Vector3.Distance(o.transform.position, transform.position) < 18f) o.Flee(transform.position);
        }

        public void Kill(Vector3 vel, bool byPlayer)
        {
            if (knocked) return;
            FX.Blood(transform.position + Vector3.up * 1.2f);
            Knock(vel, byPlayer);
        }

        public void Shot(Vector3 dir, bool byPlayer)
        {
            if (knocked) return;
            if (byPlayer) Wanted.I.Crime(0.5f, transform.position);
            Kill(dir * 2f, byPlayer);
        }

        void OnTriggerEnter(Collider other)
        {
            if (knocked) return;
            Rigidbody orb = other.attachedRigidbody;
            if (orb == null) return;
            Vehicle v = orb.GetComponent<Vehicle>();
            if (v == null) return;
            float s = orb.velocity.magnitude;
            if (s > 3f) Knock(orb.velocity, v.isPlayer);
            else if (s > 0.5f) Flee(orb.position);
        }
    }
}
