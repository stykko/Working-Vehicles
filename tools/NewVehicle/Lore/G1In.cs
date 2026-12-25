using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The cab of the pickup of 1948 from inside, its steering wheel, the snow and the lit faces.</summary>
static partial class G1
{
    // ------------------------------------------------------------------ inside. Every lining ends at the very corners of the doors' inner edge, so nothing shines through
    /// <summary>The lining of roof and rear wall, 3 to 5 cm inside of the outer sheets; k as outside: 0 = edge of the door, 5 = middle.</summary>
    static V3[][] Lining()
    {
        V3[] n = Dn(); return new[]
        {
            new[] { n[2], v3(0.512, 1.672, 0.548), v3(0.480, 1.696, 0.540), v3(0.415, 1.708, 0.535), v3(0.250, 1.719, 0.530), v3(0, 1.723, 0.528) },
            new[] { n[3], v3(0.503, 1.752, 0.466), v3(0.470, 1.768, 0.466), v3(0.405, 1.781, 0.466), v3(0.250, 1.791, 0.468), v3(0, 1.797, 0.469) },
            new[] { n[4], v3(0.516, 1.792, 0.319), v3(0.482, 1.812, 0.320), v3(0.415, 1.828, 0.323), v3(0.255, 1.840, 0.328), v3(0, 1.846, 0.330) },
            new[] { n[5], v3(0.570, 1.803, -0.021), v3(0.530, 1.826, -0.026), v3(0.450, 1.844, -0.032), v3(0.275, 1.857, -0.036), v3(0, 1.864, -0.036) },
            new[] { n[6], v3(0.592, 1.780, -0.135), v3(0.552, 1.798, -0.158), v3(0.468, 1.814, -0.186), v3(0.285, 1.825, -0.208), v3(0, 1.831, -0.216) },
            new[] { n[7], v3(0.624, 1.722, -0.203), v3(0.578, 1.740, -0.240), v3(0.490, 1.756, -0.276), v3(0.290, 1.766, -0.296), v3(0, 1.770, -0.302) },
            new[] { n[8], v3(0.655, 1.632, -0.238), v3(0.610, 1.662, -0.300), v3(0.522, 1.686, -0.327), v3(0.290, 1.695, -0.338), v3(0, 1.698, -0.342) },
            new[] { n[9], v3(0.668, 1.50, -0.250), v3(0.622, 1.50, -0.312), v3(0.530, 1.50, -0.339) },
            new[] { n[10], v3(0.685, Belt, -0.255), v3(0.640, Belt, -0.318), v3(0.545, Belt, -0.345), v3(0.300, Belt, -0.353), v3(0, Belt, -0.356) },
            new[] { S(-0.200, 0.500, 0.060), v3(0.712, 0.500, -0.262), v3(0.664, 0.500, -0.325), v3(0.560, 0.500, -0.355), v3(0.300, 0.500, -0.362), v3(0, 0.500, -0.365) }
        };
    }

    // the dashboard: its section (z, y) from the windshield over the roll and down to its lower edge
    public static readonly double[] DashZY = { 0.752, 1.352, 0.640, 1.340, 0.572, 1.315, 0.538, 1.275, 0.528, 1.238, 0.520, 1.112, 0.530, 1.066, 0.570, 1.048 };
    /// <summary>The face of the dashboard, where the gauges are.</summary>
    public static double Zface(double y) { return 0.520 + (y - 1.112) / 0.126 * 0.008; }
    static V3 CardF(double y) { return v3(S(0.655, y, 0.060).x, y, 0.655); }
    static V3[] DashAt(double x)
    {
        // straight over its whole width, so that the flat plate of the gauges lies on it; its corner turns forward beyond the plate, up to the post in front of the door
        V3[] n = Dn(), g = Shield(false); double a = Abs(x); if (a > 0.56) return new[] { g[2], Mix(g[2], n[0], 0.5), n[0], CardF(1.250), CardF(1.232), CardF(1.112), CardF(1.066), CardF(1.048) };
        var l = new V3[8]; for (int i = 0; i < 8; i++) l[i] = v3(x, DashZY[i * 2 + 1], DashZY[i * 2]); l[0] = a < 0.001 ? g[0] : a < 0.31 ? v3(x, 1.352 - 0.002 * a / 0.3, 0.7505) : v3(L(0.40, 0.400, 0.480, 0.452, 0.556, 0.492)(a), L(0.40, 1.346, 0.480, 1.344, 0.556, 1.342)(a), 0.753); if (a > 0.54) { l[0] = g[2]; l[1] = Mix(g[2], n[0], 0.5) + v3(-0.030, 0.004, -0.028); l[2] = v3(0.552, 1.303, 0.590); } return l;
    }

