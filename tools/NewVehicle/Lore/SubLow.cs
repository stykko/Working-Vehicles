using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The long family truck of 1994 with four doors, in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class Sub
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.670, AxR = -1.670, HubY = 0.400, HubX = 0.768, Belt = 1.270, Ts = 1.200, Tm = 1.100, WallZ = 1.110, WallF = 2.262, WallX = 0.605, Low0 = 0.490, Low1 = 0.690, Sy = 0.503, FrZ = 2.275, Db = -0.105, Dc = -1.045;
    public static readonly V3 SteerAt = new V3(-0.410, 1.165, 0.560), SteerAxis = new V3(0, 0.6000, -0.8000);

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
    static readonly Func<double, double> W = L(-2.78, 0.915, -2.40, 0.938, -1.60, 0.952, 1.10, 0.955, 1.70, 0.952, 2.05, 0.924, 2.275, 0.850), Pf = L(0.50, -0.042, 0.56, -0.018, 0.68, 0, 0.95, 0.003, Tm, -0.004, Ts, -0.018, Belt, -0.046);
    /// <summary>Where the upper and the lower sheet of the side meet; the edges of the doors.</summary>
    public static readonly Func<double, double> Ty = L(1.80, Tm, 2.10, 1.080, 2.275, 1.040), Cf = L(0.500, 1.026, 0.720, 1.106, 0.918, 1.138, 1.140, 1.143, Belt, 1.110), Cb = L(0.50, -0.125, 0.925, -0.122, Belt, Db), Cc = L(0.52, -1.052, 0.929, -1.077, 1.19, -1.060, Belt, Dc);
    static V3 S(double z, double y, double d = 0) { return v3(W(z) + Pf(y) - d, y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 St(double z) { return S(z, Ty(z)); }
    /// <summary>The side over the belt, leaning in; d = how far in.</summary>
    static readonly Func<double, double> Tp = L(1.10, -0.014, 0.60, -0.004, 0, 0, -2.0, 0, -2.42, -0.012, -2.78, -0.030);
    static V3 F(double z, double y, double d = 0) { return v3(0.902 + Tp(z) - 0.240 * (y - Belt) - 0.60 * Pow(Max(0, y - 1.735), 1.5) - d, y, z); }
    static V3[] F(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = F(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // both doors over the belt, from the lower front corner over the top to the lower rear one; the second line is the edge of the window (the front door has one corner more in front)
    static readonly double[] dA = { 1.110, Belt, 1.045, 1.325, 0.905, 1.505, 0.720, 1.715, 0.610, 1.785, 0.420, 1.812, -0.038, 1.822, -0.050, 1.760, -0.075, 1.550, Db, Belt }, iA = { 1.000, 1.290, 0.862, 1.470, 0.680, 1.672, 0.580, 1.732, 0.420, 1.752, 0.030, 1.764, 0.002, 1.735, -0.022, 1.540, -0.048, 1.290 };
    static readonly double[] dR = { Db, Belt, -0.075, 1.550, -0.050, 1.760, -0.038, 1.822, -0.480, 1.827, -0.885, 1.828, -0.918, 1.720, -0.980, 1.500, Dc, Belt }, iR = { -0.235, 1.290, -0.209, 1.540, -0.190, 1.735, -0.212, 1.766, -0.480, 1.772, -0.815, 1.772, -0.858, 1.715, -0.912, 1.500, -0.972, 1.292 };
    /// <summary>The long window behind the doors, once round from its lower front corner.</summary>
    static readonly double[] wA = { -1.345, 1.297, -1.310, 1.330, -1.135, 1.752, -1.152, 1.790, -1.600, 1.793, -2.300, 1.782, -2.360, 1.752, -2.672, 1.332, -2.660, 1.297, -2.000, 1.294 };
    public static readonly V2[] arF = { q(2.145, 0.600), q(2.121, 0.790), q(2.072, 0.893), q(1.992, 0.953), q(1.860, 0.983), q(1.674, 0.992), q(1.464, 0.978), q(1.378, 0.935), q(1.302, 0.841), q(1.239, 0.705), q(1.187, Sy) };
    public static readonly V2[] arR = { q(-1.205, Sy), q(-1.221, 0.669), q(-1.266, 0.835), q(-1.352, 0.936), q(-1.503, 0.965), q(-1.656, 0.970), q(-1.837, 0.953), q(-1.956, 0.898), q(-2.038, 0.788), q(-2.075, 0.667), q(-2.070, 0.590) };
    static readonly double[] yE = { 0.600, 0.700, 0.800, 0.930, Tm }; public const double Ze = -2.770;
    static readonly double[] ye = { Belt, 1.450, 1.600, 1.720, 1.800 }; static readonly Func<double, double> Ez = L(Belt, Ze, 1.450, -2.697, 1.600, -2.610, 1.720, -2.518, 1.800, -2.420);

    // ------------------------------------------------------------------ hood: k along the car, a from the middle (0) to its edge (1). G = the gap beside it
    static readonly double[] hz = { 1.210, 1.50, 1.80, 2.06, 2.22, 2.32, 2.385 }, he = { 1.135, 1.46, 1.77, 2.02, 2.17, 2.262, 2.330 }, hc = { 1.362, 1.350, 1.325, 1.290, 1.249, 1.205, 1.146 }, aH = { 0, 0.45, 0.78, 0.92, 1 };
    static readonly Func<double, double> Gx = L(1.135, 0.802, 1.80, 0.802, 2.10, 0.793, 2.262, 0.779, 2.330, 0.767), Gy = L(1.135, 1.326, 1.44, 1.303, 1.77, 1.268, 2.02, 1.228, 2.17, 1.190, 2.262, 1.157, 2.330, 1.117), Drop = L(0, 0, 0.45, 0.10, 0.78, 0.42, 0.92, 0.72, 1, 1);
    static V3 G(double z) { return v3(Gx(z), Gy(z), z); }
    static V3 HoodP(int k, double a) { double x = Gx(he[k]) - 0.004, y = Gy(he[k]) + 0.002; return v3(x * a, hc[k] - (hc[k] - y) * Drop(a), hz[k] + (he[k] - hz[k]) * a * a); }
    static V3 P1(double zs, double zg) { double k = Max(0, Min(1, (2.33 - zs) / 0.35)); return Mix(G(zg), St(zs), 0.45) + v3(0.022 + 0.018 * k, 0.018 + 0.014 * k, 0); }

    // ------------------------------------------------------------------ windshield, rear window, roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1 };
    static V3 Shield(double u, double t)
    {
        double e = Max(0, u - 1); u = Min(1, u); V3 a = v3(L(0, 0, 0.35, 0.300, 0.70, 0.595, 1, 0.800)(u), L(0, 1.374, 0.70, 1.370, 1, 1.358)(u), L(0, 1.140, 0.35, 1.128, 0.70, 1.088, 1, 1.022)(u)), b = v3(L(0, 0, 0.35, 0.270, 0.70, 0.535, 1, 0.690)(u), L(0, 1.808, 0.35, 1.807, 0.70, 1.798, 1, 1.780)(u), L(0, 0.640, 0.35, 0.634, 0.70, 0.610, 1, 0.572)(u));
        return a + (b - a) * t + v3(e * 0.72, 0, -e * 0.45);
    }
    /// <summary>The edge of the windshield, right half: 0..3 below from the middle, 3..6 up the side, 6..9 above to the middle; wide = with its rubber.</summary>
    static V3[] ShieldE(bool wide)
    {
        double[] ut = { 0, 0, 0.35, 0, 0.70, 0, 1, 0, 1, 0.34, 1, 0.68, 1, 1, 0.70, 1, 0.35, 1, 0, 1 }; var o = new V3[10];
        for (int i = 0; i < 10; i++) { double u = ut[i * 2], t = ut[i * 2 + 1]; if (wide) { if (i <= 3) t = -0.030; if (i >= 6) t = 1.030; if (i >= 3 && i <= 6) u = 1.028; } o[i] = Shield(u, t) + (wide ? v3(0, 0.003, 0.003) : v3(0, 0, 0)); } return o;
    }
    /// <summary>The face over the tailgate, round from side to side.</summary>
    static V3 Rp(double x, double y, double d = 0) { return v3(x, y, Ez(y) - 0.095 * (1 - Pow(Min(1, Abs(x) / 0.90), 2)) + d); }
    static readonly double[] rW = { 0, 1.297, 0.660, 1.297, 0.738, 1.322, 0.612, 1.712, 0.560, 1.748, 0, 1.757 };
    static V3[] RearE(double k, double d) { var o = new V3[rW.Length / 2]; for (int i = 0; i < o.Length; i++) { double x = rW[i * 2], y = rW[i * 2 + 1]; o[i] = Rp(x * (1 + k / 0.72), 1.527 + (y - 1.527) * (1 + k / 0.23), d); } return o; }

    static readonly double[] rz = { 0.595, 0.420, -0.038, -0.480, -0.885, -1.600, -2.300 };      // rows of the roof
    static readonly Func<double, double> Yc = L(0.595, 1.842, 0.420, 1.857, -0.038, 1.872, -0.480, 1.878, -0.885, 1.879, -1.600, 1.876, -2.300, 1.863), Yr = L(0.420, 1.812, -0.038, 1.822, -0.480, 1.827, -0.885, 1.828, -1.600, 1.826, -2.300, 1.812);
    static V3[] RoofRow(int i)
    {
        if (i == 0) return new[] { v3(0, 1.842, 0.606), v3(0.365, 1.840, 0.594), v3(0.560, 1.834, 0.572), v3(0.655, 1.818, 0.560), F(0.610, 1.785) };
        if (i == 7) return new[] { v3(0, 1.824, -2.545), v3(0.365, 1.823, -2.528), v3(0.560, 1.820, -2.494), v3(0.665, 1.812, -2.460), F(-2.420, 1.800) };
        double z = rz[i], c = Yc(z); return new[] { v3(0, c, z), v3(0.365, c - 0.005, z), v3(0.590, c - 0.016, z), v3(0.695, c - 0.034, z), F(z, Yr(z)) };
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cab(r, m); Nose(r, m); Tail(r, m); Under(r, m); Bay(r, m);
        var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static readonly double[] zS = { 1.190, 1.460, 1.770, 2.020, 2.170, FrZ }, zG = { 1.135, 1.460, 1.770, 2.020, 2.170, 2.262 };
    static void Sides(Pc r)
    {
        // fender with its shoulder; the rear side from the middle up to the belt
        var K = new List<V3[]> { new[] { S(Cf(Tm), Tm), S(Cf(Ts), Ts), S(Cf(Belt), Belt) } }; for (int i = 0; i < 6; i++) K.Add(new[] { St(zS[i]), P1(zS[i], zG[i]), G(zG[i]) }); K.Add(new[] { St(FrZ), v3(0.832, 1.096, 2.302), G(2.330) }); r.Net("fenderUp", "paint", K, v3(1, 0.6, 0));
        K = new List<V3[]> { new[] { S(Cc(Tm), Tm), S(Cc(Ts), Ts), S(Dc, Belt) } }; foreach (double z in new[] { -1.60, -2.20, Ze }) K.Add(new[] { S(z, Tm), S(z, Ts), S(z, Belt) }); r.Net("quarterUp", "paint", K, v3(1, 0.3, 0));
        r.Net("ledge", "gasket", new List<double> { Dc, -1.60, -2.20, Ze }.ConvertAll(z => new[] { S(z, Belt), F(z, Belt) }), v3(0, 1, 0), 0.8);
        // under it: one sheet with the hole for the wheel in front, one behind
        var o = new List<V2> { q(Cf(Tm), Tm) }; foreach (double z in zS) o.Add(q(z, Ty(z))); o.Add(q(FrZ, 0.987)); o.Add(q(FrZ, 0.912)); o.Add(q(FrZ, 0.805)); o.Add(q(FrZ, 0.780)); o.Add(q(2.270, 0.700)); o.Add(q(2.262, 0.620)); o.Add(q(2.190, 0.585)); o.AddRange(arF); o.Add(q(Cf(Sy), Sy)); o.Add(q(Cf(0.70), 0.70)); o.Add(q(Cf(0.92), 0.92)); r.Face("fenderLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        o = new List<V2> { q(Cc(Tm), Tm), q(Cc(0.92), 0.92), q(Cc(0.70), 0.70), q(Cc(Sy), Sy) }; o.AddRange(arR); o.Add(q(-2.350, 0.590)); foreach (double y in yE) o.Add(q(Ze, y)); o.Add(q(-2.20, Tm)); o.Add(q(-1.60, Tm)); r.Face("quarterLow", "paint", o, null, S, v3(1, 0, 0)).Soft = 16;
        // the edge below, between the wheels; the houses of the wheels
        K = new List<V3[]>(); foreach (V2 p in new[] { arF[10], q(Cf(Sy), Sy), q(0.45, Sy), q(Cb(Sy), Sy), q(-0.60, Sy), q(Cc(Sy), Sy), arR[0] }) { V3 a = S(p); K.Add(new[] { a, v3(a.x - 0.030, Low0 - 0.004, p.x), v3(a.x - 0.080, Low0, p.x) }); } r.Net("sill", "under", K, v3(0.3, -1, 0), 0.7);
        foreach (int e in new[] { 0, 1 })
        {
            V2[] a = e == 0 ? arF : arR; double cz = e == 0 ? AxF : AxR; K = new List<V3[]>(); var l = new List<V3>(); foreach (V2 p in a) { V3 s = S(p), n = v3(0.620, p.y + 0.012, p.x); K.Add(new[] { s, s + v3(-0.022, 0.004, 0), n }); l.Add(n); } if (e == 0) { l.Add(v3(0.620, Low0, 1.187)); l.Add(v3(0.620, Low0, 2.145)); } else { l[1] = v3(0.620, Low1, -1.222); l[9] = v3(0.620, Low1, -2.074); l.RemoveAt(10); l.RemoveAt(0); } r.Net(e == 0 ? "houseF" : "houseR", "under", K, p => v3(0, 0.3 - p.y, cz - p.z), 0.7); r.Flat(e == 0 ? "houseFIn" : "houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray());
        }
        // what closes the sides below, before the front wheel and behind the rear one
        r.Net("lowF", "under", new List<V3[]> { new[] { S(arF[0]), v3(0.620, 0.612, 2.145) }, new[] { S(2.190, 0.585), v3(0.620, 0.575, 2.190) }, new[] { S(2.262, 0.620), v3(0.620, Low0, FrZ) } }, v3(0, -1, 0), 0.5);
        r.Net("lowR", "under", new List<V3[]> { new[] { S(arR[10]), v3(0.620, 0.602, -2.070) }, new[] { S(-2.350, 0.590), v3(0.620, 0.640, -2.350) }, new[] { S(Ze, 0.600), v3(0.620, Low1, Ze) } }, v3(0, -1, 0), 0.5);
        foreach (int e in new[] { 0, 1 }) { V3 p = S(e == 0 ? arF[10] : arR[0]); double z = e == 0 ? 1.187 : -1.205; r.Flat("lowE", "under", v3(0, 0, e == 0 ? 1 : -1), 0.5, v3(0.620, Low0, z), v3(p.x - 0.080, Low0, z), v3(p.x - 0.030, Low0 - 0.004, z), p, v3(0.620, Sy + 0.012, z)); }
        r.Flat("lowS", "under", v3(1, 0, 0), 0.5, v3(0.620, Low0, 2.145), v3(0.620, Low0, FrZ), v3(0.620, 0.575, 2.190), v3(0.620, 0.612, 2.145)); r.Flat("lowT", "under", v3(-1, 0, 0), 0.5, v3(0.620, 0.602, -2.070), v3(0.620, 0.640, -2.350), v3(0.620, Low1, Ze), v3(0.620, Low1, -2.074));
        // over the belt behind the doors, round the long window, and the rubber of the window
        V3[] w = F(wA), wi = F(Shrink(wA, 0.012), 0.006); var g = new List<V3> { F(-1.250, Belt), F(Dc, Belt), F(-0.980, 1.500), F(-0.918, 1.720), F(-0.885, 1.828), F(-1.600, 1.826), F(-2.300, 1.812) }; for (int i = 4; i >= 0; i--) g.Add(F(Ez(ye[i]), ye[i])); g.Add(F(-2.20, Belt)); g.Add(F(-1.60, Belt));
        r.Zip("quarterSide", "paint", Closed(w), Closed(g.ToArray()), v3(1, 0.1, 0)); r.Net("gasketS", "gasket", Pairs(Closed(wi), Closed(w)), v3(1, 0.1, 0), 0.8);
    }

    // ------------------------------------------------------------------ cowl, pillars, roof, the frame of the rear window
    static void Cab(Pc r, Pc m)
    {
        V3[] d = F(dA), g = ShieldE(false), o = ShieldE(true); { var a = new List<V3> { G(1.135) }; for (int i = 3; i >= 0; i--) a.Add(HoodP(0, aH[i]) + v3(0, -0.002, -0.007)); r.Zip("cowl", "dark", a.ToArray(), new[] { S(1.110, Belt), d[0], d[1], o[3], o[2], o[1], o[0] }, v3(0.1, 1, 0.3)); }
        r.Net("cowlEdge", "dark", new List<double>(aH).ConvertAll(a => { V3 p = a > 0.99 ? G(1.135) : HoodP(0, a) + v3(0, -0.002, -0.007); return new[] { p, p + v3(a > 0.99 ? -0.003 : 0, -0.034, 0.003) }; }), v3(0, 0, 1), 0.7);
        r.Zip("pillarF", "paint", new[] { o[3], o[4], o[5], o[6] }, new[] { d[1], d[2], d[3], d[4] }, v3(0.6, 0.3, 1)); var R = new List<V3[]>(); for (int i = 0; i < 8; i++) R.Add(RoofRow(i)); r.Zip("header", "paint", new[] { o[6], o[7], o[8], o[9] }, new[] { R[0][4], R[0][3], R[0][2], R[0][1], R[0][0] }, v3(0, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(g, o), v3(0, 0.4, 1), 0.8);
        r.Net("roof", "paint", R, v3(0, 1, 0)).Way(90);
        V3[] w = RearE(0.012, 0), wi = RearE(0, 0.006); var e = new List<V3> { Rp(0, Belt), Rp(0.42, Belt) }; for (int i = 0; i < 4; i++) e.Add(F(Ez(ye[i]), ye[i])); for (int i = 4; i >= 0; i--) e.Add(R[7][i]); r.Zip("gateUp", "bezel", w, e.ToArray(), v3(0, 0.3, -1)); r.Net("gasketR", "gasket", Pairs(wi, w), v3(0, 0.3, -1), 0.8);
        foreach (double x in new[] { -0.66, 0.06 }) { V3 a = Shield(Abs(x) / 0.85, 0.030) + v3(0, 0.008, 0.012), b = Shield(Abs(x + 0.46) / 0.85, 0.055) + v3(0, 0.008, 0.012); a.x = x; b.x = x + 0.46; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, b.x, b.y, b.z); m.Rod("wiperArm", "dark", 0.006, 3, x + 0.23, (a.y + b.y) / 2 + 0.006, (a.z + b.z) / 2 + 0.008, x + 0.36, 1.372, 1.150); }
        // the third brake lamp and the hinges of the rear window
        m.Box("lampTop", "tail", v3(0, 1.838, -2.520), v3(0.300, 0.022, 0.050), v3(0, 0, 0), "d", 1.0); foreach (int s in new[] { -1, 1 }) m.Box("gateHinge", "dark", Rp(0.330 * s, 1.794, -0.006), v3(0.070, 0.040, 0.022), v3(38, 0, 0), "d", 0.9);
        m.Rod("aerial", "dark", 0.004, 3, 0.846, 1.300, 1.250, 0.868, 1.980, 1.120);
    }

    // ------------------------------------------------------------------ front: chrome strips over, between and under two rows of lamps; grille and lamps lie a little behind them and are painted
    static V3 N(int i, double y, double d)
    {
        if (i == 4) { V3 e = S(FrZ, y); return d < 0 ? e + v3(0.005, 0, 0.004) : e; }
        double x = new[] { 0, 0.450, 0.768, 0.822 }[i], z = new[] { 2.402, 2.392, 2.352, 2.322 }[i]; return v3(x, y, z - d);
    }
    public static readonly V3 LampA = N(1, 1.038, 0.022), LampB = N(2, 1.038, 0.022);
    static List<V3[]> Strip(Func<int, V3[]> f) { var o = new List<V3[]>(); for (int i = 0; i < 5; i++) o.Add(f(i)); return o; }
    static void Nose(Pc r, Pc m)
    {
        const double d = 0.022, e = -0.010; V3[] top = { v3(0, 1.116, 2.372), v3(0.450, 1.116, 2.362), G(2.330), v3(0.832, 1.096, 2.302), S(FrZ, 1.040) }, bot = { v3(0, 0.776, 2.360), v3(0.450, 0.776, 2.352), v3(0.770, 0.776, 2.318), v3(0.822, 0.777, 2.294), S(FrZ, 0.780) };
        r.Net("frameT", "bumper", Strip(i => i == 4 ? new[] { top[4], top[4], top[4], top[4] } : new[] { top[i], N(i, i == 3 ? 1.092 : 1.106, e), N(i, i == 3 ? 1.083 : 1.092, e), N(i, i == 3 ? 1.080 : 1.088, d) }), v3(0.2, 0.2, 1), 1.4);
        r.Net("bar", "bumper", Strip(i => new[] { N(i, 0.987, d), N(i, 0.980, e), N(i, 0.919, e), N(i, 0.912, d) }), v3(0.2, 0, 1), 1.4);
        r.Net("frameB", "bumper", Strip(i => new[] { N(i, 0.805, d), N(i, 0.800, e), N(i, 0.784, e), bot[i] }), v3(0.2, -0.1, 1), 1.4);
        r.Net("grille", "grille", new List<V3[]> { new[] { N(0, 1.088, d), N(0, 0.987, d) }, new[] { N(1, 1.088, d), N(1, 0.987, d) } }, v3(0, 0, 1), 1.7); r.Net("grille", "grille", new List<V3[]> { new[] { N(0, 0.912, d), N(0, 0.805, d) }, new[] { N(1, 0.912, d), N(1, 0.805, d) } }, v3(0, 0, 1), 1.7);
        r.Net("lampU", "lamp", new List<V3[]> { new[] { N(1, 1.088, d), N(1, 0.987, d) }, new[] { N(2, 1.088, d), N(2, 0.987, d) } }, v3(0, 0, 1), 1.8); r.Net("lampL", "lamp", new List<V3[]> { new[] { N(1, 0.912, d), N(1, 0.805, d) }, new[] { N(2, 0.912, d), N(2, 0.805, d) } }, v3(0, 0, 1), 1.8);
        r.Net("turnU", "amber", new List<V3[]> { new[] { N(2, 1.088, d), N(2, 0.987, d) }, new[] { N(3, 1.080, d), N(3, 0.987, d) }, new[] { S(FrZ, 1.040), N(4, 0.987, d) } }, v3(0.5, 0, 1), 1.8); r.Net("turnL", "amber", new List<V3[]> { new[] { N(2, 0.912, d), N(2, 0.805, d) }, new[] { N(3, 0.912, d), N(3, 0.805, d) }, new[] { N(4, 0.912, d), N(4, 0.805, d) } }, v3(0.5, 0, 1), 1.8);
        foreach (double y in new[] { 1.0375, 0.8585 }) { r.Box("post", "bumper", v3(0.462, y, 2.380), v3(0.026, 0.104, 0.034), v3(0, 3, 0), "bud", 1.2); r.Box("post2", "bumper", v3(0.770, y, 2.342), v3(0.014, 0.104, 0.030), v3(0, 14, 0), "bud", 1.2); }
        // behind the frame a dark shelf under the edge of the hood
        r.Flat("shelfC", "dark", v3(0.2, 1, 0.5), 0.6, top[2], G(2.262), G(2.262) + v3(-0.030, -0.034, 0)); r.Zip("shelf", "dark", new[] { top[0], top[1], top[2] }, new[] { v3(0, 1.092, 2.275), v3(0.400, 1.092, 2.275), v3(0.700, 1.092, 2.275), G(2.262) + v3(-0.030, -0.034, 0) }, v3(0, 1, 0), 0.6);
        // bumper: a black pad above, a round chrome face below, that runs back at both ends
        var st = new[] { new[] { 0, 2.492, 0, 1.0, 0 }, new[] { 0.400, 2.486, 0.04, 1.0, 0 }, new[] { 0.720, 2.456, 0.16, 0.98, 0 }, new[] { 0.872, 2.392, 0.50, 0.86, 0 }, new[] { 0.938, 2.300, 0.94, 0.34, 0 }, new[] { 0.956, 2.170, 1.0, 0.02, 0 } };
        var sec = new[] { new[] { 0.774, 0.100 }, new[] { 0.778, 0.034 }, new[] { 0.768, 0.004 }, new[] { 0.748, 0 }, new[] { 0.704, 0.004 }, new[] { 0.664, 0 }, new[] { 0.618, 0.012 }, new[] { 0.596, 0.044 }, new[] { 0.606, 0.110 } }; var D = Bumper(st, sec, 5, 2.170); D[5][0] = v3(S(2.170, 0.774).x - 0.004, 0.774, 2.170); D[5][8] = v3(S(2.170, 0.606).x - 0.03, 0.606, 2.170);
        r.Net("bumperTop", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2], b[3], b[4] }), v3(0.3, 1, 0.5), 1.2); r.Net("bumperF", "bumper", D.ConvertAll(b => new[] { b[4], b[5], b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.2, 1), 1.4); r.Net("bumperIn", "dark", new List<V3[]> { new[] { D[0][0], D[0][8] }, new[] { D[1][0], D[1][8] }, new[] { D[3][0], D[3][8] }, new[] { D[4][0], D[4][8] }, new[] { D[5][0], D[5][8] } }, v3(-0.4, 0, -1), 0.5); r.Flat("bumperEnd", "bumper", v3(0, 0, -1), 0.7, D[5]);
        // the black apron below it, and from the frame down behind the bumper to the floor of the engine bay
        r.Net("apron", "dark", new List<V3[]> { new[] { v3(0, 0.625, 2.440), v3(0, 0.480, 2.400), v3(0, Low0, 2.290) }, new[] { v3(0.400, 0.625, 2.434), v3(0.400, 0.480, 2.394), v3(0.400, Low0, 2.290) }, new[] { v3(0.720, 0.625, 2.404), v3(0.700, 0.485, 2.366), v3(0.680, Low0, 2.280) }, new[] { v3(0.878, 0.625, 2.320), v3(0.850, 0.505, 2.290), v3(0.780, 0.520, 2.250) }, new[] { v3(0.915, 0.625, 2.200), v3(0.885, 0.540, 2.200), v3(0.800, 0.585, 2.200) } }, p => v3(p.x * 0.4, -0.5, 1), 0.8);
        r.Net("chin", "dark", new List<V3[]> { new[] { bot[0], v3(0, 0.62, 2.320), v3(0, Low0, FrZ) }, new[] { bot[1], v3(0.450, 0.62, 2.316), v3(0.450, Low0, FrZ) }, new[] { bot[2], v3(0.700, 0.62, 2.300), v3(0.620, Low0, FrZ) }, new[] { bot[3], v3(0.800, 0.65, 2.280), v3(0.760, 0.560, 2.268) }, new[] { bot[4], S(2.270, 0.700), S(2.262, 0.620) } }, v3(0, 0, 1), 0.6);
        foreach (int s in new[] { -1, 1 }) m.Box("hook", "under", v3(0.400 * s, 0.560, 2.440), v3(0.045, 0.045, 0.090), v3(0, 0, 0), "b", 0.6);
    }

    // ------------------------------------------------------------------ back: corners with the high lamps, sill under the tailgate, bumper with its step, plate
    public const double GateX = 0.800, GateY = 0.786; public static readonly Func<double, double> Zt = L(0.750, -2.898, 0.950, -2.906, 1.100, -2.899, 1.225, -2.880, Belt, -2.862); const double Bul = 0.072;
    static V3 Gt(double x, double y, double d = 0) { return v3(x, y, Zt(y) + Bul * Pow(x / GateX, 2) + d); }
    public static readonly V3 GateHinge = v3(0, GateY, -2.880); public const double LampT = 1.256, LampM = 1.095, LampB0 = 0.930;
    static void Tail(Pc r, Pc m)
    {
        Func<double, V3> j = y => Gt(GateX + 0.006, y, 0.003), s = y => S(Ze, y), c = y => { V3 a = j(y), b = s(y); return Mix(a, b, 0.74) + v3(0.008, 0, -0.010); };
        r.Net("cornerUp", "paint", new List<double> { Belt, LampT }.ConvertAll(y => new[] { j(y), c(y), s(y) }), v3(0.4, 0, -1)); r.Net("tail", "tail", new List<double> { LampT, Ts, Tm, LampB0 }.ConvertAll(y => new[] { j(y), c(y), s(y) }), v3(0.4, 0, -1), 1.9); r.Net("cornerLow", "paint", new List<double> { 0.930, 0.800, 0.700, 0.600 }.ConvertAll(y => new[] { j(y), c(y), s(y) }), v3(0.4, 0, -1));
        r.Flat("cornerTop", "gasket", v3(0, 1, 0), 0.8, j(Belt), c(Belt), s(Belt), F(Ze, Belt), v3(0.780, Belt, -2.765));
        // the side of the opening, seen when the tailgate is down; the sill
        r.Net("jamb", "paint", new List<double> { Belt, Ts, Tm, 0.930, 0.800, GateY }.ConvertAll(y => new[] { j(y), v3(GateX + 0.006, y, -2.772), v3(0.780, y, -2.765) }), v3(-1, 0, -0.3), 0.8);
        Func<double, V3[]> sl = x => { double z = Bul * Pow(x / GateX, 2) + 0.003; return new[] { v3(x > 0.7 ? 0.780 : x, 0.760, -2.765), v3(x, 0.776, -2.850 + z), v3(x, 0.772, -2.895 + z), v3(x, 0.690, -2.895 + z), v3(x, 0.640, -2.865 + z) }; };
        r.Net("sillR", "paint", new List<V3[]> { sl(0), sl(0.42), sl(GateX + 0.006) }, p => v3(0, p.z > -2.86 ? 1 : 0.1, -1)); { V3[] a = sl(GateX + 0.006); r.Flat("sillEnd", "paint", v3(-1, 0, 0), 0.6, j(GateY), v3(GateX + 0.006, GateY, -2.772), a[0], a[1]); r.Flat("sillEnd2", "paint", v3(1, 0, 0), 0.5, j(GateY), a[1], a[2], a[3], j(0.700)); r.Net("lowB", "under", new List<V3[]> { new[] { sl(0)[4], v3(0, Low1, Ze) }, new[] { sl(0.42)[4], v3(0.42, Low1, Ze) }, new[] { a[4], v3(0.620, Low1, Ze) } }, v3(0, -1, 0), 0.5); r.Flat("lowC", "under", v3(0, -1, 0), 0.5, a[4], j(0.600), c(0.600), s(0.600), v3(0.620, Low1, Ze)); r.Flat("sillEnd3", "paint", v3(1, 0, 0), 0.5, a[3], a[4], j(0.600), j(0.700)); }
        var st = new[] { new[] { 0, -3.072, 0, -1.0, 0 }, new[] { 0.420, -3.064, 0.03, -1.0, 0 }, new[] { 0.740, -3.034, 0.16, -0.98, 0 }, new[] { 0.890, -2.980, 0.52, -0.85, 0 }, new[] { 0.950, -2.890, 0.95, -0.30, 0 }, new[] { 0.956, -2.740, 1.0, -0.02, 0 } };
        var sec = new[] { new[] { 0.764, 0.200 }, new[] { 0.768, 0.030 }, new[] { 0.758, 0.002 }, new[] { 0.742, 0 }, new[] { 0.696, 0.004 }, new[] { 0.655, 0.002 }, new[] { 0.606, 0.014 }, new[] { 0.582, 0.044 }, new[] { 0.594, 0.120 } }; var D = Bumper(st, sec, 4, -2.740); foreach (int i in new[] { 0, 1, 2 }) D[i][0] = v3(st[i][0], 0.764, -2.890 + (i == 2 ? 0.055 : i == 1 ? 0.020 : 0)); D[3][0] = v3(0.830, 0.764, -2.800); D[4][0] = v3(0.905, 0.764, -2.785); D[5][0] = v3(S(-2.740, 0.764).x - 0.004, 0.764, -2.740); D[5][8] = v3(S(-2.740, 0.606).x - 0.02, 0.606, -2.740);
        r.Net("bumperTopR", "bumper", D.ConvertAll(b => new[] { b[0], b[1], b[2], b[3], b[4] }), v3(0.3, 1, -0.5), 1.2); r.Net("bumperR", "bumper", D.ConvertAll(b => new[] { b[4], b[5], b[6], b[7], b[8] }), p => v3(p.x * 0.5, -0.2, -1), 1.4); r.Net("bumperInR", "dark", new List<V3[]> { new[] { D[0][0], D[0][8] }, new[] { D[2][0], D[2][8] }, new[] { D[3][0], D[3][8] }, new[] { D[4][0], D[4][8] }, new[] { D[5][0], D[5][8] } }, v3(-0.4, 0, 1), 0.5); r.Flat("bumperEndR", "bumper", v3(0, 0, 1), 0.7, D[5]);
        m.Box("plateR", "plate", v3(0, 0.672, -3.071), v3(0.300, 0.150, 0.014), v3(3, 0, 0), "f", 1.6); m.Box("step", "dark", v3(0, 0.566, -2.985), v3(0.560, 0.030, 0.130), v3(0, 0, 0), "f", 0.8);
        // the filler behind its round lid, on the left
        m.Spin("neck", "dark", FuelAt, FuelAxis, 10, true, 1.0, 0.0015, 0.066, 0.0020, 0.032, 0.0100, 0.030, 0.0110, 0.0001);
    }
    public static readonly V3 FuelAt = M(S(-2.560, 0.920)), FuelAxis = v3(-1, 0, 0);

    // ------------------------------------------------------------------ below: frame, axles, springs, shafts, tank, pipe
    static void Under(Pc r, Pc m)
    {
        V3 dn = v3(0, -1, 0); Func<double, double, double, V3[]> box = (z, a, b) => new[] { v3(0.395, b, z), v3(0.395, a, z), v3(0.465, a, z), v3(0.465, b, z) }; r.Net("rail", "under", new List<V3[]> { box(2.32, 0.430, 0.488), box(2.00, 0.420, 0.488), box(1.10, 0.405, 0.488), box(-1.10, 0.405, 0.488), box(-1.32, 0.560, 0.695), box(-2.02, 0.560, 0.695), box(-2.30, 0.510, 0.695), box(-2.820, 0.510, 0.695) }, p => v3(p.x - 0.43, p.y - 0.6, 0), 0.6);
        r.Net("floorLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(S(arF[10]).x - 0.080, Low0, 1.187) }, new[] { v3(0, Low0, -1.205), v3(S(arR[0]).x - 0.080, Low0, -1.205) } }, dn, 0.5); r.Net("floorRise", "under", new List<V3[]> { new[] { v3(0, Low0, -1.205), v3(0, Low1, -1.215) }, new[] { v3(0.625, Low0, -1.205), v3(0.625, Low1, -1.215) } }, v3(0, 0, -1), 0.4); r.Net("floorBack", "under", new List<V3[]> { new[] { v3(0, Low1, -1.215), v3(0.625, Low1, -1.215) }, new[] { v3(0, Low1, Ze), v3(0.625, Low1, Ze) } }, dn, 0.4);
        r.Rod("armF", "under", 0.030, 5, 0.300, 0.440, AxF + 0.10, 0.700, 0.360, AxF, 0.300, 0.440, AxF - 0.14); r.Rod("halfF", "under", 0.022, 6, 0.10, 0.410, AxF, 0.72, HubY, AxF); r.Rod("axleR", "under", 0.045, 6, 0, HubY, AxR, 0.72, HubY, AxR); r.Rod("spring", "under", 0.028, 4, 0.510, 0.530, AxR - 0.62, 0.510, 0.490, AxR - 0.30, 0.510, 0.470, AxR, 0.510, 0.480, AxR + 0.30, 0.510, 0.500, AxR + 0.60);
        r.Rod("shock", "grey", 0.026, 6, 0.570, 0.420, AxR + 0.10, 0.500, 0.680, AxR + 0.26); m.Spin("diffF", "under", v3(-0.050, 0.410, AxF - 0.02), v3(0, 0, 1), 8, false, 0.5, -0.13, 0.05, -0.05, 0.10, 0.06, 0.11, 0.11, 0.07, 0.12, 0.0001); m.Spin("diffR", "under", v3(0, HubY, AxR + 0.01), v3(0, 0, -1), 8, false, 0.5, -0.13, 0.05, -0.05, 0.14, 0.06, 0.15, 0.12, 0.09, 0.13, 0.0001);
        m.Box("case", "under", v3(-0.03, 0.440, 0.20), v3(0.32, 0.150, 0.60), v3(0, 0, 0), "u", 0.5); m.Rod("shaftR", "under", 0.034, 6, 0, 0.430, -0.10, 0, 0.415, -1.54); m.Rod("shaftF", "under", 0.024, 6, -0.120, 0.425, 0.48, -0.060, 0.415, 1.54); m.Rod("tie", "under", 0.014, 4, -0.66, 0.385, AxF + 0.18, 0.66, 0.385, AxF + 0.18);
        m.Box("tank", "under", v3(-0.05, 0.580, -2.420), v3(0.72, 0.220, 0.60), v3(0, 0, 0), "u", 0.5); r.Rod("pipe", "under", 0.030, 6, 0.320, 0.445, 1.05, 0.330, 0.445, -1.00, 0.345, 0.520, -1.28, 0.345, 0.620, -1.66, 0.560, 0.570, -2.12, 0.700, 0.545, -2.50, 0.780, 0.530, -2.66); m.Spin("muffler", "under", v3(0.330, 0.440, -0.55), v3(0, 0, 1), 8, true, 0.5, -0.30, 0.03, -0.27, 0.095, 0.27, 0.095, 0.30, 0.03);
    }

    // ------------------------------------------------------------------ engine bay
    static void Bay(Pc r, Pc m)
    {
        // a lip under the edge of the opening, so there is no light beside the hood; a shelf over the wheel, the inner wall
        var E = new List<V3[]>(); var B = new List<V3[]>(); foreach (double z in zG) { V3 g = G(z); E.Add(new[] { g, v3(g.x - 0.006, g.y - 0.034, z) }); } r.Net("flange", "bay", E, v3(-1, 0, 0), 0.6); r.Flat("flangeF", "dark", v3(-1, 0.2, 0), 0.6, G(2.330), G(2.262), G(2.262) + v3(-0.006, -0.034, 0), G(2.262) + v3(-0.030, -0.034, 0));
        foreach (double z in new[] { WallZ, 1.135, 1.460, 1.770, 2.020, 2.170, WallF }) { V3 g = G(Max(1.135, z)); B.Add(new[] { v3(g.x - 0.006, g.y - 0.034, z), v3(0.745, 1.062, z), v3(0.660, 1.042, z), v3(WallX, 1.022, z), v3(WallX, 0.700, z), v3(WallX, Low0 + 0.012, z) }); } r.Net("bay", "bay", B, v3(-1, 0.4, 0), 0.8);
        B = new List<V3[]>(); foreach (double a in aH) { V3 p = a > 0.99 ? G(1.135) + v3(-0.006, 0, 0) : HoodP(0, a) + v3(0, -0.002, -0.004); B.Add(new[] { p + v3(0, -0.034, 0), p + v3(0, -0.040, WallZ - p.z), v3(Min(p.x, 0.745), 1.062, WallZ), v3(Min(p.x, WallX + 0.055 * a), 1.022 + 0.020 * a, WallZ), v3(Min(p.x, WallX), Low0 + 0.012, WallZ) }); } r.Net("firewall", "bay", B, v3(0, 0.2, 1), 0.8);
        // the wall in front that carries the radiator
        r.Net("support", "bay", new List<V3[]> { new[] { v3(0, 1.092, FrZ), v3(0, 1.078, WallF), v3(0, 0.70, WallF), v3(0, Low0 + 0.012, WallF) }, new[] { v3(0.400, 1.092, FrZ), v3(0.400, 1.078, WallF), v3(0.400, 0.70, WallF), v3(0.400, Low0 + 0.012, WallF) }, new[] { v3(0.700, 1.092, FrZ), v3(0.640, 1.060, WallF), v3(WallX, 0.70, WallF), v3(WallX, Low0 + 0.012, WallF) }, new[] { v3(0.700, 1.092, FrZ), v3(0.745, 1.062, WallF), v3(0.660, 1.042, WallF), v3(WallX, 1.022, WallF) }, new[] { G(2.262) + v3(-0.030, -0.034, 0), G(2.262) + v3(-0.006, -0.034, 0), v3(0.745, 1.062, WallF), v3(0.660, 1.042, WallF) } }, v3(0, 0.2, -1), 0.7);
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, Low0 + 0.012, WallZ), v3(WallX, Low0 + 0.012, WallZ) }, new[] { v3(0, Low0 + 0.012, WallF), v3(WallX, Low0 + 0.012, WallF) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, Low0, WallZ - 0.02), v3(0.625, Low0, WallZ - 0.02) }, new[] { v3(0, Low0, FrZ), v3(0.625, Low0, FrZ) } }, v3(0, -1, 0), 0.4);
    }

    // ------------------------------------------------------------------ doors
    static V3 Cd(double z, double y) { return v3(S(z, y).x - 0.060, y, z); }
    /// <summary>The front edge of the panel inside the front door.</summary>
    static double Zd(double y) { return Min(1.040, Cf(y) - 0.030); }
    static readonly double[] yc5 = { 0.562, 0.740, 0.950, 1.100, Ts }, yl = { Sy, 0.700, 0.920, Tm, Ts, Belt };
    static V3[] DnF() { V3[] n = F(dA, 0.055); n[0] = F(1.040, Belt, 0.055); n[1] = F(0.985, 1.318, 0.055); n[2].z -= 0.018; n[3].z -= 0.016; n[4].z -= 0.012; return n; }
    static V3[] DnR() { return F(dR, 0.055); }
    static void Doors()
    {
        var f = new Pc("doorR"); var g = new Pc("doorBR"); V3[] nF = DnF(), nR = DnR();
        // outside: the skin from cut to cut, the ledge under the window, its frame
        Action<Pc, string, Func<double, double>, Func<double, double>> skin = (p, n, a, b) => { var K = new List<V3[]>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) K.Add(Array.ConvertAll(yl, y => S(a(y) + (b(y) - a(y)) * t, y))); p.Net(n, "paint", K, v3(1, 0.1, 0)).Soft = 25; }; skin(f, "doorF", Cf, Cb); skin(g, "doorB", Cb, Cc);
        Action<Pc, double[], double[], V3[], double, double> upper = (p, da, ia, n, z0, z1) =>
        {
            V3[] d = F(da), i = F(ia, 0.010), w = F(ia, 0.045); int nd = d.Length, ni = i.Length, sh = nd - ni; double m1 = ia[0] + (ia[ia.Length - 2] - ia[0]) * 0.35, m2 = ia[0] + (ia[ia.Length - 2] - ia[0]) * 0.68; V3 a1 = F(m1, 1.290, 0.010), a2 = F(m2, 1.290, 0.010);
            var lo = new List<V3>(); foreach (double t in new[] { 0, 0.35, 0.68, 1 }) lo.Add(S(z0 + (z1 - z0) * t, Belt)); var hi = new List<V3>(); if (sh == 1) { hi.Add(d[0]); hi.Add(d[1]); } else hi.Add(d[0]); hi.Add(i[0]); hi.Add(a1); hi.Add(a2); hi.Add(i[ni - 1]); hi.Add(d[nd - 1]); p.Zip("doorSill", "gasket", lo.ToArray(), hi.ToArray(), v3(0.3, 1, 0));
            var o = new V3[ni]; Array.Copy(d, sh, o, 0, ni); var nn = new V3[ni]; Array.Copy(n, sh, nn, 0, ni); p.Net("doorFrame", "paint", Pairs(o, i), v3(1, 0.2, 0));
            { var a = new List<V3>(i) { a2, a1, i[0] }; var b = new List<V3>(w) { F(m2, 1.290, 0.045), F(m1, 1.290, 0.045), w[0] }; p.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), q0 => v3(0, 1.53 - q0.y, (ia[0] + ia[ia.Length - 2]) / 2 - q0.z), 0.7); }
            p.Net("frameIn", "roofin", Pairs(w, nn), v3(-1, -0.2, 0), 0.8); if (sh == 1) p.Flat("frameFoot", "roofin", v3(-1, 0, 0), 0.6, w[0], n[1], n[0]);
            // the panel inside: cloth and vinyl with an armrest, painted
            var K = new List<V3[]>(); double[] tt = { 0, 0.35, 0.68, 1 }; for (int c = 0; c < 4; c++) { double t = tt[c]; Func<double, double> zz = y => (sh == 1 ? Zd(y) : z0) + (z1 - (sh == 1 ? Zd(y) : z0)) * t; var l = new List<V3>(); foreach (double y in yc5) l.Add(Cd(zz(y), y)); l.Add(c == 0 ? n[0] : c == 3 ? n[nd - 1] : F(zz(Belt), Belt, 0.055)); l.Add(c == 0 ? w[0] : c == 3 ? w[ni - 1] : F(c == 1 ? m1 : m2, 1.290, 0.045)); K.Add(l.ToArray()); } p.Net(sh == 1 ? "cardF" : "cardB", "card", K, v3(-1, 0.1, 0), 1.1);
        };
        upper(f, dA, iA, nF, 1.110, Db); upper(g, dR, iR, nR, Db, Dc);
        f.Box("armF", "vinyl", v3(0.856, 0.905, 0.260), v3(0.080, 0.060, 0.560), v3(0, 0, 0), "r", 0.9); g.Box("armB", "vinyl", v3(0.856, 0.905, -0.560), v3(0.080, 0.060, 0.460), v3(0, 0, 0), "r", 0.9); f.Box("crank", "grey", v3(0.880, 0.800, 0.560), v3(0.024, 0.020, 0.120), v3(48, 0, 0), "r", 0.9); g.Box("crank", "grey", v3(0.880, 0.800, -0.320), v3(0.024, 0.020, 0.120), v3(48, 0, 0), "r", 0.9);
        f.Box("handleF", "dark", S(0.022, 1.122) + v3(0.004, 0, 0), v3(0.022, 0.060, 0.150), v3(0, 0, -6), "l", 1.4); g.Box("handleB", "dark", S(-0.955, 1.122) + v3(0.004, 0, 0), v3(0.022, 0.060, 0.150), v3(0, 0, -6), "l", 1.4);
        V3 mc = MirrorAt; f.Box("mirror", "dark", mc, v3(0.205, 0.130, 0.105), v3(0, 6, 0), "b", 1.0, 0.90); f.Box("mirrorB", "glassy", mc + v3(0.004, 0, -0.050), v3(0.180, 0.110, 0.010), v3(0, 6, 0), "f", 1.5); f.Box("mirrorArm", "dark", v3(0.893, 1.330, 0.945), v3(0.060, 0.070, 0.120), v3(0, 0, 0), "", 0.8);
        Low["doorR"] = f; Low["doorBR"] = g; Low["doorL"] = f.Other("doorL"); Low["doorBL"] = g.Other("doorBL");
    }
    public static readonly V3 MirrorAt = v3(1.010, 1.345, 0.930);

    // ------------------------------------------------------------------ hood and tailgate
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.009, 0.001), fold2 = a => HoodP(6, a) + v3(0, -0.011, -0.050);
        h.Net("hood", "paint", Wide(aH, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.S[0].Soft = 24; h.Net("lip", "paint", Wide(aH, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.960, p.y - 0.032 + (a > 0.99 ? 0.010 : 0), p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 0.45, 0.78, 1 }; int[] kk = { 0, 2, 4, 5 }; h.Net("hoodIn", "hoodin", Wide(al, a => Array.ConvertAll(kk, k => hu(k, a))), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(5, a)), Row(aH, fold2), dn, 0.8);
        h.Zip("rimB", "dark", Row(aH, a => HoodP(0, a)), Row(al, a => hu(0, a)), v3(0, 0, -1), 0.6); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); h.Zip("rimS", "dark", new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(2, 1)), w(hu(4, 1)), w(hu(5, 1)), w(fold2(1)) }, v3(s, 0, 0), 0.6); } Low["hood"] = h;

        // the tailgate: a sheet that is round from side to side; inside a flat panel
        var g = new Pc("t"); double[] gy = { 1.2692, 1.225, 1.100, 0.950, 0.792 }, gx = { 0, 0.42, GateX }; Func<double, double, V3> o = (x, y) => Gt(x, y, -0.004), n = (x, y) => v3(x, y, -2.800);
        g.Net("gate", "trunkface", new List<double>(gx).ConvertAll(x => Array.ConvertAll(gy, y => o(x, y))), v3(0, 0, -1), 1.2).Soft = 25; g.Net("gateIn", "gatein", new List<double>(gx).ConvertAll(x => new[] { n(x * 0.985, 1.2692), n(x * 0.985, 1.05), n(x * 0.985, 0.792) }), v3(0, 0, 1), 1.0); g.Net("gateTop", "paint", new List<double>(gx).ConvertAll(x => new[] { o(x, 1.2692), n(x * 0.985, 1.2692) }), up, 0.8); g.Net("gateLow", "paint", new List<double>(gx).ConvertAll(x => new[] { o(x, 0.792), n(x * 0.985, 0.792) }), dn, 0.7); g.Zip("gateSide", "paint", Array.ConvertAll(gy, y => o(GateX, y)), new[] { n(GateX * 0.985, 1.2692), n(GateX * 0.985, 1.05), n(GateX * 0.985, 0.792) }, v3(1, 0, 0), 0.7);
        var t0 = new Pc("trunk"); t0.Put(g); t0.Put(g.Other("trunkL")); t0.Box("grip", "dark", v3(0, 1.128, Zt(1.128) - 0.008), v3(0.170, 0.062, 0.018), v3(4, 0, 0), "f", 1.3); Low["trunk"] = t0;
    }
    public static readonly V3 HoodHinge = v3(0, 1.330, 1.155);

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a tall tyre with blocks, a silver cast wheel whose six spokes are painted
        var w = new Pc("wheel") { Soft = 42 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 18, true, 1.9, 0.112, 0.402, 0.132, 0.360, 0.134, 0.300, 0.124, 0.250, 0.108, 0.232, 0.082, 0.216, 0.074, 0.150, 0.084, 0.080, 0.096, 0.050, 0.098, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 18, false, 0.9, -0.112, 0.402, 0.112, 0.402); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 18, true, 0.6, 0.112, 0.402, 0.130, 0.340, 0.040, 0.235, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Pc p = new Pc("glass_front") { Glass = true, Soft = 60 }; p.Net("glass_front", "glass", Wide(uW, u => new[] { Shield(u, -0.012), Shield(u, 0.5), Shield(u, 1.012) }.Clone() as V3[]), v3(0, 0.4, 1)); foreach (Sh s in p.S) for (int i = 0; i < s.P.Count; i++) s.P[i] = v3(s.P[i].x * 1.006, s.P[i].y - 0.001, s.P[i].z - 0.003); Low["glass_front"] = p;
        p = new Pc("glass_rear") { Glass = true, Soft = 60 }; p.Net("glass_rear", "glass", Pairs(Loopish(RearE(0.006, 0.010), true), Loopish(RearE(0.006, 0.010), false)), v3(0, 0.3, -1)); Low["glass_rear"] = p;
        Func<string, double[], double, Pc> pane = (n, a, d) => { var g = new Pc(n) { Glass = true, Soft = 60 }; var o = new List<V2>(); a = Shrink(a, -0.008); for (int i = 0; i < a.Length; i += 2) o.Add(q(a[i], a[i + 1])); g.Face(n.Substring(0, n.Length - 1), "glass", o, null, e => F(e.x, e.y, d), v3(1, 0.1, 0)); return g; };
        Low["glass_doorR"] = pane("glass_doorR", iA, 0.020); Low["glass_doorL"] = Low["glass_doorR"].Other("glass_doorL"); Low["glass_doorBR"] = pane("glass_doorBR", iR, 0.020); Low["glass_doorBL"] = Low["glass_doorBR"].Other("glass_doorBL"); Low["glass_quarterR"] = pane("glass_quarterR", Shrink(wA, 0.018), 0.012); Low["glass_quarterL"] = Low["glass_quarterR"].Other("glass_quarterL");
        var fu = new Pc("fuel"); fu.Spin("fuel", "paint", FuelAt, FuelAxis, 12, true, 1.6, 0.0005, 0.0755, 0.0135, 0.0735, 0.0165, 0.0680, 0.0165, 0.0001); fu.Spin("fuelIn", "dark", FuelAt + FuelAxis * 0.0125, FuelAxis * -1, 12, true, 0.6, 0, 0.0725, 0.001, 0.0001); Low["fuel"] = fu;
    }
    /// <summary>The rear window as a net of stations across the car: its upper or its lower edge.</summary>
    static V3[] Loopish(V3[] e, bool top) { V3[] h = top ? new[] { e[5], e[4], e[3] } : new[] { e[0], e[1], e[2] }; return new[] { M(h[2]), M(h[1]), h[0], h[1], h[2] }; }
}