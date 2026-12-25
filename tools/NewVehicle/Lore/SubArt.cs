using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple family truck of 1994: worn white with a dark strip along the sides, dull chrome in front, black glass frames behind, silver wheels with six spokes;
/// inside blue with benches in pleats and a grey plate round the gauges. Everything small is drawn here. Metres of the model.
/// </summary>
static class SubArt
{
    static readonly V3[] Alloy = Easel.R(56, 56, 58, 104, 104, 106, 152, 152, 152, 194, 194, 193), Grey = Easel.R(24, 25, 27, 52, 54, 57, 84, 86, 90, 126, 128, 131), Gloss = Easel.R(8, 8, 9, 18, 19, 21, 34, 36, 39, 74, 78, 83);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        double[] white = { 86, 88, 90, 142, 144, 144, 188, 189, 186, 220, 221, 217 }, blue = { 17, 25, 36, 37, 54, 76, 61, 86, 116, 108, 134, 160 };
        a("paint", white); a("trunkface", white); a("hoodin", new double[] { 62, 64, 66, 108, 110, 110, 146, 147, 145, 184, 185, 182 }); a("gatein", new double[] { 20, 28, 40, 44, 61, 82, 70, 94, 122, 116, 140, 164 }); a("amber", new double[] { 86, 40, 12, 152, 78, 24, 200, 118, 44, 224, 168, 106 });
        a("roofin", new double[] { 38, 46, 56, 74, 88, 104, 108, 125, 143, 152, 167, 181 }); a("gasket", new double[] { 9, 9, 10, 20, 20, 21, 36, 36, 38, 66, 67, 70 }); a("bezel", new double[] { 8, 8, 9, 18, 19, 21, 34, 36, 39, 74, 78, 83 });
        a("seat", blue); a("vinyl", blue); a("card", blue); a("dash", blue); a("dashpad", new double[] { 14, 21, 31, 30, 45, 65, 52, 74, 101, 98, 122, 147 }); a("mat", new double[] { 16, 16, 17, 33, 33, 34, 54, 53, 53, 92, 89, 86 }); a("kick", new double[] { 14, 21, 31, 31, 46, 66, 54, 77, 104, 98, 122, 147 });
        a("wheelrim", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 59, 102, 103, 106 }); a("spoke", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 59, 102, 103, 106 }); a("hub", new double[] { 14, 14, 15, 31, 31, 33, 54, 54, 57, 100, 101, 104 }); a("knob", new double[] { 12, 12, 13, 30, 30, 32, 58, 58, 61, 120, 121, 124 });
        Action<string, double[]> h = (n, v) => Easel.how[n] = v;
        h("paint", new[] { 0.42, 0.18, 0.34, 0.55, 0.14, 0.13, 0.28, 0.66 }); h("trunkface", new[] { 0.42, 0.17, 0.34, 0.60, 0.12, 0.08, 0.28, 0.62 }); h("hoodin", new[] { 0.32, 0.18, 0.36, 0.40, 0, 0.09, 0.3, 0.6 }); h("gatein", new[] { 0.32, 0.22, 0.36, 0.60, 0.10, 0.09, 0.2, 0.55 }); h("amber", new[] { 0.42, 0.18, 0.30, 0.4, 0, 0.02, 0, 0.3 });
        h("roofin", new[] { 0.36, 0.20, 0.34, 0.60, 0.0, 0.10, 0.2, 0.4 }); h("gasket", new[] { 0.34, 0.10, 0.34, 0.4, 0.1, 0.02, 0, 0.45 }); h("bezel", new[] { 0.36, 0.16, 0.32, 0.5, 0.1, 0.03, 0, 0.5 }); h("seat", new[] { 0.36, 0.24, 0.32, 0.65, 0.18, 0.08, 0.2, 0.6 }); h("vinyl", new[] { 0.36, 0.22, 0.34, 0.65, 0.16, 0.08, 0.2, 0.6 });
        h("card", new[] { 0.36, 0.22, 0.34, 0.60, 0.12, 0.08, 0.2, 0.55 }); h("dash", new[] { 0.36, 0.22, 0.32, 0.65, 0.16, 0.06, 0.2, 0.7 }); h("dashpad", new[] { 0.36, 0.22, 0.34, 0.65, 0.20, 0.06, 0.2, 0.7 }); h("mat", new[] { 0.30, 0.24, 0.42, 0.75, 0.06, 0.12, 0.1, 0.35 }); h("kick", new[] { 0.34, 0.20, 0.36, 0.60, 0.10, 0.09, 0.2, 0.4 }); h("spoke", new[] { 0.40, 0.14, 0.30, 0.4, 0.14, 0.01, 0, 0.6 }); h("knob", new[] { 0.42, 0.10, 0.30, 0.4, 0.2, 0.01, 0, 0.5 });
        Easel.AxF = Sub.AxF; Easel.AxR = Sub.AxR; Easel.HubY = Sub.HubY;
        // light on the shoulder, dark under it and where the side turns in below
        Easel.Bands = p => p.y > Sub.Belt ? 0 : 0.10 * Exp(-Pow((p.y - 1.225) / 0.030, 2)) - 0.07 * Exp(-Pow((p.y - 1.165) / 0.024, 2)) + 0.05 * Exp(-Pow((p.y - 0.90) / 0.08, 2)) - 0.16 * Exp(-Pow((p.y - 0.525) / 0.035, 2));
        Easel.Base = Base; Easel.Detail = Detail;
    }

    static readonly HashSet<string> side = new HashSet<string> { "fenderUp", "fenderLow", "quarterUp", "quarterLow", "doorF", "doorB", "cornerUp", "cornerLow" };
    /// <summary>The black post beside the rear window begins at the edge of the long side window.</summary>
    static double Post(double y) { return y > 1.752 ? -2.372 - (1.790 - y) * 0.30 : -2.383 - (1.752 - y) * 0.745; }
    const double S0 = 0.677, S1 = 0.738;      // the dark strip along the side

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; double y = p.y, w = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.004;
        switch (c.Name)
        {
            case "quarterSide": return p.z < Post(y) && y < 1.802 ? Easel.Tone(Gloss, t) : o;
            case "jamb": case "sillR": case "gateTop": case "gateLow": case "gateSide": return Easel.Tone(Easel.Ramps["paint"], t - 0.12);
            case "dash": return y > 1.268 || y < 1.052 ? Easel.Tone(Easel.Ramps["dashpad"], t) : p.x > -0.800 + w && p.x < 0.075 + w ? Easel.Tone(Grey, t) : o;
            case "gateIn": return y > 1.215 + w ? Easel.Tone(Easel.Ramps["paint"], t) : o;
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(54, 34, 26), C(104, 62, 42), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.85 * k); }
    /// <summary>A slim bright bar with a dark line under it.</summary>
    static V3 Bar(V3 o, double d, double half, double s, double brk) { o = Mix(o, C(18, 17, 17), 0.80 * Line(d + half + 0.0022, 0.0022, s)); return Mix(o, Tn("bumper", 0.98 + 0.55 * (brk - 0.5) + 0.25 * Sm(-half, half, d)), Line(d, half, s)); }

    static V3 Slush(V3 p, V3 o, double lo, double hi, double k) { return Mix(o, Mix(C(70, 64, 59), C(132, 129, 125), Nz.F(p.z * 9, p.y * 9, p.x * 9, 4)), k * Sm(hi, lo, p.y + 0.14 * (Nz.F(p.z * 6 + 2, p.y * 6, p.x * 6, 4) - 0.5))); }
    /// <summary>A lens with fine ribs, a bright middle and frost in its lower corner.</summary>
    static V3 Lens(V3 p, double t, double low, double brk, V3 dark, V3 lit) { t -= Floor(t); V3 g = Mix(dark, lit, 0.35 + 0.65 * brk); g = g * (1 - 0.20 * Line(t - 0.5, 0.14, 0.10)); return Mix(g, C(208, 214, 219), 0.70 * Sm(0.60, 0.74, Nz.F(p.x * 13 + 8, p.y * 13, p.z * 13, 3) + 0.28 * low)); }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0040, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.92 + 0.5 * (brk - 0.5)); string n = c.Name;
        if (side.Contains(n))
        {
            bool tailend = n == "cornerUp" || n == "cornerLow";
            if (!tailend)
            {
                // the dark strip with a bright line on top, that ends before the wheels
                double end = n == "fenderLow" ? Min(z > 1.67 ? 9 : 1.215 - z, 9) : n == "quarterLow" ? (z > -1.67 ? z + 1.200 : Min(-2.105 - z, z + 2.735)) : 9, k = Min(Min(y - S0, S1 - y), end); if (n == "fenderLow" && z > 1.67) k = -1;
                o = Mix(o, o * 0.55, 0.6 * Line(k, 0.004, 0.005)); V3 st = Mix(C(20, 20, 22), C(54, 55, 58), 0.45 * brk + 0.35 * Sm(0.69, 0.735, y)); double rib = (y - S0) / 0.0153; rib -= Floor(rib); st = st * (1 - 0.35 * Line(rib - 0.5, 0.14, 0.10)); o = Mix(o, st, Sm(-s, s, k)); if (end > 0) o = Mix(o, bar, 0.95 * Line(y - S1 - 0.001, 0.0034, s) * (end < 9 ? Sm(-s, s, end) : 1) * (n == "fenderLow" && z > 1.67 ? 0 : 1));
            }
            if (tailend) { if (n == "cornerLow") o = Slush(p, o, 0.62, 0.86, 0.45); return n == "cornerLow" ? Rust(p, o, 0.35 * Sm(0.70, 0.62, y)) : o; }
            if (n == "fenderLow" || n == "quarterLow")
            {
                double d = Poly(n == "fenderLow" ? archF : archR, z, y); if (y > 0.60 || d < 0.05) { o = Mix(o, o * 0.62, 0.6 * (1 - Sm(0.010, 0.030, d))); o = Mix(o, Rust(p, bar, 0.8), 0.95 * Line(d - 0.0060, 0.0048, s)); } o = Rust(p, o, n == "fenderLow" ? 0.80 * (1 - Sm(0.03, 0.12, d)) + 0.30 * Sm(0.60, 0.54, y) : 0.95 * (1 - Sm(0.03, 0.16, d)) + 0.40 * Sm(0.66, 0.60, y));
                if (n == "quarterLow" && c.S.Name == n && !double.IsNaN(d)) { double r = Sqrt(Pow(z + 2.560, 2) + Pow(y - 0.920, 2)); o = Mix(o, o * 0.40, 0.75 * Line(r - 0.0775, 0.0026, s)); }
            }
            if (n == "quarterLow" || n == "quarterUp")
            {
                // the tail lamp comes round the corner
                double k = Min(Min(-2.712 - z, y - Sub.LampB0 - 0.002), Sub.LampT - y); if (k > -0.012) { o = Mix(o, o * 0.45, 0.7 * Sm(-0.009, -0.002, k)); o = Mix(o, TailLens(p, y, brk), Sm(-s, s, k)); return o; }
            }
            if (n == "doorF" || n == "doorB")
            {
                double hz = n == "doorF" ? 0.022 : -0.955, r = Sqrt(Pow(z - hz + 0.012, 2) + Pow(y - 1.064, 2)); o = Mix(o, o * 0.62, 0.5 * (1 - Sm(0.0, 0.016, Max(Abs(z - hz) - 0.075, Abs(y - 1.122) - 0.030)))); if (n == "doorF") { o = Mix(o, C(26, 25, 25), 1 - Sm(0.0115, 0.0135, r)); o = Mix(o, Tn("bumper", 1.0), 1 - Sm(0.0085 - s, 0.0085 + s, r)); o = Mix(o, C(20, 20, 20), 0.9 * Rect(z - hz + 0.012, y - 1.064, -0.0012, 0.0012, -0.0045, 0.0045, s)); }
                o = Rust(p, o, 0.50 * Sm(0.59, 0.52, y));
            }
            return Slush(p, o, 0.50, 0.70, 0.58);
        }
        switch (n)
        {
            // ---------------------------------------------------------- hood, cowl, roof
            case "hood": { foreach (double e in new[] { 0.300, 0.560 }) { double u = e - 0.030 * Sm(1.3, 2.3, z); o = Mix(o, Tn("paint", 1.25), 0.35 * (0.3 + 0.7 * brk) * Line(ax - u, 0.007, 0.008)); o = Mix(o, o * 0.74, 0.35 * Line(ax - u - 0.022, 0.012, 0.012)); } o = Rust(p, o, 0.45 * Sm(2.22, 2.37, z)); break; }
            case "lip": o = Rust(p, o, 0.6); break;
            case "cowl": { double t = x / 0.0220; t -= Floor(t); o = Mix(o, C(7, 7, 8), 0.85 * Line(t - 0.5, 0.24, 0.10) * In(ax, 0.03, 0.70, 0.004)); break; }
            case "roof": { foreach (double e in new[] { 0.130, 0.330, 0.530 }) { double k = In(z, -2.32, 0.32, 0.04); o = Mix(o, Tn("paint", 1.25), 0.35 * brk * Line(ax - e, 0.005, 0.005) * k); o = Mix(o, o * 0.72, 0.45 * Line(ax - e - 0.014, 0.007, 0.007) * k); } o = Mix(o, o * 0.55, 0.45 * Line(ax - 0.690, 0.004, 0.004)); o = Mix(o, C(112, 106, 94), 0.32 * Sm(0.56, 0.74, Nz.F(x * 5 + 2, z * 3.2, 5, 4))); break; }
            case "quarterSide": { double k = Post(p.y); if (p.y < 1.802) o = Mix(o, C(10, 10, 11), 0.8 * Line(z - k, 0.0030, 0.003)); if (z > k) { o = Rust(p, o, 0.12); } else o = Mix(o, C(150, 158, 166), 0.20 * Sm(0.62, 0.74, Nz.F(p.x * 9, p.y * 5, p.z * 9, 3))); break; }
            case "gateUp": { o = Mix(o, C(150, 158, 166), 0.16 * Sm(0.62, 0.74, Nz.F(p.x * 9, p.y * 5, 3, 3))); if (p.y > 1.803) o = Mix(o, Tn("paint", 0.80 + 0.3 * (brk - 0.5)), Sm(1.803 - s, 1.803 + s, y)); break; }
            case "header": case "pillarF": o = Rust(p, o, 0.30); break;
            case "doorFrame": o = Mix(o, o * 0.70, 0.35 * Sm(0.018, 0.004, near)); break;
            case "hoodIn": { double d = Min(Abs((z - 1.78) * 0.72 - x * 0.62), Abs((z - 1.78) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.55, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("hoodin", 0.55), 0.50 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("hoodin", 1.0), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            // ---------------------------------------------------------- tailgate
            case "gate": { o = Mix(o, o * 0.62, 0.5 * (1 - Sm(0, 0.018, Max(ax - 0.085, Abs(y - 1.128) - 0.031)))); o = Mix(o, o * 0.80, 0.40 * Line(y - 1.035, 0.010, 0.010)); o = Mix(o, Tn("paint", 1.25), 0.40 * brk * Line(y - 1.052, 0.005, 0.005)); double r = Sqrt(Pow(x - 0.125, 2) + Pow(y - 1.128, 2)); o = Mix(o, Tn("bumper", 1.0), 1 - Sm(0.0085 - s, 0.0085 + s, r)); o = Mix(o, C(20, 20, 20), 0.9 * Rect(x - 0.125, y - 1.128, -0.0012, 0.0012, -0.0045, 0.0045, s)); o = Slush(new V3(p.z, p.y, p.x), o, 0.78, 1.02, 0.50); o = Rust(p, o, 0.55 * Sm(0.88, 0.80, y)); break; }
            case "gateIn": { double e = Min(0.700 - ax, Min(y - 0.850, 1.160 - y)); if (y < 1.215) { o = Mix(o, o * 0.40, 0.8 * Line(e, 0.0042, 0.003)); o = Mix(o, Tn("gatein", 1.35), 0.4 * brk * Line(e - 0.008, 0.003, 0.002)); } else o = Mix(o, C(26, 25, 25), 0.75 * Rect(ax, y, -1, 0.100, 1.226, 1.256, 0.003)); break; }
            case "grip.b": { double k = Min(0.074 - ax, Min(y - 1.106, 1.152 - y)); o = Mix(o, C(6, 6, 7), 0.8 * Sm(0, 0.010, k)); o = Mix(o, Tn("dark", 1.3), 0.7 * Line(y - 1.138, 0.004, 0.002) * Sm(0, 0.004, k)); break; }
            case "lampTop.b": case "lampTop.u": o = Lens(p, x / 0.0125, 0.2, brk, Tn("tail", 0.6), Tn("tail", 1.1)); break;
            // ---------------------------------------------------------- front
            case "frameT": case "bar": case "frameB": o = Rust(p, o, 0.45); break;
            case "grille":
            {
                double y0 = y > 0.95 ? 0.987 : 0.805, y1 = y > 0.95 ? 1.088 : 0.912, t = x / 0.0300, u = (y - y0) / (y1 - y0) * 6; t -= Floor(t); u -= Floor(u); V3 m = Mix(C(6, 6, 7), C(20, 20, 22), 0.6 * brk); double b = Max(0.55 * Line(t - 0.5, 0.055, 0.05), Line(u < 0.5 ? u : u - 1, 0.13, 0.07)); m = Mix(m, C(60, 61, 64) * (0.8 + 0.4 * brk), b); m = Mix(m, C(4, 4, 5), 0.5 * Line(u - 0.24, 0.08, 0.06));
                m = Mix(m, C(178, 186, 194), 0.70 * Sm(0.66, 0.76, Nz.F(x * 7 + 11, y * 9, 4, 4) + 0.22 * Sm(y0 + 0.035, y0 + 0.004, y))); o = m * (0.60 + 0.40 * Sm(y1 - 0.004, y1 - 0.030, y)); break;
            }
            case "lampU": case "lampL":
            {
                double y0 = n == "lampU" ? 0.987 : 0.805, y1 = n == "lampU" ? 1.088 : 0.912, e = Min(Min(ax - 0.477, 0.761 - ax), Min(y - y0 - 0.006, y1 - 0.006 - y)), cx = n == "lampU" ? 0.600 : 0.640; V3 g = Lens(p, x / (n == "lampU" ? 0.0180 : 0.0125), Sm(y0 + 0.05, y0, y), 1 - Sm(0.02, 0.10, Sqrt(Pow((ax - cx) * 0.7, 2) + Pow(y - (y0 + y1) / 2, 2))), n == "lampU" ? C(98, 101, 100) : C(112, 114, 112), n == "lampU" ? C(218, 218, 208) : C(196, 196, 188));
                if (n == "lampU") g = Mix(g, C(40, 41, 42), 0.75 * Line(ax - 0.690, 0.0022, s)); o = Mix(C(12, 12, 13), g, Sm(0.002 - s, 0.002 + s, e)); break;
            }
            case "turnU": case "turnL": { double y0 = n == "turnU" ? 0.987 : 0.805, e = Min(near - 0.004, 9); V3 g = Lens(p, y / 0.0130, Sm(y0 + 0.05, y0, y), brk, C(150, 72, 20), C(214, 126, 46)); o = Mix(C(20, 14, 10), g, Sm(-s, s, e)); break; }
            case "bumperTop": case "bumperTopR": { V3 k = Mix(C(20, 20, 22), C(52, 53, 56), 0.4 * brk); o = Mix(k, Rust(p, o, 0.4), Sm(-s, s, n == "bumperTop" ? 0.0 - 1 : -1)); if (n == "bumperTopR" && ax < 0.90 && y > 0.752) { double t = (z * 1.0) / 0.016; t -= Floor(t); o = Mix(o, o * 0.45, 0.6 * Line(t - 0.5, 0.16, 0.10)); } o = Mix(o, C(178, 186, 194), 0.45 * Sm(0.62, 0.74, Nz.F(x * 8, z * 14, 5, 4))); break; }
            case "bumperF": case "bumperR": { double yb = n == "bumperF" ? 0.692 : 0.690; o = o * (0.86 + 0.28 * Sm(0.60, 0.68, y)); o = Mix(o, Mix(C(18, 18, 20), C(46, 47, 50), 0.4 * brk), Sm(yb - s, yb + s, y)); o = Mix(o, C(22, 21, 21), 0.6 * Line(y - yb + 0.006, 0.003, 0.003)); if (n == "bumperR") { double k = Min(0.290 - ax, 0.692 - y); o = Mix(o, C(17, 17, 18), 0.9 * Sm(-s, s, k)); } o = Rust(p, o, 0.60); break; }
            case "apron": { o = Mix(o, C(4, 4, 5), 0.85 * Rect(ax, y, 0.470, 0.640, 0.520, 0.575, 0.004)); o = Slush(p, o, 0.48, 0.62, 0.35); break; }
            case "plateR.b": { double u = x / 0.300 + 0.5, v = (y - 0.597) / 0.150, k = 2.0; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(40, 52, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 12, 0.018)); o = Mix(o, C(52, 62, 88), 0.75 * Line(Min(Min(u, 1 - u) * k, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); break; }
            case "tail": o = TailLens(p, y, brk); o = Mix(o, C(14, 10, 10), 0.75 * Sm(0.0060, 0.0015, Min(Sub.LampT - y, y - Sub.LampB0))); break;
            case "fuel": { double r = q.Len; o = Mix(o, o * 0.80, 0.5 * Line(r - 0.050, 0.004, 0.004)); break; }
            case "neck": { double r = q.Len; o = r < 0.032 ? Mix(o, Tn("dark", 1.2), 0.6) : Mix(o, C(20, 20, 21), 0.6); if (r < 0.030) o = Mix(o, C(120, 120, 118), 0.5 * Line(q.x, 0.004, 0.002)); break; }
            // ---------------------------------------------------------- the wheel: a tall tyre with blocks, a silver cast wheel with six broad spokes
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 6, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.005 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5; const double R1 = 0.2450;
                if (r > R1)
                {
                    double t = a / (2 * PI) * 36; t -= Floor(t); o = Mix(o, Tn("rubber", 1.05), 0.50 * Exp(-Pow((rr - 0.305) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.272, 0.0030, 0.003)); o = Mix(o, C(9, 9, 10), 0.75 * Line(rr - 0.345, 0.0034, 0.003)); o = Mix(o, C(8, 8, 9), 0.85 * Line(t - 0.5 - 0.18 * Sin(r * 90), 0.11, 0.04) * Sm(0.350, 0.360, r)); o = Mix(o, Tn("rubber", 1.25), 0.40 * brk * Line(t - 0.72 - 0.18 * Sin(r * 90), 0.05, 0.04) * Sm(0.350, 0.360, r)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.010, r - R1)));
                    double edge = Sm(0.345, 0.390, rr + 0.080 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.27, 0.33, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.86 * edge, 0.75 * dots));
                }
                else
                {
                    // six spokes: each a wedge between two dark windows, a groove along its middle
                    double h = a / (2 * PI) * 6; h -= Floor(h); double off = Abs(h - 0.5) * 2 * PI * r / 6, half = 0.0285 + 0.080 * (r - 0.075), win = Min(off - half, Min(r - 0.082, 0.2130 - r)); double sh = 0.62 + 0.40 * Exp(-Pow((rr - 0.2360) / 0.0050, 2)) - 0.50 * Exp(-Pow((rr - 0.2230) / 0.0050, 2)) + 0.16 * Cos(a * 2 + 0.6) * Sm(0.02, 0.09, r) + 0.24 * m + 0.20 * Sm(0.010, 0.0, off - half + 0.012) * Sm(0.08, 0.10, r) * Sm(0.21, 0.19, r);
                    o = Easel.Tone(Alloy, sh); o = Mix(o, Easel.Tone(Alloy, 0.30), 0.55 * Line(off, 0.0045, 0.004) * In(r, 0.100, 0.190, 0.01)); o = Mix(o, Easel.Tone(Alloy, 1.25), 0.55 * brk * Line(win + 0.0030, 0.0022, s)); o = Mix(o, Mix(C(9, 9, 10), C(34, 32, 31), 0.5 * brk * Sm(0.02, 0.0, win)), Sm(-s, s, win));
                    if (r < 0.072) { double t2 = 0.78 + 0.35 * Exp(-Pow((r - 0.060) / 0.006, 2)) + 0.2 * m; o = Easel.Tone(Alloy, t2); o = Mix(o, C(20, 20, 21), 0.8 * Line(r - 0.0700, 0.0026, s)); o = Mix(o, C(26, 26, 28), 0.85 * (1 - Sm(0.030, 0.033, r))); }
                    o = Mix(o, C(74, 62, 52), 0.40 * Sm(0.54, 0.70, Nz.F(q.x * 16 + 7, q.y * 16, 5, 4))); o = Mix(o, C(190, 199, 207), 0.70 * Sm(0.64, 0.72, Nz.F(q.x * 9 + 1, q.y * 9, 12, 4) + 0.12 * (f - 0.5) + 0.10 * Sm(0.02, -0.14, q.y)));
                }
                break;
            }
            case "tread":
            {
                double a = Atan2(p.y, p.z) / (2 * PI) * 34, w = p.x / 0.112, t = a + 0.22 * Sin(w * 5.2), f = Nz.F(p.y * 60, p.z * 60, p.x * 60, 2); t -= Floor(t); double t2 = a + 0.5 + 0.22 * Sin(w * 5.2); t2 -= Floor(t2); double g = Abs(w) > 0.42 ? Line(t - 0.5, 0.13, 0.05) : Line(t2 - 0.5, 0.13, 0.05); g = Max(g, Max(Line(Abs(w) - 0.42, 0.05, 0.04), 0.9 * Line(w - 0.05 * Sin(a * 6.283), 0.045, 0.04))); o = Mix(o, C(7, 7, 8), 0.88 * g); o = Mix(o, Mix(C(150, 160, 170), C(204, 211, 218), f), 0.80 * g * Sm(0.44, 0.60, Nz.F(p.y * 5 + 2, p.z * 5, p.x * 12, 3)) + 0.35 * Sm(0.62, 0.72, f)); break;
            }
            case "wheelIn": return CadArt.Detail(c, i, o);
            case "mirrorB.b": { V3 g = Mix(C(66, 76, 88), C(158, 170, 182), Sm(-0.05, 0.05, (y - 1.362) + 0.4 * (ax - 1.010) + 0.05 * (brk - 0.5))); o = Mix(Tn("dark", 0.35), g, Sm(0.006, 0.009, near)); break; }
            case "mirrorIn.b": { V3 g = Mix(C(66, 74, 84), C(150, 160, 170), Sm(-0.05, 0.05, (y - 1.728) + 0.3 * x)); o = Mix(Tn("dark", 0.35), g, Sm(0.005, 0.008, near)); break; }
            // ---------------------------------------------------------- cabin
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"); V3 nn = c.N[i]; if (back && nn.z < -0.3) { o = Mix(o, o * 0.50, 0.70 * Line(p.y - 0.98, 0.005, 0.004)); break; }
                double w = back ? p.y : p.z, w0 = back ? front ? 0.945 : 0.925 : front ? -0.02 : -1.03, w1 = back ? front ? 1.345 : 1.310 : front ? 0.470 : -0.590, e = Min(0.640 - ax, Min(w - w0, w1 - w));
                // long pleats across the bench, a plain border round them
                double t = (w - w0) / 0.0410; t -= Floor(t); if (e > 0) { o = o * (1 + 0.22 * Line(t - 0.42, 0.16, 0.12)); o = Mix(o, o * 0.40, 0.85 * Line(t < 0.5 ? t : t - 1, 0.085, 0.07)); o = Mix(o, Tn("seat", 1.35), 0.45 * brk * Line(t - 0.34, 0.055, 0.05)); }
                o = Mix(o, o * 0.40, 0.75 * Line(e, 0.0040, 0.003)); o = Mix(o, Tn("seat", 1.35), 0.40 * brk * Line(e + 0.010, 0.0034, 0.002)); if (!back) o = Mix(o, C(16, 16, 18), 0.8 * Rect(Abs(ax - 0.17), w - w0, -1, 0.020, 0.0, 0.050, s)); break;
            }
            case "ceiling": { double t = (z + 3) / 0.62; t -= Floor(t); o = Mix(o, o * 0.62, 0.45 * Line(t - 0.5, 0.012, 0.012)); o = Mix(o, C(96, 90, 78), 0.30 * Sm(0.56, 0.74, Nz.F(x * 4, z * 4, 5, 4))); break; }
            case "sideIn": case "rearIn": o = Mix(o, C(96, 90, 78), 0.25 * Sm(0.56, 0.74, Nz.F(p.x * 5 + p.z * 4, y * 3, 5, 4))); break;
            case "floor": case "floorB": case "floorS": case "floorT":
            {
                o = o * (0.80 + 0.40 * Nz.F(p.x * 70, p.y * 70, p.z * 70, 2)); double t = x / (n == "floor" ? 0.030 : 0.060); t -= Floor(t); double k = n == "floor" ? Max(Rect(ax, z, 0.170, 0.780, 0.42, 0.95, 0.005), Rect(ax, z, 0.170, 0.780, -0.50, -0.20, 0.005)) : 0.7; o = Mix(o, o * 0.50, 0.65 * k * Line(t - 0.5, 0.14, 0.07)); o = Mix(o, C(122, 125, 129), (n == "floor" ? 0.32 : 0.36) * Sm(0.60, 0.74, Nz.F(x * 9, y * 9, z * 9, 4))); break;
            }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "dashTop": { double k = Rect(ax, z, 0.100, 0.680, 1.000, 1.050, s), t = x / 0.0155; t -= Floor(t); o = Mix(o, Mix(C(8, 8, 9), Tn("dashpad", 0.8), Line(t - 0.5, 0.20, 0.10)), 0.85 * k); break; }
            case "glove": { double k = Min(Min(x - 0.235, 0.680 - x), Min(y - 1.082, 1.236 - y)); o = Mix(o, C(9, 13, 19), 0.75 * (1 - Sm(0.0015, 0.0045, k))); o = Mix(o, Tn("dash", 1.35), 0.5 * brk * Line(k - 0.0085, 0.0024, s)); double g = Min(0.055 - Abs(x - 0.4575), Min(y - 1.200, 1.224 - y)); o = Mix(o, C(10, 14, 20), 0.85 * Sm(-s, s, g)); o = Mix(o, Tn("dash", 1.2), 0.7 * Rect(x, y, 0.410, 0.505, 1.2130, 1.2200, s)); break; }
            case "cardF": case "cardB":
            {
                // a dark hollow for the opener, a line round the lower part, a pocket
                double c0 = n == "cardF" ? 0.60 : -0.28, k = Min(Min(z - c0 + 0.42, c0 - z + 0.02), Min(y - 1.020, 1.085 - y)); o = Mix(o, o * 0.36, 0.80 * Line(y - 1.150, 0.0042, 0.003)); o = Mix(o, Tn("card", 1.35), 0.40 * brk * Line(y - 1.142, 0.0030, 0.002)); if (y > 1.155) break;
                o = Mix(o, o * 0.40, 0.7 * Sm(-0.008, -0.002, k)); o = Mix(o, C(17, 17, 19), Sm(-s, s, k)); { double h = Rect(z, y, c0 - 0.105, c0 - 0.030, 1.036, 1.068, s); o = Mix(o, Tn("bumper", 0.80), 0.9 * h); o = Mix(o, C(12, 12, 13), 0.8 * Rect(z, y, c0 - 0.098, c0 - 0.037, 1.036, 1.052, s)); }
                double e = Min(y - 0.620, 0.800 - y); o = Mix(o, o * 0.40, 0.75 * Line(e, 0.0040, 0.003) * In(z, c0 - 0.60, c0 + 0.10, 0.02)); o = Mix(o, C(120, 116, 110), 0.28 * Sm(0.74, 0.60, y) * Sm(0.50, 0.70, Nz.F(z * 8, y * 8, 5, 4))); break;
            }
            case "trimR": case "trimF": case "trimB": { o = Mix(o, o * 0.40, 0.75 * Line(y - 1.170, 0.0042, 0.003)); double e = Min(Min(z + 2.62, -2.18 - z), Min(y - 0.84, 1.12 - y)); o = Mix(o, o * 0.40, 0.75 * Line(e, 0.0040, 0.003)); break; }
            case "console.u": o = Mix(o, C(15, 15, 17), 0.85 * Rect(x, near, -0.010, 0.130, 0.030, 9, s)); break;
            case "tray.b": { double e = Min(0.100 - Abs(x - 0.020), 0.022 - Abs(y - 0.965)); o = Mix(o, o * 0.35, 0.8 * Line(e, 0.003, 0.002)); o = Mix(o, Tn("bumper", 0.7), 0.7 * Rect(Abs(x - 0.02), y, -1, 0.030, 0.972, 0.978, s)); break; }
            case "hub": { double r = q.Len; o = Mix(o, C(7, 7, 8), 0.7 * Line(r - 0.050, 0.0026, s)); o = Mix(o, C(150, 52, 36), 0.65 * brk * Rect(Abs(q.x), q.y, -1, 0.034, -0.0065, -0.0025, s)); break; }
            case "ring": o = o * (0.88 + 0.24 * Nz.F(p.x * 90, p.y * 90, p.z * 90, 2)); break;
            case "support": o = Mix(o, o * 0.4, 0.6 * Line(ax - 0.44, 0.006, 0.005)); break;
        }
        if (n.StartsWith("brake.") || n.StartsWith("park.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.8 + p.z * 0.6) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }
    static V3 TailLens(V3 p, double y, double brk)
    {
        bool clear = y > 1.050 && y < 1.140; V3 g = Lens(p, y / 0.0125, Sm(0.98, 0.93, y), brk, clear ? C(138, 134, 128) : Tn("tail", 0.62), clear ? C(202, 199, 190) : Tn("tail", 1.10)); return Mix(g, C(24, 8, 8), 0.85 * Max(Line(y - 1.050, 0.0030, 0.002), Line(y - 1.140, 0.0030, 0.002)));
    }
    static readonly List<V2> archF = Arch(Sub.arF), archR = Arch(Sub.arR);
    static List<V2> Arch(V2[] a) { var l = new List<V2>(); foreach (V2 p in a) if (p.y > 0.505) l.Add(p); return l; }

    static V3 Vent(V3 o, double x, double y, double x0, double x1, double y0, double y1, double s) { double k = Rect(x, y, x0, x1, y0, y1, s), t = (y - y0) / 0.0150, u = (x - x0) / ((x1 - x0) / 2.0); t -= Floor(t); o = Mix(o, C(10, 10, 11), 0.85 * Rect(x, y, x0 - 0.004, x1 + 0.004, y0 - 0.004, y1 + 0.004, 0.002)); V3 g = Mix(C(7, 7, 8), C(62, 62, 65), Line(t - 0.5, 0.19, 0.10)); g = Mix(g, C(70, 70, 73), 0.8 * Line(u - 1, 0.06, 0.04)); return Mix(o, g, k); }
    public const double SwY = 1.0980; public static readonly double[] SwX = { -0.1450, -0.0600, 0.0250 };
    /// <summary>The dashboard: grey from the left vent to the radio, the black window of the gauges in it; the rest is blue.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        if (y > 1.268) return o; o = Mix(o, C(8, 11, 16), 0.7 * Line(y - 1.268, 0.0036, 0.003)); if (y < 1.052) { o = Mix(o, C(8, 11, 16), 0.6 * Line(y - 1.012, 0.0030, 0.003)); if (x > -0.80 && x < -0.66 && y < 1.005) o = Mix(o, C(14, 15, 17), 0.9 * Rect(x, y, -0.775, -0.690, 0.972, 1.000, s)); return o; } o = Mix(o, C(8, 11, 16), 0.7 * Line(y - 1.052, 0.0036, 0.003));
        foreach (double e in new[] { -0.800, 0.075 }) o = Mix(o, C(8, 9, 12), 0.75 * Line(x - e, 0.0034, 0.003));
        // the window of the gauges
        { double k = Min(Min(x - Sub.PlX0, Sub.PlX1 - x), Min(y - Sub.PlY0, Sub.PlY1 - y)) + 0.012; o = Mix(o, o * 0.45, 0.7 * Sm(-0.012, 0.0, k)); o = Mix(o, C(11, 11, 12), Sm(-s, s, k)); }
        // left of it a square vent with the switches of the lamps below
        o = Vent(o, x, y, -0.765, -0.645, 1.158, 1.250, s); { double g = (x + 0.765) / 0.040; if (g > 0 && g < 3) { g -= Floor(g); o = Mix(o, Mix(C(104, 112, 120), C(138, 145, 152), brk), 0.9 * Rect(g, y, 0.06, 0.94, 1.100, 1.138, 0.003)); } }
        // the box behind its lid
        { double k = Min(Min(x - 0.247, 0.668 - x), Min(y - 1.094, 1.226 - y)); if (k > -0.004) { o = Mix(o, o * 0.45, 0.8 * (1 - Sm(0, 0.004, Abs(k)))); o = Mix(o, Mix(C(9, 10, 12), C(22, 24, 28), Sm(1.150, 1.094, y)), Sm(-s, s, k)); } }
        if (x > 0.090) { o = Vent(o, x, y, 0.105, 0.205, 1.180, 1.242, s); o = Mix(o, C(15, 16, 18), 0.9 * Rect(x, y, 0.105, 0.205, 1.100, 1.160, s)); o = Vent(o, x, y, 0.745, 0.790, 1.100, 1.240, s); return o; }
        if (x < -0.185) return o; { double k = Min(Min(x + 0.182, 0.062 - x), Min(y - 1.062, 1.256 - y)); o = Mix(o, o * 0.5, 0.7 * Line(k, 0.003, 0.002)); if (k < 0) return o; }
        // the radio with its rows of keys and a dark window
        { double k = Rect(x, y, -0.170, 0.050, 1.140, 1.246, s); o = Mix(o, Easel.Tone(Grey, 0.30 + 0.3 * (brk - 0.5)), 0.9 * k); if (k > 0.3) { o = Mix(o, Mix(C(20, 34, 32), C(44, 74, 66), brk), Rect(x, y, -0.135, 0.015, 1.2130, 1.2370, s)); foreach (double yy in new[] { 1.1590, 1.1890 }) { double g = (x + 0.135) / 0.0250; if (g > 0 && g < 6) { g -= Floor(g); o = Mix(o, Easel.Tone(Grey, 0.95), 0.9 * Rect(g, y, 0.12, 0.88, yy - 0.0085, yy + 0.0085, 0.0015)); } } foreach (double e in new[] { -0.153, 0.033 }) { double r = Sqrt((x - e) * (x - e) + (y - 1.1740) * (y - 1.1740)); o = Mix(o, C(20, 20, 22), 1 - Sm(0.0130 - s, 0.0130 + s, r)); o = Mix(o, Easel.Tone(Grey, 0.8), 1 - Sm(0.0085 - s, 0.0085 + s, r)); } } }
        foreach (double e in SwX) o = Mix(o, C(7, 7, 8), 0.95 * Rect(x, y, e - 0.0200, e + 0.0200, SwY - 0.0200, SwY + 0.0200, s)); return o;
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(212, 212, 206), dim = C(128, 129, 126), red = C(202, 66, 40), amber = C(222, 140, 52);
    /// <summary>The needles turn around the middle of their dials: this far to each side.</summary>
    public const double Reach = 128, ReachFuel = 62;
    static int DialTop => Unit.Of(200, 140); static int DialStep => Unit.Of(40, 20);
    static V3 Dial(int which, double x, double y, double R, double soft)
    {
        double r = Sqrt(x * x + y * y), a = Atan2(x, y) * 180 / PI; V3 o = Mix(C(15, 15, 16), C(10, 10, 11), Sm(0.2, 1.0, r / R));
        Action<double, int, double, double, double, V3> tick = (reach, parts, r0, r1, half, col) => { double k = Max(0, Min(parts, Round((a + reach) / (2 * reach) * parts))), at = (-reach + 2 * reach * k / parts) * PI / 180, d = Abs(x * Cos(at) - y * Sin(at)); if (x * Sin(at) + y * Cos(at) > 0) o = Mix(o, col, (1 - Sm(half - soft, half + soft, d)) * In(r, r0 * R, r1 * R, soft)); };
        if (which == 0 || which == 4)
        {
            tick(ReachFuel, 8, 0.74, 0.88, 0.0005, dim); tick(ReachFuel, 2, 0.64, 0.88, 0.0009, ink); if (which == 0) { o = Mix(o, red, Mid("E", x + 0.0165, y + 0.0030, 0.0060, 0.0009, soft)); o = Mix(o, ink, Mid("F", x - 0.0165, y + 0.0030, 0.0060, 0.0009, soft)); o = Mix(o, dim, Mid("FUEL", x, y + 0.0160, 0.0046, 0.0007, soft)); }
            else { o = Mix(o, dim, Mid("C", x + 0.0165, y + 0.0030, 0.0060, 0.0009, soft)); o = Mix(o, red, Mid("H", x - 0.0165, y + 0.0030, 0.0060, 0.0009, soft)); o = Mix(o, dim, Mid("TEMP", x, y + 0.0160, 0.0046, 0.0007, soft)); double b = -18 * PI / 180, d = Abs(x * Cos(b) - y * Sin(b)); o = Mix(o, amber, (x * Sin(b) + y * Cos(b) > 0 ? 1 : 0) * (1 - Sm(0.0007 - soft, 0.0007 + soft, d)) * In(r, 0, 0.74 * R, soft)); o = Mix(o, C(30, 30, 31), 1 - Sm(0.0032 - soft, 0.0032 + soft, r)); }
            return o;
        }
        if (which == 1)
        {
            tick(Reach, DialTop / DialStep * 4, 0.88, 0.95, 0.0006, dim); tick(Reach, DialTop / DialStep * 2, 0.84, 0.95, 0.0009, ink); tick(Reach, DialTop / DialStep, 0.80, 0.95, 0.0015, ink); for (int i = 0; i <= DialTop; i += DialStep) { double b = (-Reach + 2 * Reach * i / (double)DialTop) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - 0.0390 * Sin(b), y - 0.0390 * Cos(b) + 0.0040, 0.0084, 0.0012, soft)); }
            double bx = Rect(x, y, -0.0165, 0.0165, -0.0320, -0.0215, soft); o = Mix(o, dim, bx); o = Mix(o, C(9, 9, 10), Rect(x, y, -0.0158, 0.0158, -0.0313, -0.0222, soft)); string n = "214786"; for (int i = 0; i < 6; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.0125 - 0.0050 * i, y + 0.0294, 0.0056, 0.0008, soft)); return Mix(o, dim, Mid(Unit.Name, x, y - 0.0140, 0.0058, 0.0009, soft));
        }
        if (which == 2)
        {
            tick(Reach, 24, 0.87, 0.95, 0.0006, dim); tick(Reach, 12, 0.83, 0.95, 0.0009, ink); tick(Reach, 6, 0.79, 0.95, 0.0014, ink); if (a > Reach * 0.67 && a < Reach + 1) o = Mix(o, red, In(r, 0.885 * R, 0.955 * R, soft)); for (int i = 0; i <= 6; i++) { double b = (-Reach + 2 * Reach * i / 6.0) * PI / 180; o = Mix(o, i > 5 ? red : ink, Mid(i.ToString(), x - 0.0325 * Sin(b), y - 0.0325 * Cos(b) + 0.0042, 0.0084, 0.0012, soft)); } o = Mix(o, dim, Mid("RPM", x, y + 0.0235, 0.0052, 0.0008, soft)); return Mix(o, dim, Mid("X1000", x, y + 0.0310, 0.0040, 0.0006, soft));
        }
        { double an = Atan2(x, y) / (2 * PI) * 12, d = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0007; o = Mix(o, ink, (1 - Sm(hw - soft, hw + soft, d)) * In(r, (q ? 0.68 : 0.76) * R, 0.88 * R, soft)); } return o;
    }
    static V3 Panel(double x, double y, double soft)
    {
        double[][] all = { new[] { Sub.FuelX, Sub.FuelY, Sub.SmallR }, new[] { Sub.SpdX, Sub.BigY, Sub.BigR }, new[] { Sub.RevX, Sub.BigY, Sub.RevR }, new[] { Sub.ClockX, Sub.ClockY, Sub.ClockR }, new[] { Sub.TempX, Sub.TempY, Sub.SmallR } };
        foreach (int k in new[] { 1, 2, 3, 0, 4 }) { double dx = x - all[k][0], dy = y - all[k][1]; if (dx * dx + dy * dy < all[k][2] * all[k][2]) return Dial(k, dx, dy, all[k][2], soft); }
        V3 o = C(12, 12, 13); double gx = Sub.ClockX, gy = Sub.GearY; o = Mix(o, dim, Rect(x, y, gx - 0.0170, gx + 0.0170, gy - 0.0165, gy + 0.0165, soft)); o = Mix(o, C(9, 9, 10), Rect(x, y, gx - 0.0161, gx + 0.0161, gy - 0.0156, gy + 0.0156, soft)); return o;
    }
    static byte[] Gauges()
    {
        int w = Sub.DashW, h = Sub.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 14; o[i + 3] = 255; } double q = 1 / Sub.DashDpm; const int S = 2; int ph = (int)Round((Sub.PlY1 - Sub.PlY0) * Sub.DashDpm);
        Parallel.For(0, Min(h, ph + 2), j => { for (int i = 0; i < w; i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = Sub.PlX0 + (i + (a % S + 0.5) / S) * q, y = Sub.PlY1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0006; c = c + Panel(x + wb, y - wb, 0.00028); } c = c * (1.0 / (S * S)); double n = Nz.F(i * 0.05, j * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.12 * Sm(0.55, 0.78, n)); int k = (j * w + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } });
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 53); Easel.PngA(Path.Combine(folder, "sub_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "sub_lore_dash.png"), Sub.DashW, Sub.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "sub_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}