using System;
using System.Collections.Generic;
using static System.Math;

public sealed partial class Mesh3
{
    /// <summary>A surface through sections that all have the same number of points. hard = where it has a crease across; nu, nv = pieces per span.</summary>
    public void Loft(List<V3[]> S, bool[] hard, int nu, int nv, double side, int mat, bool smooth = true, int[] mats = null)
    {
        int n = S.Count, m = S[0].Length; var t = new double[n]; for (int i = 1; i < n; i++) { double d = 0; for (int j = 0; j < m; j++) d += (S[i][j] - S[i - 1][j]).Len; t[i] = t[i - 1] + Max(1e-5, d / m); }
        var ts = new List<double>(); for (int i = 0; i + 1 < n; i++) for (int k = 0; k < nu; k++) ts.Add(t[i] + (t[i + 1] - t[i]) * k / nu); ts.Add(t[n - 1]); var R = new V3[ts.Count, m];
        for (int j = 0; j < m; j++) { var a = new double[n * 2]; var b = new double[n * 2]; var c = new double[n * 2]; for (int i = 0; i < n; i++) { a[i * 2] = b[i * 2] = c[i * 2] = t[i]; a[i * 2 + 1] = S[i][j].x; b[i * 2 + 1] = S[i][j].y; c[i * 2 + 1] = S[i][j].z; } bool cu = smooth && n > 2; var fx = cu ? Cad.C(a) : Cad.L(a); var fy = cu ? Cad.C(b) : Cad.L(b); var fz = cu ? Cad.C(c) : Cad.L(c); for (int i = 0; i < ts.Count; i++) R[i, j] = new V3(fx(ts[i]), fy(ts[i]), fz(ts[i])); }
        int j0 = 0; while (j0 < m - 1)
        {
            int j1 = j0 + 1; while (j1 < m - 1 && !(hard != null && hard[j1])) j1++; int run = j1 - j0, q = run == 1 ? 1 : run * nv; var g = new V3[ts.Count, q + 1];
            for (int i = 0; i < ts.Count; i++)
            {
                if (run == 1) { g[i, 0] = R[i, j0]; g[i, 1] = R[i, j1]; continue; } var tt = new double[run + 1]; for (int j = 1; j <= run; j++) tt[j] = tt[j - 1] + Max(1e-6, (R[i, j0 + j] - R[i, j0 + j - 1]).Len); var a = new double[run * 2 + 2]; var b = new double[run * 2 + 2]; var c = new double[run * 2 + 2]; for (int j = 0; j <= run; j++) { a[j * 2] = b[j * 2] = c[j * 2] = tt[j]; a[j * 2 + 1] = R[i, j0 + j].x; b[j * 2 + 1] = R[i, j0 + j].y; c[j * 2 + 1] = R[i, j0 + j].z; }
                var fx = Cad.C(a); var fy = Cad.C(b); var fz = Cad.C(c); for (int k = 0; k <= q; k++) { int sp = Min(run - 1, k / nv); double u = tt[sp] + (tt[sp + 1] - tt[sp]) * (k - sp * nv) / nv; g[i, k] = new V3(fx(u), fy(u), fz(u)); }
            }
            Patch(g, side, mats == null ? mat : mats[j0]); j0 = j1;
        }
    }
    /// <summary>When it has a name, every piece of a loft becomes a sheet of its own (to be painted).</summary>
    public string Unwrap = null; public double UnwrapFine = 1;
    public void Patch(V3[,] g, double side, int mat)
    {
        int a = g.GetLength(0), b = g.GetLength(1), b0 = P.Count, sheet = -1; double[] su = new double[a], sv = new double[b];
        if (Unwrap != null) { for (int i = 1; i < a; i++) { double d = 0; for (int j = 0; j < b; j++) d = Max(d, (g[i, j] - g[i - 1, j]).Len); su[i] = su[i - 1] + Max(1e-4, d); } for (int j = 1; j < b; j++) { double d = 0; for (int i = 0; i < a; i++) d = Max(d, (g[i, j] - g[i, j - 1]).Len); sv[j] = sv[j - 1] + Max(1e-4, d); } Func<V2, V3> at = p => { int i = 0, j = 0; while (i < a - 2 && p.x > su[i + 1]) i++; while (j < b - 2 && p.y > sv[j + 1]) j++; double u = (p.x - su[i]) / (su[i + 1] - su[i]), v = (p.y - sv[j]) / (sv[j + 1] - sv[j]); return (g[i, j] * (1 - u) + g[i + 1, j] * u) * (1 - v) + (g[i, j + 1] * (1 - u) + g[i + 1, j + 1] * u) * v; }; sheet = Sheets.Count; Sheets.Add(new Sheet { Name = Unwrap, At = at, Side = side, X0 = 0, Y0 = 0, X1 = su[a - 1], Y1 = sv[b - 1], Fine = UnwrapFine, Mat = mat, Edge = new List<V2> { new V2(0, 0), new V2(su[a - 1], 0), new V2(su[a - 1], sv[b - 1]), new V2(0, sv[b - 1]) } }); }
        for (int i = 0; i < a; i++) for (int j = 0; j < b; j++)
        {
            V3 n = new V3(0, 0, 0); for (int tr = 0; tr < 3 && n.Len < 1e-14; tr++) { int i0 = Max(0, i - 1 - tr), i1 = Min(a - 1, i + 1 + tr), q0 = Max(0, j - 1 - tr), q1 = Min(b - 1, j + 1 + tr); int ic = tr == 0 ? i : i < a / 2 ? Min(a - 1, i + tr) : Max(0, i - tr), jc = tr == 0 ? j : j < b / 2 ? Min(b - 1, j + tr) : Max(0, j - tr); n = V3.Cross(g[i1, jc] - g[i0, jc], g[ic, q1] - g[ic, q0]) * side; } int id = Add(g[i, j], n); U[id] = new V2(su[i], sv[j]);
        }
        for (int i = 0; i + 1 < a; i++) for (int j = 0; j + 1 < b; j++) { int k = b0 + i * b + j; if ((g[i, j] - g[i + 1, j + 1]).Len < (g[i + 1, j] - g[i, j + 1]).Len) { Both(k, k + b, k + b + 1, mat, sheet); Both(k, k + b + 1, k + 1, mat, sheet); } else { Both(k, k + b, k + 1, mat, sheet); Both(k + b, k + b + 1, k + 1, mat, sheet); } }
    }
    public void FlatTo(V3 a, V3 b, V3 c, V3 d, int mat, V3 look) { V3 n = V3.Cross(b - a, c - a); if (n.Len < 1e-14) n = V3.Cross(c - a, d - a); if (V3.Dot(n, look) >= 0) Flat(a, b, c, d, mat); else Flat(d, c, b, a, mat); }
    public void Join(Mesh3 o) { int b = P.Count; P.AddRange(o.P); N.AddRange(o.N); U.AddRange(o.U); foreach (int t in o.T) T.Add(t + b); M.AddRange(o.M); C.AddRange(o.C); }
    public Mesh3 Other() { var r = new Mesh3(); for (int i = 0; i < P.Count; i++) { r.P.Add(new V3(-P[i].x, P[i].y, P[i].z)); r.N.Add(new V3(-N[i].x, N[i].y, N[i].z)); r.U.Add(U[i]); } for (int t = 0; t < M.Count; t++) { r.T.Add(T[t * 3]); r.T.Add(T[t * 3 + 2]); r.T.Add(T[t * 3 + 1]); r.M.Add(M[t]); r.C.Add(C[t]); } return r; }
}

static partial class Cad
{
    public static bool Fine = true; const double Top = Crease + Arc;
    public static readonly Dictionary<string, Mesh3> Piece = new Dictionary<string, Mesh3>();
    static readonly Func<double, double> gapR = C(0.20, -0.748, 0.29, -0.752, 0.362, -0.756, 0.551, -0.764, 0.70, -0.764, 0.783, -0.761, 0.856, -0.749, 0.93, -0.705);
    static V3 On(double z, double y, double off = 0) { V2 p = SideAt(z, y); V3 q = Side(p); return off == 0 ? q : q + Mesh3.Normal(Side, p, -1) * off; }
    static List<V3> OnPath(double off, params double[] zy) { var o = new List<V3>(); for (int i = 0; i + 1 < zy.Length; i += 2) o.Add(On(zy[i], zy[i + 1], off)); return o; }
    static V3 SideN(V3 p) { return Mesh3.Normal(Side, SideAt(p.z, p.y), -1); }
    static List<V3> Fill(List<V3> a, double step) { var o = new List<V3>(); for (int i = 0; i + 1 < a.Count; i++) { int k = Max(1, (int)Round((a[i + 1] - a[i]).Len / step)); for (int j = 0; j < k; j++) o.Add(a[i] + (a[i + 1] - a[i]) * (j / (double)k)); } o.Add(a[a.Count - 1]); return o; }
    static List<V2> Away(List<V2> arch, double d) { var o = new List<V2>(); for (int i = 1; i + 1 < arch.Count; i++) { V2 t = (arch[i + 1] - arch[i - 1]).Unit, n = new V2(-t.y, t.x); V2 c = new V2(arch[0].x > 0 ? 1.5 : -1.5, 0.35); if ((arch[i] + n * 0.01 - c).Len < (arch[i] - c).Len) n = n * -1; o.Add(arch[i] + n * d); } return o; }

