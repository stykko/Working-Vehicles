using System;
using System.Collections.Generic;
using static System.Math;

static class Mat { public const int Paint = 0, Chrome = 1, Dark = 2, Rubber = 3, White = 4, Glass = 5, Lens = 6, Amber = 7, Red = 8, Cover = 9, Badge = 10, Leather = 11, Carpet = 12, Wood = 13, Black = 14, Liner = 15, Plate = 16, Lamp = 17, Satin = 18, Under = 19, Gauge = 20, Dial = 21, Ground = 30, Pine = 31, Bark = 32; }

/// <summary>
/// The Cadwell Golden 1970, in real metres: x right, y up, z forward, ground at 0, axles at z = 1.524 and -1.524.
/// The numbers of the curves were measured on photos of the real car it is based on.
/// </summary>
static partial class Cad
{
    public const double AxF = 1.524, AxR = -1.524, Tyre = 0.355, HubY = 0.345;
    static double Cl(double v, double a = 0, double b = 1) { return v < a ? a : v > b ? b : v; }
    static double Sm(double a, double b, double x) { double t = Cl((x - a) / (b - a)); return t * t * (3 - 2 * t); }

    /// <summary>A smooth curve through points (Akima: straight stretches stay straight).</summary>
    public static Func<double, double> C(params double[] a)
    {
        int n = a.Length / 2; var t = new double[n]; var v = new double[n]; for (int i = 0; i < n; i++) { t[i] = a[i * 2]; v[i] = a[i * 2 + 1]; } Array.Sort(t, v);
        var m = new double[n + 3]; for (int i = 0; i < n - 1; i++) m[i + 2] = (v[i + 1] - v[i]) / (t[i + 1] - t[i]); m[1] = 2 * m[2] - (n > 2 ? m[3] : m[2]); m[0] = 2 * m[1] - m[2]; m[n + 1] = 2 * m[n] - (n > 2 ? m[n - 1] : m[n]); m[n + 2] = 2 * m[n + 1] - m[n];
        var d = new double[n]; for (int i = 0; i < n; i++) { double w1 = Abs(m[i + 3 < n + 3 ? i + 3 : n + 2] - m[i + 2]), w2 = Abs(m[i + 1] - m[i]); d[i] = w1 + w2 < 1e-9 ? 0.5 * (m[i + 1] + m[i + 2]) : (w1 * m[i + 1] + w2 * m[i + 2]) / (w1 + w2); }
        return x => { if (x <= t[0]) return v[0] + d[0] * (x - t[0]); if (x >= t[n - 1]) return v[n - 1] + d[n - 1] * (x - t[n - 1]); int i = 0; while (x > t[i + 1]) i++; double h = t[i + 1] - t[i], s = (x - t[i]) / h, s2 = s * s, s3 = s2 * s; return v[i] * (2 * s3 - 3 * s2 + 1) + d[i] * h * (s3 - 2 * s2 + s) + v[i + 1] * (3 * s2 - 2 * s3) + d[i + 1] * h * (s3 - s2); };
    }
    /// <summary>Straight from point to point.</summary>
    public static Func<double, double> L(params double[] a) { int n = a.Length / 2; var t = new double[n]; var v = new double[n]; for (int i = 0; i < n; i++) { t[i] = a[i * 2]; v[i] = a[i * 2 + 1]; } Array.Sort(t, v); return x => { if (x <= t[0]) return v[0]; if (x >= t[n - 1]) return v[n - 1]; int i = 0; while (x > t[i + 1]) i++; return v[i] + (v[i + 1] - v[i]) * (x - t[i]) / (t[i + 1] - t[i]); }; }

