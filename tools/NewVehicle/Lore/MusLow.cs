using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The small sporty hatchback of 1987 with two doors, in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it. What opens behind is the whole hatch, with its window in it.
/// Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class Mus
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.2765, AxR = -1.2765, HubY = 0.312, HubX = 0.728, Rw = 0.312, Belt = 0.876, Tm = 0.550, WallZ = 0.790, WallF = 1.900, WallX = 0.525, Low0 = 0.205, Sy = 0.247, Ze = -2.000;
    public static readonly V3 SteerAt = new V3(-0.355, 0.800, 0.185), SteerAxis = new V3(0, 0.4000, -0.9165);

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
    static readonly Func<double, double> W = L(-2.00, 0.826, -1.60, 0.866, -0.60, 0.872, 0.70, 0.868, 1.00, 0.860, 1.28, 0.835, 1.60, 0.765, 1.90, 0.690, 2.03, 0.648), Pf = L(0.240, -0.040, 0.300, -0.020, 0.445, -0.004, 0.520, 0, 0.700, -0.006, 0.810, -0.016, 0.845, -0.026, Belt, -0.044);
    /// <summary>The fold along the car, where the upper and the lower sheet of the side meet; the edges of the door.</summary>
    public static readonly Func<double, double> Ty = L(-2.00, 0.836, -0.62, 0.845, 0.10, 0.842, 0.713, 0.814, 1.21, 0.805, 1.504, 0.783, 1.79, 0.746, 1.985, 0.700), Cf = L(0.247, 0.655, 0.540, 0.700, 0.814, 0.713, Belt, 0.640), Cb = L(0.247, -0.620, 0.550, -0.637, 0.845, -0.607, Belt, -0.583);
    static V3 S(double z, double y, double d = 0) { return v3(W(z) + Pf(y) - d, y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 St(double z) { return S(z, Ty(z)); }
    /// <summary>The side over the belt, leaning in; d = how far in.</summary>
    static V3 F(double z, double y, double d = 0) { return v3(S(z, Belt).x - 0.545 * (y - Belt) - 0.5 * Pow(Max(0, y - 1.20), 1.5) - d, y, z); }
    static V3[] F(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = F(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // the door over the belt, from the lower front corner over the top to the lower rear one; the second line is the edge of the window
    static readonly double[] dA = { 0.640, Belt, 0.585, 0.905, 0.368, 1.098, 0.205, 1.248, 0.150, 1.272, 0.045, 1.282, -0.503, 1.287, -0.510, 1.262, -0.543, 1.100, -0.583, Belt }, iA = { 0.512, 0.893, 0.326, 1.086, 0.184, 1.226, 0.140, 1.243, 0.040, 1.250, -0.462, 1.253, -0.478, 1.236, -0.502, 1.085, -0.530, 0.893 };
    /// <summary>The slanted window behind the door, once round from its lower front corner.</summary>
    static readonly double[] wA = { -0.604, 0.897, -0.584, 1.020, -0.556, 1.240, -0.572, 1.262, -0.715, 1.262, -0.785, 1.245, -0.938, 1.172, -1.181, 1.033, -1.372, 0.912, -1.360, 0.897, -0.980, 0.895 };
    public static readonly V2[] arF = { q(1.617, Sy), q(1.587, 0.400), q(1.518, 0.520), q(1.416, 0.600), q(1.277, 0.634), q(1.139, 0.615), q(1.021, 0.552), q(0.944, 0.448), q(0.896, 0.333), q(0.850, Sy) };
    public static readonly V2[] arR = { q(-0.862, Sy), q(-0.899, 0.389), q(-0.937, 0.517), q(-1.042, 0.622), q(-1.170, 0.671), q(-1.300, 0.682), q(-1.433, 0.659), q(-1.547, 0.597), q(-1.619, 0.505), q(-1.640, 0.360) };
    /// <summary>The edge of the hatch on the right, from the roof down to the lamps.</summary>
    static readonly V3[] H = { v3(0.590, 1.291, -0.935), v3(0.622, 1.240, -1.060), v3(0.664, 1.120, -1.292), v3(0.686, 1.055, -1.428), v3(0.712, 0.976, -1.612), v3(0.730, 0.938, -1.749), v3(0.742, 0.902, -1.858), v3(0.750, 0.860, -1.974), v3(0.755, 0.822, -2.026) };
    static double Zl(double x) { return -2.137 + 0.290 * Pow(Abs(x), 3.9); }

    // ------------------------------------------------------------------ hood: k along the car, a from the middle (0) to its edge (1). G = the gap beside it
    static readonly double[] hz = { 0.930, 1.110, 1.320, 1.530, 1.730, 1.910 }, he = { 0.800, 1.020, 1.224, 1.426, 1.626, 1.826 }, hc = { 0.914, 0.903, 0.884, 0.855, 0.814, 0.756 }, aH = { 0, 0.40, 0.53, 0.66, 1 };
    static readonly V3[] hF = { v3(0, 0.660, 2.066), v3(0.218, 0.655, 2.056), v3(0.289, 0.696, 2.040), v3(0.360, 0.713, 2.020), v3(0.541, 0.712, 1.958) };
    static readonly Func<double, double> Gx = L(0.800, 0.672, 1.224, 0.636, 1.626, 0.594, 1.958, 0.545), Gy = L(0.800, 0.884, 1.020, 0.862, 1.224, 0.840, 1.426, 0.810, 1.626, 0.774, 1.826, 0.730, 1.958, 0.710), Drop = L(0, 0, 0.40, 0.10, 0.53, 0.42, 0.66, 0.60, 1, 1);
    static V3 G(double z) { return v3(Gx(z), Gy(z), z); }
    static V3 HoodP(int k, double a) { if (k == 6) return hF[Array.IndexOf(aH, a) < 0 ? 4 : Array.IndexOf(aH, a)]; double x = Gx(he[k]) - 0.004, y = Gy(he[k]) + 0.002; return v3(x * a, hc[k] - (hc[k] - y) * Drop(a), hz[k] + (he[k] - hz[k]) * a * a); }
    static V3 P1(double zs, double zg) { double k = Max(0, Min(1, (1.985 - zs) / 0.45)); return Mix(G(zg), St(zs), 0.55) + v3(0.030 * k, 0.004 + 0.012 * k, 0); }

    // ------------------------------------------------------------------ windshield, roof, hatch
    static readonly double[] uW = { 0, 0.36, 0.72, 1 };
    static V3 Shield(double u, double t)
    {
        double e = Max(0, u - 1); u = Min(1, u); V3 a = v3(L(0, 0, 0.36, 0.262, 0.72, 0.525, 1, 0.729)(u), L(0, 0.950, 0.72, 0.944, 1, 0.930)(u), L(0, 0.780, 0.36, 0.765, 0.72, 0.705, 1, 0.604)(u)), b = v3(L(0, 0, 0.36, 0.205, 0.72, 0.410, 1, 0.553)(u), L(0, 1.303, 0.36, 1.301, 0.72, 1.293, 1, 1.274)(u), L(0, 0.232, 0.36, 0.226, 0.72, 0.200, 1, 0.158)(u));
        return a + (b - a) * t + v3(e * 0.72, 0, -e * 0.45);
    }
    /// <summary>The edge of the windshield, right half: 0..3 below from the middle, 3..6 up the side, 6..9 above to the middle; wide = with its rubber.</summary>
    static V3[] ShieldE(bool wide)
    {
        double[] ut = { 0, 0, 0.36, 0, 0.72, 0, 1, 0, 1, 0.34, 1, 0.68, 1, 1, 0.72, 1, 0.36, 1, 0, 1 }; var o = new V3[10];
        for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; if (wide) { if (i <= 3) t = -0.030; if (i >= 6) t = 1.030; if (i >= 3 && i <= 6) u = 1.024; } o[i] = Shield(u, t) + (wide ? v3(0, 0.003, 0.003) : v3(0, 0, 0)); } return o;
    }
    /// <summary>The window in the hatch: u from the middle to its side, t from below to above.</summary>
    static V3 Back(double u, double t, double d = 0)
    {
        V3 a = v3(0.676 * u, 0.990 - 0.004 * u * u, -1.690 + 0.055 * u * u), b = v3(0.572 * u, 1.318 - 0.032 * Pow(u, 2.4), -1.035 + 0.045 * u * u), p = Mix(a, b, t); return p + v3(0, (0.030 * 4 * t * (1 - t) + d) * 0.90, -(0.030 * 4 * t * (1 - t) + d) * 0.43);
    }
    static V3[] BackE(double k, double d) { double[] ut = { 0, 0, 0.5, 0, 0.94, 0, 1, 0.07, 1, 0.36, 1, 0.66, 1, 0.94, 0.94, 1, 0.5, 1, 0, 1 }; var o = new V3[10]; for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; o[i] = Back(u * (1 + k / 0.62), 0.5 + (t - 0.5) * (1 + k / 0.36), d); } return o; }

    static readonly double[] rz = { 0.170, 0.045, -0.230, -0.503, -0.760 };      // rows of the roof
    static readonly Func<double, double> Yc = L(0.170, 1.318, 0.045, 1.328, -0.230, 1.336, -0.503, 1.338, -0.760, 1.335), Yr = L(0.150, 1.272, 0.045, 1.282, -0.503, 1.287, -0.935, 1.291);
    static readonly double[] rx = { 0, 0.270, 0.440, 0.530 };
    /// <summary>The front edge of the hatch over the roof.</summary>
    static V3 HatchT(double x) { double a = Abs(x) / 0.590; return v3(x, 1.329 - 0.038 * Pow(a, 2.6), -0.985 + 0.050 * a * a); }
    static V3[] RoofRow(int i)
    {
        if (i == 0) return new[] { v3(0, 1.316, 0.196), v3(0.215, 1.314, 0.190), v3(0.425, 1.306, 0.164), v3(0.530, 1.294, 0.136), F(0.150, 1.272) };
        if (i == 5) { var l = new V3[5]; for (int j = 0; j < 4; j++) l[j] = HatchT(rx[j]); l[4] = H[0]; return l; }
        double z = rz[i], c = Yc(z); return new[] { v3(0, c, z), v3(0.270, c - 0.005, z), v3(0.440, c - 0.014, z), v3(0.530, c - 0.027, z), F(z, Yr(z)) };
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cab(r, m); Nose(r, m); Tail(r, m); Under(r, m); Bay(r, m);
        var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static readonly double[] zS = { 0.840, 1.040, 1.240, 1.440, 1.640, 1.830, 1.985 }, zG = { 0.800, 1.020, 1.224, 1.426, 1.626, 1.826, 1.958 };
    static readonly double[] zQ = { -0.980, -1.420, -1.749, -1.858, -1.960, Ze };
    static V3 Qb(double z) { return z > -1.80 ? S(z, Belt) : z > -1.90 ? S(z, 0.873) : z > -1.98 ? S(z, 0.856) : S(z, 0.840); }
    static void Sides(Pc r)
    {
        // fender with its shoulder; the rear side up to the belt and on to the edge of the hatch
        var K = new List<V3[]> { new[] { S(Cf(0.814), 0.814), S(Cf(0.845), 0.845), S(Cf(Belt), Belt) } }; for (int i = 0; i < 7; i++) K.Add(new[] { St(zS[i]), P1(zS[i], zG[i]), G(zG[i]) }); r.Net("fenderUp", "paint", K, v3(0.7, 1, 0)).Soft = 40;
        K = new List<V3[]> { new[] { S(Cb(0.845), 0.845), S(Cb(Belt), Belt) } }; foreach (double z in zQ) K.Add(new[] { S(z, z < -1.99 ? 0.826 : Ty(z)), Qb(z) }); r.Net("quarterUp", "paint", K, v3(1, 0.4, 0)).Soft = 30;
        r.Net("quarterTop", "paint", new List<V3[]> { new[] { Qb(-1.749), H[5] }, new[] { Qb(-1.858), H[6] }, new[] { Qb(-1.960), H[7] }, new[] { Qb(Ze), H[8] } }, v3(0.4, 1, 0)).Soft = 30;
        // under it: one sheet with the hole for the wheel in front, one behind
        var o = new List<V2> { q(Cf(0.814), 0.814) }; foreach (double z in zS) o.Add(q(z, Ty(z))); o.Add(q(1.893, 0.545)); o.Add(q(1.893, 0.400)); o.Add(q(1.800, 0.260)); o.Add(q(1.680, 0.250)); o.AddRange(arF); o.Add(q(Cf(Sy), Sy)); o.Add(q(Cf(0.400), 0.400)); o.Add(q(Cf(Tm), Tm)); r.Face("fenderLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        o = new List<V2> { q(Cb(0.845), 0.845), q(Cb(Tm), Tm), q(Cb(0.400), 0.400), q(Cb(Sy), Sy) }; o.AddRange(arR); foreach (double y in new[] { 0.390, 0.520, 0.640, 0.735, 0.826 }) o.Add(q(Ze, y)); for (int i = 4; i >= 0; i--) o.Add(q(zQ[i], Ty(zQ[i]))); r.Face("quarterLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        // the edge below, between the wheels; the houses of the wheels
        K = new List<V3[]>(); foreach (V2 p in new[] { arF[9], q(Cf(Sy), Sy), q(0.05, Sy), q(Cb(Sy), Sy), arR[0] }) { V3 a = S(p); K.Add(new[] { a, v3(a.x - 0.030, Low0 - 0.004, p.x), v3(a.x - 0.085, Low0, p.x) }); } r.Net("sill", "under", K, v3(0.3, -1, 0), 0.7);
        foreach (int e in new[] { 0, 1 })
        {
            V2[] a = e == 0 ? arF : arR; double cz = e == 0 ? AxF : AxR, xi = e == 0 ? 0.535 : 0.560; K = new List<V3[]>(); var l = new List<V3>(); foreach (V2 p in a) { V3 s = S(p), n = v3(xi, p.y + 0.010, p.x); K.Add(new[] { s, s + v3(-0.020, 0.004, 0), n }); l.Add(n); } r.Net(e == 0 ? "houseF" : "houseR", "under", K, p => v3(0, 0.25 - p.y, cz - p.z), 0.7);
            if (e == 1) l[9] = v3(xi, 0.370, -1.640); r.Flat(e == 0 ? "houseFIn" : "houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray());
        }
        // what closes the sides below, before the front wheel and behind the rear one
        r.Net("lowF", "under", new List<V3[]> { new[] { S(arF[0]), v3(0.535, Sy + 0.010, 1.617) }, new[] { S(1.680, 0.250), v3(0.535, Low0, 1.680) }, new[] { S(1.800, 0.260), v3(0.535, Low0, 1.850) } }, v3(0, -1, 0), 0.5); r.Net("lowR", "under", new List<V3[]> { new[] { S(arR[9]), v3(0.560, 0.370, -1.640) }, new[] { S(Ze, 0.390), v3(0.560, 0.370, Ze) } }, v3(0, -1, 0), 0.5);
        foreach (int e in new[] { 0, 1 }) { V3 p = S(e == 0 ? arF[9] : arR[0]); double z = p.z; r.Flat("lowE", "under", v3(0, 0, e == 0 ? 1 : -1), 0.5, v3(e == 0 ? 0.535 : 0.560, Low0, z), v3(p.x - 0.085, Low0, z), v3(p.x - 0.030, Low0 - 0.004, z), p, v3(e == 0 ? 0.535 : 0.560, Sy + 0.010, z)); }
        // over the belt behind the door, round the slanted window, and the rubber of the window
        V3[] w = F(wA), wi = F(Shrink(wA, 0.012), 0.005); var g = new List<V3> { F(-0.583, Belt), F(-0.543, 1.100), F(-0.510, 1.262), F(-0.503, 1.287), F(-0.760, Yr(-0.760)) }; for (int i = 0; i <= 5; i++) g.Add(H[i]); g.Add(F(-1.749, Belt)); g.Add(F(-1.420, Belt)); g.Add(F(-0.980, Belt)); g.Add(F(-0.583, Belt));
        r.Zip("quarterSide", "paint", Closed(w), g.ToArray(), v3(1, 0.4, 0)).Soft = 30; r.Net("gasketS", "gasket", Pairs(Closed(wi), Closed(w)), v3(1, 0.3, 0), 0.8);
    }

    // ------------------------------------------------------------------ cowl, pillars, roof
    static void Cab(Pc r, Pc m)
    {
        V3[] d = F(dA), g = ShieldE(false), o = ShieldE(true); { var a = new List<V3> { G(0.800) }; for (int i = 3; i >= 0; i--) a.Add(HoodP(0, aH[i]) + v3(0, -0.002, -0.007)); r.Zip("cowl", "dark", a.ToArray(), new[] { S(0.640, Belt), d[1], o[3], o[2], o[1], o[0] }, v3(0.1, 1, 0.3)); }
        r.Net("cowlEdge", "dark", new List<double>(aH).ConvertAll(a => { V3 p = a > 0.99 ? G(0.800) : HoodP(0, a) + v3(0, -0.002, -0.007); return new[] { p, p + v3(a > 0.99 ? -0.003 : 0, -0.034, 0.003) }; }), v3(0, 0, 1), 0.7);
        r.Zip("pillarF", "paint", new[] { o[3], o[4], o[5], o[6] }, new[] { d[1], d[2], d[3], d[4] }, v3(0.6, 0.3, 1)); var R = new List<V3[]>(); for (int i = 0; i < 6; i++) R.Add(RoofRow(i)); r.Zip("header", "paint", new[] { o[6], o[7], o[8], o[9] }, new[] { R[0][4], R[0][3], R[0][2], R[0][1], R[0][0] }, v3(0, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(g, o), v3(0, 0.4, 1), 0.8);
        r.Net("roof", "paint", R, v3(0, 1, 0)).Way(90);
        foreach (double x in new[] { -0.60, 0.04 }) { V3 a = Shield(Abs(x) / 0.72, 0.035) + v3(0, 0.008, 0.008), b = Shield(Abs(x + 0.44) / 0.72, 0.060) + v3(0, 0.008, 0.008); a.x = x; b.x = x + 0.44; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, b.x, b.y, b.z); m.Rod("wiperArm", "dark", 0.006, 3, x + 0.22, (a.y + b.y) / 2 + 0.006, (a.z + b.z) / 2 + 0.006, x + 0.36, 0.944, 0.815); }
        m.Rod("aerial", "dark", 0.004, 3, 0.690, 0.868, 0.980, 0.705, 1.560, 0.930);
    }

    // ------------------------------------------------------------------ front: the lamps, the narrow mouth between them, the bumper that is part of the body
    /// <summary>Upper and lower edge of the lamps, from the mouth round the corner to the side.</summary>
    static readonly V3[] lT = { hF[1] + new V3(0.004, -0.010, -0.004), hF[2] + new V3(0, -0.010, -0.004), hF[3] + new V3(0, -0.010, -0.004), hF[4] + new V3(0, -0.008, -0.002), new V3(0.632, 0.702, 1.990) }, lB = { new V3(0.222, 0.592, 2.082), new V3(0.289, 0.583, 2.080), new V3(0.360, 0.580, 2.074), new V3(0.541, 0.580, 2.060), new V3(0.643, 0.582, 2.036) };
    static readonly double[] mr = { 0, 0.5, 1 };
    static void Nose(Pc r, Pc m)
    {
        V3 side = S(1.985, 0.700), sideB = S(1.893, 0.545); lT[4] = Mix(side, G(1.958), 0.18) + v3(0.004, 0.001, 0.012);
        r.Net("lampM", "lamp", new List<V3[]> { new[] { lT[0], lB[0] }, new[] { lT[1], lB[1] }, new[] { lT[2], lB[2] } }, v3(-0.1, 0.3, 1), 1.8); r.Net("lamp", "lamp", new List<V3[]> { new[] { lT[2], lB[2] }, new[] { lT[3], lB[3] } }, v3(0.1, 0.3, 1), 1.8); r.Net("turn", "amber", new List<V3[]> { new[] { lT[3], lB[3] }, new[] { lT[4], lB[4] } }, v3(0.3, 0.3, 1), 1.8); r.Flat("turnS", "amber", v3(1, 0.2, 0.4), 1.8, lT[4], lB[4], sideB, side);
        // over the lamps a narrow edge under the hood, between them the mouth
        r.Flat("noseEnd", "paint", v3(0.2, 1, 0.3), 0.9, lT[3], G(1.958), side, lT[4]); r.Zip("nosek", "dark", new[] { lT[0], lT[1], lT[2], lT[3], G(1.958) }, new[] { v3(0.218, 0.630, 1.990), v3(0.289, 0.660, 1.985), v3(0.360, 0.676, 1.970), v3(0.520, 0.676, 1.925), G(1.958) + v3(-0.006, -0.034, -0.030) }, v3(0, 1, 0), 0.5);
        r.Net("mouth", "grille", new List<V3[]> { new[] { v3(0, 0.655, 2.030), v3(0, 0.600, 2.040) }, new[] { v3(0.215, 0.648, 2.022), v3(0.215, 0.598, 2.040) } }, v3(0, 0, 1), 1.7); r.Flat("mouthS", "dark", v3(-1, 0, 0), 0.8, lT[0], lB[0], v3(0.215, 0.598, 2.040), v3(0.215, 0.648, 2.022)); r.Net("mouthT", "dark", new List<V3[]> { new[] { v3(0, 0.655, 2.030), v3(0, 0.636, 1.990) }, new[] { v3(0.215, 0.648, 2.022), v3(0.218, 0.630, 1.990) } }, v3(0, 1, 0.3), 0.5);
        // bumper: stations with their outer direction; the lower edge falls toward the wheels
        var st = new[] { new[] { 0, 2.200, 0, 1.0, 0 }, new[] { 0.222, 2.196, 0.02, 1.0, 0 }, new[] { 0.360, 2.186, 0.08, 1.0, 0 }, new[] { 0.530, 2.156, 0.24, 0.97, 0.05 }, new[] { 0.645, 2.082, 0.66, 0.75, 0.25 }, new[] { 0.690, 1.970, 0.93, 0.36, 0.60 }, new[] { 0.727, 1.810, 0.97, 0.23, 1.0 }, new[] { 0.768, 1.632, 0.97, 0.22, 1.0 } };
        var sec = new[] { new[] { 0.592, 0.090 }, new[] { 0.578, 0.024, -0.014 }, new[] { 0.536, 0.004, -0.006 }, new[] { 0.528, -0.006, -0.006 }, new[] { 0.480, -0.010, 0 }, new[] { 0.432, -0.004, 0 }, new[] { 0.424, 0.006, 0 }, new[] { 0.350, 0.016, -0.03 }, new[] { 0.300, 0.050, -0.055 } }; var D = Bumper(st, sec, 5, 1.632);
        for (int i = 0; i < 5; i++) { int[] at = { -1, 0, 2, 3, 4 }; D[i][0] = i == 0 ? v3(0, 0.598, 2.086) : lB[at[i]] + v3(0, 0, 0); } D[0][0] = v3(0, 0.594, 2.084); D[5][0] = Mix(lB[4], sideB, 0.55) + v3(0.004, 0.002, 0); D[6][0] = v3(S(1.810, 0.545).x - 0.004, 0.545, 1.810); D[7][0] = v3(S(1.632, 0.545).x - 0.004, 0.545, 1.632);
        r.Net("noseTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2] }), v3(0.3, 1, 0.5), 1.1).Soft = 30; r.Net("noseBand", "bumper", D.ConvertAll(b => new[] { b[2], b[3], b[4], b[5], b[6] }), p => v3(p.x * 0.5, 0, 1), 1.3); r.Net("noseLow", "bumper", D.ConvertAll(b => new[] { b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.3, 1), 1.1).Soft = 30; r.Flat("noseEndB", "under", v3(0, 0, -1), 0.6, D[7]);
        r.Flat("lipM", "bumper", v3(0, 1, 0.3), 0.8, lB[0], v3(0.215, 0.598, 2.040), v3(0, 0.600, 2.040), D[0][0]); r.Net("noseUnder", "under", new List<V3[]> { new[] { D[0][8], v3(0, Low0, 1.900) }, new[] { D[2][8], v3(0.360, Low0, 1.900) }, new[] { D[3][8], v3(0.535, Low0, 1.880) }, new[] { D[4][8], v3(0.535, Low0, 1.850) }, new[] { D[5][8], v3(0.540, Low0, 1.850) }, new[] { D[6][8], S(1.800, 0.260) }, new[] { D[7][8], S(1.680, 0.250) } }, v3(0, -1, 0.2), 0.6);
    }

    // ------------------------------------------------------------------ back: the panel with the lamps, the bumper that is part of the body
    static readonly double[] xT = { 0, 0.185, 0.590, 0.742 }; const double LampT = 0.812, LampB = 0.648;
    static void Tail(Pc r, Pc m)
    {
        Func<double, double, V3> t = (x, y) => v3(x, y, Zl(x) - 0.020 * (LampT - y) / 0.164); V3 cT = S(Ze, 0.826), cM = S(Ze, 0.735), cB = S(Ze, 0.640); Func<double, V3> k = y => v3(0.800, y, -2.046 - 0.030 * (LampT - y) / 0.164);
        r.Net("tailM", "taildark", new List<V3[]> { new[] { t(0, LampT), t(0, LampB) }, new[] { t(0.185, LampT), t(0.185, LampB) } }, v3(0, 0, -1), 1.5); r.Net("tail", "tail", new List<V3[]> { new[] { t(0.185, LampT), t(0.185, 0.733), t(0.185, LampB) }, new[] { t(0.590, LampT), t(0.590, 0.733), t(0.590, LampB) }, new[] { t(0.742, LampT), t(0.742, 0.733), t(0.742, LampB) }, new[] { k(LampT), k(0.733), k(LampB) }, new[] { cT, cM, cB } }, p => v3(p.x > 0.75 ? 0.6 : 0, 0, -1), 1.8);
        // the sill under the hatch, from the lamps in to the load
        r.Net("sillH", "paint", new List<double> { 0, 0.185, 0.590, 0.742 }.ConvertAll(x => { V3 a = t(x, LampT); return new[] { a, v3(x, 0.814, a.z + 0.028), v3(Min(x, 0.700), 0.792, a.z + 0.060) }; }), v3(0, 1, 0), 0.9); r.Flat("cornerT", "paint", v3(0.3, 1, -0.3), 0.8, H[8], v3(0.742, 0.814, Zl(0.742) + 0.028), t(0.742, LampT), k(LampT), cT, Qb(Ze));
        // bumper: painted cover with a black band
        var st = new[] { new[] { 0, -2.345, 0, -1.0, 0 }, new[] { 0.440, -2.330, 0.05, -1.0, 0 }, new[] { 0.620, -2.296, 0.24, -0.97, 0 }, new[] { 0.722, -2.232, 0.62, -0.78, 0 }, new[] { 0.806, -2.112, 0.90, -0.42, 0 }, new[] { 0.834, -1.960, 0.985, -0.17, 0 }, new[] { 0.866, -1.655, 0.99, -0.13, 0 } };
        var sec = new[] { new[] { 0.640, 0.150 }, new[] { 0.624, 0.045 }, new[] { 0.602, 0.006 }, new[] { 0.594, -0.006 }, new[] { 0.554, -0.010 }, new[] { 0.512, -0.004 }, new[] { 0.504, 0.006 }, new[] { 0.440, 0.018 }, new[] { 0.392, 0.050 } }; var D = Bumper(st, sec, 4, -1.655);
        D[0][0] = t(0, LampB); D[1][0] = Mix(t(0.185, LampB), t(0.590, LampB), 0.65); D[2][0] = Mix(t(0.590, LampB), t(0.742, LampB), 0.25); D[3][0] = t(0.742, LampB); D[4][0] = k(LampB); D[5][0] = cB; D[6][0] = v3(S(-1.655, 0.600).x - 0.004, 0.600, -1.655); D[5][1] = v3(S(-1.960, 0.618).x + 0.002, 0.618, -1.960); D[6][1] = D[6][0] + v3(0.002, -0.002, 0);
        r.Net("rearTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2] }), v3(0.3, 1, -0.5), 1.1).Soft = 30; r.Net("rearBand", "bumper", D.ConvertAll(b => new[] { b[2], b[3], b[4], b[5], b[6] }), p => v3(p.x * 0.5, 0, -1), 1.3); r.Net("rearLow", "bumper", D.ConvertAll(b => new[] { b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.3, -1), 1.1).Soft = 30; r.Flat("rearEndB", "under", v3(0, 0, 1), 0.6, D[6]);
        r.Net("rearUnder", "under", new List<V3[]> { new[] { D[0][8], v3(0, 0.370, Ze) }, new[] { D[2][8], v3(0.560, 0.370, Ze) }, new[] { D[4][8], S(Ze, 0.390) }, new[] { D[5][8], S(Ze, 0.390) }, new[] { D[6][8], S(-1.655, 0.362) } }, v3(0, -1, 0), 0.6);
        m.Box("plateR", "plate", v3(0, 0.730, Zl(0) - 0.017), v3(0.300, 0.148, 0.012), v3(7, 0, 0), "f", 1.6);
        // the filler behind its square lid, on the right
        m.Flat("neckP", "dark", v3(1, 0, 0), 1.0, S(-1.758, 0.640) + v3(0.0015, 0, 0), S(-1.916, 0.640) + v3(0.0015, 0, 0), S(-1.916, 0.806) + v3(0.0015, 0, 0), S(-1.758, 0.806) + v3(0.0015, 0, 0)); m.Spin("neck", "dark", FuelAt + v3(-0.004, 0, 0), v3(1, 0, 0), 10, true, 1.0, 0.0058, 0.052, 0.0062, 0.034, 0.0072, 0.032, 0.0074, 0.0001);
    }
    public static readonly V3 FuelAt = S(-1.838, 0.724), FuelHinge = S(-1.758, 0.724) + v3(0.002, 0, 0), HoodHinge = v3(0, 0.890, 0.815), HatchHinge = v3(0, 1.318, -0.960);

    // ------------------------------------------------------------------ below: floor, axles, tank, pipes
    static void Under(Pc r, Pc m)
    {
        V3 dn = v3(0, -1, 0); r.Net("floorLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(S(arF[9]).x - 0.085, Low0, 0.850) }, new[] { v3(0, Low0, -0.862), v3(S(arR[0]).x - 0.085, Low0, -0.862) } }, dn, 0.5); r.Net("floorRise", "under", new List<V3[]> { new[] { v3(0, Low0, -0.862), v3(0, 0.370, -0.900) }, new[] { v3(0.560, Low0, -0.862), v3(0.560, 0.370, -0.900) } }, v3(0, 0, -1), 0.4); r.Net("floorBack", "under", new List<V3[]> { new[] { v3(0, 0.370, -0.900), v3(0.560, 0.370, -0.900) }, new[] { v3(0, 0.370, Ze), v3(0.560, 0.370, Ze) } }, dn, 0.4);
        r.Rod("armF", "under", 0.022, 5, 0.300, 0.230, AxF - 0.16, 0.640, 0.215, AxF, 0.300, 0.230, AxF + 0.10); r.Rod("strut", "under", 0.030, 6, 0.600, 0.300, AxF, 0.560, 0.600, AxF - 0.04); r.Rod("axleR", "under", 0.036, 6, 0, HubY, AxR, 0.66, HubY, AxR); r.Rod("shock", "grey", 0.024, 6, 0.500, 0.300, AxR - 0.12, 0.470, 0.440, AxR - 0.14); r.Rod("link", "under", 0.020, 4, 0.480, 0.270, AxR, 0.460, 0.230, -0.840);
        m.Spin("diff", "under", v3(0, HubY, AxR + 0.01), v3(0, 0, -1), 8, false, 0.5, -0.12, 0.05, -0.05, 0.11, 0.06, 0.12, 0.11, 0.07, 0.12, 0.0001); m.Rod("shaft", "under", 0.032, 6, 0, 0.245, 0.10, 0, 0.300, -1.16); m.Box("gearbox", "under", v3(0, 0.215, 0.36), v3(0.24, 0.090, 0.60), v3(0, 0, 0), "u", 0.5); m.Box("tank", "under", v3(0, 0.335, -1.780), v3(0.86, 0.120, 0.40), v3(0, 0, 0), "u", 0.5);
        r.Rod("pipe", "grey", 0.026, 6, 0.240, 0.190, 0.60, 0.260, 0.190, -0.80, 0.420, 0.320, -1.06, 0.420, 0.440, -1.30, 0.530, 0.335, -1.660, 0.600, 0.340, -2.00, 0.625, 0.330, -2.270); r.Spin("muffler", "grey", v3(0.250, 0.185, -0.40), v3(0, 0, 1), 8, true, 0.5, -0.24, 0.03, -0.21, 0.066, 0.21, 0.066, 0.24, 0.03);
    }

    // ------------------------------------------------------------------ engine bay
    static void Bay(Pc r, Pc m)
    {
        var E = new List<V3[]>(); var B = new List<V3[]>(); foreach (double z in zG) { V3 g = G(z); E.Add(new[] { g, v3(g.x - 0.006, g.y - 0.034, z < 1.95 ? z : z - 0.030) }); } r.Net("flange", "bay", E, v3(-1, 0, 0), 0.6);
        foreach (double z in new[] { WallZ, 0.800, 1.020, 1.224, 1.426, 1.626, 1.826, WallF }) { V3 g = G(Max(0.800, z)); double k = L(0.8, 0.655, 1.6, 0.655, 1.9, 0.620)(z); B.Add(new[] { v3(g.x - 0.006, g.y - 0.034, z), v3(WallX + 0.060, k, z), v3(WallX, k - 0.026, z), v3(WallX, 0.420, z), v3(WallX, Low0 + 0.012, z) }); } r.Net("bay", "bay", B, v3(-1, 0.4, 0), 0.8);
        B = new List<V3[]>(); foreach (double a in aH) { V3 p = a > 0.99 ? G(0.800) + v3(-0.006, 0, 0) : HoodP(0, a) + v3(0, -0.002, -0.004); B.Add(new[] { p + v3(0, -0.034, 0), p + v3(0, -0.040, WallZ - p.z), v3(Min(p.x, WallX + 0.060 * a), 0.655, WallZ), v3(Min(p.x, WallX), 0.629, WallZ), v3(Min(p.x, WallX), Low0 + 0.012, WallZ) }); } r.Net("firewall", "bay", B, v3(0, 0.2, 1), 0.8);
        // the wall in front that carries the radiator
        V3 e0 = G(1.958) + v3(-0.006, -0.034, -0.030); r.Net("support", "bay", new List<V3[]> { new[] { v3(0, 0.636, 1.990), v3(0, 0.624, WallF), v3(0, 0.420, WallF), v3(0, Low0 + 0.012, WallF) }, new[] { v3(0.218, 0.630, 1.990), v3(0.218, 0.622, WallF), v3(0.218, 0.420, WallF), v3(0.218, Low0 + 0.012, WallF) }, new[] { v3(0.360, 0.676, 1.970), v3(0.360, 0.640, WallF), v3(0.360, 0.420, WallF), v3(0.360, Low0 + 0.012, WallF) }, new[] { v3(0.520, 0.676, 1.925), v3(WallX, 0.594, WallF), v3(WallX, 0.420, WallF), v3(WallX, Low0 + 0.012, WallF) } }, v3(0, 0.2, -1), 0.7); r.Flat("supportS", "bay", v3(-0.2, 1, -0.3), 0.6, v3(0.218, 0.630, 1.990), v3(0.289, 0.660, 1.985), v3(0.360, 0.676, 1.970)); r.Flat("supportC", "bay", v3(-0.3, 0.6, -1), 0.6, v3(0.520, 0.676, 1.925), e0, v3(G(WallF).x - 0.006, G(WallF).y - 0.034, WallF), v3(WallX + 0.060, 0.620, WallF), v3(WallX, 0.594, WallF));
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, Low0 + 0.012, WallZ), v3(WallX, Low0 + 0.012, WallZ) }, new[] { v3(0, Low0 + 0.012, WallF), v3(WallX, Low0 + 0.012, WallF) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(0.535, Low0, WallZ - 0.02) }, new[] { v3(0, Low0, WallF), v3(0.535, Low0, WallF - 0.02) } }, v3(0, -1, 0), 0.4);
    }

    // ------------------------------------------------------------------ doors
    static V3 Cd(double z, double y) { return v3(S(z, y).x - 0.058, y, z); }
    /// <summary>The front edge of the panel inside the door.</summary>
    static double Zd(double y) { return Min(0.590, Cf(y) - 0.050); }
    static readonly double[] yc5 = { 0.320, 0.480, 0.640, 0.760, 0.845 }, yl = { Sy, 0.400, Tm, 0.700, 0.814, 0.845, Belt };
    static V3[] Dn() { V3[] n = F(dA, 0.050); n[0] = F(0.590, Belt, 0.050); n[1] = F(0.552, 0.898, 0.050); n[2].z -= 0.016; n[3].z -= 0.014; n[4].z -= 0.010; return n; }
    static void Doors()
    {
        var f = new Pc("doorR"); V3[] nF = Dn(); var K = new List<V3[]>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) K.Add(Array.ConvertAll(yl, y0 => { double y = y0 == 0.814 ? 0.814 + 0.031 * t : y0 == 0.845 ? 0.845 + 0.006 * t * (1 - t) : y0; y = y0 == 0.814 && t > 0.99 ? 0.836 : y; return S(Cf(y0) + (Cb(y0) - Cf(y0)) * t, y); })); f.Net("door", "paint", K, v3(1, 0.1, 0)).Soft = 25;
        V3[] d = F(dA), i = F(iA, 0.009), w = F(iA, 0.042); double m1 = iA[0] + (iA[16] - iA[0]) * 0.35, m2 = iA[0] + (iA[16] - iA[0]) * 0.68; V3 a1 = F(m1, 0.893, 0.009), a2 = F(m2, 0.893, 0.009); var lo = new List<V3>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) lo.Add(S(0.640 + (-0.583 - 0.640) * t, Belt));
        f.Zip("doorSill", "gasket", lo.ToArray(), new[] { d[0], d[1], i[0], a1, a2, i[8], d[9] }, v3(0.5, 1, 0)); var o = new V3[9]; Array.Copy(d, 1, o, 0, 9); var nn = new V3[9]; Array.Copy(nF, 1, nn, 0, 9); f.Net("doorFrame", "gasket", Pairs(o, i), v3(1, 0.4, 0));
        { var a = new List<V3>(i) { a2, a1, i[0] }; var b = new List<V3>(w) { F(m2, 0.893, 0.042), F(m1, 0.893, 0.042), w[0] }; f.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), q0 => v3(0, 1.07 - q0.y, 0 - q0.z), 0.7); } f.Net("frameIn", "roofin", Pairs(w, nn), v3(-1, -0.3, 0), 0.8); f.Flat("frameFoot", "roofin", v3(-1, 0, 0), 0.6, w[0], nF[1], nF[0]);
        K = new List<V3[]>(); double[] tt = { 0, 0.35, 0.68, 1 }; for (int c = 0; c < 4; c++) { double t = tt[c]; Func<double, double> zz = y => Zd(y) + (-0.583 - Zd(y)) * t; var l = new List<V3>(); foreach (double y in yc5) l.Add(Cd(zz(y), y)); l.Add(c == 0 ? nF[0] : c == 3 ? nF[9] : F(zz(Belt), Belt, 0.050)); l.Add(c == 0 ? w[0] : c == 3 ? w[8] : F(c == 1 ? m1 : m2, 0.893, 0.042)); K.Add(l.ToArray()); } f.Net("card", "card", K, v3(-1, 0.1, 0), 1.1);
        f.Box("arm", "vinyl", v3(0.782, 0.615, -0.060), v3(0.070, 0.055, 0.460), v3(0, 0, 0), "r", 0.9); f.Box("crank", "dark", v3(0.798, 0.520, 0.260), v3(0.022, 0.018, 0.110), v3(38, 0, 0), "r", 0.9); f.Box("opener", "dark", v3(0.797, 0.700, 0.200), v3(0.020, 0.034, 0.085), v3(0, 0, 0), "r", 0.9);
        f.Box("handle", "dark", S(-0.485, 0.788) + v3(0.003, 0, 0), v3(0.018, 0.048, 0.125), v3(0, 0, -6), "l", 1.4);
        V3 mc = MirrorAt; f.Box("mirror", "dark", mc, v3(0.165, 0.100, 0.110), v3(0, 10, 0), "b", 1.0, 0.72); f.Box("mirrorB", "glassy", mc + v3(-0.006, 0, -0.051), v3(0.145, 0.084, 0.010), v3(0, 10, 0), "f", 1.5); f.Box("mirrorArm", "dark", v3(0.812, 0.905, 0.505), v3(0.075, 0.052, 0.090), v3(0, 0, 0), "", 0.8); Low["doorR"] = f; Low["doorL"] = f.Other("doorL");
    }
    public static readonly V3 MirrorAt = v3(0.880, 0.948, 0.490);

    // ------------------------------------------------------------------ hood and hatch
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.009, 0.001), fold2 = a => HoodP(6, a) + v3(0, -0.012, -0.040);
        h.Net("hood", "paint", Wide(aH, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.S[0].Soft = 24; h.Net("lip", "paint", Wide(aH, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.955, p.y - 0.030 + (a > 0.99 ? 0.010 : 0), p.z + (k == 0 ? 0.024 : 0)); }; double[] al = { 0, 0.40, 0.66, 1 }; int[] kk = { 0, 2, 4, 5 }; h.Net("hoodIn", "hoodin", Wide(al, a => Array.ConvertAll(kk, k => hu(k, a))), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(5, a)), Row(aH, fold2), dn, 0.8);
        h.Zip("rimB", "dark", Row(aH, a => HoodP(0, a)), Row(al, a => hu(0, a)), v3(0, 0, -1), 0.6); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); h.Zip("rimS", "dark", new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(2, 1)), w(hu(4, 1)), w(hu(5, 1)), w(fold2(1)) }, v3(s, 0, 0), 0.6); } Low["hood"] = h;

        // the hatch: the frame of the window, the deck behind it with its raised tail, the drop to the lamps
        var g = new Pc("t"); V3[] e = Array.ConvertAll(H, p => p + v3(-0.004, 0.001, 0)), w0 = BackE(0.012, 0); V3 dk(double x, double y, double z) { return v3(x, y, z); }
        V3[] deck0 = { w0[0], w0[1], w0[2], w0[3] };
        g.Zip("hatchF", "paint", new[] { w0[3], w0[4], w0[5], w0[6], w0[7], w0[8], w0[9] }, new[] { e[4], e[3], e[2], e[1], e[0], HatchT(0.530) + v3(0, 0, -0.004), HatchT(0.440) + v3(0, 0, -0.004), HatchT(0.270) + v3(0, 0, -0.004), HatchT(0) + v3(0, 0, -0.004) }, v3(0.3, 1, -0.4));
        double[] xs = { 0, 0.30, 0.520, 0.660 }; V3[] r1 = { dk(0, 0.972, -1.800), dk(0.30, 0.970, -1.796), dk(0.520, 0.962, -1.785), dk(0.660, 0.944, -1.765), e[5] }, r2 = { dk(0, 0.994, -1.945), dk(0.30, 0.992, -1.940), dk(0.520, 0.982, -1.922), dk(0.655, 0.938, -1.885), e[6] }, r3 = { dk(0, 0.980, -2.172), dk(0.30, 0.978, -2.166), dk(0.520, 0.966, -2.140), dk(0.645, 0.922, -2.080), e[7] };
        g.Zip("deck", "paint", deck0, r1, v3(0, 1, -0.2)); g.Flat("deckS", "paint", v3(0.3, 1, 0), 1.0, w0[3], r1[4], e[4]); g.Net("deckT", "paint", new List<V3[]> { r1, r2, r3 }, v3(0, 1, -0.1)); 
        V3[] u3 = { dk(0, 0.958, -2.168), dk(0.30, 0.956, -2.162), dk(0.520, 0.946, -2.136), dk(0.645, 0.908, -2.076), e[7] }, u4 = { dk(0, 0.918, -2.122), dk(0.30, 0.916, -2.118), dk(0.520, 0.908, -2.098), dk(0.655, 0.886, -2.052), e[7] }, u5 = { dk(0, 0.826, Zl(0) - 0.004), dk(0.30, 0.826, Zl(0.30) - 0.004), dk(0.520, 0.825, Zl(0.52) - 0.004), dk(0.660, 0.824, Zl(0.66) - 0.004), e[8] };
        g.Net("deckE", "paint", new List<V3[]> { r3, u3, u4 }, v3(0, -0.4, -1), 1.0); g.Net("deckB", "paint", new List<V3[]> { u4, u5 }, v3(0, 0, -1), 1.2); g.Net("gasketR", "gasket", Pairs(BackE(0, 0.004), w0), v3(0, 1, -0.4), 0.8);
        // inside: a flat frame a little smaller, a rim round the edge
        Func<V3, V3> sm = p => v3(p.x * 0.955, p.y - 0.034, p.z + (p.z < -1.95 ? 0.040 : p.z > -1.0 ? -0.014 : 0.004)); V3[] w1 = BackE(0, -0.034); g.Net("windowIn", "gasket", Pairs(BackE(0, 0.004), w1), p => v3(-p.x, 0, 0), 0.6); V3[] il = Array.ConvertAll(new[] { e[8], e[7], e[6], e[5], e[4], e[3], e[2], e[1], e[0], HatchT(0.440), HatchT(0.270), HatchT(0) }, p => sm(p));
        g.Zip("hatchIn", "roofin", new[] { w1[3], w1[4], w1[5], w1[6], w1[7], w1[8], w1[9] }, new[] { il[3], il[4], il[5], il[6], il[7], il[8], il[9], il[10], il[11] }, v3(-0.3, -1, 0.4), 0.8); V3 b0 = sm(u5[0]), b1 = sm(u5[1]), b2 = sm(u5[2]), b3 = sm(u5[3]); g.Zip("hatchInB", "gatein", new[] { w1[0], w1[1], w1[2], w1[3], il[3], il[2], il[1] }, new[] { b0, b1, b2, b3, il[0], il[1] }, v3(0, -0.6, 1), 0.9);
        g.Zip("rimH", "dark", new[] { u5[0], u5[1], u5[2], u5[3], e[8], e[7], e[6], e[5], e[4], e[3], e[2], e[1], e[0], HatchT(0.440) + v3(0, 0, -0.004), HatchT(0.270) + v3(0, 0, -0.004), HatchT(0) + v3(0, 0, -0.004) }, new[] { b0, b1, b2, b3, il[0], il[1], il[2], il[3], il[4], il[5], il[6], il[7], il[8], il[9], il[10], il[11] }, p => v3(p.x > 0.5 ? 1 : 0, 0, p.z > -1.5 ? 1 : -1), 0.6);
        var t0 = new Pc("trunk"); t0.Put(g); t0.Put(g.Other("trunkL")); t0.Box("lampTop", "tail", v3(0, 0.936, -2.146), v3(0.200, 0.030, 0.020), v3(-40, 0, 0), "f", 1.2); t0.Spin("lock", "grey", v3(0, 0.866, Zl(0) + 0.002), v3(0, 0, -1), 8, true, 1.3, 0, 0.017, 0.010, 0.015, 0.012, 0.0001); Low["trunk"] = t0;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a silver cast wheel with ten holes round a flat middle, all painted
        var w = new Pc("wheel") { Soft = 42 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 18, true, 1.9, 0.092, Rw, 0.108, 0.268, 0.106, 0.215, 0.096, 0.205, 0.082, 0.192, 0.078, 0.150, 0.084, 0.092, 0.098, 0.084, 0.100, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 18, false, 0.9, -0.092, Rw, 0.092, Rw); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 18, true, 0.6, 0.092, Rw, 0.106, 0.250, 0.030, 0.200, 0.024, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Pc p = new Pc("glass_front") { Glass = true, Soft = 60 }; p.Net("glass_front", "glass", Wide(uW, u => new[] { Shield(u, -0.012), Shield(u, 0.5), Shield(u, 1.012) }), v3(0, 0.4, 1)); foreach (Sh s in p.S) for (int i = 0; i < s.P.Count; i++) s.P[i] = v3(s.P[i].x * 1.006, s.P[i].y - 0.001, s.P[i].z - 0.003); Low["glass_front"] = p;
        p = new Pc("glass_rear") { Glass = true, Soft = 60 }; p.Net("glass_rear", "glass", Wide(new[] { 0, 0.5, 1.008 }, u => new[] { Back(u, -0.010, -0.010), Back(u, 0.36, -0.010), Back(u, 0.66, -0.010), Back(u, 1.010, -0.010) }), v3(0, 1, -0.4)); Low["glass_rear"] = p;
        Func<string, double[], double, Pc> pane = (n, a, d) => { var g = new Pc(n) { Glass = true, Soft = 60 }; var o = new List<V2>(); a = Shrink(a, -0.008); for (int i = 0; i < a.Length; i += 2) o.Add(q(a[i], a[i + 1])); g.Face(n.Substring(0, n.Length - 1), "glass", o, null, e => F(e.x, e.y, d), v3(1, 0.3, 0)); return g; };
        Low["glass_doorR"] = pane("glass_doorR", iA, 0.018); Low["glass_doorL"] = Low["glass_doorR"].Other("glass_doorL"); Low["glass_quarterR"] = pane("glass_quarterR", Shrink(wA, 0.018), 0.010); Low["glass_quarterL"] = Low["glass_quarterR"].Other("glass_quarterL");
        // the square lid of the filler, opening forward
        var fu = new Pc("fuel"); { double z0 = -1.758, z1 = -1.916, y0 = 0.640, y1 = 0.806; V3[] a = { S(z0, y0), S(z1, y0), S(z1, y1), S(z0, y1) }, f = Array.ConvertAll(a, k => k + v3(0.0085, 0, 0)), b = Array.ConvertAll(a, k => k + v3(0.0035, 0, 0)); fu.Flat("fuel", "paint", v3(1, 0, 0), 1.6, f); fu.Flat("fuelIn", "dark", v3(-1, 0, 0), 0.6, b); fu.Net("fuelRim", "paint", Pairs(Closed(f), Closed(b)), k => v3(0, k.y - 0.723, k.z + 1.837), 0.7); } Low["fuel"] = fu;
    }
}