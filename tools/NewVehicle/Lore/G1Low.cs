using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The pickup of 1948 in the manner of the game's own cars: measured from pictures, large flat faces, everything small is painted.
/// Its doors never open in the game, so a door shares its corners with whatever lies beside it: the gap is painted and no slit can appear.
/// Metres; x to the right, y up, z forward; the ground is 0 and the middle between the axles is z = 0.
/// </summary>
static partial class G1
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    public const double AxF = 1.448, AxR = -1.448, HubY = 0.350, HubX = 0.772, Belt = 1.262;
    public static readonly V3 SteerAt = new V3(-0.365, 1.120, 0.290), SteerAxis = new V3(0, 0.6293, -0.7771);

    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double a, double b) { return new V2(a, b); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }
    static Func<double, double> L(params double[] a) { return Cad.L(a); }
    static V3[] Rev(V3[] a) { var b = (V3[])a.Clone(); Array.Reverse(b); return b; }
    static V3[] Pick(V3[] a, params int[] i) { return Array.ConvertAll(i, k => a[k]); }
    static List<V3[]> Pairs(V3[] a, V3[] b) { var o = new List<V3[]>(); for (int i = 0; i < a.Length; i++) o.Add(new[] { a[i], b[i] }); return o; }

    // ------------------------------------------------------------------ the side of the cab: straight below, leaning in over the belt, narrower toward the front
    static readonly Func<double, double> Bs = L(-0.22, 0.797, 0.10, 0.776, 0.40, 0.730, 0.69, 0.668, 0.81, 0.643), Sl = L(-0.22, 0.075, 0.38, 0.145, 0.69, 0.150), Pf = L(0.437, -0.012, 0.66, 0.001, 1.00, 0.006, 1.18, -0.002, 1.250, -0.022);
    /// <summary>A point of the side; d = how far in.</summary>
    static V3 S(double z, double y, double d = 0) { return v3((y < 1.256 ? Bs(z) + Pf(y) : Bs(z) - 0.040 - Sl(z) * (y - Belt) - 0.83 * Pow(Max(0, y - 1.55), 2)) - d, y, z); }
    static V3[] On(double[] zy, double d = 0) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = S(zy[i * 2], zy[i * 2 + 1], d); return o; }
    static readonly double[] yl = { 0.448, 0.66, 1.00, 1.18, 1.250 };
    static readonly Func<double, double> ZF = L(0.448, 0.675, 0.66, 0.680, 1.00, 0.690, 1.18, 0.695, 1.262, 0.697);      // front edge of the door
    const double ZR = -0.209, ZC = 0.805;      // its rear edge; the cut between the cowl and the hood
    // the door over the belt, from its front corner over the top to its rear corner; the edge of its window
    static readonly double[] dA = { 0.697, Belt, 0.655, 1.450, 0.567, 1.635, 0.470, 1.735, 0.319, 1.774, -0.020, 1.782, -0.120, 1.762, -0.178, 1.718, -0.206, 1.62, -0.2085, 1.50, ZR, Belt },
        iA = { 0.602, 1.345, 0.578, 1.470, 0.512, 1.600, 0.432, 1.676, 0.325, 1.704, -0.020, 1.716, -0.078, 1.702, -0.112, 1.668, -0.127, 1.60, -0.128, 1.50, -0.128, 1.345 };

    // ------------------------------------------------------------------ the corner behind the door, the rear wall and the roof: k from the door's edge (0) to the middle (5)
    static readonly double[] px = { 0.8023, 0.784, 0.722, 0.600, 0.300, 0 }, pz = { -0.209, -0.292, -0.365, -0.404, -0.414, -0.417 }, fx = { 1, 0.9, 0.55, 0.15, 0, 0 }, fz = { 0, 0.35, 0.8, 1, 1, 1 };
    static V3 Cr(int k, double y) { double o = 0.006 - Pf(y); return k == 0 ? S(ZR, y) : v3(px[k] - fx[k] * o, y, pz[k] + fz[k] * 0.7 * o); }
    /// <summary>Rows across the cab, from the windshield over the roof and down behind to the belt.</summary>
    static V3[][] Roof()
    {
        V3[] d = On(dA); return new[]
        {
            new[] { d[2], v3(0.577, 1.688, 0.572), v3(0.528, 1.722, 0.572), v3(0.437, 1.743, 0.572), v3(0.255, 1.756, 0.572), v3(0, 1.761, 0.573) },
            new[] { d[3], v3(0.580, 1.764, 0.475), v3(0.530, 1.795, 0.480), v3(0.440, 1.816, 0.486), v3(0.260, 1.828, 0.491), v3(0, 1.834, 0.494) },
            new[] { d[4], v3(0.600, 1.800, 0.322), v3(0.548, 1.836, 0.326), v3(0.455, 1.862, 0.332), v3(0.270, 1.877, 0.338), v3(0, 1.884, 0.340) },
            new[] { d[5], v3(0.638, 1.808, -0.020), v3(0.580, 1.846, -0.030), v3(0.485, 1.875, -0.040), v3(0.290, 1.893, -0.045), v3(0, 1.901, -0.045) },
            new[] { d[6], v3(0.650, 1.788, -0.140), v3(0.590, 1.820, -0.175), v3(0.495, 1.845, -0.215), v3(0.300, 1.860, -0.240), v3(0, 1.867, -0.250) },
            new[] { d[7], v3(0.672, 1.742, -0.222), v3(0.613, 1.768, -0.275), v3(0.515, 1.788, -0.318), v3(0.300, 1.799, -0.340), v3(0, 1.803, -0.346) },
            new[] { d[8], v3(0.706, 1.645, -0.275), v3(0.648, 1.680, -0.338), v3(0.548, 1.708, -0.369), v3(0.300, 1.717, -0.380), v3(0, 1.720, -0.384) },
            new[] { d[9], v3(0.722, 1.50, -0.285), v3(0.664, 1.50, -0.350), v3(0.560, 1.50, -0.381) },
            new[] { d[10], v3(0.738, Belt, -0.290), v3(0.680, Belt, -0.356), v3(0.572, Belt, -0.388), v3(0.300, Belt, -0.398), v3(0, Belt, -0.402) }
        };
    }
    static double Zg(double y) { return 0.755 - 0.445 * (y - 1.341); }
    /// <summary>Edge of the windshield, right half: from the middle below to the middle above; wide = with its rubber.</summary>
    static V3[] Shield(bool wide)
    {
        double[] a = wide ? new[] { 0, 1.333, 0.302, 1.331, 0.500, 1.322, 0.569, 1.384, 0.557, 1.607, 0.503, 1.688, 0.284, 1.713, 0, 1.721 } : new[] { 0, 1.352, 0.300, 1.350, 0.492, 1.342, 0.549, 1.392, 0.538, 1.600, 0.492, 1.670, 0.280, 1.694, 0, 1.702 };
        var o = new V3[a.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = v3(a[i * 2], a[i * 2 + 1], Zg(a[i * 2 + 1]) + (wide ? 0.004 : 0)); return o;
    }
    static V3[] Rear(bool wide)
    {
        double[] a = wide ? new[] { 0, 1.407, 0.297, 1.409, 0.359, 1.462, 0.351, 1.632, 0.287, 1.692, 0, 1.698 } : new[] { 0, 1.425, 0.290, 1.427, 0.340, 1.470, 0.332, 1.625, 0.280, 1.674, 0, 1.680 };
        var o = new V3[a.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = v3(a[i * 2], a[i * 2 + 1], -0.402 + 0.0413 * (a[i * 2 + 1] - Belt) + 0.014 * Pow(a[i * 2] / 0.57, 2) - (wide ? 0 : -0.006)); return o;
    }

    // ------------------------------------------------------------------ the hood: stations along its lower edge, from the cowl (0) round the nose to the middle (8); j from the middle line down to that edge
    static readonly double[] hX = { 0.640, 0.612, 0.550, 0.470, 0.405, 0.345, 0.245, 0.110, 0 }, hZ = { 0.805, 1.12, 1.45, 1.73, 1.93, 2.065, 2.150, 2.187, 2.194 }, hYm = { 1.335, 1.322, 1.302, 1.280, 1.256, 1.226, 1.195, 1.172, 1.165 }, hZm = { 0.885, 1.15, 1.46, 1.73, 1.93, 2.05, 2.115, 2.150, 2.157 }, hYl = { 0.965, 0.978, 0.992, 0.998, 0.994, 0.988, 0.981, 0.977, 0.976 };
    static readonly double[] jx = { 0, 0.42, 0.76, 0.955, 1.0, 1.01 }, jy = { 0, 0.045, 0.20, 0.47, 0.78, 1 }, jz = { 0, 0.15, 0.5, 0.85, 1, 1 }, jn = { 0, 0.45, 0.85, 0.97, 1, 1 };
    static V3 H(int s, int j) { double h = hYm[s] - hYl[s], w = s > 5 ? jn[j] : s == 5 ? (jz[j] + jn[j]) / 2 : jz[j]; return v3(hX[s] * jx[j], hYm[s] - h * jy[j], hZm[s] + (hZ[s] - hZm[s]) * w); }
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
        r.Flat("cowlSide", "paint", v3(1, 0, 0.2), S(ZC, 0.448), S(ZC, 0.66), A(0), S(ZF(1.0), 1.0), S(ZF(0.66), 0.66), S(ZF(0.448), 0.448));
        { var a = new List<V3>(); for (int j = 5; j >= 0; j--) a.Add(Cowl(j)); r.Zip("cowl", "paint", a.ToArray(), new[] { S(ZF(1.0), 1.0), S(ZF(1.18), 1.18), S(ZF(1.25), 1.25), d[0], O[2], O[1], O[0] }, p => v3(p.x * 0.8, 1, 0.3)); }
        var K = new List<V3[]>(); for (int k = 0; k < 6; k++) { var l = new V3[6]; for (int j = 0; j < 5; j++) l[j] = Cr(k, yl[j]); l[5] = R[8][k]; K.Add(l); } r.Net("corner", "paint", K, outw);
        K = new List<V3[]>(); for (int i = 0; i < 7; i++) K.Add(R[i]); r.Net("roof", "roof", K, v3(0, 1, 0)).Way(90); r.Net("cornerUp", "roof", new List<V3[]> { Pick(R[6], 0, 1, 2, 3), R[7], Pick(R[8], 0, 1, 2, 3) }, outw);
        r.Zip("wall", "roof", W, new[] { R[8][5], R[8][4], R[8][3], R[7][3], R[6][3], R[6][4], R[6][5] }, v3(0, 0, -1)); r.Net("gasketR", "gasket", Pairs(Wi, W), v3(0, 0, -1), 0.8);
        r.Zip("header", "roof", new[] { O[5], O[6], O[7] }, R[0], v3(0, 0.5, 1)); r.Zip("pillar", "roof", new[] { O[2], O[3], O[4], O[5] }, new[] { d[0], d[1], d[2] }, v3(0.5, 0.3, 1)); r.Net("gasketF", "gasket", Pairs(G, O), v3(0, 0.4, 1), 0.8);
        // the edge below, the board to step on
        K = new List<V3[]>(); foreach (V3 p in new[] { S(0.845, 0.456, 0.012), S(ZF(0.448), 0.456, 0.012), S(0.40, 0.456, 0.012), S(0.10, 0.456, 0.012), S(ZR, 0.456, 0.012), Cr(1, 0.456) + v3(-0.012, 0, 0.004), v3(0.715, 0.456, -0.365), v3(0.6565, 0.480, -0.440), v3(0.6565, 0.480, -0.93) }) K.Add(new[] { p, v3(0.690, 0.285, p.z) }); r.Net("apron", "under", K, v3(1, 0, 0), 0.7); r.Net("sillLow", "under", new List<V3[]> { new[] { Cr(2, 0.448), v3(0.66, 0.430, -0.33) }, new[] { Cr(3, 0.448), v3(0.55, 0.430, -0.36) }, new[] { v3(0, 0.448, -0.42), v3(0, 0.430, -0.36) } }, v3(0, -1, -0.5), 0.5);
        r.Net("board", "board", new List<V3[]> { new[] { v3(0.690, 0.285, 0.90), v3(0.850, 0.285, 0.875), v3(0.866, 0.277, 0.870), v3(0.866, 0.238, 0.870), v3(0.70, 0.236, 0.90) }, new[] { v3(0.690, 0.285, -0.93), v3(0.850, 0.285, -0.925), v3(0.866, 0.277, -0.925), v3(0.866, 0.238, -0.925), v3(0.70, 0.236, -0.93) } }, p => v3(p.x - 0.78, p.y - 0.262, 0), 0.9);
        foreach (double z in new[] { 0.70, -0.60 }) r.Rod("boardArm", "under", 0.018, 4, 0.40, 0.40, z, 0.70, 0.262, z);
    }
    /// <summary>The edge of the cowl, right behind the hood.</summary>
    static V3 Cowl(int j) { return j == 5 ? A(0) : H(0, j) + v3(0, 0, -0.006); }

    // ------------------------------------------------------------------ front fender: rows from the hood over the top and out to the crease
    static V3[][] Fend()
    {
        return new[]
        {
            new[] { A(0), v3(0.712, 0.920, 0.838), v3(0.780, 0.850, 0.850), v3(0.828, 0.745, 0.838), v3(0.848, 0.620, 0.830) },
            new[] { A(0.5), v3(0.715, 0.950, 0.975), v3(0.815, 0.898, 0.970), v3(0.895, 0.800, 0.962), v3(0.928, 0.690, 0.958) },
            new[] { A(1.25), v3(0.710, 0.987, 1.220), v3(0.820, 0.942, 1.220), v3(0.915, 0.830, 1.220), v3(0.955, 0.706, 1.220) },
            new[] { A(2.1), v3(0.680, 1.007, 1.480), v3(0.808, 0.962, 1.480), v3(0.920, 0.838, 1.480), v3(0.9645, 0.706, 1.480) },
            new[] { A(3), v3(0.630, 1.010, 1.730), v3(0.778, 0.962, 1.730), v3(0.908, 0.834, 1.730), v3(0.955, 0.708, 1.730) },
            new[] { A(4), v3(0.575, 0.997, 1.915), v3(0.735, 0.942, 1.905), v3(0.862, 0.825, 1.890), v3(0.917, 0.712, 1.895) },
            new[] { A(4.35), v3(0.535, 0.983, 1.990), v3(0.685, 0.918, 2.000), v3(0.798, 0.818, 1.985), v3(0.850, 0.716, 2.018) },
            new[] { A(4.65), v3(0.485, 0.972, 2.048), v3(0.598, 0.910, 2.072), v3(0.695, 0.818, 2.080), v3(0.745, 0.718, 2.085) },
            new[] { A(4.85), v3(0.435, 0.968, 2.088), v3(0.515, 0.918, 2.120), v3(0.585, 0.830, 2.130), v3(0.630, 0.720, 2.110) }
        };
    }
    /// <summary>The hollow that holds grille and lamps: its edge from the middle above round the lamp to the middle below.</summary>
    static readonly V3[] Mask = { v3(0, 0.868, 2.215), v3(0.120, 0.868, 2.211), v3(0.265, 0.870, 2.203), v3(0.363, 0.872, 2.193), v3(0.480, 0.868, 2.165), v3(0.585, 0.830, 2.130), v3(0.630, 0.720, 2.110), v3(0.612, 0.630, 2.112), v3(0.550, 0.580, 2.122), v3(0.455, 0.540, 2.137), v3(0.385, 0.490, 2.150), v3(0.355, 0.470, 2.155), v3(0, 0.470, 2.170) };
    // the lower edge, from the running board over the wheel to the grille
    static readonly V3[] Edge = { v3(0.852, 0.225, 0.865), v3(0.912, 0.213, 0.935), v3(0.930, 0.230, 1.010), v3(0.942, 0.345, 1.084), v3(0.951, 0.500, 1.160), v3(0.958, 0.625, 1.285), v3(0.962, 0.690, 1.460), v3(0.960, 0.676, 1.630), v3(0.950, 0.585, 1.755), v3(0.930, 0.455, 1.855), v3(0.900, 0.384, 1.945), v3(0.850, 0.378, 2.005), v3(0.745, 0.398, 2.060), v3(0.600, 0.422, 2.095), v3(0.460, 0.432, 2.125), v3(0.355, 0.432, 2.138) };
    static void Front(Pc r)
    {
        V3[][] F = Fend(); r.Net("fender", "paint", new List<V3[]>(F), p => v3(0.5, 1, 0));
        r.Net("fenderIn", "paint", new List<V3[]> { Pick(F[8], 0, 1, 2, 3), new[] { A(4.95), v3(0.398, 0.965, 2.112), v3(0.445, 0.920, 2.155), Mask[4] }, new[] { A(5), v3(0.363, 0.964, 2.128), v3(0.363, 0.925, 2.175), Mask[3] } }, v3(0, 1, 0.6));
        r.Net("header", "paint", new List<V3[]> { new[] { A(5), v3(0.363, 0.964, 2.128), v3(0.363, 0.925, 2.175), Mask[3] }, new[] { A(6), v3(0.262, 0.964, 2.180), v3(0.265, 0.925, 2.199), Mask[2] }, new[] { A(7), v3(0.120, 0.963, 2.201), v3(0.120, 0.925, 2.209), Mask[1] }, new[] { A(8), v3(0, 0.963, 2.205), v3(0, 0.925, 2.213), Mask[0] } }, v3(0, 1, 0.8));
        var up = new List<V3>(); foreach (var f in F) up.Add(f[4]); for (int i = 7; i < 12; i++) up.Add(Mask[i]); r.Zip("fenderLow", "paint", up.ToArray(), Edge, p => v3(p.z < 1.9 ? 1 : 0.5, 0, p.z < 1.9 ? 0 : 1)); r.Flat("fenderEnd", "paint", v3(0.4, 0, -1), 0.8, A(0), F[0][1], F[0][2], F[0][3], F[0][4], Edge[0], v3(0.690, 0.250, 0.850), v3(0.640, 0.448, 0.822), S(ZC, 0.448), S(ZC, 0.66));
        // the wheel house and what closes the fender below, in front
        var K = new List<V3[]>(); for (int i = 2; i < 11; i++) { V3 e = Edge[i]; K.Add(new[] { e, v3(0.500, e.y > 0.30 ? Min(0.80, e.y + 0.11) : 0.42, e.z) }); } r.Net("house", "under", K, p => v3(0, 0.3 - p.y, AxF - p.z), 0.7); { var l = new List<V3>(); foreach (var k in K) l.Add(k[1]); l.Add(v3(0.500, 0.42, 1.945)); r.Flat("houseIn", "under", v3(1, 0, 0), 0.5, l.ToArray()); }
        K = new List<V3[]>(); for (int i = 10; i < 16; i++) K.Add(new[] { Edge[i], v3(Min(Edge[i].x, 0.500), 0.42, i == 10 ? 1.945 : Min(Edge[i].z - 0.03, 2.05)) }); K.Add(new[] { v3(0, 0.432, 2.153), v3(0, 0.42, 2.05) }); r.Net("lowF", "under", K, v3(0, -1, 0.2), 0.6);
        r.Net("chin", "paint", new List<V3[]> { new[] { Mask[11], Edge[15] }, new[] { Mask[12], v3(0, 0.432, 2.153) } }, v3(0, 0, 1)); r.Flat("houseB", "under", v3(0, 0, 1), 0.5, Edge[0], Edge[1], Edge[2], v3(0.500, 0.42, 1.010), v3(0.500, 0.30, 0.90));
    }

    // ------------------------------------------------------------------ grille, lamps, bumper
    static readonly Func<double, double> Zq = L(0, 2.175, 0.34, 2.148, 0.42, 2.108, 0.62, 2.074), Zbar = L(0, 2.207, 0.345, 2.184), Zbm = L(0, 2.290, 0.40, 2.276, 0.66, 2.238, 0.797, 2.178);
    public static readonly V3 Lamp = v3(0.495, 0.718, 2.100), LampAxis = v3(0.06, 0, 1);
    static readonly double[] barY = { 0.820, 0.748, 0.674, 0.602, 0.529 };
    static void Face(Pc r)
    {
        var I = Array.ConvertAll(Mask, p => v3(p.x * 0.965, 0.68 + (p.y - 0.68) * 0.93, Zq(p.x * 0.965))); r.Net("maskRim", "paint", Pairs(Mask, I), p => v3(0.3 - p.x, 0.68 - p.y, 0.3), 0.8); r.Flat("mask", "mask", v3(0, 0, 1), 1.0, Pick(I, 3, 4, 5, 6, 7, 8, 9, 10, 11));
        r.Flat("grille", "grille", v3(0, 0, 1), 0.8, I[0], I[1], I[2], I[3], I[11], I[12]);
        Sh one = null; for (int i = 0; i < 5; i++) { double x1 = i == 0 ? 0.262 : 0.338, y = barY[i]; Func<double, V3[]> sec = x => { double z = Zbar(x); return new[] { v3(x, y + 0.017, z - 0.030), v3(x, y + 0.018, z - 0.004), v3(x, y - 0.013, z), v3(x, y - 0.018, z - 0.030) }; }; Sh b = r.Net("bar", "bar", new List<V3[]> { sec(0), sec(x1) }, v3(0, 0, 1), 1.2); if (i == 1) one = b; else if (i > 1) b.Of = one; r.Flat("barEnd", "bar", v3(1, 0, 0), 0.6, sec(x1)); }
        r.Box("park", "park", v3(0.310, 0.822, 2.170), v3(0.088, 0.046, 0.030), v3(0, 4, 0), "b", 1.4); r.Spin("headlamp", "lamp", Lamp, LampAxis, 12, true, 2.0, -0.022, 0.106, 0.030, 0.105, 0.038, 0.098, 0.027, 0.087, 0.040, 0.0001);
        // a wide plain bumper, its ends bowed back
        var B = new List<V3[]>(); foreach (double x in new[] { 0, 0.40, 0.66, 0.797 }) { double z = Zbm(x); B.Add(new[] { v3(x, 0.446, z - 0.030), v3(x, 0.455, z - 0.012), v3(x, 0.440, z), v3(x, 0.352, z), v3(x, 0.336, z - 0.014), v3(x, 0.344, z - 0.030) }); } r.Net("bumperF", "bumper", B, p => v3(0, (p.y - 0.396) * 3, 1), 1.1); r.Net("bumperIn", "dark", B.ConvertAll(b => new[] { b[0], b[5] }), v3(0, 0, -1), 0.5); r.Flat("bumperEnd", "bumper", v3(1, 0, -0.3), 0.8, B[3]);
        r.Box("bracket", "under", v3(0.335, 0.400, 2.165), v3(0.055, 0.060, 0.200), v3(0, 0, 0), "fb", 0.5);
    }

    // ------------------------------------------------------------------ bed and rear fender
    public const double BedX = 0.655, BedF = -0.436, BedR = -2.424, BedY = 0.660;
    static readonly double[] rJ = { -0.905, 0.300, -0.895, 0.560, -0.925, 0.830, -1.035, 0.945, -1.27, 0.985, -1.55, 0.992, -1.92, 0.965, -2.16, 0.905, -2.28, 0.790, -2.315, 0.590, -2.290, 0.360 },
        rO = { -0.930, 0.285, -0.925, 0.550, -0.965, 0.790, -1.07, 0.900, -1.28, 0.948, -1.55, 0.955, -1.90, 0.928, -2.12, 0.872, -2.245, 0.765, -2.285, 0.580, -2.262, 0.355 },
        rQ = { -0.945, 0.268, -0.945, 0.540, -0.995, 0.745, -1.10, 0.838, -1.30, 0.875, -1.55, 0.880, -1.87, 0.855, -2.07, 0.800, -2.185, 0.710, -2.225, 0.560, -2.215, 0.345 },
        rW = { -0.960, 0.257, -0.975, 0.520, -1.030, 0.665, -1.130, 0.728, -1.31, 0.748, -1.55, 0.752, -1.84, 0.738, -2.02, 0.705, -2.125, 0.635, -2.165, 0.520, -2.160, 0.335 },
        rA = { -1.079, 0.270, -1.118, 0.401, -1.168, 0.501, -1.241, 0.575, -1.340, 0.625, -1.500, 0.640, -1.650, 0.615, -1.771, 0.538, -1.829, 0.453, -1.879, 0.345, -1.905, 0.314 };
    static V3[] At(double[] zy, double x) { var o = new V3[zy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = v3(x, zy[i * 2 + 1], zy[i * 2]); return o; }
    static void Bed(Pc r)
    {
        V3[] J = At(rJ, BedX + 0.003), O = At(rO, 0.800), Q = At(rQ, 0.905), W = At(rW, 0.948), C = At(rA, 0.950); var K = new List<V3[]>(); for (int i = 0; i < 11; i++) K.Add(new[] { J[i], O[i], Q[i], W[i] }); r.Net("rearFender", "paint", K, v3(0.5, 1, 0));
        K = new List<V3[]>(); for (int i = 0; i < 11; i++) K.Add(new[] { W[i], C[i] }); r.Net("rearSide", "paint", K, v3(1, 0, 0)); K = new List<V3[]>(); foreach (V3 c in C) K.Add(new[] { c, v3(BedX + 0.002, c.y > 0.30 ? Min(0.86, c.y + 0.16) : 0.36, c.z) }); r.Net("houseR", "under", K, p => v3(0, 0.3 - p.y, AxR - p.z), 0.7); { var l = new List<V3>(); foreach (var k in K) l.Add(k[1]); r.Flat("houseRIn", "under", v3(1, 0, 0), 0.5, l.ToArray()); }
        r.Net("lowR1", "under", new List<V3[]> { new[] { J[0], O[0], Q[0], W[0], C[0] }, new[] { v3(BedX, 0.36, -1.079), v3(0.75, 0.36, -1.079), v3(0.85, 0.33, -1.079), v3(0.92, 0.29, -1.079), C[0] } }, v3(0, -1, 0), 0.5); r.Net("lowR2", "under", new List<V3[]> { new[] { J[10], O[10], Q[10], W[10], C[10] }, new[] { v3(BedX, 0.40, -1.905), v3(0.75, 0.40, -1.905), v3(0.85, 0.37, -1.905), v3(0.92, 0.33, -1.905), C[10] } }, v3(0, -1, 0), 0.5);
        // the side of the bed with its slanted rail; the inner side
        Func<double, V3[]> outer = z => new[] { v3(BedX, 0.466, z), v3(BedX, 1.046, z), v3(0.719, 1.108, z), v3(0.722, 1.126, z), v3(0.712, 1.129, z) }, inner = z => new[] { v3(0.712, 1.129, z), v3(0.640, 1.060, z), v3(0.632, BedY, z) }; var ends = new[] { BedF, BedR }; K = new List<V3[]>(); foreach (double z in ends) K.Add(outer(z)); r.Net("bedSide", "paint", K, v3(1, 0.2, 0)); K = new List<V3[]>(); foreach (double z in ends) K.Add(inner(z)); r.Net("bedIn", "bed", K, v3(-1, 0.3, 0));
        foreach (int e in new[] { 0, 1 }) { V3[] a = outer(ends[e]), b = inner(ends[e]); r.Flat(e == 0 ? "bedEndF" : "post", "paint", v3(0, 0, e == 0 ? 1 : -1), a[0], a[1], a[2], a[3], a[4], b[1], b[2], v3(0.632, 0.466, ends[e])); }
        // the wall behind the cab; floor, sill under the tailgate, and what closes the bed below
        r.Net("bedWall", "bed", new List<V3[]> { new[] { v3(0.635, BedY, BedF - 0.022), v3(0.640, 1.060, BedF - 0.022), v3(0.640, 1.076, BedF - 0.012), v3(0.640, 1.062, BedF), v3(0.640, 0.90, BedF) }, new[] { v3(0, BedY, BedF - 0.022), v3(0, 1.060, BedF - 0.022), v3(0, 1.076, BedF - 0.012), v3(0, 1.062, BedF), v3(0, 0.90, BedF) } }, p => v3(0, p.y - 0.9, BedF - 0.011 - p.z < 0 ? 0.2 : -1));
        r.Net("bedFloor", "wood", new List<V3[]> { new[] { v3(0, BedY, BedF - 0.022), v3(0.635, BedY, BedF - 0.022) }, new[] { v3(0, BedY, -2.392), v3(0.632, BedY, -2.392) } }, v3(0, 1, 0), 0.8); r.Net("sillR", "paint", new List<V3[]> { new[] { v3(0, BedY, -2.392), v3(0, 0.642, -2.423), v3(0, 0.560, -2.423), v3(0, 0.545, -2.380) }, new[] { v3(0.632, BedY, -2.392), v3(0.632, 0.642, -2.423), v3(0.632, 0.560, -2.423), v3(0.632, 0.545, -2.380) } }, v3(0, -0.2, -1));
        r.Net("bedLow", "under", new List<V3[]> { new[] { v3(0, 0.555, BedF), v3(0.632, 0.555, BedF), v3(BedX, 0.466, BedF) }, new[] { v3(0, 0.545, -2.380), v3(0.632, 0.545, -2.380), v3(BedX, 0.466, BedR) } }, v3(0, -1, 0), 0.5); r.Net("bedLowF", "under", new List<V3[]> { new[] { v3(0, 0.90, BedF), v3(0, 0.555, BedF) }, new[] { v3(0.640, 0.90, BedF), v3(0.632, 0.555, BedF) } }, v3(0, 0, 1), 0.4);
        // tail lamp on its arm, rear bumper
        r.Spin("tail", "tail", TailAt, v3(0, 0, -1), 10, true, 2.2, 0, 0.049, 0.034, 0.047, 0.026, 0.036, 0.040, 0.0001); r.Spin("tailB", "dark", TailAt, v3(0, 0, 1), 8, false, 0.7, 0, 0.047, 0.050, 0.030, 0.052, 0.0001); r.Rod("chain", "dark", 0.009, 4, 0.650, 1.060, BedR - 0.010, 0.664, 0.900, BedR - 0.016, 0.654, 0.840, BedR - 0.016, 0.640, 0.895, BedR - 0.014); r.Rod("tailArm", "dark", 0.011, 4, 0.650, 0.600, -2.410, 0.738, 0.634, -2.372);
        K = new List<V3[]>(); foreach (double[] k in new[] { new[] { 0, -2.512 }, new[] { 0.45, -2.507 }, new[] { 0.735, -2.490 }, new[] { 0.787, -2.440 }, new[] { 0.792, -2.330 } }) { double x = k[0], z = k[1]; bool s = x > 0.78; Func<double, double, V3> c = (y, o) => s ? v3(x - o, y, z) : v3(x, y, z + o); K.Add(new[] { c(0.522, 0.030), c(0.531, 0.012), c(0.516, 0), c(0.430, 0), c(0.414, 0.014), c(0.422, 0.030) }); } r.Net("bumperR", "bumper", K, p => v3(p.x > 0.77 ? 1 : 0, (p.y - 0.47) * 3, p.x > 0.77 ? -0.4 : -1), 1.1); r.Net("bumperRIn", "dark", K.ConvertAll(b => new[] { b[0], b[5] }), p => v3(-p.x, 0, 1), 0.5); r.Flat("bumperREnd", "bumper", v3(0, 0, 1), 0.7, K[4]); r.Box("bracketR", "under", v3(0.42, 0.470, -2.420), v3(0.060, 0.060, 0.150), v3(0, 0, 0), "fb", 0.5);
    }
    public static readonly V3 TailAt = v3(0.744, 0.641, -2.392);

    // ------------------------------------------------------------------ below: frame, axles, springs
    static void Under(Pc r)
    {
        V3 dn = v3(0, -1, 0); r.Net("rail", "under", new List<V3[]> { new[] { v3(0.385, 0.52, 2.10), v3(0.385, 0.415, 2.10), v3(0.445, 0.415, 2.10), v3(0.445, 0.52, 2.10) }, new[] { v3(0.385, 0.52, 0.80), v3(0.385, 0.385, 0.80), v3(0.445, 0.385, 0.80), v3(0.445, 0.52, 0.80) }, new[] { v3(0.385, 0.52, -0.90), v3(0.385, 0.385, -0.90), v3(0.445, 0.385, -0.90), v3(0.445, 0.52, -0.90) }, new[] { v3(0.385, 0.56, -1.45), v3(0.385, 0.455, -1.45), v3(0.445, 0.455, -1.45), v3(0.445, 0.56, -1.45) }, new[] { v3(0.385, 0.55, -2.37), v3(0.385, 0.440, -2.37), v3(0.445, 0.440, -2.37), v3(0.445, 0.55, -2.37) } }, p => v3(p.x - 0.415, p.y - 0.50, 0), 0.5);
        r.Flat("floorLow", "under", dn, 0.4, v3(0, 0.420, 0.80), v3(0.62, 0.425, 0.80), S(0.10, 0.448) * 0.90 + v3(0, 0.022, 0.01), v3(0.71, 0.425, -0.20), v3(0.55, 0.425, -0.36), v3(0, 0.425, -0.36)); r.Net("floorB", "under", new List<V3[]> { new[] { v3(0, 0.425, -0.36), v3(0, 0.46, -0.41) }, new[] { v3(0.55, 0.425, -0.36), v3(0.60, 0.46, -0.40) } }, v3(0, 0, -1), 0.4);
        r.Rod("axleF", "under", 0.030, 5, 0, 0.300, AxF, 0.50, 0.300, AxF, 0.70, 0.350, AxF); r.Rod("axleR", "under", 0.042, 6, 0, 0.350, AxR, 0.70, 0.350, AxR);
        foreach (double[] k in new[] { new[] { AxF, 0.335, 0.50 }, new[] { AxR, 0.395, 0.54 } }) r.Rod("spring", "under", 0.024, 4, k[2], k[1] + 0.090, k[0] - 0.52, k[2], k[1] + 0.015, k[0] - 0.22, k[2], k[1] - 0.010, k[0], k[2], k[1] + 0.015, k[0] + 0.22, k[2], k[1] + 0.090, k[0] + 0.52);
    }

    // ------------------------------------------------------------------ engine bay
    public const double WallZ = 0.782, WallF = 2.035;      // the wall in front of the cab, the support of the radiator
    static void Bay(Pc r)
    {
        // a lip under the edge of the opening, so there is no light beside the hood; the slanted inner panels
        var E = new List<V3[]>(); foreach (double s in new[] { 0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0 }) { V3 a = A(s); double k = s > 5 ? 0.6 : 1; E.Add(new[] { a, v3(a.x * (1 - 0.012 * k), a.y - 0.034, a.z - (s > 4 ? 0.012 : 0)) }); } r.Net("lip", "bay", E, v3(-1, 0, -0.5), 0.6);
        var B = new List<V3[]>(); for (int s = 0; s < 5; s++) { V3 a = E[s][1]; double z = s == 0 ? WallZ : a.z; B.Add(new[] { a, v3(Min(a.x - 0.03, 0.475 + 0.05 * (1 - s / 4.0)), 0.84, z), v3(Min(0.455, a.x - 0.03), 0.64, z), v3(Min(0.445, a.x), 0.505, z) }); } { V3 a = E[5][1]; B.Add(new[] { a, v3(0.345, 0.84, WallF), v3(0.345, 0.64, WallF), v3(0.345, 0.505, WallF) }); } r.Net("bay", "bay", B, v3(-1, 0.3, 0), 0.8);
        r.Net("support", "bay", new List<V3[]> { new[] { E[5][1], v3(0.345, 0.84, WallF), v3(0.345, 0.505, WallF), v3(0.345, 0.42, WallF) }, new[] { E[6][1], v3(0.245, 0.86, WallF + 0.01), v3(0.245, 0.505, WallF + 0.01), v3(0.245, 0.42, WallF + 0.01) }, new[] { E[7][1], v3(0.110, 0.86, WallF + 0.01), v3(0.110, 0.505, WallF + 0.01), v3(0.110, 0.42, WallF + 0.01) }, new[] { E[8][1], v3(0, 0.86, WallF + 0.01), v3(0, 0.505, WallF + 0.01), v3(0, 0.42, WallF + 0.01) } }, v3(0, 0.4, -1), 0.7);
        B = new List<V3[]>(); for (int j = 0; j < 6; j++) { V3 c = Cowl(j), i = j == 5 ? E[0][1] : v3(c.x * 0.965, c.y - 0.030 + 0.018 * j / 5, Max(WallZ, c.z - 0.035)); double x = Min(c.x * 0.965, 0.60); B.Add(new[] { c, i, v3(x, Min(i.y - 0.05, 0.90 + (5 - j) * 0.02), WallZ), v3(Min(x, 0.55), 0.62, WallZ), v3(Min(x, 0.50), 0.420, WallZ + 0.010) }); } r.Net("firewall", "bay", B, v3(0, 0.1, 1), 0.8); r.Flat("wallSide", "bay", v3(-1, 0, 1), 0.6, E[0][1], B[5][2], v3(0.525, 0.84, WallZ));
        r.Net("bayFloor", "bay", new List<V3[]> { new[] { v3(0, 0.420, WallZ + 0.010), v3(0.435, 0.420, WallZ + 0.010) }, new[] { v3(0, 0.420, WallF + 0.02), v3(0.435, 0.420, WallF + 0.02) } }, v3(0, 1, 0), 0.4); r.Net("bayLow", "under", new List<V3[]> { new[] { v3(0, 0.418, WallZ - 0.02), v3(0.475, 0.418, WallZ - 0.02) }, new[] { v3(0, 0.418, 2.05), v3(0.475, 0.418, 2.05) } }, v3(0, -1, 0), 0.4);
        r.Net("bayStep", "bay", new List<V3[]> { new[] { v3(0.445, 0.505, WallZ), v3(0.435, 0.420, WallZ + 0.010) }, new[] { v3(0.445, 0.505, 1.93), v3(0.435, 0.420, 1.93) }, new[] { v3(0.345, 0.505, WallF), v3(0.335, 0.420, WallF) } }, v3(-1, 0, 0), 0.4);
    }

    /// <summary>What there is only once: the filler on the right, the wipers, the plate.</summary>
    static void Middle(Pc b)
    {
        b.Spin("neck", "dark", FuelAt - FuelAxis * 0.006, FuelAxis, 10, true, 1.0, 0, 0.050, 0.012, 0.046, 0.004, 0.034, 0.004, 0.0001);
        foreach (double x in new[] { -0.44, 0.06 }) { V3 a = v3(x, 1.362, Zg(1.362) + 0.012), c = v3(x + 0.34, 1.366, Zg(1.366) + 0.014), e = v3(x + 0.30, 1.326, Zg(1.326) + 0.016); b.Rod("wiper", "dark", 0.006, 3, a.x, a.y, a.z, c.x, c.y, c.z); b.Rod("wiperArm", "grey", 0.005, 3, x + 0.17, 1.364, Zg(1.364) + 0.018, e.x, e.y, e.z); }
        b.Box("plateR", "plate", v3(0, 0.445, -2.527), v3(0.305, 0.152, 0.012), v3(0, 0, 0), "f", 1.6); b.Rod("pipe", "under", 0.022, 6, 0.34, 0.33, 0.70, 0.34, 0.33, -0.90, 0.34, 0.44, -1.30, 0.32, 0.44, -1.70, 0.30, 0.365, -2.10, 0.30, 0.350, -2.50); b.Spin("diff", "under", v3(0, 0.350, AxR + 0.02), v3(0, 0, -1), 8, false, 0.5, -0.12, 0.05, -0.06, 0.13, 0.06, 0.14, 0.11, 0.08, 0.12, 0.0001);
        V3 mc = MirrorAt; b.Spin("mirror", "grey", mc, v3(0.10, 0, 1), 10, true, 1.3, -0.006, 0.060, 0.014, 0.052, 0.024, 0.028, 0.026, 0.0001); b.Spin("mirrorB", "glassy", mc + v3(-0.0006, 0, -0.006), v3(-0.10, 0, -1), 10, true, 1.3, 0, 0.060, 0.003, 0.050, 0.003, 0.0001); b.Rod("mirrorArm", "grey", 0.007, 4, -0.690, 1.150, 0.715, -0.715, 1.245, 0.765, -0.775, 1.330, 0.775, mc.x, mc.y - 0.004, mc.z + 0.020);
    }
    public static readonly V3 MirrorAt = v3(-0.870, 1.362, 0.762), FuelAt = v3(0.765, 1.112, -0.327), FuelAxis = v3(0.80, 0, -0.60);

    // ------------------------------------------------------------------ doors
    static readonly double[] zc = { 0.697, 0.40, 0.10, ZR };
    static void Doors()
    {
        var f = new Pc("doorR"); V3[] d = On(dA), i = On(iA, 0.012), w = On(iA, 0.050), n = Dn(); var K = new List<V3[]>(); for (int c = 0; c < 4; c++) { var l = new V3[6]; for (int j = 0; j < 5; j++) l[j] = S(c == 0 ? ZF(yl[j]) : zc[c], yl[j]); l[5] = S(zc[c], Belt); K.Add(l); } f.Net("door", "paint", K, v3(1, 0.1, 0)).Soft = 25;
        f.Zip("doorSill", "paint", new[] { S(zc[0], Belt), S(zc[1], Belt), S(zc[2], Belt), S(zc[3], Belt) }, new[] { i[0], S(0.33, 1.345, 0.012), S(0.06, 1.345, 0.012), i[10] }, v3(1, 0.2, 0)); f.Net("doorFrame", "paint", Pairs(d, i), v3(1, 0.2, 0));
        { var a = new List<V3>(i); var b = new List<V3>(w); a.Add(S(0.06, 1.345, 0.012)); b.Add(S(0.06, 1.345, 0.050)); a.Add(S(0.33, 1.345, 0.012)); b.Add(S(0.33, 1.345, 0.050)); a.Add(i[0]); b.Add(w[0]); f.Net("reveal", "gasket", Pairs(a.ToArray(), b.ToArray()), p => v3(0, 1.52 - p.y, 0.23 - p.z), 0.7); }
        foreach (int k in new[] { 1, -1 }) { double dv = k > 0 ? 0.018 : 0.034; f.Flat(k > 0 ? "vent" : "ventIn", "trim", v3(k, 0.1 * k, 0), 0.8, S(0.400, 1.343, dv), S(0.378, 1.343, dv), S(0.366, 1.695, dv), S(0.388, 1.690, dv)); }
        // inside: steel, with a panel pressed into it
        K = new List<V3[]>(); for (int c = 0; c < 4; c++) { var l = new V3[7]; double[] ys = { 0.500, 0.66, 1.00, 1.18, 1.250 }; for (int j = 0; j < 5; j++) l[j] = v3(S(Zi(c), ys[j], 0.060).x, ys[j], Zi(c)); l[5] = c == 0 ? n[0] : c == 3 ? n[10] : S(Zi(c), Belt, 0.060); l[6] = c == 0 ? w[0] : c == 3 ? w[10] : S(c == 1 ? 0.33 : 0.06, 1.345, 0.050); K.Add(l); } f.Net("card", "card", K, v3(-1, 0, 0), 1.0); f.Net("frameIn", "card", Pairs(w, n), v3(-1, -0.2, 0), 0.8);
        f.Box("crank", "grey", v3(0.655, 1.060, 0.235), v3(0.020, 0.018, 0.120), v3(-55, 0, 0), "r", 0.9); f.Box("opener", "grey", v3(0.690, 1.060, 0.060), v3(0.020, 0.018, 0.130), v3(28, 0, 0), "r", 0.9);
        f.Box("handle", "grey", v3(0.8245, 1.137, -0.095), v3(0.016, 0.018, 0.165), v3(0, -4, 0), "l", 1.2); f.Box("handleFoot", "grey", v3(0.806, 1.137, -0.165), v3(0.030, 0.026, 0.026), v3(0, 0, 0), "l", 0.8); foreach (double y in new[] { 1.187, 0.590 }) f.Box("hinge", "paint", S(0.708, y) + v3(0.008, 0, 0), v3(0.026, 0.062, 0.040), v3(0, 14, 0), "l", 0.8);
        Low["doorR"] = f; Low["doorL"] = f.Other("doorL");
    }
    static double Zi(int c) { return new[] { 0.655, 0.40, 0.10, -0.200 }[c]; }
    /// <summary>The inner edge of the door over the belt: where roof, pillars and rear corner begin inside.</summary>
    static V3[] Dn() { V3[] n = On(dA, 0.060); n[0] = S(0.655, Belt, 0.060); n[1].z -= 0.020; n[9].z = n[8].z = -0.196; n[10] = S(-0.200, Belt, 0.060); return n; }

    /// <summary>The foremost point of a piece at a place (x, y).</summary>
    static V3 FrontOf(Pc p, double x, double y)
    {
        double best = -1e9; foreach (Sh s in p.S) if (s.Name == "hood") for (int t = 0; t < s.Count; t++) { V3 a = s.P[s.T[t * 3]], b = s.P[s.T[t * 3 + 1]], c = s.P[s.T[t * 3 + 2]]; double d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y); if (Abs(d) < 1e-12) continue; double u = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (y - c.y)) / d, v = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (y - c.y)) / d; if (u < -1e-6 || v < -1e-6 || u + v > 1 + 1e-6) continue; best = Max(best, u * a.z + v * b.z + (1 - u - v) * c.z); }
        if (best < 0) throw new Exception("no hood at " + x + " " + y); return v3(x, y, best);
    }

    // ------------------------------------------------------------------ hood and tailgate
    public const double GateY = 0.646, GateZ = -2.412; public static readonly V3 HoodHinge = v3(0, 1.290, 0.850), GateHinge = v3(0, GateY, GateZ - 0.004);
    static void Lids()
    {
        V3 dn = v3(0, -1, 0); var h = new Pc("h"); var K = new List<V3[]>(); for (int s = 0; s < 9; s++) { var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = H(s, j); K.Add(l); } h.Net("hood", "paint", K, p => v3(p.x, 0.6, p.z > 1.9 ? 0.6 : 0)).Soft = 38;
        // the two air intakes on the nose and the two bright spears on each side
        { double[] o = { 0.098, 0.996, 0.176, 1.002, 0.238, 1.020, 0.274, 1.046, 0.272, 1.074, 0.236, 1.100, 0.176, 1.117, 0.098, 1.121 }; int no = o.Length / 2; Func<double, double, double, V3> nose = (x, y, off) => { V3 p = FrontOf(h, x, y); return p + v3(0.35, 0, 0.94) * off; }; var R3 = new List<V3[]>(); var i = new V3[no]; for (int n = 0; n <= no; n++) { double x = o[n % no * 2], y = o[n % no * 2 + 1], xi = 0.180 + (x - 0.180) * 0.86, yi = 1.058 + (y - 1.058) * 0.80, xm = (x + xi) / 2, ym = (y + yi) / 2; R3.Add(new[] { nose(x, y, -0.004), nose(xm, ym, 0.012), nose(xi, yi, 0.004) }); if (n < no) i[n] = R3[n][2]; } h.Net("intakeRim", "grey", R3, p => p - v3(0.178, 1.058, 2.05), 1.0); h.Flat("intake", "intake", v3(0, 0, 1), 1.3, i); V3 b0 = nose(0.112, 1.056, 0.006), b1 = nose(0.262, 1.058, 0.006); h.Rod("intakeBar", "grey", 0.007, 3, b0.x, b0.y, b0.z, b1.x, b1.y, b1.z); }
        Func<double, double, V3> side = (z, y) => { double s = 0; while (s < 7 && hZ[(int)s + 1] < z) s++; int k = (int)s; double t = (z - hZ[k]) / (hZ[k + 1] - hZ[k]); Func<int, double> at = m => { for (int j = 5; j > 0; j--) { V3 lo = H(m, j), hi = H(m, j - 1); if (y <= hi.y || j == 1) return lo.x + (hi.x - lo.x) * Max(0, Min(1, (y - lo.y) / (hi.y - lo.y))); } return 0; }; return v3(at(k) * (1 - t) + at(k + 1) * t, y, z); };
        foreach (double[] b in new[] { new[] { 1.131, 1.119 }, new[] { 1.064, 1.050 } }) { var P = new List<V3[]>(); foreach (double z in new[] { 1.105, 1.45, 1.73, 1.895 }) { double y = b[0] + (b[1] - b[0]) * (z - 1.105) / 0.79; V3 u = side(z, y + 0.011), l = side(z, y - 0.011); P.Add(new[] { u, u + v3(0.014, 0, 0), l + v3(0.014, 0, 0), l }); } h.Net("spear", "grey", P, v3(1, 0, 0), 1.0); foreach (int e in new[] { 0, 3 }) h.Flat("spearEnd", "grey", v3(0, 0, e == 0 ? -1 : 1), 0.6, P[e]); }
        // its inner skin and the rims between both
        Func<int, int, V3> hu = (s, j) => { V3 p = H(s, j); return v3(p.x * (s == 8 ? 0 : 0.945), p.y - (j == 5 ? 0 : 0.028), p.z - (s > 5 ? 0.028 : s == 0 ? -0.024 : 0.010)); }; int[] ss = { 0, 1, 2, 3, 4, 5, 6, 8 }, jj = { 0, 2, 3, 5 }; K = new List<V3[]>(); foreach (int s in ss) K.Add(Array.ConvertAll(jj, j => hu(s, j))); h.Net("hoodIn", "hoodin", K, p => v3(-p.x, -0.6, p.z > 1.9 ? -0.6 : 0), 0.7);
        { var x = new List<V3>(); var y = new List<V3>(); for (int j = 0; j < 6; j++) x.Add(H(0, j)); foreach (int j in jj) y.Add(hu(0, j)); h.Zip("rimB", "dark", x.ToArray(), y.ToArray(), v3(0, 0, -1), 0.5); x.Clear(); y.Clear(); for (int s = 0; s < 9; s++) x.Add(H(s, 5)); foreach (int s in ss) y.Add(hu(s, 5)); h.Zip("rimL", "dark", x.ToArray(), y.ToArray(), dn, 0.5); }
        var hood = new Pc("hood"); hood.Put(h); hood.Put(h.Other("hoodL")); Low["hood"] = hood;

        // the tailgate: a box with three panels pressed into it, hung on two chains
        var g = new Pc("t"); V3[] sec = { v3(0, GateY, GateZ), v3(0, 1.040, GateZ), v3(0, 1.062, GateZ - 0.006), v3(0, 1.072, GateZ + 0.014), v3(0, 1.060, GateZ + 0.032), v3(0, GateY, GateZ + 0.032) }; Func<double, V3[]> row = x => Array.ConvertAll(sec, p => v3(x, p.y, p.z)); g.Net("gate", "trunkface", new List<V3[]> { Pick(row(0), 0, 1), Pick(row(0.628), 0, 1) }, v3(0, 0, -1), 1.2); g.Net("gateTop", "paint", new List<V3[]> { Pick(row(0), 1, 2, 3, 4), Pick(row(0.628), 1, 2, 3, 4) }, v3(0, 1, 0)); g.Net("gateIn", "bed", new List<V3[]> { Pick(row(0), 4, 5), Pick(row(0.628), 4, 5) }, v3(0, 0, 1)); g.Net("gateLow", "paint", new List<V3[]> { Pick(row(0), 5, 0), Pick(row(0.628), 5, 0) }, dn, 0.6); g.Flat("gateEnd", "paint", v3(1, 0, 0), 0.8, row(0.628)); g.Rod("latch", "grey", 0.009, 4, 0.585, 1.052, GateZ - 0.012, 0.662, 1.052, GateZ - 0.012); var gate = new Pc("trunk"); gate.Put(g); gate.Put(g.Other("tl")); Low["trunk"] = gate;
    }

    static void Wheel()
    {
        // around its own middle; +x is the outer side: a painted steel wheel with a bright ring and a plain cap
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.8, 0.088, 0.350, 0.100, 0.290, 0.092, 0.218, 0.074, 0.196, 0.052, 0.172, 0.066, 0.128, 0.092, 0.118, 0.110, 0.070, 0.114, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.088, 0.350, 0.088, 0.350); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.6, 0.088, 0.350, 0.100, 0.260, 0.030, 0.196, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void Glass()
    {
        // flat panes, a little bigger than their openings
        Func<V3[], V3, double, V3[]> grow = (l, mid, k) => Array.ConvertAll(l, p => mid + (p - mid) * k); V3[] G = Shield(false), W = Rear(false); Action<string, V3[], V3> wide = (n, l, to) => { var p = new Pc(n) { Glass = true, Soft = 60 }; int m = l.Length; var K = new List<V3[]>(); var a = new List<V3>(); for (int i = 1; i < m - 1; i++) a.Add(M(l[i])); a.Reverse(); var o = new List<V3>(); o.Add(l[0]); for (int i = 1; i < m; i++) o.Add(l[i]); for (int i = m - 2; i > 0; i--) o.Add(M(l[i])); p.Flat(n, "glass", to, 1, o.ToArray()); Low[n] = p; };
        wide("glass_front", Array.ConvertAll(grow(G, v3(0, 1.525, Zg(1.525)), 1.012), p => p + v3(0, -0.001, -0.002)), v3(0, 0.4, 1)); wide("glass_rear", Array.ConvertAll(grow(W, v3(0, 1.552, -0.385), 1.015), p => p + v3(0, 0, 0.004)), v3(0, 0, -1));
        var g = new Pc("glass_doorR") { Glass = true, Soft = 60 }; var z = new List<V2>(); double cz = 0.235, cy = 1.52; for (int i = 0; i < iA.Length; i += 2) z.Add(q(cz + (iA[i] - cz) * 1.025, cy + (iA[i + 1] - cy) * 1.04)); g.Face("glass_door", "glass", z, null, p => S(p.x, p.y, 0.026), v3(1, 0.1, 0)); Low["glass_doorR"] = g; Low["glass_doorL"] = g.Other("glass_doorL");
        // the cap of the filler
        var fu = new Pc("fuel"); fu.Spin("fuel", "cap", FuelAt, FuelAxis, 10, true, 1.8, -0.004, 0.044, 0.020, 0.043, 0.030, 0.034, 0.032, 0.0001); fu.Spin("fuelIn", "dark", FuelAt - FuelAxis * 0.004, FuelAxis * -1, 10, true, 0.6, 0, 0.044, 0.001, 0.0001); Low["fuel"] = fu;
    }
}
