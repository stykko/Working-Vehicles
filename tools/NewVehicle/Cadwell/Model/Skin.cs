using System;
using System.Collections.Generic;

/// <summary>Cuts a flat shape (with holes and lines that must be kept as edges) into well shaped triangles.</summary>
static class Cutter
{
    static bool Inside(List<V2> r, V2 p) { bool c = false; for (int i = 0, j = r.Count - 1; i < r.Count; j = i++) if (r[i].y > p.y != r[j].y > p.y && p.x < (r[j].x - r[i].x) * (p.y - r[i].y) / (r[j].y - r[i].y) + r[i].x) c = !c; return c; }
    public static bool Within(List<V2> outer, List<List<V2>> holes, V2 p) { if (!Inside(outer, p)) return false; if (holes != null) foreach (var h in holes) if (Inside(h, p)) return false; return true; }
    public static double Far(V2 p, V2 a, V2 b) { V2 d = b - a; double l = d.x * d.x + d.y * d.y, t = l < 1e-18 ? 0 : Math.Max(0, Math.Min(1, ((p.x - a.x) * d.x + (p.y - a.y) * d.y) / l)); return (p - (a + d * t)).Len; }

    public static List<int> Fill(List<V2> outer, List<List<V2>> holes, List<List<V2>> lines, double sx, double sy, out List<V2> all)
    {
        Func<V2, V2> s = p => new V2(p.x / sx, p.y / sy); Func<List<V2>, List<V2>> sl = l => l.ConvertAll(p => s(p)); var O = sl(outer); var H = new List<List<V2>>(); if (holes != null) foreach (var h in holes) H.Add(sl(h));
        var P = new List<V2>(); Func<V2, int> id = p => { for (int i = 0; i < P.Count; i++) if (Math.Abs(P[i].x - p.x) < 1e-6 && Math.Abs(P[i].y - p.y) < 1e-6) return i; P.Add(p); return P.Count - 1; };
        // pieces of the border and of the lines, none longer than one step
        var seg = new List<int[]>(); Action<List<V2>, bool, int> put = (l, closed, kind) => { int n = l.Count; for (int i = 0; i < (closed ? n : n - 1); i++) { V2 a = l[i], b = l[(i + 1) % n]; int k = Math.Max(1, (int)Math.Ceiling((b - a).Len / 1.05)); int last = id(a); for (int q = 1; q <= k; q++) { int e = id(a + (b - a) * (q / (double)k)); if (e != last) seg.Add(new[] { last, e, kind }); last = e; } } };
        put(O, true, 0); foreach (var h in H) put(h, true, 0); if (lines != null) foreach (var l in lines) put(sl(l), false, 1);
        // where they meet they are cut
        for (int pass = 0; pass < 4; pass++)
        {
            var cut = new List<double>[seg.Count]; bool any = false; for (int i = 0; i < seg.Count; i++) for (int j = i + 1; j < seg.Count; j++)
            {
                if (seg[i][2] == 0 && seg[j][2] == 0) continue; V2 a = P[seg[i][0]], b = P[seg[i][1]], c = P[seg[j][0]], d = P[seg[j][1]]; if (Math.Max(a.x, b.x) < Math.Min(c.x, d.x) - 1e-6 || Math.Max(c.x, d.x) < Math.Min(a.x, b.x) - 1e-6 || Math.Max(a.y, b.y) < Math.Min(c.y, d.y) - 1e-6 || Math.Max(c.y, d.y) < Math.Min(a.y, b.y) - 1e-6) continue; if (seg[i][0] == seg[j][0] || seg[i][0] == seg[j][1] || seg[i][1] == seg[j][0] || seg[i][1] == seg[j][1]) continue;
                double den = V2.Cross(b - a, d - c); if (Math.Abs(den) < 1e-12) continue; double t = V2.Cross(c - a, d - c) / den, u = V2.Cross(c - a, b - a) / den, ei = 2e-6 / (b - a).Len, ej = 2e-6 / (d - c).Len; if (t < -ei || t > 1 + ei || u < -ej || u > 1 + ej) continue;
                if (t > ei && t < 1 - ei) { if (cut[i] == null) cut[i] = new List<double>(); cut[i].Add(t); any = true; } if (u > ej && u < 1 - ej) { if (cut[j] == null) cut[j] = new List<double>(); cut[j].Add(u); any = true; }
            }
            if (!any) break; var n2 = new List<int[]>(); for (int i = 0; i < seg.Count; i++) { if (cut[i] == null) { n2.Add(seg[i]); continue; } cut[i].Sort(); V2 a = P[seg[i][0]], b = P[seg[i][1]]; int last = seg[i][0]; foreach (double t in cut[i]) { int e = id(a + (b - a) * t); if (e != last) n2.Add(new[] { last, e, seg[i][2] }); last = e; } if (last != seg[i][1]) n2.Add(new[] { last, seg[i][1], seg[i][2] }); } seg = n2;
        }
        seg.RemoveAll(g => g[2] == 1 && !Within(O, H, (P[g[0]] + P[g[1]]) * 0.5)); var used = new HashSet<int>(); foreach (var g in seg) { used.Add(g[0]); used.Add(g[1]); } var keep = new List<V2>(); var map = new Dictionary<int, int>(); foreach (int i in used) { map[i] = keep.Count; keep.Add(P[i]); } P = keep; foreach (var g in seg) { g[0] = map[g[0]]; g[1] = map[g[1]]; }
        double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; foreach (V2 p in P) { x0 = Math.Min(x0, p.x); y0 = Math.Min(y0, p.y); x1 = Math.Max(x1, p.x); y1 = Math.Max(y1, p.y); }
        int row = 0; for (double y = y0 + 0.43; y < y1; y += 0.87, row++) for (double x = x0 + (row % 2) * 0.5 + 0.21; x < x1; x += 1.0) { double jx = Math.Sin(x * 91.7 + y * 37.3) * 0.02, jy = Math.Sin(x * 53.1 - y * 77.9) * 0.02; V2 p = new V2(x + jx, y + jy); if (!Within(O, H, p)) continue; bool ok = true; foreach (var g in seg) if (Far(p, P[g[0]], P[g[1]]) < 0.62) { ok = false; break; } if (ok) P.Add(p); }
        // Delaunay, point by point
        int np = P.Count; double w = Math.Max(x1 - x0, y1 - y0) + 1; V2 mid = new V2((x0 + x1) / 2, (y0 + y1) / 2); P.Add(new V2(mid.x - 30 * w, mid.y - 17.1 * w)); P.Add(new V2(mid.x + 30.3 * w, mid.y - 17.3 * w)); P.Add(new V2(mid.x + 0.2 * w, mid.y + 34.7 * w));
        var T = new List<int[]>(); var Q = new List<double[]>(); Action<int, int, int> mk = (a, b, c) => { if (V2.Cross(P[b] - P[a], P[c] - P[a]) < 0) { int t = b; b = c; c = t; } T.Add(new[] { a, b, c }); Q.Add(Round(P[a], P[b], P[c])); }; mk(np, np + 1, np + 2);
        for (int i = 0; i < np; i++) { V2 p = P[i]; var edge = new Dictionary<long, int[]>(); for (int t = T.Count - 1; t >= 0; t--) { double[] q = Q[t]; double dx = p.x - q[0], dy = p.y - q[1]; if (dx * dx + dy * dy >= q[2] * (1 - 1e-12)) continue; int[] v = T[t]; for (int e = 0; e < 3; e++) { int a = v[e], b = v[(e + 1) % 3]; long k = Key(a, b); if (!edge.Remove(k)) edge[k] = new[] { a, b }; } T[t] = T[T.Count - 1]; Q[t] = Q[Q.Count - 1]; T.RemoveAt(T.Count - 1); Q.RemoveAt(Q.Count - 1); } foreach (var e in edge.Values) if (Math.Abs(V2.Cross(P[e[1]] - P[e[0]], p - P[e[0]])) > 1e-15) mk(e[0], e[1], i); }
        foreach (var g in seg) Force(P, T, g[0], g[1], np, 0);
        var res = new List<int>(); foreach (var t in T) { if (t[0] >= np || t[1] >= np || t[2] >= np) continue; V2 c = (P[t[0]] + P[t[1]] + P[t[2]]) * (1 / 3.0); if (Math.Abs(V2.Cross(P[t[1]] - P[t[0]], P[t[2]] - P[t[0]])) > 1e-9 && Within(O, H, c)) { res.Add(t[0]); res.Add(t[1]); res.Add(t[2]); } }
        P.RemoveRange(np, 3); all = P.ConvertAll(p => new V2(p.x * sx, p.y * sy)); return res;
    }
    static long Key(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }
    static double[] Round(V2 a, V2 b, V2 c) { double bx = b.x - a.x, by = b.y - a.y, cx = c.x - a.x, cy = c.y - a.y, d = 2 * (bx * cy - by * cx); if (Math.Abs(d) < 1e-18) return new[] { 0, 0, 1e30 }; double b2 = bx * bx + by * by, c2 = cx * cx + cy * cy, ux = (cy * b2 - by * c2) / d, uy = (bx * c2 - cx * b2) / d; return new[] { a.x + ux, a.y + uy, ux * ux + uy * uy }; }
    static bool Cross(V2 a, V2 b, V2 c, V2 d) { double d1 = V2.Cross(b - a, c - a), d2 = V2.Cross(b - a, d - a), d3 = V2.Cross(d - c, a - c), d4 = V2.Cross(d - c, b - c); return ((d1 > 1e-13 && d2 < -1e-13) || (d1 < -1e-13 && d2 > 1e-13)) && ((d3 > 1e-13 && d4 < -1e-13) || (d3 < -1e-13 && d4 > 1e-13)); }

