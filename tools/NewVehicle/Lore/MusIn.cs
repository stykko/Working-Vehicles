using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The sporty hatchback of 1987 from inside, its steering wheel, the snow and the lit faces.</summary>
static partial class Mus
{
    // the dashboard: its section (z, y) from the pad over the face to its lower edge
    public static readonly double[] DashZY = { 0.560, 0.925, 0.470, 0.914, 0.440, 0.895, 0.443, 0.872, 0.465, 0.700, 0.482, 0.635, 0.560, 0.615 };
    /// <summary>The face of the dashboard, where the gauges are.</summary>
    public static double Zface(double y) { return 0.465 - (y - 0.700) / 0.172 * 0.022; }
    // the plate with the gauges (real metres): revs, speed, between them the clock and the window of the gear, a pair of small ones at each end
    public const double PlX0 = -0.525, PlX1 = -0.185, PlY0 = 0.735, PlY1 = 0.860, DashDpm = 1024 / (PlX1 - PlX0), RevX = -0.4370, SpdX = -0.2730, BigY = 0.7975, BigR = 0.0465, ClockX = -0.3550, ClockY = 0.8290, ClockR = 0.0215, GearY = 0.7680, FuelX = -0.2055, FuelY = 0.7640, OilY = 0.8240, VoltX = -0.5045, SmallR = 0.0185; public const int DashW = 1024, DashH = 512;
    const double Fl = 0.255, Rf = 0.560, Rx = 0.700, Bx = 0.555, Zs = -0.640, Tz = 0.768;      // floor in front and behind, the side panels, the boxes over the wheels, the front wall

