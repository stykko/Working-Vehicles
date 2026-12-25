using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The family truck of 1994 from inside, its steering wheel, the snow and the lit faces.</summary>
static partial class Sub
{
    // the dashboard: its section (z, y) from the pad over the face to its lower edge
    public static readonly double[] DashZY = { 0.875, 1.311, 0.800, 1.299, 0.775, 1.277, 0.779, 1.250, 0.805, 1.055, 0.824, 0.985, 0.900, 0.960 };
    /// <summary>The face of the dashboard, where the gauges are.</summary>
    public static double Zface(double y) { return 0.805 - (y - 1.055) / 0.195 * 0.026; }
    // the plate with the gauges (real metres): two small ones above each other, speed, revs, the clock and under it the window of the gear
    public const double PlX0 = -0.602, PlX1 = -0.217, PlY0 = 1.078, PlY1 = 1.238, DashDpm = 1024 / (PlX1 - PlX0), SpdX = -0.4760, BigY = 1.1580, BigR = 0.0600, RevX = -0.3560, RevR = 0.0510, ClockX = -0.2600, ClockY = 1.1930, ClockR = 0.0300, FuelX = -0.5700, FuelY = 1.1960, TempX = -0.5700, TempY = 1.1280, SmallR = 0.0275, GearY = 1.1180; public const int DashW = 1024, DashH = 512;
    const double Fl = 0.570, Rf = 0.760, Rx = 0.860, Zs = -1.170, ZE = -2.766, Tz = 1.086;      // floor in front and behind, the panels beside the load, the step, the end, the front wall

