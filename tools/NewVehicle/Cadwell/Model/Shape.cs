using System;
using System.Collections.Generic;

public struct V2 { public double x, y; public V2(double a, double b) { x = a; y = b; } public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y); public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y); public static V2 operator *(V2 a, double k) => new V2(a.x * k, a.y * k); public double Len => Math.Sqrt(x * x + y * y); public V2 Unit { get { double l = Len; return l < 1e-12 ? new V2(0, 0) : new V2(x / l, y / l); } } public static double Cross(V2 a, V2 b) => a.x * b.y - a.y * b.x; }
public struct V3 { public double x, y, z; public V3(double a, double b, double c) { x = a; y = b; z = c; } public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z); public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z); public static V3 operator *(V3 a, double k) => new V3(a.x * k, a.y * k, a.z * k); public static double Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static V3 Cross(V3 a, V3 b) => new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); public double Len => Math.Sqrt(x * x + y * y + z * z); public V3 Unit { get { double l = Len; return l < 1e-15 ? new V3(0, 1, 0) : new V3(x / l, y / l, z / l); } } }

/// <summary>A pile of triangles with their normals and what they are made of.</summary>
public sealed partial class Mesh3
{
    public readonly List<V3> P = new List<V3>(), N = new List<V3>(); public readonly List<int> T = new List<int>(), M = new List<int>();
    public readonly List<V2> U = new List<V2>(); public readonly List<int> C = new List<int>();   // place on the sheet; which sheet (-1 = none)
    public int Add(V3 p, V3 n) { P.Add(p); N.Add(n.Unit); U.Add(new V2(0, 0)); return P.Count - 1; }
    public void Tri(int a, int b, int c, int mat, int sheet = -1) { T.Add(a); T.Add(b); T.Add(c); M.Add(mat); C.Add(sheet); }
    public void Quad(V3 a, V3 b, V3 c, V3 d, V3 na, V3 nb, V3 nc, V3 nd, int mat) { int i = Add(a, na); Add(b, nb); Add(c, nc); Add(d, nd); Tri(i, i + 1, i + 2, mat); Tri(i, i + 2, i + 3, mat); }
    public void Flat(V3 a, V3 b, V3 c, V3 d, int mat) { V3 n = V3.Cross(b - a, c - a).Unit; Quad(a, b, c, d, n, n, n, n, mat); }
    public int Count => M.Count;

    // ------------------------------------------------------------------ flat outlines

    public static List<V2> Pts(params double[] a) { var l = new List<V2>(); for (int i = 0; i + 1 < a.Length; i += 2) l.Add(new V2(a[i], a[i + 1])); return l; }

    /// <summary>Rounds the corners of an outline (one radius for all, or one each).</summary>
    public static List<V2> Round(List<V2> p, int seg, params double[] r)
    {
        var o = new List<V2>(); int n = p.Count;
        for (int i = 0; i < n; i++)
        {
            double rad = r.Length == 1 ? r[0] : r[i]; V2 a = p[(i + n - 1) % n], c = p[i], b = p[(i + 1) % n]; V2 da = a - c, db = b - c; double la = da.Len, lb = db.Len; if (rad <= 0 || la < 1e-6 || lb < 1e-6) { o.Add(c); continue; }
            double cos = (da.x * db.x + da.y * db.y) / (la * lb), half = Math.Acos(Math.Max(-1, Math.Min(1, cos))) / 2; if (half > 1.5) { o.Add(c); continue; }
            double t = Math.Min(rad / Math.Tan(half), 0.48 * Math.Min(la, lb)); V2 s = c + da * (t / la), e = c + db * (t / lb); for (int k = 0; k <= seg; k++) { double u = k / (double)seg; o.Add(s * ((1 - u) * (1 - u)) + c * (2 * u * (1 - u)) + e * (u * u)); }
        }
        return o;
    }
    public static List<V2> Circle(double cx, double cy, double r, int n) { var l = new List<V2>(); for (int i = 0; i < n; i++) { double a = 2 * Math.PI * i / n; l.Add(new V2(cx + r * Math.Cos(a), cy + r * Math.Sin(a))); } return l; }
    static double Area(List<V2> p) { double a = 0; for (int i = 0; i < p.Count; i++) a += V2.Cross(p[i], p[(i + 1) % p.Count]); return a / 2; }
    public static List<V2> Turn(List<V2> p, bool ccw) { var q = new List<V2>(p); if (Area(q) > 0 != ccw) q.Reverse(); return q; }