    public static void Build()
    {
        Piece.Clear(); Mesh3.Sheets.Clear(); var body = new Mesh3(); RightSide(body); Front(body); Rear(body); Cabin(body); Trims(body); body.Mirror(0, 0); Plates(body); Piece["body"] = body;
        var d = new Mesh3(); Door(d); Piece["doorR"] = d; Piece["doorL"] = d.Other(); var h = new Mesh3(); HoodLid(h); Piece["hood"] = h; var t = new Mesh3(); Lid(t); Letters(t); Piece["trunk"] = t; var g = new Mesh3(); Glasses(g); Piece["glass"] = g;
        var w = new Mesh3(); Wheel(w); Piece["wheel"] = w; Under(body); Inside();
    }

    // ------------------------------------------------------------------ sides
    static void RightSide(Mesh3 m)
    {
        double sx = 0.105, sy = 0.075, th = 0.02;
        // front fender
        var o = new List<V2>(); foreach (double y in new[] { 0.212, 0.29, 0.40, 0.545, 0.68, 0.80, 0.87 }) o.Add(SideAt(0.579, y)); o.Add(new V2(0.581, Top)); o.Add(new V2(2.515, Top)); o.Add(SideAt(2.498, 0.787)); o.Add(SideAt(2.446, 0.784)); o.Add(SideAt(2.441, 0.77)); o.Add(SideAt(2.439, 0.66)); o.Add(new V2(2.440, 0.545)); o.Add(new V2(2.445, 0.45)); o.Add(new V2(2.435, 0.322)); o.Add(new V2(2.2, 0.305)); o.Add(new V2(1.941, 0.285)); foreach (V2 a in ArchF) if (a.x > 1.5 ? a.y > 0.30 : a.y > 0.22) o.Add(SideAt(a.x, a.y)); o.Add(new V2(1.030, 0.212));
        var ey = new List<V2>(); foreach (V2 a in Away(ArchF, 0.105)) if (a.y > 0.30 && a.y < CrestY(a.x) - 0.03) ey.Add(SideAt(a.x, a.y));
        m.Skin("fenderF", o, null, new List<List<V2>> { Mesh3.Pts(0.579, Crease, 1.17, Crease), Mesh3.Pts(1.90, Crease, 2.44, Crease), ey }, Side, -1, Mat.Paint, sx, sy, th);
        o = Mesh3.Pts(0.60, 0, 2.515, 0, 2.425, 0.097, 0.60, 0.097); m.Skin("fenderTop", o, null, null, FendTop, -1, Mat.Paint, 0.12, 0.05, th);
        // rear quarter
        o = new List<V2>(); foreach (double y in new[] { 0.212, 0.29, 0.40, 0.545, 0.68, 0.755 }) o.Add(SideAt(gapR(y) - 0.0025, y)); o.Add(new V2(-0.7645, Top)); o.Add(new V2(-2.795, Top)); foreach (double k in new[] { 0.0, 0.25, 0.5, 0.75, 1.0 }) o.Add(SideAt(-2.793 - 0.168 * k, 0.848 - 0.218 * k)); o.Add(SideAt(-2.968, 0.600)); o.Add(SideAt(-2.966, 0.555)); foreach (double[] a in new[] { new[] { -2.90, 0.465 }, new[] { -2.80, 0.40 }, new[] { -2.742, 0.372 }, new[] { -2.651, 0.350 }, new[] { -2.425, 0.330 }, new[] { -2.201, 0.312 }, new[] { -2.000, 0.293 } }) o.Add(new V2(a[0], a[1])); for (int i = ArchR.Count - 1; i >= 0; i--) { V2 a = ArchR[i]; if (a.x < -1.5 ? a.y > 0.30 : a.y > 0.22) o.Add(SideAt(a.x, a.y)); } o.Add(new V2(-1.071, 0.212));
        ey = new List<V2>(); foreach (V2 a in Away(ArchR, 0.105)) if (a.y > 0.30 && a.x < -0.80) ey.Add(SideAt(a.x, a.y));
        m.Skin("quarter", o, null, new List<List<V2>> { Mesh3.Pts(-0.765, Crease, -1.10, Crease), Mesh3.Pts(-1.85, Crease, -2.97, Crease), ey }, Side, -1, Mat.Paint, sx, sy, th);
        o = Mesh3.Pts(-0.7645, 0, -2.797, 0, -2.722, 0.099, -1.7, 0.1, -0.88, 0.1, -0.745, 0.075); m.Skin("hipTop", o, null, null, HipTop, -1, Mat.Paint, 0.085, 0.034, th);
        // the fold between the trunk lid and the tail lamp
        V3 a0 = new V3(0.866, 0.846, -2.793), a1 = new V3(0.853, 0.622, -2.926), b0 = new V3(0.791, 0.842, -2.722), b1 = new V3(0.797, 0.600, -2.862); var S = new List<V3[]>(); var W = new List<V3[]>(); for (int i = 0; i <= 4; i++) { double k = i / 4.0; V3 p = b0 + (b1 - b0) * k, q = a0 + (a1 - a0) * k, mid = (p + q) * 0.5 + new V3(-0.006, 0, 0.010); S.Add(new[] { p, mid, q }); W.Add(new[] { p + new V3(0.001, 0, 0.14), p }); } m.Loft(S, new[] { false, true, false }, 2, 1, -1, Mat.Paint, false); m.Loft(W, null, 1, 1, -1, Mat.Paint, false);
    }
    public static V3 HipTop(V2 p)
    {
        double z = p.x, u = p.y / 0.1, xa = CrestX(z), ya = CrestY(z), k = Sm(-1.04, -0.90, z), xb = lX(z), yb = lY(z); if (k > 0) { double zz = Max(z, -0.99); xb = xb * (1 - k) + 0.836 * k; yb = yb * (1 - k) + 0.930 * k; if (z > -1.04 && false) xb = zz; } double e = 1.7 - 0.7 * k; return new V3(xa + (xb - xa) * u, ya - (ya - yb) * Pow(Cl(u, 0, 2), e), z);
    }

    // ------------------------------------------------------------------ nose
    static readonly Func<double, double> noseU = C(0, 2.568, 0.085, 2.515, 0.195, 2.452, 0.29, 2.414, 0.345, 2.405, 0.40, 2.412), noseL = C(0, 2.612, 0.06, 2.572, 0.15, 2.522, 0.294, 2.450, 0.365, 2.418, 0.42, 2.418), brow = C(0.42, 2.436, 0.475, 2.443, 0.621, 2.452, 0.792, 2.473), grZ = C(0, 2.616, 0.06, 2.570, 0.165, 2.504, 0.293, 2.449, 0.388, 2.426, 0.43, 2.424), lipZ = C(0, 2.624, 0.05, 2.612, 0.103, 2.591, 0.19, 2.546, 0.277, 2.502, 0.354, 2.471, 0.414, 2.462, 0.516, 2.468, 0.622, 2.480, 0.731, 2.497, 0.80, 2.508);
    public static double HoodFront(double x) { x = Abs(x); return x < 0.36 ? noseU(x) : x > 0.44 ? brow(x) - 0.010 : noseU(0.36) + (brow(0.44) - 0.010 - noseU(0.36)) * Sm(0.36, 0.44, x); }
    static void HoodLid(Mesh3 m)
    {
        var o = new List<V2>(); double[] xs = { 0, 0.03, 0.085, 0.14, 0.195, 0.24, 0.29, 0.33, 0.36, 0.38, 0.40, 0.42, 0.44, 0.475, 0.55, 0.62, 0.70, 0.768 }; foreach (double x in xs) o.Add(new V2(x, HoodFront(x))); foreach (double z in new[] { 2.42, 2.3, 2.13, 1.9, 1.55, 1.2, 0.88, 0.70, 0.64 }) o.Add(new V2(gX(z) - 0.0035, z)); foreach (double[] a in new[] { new[] { 0.80, 0.640 }, new[] { 0.6, 0.700 }, new[] { 0.3, 0.768 }, new[] { 0.0, 0.790 } }) o.Add(new V2(a[0], a[1]));
        var e = new List<V2>(); var f = new List<V2>(); for (int i = 0; i <= 18; i++) { double z = 0.62 + (2.43 - 0.62) * i / 18; e.Add(new V2(eX(z), z)); f.Add(new V2(vX(z), z)); }
        m.Skin("hood", o, null, new List<List<V2>> { e, f }, Hood, -1, Mat.Paint, 0.085, 0.115, 0.02, true);
        // nose and brow, in one piece from the middle to the fender
        var S = new List<V3[]>(); foreach (double x in new[] { 0, 0.03, 0.085, 0.14, 0.195, 0.24, 0.29, 0.335, 0.365, 0.385, 0.405, 0.425, 0.45, 0.50, 0.56, 0.62, 0.69, 0.74, 0.768 })
        {
            double z = HoodFront(x), y = HoodY(x, z), k = Sm(0.355, 0.44, x), zl = noseL(Min(x, 0.42)) * (1 - k) + brow(Max(x, 0.42)) * k; double y1 = y - 0.010, y2 = 0.752 * (1 - k) + 0.745 * k, y3 = 0.738 * (1 - k) + 0.7305 * k; double zm = (z + 0.006) * (1 - k) + (zl - 0.001) * k;
            S.Add(new[] { new V3(x, y, z), new V3(x, y1 - 0.004 * k, z + 0.005 + 0.004 * k), new V3(x, y1 * 0.5 + y2 * 0.5, (z + zl) * 0.5 - 0.006 * (1 - k) + 0.006 * k), new V3(x, y2, zl + 0.001), new V3(x, y3, zl - 0.002), new V3(x, y3 - 0.002, zl - 0.06) });
        }
        m.Loft(S, new[] { false, true, false, true, true, false }, Fine ? 3 : 1, Fine ? 4 : 2, -1, Mat.Paint); m.Mirror(0, 0);
    }

