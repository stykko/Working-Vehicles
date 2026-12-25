using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>What is only seen with something open: engine bay, underside of the hood, trunk.</summary>
static partial class Cad
{
    public const double WallF = 0.700, WallR = 2.335, WallX = 0.675;
    static double hoodX(double z) { return Min(0.875, CrestX(Max(0.66, Min(2.42, z))) - 0.030); }

    static void Hidden()
    {
        Mesh3 b = Piece["body"]; int nu = 1, nv = 1;
        // engine bay: from the gutter of the hood in over the wheel houses and down
        foreach (double s in new[] { -1.0, 1.0 })
        {
            var S = new List<V3[]>(); foreach (double z in new[] { WallF, 0.90, 1.10, 1.35, 1.60, 1.85, 2.05, 2.20, WallR }) { double e = hoodX(z), y = Min(HoodY(e - 0.01, z), CrestY(z)) - 0.014, top = Min(y - 0.035, z > 1.05 && z < 2.02 ? 0.800 : 0.785); S.Add(new[] { new V3((e + 0.026) * s, y, z), new V3((e - 0.030) * s, y - 0.022, z), new V3(Min(e - 0.035, WallX + 0.045) * s, top, z), new V3((WallX - 0.008) * s, top - 0.028, z), new V3((WallX - 0.008) * s, 0.235, z) }); } b.Loft(S, new[] { false, true, false, false, false }, nu, nv, -s, Mat.Under, false);
        }
        // wall to the cabin, wall behind the grille
        { var S = new List<V3[]>(); foreach (double x in new[] { -0.86, -0.6, -0.3, 0.0, 0.3, 0.6, 0.86 }) { double y = HoodY(Min(0.86, Abs(x)), WallF) - 0.016; S.Add(new[] { new V3(x, 0.215, WallF), new V3(x, 0.60, WallF - 0.02), new V3(x, y - 0.05, WallF - 0.02), new V3(x, y - 0.035, WallF + 0.045), new V3(x, y, WallF + 0.050), new V3(x, y, WallF - 0.045) }); } b.Loft(S, new[] { false, false, true, true, true, false }, nu, nv, 1, Mat.Under, false); }
        { var S = new List<V3[]>(); foreach (double x in new[] { -0.80, -0.5, -0.2, 0.0, 0.2, 0.5, 0.80 }) { double y = HoodY(Abs(x), WallR) - 0.022; S.Add(new[] { new V3(x, 0.235, WallR), new V3(x, y - 0.03, WallR), new V3(x, y, WallR - 0.012), new V3(x, y, WallR + 0.06) }); } b.Loft(S, new[] { false, true, true, false }, nu, nv, -1, Mat.Under, false); }

        // underside of the hood: a frame of ribs and a pad between them
        Func<V2, V3> under = p => { V3 q = Hood(p), n = Mesh3.Normal(Hood, p, -1); return q - n * (0.020 + 0.012 * Pad(p)); };
        var o = Mesh3.Pts(0, 0.665, 0.40, 0.665, 0.835, 0.665); foreach (double z in new[] { 0.9, 1.2, 1.5, 1.8, 2.1, 2.26 }) o.Add(new V2(Min(0.845, hoodX(z) - 0.018), z)); o.Add(new V2(0.44, 2.27)); o.Add(new V2(0.36, 2.31)); o.Add(new V2(0.20, 2.38)); o.Add(new V2(0.0, 2.43));
        var fe = new List<V2>(); var ff = new List<V2>(); for (int i = 0; i <= 9; i++) { double z = 0.70 + (2.25 - 0.70) * i / 9; fe.Add(new V2(Min(0.80, eX(z)), z)); ff.Add(new V2(Min(0.815, vX(z)), z)); }
        var h = new Mesh3(); h.Skin("hoodIn", o, null, new List<List<V2>> { Mesh3.Pts(0.055, 0.7, 0.055, 2.3), Mesh3.Pts(0.075, 0.7, 0.075, 2.3), fe, ff }, under, 1, Mat.Under, 0.16, 0.16, 0, false, -1, 0.5); h.Mirror(0, 0); Piece["hood"].Join(h);

        // trunk: a bowl under the opening of the lid, and the underside of the lid
        { var S = new List<V3[]>(); var ring = new List<V2>(); foreach (double[] a in new[] { new[] { 0.0, -2.070 }, new[] { 0.25, -1.988 }, new[] { 0.555, -1.895 }, new[] { 0.66, -1.790 }, new[] { 0.768, -1.665 }, new[] { 0.802, -1.85 }, new[] { 0.800, -2.2 }, new[] { 0.796, -2.55 }, new[] { 0.792, -2.69 } }) ring.Add(new V2(a[0], a[1]));
          Func<double, double> fl = z => 0.425 + Max(0, (-z - 2.4) * 0.06); foreach (double s in new[] { 1.0, -1.0 }) { S = new List<V3[]>(); foreach (V2 p in ring) { double y = DeckY(p.x, p.y) - 0.014, xi = Min(p.x, 0.665), zi = p.x < 0.70 ? Min(p.y, -1.78) - 0.0 : Min(-1.78, p.y); S.Add(new[] { new V3((p.x + (p.x > 0.75 ? 0.024 : 0)) * s, y, p.y + (p.x < 0.70 ? 0.012 : 0)), new V3((p.x - 0.02 * Min(1, p.x * 3)) * s, y - 0.045, p.y - (p.x < 0.7 ? 0.02 : 0)), new V3(xi * s, y - 0.11, zi - 0.01), new V3(Min(xi, 0.655) * s, fl(zi), zi - 0.02) }); } { double yb = DeckY(0.79, -2.69) - 0.02; S.Add(new[] { new V3(0.800 * s, yb, -2.80), new V3(0.785 * s, yb - 0.03, -2.80), new V3(0.780 * s, yb - 0.10, -2.80), new V3(0.780 * s, 0.440, -2.80) }); } b.Loft(S, new[] { false, true, false, false }, nu, nv, s, Mat.Black, false); }
          // back wall down from the lower edge of the lid, floor
          S = new List<V3[]>(); foreach (double x in new[] { -0.79, -0.6, -0.3, 0.0, 0.3, 0.6, 0.79 }) { V3 q = LidFace(new V2(x, LidLow(x))); S.Add(new[] { new V3(x, q.y - 0.012, q.z + 0.012), new V3(x, q.y - 0.016, q.z + 0.055), new V3(x, 0.445, q.z + 0.070) }); } b.Loft(S, new[] { false, true, false }, 1, 1, 1, Mat.Black, false);
          b.FlatTo(new V3(-0.80, 0.430, -1.70), new V3(-0.80, 0.448, -2.86), new V3(0.80, 0.448, -2.86), new V3(0.80, 0.430, -1.70), Mat.Black, new V3(0, 1, 0)); }
        // spare wheel lying at the front of the trunk
        { V3 c = new V3(0.0, 0.445, -2.435); b.Lathe(c, new V3(0, 1, 0), Fine ? 28 : 18, Mat.Rubber, 0.0, 0.29, 0.02, 0.325, 0.09, 0.340, 0.16, 0.325, 0.185, 0.29, 0.185, 0.215, 0.165, 0.200); b.Lathe(c, new V3(0, 1, 0), Fine ? 28 : 18, Mat.Satin, 0.165, 0.200, 0.115, 0.185, 0.105, 0.120, 0.135, 0.085, 0.135, 0.0001); }
        { Func<V2, V3> inner = p => { V3 q = Deck(p), n = Mesh3.Normal(Deck, p, -1); return q - n * 0.026; }; var l = new Mesh3(); var ou = Mesh3.Pts(0, -2.735, 0.30, -2.72, 0.60, -2.67, 0.745, -2.62, 0.765, -2.2, 0.765, -1.85, 0.735, -1.72, 0.64, -1.825, 0.54, -1.93, 0.25, -2.02, 0, -2.10); l.Skin("lidIn", ou, null, null, inner, 1, Mat.Under, 0.2, 0.2, 0, false, -1, 0.4); { Func<V2, V3> f2 = p => { V3 q = LidFace(p); return new V3(q.x, q.y, q.z + 0.030); }; l.Skin("lidFaceIn", Mesh3.Pts(0, 0.605, 0.40, 0.592, 0.76, 0.622, 0.76, 0.800, 0.40, 0.816, 0, 0.818), null, new List<List<V2>> { Mesh3.Pts(0, 0.690, 0.79, 0.690) }, f2, 1, Mat.Under, 0.2, 0.08, 0, false, -1, 0.4); } l.Mirror(0, 0); Piece["trunk"].Join(l); }
    }
    static double Pad(V2 p) { double x = Abs(p.x), a = Sm(0.055, 0.075, x) * Sm(0.80, 0.78, x) * Sm(0.72, 0.74, p.y) * Sm(2.28, 2.26, p.y), r = Abs(p.y - 1.50); return a * Sm(0.030, 0.050, r); }
}