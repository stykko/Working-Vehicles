using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>
/// The Cadwell in the manner of the game's own cars: large flat faces, everything small is painted. It shares the measured curves,
/// the hinges, the seats and the dashboard's planes with the detailed one, so the game treats both alike.
/// </summary>
static partial class Cad
{
    public static readonly Dictionary<string, Pc> Low = new Dictionary<string, Pc>();
    const double Ms = Crease + Arc * 0.55;      // the bend of the side over the crease
    static V3 v3(double x, double y, double z) { return new V3(x, y, z); }
    static V2 At(double z, double y) { return SideAt(z, y); }
    static List<V2> Ln(params V2[] p) { return new List<V2>(p); }
    static V3 Sl(double z, double y) { return Sail(new V2(z, y)); }

    // stations shared by the sheets that meet there
    static readonly double[] zF = { 0.581, 1.03, 1.47, 1.90, 2.20, 2.515 }, zR = { -0.7645, -0.84, -0.92, -1.04, -1.45, -1.70, -2.0, -2.44, -2.797 }, uW = { 0, 0.35, 0.70, 1.0 };
    static readonly V2[] arF = { new V2(1.941, 0.285), new V2(1.930, 0.44), new V2(1.8995, Crease), At(1.815, 0.635), At(1.68, 0.671), At(1.47, 0.673), At(1.29, 0.652), new V2(1.176, Crease), new V2(1.113, 0.405), new V2(1.030, 0.212) };
    static readonly V2[] arR = { new V2(-1.071, 0.212), new V2(-1.079, 0.35), new V2(-1.108, Crease), At(-1.20, 0.638), At(-1.36, 0.671), At(-1.60, 0.671), At(-1.755, 0.635), new V2(-1.857, Crease), new V2(-1.930, 0.42), new V2(-2.000, 0.293) };
    static readonly V2[] hEdgeF = { new V2(0.579, 0.212), new V2(0.579, 0.40), new V2(0.579, Crease), new V2(0.579, Ms), new V2(0.581, Top) };                                  // rear edge of the front fender
    static readonly V2[] dEdgeF = { new V2(0.573, 0.212), new V2(0.573, 0.40), new V2(0.573, Crease), new V2(0.573, Ms), new V2(0.573, Top) };                                  // front and rear edge of the door
    static readonly V2[] dEdgeR = { new V2(-0.7455, 0.212), new V2(-0.755, 0.40), new V2(-0.7615, Crease), new V2(-0.7505, Ms), new V2(-0.7065, Top) };
    static readonly V2[] qEdge = { new V2(-0.7505, 0.212), new V2(-0.760, 0.40), new V2(-0.7665, Crease), new V2(-0.7665, Ms), new V2(-0.7645, Top) };                            // front edge of the rear quarter

    /// <summary>Both halves of something drawn for the right half: f(u) for u from 0 (middle) to 1.</summary>
    static List<V3[]> Wide(double[] us, Func<double, V3[]> f) { var o = new List<V3[]>(); for (int i = us.Length - 1; i > 0; i--) o.Add(Array.ConvertAll(f(us[i]), p => v3(-p.x, p.y, p.z))); foreach (double u in us) o.Add(f(u)); return o; }
    /// <summary>A whole outline from its right half (from the middle of one end to the middle of the other).</summary>
    static List<V2> Both2(List<V2> half) { var o = new List<V2>(half); for (int i = half.Count - 2; i > 0; i--) o.Add(new V2(-half[i].x, half[i].y)); return o; }
    static List<V2> Neg(List<V2> l) { return l.ConvertAll(p => new V2(-p.x, p.y)); }
    static V3[] Sides(IEnumerable<V2> l) { var o = new List<V3>(); foreach (V2 p in l) o.Add(Side(p)); return o.ToArray(); }
    static V3[] Loop(V3[] a, V3[] b) { var o = new List<V3>(a); for (int i = b.Length - 1; i >= 0; i--) o.Add(b[i]); return o.ToArray(); }

    public static void BuildLow()
    {
        Low.Clear(); var r = new Pc("right"); var m = new Pc("middle"); LowSides(r); LowCabin(r, m); LowFront(r, m); LowRear(r, m); LowBay(r, m);
        var b = new Pc("body"); b.Put(r); b.Put(r.Other("left")); b.Put(m); Low["body"] = b;
        LowDoor(); LowLids(); LowInside(); LowSteering(); LowWheel(); LowGlass(); LowLoose();
    }

    // ------------------------------------------------------------------ sides
    static void LowSides(Pc r)
    {
        // front fender
        var o = new List<V2>(hEdgeF); for (int i = 1; i < zF.Length; i++) o.Add(new V2(zF[i], Top)); o.AddRange(new[] { At(2.498, 0.787), At(2.441, 0.770), new V2(2.440, Crease), new V2(2.435, 0.322), new V2(2.05, 0.293) }); o.AddRange(arF); o.Add(new V2(0.97, 0.212));
        r.Face("fenderF", "paint", o, new List<List<V2>> { Ln(new V2(0.579, Crease), new V2(1.055, Crease), new V2(1.176, Crease)), Ln(new V2(1.8995, Crease), new V2(2.02, Crease), new V2(2.440, Crease)),
            Ln(new V2(0.579, Ms), new V2(1.03, Ms), new V2(1.47, Ms), new V2(1.90, Ms), new V2(2.20, Ms), At(2.441, 0.770)), Ln(new V2(0.579, 0.40), new V2(1.00, 0.40)),
            Ln(new V2(0.97, 0.212), new V2(1.00, 0.40), new V2(1.055, Crease), At(1.11, 0.70), new V2(1.03, Ms)), Ln(new V2(2.05, 0.293), new V2(2.02, Crease), At(1.955, 0.70), new V2(1.90, Ms)) }, Side, v3(1, 0.1, 0));
        // rear quarter
        o = new List<V2>(qEdge); for (int i = 1; i < zR.Length; i++) o.Add(new V2(zR[i], Top)); o.AddRange(new[] { At(-2.793, 0.848), At(-2.877, 0.739), At(-2.961, 0.630), new V2(-2.966, Crease), new V2(-2.90, 0.465), new V2(-2.742, 0.372), new V2(-2.425, 0.330), new V2(-2.12, 0.302) }); for (int i = arR.Length - 1; i >= 0; i--) o.Add(arR[i]); o.Add(new V2(-0.985, 0.212));
        r.Face("quarter", "paint", o, new List<List<V2>> { Ln(new V2(-0.7665, Crease), new V2(-0.985, Crease), new V2(-1.108, Crease)), Ln(new V2(-1.857, Crease), new V2(-1.985, Crease), new V2(-2.44, Crease), new V2(-2.966, Crease)),
            Ln(new V2(-0.7665, Ms), new V2(-0.92, Ms), new V2(-1.04, Ms), new V2(-1.45, Ms), new V2(-2.0, Ms), new V2(-2.44, Ms), new V2(-2.70, Ms), At(-2.877, 0.739)), Ln(new V2(-0.985, 0.212), new V2(-0.985, Crease), At(-1.05, 0.70), new V2(-1.04, Ms)), Ln(new V2(-2.12, 0.302), new V2(-1.985, Crease), At(-1.92, 0.70), new V2(-2.0, Ms)) }, Side, v3(1, 0.1, 0));
        // tops of both
        var S = new List<V3[]>(); foreach (double z in zF) S.Add(z < 2.4 ? new[] { FendTop(new V2(z, 0)), FendTop(new V2(z, 0.05)), FendTop(new V2(z, 0.097)) } : new[] { FendTop(new V2(2.515, 0)), FendTop(new V2(2.47, 0.05)), FendTop(new V2(2.425, 0.097)) }); r.Net("fendTop", "paint", S, v3(0, 1, 0));
        S = new List<V3[]>(); foreach (double z in zR) S.Add(z > -2.7 ? new[] { HipTop(new V2(z, 0)), HipTop(new V2(z, 0.05)), HipTop(new V2(z, 0.1)) } : new[] { HipTop(new V2(-2.797, 0)), HipTop(new V2(-2.76, 0.05)), HipTop(new V2(-2.722, 0.1)) }); r.Net("hipTop", "paint", S, v3(0, 1, 0));
        // wheel houses
        foreach (var a in new[] { arF, arR })
        {
            double xi = a == arF ? WallX : 0.695, c = a == arF ? 1.5 : -1.5; S = new List<V3[]>(); var low = new List<V3>(); foreach (V2 p in a) { V3 q = Side(p); V3 i = v3(xi, Max(q.y, 0.2) + 0.03, q.z); S.Add(new[] { q, i }); low.Add(i); }
            r.Net("house", "under", S, q => v3(0, 0.3 - q.y, c - q.z), 0.8); low.Add(v3(xi, 0.2, a[a.Length - 1].x)); low.Add(v3(xi, 0.2, a[0].x)); r.Flat("houseIn", "under", v3(1, 0, 0), 0.7, low.ToArray());
        }
        // what closes the body below: under the sill, and beside the floor before and behind the wheels
        Action<string, V2[], double, double> low2 = (n, p, x, y) => { var l = new List<V3[]>(); foreach (V2 q in p) { V3 e = Side(q); l.Add(new[] { e, v3(x, Max(y, e.y - 0.03), e.z) }); } r.Net(n, "under", l, v3(0, -1, 0), 0.6); };
        low2("sillLow", new[] { new V2(1.030, 0.212), new V2(0.579, 0.212), new V2(-0.7505, 0.212), new V2(-1.071, 0.212) }, 0.80, 0.212); low2("lowF", new[] { new V2(2.435, 0.322), new V2(2.05, 0.293), new V2(1.941, 0.285) }, 0.675, 0.282); low2("lowR", new[] { new V2(-2.000, 0.293), new V2(-2.12, 0.302), new V2(-2.425, 0.330), new V2(-2.742, 0.372), new V2(-2.90, 0.465) }, 0.69, 0.33);
        // jambs of the door: they are seen when it is open
        r.Flat("jambF", "jamb", v3(0, 0, -1), 0.7, Loop(Sides(hEdgeF), new[] { v3(0.842, 0.235, 0.545), v3(0.81, 0.45, 0.545), v3(0.795, 0.70, 0.545), v3(0.815, 0.93, 0.545) }));
        { var l = new List<V3>(Sides(qEdge)); l.Add(HipTop(new V2(-0.7645, 0.05))); l.Add(HipTop(new V2(-0.7645, 0.1))); r.Flat("jambR", "jamb", v3(0, 0, 1), 0.7, Loop(l.ToArray(), new[] { v3(0.842, 0.235, -0.735), v3(0.80, 0.45, -0.735), v3(0.785, 0.70, -0.735), v3(0.80, 0.925, -0.735) })); }
        r.Net("sill", "jamb", new List<V3[]> { new[] { v3(0.745, 0.258, 0.552), v3(0.755, 0.278, 0.552), v3(0.846, 0.274, 0.552), v3(0.862, 0.232, 0.552), v3(0.862, 0.210, 0.552) }, new[] { v3(0.745, 0.258, -0.742), v3(0.755, 0.278, -0.742), v3(0.846, 0.274, -0.742), v3(0.862, 0.232, -0.742), v3(0.862, 0.210, -0.742) } }, v3(0.5, 1, 0), 0.7);
    }

