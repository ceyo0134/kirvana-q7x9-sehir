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

    /// <summary>Kontrol noktalarini sirayla izleyen yarisci: sag seritten yol izi takip eder, viraja gore fren yapar,
    /// onundeki aractan sollayarak kacar, takilirsa geri vites, uzun sure takilirsa (gorus disinda) yola geri konur.</summary>
    public class RaceAI : MonoBehaviour
    {
        public Vehicle v;
        public List<Vector3> cps;
        public int next;
        public bool finished, go;
        public float skill = 0.85f;
        readonly List<Vector3> path = new List<Vector3>();
        readonly List<int> cpAt = new List<int>();   // her kontrol noktasinin yol izi indeksi
        readonly List<float> cornerV = new List<float>(); // yol izi noktasindaki en yuksek viraj hizi
        int pi;
        float stuckT, reverseT, obsT, obstacle = 999f, lateral, hardStuckT;

        public void Begin(List<Vector3> points, float skill)
        {
            v = GetComponent<Vehicle>();
            cps = points;
            this.skill = skill;
            BuildPath(transform.position);
        }

        void BuildPath(Vector3 from)
        {
            path.Clear(); cpAt.Clear(); cornerV.Clear();
            List<Vector3> pts = new List<Vector3> { from };
            pts.AddRange(cps);
            for (int k = 1; k < pts.Count; k++)
            {
                Vector3 a = pts[k - 1], b = pts[k];
                Vector3 dir = Util.Flat(b - a);
                float len = dir.magnitude;
                if (len < 0.5f) { cpAt.Add(path.Count > 0 ? path.Count - 1 : 0); continue; }
                dir /= len;
                Vector3 right = new Vector3(dir.z, 0f, -dir.x);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
                for (int s = (k == 1 ? 0 : 1); s <= n; s++)
                {
                    float t = s / (float)n;
                    // dugumlerden uzakta sag serit (1.75 m), kavsak icinde merkeze dogru yumusak gecis
                    float edge = Mathf.Min(t * len, (1f - t) * len);
                    float off = 1.75f * Mathf.Clamp01((edge - 4f) / 10f);
                    Vector3 p = Vector3.Lerp(a, b, t) + right * off;
                    p.y = 0f;
                    path.Add(p);
                    cornerV.Add(999f);
                }
                cpAt.Add(path.Count - 1);
            }
            // kontrol noktasindaki donus acisina gore viraj hizi
            for (int k = 0; k < cps.Count - 1; k++)
            {
                Vector3 inD = Util.Flat(cps[k] - (k == 0 ? from : cps[k - 1])).normalized;
                Vector3 outD = Util.Flat(cps[k + 1] - cps[k]).normalized;
                float turn = Vector3.Angle(inD, outD);
                float vmax = turn < 20f ? 999f : (turn > 120f ? 7f : Mathf.Lerp(26f, 12.5f, (turn - 20f) / 70f));
                int idx = cpAt[k];
                if (idx >= 0 && idx < cornerV.Count) cornerV[idx] = vmax;
            }
        }

        void Update()
        {
            if (v == null || v.isPlayer || !go || finished || v.exploded) { if (v != null && !v.isPlayer) { v.throttle = 0; v.brake = 1; } return; }
            if (path.Count == 0) BuildPath(transform.position);
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            float sp = Mathf.Max(0f, v.ForwardSpeed);
            // yol izinde ilerle (en yakin noktayi bir sonraki 12 nokta icinde ara)
            int best = pi; float bd = 1e9f;
            for (int k = pi; k < Mathf.Min(path.Count, pi + 12); k++)
            {
                float d = Util.FlatDist(pos, path[k]);
                if (d < bd) { bd = d; best = k; }
            }
            pi = best;
            while (next < cps.Count && (pi >= cpAt[next] || Util.FlatDist(pos, cps[next]) < 9f)) next++;
            if (next >= cps.Count) { finished = true; v.throttle = 0; v.brake = 1; return; }

            // onumdeki engel: sollama icin yanal kayma
            obsT -= dt;
            if (obsT <= 0f) { obsT = 0.12f; obstacle = Drive.Obstacle(v, 8f + sp * 0.9f); }
            float wantLat = obstacle < 900f ? -3.5f : 0f;
            lateral = Mathf.MoveTowards(lateral, wantLat, dt * 3f);

            float look = 7f + sp * 0.55f;
            int li = pi; float acc = 0f;
            while (li + 1 < path.Count && acc < look) { acc += Util.FlatDist(path[li], path[li + 1]); li++; }
            Vector3 aim = path[li];
            if (Mathf.Abs(lateral) > 0.05f && li + 1 < path.Count)
            {
                Vector3 d = Util.Flat(path[Mathf.Min(path.Count - 1, li + 1)] - path[Mathf.Max(0, li - 1)]).normalized;
                aim += new Vector3(d.z, 0f, -d.x) * lateral;
            }
            float ang = Drive.SteerTo(v, aim);

            // hiz plani: ilerideki virajlara fren mesafesiyle yaklas (v^2 = vc^2 + 2ad)
            float target = v.def.maxSpeed * skill;
            float dist = 0f;
            for (int k = pi; k < path.Count - 1 && dist < 140f; k++)
            {
                if (cornerV[k] < 900f) target = Mathf.Min(target, Mathf.Sqrt(cornerV[k] * cornerV[k] + 2f * 8.5f * dist));
                dist += Util.FlatDist(path[k], path[k + 1]);
            }
            if (Mathf.Abs(ang) > 30f) target = Mathf.Min(target, Mathf.Lerp(18f, 8f, (Mathf.Abs(ang) - 30f) / 50f));
            if (obstacle < 900f && Mathf.Abs(lateral) < 2.5f) target = Mathf.Min(target, Mathf.Max(5f, obstacle * 1.2f));
            // oyuncu cok gerideyse biraz yavasla, cok ondeyse zorla (adil ama heyecanli)
            float dp = Util.FlatDist(pos, Game.I.PlayerPos);
            if (dp > 60f) target *= Vector3.Dot(Util.Flat(Game.I.PlayerPos - pos), transform.forward) > 0f ? 1.12f : 0.9f;

            if (reverseT > 0f) { reverseT -= dt; v.throttle = -0.9f; v.brake = 0; v.steer = -v.steer; return; }
            Drive.Speed(v, target);
            if (sp > target + 4f) v.brake = Mathf.Max(v.brake, Mathf.Clamp01((sp - target) * 0.12f));
            if (target > 3f && sp < 1f) { stuckT += dt; hardStuckT += dt; if (stuckT > 1.4f) { stuckT = 0; reverseT = 1.1f; } }
            else { stuckT = 0f; hardStuckT = Mathf.Max(0f, hardStuckT - dt * 0.5f); }
            // cok uzun takildiysa ve oyuncu gormuyorsa yola geri koy
            if (hardStuckT > 6f && dp > 45f)
            {
                hardStuckT = 0f;
                int k = Mathf.Min(path.Count - 2, pi + 3);
                Vector3 p = path[k] + Vector3.up * 0.6f;
                Vector3 f = Util.Flat(path[k + 1] - path[k]);
                transform.SetPositionAndRotation(p, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : transform.forward));
                if (v.rb != null) { v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero; }
            }
        }
    }
}
