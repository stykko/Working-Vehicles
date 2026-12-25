using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The simple model of the trailer: a small steel container on one axle, two doors with bars behind, a drawbar with its leg in front, cartons of tins inside.
/// Real metres: x right, y up, z forward, the ground at y 0, the middle of the box at z 0. The sheets whose piece is called "skin..." take the game's own
/// picture of the cannery's container (the mod lays it over them), the paint given here is only used when that picture is not there.
/// </summary>
static class Haul
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>(); public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 q(double a, double b) { return new V2(a, b); }
    static readonly V3 up = v3(0, 1, 0), down = v3(0, -1, 0), fore = v3(0, 0, 1), aft = v3(0, 0, -1), side = v3(1, 0, 0), none = v3(0, 0, 0);
    static V3 M(V3 p) { return v3(-p.x, p.y, p.z); }

    // the box: half its width, where it begins below and ends above, front, back, the cut corners in front, the rail along its upper edge
    public const double W = 0.780, YB = 0.540, YT = 1.980, ZF = 1.280, ZR = -1.400, CH = 0.130, RH = 0.085, E = 0.012, Crown = 0.045;
    // the opening behind and the leaves in it
    public const double OX = 0.700, OY0 = 0.566, OY1 = 1.898, LeafZ = ZR - 0.036, HingeX = 0.712;
    public static readonly V3 HingeR = v3(HingeX, 0, LeafZ + 0.006), Ball = v3(0, 0.462, 2.205), WheelAt = v3(0.905, 0.340, -0.160);
    public const double WheelR = 0.340, Part = 0.560;      // Part: the ends of each side, a sheet of their own (the picture is put together there)

    static double RoofY(double x) { double k = x / (W + E); return YT + Crown * (1 - k * k); }

    static void Bar(Pc m, string name, string look, double r, int sides, double fine, params double[] xyz)
    {
        Sh s = m.Rod(name, look, r, sides, xyz); s.Fine = fine; int n = xyz.Length / 3; V3 a = v3(xyz[0], xyz[1], xyz[2]), b = v3(xyz[3], xyz[4], xyz[5]), y = v3(xyz[n * 3 - 3], xyz[n * 3 - 2], xyz[n * 3 - 1]), z = v3(xyz[n * 3 - 6], xyz[n * 3 - 5], xyz[n * 3 - 4]);
        var A = new V3[sides]; var B = new V3[sides]; for (int k = 0; k < sides; k++) { A[k] = s.P[k]; B[k] = s.P[(n - 1) * (sides + 1) + k]; } m.Flat(name + "A", look, a - b, fine, A); m.Flat(name + "B", look, y - z, fine, B);
    }

    /// <summary>The same sheets somewhere else, with the same pictures.</summary>
    static void Again(Pc to, Pc from, Func<V3, V3> f)
    {
        foreach (Sh a in from.S) { var b = new Sh { Name = a.Name, Look = a.Look, Fine = a.Fine, Flow = a.Flow, Soft = a.Soft, Of = a.Src }; foreach (V3 p in a.P) b.P.Add(f(p)); b.Q.AddRange(a.Q); b.T.AddRange(a.T); to.S.Add(b); }
    }

    public static void BuildLow()
    {
        Low.Clear(); Loose.Clear(); Action<string, double, double, double> c = (n, a, b, d) => Rays.clay[n] = v3(a, b, d);
        c("paint", 0.52, 0.62, 0.58); c("dark", 0.24, 0.24, 0.27); c("under", 0.22, 0.22, 0.23); c("grey", 0.52, 0.53, 0.55); c("guard", 0.60, 0.62, 0.64); c("ply", 0.55, 0.45, 0.32); c("deckwood", 0.42, 0.34, 0.26); c("carton", 0.58, 0.44, 0.30); c("jamb", 0.45, 0.54, 0.50); c("rubber", 0.16, 0.16, 0.17); c("amber", 0.85, 0.50, 0.10); c("tail", 0.75, 0.12, 0.10); c("plate", 0.86, 0.86, 0.84);
        Wheel(); Skin(); Body(); Doors(); Inside(); Leg(); Hitch(); Loosen();
    }

    // ------------------------------------------------------------------ the outside of the box
    static void Skin()
    {
        var m = new Pc("skin") { Soft = 20 }; var r = new Pc("skin"); double y0 = YB, y1 = YT - RH; double[] z = { ZR, ZR + Part, ZF - CH - Part, ZF - CH };
        for (int i = 0; i < 3; i++) r.Flat("side" + i, "paint", side, v3(W, y0, z[i]), v3(W, y0, z[i + 1]), v3(W, y1, z[i + 1]), v3(W, y1, z[i]));
        r.Flat("corner", "paint", v3(1, 0, 1), v3(W, y0, ZF - CH), v3(W - CH, y0, ZF), v3(W - CH, y1, ZF), v3(W, y1, ZF - CH));
        // the rail that goes round under the roof
        { double k = E * Tan(PI / 8); V3[] a = { v3(W, 0, ZR), v3(W, 0, ZF - CH), v3(W - CH, 0, ZF), v3(0, 0, ZF) }, b = { v3(W + E, 0, ZR), v3(W + E, 0, ZF - CH + k), v3(W - CH + k, 0, ZF + E), v3(0, 0, ZF + E) }; for (int i = 0; i < 3; i++) { Func<V3, double, V3> h = (p, y) => v3(p.x, y, p.z); V3 n = i == 0 ? side : i == 1 ? v3(1, 0, 1) : fore; r.Flat("rail" + i, "paint", n, h(b[i], y1), h(b[i + 1], y1), h(b[i + 1], YT), h(b[i], YT)); r.Flat("railD" + i, "paint", down, 0.5, h(a[i], y1), h(a[i + 1], y1), h(b[i + 1], y1), h(b[i], y1)); } r.Flat("railE", "paint", aft, 0.5, v3(W, y1, ZR), v3(W + E, y1, ZR), v3(W + E, YT, ZR), v3(W, YT, ZR)); }
        // what frames the doors
        r.Flat("post", "paint", aft, v3(OX, y0, ZR), v3(W, y0, ZR), v3(W, YT, ZR), v3(OX, YT, ZR)); m.Put(r); m.Put(r.Other("skinL"));
        m.Flat("front", "paint", fore, v3(-(W - CH), y0, ZF), v3(W - CH, y0, ZF), v3(W - CH, y1, ZF), v3(-(W - CH), y1, ZF)); m.Flat("header", "paint", aft, v3(-OX, OY1, ZR), v3(OX, OY1, ZR), v3(OX, YT, ZR), v3(-OX, YT, ZR)); m.Flat("sill", "paint", aft, v3(-OX, y0, ZR), v3(OX, y0, ZR), v3(OX, OY0, ZR), v3(-OX, OY0, ZR));
        // roof, a little arched, and the two slivers under its ends
        { double k = E * Tan(PI / 8), w = W + E; var o = new List<V2> { q(0, ZR - 0.010), q(0.42, ZR - 0.010), q(w, ZR - 0.010), q(w, ZF - CH + k), q(W - CH + k, ZF + E), q(0.42, ZF + E), q(0, ZF + E), q(-0.42, ZF + E), q(-(W - CH + k), ZF + E), q(-w, ZF - CH + k), q(-w, ZR - 0.010), q(-0.42, ZR - 0.010) };
          var ln = new List<List<V2>>(); foreach (double x in new[] { -0.42, 0, 0.42 }) ln.Add(new List<V2> { q(x, ZR - 0.010), q(x, ZF + E) }); m.Face("roof", "paint", o, ln, p => v3(p.x, RoofY(p.x), p.y), up);
          m.Flat("gableB", "paint", aft, 0.8, v3(-w, YT, ZR - 0.010), v3(w, YT, ZR - 0.010), v3(0.42, RoofY(0.42), ZR - 0.010), v3(0, RoofY(0), ZR - 0.010), v3(-0.42, RoofY(0.42), ZR - 0.010)); double xf = W - CH + k; m.Flat("gableF", "paint", fore, 0.8, v3(-xf, YT, ZF + E), v3(xf, YT, ZF + E), v3(xf, RoofY(xf), ZF + E), v3(0.42, RoofY(0.42), ZF + E), v3(0, RoofY(0), ZF + E), v3(-0.42, RoofY(0.42), ZF + E), v3(-xf, RoofY(xf), ZF + E));
          foreach (int s in new[] { -1, 1 }) m.Flat("gableC", "paint", v3(s, 0, 1), 0.8, v3(s * w, YT, ZF - CH + k), v3(s * xf, YT, ZF + E), v3(s * xf, RoofY(xf), ZF + E)); m.Flat("lip", "paint", down, 0.4, v3(-w, YT, ZR), v3(w, YT, ZR), v3(w, YT, ZR - 0.010), v3(-w, YT, ZR - 0.010)); }
        Low["skin"] = m;
    }

    // ------------------------------------------------------------------ frame, drawbar, axle, fenders, lamps
    static void Body()
    {
        var m = new Pc("body"); var r = new Pc("body"); V3 w0 = WheelAt;
        r.Box("beam", "dark", v3(0.520, 0.478, (ZR + ZF) / 2), v3(0.060, 0.104, ZF - ZR - 0.04), none, "u", 0.6);
        // the skirt under the side, and what closes the box below
        r.Net("skirt", "dark", new List<V3[]> { new[] { v3(W + 0.008, YB + 0.004, ZR), v3(W + 0.008, YB - 0.060, ZR), v3(W - 0.030, YB - 0.060, ZR) }, new[] { v3(W + 0.008, YB + 0.004, ZF - CH), v3(W + 0.008, YB - 0.060, ZF - CH), v3(W - 0.030, YB - 0.060, ZF - CH) } }, v3(1, -0.4, 0), 0.8);
        r.Flat("skirtT", "dark", up, 0.4, v3(W, YB + 0.004, ZR), v3(W + 0.008, YB + 0.004, ZR), v3(W + 0.008, YB + 0.004, ZF - CH), v3(W, YB + 0.004, ZF - CH)); r.Flat("skirtE", "dark", aft, 0.6, v3(W - 0.030, YB - 0.060, ZR), v3(W + 0.008, YB - 0.060, ZR), v3(W + 0.008, YB, ZR), v3(W - 0.030, YB, ZR));
        m.Flat("floorD", "under", down, 0.5, v3(-W, YB - 0.010, ZR), v3(W, YB - 0.010, ZR), v3(W, YB - 0.010, ZF - CH), v3(W - CH, YB - 0.010, ZF), v3(-(W - CH), YB - 0.010, ZF), v3(-W, YB - 0.010, ZF - CH));
        // drawbar: two beams that meet at the coupling
        { V3 a = v3(0.520, 0.458, 0.560), b = v3(0.050, 0.458, 2.040); double l = (b - a).Len, an = Atan2(b.x - a.x, b.z - a.z) * 180 / PI; r.Box("arm", "dark", (a + b) * 0.5, v3(0.060, 0.092, l), v3(0, an, 0), "", 0.8); }
        m.Box("tongue", "dark", v3(0, 0.510, 1.880), v3(0.250, 0.012, 0.300), none, "", 0.8); m.Box("coupler", "grey", v3(0, 0.476, 2.100), v3(0.096, 0.072, 0.250), none, "", 1.2, 0.72); m.Spin("socket", "grey", v3(0, 0.436, Ball.z), up, 8, false, 1.0, 0, 0.046, 0.044, 0.054, 0.076, 0.036, 0.080, 0.0001); m.Box("latch", "dark", v3(0, 0.528, 2.110), v3(0.022, 0.018, 0.150), v3(-9, 0, 0), "", 1.0);
        r.Rod("chain", "dark", 0.0095, 4, 0.052, 0.420, 1.960, 0.075, 0.300, 2.010, 0.085, 0.270, 2.075, 0.070, 0.330, 2.140).Fine = 0.6;
        // the outer tube of the leg, with its crank
        Bar(m, "tube", "grey", 0.030, 7, 0.8, 0, 0.330, LegZ, 0, 0.830, LegZ); m.Rod("crank", "dark", 0.0085, 4, 0, 0.836, LegZ, 0, 0.862, LegZ, 0.120, 0.862, LegZ + 0.015, 0.124, 0.905, LegZ + 0.016).Fine = 0.6;
        // axle on two springs
        Bar(m, "axle", "dark", 0.030, 6, 0.4, -0.82, w0.y, w0.z, 0.82, w0.y, w0.z); { var R = new List<V3[]>(); foreach (var p in new[] { q(-0.40, 0.428), q(-0.20, 0.384), q(0, 0.372), q(0.20, 0.384), q(0.40, 0.428) }) { double z = w0.z + p.x; R.Add(new[] { v3(0.605, p.y + 0.016, z), v3(0.655, p.y + 0.016, z), v3(0.655, p.y - 0.016, z), v3(0.605, p.y - 0.016, z), v3(0.605, p.y + 0.016, z) }); } r.Net("spring", "dark", R, p => v3(p.x - 0.63, p.y - (0.372 + 0.35 * (p.z - w0.z) * (p.z - w0.z)), 0), 0.5); }
        // fender: a strip bent over the wheel, with a turned edge; the flap behind it
        {
            V2[] o = { q(0.475, 0.415), q(0.420, 0.640), q(0.240, 0.775), q(-0.240, 0.775), q(-0.420, 0.640), q(-0.475, 0.415) }; var R = new List<V3[]>(); foreach (V2 p in o) { V2 d = q(p.x, p.y - 0.34); double l = d.Len; V2 n = q(d.x / l, d.y / l); double z = w0.z + p.x; R.Add(new[] { v3(W, p.y, z), v3(1.022, p.y, z), v3(1.034, p.y - n.y * 0.020, z - n.x * 0.020), v3(1.034, p.y - n.y * 0.052, z - n.x * 0.052) }); }
            r.Net("fender", "dark", R, p => v3(p.x > 1.028 ? 1 : 0.02, p.y - 0.34, p.z - w0.z), 1.2); r.Flat("flap", "rubber", aft, 0.8, v3(0.812, 0.150, w0.z - 0.482), v3(1.010, 0.150, w0.z - 0.482), v3(1.016, 0.430, w0.z - 0.474), v3(0.806, 0.430, w0.z - 0.474));
        }
        // plate against stones: over the lower part of the front and round its cut corners
        { double y0 = YB + 0.002, y1 = 1.000, e = 0.006, k = e * Tan(PI / 8); V3[] a = { v3(W + e, 0, ZF - CH - 0.030), v3(W + e, 0, ZF - CH + k), v3(W - CH + k, 0, ZF + e), v3(0, 0, ZF + e) }; var R = new List<V3[]>(); foreach (V3 p in a) R.Add(new[] { v3(p.x, y0, p.z), v3(p.x, y1, p.z), v3(p.x - (p.x > 0.7 ? e : 0), y1, p.z - (p.z > ZF ? e : 0)) }); r.Net("guard", "guard", R, v3(0.4, 0.05, 1)); r.S[r.S.Count - 1].Soft = 20; }
        // sill behind with lamps, plate and bumper
        m.Box("sillB", "dark", v3(0, 0.492, ZR - 0.022), v3(1.560, 0.088, 0.044), none, "f", 0.9); r.Box("tailLamp", "tail", v3(0.655, 0.494, ZR - 0.052), v3(0.170, 0.062, 0.020), none, "f", 2.0); r.Box("sideLamp", "tail", v3(W + 0.012, 0.515, ZR + 0.090), v3(0.012, 0.034, 0.070), none, "l", 1.6); r.Box("frontLamp", "amber", v3(W - CH / 2 + 0.004, 1.800, ZF - CH / 2 + 0.004), v3(0.072, 0.034, 0.012), v3(0, 45, 0), "b", 1.6);
        m.Box("plate", "plate", v3(0, 0.476, ZR - 0.050), v3(0.300, 0.150, 0.008), none, "f", 2.0); Bar(m, "bumper", "dark", 0.026, 6, 0.6, -0.560, 0.395, ZR - 0.105, 0.560, 0.395, ZR - 0.105); r.Box("bumperArm", "dark", v3(0.400, 0.425, ZR - 0.050), v3(0.040, 0.036, 0.130), v3(-20, 0, 0), "", 0.6);
        // the spare wheel on the front, on its bracket
        m.Box("spareArm", "dark", v3(0, 1.390, ZF + 0.018), v3(0.110, 0.420, 0.030), none, "b", 0.6); Again(m, Low["wheel"], p => v3(-p.z * 0.94, 1.390 + p.y * 0.94, ZF + 0.118 + p.x * 0.94));
        m.Put(r); m.Put(r.Other("bodyL")); Low["body"] = m;
    }
    public const double LegZ = 1.800;

    // ------------------------------------------------------------------ the two leaves: the outer skin is a piece of its own
    static void Doors()
    {
        const double x0 = 0.004, x1 = 0.696, y0 = 0.572, y1 = 1.892; double zo = LeafZ, zi = ZR - 0.002;
        var s = new Pc("skintrunk"); s.Flat("leaf", "paint", aft, v3(x0, y0, zo), v3(x1, y0, zo), v3(x1, y1, zo), v3(x0, y1, zo)); Low["skintrunk"] = s; Low["skinleaf"] = s.Other("skinleaf");
        var t = new Pc("trunk"); t.Flat("leafIn", "jamb", fore, 0.8, v3(x0, y0, zi), v3(x1, y0, zi), v3(x1, y1, zi), v3(x0, y1, zi));
        V3[] a = { v3(x0, y0, 0), v3(x1, y0, 0), v3(x1, y1, 0), v3(x0, y1, 0) }; V3[] n = { down, side, up, side * -1 }; for (int i = 0; i < 4; i++) { V3 p = a[i], w = a[(i + 1) % 4]; t.Flat("leafE" + i, "jamb", n[i], 0.7, p + fore * zo, w + fore * zo, w + fore * zi, p + fore * zi); }
        foreach (double x in new[] { 0.130, 0.520 })
        {
            Bar(t, "lock", "grey", 0.0135, 6, 0.8, x, 0.556, zo - 0.026, x, 1.910, zo - 0.026); foreach (double y in new[] { 0.640, 1.240, 1.830 }) t.Box("clasp", "grey", v3(x, y, zo - 0.018), v3(0.062, 0.036, 0.040), none, "f", 0.8);
            t.Box("handle", "grey", v3(x + 0.098, 1.020, zo - 0.040), v3(0.215, 0.026, 0.010), v3(0, 0, x > 0.3 ? 0 : 3), "", 1.0); t.Box("keep", "grey", v3(x + 0.188, 1.020, zo - 0.018), v3(0.036, 0.070, 0.036), none, "f", 0.8);
        }
        foreach (double y in new[] { 0.700, 1.235, 1.770 }) t.Box("hinge", "grey", v3(0.704, y, zo - 0.004), v3(0.070, 0.090, 0.018), none, "f", 0.8);
        Low["trunk"] = t; var l = t.Other("leaf"); l.Flat("flag", "plate", aft, 2.4, v3(-0.505, 1.440, zo - 0.0025), v3(-0.205, 1.440, zo - 0.0025), v3(-0.205, 1.600, zo - 0.0025), v3(-0.505, 1.600, zo - 0.0025)); Low["leaf"] = l;
    }

    // ------------------------------------------------------------------ inside: boards and cartons
    static void Inside()
    {
        var m = new Pc("inside"); const double zi = 1.110; double y0 = OY0, y1 = OY1; m.Flat("floor", "deckwood", up, 0.9, v3(-OX, y0, ZR), v3(OX, y0, ZR), v3(OX, y0, zi), v3(-OX, y0, zi)); m.Flat("ceiling", "ply", down, 0.5, v3(-OX, y1, ZR), v3(OX, y1, ZR), v3(OX, y1, zi), v3(-OX, y1, zi)); m.Flat("wallF", "ply", aft, 0.6, v3(-OX, y0, zi), v3(OX, y0, zi), v3(OX, y1, zi), v3(-OX, y1, zi));
        var r = new Pc("inside"); r.Flat("wall", "ply", side * -1, 0.7, v3(OX, y0, ZR), v3(OX, y0, zi), v3(OX, y1, zi), v3(OX, y1, ZR)); m.Put(r); m.Put(r.Other("insideL"));
        // three painted cartons; all the others show the same pictures
        const double cw = 0.440, ch = 0.300, cd = 0.340; var kind = new List<Pc>(); for (int k = 0; k < 3; k++) { var c = new Pc("c" + k); c.Box("carton" + k, "carton", v3(0, ch / 2, 0), v3(cw, ch, cd), none, "fd", 0.9); kind.Add(c); m.Put(c, Place(Spots[k])); }
        for (int i = 3; i < Spots.Length; i++) { var c = new Pc("c"); c.Box("carton" + i % 3, "carton", v3(0, ch / 2, 0), v3(cw, ch, cd), none, "fd", 0.9); for (int j = 0; j < c.S.Count; j++) c.S[j].Of = kind[i % 3].S[j].Src; m.Put(c, Place(Spots[i])); }
        // one that stands open near the doors: its walls, its flaps, and the tins in it
        {
            Func<V3, V3> f = Place(Open); var c = new Pc("o"); double a = cw / 2, d = cd / 2, h = 0.190; c.Flat("openB", "carton", aft, 0.9, v3(-a, 0, -d), v3(a, 0, -d), v3(a, h, -d), v3(-a, h, -d)); c.Flat("openF", "carton", aft, 0.6, v3(-a, 0, d), v3(a, 0, d), v3(a, h, d), v3(-a, h, d)); foreach (int s in new[] { -1, 1 }) c.Flat("openS", "carton", side * s, 0.7, v3(a * s, 0, -d), v3(a * s, 0, d), v3(a * s, h, d), v3(a * s, h, -d));
            c.Flat("flapB", "carton", v3(0, 0.6, -1), 0.9, v3(-a, h, -d), v3(a, h, -d), v3(a - 0.015, h - 0.110, -d - 0.085), v3(-a + 0.015, h - 0.110, -d - 0.085)); foreach (int s in new[] { -1, 1 }) c.Flat("flapS", "carton", v3(s, 0.5, 0), 0.7, v3(a * s, h, -d), v3(a * s, h, d), v3((a + 0.090) * s, h - 0.060, d - 0.02), v3((a + 0.090) * s, h - 0.060, -d + 0.02)); c.Flat("openIn", "carton", up, 0.5, v3(-a, 0.130, -d), v3(a, 0.130, -d), v3(a, 0.130, d), v3(-a, 0.130, d)); m.Put(c, f);
        }
        Low["inside"] = m;
        // labels on the cartons (each a whole picture) and the tins: drawn with the game's own picture of the tin
        var lb = new Pc("skinlabels"); for (int i = 0; i < Spots.Length; i++) lb.Put(Sign("label", 0.250, 0.170, v3(0, 0.150, -cd / 2 - 0.0015), aft), Place(Spots[i])); Low["skinlabels"] = lb;
        var tn = new Pc("skintins"); Func<V3, V3> g = Place(Open); for (int i = 0; i < 4; i++) for (int j = 0; j < 5; j++) if (!(i == 3 && j < 2) && !(i == 2 && j == 0)) tn.Put(Tin(v3(-0.162 + i * 0.108, 0.150, -0.126 + j * 0.063), 0), g); foreach (var t in Lying) tn.Put(Tin(v3(t.x, OY0 + t.y, t.z), t.x * 700)); Low["skintins"] = tn;
    }
    // where the cartons stand: x, y over the floor, z, turned by
    static readonly double[][] Spots = { new[] { -0.460, 0, 0.330, 2 }, new[] { 0.010, 0.300, 0.900, -2 }, new[] { 0.458, 0.300, 0.500, 3 }, new[] { -0.465, 0, 0.900, 0 }, new[] { -0.462, 0.300, 0.905, 1 }, new[] { -0.458, 0.600, 0.900, -2 }, new[] { 0.005, 0, 0.895, 1 }, new[] { 0.462, 0, 0.900, 0 }, new[] { 0.460, 0.300, 0.900, -1 }, new[] { 0.455, 0.600, 0.905, 4 }, new[] { 0.460, 0, 0.500, -1 }, new[] { -0.440, 0.300, 0.360, -9 }, new[] { 0.020, 0, 0.480, 5 } };
    static readonly double[] Open = { 0.300, 0, -0.700, -14 };
    static readonly V3[] Lying = { v3(-0.120, 0.0125, -0.660), v3(-0.205, 0.0125, -0.840), v3(-0.150, 0.0375, -0.672), v3(0.030, 0.0125, -0.980) };
    static Func<V3, V3> Place(double[] s) { double a = s[3] * PI / 180, c = Cos(a), n = Sin(a); return p => v3(s[0] + p.x * c + p.z * n, OY0 + s[1] + p.y, s[2] - p.x * n + p.z * c); }
    static Pc Sign(string name, double w, double h, V3 c, V3 to) { var p = new Pc(name); V3 u = to.z < 0 ? side : to.z > 0 ? side * -1 : fore * Sign1(to.x), v = up; p.Flat(name, "plate", to, 0.3, c - u * (w / 2) - v * (h / 2), c + u * (w / 2) - v * (h / 2), c + u * (w / 2) + v * (h / 2), c - u * (w / 2) + v * (h / 2)); return p; }
    static double Sign1(double x) { return x < 0 ? -1 : 1; }
    static Pc Tin(V3 c, double deg) { var p = new Pc("tin"); p.Box("tin", "grey", none, v3(0.104, 0.025, 0.060), none, "d", 0.3, 0.97); double a = deg * PI / 180, s = Sin(a), k = Cos(a); var r = new Pc("tin"); r.Put(p, v => v3(c.x + v.x * k + v.z * s, c.y + v.y, c.z - v.x * s + v.z * k)); return r; }

    // ------------------------------------------------------------------ the leg it stands on when no car pulls it
    static void Leg()
    {
        var m = new Pc("leg"); Bar(m, "shaft", "grey", 0.021, 6, 0.6, 0, 0.018, LegZ, 0, 0.520, LegZ); m.Box("foot", "dark", v3(0, 0.010, LegZ), v3(0.170, 0.020, 0.170), none, "", 0.8, 0.75); Low["leg"] = m;
    }

    /// <summary>What a car wears behind while it pulls: a bar that comes from under its bumper, with the ball on it. Round the middle of the ball.</summary>
    static void Hitch()
    {
        var m = new Pc("hitch"); m.Box("hitchBar", "dark", v3(0, -0.092, 0.150), v3(0.052, 0.044, 0.360), none, "", 0.8); Bar(m, "shank", "grey", 0.013, 6, 0.6, 0, -0.072, 0, 0, -0.020, 0); m.Spin("ball", "grey", none, up, 8, false, 1.0, -0.027, 0.012, -0.014, 0.026, 0.004, 0.029, 0.020, 0.021, 0.029, 0.0001); Low["hitch"] = m;
    }

    static void Wheel()
    {
        // round its own middle; +x is the outer side
        var w = new Pc("wheel") { Soft = 45 }; w.Spin("wheel", "wheel", none, side, 16, true, 1.8, 0.080, WheelR, 0.092, 0.282, 0.084, 0.200, 0.060, 0.182, 0.040, 0.160, 0.052, 0.110, 0.074, 0.070, 0.082, 0.062, 0.088, 0.0001); w.Spin("tread", "tread", none, side, 16, false, 0.9, -0.080, WheelR, 0.080, WheelR); w.Spin("wheelIn", "wheelin", none, side * -1, 16, true, 0.6, 0.080, WheelR, 0.092, 0.250, 0.030, 0.186, 0.030, 0.0001); Low["wheel"] = w;
    }

    // ------------------------------------------------------------------ snow
    static void Loosen()
    {
        double z0 = ZR + 0.010, z1 = ZF - 0.010; Loose["snow_roof"] = Cad.SnowOn(p => v3(p.x, RoofY(p.x), p.y), -1, (u, v) => { double z = z0 + (z1 - z0) * v, x = 0.772 - Max(0, z - (ZF - CH)) * 0.95; return q((u * 2 - 1) * x, z); }, 1.52, 2.66, 9, 14, 0.070, 5);
        Mesh3 sh = null; Action<Mesh3> more = a => { if (sh == null) { sh = a; return; } int b = sh.P.Count; for (int i = 0; i < a.P.Count; i++) { sh.Add(a.P[i], a.N[i]); sh.U[b + i] = a.U[i]; } for (int t = 0; t + 2 < a.T.Count; t += 3) sh.Tri(b + a.T[t], b + a.T[t + 1], b + a.T[t + 2], Mat.White); };
        foreach (int s in new[] { -1, 1 }) more(Cad.SnowOn(p => v3(p.x, 0.777, p.y), -1, (u, v) => q(s * (0.790 + 0.225 * u), WheelAt.z - 0.225 + 0.450 * v), 0.225, 0.45, 4, 6, 0.030, 7 + s)); more(Cad.SnowOn(p => v3(p.x, 0.518, p.y), -1, (u, v) => q((u * 2 - 1) * 0.118, 1.745 + 0.270 * v), 0.23, 0.27, 5, 5, 0.026, 13)); Loose["snow_hood"] = sh; foreach (var l in Loose) l.Value.Orient();
    }
}