using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The inside of the Cadwell: red leather, wood and black, after the photos. The driver sits at x below 0.</summary>
static partial class Cad
{
    public static readonly V3 SteerAt = new V3(-0.395, 0.824, 0.2725), SteerAxis = new V3(0, 0.40, -0.9165).Unit; public static readonly V3 Eye = new V3(-0.395, 1.175, -0.135);
    static List<V3[]> Sec(double[] xs, Func<double, V3[]> f) { var S = new List<V3[]>(); foreach (double x in xs) S.Add(f(x)); return S; }
    static V3 Bz(V3 a, V3 b, V3 c, double t) { double q = 1 - t; return a * (q * q) + b * (2 * q * t) + c * (t * t); }

    static void Inside()
    {
        var m = new Mesh3(); int nu = Fine ? 2 : 1, nv = Fine ? 3 : 2;
        // floor and toe board
        m.Skin("floor", Mesh3.Pts(-0.775, -0.93, 0.775, -0.93, 0.775, 0.68, -0.775, 0.68), null, new List<List<V2>> { Mesh3.Pts(-0.775, 0.40, 0.775, 0.40), Mesh3.Pts(-0.775, 0.60, 0.775, 0.60) }, p => new V3(p.x, 0.256 + (p.y > 0.40 ? (p.y < 0.60 ? (p.y - 0.40) * 0.62 : 0.124 + (p.y - 0.60) * 6.0) : 0) + 0.006 * Nz.F(p.x * 5, 1, p.y * 5, 2), p.y), -1, Mat.Carpet, 0.26, 0.22, 0, false, -1, 0.55);
        // side of the foot well and the sill plate
        foreach (double s in new[] { -1.0, 1.0 }) { m.Unwrap = "kick"; m.UnwrapFine = 0.6; m.Loft(new List<V3[]> { new[] { new V3(0.775 * s, 0.25, 0.68), new V3(0.775 * s, 0.815, 0.68) }, new[] { new V3(0.775 * s, 0.25, 0.606), new V3(0.775 * s, 0.825, 0.606) }, new[] { new V3(0.775 * s, 0.25, 0.600), new V3(0.775 * s, 0.92, 0.600) }, new[] { new V3(0.775 * s, 0.25, 0.545), new V3(0.775 * s, 0.93, 0.545) }, new[] { new V3(0.842 * s, 0.25, 0.520), new V3(0.822 * s, 0.93, 0.520) } }, new[] { false, false }, 1, 1, -s, Mat.Liner, false); m.Unwrap = null; var S = new List<V3[]>(); foreach (double z in new[] { 0.545, 0.0, -0.735 }) S.Add(new[] { new V3(0.745 * s, 0.262, z), new V3(0.755 * s, 0.278, z), new V3(0.846 * s, 0.274, z), new V3(0.848 * s, 0.235, z) }); m.Loft(S, new[] { false, true, true, false }, 1, 1, -s, Mat.Carpet, false); }
        Dash(m, nu, nv); Seats(m, nu, nv); Shell(m, nu, nv);
        // pedals, inner mirror
        m.Box(-0.335, 0.375, 0.545, 0.115, 0.052, 0.014, 0.006, Mat.Rubber, 32, 0, 0); m.Box(-0.335, 0.420, 0.585, 0.022, 0.09, 0.014, 0.004, Mat.Black, 38, 0, 0); m.Box(-0.185, 0.345, 0.555, 0.055, 0.150, 0.014, 0.006, Mat.Rubber, 52, 0, 0);
        m.Box(0, 1.232, 0.215, 0.235, 0.052, 0.018, 0.007, Mat.Black, -6, 20, 0); m.Skin("mirrorIn", Mesh3.Round(Mesh3.Pts(-0.112, -0.021, 0.112, -0.021, 0.112, 0.021, -0.112, 0.021), 2, 0.006), null, null, p => new V3(0, 1.232, 0.215) + Mesh3.Rot(new V3(p.x, p.y, -0.0104), -6 * PI / 180, 20 * PI / 180, 0), -1, Mat.Lamp, 0.2, 0.2, 0, false); m.Tube(0.007, Mat.Chrome, 0, 1.240, 0.222, 0, 1.285, 0.225);
        Piece["inside"] = m; var st = new Mesh3(); Steering(st); Piece["steering"] = st; DoorCards(); Visors(); Glove(); Hidden(); foreach (var p in Piece.Values) p.Orient();
    }

