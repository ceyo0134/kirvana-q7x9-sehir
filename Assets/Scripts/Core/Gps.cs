using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Yol agi uzerinde rota bulan GPS: Dijkstra (donus cezali), en yakin yol noktasina yansitma,
    /// mini harita / buyuk harita icin cizgi ve "200 m sonra saga don" uyarisi.
    /// </summary>
    public static class Gps
    {
        public static readonly List<Vector3> route = new List<Vector3>();
        public static bool active, mission;
        public static string hint = "";
        public static int turn;           // -1 sol, 1 sag, 0 duz/varis
        public static float hintDist, total;
        static float timer;
        static Vector3 lastTarget, lastFrom;

        const int NN = City.N + 1;

        public static void Clear()
        {
            active = false;
            route.Clear();
            hint = "";
        }

        public static void Tick(Vector3 from, Vector3 fwd, bool moving, Vector3? target, bool isMission)
        {
            if (!target.HasValue) { Clear(); return; }
            mission = isMission;
            timer -= Time.unscaledDeltaTime;
            bool far = (target.Value - lastTarget).sqrMagnitude > 4f || (from - lastFrom).sqrMagnitude > 900f;
            if (timer <= 0f || far || !active)
            {
                timer = 0.5f;
                lastTarget = target.Value;
                lastFrom = from;
                Build(from, fwd, moving, target.Value);
            }
            Hint(from);
        }

        /// <summary>Noktayi en yakin yol orta cizgisine yansitir, bulundugu kesimin iki ucunu verir.</summary>
        static Vector3 Project(Vector3 p, out int ai, out int aj, out int bi, out int bj)
        {
            float lo = City.R(0), hi = City.R(City.N);
            float x = Mathf.Clamp(p.x, lo, hi), z = Mathf.Clamp(p.z, lo, hi);
            int jz = City.NearestIndex(z), ix = City.NearestIndex(x);
            // yatay yol (z = R(jz))
            Vector3 qh = new Vector3(x, 0f, City.R(jz));
            // dikey yol (x = R(ix))
            Vector3 qv = new Vector3(City.R(ix), 0f, z);
            float dh = Util.FlatDist(p, qh), dv = Util.FlatDist(p, qv);
            if (dh <= dv)
            {
                int i0 = Mathf.Clamp(Mathf.FloorToInt((x - lo) / City.PITCH), 0, City.N - 1);
                ai = i0; aj = jz; bi = i0 + 1; bj = jz;
                return qh;
            }
            int j0 = Mathf.Clamp(Mathf.FloorToInt((z - lo) / City.PITCH), 0, City.N - 1);
            ai = ix; aj = j0; bi = ix; bj = j0 + 1;
            return qv;
        }

        static int DirOf(Vector3 d)
        {
            if (Mathf.Abs(d.x) >= Mathf.Abs(d.z)) return d.x >= 0f ? 0 : 2;
            return d.z >= 0f ? 1 : 3;
        }

        static void Build(Vector3 from, Vector3 fwd, bool moving, Vector3 to)
        {
            route.Clear();
            active = true;
            int ai, aj, bi, bj, ci, cj, di, dj;
            Vector3 qs = Project(from, out ai, out aj, out bi, out bj);
            Vector3 qt = Project(to, out ci, out cj, out di, out dj);
            // ayni kesim: dogrudan
            bool same = (ai == ci && aj == cj && bi == di && bj == dj);
            if (same && (!moving || Vector3.Dot(Util.Flat(qt - qs), fwd) > -2f))
            {
                route.Add(from); route.Add(qs); route.Add(qt); route.Add(to);
                total = Util.FlatDist(from, to);
                return;
            }
            // Dijkstra: durum = dugum*5 + gelis yonu (4 = yok)
            int S = NN * NN * 5;
            float[] dist = new float[S];
            int[] prev = new int[S];
            bool[] done = new bool[S];
            for (int k = 0; k < S; k++) { dist[k] = 1e9f; prev[k] = -1; }
            System.Action<int, int, float, int> seed = (i, j, c, d) =>
            {
                int st = (i * NN + j) * 5 + d;
                if (c < dist[st]) { dist[st] = c; prev[st] = -1; }
            };
            Vector3 A = City.Node(ai, aj), B = City.Node(bi, bj);
            float uA = 0f, uB = 0f;
            if (moving)
            {
                if (Vector3.Dot(Util.Flat(A - qs), fwd) < 0f) uA = 140f;
                if (Vector3.Dot(Util.Flat(B - qs), fwd) < 0f) uB = 140f;
            }
            seed(ai, aj, Util.FlatDist(qs, A) + uA, DirOf(A - qs));
            seed(bi, bj, Util.FlatDist(qs, B) + uB, DirOf(B - qs));
            while (true)
            {
                int best = -1;
                float bd = 1e9f;
                for (int k = 0; k < S; k++) if (!done[k] && dist[k] < bd) { bd = dist[k]; best = k; }
                if (best < 0) break;
                done[best] = true;
                int node = best / 5, din = best % 5;
                int ni = node / NN, nj = node % NN;
                for (int d = 0; d < 4; d++)
                {
                    int si, sj;
                    City.Step(d, out si, out sj);
                    int mi = ni + si, mj = nj + sj;
                    if (!City.ValidNode(mi, mj)) continue;
                    float c = City.PITCH;
                    if (din < 4)
                    {
                        if (d == ((din + 2) & 3)) c += 400f;       // geri donus
                        else if (d != din) c += 22f;              // donus
                    }
                    int st = (mi * NN + mj) * 5 + d;
                    if (bd + c < dist[st]) { dist[st] = bd + c; prev[st] = best; }
                }
            }
            // hedef kesiminin iki ucundan en ucuzu
            Vector3 C = City.Node(ci, cj), D = City.Node(di, dj);
            int endSt = -1;
            float endC = 1e9f;
            for (int d = 0; d < 5; d++)
            {
                int s1 = (ci * NN + cj) * 5 + d, s2 = (di * NN + dj) * 5 + d;
                float c1 = dist[s1] + Util.FlatDist(C, qt), c2 = dist[s2] + Util.FlatDist(D, qt);
                if (c1 < endC) { endC = c1; endSt = s1; }
                if (c2 < endC) { endC = c2; endSt = s2; }
            }
            List<Vector3> nodes = new List<Vector3>();
            for (int st = endSt; st >= 0; st = prev[st])
            {
                int node = st / 5;
                nodes.Add(City.Node(node / NN, node % NN));
                if (nodes.Count > 60) break;
            }
            nodes.Reverse();
            route.Add(from);
            route.Add(qs);
            route.AddRange(nodes);
            route.Add(qt);
            route.Add(to);
            // ardisik ayni noktalari temizle
            for (int k = route.Count - 1; k > 0; k--)
                if (Util.FlatDist(route[k], route[k - 1]) < 0.5f) route.RemoveAt(k);
            total = 0f;
            for (int k = 1; k < route.Count; k++) total += Util.FlatDist(route[k - 1], route[k]);
        }

        static void Hint(Vector3 from)
        {
            turn = 0;
            if (route.Count < 2) { hint = ""; return; }
            float acc = Util.FlatDist(from, route[1]);
            for (int k = 1; k < route.Count - 1; k++)
            {
                Vector3 a = Util.Flat(route[k] - route[k - 1]), b = Util.Flat(route[k + 1] - route[k]);
                if (a.sqrMagnitude < 1f || b.sqrMagnitude < 1f) { acc += b.magnitude; continue; }
                a.Normalize(); b.Normalize();
                float cr = a.z * b.x - a.x * b.z;
                if (Vector3.Dot(a, b) < 0.7f && k > 1)
                {
                    turn = cr > 0f ? 1 : -1;
                    hintDist = acc;
                    hint = Mathf.RoundToInt(acc / 10f) * 10 + " m sonra " + (turn > 0 ? "SAĞA" : "SOLA") + " dön";
                    return;
                }
                acc += Util.FlatDist(route[k], route[k + 1]);
            }
            hintDist = total;
            hint = "Hedef " + Mathf.RoundToInt(Mathf.Max(0f, acc) / 10f) * 10 + " m ileride";
        }
    }
}