    /// <summary>Makes a-b an edge: what it crosses is taken out and filled again on both sides.</summary>
    static void Force(List<V2> P, List<int[]> T, int a, int b, int np, int depth)
    {
        if (a == b || depth > 20) return; foreach (var t in T) { bool ha = t[0] == a || t[1] == a || t[2] == a, hb = t[0] == b || t[1] == b || t[2] == b; if (ha && hb) return; }
        V2 A = P[a], B = P[b]; for (int i = 0; i < np; i++) if (i != a && i != b && Far(P[i], A, B) < 1e-7) { Force(P, T, a, i, np, depth + 1); Force(P, T, i, b, np, depth + 1); return; }
        var hit = new List<int[]>(); foreach (var t in T) for (int e = 0; e < 3; e++) { int u = t[e], v = t[(e + 1) % 3]; if (u != a && u != b && v != a && v != b && Cross(A, B, P[u], P[v])) { hit.Add(t); break; } } if (hit.Count == 0) return;
        var next = new Dictionary<int, List<int>>(); var seen = new Dictionary<long, int>(); foreach (var t in hit) for (int e = 0; e < 3; e++) { long k = Key(t[e], t[(e + 1) % 3]); int c; seen.TryGetValue(k, out c); seen[k] = c + 1; }
        foreach (var t in hit) for (int e = 0; e < 3; e++) { int u = t[e], v = t[(e + 1) % 3]; if (seen[Key(u, v)] == 1) { List<int> l; if (!next.TryGetValue(u, out l)) next[u] = l = new List<int>(); l.Add(v); } }
        Func<int, int, List<int>> walk = (from, to) => { var l = new List<int>(); int at = from; for (int g = 0; g < 4000; g++) { List<int> o; if (!next.TryGetValue(at, out o) || o.Count == 0) return null; int n = o[0]; o.RemoveAt(0); if (n == to) return l; l.Add(n); at = n; } return null; };
        var c1 = walk(a, b); var c2 = walk(b, a); if (c1 == null || c2 == null) return; var gone = new HashSet<int[]>(hit); T.RemoveAll(t => gone.Contains(t)); Half(P, T, c1, a, b); Half(P, T, c2, b, a);
    }
    static void Half(List<V2> P, List<int[]> T, List<int> l, int a, int b)
    {
        if (l.Count == 0) return; int c = 0; for (int i = 1; i < l.Count; i++) { double[] q = Round(P[a], P[b], P[l[c]]); double dx = P[l[i]].x - q[0], dy = P[l[i]].y - q[1]; if (dx * dx + dy * dy < q[2]) c = i; } int m = l[c]; Half(P, T, l.GetRange(0, c), a, m); Half(P, T, l.GetRange(c + 1, l.Count - c - 1), m, b); if (V2.Cross(P[b] - P[a], P[m] - P[a]) > 0) T.Add(new[] { a, b, m }); else T.Add(new[] { a, m, b });
    }
}