    /// <summary>The same outline drawn 'd' further in (counted from an outline that runs counterclockwise; a hole runs the other way and grows).</summary>
    public static List<V2> Inset(List<V2> p, double d)
    {
        int n = p.Count; var o = new List<V2>(n);
        for (int i = 0; i < n; i++) { V2 a = (p[i] - p[(i + n - 1) % n]).Unit, b = (p[(i + 1) % n] - p[i]).Unit; if (a.Len < 0.5) a = b; if (b.Len < 0.5) b = a; V2 na = new V2(-a.y, a.x), nb = new V2(-b.y, b.x), m = (na + nb).Unit; double c = Math.Max(0.5, m.x * na.x + m.y * na.y); o.Add(p[i] + m * (d / c)); }
        return o;
    }

    static bool Crosses(V2 a, V2 b, V2 c, V2 d) { double d1 = V2.Cross(b - a, c - a), d2 = V2.Cross(b - a, d - a), d3 = V2.Cross(d - c, a - c), d4 = V2.Cross(d - c, b - c); return d1 * d2 < -1e-18 && d3 * d4 < -1e-18; }

    /// <summary>Cuts an outline with holes into triangles (indices into 'all').</summary>
    static List<int> Cut(List<V2> outer, List<List<V2>> holes, out List<V2> all)
    {
        all = new List<V2>(outer); var ring = new List<int>(); for (int i = 0; i < outer.Count; i++) ring.Add(i); var hs = new List<List<int>>();
        foreach (var h in holes) { var l = new List<int>(); foreach (V2 v in h) { l.Add(all.Count); all.Add(v); } hs.Add(l); }
        while (hs.Count > 0)
        {
            double best = 1e9; int bi = -1, bj = -1, bh = -1;
            for (int h = 0; h < hs.Count; h++) for (int j = 0; j < hs[h].Count; j++) for (int i = 0; i < ring.Count; i++)
            {
                V2 a = all[ring[i]], b = all[hs[h][j]]; double d = (a - b).Len; if (d >= best) continue; bool ok = true;
                for (int k = 0; k < ring.Count && ok; k++) { int u = ring[k], v = ring[(k + 1) % ring.Count]; if (u != ring[i] && v != ring[i] && Crosses(a, b, all[u], all[v])) ok = false; }
                foreach (var g in hs) for (int k = 0; k < g.Count && ok; k++) { int u = g[k], v = g[(k + 1) % g.Count]; if (u != hs[h][j] && v != hs[h][j] && Crosses(a, b, all[u], all[v])) ok = false; }
                if (ok) { best = d; bi = i; bj = j; bh = h; }
            }
            if (bh < 0) break; var add = new List<int>(); var H = hs[bh]; for (int k = 0; k <= H.Count; k++) add.Add(H[(bj + k) % H.Count]); add.Add(ring[bi]); ring.InsertRange(bi + 1, add); hs.RemoveAt(bh);
        }
        var t = new List<int>(); int guard = 0;
        while (ring.Count > 3 && guard++ < 20000)
        {
            int n = ring.Count, pick = -1; double q = -1;
            for (int i = 0; i < n; i++)
            {
                int ia = ring[(i + n - 1) % n], ib = ring[i], ic = ring[(i + 1) % n]; V2 a = all[ia], b = all[ib], c = all[ic]; double ar = V2.Cross(b - a, c - a); if (ar <= 1e-14) continue; bool ok = true;
                for (int k = 0; k < n && ok; k++) { int ip = ring[k]; if (ip == ia || ip == ib || ip == ic) continue; V2 p = all[ip]; if ((p - a).Len < 1e-9 || (p - b).Len < 1e-9 || (p - c).Len < 1e-9) continue; if (V2.Cross(b - a, p - a) >= -1e-14 && V2.Cross(c - b, p - b) >= -1e-14 && V2.Cross(a - c, p - c) >= -1e-14) ok = false; }
                if (!ok) continue; double l = Math.Max((a - b).Len, Math.Max((b - c).Len, (c - a).Len)), shape = ar / (l * l); if (shape > q) { q = shape; pick = i; }
            }
            if (pick < 0) { for (int i = 0; i < n; i++) { V2 a = all[ring[(i + n - 1) % n]], b = all[ring[i]], c = all[ring[(i + 1) % n]]; if (Math.Abs(V2.Cross(b - a, c - a)) < 1e-12) { pick = i; break; } } if (pick < 0) break; ring.RemoveAt(pick); continue; }
            t.Add(ring[(pick + n - 1) % n]); t.Add(ring[pick]); t.Add(ring[(pick + 1) % n]); ring.RemoveAt(pick);
        }
        if (ring.Count == 3) { t.Add(ring[0]); t.Add(ring[1]); t.Add(ring[2]); }
        return t;
    }

