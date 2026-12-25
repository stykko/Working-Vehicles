using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The low long coupe of 1989 with two doors, in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it. The rear window stays; behind it opens the lid of the trunk.
/// Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class Bird
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.435, AxR = -1.435, HubY = 0.326, HubX = 0.770, Rw = 0.326, Belt = 0.868, Tm = 0.550, WallZ = 0.950, WallF = 2.120, WallX = 0.525, Low0 = 0.192, Sy = 0.225, Ze = -2.170, Zg = 2.165, Yf = 0.831, Yb = 0.848;
    public static readonly V3 SteerAt = new V3(-0.360, 0.790, 0.215), SteerAxis = new V3(0, 0.4000, -0.9165);
    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double a, double b) { return new V2(a, b); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }
    static Func<double, double> L(params double[] a) { return Cad.L(a); }
    static V3[] Pick(V3[] a, params int[] i) { return Array.ConvertAll(i, k => a[k]); }
    static V3[] Rev(V3[] a) { var b = (V3[])a.Clone(); Array.Reverse(b); return b; }
    static List<V3[]> Pairs(V3[] a, V3[] b) { var o = new List<V3[]>(); for (int i = 0; i < a.Length; i++) o.Add(new[] { a[i], b[i] }); return o; }
    /// <summary>Both halves of something drawn for the right half: f(u) for u from 0 (middle) to 1.</summary>
    static List<V3[]> Wide(double[] us, Func<double, V3[]> f) { var o = new List<V3[]>(); for (int i = us.Length - 1; i > 0; i--) o.Add(Array.ConvertAll(f(us[i]), M)); foreach (double u in us) o.Add(f(u)); return o; }
    static V3[] Row(double[] us, Func<double, V3> f) { var l = Wide(us, u => new[] { f(u) }); var o = new V3[l.Count]; for (int i = 0; i < o.Length; i++) o[i] = l[i][0]; return o; }
    /// <summary>Both halves of a line that begins and ends in the middle, closed.</summary>
    static V3[] Loop(V3[] h) { var o = new List<V3>(h); for (int i = h.Length - 2; i > 0; i--) o.Add(M(h[i])); return o.ToArray(); }
    static V3[] Closed(V3[] a) { var o = new List<V3>(a); o.Add(a[0]); return o.ToArray(); }
    /// <summary>The same outline, drawn in by a width.</summary>
    static double[] Shrink(double[] a, double by) { double z0 = 1e9, z1 = -1e9, y0 = 1e9, y1 = -1e9; for (int i = 0; i < a.Length; i += 2) { z0 = Min(z0, a[i]); z1 = Max(z1, a[i]); y0 = Min(y0, a[i + 1]); y1 = Max(y1, a[i + 1]); } var o = new double[a.Length]; for (int i = 0; i < a.Length; i += 2) { double cz = (z0 + z1) / 2, cy = (y0 + y1) / 2; o[i] = cz + (a[i] - cz) * (1 - 2 * by / (z1 - z0)); o[i + 1] = cy + (a[i + 1] - cy) * (1 - 2 * by / (y1 - y0)); } return o; }
    static List<V3[]> Bumper(double[][] st, double[][] sec, int turn, double endZ)
    {
        // a section (y, how far in) along stations (x, z); the last ones run back along the side
        var B = new List<V3[]>(); for (int i = 0; i < st.Length; i++) { double[] s = st[i]; double nx = s[2], nz = s[3], n = Sqrt(nx * nx + nz * nz); nx /= n; nz /= n; B.Add(Array.ConvertAll(sec, e => { double y = e[0] + (e.Length > 2 ? e[2] * s[4] : 0); V3 p = v3(Max(0, s[0] - nx * e[1]), y, s[1] - nz * e[1]); return p; })); } return B;
    }

    // ------------------------------------------------------------------ the sides, measured
    static readonly Func<double, double> W = L(-2.26, 0.798, -2.05, 0.850, -1.85, 0.880, -1.435, 0.900, -0.60, 0.905, 0.87, 0.905, 1.435, 0.898, 1.80, 0.878, 2.00, 0.855, 2.16, 0.830), Pf = L(0.225, -0.050, 0.300, -0.020, 0.420, -0.006, 0.550, 0, 0.700, -0.006, 0.800, -0.018, 0.848, -0.032, Belt, -0.044);
    /// <summary>The fold along the car, where the upper and the lower sheet of the side meet; the edges of the door.</summary>
    public static readonly Func<double, double> Ty = L(-2.26, 0.786, -2.08, 0.800, -1.64, 0.830, -1.15, 0.846, -0.566, 0.848, 0.108, 0.850, 0.566, 0.842, 0.866, Yf, 1.200, 0.803, 1.435, 0.785, 1.800, 0.750, 2.020, 0.724, 2.140, 0.712), Cf = L(0.225, 0.805, 0.330, 0.851, 0.430, 0.872, 0.604, 0.877, Yf, 0.866, Belt, 0.790), Cb = L(0.225, -0.562, 0.450, -0.584, 0.645, -0.593, Yb, -0.566, Belt, -0.556);
    static V3 S(double z, double y, double d = 0) { return v3(W(z) + Pf(y) - d, y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 St(double z) { return S(z, Ty(z)); }
    /// <summary>The side over the belt, leaning in; d = how far in.</summary>
    static V3 F(double z, double y, double d = 0) { return v3(S(z, Belt).x - 0.545 * (y - Belt) - 0.5 * Pow(Max(0, y - 1.20), 1.5) - d, y, z); }
    static V3[] F(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = F(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // the door over the belt, from the lower front corner over the top to the lower rear one; the second line is the edge of the window
    static readonly double[] dA = { 0.790, Belt, 0.735, 0.898, 0.540, 1.050, 0.350, 1.172, 0.185, 1.262, -0.040, 1.278, -0.505, 1.284, -0.520, 1.255, -0.540, 1.080, -0.556, Belt }, iA = { 0.655, 0.888, 0.500, 1.030, 0.318, 1.146, 0.165, 1.226, -0.035, 1.246, -0.466, 1.250, -0.482, 1.232, -0.496, 1.075, -0.508, 0.888 };
    /// <summary>The slanted window behind the door, once round from its lower front corner.</summary>
    static readonly double[] wA = { -0.592, 0.888, -0.586, 1.030, -0.578, 1.222, -0.592, 1.243, -0.700, 1.236, -0.800, 1.200, -0.945, 1.132, -1.110, 1.020, -1.224, 0.926, -1.206, 0.900, -0.950, 0.887 };
    public static readonly V2[] arF = { q(1.822, Sy), q(1.806, 0.400), q(1.766, 0.520), q(1.669, 0.645), q(1.510, 0.722), q(1.345, 0.722), q(1.179, 0.647), q(1.078, 0.559), q(1.010, 0.415), q(0.955, Sy) };
    public static readonly V2[] arR = { q(-1.047, Sy), q(-1.052, 0.320), q(-1.072, 0.442), q(-1.137, 0.573), q(-1.237, 0.656), q(-1.385, 0.697), q(-1.532, 0.686), q(-1.640, 0.640), q(-1.733, 0.555), q(-1.786, 0.440) };
    /// <summary>The edge of the roof, the rear window and the lid of the trunk on the right, down to the lamps.</summary>
    static readonly V3[] H = { v3(0.630, 1.262, -0.985), v3(0.658, 1.186, -1.155), v3(0.692, 1.078, -1.375), v3(0.712, 1.012, -1.530), v3(0.730, 0.955, -1.725), v3(0.736, 0.934, -1.830), v3(0.734, 0.915, -2.030), v3(0.727, 0.886, -2.235), v3(0.735, 0.815, -2.318) };
    static double Zl(double x) { return -2.418 + 0.300 * Pow(Abs(x), 5); }

    // ------------------------------------------------------------------ hood: k along the car, a from the middle (0) to its edge (1). G = the gap beside it
    static readonly double[] hz = { 1.170, 1.390, 1.640, 1.880, 2.090, 2.270 }, he = { 0.960, 1.210, 1.450, 1.690, 1.920, 2.080 }, hc = { 0.950, 0.930, 0.902, 0.868, 0.830, 0.780 }, aH = { 0, 0.33, 0.42, 0.53, 1 };
    static readonly V3[] hF = { v3(0, 0.626, 2.474), v3(0.226, 0.642, 2.440), v3(0.288, 0.694, 2.388), v3(0.368, 0.724, 2.345), v3(0.722, 0.732, Zg) };
    static readonly Func<double, double> Gx = L(0.960, 0.744, 1.450, 0.764, 1.920, 0.756, Zg, 0.722), Gy = L(0.960, 0.915, 1.210, 0.893, 1.450, 0.868, 1.690, 0.838, 1.920, 0.800, 2.080, 0.760, Zg, 0.730), Drop = L(0, 0, 0.33, 0.12, 0.42, 0.18, 0.53, 0.28, 1, 1);
    static V3 G(double z) { return v3(Gx(z), Gy(z), z); }
    static V3 HoodP(int k, double a) { if (k == 6) { if (a >= 1) return hF[4]; for (int i = 0; i < 4; i++) if (a <= aH[i + 1]) return Mix(hF[i], hF[i + 1], (a - aH[i]) / (aH[i + 1] - aH[i])); } double x = Gx(he[k]) - 0.004, y = Gy(he[k]) + 0.002; return v3(x * a, hc[k] - (hc[k] - y) * Drop(a), hz[k] + (he[k] - hz[k]) * a * a); }
    static V3 P1(double zs, double zg) { double k = Max(0, Min(1, (2.140 - zs) / 0.45)); return Mix(G(zg), St(zs), 0.52) + v3(0.026 * k, 0.004 + 0.012 * k, 0); }

    // ------------------------------------------------------------------ windshield, roof, rear window
    static readonly double[] uW = { 0, 0.36, 0.72, 1 };
    static V3 Shield(double u, double t)
    {
        double e = Max(0, u - 1); u = Min(1, u); V3 a = v3(L(0, 0, 0.36, 0.278, 0.72, 0.556, 1, 0.768)(u), L(0, 0.958, 0.72, 0.950, 1, 0.928)(u), L(0, 1.030, 0.36, 1.012, 0.72, 0.925, 1, 0.754)(u)), b = v3(L(0, 0, 0.36, 0.214, 0.72, 0.428, 1, 0.578)(u), L(0, 1.312, 0.36, 1.310, 0.72, 1.300, 1, 1.272)(u), L(0, 0.290, 0.36, 0.282, 0.72, 0.250, 1, 0.196)(u));
        return a + (b - a) * t + v3(e * 0.72, 0, -e * 0.45);
    }
    /// <summary>The edge of the windshield, right half: 0..3 below from the middle, 3..6 up the side, 6..9 above to the middle; wide = with its rubber.</summary>
    static V3[] ShieldE(bool wide)
    {
        double[] ut = { 0, 0, 0.36, 0, 0.72, 0, 1, 0, 1, 0.34, 1, 0.68, 1, 1, 0.72, 1, 0.36, 1, 0, 1 }; var o = new V3[10];
        for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; if (wide) { if (i <= 3) t = -0.030; if (i >= 6) t = 1.030; if (i >= 3 && i <= 6) u = 1.024; } o[i] = Shield(u, t) + (wide ? v3(0, 0.003, 0.003) : v3(0, 0, 0)); } return o;
    }
    /// <summary>The rear window: u from the middle to its side, t from below to above.</summary>
    static V3 Back(double u, double t, double d = 0)
    {
        V3 a = v3(0.688 * u, 0.988 - 0.016 * u * u, -1.775 + 0.075 * u * u), b = v3(0.582 * u, 1.280 - 0.042 * Pow(u, 2.4), -1.000 - 0.040 * u * u), p = Mix(a, b, t); double k = 0.026 * 4 * t * (1 - t) + d; return p + v3(0, k * 0.935, -k * 0.355);
    }
    static V3[] BackE(double k, double d) { double[] ut = { 0, 0, 0.5, 0, 0.94, 0, 1, 0.07, 1, 0.36, 1, 0.66, 1, 0.94, 0.94, 1, 0.5, 1, 0, 1 }; var o = new V3[10]; for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; o[i] = Back(u * (1 + k / 0.63), 0.5 + (t - 0.5) * (1 + k / 0.41), d); } return o; }

    static readonly double[] rz = { 0.170, 0.045, -0.230, -0.503, -0.760 };      // rows of the roof
    static readonly Func<double, double> Yc = L(0.200, 1.328, 0.045, 1.339, -0.230, 1.346, -0.503, 1.343, -0.760, 1.329), Yr = L(0.185, 1.262, -0.040, 1.278, -0.505, 1.284, -0.760, 1.279, -0.985, 1.262);
    static readonly double[] rx = { 0, 0.285, 0.460, 0.556 };
    /// <summary>The rear edge of the roof, over the window.</summary>
    static V3 HatchT(double x) { double a = Abs(x) / 0.630; return v3(x, 1.308 - 0.044 * Pow(a, 2.6), -0.948 - 0.034 * a * a); }
    static V3[] RoofRow(int i)
    {
        if (i == 0) return new[] { v3(0, 1.325, 0.254), v3(0.226, 1.323, 0.246), v3(0.446, 1.314, 0.214), v3(0.556, 1.297, 0.174), F(0.185, 1.262) };
        if (i == 5) { var l = new V3[5]; for (int j = 0; j < 4; j++) l[j] = HatchT(rx[j]); l[4] = H[0]; return l; }
        double z = rz[i], c = Yc(z); return new[] { v3(0, c, z), v3(0.285, c - 0.006, z), v3(0.460, c - 0.018, z), v3(0.556, c - 0.034, z), F(z, Yr(z)) };
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cab(r, m); Nose(r, m); Tail(r, m); Under(r, m); Bay(r, m); Bowl(r);
        var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static readonly double[] zS = { 0.990, 1.200, 1.420, 1.640, 1.860, 2.020, 2.140 }, zG = { 0.960, 1.210, 1.450, 1.690, 1.920, 2.080, Zg };
    static readonly double[] zQ = { -1.000, -1.500, -1.830, -2.030, -2.105, Ze };
    static V3 Qb(double z) { return z > -1.90 ? S(z, Belt) : z > -2.06 ? S(z, 0.862) : z > -2.14 ? S(z, 0.850) : S(z, 0.834); }
    static void Sides(Pc r)
    {
        // fender with its shoulder; the rear side up to the belt and on to the edge of the lid
        var K = new List<V3[]> { new[] { S(Cf(Yf), Yf), S(Cf(Yb), Yb), S(Cf(Belt), Belt) } }; for (int i = 0; i < 7; i++) K.Add(new[] { St(zS[i]), P1(zS[i], zG[i]), G(zG[i]) }); r.Net("fenderUp", "paint", K, v3(0.7, 1, 0)).Soft = 40;
        K = new List<V3[]> { new[] { S(Cb(Yb), Yb), S(Cb(Belt), Belt) } }; foreach (double z in zQ) K.Add(new[] { S(z, z < -2.16 ? 0.812 : Ty(z)), Qb(z) }); r.Net("quarterUp", "paint", K, v3(1, 0.4, 0)).Soft = 40;
        r.Net("quarterTop", "paint", new List<V3[]> { new[] { Qb(-1.830), H[5] }, new[] { Qb(-2.030), H[6] }, new[] { Qb(-2.105), H[7] }, new[] { Qb(Ze), H[8] } }, v3(0.4, 1, 0)).Soft = 40;
        // under it: one sheet with the hole for the wheel in front, one behind
        var o = new List<V2> { q(Cf(Yf), Yf) }; foreach (double z in zS) o.Add(q(z, Ty(z))); o.Add(q(2.115, 0.608)); o.Add(q(2.115, 0.540)); o.Add(q(2.100, 0.400)); o.Add(q(2.000, 0.260)); o.Add(q(1.890, 0.235)); o.AddRange(arF); o.Add(q(Cf(Sy), Sy)); o.Add(q(Cf(0.400), 0.400)); o.Add(q(Cf(Tm), Tm)); r.Face("fenderLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        o = new List<V2> { q(Cb(Yb), Yb), q(Cb(Tm), Tm), q(Cb(0.400), 0.400), q(Cb(Sy), Sy) }; o.AddRange(arR); foreach (double y in new[] { 0.430, 0.520, 0.640, 0.735, 0.812 }) o.Add(q(Ze, y)); for (int i = 4; i >= 0; i--) o.Add(q(zQ[i], Ty(zQ[i]))); r.Face("quarterLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        // the edge below, between the wheels; the houses of the wheels
        K = new List<V3[]>(); foreach (V2 p in new[] { arF[9], q(Cf(Sy), Sy), q(0.05, Sy), q(Cb(Sy), Sy), arR[0] }) { V3 a = S(p); K.Add(new[] { a, v3(a.x - 0.030, Low0 - 0.004, p.x), v3(a.x - 0.085, Low0, p.x) }); } r.Net("sill", "under", K, v3(0.3, -1, 0), 0.7);
        foreach (int e in new[] { 0, 1 })
        {
            V2[] a = e == 0 ? arF : arR; double cz = e == 0 ? AxF : AxR, xi = e == 0 ? 0.535 : 0.560; K = new List<V3[]>(); var l = new List<V3>(); foreach (V2 p in a) { V3 s = S(p), n = v3(xi, p.y + 0.010, p.x); K.Add(new[] { s, s + v3(-0.020, 0.004, 0), n }); l.Add(n); } r.Net(e == 0 ? "houseF" : "houseR", "under", K, p => v3(0, 0.25 - p.y, cz - p.z), 0.7);
            if (e == 1) l[9] = v3(xi, 0.370, -1.800); r.Flat(e == 0 ? "houseFIn" : "houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray());
        }
        // what closes the sides below, before the front wheel and behind the rear one
        r.Net("lowF", "under", new List<V3[]> { new[] { S(arF[0]), v3(0.535, Sy + 0.010, 1.822) }, new[] { S(1.890, 0.235), v3(0.535, Low0, 1.890) }, new[] { S(2.000, 0.260), v3(0.535, Low0, 2.080) } }, v3(0, -1, 0), 0.5); r.Net("lowR", "under", new List<V3[]> { new[] { S(arR[9]), v3(0.560, 0.370, -1.800) }, new[] { S(Ze, 0.430), v3(0.560, 0.370, Ze) } }, v3(0, -1, 0), 0.5);
        foreach (int e in new[] { 0, 1 }) { V3 p = S(e == 0 ? arF[9] : arR[0]); double z = p.z; r.Flat("lowE", "under", v3(0, 0, e == 0 ? 1 : -1), 0.5, v3(e == 0 ? 0.535 : 0.560, Low0, z), v3(p.x - 0.085, Low0, z), v3(p.x - 0.030, Low0 - 0.004, z), p, v3(e == 0 ? 0.535 : 0.560, Sy + 0.010, z)); }
        // over the belt behind the door, round the slanted window, and the rubber of the window
        V3[] w = F(wA), wi = F(Shrink(wA, 0.012), 0.005); var g = new List<V3> { F(-0.556, Belt), F(-0.540, 1.080), F(-0.520, 1.255), F(-0.505, 1.284), F(-0.760, Yr(-0.760)) }; for (int i = 0; i <= 5; i++) g.Add(H[i]); g.Add(F(-1.830, Belt)); g.Add(F(-1.500, Belt)); g.Add(F(-1.000, Belt)); g.Add(F(-0.556, Belt));
        r.Zip("quarterSide", "paint", Closed(w), g.ToArray(), v3(1, 0.4, 0)).Soft = 30; r.Net("gasketS", "gasket", Pairs(Closed(wi), Closed(w)), v3(1, 0.3, 0), 0.8);
    }

    // ------------------------------------------------------------------ cowl, pillars, roof, the frame of the rear window
    /// <summary>The body's edge before the lid of the trunk, from the middle to the corner.</summary>
    static readonly V3[] Le = { v3(0, 0.978, -1.834), v3(0.300, 0.975, -1.833), v3(0.520, 0.966, -1.831), v3(0.660, 0.950, -1.828) };
    static void Cab(Pc r, Pc m)
    {
        V3[] d = F(dA), g = ShieldE(false), o = ShieldE(true); { var a = new List<V3> { G(0.960) }; for (int i = 3; i >= 0; i--) a.Add(HoodP(0, aH[i]) + v3(0, -0.002, -0.007)); r.Zip("cowl", "dark", a.ToArray(), new[] { S(0.790, Belt), d[1], o[3], o[2], o[1], o[0] }, v3(0.1, 1, 0.3)); }
        r.Net("cowlEdge", "dark", new List<double>(aH).ConvertAll(a => { V3 p = a > 0.99 ? G(0.960) : HoodP(0, a) + v3(0, -0.002, -0.007); return new[] { p, p + v3(a > 0.99 ? -0.003 : 0, -0.034, 0.003) }; }), v3(0, 0, 1), 0.7);
        r.Zip("pillarF", "paint", new[] { o[3], o[4], o[5], o[6] }, new[] { d[1], d[2], d[3], d[4] }, v3(0.6, 0.3, 1)); var R = new List<V3[]>(); for (int i = 0; i < 6; i++) R.Add(RoofRow(i)); r.Zip("header", "paint", new[] { o[6], o[7], o[8], o[9] }, new[] { R[0][4], R[0][3], R[0][2], R[0][1], R[0][0] }, v3(0, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(g, o), v3(0, 0.4, 1), 0.8);
        r.Net("roof", "paint", R, v3(0, 1, 0)).Way(90);
        V3[] w0 = BackE(0.012, 0); r.Zip("rearF", "paint", new[] { w0[3], w0[4], w0[5], w0[6], w0[7], w0[8], w0[9] }, new[] { H[4], H[3], H[2], H[1], H[0], HatchT(rx[3]), HatchT(rx[2]), HatchT(rx[1]), HatchT(0) }, v3(0.3, 1, -0.4)).Soft = 30; r.Zip("rearL", "paint", new[] { w0[0], w0[1], w0[2], w0[3] }, new[] { Le[0], Le[1], Le[2], Le[3], H[5], H[4] }, v3(0, 1, -0.3)); r.Net("gasketR", "gasket", Pairs(BackE(0, 0.004), w0), v3(0, 1, -0.4), 0.8);
        foreach (double x in new[] { -0.62, 0.02 }) { V3 a = Shield(Abs(x) / 0.77, 0.030) + v3(0, 0.008, 0.008), b = Shield(Abs(x + 0.48) / 0.77, 0.050) + v3(0, 0.008, 0.008); a.x = x; b.x = x + 0.48; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, b.x, b.y, b.z); m.Rod("wiperArm", "dark", 0.006, 3, x + 0.24, (a.y + b.y) / 2 + 0.006, (a.z + b.z) / 2 + 0.006, x + 0.42, 0.952, Shield(Abs(x + 0.42) / 0.77, 0).z + 0.045); }
        m.Rod("aerial", "dark", 0.004, 3, 0.800, 0.850, 1.200, 0.812, 1.540, 1.150);
    }

    // ------------------------------------------------------------------ front: long lamps that taper inward, the hood falls between them, the bumper is part of the body
    /// <summary>Upper and lower edge of the lamps, from the inner tip round the corner to the side.</summary>
    static readonly V3[] lT = { hF[1] + new V3(0.004, -0.010, -0.004), hF[2] + new V3(0, -0.010, -0.004), hF[3] + new V3(0, -0.010, -0.004), hF[4] + new V3(-0.012, -0.008, 0.004), new V3(0.632, 0.702, 1.990) }, lB = { new V3(0.232, 0.612, 2.450), new V3(0.288, 0.610, 2.428), new V3(0.368, 0.608, 2.394), new V3(0.700, 0.606, 2.214), new V3(0.788, 0.606, 2.164) };
    /// <summary>The edge of the sheet behind the lamps, over the radiator.</summary>
    static readonly V3[] Nb = { new V3(0, 0.598, 2.380), new V3(0.226, 0.592, 2.380), new V3(0.288, 0.655, 2.350), new V3(0.368, 0.688, 2.306), new V3(0.690, 0.690, 2.130) };
    static void Nose(Pc r, Pc m)
    {
        V3 side = S(2.140, 0.712), sideB = S(2.115, 0.608); lT[4] = Mix(side, G(Zg), 0.18) + v3(0.004, 0.001, 0.012);
        r.Net("lampM", "lamp", new List<V3[]> { new[] { lT[0], lB[0] }, new[] { lT[1], lB[1] }, new[] { lT[2], lB[2] } }, v3(-0.1, 0.3, 1), 1.8); r.Net("lamp", "lamp", new List<V3[]> { new[] { lT[2], lB[2] }, new[] { lT[3], lB[3] } }, v3(0.1, 0.3, 1), 1.8); r.Net("turn", "amber", new List<V3[]> { new[] { lT[3], lB[3] }, new[] { lT[4], lB[4] } }, v3(0.3, 0.3, 1), 1.8); r.Flat("turnS", "amber", v3(1, 0.2, 0.4), 1.8, lT[4], lB[4], sideB, side);
        // over the lamps a narrow edge under the hood, between them a dark line
        r.Flat("noseEnd", "paint", v3(0.2, 1, 0.3), 0.9, lT[3], G(Zg), side, lT[4]); r.Zip("nosek", "dark", new[] { lT[0], lT[1], lT[2], lT[3], G(Zg) }, new[] { Nb[1], Nb[2], Nb[3], Nb[4], G(Zg) + v3(-0.006, -0.034, -0.030) }, v3(0, 1, 0), 0.5);
        r.Net("mouth", "dark", new List<V3[]> { new[] { v3(0, 0.622, 2.452), v3(0, 0.602, 2.458) }, new[] { v3(0.226, 0.636, 2.420), v3(0.226, 0.602, 2.440) } }, v3(0, 0, 1), 1.0); r.Flat("mouthS", "dark", v3(-1, 0, 0), 0.8, lT[0], lB[0], v3(0.226, 0.602, 2.440), v3(0.226, 0.636, 2.420)); r.Net("mouthT", "dark", new List<V3[]> { new[] { v3(0, 0.622, 2.452), Nb[0] }, new[] { v3(0.226, 0.636, 2.420), Nb[1] } }, v3(0, 1, 0.3), 0.5);
        // bumper: stations with their outer direction; the lower edge falls toward the wheels
        var st = new[] { new[] { 0, 2.532, 0, 1.0, 0 }, new[] { 0.232, 2.522, 0.05, 1.0, 0 }, new[] { 0.400, 2.492, 0.16, 0.99, 0 }, new[] { 0.600, 2.415, 0.32, 0.95, 0.05 }, new[] { 0.738, 2.308, 0.62, 0.78, 0.25 }, new[] { 0.824, 2.158, 0.91, 0.42, 0.60 }, new[] { 0.866, 1.995, 0.97, 0.23, 0.9 }, new[] { 0.888, 1.824, 0.985, 0.13, 1.0 } };
        var sec = new[] { new[] { 0.602, 0.080, -0.030 }, new[] { 0.594, 0.024, -0.026 }, new[] { 0.586, 0.008, -0.020 }, new[] { 0.583, -0.002, -0.020 }, new[] { 0.578, -0.004, -0.020 }, new[] { 0.572, -0.002, -0.022 }, new[] { 0.569, 0.004, -0.022 }, new[] { 0.505, -0.012, 0 }, new[] { 0.405, 0.004, 0 }, new[] { 0.350, 0.022, -0.02 }, new[] { 0.322, 0.004, -0.02 }, new[] { 0.274, 0.014, -0.042 } }; var D = Bumper(st, sec, 5, 1.824);
        D[0][0] = v3(0, 0.602, 2.462); D[1][0] = lB[0]; D[2][0] = lB[2]; D[3][0] = Mix(lB[2], lB[3], 0.70); D[4][0] = Mix(lB[3], lB[4], 0.35); D[5][0] = Mix(lB[4], sideB, 0.60) + v3(0.004, 0.002, 0); D[6][0] = v3(S(1.995, 0.575).x - 0.004, 0.576, 1.995); D[7][0] = v3(S(1.824, 0.575).x - 0.004, 0.574, 1.824);
        r.Net("noseTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2] }), v3(0.3, 1, 0.5), 1.1).Soft = 30; r.Net("noseBand", "bumper", D.ConvertAll(b => new[] { b[2], b[3], b[4], b[5], b[6] }), p => v3(p.x * 0.5, 0, 1), 1.3); r.Net("noseLow", "bumper", D.ConvertAll(b => new[] { b[6], b[7], b[8], b[9] }), p => v3(p.x * 0.5, -0.1, 1), 1.3).Soft = 40; r.Net("noseLip", "bumper", D.ConvertAll(b => new[] { b[9], b[10], b[11] }), p => v3(p.x * 0.5, -0.1, 1), 1.1).Soft = 30; r.Flat("noseEndB", "under", v3(0, 0, -1), 0.6, D[7]);
        r.Flat("lipM", "bumper", v3(0, 1, 0.3), 0.8, lB[0], v3(0.226, 0.602, 2.440), v3(0, 0.602, 2.458), D[0][0]); r.Net("noseUnder", "under", new List<V3[]> { new[] { D[0][11], v3(0, Low0, WallF) }, new[] { D[2][11], v3(0.360, Low0, WallF) }, new[] { D[3][11], v3(0.535, Low0, 2.110) }, new[] { D[4][11], v3(0.535, Low0, 2.100) }, new[] { D[5][11], v3(0.537, Low0, 2.090) }, new[] { D[6][11], S(2.000, 0.260) }, new[] { D[7][11], S(1.890, 0.235) } }, v3(0, -1, 0.2), 0.6);
    }

    // ------------------------------------------------------------------ back: the row of lamps from side to side with the plate in the middle, the bumper that is part of the body
    const double LampT = 0.806, LampB = 0.646, Lm = 0.655, Lo = 0.742;
    static V3 Tp(double x, double y) { return v3(x, y, Zl(x) - 0.006 * (LampT - y) / 0.160); }
    static V3 Tk(double y) { return v3(0.788, y, -2.264 - 0.004 * (LampT - y) / 0.160); }
    static void Tail(Pc r, Pc m)
    {
        V3 cT = S(Ze, 0.812), cM = S(Ze, 0.735), cB = S(Ze, 0.640); 
        r.Net("tailM", "taildark", new List<V3[]> { new[] { Tp(0, LampT), Tp(0, LampB) }, new[] { Tp(0.178, LampT), Tp(0.178, LampB) } }, v3(0, 0, -1), 1.5); r.Net("tail", "tail", new List<V3[]> { new[] { Tp(0.178, LampT), Tp(0.178, 0.726), Tp(0.178, LampB) }, new[] { Tp(0.420, LampT), Tp(0.420, 0.726), Tp(0.420, LampB) }, new[] { Tp(Lm, LampT), Tp(Lm, 0.726), Tp(Lm, LampB) }, new[] { Tp(Lo, LampT), Tp(Lo, 0.726), Tp(Lo, LampB) }, new[] { Tk(LampT), Tk(0.726), Tk(LampB) }, new[] { cT, cM, cB } }, p => v3(p.x > 0.75 ? 0.6 : 0, 0, -1), 1.8);
        // the sill under the lid, from the lamps in to the trunk
        r.Net("sillH", "paint", new List<double> { 0, 0.178, 0.420, Lm, Lo }.ConvertAll(x => { V3 a = Tp(x, LampT); return new[] { a, v3(x, 0.813, a.z + 0.028), SillIn(x) }; }), v3(0, 1, 0), 0.9); r.Flat("cornerT", "paint", v3(0.3, 1, -0.3), 0.8, H[8], v3(Lo, 0.813, Zl(Lo) + 0.028), Tp(Lo, LampT), Tk(LampT), cT, Qb(Ze));
        // bumper: painted cover with a black strip, a deep lip below
        var st = new[] { new[] { 0, -2.498, 0, -1.0, 0 }, new[] { 0.420, -2.488, 0.06, -1.0, 0 }, new[] { 0.620, -2.452, 0.26, -0.96, 0 }, new[] { 0.738, -2.380, 0.60, -0.80, 0.1 }, new[] { 0.816, -2.266, 0.89, -0.45, 0.4 }, new[] { 0.856, -2.105, 0.97, -0.23, 0.8 }, new[] { 0.892, -1.812, 0.988, -0.15, 1.0 } };
        var sec = new[] { new[] { 0.646, 0.080, -0.060 }, new[] { 0.622, 0.030, -0.040 }, new[] { 0.588, 0.006, -0.012 }, new[] { 0.586, -0.006, -0.012 }, new[] { 0.576, -0.008, -0.012 }, new[] { 0.566, -0.006, -0.012 }, new[] { 0.564, 0.004, -0.012 }, new[] { 0.515, -0.002, 0 }, new[] { 0.415, 0.006, 0 }, new[] { 0.348, 0.028, -0.01 }, new[] { 0.324, 0.000, -0.02 }, new[] { 0.274, 0.012, -0.040 } }; var D = Bumper(st, sec, 4, -1.812);
        D[0][0] = Tp(0, LampB); D[1][0] = Tp(0.420, LampB); D[2][0] = Mix(Tp(0.420, LampB), Tp(Lm, LampB), 0.85); D[3][0] = Tp(Lo, LampB); D[4][0] = Tk(LampB); D[5][0] = cB; D[6][0] = v3(S(-1.812, 0.590).x - 0.004, 0.590, -1.812); D[5][1] = v3(S(-2.105, 0.612).x + 0.002, 0.612, -2.105); D[6][1] = D[6][0] + v3(0.002, -0.002, 0);
        r.Net("rearTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2] }), v3(0.3, 1, -0.5), 1.1).Soft = 30; r.Net("rearBand", "bumper", D.ConvertAll(b => new[] { b[2], b[3], b[4], b[5], b[6] }), p => v3(p.x * 0.5, 0, -1), 1.3); r.Net("rearLow", "bumper", D.ConvertAll(b => new[] { b[6], b[7], b[8], b[9] }), p => v3(p.x * 0.5, -0.1, -1), 1.1).Soft = 40; r.Net("rearLip", "bumper", D.ConvertAll(b => new[] { b[9], b[10], b[11] }), p => v3(p.x * 0.5, -0.1, -1), 1.1).Soft = 30; r.Flat("rearEndB", "under", v3(0, 0, 1), 0.6, D[6]);
        r.Net("rearUnder", "under", new List<V3[]> { new[] { D[0][11], v3(0, 0.370, Ze) }, new[] { D[2][11], v3(0.560, 0.370, Ze) }, new[] { D[4][11], S(Ze, 0.430, 0.060) }, new[] { D[5][11], S(-2.105, 0.430, 0.060) }, new[] { D[6][11], S(-1.812, 0.440, 0.060) } }, v3(0, -1, 0), 0.6);
        m.Box("plateR", "plate", v3(0, 0.704, Zl(0) - 0.014), v3(0.300, 0.150, 0.012), v3(2, 0, 0), "f", 1.6);
        // the filler behind its round lid, on the right
        m.Flat("neckP", "dark", v3(1, 0, 0), 1.0, Array.ConvertAll(Round(1.0), p => p + v3(0.0015, 0, 0))); m.Spin("neck", "dark", FuelAt + v3(-0.0058, 0, 0), v3(1, 0, 0), 10, true, 1.0, 0.0058, 0.052, 0.0062, 0.034, 0.0072, 0.032, 0.0074, 0.0001);
    }
    public const double CapZ = -1.960, CapY = 0.724, CapR = 0.074;
    static V3[] Round(double k) { var o = new V3[10]; for (int i = 0; i < 10; i++) { double a = 2 * PI * (i + 0.5) / 10; o[i] = S(CapZ + CapR * k * Cos(a), CapY + CapR * k * Sin(a)); } return o; }
    public static readonly V3 FuelAt = S(CapZ, CapY), FuelHinge = S(CapZ + CapR, CapY) + v3(0.002, 0, 0), HoodHinge = v3(0, 0.922, 0.975), TrunkHinge = v3(0, 0.950, -1.845);
    static V3 SillIn(double x) { return v3(Min(x, 0.700), 0.786, Zl(x) + 0.060); }

    /// <summary>The trunk itself: from the edge of its opening down to a flat floor.</summary>
    static void Bowl(Pc r)
    {
        const double fl = 0.420, zb = -2.330; var B = new List<V3[]>(); foreach (V3 p in Le) { double x = Min(p.x, 0.555); B.Add(new[] { p, p + v3(0, -0.036, 0.002), v3(x, 0.800, -1.500), v3(x, 0.620, -1.500), v3(x, fl, -1.500) }); }
        B.Add(new[] { H[5], H[5] + v3(-0.034, -0.040, 0), v3(0.565, 0.720, -1.815), v3(0.565, 0.600, -1.815), v3(0.565, fl, -1.815) }); B.Add(new[] { H[6], H[6] + v3(-0.034, -0.040, 0), v3(0.640, 0.700, -2.030), v3(0.640, 0.600, -2.030), v3(0.640, fl, -2.030) }); B.Add(new[] { H[7], H[7] + v3(-0.034, -0.040, 0.004), v3(0.640, 0.700, -2.200), v3(0.640, 0.600, -2.200), v3(0.640, fl, -2.200) }); B.Add(new[] { H[8], SillIn(Lo), v3(0.630, 0.700, zb + 0.020), v3(0.625, 0.600, zb + 0.010), v3(0.620, fl, zb) });
        r.Net("bowl", "bowl", B, p => v3(0.2 - p.x, 0.1, -2.0 - p.z), 0.7); r.Flat("bowlC", "bowl", v3(-0.4, 1, 0), 0.7, H[8], v3(Lo, 0.813, Zl(Lo) + 0.028), SillIn(Lo));
        r.Net("bowlBack", "bowl", new List<double> { 0, 0.178, 0.420, Lm, Lo }.ConvertAll(x => { double k = Min(x, 0.630); return new[] { SillIn(x), v3(x > Lm ? 0.630 : Min(x, 0.600), 0.700, x > Lm ? zb + 0.020 : zb), v3(x > Lm ? 0.625 : Min(x, 0.600), 0.600, x > Lm ? zb + 0.010 : zb), v3(x > Lm ? 0.620 : Min(x, 0.600), fl, zb) }; }), v3(0, 0.2, 1), 0.7);
        r.Flat("bowlFloor", "bowl", v3(0, 1, 0), 0.6, v3(0, fl, -1.500), v3(0.555, fl, -1.500), v3(0.565, fl, -1.815), v3(0.640, fl, -2.030), v3(0.640, fl, -2.200), v3(0.620, fl, zb), v3(0, fl, zb));
    }

    // ------------------------------------------------------------------ below: floor, axles, tank, pipes
    static void Under(Pc r, Pc m)
    {
        V3 dn = v3(0, -1, 0); r.Net("floorLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(S(arF[9]).x - 0.085, Low0, 0.955) }, new[] { v3(0, Low0, -1.047), v3(S(arR[0]).x - 0.085, Low0, -1.047) } }, dn, 0.5); r.Net("floorRise", "under", new List<V3[]> { new[] { v3(0, Low0, -1.047), v3(0, 0.370, -1.085) }, new[] { v3(0.560, Low0, -1.047), v3(0.560, 0.370, -1.085) } }, v3(0, 0, -1), 0.4); r.Net("floorBack", "under", new List<V3[]> { new[] { v3(0, 0.370, -1.085), v3(0.560, 0.370, -1.085) }, new[] { v3(0, 0.370, Ze), v3(0.560, 0.370, Ze) } }, dn, 0.4);
        r.Rod("armF", "under", 0.022, 5, 0.545, 0.230, AxF - 0.16, 0.660, 0.220, AxF, 0.545, 0.230, AxF + 0.10); r.Rod("strut", "under", 0.030, 6, 0.610, 0.310, AxF, 0.560, 0.620, AxF - 0.04); r.Rod("axleR", "under", 0.032, 6, 0, HubY, AxR, 0.68, HubY, AxR); r.Rod("shock", "grey", 0.024, 6, 0.500, 0.300, AxR - 0.12, 0.480, 0.390, AxR - 0.13); r.Rod("link", "under", 0.020, 4, 0.480, 0.270, AxR, 0.460, 0.230, -1.020);
        m.Spin("diff", "under", v3(0, HubY, AxR + 0.01), v3(0, 0, -1), 8, false, 0.5, -0.12, 0.05, -0.05, 0.080, 0.06, 0.084, 0.11, 0.06, 0.12, 0.0001); m.Rod("shaft", "under", 0.028, 6, 0, 0.221, 0.20, 0, 0.221, -1.05, 0, 0.300, -1.33); m.Box("gearbox", "under", v3(0, 0.210, 0.48), v3(0.24, 0.090, 0.70), v3(0, 0, 0), "u", 0.5); m.Box("tank", "under", v3(0, 0.330, -1.940), v3(0.90, 0.130, 0.36), v3(0, 0, 0), "u", 0.5);
        r.Rod("pipe", "grey", 0.026, 6, 0.240, 0.185, 0.74, 0.260, 0.185, -0.98, 0.420, 0.300, -1.22, 0.420, 0.386, -1.42, 0.470, 0.330, -1.80, 0.500, 0.330, -2.16, 0.500, 0.336, -2.450); r.Spin("muffler", "grey", v3(0.250, 0.180, -0.50), v3(0, 0, 1), 8, true, 0.5, -0.24, 0.03, -0.21, 0.066, 0.21, 0.066, 0.24, 0.03);
    }

    // ------------------------------------------------------------------ engine bay
    static void Bay(Pc r, Pc m)
    {
        var E = new List<V3[]>(); var B = new List<V3[]>(); foreach (double z in zG) { V3 g = G(z); E.Add(new[] { g, v3(g.x - 0.006, g.y - 0.034, z < 2.15 ? z : z - 0.030) }); } r.Net("flange", "bay", E, v3(-1, 0, 0), 0.6);
        foreach (double z in new[] { WallZ, 0.960, 1.210, 1.450, 1.690, 1.920, 2.080, WallF }) { V3 g = G(Max(0.960, z)); double k = L(0.96, 0.745, 1.21, 0.766, 1.69, 0.766, 1.92, 0.735, 2.12, 0.670)(z); B.Add(new[] { v3(g.x - 0.006, g.y - 0.034, z), v3(WallX + 0.080, k, z), v3(WallX, k - 0.030, z), v3(WallX, 0.420, z), v3(WallX, Low0 + 0.012, z) }); } r.Net("bay", "bay", B, v3(-1, 0.4, 0), 0.8);
        B = new List<V3[]>(); foreach (double a in aH) { V3 p = a > 0.99 ? G(0.960) + v3(-0.006, 0, 0) : HoodP(0, a) + v3(0, -0.002, -0.004); B.Add(new[] { p + v3(0, -0.034, 0), p + v3(0, -0.040, WallZ - p.z), v3(Min(p.x, WallX + 0.080 * a), 0.745, WallZ), v3(Min(p.x, WallX), 0.715, WallZ), v3(Min(p.x, WallX), Low0 + 0.012, WallZ) }); } r.Net("firewall", "bay", B, v3(0, 0.2, 1), 0.8);
        // the wall in front that carries the radiator
        V3 e0 = G(Zg) + v3(-0.006, -0.034, -0.030); r.Net("support", "bay", new List<V3[]> { new[] { Nb[0], v3(0, 0.594, WallF), v3(0, 0.420, WallF), v3(0, Low0 + 0.012, WallF) }, new[] { Nb[1], v3(0.226, 0.594, WallF), v3(0.226, 0.420, WallF), v3(0.226, Low0 + 0.012, WallF) }, new[] { Nb[3], v3(0.368, 0.606, WallF), v3(0.368, 0.420, WallF), v3(0.368, Low0 + 0.012, WallF) }, new[] { Nb[4], v3(WallX, 0.640, WallF), v3(WallX, 0.420, WallF), v3(WallX, Low0 + 0.012, WallF) } }, v3(0, 0.2, -1), 0.7); r.Flat("supportS", "bay", v3(-0.2, 1, -0.3), 0.6, Nb[1], Nb[2], Nb[3]); r.Flat("supportC", "bay", v3(-0.3, 0.6, -1), 0.6, Nb[4], e0, v3(G(WallF).x - 0.006, G(WallF).y - 0.034, WallF), v3(WallX + 0.080, 0.670, WallF), v3(WallX, 0.640, WallF));
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, Low0 + 0.012, WallZ), v3(WallX, Low0 + 0.012, WallZ) }, new[] { v3(0, Low0 + 0.012, WallF), v3(WallX, Low0 + 0.012, WallF) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(0.535, Low0, WallZ - 0.02) }, new[] { v3(0, Low0, WallF), v3(0.535, Low0, WallF - 0.02) } }, v3(0, -1, 0), 0.4);
    }

    // ------------------------------------------------------------------ doors
    static V3 Cd(double z, double y) { return v3(S(z, y).x - 0.058, y, z); }
    /// <summary>The front edge of the panel inside the door.</summary>
    static double Zd(double y) { return Min(0.740, Cf(y) - 0.050); }
    static readonly double[] yc5 = { 0.320, 0.480, 0.640, 0.760, 0.840 }, yl = { Sy, 0.400, Tm, 0.700, Yf, Yb, Belt };
    static V3[] Dn() { V3[] n = F(dA, 0.050); n[0] = F(0.740, Belt, 0.050); n[1] = F(0.702, 0.890, 0.050); n[2].z -= 0.016; n[3].z -= 0.014; n[4].z -= 0.010; return n; }
    static void Doors()
    {
        const double z0 = 0.790, z1 = -0.556, gy = 0.888; var f = new Pc("doorR"); V3[] nF = Dn(); var K = new List<V3[]>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) K.Add(Array.ConvertAll(yl, y0 => { double y = y0 == Yf ? Min(0.841, Yf + 0.015 * t) : y0 == Yb ? Yb + 0.004 * t * (1 - t) : y0; return S(Cf(y0) + (Cb(y0) - Cf(y0)) * t, y); })); f.Net("door", "paint", K, v3(1, 0.1, 0)).Soft = 25;
        V3[] d = F(dA), i = F(iA, 0.009), w = F(iA, 0.042); double m1 = iA[0] + (iA[16] - iA[0]) * 0.35, m2 = iA[0] + (iA[16] - iA[0]) * 0.68; V3 a1 = F(m1, gy, 0.009), a2 = F(m2, gy, 0.009); var lo = new List<V3>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) lo.Add(S(z0 + (z1 - z0) * t, Belt));
        f.Zip("doorSill", "gasket", lo.ToArray(), new[] { d[0], d[1], i[0], a1, a2, i[8], d[9] }, v3(0.5, 1, 0)); var o = new V3[9]; Array.Copy(d, 1, o, 0, 9); var nn = new V3[9]; Array.Copy(nF, 1, nn, 0, 9); f.Net("doorFrame", "gasket", Pairs(o, i), v3(1, 0.4, 0));
        { var a = new List<V3>(i) { a2, a1, i[0] }; var b = new List<V3>(w) { F(m2, gy, 0.042), F(m1, gy, 0.042), w[0] }; f.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), q0 => v3(0, 1.07 - q0.y, 0.05 - q0.z), 0.7); } f.Net("frameIn", "roofin", Pairs(w, nn), v3(-1, -0.3, 0), 0.8); f.Flat("frameFoot", "roofin", v3(-1, 0, 0), 0.6, w[0], nF[1], nF[0]);
        K = new List<V3[]>(); double[] tt = { 0, 0.35, 0.68, 1 }; for (int c = 0; c < 4; c++) { double t = tt[c]; Func<double, double> zz = y => Zd(y) + (z1 - Zd(y)) * t; var l = new List<V3>(); foreach (double y in yc5) l.Add(Cd(zz(y), y)); l.Add(c == 0 ? nF[0] : c == 3 ? nF[9] : F(zz(Belt), Belt, 0.050)); l.Add(c == 0 ? w[0] : c == 3 ? w[8] : F(c == 1 ? m1 : m2, gy, 0.042)); K.Add(l.ToArray()); } f.Net("card", "card", K, v3(-1, 0.1, 0), 1.1);
        f.Box("arm", "vinyl", v3(0.820, 0.605, -0.040), v3(0.070, 0.070, 0.560), v3(0, 0, 0), "r", 0.9); f.Box("opener", "dark", v3(0.834, 0.710, 0.250), v3(0.020, 0.040, 0.110), v3(0, 0, 0), "r", 0.9);
        f.Box("handle", "dark", S(-0.470, 0.738) + v3(0.003, 0, 0), v3(0.018, 0.046, 0.150), v3(0, 0, -5), "l", 1.4);
        V3 mc = MirrorAt; f.Box("mirror", "paint", mc, v3(0.175, 0.112, 0.120), v3(0, 14, 0), "b", 1.0, 0.70); f.Box("mirrorB", "glassy", mc + v3(-0.010, 0, -0.056), v3(0.152, 0.092, 0.010), v3(0, 10, 0), "f", 1.5); f.Box("mirrorArm", "paint", v3(0.848, 0.885, 0.655), v3(0.080, 0.046, 0.100), v3(0, 0, 0), "", 0.8); Low["doorR"] = f; Low["doorL"] = f.Other("doorL");
    }
    public static readonly V3 MirrorAt = v3(0.925, 0.930, 0.640);

    // ------------------------------------------------------------------ hood and lid of the trunk
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.009, 0.001), fold2 = a => HoodP(6, a) + v3(0, -0.012, -0.040);
        h.Net("hood", "paint", Wide(aH, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.S[0].Soft = 40; h.Net("lip", "paint", Wide(aH, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.960, p.y - 0.030 + (a > 0.99 ? 0.010 : 0), p.z + (k == 0 ? 0.024 : 0)); }; double[] al = { 0, 0.33, 0.53, 1 }; int[] kk = { 0, 2, 4, 5 }; h.Net("hoodIn", "hoodin", Wide(al, a => Array.ConvertAll(kk, k => hu(k, a))), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(5, a)), Row(aH, fold2), dn, 0.8);
        h.Zip("rimB", "dark", Row(aH, a => HoodP(0, a)), Row(al, a => hu(0, a)), v3(0, 0, -1), 0.6); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); h.Zip("rimS", "dark", new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(2, 1)), w(hu(4, 1)), w(hu(5, 1)), w(fold2(1)) }, v3(s, 0, 0), 0.6); } Low["hood"] = h;

        // the lid: nearly level, a soft edge behind, then down to the lamps
        var g = new Pc("t"); V3[] e = Array.ConvertAll(H, p => p + v3(-0.004, 0.001, 0)); V3 lw = v3(0, 0.001, -0.006); V3[] r0 = { Le[0] + lw, Le[1] + lw, Le[2] + lw, Le[3] + lw, e[5] + v3(0, 0, -0.005) };
        V3[] r1 = { v3(0, 0.970, -2.080), v3(0.300, 0.967, -2.078), v3(0.520, 0.957, -2.065), v3(0.660, 0.935, -2.045), e[6] }, r2 = { v3(0, 0.936, -2.320), v3(0.300, 0.934, -2.316), v3(0.520, 0.926, -2.304), v3(0.658, 0.906, -2.272), e[7] }, r3 = { v3(0, 0.902, -2.396), v3(0.300, 0.900, -2.393), v3(0.520, 0.892, -2.382), v3(0.660, 0.874, -2.338), e[7] }, r4 = new V3[5]; double[] xr = { 0, 0.300, 0.520, 0.660 }; for (int i = 0; i < 4; i++) r4[i] = v3(xr[i], 0.812, Zl(xr[i]) - 0.004); r4[4] = e[8];
        g.Net("deck", "paint", new List<V3[]> { r0, r1, r2 }, v3(0, 1, -0.1)).Soft = 40; g.Net("deckE", "paint", new List<V3[]> { r2, r3 }, v3(0, 0.6, -1), 1.0).Soft = 40; g.Net("deckB", "paint", new List<V3[]> { r3, r4 }, v3(0, 0, -1), 1.3).Soft = 30;
        Func<V3, V3> sm = p => v3(p.x * 0.955, p.y - 0.028, p.z + (p.z < -2.25 ? 0.040 : p.z > -1.90 ? -0.018 : 0)); V3[] s0 = Array.ConvertAll(r0, p => sm(p)), s1 = Array.ConvertAll(r1, p => sm(p)), s2 = Array.ConvertAll(r2, p => sm(p)), s4 = Array.ConvertAll(r4, p => v3(p.x * 0.955, p.y + 0.006, p.z + 0.040));
        g.Net("lidIn", "hoodin", new List<V3[]> { s0, s1, s2 }, dn, 0.8); g.Net("lidInB", "hoodin", new List<V3[]> { s2, s4 }, v3(0, -0.4, 1), 0.8);
        g.Net("rimT", "dark", Pairs(new[] { r0[0], r0[1], r0[2], r0[3], r0[4], r1[4], r2[4], r4[4], r4[3], r4[2], r4[1], r4[0] }, new[] { s0[0], s0[1], s0[2], s0[3], s0[4], s1[4], s2[4], s4[4], s4[3], s4[2], s4[1], s4[0] }), p => v3(p.x > 0.68 ? 1 : 0, 0, p.z > -2.0 ? 1 : -1), 0.6);
        var t0 = new Pc("trunk"); t0.Put(g); t0.Put(g.Other("trunkL")); t0.Spin("lock", "grey", v3(0, 0.852, (Zl(0) - 0.004 + -2.396) / 2 - 0.002), v3(0, 0.1, -1), 8, true, 1.3, 0, 0.018, 0.010, 0.016, 0.012, 0.0001); Low["trunk"] = t0;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a silver cast wheel whose five broad blades lean one way, all painted
        var w = new Pc("wheel") { Soft = 42 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 18, true, 1.9, 0.100, Rw, 0.114, 0.280, 0.112, 0.222, 0.100, 0.212, 0.084, 0.198, 0.080, 0.110, 0.096, 0.078, 0.100, 0.066, 0.102, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 18, false, 0.9, -0.100, Rw, 0.100, Rw); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 18, true, 0.6, 0.100, Rw, 0.112, 0.260, 0.030, 0.205, 0.024, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Pc p = new Pc("glass_front") { Glass = true, Soft = 60 }; p.Net("glass_front", "glass", Wide(uW, u => new[] { Shield(u, -0.012), Shield(u, 0.5), Shield(u, 1.012) }), v3(0, 0.4, 1)); foreach (Sh s in p.S) for (int i = 0; i < s.P.Count; i++) s.P[i] = v3(s.P[i].x * 1.006, s.P[i].y - 0.001, s.P[i].z - 0.003); Low["glass_front"] = p;
        p = new Pc("glass_rear") { Glass = true, Soft = 60 }; p.Net("glass_rear", "glass", Wide(new[] { 0, 0.5, 1.008 }, u => new[] { Back(u, -0.010, -0.010), Back(u, 0.36, -0.010), Back(u, 0.66, -0.010), Back(u, 1.010, -0.010) }), v3(0, 1, -0.4)); Low["glass_rear"] = p;
        Func<string, double[], double, Pc> pane = (n, a, d) => { var g = new Pc(n) { Glass = true, Soft = 60 }; var o = new List<V2>(); a = Shrink(a, -0.008); for (int i = 0; i < a.Length; i += 2) o.Add(q(a[i], a[i + 1])); g.Face(n.Substring(0, n.Length - 1), "glass", o, null, e => F(e.x, e.y, d), v3(1, 0.3, 0)); return g; };
        Low["glass_doorR"] = pane("glass_doorR", iA, 0.018); Low["glass_doorL"] = Low["glass_doorR"].Other("glass_doorL"); Low["glass_quarterR"] = pane("glass_quarterR", Shrink(wA, 0.018), 0.010); Low["glass_quarterL"] = Low["glass_quarterR"].Other("glass_quarterL");
        // the round lid of the filler, opening forward
        var fu = new Pc("fuel"); { V3[] f = Array.ConvertAll(Round(1.0), k => k + v3(0.0115, 0, 0)), b = Array.ConvertAll(Round(1.0), k => k + v3(0.0060, 0, 0)); fu.Flat("fuel", "paint", v3(1, 0, 0), 1.6, f); fu.Flat("fuelIn", "dark", v3(-1, 0, 0), 0.6, b); fu.Net("fuelRim", "paint", Pairs(Closed(f), Closed(b)), k => v3(0, k.y - CapY, k.z - CapZ), 0.7); } Low["fuel"] = fu;
    }
}