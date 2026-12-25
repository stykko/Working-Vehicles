using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>A border or a hard edge inside a sheet, on its flat drawing. Kind: 0 = nothing beside it (a gap), 1 = worn (sticks out), 2 = shaded (a corner that goes in).</summary>
struct Seg { public V2 A, B; public int Kind; }

/// <summary>One sheet of a simple model: a few triangles and their flat drawing in metres. It is painted as one picture.</summary>
sealed class Sh
{
    public string Name, Look; public double Fine = 1, Flow = 0, Soft; public Sh Of;      // Flow: which way the brush goes (degrees from the drawing's x); Soft: as in Pc, when it is less; Of: the sheet of the other side, with the same picture
    public readonly List<V3> P = new List<V3>(); public readonly List<V2> Q = new List<V2>(); public readonly List<int> T = new List<int>();
    public V3[] N; public readonly List<Seg> Edge = new List<Seg>(); public readonly HashSet<int> Back = new HashSet<int>();      // normal of each corner; triangles that are also seen from behind
    public double X0, Y0, X1, Y1, Dpm; public int X, Y, w, h; public bool Turn;

    public int Count { get { return T.Count / 3; } }
    public Sh Src { get { return Of ?? this; } }
    public int Add(V3 p, V2 q) { P.Add(p); Q.Add(q); return P.Count - 1; }
    public void Tri(int a, int b, int c) { if (V3.Cross(P[b] - P[a], P[c] - P[a]).Len < 1e-8) return; T.Add(a); T.Add(b); T.Add(c); }
    /// <summary>The normal of a triangle, as long as twice its area.</summary>
    public V3 Cut(int t) { V3 a = P[T[t * 3]]; return V3.Cross(P[T[t * 3 + 1]] - a, P[T[t * 3 + 2]] - a); }
    public V3 Mid(int t) { return (P[T[t * 3]] + P[T[t * 3 + 1]] + P[T[t * 3 + 2]]) * (1 / 3.0); }
    public void Turned() { for (int t = 0; t < Count; t++) { int a = T[t * 3 + 1]; T[t * 3 + 1] = T[t * 3 + 2]; T[t * 3 + 2] = a; } }
    /// <summary>Turns the whole sheet so most of it looks the way that is asked for.</summary>
    public Sh Toward(Func<V3, V3> to) { double s = 0; for (int t = 0; t < Count; t++) s += V3.Dot(Cut(t), to(Mid(t)).Unit); if (s < 0) Turned(); return this; }
    public Sh Way(double flow) { Flow = flow; return this; }
    public void Size() { X0 = Y0 = 1e9; X1 = Y1 = -1e9; foreach (V2 q in Q) { X0 = Min(X0, q.x); Y0 = Min(Y0, q.y); X1 = Max(X1, q.x); Y1 = Max(Y1, q.y); } }
    /// <summary>Moves corners onto the given places when they are close to one, so two sheets meet without a slit.</summary>
    public Sh Snap(double near, IEnumerable<V3> to) { var l = new List<V3>(to); for (int i = 0; i < P.Count; i++) { double best = near; V3 b = P[i]; foreach (V3 q in l) { double d = (q - P[i]).Len; if (d < best) { best = d; b = q; } } P[i] = b; } return this; }
    public Sh Snap(double near, params Sh[] to) { var l = new List<V3>(); foreach (Sh s in to) l.AddRange(s.P); return Snap(near, l); }
}