    // ------------------------------------------------------------------ dashboard
    static void Dash(Mesh3 m, int nu, int nv)
    {
        Func<double, double> zg = x => wbZ(Min(0.82, Abs(x))) - 0.012, yg = x => wbY(Min(0.82, Abs(x))) - 0.012;
        // k = 0: before the driver (hood over the instruments), 1: before the passenger; r = how deep the hollow of the instruments is
        Func<double, double, double, V3[]> sec = (x, k, r) => { V3 g = new V3(x, yg(x) - 0.006, zg(x)); Func<double, double, double, double, V3> q = (z0, y0, z1, y1) => new V3(x, y0 + (y1 - y0) * k, z0 + (z1 - z0) * k); double hz = 0.352 + 0.082 * r, hz2 = 0.372 + 0.050 * r; return new[] { g, q(0.53, 0.960, 0.59, 0.945), q(0.410, 0.956, 0.515, 0.930), q(0.350, 0.938, 0.458, 0.893), q(0.342, 0.918, 0.446, 0.872), q(hz, 0.905, 0.456, 0.866), q(hz2, 0.672, 0.452, 0.800), q(0.356, 0.662, 0.440, 0.792), q(0.372, 0.610, 0.452, 0.745), q(0.440, 0.560, 0.520, 0.600), q(0.60, 0.555, 0.62, 0.590) }; };
        var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { -0.768, 0.0, 0.0 }, new[] { -0.722, 0, 0 }, new[] { -0.716, 0, 1 }, new[] { -0.45, 0, 1 }, new[] { -0.20, 0, 1 }, new[] { 0.004, 0, 1 }, new[] { 0.012, 0, 0 }, new[] { 0.045, 0.16, 0 }, new[] { 0.085, 0.55, 0 }, new[] { 0.130, 0.88, 0 }, new[] { 0.175, 1, 0 }, new[] { 0.45, 1, 0 }, new[] { 0.768, 1, 0 } }) S.Add(sec(a[0], a[1], a[2]));
        m.Unwrap = "dash"; m.UnwrapFine = 1.1; m.Loft(S, new[] { false, false, false, false, true, true, true, true, false, true, false }, 1, nv, 1, Mat.Liner, false); m.Unwrap = null;
        // column, its collar and the gear lever
        V3 ax = SteerAxis * -1; V3 c0 = SteerAt + ax * 0.045, c1 = SteerAt + ax * 0.33; m.Tube(0.040, Mat.Black, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); 
        // the lever: x and y on the wheel, depth behind it. All of it stays behind, so the wheel can turn (Sweep.cs tells)
        Func<double, double, double, V3> behind = (x, y, d) => SteerAt + new V3(x, 0.9165 * y, 0.40 * y) + ax * d; V3 l0 = behind(0.030, -0.008, 0.088), lm = behind(0.075, -0.029, 0.060), l1 = behind(0.194, -0.086, 0.053), l2 = behind(0.200, -0.089, 0.053);
        m.Tube(0.0055, Mat.Chrome, l0.x, l0.y, l0.z, lm.x, lm.y, lm.z, l1.x, l1.y, l1.z); m.Box(l2.x, l2.y, l2.z, 0.032, 0.021, 0.021, 0.008, Mat.Black, 0, 0, -25);
        // knobs under the instruments and a frame of chrome around them
        foreach (double[] a in new[] { new[] { -0.665, 0.735 }, new[] { -0.135, 0.735 }, new[] { -0.045, 0.735 } }) { V3 k = new V3(a[0], a[1], 0.4235); m.Lathe(k, new V3(0, 0.10, -1).Unit, Fine ? 20 : 10, Mat.Chrome, 0, 0.0155, 0.014, 0.0135, 0.016, 0.011, 0.016, 0.0001); }
    }

    static void Steering(Mesh3 m)
    {
        // built flat: x right, y up on the wheel, z toward the driver; then laid on its axis
        var w = new Mesh3(); int k = Fine ? 56 : 28, q = Fine ? 12 : 7; w.Grid((u, v) => { double a = u * 2 * PI, b = v * 2 * PI, R = 0.204, r = 0.0125; return new V3((R + r * Cos(b)) * Cos(a), (R + r * Cos(b)) * Sin(a), r * Sin(b)); }, k, q, 1, Mat.Dial, true);
        // pad: three arms, two nearly level and one down. They thin out behind toward the rim, or their ends would brush the edge of the dash when the wheel turns
        foreach (int s in new[] { -1, 1 }) { var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { 0.0, 0.040, -0.052, 0.018, 0.022 }, new[] { 0.05, 0.036, -0.030, 0.016, 0.022 }, new[] { 0.10, 0.031, -0.006, 0.010, 0.021 }, new[] { 0.15, 0.028, 0.002, 0.003, 0.015 }, new[] { 0.196, 0.025, 0.005, -0.004, 0.0075 } }) S.Add(new[] { new V3(a[0] * s, a[1], a[3] - a[4]), new V3(a[0] * s, a[1] - 0.003, a[3]), new V3(a[0] * s, a[2] + 0.003, a[3]), new V3(a[0] * s, a[2], a[3] - a[4]) }); w.Loft(S, new[] { false, true, true, false }, Fine ? 2 : 1, 1, -s, Mat.Black); }
        { var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { 0.036, 0.055, 0.018, 0.022 }, new[] { -0.02, 0.046, 0.018, 0.022 }, new[] { -0.07, 0.024, 0.014, 0.022 }, new[] { -0.13, 0.019, 0.006, 0.017 }, new[] { -0.197, 0.018, -0.004, 0.0075 } }) S.Add(new[] { new V3(-a[1], a[0], a[2] - a[3]), new V3(-a[1] + 0.002, a[0], a[2] + 0.0006), new V3(a[1] - 0.002, a[0], a[2] + 0.0006), new V3(a[1], a[0], a[2] - a[3]) }); w.Loft(S, new[] { false, true, true, false }, Fine ? 2 : 1, 1, 1, Mat.Black); }
        w.Lathe(new V3(0, 0.004, 0.0186), new V3(0, 0, 1), Fine ? 24 : 14, Mat.Chrome, 0, 0.0235, 0.004, 0.0220, 0.004, 0.0190, 0.0025, 0.0180); w.Lathe(new V3(0, 0.004, 0.0186), new V3(0, 0, 1), Fine ? 24 : 14, Mat.Badge, 0.0025, 0.0180, 0.004, 0.0001); w.Lathe(new V3(0, 0, -0.004), new V3(0, 0, -1), 14, Mat.Black, -0.01, 0.045, 0.05, 0.040);
        V3 f = SteerAxis, r0 = new V3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; Func<V3, V3> turn = p => rt * p.x + up * p.y + f * p.z; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; int b0 = m.P.Count, t0 = m.M.Count; m.Put(w, p => SteerAt + turn(p), turn); if (flip) for (int t = t0; t < m.M.Count; t++) { int a = m.T[t * 3 + 1]; m.T[t * 3 + 1] = m.T[t * 3 + 2]; m.T[t * 3 + 2] = a; }
    }

    // ------------------------------------------------------------------ seats
    static void Seats(Mesh3 m, int nu, int nv)
    {
        // section of a cushion, drawn thinner toward its two ends so they come out rounded
        Action<string, double[], double, double, double, bool[]> pad = (name, zy, x0, x1, round, hard) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } var S = new List<V3[]>(); var xs = new List<double[]> { new[] { x0, 0.80 }, new[] { x0 + round * 0.25, 0.91 }, new[] { x0 + round, 1.0 }, new[] { (x0 + x1) / 2, 1.0 }, new[] { x1 - round, 1.0 }, new[] { x1 - round * 0.25, 0.91 }, new[] { x1, 0.80 } };
            foreach (var a in xs) { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = new V3(a[0], cy + (zy[i * 2 + 1] - cy) * (1 - (1 - a[1]) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - a[1]) * 0.45)); S.Add(l); } m.Unwrap = name; m.UnwrapFine = 0.62; m.Loft(S, hard, nu, nv, name.StartsWith("seat") ? -1 : 1, Mat.Leather); m.Unwrap = null;
            foreach (int e in new[] { 0, S.Count - 1 }) { var l = S[e]; V3 c = new V3(l[0].x + (e == 0 ? -0.012 : 0.012), cy, cz); int b = m.P.Count; V3 nn = new V3(e == 0 ? -1 : 1, 0, 0); m.Add(c, nn); foreach (V3 p in l) m.Add(p, (nn + (p - c).Unit * 0.7).Unit); for (int i = 0; i < n; i++) { int p = b + 1 + i, q = b + 1 + (i + 1) % n; V3 g = V3.Cross(m.P[p] - c, m.P[q] - c); if (V3.Dot(g, nn) >= 0) m.Tri(b, p, q, Mat.Leather); else m.Tri(b, q, p, Mat.Leather); } }
        };
        pad("seatF", new[] { -0.335, 0.40, -0.330, 0.490, -0.22, 0.500, 0.02, 0.512, 0.18, 0.520, 0.262, 0.500, 0.292, 0.455, 0.278, 0.385, 0.235, 0.335 }, -0.705, 0.705, 0.05, null);
        foreach (double[] x in new[] { new[] { -0.700, -0.006 }, new[] { 0.006, 0.700 } }) { pad("backF", new[] { -0.300, 0.400, -0.248, 0.470, -0.270, 0.600, -0.315, 0.750, -0.372, 0.885, -0.410, 0.940, -0.455, 0.950, -0.487, 0.915, -0.478, 0.800, -0.455, 0.620, -0.440, 0.420 }, x[0], x[1], 0.05, null); }
        foreach (double c in new[] { -0.395, 0.395 }) { pad("headrest", new[] { -0.405, 0.955, -0.412, 1.010, -0.432, 1.062, -0.462, 1.075, -0.497, 1.060, -0.512, 1.000, -0.500, 0.950 }, c - 0.150, c + 0.150, 0.03, null); foreach (double d in new[] { -0.05, 0.05 }) m.Tube(0.006, Mat.Chrome, c + d, 0.93, -0.452, c + d, 0.97, -0.455); }
        m.Box(0, 0.300, -0.02, 1.26, 0.075, 0.50, 0.01, Mat.Black, 0, 0, 0);
        pad("seatR", new[] { -1.39, 0.36, -1.40, 0.455, -1.24, 0.462, -1.06, 0.474, -0.935, 0.480, -0.882, 0.462, -0.868, 0.420, -0.880, 0.340, -0.905, 0.265 }, -0.690, 0.690, 0.04, null);
        pad("backR", new[] { -1.40, 0.36, -1.345, 0.450, -1.372, 0.590, -1.415, 0.740, -1.465, 0.880, -1.497, 0.930, -1.540, 0.942, -1.580, 0.925 }, -0.690, 0.690, 0.04, null);
    }

    // ------------------------------------------------------------------ side panels of the back, pillars, shelf and ceiling
    static V3 Ceil(V2 p) { V3 r = Roof(new V2(p.x, Min(0.20, Max(-1.40, p.y)))); double e = Abs(p.x) / RoofEdgeX(Max(-1.2, Min(0.1, p.y))); return new V3(p.x, r.y - 0.030 - 0.018 * Pow(Cl(e), 4), p.y); }
    static void Shell(Mesh3 m, int nu, int nv)
    {
        m.Skin("ceiling", Mesh3.Pts(0.57, 0.105, 0.30, 0.150, 0, 0.160, -0.30, 0.150, -0.57, 0.105, -0.605, -0.3, -0.60, -0.8, -0.565, -1.13, -0.30, -1.300, 0, -1.350, 0.30, -1.300, 0.565, -1.13, 0.60, -0.8, 0.605, -0.3), null, null, Ceil, 1, Mat.Liner, 0.2, 0.2, 0, false, -1, 0.45);
        foreach (double s in new[] { -1.0, 1.0 })
        {
            Func<V3, V3> sd = p => new V3(p.x * s, p.y, p.z); Action<string, List<V3[]>, bool[]> loft = (n, S, hard) => { foreach (var l in S) for (int i = 0; i < l.Length; i++) l[i] = sd(l[i]); m.Unwrap = n; m.UnwrapFine = 0.55; m.Loft(S, hard, nu, nv, n == "rail" || n == "quarterIn" || n == "pillarC" || n == "cove" ? -s : s, Mat.Liner, false); m.Unwrap = null; };
            // rail over the side windows, windshield pillar, header
            { var S = new List<V3[]>(); foreach (double z in new[] { 0.105, 0.02, -0.15, -0.4, -0.6, -0.80, -0.87 }) { double yw = z > -0.4 ? 1.285 : 1.285 - 0.020 * (-0.4 - z) / 0.44; V3 w = new V3(GlassX(yw) - 0.014, yw, z), c = Ceil(new V2(z > 0 ? 0.57 + (0.105 - z) * 0.05 : z > -0.8 ? 0.605 : 0.60, z)); S.Add(new[] { w, Bz(w, new V3(w.x - 0.012, w.y - 0.006, z), new V3(w.x - 0.022, w.y + 0.004, z), 0.6), (w + c) * 0.5 + new V3(0.002, 0.004, 0), c }); } loft("rail", S, null); }
            { var S = new List<V3[]>(); for (int i = 0; i <= 5; i++) { double t = i / 5.0; V3 g = Shield(1, t) + new V3(-0.020, -0.002, -0.004), w = new V3(GlassX(0.934 + 0.355 * t) - 0.012, 0.934 + 0.355 * t, 0.491 - 0.410 * t); S.Add(new[] { g, (g + w) * 0.5 + new V3(-0.022, -0.004, -0.018), w }); } loft("pillarA", S, null); }
            { var S = new List<V3[]>(); foreach (double u in new[] { 0.0, 0.25, 0.5, 0.75, 1.0 }) { V3 g = Shield(u, 1) + new V3(-0.012 * u, -0.012, -0.010), c = Ceil(new V2(0.57 * u, 0.160 - 0.055 * u * u)); S.Add(new[] { c, (c + g) * 0.5 + new V3(0, -0.006, 0), g }); } loft("header", S, null); }
            // corner where header, pillar and rail meet: a little larger than the opening and behind the three
            {
                V3 g = Shield(1, 1), gh = g + new V3(-0.012, -0.012, -0.010), gp = g + new V3(-0.020, -0.002, -0.004), c = Ceil(new V2(0.57, 0.105)), wp = new V3(GlassX(1.289) - 0.012, 1.289, 0.081), wr = new V3(GlassX(1.285) - 0.014, 1.285, 0.105);
                V3 mp = (gp + wp) * 0.5 + new V3(-0.022, -0.004, -0.018), mr = (wr + c) * 0.5 + new V3(0.002, 0.004, 0), mh = (c + gh) * 0.5 + new V3(0, -0.006, 0);
                var S = new List<V3[]> { new[] { c, mh, gh, gp }, new[] { mr, mr + (mp - mr) * 0.34, mr + (mp - mr) * 0.67, mp }, new[] { wr, wr + (wp - wr) * 0.34, wr + (wp - wr) * 0.67, wp } };
                V3 q = new V3(0, 0, 0); foreach (var l in S) foreach (V3 p in l) q = q + p * (1.0 / 12);
                foreach (var l in S) for (int i = 0; i < l.Length; i++) l[i] = q + (l[i] - q) * 1.22 + new V3(0.003, 0.004, 0.003);
                foreach (var l in S) for (int i = 0; i < l.Length; i++) l[i] = sd(l[i]);
                m.Loft(S, null, nu, nv, s, Mat.Black, false);           // black: where the sun gets in between the trims, red would shine
            }
            // panel beside the rear seat, pillar behind the window
            { var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { -0.700, 0.0 }, new[] { -0.735, 0 }, new[] { -0.80, 0.4 }, new[] { -0.90, 1 }, new[] { -1.05, 1 }, new[] { -1.25, 1 }, new[] { -1.50, 1 } }) { double z = a[0], k = a[1]; S.Add(new[] { new V3(0.800 - 0.110 * k, 0.250, z), new V3(0.792 - 0.102 * k, 0.520, z), new V3(0.785 - 0.095 * k, 0.600, z), new V3(0.775 - 0.085 * k, 0.632, z), new V3(0.775 - 0.090 * k, 0.690, z), new V3(0.777 - 0.080 * k, 0.702, z), new V3(0.780, 0.720, z), new V3(0.778, 0.880, z), new V3(0.785, 0.915, z), new V3(GlassX(0.932) - 0.020, 0.932, z) }); } loft("quarterIn", S, new[] { false, true, true, true, true, true, true, false, false, false }); }
            { var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { -0.862, 0.932, 1.262 }, new[] { -1.00, 0.932, 1.250 }, new[] { -1.15, 0.932, 1.232 }, new[] { -1.27, 0.940, 1.215 }, new[] { -1.40, 0.945, 1.150 }, new[] { -1.62, 0.955, 1.020 } }) { double z = a[0]; Func<double, V3> p = y => new V3(GlassX(y) - 0.030 - 0.014 * Sm(-0.86, -0.95, z), y, z); S.Add(new[] { p(a[1] - 0.014), p(a[1] + (a[2] - a[1]) * 0.5), p(a[2]) }); } loft("pillarC", S, null); }
            { var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { -0.862, 1.262, 0.600 }, new[] { -1.00, 1.250, 0.585 }, new[] { -1.13, 1.232, 0.565 }, new[] { -1.27, 1.215, 0.34 } }) { double z = a[0]; V3 p = new V3(GlassX(a[1]) - 0.030 - 0.014 * Sm(-0.86, -0.95, z), a[1], z), c = Ceil(new V2(a[2], Max(-1.29, z))); S.Add(new[] { p, (p + c) * 0.5 + new V3(0.008, 0.010, 0), c }); } loft("cove", S, null); }
            { var S = new List<V3[]>(); foreach (double u in new[] { 0.0, 0.3, 0.6, 0.85, 1.0 }) { V3 g = Back(u, 1) + new V3(-0.006 * u, -0.012, 0.004), c = u > 0.99 ? new V3(GlassX(1.215) - 0.044, 1.215, -1.27) : Ceil(new V2(0.34 * u / 0.85, -1.350 + 0.06 * u * u)); S.Add(new[] { c, (c + g) * 0.5 + new V3(0, 0.004, 0), g }); } foreach (var l in S) for (int i = 0; i < l.Length; i++) l[i] = sd(l[i]); m.Loft(S, null, nu, nv, -s, Mat.Liner, false); }
            Behind(m, s);
        }
        // nothing to see beside the rear seat
        { var S = new List<V3[]>(); foreach (double x in new[] { -0.80, 0.0, 0.80 }) S.Add(new[] { new V3(x, 0.25, -1.50), new V3(x, 0.955, -1.50) }); m.Loft(S, null, 1, 1, 1, Mat.Black, false); }
        // shelf under the rear glass
        { var S = new List<V3[]>(); foreach (double u in new[] { -1.0, -0.8, -0.5, 0.0, 0.5, 0.8, 1.0 }) { V3 g = Back(u, 0) + new V3(0, 0.004, 0.010); S.Add(new[] { new V3(0.775 * u, 0.925, -1.52), new V3(0.775 * u, 0.948, -1.56), new V3(0.76 * u, g.y - 0.046, g.z + 0.044), g }); } m.Unwrap = "shelf"; m.UnwrapFine = 0.5; m.Loft(S, new[] { false, true, true, false }, 1, 1, 1, Mat.Liner, false); m.Unwrap = null; }
    }

    /// <summary>Black pieces behind the seams of the trim, where one would look out between two of them: around the side windows, beside the rear glass, at the foot of the windshield and of the panel beside the rear seat.</summary>
    static void Behind(Mesh3 m, double s)
    {
        Action<V3, V3, V3, V3, int, V3> quad = (a, b, c, d, mat, to) => m.FlatTo(new V3(a.x * s, a.y, a.z), new V3(b.x * s, b.y, b.z), new V3(c.x * s, c.y, c.z), new V3(d.x * s, d.y, d.z), mat, new V3(to.x * s, to.y, to.z));
        // around the side windows: it starts under the chrome frame and goes on behind the trim
        { var q = Mesh3.Pts(0.488, 0.936, 0.352, 1.054, 0.216, 1.172, 0.092, 1.279, 0.070, 1.2895, -0.15, 1.290, -0.4, 1.289, -0.6, 1.280, -0.80, 1.2695, -0.838, 1.260, -0.848, 1.236, -0.852, 1.10, -0.853, 0.975, -0.846, 0.946, -0.822, 0.9355, -0.708, 0.9355);
          V3 pi = new V3(0, 0, 0), po = pi; for (int i = 0; i < q.Count; i++) { V2 a = q[Max(0, i - 1)], b = q[Min(q.Count - 1, i + 1)]; double dz = b.x - a.x, dy = b.y - a.y, l = Sqrt(dz * dz + dy * dy), nz = -dy / l, ny = dz / l; if (nz * (q[i].x + 0.20) + ny * (q[i].y - 1.10) < 0) { nz = -nz; ny = -ny; } double w = q[i].x < -0.79 || q[i].y < 0.96 && q[i].x < 0 ? 0.045 : 0.022; Func<double, V3> at = k => { double y = q[i].y + ny * k; return new V3(GlassX(y) - 0.0115, y, q[i].x + nz * k); }; V3 ci = at(-0.003), co = at(w); if (i > 0) quad(pi, ci, co, po, Mat.Black, new V3(-1, 0, 0)); pi = ci; po = co; } }
        // from the edge of the rear glass to behind the wide pillar and down past the end of the shelf
        { V3 pa = new V3(0, 0, 0), pb = pa; int i = 0; foreach (double v in new[] { -0.3, 0.0, 0.25, 0.5, 0.75, 1.0 }) { V3 e = Back(1, Max(0, v)); double y = e.y, z = y > 1.150 ? -1.40 + (y - 1.150) * 2.0 : -1.62 + (y - 1.020) * 1.692; V3 a = e + new V3(-0.004, 0, 0), b = new V3(GlassX(y) - 0.034, y, Min(-1.20, z + 0.035)); if (v < 0) { a = a + new V3(0.020, -0.070, 0); b = b + new V3(0.004, -0.080, 0); } if (i++ > 0) quad(pa, pb, b, a, Mat.Black, new V3(-1, 0, 0.6)); pa = a; pb = b; } }
        // over the seam between the ceiling and the piece above the rear glass
        { V3 pa = new V3(0, 0, 0), pb = pa; int i = 0; foreach (double u in new[] { 0.0, 0.3, 0.6, 0.85, 1.0 }) { V3 c = u > 0.99 ? new V3(GlassX(1.215) - 0.044, 1.215, -1.27) : Ceil(new V2(0.34 * u / 0.85, -1.350 + 0.06 * u * u)), g = Back(u, 1) + new V3(-0.006 * u, -0.012, 0.004), a = u > 0.99 ? Ceil(new V2(0.545, -1.10)) : Ceil(new V2(c.x, c.z + 0.045)); a = a + new V3(0, 0.008, 0); V3 b = (c + g) * 0.5 + new V3(0, 0.007, 0); if (i++ > 0) quad(pa, pb, b, a, Mat.Black, new V3(0, -1, 0.2)); pa = a; pb = b; } }
        // foot of the windshield pillar, beside the end of the dashboard
        quad(new V3(0.815, 0.900, 0.480), new V3(0.815, 0.900, 0.572), new V3(0.812, 0.948, 0.572), new V3(0.812, 0.956, 0.480), Mat.Black, new V3(-1, 0, 0));
        // carpet between the end of the sill and the panel beside the rear seat
        quad(new V3(0.765, 0.249, -0.700), new V3(0.835, 0.249, -0.700), new V3(0.835, 0.249, -0.830), new V3(0.765, 0.249, -0.830), Mat.Carpet, new V3(0, 1, 0));
    }

    // ------------------------------------------------------------------ inner side of the doors
    public static V3 Card(V2 p)
    {
        double z = p.x, y = p.y, a = Sm(0.20, 0.06, z) * Sm(-0.70, -0.63, z), x; Func<double, double> prof = L(0.24, 0.846, 0.30, 0.806, 0.44, 0.796, 0.575, 0.782, 0.592, 0.782, 0.63, 0.780, 0.735, 0.776, 0.76, 0.774, 0.80, 0.780, 0.865, 0.776, 0.905, 0.774, 0.922, 0.786, 0.933, 0.806);
        x = prof(y); double arm = 0; if (y > 0.592 && y < 0.716) arm = y > 0.704 ? 1 - Sm(0.704, 0.716, y) : y < 0.625 ? Sm(0.592, 0.625, y) : 1; return new V3(x - 0.078 * a * arm, y, z);
    }
    static void DoorCards()
    {
        var d = new Mesh3(); var o = new List<V2>(); foreach (double[] a in new[] { new[] { 0.505, 0.250 }, new[] { 0.505, 0.933 }, new[] { -0.688, 0.933 }, new[] { -0.716, 0.88 }, new[] { -0.728, 0.80 }, new[] { -0.730, 0.55 }, new[] { -0.720, 0.250 } }) o.Add(new V2(a[0], a[1]));
        m2(d, o); d.Mirror(0, 0);
        // what is seen between both skins when it is open
        var e = new Mesh3(); { var S = new List<V3[]>(); foreach (double y in new[] { 0.215, 0.30, 0.42, 0.545, 0.68, 0.80, 0.90, 0.930 }) { V3 u = On(0.573, Min(y, 0.922)), c = Card(new V2(0.505, Max(0.25, y))); S.Add(new[] { u + new V3(-0.004, 0, -0.004), new V3(u.x - 0.02, y, 0.556), new V3(c.x + 0.02, y, 0.535), c }); } e.Loft(S, null, 1, 1, -1, Mat.Black, false); }
        { var S = new List<V3[]>(); foreach (double y in new[] { 0.215, 0.30, 0.42, 0.545, 0.68, 0.80, 0.90, 0.930 }) { double g = gapR(Min(0.93, y)); V3 u = On(g + 0.004, Min(y, 0.922)), c = Card(new V2(g + 0.034, Max(0.25, y))); S.Add(new[] { u, u + new V3(-0.03, 0, 0.002), c + new V3(0.01, 0, -0.026), c }); } e.Loft(S, null, 1, 1, -1, Mat.Black, false); }
        { var S = new List<V3[]>(); foreach (double z in new[] { 0.572, 0.1, -0.3, -0.744 }) S.Add(new[] { On(z, 0.214), new V3(Card(new V2(Max(-0.72, Min(0.505, z)), 0.25)).x, 0.250, Max(-0.72, Min(0.505, z))) }); e.Loft(S, null, 1, 1, 1, Mat.Black, false); } { var S = new List<V3[]>(); foreach (double z in new[] { 0.565, 0.1, -0.3, -0.722 }) { V3 c = Card(new V2(Max(-0.688, Min(0.505, z)), 0.933)); S.Add(new[] { c, new V3(0.822, 0.936, z) }); } e.Loft(S, null, 1, 1, 1, Mat.Black, false); } e.Mirror(0, 0);
        // the right half of each goes to the right door, the rest to the left one
        foreach (var piece in new[] { d, e }) { var r = Half(piece, 1); var l = Half(piece, -1); Piece["doorR"].Join(r); Piece["doorL"].Join(l); }
    }
    static Mesh3 Half(Mesh3 a, int s) { var r = new Mesh3(); var map = new Dictionary<int, int>(); for (int t = 0; t < a.M.Count; t++) { if (a.P[a.T[t * 3]].x * s < 0) continue; var id = new int[3]; for (int k = 0; k < 3; k++) { int v = a.T[t * 3 + k], n; if (!map.TryGetValue(v, out n)) { n = r.Add(a.P[v], a.N[v]); r.U[n] = a.U[v]; map[v] = n; } id[k] = n; } r.Tri(id[0], id[1], id[2], a.M[t], a.C[t]); } return r; }
    static void m2(Mesh3 d, List<V2> o)
    {
        Func<double, List<V2>> row = y => Mesh3.Pts(0.505, y, -0.73, y); d.Skin("card", o, null, new List<List<V2>> { row(0.44), row(0.592), row(0.625), row(0.704), row(0.716), row(0.76), row(0.80), row(0.865), row(0.905), row(0.922) }, Card, 1, Mat.Liner, 0.16, 0.10, 0, false, -1, 1.0);
        // pull strap, its two ends, inner handle and window switches
        { var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { 0.235, 0.004 }, new[] { 0.20, 0.017 }, new[] { 0.0, 0.024 }, new[] { -0.30, 0.024 }, new[] { -0.50, 0.017 }, new[] { -0.535, 0.004 } }) { double x = 0.7785 - a[1]; S.Add(new[] { new V3(x + 0.004, 0.8235, a[0]), new V3(x, 0.8255, a[0]), new V3(x, 0.8395, a[0]), new V3(x + 0.004, 0.8415, a[0]) }); } d.Loft(S, new[] { false, true, true, false }, Fine ? 2 : 1, 1, -1, Mat.Leather); }
        foreach (double z in new[] { 0.232, -0.532 }) d.Box(0.770, 0.8325, z, 0.014, 0.024, 0.040, 0.004, Mat.Chrome, 0, 0, 0); d.Box(0.700, 0.709, 0.045, 0.030, 0.008, 0.105, 0.002, Mat.Chrome, 0, 0, 0); d.Box(0.700, 0.709, -0.555, 0.026, 0.008, 0.075, 0.002, Mat.Chrome, 0, 0, 0); d.Box(0.779, 0.655, 0.235, 0.014, 0.034, 0.020, 0.003, Mat.Chrome, 0, 0, 0);
    }
    static void Visors() { foreach (int s in new[] { -1, 1 }) { var m = new Mesh3(); var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { 0.12, 0.5 }, new[] { 0.135, 0.9 }, new[] { 0.33, 1.0 }, new[] { 0.52, 0.9 }, new[] { 0.535, 0.5 } }) { double x = a[0], q = a[1]; V3 c = Ceil(new V2(x, 0.06)) + new V3(0, -0.013, 0.007); V3 d = new V3(0, -0.10, 0.995).Unit, u = new V3(0, 0.995, 0.10).Unit; double L2 = 0.070 * (0.85 + 0.15 * q), t = 0.0065 * q; S.Add(new[] { c - d * L2, c - d * (L2 * 0.9) - u * t, c + d * (L2 * 0.9) - u * t, c + d * L2, c + d * (L2 * 0.9) + u * t, c - d * (L2 * 0.9) + u * t, c - d * L2 }); } foreach (var l in S) for (int i = 0; i < l.Length; i++) l[i] = new V3(l[i].x * s, l[i].y, l[i].z); m.Unwrap = "visor"; m.UnwrapFine = 0.5; m.Loft(S, new[] { true, false, false, true, false, false, true }, 1, 1, s, Mat.Liner, true); m.Unwrap = null; Piece[s < 0 ? "visorL" : "visorR"] = m; } }
    static void Glove() { var m = new Mesh3(); Func<V2, V3> at = p => { double t = (0.745 - p.y) / 0.145; return new V3(p.x, p.y, 0.452 + 0.068 * t - 0.006); }; m.Skin("glove", Mesh3.Round(Mesh3.Pts(0.235, 0.620, 0.640, 0.620, 0.640, 0.738, 0.235, 0.738), 3, 0.008), null, null, at, -1, Mat.Liner, 0.2, 0.1, 0.022, true); V3 k = at(new V2(0.4375, 0.712)); m.Lathe(k, new V3(0, -0.35, -0.94).Unit, Fine ? 18 : 10, Mat.Chrome, 0, 0.011, 0.008, 0.011, 0.010, 0.009, 0.010, 0.0001); Piece["glove"] = m; }
}