    // ------------------------------------------------------------------ front: grille, lights, bumper
    static V3 GrAt(double x, double y, double back) { double d = 1e-3, s = (grZ(x + d) - grZ(Max(0, x - d))) / (x < d ? d + x : 2 * d); V3 n = new V3(-s, 0, 1).Unit; double lean = (0.724 - y) * 0.03; return new V3(x, y, grZ(x) + lean) - n * back; }
    static void Front(Mesh3 m)
    {
        int nu = Fine ? 3 : 1; double[] gx = { 0, 0.03, 0.08, 0.15, 0.22, 0.30, 0.36, 0.413 };
        // chrome frame: top, outer side, bottom
        Action<double, double, double[], double> bar = (y0, y1, xs, deep) => { var S = new List<V3[]>(); foreach (double x in xs) S.Add(new[] { GrAt(x, y1, deep), GrAt(x, y1 - 0.0015, 0.002), GrAt(x, y1 - 0.004, 0), GrAt(x, y0 + 0.004, 0), GrAt(x, y0 + 0.0015, 0.002), GrAt(x, y0, deep) }); m.Loft(S, new[] { false, true, true, true, true, false }, nu, 1, -1, Mat.Chrome); };
        bar(0.706, 0.735, gx, 0.045); bar(0.545, 0.560, gx, 0.045);
        { var S = new List<V3[]>(); foreach (double y in new[] { 0.548, 0.64, 0.733 }) { V3 a = GrAt(0.382, y, 0.045), b = GrAt(0.383, y, 0), c = GrAt(0.413, y, 0), d = GrAt(0.415, y, 0.003), e = new V3(0.418, y, 2.355); S.Add(new[] { a, b, c, d, e }); } m.Loft(S, new[] { false, true, true, true, false }, 1, 1, -1, Mat.Chrome, false); }
        foreach (double y in new[] { 0.5925, 0.6315, 0.6710 }) bar(y - 0.0045, y + 0.0045, new[] { 0, 0.03, 0.08, 0.15, 0.22, 0.30, 0.385 }, 0.030);
        // what is behind the bars: a dark net of thin upright blades
        m.Skin("grille", Mesh3.Pts(0, 0.55, 0.39, 0.55, 0.39, 0.715, 0, 0.715), null, null, p => GrAt(p.x, p.y, 0.022), 1, Mat.Dark, 0.05, 0.2, 0, false, -1, 1.6);
        if (Fine) for (int i = 0; i < 21; i++) { double x = 0.0095 + i * 0.0182; V3 a = GrAt(x, 0.55, 0.004), b = GrAt(x, 0.715, 0.004), c = GrAt(x, 0.55, 0.024), d = GrAt(x, 0.715, 0.024); V3 w = new V3(0.0012, 0, 0.0006); m.FlatTo(a - w, b - w, b + w, a + w, Mat.Chrome, new V3(0, 0, 1)); m.FlatTo(a + w, b + w, d + w, c + w, Mat.Chrome, new V3(1, 0, 0)); m.FlatTo(c - w, d - w, b - w, a - w, Mat.Chrome, new V3(-1, 0, 0)); }
        // box of the headlights
        double zb = 2.362; { var S = new List<V3[]>(); foreach (double x in new[] { 0.418, 0.60, 0.80 }) S.Add(new[] { new V3(x, 0.735, 2.44), new V3(x, 0.727, zb), new V3(x, 0.547, zb), new V3(x, 0.556, 2.46) }); m.Loft(S, new[] { false, true, true, false }, 1, 1, -1, Mat.Dark, false); }
        { var S = new List<V3[]>(); foreach (double y in new[] { 0.54, 0.66, 0.79 }) S.Add(new[] { new V3(0.783, y, zb - 0.01), new V3(0.792, y, 2.40), new V3(0.8145, y, 2.474) }); m.Loft(S, new[] { false, true, false }, 1, 1, -1, Mat.Paint, false); }
        var rim = Mesh3.Round(Mesh3.Pts(0.441, 0.5535, 0.7735, 0.5535, 0.7735, 0.7145, 0.441, 0.7145), Fine ? 5 : 2, 0.026); int hs = Fine ? 40 : 18; var hA = Mesh3.Circle(0.5325, 0.634, 0.0755, hs); var hB = Mesh3.Circle(0.6905, 0.634, 0.0755, hs);
        m.Skin("bezel", rim, new List<List<V2>> { hA, hB }, null, p => { double q = Max(Abs(p.x - 0.60733) / 0.166, Abs(p.y - 0.634) / 0.0805); return new V3(p.x, p.y, 2.386 + 0.010 * Pow(Cl(q), 6)); }, 1, Mat.Chrome, 0.03, 0.03, 0.02, true, -1, 1.5);
        foreach (double cx in new[] { 0.5325, 0.6905 }) { V3 c = new V3(cx, 0.634, 2.374); m.Lathe(c, new V3(0, 0, 1), hs, Mat.Black, 0.016, 0.0785, 0.017, 0.0745, 0.006, 0.0715); m.Lathe(c, new V3(0, 0, 1), hs, Mat.Lamp, 0.004, 0.0720, 0.012, 0.0660, 0.020, 0.050, 0.026, 0.028, 0.028, 0.0001); }
        // corner lamp
        double[][] lp = { new[] { 0.8155, 2.476 }, new[] { 0.828, 2.499 }, new[] { 0.850, 2.526 }, new[] { 0.878, 2.541 }, new[] { 0.903, 2.533 }, new[] { 0.920, 2.503 }, new[] { 0.9285, 2.468 }, new[] { 0.9315, 2.440 } };
        Func<double, double> lt = C(2.44, 0.774, 2.476, 0.780, 2.51, 0.783, 2.541, 0.785); { var S = new List<V3[]>(); foreach (var q in lp) S.Add(new[] { new V3(q[0], 0.574, q[1]), new V3(q[0], 0.68, q[1]), new V3(q[0], lt(q[1]), q[1]) }); m.Loft(S, null, nu, 1, 1, Mat.Lens); }
        Func<V3, V3> outw = p => { double best = 9; int at = 0; for (int i = 0; i + 1 < lp.Length; i++) { double d = Cutter.Far(new V2(p.x, p.z), new V2(lp[i][0], lp[i][1]), new V2(lp[i + 1][0], lp[i + 1][1])); if (d < best) { best = d; at = i; } } return new V3(lp[at + 1][1] - lp[at][1], 0, -(lp[at + 1][0] - lp[at][0])).Unit * ((lp[at + 1][1] - lp[at][1]) * 0.5 - (lp[at + 1][0] - lp[at][0]) * 0.5 > 5 ? 1 : -1); };
        { var loop = new List<V3>(); foreach (var q in lp) loop.Add(new V3(q[0], 0.580, q[1])); for (int i = lp.Length - 1; i >= 0; i--) loop.Add(new V3(lp[i][0], lt(lp[i][1]) - 0.005, lp[i][1])); m.Trim(loop, i => outw(loop[i]), 0.013, 0.006, Mat.Chrome, true); }
        // top of the lamp, and the edge of the fender's tip over it
        { var S = new List<V3[]>(); foreach (var q in lp) { double y = lt(q[1]); V3 a = new V3(q[0], y - 0.003, q[1]), c = new V3(0.868, 0.7905, 2.462); S.Add(new[] { a, a + (c - a) * 0.10 + new V3(0, 0.005, 0), a + (c - a) * 0.75 + new V3(0, 0.004, 0) }); } m.Loft(S, new[] { false, true, false }, nu, 1, 1, Mat.Chrome); }
        { var S = new List<V3[]>(); for (int i = 0; i <= 8; i++) { double u = i / 8.0; V3 a = FendTop(new V2(2.515 - 0.090 * u, 0.097 * u)); S.Add(new[] { a, a + new V3(0, -0.005, 0.004 - 0.002 * u), a + new V3(0, -0.024 + 0.004 * u, 0.001) }); } V3 e = On(2.498, 0.787); S.Insert(0, new[] { On(2.507, 0.798), On(2.505, 0.795, 0.001), e }); m.Loft(S, new[] { false, true, false }, 1, 1, 1, Mat.Paint, false); }
        { V3 a = FendTop(new V2(2.425, 0.097)); m.FlatTo(a, new V3(a.x, 0.72, 2.43), new V3(0.815, 0.72, 2.474), FendTop(new V2(2.46, 0.06)) + new V3(0, -0.02, 0), Mat.Paint, new V3(-1, 0, 0.6)); }
        // bumper: the long blade
        var B = new List<V3[]>(); foreach (double x in new[] { 0, 0.03, 0.08, 0.14, 0.20, 0.27, 0.34, 0.40, 0.47, 0.55, 0.64, 0.72, 0.772 }) { double z = lipZ(x), up = 0.006 * Exp(-x * 5), zf = Min(z - 0.013, 2.541), dn = 0.027 * (1 - Sm(0.17, 0.30, x)); B.Add(new[] { new V3(x, 0.556 + up, z - 0.075), new V3(x, 0.563 + up, z - 0.016), new V3(x, 0.559 + up, z - 0.004), new V3(x, 0.548 + up, z), new V3(x, 0.536 + up, z - 0.004), new V3(x, 0.530 + up, z - 0.016), new V3(x, 0.508 + up, z - 0.019), new V3(x, 0.5035 + up, z - 0.027), new V3(x, 0.500 + up, z - 0.016), new V3(x, 0.46, Min(z - 0.011, 2.572)), new V3(x, 0.40, zf), new V3(x, 0.345 - dn * 0.5, zf - 0.013), new V3(x, 0.317 - dn, zf - 0.034), new V3(x, 0.312 - dn, zf - 0.13) }); }
        m.Loft(B, new[] { false, true, false, false, false, true, true, true, true, false, false, false, true, false }, nu, Fine ? 3 : 1, -1, Mat.Chrome, true, new[] { Mat.Chrome, Mat.Chrome, Mat.Chrome, Mat.Chrome, Mat.Chrome, Mat.Satin, Mat.Dark, Mat.Dark, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Dark });
        // low grille in it
        var lg = new List<V2>(); foreach (V2 p in Mesh3.Round(Mesh3.Pts(0, 0.459, 0.146, 0.459, 0.186, 0.4165, 0.372, 0.4165, 0.372, 0.500, 0, 0.504), Fine ? 5 : 2, 0, 0.02, 0.02, 0.028, 0.008, 0)) lg.Add(p); Func<V2, V3> low = p => { double z = lipZ(p.x) - 0.009; return new V3(p.x, p.y, z); }; m.Skin("grilleLow", lg, null, null, low, 1, Mat.Dark, 0.05, 0.05, 0, false, -1, 1.6);
        { var loop = new List<V3>(); for (int i = 1; i + 1 < lg.Count; i++) loop.Add(low(lg[i])); loop.Insert(0, low(new V2(0, 0.459))); loop.Add(low(new V2(0, 0.504))); m.Trim(Fill(loop, 0.05), i => new V3(0.35, 0, 0.94), 0.008, 0.006, Mat.Chrome); }
        if (Fine) { for (int i = 0; i < 20; i++) { double x = 0.0095 + i * 0.0182, y0 = x < 0.146 ? 0.462 : x < 0.186 ? 0.462 - (x - 0.146) * 1.06 : 0.419; V3 a = low(new V2(x, y0)) + new V3(0, 0, 0.003), b = low(new V2(x, 0.501)) + new V3(0, 0, 0.003); V3 w = new V3(0.0012, 0, 0.0006); m.FlatTo(a - w, b - w, b + w, a + w, Mat.Chrome, new V3(0, 0, 1)); } }
        { var p = new List<V3>(); foreach (double x in new[] { 0.150, 0.20, 0.26, 0.32, 0.370 }) p.Add(low(new V2(x, 0.4605))); m.Trim(p, i => new V3(0.35, 0, 0.94), 0.007, 0.006, Mat.Chrome); }
        // corner guard
        double[][] gp = { new[] { 0.768, 2.462 }, new[] { 0.783, 2.490 }, new[] { 0.812, 2.520 }, new[] { 0.850, 2.543 }, new[] { 0.888, 2.543 }, new[] { 0.916, 2.516 }, new[] { 0.934, 2.474 }, new[] { 0.9425, 2.444 }, new[] { 0.9430, 2.430 }, new[] { 0.930, 2.427 } }; var G = new List<V3[]>();
        foreach (var q in gp) { var l = new List<V3>(); foreach (double[] k in new[] { new[] { 0.566, 0.90 }, new[] { 0.562, 0.985 }, new[] { 0.536, 1.0 }, new[] { 0.531, 0.985 }, new[] { 0.49, 0.955 }, new[] { 0.43, 0.895 }, new[] { 0.368, 0.80 }, new[] { 0.325, 0.64 }, new[] { 0.312, 0.42 }, new[] { 0.311, 0.02 } }) { double cx = 0.80, cz = 2.385; l.Add(new V3(cx + (q[0] - cx) * (q[0] < cx ? 1 : 0.55 + 0.45 * k[1]), k[0], cz + (q[1] - cz) * k[1])); } G.Add(l.ToArray()); }
        m.Loft(G, new[] { false, true, true, true, false, false, false, false, false, false }, nu, Fine ? 3 : 1, -1, Mat.Satin, true, new[] { Mat.Chrome, Mat.Chrome, Mat.Chrome, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Satin });
    }
    static double FrontTop(double x, double z) { double u = Cl((CrestX(2.45) - x) / (CrestX(2.45) - gX(2.42))); return CrestY(Min(2.51, z)) - 0.004 - 0.016 * u * u; }