/// <summary>A piece of the car as the game has it: something that moves on its own, or is seen through.</summary>
sealed class Pc
{
    public string Name; public readonly List<Sh> S = new List<Sh>(); public bool Glass; public double Soft = 40;      // Soft: edges flatter than this are drawn round
    public Pc(string name) { Name = name; }
    Sh New(string name, string look, double fine) { var s = new Sh { Name = name, Look = look, Fine = fine }; S.Add(s); return s; }
    public Sh this[string name] { get { foreach (Sh s in S) if (s.Name == name) return s; throw new Exception("no sheet " + name + " in " + Name); } }
    public void Put(Pc o) { S.AddRange(o.S); }
    public void Put(Pc o, Func<V3, V3> f) { foreach (Sh a in o.S) { for (int i = 0; i < a.P.Count; i++) a.P[i] = f(a.P[i]); S.Add(a); } }
    /// <summary>The same piece on the other side of the car; it is painted with the same pictures.</summary>
    public Pc Other(string name) { var r = new Pc(name) { Glass = Glass, Soft = Soft }; foreach (Sh a in S) { var b = new Sh { Name = a.Name, Look = a.Look, Fine = a.Fine, Flow = a.Flow, Soft = a.Soft, Of = a.Src }; foreach (V3 p in a.P) b.P.Add(new V3(-p.x, p.y, p.z)); b.Q.AddRange(a.Q); b.T.AddRange(a.T); b.Turned(); r.S.Add(b); } return r; }

