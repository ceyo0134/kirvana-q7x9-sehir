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
        public static string label = "";
        public static Color color = new Color(1f, 0.82f, 0.1f);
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

        /// <summary>Hedef yol agi disindaysa (park alani, kurs, otopark) dogrudan cizgi ve yon oku.</summary>
        static void BuildDirect(Vector3 from, Vector3 fwd, Vector3 t)
        {
            active = true;
            route.Clear();
            route.Add(new Vector3(from.x, 0f, from.z));
            route.Add(new Vector3(t.x, 0f, t.z));
            total = Util.FlatDist(from, t);
            hintDist = total;
            Vector3 to = Util.Flat(t - from);
            float ang = to.sqrMagnitude > 0.01f ? Vector3.SignedAngle(Util.Flat(fwd), to, Vector3.up) : 0f;
            turn = ang > 35f ? 1 : ang < -35f ? -1 : 0;
            hint = (Mathf.Abs(ang) > 120f ? "Geri dön · " : "") + Mathf.RoundToInt(total / 5f) * 5 + " m" + (turn > 0 ? " · sağda" : turn < 0 ? " · solda" : " · düz");
        }

        public static void Tick(Vector3 from, Vector3 fwd, bool moving, Vector3? target, bool isMission, bool direct = false, string lab = "", Color? col = null)
        {
            if (!target.HasValue) { Clear(); return; }
            mission = isMission;
            label = lab ?? "";
            color = col.HasValue ? col.Value : new Color(1f, 0.82f, 0.1f);
            if (direct) { lastTarget = target.Value; BuildDirect(from, fwd, target.Value); if (label != "") hint = label + " · " + hint; return; }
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
            if (label != "" && hint != "") hint = label + " · " + hint;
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

        // ---------------------------------------------------------------- sehir disi dahil tum yol agi (otoban, dag yolu, kasaba, pist)
        static List<Vector3> gv;
        static List<List<int>> gadj;
        static int graphRoads = -1;

        static int GAdd(Vector3 p) { gv.Add(new Vector3(p.x, p.y, p.z)); gadj.Add(new List<int>()); return gv.Count - 1; }
        static void GLink(int a, int b) { if (a == b || a < 0 || b < 0 || gadj[a].Contains(b)) return; gadj[a].Add(b); gadj[b].Add(a); }

        static List<int> GChain(Vector3 a, Vector3 b, int ia, int ib, float step)
        {
            List<int> l = new List<int> { ia };
            int k = Mathf.Max(1, Mathf.CeilToInt(Util.FlatDist(a, b) / step));
            int prev = ia;
            for (int i = 1; i < k; i++) { int n = GAdd(Vector3.Lerp(a, b, i / (float)k)); GLink(prev, n); prev = n; l.Add(n); }
            GLink(prev, ib);
            l.Add(ib);
            return l;
        }

        static void BuildGraph()
        {
            gv = new List<Vector3>(); gadj = new List<List<int>>();
            graphRoads = City.outRoads.Count;
            // sehir izgarasi
            int[,] cn = new int[NN, NN];
            for (int i = 0; i < NN; i++) for (int j = 0; j < NN; j++) cn[i, j] = GAdd(City.Node(i, j));
            for (int i = 0; i < NN; i++)
                for (int j = 0; j < NN; j++)
                {
                    if (i + 1 < NN) GChain(City.Node(i, j), City.Node(i + 1, j), cn[i, j], cn[i + 1, j], 14f);
                    if (j + 1 < NN) GChain(City.Node(i, j), City.Node(i, j + 1), cn[i, j], cn[i, j + 1], 14f);
                }
            // kasaba izgarasi
            int[,] tn = new int[4, 4];
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) tn[i, j] = GAdd(new Vector3(City.TownR(i), 0f, City.TownZ(j)));
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    if (i + 1 < 4) GChain(gv[tn[i, j]], gv[tn[i + 1, j]], tn[i, j], tn[i + 1, j], 14f);
                    if (j + 1 < 4) GChain(gv[tn[i, j]], gv[tn[i, j + 1]], tn[i, j], tn[i, j + 1], 14f);
                }
            int fixedCount = gv.Count;
            // sehir disi yollar: her biri ayri zincir
            List<int[]> ends = new List<int[]>();
            List<int> roadStart = new List<int>();
            foreach (RoadPath r in City.outRoads)
            {
                int s0 = gv.Count;
                roadStart.Add(s0);
                List<Vector3> p = r.pts;
                int prev = -1, first = -1;
                float acc = 1e9f;
                for (int i = 0; i < p.Count; i++)
                {
                    if (prev >= 0) acc += Util.FlatDist(p[i - 1], p[i]);
                    bool last = i == p.Count - 1;
                    if (acc < 12f && !last) continue;
                    int n = GAdd(p[i]);
                    if (prev >= 0) GLink(prev, n); else first = n;
                    prev = n; acc = 0f;
                }
                if (r.loop) GLink(prev, first);
                else ends.Add(new[] { first, prev, s0, gv.Count });
            }
            // kavsaklar: acik uclu yollarin uclarini baska bir yapinin en yakin noktasina bagla
            foreach (int[] e in ends)
                for (int u = 0; u < 2; u++)
                {
                    int me = e[u];
                    int best = -1; float bd = 32f * 32f;
                    for (int k = 0; k < gv.Count; k++)
                    {
                        if (k >= e[2] && k < e[3]) continue;   // ayni yol
                        float d = (Util.Flat(gv[k]) - Util.Flat(gv[me])).sqrMagnitude;
                        if (d < bd) { bd = d; best = k; }
                    }
                    if (best >= 0) GLink(me, best);
                }
        }

        static bool InCity(Vector3 p) { float e = City.R(City.N) + 10f; return Mathf.Abs(p.x) < e && Mathf.Abs(p.z) < e; }

        /// <summary>Noktayi agdaki en yakin kenara yansit.</summary>
        static Vector3 GProject(Vector3 p, out int a, out int b)
        {
            a = 0; b = 0;
            float bd = 1e18f; Vector3 bq = p;
            Vector2 q = new Vector2(p.x, p.z);
            for (int i = 0; i < gv.Count; i++)
                foreach (int j in gadj[i])
                {
                    if (j < i) continue;
                    Vector2 u = new Vector2(gv[i].x, gv[i].z), w = new Vector2(gv[j].x, gv[j].z), uw = w - u;
                    float t = Mathf.Clamp01(Vector2.Dot(q - u, uw) / Mathf.Max(1e-4f, uw.sqrMagnitude));
                    Vector2 c = u + uw * t;
                    float d = (c - q).sqrMagnitude;
                    if (d < bd) { bd = d; a = i; b = j; bq = Vector3.Lerp(gv[i], gv[j], t); }
                }
            return bq;
        }

        static void BuildWorld(Vector3 from, Vector3 to)
        {
            if (gv == null || graphRoads != City.outRoads.Count) BuildGraph();
            int a0, a1, b0, b1;
            Vector3 qs = GProject(from, out a0, out a1), qt = GProject(to, out b0, out b1);
            int n = gv.Count;
            float[] dist = new float[n];
            int[] prev = new int[n];
            for (int k = 0; k < n; k++) { dist[k] = 1e9f; prev[k] = -1; }
            // ikili yigin (maliyet, dugum)
            List<KeyValuePair<float, int>> heap = new List<KeyValuePair<float, int>>();
            System.Action<float, int> push = (c, v) =>
            {
                heap.Add(new KeyValuePair<float, int>(c, v));
                int i = heap.Count - 1;
                while (i > 0) { int pi = (i - 1) / 2; if (heap[pi].Key <= heap[i].Key) break; KeyValuePair<float, int> t = heap[pi]; heap[pi] = heap[i]; heap[i] = t; i = pi; }
            };
            System.Func<KeyValuePair<float, int>> pop = () =>
            {
                KeyValuePair<float, int> top = heap[0];
                heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, m = i;
                    if (l < heap.Count && heap[l].Key < heap[m].Key) m = l;
                    if (r < heap.Count && heap[r].Key < heap[m].Key) m = r;
                    if (m == i) break;
                    KeyValuePair<float, int> t = heap[m]; heap[m] = heap[i]; heap[i] = t; i = m;
                }
                return top;
            };
            dist[a0] = Util.FlatDist(qs, gv[a0]); push(dist[a0], a0);
            float d1 = Util.FlatDist(qs, gv[a1]);
            if (d1 < dist[a1]) { dist[a1] = d1; push(d1, a1); }
            while (heap.Count > 0)
            {
                KeyValuePair<float, int> cur = pop();
                if (cur.Key > dist[cur.Value]) continue;
                int u = cur.Value;
                foreach (int v in gadj[u])
                {
                    float c = cur.Key + Vector3.Distance(gv[u], gv[v]);
                    if (c < dist[v]) { dist[v] = c; prev[v] = u; push(c, v); }
                }
            }
            int end = dist[b0] + Util.FlatDist(gv[b0], qt) <= dist[b1] + Util.FlatDist(gv[b1], qt) ? b0 : b1;
            List<Vector3> nodes = new List<Vector3>();
            for (int v = end; v >= 0; v = prev[v]) { nodes.Add(gv[v]); if (nodes.Count > 4000) break; }
            nodes.Reverse();
            route.Add(from);
            route.Add(qs);
            // ayni kenardaysa dogrudan
            if (!((a0 == b0 && a1 == b1) || (a0 == b1 && a1 == b0))) route.AddRange(nodes);
            route.Add(qt);
            route.Add(to);
            for (int k = route.Count - 1; k > 0; k--)
                if (Util.FlatDist(route[k], route[k - 1]) < 0.5f) route.RemoveAt(k);
            total = 0f;
            for (int k = 1; k < route.Count; k++) total += Util.FlatDist(route[k - 1], route[k]);
        }

        static void Build(Vector3 from, Vector3 fwd, bool moving, Vector3 to)
        {
            route.Clear();
            active = true;
            if (City.outRoads.Count > 0 && (!InCity(from) || !InCity(to))) { BuildWorld(from, to); return; }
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