    // ------------------------------------------------------------------ the side
    public const double Crease = 0.545, DoorF = 0.574, DoorR = -0.757;
    // front fender: its crest; door: the line under the glass; rear quarter: the hip that starts behind the door handle
    static readonly Func<double, double> yF = C(0.574, 0.899, 0.77, 0.889, 0.95, 0.886, 1.16, 0.889, 1.5, 0.887, 1.75, 0.880, 1.95, 0.867, 2.10, 0.856, 2.24, 0.843, 2.35, 0.832, 2.445, 0.820, 2.515, 0.809), xF = C(0.574, 0.856, 0.77, 0.870, 0.95, 0.880, 1.5, 0.886, 1.95, 0.889, 2.24, 0.888, 2.445, 0.883, 2.515, 0.878), pF = C(0.574, 1.55, 0.95, 1.7, 1.5, 2.1, 2.0, 2.5, 2.5, 2.9);
    static readonly Func<double, double> yR = C(-0.757, 0.785, -0.80, 0.820, -0.842, 0.853, -0.92, 0.910, -1.0, 0.955, -1.06, 0.971, -1.15, 0.979, -1.3, 0.983, -1.45, 0.984, -1.6, 0.980, -1.8, 0.969, -2.0, 0.957, -2.22, 0.941, -2.44, 0.921, -2.62, 0.901, -2.72, 0.884, -2.80, 0.865, -2.97, 0.815), xR = C(-0.757, 0.912, -0.80, 0.893, -0.842, 0.876, -0.92, 0.852, -1.0, 0.843, -1.08, 0.856, -1.17, 0.868, -1.4, 0.876, -1.8, 0.876, -2.2, 0.877, -2.62, 0.880, -2.80, 0.879, -2.97, 0.876), pR = C(-0.757, 1.12, -0.842, 1.45, -1.0, 1.8, -1.5, 2.2, -2.65, 2.6, -2.97, 2.6);
    static readonly Func<double, double> x2 = C(-2.97, 0.905, -2.88, 0.918, -2.75, 0.937, -2.55, 0.956, -2.3, 0.968, -2.0, 0.975, -1.5, 0.980, -0.757, 0.979, 0, 0.985, 0.574, 0.986, 1.1, 0.985, 1.5, 0.980, 1.9, 0.965, 2.02, 0.957, 2.31, 0.945, 2.44, 0.937, 2.52, 0.93), x1 = C(-2.97, 0.86, -2.64, 0.879, -2.0, 0.881, -1.08, 0.888, -0.757, 0.900, 0, 0.896, 0.574, 0.888, 1.06, 0.884, 2.0, 0.886, 2.42, 0.868, 2.52, 0.86);
    public static double CrestY(double z) { return z > DoorF ? yF(z) : z < DoorR ? yR(z) : 0.926; }
    public static double CrestX(double z) { return z > DoorF ? xF(z) : z < DoorR ? xR(z) : 0.832; }
    static double Pw(double z) { return z > DoorF ? pF(z) : z < DoorR ? pR(z) : 1.6; }
    const double Arc = 0.42;      // how much of the flat drawing the part above the crease takes

