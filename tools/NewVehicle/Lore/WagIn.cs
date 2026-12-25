using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The estate of 1982 from inside, its steering wheel, the snow and the lit faces.</summary>
static partial class Wag
{
    // the dashboard: its section (z, y) from the pad over the face to its lower edge
    public static readonly double[] DashZY = { 0.470, 0.955, 0.402, 0.960, 0.374, 0.946, 0.384, 0.934, 0.394, 0.854, 0.378, 0.846, 0.374, 0.774, 0.388, 0.766, 0.415, 0.733, 0.530, 0.722 };
    /// <summary>The face of the dashboard, where the gauges are.</summary>
    public static double Zface(double y) { return 0.394 - (y - 0.854) / 0.080 * 0.010; }
    // the picture of the gauges, 1024 x 512: one black panel with three round dials (real metres)
    public const double PlX0 = -0.592, PlX1 = -0.178, PlY0 = 0.8595, PlY1 = 0.9325, DashDpm = 1024 / (PlX1 - PlX0), DialR = 0.0345, DialY = 0.8960; public const int DashW = 1024, DashH = 512; public static readonly double[] DialX = { -0.504, -0.385, -0.266 };
    const double Fl = 0.345, Rf = 0.575, Zs = -1.290, ZE = -2.385, Tz = 0.770, Wx = 0.575, WbZ = -1.820;      // floor in front and behind, the step, the end, the front wall, the boxes over the wheels
    static readonly Func<double, double> Rx = L(-1.30, 0.800, -1.95, 0.795, -2.280, 0.755, ZE, 0.722);

