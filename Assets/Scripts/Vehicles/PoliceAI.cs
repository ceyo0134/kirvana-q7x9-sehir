using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oyuncuyu kovalayan polis surucusu. Gorus varsa dogrudan, yoksa yol izgarasi uzerinden.</summary>
    public class PoliceAI : MonoBehaviour
    {
        public static readonly List<PoliceAI> All = new List<PoliceAI>();
        public Vehicle v;
        public bool hasLos;
        public bool leaving, deployed;
        float fireT = 2f;
        int gi = -1, gj = -1;
        float losT, stuckT, reverseT, obstacle = 999f, obsT;
        public float leaveT;

        public void Begin()
        {
            v = GetComponent<Vehicle>();
            v.SetSiren(true);
            v.health = 1400f;
            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        public void Leave()
        {
            if (leaving) return;
            leaving = true;
            v.SetSiren(false);
        }

        static bool Blocked(Vector3 a, Vector3 b)
        {
            RaycastHit h;
            if (Physics.Linecast(a, b, out h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return h.rigidbody == null && h.collider.GetComponent<CharacterController>() == null;
            return false;
        }

        void Update()
        {
            if (v == null || v.isPlayer) { if (v != null && v.isPlayer) { All.Remove(this); Destroy(this); } return; }
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            if (leaving)
            {
                leaveT += dt;
                Drive.Speed(v, 0f);
                return;
            }
            Vector3 tp = Game.I.PlayerPos, tv = Game.I.PlayerVel;
            float d = Util.FlatDist(pos, tp);
            losT -= dt;
            if (losT <= 0f)
            {
                losT = 0.3f;
                hasLos = d < 60f && !Blocked(pos + Vector3.up * 1.4f, tp + Vector3.up * 1.0f);
            }
            Vector3 aim;
            float target;
            float maxSp = v.def.maxSpeed * (0.55f + 0.06f * Wanted.I.stars);
            if (hasLos || d < 14f)
            {
                aim = tp + tv * Mathf.Clamp(d / 25f, 0f, 1f);
                float ps = tv.magnitude;
                target = d < 10f ? Mathf.Max(ps - 1f, Mathf.Clamp(d - 5f, 0f, 6f)) : Mathf.Min(maxSp, ps + 4f + d * 0.25f);
                gi = -1;
            }
            else
            {
                int ni, nj;
                City.NearestNode(pos, out ni, out nj);
                if (gi < 0)
                {
                    // onumdeki dugum
                    Vector3 ahead = pos + transform.forward * 30f;
                    City.NearestNode(ahead, out gi, out gj);
                }
                if (Util.FlatDist(pos, City.Node(gi, gj)) < 10f) NextNode(tp);
                aim = City.Node(gi, gj);
                target = maxSp * 0.85f;
            }
            float ang = Drive.SteerTo(v, aim);
            if (Mathf.Abs(ang) > 45f) target = Mathf.Min(target, 11f);
            // 3+ yildizda arabadan ates
            if (Wanted.I.stars >= 3 && hasLos && d < 30f)
            {
                fireT -= dt;
                if (fireT <= 0f)
                {
                    fireT = 1.4f;
                    Vector3 muzzle = transform.position + Vector3.up * 1.5f + transform.right * 0.9f;
                    bool hit = Game.I.rnd.NextDouble() < 0.28;
                    Vector3 at = tp + Vector3.up * 1.1f + (hit ? Vector3.zero : Random.insideUnitSphere * 1.6f);
                    FX.Flash(muzzle);
                    FX.Tracer(muzzle, at);
                    Sfx.Play(Sfx.gun, muzzle, 0.6f);
                    if (hit)
                    {
                        if (Game.I.inCar && Game.I.car != null) { Game.I.car.Damage(35f, at, false); Game.I.HurtPlayer(2f); }
                        else Game.I.HurtPlayer(7f);
                    }
                }
            }
            obsT -= dt;
            if (obsT <= 0f)
            {
                obsT = 0.15f;
                obstacle = hasLos ? 999f : Drive.Obstacle(v, 4f + Mathf.Abs(v.ForwardSpeed) * 0.6f);
            }
            if (obstacle < 900f) target = Mathf.Min(target, Mathf.Max(2f, obstacle * 1.2f));
            if (reverseT > 0f)
            {
                reverseT -= dt;
                v.throttle = -0.9f; v.brake = 0f; v.steer = -v.steer; v.handbrake = 0f;
                return;
            }
            Drive.Speed(v, target);
            if (Mathf.Abs(ang) > 60f && v.ForwardSpeed > 14f) v.handbrake = 1f;
            if (target > 3f && Mathf.Abs(v.ForwardSpeed) < 0.8f)
            {
                stuckT += dt;
                if (stuckT > 1.8f) { stuckT = 0f; reverseT = 1.3f; }
            }
            else stuckT = 0f;
        }

        void NextNode(Vector3 tp)
        {
            int pi, pj;
            City.NearestNode(tp, out pi, out pj);
            int bi = gi, bj = gj;
            float best = 1e9f;
            Vector3 fwd = transform.forward;
            for (int d = 0; d < 4; d++)
            {
                int di, dj;
                City.Step(d, out di, out dj);
                int ni = gi + di, nj = gj + dj;
                if (!City.ValidNode(ni, nj)) continue;
                float cost = Mathf.Abs(ni - pi) + Mathf.Abs(nj - pj);
                if (Vector3.Dot(City.Dir(d), fwd) < -0.5f) cost += 1.5f;
                cost += (float)Game.I.rnd.NextDouble() * 0.3f;
                if (cost < best) { best = cost; bi = ni; bj = nj; }
            }
            gi = bi; gj = bj;
        }
    }
}