    // the plate with the gauges: x from its round left end to its right end; the big round one, then two rows of two (real metres)
    public const double PlX0 = -0.545, PlX1 = -0.205, PlY0 = 1.116, PlY1 = 1.234, DashDpm = 1024 / 0.390, BigX = -0.482, BigY = 1.175, BigR = 0.054, ClockX = -0.008, ClockY = 1.190, ClockR = 0.027; public const int DashW = 1024, DashH = 512, ClockTop = 330;
    /// <summary>Middle of a small gauge: column 0..1, row 0 = above.</summary>
    public static V2 Small(int col, int row) { return new V2(-0.355 + col * 0.092, 1.2035 - row * 0.057); }
    public const double SmallW = 0.080, SmallH = 0.046;

    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0); V3[][] C = Lining(); V3[] n = Dn(), G = Shield(false), Wi = Rear(false);
        // floor with its mat, up the toe board to the wall in front
        r.Zip("floor", "mat", new[] { v3(0, 0.500, -0.365), v3(0, 0.500, -0.20), v3(0, 0.500, 0.10), v3(0, 0.500, 0.44) }, new[] { C[9][4], C[9][3], C[9][2], C[9][1], C[9][0], S(0.10, 0.500, 0.060), S(0.40, 0.500, 0.060), v3(0.655, 0.500, 0.44) }, up, 0.8);
        r.Net("toe", "mat", new List<V3[]> { new[] { v3(0, 0.500, 0.44), v3(0, 0.655, 0.655), v3(0, 0.800, 0.755), v3(0, 1.130, 0.757) }, new[] { v3(0.655, 0.500, 0.44), v3(0.625, 0.655, 0.655), v3(0.600, 0.800, 0.755), v3(0.602, 1.130, 0.757) } }, v3(0, 0.6, -1), 0.8);
        { var a = new List<V3>(); var b = new List<V3>(); foreach (double y in new[] { 0.500, 0.66, 1.00, 1.18, 1.250 }) { a.Add(CardF(y)); b.Add(v3(S(0.757, y, 0.060).x, y, 0.757)); } a.Add(n[0]); b.Add(v3(S(0.757, Belt, 0.060).x, Belt, 0.757)); r.Net("kick", "kick", Pairs(a.ToArray(), b.ToArray()), into, 0.9); }
        // dashboard: one section, rounded at both ends; the panel of the heater over it; what closes it below
        var D = new List<V3[]>(); foreach (double x in new[] { 0, 0.30, 0.400, 0.480, 0.556, 0.60 }) D.Add(DashAt(x)); { var full = new List<V3[]>(); for (int i = D.Count - 1; i > 0; i--) full.Add(Array.ConvertAll(D[i], p => v3(-p.x, p.y, p.z))); full.AddRange(D); m.Net("dash", "dash", full, v3(0, 0.3, -1), 1.25).Soft = 38; } r.Net("dashLow", "dark", D.ConvertAll(d => new[] { d[7], v3(Min(d[7].x, 0.600), 1.110, 0.757) }), dn, 0.5);
        { double x0 = -0.128, x1 = 0.112; double[] zy = { 0.615, 1.352, 0.560, 1.328, 0.522, 1.280, 0.510, 1.238, 0.502, 1.112, 0.510, 1.026 }; Func<double, V3[]> s = x => { var l = new V3[6]; for (int i = 0; i < 6; i++) l[i] = v3(x, zy[i * 2 + 1], zy[i * 2]); return l; }; Func<double, V3[]> b = x => { var l = new V3[6]; for (int i = 0; i < 6; i++) l[i] = v3(x, zy[i * 2 + 1] - (i < 2 ? 0.030 : 0), zy[i * 2] + (i < 2 ? 0.020 : 0.034)); return l; }; V3[] a0 = s(x0), a1 = s(x1), b0 = b(x0), b1 = b(x1); m.Net("heater", "heater", new List<V3[]> { a0, a1 }, v3(0, 0.3, -1), 1.5); m.Net("heaterL", "heater", Pairs(a0, b0), v3(-1, 0, 0), 0.8); m.Net("heaterR", "heater", Pairs(a1, b1), v3(1, 0, 0), 0.8); m.Flat("heaterT", "heater", v3(0, 1, 0.4), 0.8, a0[0], a1[0], b1[0], b0[0]); m.Flat("heaterD", "heater", dn, 0.7, a0[5], a1[5], b1[5], b0[5]); }
        m.Box("unit", "dark", v3(-0.505, 1.018, 0.600), v3(0.150, 0.070, 0.100), v3(0, 0, 0), "u", 0.8); m.Box("lock", "grey", v3(-0.225, 1.075, 0.522), v3(0.026, 0.026, 0.016), v3(0, 0, 0), "f", 0.9);
        // column, lever with its ball, pedals
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.030, c1 = SteerAt + ax * 0.600; m.Rod("column", "hub", 0.023, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); m.Rod("lever", "grey", 0.0075, 4, 0.045, 0.505, 0.400, 0.035, 0.600, 0.420, -0.020, 0.860, 0.372, -0.045, 1.010, 0.300); m.Spin("knob", "knob", v3(-0.045, 1.010, 0.300), v3(-0.15, 0.89, -0.43), 8, false, 1.4, -0.004, 0.008, 0.006, 0.020, 0.024, 0.025, 0.042, 0.018, 0.050, 0.0001); m.Spin("boot", "rubber", v3(0.045, 0.500, 0.400), up, 8, false, 0.8, 0, 0.055, 0.018, 0.045, 0.040, 0.014);
        foreach (double x in new[] { -0.475, -0.325 }) { V3 p = v3(x, 0.705, 0.440), a = v3(0, 0.55, -0.83); m.Spin("pedal", "rubber", p, a, 8, true, 1.3, 0, 0.040, 0.012, 0.038, 0.012, 0.0001); m.Rod("pedalArm", "dark", 0.009, 4, p.x, p.y - 0.004, p.z + 0.006, p.x, 0.660, 0.560, p.x, 0.600, 0.640); } m.Box("gas", "rubber", v3(-0.185, 0.615, 0.560), v3(0.060, 0.190, 0.014), v3(38, 0, 0), "b", 1.0);
        Seat(m);
        // lining: header, roof, corners, rear wall with the window, posts of the windshield
        r.Zip("header", "cloth", new[] { G[5], G[6], G[7] }, C[0], v3(0, -1, -0.4), 0.7); { var K = new List<V3[]>(); for (int i = 0; i < 7; i++) K.Add(C[i]); r.Net("ceiling", "cloth", K, p => v3(-p.x * 0.5, -1, p.z < -0.15 ? 1.5 : 0), 0.7); }
        r.Net("cornerIn", "cloth", new List<V3[]> { Pick(C[6], 0, 1, 2, 3), C[7], Pick(C[8], 0, 1, 2, 3) }, v3(-0.6, 0, 1), 0.7); V3[] wl = Array.ConvertAll(Wi, p => v3(p.x, p.y, -0.353 + 0.040 * (p.y - Belt) + 0.014 * Pow(p.x / 0.57, 2))); r.Zip("wallIn", "cloth", wl, new[] { C[8][5], C[8][4], C[8][3], C[7][3], C[6][3], C[6][4], C[6][5] }, v3(0, 0, 1), 0.7); r.Net("windowIn", "gasket", Pairs(Wi, wl), p => v3(-p.x, 1.55 - p.y, 0), 0.7); r.Net("wallLow", "under", new List<V3[]> { Pick(C[8], 1, 2, 3, 5), Pick(C[9], 1, 2, 3, 5) }, v3(-0.3, 0, 1), 0.5); { var a = new List<V3> { n[10] }; foreach (double y in new[] { 1.250, 1.18, 1.00, 0.66, 0.500 }) a.Add(v3(S(-0.200, y, 0.060).x, y, -0.200)); r.Zip("wallLow2", "card", a.ToArray(), new[] { C[8][1], C[9][1] }, v3(-0.6, 0, 1), 0.5); }
        r.Zip("pillarIn", "dash", new[] { G[2], G[3], G[4], G[5] }, new[] { n[0], n[1], n[2] }, v3(-0.7, 0, -1), 0.8); m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox: the swelling with a round end on the right half
        var gl = new Pc("glove"); double[] o = { 0.165, 1.118, 0.400, 1.118, 0.452, 1.134, 0.474, 1.176, 0.452, 1.218, 0.400, 1.234, 0.165, 1.234 }; int no = o.Length / 2; Func<double, double, double, V3> at = (x, y, off) => v3(x, y, Zface(y) + off); var fr = new V3[no]; var bk = new V3[no]; var mi = new V3[no]; for (int i = 0; i < no; i++) { double x = o[i * 2], y = o[i * 2 + 1]; bk[i] = at(x, y, 0.004); fr[i] = v3(0.300 + (x - 0.300) * 0.90, 1.176 + (y - 1.176) * 0.80, Zface(y) - 0.026); mi[i] = at(x, y, -0.006); }
        gl.Flat("glove", "strip", v3(0, 0, -1), 1.4, fr); { var l = new List<V3[]>(); for (int i = 0; i <= no; i++) l.Add(new[] { fr[i % no], mi[i % no], bk[i % no] }); gl.Net("gloveRim", "strip", l, p => v3(p.x - 0.31, p.y - 1.176, -0.3), 0.9); } gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); gl.Spin("latch", "knob", v3(0.200, 1.176, Zface(1.176) - 0.026), v3(0, 0, -1), 6, false, 1.2, 0, 0.010, 0.014, 0.012, 0.016, 0.0001); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.085, 1.738, 0.470), b = v3(0.420, 1.718, 0.466); vi.Box("visor", "cloth", (a + b) * 0.5, v3(0.335, 0.013, 0.120), v3(40, 0, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }
    public static readonly V3 GloveHinge = v3(0, 1.118, 0.524);

    static void Seat(Pc m)
    {
        // one bench from door to door: cushion and back, drawn a little smaller at both ends
        Action<string, double[], double, double, double> pad = (name, zy, half, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var P = new List<V3[]> { row(-half, small), row(-half + round, 1), row(half - round, 1), row(half, small) }; m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90); m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]); m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]);
        };
        pad("seat", new[] { -0.230, 0.745, -0.230, 0.880, -0.190, 0.915, 0.060, 0.932, 0.160, 0.928, 0.215, 0.885, 0.205, 0.800, 0.170, 0.745 }, 0.650, 0.055, 0.78); pad("back", new[] { -0.215, 0.860, -0.165, 0.930, -0.205, 1.140, -0.245, 1.330, -0.272, 1.382, -0.302, 1.365, -0.302, 1.120, -0.290, 0.860 }, 0.625, 0.065, 0.76);
        m.Box("seatBase", "dark", v3(0, 0.6225, -0.030), v3(1.200, 0.245, 0.370), v3(0, 0, 0), "ud", 0.7);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a big thin black ring, three stout spokes
        var w = new Pc("steering"); const int n = 16, k = 5; const double Rr = 0.222, Rt = 0.0118; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = Rr + Rt * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), Rt * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * Rr, p.y / c * Rr, 0); }, 1.3); Sh s0 = null, s1 = null, s2 = null, s3 = null;
        foreach (double deg in new[] { 30.0, 150.0, 270.0 })
        {
            double c = Cos(deg * PI / 180), s = Sin(deg * PI / 180); Func<double, double, double, V3> t = (x, y, z) => v3(x * c - y * s, x * s + y * c, z); V3 side = t(0, 1, 0), other = t(0, -1, 0);
            Sh a = w.Flat("spoke", "spoke", v3(0, 0, 1), 1.3, t(0.035, 0.019, 0.006), t(0.120, 0.015, 0.002), t(0.216, 0.010, 0.002), t(0.216, -0.010, 0.002), t(0.120, -0.015, 0.002), t(0.035, -0.019, 0.006)), b = w.Flat("spokeB", "spoke", v3(0, 0, -1), 0.7, t(0.035, 0.019, -0.012), t(0.120, 0.015, -0.014), t(0.216, 0.010, -0.009), t(0.216, -0.010, -0.009), t(0.120, -0.015, -0.014), t(0.035, -0.019, -0.012));
            Sh e = w.Net("spokeE", "spoke", new List<V3[]> { new[] { t(0.035, -0.019, 0.006), t(0.035, -0.019, -0.012) }, new[] { t(0.120, -0.015, 0.002), t(0.120, -0.015, -0.014) }, new[] { t(0.216, -0.010, 0.002), t(0.216, -0.010, -0.009) } }, other, 0.7), f = w.Net("spokeU", "spoke", new List<V3[]> { new[] { t(0.035, 0.019, 0.006), t(0.035, 0.019, -0.012) }, new[] { t(0.120, 0.015, 0.002), t(0.120, 0.015, -0.014) }, new[] { t(0.216, 0.010, 0.002), t(0.216, 0.010, -0.009) } }, side, 0.7);
            if (s0 == null) { s0 = a; s1 = b; s2 = e; s3 = f; } else { e.Of = s2; f.Of = s3; b.Of = s1; }
        }
        w.Spin("hub", "hub", v3(0, 0, 0), v3(0, 0, 1), 10, true, 1.8, -0.004, 0.048, 0.010, 0.047, 0.018, 0.038, 0.022, 0.0001); w.Spin("hubB", "hub", v3(0, 0, -0.004), v3(0, 0, -1), 10, false, 0.8, 0, 0.048, 0.022, 0.040, 0.034, 0.028);
        V3 q0 = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(q0, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, q0).Unit; bool flip = V3.Dot(V3.Cross(rt, up), q0) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + q0 * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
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
        Pc hood = Low["hood"]; var roof = new Pc("roof"); foreach (Sh s in Low["body"].S) if (s.Name == "roof" || s.Name == "header") roof.S.Add(s);
        Func<V2, V3> safe(Pc p, double y0) { return a => { V3 q0 = TopOf(p, a.x, a.y); return double.IsInfinity(q0.y) ? v3(a.x, y0, a.y) : q0; }; }
        Loose["snow_hood"] = Cad.SnowOn(safe(hood, 1.20), -1, (u, v) => { double k = u * 2 - 1, z0 = 0.915 + 0.02 * k * k, z1 = 2.085 - 0.170 * Pow(Abs(k), 2.2), z = z0 + (z1 - z0) * v; return new V2(k * L(0.90, 0.545, 1.45, 0.470, 1.73, 0.400, 1.93, 0.335, 2.10, 0.250)(z), z); }, 1.05, 1.25, 7, 7, 0.060, 5);
        Loose["snow_roof"] = Cad.SnowOn(safe(roof, 1.80), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.500 - 0.070 * a * a, b = -0.270 + 0.075 * Pow(a, 3), z = b + (f - b) * v; return new V2(k * L(-0.27, 0.560, -0.05, 0.585, 0.32, 0.545, 0.50, 0.500)(z), z); }, 1.12, 0.80, 7, 6, 0.070, 23);
        // in the bed it lies against the wall behind the cab and gets thinner toward the tailgate
        Loose["snow_trunk"] = Cad.SnowOn(a => v3(a.x, BedY + 0.055 + 0.050 * Max(0, (a.y + 1.6) / 1.1) + 0.030 * Pow(a.x / 0.62, 2), a.y), -1, (u, v) => new V2((u * 2 - 1) * 0.618, -2.345 + (2.345 - 0.475) * v), 1.24, 1.87, 7, 7, 0.085, 11);
        var gh = new Mesh3(); gh.Lathe(Lamp, LampAxis, 12, Mat.Lamp, 0.0285, 0.086, 0.0415, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh; var gt = new Mesh3(); gt.Lathe(TailAt, v3(0, 0, -1), 10, Mat.Red, 0.0275, 0.036, 0.0415, 0.0001); gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        // the plate with the gauges in one piece: round at its left end
        var df = new Mesh3(); { var o = new List<V2>(); double ry = (PlY1 - PlY0) / 2, my = (PlY0 + PlY1) / 2; for (int i = 0; i <= 6; i++) { double a = PI / 2 + PI * i / 6; o.Add(q(PlX0 + ry + ry * Cos(a), my + ry * Sin(a))); } o.Add(q(PlX1 - 0.010, PlY0)); o.Add(q(PlX1, PlY0 + 0.012)); o.Add(q(PlX1, PlY1 - 0.012)); o.Add(q(PlX1 - 0.010, PlY1)); V3 nn = v3(0, 0.0633, -0.998); int c = df.Add(v3((PlX0 + PlX1) / 2, my, Zface(my) - 0.0026), nn); df.U[c] = Dot(q((PlX0 + PlX1) / 2, my)); int f0 = -1; foreach (V2 p in o) { int i = df.Add(v3(p.x, p.y, Zface(p.y) - 0.0026), nn); if (f0 < 0) f0 = i; df.U[i] = Dot(p); } for (int i = 0; i < o.Count; i++) df.Tri(c, f0 + i, f0 + (i + 1) % o.Count, Mat.Dial); }
        // the clock sits in the grille of the heater
        { V3 nn = v3(0, 0.0633, -0.998); Func<double, double> zh = y => 0.502 + (y - 1.112) / 0.126 * 0.008 - 0.0026; int f0 = -1; for (int j = -1; j < 16; j++) { double an = 2 * PI * (j + 0.5) / 16, ox = j < 0 ? 0 : ClockR * Cos(an), oy = j < 0 ? 0 : ClockR * Sin(an); int i = df.Add(v3(ClockX + ox, ClockY + oy, zh(ClockY + oy)), nn); if (j < 0) f0 = i; df.U[i] = new V2((2 + (ox + ClockR) * DashDpm) / DashW, 1 - (ClockTop + (ClockR - oy) * DashDpm) / DashH); } for (int j = 0; j < 16; j++) df.Tri(f0, f0 + 1 + j, f0 + 1 + (j + 1) % 16, Mat.Dial); }
        Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
    /// <summary>Where a point of the plate lies on the picture of the gauges.</summary>
    static V2 Dot(V2 p) { return new V2((p.x - PlX0) * DashDpm / DashW, 1 - (PlY1 - p.y) * DashDpm / DashH); }
}