    /// <summary>Halves the edges that are too long, so the sheet can follow a curve.</summary>
    static List<int> Finer(List<V2> all, List<int> t, double max)
    {
        for (int pass = 0; pass < 9; pass++)
        {
            var mid = new Dictionary<long, int>(); bool any = false; Func<int, int, int> half = (a, b) => { if ((all[a] - all[b]).Len <= max) return -1; long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; int m; if (!mid.TryGetValue(k, out m)) { m = all.Count; all.Add((all[a] + all[b]) * 0.5); mid[k] = m; } any = true; return m; };
            var o = new List<int>(); for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2], ab = half(a, b), bc = half(b, c), ca = half(c, a); int n = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0);
                if (n == 0) o.AddRange(new[] { a, b, c });
                else if (n == 3) o.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                else { while (ab < 0 || (n == 2 && bc < 0)) { int x = a; a = b; b = c; c = x; x = ab; ab = bc; bc = ca; ca = x; } if (n == 1) o.AddRange(new[] { a, ab, c, ab, b, c }); else o.AddRange(new[] { a, ab, c, ab, bc, c, ab, b, bc }); }
            }
            t = o; if (!any) break;
        }
        return t;
    }

    /// <summary>
    /// A sheet of metal: an outline (with holes) laid on a surface, with its edges rounded and folded inwards. 'at' puts a point of the outline
    /// in space; 'side' = 1 or -1 says to which side it looks.
    /// </summary>
    public void Panel(List<V2> outline, List<List<V2>> holes, Func<V2, V3> at, double side, double thick, double bevel, int mat, double max = 0.14, int edgeMat = -1)
    {
        Func<V2, V3> nor = p => { const double h = 1e-3; V3 u = at(new V2(p.x + h, p.y)) - at(new V2(p.x - h, p.y)), v = at(new V2(p.x, p.y + h)) - at(new V2(p.x, p.y - h)); return V3.Cross(u, v).Unit * side; };
        var o = Turn(outline, true); var hs = new List<List<V2>>(); if (holes != null) foreach (var h in holes) hs.Add(Turn(h, false));
        var io = Inset(o, bevel); var ih = new List<List<V2>>(); foreach (var h in hs) ih.Add(Inset(h, bevel)); List<V2> all; List<int> t = Finer2(io, ih, max, out all); int b0 = P.Count;
        foreach (V2 p in all) Add(at(p), nor(p)); for (int i = 0; i < t.Count; i += 3) Tri(b0 + t[i], b0 + t[i + 1], b0 + t[i + 2], mat); if (edgeMat < 0) edgeMat = mat;
        var rings = new List<KeyValuePair<List<V2>, List<V2>>> { new KeyValuePair<List<V2>, List<V2>>(io, o) }; for (int i = 0; i < hs.Count; i++) rings.Add(new KeyValuePair<List<V2>, List<V2>>(ih[i], hs[i]));
        foreach (var r in rings)
        {
            int n = r.Key.Count; for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; V2 a = r.Key[i], b = r.Key[j], c = r.Value[j], d = r.Value[i]; if ((c - d).Len < 1e-7) continue; int cuts = Math.Max(1, (int)Math.Ceiling((c - d).Len / max));
                for (int q = 0; q < cuts; q++)
                {
                    double u0 = q / (double)cuts, u1 = (q + 1) / (double)cuts; V2 a1 = a + (b - a) * u0, b1 = a + (b - a) * u1, d1 = d + (c - d) * u0, c1 = d + (c - d) * u1; V3 na = nor(a1), nb = nor(b1), oa = (at(d1) - at(a1)).Unit, ob = (at(c1) - at(b1)).Unit; V3 da = at(d1) - na * bevel, cb = at(c1) - nb * bevel;
                    Quad(at(a1), at(b1), cb, da, na, nb, (nb * 0.35 + ob).Unit, (na * 0.35 + oa).Unit, edgeMat); if (thick > bevel) Quad(da, cb, at(c1) - nb * thick, at(d1) - na * thick, oa, ob, ob, oa, edgeMat);
                }
            }
        }
    }
    static List<int> Finer2(List<V2> o, List<List<V2>> h, double max, out List<V2> all) { List<int> t = Cut(o, h, out all); return Finer(all, t, max); }

    // ------------------------------------------------------------------ solids

    public static V3 Rot(V3 v, double ax, double ay, double az) { double c = Math.Cos(ax), s = Math.Sin(ax); v = new V3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); c = Math.Cos(ay); s = Math.Sin(ay); v = new V3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); c = Math.Cos(az); s = Math.Sin(az); return new V3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }

    /// <summary>A box with its edges taken off (the light runs along them).</summary>
    public void Box(double cx, double cy, double cz, double sx, double sy, double sz, double b, int mat, double rx = 0, double ry = 0, double rz = 0)
    {
        rx *= Math.PI / 180; ry *= Math.PI / 180; rz *= Math.PI / 180; double[] h = { sx / 2, sy / 2, sz / 2 }; b = Math.Min(b, 0.49 * Math.Min(sx, Math.Min(sy, sz))); V3 c = new V3(cx, cy, cz); Func<double, double, double, V3> at = (x, y, z) => c + Rot(new V3(x, y, z), rx, ry, rz); Func<int, double, V3> ax = (a, s) => Rot(new V3(a == 0 ? s : 0, a == 1 ? s : 0, a == 2 ? s : 0), rx, ry, rz);
        Func<int, double, double, double, V3> pt = (a, s, u, v) => { var q = new double[3]; q[a] = s * h[a]; int i = (a + 1) % 3, j = (a + 2) % 3; q[i] = u * (h[i] - b); q[j] = v * (h[j] - b); return at(q[0], q[1], q[2]); };
        for (int a = 0; a < 3; a++) for (int k = -1; k <= 1; k += 2) { V3 n = ax(a, k); Quad(pt(a, k, -1, -1), pt(a, k, 1, -1), pt(a, k, 1, 1), pt(a, k, -1, 1), n, n, n, n, mat); }
        for (int a = 0; a < 3; a++) { int i = (a + 1) % 3, j = (a + 2) % 3; for (int s = -1; s <= 1; s += 2) for (int u = -1; u <= 1; u += 2) { V3 ni = ax(i, s), nj = ax(j, u); /* edge along a */ V3 e0 = pt(i, s, u, -1), e1 = pt(i, s, u, 1), f0 = pt(j, u, -1, s), f1 = pt(j, u, 1, s); Quad(e0, e1, f1, f0, ni, ni, nj, nj, mat); } }
        for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2) { int i = Add(at(x * h[0], y * (h[1] - b), z * (h[2] - b)), ax(0, x)); Add(at(x * (h[0] - b), y * h[1], z * (h[2] - b)), ax(1, y)); Add(at(x * (h[0] - b), y * (h[1] - b), z * h[2]), ax(2, z)); Tri(i, i + 1, i + 2, mat); }
    }

    /// <summary>A shape turned on a lathe: pairs of distance along the axis and radius. The axis goes through 'c'.</summary>
    public void Lathe(V3 c, V3 axis, int seg, int mat, params double[] ar)
    {
        axis = axis.Unit; V3 u = V3.Cross(axis, Math.Abs(axis.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Unit, v = V3.Cross(axis, u); int n = ar.Length / 2; var nr = new V2[n - 1]; for (int i = 0; i + 1 < n; i++) nr[i] = new V2(-(ar[i * 2 + 3] - ar[i * 2 + 1]), ar[i * 2 + 2] - ar[i * 2]).Unit;
        for (int i = 0; i + 1 < n; i++)
        {
            V2 a = nr[i], b = nr[i]; if (i > 0 && nr[i - 1].x * a.x + nr[i - 1].y * a.y > 0.7) a = (a + nr[i - 1]).Unit; if (i + 2 < n && nr[i + 1].x * b.x + nr[i + 1].y * b.y > 0.7) b = (b + nr[i + 1]).Unit;
            for (int k = 0; k < seg; k++)
            {
                double t0 = 2 * Math.PI * k / seg, t1 = 2 * Math.PI * (k + 1) / seg; V3 d0 = u * Math.Cos(t0) + v * Math.Sin(t0), d1 = u * Math.Cos(t1) + v * Math.Sin(t1); double x0 = ar[i * 2], r0 = ar[i * 2 + 1], x1 = ar[i * 2 + 2], r1 = ar[i * 2 + 3];
                Quad(c + axis * x0 + d0 * r0, c + axis * x0 + d1 * r0, c + axis * x1 + d1 * r1, c + axis * x1 + d0 * r1, axis * a.x + d0 * a.y, axis * a.x + d1 * a.y, axis * b.x + d1 * b.y, axis * b.x + d0 * b.y, mat);
            }
        }
    }

    /// <summary>A bent tube through these points.</summary>
    public void Tube(double r, int mat, params double[] xyz)
    {
        int n = xyz.Length / 3; var p = new V3[n]; for (int i = 0; i < n; i++) p[i] = new V3(xyz[i * 3], xyz[i * 3 + 1], xyz[i * 3 + 2]); V3 up = new V3(0.13, 0.97, 0.21).Unit; const int S = 12; V3[] last = null, lastN = null;
        for (int i = 0; i < n; i++)
        {
            V3 d = i == 0 ? (p[1] - p[0]).Unit : i == n - 1 ? (p[n - 1] - p[n - 2]).Unit : ((p[i + 1] - p[i]).Unit + (p[i] - p[i - 1]).Unit).Unit; if (Math.Abs(V3.Dot(d, up)) > 0.95) up = new V3(0.97, 0.13, 0.21).Unit; V3 a = V3.Cross(d, up).Unit, b = V3.Cross(d, a).Unit; double k = 1; if (i > 0 && i < n - 1) k = 1 / Math.Max(0.5, V3.Dot(d, (p[i] - p[i - 1]).Unit)); k = Math.Min(k, 1.25);
            var ring = new V3[S]; var nr = new V3[S]; for (int s = 0; s < S; s++) { double t = 2 * Math.PI * s / S; nr[s] = a * Math.Cos(t) + b * Math.Sin(t); ring[s] = p[i] + nr[s] * (r * k); }
            if (last != null) for (int s = 0; s < S; s++) { int q = (s + 1) % S; Quad(last[s], last[q], ring[q], ring[s], lastN[s], lastN[q], nr[q], nr[s], mat); }
            if (i == 0 || i == n - 1) { V3 cn = i == 0 ? d * -1 : d; int c = Add(p[i], cn); for (int s = 0; s < S; s++) { int e = Add(ring[s], cn); Add(ring[(s + 1) % S], cn); Tri(c, e, e + 1, mat); } }
            last = ring; lastN = nr;
        }
    }

    /// <summary>Turns every triangle to the side its normals look at.</summary>
    public void Orient() { for (int t = 0; t < M.Count; t++) { int a = T[t * 3], b = T[t * 3 + 1], c = T[t * 3 + 2]; if (V3.Dot(V3.Cross(P[b] - P[a], P[c] - P[a]), N[a] + N[b] + N[c]) < 0) { T[t * 3 + 1] = c; T[t * 3 + 2] = b; } } }

    /// <summary>Adds another mesh, moved to its place.</summary>
    public void Put(Mesh3 o, Func<V3, V3> place, Func<V3, V3> turn) { int b = P.Count; for (int i = 0; i < o.P.Count; i++) { P.Add(place(o.P[i])); N.Add(turn(o.N[i]).Unit); U.Add(o.U[i]); } foreach (int t in o.T) T.Add(t + b); M.AddRange(o.M); C.AddRange(o.C); }

    /// <summary>The other half: the same mirrored across the middle of the car.</summary>
    public void Mirror(int fromVertex, int fromTri)
    {
        int nv = P.Count, nt = M.Count, off = nv - fromVertex; for (int i = fromVertex; i < nv; i++) { P.Add(new V3(-P[i].x, P[i].y, P[i].z)); N.Add(new V3(-N[i].x, N[i].y, N[i].z)); U.Add(U[i]); } for (int t = fromTri; t < nt; t++) { T.Add(T[t * 3] + off); T.Add(T[t * 3 + 2] + off); T.Add(T[t * 3 + 1] + off); M.Add(M[t]); C.Add(C[t]); }
    }
}