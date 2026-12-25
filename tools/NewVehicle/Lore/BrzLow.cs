using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The short off-roader of 1970 with its removable hard top, in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class Brz
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.321, AxR = -1.321, HubY = 0.420, HubX = 0.780, Belt = 1.345, Ts = 1.245, Df = 0.62, Dr = -0.40, WallZ = 0.800, WallF = 1.985, WallX = 0.605, Low0 = 0.535, Low1 = 0.700;
    public static readonly V3 SteerAt = new V3(-0.410, 1.222, 0.185), SteerAxis = new V3(0, 0.6000, -0.8000);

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

    // ------------------------------------------------------------------ the sides, measured. Lines that run along the car: the bright trim (Ty), the wooden strip between Tu and Tl
    static readonly Func<double, double> W = L(-2.33, 0.945, -1.60, 0.948, Dr, 0.938, Df, 0.928, 1.0, 0.925, 1.60, 0.915, 1.985, 0.900), Pf = L(0.535, -0.030, 0.60, -0.012, 0.70, 0, 1.06, 0.002, 1.15, -0.004, Ts, -0.030, Belt, -0.072);
    public static readonly Func<double, double> Ty = L(-2.33, 1.173, -1.32, 1.161, Dr, 1.150, Df, 1.134, 1.28, 1.119, 1.985, 1.086), Tu = L(-2.344, 0.816, -0.944, 0.796, 0.605, 0.774, 1.743, 0.742, 1.985, 0.742), Tl = L(-2.349, 0.733, -0.912, 0.717, 0.606, 0.695, 1.755, 0.654, 1.985, 0.653);
    static V3 S(double z, double y, double d = 0) { return v3(W(z) + Pf(y) - d, y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 St(double z) { return S(z, Ty(z)); }
    /// <summary>The side over the belt: door frames and hard top, leaning in; d = how far in.</summary>
    static readonly Func<double, double> Tp = L(0.62, -0.030, 0.30, -0.020, Dr, -0.008, -1.80, 0.010, -2.25, 0.006);
    static V3 F(double z, double y, double d = 0) { return v3(0.832 + Tp(z) - 0.165 * (y - Belt) - 0.55 * Pow(Max(0, y - 1.765), 1.5) - 0.058 * Max(0, Min(1, (-1.70 - z) / 0.28)) * Max(0, Min(1, (y - 1.50) / 0.28)) - d, y, z); }
    static V3[] F(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = F(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // the door over the belt, from its front corner over the top to its rear corner; the edge of its window belongs to points 1 to 11
    static readonly double[] dA = { Df, Belt, 0.545, 1.372, 0.440, 1.505, 0.335, 1.640, 0.245, 1.757, 0.200, 1.795, -0.020, 1.803, -0.290, 1.800, -0.365, 1.770, -0.397, 1.700, -0.399, 1.52, Dr, Belt },
        iA = { 0.490, 1.375, 0.390, 1.505, 0.290, 1.635, 0.205, 1.742, 0.178, 1.772, -0.020, 1.778, -0.270, 1.773, -0.325, 1.745, -0.347, 1.690, -0.347, 1.52, -0.347, 1.375 };
    /// <summary>The window of the hard top, once round from its lower front corner.</summary>
    static readonly double[] wA = { -0.565, 1.384, -0.523, 1.418, -0.510, 1.733, -0.548, 1.772, -1.100, 1.769, -1.625, 1.761, -1.690, 1.733, -1.795, 1.442, -1.768, 1.396, -1.150, 1.390 };
    public static readonly V2[] arF = { q(1.756, 0.585), q(1.734, 0.744), q(1.678, 0.859), q(1.567, 0.957), q(1.437, 1.003), q(1.243, 1.006), q(1.092, 0.974), q(0.986, 0.888), q(0.910, 0.772), q(0.880, 0.671), q(0.840, 0.540) };
    public static readonly V2[] arR = { q(-0.885, 0.540), q(-0.914, 0.673), q(-0.944, 0.783), q(-1.014, 0.889), q(-1.118, 0.960), q(-1.267, 0.988), q(-1.416, 0.995), q(-1.544, 0.976), q(-1.641, 0.925), q(-1.709, 0.840), q(-1.744, 0.753), q(-1.777, 0.605) };
    /// <summary>The rear end of the side: over the bumper up to the belt; and of the hard top, that leans forward.</summary>
    static readonly V2[] End = { q(-2.285, 0.660), q(-2.293, 0.753), q(-2.299, 0.822), q(-2.305, 0.950), q(-2.290, 1.165), q(-2.270, Ts), q(-2.238, Belt) };
    static readonly Func<double, double> Ez = L(Belt, -2.238, 1.52, -2.143, 1.70, -2.034, 1.800, -1.965);

    // ------------------------------------------------------------------ hood: k along the car, a from the middle (0) to its edge (1). G = the gap beside it
    static readonly double[] hz = { 0.835, 1.20, 1.55, 1.80, 1.92, 2.005, 2.066 }, he = { 0.835, 1.20, 1.55, 1.80, 1.925, 1.988, 2.045 }, hc = { 1.322, 1.315, 1.301, 1.279, 1.258, 1.217, 1.177 }, aH = { 0, 0.45, 0.78, 0.92, 1 };
    static readonly Func<double, double> Gx = L(0.835, 0.866, 1.50, 0.862, 1.80, 0.856, 1.985, 0.845, 2.045, 0.829), Gy = L(0.835, 1.250, 1.33, 1.226, 1.65, 1.221, 1.93, 1.205, 1.988, 1.186, 2.045, 1.158), Drop = L(0, 0, 0.45, 0.05, 0.78, 0.22, 0.92, 0.52, 1, 1);
    static V3 G(double z) { return v3(Gx(z), Gy(z), z); }
    static V3 HoodP(int k, double a) { double x = Gx(he[k]) - 0.004, y = Gy(he[k]) + 0.002; return v3(x * a, hc[k] - (hc[k] - y) * Drop(a) + 0.005 * Max(0, 1 - a / 0.06), hz[k] + (he[k] - hz[k]) * a * a); }
    static V3 P1(double z) { return z < 0.7 ? S(Df, Ts) : Mix(G(z), St(z), 0.42) + v3(0.016, 0.012, 0); }

    // ------------------------------------------------------------------ windshield, rear window, roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1 };
    static V3 Shield(double u, double t)
    {
        double e = Max(0, u - 1); u = Min(1, u); V3 a = v3(L(0, 0, 0.35, 0.300, 0.70, 0.580, 1, 0.768)(u), L(0, 1.374, 0.70, 1.377, 1, 1.388)(u), L(0, 0.715, 0.35, 0.707, 0.70, 0.682, 1, 0.640)(u)), b = v3(L(0, 0, 0.35, 0.280, 0.70, 0.545, 1, 0.708)(u), L(0, 1.806, 0.35, 1.805, 0.70, 1.797, 1, 1.780)(u), L(0, 0.415, 0.35, 0.409, 0.70, 0.392, 1, 0.362)(u));
        return a + (b - a) * t + v3(e * 0.72, 0, -e * 0.45);
    }
    /// <summary>The edge of the windshield, right half: 0..3 below from the middle, 3..6 up the side, 6..9 above to the middle; wide = with its rubber.</summary>
    static V3[] ShieldE(bool wide)
    {
        double[] ut = { 0, 0, 0.35, 0, 0.70, 0, 1, 0, 1, 0.34, 1, 0.68, 1, 1, 0.70, 1, 0.35, 1, 0, 1 }; var o = new V3[10];
        for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; if (wide) { if (i <= 3) t = -0.042; if (i >= 6) t = 1.036; if (i >= 3 && i <= 6) u = 1.032; } o[i] = Shield(u, t) + (wide ? v3(0, 0.003, 0.003) : v3(0, 0, 0)); } return o;
    }
    /// <summary>The face of the rear gate of the hard top, a little round from side to side.</summary>
    static V3 Rp(double x, double y, double d = 0) { return v3(x, y, Ez(y) - 0.036 * (1 - Pow(Min(1, Abs(x) / 0.83), 2)) + d); }
    static readonly double[] rW = { 0, 1.408, 0.600, 1.408, 0.664, 1.442, 0.622, 1.702, 0.580, 1.744, 0, 1.749 };
    static V3[] RearE(double k, double d) { var o = new V3[rW.Length / 2]; for (int i = 0; i < o.Length; i++) { double x = rW[i * 2], y = rW[i * 2 + 1]; o[i] = Rp(x * (1 + k / 0.64), 1.578 + (y - 1.578) * (1 + k / 0.17), d); } return o; }

    static readonly double[] rz = { 0.392, 0.200, -0.020, -0.290, -1.100, -1.700 };      // rows of the roof; the last one is its rear edge
    static readonly Func<double, double> Yc = L(0.392, 1.848, 0.300, 1.866, 0.200, 1.877, -0.020, 1.888, -0.290, 1.896, -1.100, 1.907, -1.700, 1.904), Yr = L(0.200, 1.795, -0.020, 1.803, -0.290, 1.800, -1.100, 1.812, -1.700, 1.807);
    static V3[] RoofRow(int i)
    {
        if (i == 0) return new[] { v3(0, 1.848, 0.396), v3(0.365, 1.847, 0.388), v3(0.590, 1.841, 0.366), v3(0.690, 1.822, 0.330), F(0.245, 1.757) };
        if (i == 6) return new[] { v3(0, 1.842, -2.006), v3(0.365, 1.841, -2.002), v3(0.560, 1.838, -1.990), v3(0.655, 1.824, -1.972), F(-1.965, 1.800) };
        double z = rz[i], c = Yc(z); return new[] { v3(0, c, z), v3(0.365, c - 0.007, z), v3(0.590, c - 0.024, z), v3(0.690, c - 0.052, z), F(z, Yr(z)) };
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cab(r, m); Nose(r, m); Tail(r, m); Under(r, m); Bay(r, m);
        var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static readonly double[] zF = { Df, 0.835, 1.20, 1.55, 1.80, 1.93, 1.985 };
    static void Sides(Pc r)
    {
        // over the bright trim: fender with its shoulder, and the rear side up to the belt
        var K = new List<V3[]>(); foreach (double z in zF) K.Add(new[] { St(z), P1(z), z < 0.7 ? S(Df, Belt) : G(z) }); K.Add(new[] { St(1.985), v3(0.880, 1.134, 2.012), G(2.045) }); r.Net("fenderUp", "paint", K, v3(1, 0.6, 0));
        K = new List<V3[]>(); foreach (double z in new[] { Dr, -1.0, -1.65 }) K.Add(new[] { St(z), S(z, Ts), S(z, Belt) }); K.Add(new[] { S(End[4]), S(End[5]), S(End[6]) }); r.Net("quarterUp", "paint", K, v3(1, 0.3, 0));
        r.Net("ledge", "paint", new List<double> { Dr, -1.0, -1.65, End[6].x }.ConvertAll(z => new[] { S(z, Belt), F(z, Belt) }), v3(0, 1, 0), 0.8);
        // under it: one sheet with the hole for the wheel in front, one behind
        var o = new List<V2>(); foreach (double z in zF) o.Add(q(z, Ty(z))); o.Add(q(1.985, 0.950)); o.Add(q(1.983, 0.805)); o.Add(q(1.975, 0.745)); o.Add(q(1.955, 0.600)); o.Add(q(1.883, 0.574)); o.AddRange(arF); o.Add(q(Df, 0.545)); o.Add(q(Df, 0.70)); r.Face("fenderLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        o = new List<V2> { q(Dr, Ty(Dr)), q(Dr, 0.70), q(Dr, 0.550) }; o.AddRange(arR); o.Add(q(-2.163, 0.629)); for (int i = 0; i < 5; i++) o.Add(End[i]); o.Add(q(-1.65, Ty(-1.65))); o.Add(q(-1.0, Ty(-1.0))); r.Face("quarterLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        // the edge below, between the wheels; the houses of the wheels
        K = new List<V3[]>(); foreach (V2 p in new[] { arF[10], q(Df, 0.545), q(0.10, 0.547), q(Dr, 0.550), arR[0] }) { V3 a = S(p); K.Add(new[] { a, v3(a.x - 0.035, Low0 - 0.004, p.x), v3(a.x - 0.080, Low0, p.x) }); } r.Net("sill", "under", K, v3(0.3, -1, 0), 0.7);
        foreach (int e in new[] { 0, 1 })
        {
            V2[] a = e == 0 ? arF : arR; double cz = e == 0 ? AxF : AxR; K = new List<V3[]>(); var l = new List<V3>(); foreach (V2 p in a) { V3 s = S(p), n = v3(0.620, p.y + 0.012, p.x); K.Add(new[] { s, s + v3(-0.022, 0.004, 0), n }); l.Add(n); } if (e == 0) { l.Add(v3(0.620, Low0, 0.840)); l.Add(v3(0.620, Low0, 1.756)); } else { l[1] = v3(0.620, Low1, -0.918); l[11] = v3(0.620, Low1, -1.758); l.RemoveAt(0); } r.Net(e == 0 ? "houseF" : "houseR", "under", K, p => v3(0, 0.3 - p.y, cz - p.z), 0.7); r.Flat(e == 0 ? "houseFIn" : "houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray());
        }
        // what closes the sides below, before the front wheel and behind the rear one
        r.Net("lowF", "under", new List<V3[]> { new[] { S(arF[0]), v3(0.620, 0.597, 1.756) }, new[] { S(1.883, 0.574), v3(0.620, 0.560, 1.883) }, new[] { S(1.955, 0.600), v3(0.620, Low0, 1.985) } }, v3(0, -1, 0), 0.5);
        r.Net("lowR", "under", new List<V3[]> { new[] { S(arR[11]), v3(0.620, 0.617, -1.777) }, new[] { S(-2.163, 0.629), v3(0.620, 0.680, -2.163) }, new[] { S(End[0]), v3(0.620, Low1, -2.285) } }, v3(0, -1, 0), 0.5);
        foreach (int e in new[] { 0, 1 }) { V3 p = S(e == 0 ? arF[10] : arR[0]); double z = e == 0 ? 0.840 : -0.885; r.Flat("lowE", "under", v3(0, 0, e == 0 ? 1 : -1), 0.5, v3(0.620, Low0, z), v3(p.x - 0.080, Low0, z), v3(p.x - 0.035, Low0 - 0.004, z), p, v3(0.620, 0.552, z)); }
        r.Flat("lowS", "under", v3(1, 0, 0), 0.5, v3(0.620, Low0, 1.756), v3(0.620, Low0, 1.985), v3(0.620, 0.560, 1.883), v3(0.620, 0.597, 1.756)); r.Flat("lowT", "under", v3(-1, 0, 0), 0.5, v3(0.620, 0.617, -1.777), v3(0.620, 0.680, -2.163), v3(0.620, Low1, -2.285), v3(0.620, Low1, -1.758));
        // side of the hard top round its window, and the rubber of the window
        V3[] w = F(wA), wi = F(Shrink(wA, 0.020), 0.012); r.Zip("hardSide", "roof", Closed(w), Closed(new[] { F(-0.55, Belt), F(Dr, Belt), F(-0.399, 1.52), F(-0.397, 1.700), F(-0.365, 1.770), F(-0.290, 1.800), F(-1.100, 1.812), F(-1.700, 1.807), F(-1.965, 1.800), F(-2.034, 1.700), F(-2.143, 1.52), F(-2.238, Belt), F(-1.65, Belt), F(-1.0, Belt) }), v3(1, 0.1, 0)); r.Net("gasketS", "gasket", Pairs(Closed(wi), Closed(w)), v3(1, 0.1, 0), 0.8);
    }
    static V3[] Closed(V3[] a) { var o = new List<V3>(a); o.Add(a[0]); return o.ToArray(); }
    /// <summary>The same outline, drawn in by a width.</summary>
    static double[] Shrink(double[] a, double by) { double z0 = 1e9, z1 = -1e9, y0 = 1e9, y1 = -1e9; for (int i = 0; i < a.Length; i += 2) { z0 = Min(z0, a[i]); z1 = Max(z1, a[i]); y0 = Min(y0, a[i + 1]); y1 = Max(y1, a[i + 1]); } var o = new double[a.Length]; for (int i = 0; i < a.Length; i += 2) { double cz = (z0 + z1) / 2, cy = (y0 + y1) / 2; o[i] = cz + (a[i] - cz) * (1 - 2 * by / (z1 - z0)); o[i + 1] = cy + (a[i + 1] - cy) * (1 - 2 * by / (y1 - y0)); } return o; }

    // ------------------------------------------------------------------ cowl, pillars, roof, rear gate of the hard top
    static void Cab(Pc r, Pc m)
    {
        V3[] d = F(dA), g = ShieldE(false), o = ShieldE(true); { var a = new List<V3> { G(0.835) }; for (int i = 3; i >= 0; i--) a.Add(HoodP(0, aH[i]) + v3(0, -0.002, -0.007)); a.Add(M(a[3])); a.RemoveAt(a.Count - 1); r.Zip("cowl", "paint", a.ToArray(), new[] { S(Df, Belt), d[0], o[3], o[2], o[1], o[0] }, v3(0.1, 1, 0.3)); }
        r.Net("cowlEdge", "dark", new List<double>(aH).ConvertAll(a => { V3 p = a > 0.99 ? G(0.835) : HoodP(0, a) + v3(0, -0.002, -0.007); return new[] { p, p + v3(a > 0.99 ? -0.003 : 0, -0.034, 0.003) }; }), v3(0, 0, 1), 0.7);
        r.Zip("pillarF", "paint", new[] { o[3], o[4], o[5], o[6] }, new[] { d[0], d[1], d[2], d[3], d[4] }, v3(0.6, 0.3, 1)); var R = new List<V3[]>(); for (int i = 0; i < 7; i++) R.Add(RoofRow(i)); r.Zip("header", "paint", new[] { o[6], o[7], o[8], o[9] }, new[] { R[0][4], R[0][3], R[0][2], R[0][1], R[0][0] }, v3(0, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(g, o), v3(0, 0.4, 1), 0.8);
        r.Net("roof", "roof", R, v3(0, 1, 0)).Way(90);
        // over the door the roof's edge runs from the pillar to the hard top
        r.Zip("roofLip", "roof", new[] { R[0][4], R[1][4] }, new[] { d[4], d[5] }, v3(1, 0.5, 0));
        V3[] w = RearE(0.020, 0), wi = RearE(0, 0.008); r.Zip("gateUp", "roof", w, new[] { Rp(0, Belt), Rp(0.42, Belt), F(-2.238, Belt), F(-2.143, 1.52), F(-2.034, 1.700), R[6][4], R[6][3], R[6][2], R[6][1], R[6][0] }, v3(0, 0.3, -1)); r.Net("gasketR", "gasket", Pairs(wi, w), v3(0, 0.3, -1), 0.8);
        // grid of the air for the cabin is painted; wipers, hinges and handle of the gate
        foreach (double x in new[] { -0.62, 0.02 }) { V3 a = Shield(Abs(x) / 0.80, 0.035) + v3(0, 0.008, 0.012), b = Shield(Abs(x + 0.44) / 0.80, 0.06) + v3(0, 0.008, 0.012); a.x = x; b.x = x + 0.44; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, b.x, b.y, b.z); m.Rod("wiperArm", "grey", 0.006, 3, x + 0.22, (a.y + b.y) / 2 + 0.006, (a.z + b.z) / 2 + 0.008, x + 0.34, 1.366, 0.745); }
        foreach (int s in new[] { -1, 1 }) m.Box("gateHinge", "bumper", Rp(0.372 * s, 1.815, -0.016), v3(0.080, 0.036, 0.030), v3(35, 0, 0), "d", 0.9); m.Box("gateHandle", "bumper", Rp(0, 1.378, -0.020), v3(0.090, 0.026, 0.034), v3(-28, 0, 0), "f", 0.9);
        m.Rod("aerial", "dark", 0.004, 3, 0.800, 1.325, 0.712, 0.842, 1.840, 0.700);
    }

    // ------------------------------------------------------------------ front: one bright frame round grille and lamps, a bumper with a step
    static readonly double[] fO = { 0, 1.161, 2.060, 0.400, 1.160, 2.056, 0.750, 1.154, 2.040, 0.880, 1.134, 2.012, 0, 1.086, 1.985, 0, 0.950, 1.985, 0, 0.805, 1.983, 0.880, 0.776, 1.985, 0.750, 0.770, 2.000, 0, 0.768, 2.020 },
        fM = { 0, 1.151, 2.098, 0.400, 1.151, 2.094, 0.752, 1.143, 2.079, 0.856, 1.121, 2.064, 0.893, 1.075, 2.048, 0.895, 0.950, 2.046, 0.893, 0.815, 2.044, 0.862, 0.790, 2.050, 0.750, 0.785, 2.058, 0, 0.784, 2.074 },
        fI = { 0, 1.108, 2.086, 0.400, 1.108, 2.082, 0.745, 1.102, 2.066, 0.846, 1.090, 2.054, 0.876, 1.055, 2.040, 0.877, 0.950, 2.038, 0.876, 0.870, 2.036, 0.846, 0.846, 2.040, 0.745, 0.840, 2.046, 0, 0.838, 2.062 };
    static readonly Func<double, double> Zg = L(0, 2.046, 0.40, 2.042, 0.652, 2.026, 0.895, 1.996);
    public static readonly V3 Lamp = v3(0.767, 0.966, 2.014), LampAxis = v3(0.06, 0, 1);
    static List<V3[]> Bumper(double[][] st, double[][] sec, int turn, double endZ)
    {
        // a section (y, how far in) along stations (x, z); the last ones run back along the side
        var B = new List<V3[]>(); for (int i = 0; i < st.Length; i++) { double[] s = st[i]; double nx = s[2], nz = s[3], n = Sqrt(nx * nx + nz * nz); nx /= n; nz /= n; B.Add(Array.ConvertAll(sec, e => { double y = e[0] + (e.Length > 2 ? e[2] * s[4] : 0); V3 p = v3(Max(0, s[0] - nx * e[1]), y, s[1] - nz * e[1]); return p; })); } return B;
    }
    static void Nose(Pc r, Pc m)
    {
        Func<double[], V3[]> pts = a => { var o = new V3[a.Length / 3]; for (int i = 0; i < o.Length; i++) o[i] = a == fO && i >= 4 && i <= 6 ? S(a[i * 3 + 2], a[i * 3 + 1]) : v3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); return o; };
        V3[] A = pts(fO), B = pts(fM), C = pts(fI); var K = new List<V3[]>(); for (int i = 0; i < 10; i++) K.Add(new[] { A[i], B[i], C[i], v3(C[i].x * 0.996, 0.970 + (C[i].y - 0.970) * 0.98, Zg(C[i].x) - 0.004) }); r.Net("frame", "bumper", K, p => v3(p.x * 0.4, (p.y - 0.97) * 0.8, 1), 1.2);
        r.Net("grille", "grille", new List<double> { 0, 0.40, 0.652 }.ConvertAll(x => new[] { v3(x, 1.122, Zg(x)), v3(x, 0.970, Zg(x)), v3(x, 0.824, Zg(x)) }), v3(0, 0, 1), 1.7); r.Net("bezel", "bezel", new List<double> { 0.652, 0.767, 0.895 }.ConvertAll(x => new[] { v3(x, 1.122, Zg(x)), v3(x, 0.970, Zg(x)), v3(x, 0.824, Zg(x)) }), v3(0, 0, 1), 1.7);
        r.Spin("headlamp", "lamp", Lamp, LampAxis, 10, true, 2.0, -0.014, 0.098, 0.016, 0.096, 0.014, 0.088, 0.026, 0.050, 0.030, 0.0001);
        // behind the frame a dark shelf under the edge of the hood
        r.Flat("shelfC", "dark", v3(0.2, 1, 0.5), 0.6, A[2], A[3], G(2.045)); r.Zip("shelf", "dark", new[] { A[0], A[1], A[2], G(2.045) }, new[] { v3(0, 1.140, 1.990), v3(0.400, 1.140, 1.990), v3(0.760, 1.140, 1.990), G(1.985) + v3(-0.030, -0.034, 0) }, v3(0, 1, 0), 0.6);
        // bumper: a round upper edge, a step, the high face with the turn lamps, drawn in below; it dips in the middle and runs back at both ends
        var st = new[] { new[] { 0, 2.176, 0, 1.0, 1.0 }, new[] { 0.185, 2.174, 0.02, 1.0, 0.8 }, new[] { 0.360, 2.168, 0.06, 1.0, 0.1 }, new[] { 0.720, 2.140, 0.14, 0.99, 0 }, new[] { 0.880, 2.095, 0.45, 0.89, 0 }, new[] { 0.948, 2.020, 0.93, 0.36, 0 }, new[] { 0.956, 1.905, 1.0, 0.02, 0 } };
        var sec = new[] { new[] { 0.768, 0.110 }, new[] { 0.774, 0.030 }, new[] { 0.762, 0 }, new[] { 0.744, 0.004 }, new[] { 0.728, 0.022 }, new[] { 0.622, 0.020 }, new[] { 0.594, 0.034, -0.030 }, new[] { 0.578, 0.062, -0.030 }, new[] { 0.584, 0.130, -0.020 } }; var D = Bumper(st, sec, 5, 1.905); D[6][0] = v3(S(1.905, 0.768).x - 0.004, 0.768, 1.905); D[6][8] = v3(S(1.905, 0.600).x - 0.03, 0.590, 1.905);
        r.Net("bumperTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2], b[3], b[4] }), v3(0.3, 1, 0.5), 1.2); r.Net("bumperF", "bumper", D.ConvertAll(b => new[] { b[4], b[5], b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.2, 1), 1.4); r.Net("bumperIn", "dark", new List<V3[]> { new[] { D[0][0], D[0][8] }, new[] { D[2][0], D[2][8] }, new[] { D[4][0], D[4][8] }, new[] { D[5][0], D[5][8] }, new[] { D[6][0], D[6][8] } }, v3(-0.4, 0, -1), 0.5); r.Flat("bumperEnd", "bumper", v3(0, 0, -1), 0.7, D[6]);
        // from the frame down behind the bumper to the floor of the engine bay
        r.Net("chin", "dark", new List<V3[]> { new[] { A[9], v3(0, 0.62, 2.020), v3(0, Low0, 1.985) }, new[] { v3(0.620, 0.7697, 2.0035), v3(0.620, 0.62, 2.005), v3(0.620, Low0, 1.985) }, new[] { A[8], v3(0.750, 0.64, 1.992), v3(0.750, 0.569, 1.969) }, new[] { A[7], S(1.968, 0.690), S(1.955, 0.600) } }, v3(0, 0, 1), 0.6); r.Flat("chinS", "paint", v3(1, 0, 0.6), 0.8, A[6], S(1.975, 0.745), S(1.968, 0.690), A[7]);
        foreach (int s in new[] { -1, 1 }) m.Box("hook", "under", v3(0.360 * s, 0.560, 2.090), v3(0.050, 0.050, 0.120), v3(0, 0, 0), "", 0.6);
    }

    // ------------------------------------------------------------------ back: corners with the high lamps, sill under the tailgate, bumper, plate
    public const double GateX = 0.828, GateY = 0.800; public static readonly Func<double, double> Zt = L(0.750, -2.374, 0.883, -2.366, 1.166, -2.336, 1.295, -2.303, Belt, -2.276);
    public static readonly V3 GateHinge = v3(0, GateY, -2.352); static readonly double[] lampY = { 1.152, 0.822 };
    static void Tail(Pc r, Pc m)
    {
        Func<double, V3> j = y => v3(GateX + 0.006, y, Zt(y) + 0.004), s = y => S(L(0.660, -2.285, 0.753, -2.293, 0.822, -2.299, 0.950, -2.305, 1.165, -2.290, Ts, -2.270, Belt, -2.238)(y), y), c = y => { V3 a = j(y), b = s(y); return Mix(a, b, 0.72) + v3(0.010, 0, -0.018); };
        r.Net("cornerUp", "paint", new List<double> { Belt, Ts, 1.165 }.ConvertAll(y => new[] { j(y), c(y), s(y) }), v3(0.4, 0, -1)); r.Net("tail", "tail", new List<double> { 1.165, 0.95, 0.822 }.ConvertAll(y => new[] { j(y), c(y), s(y) }), v3(0.4, 0, -1), 1.9); r.Net("cornerLow", "paint", new List<double> { 0.822, 0.753, 0.660 }.ConvertAll(y => new[] { j(y), c(y), s(y) }), v3(0.4, 0, -1));
        r.Flat("cornerTop", "paint", v3(0, 1, 0), 0.8, j(Belt), c(Belt), s(Belt), F(-2.238, Belt), v3(0.780, Belt, -2.238));
        // the side of the opening, seen when the tailgate is down; the sill
        r.Net("jamb", "paint", new List<double> { Belt, Ts, 1.165, 0.95, 0.822, GateY }.ConvertAll(y => new[] { j(y), v3(GateX + 0.006, y, -2.262), v3(0.780, y, -2.255) }), v3(-1, 0, -0.3), 0.8);
        r.Net("sillR", "paint", new List<V3[]> { new[] { v3(0, 0.772, -2.255), v3(0, 0.792, -2.330), v3(0, 0.788, -2.366), v3(0, 0.700, -2.374), v3(0, 0.660, -2.340) }, new[] { v3(0.780, 0.772, -2.255), v3(GateX + 0.006, 0.792, -2.330), v3(GateX + 0.006, 0.788, -2.362), v3(GateX + 0.006, 0.700, -2.366), v3(GateX + 0.006, 0.660, -2.336) } }, p => v3(0, p.z > -2.35 ? 1 : 0.1, -1)); r.Flat("sillEnd", "paint", v3(-1, 0, 0), 0.6, j(GateY), v3(GateX + 0.006, 0.800, -2.262), v3(0.780, 0.772, -2.255), v3(GateX + 0.006, 0.792, -2.330));
        r.Net("lowB", "under", new List<V3[]> { new[] { v3(0, 0.660, -2.340), v3(0, Low1, -2.285) }, new[] { v3(0.620, 0.660, -2.337), v3(0.620, Low1, -2.285) }, new[] { j(0.660), S(End[0]) } }, v3(0, -1, 0), 0.5);
        r.Flat("lowC", "under", v3(0, -1, 0), 0.5, j(0.660), c(0.660), s(0.660)); var st = new[] { new[] { 0, -2.494, 0, -1.0, 0 }, new[] { 0.420, -2.489, 0.03, -1.0, 0 }, new[] { 0.780, -2.468, 0.14, -0.99, 0 }, new[] { 0.905, -2.425, 0.55, -0.83, 0 }, new[] { 0.958, -2.350, 0.95, -0.30, 0 }, new[] { 0.964, -2.225, 1.0, -0.02, 0 } };
        var sec = new[] { new[] { 0.806, 0.096 }, new[] { 0.814, 0.030 }, new[] { 0.802, 0 }, new[] { 0.784, 0.004 }, new[] { 0.766, 0.020 }, new[] { 0.690, 0.018 }, new[] { 0.664, 0.034 }, new[] { 0.652, 0.062 }, new[] { 0.664, 0.092 } }; var D = Bumper(st, sec, 4, -2.225); D[5][0] = v3(S(-2.225, 0.806).x - 0.004, 0.806, -2.225); D[5][8] = v3(S(-2.225, 0.660).x - 0.02, 0.660, -2.225);
        r.Net("bumperTopR", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2], b[3], b[4] }), v3(0.3, 1, -0.5), 1.2); r.Net("bumperR", "bumper", D.ConvertAll(b => new[] { b[4], b[5], b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.2, -1), 1.4); r.Net("bumperInR", "dark", new List<V3[]> { new[] { D[0][0], D[0][8] }, new[] { D[2][0], D[2][8] }, new[] { D[3][0], D[3][8] }, new[] { D[4][0], D[4][8] }, new[] { D[5][0], D[5][8] } }, v3(-0.4, 0, 1), 0.5); r.Flat("bumperEndR", "bumper", v3(0, 0, 1), 0.7, D[5]);
        m.Box("plateR", "plate", v3(0, 0.705, -2.492), v3(0.305, 0.152, 0.014), v3(3, 0, 0), "f", 1.6);
        // the filler: a black cap on the left, high behind the wheel
        m.Spin("neck", "dark", FuelAt - FuelAxis * 0.006, FuelAxis, 10, true, 1.0, 0, 0.046, 0.010, 0.042, 0.003, 0.032, 0.003, 0.0001);
    }
    public static readonly V3 FuelAt = M(S(-2.050, 1.238)) + v3(-0.001, 0, 0), FuelAxis = v3(-0.955, 0.296, 0);

    // ------------------------------------------------------------------ below: it stands high, so a good part can be seen: frame, axles, springs, shafts, tank, two pipes
    static void Under(Pc r, Pc m)
    {
        V3 dn = v3(0, -1, 0); Func<double, double, double, V3[]> box = (z, a, b) => new[] { v3(0.375, b, z), v3(0.375, a, z), v3(0.440, a, z), v3(0.440, b, z) }; r.Net("rail", "under", new List<V3[]> { box(2.05, 0.460, 0.530), box(1.72, 0.440, 0.530), box(0.70, 0.430, 0.530), box(-0.80, 0.430, 0.530), box(-1.02, 0.560, 0.705), box(-1.62, 0.560, 0.705), box(-1.90, 0.520, 0.705), box(-2.330, 0.520, 0.705) }, p => v3(p.x - 0.4075, p.y - 0.6, 0), 0.6);
        r.Net("floorLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(S(arF[10]).x - 0.080, Low0, 0.840) }, new[] { v3(0, Low0, -0.885), v3(S(arR[0]).x - 0.080, Low0, -0.885) } }, dn, 0.5); r.Net("floorRise", "under", new List<V3[]> { new[] { v3(0, Low0, -0.885), v3(0, Low1, -0.900) }, new[] { v3(0.620, Low0, -0.885), v3(0.620, Low1, -0.900) } }, v3(0, 0, -1), 0.4); r.Net("floorBack", "under", new List<V3[]> { new[] { v3(0, Low1, -0.900), v3(0.625, Low1, -0.900) }, new[] { v3(0, Low1, -2.285), v3(0.625, Low1, -2.285) } }, dn, 0.4);
        // solid axles, their springs and shock absorbers
        r.Rod("axleF", "under", 0.040, 6, 0, HubY, AxF, 0.70, HubY, AxF); r.Rod("axleR", "under", 0.045, 6, 0, HubY, AxR, 0.70, HubY, AxR); Sh one = null; foreach (double z in new[] { AxF, AxR }) { Sh k = r.Rod("spring", "under", 0.028, 4, 0.490, 0.506, z - 0.55, 0.490, 0.490, z - 0.28, 0.490, 0.476, z, 0.490, 0.490, z + 0.28, 0.490, 0.506, z + 0.55); if (one == null) one = k; else k.Of = one; }
        r.Rod("shock", "grey", 0.026, 6, 0.560, 0.430, AxR + 0.10, 0.500, 0.690, AxR + 0.24);
        m.Spin("diffF", "under", v3(-0.230, HubY, AxF - 0.01), v3(0, 0, 1), 8, false, 0.5, -0.13, 0.05, -0.05, 0.12, 0.06, 0.13, 0.11, 0.08, 0.12, 0.0001); m.Spin("diffR", "under", v3(0, HubY, AxR + 0.01), v3(0, 0, -1), 8, false, 0.5, -0.13, 0.05, -0.05, 0.13, 0.06, 0.14, 0.12, 0.08, 0.13, 0.0001);
        m.Box("case", "under", v3(-0.06, 0.470, -0.05), v3(0.34, 0.170, 0.34), v3(0, 0, 0), "u", 0.5); m.Rod("shaftR", "under", 0.030, 6, 0.0, 0.455, -0.20, 0, 0.430, -1.20); m.Rod("shaftF", "under", 0.024, 6, -0.200, 0.450, 0.10, -0.230, 0.425, 1.20); m.Rod("tie", "under", 0.014, 4, -0.62, 0.395, AxF + 0.16, 0.62, 0.395, AxF + 0.16);
        m.Box("tank", "under", v3(0, 0.590, -1.980), v3(0.68, 0.200, 0.46), v3(0, 0, 0), "u", 0.5); r.Rod("pipe", "under", 0.028, 6, 0.300, 0.470, 0.70, 0.310, 0.470, -0.80, 0.330, 0.520, -1.06, 0.330, 0.530, -1.60, 0.482, 0.575, -1.95, 0.482, 0.580, -2.46); r.Spin("tip", "bumper", v3(0.482, 0.580, -2.40), v3(0, 0, -1), 6, false, 1.0, 0, 0.034, 0.12, 0.036, 0.12, 0.030, 0.07, 0.029); r.Spin("tipIn", "dark", v3(0.482, 0.580, -2.47), v3(0, 0, -1), 6, true, 0.6, 0, 0.030, 0.001, 0.0001);
    }

    // ------------------------------------------------------------------ engine bay
    static void Bay(Pc r, Pc m)
    {
        // a lip under the edge of the opening, so there is no light beside the hood; a shelf over the wheel, the inner wall
        var E = new List<V3[]>(); var B = new List<V3[]>(); foreach (double z in new[] { 0.835, 1.20, 1.55, 1.80, 1.925, 1.985 }) { V3 g = G(z); E.Add(new[] { g, v3(g.x - 0.006, g.y - 0.034, z) }); } r.Net("flange", "bay", E, v3(-1, 0, 0), 0.6); r.Flat("flangeF", "dark", v3(-1, 0.2, 0), 0.6, G(2.045), G(1.985), G(1.985) + v3(-0.006, -0.034, 0), G(1.985) + v3(-0.030, -0.034, 0));
        foreach (double z in new[] { WallZ, 0.835, 1.20, 1.55, 1.80, 1.925, WallF }) { V3 g = G(Max(0.835, z)); B.Add(new[] { v3(g.x - 0.006, g.y - 0.034, z), v3(0.800, 1.078, z), v3(0.660, 1.050, z), v3(WallX, 1.032, z), v3(WallX, 0.700, z), v3(WallX, Low0 + 0.012, z) }); } r.Net("bay", "bay", B, v3(-1, 0.4, 0), 0.8);
        B = new List<V3[]>(); foreach (double a in aH) { V3 p = a > 0.99 ? G(0.835) + v3(-0.006, 0, 0) : HoodP(0, a) + v3(0, -0.002, -0.004); B.Add(new[] { p + v3(0, -0.034, 0), p + v3(0, -0.040, WallZ - p.z), v3(Min(p.x, 0.800), 1.078, WallZ), v3(Min(p.x, WallX + 0.055 * a), 1.032 + 0.018 * a, WallZ), v3(Min(p.x, WallX), Low0 + 0.012, WallZ) }); } r.Net("firewall", "bay", B, v3(0, 0.2, 1), 0.8);
        // the wall in front that carries the radiator: dark, low in the middle
        r.Net("support", "bay", new List<V3[]> { new[] { v3(0, 1.140, 1.990), v3(0, 1.120, WallF), v3(0, 0.70, WallF), v3(0, Low0 + 0.012, WallF) }, new[] { v3(0.400, 1.140, 1.990), v3(0.400, 1.120, WallF), v3(0.400, 0.70, WallF), v3(0.400, Low0 + 0.012, WallF) }, new[] { v3(0.640, 1.140, 1.990), v3(0.640, 1.110, WallF), v3(WallX, 0.70, WallF), v3(WallX, Low0 + 0.012, WallF) }, new[] { v3(0.760, 1.140, 1.990), v3(0.800, 1.078, WallF), v3(0.660, 1.050, WallF), v3(WallX, 1.032, WallF) }, new[] { G(1.985) + v3(-0.030, -0.034, 0), G(1.985) + v3(-0.006, -0.034, 0), v3(0.800, 1.078, WallF), v3(0.660, 1.050, WallF) } }, v3(0, 0.2, -1), 0.7);
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, Low0 + 0.012, WallZ), v3(WallX, Low0 + 0.012, WallZ) }, new[] { v3(0, Low0 + 0.012, WallF), v3(WallX, Low0 + 0.012, WallF) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(0.625, Low0, WallZ - 0.02) }, new[] { v3(0, Low0, 1.985), v3(0.625, Low0, 1.985) } }, v3(0, -1, 0), 0.4);
    }

    // ------------------------------------------------------------------ doors
    static readonly double[] zc = { Df, 0.28, -0.06, Dr };
    static V3 Cd(double z, double y) { return v3(S(z, y).x - 0.060, y, z); }
    static void Doors()
    {
        var f = new Pc("doorR"); V3[] d = F(dA), i = F(iA, 0.012), w = F(iA, 0.045), n = Dn(); var K = new List<V3[]>(); foreach (double z in zc) K.Add(new[] { S(z, z > 0.5 ? 0.545 : z < -0.3 ? 0.550 : 0.547), S(z, 0.70), St(z), S(z, Ts), S(z, Belt) }); f.Net("door", "paint", K, v3(1, 0.1, 0)).Soft = 25;
        V3 a1 = F(0.230, 1.375, 0.012), a2 = F(-0.070, 1.375, 0.012); f.Zip("doorSill", "paint", new[] { S(zc[0], Belt), S(zc[1], Belt), S(zc[2], Belt), S(zc[3], Belt) }, new[] { d[0], d[1], i[0], a1, a2, i[10], d[11] }, v3(0.3, 1, 0)); f.Net("doorFrame", "trim", Pairs(Pick(d, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11), i), v3(1, 0.2, 0));
        { var a = new List<V3>(i) { a2, a1, i[0] }; var b = new List<V3>(w) { F(-0.070, 1.375, 0.045), F(0.230, 1.375, 0.045), w[0] }; f.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), p => v3(0, 1.57 - p.y, 0.05 - p.z), 0.7); }
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.016 : 0.032; f.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.1 * k, 0), 0.8, F(0.352, 1.373, dv), F(0.322, 1.373, dv), F(0.146, 1.776, dv), F(0.176, 1.774, dv)); }
        // inside: black panel with its folds, steel above it
        K = new List<V3[]>(); for (int c = 0; c < 4; c++) { double z = Zi(c); K.Add(new[] { Cd(z, 0.612), Cd(z, 0.78), Cd(z, 1.00), Cd(z, 1.165), Cd(z, Ts), c == 0 ? n[0] : c == 3 ? n[11] : F(z, Belt, 0.055), c == 0 ? w[0] : c == 3 ? w[10] : F(c == 1 ? 0.230 : -0.070, 1.375, 0.045) }); } f.Net("card", "card", K, v3(-1, 0.1, 0), 1.0); f.Net("frameIn", "paint", Pairs(w, Pick(n, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11)), v3(-1, -0.2, 0), 0.8); f.Flat("frameFoot", "paint", v3(-1, 0, 0), 0.6, w[0], n[1], n[0]);
        f.Box("arm", "vinyl", v3(0.846, 0.960, -0.100), v3(0.070, 0.070, 0.400), v3(0, 0, 0), "r", 0.9); f.Box("crank", "grey", v3(0.862, 1.085, 0.160), v3(0.022, 0.020, 0.125), v3(35, 0, 0), "r", 0.9); f.Box("opener", "grey", v3(0.846, 1.180, 0.020), v3(0.022, 0.018, 0.130), v3(8, 0, 0), "r", 0.9);
        f.Box("handle", "bumper", S(-0.270, 1.226) + v3(0.016, 0, 0), v3(0.026, 0.026, 0.190), v3(0, 0, -18), "l", 1.2);
        V3 mc = MirrorAt; f.Box("mirror", "bumper", mc, v3(0.150, 0.118, 0.055), v3(0, 6, 0), "b", 1.2, 0.9); f.Box("mirrorB", "glassy", mc + v3(0.003, 0, -0.026), v3(0.140, 0.108, 0.010), v3(0, 6, 0), "f", 1.5); f.Rod("mirrorArm", "bumper", 0.011, 4, 0.856, 1.262, 0.345, 0.915, 1.292, 0.350, mc.x - 0.020, mc.y - 0.050, mc.z + 0.004);
        Low["doorR"] = f; Low["doorL"] = f.Other("doorL");
    }
    public static readonly V3 MirrorAt = v3(0.985, 1.384, 0.355);
    static double Zi(int c) { return new[] { 0.585, 0.28, -0.06, -0.388 }[c]; }
    /// <summary>The inner edge of the door over the belt: where roof, pillars and hard top begin inside.</summary>
    static V3[] Dn() { V3[] n = F(dA, 0.055); n[0] = F(0.585, Belt, 0.055); n[1] = F(0.522, 1.372, 0.055); n[2].z -= 0.018; n[3].z -= 0.016; n[4].z -= 0.012; n[10].z = n[9].z = -0.386; n[11] = F(-0.388, Belt, 0.055); return n; }

    // ------------------------------------------------------------------ hood and tailgate
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.009, 0.001), fold2 = a => HoodP(6, a) + v3(0, -0.011, -0.050);
        h.Net("hood", "paint", Wide(aH, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.S[0].Soft = 24; h.Net("lip", "paint", Wide(aH, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.960, p.y - 0.032 + (a > 0.99 ? 0.010 : 0), p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 0.45, 0.78, 1 }; int[] kk = { 0, 2, 4, 5 }; h.Net("hoodIn", "hoodin", Wide(al, a => Array.ConvertAll(kk, k => hu(k, a))), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(5, a)), Row(aH, fold2), dn, 0.8);
        h.Zip("rimB", "dark", Row(aH, a => HoodP(0, a)), Row(al, a => hu(0, a)), v3(0, 0, -1), 0.6); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); h.Zip("rimS", "dark", new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(2, 1)), w(hu(4, 1)), w(hu(5, 1)), w(fold2(1)) }, v3(s, 0, 0), 0.6); } Low["hood"] = h;

        // the tailgate: a sheet with a bend, wooden strip and bright bars are painted; inside five ribs
        var g = new Pc("t"); double[] gy = { 1.3442, 1.295, 1.166, 0.950, 0.806 }; Func<double, double, V3> o = (x, y) => v3(x, y, Zt(y) - 0.004 + 0.008 * Pow(x / GateX, 2)), n = (x, y) => v3(x, y, Zt(Max(0.806, Min(1.295, y))) + 0.046);
        g.Net("gate", "trunkface", new List<double> { 0, 0.42, GateX }.ConvertAll(x => Array.ConvertAll(gy, y => o(x, y))), v3(0, 0, -1), 1.2).Soft = 25; g.Net("gateIn", "gatein", new List<double> { 0, 0.42, GateX }.ConvertAll(x => new[] { n(x, 1.3442), n(x, 1.166), n(x, 0.806) }), v3(0, 0, 1), 1.0); g.Net("gateTop", "paint", new List<double> { 0, 0.42, GateX }.ConvertAll(x => new[] { o(x, 1.3442), n(x, 1.3442) }), up, 0.8); g.Net("gateLow", "paint", new List<double> { 0, 0.42, GateX }.ConvertAll(x => new[] { o(x, 0.806), n(x, 0.806) }), dn, 0.7); g.Zip("gateSide", "paint", Array.ConvertAll(gy, y => o(GateX, y)), new[] { n(GateX, 1.3442), n(GateX, 1.166), n(GateX, 0.806) }, v3(1, 0, 0), 0.7);
        var t = new Pc("trunk"); t.Put(g); t.Put(g.Other("trunkL")); t.Box("grip", "bumper", v3(0, 1.146, Zt(1.146) - 0.012), v3(0.130, 0.032, 0.020), v3(6, 0, 0), "f", 1.2); Low["trunk"] = t;
    }
    public static readonly V3 HoodHinge = v3(0, 1.290, 0.850);

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a high tyre with coarse blocks, a silver disc with a ring of holes, a bright ring
        var w = new Pc("wheel") { Soft = 42 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.8, 0.108, 0.424, 0.126, 0.380, 0.128, 0.300, 0.116, 0.232, 0.090, 0.212, 0.056, 0.186, 0.072, 0.150, 0.090, 0.092, 0.118, 0.080, 0.124, 0.050, 0.124, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.108, 0.424, 0.108, 0.424); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.6, 0.108, 0.424, 0.126, 0.360, 0.040, 0.215, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Pc p = new Pc("glass_front") { Glass = true, Soft = 60 }; p.Net("glass_front", "glass", Wide(uW, u => new[] { Shield(u, -0.012), Shield(u, 0.5), Shield(u, 1.012) }.Clone() as V3[]), v3(0, 0.4, 1)); foreach (Sh s in p.S) for (int i = 0; i < s.P.Count; i++) s.P[i] = v3(s.P[i].x * 1.006, s.P[i].y - 0.001, s.P[i].z - 0.003); Low["glass_front"] = p;
        p = new Pc("glass_rear") { Glass = true, Soft = 60 }; p.Flat("glass_rear", "glass", v3(0, 0.3, -1), Loop(RearE(0.008, 0.012))); Low["glass_rear"] = p;
        var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; var o = new List<V2>(); double cz = 0.06, cy = 1.575; for (int i = 0; i < iA.Length; i += 2) o.Add(q(cz + (iA[i] - cz) * 1.025, cy + (iA[i + 1] - cy) * 1.035)); g.Face("glass_door", "glass", o, null, e => F(e.x, e.y, 0.024), v3(1, 0.1, 0)); Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL");
        var h = new Pc("glass_quarterR") { Glass = true, Soft = 60 }; double[] a = Shrink(wA, 0.012); o = new List<V2>(); for (int i = 0; i < a.Length; i += 2) o.Add(q(a[i], a[i + 1])); h.Face("glass_quarter", "glass", o, null, e => F(e.x, e.y, 0.018), v3(1, 0.1, 0)); Low["glass_quarterR"] = h; Low["glass_quarterL"] = h.Other("glass_quarterL");
        var fu = new Pc("fuel"); fu.Spin("fuel", "cap", FuelAt, FuelAxis, 10, true, 1.8, -0.004, 0.043, 0.018, 0.042, 0.026, 0.034, 0.028, 0.0001); fu.Spin("fuelIn", "dark", FuelAt - FuelAxis * 0.004, FuelAxis * -1, 10, true, 0.6, 0, 0.043, 0.001, 0.0001); Low["fuel"] = fu;
    }
}
