using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The big two-door hardtop of 1964 in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0.
/// </summary>
static class Gal
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.512, AxR = -1.512, HubY = 0.352, HubX = 0.765, St = 0.740, Df = 0.777, Dr = -0.452, Belt = 1.060, WallF = 0.77, WallR = 2.10, WallX = 0.605;
    public static readonly V3 SteerAt = new V3(-0.385, 0.915, 0.315), SteerAxis = new V3(0, 0.40, -0.9165);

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
    /// <summary>Height of the upper crease, of the lower one, and of the edge of the shoulder; half-width at each of them.</summary>
    public static readonly Func<double, double>
        Up = L(2.135, 0.858, 2.0, 0.892, 1.73, 0.912, 1.38, 0.924, Df, 0.931, -1.312, 0.931, -2.015, 0.924, -2.416, 0.914, -2.616, 0.906, -2.776, 0.893, -2.87, 0.880),
        Lo = L(1.11, 0.562, Df, 0.556, 0, 0.566, -1.012, 0.579, -1.914, 0.597, -2.764, 0.607);
    static readonly Func<double, double>
        Ty = L(2.135, 0.864, 2.10, 0.892, 2.00, 0.926, 1.82, 0.949, 1.55, 0.969, 1.25, 0.988, 0.93, 1.018, Df, 1.045, -1.248, 1.045, -1.60, 1.036, -2.00, 1.017, -2.40, 0.993, -2.70, 0.962, -2.80, 0.941, -2.87, 0.917),
        Tx = L(2.135, 0.917, 2.10, 0.902, 2.00, 0.895, 1.55, 0.890, 0.93, 0.885, Df, 0.880, -1.248, 0.880, -1.60, 0.885, -2.00, 0.893, -2.40, 0.903, -2.70, 0.912, -2.80, 0.910, -2.87, 0.897),
        Xu = L(2.135, 0.920, 2.06, 0.944, 1.90, 0.954, 1.50, 0.960, -1.30, 0.960, -1.90, 0.967, -2.40, 0.977, -2.70, 0.980, -2.80, 0.965, -2.89, 0.928),
        Xs = L(2.144, 0.944, 2.06, 0.968, 1.90, 0.980, 1.50, 0.989, -0.45, 0.989, -1.50, 0.992, -2.50, 1.000, -2.70, 0.999, -2.80, 0.985, -2.89, 0.944),
        Xl = L(2.10, 0.945, 1.86, 0.972, 1.05, 0.980, -0.45, 0.981, -1.50, 0.986, -2.30, 0.992, -2.764, 1.000);
    static double SideX(double z, double y)
    {
        double up = Up(z), top = Max(Ty(z), up + 1e-4); double[] Y = { 0.300, 0.385, Lo(z), St, up, top }, X = { 0.902, 0.937, Xl(z), Xs(z), Xu(z), Tx(z) }; int i = 0; while (i < 4 && y > Y[i + 1]) i++;
        double d = Y[i + 1] - Y[i]; return d < 1e-5 ? X[i + 1] : X[i] + (X[i + 1] - X[i]) * (y - Y[i]) / d;
    }
    static V3 S(double z, double y) { return v3(SideX(z, y), y, z); }
    static V3 S(V2 p) { return S(p.x, p.y); }
    static V3 T2(double z) { return S(z, Ty(z)); }

    // edges shared by the doors and what lies beside them
    static V2[] Post(double z) { return new[] { q(z, 0.385), q(z, Lo(z)), q(z, St), q(z, Up(z)), q(z, Ty(z)) }; }
    static readonly double[] zF = { Df, 0.93, 1.25, 1.55, 1.82, 2.00, 2.10, 2.135 }, zR = { Dr, -1.248, -1.60, -2.00, -2.40, -2.70, -2.80, -2.87 };
    static readonly V2[] arF = { q(1.848, 0.586), q(1.80, 0.640), q(1.70, 0.681), q(1.50, 0.689), q(1.33, 0.669), q(1.20, 0.612), q(1.11, 0.530), q(1.04, 0.430), q(0.985, 0.330), q(0.970, 0.300) };
    static readonly V2[] arR = { q(-1.055, 0.300), q(-1.075, 0.385), q(-1.095, 0.490), q(-1.150, 0.540), q(-1.28, 0.557), q(-1.50, 0.564), q(-1.71, 0.562), q(-1.82, 0.538), q(-1.91, 0.472), q(-2.01, 0.409) };

    // the plane of the side windows; d = how far in
    static V3 Fr(double z, double y, double d = 0) { return v3(0.857 - 0.300 * (y - Belt) - d, y, z); }
    static V3[] Fr(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = Fr(zy[i * 2], zy[i * 2 + 1], d); return o; }
    // the bright rail around both side windows, outer and inner edge: from the foot of the windshield over the top down to the belt; there is no post between the panes
    static readonly double[] dA = { 0.572, Belt, 0.487, 1.148, 0.396, 1.238, 0.290, 1.332, 0.204, 1.389, 0.080, 1.404, -0.120, 1.411, Dr, 1.409, -0.592, 1.398, -0.683, 1.378, -0.832, 1.303, -0.976, 1.225, -1.114, 1.144, -1.245, Belt },
        iA = { 0.480, Belt, 0.455, 1.136, 0.370, 1.218, 0.268, 1.308, 0.180, 1.353, 0.070, 1.367, -0.120, 1.374, Dr, 1.373, -0.575, 1.362, -0.655, 1.343, -0.805, 1.267, -0.950, 1.188, -1.075, 1.115, -1.166, Belt };
    const int Top0 = 4, Mid = 7, Top1 = 9, Last = 13;      // points of the rail: at the top of the windshield, between the panes, where the roof ends, its foot behind
    static readonly V3 bF = new V3(0.857, Belt, 0.690), bR = new V3(0.857, Belt, -1.245);
    static readonly double[] tA = { 0, 0.27, 0.50, 0.76, 1 };      // where the pillar's corners lie along the edge of the windshield
    /// <summary>Inner side of the rail: beside the windshield it follows the glass, over the windows it is 5 cm in.</summary>
    static V3[] InA() { V3[] w = Fr(dA, 0.050); for (int i = 0; i < 4; i++) w[i] = Shield(1, tA[i]) + v3(0.004, i == 0 ? -0.004 : -0.002, -0.020); return w; }

    // ------------------------------------------------------------------ glass and roof
    static readonly double[] uW = { 0, 0.35, 0.70, 1.0 }, uR = { 0, 0.42, 0.78, 1.0 };
    static V3 Shield(double u, double t)
    {
        double a = Pow(u, 2.3); V3 b = v3(0.806 * u, 1.056 + 0.030 * (1 - u * u), 0.592 + 0.258 * (1 - a)), c = v3(0.741 * u, 1.397 + 0.033 * (1 - Pow(u, 2.6)), 0.223 + 0.127 * (1 - u * u * u)); double k = 4 * t * (1 - t); return Mix(b, c, t) + v3(0.0085 * u, 0.012 * (1 - u) - 0.002 * u, 0.020 + 0.0045 * u) * k;
    }
    static readonly Func<double, double> bx = L(0, 0, 0.35, 0.270, 0.70, 0.530, 1, 0.697), by = L(0, 1.121, 0.70, 1.119, 1, 1.116), bz = L(0, -1.700, 0.35, -1.688, 0.70, -1.625, 1, -1.523), cx = L(0, 0, 0.35, 0.240, 0.70, 0.470, 1, 0.647), cy = L(0, 1.405, 0.35, 1.404, 0.70, 1.396, 1, 1.380), cz = L(0, -1.170, 0.35, -1.166, 0.70, -1.145, 1, -1.102);
    static V3 Back(double u, double t) { double k = 4 * t * (1 - t); return Mix(v3(bx(u), by(u), bz(u)), v3(cx(u), cy(u), cz(u)), t) + v3(0.006 * u, 0.018, -0.012 * (1 - u * u) - 0.004) * k; }
    const double Step = -0.955;      // the crease across the roof, where it begins to fall
    static readonly Func<double, double> Yc = L(0.35, 1.430, 0.08, 1.472, -0.10, 1.486, Dr, 1.493, -0.70, 1.490, Step, 1.480), Ye = L(0.223, 1.397, 0.08, 1.409, -0.10, 1.413, Dr, 1.412, -0.70, 1.399, Step, 1.390), Xe = L(0.223, 0.741, 0.08, 0.752, -0.10, 0.757, Dr, 0.757, -0.70, 0.757, Step, 0.753), Fall = L(0, 0, 0.42, 0.10, 0.78, 0.36, 1, 1);
    static V3 RoofP(double u, double z) { return v3(u * Xe(z), Yc(z) - (Yc(z) - Ye(z)) * Fall(u), z); }
    static V3 RoofB(double u) { return v3(L(0, 0, 0.42, 0.285, 0.78, 0.515, 1, 0.660)(u), L(0, 1.417, 0.42, 1.415, 0.78, 1.405, 1, 1.390)(u), L(0, -1.176, 0.42, -1.170, 0.78, -1.146, 1, -1.102)(u)); }
    static V3[] RoofRow(double u) { return new[] { Shield(u, 1), RoofP(u, 0.08), RoofP(u, Dr), RoofP(u, -0.70), RoofP(u, Step), RoofB(u) }; }
    /// <summary>The crease that comes down the rear pillar, from the step of the roof to its foot.</summary>
    static readonly V3[] Kr = { v3(0.753, 1.390, Step), v3(0.766, 1.338, -1.135), v3(0.785, 1.195, -1.330), v3(0.800, 1.083, -1.470) };
    static readonly V3 Foot = v3(0.693, 1.100, -1.550);      // the body under the lower corner of the rear glass

    // ------------------------------------------------------------------ hood and lid of the trunk: rows from side to side
    static readonly double[] hz = { 0.965, 1.27, 1.61, 1.90, 2.09, 2.18, 2.232 }, hy = { 1.041, 1.028, 1.008, 0.977, 0.944, 0.920, 0.900 }, hd = { 0.130, 0.030, 0.010, 0.0, 0.020, 0.045, 0.052 }, hg = { 1.030, 1.003, 0.981, 0.953, 0.923, 0.902, 0.888 }, hx = { 0.7610, 0.7530, 0.7480, 0.7380, 0.7240, 0.7140, 0.7080 }, ha = { 0, 0.17, 0.60, 1 };
    static V3 HoodP(int k, double a) { return v3(a * hx[k], hy[k] - (hy[k] - hg[k]) * Pow(a, 2.4) + 0.004 * (1 - Sm(0.12, 0.30, a)), hz[k] - hd[k] * Pow(a, k < 3 ? 2 : 1.5)); }
    static readonly double[] ta = { 0, 0.50, 0.83, 1 }, lz = { -1.80, -2.00, -2.28, -2.55, -2.72, -2.80, -2.835 }, ly = { 1.093, 1.081, 1.063, 1.036, 1.003, 0.970, 0.945 }, le = { 1.060, 1.043, 1.029, 1.008, 0.985, 0.955, 0.930 }, lx = { 0.7720, 0.7740, 0.7740, 0.7740, 0.7740, 0.7720, 0.7690 }, lb = { 0.080, 0, 0, 0, 0, 0.008, 0.016 };
    static V3 LidP(int k, double a) { return v3(a * lx[k], ly[k] - (ly[k] - le[k]) * Pow(a, 2.2), lz[k] + lb[k] * Pow(a, 2.6)); }
    // the same as smooth surfaces, for the snow that lies on them: (x, z) -> place
    static V3 HoodAt(V2 p) { double x = Abs(p.x), a = Min(1.1, x / 0.745), z = p.y + L(0.965, 0.13, 1.27, 0.03, 1.61, 0.01, 1.90, 0, 2.09, 0.02, 2.18, 0.045, 2.232, 0.052)(p.y) * Pow(a, p.y < 1.8 ? 2 : 1.5), y = L(0.965, 1.041, 1.27, 1.028, 1.61, 1.008, 1.90, 0.977, 2.09, 0.944, 2.18, 0.920, 2.232, 0.900)(z), g = L(0.965, 1.030, 1.27, 1.003, 1.61, 0.981, 1.90, 0.953, 2.09, 0.924, 2.18, 0.902, 2.232, 0.888)(z); return v3(p.x, y - (y - g) * Pow(a, 2.4), p.y); }
    static V3 DeckAt(V2 p) { double x = Abs(p.x), k = Min(1.1, x / 0.774), y = L(-1.80, 1.093, -2.00, 1.081, -2.28, 1.063, -2.55, 1.036, -2.72, 1.003, -2.80, 0.970, -2.835, 0.945)(p.y), g = L(-1.72, 1.060, -2.00, 1.043, -2.28, 1.029, -2.55, 1.008, -2.72, 0.985, -2.79, 0.955, -2.818, 0.930)(p.y); return v3(p.x, y - (y - g) * Pow(k, 2.2), p.y); }
    static V3 RoofAt(V2 p)
    {
        double z = Max(-1.176, Min(0.35, p.y)); Func<double, double> f = L(0, 0, 0.2, 0.02, 0.42, 0.10, 0.6, 0.20, 0.78, 0.36, 0.9, 0.62, 1, 1); if (z >= Step) { double u = Min(1, Abs(p.x) / Xe(z)); return v3(p.x, Yc(z) - (Yc(z) - Ye(z)) * f(u), p.y); }
        double t = (z - Step) / (-1.170 - Step), xe = 0.753 + (0.660 - 0.753) * t, w = Min(1, Abs(p.x) / xe); return v3(p.x, 1.480 + (1.417 - 1.480) * t - (0.090 + (0.027 - 0.090) * t) * f(w), p.y);
    }

    // edge of the openings, right side
    static readonly V3[] gapF = { v3(0.7650, 1.030, 0.830), v3(0.7570, 1.004, 1.24), v3(0.7520, 0.983, 1.60), v3(0.7420, 0.956, 1.90), v3(0.7280, 0.927, 2.07), v3(0.7180, 0.906, 2.135), v3(0.7120, 0.890, 2.180) };
    static readonly V3[] gapR = { v3(0.7760, 1.060, -1.715), v3(0.7780, 1.044, -2.00), v3(0.7780, 1.030, -2.28), v3(0.7780, 1.009, -2.55), v3(0.7780, 0.986, -2.72), v3(0.7760, 0.956, -2.792), v3(0.7730, 0.931, -2.819) };

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); var m = new Pc("middle"); Sides(r); Cabin(r, m); Nose(r, m); Tail(r, m); Bay(r, m); var l = r.Other("left");
        var b = new Pc("body"); b.Put(r); b.Put(l); b.Put(m); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ sides
    /// <summary>Height of the panels that close the car below, in front and behind.</summary>
    static double UnderF(double z) { return 0.25 + Max(0, z - 1.50) / 0.55 * 0.145; }
    static double Floor(double z) { return UnderF(Min(z, 2.05)) + 0.012 + Max(0, z - 2.05) * 0.2; }
    static double UnderR(double z) { return 0.30 + (-1.055 - z) / 1.65 * 0.105; }
    static readonly V2[] End = { q(-2.887, 0.862), q(-2.892, 0.790), q(-2.879, 0.724), q(-2.764, 0.607), q(-2.750, 0.493), q(-2.45, 0.447), q(-2.155, 0.413) };      // the rear end of the fender, down to the sill behind the wheel
    static readonly V2[] nF = { q(2.060, 0.806), q(2.058, St), q(2.056, 0.645), q(2.040, 0.604) };      // the front edge of the fender, beside the lamps
    static void Sides(Pc r)
    {
        var o = Ln(q(Df, 0.300)); o.AddRange(Post(Df)); for (int i = 1; i < zF.Length; i++) o.Add(q(zF[i], Ty(zF[i]))); o.AddRange(Ln(nF[0], nF[1], nF[2], nF[3], q(1.862, 0.604))); o.AddRange(arF);
        r.Face("fenderF", "paint", o, new List<List<V2>> { Ln(q(Df, Up(Df)), q(1.38, Up(1.38)), q(2.0, Up(2.0)), q(2.135, Ty(2.135))), Ln(q(Df, St), q(1.50, St), nF[1]), Ln(q(Df, Lo(Df)), q(1.11, 0.530)) }, S, v3(1, 0.1, 0)).Soft = 14;
        o = Ln(q(Dr, 0.300)); o.AddRange(Post(Dr)); for (int i = 1; i < zR.Length; i++) o.Add(q(zR[i], Ty(zR[i]))); o.AddRange(End); for (int i = arR.Length - 1; i >= 0; i--) o.Add(arR[i]);
        List<V2> u = Ln(q(Dr, Up(Dr))), w = Ln(q(Dr, Lo(Dr)), q(-1.095, 0.560)); foreach (double z in new[] { -1.60, -2.40, -2.70, -2.80 }) u.Add(q(z, Up(z))); u.Add(q(-2.887, 0.862)); w = Ln(q(-1.71, 0.562), q(-2.24, Lo(-2.24)), q(-2.764, 0.607));
        r.Face("quarter", "paint", o, new List<List<V2>> { u, w, Ln(q(Dr, Lo(Dr)), q(-1.150, 0.540)), Ln(q(Dr, St), q(-1.60, St), q(-2.40, St), q(-2.70, St), q(-2.80, St), q(-2.892, 0.790)) }, S, v3(1, 0.1, 0)).Soft = 14;
        r.Net("sill", "paint", new List<V3[]> { new[] { S(Df, 0.385), S(Df, 0.300) }, new[] { S(Dr, 0.385), S(Dr, 0.300) } }, v3(1, 0, 0));
        // tops of both, from the shoulder to the gap of the lid
        var T = new List<V3[]> { new[] { T2(Df), bF, Shield(1, 0) }, new[] { T2(0.93), v3(0.833, 1.031, 0.915), gapF[0] }, new[] { T2(1.25), v3(0.825, 0.998, 1.25), gapF[1] }, new[] { T2(1.55), v3(0.825, 0.979, 1.57), gapF[2] }, new[] { T2(1.82), v3(0.825, 0.956, 1.85), gapF[3] }, new[] { T2(2.00), v3(0.825, 0.931, 2.03), gapF[4] }, new[] { T2(2.10), v3(0.825, 0.903, 2.118), gapF[5] }, new[] { T2(2.135), v3(0.825, 0.877, 2.163), gapF[6] } };
        r.Net("fendTop", "paint", T, v3(0.2, 1, 0));
        r.Zip("hipFoot", "paint", new[] { T2(-1.248), T2(-1.60), v3(0.835, 1.051, -1.66) }, new[] { bR, Kr[3], Foot }, v3(0.3, 1, 0));
        T = new List<V3[]> { new[] { T2(-1.60), v3(0.835, 1.051, -1.66), gapR[0] }, new[] { T2(-2.00), v3(0.835, 1.036, -2.00), gapR[1] }, new[] { T2(-2.40), v3(0.838, 1.018, -2.34), gapR[2] }, new[] { T2(-2.40), v3(0.842, 1.000, -2.55), gapR[3] }, new[] { T2(-2.70), v3(0.848, 0.976, -2.71), gapR[4] }, new[] { T2(-2.80), v3(0.846, 0.952, -2.795), gapR[5] }, new[] { T2(-2.87), v3(0.838, 0.932, -2.848), gapR[6] } };
        r.Net("hipTop", "paint", T, v3(0.2, 1, 0)); r.Flat("beltF", "paint", v3(0.5, 1, 0.3), bF, Fr(0.572, Belt), Shield(1, 0));
        // over the panes there is no door: the shoulder behind it goes on to the pillar
        r.Zip("beltR", "paint", new[] { T2(Dr), T2(-1.248) }, new[] { Fr(Dr, Belt), Fr(-1.166, Belt), bR }, v3(0.7, 1, 0));
        // wheel houses
        foreach (var a in new[] { arF, arR })
        {
            double xi = a == arF ? WallX : 0.60, c = a == arF ? AxF : AxR; var H = new List<V3[]>(); var low = new List<V3>(); foreach (V2 p in a) { V3 e = S(p), i = v3(xi, e.y > 0.42 ? e.y + 0.03 : a == arF ? UnderF(e.z) : UnderR(e.z), e.z); if (a == arR && e.y > 0.42) i.y += 0.12; H.Add(new[] { e, i }); low.Add(i); }
            r.Net("house", "under", H, p => v3(0, 0.3 - p.y, c - p.z), 0.8); if (a == arF) { low.Add(v3(xi, UnderF(1.50), 1.50)); low.Add(v3(xi, UnderF(1.92), 1.92)); low.Add(v3(xi, 0.61, 1.87)); } r.Flat("houseIn", "under", v3(1, 0, 0), 0.7, low.ToArray());
        }
        // what closes the body below
        r.Net("sillLow", "under", new List<V3[]> { new[] { S(0.970, 0.300), v3(0.79, 0.275, 0.970) }, new[] { S(Df, 0.300), v3(0.79, 0.275, Df) }, new[] { S(Dr, 0.300), v3(0.79, 0.275, Dr) }, new[] { S(-1.055, 0.300), v3(0.79, 0.275, -1.055) } }, v3(0, -1, 0), 0.6);
        r.Net("lowR", "under", new List<V3[]> { new[] { S(-2.01, 0.409), v3(0.60, UnderR(-2.01), -2.01) }, new[] { S(-2.155, 0.413), v3(0.60, UnderR(-2.155), -2.155) }, new[] { S(-2.45, 0.447), v3(0.60, UnderR(-2.45), -2.45) }, new[] { S(-2.750, 0.493), v3(0.60, UnderR(-2.750), -2.750) } }, v3(0, -1, 0), 0.6);
    }

    // ------------------------------------------------------------------ cabin
    static readonly double[] kx = { 0, 0.28, 0.54, 0.7650 };      // hood's edge at the cowl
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
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.014 : 0.024; r.Flat(k > 0 ? "sash" : "sashIn", "trim", v3(k, 0.3 * k, 0), Fr(Dr - 0.004, Belt - 0.002, dv), Fr(Dr - 0.022, Belt - 0.002, dv), Fr(Dr - 0.022, 1.378, dv), Fr(Dr - 0.004, 1.378, dv)); }      // the edge of the rear pane
        // from the rear glass to the lid of the trunk
        m.Net("deckFixed", "paint", Wide(uW, u => { double a = At(new[] { 0, 0.36, 0.69, 1 }, u); V3 b = Back(u, 0), c = u > 0.9 ? gapR[0] : LidP(0, a) + v3(0, 0, 0.006), k = u > 0.9 ? Foot : b + v3(0, -0.016, -0.022); return new[] { b, k, c, c + v3(0, -0.035, 0.003) }; }), v3(0, 1, -0.2)); r.Flat("deckEnd", "paint", v3(0.2, 1, 0), Foot, v3(0.835, 1.051, -1.66), gapR[0]);
        // from the hood to the windshield; the vents are painted
        m.Net("cowl", "paint", Wide(uW, u => { double x = At(kx, u), a = x / 0.7610; V3 g = Shield(u, 0), c = u > 0.9 ? gapF[0] : v3(x, HoodP(0, 0).y - 0.011 * Pow(a, 2.4) - (u > 0 ? 0.004 : 0), 0.965 - 0.130 * a * a - 0.006); return new[] { g, c, c + v3(0, -0.035, 0.002) }; }), v3(0, 1, 0.4), 1.3);
        foreach (double x in new[] { -0.62, 0.08 }) { V3 a = Shield(Abs(x) / 0.806, 0.045) + v3(0, 0.010, 0.010), b = Shield(Abs(x + 0.46) / 0.806, 0.045) + v3(0, 0.010, 0.010); a.x = x; b.x = x + 0.46; V3 k = Shield(Abs(x + 0.23) / 0.806, 0.045) + v3(0, 0.010, 0.010); k.x = x + 0.23; m.Rod("wiper", "dark", 0.007, 3, a.x, a.y, a.z, k.x, k.y, k.z, b.x, b.y, b.z); }
        m.Rod("antenna", "grey", 0.0045, 3, 0.900, 0.990, 0.930, 0.955, 1.62, 0.860);
        // the small ornament on each fender
        r.Flat("ornament", "grey", v3(1, 0.5, 0), v3(0.866, 0.922, 2.075), v3(0.872, 0.926, 1.99), v3(0.870, 0.950, 1.81), v3(0.866, 0.953, 1.995)); r.Flat("ornamentIn", "grey", v3(-1, 0.5, 0), v3(0.866, 0.922, 2.075), v3(0.860, 0.926, 1.99), v3(0.870, 0.950, 1.81), v3(0.866, 0.953, 1.995));
    }

    // ------------------------------------------------------------------ front
    static readonly double[] sx = { 0, 0.20, 0.40, 0.560, 0.712, 0.825, 0.945 };      // stations across the front
    static double Zl(double x) { return x < 0.560 ? 2.1753 + 0.026 * (1 - Pow(x / 0.560, 1.6)) : 2.164 - (x - 0.649) * 0.127; }      // the face of the lamps
    static readonly double[][] Eye4 = { new[] { 0.655, 0.736 }, new[] { 0.856, 0.733 } };
    static void Nose(Pc r, Pc m)
    {
        double[] yt = { 0.877, 0.876, 0.873, 0.869, 0.864, 0.853, 0.828 }, yb = { 0.843, 0.842, 0.839, 0.835, 0.829, 0.822, 0.800 };
        // the bright moulding under the lip of the hood, from tip to tip
        var C = new List<V3[]>(); for (int i = 0; i < 7; i++) C.Add(new[] { v3(i == 6 ? 0.930 : sx[i], yt[i], Zl(sx[i]) + (i < 4 ? 0.006 : 0.012)), v3(sx[i], yb[i], Zl(sx[i]) + 0.012), v3(sx[i], yb[i], Zl(sx[i])) }); r.Net("crest", "grey", C, v3(0, 0, 1), 1.3);
        var G = new List<V3[]>(); for (int i = 0; i < 4; i++) { double z = Zl(sx[i]); G.Add(new[] { v3(sx[i], yb[i], z), v3(sx[i], 0.671, z) }); } r.Net("grille", "grille", G, v3(0, 0, 1), 1.5);
        r.Flat("lamps", "grey", v3(0, 0, 1), 1.6, v3(0.560, 0.645, Zl(0.560)), v3(0.945, 0.645, Zl(0.945)), v3(0.945, yb[6], Zl(0.945)), v3(0.825, yb[5], Zl(0.825)), v3(0.712, yb[4], Zl(0.712)), v3(0.560, yb[3], Zl(0.560)));
        Sh first = null; foreach (double[] c in Eye4) { Sh d = r.Spin("headlamp", "lamp", v3(c[0], c[1], Zl(c[0]) - 0.012), v3(0, 0, 1), 12, true, 2.2, 0, 0.087, 0.034, 0.083, 0.024, 0.070, 0.036, 0.0001); if (first == null) first = d; else d.Of = first; }
        // the housing of the outer lamp folds round to the fender
        V3 f0 = S(nF[0]), f1 = S(nF[1]), f2 = S(nF[2]), f3 = S(nF[3]); r.Net("bezel", "grey", new List<V3[]> { new[] { v3(0.945, yb[6], Zl(0.945)), f0 }, new[] { v3(0.945, St, Zl(0.945)), f1 }, new[] { v3(0.945, 0.645, Zl(0.945)), f2 } }, v3(1, 0, 1), 1.3);
        // the brow: a bright edge from the hood's corner to the tip of the fender and back down to the lamp
        r.Net("brow", "grey", new List<V3[]> { new[] { gapF[6], C[4][0] }, new[] { v3(0.825, 0.877, 2.163), C[5][0] }, new[] { T2(2.135), C[6][0] }, new[] { f0, C[6][1] } }, v3(0.3, -0.3, 1), 1.2); r.Flat("browIn", "grey", v3(0, -1, 0.2), f0, C[6][1], C[6][2]);
        // the shelf under grille and lamps, and the dark hollow between it and the bumper
        var F = new List<V3[]>(); var K = new List<V3[]>(); for (int i = 0; i < 7; i++) { bool g = i < 4; double z = Zl(sx[i]); V3 a = v3(sx[i], g && i < 3 ? 0.671 : 0.645, z), b = v3(sx[i], 0.645, z + 0.034 - 0.024 * Sm(0.3, 0.95, sx[i])), c = v3(sx[i], 0.634, z + 0.030 - 0.024 * Sm(0.3, 0.95, sx[i])); if (i == 3) { F.Add(new[] { v3(sx[i], 0.671, z), b, c }); } F.Add(new[] { a, b, c }); K.Add(new[] { c, v3(sx[i], 0.622, z - 0.030) }); }
        r.Net("shelf", "grey", F, v3(0, 1, 0.6), 1.2);
        // bumper: from the middle round the corner to the wheel
        var B = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0.0, 0.0, 0.414, 0.627 }, new[] { 0.19, -0.003, 0.419, 0.628 }, new[] { 0.45, -0.016, 0.435, 0.632 }, new[] { 0.72, -0.052, 0.436, 0.635 } }) { double x = k[0], o = k[1], y = k[2], t = k[3]; B.Add(new[] { v3(x, t - 0.013, 2.195 + o), v3(x, t - 0.001, 2.285 + o), v3(x, t - 0.030, 2.336 + o), v3(x, t - 0.068, 2.346 + o), v3(x, t - 0.080, 2.326 + o), v3(x, y, 2.300 + o), v3(x, y - 0.007, 2.21 + o) }); }
        B.Add(new[] { v3(0.850, 0.618, 2.115), v3(0.862, 0.630, 2.192), v3(0.868, 0.604, 2.236), v3(0.870, 0.570, 2.244), v3(0.867, 0.557, 2.226), v3(0.852, 0.432, 2.205), v3(0.82, 0.424, 2.12) }); B.Add(new[] { v3(0.905, 0.614, 2.080), v3(0.933, 0.622, 2.135), v3(0.945, 0.601, 2.160), v3(0.947, 0.571, 2.165), v3(0.942, 0.558, 2.150), v3(0.921, 0.424, 2.135), v3(0.87, 0.416, 2.07) });
        B.Add(new[] { v3(0.930, 0.609, 2.030), v3(0.966, 0.608, 2.040), v3(0.980, 0.592, 2.050), v3(0.983, 0.571, 2.050), v3(0.977, 0.559, 2.045), v3(0.950, 0.415, 2.040), v3(0.90, 0.408, 2.00) }); B.Add(new[] { v3(0.940, 0.601, 1.852), v3(0.976, 0.600, 1.850), v3(0.986, 0.586, 1.850), v3(0.987, 0.566, 1.852), v3(0.980, 0.555, 1.853), v3(0.952, 0.409, 1.876), v3(0.90, 0.402, 1.885) });
        r.Net("bumperTop", "bumper", B.ConvertAll(b => new[] { b[0], b[1] }), v3(0, 1, 0)); r.Net("bumperF", "bumper", B.ConvertAll(b => new[] { b[1], b[2], b[3], b[4], b[5], b[6] }), p => v3(p.x * 0.4, 0, 1), 1.3); r.Flat("bumperEnd", "bumper", v3(0, 0, -1), 1, B[7][0], B[7][1], B[7][2], B[7][3], B[7][4], B[7][5], B[7][6]);
        K.Add(new[] { f3, v3(0.90, 0.600, 2.00) }); { var top = new List<V3>(); foreach (var k in K) top.Add(k[0]); r.Zip("hollowF", "dark", top.ToArray(), new[] { B[0][0], B[1][0], B[2][0], B[3][0], B[4][0], B[5][0], B[6][0] }, v3(0, 0.4, 1), 0.7); r.Flat("bezelLow", "dark", v3(0, -1, 0), 0.7, K[6][0], f2, f3); }
        r.Flat("hollowS", "dark", v3(0, 1, 0), 0.7, f3, B[6][0], B[7][0], S(1.862, 0.604));
        { var A = new List<V3[]>(); foreach (var b in B) { V3 k = b[6]; A.Add(new[] { k, v3(Min(k.x, WallX), UnderF(Min(k.z, 2.05)), Min(k.z, 2.05)) }); } r.Net("apron", "under", A, v3(0, -1, 0.2), 0.6); }
        r.Flat("houseF", "under", v3(0, 0.2, -1), 0.6, S(1.848, 0.586), S(1.862, 0.604), B[7][0], B[7][6], v3(WallX, UnderF(1.92), 1.92), v3(WallX, 0.61, 1.87));
    }

    // ------------------------------------------------------------------ back
    public const double FlapX = 0.0745, FlapY0 = 0.694, FlapY1 = 0.857;
    static double Zb(double x) { return -2.832 + 0.010 * Pow(x / 0.655, 2); }      // the painted panel between the lamps
    static readonly V3 Red = new V3(0.773, 0.787, -2.824), RedAxis = new V3(-0.08, 0, -1);      // the round lamps look a little inward
    static void Tail(Pc r, Pc m)
    {
        V3 lc = Red; V3 e1 = S(End[0]), e2 = S(End[1]), e3 = S(End[2]); V3[] O = { gapR[6], v3(0.838, 0.932, -2.848), T2(-2.87), e1, e2, e3, v3(0.880, 0.697, -2.868), v3(0.772, 0.672, -2.850), v3(0.700, 0.672, -2.838), v3(0.655, 0.686, Zb(0.655)), v3(0.655, 0.790, Zb(0.655)), v3(0.655, 0.899, Zb(0.655)) };
        double[] an = { 98, 65, 40, 15, -10, -35, -55, -90, -118, -150, -178, -222 }; var F = new List<V3[]>(); for (int i = 0; i <= 12; i++) { double a = (an[i % 12] - (i == 12 ? 360 : 0)) * PI / 180; F.Add(new[] { lc + v3(0.108 * Cos(a), 0.108 * Sin(a), 0), O[i % 12] }); } r.Net("tunnel", "paint", F, p => v3(lc.x - p.x, lc.y - p.y, -0.4), 1.2);
        r.Spin("tail", "tail", lc, RedAxis, 12, true, 2.2, 0, 0.113, 0.026, 0.106, 0.012, 0.078, 0.024, 0.034, 0.030, 0.0001);
        // the painted panel under the lid; in its middle there is a hole behind a flap: the filler
        F = new List<V3[]>(); foreach (double x in new[] { FlapX, 0.36, 0.655 }) F.Add(new[] { v3(x, x > 0.6 ? 0.899 : 0.905, Zb(x)), v3(x, FlapY1, Zb(x)), v3(x, FlapY0, Zb(x)), v3(x, 0.680, Zb(x)) }); r.Net("band", "trunkface", F, v3(0, 0, -1), 1.3);
        m.Net("bandUp", "trunkface", new List<V3[]> { new[] { v3(-FlapX, 0.905, Zb(FlapX)), v3(-FlapX, FlapY1, Zb(FlapX)) }, new[] { v3(FlapX, 0.905, Zb(FlapX)), v3(FlapX, FlapY1, Zb(FlapX)) } }, v3(0, 0, -1), 1.3); m.Net("bandLow", "trunkface", new List<V3[]> { new[] { v3(-FlapX, FlapY0, Zb(FlapX)), v3(-FlapX, 0.680, Zb(FlapX)) }, new[] { v3(FlapX, FlapY0, Zb(FlapX)), v3(FlapX, 0.680, Zb(FlapX)) } }, v3(0, 0, -1), 1.3);
        { double z = Zb(FlapX), zi = -2.786; V3[] a = { v3(-FlapX, FlapY0, z), v3(FlapX, FlapY0, z), v3(FlapX, FlapY1, z), v3(-FlapX, FlapY1, z) }, b = Array.ConvertAll(a, p => v3(p.x, p.y, zi)); for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; m.Flat("hole" + i, "dark", new[] { v3(0, 1, 0), v3(-1, 0, 0), v3(0, -1, 0), v3(1, 0, 0) }[i], 0.8, a[i], a[j], b[j], b[i]); } m.Flat("holeIn", "dark", v3(0, 0, -1), 0.8, b); m.Spin("cap", "cap", v3(0, 0.772, zi), v3(0, 0.1, -1), 10, true, 2.0, 0, 0.046, 0.026, 0.043, 0.030, 0.0001); }
        // bumper: a bar whose ends rise and fold round to the side in a point
        F = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0.0, 0.0, 0.503, 0.690 }, new[] { 0.19, 0.002, 0.506, 0.690 }, new[] { 0.36, 0.006, 0.527, 0.689 }, new[] { 0.64, 0.018, 0.533, 0.687 } }) { double x = k[0], o = k[1], y = k[2], t = k[3]; F.Add(new[] { v3(x, t - 0.004, -2.832 + 0.010 * Pow(x / 0.655, 2)), v3(x, t, -2.905 + o), v3(x, t - 0.022, -2.966 + o), v3(x, t - 0.046, -2.980 + o), v3(x, t - 0.064, -2.964 + o), v3(x, y, -2.935 + o), v3(x, y - 0.006, -2.85 + o) }); }
        F.Add(new[] { v3(0.772, 0.672, -2.850), v3(0.780, 0.688, -2.911), v3(0.785, 0.684, -2.942), v3(0.787, 0.668, -2.951), v3(0.787, 0.645, -2.942), v3(0.780, 0.533, -2.908), v3(0.76, 0.525, -2.83) }); F.Add(new[] { v3(0.880, 0.697, -2.868), v3(0.880, 0.713, -2.904), v3(0.884, 0.712, -2.920), v3(0.886, 0.700, -2.925), v3(0.886, 0.675, -2.921), v3(0.878, 0.530, -2.876), v3(0.86, 0.522, -2.81) });
        V3 t1 = v3(0.944, 0.724, -2.888), t2 = v3(0.946, 0.717, -2.894), t3 = v3(0.948, 0.672, -2.891), p1 = v3(0.948, 0.700, -2.896), p2 = v3(1.003, 0.607, -2.766), p3 = v3(0.962, 0.491, -2.750), p4 = v3(0.938, 0.512, -2.834); F.Add(new[] { e3, t1, t2, p1, t3, p4, v3(0.925, 0.500, -2.785) });
        r.Net("bumperR", "bumper", F, p => v3(p.x * 0.3, 0, -1), 1.3); r.Flat("finSide", "bumper", v3(1, 0, 0), 1.3, e3, t1, t2, p1, t3, p4, p3, p2); r.Net("finFront", "bumper", new List<V3[]> { new[] { e3, e3 + v3(-0.004, -0.002, 0.002) }, new[] { p2, S(End[3]) }, new[] { p3, S(End[4]) } }, v3(0, 0.5, 1)); r.Flat("finLow", "bumper", v3(0, -1, 0), p3, p4, v3(0.925, 0.500, -2.785), S(End[4]));
        m.Box("plateR", "plate", v3(0, 0.560, -2.968), v3(0.305, 0.152, 0.014), v3(-10, 0, 0), "f", 1.7); r.Rod("exhaust", "under", 0.026, 6, 0.700, 0.470, -2.60, 0.705, 0.478, -2.925);
        // what closes the tail below, behind the bumper
        r.Net("panLow", "under", new List<V3[]> { new[] { v3(0, 0.497, -2.850), v3(0, UnderR(-2.750), -2.750) }, new[] { v3(0.36, 0.521, -2.844), v3(0.36, UnderR(-2.750), -2.750) }, new[] { v3(0.64, 0.527, -2.832), v3(0.60, UnderR(-2.750), -2.750) }, new[] { v3(0.86, 0.522, -2.81), v3(0.80, 0.452, -2.750) }, new[] { v3(0.925, 0.500, -2.785), S(End[4]) } }, v3(0, -1, -0.4), 0.6);
    }

    // ------------------------------------------------------------------ engine bay, floor
    static void Bay(Pc r, Pc m)
    {
        var B = new List<V3[]>(); foreach (double[] k in new[] { new[] { WallF, 0.762, 1.030 }, new[] { 1.00, 0.764, 1.020 }, new[] { 1.50, 0.754, 0.989 }, new[] { 1.90, 0.742, 0.956 }, new[] { 2.05, 0.730, 0.930 } }) { double top = 0.775; B.Add(new[] { v3(k[1] + 0.004, k[2] - 0.032, k[0]), v3(k[1] - 0.036, k[2] - 0.044, k[0]), v3(WallX + 0.050, top, k[0]), v3(WallX - 0.006, top - 0.028, k[0]), v3(WallX - 0.006, Floor(k[0]) - 0.003, k[0]) }); }
        B.Add(new[] { v3(0.714, 0.866, 2.170), v3(0.690, 0.862, 2.165), v3(WallX + 0.050, 0.775, 2.150), v3(WallX - 0.006, 0.747, 2.140), v3(WallX - 0.006, Floor(WallR) - 0.003, 2.120) });      // up to the lamps: no daylight beside the support
        r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8); { var E = new List<V3[]>(); for (int i = 0; i < 7; i++) E.Add(new[] { gapF[i], gapF[i] + v3(-0.002, i < 5 ? -0.036 : i == 5 ? -0.034 : -0.026, 0) }); r.Net("flange", "bay", E, v3(-1, 0, 0), 0.7); }
        m.Net("firewall", "bay", Wide(uW, u => { double a = At(kx, u) / 0.7610, x = At(kx, u), y = 1.041 - 0.011 * Pow(a, 2.4) - 0.034, z = 0.965 - 0.130 * a * a - 0.006; return new[] { v3(Min(x, 0.70), 0.255, WallF), v3(x, 0.920, WallF), v3(x, y - 0.012, z - 0.022), v3(x, y, z + 0.004) }; }), v3(0, 0.2, 1), 0.8);
        B = new List<V3[]>(); foreach (double x in new[] { 0, 0.20, 0.40, 0.560, 0.7120 }) { double z = WallR - 0.050 * (x / 0.75); B.Add(new[] { v3(x, Floor(WallR) - 0.003, z), v3(x, 0.866, z), v3(x, x > 0.7 ? 0.866 : L(0, 0.868, 0.560, 0.865)(x), Zl(x) + (x > 0.7 ? 0.012 : 0.006)) }); } r.Net("support", "bay", B, v3(0, 0.4, -1), 0.8);
        V3 dn = v3(0, -1, 0); B = new List<V3[]>(); foreach (double z in new[] { WallF, 1.50, 2.05, 2.12 }) B.Add(new[] { v3(0, Floor(z), z), v3(WallX, Floor(z), z) }); r.Net("bayFloor", "bay", B, v3(0, 1, 0), 0.5);
        r.Flat("under1", "under", dn, 0.7, v3(0, 0.25, 0.970), v3(WallX, 0.25, 0.970), v3(0.79, 0.275, 0.970), v3(0.79, 0.275, -1.055), v3(0.60, 0.25, -1.055), v3(0, 0.25, -1.055)); r.Flat("riseF", "under", v3(0, 0, 1), 0.6, v3(WallX, 0.25, 0.970), v3(0.79, 0.275, 0.970), S(0.970, 0.300)); B = new List<V3[]>(); foreach (double z in new[] { 0.970, 1.50, 2.05 }) B.Add(new[] { v3(0, UnderF(z), z), v3(WallX, UnderF(z), z) }); r.Net("under2", "under", B, dn, 0.7); r.Flat("under3", "under", dn, 0.7, v3(0, 0.30, -1.055), v3(0.60, 0.30, -1.055), v3(0.60, UnderR(-2.750), -2.750), v3(0, UnderR(-2.750), -2.750)); r.Flat("riseR", "under", v3(0, 0, -1), 0.5, v3(0, 0.25, -1.055), v3(0.60, 0.25, -1.055), v3(0.79, 0.275, -1.055), S(-1.055, 0.300), v3(0.60, 0.30, -1.055), v3(0, 0.30, -1.055));
    }

    // ------------------------------------------------------------------ doors
    /// <summary>The inner side of door and rear side panel: height and half-width.</summary>
    static readonly double[] cy6 = { 0.350, 0.415, 0.640, 0.830, 1.042, Belt }, cx6 = { 0.846, 0.820, 0.812, 0.808, 0.805, 0.807 };
    static void Doors()
    {
        var f = new Pc("doorR"); var o = new List<V2>(Post(Df)); V2[] a = Post(Df), b = Post(Dr); for (int i = 4; i >= 0; i--) o.Add(b[i]); f.Face("door", "paint", o, new List<List<V2>> { Ln(a[1], b[1]), Ln(a[2], b[2]), Ln(a[3], b[3]) }, S, v3(1, 0.1, 0)).Soft = 14;
        f.Zip("beltD", "paint", new[] { T2(Df), T2(Dr) }, new[] { bF, Fr(0.572, Belt), Fr(0.480, Belt), Fr(Dr, Belt) }, v3(0.7, 1, 0));
        // the post of the small front window
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.016 : 0.020; f.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.3 * k, 0), Fr(0.312, Belt - 0.002, dv), Fr(0.292, Belt - 0.002, dv), Fr(0.232, 1.345, dv), Fr(0.252, 1.330, dv)); }
        // inside: a card with its armrest and the cranks
        var C = new List<V3[]>(); foreach (int k in new[] { 0, 1 }) { double[] z = k == 0 ? new[] { 0.655, 0.655, 0.655, 0.655, 0.630, 0.560 } : new[] { Dr, Dr, Dr, Dr, Dr, Dr }; var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = v3(cx6[j], cy6[j], z[j]); C.Add(l); } C[0][5] = InA()[0]; f.Net("card", "card", C, v3(-1, 0, 0), 1.2);
        f.Zip("cardTop", "dark", new[] { Fr(0.572, Belt), Fr(0.480, Belt), Fr(Dr, Belt) }, new[] { InA()[0], Fr(Dr, Belt, 0.050) }, v3(0, 1, 0));
        f.Box("arm", "vinyl", v3(0.778, 0.700, -0.140), v3(0.066, 0.050, 0.400), v3(0, 0, 0), "r"); f.Box("crank", "grey", v3(0.796, 0.735, 0.300), v3(0.022, 0.085, 0.022), v3(24, 0, 0), "r"); f.Box("opener", "grey", v3(0.796, 0.840, 0.210), v3(0.022, 0.024, 0.080), v3(0, 0, 0), "r");
        // the handle; the square mirror sits on the driver's door only
        f.Box("handle", "grey", v3(0.972, 0.892, -0.345), v3(0.030, 0.022, 0.165), v3(0, 0, -20), "l", 1.3); Low["doorR"] = f; Pc dl = Low["doorL"] = f.Other("doorL");
        dl.Box("mirror", "grey", v3(-0.985, 1.085, 0.610), v3(0.135, 0.088, 0.030), v3(-4, -10, 0), "b", 1.2, 0.94); V3 c = v3(-0.985, 1.085, 0.6095); { Func<double, double, V3> g = (x, y) => { double t = -10 * PI / 180, lz2 = -0.0155; return c + v3(x * Cos(t) + lz2 * Sin(t), y, -x * Sin(t) + lz2 * Cos(t)); }; dl.Flat("mirrorB", "glassy", v3(0, 0, -1), 1.6, g(-0.066, -0.043), g(0.066, -0.043), g(0.062, 0.043), g(-0.062, 0.043)); }
        dl.Rod("mirrorArm", "grey", 0.008, 4, -0.985, 1.050, 0.612, -0.905, 0.985, 0.640);
    }

    // ------------------------------------------------------------------ hood and lid of the trunk
    static void Lids()
    {
        V3 up = v3(0, 1, 0), dn = v3(0, -1, 0); var h = new Pc("hood"); Func<double, V3> fold1 = a => HoodP(6, a) + v3(0, -0.020, -0.002), fold2 = a => HoodP(6, a) + v3(0, -0.022, -0.045);
        h.Net("hood", "paint", Wide(ha, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = HoodP(k, a); return l; }), up).Way(0); h.Net("lip", "grey", Wide(ha, a => new[] { HoodP(6, a), fold1(a), fold2(a) }), v3(0, -0.5, 1), 1.2);
        Func<int, double, V3> hu = (k, a) => { V3 p = HoodP(k, a); return v3(p.x * 0.965, p.y - 0.030, p.z + (k == 0 ? 0.026 : 0)); }; double[] al = { 0, 0.60, 1 }; h.Net("hoodIn", "hoodin", Wide(al, a => new[] { hu(0, a), hu(1, a), hu(2, a), hu(3, a), hu(4, a) }), dn, 0.8).Way(0); h.Zip("hoodInF", "hoodin", Row(al, a => hu(4, a)), Row(ha, fold2), dn, 0.8);
        Action<Pc, V3[], V3[], V3> rim = (p, x, y, to) => p.Zip(p.Name + "Rim", "dark", x, y, to, 0.6); { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(HoodP(0, ha[i]))); for (int i = 0; i < 4; i++) t.Add(HoodP(0, ha[i])); rim(h, t.ToArray(), new[] { M(hu(0, 1)), M(hu(0, 0.60)), hu(0, 0), hu(0, 0.60), hu(0, 1) }, v3(0, 0, -1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(h, new[] { w(HoodP(0, 1)), w(HoodP(1, 1)), w(HoodP(2, 1)), w(HoodP(3, 1)), w(HoodP(4, 1)), w(HoodP(5, 1)), w(HoodP(6, 1)), w(fold1(1)) }, new[] { w(hu(0, 1)), w(hu(1, 1)), w(hu(2, 1)), w(hu(3, 1)), w(hu(4, 1)), w(fold2(1)) }, v3(s, 0, 0)); } }
        Low["hood"] = h;
        // the lid ends in a broad bright strip
        var d = new Pc("trunk"); Func<double, V3> e1 = a => LidP(6, a) + v3(0, -0.034, -0.002), e2 = a => LidP(6, a) + v3(0, -0.037, 0.050); d.Net("trunk", "paint", Wide(ta, a => { var l = new V3[7]; for (int k = 0; k < 7; k++) l[k] = LidP(k, a); return l; }), up).Way(0); d.Net("trunkLip", "grey", Wide(ta, a => new[] { LidP(6, a), e1(a), e2(a) }), v3(0, -0.3, -1), 1.2);
        Func<int, double, V3> du = (k, a) => { V3 p = LidP(k, a); return v3(p.x * 0.965, p.y - 0.028, p.z - (k == 0 ? 0.026 : 0)); }; double[] tl = { 0, 0.83, 1 }; d.Net("trunkIn", "hoodin", Wide(tl, a => new[] { du(0, a), du(2, a), du(4, a) }), dn, 0.8).Way(0); d.Zip("trunkInB", "hoodin", Row(tl, a => du(4, a)), Row(ta, e2), dn, 0.8);
        { var t = new List<V3>(); for (int i = 3; i > 0; i--) t.Add(M(LidP(0, ta[i]))); for (int i = 0; i < 4; i++) t.Add(LidP(0, ta[i])); rim(d, t.ToArray(), new[] { M(du(0, 1)), M(du(0, 0.83)), du(0, 0), du(0, 0.83), du(0, 1) }, v3(0, 0, 1)); foreach (int s in new[] { 1, -1 }) { Func<V3, V3> w = p => s > 0 ? p : M(p); rim(d, new[] { w(LidP(0, 1)), w(LidP(1, 1)), w(LidP(2, 1)), w(LidP(3, 1)), w(LidP(4, 1)), w(LidP(5, 1)), w(LidP(6, 1)), w(e1(1)) }, new[] { w(du(0, 1)), w(du(2, 1)), w(du(4, 1)), w(e2(1)) }, v3(s, 0, 0)); } } Low["trunk"] = d;

        // the trunk itself: a bowl with a flat floor, and the spare wheel
        var b = new Pc("bowl"); const double fl = 0.47; V3[] ring = { LidP(0, 0) + v3(0, 0, 0.006), LidP(0, 0.50) + v3(0, 0, 0.006), LidP(0, 0.83) + v3(0, 0, 0.006), gapR[0], gapR[1], gapR[2], gapR[3], gapR[4] }; var B = new List<V3[]>();
        for (int i = 0; i < ring.Length; i++) { V3 p = ring[i]; bool fr = i < 3; double z = fr ? -1.70 : i == 3 ? -1.70 : p.z, x = fr ? p.x * 0.90 : 0.590; B.Add(new[] { i > 2 ? p : p + v3(0, -0.034, 0.003), v3(fr ? p.x : p.x - 0.035, p.y - 0.060, fr ? p.z + 0.015 : i == 3 ? p.z + 0.012 : p.z), v3(x, 0.74, z), v3(x, fl, z) }); }
        B.Add(new[] { gapR[5], v3(0.740, 0.900, -2.755), v3(0.640, 0.74, -2.745), v3(0.630, fl, -2.745) }); B.Add(new[] { gapR[6], v3(0.735, 0.880, -2.775), v3(0.660, 0.74, -2.765), v3(0.650, fl, -2.765) }); b.Net("bowl", "bowl", B, p => v3(0.2 - p.x, 0, -2.3 - p.z), 0.7);
        B = new List<V3[]>(); foreach (double x in new[] { 0, FlapX, 0.36, 0.655, 0.773 }) { bool c = x > 0.7; double y = c ? 0.931 : x > 0.6 ? 0.899 : 0.905, z = c ? -2.819 : Zb(x); B.Add(new[] { v3(x, y, z), v3(c ? 0.735 : x, y - (c ? 0.051 : 0.004), c ? -2.775 : z + 0.052), v3(c ? 0.660 : x, 0.74, c ? -2.765 : -2.745), v3(c ? 0.650 : Min(x, 0.60), fl, c ? -2.765 : -2.745) }); } b.Net("bowlBack", "bowl", B, v3(0, 0.2, 1), 0.7); b.Flat("bowlFloor", "bowl", up, 0.6, v3(0, fl, -1.70), v3(0.590, fl, -1.70), v3(0.590, fl, -2.72), v3(0.630, fl, -2.745), v3(0.650, fl, -2.765), v3(0.60, fl, -2.745), v3(0, fl, -2.745));
        Pc y0 = Low["body"]; y0.Put(b); y0.Put(b.Other("bowlL")); V3 c0 = v3(0.17, fl, -2.22); y0.Spin("spare", "rubber", c0, up, 12, false, 0.6, 0.0, 0.30, 0.03, 0.335, 0.14, 0.335, 0.18, 0.28); y0.Spin("spareTop", "wheel", c0, up, 12, true, 0.6, 0.18, 0.28, 0.165, 0.205, 0.115, 0.185, 0.135, 0.07, 0.135, 0.0001);
    }

    // ------------------------------------------------------------------ inside
    // the dashboard's face, from the edge of the padded top to the edge below: z, y
    public static readonly double[] DashZY = { 0.520, 1.050, 0.462, 1.044, 0.446, 1.022, 0.470, 1.010, 0.482, 0.930, 0.464, 0.922, 0.460, 0.862, 0.474, 0.850, 0.500, 0.815, 0.620, 0.800 };
    /// <summary>The two round gauges sit in short tubes beside the long window of the speedometer.</summary>
    public const double TubeL = -0.632, TubeR = -0.186, TubeY = 0.968, TubeRad = 0.041; static double Zface(double y) { return 0.470 + (1.010 - y) / 0.080 * 0.012; }
    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0);
        m.Net("floor", "carpet", new List<V3[]> { new[] { v3(-0.785, 0.300, -1.10), v3(0, 0.335, -1.10), v3(0.785, 0.300, -1.10) }, new[] { v3(-0.785, 0.300, 0.38), v3(0, 0.345, 0.38), v3(0.785, 0.300, 0.38) }, new[] { v3(-0.785, 0.420, 0.61), v3(0, 0.460, 0.61), v3(0.785, 0.420, 0.61) }, new[] { v3(-0.785, 0.880, 0.735), v3(0, 0.880, 0.735), v3(0.785, 0.880, 0.735) } }, up, 0.7);
        V3[] w = InA(); r.Flat("kick", "card", into, 0.8, v3(0.785, 0.516, 0.640), v3(0.8164, 0.516, 0.655), v3(0.812, 0.640, 0.655), v3(0.808, 0.830, 0.655), v3(0.805, 1.042, 0.630), w[0], v3(0.796, 1.050, 0.60), v3(0.794, 1.040, 0.66), v3(0.785, 0.960, 0.725), v3(0.785, 0.880, 0.735)); r.Net("sillIn", "carpet", new List<V3[]> { new[] { v3(0.785, 0.516, 0.640), v3(0.8164, 0.516, 0.655) }, new[] { v3(0.785, 0.420, 0.610), v3(0.820, 0.415, 0.640) }, new[] { v3(0.785, 0.300, 0.380), v3(0.846, 0.350, 0.400) }, new[] { v3(0.785, 0.300, -1.08), v3(0.846, 0.350, -1.06) } }, v3(-0.4, 1, 0), 0.6);
        // dashboard: the same section from side to side, the bright strip and the radio are painted
        Func<double, V3[]> sec = x => { var l = new List<V3>(); for (int i = 0; i < DashZY.Length; i += 2) l.Add(v3(x, DashZY[i + 1], DashZY[i])); return l.ToArray(); };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.803, -0.40, 0, 0.40, 0.803 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.6).Soft = 30; m.Zip("dashTop", "dash", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), v3(0, 1, 0)).Soft = 30;
        Sh one = null; foreach (double x in new[] { TubeL, TubeR }) { Sh t = m.Spin("tube", "dash", v3(x, TubeY, Zface(TubeY) + 0.004), v3(0, 0, -1), 12, false, 1.2, 0, TubeRad + 0.006, 0.040, TubeRad + 0.004, 0.041, TubeRad - 0.002, 0.006, TubeRad - 0.004); if (one == null) one = t; else t.Of = one; }
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.040, c1 = SteerAt + ax * 0.24; m.Rod("column", "dash", 0.034, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z);
        m.Box("unit", "dash", v3(0.075, 0.765, 0.480), v3(0.420, 0.066, 0.110), v3(0, 0, 0), "f", 1.5);      // the cooler that hung under many dashboards
        // two small pedals and a long one, the mirror
        m.Box("clutch", "rubber", v3(-0.520, 0.455, 0.545), v3(0.070, 0.058, 0.018), v3(30, 0, 0)); m.Box("brake", "rubber", v3(-0.400, 0.455, 0.545), v3(0.070, 0.058, 0.018), v3(30, 0, 0)); m.Box("brakeArm", "dark", v3(-0.400, 0.510, 0.590), v3(0.020, 0.110, 0.014), v3(36, 0, 0), "fb"); m.Box("clutchArm", "dark", v3(-0.520, 0.510, 0.590), v3(0.020, 0.110, 0.014), v3(36, 0, 0), "fb"); m.Box("gas", "rubber", v3(-0.250, 0.455, 0.575), v3(0.050, 0.230, 0.014), v3(32, 0, 0));
        m.Box("mirrorIn", "dark", v3(0, 1.360, 0.300), v3(0.215, 0.054, 0.020), v3(-8, 16, 0), "", 1.3); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.366, 0.308, 0, 1.412, 0.330);
        // console between the seats with the gear lever, and its box with the padded lid
        { double[][] k = { new[] { 0.480, 0.360, 0.660 }, new[] { 0.330, 0.360, 0.462 }, new[] { 0.000, 0.350, 0.448 }, new[] { -0.040, 0.350, 0.545 }, new[] { -0.330, 0.345, 0.550 }, new[] { -0.350, 0.345, 0.520 } }; var P = new List<V3[]>(); foreach (double[] c in k) P.Add(new[] { v3(-0.118, c[1] - 0.03, c[0]), v3(-0.108, c[2], c[0]), v3(0.108, c[2], c[0]), v3(0.118, c[1] - 0.03, c[0]) }); m.Net("console", "vinyl", P, p => v3(p.x, 0.3, 0), 1.1); m.Flat("consoleB", "vinyl", v3(0, 0, -1), 0.7, P[5]); }
        m.Rod("lever", "grey", 0.008, 4, 0.000, 0.445, 0.200, 0.000, 0.560, 0.178, 0.000, 0.668, 0.130); m.Spin("knob", "knob", v3(0, 0.662, 0.1325), v3(0, 0.91, -0.41), 6, false, 1.2, -0.004, 0.010, 0.012, 0.022, 0.030, 0.020, 0.042, 0.0001);
        Seats(m);
        // lining: every piece ends at the very corners of the outer sheets, so nothing shines through
        double[] cw = { 0, 0.42, 0.78, 1 }; Func<double, double, V3> cl = (u, z) => { if (u > 0.99 && z > Step) { int k = Top0; while (k < Last - 1 && w[k + 1].z > z) k++; V3 e = Mix(w[k], w[k + 1], Max(0, Min(1, (w[k].z - z) / (w[k].z - w[k + 1].z)))); return v3(e.x - 0.010, e.y - 0.014, z); } V3 p = RoofP(u, z); return v3(p.x * 0.925, p.y - 0.030 + 0.010 * u, z); }; Func<double, V3> cf = u => { V3 p = Shield(u, 1); return v3(p.x * 0.935, p.y - 0.030 + 0.006 * u, p.z - 0.045); }, cb = u => { V3 p = RoofB(u); return v3(p.x * 0.96, p.y - 0.036, p.z + 0.060 - 0.010 * u); };
        m.Net("ceiling", "cloth", Wide(cw, u => new[] { cf(u), cl(u, 0.02), cl(u, Dr), cl(u, -0.70), cl(u, Step), cb(u) }), dn, 0.6); { var a = new List<V3>(); for (int k = Top0; k <= Top1; k++) a.Add(w[k]); r.Zip("railIn", "cloth", new[] { cf(1), cl(1, 0.02), cl(1, Dr), cl(1, -0.70) }, a.ToArray(), v3(-1, -0.7, 0), 0.6); }
        { var P = new List<V3[]>(); for (int i = 0; i < 5; i++) P.Add(new[] { Shield(1, tA[i]), w[i] }); r.Net("pillarA", "vinyl", P, v3(-1, 0, -0.6), 0.7); r.Flat("pillarA2", "vinyl", v3(-1, -1, -0.3), 0.6, Shield(1, 1), w[4], cf(1)); } m.Net("header", "cloth", Wide(cw, u => new[] { cf(u), Shield(u, 1) }), v3(0, -1, -0.5), 0.6);
        r.Flat("dashEnd", "dash", v3(-1, 0.6, -0.4), 0.7, Shield(1, 0), w[0], v3(0.803, DashZY[1], DashZY[0]));
        // beside the rear seat: the panel under the pane, the wheel house, the slanted post, the shelf
        var Q = new List<V3[]>(); foreach (double z in new[] { Dr, -1.060 }) { var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = v3(cx6[j], cy6[j], z); Q.Add(l); } r.Net("sidePanel", "card", Q, into, 1.1);
        V3 h0 = v3(0.810, 0.735, -1.060), h1 = v3(0.700, 0.735, -1.260), h2 = v3(0.665, 0.735, -1.470), j1 = v3(0.585, 0.722, -1.080), j2 = v3(0.585, 0.722, -1.470), k0 = v3(0.805, 1.042, -1.060), k1 = v3(0.807, Belt, -1.060), k2 = v3(0.700, 1.010, -1.270), k3 = v3(0.665, 0.985, -1.470);      // over the wheel, whose top is at 0.704
        r.Flat("sideR", "vinyl", v3(-1, 0, 0.3), 0.8, h0, v3(0.808, 0.830, -1.060), k0, k2, h1); r.Flat("sideR2", "vinyl", v3(-1, 0, 0), 0.8, h1, k2, k3, h2); r.Net("sideLow", "vinyl", new List<V3[]> { new[] { v3(0.846, 0.350, -1.060), v3(0.820, 0.415, -1.060), v3(0.812, 0.640, -1.060), h0 }, new[] { v3(0.585, 0.300, -1.080), v3(0.585, 0.415, -1.080), v3(0.585, 0.640, -1.080), j1 }, new[] { v3(0.585, 0.300, -1.470), v3(0.585, 0.415, -1.470), v3(0.585, 0.640, -1.470), j2 } }, p => v3(-1, 0, 0.6), 0.7); r.Flat("sideStep", "vinyl", up, 0.7, h0, h1, h2, j2, j1);
        r.Zip("cardTopR", "dark", new[] { Fr(Dr, Belt), Fr(-1.166, Belt), Fr(-1.245, Belt) }, new[] { Fr(Dr, Belt, 0.050), k1, w[Last] }, up); r.Flat("ledge", "vinyl", v3(-0.4, 1, 0), 0.7, k0, k1, w[Last], Back(1, 0), k3, k2);
        r.Net("shelfR", "vinyl", new List<V3[]> { new[] { k3, v3(0.480, 0.980, -1.470) }, new[] { Back(1, 0), Back(0.70, 0) } }, v3(0, 1, 0.3), 0.6); m.Net("shelf", "vinyl", Wide(new[] { 0, 0.35, 0.70 }, u => new[] { v3(0.480 * u / 0.70, 0.980, -1.470), Back(u, 0) }), v3(0, 1, 0.3), 0.6); m.Flat("wall", "vinyl", v3(0, 0, 1), 0.4, v3(-0.70, 0.30, -1.467), v3(0.70, 0.30, -1.467), v3(0.70, 0.985, -1.467), v3(-0.70, 0.985, -1.467));
        r.Flat("pillarC", "vinyl", into, 0.7, w[Top1], w[10], w[11], w[12], w[Last], Back(1, 0), Back(1, 0.30), Back(1, 0.70), Back(1, 1), cb(1), cl(1, Step), cl(1, -0.70)); m.Zip("headerR", "cloth", Row(cw, cb), Row(uW, u => Back(u, 1)), v3(0, -1, 0.4), 0.6); m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, 0.460 + (y - 0.862) / 0.060 * 0.004 + off); V3[] fr = { at(0.300, 0.866, -0.004), at(0.735, 0.866, -0.004), at(0.735, 0.917, -0.004), at(0.300, 0.917, -0.004) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.012)); gl.Flat("glove", "strip", v3(0, 0, -1), 1.6, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dark", l, p => v3(p.x - 0.5175, p.y - 0.8915, 0), 0.7); } gl.Box("latch", "grey", at(0.330, 0.892, -0.007), v3(0.018, 0.018, 0.012), v3(0, 0, 0), "f"); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.125, 1.376, 0.205), b = v3(0.600, 1.340, 0.140); vi.Box("visor", "cloth", (a + b) * 0.5, v3(0.480, 0.014, 0.125), v3(-4, 7.7, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }

    static void Seats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends
        Action<string, double[], double[], double, double> pad = (name, zy, xs, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            Sh s0 = null, l0 = null, r0 = null; for (int i = 0; i + 1 < xs.Length; i += 2) { double x0 = xs[i], x1 = xs[i + 1]; var P = new List<V3[]> { row(x0, small), row(x0 + round, 1), row(x1 - round, 1), row(x1, small) }; Sh a = m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90), b = m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]), c = m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]); if (s0 == null) { s0 = a; l0 = b; r0 = c; } else { a.Of = s0; b.Of = l0; c.Of = r0; } }
        };
        double[] two = { -0.700, -0.150, 0.150, 0.700 }; pad("seatF", new[] { -0.400, 0.37, -0.400, 0.50, -0.360, 0.555, -0.02, 0.585, 0.17, 0.595, 0.250, 0.550, 0.240, 0.45, 0.200, 0.37 }, two, 0.06, 0.78); pad("backF", new[] { -0.360, 0.48, -0.305, 0.545, -0.340, 0.72, -0.405, 0.970, -0.445, 1.028, -0.500, 1.010, -0.500, 0.72, -0.480, 0.48 }, two, 0.075, 0.74); foreach (int s in new[] { -1, 1 }) m.Box("seatBase", "dark", v3(0.425 * s, 0.335, -0.09), v3(0.46, 0.075, 0.48), v3(0, 0, 0), "ud", 0.6);
        double[] rear = { -0.655, -0.012, 0.012, 0.655 }; pad("seatR", new[] { -1.44, 0.44, -1.43, 0.505, -1.10, 0.545, -0.93, 0.550, -0.865, 0.500, -0.885, 0.32 }, rear, 0.055, 0.80); pad("backR", new[] { -1.445, 0.46, -1.370, 0.53, -1.400, 0.76, -1.430, 0.940, -1.455, 0.985, -1.490, 0.965 }, rear, 0.055, 0.80);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a thin black ring, two spokes that rise a little and one below
        var w = new Pc("steering"); const int n = 16, k = 5; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = 0.205 + 0.0118 * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), 0.0118 * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * 0.205, p.y / c * 0.205, 0); }, 1.4);
        foreach (double deg in new[] { 14.0, 166.0, 270.0 })
        {
            double c = Cos(deg * PI / 180), s = Sin(deg * PI / 180); Func<double, double, double, V3> t = (x, y, z) => v3(x * c - y * s, x * s + y * c, z); V3 side = t(0, 1, 0), other = t(0, -1, 0);
            w.Flat("spoke", "spoke", v3(0, 0, 1), 1.4, t(0.028, 0.020, 0.014), t(0.12, 0.012, 0.008), t(0.199, 0.011, 0), t(0.199, -0.011, 0), t(0.12, -0.012, 0.008), t(0.028, -0.020, 0.014)); w.Flat("spokeB", "spoke", v3(0, 0, -1), 0.7, t(0.028, 0.020, 0), t(0.12, 0.012, -0.006), t(0.199, 0.011, -0.009), t(0.199, -0.011, -0.009), t(0.12, -0.012, -0.006), t(0.028, -0.020, 0));
            w.Net("spokeE", "spoke", new List<V3[]> { new[] { t(0.028, -0.020, 0.014), t(0.028, -0.020, 0) }, new[] { t(0.12, -0.012, 0.008), t(0.12, -0.012, -0.006) }, new[] { t(0.199, -0.011, 0), t(0.199, -0.011, -0.009) } }, other, 0.7); w.Net("spokeU", "spoke", new List<V3[]> { new[] { t(0.028, 0.020, 0.014), t(0.028, 0.020, 0) }, new[] { t(0.12, 0.012, 0.008), t(0.12, 0.012, -0.006) }, new[] { t(0.199, 0.011, 0), t(0.199, 0.011, -0.009) } }, side, 0.7);
        }
        { var h = new List<double>(); for (int i = 0; i <= 8; i++) { double a = (166 + 26 * i) * PI / 180; h.Add(0.146 * Cos(a)); h.Add(0.146 * Sin(a)); h.Add(0.013); } w.Rod("horn", "spoke", 0.0042, 3, h.ToArray()); }
        w.Spin("hub", "hub", v3(0, 0, 0.010), v3(0, 0, 1), 10, true, 1.8, 0, 0.042, 0.012, 0.040, 0.020, 0.028, 0.022, 0.0001); w.Spin("hubB", "dash", v3(0, 0, 0.012), v3(0, 0, -1), 10, false, 0.8, 0, 0.042, 0.050, 0.038);
        V3 f = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + f * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: grey steel with a plain cap
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.9, 0.094, 0.352, 0.104, 0.290, 0.096, 0.206, 0.080, 0.192, 0.070, 0.150, 0.092, 0.132, 0.110, 0.080, 0.114, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.094, 0.352, 0.094, 0.352); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.7, 0.094, 0.352, 0.102, 0.260, 0.030, 0.190, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        Action<string, Func<double, double, V3>, V3> wide = (n, f, to) => { var p = new Pc(n) { Glass = true, Soft = 60 }; p.Net(n, "glass", Wide(uW, u => new[] { f(u, -0.014), f(u, 0.5), f(u, 1.014) }), to); Low[n] = p; };
        wide("glass_front", (u, v) => Shield(u, v) + v3(u > 0.9 ? 0.006 : 0, -0.003, -0.003), v3(0, 0.4, 1)); wide("glass_rear", (u, v) => Back(u, v) + v3(u > 0.9 ? 0.004 : 0, -0.003, u > 0.9 ? 0.006 : 0.003), v3(0, 0.5, -1));
        // side windows: between both edges of the rail; door and rear pane meet without a post
        Func<int, V2> mid = i => q(dA[i * 2] * 0.45 + iA[i * 2] * 0.55, dA[i * 2 + 1] * 0.45 + iA[i * 2 + 1] * 0.55); Func<V2, V3> pane = p => Fr(p.x, p.y, 0.019); var o = Ln(q(0.500, 1.040)); for (int i = 0; i <= Mid; i++) o.Add(mid(i)); o.Add(q(Dr, 1.040)); var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; g.Face("glass_door", "glass", o, null, pane, v3(1, 0.4, 0));
        o = Ln(q(Dr, 1.040)); for (int i = Mid; i <= Last; i++) o.Add(mid(i)); o.Add(q(-1.215, 1.040)); var h = new Pc("glass_quarterR") { Glass = true, Soft = 60 }; h.Face("glass_quarter", "glass", o, null, pane, v3(1, 0.4, 0)); Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL"); Low["glass_quarterR"] = h; Low["glass_quarterL"] = h.Other("glass_quarterL");
        // the flap of the filler: the middle of the bright panel between the lamps
        var fu = new Pc("fuel"); double z0 = Zb(FlapX) - 0.003, x0 = FlapX - 0.003, y0 = FlapY0 + 0.003, y1 = FlapY1 - 0.003; V3[] a4 = { v3(-x0, y0, z0), v3(x0, y0, z0), v3(x0, y1, z0), v3(-x0, y1, z0) }, b4 = Array.ConvertAll(a4, p => p + v3(0, 0, 0.007)); fu.Flat("fuel", "trunkface", v3(0, 0, -1), 1.3, a4); fu.Flat("fuelIn", "dark", v3(0, 0, 1), 0.8, b4); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { a4[i % 4], b4[i % 4] }); V3 c = (a4[0] + a4[2]) * 0.5; fu.Net("fuelRim", "dark", l, p => v3(p.x - c.x, p.y - c.y, 0), 0.6); } Low["fuel"] = fu;
    }

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    // the picture of the gauges, 1024 x 512: the long window of the speedometer on top, the two round ones and the clock under it (real metres)
    public const double WinX0 = -0.580, WinX1 = -0.238, WinY0 = 0.940, WinY1 = 0.996, DashDpm = 1024 / 0.390, RoundR = 0.036, ClockX = 0.216, ClockY = 0.892, ClockR = 0.023; public const int DashW = 1024, DashH = 512, RoundTop = 170;
    static void Loosen()
    {
        Loose["snow_hood"] = Cad.SnowOn(HoodAt, -1, (u, v) => { double k = u * 2 - 1, x = 0.700 * k, a = Abs(x) / 0.745, z0 = 1.000 - 0.110 * a * a, z1 = 2.195 - 0.050 * Pow(a, 1.5); return new V2(x, z0 + (z1 - z0) * v); }, 1.4, 1.2, 7, 6, 0.055, 3); Loose["snow_trunk"] = Cad.SnowOn(DeckAt, -1, (u, v) => { double x = (u * 2 - 1) * 0.720, a = Abs(x) / 0.774, z0 = -2.780 + 0.03 * Pow(a, 3), z1 = -1.840 + 0.060 * Pow(a, 2.6); return new V2(x, z0 + (z1 - z0) * v); }, 1.44, 0.95, 7, 5, 0.060, 11);
        Loose["snow_roof"] = Cad.SnowOn(RoofAt, -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.300 - 0.115 * Pow(a, 3), r = -1.130 + 0.05 * a * a, z = r + (f - r) * v, xe = z > Step ? Xe(Min(0.223, z)) : 0.753 + (0.660 - 0.753) * (z - Step) / (-1.170 - Step); return new V2(k * (xe - 0.050), z); }, 1.38, 1.42, 6, 6, 0.065, 23);
        var gh = new Mesh3(); foreach (double[] c in Eye4) gh.Lathe(v3(c[0], c[1], Zl(c[0]) - 0.012), v3(0, 0, 1), 12, Mat.Lamp, 0.0265, 0.069, 0.0385, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh; var gt = new Mesh3(); gt.Lathe(Red, RedAxis, 12, Mat.Red, 0.0145, 0.077, 0.0265, 0.034, 0.0325, 0.0001); gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        var df = new Mesh3(); { double y0 = WinY0, y1 = WinY1; V3 a = v3(WinX0, y0, Zface(y0)), b = v3(WinX1, y0, Zface(y0)), c = v3(WinX1, y1, Zface(y1)), d = v3(WinX0, y1, Zface(y1)), nn = V3.Cross(d - a, b - a).Unit; if (nn.z > 0) nn = nn * -1; int i = df.Add(a + nn * 0.0012, nn); df.Add(b + nn * 0.0012, nn); df.Add(c + nn * 0.0012, nn); df.Add(d + nn * 0.0012, nn); double u1 = (WinX1 - WinX0) * DashDpm / DashW, t0 = 1 - (WinY1 - WinY0) * DashDpm / DashH; df.U[i] = new V2(0, t0); df.U[i + 1] = new V2(u1, t0); df.U[i + 2] = new V2(u1, 1); df.U[i + 3] = new V2(0, 1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        int col = 0; foreach (double[] g in new[] { new[] { TubeL, TubeY, RoundR, Zface(TubeY) - 0.006 }, new[] { TubeR, TubeY, RoundR, Zface(TubeY) - 0.006 }, new[] { ClockX, ClockY, ClockR, 0.4605 } }) { V3 nn = v3(0, 0, -1); int first = -1; const int sides = 16; double R = g[2]; for (int j = -1; j < sides; j++) { double an = 2 * PI * (j + 0.5) / sides, ox = j < 0 ? 0 : R * Cos(an), oy = j < 0 ? 0 : R * Sin(an); int i = df.Add(v3(g[0] + ox, g[1] + oy, g[3]), nn); if (j < 0) first = i; df.U[i] = new V2((col * 200 + 2 + (ox + R) * DashDpm) / DashW, 1 - (RoundTop + (R - oy) * DashDpm) / DashH); } for (int j = 0; j < sides; j++) df.Tri(first, first + 1 + j, first + 1 + (j + 1) % sides, Mat.Dial); col++; }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
}
