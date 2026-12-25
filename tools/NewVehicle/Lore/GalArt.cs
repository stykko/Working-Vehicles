using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple hardtop of 1964: burgundy that the sun has turned dull and chalky, a grey strip along the side that thins out to a line,
/// a cabin in ivory vinyl with a black dashboard. Everything small is drawn here: strips, grille, lamps, plate, dials, pleats. Metres of the model.
/// </summary>
static class GalArt
{
    static readonly V3[] Chalk = Easel.R(52, 33, 39, 90, 63, 70, 122, 93, 99, 162, 138, 142), Black = Easel.R(12, 13, 15, 27, 29, 32, 47, 50, 54, 88, 92, 97), Ribs = Easel.R(16, 17, 19, 40, 42, 45, 74, 77, 81, 120, 123, 127);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        a("paint", new double[] { 27, 11, 17, 61, 25, 36, 92, 45, 56, 142, 101, 108 }); a("roof", new double[] { 29, 13, 19, 64, 28, 39, 95, 49, 60, 145, 105, 112 }); a("trunkface", new double[] { 22, 10, 14, 49, 21, 30, 77, 38, 47, 126, 90, 96 });
        a("trim", new double[] { 50, 53, 58, 97, 102, 108, 142, 147, 152, 188, 192, 195 }); a("seat", new double[] { 76, 72, 65, 133, 128, 118, 173, 168, 157, 202, 198, 188 }); a("vinyl", new double[] { 72, 69, 63, 126, 122, 113, 164, 160, 150, 193, 189, 180 });
        a("card", new double[] { 74, 71, 65, 130, 126, 117, 169, 165, 155, 197, 193, 184 }); a("dash", new double[] { 12, 13, 15, 28, 30, 33, 49, 52, 56, 92, 96, 101 }); a("cloth", new double[] { 74, 71, 65, 124, 120, 111, 158, 154, 144, 184, 180, 171 }); a("carpet", new double[] { 13, 12, 12, 28, 26, 26, 45, 43, 42, 72, 70, 68 });
        a("wheelrim", new double[] { 11, 11, 12, 25, 26, 28, 44, 46, 50, 82, 85, 90 }); a("strip", new double[] { 62, 64, 67, 112, 114, 117, 154, 156, 158, 192, 194, 195 }); a("spoke", new double[] { 48, 51, 55, 98, 102, 106, 148, 152, 155, 190, 193, 195 }); a("knob", new double[] { 108, 106, 97, 162, 159, 148, 196, 193, 182, 220, 218, 208 });
        Easel.how["paint"] = new[] { 0.36, 0.24, 0.34, 0.60, 0.16, 0.16, 0.30, 0.65 }; Easel.how["roof"] = new[] { 0.40, 0.18, 0.30, 0.50, 0.10, 0.12, 0.2, 0.65 }; Easel.how["trunkface"] = new[] { 0.34, 0.14, 0.34, 0.70, 0.12, 0.05, 0.3, 0.5 };
        Easel.how["seat"] = new[] { 0.38, 0.22, 0.24, 0.85, 0.12, 0.09, 0.15, 0.35 }; Easel.how["vinyl"] = new[] { 0.36, 0.20, 0.28, 0.80, 0.10, 0.09, 0.15, 0.35 }; Easel.how["card"] = new[] { 0.38, 0.18, 0.28, 0.75, 0.10, 0.09, 0.1, 0.35 }; Easel.how["cloth"] = new[] { 0.40, 0.14, 0.28, 0.65, 0.0, 0.10, 0.1, 0.25 };
        Easel.how["strip"] = new[] { 0.46, 0.08, 0.40, 0.4, 0.1, 0.01, 0, 0.4 }; Easel.how["spoke"] = new[] { 0.50, 0.10, 0.34, 0.4, 0.1, 0.01, 0, 0.4 }; Easel.how["knob"] = new[] { 0.50, 0.20, 0.20, 0.4, 0.1, 0.01, 0, 0.2 };
        Easel.AxF = Gal.AxF; Easel.AxR = Gal.AxR; Easel.HubY = Gal.HubY;
        // light on the shoulder, dark under the upper fold, the lower one catches the light of the ground
        Easel.Bands = p => { double u = p.y - Gal.Up(p.z), l = p.y - Gal.Lo(Min(p.z, 1.11)); return u > 0 ? 0.12 : -0.18 * Exp(-Pow((u + 0.022) / 0.034, 2)) + 0.12 * Exp(-Pow((l - 0.060) / 0.036, 2)) + (p.z < 1.10 ? 0.12 * Exp(-Pow((l + 0.030) / 0.030, 2)) : 0) - 0.16 * Exp(-Pow((p.y - 0.42) / 0.065, 2)); };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    // ------------------------------------------------------------------ where the sun took the shine: x, z, half its width, half its length
    static readonly double[][] roofSpots = { new[] { 0.20, -0.62, 0.42, 0.34 }, new[] { -0.52, -0.10, 0.20, 0.20 } }, hoodSpots = { new[] { -0.30, 1.42, 0.30, 0.34 }, new[] { 0.46, 1.86, 0.20, 0.24 }, new[] { 0.42, 1.12, 0.16, 0.10 } }, lidSpots = { new[] { 0.30, -2.18, 0.34, 0.26 }, new[] { -0.52, -2.52, 0.18, 0.18 } };
    /// <summary>More than 0 inside a patch; its border is ragged.</summary>
    static double Spot(double[][] l, double x, double z) { double best = -9; foreach (var e in l) best = Max(best, 1 - Pow(Pow(Abs(x - e[0]) / e[2], 2.4) + Pow(Abs(z - e[1]) / e[3], 2.4), 1 / 2.4)); return best + 1.25 * (Nz.F(x * 5 + 2, z * 5, 3, 4) - 0.5) + 0.40 * (Nz.F(x * 24, z * 24 + 5, 8, 3) - 0.5); }
    /// <summary>More than 0 inside a rectangle with round corners: how far from its border.</summary>
    static double Inset(double x, double y, double x0, double x1, double y0, double y1, double r) { double dx = Max(x0 + r - x, x - x1 + r), dy = Max(y0 + r - y, y - y1 + r); return r - (dx > 0 && dy > 0 ? Sqrt(dx * dx + dy * dy) : Max(dx, dy)); }