/// <summary>A sheet of the body: a flat outline and the surface it is laid on. Its paint is drawn on this same flat outline.</summary>
public sealed class Sheet { public string Name; public Func<V2, V3> At; public double Side, X0, Y0, X1, Y1, Fine = 1; public List<V2> Edge; public List<List<V2>> Holes; public int Mat; }

public sealed partial class Mesh3
{
    public static readonly List<Sheet> Sheets = new List<Sheet>(); public static double Bevel = 0.004, Step = 1;

    public static V3 Normal(Func<V2, V3> at, V2 p, double side, double h = 6e-4) { V3 u = at(new V2(p.x + h, p.y)) - at(new V2(p.x - h, p.y)), v = at(new V2(p.x, p.y + h)) - at(new V2(p.x, p.y - h)); return V3.Cross(u, v).Unit * side; }

    /// <summary>Lays a sheet on a surface. 'lines' are the creases: the light changes at once on both sides of them. sx, sy = how far apart its corners are.</summary>
    public int Skin(string name, List<V2> outline, List<List<V2>> holes, List<List<V2>> lines, Func<V2, V3> at, double side, int mat, double sx, double sy, double thick = 0, bool round = true, int edgeMat = -1, double fine = 1)
    {
        sx *= Step; sy *= Step; double bevel = round && thick > 0 ? Bevel : 0; var o = Turn(outline, true); var hs = new List<List<V2>>(); if (holes != null) foreach (var h in holes) hs.Add(Turn(h, false)); var io = bevel > 0 ? Inset(o, bevel) : o; var ih = new List<List<V2>>(); foreach (var h in hs) ih.Add(bevel > 0 ? Inset(h, bevel) : h);
        List<V2> all; List<int> t = Cutter.Fill(io, ih, lines, sx, sy, out all); var sh = new Sheet { Name = name, At = at, Side = side, Edge = o, Holes = hs, Mat = mat, Fine = fine, X0 = 1e9, Y0 = 1e9, X1 = -1e9, Y1 = -1e9 }; foreach (V2 p in o) { sh.X0 = Math.Min(sh.X0, p.x); sh.Y0 = Math.Min(sh.Y0, p.y); sh.X1 = Math.Max(sh.X1, p.x); sh.Y1 = Math.Max(sh.Y1, p.y); } int si = Sheets.Count; Sheets.Add(sh); if (edgeMat < 0) edgeMat = mat;
        var here = new List<int>[all.Count]; var edges = new Dictionary<long, int[]>();
        for (int i = 0; i < t.Count; i += 3)
        {
            int[] v = { t[i], t[i + 1], t[i + 2] }; V2 c = (all[v[0]] + all[v[1]] + all[v[2]]) * (1 / 3.0); var id = new int[3];
            for (int k = 0; k < 3; k++)
            {
                V2 p = all[v[k]], d = c - p; double l = d.Len; V3 n = Normal(at, p + d * Math.Min(0.35, 0.0025 / Math.Max(1e-9, l)), side); int found = -1; if (here[v[k]] == null) here[v[k]] = new List<int>(); foreach (int q in here[v[k]]) if (V3.Dot(N[q], n) > 0.994) { found = q; break; }
                if (found < 0) { found = Add(at(p), n); U[found] = p; here[v[k]].Add(found); } id[k] = found;
                int a = v[k], b = v[(k + 1) % 3]; long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (!edges.Remove(key)) edges[key] = new[] { a, b };
            }
            V3 g = V3.Cross(P[id[1]] - P[id[0]], P[id[2]] - P[id[0]]); if (V3.Dot(g, N[id[0]] + N[id[1]] + N[id[2]]) >= 0) Tri(id[0], id[1], id[2], mat, si); else Tri(id[0], id[2], id[1], mat, si);
        }
        if (thick > 0) foreach (var e in edges.Values)
        {
            V2 a = all[e[0]], b = all[e[1]], dir = (b - a).Unit, outw = new V2(dir.y, -dir.x), mid = (a + b) * 0.5; V3 pa = at(a), pb = at(b), na = Normal(at, a - outw * 0.002, side), nb = Normal(at, b - outw * 0.002, side), ow = (at(mid) - at(mid - outw * 0.004)).Unit, qa = pa, qb = pb;
            if (bevel > 0) { V3 oa = ow, ob = ow; qa = pa + oa * bevel - na * bevel; qb = pb + ob * bevel - nb * bevel; Face(pa, pb, qb, qa, na, nb, (nb * 0.4 + ob).Unit, (na * 0.4 + oa).Unit, edgeMat, ow + na, a, b, si); }
            Face(qa, qb, pb + ow * bevel - nb * thick, pa + ow * bevel - na * thick, ow, ow, ow, ow, edgeMat, ow, a, b, si);
        }
        return si;
    }
    void Face(V3 a, V3 b, V3 c, V3 d, V3 na, V3 nb, V3 nc, V3 nd, int mat, V3 look, V2 ua, V2 ub, int sheet) { int i = Add(a, na); Add(b, nb); Add(c, nc); Add(d, nd); U[i] = ua; U[i + 1] = ub; U[i + 2] = ub; U[i + 3] = ua; if (V3.Dot(V3.Cross(b - a, c - a), look) >= 0) { Tri(i, i + 1, i + 2, mat, sheet); Tri(i, i + 2, i + 3, mat, sheet); } else { Tri(i, i + 2, i + 1, mat, sheet); Tri(i, i + 3, i + 2, mat, sheet); } }

