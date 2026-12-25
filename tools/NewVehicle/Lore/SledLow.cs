using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The simple model of the snowmobile of 1990: a white wedge of a hood that tilts forward, a black pan, tunnel and seat, two skis and a long track.
/// Real metres: x right, y up, z forward, the ground at y 0, the middle of its length at z 0.
/// </summary>
static class Sled
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double a, double b) { return new V2(a, b); }
    static readonly V3 up = v3(0, 1, 0), down = v3(0, -1, 0), fore = v3(0, 0, 1), aft = v3(0, 0, -1), side = v3(1, 0, 0);
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }

    // where things turn or stand
    public static readonly V3 SkiAt = v3(0.340, 0.200, 0.720), WheelAt = v3(0.172, 0.120, -1.210), SteerAt = v3(0, 0.620, 0), SteerAxis = v3(0, 0.92, -0.39).Unit, HoodHinge = v3(0, 0.384, 1.070), LidHinge = v3(0, 0.597, -1.052), CapAt = v3(0, 0.668, -0.105);
    public const double WheelR = 0.085; public const int Phases = 8;

    // the right half of its outline from the middle of the nose to the back: seam between hood and pan, crease of the side, shoulder, edge of the floor
    static readonly V3[] Seam = { v3(0, 0.384, 1.085), v3(0.160, 0.386, 1.060), v3(0.280, 0.389, 0.985), v3(0.355, 0.392, 0.862), v3(0.390, 0.394, 0.700), v3(0.400, 0.393, 0.450), v3(0.400, 0.390, 0.220), v3(0.387, 0.388, 0.070) };
    static readonly V3[] Crease = { v3(0, 0.456, 1.078), v3(0.155, 0.458, 1.050), v3(0.265, 0.482, 0.970), v3(0.330, 0.534, 0.845), v3(0.352, 0.586, 0.680), v3(0.362, 0.622, 0.440), v3(0.358, 0.636, 0.220), v3(0.340, 0.632, 0.118) };
    static readonly V3[] Shoulder = { v3(0, 0.492, 1.030), v3(0.135, 0.498, 1.008), v3(0.225, 0.535, 0.935), v3(0.278, 0.602, 0.815), v3(0.300, 0.658, 0.660), v3(0.305, 0.688, 0.440), v3(0.295, 0.694, 0.220), v3(0.272, 0.686, 0.126) };
    static readonly V3[] Belly = { v3(0, 0.325, 1.020), v3(0.120, 0.318, 0.990), v3(0.210, 0.290, 0.920), v3(0.268, 0.238, 0.800), v3(0.288, 0.180, 0.660), v3(0.290, 0.148, 0.500), v3(0.290, 0.145, 0.200), v3(0.280, 0.158, -0.030) };

    static readonly Func<double, double> ShX = Cad.L(1.030, 0, 1.008, 0.135, 0.935, 0.225, 0.815, 0.278, 0.660, 0.300, 0.440, 0.305, 0.220, 0.295, 0.126, 0.272), ShY = Cad.L(1.030, 0.492, 1.008, 0.498, 0.935, 0.535, 0.815, 0.602, 0.660, 0.658, 0.440, 0.688, 0.220, 0.694, 0.126, 0.686), MidY = Cad.L(1.030, 0.492, 0.940, 0.566, 0.850, 0.637, 0.800, 0.664, 0.660, 0.700, 0.440, 0.722, 0.220, 0.724, 0.126, 0.712);
    /// <summary>The upper side of the hood, between its shoulders.</summary>
    static V3 Deck(double x, double z) { double w = ShX(z), k = w < 1e-6 ? 1 : Min(1, Abs(x) / w); return v3(x, MidY(z) + (ShY(z) - MidY(z)) * k * k, z); }
    /// <summary>The panel behind the engine leans a little, like the back edge of the hood.</summary>
    static double PanelZ(double y) { return 0.076 + (y - 0.388) * 0.150; }

    /// <summary>Away from a line through points.</summary>
    static Func<V3, V3> Off(List<V3> c) { return p => { double best = 1e9; V3 r = p; for (int i = 0; i + 1 < c.Count; i++) { V3 e = c[i + 1] - c[i]; double t = Max(0, Min(1, V3.Dot(p - c[i], e) / V3.Dot(e, e))); V3 w = p - (c[i] + e * t); if (w.Len < best) { best = w.Len; r = w; } } return r; }; }

    /// <summary>A flat bar that runs through points (z, y) at one x: its width, its thickness.</summary>
    static void Bar(Pc m, string name, string look, double x, double w, double t, double fine, params double[] zy)
    {
        int n = zy.Length / 2; var R = new List<V3[]>(); var c = new List<V3>(); for (int i = 0; i < n; i++) c.Add(v3(x, zy[i * 2 + 1], zy[i * 2]));
        for (int i = 0; i < n; i++) { V3 d = (c[Min(n - 1, i + 1)] - c[Max(0, i - 1)]).Unit, u = v3(0, d.z, -d.y); if (u.y < 0) u = u * -1; u = u * (t / 2); V3 s = side * (w / 2); R.Add(new[] { c[i] + u - s, c[i] + u + s, c[i] - u + s, c[i] - u - s, c[i] + u - s }); }
        m.Net(name, look, R, Off(c), fine); m.Flat(name + "A", look, c[0] - c[1], fine, R[0][0], R[0][1], R[0][2], R[0][3]); m.Flat(name + "B", look, c[n - 1] - c[n - 2], fine, R[n - 1][0], R[n - 1][1], R[n - 1][2], R[n - 1][3]);
    }

    /// <summary>A rod with closed ends.</summary>
    static void Rod(Pc m, string name, string look, double r, int sides, double fine, params double[] xyz)
    {
        Sh s = m.Rod(name, look, r, sides, xyz); s.Fine = fine; int n = xyz.Length / 3; V3 a = v3(xyz[0], xyz[1], xyz[2]), b = v3(xyz[3], xyz[4], xyz[5]), y = v3(xyz[n * 3 - 3], xyz[n * 3 - 2], xyz[n * 3 - 1]), z = v3(xyz[n * 3 - 6], xyz[n * 3 - 5], xyz[n * 3 - 4]);
        var A = new V3[sides]; var B = new V3[sides]; for (int k = 0; k < sides; k++) { A[k] = s.P[k]; B[k] = s.P[(n - 1) * (sides + 1) + k]; } m.Flat(name + "A", look, a - b, fine, A); m.Flat(name + "B", look, y - z, fine, B);
    }

    static double[] Mir(double[] a) { var b = (double[])a.Clone(); for (int i = 0; i < b.Length; i += 3) b[i] = -b[i]; return b; }

    public static void BuildLow() { Low.Clear(); Loose.Clear(); Action<string, double, double, double> c = (n, a, b, d) => Rays.clay[n] = v3(a, b, d); c("paint", 0.80, 0.80, 0.77); c("hoodin", 0.70, 0.67, 0.58); c("under", 0.24, 0.24, 0.26); c("dark", 0.27, 0.27, 0.30); c("vinyl", 0.36, 0.36, 0.38); c("seat", 0.30, 0.29, 0.31); c("dash", 0.22, 0.22, 0.24); c("strip", 0.85, 0.62, 0.15); c("wood", 0.55, 0.44, 0.32); c("bay", 0.30, 0.31, 0.34); Hood(); Body(); Inside(); Seat(); Crate(); Steering(); Ski(); Track(); Wheel(); Loosen(); }

    // ------------------------------------------------------------------ the hood: one piece with its headlight
    static void Hood()
    {
        var m = new Pc("hood"); var r = new Pc("hood"); V3 mid = v3(0, 0.45, 0.45); var rows = new List<V3[]>(); for (int i = 0; i < 8; i++) rows.Add(new[] { Seam[i], Crease[i], Shoulder[i] });
        r.Net("side", "paint", rows, p => v3(p.x, 0.2 * (p.y - mid.y), p.z - mid.z)); m.Put(r); m.Put(r.Other("sideL"));
        var o = new List<V2>(); for (int i = 0; i < 8; i++) o.Add(q(Shoulder[i].x, Shoulder[i].z)); for (int i = 7; i > 0; i--) o.Add(q(-Shoulder[i].x, Shoulder[i].z));
        var lines = new List<List<V2>> { new List<V2> { q(0, 1.030), q(0, 0.940), q(0, 0.850), q(0, 0.800), q(0, 0.660), q(0, 0.440), q(0, 0.220), q(0, 0.126) } }; foreach (int s in new[] { -1, 1 }) lines.Add(new List<V2> { q(0.110 * s, 0.940), q(0.140 * s, 0.850), q(0.150 * s, 0.800), q(0.160 * s, 0.660), q(0.160 * s, 0.440), q(0.155 * s, 0.220) });
        m.Face("deck", "paint", o, lines, p => Deck(p.x, p.y), up);

        // the pod of the headlight and, behind it, the hump with the louvres: both stand on the deck
        { V3 a = v3(0.118, 0, 0.862), b = v3(0.104, 0.788, 0.818), c = v3(0.116, 0.770, 0.604), d = v3(0.134, 0, 0.615); a = Deck(a.x, a.z) + down * 0.006; d = Deck(d.x, d.z) + down * 0.006; m.Flat("podF", "paint", fore, 1.3, a, b, M(b), M(a)); m.Flat("podT", "paint", up, 1.1, b, c, M(c), M(b)); var p = new Pc("hood"); V3 e = Deck(0.126, 0.740) + down * 0.006; p.Flat("podS", "paint", v3(1, 0.1, 0), 1.0, a, e, d, c, b); m.Put(p); m.Put(p.Other("podSL")); }
        {
            // base and top of the hump: from the front middle round the right side to the back
            Func<double, double, V3> f = (x, z) => Deck(x, z) + down * 0.006; V3[] b = { f(0, 0.672), f(0.215, 0.660), f(0.284, 0.560), f(0.292, 0.400), f(0.284, 0.250), f(0.250, 0.142), f(0, 0.136) }, t = { v3(0, 0.778, 0.622), v3(0.180, 0.768, 0.612), v3(0.236, 0.768, 0.540), v3(0.246, 0.778, 0.420), v3(0.240, 0.778, 0.340), v3(0.214, 0.772, 0.292), v3(0, 0.780, 0.286) };
            var h = new Pc("hood"); var R = new List<V3[]>(); for (int i = 0; i < 7; i++) R.Add(new[] { b[i], t[i] }); h.Net("humpS", "paint", R, p => v3(p.x, 0.2, p.z - 0.40)); m.Put(h); m.Put(h.Other("humpSL"));
            var oo = new List<V2>(); foreach (V3 p in t) oo.Add(q(p.x, p.z)); for (int i = 5; i > 0; i--) oo.Add(q(-t[i].x, t[i].z)); Func<double, double> ty = Cad.L(0.286, 0.772, 0.340, 0.778, 0.420, 0.778, 0.540, 0.768, 0.622, 0.768); var ln = new List<List<V2>> { new List<V2> { q(0, 0.622), q(0, 0.420), q(0, 0.286) } }; m.Face("humpT", "paint", oo, ln, p => v3(p.x, ty(p.y) + 0.010 * Max(0, 1 - Pow(p.x / 0.236, 2)), p.y), up);
        }
        // its inner side
        Func<int, V3, V3> inn = (i, p) => { V3 c = v3(0, 0.388, 0.52), k = c + (p - c) * 0.970; return i == 7 ? v3(k.x, k.y, p.z) : k; }; var ri = new Pc("hood"); rows = new List<V3[]>(); for (int i = 0; i < 8; i++) rows.Add(new[] { Seam[i], inn(i, Crease[i]), inn(i, Shoulder[i]) }); ri.Net("inS", "hoodin", rows, p => v3(-p.x, 0.2 * (mid.y - p.y), mid.z - p.z), 0.6); m.Put(ri); m.Put(ri.Other("inSL"));
        m.Face("inT", "hoodin", o, lines, p => { V3 k = Deck(p.x, p.y), c = v3(0, 0.388, 0.52); V3 w = c + (k - c) * 0.970; return p.y < 0.13 ? v3(w.x, w.y, k.z) : w; }, down, 0.6); { var e = new Pc("hood"); e.Net("rimB", "paint", new List<V3[]> { new[] { Seam[7], Seam[7] }, new[] { Crease[7], inn(7, Crease[7]) }, new[] { Shoulder[7], inn(7, Shoulder[7]) }, new[] { Deck(0, 0.126), inn(7, Deck(0, 0.126)) } }, aft, 0.5); m.Put(e); m.Put(e.Other("rimBL")); }
        Low["hood"] = m;
    }

    // ------------------------------------------------------------------ pan, engine bay, tunnel, boards, rack, what carries the skis
    static void Body()
    {
        var m = new Pc("body"); var r = new Pc("body"); V3 mid = v3(0, 0.6, 0.45); var rows = new List<V3[]>();
        for (int i = 0; i < 8; i++) { V3 w = Seam[i] * 0.42 + Belly[i] * 0.58; double k = i < 2 ? 0 : 0.010; rows.Add(new[] { Seam[i], w + v3(k, 0, 0), Belly[i] }); } r.Net("pan", "under", rows, p => v3(p.x, p.y - mid.y, p.z - mid.z));
        // the lip that goes round under the hood
        rows = new List<V3[]>(); for (int i = 0; i < 8; i++) { V3 e = v3(i == 0 ? 0 : 0.014, 0, i < 3 ? 0.012 : 0); rows.Add(new[] { Seam[i] + up * 0.004, Seam[i] + e + up * 0.002, Seam[i] + e * 0.9 + down * 0.018, Seam[i] + down * 0.022 }); } r.Net("lip", "dark", rows, p => v3(p.x, 0.1, p.z - 0.45), 0.6); r.Flat("lipE", "dark", aft, 0.5, rows[7][0], rows[7][1], rows[7][2], rows[7][3]);
        // inner side of the pan
        rows = new List<V3[]>(); for (int i = 0; i < 8; i++) { V3 s = Seam[i], b = Belly[i]; if (i == 7) { double z = PanelZ(0.388) + 0.001; s = v3(0.386, 0.388, z); b = v3(0.278, 0.150, z); } rows.Add(new[] { s, v3(b.x * 0.965, b.y + 0.014, i < 3 ? b.z - 0.014 : b.z) }); } r.Net("bayS", "bay", rows, p => v3(-p.x, 0.25, 0.45 - p.z), 0.8);
        m.Put(r); m.Put(r.Other("panL"));
        Func<bool, List<V3[]>> floor = inner => { var l = new List<V3[]>(); for (int i = 0; i < 8; i++) { V3 b = Belly[i]; if (inner) { double z = i == 7 ? PanelZ(0.388) + 0.001 : i < 3 ? b.z - 0.014 : b.z; b = v3((i == 7 ? 0.278 : b.x) * 0.965, (i == 7 ? 0.150 : b.y) + 0.014, z); } l.Add(new[] { M(b), b }); } return l; };
        m.Net("belly", "under", floor(false), down, 0.5); m.Net("bayF", "bay", floor(true), up, 0.8);

        // the panel between engine and rider, and the boards one's toes rest on
        { double[] xy = { 0.386, 0.388, 0.337, 0.624, 0.268, 0.677 }; var l = new List<V3>(); for (int i = 0; i < 3; i++) l.Add(v3(xy[i * 2], xy[i * 2 + 1], PanelZ(xy[i * 2 + 1]))); l.Add(v3(0, 0.702, PanelZ(0.702))); for (int i = 2; i >= 0; i--) l.Add(M(l[i])); V3 lo = v3(0.268, 0.160, PanelZ(0.388)); m.Flat("knee", "dark", aft, 0.8, l.ToArray()); var g = new List<V3>(); foreach (V3 p in l) g.Add(p + fore * 0.004); g.Add(M(lo) + fore * 0.004); g.Add(lo + fore * 0.004); m.Flat("bayB", "bay", fore, 0.8, g.ToArray()); }
        var t = new Pc("body"); const double top = 0.365, tx = 0.195; V3 s0 = v3(tx, 0.158, -0.030), s1 = v3(tx, 0.205, -0.550), s2 = v3(tx, 0.252, -1.070), b0 = v3(0.330, 0.158, -0.030), b1 = v3(0.352, 0.205, -0.550), b2 = v3(0.335, 0.252, -1.070);
        t.Flat("toe", "dark", v3(0, 0.8, -1), 0.9, v3(0.386, 0.388, PanelZ(0.388)), v3(tx, 0.388, PanelZ(0.388)), s0, b0); t.Net("board", "dark", new List<V3[]> { new[] { s0, b0 }, new[] { s1, b1 }, new[] { s2, b2 } }, up, 0.9); t.Net("boardD", "under", new List<V3[]> { new[] { s0 + down * 0.012, b0 + down * 0.012 }, new[] { s1 + down * 0.012, b1 + down * 0.012 }, new[] { s2 + down * 0.012, b2 + down * 0.012 } }, down, 0.4);
        Rod(t, "edge", "dark", 0.0125, 5, 0.5, b0.x, b0.y - 0.004, b0.z + 0.02, b1.x, b1.y - 0.004, b1.z, b2.x, b2.y - 0.004, b2.z, 0.235, 0.275, -1.300); t.Flat("boardE", "dark", v3(0, 0, -1), 0.5, s2, b2, b2 + down * 0.012, s2 + down * 0.012);
        // tunnel
        t.Flat("tunnel", "dark", side, v3(tx, top, PanelZ(0.388)), s0, s1, s2, v3(tx, 0.262, -1.345), v3(tx, top, -1.345)); m.Put(t); m.Put(t.Other("tunnelL")); m.Flat("tunnelT", "dark", up, 0.8, v3(-tx, top, -0.980), v3(tx, top, -0.980), v3(tx, top, -1.345), v3(-tx, top, -1.345));
        m.Flat("roofIn", "under", down, 0.3, v3(-tx, top - 0.004, 0.080), v3(tx, top - 0.004, 0.080), v3(tx, top - 0.004, -1.345), v3(-tx, top - 0.004, -1.345)); m.Flat("tailPlate", "dark", aft, 0.8, v3(-tx, 0.292, -1.345), v3(tx, 0.292, -1.345), v3(tx, top, -1.345), v3(-tx, top, -1.345));

        // rails the track slides on, with their yellow runners, and the arms that hold them
        var u = new Pc("body"); Bar(u, "rail", "dark", 0.128, 0.022, 0.050, 0.6, -0.050, 0.170, -0.110, 0.100, -0.150, 0.072, -1.150, 0.076); Bar(u, "runner", "strip", 0.143, 0.012, 0.020, 1.0, -0.105, 0.088, -0.180, 0.063, -1.110, 0.064); foreach (double z in new[] { -0.300, -0.800 }) Rod(u, "arm", "dark", 0.010, 4, 0.4, 0.160, 0.270, z, 0.128, 0.095, z - 0.200);
        Rod(m, "axle", "dark", 0.012, 5, 0.4, -0.150, WheelAt.y, WheelAt.z, 0.150, WheelAt.y, WheelAt.z); Rod(m, "cross", "dark", 0.010, 4, 0.4, -0.128, 0.150, -0.420, 0.128, 0.150, -0.420);

        // what carries the skis
        u.Box("leg", "dark", v3(0.285, 0.184, 0.720), v3(0.105, 0.046, 0.085), v3(0, 0, 9), "l", 0.6); Rod(u, "spindle", "dark", 0.021, 6, 0.5, SkiAt.x, 0.180, SkiAt.z, SkiAt.x, 0.292, SkiAt.z); Rod(u, "tie", "dark", 0.007, 4, 0.4, 0.060, 0.158, 0.655, 0.330, 0.186, 0.655);
        // rack: a low hoop that carries the lamp and a high one round the crate
        double[] lowR = { 0, 0.388, -1.432, 0.160, 0.388, -1.430, 0.205, 0.386, -1.390, 0.205, 0.378, -1.040 }, high = { 0, 0.690, -1.440, 0.170, 0.690, -1.438, 0.218, 0.690, -1.395, 0.218, 0.690, -1.115, 0.213, 0.660, -1.050, 0.202, 0.392, -0.945 };
        u.Rod("hoopLow", "dark", 0.0095, 5, lowR).Fine = 0.5; u.Rod("hoopHigh", "dark", 0.0105, 5, high).Fine = 0.5; Rod(u, "post", "dark", 0.0095, 5, 0.5, 0.205, 0.388, -1.375, 0.218, 0.690, -1.380); m.Put(u); m.Put(u.Other("rackL"));
        m.Box("tailCase", "dark", v3(0, 0.442, -1.414), v3(0.262, 0.094, 0.026), v3(0, 0, 0), "", 0.7); m.Flat("tailLamp", "tail", aft, 1.6, v3(-0.122, 0.402, -1.4285), v3(0.122, 0.402, -1.4285), v3(0.122, 0.482, -1.4285), v3(-0.122, 0.482, -1.4285)); m.Box("tailFoot", "dark", v3(0, 0.392, -1.400), v3(0.060, 0.020, 0.090), v3(0, 0, 0), "", 0.4);

        // bumper: a tube that hangs in front of the nose
        { double[] a = { 0.386, 0.335, 0.660, 0.366, 0.322, 0.880, 0.300, 0.292, 1.040, 0.215, 0.268, 1.110, 0, 0.262, 1.128 }; var p = new Pc("body"); p.Rod("bumper", "dark", 0.0115, 5, a).Fine = 0.6; m.Put(p); m.Put(p.Other("bumperL")); }
        // the handle of the starting cord, on the panel by the right knee (the cord goes through it to the engine: HoodStroke.cs)
        { const double hx = 0.275, hy = 0.486; double z = PanelZ(hy); m.Spin("pullRing", "grey", v3(hx, hy, z), aft, 8, true, 1.0, 0.000, 0.022, 0.006, 0.020, 0.006, 0.0001); m.Box("pullStem", "dark", v3(hx, hy, z - 0.012), v3(0.016, 0.014, 0.020), v3(0, 0, 0), "f", 0.8); Rod(m, "pull", "dark", 0.0115, 6, 1.0, hx - 0.040, hy, z - 0.026, hx + 0.040, hy, z - 0.026); }
        // the box for tools, in the nose
        m.Box("tools", "vinyl", v3(-0.130, 0.354, 0.866), v3(0.160, 0.106, 0.130), v3(0, 0, 0), "d", 0.8, 0.94); Low["body"] = m;
    }

    // ------------------------------------------------------------------ in front of the rider: fuel tank and gauges
    public static readonly V3 FaceAt = v3(0, 0.800, 0.004), FaceN = v3(0, 0.669, -0.743).Unit, FaceUp = v3(0, 0.743, 0.669).Unit;
    static void Inside()
    {
        var m = new Pc("inside"); var r = new Pc("inside");
        double[][] w = { new[] { 0.120, 0.690, 0.364 }, new[] { -0.010, 0.680, 0.366 }, new[] { -0.150, 0.660, 0.360 }, new[] { -0.285, 0.612, 0.360 } }; var rows = new List<V3[]>(); for (int i = 0; i < w.Length; i++) { double z = w[i][0], y = w[i][1], lo = w[i][2], k = z - PanelZ(lo); rows.Add(new[] { v3(0, y, z), v3(0.095, y - 0.006, z), v3(0.150, y - 0.034, z - 0.004), v3(0.176, y - 0.100, z - 0.012), v3(0.194, lo, i == 0 ? PanelZ(lo) : z - 0.055 * i / 3.0) }); }
        r.Net("tank", "vinyl", rows, p => v3(p.x, p.y - 0.45, 0)); r.Flat("tankB", "vinyl", v3(0, 0.4, -1), 0.8, rows[3][0], rows[3][1], rows[3][2], rows[3][3], rows[3][4], v3(0, 0.360, -0.340)); m.Put(r); m.Put(r.Other("tankL"));
        m.Spin("neck", "dark", v3(CapAt.x, CapAt.y - 0.016, CapAt.z), up, 10, false, 0.6, -0.006, 0.060, 0.010, 0.056, 0.014, 0.040);
        // the box of the gauges on a foot, at right angles to the look of the rider
        double a = Atan2(0.669, 0.743) * 180 / PI; V3 c = FaceAt - FaceN * 0.030; m.Box("dashBox", "dash", c, v3(0.312, 0.104, 0.060), v3(a, 0, 0), "b", 1.0); V3 X = side * 0.156, Y = FaceUp * 0.052, F = FaceAt; m.Flat("dashFace", "dash", FaceN, 1.6, F - X - Y, F + X - Y, F + X + Y, F - X + Y); m.Box("dashFoot", "dark", v3(0, 0.716, 0.044), v3(0.150, 0.100, 0.044), v3(0, 0, 0), "ud", 0.5);
        Low["inside"] = m;
        var f = new Pc("fuel"); f.Spin("cap", "dark", CapAt, up, 12, true, 1.8, 0.000, 0.047, 0.026, 0.046, 0.034, 0.038, 0.034, 0.0001); f.Box("capGrip", "dark", CapAt + up * 0.038, v3(0.072, 0.012, 0.016), v3(0, 20, 0), "d", 1.0); Low["fuel"] = f;
    }

    // ------------------------------------------------------------------ the long seat, in two halves: each is a place to get on
    static readonly Func<double, double> SeatY = Cad.L(-0.330, 0.562, -0.375, 0.594, -0.480, 0.598, -0.640, 0.590, -0.800, 0.604, -0.940, 0.613, -1.000, 0.600, -1.030, 0.552);
    static void Seat()
    {
        var m = new Pc("doorR"); var rows = new List<V3[]>(); foreach (double z in new[] { -0.330, -0.375, -0.480, -0.640, -0.800, -0.940, -1.000, -1.030 }) { double y = SeatY(z), k = z > -0.34 || z < -1.02 ? 0.92 : 1; rows.Add(new[] { v3(0, y, z), v3(0.095 * k, y - 0.004, z), v3(0.158 * k, y - 0.030, z), v3(0.188 * k, y - 0.085, z), v3(0.192 * k, 0.450, z), v3(0.184, 0.366, z) }); }
        m.Net("seat", "seat", rows, p => v3(p.x, p.y - 0.45, 0)); int e = rows.Count - 1; m.Flat("seatB", "seat", aft, 0.8, rows[e][0], rows[e][1], rows[e][2], rows[e][3], rows[e][4], rows[e][5], v3(0, 0.366, -1.030)); m.Flat("seatF", "seat", fore, 0.5, rows[0][0], rows[0][1], rows[0][2], rows[0][3], rows[0][4], rows[0][5], v3(0, 0.366, -0.330)); Low["doorR"] = m; Low["doorL"] = m.Other("doorL");
    }

    // ------------------------------------------------------------------ the wooden crate on the rack
    static void Crate()
    {
        const double x = 0.196, y0 = 0.388, y1 = 0.585, z0 = -1.386, z1 = -1.060, d = 0.016; Pc m = Low["body"]; Func<double, double, double, V3> k = v3;
        m.Flat("crateB", "wood", aft, k(-x, y0, z0), k(x, y0, z0), k(x, y1, z0), k(-x, y1, z0)); m.Flat("crateF", "wood", fore, 0.7, k(-x, y0, z1), k(x, y0, z1), k(x, y1, z1), k(-x, y1, z1)); foreach (int s in new[] { -1, 1 }) m.Flat("crateS", "wood", side * s, k(x * s, y0, z0), k(x * s, y0, z1), k(x * s, y1, z1), k(x * s, y1, z0));
        double a = x - d, c0 = z0 + d, c1 = z1 - d, f = y0 + d; m.Flat("holeB", "wood", fore, 0.6, k(-a, f, c0), k(a, f, c0), k(a, y1, c0), k(-a, y1, c0)); m.Flat("holeF", "wood", aft, 0.6, k(-a, f, c1), k(a, f, c1), k(a, y1, c1), k(-a, y1, c1)); foreach (int s in new[] { -1, 1 }) m.Flat("holeS", "wood", side * -s, 0.6, k(a * s, f, c0), k(a * s, f, c1), k(a * s, y1, c1), k(a * s, y1, c0)); m.Flat("holeD", "wood", up, 0.6, k(-a, f, c0), k(a, f, c0), k(a, f, c1), k(-a, f, c1));
        V3[] O = { k(-x, y1, z0), k(x, y1, z0), k(x, y1, z1), k(-x, y1, z1), k(-x, y1, z0) }, I = { k(-a, y1, c0), k(a, y1, c0), k(a, y1, c1), k(-a, y1, c1), k(-a, y1, c0) }; var R = new List<V3[]>(); for (int i = 0; i < 5; i++) R.Add(new[] { O[i], I[i] }); m.Net("crateRim", "wood", R, up, 0.6);
        foreach (int s in new[] { -1, 1 }) { m.Box("batten", "wood", v3(0.150 * s, (y0 + y1) / 2, z0 - 0.007), v3(0.040, y1 - y0 - 0.012, 0.014), v3(0, 0, 0), "f", 0.8); }
        var t = new Pc("trunk"); t.Box("lid", "wood", v3(0, y1 + 0.011, (z0 + z1) / 2 - 0.002), v3(0.412, 0.020, 0.348), v3(0, 0, 0), ""); foreach (double z in new[] { -1.130, -1.310 }) t.Box("slat", "wood", v3(0, y1 + 0.027, z), v3(0.400, 0.014, 0.046), v3(0, 0, 0), "d", 0.8); t.Box("hasp", "grey", v3(0, y1 + 0.004, z0 - 0.012), v3(0.050, 0.046, 0.010), v3(0, 0, 0), "", 1.4); Low["trunk"] = t;
    }

    // ------------------------------------------------------------------ handlebar: it turns round the column that comes up out of the tank
    static void Steering()
    {
        var m = new Pc("steering"); var r = new Pc("steering"); Rod(m, "stem", "dark", 0.0145, 6, 0.6, 0, 0.655, -0.006, 0, 0.758, -0.050); m.Box("clamp", "dark", v3(0, 0.764, -0.054), v3(0.104, 0.030, 0.050), v3(-23, 0, 0), "", 0.9); m.Spin("stop", "tail", v3(0.222, 0.950, -0.185), v3(0, 0.92, -0.39), 8, true, 1.6, 0, 0.009, 0.012, 0.011, 0.014, 0.0001);
        r.Rod("bar", "dark", 0.0110, 6, 0, 0.768, -0.056, 0.050, 0.772, -0.058, 0.118, 0.858, -0.112, 0.172, 0.918, -0.158, 0.225, 0.928, -0.180, 0.268, 0.921, -0.196).Fine = 0.8;
        Rod(r, "grip", "rubber", 0.0175, 7, 1.2, 0.252, 0.924, -0.190, 0.378, 0.898, -0.236); r.Spin("gripEnd", "rubber", v3(0.376, 0.8985, -0.2353), v3(0.94, -0.19, -0.34), 7, true, 1.0, 0, 0.023, 0.006, 0.023, 0.009, 0.0001); r.Box("control", "dark", v3(0.226, 0.930, -0.178), v3(0.050, 0.040, 0.044), v3(-20, 20, -8), "", 1.0); Rod(r, "lever", "dark", 0.0055, 4, 0.8, 0.222, 0.922, -0.150, 0.258, 0.912, -0.138, 0.352, 0.890, -0.186); m.Put(r); m.Put(r.Other("barL")); foreach (Sh s in m.S) for (int i = 0; i < s.P.Count; i++) s.P[i] = s.P[i] + down * 0.018; Low["steering"] = m;
    }

    // ------------------------------------------------------------------ a ski, round the axis it steers on
    static void Ski()
    {
        var c = new Pc("ski"); double[][] w = { new[] { 0.360, 0.034, 0.058 }, new[] { 0.440, 0.016, 0.066 }, new[] { 0.960, 0.014, 0.066 }, new[] { 1.120, 0.030, 0.064 }, new[] { 1.250, 0.084, 0.060 }, new[] { 1.350, 0.158, 0.052 }, new[] { 1.400, 0.214, 0.036 } }; double X = SkiAt.x; var T = new List<V3[]>(); var R = new List<V3[]>(); var L = new List<V3[]>(); var D = new List<V3[]>();
        foreach (double[] s in w) { double z = s[0], y = s[1], h = s[2]; T.Add(new[] { v3(X - h, y + 0.020, z), v3(X - h + 0.012, y, z), v3(X + h - 0.012, y, z), v3(X + h, y + 0.020, z) }); R.Add(new[] { v3(X + h, y + 0.020, z), v3(X + h + 0.003, y - 0.012, z) }); L.Add(new[] { v3(X - h, y + 0.020, z), v3(X - h - 0.003, y - 0.012, z) }); D.Add(new[] { v3(X - h - 0.003, y - 0.012, z), v3(X + h + 0.003, y - 0.012, z) }); }
        c.Net("blade", "dark", T, up, 1.1); c.Net("skinR", "strip", R, side, 0.8); c.Net("skinL", "strip", L, side * -1, 0.8); c.Net("skinD", "strip", D, down, 0.4); c.Flat("skinB", "strip", aft, 0.6, T[0][0], T[0][3], R[0][1], L[0][1]); c.Flat("skinT", "strip", v3(0, 0.6, 1), 0.6, T[6][0], T[6][1], T[6][2], T[6][3], R[6][1], L[6][1]);
        foreach (int s in new[] { -1, 1 }) c.Rod("loop", "dark", 0.0085, 5, X + 0.034 * s, 0.222, 1.392, X + 0.046 * s, 0.262, 1.335, X + 0.044 * s, 0.250, 1.215, X + 0.022 * s, 0.150, 1.075, X + 0.012 * s, 0.040, 1.010).Fine = 0.5;
        Bar(c, "spring", "dark", X, 0.046, 0.013, 0.8, 1.000, 0.046, 0.900, 0.104, 0.720, 0.140, 0.540, 0.104, 0.430, 0.038); c.Box("saddle", "dark", v3(X, 0.158, 0.720), v3(0.058, 0.040, 0.090), v3(0, 0, 0), "d", 0.7); c.Box("shoe", "dark", v3(X, 0.040, 1.004), v3(0.056, 0.050, 0.044), v3(0, 0, 0), "d", 0.7);
        Rod(c, "shock", "dark", 0.0185, 6, 0.6, X, 0.078, 0.985, X, 0.150, 0.880); Rod(c, "shockRod", "trim", 0.0085, 5, 0.5, X, 0.142, 0.892, X, 0.196, 0.790);
        var r = new Pc("skiR"); r.Put(c, p => p - SkiAt); Low["skiR"] = r; Low["skiL"] = r.Other("skiL");
    }

    // ------------------------------------------------------------------ the track: one loop with its lugs, in as many positions as Phases
    static List<V2> Loop()
    {
        const double bottom = 0.020; double wy = WheelAt.y, wz = WheelAt.z, ro = wy - bottom, sy = 0.262, sz = -0.060, rs = 0.084; var l = new List<V2> { q(-0.170, bottom), q(-0.500, bottom - 0.001), q(-0.850, bottom - 0.001) }; for (int a = -90; a >= -270; a -= 30) l.Add(q(wz + ro * Cos(a * PI / 180), wy + ro * Sin(a * PI / 180))); l.Add(q(-0.60, 0.290)); foreach (double a in new[] { 98.0, 58, 18, -22, -52 }) l.Add(q(sz + rs * Cos(a * PI / 180), sy + rs * Sin(a * PI / 180))); l.Add(l[0]); return l;
    }
    static void Track()
    {
        List<V2> l = Loop(); var run = new double[l.Count]; for (int i = 1; i < l.Count; i++) run[i] = run[i - 1] + (l[i] - l[i - 1]).Len; double all = run[l.Count - 1]; const int lugs = 46; double pitch = all / lugs; V2 mid = q(-0.6, 0.15);
        Func<double, V2[]> at = s => { s = (s % all + all) % all; int i = 0; while (s > run[i + 1]) i++; double t = (s - run[i]) / (run[i + 1] - run[i]); V2 d = l[i + 1] - l[i], n = q(-d.y / d.Len, d.x / d.Len), p = l[i] + d * t; return new[] { p, q(d.x / d.Len, d.y / d.Len), n }; };      // the point, the way it goes, outwards
        { V2[] a = at(0.3); if (a[2].y > 0) throw new Exception("the track is inside out"); }
        Sh b0 = null, n0 = null, e0 = null, g0 = null; const double w = 0.190; double from = run[9] + 0.14, to = run[11];      // under the tunnel's roof nobody sees the lugs
        for (int f = 0; f < Phases; f++)
        {
            var m = new Pc("track" + f); var R = new List<V3[]>(); foreach (V2 p in l) R.Add(new[] { v3(-w, p.y, p.x), v3(w, p.y, p.x) }); Sh b = m.Net("belt", "tread", R, p => { double z = Max(-1.21, Min(-0.06, p.z)); return v3(0, p.y - (z > -0.17 ? 0.262 : 0.12 + (z + 1.21) * 0.10), p.z - z); }, 0.55); if (b0 == null) b0 = b; else b.Of = b0;
            for (int k = 0; k < lugs; k++)
            {
                double s = (k + f / (double)Phases) * pitch; if (s > from && s < to) continue; V2[] a = at(s); Func<double, double, double, V3> c = (x, t, h) => v3(x, a[0].y + a[1].y * t + a[2].y * h, a[0].x + a[1].x * t + a[2].x * h); double h1 = 0.021, t0 = 0.013, t1 = 0.0075, x0 = 0.182; V3 o = v3(0, a[2].y, a[2].x);
                var N = new List<V3[]> { new[] { c(-x0, -t0, 0), c(x0, -t0, 0) }, new[] { c(-x0, -t1, h1), c(x0, -t1, h1) }, new[] { c(-x0, t1, h1), c(x0, t1, h1) }, new[] { c(-x0, t0, 0), c(x0, t0, 0) } }; V3 mm = c(0, 0, 0); Sh n = m.Net("lug", "tread", N, p => p - mm, 0.8), e = m.Net("lugE", "tread", new List<V3[]> { new[] { c(x0, -t0, 0), c(x0, -t1, h1) }, new[] { c(x0, t0, 0), c(x0, t1, h1) } }, side, 0.8), g = m.Net("lugG", "tread", new List<V3[]> { new[] { c(-x0, -t0, 0), c(-x0, -t1, h1) }, new[] { c(-x0, t0, 0), c(-x0, t1, h1) } }, side * -1, 0.8);
                if (n0 == null) { n0 = n; e0 = e; g0 = g; } else { n.Of = n0; e.Of = e0; g.Of = g0; }
            }
            Low[m.Name] = m;
        }
    }

    static void Wheel()
    {
        // one of the two at the end of the track, round its middle; +x is the outer side
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, side, 14, true, 1.8, 0.015, WheelR, 0.017, 0.068, 0.008, 0.062, 0.008, 0.028, 0.018, 0.024, 0.020, 0.0001); w.Spin("tyre", "rubber", c, side, 14, false, 0.7, -0.015, WheelR, 0.015, WheelR); w.Spin("wheelIn", "wheelin", c, side * -1, 14, true, 0.6, 0.015, WheelR, 0.008, 0.062, 0.008, 0.0001); Low["wheel"] = w;
    }

    // ------------------------------------------------------------------ snow, lit lamps, faces of the gauges: with their own drawings
    static V3 Top(V2 p) { V3 d = Deck(p.x, p.y); double a = Easel.Sm(0.288, 0.236, Abs(p.x)) * Easel.Sm(0.668, 0.612, p.y) * Easel.Sm(0.130, 0.290, p.y); return v3(p.x, d.y + Max(0, 0.779 - d.y) * a, p.y); }
    static V3 OnSeat(V2 p) { double k = Abs(p.x) / 0.188; return v3(p.x, SeatY(p.y) - 0.004 - 0.075 * Pow(Min(1, k), 3.2), p.y); }
    /// <summary>The picture of the gauges, 512 x 256: revs, speed, fuel side by side (real metres).</summary>
    public const int DashW = 512, DashH = 256; public const double DashDpm = 2000; public static readonly double[] DialX = { -0.0790, 0, 0.0730 }, DialR = { 0.0360, 0.0420, 0.0310 };
    static void Loosen()
    {
        Mesh3 sh = Cad.SnowOn(Top, -1, (u, v) => { double z = 0.142 + 0.500 * v, x = ShX(z) - 0.010; return q((u * 2 - 1) * x, z); }, 0.58, 0.50, 9, 8, 0.030, 3); Action<Mesh3> more = a => { int b = sh.P.Count; for (int i = 0; i < a.P.Count; i++) { sh.Add(a.P[i], a.N[i]); sh.U[b + i] = a.U[i]; } for (int t = 0; t + 2 < a.T.Count; t += 3) sh.Tri(b + a.T[t], b + a.T[t + 1], b + a.T[t + 2], Mat.White); };
        more(Cad.SnowOn(p => v3(p.x, 0.770 + 0.018 * (p.y - 0.604) / 0.214, p.y), -1, (u, v) => q((u * 2 - 1) * 0.108, 0.640 + 0.176 * v), 0.21, 0.18, 5, 4, 0.026, 7)); more(Cad.SnowOn(p => Deck(p.x, p.y), -1, (u, v) => { double z = 0.868 + 0.140 * v, x = Min(0.205, ShX(z) - 0.012); return q((u * 2 - 1) * x, z); }, 0.38, 0.16, 6, 4, 0.024, 5)); Loose["snow_hood"] = sh; Loose["snow_trunk"] = Cad.SnowOn(p => v3(p.x, 0.617, p.y), -1, (u, v) => q((u * 2 - 1) * 0.200, -1.392 + 0.330 * v), 0.40, 0.33, 6, 6, 0.034, 11); Loose["snow_roof"] = Cad.SnowOn(OnSeat, -1, (u, v) => q((u * 2 - 1) * 0.176, -1.022 + 0.670 * v), 0.36, 0.67, 6, 8, 0.036, 23);
        Action<Mesh3, V3, V3, V3, V3, V3, int> quad = (g, a, b, c, d, n, mat) => { int i = g.Add(a, n); g.Add(b, n); g.Add(c, n); g.Add(d, n); g.U[i] = new V2(0, 0); g.U[i + 1] = new V2(1, 0); g.U[i + 2] = new V2(1, 1); g.U[i + 3] = new V2(0, 1); g.Tri(i, i + 1, i + 2, mat); g.Tri(i, i + 2, i + 3, mat); };
        { V3 a = Deck(0.118, 0.862) + down * 0.006, b = v3(0.104, 0.788, 0.818), n = V3.Cross(side, b - a).Unit; if (n.z < 0) n = n * -1; Func<double, double, V3> f = (x, t) => { V3 p = a + (b - a) * t; return v3(x, p.y, p.z) + n * 0.0035; }; var g = new Mesh3(); quad(g, f(-LampX, LampT0), f(LampX, LampT0), f(LampX, LampT1), f(-LampX, LampT1), n, Mat.Lamp); Loose["glow_head"] = g; }
        { var g = new Mesh3(); quad(g, v3(-0.114, 0.409, -1.4315), v3(0.114, 0.409, -1.4315), v3(0.114, 0.475, -1.4315), v3(-0.114, 0.475, -1.4315), aft, Mat.Red); Loose["glow_tail"] = g; }
        var df = new Mesh3(); for (int k = 0; k < 3; k++) { double R = DialR[k]; const int sides = 18; int first = -1; V3 c = FaceAt + side * DialX[k] + FaceN * 0.0012; for (int j = -1; j < sides; j++) { double an = 2 * PI * (j + 0.5) / sides, ox = j < 0 ? 0 : R * Cos(an), oy = j < 0 ? 0 : R * Sin(an); int i = df.Add(c + side * ox + FaceUp * oy, FaceN); if (j < 0) first = i; df.U[i] = new V2((k * 170 + 2 + (ox + R) * DashDpm) / DashW, 1 - (2 + (R - oy) * DashDpm) / DashH); } for (int j = 0; j < sides; j++) df.Tri(first, first + 1 + j, first + 1 + (j + 1) % sides, Mat.Dial); } Loose["dashface"] = df;
        foreach (var l in Loose) l.Value.Orient();
    }
    /// <summary>The glass of the headlight on the front of its pod: half its width, from where to where up the front (0..1).</summary>
    public const double LampX = 0.082, LampT0 = 0.36, LampT1 = 0.90;
}