    /// <summary>Upper and lower edge of the bright strip on fender and door.</summary>
    static readonly Func<double, double> Hi = Cad.L(2.10, 0.774, 2.05, 0.776, 1.78, 0.786, 1.48, 0.794, 1.23, 0.793, 0.785, 0.787, -0.11, 0.784, -0.46, 0.7825), Lw = Cad.L(2.10, 0.708, 2.05, 0.709, 1.78, 0.717, 1.38, 0.720, 0.985, 0.722, 0.415, 0.740, 0.017, 0.757, -0.273, 0.763, -0.46, 0.7655);

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; string n = c.Name; bool inside = c.Of == "inside" || c.Of.StartsWith("door") || c.Of == "glove";
        switch (n)
        {
            case "roof": return Mix(o, Easel.Tone(Chalk, t + 0.06), 0.80 * Sm(-0.10, 0.16, Spot(roofSpots, p.x, p.z)));
            case "hood": return Mix(o, Easel.Tone(Chalk, t + 0.06), 0.80 * Sm(-0.10, 0.16, Spot(hoodSpots, p.x, p.z)));
            case "trunk": return Mix(o, Easel.Tone(Chalk, t + 0.06), 0.80 * Sm(-0.10, 0.16, Spot(lidSpots, p.x, p.z)));
            case "shelf": case "shelfR": return inside ? Easel.Tone(Black, t + 0.12) : o;
            case "kick": return Easel.Tone(Black, t);
            case "frameIn": case "pillarA": case "pillarA2": return Easel.Tone(Easel.Ramps["trim"], t - 0.10);
            case "pillarFoot": return Easel.Tone(Easel.Ramps["trim"], t);
            case "firewall": return Easel.Tone(Easel.Ramps["paint"], t - 0.12);
            case "hoodIn": case "hoodInF": case "trunkIn": case "trunkInB": return Easel.Tone(Easel.Ramps["paint"], t - 0.04);
            case "card": case "sidePanel": return p.y < 0.470 ? Easel.Tone(Easel.Ramps["carpet"], t + 0.05) : o;
            case "sideLow": return p.y < 0.470 ? Easel.Tone(Easel.Ramps["carpet"], t) : o;
            case "wall": return Easel.Tone(Easel.Ramps["carpet"], t);
            case "console": return Abs(p.x) < 0.0985 && p.z > 0.012 && c.N[i].y > 0.5 ? Easel.Tone(Ribs, t) : o;
            case "dash": return p.y > 0.8605 && p.y < 0.9225 && Abs(p.x) < 0.745 ? Easel.Tone(Easel.Ramps["strip"], t + 0.12) : o;
            case "column": return Easel.Tone(Black, t + 0.10);
        }
        if (n.StartsWith("backF") && c.N[i].z < -0.3) return Easel.Tone(Easel.Ramps["vinyl"], t - 0.10);
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(56, 34, 28), C(116, 70, 46), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.88 * k); }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0060, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.84 + 0.5 * (brk - 0.5)); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- sides
            case "fenderF": case "door": case "quarter":
            {
                double up = Gal.Up(z), lo = Gal.Lo(Min(z, 1.11)), one = z < -2.72 ? 1 - Sm(-2.72, -2.85, z) : 1;
                o = Mix(o, o * 0.48, 0.66 * one * In(y, up - 0.026, up - 0.003, 0.0060)); o = Mix(o, Tn("paint", 1.25), 0.62 * one * (0.35 + 0.65 * brk) * Line(y - up - 0.0040, 0.0044, s));
                if (z < 1.10 && z > -2.765) { o = Mix(o, o * 0.62, 0.55 * In(y, lo + 0.003, lo + 0.024, 0.008)); o = Mix(o, Tn("paint", 1.20), 0.55 * (0.3 + 0.7 * brk) * Line(y - lo + 0.0035, 0.0038, s)); }
                // the bright strip: broad at the lamps, a line from the door on, a spear at its end
                if (z < 2.052)
                {
                    double hi = Hi(z), lw = Lw(z), mid, half; if (z < -0.46) { double e = (z + 2.555) / 0.058; half = Max(0.0085 * Min(1, (z + 2.775) / 0.16), Abs(e) < 1 ? 0.0245 * Sqrt(1 - e * e) : 0); if (z < -2.40) half = Max(half, 0.0085 + 0.0060 * Sm(-2.40, -2.50, z) * Sm(-2.70, -2.60, z)); if (z < -2.62) half = Min(half, 0.0145 * Max(0, (z + 2.778) / 0.150)); mid = 0.774; } else { mid = (hi + lw) / 2; half = (hi - lw) / 2; }
                    if (half > 0.0005)
                    {
                        double v = (y - mid) / half; V3 m = Tn("bumper", 0.92 + 0.45 * (brk - 0.5) + 0.12 * v); if (half > 0.014) { double g = v * 3.2; g -= Floor(g); m = Mix(m, m * 0.55, 0.60 * Line(g - 0.5, 0.13, 0.10) * (Abs(v) < 0.85 ? 1 : 0)); m = Mix(m, Tn("bumper", 1.25), 0.65 * brk * Line(y - mid - half + 0.0050, 0.0030, s)); }
                        o = Mix(o, o * 0.26, 0.90 * In(y, mid - half - 0.0085, mid - half + 0.001, 0.0028)); o = Mix(o, o * 0.45, 0.70 * Line(y - mid - half - 0.0022, 0.0026, 0.0025)); o = Mix(o, m, (1 - Sm(half - s, half + s, Abs(y - mid))) * (0.82 + 0.18 * brk));
                    }
                }
                if (n == "fenderF") o = Rust(p, o, 0.9 * Sm(0.44, 0.34, y) * Sm(1.20, 0.98, z));
                if (n == "quarter") { double r = Sqrt((z - Gal.AxR) * (z - Gal.AxR) + (y - Gal.HubY) * (y - Gal.HubY)); o = Rust(p, o, Max(0.95 * Sm(0.52, 0.44, y) * Sm(-2.72, -2.45, z) * Sm(-1.9, -2.05, z), 0.80 * Sm(0.44, 0.34, y) * Sm(-1.10, -0.85, z))); if (y > 0.40) o = Rust(p, o, 0.70 * Sm(0.275, 0.215, Abs(y - 0.350)) * (r < 0.52 ? 1 : 0) * Sm(0.30, 0.20, Abs(z - Gal.AxR))); }
                if (n == "door") { o = Rust(p, o, 0.75 * Sm(0.425, 0.390, y) * Sm(0.10, 0.45, z)); double hz = (z + 0.345) / 0.105, hy = (y - 0.884) / 0.022; o = Mix(o, o * 0.40, 0.75 * (1 - Sm(0.35, 1.0, hz * hz + hy * hy))); double r = Sqrt((z + 0.412) * (z + 0.412) + (y - 0.825) * (y - 0.825)); o = Mix(o, C(16, 12, 14), 1 - Sm(0.013, 0.017, r)); o = Mix(o, Tn("grey", 1.05), 1 - Sm(0.008, 0.011, r)); }
                break;
            }
            case "sill": o = Rust(p, o, 0.62 * Sm(0.372, 0.330, y) * Sm(0.30, 0.62, Nz.F(z * 2.2, 3, 7, 2))); break;
            case "fendTop": { double r = Sqrt((p.x - 0.900) * (p.x - 0.900) + (z - 0.930) * (z - 0.930)); o = Mix(o, C(20, 18, 20), 0.85 * (1 - Sm(0.014, 0.022, r))); o = Mix(o, o * 0.55, 0.6 * (1 - Sm(0.010, 0.026, Abs(p.x - 0.866))) * In(z, 1.79, 2.08, 0.02)); break; }
            // ---------------------------------------------------------- hood, lid of the trunk, roof
            case "hood":
            {
                double w = 0.150, d = ax - w, on = 1 - Sm(2.17, 2.23, z); o = Mix(o, o * 0.64, 0.55 * on * In(d, 0.002, 0.026, 0.007)); o = Mix(o, Tn("paint", 1.20), 0.52 * on * (0.3 + 0.7 * brk) * Line(d, 0.0038, s)); double v = Spot(hoodSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk);
                o = Rust(p, o, 0.50 * Sm(2.10, 2.20, z)); break;
            }
            case "roof": { double v = Spot(roofSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk); o = Mix(o, Tn("paint", 1.18), 0.40 * (0.3 + 0.7 * brk) * Line(z + 0.952, 0.0040, s)); o = Mix(o, o * 0.70, 0.45 * In(z, -0.985, -0.960, 0.006)); break; }
            case "trunk": { double v = Spot(lidSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk); o = Mix(o, o * 0.72, 0.40 * (1 - Sm(0.003, 0.016, Abs(ax - 0.60)))); break; }
            case "hoodIn": { double d = Min(Abs((z - 1.55) * 0.72 - x * 0.62), Abs((z - 1.55) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.50, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("paint", 0.80), 0.50 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("paint", 1.25), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            case "trunkIn": { double k = Min(Abs(near - 0.06), Abs(ax - 0.33)); o = Mix(o, o * 0.50, 0.7 * Line(k - 0.032, 0.009, 0.008)); o = Mix(o, Tn("paint", 0.80), 0.5 * (1 - Sm(0.010, 0.026, k))); break; }
            case "cowl": { double e = 0.959 - 0.130 * Pow(ax / 0.761, 2), t = ax / 0.0185, k = In(z, e - 0.072, e - 0.024, 0.003) * In(ax, 0.100, 0.600, 0.004); t -= Floor(t); o = Mix(o, o * 0.72, 0.6 * k); o = Mix(o, C(10, 8, 9), 0.92 * k * Line(t - 0.5, 0.26, 0.10)); break; }
            case "pillarR": { double e = p.y - (1.060 + (-1.245 - p.z) / 0.225 * 0.023); o = Mix(o, o * 0.40, 0.75 * Line(e - 0.0225, 0.0030, 0.0025) * (z < -1.235 ? 1 : 0)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), (1 - Sm(0.0190 - s, 0.0190 + s, e)) * (z < -1.235 ? 1 : 0)); break; }
            // ---------------------------------------------------------- front
            case "crest": { o = Mix(o, Tn("bumper", 1.15), 0.45 * brk * Sm(0.856, 0.868, y)); break; }
            case "grille":
            {
                double t = (y - 0.671) / 0.0172, u; t -= Floor(t); o = Mix(o, C(7, 7, 8), 0.75); o = Mix(o, Tn("bumper", 0.72 + 0.50 * (brk - 0.5) + 0.14 * Sm(0.68, 0.80, y)), Line(t - 0.5, 0.185, 0.10)); double zig = 0.0050 * (Abs(((y - 0.671) / 0.0344) % 1 * 2 - 1) * 2 - 1);
                foreach (double rx in new[] { 0.0, 0.149, 0.294, 0.438 }) { u = rx > 0 ? ax - rx - zig : ax; o = Mix(o, o * 0.35, 0.60 * Line(u - 0.0065, 0.0040, 0.003)); o = Mix(o, Tn("bumper", 0.98 + 0.4 * (brk - 0.5)), Line(u, 0.0036, s)); } o = Mix(o, o * 0.28, 0.80 * Sm(0.822, 0.838, y)); o = Mix(o, o * 0.40, 0.55 * Sm(0.500, 0.556, ax)); break;
            }
            case "lamps":
            {
                double r1 = Sqrt((x - 0.655) * (x - 0.655) + (y - 0.736) * (y - 0.736)), r2 = Sqrt((x - 0.856) * (x - 0.856) + (y - 0.733) * (y - 0.733)), t = (y - 0.671) / 0.0172; t -= Floor(t); V3 slats = Mix(C(8, 8, 9), Tn("bumper", 0.55), 0.8 * Line(t - 0.5, 0.18, 0.10)); double shell = Max(Max(1 - Sm(0.105 - s, 0.105 + s, r1), 1 - Sm(0.108 - s, 0.108 + s, r2)), Max(Sm(0.866 - s, 0.866 + s, x), 1 - Sm(0.660 - s, 0.660 + s, y)));
                V3 m = Tn("bumper", 0.80 + 0.45 * (brk - 0.5) + 0.20 * Sm(0.70, 0.82, y)); m = Mix(m, C(12, 12, 13), 0.9 * Max(1 - Sm(0.086, 0.093, r1), 1 - Sm(0.086, 0.093, r2))); m = Mix(m, C(18, 18, 20), 0.7 * Max(Line(r1 - 0.105, 0.003, s), Line(r2 - 0.108, 0.003, s) * Sm(0.875, 0.850, x))); o = Mix(slats, m, shell); break;
            }
            case "headlamp":
            {
                double r = q.Len, sx = q.x / 0.070, sy = q.y / 0.070, t = q.x / 0.0165; V3 g = Mix(C(118, 120, 117), C(200, 200, 189), Sm(-0.9, 0.7, sy + 0.35 * sx)) * (0.94 + 0.10 * Nz.F(q.x * 60, 4, 2, 2)); t -= Floor(t); g = g * (1 - 0.13 * Line(t - 0.5, 0.10, 0.10)); g = Mix(g, C(214, 220, 224), 0.75 * Sm(0.56, 0.74, Nz.F(q.x * 24 + 8, q.y * 24, 5, 3) + 0.10 * sy));
                o = Mix(g, Tn("bumper", 0.80 + 0.35 * brk - 0.25 * Sm(0.076, 0.086, r)), Sm(0.0700 - s, 0.0700 + s, r)); o = Mix(o, C(18, 18, 20), 0.88 * Line(r - 0.0695, 0.0026, s)); break;
            }
            case "shelf": if (c.Of == "body") o = Mix(o, C(196, 204, 210), 0.45 * Sm(0.50, 0.66, Nz.F(p.x * 9, p.z * 30, 4, 4))); break;
            case "bumperF":
            {
                o = Mix(o, Tn("bumper", 1.05 + 0.3 * brk), 0.60 * In(y, 0.590, 0.622, 0.010) * (z > 1.95 ? 1 : 0.5)); o = Mix(o, o * 0.36, 0.80 * Line(y - 0.5520, 0.0065, 0.005)); o = Mix(o, Tn("bumper", 1.15), 0.40 * brk * Line(y - 0.5400, 0.0030, s)); o = Mix(o, o * 0.62, 0.45 * Sm(0.485, 0.430, y));
                if (z > 2.05) { double k = Inset(ax, y, -1, 0.150, 0.494, 0.536, 0.010); o = Mix(o, C(13, 13, 14), 0.92 * Sm(-s, s, k)); k = Inset(ax, y, 0.645, 0.766, 0.478, 0.538, 0.014); o = Mix(o, o * 0.35, 0.8 * Sm(-0.0055, -0.0015, k)); o = Mix(o, Tn("bumper", 1.0), Sm(-0.0030 - s, -0.0030 + s, k)); k = Inset(ax, y, 0.655, 0.756, 0.487, 0.529, 0.010); o = Mix(o, C(24, 23, 22), Sm(-0.0030, 0.0005, k)); o = Mix(o, Mix(C(128, 124, 110), C(190, 187, 170), 0.35 * brk + 0.65 * Sm(0.490, 0.526, y)), Sm(0.0010, 0.0010 + 2 * s, k)); foreach (double bx in new[] { 0.260, 0.800 }) { double r = Sqrt((ax - bx) * (ax - bx) + (y - 0.590) * (y - 0.590)); o = Mix(o, o * 0.45, 0.7 * Line(r - 0.0085, 0.0018, s)); } }
                break;
            }
            // ---------------------------------------------------------- back
            case "tunnel": { double r = Sqrt((p.x - 0.773) * (p.x - 0.773) + (p.y - 0.787) * (p.y - 0.787)) + 0.5 * wob; o = Mix(o, o * 0.40, 0.80 * Line(r - 0.1425, 0.0035, 0.003)); o = Mix(o, Tn("bumper", 0.92 + 0.45 * (brk - 0.5) + 0.25 * Sm(0.76, 0.90, p.y)), 1 - Sm(0.1390 - s, 0.1390 + s, r)); o = Mix(o, C(12, 11, 12), 0.9 * (1 - Sm(0.1105, 0.1155, r))); break; }
            case "tail":
            {
                double r = q.Len, a = Atan2(q.y, q.x) / (2 * PI) * 16; a -= Floor(a); V3 red = Tn("tail", 0.36 + 0.5 * (brk - 0.5) + 0.18 * Sm(-0.06, 0.06, q.y)); red = Mix(red, red * 0.45, 0.65 * Line(a - 0.5, 0.10, 0.07) * In(r, 0.040, 0.074, 0.003)); red = Mix(red, C(196, 200, 203), 0.55 * Sm(0.62, 0.74, Nz.F(q.x * 26, q.y * 26 + 3, 5, 3)));
                V3 eye = Mix(C(112, 112, 108), C(188, 188, 180), 0.35 * brk + 0.65 * Sm(-0.03, 0.03, q.y)); double b = Atan2(q.y, q.x) / (2 * PI) * 20; b -= Floor(b); eye = Mix(eye, eye * 0.55, 0.65 * Line(b - 0.5, 0.14, 0.08) * Sm(0.010, 0.016, r)); red = Mix(eye, red, Sm(0.0330 - s, 0.0330 + s, r)); red = Mix(red, C(18, 12, 12), 0.80 * Line(r - 0.0340, 0.0024, s));
                o = Mix(red, Mix(C(22, 21, 22), Tn("dark", 0.8), 0.6 * brk), Sm(0.0775 - s, 0.0775 + s, r)); o = Mix(o, Tn("bumper", 0.95 + 0.45 * (brk - 0.5) + 0.20 * Sm(-0.08, 0.10, q.y)), Sm(0.0960 - s, 0.0960 + s, r)); o = Mix(o, C(14, 12, 13), 0.7 * Line(r - 0.0775, 0.0024, s)); break;
            }
            case "band": case "bandUp": case "bandLow": case "fuel":
            {
                double t = (y - 0.739) / 0.0129, k = Min(0.637 - ax, Min(y - 0.739, 0.829 - y)); t -= Floor(t); o = Mix(o, o * 0.35, 0.75 * Sm(-0.0085, -0.0035, k)); o = Mix(o, Mix(Tn("grey", 0.50), Tn("bumper", 0.92 + 0.40 * (brk - 0.5)), Line(t - 0.5, 0.30, 0.12)), Sm(-s, s, k)); o = Mix(o, Tn("bumper", 1.05 + 0.4 * (brk - 0.5)), Line(k - 0.0035, 0.0042, s)); o = Mix(o, C(20, 13, 15), 0.80 * Line(y - 0.8560, 0.0036, 0.003)); o = Mix(o, o * 0.45, 0.65 * Sm(0.884, 0.899, y)); o = Mix(o, o * 0.50, 0.55 * Sm(0.704, 0.690, y));
                if (n != "fuel") o = Mix(o, C(14, 12, 13), 0.80 * Line(ax - Gal.FlapX, 0.0026, 0.002) * In(y, Gal.FlapY0, Gal.FlapY1, 0.002)); break;
            }
            case "trunkLip": { double r = Sqrt(x * x + (y - 0.926) * (y - 0.926)); o = Mix(o, C(16, 16, 18), 0.85 * (1 - Sm(0.0125, 0.0160, r))); o = Mix(o, bar, 1 - Sm(0.0095 - s, 0.0095 + s, r)); break; }
            case "bumperR": { o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.60 * In(y, 0.660, 0.684, 0.006) * (ax < 0.80 ? 1 : 0.4)); o = Mix(o, o * 0.40, 0.70 * Line(y - 0.6225, 0.0060, 0.005) * (ax < 0.90 ? 1 : 0)); o = Mix(o, o * 0.62, 0.50 * Sm(0.570, 0.520, y)); if (z < -2.85) { double k = Inset(ax, y, -1, 0.168, 0.480, 0.640, 0.012); o = Mix(o, C(16, 16, 17), 0.85 * Sm(-0.002, 0.002, k)); } break; }
            case "finSide": foreach (double[] e in new[] { new[] { -2.862, 0.660 }, new[] { -2.795, 0.532 } }) { double r = Sqrt((z - e[0]) * (z - e[0]) + (y - e[1]) * (y - e[1])); o = Mix(o, o * 0.45, 0.7 * Line(r - 0.0080, 0.0018, s)); } break;
            case "plateR.b": { double u = x / 0.305 + 0.5, v = (y - 0.485) / 0.150; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(66, 34, 40), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 11, 0.018)); o = Mix(o, C(72, 46, 50), 0.75 * Line(Min(Min(u, 1 - u) * 2.0, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * 2.0 - 0.74, 2) + Pow(v - 0.89, 2))))); break; }
            case "mirrorIn.b": case "wheelIn": case "tread": case "spareTop": case "cap": return CadArt.Detail(c, i, o);
            case "mirrorB": { double u = (q.x - c.S.X0) / (c.S.X1 - c.S.X0), v = (q.y - c.S.Y0) / (c.S.Y1 - c.S.Y0); o = Mix(C(74, 86, 98), C(166, 178, 188), Sm(-0.2, 1.1, v + 0.4 * u - 0.3 + 0.4 * (brk - 0.5))); o = Mix(o, Tn("grey", 0.7), 1 - Sm(0.002, 0.004, near)); break; }
            // ---------------------------------------------------------- the wheel: rubber with rough snow at its edge, five plain spokes over black steel
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 11, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.206)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.262) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.233, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.300, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.014, r - 0.206)));
                    double edge = Sm(0.306, 0.348, rr + 0.075 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.235, 0.30, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots)); break;
                }
                double h = (a / (2 * PI) + 0.25) * 5; h -= Floor(h); double d = Abs(h - 0.5) / 5 * 2 * PI * r, w = 0.0125 + 0.0110 * Sm(0.090, 0.165, r) + 0.012 * Sm(0.060, 0.030, r); V3 deep = Mix(C(11, 11, 12), C(34, 34, 36), 0.35 + 0.9 * m + 0.4 * Exp(-Pow((d - w - 0.022) / 0.012, 2)));
                double sh = 0.74 + 0.30 * Exp(-Pow(d / 0.0045, 2)) - 0.34 * Sm(w - 0.006, w, d) + 0.30 * m + 0.10 * sa; V3 k5 = Tn("bumper", sh); double sp = 1 - Sm(w - s, w + s, d); o = Mix(deep, k5, sp); double hub = 1 - Sm(0.046 - s, 0.046 + s, rr); o = Mix(o, Tn("bumper", 0.80 + 0.30 * Exp(-Pow((rr - 0.040) / 0.005, 2)) - 0.45 * Exp(-Pow((rr - 0.030) / 0.0035, 2)) + 0.3 * m), hub);
                double g = (a / (2 * PI) + 0.25) * 5 + 0.5; g -= Floor(g); double nx = r * Cos((g - 0.5) / 5 * 2 * PI) - 0.0640, ny = r * Sin((g - 0.5) / 5 * 2 * PI), nd = Sqrt(nx * nx + ny * ny); o = Mix(o, Tn("bumper", 0.72), 1 - Sm(0.0085 - s, 0.0085 + s, nd)); o = Mix(o, C(10, 10, 11), 0.7 * (1 - Sm(0.003, 0.005, nd)));
                double rim = Sm(0.1630 - s, 0.1630 + s, rr); o = Mix(o, o * 0.4, 0.6 * Line(rr - 0.1600, 0.0035, 0.003)); o = Mix(o, Tn("bumper", 0.70 + 0.45 * Exp(-Pow((rr - 0.200) / 0.0050, 2)) - 0.44 * Exp(-Pow((rr - 0.189) / 0.0050, 2)) + 0.22 * Exp(-Pow((rr - 0.172) / 0.006, 2)) + 0.36 * m), rim); o = Mix(o, C(92, 60, 44), 0.55 * Sm(0.62, 0.74, Nz.F(q.x * 20 + 7, q.y * 20, 5, 4)));
                o = Mix(o, C(188, 197, 206), 0.82 * Sm(0.58, 0.68, u + 0.18 * (f - 0.5) + 0.06 * Sm(0.02, -0.16, q.y))); break;
            }
            // ---------------------------------------------------------- inside
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"); if (back && c.N[i].z < -0.3) { o = Mix(o, o * 0.55, 0.7 * Line(p.y - 0.70, 0.006, 0.006)); break; }
                o = Mix(o, C(92, 84, 72), 0.30 * Sm(0.52, 0.70, Nz.F(p.x * 5 + 3, p.y * 5, p.z * 5, 4))); double cx = front ? 0.425 : 0.3335, u = ax - cx, k = back ? Inset(u, p.y, -0.168, 0.168, front ? 0.600 : 0.560, front ? 0.935 : 0.915, 0.055) : front ? Inset(u, p.z, -0.172, 0.172, -0.330, 0.165, 0.060) : Inset(u, p.z, -0.200, 0.200, -1.400, -0.945, 0.060);
                double sag = 0.0022; if (k > 0) { double t = back ? p.y / 0.0385 : u / 0.0385 + 0.5; t -= Floor(t); o = Mix(o, o * 0.50, 0.72 * (1 - Sm(sag, sag + 0.0085, Abs(t - 0.5) * 0.0385)) * (0.55 + 0.45 * brk) * Sm(0, 0.010, k)); o = Mix(o, Tn("seat", 1.28), 0.30 * brk * Line((t - 0.5) * 0.0385 - 0.0125, 0.0036, 0.003)); foreach (double e in back ? new[] { -0.085, 0.0, 0.085 } : front ? new[] { -0.205, -0.080, 0.045 } : new[] { -1.250, -1.100 }) o = Mix(o, o * 0.58, 0.55 * Line((back ? u : p.z) - e, 0.0026, 0.004)); }
                o = Mix(o, o * 0.38, 0.80 * (1 - Sm(0.002, 0.009, Abs(k)))); o = Mix(o, Tn("seat", 1.35), 0.45 * (0.3 + 0.7 * brk) * Line(k + 0.0110, 0.0030, 0.002)); break;
            }
            case "ceiling": foreach (double e in new[] { -0.10, -0.45, -0.80 }) { o = Mix(o, o * 0.50, 0.75 * (1 - Sm(0.002, 0.014, Abs(p.z - e)))); o = Mix(o, Tn("cloth", 1.2), 0.35 * Line(p.z - e - 0.017, 0.005, 0.004)); } o = Mix(o, C(84, 70, 52), 0.40 * Sm(0.60, 0.74, Nz.F(p.x * 3.2 + 8, p.z * 3.2, 5, 4))); break;
            case "floor":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double k = Rect(ax, z, 0.165, 0.690, 0.060, 0.405, 0.004), t = x / 0.030; t -= Floor(t); if (k > 0) { V3 m = Mix(C(22, 22, 23), C(50, 50, 52), 0.35 + 0.5 * brk) * (1 - 0.45 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(116, 118, 122), 0.50 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } break;
            }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "dashTop": { double k = Rect(x, q.y, 0.060, 0.560, 0.085, 0.165, 0.003), t = x / 0.0125; t -= Floor(t); if (k > 0) o = Mix(o, Mix(o * 0.55, Tn("dash", 0.95), Line(t - 0.5, 0.22, 0.10)), 0.8 * k); break; }
            case "glove": { double k = Min(Min(x - 0.300, 0.735 - x), Min(y - 0.866, 0.917 - y)); o = Mix(o, C(14, 14, 16), 0.85 * (1 - Sm(0.0010, 0.0040, k))); o = Mix(o, o * 0.55, 0.55 * Line(k - 0.0085, 0.0016, 0.001)); o = Rust(p, o, 0.25); break; }
            case "unit.b":
            {
                double k = Min(Min(x + 0.135, 0.285 - x), Min(y - 0.732, 0.798 - y)), t = (y - 0.742) / 0.0092; t -= Floor(t); o = Mix(o, Tn("strip", 0.95 + 0.4 * (brk - 0.5)), Line(k - 0.0055, 0.0030, s)); double a = Max(Rect(x, y, -0.122, 0.020, 0.742, 0.788, s), Rect(x, y, 0.130, 0.272, 0.742, 0.788, s)); o = Mix(o, Mix(C(9, 9, 10), Tn("strip", 0.75), Line(t - 0.5, 0.20, 0.12)), a);
                foreach (double e in new[] { -0.051, 0.201 }) o = Mix(o, Tn("strip", 0.85), 0.9 * Line(x - e, 0.0022, s) * a); o = Mix(o, Tn("strip", 0.90 + 0.3 * (brk - 0.5)), Rect(x, y, 0.032, 0.118, 0.744, 0.786, s)); foreach (double e in new[] { 0.055, 0.095 }) { double d = Sqrt((x - e) * (x - e) + (y - 0.765) * (y - 0.765)); o = Mix(o, C(13, 13, 14), 1 - Sm(0.0100, 0.0125, d)); o = Mix(o, Tn("strip", 1.1), 1 - Sm(0.0045 - s, 0.0045 + s, d)); } break;
            }
            case "card": case "sidePanel":
            {
                bool f = n == "card"; if (y > 0.952) { double t = z / 0.034; t -= Floor(t); o = Mix(o, o * 0.52, 0.70 * Line(t - 0.5, 0.075, 0.09)); o = Mix(o, Tn("card", 1.28), 0.35 * brk * Line(t - 0.72, 0.07, 0.08)); } o = Mix(o, o * 0.40, 0.80 * Line(y - 0.9480, 0.0042, 0.004)); o = Mix(o, Tn("card", 1.30), 0.50 * (0.3 + 0.7 * brk) * Line(y - 0.9385, 0.0030, s));
                o = Mix(o, o * 0.32, 0.8 * Line(y - 0.4800, 0.0038, 0.003)); o = Mix(o, Tn("trim", 0.95 + 0.3 * brk), Line(y - 0.4710, 0.0055, s) * 0.92);
                if (f)
                {
                    double k = Inset(z, y, -0.350, 0.262, 0.640, 0.815, 0.045); o = Mix(o, o * 0.90, k > 0 ? 0.8 : 0); o = Mix(o, o * 0.36, 0.80 * Line(k, 0.0034, 0.003)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), 0.90 * Line(k + 0.0085, 0.0036, s)); o = Mix(o, o * 0.45, 0.6 * Line(k + 0.0150, 0.0024, 0.002));
                    o = Mix(o, C(16, 16, 17), 0.85 * Rect(z, y, 0.158, 0.232, 0.656, 0.800, 0.002)); o = Mix(o, Tn("trim", 1.0 + 0.4 * (brk - 0.5)), Rect(z, y, 0.163, 0.227, 0.661, 0.795, s)); o = Mix(o, C(20, 20, 21), Rect(z, y, 0.176, 0.214, 0.690, 0.782, s));
                }
                else { o = Mix(o, o * 0.36, 0.75 * Line(y - 0.7920, 0.0034, 0.003)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), 0.90 * Line(y - 0.8000, 0.0040, s)); double k = Inset(z, y, -0.900, -0.700, 0.838, 0.880, 0.014); o = Mix(o, o * 0.38, 0.75 * Sm(-0.0080, -0.0020, k)); o = Mix(o, Tn("card", 1.02 + 0.3 * (brk - 0.5)), Sm(-s, s, k)); o = Mix(o, o * 0.55, 0.6 * Sm(0.852, 0.840, y) * Sm(-s, s, k)); }
                break;
            }
            case "console":
            {
                if (ax < 0.0985 && c.N[i].y > 0.5)
                {
                    if (p.z > 0.012) { double k = Min(0.0985 - ax, p.z - 0.012), t = (p.z < 0.330 ? p.z : 0.330 + (p.z - 0.330) * 1.66) / 0.0165; t -= Floor(t); o = Mix(o, Mix(C(13, 13, 14), Tn("strip", 0.55), Line(t - 0.5, 0.17, 0.10)), 0.85); o = Mix(o, Tn("strip", 0.95 + 0.4 * (brk - 0.5)), Line(k - 0.0040, 0.0040, s)); double r = Sqrt(p.x * p.x + (p.z - 0.196) * (p.z - 0.196) * 0.55); o = Mix(o, C(15, 15, 16), 1 - Sm(0.046, 0.051, r)); o = Mix(o, C(46, 47, 50), 0.6 * Line(r - 0.036, 0.0030, 0.003)); o = Mix(o, C(44, 45, 48), 0.6 * Line(r - 0.022, 0.0026, 0.003)); }
                    else { double k = Min(0.0985 - ax, Min(-0.045 - p.z, p.z + 0.326)); o = Mix(o, o * 0.42, 0.75 * Line(k - 0.0140, 0.0024, 0.003)); }
                }
                break;
            }
            case "ring": { double a = Gal.SteerAt.x - p.x; o = Mix(o, C(104, 104, 104), 0.30 * Sm(0.60, 0.68, Nz.F(p.x * 34, p.y * 34, p.z * 34, 3)) * Sm(0.02, 0.14, Abs(a))); break; }
            case "hub": { double r = q.Len; o = Mix(Tn("bumper", 0.86 + 0.4 * (brk - 0.5)), o, 0.2); double t = Atan2(q.y, q.x) / (2 * PI) * 12; t -= Floor(t); o = Mix(o, C(26, 26, 28), 0.7 * Line(t - 0.5, 0.12, 0.08) * In(r, 0.0255, 0.0310, 0.0010)); o = Mix(o, C(16, 16, 18), 0.85 * Line(r - 0.0215, 0.0022, s)); o = Mix(o, C(24, 25, 28), 1 - Sm(0.0125 - s, 0.0125 + s, r)); o = Mix(o, Tn("bumper", 1.1), 1 - Sm(0.0045 - s, 0.0045 + s, r)); o = Mix(o, C(20, 20, 22), 0.6 * Sm(0.0385, 0.0415, r)); break; }
        }
        if (n.StartsWith("arm.")) { o = Mix(o, o * 0.45, 0.6 * Line(y - 0.688, 0.0030, 0.003)); }
        else if (n.StartsWith("seatF") && n.Length == 6 || n.StartsWith("backF") && n.Length == 6) { double k = n[0] == 's' ? y - 0.418 : 9; o = Mix(o, o * 0.40, 0.7 * Line(k - 0.0125, 0.0028, 0.003)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), Line(k, 0.0100, s)); }
        else if (n.StartsWith("brake.") || n.StartsWith("clutch.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); o = Mix(o, Tn("trim", 0.8), 0.8 * (1 - Sm(0.0035, 0.0055, near))); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.85 + p.z * 0.53) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); o = Mix(o, Tn("trim", 0.8), 0.8 * (1 - Sm(0.0035, 0.0055, near))); }
        return o;
    }

    /// <summary>The dashboard: a black hollow with the long window of the speed, under it a brushed strip with knobs, heater, radio and clock.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        V3 bright = Tn("strip", 1.0 + 0.4 * (brk - 0.5)), black = C(12, 13, 15); if (y > 1.011) return Mix(o, Tn("dash", 1.15), 0.30 * brk * Line(y - 1.0400, 0.0040, 0.004));
        Action<double, double, double, double, V3, double> box = (x0, x1, y0, y1, col, rim) => { o = Mix(o, bright, 0.92 * Rect(x, y, x0 - rim, x1 + rim, y0 - rim, y1 + rim, s)); o = Mix(o, col, Rect(x, y, x0, x1, y0, y1, s)); };
        Action<double, double, double, V3> knob = (cx, cy, r, col) => { double d = Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); o = Mix(o, C(12, 12, 13), 0.85 * (1 - Sm(r, r + 0.005, d))); o = Mix(o, bright, 1 - Sm(r - 0.0015 - s, r - 0.0015 + s, d)); o = Mix(o, col, 1 - Sm(r * 0.55 - s, r * 0.55 + s, d)); };
        if (y > 0.9265)
        {
            double deep = Sm(-0.735, -0.700, x) * (1 - Sm(-0.140, -0.095, x)); o = Mix(o, C(9, 10, 12), 0.80 * deep); o = Mix(o, o * 0.5, 0.6 * Sm(0.990, 1.010, y)); foreach (double cx in new[] { Gal.TubeL, Gal.TubeR }) { double r = Sqrt((x - cx) * (x - cx) + (y - Gal.TubeY) * (y - Gal.TubeY)); o = Mix(o, C(6, 6, 7), 0.9 * (1 - Sm(0.046, 0.056, r))); }
            box(Gal.WinX0 - 0.002, Gal.WinX1 + 0.002, Gal.WinY0 - 0.001, Gal.WinY1 + 0.001, black, 0.0050); return o;
        }
        if (y > 0.8565)
        {
            if (Abs(x) > 0.748) return o; double end = Inset(x, y, -0.745, 0.745, 0.8620, 0.9210, 0.012); o = Mix(C(13, 14, 16), o, Sm(-0.001, 0.0015, end)); o = Mix(o, o * 0.60, 0.5 * Line(end - 0.0060, 0.0012, 0.001));
            knob(-0.668, 0.8920, 0.0125, C(150, 152, 154)); knob(-0.610, 0.8920, 0.0125, C(150, 152, 154)); knob(-0.552, 0.8920, 0.0125, C(150, 152, 154));
            { double d = Sqrt((x + 0.245) * (x + 0.245) + (y - 0.8920) * (y - 0.8920)); o = Mix(o, C(12, 12, 13), 0.85 * (1 - Sm(0.0150, 0.0185, d))); o = Mix(o, bright, 1 - Sm(0.0135 - s, 0.0135 + s, d)); o = Mix(o, C(14, 14, 15), Rect(x, y, -0.2465, -0.2435, 0.8860, 0.8980, s)); }
            box(-0.205, -0.090, 0.8710, 0.9130, black, 0.0025); foreach (double[] e in new[] { new[] { 0.9020, -0.165 }, new[] { 0.8820, -0.118 } }) { o = Mix(o, C(120, 122, 124), 0.8 * Line(y - e[0], 0.0014, s) * In(x, -0.196, -0.099, s)); o = Mix(o, bright, Rect(x, y, e[1] - 0.0045, e[1] + 0.0045, e[0] - 0.0060, e[0] + 0.0060, s)); }
            box(-0.066, 0.160, 0.8690, 0.9150, black, 0.0025); if (x > -0.02 && x < 0.115) { o = Mix(o, C(108, 118, 110), Rect(x, y, -0.018, 0.112, 0.8925, 0.9085, s)); double t = (x + 0.018) / 0.0108; t -= Floor(t); o = Mix(o, C(24, 28, 27), 0.8 * Line(t - 0.5, 0.08, 0.06) * In(y, 0.8960, 0.9020, 0.001)); o = Mix(o, C(178, 60, 38), 0.95 * Line(x - 0.058, 0.0018, 0.001) * In(y, 0.8925, 0.9085, 0.001)); double u = (x + 0.018) / 0.026; u -= Floor(u); o = Mix(o, C(150, 151, 150), Rect(u, y, 0.12, 0.88, 0.8750, 0.8860, 0.001)); } knob(-0.044, 0.8920, 0.0140, C(40, 41, 43)); knob(0.138, 0.8920, 0.0140, C(40, 41, 43));
            box(Gal.ClockX - 0.0270, Gal.ClockX + 0.0270, 0.8660, 0.9180, black, 0.0025); if (x > 0.292) o = Mix(o, C(12, 13, 15), 0.85); return o;
        }
        return Mix(o, C(10, 10, 12), 0.45);
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(206, 203, 190), dim = C(124, 122, 114), red = C(188, 62, 42);
    /// <summary>Speed: from 0 to 120 between these places. The gear is shown by the mod in the empty box on the right.</summary>
    static int DialTop => Unit.Of(200, 120); static int DialStep => Unit.Of(40, 20);
    public const double SpeedA = -0.5620, SpeedB = -0.3200, GearX = -0.2700, GearY = 0.9680;
    static V3 Window(double x, double y, double soft)
    {
        // a grey brushed face, darker below, as the real one was silver
        V3 o = Mix(C(15, 16, 19), C(50, 53, 58), Sm(0.950, 0.976, y) * (0.72 + 0.50 * (Nz.F(x * 9, y * 420, 4, 2) - 0.5))); const double line = 0.9685; double k = (x - SpeedA) / (SpeedB - SpeedA) * DialTop / DialStep * 4, r = Max(0, Min(DialTop / DialStep * 4, Round(k))), d = Abs(x - SpeedA - (SpeedB - SpeedA) * r / (DialTop / DialStep * 4)); int g = (int)r; bool ten = g % 2 == 0, big = g % 4 == 0; double hw = big ? 0.0012 : ten ? 0.0010 : 0.0006, low = big ? 0.9590 : ten ? 0.9612 : 0.9640;
        if (y < line && y > low) o = Mix(o, ten ? ink : dim, 1 - Sm(hw - soft, hw + soft, d)); if (x > SpeedA - 0.0012 && x < SpeedB + 0.0012) o = Mix(o, ink * 0.92, 1 - Sm(0.0008 - soft, 0.0008 + soft, Abs(y - line)));
        for (int i = 0; i <= DialTop; i += DialStep) o = Mix(o, ink, Mid(i.ToString(), x - SpeedA - (SpeedB - SpeedA) * i / DialTop, y - 0.9755, 0.0128, 0.0014, soft));
        double b = Rect(x, y, -0.4670, -0.4150, 0.9430, 0.9560, soft); o = Mix(o, dim, b); o = Mix(o, C(10, 10, 12), Rect(x, y, -0.4658, -0.4162, 0.9442, 0.9548, soft)); { string n = "61947"; for (int i = 0; i < 5; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.4612 - 0.0101 * i, y - 0.9461, 0.0068, 0.0009, soft)); }
        o = Mix(o, ink * 0.75, Mid(Unit.Name, x + 0.3760, y - 0.9468, 0.0056, 0.0008, soft));
        b = Rect(x, y, GearX - 0.0260, GearX + 0.0260, GearY - 0.0145, GearY + 0.0145, soft); o = Mix(o, dim, b); return Mix(o, C(10, 10, 12), Rect(x, y, GearX - 0.0245, GearX + 0.0245, GearY - 0.0130, GearY + 0.0130, soft));
    }
    /// <summary>The needles of the round dials turn around a place below their middle, this far to each side.</summary>
    public const double PivY = -0.0140, Reach = 62, Arc = 0.0355;
    static V3 Round3(int which, double x, double y, double soft)
    {
        double size = which == 2 ? Gal.ClockR : Gal.RoundR, e = Sqrt(x * x + y * y) / size; V3 o = Mix(C(20, 22, 26), C(11, 12, 14), Sm(0.2, 1.0, e)); o = Mix(o, C(118, 121, 125), 0.85 * Line((e - 0.955) * size, 0.0011, soft));
        if (which == 2)
        {
            double r = e * size, an = Atan2(x, y) / (2 * PI) * 12, dd = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0008; return Mix(o, ink, (1 - Sm(hw - soft, hw + soft, dd)) * In(r, q ? 0.0145 : 0.0165, 0.0195, soft));
        }
        double px = x, py = y - PivY, rr = Sqrt(px * px + py * py), a = Atan2(px, py) * 180 / PI; int parts = which == 0 ? 6 : 4; double k = Max(0, Min(parts, Round((a + Reach) / (2 * Reach) * parts))), at = (-Reach + 2 * Reach * k / parts) * PI / 180, d = Abs(px * Cos(at) - py * Sin(at)); bool main = (int)k % 2 == 0;
        if (py > 0) o = Mix(o, main ? ink : dim, (1 - Sm((main ? 0.0012 : 0.0008) - soft, (main ? 0.0012 : 0.0008) + soft, d)) * In(rr, main ? 0.0292 : 0.0316, Arc, soft)); if (Abs(a) < Reach + 1) o = Mix(o, which == 0 && a > Reach * 0.62 || which == 1 && a < -Reach * 0.70 ? red : ink * 0.9, 1 - Sm(0.0009 - soft, 0.0009 + soft, Abs(rr - Arc)));
        if (which == 0) for (int i = 0; i <= 6; i += 2) { double b = (-Reach + 2 * Reach * i / 6) * PI / 180; o = Mix(o, i == 6 ? red : ink, Mid(i.ToString(), x - 0.0225 * Sin(b), y - PivY - 0.0225 * Cos(b) + 0.0036, 0.0076, 0.0010, soft)); }
        else { o = Mix(o, red, Mid("E", x + 0.0195, y + 0.0125, 0.0092, 0.0012, soft)); o = Mix(o, ink, Mid("F", x - 0.0195, y + 0.0125, 0.0092, 0.0012, soft)); }
        return o;
    }
    static byte[] Gauges()
    {
        int w = Gal.DashW, h = Gal.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 14; o[i + 2] = 16; o[i + 3] = 255; } double q = 1 / Gal.DashDpm; const int S = 2;
        Action<double, double, double, double, int, int, Func<double, double, double, V3>> draw = (x0, x1, y0, y1, left, top, f) => { int pw = (int)Round((x1 - x0) * Gal.DashDpm), ph = (int)Round((y1 - y0) * Gal.DashDpm); Parallel.For(0, Min(h - top, ph + 2), j => { for (int i = 0; i < Min(w - left, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0010; c = c + f(x + wb, y - wb, 0.00032); } c = c * (1.0 / (S * S)); double n = Nz.F((left + i) * 0.05, (top + j) * 0.09, 6, 4), wear = 0.80 + 0.34 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.15 * Sm(0.55, 0.78, n)); int k = ((top + j) * w + left + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } }); };
        draw(Gal.WinX0, Gal.WinX1, Gal.WinY0, Gal.WinY1, 0, 0, Window); for (int k = 0; k < 3; k++) { int m = k; double r = k == 2 ? Gal.ClockR : Gal.RoundR; draw(-r, r, -r, r, k * 200 + 2, Gal.RoundTop, (x, y, f) => Round3(m, x, y, f)); } return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 14); Easel.PngA(Path.Combine(folder, "gal_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "gal_lore_dash.png"), Gal.DashW, Gal.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "gal_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}