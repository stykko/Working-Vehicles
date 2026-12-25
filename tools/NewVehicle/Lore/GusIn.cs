using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The cab of the pickup of 1955 from inside, its steering wheel, the snow and the lit faces.</summary>
static partial class Gus
{
    // ------------------------------------------------------------------ inside. Every lining ends at the very corners of the doors' inner edge, so nothing shines through
    public const double FloorY = 0.520;
    /// <summary>The lining of roof and rear wall: the outer sheets, the thickness of the wall further in; k as outside: 0 = edge of the door, 5 = middle.</summary>
    static V3[][] Lining()
    {
        V3[] n = Dn(); V3[][] R = Roof(); var o = new V3[10][]; for (int i = 0; i < 7; i++) { o[i] = new V3[6]; o[i][0] = n[i + 2]; for (int k = 1; k < 6; k++) { V3 du = R[i][Min(5, k + 1)] - R[i][k - 1], dv = R[Min(6, i + 1)][k] - R[Max(0, i - 1)][k], m = V3.Cross(du, dv); if (k == 5) m.x = 0; if (V3.Dot(m, R[i][k] - v3(0, 1.3, 0.1)) < 0) m = m * -1; o[i][k] = i == 6 ? Ci(k, R[6][k].y - 0.018) : R[i][k] - m.Unit * 0.034; } }
        o[7] = new[] { n[9], Ci(1, 1.50), Ci(2, 1.50), Ci(3, 1.50) }; o[8] = new[] { n[10], Ci(1, Belt), Ci(2, Belt), Ci(3, Belt), Ci(4, Belt), Ci(5, Belt) }; o[9] = new V3[6]; o[9][0] = S(-0.205, FloorY, 0.060); for (int k = 1; k < 6; k++) o[9][k] = v3(o[8][k].x, FloorY, o[8][k].z); o[9][1].x = 0.790; return o;
    }

    // the dashboard: its section (z, y) from the windshield over the roll and down to its lower edge
    public static readonly double[] DashZY = { 0.795, 1.374, 0.690, 1.362, 0.602, 1.335, 0.563, 1.296, 0.552, 1.260, 0.540, 1.102, 0.550, 1.058, 0.590, 1.042 };
    /// <summary>The face of the dashboard, where the gauges are.</summary>
    public static double Zface(double y) { return 0.540 + (y - 1.102) / 0.158 * 0.012; }
    static V3 CardF(double y) { return v3(S(0.640, y, 0.060).x, y, 0.640); }
    static V3 Sill(double x) { double a = Abs(x), y = L(0, 1.374, 0.32, 1.372, 0.578, 1.367)(a); return v3(x, y, Zg(x, y)); }
    static V3[] DashAt(double x)
    {
        // full depth in the middle, rounded forward at the end, where it meets the post in front of the door
        V3[] n = Dn(), g = Shield(false); double a = Abs(x); if (a > 0.66) return new[] { g[2], Mix(g[2], n[0], 0.5), n[0], CardF(1.290), CardF(1.260), CardF(1.102), CardF(1.058), CardF(1.042) };
        var l = new V3[8]; double f = L(0, 1, 0.565, 1, 0.640, 0.52)(a); for (int i = 0; i < 8; i++) l[i] = v3(x, DashZY[i * 2 + 1], 0.640 - (0.640 - DashZY[i * 2]) * f); l[0] = Sill(L(0, 0, 0.30, 0.32, 0.47, 0.450, 0.56, 0.530)(a)); l[1].z = l[0].z - 0.085; if (a > 0.60) { l[0] = g[2]; l[1] = Mix(g[2], n[0], 0.5) + v3(-0.030, 0.002, -0.026); l[2] = v3(0.632, 1.322, 0.612); } return l;
    }