    // wheel arches, seen from the side (z, y)
    public static readonly List<V2> ArchF = Mesh3.Pts(1.947, 0.20, 1.944, 0.245, 1.940, 0.31, 1.936, 0.385, 1.926, 0.475, 1.897, 0.552, 1.846, 0.612, 1.785, 0.649, 1.705, 0.667, 1.60, 0.673, 1.47, 0.673, 1.35, 0.665, 1.275, 0.646, 1.225, 0.613, 1.183, 0.560, 1.143, 0.480, 1.113, 0.405, 1.085, 0.335, 1.052, 0.262, 1.022, 0.20), ArchR = Mesh3.Pts(-1.070, 0.20, -1.077, 0.28, -1.079, 0.345, -1.083, 0.435, -1.097, 0.518, -1.125, 0.578, -1.172, 0.625, -1.245, 0.656, -1.35, 0.671, -1.50, 0.674, -1.64, 0.668, -1.738, 0.643, -1.812, 0.594, -1.872, 0.520, -1.930, 0.420, -1.977, 0.318, -2.008, 0.255, -2.034, 0.20);
    static double Flare(double z, double y)
    {
        double best = 0; for (int k = 0; k < 2; k++)
        {
            var a = k == 0 ? ArchF : ArchR; double c = k == 0 ? 1.5 : -1.5; if (Abs(z - c) > 0.75 || y < 0.15) continue; double d = 9; V2 p = new V2(z, y); int at = 0; for (int i = 1; i + 1 < a.Count - 1; i++) { double e = Cutter.Far(p, a[i], a[i + 1]); if (e < d) { d = e; at = i; } } if (y < 0.66 && z < a[1].x + (k == 0 ? 0 : 0.0) && false) d = 0;
            double u = (z - c) / 0.45, amp = 0.030 + (u > 0 ? -0.006 * u : 0.020 * u); amp *= Sm(0.24, 0.50, y) * 0.75 + 0.25; double r = 0.105, f = Cl(1 - d / r); bool inside = Cutter.Within(a, null, p); if (inside) f = 1; best = Max(best, amp * Pow(f, 1.15));
        }
        return best;
    }
    /// <summary>The flat drawing of the side: across = z, up = height below the crease and an angle around the shoulder above it.</summary>
    public static V2 SideAt(double z, double y) { if (y <= Crease) return new V2(z, y); double t = Cl((y - Crease) / (CrestY(z) - Crease)); return new V2(z, Crease + Arc * Asin(Pow(t, Pw(z) / 2)) / (PI / 2)); }
    public static V3 Side(V2 p)
    {
        double z = p.x, s = p.y, y, x, a = x2(z);
        if (s <= Crease) { y = s; double t = (Crease - y) / (Crease - 0.29); x = a - (a - x1(z)) * Pow(Max(0, t), 1.5); }
        else { double th = Min(1.35, (s - Crease) / Arc) * PI / 2, pw = Pw(z), t = Pow(Sin(Min(PI / 2, th)), 2 / pw), g = 1 - Pow(Max(0, Cos(Min(PI / 2, th))), 2 / pw), over = Max(0, th - PI / 2); y = Crease + (CrestY(z) - Crease) * t; x = a - (a - CrestX(z)) * g - over * 0.2; }
        return new V3(x + Flare(z, y), y, z);
    }
    static List<V2> OnSide(params double[] zy) { var o = new List<V2>(); for (int i = 0; i + 1 < zy.Length; i += 2) o.Add(SideAt(zy[i], zy[i + 1])); return o; }
    static List<V2> SideCurve(Func<double, V2> f, double a, double b, int n) { var o = new List<V2>(); for (int i = 0; i <= n; i++) { V2 p = f(a + (b - a) * i / n); o.Add(p); } return o; }

    // ------------------------------------------------------------------ hood and front fenders, seen from above
    static readonly Func<double, double> hc = C(0.60, 0.968, 0.80, 0.965, 0.942, 0.963, 1.342, 0.947, 1.78, 0.922, 2.213, 0.893, 2.545, 0.862, 2.62, 0.852);          // the middle ridge
    static readonly Func<double, double> eX = C(0.60, 0.786, 0.90, 0.768, 1.177, 0.728, 1.467, 0.648, 1.643, 0.606, 1.945, 0.523, 2.207, 0.440, 2.42, 0.380, 2.55, 0.345), eY = C(0.60, 0.936, 0.90, 0.931, 1.177, 0.925, 1.467, 0.914, 1.643, 0.908, 1.945, 0.892, 2.207, 0.874, 2.42, 0.855, 2.55, 0.843);          // edge of the raised middle
    static readonly Func<double, double> vX = C(0.60, 0.816, 0.90, 0.822, 1.2, 0.785, 1.5, 0.705, 1.85, 0.622, 2.0, 0.583, 2.2, 0.528, 2.32, 0.498, 2.42, 0.478, 2.55, 0.46), vY = C(0.60, 0.905, 0.90, 0.893, 1.2, 0.884, 1.5, 0.872, 1.85, 0.853, 2.0, 0.843, 2.2, 0.823, 2.32, 0.804, 2.42, 0.785, 2.55, 0.757);          // the fold beside it
    static readonly Func<double, double> gX = C(0.60, 0.840, 0.88, 0.856, 1.2, 0.849, 1.55, 0.827, 1.9, 0.802, 2.13, 0.788, 2.3, 0.778, 2.42, 0.772, 2.55, 0.767), gY = C(0.60, 0.888, 0.88, 0.876, 1.2, 0.867, 1.55, 0.853, 1.9, 0.834, 2.13, 0.819, 2.3, 0.801, 2.40, 0.784, 2.55, 0.757);          // the gap between hood and fender
    public static double HoodY(double x, double z)
    {
        x = Abs(x); double a = eX(z), b = vX(z), g = gX(z), c = hc(z), ya = eY(z), yb = vY(z), yg = gY(z); if (x <= a) return c - (c - ya) * Pow(x / a, 1.25); if (x <= b) { double w = (x - a) / (b - a); return yb + (ya - yb) * Pow(1 - w, 1.30); } double q = (x - b) / Max(0.004, g - b); return yb + (yg - yb) * q;
    }
    public static V3 Hood(V2 p) { return new V3(p.x, HoodY(p.x, p.y), p.y); }
    /// <summary>Top of the front fender: (z, 0..1 from the crest to the gap).</summary>
    public static V3 FendTop(V2 p) { double z = p.x, u = p.y / 0.1, xa = CrestX(z), ya = CrestY(z), xb = gX(z), yb = gY(z); if (z < 0.9) { } return new V3(xa + (xb - xa) * u, ya - (ya - yb) * Pow(Cl(u, 0, 2), 2.2), z); }

