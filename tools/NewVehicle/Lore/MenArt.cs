using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple saloon of 1987: worn champagne over darker plastic along the sills, bright lips over the wheels, ribbed lamps, light
/// wheels with a ring of slots; inside dark brown leather and reddish wood. Everything small is drawn here. Metres of the model.
/// </summary>
static class MenArt
{
    static readonly V3[] Wood = Easel.R(44, 23, 16, 80, 42, 27, 116, 66, 42, 158, 108, 76), Black = Easel.R(10, 10, 11, 23, 23, 25, 42, 42, 45, 84, 85, 88), Alloy = Easel.R(56, 56, 58, 102, 102, 103, 148, 148, 147, 188, 188, 186);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        a("paint", new double[] { 56, 53, 49, 107, 102, 95, 150, 144, 135, 193, 188, 179 }); a("roof", new double[] { 58, 55, 51, 109, 104, 97, 151, 145, 136, 192, 187, 178 }); a("trunkface", new double[] { 44, 41, 38, 85, 80, 74, 127, 121, 113, 175, 169, 160 });
        a("clad", new double[] { 37, 34, 32, 72, 67, 62, 104, 97, 90, 148, 141, 133 }); a("turn", new double[] { 86, 32, 12, 152, 66, 24, 198, 102, 44, 222, 158, 106 }); a("trim", new double[] { 48, 47, 46, 92, 91, 89, 134, 133, 130, 180, 179, 175 });
        a("seat", new double[] { 23, 15, 13, 52, 34, 28, 80, 55, 46, 122, 94, 81 }); a("vinyl", new double[] { 22, 15, 13, 47, 32, 27, 73, 51, 43, 114, 90, 78 }); a("card", new double[] { 26, 17, 14, 55, 36, 30, 84, 57, 47, 124, 96, 83 }); a("dash", new double[] { 19, 14, 13, 42, 31, 28, 68, 52, 46, 112, 92, 82 });
        a("cloth", new double[] { 54, 50, 45, 96, 90, 81, 131, 124, 113, 162, 156, 145 }); a("carpet", new double[] { 19, 12, 11, 40, 26, 23, 61, 42, 37, 92, 70, 62 }); a("wheelrim", new double[] { 13, 13, 14, 30, 30, 32, 52, 52, 55, 90, 91, 94 }); a("cap", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 58, 96, 97, 98 });
        Easel.how["paint"] = new[] { 0.38, 0.20, 0.32, 0.60, 0.16, 0.15, 0.28, 0.66 }; Easel.how["roof"] = new[] { 0.40, 0.16, 0.30, 0.50, 0.10, 0.12, 0.25, 0.70 }; Easel.how["trunkface"] = new[] { 0.34, 0.14, 0.34, 0.70, 0.12, 0.05, 0.3, 0.6 }; Easel.how["clad"] = new[] { 0.36, 0.14, 0.38, 0.60, 0.26, 0.04, 0.2, 0.75 };
        Easel.how["turn"] = new[] { 0.46, 0.30, 0.30, 0.40, 0, 0.03, 0, 0.3 }; Easel.how["card"] = new[] { 0.34, 0.22, 0.32, 0.60, 0.10, 0.09, 0.2, 0.55 }; Easel.how["cloth"] = new[] { 0.36, 0.16, 0.32, 0.60, 0.0, 0.10, 0.1, 0.3 }; Easel.how["seat"] = new[] { 0.30, 0.26, 0.30, 0.65, 0.18, 0.09, 0.2, 0.55 };
        Easel.AxF = Men.AxF; Easel.AxR = Men.AxR; Easel.HubY = Men.HubY;
        // light over the crease in the middle of the side, dark under it
        Easel.Bands = p => { double c = p.y - Men.Cr(p.z), u = p.y - Men.Up(p.z); return (u > 0 ? 0.08 : 0) + 0.11 * Exp(-Pow((c - 0.020) / 0.022, 2)) - 0.14 * Exp(-Pow((c + 0.026) / 0.030, 2)) + 0.07 * Exp(-Pow((p.y - 0.620) / 0.045, 2)) - 0.10 * Exp(-Pow((p.y - 0.550) / 0.018, 2)); };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    static V3 Grain(V3 p, double t) { return Easel.Tone(Wood, t + 0.20 + 0.55 * (Nz.F(p.x * 5 + 3, p.y * 70, p.z * 70 + 2, 4) - 0.5)); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; switch (c.Name)
        {
            case "fenderF": case "doorF": case "doorB": case "quarter": return p.y < Men.S0 + 0.003 ? Easel.Tone(Easel.Ramps["clad"], t - 0.02) : o;
            case "sill": return Easel.Tone(Easel.Ramps["clad"], t - 0.14);
            case "hoodIn": case "hoodInF": case "trunkIn": case "trunkInB": return Easel.Tone(Easel.Ramps["paint"], t - 0.16);
            case "firewall": case "bay": case "flange": case "support": return Easel.Tone(Easel.Ramps["paint"], t - 0.30);
            case "knob": return Easel.Tone(Black, t + 0.10);
            case "cowling": case "column": return Easel.Tone(Black, t + 0.10);
            case "console": return p.z > 0.436 && p.y > 0.722 || p.z > 0.062 && p.z < 0.300 && p.y < 0.60 && Abs(p.x) < 0.088 ? Grain(p, t) : o;
            case "glove": return p.y > 0.814 ? Grain(p, t) : o;
            case "dash": return p.y < 0.848 && p.y > 0.814 ? Grain(p, t) : p.y > 0.8535 && p.y < 0.940 && p.x > -0.622 && p.x < -0.148 ? Easel.Tone(Black, t) : o;
            case "cardF": case "cardB": return WoodAt(p.z, p.y, c.Name == "cardF") > 0 ? Grain(new V3(p.z, p.y, p.x), t) : o;
        }
        return o;
    }

    /// <summary>The strip of wood on a door card: more than 0 inside. It grows toward the front.</summary>
    static double WoodAt(double z, double y, bool front) { double a = front ? -0.160 : -0.960, b = front ? 0.560 : -0.360, t = (z - a) / (b - a), h = 0.014 + 0.012 * t; return Min(Min(z - a, b - z) * 0.5, h - Abs(y - 0.838 - 0.006 * t)); }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(60, 38, 28), C(118, 72, 48), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.85 * k); }

    /// <summary>The bright lip over a wheel.</summary>
    static V3 Lip(V3 o, List<V2> arch, double z, double y, double s, double brk, V3 p)
    {
        double d = Poly(arch, z, y); if (d > 0.07) return o; double k = (1 - Sm(0.0300 - s, 0.0300 + s, d)) * Sm(0.530, 0.545, y); o = Mix(o, o * 0.42, 0.70 * Line(d - 0.0325, 0.0030, 0.003) * Sm(0.530, 0.545, y));
        V3 b = Tn("bumper", 0.80 + 0.40 * (brk - 0.5) + 0.42 * Exp(-Pow((d - 0.0185) / 0.0065, 2)) - 0.35 * Exp(-Pow((d - 0.0060) / 0.0060, 2))); b = Rust(p, b, 0.75); return Mix(o, b, k);
    }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0050, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.92 + 0.5 * (brk - 0.5)); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- sides
            case "fenderF": case "doorF": case "doorB": case "quarter":
            {
                double up = Men.Up(z), cr = Men.Cr(z); o = Mix(o, C(30, 27, 25), 0.72 * (0.55 + 0.45 * brk) * Line(y - up, 0.0026, s));
                o = Mix(o, Tn("paint", 1.28), 0.60 * (0.35 + 0.65 * brk) * Line(y - cr - 0.0034, 0.0034, s)); o = Mix(o, o * 0.62, 0.50 * In(y, cr - 0.022, cr - 0.001, 0.007));
                // the bright line and the groove under it, over the darker plastic
                o = Mix(o, o * 0.42, 0.75 * In(y, Men.S1 - 0.0125, Men.S1 - 0.0045, 0.003)); o = Mix(o, Tn("bumper", 1.16 + 0.5 * (brk - 0.5)), 0.92 * Line(y - Men.S1 - 0.0010, 0.0062, s)); o = Mix(o, C(20, 19, 18), 0.88 * Line(y - Men.S0, 0.0044, s)); o = Mix(o, Tn("clad", 1.35), 0.55 * brk * Line(y - Men.S0 + 0.0085, 0.0032, s)); o = Mix(o, o * 0.60, 0.55 * Sm(0.365, 0.338, y));
                if (n == "fenderF") { o = Lip(o, archF, z, y, s, brk, p); o = Rust(p, o, 0.60 * Sm(0.40, 0.33, y) * Sm(1.12, 0.95, z)); }
                if (n == "quarter") { o = Lip(o, archR, z, y, s, brk, p); }
                if (n[0] == 'd') { bool f = n == "doorF"; double hz = (z - (f ? -0.090 : -1.232)) / 0.128, hy = (y - (f ? 0.836 : 0.846)) / 0.026; o = Mix(o, o * 0.38, 0.75 * (1 - Sm(0.40, 1.0, hz * hz + hy * hy))); }
                break;
            }
            case "sill": o = Mix(o, C(18, 17, 16), 0.80 * Sm(0.325, 0.335, y)); o = Mix(o, o * 0.62, 0.5 * Sm(0.275, 0.250, y)); break;
            // ---------------------------------------------------------- hood, roof, lid of the trunk
            case "hood": { foreach (double e in new[] { 0.235 }) { double r = Sqrt((ax - e) * (ax - e) + (z - 0.965) * (z - 0.965)); o = Mix(o, C(20, 20, 21), 0.85 * (1 - Sm(0.010, 0.015, r))); } break; }
            case "roof":
            {
                // the glass of the sunroof, shut
                double k = Min(0.415 - ax, Min(z + 0.215, 0.230 - z)); double r = Min(0.415 - ax, 9); V3 g = Mix(C(38, 40, 44), C(74, 79, 86), Sm(-0.2, 0.7, x * 0.9 + z * 1.4 + 0.4 * (brk - 0.5))); g = Mix(g, C(186, 194, 202), 0.55 * Sm(0.60, 0.74, Nz.F(x * 9, z * 9, 5, 4)));
                o = Mix(o, g, Sm(0.012 - s, 0.012 + s, k)); o = Mix(o, C(15, 15, 16), 0.90 * Line(k - 0.0060, 0.0068, s)); o = Mix(o, Tn("paint", 1.30), 0.5 * brk * Line(k + 0.0040, 0.0030, s)); break;
            }
            case "trunk": o = Mix(o, o * 0.70, 0.40 * In(z, -2.655, -2.610, 0.010)); break;
            case "hoodIn": { double d = Min(Abs((z - 1.55) * 0.72 - x * 0.62), Abs((z - 1.55) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.50, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("paint", 0.55), 0.55 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("paint", 1.0), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            case "trunkIn": { double k = Min(Abs(near - 0.05), Abs(ax - 0.30)); o = Mix(o, o * 0.50, 0.7 * Line(k - 0.032, 0.009, 0.008)); o = Mix(o, Tn("paint", 0.5), 0.5 * (1 - Sm(0.010, 0.026, k))); break; }
            case "cowl": { double a = ax / 0.745, e = 1.040 - 0.175 * a * a, t = x / 0.0185, k = In(z, e - 0.062, e - 0.016, 0.003) * In(ax, 0.060, 0.640, 0.004); t -= Floor(t); o = Mix(o, C(66, 66, 69), 0.75 * k * Line(t - 0.5, 0.20, 0.10)); o = Mix(o, C(8, 8, 9), 0.8 * k * Line(t, 0.18, 0.10)); break; }
            // ---------------------------------------------------------- front: an upright grille, a fine mesh behind four bars
            case "grille":
            {
                double top = 0.874 - 0.041 * ax * ax / 0.1452, chrome = 0.806 - 0.030 * ax, t = x / 0.0125, u = y / 0.0125; t -= Floor(t); u -= Floor(u); V3 mesh = Mix(C(11, 11, 12), C(66, 67, 69), Max(Line(t - 0.5, 0.17, 0.10), 0.75 * Line(u - 0.5, 0.17, 0.10))); mesh = mesh * (0.70 + 0.55 * Sm(0.55, 0.80, y)); mesh = Mix(mesh, C(182, 190, 198), 0.75 * Sm(0.62, 0.72, Nz.F(x * 9 + 3, y * 9, 4, 4) + 0.22 * Sm(0.66, 0.55, y)));
                foreach (double e in new[] { 0.609, 0.658, 0.707, 0.756 }) { mesh = Mix(mesh, C(8, 8, 9), 0.7 * Line(y - e + 0.0085, 0.0035, s)); mesh = Mix(mesh, bar, Line(y - e, 0.0048, s)); } mesh = Mix(mesh, bar, Line(x, 0.0066, s)); o = mesh;
                double k = Max(Max(Sm(chrome - s, chrome + s, y), Sm(0.359 - s, 0.359 + s, ax)), 1 - Sm(0.5615 - s, 0.5615 + s, y)); V3 ch = Tn("bumper", 0.88 + 0.45 * (brk - 0.5) + 0.40 * Exp(-Pow((y - top + 0.014) / 0.008, 2)) - 0.30 * Exp(-Pow((y - chrome - 0.010) / 0.012, 2))); ch = Rust(p, ch, 0.7); o = Mix(o, ch, k); o = Mix(o, C(10, 10, 11), 0.85 * Line(Min(Min(chrome - y, 0.359 - ax), y - 0.5615) - 0.0024, 0.0030, 0.002)); break;
            }
            case "grilleTop": case "grilleSide": o = Mix(o, Tn("bumper", 1.10 + 0.3 * (brk - 0.5)), 0.45); break;
            case "headlamp":
            {
                double e = Min(Min(ax - 0.4225, 0.7665 - ax), Min(y - 0.607, 0.7765 - y)), half = 0.5525, t = x / 0.0150; bool big = ax > half; t -= Floor(t); double r = big ? Sqrt(Pow(ax - 0.662, 2) + Pow((y - 0.692) * 1.05, 2)) : Sqrt(Pow(ax - 0.487, 2) + Pow((y - 0.692) * 0.8, 2)), r0 = big ? 0.078 : 0.050;
                V3 g = Mix(C(112, 115, 112), C(206, 206, 195), Sm(1.25, 0.15, r / r0) * 0.75 + 0.25 * Sm(0.62, 0.76, y)); if (!big) g = Mix(g, C(196, 182, 128), 0.35); g = Mix(g, C(232, 232, 224), 0.6 * (1 - Sm(0.10, 0.30, r / r0))); g = g * (1 - (big ? 0.16 : 0.22) * Line(t - 0.5, 0.12, 0.10)); g = Mix(g, C(214, 220, 225), 0.80 * Sm(0.58, 0.70, Nz.F(x * 14 + 8, y * 14, 5, 3) + 0.30 * Sm(0.640, 0.606, y)));
                o = Mix(C(17, 17, 18), g, Sm(-s, s, e)); o = Mix(o, C(17, 17, 18), 0.92 * Line(ax - half, 0.0062, s)); break;
            }
            case "turn": case "tail":
            {
                bool f = n == "turn"; double y0 = f ? 0.600 : 0.632, y1 = f ? 0.783 : 0.786, t = (y - y0) / (y1 - y0) * (f ? 5 : 5); t -= Floor(t); V3 g;
                if (f) g = Tn("turn", 0.75 + 0.5 * (brk - 0.5)); else { double red = Sm(0.700 + s, 0.700 - s, ax); g = Mix(Tn("turn", 0.45 + 0.4 * (brk - 0.5)), Tn("tail", 0.72 + 0.5 * (brk - 0.5)), Max(red, 0.45)); g = Mix(g, Mix(C(158, 134, 128), C(204, 188, 182), brk), Rect(ax, y, 0.450, 0.540, 0, 2, s)); foreach (double e in new[] { 0.450, 0.540, 0.700 }) g = Mix(g, g * 0.35, 0.75 * Line(ax - e, 0.0032, 0.002)); }
                g = g * (1.12 - 0.62 * Line(t, 0.13, 0.08)) ; g = Mix(g, g * 0.45, 0.6 * Line(t - 1, 0.10, 0.08)); g = Mix(g, C(214, 214, 214), 0.30 * brk * Line(t - 0.62, 0.07, 0.05)); g = Mix(g, C(204, 210, 214), 0.70 * Sm(0.62, 0.74, Nz.F(p.x * 13 + 2, p.y * 13, p.z * 13, 3) + 0.25 * Sm(y0 + 0.05, y0, y))); double b = Min(y - y0, y1 - y); if (!f) b = Min(b, ax - 0.357); o = Mix(C(15, 14, 14), g, Sm(0.0055 - s, 0.0055 + s, b)); break;
            }
            case "cheek": o = Mix(o, C(15, 15, 16), 0.85 * Sm(0.405, 0.411, ax) * Sm(0.595, 0.602, y)); break;
            case "chin": o = Mix(o, o * 0.55, 0.6 * Sm(0.588, 0.599, y)); o = Mix(o, Tn("bumper", 1.0), 0.55 * brk * Line(y - 0.5815, 0.0040, s)); break;
            case "bumperF":
            {
                o = Mix(o, C(17, 16, 16), 0.80 * Line(y - 0.4960, 0.0036, s)); o = Mix(o, Tn("clad", 1.35), 0.5 * brk * Line(y - 0.4880, 0.0030, s)); o = Mix(o, o * 0.55, 0.65 * Line(y - 0.4540, 0.0050, 0.004)); if (z < 1.9) break;
                double k = Rect(ax, y, 0.185, 0.640 - 0.35 * (0.385 - y), 0.306, 0.385, s), t = (y - 0.306) / 0.0158; t -= Floor(t); o = Mix(o, Mix(C(12, 12, 12), Tn("clad", 0.85), Line(t - 0.5, 0.20, 0.10)), 0.95 * k); break;
            }
            case "bumperR": o = Mix(o, C(17, 16, 16), 0.80 * Line(y - 0.5010, 0.0036, s)); o = Mix(o, Tn("clad", 1.35), 0.5 * brk * Line(y - 0.4930, 0.0030, s)); o = Mix(o, o * 0.55, 0.65 * Line(y - 0.4640, 0.0050, 0.004)); break;
            case "plateF.f": case "plateR.b": { bool f = n == "plateF.f"; double u = (f ? -x : x) / (f ? 0.300 : 0.308) + 0.5, v = f ? (y - 0.332) / 0.140 : (y - 0.614) / 0.152, k = f ? 2.14 : 2.03; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(40, 52, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, f ? 9 : 9, 0.018)); o = Mix(o, C(52, 62, 88), 0.75 * Line(Min(Min(u, 1 - u) * k, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * k - k * 0.37, 2) + Pow(v - 0.89, 2))))); break; }
            case "band": o = Mix(o, o * 0.45, 0.6 * Sm(0.772, 0.790, y)); break;
            case "tailLow": o = Mix(o, o * 0.60, 0.6 * Sm(0.622, 0.631, y)); o = Mix(o, o * 0.55, 0.6 * Sm(0.566, 0.552, y)); break;
            case "mirrorIn.b": case "wheelIn": case "tread": case "spareTop": case "cap": return CadArt.Detail(c, i, o);
            case "mirrorB.b": { double e = near; V3 g = Mix(C(66, 76, 88), C(158, 170, 182), Sm(-0.05, 0.05, (y - 1.022) + 0.4 * (ax - 0.918) + 0.05 * (brk - 0.5))); o = Mix(Tn("dark", 0.35), g, Sm(0.006, 0.009, e)); break; }
            // ---------------------------------------------------------- the wheel: rubber with snow at its edge, a light disc with a ring of slots
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 6, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.005 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.2125)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.252) / 0.014, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.234, 0.0028, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.278, 0.0038, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.010, r - 0.2125)));
                    double edge = Sm(0.282, 0.322, rr + 0.070 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.235, 0.29, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots));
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
                double w = back ? p.y - (front ? 0.880 : 0.850) : p.z - (front ? 0.175 : -0.930); if (k < wide + 0.004) { if (w > 0) o = Mix(o, Tn("seat", 0.62 + 0.3 * brk), 0.85); o = Mix(o, o * 0.35, 0.80 * Line(w, 0.0044, 0.003)); o = Mix(o, Tn("seat", 1.35), 0.45 * brk * Line(w - 0.0090, 0.0032, 0.002)); } break;
            }
            case "ceiling": { double k = Min(0.400 - ax, Min(p.z + 0.205, 0.220 - p.z)); o = Mix(o, o * 0.45, 0.70 * Line(k, 0.0040, 0.003)); break; }
            case "floor":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double k = Rect(ax, z, 0.160, 0.660, 0.030, 0.405, 0.004), t = x / 0.030; t -= Floor(t); if (k > 0) { V3 m = Mix(C(17, 16, 16), C(43, 40, 39), 0.35 + 0.5 * brk) * (1 - 0.45 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(116, 118, 122), 0.50 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } break;
            }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "dashTop": { double k = Rect(ax, z, 0.445, 0.660, 0.660, 0.760, s), t = x / 0.0155; t -= Floor(t); o = Mix(o, Mix(C(10, 9, 9), Tn("dash", 0.7), Line(t - 0.5, 0.20, 0.10)), 0.85 * k); break; }
            case "glove": { double k = Min(Min(x - 0.180, 0.640 - x), Min(y - 0.780, 0.843 - y)); o = Mix(o, C(12, 11, 11), 0.8 * (1 - Sm(0.0015, 0.0045, k))); o = Mix(o, Tn("trim", 1.0), 0.45 * brk * Line(y - 0.8405, 0.0018, s)); o = Mix(o, C(12, 10, 9), 0.75 * Line(y - 0.8140, 0.0024, s)); break; }
            case "cardF": case "cardB":
            {
                bool f = n == "cardF"; double w = WoodAt(z, y, f); o = Mix(o, o * 0.30, 0.80 * Line(w, 0.0030, 0.002)); o = Mix(o, Tn("trim", 1.0), 0.40 * brk * Line(w - 0.0046, 0.0016, s)); double c0 = f ? 0.200 : -0.720;
                // the handle in its black box, the cushion with its seam, the pocket below
                double hx = (z - (f ? 0.330 : -0.480)) / 0.070, hy = (y - 0.840) / 0.018; { double k = Rect(hx, hy, -1, 1, -1, 1, 0.05); o = Mix(o, C(16, 16, 17), 0.92 * k); o = Mix(o, bar, k * Rect(hx, hy, -0.75, 0.35, -0.38, 0.30, 0.06)); }
                double e = 0.735 - 0.045 * Sm(0, 0.40, Abs(z - c0)); o = Mix(o, o * 0.45, 0.70 * Line(y - e, 0.0042, 0.003)); o = Mix(o, Tn("card", 1.25), 0.45 * brk * Line(y - e - 0.0085, 0.0030, 0.002)); double top = f ? 0.545 : 0.520; o = Mix(o, o * 0.40, 0.75 * Line(y - top, 0.0044, 0.003) * In(z, c0 - 0.36, c0 + 0.36, 0.01)); o = Mix(o, Tn("card", 1.25), 0.45 * brk * Line(y - top + 0.0085, 0.0030, 0.002) * In(z, c0 - 0.36, c0 + 0.36, 0.01)); o = Mix(o, o * 0.72, 0.6 * Sm(0.465, 0.400, y)); break;
            }
            case "cardB2": { o = Mix(o, o * 0.45, 0.70 * Line(y - 0.695, 0.0042, 0.003)); break; }
            case "console":
            {
                double t = x / 0.0230; if (p.z > 0.436 - 0.001 && p.y > 0.700)
                {
                    // wood from the dashboard down: three switches (the mod puts its own on them), a row of buttons
                    o = Mix(o, C(14, 12, 11), 0.8 * Line(y - 0.7225, 0.0030, s)); foreach (double e in new[] { -0.070, 0, 0.070 }) o = Mix(o, C(14, 14, 15), 0.92 * Rect(x, y, e - 0.0170, e + 0.0170, 0.7980, 0.8320, s));
                    t = (x + 0.066) / 0.0190; double k = Rect(x, y, -0.066, 0.029, 0.7480, 0.7640, s), g = t - Floor(t); o = Mix(o, Mix(C(16, 16, 17), C(70, 71, 74), 0.6 * Line(g - 0.5, 0.16, 0.10) * Line(y - 0.7560, 0.0032, 0.002)), k); o = Mix(o, C(14, 13, 12), 0.75 * k * Line(g < 0.5 ? g : g - 1, 0.06, 0.04)); o = Mix(o, C(16, 16, 17), 0.92 * Rect(x, y, 0.052, 0.078, 0.7400, 0.7800, s)); o = Mix(o, C(168, 46, 32), 0.85 * Rect(x, y, 0.056, 0.074, 0.7640, 0.7760, s)); break;
                }
                if (p.z > 0.350)
                {
                    // the radio, a bright strip and the ashtray
                    double k = Rect(x, y, -0.090, 0.090, 0.6400, 0.7000, s); o = Mix(o, C(13, 13, 14), 0.95 * k); if (k > 0.3) { o = Mix(o, Mix(C(70, 84, 66), C(116, 134, 104), brk), Rect(x, y, -0.052, 0.052, 0.6640, 0.6790, s)); foreach (double yy in new[] { 0.6890, 0.6510 }) { double g = (x + 0.080) / 0.0200; g -= Floor(g); if (x > -0.080 && x < 0.080) o = Mix(o, C(92, 92, 94), 0.8 * Rect(g, y, 0.16, 0.84, yy - 0.0042, yy + 0.0042, 0.0012)); } foreach (double e in new[] { -0.071, 0.071 }) { double r = Sqrt((x - e) * (x - e) + (y - 0.6710) * (y - 0.6710)); o = Mix(o, C(118, 118, 120), 1 - Sm(0.0072 - s, 0.0072 + s, r)); o = Mix(o, C(26, 26, 27), 1 - Sm(0.0048 - s, 0.0048 + s, r)); } }
                    o = Mix(o, Tn("trim", 1.15), 0.80 * Rect(x, y, -0.090, 0.090, 0.6260, 0.6340, s)); o = Mix(o, o * 0.45, 0.75 * Line(Max(ax - 0.090, Abs(y - 0.595) - 0.022), 0.0030, 0.002)); break;
                }
                if (p.z > 0.045 && ax < 0.110)
                {
                    double k = Rect(ax, z, -1, 0.086, 0.064, 0.298, s); o = Mix(o, C(12, 11, 10), 0.8 * Line(Min(0.088 - ax, Min(z - 0.062, 0.300 - z)), 0.0030, s)); double g = Rect(ax, z, -1, 0.026, 0.130, 0.262, s); o = Mix(o, C(14, 14, 15), 0.95 * g); o = Mix(o, C(5, 5, 6), 0.9 * Rect(x, z, -0.006, 0.006, 0.140, 0.252, s)); for (int e = 0; e < 5; e++) o = Mix(o, C(178, 174, 160), 0.8 * Rect(x, z, 0.0125, 0.0190, 0.1530 + 0.0220 * e, 0.1590 + 0.0220 * e, s)); foreach (double e in new[] { -0.052, 0, 0.052 }) o = Mix(o, C(15, 15, 16), 0.92 * Rect(x, z, e - 0.0140, e + 0.0140, 0.080, 0.108, s)); break;
                }
                if (p.z < -0.05) { o = Mix(o, o * 0.45, 0.70 * Line(ax - 0.092, 0.0036, 0.003)); o = Mix(o, Tn("vinyl", 1.35), 0.4 * brk * Line(ax - 0.0845, 0.0028, 0.002)); }
                break;
            }
            case "hub.f": { double r = Sqrt(q.x * q.x + q.y * q.y); double cx = (c.S.X0 + c.S.X1) / 2, cy = (c.S.Y0 + c.S.Y1) / 2, u = q.x - cx, v = q.y - cy; o = Mix(o, C(8, 8, 9), 0.75 * Line(v - 0.004, 0.0022, s) * Sm(0.034, 0.038, Abs(u))); r = Sqrt(u * u + v * v); o = Mix(o, C(8, 8, 9), 0.80 * Line(r - 0.0310, 0.0024, s)); o = Mix(o, Tn("wheelrim", 1.25), 0.45 * brk * Line(r - 0.0265, 0.0022, s)); o = Mix(o, C(8, 8, 9), 0.6 * Line(Min(0.092 - Abs(u), 0.046 - Abs(v)), 0.0020, s)); break; }
            case "ring": o = o * (0.88 + 0.24 * Nz.F(p.x * 90, p.y * 90, p.z * 90, 2)); break;
        }
        if (n.StartsWith("armF") || n.StartsWith("armB")) o = Mix(o, o * 0.5, 0.6 * Line(Abs(p.x) - 0.742, 0.0030, 0.002));
        else if (n.StartsWith("handleF.r") || n.StartsWith("handleB.r")) { o = Mix(o, C(24, 23, 22), 0.85 * Line(y - (n[6] == 'F' ? 0.829 : 0.839), 0.0045, s)); }
        else if (n.StartsWith("brake.") || n.StartsWith("park.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.8 + p.z * 0.6) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }
    static readonly List<V2> archF = Arch(Men.arF), archR = Arch(Men.arR);
    static List<V2> Arch(V2[] a) { var l = new List<V2>(); foreach (V2 p in a) if (p.y > 0.52) l.Add(p); return l; }

    static V3 Vent(V3 o, double x, double y, double x0, double x1, double y0, double y1, double s) { double k = Rect(x, y, x0, x1, y0, y1, s), t = (x - x0) / 0.0165, u = (y - y0) / ((y1 - y0) / 2.0); t -= Floor(t); o = Mix(o, C(10, 10, 10), 0.75 * Rect(x, y, x0 - 0.004, x1 + 0.004, y0 - 0.004, y1 + 0.004, 0.002)); V3 g = Mix(C(9, 9, 10), C(62, 61, 62), Line(t - 0.5, 0.17, 0.10)); g = Mix(g, C(78, 77, 78), 0.8 * Line(u - 1, 0.13, 0.06)); return Mix(o, g, k); }
    /// <summary>The dashboard from door to door: over the ledge vents and the black panel of the gauges, under it a long strip of wood.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        double ax = Abs(x); if (y > 0.945) return o;
        if (y > 0.8535)
        {
            if (x > -0.622 && x < -0.148) { double k = Rect(x, y, Men.WinX0 - 0.004, Men.WinX1 + 0.004, Men.WinY0 - 0.002, Men.WinY1 + 0.003, s); o = Mix(o, C(9, 9, 10), 0.9 * k); return Mix(o, Tn("dark", 1.1), 0.5 * brk * Line(Max(Abs(x + 0.385) - 0.2135, Abs(y - 0.898) - 0.040), 0.0024, s)); }
            o = Vent(o, x, y, 0.655, 0.755, 0.8730, 0.9180, s); o = Vent(o, x, y, -0.755, -0.655, 0.8730, 0.9180, s); if (ax < 0.135) { o = Vent(o, x, y, 0.006, 0.118, 0.8720, 0.9120, s); o = Vent(o, x, y, -0.118, -0.006, 0.8720, 0.9120, s); } if (x > 0.15 && x < 0.64) o = Mix(o, Tn("dash", 1.15), 0.30 * brk * Line(y - 0.915, 0.006, 0.006)); return o;
        }
        if (y > 0.7755)
        {
            o = Mix(o, C(12, 10, 9), 0.75 * Line(y - 0.8140, 0.0024, s)); o = Mix(o, Tn("trim", 1.0), 0.45 * brk * Line(y - 0.8455, 0.0018, s)); o = Vent(o, x, y, 0.668, 0.765, 0.7900, 0.8360, s); o = Vent(o, x, y, -0.765, -0.700, 0.7900, 0.8360, s);
            // the round switch of the lamps, the lock of the ignition
            { double d = Sqrt(Pow(x + 0.655, 2) + Pow(y - 0.812, 2)); o = Mix(o, C(12, 12, 13), 1 - Sm(0.0205 - s, 0.0205 + s, d)); o = Mix(o, C(74, 74, 76), 0.8 * Line(d - 0.0165, 0.0014, s)); o = Mix(o, C(196, 192, 180), 0.8 * Rect(x, y, -0.6572, -0.6528, 0.8120, 0.8260, s)); }
            { double d = Sqrt(Pow(x + 0.205, 2) + Pow(y - 0.812, 2)); o = Mix(o, C(12, 12, 13), 1 - Sm(0.0200 - s, 0.0200 + s, d)); o = Mix(o, Tn("trim", 0.9), 0.9 * Line(d - 0.0145, 0.0022, s)); } return o;
        }
        return Mix(o, C(12, 11, 11), 0.4);
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(208, 205, 192), dim = C(126, 124, 116), red = C(192, 60, 40), amber = C(206, 140, 58);
    /// <summary>The needles turn around the middle of their dials: this far to each side.</summary>
    public const double Reach = 128, ReachFuel = 58; const int Top = 140;
    public const double ClockY = -0.0188, ClockR = 0.0122;
    static int DialTop => Unit.Of(240, 140); static int DialStep => Unit.Of(40, 20);
    static V3 Dial(int which, double x, double y, double soft)
    {
        double r = Sqrt(x * x + y * y), a = Atan2(x, y) * 180 / PI; V3 o = Mix(C(17, 17, 18), C(11, 11, 12), Sm(0.2, 1.0, r / Men.DialR)); o = Mix(o, C(64, 64, 66), 0.9 * Line(r - Men.DialR + 0.0006, 0.0006, soft));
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
        tick(Reach, 24, 0.0298, 0.0328, 0.0005, dim); tick(Reach, 12, 0.0288, 0.0328, 0.0007, ink); tick(Reach, 6, 0.0276, 0.0328, 0.0010, ink); if (a > Reach * 0.67 && a < Reach + 1) o = Mix(o, red, In(r, 0.0300, 0.0328, soft)); for (int i = 0; i <= 6; i++) { double b = (-Reach + 2 * Reach * i / 6.0) * PI / 180; o = Mix(o, i > 5 ? red : ink, Mid(i.ToString(), x - 0.0225 * Sin(b), y - 0.0225 * Cos(b) + 0.0028, 0.0056, 0.0008, soft)); }
        // a small clock below: the mod puts its hands on it
        { double cy = y - ClockY, cr = Sqrt(x * x + cy * cy), an = Atan2(x, cy) / (2 * PI) * 12, d = Abs(an - Round(an)) * cr * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; o = Mix(o, C(9, 9, 10), 1 - Sm(ClockR - soft, ClockR + soft, cr)); o = Mix(o, dim, 1 - Sm(0.0004 - soft, 0.0004 + soft, Abs(cr - ClockR))); double hw = q ? 0.0007 : 0.0004; o = Mix(o, ink, (1 - Sm(hw - soft, hw + soft, d)) * In(cr, q ? 0.0088 : 0.0098, 0.0114, soft)); }
        return o;
    }
    static V3 Panel(double x, double y, double soft)
    {
        for (int k = 0; k < 3; k++) { double dx = x - Men.DialX[k], dy = y - Men.DialY; if (dx * dx + dy * dy < Men.DialR * Men.DialR) return Dial(k, dx, dy, soft); }
        V3 o = C(20, 20, 21); double m = (Men.DialX[1] + Men.DialX[2]) / 2, l = (Men.DialX[0] + Men.DialX[1]) / 2;
        // right of the speed an empty box: the mod shows the gear there; on the left four small lamps
        o = Mix(o, dim, Rect(x, y, m - 0.0150, m + 0.0150, Men.DialY - 0.0165, Men.DialY + 0.0165, soft)); o = Mix(o, C(9, 9, 10), Rect(x, y, m - 0.0142, m + 0.0142, Men.DialY - 0.0157, Men.DialY + 0.0157, soft)); for (int k = 0; k < 4; k++) o = Mix(o, k == 0 ? red * 0.55 : k == 1 ? amber * 0.55 : C(48, 60, 48), Rect(x, y, l - 0.0065, l + 0.0065, Men.DialY + 0.0165 - 0.0115 * k - 0.0035, Men.DialY + 0.0165 - 0.0115 * k + 0.0035, soft)); return o;
    }
    static byte[] Gauges()
    {
        int w = Men.DashW, h = Men.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 14; o[i + 3] = 255; } double q = 1 / Men.DashDpm; const int S = 2; int ph = (int)Round((Men.WinY1 - Men.WinY0) * Men.DashDpm);
        Parallel.For(0, Min(h, ph + 2), j => { for (int i = 0; i < w; i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = Men.WinX0 + (i + (a % S + 0.5) / S) * q, y = Men.WinY1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0006; c = c + Panel(x + wb, y - wb, 0.00026); } c = c * (1.0 / (S * S)); double n = Nz.F(i * 0.05, j * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.12 * Sm(0.55, 0.78, n)); int k = (j * w + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } });
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 29); Easel.PngA(Path.Combine(folder, "men_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "men_lore_dash.png"), Men.DashW, Men.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "men_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}
