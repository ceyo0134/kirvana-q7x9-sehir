using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public static class Drive
    {
        /// <summary>Hedef hiza gore gaz/fren.</summary>
        public static void Speed(Vehicle v, float target)
        {
            float sp = v.ForwardSpeed;
            float err = target - sp;
            v.handbrake = 0f;
            if (target < 0.3f && Mathf.Abs(sp) < 0.6f) { v.throttle = 0f; v.brake = 1f; return; }
            if (err > 0.4f) { v.throttle = Mathf.Clamp01(err * 0.25f + 0.2f); v.brake = 0f; }
            else if (err < -1f) { v.throttle = 0f; v.brake = Mathf.Clamp01(-err * 0.18f); }
            else { v.throttle = 0.12f; v.brake = 0f; }
        }

        public static float SteerTo(Vehicle v, Vector3 p)
        {
            Vector3 l = v.transform.InverseTransformPoint(p);
            float ang = Mathf.Atan2(l.x, Mathf.Max(0.1f, l.z)) * Mathf.Rad2Deg;
            if (l.z < 0f) ang = l.x >= 0f ? 90f : -90f;
            v.steer = Mathf.Clamp(ang / Mathf.Max(10f, v.def.steer * 0.8f), -1f, 1f);
            return ang;
        }

        /// <summary>Onumdeki en yakin engel (arac, yaya, oyuncu) mesafesi.</summary>
        public static float Obstacle(Vehicle v, float range)
        {
            Transform t = v.transform;
            Vector3 f = t.forward;
            Vector3 o = t.position + Vector3.up * 0.9f + f * (v.length * 0.5f + 0.5f) - f * 0.0f;
            Vector3 he = new Vector3(Mathf.Max(0.5f, v.width * 0.33f), 0.45f, 0.4f);
            RaycastHit[] hits = Physics.BoxCastAll(o, he, f, t.rotation, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = 999f;
            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                if (h.rigidbody == v.rb) continue;
                bool rel = (h.rigidbody != null && !h.collider.isTrigger) || h.collider.GetComponent<Pedestrian>() != null || h.collider.GetComponent<PlayerOnFoot>() != null;
                if (!rel) continue;
                float d = h.distance <= 0f ? 0.01f : h.distance;
                if (d < best) best = d;
            }
            return best;
        }
    }

    /// <summary>Seritte giden, kavsakta rastgele donen trafik surucusu.</summary>
    public class TrafficAI : MonoBehaviour
    {
        public static readonly List<TrafficAI> All = new List<TrafficAI>();
        public Vehicle v;
        readonly List<Vector3> path = new List<Vector3>();
        readonly List<bool> slow = new List<bool>();
        int idx, ti, tj, dir, lane;
        float cruise, stuckT, reverseT, obsT, obstacle = 999f, honkT;
        public bool lost;
        public float lostT;
        /// <summary>Kac saniyedir yerinde sayiyor (kirmizi isik haric). Population bunu silmek icin kullanir.</summary>
        public float blockedT;
        int sigI, sigJ, sigDir;
        Vector3 sigStop, sigExit;
        bool sigActive, boxWait;
        float boxT;

        public void Begin(int ti, int tj, int dir, int lane)
        {
            this.ti = ti; this.tj = tj; this.dir = dir; this.lane = lane;
            v = GetComponent<Vehicle>();
            cruise = 10f + (float)Game.I.rnd.NextDouble() * 3.5f;
            if (v.def.mass > 5000f) cruise = 8.5f;
            BuildLeg(transform.position);
            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        void Add(Vector3 p, bool s)
        {
            path.Add(p);
            slow.Add(s);
        }

        void BuildLeg(Vector3 from)
        {
            path.Clear(); slow.Clear(); idx = 0;
            Vector3 f = City.Dir(dir), r = City.RightOf(dir);
            float off = City.LaneOff(lane);
            Vector3 node = City.Node(ti, tj);
            Vector3 stop = node - f * (City.ROAD_HALF + 2.5f) + r * off;
            sigI = ti; sigJ = tj; sigDir = dir; sigStop = stop; sigActive = true;
            // seride oturt
            Vector3 start = from;
            if (Mathf.Abs(f.x) > 0.5f) start.z = stop.z; else start.x = stop.x;
            float len = Vector3.Dot(stop - start, f);
            for (float t = 6f; t < len; t += 8f) Add(start + f * t, false);
            Add(stop, true);
            // yon sec
            // sola donus kavsakta karsidan gelenle carpisip kilitlenmeye yol aciyordu: once duz ya da saga, olmazsa sola
            int[] opts = Game.I.rnd.NextDouble() < 0.65 ? new[] { dir, (dir + 1) & 3, (dir + 3) & 3 } : new[] { (dir + 1) & 3, dir, (dir + 3) & 3 };
            int first = 0;
            int nd = dir;
            for (int k = 0; k < 3; k++)
            {
                int c = opts[(first + k) % 3];
                int di, dj;
                City.Step(c, out di, out dj);
                if (City.ValidNode(ti + di, tj + dj)) { nd = c; break; }
            }
            Vector3 nf = City.Dir(nd), nr = City.RightOf(nd);
            Vector3 exit = node + nf * (City.ROAD_HALF + 2.5f) + nr * off;
            sigExit = exit + nf * 4f;
            if (nd == dir)
            {
                Add(Vector3.Lerp(stop, exit, 0.5f), true);
            }
            else
            {
                Vector3 ctrl = Mathf.Abs(f.x) > 0.5f ? new Vector3(exit.x, 0f, stop.z) : new Vector3(stop.x, 0f, exit.z);
                for (int s = 1; s < 6; s++)
                {
                    float t = s / 6f;
                    Vector3 p = (1 - t) * (1 - t) * stop + 2 * (1 - t) * t * ctrl + t * t * exit;
                    Add(p, true);
                }
            }
            Add(exit, true);
            int ndi, ndj;
            City.Step(nd, out ndi, out ndj);
            dir = nd;
            ti += ndi; tj += ndj;
        }

        bool ExitBlocked()
        {
            Vector3 nf = City.Dir(dir);
            Vector3 he = new Vector3(1.3f + Mathf.Abs(nf.x) * 2.2f, 0.7f, 1.3f + Mathf.Abs(nf.z) * 2.2f);
            Collider[] cs = Physics.OverlapBox(sigExit + Vector3.up * 0.9f, he, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cs.Length; i++)
            {
                Rigidbody r = cs[i].attachedRigidbody;
                if (r == null || r == v.rb) continue;
                if (r.velocity.sqrMagnitude < 9f) return true;   // cikista duran/yavas arac var
            }
            return false;
        }

        void Update()
        {
            if (v == null || v.isPlayer) return;
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            if (lost)
            {
                lostT += dt;
                Drive.Speed(v, 0f);
                v.steer = 0f;
                return;
            }
            Vector3 fwd = transform.forward;
            while (idx < path.Count - 1)
            {
                Vector3 to = Util.Flat(path[idx] - pos);
                if (to.magnitude < 4f || (Vector3.Dot(to, fwd) < 0f && to.magnitude < 9f)) idx++;
                else break;
            }
            if (idx >= path.Count - 1 && Util.FlatDist(pos, path[path.Count - 1]) < 5f)
                BuildLeg(path[path.Count - 1]);
            // yoldan cok saptiysa kayboldu
            if (Util.FlatDist(pos, path[idx]) > 28f) { lost = true; return; }

            float sp = v.ForwardSpeed;
            float look = 4f + Mathf.Abs(sp) * 0.35f;
            Vector3 aim = path[idx];
            float acc = Util.FlatDist(pos, aim);
            for (int k = idx + 1; k < path.Count && acc < look; k++)
            {
                acc += Util.FlatDist(path[k - 1], path[k]);
                aim = path[k];
            }
            Drive.SteerTo(v, aim);

            float target = cruise;
            bool atLight = false;
            for (int k = idx; k < path.Count && k < idx + 3; k++)
                if (slow[k] && Util.FlatDist(pos, path[k]) < 16f) { target = Mathf.Min(target, 6.5f); break; }
            // trafik isigi
            if (sigActive)
            {
                Vector3 sf = City.Dir(sigDir);
                float toStop = Vector3.Dot(sigStop - pos, sf);
                if (toStop < -1.5f) sigActive = false;
                else if (toStop < 40f)
                {
                    int st = Signals.State(sigI, sigJ, sigDir);
                    float need = 1.1f + v.length * 0.5f;
                    bool stop = st == 2 || (st == 1 && toStop > need + 5f);
                    // kavsagi tikama: cikis serit dolu ise yesilde bile cizgide bekle
                    if (!stop && toStop < need + 6f && toStop > need - 1f)
                    {
                        boxT -= dt;
                        if (boxT <= 0f) { boxT = 0.3f; boxWait = ExitBlocked(); }
                        stop = boxWait;
                    }
                    if (stop) target = Mathf.Min(target, Mathf.Max(0f, (toStop - need) * 0.6f));
                    atLight = stop;
                }
            }
            obsT -= dt;
            if (obsT <= 0f)
            {
                obsT = 0.12f;
                obstacle = Drive.Obstacle(v, 3f + Mathf.Abs(sp) * 1.1f);
            }
            if (obstacle < 900f)
            {
                target = Mathf.Min(target, Mathf.Max(0f, (obstacle - 2f) * 0.9f));
                honkT += dt;
                if (honkT > 2.5f && Game.I.rnd.NextDouble() < 0.01)
                {
                    honkT = 0f;
                    Sfx.Play(Sfx.horn, pos, 0.5f);
                }
            }
            else honkT = 0f;

            if (reverseT > 0f)
            {
                reverseT -= dt;
                v.throttle = -0.7f; v.brake = 0f; v.steer = -v.steer;
                return;
            }
            Drive.Speed(v, target);
            if (Mathf.Abs(sp) < 0.6f && !atLight) blockedT += dt;
            else if (Mathf.Abs(sp) > 2f) blockedT = 0f;
            if (target > 3f && Mathf.Abs(sp) < 0.4f && obstacle > 900f)
            {
                stuckT += dt;
                if (stuckT > 4f) { stuckT = 0f; reverseT = 1.6f; }
            }
            else stuckT = 0f;
        }
    }
}