    // ------------------------------------------------------------------ back
    static readonly Func<double, double> rbZ = C(0, -2.952, 0.05, -2.944, 0.108, -2.926, 0.20, -2.908, 0.286, -2.896, 0.475, -2.880, 0.61, -2.873, 0.72, -2.875, 0.775, -2.884);
    /// <summary>Rear face of the trunk lid: (x, y).</summary>
    public static V3 LidFace(V2 p)
    {
        double x = Abs(p.x), y = p.y, zc = CreaseZ(x), yc = DeckY(x, zc), yl = 0.690, low = 0.592 - 0.02 * Sm(0.1, 0.4, x) + 0.022 * Sm(0.45, 0.78, x), z1 = -2.800 + 0.225 * Min(x, 0.28) + 0.06 * Max(0, x - 0.28), z0 = -2.922 + 0.21 * Min(x, 0.33) + 0.02 * Max(0, x - 0.33);
        double z; if (y >= yl) { double t = (yc - y) / (yc - yl); z = zc + (z1 - zc) * t; double rec = 0.016 * Sm(0, 0.18, t) * (1 - Sm(0.86, 1.0, t)) * (1 - Sm(0.700, 0.765, x + 0.03 * t)); z += rec; z -= 0.010 * Sm(0, 0.10, t) * (1 - t); } else { double t = (yl - y) / (yl - low); z = z1 + (z0 - z1) * (0.62 * t + 0.38 * t * t); }
        return new V3(p.x, y, z);
    }
    static double LidLow(double x) { x = Abs(x); return 0.592 - 0.02 * Sm(0.1, 0.4, x) + 0.022 * Sm(0.45, 0.78, x); }
    static void Lid(Mesh3 m)
    {
        var o = new List<V2>(); foreach (double x in new[] { 0, 0.1, 0.25, 0.45, 0.62, 0.72, 0.785 }) o.Add(new V2(x, CreaseZ(x))); foreach (double z in new[] { -2.60, -2.40, -2.2, -2.0, -1.85, -1.72 }) o.Add(new V2(lX(z) - 0.004, z)); foreach (double[] a in new[] { new[] { 0.77, -1.655 }, new[] { 0.66, -1.80 }, new[] { 0.555, -1.905 }, new[] { 0.40, -1.955 }, new[] { 0.25, -1.998 }, new[] { 0.12, -2.045 }, new[] { 0.0, -2.080 } }) o.Add(new V2(a[0], a[1]));
        m.Skin("deckLid", o, null, null, Deck, -1, Mat.Paint, 0.11, 0.11, 0.02); o = new List<V2>(); foreach (double x in new[] { 0, 0.1, 0.25, 0.45, 0.62, 0.72, 0.786 }) o.Add(new V2(x, DeckY(x, CreaseZ(x)))); o.Add(new V2(0.791, 0.70)); foreach (double x in new[] { 0.794, 0.72, 0.6, 0.45, 0.3, 0.2, 0.1, 0 }) o.Add(new V2(x, LidLow(x)));
        m.Skin("lidFace", o, null, new List<List<V2>> { Mesh3.Pts(0, 0.690, 0.79, 0.690), Mesh3.Pts(0, 0.709, 0.79, 0.712), Mesh3.Pts(0, 0.800, 0.79, 0.806), Mesh3.Pts(0.70, 0.70, 0.70, 0.82), Mesh3.Pts(0.765, 0.70, 0.765, 0.82) }, LidFace, -1, Mat.Paint, 0.07, 0.022, 0.02);
        // lamp of the plate, in a frame in the middle
        { V3 c = LidFace(new V2(0, 0.612)); double z = LidFace(new V2(0.05, 0.60)).z - 0.004; var S = new List<V3[]>(); foreach (double x in new[] { 0, 0.074, 0.080 }) S.Add(new[] { new V3(x, 0.652, LidFace(new V2(x, 0.652)).z - 0.001), new V3(x, 0.646, z + 0.020), new V3(x, 0.638, z), new V3(x, 0.634, z), new V3(x, 0.608, z - 0.004), new V3(x, 0.600, z - 0.004), new V3(x, 0.597, z + 0.03) }); m.Loft(S, new[] { false, true, true, true, true, true, false }, 1, 1, 1, Mat.Paint, false, new[] { Mat.Paint, Mat.Paint, Mat.Chrome, Mat.Lens, Mat.Chrome, Mat.Chrome }); }
        m.Mirror(0, 0);
    }
    static void Rear(Mesh3 m)
    {
        int nu = Fine ? 3 : 1;
        // fixed part of the deck, between the glass and the lid
        var o = new List<V2>(); foreach (double[] a in new[] { new[] { 0.0, -2.074 }, new[] { 0.12, -2.039 }, new[] { 0.25, -1.992 }, new[] { 0.40, -1.949 }, new[] { 0.553, -1.899 }, new[] { 0.656, -1.795 }, new[] { 0.767, -1.648 } }) o.Add(new V2(a[0], a[1])); o.Add(new V2(lX(-1.70) - 0.001, -1.705)); o.Add(new V2(lX(-1.55) - 0.001, -1.55)); foreach (double[] a in new[] { new[] { 0.79, -1.55 }, new[] { 0.74, -1.62 }, new[] { 0.66, -1.72 }, new[] { 0.5, -1.80 }, new[] { 0.3, -1.862 }, new[] { 0.0, -1.900 } }) o.Add(new V2(a[0], a[1])); m.Skin("deckFixed", o, null, null, Deck, -1, Mat.Paint, 0.11, 0.09, 0.02);
        // tail lamp: a slim red blade in a chrome frame
        V3 ot = new V3(0.898, 0.848, -2.793), it = new V3(0.868, 0.847, -2.793), ob = new V3(0.905, 0.630, -2.961), ib = new V3(0.856, 0.622, -2.930), back = new V3(0.05, -0.55, -0.83).Unit; { var S = new List<V3[]>(); for (int i = 0; i <= 4; i++) { double k = i / 4.0; V3 a = it + (ib - it) * k, b = ot + (ob - ot) * k; double p = 0.012 * (i == 0 || i == 4 ? 0.3 : 1); S.Add(new[] { a, a + (b - a) * 0.30 + new V3(0.2, 0.35, -0.9).Unit * p, a + (b - a) * 0.75 + new V3(0.2, 0.35, -0.9).Unit * p, b }); } m.Loft(S, new[] { false, true, true, false }, 2, 1, -1, Mat.Red, false); }
        { var loop = new List<V3> { it, it + (ib - it) * 0.33, it + (ib - it) * 0.66, ib, ob, ob + (ot - ob) * 0.33, ob + (ot - ob) * 0.66, ot }; m.Trim(loop, i => new V3(0.25, 0.35, -0.9).Unit, 0.011, 0.006, Mat.Chrome, true); }
        // painted wedge under the lamp
        { var S = new List<V3[]>(); foreach (double[] q in new[] { new[] { 0.797, 0.600, -2.862, 0.03 }, new[] { 0.853, 0.622, -2.926, 0.03 }, new[] { 0.905, 0.630, -2.961, 0.02 }, new[] { 0.9165, 0.628, -2.955, 0.0 } }) S.Add(new[] { new V3(q[0], q[1], q[2]), new V3(q[0], q[1] - 0.03, q[2] + 0.004), new V3(q[0], q[1] - 0.09, q[2] + 0.012) }); m.Loft(S, null, 1, 1, 1, Mat.Dark, false); }
        // bumper
        var B = new List<V3[]>(); double[] ys = { 0.600, 0.606, 0.600, 0.586, 0.560, 0.549, 0.541, 0.485, 0.435, 0.412, 0.408 }, dz = { 0.075, 0.020, 0.006, 0.0, 0.001, 0.014, 0.009, 0.012, 0.028, 0.052, 0.15 };
        foreach (double x in new[] { 0, 0.05, 0.12, 0.20, 0.30, 0.42, 0.55, 0.66, 0.735, 0.772 }) { double z = rbZ(x), dn = 0.012 * Sm(0.1, 0.4, x); var l = new V3[11]; for (int j = 0; j < 11; j++) l[j] = new V3(x, ys[j] - (j < 6 ? dn * 0.6 : 0) + (j > 7 ? 0.006 * Sm(0.05, 0.4, x) : 0), z + dz[j]); B.Add(l); }
        Action<double[], double, double> tip = (y, x, z) => { var l = new V3[11]; double[] d2 = { 0.09, 0.028, 0.010, 0.0, 0.0, 0.008, 0.006, 0.010, 0.030, 0.050, 0.12 }; for (int j = 0; j < 11; j++) l[j] = new V3(x - (j > 6 ? (j - 6) * 0.006 : 0), y[j], z + d2[j]); B.Add(l); };
        tip(new[] { 0.594, 0.599, 0.594, 0.580, 0.556, 0.546, 0.538, 0.475, 0.415, 0.394, 0.392 }, 0.812, -2.908); tip(new[] { 0.588, 0.592, 0.587, 0.573, 0.548, 0.539, 0.532, 0.470, 0.412, 0.391, 0.390 }, 0.850, -2.950); tip(new[] { 0.577, 0.580, 0.576, 0.566, 0.548, 0.541, 0.535, 0.488, 0.443, 0.425, 0.424 }, 0.878, -2.985); tip(new[] { 0.568, 0.570, 0.568, 0.562, 0.552, 0.548, 0.544, 0.520, 0.496, 0.486, 0.485 }, 0.893, -3.002);
        m.Loft(B, new[] { false, true, false, false, true, true, true, false, false, true, false }, nu, Fine ? 3 : 1, 1, Mat.Chrome, true, new[] { Mat.Chrome, Mat.Chrome, Mat.Chrome, Mat.Chrome, Mat.Dark, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Satin, Mat.Dark });
        // back-up lamp and the plate
        { var S = new List<V3[]>(); foreach (double x in new[] { 0.374, 0.380, 0.49, 0.600, 0.606 }) { double z = rbZ(x) + 0.003; S.Add(new[] { new V3(x, 0.532, z + 0.012), new V3(x, 0.530, z), new V3(x, 0.524, z), new V3(x, 0.492, z), new V3(x, 0.486, z), new V3(x, 0.484, z + 0.012) }); } m.Loft(S, new[] { false, true, true, true, true, false }, 1, 1, 1, Mat.Chrome, false, new[] { Mat.Chrome, Mat.Chrome, Mat.Lens, Mat.Chrome, Mat.Chrome }); }
        { var S = new List<V3[]>(); foreach (double[] q in new[] { new[] { 0.392, -2.86 }, new[] { 0.398, -2.945 }, new[] { 0.47, -2.957 }, new[] { 0.548, -2.968 }, new[] { 0.552, -2.93 } }) S.Add(new[] { new V3(0.156, q[0], q[1]), new V3(0.168, q[0] + 0.002, q[1] + 0.006), new V3(0.245, q[0] + 0.010, q[1] * 0.45 + (rbZ(0.245) + 0.012) * 0.55), new V3(0.36, q[0] + 0.022, rbZ(0.36) + 0.014) }); m.Loft(S, new[] { false, false, false, false }, 2, Fine ? 3 : 1, 1, Mat.Satin, false);
          // behind the plate: a frame around a hollow with the fuel cap in it
          Func<double, double> zq = y => y < 0.47 ? -2.945 - (y - 0.398) / 0.072 * 0.012 : -2.957 - (y - 0.47) / 0.078 * 0.011; Action<double, double, double, double> face = (x0, x1, y0, y1) => m.FlatTo(new V3(x0, y0, zq(y0)), new V3(x1, y0, zq(y0)), new V3(x1, y1, zq(y1)), new V3(x0, y1, zq(y1)), Mat.Satin, new V3(0, 0, -1)); V3 dn = new V3(0, -1, 0), upw = new V3(0, 1, 0);
          face(0, 0.156, 0.398, 0.418); face(0.088, 0.156, 0.418, 0.470); face(0.088, 0.156, 0.470, 0.522); face(0, 0.156, 0.522, 0.548); m.FlatTo(new V3(0, 0.392, -2.86), new V3(0.156, 0.392, -2.86), new V3(0.156, 0.398, -2.945), new V3(0, 0.398, -2.945), Mat.Satin, dn); m.FlatTo(new V3(0, 0.548, -2.968), new V3(0.156, 0.548, -2.968), new V3(0.156, 0.552, -2.93), new V3(0, 0.552, -2.93), Mat.Satin, upw);
          const double zi = -2.872; m.FlatTo(new V3(0.088, 0.418, zq(0.418)), new V3(0.088, 0.522, zq(0.522)), new V3(0.088, 0.522, zi), new V3(0.088, 0.418, zi), Mat.Dark, new V3(-1, 0, 0)); m.FlatTo(new V3(0, 0.522, zq(0.522)), new V3(0.088, 0.522, zq(0.522)), new V3(0.088, 0.522, zi), new V3(0, 0.522, zi), Mat.Dark, dn); m.FlatTo(new V3(0, 0.418, zq(0.418)), new V3(0.088, 0.418, zq(0.418)), new V3(0.088, 0.418, zi), new V3(0, 0.418, zi), Mat.Dark, upw); m.FlatTo(new V3(0, 0.418, zi), new V3(0.088, 0.418, zi), new V3(0.088, 0.522, zi), new V3(0, 0.522, zi), Mat.Dark, new V3(0, 0, -1)); }
        
        // the band that goes from the tip of the bumper down along the fender to the wheel
        double[][] q8 = { new[] { -3.002, 0.568, 0.486, 0.893 }, new[] { -2.968, 0.552, 0.474, 0 }, new[] { -2.93, 0.518, 0.448, 0 }, new[] { -2.878, 0.470, 0.420, 0 }, new[] { -2.82, 0.426, 0.382, 0 }, new[] { -2.765, 0.398, 0.355, 0 }, new[] { -2.70, 0.377, 0.340, 0 }, new[] { -2.62, 0.368, 0.326, 0 }, new[] { -2.426, 0.359, 0.298, 0 }, new[] { -2.202, 0.341, 0.279, 0 }, new[] { -2.004, 0.321, 0.262, 0 } }; var Q = new List<V3[]>(); foreach (var q in q8) { if (q[3] > 0) { Q.Add(new[] { new V3(0.880, q[1], q[0] + 0.004), new V3(0.893, q[1] - 0.004, q[0]), new V3(0.893, q[2] + 0.008, q[0]), new V3(0.880, q[2], q[0] + 0.006) }); continue; } double k = Cl((-2.62 - q[0]) / 0.3); V3 a = On(q[0], q[1]), b = On(q[0], q[1] - 0.004, 0.012), c = On(q[0], q[2] + 0.008, 0.012), d = On(q[0], q[2], -0.01); Q.Add(new[] { a, b, c, d }); } m.Loft(Q, new[] { false, true, true, false }, nu, 1, 1, Mat.Satin, true, new[] { Mat.Chrome, Mat.Satin, Mat.Satin });
    }

