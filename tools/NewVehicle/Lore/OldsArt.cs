using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple sedan of 1961: worn silver over red primer that shows on the roof and on the lid of the trunk, a grey cabin with
/// dark blue bands. Everything small is drawn here: strips, grille, lamps, plates, dashboard, door cards. Metres of the model.
/// </summary>
static class OldsArt
{
    static readonly V3[] Primer = Easel.R(88, 52, 48, 138, 87, 81, 168, 116, 108, 194, 152, 144), Navy = Easel.R(13, 16, 23, 27, 32, 44, 46, 53, 68, 86, 94, 108), Pale = Easel.R(96, 96, 94, 144, 144, 141, 180, 180, 176, 204, 204, 200), Panel = Easel.R(34, 36, 39, 70, 73, 77, 104, 108, 112, 146, 150, 153);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        a("paint", new double[] { 54, 57, 62, 106, 111, 117, 149, 155, 161, 192, 197, 201 }); a("roof", new double[] { 56, 59, 63, 108, 112, 117, 150, 155, 160, 192, 196, 199 }); a("trunkface", new double[] { 40, 42, 45, 82, 85, 89, 126, 129, 132, 174, 177, 179 });
        a("trim", new double[] { 50, 53, 58, 97, 102, 108, 142, 147, 152, 188, 192, 195 }); a("seat", new double[] { 36, 34, 34, 76, 73, 71, 110, 106, 103, 146, 142, 138 }); a("vinyl", new double[] { 33, 33, 34, 68, 68, 70, 101, 101, 102, 140, 140, 140 });
        a("card", new double[] { 40, 43, 48, 82, 87, 94, 120, 126, 133, 160, 165, 171 }); a("dash", new double[] { 19, 21, 24, 40, 43, 48, 65, 69, 75, 108, 112, 118 }); a("cloth", new double[] { 40, 40, 42, 77, 78, 81, 107, 108, 111, 136, 137, 140 }); a("carpet", new double[] { 24, 21, 19, 46, 41, 37, 68, 62, 56, 96, 90, 84 });
        Easel.how["paint"] = new[] { 0.38, 0.20, 0.30, 0.60, 0.16, 0.15, 0.22, 0.62 }; Easel.how["roof"] = new[] { 0.40, 0.16, 0.28, 0.50, 0.10, 0.12, 0.2, 0.65 }; Easel.how["trunkface"] = new[] { 0.36, 0.14, 0.34, 0.70, 0.12, 0.05, 0.3, 0.6 };
        Easel.how["card"] = new[] { 0.36, 0.20, 0.32, 0.60, 0.10, 0.09, 0.2, 0.5 }; Easel.how["cloth"] = new[] { 0.36, 0.16, 0.32, 0.60, 0.0, 0.10, 0.1, 0.3 }; Easel.how["seat"] = new[] { 0.32, 0.24, 0.30, 0.65, 0.16, 0.09, 0.2, 0.45 };
        Easel.AxF = Olds.AxF; Easel.AxR = Olds.AxR; Easel.HubY = Olds.HubY;
        // light on the shoulder, dark under both folds
        Easel.Bands = p => { double u = p.y - Olds.Up(p.z), l = p.y - Olds.Lo(p.z); return u > 0 ? 0.10 : -0.16 * Exp(-Pow((u + 0.018) / 0.030, 2)) + 0.12 * Exp(-Pow((l - 0.075) / 0.040, 2)) + (p.z < 1.25 ? 0.10 * Exp(-Pow((l + 0.022) / 0.024, 2)) : 0) - 0.14 * Exp(-Pow((p.y - 0.42) / 0.075, 2)); };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    // ------------------------------------------------------------------ where the paint came off: x, z, half its width, half its length
    static readonly double[][] roofSpots = { new[] { -0.50, 0.12, 0.22, 0.17 }, new[] { 0.56, 0.18, 0.13, 0.09 }, new[] { -0.50, -1.00, 0.27, 0.32 }, new[] { 0.14, -1.02, 0.23, 0.22 }, new[] { 0.60, -0.82, 0.13, 0.50 } }, lidSpots = { new[] { 0.57, -2.12, 0.19, 0.29 }, new[] { -0.655, -2.20, 0.11, 0.37 }, new[] { 0.27, -2.925, 0.016, 0.075 } };
    /// <summary>More than 0 inside a patch; its border is ragged.</summary>
    static double Spot(double[][] l, double x, double z) { double best = -9; foreach (var e in l) best = Max(best, 1 - Pow(Pow(Abs(x - e[0]) / e[2], 2.6) + Pow(Abs(z - e[1]) / e[3], 2.6), 1 / 2.6)); return best + 1.15 * (Nz.F(x * 5 + 2, z * 5, 3, 4) - 0.5) + 0.40 * (Nz.F(x * 24, z * 24 + 5, 8, 3) - 0.5); }