    static V3[] PillarBottom() { var o = new List<V3>(); foreach (double z in zR) o.Add(HipTop(new V2(z, 0.1))); return o.ToArray(); }

    // ------------------------------------------------------------------ cabin
    static readonly double[] rx = { 0, 0.21, 0.40, 0.555 }, rz = { -1.402, -1.382, -1.322, -1.235 };      // rear edge of the roof
    static double Of(double[] a, double u) { for (int i = 0; i < uW.Length; i++) if (Abs(uW[i] - u) < 1e-9) return a[i]; throw new Exception("station " + u); }
    static V3[] RoofRow(double u) { Func<double, V3> at = z => Roof(new V2(u * (RoofEdgeX(z) - 0.045), z)); return new[] { Shield(u, 1), at(-0.40), at(-0.84), at(-1.15), Roof(new V2(Of(rx, u), Of(rz, u))) }; }
    static V3 W(double t) { return Sl(0.492 - 0.406 * t, 0.932 + 0.354 * t); }      // front edge of the side window

    static void LowCabin(Pc r, Pc m)
    {
        m.Net("roof", "roof", Wide(uW, RoofRow), v3(0, 1, 0)).Way(90);
        V3[] e = RoofRow(1); r.Net("bevel", "roof", new List<V3[]> { new[] { e[0], W(1) }, new[] { e[1], Sl(-0.40, 1.288) }, new[] { e[2], Sl(-0.838, 1.268) }, new[] { e[3], Sl(-1.15, Yb(-1.15)) }, new[] { e[4], Sl(-1.332, 1.247) } }, v3(1, 0.7, 0));
        r.Face("pillar", "roof", Ln(new V2(-0.858, 0.934), new V2(-0.849, 1.10), new V2(-0.838, 1.268), new V2(-1.15, Yb(-1.15)), new V2(-1.332, 1.247), new V2(-1.50, 1.139), new V2(-1.659, 1.030), new V2(-1.70, 0.947), new V2(-1.45, 0.947), new V2(-1.04, 0.951), new V2(-0.92, 0.931)), new List<List<V2>> { Ln(new V2(-0.849, 1.10), new V2(-1.15, 1.09), new V2(-1.50, 1.139)) }, Sail, v3(1, 0.4, 0)).Snap(0.03, PillarBottom());
        // around the rear glass, and from it down to the lid of the trunk
        V3[] a = { v3(0, 0.990, -1.885), v3(0.27, 0.9945, -1.853), v3(0.54, 1.004, -1.772), Sl(-1.659, 1.030) }, b = { Deck(new V2(0, -1.91)), Deck(new V2(0.28, -1.881)), Deck(new V2(0.56, -1.805)), HipTop(new V2(-1.70, 0.1)) }, c = { Deck(new V2(0, -2.076)), Deck(new V2(0.29, -1.985)), Deck(new V2(0.58, -1.895)), Deck(new V2(0.817, -1.737)) };
        r.Net("backFrame", "roof", new List<V3[]> { new[] { RoofRow(0)[4], Back(0, 1) }, new[] { RoofRow(0.35)[4], Back(0.35, 1) }, new[] { RoofRow(0.70)[4], Back(0.70, 1) }, new[] { e[4], Back(0.93, 1) }, new[] { Sl(-1.332, 1.247), Back(1, 1) }, new[] { Sl(-1.50, 1.139), Back(1, 0.5) }, new[] { a[3], Back(1, 0) }, new[] { a[2], Back(0.70, 0) }, new[] { a[1], Back(0.35, 0) }, new[] { a[0], Back(0, 0) } }, v3(0, 0.7, -0.7));
        m.Net("deckFixed", "paint", Wide(uW, u => new[] { a[Array.IndexOf(uW, u)], b[Array.IndexOf(uW, u)], c[Array.IndexOf(uW, u)] }), v3(0, 1, -0.2));
        // pillars of the windshield, and the corner between it, the hood and the door
        { var S = new List<V3[]>(); foreach (double t in new[] { 0.0, 0.5, 1.0 }) { V3 g = Shield(1, t), w = W(t); S.Add(new[] { g, (g + w) * 0.5 + v3(0.012, 0.007, 0.012), w }); } r.Net("pillarF", "trim", S, v3(1, 0.4, 0.6)); }
        r.Flat("corner", "paint", v3(0.3, 0.6, 1), FendTop(new V2(0.581, 0)), FendTop(new V2(0.581, 0.05)), FendTop(new V2(0.581, 0.097)), Shield(1, 0), W(0)); r.Flat("cornerIn", "dark", v3(-0.5, 1, 0.2), FendTop(new V2(0.581, 0.097)), Shield(1, 0), v3(0.70, 0.90, 0.60), v3(0.70, 0.86, 0.72), v3(0.84, 0.845, 0.72));
        // cowl under the windshield
        double[] cx = { 0, 0.30, 0.60, 0.845 }, cz = { 0.800, 0.778, 0.712, 0.655 }; m.Net("cowl", "dark", Wide(uW, u => { V3 g = Shield(u, 0); double x = Of(cx, u), z = Of(cz, u), y = HoodY(Min(0.82, x), z); return new[] { g + v3(0, 0.003, 0.003), v3(x, y - 0.030, z), v3(x, y - 0.075, z + 0.075) }; }), v3(0, 1, 0.4), 0.8);
        // mirrors
        r.Box("mirror", "grey", v3(0.975, 0.985, 0.435), v3(0.150, 0.100, 0.052), v3(0, 10, 0)); r.Rod("mirrorArm", "grey", 0.010, 4, 0.955, 0.945, 0.440, 0.893, 0.878, 0.560);
    }

