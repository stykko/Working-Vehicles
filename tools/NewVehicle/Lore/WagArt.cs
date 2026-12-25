using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple estate of 1982: worn ivory with a thin black strip along the sides, bright frames round the windows, an upright grille with lying bars,
/// round lamps on a ribbed panel, light wheels with a ring of slots; inside tan leather, a black dashboard and light wood. Everything small is drawn here. Metres of the model.
/// </summary>
static class WagArt
{
    static readonly V3[] Wood = Easel.R(58, 33, 17, 104, 64, 33, 146, 98, 56, 184, 140, 96), Black = Easel.R(15, 15, 16, 33, 33, 35, 56, 56, 59, 98, 98, 101), Alloy = Easel.R(56, 56, 58, 102, 102, 103, 148, 148, 147, 188, 188, 186);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v); double[] ivory = { 92, 86, 70, 148, 140, 118, 190, 181, 156, 222, 214, 193 }, tan = { 58, 37, 22, 106, 72, 45, 148, 106, 70, 184, 146, 108 }, chrome = { 48, 49, 52, 96, 98, 101, 146, 148, 150, 194, 196, 197 };
        a("paint", ivory); a("trunkface", ivory); a("hoodin", new double[] { 66, 62, 51, 112, 106, 90, 148, 141, 122, 186, 179, 160 }); a("bay", new double[] { 40, 38, 33, 74, 70, 61, 106, 101, 89, 150, 144, 130 }); a("bumper", chrome); a("chrome", chrome); a("trim", chrome); a("ribbed", new double[] { 24, 24, 23, 48, 48, 46, 74, 73, 70, 116, 115, 110 }); a("clad", new double[] { 14, 14, 15, 33, 33, 35, 54, 54, 57, 94, 95, 98 });
        a("amber", new double[] { 92, 40, 8, 164, 82, 20, 212, 124, 40, 232, 176, 108 }); a("gasket", new double[] { 11, 11, 12, 24, 24, 25, 40, 40, 42, 72, 73, 76 });
        a("seat", new double[] { 62, 42, 25, 114, 82, 52, 156, 118, 80, 190, 156, 118 }); a("vinyl", tan); a("card", tan); a("trimin", new double[] { 66, 46, 30, 118, 88, 60, 160, 126, 92, 194, 164, 132 }); a("gatein", new double[] { 60, 41, 26, 108, 78, 51, 148, 112, 78, 184, 152, 118 }); a("dash", new double[] { 16, 16, 17, 36, 36, 38, 60, 60, 63, 104, 104, 107 }); a("black", new double[] { 16, 16, 17, 35, 35, 37, 58, 58, 61, 100, 100, 103 });
        a("cloth", new double[] { 74, 67, 55, 124, 115, 98, 164, 154, 136, 194, 186, 170 }); a("carpet", new double[] { 38, 25, 16, 70, 48, 32, 100, 72, 50, 138, 108, 82 }); a("wheelrim", new double[] { 14, 14, 15, 32, 32, 34, 55, 55, 58, 96, 97, 100 }); a("cap", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 58, 96, 97, 98 });
        Action<string, double[]> h = (n, v) => Easel.how[n] = v;
        h("paint", new[] { 0.42, 0.18, 0.34, 0.55, 0.14, 0.13, 0.28, 0.66 }); h("trunkface", new[] { 0.42, 0.17, 0.34, 0.60, 0.12, 0.08, 0.28, 0.62 }); h("hoodin", new[] { 0.32, 0.18, 0.36, 0.40, 0, 0.09, 0.3, 0.6 }); h("chrome", new[] { 0.50, 0.12, 0.42, 0.4, 0.25, 0.006, 0, 0.6 }); h("ribbed", new[] { 0.36, 0.14, 0.34, 0.5, 0.1, 0.02, 0, 0.4 }); h("clad", new[] { 0.36, 0.14, 0.38, 0.60, 0.26, 0.04, 0.2, 0.75 }); h("amber", new[] { 0.44, 0.20, 0.30, 0.4, 0, 0.02, 0, 0.3 }); h("gasket", new[] { 0.34, 0.10, 0.34, 0.4, 0.1, 0.02, 0, 0.45 });
        h("card", new[] { 0.36, 0.22, 0.34, 0.60, 0.12, 0.08, 0.2, 0.55 }); h("trimin", new[] { 0.36, 0.20, 0.34, 0.60, 0.06, 0.10, 0.2, 0.45 }); h("gatein", new[] { 0.34, 0.20, 0.34, 0.60, 0.10, 0.09, 0.2, 0.5 }); h("cloth", new[] { 0.36, 0.16, 0.32, 0.60, 0.0, 0.10, 0.1, 0.3 }); h("seat", new[] { 0.36, 0.24, 0.32, 0.65, 0.18, 0.08, 0.2, 0.6 }); h("vinyl", new[] { 0.34, 0.22, 0.34, 0.65, 0.16, 0.08, 0.2, 0.55 }); h("dash", new[] { 0.38, 0.22, 0.32, 0.65, 0.18, 0.06, 0.2, 0.7 }); h("black", new[] { 0.36, 0.20, 0.32, 0.6, 0.16, 0.05, 0.2, 0.65 });
        Easel.AxF = Wag.AxF; Easel.AxR = Wag.AxR; Easel.HubY = Wag.HubY;
        // light on the shoulder, a soft crease under the strip, dark where the side turns in below
        Easel.Bands = p => p.y > Wag.Belt ? 0 : 0.08 * Exp(-Pow((p.y - 0.880) / 0.028, 2)) - 0.08 * Exp(-Pow((p.y - 0.735) / 0.020, 2)) + 0.06 * Exp(-Pow((p.y - 0.620) / 0.045, 2)) - 0.12 * Exp(-Pow((p.y - 0.405) / 0.030, 2));
        Easel.Base = Base; Easel.Detail = Detail;
    }

    static readonly HashSet<string> side = new HashSet<string> { "fenderUp", "fenderLow", "quarterUp", "quarterLow", "doorF", "doorB", "cornerUp", "cornerLow" };
    /// <summary>The middle of the thin strip along the side.</summary>
    static readonly Func<double, double> Strip = Cad.L(1.95, 0.757, 0.75, 0.770, -1.24, 0.783, -2.43, 0.768);
    static V3 Grain(V3 p, double t) { return Easel.Tone(Wood, t + 0.20 + 0.55 * (Nz.F(p.x * 5 + 3, p.y * 70, p.z * 70 + 2, 4) - 0.5)); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; switch (c.Name)
        {
            case "fenderLow": case "doorF": case "doorB": case "quarterLow": return p.y < 0.366 && p.z < 1.02 && p.z > -1.05 ? Easel.Tone(Easel.Ramps["clad"], t - 0.02) : o;
            case "jamb": case "jambT": case "sillR": return Easel.Tone(Easel.Ramps["paint"], t - 0.12);
            case "console": return p.z > 0.346 && p.y > 0.722 && p.y < 0.790 || p.z > -0.028 && p.z < 0.210 && p.y < 0.60 && Abs(p.x) < 0.088 && p.z < 0.032 ? Grain(p, t) : o;
            case "glove": return p.y > 0.812 ? Grain(p, t) : o;
            case "dash": return p.y < 0.846 && p.y > 0.812 && (p.x > 0.13 || p.x < -0.625) ? Grain(p, t) : p.y < 0.770 ? Easel.Tone(Easel.Ramps["vinyl"], t) : o;
            case "dashEnd": return p.y < 0.770 ? Easel.Tone(Easel.Ramps["vinyl"], t) : o;
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(60, 38, 28), C(118, 72, 48), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.85 * k); }
    static V3 Slush(V3 p, V3 o, double lo, double hi, double k) { return Mix(o, Mix(C(76, 68, 60), C(138, 133, 126), Nz.F(p.z * 9, p.y * 9, p.x * 9, 4)), k * Sm(hi, lo, p.y + 0.14 * (Nz.F(p.z * 6 + 2, p.y * 6, p.x * 6, 4) - 0.5))); }
    /// <summary>A lens with fine ribs, a bright middle and frost in its lower corner.</summary>
    static V3 Lens(V3 p, double t, double low, double brk, V3 dark, V3 lit) { t -= Floor(t); V3 g = Mix(dark, lit, 0.35 + 0.65 * brk); g = g * (1 - 0.20 * Line(t - 0.5, 0.14, 0.10)); return Mix(g, C(208, 214, 219), 0.70 * Sm(0.60, 0.74, Nz.F(p.x * 13 + 8, p.y * 13, p.z * 13, 3) + 0.28 * low)); }
    static V3 Pad(double brk, double k) { return Mix(C(19, 19, 21), C(56, 57, 60), 0.35 * brk + 0.35 * k); }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0040, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.92 + 0.5 * (brk - 0.5)); string n = c.Name;
        if (side.Contains(n))
        {
            // the thin black strip with a bright line in it, all along the car
            double d = y - Strip(p.z), k = 0.0125 - Abs(d); if (n == "fenderLow") k = Min(k, 1.900 - z); o = Mix(o, o * 0.55, 0.6 * Line(d + 0.0160, 0.0040, 0.004) * (k > -0.02 ? 1 : 0)); o = Mix(o, Pad(brk, Sm(-0.01, 0.01, d)), Sm(-s, s, k)); if (k > 0) o = Mix(o, bar, 0.85 * Line(d - 0.0042, 0.0026, s));
            if (n[0] == 'c') { return Rust(p, o, 0.25 * Sm(0.56, 0.46, y)); }
            if (n == "fenderLow" || n == "quarterLow")
            {
                double e = Poly(n == "fenderLow" ? archF : archR, z, y); if (y > 0.34 && e < 0.12) { o = Mix(o, o * 0.62, 0.55 * (1 - Sm(0.004, 0.018, e))); o = Mix(o, Tn("paint", 1.28), 0.55 * (0.3 + 0.7 * brk) * Line(e - 0.0230, 0.0050, 0.005)); o = Mix(o, o * 0.78, 0.55 * Line(e - 0.0420, 0.0120, 0.012)); o = Rust(p, o, 0.75 * (1 - Sm(0.01, 0.07, e))); } o = Rust(p, o, 0.35 * Sm(0.44, 0.37, y));
                if (n == "quarterLow") { double u = Abs(p.z + 2.007) - 0.086, v = Abs(p.y - 0.625) - 0.069, r = Max(u, v); o = Mix(o, o * 0.40, 0.70 * Line(r - 0.002, 0.0028, s)); }
            }
            if (n == "doorF" || n == "doorB")
            {
                bool f = n == "doorF"; double hz = (z - (f ? -0.149 : -1.108)) / 0.118, hy = (y - 0.846) / 0.026; o = Mix(o, o * 0.45, 0.70 * (1 - Sm(0.40, 1.0, hz * hz + hy * hy))); o = Rust(p, o, 0.40 * Sm(0.44, 0.37, y));
            }
            if (y < 0.372 && z < 1.02 && z > -1.05) { o = Mix(o, C(12, 12, 12), 0.7 * Line(y - 0.366, 0.0036, s)); o = Mix(o, bar, 0.55 * brk * Line(y - 0.3595, 0.0026, s)); }
            return Slush(p, o, 0.36, 0.52, 0.50);
        }
        switch (n)
        {
            case "sill": o = Mix(o, C(20, 20, 21), 0.6); break;
            // ---------------------------------------------------------- hood, cowl, roof
            case "hoodIn": { double d = Min(Abs((z - 1.48) * 0.72 - x * 0.62), Abs((z - 1.48) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.55, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("hoodin", 0.55), 0.50 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("hoodin", 1.0), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            case "cowl": { double t = x / 0.0185, k = In(near, 0.018, 0.075, 0.004) * In(ax, 0.250, 0.700, 0.004); t -= Floor(t); o = Mix(o, C(74, 74, 76), 0.75 * k * Line(t - 0.5, 0.20, 0.10)); o = Mix(o, C(8, 8, 9), 0.8 * k * Line(t, 0.18, 0.10)); break; }
            case "roof": o = Mix(o, C(122, 112, 94), 0.28 * Sm(0.56, 0.74, Nz.F(x * 5 + 2, z * 3.2, 5, 4))); break;
            case "header": case "pillarF": case "pillarR": case "lip": o = Rust(p, o, 0.25); break;
            case "doorFrame": case "quarterSide": o = Mix(o, o * 0.72, 0.30 * Sm(0.014, 0.003, near)); break;
            // ---------------------------------------------------------- the door behind
            case "gate":
            {
                double d = y - 0.770, k = 0.0130 - Abs(d); double r = Min(0.345 - ax - 0.10 * (0.757 - y), 0.757 - y); o = Mix(o, o * (0.62 + 0.30 * Sm(0.750, 0.600, y)), 0.85 * Sm(-s, 0.004, r)); o = Mix(o, o * 0.55, 0.7 * Line(r, 0.0040, 0.003)); o = Mix(o, Tn("paint", 1.28), 0.45 * brk * Line(r + 0.0070, 0.0030, 0.002));
                o = Slush(new V3(p.z, p.y, p.x), o, 0.60, 0.78, 0.45); o = Rust(p, o, 0.45 * Sm(0.63, 0.57, y)); o = Mix(o, Pad(brk, Sm(-0.01, 0.01, d)), Sm(-s, s, k)); if (k > 0) o = Mix(o, bar, 0.85 * Line(d - 0.0045, 0.0026, s)); break;
            }
            case "gateIn": { double e = Min(0.600 - ax, Min(y - 0.620, 0.900 - y)); o = Mix(o, o * 0.40, 0.8 * Line(e, 0.0042, 0.003)); o = Mix(o, Tn("gatein", 1.35), 0.4 * brk * Line(e - 0.008, 0.003, 0.002)); break; }
            // ---------------------------------------------------------- front
            case "grille":
            {
                double xs = Edge(y), u = Min(1, ax / xs), top = 0.905 - 0.040 * u * u, chrome = 0.846 - 0.028 * u * u, t = (y - 0.532) / 0.0212; t -= Floor(t); V3 m = Mix(C(9, 9, 10), C(28, 28, 30), brk); m = Mix(m, Tn("bumper", 0.66 + 0.45 * (brk - 0.5)), Line(t - 0.5, 0.17, 0.08)); m = Mix(m, Tn("bumper", 1.15), 0.6 * brk * Line(t - 0.62, 0.05, 0.05)); m = Mix(m, C(186, 193, 200), 0.65 * Sm(0.62, 0.74, Nz.F(x * 9 + 3, y * 9, 4, 4) + 0.22 * Sm(0.62, 0.53, y))); m = Mix(m, Tn("bumper", 1.0), Line(x, 0.0068, s)); m = Mix(m, C(8, 8, 9), 0.7 * Line(ax - 0.0100, 0.0022, s)); o = m;
                double k = Max(Max(Sm(chrome - s, chrome + s, y), Sm(xs - 0.020 - s, xs - 0.020 + s, ax)), 1 - Sm(0.5300 - s, 0.5300 + s, y)); V3 ch = Tn("bumper", 0.90 + 0.45 * (brk - 0.5) + 0.40 * Exp(-Pow((y - top + 0.012) / 0.008, 2)) - 0.34 * Exp(-Pow((y - chrome - 0.016) / 0.012, 2))); ch = Rust(p, ch, 0.6); o = Mix(o, ch, k); o = Mix(o, C(10, 10, 11), 0.85 * Line(Min(chrome - y, xs - 0.020 - ax) - 0.0024, 0.0030, 0.002)); break;
            }
            case "grilleTop": case "grilleSide": o = Mix(o, Tn("bumper", 1.10 + 0.3 * (brk - 0.5)), 0.45); break;
            case "lampP": { double t = y / 0.0118; t -= Floor(t); o = Mix(o, Tn("ribbed", 1.15), 0.55 * Line(t - 0.5, 0.16, 0.10)); o = Mix(o, C(10, 10, 10), 0.6 * Line(t, 0.12, 0.10)); o = Mix(o, bar, 0.75 * Line(y - 0.8120, 0.0040, s)); o = Mix(o, C(10, 10, 10), 0.8 * Line(y - 0.8050, 0.0026, s)); break; }
            case "lampA": case "lampB":
            {
                bool a = n == "lampA"; double R = a ? Wag.LampRa : Wag.LampRb, r = q.Len, t = q.x / 0.0135; if (r > R - 0.0125) { o = Tn("bumper", 0.80 + 0.45 * (brk - 0.5) + 0.35 * Sm(-0.6, 0.9, q.y / R)); o = Mix(o, C(14, 14, 15), 0.8 * Line(r - R + 0.0125, 0.0026, s)); break; }
                V3 g = Lens(p, t, Sm(-0.2 * R, -0.9 * R, q.y), 1 - Sm(0.25 * R, 0.95 * R, r), a ? C(112, 115, 113) : C(128, 104, 30), a ? C(216, 217, 208) : C(222, 194, 84)); g = Mix(g, a ? C(236, 236, 228) : C(238, 222, 140), 0.55 * (1 - Sm(0.08 * R, 0.24 * R, r))); double w = q.y / 0.030; w -= Floor(w); o = Mix(g, g * 0.72, 0.35 * Line(w - 0.5, 0.06, 0.05)); break;
            }
            case "turn": { double t = y / 0.0165; V3 g = Lens(p, t, Sm(0.66, 0.60, y), brk, C(158, 76, 18), C(222, 134, 46)); o = Mix(C(30, 18, 10), g, Sm(0.003 - s, 0.003 + s, near)); break; }
            case "tail":
            {
                double t = y / 0.0158; bool am = y > 0.690; V3 g = Lens(p, t, Sm(0.60, 0.545, y), brk, am ? C(150, 70, 18) : Tn("tail", 0.62), am ? C(214, 126, 46) : Tn("tail", 1.10)); g = Mix(g, g * 0.55, 0.5 * Line(t - Floor(t), 0.10, 0.08)); g = Mix(g, C(26, 9, 8), 0.85 * Line(y - 0.690, 0.0030, 0.002)); o = Mix(C(16, 11, 10), g, Sm(0.0045 - s, 0.0045 + s, Min(Wag.LampT - y, y - Wag.LampB))); break;
            }
            case "fog.b": o = Lens(p, x / 0.0110, 0.2, brk, C(112, 113, 112), C(196, 197, 192)); break;
            case "bumperTop": o = Pad(brk, 0.3); o = Mix(o, C(186, 193, 200), 0.45 * Sm(0.62, 0.74, Nz.F(x * 8, z * 14, 5, 4))); break;
            case "bumperTopR": if (ax > 0.86) o = Pad(brk, 0.3); o = Mix(o, C(186, 193, 200), 0.45 * Sm(0.62, 0.74, Nz.F(x * 8, z * 14, 5, 4))); break;
            case "bumperF": case "bumperR":
            {
                bool f = n == "bumperF"; double e = Sm(0.868 - s, 0.868 + s, ax), b1 = f ? 0.546 : 0.60, b0 = f ? 0.506 : 0.514; o = Rust(p, o, 0.55); o = Mix(o, o * 0.62, 0.55 * Sm(b0 + 0.016, b0, y)); if (y < 0.420) o = Mix(o, Tn("paint", 0.62), f ? 0.55 : 0.20);
                double k = Max(e, Max(Sm(b1 - s, b1 + s, y), Sm(b0 + s, b0 - s, y) * Sm((f ? 0.418 : 0.440) - s, (f ? 0.418 : 0.440) + s, y))); V3 pad = Pad(brk, Sm(0.44, 0.50, y)); double t = y / 0.0130; t -= Floor(t); if (ax > 0.868) pad = pad * (1 - 0.35 * Line(t - 0.5, 0.12, 0.10)); o = Mix(o, pad, k); break;
            }
            case "bumperEnd": case "bumperEndR": o = Pad(brk, 0.1); break;
            case "chin": o = Mix(o, o * 0.6, 0.6 * Sm(0.565, 0.583, y)); break;
            case "plateR.b": { double u = x / 0.306 + 0.5, v = (y - 0.564) / 0.152, k = 2.0; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(40, 52, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 11, 0.018)); o = Mix(o, C(52, 62, 88), 0.75 * Line(Min(Min(u, 1 - u) * k, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); break; }
            case "neck": { double r = q.Len; o = r < 0.032 ? Mix(o, Tn("dark", 1.2), 0.6) : Mix(o, C(20, 20, 21), 0.6); if (r < 0.030) o = Mix(o, C(120, 120, 118), 0.5 * Line(q.x, 0.004, 0.002)); break; }
            case "mirrorIn.b": case "wheelIn": case "tread": return CadArt.Detail(c, i, o);
            case "mirrorB.b": { V3 g = Mix(C(66, 76, 88), C(158, 170, 182), Sm(-0.05, 0.05, (y - 1.036) + 0.4 * (ax - 0.890) + 0.05 * (brk - 0.5))); o = Mix(Tn("dark", 0.35), g, Sm(0.006, 0.009, near)); break; }
            // ---------------------------------------------------------- the wheel: rubber with snow at its edge, a light disc with a ring of slots
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 6, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.005 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.2125)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.252) / 0.014, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.234, 0.0028, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.274, 0.0038, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.010, r - 0.2125)));
                    double edge = Sm(0.276, 0.316, rr + 0.070 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.235, 0.29, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots));
                }
                else
                {
                    double sh = 0.62 + 0.40 * Exp(-Pow((rr - 0.2075) / 0.0045, 2)) - 0.55 * Exp(-Pow((rr - 0.1985) / 0.0034, 2)) + 0.22 * Exp(-Pow((rr - 0.134) / 0.009, 2)) - 0.26 * Exp(-Pow((rr - 0.112) / 0.012, 2)) + 0.12 * Exp(-Pow((rr - 0.080) / 0.018, 2)) + 0.14 * Cos(a * 2 + 0.6) * Sm(0.02, 0.09, r) + 0.24 * m; o = Easel.Tone(Alloy, sh);
                    double h = a / (2 * PI) * 15; h -= Floor(h); double side = Abs(h - 0.5) * 2 * PI * r / 15, run = Max(0, Abs(r - 0.1635) - 0.0085), d = Sqrt(side * side + run * run); o = Mix(o, Easel.Tone(Alloy, 1.25), 0.55 * brk * Line(d - 0.0165, 0.0026, s)); o = Mix(o, C(11, 11, 12), 1 - Sm(0.0120 - s, 0.0120 + s, d));
                    double b5 = a / (2 * PI) * 5 + 0.25; b5 = (b5 - Floor(b5) - 0.5) * 2 * PI / 5; double bx = r * Cos(b5) - 0.0560, by = r * Sin(b5), e = Sqrt(bx * bx + by * by); o = Mix(o, C(18, 18, 19), 0.85 * (1 - Sm(0.0095, 0.0125, e))); o = Mix(o, Easel.Tone(Alloy, 0.9), 1 - Sm(0.0058 - s, 0.0058 + s, e));
                    o = Mix(o, C(18, 18, 19), 0.75 * Line(r - 0.0360, 0.0026, s)); o = Mix(o, C(74, 62, 52), 0.42 * Sm(0.52, 0.68, Nz.F(q.x * 16 + 7, q.y * 16, 5, 4))); o = Mix(o, C(190, 199, 207), 0.72 * Sm(0.64, 0.72, Nz.F(q.x * 9 + 1, q.y * 9, 12, 4) + 0.12 * (f - 0.5) + 0.10 * Sm(0.02, -0.14, q.y)));
                }
                break;
            }
            // ---------------------------------------------------------- inside: pleated leather
            case "seatF": case "seatR": case "backF": case "backR": case "headF": case "headR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"), head = n[0] == 'h'; double mid = head ? front ? 0.4175 : 0.365 : front ? 0.4175 : 0.3335, k = Abs(ax - mid); if (c.N[i].z < -0.3 && (back || head)) { o = Mix(o, Tn("vinyl", 0.60 + 0.3 * brk), 0.55); if (back) o = Mix(o, o * 0.50, 0.75 * Line(p.y - 0.62, 0.005, 0.004)); break; }
                o = Mix(o, Tn("seat", 1.15), 0.30 * Sm(0.56, 0.70, Nz.F(p.x * 5 + 3, p.y * 5, p.z * 5, 4))); if (head) { o = Mix(o, o * 0.45, 0.6 * Line(k - 0.098, 0.005, 0.004)); break; }
                double wide = front ? 0.172 : 0.205; if (k < wide) { double t = (ax - mid) / 0.0405 + 0.5; t -= Floor(t); o = o * (1 + 0.16 * Line(t - 0.42, 0.13, 0.12)); o = Mix(o, o * 0.34, 0.85 * Line(t < 0.5 ? t : t - 1, 0.075, 0.06)); }
                o = Mix(o, o * 0.32, 0.85 * Line(k - wide, 0.0044, 0.003)); o = Mix(o, Tn("seat", 1.35), 0.55 * (0.3 + 0.7 * brk) * Line(k - wide - 0.0090, 0.0034, 0.002));
                double w = back ? p.y - (front ? 0.880 : 0.850) : p.z - (front ? 0.130 : -0.755); if (k < wide + 0.004) { if (w > 0) o = Mix(o, Tn("seat", 0.62 + 0.3 * brk), 0.85); o = Mix(o, o * 0.35, 0.80 * Line(w, 0.0044, 0.003)); o = Mix(o, Tn("seat", 1.35), 0.45 * brk * Line(w - 0.0090, 0.0032, 0.002)); } break;
            }
            case "ceiling": { double t = (z + 3) / 0.62; t -= Floor(t); o = Mix(o, o * 0.70, 0.40 * Line(t - 0.5, 0.010, 0.010)); break; }
            case "floor": case "floorB": case "floorT":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double k = n == "floor" ? Max(Rect(ax, z, 0.165, 0.660, -0.080, 0.420, 0.004), Rect(ax, z, 0.165, 0.640, -0.640, -0.500, 0.004)) : 0, t = x / 0.030; t -= Floor(t); if (k > 0) { V3 m = Mix(C(46, 32, 22), C(88, 64, 45), 0.35 + 0.5 * brk) * (1 - 0.40 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(126, 122, 118), 0.50 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } break;
            }
            case "dash": o = Dash(x, y + 0.002, s, brk, o); break;
            case "dashTop": { double k = Rect(ax, z, 0.445, 0.690, 0.540, 0.650, s), t = z / 0.0125; t -= Floor(t); o = Mix(o, Mix(C(8, 8, 9), Tn("dash", 0.8), Line(t - 0.5, 0.20, 0.10)), 0.85 * k); break; }
            case "glove": { double k = Min(Min(x - 0.180, 0.640 - x), Min(y - 0.778, 0.841 - y)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0015, 0.0045, k))); o = Mix(o, C(9, 9, 10), 0.75 * Line(y - 0.8120, 0.0024, s)); break; }
            case "cardF": case "cardB":
            {
                // a black box with the opener, the padded middle with its seam, a pocket below
                bool f = n == "cardF"; double c0 = f ? 0.100 : -0.700, hx = (z - (f ? 0.300 : -0.440)) / 0.070, hy = (y - 0.845) / 0.018; { double k = Rect(hx, hy, -1, 1, -1, 1, 0.05); o = Mix(o, C(20, 20, 21), 0.92 * k); o = Mix(o, bar, k * Rect(hx, hy, -0.75, 0.35, -0.38, 0.30, 0.06)); }
                o = Mix(o, o * 0.50, 0.65 * Line(y - 0.905, 0.0040, 0.003)); o = Mix(o, Tn("card", 1.35), 0.40 * brk * Line(y - 0.9130, 0.0028, 0.002)); double e = 0.780 - 0.075 * Sm(0.08, 0.42, Abs(z - c0)); o = Mix(o, o * 0.45, 0.70 * Line(y - e, 0.0042, 0.003)); o = Mix(o, Tn("card", 1.35), 0.45 * brk * Line(y - e - 0.0085, 0.0030, 0.002));
                double top = f ? 0.565 : 0.540; o = Mix(o, o * 0.40, 0.75 * Line(y - top, 0.0044, 0.003) * In(z, c0 - 0.34, c0 + 0.38, 0.01)); o = Mix(o, Tn("card", 1.35), 0.45 * brk * Line(y - top + 0.0085, 0.0030, 0.002) * In(z, c0 - 0.34, c0 + 0.38, 0.01)); o = Mix(o, o * 0.72, 0.6 * Sm(0.465, 0.400, y)); break;
            }
            case "trimR": { o = Mix(o, o * 0.55, 0.65 * Line(y - 0.800, 0.0040, 0.003)); break; }
            case "console":
            {
                double t = x / 0.0230; if ((p.z + 0.09) > 0.436 - 0.001 && p.y > 0.700)
                {
                    // wood from the dashboard down: three switches (the mod puts its own on them), a row of buttons
                    o = Mix(o, C(14, 12, 11), 0.8 * Line(y - 0.7225, 0.0030, s)); foreach (double e in new[] { -0.070, 0, 0.070 }) o = Mix(o, C(14, 14, 15), 0.92 * Rect(x, y, e - 0.0170, e + 0.0170, 0.7980, 0.8320, s));
                    t = (x + 0.066) / 0.0190; double k = Rect(x, y, -0.066, 0.029, 0.7480, 0.7640, s), g = t - Floor(t); o = Mix(o, Mix(C(16, 16, 17), C(70, 71, 74), 0.6 * Line(g - 0.5, 0.16, 0.10) * Line(y - 0.7560, 0.0032, 0.002)), k); o = Mix(o, C(14, 13, 12), 0.75 * k * Line(g < 0.5 ? g : g - 1, 0.06, 0.04)); o = Mix(o, C(16, 16, 17), 0.92 * Rect(x, y, 0.052, 0.078, 0.7400, 0.7800, s)); o = Mix(o, C(168, 46, 32), 0.85 * Rect(x, y, 0.056, 0.074, 0.7640, 0.7760, s)); break;
                }
                if ((p.z + 0.09) > 0.350)
                {
                    // the radio, a bright strip and the ashtray
                    double k = Rect(x, y, -0.090, 0.090, 0.6400, 0.7000, s); o = Mix(o, C(13, 13, 14), 0.95 * k); if (k > 0.3) { o = Mix(o, Mix(C(70, 84, 66), C(116, 134, 104), brk), Rect(x, y, -0.052, 0.052, 0.6640, 0.6790, s)); foreach (double yy in new[] { 0.6890, 0.6510 }) { double g = (x + 0.080) / 0.0200; g -= Floor(g); if (x > -0.080 && x < 0.080) o = Mix(o, C(92, 92, 94), 0.8 * Rect(g, y, 0.16, 0.84, yy - 0.0042, yy + 0.0042, 0.0012)); } foreach (double e in new[] { -0.071, 0.071 }) { double r = Sqrt((x - e) * (x - e) + (y - 0.6710) * (y - 0.6710)); o = Mix(o, C(118, 118, 120), 1 - Sm(0.0072 - s, 0.0072 + s, r)); o = Mix(o, C(26, 26, 27), 1 - Sm(0.0048 - s, 0.0048 + s, r)); } }
                    o = Mix(o, Tn("trim", 1.15), 0.80 * Rect(x, y, -0.090, 0.090, 0.6260, 0.6340, s)); o = Mix(o, o * 0.45, 0.75 * Line(Max(ax - 0.090, Abs(y - 0.595) - 0.022), 0.0030, 0.002)); break;
                }
                if ((p.z + 0.09) > 0.045 && ax < 0.110)
                {
                    double k = Rect(ax, z + 0.09, -1, 0.086, 0.064, 0.298, s); o = Mix(o, C(12, 11, 10), 0.8 * Line(Min(0.088 - ax, Min(z + 0.09 - 0.062, 0.300 - z - 0.09)), 0.0030, s)); double g = Rect(ax, z + 0.09, -1, 0.026, 0.130, 0.262, s); o = Mix(o, C(14, 14, 15), 0.95 * g); o = Mix(o, C(5, 5, 6), 0.9 * Rect(x, z + 0.09, -0.006, 0.006, 0.140, 0.252, s)); for (int e = 0; e < 5; e++) o = Mix(o, C(178, 174, 160), 0.8 * Rect(x, z + 0.09, 0.0125, 0.0190, 0.1530 + 0.0220 * e, 0.1590 + 0.0220 * e, s)); foreach (double e in new[] { -0.052, 0, 0.052 }) o = Mix(o, C(15, 15, 16), 0.92 * Rect(x, z + 0.09, e - 0.0140, e + 0.0140, 0.080, 0.108, s)); break;
                }
                if ((p.z + 0.09) < -0.05) { o = Mix(o, o * 0.45, 0.70 * Line(ax - 0.092, 0.0036, 0.003)); o = Mix(o, Tn("vinyl", 1.35), 0.4 * brk * Line(ax - 0.0845, 0.0028, 0.002)); }
                break;
            }
            case "hub.f": { double r = Sqrt(q.x * q.x + q.y * q.y); double cx = (c.S.X0 + c.S.X1) / 2, cy = (c.S.Y0 + c.S.Y1) / 2, u = q.x - cx, v = q.y - cy; o = Mix(o, C(8, 8, 9), 0.75 * Line(v - 0.004, 0.0022, s) * Sm(0.034, 0.038, Abs(u))); r = Sqrt(u * u + v * v); o = Mix(o, C(8, 8, 9), 0.80 * Line(r - 0.0310, 0.0024, s)); o = Mix(o, Tn("wheelrim", 1.25), 0.45 * brk * Line(r - 0.0265, 0.0022, s)); o = Mix(o, C(8, 8, 9), 0.6 * Line(Min(0.092 - Abs(u), 0.046 - Abs(v)), 0.0020, s)); break; }
            case "ring": o = o * (0.88 + 0.24 * Nz.F(p.x * 90, p.y * 90, p.z * 90, 2)); break;
        }
        if (n.StartsWith("handleF.r") || n.StartsWith("handleB.r")) { o = Mix(o, C(24, 23, 22), 0.85 * Line(y - 0.836, 0.0045, s)); }
        else if (n.StartsWith("brake.") || n.StartsWith("park.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.8 + p.z * 0.6) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }
    /// <summary>Half the width of the grille.</summary>
    static readonly Func<double, double> Edge = Cad.L(0.50, 0.325, 0.80, 0.363, 0.865, 0.370);
    static readonly List<V2> archF = Arch(Wag.arF), archR = Arch(Wag.arR);
    static List<V2> Arch(V2[] a) { var l = new List<V2>(); foreach (V2 p in a) if (p.y > 0.31) l.Add(p); return l; }

    /// <summary>A round vent: a ring and four thin blades in a dark hole.</summary>
    static V3 Vent(V3 o, double x, double y, double x0, double y0, double R, double s) { double u = x - x0, v = y - y0, r = Sqrt(u * u + v * v); if (r > R + 0.008) return o; o = Mix(o, C(9, 9, 10), 1 - Sm(R - s, R + s, r)); o = Mix(o, C(66, 66, 69), 0.8 * (Line(u, 0.0022, s) + Line(v, 0.0022, s)) * (1 - Sm(R * 0.85, R * 0.9, r))); o = Mix(o, C(70, 70, 73), 1 - Sm(0.0075 - s, 0.0075 + s, r)); o = Mix(o, C(150, 151, 153), 0.85 * Line(r - R + 0.0025, 0.0016, s)); return Mix(o, C(9, 9, 10), 0.6 * Line(r - R - 0.0020, 0.0024, 0.002)); }
    /// <summary>The dashboard from door to door: black with round vents and the panel of the gauges, under it a strip of light wood on both sides.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        if (y > 0.945) return o;
        if (y > 0.8535)
        {
            if (x > -0.622 && x < -0.148) { double k = Rect(x, y, Wag.PlX0 - 0.004, Wag.PlX1 + 0.004, Wag.PlY0, Wag.PlY1 + 0.005, s); o = Mix(o, C(9, 9, 10), 0.9 * k); return Mix(o, Tn("dark", 1.1), 0.5 * brk * Line(Max(Abs(x + 0.385) - 0.2135, Abs(y - 0.898) - 0.040), 0.0024, s)); }
            foreach (double e in new[] { -0.705, -0.068, 0.068, 0.722 }) o = Vent(o, x, y, e, 0.8970, 0.0345, s); if (x > 0.15 && x < 0.64) o = Mix(o, Tn("dash", 1.15), 0.30 * brk * Line(y - 0.915, 0.006, 0.006)); return o;
        }
        if (y > 0.7755)
        {
            if (x > 0.13 || x < -0.625) { o = Mix(o, C(9, 9, 10), 0.75 * Line(y - 0.8140, 0.0024, s)); o = Mix(o, C(9, 9, 10), 0.6 * Line(y - 0.8475, 0.0024, s)); }
            // the round switch of the lamps, the lock of the ignition
            { double d = Sqrt(Pow(x + 0.655, 2) + Pow(y - 0.796, 2)); o = Mix(o, C(10, 10, 11), 1 - Sm(0.0185 - s, 0.0185 + s, d)); o = Mix(o, C(84, 84, 86), 0.8 * Line(d - 0.0150, 0.0014, s)); o = Mix(o, C(206, 110, 40), 0.8 * Rect(x, y, -0.6572, -0.6528, 0.7960, 0.8080, s)); }
            { double d = Sqrt(Pow(x + 0.205, 2) + Pow(y - 0.812, 2)); o = Mix(o, C(10, 10, 11), 1 - Sm(0.0200 - s, 0.0200 + s, d)); o = Mix(o, Tn("trim", 0.9), 0.9 * Line(d - 0.0145, 0.0022, s)); } return o;
        }
        return o;
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(208, 205, 192), dim = C(126, 124, 116), red = C(192, 60, 40), amber = C(206, 140, 58);
    /// <summary>The needles turn around the middle of their dials: this far to each side.</summary>
    public const double Reach = 128, ReachFuel = 58; const int Top = 140;
    public const double ClockY = -0.0188, ClockR = 0.0122;
    static int DialTop => Unit.Of(200, 140); static int DialStep => Unit.Of(40, 20);
    static V3 Dial(int which, double x, double y, double soft)
    {
        double r = Sqrt(x * x + y * y), a = Atan2(x, y) * 180 / PI; V3 o = Mix(C(17, 17, 18), C(11, 11, 12), Sm(0.2, 1.0, r / Wag.DialR)); o = Mix(o, C(64, 64, 66), 0.9 * Line(r - Wag.DialR + 0.0006, 0.0006, soft));
        Action<double, int, double, double, double, V3> tick = (reach, parts, r0, r1, half, col) => { double k = Max(0, Min(parts, Round((a + reach) / (2 * reach) * parts))), at = (-reach + 2 * reach * k / parts) * PI / 180, d = Abs(x * Cos(at) - y * Sin(at)); if (x * Sin(at) + y * Cos(at) > 0) o = Mix(o, col, (1 - Sm(half - soft, half + soft, d)) * In(r, r0, r1, soft)); };
        if (which == 0)
        {
            // fuel over the top; below, two small scales that only decorate
            tick(ReachFuel, 8, 0.0290, 0.0325, 0.0005, dim); tick(ReachFuel, 2, 0.0272, 0.0325, 0.0010, ink); if (Abs(a) < ReachFuel + 1) o = Mix(o, a < -ReachFuel * 0.70 ? red : ink * 0.9, 1 - Sm(0.0006 - soft, 0.0006 + soft, Abs(r - 0.0325)));
            o = Mix(o, red, Mid("E", x + 0.0185, y - 0.0085, 0.0062, 0.0009, soft)); o = Mix(o, ink, Mid("F", x - 0.0185, y - 0.0085, 0.0062, 0.0009, soft)); foreach (double e in new[] { -0.0155, 0.0155 }) { double dx = x - e, dy = y + 0.0165, q = Sqrt(dx * dx + dy * dy), b = Atan2(dx, dy) * 180 / PI; o = Mix(o, dim, (1 - Sm(0.0005 - soft, 0.0005 + soft, Abs(q - 0.0085))) * (Abs(b) < 75 ? 1 : 0)); double g = Round(b / 37.5) * 37.5 * PI / 180; if (Abs(b) < 80) o = Mix(o, dim, (1 - Sm(0.0004 - soft, 0.0004 + soft, Abs(dx * Cos(g) - dy * Sin(g)))) * In(q, 0.0062, 0.0085, soft)); } o = Mix(o, dim, Mid("C", x + 0.0155, y + 0.0185, 0.0040, 0.0006, soft)); return Mix(o, dim, Mid("OIL", x - 0.0155, y + 0.0185, 0.0036, 0.0006, soft));
        }
        if (which == 1)
        {
            tick(Reach, DialTop / DialStep * 4, 0.0298, 0.0328, 0.0005, dim); tick(Reach, DialTop / DialStep * 2, 0.0288, 0.0328, 0.0007, ink); tick(Reach, DialTop / DialStep, 0.0276, 0.0328, 0.0010, ink); for (int i = 0; i <= DialTop; i += DialStep) { double b = (-Reach + 2 * Reach * i / (double)DialTop) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - 0.0222 * Sin(b), y - 0.0222 * Cos(b) + 0.0026, 0.0052, 0.0008, soft)); }
            o = Mix(o, amber, 0.75 * (1 - Sm(0.0005 - soft, 0.0005 + soft, Abs(r - 0.0163))) * (Abs(a) < Reach ? 1 : 0)); double bx = Rect(x, y, -0.0115, 0.0115, -0.0210, -0.0135, soft); o = Mix(o, dim, bx); o = Mix(o, C(9, 9, 10), Rect(x, y, -0.0109, 0.0109, -0.0204, -0.0141, soft)); string n = "214870"; for (int i = 0; i < 6; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.0088 - 0.0035 * i, y + 0.0193, 0.0040, 0.0006, soft)); return Mix(o, dim, Mid(Unit.Name, x, y - 0.0085, 0.0042, 0.0006, soft));
        }
        tick(Reach, 20, 0.0298, 0.0328, 0.0005, dim); tick(Reach, 10, 0.0288, 0.0328, 0.0007, ink); tick(Reach, 5, 0.0276, 0.0328, 0.0010, ink); if (a > Reach * 0.60 && a < Reach + 1) o = Mix(o, red, In(r, 0.0300, 0.0328, soft)); for (int i = 0; i <= 5; i++) { double b = (-Reach + 2 * Reach * i / 5.0) * PI / 180; o = Mix(o, i > 4 ? red : ink, Mid(i.ToString(), x - 0.0225 * Sin(b), y - 0.0225 * Cos(b) + 0.0028, 0.0056, 0.0008, soft)); }
        // a small clock below: the mod puts its hands on it
        { double cy = y - ClockY, cr = Sqrt(x * x + cy * cy), an = Atan2(x, cy) / (2 * PI) * 12, d = Abs(an - Round(an)) * cr * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; o = Mix(o, C(9, 9, 10), 1 - Sm(ClockR - soft, ClockR + soft, cr)); o = Mix(o, dim, 1 - Sm(0.0004 - soft, 0.0004 + soft, Abs(cr - ClockR))); double hw = q ? 0.0007 : 0.0004; o = Mix(o, ink, (1 - Sm(hw - soft, hw + soft, d)) * In(cr, q ? 0.0088 : 0.0098, 0.0114, soft)); }
        return o;
    }
    static V3 Panel(double x, double y, double soft)
    {
        for (int k = 0; k < 3; k++) { double dx = x - Wag.DialX[k], dy = y - Wag.DialY; if (dx * dx + dy * dy < Wag.DialR * Wag.DialR) return Dial(k, dx, dy, soft); }
        V3 o = C(20, 20, 21); double m = (Wag.DialX[1] + Wag.DialX[2]) / 2, l = (Wag.DialX[0] + Wag.DialX[1]) / 2;
        // right of the speed an empty box: the mod shows the gear there; on the left four small lamps
        o = Mix(o, dim, Rect(x, y, m - 0.0150, m + 0.0150, Wag.DialY - 0.0165, Wag.DialY + 0.0165, soft)); o = Mix(o, C(9, 9, 10), Rect(x, y, m - 0.0142, m + 0.0142, Wag.DialY - 0.0157, Wag.DialY + 0.0157, soft)); for (int k = 0; k < 4; k++) o = Mix(o, k == 0 ? red * 0.55 : k == 1 ? amber * 0.55 : C(48, 60, 48), Rect(x, y, l - 0.0065, l + 0.0065, Wag.DialY + 0.0165 - 0.0115 * k - 0.0035, Wag.DialY + 0.0165 - 0.0115 * k + 0.0035, soft)); return o;
    }
    static byte[] Gauges()
    {
        int w = Wag.DashW, h = Wag.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 14; o[i + 3] = 255; } double q = 1 / Wag.DashDpm; const int S = 2; int ph = (int)Round((Wag.PlY1 - Wag.PlY0) * Wag.DashDpm);
        Parallel.For(0, Min(h, ph + 2), j => { for (int i = 0; i < w; i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = Wag.PlX0 + (i + (a % S + 0.5) / S) * q, y = Wag.PlY1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0006; c = c + Panel(x + wb, y - wb, 0.00026); } c = c * (1.0 / (S * S)); double n = Nz.F(i * 0.05, j * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.12 * Sm(0.55, 0.78, n)); int k = (j * w + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } });
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 29); Easel.PngA(Path.Combine(folder, "wag_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "wag_lore_dash.png"), Wag.DashW, Wag.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "wag_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}
