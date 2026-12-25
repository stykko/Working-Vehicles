using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple pickup of 1948: a dark working green that the sun bleached on hood and roof, a bed of worn boards between steel strips,
/// green steel and brown board inside, a tan bench. Everything small is drawn here: bars, lamps, pressed panels, ribs, dials, pleats. Metres of the model.
/// </summary>
static class G1Art
{
    static readonly V3[] Chalk = Easel.R(38, 47, 45, 72, 88, 82, 107, 126, 117, 152, 168, 158), Black = Easel.R(12, 13, 14, 27, 28, 30, 46, 48, 51, 86, 89, 93), Brown = Easel.R(38, 24, 18, 79, 53, 39, 110, 79, 60, 150, 120, 98);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v); double[] green = { 17, 26, 24, 37, 55, 49, 62, 86, 77, 112, 133, 122 };
        a("paint", green); a("roof", new double[] { 18, 27, 25, 39, 57, 51, 65, 89, 80, 115, 136, 125 }); a("trunkface", green); a("mask", new double[] { 12, 18, 17, 26, 39, 35, 44, 62, 55, 86, 105, 96 }); a("bed", new double[] { 16, 24, 22, 34, 50, 45, 57, 78, 70, 108, 126, 115 });
        a("gasket", new double[] { 11, 11, 12, 23, 23, 25, 40, 41, 43, 74, 76, 79 }); a("board", new double[] { 13, 13, 14, 28, 28, 30, 47, 48, 50, 84, 87, 90 }); a("bar", new double[] { 58, 60, 60, 108, 111, 108, 152, 154, 147, 192, 193, 185 }); a("park", new double[] { 92, 74, 44, 148, 122, 76, 188, 164, 112, 216, 200, 160 });
        a("wood", new double[] { 40, 36, 32, 78, 70, 62, 114, 104, 93, 156, 146, 134 }); a("intake", new double[] { 5, 6, 6, 11, 12, 13, 20, 21, 23, 40, 43, 45 });
        a("trim", new double[] { 50, 53, 55, 96, 100, 102, 140, 145, 146, 186, 190, 190 }); a("seat", new double[] { 55, 40, 29, 103, 77, 55, 138, 108, 80, 175, 147, 117 }); a("vinyl", new double[] { 50, 36, 26, 93, 69, 49, 126, 98, 72, 164, 136, 108 });
        a("card", new double[] { 18, 27, 25, 40, 57, 52, 66, 88, 80, 114, 134, 124 }); a("dash", new double[] { 19, 28, 26, 42, 60, 55, 70, 93, 85, 120, 141, 131 }); a("cloth", new double[] { 41, 27, 20, 80, 55, 41, 108, 79, 61, 142, 114, 94 }); a("kick", new double[] { 38, 24, 18, 78, 52, 38, 106, 76, 58, 144, 115, 94 }); a("mat", new double[] { 11, 11, 12, 24, 24, 25, 40, 41, 42, 68, 69, 70 });
        a("heater", new double[] { 92, 82, 60, 150, 137, 106, 186, 174, 141, 210, 201, 174 }); a("strip", new double[] { 20, 29, 27, 44, 62, 57, 73, 96, 88, 124, 145, 135 }); a("wheelrim", new double[] { 11, 11, 12, 25, 26, 27, 44, 45, 48, 82, 84, 88 }); a("spoke", new double[] { 11, 11, 12, 25, 26, 27, 44, 45, 48, 82, 84, 88 }); a("hub", new double[] { 11, 11, 12, 25, 26, 27, 44, 45, 48, 82, 84, 88 }); a("knob", new double[] { 58, 60, 62, 112, 115, 117, 160, 163, 165, 204, 206, 206 });
        var h = Easel.how; h["paint"] = new[] { 0.34, 0.26, 0.34, 0.60, 0.16, 0.16, 0.30, 0.70 }; h["roof"] = new[] { 0.38, 0.20, 0.30, 0.50, 0.10, 0.12, 0.2, 0.70 }; h["trunkface"] = new[] { 0.34, 0.16, 0.34, 0.65, 0.12, 0.05, 0.3, 0.6 }; h["mask"] = new[] { 0.34, 0.16, 0.34, 0.85, 0.12, 0.05, 0, 0.5 }; h["bed"] = new[] { 0.34, 0.20, 0.44, 0.70, 0.12, 0.12, 0.2, 0.8 };
        h["gasket"] = new[] { 0.34, 0.10, 0.30, 0.4, 0.1, 0.01, 0, 0.2 }; h["board"] = new[] { 0.36, 0.14, 0.40, 0.55, 0.14, 0.03, 0, 0.8 }; h["bar"] = new[] { 0.46, 0.12, 0.40, 0.55, 0.26, 0.012, 0, 0.6 }; h["park"] = new[] { 0.50, 0.24, 0.30, 0.4, 0, 0.012, 0, 0.4 }; h["wood"] = new[] { 0.42, 0.06, 0.62, 0.60, 0, 0.10, 0, 0.2 }; h["intake"] = new[] { 0.30, 0.10, 0.30, 0.3, 0, 0.02, 0, 0 };
        h["seat"] = new[] { 0.38, 0.24, 0.28, 0.85, 0.12, 0.09, 0.15, 0.4 }; h["vinyl"] = new[] { 0.34, 0.20, 0.28, 0.80, 0.10, 0.09, 0.15, 0.4 }; h["card"] = new[] { 0.36, 0.20, 0.32, 0.75, 0.12, 0.09, 0.1, 0.55 }; h["dash"] = new[] { 0.38, 0.22, 0.30, 0.80, 0.18, 0.06, 0.2, 0.75 }; h["cloth"] = new[] { 0.38, 0.16, 0.30, 0.65, 0.0, 0.10, 0.1, 0.25 }; h["kick"] = new[] { 0.36, 0.16, 0.32, 0.75, 0.0, 0.10, 0.1, 0.25 }; h["mat"] = new[] { 0.34, 0.14, 0.40, 0.80, 0.05, 0.10, 0, 0.3 };
        h["heater"] = new[] { 0.44, 0.16, 0.28, 0.60, 0.16, 0.02, 0.1, 0.5 }; h["strip"] = new[] { 0.40, 0.20, 0.30, 0.55, 0.16, 0.03, 0.1, 0.8 }; h["spoke"] = new[] { 0.40, 0.10, 0.30, 0.4, 0.14, 0.01, 0, 0.5 }; h["knob"] = new[] { 0.50, 0.20, 0.20, 0.4, 0.2, 0.01, 0, 0.2 };
        Easel.AxF = G1.AxF; Easel.AxR = G1.AxR; Easel.HubY = G1.HubY;
        // round shoulders: light on top of every swelling, dark where it turns under
        Easel.Bands = p => { double cab = Abs(p.x) < 0.82 && p.z < 0.80 && p.z > -0.43 ? 1 : 0; return cab > 0 ? 0.12 * Exp(-Pow((p.y - 1.10) / 0.10, 2)) - 0.10 * Exp(-Pow((p.y - 0.52) / 0.07, 2)) : p.y < 0.70 ? 0.10 * Exp(-Pow((p.y - 0.58) / 0.07, 2)) - 0.16 * Exp(-Pow((p.y - 0.34) / 0.08, 2)) : 0.10; };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    // ------------------------------------------------------------------ where the sun took the shine: x, z, half its width, half its length
    static readonly double[][] roofSpots = { new[] { 0.16, 0.16, 0.34, 0.24 }, new[] { -0.36, -0.06, 0.18, 0.16 } }, hoodSpots = { new[] { -0.20, 1.30, 0.22, 0.30 }, new[] { 0.28, 1.66, 0.16, 0.22 }, new[] { 0.30, 1.02, 0.16, 0.10 } };
    static double Spot(double[][] l, double x, double z) { double best = -9; foreach (var e in l) best = Max(best, 1 - Pow(Pow(Abs(x - e[0]) / e[2], 2.4) + Pow(Abs(z - e[1]) / e[3], 2.4), 1 / 2.4)); return best + 1.25 * (Nz.F(x * 5 + 2, z * 5, 3, 4) - 0.5) + 0.40 * (Nz.F(x * 24, z * 24 + 5, 8, 3) - 0.5); }
    /// <summary>More than 0 inside a rectangle with round corners: how far from its border.</summary>
    static double Inset(double x, double y, double x0, double x1, double y0, double y1, double r) { double dx = Max(x0 + r - x, x - x1 + r), dy = Max(y0 + r - y, y - y1 + r); return r - (dx > 0 && dy > 0 ? Sqrt(dx * dx + dy * dy) : Max(dx, dy)); }
    /// <summary>The same for the plate with the gauges, that is round at its left end.</summary>
    static double Plate(double x, double y) { double r = (G1.PlY1 - G1.PlY0) / 2, my = (G1.PlY0 + G1.PlY1) / 2, cx = G1.PlX0 + r; if (x < cx) return r - Sqrt((x - cx) * (x - cx) + (y - my) * (y - my)); return Min(Min(y - G1.PlY0, G1.PlY1 - y), G1.PlX1 - x); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; string n = c.Name;
        switch (n)
        {
            case "roof": return Mix(o, Easel.Tone(Chalk, t + 0.06), 0.80 * Sm(-0.10, 0.16, Spot(roofSpots, p.x, p.z)));
            case "hood": return Mix(o, Easel.Tone(Chalk, t + 0.06), 0.80 * Sm(-0.10, 0.16, Spot(hoodSpots, p.x, p.z)));
            case "firewall": case "wallSide": case "bay": case "lip": case "support": return Easel.Tone(Easel.Ramps["paint"], t - 0.10);
            case "bayFloor": case "bayStep": return Easel.Tone(Easel.Ramps["under"], t - 0.05);
            case "hoodIn": return p.z > 1.82 ? Easel.Tone(Black, t) : Easel.Tone(Easel.Ramps["paint"], t - 0.04);
            case "wood": { double b = (p.x + 0.0633) / 0.1267; int k = (int)Floor(b) + 7; double l = 0.62 * (Hash(k, 5) - 0.5) + 0.5 * (Nz.F(p.x * 46, p.z * 1.7 + k * 3.7, k * 2.3, 3) - 0.5); return Easel.Tone(Easel.Ramps["wood"], t + 0.55 * l); }
            case "bedFloor": { double b = (p.x + 0.0633) / 0.1267; int k = (int)Floor(b) + 7; double l = 0.62 * (Hash(k, 5) - 0.5) + 0.5 * (Nz.F(p.x * 46, p.z * 1.7 + k * 3.7, k * 2.3, 3) - 0.5); return Easel.Tone(Easel.Ramps["wood"], t + 0.55 * l); }
            case "column": return Easel.Tone(Black, t + 0.06);
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(56, 36, 28), C(118, 74, 48), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.88 * k); }
    /// <summary>A pressed step in the sheet: dark on one side of the line, light on the other. d = how far from it (m), up = which side is light.</summary>
    static V3 Step(V3 o, string look, double d, double s, double brk, double w = 0.0042, double k = 1) { o = Mix(o, o * 0.46, 0.70 * k * Line(d + w * 1.1, w, w * 0.7)); return Mix(o, Tn(look, 1.18), 0.60 * k * (0.35 + 0.65 * brk) * Line(d - w * 0.8, w * 0.75, s)); }

    static readonly Func<double, double> CreaseF = Cad.L(0.83, 0.620, 0.958, 0.690, 1.22, 0.706, 1.90, 0.712, 2.02, 0.716, 2.12, 0.720), CreaseR = Cad.L(-2.165, 0.520, -2.125, 0.635, -2.02, 0.705, -1.84, 0.738, -1.55, 0.752, -1.31, 0.748, -1.13, 0.728, -1.03, 0.665, -0.975, 0.520);

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0060, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- cab
            case "door":
            {
                o = Mix(o, o * 0.50, 0.55 * In(y, 1.226, 1.246, 0.006)); { double hz = (z + 0.095) / 0.112, hy = (y - 1.121) / 0.019; o = Mix(o, o * 0.40, 0.70 * (1 - Sm(0.35, 1.0, hz * hz + hy * hy))); }
                { double r = Sqrt((z + 0.150) * (z + 0.150) + (y - 1.082) * (y - 1.082)); o = Mix(o, C(14, 16, 16), 1 - Sm(0.0125, 0.0165, r)); o = Mix(o, Tn("grey", 1.05), 1 - Sm(0.0075, 0.0105, r)); }
                o = Rust(p, o, Max(0.95 * Sm(0.545, 0.462, y), 0.55 * Sm(0.62, 0.68, z) * Sm(0.70, 0.58, y))); break;
            }
            case "doorSill": o = Rust(p, o, 0.35); break;
            case "corner": o = Mix(o, o * 0.50, 0.50 * In(y, 1.226, 1.246, 0.006)); o = Rust(p, o, 1.0 * Sm(0.64, 0.475, y) * Sm(-0.40, -0.30, z)); break;
            case "cowlSide": o = Rust(p, o, 0.85 * Sm(0.62, 0.47, y)); break;
            case "roof": { double v = Spot(roofSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk); break; }
            case "cowl": { double k = Rect(ax, z, 0, 0.170, 0.842, 0.866, 0.003), t = x / 0.0150; t -= Floor(t); o = Mix(o, C(9, 11, 11), 0.90 * k * Line(t - 0.5, 0.28, 0.10)); break; }      // the grid where the air for the cabin goes in
            case "gasketF": case "gasketR": case "reveal": case "windowIn": o = Mix(o, Tn("gasket", 1.25), 0.40 * brk * Line(near - 0.008, 0.0030, 0.002)); break;
            // ---------------------------------------------------------- hood and front
            case "hood":
            {
                double w = 0.100 + 0.006 * Sm(1.6, 0.9, z), d = ax - w, on = 1 - Sm(2.150, 2.185, z) * Sm(1.02, 0.99, y); o = Mix(o, o * 0.62, 0.55 * on * In(d, 0.002, 0.022, 0.006)); o = Mix(o, Tn("paint", 1.20), 0.50 * on * (0.3 + 0.7 * brk) * Line(d + 0.001, 0.0036, s)); double v = Spot(hoodSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk);
                // the slot between the two bright bars, a plain plate at its front end
                { double hi = 1.1310 - 0.0120 * (z - 1.105) / 0.79, lo = 1.0640 - 0.0140 * (z - 1.105) / 0.79, k = In(y, lo, hi, 0.002) * (p.x * p.x > 0.10 ? 1 : 0); o = Mix(o, C(9, 11, 11), 0.92 * k * In(z, 1.120, 1.660, 0.003)); o = Mix(o, o * 0.5, 0.75 * k * In(z, 1.660, 1.880, 0.003)); o = Mix(o, Tn("grey", 0.50 + 0.40 * (brk - 0.5)), In(y, lo + 0.012, hi - 0.012, s) * (p.x * p.x > 0.10 ? 1 : 0) * In(z, 1.672, 1.872, s)); }
                o = Rust(p, o, 0.55 * Sm(1.03, 0.985, y)); break;
            }
            case "fender": { double e = y - CreaseF(z); if (ax > 0.60) { o = Mix(o, Tn("paint", 1.20), 0.55 * (0.35 + 0.65 * brk) * Line(e - 0.0050, 0.0044, s)); } o = Rust(p, o, 0.50 * Sm(0.98, 0.86, z) * Sm(0.86, 0.70, y)); break; }
            case "fenderLow":
            {
                double e = y - CreaseF(z); if (z < 2.115 && ax > 0.60) o = Mix(o, o * 0.50, 0.65 * In(e, -0.020, -0.0015, 0.005)); o = Mix(o, o * 0.40, 0.70 * Line(ax - 0.363, 0.0024, 0.002) * (y < 0.50 ? 1 : 0));
                double r = Sqrt((z - G1.AxF) * (z - G1.AxF) + (y - G1.HubY) * (y - G1.HubY)); o = Mix(o, o * 0.55, 0.45 * Line(near - 0.020, 0.0030, 0.003) * (r < 0.62 ? 1 : 0)); o = Rust(p, o, Max(0.95 * Sm(0.50, 0.26, y) * Sm(1.18, 0.98, z), Max(0.62 * Sm(0.45, 0.39, y) * Sm(1.80, 1.95, z), 0.55 * Sm(0.040, 0.012, near) * (r < 0.55 ? 1 : 0)))); break;
            }
            case "fenderIn": case "header": o = Mix(o, o * 0.36, 0.80 * Line(ax - 0.363, 0.0024, 0.002)); o = Mix(o, Tn("paint", 1.22), 0.45 * brk * Line(ax - 0.3575, 0.0026, s)); o = Rust(p, o, 0.45 * Sm(0.905, 0.875, y)); break;
            case "chin": o = Rust(p, o, 0.45); break;
            case "mask":
            {
                double r = Sqrt((p.x - G1.Lamp.x) * (p.x - G1.Lamp.x) + (p.y - G1.Lamp.y) * (p.y - G1.Lamp.y)); o = Mix(o, o * 0.40, 0.80 * (1 - Sm(0.106, 0.135, r))); o = Mix(o, o * 0.45, 0.6 * Sm(0.385, 0.345, p.x)); o = Mix(o, Tn("mask", 1.15), 0.40 * brk * Line(r - 0.139, 0.0036, s)); break;
            }
            case "grille": { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(6, 7, 7), 0.80); o = Mix(o, C(52, 56, 56), 0.45 * Line(t - 0.5, 0.12, 0.10) * (0.4 + 0.6 * brk)); o = Mix(o, C(5, 5, 6), 0.75 * Line(ax - 0.030, 0.012, 0.004)); break; }
            case "bar": o = Mix(o, Tn("bar", 1.10), 0.45 * brk * In(y - Floor(y / 0.0725) * 0.0725, -1, 1, 0.01) * Sm(0.3, 0.9, c.N[i].y)); o = Rust(p, o, 0.40); break;
            case "park.f": { double u = p.x - 0.310, v = p.y - 0.822, k = Min(0.044 - Abs(u), 0.023 - Abs(v)), t = u / 0.0088; t -= Floor(t); o = Mix(o, o * 0.62, 0.6 * Line(t - 0.5, 0.16, 0.10)); o = Mix(o, Tn("bar", 0.92 + 0.4 * (brk - 0.5)), 1 - Sm(0.0040 - s, 0.0040 + s, k)); o = Mix(o, C(16, 15, 14), 0.8 * Line(k - 0.0048, 0.0014, s)); break; }
            case "headlamp":
            {
                double r = q.Len, sx = q.x / 0.087, sy = q.y / 0.087, t = q.x / 0.0190; V3 g = Mix(C(116, 119, 115), C(200, 200, 188), Sm(-0.9, 0.7, sy + 0.35 * sx)) * (0.94 + 0.10 * Nz.F(q.x * 60, 4, 2, 2)); t -= Floor(t); g = g * (1 - 0.13 * Line(t - 0.5, 0.10, 0.10)); g = Mix(g, C(214, 220, 224), 0.75 * Sm(0.56, 0.74, Nz.F(q.x * 20 + 8, q.y * 20, 5, 3) + 0.10 * sy));
                o = Mix(g, Tn("bar", 0.84 + 0.40 * (brk - 0.5) + 0.20 * Sm(-0.10, 0.10, q.y) - 0.30 * Sm(0.0990, 0.1050, r)), Sm(0.0868 - s, 0.0868 + s, r)); o = Mix(o, C(18, 18, 18), 0.88 * Line(r - 0.0868, 0.0026, s)); break;
            }
            case "bumperF": o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.55 * In(y, 0.428, 0.450, 0.006)); o = Mix(o, o * 0.62, 0.50 * Sm(0.385, 0.340, y)); foreach (double e in new[] { 0.335 }) { double r = Sqrt((ax - e) * (ax - e) + (y - 0.398) * (y - 0.398)); o = Mix(o, o * 0.42, 0.75 * Line(r - 0.0115, 0.0022, s)); o = Mix(o, Tn("bumper", 1.15), 0.7 * (1 - Sm(0.0080, 0.0105, r))); } o = Rust(p, o, 0.42 * Sm(0.62, 0.78, ax) + 0.25); break;
            // ---------------------------------------------------------- bed
            case "rearFender": { double e = y - CreaseR(z); if (ax > 0.86) o = Mix(o, Tn("paint", 1.20), 0.55 * (0.35 + 0.65 * brk) * Line(e - 0.0050, 0.0044, s)); o = Mix(o, o * 0.40, 0.65 * (1 - Sm(0.004, 0.018, ax - 0.658))); o = Rust(p, o, 0.60 * (1 - Sm(0.010, 0.045, ax - 0.658))); break; }
            case "rearSide":
            {
                double e = y - CreaseR(z), r = Sqrt((z - G1.AxR) * (z - G1.AxR) + (y - G1.HubY) * (y - G1.HubY)); o = Mix(o, o * 0.50, 0.65 * In(e, -0.020, -0.0015, 0.005)); o = Mix(o, o * 0.55, 0.45 * Line(near - 0.020, 0.0030, 0.003) * (r < 0.55 ? 1 : 0)); o = Rust(p, o, Max(0.95 * Sm(0.52, 0.30, y), 0.55 * Sm(0.040, 0.012, near) * (r < 0.52 ? 1 : 0))); break;
            }
            case "bedSide":
            {
                o = Mix(o, o * 0.44, 0.70 * In(y, 1.022, 1.050, 0.008)); foreach (double e in new[] { -0.735, -1.430, -2.125 }) { double k = Rect(z, y, e - 0.030, e + 0.030, 1.062, 1.098, 0.002); o = Mix(o, C(8, 10, 10), 0.92 * k); o = Mix(o, Tn("paint", 1.2), 0.5 * brk * Line(y - 1.0590, 0.0020, s) * In(z, e - 0.030, e + 0.030, 0.002)); }
                o = Rust(p, o, Max(0.80 * Sm(0.56, 0.48, y), 0.55 * Sm(1.100, 1.126, y))); break;
            }
            case "bedIn": foreach (double e in new[] { -0.735, -1.430, -2.125 }) if (y < 1.056) o = Step(o, "bed", Abs(z - e) - 0.034, s, brk, 0.0040, 0.9); o = Rust(p, o, 0.62 * Sm(0.86, 0.68, y) + 0.24); break;
            case "bedWall": if (c.N[i].z < 0.3 || true) { foreach (double e in new[] { 0.740, 0.840, 0.940 }) o = Step(o, "bed", 0.013 - Abs(y - e), s, brk, 0.0042, 0.9); } o = Rust(p, o, 0.55 * Sm(0.80, 0.67, y) + 0.24); break;
            case "bedFloor":
            {
                double b = (x + 0.0633) / 0.1267, k = Abs(b - Round(b)) * 0.1267, st = 1 - Sm(0.0100 - s, 0.0100 + s, k); o = Mix(o, o * 0.38, 0.75 * (1 - Sm(0.0110, 0.0170, k))); { double g = Nz.F(p.x * 90, p.z * 2.4, 5, 3); o = Mix(o, o * 0.55, 0.55 * Sm(0.60, 0.70, g)); }
                V3 iron = Rust(p, Mix(C(34, 34, 35), C(88, 89, 90), 0.25 + 0.6 * brk), 0.9); foreach (double e in new[] { -0.55, -0.90, -1.25, -1.60, -1.95, -2.30 }) { double r = Sqrt((z - e) * (z - e) + k * k); iron = Mix(iron, C(16, 16, 17), 0.7 * Line(r - 0.0062, 0.0016, s)); } o = Mix(o, iron, st); o = Mix(o, C(168, 177, 186), 0.62 * Sm(0.60, 0.74, Nz.F(p.x * 4 + 2, p.z * 4, 9, 4) + 0.10 * Sm(0.45, 0.63, ax))); break;
            }
            case "gate":
            {
                double k = -9; foreach (double e in new[] { -0.400, 0.0, 0.400 }) k = Max(k, Inset(p.x - e, p.y, -0.176, 0.176, 0.700, 1.000, 0.036)); o = Mix(o, o * 0.52, 0.62 * In(k, 0.001, 0.016, 0.005) * Sm(0.83, 0.90, p.y + 0.03 * (brk - 0.5))); o = Mix(o, Tn("paint", 1.20), 0.55 * (0.3 + 0.7 * brk) * Line(k - 0.004, 0.0042, s) * Sm(0.86, 0.78, p.y)); o = Mix(o, o * 0.44, 0.60 * Line(k + 0.0020, 0.0024, 0.002)); o = Mix(o, o * 0.88, k > 0 ? 0.8 : 0);
                o = Rust(p, o, 0.75 * Sm(0.70, 0.655, p.y) + 0.10); break;
            }
            case "sillR": o = Rust(p, o, 0.66); break;
            case "tail": { double r = q.Len, a = q.x / 0.0085; a -= Floor(a); V3 red = Tn("tail", 0.45 + 0.5 * (brk - 0.5) + 0.20 * Sm(-0.03, 0.03, q.y)); red = Mix(red, red * 0.55, 0.5 * Line(a - 0.5, 0.14, 0.08)); red = Mix(red, C(196, 200, 203), 0.50 * Sm(0.64, 0.76, Nz.F(q.x * 36, q.y * 36 + 3, 5, 3))); o = Mix(red, Tn("bar", 0.80 + 0.4 * (brk - 0.5) + 0.15 * Sm(-0.03, 0.03, q.y)), Sm(0.0360 - s, 0.0360 + s, r)); o = Mix(o, C(14, 12, 12), 0.8 * Line(r - 0.0362, 0.0018, s)); break; }
            case "bumperR": o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.55 * In(y, 0.505, 0.526, 0.006)); o = Mix(o, o * 0.62, 0.50 * Sm(0.462, 0.418, y)); foreach (double e in new[] { 0.420 }) { double r = Sqrt((ax - e) * (ax - e) + (y - 0.473) * (y - 0.473)); o = Mix(o, o * 0.42, 0.75 * Line(r - 0.0115, 0.0022, s)); o = Mix(o, Tn("bumper", 1.15), 0.7 * (1 - Sm(0.0080, 0.0105, r))); } o = Rust(p, o, 0.42); break;
            case "plateR.b": { double u = x / 0.305 + 0.5, v = (y - 0.369) / 0.152; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(38, 58, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 23, 0.018)); o = Mix(o, C(48, 66, 90), 0.75 * Line(Min(Min(u, 1 - u) * 2.0, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * 2.0 - 0.74, 2) + Pow(v - 0.89, 2))))); break; }
            case "board": if (c.N[i].y > 0.6) { double t = p.x / 0.0165; t -= Floor(t); o = Mix(o, C(8, 8, 9), 0.70 * Line(t - 0.5, 0.17, 0.09)); o = Mix(o, Tn("board", 1.25), 0.45 * brk * Line(t - 0.78, 0.07, 0.07)); o = Mix(o, C(150, 160, 170), 0.55 * Sm(0.58, 0.72, Nz.F(p.x * 12, p.z * 6, 5, 4))); } break;
            case "mirrorB": { double u = (q.x - c.S.X0) / (c.S.X1 - c.S.X0), v = (q.y - c.S.Y0) / (c.S.Y1 - c.S.Y0), r = q.Len; o = Mix(C(74, 86, 98), C(166, 178, 188), Sm(-0.2, 1.1, v + 0.4 * u - 0.3 + 0.4 * (brk - 0.5))); o = Mix(o, Tn("grey", 0.8), Sm(0.0490, 0.0510, r)); break; }
            case "hoodIn": { double d = Min(Abs((z - 1.50) * 0.62 - x * 0.78), Abs((z - 1.50) * 0.62 + x * 0.78)), k = Min(d, Abs(near - 0.060)); if (z < 1.80) { o = Mix(o, o * 0.50, 0.75 * Line(k - 0.030, 0.010, 0.008)); o = Mix(o, Tn("paint", 0.80), 0.50 * (1 - Sm(0.010, 0.026, k))); o = Mix(o, Tn("paint", 1.25), 0.40 * brk * Line(k - 0.020, 0.0030, s)); } break; }
            case "firewall": foreach (double e in new[] { 0.20, 0.42 }) o = Step(o, "paint", 0.030 - Abs(ax - e), s, brk, 0.0045, 0.6); o = Rust(p, o, 0.40 * Sm(0.62, 0.45, y)); break;
            case "bay": o = Rust(p, o, 0.50 * Sm(0.66, 0.52, y) + 0.12); break;
            case "wheelIn": case "tread": return CadArt.Detail(c, i, o);
            // ---------------------------------------------------------- the wheel: rubber with rough snow at its edge, a painted steel disc, a bright ring and a plain cap
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 11, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.218)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.272) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.243, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.304, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.012, r - 0.218)));
                    double edge = Sm(0.306, 0.346, rr + 0.075 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.24, 0.30, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots)); break;
                }
                // painted steel: the rim, four long openings in the disc, the ring that has kept some shine
                V3 g = Easel.Tone(Easel.Ramps["paint"], 0.52 + 0.50 * m + 0.10 * sa - 0.40 * Exp(-Pow((rr - 0.172) / 0.010, 2)) + 0.25 * Exp(-Pow((rr - 0.150) / 0.012, 2)) + 0.30 * Exp(-Pow((rr - 0.208) / 0.006, 2)) - 0.35 * Exp(-Pow((rr - 0.193) / 0.005, 2))); double h = (a / (2 * PI) + 0.125) * 4; h -= Floor(h); double slot = Line(rr - 0.1605, 0.0065, 0.002) * Line((h - 0.5) / 4 * 2 * PI * r, 0.034, 0.004); g = Mix(g, C(8, 9, 9), 0.92 * slot);
                double b5 = (a / (2 * PI) + 0.25) * 5; b5 -= Floor(b5); { double nx = r * Cos((b5 - 0.5) / 5 * 2 * PI) - 0.112, ny = r * Sin((b5 - 0.5) / 5 * 2 * PI), nd = Sqrt(nx * nx + ny * ny); g = Mix(g, g * 0.5, 0.7 * Line(nd - 0.0105, 0.0020, s)); }
                g = Mix(g, C(96, 62, 44), 0.60 * Sm(0.60, 0.72, Nz.F(q.x * 20 + 7, q.y * 20, 5, 4))); double cap = 1 - Sm(0.0980 - s, 0.0980 + s, rr); V3 k5 = Tn("bar", 0.74 + 0.34 * Exp(-Pow((rr - 0.088) / 0.006, 2)) - 0.30 * Exp(-Pow((rr - 0.074) / 0.005, 2)) + 0.16 * Sm(-0.06, 0.07, q.y) + 0.34 * m); k5 = Mix(k5, C(104, 70, 50), 0.55 * Sm(0.62, 0.74, Nz.F(q.x * 26 + 2, q.y * 26, 5, 4))); o = Mix(g, C(8, 9, 9), 0.7 * Line(rr - 0.1010, 0.0036, 0.002)); o = Mix(o, k5, cap);
                o = Mix(o, C(188, 197, 206), 0.80 * Sm(0.60, 0.70, u + 0.18 * (f - 0.5) + 0.07 * Sm(0.02, -0.16, q.y))); break;
            }
            // ---------------------------------------------------------- inside
            case "seat": case "back":
            {
                bool back = n == "back"; if (back && c.N[i].z < -0.3) { o = Mix(o, o * 0.55, 0.7 * Line(p.y - 1.10, 0.006, 0.006)); break; } o = Mix(o, C(86, 58, 38), 0.32 * Sm(0.52, 0.70, Nz.F(p.x * 5 + 3, p.y * 5, p.z * 5, 4)));
                double k = back ? Inset(ax, p.y, 0.085, 0.545, 0.990, 1.318, 0.050) : Inset(ax, p.z, 0.085, 0.560, -0.150, 0.135, 0.045); if (k > 0) { double pit = back ? 0.0410 : 0.0528, t = (back ? p.y - 0.990 : ax - 0.085) / pit; t -= Floor(t); o = Mix(o, o * 0.46, 0.75 * (1 - Sm(0.0022, 0.0110, Abs(t - Round(t)) * pit)) * (0.55 + 0.45 * brk) * Sm(0, 0.010, k)); o = Mix(o, Tn("seat", 1.28), 0.32 * brk * Line((t - 0.5) * pit, 0.0050, 0.004)); }
                o = Mix(o, o * 0.38, 0.80 * (1 - Sm(0.002, 0.009, Abs(k)))); o = Mix(o, Tn("seat", 1.32), 0.45 * (0.3 + 0.7 * brk) * Line(k + 0.0110, 0.0030, 0.002));
                // the driver's place is worn, and torn at its edge
                { double w = Sm(0.22, 0.05, Sqrt(Pow(p.x + 0.36, 2) + Pow(back ? (p.y - 1.13) * 0.9 : (p.z - 0.02) * 1.1, 2))); o = Mix(o, Tn("seat", 1.30), 0.35 * w * Sm(0.40, 0.62, Nz.F(p.x * 12, p.y * 12, p.z * 12, 4))); } if (!back) { double e = Sqrt(Pow((p.x + 0.505) * 0.8, 2) + Pow((p.z - 0.105) * 2.0, 2)) + 0.030 * (Nz.F(p.x * 40, p.z * 40, 3, 3) - 0.5); o = Mix(o, Tn("seat", 1.45), 1 - Sm(0.036, 0.042, e)); o = Mix(o, C(178, 168, 140), 1 - Sm(0.028, 0.032, e)); } break;
            }
            case "ceiling": case "cornerIn": case "wallIn": foreach (double e in new[] { 0.120 }) if (n == "ceiling") { o = Mix(o, o * 0.50, 0.75 * (1 - Sm(0.002, 0.012, Abs(p.z - e)))); o = Mix(o, Tn("cloth", 1.2), 0.35 * Line(p.z - e - 0.015, 0.005, 0.004)); } { double e = p.y - 1.385; if (p.z < -0.15) o = Mix(o, o * 0.40, 0.70 * Line(e, 0.0034, 0.003)); } o = Mix(o, C(52, 38, 30), 0.45 * Sm(0.60, 0.74, Nz.F(p.x * 3.2 + 8, p.z * 3.2, p.y * 3.2, 4))); break;
            case "kick": foreach (double[] e in new[] { new[] { 0.680, 1.02 }, new[] { 0.735, 0.72 } }) { double r = Sqrt((p.z - e[0]) * (p.z - e[0]) + (p.y - e[1]) * (p.y - e[1])); o = Mix(o, Tn("grey", 0.9), 1 - Sm(0.005, 0.007, r)); } break;
            case "floor": case "toe":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double t = (n == "floor" ? x : x) / 0.030; t -= Floor(t); double k = n == "floor" ? Rect(ax, z, 0.13, 0.60, 0.17, 0.42, 0.004) : Rect(ax, y, 0.10, 0.58, 0.515, 0.70, 0.004); o = Mix(o, o * 0.45, 0.65 * k * Line(t - 0.5, 0.17, 0.08)); o = Mix(o, C(118, 122, 126), 0.45 * Sm(0.56, 0.72, Nz.F(x * 9, y * 9, z * 9, 4)) * (y < 0.60 ? 1 : 0)); break;
            }
            case "dash": o = Dash(x, y, p.z, s, brk, o); break;
            case "heater":
            {
                double u = p.x + 0.008; if (y < 1.246) { double t = (y - 1.032) / 0.0205; t -= Floor(t); o = Mix(o, C(30, 26, 20), 0.88 * Line(t - 0.5, 0.14, 0.07) * In(u, -0.106, 0.106, 0.002)); o = Mix(o, Tn("heater", 1.25), 0.45 * brk * Line(t - 0.75, 0.07, 0.07) * In(u, -0.106, 0.106, 0.002)); double r = Sqrt(u * u + (y - G1.ClockY) * (y - G1.ClockY)); o = Mix(o, Tn("heater", 0.95), 1 - Sm(0.0400 - s, 0.0400 + s, r)); o = Mix(o, o * 0.45, 0.7 * Line(r - 0.0405, 0.0018, s)); o = Mix(o, Tn("bar", 1.0 + 0.4 * (brk - 0.5)), Line(r - 0.0305, 0.0034, s)); o = Mix(o, C(14, 14, 15), 1 - Sm(0.0270, 0.0285, r)); }
                else { double t = u / 0.0180; t -= Floor(t); o = Mix(o, o * 0.62, 0.50 * Line(t - 0.5, 0.09, 0.09) * In(u, -0.100, 0.100, 0.002) * Sm(1.258, 1.266, y)); o = Mix(o, o * 0.40, 0.75 * Line(y - 1.2500, 0.0030, 0.003)); } break;
            }
            case "glove": { double k = near; o = Mix(o, Tn("strip", 1.18), 0.35 * brk * Line(k - 0.006, 0.0040, 0.003)); break; }
            case "card":
            {
                // steel, pressed: two long folds, the big panel, three ribs at the bottom
                foreach (double e in new[] { 0.965, 1.005 }) o = Step(o, "card", y - e, s, brk, 0.0038, 0.9 * In(z, -0.180, 0.640, 0.01)); { double k = Inset(z, y, -0.120, 0.520, 0.690, 0.900, 0.040); o = Mix(o, o * 0.44, 0.75 * Line(k + 0.0030, 0.0036, 0.003)); o = Mix(o, Tn("card", 1.22), 0.60 * (0.35 + 0.65 * brk) * Line(k - 0.0046, 0.0036, s)); }
                foreach (double e in new[] { 0.545, 0.585, 0.625 }) o = Step(o, "card", 0.009 - Abs(y - e), s, brk, 0.0032, 0.9 * In(z, -0.150, 0.610, 0.01)); foreach (double[] e in new[] { new[] { 0.10, 1.130 }, new[] { 0.42, 1.130 }, new[] { -0.15, 1.130 }, new[] { 0.60, 1.130 } }) { double r = Sqrt((z - e[0]) * (z - e[0]) + (y - e[1]) * (y - e[1])); o = Mix(o, C(20, 24, 23), 0.8 * (1 - Sm(0.0045, 0.0065, r))); o = Mix(o, Tn("grey", 1.0), 1 - Sm(0.0025, 0.0040, r)); }
                { double r0 = Sqrt(Pow(z - 0.195, 2) + Pow(y - 1.090, 2)), r1 = Sqrt(Pow(z - 0.115, 2) + Pow(y - 1.045, 2)); foreach (double r in new[] { r0, r1 }) { o = Mix(o, C(16, 18, 18), 0.75 * (1 - Sm(0.018, 0.024, r))); o = Mix(o, Tn("grey", 0.95), 1 - Sm(0.0150 - s, 0.0150 + s, r)); } } o = Mix(o, C(120, 126, 130), 0.40 * Sm(0.60, 0.74, Nz.F(z * 7, y * 7, 3, 4)) * Sm(0.72, 0.56, y)); break;
            }
            case "ring": { double a = G1.SteerAt.x - p.x; o = Mix(o, C(92, 92, 92), 0.30 * Sm(0.60, 0.68, Nz.F(p.x * 34, p.y * 34, p.z * 34, 3)) * Sm(0.02, 0.14, Abs(a))); break; }
            case "hub": { double r = q.Len; o = Mix(o, C(7, 7, 8), 0.85 * Line(r - 0.0330, 0.0018, s)); o = Mix(o, Tn("hub", 1.2), 0.45 * Line(r - 0.0365, 0.0016, s)); break; }
            case "pedal": { double r = q.Len; o = Mix(o, C(8, 8, 9), 0.7 * Line(r - 0.0290, 0.0022, s)); o = Mix(o, C(8, 8, 9), 0.7 * Line(r - 0.0180, 0.0022, s)); o = Mix(o, C(8, 8, 9), 0.7 * (1 - Sm(0.006, 0.009, r))); break; }
        }
        if (n.StartsWith("gas.")) { double t = (p.y * 0.62 + p.z * 0.78) / 0.0165; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }

    /// <summary>The dashboard: painted steel, the sunken plate of the gauges with its bright border, a row of knobs under it.</summary>
    static V3 Dash(double x, double y, double z, double s, double brk, V3 o)
    {
        if (y > 1.262) return o; double k = Plate(x, y); if (x < -0.13)
        {
            o = Mix(o, o * 0.48, 0.70 * Sm(-0.030, -0.009, k)); o = Mix(o, Tn("bar", 1.02 + 0.4 * (brk - 0.5)), Sm(-0.0085 - s, -0.0085 + s, k)); o = Mix(o, C(13, 13, 14), Sm(-0.0028 - s, -0.0028 + s, k));
            foreach (double e in new[] { -0.505, -0.445, -0.385, -0.325 }) { double r = Sqrt((x - e) * (x - e) + (y - 1.0850) * (y - 1.0850)); o = Mix(o, C(10, 12, 12), 0.80 * (1 - Sm(0.0115, 0.0165, r))); o = Mix(o, Tn("bar", 0.95), 1 - Sm(0.0115 - s, 0.0115 + s, r)); o = Mix(o, C(18, 18, 19), 1 - Sm(0.0088 - s, 0.0088 + s, r)); o = Mix(o, C(74, 76, 78), 0.7 * (1 - Sm(0.0020, 0.0038, Sqrt(Pow(x - e + 0.0024, 2) + Pow(y - 1.0876, 2))))); }
        }
        return Mix(o, o * 0.55, 0.5 * Sm(1.078, 1.050, y));
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(214, 210, 194), dim = C(128, 126, 116), red = C(176, 42, 30), coal = C(13, 14, 15), milk = C(188, 185, 168);
    /// <summary>Speed: from 0 to 120 between these angles. The small needles turn around a place below the middle of their gauge, this far to each side.</summary>
    static int DialTop => Unit.Of(200, 120); static int DialStep => Unit.Of(40, 20);
    public const double Sweep = 132, PivY = -0.0190, Reach = 44, Arc = 0.0350;
    static V3 Face(double x, double y, double soft)
    {
        // enamel that was cream once
        double age = Nz.F(x * 20 + 3, y * 20, 3, 4); V3 o = Mix(C(104, 95, 66), C(154, 143, 105), Sm(0.25, 0.72, age)); double k = Plate(x, y); o = Mix(o, o * 0.45, 0.6 * Sm(0.010, 0.002, k)); o = Mix(coal, o, Sm(0.0014, 0.0030, k));
        { double dx = x - G1.BigX, dy = y - G1.BigY, r = Sqrt(dx * dx + dy * dy), a = Atan2(dx, dy) * 180 / PI, t = (a + Sweep) / (2 * Sweep) * DialTop / DialStep * 4, n = Max(0, Min(DialTop / DialStep * 4, Round(t))), at = (-Sweep + 2 * Sweep * n / (DialTop / DialStep * 4)) * PI / 180, d = Abs(dx * Cos(at) - dy * Sin(at)); bool ten = (int)n % 2 == 0, big = (int)n % 4 == 0; double R = G1.BigR;
          o = Mix(o, C(92, 92, 88), 1 - Sm(R - soft, R + soft, r)); o = Mix(o, coal, 1 - Sm(R - 0.0016 - soft, R - 0.0016 + soft, r)); o = Mix(o, milk * (0.90 + 0.2 * (age - 0.5)), 1 - Sm(0.0315 - soft, 0.0315 + soft, r)); if (dx * Sin(at) + dy * Cos(at) > 0) o = Mix(o, coal, (1 - Sm((ten ? 0.0011 : 0.0007) - soft, (ten ? 0.0011 : 0.0007) + soft, d)) * In(r, big ? 0.0265 : 0.0285, 0.0320, soft));
          for (int i = 0; i <= DialTop; i += DialStep) { double b = (-Sweep + 2 * Sweep * i / DialTop) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), dx - (i > 90 ? 0.0418 : 0.0425) * Sin(b), dy - 0.0425 * Cos(b) + 0.0043, 0.0086, 0.00105, soft)); }
          o = Mix(o, coal, Mid(Unit.Name, dx, dy - 0.0060, 0.0056, 0.0008, soft));
          double q = Rect(dx, dy, -0.0155, 0.0155, -0.0205, -0.0125, soft); o = Mix(o, coal, q); { string m = "48327"; for (int i = 0; i < 5; i++) o = Mix(o, ink, Mid(m[i].ToString(), dx + 0.0120 - 0.0060 * i, dy + 0.0189, 0.0050, 0.0007, soft)); } }
        for (int g = 0; g < 4; g++)
        {
            V2 c = G1.Small(g % 2, g / 2); double u = x - c.x, v = y - c.y, b = Inset(u, v, -G1.SmallW / 2, G1.SmallW / 2, -G1.SmallH / 2, G1.SmallH / 2, 0.003); if (b < -0.002) continue; o = Mix(o, C(92, 92, 88), Sm(-soft, soft, b)); o = Mix(o, coal, Sm(0.0012 - soft, 0.0012 + soft, b));
            if (g == 3) { double w = Rect(u, v, -0.0290, 0.0290, -0.0090, 0.0165, soft); o = Mix(o, dim, w); o = Mix(o, C(9, 9, 10), Rect(u, v, -0.0278, 0.0278, -0.0078, 0.0153, soft)); o = Mix(o, ink, Mid("GEAR", u, v + 0.0185, 0.0062, 0.0008, soft)); continue; }
            o = Mix(o, milk * (0.90 + 0.2 * (age - 0.5)), Rect(u, v, -G1.SmallW / 2 + 0.0012, G1.SmallW / 2 - 0.0012, -0.0090, 0.0125, soft)); double pv = v - PivY, rr = Sqrt(u * u + pv * pv), a = Atan2(u, pv) * 180 / PI; int parts = g == 1 ? 8 : 4; double n = Max(0, Min(parts, Round((a + Reach) / (2 * Reach) * parts))), at = (-Reach + 2 * Reach * n / parts) * PI / 180, d = Abs(u * Cos(at) - pv * Sin(at)); bool big = parts == 4 || (int)n % 2 == 0; if (Abs(a) < Reach + 3 && v < 0.0125) o = Mix(o, coal, (1 - Sm((big ? 0.0009 : 0.0005) - soft, (big ? 0.0009 : 0.0005) + soft, d)) * In(rr, 0.0262, 0.0292, soft));
            string[] w3 = g == 0 ? new[] { "E", "F", "FUEL" } : g == 1 ? new[] { "0", "4", "RPM" } : new[] { "C", "H", "TEMP" }; o = Mix(o, g == 0 ? red : coal, Mid(w3[0], u + 0.0318, v + 0.0040, 0.0096, 0.0011, soft)); o = Mix(o, g == 0 ? coal : red, Mid(w3[1], u - 0.0318, v + 0.0040, 0.0096, 0.0011, soft)); o = Mix(o, ink, Mid(w3[2], u, v + 0.0185, 0.0062, 0.0008, soft));
            { double t = u / 0.0125; double tk = Abs(t - Round(t)) * 0.0125; o = Mix(o, ink, (1 - Sm(0.0007 - soft, 0.0007 + soft, tk)) * In(v, 0.0150, 0.0190, soft) * (Abs(u) < 0.027 ? 1 : 0)); }
            if (g == 2) { double b2 = -Reach * 0.86 * PI / 180, dn = Abs(u * Cos(b2) - pv * Sin(b2)); if (u * Sin(b2) + pv * Cos(b2) > 0) o = Mix(o, red, (1 - Sm(0.0009 - soft, 0.0009 + soft, dn)) * (rr < 0.0315 ? 1 : 0) * (v > -0.0090 ? 1 : 0)); }
        }
        return o;
    }
    static V3 Clock(double x, double y, double soft)
    {
        double R = G1.ClockR, r = Sqrt(x * x + y * y), an = Atan2(x, y) / (2 * PI) * 12, dd = Abs(an - Round(an)) * r * 2 * PI / 12; V3 o = Mix(C(22, 23, 25), coal, Sm(0.2, 1.0, r / R)); bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0008; return Mix(o, ink, (1 - Sm(hw - soft, hw + soft, dd)) * In(r, q ? 0.0165 : 0.0190, 0.0225, soft));
    }
    static byte[] Gauges()
    {
        int w = G1.DashW, h = G1.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 14; o[i + 2] = 15; o[i + 3] = 255; } double q = 1 / G1.DashDpm; const int S = 2;
        Action<double, double, double, double, int, int, Func<double, double, double, V3>> draw = (x0, x1, y0, y1, left, top, f) => { int pw = (int)Round((x1 - x0) * G1.DashDpm), ph = (int)Round((y1 - y0) * G1.DashDpm); Parallel.For(0, Min(h - top, ph + 2), j => { for (int i = 0; i < Min(w - left, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0008; c = c + f(x + wb, y - wb, 0.00032); } c = c * (1.0 / (S * S)); double n = Nz.F((left + i) * 0.05, (top + j) * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(92, 94, 96), 0.12 * Sm(0.55, 0.78, n)); int k = ((top + j) * w + left + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } }); };
        draw(G1.PlX0, G1.PlX1, G1.PlY0, G1.PlY1, 0, 0, Face); draw(-G1.ClockR, G1.ClockR, -G1.ClockR, G1.ClockR, 2, G1.ClockTop, Clock); return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 19); Easel.PngA(Path.Combine(folder, "gone_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "gone_lore_dash.png"), G1.DashW, G1.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "gone_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}