    static V3[][] Lining()
    {
        V3[] a = DnF(), b = DnR(); V3[] rail = { a[4], a[5], a[6], b[4], b[5], F(-1.600, 1.812, 0.055), F(-2.300, 1.796, 0.055), F(-2.372, 1.786, 0.055) }; var o = new V3[8][];
        for (int i = 0; i < 8; i++) { V3[] e = RoofRow(i); double dz = i == 0 ? -0.026 : i == 7 ? 0.052 : 0; o[i] = new V3[5]; for (int j = 0; j < 4; j++) o[i][j] = v3(e[j].x * 0.965, e[j].y - 0.036, e[j].z + dz); o[i][4] = rail[i]; } return o;
    }

    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0); V3[][] C = Lining(); V3[] n = DnF(), nr = DnR(), g = ShieldE(false);
        // floor, the step under the rear bench, the toe board, the panel before the door
        r.Net("floor", "mat", new List<V3[]> { new[] { v3(0, Fl, Zs), v3(0.892, Fl, Zs) }, new[] { v3(0, Fl, 0.800), v3(0.892, Fl, 0.800) }, new[] { v3(0, 0.670, 0.970), v3(0.892, 0.670, 0.970) }, new[] { v3(0, 0.820, Tz - 0.006), v3(0.892, 0.820, Tz - 0.006) }, new[] { v3(0, 1.090, Tz), v3(0.892, 1.090, Tz) } }, v3(0, 1, -0.4), 0.7);
        r.Net("floorB", "mat", new List<V3[]> { new[] { v3(0, Fl, Zs), v3(0, Rf, Zs), v3(0, Rf, -1.215), v3(0, Rf, -2.080), v3(0, Rf, ZE) }, new[] { v3(0.612, Fl, Zs), v3(0.612, Rf, Zs), v3(0.612, Rf, -1.215), v3(0.612, Rf, -2.080), v3(0.612, Rf, ZE) } }, v3(0, 1, 0.3), 0.7);
        r.Net("floorS", "mat", new List<V3[]> { new[] { v3(0.612, Fl, Zs), v3(0.612, Rf, Zs), v3(0.612, Rf, -1.215) }, new[] { v3(Rx + 0.02, Fl, Zs), v3(Rx + 0.02, Rf, Zs), v3(Rx + 0.02, Rf, -1.215) } }, v3(0, 1, 0.3), 0.6); r.Flat("floorT", "mat", up, 0.6, v3(0.612, Rf, -2.080), v3(Rx + 0.02, Rf, -2.080), v3(Rx + 0.02, Rf, ZE), v3(0.612, Rf, ZE));
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(Zd(y), y)); V3 p = Cd(1.080, y); b.Add(v3(p.x, y, Tz + 0.004)); } a.Add(n[0]); b.Add(v3(0.838, 1.275, Tz + 0.004)); r.Net("kick", "kick", Pairs(a.ToArray(), b.ToArray()), into, 0.9); }
        // dashboard: from door to door, everything on it is painted
        Func<double, double> ex = L(0.96, 0.884, 1.055, 0.880, 1.20, 0.868, 1.25, 0.846, 1.28, 0.836, 1.311, 0.812); Func<double, V3[]> sec = x => { var l = new V3[7]; for (int i = 0; i < 7; i++) { double y = DashZY[i * 2 + 1], z = DashZY[i * 2]; l[i] = v3(Abs(x) > 0.80 ? ex(y) * Sign(x) : x, y, Abs(x) > 0.80 && i > 0 ? z + 0.030 : z); } return l; };
        var D = new List<V3[]>(); foreach (double x in new[] { -0.86, -0.75, -0.35, 0, 0.35, 0.75, 0.86 }) D.Add(sec(x)); m.Net("dash", "dash", D, v3(0, 0.2, -1), 1.5).Soft = 30; m.Zip("dashTop", "dashpad", Row(uW, u => Shield(u, 0)), D.ConvertAll(d => d[0]).ToArray(), up, 0.8);
        { V3[] e = sec(0.86); r.Net("dashEnd", "dash", new List<int> { 1, 2, 3, 4, 5, 6 }.ConvertAll(i => new[] { e[i], v3(e[i].x, e[i].y, 1.040) }), v3(1, 0, 0), 0.6); r.Flat("dashEndT", "dashpad", up, 0.7, g[3], n[1], n[0], v3(e[1].x, e[1].y, 1.040), e[1], e[0]); r.Net("dashLow", "dark", new List<V3[]> { new[] { v3(0, 0.960, 0.900), v3(0, 0.985, Tz) }, new[] { v3(0.75, 0.960, 0.900), v3(0.75, 0.985, Tz) }, new[] { e[6], v3(0.892, 0.985, Tz) } }, dn, 0.5); r.Zip("dashFoot", "dashpad", new[] { g[3], n[1], n[0] }, new[] { v3(0.838, 1.275, Tz + 0.004), v3(0.838, 1.275, Tz + 0.004) }, v3(-1, 0, 0), 0.5); }
        // column with its lever, pedals, the small console of the four-wheel drive on the floor
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.030, c1 = SteerAt + ax * 0.420; m.Rod("column", "hub", 0.034, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); m.Rod("lever", "hub", 0.008, 4, -0.385, 1.095, 0.660, -0.290, 1.180, 0.650, -0.165, 1.262, 0.632); m.Spin("knob", "knob", v3(-0.170, 1.259, 0.633), v3(0.80, 0.58, -0.13), 6, false, 1.2, 0, 0.012, 0.012, 0.015, 0.045, 0.013, 0.050, 0.0001);
        m.Box("console", "vinyl", v3(0.060, 0.640, 0.760), v3(0.210, 0.150, 0.360), v3(14, 0, 0), "", 1.2, 0.86); m.Rod("lever4", "dark", 0.009, 4, 0.080, 0.700, 0.740, 0.085, 0.830, 0.690); m.Spin("knob4", "knob", v3(0.085, 0.825, 0.692), v3(0, 0.93, -0.36), 8, false, 1.0, -0.004, 0.010, 0.010, 0.022, 0.030, 0.024, 0.044, 0.0001);
        m.Box("brake", "rubber", v3(-0.440, 0.755, 0.915), v3(0.140, 0.066, 0.018), v3(28, 0, 0), "", 1.0); m.Rod("brakeArm", "dark", 0.010, 4, -0.440, 0.770, 0.925, -0.440, 0.930, 0.985, -0.440, 1.030, 0.985); m.Box("gas", "rubber", v3(-0.235, 0.720, 0.945), v3(0.060, 0.170, 0.014), v3(32, 0, 0), "b", 1.0); m.Box("park", "rubber", v3(-0.740, 0.790, 0.930), v3(0.070, 0.045, 0.014), v3(24, 0, 0), "b", 0.8); m.Box("tray", "dash", v3(0.020, 0.965, 0.850), v3(0.240, 0.070, 0.110), v3(0, 0, 0), "b", 1.2);
        m.Box("mirrorIn", "dark", v3(0, 1.728, 0.560), v3(0.240, 0.060, 0.018), v3(-10, 15, 0), "", 1.2); m.Rod("mirrorStem", "dark", 0.007, 4, 0, 1.735, 0.568, 0, 1.806, 0.600);
        Seats(m);
        // lining: header, roof, pillars; beside and behind
        r.Zip("headerIn", "roofin", new[] { g[9], g[8], g[7], g[6] }, new[] { C[0][0], C[0][1], C[0][2], C[0][3] }, v3(0, -1, -0.4), 0.7); r.Zip("pillarIn", "roofin", new[] { g[3], g[4], g[5], g[6], C[0][3] }, new[] { n[1], n[2], n[3], n[4] }, v3(-0.7, 0, -1), 0.8); r.Net("ceiling", "roofin", new List<V3[]>(C), p => v3(-p.x * 0.3, -1, 0), 0.6);
        double[] ws = Shrink(wA, 0.012); V3[] w1 = F(ws, 0.006), w2 = F(ws, 0.045); r.Net("windowIn", "gasket", Pairs(Closed(w1), Closed(w2)), p => v3(0, 1.54 - p.y, -1.90 - p.z), 0.7);
        V3 b0 = F(Ze + 0.022, Belt, 0.052), b1 = F(-2.200, Belt, 0.055), b2 = F(-1.600, Belt, 0.055); var up3 = new[] { F(-2.460, 1.720, 0.052), F(-2.556, 1.600, 0.052), F(-2.650, 1.450, 0.052) };
        r.Zip("sideIn", "roofin", Closed(w2), Closed(new[] { F(-1.250, Belt, 0.055), nr[8], nr[7], nr[6], nr[5], C[5][4], C[6][4], C[7][4], up3[0], up3[1], up3[2], b0, b1, b2 }), into, 0.7);
        V3[] q1 = RearE(0, 0.006), q2 = RearE(0, 0.045); r.Net("windowInR", "gasket", Pairs(q1, q2), p => v3(-p.x, 1.527 - p.y, 0), 0.7); r.Zip("rearIn", "roofin", q2, new[] { Rp(0, Belt, 0.045), Rp(0.42, Belt, 0.045), b0, up3[2], up3[1], up3[0], C[7][4], C[7][3], C[7][2], C[7][1], C[7][0] }, v3(0, 0, 1), 0.7);
        // the panels beside the load, the post behind the doors, the boxes over the wheels
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in yc5) { a.Add(Cd(Dc, y)); b.Add(v3(Rx, y, -1.085)); } a.Add(nr[8]); b.Add(F(-1.250, Belt, 0.055)); r.Net("post2", "roofin", Pairs(a.ToArray(), b.ToArray()), v3(-0.6, 0, 1), 0.7); }
        r.Net("trimR", "card", new List<V3[]> { new[] { F(-1.250, Belt, 0.055), v3(Rx, Ts, -1.085), v3(Rx, 1.018, -1.085) }, new[] { b2, v3(Rx, Ts, -1.600), v3(Rx, 1.018, -1.600) }, new[] { b1, v3(Rx, Ts, -2.200), v3(Rx, 1.018, -2.200) }, new[] { b0, v3(Rx, Ts, ZE), v3(Rx, 1.018, ZE) } }, into, 0.8);
        r.Flat("trimF", "card", into, 0.8, v3(Rx, 1.018, -1.085), v3(Rx, 1.018, -1.215), v3(Rx, Fl, -1.215), v3(Rx, Fl, -1.085)); r.Flat("trimB", "card", into, 0.8, v3(Rx, 1.018, -2.080), v3(Rx, 1.018, ZE), v3(Rx, Rf - 0.004, ZE), v3(Rx, Rf - 0.004, -2.080));
        r.Net("sideFloor", "mat", new List<V3[]> { new[] { v3(Rx, Fl, -1.090), v3(0.892, Fl, -1.050) }, new[] { v3(Rx, Fl, -1.060), v3(0.892, Fl, -1.035) } }, up, 0.4); r.Box("wheelBox", "card", v3(0.742, 0.889, -1.6475), v3(0.250, 0.262, 0.890), v3(0, 0, 0), "rd", 0.7, 0.97);
        // over the tailgate the frame of the rear window closes the opening
        r.Net("rearSill", "roofin", new List<V3[]> { new[] { Rp(0, Belt, 0.045), Rp(0, Belt) }, new[] { Rp(0.42, Belt, 0.045), Rp(0.42, Belt) }, new[] { b0, F(Ze, Belt) } }, dn, 0.5); r.Flat("rearCorner", "paint", v3(-0.3, 0, 1), 0.6, b0, F(Ze, Belt), v3(0.780, Belt, -2.765), v3(0.780, 0.760, -2.765), v3(Rx, 0.760, ZE), v3(Rx, Ts, ZE));
        m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, Zface(y) + off); V3[] fr = { at(0.235, 1.082, -0.008), at(0.680, 1.082, -0.008), at(0.680, 1.236, -0.008), at(0.235, 1.236, -0.008) }, bk = Array.ConvertAll(fr, p => p + v3(0, 0, 0.014)); gl.Flat("glove", "dash", v3(0, 0, -1), 1.4, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dash", l, p => v3(p.x - 0.4575, p.y - 1.159, 0), 0.7); } Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.110, 1.764, 0.535), b = v3(0.560, 1.752, 0.505); vi.Box("visor", "roofin", (a + b) * 0.5, v3(0.445, 0.014, 0.135), v3(26, 3, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }
    public static readonly V3 GloveHinge = v3(0, 1.082, Zface(1.082));

    static void Seats(Pc m)
    {
        // a bench from side to side: its section, drawn a little smaller at both ends
        Action<string, double[], double, double, double> pad = (name, zy, half, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var P = new List<V3[]> { row(-half, small), row(-half + round, 1), row(half - round, 1), row(half, small) }; m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 1.1).Way(90); m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]); m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]);
        };
        pad("seatF", new[] { -0.080, 0.750, -0.080, 0.870, -0.025, 0.902, 0.315, 0.932, 0.470, 0.935, 0.545, 0.890, 0.535, 0.800, 0.500, 0.750 }, 0.735, 0.070, 0.78); pad("backF", new[] { -0.045, 0.850, 0.020, 0.915, -0.020, 1.090, -0.090, 1.330, -0.126, 1.395, -0.188, 1.385, -0.192, 1.090, -0.170, 0.850 }, 0.735, 0.085, 0.76);
        m.Box("seatBase", "dark", v3(0, 0.665, 0.215), v3(1.300, 0.190, 0.500), v3(0, 0, 0), "ud", 0.6);
        pad("seatR", new[] { -1.100, 0.735, -1.100, 0.845, -1.040, 0.880, -0.700, 0.908, -0.590, 0.908, -0.530, 0.865, -0.540, 0.785, -0.575, 0.735 }, 0.735, 0.065, 0.80); pad("backR", new[] { -1.060, 0.830, -1.005, 0.895, -1.045, 1.080, -1.095, 1.300, -1.128, 1.360, -1.184, 1.350, -1.190, 1.080, -1.170, 0.830 }, 0.735, 0.080, 0.77);
        m.Box("benchBase", "dark", v3(0, 0.655, -0.840), v3(1.300, 0.170, 0.420), v3(0, 0, 0), "ud", 0.6);
        // headrests on the front bench
        foreach (int s in new[] { -1, 1 }) m.Box("rest", "vinyl", v3(0.410 * s, 1.445, -0.155), v3(0.270, 0.130, 0.075), v3(-8, 0, 0), "", 0.9, 0.86);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a black ring, four spokes, a round box in the middle
        var w = new Pc("steering"); const int n = 16, k = 5; const double Rr = 0.196, Rt = 0.0135; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = Rr + Rt * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), Rt * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * Rr, p.y / c * Rr, 0); }, 1.4);
        foreach (int g in new[] { 1, -1 }) foreach (double deg in new[] { 14.0, -48.0 })
        {
            double a = deg * PI / 180; V3 e = v3(Cos(a) * g, Sin(a), 0), s = v3(-Sin(a) * g, Cos(a), 0) * 1; V3[] u = { e * 0.050 + s * 0.026 + v3(0, 0, 0.016), e * 0.110 + s * 0.017 + v3(0, 0, 0.012), e * 0.190 + s * 0.022 + v3(0, 0, 0.004) }, l = { e * 0.050 + s * -0.026 + v3(0, 0, 0.016), e * 0.110 + s * -0.017 + v3(0, 0, 0.012), e * 0.190 + s * -0.022 + v3(0, 0, 0.004) }; V3 back = v3(0, 0, -0.018);
            w.Net("spoke", "spoke", Pairs(u, l), v3(0, 0, 1), 1.2); w.Net("spokeB", "spoke", Pairs(Array.ConvertAll(u, p => p + back), Array.ConvertAll(l, p => p + back)), v3(0, 0, -1), 0.6); w.Net("spokeU", "spoke", Pairs(u, Array.ConvertAll(u, p => p + back)), s, 0.6); w.Net("spokeD", "spoke", Pairs(l, Array.ConvertAll(l, p => p + back)), s * -1, 0.6);
        }
        w.Spin("hub", "hub", v3(0, 0, 0.004), v3(0, 0, 1), 12, true, 1.5, -0.024, 0.052, 0.020, 0.066, 0.034, 0.058, 0.038, 0.0001);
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
        Loose["snow_hood"] = Cad.SnowOn(safe(hood, 1.20), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), z0 = 1.225 - 0.055 * a * a, z1 = 2.360 - 0.055 * Pow(a, 3), z = z0 + (z1 - z0) * v; return new V2(k * L(1.15, 0.755, 1.90, 0.755, 2.20, 0.735, 2.36, 0.690)(z), z); }, 1.50, 1.18, 8, 6, 0.060, 5);
        // the long roof has two sheets of snow, so it can be half bare
        Loose["snow_roof"] = Cad.SnowOn(safe(roof, 1.80), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.572 - 0.070 * Pow(a, 3), z = -1.040 + (f + 1.040) * v; return new V2(k * L(-1.04, 0.700, 0.30, 0.695, 0.57, 0.640)(z), z); }, 1.40, 1.60, 7, 7, 0.065, 23);
        Loose["snow_trunk"] = Cad.SnowOn(safe(roof, 1.80), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), b = -2.515 + 0.075 * Pow(a, 3), z = b + (-0.915 - b) * v; return new V2(k * L(-2.51, 0.660, -2.20, 0.700, -0.90, 0.700)(z), z); }, 1.40, 1.58, 7, 7, 0.065, 11);
        // the upper lamps shine, and so do the ambers beside them
        Func<Mesh3, V3[], V3, int, bool> pane = (me, p, nn, mat) => { int i0 = -1; foreach (V3 a in p) { int j = me.Add(a, nn); if (i0 < 0) i0 = j; } for (int i = 0; i + 3 < p.Length; i += 2) { me.Tri(i0 + i, i0 + i + 1, i0 + i + 3, mat); me.Tri(i0 + i, i0 + i + 3, i0 + i + 2, mat); } return true; };
        var gh = new Mesh3(); { Func<double, double, V3> at = (t, y) => Mix(N(1, y, 0.018), N(2, y, 0.018), t); pane(gh, new[] { at(0.12, 0.998), at(0.12, 1.078), at(0.93, 0.998), at(0.93, 1.078) }, v3(0.12, 0, 0.99), Mat.Lamp); } gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); { Sh t = null; foreach (Sh s in Low["body"].S) if (s.Name == "tail" && t == null) t = s; foreach (int row in new[] { 9, 3 }) { var p = new List<V3>(); foreach (int c in new[] { 0, 1, 2 }) { V3 off = c == 2 ? v3(0.004, 0, -0.001) : v3(0.002, 0, -0.004); V3 lo = t.P[row + c], hi = t.P[row - 3 + c]; if (c == 0) { lo = Mix(lo, t.P[row + 1], 0.12); hi = Mix(hi, t.P[row - 2], 0.12); } p.Add(Mix(lo, hi, 0.10) + off); p.Add(Mix(lo, hi, 0.90) + off); } pane(gt, new[] { p[0], p[1], p[2], p[3] }, v3(0.15, 0, -0.99), Mat.Red); pane(gt, new[] { p[2], p[3], p[4], p[5] }, v3(0.8, 0, -0.6), Mat.Red); } } gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        // the plate with the gauges in one piece
        var df = new Mesh3(); { V3 nn = v3(0, -0.1322, -0.9912); Func<double, double, V3> at = (x, y) => v3(x, y, Zface(y)) + nn * 0.0022; int i = df.Add(at(PlX0, PlY0), nn); df.Add(at(PlX1, PlY0), nn); df.Add(at(PlX1, PlY1), nn); df.Add(at(PlX0, PlY1), nn); df.U[i] = Dot(PlX0, PlY0); df.U[i + 1] = Dot(PlX1, PlY0); df.U[i + 2] = Dot(PlX1, PlY1); df.U[i + 3] = Dot(PlX0, PlY1); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
    /// <summary>Where a point of the plate lies on the picture of the gauges.</summary>
    static V2 Dot(double x, double y) { return new V2((x - PlX0) * DashDpm / DashW, 1 - (PlY1 - y) * DashDpm / DashH); }
}