    // the two round instruments, the clock in the grille of the loudspeaker (real metres), and where their faces lie on the picture
    public const double GaugeX0 = -0.490, GaugeX1 = -0.262, GaugeY = 1.176, GaugeR = 0.067, ClockX = 0.004, ClockY = 1.180, ClockR = 0.027, DashDpm = 2960; public const int DashW = 1024, DashH = 512, Face1 = 412, ClockLeft = 824;

    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0), into = v3(-1, 0, 0); V3[][] C = Lining(); V3[] n = Dn(), G = Shield(false), Wi = Rear(false); const double Fz = 0.815;      // Fz: just behind the wall of the engine
        // floor with its mat, up the toe board to the wall in front
        r.Zip("floor", "mat", new[] { v3(0, FloorY, C[9][5].z), v3(0, FloorY, -0.20), v3(0, FloorY, 0.10), v3(0, FloorY, 0.46) }, new[] { C[9][4], C[9][3], C[9][2], C[9][1], C[9][0], S(0.10, FloorY, 0.060), S(0.40, FloorY, 0.060), v3(CardF(FloorY).x, FloorY, 0.46) }, up, 0.8);
        r.Net("toe", "mat", new List<V3[]> { new[] { v3(0, FloorY, 0.46), v3(0, 0.680, 0.680), v3(0, 0.830, 0.810), v3(0, 1.140, Fz) }, new[] { v3(CardF(FloorY).x, FloorY, 0.46), v3(0.735, 0.680, 0.680), v3(0.715, 0.830, 0.810), v3(0.715, 1.140, Fz) } }, v3(0, 0.6, -1), 0.8);
        { var a = new List<V3>(); var b = new List<V3>(); double[] ya = { FloorY, 0.70, 1.04, 1.20, 1.300 }, yb = { FloorY, 0.70, 0.98, 1.06, 1.10 }; for (int i = 0; i < 5; i++) { a.Add(CardF(ya[i])); b.Add(v3(S(Fz, yb[i], 0.045).x, yb[i], Fz)); } a.Add(n[0]); b.Add(v3(0.690, 1.140, Fz)); r.Net("kick", "card", Pairs(a.ToArray(), b.ToArray()), into, 0.9); }
        // dashboard: one section, rounded at both ends; what closes it below
        var D = new List<V3[]>(); foreach (double x in new[] { 0, 0.30, 0.470, 0.565, 0.640, 0.70 }) D.Add(DashAt(x)); { var full = new List<V3[]>(); for (int i = D.Count - 1; i > 0; i--) full.Add(Array.ConvertAll(D[i], p => v3(-p.x, p.y, p.z))); full.AddRange(D); m.Net("dash", "dash", full, v3(0, 0.3, -1), 1.35).Soft = 38; } r.Net("dashLow", "dark", D.ConvertAll(d => new[] { d[7], v3(Min(d[7].x, 0.700), 1.120, Fz) }), dn, 0.5);
        foreach (double gx in new[] { GaugeX0, GaugeX1 }) m.Spin("bezel", "bar", v3(gx, GaugeY, Zface(GaugeY)), v3(0, 0.0757, -0.9971), 14, true, 1.6, -0.004, GaugeR + 0.012, 0.010, GaugeR + 0.008, 0.012, GaugeR + 0.003, 0.0022, GaugeR - 0.002);
        m.Box("unit", "dark", v3(0.020, 1.010, 0.640), v3(0.300, 0.090, 0.150), v3(0, 0, 0), "u", 0.8); m.Box("lock", "grey", v3(-0.150, 1.082, 0.536), v3(0.024, 0.024, 0.016), v3(0, 0, 0), "f", 0.9);
        // column, the levers for the gears and the flashers, pedals
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.030, c1 = SteerAt + ax * 0.640; m.Rod("column", "hub", 0.024, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); m.Rod("lever", "grey", 0.0060, 4, -0.360, 1.092, 0.372, -0.240, 1.132, 0.392, -0.130, 1.168, 0.398); m.Spin("knob", "knob", v3(-0.136, 1.166, 0.398), v3(0.94, 0.33, 0.03), 8, false, 1.4, -0.004, 0.008, 0.008, 0.015, 0.032, 0.0185, 0.048, 0.014, 0.054, 0.0001); m.Rod("flasher", "grey", 0.0045, 3, -0.392, 1.105, 0.356, -0.540, 1.128, 0.372); m.Box("flasherEnd", "knob", v3(-0.552, 1.130, 0.373), v3(0.036, 0.014, 0.014), v3(0, 0, 8), "", 0.8);
        foreach (double x in new[] { -0.505, -0.350 }) { V3 p = v3(x, 0.725, 0.460), a = v3(0, 0.55, -0.83); m.Spin("pedal", "rubber", p, a, 8, true, 1.3, 0, 0.040, 0.012, 0.038, 0.012, 0.0001); m.Rod("pedalArm", "dark", 0.009, 4, p.x, p.y - 0.004, p.z + 0.006, p.x, 0.680, 0.580, p.x, 0.620, 0.660); } m.Box("gas", "rubber", v3(-0.195, 0.638, 0.580), v3(0.060, 0.190, 0.014), v3(38, 0, 0), "b", 1.0);
        Seat(m);
        // lining: header, roof, corners with their windows, rear wall with its window, posts of the windshield
        r.Zip("ceilingF", "cloth", new[] { G[5], G[6], G[7] }, new[] { C[0][1], C[0][2], C[0][3], C[0][4], C[0][5] }, v3(0, -1, -0.4), 0.7); { var K = new List<V3[]>(); for (int i = 0; i < 7; i++) K.Add(C[i]); r.Net("ceiling", "cloth", K, p => v3(-p.x * 0.5, -1, p.z < -0.15 ? 1.5 : 0), 0.7); }
        V3[] k0 = Corner(kA, Cu), k1 = Corner(kA, (t, y) => Ci(t, y)); r.Zip("cornerIn", "cloth", Loop(k1), new[] { C[8][0], C[7][0], C[6][0], C[6][1], C[6][2], C[6][3], C[7][3], C[8][3], C[8][2], C[8][1], C[8][0] }, p => v3(-p.x, 0, 0.6), 0.7); r.Net("windowInC", "gasket", Pairs(Loop(k0), Loop(k1)), p => { V3 mid = Ci(1.85, 1.535, 0.017); return mid - p; }, 0.7);
        V3[] wl = Array.ConvertAll(Wi, p => v3(p.x, p.y, WallAt(Abs(p.x), p.y).z + 0.034)); r.Zip("wallIn", "cloth", wl, new[] { C[8][5], C[8][4], C[8][3], C[7][3], C[6][3], C[6][4], C[6][5] }, v3(0, 0, 1), 0.7); r.Net("windowIn", "gasket", Pairs(Wi, wl), p => v3(-p.x, 1.59 - p.y, 0), 0.7); r.Net("wallLow", "under", new List<V3[]> { Pick(C[8], 1, 2, 3, 5), Pick(C[9], 1, 2, 3, 5) }, v3(-0.3, 0, 1), 0.5); { var a = new List<V3> { n[10] }; foreach (double y in new[] { 1.300, 1.20, 1.04, 0.70, FloorY }) a.Add(v3(S(-0.205, y, 0.060).x, y, -0.205)); r.Zip("wallLow2", "card", a.ToArray(), new[] { C[8][1], C[9][1] }, v3(-0.6, 0, 1), 0.5); }
        r.Zip("pillarIn", "dash", new[] { G[2], G[3], G[4], G[5] }, new[] { n[0], n[1], n[2], C[0][1] }, v3(-0.7, 0, -1), 0.8); m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, flat in the right half
        var gl = new Pc("glove"); double[] o = { 0.202, 1.118, 0.212, 1.110, 0.456, 1.110, 0.466, 1.118, 0.466, 1.236, 0.456, 1.244, 0.212, 1.244, 0.202, 1.236 }; int no = o.Length / 2; var fr = new V3[no]; var bk = new V3[no]; for (int i = 0; i < no; i++) { double x = o[i * 2], y = o[i * 2 + 1]; bk[i] = v3(x, y, Zface(y) + 0.004); fr[i] = v3(0.334 + (x - 0.334) * 0.975, 1.177 + (y - 1.177) * 0.95, Zface(y) - 0.010); }
        gl.Flat("glove", "strip", v3(0, 0, -1), 1.4, fr); { var l = new List<V3[]>(); for (int i = 0; i <= no; i++) l.Add(new[] { fr[i % no], bk[i % no] }); gl.Net("gloveRim", "strip", l, p => v3(p.x - 0.334, p.y - 1.177, -0.3), 0.9); } gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); gl.Spin("latch", "knob", v3(0.425, 1.222, Zface(1.222) - 0.010), v3(0, 0, -1), 6, false, 1.2, 0, 0.010, 0.012, 0.011, 0.014, 0.0001); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = v3(0.095, 1.752, 0.500), b = v3(0.470, 1.732, 0.478); vi.Box("visor", "cloth", (a + b) * 0.5 - v3(0, 0.010, 0.040), v3(0.360, 0.013, 0.120), v3(40, 4, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }
    public static readonly V3 GloveHinge = v3(0, 1.110, 0.540);

    static void Seat(Pc m)
    {
        // one bench from door to door: cushion and back, drawn a little smaller at both ends
        Action<string, double[], double, double, double> pad = (name, zy, half, round, small) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var P = new List<V3[]> { row(-half, small), row(-half + round, 1), row(half - round, 1), row(half, small) }; m.Net(name, "seat", P, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90); m.Flat(name + "L", "vinyl", v3(-1, 0, 0), 0.7, P[0]); m.Flat(name + "R", "vinyl", v3(1, 0, 0), 0.7, P[3]);
        };
        pad("seat", new[] { -0.255, 0.760, -0.255, 0.895, -0.215, 0.930, 0.050, 0.947, 0.155, 0.943, 0.212, 0.900, 0.202, 0.815, 0.167, 0.760 }, 0.720, 0.055, 0.78); pad("back", new[] { -0.240, 0.875, -0.190, 0.945, -0.232, 1.160, -0.272, 1.350, -0.300, 1.402, -0.332, 1.385, -0.332, 1.140, -0.318, 0.875 }, 0.690, 0.070, 0.76);
        m.Box("seatBase", "dark", v3(0, 0.6400, -0.045), v3(1.320, 0.240, 0.380), v3(0, 0, 0), "ud", 0.7);
    }

    static void Steering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis: a big thin black ring, two broad arms, a thin one below, a bright button
        var w = new Pc("steering"); const int n = 16, k = 5; const double Rr = 0.222, Rt = 0.0120; var R = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[k + 1]; for (int j = 0; j <= k; j++) { double b = 2 * PI * j / k, c = Rr + Rt * Cos(b); l[j] = v3(c * Cos(a), c * Sin(a), Rt * Sin(b)); } R.Add(l); }
        w.Net("ring", "wheelrim", R, p => { double c = new V2(p.x, p.y).Len; return p - v3(p.x / c * Rr, p.y / c * Rr, 0); }, 1.3);
        foreach (double deg in new[] { 6.0, 174.0, 270.0 })
        {
            double c = Cos(deg * PI / 180), s = Sin(deg * PI / 180), b0 = deg > 200 ? 0.012 : 0.030, b1 = deg > 200 ? 0.010 : 0.022, b2 = deg > 200 ? 0.009 : 0.014; Func<double, double, double, V3> t = (x, y, z) => v3(x * c - y * s, x * s + y * c, z); V3 side = t(0, 1, 0), other = t(0, -1, 0);
            w.Flat("spoke", "spoke", v3(0, 0, 1), 1.3, t(0.030, b0, 0.008), t(0.120, b1, 0.003), t(0.216, b2, 0.002), t(0.216, -b2, 0.002), t(0.120, -b1, 0.003), t(0.030, -b0, 0.008)); w.Flat("spokeB", "spoke", v3(0, 0, -1), 0.6, t(0.030, b0, -0.014), t(0.120, b1, -0.014), t(0.216, b2, -0.009), t(0.216, -b2, -0.009), t(0.120, -b1, -0.014), t(0.030, -b0, -0.014));
            w.Net("spokeE", "spoke", new List<V3[]> { new[] { t(0.030, -b0, 0.008), t(0.030, -b0, -0.014) }, new[] { t(0.120, -b1, 0.003), t(0.120, -b1, -0.014) }, new[] { t(0.216, -b2, 0.002), t(0.216, -b2, -0.009) } }, other, 0.6); w.Net("spokeU", "spoke", new List<V3[]> { new[] { t(0.030, b0, 0.008), t(0.030, b0, -0.014) }, new[] { t(0.120, b1, 0.003), t(0.120, b1, -0.014) }, new[] { t(0.216, b2, 0.002), t(0.216, b2, -0.009) } }, side, 0.6);
        }
        w.Spin("hub", "hub", v3(0, 0, 0), v3(0, 0, 1), 12, true, 1.8, -0.004, 0.052, 0.012, 0.051, 0.022, 0.044, 0.018, 0.036, 0.022, 0.0001); w.Spin("hubB", "hub", v3(0, 0, -0.004), v3(0, 0, -1), 10, false, 0.8, 0, 0.052, 0.022, 0.042, 0.034, 0.030);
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
        Loose["snow_hood"] = Cad.SnowOn(safe(hood, 1.20), -1, (u, v) => { double k = u * 2 - 1, z0 = 0.905 + 0.02 * k * k, z1 = 2.000 - 0.150 * Pow(Abs(k), 2.2), z = z0 + (z1 - z0) * v; return new V2(k * L(0.90, 0.640, 1.20, 0.600, 1.47, 0.530, 1.72, 0.440, 1.88, 0.350, 2.02, 0.250)(z), z); }, 1.12, 1.15, 7, 7, 0.060, 5);
        Loose["snow_roof"] = Cad.SnowOn(safe(roof, 1.80), -1, (u, v) => { double k = u * 2 - 1, a = Abs(k), f = 0.510 - 0.070 * a * a, b = -0.300 + 0.075 * Pow(a, 3), z = b + (f - b) * v; return new V2(k * L(-0.30, 0.610, -0.07, 0.650, 0.32, 0.615, 0.51, 0.560)(z), z); }, 1.24, 0.84, 7, 6, 0.070, 23);
        // in the bed it lies against the wall behind the cab and gets thinner toward the tailgate
        Loose["snow_trunk"] = Cad.SnowOn(a => v3(a.x, BedY + 0.055 + 0.050 * Max(0, (a.y + 1.68) / 1.1) + 0.030 * Pow(a.x / 0.62, 2), a.y), -1, (u, v) => new V2((u * 2 - 1) * 0.624, -2.415 + (2.415 - 0.548) * v), 1.25, 1.87, 7, 7, 0.085, 11);
        var gh = new Mesh3(); gh.Lathe(Lamp, LampAxis, 12, Mat.Lamp, 0.0295, 0.089, 0.0455, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh; var gt = new Mesh3(); gt.Lathe(TailAt, v3(0, 0, -1), 10, Mat.Red, 0.0275, 0.0365, 0.0415, 0.0001); gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        // the faces of the instruments and of the clock: discs just before the dashboard
        var df = new Mesh3(); V3 nn = v3(0, 0.0757, -0.9971); Action<double, double, double, int> disc = (cx, cy, R, left) => { int f0 = -1; for (int j = -1; j < 20; j++) { double an = 2 * PI * (j + 0.5) / 20, ox = j < 0 ? 0 : R * Cos(an), oy = j < 0 ? 0 : R * Sin(an); int i = df.Add(v3(cx + ox, cy + oy, Zface(cy + oy) - 0.0026), nn); if (j < 0) f0 = i; df.U[i] = new V2((left + 2 + (ox + R) * DashDpm) / DashW, 1 - (2 + (R - oy) * DashDpm) / DashH); } for (int j = 0; j < 20; j++) df.Tri(f0, f0 + 1 + j, f0 + 1 + (j + 1) % 20, Mat.Dial); };
        disc(GaugeX0, GaugeY, GaugeR, 0); disc(GaugeX1, GaugeY, GaugeR, Face1); disc(ClockX, ClockY, ClockR, ClockLeft); Loose["dashface"] = df; foreach (var l in Loose) l.Value.Orient();
    }
}