    // ------------------------------------------------------------------ front
    static readonly double[] hx = { 0, 0.10, 0.24, 0.38, 0.47, 0.62, 0.768 };      // stations across the front of the hood
    static void LowFront(Pc r, Pc m)
    {
        const double zl = 2.386, yt = 0.7325; var S = new List<V3[]>(); foreach (double x in new[] { 0, 0.15, 0.30, 0.418 }) S.Add(new[] { GrAt(x, 0.740, 0.010), GrAt(x, 0.545, 0.010) }); r.Net("grille", "grille", S, v3(0, 0, 1), 1.3);
        r.Flat("post", "grey", v3(1, 0, 0), GrAt(0.418, 0.740, 0.010), GrAt(0.418, 0.545, 0.010), v3(0.418, 0.545, zl), v3(0.418, 0.740, zl)); r.Flat("lamps", "dark", v3(0, 0, 1), 1.3, v3(0.418, 0.545, zl), v3(0.8145, 0.545, zl), v3(0.8145, yt, zl), v3(0.418, yt, zl));
        Sh first = null; foreach (double cx in new[] { 0.5325, 0.6905 }) { Sh d = r.Spin("headlamp", "lamp", v3(cx, 0.634, zl), v3(0, 0, 1), 12, true, 2.0, 0, 0.0775, 0.016, 0.0745, 0.021, 0.0001); if (first == null) first = d; else d.Of = first; }
        // the tip of the fender with its lamp
        V3 l3 = Side(At(2.441, 0.770)); V3[] lt = { v3(0.8155, 0.780, 2.476), v3(0.850, 0.783, 2.526), v3(0.903, 0.785, 2.533), l3 }; r.Net("cornerLamp", "cornerlamp", new List<V3[]> { new[] { v3(0.8155, 0.560, 2.476), lt[0] }, new[] { v3(0.850, 0.560, 2.526), lt[1] }, new[] { v3(0.903, 0.560, 2.533), lt[2] }, new[] { v3(0.9365, 0.560, 2.441), l3 } }, v3(0.5, 0, 1), 1.5);
        r.Net("tip", "paint", new List<V3[]> { new[] { FendTop(new V2(2.425, 0.097)), lt[0] }, new[] { FendTop(new V2(2.47, 0.05)), lt[1] }, new[] { FendTop(new V2(2.515, 0)), lt[2] }, new[] { Side(At(2.498, 0.787)), (lt[2] + l3) * 0.5 }, new[] { l3 + v3(0, 0.002, 0), l3 } }, v3(0.3, 0.3, 1));
        r.Flat("lampSide", "paint", v3(-1, 0, 0), v3(0.8145, 0.545, zl), v3(0.8145, 0.545, 2.476), lt[0], v3(0.8145, yt, zl)); r.Flat("tipIn", "paint", v3(-1, 0, 0.6), FendTop(new V2(2.425, 0.097)), lt[0], v3(0.8145, yt, zl), v3(0.775, 0.70, zl));
        // bumper: one bar from the middle round the corner
        S = new List<V3[]>(); foreach (double x in new[] { 0, 0.12, 0.30, 0.55, 0.772 }) { double z = lipZ(x), zf = Min(z - 0.013, 2.541), zb = x < 0.40 ? GrAt(x, 0.545, 0.03).z : 2.375; S.Add(new[] { v3(x, 0.550, zb), v3(x, 0.562, z - 0.012), v3(x, 0.534, z), v3(x, 0.405, zf), v3(x, 0.325, zf - 0.030), v3(x, 0.318, zf - 0.17) }); }
        foreach (double[] q in new[] { new[] { 0.812, 2.520 }, new[] { 0.870, 2.545 }, new[] { 0.918, 2.512 }, new[] { 0.943, 2.430 } }) { var l = new List<V3>(); foreach (double[] k in new[] { new[] { 0.556, 0.45 }, new[] { 0.562, 0.985 }, new[] { 0.534, 1.0 }, new[] { 0.405, 0.88 }, new[] { 0.325, 0.66 }, new[] { 0.312, 0.10 } }) l.Add(v3(0.80 + (q[0] - 0.80) * (0.55 + 0.45 * k[1]), k[0], 2.385 + (q[1] - 2.385) * k[1])); S.Add(l.ToArray()); }
        r.Net("bumperF", "bumper", S, p => v3(p.x * 0.4, 0, 1), 1.2); r.Flat("apron", "under", v3(0, -1, 0.3), 0.6, v3(0, 0.320, 2.372), v3(0.78, 0.320, 2.372), v3(0.68, 0.300, 2.335), v3(0, 0.300, 2.335));
    }

    // ------------------------------------------------------------------ back
    static void LowRear(Pc r, Pc m)
    {
        V3 q0 = Side(At(-2.793, 0.848)), q1 = Side(At(-2.877, 0.739)), q2 = Side(At(-2.961, 0.630)), it = v3(0.864, 0.846, -2.792), ib = v3(0.856, 0.622, -2.930), im = (it + ib) * 0.5, w = v3(0.2, 0.35, -0.9).Unit, h0 = HipTop(new V2(-2.797, 0)), h1 = HipTop(new V2(-2.76, 0.05)), h2 = HipTop(new V2(-2.722, 0.1)), b1 = v3(0.797, 0.600, -2.862);
        r.Net("tail", "tail", new List<V3[]> { new[] { it, (it + q0) * 0.5 + w * 0.004, q0 }, new[] { im, (im + q1) * 0.5 + w * 0.014, q1 }, new[] { ib, (ib + q2) * 0.5 + w * 0.004, q2 } }, v3(0, 0.3, -1), 2.0);
        V3 bm = LidFace(new V2(0.785, 0.690)) + v3(0.007, 0, 0); r.Flat("fold", "paint", v3(0.2, 0.2, -1), h2, h1, it, im, ib, b1, bm); r.Flat("tailTop", "paint", v3(0, 0.3, -1), h1, h0, q0, it); r.Net("foldIn", "dark", new List<V3[]> { new[] { h2, h2 + v3(0, 0, 0.14) }, new[] { bm, bm + v3(0, 0, 0.14) }, new[] { b1, b1 + v3(0, 0, 0.14) } }, v3(-1, 0, 0), 0.6);
        { var l = new List<V3[]>(); foreach (V3 p in new[] { b1, ib, q2, Side(new V2(-2.966, Crease)) }) l.Add(new[] { p, p + v3(-0.004, -0.075, 0.006) }); r.Net("wedge", "dark", l, v3(0, 0, -1), 0.8); }
        // bumper
        var S = new List<V3[]>(); foreach (double x in new[] { 0, 0.20, 0.45, 0.735 }) { double z = rbZ(x); S.Add(new[] { v3(x, 0.600, z + 0.09), v3(x, 0.606, z + 0.016), v3(x, 0.584, z), v3(x, 0.549, z + 0.008), v3(x, 0.425, z + 0.030), v3(x, 0.408, z + 0.16) }); }
        S.Add(new[] { v3(0.812, 0.594, -2.818), v3(0.812, 0.599, -2.880), v3(0.812, 0.578, -2.908), v3(0.812, 0.546, -2.900), v3(0.810, 0.432, -2.880), v3(0.806, 0.420, -2.790) }); S.Add(new[] { v3(0.850, 0.585, -2.870), v3(0.854, 0.589, -2.932), v3(0.855, 0.571, -2.955), v3(0.855, 0.541, -2.950), v3(0.853, 0.450, -2.934), v3(0.842, 0.440, -2.850) });
        S.Add(new[] { v3(0.880, 0.576, -2.915), v3(0.893, 0.578, -2.966), v3(0.897, 0.562, -2.980), v3(0.897, 0.540, -2.977), v3(0.894, 0.472, -2.958), v3(0.875, 0.462, -2.89) }); { V3 e0 = Side(new V2(-2.90, 0.560)), e1 = Side(new V2(-2.90, 0.470)); S.Add(new[] { e0 + v3(-0.02, 0.012, 0.01), e0 + v3(0.002, 0.012, -0.020), e0 + v3(0.007, -0.002, -0.026), e0 + v3(0.007, -0.022, -0.022), e1 + v3(0.006, 0.002, -0.010), e1 + v3(-0.02, -0.008, 0.004) }); }
        r.Net("bumperR", "bumper", S, p => v3(p.x * 0.3, 0, -1), 1.2);
        // behind the plate: a hollow with the filler cap
        Func<double, double> zq = y => y < 0.47 ? -2.945 - (y - 0.398) / 0.072 * 0.012 : -2.957 - (y - 0.47) / 0.078 * 0.011; Func<double, double, V3> k = (x, y) => v3(x, y, zq(y)); const double zi = -2.872, X = 0.160, H = 0.088, y0 = 0.396, y1 = 0.418, y2 = 0.522, y3 = 0.549; V3 back = v3(0, 0, -1);
        r.Flat("holder1", "dark", back, k(0, y0), k(X, y0), k(X, y1), k(0, y1)); r.Flat("holder2", "dark", back, k(H, y1), k(X, y1), k(X, y2), k(H, y2)); r.Flat("holder3", "dark", back, k(0, y2), k(X, y2), k(X, y3), k(0, y3)); r.Flat("holderS", "dark", v3(1, 0, 0), k(X, y0), k(X, y3), v3(X, y3, -2.90), v3(X, y0, -2.88)); r.Flat("holderD", "dark", v3(0, -1, 0), k(0, y0), k(X, y0), v3(X, y0, -2.88), v3(0, y0, -2.88)); r.Flat("holderU", "dark", v3(0, 1, 0), k(0, y3), k(X, y3), v3(X, y3, -2.90), v3(0, y3, -2.90));
        r.Flat("hollow1", "dark", v3(-1, 0, 0), k(H, y1), k(H, y2), v3(H, y2, zi), v3(H, y1, zi)); r.Flat("hollow2", "dark", v3(0, -1, 0), k(0, y2), k(H, y2), v3(H, y2, zi), v3(0, y2, zi)); r.Flat("hollow3", "dark", v3(0, 1, 0), k(0, y1), k(H, y1), v3(H, y1, zi), v3(0, y1, zi)); r.Flat("hollow4", "dark", back, v3(0, y1, zi), v3(H, y1, zi), v3(H, y2, zi), v3(0, y2, zi)); m.Spin("cap", "cap", v3(0, 0.470, zi), back, 10, true, 2.0, 0, 0.047, 0.024, 0.044, 0.028, 0.0001);
        var f = new Pc("fuel"); f.Box("plateR", "plate", v3(0, 0.470, -2.9615), v3(0.305, 0.152, 0.004), v3(-8, 0, 0), "", 1.6); Low["fuel"] = f;
    }