    /// <summary>A smooth surface cut in a grid. f(u, v), both from 0 to 1; 'keep' = values of v where it has a crease.</summary>
    public void Grid(Func<double, double, V3> f, int nu, int nv, double side, int mat, bool wrapU = false)
    {
        Func<double, double, V3> nor = (u, v) => { const double h = 1e-3; double u0 = wrapU ? u - h : Math.Max(0, u - h), u1 = wrapU ? u + h : Math.Min(1, u + h), v0 = Math.Max(0, v - h), v1 = Math.Min(1, v + h); V3 a = f(u1, v) - f(u0, v), b = f(u, v1) - f(u, v0); return V3.Cross(a, b).Unit * side; }; int b0 = P.Count;
        for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) { double u = i / (double)nu, v = j / (double)nv; Add(f(u, v), nor(Math.Max(1e-3, Math.Min(1 - 1e-3, u)), Math.Max(1e-3, Math.Min(1 - 1e-3, v)))); } int w = nv + 1;
        for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { int a = b0 + i * w + j, b = a + w; Both(a, b, b + 1, mat); Both(a, b + 1, a + 1, mat); }
    }
    void Both(int a, int b, int c, int mat, int sheet = -1) { V3 g = V3.Cross(P[b] - P[a], P[c] - P[a]); if (g.Len < 1e-12) return; if (V3.Dot(g, N[a] + N[b] + N[c]) >= 0) Tri(a, b, c, mat, sheet); else Tri(a, c, b, mat, sheet); }

    /// <summary>A strip with the same section all along a line: 'sec' = pairs of (across, up); up = the way 'nor' looks. Each face is flat across.</summary>
    public void Strip(List<V3> path, Func<int, V3> nor, int mat, bool closed, bool caps, params double[] sec)
    {
        int n = path.Count, m = sec.Length / 2; var ring = new V3[n][]; var side = new V3[n]; var up = new V3[n];
        for (int i = 0; i < n; i++) { V3 a = path[closed ? (i + n - 1) % n : Math.Max(0, i - 1)], b = path[closed ? (i + 1) % n : Math.Min(n - 1, i + 1)], p = path[i], d = ((p - a).Unit + (b - p).Unit).Unit; if ((p - a).Len < 1e-9) d = (b - p).Unit; if ((b - p).Len < 1e-9) d = (p - a).Unit; V3 u = nor(i); u = (u - d * V3.Dot(u, d)).Unit; V3 s = V3.Cross(d, u).Unit; double k = 1; if ((p - a).Len > 1e-9) k = 1 / Math.Max(0.74, V3.Dot(d, (p - a).Unit)); side[i] = s; up[i] = u; ring[i] = new V3[m]; for (int j = 0; j < m; j++) ring[i][j] = p + s * (sec[j * 2] * k) + u * sec[j * 2 + 1]; }
        for (int i = 0; i < (closed ? n : n - 1); i++) { int q = (i + 1) % n; for (int j = 0; j + 1 < m; j++) { double dx = sec[j * 2 + 2] - sec[j * 2], dy = sec[j * 2 + 3] - sec[j * 2 + 1], l = Math.Sqrt(dx * dx + dy * dy); if (l < 1e-9) continue; V3 na = side[i] * (-dy / l) + up[i] * (dx / l), nb = side[q] * (-dy / l) + up[q] * (dx / l); V3 a = ring[i][j], b = ring[q][j], c = ring[q][j + 1], d = ring[i][j + 1]; int k = Add(a, na); Add(b, nb); Add(c, nb); Add(d, na); Both(k, k + 1, k + 2, mat); Both(k, k + 2, k + 3, mat); } }
        if (caps && !closed) for (int e = 0; e < 2; e++) { int i = e == 0 ? 0 : n - 1; V3 d = e == 0 ? (path[0] - path[1]).Unit : (path[n - 1] - path[n - 2]).Unit; int k = P.Count; for (int j = 0; j < m; j++) Add(ring[i][j], d); for (int j = 1; j + 1 < m; j++) Both(k, k + j, k + j + 1, mat); }
    }
    /// <summary>Raised trim: flat top, two slanted sides.</summary>
    public void Trim(List<V3> path, Func<int, V3> nor, double w, double h, int mat, bool closed = false) { Strip(path, nor, mat, closed, true, -w / 2, -0.001, -w * 0.30, h, w * 0.30, h, w / 2, -0.001); }
}