    // ------------------------------------------------------------------ ways to make a sheet
    /// <summary>A net of rows with the same number of points.</summary>
    public Sh Net(string name, string look, List<V3[]> r, Func<V3, V3> to, double fine = 1)
    {
        var s = New(name, look, fine); int n = r.Count, m = r[0].Length; var u = new double[n]; var v = new double[m];
        for (int i = 1; i < n; i++) { double d = 0; for (int j = 0; j < m; j++) d += (r[i][j] - r[i - 1][j]).Len; u[i] = u[i - 1] + Max(1e-4, d / m); }
        for (int j = 1; j < m; j++) { double d = 0; for (int i = 0; i < n; i++) d += (r[i][j] - r[i][j - 1]).Len; v[j] = v[j - 1] + Max(1e-4, d / n); }
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) s.Add(r[i][j], new V2(u[i], v[j]));
        for (int i = 0; i + 1 < n; i++) for (int j = 0; j + 1 < m; j++) { int a = i * m + j, b = a + m, c = b + 1, d = a + 1; if ((r[i][j] - r[i + 1][j + 1]).Len <= (r[i + 1][j] - r[i][j + 1]).Len) { s.Tri(a, b, c); s.Tri(a, c, d); } else { s.Tri(a, b, d); s.Tri(b, c, d); } }
        return s.Toward(to);
    }
    public Sh Net(string name, string look, List<V3[]> r, V3 to, double fine = 1) { return Net(name, look, r, p => to, fine); }

    /// <summary>The strip between two lines that have their own number of points.</summary>
    public Sh Zip(string name, string look, V3[] a, V3[] b, Func<V3, V3> to, double fine = 1)
    {
        var s = New(name, look, fine); Func<V3[], double[]> run = l => { var r = new double[l.Length]; for (int i = 1; i < l.Length; i++) r[i] = r[i - 1] + (l[i] - l[i - 1]).Len; return r; }; double[] ra = run(a), rb = run(b); double la = ra[a.Length - 1], lb = rb[b.Length - 1], len = Max(la, lb), wide = 0;
        for (int i = 0; i < a.Length; i++) { double best = 1e9; for (int j = 0; j + 1 < b.Length; j++) { V3 e = b[j + 1] - b[j]; double k = Max(0, Min(1, V3.Dot(a[i] - b[j], e) / Max(1e-12, V3.Dot(e, e)))); best = Min(best, (a[i] - b[j] - e * k).Len); } wide = Max(wide, best); }
        for (int i = 0; i < a.Length; i++) s.Add(a[i], new V2(ra[i] / Max(1e-9, la) * len, 0)); for (int j = 0; j < b.Length; j++) s.Add(b[j], new V2(rb[j] / Max(1e-9, lb) * len, wide));
        int p = 0, q = 0, n = a.Length; while (p + 1 < n || q + 1 < b.Length) { if (q + 1 >= b.Length || p + 1 < n && (a[p + 1] - b[q]).Len <= (b[q + 1] - a[p]).Len) { s.Tri(p, n + q, p + 1); p++; } else { s.Tri(p, n + q, n + q + 1); q++; } }
        return s.Toward(to);
    }
    public Sh Zip(string name, string look, V3[] a, V3[] b, V3 to, double fine = 1) { return Zip(name, look, a, b, p => to, fine); }

    /// <summary>An outline on a curved surface, cut into triangles through the points of its border and of the lines; no others are added.</summary>
    public Sh Face(string name, string look, List<V2> o, List<List<V2>> lines, Func<V2, V3> at, Func<V3, V3> to, double fine = 1)
    {
        var s = New(name, look, fine); List<V2> all; var t = Cutter.Fill(o, null, lines, 10, 10, out all); foreach (V2 q in all) s.Add(at(q), q); for (int i = 0; i < t.Count; i += 3) s.Tri(t[i], t[i + 1], t[i + 2]); return s.Toward(to);
    }
    public Sh Face(string name, string look, List<V2> o, List<List<V2>> lines, Func<V2, V3> at, V3 to, double fine = 1) { return Face(name, look, o, lines, at, p => to, fine); }

    /// <summary>A polygon that is flat, or nearly so.</summary>
    public Sh Flat(string name, string look, V3 to, params V3[] p) { return Flat(name, look, to, 1, p); }
    public Sh Flat(string name, string look, V3 to, double fine, params V3[] p)
    {
        V3 n = new V3(0, 0, 0); for (int i = 0; i < p.Length; i++) { V3 a = p[i], b = p[(i + 1) % p.Length]; n = n + new V3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)); } n = n.Unit;
        V3 u = Abs(n.y) > 0.9 ? new V3(1, 0, 0) : V3.Cross(new V3(0, 1, 0), n).Unit, v = V3.Cross(n, u).Unit; if (Abs(n.y) <= 0.9 && v.y < 0) v = v * -1; if (Abs(n.y) > 0.9 && v.z < 0) v = v * -1;
        var o = new List<V2>(); var at = new List<V3>(); foreach (V3 q in p) { o.Add(new V2(V3.Dot(q, u), V3.Dot(q, v))); at.Add(q); }
        var s = New(name, look, fine); List<V2> all; var t = Cutter.Fill(o, null, null, 10, 10, out all); foreach (V2 q in all) { double best = 1e9; V3 b = at[0]; for (int i = 0; i < o.Count; i++) { double d = (o[i] - q).Len; if (d < best) { best = d; b = at[i]; } } s.Add(b, q); } for (int i = 0; i < t.Count; i += 3) s.Tri(t[i], t[i + 1], t[i + 2]); return s.Toward(q => to);
    }

    static V3 Rot(V3 p, V3 g) { double a = g.x * PI / 180, b = g.y * PI / 180, c = g.z * PI / 180; p = new V3(p.x * Cos(c) - p.y * Sin(c), p.x * Sin(c) + p.y * Cos(c), p.z); p = new V3(p.x, p.y * Cos(a) - p.z * Sin(a), p.y * Sin(a) + p.z * Cos(a)); return new V3(p.x * Cos(b) + p.z * Sin(b), p.y, -p.x * Sin(b) + p.z * Cos(b)); }
    /// <summary>A box turned by degrees around x, y, z. skip: sides to leave out (r l u d f b). thin: how much narrower its top is.</summary>
    public void Box(string name, string look, V3 c, V3 size, V3 turn, string skip = "", double fine = 1, double thin = 1)
    {
        double a = size.x / 2, b = size.y / 2, d = size.z / 2; Func<double, double, double, V3> k = (x, y, z) => c + Rot(new V3(x * a * (y > 0 ? thin : 1), y * b, z * d * (y > 0 ? thin : 1)), turn);
        Action<string, V3, V3[]> f = (n, dir, q) => { if (!skip.Contains(n)) Flat(name + "." + n, look, Rot(dir, turn), fine, q); };
        f("r", new V3(1, 0, 0), new[] { k(1, -1, -1), k(1, 1, -1), k(1, 1, 1), k(1, -1, 1) }); f("l", new V3(-1, 0, 0), new[] { k(-1, -1, -1), k(-1, 1, -1), k(-1, 1, 1), k(-1, -1, 1) }); f("u", new V3(0, 1, 0), new[] { k(-1, 1, -1), k(1, 1, -1), k(1, 1, 1), k(-1, 1, 1) });
        f("d", new V3(0, -1, 0), new[] { k(-1, -1, -1), k(1, -1, -1), k(1, -1, 1), k(-1, -1, 1) }); f("f", new V3(0, 0, 1), new[] { k(-1, -1, 1), k(1, -1, 1), k(1, 1, 1), k(-1, 1, 1) }); f("b", new V3(0, 0, -1), new[] { k(-1, -1, -1), k(1, -1, -1), k(1, 1, -1), k(-1, 1, -1) });
    }

    /// <summary>A rod through points, with flat sides.</summary>
    public Sh Rod(string name, string look, double r, int sides, params double[] xyz)
    {
        var c = new List<V3>(); for (int i = 0; i < xyz.Length; i += 3) c.Add(new V3(xyz[i], xyz[i + 1], xyz[i + 2])); var rows = new List<V3[]>(); V3 u = new V3(0, 0, 0);
        for (int i = 0; i < c.Count; i++) { V3 d = (c[Min(c.Count - 1, i + 1)] - c[Max(0, i - 1)]).Unit; if (i == 0) u = V3.Cross(d, Abs(d.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Unit; else u = (u - d * V3.Dot(u, d)).Unit; V3 v = V3.Cross(d, u); var l = new V3[sides + 1]; for (int k = 0; k <= sides; k++) { double a = 2 * PI * k / sides; l[k] = c[i] + u * (r * Cos(a)) + v * (r * Sin(a)); } rows.Add(l); }
        return Net(name, look, rows, p => { double best = 1e9; V3 q = p; for (int i = 0; i + 1 < c.Count; i++) { V3 e = c[i + 1] - c[i]; double t = Max(0, Min(1, V3.Dot(p - c[i], e) / V3.Dot(e, e))); V3 w = p - (c[i] + e * t); if (w.Len < best) { best = w.Len; q = w; } } return q; });
    }

    /// <summary>A turned shape: height along the axis and radius. flat = drawn as seen along the axis, otherwise unrolled.</summary>
    public Sh Spin(string name, string look, V3 c, V3 axis, int sides, bool flat, double fine, params double[] hr)
    {
        V3 a = axis.Unit, u = Abs(a.y) < 0.9 ? V3.Cross(new V3(0, 1, 0), a).Unit : new V3(1, 0, 0), v = V3.Cross(a, u); int m = hr.Length / 2; var s = New(name, look, fine); double len = 0, big = 0; for (int j = 0; j < m; j++) big = Max(big, hr[j * 2 + 1]);
        for (int j = 0; j < m; j++)
        {
            if (j > 0) len += new V2(hr[j * 2] - hr[j * 2 - 2], hr[j * 2 + 1] - hr[j * 2 - 1]).Len; double r = hr[j * 2 + 1];
            for (int k = 0; k <= sides; k++) { double an = 2 * PI * (k + 0.5) / sides, x = Cos(an) * r, y = Sin(an) * r; s.Add(c + a * hr[j * 2] + u * x + v * y, flat ? new V2(x, y) : new V2((k + 0.5) * 2 * PI / sides * big, len)); }
        }
        for (int j = 0; j + 1 < m; j++) for (int k = 0; k < sides; k++) { int p = j * (sides + 1) + k, q = p + sides + 1; s.Tri(p, p + 1, q + 1); s.Tri(p, q + 1, q); }
        V3 lo = c + a * hr[0], hi = c + a * hr[(m - 1) * 2], mid = (lo + hi) * 0.5; double sum = 0; for (int t = 0; t < s.Count; t++) { V3 g = s.Mid(t) - mid; V3 rad = g - a * V3.Dot(g, a); sum += V3.Dot(s.Cut(t), rad.Unit) + V3.Dot(s.Cut(t), a) * (flat ? 3 : 0.01); } if (sum < 0) s.Turned(); return s;
    }
}

/// <summary>What has to be known of the whole car before it is painted: normals, edges, what is seen from behind, what shades what.</summary>
static class Whole
{
    static (int, int, int) Key(V3 p) { return ((int)Round(p.x * 2500), (int)Round(p.y * 2500), (int)Round(p.z * 2500)); }

    /// <summary>Normals: neighbours that turn less than the piece's angle are drawn as one round surface.</summary>
    public static void Normals(IEnumerable<Pc> all)
    {
        foreach (Pc p in all)
        {
            var at = new Dictionary<(int, int, int), List<(V3, double)>>(); foreach (Sh s in p.S) for (int t = 0; t < s.Count; t++) { V3 n = s.Cut(t).Unit; for (int k = 0; k < 3; k++) { V3 a = s.P[s.T[t * 3 + k]], b = s.P[s.T[t * 3 + (k + 1) % 3]], c = s.P[s.T[t * 3 + (k + 2) % 3]]; double w = Acos(Max(-1, Min(1, V3.Dot((b - a).Unit, (c - a).Unit)))); List<(V3, double)> l; if (!at.TryGetValue(Key(a), out l)) at[Key(a)] = l = new List<(V3, double)>(); l.Add((n, w)); } }
            foreach (Sh s in p.S) { double cos = Cos((s.Soft > 0 ? Min(s.Soft, p.Soft) : p.Soft) * PI / 180); s.N = new V3[s.T.Count]; for (int t = 0; t < s.Count; t++) { V3 n = s.Cut(t).Unit; for (int k = 0; k < 3; k++) { V3 sum = new V3(0, 0, 0); foreach (var q in at[Key(s.P[s.T[t * 3 + k]])]) if (V3.Dot(q.Item1, n) > cos) sum = sum + q.Item1 * q.Item2; s.N[t * 3 + k] = sum.Unit; } } }
        }
    }

    /// <summary>True for a car whose doors share their corners with the body: what belongs to another piece lies across a gap, which is only painted.</summary>
    public static bool Shut;

    /// <summary>Finds for every sheet the edges a painter would draw: gaps, worn corners, shaded corners.</summary>
    public static void Edges(IEnumerable<Pc> all)
    {
        var at = new Dictionary<((int, int, int), (int, int, int)), List<(Sh, int)>>(); Func<(int, int, int), (int, int, int), ((int, int, int), (int, int, int))> ed = (a, b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);
        foreach (Pc p in all) foreach (Sh s in p.S) for (int t = 0; t < s.Count; t++) for (int k = 0; k < 3; k++) { var e = ed(Key(s.P[s.T[t * 3 + k]]), Key(s.P[s.T[t * 3 + (k + 1) % 3]])); if (e.Item1.Equals(e.Item2)) continue; List<(Sh, int)> l; if (!at.TryGetValue(e, out l)) at[e] = l = new List<(Sh, int)>(); l.Add((s, t)); }
        var own = new Dictionary<Sh, Pc>(); foreach (Pc p in all) foreach (Sh s in p.S) own[s] = p;
        foreach (Pc p in all) foreach (Sh s in p.S) { if (s.Of != null) continue; s.Edge.Clear(); for (int t = 0; t < s.Count; t++) for (int k = 0; k < 3; k++)
        {
            int i = s.T[t * 3 + k], j = s.T[t * 3 + (k + 1) % 3]; var e = ed(Key(s.P[i]), Key(s.P[j])); if (e.Item1.Equals(e.Item2)) continue; int kind = 0; V3 n = s.Cut(t).Unit, m = s.Mid(t); bool same = false;
            foreach (var q in at[e]) { if (q.Item1 == s && q.Item2 == t || Shut && own[q.Item1] != p) continue; V3 n2 = q.Item1.Cut(q.Item2).Unit; if (V3.Dot(n, n2) < -0.999) continue; double an = Acos(Max(-1, Min(1, V3.Dot(n, n2)))) * 180 / PI; if (an < 27) { same = true; break; } kind = V3.Dot(n, q.Item1.Mid(q.Item2) - m) < 0 ? 1 : 2; }
            if (!same) s.Edge.Add(new Seg { A = s.Q[i], B = s.Q[j], Kind = kind });
        } }
    }
}
