using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The pickup of 1955 in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// It has a window in each rear corner of its cab. Its doors never open in the game, so a door shares its corners with whatever lies beside it.
/// Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class Gus
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.473, AxR = -1.473, HubY = 0.367, HubF = 0.735, HubR = 0.785, Belt = 1.345;
    public static readonly V3 SteerAt = new V3(-0.375, 1.165, 0.270), SteerAxis = new V3(0, 0.6293, -0.7771);

    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double a, double b) { return new V2(a, b); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }
    static Func<double, double> L(params double[] a) { return Cad.L(a); }
    static V3[] Pick(V3[] a, params int[] i) { return Array.ConvertAll(i, k => a[k]); }
    static List<V3[]> Pairs(V3[] a, V3[] b) { var o = new List<V3[]>(); for (int i = 0; i < a.Length; i++) o.Add(new[] { a[i], b[i] }); return o; }
    static V3[] Loop(V3[] a) { var o = new V3[a.Length + 1]; for (int i = 0; i <= a.Length; i++) o[i] = a[i % a.Length]; return o; }

    // ------------------------------------------------------------------ the side of the cab: straight below, round at the shoulder, a step at the belt and leaning in over it
    static readonly Func<double, double> Bs = L(-0.23, 0.874, 0.10, 0.862, 0.40, 0.845, 0.66, 0.818, 0.85, 0.768), Sl = L(-0.23, 0.075, 0.10, 0.13, 0.45, 0.22, 0.66, 0.24), Pf = L(0.470, -0.026, 0.70, -0.006, 1.04, 0.002, 1.10, 0.001, 1.20, -0.026, 1.27, -0.044, 1.333, -0.063);
    /// <summary>A point of the side; d = how far in.</summary>
    static V3 S(double z, double y, double d = 0) { return v3((y < 1.339 ? Bs(z) + Pf(y) : Bs(z) - 0.083 - Sl(z) * (y - Belt) - 0.5 * Pow(Max(0, y - 1.55), 2)) - d, y, z); }
    static V3[] On(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = S(zy[i * 2], zy[i * 2 + 1], d); return o; }
    static readonly double[] yl = { 0.490, 0.70, 1.04, 1.20, 1.333 };
    static readonly Func<double, double> ZF = L(0.490, 0.655, 0.70, 0.662, 1.04, 0.668, 1.20, 0.668, 1.333, 0.656, 1.345, 0.655);      // front edge of the door
    const double ZR = -0.222;      // its rear edge
    // the door over the belt, from its front corner over the top to its rear corner; the edge of its window
    static readonly double[] dA = { 0.655, Belt, 0.582, 1.475, 0.505, 1.600, 0.425, 1.700, 0.315, 1.742, -0.040, 1.752, -0.125, 1.738, -0.172, 1.700, -0.194, 1.62, -0.199, 1.50, ZR, Belt },
        iA = { 0.560, 1.385, 0.528, 1.475, 0.462, 1.580, 0.392, 1.660, 0.300, 1.690, -0.040, 1.698, -0.092, 1.688, -0.124, 1.662, -0.138, 1.60, -0.141, 1.50, -0.143, 1.385 };

    // ------------------------------------------------------------------ the rear of the cab: k from the door's edge (0) round the corner to the middle (5); below the belt it swells out
    static readonly double[] bx = { 0.874, 0.866, 0.785, 0.560, 0.300, 0 }, bz = { -0.222, -0.330, -0.425, -0.468, -0.480, -0.485 }, fx = { 1, 0.92, 0.55, 0.10, 0, 0 }, fz = { 0, 0.35, 0.70, 0.75, 0.75, 0.75 };
    static V3 Cr(int k, double y) { double o = 0.002 - Pf(y); return k == 0 ? S(ZR, y) : v3(bx[k] - fx[k] * o, y, bz[k] + fz[k] * o); }
    static readonly double[] ux = { 0, 0.780, 0.722, 0.540, 0.300, 0 }, uz = { 0, -0.312, -0.380, -0.412, -0.424, -0.430 }, lx = { 0, 0.095, 0.080, 0.040, 0.010, 0 }, lz = { 0, 0.020, 0.020, 0.020, 0.025, 0.030 };
    static readonly Func<double, double> ZD = L(Belt, ZR, 1.50, -0.199, 1.62, -0.194, 1.70, -0.172);
    /// <summary>The upper part of the rear, over the belt: t runs like k, but also between.</summary>
    static V3 Cu(double t, double y) { Func<int, V3> at = k => k == 0 ? S(ZD(y), y) : v3(ux[k] - lx[k] * (y - Belt), y, uz[k] + lz[k] * (y - Belt)); int i = Max(0, Min(4, (int)Floor(t))); return Mix(at(i), at(i + 1), t - i); }
    static readonly V3[] cn = { new V3(1, 0, 0), new V3(0.90, 0, -0.44), new V3(0.52, 0, -0.85), new V3(0.10, 0, -0.995), new V3(0, 0, -1), new V3(0, 0, -1) };
    /// <summary>The same, the thickness of the wall further in.</summary>
    static V3 Ci(double t, double y, double d = 0.034) { int i = Max(0, Min(4, (int)Floor(t))); return Cu(t, y) - Mix(cn[i], cn[i + 1], t - i).Unit * d; }
    /// <summary>The window in the corner, (t, y) from its lower front corner up and round; with its rubber.</summary>
    static readonly double[] kA = { 0.92, 1.408, 0.92, 1.622, 1.12, 1.668, 1.45, 1.684, 2.0, 1.692, 2.60, 1.694, 2.74, 1.670, 2.76, 1.418, 2.66, 1.384, 2.0, 1.377, 1.45, 1.376, 1.10, 1.380 },
        kB = { 0.73, 1.398, 0.73, 1.632, 0.98, 1.684, 1.42, 1.701, 2.0, 1.709, 2.65, 1.711, 2.83, 1.680, 2.85, 1.408, 2.72, 1.367, 2.0, 1.360, 1.42, 1.359, 0.98, 1.363 };
    static V3[] Corner(double[] ty, Func<double, double, V3> at) { var o = new V3[ty.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = at(ty[i * 2], ty[i * 2 + 1]); return o; }
    /// <summary>Rows across the cab, from the windshield over the roof and down behind to the belt.</summary>
    static V3[][] Roof()
    {
        V3[] d = On(dA); return new[]
        {
            new[] { d[2], v3(0.648, 1.690, 0.500), v3(0.600, 1.728, 0.514), v3(0.505, 1.755, 0.534), v3(0.300, 1.772, 0.566), v3(0, 1.779, 0.584) },
            new[] { d[3], v3(0.640, 1.752, 0.418), v3(0.590, 1.786, 0.428), v3(0.495, 1.807, 0.446), v3(0.300, 1.821, 0.472), v3(0, 1.827, 0.486) },
            new[] { d[4], v3(0.655, 1.780, 0.314), v3(0.608, 1.812, 0.320), v3(0.510, 1.831, 0.328), v3(0.300, 1.842, 0.336), v3(0, 1.847, 0.340) },
            new[] { d[5], v3(0.690, 1.785, -0.045), v3(0.636, 1.816, -0.055), v3(0.530, 1.834, -0.065), v3(0.310, 1.845, -0.070), v3(0, 1.850, -0.070) },
            new[] { d[6], v3(0.708, 1.774, -0.160), v3(0.658, 1.806, -0.206), v3(0.550, 1.827, -0.246), v3(0.315, 1.839, -0.268), v3(0, 1.844, -0.276) },
            new[] { d[7], v3(0.728, 1.750, -0.252), v3(0.684, 1.780, -0.318), v3(0.545, 1.802, -0.362), v3(0.308, 1.813, -0.382), v3(0, 1.817, -0.390) },
            new[] { d[8], Cu(1, 1.706), Cu(2, 1.736), Cu(3, 1.754), Cu(4, 1.765), Cu(5, 1.769) },
            new[] { d[9], Cu(1, 1.50), Cu(2, 1.50), Cu(3, 1.50) },
            new[] { d[10], Cu(1, Belt), Cu(2, Belt), Cu(3, Belt), Cu(4, Belt), Cu(5, Belt) }
        };
    }
    /// <summary>The windshield is one bowed sheet of glass.</summary>
    static double Zg(double x, double y) { return 0.800 - 0.130 * Pow(Abs(x) / 0.65, 2.4) - 0.496 * (y - 1.370); }
    /// <summary>Edge of the windshield, right half: from the middle below to the middle above; wide = with its rubber.</summary>
    static V3[] Shield(bool wide)
    {
        double[] a = wide ? new[] { 0, 1.354, 0.322, 1.352, 0.592, 1.346, 0.655, 1.394, 0.602, 1.655, 0.550, 1.720, 0.305, 1.737, 0, 1.743 } : new[] { 0, 1.374, 0.320, 1.372, 0.578, 1.367, 0.633, 1.406, 0.581, 1.642, 0.535, 1.700, 0.300, 1.717, 0, 1.723 };
        var o = new V3[a.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = v3(a[i * 2], a[i * 2 + 1], Zg(a[i * 2], a[i * 2 + 1]) + (wide ? 0.004 : 0)); return o;
    }
    static V3 WallAt(double x, double y) { return Cu(x >= 0.3 ? 4 - (x - 0.3) / 0.24 : 5 - x / 0.3, y); }
    static V3[] Rear(bool wide)
    {
        double[] a = wide ? new[] { 0, 1.434, 0.343, 1.435, 0.411, 1.487, 0.407, 1.692, 0.343, 1.741, 0, 1.746 } : new[] { 0, 1.452, 0.336, 1.453, 0.393, 1.495, 0.389, 1.682, 0.336, 1.724, 0, 1.728 };
        var o = new V3[a.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = v3(a[i * 2], a[i * 2 + 1], WallAt(a[i * 2], a[i * 2 + 1]).z + (wide ? 0 : 0.006)); return o;
    }

    // ------------------------------------------------------------------ the hood: stations along its lower edge, from the cowl (0) round the nose to the middle (8); j from the middle line down to that edge
    static readonly double[] hX = { 0.752, 0.722, 0.665, 0.575, 0.480, 0.385, 0.260, 0.120, 0 }, hZ = { 0.900, 1.20, 1.47, 1.72, 1.88, 2.012, 2.068, 2.096, 2.102 }, hYm = { 1.338, 1.335, 1.312, 1.276, 1.236, 1.185, 1.130, 1.085, 1.070 }, hZm = { 0.870, 1.20, 1.47, 1.70, 1.86, 1.955, 2.020, 2.052, 2.060 }, hYl = { 0.995, 1.043, 1.060, 1.052, 1.028, 0.915, 0.913, 0.918, 0.920 };
    static readonly double[] jxR = { 0, 0.46, 0.84, 0.955, 0.985, 1.0 }, jyR = { 0, 0.030, 0.14, 0.42, 0.72, 1 }, jxF = { 0, 0.42, 0.76, 0.94, 0.99, 1.0 }, jyF = { 0, 0.045, 0.20, 0.47, 0.78, 1 }, jz = { 0, 0.15, 0.5, 0.85, 1, 1 }, jn = { 0, 0.45, 0.85, 0.97, 1, 1 }, jz0 = { 0.872, 0.862, 0.846, 0.833, 0.848, 0.903 };
    static V3 H(int s, int j)
    {
        double h = hYm[s] - hYl[s], t = Min(1, s / 5.0), w = s > 5 ? jn[j] : s == 5 ? (jz[j] + jn[j]) / 2 : jz[j];
        return v3(hX[s] * (jxR[j] + (jxF[j] - jxR[j]) * t), hYm[s] - h * (jyR[j] + (jyF[j] - jyR[j]) * t), s == 0 ? jz0[j] : hZm[s] + (hZ[s] - hZm[s]) * w);
    }
    /// <summary>The body's edge beside the hood, between the stations: a little outside of the hood.</summary>
    static V3 A(double s)
    {
        Func<int, V3> at = i => { V3 a = H(Max(0, i - 1), 5), b = H(Min(8, i + 1), 5); V3 n = i == 8 ? v3(0, 0, 1) : v3(b.z - a.z, 0, a.x - b.x).Unit; return H(i, 5) + n * 0.007; }; int k = Min(7, (int)s); return Mix(at(k), at(k + 1), s - k);
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); var r = new Pc("right"); Cab(r); Front(r); Face(r); Bed(r); Under(r); Bay(r); var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); Middle(b); Low["body"] = b; Doors(); Lids(); Inside(); Steering(); Wheel(); Glass(); Loosen();
    }

    // ------------------------------------------------------------------ cab
    static void Cab(Pc r)
    {
        V3[] d = On(dA), G = Shield(false), O = Shield(true), W = Rear(true), Wi = Rear(false); V3[][] R = Roof(); Func<V3, V3> outw = p => v3(p.x, 0, p.z - 0.1);
        r.Flat("cowlSide", "paint", v3(1, 0, 0.2), S(0.80, 0.490), S(0.83, 0.75), A(0), S(ZF(1.04), 1.04), S(ZF(0.70), 0.70), S(ZF(0.490), 0.490));
        { var a = new List<V3>(); for (int j = 5; j >= 0; j--) a.Add(Cowl(j)); r.Zip("cowl", "paint", a.ToArray(), new[] { S(ZF(1.04), 1.04), S(ZF(1.20), 1.20), S(ZF(1.333), 1.333), d[0], O[2], O[1], O[0] }, p => v3(p.x * 0.8, 1, 0.3)); }
        var K = new List<V3[]>(); for (int k = 0; k < 6; k++) { var l = new V3[6]; for (int j = 0; j < 5; j++) l[j] = Cr(k, yl[j]); l[5] = R[8][k]; K.Add(l); } r.Net("corner", "paint", K, outw);
        // the roof, then the corner with its window and the wall behind
        K = new List<V3[]>(); for (int i = 0; i < 7; i++) K.Add(R[i]); r.Net("roof", "roof", K, v3(0, 1, 0)).Way(90); V3[] c0 = Corner(kA, Cu), c1 = Corner(kB, Cu);
        r.Zip("cornerUp", "roof", Loop(c1), new[] { R[8][0], R[7][0], R[6][0], R[6][1], R[6][2], R[6][3], R[7][3], R[8][3], R[8][2], R[8][1], R[8][0] }, outw); r.Net("gasketC", "gasket", Pairs(Loop(c0), Loop(c1)), outw, 0.8);
        r.Zip("wall", "roof", W, new[] { R[8][5], R[8][4], R[8][3], R[7][3], R[6][3], R[6][4], R[6][5] }, v3(0, 0, -1)); r.Net("gasketR", "gasket", Pairs(Wi, W), v3(0, 0, -1), 0.8);
        r.Zip("header", "roof", new[] { O[5], O[6], O[7] }, new[] { R[0][1], R[0][2], R[0][3], R[0][4], R[0][5] }, v3(0, 0.5, 1)); r.Zip("pillar", "roof", new[] { O[2], O[3], O[4], O[5] }, new[] { d[0], d[1], d[2], R[0][1] }, v3(0.5, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(G, O), v3(0, 0.4, 1), 0.8);
        // the edge below, the board to step on
        K = new List<V3[]>(); foreach (V3 p in new[] { S(0.80, 0.500, 0.012), S(ZF(0.490), 0.500, 0.012), S(0.40, 0.500, 0.012), S(0.10, 0.500, 0.012), S(ZR, 0.500, 0.012), Cr(1, 0.500) + v3(-0.012, 0, 0.004), v3(0.765, 0.500, -0.412), v3(0.6735, 0.525, -0.512), v3(0.6735, 0.525, -0.965) }) K.Add(new[] { p, v3(0.700, 0.338, p.z) }); r.Net("apron", "under", K, v3(1, 0, 0), 0.7); r.Net("sillLow", "under", new List<V3[]> { new[] { Cr(2, 0.490), v3(0.70, 0.460, -0.38) }, new[] { Cr(3, 0.490), v3(0.55, 0.460, -0.42) }, new[] { v3(0, 0.490, Cr(5, 0.490).z), v3(0, 0.460, -0.42) } }, v3(0, -1, -0.5), 0.5);
        r.Net("board", "board", new List<V3[]> { new[] { v3(0.700, 0.330, 0.78), v3(0.850, 0.328, 0.76), v3(0.866, 0.320, 0.755), v3(0.866, 0.280, 0.755), v3(0.71, 0.278, 0.78) }, new[] { v3(0.700, 0.346, -0.98), v3(0.905, 0.346, -0.98), v3(0.922, 0.338, -0.98), v3(0.922, 0.298, -0.98), v3(0.71, 0.296, -0.98) } }, p => v3(p.x - 0.80, p.y - 0.312, 0), 0.9);
        foreach (double z in new[] { 0.60, -0.62 }) r.Rod("boardArm", "under", 0.018, 4, 0.40, 0.42, z, 0.72, 0.300, z);
    }
    /// <summary>The edge of the cowl, right behind the hood.</summary>
    static V3 Cowl(int j) { return j == 5 ? A(0) : H(0, j) + v3(0, 0, -0.006); }

    // ------------------------------------------------------------------ front fender: rows from the hood over the crown and down its side; the first one is its rear edge, that lies on the cowl
    static V3[][] Fend()
    {
        return new[]
        {
            new[] { A(0), v3(0.797, 0.900, 0.822), v3(0.815, 0.790, 0.778), v3(0.826, 0.640, 0.737), v3(0.832, 0.505, 0.702) },
            new[] { A(0.35), v3(0.812, 0.985, 0.995), v3(0.868, 0.915, 0.970), v3(0.893, 0.780, 0.945), v3(0.895, 0.600, 0.925) },
            new[] { A(0.95), v3(0.805, 1.025, 1.190), v3(0.885, 0.975, 1.180), v3(0.940, 0.860, 1.170), v3(0.952, 0.735, 1.165) },
            new[] { A(2), v3(0.780, 1.048, 1.470), v3(0.880, 1.005, 1.470), v3(0.955, 0.915, 1.470), v3(0.982, 0.830, 1.470) },
            new[] { A(3), v3(0.740, 1.045, 1.720), v3(0.862, 1.005, 1.720), v3(0.948, 0.905, 1.720), v3(0.975, 0.790, 1.720) },
            new[] { A(4), v3(0.680, 1.030, 1.880), v3(0.820, 0.995, 1.880), v3(0.912, 0.895, 1.880), v3(0.945, 0.760, 1.880) },
            new[] { A(4.55), v3(0.630, 1.005, 1.960), v3(0.765, 0.975, 1.972), v3(0.862, 0.880, 1.975), v3(0.902, 0.740, 1.965) },
            new[] { A(4.85), v3(0.555, 0.965, 2.010), v3(0.660, 0.945, 2.025), v3(0.770, 0.860, 2.030), v3(0.845, 0.725, 2.020) },
            new[] { A(5), v3(0.470, 0.918, 2.025), v3(0.545, 0.893, 2.035), v3(0.578, 0.815, 2.040), v3(0.600, 0.715, 2.040) }
        };
    }
    // the lower edge, from the running board over the wheel to the grille
    static readonly V3[] Edge = { v3(0.838, 0.330, 0.700), v3(0.868, 0.325, 0.800), v3(0.885, 0.326, 0.945), v3(0.905, 0.370, 1.032), v3(0.925, 0.470, 1.088), v3(0.945, 0.590, 1.137), v3(0.962, 0.715, 1.245), v3(0.973, 0.780, 1.390), v3(0.978, 0.797, 1.500), v3(0.976, 0.782, 1.625), v3(0.967, 0.712, 1.760), v3(0.950, 0.600, 1.858), v3(0.925, 0.495, 1.930), v3(0.870, 0.430, 1.985), v3(0.770, 0.390, 2.015), v3(0.655, 0.377, 2.026), v3(0.600, 0.377, 2.028) };
    static readonly V3 Side0 = v3(0.600, 0.600, 2.036), Side1 = v3(0.600, 0.450, 2.030);
    static void Front(Pc r)
    {
        V3[][] F = Fend(); r.Net("fender", "paint", new List<V3[]>(F), p => v3(0.5, 1, 0)); var up = new List<V3>(); foreach (var f in F) up.Add(f[4]); up.Add(Side0); up.Add(Side1); r.Zip("fenderLow", "paint", up.ToArray(), Edge, p => v3(p.z < 1.9 ? 1 : 0.5, 0, p.z < 1.9 ? 0 : 1));
        // its rear edge stands off the cowl: what closes it there and below
        { var a = new List<V3[]>(); foreach (V3 p in F[0]) a.Add(new[] { p, p.y > 0.99 ? p : S(p.z, p.y, 0.012) }); a.Add(new[] { Edge[0], v3(0.700, 0.330, 0.705) }); r.Net("fenderEnd", "paint", a, v3(0.4, 0, -1), 0.8); }
        // the wheel house and what closes the fender below, in front and behind
        var K = new List<V3[]>(); for (int i = 2; i < 14; i++) { V3 e = Edge[i]; K.Add(new[] { e, v3(0.585, e.y > 0.40 ? Min(0.86, e.y + 0.06) : 0.45, e.z) }); } r.Net("house", "under", K, p => v3(0, 0.3 - p.y, AxF - p.z), 0.7); { var l = new List<V3>(); foreach (var k in K) l.Add(k[1]); r.Flat("houseIn", "under", v3(1, 0, 0), 0.5, l.ToArray()); }
        r.Net("lowF", "under", new List<V3[]> { new[] { Edge[13], v3(0.585, 0.49, 1.985) }, new[] { Edge[14], v3(0.550, 0.45, 1.975) }, new[] { Edge[15], v3(0.480, 0.44, 1.96) }, new[] { Edge[16], v3(0.450, 0.44, 1.96) }, new[] { v3(0, 0.400, 2.050), v3(0, 0.44, 1.96) } }, v3(0, -1, 0.2), 0.6);
        r.Net("chin", "under", new List<V3[]> { new[] { Side1, Edge[16] }, new[] { v3(0, 0.450, 2.056), v3(0, 0.400, 2.050) } }, v3(0, 0, 1), 0.8); r.Flat("houseB", "under", v3(0, 0, 1), 0.5, Edge[0], Edge[1], Edge[2], v3(0.585, 0.45, 0.945), v3(0.585, 0.338, 0.78));
    }

    // ------------------------------------------------------------------ grille, lamps, bumper
    /// <summary>A bowed bar along a line: a ridge in its middle, its edges turned back.</summary>
    static Sh Bar(Pc r, string name, double[] xyzh, double thick, double ridge, double fine = 1.2)
    {
        int n = xyzh.Length / 4; var K = new List<V3[]>(); Func<int, V3> at = i => v3(xyzh[i * 4], xyzh[i * 4 + 1], xyzh[i * 4 + 2]); for (int i = 0; i < n; i++) { V3 t = (at(Min(n - 1, i + 1)) - at(Max(0, i - 1))).Unit, u = i == 0 && Abs(t.y) < 0.9 ? v3(0, 1, 0) : v3(-t.y, t.x, 0).Unit, b = v3(0, 0, -thick); double h = xyzh[i * 4 + 3]; V3 p = at(i); K.Add(new[] { p + u * h + b, p + u * (h * 0.72), p + v3(0, 0, ridge), p - u * (h * 0.72), p - u * h + b }); }
        return r.Net(name, "bar", K, v3(0, 0, 1), fine);
    }
    public static readonly V3 Lamp = v3(0.752, 0.880, 2.035), LampAxis = v3(0.05, 0, 1), Park = v3(0.705, 0.583, 2.068);
    static readonly Func<double, double> Zbm = L(0, 2.255, 0.40, 2.238, 0.68, 2.190, 0.85, 2.115, 0.905, 2.040);
    static void Face(Pc r)
    {
        V3[][] F = Fend(); V3[] g = { v3(0, 0.900, 2.092), v3(0.120, 0.900, 2.086), v3(0.260, 0.900, 2.060), A(5), F[8][1], F[8][2], F[8][3], F[8][4], Side0, Side1, v3(0, 0.450, 2.056) }; r.Flat("grille", "grille", v3(0, 0, 1), 0.9, g); r.Net("lipF", "paint", new List<V3[]> { new[] { A(5), A(5) }, new[] { A(6), g[2] }, new[] { A(7), g[1] }, new[] { A(8), g[0] } }, v3(0, 0, 1), 0.7);
        Bar(r, "barTop", new[] { 0, 0.894, 2.140, 0.027, 0.28, 0.900, 2.115, 0.027, 0.470, 0.895, 2.082, 0.027, 0.530, 0.868, 2.070, 0.027, 0.565, 0.795, 2.066, 0.027, 0.592, 0.722, 2.062, 0.026 }, 0.032, 0.006); Bar(r, "barMid", new[] { 0, 0.700, 2.150, 0.034, 0.30, 0.708, 2.130, 0.034, 0.58, 0.704, 2.092, 0.034, 0.74, 0.698, 2.066, 0.032, 0.850, 0.694, 2.022, 0.022 }, 0.034, 0.010);
        Bar(r, "barLow", new[] { 0, 0.482, 2.120, 0.020, 0.35, 0.488, 2.100, 0.020, 0.60, 0.500, 2.062, 0.020 }, 0.030, 0.004); r.Net("post", "bar", new List<V3[]> { new[] { v3(0, 0.880, 2.164), v3(0.026, 0.880, 2.158), v3(0.036, 0.880, 2.120) }, new[] { v3(0, 0.780, 2.170), v3(0.024, 0.780, 2.162), v3(0.034, 0.780, 2.120) }, new[] { v3(0, 0.690, 2.186), v3(0.030, 0.690, 2.176), v3(0.040, 0.690, 2.120) }, new[] { v3(0, 0.560, 2.160), v3(0.026, 0.560, 2.150), v3(0.036, 0.560, 2.100) }, new[] { v3(0, 0.492, 2.138), v3(0.016, 0.492, 2.130), v3(0.022, 0.492, 2.095) } }, v3(0.4, 0, 1), 1.2);
        r.Box("parkBox", "bar", v3(0.702, 0.583, 2.040), v3(0.196, 0.150, 0.042), v3(0, 6, 0), "b", 1.1); r.Box("park", "park", Park, v3(0.118, 0.064, 0.024), v3(0, 6, 0), "b", 1.5); r.Spin("headlamp", "lamp", Lamp, LampAxis, 12, true, 2.0, -0.030, 0.114, 0.030, 0.112, 0.042, 0.102, 0.028, 0.090, 0.044, 0.0001);
        // a wide plain bumper, its ends bowed back round the fenders
        var B = new List<V3[]>(); foreach (double x in new[] { 0, 0.40, 0.68, 0.85, 0.905 }) { double z = Zbm(x), k = x > 0.9 ? 0.6 : 1; B.Add(new[] { v3(x, 0.438 + 0.052 * k, z - 0.034), v3(x, 0.438 + 0.062 * k, z - 0.014), v3(x, 0.438 + 0.042 * k, z), v3(x, 0.438 - 0.042 * k, z), v3(x, 0.438 - 0.064 * k, z - 0.018), v3(x, 0.438 - 0.054 * k, z - 0.034) }); } r.Net("bumperF", "bumper", B, p => v3(0.2, (p.y - 0.438) * 3, 1), 1.1); r.Net("bumperIn", "dark", B.ConvertAll(b => new[] { b[0], b[5] }), v3(0, 0, -1), 0.5); r.Flat("bumperEnd", "bumper", v3(1, 0, -0.3), 0.8, B[4]);
        r.Box("bracket", "under", v3(0.40, 0.430, 2.110), v3(0.055, 0.060, 0.190), v3(0, 0, 0), "fb", 0.5);
    }

    // ------------------------------------------------------------------ bed and rear fender
    public const double BedX = 0.671, BedF = -0.510, BedR = -2.492, BedY = 0.675;
    static readonly double[] rJ = { -0.935, 0.345, -0.936, 0.640, -0.985, 0.795, -1.090, 0.915, -1.280, 1.007, -1.55, 1.027, -1.88, 0.997, -2.13, 0.950, -2.285, 0.842, -2.368, 0.630, -2.380, 0.425 },
        rO = { -0.950, 0.341, -0.955, 0.620, -1.005, 0.765, -1.110, 0.880, -1.295, 0.968, -1.55, 0.986, -1.86, 0.957, -2.095, 0.908, -2.245, 0.805, -2.325, 0.610, -2.338, 0.424 },
        rQ = { -0.965, 0.339, -0.985, 0.600, -1.040, 0.725, -1.145, 0.825, -1.310, 0.898, -1.55, 0.912, -1.83, 0.885, -2.040, 0.835, -2.175, 0.740, -2.245, 0.580, -2.258, 0.423 },
        rW = { -0.985, 0.337, -1.020, 0.560, -1.080, 0.665, -1.180, 0.755, -1.330, 0.812, -1.55, 0.825, -1.79, 0.802, -1.970, 0.750, -2.090, 0.655, -2.140, 0.530, -2.150, 0.422 },
        rA = { -1.130, 0.345, -1.158, 0.460, -1.202, 0.552, -1.260, 0.636, -1.350, 0.708, -1.500, 0.757, -1.640, 0.738, -1.742, 0.682, -1.820, 0.602, -1.880, 0.492, -1.920, 0.424 };
    static V3[] At(double[] zy, double x) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = v3(x, zy[i * 2 + 1], zy[i * 2]); return o; }
    static void Bed(Pc r)
    {
        V3[] J = At(rJ, BedX + 0.003), O = At(rO, 0.800), Q = At(rQ, 0.905), W = At(rW, 0.950), C = At(rA, 0.955); var K = new List<V3[]>(); for (int i = 0; i < 11; i++) K.Add(new[] { J[i], O[i], Q[i], W[i] }); r.Net("rearFender", "paint", K, v3(0.5, 1, 0));
        K = new List<V3[]>(); for (int i = 0; i < 11; i++) K.Add(new[] { W[i], C[i] }); r.Net("rearSide", "paint", K, v3(1, 0, 0)); K = new List<V3[]>(); foreach (V3 c in C) K.Add(new[] { c, v3(BedX + 0.002, c.y > 0.36 ? Min(0.88, c.y + 0.10) : 0.40, c.z) }); r.Net("houseR", "under", K, p => v3(0, 0.3 - p.y, AxR - p.z), 0.7); { var l = new List<V3>(); foreach (var k in K) l.Add(k[1]); r.Flat("houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray()); }
        r.Net("lowR1", "under", new List<V3[]> { new[] { J[0], O[0], Q[0], W[0], C[0] }, new[] { v3(BedX, 0.40, -1.130), v3(0.75, 0.40, -1.130), v3(0.86, 0.38, -1.130), v3(0.92, 0.36, -1.130), C[0] } }, v3(0, -1, 0), 0.5); r.Net("lowR2", "under", new List<V3[]> { new[] { J[10], O[10], Q[10], W[10], C[10] }, new[] { v3(BedX, 0.45, -1.920), v3(0.75, 0.45, -1.920), v3(0.86, 0.44, -1.920), v3(0.92, 0.43, -1.920), C[10] } }, v3(0, -1, 0), 0.5);
        // the side of the bed with the roll on its top; the inner side
        Func<double, V3[]> outer = z => new[] { v3(BedX, 0.500, z), v3(BedX, 1.066, z), v3(0.716, 1.072, z), v3(0.745, 1.097, z), v3(0.734, 1.122, z), v3(0.700, 1.130, z) }, inner = z => new[] { v3(0.700, 1.130, z), v3(0.648, 1.112, z), v3(0.638, BedY, z) }; var ends = new[] { BedF, BedR }; K = new List<V3[]>(); foreach (double z in ends) K.Add(outer(z)); r.Net("bedSide", "paint", K, p => v3(1, p.y > 1.10 ? 1 : 0, 0)); K = new List<V3[]>(); foreach (double z in ends) K.Add(inner(z)); r.Net("bedIn", "bed", K, v3(-1, 0.3, 0));
        foreach (int e in new[] { 0, 1 }) { V3[] a = outer(ends[e]), b = inner(ends[e]); r.Flat(e == 0 ? "bedEndF" : "bedPost", "paint", v3(0, 0, e == 0 ? 1 : -1), a[0], a[1], a[2], a[3], a[4], a[5], b[1], b[2], v3(0.638, 0.500, ends[e])); }
        // the wall behind the cab; floor, sill under the tailgate, and what closes the bed below
        r.Net("bedWall", "bed", new List<V3[]> { new[] { v3(0.641, BedY, BedF - 0.022), v3(0.647, 1.080, BedF - 0.022), v3(0.648, 1.108, BedF - 0.012), v3(0.647, 1.080, BedF), v3(0.647, 0.90, BedF) }, new[] { v3(0, BedY, BedF - 0.022), v3(0, 1.080, BedF - 0.022), v3(0, 1.108, BedF - 0.012), v3(0, 1.080, BedF), v3(0, 0.90, BedF) } }, p => v3(0, p.y - 0.9, BedF - 0.011 - p.z < 0 ? 0.2 : -1));
        r.Net("bedFloor", "wood", new List<V3[]> { new[] { v3(0, BedY, BedF - 0.022), v3(0.641, BedY, BedF - 0.022) }, new[] { v3(0, BedY, -2.444), v3(0.638, BedY, -2.444) } }, v3(0, 1, 0), 0.8); r.Net("sillR", "paint", new List<V3[]> { new[] { v3(0, BedY, -2.444), v3(0, 0.649, -2.445), v3(0, 0.649, -2.488), v3(0, 0.580, -2.490), v3(0, 0.560, -2.450) }, new[] { v3(0.638, BedY, -2.444), v3(0.638, 0.649, -2.445), v3(0.638, 0.649, -2.488), v3(0.638, 0.580, -2.490), v3(0.638, 0.560, -2.450) } }, p => v3(0, p.y > 0.62 ? 1 : -0.6, -1));
        r.Net("bedLow", "under", new List<V3[]> { new[] { v3(0, 0.575, BedF), v3(0.638, 0.575, BedF), v3(BedX, 0.500, BedF) }, new[] { v3(0, 0.560, -2.450), v3(0.638, 0.560, -2.450), v3(BedX, 0.500, BedR) } }, v3(0, -1, 0), 0.5); r.Net("bedLowF", "under", new List<V3[]> { new[] { v3(0, 0.90, BedF), v3(0, 0.575, BedF) }, new[] { v3(0.647, 0.90, BedF), v3(0.638, 0.575, BedF) } }, v3(0, 0, 1), 0.4);
        // tail lamp on its arm, the chain in its sleeve
        r.Spin("tail", "tail", TailAt, v3(0, 0, -1), 10, true, 2.2, 0, 0.050, 0.034, 0.048, 0.026, 0.037, 0.040, 0.0001); r.Spin("tailB", "bar", TailAt, v3(0, 0, 1), 8, false, 0.8, 0, 0.048, 0.050, 0.030, 0.052, 0.0001); r.Rod("chain", "dark", 0.012, 4, 0.660, 1.080, BedR - 0.010, 0.690, 0.950, BedR - 0.022, 0.688, 0.845, BedR - 0.022, 0.664, 0.810, BedR - 0.020, 0.650, 0.900, BedR - 0.016); r.Rod("tailArm", "dark", 0.012, 4, 0.660, 0.600, -2.478, 0.775, 0.624, -2.432);
        // the rear bumper sinks in its middle, so the plate is seen
        K = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0, -2.640, 0.052 }, new[] { 0.150, -2.638, 0.048 }, new[] { 0.225, -2.636, 0 }, new[] { 0.55, -2.625, 0 }, new[] { 0.79, -2.580, 0 }, new[] { 0.895, -2.500, 0.012 } }) { double x = k[0], z = k[1], t = 0.532 - k[2], b = 0.410 + k[2] * (x > 0.8 ? 1 : 0); K.Add(new[] { v3(x, t - 0.010, z + 0.034), v3(x, t, z + 0.014), v3(x, t - 0.020, z), v3(x, b + 0.020, z), v3(x, b, z + 0.018), v3(x, b + 0.010, z + 0.034) }); } r.Net("bumperR", "bumper", K, p => v3(0.2, (p.y - 0.47) * 3, -1), 1.1); r.Net("bumperRIn", "dark", K.ConvertAll(b => new[] { b[0], b[5] }), v3(0, 0, 1), 0.5); r.Flat("bumperREnd", "bumper", v3(1, 0, 0.4), 0.7, K[5]); r.Box("bracketR", "under", v3(0.42, 0.470, -2.520), v3(0.060, 0.060, 0.180), v3(0, 0, 0), "fb", 0.5);
    }
    public static readonly V3 TailAt = v3(0.782, 0.629, -2.450);

    // ------------------------------------------------------------------ below: frame, axles, springs
    static void Under(Pc r)
    {
        V3 dn = v3(0, -1, 0); r.Net("rail", "under", new List<V3[]> { new[] { v3(0.385, 0.432, 1.99), v3(0.385, 0.350, 1.99), v3(0.445, 0.350, 1.99), v3(0.445, 0.432, 1.99) }, new[] { v3(0.385, 0.432, -0.30), v3(0.385, 0.340, -0.30), v3(0.445, 0.340, -0.30), v3(0.445, 0.432, -0.30) }, new[] { v3(0.385, 0.54, -0.92), v3(0.385, 0.405, -0.92), v3(0.445, 0.405, -0.92), v3(0.445, 0.54, -0.92) }, new[] { v3(0.385, 0.57, -1.47), v3(0.385, 0.475, -1.47), v3(0.445, 0.475, -1.47), v3(0.445, 0.57, -1.47) }, new[] { v3(0.385, 0.565, -2.43), v3(0.385, 0.455, -2.43), v3(0.445, 0.455, -2.43), v3(0.445, 0.565, -2.43) } }, p => v3(p.x - 0.415, p.y - 0.50, 0), 0.5);
        r.Flat("floorLow", "under", dn, 0.4, v3(0, 0.455, 0.83), v3(0.68, 0.460, 0.83), S(0.10, 0.490, 0.080) - v3(0, 0.030, 0), v3(0.79, 0.460, -0.22), v3(0.70, 0.460, -0.38), v3(0.55, 0.460, -0.42), v3(0, 0.460, -0.42)); r.Net("floorSide", "under", new List<V3[]> { new[] { v3(0.68, 0.460, 0.83), S(0.80, 0.500, 0.012) }, new[] { S(0.10, 0.490, 0.080) - v3(0, 0.030, 0), S(0.10, 0.500, 0.012) }, new[] { v3(0.79, 0.460, -0.22), S(ZR, 0.500, 0.012) }, new[] { v3(0.70, 0.460, -0.38), Cr(2, 0.490) } }, v3(0.3, -1, 0), 0.4);
        r.Rod("axleF", "under", 0.030, 5, 0, 0.315, AxF, 0.50, 0.315, AxF, 0.68, 0.367, AxF); r.Rod("axleR", "under", 0.042, 6, 0, 0.367, AxR, 0.72, 0.367, AxR);
        foreach (double[] k in new[] { new[] { AxF, 0.350, 0.47 }, new[] { AxR, 0.412, 0.56 } }) r.Rod("spring", "under", 0.024, 4, k[2], k[1] + 0.090, k[0] - 0.52, k[2], k[1] + 0.015, k[0] - 0.22, k[2], k[1] - 0.010, k[0], k[2], k[1] + 0.015, k[0] + 0.22, k[2], k[1] + 0.090, k[0] + 0.50);
    }

    // ------------------------------------------------------------------ engine bay
    public const double WallZ = 0.838, WallF = 1.992;      // the wall in front of the cab, the support of the radiator
    static void Bay(Pc r)
    {
        // a lip under the edge of the opening, so there is no light beside the hood; the slanted inner panels
        var E = new List<V3[]>(); foreach (double s in new[] { 0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0 }) { V3 a = A(s); double k = s > 5 ? 0.6 : 1; E.Add(new[] { a, v3(a.x * (1 - 0.012 * k), a.y - 0.034, a.z - (s > 4 ? 0.012 : 0)) }); } r.Net("lip", "bay", E, v3(-1, 0, -0.5), 0.6);
        var B = new List<V3[]>(); for (int s = 0; s < 5; s++) { V3 a = E[s][1]; double z = s == 0 ? WallZ : a.z; B.Add(new[] { a, v3(Min(a.x - 0.03, 0.505 + 0.06 * (1 - s / 4.0)), 0.87, z), v3(Min(0.470, a.x - 0.03), 0.66, z), v3(Min(0.450, a.x), 0.520, z) }); } { V3 a = E[5][1]; B.Add(new[] { a, v3(0.375, 0.82, WallF), v3(0.375, 0.66, WallF), v3(0.375, 0.520, WallF) }); } r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8);
        r.Net("support", "bay", new List<V3[]> { new[] { E[5][1], v3(0.375, 0.82, WallF), v3(0.375, 0.520, WallF), v3(0.375, 0.440, WallF) }, new[] { E[6][1], v3(0.260, 0.82, WallF + 0.01), v3(0.260, 0.520, WallF + 0.01), v3(0.260, 0.440, WallF + 0.01) }, new[] { E[7][1], v3(0.120, 0.82, WallF + 0.01), v3(0.120, 0.520, WallF + 0.01), v3(0.120, 0.440, WallF + 0.01) }, new[] { E[8][1], v3(0, 0.82, WallF + 0.01), v3(0, 0.520, WallF + 0.01), v3(0, 0.440, WallF + 0.01) } }, v3(0, 0.4, -1), 0.7);
        B = new List<V3[]>(); for (int j = 0; j < 6; j++) { V3 c = Cowl(j), i = j == 5 ? E[0][1] : v3(c.x * 0.965, c.y - 0.030 + 0.018 * j / 5, Max(WallZ, c.z - 0.030)); double x = Min(c.x * 0.965, 0.68); B.Add(new[] { c, i, v3(x, Min(i.y - 0.05, 0.93 + (5 - j) * 0.02), WallZ), v3(Min(x, 0.60), 0.66, WallZ), v3(Min(x, 0.50), 0.440, WallZ + 0.010) }); } r.Net("firewall", "bay", B, v3(0, 0.1, 1), 0.8); r.Flat("wallSide", "bay", v3(-1, 0, 1), 0.6, E[0][1], B[5][2], v3(0.565, 0.87, WallZ));
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, 0.440, WallZ + 0.010), v3(0.440, 0.440, WallZ + 0.010) }, new[] { v3(0, 0.440, WallF + 0.02), v3(0.440, 0.440, WallF + 0.02) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, 0.438, WallZ - 0.02), v3(0.500, 0.438, WallZ - 0.02) }, new[] { v3(0, 0.438, 1.965), v3(0.500, 0.438, 1.965) } }, v3(0, -1, 0), 0.4);
        r.Net("bayStep", "bay", new List<V3[]> { new[] { v3(0.450, 0.520, WallZ), v3(0.440, 0.440, WallZ + 0.010) }, new[] { v3(0.450, 0.520, 1.88), v3(0.440, 0.440, 1.88) }, new[] { v3(0.375, 0.520, WallF), v3(0.365, 0.440, WallF) } }, v3(-1, 0, 0), 0.4);
    }

    /// <summary>What there is only once: the filler on the right, the wipers, the plate, the mirror.</summary>
    static void Middle(Pc b)
    {
        b.Spin("neck", "dark", FuelAt - FuelAxis * 0.006, FuelAxis, 10, true, 1.0, 0, 0.050, 0.012, 0.046, 0.004, 0.034, 0.004, 0.0001);
        foreach (double x in new[] { -0.46, 0.08 }) { V3 a = v3(x, 1.392, Zg(x, 1.392) + 0.012), c = v3(x + 0.38, 1.398, Zg(x + 0.38, 1.398) + 0.014), e = v3(x + 0.33, 1.352, Zg(x + 0.33, 1.352) + 0.018), m = v3(x + 0.19, 1.395, Zg(x + 0.19, 1.395) + 0.020); b.Rod("wiper", "dark", 0.006, 3, a.x, a.y, a.z, m.x, m.y, m.z - 0.006, c.x, c.y, c.z); b.Rod("wiperArm", "grey", 0.005, 3, m.x, m.y, m.z, e.x, e.y, e.z); }
        b.Box("plateR", "plate", PlateAt, v3(0.305, 0.152, 0.012), v3(0, 0, 0), "f", 1.6); b.Rod("plateArm", "dark", 0.010, 3, 0, 0.60, -2.485, 0, 0.60, -2.575); b.Rod("pipe", "under", 0.022, 6, 0.34, 0.34, 0.70, 0.34, 0.34, -0.92, 0.34, 0.46, -1.32, 0.32, 0.46, -1.72, 0.30, 0.375, -2.12, 0.30, 0.355, -2.56); b.Spin("diff", "under", v3(0, 0.367, AxR + 0.02), v3(0, 0, -1), 8, false, 0.5, -0.12, 0.05, -0.06, 0.13, 0.06, 0.14, 0.11, 0.08, 0.12, 0.0001);
        V3 mc = MirrorAt; b.Spin("mirror", "bar", mc, v3(0.10, 0, 1), 10, true, 1.3, -0.006, 0.062, 0.014, 0.054, 0.024, 0.028, 0.026, 0.0001); b.Spin("mirrorB", "glassy", mc + v3(-0.0006, 0, -0.006), v3(-0.10, 0, -1), 10, true, 1.3, 0, 0.062, 0.003, 0.052, 0.003, 0.0001); V3 foot = M(S(0.700, 1.270)); b.Rod("mirrorArm", "bar", 0.007, 4, foot.x + 0.006, foot.y, foot.z, foot.x - 0.060, foot.y + 0.030, foot.z + 0.030, mc.x, mc.y - 0.004, mc.z + 0.020);
    }
    public static readonly V3 MirrorAt = v3(-0.960, 1.340, 0.755), FuelAt = v3(0.856, 1.172, -0.318), FuelAxis = v3(0.90, 0.10, -0.42).Unit, PlateAt = v3(0, 0.565, -2.580);

    // ------------------------------------------------------------------ doors
    static readonly double[] zc = { 0.655, 0.40, 0.10, ZR };
    static void Doors()
    {
        var f = new Pc("doorR"); V3[] d = On(dA), i = On(iA, 0.012), w = On(iA, 0.050), n = Dn(); var K = new List<V3[]>(); for (int c = 0; c < 4; c++) { var l = new V3[6]; for (int j = 0; j < 5; j++) l[j] = S(c == 0 ? ZF(yl[j]) : zc[c], yl[j]); l[5] = S(zc[c], Belt); K.Add(l); } f.Net("door", "paint", K, v3(1, 0.1, 0)).Soft = 25;
        f.Zip("doorSill", "paint", new[] { S(zc[0], Belt), S(zc[1], Belt), S(zc[2], Belt), S(zc[3], Belt) }, new[] { i[0], S(0.33, 1.385, 0.012), S(0.06, 1.385, 0.012), i[10] }, v3(1, 0.2, 0)); f.Net("doorFrame", "paint", Pairs(d, i), v3(1, 0.2, 0));
        { var a = new List<V3>(i); var b = new List<V3>(w); a.Add(S(0.06, 1.385, 0.012)); b.Add(S(0.06, 1.385, 0.050)); a.Add(S(0.33, 1.385, 0.012)); b.Add(S(0.33, 1.385, 0.050)); a.Add(i[0]); b.Add(w[0]); f.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), p => v3(0, 1.54 - p.y, 0.21 - p.z), 0.7); }
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.018 : 0.034; f.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.1 * k, 0), 0.8, S(0.312, 1.383, dv), S(0.290, 1.383, dv), S(0.290, 1.692, dv), S(0.312, 1.688, dv)); }
        // inside: steel, with panels pressed into it
        K = new List<V3[]>(); for (int c = 0; c < 4; c++) { var l = new V3[7]; double[] ys = { FloorY, 0.70, 1.04, 1.20, 1.300 }; for (int j = 0; j < 5; j++) l[j] = v3(S(Zi(c), ys[j], 0.060).x, ys[j], Zi(c)); l[5] = c == 0 ? n[0] : c == 3 ? n[10] : S(Zi(c), Belt, 0.050); l[6] = c == 0 ? w[0] : c == 3 ? w[10] : S(c == 1 ? 0.33 : 0.06, 1.385, 0.050); K.Add(l); } f.Net("card", "card", K, v3(-1, 0, 0), 1.0); f.Net("frameIn", "card", Pairs(w, n), v3(-1, -0.2, 0), 0.8);
        f.Box("crank", "grey", v3(0.742, 1.130, 0.250), v3(0.020, 0.018, 0.120), v3(-55, 0, 0), "r", 0.9); f.Box("opener", "grey", v3(0.752, 1.120, 0.420), v3(0.020, 0.018, 0.110), v3(20, 0, 0), "r", 0.9); f.Box("rest", "card", v3(0.755, 1.075, -0.040), v3(0.070, 0.036, 0.200), v3(0, 0, 0), "r", 0.9, 0.8);
        f.Box("handle", "bar", v3(0.862, 1.212, -0.115), v3(0.016, 0.018, 0.150), v3(0, -3, 0), "l", 1.2); f.Box("handleFoot", "bar", v3(0.846, 1.212, -0.180), v3(0.034, 0.030, 0.034), v3(0, 0, 0), "l", 0.8);
        Low["doorR"] = f; Low["doorL"] = f.Other("doorL");
    }
    static double Zi(int c) { return new[] { 0.640, 0.40, 0.10, -0.205 }[c]; }
    /// <summary>The inner edge of the door over the belt: where roof, pillars and rear corner begin inside.</summary>
    static V3[] Dn() { V3[] n = On(dA, 0.052); n[0] = S(0.640, Belt, 0.052); n[1].z -= 0.018; n[9].z = n[8].z = -0.190; n[10] = S(-0.205, Belt, 0.052); return n; }

    // ------------------------------------------------------------------ hood and tailgate
    public const double GateY = 0.655, GateZ = -2.480; public static readonly V3 HoodHinge = v3(0, 1.295, 0.890), GateHinge = v3(0, GateY, GateZ - 0.004);
    static void Lids()
    {
        V3 dn = v3(0, -1, 0); var h = new Pc("h"); var K = new List<V3[]>(); for (int s = 0; s < 9; s++) { var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = H(s, j); K.Add(l); } h.Net("hood", "paint", K, p => v3(p.x, 0.6, p.z > 1.9 ? 0.6 : 0)).Soft = 38;
        // the plain bright wing on its nose
        { Func<double, double, double, V3[]> w = (x, half, z) => new[] { v3(x, 1.012 + half, z - 0.020), v3(x, 1.012 + half * 0.5, z), v3(x, 1.012 - half * 0.7, z), v3(x, 1.012 - half, z - 0.020) }; h.Net("wing", "bar", new List<V3[]> { w(0, 0.034, 2.122), w(0.075, 0.030, 2.119), w(0.150, 0.014, 2.108), w(0.215, 0.006, 2.092) }, v3(0, 0, 1), 1.3); }
        // its inner skin and the rims between both
        Func<int, int, V3> hu = (s, j) => { V3 p = H(s, j); return v3(p.x * (s == 8 ? 0 : 0.945), p.y - (j == 5 ? 0 : 0.028), p.z - (s > 5 ? 0.028 : s == 0 ? -0.024 : 0.010)); }; int[] ss = { 0, 1, 2, 3, 4, 5, 6, 8 }, jj = { 0, 2, 3, 5 }; K = new List<V3[]>(); foreach (int s in ss) K.Add(Array.ConvertAll(jj, j => hu(s, j))); h.Net("hoodIn", "hoodin", K, p => v3(-p.x, -0.6, p.z > 1.9 ? -0.6 : 0), 0.7);
        { var x = new List<V3>(); var y = new List<V3>(); for (int j = 0; j < 6; j++) x.Add(H(0, j)); foreach (int j in jj) y.Add(hu(0, j)); h.Zip("rimB", "dark", x.ToArray(), y.ToArray(), v3(0, 0, -1), 0.5); x.Clear(); y.Clear(); for (int s = 0; s < 9; s++) x.Add(H(s, 5)); foreach (int s in ss) y.Add(hu(s, 5)); h.Zip("rimL", "dark", x.ToArray(), y.ToArray(), dn, 0.5); }
        var hood = new Pc("hood"); hood.Put(h); hood.Put(h.Other("hoodL")); Low["hood"] = hood;

        // the tailgate: a box with one long panel pressed into it and a roll on its top
        var g = new Pc("t"); V3[] sec = { v3(0, GateY, GateZ - 0.012), v3(0, 0.700, GateZ - 0.012), v3(0, 0.712, GateZ), v3(0, 1.080, GateZ), v3(0, 1.098, GateZ - 0.018), v3(0, 1.130, GateZ - 0.014), v3(0, 1.138, GateZ + 0.012), v3(0, 1.118, GateZ + 0.032), v3(0, GateY, GateZ + 0.032) }; Func<double, V3[]> row = x => Array.ConvertAll(sec, p => v3(x, p.y, p.z)); g.Net("gateFoot", "paint", new List<V3[]> { Pick(row(0), 0, 1, 2), Pick(row(0.634), 0, 1, 2) }, v3(0, 0.3, -1), 0.9); g.Net("gate", "trunkface", new List<V3[]> { Pick(row(0), 2, 3), Pick(row(0.634), 2, 3) }, v3(0, 0, -1), 1.2); g.Net("gateTop", "paint", new List<V3[]> { Pick(row(0), 3, 4, 5, 6, 7), Pick(row(0.634), 3, 4, 5, 6, 7) }, p => v3(0, 1, p.z < GateZ ? -1 : 0.4)); g.Net("gateIn", "bed", new List<V3[]> { Pick(row(0), 7, 8), Pick(row(0.634), 7, 8) }, v3(0, 0, 1)); g.Net("gateLow", "paint", new List<V3[]> { Pick(row(0), 8, 0), Pick(row(0.634), 8, 0) }, dn, 0.6); g.Flat("gateEnd", "paint", v3(1, 0, 0), 0.8, row(0.634)); var gate = new Pc("trunk"); gate.Put(g); gate.Put(g.Other("tl")); Low["trunk"] = gate;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a black steel wheel with a bright ring and a plain cap
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.8, 0.088, 0.367, 0.100, 0.302, 0.092, 0.224, 0.074, 0.200, 0.052, 0.176, 0.066, 0.136, 0.090, 0.124, 0.110, 0.074, 0.116, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.088, 0.367, 0.088, 0.367); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.6, 0.088, 0.367, 0.100, 0.270, 0.030, 0.200, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        // the windshield is bowed: columns between its lower and its upper edge, a little bigger than the opening
        var f = new Pc("glass_front") { Glass = true, Soft = 60 }; { var K = new List<V3[]>(); foreach (double x in new[] { -0.640, -0.560, -0.320, 0, 0.320, 0.560, 0.640 }) { double a = Abs(x), y0 = L(0, 1.366, 0.56, 1.360, 0.64, 1.395)(a), y1 = L(0, 1.731, 0.30, 1.725, 0.56, 1.704, 0.64, 1.60)(a), xt = x * (a > 0.6 ? 0.95 : 0.97); K.Add(new[] { v3(x, y0, Zg(x, y0) - 0.003), v3(xt, y1, Zg(xt, y1) - 0.003) }); } f.Net("glass_front", "glass", K, v3(0, 0.4, 1)); } Low["glass_front"] = f;
        // behind: the pane in the wall, and one round each corner
        var b = new Pc("glass_rear") { Glass = true, Soft = 60 }; { V3[] W = Rear(false); V3 mid = v3(0, 1.59, -0.424); V3[] l = Array.ConvertAll(W, p => mid + (p - mid) * 1.015 + v3(0, 0, 0.004)); var o = new List<V3>(l); for (int i = l.Length - 2; i > 0; i--) o.Add(M(l[i])); b.Flat("glass_rear", "glass", v3(0, 0, -1), 1, o.ToArray()); var c = new Pc("c") { Glass = true, Soft = 60 }; var K = new List<V3[]>(); foreach (double[] t in new[] { new[] { 0.84, 1.395, 1.640 }, new[] { 1.05, 1.372, 1.672 }, new[] { 2.0, 1.369, 1.700 }, new[] { 2.79, 1.374, 1.700 } }) K.Add(new[] { Ci(t[0], t[1], 0.008), Ci(t[0], t[2], 0.008) }); c.Net("glass_corner", "glass", K, p => v3(p.x, 0, p.z - 0.1)); b.Put(c); b.Put(c.Other("cl")); } Low["glass_rear"] = b;
        var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; var z = new List<V2>(); double cz = 0.21, cy = 1.54; for (int i = 0; i < iA.Length; i += 2) z.Add(q(cz + (iA[i] - cz) * 1.025, cy + (iA[i + 1] - cy) * 1.04)); g.Face("glass_door", "glass", z, null, p => S(p.x, p.y, 0.026), v3(1, 0.1, 0)); Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL");
        // the cap of the filler
        var fu = new Pc("fuel"); fu.Spin("fuel", "cap", FuelAt, FuelAxis, 10, true, 1.8, -0.004, 0.044, 0.024, 0.043, 0.036, 0.034, 0.040, 0.0001); fu.Spin("fuelIn", "dark", FuelAt - FuelAxis * 0.004, FuelAxis * -1, 10, true, 0.6, 0, 0.044, 0.001, 0.0001); Low["fuel"] = fu;
    }
}