    /// <summary>The bright line on a door card climbs over the middle of the door.</summary>
    static double Moulding(double z, bool front) { double a = front ? -0.100 : -0.880, b = front ? -0.020 : -0.835, c = front ? 0.230 : -0.590, d = front ? 0.310 : -0.545; return 0.866 + 0.062 * (z < c ? Sm(a, b, z) : 1 - Sm(c, d, z)); }
    /// <summary>The pale insert in its middle: more than 0 inside.</summary>
    static double Insert(double z, double y, bool front) { double top = front ? 0.862 : 0.880, low = front ? 0.585 : 0.345, t = (y - low) / (top - low), a = front ? -0.085 + 0.060 * t : -0.890 + 0.070 * t, b = front ? 0.190 - 0.010 * t : -0.620 - 0.012 * t; return Min(Min(z - a, b - z), Min(y - low, top - y)); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; string n = c.Name;
        switch (n)
        {
            case "roof": return Mix(o, Easel.Tone(Primer, t + 0.12), Sm(-0.03, 0.06, Spot(roofSpots, p.x, p.z)));
            case "trunk": return Mix(o, Easel.Tone(Primer, t + 0.12), Sm(-0.03, 0.06, Spot(lidSpots, p.x, p.z)));
            case "shelf": return c.Of == "body" ? o : Easel.Tone(Navy, t + 0.10);
            case "dashTop": case "dashEnd": case "kick": return Easel.Tone(Navy, t + 0.10);
            case "dash": return p.y > 0.9575 ? Easel.Tone(Navy, t + 0.10) : p.y < 0.878 && p.y > 0.774 ? Easel.Tone(Panel, t) : o;
            case "glove": return Easel.Tone(Panel, t + 0.05);
            case "column": case "hubB": return Easel.Tone(Easel.Ramps["wheelrim"], t + 0.08);
            case "firewall": return Easel.Tone(Easel.Ramps["paint"], t - 0.10);
            case "cardF": case "cardB": { bool f = n == "cardF"; if (p.y > Moulding(p.z, f) || f && p.y < 0.585) return Easel.Tone(Navy, t + 0.06); return Insert(p.z, p.y, f) > 0 ? Easel.Tone(Pale, t + 0.10) : o; }
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(58, 37, 30), C(114, 70, 48), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.85 * k); }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0060, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.84 + 0.5 * (brk - 0.5)); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- sides
            case "fenderF": case "doorF": case "doorB": case "quarter":
            {
                double up = Olds.Up(z), lo = Olds.Lo(z), one = z < -2.66 ? 1 - Sm(-2.68, -2.80, z) : 1;
                o = Mix(o, o * 0.46, 0.70 * one * In(y, up - 0.021, up - 0.002, 0.0045)); o = Mix(o, Tn("paint", 1.25), 0.62 * (0.35 + 0.65 * brk) * Line(y - up - 0.0030, 0.0034, s));
                if (z < 1.24) { o = Mix(o, o * 0.66, 0.55 * one * In(y, lo + 0.002, lo + 0.022, 0.008)); o = Mix(o, Tn("paint", 1.18), 0.55 * (0.3 + 0.7 * brk) * Line(y - lo + 0.0035, 0.0034, s)); }
                double w = 0.0092 * Min(1, Min((2.046 - z) / 0.08, (z + 2.70) / 0.14)); if (w > 0) { o = Mix(o, o * 0.24, 0.90 * In(y, Olds.St - w - 0.0085, Olds.St - w + 0.001, 0.0028)); o = Mix(o, o * 0.45, 0.70 * Line(y - Olds.St - w - 0.0025, 0.0028, 0.0025)); o = Mix(o, Tn("bumper", 1.18 + 0.5 * (brk - 0.5)), Line(y - Olds.St, w, s) * (0.80 + 0.20 * brk)); }
                if (n == "fenderF") { double k = Rect(z, y, 2.050, 2.130, 0.606, 0.798, s); o = Mix(o, C(20, 21, 23), 0.92 * k); double t = (z - 2.052) / 0.019; t -= Floor(t); o = Mix(o, bar, k * Line(t - 0.5, 0.26, 0.10) * In(y, 0.614, 0.790, s)); o = Rust(p, o, 0.9 * Sm(0.36, 0.30, y) * Sm(1.02, 0.85, z)); }
                if (n == "quarter") o = Rust(p, o, 0.95 * Sm(0.455, 0.375, y) * Sm(-2.62, -2.40, z)); if (n == "doorF") o = Rust(p, o, 0.75 * Sm(0.385, 0.365, y) * Sm(0.30, 0.55, z));
                if (n[0] == 'd') { bool f = n == "doorF"; double hz = (z - (f ? -0.175 : -1.080)) / 0.095, hy = (y - 0.866) / 0.021; o = Mix(o, o * 0.40, 0.75 * (1 - Sm(0.35, 1.0, hz * hz + hy * hy))); if (f) { double r = Sqrt((z + 0.232) * (z + 0.232) + (y - 0.846) * (y - 0.846)); o = Mix(o, C(17, 18, 20), 1 - Sm(0.013, 0.017, r)); o = Mix(o, Tn("grey", 1.0), 1 - Sm(0.008, 0.011, r)); } }
                break;
            }
            case "fendTop": { double r = Sqrt((p.x - 0.815) * (p.x - 0.815) + (z - 0.748) * (z - 0.748)); o = Mix(o, C(24, 25, 27), 0.8 * (1 - Sm(0.012, 0.020, r))); break; }
            // ---------------------------------------------------------- hood, lid of the trunk, roof
            case "hood":
            {
                double w = 0.133 - 0.018 * (z - 0.985) / 1.22, d = ax - w, on = 1 - Sm(2.20, 2.26, z); o = Mix(o, o * 0.60, 0.60 * on * In(d, 0.002, 0.022, 0.006)); o = Mix(o, Tn("paint", 1.24), 0.62 * on * (0.3 + 0.7 * brk) * Line(d, 0.0036, s)); o = Mix(o, o * 0.62, 0.50 * on * Line(x, 0.0034, s)); o = Mix(o, Tn("paint", 1.15), 0.35 * on * brk * Line(x - 0.007, 0.0026, s));
                break;
            }
            case "roof": case "trunk": { double v = Spot(n == "roof" ? roofSpots : lidSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.60 * Line(v + 0.055, 0.030, 0.025) * (0.3 + 0.7 * brk)); o = Mix(o, o * 0.60, 0.45 * Line(v - 0.010, 0.018, 0.015)); break; }
            case "hoodIn": { double d = Min(Abs((z - 1.62) * 0.72 - x * 0.62), Abs((z - 1.62) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.50, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("hoodin", 0.95), 0.55 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("hoodin", 1.3), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            case "trunkIn": { double k = Min(Abs(near - 0.06), Abs(ax - 0.33)); o = Mix(o, o * 0.50, 0.7 * Line(k - 0.032, 0.009, 0.008)); o = Mix(o, Tn("hoodin", 0.9), 0.5 * (1 - Sm(0.010, 0.026, k))); break; }
            case "cowl": { double a = ax / 0.7245, e = 0.979 - 0.109 * a * a, t = ax / 0.0175, k = In(z, e - 0.070, e - 0.018, 0.003) * In(ax, 0.150, 0.660, 0.004); t -= Floor(t); o = Mix(o, o * 0.75, 0.6 * k); o = Mix(o, C(9, 9, 10), 0.92 * k * Line(t - 0.5, 0.26, 0.10)); break; }
            // ---------------------------------------------------------- front
            case "grille":
            {
                if (y > 0.7165) { double t = x / 0.0195; t -= Floor(t); o = Mix(C(12, 13, 15), Tn("bumper", 0.60 + 0.45 * (brk - 0.5) + 0.45 * Sm(0.72, 0.83, y)), Line(t - 0.5, 0.25, 0.10)); o = Mix(o, bar, Line(y - 0.7215, 0.0042, s)); o = Mix(o, o * 0.35, 0.7 * Sm(0.822, 0.838, y)); }
                else { o = Mix(o, C(8, 8, 9), 0.80); double t = x / 0.0195; t -= Floor(t); o = Mix(o, C(46, 48, 51), 0.5 * Line(t - 0.5, 0.16, 0.10) * Sm(0.672, 0.690, y)); } break;
            }
            case "lamps": { double r = 9; r = Min(Sqrt((x - 0.550) * (x - 0.550) + (y - 0.707) * (y - 0.707)), Sqrt((x - 0.756) * (x - 0.756) + (y - 0.711) * (y - 0.711))); o = Mix(o, C(9, 9, 10), 1 - Sm(0.092, 0.108, r)); o = Mix(o, Tn("grey", 1.15), 0.5 * brk * Line(r - 0.112, 0.0035, s)); break; }
            case "headlamp":
            {
                double r = q.Len, sx = q.x / 0.070, sy = q.y / 0.070, t = q.x / 0.0165; V3 g = Mix(C(118, 120, 117), C(200, 200, 189), Sm(-0.9, 0.7, sy + 0.35 * sx)) * (0.94 + 0.10 * Nz.F(q.x * 60, 4, 2, 2)); t -= Floor(t); g = g * (1 - 0.13 * Line(t - 0.5, 0.10, 0.10)); g = Mix(g, C(214, 220, 224), 0.75 * Sm(0.56, 0.74, Nz.F(q.x * 24 + 8, q.y * 24, 5, 3) + 0.10 * sy));
                o = Mix(g, Tn("bumper", 0.80 + 0.35 * brk - 0.25 * Sm(0.076, 0.088, r)), Sm(0.0705 - s, 0.0705 + s, r)); o = Mix(o, C(18, 18, 20), 0.88 * Line(r - 0.0700, 0.0026, s)); break;
            }
            case "shelf": { if (c.Of != "body") break; double k = In(ax, -1, 0.275, 0.004) * Sm(0.655, 0.645, y) * Sm(0.598, 0.606, y) * Sm(0.045, 0.055, q.y), t = x / 0.0195; t -= Floor(t); o = Mix(o, C(20, 21, 22), 0.8 * k * Line(t - 0.5, 0.24, 0.10)); o = Mix(o, C(196, 204, 210), 0.35 * Sm(0.52, 0.66, Nz.F(p.x * 9, p.z * 30, 4, 4))); break; }
            case "bumperF":
            {
                o = Mix(o, Tn("bumper", 1.05 + 0.3 * brk), 0.60 * In(y, 0.552, 0.590, 0.010) * (ax < 0.86 ? 1 : 0.4)); o = Mix(o, o * 0.38, 0.78 * Line(y - 0.5215 - 0.004 * Sm(0.6, 0.76, ax), 0.0065, 0.005) * (z > 2.0 ? 1 : 0)); double k = 0; foreach (double[] e in new[] { new[] { 0.217, 0.482 }, new[] { 0.494, 0.752 } }) k = Max(k, Rect(ax, y, e[0], e[1], 0.476, 0.511, s)); o = Mix(o, C(14, 14, 15), z > 2.15 ? k : 0);
                k = 0; foreach (double[] e in new[] { new[] { 0.225, 0.474 }, new[] { 0.502, 0.744 } }) k = Max(k, Rect(ax, y, e[0], e[1], 0.482, 0.505, s)); o = Mix(o, Mix(C(134, 112, 82), C(190, 178, 150), 0.35 * brk + 0.65 * Sm(0.480, 0.506, y)), z > 2.15 ? k : 0); o = Mix(o, Tn("bumper", 1.15), 0.4 * brk * Line(y - 0.460, 0.0028, s)); break;
            }
            case "plateF.f": case "plateR.b": { bool f = n == "plateF.f"; double u = (f ? -x : x) / (f ? 0.300 : 0.308) + 0.5, v = f ? (y - 0.381) / 0.124 : (y - 0.394) / 0.148, k = f ? 2.42 : 2.03; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(44, 58, 52), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 5, 0.018)); o = Mix(o, C(54, 66, 62), 0.75 * Line(Min(Min(u, 1 - u) * k, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * k - k * 0.37, 2) + Pow(v - 0.89, 2))))); break; }
            // ---------------------------------------------------------- back
            case "tunnel": { double r = Sqrt((p.x - 0.733) * (p.x - 0.733) + (p.y - 0.725) * (p.y - 0.725)); o = Mix(o, o * 0.35, 0.75 * (1 - Sm(0.080, 0.098, r))); break; }
            case "band": { if (y > 0.690) { double t = (y - 0.690) / 0.0145; t -= Floor(t); o = Mix(o, Mix(Tn("grey", 0.42), Tn("grey", 1.10), Line(t - 0.5, 0.24, 0.12)), 0.85); } o = Mix(o, C(20, 21, 23), 0.80 * Line(y - 0.6885, 0.0042, 0.003)); o = Mix(o, Tn("bumper", 1.10), 0.6 * brk * Line(y - 0.680, 0.0032, s)); o = Mix(o, o * 0.45, 0.6 * Sm(0.752, 0.766, y)); break; }
            case "tail":
            {
                double r = q.Len, a = Atan2(q.y, q.x) / (2 * PI) * 12; a -= Floor(a); V3 red = Tn("tail", 0.52 + 0.5 * (brk - 0.5)); red = Mix(red, C(204, 112, 98), 0.75 * Line(a - 0.5, 0.15, 0.07) * In(r, 0.043, 0.056, 0.002)); red = Mix(red, red * 0.42, 0.75 * Line(r - 0.0365, 0.0042, 0.003)); red = Mix(red, C(186, 72, 58), 0.6 * (1 - Sm(0.004, 0.022, r))); red = Mix(red, C(200, 205, 208), 0.6 * Sm(0.62, 0.74, Nz.F(q.x * 26, q.y * 26 + 3, 5, 3)));
                o = Mix(red, bar, Sm(0.0595 - s * 0.5, 0.0595 + s * 0.5, r)); o = Mix(o, C(14, 12, 13), 0.88 * Line(r - 0.0598, 0.0024, s)); o = Mix(o, o * 0.4, 0.6 * Sm(0.0765, 0.0825, r)); break;
            }
            case "bumperR": { o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.60 * In(y, 0.606, 0.628, 0.006) * (ax < 0.80 ? 1 : 0.3)); o = Mix(o, o * 0.40, 0.65 * Sm(0.578, 0.562, y) * (ax < 0.80 ? 1 : 0)); break; }
            case "pan":
            {
                double dx = Max(0, Abs(Abs(p.x) - 0.501) - 0.106), dy = p.y - 0.468 + 0.4 * wob, d = Sqrt(dx * dx + dy * dy); o = Rust(p, o, 0.45 * (1 - Sm(0.03, 0.09, d))); o = Mix(o, o * 0.5, 0.7 * (1 - Sm(0.030, 0.044, d))); o = Mix(o, Mix(C(92, 58, 42), C(146, 112, 86), brk), 1 - Sm(0.0290 - s, 0.0290 + s, d)); o = Mix(o, C(20, 19, 19), 1 - Sm(0.0205, 0.0230, d)); o = Mix(o, Mix(C(122, 124, 124), C(192, 193, 188), 0.4 * brk + 0.6 * Sm(0.452, 0.484, y)), 1 - Sm(0.0175 - s, 0.0175 + s, d)); break;
            }
            case "mirrorIn.b": case "wheelIn": case "tread": case "spareTop": case "cap": return CadArt.Detail(c, i, o);
            case "mirrorB": { double r = q.Len; o = Mix(Mix(C(74, 86, 98), C(164, 176, 186), Sm(-0.05, 0.05, q.y + 0.3 * q.x + 0.05 * (brk - 0.5))), Tn("grey", 1.0), Sm(0.058, 0.061, r)); break; }
            // ---------------------------------------------------------- the wheel: rubber with rough snow at its edge, black steel, a small cap
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 6, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.206)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.262) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.233, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.300, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.014, r - 0.206)));
                    double edge = Sm(0.306, 0.348, rr + 0.075 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.235, 0.30, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots));
                }
                else if (r > 0.1365)
                {
                    double sh = 0.42 + 0.55 * Exp(-Pow((rr - 0.199) / 0.0055, 2)) - 0.34 * Exp(-Pow((rr - 0.185) / 0.006, 2)) + 0.34 * Exp(-Pow((rr - 0.168) / 0.009, 2)) - 0.42 * Exp(-Pow((rr - 0.142) / 0.008, 2)) + 0.45 * m; o = Tn("dark", sh); double h = a / (2 * PI) * 12; h -= Floor(h); o = Mix(o, C(6, 6, 7), 0.8 * Line(h - 0.5, 0.17, 0.05) * In(rr, 0.150, 0.158, 0.002)); o = Mix(o, C(96, 62, 46), 0.55 * Sm(0.60, 0.72, Nz.F(q.x * 20 + 7, q.y * 20, 5, 4))); o = Mix(o, C(186, 195, 204), 0.80 * Sm(0.60, 0.70, u + 0.18 * (f - 0.5)));
                }
                else
                {
                    double sh = 0.72 + 0.28 * Exp(-Pow((rr - 0.128) / 0.005, 2)) - 0.42 * Exp(-Pow((rr - 0.114) / 0.0042, 2)) + 0.20 * Exp(-Pow((rr - 0.098) / 0.010, 2)) - 0.36 * Exp(-Pow((rr - 0.066) / 0.0040, 2)) + 0.22 * Exp(-Pow((rr - 0.040) / 0.014, 2)); sh += 0.12 * Cos(a * 2 + 0.6) * Sm(0.02, 0.09, r) + 0.22 * m; o = Tn("bumper", sh); o = Mix(o, C(20, 20, 22), 0.6 * Sm(0.131, 0.1365, r)); o = Mix(o, C(190, 199, 207), 0.60 * Sm(0.68, 0.76, Nz.F(q.x * 9 + 1, q.y * 9, 12, 4) + 0.10 * (f - 0.5) + 0.10 * Sm(0.02, -0.10, q.y)));
                }
                break;
            }
            // ---------------------------------------------------------- inside
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"); if (back && c.N[i].z < -0.3) { o = Mix(o, Tn("vinyl", 0.55 + 0.3 * brk), 0.55); o = Mix(o, o * 0.55, 0.7 * Line(p.y - 0.70, 0.006, 0.006)); break; }
                o = o * (0.92 + 0.16 * Nz.F(p.x * 80 + p.z * 30, p.y * 70 + p.z * 70, 4, 2)); o = Mix(o, o * 0.70, 0.55 * Sm(0.56, 0.70, Nz.F(p.x * 5 + 3, p.y * 5, p.z * 5, 4))); double e = front ? 0.660 : 0.602, k = Abs(ax - e); o = Mix(o, o * 0.40, 0.8 * (1 - Sm(0.002, 0.012, k))); o = Mix(o, Tn("seat", 1.40), 0.50 * (0.3 + 0.7 * brk) * Line(k - 0.0125, 0.0034, 0.002));
                double w = back ? p.y - (front ? 0.945 : 0.890) : p.z - (front ? 0.205 : -0.915); o = Mix(o, o * 0.42, 0.75 * (1 - Sm(0.002, 0.011, Abs(w)))); o = Mix(o, Tn("seat", 1.35), 0.35 * brk * Line(w - 0.011, 0.0030, 0.002)); if (ax < e) o = Mix(o, o * 0.55, 0.45 * (1 - Sm(0.002, 0.012, Abs(x)))); break;
            }
            case "ceiling": foreach (double e in new[] { 0.02, -0.38, -0.78 }) { o = Mix(o, o * 0.45, 0.75 * (1 - Sm(0.002, 0.014, Abs(p.z - e)))); o = Mix(o, Tn("cloth", 1.0), 0.35 * Line(p.z - e - 0.017, 0.005, 0.004)); } break;
            case "floor":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double k = Rect(ax, z, 0.130, 0.660, 0.050, 0.395, 0.004), t = x / 0.030; t -= Floor(t); if (k > 0) { V3 m = Mix(C(20, 20, 21), C(46, 46, 47), 0.35 + 0.5 * brk) * (1 - 0.45 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(116, 118, 122), 0.50 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } break;
            }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "dashTop": { o = Mix(o, C(10, 11, 13), 0.85 * Rect(Abs(ax - 0.30), q.y, -1, 0.150, 0.028, 0.040, 0.002)); break; }
            case "glove": { double k = Min(Min(x - 0.115, 0.590 - x), Min(y - 0.822, 0.874 - y)); o = Mix(o, C(14, 14, 16), 0.8 * (1 - Sm(0.0015, 0.0045, k))); o = Mix(o, Tn("trim", 1.0), 0.75 * Line(y - 0.8305, 0.0024, s)); break; }
            case "cardF": case "cardB":
            {
                bool f = n == "cardF"; double line = Moulding(z, f), d = y - line, slope = Abs(Moulding(z + 0.01, f) - Moulding(z - 0.01, f)) / 0.02, w = d / Sqrt(1 + slope * slope); if (d > 0) { double t = z / 0.021; t -= Floor(t); o = Mix(o, o * 0.58, 0.6 * Line(t - 0.5, 0.16, 0.10)); }
                double ins = Insert(z, y, f); if (d < 0) { o = Mix(o, o * 0.35, 0.65 * Line(ins, 0.0035, 0.003)); if (ins < -0.012) foreach (double e in new[] { 0.800, 0.790, 0.735, 0.725 }) o = Mix(o, o * 0.62, 0.55 * Line(y - e, 0.0024, 0.002) * (f ? Max(In(z, -0.300, -0.120, 0.01), In(z, 0.225, 0.600, 0.01)) : Max(In(z, -1.09, -0.92, 0.01), In(z, -0.585, -0.35, 0.01)))); if (ins > 0 && !f) o = Mix(o, o * 0.62, 0.55 * Line(y - 0.520, 0.004, 0.004)); }
                o = Mix(o, o * 0.30, 0.8 * Line(w + 0.0085, 0.0038, 0.003)); o = Mix(o, Tn("trim", 0.95 + 0.3 * brk), Line(w, 0.0052, s) * 0.92); if (f) { o = Mix(o, o * 0.32, 0.8 * Line(y - 0.585, 0.0045, 0.004)); }
                double r = Sqrt((z - (f ? 0.395 : -0.500)) * (z - (f ? 0.395 : -0.500)) + (y - 0.655) * (y - 0.655)); o = Mix(o, o * 0.35, 0.7 * (1 - Sm(0.024, 0.036, r))); o = Mix(o, Tn("grey", 1.0), 1 - Sm(0.0215 - s, 0.0215 + s, r)); break;
            }
            case "ring": { double a = Olds.SteerAt.x - p.x; o = Mix(o, C(22, 22, 23), 0.85 * Sm(0.56, 0.62, Nz.F(p.x * 34, p.y * 34, p.z * 34, 3)) * Sm(0.06, 0.16, a)); break; }
            case "hub": { double r = q.Len; o = Mix(Tn("bumper", 0.80 + 0.4 * (brk - 0.5)), o, 0.25); o = Mix(o, C(16, 16, 18), 0.85 * Line(r - 0.0300, 0.0024, s)); o = Mix(o, C(20, 20, 22), 0.6 * Sm(0.039, 0.043, r)); o = Mix(o, C(26, 27, 30), 0.85 * Rect(q.x, q.y, -0.0235, 0.0235, -0.0065, 0.0065, s)); o = Mix(o, Tn("bumper", 1.2), Rect(q.x, q.y, -0.0215, 0.0215, -0.0035, 0.0035, s)); break; }
        }
        if (n.StartsWith("armF") || n.StartsWith("armB")) { double t = z / 0.026; t -= Floor(t); o = Mix(o, o * 0.45, 0.7 * Line(t - 0.5, 0.12, 0.08)); }
        else if (n.StartsWith("brake.") || n.StartsWith("park.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.8 + p.z * 0.6) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }

    /// <summary>The dashboard, from door to door: a ribbed hollow with the long window of the speed and the radio; under it a shelf with the dials, the grille of the speaker and the glovebox; then a pale strip with the knobs.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        V3 bright = Tn("trim", 0.95 + 0.4 * (brk - 0.5)), black = C(13, 14, 16); double ax = Abs(x);
        if (y > 0.9575) { double t = x / 0.016; t -= Floor(t); return y < 0.9835 ? Mix(o, o * 0.50, 0.65 * Line(t - 0.5, 0.17, 0.10)) : o; }
        Action<double, double, double, double, V3, double> box = (x0, x1, y0, y1, col, rim) => { o = Mix(o, bright, 0.92 * Rect(x, y, x0 - rim, x1 + rim, y0 - rim, y1 + rim, s)); o = Mix(o, col, Rect(x, y, x0, x1, y0, y1, s)); };
        Action<double, double, double, V3> knob = (cx, cy, r, col) => { double d = Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); o = Mix(o, C(12, 12, 13), 0.85 * (1 - Sm(r, r + 0.005, d))); o = Mix(o, bright, 1 - Sm(r - 0.0015 - s, r - 0.0015 + s, d)); o = Mix(o, col, 1 - Sm(r * 0.55 - s, r * 0.55 + s, d)); };
        if (y > 0.8805)
        {
            double t = x / 0.016; t -= Floor(t); o = Mix(C(19, 21, 25), C(56, 60, 67), 0.10 + 0.9 * Line(t - 0.5, 0.21, 0.12)); o = Mix(o, o * 0.45, 0.65 * Sm(0.935, 0.957, y)); o = Mix(o, o * 0.5, 0.6 * Sm(0.895, 0.884, y));
            box(Olds.WinX0 - 0.002, Olds.WinX1 + 0.002, Olds.WinY0 - 0.001, Olds.WinY1 + 0.001, black, 0.0052);
            box(-0.124, -0.014, 0.8965, 0.9400, C(24, 25, 27), 0.004); if (x > -0.124 && x < -0.014) { o = Mix(o, C(104, 116, 112), Rect(x, y, -0.112, -0.026, 0.9180, 0.9330, s)); o = Mix(o, C(168, 66, 40), 0.9 * Line(x + 0.058, 0.0022, 0.001) * In(y, 0.9180, 0.9330, 0.001)); double u = (x + 0.112) / 0.0172; u -= Floor(u); if (x > -0.112 && x < -0.026) o = Mix(o, C(168, 168, 165), Rect(u, y, 0.14, 0.86, 0.9020, 0.9120, 0.001)); }
            knob(-0.147, 0.9180, 0.0145, C(30, 31, 33)); knob(0.009, 0.9180, 0.0145, C(30, 31, 33)); return o;
        }
        // speaker: slanting ribs over both faces
        double left = -0.150 + 0.9 * (0.872 - y) * 0.12, right = 0.040 - (0.872 - y) * 0.45, sp = Min(Min(x - left, right - x), Min(0.8745 - y, y - 0.7815));
        if (sp > -0.004) { double t = y / 0.0098; t -= Floor(t); V3 g = Mix(C(14, 14, 15), C(82, 85, 89), Line(t - 0.5, 0.20, 0.12)); double u = (x + 0.055) / 0.055; u -= Floor(u); g = Mix(g, C(92, 95, 99), 0.8 * Line(u - 0.5, 0.035, 0.02)); o = Mix(o, C(12, 12, 13), 0.8 * Sm(-0.004, -0.001, sp)); return Mix(o, g, Sm(0.0005, 0.0025, sp)); }
        if (y > 0.8165)
        {
            for (int k = 0; k < 3; k++) { double dx = (x - Olds.OvalX[k]), dy = y - Olds.OvalY, e = Sqrt(dx * dx / (Olds.OvalW * Olds.OvalW) + dy * dy / (Olds.OvalH * Olds.OvalH)); if (e > 1.6) continue; double d = (e - 1) * 0.034; o = Mix(o, o * 0.45, 0.65 * (1 - Sm(0.004, 0.013, d))); o = Mix(o, bright, 1 - Sm(0.0042 - s, 0.0042 + s, d)); o = Mix(o, black, 1 - Sm(-0.0004, 0.0006, d)); }
            if (x > 0.105) o = Mix(o, o * 0.7, 0.5); o = Mix(o, o * 0.45, 0.6 * Sm(0.824, 0.818, y)); return o;
        }
        if (y > 0.7715)
        {
            V3 plate = Mix(C(112, 107, 97), C(158, 152, 139), 0.25 + 0.75 * Nz.F(x * 90, y * 90, 3, 2)); double k = Rect(x, y, -0.560, -0.176, 0.7790, 0.8125, s); o = Mix(o, C(14, 14, 15), 0.8 * Rect(x, y, -0.564, -0.172, 0.7755, 0.8150, s)); o = Mix(o, plate, k); k = Rect(x, y, 0.105, 0.640, 0.7830, 0.8110, s); o = Mix(o, C(14, 14, 15), 0.7 * Rect(x, y, 0.101, 0.644, 0.7795, 0.8140, s)); o = Mix(o, plate * 0.92, k);
            if (x > -0.5 && x < -0.2) { foreach (double[] e in new[] { new[] { -0.496, -0.398 }, new[] { -0.316, -0.238 } }) { o = Mix(o, C(20, 21, 23), Rect(x, y, e[0], e[1], 0.7835, 0.8085, s)); double u = (x - e[0]) / 0.0195; u -= Floor(u); if (x > e[0] && x < e[1]) o = Mix(o, C(150, 152, 154), 0.85 * Rect(u, y, 0.22, 0.78, 0.7870, 0.7965, 0.0012)); } }
            knob(-0.532, 0.7960, 0.0125, C(24, 24, 26)); knob(-0.360, 0.7960, 0.0095, C(120, 122, 124));
            foreach (double cx in new[] { -0.612, 0.690 }) { double d = Sqrt((x - cx) * (x - cx) + (y - 0.7940) * (y - 0.7940)); o = Mix(o, C(10, 10, 11), 0.85 * (1 - Sm(0.0215, 0.0265, d))); o = Mix(o, Tn("trim", 0.8), 1 - Sm(0.0205 - s, 0.0205 + s, d)); double t = (y - 0.7940) / 0.0100; t -= Floor(t); o = Mix(o, Mix(C(10, 10, 11), C(78, 80, 83), Line(t - 0.5, 0.18, 0.10)), 1 - Sm(0.0165 - s, 0.0165 + s, d)); }
            return o;
        }
        return Mix(o, C(12, 12, 14), 0.5);
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static double Seg(double x, double y, double ax, double ay, double bx, double by) { double dx = bx - ax, dy = by - ay, t = Max(0, Min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy))); dx = x - ax - dx * t; dy = y - ay - dy * t; return Sqrt(dx * dx + dy * dy); }
    static readonly V3 ink = C(204, 201, 188), dim = C(122, 120, 112), red = C(186, 62, 42);
    /// <summary>Speed: from 0 to 120 between these places.</summary>
    static int DialTop => Unit.Of(200, 120); static int DialStep => Unit.Of(40, 20);
    public const double SpeedA = -0.480, SpeedB = -0.2785;
    static V3 Window(double x, double y, double soft)
    {
        double t = x / 0.0060; t -= Floor(t); V3 o = Mix(C(13, 14, 17), C(30, 34, 41), 0.8 * Line(t - 0.5, 0.20, 0.12) * Max(1 - Sm(-0.494, -0.490, x), Sm(-0.2675, -0.2635, x))); const double line = 0.9080;
        double k = (x - SpeedA) / (SpeedB - SpeedA) * DialTop / DialStep * 4, r = Max(0, Min(DialTop / DialStep * 4, Round(k))), d = Abs(x - SpeedA - (SpeedB - SpeedA) * r / (DialTop / DialStep * 4)); int g = (int)r; bool ten = g % 2 == 0, big = g % 4 == 0; double hw = big ? 0.0011 : ten ? 0.0009 : 0.0006, low = big ? 0.8975 : ten ? 0.8995 : 0.9025;
        if (y < line && y > low) o = Mix(o, ten ? ink : dim, 1 - Sm(hw - soft, hw + soft, d)); if (x > SpeedA - 0.0011 && x < SpeedB + 0.0011) o = Mix(o, ink * 0.92, 1 - Sm(0.0008 - soft, 0.0008 + soft, Abs(y - line)));
        for (int i = 0; i <= DialTop; i += DialStep) o = Mix(o, ink, Mid(i.ToString(), x - SpeedA - (SpeedB - SpeedA) * i / DialTop, y - 0.9155, i == 0 ? 0.0116 : 0.0112, 0.0013, soft));
        o = Mix(o, ink * 0.75, Mid(Unit.Name, x + 0.3793, y - 0.8912, 0.0046, 0.0007, soft));
        // miles run; on the right an empty box: the mod shows the gear there
        double b = Rect(x, y, -0.560, -0.508, 0.9085, 0.9275, soft); o = Mix(o, dim, b); o = Mix(o, C(10, 10, 12), Rect(x, y, -0.5585, -0.5095, 0.9100, 0.9260, soft)); { string n = "48213"; for (int i = 0; i < 5; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.5545 - 0.0101 * i - 0.0005, y - 0.9142, 0.0076, 0.0010, soft)); }
        b = Rect(x, y, -0.243, -0.191, 0.9037, 0.9323, soft); o = Mix(o, dim, b); return Mix(o, C(10, 10, 12), Rect(x, y, -0.2415, -0.1925, 0.9052, 0.9308, soft));
    }
    /// <summary>The needles of the outer dials turn around a place near the lower edge, this far to each side.</summary>
    public const double PivY = -0.0165, Reach = 62, Arc = 0.0345;
    static V3 Oval(int which, double x, double y, double soft)
    {
        double e = Sqrt(x * x / (Olds.OvalW * Olds.OvalW) + y * y / (Olds.OvalH * Olds.OvalH)); V3 o = Mix(C(19, 21, 25), C(11, 12, 14), Sm(0.2, 1.0, e)); o = Mix(o, C(66, 70, 76), 0.8 * Line((e - 0.86) * 0.034, 0.0006, soft));
        if (which == 1)
        {
            double r = Sqrt(x * x + y * y), an = Atan2(x, y) / (2 * PI) * 12, dd = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0008; o = Mix(o, ink, (1 - Sm(hw - soft, hw + soft, dd)) * In(r, q ? 0.0142 : 0.0160, 0.0188, soft)); o = Mix(o, ink, Mid("9", x + 0.0290, y + 0.0040, 0.0080, 0.0010, soft)); return Mix(o, ink, Mid("3", x - 0.0290, y + 0.0040, 0.0080, 0.0010, soft));
        }
        double px = x, py = y - PivY, rr = Sqrt(px * px + py * py), a = Atan2(px, py) * 180 / PI; int parts = which == 0 ? 6 : 4; double k = Max(0, Min(parts, Round((a + Reach) / (2 * Reach) * parts))), at = (-Reach + 2 * Reach * k / parts) * PI / 180, d = Abs(px * Cos(at) - py * Sin(at)); bool main = (int)k % 2 == 0;
        if (py > 0) o = Mix(o, main ? ink : dim, (1 - Sm((main ? 0.0011 : 0.0008) - soft, (main ? 0.0011 : 0.0008) + soft, d)) * In(rr, main ? 0.0290 : 0.0310, Arc, soft)); if (Abs(a) < Reach + 1) o = Mix(o, which == 0 && a > Reach * 0.62 || which == 2 && a < -Reach * 0.70 ? red : ink * 0.9, 1 - Sm(0.0008 - soft, 0.0008 + soft, Abs(rr - Arc)));
        if (which == 0) for (int i = 0; i <= 6; i += 2) { double b = (-Reach + 2 * Reach * i / 6) * PI / 180; o = Mix(o, i == 6 ? red : ink, Mid(i.ToString(), x - 0.0225 * Sin(b), y - PivY - 0.0225 * Cos(b) + 0.0032, 0.0066, 0.0009, soft)); }
        else { o = Mix(o, red, Mid("E", x + 0.0400, y + 0.0060, 0.0085, 0.0011, soft)); o = Mix(o, ink, Mid("F", x - 0.0400, y + 0.0060, 0.0085, 0.0011, soft)); }
        return o;
    }
    static byte[] Gauges()
    {
        int w = Olds.DashW, h = Olds.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 14; o[i + 2] = 16; o[i + 3] = 255; } double q = 1 / Olds.DashDpm; const int S = 2;
        Action<double, double, double, double, int, int, Func<double, double, double, V3>> draw = (x0, x1, y0, y1, left, top, f) => { int pw = (int)Round((x1 - x0) * Olds.DashDpm), ph = (int)Round((y1 - y0) * Olds.DashDpm); Parallel.For(0, Min(h - top, ph + 2), j => { for (int i = 0; i < Min(w - left, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0010; c = c + f(x + wb, y - wb, 0.00032); } c = c * (1.0 / (S * S)); double n = Nz.F((left + i) * 0.05, (top + j) * 0.09, 6, 4), wear = 0.80 + 0.34 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.15 * Sm(0.55, 0.78, n)); int k = ((top + j) * w + left + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } }); };
        draw(Olds.WinX0, Olds.WinX1, Olds.WinY0, Olds.WinY1, 0, 0, Window); for (int k = 0; k < 3; k++) { int m = k; draw(-Olds.OvalW, Olds.OvalW, -Olds.OvalH, Olds.OvalH, k * 340, Olds.OvalTop, (x, y, f) => Oval(m, x, y, f)); } return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 9); Easel.PngA(Path.Combine(folder, "olds_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "olds_lore_dash.png"), Olds.DashW, Olds.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "olds_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}
