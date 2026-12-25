using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The family estate of 1982 with five doors, in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its side doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// The whole door behind opens with its window. Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class Wag
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.3975, AxR = -1.3975, HubY = 0.308, HubX = 0.750, Belt = 0.968, Ts = 0.925, Tm = 0.862, WallZ = 0.790, WallF = 1.960, WallX = 0.595, Low0 = 0.225, Low1 = 0.400, Sy = 0.300, Db = -0.299, Dc = -1.293;
    public static readonly V3 SteerAt = new V3(-0.385, 0.858, 0.218), SteerAxis = new V3(0, 0.40, -0.9165);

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
    static readonly Func<double, double> W = L(-2.42, 0.858, -2.30, 0.873, -2.10, 0.886, -1.80, 0.893, 1.55, 0.893, 1.80, 0.882, 1.965, 0.853), Pf = L(Sy, -0.052, 0.367, -0.028, 0.50, -0.008, 0.62, 0, 0.78, 0, Tm, -0.008, Ts, -0.024, Belt, -0.058);
    /// <summary>Where the upper and the lower sheet of the side meet; the edges of the doors.</summary>
    public static readonly Func<double, double> Ty = L(1.50, Tm, 1.80, 0.848, 1.965, 0.818), Cf = L(Sy, 0.708, 0.50, 0.740, 0.68, 0.754, 0.75, 0.753, Tm, 0.735, Ts, 0.712, Belt, 0.690), Cb = L(Sy, -0.300, 0.50, -0.292, 0.75, -0.285, Belt, Db), Cc = L(Sy, -0.955, 0.38, -0.966, 0.50, -0.995, 0.60, -1.050, 0.68, -1.135, 0.75, -1.233, Tm, -1.268, Belt, Dc);
    static V3 S(double z, double y, double d = 0) { return v3(W(z) + Pf(y) - d, y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 St(double z) { return S(z, Ty(z)); }
    /// <summary>The side over the belt, leaning in; d = how far in.</summary>
    static readonly Func<double, double> Tp = L(-1.30, 0, -1.90, -0.004, -2.30, -0.014);
    static V3 F(double z, double y, double d = 0) { return v3(0.803 + Tp(z) - 0.300 * (y - 0.98) - 0.15 * Pow(Max(0, y - 1.20), 1.5) - d, y, z); }
    static V3[] F(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = F(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // both doors over the belt, from the lower front corner over the top to the lower rear one; the second line is the edge of the window (the front door has one corner more in front)
    static readonly double[] dA = { 0.690, Belt, 0.596, 0.988, 0.505, 1.112, 0.345, 1.318, 0.270, 1.373, 0.150, 1.388, -0.272, 1.397, -0.278, 1.350, -0.290, 1.170, Db, Belt }, iA = { 0.545, 0.986, 0.450, 1.112, 0.292, 1.305, 0.222, 1.344, 0.140, 1.354, -0.226, 1.360, -0.246, 1.340, -0.243, 1.160, -0.236, 0.987 };
    static readonly double[] dR = { Db, Belt, -0.290, 1.170, -0.278, 1.350, -0.272, 1.397, -0.650, 1.402, -1.112, 1.400, -1.150, 1.310, -1.225, 1.135, Dc, Belt }, iR = { -0.352, 0.988, -0.345, 1.160, -0.336, 1.340, -0.356, 1.362, -0.650, 1.366, -1.060, 1.360, -1.090, 1.310, -1.155, 1.155, -1.216, 0.990 };
    /// <summary>The long window behind the doors, once round from its lower front corner.</summary>
    static readonly double[] wA = { -1.372, 0.989, -1.345, 1.016, -1.202, 1.330, -1.218, 1.359, -1.500, 1.359, -1.842, 1.346, -1.918, 1.312, -2.162, 1.014, -2.146, 0.989, -1.750, 0.988 };
    public static readonly V2[] arF = { q(1.800, 0.330), q(1.759, 0.472), q(1.703, 0.582), q(1.620, 0.672), q(1.520, 0.712), q(1.385, 0.718), q(1.266, 0.701), q(1.147, 0.656), q(1.060, 0.575), q(1.015, 0.460), q(0.985, Sy) };
    public static readonly V2[] arR = { q(-1.015, Sy), q(-1.045, 0.395), q(-1.085, 0.480), q(-1.150, 0.565), q(-1.252, 0.626), q(-1.378, 0.647), q(-1.504, 0.641), q(-1.630, 0.611), q(-1.737, 0.543), q(-1.826, 0.451), q(-1.900, 0.375) };
    static readonly double[] yl = { Sy, 0.38, 0.50, 0.60, 0.68, 0.75, Tm, Ts, Belt }, yE = { 0.420, LampB, 0.612, 0.690, LampT, Tm };
    public const double LampB = 0.535, LampT = 0.778;
    /// <summary>The rear edge of the side below the belt; the round post over it.</summary>
    static readonly Func<double, double> Ze = L(0.42, -2.300, LampB, -2.325, 0.765, -2.400, Tm, -2.370, Ts, -2.335, Belt, -2.300);
    static readonly double[] sE = { -1.880, 1.385, -1.955, 1.364, -2.054, 1.250, -2.150, 1.140, -2.230, 1.048, -2.300, Belt };

    // the edge of the door behind, from the roof down (H), and the whole surface of that door
    static readonly Func<double, double> Hx = L(0.55, 0.700, 0.785, 0.729, 0.88, 0.735, Belt, 0.738, 1.048, 0.732, 1.140, 0.708, 1.250, 0.668, 1.372, 0.610, 1.410, 0.547), Hz = L(0.42, -2.470, 0.48, -2.512, 0.785, -2.505, 0.88, -2.448, Belt, -2.365, 1.048, -2.295, 1.140, -2.215, 1.250, -2.125, 1.372, -2.022, 1.410, -1.985);
    static readonly double[] yH = { 1.410, 1.372, 1.250, 1.140, 1.048, Belt };
    static V3 H(double y) { return v3(Hx(y), y, Hz(y)); }
    static V3 J(double y) { return v3(Hx(y) + (y < 0.9 ? 0.005 : 0), y, Hz(y)); }
    static double Bow(double y) { return L(0.55, 0.055, 0.78, 0.068, Belt, 0.066, 1.41, 0.056)(y); }
    static V3 Hp(double x, double y, double d = 0) { return v3(x, y, Hz(y) - Bow(y) * (1 - Pow(Min(1, Abs(x) / Hx(y)), 2)) + d); }
    static V3 HatchT(double x) { double a = Abs(x) / 0.547; return v3(x, 1.436 - 0.026 * a * a, -2.041 + 0.056 * a * a); }

    // ------------------------------------------------------------------ hood: a raised middle that ends over the grille. G = the gap beside it
    static readonly Func<double, double> Gx = L(0.80, 0.782, 1.20, 0.787, 1.70, 0.782, 2.000, 0.768, 2.045, 0.762), Gy = L(0.80, 0.956, 1.10, 0.950, 1.40, 0.938, 1.70, 0.912, 1.90, 0.880, 2.000, 0.846, 2.045, 0.822);
    static readonly Func<double, double> hc = L(0.80, 1.046, 1.09, 1.041, 1.40, 1.028, 1.70, 1.002, 1.95, 0.966, 2.118, 0.918), xc = L(0.80, 0.590, 1.28, 0.520, 1.62, 0.455, 1.90, 0.402, 2.075, 0.372), hr = L(0.80, 1.012, 1.00, 1.017, 1.28, 1.010, 1.62, 0.983, 1.90, 0.942, 2.00, 0.912, 2.075, 0.870), hf = L(0.80, 0.996, 1.00, 1.004, 1.28, 0.996, 1.62, 0.962, 1.90, 0.905, 2.055, 0.828);
    static double HoodY(double x, double z) { double a = Abs(x), c = xc(z), f = c + 0.040, e = Gx(z) - 0.004, m = (f + e) / 2, yr = hr(z), yc = hc(z), yf = hf(z), ye = Gy(z) + 0.002; if (a < c) return yc - (yc - yr) * Pow(a / c, 2.4); if (a < f) return yr + (yf - yr) * (a - c) / (f - c); double ym = yf + (ye - yf) * 0.5 + 0.006 * Max(0, Min(1, (2.0 - z) / 0.4)); if (a < m) return yf + (ym - yf) * (a - f) / (m - f); return ym + (ye - ym) * Min(1.15, (a - m) / (e - m)); }
    static readonly double[] aH = { 0, 1, 2, 3, 4, 5 }; static readonly V3[] hoodF = { new V3(0, 0.918, 2.118), new V3(0.200, 0.910, 2.108), new V3(0.372, 0.870, 2.075), new V3(0.412, 0.828, 2.055), new V3(0.590, 0.826, 2.045), new V3(0.758, 0.824, 2.032) };
    static readonly V3[] hoodB = { new V3(0, 1.043, 1.000), new V3(0.300, 1.036, 0.970), new V3(0.590, 1.008, 0.886), new V3(0.630, 0.999, 0.870), new V3(0.710, 0.978, 0.834), new V3(0.778, 0.958, 0.800) };
    static V3 HoodP(int k, double u)
    {
        int i = (int)u; if (k == 0) return hoodB[i]; if (k == 4) return hoodF[i]; double z = new[] { 0, 1.28, 1.62, 1.90 }[k], c = xc(z), e = Gx(z) - 0.004, f = c + 0.040, x = new[] { 0, c * 0.55, c, f, (f + e) / 2, e }[i]; return v3(x, HoodY(x, z), z);
    }
    static V3 G(double z) { return v3(Gx(z), Gy(z), z); }
    static V3 P1(double zs, double zg) { return Mix(G(zg), St(zs), 0.45) + v3(0.018, 0.026 - 0.012 * Max(0, (zs - 1.5) / 0.46), 0); }

    // ------------------------------------------------------------------ windshield, rear window, roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1 };
    static V3 Shield(double u, double t)
    {
        double e = Max(0, u - 1); u = Min(1, u); V3 a = v3(L(0, 0, 0.35, 0.280, 0.70, 0.560, 1, 0.775)(u), L(0, 1.004, 0.35, 1.002, 0.70, 0.994, 1, 0.976)(u), L(0, 0.925, 0.35, 0.908, 0.70, 0.842, 1, 0.710)(u)), b = v3(L(0, 0, 0.35, 0.225, 0.70, 0.450, 1, 0.631)(u), L(0, 1.420, 0.35, 1.418, 0.70, 1.410, 1, 1.390)(u), L(0, 0.420, 0.35, 0.413, 0.70, 0.382, 1, 0.318)(u));
        double k = 4 * t * (1 - t); return a + (b - a) * t + v3(0.004 * u, 0.010, 0.010) * Max(0, k) + v3(e * 0.72, 0, -e * 0.45);
    }
    /// <summary>The edge of the windshield, right half: 0..3 below from the middle, 3..6 up the side, 6..9 above to the middle; wide = with its rubber.</summary>
    static V3[] ShieldE(bool wide)
    {
        double[] ut = { 0, 0, 0.35, 0, 0.70, 0, 1, 0, 1, 0.34, 1, 0.68, 1, 1, 0.70, 1, 0.35, 1, 0, 1 }; var o = new V3[10];
        for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; if (wide) { if (i <= 3) t = -0.030; if (i >= 6) t = 1.030; if (i >= 3 && i <= 6) u = 1.024; } o[i] = Shield(u, t) + (wide ? v3(0, 0.003, 0.003) : v3(0, 0, 0)); } return o;
    }
    /// <summary>The window in the door behind, right half from the middle below to the middle above.</summary>
    static readonly double[] rW = { 0, 0.990, 0.590, 0.990, 0.646, 1.012, 0.552, 1.342, 0.500, 1.382, 0, 1.402 };
    static V3[] RearE(double k, double d) { var o = new V3[rW.Length / 2]; for (int i = 0; i < o.Length; i++) { double x = rW[i * 2], y = rW[i * 2 + 1]; o[i] = Hp(x * (1 + k / 0.63), 1.195 + (y - 1.195) * (1 + k / 0.205), d); } return o; }

    static readonly double[] rz = { 0.390, 0.150, -0.272, -0.650, -1.112, -1.500, -1.800 };      // rows of the roof
    static readonly Func<double, double> Yc = L(0.390, 1.436, 0.150, 1.456, -0.272, 1.466, -0.650, 1.469, -1.112, 1.468, -1.500, 1.463, -1.800, 1.455), Yr = L(0.150, 1.388, -0.272, 1.397, -0.650, 1.402, -1.112, 1.400, -1.500, 1.397, -1.800, 1.391);
    static V3[] RoofRow(int i)
    {
        if (i == 0) return new[] { v3(0, 1.434, 0.392), v3(0.300, 1.431, 0.383), v3(0.470, 1.422, 0.350), v3(0.592, 1.403, 0.302), F(0.270, 1.373) };
        if (i == 7) return new[] { HatchT(0), HatchT(0.300), HatchT(0.440), H(1.410), F(-1.880, 1.385) };
        double z = rz[i], c = Yc(z); return new[] { v3(0, c, z), v3(0.300, c - 0.003, z), v3(0.480, c - 0.012, z), v3(0.592, c - 0.038, z), F(z, Yr(z)) };
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cab(r, m); Nose(r, m); Tail(r, m); Under(r, m); Bay(r, m);
        var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); b.Put(m); m = new Pc("one"); Filler(m); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static readonly double[] zS = { 0.860, 1.130, 1.420, 1.700, 1.860, 1.965 }, zG = { 0.800, 1.100, 1.400, 1.700, 1.900, 2.000 };
    static readonly V2[] noseE = { q(1.958, 0.812), q(1.937, 0.710), q(1.915, 0.604), q(1.905, 0.520), q(1.870, 0.400), q(1.815, 0.330) };
    static List<V2> Down(Func<double, double> c) { var o = new List<V2>(); for (int i = 6; i >= 0; i--) o.Add(q(c(yl[i]), yl[i])); return o; }
    static void Sides(Pc r)
    {
        // fender with its shoulder; the rear side from the middle up to the belt
        var K = new List<V3[]> { new[] { S(Cf(Tm), Tm), S(Cf(Ts), Ts), S(Cf(Belt), Belt) } }; for (int i = 0; i < 6; i++) K.Add(new[] { St(zS[i]), P1(zS[i], zG[i]), G(zG[i]) }); K.Add(new[] { S(noseE[0]), Lt(0.838, 0.812), G(2.045) }); r.Net("fenderUp", "paint", K, v3(1, 0.6, 0));
        K = new List<V3[]> { new[] { S(Cc(Tm), Tm), S(Cc(Ts), Ts), S(Dc, Belt) } }; foreach (double z in new[] { -1.60, -1.95 }) K.Add(new[] { S(z, Tm), S(z, Ts), S(z, Belt) }); K.Add(new[] { S(Ze(Tm), Tm), S(Ze(Ts), Ts), S(Ze(Belt), Belt) }); r.Net("quarterUp", "paint", K, v3(1, 0.3, 0));
        r.Net("ledge", "chrome", new List<double> { Dc, -1.60, -1.95, -2.300 }.ConvertAll(z => new[] { S(z, Belt), F(z, Belt) }), v3(0, 1, 0), 0.8);
        // under it: one sheet with the hole for the wheel in front, one behind
        var o = new List<V2> { q(Cf(Tm), Tm) }; foreach (double z in zS) o.Add(q(z, Ty(z))); o.AddRange(noseE); o.AddRange(arF); { var d = Down(Cf); d.Reverse(); d.RemoveAt(6); o.AddRange(d); } r.Face("fenderLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        o = Down(Cc); o.AddRange(arR); o.Add(q(-2.100, 0.385)); foreach (double y in yE) o.Add(q(Ze(y), y)); o.Add(q(-1.95, Tm)); o.Add(q(-1.60, Tm)); r.Face("quarterLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        // the edge below, between the wheels; the houses of the wheels
        K = new List<V3[]>(); foreach (V2 p in new[] { arF[10], q(Cf(Sy), Sy), q(0.20, Sy), q(Cb(Sy), Sy), q(-0.62, Sy), q(Cc(Sy), Sy), arR[0] }) { V3 a = S(p); K.Add(new[] { a, v3(a.x - 0.030, Low0 + 0.004, p.x), v3(a.x - 0.080, Low0, p.x) }); } r.Net("sill", "under", K, v3(0.6, -1, 0), 0.7);
        foreach (int e in new[] { 0, 1 })
        {
            V2[] a = e == 0 ? arF : arR; double cz = e == 0 ? AxF : AxR; K = new List<V3[]>(); var l = new List<V3>(); foreach (V2 p in a) { V3 s = S(p), n = v3(WallX, p.y + 0.012, p.x); K.Add(new[] { s, s + v3(-0.022, 0.004, 0), n }); l.Add(n); } if (e == 0) { l.Add(v3(WallX, Low0, 0.985)); l.Add(v3(WallX, Low0, 1.800)); } else { l[1] = v3(WallX, Low1, -1.045); l[10] = v3(WallX, Low1, -1.900); l.RemoveAt(0); } r.Net(e == 0 ? "houseF" : "houseR", "under", K, p => v3(0, 0.3 - p.y, cz - p.z), 0.7); r.Flat(e == 0 ? "houseFIn" : "houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray());
        }
        // what closes the sides below, before the front wheel and behind the rear one
        r.Net("lowF", "under", new List<V3[]> { new[] { S(arF[0]), v3(WallX, 0.342, 1.800) }, new[] { S(noseE[5]), v3(WallX, 0.300, 1.815) }, new[] { S(noseE[4]), v3(WallX, 0.245, 1.870) }, new[] { S(noseE[3]), v3(WallX, Low0, 1.960) } }, v3(0, -1, 0), 0.5);
        r.Net("lowR", "under", new List<V3[]> { new[] { S(arR[10]), v3(WallX, 0.387, -1.900) }, new[] { S(-2.100, 0.385), v3(WallX, Low1, -2.100) }, new[] { S(Ze(0.42), 0.42), v3(WallX, Low1, -2.400) } }, v3(0, -1, 0), 0.5);
        foreach (int e in new[] { 0, 1 }) { V3 p = S(e == 0 ? arF[10] : arR[0]); double z = e == 0 ? 0.985 : -1.015; r.Flat("lowE", "under", v3(0, 0, e == 0 ? 1 : -1), 0.5, v3(WallX, Low0, z), v3(p.x - 0.080, Low0, z), v3(p.x - 0.030, Low0 + 0.004, z), p, v3(WallX, Sy + 0.012, z)); }
        r.Flat("lowS", "under", v3(1, 0, 0), 0.5, v3(WallX, Low0, 1.800), v3(WallX, Low0, 1.960), v3(WallX, 0.245, 1.870), v3(WallX, 0.300, 1.815), v3(WallX, 0.342, 1.800)); r.Flat("lowT", "under", v3(-1, 0, 0), 0.5, v3(WallX, 0.387, -1.900), v3(WallX, Low1, -2.100), v3(WallX, Low1, -1.900));
        // over the belt behind the doors, round the long window, and the bright frame of the window
        V3[] w = F(wA), wi = F(Shrink(wA, 0.014), 0.006); var g = new List<V3> { F(-1.420, Belt), F(Dc, Belt), F(-1.225, 1.135), F(-1.150, 1.310), F(-1.112, 1.400), F(-1.500, 1.397), F(-1.800, 1.391) }; g.AddRange(F(sE)); g.Add(F(-1.95, Belt)); g.Add(F(-1.60, Belt));
        r.Zip("quarterSide", "paint", Closed(w), Closed(g.ToArray()), v3(1, 0.1, 0)); r.Net("trimS", "chrome", Pairs(Closed(wi), Closed(w)), v3(1, 0.1, 0), 1.0);
        // the bright gutter over the doors, down both posts
        { var z = new List<double>(); for (int i = 2; i < 7; i++) { z.Add(dA[i * 2]); z.Add(dA[i * 2 + 1] + 0.004); } z.AddRange(new[] { -1.112, 1.405, -1.800, 1.396, -1.880, 1.390, -1.955, 1.368, -2.296, 0.974 }); var p = new List<double>(); V3[] f = F(z.ToArray(), -0.003); foreach (V3 a in f) { p.Add(a.x); p.Add(a.y); p.Add(a.z); } r.Rod("gutter", "chrome", 0.0085, 3, p.ToArray()); }
    }

    // ------------------------------------------------------------------ cowl, pillars, roof with its rack, the round post beside the door behind
    static V3 Post(int i) { V3 a = F(sE[i * 2], sE[i * 2 + 1]), b = H(yH[i]); return Mix(a, b, 0.60) + v3(0.012, 0.004, -0.010); }
    static void Cab(Pc r, Pc m)
    {
        V3[] d = F(dA), g = ShieldE(false), o = ShieldE(true); { var a = new List<V3> { G(0.80) }; for (int i = 4; i >= 0; i--) a.Add(HoodP(0, i) + v3(0, -0.002, -0.007)); r.Zip("cowl", "dark", a.ToArray(), new[] { S(Cf(Belt), Belt), d[0], d[1], o[3], o[2], o[1], o[0] }, v3(0.1, 1, 0.3)); }
        r.Net("cowlEdge", "dark", new List<double>(aH).ConvertAll(a => { V3 p = a > 4.9 ? G(0.80) : HoodP(0, a) + v3(0, -0.002, -0.007); return new[] { p, p + v3(a > 4.9 ? -0.003 : 0, -0.034, 0.003) }; }), v3(0, 0, 1), 0.7);
        r.Zip("pillarF", "paint", new[] { o[3], o[4], o[5], o[6] }, new[] { d[1], d[2], d[3], d[4] }, v3(0.6, 0.3, 1)); var R = new List<V3[]>(); for (int i = 0; i < 8; i++) R.Add(RoofRow(i)); r.Zip("header", "paint", new[] { o[6], o[7], o[8], o[9] }, new[] { R[0][4], R[0][3], R[0][2], R[0][1], R[0][0] }, v3(0, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(g, o), v3(0, 0.4, 1), 0.8);
        r.Net("roof", "paint", R, v3(0, 1, 0)).Way(90);
        r.Net("pillarR", "paint", new List<int> { 0, 1, 2, 3, 4, 5 }.ConvertAll(i => new[] { F(sE[i * 2], sE[i * 2 + 1]), Post(i), H(yH[i]) }), v3(0.7, 0.3, -1));
        foreach (double x in new[] { -0.62, 0.05 }) { V3 a = Shield(Abs(x) / 0.80, 0.040) + v3(0, 0.008, 0.012), b = Shield(Abs(x + 0.48) / 0.80, 0.075) + v3(0, 0.008, 0.012); a.x = x; b.x = x + 0.48; V3 k = Shield(Abs(x + 0.24) / 0.80, 0.055) + v3(0, 0.010, 0.014); k.x = x + 0.24; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, k.x, k.y, k.z, b.x, b.y, b.z); m.Rod("wiperArm", "dark", 0.006, 3, k.x, k.y + 0.006, k.z + 0.008, x + 0.44, 1.008, 0.945); }
        // the rack: two rails on three feet each, three bars across
        r.Rod("rackL", "chrome", 0.0110, 4, 0.555, 1.448, 0.150, 0.548, 1.480, 0.060, 0.548, 1.487, -0.790, 0.548, 1.479, -1.630, 0.555, 1.442, -1.720); foreach (double z in new[] { 0.060, -0.790, -1.630 }) r.Rod("rackF", "chrome", 0.0110, 3, 0.575, Yc(z) - 0.036, z + (z > 0 ? 0.050 : z < -1 ? -0.050 : 0.030), 0.548, 1.482, z);
        foreach (double z in new[] { -0.080, -0.790, -1.530 }) m.Rod("rackB", "chrome", 0.0095, 4, -0.548, 1.491, z, 0.548, 1.491, z);
        m.Rod("aerial", "dark", 0.004, 3, -0.838, 0.935, -2.020, -0.872, 1.180, -2.110);
    }

    // ------------------------------------------------------------------ front: an upright grille, beside it a dark ribbed panel with two round lamps, the amber round the corner
    static V3 Shell(double u, double y) { double top = 0.905 - 0.040 * u * u; y = Min(y, top); return v3(u * L(0.50, 0.325, 0.80, 0.363, 0.865, 0.370)(y), y, L(0.50, 2.170, 0.83, 2.158, 0.905, 2.136)(y) - 0.040 * u); }
    static V3 Lt(double x, double y) { return v3(x, y, L(0.345, 2.080, 0.766, 2.052, 0.838, 2.016)(x) + (0.70 - y) * L(0.766, 0.030, 0.838, 0.050)(x)); }
    public static readonly V3 LampA = Lt(0.667, 0.703) + new V3(0, 0, 0.012), LampB1 = Lt(0.475, 0.697) + new V3(0, 0, 0.012); public const double LampRa = 0.098, LampRb = 0.080;
    static List<V3[]> Bumper(double[][] st, double[][] sec, double slant)
    {
        // a section (y, how far in) along stations (x, z); the last one ends beside the wheel and leans
        var B = new List<V3[]>(); for (int i = 0; i < st.Length; i++) { double[] s = st[i]; double nx = s[2], nz = s[3], n = Sqrt(nx * nx + nz * nz); nx /= n; nz /= n; bool end = i == st.Length - 1; B.Add(Array.ConvertAll(sec, e => v3(Max(0, s[0] - nx * e[1]), e[0], end ? s[1] + (0.557 - e[0]) * slant : s[1] - nz * e[1]))); } return B;
    }
    static void Nose(Pc r, Pc m)
    {
        double[] gu = { 0, 0.5, 1 }; r.Net("grille", "grille", new List<double>(gu).ConvertAll(u => new[] { Shell(u, 0.95), Shell(u, 0.835), Shell(u, 0.52) }), v3(0, 0, 1), 1.7);
        r.Zip("grilleTop", "bumper", Array.ConvertAll(gu, u => Shell(u, 0.95)), new[] { hoodF[0] + v3(0, -0.002, 0.003), hoodF[1] + v3(0, -0.002, 0.003), hoodF[2] + v3(0, -0.002, 0.003) }, v3(0, 1, 0.3), 1.2);
        r.Flat("grilleSide", "bumper", v3(1, 0, 0), 1.2, Shell(1, 0.95), Shell(1, 0.835), Shell(1, 0.52), v3(0.345, 0.52, 2.075), v3(0.374, 0.818, 2.066), hoodF[2] + v3(0.002, -0.004, -0.010));
        r.Net("lampP", "ribbed", new List<V3[]> { new[] { Lt(0.366, 0.818), Lt(0.358, 0.700), Lt(0.348, 0.583) }, new[] { Lt(0.565, 0.818), Lt(0.565, 0.700), Lt(0.565, 0.583) }, new[] { Lt(0.766, 0.818), Lt(0.766, 0.700), Lt(0.766, 0.583) } }, v3(0, 0, 1), 1.6);
        foreach (int i in new[] { 0, 1 }) { V3 c = i == 0 ? LampA : LampB1, ax = v3(0.07, 0.03, 1); double R = i == 0 ? LampRa : LampRb; r.Spin(i == 0 ? "lampA" : "lampB", "lamp", c, ax, 14, true, 1.9, -0.020, R + 0.004, 0.008, R, 0.010, R - 0.011, 0.002, R - 0.014, 0.016, R * 0.5, 0.019, 0.0001); }
        r.Net("turn", "amber", new List<V3[]> { new[] { Lt(0.766, 0.818), Lt(0.766, 0.700), Lt(0.766, 0.583) }, new[] { Lt(0.838, 0.812) + v3(0, 0, 0), Lt(0.843, 0.706) + v3(0, 0, 0.004), Lt(0.838, 0.590) }, new[] { S(noseE[0]), S(noseE[1]), S(noseE[2]) } }, v3(1, 0, 1), 1.7);
        r.Flat("turnTop", "paint", v3(0, 1, 0.4), 0.8, G(2.045), Lt(0.838, 0.812), Lt(0.766, 0.818)); r.Net("chin", "paint", new List<V3[]> { new[] { Lt(0.348, 0.583), Lt(0.348, 0.500) }, new[] { Lt(0.565, 0.583), Lt(0.565, 0.500) }, new[] { Lt(0.766, 0.583), Lt(0.766, 0.500) }, new[] { Lt(0.838, 0.590), Lt(0.838, 0.505) }, new[] { S(noseE[2]), S(noseE[3]) } }, v3(0.3, 0, 1), 1.1);
        r.Zip("lampTop", "dark", new[] { v3(0.374, 0.818, 2.066), Lt(0.366, 0.818), Lt(0.565, 0.818), Lt(0.766, 0.818), G(2.045) }, new[] { v3(0.374, 0.790, 1.960), v3(0.600, 0.790, 1.960), v3(0.764, 0.812, 1.985) }, v3(0, 1, 0), 0.7);
        // bumper: a bright band, a thick black pad under it, that runs back to the wheel
        var st = new[] { new[] { 0, 2.268, 0, 1.0 }, new[] { 0.350, 2.254, 0.08, 1.0 }, new[] { 0.620, 2.212, 0.24, 0.97 }, new[] { 0.785, 2.138, 0.55, 0.83 }, new[] { 0.872, 2.030, 0.88, 0.47 }, new[] { 0.902, 1.920, 0.99, 0.10 }, new[] { 0.906, 1.782, 1.0, 0 } };
        var sec = new[] { new[] { 0.594, 0.080 }, new[] { 0.594, 0.040 }, new[] { 0.546, 0.014 }, new[] { 0.506, 0.006 }, new[] { 0.494, 0 }, new[] { 0.428, 0.002 }, new[] { 0.414, 0.018 }, new[] { 0.362, 0.046 }, new[] { 0.352, 0.110 } }; var D = Bumper(st, sec, 0.385);
        r.Net("bumperTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1] }), v3(0, 1, 0), 1.0); r.Net("bumperF", "bumper", D.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5], b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.1, 1), 1.4).Soft = 24; r.Flat("bumperEnd", "bumper", v3(0, 0, -1), 0.8, D[6]);
        r.Zip("bumperIn", "dark", new[] { Shell(0, 0.52), Shell(1, 0.52), v3(0.345, 0.52, 2.075), Lt(0.348, 0.520), Lt(0.565, 0.520), Lt(0.766, 0.520), Lt(0.838, 0.520), S(1.905, 0.520), S(1.850, 0.53) }, D.ConvertAll(b => b[0]).ToArray(), v3(0, 1, 0), 0.6);
        r.Net("chinLow", "under", new List<V3[]> { new[] { Shell(0, 0.520), v3(0, 0.34, 2.100), v3(0, Low0, 1.960) }, new[] { Lt(0.348, 0.500), v3(0.348, 0.34, 2.060), v3(0.348, Low0, 1.960) }, new[] { Lt(0.766, 0.500), v3(0.740, 0.36, 1.990), v3(WallX, Low0, 1.960) }, new[] { Lt(0.838, 0.505), v3(0.800, 0.40, 1.960), v3(WallX, Low0, 1.960) }, new[] { S(noseE[3]), S(noseE[3]), v3(WallX, Low0, 1.960) } }, v3(0, -0.3, 1), 0.5);
        r.Net("apron", "paint", D.ConvertAll(b => new[] { b[8] + v3(0, 0.004, 0), v3(b[8].x * 0.93, 0.325, b[8].z * 0.985), v3(b[8].x * 0.90, 0.330, b[8].z * 0.965) }).GetRange(0, 5), v3(0, -0.6, 1), 0.7);
    }

    // ------------------------------------------------------------------ back: corners with the lamps, sill under the door, bumper
    static V3 Co(double y) { return v3(L(0.42, 0.826, LampB, 0.834, 0.765, 0.848, Tm, 0.838, Belt, 0.790)(y), y, L(0.42, -2.420, LampB, -2.448, 0.765, -2.462, Tm, -2.418, Belt, -2.350)(y)); }
    static V3 Jm(double y) { return v3(Hx(y) - 0.010, y, ZE); }
    static void Tail(Pc r, Pc m)
    {
        Func<double, V3[]> row = y => new[] { J(y), Co(y), S(Ze(y), y) }; r.Net("cornerUp", "paint", new List<double> { Belt, Ts, Tm, LampT }.ConvertAll(y => row(y)), v3(0.4, 0, -1)); r.Net("tail", "tail", new List<double> { LampT, 0.690, 0.612, LampB }.ConvertAll(y => row(y)), v3(0.4, 0, -1), 1.9); r.Net("cornerLow", "paint", new List<double> { LampB, 0.420 }.ConvertAll(y => row(y)), v3(0.4, 0, -1));
        r.Flat("cornerTop", "paint", v3(0, 1, 0), 0.8, J(Belt), Co(Belt), S(Ze(Belt), Belt), F(-2.300, Belt), Post(5));
        // the side of the opening, seen when the door is up; the sill
        r.Net("jamb", "paint", new List<double> { 1.410, 1.372, 1.250, 1.140, 1.048, Belt, 0.880, 0.785, 0.560 }.ConvertAll(y => new[] { y < 0.9 ? J(y) : H(y), Hi(y) }), v3(-1, 0, -0.4), 0.8); r.Net("jambT", "paint", new List<double> { 0, 0.300, 0.440, 0.547 }.ConvertAll(x => { V3 a = x > 0.5 ? H(1.410) : HatchT(x); return new[] { a, x > 0.5 ? Hi(1.410) : HiT(x) }; }), v3(0, -1, -0.5), 0.8);
        Func<double, V3[]> sl = x => { double b = 0.055 * Pow(x / 0.705, 2) - 0.055; return new[] { v3(Min(x, 0.690), Rf, ZE), v3(x, 0.560, -2.440 + b * 0.5), v3(x, 0.554, -2.512 + b), v3(x, 0.480, -2.512 + b), v3(x, 0.420, -2.470 + b) }; };
        // a rubber seal all round the opening, against the door behind
        { var a = new List<V3> { HiT(0), HiT(0.300), HiT(0.440) }; foreach (double y in new[] { 1.410, 1.372, 1.250, 1.140, 1.048, Belt, 0.880, 0.785, 0.560 }) a.Add(Hi(y)); r.Net("seal", "gasket", a.ConvertAll(p => new[] { p + v3(0, 0, 0.004), p + (p.y > 1.375 ? v3(p.x > 0.5 ? -0.016 : 0, -0.022, -0.012) : p.y > Belt - 0.001 ? v3(-0.022, 0, p.y < Belt + 0.001 ? -0.030 : -0.012) : v3(Sm(J(p.y)).x + 0.004 - p.x, 0, Sm(J(p.y)).z + 0.004 - p.z)) }), v3(-0.6, -0.1, 0.8), 0.7); }
        r.Net("sillR", "paint", new List<V3[]> { sl(0), sl(0.38), sl(0.705) }, p => v3(0, p.z > -2.50 ? 1 : 0.1, -1)); { V3[] a = sl(0.705); r.Flat("sillEnd", "paint", v3(-1, 0, 0), 0.6, J(0.560), Hi(0.560), a[0], a[1], a[2]); r.Net("lowB", "under", new List<V3[]> { new[] { sl(0)[4], v3(0, Low1, -2.400) }, new[] { sl(0.38)[4], v3(0.38, Low1, -2.400) }, new[] { a[4], v3(WallX, Low1, -2.400) } }, v3(0, -1, 0), 0.5); r.Flat("lowC", "under", v3(0, -1, 0), 0.5, a[4], Co(0.42), S(Ze(0.42), 0.42), v3(WallX, Low1, -2.400)); }
        var st = new[] { new[] { 0, -2.690, 0, -1.0 }, new[] { 0.360, -2.682, 0.05, -1.0 }, new[] { 0.660, -2.652, 0.20, -0.98 }, new[] { 0.810, -2.586, 0.58, -0.81 }, new[] { 0.880, -2.480, 0.90, -0.43 }, new[] { 0.905, -2.300, 0.99, -0.10 }, new[] { 0.908, -2.000, 1.0, 0 } };
        var sec = new[] { new[] { 0.578, 0.120 }, new[] { 0.578, 0.034 }, new[] { 0.552, 0.012 }, new[] { 0.514, 0.004 }, new[] { 0.500, 0 }, new[] { 0.448, 0.002 }, new[] { 0.436, 0.016 }, new[] { 0.390, 0.034 }, new[] { 0.380, 0.130 } }; var D = Bumper(st, sec, -0.26);
        r.Net("bumperTopR", "bumper", D.ConvertAll(b => new[] { b[0], b[1] }), v3(0, 1, 0), 1.1); r.Net("bumperR", "bumper", D.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5], b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.1, -1), 1.4).Soft = 24; r.Flat("bumperEndR", "bumper", v3(0, 0, 1), 0.8, D[6]);
        r.Zip("bumperInR", "dark", new[] { sl(0)[3] + v3(0, 0.004, 0), sl(0.38)[3] + v3(0, 0.004, 0), J(0.510), Co(0.500), S(Ze(0.50), 0.500), S(-2.05, 0.500) }, D.ConvertAll(b => b[0]).ToArray(), v3(0, 1, 0), 0.6);
        r.Zip("bumperLowR", "under", D.ConvertAll(b => b[8]).ToArray(), new[] { sl(0)[4], sl(0.38)[4], sl(0.705)[4], Co(0.42), S(Ze(0.42), 0.42), S(-2.100, 0.390) }, v3(0, -1, 0), 0.5);
        r.Box("fog", "lamp", v3(0.730, 0.378, -2.600), v3(0.130, 0.062, 0.060), v3(0, -16, 0), "f", 1.0); m.Rod("tow", "under", 0.020, 5, 0, 0.350, -2.40, 0, 0.330, -2.700, 0, 0.352, -2.730); m.Spin("ball", "bumper", v3(0, 0.352, -2.728), v3(0, 1, 0), 8, false, 0.8, 0, 0.016, 0.018, 0.016, 0.028, 0.026, 0.046, 0.026, 0.060, 0.0001);
    }
    public static readonly V3 FuelAt = S(-2.007, 0.625), FuelHinge = S(-1.919, 0.625) + new V3(0.002, 0, 0);
    static void Filler(Pc m) { m.Spin("neck", "dark", FuelAt, v3(1, 0, 0), 10, true, 1.0, 0.0010, 0.060, 0.0014, 0.034, 0.0040, 0.032, 0.0046, 0.0001); }

    // ------------------------------------------------------------------ below: axles, arms, pipe, tank
    static void Under(Pc r, Pc m)
    {
        V3 dn = v3(0, -1, 0); r.Net("floorLow", "under", new List<V3[]> { new[] { v3(0, Low0, 0.985), v3(WallX, Low0, 0.985), v3(S(arF[10]).x - 0.080, Low0, 0.985) }, new[] { v3(0, Low0, -1.015), v3(WallX, Low0, -1.015), v3(S(arR[0]).x - 0.080, Low0, -1.015) } }, dn, 0.5);
        r.Net("floorRise", "under", new List<V3[]> { new[] { v3(0, Low0, -1.015), v3(0, Low1, -1.045) }, new[] { v3(WallX, Low0, -1.015), v3(WallX, Low1, -1.045) } }, v3(0, 0, -1), 0.4); r.Net("floorBack", "under", new List<V3[]> { new[] { v3(0, Low1, -1.045), v3(WallX, Low1, -1.045) }, new[] { v3(0, Low1, -2.400), v3(WallX, Low1, -2.400) } }, dn, 0.4);
        r.Rod("armF", "under", 0.024, 5, 0.610, 0.255, AxF + 0.10, 0.690, 0.225, AxF, 0.610, 0.255, AxF - 0.14); r.Rod("armTop", "under", 0.018, 5, 0.610, 0.470, AxF - 0.04, 0.690, 0.440, AxF); r.Rod("strut", "grey", 0.024, 6, 0.665, 0.260, AxF, 0.625, 0.640, AxF - 0.02); r.Rod("axleR", "under", 0.030, 6, 0.10, 0.300, AxR, 0.70, HubY, AxR); r.Rod("armR", "under", 0.030, 5, 0.520, 0.260, -1.02, 0.680, 0.270, AxR); r.Rod("shock", "grey", 0.026, 6, 0.560, 0.280, AxR - 0.10, 0.530, 0.400, AxR - 0.14);
        m.Spin("diffR", "under", v3(0, 0.300, AxR + 0.01), v3(0, 0, -1), 8, false, 0.5, -0.16, 0.05, -0.05, 0.09, 0.06, 0.10, 0.12, 0.06, 0.13, 0.0001); m.Rod("shaftR", "under", 0.026, 6, 0, 0.270, -1.00, 0, 0.300, -1.26);
        m.Box("tank", "under", v3(0, 0.345, -2.080), v3(0.90, 0.120, 0.46), v3(0, 0, 0), "u", 0.5); m.Rod("pipe", "under", 0.026, 6, 0.180, 0.205, 0.95, 0.180, 0.205, -0.95, 0.330, 0.230, -1.15, 0.420, 0.210, -1.40, 0.480, 0.250, -1.80, 0.560, 0.290, -2.45, 0.560, 0.290, -2.640); m.Spin("muffler", "under", v3(0.180, 0.200, -0.35), v3(0, 0, 1), 8, true, 0.5, -0.26, 0.03, -0.23, 0.070, 0.23, 0.070, 0.26, 0.03);
    }

    // ------------------------------------------------------------------ engine bay
    static void Bay(Pc r, Pc m)
    {
        const double fl = Low0 + 0.012; var E = new List<V3[]>(); var B = new List<V3[]>(); foreach (double z in zG) { V3 g = G(z); E.Add(new[] { g, v3(g.x - 0.006, g.y - 0.034, z) }); } E.Add(new[] { G(2.045), v3(0.756, 0.812, 2.030) }); r.Net("flange", "bay", E, v3(-1, 0, 0), 0.6);
        foreach (double z in new[] { WallZ, 1.10, 1.40, 1.70, 1.90, WallF }) { V3 g = G(Max(0.80, z)); B.Add(new[] { v3(g.x - 0.006, g.y - 0.034, z), v3(g.x - 0.040, Max(0.776, g.y - 0.050), z), v3(WallX + 0.055, 0.766, z), v3(WallX - 0.002, 0.740, z), v3(WallX - 0.002, fl, z) }); } r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8);
        m.Net("firewall", "bay", Wide(aH, a => { V3 p = a > 4.9 ? G(0.80) + v3(-0.006, 0, 0) : HoodP(0, a) + v3(0, -0.002, -0.004); double x = Min(p.x, 0.742); return new[] { p + v3(0, -0.034, 0), p + v3(0, -0.044, a > 4.9 ? -0.010 : -0.030), v3(x, 0.880, WallZ), v3(Min(x, a > 4 ? 0.70 : x), 0.760, WallZ), v3(Min(x, WallX), fl, WallZ) }; }), v3(0, 0.2, 1), 0.8);
        // the wall in front that carries the radiator
        B = new List<V3[]>(); foreach (double x in new[] { 0, 0.190, 0.372, 0.376, 0.600, 0.764 }) { bool g = x < 0.374; double y = g ? 0.826 : 0.790; B.Add(new[] { v3(Min(x, WallX), fl, WallF), v3(x, y, WallF), g ? Shell(x / 0.372, 0.95) + v3(0, -0.014, -0.014) : x > 0.7 ? v3(0.764, 0.812, 1.985) : v3(x, 0.790, WallF + 0.004) }); } r.Net("support", "bay", B, v3(0, 0.4, -1), 0.8);
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, fl, WallZ), v3(WallX, fl, WallZ) }, new[] { v3(0, fl, WallF), v3(WallX, fl, WallF) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, Low0, 0.985), v3(WallX, Low0, 0.985) }, new[] { v3(0, Low0, 1.960), v3(WallX, Low0, 1.960) } }, v3(0, -1, 0), 0.4);
    }

    // ------------------------------------------------------------------ doors
    static V3 Cd(double z, double y) { return v3(S(z, y).x - 0.060, y, z); }
    /// <summary>The front edge of the panel inside the front door.</summary>
    static double Zd(double y) { return Min(0.625, Cf(y) - 0.040); }
    static readonly double[] yc5 = { 0.335, 0.480, 0.680, 0.800, Ts };
    static V3[] DnF() { V3[] n = F(dA, 0.055); n[0] = F(0.625, Belt, 0.055); n[1] = F(0.560, 0.985, 0.055); n[2].z -= 0.018; n[3].z -= 0.016; n[4].z -= 0.012; return n; }
    static V3[] DnR() { return F(dR, 0.055); }
    static void Doors()
    {
        var f = new Pc("doorR"); var g = new Pc("doorBR"); V3[] nF = DnF(), nR = DnR();
        // outside: the skin from cut to cut, the bright ledge under the window, its frame
        Action<Pc, string, Func<double, double>, Func<double, double>> skin = (p, n, a, b) => { var K = new List<V3[]>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) K.Add(Array.ConvertAll(yl, y => S(a(y) + (b(y) - a(y)) * t, y))); p.Net(n, "paint", K, v3(1, 0.1, 0)).Soft = 25; }; skin(f, "doorF", Cf, Cb); skin(g, "doorB", Cb, Cc);
        Action<Pc, double[], double[], V3[], double, double> upper = (p, da, ia, n, z0, z1) =>
        {
            V3[] d = F(da), i = F(ia, 0.008), w = F(ia, 0.045); int nd = d.Length, ni = i.Length, sh = nd - ni; double m1 = ia[0] + (ia[ia.Length - 2] - ia[0]) * 0.35, m2 = ia[0] + (ia[ia.Length - 2] - ia[0]) * 0.68; const double yi = 0.9875; V3 a1 = F(m1, yi, 0.008), a2 = F(m2, yi, 0.008);
            var lo = new List<V3>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) lo.Add(S(z0 + (z1 - z0) * t, Belt)); var hi = new List<V3>(); if (sh == 1) { hi.Add(d[0]); hi.Add(d[1]); } else hi.Add(d[0]); hi.Add(i[0]); hi.Add(a1); hi.Add(a2); hi.Add(i[ni - 1]); hi.Add(d[nd - 1]); p.Zip("doorSill", "chrome", lo.ToArray(), hi.ToArray(), v3(0.3, 1, 0));
            var o = new V3[ni]; Array.Copy(d, sh, o, 0, ni); var nn = new V3[ni]; Array.Copy(n, sh, nn, 0, ni); p.Net("doorFrame", "paint", Pairs(o, i), v3(1, 0.2, 0));
            { var a = new List<V3>(i) { a2, a1, i[0] }; var b = new List<V3>(w) { F(m2, yi, 0.045), F(m1, yi, 0.045), w[0] }; p.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), q0 => v3(0, 1.17 - q0.y, (ia[0] + ia[ia.Length - 2]) / 2 - q0.z), 0.7); }
            p.Net("frameIn", "trimin", Pairs(w, nn), v3(-1, -0.2, 0), 0.8); if (sh == 1) p.Flat("frameFoot", "trimin", v3(-1, 0, 0), 0.6, w[0], n[1], n[0]);
            // the panel inside: leather with an armrest and a strip of wood, painted
            var K = new List<V3[]>(); double[] tt = { 0, 0.35, 0.68, 1 }; for (int c = 0; c < 4; c++) { double t = tt[c]; Func<double, double> zz = y => { double a = sh == 1 ? Zd(y) : Cb(y), b = sh == 1 ? Cb(y) : Cc(y); return a + (b - a) * t; }; var l = new List<V3>(); foreach (double y in yc5) l.Add(Cd(zz(y), y)); l.Add(c == 0 ? n[0] : c == 3 ? n[nd - 1] : F(zz(Belt), Belt, 0.055)); l.Add(c == 0 ? w[0] : c == 3 ? w[ni - 1] : F(c == 1 ? m1 : m2, yi, 0.045)); K.Add(l.ToArray()); } p.Net(sh == 1 ? "cardF" : "cardB", "card", K, v3(-1, 0.1, 0), 1.2);
        };
        upper(f, dA, iA, nF, 0.690, Db); upper(g, dR, iR, nR, Db, Dc);
        // the post of the small window in the rear door
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.013 : 0.030; g.Flat(k > 0 ? "vent" : "ventIn", k > 0 ? "chrome" : "gasket", v3(k, 0.3 * k, 0), F(-0.905, 0.9885, dv), F(-0.930, 0.9885, dv), F(-0.932, 1.363, dv), F(-0.907, 1.363, dv)); }
        f.Box("armF", "vinyl", v3(0.800, 0.690, 0.010), v3(0.080, 0.055, 0.420), v3(0, 0, 0), "r", 0.9); g.Box("armB", "vinyl", v3(0.800, 0.690, -0.700), v3(0.080, 0.055, 0.340), v3(0, 0, 0), "r", 0.9);
        f.Box("handleF", "chrome", S(-0.149, 0.845) + v3(0.010, 0, 0), v3(0.026, 0.028, 0.200), v3(0, 0, -6), "l", 1.3); g.Box("handleB", "chrome", S(-1.108, 0.845) + v3(0.010, 0, 0), v3(0.026, 0.028, 0.200), v3(0, 0, -6), "l", 1.3);
        V3 mc = MirrorAt; f.Box("mirror", "chrome", mc, v3(0.180, 0.118, 0.095), v3(0, 8, 0), "b", 1.1, 0.88); f.Box("mirrorB", "glassy", mc + v3(0.003, 0, -0.045), v3(0.164, 0.102, 0.010), v3(0, 8, 0), "f", 1.5); f.Box("mirrorArm", "dark", v3(0.798, 1.002, 0.500), v3(0.060, 0.060, 0.090), v3(0, 0, 0), "", 0.8);
        Low["doorR"] = f; Low["doorBR"] = g; Low["doorL"] = f.Other("doorL"); Low["doorBL"] = g.Other("doorBL");
    }
    public static readonly V3 MirrorAt = new V3(0.888, 1.036, 0.475);

    // ------------------------------------------------------------------ hood and the door behind
    static V3 Sm(V3 p) { return v3(p.x * 0.955, p.y - (p.y > 1.2 ? 0.026 * Min(1, (p.y - 1.2) / 0.15) : 0) + (p.y < 0.6 ? 0.012 : 0), p.z + (p.y > 1.39 ? -0.012 : 0.046)); }
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(4, a) + v3(0, -0.010, -0.003), fold2 = a => HoodP(4, a) + v3(0, -0.012, -0.050);
        h.Net("hood", "paint", Wide(aH, a => { var l = new V3[5]; for (int k = 0; k < 5; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.S[0].Soft = 22; h.Net("lip", "paint", Wide(aH, a => new[] { HoodP(4, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.962, p.y - 0.032, p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 2, 3, 5 }; h.Net("hoodIn", "hoodin", Wide(al, a => new[] { hu(0, a), hu(1, a), hu(2, a), hu(3, a) }), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(3, a)), Row(aH, fold2), dn, 0.8);
        h.Zip("rimB", "dark", Row(aH, a => HoodP(0, a)), Row(al, a => hu(0, a)), v3(0, 0, -1), 0.6); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); h.Zip("rimS", "dark", new[] { w(HoodP(0, 5)), w(HoodP(1, 5)), w(HoodP(2, 5)), w(HoodP(3, 5)), w(HoodP(4, 5)), w(fold1(5)) }, new[] { w(hu(0, 5)), w(hu(1, 5)), w(hu(2, 5)), w(hu(3, 5)), w(fold2(5)) }, v3(s, 0, 0), 0.6); } Low["hood"] = h;

        // the door behind: the sheet below with its fold, the frame round the window, a panel inside
        var g = new Pc("t"); double[] gy = { Belt, 0.880, 0.785, 0.765, 0.556 }; Func<double, double, V3> P = (k, y) => k > 0.9 ? H(y) + v3(-0.002, 0, 0) : Hp(k * 0.75, y); double[] ks = { 0, 0.5, 1 };
        g.Net("gate", "trunkface", new List<double>(ks).ConvertAll(k => Array.ConvertAll(gy, y => P(k, y))), v3(0, 0.1, -1), 1.2).Soft = 25;
        V3 t0 = v3(0, 0, -0.004); V3[] w0 = RearE(0.012, 0), wi = RearE(0, 0.006), w1 = RearE(0, 0.046), side = { H(Belt), H(1.048), H(1.140), H(1.250), H(1.372), H(1.410) }, top = { HatchT(0.440) + t0, HatchT(0.300) + t0, HatchT(0) + t0 };
        var e = new List<V3> { P(0, Belt), P(0.5, Belt) }; e.AddRange(side); e.AddRange(top); g.Zip("gateUp", "paint", w0, e.ToArray(), v3(0, 0.6, -1)); g.Net("trimR", "chrome", Pairs(wi, w0), v3(0, 0.4, -1), 1.0); g.Net("windowIn", "gasket", Pairs(wi, w1), p => v3(-p.x, 1.195 - p.y, 0), 0.7);
        g.Zip("gateInUp", "trimin", w1, Array.ConvertAll(e.ToArray(), Sm), v3(0, -0.5, 1), 0.8); g.Net("gateIn", "gatein", new List<double>(ks).ConvertAll(k => Array.ConvertAll(new[] { Belt, 0.785, 0.556 }, y => Sm(P(k, y)))), v3(0, 0, 1), 1.0);
        { var a = new List<V3> { P(0, 0.556), P(0.5, 0.556), P(1, 0.556), P(1, 0.765), P(1, 0.785), P(1, 0.880) }; a.AddRange(side); a.AddRange(top); g.Net("rimH", "dark", Pairs(a.ToArray(), Array.ConvertAll(a.ToArray(), Sm)), p => v3(p.x > 0.5 ? 1 : 0, p.y < 0.58 ? -1 : p.y > 1.38 ? 1 : 0, 0), 0.6); }
        var t = new Pc("trunk"); t.Put(g); t.Put(g.Other("trunkL")); t.Box("plateR", "plate", Hp(0, 0.640) + v3(0, 0, -0.006), v3(0.306, 0.152, 0.014), v3(-3, 0, 0), "f", 1.6); t.Box("lock", "chrome", Hp(0, 0.752) + v3(0, 0, -0.006), v3(0.040, 0.030, 0.018), v3(0, 0, 0), "f", 1.0);
        { V3 a = Hp(-0.300, 1.012, -0.012), b = Hp(0, 1.030, -0.014), c = Hp(0.170, 1.018, -0.012); t.Rod("wiperR", "dark", 0.007, 3, a.x, a.y, a.z, b.x, b.y, b.z); t.Rod("wiperRA", "dark", 0.008, 3, (a.x + b.x) / 2, 1.026, (a.z + b.z) / 2 - 0.008, c.x, c.y, c.z); } Low["trunk"] = t;
    }
    public static readonly V3 HoodHinge = v3(0, 0.985, 0.810), HatchHinge = v3(0, 1.428, -2.010);

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a flat light disc, its ring of slots is painted
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.9, 0.095, 0.314, 0.106, 0.266, 0.099, 0.212, 0.093, 0.203, 0.088, 0.186, 0.099, 0.146, 0.104, 0.060, 0.104, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.095, 0.314, 0.095, 0.314); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.7, 0.095, 0.314, 0.102, 0.250, 0.030, 0.185, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Pc p = new Pc("glass_front") { Glass = true, Soft = 60 }; p.Net("glass_front", "glass", Wide(uW, u => new[] { Shield(u, -0.012), Shield(u, 0.5), Shield(u, 1.012) }), v3(0, 0.4, 1)); foreach (Sh s in p.S) for (int i = 0; i < s.P.Count; i++) s.P[i] = v3(s.P[i].x * 1.006, s.P[i].y - 0.001, s.P[i].z - 0.003); Low["glass_front"] = p;
        p = new Pc("glass_rear") { Glass = true, Soft = 60 }; { V3[] a = RearE(0.006, 0.011); p.Net("glass_rear", "glass", new List<V3[]> { new[] { M(a[2]), M(a[3]) }, new[] { M(a[1]), M(a[4]) }, new[] { M(Mix(a[0], a[1], 0.5)) + v3(0, 0, -0.010), M(Mix(a[5], a[4], 0.5)) + v3(0, 0, -0.008) }, new[] { a[0], a[5] }, new[] { Mix(a[0], a[1], 0.5) + v3(0, 0, -0.010), Mix(a[5], a[4], 0.5) + v3(0, 0, -0.008) }, new[] { a[1], a[4] }, new[] { a[2], a[3] } }, v3(0, 0.4, -1)); } Low["glass_rear"] = p;
        Func<string, double[], double, Pc> pane = (n, a, d) => { var g = new Pc(n) { Glass = true, Soft = 60 }; var o = new List<V2>(); a = Shrink(a, -0.008); for (int i = 0; i < a.Length; i += 2) o.Add(q(a[i], a[i + 1])); g.Face(n.Substring(0, n.Length - 1), "glass", o, null, e => F(e.x, e.y, d), v3(1, 0.1, 0)); return g; };
        Low["glass_doorR"] = pane("glass_doorR", iA, 0.020); Low["glass_doorL"] = Low["glass_doorR"].Other("glass_doorL"); Low["glass_doorBR"] = pane("glass_doorBR", iR, 0.020); Low["glass_doorBL"] = Low["glass_doorBR"].Other("glass_doorBL"); Low["glass_quarterR"] = pane("glass_quarterR", Shrink(wA, 0.020), 0.012); Low["glass_quarterL"] = Low["glass_quarterR"].Other("glass_quarterL");
        // lid of the filler on the right: a rounded square
        var fu = new Pc("fuel"); Func<double, double, double, V3> at = (dz, dy, d) => S(-2.007 + dz, 0.625 + dy) + v3(d, 0, 0); double a1 = 0.086, b1 = 0.069, cc = 0.016; double[] ring = { a1, b1 - cc, a1 - cc, b1, -a1 + cc, b1, -a1, b1 - cc, -a1, -b1 + cc, -a1 + cc, -b1, a1 - cc, -b1, a1, -b1 + cc }; var u8 = new V3[8]; var l8 = new V3[8]; for (int i = 0; i < 8; i++) { u8[i] = at(ring[i * 2], ring[i * 2 + 1], 0.0085); l8[i] = at(ring[i * 2], ring[i * 2 + 1], 0.0062); }
        fu.Flat("fuel", "paint", v3(1, 0, 0), 1.3, u8); fu.Flat("fuelIn", "dark", v3(-1, 0, 0), 0.7, l8); fu.Net("fuelRim", "dark", Pairs(Closed(u8), Closed(l8)), k => v3(0, k.y - 0.625, k.z + 2.007), 0.5); Low["fuel"] = fu;
    }
}
