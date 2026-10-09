using System.Collections.Generic;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Ear-clipping triangulation for footprints with courtyards. Points are (x, z);
    /// the outer ring is counter-clockwise and holes clockwise (as UM_Campus.json stores them).
    /// </summary>
    public static class PolygonTriangulator
    {
        const float Eps = 1e-6f;

        /// <summary>Returns the merged vertex ring; <paramref name="tris"/> receives CCW index triples.</summary>
        public static List<Vector2> Triangulate(List<Vector2> outer, List<List<Vector2>> holes, List<int> tris)
        {
            var poly = Clean(outer);
            if (poly.Count < 3) return poly;
            if (Area(poly) < 0) poly.Reverse();

            if (holes != null && holes.Count > 0)
            {
                var hs = new List<List<Vector2>>();
                foreach (var h in holes)
                {
                    var c = Clean(h);
                    if (c.Count < 3) continue;
                    if (Area(c) > 0) c.Reverse();
                    hs.Add(c);
                }
                hs.Sort((a, b) => MaxX(b).CompareTo(MaxX(a)));
                foreach (var h in hs)
                    poly = MergeHole(poly, h, hs);
            }

            EarClip(poly, tris);
            return poly;
        }

        public static float Area(List<Vector2> r)
        {
            float a = 0f;
            for (int i = 0; i < r.Count; i++)
            {
                var p = r[i];
                var q = r[(i + 1) % r.Count];
                a += p.x * q.y - q.x * p.y;
            }
            return a * 0.5f;
        }

        public static bool Contains(List<Vector2> ring, Vector2 pt)
        {
            bool inside = false;
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            {
                var a = ring[i];
                var b = ring[j];
                if ((a.y > pt.y) != (b.y > pt.y) &&
                    pt.x < (b.x - a.x) * (pt.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        static List<Vector2> Clean(List<Vector2> src)
        {
            var r = new List<Vector2>(src.Count);
            foreach (var p in src)
                if (r.Count == 0 || (r[r.Count - 1] - p).sqrMagnitude > 1e-6f)
                    r.Add(p);
            if (r.Count > 1 && (r[0] - r[r.Count - 1]).sqrMagnitude <= 1e-6f)
                r.RemoveAt(r.Count - 1);

            bool removed = true;
            while (removed && r.Count > 3)
            {
                removed = false;
                for (int i = 0; i < r.Count; i++)
                {
                    var a = r[(i - 1 + r.Count) % r.Count];
                    var b = r[i];
                    var c = r[(i + 1) % r.Count];
                    if (Mathf.Abs(Cross(a, b, c)) < 1e-4f)
                    {
                        r.RemoveAt(i);
                        removed = true;
                        break;
                    }
                }
            }
            return r;
        }

        static float MaxX(List<Vector2> r)
        {
            float m = float.MinValue;
            foreach (var p in r) m = Mathf.Max(m, p.x);
            return m;
        }

        static float Cross(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static bool SegmentsCross(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            if ((p1 - q1).sqrMagnitude < Eps || (p1 - q2).sqrMagnitude < Eps ||
                (p2 - q1).sqrMagnitude < Eps || (p2 - q2).sqrMagnitude < Eps)
                return false;
            float d1 = Cross(q1, q2, p1), d2 = Cross(q1, q2, p2);
            float d3 = Cross(p1, p2, q1), d4 = Cross(p1, p2, q2);
            return ((d1 > 0) != (d2 > 0)) && ((d3 > 0) != (d4 > 0));
        }

        static bool Blocked(Vector2 a, Vector2 b, List<Vector2> ring)
        {
            for (int i = 0; i < ring.Count; i++)
                if (SegmentsCross(a, b, ring[i], ring[(i + 1) % ring.Count]))
                    return true;
            return false;
        }

        /// <summary>Bridges a hole into the outer ring through the closest mutually visible vertex.</summary>
        static List<Vector2> MergeHole(List<Vector2> poly, List<Vector2> hole, List<List<Vector2>> allHoles)
        {
            int hi = 0;
            for (int i = 1; i < hole.Count; i++)
                if (hole[i].x > hole[hi].x) hi = i;
            var m = hole[hi];

            var order = new List<int>();
            for (int i = 0; i < poly.Count; i++) order.Add(i);
            order.Sort((a, b) => (poly[a] - m).sqrMagnitude.CompareTo((poly[b] - m).sqrMagnitude));

            int pi = order[0];
            foreach (int cand in order)
            {
                var v = poly[cand];
                if (Blocked(m, v, poly)) continue;
                bool hit = false;
                foreach (var h in allHoles)
                    if (Blocked(m, v, h)) { hit = true; break; }
                if (hit) continue;
                pi = cand;
                break;
            }

            var merged = new List<Vector2>(poly.Count + hole.Count + 2);
            for (int i = 0; i <= pi; i++) merged.Add(poly[i]);
            for (int k = 0; k <= hole.Count; k++) merged.Add(hole[(hi + k) % hole.Count]);
            for (int i = pi; i < poly.Count; i++) merged.Add(poly[i]);
            return merged;
        }

        static void EarClip(List<Vector2> poly, List<int> tris)
        {
            var idx = new List<int>(poly.Count);
            for (int i = 0; i < poly.Count; i++) idx.Add(i);

            int guard = poly.Count * poly.Count + 16;
            while (idx.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i - 1 + idx.Count) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    var a = poly[ia];
                    var b = poly[ib];
                    var c = poly[ic];
                    if (Cross(a, b, c) <= Eps) continue; // reflex or degenerate

                    bool ear = true;
                    foreach (int j in idx)
                    {
                        var p = poly[j];
                        if ((p - a).sqrMagnitude < Eps || (p - b).sqrMagnitude < Eps || (p - c).sqrMagnitude < Eps)
                            continue;
                        if (Cross(a, b, p) >= -Eps && Cross(b, c, p) >= -Eps && Cross(c, a, p) >= -Eps)
                        {
                            ear = false;
                            break;
                        }
                    }
                    if (!ear) continue;

                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }

                if (!clipped)
                {
                    // Self-touching input: drop the flattest vertex so the rest still triangulates.
                    int worst = 0;
                    float best = float.MaxValue;
                    for (int i = 0; i < idx.Count; i++)
                    {
                        float cr = Mathf.Abs(Cross(poly[idx[(i - 1 + idx.Count) % idx.Count]], poly[idx[i]], poly[idx[(i + 1) % idx.Count]]));
                        if (cr < best) { best = cr; worst = i; }
                    }
                    idx.RemoveAt(worst);
                }
            }

            if (idx.Count == 3 && Cross(poly[idx[0]], poly[idx[1]], poly[idx[2]]) > Eps)
            {
                tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]);
            }
        }
    }
}
