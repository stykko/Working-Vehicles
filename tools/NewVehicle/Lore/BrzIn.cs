using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The off-roader of 1970 from inside, its steering wheel, the snow and the lit faces.</summary>
static partial class Brz
{
    // the dashboard: its section (z, y) from the pad over the face to its lower edge
    public static readonly double[] DashZY = { 0.500, 1.366, 0.425, 1.354, 0.400, 1.332, 0.404, 1.305, 0.430, 1.110, 0.445, 1.085, 0.500, 1.070 };
    /// <summary>The face of the dashboard, where the gauges are.</summary>
    public static double Zface(double y) { return 0.430 - (y - 1.110) / 0.195 * 0.026; }
    // the plate with the gauges (real metres): two big round ones, the clock between them, two small ones in the lower corners, the window of the gear
    public const double PlX0 = -0.602, PlX1 = -0.217, PlY0 = 1.128, PlY1 = 1.288, DashDpm = 1024 / (PlX1 - PlX0), SpdX = -0.508, RevX = -0.311, BigY = 1.2180, BigR = 0.0560, ClockX = -0.4095, ClockY = 1.2400, ClockR = 0.0330, FuelX = -0.5745, TempX = -0.2445, SmallY = 1.1550, SmallR = 0.0215, GearY = 1.1650; public const int DashW = 1024, DashH = 512;
    const double Fl = 0.620, Rf = 0.772, Rx = 0.795;      // floor in front and behind, the panels beside the rear bench
    static readonly double[] yc5 = { 0.612, 0.78, 1.00, 1.165, Ts };