    // ------------------------------------------------------------------ engine bay, floor
    static void LowBay(Pc r, Pc m)
    {
        var S = new List<V3[]>(); foreach (double z in new[] { WallF, 1.05, 1.50, 1.95, WallR }) { double e = hoodX(z), y = Min(HoodY(e - 0.01, z), CrestY(z)) - 0.014, top = Min(y - 0.035, z > 1.0 && z < 2.0 ? 0.800 : 0.785); S.Add(new[] { v3(e + 0.026, y, z), v3(e - 0.030, y - 0.022, z), v3(Min(e - 0.035, WallX + 0.045), top, z), v3(WallX - 0.008, top - 0.028, z), v3(WallX - 0.008, 0.235, z) }); } r.Net("bay", "bay", S, v3(-1, 0.3, 0), 0.8);
        m.Net("firewall", "bay", Wide(new[] { 0, 0.5, 1.0 }, u => { double x = 0.86 * u, y = HoodY(x, WallF) - 0.016; return new[] { v3(x, 0.215, WallF), v3(x, y - 0.05, WallF - 0.02), v3(x, y - 0.035, WallF + 0.045), v3(x, y, WallF + 0.050), v3(x, y, WallF - 0.045) }; }), v3(0, 0.2, 1), 0.8);
        S = new List<V3[]>(); foreach (double[] q in new[] { new[] { 0.0, 0 }, new[] { 0.15, 0 }, new[] { 0.30, 0 }, new[] { 0.418, 0 }, new[] { 0.4185, 1 }, new[] { 0.52, 1 }, new[] { 0.66, 1 }, new[] { 0.8145, 1 } }) { double x = q[0], y = HoodY(x, WallR) - (x < 0.30 ? 0.030 : 0.046); S.Add(new[] { v3(x, x > 0.7 ? 0.340 : 0.305, WallR), v3(x, y, WallR), q[1] == 0 ? GrAt(x, 0.740, 0.010) : v3(x, 0.7325, 2.386) }); } r.Net("support", "bay", S, v3(0, 0.4, -1), 0.8);
        r.Flat("bayFloor", "bay", v3(0, 1, 0), 0.5, v3(0, 0.243, WallR), v3(WallX, 0.243, WallR), v3(WallX, 0.243, WallF), v3(0, 0.243, WallF));
        V3 dn = v3(0, -1, 0); r.Flat("under1", "under", dn, 0.8, v3(0, 0.212, 1.02), v3(0.80, 0.212, 1.02), v3(0.80, 0.212, -1.06), v3(0, 0.212, -1.06)); r.Flat("under2", "under", dn, 0.8, v3(0, 0.300, 2.335), v3(0.68, 0.300, 2.335), v3(0.68, 0.24, 1.02), v3(0, 0.24, 1.02)); r.Flat("under3", "under", dn, 0.8, v3(0, 0.30, -1.06), v3(0.695, 0.30, -1.06), v3(0.695, 0.41, -2.82), v3(0, 0.41, -2.82));
        r.Flat("riseF", "under", v3(0, 0, 1), 0.5, v3(0, 0.212, 1.02), v3(0.80, 0.212, 1.02), v3(0.68, 0.24, 1.02), v3(0, 0.24, 1.02)); r.Flat("riseR", "under", v3(0, 0, -1), 0.5, v3(0, 0.212, -1.06), v3(0.80, 0.212, -1.06), v3(0.695, 0.30, -1.06), v3(0, 0.30, -1.06));
    }

    // ------------------------------------------------------------------ doors
    static void LowDoor()
    {
        var d = new Pc("doorR"); var o = new List<V2>(dEdgeF); o.Add(new V2(0.0, Top)); for (int i = dEdgeR.Length - 1; i >= 0; i--) o.Add(dEdgeR[i]); o.Add(new V2(0.0, 0.212));
        d.Face("door", "paint", o, new List<List<V2>> { Ln(dEdgeF[1], new V2(0, 0.40), dEdgeR[1]), Ln(dEdgeF[2], new V2(0, Crease), dEdgeR[2]), Ln(dEdgeF[3], new V2(0, Ms), dEdgeR[3]) }, Side, v3(1, 0.1, 0));
        // inner side: a flat card with an armrest
        double[] ys = { 0.250, 0.310, 0.600, 0.720, 0.905, 0.933 }, xs = { 0.840, 0.806, 0.783, 0.778, 0.776, 0.806 }, ze = { -0.720, -0.724, -0.730, -0.729, -0.708, -0.688 }; var S = new List<V3[]>(); foreach (double t in new[] { 0, 0.35, 0.72, 1.0 }) { var l = new V3[6]; for (int j = 0; j < 6; j++) l[j] = v3(xs[j], ys[j], 0.505 + (ze[j] - 0.505) * t); S.Add(l); } d.Net("card", "card", S, v3(-1, 0, 0));
        d.Box("armrest", "vinyl", v3(0.744, 0.657, -0.27), v3(0.092, 0.110, 0.78), v3(0, 0, 0), "r", 1, 0.96); d.Box("pull", "grey", v3(0.767, 0.800, -0.15), v3(0.020, 0.024, 0.34), v3(0, 0, 0), "r"); d.Box("opener", "grey", v3(0.772, 0.770, 0.30), v3(0.016, 0.030, 0.090), v3(0, 0, 0), "r");
        // between both
        V3[] cf = S[0], cr = S[3]; d.Flat("edgeF", "jamb", v3(0, 0, 1), 0.7, Loop(Sides(dEdgeF), cf)); d.Flat("edgeR", "jamb", v3(0, 0, -1), 0.7, Loop(Sides(dEdgeR), cr)); d.Flat("edgeD", "jamb", v3(0, -1, 0), 0.6, Loop(new[] { Side(dEdgeF[0]), Side(new V2(0, 0.212)), Side(dEdgeR[0]) }, new[] { S[0][0], S[1][0], S[2][0], S[3][0] }));
        d.Flat("edgeU", "trim", v3(0, 1, 0), 1, Loop(new[] { Side(dEdgeF[4]), Side(new V2(0, Top)), Side(dEdgeR[4]) }, new[] { S[0][5], S[1][5], S[2][5], S[3][5] }));
        { V3 h = Side(At(-0.62, 0.840)); d.Box("handle", "grey", h + v3(0.010, 0, 0), v3(0.026, 0.024, 0.170), v3(0, 0, -12), "l", 1.3); }
        // the post between both side windows
        S = new List<V3[]>(); foreach (double t in new[] { 0.0, 0.5, 1.0 }) { double y = 0.930 + 0.346 * t, z = -0.706 - 0.021 * t, x = GlassX(y) + 0.003; S.Add(new[] { v3(x, y, z + 0.013), v3(x, y, z - 0.013) }); } d.Net("post", "trim", S, v3(1, 0.4, 0)); d.Net("postIn", "dark", S.ConvertAll(q => Array.ConvertAll(q, p => p - v3(0.008, 0, 0))), v3(-1, -0.4, 0));
        Low["doorR"] = d; Low["doorL"] = d.Other("doorL");
    }