    /// <summary>The inner edge of the opening behind.</summary>
    static V3 Hi(double y) { V3 a = H(y); return y < 0.9 ? v3(a.x - 0.010, y, ZE) : v3(a.x - 0.012, y - (y > 1.3 ? 0.016 : 0), a.z + (y > 1.39 ? 0.034 : 0.050)); }
    static V3 HiT(double x) { return HatchT(x) + v3(0, -0.034, 0.034); }
    static V3[][] Lining()
    {
        V3[] a = DnF(), b = DnR(); V3[] rail = { a[4], a[5], a[6], b[4], b[5], F(-1.500, 1.385, 0.055), F(-1.800, 1.379, 0.055), F(-1.880, 1.373, 0.055) }; var o = new V3[8][];
        for (int i = 0; i < 8; i++) { V3[] e = RoofRow(i); double dz = i == 0 ? -0.026 : 0; o[i] = new V3[5]; for (int j = 0; j < 4; j++) o[i][j] = i == 7 ? (j == 3 ? Hi(1.410) : HiT(new[] { 0, 0.300, 0.440 }[j])) : v3(e[j].x * 0.965, e[j].y - 0.034, e[j].z + dz); o[i][4] = rail[i]; } return o;
    }

    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0); V3[][] C = Lining(); V3[] n = DnF(), nr = DnR(), g = ShieldE(false);
        // floor, the step behind the rear bench, the toe board, the panel before the door
        r.Net("floor", "carpet", new List<V3[]> { new[] { v3(0, Fl + 0.020, Zs), v3(0.300, Fl, Zs), v3(0.822, Fl, Zs) }, new[] { v3(0, Fl + 0.020, 0.360), v3(0.300, Fl, 0.360), v3(0.822, Fl, 0.360) }, new[] { v3(0, 0.480, 0.560), v3(0.300, 0.460, 0.560), v3(0.822, 0.460, 0.560) }, new[] { v3(0, 0.640, 0.700), v3(0.300, 0.640, 0.700), v3(0.822, 0.640, 0.700) }, new[] { v3(0, 0.720, Tz - 0.004), v3(0.300, 0.720, Tz - 0.004), v3(0.822, 0.720, Tz - 0.004) }, new[] { v3(0, 0.930, Tz), v3(0.300, 0.930, Tz), v3(0.822, 0.930, Tz) } }, v3(0, 1, -0.4), 0.7);
        r.Net("floorB", "carpet", new List<double> { 0, Wx + 0.010 }.ConvertAll(x => new[] { v3(x, Fl, Zs), v3(x, Rf, Zs), v3(x, Rf, WbZ), v3(x, Rf, ZE) }), v3(0, 1, 0.3), 0.7); r.Flat("floorT", "carpet", up, 0.7, v3(Wx + 0.010, Rf, WbZ), v3(Rx(WbZ), Rf, WbZ), v3(Rx(-1.95), Rf, -1.95), v3(Rx(-2.28), Rf, -2.28), v3(Rx(ZE), Rf, ZE), v3(Wx + 0.010, Rf, ZE));
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(Zd(y), y)); V3 p = Cd(0.720, y); b.Add(v3(Min(p.x, 0.815), y, Tz + 0.004)); } a.Add(n[0]); b.Add(v3(0.768, 0.945, Tz + 0.004)); r.Net("kick", "vinyl", Pairs(a.ToArray(), b.ToArray()), into, 0.9); }
        // dashboard: from door to door, everything on it is painted; over the gauges a hood
        Func<double, double> ex = L(0.722, 0.822, 0.780, 0.826, 0.854, 0.822, 0.934, 0.798, 0.960, 0.776); Func<double, V3[]> sec = x => { var l = new V3[10]; for (int i = 0; i < 10; i++) { double y = DashZY[i * 2 + 1]; l[i] = v3(Abs(x) > 0.77 ? ex(y) * Sign(x) : x, y, DashZY[i * 2]); } return l; };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.78, -0.66, -0.35, 0, 0.35, 0.66, 0.78 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.7).Soft = 30; m.Zip("dashTop", "dash", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), up).Soft = 30;
        { V3[] e = sec(0.78); r.Net("dashEnd", "dash", new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9 }.ConvertAll(i => new[] { e[i], v3(e[i].x, e[i].y, 0.640) }), v3(1, 0, 0), 0.6); r.Flat("dashEndT", "dash", up, 0.7, g[3], n[1], n[0], v3(e[1].x, e[1].y, 0.640), e[1], e[0]); r.Net("dashLow", "dark", new List<V3[]> { new[] { v3(0, 0.722, 0.530), v3(0, 0.735, Tz) }, new[] { v3(0.66, 0.722, 0.530), v3(0.66, 0.735, Tz) }, new[] { e[9], v3(0.822, 0.735, Tz) } }, dn, 0.5); r.Zip("dashFoot", "dash", new[] { g[3], n[1], n[0] }, new[] { v3(0.768, 0.945, Tz + 0.004), v3(0.768, 0.945, Tz + 0.004) }, into, 0.5); }
        { var P = new List<V3[]>(); foreach (double[] k in new[] { new[] { -0.640, 0, 0.012 }, new[] { -0.614, 1, 0 }, new[] { -0.385, 1.25, 0 }, new[] { -0.156, 1, 0 }, new[] { -0.130, 0, 0.012 } }) { double t = Min(1, k[1]), h = 0.020 * k[1]; P.Add(new[] { v3(k[0], 0.9575, 0.450), v3(k[0], 0.9600 + h, 0.388), v3(k[0], 0.9480 + h * 0.95, 0.374 - 0.036 * t), v3(k[0], 0.9420 + h * 0.55, 0.378 - 0.018 * t) }); } m.Net("cowling", "dash", P, v3(0, 1, -0.7), 1.1); }
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.040, c1 = SteerAt + ax * 0.22; m.Rod("column", "dash", 0.036, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z);
        m.Box("brake", "rubber", v3(-0.420, 0.480, 0.490), v3(0.130, 0.058, 0.020), v3(30, 0, 0)); m.Box("brakeArm", "dark", v3(-0.420, 0.535, 0.535), v3(0.022, 0.110, 0.016), v3(36, 0, 0), "fb"); m.Box("gas", "rubber", v3(-0.265, 0.475, 0.510), v3(0.055, 0.180, 0.016), v3(38, 0, 0)); m.Box("park", "rubber", v3(-0.640, 0.505, 0.500), v3(0.060, 0.040, 0.016), v3(26, 0, 0)); m.Box("mirrorIn", "dark", v3(0, 1.335, 0.340), v3(0.215, 0.054, 0.020), v3(-8, 16, 0), "", 1.3); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.341, 0.348, 0, 1.396, 0.380);
        // from the middle of the dashboard a console runs down and back between the seats: switches, radio, lever, box with a padded lid
        { double[][] k = { new[] { 0.376, 0.848 }, new[] { 0.346, 0.700 }, new[] { 0.302, 0.560 }, new[] { 0.240, 0.498 }, new[] { -0.050, 0.470 }, new[] { -0.130, 0.470 }, new[] { -0.140, 0.545 }, new[] { -0.390, 0.550 }, new[] { -0.410, 0.520 } }; var P = new List<V3[]>(); foreach (double[] c in k) { double lo = Max(0.350, L(0.240, 0.35, 0.302, 0.38, 0.376, 0.72)(c[0])); P.Add(new[] { v3(-0.122, Min(lo, c[1] - 0.05), c[0]), v3(-0.114, c[1], c[0]), v3(0.114, c[1], c[0]), v3(0.122, Min(lo, c[1] - 0.05), c[0]) }); } m.Net("console", "black", P, p => v3(p.x, 0.3, -0.05), 1.4).Soft = 30; m.Flat("consoleB", "vinyl", v3(0, 0, -1), 0.7, P[8]); }
        m.Rod("lever", "grey", 0.008, 4, 0.000, 0.470, 0.090, 0.000, 0.560, 0.076, 0.000, 0.598, 0.062); m.Spin("knob", "dark", v3(0, 0.592, 0.065), v3(0, 0.91, -0.41), 6, false, 1.2, -0.004, 0.012, 0.014, 0.024, 0.034, 0.022, 0.044, 0.0001);
        Seats(m);
        // lining: header, roof, pillars; beside and behind
        r.Zip("headerIn", "cloth", new[] { g[9], g[8], g[7], g[6] }, new[] { C[0][0], C[0][1], C[0][2], C[0][3] }, v3(0, -1, -0.4), 0.7); r.Zip("pillarIn", "trimin", new[] { g[3], g[4], g[5], g[6], C[0][3] }, new[] { n[1], n[2], n[3], n[4] }, v3(-0.7, 0, -1), 0.8); r.Net("ceiling", "cloth", new List<V3[]>(C), p => v3(-p.x * 0.3, -1, 0), 0.6);
        double[] ws = Shrink(wA, 0.014); V3[] w1 = F(ws, 0.006), w2 = F(ws, 0.045); r.Net("windowInS", "gasket", Pairs(Closed(w1), Closed(w2)), p => v3(0, 1.17 - p.y, -1.68 - p.z), 0.7);
        V3[] po = F(sE, 0.055); po[0] = C[7][4]; V3 b2 = F(-1.600, Belt, 0.055), b1 = F(-1.950, Belt, 0.055), bf = F(-1.420, Belt, 0.055);
        r.Zip("sideIn", "trimin", Closed(w2), Closed(new[] { bf, nr[8], nr[7], nr[6], nr[5], C[5][4], C[6][4], po[0], po[1], po[2], po[3], po[4], po[5], b1, b2 }), into, 0.7);
        r.Net("postIn", "trimin", new List<int> { 0, 1, 2, 3, 4, 5 }.ConvertAll(i => new[] { po[i], Hi(yH[i]) }), v3(-1, -0.2, 0.3), 0.7);
        // the post behind the doors, the panels beside the load, the boxes over the wheels
        Func<double, double> zc = y => Cc(y) - 0.030; { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(Cc(y), y)); b.Add(v3(0.800, y, zc(y))); } a.Add(nr[8]); b.Add(bf); r.Net("post2", "trimin", Pairs(a.ToArray(), b.ToArray()), v3(-0.6, 0, 1), 0.7); }
        r.Net("trimR", "trimin", new List<V3[]> { new[] { bf, v3(Rx(-1.42), 0.880, -1.42), v3(Rx(-1.42), 0.720, -1.42) }, new[] { b2, v3(Rx(-1.60), 0.880, -1.60), v3(Rx(-1.60), 0.720, -1.60) }, new[] { b1, v3(Rx(-1.95), 0.880, -1.95), v3(Rx(-1.95), 0.720, -1.95) }, new[] { po[5], v3(Rx(-2.28), 0.880, -2.28), v3(Rx(-2.28), 0.720, -2.28) }, new[] { Hi(Belt), Hi(0.880), v3(Hi(0.785).x - 0.001, 0.720, ZE) } }, into, 0.8);
        { var a = new List<V3>(); foreach (double y in yc5) a.Add(v3(0.800, y, zc(y))); a.Add(v3(Rx(-1.42), 0.880, -1.42)); a.Add(v3(Rx(-1.42), 0.720, -1.42)); a.Add(v3(0.800, Fl, -1.42)); r.Flat("trimF", "trimin", into, 0.7, a.ToArray()); r.Flat("trimF2", "trimin", into, 0.7, v3(0.800, Ts, zc(Ts)), bf, v3(Rx(-1.42), 0.880, -1.42)); }
        r.Net("trimB", "trimin", new List<V3[]> { new[] { v3(Rx(WbZ), 0.720, WbZ), v3(Rx(WbZ), Rf - 0.004, WbZ) }, new[] { v3(Rx(-1.95), 0.720, -1.95), v3(Rx(-1.95), Rf - 0.004, -1.95) }, new[] { v3(Rx(-2.28), 0.720, -2.28), v3(Rx(-2.28), Rf - 0.004, -2.28) }, new[] { v3(Hi(0.785).x - 0.001, 0.720, ZE), v3(Hi(0.560).x, Rf - 0.004, ZE) } }, into, 0.8);
        r.Box("wheelBox", "carpet", v3((Wx + 0.815) / 2, 0.540, (WbZ - 0.990) / 2), v3(0.815 - Wx, 0.390, -0.990 - WbZ), v3(0, 0, 0), "rd", 0.7, 0.98);
        m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, 0.376 + off); V3[] fr = { at(0.180, 0.778, -0.006), at(0.640, 0.778, -0.006), at(0.640, 0.841, -0.002), at(0.180, 0.841, -0.002) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.012)); gl.Flat("glove", "dash", v3(0, 0, -1), 1.6, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dark", l, p => v3(p.x - 0.41, p.y - 0.8095, 0), 0.7); } gl.Box("latch", "dark", at(0.410, 0.812, -0.009), v3(0.070, 0.020, 0.012), v3(0, 0, 0), "f"); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.115, 1.370, 0.300), b = v3(0.520, 1.352, 0.255); vi.Box("visor", "cloth", (a + b) * 0.5, v3(0.405, 0.014, 0.100), v3(14, 6, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }
    public static readonly V3 GloveHinge = v3(0, 0.778, 0.376);

    static void Seats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends; dz moves it along the car
        Action<string, string, double[], double[], double, double, double> pad = (name, look, zy, xs, round, small, dz) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += (zy[i * 2] + dz) / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] + dz - cz) * (1 - (1 - k) * 0.5)); return l; };
            Sh s0 = null, l0 = null, r0 = null; for (int i = 0; i + 1 < xs.Length; i += 2) { double x0 = xs[i], x1 = xs[i + 1]; var P = new List<V3[]> { row(x0, small), row(x0 + round, 1), row(x1 - round, 1), row(x1, small) }; Sh a = m.Net(name, look, P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90), b = m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]), c = m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]); if (s0 == null) { s0 = a; l0 = b; r0 = c; } else { a.Of = s0; b.Of = l0; c.Of = r0; } }
        };
        const double df = -0.045, dr = 0.175; double[] two = { -0.690, -0.145, 0.145, 0.690 }; pad("seatF", "seat", new[] { -0.400, 0.40, -0.400, 0.50, -0.360, 0.545, -0.02, 0.570, 0.17, 0.580, 0.250, 0.535, 0.240, 0.44, 0.200, 0.38 }, two, 0.06, 0.78, df); pad("backF", "seat", new[] { -0.360, 0.47, -0.305, 0.535, -0.340, 0.71, -0.405, 0.940, -0.445, 1.000, -0.500, 0.985, -0.500, 0.71, -0.480, 0.47 }, two, 0.075, 0.74, df); foreach (int s in new[] { -1, 1 }) m.Box("seatBase", "dark", v3(0.418 * s, 0.365, -0.09 + df), v3(0.46, 0.070, 0.48), v3(0, 0, 0), "ud", 0.6);
        pad("headF", "seat", new[] { -0.425, 0.990, -0.420, 1.110, -0.445, 1.150, -0.490, 1.145, -0.505, 1.070, -0.490, 0.985 }, new[] { -0.535, -0.300, 0.300, 0.535 }, 0.04, 0.80, df);
        double[] rear = { -0.655, -0.012, 0.012, 0.655 }; pad("seatR", "seat", new[] { -1.44, 0.43, -1.43, 0.495, -1.10, 0.535, -0.93, 0.540, -0.865, 0.490, -0.885, 0.35 }, rear, 0.055, 0.80, dr); pad("backR", "seat", new[] { -1.440, 0.45, -1.365, 0.52, -1.395, 0.75, -1.425, 0.905, -1.450, 0.955, -1.500, 0.945, -1.500, 0.75, -1.490, 0.46 }, rear, 0.055, 0.80, dr);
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

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    /// <summary>The highest point of a piece over a place (x, z).</summary>
    static V3 TopOf(Pc p, double x, double z)
    {
        double best = double.NegativeInfinity; foreach (Sh s in p.S) for (int t = 0; t < s.Count; t++) { V3 a = s.P[s.T[t * 3]], b = s.P[s.T[t * 3 + 1]], c = s.P[s.T[t * 3 + 2]]; double d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Abs(d) < 1e-12) continue; double u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d; if (u < -1e-6 || v < -1e-6 || u + v > 1 + 1e-6) continue; best = Max(best, u * a.y + v * b.y + (1 - u - v) * c.y); }
        return v3(x, best, z);
    }
    static V3 HoodAt(V2 p) { return v3(p.x, HoodY(p.x, p.y), p.y); }
    static void Loosen()
    {
        var roof = new Pc("roof"); foreach (Sh s in Low["body"].S) if (s.Name == "roof") roof.S.Add(s); Func<V2, V3> on = a => { V3 q0 = TopOf(roof, a.x, a.y); return double.IsInfinity(q0.y) ? v3(a.x, 1.40, a.y) : q0; };
        Loose["snow_hood"] = Cad.SnowOn(HoodAt, -1, (u, v) => { double k = u * 2 - 1, x = 0.735 * k, a = Abs(k), z0 = 1.012 - 0.175 * a * a, z1 = 2.100 - 0.080 * a * a; return new V2(x, z0 + (z1 - z0) * v); }, 1.45, 1.10, 8, 6, 0.055, 3);
        // the long roof has two sheets of snow, so it can be half bare
        Loose["snow_roof"] = Cad.SnowOn(on, -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.372 - 0.085 * Pow(a, 3), z = -0.840 + (f + 0.840) * v; return new V2(k * L(-0.84, 0.615, 0.15, 0.610, 0.37, 0.575)(z), z); }, 1.22, 1.20, 7, 6, 0.060, 23);
        Loose["snow_trunk"] = Cad.SnowOn(on, -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), b = -2.020 + 0.055 * Pow(a, 3), z = b + (-0.730 - b) * v; return new V2(k * L(-2.02, 0.520, -1.85, 0.600, -0.70, 0.615)(z), z); }, 1.22, 1.28, 7, 6, 0.060, 11);
        // both round lamps shine; behind the red below the amber
        var gh = new Mesh3(); foreach (int i in new[] { 0, 1 }) { V3 c = i == 0 ? LampA : LampB1, nn = v3(0.07, 0.03, 1).Unit, ux = v3(nn.z, 0, -nn.x).Unit, uy = V3.Cross(nn, ux); double R = i == 0 ? LampRa : LampRb; double[] rr = { R - 0.016, R * 0.5, 0.012 }, hh = { 0.0075, 0.0200, 0.0225 }; int j = gh.Add(c + nn * 0.0228, nn); foreach (int w in new[] { 0, 1, 2 }) for (int k = 0; k < 14; k++) { double a = 2 * PI * k / 14; gh.Add(c + nn * hh[w] + ux * (rr[w] * Cos(a)) + uy * (rr[w] * Sin(a)), nn); } for (int k = 0; k < 14; k++) { int n = (k + 1) % 14; for (int w = 0; w < 2; w++) { int a = j + 1 + w * 14, b = a + 14; gh.Tri(a + k, a + n, b + n, Mat.Lamp); gh.Tri(a + k, b + n, b + k, Mat.Lamp); } gh.Tri(j, j + 29 + k, j + 29 + n, Mat.Lamp); } } gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); { Func<double, V3[]> row = y => new[] { J(y) + v3(0.012, 0, -0.004), Co(y) + v3(0.004, 0, -0.005), S(Ze(y), y) + v3(0.005, 0, -0.001) }; V3[] lo = row(0.545), hi = row(0.682); foreach (int k in new[] { 0, 1 }) { V3 nn = k == 0 ? v3(0.15, 0, -0.99) : v3(0.8, 0, -0.6); int i = gt.Add(lo[k], nn); gt.Add(hi[k], nn); gt.Add(lo[k + 1], nn); gt.Add(hi[k + 1], nn); gt.Tri(i, i + 1, i + 3, Mat.Red); gt.Tri(i, i + 3, i + 2, Mat.Red); } } gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        // the plate with the gauges in one piece
        var df = new Mesh3(); { V3 nn = v3(0, -0.124, -0.9923); Func<double, double, V3> at = (x, y) => v3(x, y, Zface(y)) + nn * 0.0012; int i = df.Add(at(PlX0, PlY0), nn); df.Add(at(PlX1, PlY0), nn); df.Add(at(PlX1, PlY1), nn); df.Add(at(PlX0, PlY1), nn); df.U[i] = Dot(PlX0, PlY0); df.U[i + 1] = Dot(PlX1, PlY0); df.U[i + 2] = Dot(PlX1, PlY1); df.U[i + 3] = Dot(PlX0, PlY1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
    /// <summary>Where a point of the plate lies on the picture of the gauges.</summary>
    static V2 Dot(double x, double y) { return new V2((x - PlX0) * DashDpm / DashW, 1 - (PlY1 - y) * DashDpm / DashH); }
}
