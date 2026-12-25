using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The long four-door saloon of 1987 in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0.
/// </summary>
static class Men
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.535, AxR = -1.535, HubY = 0.320, HubX = 0.772, Db = -0.250, WallF = 0.80, WallR = 2.17, WallX = 0.610, Sb = 0.245, Dl = 0.335, S0 = 0.465, S1 = 0.525, Bt = 0.548;
    public static readonly V3 SteerAt = new V3(-0.385, 0.865, 0.310), SteerAxis = new V3(0, 0.40, -0.9165);

    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double z, double y) { return new V2(z, y); }
    static List<V2> Ln(params V2[] p) { return new List<V2>(p); }
    static double Sm(double a, double b, double x) { double t = Max(0, Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static Func<double, double> L(params double[] a) { return Cad.L(a); }
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }
    /// <summary>Both halves of something drawn for the right half: f(u) for u from 0 (middle) to 1.</summary>
    static V3[] Row(double[] us, Func<double, V3> f) { var l = Wide(us, u => new[] { f(u) }); var o = new V3[l.Count]; for (int i = 0; i < o.Length; i++) o[i] = l[i][0]; return o; }
    static List<V3[]> Wide(double[] us, Func<double, V3[]> f) { var o = new List<V3[]>(); for (int i = us.Length - 1; i > 0; i--) o.Add(Array.ConvertAll(f(us[i]), p => v3(-p.x, p.y, p.z))); foreach (double u in us) o.Add(f(u)); return o; }

    // ------------------------------------------------------------------ the sides, measured: lines that run along the car
    /// <summary>The thin line under the shoulder, the crease in the middle of the side, the shoulder itself and the lower edge of the windows.</summary>
    public static readonly Func<double, double>
        Up = L(1.985, 0.797, 1.802, 0.818, 1.409, 0.839, 0.813, 0.857, 0.21, 0.866, -0.40, 0.881, -0.789, 0.886, -1.409, 0.896, -1.71, 0.899, -2.183, 0.898, -2.53, 0.891),
        Cr = L(1.985, 0.765, 1.50, 0.771, 0.81, 0.776, -0.27, 0.787, -1.37, 0.800, -2.18, 0.810, -2.53, 0.812),
        Ty = L(1.985, 0.828, 1.72, 0.866, 1.45, 0.889, 1.15, 0.906, 0.875, 0.915, 0.700, 0.926, -0.25, 0.950, -1.394, 0.968, -1.80, 0.962, -2.15, 0.951, -2.35, 0.941, -2.45, 0.934, -2.53, 0.926),
        Bl = L(0.70, 0.948, -0.25, 0.957, -1.41, 0.978);
    static readonly Func<double, double> End = L(1.985, -0.026, 1.85, -0.012, 1.55, 0, -1.75, 0, -1.95, -0.012, -2.20, -0.036, -2.45, -0.070, -2.53, -0.084);
    static double SideX(double z, double y)
    {
        double[] Y = { Sb, Dl, S0, S1, Cr(z), Up(z), Ty(z) }, X = { 0.852, 0.874, 0.893, 0.904, 0.896, 0.871, 0.826 }; int i = 0; while (i < 5 && y > Y[i + 1]) i++; return X[i] + (X[i + 1] - X[i]) * (y - Y[i]) / (Y[i + 1] - Y[i]) + End(z);
    }
    static V3 S(double z, double y) { return v3(SideX(z, y), y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 T2(double z) { return S(z, Ty(z)); }

    // edges shared by the doors and what lies beside them, from below
    static readonly V2[] pF = { q(0.758, Dl), q(0.792, S0), q(0.802, S1), q(0.806, Cr(0.806)), q(0.772, Up(0.772)), q(0.700, Ty(0.700)) }, pB = { q(-0.268, Dl), q(-0.253, S0), q(-0.247, S1), q(-0.246, Cr(-0.246)), q(-0.249, Up(-0.249)), q(Db, Ty(Db)) },
        pR = { q(-1.048, Dl), q(-1.112, S0), q(-1.143, S1), q(-1.205, 0.613), q(-1.280, 0.691), q(-1.357, 0.751), q(-1.389, Cr(-1.389)), q(-1.400, Up(-1.400)), q(-1.394, Ty(-1.394)) };
    static readonly double[] zF = { 0.700, 0.875, 1.15, 1.45, 1.72, 1.985 }, zR = { -1.394, -1.80, -2.15, -2.35, -2.45, -2.53 };
    public static readonly V2[] arF = { q(1.862, Bt), q(1.798, 0.593), q(1.701, 0.668), q(1.603, 0.707), q(1.525, 0.713), q(1.466, 0.711), q(1.367, 0.687), q(1.267, 0.627), q(1.207, 0.544), q(1.172, S1), q(1.148, S0), q(1.085, Dl), q(1.058, Sb) };
    public static readonly V2[] arR = { q(-1.095, Sb), q(-1.117, Dl), q(-1.158, S0), q(-1.185, S1), q(-1.214, 0.541), q(-1.252, 0.574), q(-1.338, 0.628), q(-1.435, 0.668), q(-1.533, 0.681), q(-1.634, 0.670), q(-1.737, 0.631), q(-1.826, 0.563), q(-1.872, Bt) };

    // the plane of the side windows; d = how far in
    static V3 Fr(double z, double y, double d = 0) { return v3(0.8135 - 0.40 * (y - 0.957) - d, y, z); }
    static V3 Fb(double z, double d = 0) { return Fr(z, Bl(z), d); }
    static V3[] Fr(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = Fr(zy[i * 2], zy[i * 2 + 1], d); return o; }
    static readonly double[] dF = { 0.655, Bl(0.655), 0.553, 1.068, 0.440, 1.183, 0.345, 1.280, 0.262, 1.334, 0.150, 1.352, -0.050, 1.354, Db, 1.354 }, iF = { 0.614, Bl(0.614), 0.512, 1.056, 0.405, 1.160, 0.300, 1.261, 0.232, 1.299, 0.135, 1.313, -0.050, 1.316, -0.198, 1.317 },
        dR = { Db, 1.354, -0.550, 1.356, -0.800, 1.355, -0.955, 1.347, -1.050, 1.318, -1.160, 1.222, -1.290, 1.095, -1.408, Bl(-1.408) }, iR = { -0.303, 1.318, -0.550, 1.319, -0.790, 1.317, -0.935, 1.308, -1.010, 1.280, -1.110, 1.193, -1.225, 1.085, -1.332, Bl(-1.332) };
    static readonly V3 bF = new V3(0.806, 0.944, 0.690), bR = new V3(0.802, 0.976, -1.412);      // ends of the belt line under the windows
    static readonly double[] tA = { 0, 0.28, 0.57, 0.82, 1 };      // where the pillar's corners lie along the edge of the windshield
    /// <summary>Inner side of the front door's window frame: beside the windshield it follows the glass, over the door it is 5 cm in.</summary>
    static V3[] InF() { V3[] w = Fr(dF, 0.050); for (int i = 0; i < 4; i++) w[i] = Shield(1, tA[i]) + v3(0.004, i == 0 ? -0.010 : -0.002, -0.020); return w; }

    // ------------------------------------------------------------------ glass and roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1.0 }, uR = { 0, 0.42, 0.78, 1.0 };
    static V3 Shield(double u, double t)
    {
        double a = Pow(u, 2.3); V3 b = v3(0.752 * u, 0.955 + 0.037 * (1 - u * u), 0.800 + 0.185 * (1 - a)), c = v3(0.592 * u, 1.345 + 0.038 * (1 - Pow(u, 2.6)), 0.361 + 0.095 * (1 - u * u * u)); double k = 4 * t * (1 - t); return Mix(b, c, t) + v3(0.006 * u, 0.010, 0.012) * k;
    }
    static readonly Func<double, double> bx = L(0, 0, 0.35, 0.29, 0.70, 0.56, 1, 0.728), by = L(0, 1.012, 0.70, 1.006, 1, 0.985), bz = L(0, -2.010, 0.35, -1.995, 0.70, -1.925, 1, -1.690), cx = L(0, 0, 0.35, 0.22, 0.70, 0.43, 1, 0.585), cy = L(0, 1.383, 0.35, 1.380, 0.70, 1.369, 1, 1.345), cz = L(0, -1.405, 0.35, -1.402, 0.70, -1.392, 1, -1.366);
    static V3 Back(double u, double t) { double k = 4 * t * (1 - t); return Mix(v3(bx(u), by(u), bz(u)), v3(cx(u), cy(u), cz(u)), t) + v3(0.008 * u, 0.016, -0.018 * (1 - u * u) - 0.004) * k; }
    static readonly Func<double, double> Yc = L(0.456, 1.383, 0.19, 1.424, Db, 1.444, -0.80, 1.433, -1.15, 1.415, -1.405, 1.386), Ye = L(0.361, 1.345, 0.19, 1.362, Db, 1.366, -0.80, 1.363, -1.15, 1.352, -1.366, 1.346), Xe = L(0.361, 0.592, 0.19, 0.634, Db, 0.644, -0.80, 0.638, -1.15, 0.612, -1.366, 0.585), Fall = L(0, 0, 0.42, 0.10, 0.78, 0.39, 1, 1);
    static V3 RoofP(double u, double z) { return v3(u * Xe(z), Yc(z) - (Yc(z) - Ye(z)) * Fall(u), z); }
    static V3 RoofB(double u) { double w = L(0, 0, 0.42, 0.42, 0.78, 0.78, 1, 1)(u); return Back(w, 1) + v3(0, 0.002, 0.004); }
    static V3[] RoofRow(double u) { return new[] { Shield(u, 1), RoofP(u, 0.19), RoofP(u, Db), RoofP(u, -0.80), RoofP(u, -1.15), RoofB(u) }; }

    // ------------------------------------------------------------------ hood: a raised middle that ends over the grille, lower sides over the lamps
    static readonly Func<double, double> hc = L(0.870, 1.009, 1.045, 1.004, 1.32, 0.989, 1.70, 0.963, 2.02, 0.925, 2.20, 0.901, 2.300, 0.884), xc = L(0.87, 0.600, 1.32, 0.545, 1.70, 0.470, 2.02, 0.415, 2.262, 0.385), hr = L(0.87, 0.975, 1.045, 0.982, 1.32, 0.973, 1.70, 0.945, 2.02, 0.903, 2.20, 0.872, 2.262, 0.848), hf = L(0.87, 0.963, 1.045, 0.973, 1.32, 0.965, 1.70, 0.929, 2.02, 0.868, 2.232, 0.797), he = L(0.87, 0.944, 1.15, 0.928, 1.45, 0.911, 1.72, 0.889, 2.00, 0.844, 2.085, 0.813, 2.131, 0.793), xe = L(0.87, 0.735, 1.32, 0.752, 1.70, 0.762, 2.131, 0.763);
    static double HoodY(double x, double z) { double a = Abs(x), c = xc(z), f = c + 0.043, e = xe(z), m = (f + e) / 2, yr = hr(z), yc = hc(z), yf = hf(z), ye = he(z); if (a < c) return yc - (yc - yr) * Pow(a / c, 2.4); if (a < f) return yr + (yf - yr) * (a - c) / (f - c); double ym = yf + (ye - yf) * 0.5 + 0.006 * Sm(2.2, 1.8, z); if (a < m) return yf + (ym - yf) * (a - f) / (m - f); return ym + (ye - ym) * Min(1.15, (a - m) / (e - m)); }
    static readonly double[] uH = { 0, 1, 2, 3, 4, 5 };
    static readonly V3[] hoodF = { new V3(0, 0.884, 2.300), new V3(0.215, 0.876, 2.286), new V3(0.385, 0.847, 2.262), new V3(0.428, 0.797, 2.232), new V3(0.600, 0.797, 2.188), new V3(0.763, 0.793, 2.131) };
    static V3 HoodP(int k, double u)
    {
        int i = (int)u; if (k == 4) return hoodF[i]; double z0 = new[] { 1.045, 1.32, 1.70, 2.02 }[k], d = new[] { 0.175, 0.03, 0.0, 0.0 }[k], c = xc(z0), e = xe(z0), f = c + 0.043, x = new[] { 0, c * 0.55, c, f, (f + e) / 2, e }[i]; if (k == 0) x = new[] { 0, 0.30, 0.560, 0.610, 0.680, 0.735 }[i]; double z = z0 - d * Pow(x / 0.745, 2.2); if (k == 0) return v3(x, 1.004 - 0.060 * Pow(x / 0.735, 2.2), z); return v3(x, HoodY(x, z), z);
    }
    static V3 HoodAt(V2 p) { return v3(p.x, HoodY(p.x, p.y), p.y); }

    // ------------------------------------------------------------------ lid of the trunk: rows from side to side
    static readonly double[] ta = { 0, 1, 2, 3 };
    static readonly double[][] tx = { new[] { 0, 0.36, 0.60, 0.7225 }, new[] { 0, 0.36, 0.60, 0.712 }, new[] { 0, 0.36, 0.60, 0.705 }, new[] { 0, 0.36, 0.59, 0.698 }, new[] { 0, 0.36, 0.58, 0.690 }, new[] { 0, 0.36, 0.58, 0.688 } },
        ty = { new[] { 1.008, 1.005, 0.996, 0.971 }, new[] { 0.999, 0.996, 0.985, 0.965 }, new[] { 0.985, 0.982, 0.972, 0.954 }, new[] { 0.973, 0.971, 0.963, 0.947 }, new[] { 0.955, 0.954, 0.951, 0.942 }, new[] { 0.795, 0.795, 0.795, 0.792 } },
        tz = { new[] { -2.065, -2.048, -1.965, -1.800 }, new[] { -2.17, -2.17, -2.16, -2.15 }, new[] { -2.35, -2.35, -2.35, -2.35 }, new[] { -2.50, -2.50, -2.485, -2.45 }, new[] { -2.602, -2.602, -2.600, -2.590 }, new[] { -2.654, -2.654, -2.653, -2.648 } };
    static V3 LidP(int k, double a) { int i = (int)a; return v3(tx[k][i], ty[k][i], tz[k][i]); }
    // the same as smooth surfaces, for the snow that lies on them: (x, z) -> place
    static V3 DeckAt(V2 p) { double x = Abs(p.x), k = Min(1.1, x / 0.70), y = L(-2.065, 1.008, -2.17, 0.999, -2.35, 0.985, -2.50, 0.973, -2.602, 0.955)(p.y), g = L(-1.80, 0.971, -2.15, 0.965, -2.35, 0.954, -2.45, 0.947, -2.59, 0.942)(p.y); return v3(p.x, y - (y - g) * Pow(k, 2.4), p.y); }
    static V3 RoofAt(V2 p) { double z = Max(-1.395, Min(0.44, p.y)), u = Min(1, Abs(p.x) / Xe(z)), y = Yc(z) - (Yc(z) - Ye(z)) * L(0, 0, 0.2, 0.02, 0.42, 0.10, 0.6, 0.21, 0.78, 0.39, 0.9, 0.65, 1, 1)(u); return v3(p.x, y, p.y); }

    // edge of the openings, right side
    static readonly V3[] gapF = { new V3(0.739, 0.944, 0.868), new V3(0.752, 0.927, 1.15), new V3(0.761, 0.910, 1.45), new V3(0.7665, 0.888, 1.72), new V3(0.7675, 0.843, 2.00), new V3(0.7675, 0.812, 2.085), new V3(0.7675, 0.794, 2.136) };
    static readonly V3[] gapR = { new V3(0.7265, 0.971, -1.80), new V3(0.716, 0.964, -2.15), new V3(0.709, 0.953, -2.35), new V3(0.702, 0.946, -2.45), new V3(0.694, 0.941, -2.592) };

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cabin(r, m); Nose(r, m); Tail(r, m); Bay(r, m); var l = r.Other("left"); foreach (Sh k in l.S) if (k.Name == "quarter") k.Of = null; Filler(r);      // the right one gets the hole of the filler: each is painted by itself
        var b = new Pc("body"); b.Put(r); b.Put(l); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static List<V2> quarterO; static List<List<V2>> quarterL;
    /// <summary>Height of the panels that close the car below, in front and behind.</summary>
    static double UnderF(double z) { return 0.24 + Max(0, z - 1.55) / 0.53 * 0.12; }
    static double Floor(double z) { return UnderF(z) + 0.012; }
    static double UnderR(double z) { return 0.28 + (-1.10 - z) / 1.55 * 0.09; }
    static readonly V2[] tailCut = { q(-2.500, Bt), q(-2.503, 0.632), q(-2.530, 0.786), q(-2.530, Cr(-2.53)), q(-2.530, Up(-2.53)), q(-2.530, Ty(-2.53)) };
    /// <summary>An edge across the shoulder: without it a triangle could lie along its upper border, with a slope of its own.</summary>
    static List<V2> Rib(double z) { return Ln(q(z, Up(z)), q(z, Ty(z))); }
    static void Sides(Pc r)
    {
        var o = Ln(pF); for (int i = 1; i < zF.Length; i++) o.Add(q(zF[i], Ty(zF[i]))); o.AddRange(Ln(q(1.985, Up(1.985)), q(1.985, Cr(1.985)), q(1.985, 0.600), q(1.985, Bt))); o.AddRange(arF); o.RemoveAt(o.Count - 1);
        r.Face("fenderF", "paint", o, new List<List<V2>> { Ln(pF[4], q(1.15, Up(1.15)), q(1.45, Up(1.45)), q(1.72, Up(1.72)), q(1.985, Up(1.985))), Ln(pF[3], q(1.50, Cr(1.5)), q(1.985, Cr(1.985))), Ln(pF[2], q(1.172, S1)), Ln(pF[1], q(1.148, S0)), Rib(1.15), Rib(1.45), Rib(1.72) }, S, v3(1, 0.1, 0)).Soft = 14;
        o = Ln(pR); for (int i = 1; i < zR.Length; i++) o.Add(q(zR[i], Ty(zR[i]))); for (int i = 4; i >= 0; i--) o.Add(tailCut[i]); for (int i = arR.Length - 1; i > 0; i--) o.Add(arR[i]);
        List<V2> u = Ln(pR[7]), w = Ln(pR[6]); foreach (double z in new[] { -1.80, -2.15, -2.35, -2.53 }) { u.Add(q(z, Up(z))); w.Add(q(z, Cr(z))); } quarterO = o; quarterL = new List<List<V2>> { u, w, Ln(pR[2], arR[3]), Ln(pR[1], arR[2]), Rib(-1.80), Rib(-2.15), Rib(-2.35) };
        r.Face("quarter", "paint", o, quarterL, S, v3(1, 0.1, 0)).Soft = 14;
        r.Net("sill", "paint", new List<V3[]> { new[] { S(1.085, Dl), S(1.058, Sb) }, new[] { S(0.758, Dl), S(0.758, Sb) }, new[] { S(-0.268, Dl), S(-0.268, Sb) }, new[] { S(-1.048, Dl), S(-1.048, Sb) }, new[] { S(-1.117, Dl), S(-1.095, Sb) } }, v3(1, 0, 0));
        // tops of both, from the shoulder to the gap of the lid
        Func<V3, V3, V3> mid = (a, b) => (a + b) * 0.5 + v3(0, 0.0055, 0); var T = new List<V3[]> { new[] { T2(0.700), bF, Shield(1, 0) } }; for (int i = 1; i < zF.Length; i++) T.Add(new[] { T2(zF[i]), mid(T2(zF[i]), gapF[i - 1]), gapF[i - 1] }); r.Net("fendTop", "paint", T, v3(0.2, 1, 0));
        r.Zip("fendTip", "paint", new[] { T2(1.985), brow[0], brow[1] }, new[] { T[5][1], gapF[4], gapF[5], gapF[6] }, v3(0.2, 1, 0.2));
        T = new List<V3[]> { new[] { T2(-1.394), bR, Back(1, 0) } }; for (int i = 1; i < 5; i++) T.Add(new[] { T2(zR[i]), mid(T2(zR[i]), gapR[i - 1]), gapR[i - 1] }); r.Net("hipTop", "paint", T, v3(0.2, 1, 0)).Soft = 40; r.Flat("hipTip", "paint", v3(0, 1, 0), T2(-2.45), T2(-2.53), corner[0], gapR[4], gapR[3], T[4][1]);
        r.Flat("beltF", "paint", v3(0.5, 1, 0.3), bF, Fb(0.655), Shield(1, 0)); r.Flat("beltR", "paint", v3(0.5, 1, -0.3), bR, Fb(-1.408), Back(1, 0));
        // wheel houses
        foreach (var a in new[] { arF, arR })
        {
            bool fr = a == arF; double xi = fr ? WallX : 0.60, c = fr ? AxF : AxR; var H = new List<V3[]>(); var low = new List<V3>(); foreach (V2 p in a) { V3 e = S(p), i = v3(xi, e.y > 0.40 ? e.y + 0.03 : fr ? UnderF(e.z) : UnderR(e.z), e.z); H.Add(new[] { e, i }); low.Add(i); }
            r.Net("house", "under", H, p => v3(0, 0.3 - p.y, c - p.z), 0.8); if (fr) { low.Add(v3(xi, UnderF(1.55), 1.55)); low.Add(v3(xi, UnderF(1.99), 1.99)); } else { low.Add(v3(xi, UnderR(-2.03), -2.03)); } r.Flat("houseIn", "under", v3(1, 0, 0), 0.7, low.ToArray());
        }
        r.Net("sillLow", "under", new List<V3[]> { new[] { S(1.058, Sb), v3(0.79, 0.240, 1.058) }, new[] { S(0.758, Sb), v3(0.79, 0.240, 0.758) }, new[] { S(-0.268, Sb), v3(0.79, 0.240, -0.268) }, new[] { S(-1.048, Sb), v3(0.79, 0.240, -1.048) }, new[] { S(-1.095, Sb), v3(0.79, 0.240, -1.095) } }, v3(0, -1, 0), 0.6);
    }

    /// <summary>The filler: in the right rear fender there is a hole behind a small lid, across the thin line of the shoulder.</summary>
    static readonly double[] fz = { -1.525, -1.705 }; static double[] fy(double z) { return new[] { 0.838, Up(z), 0.946 }; }
    static void Filler(Pc r)
    {
        V2 a = q(fz[0], 0.838), a2 = q(fz[0], Up(fz[0])), b = q(fz[1], 0.838), b2 = q(fz[1], Up(fz[1])), c = q(fz[1], 0.946), d = q(fz[0], 0.946); var li = new List<List<V2>>(quarterL); li[0] = Ln(li[0][0], a2, b2, li[0][1], li[0][2], li[0][3], li[0][4]); li.Add(Ln(a, b, b2, c, d, a2, a));
        var t = new Pc("t"); Sh s = t.Face("quarter", "paint", quarterO, li, S, v3(1, 0.1, 0)); s.Soft = 14; for (int i = s.Count - 1; i >= 0; i--) { V3 m = s.Mid(i); if (m.z < fz[0] && m.z > fz[1] && m.y > 0.838 && m.y < 0.946) s.T.RemoveRange(i * 3, 3); }
        V3 dn = v3(-0.075, 0.006, 0); V3[] e = { S(a), S(b), S(b2), S(c), S(d), S(a2) }, g = Array.ConvertAll(e, p => p + dn); V3 mid = (e[0] + e[3]) * 0.5; for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; V3 w = mid - (e[i] + e[j]) * 0.5; t.Flat("hole" + i, "dark", v3(0, w.y, w.z), 0.8, e[i], e[j], g[j], g[i]); } t.Net("holeIn", "dark", new List<V3[]> { new[] { g[0], g[5], g[4] }, new[] { g[1], g[2], g[3] } }, v3(1, 0, 0), 0.8);
        t.Spin("cap", "cap", (g[0] + g[3]) * 0.5 + v3(0.004, 0, 0), v3(1, 0.3, 0), 10, true, 2.0, 0, 0.034, 0.026, 0.032, 0.030, 0.0001); r.S.RemoveAll(k => k.Name == "quarter"); r.Put(t);
    }

    // ------------------------------------------------------------------ cabin
    static readonly double[] kx = { 0, 0.27, 0.52, 0.739 };      // hood's edge at the cowl
    static double At(double[] a, double u) { for (int i = 0; i < uW.Length; i++) if (Abs(uW[i] - u) < 1e-9) return a[i]; throw new Exception("station " + u); }
    /// <summary>The rear edge of the hood, a little behind it.</summary>
    static V3 Edge(double u) { double x = At(kx, u); return u > 0.9 ? gapF[0] : v3(x, 1.004 - 0.060 * Pow(x / 0.735, 2.2) - 0.002, 1.045 - 0.175 * Pow(x / 0.745, 2.2) - 0.007); }
    static void Cabin(Pc r, Pc m)
    {
        m.Net("roof", "roof", Wide(uR, RoofRow), v3(0, 1, 0)).Way(90); V3[] e = RoofRow(1), d1 = Fr(dF), d2 = Fr(dR);
        r.Zip("rail", "roof", new[] { e[0], e[1], e[2], e[3], e[4] }, new[] { d1[4], d1[5], d1[6], d1[7], d2[1], d2[2], d2[3], d2[4] }, v3(1, 0.7, 0));
        { var P = new List<V3[]>(); for (int i = 0; i < 5; i++) P.Add(new[] { Shield(1, tA[i]), d1[i] }); r.Net("pillarF", "roof", P, v3(1, 0.4, 0.6)); }
        r.Zip("pillarR", "roof", new[] { d2[4], d2[5], d2[6], d2[7] }, new[] { e[4], e[5], Back(1, 1), Back(1, 0.5), Back(1, 0) }, v3(1, 0.4, 0));
        m.Zip("overhang", "dark", Row(uR, RoofB), Row(uW, u => Back(u, 1)), v3(0, -0.3, -1), 0.6);
        // from the rear glass to the lid of the trunk
        m.Net("deckFixed", "paint", Wide(uW, u => { V3 b = Back(u, 0), c = u > 0.9 ? gapR[0] : LidP(0, u < 0.1 ? 0 : u < 0.5 ? 1 : 2) + v3(0, 0, 0.006); return new[] { b, Mix(b, c, 0.5) + v3(0, 0.001, 0), c, c + v3(0, -0.035, 0.003) }; }), v3(0, 1, -0.2));
        // from the hood to the windshield: a dark hollow with the wipers
        m.Net("cowl", "dark", Wide(uW, u => { V3 g = Shield(u, 0), c = Edge(u); return new[] { g, Mix(g, c, 0.5) + v3(0, u > 0.9 ? 0 : -0.012, 0), c + v3(0, u > 0.9 ? 0 : -0.006, 0), c + v3(0, -0.035, 0.002) }; }), v3(0, 1, 0.4), 1.3);
        foreach (double x in new[] { -0.60, 0.06 }) { V3 a = Shield(Abs(x) / 0.752, 0.045) + v3(0, 0.010, 0.010), b = Shield(Abs(x + 0.46) / 0.752, 0.045) + v3(0, 0.010, 0.010); a.x = x; b.x = x + 0.46; V3 k = Shield(Abs(x + 0.23) / 0.752, 0.045) + v3(0, 0.010, 0.010); k.x = x + 0.23; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, k.x, k.y, k.z, b.x, b.y, b.z); }
    }

    // ------------------------------------------------------------------ front
    /// <summary>The front corner of the fender over the turn lamp.</summary>
    static readonly V3[] brow = { new V3(0.8045, 0.813, 2.070), new V3(0.7675, 0.794, 2.136) };
    static readonly double[] xL = { 0.415, 0.595, 0.772, 0.828 };
    static readonly Func<double, double> Zn = L(0.415, 2.268, 0.595, 2.218, 0.772, 2.152, 0.828, 2.082);
    /// <summary>Faces of the lamps: they lean back a little.</summary>
    static V3 Lens(double x, double y) { return x > 0.86 ? S(1.985, y) : v3(x, y, Zn(x) - (y - 0.600) * L(0.772, 0.14, 0.828, 0.07)(x)); }
    static double Vee(double x) { return 0.076 * Abs(x) / 0.36; }
    static V3 Shell(double x, double y) { double top = 0.874 - 0.041 * Pow(x / 0.381, 2); return v3(x, Min(y, top), L(0.548, 2.392, 0.806, 2.372, 0.874, 2.344)(Min(y, top)) - Vee(x)); }
    static List<V3[]> Bumper(double[][] st, double[] ys, double[] ins, double[] low, double zEnd, double slant)
    {
        var B = new List<V3[]>(); for (int i = 0; i < st.Length; i++) { double[] s = st[i]; double nl = Sqrt(s[2] * s[2] + s[3] * s[3]), nx = s[2] / nl, nz = s[3] / nl; var l = new V3[ys.Length]; for (int j = 0; j < l.Length; j++) { double y = ys[j]; if (j >= l.Length - 2) y += low[i] - ys[ys.Length - 2]; double z = s[1] - nz * ins[j]; if (i == st.Length - 1) z = zEnd + (Bt - y) * slant; l[j] = v3(Max(0, s[0] - nx * ins[j]), y, z); } B.Add(l); } return B;
    }
    static void Nose(Pc r, Pc m)
    {
        double[] gx = { 0, 0.19, 0.381 }; r.Net("grille", "grille", new List<double>(gx).ConvertAll(x => new[] { Shell(x, 0.9), Shell(x, 0.806 - 0.02 * x), Shell(x, Bt) }), v3(0, 0, 1), 1.7);
        r.Zip("grilleTop", "bumper", Array.ConvertAll(gx, x => Shell(x, 0.9)), new[] { hoodF[0] + v3(0, -0.002, 0.004), hoodF[1] + v3(0, -0.002, 0.004), hoodF[2] + v3(0, -0.002, 0.004) }, v3(0, 1, 0.3), 1.2);
        r.Flat("grilleSide", "bumper", v3(1, 0, 0), 1.2, Shell(0.381, 0.9), Shell(0.381, 0.7984), Shell(0.381, Bt), v3(0.390, Bt, 2.245), hoodF[2] + v3(0.002, -0.004, -0.010));
        double[] ly = { 0.783, 0.690, 0.600, Bt }; var C = new List<V3[]> { new[] { v3(0.390, 0.800, 2.240), v3(0.390, 0.690, 2.242), v3(0.390, 0.600, 2.244), v3(0.390, Bt, 2.245) }, Array.ConvertAll(ly, y => Lens(0.415, y)) }; r.Net("cheek", "paint", C, v3(0, 0, 1), 1.2);
        r.Net("headlamp", "lamp", new List<double> { 0.415, 0.595, 0.772 }.ConvertAll(x => new[] { Lens(x, 0.783), Lens(x, 0.690), Lens(x, 0.600) }), v3(0, 0, 1), 1.9);
        r.Net("turn", "turn", new List<V3[]> { new[] { Lens(0.772, 0.783), Lens(0.772, 0.690), Lens(0.772, 0.600) }, new[] { Lens(0.828, 0.774), Lens(0.828, 0.687), Lens(0.828, 0.600) }, new[] { S(1.985, Cr(1.985)), S(1.985, 0.6825), S(1.985, 0.600) } }, v3(1, 0, 1), 1.6);
        r.Net("chin", "paint", new List<double> { 0.415, 0.595, 0.772, 0.828, 0.90 }.ConvertAll(x => new[] { Lens(x, 0.600), Lens(x, Bt) }), v3(0.3, 0, 1), 1.2);
        // the fender's nose comes down to the lamps; over the lamps a dark shelf under the hood
        V3 b0 = brow[0], b1 = brow[1], c0 = Lens(0.828, 0.774), c1 = Lens(0.772, 0.783); r.Net("brow", "paint", new List<V3[]> { new[] { T2(1.985), S(1.985, Up(1.985)), S(1.985, Cr(1.985)) }, new[] { b0, Mix(b0, c0, 0.5) + v3(0.004, 0, 0.004), c0 }, new[] { b1, Mix(b1, c1, 0.5), c1 } }, v3(0.6, 0, 1));
        r.Zip("lampTop", "dark", new[] { v3(0.390, 0.800, 2.240), Lens(0.415, 0.783), Lens(0.595, 0.783), Lens(0.772, 0.783), b1 }, new[] { v3(0.390, 0.786, 2.120), v3(0.600, 0.784, 2.100), gapF[5] + v3(0.002, -0.022, 0) }, v3(0, 1, 0), 0.7);
        // bumper: from the middle round the corner to the wheel (the real one of this market stands 10 cm further out: the user found it too big)
        var st = new[] { new[] { 0, 2.452, 0, 1.0 }, new[] { 0.33, 2.434, 0.12, 0.99 }, new[] { 0.62, 2.352, 0.40, 0.915 }, new[] { 0.782, 2.252, 0.68, 0.73 }, new[] { 0.864, 2.140, 0.90, 0.43 }, new[] { 0.900, 2.010, 0.99, 0.10 }, new[] { 0.909, 1.862, 1.0, 0 } };
        var B = Bumper(st, new[] { 0.552, 0.551, 0.500, 0.456, 0.395, 0.268, 0.262 }, new[] { 0.055, 0.022, 0, 0.003, 0.018, 0.090, 0.200 }, new[] { 0.286, 0.286, 0.287, 0.288, 0.287, 0.284, 0.281 }, 1.862, 0.48);
        r.Net("bumperTop", "bumper", B.ConvertAll(b => new[] { b[0], b[1] }), v3(0, 1, 0), 1.2); r.Net("bumperF", "clad", B.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5] }), p => v3(p.x * 0.5, 0, 1), 1.3);
        { var a = new List<V3>(); foreach (double x in new[] { 0, 0.381 }) a.Add(Shell(x, Bt)); a.Add(v3(0.390, Bt, 2.245)); foreach (double x in new[] { 0.415, 0.595, 0.772, 0.828, 0.90 }) a.Add(Lens(x, Bt)); r.Zip("bumperIn", "dark", a.ToArray(), B.GetRange(0, 6).ConvertAll(b => b[0]).ToArray(), v3(0, 1, 0), 0.7); }
        { var A = new List<V3[]>(); foreach (var b in B) A.Add(new[] { b[5], b[6], v3(Min(b[6].x, WallX), UnderF(Min(b[6].z, 2.08)), Min(b[6].z, 2.08)) }); r.Net("apron", "under", A, v3(0, -1, 0.2), 0.6); }
        { V3[] k = B[6]; r.Flat("houseF", "under", v3(0, 0.2, -1), 0.6, S(1.862, Bt), k[1], k[2], k[3], k[4], k[5], k[6], v3(WallX, UnderF(1.99), 1.99), v3(WallX, 0.578, 1.862)); }
        m.Box("plateF", "plate", v3(0, 0.402, 2.455), v3(0.300, 0.140, 0.020), v3(-6, 0, 0), "", 1.7);
    }

    // ------------------------------------------------------------------ back
    /// <summary>The rear corner of the fender over the lamp, seen from above at three heights.</summary>
    static readonly V3[] corner = { new V3(0.728, 0.9355, 2.572 * -1), new V3(0.754, 0.891, -2.592), new V3(0.762, 0.830, -2.604), new V3(0.767, 0.786, -2.611) }, cornerG = { new V3(0.694, 0.941, -2.592), new V3(0.6935, 0.891, -2.6115), new V3(0.6925, 0.830, -2.6335), new V3(0.692, 0.786, -2.650) };
    static void Tail(Pc r, Pc m)
    {
        r.Net("corner", "paint", new List<V3[]> { new[] { S(tailCut[5]), S(tailCut[4]), S(tailCut[3]), S(tailCut[2]) }, corner, cornerG }, v3(0.5, 0, -1));
        Func<double, double> zt = L(0.357, -2.662, 0.535, -2.659, 0.692, -2.650, 0.767, -2.611); Func<double, double, V3> at = (x, y) => x > 0.79 ? S(y > 0.75 ? tailCut[2] : y > 0.65 ? q(-2.5165, 0.709) : y > 0.60 ? tailCut[1] : tailCut[0]) : v3(x, y, zt(x) - (0.786 - y) * 0.05);
        r.Net("tail", "tail", new List<double> { 0.357, 0.535, 0.692, 0.767, 0.80 }.ConvertAll(x => new[] { at(x, 0.786), at(x, 0.709), at(x, 0.632) }), v3(0.3, 0, -1), 1.9);
        r.Net("tailLow", "paint", new List<double> { 0, 0.357, 0.535, 0.692, 0.767, 0.80 }.ConvertAll(x => x < 0.1 ? new[] { v3(0, 0.632, -2.6697), v3(0, Bt, -2.6739) } : new[] { at(x, 0.632), at(x, Bt) }), v3(0.3, 0, -1), 1.2);
        V3 e0 = at(0.357, 0.786), e1 = at(0.357, 0.709), e2 = at(0.357, 0.632); r.Net("band", "trunkface", new List<V3[]> { new[] { v3(0, 0.793, -2.644), v3(0, 0.709, -2.648), v3(0, 0.632, -2.652) }, new[] { v3(0.357, 0.791, -2.643), v3(0.357, 0.709, -2.647), v3(0.357, 0.632, -2.651) } }, v3(0, 0, -1), 1.3); r.Flat("bandEnd", "paint", v3(-1, 0, 0), e0, e1, e2, v3(0.357, 0.632, -2.651), v3(0.357, 0.709, -2.647), v3(0.357, 0.791, -2.643)); r.Flat("bandLow", "paint", v3(0, 1, 0), v3(0, 0.632, -2.652), v3(0.357, 0.632, -2.651), e2, v3(0, 0.632, -2.6697));
        m.Box("plateR", "plate", v3(0, 0.690, -2.659), v3(0.308, 0.152, 0.018), v3(2, 0, 0), "f", 1.7);
        // bumper
        var st = new[] { new[] { 0, -2.765, 0, -1.0 }, new[] { 0.36, -2.757, 0.06, -1.0 }, new[] { 0.66, -2.722, 0.28, -0.96 }, new[] { 0.803, -2.640, 0.70, -0.71 }, new[] { 0.870, -2.500, 0.94, -0.34 }, new[] { 0.895, -2.280, 0.99, -0.10 }, new[] { 0.909, -1.872, 1.0, 0 } };
        var B = Bumper(st, new[] { 0.560, 0.559, 0.505, 0.466, 0.420, 0.372, 0.366 }, new[] { 0.110, 0.030, 0, 0.003, 0.018, 0.045, 0.150 }, new[] { 0.372, 0.372, 0.371, 0.368, 0.358, 0.340, 0.321 }, -1.872, -0.70);
        r.Net("bumperTopR", "bumper", B.ConvertAll(b => new[] { b[0], b[1] }), v3(0, 1, 0), 1.2); r.Net("bumperR", "clad", B.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5] }), p => v3(p.x * 0.5, 0, -1), 1.3);
        { var a = new List<V3> { v3(0, Bt, -2.6739) }; foreach (double x in new[] { 0.357, 0.692, 0.767, 0.80 }) a.Add(at(x, Bt)); r.Zip("bumperInR", "dark", a.ToArray(), B.GetRange(0, 6).ConvertAll(b => b[0]).ToArray(), v3(0, 1, 0), 0.7); }
        { var A = new List<V3[]>(); foreach (var b in B) { double z = Max(b[6].z, -2.63); A.Add(new[] { b[5], b[6], v3(Min(b[6].x, 0.60), UnderR(z), z) }); } r.Net("apronR", "under", A, v3(0, -1, -0.2), 0.6); }
        { V3[] k = B[6]; r.Flat("houseR", "under", v3(0, 0.2, 1), 0.6, S(-1.872, Bt), k[1], k[2], k[3], k[4], k[5], k[6], v3(0.60, UnderR(-2.03), -2.03), v3(0.60, 0.578, -1.872)); }
        m.Rod("pipe", "dark", 0.026, 6, -0.555, 0.315, -2.30, -0.560, 0.330, -2.72);
    }

    // ------------------------------------------------------------------ engine bay, floor
    static void Bay(Pc r, Pc m)
    {
        var B = new List<V3[]>(); foreach (double[] k in new[] { new[] { WallF, 0.737, 0.944 }, new[] { 1.15, 0.752, 0.927 }, new[] { 1.45, 0.761, 0.910 }, new[] { 1.72, 0.7665, 0.888 }, new[] { 2.00, 0.7675, 0.843 }, new[] { 2.085, 0.7675, 0.812 }, new[] { 2.112, 0.7675, 0.803 } }) B.Add(new[] { v3(k[1] + 0.004, k[2] - 0.030, k[0]), v3(k[1] - 0.034, Max(0.772, k[2] - 0.040), k[0]), v3(WallX + 0.050, 0.765, k[0]), v3(WallX - 0.006, 0.738, k[0]), v3(WallX - 0.006, Floor(k[0]) - 0.003, k[0]) });
        r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8); { var E = new List<V3[]>(); for (int i = 0; i < 6; i++) E.Add(new[] { gapF[i], gapF[i] + v3(-0.002, i < 5 ? -0.034 : -0.024, 0) }); r.Net("flange", "bay", E, v3(-1, 0, 0), 0.7); }
        m.Net("firewall", "bay", Wide(uW, u => { V3 c = Edge(u); double x = At(kx, u) * 1.02; return new[] { v3(Min(x, 0.70), 0.245, WallF), v3(x, 0.880, WallF), v3(x, c.y - 0.042, c.z - 0.020), v3(x, c.y - 0.030, c.z + 0.004) }; }), v3(0, 0.2, 1), 0.8);
        Func<double, double> zs = x => WallR - 0.085 * x / 0.7675; B = new List<V3[]>(); foreach (double x in new[] { 0, 0.20, 0.385, 0.390, 0.600, 0.7675 }) { bool g = x < 0.388; double y = g ? 0.834 : x > 0.7 ? 0.790 : 0.785; B.Add(new[] { v3(x, Floor(2.08) - 0.003, zs(x)), v3(x, y, zs(x)), g ? Shell(x, 0.9) + v3(0, -0.012, -0.012) : v3(x, y, zs(x) + 0.02) }); } r.Net("support", "bay", B, v3(0, 0.4, -1), 0.8);
        V3 dn = v3(0, -1, 0); B = new List<V3[]>(); foreach (double z in new[] { WallF, 1.55, 2.08, WallR }) B.Add(new[] { v3(0, Floor(z), z), v3(WallX, Floor(z), z) }); r.Net("bayFloor", "bay", B, v3(0, 1, 0), 0.5);
        r.Flat("under1", "under", dn, 0.7, v3(0, 0.24, 1.058), v3(WallX, 0.24, 1.058), v3(0.79, 0.24, 1.058), v3(0.79, 0.24, -1.095), v3(0.60, 0.24, -1.095), v3(0, 0.24, -1.095)); B = new List<V3[]>(); foreach (double z in new[] { 1.058, 1.55, 2.08 }) B.Add(new[] { v3(0, UnderF(z), z), v3(WallX, UnderF(z), z) }); r.Net("under2", "under", B, dn, 0.7);
        r.Flat("under3", "under", dn, 0.7, v3(0, UnderR(-1.095), -1.095), v3(0.60, UnderR(-1.095), -1.095), v3(0.60, UnderR(-2.63), -2.63), v3(0, UnderR(-2.63), -2.63)); r.Flat("riseR", "under", v3(0, 0, -1), 0.5, v3(0, 0.24, -1.095), v3(0.60, 0.24, -1.095), v3(0.60, UnderR(-1.095), -1.095), v3(0, UnderR(-1.095), -1.095));
    }

    // ------------------------------------------------------------------ doors
    static readonly double[] cy6 = { 0.335, 0.400, 0.610, 0.780, 0.930 }, cx6 = { 0.846, 0.812, 0.800, 0.795, 0.782 };
    static V3[] Card(double z0, double z1) { var l = new V3[6]; for (int j = 0; j < 5; j++) l[j] = v3(cx6[j], cy6[j], z0 + (z1 - z0) * j / 4); l[5] = Fb(z1, 0.050); return l; }
    static void Doors()
    {
        // outside: the skin, the belt, the frame of the window
        var f = new Pc("doorR"); var o = new List<V2>(pF); for (int i = 5; i >= 0; i--) o.Add(pB[i]); f.Face("doorF", "paint", o, new List<List<V2>> { Ln(pF[1], pB[1]), Ln(pF[2], pB[2]), Ln(pF[3], pB[3]), Ln(pF[4], pB[4]) }, S, v3(1, 0.1, 0)).Soft = 14;
        f.Zip("beltDF", "paint", new[] { T2(0.700), T2(Db) }, new[] { bF, Fb(0.655), Fb(0.614), Fb(-0.198), Fb(Db) }, v3(0.7, 1, 0));
        var g = new Pc("doorBR"); o = new List<V2>(pB); for (int i = pR.Length - 1; i >= 0; i--) o.Add(pR[i]); g.Face("doorB", "paint", o, new List<List<V2>> { Ln(pB[1], pR[1]), Ln(pB[2], pR[2]), Ln(pB[3], pR[6]), Ln(pB[4], pR[7]) }, S, v3(1, 0.1, 0)).Soft = 14;
        g.Zip("beltDB", "paint", new[] { T2(Db), T2(-1.394) }, new[] { Fb(Db), Fb(-0.303), Fb(-1.332), Fb(-1.408), bR }, v3(0.7, 1, 0));
        Action<Pc, double[], double[], bool> frame = (p, da, ia, front) =>
        {
            Func<double, double, List<V3[]>> rows = (dq, iq) => { V3[] u = dq > 0 && front ? InF() : Fr(da, dq), w = Fr(ia, iq); var R = new List<V3[]>(); for (int i = 0; i < u.Length; i++) R.Add(new[] { u[i], w[i] }); V3[] foot = { Fb(Db, dq), Fb(front ? -0.198 : -0.303, iq) }; if (front) R.Add(foot); else R.Insert(0, foot); return R; };
            p.Net("frame", "trim", rows(0, 0.014), v3(1, 0.3, 0)); p.Net("frameIn", "vinyl", rows(0.050, 0.014), v3(-1, -0.3, 0), 0.7);
        }; frame(f, dF, iF, true); frame(g, dR, iR, false);
        // the post of the small rear window
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.016 : 0.024; g.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.3 * k, 0), Fb(-0.934, dv), Fb(-0.980, dv), Fr(-0.952, 1.306, dv), Fr(-0.908, 1.310, dv)); }
        // inside: a card with its armrest
        Action<Pc, string, V3[], V3[]> card = (p, n, a, b) => p.Net(n, "card", new List<V3[]> { a, b }, v3(-1, 0, 0), 1.2);
        card(f, "cardF", Card(0.655, 0.655), Card(Db, Db)); f.Zip("cardFTop", "dark", new[] { Fb(0.655), Fb(0.614), Fb(-0.198), Fb(Db) }, new[] { InF()[0], Fb(0.655, 0.050), Fb(Db, 0.050) }, v3(0, 1, 0));
        card(g, "cardB", Card(Db, Db), Card(-1.080, -1.106)); { V3[] c = Card(-1.106, -1.106), e = Card(-1.335, -1.335); c[2] = e[2] = v3(0.7975, 0.700, 0); c[2].z = Card(-1.080, -1.106)[2].z; e[2].z = -1.335; var k = Card(-1.080, -1.106); g.Net("cardB2", "card", new List<V3[]> { new[] { v3(0.7975, 0.700, -1.0955), k[3], k[4], k[5] }, new[] { e[2], e[3], e[4], e[5] } }, v3(-1, 0, 0), 1.2); }
        g.Zip("cardBTop", "dark", new[] { Fb(Db), Fb(-0.303), Fb(-1.332), Fb(-1.408) }, new[] { Fb(Db, 0.050), Fb(-1.106, 0.050), Fb(-1.335, 0.050), Fb(-1.408, 0.050) }, v3(0, 1, 0));
        f.Box("armF", "vinyl", v3(0.758, 0.672, -0.020), v3(0.080, 0.050, 0.40), v3(0, 0, 0), "r"); g.Box("armB", "vinyl", v3(0.758, 0.672, -0.72), v3(0.080, 0.050, 0.34), v3(0, 0, 0), "r");
        // handles and the box-shaped mirrors
        f.Box("handleF", "grey", v3(0.892, 0.836, -0.090), v3(0.034, 0.030, 0.220), v3(0, 0, -12), "l", 1.3); g.Box("handleB", "grey", v3(0.889, 0.846, -1.232), v3(0.034, 0.030, 0.220), v3(0, 0, -12), "l", 1.3);
        f.Box("mirror", "paint", v3(0.918, 1.022, 0.488), v3(0.176, 0.112, 0.110), v3(0, 8, 0), "b", 1.2, 0.92); f.Box("mirrorB", "glassy", v3(0.918, 1.022, 0.440), v3(0.168, 0.104, 0.012), v3(0, 8, 0), "f", 1.6); f.Box("mirrorArm", "dark", v3(0.812, 0.990, 0.510), v3(0.080, 0.060, 0.090), v3(0, 0, 0), "", 0.8);
        Low["doorR"] = f; Low["doorBR"] = g; Low["doorL"] = f.Other("doorL"); Low["doorBL"] = g.Other("doorBL");
    }

    // ------------------------------------------------------------------ hood and lid of the trunk
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(4, a) + v3(0, -0.012, -0.003), fold2 = a => HoodP(4, a) + v3(0, -0.014, -0.055);
        h.Net("hood", "paint", Wide(uH, a => { var l = new V3[5]; for (int k = 0; k < 5; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.S[0].Soft = 22; h.Net("lip", "paint", Wide(uH, a => new[] { HoodP(4, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.965, p.y - 0.032, p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 2, 3, 5 }; h.Net("hoodIn", "hoodin", Wide(al, a => new[] { hu(0, a), hu(1, a), hu(2, a), hu(3, a) }), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(3, a)), Row(uH, fold2), dn, 0.8);
        Action<Pc, V3[], V3[], V3> rim = (p, x, y, to) => p.Zip(p.Name + "Rim", "dark", x, y, to, 0.6);
        { var t = new List<V3>(); for (int i = 5; i > 0; i--) t.Add(M(HoodP(0, i))); for (int i = 0; i < 6; i++) t.Add(HoodP(0, i)); rim(h, t.ToArray(), new[] { M(hu(0, 5)), M(hu(0, 3)), M(hu(0, 2)), hu(0, 0), hu(0, 2), hu(0, 3), hu(0, 5) }, v3(0, 0, -1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(h, new[] { w(HoodP(0, 5)), w(HoodP(1, 5)), w(HoodP(2, 5)), w(HoodP(3, 5)), w(HoodP(4, 5)), w(fold1(5)) }, new[] { w(hu(0, 5)), w(hu(1, 5)), w(hu(2, 5)), w(hu(3, 5)), w(fold2(5)) }, v3(s, 0, 0)); } }
        Low["hood"] = h;
        var d = new Pc("trunk"); Func<double, V3> e1 = a => LidP(5, a) + v3(0, -0.010, 0.003), e2 = a => LidP(5, a) + v3(0, -0.012, 0.045); d.Net("trunk", "paint", Wide(ta, a => { var l = new V3[6]; for (int k = 0; k < 6; k++) l[k] = LidP(k, a); return l; }), v3(0, 1, -0.4)).Way(0); d.S[0].Soft = 22; d.Net("trunkLip", "paint", Wide(ta, a => new[] { LidP(5, a), e1(a), e2(a) }), v3(0, -0.5, -1), 1.2); d.Box("strip", "bumper", v3(0, 0.8035, -2.658), v3(0.700, 0.016, 0.020), v3(0, 0, 0), "f", 1.4);
        Func<int, double, V3> du = (k, a) => { V3 p = LidP(k, a); return v3(p.x * 0.965, p.y - 0.028, p.z + (k == 0 ? -0.026 : k == 4 ? 0.030 : 0)); }; double[] tl = { 0, 2, 3 }; d.Net("trunkIn", "hoodin", Wide(tl, a => new[] { du(0, a), du(2, a), du(4, a) }), dn, 0.8).Way(0); d.Zip("trunkInB", "hoodin", Row(tl, a => du(4, a)), Row(ta, e2), v3(0, -0.2, 1), 0.8);
        { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(LidP(0, ta[i]))); for (int i = 0; i < 4; i++) t.Add(LidP(0, ta[i])); rim(d, t.ToArray(), new[] { M(du(0, 3)), M(du(0, 2)), du(0, 0), du(0, 2), du(0, 3) }, v3(0, 0, 1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(d, new[] { w(LidP(0, 3)), w(LidP(1, 3)), w(LidP(2, 3)), w(LidP(3, 3)), w(LidP(4, 3)), w(LidP(5, 3)), w(e1(3)) }, new[] { w(du(0, 3)), w(du(2, 3)), w(du(4, 3)), w(e2(3)) }, v3(s, 0, 0)); } } Low["trunk"] = d;

        // the trunk itself: a bowl with a flat floor, and the spare wheel
        var b = new Pc("bowl"); const double fl = 0.43; V3[] ring = { LidP(0, 0) + v3(0, 0, 0.006), LidP(0, 1) + v3(0, 0, 0.006), LidP(0, 2) + v3(0, 0, 0.006), gapR[0], gapR[1], gapR[2], gapR[3] }; var B = new List<V3[]>();
        for (int i = 0; i < ring.Length; i++) { V3 p = ring[i]; bool fr = i < 3; double z = fr ? -1.70 : i == 3 ? -1.72 : p.z, x = fr ? p.x * 0.93 : 0.585; B.Add(new[] { fr ? p + v3(0, -0.035, 0.003) : p, v3(fr ? p.x : p.x - 0.035, p.y - 0.060, fr ? p.z + 0.015 : i == 3 ? p.z + 0.012 : p.z), v3(x, 0.66, z), v3(x, fl, z) }); }
        B.Add(new[] { gapR[4], v3(0.662, 0.900, -2.570), v3(0.628, 0.66, -2.560), v3(0.628, fl, -2.560) }); B.Add(new[] { cornerG[3], v3(0.655, 0.775, -2.600), v3(0.628, 0.66, -2.590), v3(0.628, fl, -2.590) }); b.Net("bowl", "bowl", B, p => v3(0.2 - p.x, 0, -2.2 - p.z), 0.7);
        B = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0, 0.793, -2.644 }, new[] { 0.357, 0.791, -2.643 }, new[] { 0.692, 0.786, -2.650 } }) { bool c = k[0] > 0.6; double x = c ? 0.655 : k[0]; B.Add(new[] { v3(k[0], k[1], k[2]), v3(x, 0.775, -2.600), v3(c ? 0.628 : x, fl, -2.590) }); } b.Net("bowlBack", "bowl", B, v3(0, 0.2, 1), 0.7); b.Flat("bowlFloor", "bowl", up, 0.6, v3(0, fl, -1.70), v3(0.558, fl, -1.70), v3(0.585, fl, -1.72), v3(0.585, fl, -2.45), v3(0.628, fl, -2.560), v3(0.628, fl, -2.590), v3(0, fl, -2.590));
        Pc y0 = Low["body"]; y0.Put(b); y0.Put(b.Other("bowlL")); V3 c0 = v3(0.17, fl, -2.12); y0.Spin("spare", "rubber", c0, up, 12, false, 0.6, 0.0, 0.29, 0.03, 0.320, 0.15, 0.320, 0.19, 0.27); y0.Spin("spareTop", "wheel", c0, up, 12, true, 0.6, 0.19, 0.27, 0.175, 0.205, 0.125, 0.185, 0.145, 0.07, 0.145, 0.0001);
    }

    // ------------------------------------------------------------------ inside
    // the dashboard's face, from its top to the edge below: z, y
    public static readonly double[] DashZY = { 0.560, 0.957, 0.492, 0.962, 0.464, 0.948, 0.474, 0.936, 0.484, 0.856, 0.468, 0.848, 0.464, 0.776, 0.478, 0.768, 0.505, 0.735, 0.620, 0.725 };
    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0);
        m.Net("floor", "carpet", new List<V3[]> { new[] { v3(-0.785, 0.285, -1.467), v3(0, 0.320, -1.467), v3(0.785, 0.285, -1.467) }, new[] { v3(-0.785, 0.285, 0.40), v3(0, 0.330, 0.40), v3(0.785, 0.285, 0.40) }, new[] { v3(-0.785, 0.405, 0.63), v3(0, 0.445, 0.63), v3(0.785, 0.405, 0.63) }, new[] { v3(-0.785, 0.845, 0.745), v3(0, 0.845, 0.745), v3(0.785, 0.845, 0.745) } }, up, 0.7);
        V3[] w1 = InF(), w2 = Fr(dR, 0.050); r.Flat("kick", "card", into, 0.8, v3(0.785, 0.500, 0.655), v3(0.8063, 0.500, 0.655), v3(0.800, 0.610, 0.655), v3(0.795, 0.780, 0.655), v3(0.782, 0.930, 0.655), Fb(0.655, 0.050), w1[0], v3(0.785, 0.845, 0.745)); r.Net("sillIn", "carpet", new List<V3[]> { new[] { v3(0.785, 0.500, 0.655), v3(0.8063, 0.500, 0.655) }, new[] { v3(0.785, 0.405, 0.630), v3(0.811, 0.405, 0.630) }, new[] { v3(0.785, 0.285, 0.400), v3(0.846, 0.335, 0.400) }, new[] { v3(0.785, 0.285, -1.08), v3(0.846, 0.335, -1.08) } }, v3(-0.4, 1, 0), 0.6);
        // dashboard: the same section from door to door, everything on it is painted; over the gauges a hood
        Func<double, V3[]> sec = x => { var l = new List<V3>(); for (int i = 0; i < DashZY.Length; i += 2) l.Add(v3(Abs(x) > 0.7 && DashZY[i + 1] > 0.94 ? x * 0.765 / 0.788 : x, DashZY[i + 1], DashZY[i])); return l.ToArray(); };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.788, -0.40, 0, 0.40, 0.788 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.7).Soft = 30; m.Zip("dashTop", "dash", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), v3(0, 1, 0)).Soft = 30;
        { var P = new List<V3[]>(); foreach (double[] k in new[] { new[] { -0.632, 0, 0.012 }, new[] { -0.606, 1, 0 }, new[] { -0.385, 1.25, 0 }, new[] { -0.164, 1, 0 }, new[] { -0.138, 0, 0.012 } }) { double t = Min(1, k[1]), h = 0.020 * k[1]; P.Add(new[] { v3(k[0], 0.9595, 0.540), v3(k[0], 0.9620 + h, 0.478), v3(k[0], 0.9500 + h * 0.95, 0.464 - 0.036 * t), v3(k[0], 0.9440 + h * 0.55, 0.468 - 0.018 * t) }); } m.Net("cowling", "dash", P, v3(0, 1, -0.7), 1.1); }
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.040, c1 = SteerAt + ax * 0.22; m.Rod("column", "dash", 0.036, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z);
        m.Box("brake", "rubber", v3(-0.420, 0.430, 0.560), v3(0.130, 0.058, 0.020), v3(30, 0, 0)); m.Box("brakeArm", "dark", v3(-0.420, 0.485, 0.605), v3(0.022, 0.110, 0.016), v3(36, 0, 0), "fb"); m.Box("gas", "rubber", v3(-0.265, 0.425, 0.590), v3(0.055, 0.190, 0.016), v3(38, 0, 0)); m.Box("park", "rubber", v3(-0.615, 0.455, 0.570), v3(0.060, 0.040, 0.016), v3(26, 0, 0)); m.Box("mirrorIn", "dark", v3(0, 1.308, 0.392), v3(0.215, 0.054, 0.020), v3(-8, 16, 0), "", 1.3); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.314, 0.400, 0, 1.362, 0.428);
        // from the middle of the dashboard a wooden console runs down and back between the seats: radio, lever, box with a padded lid
        { double[][] k = { new[] { 0.466, 0.850 }, new[] { 0.436, 0.700 }, new[] { 0.392, 0.560 }, new[] { 0.330, 0.498 }, new[] { 0.040, 0.470 }, new[] { -0.040, 0.470 }, new[] { -0.050, 0.545 }, new[] { -0.330, 0.550 }, new[] { -0.350, 0.520 } }; var P = new List<V3[]>(); foreach (double[] c in k) { double lo = Max(0.33, L(0.466, 0.72, 0.392, 0.36, 0.33, 0.33)(c[0])); P.Add(new[] { v3(-0.122, Min(lo, c[1] - 0.05), c[0]), v3(-0.114, c[1], c[0]), v3(0.114, c[1], c[0]), v3(0.122, Min(lo, c[1] - 0.05), c[0]) }); } m.Net("console", "vinyl", P, p => v3(p.x, 0.3, -0.05), 1.4).Soft = 30; m.Flat("consoleB", "vinyl", v3(0, 0, -1), 0.7, P[8]); }
        m.Rod("lever", "grey", 0.008, 4, 0.000, 0.470, 0.180, 0.000, 0.560, 0.166, 0.000, 0.598, 0.152); m.Spin("knob", "dark", v3(0, 0.592, 0.155), v3(0, 0.91, -0.41), 6, false, 1.2, -0.004, 0.012, 0.014, 0.024, 0.034, 0.022, 0.044, 0.0001);
        Seats(m);
        // lining: every piece ends at the very corners of the outer sheets, so nothing shines through
        double[] cw = { 0, 0.42, 0.78, 1 }; Func<double, double, V3> cl = (u, z) => { V3 p = RoofP(u, z); return v3(p.x * 0.925, p.y - 0.030 + 0.008 * u, z); }; Func<double, V3> cf = u => { V3 p = Shield(u, 1); return v3(p.x * 0.935, p.y - 0.026 + 0.004 * u, p.z - 0.045); }, cb = u => { V3 p = RoofB(u); return v3(p.x * 0.95, p.y - 0.030, p.z + 0.10 - 0.02 * u); };
        m.Net("ceiling", "cloth", Wide(cw, u => new[] { cf(u), cl(u, 0.10), cl(u, Db), cl(u, -0.80), cl(u, -1.10), cb(u) }), dn, 0.6);
        r.Zip("railIn", "cloth", new[] { cf(1), cl(1, 0.10), cl(1, Db), cl(1, -0.80), cl(1, -1.10) }, new[] { w1[4], w1[5], w1[6], w1[7], w2[1], w2[2], w2[3], w2[4] }, v3(-1, -0.7, 0), 0.6);
        { var P = new List<V3[]>(); for (int i = 0; i < 5; i++) P.Add(new[] { Shield(1, tA[i]), w1[i] }); r.Net("pillarA", "vinyl", P, v3(-1, 0, -0.6), 0.7); r.Flat("pillarA2", "vinyl", v3(-1, -1, -0.3), 0.6, Shield(1, 1), w1[4], cf(1)); } m.Net("header", "cloth", Wide(cw, u => new[] { cf(u), Shield(u, 1) }), v3(0, -1, -0.5), 0.6);
        r.Flat("dashEnd", "dash", v3(-0.3, 1, 0), 0.7, Shield(1, 0), w1[0], Fb(0.655, 0.050), v3(0.765, 0.957, 0.560));
        // behind the rear doors: beside the seat, the shelf, the slanted post
        V3 k0 = v3(0.782, 0.930, -1.335), kb = Fb(-1.335, 0.050), k1 = v3(0.700, 0.940, -1.400), k2 = v3(0.665, 0.930, -1.470), h0 = v3(0.7975, 0.700, -1.0955), hb = v3(0.7975, 0.700, -1.335), h1 = v3(0.700, 0.715, -1.400), h2 = v3(0.665, 0.715, -1.470), j1 = v3(0.585, 0.702, -1.125), j2 = v3(0.585, 0.702, -1.470);     // over the wheel, whose top is at 0.64
        r.Net("sideR", "vinyl", new List<V3[]> { new[] { hb, v3(0.795, 0.780, -1.335), k0 }, new[] { h1, v3(0.700, 0.790, -1.400), k1 }, new[] { h2, v3(0.665, 0.790, -1.470), k2 } }, into, 0.8);
        { V3[] c = Card(-1.080, -1.106); r.Net("sideLow", "vinyl", new List<V3[]> { new[] { c[0], c[1], c[2], h0 }, new[] { v3(0.585, 0.285, -1.100), v3(0.585, 0.400, -1.110), v3(0.585, 0.610, -1.120), j1 }, new[] { v3(0.585, 0.285, -1.470), v3(0.585, 0.400, -1.470), v3(0.585, 0.610, -1.470), j2 } }, p => v3(-1, 0, 0.6), 0.7); } r.Flat("sideStep", "vinyl", up, 0.7, h0, hb, h1, h2, j2, j1);
        r.Zip("ledge", "vinyl", new[] { k0, k1, k2 }, new[] { kb, Fb(-1.408, 0.050), Back(1, 0), Back(0.85, 0), Back(0.70, 0) }, v3(-0.4, 1, 0), 0.7); m.Net("shelf", "vinyl", Wide(new[] { 0, 0.35, 0.70 }, u => new[] { v3(0.95 * u, 0.930, -1.470), Back(u, 0) }), v3(0, 1, 0.3), 0.6); m.Flat("wall", "vinyl", v3(0, 0, 1), 0.4, v3(-0.70, 0.285, -1.467), v3(0.70, 0.285, -1.467), v3(0.70, 0.930, -1.467), v3(-0.70, 0.930, -1.467));
        r.Zip("pillarC", "vinyl", new[] { w2[4], w2[5], w2[6], w2[7] }, new[] { cl(1, -1.10), cb(1), Back(1, 1), Back(1, 0.5), Back(1, 0) }, into, 0.7); m.Zip("headerR", "cloth", Row(cw, cb), Row(uW, u => Back(u, 1)), v3(0, -1, 0.4), 0.6); m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, 0.466 + off); V3[] fr = { at(0.180, 0.780, -0.006), at(0.640, 0.780, -0.006), at(0.640, 0.843, -0.002), at(0.180, 0.843, -0.002) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.012)); gl.Flat("glove", "dash", v3(0, 0, -1), 1.6, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dark", l, p => v3(p.x - 0.41, p.y - 0.8115, 0), 0.7); } gl.Box("latch", "grey", at(0.410, 0.832, -0.007), v3(0.034, 0.012, 0.012), v3(0, 0, 0), "f"); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.125, 1.326, 0.315), b = v3(0.520, 1.296, 0.255); vi.Box("visor", "cloth", (a + b) * 0.5, v3(0.405, 0.014, 0.130), v3(-6, 8.7, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }

    static void Seats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends
        Action<string, string, double[], double[], double, double> pad = (name, look, zy, xs, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            Sh s0 = null, l0 = null, r0 = null; for (int i = 0; i + 1 < xs.Length; i += 2) { double x0 = xs[i], x1 = xs[i + 1]; var P = new List<V3[]> { row(x0, small), row(x0 + round, 1), row(x1 - round, 1), row(x1, small) }; Sh a = m.Net(name, look, P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90), b = m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]), c = m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]); if (s0 == null) { s0 = a; l0 = b; r0 = c; } else { a.Of = s0; b.Of = l0; c.Of = r0; } }
        };
        double[] two = { -0.690, -0.145, 0.145, 0.690 }; pad("seatF", "seat", new[] { -0.400, 0.37, -0.400, 0.50, -0.360, 0.545, -0.02, 0.570, 0.17, 0.580, 0.250, 0.535, 0.240, 0.44, 0.200, 0.36 }, two, 0.06, 0.78); pad("backF", "seat", new[] { -0.360, 0.47, -0.305, 0.535, -0.340, 0.71, -0.405, 0.940, -0.445, 1.000, -0.500, 0.985, -0.500, 0.71, -0.480, 0.47 }, two, 0.075, 0.74); foreach (int s in new[] { -1, 1 }) m.Box("seatBase", "dark", v3(0.418 * s, 0.325, -0.09), v3(0.46, 0.080, 0.48), v3(0, 0, 0), "ud", 0.6);
        pad("headF", "seat", new[] { -0.425, 0.985, -0.420, 1.090, -0.445, 1.130, -0.490, 1.125, -0.505, 1.060, -0.490, 0.980 }, new[] { -0.545, -0.290, 0.290, 0.545 }, 0.04, 0.80);
        double[] rear = { -0.655, -0.012, 0.012, 0.655 }; pad("seatR", "seat", new[] { -1.44, 0.43, -1.43, 0.495, -1.10, 0.535, -0.93, 0.540, -0.865, 0.490, -0.885, 0.31 }, rear, 0.055, 0.80); pad("backR", "seat", new[] { -1.445, 0.45, -1.370, 0.52, -1.400, 0.75, -1.430, 0.905, -1.455, 0.945, -1.490, 0.930 }, rear, 0.055, 0.80);
        pad("headR", "seat", new[] { -1.455, 0.920, -1.450, 1.030, -1.475, 1.065, -1.515, 1.060, -1.530, 1.000, -1.515, 0.935 }, new[] { -0.490, -0.240, 0.240, 0.490 }, 0.04, 0.80);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a thick black ring, four spokes and a wide pad
        var w = new Pc("steering"); const int n = 16, k = 5; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = 0.203 + 0.0130 * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), 0.0130 * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * 0.203, p.y / c * 0.203, 0); }, 1.4);
        foreach (double[] s in new[] { new[] { 0.088, 0.026, 6.0 }, new[] { 0.070, -0.050, -38.0 } }) foreach (int g in new[] { 1, -1 })
        {
            double a = s[2] * PI / 180; V3 p0 = v3(s[0] * g, s[1], 0.012), p1 = v3(0.198 * Cos(a) * g, 0.198 * Sin(a), 0), d = (p1 - p0).Unit, sd = v3(-d.y, d.x, 0) * 0.017 * g, back = v3(0, 0, -0.010); if (sd.y < 0) sd = sd * -1;
            w.Flat("spoke", "wheelrim", v3(0, 0, 1), 1.2, p0 + sd * 1.3, p1 + sd, p1 - sd, p0 - sd * 1.3); w.Flat("spokeB", "wheelrim", v3(0, 0, -1), 0.7, p0 + sd * 1.3 + back, p1 + sd + back, p1 - sd + back, p0 - sd * 1.3 + back); w.Flat("spokeU", "wheelrim", sd, 0.7, p0 + sd * 1.3, p1 + sd, p1 + sd + back, p0 + sd * 1.3 + back); w.Flat("spokeE", "wheelrim", sd * -1, 0.7, p0 - sd * 1.3, p1 - sd, p1 - sd + back, p0 - sd * 1.3 + back);
        }
        w.Box("hub", "wheelrim", v3(0, -0.012, 0.004), v3(0.196, 0.104, 0.052), v3(0, 0, 0), "b", 1.5); w.Spin("hubB", "dash", v3(0, 0, -0.012), v3(0, 0, -1), 10, false, 0.8, 0, 0.050, 0.040, 0.040);
        V3 f = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + f * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a flat light disc, its ring of slots is painted
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.9, 0.098, 0.320, 0.108, 0.268, 0.100, 0.212, 0.094, 0.203, 0.092, 0.184, 0.102, 0.146, 0.106, 0.060, 0.106, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.098, 0.320, 0.098, 0.320); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.7, 0.098, 0.320, 0.104, 0.250, 0.030, 0.185, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Action<string, Func<double, double, V3>, V3> wide = (n, f, to) => { var p = new Pc(n) { Glass = true, Soft = 60 }; p.Net(n, "glass", Wide(uW, u => new[] { f(u, -0.014), f(u, 0.5), f(u, 1.014) }), to); Low[n] = p; };
        wide("glass_front", (u, v) => Shield(u, v) + v3(u > 0.9 ? 0.006 : 0, -0.003, -0.003), v3(0, 0.4, 1)); wide("glass_rear", (u, v) => Back(u, v) + v3(u > 0.9 ? 0.004 : 0, -0.002, u > 0.9 ? 0.010 : 0.003), v3(0, 0.5, -1));
        // side windows: between both sides of the frame
        Func<double[], double[], List<V2>> mid = (a, b) => { var l = new List<V2>(); for (int i = 0; i < a.Length; i += 2) l.Add(q(a[i] * 0.45 + b[i] * 0.55, a[i + 1] * 0.45 + b[i + 1] * 0.55)); return l; }; Func<V2, V3> pane = p => Fr(p.x, p.y, 0.022);
        var o = mid(dF, iF); o[0] = q(0.640, 0.932); o.Add(q(-0.215, 0.940)); var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; g.Face("glass_door", "glass", o, null, pane, v3(1, 0.4, 0)); o = mid(dR, iR); o[o.Count - 1] = q(-1.365, 0.962); o.Add(q(-0.283, 0.940)); var h = new Pc("glass_doorBR") { Glass = true, Soft = 60 }; h.Face("glass_doorB", "glass", o, null, pane, v3(1, 0.4, 0));
        Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL"); Low["glass_doorBR"] = h; Low["glass_doorBL"] = h.Other("glass_doorBL");
        // lid of the filler, on the right rear fender, bent along the thin line
        var fu = new Pc("fuel"); Func<double, double, double, V3> at = (z, y, d) => S(z, y) + v3(d, 0, 0); double za = fz[0] - 0.003, zb = fz[1] + 0.003; V3[] a6 = { at(za, 0.841, 0.002), at(zb, 0.841, 0.002), at(zb, Up(zb), 0.002), at(zb, 0.943, 0.002), at(za, 0.943, 0.002), at(za, Up(za), 0.002) }, b6 = Array.ConvertAll(a6, p => p + v3(-0.006, 0, 0));
        fu.Net("fuel", "paint", new List<V3[]> { new[] { a6[0], a6[5], a6[4] }, new[] { a6[1], a6[2], a6[3] } }, v3(1, 0.3, 0), 1.2).Soft = 14; fu.Net("fuelIn", "dark", new List<V3[]> { new[] { b6[0], b6[5], b6[4] }, new[] { b6[1], b6[2], b6[3] } }, v3(-1, -0.3, 0), 0.8); { var l = new List<V3[]>(); for (int i = 0; i <= 6; i++) l.Add(new[] { a6[i % 6], b6[i % 6] }); V3 c = (a6[0] + a6[3]) * 0.5; fu.Net("fuelRim", "dark", l, p => v3(0, p.y - c.y, p.z - c.z), 0.6); } Low["fuel"] = fu;
    }

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    // the picture of the gauges, 1024 x 512: one black panel with three round dials (real metres)
    public const double WinX0 = -0.592, WinX1 = -0.178, WinY0 = 0.8615, WinY1 = 0.9345, DashDpm = 1024 / (WinX1 - WinX0), DialR = 0.0345; public const int DashW = 1024, DashH = 512; public static readonly double[] DialX = { -0.504, -0.385, -0.266 }; public const double DialY = 0.8980;
    static void Loosen()
    {
        Loose["snow_hood"] = Cad.SnowOn(HoodAt, -1, (u, v) => { double k = u * 2 - 1, x = 0.715 * k, a = Abs(x) / 0.735, z0 = 1.060 - 0.165 * Pow(a, 2.2), z1 = 2.262 - 0.135 * Pow(a, 2.0); return new V2(x, z0 + (z1 - z0) * v); }, 1.43, 1.2, 8, 6, 0.055, 3); Loose["snow_trunk"] = Cad.SnowOn(DeckAt, -1, (u, v) => { double x = (u * 2 - 1) * 0.670, a = Abs(x) / 0.70, z0 = -2.585 + 0.03 * Pow(a, 4), z1 = -2.080 + 0.22 * Pow(a, 2.6); return new V2(x, z0 + (z1 - z0) * v); }, 1.34, 0.6, 7, 4, 0.055, 11);
        Loose["snow_roof"] = Cad.SnowOn(RoofAt, -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.410 - 0.085 * Pow(a, 3), r = -1.365 + 0.03 * a, z = r + (f - r) * v; return new V2(k * (Xe(Max(-1.366, Min(0.361, z))) - 0.040), z); }, 1.24, 1.75, 6, 6, 0.060, 23);
        // lit: the big rectangular lens of each headlamp, and the red parts of the rear lamps
        var gh = new Mesh3(); { double[][] c = { new[] { 0.560, 0.614 }, new[] { 0.758, 0.614 }, new[] { 0.758, 0.772 }, new[] { 0.560, 0.772 } }; V3 nn = v3(0.32, 0, 1).Unit; int i = -1; foreach (double[] p in c) { V3 a = Lens(p[0], p[1]) + v3(0.001, 0, 0.004); int j = gh.Add(a, nn); if (i < 0) i = j; } gh.Tri(i, i + 1, i + 2, Mat.Lamp); gh.Tri(i, i + 2, i + 3, Mat.Lamp); } gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); { double[] xs = { 0.545, 0.692, 0.767 }; int i = -1; foreach (double x in xs) foreach (double y in new[] { 0.640, 0.778 }) { double z = L(0.357, -2.662, 0.535, -2.659, 0.692, -2.650, 0.767, -2.611)(x) - (0.786 - y) * 0.05 - 0.004; int j = gt.Add(v3(x, y, z), v3(0, 0, -1)); if (i < 0) i = j; } for (int k = 0; k < 2; k++) { int a = i + k * 2; gt.Tri(a, a + 1, a + 3, Mat.Red); gt.Tri(a, a + 3, a + 2, Mat.Red); } } gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        var df = new Mesh3(); { Func<double, double> zy = L(0.856, 0.484, 0.936, 0.474); V3 a = v3(WinX0, WinY0, zy(WinY0)), b = v3(WinX1, WinY0, zy(WinY0)), c = v3(WinX1, WinY1, zy(WinY1)), d = v3(WinX0, WinY1, zy(WinY1)), nn = V3.Cross(d - a, b - a).Unit; if (nn.z > 0) nn = nn * -1; int i = df.Add(a + nn * 0.0012, nn); df.Add(b + nn * 0.0012, nn); df.Add(c + nn * 0.0012, nn); df.Add(d + nn * 0.0012, nn); double t0 = 1 - (WinY1 - WinY0) * DashDpm / DashH; df.U[i] = new V2(0, t0); df.U[i + 1] = new V2(1, t0); df.U[i + 2] = new V2(1, 1); df.U[i + 3] = new V2(0, 1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
}