    // ------------------------------------------------------------------ hood and lid of the trunk
    /// <summary>The lower side of a lid and the narrow face between both sides, all around.</summary>
    static void Lower(Pc p, string look, List<V2> top, List<V2> low, List<List<V2>> lines, Func<V2, V3> at, double thick, double turn)
    {
        Func<V2, V3> under = q => at(q) - Mesh3.Normal(at, q, -1) * thick; p.Face(p.Name + "In", look, low, lines, under, v3(0, -1, 0), 0.8).Way(turn); var S = new List<V3[]>(); for (int i = 0; i <= top.Count; i++) S.Add(new[] { at(top[i % top.Count]), under(low[i % top.Count]) });
        V3 c = v3(0, 0, 0); foreach (var s in S) c = c + s[0] * (1.0 / S.Count); p.Net(p.Name + "Rim", "dark", S, q => v3(q.x - c.x, 0, q.z - c.z), 0.6);
    }
    /// <summary>The creases of the hood, where a line is drawn.</summary>
    public static List<List<V2>> LidLines = new List<List<V2>>();
    static void LowLids()
    {
        var h = new Pc("hood"); var top = new List<V2>(); foreach (double x in hx) top.Add(new V2(x, HoodFront(x))); foreach (double z in new[] { 2.20, 1.90, 1.47, 1.03 }) top.Add(new V2(gX(z) - 0.0035, z)); double cr = gX(0.645) - 0.004; foreach (double[] a in new[] { new[] { cr, 0.645 }, new[] { 0.60, 0.705 }, new[] { 0.30, 0.768 }, new[] { 0.0, 0.790 } }) top.Add(new V2(a[0], a[1]));
        var e = Ln(new V2(0.38, HoodFront(0.38))); var f = Ln(new V2(0.47, HoodFront(0.47))); foreach (double z in new[] { 2.20, 1.90, 1.47 }) { e.Add(new V2(eX(z), z)); f.Add(new V2(vX(z), z)); } e.Add(new V2(eX(1.03), 1.03)); e.Add(new V2(cr, 0.645)); f.Add(new V2(gX(1.03) - 0.0035, 1.03));
        var mid = Ln(new V2(0, HoodFront(0)), new V2(0, 1.90), new V2(0, 1.47), new V2(0, 1.03), new V2(0, 0.790)); LidLines = new List<List<V2>> { e, f, mid }; h.Face("hood", "paint", Both2(top), new List<List<V2>> { e, f, Neg(e), Neg(f), mid }, Hood, v3(0, 1, 0)).Way(78);
        // nose: from the edge of the hood down to grille and lamps, and back under it
        h.Net("nose", "paint", Wide(hx, x => { double z = HoodFront(x), k = Sm(0.355, 0.44, x), zl = noseL(Min(x, 0.42)) * (1 - k) + brow(Max(x, 0.42)) * k, y3 = 0.742 * (1 - k) + 0.7325 * k; return new[] { v3(x, HoodY(x, z), z), v3(x, y3, zl), v3(x, y3 + 0.003, x > 0.42 ? 2.388 : zl - 0.045) }; }), v3(0, 0, 1));
        var low = new List<V2>(); foreach (V2 p in top) { double x = p.x, z = p.y; if (z > 2.3) { z -= 0.040; x = Min(x, 0.742); } else if (z > 1.0) x -= 0.022; else { z += 0.024; x = Min(x, 0.812); } low.Add(new V2(x, z)); } var e2 = new List<V2>(); var f2 = new List<V2>(); foreach (double z in new[] { 2.22, 1.90, 1.47, 1.03, 0.76 }) { e2.Add(new V2(eX(z), z)); f2.Add(new V2(Min(vX(z), gX(z) - 0.05), z)); }
        Lower(h, "hoodin", Both2(top), Both2(low), new List<List<V2>> { Ln(low[0], new V2(0, 1.90), new V2(0, 1.47), new V2(0, 1.03), low[low.Count - 1]), e2, f2, Neg(e2), Neg(f2) }, Hood, 0.032, 90); Low["hood"] = h;

        var t = new Pc("trunk"); top = new List<V2>(); foreach (double x in new[] { 0, 0.30, 0.60, 0.785 }) top.Add(new V2(x, CreaseZ(x))); foreach (double z in new[] { -2.44, -2.0 }) top.Add(new V2(lX(z) - 0.004, z)); foreach (double[] a in new[] { new[] { 0.814, -1.742 }, new[] { 0.58, -1.900 }, new[] { 0.29, -1.990 }, new[] { 0.0, -2.081 } }) top.Add(new V2(a[0], a[1]));
        t.Face("trunk", "paint", Both2(top), new List<List<V2>> { Ln(new V2(-lX(-2.44) + 0.004, -2.44), new V2(0, -2.44), new V2(lX(-2.44) - 0.004, -2.44)) }, Deck, v3(0, 1, 0)).Way(8);
        double[] fx = { 0, 0.30, 0.60, 0.785 }; t.Net("trunkFace", "trunkface", Wide(fx, x => { double z = CreaseZ(x); V3 q = LidFace(new V2(x, 0.690)), s = LidFace(new V2(x, LidLow(x))); return new[] { v3(x, DeckY(x, z), z), q, s, s + v3(0, 0.002, 0.030) }; }), v3(0, 0.3, -1), 1.2);
        t.Net("trunkFaceIn", "hoodin", Wide(fx, x => { double z = CreaseZ(x), xi = Min(x, 0.76); V3 q = LidFace(new V2(xi, 0.690)), s = LidFace(new V2(xi, LidLow(x))); return new[] { v3(xi, DeckY(x, z) - 0.024, z + 0.040), q + v3(0, 0, 0.032), s + v3(0, 0.002, 0.030) }; }), v3(0, 0, 1), 0.6);
        low = new List<V2>(); foreach (V2 p in top) { double x = p.x, z = p.y; if (z < -2.6) z += 0.040; else if (x > 0.7) x -= 0.022; else z -= 0.024; if (x > 0.76) x = 0.785; low.Add(new V2(x, z)); } Lower(t, "hoodin", Both2(top), Both2(low), null, Deck, 0.026, 0); Low["trunk"] = t;

        // the trunk itself: a bowl with a flat floor, and the spare wheel
        var b = Low["body"]; var bowl = new Pc("bowl"); double fl = 0.436; V2[] ring = { new V2(0, -2.076), new V2(0.29, -1.985), new V2(0.58, -1.895), new V2(0.817, -1.737), new V2(0.812, -2.0), new V2(0.804, -2.44), new V2(0.792, -2.70) }; var S = new List<V3[]>();
        for (int i = 0; i < ring.Length; i++) { V2 p = ring[i]; V3 q = Deck(p); bool front = i < 3; S.Add(new[] { q + v3(0, -0.001, 0), v3(front ? p.x : p.x - 0.03, q.y - 0.055, front ? p.y - 0.012 : i == 3 ? p.y - 0.03 : p.y), v3(front ? p.x * 0.9 : 0.660, 0.70, front ? -1.80 : i == 3 ? -1.80 : p.y), v3(front ? p.x * 0.9 : 0.655, fl, front ? -1.80 : i == 3 ? -1.80 : p.y) }); }
        S.Add(new[] { v3(0.797, 0.820, -2.80), v3(0.785, 0.79, -2.80), v3(0.780, 0.70, -2.80), v3(0.780, fl, -2.80) }); bowl.Net("bowl", "bowl", S, p => v3(0.2 - p.x, 0.0, -2.3 - p.z), 0.7);
        S = new List<V3[]>(); foreach (double x in new[] { 0, 0.30, 0.60, 0.79 }) { V3 q = LidFace(new V2(x, LidLow(x))); S.Add(new[] { v3(x, q.y - 0.004, q.z + 0.004), v3(x, q.y - 0.012, q.z + 0.060), v3(x, fl, q.z + 0.070) }); } bowl.Net("bowlBack", "bowl", S, v3(0, 0.2, 1), 0.7); bowl.Flat("bowlFloor", "bowl", v3(0, 1, 0), 0.6, v3(0, fl, -1.79), v3(0.66, fl, -1.79), v3(0.66, fl, -2.70), v3(0.79, fl, -2.87), v3(0, fl, -2.87));
        b.Put(bowl); b.Put(bowl.Other("bowlL")); V3 c = v3(0, 0.436, -2.40); b.Spin("spare", "rubber", c, v3(0, 1, 0), 12, false, 0.6, 0.0, 0.30, 0.03, 0.335, 0.14, 0.335, 0.18, 0.28); b.Spin("spareTop", "wheel", c, v3(0, 1, 0), 12, true, 0.6, 0.18, 0.28, 0.165, 0.205, 0.115, 0.185, 0.135, 0.07, 0.135, 0.0001);
    }