    // ------------------------------------------------------------------ roof, pillars and the frames of the glass
    static double Yb(double z) { return re(z) - 0.030 - 0.030 * Sm(-0.80, -1.0, z); }
    static void Cabin(Mesh3 m)
    {
        int nu = Fine ? 3 : 1, nr = Fine ? 6 : 3; Func<double, double> ed = z => RoofEdgeX(z);
        var o = new List<V2>(); foreach (double x in new[] { 0.0, 0.15, 0.3, 0.45, 0.60 }) o.Add(new V2(x, x < 0.59 ? wtZ(x) - 0.028 : 0.115)); foreach (double z in new[] { 0.0, -0.2, -0.4, -0.6, -0.8, -1.0, -1.15 }) o.Add(new V2(ed(z) - 0.045, z)); foreach (double[] a in new[] { new[] { 0.555, -1.235 }, new[] { 0.45, -1.300 }, new[] { 0.25, -1.375 }, new[] { 0.0, -1.402 } }) o.Add(new V2(a[0], a[1])); m.Skin("roof", o, null, null, Roof, -1, Mat.Paint, 0.12, 0.14, 0);
        // rounded edge of the roof: from the roof to the top of the window frame, and on into the rear pillar
        var S = new List<V3[]>(); foreach (double z in new[] { 0.115, 0.05, -0.05, -0.2, -0.4, -0.6, -0.75, -0.86, -0.95, -1.05, -1.15 }) { V3 a = Roof(new V2(ed(z) - 0.045, z)), a2 = Roof(new V2(ed(z) - 0.090, z)); double yb = Yb(z); V3 b = Sail(new V2(z, yb)), t = (a - a2).Unit, bd = (Sail(new V2(z, yb + 0.01)) - b).Unit; double l = (a - b).Len * 0.42; var row = new V3[nr + 1]; for (int k = 0; k <= nr; k++) { double u = k / (double)nr, v = 1 - u; row[k] = a * (v * v * v) + (a + t * l) * (3 * v * v * u) + (b + bd * l) * (3 * v * u * u) + b * (u * u * u); } S.Add(row); } m.Loft(S, null, Fine ? 2 : 1, 1, -1, Mat.Paint);
        // rear pillar
        var pil = new List<V2>(); foreach (double[] a in new[] { new[] { -0.868, 1.15 }, new[] { -0.868, 0.955 }, new[] { -0.868, 0.932 }, new[] { -1.00, 0.952 }, new[] { -1.10, 0.950 }, new[] { -1.3, 0.947 }, new[] { -1.5, 0.947 }, new[] { -1.70, 0.947 }, new[] { -1.695, 0.985 }, new[] { -1.659, 1.030 }, new[] { -1.55, 1.105 }, new[] { -1.44, 1.180 }, new[] { -1.332, 1.247 }, new[] { -1.241, (Yb(-1.15) + 1.247) / 2 } }) pil.Add(new V2(a[0], a[1])); double y0 = re(-1.15) - 0.060; pil.Add(new V2(-1.15, y0)); foreach (double z in new[] { -1.05, -0.95, -0.90, -0.868 }) pil.Add(new V2(z, Yb(z))); m.Skin("pillar", pil, null, null, Sail, -1, Mat.Paint, 0.10, 0.08, 0);
        // corner between the roof, the pillar and the rear glass
        { V3 a = Roof(new V2(ed(-1.15) - 0.045, -1.15)), b = Sail(new V2(-1.15, y0)), c = Sail(new V2(-1.22, 1.250)), d = Sail(new V2(-1.332, 1.247)), e = Roof(new V2(0.555, -1.235)); var last = S[S.Count - 1]; V3 z1 = (d + e) * 0.5 + new V3(0.010, 0.010, 0); int n = last.Length; for (int k = 0; k + 1 < n; k++) { V3 nn = V3.Cross(last[k + 1] - last[k], e - last[k]).Unit; if (nn.y < 0 && nn.x < 0) nn = nn * -1; } var rows = new List<V3[]> { last }; var r1 = new V3[n]; var r2 = new V3[n]; for (int k = 0; k < n; k++) { double u = k / (double)(n - 1), v = 1 - u; V3 en = e * (v * v) + z1 * (2 * u * v) + d * (u * u); r2[k] = en; r1[k] = (last[k] + en) * 0.5 + new V3(0.010, 0.010, 0) * (4 * u * v * 0.6); } rows.Add(r1); rows.Add(r2); m.Loft(rows, null, 2, 1, -1, Mat.Paint); }
        // surround of the rear glass
        { var R = new List<V3[]>(); double[][] v = { new[] { 0.0, 1.0 }, new[] { 0.3, 1.0 }, new[] { 0.6, 1.0 }, new[] { 0.90, 1.0 }, new[] { 1.0, 1.0 }, new[] { 1.0, 0.8 }, new[] { 1.0, 0.5 }, new[] { 1.0, 0.2 }, new[] { 1.0, 0.0 }, new[] { 0.8, 0.0 }, new[] { 0.5, 0.0 }, new[] { 0.25, 0.0 }, new[] { 0.0, 0.0 } }; V3[] ot = { Roof(new V2(0, -1.402)), Roof(new V2(0.20, -1.383)), Roof(new V2(0.38, -1.330)), Roof(new V2(0.555, -1.235)), Sail(new V2(-1.332, 1.247)), Sail(new V2(-1.40, 1.206)), Sail(new V2(-1.50, 1.139)), Sail(new V2(-1.60, 1.071)), new V3(0.771, 1.030, -1.659), new V3(0.665, 1.012, -1.716), new V3(0.46, 1.000, -1.80), new V3(0.24, 0.994, -1.860), new V3(0, 0.990, -1.885) };
  // between the roof and the pillar it follows the edge of the corner piece, which is round
  { V3 e = ot[3], d = ot[4], z1 = (d + e) * 0.5 + new V3(0.010, 0.010, 0); var lv = new List<double[]>(v); var lo = new List<V3>(ot); for (int k = 1; k < nr; k++) { double u = k / (double)nr, w = 1 - u; lv.Insert(3 + k, new[] { 0.90 + 0.10 * u, 1.0 }); lo.Insert(3 + k, e * (w * w) + z1 * (2 * u * w) + d * (u * u)); } v = lv.ToArray(); ot = lo.ToArray(); }
  for (int i = 0; i < v.Length; i++) { V3 g = Back(v[i][0], v[i][1]); V3 p = ot[i]; R.Add(new[] { p, p + (g - p) * 0.55 + new V3(0, 0.004, -0.003), g + new V3(0, 0.004, -0.006), g }); } m.Loft(R, new[] { false, false, true, false }, nu, Fine ? 2 : 1, 1, Mat.Paint, false, new[] { Mat.Paint, Mat.Paint, Mat.Chrome }); }
        // step from the rear glass down to the deck
        { var R = new List<V3[]>(); V3[] a = { new V3(0.771, 1.030, -1.659), new V3(0.665, 1.012, -1.716), new V3(0.46, 1.000, -1.80), new V3(0.24, 0.994, -1.860), new V3(0, 0.990, -1.885) }; double[][] b = { new[] { 0.8235, -1.700 }, new[] { 0.70, -1.755 }, new[] { 0.48, -1.83 }, new[] { 0.25, -1.888 }, new[] { 0.0, -1.910 } }; for (int i = 0; i < a.Length; i++) { V3 d = Deck(new V2(b[i][0], b[i][1])); R.Add(new[] { a[i], (a[i] + d) * 0.5 + new V3(0, -0.012, 0.004), d }); } m.Loft(R, null, nu, Fine ? 3 : 2, -1, Mat.Paint); }
        // windshield pillar: chrome on both sides of a painted strip
        { var R = new List<V3[]>(); for (int i = 0; i <= 6; i++) { double t = i / 6.0; V3 g = Shield(1, t), w = new V3(GlassX(0.934 + 0.355 * t), 0.934 + 0.355 * t, 0.491 - 0.410 * t); V3 mid = (g + w) * 0.5 + new V3(0.010, 0.006, 0.010); R.Add(new[] { g + new V3(-0.010, 0.002, 0.004), g + new V3(0.004, 0.008, 0.012), mid + new V3(-0.004, 0.002, 0.012), mid + new V3(0.004, 0, -0.012), w + new V3(0.006, 0.002, 0.006), w }); } m.Loft(R, new[] { false, true, true, true, true, false }, nu, 1, -1, Mat.Chrome, true, new[] { Mat.Chrome, Mat.Chrome, Mat.Paint, Mat.Chrome, Mat.Chrome }); }
        // frame over the windshield
        { var R = new List<V3[]>(); for (int i = 0; i <= 8; i++) { double x = i / 8.0; V3 g = Shield(x, 1); double rx = g.x * 0.965, rz = wtZ(Min(0.634, g.x)) - 0.030; V3 r = i == 8 ? S[0][0] : Roof(new V2(rx, rz)); R.Add(new[] { r, g + new V3(0, 0.0075, -0.010), g + new V3(0, 0.004, 0.004), g + new V3(0, -0.012, 0.012) }); } m.Loft(R, new[] { false, true, true, false }, nu, 1, -1, Mat.Chrome, true, new[] { Mat.Paint, Mat.Chrome, Mat.Chrome }); }
        // nothing of the cabin may show through the corner between hood, fender, door and windshield
        { var K = new List<V3[]>(); double yt = Min(HoodY(0.80, 0.66), CrestY(0.62)) - 0.018; foreach (double x in new[] { 0.70, 0.78, 0.82, 0.846 }) K.Add(new[] { new V3(x, yt, 0.74), new V3(x, yt, 0.545), new V3(Min(x, 0.830), x < 0.79 ? 0.895 : 0.938, 0.522), new V3(Min(x, 0.830), wbY(Min(0.821, x)) + 0.001, wbZ(Min(0.821, x)) + 0.002) }); m.Loft(K, new[] { false, true, true, false }, 1, 1, 1, Mat.Dark, false); }
        // cowl: dark hollow before the windshield
        { var R = new List<V3[]>(); for (int i = 0; i <= 8; i++) { double u = i / 8.0; V3 g = Shield(u, 0); double hx = 0.88 * u, hz = u < 0.35 ? 0.79 - 0.07 * u : 0.7655 - (u - 0.35) * 0.21; hz -= 0.03; V3 h = new V3(hx, HoodY(hx, Max(0.62, hz)) - 0.055, hz); R.Add(new[] { g + new V3(0, 0.012, -0.004), g + new V3(0, 0.004, 0.010), g + new V3(0, -0.030, 0.020), h, h + new V3(0, -0.02, 0.10) }); } m.Loft(R, new[] { false, true, true, true, false }, nu, 1, -1, Mat.Black, true, new[] { Mat.Chrome, Mat.Chrome, Mat.Black, Mat.Black }); }
    }