    static readonly V3[] Hi = Array.ConvertAll(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, i => i == 8 ? new V3(0.700, 0.792, Zl(0.742) + 0.060) : H[i] + new V3(-0.046, -0.032, i == 0 ? 0.026 : i == 7 ? 0.012 : 0.006));
    static V3 SillIn(double x) { return v3(Min(x, 0.700), 0.792, Zl(x) + 0.060); }
    static V3[][] Lining()
    {
        V3[] a = Dn(); V3[] rail = { a[4], a[5], F(-0.230, 1.284, 0.050), a[6], F(-0.760, Yr(-0.760), 0.050), Hi[0] }; var o = new V3[6][];
        for (int i = 0; i < 6; i++) { V3[] e = RoofRow(i); double dz = i == 0 ? -0.026 : i == 5 ? 0.028 : 0; o[i] = new V3[5]; for (int j = 0; j < 4; j++) o[i][j] = v3(e[j].x * 0.945, e[j].y - 0.032, e[j].z + dz); o[i][4] = rail[i]; } return o;
    }

    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0); V3[][] C = Lining(); V3[] n = Dn(), g = ShieldE(false);
        // floor, toe board, the riser under the rear seat, the load behind it with the boxes over the wheels
        r.Net("floor", "mat", new List<V3[]> { new[] { v3(0, Fl, -0.845), v3(0.790, Fl, -0.845) }, new[] { v3(0, Fl, 0.480), v3(0.790, Fl, 0.480) }, new[] { v3(0, 0.300, 0.620), v3(0.790, 0.300, 0.620) }, new[] { v3(0, 0.460, 0.725), v3(0.790, 0.460, 0.725) }, new[] { v3(0, 0.640, Tz - 0.006), v3(0.800, 0.640, Tz - 0.006) } }, v3(0, 1, -0.4), 0.7);
        r.Net("load", "mat", new List<double> { 0, 0.185, Bx }.ConvertAll(x => { V3 s = SillIn(x); return new[] { v3(x, Rf, -1.060), v3(x, Rf, -1.660), v3(x, Rf, s.z), s }; }), v3(0, 1, 0.3), 0.7); { V3 a = SillIn(Bx), b = SillIn(0.742); r.Net("loadC", "mat", new List<V3[]> { new[] { v3(Bx, Rf, -1.660), v3(Rx, Rf, -1.660) }, new[] { v3(Bx, Rf, a.z), v3(Rx, Rf, b.z) }, new[] { a, b } }, v3(0, 1, 0.3), 0.7); }
        r.Net("boxW", "card", new List<V3[]> { new[] { v3(Bx, Fl, -0.845), v3(0.790, Fl, -0.845) }, new[] { v3(Bx, 0.705, -0.845), v3(0.790, 0.705, -0.845) } }, v3(0, 0, 1), 0.6); r.Net("boxT", "card", new List<V3[]> { new[] { v3(Bx, 0.705, -0.845), v3(Rx, 0.705, -0.845) }, new[] { v3(Bx, 0.705, -1.660), v3(Rx, 0.705, -1.660) } }, up, 0.7); r.Net("boxS", "card", new List<V3[]> { new[] { v3(Bx, 0.705, -0.845), v3(Bx, Fl, -0.845) }, new[] { v3(Bx, 0.705, -1.660), v3(Bx, Fl, -1.660) } }, into, 0.7); r.Flat("boxB", "card", v3(0, 0, -1), 0.6, v3(Bx, 0.705, -1.660), v3(Rx, 0.705, -1.660), v3(Rx, Rf, -1.660), v3(Bx, Rf, -1.660));
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(Zd(y), y)); V3 p = Cd(0.760, y); b.Add(v3(p.x, y, Tz + 0.004)); } a.Add(n[0]); b.Add(v3(0.720, 0.880, Tz + 0.004)); r.Net("kick", "kick", Pairs(a.ToArray(), b.ToArray()), into, 0.9); }
        // dashboard: from door to door, everything on it is painted
        Func<double, double> ex = L(0.615, 0.778, 0.700, 0.782, 0.872, 0.764, 0.895, 0.752, 0.925, 0.728); Func<double, V3[]> sec = x => { var l = new V3[7]; for (int i = 0; i < 7; i++) { double y = DashZY[i * 2 + 1], z = DashZY[i * 2]; l[i] = v3(Abs(x) > 0.72 ? ex(y) * Sign(x) : x, y, Abs(x) > 0.72 && i > 0 ? z + 0.025 : z); } return l; };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.75, -0.66, -0.35, 0, 0.35, 0.66, 0.75 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.5).Soft = 30; m.Zip("dashTop", "dashpad", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), up, 0.8);
        { V3[] e = sec(0.75); r.Net("dashEnd", "dash", new List<int> { 1, 2, 3, 4, 5, 6 }.ConvertAll(i => new[] { e[i], v3(e[i].x, e[i].y, e[i].y > 0.86 ? 0.585 : 0.740) }), v3(1, 0, 0), 0.6); r.Flat("dashEndT", "dashpad", up, 0.7, g[3], n[1], n[0], v3(e[1].x, e[1].y, 0.585), e[1], e[0]); r.Net("dashLow", "dark", new List<V3[]> { new[] { v3(0, 0.615, 0.560), v3(0, 0.632, Tz) }, new[] { v3(0.66, 0.615, 0.560), v3(0.66, 0.632, Tz) }, new[] { e[6], v3(0.800, 0.632, Tz) } }, dn, 0.5); r.Zip("dashFoot", "dashpad", new[] { g[3], n[1], n[0] }, new[] { v3(0.720, 0.880, Tz + 0.004), v3(0.720, 0.880, Tz + 0.004) }, v3(-1, 0, 0), 0.5); }
        m.Box("brow", "dashbox", v3(-0.355, 0.903, 0.420), v3(0.440, 0.026, 0.085), v3(-4, 0, 0), "f", 1.1, 0.96); m.Box("stack", "dash", v3(0, 0.535, 0.530), v3(0.250, 0.230, 0.110), v3(-6, 0, 0), "f", 1.3);
        // column with the stalk of the wipers, pedals, the console with the lever of the gears and of the brake
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.030, c1 = SteerAt + ax * 0.400; m.Rod("column", "hub", 0.042, 8, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); m.Rod("lever", "hub", 0.010, 4, -0.385, 0.755, 0.268, -0.505, 0.768, 0.262);
        m.Box("console", "vinyl", v3(0, 0.345, 0.050), v3(0.215, 0.180, 0.950), v3(0, 0, 0), "", 1.1, 0.86); m.Box("shiftBox", "dark", v3(0, 0.442, 0.165), v3(0.120, 0.016, 0.230), v3(0, 0, 0), "", 1.1); m.Rod("shift", "grey", 0.008, 5, 0, 0.440, 0.170, 0, 0.600, 0.125); m.Spin("shiftKnob", "knob", v3(0, 0.590, 0.128), v3(0, 0.96, -0.27), 8, false, 1.1, -0.004, 0.013, 0.012, 0.024, 0.038, 0.028, 0.058, 0.021, 0.064, 0.0001); m.Box("hand", "dark", v3(0.055, 0.455, -0.150), v3(0.030, 0.030, 0.230), v3(-8, 0, 0), "", 0.9);
        m.Box("brake", "rubber", v3(-0.385, 0.450, 0.610), v3(0.130, 0.062, 0.018), v3(28, 0, 0), "", 1.0); m.Rod("brakeArm", "dark", 0.010, 4, -0.385, 0.465, 0.620, -0.385, 0.600, 0.670, -0.385, 0.660, 0.670); m.Box("gas", "rubber", v3(-0.225, 0.410, 0.630), v3(0.056, 0.150, 0.014), v3(32, 0, 0), "b", 1.0);
        m.Box("mirrorIn", "dark", v3(0, 1.225, 0.170), v3(0.205, 0.052, 0.018), v3(-10, 15, 0), "", 1.2); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.222, 0.168, 0, 1.285, 0.225);
        Seats(m);
        // lining: header, roof, pillars; beside and behind
        r.Zip("headerIn", "roofin", new[] { g[9], g[8], g[7], g[6] }, new[] { C[0][0], C[0][1], C[0][2], C[0][3] }, v3(0, -1, -0.4), 0.7); r.Zip("pillarIn", "roofin", new[] { g[3], g[4], g[5], g[6], C[0][3] }, new[] { n[1], n[2], n[3], n[4] }, v3(-0.7, 0, -1), 0.8); r.Net("ceiling", "roofin", new List<V3[]>(C), p => v3(-p.x * 0.3, -1, 0), 0.6);
        double[] ws = Shrink(wA, 0.012); V3[] w1 = F(ws, 0.005), w2 = F(ws, 0.042); r.Net("windowIn", "gasket", Pairs(Closed(w1), Closed(w2)), p => v3(0, 1.08 - p.y, -0.85 - p.z), 0.7);
        V3 b1 = F(-1.420, Belt, 0.050), b2 = F(-0.980, Belt, 0.050); r.Zip("sideIn", "roofin", Closed(w2), Closed(new[] { n[9], n[8], n[7], n[6], C[4][4], Hi[0], Hi[1], Hi[2], Hi[3], Hi[4], Hi[5], b1, b2 }), v3(-1, -0.4, 0), 0.7);
        // the edge of the opening under the hatch
        r.Net("jamb", "paint", new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 }.ConvertAll(i => new[] { H[i], Hi[i] }), v3(-0.6, -0.2, 0), 0.8); r.Net("jambT", "paint", new List<V3[]> { new[] { HatchT(0), C[5][0] }, new[] { HatchT(rx[1]), C[5][1] }, new[] { HatchT(rx[2]), C[5][2] }, new[] { HatchT(rx[3]), C[5][3] }, new[] { H[0], Hi[0] } }, v3(0, -0.5, -1), 0.8); r.Flat("jambE", "paint", v3(-0.4, 1, 0), 0.8, H[8], v3(0.742, 0.814, Zl(0.742) + 0.028), Hi[8]);
        // side panels: behind the door, beside the seat, beside the load
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(-0.583, y)); b.Add(v3(Rx, y, Zs)); } a.Add(n[9]); b.Add(F(-0.660, Belt, 0.050)); r.Net("post2", "card", Pairs(a.ToArray(), b.ToArray()), v3(-0.6, 0, 1), 0.7); }
        r.Net("trimR", "card", new List<V3[]> { new[] { F(-0.660, Belt, 0.050), v3(Rx, 0.845, Zs), v3(Rx, 0.705, Zs) }, new[] { F(-0.845, Belt, 0.050), v3(Rx, 0.845, -0.845), v3(Rx, 0.705, -0.845) }, new[] { b2, v3(Rx, 0.845, -0.980), v3(Rx, 0.705, -0.980) }, new[] { b1, v3(Rx, 0.838, -1.420), v3(Rx, 0.705, -1.420) }, new[] { Hi[5], v3(Rx, 0.800, -1.700), v3(Rx, 0.705, -1.660) }, new[] { Hi[6], v3(Rx, 0.780, -1.850), v3(Rx, 0.705, -1.850) }, new[] { Hi[8], v3(Rx, 0.760, Hi[8].z), v3(Rx, 0.705, Hi[8].z) } }, into, 0.8); r.Flat("trimE", "card", into, 0.8, Hi[6], Hi[7], Hi[8]);
        r.Flat("trimF", "card", into, 0.8, v3(Rx, 0.705, Zs), v3(Rx, 0.705, -0.845), v3(Rx, Fl - 0.004, -0.845), v3(Rx, Fl - 0.004, Zs)); r.Flat("trimB", "card", into, 0.8, v3(Rx, 0.705, -1.660), v3(Rx, 0.705, Hi[8].z), v3(Rx, Rf - 0.004, Hi[8].z), v3(Rx, Rf - 0.004, -1.660));
        m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, Zface(y) + off); V3[] fr = { at(GlX0, GlY0, -0.008), at(GlX1, GlY0, -0.008), at(GlX1, GlY1, -0.008), at(GlX0, GlY1, -0.008) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.014)); gl.Flat("glove", "dash", v3(0, 0, -1), 1.4, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dash", l, p => v3(p.x - (GlX0 + GlX1) / 2, p.y - (GlY0 + GlY1) / 2, 0), 0.7); } Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.095, 1.268, 0.165), b = v3(0.470, 1.256, 0.143); vi.Box("visor", "roofin", (a + b) * 0.5, v3(0.375, 0.012, 0.100), v3(14, 3, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }
    public const double GlX0 = 0.205, GlX1 = 0.625, GlY0 = 0.706, GlY1 = 0.806;
    public static readonly V3 GloveHinge = v3(0, GlY0, Zface(GlY0));

    static void Seats(Pc m)
    {
        // a cushion as wide as the seat: its section, drawn a little smaller at both ends
        Action<string, double[], double, double, double, double> pad = (name, zy, mid, half, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(mid + x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var P = new List<V3[]> { row(-half, small), row(-half + round, 1), row(half - round, 1), row(half, small) }; m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 1.1).Way(90); m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]); m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]);
        };
        foreach (int s in new[] { -1, 1 })
        {
            double x = 0.355 * s; pad("seatF", new[] { -0.350, 0.340, -0.350, 0.440, -0.290, 0.468, 0.040, 0.506, 0.145, 0.508, 0.200, 0.468, 0.190, 0.385, 0.160, 0.340 }, x, 0.245, 0.062, 0.76); pad("backF", new[] { -0.320, 0.430, -0.265, 0.495, -0.290, 0.640, -0.375, 0.880, -0.410, 0.965, -0.470, 0.958, -0.462, 0.660, -0.430, 0.430 }, x, 0.240, 0.068, 0.72);
            m.Box("seatBase", "dark", v3(x, 0.300, -0.080), v3(0.400, 0.095, 0.440), v3(0, 0, 0), "ud", 0.6); m.Box("rest", "seat", v3(x, 1.040, -0.460), v3(0.235, 0.118, 0.066), v3(-10, 0, 0), "", 1.0, 0.86); m.Rod("restRod", "grey", 0.006, 4, x - 0.045, 0.945, -0.445, x - 0.045, 1.000, -0.455); m.Rod("restRod", "grey", 0.006, 4, x + 0.045, 0.945, -0.445, x + 0.045, 1.000, -0.455);
            pad("seatR", new[] { -1.060, 0.400, -1.060, 0.470, -1.000, 0.490, -0.730, 0.520, -0.650, 0.520, -0.600, 0.480, -0.608, 0.420, -0.630, 0.390 }, 0.275 * s, 0.272, 0.060, 0.78);
        }
        pad("backR", new[] { -0.990, 0.470, -0.945, 0.520, -0.975, 0.650, -1.055, 0.820, -1.085, 0.862, -1.140, 0.856, -1.130, 0.680, -1.085, 0.470 }, 0, 0.690, 0.055, 0.80); m.Box("benchBase", "dark", v3(0, 0.330, -0.830), v3(1.100, 0.160, 0.420), v3(0, 0, 0), "ud", 0.6);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a thick black ring, a broad spoke to each side, a large round pad
        var w = new Pc("steering"); const int n = 16, k = 5; const double Rr = 0.183, Rt = 0.0150; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = Rr + Rt * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), Rt * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * Rr, p.y / c * Rr, 0); }, 1.4);
        foreach (int g in new[] { 1, -1 })
        {
            double a = -13 * PI / 180; V3 e = v3(Cos(a) * g, Sin(a), 0), s = v3(-Sin(a) * g, Cos(a), 0); V3[] u = { e * 0.050 + s * 0.030 + v3(0, 0, 0.018), e * 0.110 + s * 0.024 + v3(0, 0, 0.012), e * 0.176 + s * 0.034 + v3(0, 0, 0.004) }, l = { e * 0.050 + s * -0.046 + v3(0, 0, 0.018), e * 0.110 + s * -0.040 + v3(0, 0, 0.012), e * 0.172 + s * -0.052 + v3(0, 0, 0.004) }; V3 back = v3(0, 0, -0.018);
            w.Net("spoke", "spoke", Pairs(u, l), v3(0, 0, 1), 1.2); w.Net("spokeB", "spoke", Pairs(Array.ConvertAll(u, p => p + back), Array.ConvertAll(l, p => p + back)), v3(0, 0, -1), 0.6); w.Net("spokeU", "spoke", Pairs(u, Array.ConvertAll(u, p => p + back)), s, 0.6); w.Net("spokeD", "spoke", Pairs(l, Array.ConvertAll(l, p => p + back)), s * -1, 0.6);
        }
        w.Spin("hub", "hub", v3(0, -0.004, 0.004), v3(0, 0, 1), 12, true, 1.5, -0.024, 0.058, 0.018, 0.076, 0.036, 0.066, 0.041, 0.0001);
        V3 f = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + f * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
    }

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    /// <summary>The highest point of a piece over a place (x, z).</summary>
    static V3 TopOf(Pc p, double x, double z)
    {
        double best = double.NegativeInfinity; foreach (Sh s in p.S) for (int t = 0; t < s.Count; t++) { V3 a = s.P[s.T[t * 3]], b = s.P[s.T[t * 3 + 1]], c = s.P[s.T[t * 3 + 2]]; double d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Abs(d) < 1e-12) continue; double u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d; if (u < -1e-6 || v < -1e-6 || u + v > 1 + 1e-6) continue; best = Max(best, u * a.y + v * b.y + (1 - u - v) * c.y); }
        return v3(x, best, z);
    }
    static void Loosen()
    {
        Pc hood = Low["hood"], hatch = Low["trunk"]; var roof = new Pc("roof"); foreach (Sh s in Low["body"].S) if (s.Name == "roof") roof.S.Add(s);
        Func<V2, V3> safe(Pc p, double y0) { return a => { V3 q0 = TopOf(p, a.x, a.y); return double.IsInfinity(q0.y) ? v3(a.x, y0, a.y) : q0; }; }
        Loose["snow_hood"] = Cad.SnowOn(safe(hood, 0.70), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), z0 = 0.945 - 0.110 * a * a, z1 = 2.030 - 0.085 * Pow(a, 3), z = z0 + (z1 - z0) * v; return new V2(k * L(0.82, 0.620, 1.22, 0.590, 1.62, 0.545, 2.03, 0.500)(z), z); }, 1.50, 0.80, 8, 6, 0.055, 5);
        Loose["snow_roof"] = Cad.SnowOn(safe(roof, 1.28), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.165 - 0.050 * Pow(a, 3), b = -0.955 + 0.045 * a * a, z = b + (f - b) * v; return new V2(k * L(-0.95, 0.545, -0.40, 0.555, 0.16, 0.520)(z), z); }, 1.40, 1.10, 7, 6, 0.060, 23);
        Loose["snow_trunk"] = Cad.SnowOn(safe(hatch, 0.90), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), b = -2.150 + 0.090 * Pow(a, 3), z = b + (-1.740 - b) * v; return new V2(k * L(-2.15, 0.590, -1.74, 0.630)(z), z); }, 1.30, 0.78, 7, 4, 0.045, 11);
        Func<Mesh3, V3[], V3, int, bool> pane = (me, p, nn, mat) => { int i0 = -1; foreach (V3 a in p) { int j = me.Add(a, nn); if (i0 < 0) i0 = j; } me.Tri(i0, i0 + 1, i0 + 3, mat); me.Tri(i0, i0 + 3, i0 + 2, mat); return true; };
        var gh = new Mesh3(); { Func<double, double, V3> at = (t, v) => Mix(Mix(lB[2], lB[3], t), Mix(lT[2], lT[3], t), v) + v3(0.0008, 0.0024, 0.0055); pane(gh, new[] { at(0.93, 0.08), at(0.93, 0.92), at(0.05, 0.08), at(0.05, 0.92) }, v3(0.12, 0.3, 0.95), Mat.Lamp); } gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); { Func<double, double, V3> t = (x, y) => v3(x, y, Zl(x) - 0.020 * (LampT - y) / 0.164 - 0.004), k = (f, y) => Mix(t(0.742, y), v3(0.800, y, -2.050 - 0.030 * (LampT - y) / 0.164), f); Func<double, double, double, double, V3[]> bx = (x0, x1, y0, y1) => new[] { t(x0, y0), t(x0, y1), t(x1, y0), t(x1, y1) }; pane(gt, bx(0.212, 0.400, 0.656, 0.728), v3(0.05, 0, -1), Mat.Red); pane(gt, bx(0.400, 0.582, 0.656, 0.728), v3(0.10, 0, -1), Mat.Red); pane(gt, bx(0.602, 0.742, 0.658, 0.803), v3(0.4, 0, -0.9), Mat.Red); pane(gt, new[] { k(0, 0.658), k(0, 0.803), k(0.9, 0.658), k(0.9, 0.803) }, v3(0.7, 0, -0.7), Mat.Red); } gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        // the plate with the gauges in one piece
        var df = new Mesh3(); { V3 nn = v3(0, -0.1269, -0.9919); Func<double, double, V3> at = (x, y) => v3(x, y, Zface(y)) + nn * 0.0022; int i = df.Add(at(PlX0, PlY0), nn); df.Add(at(PlX1, PlY0), nn); df.Add(at(PlX1, PlY1), nn); df.Add(at(PlX0, PlY1), nn); df.U[i] = Dot(PlX0, PlY0); df.U[i + 1] = Dot(PlX1, PlY0); df.U[i + 2] = Dot(PlX1, PlY1); df.U[i + 3] = Dot(PlX0, PlY1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
    /// <summary>Where a point of the plate lies on the picture of the gauges.</summary>
    static V2 Dot(double x, double y) { return new V2((x - PlX0) * DashDpm / DashW, 1 - (PlY1 - y) * DashDpm / DashH); }
}