using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oyuncudan kacan surucu (gorev hedefi): yol izgarasinda oyuncudan uzaklasan dugumleri secer.</summary>
    public class FleeAI : MonoBehaviour
    {
        public Vehicle v;
        public float speedFactor = 0.8f;
        int gi = -1, gj = -1;
        float stuckT, reverseT, obsT, obstacle = 999f;

        public void Begin(float factor = 0.8f)
        {
            v = GetComponent<Vehicle>();
            speedFactor = factor;
        }

        void Update()
        {
            if (v == null || v.isPlayer || v.exploded || !v.engineOn) { if (v != null && !v.isPlayer) { v.throttle = 0; v.brake = 1; } return; }
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            Vector3 pp = Game.I.PlayerPos;
            if (gi < 0) City.NearestNode(pos + transform.forward * 30f, out gi, out gj);
            if (Util.FlatDist(pos, City.Node(gi, gj)) < 10f)
            {
                int bi = gi, bj = gj;
                float best = -1e9f;
                for (int d = 0; d < 4; d++)
                {
                    int di, dj;
                    City.Step(d, out di, out dj);
                    int ni = gi + di, nj = gj + dj;
                    if (!City.ValidNode(ni, nj)) continue;
                    Vector3 n = City.Node(ni, nj);
                    float score = Util.FlatDist(n, pp) + (float)Game.I.rnd.NextDouble() * 25f;
                    if (Vector3.Dot(City.Dir(d), transform.forward) < -0.5f) score -= 80f;
                    if (score > best) { best = score; bi = ni; bj = nj; }
                }
                gi = bi; gj = bj;
            }
            Vector3 aim = City.Node(gi, gj);
            float ang = Drive.SteerTo(v, aim);
            float target = v.def.maxSpeed * speedFactor;
            if (Mathf.Abs(ang) > 40f) target = Mathf.Min(target, 12f);
            obsT -= dt;
            if (obsT <= 0f) { obsT = 0.15f; obstacle = Drive.Obstacle(v, 5f + Mathf.Abs(v.ForwardSpeed) * 0.5f); }
            if (obstacle < 900f) target = Mathf.Min(target, Mathf.Max(4f, obstacle * 1.5f));
            if (reverseT > 0f) { reverseT -= dt; v.throttle = -0.9f; v.brake = 0; v.steer = -v.steer; return; }
            Drive.Speed(v, target);
            if (Mathf.Abs(ang) > 60f && v.ForwardSpeed > 14f) v.handbrake = 1f;
            if (target > 3f && Mathf.Abs(v.ForwardSpeed) < 0.8f) { stuckT += dt; if (stuckT > 1.6f) { stuckT = 0; reverseT = 1.2f; } }
            else stuckT = 0f;
        }
    }

    /// <summary>Kontrol noktalarini sirayla izleyen yarisci.</summary>
    public class RaceAI : MonoBehaviour
    {
        public Vehicle v;
        public List<Vector3> cps;
        public int next;
        public bool finished, go;
        public float skill = 0.85f;
        float stuckT, reverseT;

        public void Begin(List<Vector3> points, float skill)
        {
            v = GetComponent<Vehicle>();
            cps = points;
            this.skill = skill;
        }

        void Update()
        {
            if (v == null || v.isPlayer || !go || finished || v.exploded) { if (v != null && !v.isPlayer) { v.throttle = 0; v.brake = 1; } return; }
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            if (Util.FlatDist(pos, cps[next]) < 10f)
            {
                next++;
                if (next >= cps.Count) { finished = true; return; }
            }
            Vector3 aim = cps[next];
            float ang = Drive.SteerTo(v, aim);
            float target = v.def.maxSpeed * skill;
            float dn = Util.FlatDist(pos, aim);
            if (next + 1 < cps.Count)
            {
                Vector3 a = Util.Flat(aim - pos).normalized, b = Util.Flat(cps[next + 1] - aim).normalized;
                float turn = Vector3.Angle(a, b);
                if (turn > 45f && dn < 30f + v.ForwardSpeed) target = Mathf.Min(target, 13f);
            }
            if (Mathf.Abs(ang) > 35f) target = Mathf.Min(target, 11f);
            if (reverseT > 0f) { reverseT -= dt; v.throttle = -0.9f; v.brake = 0; v.steer = -v.steer; return; }
            Drive.Speed(v, target);
            if (target > 3f && Mathf.Abs(v.ForwardSpeed) < 0.8f) { stuckT += dt; if (stuckT > 1.6f) { stuckT = 0; reverseT = 1.2f; } }
            else stuckT = 0f;
        }
    }
}