    // ------------------------------------------------------------------ door
    static void Door(Mesh3 m)
    {
        var o = new List<V2>(); foreach (double y in new[] { 0.212, 0.29, 0.40, 0.545, 0.68, 0.80, 0.87 }) o.Add(SideAt(0.573, y)); o.Add(new V2(0.573, Top)); o.Add(new V2(gapR(0.926) + 0.0025, Top)); foreach (double y in new[] { 0.905, 0.88, 0.85, 0.80, 0.70, 0.545, 0.40, 0.29, 0.212 }) o.Add(SideAt(gapR(y) + 0.0025, y));
        m.Skin("door", o, null, new List<List<V2>> { Mesh3.Pts(0.574, Crease, -0.765, Crease) }, Side, -1, Mat.Paint, 0.11, 0.075, 0.02);
        // chrome along the lower edge of the glass
        { var S = new List<V3[]>(); foreach (double z in new[] { 0.566, 0.49, 0.2, -0.1, -0.4, -0.699 }) S.Add(new[] { new V3(0.836, 0.921, z), new V3(0.843, 0.930, z), new V3(0.838, 0.940, z), new V3(0.822, 0.938, z), new V3(0.820, 0.915, z) }); m.Loft(S, new[] { false, true, true, true, false }, 1, 1, 1, Mat.Chrome, false); }
        // divider at the end of the door glass
        { var S = new List<V3[]>(); foreach (double t in new[] { -0.04, 0.5, 1.0 }) { double y = 0.936 + 0.336 * t, z = -0.706 - 0.020 * t, x = GlassX(y); S.Add(new[] { new V3(x - 0.004, y, z + 0.009), new V3(x + 0.007, y, z + 0.007), new V3(x + 0.007, y, z - 0.007), new V3(x - 0.004, y, z - 0.009), new V3(x - 0.004, y, z + 0.009) }); } m.Loft(S, new[] { true, true, true, true, true }, 1, 1, -1, Mat.Chrome, false); }
        // handle
        { V3 a = On(-0.537, 0.843, 0.018), b = On(-0.704, 0.836, 0.020); var S = new List<V3[]>(); for (int i = 0; i <= 6; i++) { double t = i / 6.0; V3 c = a + (b - a) * t; double h = 0.006 + 0.005 * Sm(0.6, 0.85, t), d = 0.006 + 0.004 * Sin(PI * t); S.Add(new[] { c + new V3(-0.016, -h, 0), c + new V3(d, -h * 0.8, 0), c + new V3(d + 0.002, h * 0.5, 0), c + new V3(d - 0.004, h, 0), c + new V3(-0.012, h, 0) }); } m.Loft(S, new[] { false, true, false, true, false }, 2, 1, 1, Mat.Chrome); var cup = Mesh3.Round(Mesh3.Pts(-0.548, 0.822, -0.690, 0.818, -0.690, 0.848, -0.548, 0.852), 3, 0.012).ConvertAll(q => SideAt(q.x, q.y)); m.Skin("cup", cup, null, null, p => { V3 q = Side(p); return q + Mesh3.Normal(Side, p, -1) * 0.0012; }, -1, Mat.Black, 0.06, 0.03, 0, false); V3 lk = On(-0.673, 0.779, 0); m.Lathe(lk, SideN(lk), Fine ? 18 : 10, Mat.Chrome, 0.0, 0.0145, 0.004, 0.014, 0.0055, 0.011, 0.0045, 0.0001); }
        // sill trim
        Sill(m, 0.5715, -0.7485);
    }
    static void Sill(Mesh3 m, double z0, double z1) { var S = new List<V3[]>(); int n = Max(1, (int)Round(Abs(z1 - z0) / 0.25)); for (int i = 0; i <= n; i++) { double z = z0 + (z1 - z0) * i / n; S.Add(new[] { On(z, 0.3065), On(z, 0.304, 0.007), On(z, 0.290, 0.010), On(z, 0.286, 0.004), On(z, 0.279, 0.004), On(z, 0.276, 0.009), On(z, 0.264, 0.007), On(z, 0.2615) }); } m.Loft(S, new[] { false, true, true, true, true, true, true, false }, 1, 1, z0 > z1 ? -1 : 1, Mat.Chrome, false, new[] { Mat.Chrome, Mat.Chrome, Mat.Dark, Mat.Dark, Mat.Dark, Mat.Satin, Mat.Satin }); }

