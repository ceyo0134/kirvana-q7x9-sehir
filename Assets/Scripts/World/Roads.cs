using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Tum yol aglari (sehir izgarasi, sehir disi yollar, Liman Kasabasi) uzerinde en yakin yol noktasini bulur.
    /// Dusme kurtarma, cekiciyle araba cagirma ve sehir disi park yerleri bunu kullanir.
    /// </summary>
    public static class Roads
    {
        /// <summary>En yakin yol merkez noktasi (y = yol yuksekligi), yatay yon ve yari genislik.</summary>
        public static bool Nearest(Vector3 q, float maxR, out Vector3 pos, out Vector3 dir, out float halfW, bool skipTrack = false)
        {
            float best = maxR * maxR;
            bool ok = false;
            pos = Vector3.zero; dir = Vector3.forward; halfW = 0f;
            Vector2 p = new Vector2(q.x, q.z);

            // 1) sehir izgarasi: x = R(i) ve z = R(j) cizgileri
            float lo = City.R(0), hi = City.R(City.N);
            {
                int ix = City.NearestIndex(q.x);
                Vector2 c = new Vector2(City.R(ix), Mathf.Clamp(q.z, lo, hi));
                float d = (c - p).sqrMagnitude;
                if (d < best) { best = d; ok = true; pos = new Vector3(c.x, 0f, c.y); dir = Vector3.forward; halfW = City.ROAD_HALF; }
                int iz = City.NearestIndex(q.z);
                c = new Vector2(Mathf.Clamp(q.x, lo, hi), City.R(iz));
                d = (c - p).sqrMagnitude;
                if (d < best) { best = d; ok = true; pos = new Vector3(c.x, 0f, c.y); dir = Vector3.right; halfW = City.ROAD_HALF; }
            }

            // 2) Liman Kasabasi izgarasi
            {
                float tz0 = City.TownZ(0), tz1 = City.TownZ(3), tx0 = City.TownR(0), tx1 = City.TownR(3);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 c = new Vector2(City.TownR(i), Mathf.Clamp(q.z, tz0, tz1));
                    float d = (c - p).sqrMagnitude;
                    if (d < best) { best = d; ok = true; pos = new Vector3(c.x, 0f, c.y); dir = Vector3.forward; halfW = City.TOWN_ROAD; }
                    c = new Vector2(Mathf.Clamp(q.x, tx0, tx1), City.TownZ(i));
                    d = (c - p).sqrMagnitude;
                    if (d < best) { best = d; ok = true; pos = new Vector3(c.x, 0f, c.y); dir = Vector3.right; halfW = City.TOWN_ROAD; }
                }
            }

            // 3) sehir disi yollar (otoban, baglantilar, dag yolu, pist)
            foreach (RoadPath r in City.outRoads)
            {
                if (skipTrack && r.track) continue;
                List<Vector3> pts = r.pts;
                int n = pts.Count, segs = r.loop ? n : n - 1;
                for (int i = 0; i < segs; i++)
                {
                    Vector3 a3 = pts[i], b3 = pts[(i + 1) % n];
                    Vector2 a = new Vector2(a3.x, a3.z), b = new Vector2(b3.x, b3.z), ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float d = (a + ab * t - p).sqrMagnitude;
                    if (d < best)
                    {
                        best = d; ok = true;
                        pos = Vector3.Lerp(a3, b3, t);
                        dir = new Vector3(ab.x, 0f, ab.y).normalized;
                        halfW = r.halfW;
                    }
                }
            }
            return ok;
        }

        /// <summary>Yolun saginda, serit ortasinda bos bir nokta (araba birakmak icin). Bulamazsa false.</summary>
        public static bool FreeLaneSpot(Vector3 q, float maxR, Vector3 prefer, out Vector3 spot, out float yaw)
        {
            spot = Vector3.zero; yaw = 0f;
            Vector3 c, d; float hw;
            // oyuncu cevresinde birkac noktadan dene: en yakin yol + biraz ileri/geri
            float[] along = { 0f, 9f, -9f, 18f, -18f, 30f, -30f };
            if (!Nearest(q, maxR, out c, out d, out hw, true)) return false;
            if (prefer.sqrMagnitude > 0.01f && Vector3.Dot(d, prefer) < 0f) d = -d;
            for (int k = 0; k < along.Length; k++)
            {
                Vector3 c2, d2; float hw2;
                if (!Nearest(c + d * along[k], 40f, out c2, out d2, out hw2, true)) continue;
                if (Vector3.Dot(d2, d) < 0f) d2 = -d2;
                Vector3 right = new Vector3(d2.z, 0f, -d2.x);
                Vector3 p = c2 + right * Mathf.Max(1.8f, hw2 * 0.5f);
                p.y = GroundAt(p) + 0.5f;
                if (!Util.Free(p, 2.2f)) continue;
                spot = p;
                yaw = Mathf.Atan2(d2.x, d2.z) * Mathf.Rad2Deg;
                return true;
            }
            return false;
        }

        /// <summary>Asagi isinla zemin yuksekligi (arabalar/yayalar haric).</summary>
        public static float GroundAt(Vector3 p)
        {
            RaycastHit h;
            Vector3 o = new Vector3(p.x, Mathf.Max(p.y, City.GroundHeight(p.x, p.z)) + 30f, p.z);
            RaycastHit[] hits = Physics.RaycastAll(o, Vector3.down, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = -1e9f;
            for (int i = 0; i < hits.Length; i++)
            {
                h = hits[i];
                if (h.rigidbody != null) continue;
                if (h.point.y > best) best = h.point.y;
            }
            if (best > -1e8f) return best;
            return City.GroundHeight(p.x, p.z);
        }
    }
}
