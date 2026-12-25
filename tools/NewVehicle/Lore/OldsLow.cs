using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The big four-door sedan of 1961 in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0.
/// </summary>
static class Olds
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.562, AxR = -1.562, HubY = 0.352, HubX = 0.740, St = 0.705, Df = 0.660, Db = -0.324, Dr = -1.223, WallF = 0.80, WallR = 2.17, WallX = 0.610;
    public static readonly V3 SteerAt = new V3(-0.385, 0.875, 0.315), SteerAxis = new V3(0, 0.40, -0.9165);

    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double z, double y) { return new V2(z, y); }
    static List<V2> Ln(params V2[] p) { return new List<V2>(p); }
    static double Sm(double a, double b, double x) { double t = Max(0, Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static Func<double, double> L(params double[] a) { return Cad.L(a); }
    /// <summary>Both halves of something drawn for the right half: f(u) for u from 0 (middle) to 1.</summary>
    static V3[] Row(double[] us, Func<double, V3> f) { var l = Wide(us, u => new[] { f(u) }); var o = new V3[l.Count]; for (int i = 0; i < o.Length; i++) o[i] = l[i][0]; return o; }
    static List<V3[]> Wide(double[] us, Func<double, V3[]> f) { var o = new List<V3[]>(); for (int i = us.Length - 1; i > 0; i--) o.Add(Array.ConvertAll(f(us[i]), p => v3(-p.x, p.y, p.z))); foreach (double u in us) o.Add(f(u)); return o; }

    // ------------------------------------------------------------------ the sides, measured: lines that run along the car
    /// <summary>Height of the upper crease, of the lower one, and height and width of the shoulder over them.</summary>
    public static readonly Func<double, double>
        Up = L(2.283, 0.795, 2.106, 0.815, 1.75, 0.827, 1.28, 0.830, 0.660, 0.835, -0.324, 0.831, -1.223, 0.825, -1.56, 0.819, -2.05, 0.806, -2.377, 0.793, -2.50, 0.784, -2.63, 0.765, -2.74, 0.739, -2.81, St),
        Lo = L(-0.60, 0.583, -1.223, 0.592, -2.05, 0.594, -2.377, 0.606, -2.50, 0.619, -2.63, 0.646, -2.74, 0.675, -2.81, St);
    static readonly Func<double, double>
        Ty = L(2.269, 0.852, 2.235, 0.880, 2.10, 0.912, 1.75, 0.932, 1.28, 0.945, 0.876, 0.951, 0.660, 0.966, -1.223, 0.967, -1.56, 0.948, -1.80, 0.935, -2.05, 0.919, -2.377, 0.879, -2.61, 0.848, -2.74, 0.831, -2.905, 0.768, -2.987, 0.718),
        Tx = L(0.876, 0.875, 0.660, 0.880, -1.223, 0.880, -1.56, 0.875, -2.61, 0.875, -2.74, 0.880, -2.905, 0.900, -2.987, 0.945),
        End = L(2.285, -0.062, 2.2, -0.038, 2.06, -0.015, 1.5, 0, -2.3, 0, -2.5, -0.004, -2.80, -0.012, -2.99, -0.045);
    static double SideX(double z, double y)
    {
        double up = Up(z), top = Max(Ty(z), up + 1e-4), x; double[] Y = { 0.28, 0.362, Lo(z), St, up, top }, X = { 0.872, 0.906, 0.930, 0.955, 0.945, Tx(z) }; int i = 0; while (i < 4 && y > Y[i + 1]) i++;
        double d = Y[i + 1] - Y[i]; x = d < 1e-5 ? X[i + 1] : X[i] + (X[i + 1] - X[i]) * (y - Y[i]) / d; return x + End(z) * (z > 0 ? 1 - 0.7 * Sm(up, top, y) : 1);
    }
    static V3 S(double z, double y) { return v3(SideX(z, y), y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 T2(double z) { return S(z, Ty(z)); }

    // edges shared by the doors and what lies beside them
    static V2[] Post(double z) { return new[] { q(z, 0.362), q(z, Lo(z)), q(z, St), q(z, Up(z)), q(z, Ty(z)) }; }
    static V2[] PostR() { return new[] { q(-1.104, 0.362), q(-1.140, 0.446), q(-1.172, 0.527), q(Dr, Lo(Dr)), q(Dr, St), q(Dr, Up(Dr)), q(Dr, Ty(Dr)) }; }
    static readonly double[] zF = { Df, 0.876, 1.28, 1.75, 2.10, 2.235, 2.269 }, zR = { Dr, -1.56, -1.80, -2.05, -2.377, -2.61, -2.74, -2.905 };
    static readonly V2[] arF = { q(1.912, 0.572), q(1.895, 0.604), q(1.80, 0.676), q(1.60, 0.686), q(1.38, 0.672), q(1.27, 0.606), q(1.25, 0.583), q(1.17, 0.465), q(1.09, 0.335), q(1.05, 0.285) };
    static readonly V2[] arR = { q(-1.120, 0.285), q(-1.160, 0.345), q(-1.172, 0.44), q(-1.21, 0.528), q(-1.30, 0.566), q(-1.56, 0.576), q(-1.80, 0.572), q(-1.93, 0.54), q(-2.01, 0.456), q(-2.10, 0.349) };

    // the plane of the side windows; d = how far in
    static V3 Fr(double z, double y, double d = 0) { return v3(0.843 - 0.235 * (y - 1.002) - d, y, z); }
    static V3[] Fr(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = Fr(zy[i * 2], zy[i * 2 + 1], d); return o; }
    static readonly double[] dF = { 0.572, 1.002, 0.530, 1.100, 0.460, 1.185, 0.352, 1.271, 0.245, 1.330, 0.120, 1.368, -0.100, 1.381, Db, 1.383 }, iF = { 0.470, 1.002, 0.466, 1.095, 0.392, 1.187, 0.290, 1.262, 0.205, 1.309, 0.085, 1.331, -0.100, 1.339, -0.285, 1.338 },
        dR = { Db, 1.383, -0.500, 1.383, -0.680, 1.372, -0.800, 1.350, -0.914, 1.307, -1.019, 1.202, -1.099, 1.097, -1.174, 1.002 }, iR = { -0.383, 1.345, -0.500, 1.344, -0.667, 1.336, -0.790, 1.322, -0.905, 1.280, -0.982, 1.190, -1.046, 1.100, -1.106, 1.002 };
    static readonly V3 bF = new V3(0.845, 1.000, 0.628), bR = new V3(0.845, 1.000, -1.205);      // ends of the belt line under the windows
    static readonly double[] tA = { 0, 0.27, 0.50, 0.76, 1 };      // where the pillar's corners lie along the edge of the windshield
    /// <summary>Inner side of the front door's window frame: beside the windshield it follows the glass, over the door it is 5 cm in.</summary>
    static V3[] InF() { V3[] w = Fr(dF, 0.050); for (int i = 0; i < 4; i++) w[i] = Shield(1, tA[i]) + v3(0.004, i == 0 ? -0.010 : -0.002, -0.020); return w; }

    // ------------------------------------------------------------------ glass and roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1.0 }, uR = { 0, 0.42, 0.78, 1.0 };
    static V3 Shield(double u, double t)
    {
        double a = Pow(u, 2.3); V3 b = v3(0.790 * u, 1.012 + 0.028 * (1 - u * u), 0.545 + 0.305 * (1 - a)), c = v3(0.707 * u, 1.393 + 0.052 * (1 - Pow(u, 2.6)), 0.276 + 0.134 * (1 - u * u * u)); double k = 4 * t * (1 - t); return Mix(b, c, t) + v3(0.0085 * u, 0.012 * (1 - u) - 0.002 * u, 0.022 + 0.0045 * u) * k;
    }
    static readonly Func<double, double> bx = L(0, 0, 0.35, 0.30, 0.70, 0.58, 1, 0.782), by = L(0, 1.000, 0.70, 0.999, 1, 0.996), bz = L(0, -1.650, 0.35, -1.628, 0.70, -1.520, 1, -1.242), cx = L(0, 0, 0.35, 0.25, 0.70, 0.50, 1, 0.681), cy = L(0, 1.388, 0.35, 1.386, 0.70, 1.382, 1, 1.376), cz = L(0, -1.335, 0.35, -1.332, 0.70, -1.310, 1, -1.237);
    static V3 Back(double u, double t) { double k = 4 * t * (1 - t); return Mix(v3(bx(u), by(u), bz(u)), v3(cx(u), cy(u), cz(u)), t) + v3(0.012 * u, 0.012, -0.030 * (1 - u * u) - 0.004) * k; }
    static readonly Func<double, double> Yc = L(0.41, 1.445, 0.10, 1.470, Db, 1.492, -0.80, 1.474, -1.10, 1.446, -1.357, 1.400), Ye = L(0.276, 1.393, 0.10, 1.392, Db, 1.391, -0.80, 1.383, -1.10, 1.381, -1.339, 1.379), Xe = L(0.276, 0.707, 0.10, 0.738, Db, 0.746, -0.80, 0.730, -1.10, 0.700, -1.339, 0.660), Fall = L(0, 0, 0.42, 0.10, 0.78, 0.39, 1, 1);
    static V3 RoofP(double u, double z) { return v3(u * Xe(z), Yc(z) - (Yc(z) - Ye(z)) * Fall(u), z); }
    static V3 RoofB(double u) { return v3(L(0, 0, 0.42, 0.280, 0.78, 0.515, 1, 0.660)(u), L(0, 1.400, 0.42, 1.398, 0.78, 1.389, 1, 1.379)(u), L(0, -1.357, 0.42, -1.357, 0.78, -1.350, 1, -1.339)(u)); }
    static V3[] RoofRow(double u) { return new[] { Shield(u, 1), RoofP(u, 0.10), RoofP(u, Db), RoofP(u, -0.80), RoofP(u, -1.10), RoofB(u) }; }

    // ------------------------------------------------------------------ hood and lid of the trunk: rows from side to side
    static readonly double[] hz = { 0.985, 1.36, 1.73, 2.01, 2.206, 2.285, 2.325 }, hy = { 1.023, 1.011, 0.994, 0.964, 0.920, 0.872, 0.845 }, hd = { 0.109, 0.040, 0.020, 0.0, 0.050, 0.075, 0.088 }, hg = { 0.984, 0.952, 0.942, 0.912, 0.868, 0.845, 0.822 }, hx = { 0.7245, 0.7500, 0.7500, 0.7425, 0.7365, 0.7335, 0.7325 }, ha = { 0, 0.17, 0.60, 1 };
    static V3 HoodP(int k, double a) { return v3(a * hx[k], hy[k] - (hy[k] - hg[k]) * Pow(a, 2.2) + 0.004 * (1 - Sm(0.12, 0.30, a)), hz[k] - hd[k] * Pow(a, k < 3 ? 2 : 1.3)); }
    static readonly double[] ta = { 0, 0.49, 0.82, 1 };
    static readonly double[][] tx = { new[] { 0, 0.36, 0.60, 0.721 }, new[] { 0, 0.36, 0.61, 0.729 }, new[] { 0, 0.365, 0.615, 0.7355 }, new[] { 0, 0.37, 0.62, 0.740 }, new[] { 0, 0.37, 0.62, 0.740 }, new[] { 0, 0.37, 0.62, 0.742 }, new[] { 0, 0.32, 0.60, 0.738 } },
        ty = { new[] { 1.0145, 1.0105, 1.000, 0.971 }, new[] { 0.985, 0.981, 0.972, 0.958 }, new[] { 0.969, 0.963, 0.950, 0.937 }, new[] { 0.950, 0.943, 0.929, 0.913 }, new[] { 0.914, 0.907, 0.894, 0.881 }, new[] { 0.862, 0.858, 0.850, 0.847 }, new[] { 0.770, 0.774, 0.784, 0.813 } },
        tz = { new[] { -1.745, -1.751, -1.767, -1.812 }, new[] { -1.92, -1.92, -1.92, -1.92 }, new[] { -2.13, -2.13, -2.13, -2.13 }, new[] { -2.377, -2.377, -2.377, -2.377 }, new[] { -2.60, -2.60, -2.60, -2.60 }, new[] { -2.79, -2.785, -2.765, -2.708 }, new[] { -2.965, -2.957, -2.925, -2.816 } };
    static V3 LidP(int k, double a) { int i = Array.IndexOf(ta, a); return v3(tx[k][i], ty[k][i], tz[k][i]); }
    // the same as smooth surfaces, for the snow that lies on them: (x, z) -> place
    static V3 HoodAt(V2 p) { double x = Abs(p.x), a = Min(1.1, x / 0.745), z = p.y + L(0.985, 0.109, 1.36, 0.04, 1.73, 0.02, 2.01, 0, 2.206, 0.05, 2.285, 0.075, 2.325, 0.088)(p.y) * Pow(a, p.y < 1.9 ? 2 : 1.3), y = L(0.985, 1.023, 1.36, 1.011, 1.73, 0.994, 2.01, 0.964, 2.206, 0.920, 2.285, 0.872, 2.325, 0.845)(z), g = L(0.985, 0.984, 1.36, 0.952, 1.73, 0.942, 2.01, 0.912, 2.206, 0.868, 2.285, 0.845, 2.325, 0.822)(z); return v3(p.x, y - (y - g) * Pow(a, 2.2), p.y); }
    static V3 DeckAt(V2 p) { double x = Abs(p.x), k = Min(1.1, x / 0.74), y = L(-1.745, 1.0145, -1.92, 0.985, -2.13, 0.969, -2.377, 0.950, -2.60, 0.914, -2.79, 0.862, -2.965, 0.770)(p.y), g = L(-1.745, 0.976, -1.92, 0.958, -2.13, 0.937, -2.377, 0.913, -2.60, 0.881, -2.708, 0.847, -2.816, 0.813)(p.y); return v3(p.x, y - (y - g) * Pow(k, 2.0), p.y); }
    static V3 RoofAt(V2 p) { double z = Max(-1.357, Min(0.41, p.y)), u = Min(1, Abs(p.x) / Xe(z)), y = Yc(z) - (Yc(z) - Ye(z)) * L(0, 0, 0.2, 0.02, 0.42, 0.10, 0.6, 0.21, 0.78, 0.39, 0.9, 0.65, 1, 1)(u); return v3(p.x, y, p.y); }

    // edge of the openings, right side
    static readonly V3[] gapF = { new V3(0.7285, 0.984, 0.880), new V3(0.754, 0.955, 1.28), new V3(0.754, 0.944, 1.75), new V3(0.746, 0.897, 2.10), new V3(0.738, 0.848, 2.207), new V3(0.7375, 0.836, 2.226), new V3(0.7365, 0.822, 2.240) };
    static readonly V3[] gapR = { new V3(0.752, 0.981, -1.56), new V3(0.725, 0.971, -1.808), new V3(0.739, 0.947, -2.05), new V3(0.744, 0.913, -2.377), new V3(0.744, 0.880, -2.61), new V3(0.746, 0.846, -2.715), new V3(0.742, 0.812, -2.828) };

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cabin(r, m); Nose(r, m); Tail(r, m); Bay(r, m); var l = r.Other("left"); Filler(r, l);
        var b = new Pc("body"); b.Put(r); b.Put(l); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    static List<V2> quarterO; static List<List<V2>> quarterL;
    /// <summary>Height of the panels that close the car below, in front and behind.</summary>
    static double UnderF(double z) { return 0.25 + Max(0, z - 1.55) / 0.53 * 0.15; }
    static double Floor(double z) { return UnderF(Min(z, 2.08)) + 0.012 + Max(0, z - 2.08) / 0.09 * 0.033; }
    static double UnderR(double z) { return 0.30 + (-1.12 - z) / 1.65 * 0.09; }
    static void Sides(Pc r)
    {
        var o = Ln(q(Df, 0.285)); o.AddRange(Post(Df)); for (int i = 1; i < zF.Length; i++) o.Add(q(zF[i], Ty(zF[i]))); o.AddRange(Ln(q(2.283, 0.795), q(2.281, 0.746), q(2.280, St), q(2.160, St), q(2.160, 0.610), q(2.110, 0.575))); o.AddRange(arF);
        r.Face("fenderF", "paint", o, new List<List<V2>> { Ln(q(Df, Up(Df)), q(1.28, Up(1.28)), q(2.10, Up(2.10)), q(2.283, 0.795)), Ln(q(Df, St), q(1.60, St), q(2.160, St)), Ln(q(Df, Lo(Df)), q(1.25, 0.583)) }, S, v3(1, 0.1, 0)).Soft = 14;
        o = Ln(q(-1.120, 0.285)); o.AddRange(PostR()); for (int i = 1; i < zR.Length; i++) o.Add(q(zR[i], Ty(zR[i]))); o.AddRange(Ln(q(-2.987, 0.718), q(-2.985, 0.706), q(-2.915, 0.640), q(-2.815, 0.560), q(-2.840, 0.512), q(-2.910, 0.376), q(-2.70, 0.359), q(-2.377, 0.349))); for (int i = arR.Length - 1; i > 0; i--) o.Add(arR[i]);
        List<V2> u = Ln(q(Dr, Up(Dr))), w = Ln(q(Dr, Lo(Dr))); foreach (double z in new[] { -1.80, -2.377, -2.61, -2.74, -2.81 }) { u.Add(q(z, Up(z))); w.Add(q(z, Lo(z))); } quarterO = o; quarterL = new List<List<V2>> { u, w, Ln(q(Dr, St), q(-1.80, St), q(-2.81, St)), Ln(q(-2.81, St), q(-2.987, 0.718)) };
        r.Face("quarter", "paint", o, quarterL, S, v3(1, 0.1, 0)).Soft = 14;
        r.Net("sill", "paint", new List<V3[]> { new[] { S(Df, 0.362), S(Df, 0.285) }, new[] { S(Db, 0.362), S(Db, 0.285) }, new[] { S(-1.104, 0.362), S(-1.120, 0.285) } }, v3(1, 0, 0));
        // tops of both, from the shoulder to the gap of the lid
        var T = new List<V3[]> { new[] { T2(Df), bF, Shield(1, 0) }, new[] { T2(0.876), v3(0.828, 0.973, 0.876), gapF[0] }, new[] { T2(1.28), v3(0.820, 0.964, 1.28), gapF[1] }, new[] { T2(1.75), v3(0.820, 0.951, 1.75), gapF[2] }, new[] { T2(2.10), v3(0.820, 0.930, 2.10), gapF[3] }, new[] { T2(2.235), v3(0.820, 0.898, 2.222), gapF[4] }, new[] { T2(2.269), v3(0.820, 0.862, 2.258), gapF[5] }, new[] { S(2.283, 0.795), v3(0.820, 0.815, 2.275), gapF[6] } };
        r.Net("fendTop", "paint", T, v3(0.2, 1, 0));
        T = new List<V3[]> { new[] { T2(Dr), bR, Back(1, 0) }, new[] { T2(-1.56), v3(0.820, 0.967, -1.56), gapR[0] }, new[] { T2(-1.80), v3(0.820, 0.955, -1.80), gapR[1] }, new[] { T2(-2.05), v3(0.820, 0.938, -2.05), gapR[2] }, new[] { T2(-2.377), v3(0.820, 0.898, -2.377), gapR[3] }, new[] { T2(-2.61), v3(0.820, 0.867, -2.61), gapR[4] }, new[] { T2(-2.74), v3(0.815, 0.849, -2.735), gapR[5] }, new[] { T2(-2.905), v3(0.793, 0.803, -2.866), gapR[6] } };
        r.Net("hipTop", "paint", T, v3(0.2, 1, 0)); r.Flat("beltF", "paint", v3(0.5, 1, 0.3), bF, Fr(0.572, 1.002), Shield(1, 0)); r.Flat("beltR", "paint", v3(0.5, 1, -0.3), bR, Fr(-1.174, 1.002), Back(1, 0));
        // wheel houses
        foreach (var a in new[] { arF, arR })
        {
            double xi = a == arF ? WallX : 0.60, c = a == arF ? AxF : AxR; var H = new List<V3[]>(); var low = new List<V3>(); foreach (V2 p in a) { V3 e = S(p), i = v3(xi, e.y > 0.36 ? e.y + 0.03 : a == arF ? UnderF(e.z) : UnderR(e.z), e.z); H.Add(new[] { e, i }); low.Add(i); }
            r.Net("house", "under", H, p => v3(0, 0.3 - p.y, c - p.z), 0.8); if (a == arF) { low.Add(v3(xi, UnderF(1.55), 1.55)); low.Add(v3(xi, UnderF(1.98), 1.98)); low.Add(v3(xi, 0.60, 1.93)); } r.Flat("houseIn", "under", v3(1, 0, 0), 0.7, low.ToArray());
        }
        // what closes the body below
        r.Net("sillLow", "under", new List<V3[]> { new[] { S(1.05, 0.285), v3(0.79, 0.265, 1.05) }, new[] { S(Df, 0.285), v3(0.79, 0.265, Df) }, new[] { S(-1.120, 0.285), v3(0.79, 0.265, -1.120) } }, v3(0, -1, 0), 0.6);
        r.Net("lowR", "under", new List<V3[]> { new[] { S(-2.10, 0.349), v3(0.60, UnderR(-2.10), -2.10) }, new[] { S(-2.377, 0.349), v3(0.60, UnderR(-2.377), -2.377) }, new[] { S(-2.70, 0.359), v3(0.60, UnderR(-2.70), -2.70) } }, v3(0, -1, 0), 0.6);
    }

    /// <summary>The filler: in the left rear fender there is a hole behind a small lid.</summary>
    static readonly double[] fz = { -1.835, -2.005 }, fy = { 0.826, 0.916 };
    static void Filler(Pc r, Pc l)
    {
        V2 a = q(fz[0], fy[0]), b = q(fz[1], fy[0]), c = q(fz[1], fy[1]), d = q(fz[0], fy[1]); var t = new Pc("t"); var li = new List<List<V2>>(quarterL) { Ln(a, b, c, d, a) }; Sh s = t.Face("quarter", "paint", quarterO, li, S, v3(1, 0.1, 0)); s.Soft = 14; s.Of = r["quarter"];
        for (int i = s.Count - 1; i >= 0; i--) { V3 m = s.Mid(i); if (m.z < fz[0] && m.z > fz[1] && m.y > fy[0] && m.y < fy[1]) s.T.RemoveRange(i * 3, 3); }
        V3 dn = v3(-0.075, 0.006, 0); V3[] e = { S(a), S(b), S(c), S(d) }, g = Array.ConvertAll(e, p => p + dn); V3 mid = (e[0] + e[2]) * 0.5; for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; V3 w = mid - (e[i] + e[j]) * 0.5; t.Flat("hole" + i, "dark", v3(0, w.y, w.z), 0.8, e[i], e[j], g[j], g[i]); } t.Flat("holeIn", "dark", v3(1, 0, 0), 0.8, g);
        t.Spin("cap", "cap", (g[0] + g[2]) * 0.5, v3(1, 0.1, 0), 10, true, 2.0, 0, 0.032, 0.026, 0.030, 0.030, 0.0001); Pc o = t.Other("left"); foreach (Sh k in o.S) if (k.Name != "quarter") k.Of = null; l.S.RemoveAll(k => k.Name == "quarter"); l.Put(o);
    }

    // ------------------------------------------------------------------ cabin
    static readonly double[] kx = { 0, 0.27, 0.52, 0.7285 };      // hood's edge at the cowl
    static double At(double[] a, double u) { for (int i = 0; i < uW.Length; i++) if (Abs(uW[i] - u) < 1e-9) return a[i]; throw new Exception("station " + u); }
    static void Cabin(Pc r, Pc m)
    {
        m.Net("roof", "roof", Wide(uR, RoofRow), v3(0, 1, 0)).Way(90); V3[] e = RoofRow(1), d1 = Fr(dF), d2 = Fr(dR);
        r.Zip("rail", "trim", new[] { e[0], e[1], e[2], e[3] }, new[] { d1[4], d1[5], d1[6], d1[7], d2[1], d2[2], d2[3] }, v3(1, 0.7, 0));
        { var P = new List<V3[]>(); for (int i = 0; i < 5; i++) P.Add(new[] { Shield(1, tA[i]), d1[i] }); r.Net("pillarF", "roof", P, v3(1, 0.4, 0.6)); }
        r.Flat("pillarR", "roof", v3(1, 0.4, 0), e[3], e[4], e[5], Back(1, 1), Back(1, 0.5), Back(1, 0), d2[7], d2[6], d2[5], d2[4], d2[3]);
        m.Zip("overhang", "dark", Row(uR, RoofB), Row(uW, u => Back(u, 1)), v3(0, -1, -0.3), 0.6);
        // from the rear glass to the lid of the trunk
        m.Net("deckFixed", "paint", Wide(uW, u => { double x = At(new[] { 0, 0.36, 0.60, 0.725 }, u); V3 b = Back(u, 0), c = u > 0.9 ? gapR[1] : v3(x, At(new[] { 1.0145, 1.0105, 1.000, 0 }, u), At(new[] { -1.740, -1.746, -1.762, 0 }, u)), k = u > 0.9 ? gapR[0] : Mix(b, c, 0.5) + v3(0, 0.002, 0); return new[] { b, k, c, c + v3(0, -0.035, -0.003) }; }), v3(0, 1, -0.2));
        // from the hood to the windshield; the vents are painted
        m.Net("cowl", "paint", Wide(uW, u => { double x = At(kx, u), a = x / 0.7245; V3 g = Shield(u, 0), c = u > 0.9 ? gapF[0] : v3(x, HoodP(0, 0).y - 0.039 * Pow(a, 2.2) - (u > 0 ? 0.002 : 0), 0.985 - 0.109 * a * a - 0.006); return new[] { g, c, c + v3(0, -0.035, 0.002) }; }), v3(0, 1, 0.4), 1.3);
        foreach (double x in new[] { -0.62, 0.08 }) { V3 a = Shield(Abs(x) / 0.79, 0.045) + v3(0, 0.010, 0.010), b = Shield(Abs(x + 0.46) / 0.79, 0.045) + v3(0, 0.010, 0.010); a.x = x; b.x = x + 0.46; V3 k = Shield(Abs(x + 0.23) / 0.79, 0.045) + v3(0, 0.010, 0.010); k.x = x + 0.23; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, k.x, k.y, k.z, b.x, b.y, b.z); }
        m.Rod("antenna", "grey", 0.0045, 3, 0.815, 0.965, 0.748, 0.800, 1.52, 0.700);
    }

    // ------------------------------------------------------------------ front
    static double Vee(double x) { return 0.093 * Pow(Abs(x) / 0.733, 1.3); }
    static void Nose(Pc r, Pc m)
    {
        const double zl = 2.205, xm = 0.465, xo = 0.867; double[] xs = { 0, 0.16, 0.32, xm }; var G = new List<V3[]>(); foreach (double x in xs) { double o = -Vee(x); G.Add(new[] { v3(x, 0.838, 2.262 + o), v3(x, 0.718, 2.235 + o), v3(x, 0.716, 2.195 + o), v3(x, 0.655, 2.195 + o) }); } r.Net("grille", "grille", G, v3(0, 0, 1), 1.4);
        // the silver shelf under it, along the whole mouth
        var back = new List<V3>(); foreach (double x in xs) back.Add(v3(x, 0.655, 2.195 - Vee(x))); back.AddRange(new[] { v3(xm, 0.640, zl + 0.008), v3(0.62, 0.628, zl + 0.004), v3(0.80, 0.630, zl), v3(xo, 0.690, zl) });
        double zi = 2.195 - Vee(xm); r.Flat("mouthEnd", "grey", v3(-1, 0, 0), v3(xm, 0.838, zi), v3(xm, 0.655, zi), v3(xm, 0.640, zl + 0.008), v3(xm, 0.838, zl + 0.008)); r.Flat("lamps", "grey", v3(0, 0, 1), 1.6, v3(xm, 0.625, zl + 0.008), v3(xo, 0.625, zl), v3(xo, 0.800, zl), v3(0.82, 0.822, zl), v3(xm, 0.830, zl + 0.008));
        Sh first = null; foreach (double[] c in new[] { new[] { 0.550, 0.707 }, new[] { 0.756, 0.711 } }) { Sh d = r.Spin("headlamp", "lamp", v3(c[0], c[1], zl), v3(0, 0, 1), 12, true, 2.2, 0, 0.088, 0.022, 0.082, 0.014, 0.071, 0.026, 0.0001); if (first == null) first = d; else d.Of = first; }
        // the fender's nose folds back to the lamps
        r.Net("brow", "paint", new List<V3[]> { new[] { gapF[6], v3(0.7365, 0.812, zl) }, new[] { v3(0.820, 0.815, 2.275), v3(0.820, 0.808, zl) }, new[] { S(2.283, 0.795), v3(xo, 0.790, zl) }, new[] { S(2.281, 0.746), v3(xo, 0.746, zl) }, new[] { S(2.280, St), v3(xo, 0.690, zl) } }, v3(-0.4, -0.6, 0.5), 0.8);
        // bumper: from the middle round the corner to the wheel
        var B = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0.0, 0.0 }, new[] { 0.30, -0.008 }, new[] { 0.58, -0.032 } }) { double x = k[0], o = k[1]; B.Add(new[] { v3(x, 0.600, 2.290 + o), v3(x, 0.597, 2.352 + o), v3(x, 0.562, 2.367 + o), v3(x, 0.528, 2.350 + o), v3(x, 0.519, 2.322 + o), v3(x, 0.447, 2.300 + o), v3(x, 0.440, 2.20 + o) }); }
        B.Add(new[] { v3(0.755, 0.614, 2.225), v3(0.755, 0.608, 2.296), v3(0.757, 0.573, 2.311), v3(0.757, 0.538, 2.297), v3(0.755, 0.526, 2.272), v3(0.750, 0.442, 2.250), v3(0.740, 0.434, 2.16) }); B.Add(new[] { v3(0.850, 0.668, 2.225), v3(0.862, 0.660, 2.289), v3(0.872, 0.603, 2.299), v3(0.868, 0.548, 2.281), v3(0.862, 0.530, 2.262), v3(0.845, 0.440, 2.205), v3(0.80, 0.430, 2.13) });
        B.Add(new[] { v3(0.880, 0.720, 2.262), v3(0.900, 0.722, 2.290), v3(0.918, 0.638, 2.298), v3(0.918, 0.565, 2.272), v3(0.915, 0.520, 2.237), v3(0.905, 0.425, 2.140), v3(0.86, 0.415, 2.10) }); B.Add(new[] { v3(0.905, 0.720, 2.147), v3(0.931, 0.722, 2.147), v3(0.943, 0.670, 2.147), v3(0.946, 0.620, 2.147), v3(0.943, 0.540, 2.140), v3(0.930, 0.380, 2.080), v3(0.88, 0.372, 2.07) }); B.Add(new[] { v3(0.912, 0.592, 2.103), v3(0.938, 0.590, 2.103), v3(0.940, 0.587, 2.00), v3(0.938, 0.583, 1.918), v3(0.935, 0.480, 1.945), v3(0.925, 0.376, 1.972), v3(0.88, 0.370, 1.98) });
        r.Zip("shelf", "grey", back.ToArray(), new[] { B[0][1], B[1][1], B[2][1], B[3][1], B[4][1], B[5][1] }, v3(0, 1, 0.6), 1.2); r.Net("bumperTop", "bumper", new List<V3[]> { new[] { B[5][0], B[5][1] }, new[] { B[6][0], B[6][1] }, new[] { B[7][0], B[7][1] } }, v3(0, 1, 0)); r.Net("bumperF", "bumper", B.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5], b[6] }), p => v3(p.x * 0.4, 0, 1), 1.3); { var A = new List<V3[]>(); foreach (var b in B) { V3 k = b[6]; A.Add(new[] { k, v3(Min(k.x, WallX), UnderF(Min(k.z, 2.08)), Min(k.z, 2.08)) }); } r.Net("apron", "under", A, v3(0, -1, 0.2), 0.6); r.Flat("bumperEnd", "bumper", v3(0, 1, 0), B[7][0], B[7][1], B[7][2], B[7][3], v3(0.912, 0.584, 1.918)); r.Flat("houseF", "under", v3(0, 0.2, -1), 0.6, S(1.912, 0.572), B[7][3], B[7][4], B[7][5], B[7][6], v3(WallX, UnderF(1.98), 1.98), v3(WallX, 0.60, 1.93)); }
        m.Box("plateF", "plate", v3(0, 0.443, 2.318), v3(0.300, 0.124, 0.030), v3(0, 0, 0), "u", 1.7);
    }

    // ------------------------------------------------------------------ back
    static void Tail(Pc r, Pc m)
    {
        V3 lc = v3(0.733, 0.725, -2.862), tip = S(-2.987, 0.718); V3[] O = { gapR[6], v3(0.793, 0.803, -2.866), T2(-2.905), tip, v3(0.885, 0.655, -2.955), v3(0.80, 0.628, -2.93), v3(0.733, 0.625, -2.925), v3(0.66, 0.626, -2.922), v3(0.617, 0.627, -2.920), v3(0.617, 0.725, -2.920), v3(0.617, 0.783, -2.922), v3(0.672, 0.797, -2.875) };
        var F = new List<V3[]>(); for (int i = 0; i <= 12; i++) { double a = (105 - 30 * i) * PI / 180; F.Add(new[] { lc + v3(0.082 * Cos(a), 0.082 * Sin(a), 0), O[i % 12] }); } r.Net("tunnel", "paint", F, p => v3(lc.x - p.x, lc.y - p.y, -0.4));
        r.Spin("tail", "tail", lc, v3(0, 0, -1), 12, true, 2.2, 0, 0.082, 0.014, 0.076, 0.010, 0.060, 0.030, 0.030, 0.034, 0.0001);
        F = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0, 0.766, -2.950 }, new[] { 0.32, 0.770, -2.943 }, new[] { 0.617, 0.783, -2.922 } }) F.Add(new[] { v3(k[0], k[1], k[2]), v3(k[0], 0.725, k[0] > 0.6 ? -2.920 : k[2]), v3(k[0], 0.627, k[0] > 0.6 ? -2.920 : k[2] + 0.004) }); r.Net("band", "trunkface", F, v3(0, 0, -1), 1.3);
        // bumper: a bar whose ends rise to the fins
        V3[] P = { v3(0.905, 0.712, -2.986), v3(0.934, 0.562, -2.800), v3(0.937, 0.514, -2.827), v3(0.926, 0.372, -2.900), v3(0.922, 0.398, -3.003), v3(0.925, 0.481, -2.991), v3(0.920, 0.569, -2.924), v3(0.909, 0.668, -2.977) };
        F = new List<V3[]> { new[] { v3(0, 0.634, -2.925), v3(0, 0.632, -2.988), v3(0, 0.600, -3.006), v3(0, 0.560, -2.993), v3(0, 0.553, -2.90) }, new[] { v3(0.35, 0.633, -2.92), v3(0.35, 0.631, -2.976), v3(0.35, 0.599, -2.994), v3(0.35, 0.560, -2.981), v3(0.35, 0.553, -2.90) }, new[] { v3(0.62, 0.630, -2.915), v3(0.62, 0.629, -2.962), v3(0.62, 0.598, -2.980), v3(0.62, 0.562, -2.969), v3(0.62, 0.553, -2.89) },
            new[] { v3(0.76, 0.630, -2.918), v3(0.76, 0.634, -2.977), v3(0.76, 0.604, -2.990), v3(0.76, 0.573, -2.977), v3(0.76, 0.560, -2.90) }, new[] { v3(0.855, 0.648, -2.935), v3(0.858, 0.664, -2.987), v3(0.862, 0.640, -2.996), v3(0.862, 0.600, -2.980), v3(0.850, 0.585, -2.90) }, new[] { v3(0.888, 0.690, -2.965), P[0], v3(0.911, 0.690, -2.984), P[7], P[6] } }; r.Net("bumperR", "bumper", F, p => v3(p.x * 0.3, 0, -1), 1.3);
        r.Flat("finSide", "bumper", v3(1, 0, 0), 1.3, P); F = new List<V3[]> { new[] { P[6], v3(0.850, 0.585, -2.90), v3(0.76, 0.560, -2.90) }, new[] { P[5], v3(0.84, 0.466, -2.966), v3(0.82, 0.460, -2.88) }, new[] { P[4], v3(0.885, 0.380, -2.990), v3(0.875, 0.372, -2.91) } }; r.Net("fin", "bumper", F, v3(-0.4, 0, -1), 1.2); r.Net("finFront", "bumper", new List<V3[]> { new[] { P[0], S(-2.985, 0.706) }, new[] { P[1], S(-2.815, 0.560) }, new[] { P[2], S(-2.840, 0.512) }, new[] { P[3], S(-2.910, 0.376) } }, v3(0, 0.5, 1)); r.Flat("finCap", "bumper", v3(0, -1, 0), P[4], P[3], v3(0.875, 0.372, -2.91), v3(0.885, 0.380, -2.990));
        // painted pan with the reverse lamps, the plate between two bars
        F = new List<V3[]>(); foreach (double x in new[] { 0, 0.42, 0.88 }) F.Add(new[] { v3(x, 0.562, -2.897), v3(x, 0.405, -2.852) }); r.Net("pan", "paint", F, v3(0, -0.2, -1), 1.3); r.Flat("panLow", "under", v3(0, -1, 0), 0.6, v3(0, 0.405, -2.852), v3(0.42, 0.405, -2.852), v3(0.88, 0.405, -2.852), S(-2.910, 0.376), S(-2.70, 0.359), v3(0.60, UnderR(-2.70), -2.70), v3(0.60, 0.390, -2.77), v3(0, 0.390, -2.77)); m.Box("plateR", "plate", v3(0, 0.468, -2.892), v3(0.308, 0.152, 0.022), v3(-13, 0, 0), "f", 1.7); r.Box("plateBar", "bumper", v3(0.200, 0.478, -2.893), v3(0.024, 0.158, 0.034), v3(-13, 0, 0), "f", 1.2);
    }

    // ------------------------------------------------------------------ engine bay, floor
    static void Bay(Pc r, Pc m)
    {
        var B = new List<V3[]>(); foreach (double[] k in new[] { new[] { WallF, 0.722, 0.990 }, new[] { 1.05, 0.740, 0.971 }, new[] { 1.55, 0.754, 0.948 }, new[] { 2.08, 0.746, 0.899 }, new[] { WallR, 0.740, 0.865 } }) { double top = 0.770; B.Add(new[] { v3(k[1] + 0.006, k[2] - 0.030, k[0]), v3(k[1] - 0.034, k[2] - 0.040, k[0]), v3(WallX + 0.050, top, k[0]), v3(WallX - 0.006, top - 0.028, k[0]), v3(WallX - 0.006, Floor(k[0]) - 0.003, k[0]) }); }
        B.Add(new[] { v3(0.744, 0.8375, 2.2125), v3(0.704, 0.8275, 2.2125), v3(WallX + 0.050, 0.770, 2.2045), v3(WallX - 0.006, 0.742, 2.2045), v3(WallX - 0.006, Floor(WallR) - 0.003, 2.2045) });      // up to the lamps: no daylight beside the support
        r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8); { var E = new List<V3[]>(); for (int i = 0; i < 7; i++) E.Add(new[] { gapF[i], gapF[i] + v3(-0.002, i < 4 ? -0.034 : i == 4 ? -0.036 : i == 5 ? -0.0195 : -0.001, 0) }); r.Net("flange", "bay", E, v3(-1, 0, 0), 0.7); }
        m.Net("firewall", "bay", Wide(uW, u => { double x = At(kx, u) * 1.02, a = At(kx, u) / 0.7245, y = 1.023 - 0.039 * Pow(a, 2.2) - 0.030, z = 0.985 - 0.109 * a * a - 0.006; return new[] { v3(Min(x, 0.70), 0.255, WallF), v3(x, 0.900, WallF), v3(x, y - 0.012, z - 0.022), v3(x, y, z + 0.004) }; }), v3(0, 0.2, 1), 0.8);
        B = new List<V3[]>(); foreach (double x in new[] { 0, 0.16, 0.32, 0.4649, 0.4651, 0.7365 }) { bool g = x < 0.465; double y = g ? 0.838 : 0.822; B.Add(new[] { v3(x, Floor(WallR) - 0.003, WallR - 0.07 * (x / 0.75)), v3(x, y, WallR - 0.07 * (x / 0.75)), v3(x, y, g ? 2.262 - Vee(x) : 2.212) }); } r.Net("support", "bay", B, v3(0, 0.4, -1), 0.8);
        V3 dn = v3(0, -1, 0); B = new List<V3[]>(); foreach (double z in new[] { WallF, 1.55, 2.08, WallR }) B.Add(new[] { v3(0, Floor(z), z), v3(WallX, Floor(z), z) }); r.Net("bayFloor", "bay", B, v3(0, 1, 0), 0.5);
        r.Flat("under1", "under", dn, 0.7, v3(0, 0.25, 1.05), v3(WallX, 0.25, 1.05), v3(0.79, 0.265, 1.05), v3(0.79, 0.265, -1.12), v3(0.60, 0.25, -1.12), v3(0, 0.25, -1.12)); r.Flat("riseF", "under", v3(0, 0, 1), 0.6, v3(WallX, 0.25, 1.05), v3(0.79, 0.265, 1.05), S(1.05, 0.285)); B = new List<V3[]>(); foreach (double z in new[] { 1.05, 1.55, 2.08 }) B.Add(new[] { v3(0, UnderF(z), z), v3(WallX, UnderF(z), z) }); r.Net("under2", "under", B, dn, 0.7); r.Flat("under3", "under", dn, 0.7, v3(0, 0.30, -1.12), v3(0.60, 0.30, -1.12), v3(0.60, 0.390, -2.77), v3(0, 0.390, -2.77)); r.Flat("riseR", "under", v3(0, 0, -1), 0.5, v3(0, 0.25, -1.12), v3(0.60, 0.25, -1.12), v3(0.79, 0.265, -1.12), S(-1.120, 0.285), v3(0.60, 0.30, -1.12), v3(0, 0.30, -1.12));
    }

    // ------------------------------------------------------------------ doors
    static void Doors()
    {
        // outside: the skin, the belt, the frame of the window
        var f = new Pc("doorR"); var o = new List<V2>(Post(Df)); V2[] b = Post(Db), e = PostR(); for (int i = 4; i >= 0; i--) o.Add(b[i]); V2[] a = Post(Df); f.Face("doorF", "paint", o, new List<List<V2>> { Ln(a[1], b[1]), Ln(a[2], b[2]), Ln(a[3], b[3]) }, S, v3(1, 0.1, 0)).Soft = 14;
        f.Zip("beltDF", "paint", new[] { T2(Df), T2(Db) }, new[] { bF, Fr(0.572, 1.002), Fr(0.470, 1.002), Fr(-0.285, 1.002), Fr(Db, 1.002) }, v3(0.7, 1, 0));
        var g = new Pc("doorBR"); o = new List<V2>(b); for (int i = e.Length - 1; i >= 0; i--) o.Add(e[i]); g.Face("doorB", "paint", o, new List<List<V2>> { Ln(b[1], e[3]), Ln(b[2], e[4]), Ln(b[3], e[5]) }, S, v3(1, 0.1, 0)).Soft = 14;
        g.Zip("beltDB", "paint", new[] { T2(Db), T2(Dr) }, new[] { Fr(Db, 1.002), Fr(-0.383, 1.002), Fr(-1.106, 1.002), Fr(-1.174, 1.002), bR }, v3(0.7, 1, 0));
        Action<Pc, double[], double[], bool> frame = (p, da, ia, front) =>
        {
            Func<double, double, List<V3[]>> rows = (dq, iq) => { V3[] u = dq > 0 && front ? InF() : Fr(da, dq), w = Fr(ia, iq); var R = new List<V3[]>(); for (int i = 0; i < u.Length; i++) R.Add(new[] { u[i], w[i] }); V3[] foot = { Fr(Db, 1.002, dq), Fr(front ? -0.285 : -0.383, 1.002, iq) }; if (front) R.Add(foot); else R.Insert(0, foot); return R; };
            p.Net("frame", "trim", rows(0, 0.014), v3(1, 0.3, 0)); p.Net("frameIn", "vinyl", rows(0.050, 0.014), v3(-1, -0.3, 0), 0.7);
        }; frame(f, dF, iF, true); frame(g, dR, iR, false);
        // the post of the small front window
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.016 : 0.020; f.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.3 * k, 0), Fr(0.297, 1.000, dv), Fr(0.277, 1.000, dv), Fr(0.238, 1.300, dv), Fr(0.258, 1.288, dv)); }
        // inside: a card with its armrest and the crank
        Action<Pc, string, double[], double[]> card = (p, n, z0, z1) => { double[] ys = { 0.335, 0.400, 0.620, 0.800, 0.985, 1.002 }, xs = { 0.838, 0.812, 0.800, 0.795, 0.792, 0.793 }; var C = new List<V3[]>(); foreach (int k in new[] { 0, 1 }) { var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = v3(xs[j], ys[j], k == 0 ? z0[j] : z1[j]); C.Add(l); } if (n == "cardF") C[0][5] = InF()[0]; else C[1][5] = Fr(-1.106, 1.002, 0.050); p.Net(n, "card", C, v3(-1, 0, 0), 1.2); if (n == "cardF") p.Zip(n + "Top", "dark", new[] { Fr(0.572, 1.002), Fr(0.470, 1.002), Fr(-0.285, 1.002), Fr(Db, 1.002) }, new[] { InF()[0], Fr(Db, 1.002, 0.050) }, v3(0, 1, 0)); else p.Zip(n + "Top", "dark", new[] { Fr(Db, 1.002), Fr(-0.383, 1.002), Fr(-1.106, 1.002), Fr(-1.174, 1.002) }, new[] { Fr(Db, 1.002, 0.050), Fr(-1.106, 1.002, 0.050), Fr(-1.174, 1.002, 0.050) }, v3(0, 1, 0)); };
        card(f, "cardF", new[] { 0.655, 0.655, 0.655, 0.655, 0.610, 0.525 }, new[] { Db, Db, Db, Db, Db, Db }); card(g, "cardB", new[] { Db, Db, Db, Db, Db, Db }, new[] { -1.06, -1.08, -1.106, -1.106, -1.106, -1.106 });
        f.Box("armF", "vinyl", v3(0.762, 0.668, -0.075), v3(0.070, 0.036, 0.34), v3(0, 0, 0), "r"); g.Box("armB", "vinyl", v3(0.762, 0.668, -0.79), v3(0.070, 0.036, 0.26), v3(0, 0, 0), "r"); f.Box("crankF", "grey", v3(0.780, 0.690, 0.395), v3(0.022, 0.085, 0.022), v3(24, 0, 0), "r"); g.Box("crankB", "grey", v3(0.780, 0.690, -0.50), v3(0.022, 0.085, 0.022), v3(24, 0, 0), "r");
        // handles; the round mirror sits on the driver's door only
        f.Box("handleF", "grey", v3(0.938, 0.884, -0.175), v3(0.030, 0.020, 0.155), v3(0, 0, -26), "l", 1.3); g.Box("handleB", "grey", v3(0.940, 0.880, -1.080), v3(0.030, 0.020, 0.155), v3(0, 0, -26), "l", 1.3); Low["doorR"] = f; Low["doorBR"] = g; Low["doorL"] = f.Other("doorL"); Low["doorBL"] = g.Other("doorBL");
        Pc dl = Low["doorL"]; dl.Spin("mirror", "grey", v3(-0.985, 1.045, 0.325), v3(0.10, 0, 1), 10, true, 1.2, -0.004, 0.066, 0.012, 0.060, 0.026, 0.0001); dl.Spin("mirrorB", "glassy", v3(-0.985, 1.045, 0.321), v3(-0.10, 0, -1), 10, true, 1.6, 0, 0.066, 0.001, 0.0001); dl.Rod("mirrorArm", "grey", 0.008, 4, -0.985, 1.000, 0.330, -0.905, 0.945, 0.350);
    }

    // ------------------------------------------------------------------ hood and lid of the trunk
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.013, -0.004), fold2 = a => HoodP(6, a) + v3(0, -0.016, -0.060);
        h.Net("hood", "paint", Wide(ha, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.Net("lip", "grey", Wide(ha, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.965, p.y - 0.032, p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 0.60, 1 }; h.Net("hoodIn", "hoodin", Wide(al, a => new[] { hu(0, a), hu(1, a), hu(2, a), hu(3, a), hu(4, a) }), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(4, a)), Row(ha, fold2), dn, 0.8);
        Action<Pc, V3[], V3[], V3> rim = (p, x, y, to) => p.Zip(p.Name + "Rim", "dark", x, y, to, 0.6); { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(HoodP(0, ha[i]))); for (int i = 0; i < 4; i++) t.Add(HoodP(0, ha[i])); rim(h, t.ToArray(), new[] { M(hu(0, 1)), M(hu(0, 0.60)), hu(0, 0), hu(0, 0.60), hu(0, 1) }, v3(0, 0, -1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(h, new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(1, 1)), w(hu(2, 1)), w(hu(3, 1)), w(hu(4, 1)), w(fold2(1)) }, v3(s, 0, 0)); } }
        Low["hood"] = h;
        var d = new Pc("trunk"); Func<double, V3> e1 = a => LidP(6, a) + v3(0, -0.013, 0.004), e2 = a => LidP(6, a) + v3(0, -0.016, 0.052); d.Net("trunk", "paint", Wide(ta, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = LidP(k, a); return l; }), up).Way(0); d.Net("trunkLip", "grey", Wide(ta, a => new[] { LidP(6, a), e1(a), e2(a) }), v3(0, -0.5, -1), 1.2);
        Func<int, double, V3> du = (k, a) => { V3 p = LidP(k, a); return v3(p.x * 0.965, p.y - 0.028, p.z - (k == 0 ? 0.026 : 0)); }; double[] tl = { 0, 0.82, 1 }; d.Net("trunkIn", "hoodin", Wide(tl, a => new[] { du(0, a), du(2, a), du(4, a) }), dn, 0.8).Way(0); d.Zip("trunkInB", "hoodin", Row(tl, a => du(4, a)), Row(ta, e2), dn, 0.8);
        { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(LidP(0, ta[i]))); for (int i = 0; i < 4; i++) t.Add(LidP(0, ta[i])); rim(d, t.ToArray(), new[] { M(du(0, 1)), M(du(0, 0.82)), du(0, 0), du(0, 0.82), du(0, 1) }, v3(0, 0, 1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(d, new[] { w(LidP(0, 1)), w(LidP(1, 1)), w(LidP(2, 1)), w(LidP(3, 1)), w(LidP(4, 1)), w(LidP(5, 1)), w(LidP(6, 1)), w(e1(1)) }, new[] { w(du(0, 1)), w(du(2, 1)), w(du(4, 1)), w(e2(1)) }, v3(s, 0, 0)); } } Low["trunk"] = d;

        // the trunk itself: a bowl with a flat floor, and the spare wheel
        var b = new Pc("bowl"); const double fl = 0.44; V3[] ring = { v3(0, 1.0145, -1.740), v3(0.36, 1.0105, -1.746), v3(0.60, 1.000, -1.762), gapR[1], gapR[2], gapR[3], gapR[4], gapR[5] }; var B = new List<V3[]>();
        for (int i = 0; i < ring.Length; i++) { V3 p = ring[i]; bool fr = i < 3; double z = fr ? -1.70 : i == 3 ? -1.74 : p.z, x = fr ? p.x * 0.93 : 0.585; B.Add(new[] { p + v3(0, -0.034, fr ? -0.003 : 0), v3(fr ? p.x : p.x - 0.035, p.y - 0.060, fr ? p.z + 0.015 : i == 3 ? p.z + 0.02 : p.z), v3(x, 0.68, z), v3(x, fl, z) }); } B[3][0] = gapR[1]; for (int i = 4; i < ring.Length; i++) B[i][0] = ring[i];
        B.Add(new[] { gapR[6], v3(0.706, 0.770, -2.80), v3(0.640, 0.68, -2.80), v3(0.640, fl, -2.80) }); b.Net("bowl", "bowl", B, p => v3(0.2 - p.x, 0, -2.3 - p.z), 0.7);
        B = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0, 0.766, -2.950 }, new[] { 0.32, 0.770, -2.943 }, new[] { 0.617, 0.783, -2.922 }, new[] { 0.742, 0.812, -2.828 } }) { bool c = k[0] > 0.7; double x = c ? 0.706 : k[0]; B.Add(new[] { v3(k[0], k[1], k[2]), v3(x, k[1] - (c ? 0.042 : 0.012), c ? -2.80 : k[2] + 0.060), v3(c ? 0.640 : x, fl, c ? -2.80 : -2.855) }); } b.Net("bowlBack", "bowl", B, v3(0, 0.2, 1), 0.7); b.Flat("bowlFloor", "bowl", up, 0.6, v3(0, fl, -1.70), v3(0.585, fl, -1.70), v3(0.585, fl, -2.715), v3(0.640, fl, -2.80), v3(0.617, fl, -2.855), v3(0, fl, -2.855));
        Pc y0 = Low["body"]; y0.Put(b); y0.Put(b.Other("bowlL")); V3 c0 = v3(0.18, fl, -2.24); y0.Spin("spare", "rubber", c0, up, 12, false, 0.6, 0.0, 0.30, 0.03, 0.335, 0.14, 0.335, 0.18, 0.28); y0.Spin("spareTop", "wheel", c0, up, 12, true, 0.6, 0.18, 0.28, 0.165, 0.205, 0.115, 0.185, 0.135, 0.07, 0.135, 0.0001);
    }
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }

    // ------------------------------------------------------------------ inside
    // the dashboard's face, from its top to the edge below: z, y
    public static readonly double[] DashZY = { 0.505, 0.992, 0.470, 0.985, 0.460, 0.966, 0.484, 0.957, 0.490, 0.885, 0.472, 0.876, 0.468, 0.822, 0.478, 0.814, 0.484, 0.780, 0.502, 0.766, 0.610, 0.752 };
    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0);
        m.Net("floor", "carpet", new List<V3[]> { new[] { v3(-0.785, 0.300, -1.12), v3(0, 0.335, -1.12), v3(0.785, 0.300, -1.12) }, new[] { v3(-0.785, 0.300, 0.40), v3(0, 0.345, 0.40), v3(0.785, 0.300, 0.40) }, new[] { v3(-0.785, 0.420, 0.63), v3(0, 0.460, 0.63), v3(0.785, 0.420, 0.63) }, new[] { v3(-0.785, 0.860, 0.745), v3(0, 0.860, 0.745), v3(0.785, 0.860, 0.745) } }, up, 0.7);
        r.Flat("kick", "card", into, 0.8, v3(0.785, 0.516, 0.655), v3(0.8056727, 0.516, 0.655), v3(0.800, 0.620, 0.655), v3(0.795, 0.800, 0.655), v3(0.792, 0.985, 0.610), InF()[0], v3(0.788, 1.000, 0.60), v3(0.788, 0.985, 0.66), v3(0.785, 0.930, 0.73), v3(0.785, 0.860, 0.745)); r.Net("sillIn", "carpet", new List<V3[]> { new[] { v3(0.785, 0.516, 0.655), v3(0.8056727, 0.516, 0.655) }, new[] { v3(0.785, 0.420, 0.630), v3(0.811, 0.420, 0.630) }, new[] { v3(0.785, 0.300, 0.400), v3(0.838, 0.336, 0.400) }, new[] { v3(0.785, 0.300, -1.08), v3(0.838, 0.336, -1.06) } }, v3(-0.4, 1, 0), 0.6);
        // dashboard: the same section from door to door, everything on it is painted
        Func<double, V3[]> sec = x => { var l = new List<V3>(); for (int i = 0; i < DashZY.Length; i += 2) l.Add(v3(x, DashZY[i + 1], DashZY[i])); return l.ToArray(); };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.790, -0.40, 0, 0.40, 0.790 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.6).Soft = 30; m.Zip("dashTop", "dash", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), v3(0, 1, 0)).Soft = 30;
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.040, c1 = SteerAt + ax * 0.25; m.Rod("column", "dash", 0.036, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); 
        // the gear lever: x and y on the wheel, depth behind it. All of it stays behind, so the wheel can turn (Sweep.cs tells), and clear of the gauges and the key
        Func<double, double, double, V3> behind = (x, y, d) => SteerAt + v3(x, 0.9165 * y, 0.40 * y) + ax * d; V3 l0 = behind(0.028, -0.008, 0.080), l1 = behind(0.194, -0.086, 0.052);
        m.Rod("lever", "grey", 0.007, 4, l0.x, l0.y, l0.z, l1.x, l1.y, l1.z); m.Box("knob", "dark", behind(0.200, -0.089, 0.052), v3(0.036, 0.024, 0.024), v3(0, 0, -25));
        m.Box("brake", "rubber", v3(-0.420, 0.445, 0.560), v3(0.130, 0.058, 0.020), v3(30, 0, 0)); m.Box("brakeArm", "dark", v3(-0.420, 0.500, 0.605), v3(0.022, 0.110, 0.016), v3(36, 0, 0), "fb"); m.Box("gas", "rubber", v3(-0.265, 0.440, 0.590), v3(0.055, 0.190, 0.016), v3(38, 0, 0)); m.Box("park", "rubber", v3(-0.615, 0.470, 0.570), v3(0.060, 0.040, 0.016), v3(26, 0, 0)); m.Box("mirrorIn", "dark", v3(0, 1.362, 0.318), v3(0.215, 0.054, 0.020), v3(-8, 16, 0), "", 1.3); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.368, 0.326, 0, 1.422, 0.352);
        Seats(m);
        // lining: every piece ends at the very corners of the outer sheets, so nothing shines through
        double[] cw = { 0, 0.42, 0.78, 1 }; Func<double, double, V3> cl = (u, z) => { V3 p = RoofP(u, z); return v3(p.x * 0.925, p.y - 0.030 + 0.010 * u, z); }; Func<double, V3> cf = u => { V3 p = Shield(u, 1); return v3(p.x * 0.935, p.y - 0.030 + 0.006 * u, p.z - 0.045); }, cb = u => { V3 p = RoofB(u); return v3(p.x * 0.95, p.y - 0.036, p.z + 0.14 - 0.02 * u); };
        m.Net("ceiling", "cloth", Wide(cw, u => new[] { cf(u), cl(u, 0.02), cl(u, Db), cl(u, -0.80), cb(u) }), dn, 0.6); V3[] w1 = InF(), w2 = Fr(dR, 0.050);
        r.Zip("railIn", "cloth", new[] { cf(1), cl(1, 0.02), cl(1, Db), cl(1, -0.80) }, new[] { w1[4], w1[5], w1[6], w1[7], w2[1], w2[2], w2[3] }, v3(-1, -0.7, 0), 0.6);
        { var P = new List<V3[]>(); for (int i = 0; i < 5; i++) P.Add(new[] { Shield(1, tA[i]), w1[i] }); r.Net("pillarA", "vinyl", P, v3(-1, 0, -0.6), 0.7); r.Flat("pillarA2", "vinyl", v3(-1, -1, -0.3), 0.6, Shield(1, 1), w1[4], cf(1)); } m.Net("header", "cloth", Wide(cw, u => new[] { cf(u), Shield(u, 1) }), v3(0, -1, -0.5), 0.6);
        r.Flat("dashEnd", "dash", v3(-1, 0.6, -0.4), 0.7, Shield(1, 0), w1[0], v3(0.790, DashZY[1], DashZY[0]));
        // behind the rear doors: beside the seat, the shelf, the slanted post
        V3 k0 = v3(0.792, 0.985, -1.106), k1 = v3(0.700, 0.950, -1.220), k2 = v3(0.665, 0.930, -1.450); V3 h0 = v3(0.800, 0.700, -1.106), h1 = v3(0.700, 0.715, -1.220), h2 = v3(0.665, 0.715, -1.450), j1 = v3(0.585, 0.702, -1.125), j2 = v3(0.585, 0.702, -1.450);     // over the wheel, whose top is at 0.704
        r.Net("sideR", "vinyl", new List<V3[]> { new[] { h0, k0 }, new[] { h1, k1 }, new[] { h2, k2 } }, into, 0.8); r.Net("sideLow", "vinyl", new List<V3[]> { new[] { v3(0.838, 0.335, -1.06), v3(0.812, 0.400, -1.08), h0 }, new[] { v3(0.585, 0.300, -1.100), v3(0.585, 0.400, -1.110), j1 }, new[] { v3(0.585, 0.300, -1.450), v3(0.585, 0.400, -1.450), j2 } }, p => v3(-1, 0, 0.6), 0.7); r.Flat("sideStep", "vinyl", v3(0, 1, 0), 0.7, h0, h1, h2, j2, j1);
        r.Zip("ledge", "vinyl", new[] { k0, k1, k2 }, new[] { Fr(-1.106, 1.002, 0.050), w2[7], Back(1, 0), Back(0.85, 0), Back(0.70, 0) }, v3(-0.4, 1, 0), 0.7); m.Net("shelf", "vinyl", Wide(new[] { 0, 0.35, 0.70 }, u => new[] { v3(0.95 * u, 0.930, -1.450), Back(u, 0) }), v3(0, 1, 0.3), 0.6); m.Flat("wall", "vinyl", v3(0, 0, 1), 0.4, v3(-0.70, 0.30, -1.447), v3(0.70, 0.30, -1.447), v3(0.70, 0.930, -1.447), v3(-0.70, 0.930, -1.447));
        r.Flat("pillarC", "vinyl", into, 0.7, w2[3], w2[4], w2[5], w2[6], w2[7], Back(1, 0), Back(1, 0.5), Back(1, 1), cb(1), cl(1, -0.80)); m.Zip("headerR", "cloth", Row(cw, cb), Row(uW, u => Back(u, 1)), v3(0, -1, 0.4), 0.6); m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, 0.470 + off); V3[] fr = { at(0.115, 0.822, -0.005), at(0.590, 0.822, -0.005), at(0.590, 0.874, -0.001), at(0.115, 0.874, -0.001) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.012)); gl.Flat("glove", "dash", v3(0, 0, -1), 1.6, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dark", l, p => v3(p.x - 0.3525, p.y - 0.848, 0), 0.7); } gl.Box("latch", "grey", at(0.3525, 0.864, -0.007), v3(0.030, 0.014, 0.012), v3(0, 0, 0), "f"); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.125, 1.398, 0.235), b = v3(0.585, 1.352, 0.165); vi.Box("visor", "cloth", (a + b) * 0.5, v3(0.465, 0.014, 0.130), v3(-6, 8.7, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }

    static void Seats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends
        Action<string, double[], double, double, double> pad = (name, zy, x0, x1, round) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var P = new List<V3[]> { row(x0, 0.80), row(x0 + round, 1), row(0, 1), row(x1 - round, 1), row(x1, 0.80) }; m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90); m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]); m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[4]);
        };
        pad("seatF", new[] { -0.400, 0.37, -0.400, 0.50, -0.360, 0.560, -0.02, 0.588, 0.17, 0.592, 0.255, 0.545, 0.245, 0.45, 0.205, 0.37 }, -0.725, 0.725, 0.06); pad("backF", new[] { -0.360, 0.48, -0.310, 0.54, -0.345, 0.72, -0.415, 0.955, -0.455, 1.012, -0.515, 0.990, -0.505, 0.72, -0.490, 0.48 }, -0.725, 0.725, 0.06); m.Box("seatBase", "dark", v3(0, 0.335, -0.08), v3(1.30, 0.075, 0.50), v3(0, 0, 0), "ud", 0.6);
        pad("seatR", new[] { -1.43, 0.44, -1.42, 0.505, -1.10, 0.545, -0.93, 0.550, -0.865, 0.500, -0.885, 0.32 }, -0.660, 0.660, 0.05); pad("backR", new[] { -1.43, 0.46, -1.360, 0.53, -1.395, 0.76, -1.425, 0.900, -1.450, 0.940, -1.485, 0.920 }, -0.660, 0.660, 0.05);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis
        var w = new Pc("steering"); const int n = 16, k = 5; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = 0.205 + 0.0118 * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), 0.0118 * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * 0.205, p.y / c * 0.205, 0); }, 1.4);
        foreach (int s in new[] { -1, 1 }) { w.Flat("spoke", "wheelrim", v3(0, 0, 1), 1.4, v3(0.030 * s, 0.022, 0.014), v3(0.12 * s, 0.020, 0.008), v3(0.199 * s, 0.026, 0.000), v3(0.199 * s, -0.006, 0.000), v3(0.12 * s, -0.012, 0.008), v3(0.030 * s, -0.024, 0.014)); w.Flat("spokeB", "wheelrim", v3(0, 0, -1), 0.7, v3(0.030 * s, 0.022, 0.000), v3(0.12 * s, 0.020, -0.006), v3(0.199 * s, 0.026, -0.009), v3(0.199 * s, -0.006, -0.009), v3(0.12 * s, -0.012, -0.006), v3(0.030 * s, -0.024, 0.000)); w.Net("spokeE", "wheelrim", new List<V3[]> { new[] { v3(0.030 * s, -0.024, 0.014), v3(0.030 * s, -0.024, 0.0) }, new[] { v3(0.12 * s, -0.012, 0.008), v3(0.12 * s, -0.012, -0.006) }, new[] { v3(0.199 * s, -0.006, 0), v3(0.199 * s, -0.006, -0.009) } }, v3(0, -1, 0), 0.7); w.Net("spokeU", "wheelrim", new List<V3[]> { new[] { v3(0.030 * s, 0.022, 0.014), v3(0.030 * s, 0.022, 0.0) }, new[] { v3(0.12 * s, 0.020, 0.008), v3(0.12 * s, 0.020, -0.006) }, new[] { v3(0.199 * s, 0.026, 0), v3(0.199 * s, 0.026, -0.009) } }, v3(0, 1, 0), 0.7); }
        w.Spin("hub", "hub", v3(0, 0, 0.010), v3(0, 0, 1), 10, true, 1.8, 0, 0.044, 0.012, 0.042, 0.020, 0.030, 0.022, 0.0001); w.Spin("hubB", "dash", v3(0, 0, 0.012), v3(0, 0, -1), 10, false, 0.8, 0, 0.044, 0.050, 0.040);
        V3 f = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + f * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: black steel with a small cap
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.9, 0.094, 0.352, 0.104, 0.290, 0.096, 0.206, 0.080, 0.192, 0.066, 0.150, 0.088, 0.137, 0.104, 0.085, 0.108, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.094, 0.352, 0.094, 0.352); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.7, 0.094, 0.352, 0.102, 0.260, 0.030, 0.190, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Action<string, Func<double, double, V3>, V3> wide = (n, f, to) => { var p = new Pc(n) { Glass = true, Soft = 60 }; p.Net(n, "glass", Wide(uW, u => new[] { f(u, -0.014), f(u, 0.5), f(u, 1.014) }), to); Low[n] = p; };
        wide("glass_front", (u, v) => Shield(u, v) + v3(u > 0.9 ? 0.006 : 0, -0.003, -0.003), v3(0, 0.4, 1)); wide("glass_rear", (u, v) => Back(u, v) + v3(u > 0.9 ? 0.004 : 0, -0.002, u > 0.9 ? 0.012 : 0.003), v3(0, 0.5, -1));
        // side windows: between both sides of the frame
        Func<double[], double[], List<V2>> mid = (a, b) => { var l = new List<V2>(); for (int i = 0; i < a.Length; i += 2) l.Add(q(a[i] * 0.45 + b[i] * 0.55, a[i + 1] * 0.45 + b[i + 1] * 0.55)); return l; }; Func<V2, V3> pane = p => Fr(p.x, p.y, 0.022);
        var o = mid(dF, iF); o[0] = q(0.500, 0.985); o.Add(q(-0.300, 0.985)); var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; g.Face("glass_door", "glass", o, null, pane, v3(1, 0.4, 0)); o = mid(dR, iR); o[o.Count - 1] = q(-1.135, 0.985); o.Add(q(-0.360, 0.985)); var h = new Pc("glass_doorBR") { Glass = true, Soft = 60 }; h.Face("glass_doorB", "glass", o, null, pane, v3(1, 0.4, 0));
        Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL"); Low["glass_doorBR"] = h; Low["glass_doorBL"] = h.Other("glass_doorBL");
        // lid of the filler, on the left rear fender
        var fu = new Pc("fuel"); Func<double, double, double, V3> at = (z, y, d) => { V3 p = S(z, y); return v3(-(p.x + d), y, z); }; V3[] a4 = { at(fz[0] - 0.003, fy[0] + 0.003, 0.002), at(fz[1] + 0.003, fy[0] + 0.003, 0.002), at(fz[1] + 0.003, fy[1] - 0.003, 0.002), at(fz[0] - 0.003, fy[1] - 0.003, 0.002) }, b4 = Array.ConvertAll(a4, p => p + v3(0.006, 0, 0)); fu.Flat("fuel", "paint", v3(-1, 0.3, 0), 1.2, a4); fu.Flat("fuelIn", "dark", v3(1, -0.3, 0), 0.8, b4); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { a4[i % 4], b4[i % 4] }); V3 c = (a4[0] + a4[2]) * 0.5; fu.Net("fuelRim", "dark", l, p => v3(0, p.y - c.y, p.z - c.z), 0.6); } Low["fuel"] = fu;
    }

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    // the picture of the gauges, 1024 x 512: the long window on top, the three oval dials under it (real metres)
    public const double WinX0 = -0.580, WinX1 = -0.171, WinY0 = 0.8915, WinY1 = 0.9465, DashDpm = 1024 / (WinX1 - WinX0), OvalY = 0.849, OvalW = 0.058, OvalH = 0.0245; public const int DashW = 1024, DashH = 512, OvalTop = 160; public static readonly double[] OvalX = { -0.517, -0.377, -0.237 };
    static void Loosen()
    {
        Loose["snow_hood"] = Cad.SnowOn(HoodAt, -1, (u, v) => { double k = u * 2 - 1, x = 0.700 * k, a = Abs(x) / 0.735, z0 = 1.010 - 0.100 * a * a, z1 = 2.285 - 0.083 * Pow(a, 1.3); return new V2(x, z0 + (z1 - z0) * v); }, 1.4, 1.3, 7, 6, 0.055, 3); Loose["snow_trunk"] = Cad.SnowOn(DeckAt, -1, (u, v) => { double x = (u * 2 - 1) * 0.695, a = Abs(x) / 0.74, z0 = -2.900 + 0.13 * Pow(a, 4), z1 = -1.775 - 0.055 * Pow(a, 4); return new V2(x, z0 + (z1 - z0) * v); }, 1.39, 1.1, 7, 5, 0.060, 11);
        Loose["snow_roof"] = Cad.SnowOn(RoofAt, -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.360 - 0.120 * Pow(a, 3), r = -1.315 + 0.02 * a, z = r + (f - r) * v; return new V2(k * (Xe(Max(-1.339, Min(0.276, z))) - 0.050), z); }, 1.36, 1.65, 6, 6, 0.065, 23);
        var gh = new Mesh3(); foreach (double[] c in new[] { new[] { 0.550, 0.707 }, new[] { 0.756, 0.711 } }) gh.Lathe(v3(c[0], c[1], 2.205), v3(0, 0, 1), 12, Mat.Lamp, 0.0165, 0.070, 0.0285, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh; var gt = new Mesh3(); gt.Lathe(v3(0.733, 0.725, -2.862), v3(0, 0, -1), 12, Mat.Red, 0.0125, 0.059, 0.0325, 0.030, 0.0365, 0.0001); gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        var df = new Mesh3(); Action<double, double, double, double, Func<double, double>, double, double> face = (x0, x1, y0, y1, zy, left, top) => { V3 a = v3(x0, y0, zy(y0)), b = v3(x1, y0, zy(y0)), c = v3(x1, y1, zy(y1)), d = v3(x0, y1, zy(y1)), nn = V3.Cross(d - a, b - a).Unit; if (nn.z > 0) nn = nn * -1; int i = df.Add(a + nn * 0.0012, nn); df.Add(b + nn * 0.0012, nn); df.Add(c + nn * 0.0012, nn); df.Add(d + nn * 0.0012, nn); double u0 = left / DashW, u1 = u0 + (x1 - x0) * DashDpm / DashW, t1 = 1 - top / DashH, t0 = t1 - (y1 - y0) * DashDpm / DashH; df.U[i] = new V2(u0, t0); df.U[i + 1] = new V2(u1, t0); df.U[i + 2] = new V2(u1, t1); df.U[i + 3] = new V2(u0, t1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); };
        face(WinX0, WinX1, WinY0, WinY1, L(0.885, 0.490, 0.957, 0.484), 0, 0); for (int k = 0; k < 3; k++) { Func<double, double> zy = L(0.822, 0.468, 0.876, 0.472); V3 nn = v3(0, (0.472 - 0.468) / 0.054, -1).Unit; int first = -1; const int sides = 16; for (int j = -1; j < sides; j++) { double an = 2 * PI * (j + 0.5) / sides, ox = j < 0 ? 0 : OvalW * Cos(an), oy = j < 0 ? 0 : OvalH * Sin(an); int i = df.Add(v3(OvalX[k] + ox, OvalY + oy, zy(OvalY + oy)) + nn * 0.0012, nn); if (j < 0) first = i; df.U[i] = new V2((k * 340 + (ox + OvalW) * DashDpm) / DashW, 1 - (OvalTop + (OvalH - oy) * DashDpm) / DashH); } for (int j = 0; j < sides; j++) df.Tri(first, first + 1 + j, first + 1 + (j + 1) % sides, Mat.Dial); } Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
}
