using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The compact two-door hardtop of 1970 in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0.
/// </summary>
static class Drt
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.410, AxR = -1.410, HubY = 0.320, HubX = 0.722, St = 0.745, Df = 0.785, Dr = -0.497, Belt = 0.965, WallF = 0.70, WallR = 2.02, WallX = 0.565, S0 = 0.268, S1 = 0.360, Uz = 2.00;
    public static readonly V3 SteerAt = new V3(-0.360, 0.832, 0.262), SteerAxis = new V3(0, 0.40, -0.9165);

    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double z, double y) { return new V2(z, y); }
    static List<V2> Ln(params V2[] p) { return new List<V2>(p); }
    static double Sm(double a, double b, double x) { double t = Max(0, Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }
    static Func<double, double> L(params double[] a) { return Cad.L(a); }
    /// <summary>Both halves of something drawn for the right half: f(u) for u from 0 (middle) to 1.</summary>
    static V3[] Row(double[] us, Func<double, V3> f) { var l = Wide(us, u => new[] { f(u) }); var o = new V3[l.Count]; for (int i = 0; i < o.Length; i++) o[i] = l[i][0]; return o; }
    static List<V3[]> Wide(double[] us, Func<double, V3[]> f) { var o = new List<V3[]>(); for (int i = us.Length - 1; i > 0; i--) o.Add(Array.ConvertAll(f(us[i]), p => v3(-p.x, p.y, p.z))); foreach (double u in us) o.Add(f(u)); return o; }

    // ------------------------------------------------------------------ the sides, measured: lines that run along the car
    /// <summary>Height where the shoulder begins to round, of the lower break, and of the edge of the shoulder; half-width at each of them.</summary>
    public static readonly Func<double, double>
        Up = L(2.165, 0.800, 2.06, 0.826, 1.90, 0.848, 1.40, 0.872, Df, 0.888, Dr, 0.897, -1.40, 0.896, -2.00, 0.880, -2.40, 0.848, -2.47, 0.832, -2.53, 0.786),
        Lo = L(1.11, 0.500, Df, 0.500, Dr, 0.505, -2.50, 0.520);
    static readonly Func<double, double>
        Ty = L(2.165, 0.850, 2.10, 0.870, 2.00, 0.886, 1.80, 0.902, 1.50, 0.918, 1.20, 0.931, 0.93, 0.940, Df, 0.946, Dr, 0.951, -1.40, 0.950, -1.80, 0.942, -2.13, 0.927, -2.36, 0.912, -2.44, 0.902, -2.49, 0.855, -2.53, 0.795),
        Tx = L(2.165, 0.836, 2.05, 0.838, 1.60, 0.834, Df, 0.828, Dr, 0.830, -1.40, 0.834, -2.00, 0.822, -2.30, 0.804, -2.44, 0.792, -2.49, 0.796, -2.53, 0.796),
        Xu = L(2.165, 0.858, 2.05, 0.872, 1.80, 0.874, Df, 0.866, Dr, 0.868, -1.40, 0.872, -2.00, 0.862, -2.30, 0.842, -2.47, 0.822, -2.53, 0.812),
        Xs = L(2.205, 0.868, 2.05, 0.884, 1.85, 0.886, Df, 0.882, Dr, 0.884, -1.40, 0.888, -2.00, 0.880, -2.30, 0.864, -2.47, 0.842, -2.56, 0.824),
        Xl = L(2.15, 0.862, 1.95, 0.868, 1.05, 0.872, -1.60, 0.874, -2.30, 0.852, -2.56, 0.816);
    /// <summary>Both ends tuck in below.</summary>
    static readonly Func<double, double> X0 = L(2.10, 0.720, 1.85, 0.815, -1.90, 0.815, -2.40, 0.715), X1 = L(2.10, 0.765, 1.85, 0.852, -1.90, 0.852, -2.40, 0.758);
    static double SideX(double z, double y)
    {
        double up = Up(z), top = Max(Ty(z), up + 1e-4); double[] Y = { S0, S1, Lo(z), St, up, top }, X = { X0(z), X1(z), Xl(z), Xs(z), Xu(z), Tx(z) }; if (up < St + 0.01) { Y[4] = Max(up, St + 1e-4); Y[5] = Max(top, St + 2e-4); } int i = 0; while (i < 4 && y > Y[i + 1]) i++;
        double d = Y[i + 1] - Y[i]; return d < 1e-5 ? X[i + 1] : X[i] + (X[i + 1] - X[i]) * (y - Y[i]) / d;
    }
    static V3 S(double z, double y) { return v3(SideX(z, y), y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 T2(double z) { return S(z, Ty(z)); }

    // edges shared by the doors and what lies beside them
    static V2[] Post(double z) { return new[] { q(z, S1), q(z, Lo(z)), q(z, St), q(z, Up(z)), q(z, Ty(z)) }; }
    static readonly double[] zF = { Df, 0.93, 1.20, 1.50, 1.80, 2.00, 2.10, 2.165 }, zR = { Dr, -1.110, -1.60, -2.00, -2.30, -2.44, -2.49, -2.53 };
    static readonly V2[] arF = { q(1.790, 0.362), q(1.757, 0.490), q(1.716, 0.598), q(1.620, 0.675), q(1.490, 0.707), q(1.350, 0.704), q(1.220, 0.668), q(1.110, 0.570), q(1.040, 0.450), q(1.002, S1), q(0.985, S0) };
    static readonly V2[] arR = { q(-1.018, S0), q(-1.030, S1), q(-1.045, 0.445), q(-1.090, 0.528), q(-1.190, 0.570), q(-1.370, 0.582), q(-1.550, 0.574), q(-1.675, 0.540), q(-1.755, 0.462), q(-1.838, 0.378) };

    // the plane of the side windows; d = how far in
    static V3 Fr(double z, double y, double d = 0) { return v3(0.760 - 0.385 * (y - Belt) - d, y, z); }
    static V3[] Fr(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = Fr(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // the bright rail around both side windows, outer and inner edge: from the foot of the windshield over the top down to the belt; there is no post between the panes
    static readonly double[] dA = { 0.640, Belt, 0.545, 1.050, 0.445, 1.143, 0.335, 1.243, 0.228, 1.322, 0.100, 1.344, -0.100, 1.352, Dr, 1.342, -0.565, 1.328, -0.632, 1.302, -0.770, 1.220, -0.890, 1.135, -1.010, 1.045, -1.110, Belt },
        iA = { 0.560, Belt, 0.520, 1.040, 0.420, 1.125, 0.312, 1.222, 0.212, 1.290, 0.090, 1.310, -0.100, 1.318, Dr, 1.308, -0.550, 1.294, -0.612, 1.270, -0.745, 1.187, -0.862, 1.102, -0.970, 1.020, -1.040, Belt };
    const int Top0 = 4, Mid = 7, Top1 = 9, Last = 13;      // points of the rail: at the top of the windshield, between the panes, where the roof ends, its foot behind
    static readonly V3 bF = new V3(0.760, Belt, 0.735), bR = new V3(0.760, Belt, -1.110);
    static readonly double[] tA = { 0, 0.27, 0.50, 0.76, 1 };      // where the pillar's corners lie along the edge of the windshield
    /// <summary>Inner side of the rail: beside the windshield it follows the glass, over the windows it is 5 cm in.</summary>
    static V3[] InA() { V3[] w = Fr(dA, 0.050); for (int i = 0; i < 4; i++) w[i] = Shield(1, tA[i]) + v3(0.004, i == 0 ? -0.004 : -0.002, -0.020); return w; }

    // ------------------------------------------------------------------ glass and roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1.0 }, uR = { 0, 0.42, 0.78, 1.0 };
    static V3 Shield(double u, double t)
    {
        double a = Pow(u, 2.3); V3 b = v3(0.714 * u, 0.975 + 0.022 * (1 - u * u), 0.655 + 0.170 * (1 - a)), c = v3(0.600 * u, 1.320 + 0.022 * (1 - Pow(u, 2.6)), 0.245 + 0.085 * (1 - u * u * u)); double k = 4 * t * (1 - t); return Mix(b, c, t) + v3(0.0075 * u, 0.011 * (1 - u) - 0.002 * u, 0.018 + 0.004 * u) * k;
    }
    // the rear glass is hollow: its middle lies further forward than its corners, and the pillars run on behind it
    static readonly Func<double, double> bx = L(0, 0, 0.35, 0.240, 0.70, 0.470, 1, 0.612), by = L(0, 1.000, 0.70, 0.986, 1, 0.968), bz = L(0, -1.420, 0.35, -1.432, 0.70, -1.478, 1, -1.560), cx = L(0, 0, 0.35, 0.200, 0.70, 0.385, 1, 0.525), cy = L(0, 1.302, 0.35, 1.300, 0.70, 1.293, 1, 1.278), cz = L(0, -1.052, 0.35, -1.053, 0.70, -1.060, 1, -1.076);
    /// <summary>Lower edge of the rear glass.</summary>
    public static readonly Func<double, double> BackZ = L(0, -1.420, 0.240, -1.432, 0.470, -1.478, 0.612, -1.560);
    static V3 Back(double u, double t) { double k = 4 * t * (1 - t); return Mix(v3(bx(u), by(u), bz(u)), v3(cx(u), cy(u), cz(u)), t) + v3(0.003 * u, 0.005, -0.003) * k; }
    const double Step = -0.860, Sx = 0.607, Sy = 1.322;      // the line across the roof, where it begins to fall
    static readonly Func<double, double> Yc = L(0.33, 1.342, 0.08, 1.374, -0.10, 1.386, Dr, 1.390, -0.65, 1.385, Step, 1.370), Ye = L(0.245, 1.320, 0.08, 1.352, -0.10, 1.360, Dr, 1.352, -0.65, 1.342, Step, Sy), Xe = L(0.245, 0.600, 0.08, 0.610, -0.10, 0.614, Dr, 0.614, -0.65, 0.613, Step, Sx), Fall = L(0, 0, 0.42, 0.10, 0.78, 0.36, 1, 1);
    static V3 RoofP(double u, double z) { return v3(u * Xe(z), Yc(z) - (Yc(z) - Ye(z)) * Fall(u), z); }
    static V3 RoofB(double u) { return v3(L(0, 0, 0.42, 0.228, 0.78, 0.415, 1, 0.545)(u), L(0, 1.318, 0.42, 1.316, 0.78, 1.308, 1, 1.292)(u), L(0, -1.030, 0.42, -1.034, 0.78, -1.044, 1, -1.055)(u)); }
    static V3[] RoofRow(double u) { return new[] { Shield(u, 1), RoofP(u, 0.08), RoofP(u, Dr), RoofP(u, -0.65), RoofP(u, Step), RoofB(u) }; }
    /// <summary>The crease that comes down the rear pillar, from the roof to its foot far behind the glass.</summary>
    static readonly V3[] Kr = { v3(Sx, Sy, Step), v3(0.624, 1.270, -1.085), v3(0.662, 1.130, -1.335), v3(0.705, 0.974, -1.590) };
    static readonly V3 Foot = v3(0.645, 0.962, -1.700), Hip = v3(0.765, 0.955, -1.700);      // the body under the lower corner of the rear glass

    // ------------------------------------------------------------------ hood and lid of the trunk: rows from side to side
    static readonly double[] hz = { 0.905, 1.20, 1.55, 1.85, 2.04, 2.13, 2.190 }, hy = { 0.985, 0.973, 0.952, 0.922, 0.892, 0.868, 0.838 }, hd = { 0.130, 0.030, 0.010, 0.0, 0.0, 0.006, 0.012 }, hg = { 0.960, 0.945, 0.928, 0.902, 0.873, 0.850, 0.824 }, hx = { 0.7150, 0.7220, 0.7300, 0.7380, 0.7440, 0.7480, 0.7480 }, ha = { 0, 0.17, 0.60, 1 };
    static V3 HoodP(int k, double a) { return v3(a * hx[k], hy[k] - (hy[k] - hg[k]) * Pow(a, 2.4) + 0.004 * (1 - Sm(0.12, 0.30, a)), hz[k] - hd[k] * Pow(a, k < 3 ? 2 : 1.5)); }
    static readonly double[] ta = { 0, 0.36, 0.69, 1 }, lz = { -1.580, -1.930, -2.200, -2.385, -2.442, -2.495, -2.538 }, ly = { 0.985, 0.962, 0.938, 0.915, 0.900, 0.835, 0.768 }, le = { 0.948, 0.942, 0.926, 0.908, 0.888, 0.825, 0.760 }, lx = { 0.6000, 0.6020, 0.6040, 0.6060, 0.6100, 0.6200, 0.6280 }, lb = { -0.265, -0.050, 0, 0.015, 0.017, 0.020, 0.020 };
    static V3 LidP(int k, double a) { return v3(a * lx[k], ly[k] - (ly[k] - le[k]) * Pow(a, 2.2), lz[k] + lb[k] * Pow(a, 2.6)); }
    // the same as smooth surfaces, for the snow that lies on them: (x, z) -> place
    static double[] Zip2(double[] a, double[] b) { var o = new double[a.Length * 2]; for (int i = 0; i < a.Length; i++) { o[i * 2] = a[i]; o[i * 2 + 1] = b[i]; } return o; }
    static readonly Func<double, double> HY = L(Zip2(hz, hy)), HG = L(Zip2(hz, hg)), HD = L(Zip2(hz, hd)), LY = L(Zip2(lz, ly)), LG = L(Zip2(lz, le)), LB = L(Zip2(lz, lb));
    static V3 HoodAt(V2 p) { double x = Abs(p.x), a = Min(1.1, x / 0.735), z = p.y + HD(p.y) * Pow(a, p.y < 1.8 ? 2 : 1.5), y = HY(z), g = HG(z); return v3(p.x, y - (y - g) * Pow(a, 2.4) + 0.004 * (1 - Sm(0.12, 0.30, a)), p.y); }
    static V3 DeckAt(V2 p) { double x = Abs(p.x), k = Min(1.1, x / 0.605), z = p.y - LB(p.y) * Pow(k, 2.6), y = LY(z), g = LG(z); return v3(p.x, y - (y - g) * Pow(k, 2.2), p.y); }
    static V3 RoofAt(V2 p)
    {
        double z = Max(-1.030, Min(0.33, p.y)); Func<double, double> f = L(0, 0, 0.2, 0.02, 0.42, 0.10, 0.6, 0.20, 0.78, 0.36, 0.9, 0.62, 1, 1); if (z >= Step) { double u = Min(1, Abs(p.x) / Xe(z)); return v3(p.x, Yc(z) - (Yc(z) - Ye(z)) * f(u), p.y); }
        double t = (z - Step) / (-1.030 - Step), xe = Sx + (0.545 - Sx) * t, w = Min(1, Abs(p.x) / xe); return v3(p.x, 1.370 + (1.318 - 1.370) * t - (0.048 + (0.026 - 0.048) * t) * f(w), p.y);
    }

    // edge of the openings, right side
    static readonly V3[] gapF = Gap(k => HoodP(k, 1)), gapR = Gap(k => LidP(k, 1));
    static V3[] Gap(Func<int, V3> f) { var o = new V3[7]; for (int i = 0; i < 7; i++) o[i] = f(i) + v3(0.004, 0, 0); return o; }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cabin(r, m); Nose(r, m); Tail(r, m); Bay(r, m); var l = r.Other("left"); Filler(m);
        var b = new Pc("body"); b.Put(r); b.Put(l); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    /// <summary>Height of the panels that close the car below, in front and behind.</summary>
    static double UnderF(double z) { return 0.225 + Max(0, z - 1.45) / 0.55 * 0.115; }
    static double Floor(double z) { return UnderF(Min(z, Uz)) + 0.012 + Max(0, z - Uz) * 0.2; }
    static double UnderR(double z) { return 0.268 + (-1.018 - z) / 1.40 * 0.095; }
    static readonly V2[] End = { q(-2.548, 0.758), q(-2.552, 0.690), q(-2.556, 0.620), q(-2.556, 0.520), q(-2.395, 0.402), q(-2.250, 0.387) };      // the rear end of the fender, down to the sill behind the wheel
    static readonly V2[] nF = { q(2.188, 0.800), q(2.200, St), q(2.190, 0.600), q(2.150, 0.500), q(2.060, 0.425), q(1.930, 0.388) };      // the front edge of the fender, beside the lamps and down to the wheel
    static void Sides(Pc r)
    {
        var o = Ln(q(Df, S0)); o.AddRange(Post(Df)); for (int i = 1; i < zF.Length; i++) o.Add(q(zF[i], Ty(zF[i]))); o.AddRange(nF); o.AddRange(arF);
        r.Face("fenderF", "paint", o, new List<List<V2>> { Ln(q(Df, Up(Df)), q(1.40, Up(1.40)), q(2.0, Up(2.0)), q(2.188, 0.800)), Ln(q(Df, St), q(1.50, St), nF[1]), Ln(q(Df, Lo(Df)), q(1.073, 0.507)) }, S, v3(1, 0.1, 0)).Soft = 14;
        o = Ln(q(Dr, S0)); o.AddRange(Post(Dr)); for (int i = 1; i < zR.Length; i++) o.Add(q(zR[i], Ty(zR[i]))); o.AddRange(End); for (int i = arR.Length - 1; i >= 0; i--) o.Add(arR[i]);
        List<V2> u = Ln(q(Dr, Up(Dr))); foreach (double z in new[] { -1.40, -2.00, -2.40, -2.47 }) u.Add(q(z, Up(z))); u.Add(End[0]);
        r.Face("quarter", "paint", o, new List<List<V2>> { u, Ln(q(Dr, Lo(Dr)), q(-1.077, 0.505)), Ln(q(Dr, St), q(-1.50, St), q(-2.20, St), q(-2.46, St), End[1]) }, S, v3(1, 0.1, 0)).Soft = 14;
        r.Net("sill", "paint", new List<V3[]> { new[] { S(Df, S1), S(Df, S0) }, new[] { S(Dr, S1), S(Dr, S0) } }, v3(1, 0, 0));
        // tops of both, from the shoulder to the gap of the lid
        double[] fz = { 0, 0.905, 1.19, 1.52, 1.82, 2.01, 2.105, 2.170 }, fy = { 0, 0.951, 0.939, 0.924, 0.902, 0.880, 0.861, 0.840 }; var T = new List<V3[]> { new[] { T2(Df), bF, Shield(1, 0) } }; for (int i = 1; i < 8; i++) T.Add(new[] { T2(zF[i]), v3(0.785, fy[i], fz[i]), gapF[i - 1] }); r.Net("fendTop", "paint", T, v3(0.2, 1, 0));
        r.Zip("hipFoot", "paint", new[] { T2(-1.110), T2(-1.60), Hip }, new[] { bR, Kr[3], Foot }, v3(0.3, 1, 0));
        double[] rz = { -1.99, -2.25, -2.405, -2.457, -2.524 }; T = new List<V3[]> { new[] { T2(-1.60), Hip, gapR[0] } }; foreach (double[] k in new[] { new[] { -2.00, -1.99, 0.940, 1 }, new[] { -2.30, -2.25, 0.921, 2 }, new[] { -2.44, -2.405, 0.906, 3 }, new[] { -2.44, -2.440, 0.898, 4 }, new[] { -2.49, -2.482, 0.842, 5 }, new[] { -2.53, -2.524, 0.778, 6 } }) T.Add(new[] { T2(k[0]), v3(0.710, k[2], k[1]), gapR[(int)k[3]] });
        r.Net("hipTop", "paint", T, p => v3(0.2, p.z < -2.45 ? 0.6 : 1, p.z < -2.45 ? -1 : 0)); r.Flat("beltF", "paint", v3(0.5, 1, 0.3), bF, Fr(0.640, Belt), Shield(1, 0));
        // over the panes there is no door: the shoulder behind it goes on to the pillar
        r.Zip("beltR", "paint", new[] { T2(Dr), T2(-1.110) }, new[] { Fr(Dr, Belt), Fr(-1.040, Belt), bR }, v3(0.7, 1, 0));
        // wheel houses
        foreach (var a in new[] { arF, arR })
        {
            double xi = a == arF ? WallX : 0.555, c = a == arF ? AxF : AxR; var H = new List<V3[]>(); var low = new List<V3>(); foreach (V2 p in a) { V3 e = S(p), i = v3(xi, e.y > 0.42 ? e.y + 0.03 : a == arF ? UnderF(e.z) : UnderR(e.z), e.z); if (a == arR && e.y > 0.42) i.y += 0.09; H.Add(new[] { e, i }); low.Add(i); }
            r.Net("house", "under", H, p => v3(0, 0.3 - p.y, c - p.z), 0.8); if (a == arF) low.Add(v3(xi, UnderF(1.45), 1.45)); r.Flat("houseIn", "under", v3(1, 0, 0), 0.7, low.ToArray());
        }
        // what closes the body below
        r.Net("sillLow", "under", new List<V3[]> { new[] { S(0.985, S0), v3(0.73, 0.245, 0.985) }, new[] { S(Df, S0), v3(0.73, 0.245, Df) }, new[] { S(Dr, S0), v3(0.73, 0.245, Dr) }, new[] { S(-1.018, S0), v3(0.73, 0.245, -1.018) } }, v3(0, -1, 0), 0.6);
        r.Net("lowF", "under", new List<V3[]> { new[] { S(1.790, 0.362), v3(WallX, UnderF(1.790), 1.790) }, new[] { S(1.930, 0.388), v3(WallX, UnderF(1.930), 1.930) }, new[] { S(2.060, 0.425), v3(WallX, UnderF(Uz), Uz) } }, v3(0, -1, 0), 0.6);
        r.Net("lowR", "under", new List<V3[]> { new[] { S(-1.838, 0.378), v3(0.555, UnderR(-1.838), -1.838) }, new[] { S(-2.250, 0.387), v3(0.555, UnderR(-2.250), -2.250) }, new[] { S(-2.395, 0.402), v3(0.555, UnderR(-2.395), -2.395) } }, v3(0, -1, 0), 0.6);
    }

    /// <summary>The filler sits in the left rear fender behind a round lid that lies on the sheet.</summary>
    public static readonly V3 FuelAt = new V3(-0.8790, 0.820, -1.810); public const double FuelR = 0.047;
    static readonly V3 FuelN = new V3(-1, 0.10, 0).Unit;
    static void Filler(Pc m) { m.Spin("hole", "dark", FuelAt + FuelN * 0.001, FuelN, 12, true, 1.5, 0, FuelR - 0.002, 0.0015, FuelR - 0.003, 0.0016, 0.0001); m.Spin("cap", "cap", FuelAt + FuelN * 0.002, FuelN, 10, true, 2.0, 0, 0.030, 0.007, 0.028, 0.008, 0.0001); }


    // ------------------------------------------------------------------ cabin
    static readonly double[] kx = { 0, 0.26, 0.50, 0.7190 };      // hood's edge at the cowl
    static double At(double[] a, double u) { for (int i = 0; i < uW.Length; i++) if (Abs(uW[i] - u) < 1e-9) return a[i]; throw new Exception("station " + u); }
    static void Cabin(Pc r, Pc m)
    {
        m.Net("roof", "roof", Wide(uR, RoofRow), v3(0, 1, 0)).Way(90); V3[] e = RoofRow(1), d = Fr(dA), i = Fr(iA, 0.014), n = InA(), i2 = Fr(iA, 0.014);
        { var a = new List<V3>(); for (int k = Top0; k <= Top1; k++) a.Add(d[k]); r.Zip("rail", "roof", new[] { e[0], e[1], e[2], e[3] }, a.ToArray(), v3(1, 0.7, 0)); }
        { var P = new List<V3[]>(); for (int k = 0; k < 5; k++) P.Add(new[] { Shield(1, tA[k]), d[k] }); r.Net("pillarF", "trim", P, v3(1, 0.4, 0.6)); }
        r.Flat("pillarR", "roof", v3(1, 0.4, 0), e[3], Kr[0], Kr[1], Kr[2], Kr[3], d[Last], d[12], d[11], d[10], d[Top1]);
        r.Net("pillarB", "roof", new List<V3[]> { new[] { Kr[0], RoofB(1) }, new[] { Mix(Kr[0], Kr[1], 0.55), Back(1, 1) }, new[] { Kr[1], Back(1, 0.70) }, new[] { Kr[2], Back(1, 0.30) }, new[] { Kr[3], Back(1, 0) } }, v3(0.6, 0.5, -1)); r.Flat("pillarFoot", "roof", v3(0.4, 0.8, -1), Kr[3], Back(1, 0), Foot);
        m.Zip("overhang", "trim", Row(uR, RoofB), Row(uW, u => Back(u, 1)), v3(0, 0.2, -1), 0.6);
        // the bright rail of the windows, one from the windshield to the rear pillar
        { var P = new List<V3[]>(); var I = new List<V3[]>(); for (int k = 0; k <= Last; k++) { P.Add(new[] { d[k], i[k] }); I.Add(new[] { n[k], i2[k] }); } r.Net("frame", "trim", P, v3(1, 0.3, 0)); r.Net("frameIn", "vinyl", I, v3(-1, -0.3, 0), 0.7); }
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.014 : 0.024; r.Flat(k > 0 ? "sash" : "sashIn", "trim", v3(k, 0.3 * k, 0), Fr(Dr - 0.004, Belt - 0.002, dv), Fr(Dr - 0.022, Belt - 0.002, dv), Fr(Dr - 0.022, 1.312, dv), Fr(Dr - 0.004, 1.312, dv)); }      // the edge of the rear pane
        // from the rear glass to the lid of the trunk
        m.Net("deckFixed", "paint", Wide(uW, u => { double a = At(new[] { 0, 0.36, 0.69, 1 }, u); V3 b = Back(u, 0), c = u > 0.9 ? gapR[0] : LidP(0, a) + v3(0, 0, 0.006), k = u > 0.9 ? Foot : b + v3(0, -0.016, -0.022); return new[] { b, k, c, c + v3(0, -0.035, 0.003) }; }), v3(0, 1, -0.2)); r.Flat("deckEnd", "paint", v3(0.2, 1, 0), Foot, Hip, gapR[0]);
        // from the hood to the windshield; the vents are painted
        m.Net("cowl", "paint", Wide(uW, u => { double x = At(kx, u), a = x / 0.7150; V3 g = Shield(u, 0), c = u > 0.9 ? gapF[0] : v3(x, HoodP(0, 0).y - 0.025 * Pow(a, 2.4) - (u > 0 ? 0.004 : 0), 0.905 - 0.130 * a * a - 0.006); return new[] { g, c, c + v3(0, -0.035, 0.002) }; }), v3(0, 1, 0.4), 1.3);
        foreach (double x in new[] { -0.56, 0.06 }) { V3 a = Shield(Abs(x) / 0.714, 0.045) + v3(0, 0.010, 0.010), b = Shield(Abs(x + 0.46) / 0.714, 0.045) + v3(0, 0.010, 0.010); a.x = x; b.x = x + 0.46; V3 k = Shield(Abs(x + 0.23) / 0.714, 0.045) + v3(0, 0.010, 0.010); k.x = x + 0.23; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, k.x, k.y, k.z, b.x, b.y, b.z); }
        m.Rod("antenna", "grey", 0.0045, 3, 0.800, 0.930, 0.980, 0.830, 1.52, 0.930);
    }
    // ------------------------------------------------------------------ front
    public const double GTop = 0.761, GLow = 0.637, PTop = 0.800, PLow = 0.595, GIn = 0.050, GOut = 0.590;      // the panel of the front and the hollow window of the grille in it
    static readonly double[] sx = { 0, GIn, 0.32, GOut, 0.752, 0.860 };      // stations across the front
    static double Zl(double x) { return x < 0.60 ? 2.185 - 0.012 * Pow(x / 0.60, 1.6) : 2.173 - (x - 0.60) * 0.100; }      // the face of the lamps
    static V3 Fp(double x, double y, double back = 0) { return v3(x, y, Zl(x) - back - (y - PLow) * 0.03); }
    /// <summary>The top edge of the panel, tucked under the lip of the hood.</summary>
    static V3 Cr(double x) { return v3(x, HoodP(6, Min(1, x / 0.748)).y - 0.0205, Zl(x) - 0.038); }
    static readonly double[] Eye = { 0.708, 0.704 };
    /// <summary>Where the panel looks at the lamps: it turns out a little. The lens lies along it; looking straight ahead, the panel cut its inner side off.</summary>
    static readonly V3 EyeN = v3(0.100, 0.030, 1);
    static V3[] BumpRow(double x, double z, double t, double y, double nx, double nz) { Func<double, double, V3> p = (h, d) => v3(x + nx * d, h, z + nz * d); return new[] { p(t, -0.095), p(t + 0.004, -0.020), p(t - 0.018, 0), p((t + y) / 2, 0.008), p(y + 0.016, 0), p(y, -0.025), p(y + 0.006, -0.095) }; }
    static void Nose(Pc r, Pc m)
    {
        V3 f = v3(0, 0, 1); Func<double[], double, double, List<V3[]>> strip = (xs, a, b) => { var l = new List<V3[]>(); foreach (double x in xs) l.Add(new[] { Fp(x, a), Fp(x, b) }); return l; }; double[] four = { 0, GIn, 0.32, GOut };
        r.Net("frontTop", "grey", strip(four, PTop, GTop), f, 1.3); r.Net("frontLow", "grey", strip(four, GLow, PLow), f, 1.3); r.Net("frontMid", "grey", strip(new[] { 0, GIn }, GTop, GLow), f, 1.3);
        r.Flat("lamps", "grey", f, 1.6, Fp(GOut, PLow), Fp(0.752, PLow), Fp(0.860, PLow), Fp(0.860, PTop), Fp(0.752, PTop), Fp(GOut, PTop), Fp(GOut, GTop), Fp(GOut, GLow));
        // the grille lies three centimetres deep in its window
        const double dp = 0.034; double[] three = { GIn, 0.32, GOut }; var G = new List<V3[]>(); foreach (double x in three) G.Add(new[] { Fp(x, GTop, dp), Fp(x, GLow, dp) }); r.Net("grille", "grille", G, f, 1.5);
        foreach (int s in new[] { 1, -1 }) { double y = s > 0 ? GTop : GLow; var E = new List<V3[]>(); foreach (double x in three) E.Add(new[] { Fp(x, y), Fp(x, y, dp) }); r.Net("rimG" + s, "dark", E, v3(0, -s, 0), 0.9); double e = s > 0 ? GOut : GIn; r.Net("rimS" + s, "dark", new List<V3[]> { new[] { Fp(e, GTop), Fp(e, GTop, dp) }, new[] { Fp(e, GLow), Fp(e, GLow, dp) } }, v3(-s, 0, 0), 0.9); }
        r.Spin("headlamp", "lamp", Fp(Eye[0], Eye[1], 0.004), EyeN * (1 / EyeN.Len), 14, true, 2.2, 0, 0.099, 0.012, 0.095, 0.006, 0.083, 0.018, 0.0001);
        // the panel folds round to the fender; over it the dark gap under the lip of the hood
        V3 f0 = S(nF[0]), f1 = S(nF[1]), f2 = S(nF[2]), f3 = S(nF[3]), f4 = S(nF[4]); r.Net("bezel", "paint", new List<V3[]> { new[] { Fp(0.860, PTop), f0 }, new[] { Fp(0.860, St), f1 }, new[] { Fp(0.860, PLow), f2 } }, v3(-1, 0, 0.8), 1.3);
        var C = new List<V3[]>(); foreach (double x in sx) if (x < 0.80) C.Add(new[] { Fp(x, PTop), Cr(x) }); r.Net("crest", "dark", C, v3(0, 1, 0.3), 0.8);
        V3 g6 = gapF[6], mid = v3(0.785, 0.840, 2.170); r.Net("brow", "paint", new List<V3[]> { new[] { g6, Fp(0.752, PTop) }, new[] { mid, Fp(0.800, PTop) }, new[] { T2(2.165), Fp(0.860, PTop) } }, v3(0, 0.2, 1), 1.2); r.Flat("browS", "paint", v3(0.5, 0.2, 1), T2(2.165), f0, Fp(0.860, PTop)); r.Flat("browIn", "dark", v3(-1, 0, 0), 0.8, g6, Fp(0.752, PTop), Cr(0.752));
        // the skirt under the bumper and the dark hollow behind it
        double[] vx = { 0, 0.32, 0.56, 0.735 }; Func<double, V3> vt = x => v3(x, 0.505, 2.166 - 0.012 * Pow(x / 0.735, 3)), vb = x => v3(x, x > 0.7 ? 0.393 : 0.364, 2.110 - 0.012 * Pow(x / 0.735, 3)); var V = new List<V3[]>(); var K = new List<V3>(); var A = new List<V3[]>(); foreach (double x in vx) { V.Add(new[] { vt(x), vb(x) }); K.Add(vt(x)); A.Add(new[] { vb(x), v3(Min(x, WallX), UnderF(Uz), Uz) }); } V.Add(new[] { f3, f4 }); K.Add(f3); A.Add(new[] { f4, v3(WallX, UnderF(Uz), Uz) });
        r.Net("skirt", "paint", V, v3(0, -0.2, 1), 1.1); r.Net("apron", "under", A, v3(0, -1, 0.2), 0.6);
        { var top = new List<V3>(); foreach (double x in sx) top.Add(Fp(x, PLow)); top.Add(f2); r.Zip("hollowF", "dark", top.ToArray(), K.ToArray(), f, 0.7); }
        // bumper: a blade that folds round the corner
        var B = new List<V3[]> { BumpRow(0, 2.296, 0.590, 0.488, 0, 1), BumpRow(0.20, 2.293, 0.591, 0.488, 0, 1), BumpRow(0.46, 2.282, 0.595, 0.487, 0.06, 1), BumpRow(0.70, 2.258, 0.603, 0.490, 0.16, 0.99), BumpRow(0.825, 2.230, 0.612, 0.497, 0.50, 0.87), BumpRow(0.884, 2.172, 0.617, 0.506, 0.95, 0.31), BumpRow(0.894, 2.092, 0.616, 0.513, 1, 0.03) };
        r.Net("bumperTop", "bumper", B.ConvertAll(b => new[] { b[0], b[1] }), v3(0, 1, 0)); r.Net("bumperF", "bumper", B.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5] }), p => v3(p.x * 0.8 - 0.2, 0, 1), 1.3); r.Net("bumperLow", "bumper", B.ConvertAll(b => new[] { b[5], b[6] }), v3(0, -1, 0), 0.7); r.Flat("bumperEnd", "bumper", v3(0, 0, -1), 1, B[6]);
    }

    // ------------------------------------------------------------------ back
    static readonly double[] bxs = { 0, 0.17, 0.41, 0.632, 0.715, 0.762 };
    /// <summary>The bright panel across the tail, from under the lid to its lower lip: height and place; its middle comes out in a blunt point.</summary>
    static readonly double[] cyz = { 0.758, -2.540, 0.745, -2.560, 0.685, -2.585, 0.612, -2.612, 0.600, -2.642, 0.560, -2.654, 0.526, -2.638, 0.518, -2.575 };
    static V3 Tp(double x, int j) { double y = cyz[j * 2], z = cyz[j * 2 + 1], v = 0.036 * (1 - x / 0.80); if (j == 0) return v3(x, y, z + 0.018 * Pow(x / 0.632, 2.6) * (x > 0.632 ? 0 : 1) + (x > 0.632 ? 0.018 : 0)); return v3(x, y, z - v + 0.012); }
    static V3 TpAt(double x, double y) { int j = 1; while (j < 3 && y < cyz[(j + 1) * 2]) j++; V3 a = Tp(x, j), b = Tp(x, Min(j + 1, 4)); return Mix(a, b, (y - a.y) / (b.y - a.y)); }
    static void Tail(Pc r, Pc m)
    {
        V3 bk = v3(0, 0, -1); V3[] e = { S(End[0]), S(End[1]), S(End[2]), S(End[3]) }; var F = new List<V3[]>(); foreach (double x in bxs) { var l = new V3[8]; for (int j = 0; j < 8; j++) l[j] = Tp(x, j); F.Add(l); }
        // the corner and the side of the panel
        Func<double, double, double, V3> c = (x, y, z) => v3(x, y, z); F.Add(new[] { c(0.790, 0.758, -2.536), c(0.798, 0.745, -2.556), c(0.806, 0.685, -2.572), c(0.812, 0.612, -2.590), c(0.820, 0.600, -2.600), c(0.822, 0.560, -2.604), c(0.816, 0.526, -2.594), c(0.800, 0.518, -2.560) });
        F.Add(new[] { e[0], c(0.817, 0.745, -2.530), c(0.829, 0.685, -2.525), c(0.832, 0.612, -2.522), c(0.836, 0.600, -2.520), c(0.835, 0.560, -2.522), c(0.826, 0.526, -2.530), e[3] });
        r.Net("band", "bumper", F.ConvertAll(k => new[] { k[1], k[2], k[3] }), p => v3(p.x > 0.815 ? 1 : 0, 0, -1), 1.5); r.Net("bandTop", "bumper", F.ConvertAll(k => new[] { k[0], k[1] }), v3(0, 1, -0.5)); r.Net("bumperR", "bumper", F.ConvertAll(k => new[] { k[3], k[4], k[5], k[6] }), p => v3(p.x > 0.822 ? 1 : 0, 0, -1), 1.3); r.Net("bumperRL", "bumper", F.ConvertAll(k => new[] { k[6], k[7] }), v3(0, -1, 0), 0.7);
        r.Flat("bandEnd", "bumper", v3(1, 0, 0.4), 1, e[0], F[7][1], F[7][2], F[7][3], F[7][4], F[7][5], F[7][6], e[3], e[2], e[1]);
        // between the corner of the lid and the panel
        r.Zip("hipEnd", "paint", new[] { gapR[6], v3(0.710, 0.778, -2.524), T2(-2.53), e[0] }, new[] { F[3][0], F[4][0], F[5][0], F[6][0], e[0] }, v3(0, 0.6, -1));
        // the lamps: a dark well in the panel with the lens in it
        { var P = new List<V3[]>(); foreach (double x in new[] { 0.424, 0.560, 0.695 }) P.Add(new[] { TpAt(x, 0.701) + v3(0, 0, -0.006), TpAt(x, 0.621) + v3(0, 0, -0.006) }); r.Net("tail", "tail", P, bk, 2.0); r.Net("tailT", "bumper", P.ConvertAll(k => new[] { k[0], k[0] + v3(0, 0.002, 0.008) }), v3(0, 1, 0), 0.7); r.Net("tailL", "bumper", P.ConvertAll(k => new[] { k[1], k[1] + v3(0, -0.002, 0.008) }), v3(0, -1, 0), 0.7); foreach (int s in new[] { 0, 2 }) r.Net("tailS" + s, "bumper", new List<V3[]> { new[] { P[s][0], P[s][0] + v3(0, 0, 0.008) }, new[] { P[s][1], P[s][1] + v3(0, 0, 0.008) } }, v3(s - 1, 0, 0), 0.7); }
        // skirt below, plate, pipes
        double[] kx = { 0, 0.17, 0.41, 0.632, 0.724 }; var V = new List<V3[]>(); var A = new List<V3[]>(); foreach (double x in kx) { V3 b = v3(x, x > 0.7 ? 0.425 : 0.416, -2.462 + 0.020 * Pow(x / 0.724, 3)); V.Add(new[] { Tp(x, 7), b }); A.Add(new[] { b, v3(Min(x, 0.555), UnderR(-2.395), -2.395) }); } V.Add(new[] { Tp(0.762, 7), S(-2.43, 0.428) }); V.Add(new[] { F[6][7], S(-2.43, 0.428) }); V.Add(new[] { e[3], S(-2.43, 0.428) }); A.Add(new[] { S(-2.43, 0.428), v3(0.555, UnderR(-2.395), -2.395) }); A.Add(new[] { S(-2.395, 0.402), v3(0.555, UnderR(-2.395), -2.395) });
        r.Net("skirtR", "paint", V, v3(0, -0.6, -1), 1.1); r.Net("panLow", "under", A, v3(0, -1, -0.4), 0.6);
        m.Box("plateR", "plate", v3(0, 0.492, -2.688), v3(0.305, 0.152, 0.014), v3(-4, 0, 0), "f", 1.7); r.Rod("exhaust", "under", 0.026, 6, 0.560, 0.330, -2.20, 0.560, 0.345, -2.520);
    }


    // ------------------------------------------------------------------ engine bay, floor
    static void Bay(Pc r, Pc m)
    {
        var B = new List<V3[]>(); foreach (double[] k in new[] { new[] { WallF, 0.716, 0.960 }, new[] { 0.95, 0.720, 0.953 }, new[] { 1.45, 0.731, 0.932 }, new[] { 1.85, 0.740, 0.902 }, new[] { Uz, 0.745, 0.877 } }) { double top = 0.768; B.Add(new[] { v3(k[1] + 0.004, k[2] - 0.032, k[0]), v3(k[1] - 0.036, k[2] - 0.044, k[0]), v3(WallX + 0.050, top, k[0]), v3(WallX - 0.006, top - 0.028, k[0]), v3(WallX - 0.006, Floor(k[0]) - 0.003, k[0]) }); }
        B.Add(new[] { Cr(0.752), v3(0.715, 0.803, 2.128), v3(WallX + 0.050, 0.768, 2.128), v3(WallX - 0.006, 0.740, 2.128), v3(WallX - 0.006, Floor(WallR) - 0.003, 2.100) });      // up to the lamps: no daylight beside the support
        r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8); { var E = new List<V3[]>(); for (int i = 0; i < 7; i++) E.Add(new[] { gapF[i], gapF[i] + v3(-0.002, i < 5 ? -0.036 : i == 5 ? -0.034 : -0.026, 0) }); r.Net("flange", "bay", E, v3(-1, 0, 0), 0.7); }
        m.Net("firewall", "bay", Wide(uW, u => { double a = At(kx, u) / 0.7150, x = At(kx, u), y = 0.989 - 0.025 * Pow(a, 2.4) - 0.038, z = 0.905 - 0.130 * a * a - 0.006; return new[] { v3(Min(x, 0.66), 0.228, WallF), v3(x, 0.840, WallF), v3(x, y - 0.012, z - 0.022), v3(x, y, z + 0.004) }; }), v3(0, 0.2, 1), 0.8);
        B = new List<V3[]>(); foreach (double x in new[] { 0, GIn, 0.32, GOut, 0.752 }) { double z = WallR - 0.020 * (x / 0.75); B.Add(new[] { v3(x, Floor(WallR) - 0.003, z), v3(x, 0.796, z), Cr(x) }); } r.Net("support", "bay", B, v3(0, 0.4, -1), 0.8);
        V3 dn = v3(0, -1, 0); B = new List<V3[]>(); foreach (double z in new[] { WallF, 1.45, Uz, 2.12 }) B.Add(new[] { v3(0, Floor(z), z), v3(WallX, Floor(z), z) }); r.Net("bayFloor", "bay", B, v3(0, 1, 0), 0.5);
        r.Flat("under1", "under", dn, 0.7, v3(0, 0.225, 0.985), v3(WallX, 0.225, 0.985), v3(0.73, 0.245, 0.985), v3(0.73, 0.245, -1.018), v3(0.555, 0.225, -1.018), v3(0, 0.225, -1.018)); r.Flat("riseF", "under", v3(0, 0, 1), 0.6, v3(WallX, 0.225, 0.985), v3(0.73, 0.245, 0.985), S(0.985, S0)); B = new List<V3[]>(); foreach (double z in new[] { 0.985, 1.45, Uz }) B.Add(new[] { v3(0, UnderF(z), z), v3(WallX, UnderF(z), z) }); r.Net("under2", "under", B, dn, 0.7); r.Flat("under3", "under", dn, 0.7, v3(0, S0, -1.018), v3(0.555, S0, -1.018), v3(0.555, UnderR(-2.395), -2.395), v3(0, UnderR(-2.395), -2.395)); r.Flat("riseR", "under", v3(0, 0, -1), 0.5, v3(0, 0.225, -1.018), v3(0.555, 0.225, -1.018), v3(0.73, 0.245, -1.018), S(-1.018, S0), v3(0.555, S0, -1.018), v3(0, S0, -1.018));
    }

    // ------------------------------------------------------------------ doors
    /// <summary>The inner side of door and rear side panel: height and half-width.</summary>
    static readonly double[] cy6 = { 0.310, 0.375, 0.590, 0.760, 0.948, Belt }, cx6 = { 0.795, 0.772, 0.764, 0.759, 0.714, 0.710 };
    static void Doors()
    {
        var f = new Pc("doorR"); var o = new List<V2>(Post(Df)); V2[] a = Post(Df), b = Post(Dr); for (int i = 4; i >= 0; i--) o.Add(b[i]); f.Face("door", "paint", o, new List<List<V2>> { Ln(a[1], b[1]), Ln(a[2], b[2]), Ln(a[3], b[3]) }, S, v3(1, 0.1, 0)).Soft = 14;
        f.Zip("beltD", "paint", new[] { T2(Df), T2(Dr) }, new[] { bF, Fr(0.640, Belt), Fr(0.560, Belt), Fr(Dr, Belt) }, v3(0.7, 1, 0));
        // the post of the small front window
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.016 : 0.020; f.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.3 * k, 0), Fr(0.310, Belt - 0.002, dv), Fr(0.288, Belt - 0.002, dv), Fr(0.218, 1.300, dv), Fr(0.240, 1.285, dv)); }
        // inside: a card with its armrest and the cranks
        var C = new List<V3[]>(); foreach (int k in new[] { 0, 1 }) { double[] z = k == 0 ? new[] { 0.600, 0.600, 0.600, 0.600, 0.625, 0.600 } : new[] { Dr, Dr, Dr, Dr, Dr, Dr }; var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = v3(cx6[j], cy6[j], z[j]); C.Add(l); } C[0][5] = InA()[0]; f.Net("card", "card", C, v3(-1, 0, 0), 1.2);
        f.Zip("cardTop", "dark", new[] { Fr(0.640, Belt), Fr(0.560, Belt), Fr(Dr, Belt) }, new[] { InA()[0], Fr(Dr, Belt, 0.050) }, v3(0, 1, 0));
        f.Box("arm", "vinyl", v3(0.728, 0.660, -0.060), v3(0.066, 0.046, 0.300), v3(0, 0, 0), "r"); f.Box("crank", "grey", v3(0.750, 0.640, 0.380), v3(0.022, 0.085, 0.020), v3(8, 0, 0), "r"); f.Box("opener", "grey", v3(0.744, 0.668, 0.155), v3(0.022, 0.034, 0.050), v3(0, 0, 0), "r");
        // the handle; the square mirror sits on the driver's door only
        f.Box("handle", "grey", v3(0.882, 0.868, -0.375), v3(0.024, 0.020, 0.150), v3(0, 0, -12), "l", 1.3); Low["doorR"] = f; Pc dl = Low["doorL"] = f.Other("doorL");
        { V3 c = v3(-0.905, 1.030, 0.395), n = v3(0.17, 0.02, -1).Unit; dl.Spin("mirror", "grey", c, n * -1, 10, true, 1.2, 0, 0.058, 0.022, 0.046, 0.036, 0.0001); dl.Spin("mirrorB", "glassy", c, n, 10, true, 1.6, 0, 0.058, 0.003, 0.052, 0.002, 0.0001); }
        dl.Rod("mirrorArm", "grey", 0.007, 4, -0.880, 0.985, 0.420, -0.822, 0.938, 0.440);
    }

    // ------------------------------------------------------------------ hood and lid of the trunk
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.020, -0.002), fold2 = a => HoodP(6, a) + v3(0, -0.022, -0.045);
        h.Net("hood", "paint", Wide(ha, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.Net("lip", "paint", Wide(ha, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.965, p.y - 0.030, p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 0.60, 1 }; h.Net("hoodIn", "hoodin", Wide(al, a => new[] { hu(0, a), hu(1, a), hu(2, a), hu(3, a), hu(4, a) }), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(4, a)), Row(ha, fold2), dn, 0.8);
        Action<Pc, V3[], V3[], V3> rim = (p, x, y, to) => p.Zip(p.Name + "Rim", "dark", x, y, to, 0.6); { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(HoodP(0, ha[i]))); for (int i = 0; i < 4; i++) t.Add(HoodP(0, ha[i])); rim(h, t.ToArray(), new[] { M(hu(0, 1)), M(hu(0, 0.60)), hu(0, 0), hu(0, 0.60), hu(0, 1) }, v3(0, 0, -1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(h, new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(1, 1)), w(hu(2, 1)), w(hu(3, 1)), w(hu(4, 1)), w(fold2(1)) }, v3(s, 0, 0)); } }
        Low["hood"] = h;
        // the lid turns down behind and ends over the bright panel
        var d = new Pc("trunk"); Func<double, V3> e1 = a => LidP(6, a) + v3(0, -0.012, 0.007), e2 = a => LidP(6, a) + v3(0, 0.006, 0.050); d.Net("trunk", "paint", Wide(ta, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = LidP(k, a); return l; }), up).Way(0); d.Net("trunkLip", "paint", Wide(ta, a => new[] { LidP(6, a), e1(a), e2(a) }), v3(0, -0.3, -1), 1.2);
        Func<int, double, V3> du = (k, a) => { V3 p = LidP(k, a); return v3(p.x * 0.965, p.y - 0.028, p.z - (k == 0 ? 0.026 : 0)); }; double[] tl = { 0, 0.69, 1 }; d.Net("trunkIn", "hoodin", Wide(tl, a => new[] { du(0, a), du(2, a), du(4, a) }), dn, 0.8).Way(0); d.Zip("trunkInB", "hoodin", Row(tl, a => du(4, a)), Row(ta, e2), dn, 0.8);
        { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(LidP(0, ta[i]))); for (int i = 0; i < 4; i++) t.Add(LidP(0, ta[i])); rim(d, t.ToArray(), new[] { M(du(0, 1)), M(du(0, 0.69)), du(0, 0), du(0, 0.69), du(0, 1) }, v3(0, 0, 1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(d, new[] { w(LidP(0, 1)), w(LidP(1, 1)), w(LidP(2, 1)), w(LidP(3, 1)), w(LidP(4, 1)), w(LidP(5, 1)), w(LidP(6, 1)), w(e1(1)) }, new[] { w(du(0, 1)), w(du(2, 1)), w(du(4, 1)), w(e2(1)) }, v3(s, 0, 0)); } } Low["trunk"] = d;

        // the trunk itself: a bowl with a flat floor, and the spare wheel
        var b = new Pc("bowl"); const double fl = 0.42; V3[] ring = { LidP(0, 0) + v3(0, 0, 0.006), LidP(0, 0.36) + v3(0, 0, 0.006), LidP(0, 0.69) + v3(0, 0, 0.006), gapR[0], gapR[1], gapR[2], gapR[3], gapR[4] }; var B = new List<V3[]>();
        for (int i = 0; i < ring.Length; i++) { V3 p = ring[i]; bool fr = i < 3; double z = fr ? p.z - 0.030 : i == 3 ? p.z - 0.010 : p.z, x = fr ? p.x * 0.90 : 0.525; B.Add(new[] { i > 2 ? p : p + v3(0, -0.034, 0.003), v3(fr ? p.x : p.x - 0.035, p.y - 0.060, fr ? p.z + 0.015 : i == 3 ? p.z + 0.012 : p.z), v3(x, 0.70, z), v3(x, fl, z) }); }
        B.Add(new[] { gapR[5], v3(0.590, 0.790, -2.450), v3(0.540, 0.70, -2.430), v3(0.525, fl, -2.400) }); B.Add(new[] { gapR[6], v3(0.590, 0.745, -2.480), v3(0.550, 0.70, -2.450), v3(0.540, fl, -2.420) }); b.Net("bowl", "bowl", B, p => v3(0.2 - p.x, 0, -2.1 - p.z), 0.7);
        B = new List<V3[]>(); foreach (double x in new[] { 0, 0.17, 0.41, 0.632 }) { bool c = x > 0.6; V3 e = c ? gapR[6] : Tp(x, 0); B.Add(new[] { e, v3(c ? 0.590 : x, 0.745, c ? -2.480 : e.z + 0.045), v3(c ? 0.550 : x, 0.70, c ? -2.450 : -2.450), v3(c ? 0.540 : x, fl, -2.420) }); } b.Net("bowlBack", "bowl", B, v3(0, 0.2, 1), 0.7); b.Flat("bowlFloor", "bowl", up, 0.6, v3(0, fl, -1.604), v3(0.194, fl, -1.623), v3(0.373, fl, -1.705), v3(0.525, fl, -1.855), v3(0.525, fl, -2.400), v3(0.540, fl, -2.420), v3(0, fl, -2.420));
        Pc y0 = Low["body"]; y0.Put(b); y0.Put(b.Other("bowlL")); V3 c0 = v3(0.12, fl, -2.09); y0.Spin("spare", "rubber", c0, up, 12, false, 0.6, 0.0, 0.27, 0.03, 0.300, 0.14, 0.300, 0.18, 0.25); y0.Spin("spareTop", "wheel", c0, up, 12, true, 0.6, 0.18, 0.25, 0.165, 0.195, 0.115, 0.185, 0.135, 0.07, 0.135, 0.0001);
    }

    // ------------------------------------------------------------------ inside
    // the dashboard's face, from the edge of the padded top to the edge below: z, y
    public static readonly double[] DashZY = { 0.455, 0.968, 0.400, 0.960, 0.384, 0.940, 0.402, 0.930, 0.417, 0.870, 0.400, 0.862, 0.397, 0.836, 0.408, 0.828, 0.432, 0.755, 0.540, 0.742 };
    static double Zface(double y) { return 0.402 + (0.930 - y) / 0.060 * 0.015; }
    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0);
        m.Net("floor", "carpet", new List<V3[]> { new[] { v3(-0.745, 0.262, -0.99), v3(0, 0.330, -0.99), v3(0.745, 0.262, -0.99) }, new[] { v3(-0.745, 0.262, 0.34), v3(0, 0.335, 0.34), v3(0.745, 0.262, 0.34) }, new[] { v3(-0.745, 0.360, 0.555), v3(0, 0.420, 0.555), v3(0.745, 0.360, 0.555) }, new[] { v3(-0.745, 0.800, 0.665), v3(0, 0.800, 0.665), v3(0.745, 0.800, 0.665) } }, up, 0.7);
        V3[] w = InA(); r.Flat("kick", "card", into, 0.8, v3(0.745, 0.446, 0.585), v3(0.7694, 0.446, 0.600), v3(0.764, 0.590, 0.600), v3(0.759, 0.760, 0.600), v3(0.714, 0.948, 0.625), w[0], v3(0.714, 0.955, 0.660), v3(0.732, 0.880, 0.660), v3(0.745, 0.800, 0.665)); r.Net("sillIn", "carpet", new List<V3[]> { new[] { v3(0.745, 0.446, 0.585), v3(0.7694, 0.446, 0.600) }, new[] { v3(0.745, 0.360, 0.555), v3(0.772, 0.375, 0.585) }, new[] { v3(0.745, 0.262, 0.340), v3(0.795, 0.310, 0.360) }, new[] { v3(0.745, 0.262, -0.97), v3(0.795, 0.310, -0.95) } }, v3(-0.4, 1, 0), 0.6);
        // dashboard: the same section from side to side, everything on it is painted
        Func<double, V3[]> sec = x => { var l = new List<V3>(); for (int i = 0; i < DashZY.Length; i += 2) l.Add(v3(x, DashZY[i + 1], DashZY[i])); return l.ToArray(); };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.712, -0.36, 0, 0.36, 0.712 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.6).Soft = 30; m.Zip("dashTop", "dash", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), v3(0, 1, 0)).Soft = 30;
        // the column with the hood over the gear indicator, and the lever of the automatic
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.040, c1 = SteerAt + ax * 0.235; m.Rod("column", "dash", 0.040, 8, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); V3 cl0 = SteerAt + ax * 0.095; m.Rod("lever", "grey", 0.0070, 4, cl0.x + 0.03, cl0.y + 0.012, cl0.z, cl0.x + 0.120, cl0.y + 0.040, cl0.z - 0.012, cl0.x + 0.190, cl0.y + 0.030, cl0.z - 0.030); m.Spin("knob", "knob", v3(cl0.x + 0.186, cl0.y + 0.0306, cl0.z - 0.029), v3(0.95, -0.13, -0.27), 6, false, 1.2, 0, 0.009, 0.010, 0.014, 0.034, 0.012, 0.040, 0.0001);
        m.Box("unit", "dash", v3(0.075, 0.712, 0.415), v3(0.400, 0.062, 0.110), v3(0, 0, 0), "f", 1.5);      // the cooler that hung under many dashboards
        // two pedals, the mirror
        m.Box("brake", "rubber", v3(-0.400, 0.400, 0.490), v3(0.110, 0.055, 0.018), v3(30, 0, 0)); m.Box("brakeArm", "dark", v3(-0.390, 0.455, 0.535), v3(0.020, 0.110, 0.014), v3(36, 0, 0), "fb"); m.Box("gas", "rubber", v3(-0.250, 0.400, 0.515), v3(0.050, 0.210, 0.014), v3(32, 0, 0));
        m.Box("mirrorIn", "dark", v3(0, 1.262, 0.275), v3(0.215, 0.052, 0.020), v3(-8, 16, 0), "", 1.3); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.268, 0.283, 0, 1.318, 0.315);
        Seats(m);
        // lining: every piece ends at the very corners of the outer sheets, so nothing shines through
        double[] cw = { 0, 0.42, 0.78, 1 }; Func<double, double, V3> cl = (u, z) => { if (u > 0.99 && z > Step) { int k = Top0; while (k < Last - 1 && w[k + 1].z > z) k++; V3 e = Mix(w[k], w[k + 1], Max(0, Min(1, (w[k].z - z) / (w[k].z - w[k + 1].z)))); return v3(e.x - 0.010, e.y - 0.012, z); } V3 p = RoofP(u, z); return v3(p.x * 0.920, p.y - 0.028 + 0.008 * u, z); }; Func<double, V3> cf = u => { V3 p = Shield(u, 1); return v3(p.x * 0.930, p.y - 0.028 + 0.004 * u, p.z - 0.045); }, cb = u => { V3 p = RoofB(u); return v3(p.x * 0.955, p.y - 0.034, p.z + 0.058 - 0.010 * u); };
        m.Net("ceiling", "cloth", Wide(cw, u => new[] { cf(u), cl(u, 0.05), cl(u, Dr), cl(u, -0.65), cl(u, Step), cb(u) }), dn, 0.6); { var a = new List<V3>(); for (int k = Top0; k <= Top1; k++) a.Add(w[k]); r.Zip("railIn", "cloth", new[] { cf(1), cl(1, 0.05), cl(1, Dr), cl(1, -0.65) }, a.ToArray(), v3(-1, -0.7, 0), 0.6); }
        { var P = new List<V3[]>(); for (int i = 0; i < 5; i++) P.Add(new[] { Shield(1, tA[i]), w[i] }); r.Net("pillarA", "vinyl", P, v3(-1, 0, -0.6), 0.7); r.Flat("pillarA2", "vinyl", v3(-1, -1, -0.3), 0.6, Shield(1, 1), w[4], cf(1)); } m.Net("header", "cloth", Wide(cw, u => new[] { cf(u), Shield(u, 1) }), v3(0, -1, -0.5), 0.6);
        r.Flat("dashEnd", "dash", v3(-1, 0.6, -0.4), 0.7, Shield(1, 0), w[0], v3(0.712, DashZY[1], DashZY[0]));
        // beside the rear seat: the panel under the pane, the wheel house, the slanted post, the shelf
        const double Zs = -0.950, Zw = -1.330, Hy = 0.690; var Q = new List<V3[]>(); foreach (double z in new[] { Dr, Zs }) { var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = v3(cx6[j], cy6[j], z); Q.Add(l); } r.Net("sidePanel", "card", Q, into, 1.1);
        double xh = 0.764 - 0.005 * (Hy - 0.590) / 0.170; V3 h0 = v3(xh, Hy, Zs), h1 = v3(0.640, Hy, -1.130), h2 = v3(0.600, Hy, Zw), j1 = v3(0.545, 0.675, -0.975), j2 = v3(0.545, 0.675, Zw), k0 = v3(cx6[4], cy6[4], Zs), k1 = v3(cx6[5], Belt, Zs), k2 = v3(0.650, 0.930, -1.140), k3 = v3(0.605, 0.908, Zw);
        r.Flat("sideR", "vinyl", v3(-1, 0, 0.3), 0.8, h0, v3(cx6[3], cy6[3], Zs), k0, k2, h1); r.Flat("sideR2", "vinyl", v3(-1, 0, 0), 0.8, h1, k2, k3, h2); r.Net("sideLow", "vinyl", new List<V3[]> { new[] { v3(cx6[0], cy6[0], Zs), v3(cx6[1], cy6[1], Zs), v3(cx6[2], cy6[2], Zs), h0 }, new[] { v3(0.545, 0.262, -0.975), v3(0.545, 0.375, -0.975), v3(0.545, 0.590, -0.975), j1 }, new[] { v3(0.545, 0.262, Zw), v3(0.545, 0.375, Zw), v3(0.545, 0.590, Zw), j2 } }, p => v3(-1, 0, 0.6), 0.7); r.Flat("sideStep", "vinyl", up, 0.7, h0, h1, h2, j2, j1);
        r.Zip("cardTopR", "dark", new[] { Fr(Dr, Belt), Fr(-1.040, Belt), Fr(-1.110, Belt) }, new[] { Fr(Dr, Belt, 0.050), k1, w[Last] }, up); r.Flat("ledge", "vinyl", v3(-0.4, 1, 0), 0.7, k0, k1, w[Last], Back(1, 0), k3, k2);
        r.Net("shelfR", "vinyl", new List<V3[]> { new[] { k3, v3(0.420, 0.903, Zw) }, new[] { Back(1, 0), Back(0.70, 0) } }, v3(0, 1, 0.3), 0.6); m.Net("shelf", "vinyl", Wide(new[] { 0, 0.35, 0.70 }, u => new[] { v3(0.420 * u / 0.70, 0.903, Zw), Back(u, 0) }), v3(0, 1, 0.3), 0.6); m.Flat("wall", "vinyl", v3(0, 0, 1), 0.4, v3(-0.66, 0.262, Zw + 0.003), v3(0.66, 0.262, Zw + 0.003), v3(0.64, 0.908, Zw + 0.003), v3(-0.64, 0.908, Zw + 0.003));
        r.Flat("pillarC", "vinyl", into, 0.7, w[Top1], w[10], w[11], w[12], w[Last], Back(1, 0), Back(1, 0.30), Back(1, 0.70), Back(1, 1), cb(1), cl(1, Step), cl(1, -0.65)); m.Zip("headerR", "cloth", Row(cw, cb), Row(uW, u => Back(u, 1)), v3(0, -1, 0.4), 0.6); m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, Zface(y) + off); V3[] fr = { at(0.215, 0.874, -0.004), at(0.650, 0.874, -0.004), at(0.650, 0.925, -0.004), at(0.215, 0.925, -0.004) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.012)); gl.Flat("glove", "wood", v3(0, 0, -1), 1.6, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dark", l, p => v3(p.x - 0.4325, p.y - 0.8995, 0), 0.7); } gl.Box("latch", "grey", at(0.4325, 0.908, -0.008), v3(0.026, 0.022, 0.012), v3(0, 0, 0), "f"); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.115, 1.288, 0.195), b = v3(0.525, 1.264, 0.135); vi.Box("visor", "cloth", (a + b) * 0.5, v3(0.420, 0.014, 0.120), v3(-4, 8.3, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }

    static void Seats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends
        Action<string, double[], double, double, double> pad = (name, zy, half, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var P = new List<V3[]> { row(-half, small), row(-half + round, 1), row(0, 1), row(half - round, 1), row(half, small) }; m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90); m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]); m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[4]);
        };
        // one bench in front, whose back is split, and one behind
        pad("seatF", new[] { -0.420, 0.31, -0.420, 0.425, -0.380, 0.475, -0.04, 0.500, 0.13, 0.508, 0.205, 0.465, 0.195, 0.37, 0.160, 0.31 }, 0.665, 0.06, 0.80); pad("backF", new[] { -0.385, 0.40, -0.330, 0.460, -0.365, 0.635, -0.425, 0.865, -0.460, 0.918, -0.512, 0.902, -0.515, 0.635, -0.500, 0.40 }, 0.665, 0.075, 0.78); m.Box("seatBase", "dark", v3(0, 0.285, -0.11), v3(1.16, 0.070, 0.46), v3(0, 0, 0), "ud", 0.6);
        pad("seatR", new[] { -1.31, 0.38, -1.30, 0.435, -0.98, 0.475, -0.82, 0.480, -0.755, 0.435, -0.775, 0.285 }, 0.535, 0.055, 0.80); pad("backR", new[] { -1.318, 0.40, -1.245, 0.46, -1.272, 0.68, -1.298, 0.862, -1.314, 0.905, -1.320, 0.890 }, 0.590, 0.055, 0.82);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a thin black ring, two spokes that rise a little and one below
        var w = new Pc("steering"); const int n = 16, k = 5; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = 0.205 + 0.0118 * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), 0.0118 * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * 0.205, p.y / c * 0.205, 0); }, 1.4);
        foreach (double deg in new[] { 24.0, 156.0, 270.0 })
        {
            double c = Cos(deg * PI / 180), s = Sin(deg * PI / 180); Func<double, double, double, V3> t = (x, y, z) => v3(x * c - y * s, x * s + y * c, z); V3 side = t(0, 1, 0), other = t(0, -1, 0);
            w.Flat("spoke", "spoke", v3(0, 0, 1), 1.4, t(0.028, 0.020, 0.014), t(0.12, 0.012, 0.008), t(0.199, 0.011, 0), t(0.199, -0.011, 0), t(0.12, -0.012, 0.008), t(0.028, -0.020, 0.014)); w.Flat("spokeB", "spoke", v3(0, 0, -1), 0.7, t(0.028, 0.020, 0), t(0.12, 0.012, -0.006), t(0.199, 0.011, -0.009), t(0.199, -0.011, -0.009), t(0.12, -0.012, -0.006), t(0.028, -0.020, 0));
            w.Net("spokeE", "spoke", new List<V3[]> { new[] { t(0.028, -0.020, 0.014), t(0.028, -0.020, 0) }, new[] { t(0.12, -0.012, 0.008), t(0.12, -0.012, -0.006) }, new[] { t(0.199, -0.011, 0), t(0.199, -0.011, -0.009) } }, other, 0.7); w.Net("spokeU", "spoke", new List<V3[]> { new[] { t(0.028, 0.020, 0.014), t(0.028, 0.020, 0) }, new[] { t(0.12, 0.012, 0.008), t(0.12, 0.012, -0.006) }, new[] { t(0.199, 0.011, 0), t(0.199, 0.011, -0.009) } }, side, 0.7);
        }
        
        w.Spin("hub", "hub", v3(0, 0, 0.004), v3(0, 0, 1), 12, true, 1.8, 0, 0.058, 0.026, 0.054, 0.032, 0.040, 0.022, 0.030, 0.022, 0.0001); w.Spin("hubB", "dash", v3(0, 0, 0.006), v3(0, 0, -1), 12, false, 0.8, 0, 0.058, 0.050, 0.042);
        V3 f = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + f * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: the slotted silver steel wheel that came with the car, with a small cap
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.9, 0.090, 0.320, 0.100, 0.262, 0.094, 0.197, 0.076, 0.182, 0.064, 0.150, 0.080, 0.112, 0.076, 0.060, 0.094, 0.050, 0.098, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.090, 0.320, 0.090, 0.320); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.7, 0.090, 0.320, 0.098, 0.240, 0.030, 0.190, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Action<string, Func<double, double, V3>, V3> wide = (n, f, to) => { var p = new Pc(n) { Glass = true, Soft = 60 }; p.Net(n, "glass", Wide(uW, u => new[] { f(u, -0.014), f(u, 0.5), f(u, 1.014) }), to); Low[n] = p; };
        wide("glass_front", (u, v) => Shield(u, v) + v3(u > 0.9 ? 0.006 : 0, -0.003, -0.003), v3(0, 0.4, 1)); wide("glass_rear", (u, v) => Back(u, v) + v3(u > 0.9 ? 0.004 : 0, -0.003, u > 0.9 ? 0.006 : 0.003), v3(0, 0.5, -1));
        // side windows: between both edges of the rail; door and rear pane meet without a post
        Func<int, V2> mid = i => q(dA[i * 2] * 0.45 + iA[i * 2] * 0.55, dA[i * 2 + 1] * 0.45 + iA[i * 2 + 1] * 0.55); Func<V2, V3> pane = p => Fr(p.x, p.y, 0.019); var o = Ln(q(0.590, 0.945)); for (int i = 0; i <= Mid; i++) o.Add(mid(i)); o.Add(q(Dr, 0.945)); var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; g.Face("glass_door", "glass", o, null, pane, v3(1, 0.4, 0));
        o = Ln(q(Dr, 0.945)); for (int i = Mid; i <= Last; i++) o.Add(mid(i)); o.Add(q(-1.060, 0.945)); var h = new Pc("glass_quarterR") { Glass = true, Soft = 60 }; h.Face("glass_quarter", "glass", o, null, pane, v3(1, 0.4, 0)); Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL"); Low["glass_quarterR"] = h; Low["glass_quarterL"] = h.Other("glass_quarterL");
        // the round lid of the filler, on the left rear fender
        var fu = new Pc("fuel"); fu.Spin("fuel", "paint", FuelAt + FuelN * 0.0085, FuelN, 14, true, 1.8, 0, FuelR, 0.0035, FuelR - 0.003, 0.0045, 0.0001); fu.Spin("fuelIn", "dark", FuelAt + FuelN * 0.0085, FuelN * -1, 14, true, 0.8, 0, FuelR, 0.0001, 0.0001); Low["fuel"] = fu;
    }

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    // the picture of the gauges, 1024 x 512: the long window on top, the clock under it (real metres)
    public const double WinX0 = -0.655, WinX1 = -0.098, WinY0 = 0.873, WinY1 = 0.927, DashDpm = 1024 / 0.560, ClockX = 0.168, ClockY = 0.899, ClockR = 0.021; public const int DashW = 1024, DashH = 256, RoundTop = 120;
    static void Loosen()
    {
        Loose["snow_hood"] = Cad.SnowOn(HoodAt, -1, (u, v) => { double k = u * 2 - 1, x = 0.690 * k, a = Abs(x) / 0.735, z0 = 0.940 - 0.110 * a * a, z1 = 2.150 - 0.012 * Pow(a, 1.5); return new V2(x, z0 + (z1 - z0) * v); }, 1.38, 1.2, 7, 6, 0.055, 3); Loose["snow_trunk"] = Cad.SnowOn(DeckAt, -1, (u, v) => { double x = (u * 2 - 1) * 0.565, a = Abs(x) / 0.605, z0 = -2.415 + 0.012 * Pow(a, 2.6), z1 = -1.625 - 0.240 * Pow(a, 2.6); return new V2(x, z0 + (z1 - z0) * v); }, 1.13, 0.80, 7, 5, 0.060, 11);
        Loose["snow_roof"] = Cad.SnowOn(RoofAt, -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.280 - 0.090 * Pow(a, 3), r = -1.000 + 0.03 * a * a, z = r + (f - r) * v, xe = z > Step ? Xe(Min(0.245, z)) : Sx + (0.545 - Sx) * (z - Step) / (-1.030 - Step); return new V2(k * (xe - 0.045), z); }, 1.12, 1.28, 6, 6, 0.065, 23);
        var gh = new Mesh3(); gh.Lathe(Fp(Eye[0], Eye[1], 0.004), EyeN * (1 / EyeN.Len), 12, Mat.Lamp, 0.0085, 0.082, 0.0205, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh; var gt = new Mesh3(); { int i = -1; foreach (double x in new[] { 0.424, 0.560, 0.695 }) foreach (double y in new[] { 0.624, 0.698 }) { int j = gt.Add(TpAt(x, y) + v3(0, 0, -0.0085), v3(0, 0, -1)); if (i < 0) i = j; } for (int k = 0; k < 2; k++) { int a = i + k * 2; gt.Tri(a, a + 1, a + 3, Mat.Red); gt.Tri(a, a + 3, a + 2, Mat.Red); } } gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        var df = new Mesh3(); { double y0 = WinY0, y1 = WinY1; V3 a = v3(WinX0, y0, Zface(y0)), b = v3(WinX1, y0, Zface(y0)), c = v3(WinX1, y1, Zface(y1)), d = v3(WinX0, y1, Zface(y1)), nn = V3.Cross(d - a, b - a).Unit; if (nn.z > 0) nn = nn * -1; int i = df.Add(a + nn * 0.0012, nn); df.Add(b + nn * 0.0012, nn); df.Add(c + nn * 0.0012, nn); df.Add(d + nn * 0.0012, nn); double u1 = (WinX1 - WinX0) * DashDpm / DashW, t0 = 1 - (WinY1 - WinY0) * DashDpm / DashH; df.U[i] = new V2(0, t0); df.U[i + 1] = new V2(u1, t0); df.U[i + 2] = new V2(u1, 1); df.U[i + 3] = new V2(0, 1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        { V3 a = v3(ClockX, ClockY, Zface(ClockY)), nn = v3(0, 0.2425, -0.9701), up = v3(0, 0.9701, 0.2425); int first = -1; const int sides = 16; double R = ClockR; for (int j = -1; j < sides; j++) { double an = 2 * PI * (j + 0.5) / sides, ox = j < 0 ? 0 : R * Cos(an), oy = j < 0 ? 0 : R * Sin(an); int i = df.Add(a + nn * 0.0014 + v3(ox, 0, 0) + v3(0, up.y * oy, -up.z * oy), nn); if (j < 0) first = i; df.U[i] = new V2((2 + (ox + R) * DashDpm) / DashW, 1 - (RoundTop + (R - oy) * DashDpm) / DashH); } for (int j = 0; j < sides; j++) df.Tri(first, first + 1 + j, first + 1 + (j + 1) % sides, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
}