    // ------------------------------------------------------------------ trims of the right side
    static void Trims(Mesh3 m)
    {
        Sill(m, 1.047, 0.5815); Sill(m, -0.7535, -1.083);
        foreach (var a in new[] { ArchF, ArchR }) { var l = new List<V3>(); foreach (V2 p in a) if (p.y > 0.21) l.Add(On(p.x, p.y, 0.001)); m.Strip(l, i => SideN(l[i]), Mat.Chrome, false, true, -0.013, -0.012, -0.011, 0.003, 0.001, 0.0045, 0.007, 0.001); }
        // band under the front fender
        { var S = new List<V3[]>(); foreach (double[] q in new[] { new[] { 1.944, 0.319, 0.248 }, new[] { 2.1, 0.331, 0.262 }, new[] { 2.26, 0.341, 0.276 }, new[] { 2.40, 0.348, 0.288 }, new[] { 2.44, 0.350, 0.294 } }) S.Add(new[] { On(q[0], q[1]), On(q[0], q[1] - 0.005, 0.010), On(q[0], q[1] - 0.012, 0.012), On(q[0], q[2] + 0.004, 0.010), On(q[0], q[2], -0.012) }); m.Loft(S, new[] { false, true, true, true, false }, 1, 1, 1, Mat.Satin, true, new[] { Mat.Chrome, Mat.Chrome, Mat.Satin, Mat.Satin }); }
        // side marker lamp
        { double z0 = 2.0225, z1 = 2.311, y0 = 0.408, y1 = 0.494; Func<double, double, double, V3> f = (z, y, k) => { V3 a = On(z, y); return new V3(Max(On(z0, y).x, On(z1, y).x) * 0.35 + a.x * 0.65 + k, y, z); }; var S = new List<V3[]>(); foreach (double[] q in new[] { new[] { z0, 0.0, 0.0 }, new[] { z0 + 0.004, 0.012, 0.004 }, new[] { z0 + 0.010, 0.012, 0.010 }, new[] { z1 - 0.055, 0.012, 0.010 }, new[] { z1 - 0.054, 0.012, 0.010 }, new[] { z1 - 0.004, 0.012, 0.004 }, new[] { z1, 0.0, 0.0 } }) S.Add(new[] { f(q[0], y0 + q[2] * 0.3, 0), f(q[0], y0 + q[2] * 0.4 + 0.002, q[1]), f(q[0], y0 + 0.011, q[1]), f(q[0], y0 + 0.047, q[1]), f(q[0], y1 - 0.011, q[1]), f(q[0], y1 - q[2] * 0.4 - 0.002, q[1]), f(q[0], y1 - q[2] * 0.3, 0) });
          m.Loft(S, new[] { false, true, true, true, true, true, false }, 1, 1, -1, Mat.Chrome, false); double za = z0 + 0.012, zb = z1 - 0.058; m.Quad(f(za, y0 + 0.012, 0.0128), f(za, y0 + 0.046, 0.0128), f(zb, y0 + 0.046, 0.0128), f(zb, y0 + 0.012, 0.0128), new V3(1, 0, 0), new V3(1, 0, 0), new V3(1, 0, 0), new V3(1, 0, 0), Mat.Lens); m.Quad(f(za, y0 + 0.047, 0.0128), f(za, y1 - 0.011, 0.0128), f(zb, y1 - 0.011, 0.0128), f(zb, y0 + 0.047, 0.0128), new V3(1, 0, 0), new V3(1, 0, 0), new V3(1, 0, 0), new V3(1, 0, 0), Mat.Amber); }
        // round emblem on the quarter
        { V3 c = On(-2.552, 0.631, 0); V3 n = SideN(c); int k = Fine ? 28 : 14; m.Lathe(c, n, k, Mat.Chrome, 0.000, 0.0455, 0.006, 0.0445, 0.007, 0.0395, 0.004, 0.0375); m.Lathe(c, n, k, Mat.Red, 0.004, 0.0380, 0.0055, 0.022); m.Lathe(c, n, k, Mat.Badge, 0.0055, 0.0225, 0.0085, 0.021, 0.0095, 0.0001); }
        // frame of the side glass that belongs to the body: front edge, top, rear edge of the small window and its sill
        { var l = new List<V3>(); foreach (double[] q in new[] { new[] { 0.488, 0.936 }, new[] { 0.352, 1.054 }, new[] { 0.216, 1.172 }, new[] { 0.092, 1.279 }, new[] { 0.070, 1.2895 }, new[] { -0.15, 1.290 }, new[] { -0.4, 1.289 }, new[] { -0.6, 1.280 }, new[] { -0.80, 1.2695 }, new[] { -0.838, 1.260 }, new[] { -0.848, 1.236 }, new[] { -0.852, 1.10 }, new[] { -0.853, 0.975 }, new[] { -0.846, 0.946 }, new[] { -0.822, 0.9355 }, new[] { -0.708, 0.9355 } }) l.Add(new V3(GlassX(q[1]) + 0.002, q[1], q[0])); m.Strip(l, i => new V3(0.88, 0.47, 0), Mat.Chrome, false, true, -0.012, -0.012, -0.010, 0.006, 0.010, 0.006, 0.012, -0.012); }
        Mirror(m);
    }
    static void Mirror(Mesh3 m) { V3 c = new V3(0.975, 0.985, 0.435); m.Box(c.x, c.y, c.z, 0.150, 0.100, 0.052, 0.010, Mat.Chrome, 0, 10, 0); m.Skin("mirror", Mesh3.Round(Mesh3.Pts(-0.066, -0.041, 0.066, -0.041, 0.066, 0.041, -0.066, 0.041), 3, 0.008), null, null, p => c + Mesh3.Rot(new V3(p.x, p.y, -0.0274), 0, 10 * PI / 180, 0), -1, Mat.Lamp, 0.1, 0.1, 0, false); m.Tube(0.008, Mat.Chrome, 0.950, 0.940, 0.440, 0.925, 0.905, 0.500, 0.893, 0.880, 0.560); m.Box(0.898, 0.872, 0.590, 0.020, 0.024, 0.075, 0.006, Mat.Chrome, 0, 0, 0); }