    // ------------------------------------------------------------------ glass house
    public static double GlassX(double y) { double t = (y - 0.925) / 0.37; return 0.838 - 0.53 * (y - 0.925) + 0.012 * 4 * Cl(t) * (1 - Cl(t)); }
    public static V3 Sail(V2 p) { return new V3(GlassX(p.y), p.y, p.x); }      // side of the cabin: (z, y)
    static readonly Func<double, double> rc = C(0.205, 1.322, 0.10, 1.345, 0, 1.355, -0.14, 1.3625, -0.36, 1.366, -0.6, 1.3645, -0.83, 1.355, -1.07, 1.338, -1.25, 1.317, -1.40, 1.290);          // roof, middle line
    static readonly Func<double, double> re = C(0.15, 1.300, 0.05, 1.312, -0.10, 1.319, -0.486, 1.321, -0.706, 1.316, -0.926, 1.305, -1.10, 1.291, -1.20, 1.279, -1.40, 1.250);          // roof, side edge
    public static double RoofEdgeX(double z) { return GlassX(re(z)) - 0.006; }
    public static V3 Roof(V2 p) { double z = p.y, x = p.x, e = RoofEdgeX(z), t = Abs(x) / e; double yc = rc(z), ye = re(z); return new V3(x, yc - (yc - ye) * Pow(t, 2.5), z); }
    // windshield: v from 0 (bottom) to 1 (top), x across
    static readonly Func<double, double> wbZ = C(0, 0.748, 0.3, 0.728, 0.6, 0.665, 0.821, 0.574), wbY = C(0, 0.971, 0.5, 0.962, 0.821, 0.948), wtZ = C(0, 0.205, 0.3, 0.194, 0.5, 0.170, 0.634, 0.135), wtY = C(0, 1.322, 0.3, 1.317, 0.634, 1.295);
    public static V3 Shield(double u, double v) { double xb = 0.821 * u, xt = 0.634 * u; V3 b = new V3(xb, wbY(Abs(xb)), wbZ(Abs(xb))), t = new V3(xt, wtY(Abs(xt)), wtZ(Abs(xt))); V3 p = b + (t - b) * v; double bul = 0.018 * 4 * v * (1 - v); return p + new V3(0, 0.55 * bul, 0.83 * bul); }
    // rear window
    static readonly Func<double, double> bbZ = C(0, -1.805, 0.3, -1.765, 0.55, -1.672, 0.702, -1.577), bbY = C(0, 1.039, 0.4, 1.034, 0.702, 1.021), btZ = C(0, -1.457, 0.25, -1.428, 0.45, -1.355, 0.60, -1.275), btY = C(0, 1.263, 0.3, 1.257, 0.60, 1.238);
    public static V3 Back(double u, double v) { double xb = 0.702 * u, xt = 0.600 * u; V3 b = new V3(xb, bbY(Abs(xb)), bbZ(Abs(xb))), t = new V3(xt, btY(Abs(xt)), btZ(Abs(xt))); V3 p = b + (t - b) * v; double bul = 0.008 * 4 * v * (1 - v); return p + new V3(0, 0.84 * bul, -0.54 * bul); }