    static V3[][] Lining()
    {
        V3[] n = Dn(); Func<int, V3> rail = i => i == 0 ? n[4] : i == 1 ? n[5] : i == 2 ? n[6] : i == 3 ? n[7] : i == 4 ? F(-1.100, 1.786, 0.042) : i == 5 ? F(-1.700, 1.781, 0.042) : F(-1.940, 1.774, 0.042); var o = new V3[7][];
        for (int i = 0; i < 7; i++) { V3[] a = RoofRow(i); double dz = i == 0 ? -0.026 : i == 6 ? 0.052 : 0; o[i] = new V3[5]; for (int j = 0; j < 4; j++) o[i][j] = v3(a[j].x * 0.965, a[j].y - 0.036, a[j].z + dz); o[i][4] = rail(i); } return o;
    }

    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0); V3[][] C = Lining(); V3[] n = Dn(), g = ShieldE(false);
        // floor, the step before the rear bench, the toe board, the panel before the door
        r.Net("floor", "mat", new List<V3[]> { new[] { v3(0, Fl, -0.860), v3(0.862, Fl, -0.860) }, new[] { v3(0, Fl, 0.400), v3(0.862, Fl, 0.400) }, new[] { v3(0, 0.720, 0.600), v3(0.862, 0.720, 0.600) }, new[] { v3(0, 0.860, 0.745), v3(0.862, 0.860, 0.745) }, new[] { v3(0, 1.120, 0.752), v3(0.862, 1.120, 0.752) } }, v3(0, 1, -0.4), 0.7);
        r.Net("floorB", "mat", new List<V3[]> { new[] { v3(0, Fl, -0.860), v3(0, Rf, -0.862), v3(0, Rf, -0.880), v3(0, Rf, -1.80), v3(0, Rf, -2.256) }, new[] { v3(0.612, Fl, -0.860), v3(0.612, Rf, -0.862), v3(0.612, Rf, -0.880), v3(0.612, Rf, -1.80), v3(0.612, Rf, -2.256) } }, v3(0, 1, 0.3), 0.7);
        r.Net("floorS", "mat", new List<V3[]> { new[] { v3(0.612, Fl, -0.860), v3(0.612, Rf, -0.862), v3(0.612, Rf, -0.880) }, new[] { v3(Rx + 0.02, Fl, -0.860), v3(Rx + 0.02, Rf, -0.862), v3(Rx + 0.02, Rf, -0.880) } }, v3(0, 1, 0.3), 0.6); r.Flat("floorT", "mat", up, 0.6, v3(0.612, Rf, -1.80), v3(Rx + 0.02, Rf, -1.80), v3(Rx + 0.02, Rf, -2.256), v3(0.612, Rf, -2.256));
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(0.585, y)); V3 p = Cd(Df, y); b.Add(v3(p.x, y, 0.757)); } a.Add(n[0]); b.Add(v3(0.800, 1.300, 0.757)); r.Net("kick", "kick", Pairs(a.ToArray(), b.ToArray()), into, 0.9); }
        // dashboard: from door to door, everything on it is painted
        Func<double, double> ex = L(1.07, 0.822, Ts, 0.816, 1.305, 0.772, Belt, 0.738, 1.366, 0.722); Func<double, V3[]> sec = x => { var l = new V3[7]; for (int i = 0; i < 7; i++) { double y = DashZY[i * 2 + 1], z = DashZY[i * 2]; l[i] = v3(Abs(x) > 0.74 ? ex(y) * Sign(x) : x, y, Abs(x) > 0.74 && i > 0 ? z + 0.030 : z); } return l; };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.80, -0.70, -0.35, 0, 0.35, 0.70, 0.80 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.5).Soft = 30; m.Zip("dashTop", "dashpad", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), up, 0.8);
        { V3[] e = sec(0.80); r.Net("dashEnd", "dash", new List<int> { 1, 2, 3, 4, 5, 6 }.ConvertAll(i => new[] { e[i], v3(e[i].x, e[i].y, 0.600) }), v3(1, 0, 0), 0.6); r.Flat("dashEndT", "dashpad", up, 0.7, g[3], n[1], n[0], v3(e[1].x, e[1].y, 0.600), e[1], e[0]); r.Net("dashLow", "dark", new List<V3[]> { new[] { v3(0, 1.070, 0.500), v3(0, 1.110, 0.752) }, new[] { v3(0.70, 1.070, 0.500), v3(0.70, 1.110, 0.752) }, new[] { e[6], v3(0.862, 1.110, 0.752) } }, dn, 0.5); r.Zip("dashFoot", "dashpad", new[] { g[3], n[0] }, new[] { v3(0.800, 1.300, 0.757), v3(0.800, 1.300, 0.757) }, v3(-1, 0, 0), 0.5); }
        // column, pedals, the long lever on the floor, the box between the seats
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.030, c1 = SteerAt + ax * 0.580; m.Rod("column", "hub", 0.027, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); m.Rod("lever", "grey", 0.009, 4, 0.030, Fl, 0.235, 0.028, 0.830, 0.225, 0.010, 1.000, 0.175); m.Spin("knob", "knob", v3(0.010, 0.996, 0.176), v3(-0.1, 0.94, -0.30), 8, false, 1.4, -0.004, 0.010, 0.008, 0.022, 0.026, 0.026, 0.042, 0.018, 0.048, 0.0001); m.Spin("boot", "rubber", v3(0.030, Fl, 0.235), up, 8, false, 0.8, 0, 0.070, 0.020, 0.058, 0.055, 0.016);
        m.Box("brake", "rubber", v3(-0.440, 0.800, 0.520), v3(0.125, 0.066, 0.018), v3(28, 0, 0), "", 1.0); m.Rod("brakeArm", "dark", 0.010, 4, -0.440, 0.815, 0.530, -0.440, 0.980, 0.600, -0.440, 1.080, 0.600); m.Box("gas", "rubber", v3(-0.250, 0.775, 0.560), v3(0.060, 0.190, 0.014), v3(32, 0, 0), "b", 1.0); m.Box("park", "rubber", v3(-0.690, 0.830, 0.540), v3(0.070, 0.045, 0.014), v3(24, 0, 0), "b", 0.8);
        m.Box("console", "vinyl", v3(0, 0.790, -0.210), v3(0.236, 0.340, 0.430), v3(0, 0, 0), "d", 1.0, 0.94); m.Box("consoleTop", "vinyl", v3(0, 0.972, -0.255), v3(0.232, 0.030, 0.320), v3(0, 0, 0), "", 1.1, 0.94); m.Box("cups", "bumper", v3(0, 0.966, -0.045), v3(0.215, 0.014, 0.085), v3(0, 0, 0), "db", 1.1);
        foreach (int s in new[] { -1, 1 }) { m.Box("vent", "dashpad", v3(0.700 * s, 1.062, 0.455), v3(0.105, 0.095, 0.090), v3(0, 0, 0), "f", 1.3); m.Spin("speaker", "dashpad", v3(0.852 * s, 0.900, 0.665), v3(-s, 0, 0), 10, true, 1.0, 0, 0.075, 0.016, 0.070, 0.020, 0.0001); }
        m.Box("mirrorIn", "dark", v3(0, 1.728, 0.350), v3(0.225, 0.056, 0.018), v3(-10, 15, 0), "", 1.2); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.735, 0.358, 0, 1.812, 0.385);
        Seats(m);
        // lining: header, roof, pillars; beside and behind, the shell of the hard top is bare inside
        r.Zip("headerIn", "roofin", new[] { g[9], g[8], g[7], g[6] }, new[] { C[0][0], C[0][1], C[0][2], C[0][3] }, v3(0, -1, -0.4), 0.7); r.Zip("pillarIn", "paint", new[] { g[3], g[4], g[5], g[6], C[0][3] }, new[] { n[0], n[1], n[2], n[3], n[4] }, v3(-0.7, 0, -1), 0.8); r.Net("ceiling", "roofin", new List<V3[]>(C), p => v3(-p.x * 0.3, -1, 0), 0.6);
        double[] ws = Shrink(wA, 0.020); V3[] w1 = F(ws, 0.012), w2 = F(ws, 0.045); r.Net("windowIn", "gasket", Pairs(Closed(w1), Closed(w2)), p => v3(0, 1.58 - p.y, -1.15 - p.z), 0.7);
        V3 b0 = F(-2.196, Belt, 0.042), b1 = F(-1.65, Belt, 0.042), b2 = F(-1.0, Belt, 0.042); r.Zip("sideIn", "roofin", Closed(w2), Closed(new[] { F(-0.430, Belt, 0.050), n[11], n[10], n[9], n[8], n[7], C[4][4], C[5][4], C[6][4], F(-1.995, 1.700, 0.042), F(-2.102, 1.52, 0.042), b0, b1, b2 }), into, 0.7);
        V3[] q1 = RearE(0, 0.008), q2 = RearE(0, 0.045); r.Net("windowInR", "gasket", Pairs(q1, q2), p => v3(-p.x, 1.578 - p.y, 0), 0.7); r.Zip("rearIn", "roofin", q2, new[] { Rp(0, Belt, 0.045), Rp(0.42, Belt, 0.045), b0, F(-2.102, 1.52, 0.042), F(-1.995, 1.700, 0.042), C[6][4], C[6][3], C[6][2], C[6][1], C[6][0] }, v3(0, 0, 1), 0.7);
        // the panels beside the rear bench, the post behind the door, the boxes over the wheels
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(-0.388, y)); b.Add(v3(Rx, y, -0.430)); } a.Add(n[11]); b.Add(F(-0.430, Belt, 0.050)); r.Net("post", "paint", Pairs(a.ToArray(), b.ToArray()), v3(-0.6, 0, 1), 0.7); }
        r.Net("trimR", "card", new List<V3[]> { new[] { F(-0.430, Belt, 0.050), v3(Rx, Ts, -0.430), v3(Rx, 1.038, -0.430) }, new[] { b2, v3(Rx, Ts, -1.0), v3(Rx, 1.038, -1.0) }, new[] { b1, v3(Rx, Ts, -1.65), v3(Rx, 1.038, -1.65) }, new[] { b0, v3(Rx, Ts, -2.256), v3(Rx, 1.038, -2.256) } }, into, 0.8);
        r.Flat("trimF", "card", into, 0.8, v3(Rx, 1.038, -0.430), v3(Rx, 1.038, -0.890), v3(Rx, Fl, -0.890), v3(Rx, Fl, -0.430)); r.Flat("trimB", "card", into, 0.8, v3(Rx, 1.038, -1.800), v3(Rx, 1.038, -2.256), v3(Rx, Rf - 0.004, -2.256), v3(Rx, Rf - 0.004, -1.800));
        r.Net("sideFloor", "mat", new List<V3[]> { new[] { v3(Rx, Fl, -0.430), v3(0.862, Fl, -0.388) }, new[] { v3(Rx, Fl, -0.400), v3(0.862, Fl, -0.380) } }, up, 0.4); r.Box("wheelBox", "mat", v3(0.699, 0.9075, -1.345), v3(0.200, 0.275, 0.950), v3(0, 0, 0), "rd", 0.7, 0.97);
        // over the tailgate the gate of the hard top closes the opening
        r.Net("rearSill", "roofin", new List<V3[]> { new[] { Rp(0, Belt, 0.045), Rp(0, Belt) }, new[] { Rp(0.42, Belt, 0.045), Rp(0.42, Belt) }, new[] { b0, F(-2.238, Belt) } }, dn, 0.5); r.Flat("rearCorner", "paint", v3(-0.3, 0, 1), 0.6, b0, F(-2.238, Belt), v3(0.780, Belt, -2.255), v3(0.780, 0.772, -2.255), v3(Rx, 0.772, -2.256), v3(Rx, Ts, -2.256));
        m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, Zface(y) + off); V3[] fr = { at(0.180, 1.122, -0.008), at(0.605, 1.122, -0.008), at(0.605, 1.288, -0.008), at(0.180, 1.288, -0.008) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.014)); gl.Flat("glove", "dash", v3(0, 0, -1), 1.4, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dash", l, p => v3(p.x - 0.392, p.y - 1.205, 0), 0.7); } gl.Spin("latch", "knob", at(0.392, 1.262, -0.008), v3(0, 0, -1), 8, false, 1.2, 0, 0.013, 0.010, 0.012, 0.012, 0.0001); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.110, 1.768, 0.318), b = v3(0.560, 1.756, 0.292); vi.Box("visor", "vinyl", (a + b) * 0.5, v3(0.445, 0.014, 0.135), v3(26, 3, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }
    public static readonly V3 GloveHinge = v3(0, 1.122, Zface(1.122));

    static void Seats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends
        Action<string, double[], double[], double, double> pad = (name, zy, xs, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            Sh s0 = null, l0 = null, r0 = null; for (int i = 0; i + 1 < xs.Length; i += 2) { double x0 = xs[i], x1 = xs[i + 1]; var P = new List<V3[]> { row(x0, small), row(x0 + round, 1), row(x1 - round, 1), row(x1, small) }; Sh a = m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 1.0).Way(90), b = m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]), c = m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]); if (s0 == null) { s0 = a; l0 = b; r0 = c; } else { a.Of = s0; b.Of = l0; c.Of = r0; } }
        };
        double[] two = { -0.670, -0.160, 0.160, 0.670 }, one = { -0.580, 0.580 };
        pad("seatF", new[] { -0.455, 0.800, -0.455, 0.920, -0.400, 0.952, -0.060, 0.982, 0.095, 0.985, 0.165, 0.940, 0.155, 0.860, 0.120, 0.800 }, two, 0.060, 0.78); pad("backF", new[] { -0.420, 0.900, -0.355, 0.965, -0.395, 1.140, -0.462, 1.360, -0.498, 1.425, -0.560, 1.415, -0.562, 1.140, -0.540, 0.900 }, two, 0.075, 0.74);
        foreach (int s in new[] { -1, 1 }) m.Box("seatBase", "dark", v3(0.415 * s, 0.712, -0.140), v3(0.400, 0.184, 0.440), v3(0, 0, 0), "ud", 0.6);
        pad("seatR", new[] { -1.460, 0.900, -1.460, 1.005, -1.400, 1.030, -1.080, 1.052, -0.960, 1.052, -0.895, 1.010, -0.905, 0.935, -0.940, 0.900 }, one, 0.055, 0.80); pad("backR", new[] { -1.440, 0.980, -1.385, 1.040, -1.425, 1.220, -1.470, 1.400, -1.502, 1.455, -1.558, 1.445, -1.565, 1.200, -1.545, 0.980 }, one, 0.075, 0.76); m.Box("benchBase", "dark", v3(0, 0.840, -1.190), v3(0.860, 0.140, 0.420), v3(0, 0, 0), "ud", 0.6);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a black ring, two broad spokes that hang a little, a box in the middle
        var w = new Pc("steering"); const int n = 16, k = 5; const double Rr = 0.198, Rt = 0.0125; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = Rr + Rt * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), Rt * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * Rr, p.y / c * Rr, 0); }, 1.4);
        foreach (int g in new[] { 1, -1 })
        {
            V3[] u = { v3(0.045 * g, 0.034, 0.020), v3(0.110 * g, 0.022, 0.014), v3(0.192 * g, -0.006, 0.004) }, l = { v3(0.045 * g, -0.036, 0.018), v3(0.110 * g, -0.034, 0.010), v3(0.188 * g, -0.052, 0.002) }; V3 back = v3(0, 0, -0.018);
            w.Net("spoke", "spoke", Pairs(u, l), v3(0, 0, 1), 1.2); w.Net("spokeB", "spoke", Pairs(Array.ConvertAll(u, p => p + back), Array.ConvertAll(l, p => p + back)), v3(0, 0, -1), 0.6); w.Net("spokeU", "spoke", Pairs(u, Array.ConvertAll(u, p => p + back)), v3(0, 1, 0), 0.6); w.Net("spokeD", "spoke", Pairs(l, Array.ConvertAll(l, p => p + back)), v3(0, -1, 0), 0.6);
        }
        w.Box("hub", "hub", v3(0, 0.002, 0.014), v3(0.118, 0.092, 0.050), v3(0, 0, 0), "b", 1.6, 0.84); w.Spin("hubB", "hub", v3(0, 0, -0.004), v3(0, 0, -1), 8, false, 0.8, 0, 0.046, 0.030, 0.034);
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
        Pc hood = Low["hood"]; var roof = new Pc("roof"); foreach (Sh s in Low["body"].S) if (s.Name == "roof") roof.S.Add(s);
        Func<V2, V3> safe(Pc p, double y0) { return a => { V3 q0 = TopOf(p, a.x, a.y); return double.IsInfinity(q0.y) ? v3(a.x, y0, a.y) : q0; }; }
        Loose["snow_hood"] = Cad.SnowOn(safe(hood, 1.20), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), z0 = 0.850 + 0.02 * a * a, z1 = 2.045 - 0.055 * Pow(a, 3), z = z0 + (z1 - z0) * v; return new V2(k * L(0.85, 0.810, 1.60, 0.812, 1.92, 0.796, 2.045, 0.760)(z), z); }, 1.60, 1.20, 8, 6, 0.060, 5);
        // the long roof has two sheets of snow, so it can be half bare
        Loose["snow_roof"] = Cad.SnowOn(safe(roof, 1.80), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.372 - 0.085 * Pow(a, 3), z = -0.860 + (f + 0.860) * v; return new V2(k * L(-0.86, 0.705, 0.10, 0.700, 0.38, 0.655)(z), z); }, 1.40, 1.15, 7, 6, 0.065, 23);
        Loose["snow_trunk"] = Cad.SnowOn(safe(roof, 1.80), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), b = -1.985 + 0.040 * Pow(a, 3), z = b + (-0.735 - b) * v; return new V2(k * L(-1.99, 0.675, -1.70, 0.705, -0.73, 0.705)(z), z); }, 1.40, 1.18, 7, 6, 0.065, 11);
        var gh = new Mesh3(); gh.Lathe(Lamp, LampAxis, 12, Mat.Lamp, 0.0160, 0.086, 0.0285, 0.050, 0.0325, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); { Sh t = null; foreach (Sh s in Low["body"].S) if (s.Name == "tail" && t == null) t = s; var row = new List<V3[]>(); foreach (double y in new[] { 1.048, 0.95, 0.838 }) { double k = y > 0.95 ? (y - 0.95) / 0.202 : (0.95 - y) / 0.128; int a = 3, b = y > 0.95 ? 0 : 6; var l = new V3[3]; for (int j = 0; j < 3; j++) l[j] = Mix(t.P[a + j], t.P[b + j], k); row.Add(new[] { Mix(l[0], l[1], 0.14) + v3(0.001, 0, -0.004), l[1] + v3(0.003, 0, -0.004), Mix(l[1], l[2], 0.66) + v3(0.004, 0, -0.002) }); } int i0 = -1; foreach (V3[] l in row) foreach (V3 p in l) { int j = gt.Add(p, v3(0.3, 0, -0.95)); if (i0 < 0) i0 = j; } for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { int c = i0 + a * 3 + b; gt.Tri(c, c + 1, c + 4, Mat.Red); gt.Tri(c, c + 4, c + 3, Mat.Red); } gt.Mirror(0, 0); } Loose["glow_tail"] = gt;
        // the plate with the gauges in one piece
        var df = new Mesh3(); { V3 nn = v3(0, -0.1322, -0.9912); Func<double, double, V3> at = (x, y) => v3(x, y, Zface(y)) + nn * 0.0022; int i = df.Add(at(PlX0, PlY0), nn); df.Add(at(PlX1, PlY0), nn); df.Add(at(PlX1, PlY1), nn); df.Add(at(PlX0, PlY1), nn); df.U[i] = Dot(PlX0, PlY0); df.U[i + 1] = Dot(PlX1, PlY0); df.U[i + 2] = Dot(PlX1, PlY1); df.U[i + 3] = Dot(PlX0, PlY1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
    /// <summary>Where a point of the plate lies on the picture of the gauges.</summary>
    static V2 Dot(double x, double y) { return new V2((x - PlX0) * DashDpm / DashW, 1 - (PlY1 - y) * DashDpm / DashH); }
}