    // ------------------------------------------------------------------ glass
    static void Glasses(Mesh3 m)
    {
        int a = Fine ? 24 : 12, b = Fine ? 10 : 5; m.Grid((u, v) => Shield(u * 2 - 1, v), a, b, 1, Mat.Glass); m.Grid((u, v) => Back(u * 2 - 1, v), a, b, -1, Mat.Glass); int p0 = m.P.Count, t0 = m.M.Count;
        m.Skin("glassDoor", Mesh3.Pts(0.485, 0.936, 0.080, 1.286, -0.4, 1.286, -0.724, 1.272, -0.708, 0.936), null, null, p => Sail(p) - new V3(0.003, 0, 0), -1, Mat.Glass, 0.25, 0.12, 0, false); m.Skin("glassQuarter", Mesh3.Pts(-0.728, 1.270, -0.846, 1.262, -0.851, 0.940, -0.712, 0.936), null, null, p => Sail(p) - new V3(0.003, 0, 0), -1, Mat.Glass, 0.25, 0.12, 0, false); m.Mirror(p0, t0);
    }

    // ------------------------------------------------------------------ wheel, around its own middle; +x is the outer side
    static void CleanWheel(Mesh3 m)
    {
        int k = Fine ? 72 : 36; V3 c = new V3(0, 0, 0), ax = new V3(1, 0, 0); double R = Tyre;
        m.Lathe(c, ax, k, Mat.Rubber, -0.085, 0.200, -0.100, 0.235, -0.108, 0.275, -0.100, 0.320, -0.086, R - 0.012, -0.070, R - 0.002, 0, R, 0.070, R - 0.002, 0.086, R - 0.012, 0.100, 0.320, 0.1065, 0.285, 0.1085, 0.264); m.Lathe(c, ax, k, Mat.White, 0.1085, 0.264, 0.1090, 0.250, 0.1040, 0.222); m.Lathe(c, ax, k, Mat.Rubber, 0.1040, 0.222, 0.0980, 0.206);
        m.Lathe(c, ax, k, Mat.Chrome, 0.0960, 0.2065, 0.1040, 0.2040, 0.1060, 0.1990, 0.1030, 0.1930); m.Lathe(c, ax, k, Mat.Black, 0.1000, 0.1935, 0.1000, 0.1310);
        int fins = 72; if (Fine) for (int i = 0; i < fins; i++) { double a = 2 * PI * (i + 0.5) / fins, w = 0.0032; V3 r = new V3(0, Cos(a), Sin(a)), t = new V3(0, -Sin(a), Cos(a)); V3 p0 = r * 0.1320 - t * (w * 0.8), p1 = r * 0.1320 + t * (w * 0.8), q0 = r * 0.1935 - t * (w * 1.25), q1 = r * 0.1935 + t * (w * 1.25); V3 h0 = ax * 0.112, h1 = ax * 0.105; m.Flat(p1 + h0, p0 + h0, q0 + h1, q1 + h1, Mat.Chrome); m.Flat(p0 + h0, p0 + ax * 0.099, q0 + ax * 0.099, q0 + h1, Mat.Chrome); m.Flat(q1 + h1, q1 + ax * 0.099, p1 + ax * 0.099, p1 + h0, Mat.Chrome); }
        m.Lathe(c, ax, k, Mat.Chrome, 0.1000, 0.1330, 0.1130, 0.1320, 0.1150, 0.1290, 0.1130, 0.1250); m.Lathe(c, ax, k, Mat.Cover, 0.1130, 0.1250, 0.1190, 0.0900, 0.1230, 0.0380); m.Lathe(c, ax, k, Mat.Chrome, 0.1230, 0.0380, 0.1270, 0.0370, 0.1280, 0.0310); m.Lathe(c, ax, k, Mat.Badge, 0.1280, 0.0310, 0.1310, 0.0001); m.Lathe(c, ax * -1, 24, Mat.Under, -0.02, 0.2, 0.0, 0.1, 0.01, 0.0001);
    }

    // ------------------------------------------------------------------ under and behind: plain dark sheets
    static void Under(Mesh3 m)
    {
        foreach (double up in new[] { -1.0, 1.0 }) { V3 l = new V3(0, up, 0); double lo = up < 0 ? -0.012 : 0; m.FlatTo(new V3(-0.80, 0.215 + lo, 1.02), new V3(-0.80, 0.215 + lo, -1.02), new V3(0.80, 0.215 + lo, -1.02), new V3(0.80, 0.215 + lo, 1.02), Mat.Under, l); m.FlatTo(new V3(-0.68, 0.24 + lo, 2.34), new V3(-0.68, 0.24 + lo, 1.02), new V3(0.68, 0.24 + lo, 1.02), new V3(0.68, 0.24 + lo, 2.34), Mat.Under, l); m.FlatTo(new V3(-0.62, 0.30 + lo, -1.02), new V3(-0.62, 0.40 + lo, -2.82), new V3(0.62, 0.40 + lo, -2.82), new V3(0.62, 0.30 + lo, -1.02), Mat.Under, l); }
        foreach (double s in new[] { -1.0, 1.0 }) foreach (var a in new[] { ArchF, ArchR }) { double xi = a == ArchF ? WallX : 0.695; /* the rear one stays behind the trim of the cabin (0.690), just clear of the tyre (0.704) */ V3 hub = new V3(0, 0.3, a[0].x > 0 ? 1.5 : -1.5); for (int i = 0; i + 1 < a.Count; i++) { V3 p = On(a[i].x, a[i].y, -0.004), q = On(a[i + 1].x, a[i + 1].y, -0.004); p.x *= s; q.x *= s; V3 pi = new V3(xi * s, Max(p.y, 0.2) + 0.03, p.z), qi = new V3(xi * s, Max(q.y, 0.2) + 0.03, q.z); V3 mid = (p + q) * 0.5; m.FlatTo(p, q, qi, pi, Mat.Under, new V3(0, hub.y - mid.y, hub.z - mid.z)); m.FlatTo(pi, qi, new V3(xi * s, 0.2, q.z), new V3(xi * s, 0.2, p.z), Mat.Under, new V3(s, 0, 0)); } }
    }
}