    // ------------------------------------------------------------------ inside
    static void LowInside()
    {
        var m = new Pc("inside"); var r = new Pc("insideR"); V3 up = v3(0, 1, 0), dn = v3(0, -1, 0);
        // floor, kick panels
        m.Net("floor", "carpet", new List<V3[]> { new[] { v3(-0.775, 0.258, -0.93), v3(0, 0.258, -0.93), v3(0.775, 0.258, -0.93) }, new[] { v3(-0.775, 0.258, 0.38), v3(0, 0.258, 0.38), v3(0.775, 0.258, 0.38) }, new[] { v3(-0.775, 0.39, 0.61), v3(0, 0.39, 0.61), v3(0.775, 0.39, 0.61) }, new[] { v3(-0.775, 0.80, 0.68), v3(0, 0.80, 0.68), v3(0.775, 0.80, 0.68) } }, up, 0.7);
        r.Net("kick", "vinyl", new List<V3[]> { new[] { v3(0.772, 0.25, 0.68), v3(0.772, 0.90, 0.68) }, new[] { v3(0.772, 0.25, 0.60), v3(0.772, 0.93, 0.60) }, new[] { v3(0.785, 0.25, 0.545), v3(0.785, 0.93, 0.545) }, new[] { v3(0.842, 0.235, 0.540), v3(0.815, 0.93, 0.540) } }, v3(-1, 0, 0), 0.7);
        r.Net("sillIn", "carpet", new List<V3[]> { new[] { v3(0.735, 0.258, 0.545), v3(0.752, 0.281, 0.545), v3(0.846, 0.277, 0.545) }, new[] { v3(0.735, 0.258, -0.735), v3(0.752, 0.281, -0.735), v3(0.846, 0.277, -0.735) } }, v3(-0.2, 1, 0), 0.6);
        // dashboard: k = 0 before the driver, 1 before the passenger; r = depth of the instruments' hollow
        Func<double, double> zg = x => wbZ(Min(0.82, Abs(x))) - 0.012, yg = x => wbY(Min(0.82, Abs(x))) - 0.012;
        Func<double, double, double, V3[]> sec = (x, k, d) => { Func<double, double, double, double, V3> q = (z0, y0, z1, y1) => v3(x, y0 + (y1 - y0) * k, z0 + (z1 - z0) * k); return new[] { v3(x, yg(x) - 0.006, zg(x)), q(0.500, 0.960, 0.575, 0.945), q(0.352, 0.940, 0.460, 0.895), q(0.342, 0.914, 0.447, 0.870), q(0.352 + 0.082 * d, 0.905, 0.456, 0.866), q(0.372 + 0.050 * d, 0.672, 0.452, 0.800), q(0.356, 0.662, 0.440, 0.792), q(0.372, 0.610, 0.452, 0.745), q(0.440, 0.560, 0.520, 0.600), q(0.60, 0.555, 0.62, 0.590) }; };
        var S = new List<V3[]>(); foreach (double[] a in new[] { new[] { -0.774, 0.0, 0.0 }, new[] { -0.722, 0, 0 }, new[] { -0.716, 0, 1 }, new[] { -0.36, 0, 1 }, new[] { 0.004, 0, 1 }, new[] { 0.012, 0, 0 }, new[] { 0.085, 0.55, 0 }, new[] { 0.175, 1, 0 }, new[] { 0.774, 1, 0 } }) S.Add(sec(a[0], a[1], a[2])); m.Net("dash", "dash", S, v3(0, 0.2, -1), 1.5);
        V3 ax = SteerAxis * -1, c0 = SteerAt + ax * 0.045, c1 = SteerAt + ax * 0.33; m.Rod("column", "dark", 0.040, 6, c0.x, c0.y, c0.z, c1.x, c1.y, c1.z); 
        // the gear lever, all of it behind the wheel (see OldsLow.cs)
        Func<double, double, double, V3> behind = (x, y, d) => SteerAt + v3(x, 0.9165 * y, 0.40 * y) + ax * d; V3 l0 = behind(0.032, -0.010, 0.085), l1 = behind(0.194, -0.086, 0.052);
        m.Rod("lever", "grey", 0.007, 4, l0.x, l0.y, l0.z, l1.x, l1.y, l1.z); m.Box("knob", "dark", behind(0.200, -0.089, 0.052), v3(0.036, 0.026, 0.026), v3(0, 0, -25));
        m.Box("brake", "rubber", v3(-0.335, 0.375, 0.545), v3(0.115, 0.055, 0.016), v3(32, 0, 0)); m.Box("brakeArm", "dark", v3(-0.335, 0.420, 0.585), v3(0.022, 0.10, 0.016), v3(38, 0, 0), "fb"); m.Box("gas", "rubber", v3(-0.185, 0.345, 0.555), v3(0.058, 0.150, 0.016), v3(52, 0, 0));
        m.Box("mirrorIn", "dark", v3(0, 1.232, 0.215), v3(0.235, 0.054, 0.022), v3(-6, 20, 0), "", 1.3); m.Rod("mirrorStem", "dark", 0.008, 4, 0, 1.240, 0.222, 0, 1.290, 0.225);
        LowSeats(m);
        // lining: every piece ends at the very corners of the outer sheets, so nothing shines through
        Func<double, V3> cf = u => Ceil(new V2(0.57 * u, 0.160 - 0.055 * u * u)); Func<double, V3> cb = u => Ceil(new V2(Of(new[] { 0, 0.21, 0.40, 0.565 }, u), Of(new[] { -1.350, -1.318, -1.245, -1.130 }, u))); m.Net("ceiling", "cloth", Wide(uW, u => new[] { cf(u), Ceil(new V2(0.605 * u, -0.40)), Ceil(new V2(0.60 * u, -0.84)), cb(u) }), dn, 0.6);
        V3 w1 = W(1), w2 = Sl(-0.40, 1.288), w3 = Sl(-0.838, 1.268), w4 = Sl(-0.849, 1.10), w5 = Sl(-0.858, 0.934), s1 = Shield(1, 1); Func<double, double, V3> pc = (y, z) => v3(GlassX(y) - 0.044, y, z); V3 pt = pc(1.222, -1.13);
        r.Net("rail", "cloth", new List<V3[]> { new[] { w1, cf(1) }, new[] { w2, Ceil(new V2(0.605, -0.40)) }, new[] { w3, Ceil(new V2(0.60, -0.84)) } }, v3(-1, -0.6, 0), 0.6);
        S = new List<V3[]>(); foreach (double t in new[] { 0.0, 0.5, 1.0 }) { V3 g = Shield(1, t), w = W(t); S.Add(new[] { g, (g + w) * 0.5 + v3(-0.034, -0.006, -0.026), w }); } r.Net("pillarA", "vinyl", S, v3(-1, 0, -0.6), 0.7); r.Flat("pillarA2", "vinyl", v3(-1, -1, -0.5), 0.6, s1, S[2][1], w1, cf(1));
        r.Net("pillarA3", "dark", new List<V3[]> { new[] { S[0][0], v3(0.772, 0.90, 0.68) }, new[] { S[0][1], v3(0.772, 0.93, 0.60) }, new[] { S[0][2], v3(0.815, 0.93, 0.540) } }, v3(-1, 0.3, 0), 0.5);
        S = new List<V3[]>(); foreach (double u in uW) S.Add(new[] { cf(u), Shield(u, 1) }); r.Net("header", "cloth", S, v3(0, -1, -0.5), 0.6);
        // beside and behind the rear seat
        S = new List<V3[]>(); foreach (double[] a in new[] { new[] { -0.735, 0.0 }, new[] { -0.80, 0.4 }, new[] { -0.92, 1 }, new[] { -1.50, 1 } }) { double z = a[0], k = a[1]; S.Add(new[] { v3(0.800 - 0.110 * k, 0.250, z), v3(0.785 - 0.095 * k, 0.600, z), v3(0.775 - 0.090 * k, 0.700, z), v3(0.780, 0.722, z), v3(0.785, 0.915, z), S.Count == 0 ? HipTop(new V2(-0.7645, 0.1)) : S.Count == 1 ? HipTop(new V2(-0.84, 0.1)) : S.Count == 2 ? w5 : v3(GlassX(0.932) - 0.016, 0.932, z) }); } r.Net("quarterIn", "vinyl", S, v3(-1, 0, 0), 0.8); V3 q3 = S[3][5], sh = v3(0.775, 0.948, -1.56); r.Flat("shelfEnd", "vinyl", v3(-0.4, 1, 0.4), 0.6, q3, sh, v3(0.775, 0.880, -1.50)); { var sl = new List<V3[]>(); foreach (double[] a in new[] { new[] { 0.250, 0.798 }, new[] { 0.310, 0.796 }, new[] { 0.600, 0.779 }, new[] { 0.720, 0.773 }, new[] { 0.905, 0.771 }, new[] { 0.934, 0.779 } }) sl.Add(new[] { v3(a[1], a[0], -0.700), v3(a[1] - 0.002, a[0], -0.746) }); r.Net("seal", "dark", sl, v3(-1, 0, 0), 0.5); }
        r.Flat("pillarC", "vinyl", v3(-1, 0, 0), 0.7, w3, w4, w5, q3, sh, Back(1, 0), Back(1, 0.5), Back(1, 1), pt); r.Flat("cove", "cloth", v3(-1, -1, 0.3), 0.6, w3, pt, cb(1), Ceil(new V2(0.60, -0.84))); r.Flat("cove2", "cloth", v3(-1, -1, 0.3), 0.6, pt, Back(1, 1), cb(1));
        r.Net("headerR", "cloth", new List<V3[]> { new[] { cb(0), Back(0, 1) }, new[] { cb(0.35), Back(0.35, 1) }, new[] { cb(0.70), Back(0.70, 1) }, new[] { cb(1), Back(0.93, 1) }, new[] { cb(1), Back(1, 1) } }, v3(0, -1, 0.4), 0.6);
        m.Net("shelf", "vinyl", Wide(uW, u => new[] { v3(0.775 * u, 0.880, -1.50), v3(0.775 * u, 0.948, -1.56), Back(u, 0) }), v3(0, 1, 0.3), 0.6); m.Flat("wall", "vinyl", v3(0, 0, 1), 0.4, v3(-0.80, 0.25, -1.495), v3(0.80, 0.25, -1.495), v3(0.80, 0.94, -1.495), v3(-0.80, 0.94, -1.495));        m.Put(r); m.Put(r.Other("insideL")); Low["inside"] = m;

        // lid of the glovebox, sun visors
        var gl = new Pc("glove"); Func<double, double, double, V3> at = (x, y, off) => v3(x, y, 0.452 + 0.068 * (0.745 - y) / 0.145 - 0.007 + off); V3[] fr = { at(0.235, 0.620, 0), at(0.640, 0.620, 0), at(0.640, 0.738, 0), at(0.235, 0.738, 0) }, bk = { at(0.235, 0.620, 0.012), at(0.640, 0.620, 0.012), at(0.640, 0.738, 0.012), at(0.235, 0.738, 0.012) };
        gl.Flat("glove", "vinyl", v3(0, 0, -1), 1.5, fr); gl.Flat("gloveIn", "dark", v3(0, 0, 1), 0.7, bk); { var l = new List<V3[]>(); for (int i = 0; i <= 4; i++) l.Add(new[] { fr[i % 4], bk[i % 4] }); gl.Net("gloveRim", "dark", l, p => v3(p.x - 0.4375, p.y - 0.679, 0), 0.7); } gl.Box("latch", "grey", at(0.4375, 0.712, -0.006), v3(0.036, 0.018, 0.012), v3(-25, 0, 0), "f"); Low["glove"] = gl;
        var vi = new Pc("visorR"); { V3 a = Ceil(new V2(0.125, 0.06)), b = Ceil(new V2(0.530, 0.06)), c = (a + b) * 0.5 + v3(0, -0.013, 0.007); vi.Box("visor", "cloth", c, v3(0.405, 0.013, 0.140), v3(-5.7, 0, Atan2(b.y - a.y, b.x - a.x) * 180 / PI)); } Low["visorR"] = vi; Low["visorL"] = vi.Other("visorL");
    }