    // ------------------------------------------------------------------ rear deck
    public static readonly Func<double, double> lX = C(-1.0, 0.822, -1.1, 0.829, -1.3, 0.829, -1.5, 0.827, -1.65, 0.825, -1.928, 0.821, -2.261, 0.814, -2.556, 0.802, -2.744, 0.790, -2.80, 0.786), lY = C(-1.0, 0.957, -1.1, 0.951, -1.3, 0.947, -1.5, 0.947, -1.65, 0.946, -1.928, 0.937, -2.261, 0.907, -2.556, 0.881, -2.744, 0.852, -2.80, 0.842);          // where the deck meets the fender
    static readonly Func<double, double> dc = C(-1.5, 1.02, -1.86, 0.985, -2.06, 0.930, -2.4, 0.888, -2.6, 0.859, -2.795, 0.824, -2.9, 0.803);
    public static double DeckY(double x, double z) { double t = Abs(x) / lX(z); return dc(z) + (lY(z) - dc(z)) * t * t; }
    public static V3 Deck(V2 p) { return new V3(p.x, DeckY(p.x, p.y), p.y); }
    public static double CreaseZ(double x) { return -2.795 + 0.1427 * Abs(x); }
    /// <summary>Inside of the rear fender: from the crest (0) to the deck (0.1).</summary>
    public static V3 HipIn(V2 p) { double z = p.x, u = p.y / 0.1, xa = CrestX(z), ya = CrestY(z), xb = lX(z), yb = lY(z); return new V3(xa + (xb - xa) * u, ya - (ya - yb) * Pow(Cl(u, 0, 2), 1.7), z); }

    // ------------------------------------------------------------------ lines to compare with the photos
    public static List<KeyValuePair<string, List<V3>>> Lines()
    {
        var o = new List<KeyValuePair<string, List<V3>>>(); Action<string, Func<double, V3>, double, double, int> add = (n, f, a, b, k) => { var l = new List<V3>(); for (int i = 0; i <= k; i++) l.Add(f(a + (b - a) * i / k)); o.Add(new KeyValuePair<string, List<V3>>(n, l)); };
        add("crestF", z => new V3(CrestX(z), CrestY(z), z), 0.58, 2.515, 40); add("hip", z => new V3(CrestX(z), CrestY(z), z), -0.76, -2.80, 50); add("crease", z => Side(new V2(z, Crease)), -2.97, 2.44, 90); add("gapF", y => Side(SideAt(0.574, y)), 0.21, 0.925, 24); add("gapR", y => Side(SideAt(-0.755, y)), 0.21, 0.925, 24);
        add("hoodGap", z => new V3(gX(z), gY(z), z), 0.62, 2.41, 40); add("raised", z => new V3(eX(z), eY(z), z), 0.62, 2.42, 40); add("fold", z => new V3(vX(z), vY(z), z), 0.62, 2.42, 40); add("ridge", z => new V3(0, hc(z), z), 0.8, 2.55, 20);
        add("wsBottom", u => Shield(u, 0), -1, 1, 30); add("wsTop", u => Shield(u, 1), -1, 1, 30); add("wsSide", v => Shield(1, v), 0, 1, 12); add("blBottom", u => Back(u, 0), -1, 1, 30); add("blTop", u => Back(u, 1), -1, 1, 30); add("blSide", v => Back(1, v), 0, 1, 12);
        add("roofMid", z => Roof(new V2(0, z)), 0.205, -1.40, 30); add("roofEdge", z => new V3(RoofEdgeX(z), re(z), z), 0.13, -1.20, 30); add("winLow", z => new V3(GlassX(0.926), 0.926, z), 0.48, -0.85, 10); add("winTop", z => { double y = z > -0.4 ? 1.289 : 1.289 - 0.022 * (-0.4 - z) / 0.44; return new V3(GlassX(y), y, z); }, 0.08, -0.84, 10);
        foreach (var a in new[] { ArchF, ArchR }) { var l = new List<V3>(); foreach (V2 p in a) l.Add(Side(SideAt(p.x, p.y))); o.Add(new KeyValuePair<string, List<V3>>("arch", l)); }
        add("deckEdge", z => new V3(lX(z), lY(z), z), -1.0, -2.80, 30); add("deckCrease", x => Deck(new V2(x, CreaseZ(x))), -0.75, 0.75, 30); add("deckMid", z => Deck(new V2(0, z)), -2.06, -2.795, 10);
        return o;
    }
}