    static void LowSeats(Pc m)
    {
        // a cushion: its section, drawn a little smaller at both ends
        Action<string, double[], double, double, double> pad = (name, zy, x0, x1, round) =>
        {
            int n = zy.Length / 2; double cz = 0, cy = 0; for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; } Func<double, double, V3[]> row = (x, k) => { var l = new V3[n]; for (int i = 0; i < n; i++) l[i] = v3(x, cy + (zy[i * 2 + 1] - cy) * (1 - (1 - k) * 0.8), cz + (zy[i * 2] - cz) * (1 - (1 - k) * 0.5)); return l; };
            var S = new List<V3[]> { row(x0, 0.80), row(x0 + round, 1), row(x1 - round, 1), row(x1, 0.80) }; m.Net(name, "seat", S, p => v3(0, p.y - cy, p.z - cz), 0.9).Way(90); m.Flat(name + "L", "seat", v3(-1, 0, 0), 0.7, S[0]); m.Flat(name + "R", "seat", v3(1, 0, 0), 0.7, S[3]);
        };
        pad("seatF", new[] { -0.335, 0.33, -0.335, 0.44, -0.300, 0.495, 0.02, 0.512, 0.20, 0.518, 0.285, 0.470, 0.275, 0.385, 0.235, 0.33 }, -0.705, 0.705, 0.055); foreach (double[] x in new[] { new[] { -0.700, -0.006 }, new[] { 0.006, 0.700 } }) pad("backF", new[] { -0.300, 0.42, -0.250, 0.475, -0.285, 0.640, -0.372, 0.885, -0.425, 0.948, -0.487, 0.915, -0.460, 0.640, -0.440, 0.42 }, x[0], x[1], 0.055);
        foreach (double c in new[] { -0.395, 0.395 }) { pad("headrest", new[] { -0.398, 0.925, -0.412, 1.030, -0.450, 1.075, -0.505, 1.050, -0.498, 0.905 }, c - 0.150, c + 0.150, 0.035); }
        m.Box("seatBase", "dark", v3(0, 0.297, -0.02), v3(1.26, 0.080, 0.50), v3(0, 0, 0), "ud", 0.6); pad("seatR", new[] { -1.39, 0.40, -1.395, 0.455, -1.06, 0.474, -0.905, 0.474, -0.868, 0.420, -0.900, 0.262 }, -0.690, 0.690, 0.05); pad("backR", new[] { -1.40, 0.40, -1.345, 0.455, -1.415, 0.740, -1.475, 0.900, -1.535, 0.942, -1.580, 0.925 }, -0.690, 0.690, 0.05);
    }

    static void LowSteering()
    {
        // drawn flat (x right, y up, z toward the driver) and then laid on its axis
        var w = new Pc("steering"); const int n = 14, q = 5; var S = new List<V3[]>(); for (int i = 0; i <= n; i++) { double a = 2 * PI * (i + 0.5) / n; var l = new V3[q + 1]; for (int j = 0; j <= q; j++) { double b = 2 * PI * j / q, k = 0.204 + 0.0135 * Cos(b); l[j] = v3(k * Cos(a), k * Sin(a), 0.0135 * Sin(b)); } S.Add(l); }
        w.Net("ring", "rubber", S, p => { double k = new V2(p.x, p.y).Len; V3 c = v3(p.x / k * 0.204, p.y / k * 0.204, 0); return p - c; }, 1.4);
        foreach (int s in new[] { -1, 1 }) { w.Flat("spoke", "dark", v3(0, 0, 1), 1.4, v3(0, 0.040, 0.016), v3(0.10 * s, 0.026, 0.008), v3(0.196 * s, 0.018, -0.002), v3(0.196 * s, -0.014, -0.002), v3(0.10 * s, -0.016, 0.008), v3(0, -0.034, 0.016)); w.Flat("spokeB", "dark", v3(0, 0, -1), 0.7, v3(0, 0.040, 0.004), v3(0.10 * s, 0.026, -0.006), v3(0.196 * s, 0.018, -0.010), v3(0.196 * s, -0.014, -0.010), v3(0.10 * s, -0.016, -0.006), v3(0, -0.034, 0.004)); }
        w.Flat("spokeD", "dark", v3(0, 0, 1), 1.4, v3(-0.044, -0.020, 0.0165), v3(-0.019, -0.10, 0.008), v3(-0.017, -0.196, -0.002), v3(0.017, -0.196, -0.002), v3(0.019, -0.10, 0.008), v3(0.044, -0.020, 0.0165)); w.Flat("spokeDB", "dark", v3(0, 0, -1), 0.7, v3(-0.044, -0.020, 0.003), v3(-0.019, -0.10, -0.006), v3(-0.017, -0.196, -0.010), v3(0.017, -0.196, -0.010), v3(0.019, -0.10, -0.006), v3(0.044, -0.020, 0.003));
        w.Spin("hub", "hub", v3(0, 0.002, 0.012), v3(0, 0, 1), 8, true, 1.6, 0, 0.056, 0.014, 0.046, 0.016, 0.0001); w.Spin("hubB", "dark", v3(0, 0, -0.002), v3(0, 0, -1), 6, true, 0.7, -0.01, 0.05, 0.05, 0.040);
        V3 f = SteerAxis, r0 = v3(-1, 0, 0), up = V3.Cross(f, r0).Unit; if (up.y < 0) up = up * -1; V3 rt = V3.Cross(up, f).Unit; bool flip = V3.Dot(V3.Cross(rt, up), f) < 0; var st = new Pc("steering"); st.Put(w, p => SteerAt + rt * p.x + up * p.y + f * p.z); if (flip) foreach (Sh s in st.S) s.Turned(); Low["steering"] = st;
    }

    static void LowWheel()
    {
        // around its own middle; +x is the outer side
        var w = new Pc("wheel") { Soft = 45 }; V3 c = v3(0, 0, 0); w.Spin("wheel", "wheel", c, v3(1, 0, 0), 16, true, 1.9, 0.086, 0.352, 0.107, 0.285, 0.098, 0.214, 0.082, 0.200, 0.116, 0.075, 0.122, 0.0001); w.Spin("tread", "tread", c, v3(1, 0, 0), 16, false, 0.9, -0.086, 0.352, 0.086, 0.352); w.Spin("wheelIn", "wheelin", c, v3(-1, 0, 0), 16, true, 0.7, 0.086, 0.352, 0.102, 0.260, 0.030, 0.190, 0.030, 0.0001); Low["wheel"] = w;
    }

    static void LowGlass()
    {
        Action<string, Func<double, double, V3>, V3> wide = (n, f, to) => { var p = new Pc(n) { Glass = true, Soft = 60 }; p.Net(n, "glass", Wide(uW, u => new[] { f(u, -0.012), f(u, 0.5), f(u, 1.012) }), to); Low[n] = p; };
        wide("glass_front", (u, v) => Shield(u * 1.006, v) + v3(0, -0.002, -0.002), v3(0, 0.4, 1)); wide("glass_rear", (u, v) => Back(u * 1.008, v) + v3(0, -0.002, 0.002), v3(0, 0.5, -1));
        Func<V2, V3> pane = p => Sail(p) - v3(0.004, 0, 0); var d = new Pc("glass_doorR") { Glass = true, Soft = 60 }; d.Face("glass_door", "glass", Ln(new V2(0.500, 0.924), new V2(0.295, 1.107), new V2(0.076, 1.296), new V2(-0.4, 1.297), new V2(-0.727, 1.281), new V2(-0.717, 1.104), new V2(-0.707, 0.924)), new List<List<V2>> { Ln(new V2(0.295, 1.107), new V2(-0.2, 1.107), new V2(-0.717, 1.104)) }, pane, v3(1, 0.4, 0));
        var q = new Pc("glass_quarterR") { Glass = true, Soft = 60 }; q.Face("glass_quarter", "glass", Ln(new V2(-0.727, 1.281), new V2(-0.849, 1.277), new V2(-0.859, 1.10), new V2(-0.868, 0.924), new V2(-0.707, 0.924), new V2(-0.717, 1.104)), new List<List<V2>> { Ln(new V2(-0.859, 1.10), new V2(-0.717, 1.104)) }, pane, v3(1, 0.4, 0));
        Low["glass_doorR"] = d; Low["glass_doorL"] = d.Other("glass_doorL"); Low["glass_quarterR"] = q; Low["glass_quarterL"] = q.Other("glass_quarterL");
    }

    /// <summary>Snow, lit lamps and the gauges' faces, with their own drawings.</summary>
    static void LowLoose()
    {
        Extras(); Mesh3 face = Loose["dashface"]; Loose.Clear(); Loose["dashface"] = face;
        Loose["snow_hood"] = SnowOn(Hood, -1, (u, v) => { double z = 0.72 + 1.66 * v, x = Min(0.80, hoodX(z) - 0.035); return new V2(-x + 2 * x * u, z); }, 1.6, 1.66, 7, 6, 0.055, 3);
        Func<double, double> lid = L(0, -2.105, 0.29, -2.015, 0.58, -1.925, 0.75, -1.80); Loose["snow_trunk"] = SnowOn(Deck, -1, (u, v) => { double x = (u * 2 - 1) * 0.745, z0 = -2.715, z1 = lid(Abs(x)); return new V2(x, z0 + (z1 - z0) * v); }, 1.49, 0.75, 7, 4, 0.060, 11);
        Loose["snow_roof"] = SnowOn(Roof, -1, (u, v) => { double k = u * 2 - 1, zf = 0.105, zb = -1.245, x0 = 0.60 * k, f = wtZ(Abs(x0)) - 0.045, r = btZ(Abs(x0) * 0.95) + 0.045, z = r + (f - r) * v, x = k * (RoofEdgeX(Max(zb, Min(zf, z))) - 0.055); return new V2(x, z); }, 1.2, 1.5, 6, 6, 0.065, 23);
        var gh = new Mesh3(); foreach (double cx in new[] { 0.5325, 0.6905 }) gh.Lathe(v3(cx, 0.634, 2.3885), v3(0, 0, 1), 12, Mat.Lamp, 0.0165, 0.0665, 0.0215, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); Sh tail = Low["body"]["tail"]; V3 w = v3(0.2, 0.35, -0.9).Unit; for (int t = 0; t < tail.Count; t++) { var id = new int[3]; for (int k = 0; k < 3; k++) id[k] = gt.Add(tail.P[tail.T[t * 3 + k]] + w * 0.003, tail.Cut(t)); gt.Tri(id[0], id[1], id[2], Mat.Red); } gt.Mirror(0, 0); Loose["glow_tail"] = gt; foreach (var l in Loose) l.Value.Orient();
    }
}
