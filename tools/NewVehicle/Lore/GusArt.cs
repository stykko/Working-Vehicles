using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple pickup of 1955: a silver grey with some blue in it that the sun bleached on hood and roof, a dull bright grille, black wheels
/// with a ring, a bed of oak boards between steel strips; grey steel inside and a bench of grey cloth with dark blue edges. Everything small is drawn
/// here: slats, lamps, pressed panels, ribs, dials, pleats. Metres of the model.
/// </summary>
static class GusArt
{
    static readonly V3[] Chalk = Easel.R(84, 89, 94, 136, 143, 149, 174, 181, 186, 208, 213, 216), Black = Easel.R(12, 13, 14, 27, 28, 30, 46, 48, 51, 86, 89, 93);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v); double[] silver = { 40, 45, 50, 83, 91, 98, 125, 134, 141, 176, 184, 189 };
        a("paint", silver); a("roof", new double[] { 42, 47, 52, 87, 95, 102, 129, 138, 145, 180, 188, 193 }); a("trunkface", silver); a("bed", new double[] { 36, 40, 45, 74, 81, 88, 112, 120, 127, 160, 168, 173 });
        a("gasket", new double[] { 11, 11, 12, 23, 23, 25, 40, 41, 43, 74, 76, 79 }); a("board", new double[] { 13, 13, 14, 28, 28, 30, 47, 48, 50, 84, 87, 90 }); a("bar", new double[] { 54, 56, 59, 106, 109, 112, 154, 157, 159, 200, 202, 202 }); a("park", new double[] { 92, 42, 16, 158, 78, 28, 196, 112, 46, 222, 160, 96 });
        a("wood", new double[] { 44, 34, 25, 90, 71, 53, 128, 105, 82, 164, 144, 122 }); a("trim", new double[] { 50, 53, 55, 96, 100, 102, 140, 145, 146, 186, 190, 190 }); a("seat", new double[] { 40, 41, 43, 78, 80, 83, 110, 112, 114, 148, 149, 149 }); a("vinyl", new double[] { 15, 20, 32, 32, 42, 62, 52, 65, 88, 94, 106, 126 });
        a("card", new double[] { 32, 37, 42, 69, 77, 85, 106, 115, 124, 156, 164, 171 }); a("dash", new double[] { 33, 38, 44, 72, 80, 89, 111, 121, 130, 162, 170, 177 }); a("cloth", new double[] { 34, 38, 43, 70, 77, 84, 102, 110, 118, 144, 151, 157 }); a("mat", new double[] { 11, 11, 12, 24, 24, 25, 40, 41, 42, 68, 69, 70 });
        a("strip", new double[] { 35, 40, 46, 76, 84, 93, 116, 126, 135, 166, 174, 181 }); a("wheelrim", new double[] { 11, 11, 12, 25, 26, 27, 44, 45, 48, 82, 84, 88 }); a("spoke", new double[] { 11, 11, 12, 25, 26, 27, 44, 45, 48, 82, 84, 88 }); a("hub", new double[] { 11, 11, 12, 25, 26, 27, 44, 45, 48, 82, 84, 88 }); a("knob", new double[] { 58, 60, 62, 112, 115, 117, 160, 163, 165, 204, 206, 206 });
        var h = Easel.how; h["paint"] = new[] { 0.36, 0.26, 0.32, 0.60, 0.16, 0.16, 0.30, 0.70 }; h["roof"] = new[] { 0.40, 0.20, 0.28, 0.50, 0.10, 0.12, 0.2, 0.70 }; h["trunkface"] = new[] { 0.36, 0.16, 0.32, 0.65, 0.12, 0.05, 0.3, 0.6 }; h["bed"] = new[] { 0.34, 0.20, 0.44, 0.70, 0.12, 0.12, 0.2, 0.8 };
        h["gasket"] = new[] { 0.34, 0.10, 0.30, 0.4, 0.1, 0.01, 0, 0.2 }; h["board"] = new[] { 0.36, 0.14, 0.40, 0.55, 0.14, 0.03, 0, 0.8 }; h["bar"] = new[] { 0.46, 0.12, 0.40, 0.55, 0.26, 0.012, 0, 0.6 }; h["park"] = new[] { 0.50, 0.24, 0.30, 0.4, 0, 0.012, 0, 0.4 }; h["wood"] = new[] { 0.42, 0.06, 0.62, 0.60, 0, 0.10, 0, 0.2 };
        h["seat"] = new[] { 0.38, 0.24, 0.28, 0.85, 0.12, 0.09, 0.15, 0.4 }; h["vinyl"] = new[] { 0.34, 0.20, 0.28, 0.80, 0.10, 0.09, 0.15, 0.4 }; h["card"] = new[] { 0.36, 0.20, 0.32, 0.75, 0.12, 0.09, 0.1, 0.55 }; h["dash"] = new[] { 0.38, 0.22, 0.30, 0.80, 0.18, 0.06, 0.2, 0.75 }; h["cloth"] = new[] { 0.38, 0.16, 0.30, 0.65, 0.0, 0.10, 0.1, 0.25 }; h["mat"] = new[] { 0.34, 0.14, 0.40, 0.80, 0.05, 0.10, 0, 0.3 };
        h["strip"] = new[] { 0.40, 0.20, 0.30, 0.55, 0.16, 0.03, 0.1, 0.8 }; h["spoke"] = new[] { 0.40, 0.10, 0.30, 0.4, 0.14, 0.01, 0, 0.5 }; h["knob"] = new[] { 0.50, 0.20, 0.20, 0.4, 0.2, 0.01, 0, 0.2 };
        Easel.AxF = Gus.AxF; Easel.AxR = Gus.AxR; Easel.HubY = Gus.HubY;
        // round shoulders: light on top of every swelling, dark where it turns under
        Easel.Bands = p => { double cab = Abs(p.x) < 0.89 && p.z < 0.80 && p.z > -0.50 ? 1 : 0; return cab > 0 ? 0.12 * Exp(-Pow((p.y - 1.27) / 0.09, 2)) - 0.10 * Exp(-Pow((p.y - 0.53) / 0.07, 2)) : p.y < 0.75 ? 0.08 * Exp(-Pow((p.y - 0.66) / 0.08, 2)) - 0.16 * Exp(-Pow((p.y - 0.38) / 0.08, 2)) : 0.10; };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    // ------------------------------------------------------------------ where the sun took the shine: x, z, half its width, half its length
    static readonly double[][] roofSpots = { new[] { -0.20, 0.14, 0.32, 0.22 }, new[] { 0.36, -0.04, 0.20, 0.17 } }, hoodSpots = { new[] { 0.18, 1.36, 0.22, 0.30 }, new[] { -0.30, 1.62, 0.16, 0.22 }, new[] { -0.34, 1.04, 0.18, 0.11 } };
    static double Spot(double[][] l, double x, double z) { double best = -9; foreach (var e in l) best = Max(best, 1 - Pow(Pow(Abs(x - e[0]) / e[2], 2.4) + Pow(Abs(z - e[1]) / e[3], 2.4), 1 / 2.4)); return best + 1.25 * (Nz.F(x * 5 + 7, z * 5, 3, 4) - 0.5) + 0.40 * (Nz.F(x * 24, z * 24 + 5, 8, 3) - 0.5); }
    /// <summary>More than 0 inside a rectangle with round corners: how far from its border.</summary>
    static double Inset(double x, double y, double x0, double x1, double y0, double y1, double r) { double dx = Max(x0 + r - x, x - x1 + r), dy = Max(y0 + r - y, y - y1 + r); return r - (dx > 0 && dy > 0 ? Sqrt(dx * dx + dy * dy) : Max(dx, dy)); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; string n = c.Name;
        switch (n)
        {
            case "roof": return Mix(o, Easel.Tone(Chalk, t + 0.04), 0.72 * Sm(-0.10, 0.16, Spot(roofSpots, p.x, p.z)));
            case "hood": return Mix(o, Easel.Tone(Chalk, t + 0.04), 0.72 * Sm(-0.10, 0.16, Spot(hoodSpots, p.x, p.z)));
            case "firewall": case "wallSide": case "bay": case "lip": case "support": return Easel.Tone(Easel.Ramps["paint"], t - 0.10);
            case "bayFloor": case "bayStep": return Easel.Tone(Easel.Ramps["under"], t - 0.05);
            case "hoodIn": return Easel.Tone(Easel.Ramps["paint"], t - 0.06);
            case "bedFloor": { double b = p.x / 0.160 + 0.5; int k = (int)Floor(b) + 7; double l = 0.62 * (Hash(k, 3) - 0.5) + 0.5 * (Nz.F(p.x * 46, p.z * 1.7 + k * 3.7, k * 2.3, 3) - 0.5); return Easel.Tone(Easel.Ramps["wood"], t + 0.55 * l); }
            case "column": return Easel.Tone(Black, t + 0.06);
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 14, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(58, 37, 28), C(122, 76, 48), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.88 * k); }
    /// <summary>A pressed step in the sheet: dark on one side of the line, light on the other. d = how far from it (m).</summary>
    static V3 Step(V3 o, string look, double d, double s, double brk, double w = 0.0042, double k = 1) { o = Mix(o, o * 0.50, 0.70 * k * Line(d + w * 1.1, w, w * 0.7)); return Mix(o, Tn(look, 1.14), 0.60 * k * (0.35 + 0.65 * brk) * Line(d - w * 0.8, w * 0.75, s)); }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0060, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- cab
            case "door":
            {
                { double r = Sqrt(Pow(z + 0.180, 2) + Pow(y - 1.160, 2)); o = Mix(o, C(20, 22, 24), 1 - Sm(0.0115, 0.0150, r)); o = Mix(o, Tn("grey", 1.05), 1 - Sm(0.0070, 0.0095, r)); }
                { double hz = (z + 0.110) / 0.100, hy = (y - 1.196) / 0.014; o = Mix(o, o * 0.52, 0.55 * (1 - Sm(0.30, 1.0, hz * hz + hy * hy))); } o = Mix(o, Tn("paint", 1.18), 0.35 * brk * Line(y - 1.322, 0.0040, 0.003));
                o = Rust(p, o, Max(0.95 * Sm(0.580, 0.495, y), 0.50 * Sm(0.60, 0.66, z) * Sm(0.72, 0.60, y))); break;
            }
            case "doorSill": o = Rust(p, o, 0.30); break;
            case "corner": o = Mix(o, Tn("paint", 1.18), 0.35 * brk * Line(y - 1.322, 0.0040, 0.003)); o = Rust(p, o, 1.0 * Sm(0.66, 0.50, y) * Sm(-0.44, -0.34, z)); break;
            case "cowlSide": case "cowl":
            {
                // slots where the cab breathes, one above the other
                if (ax > 0.70 && c.N[i].x > 0.4) { double k = In(z, 0.712, 0.782, 0.003) * In(y, 0.965, 1.160, 0.002), t = (y - 0.965) / 0.0244; t -= Floor(t); o = Mix(o, C(15, 17, 19), 0.88 * k * Line(t - 0.42, 0.17, 0.10)); o = Mix(o, Tn("paint", 1.28), 0.65 * brk * k * Line(t - 0.74, 0.10, 0.08)); }
                o = Rust(p, o, 0.85 * Sm(0.66, 0.51, y)); break;
            }
            case "roof": { double v = Spot(roofSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk); break; }
            case "gasketF": case "gasketR": case "gasketC": case "reveal": case "windowIn": case "windowInC": o = Mix(o, Tn("gasket", 1.25), 0.40 * brk * Line(near - 0.008, 0.0030, 0.002)); break;
            // ---------------------------------------------------------- hood and front
            case "hood":
            {
                // the seam between its two halves
                double on = Sm(0.99, 1.03, y); o = Mix(o, o * 0.45, 0.75 * on * Line(p.x, 0.0024, s)); o = Mix(o, Tn("paint", 1.22), 0.45 * on * (0.3 + 0.7 * brk) * Line(ax - 0.0070, 0.0030, s)); double v = Spot(hoodSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.38), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk);
                { double hz = p.x / 0.225, hy = (p.y - 1.006) / 0.040; if (z > 1.95) o = Mix(o, o * 0.50, 0.60 * (1 - Sm(0.65, 1.10, hz * hz + hy * hy))); } o = Rust(p, o, 0.50 * Sm(1.06, 1.01, y) * Sm(1.40, 1.10, z) + 0.42 * Sm(0.975, 0.925, y)); break;
            }
            case "fender": o = Rust(p, o, 0.50 * Sm(1.02, 0.90, z) * Sm(0.86, 0.70, y)); { double r = Sqrt(Pow(ax - Gus.Lamp.x, 2) + Pow(p.y - Gus.Lamp.y, 2)); if (z > 1.90) o = Mix(o, o * 0.52, 0.65 * (1 - Sm(0.112, 0.140, r))); } break;
            case "fenderLow":
            {
                double r = Sqrt((z - Gus.AxF) * (z - Gus.AxF) + (y - Gus.HubY) * (y - Gus.HubY)); o = Mix(o, o * 0.55, 0.45 * Line(near - 0.020, 0.0030, 0.003) * (r < 0.60 ? 1 : 0)); if (z > 1.95) o = Mix(o, o * 0.55, 0.55 * Rect(ax, y, 0.58, 0.815, 0.495, 0.755, 0.012)); o = Rust(p, o, Max(0.95 * Sm(0.56, 0.36, y) * Sm(1.12, 0.96, z), Max(0.62 * Sm(0.50, 0.41, y) * Sm(1.80, 1.95, z), 0.55 * Sm(0.040, 0.012, near) * (r < 0.55 ? 1 : 0)))); break;
            }
            case "lipF": case "header": case "bedPost": o = Rust(p, o, 0.20); break;
            case "chin": o = Rust(p, o, 0.45); break;
            case "grille": { double t = y / 0.034; t -= Floor(t); o = Mix(o, C(7, 8, 9), 0.80); o = Mix(o, C(50, 54, 58), 0.42 * Line(t - 0.5, 0.10, 0.08) * (0.4 + 0.6 * brk) * In(y, 0.52, 0.87, 0.004)); { double u = x / 0.0125; u -= Floor(u); o = Mix(o, C(20, 22, 24), 0.35 * Line(u - 0.5, 0.18, 0.12)); } break; }
            case "barTop": case "barMid": case "barLow": case "post": o = Mix(o, Tn("bar", 1.22), 0.50 * brk * Line(near - 0.012, 0.0036, 0.003)); o = Rust(p, o, 0.34); break;
            case "wing": o = Mix(o, Tn("bar", 1.22), 0.45 * brk * Sm(0.1, 0.7, c.N[i].y)); o = Rust(p, o, 0.22); break;
            case "parkBox.f": { double k = Min(0.080 - Abs(ax - 0.702), 0.057 - Abs(y - 0.583)); o = Mix(o, o * 0.55, 0.6 * Line(k - 0.010, 0.0030, 0.002)); o = Mix(o, Tn("bar", 1.20), 0.45 * brk * Line(k - 0.0155, 0.0028, s)); o = Rust(p, o, 0.36); break; }
            case "park.f": { double u = p.x - 0.705, v = p.y - 0.583, k = Min(0.059 - Abs(u), 0.032 - Abs(v)), t = u / 0.0095; t -= Floor(t); o = Mix(o, o * 0.70, 0.6 * Line(t - 0.5, 0.16, 0.10)); o = Mix(o, Tn("bar", 0.92 + 0.4 * (brk - 0.5)), 1 - Sm(0.0045 - s, 0.0045 + s, k)); o = Mix(o, C(16, 15, 14), 0.8 * Line(k - 0.0054, 0.0014, s)); o = Mix(o, C(206, 208, 208), 0.45 * Sm(0.62, 0.74, Nz.F(u * 40, v * 40 + 3, 5, 3))); break; }
            case "headlamp":
            {
                double r = q.Len, sx = q.x / 0.090, sy = q.y / 0.090, t = q.x / 0.0190; V3 g = Mix(C(116, 119, 115), C(200, 200, 188), Sm(-0.9, 0.7, sy + 0.35 * sx)) * (0.94 + 0.10 * Nz.F(q.x * 60, 4, 2, 2)); t -= Floor(t); g = g * (1 - 0.13 * Line(t - 0.5, 0.10, 0.10)); g = Mix(g, C(214, 220, 224), 0.75 * Sm(0.56, 0.74, Nz.F(q.x * 20 + 5, q.y * 20, 5, 3) + 0.10 * sy));
                o = Mix(g, Tn("bar", 0.86 + 0.40 * (brk - 0.5) + 0.20 * Sm(-0.10, 0.10, q.y) - 0.30 * Sm(0.1080, 0.1140, r)), Sm(0.0896 - s, 0.0896 + s, r)); o = Mix(o, C(18, 18, 18), 0.88 * Line(r - 0.0896, 0.0026, s)); break;
            }
            case "bumperF": o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.55 * In(y, 0.470, 0.494, 0.006)); o = Mix(o, o * 0.62, 0.50 * Sm(0.420, 0.375, y)); foreach (double e in new[] { 0.40, 0.72 }) { double r = Sqrt((ax - e) * (ax - e) + (y - 0.438) * (y - 0.438)); o = Mix(o, o * 0.42, 0.75 * Line(r - 0.0115, 0.0022, s)); o = Mix(o, Tn("bumper", 1.15), 0.7 * (1 - Sm(0.0080, 0.0105, r))); } o = Rust(p, o, 0.42 * Sm(0.66, 0.84, ax) + 0.25); break;
            // ---------------------------------------------------------- bed
            case "rearFender": o = Mix(o, o * 0.45, 0.65 * (1 - Sm(0.004, 0.018, ax - 0.675))); o = Rust(p, o, 0.60 * (1 - Sm(0.010, 0.045, ax - 0.675))); break;
            case "rearSide": { double r = Sqrt((z - Gus.AxR) * (z - Gus.AxR) + (y - Gus.HubY) * (y - Gus.HubY)); o = Mix(o, o * 0.55, 0.45 * Line(near - 0.020, 0.0030, 0.003) * (r < 0.55 ? 1 : 0)); o = Rust(p, o, Max(0.95 * Sm(0.58, 0.38, y), 0.55 * Sm(0.040, 0.012, near) * (r < 0.52 ? 1 : 0))); break; }
            case "bedSide":
            {
                o = Mix(o, o * 0.44, 0.70 * In(y, 1.036, 1.064, 0.008)); foreach (double e in new[] { BedF + 0.045, BedR + 0.045 }) o = Step(o, "paint", (e < -1 ? 1 : -1) * (z - e), s, brk, 0.0042, 0.8 * Sm(1.050, 1.036, y)); foreach (double e in new[] { -0.735, -1.480, -2.225 }) { double k = Rect(z, y, e - 0.030, e + 0.030, 1.090, 1.112, 0.002) * Sm(0.735, 0.741, ax); o = Mix(o, C(12, 13, 15), 0.90 * k); }
                o = Rust(p, o, Max(0.80 * Sm(0.60, 0.51, y), 0.50 * Sm(1.100, 1.126, y))); break;
            }
            case "bedIn": foreach (double e in new[] { -0.735, -1.480, -2.225 }) if (y < 1.080) o = Step(o, "bed", Abs(z - e) - 0.034, s, brk, 0.0040, 0.9); o = Rust(p, o, 0.62 * Sm(0.88, 0.70, y) + 0.24); break;
            case "bedWall": foreach (double e in new[] { 0.775, 0.875, 0.975 }) o = Step(o, "bed", 0.013 - Abs(y - e), s, brk, 0.0042, 0.9); o = Rust(p, o, 0.55 * Sm(0.82, 0.69, y) + 0.24); break;
            case "bedFloor":
            {
                double b = x / 0.160, k = Abs(b - Round(b)) * 0.160, st = 1 - Sm(0.0110 - s, 0.0110 + s, k); o = Mix(o, o * 0.38, 0.75 * (1 - Sm(0.0120, 0.0180, k))); { double g = Nz.F(p.x * 90, p.z * 2.4, 5, 3); o = Mix(o, o * 0.55, 0.55 * Sm(0.60, 0.70, g)); }
                V3 iron = Rust(p, Mix(C(34, 34, 35), C(88, 89, 90), 0.25 + 0.6 * brk), 0.9); foreach (double e in new[] { -0.60, -0.95, -1.30, -1.65, -2.00, -2.35 }) { double r = Sqrt((z - e) * (z - e) + k * k); iron = Mix(iron, C(16, 16, 17), 0.7 * Line(r - 0.0062, 0.0016, s)); } o = Mix(o, iron, st); o = Mix(o, C(168, 177, 186), 0.62 * Sm(0.60, 0.74, Nz.F(p.x * 4 + 6, p.z * 4, 9, 4) + 0.10 * Sm(0.45, 0.63, ax))); break;
            }
            case "gate":
            {
                double k = Inset(p.x, p.y, -0.530, 0.530, 0.772, 1.030, 0.040), k2 = k - 0.045; o = Mix(o, o * 0.50, 0.62 * Line(k + 0.0020, 0.0030, 0.002)); o = Mix(o, Tn("paint", 1.20), 0.55 * (0.3 + 0.7 * brk) * Line(k - 0.0045, 0.0042, s)); o = Mix(o, o * 0.55, 0.60 * Line(k2 - 0.0045, 0.0036, 0.002)); o = Mix(o, Tn("paint", 1.20), 0.50 * (0.3 + 0.7 * brk) * Line(k2 + 0.0020, 0.0036, s)); o = Mix(o, o * 0.90, k2 > 0 ? 0.9 : 0);
                o = Rust(p, o, 0.75 * Sm(0.76, 0.712, p.y) + 0.10); break;
            }
            case "sillR": case "gateFoot": o = Rust(p, o, 0.60); break;
            case "tail": { double r = q.Len, a = q.x / 0.0088; a -= Floor(a); V3 red = Tn("tail", 0.45 + 0.5 * (brk - 0.5) + 0.20 * Sm(-0.03, 0.03, q.y)); red = Mix(red, red * 0.55, 0.5 * Line(a - 0.5, 0.14, 0.08)); red = Mix(red, C(196, 200, 203), 0.50 * Sm(0.64, 0.76, Nz.F(q.x * 36, q.y * 36 + 3, 5, 3))); o = Mix(red, Tn("bar", 0.80 + 0.4 * (brk - 0.5) + 0.15 * Sm(-0.03, 0.03, q.y)), Sm(0.0370 - s, 0.0370 + s, r)); o = Mix(o, C(14, 12, 12), 0.8 * Line(r - 0.0372, 0.0018, s)); break; }
            case "bumperR": o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.55 * In(y, 0.500, 0.524, 0.006)); o = Mix(o, o * 0.62, 0.50 * Sm(0.452, 0.412, y)); foreach (double e in new[] { 0.42, 0.72 }) { double r = Sqrt((ax - e) * (ax - e) + (y - 0.474) * (y - 0.474)); o = Mix(o, o * 0.42, 0.75 * Line(r - 0.0115, 0.0022, s)); o = Mix(o, Tn("bumper", 1.15), 0.7 * (1 - Sm(0.0080, 0.0105, r))); } o = Rust(p, o, 0.42); break;
            case "plateR.b": { double u = x / 0.305 + 0.5, v = (y - Gus.PlateAt.y) / 0.152 + 0.5; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(38, 58, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 31, 0.018)); o = Mix(o, C(48, 66, 90), 0.75 * Line(Min(Min(u, 1 - u) * 2.0, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * 2.0 - 0.74, 2) + Pow(v - 0.89, 2))))); break; }
            case "board": if (c.N[i].y > 0.6) { double t = p.x / 0.0165; t -= Floor(t); o = Mix(o, C(8, 8, 9), 0.70 * Line(t - 0.5, 0.17, 0.09)); o = Mix(o, Tn("board", 1.25), 0.45 * brk * Line(t - 0.78, 0.07, 0.07)); o = Mix(o, C(150, 160, 170), 0.55 * Sm(0.58, 0.72, Nz.F(p.x * 12, p.z * 6, 5, 4))); } break;
            case "mirrorB": { double u = (q.x - c.S.X0) / (c.S.X1 - c.S.X0), v = (q.y - c.S.Y0) / (c.S.Y1 - c.S.Y0), r = q.Len; o = Mix(C(74, 86, 98), C(166, 178, 188), Sm(-0.2, 1.1, v + 0.4 * u - 0.3 + 0.4 * (brk - 0.5))); o = Mix(o, Tn("grey", 0.8), Sm(0.0510, 0.0530, r)); break; }
            case "hoodIn": { double d = Min(Abs((z - 1.42) * 0.62 - x * 0.78), Abs((z - 1.42) * 0.62 + x * 0.78)), k = Min(d, Abs(near - 0.060)); if (z < 1.80) { o = Mix(o, o * 0.50, 0.75 * Line(k - 0.030, 0.010, 0.008)); o = Mix(o, Tn("paint", 0.80), 0.50 * (1 - Sm(0.010, 0.026, k))); o = Mix(o, Tn("paint", 1.25), 0.40 * brk * Line(k - 0.020, 0.0030, s)); } break; }
            case "firewall": foreach (double e in new[] { 0.20, 0.42 }) o = Step(o, "paint", 0.030 - Abs(ax - e), s, brk, 0.0045, 0.6); o = Rust(p, o, 0.40 * Sm(0.62, 0.45, y)); break;
            case "bay": o = Rust(p, o, 0.50 * Sm(0.70, 0.55, y) + 0.12); break;
            case "wheelIn": case "tread": return CadArt.Detail(c, i, o);
            // ---------------------------------------------------------- the wheel: rubber with rough snow at its edge, black steel, a bright ring and a plain cap
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 11, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.216)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.276) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.245, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.308, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.012, r - 0.216)));
                    double edge = Sm(0.312, 0.352, rr + 0.075 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.24, 0.30, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots)); break;
                }
                V3 g = Easel.Tone(Black, 0.52 + 0.50 * m + 0.10 * sa - 0.40 * Exp(-Pow((rr - 0.166) / 0.008, 2)) + 0.30 * Exp(-Pow((rr - 0.144) / 0.010, 2))); double h = (a / (2 * PI) + 0.125) * 4; h -= Floor(h); double slot = Line(rr - 0.1520, 0.0060, 0.002) * Line((h - 0.5) / 4 * 2 * PI * r, 0.034, 0.004); g = Mix(g, C(5, 5, 6), 0.92 * slot); g = Mix(g, C(96, 62, 44), 0.60 * Sm(0.60, 0.72, Nz.F(q.x * 20 + 7, q.y * 20, 5, 4)));
                V3 ring = Tn("bar", 0.66 + 0.34 * Exp(-Pow((rr - 0.203) / 0.005, 2)) - 0.30 * Exp(-Pow((rr - 0.192) / 0.004, 2)) + 0.16 * sa + 0.34 * m); ring = Mix(ring, C(104, 70, 50), 0.60 * Sm(0.60, 0.72, Nz.F(q.x * 22 + 5, q.y * 22, 5, 4))); g = Mix(g, ring, Sm(0.1770 - s, 0.1770 + s, rr)); g = Mix(g, C(8, 9, 9), 0.7 * Line(rr - 0.1755, 0.0030, 0.002));
                double cap = 1 - Sm(0.1240 - s, 0.1240 + s, rr); V3 k5 = Tn("bar", 0.72 + 0.34 * Exp(-Pow((rr - 0.114) / 0.006, 2)) - 0.30 * Exp(-Pow((rr - 0.078) / 0.005, 2)) + 0.18 * Sm(-0.08, 0.09, q.y) + 0.34 * m); k5 = Mix(k5, C(104, 70, 50), 0.55 * Sm(0.62, 0.74, Nz.F(q.x * 26 + 2, q.y * 26, 5, 4))); o = Mix(g, C(8, 9, 9), 0.7 * Line(rr - 0.1265, 0.0036, 0.002)); o = Mix(o, k5, cap);
                o = Mix(o, C(188, 197, 206), 0.80 * Sm(0.60, 0.70, u + 0.18 * (f - 0.5) + 0.07 * Sm(0.02, -0.16, q.y))); break;
            }
            // ---------------------------------------------------------- inside
            case "seat": case "back":
            {
                // grey cloth in the middle, a dark blue border with a pale welt between both
                bool back = n == "back"; if (back && c.N[i].z < -0.3) { o = Tn("vinyl", 0.6 + 0.3 * brk); o = Mix(o, o * 0.55, 0.7 * Line(p.y - 1.15, 0.006, 0.006)); break; }
                double k = back ? Inset(ax, p.y, -0.1, 0.615, 0.985, 1.335, 0.055) : Inset(ax, p.z, -0.1, 0.640, -0.185, 0.150, 0.050); V3 edge = Tn("vinyl", 0.55 + 0.35 * (brk - 0.4) + 0.25 * Sm(0.2, 0.9, c.N[i].y)); if (!back && p.y < 0.90 || back && p.y > 1.36) k = Min(k, -0.02);
                if (k > 0) { double pit = 0.0615, t = ax / pit; o = Mix(o, o * 0.55, 0.65 * (1 - Sm(0.0020, 0.0085, Abs(t - Round(t)) * pit)) * (0.55 + 0.45 * brk) * Sm(0, 0.010, k)); { double w = p.x * 190, v = (back ? p.y : p.z) * 190; o = o * (0.95 + 0.10 * Nz.F(w, v, 3, 2)); } }
                o = Mix(edge, o, Sm(-s, s, k)); o = Mix(o, Tn("seat", 1.45), 0.80 * (0.5 + 0.5 * brk) * Line(k + 0.0030, 0.0034, s)); o = Mix(o, o * 0.45, 0.70 * Line(k - 0.0035, 0.0030, 0.002)); o = Mix(o, C(70, 60, 50), 0.30 * Sm(0.54, 0.72, Nz.F(p.x * 5 + 13, p.y * 5, p.z * 5, 4)));
                // the driver's place is worn, and torn at its edge
                { double w = Sm(0.22, 0.05, Sqrt(Pow(p.x + 0.37, 2) + Pow(back ? (p.y - 1.15) * 0.9 : (p.z + 0.01) * 1.1, 2))); o = Mix(o, Tn("seat", 1.35), 0.38 * w * Sm(0.40, 0.62, Nz.F(p.x * 12, p.y * 12, p.z * 12, 4))); } if (!back) { double e = Sqrt(Pow((p.x + 0.545) * 0.8, 2) + Pow((p.z - 0.150) * 1.7, 2)) + 0.030 * (Nz.F(p.x * 40, p.z * 40, 3, 3) - 0.5); if (p.y > 0.90) { o = Mix(o, Tn("vinyl", 1.45), 1 - Sm(0.036, 0.042, e)); o = Mix(o, C(178, 168, 140), 1 - Sm(0.028, 0.032, e)); } } break;
            }
            case "ceiling": case "cornerIn": case "wallIn": if (n == "ceiling") foreach (double e in new[] { 0.120 }) { o = Mix(o, o * 0.50, 0.75 * (1 - Sm(0.002, 0.012, Abs(p.z - e)))); o = Mix(o, Tn("cloth", 1.2), 0.35 * Line(p.z - e - 0.015, 0.005, 0.004)); } o = Mix(o, C(74, 72, 68), 0.45 * Sm(0.60, 0.74, Nz.F(p.x * 3.2 + 8, p.z * 3.2, p.y * 3.2, 4))); break;
            case "kick": foreach (double[] e in new[] { new[] { 0.690, 1.00 }, new[] { 0.745, 0.72 } }) { double r = Sqrt((p.z - e[0]) * (p.z - e[0]) + (p.y - e[1]) * (p.y - e[1])); o = Mix(o, Tn("grey", 0.9), 1 - Sm(0.005, 0.007, r)); } break;
            case "floor": case "toe":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double t = x / 0.030; t -= Floor(t); double k = n == "floor" ? Rect(ax, z, 0.13, 0.64, 0.18, 0.43, 0.004) : Rect(ax, y, 0.10, 0.62, 0.545, 0.76, 0.004); o = Mix(o, o * 0.45, 0.65 * k * Line(t - 0.5, 0.17, 0.08)); o = Mix(o, C(118, 122, 126), 0.45 * Sm(0.56, 0.72, Nz.F(x * 9 + 5, y * 9, z * 9, 4)) * (y < 0.62 ? 1 : 0)); break;
            }
            case "dash": o = Dash(x, y, p.z, s, brk, o); break;
            case "bezel": o = Mix(o, Tn("bar", 1.25), 0.5 * brk * Sm(0.0, 0.05, q.y)); break;
            case "glove": { double k = near; o = Mix(o, o * 0.62, 0.6 * Line(k - 0.0110, 0.0026, 0.002)); o = Mix(o, Tn("strip", 1.20), 0.45 * brk * Line(k - 0.0160, 0.0032, s)); break; }
            case "card":
            {
                // steel, pressed: a fold under the window, the big panel with the hole of the lock covered by a plate, ribs at the bottom
                foreach (double e in new[] { 0.985, 1.030 }) o = Step(o, "card", y - e, s, brk, 0.0038, 0.9 * In(z, -0.170, 0.610, 0.01)); { double k = Inset(z, y, -0.130, 0.540, 0.690, 0.930, 0.040); o = Mix(o, o * 0.46, 0.75 * Line(k + 0.0030, 0.0036, 0.003)); o = Mix(o, Tn("card", 1.22), 0.60 * (0.35 + 0.65 * brk) * Line(k - 0.0046, 0.0036, s)); }
                foreach (double e in new[] { 0.575, 0.615, 0.655 }) o = Step(o, "card", 0.009 - Abs(y - e), s, brk, 0.0032, 0.9 * In(z, -0.140, 0.590, 0.01)); foreach (double[] e in new[] { new[] { 0.10, 1.150 }, new[] { 0.52, 1.150 }, new[] { -0.15, 1.150 }, new[] { 0.60, 1.080 } }) { double r = Sqrt((z - e[0]) * (z - e[0]) + (y - e[1]) * (y - e[1])); o = Mix(o, C(20, 22, 26), 0.8 * (1 - Sm(0.0045, 0.0065, r))); o = Mix(o, Tn("grey", 1.0), 1 - Sm(0.0025, 0.0040, r)); }
                { double r0 = Sqrt(Pow(z - 0.285, 2) + Pow(y - 1.092, 2)), r1 = Sqrt(Pow(z - 0.470, 2) + Pow(y - 1.138, 2)); foreach (double r in new[] { r0, r1 }) { o = Mix(o, C(16, 18, 20), 0.75 * (1 - Sm(0.018, 0.024, r))); o = Mix(o, Tn("grey", 0.95), 1 - Sm(0.0150 - s, 0.0150 + s, r)); } } o = Mix(o, C(120, 126, 130), 0.40 * Sm(0.60, 0.74, Nz.F(z * 7 + 4, y * 7, 3, 4)) * Sm(0.74, 0.58, y)); break;
            }
            case "ring": { double a = Gus.SteerAt.x - p.x; o = Mix(o, C(92, 92, 92), 0.30 * Sm(0.60, 0.68, Nz.F(p.x * 34, p.y * 34, p.z * 34, 3)) * Sm(0.02, 0.14, Abs(a))); break; }
            case "hub": { double r = q.Len; o = Mix(o, Tn("bar", 0.95 + 0.4 * (brk - 0.5)), Sm(0.0370, 0.0385, r) * (1 - Sm(0.0445, 0.0460, r))); o = Mix(o, C(7, 7, 8), 0.85 * Line(r - 0.0365, 0.0018, s)); break; }
            case "pedal": { double r = q.Len; o = Mix(o, C(8, 8, 9), 0.7 * Line(r - 0.0300, 0.0022, s)); o = Mix(o, C(8, 8, 9), 0.7 * Line(r - 0.0185, 0.0022, s)); o = Mix(o, C(8, 8, 9), 0.7 * (1 - Sm(0.006, 0.009, r))); break; }
        }
        if (n.StartsWith("gas.")) { double t = (p.y * 0.62 + p.z * 0.78) / 0.0165; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }
    const double BedF = Gus.BedF, BedR = Gus.BedR;

    /// <summary>The dashboard: painted steel, a hollow around each round instrument, the slotted plate of the loudspeaker, a row of knobs at the lower edge.</summary>
    static V3 Dash(double x, double y, double z, double s, double brk, V3 o)
    {
        if (y > 1.300) return o; foreach (double e in new[] { Gus.GaugeX0, Gus.GaugeX1 }) { double r = Sqrt((x - e) * (x - e) + (y - Gus.GaugeY) * (y - Gus.GaugeY)); o = Mix(o, o * 0.50, 0.65 * (1 - Sm(Gus.GaugeR + 0.012, Gus.GaugeR + 0.034, r))); o = Mix(o, C(13, 13, 14), 1 - Sm(Gus.GaugeR + 0.004, Gus.GaugeR + 0.006, r)); }
        {
            double k = Inset(x, y, -0.165, 0.173, 1.114, 1.246, 0.020), t = (y - 1.114) / 0.0166; t -= Floor(t); o = Mix(o, o * 0.50, 0.65 * In(k, -0.012, 0, 0.004)); if (k > 0) { o = Tn("bar", 0.78 + 0.30 * (brk - 0.5)); double r = Sqrt((x - Gus.ClockX) * (x - Gus.ClockX) + (y - Gus.ClockY) * (y - Gus.ClockY)); o = Mix(o, C(9, 10, 11), 0.92 * Line(t - 0.5, 0.24, 0.05) * Sm(0.006, 0.009, k) * Sm(0.040, 0.0425, r)); o = Mix(o, Tn("bar", 1.18), 0.5 * brk * Line(t - 0.86, 0.06, 0.05) * Sm(0.040, 0.0425, r)); o = Mix(o, C(11, 12, 13), 1 - Sm(0.0270, 0.0290, r)); o = Mix(o, o * 0.4, 0.7 * Line(r - 0.0300, 0.0014, s)); }
        }
        foreach (double e in new[] { -0.520, -0.460, -0.400, -0.340, 0.235, 0.300 }) { double r = Sqrt((x - e) * (x - e) + (y - 1.0800) * (y - 1.0800)); o = Mix(o, C(14, 16, 18), 0.80 * (1 - Sm(0.0115, 0.0165, r))); o = Mix(o, Tn("bar", 0.95), 1 - Sm(0.0115 - s, 0.0115 + s, r)); o = Mix(o, C(18, 18, 19), 1 - Sm(0.0088 - s, 0.0088 + s, r)); o = Mix(o, C(74, 76, 78), 0.7 * (1 - Sm(0.0020, 0.0038, Sqrt(Pow(x - e + 0.0024, 2) + Pow(y - 1.0826, 2))))); }
        // what the lid of the glovebox uncovers: the dark inside of the box, a little light on its floor
        { double k = Inset(x, y, 0.208, 0.460, 1.115, 1.239, 0.010); o = Mix(o, Mix(C(9, 10, 12), C(34, 37, 41), Sm(1.160, 1.118, y) * (0.6 + 0.4 * brk)), Sm(0, 0.003, k)); }
        return Mix(o, o * 0.60, 0.5 * Sm(1.066, 1.044, y));
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(216, 212, 196), red = C(186, 48, 32), coal = C(15, 17, 20);
    /// <summary>Speed: from 0 to 120 between these angles. In the left dial: revs above, fuel and heat below; each needle turns this far to each side.</summary>
    static int DialTop => Unit.Of(200, 120); static int DialStep => Unit.Of(40, 20);
    public const double Sweep = 132, RevY = -0.004, RevArc = 0.0420, RevReach = 56, LowX = 0.0250, LowY = -0.0470, LowArc = 0.0245, LowReach = 44, GearY = -0.0350;
    static V3 Tick(V3 o, double u, double v, double reach, int parts, int big, double r0, double r1, double hw, double soft) { double rr = Sqrt(u * u + v * v), a = Atan2(u, v) * 180 / PI, n = Max(0, Min(parts, Round((a + reach) / (2 * reach) * parts))), at = (-reach + 2 * reach * n / parts) * PI / 180, d = Abs(u * Cos(at) - v * Sin(at)); bool b = (int)n % big == 0; double w = b ? hw : hw * 0.6; return u * Sin(at) + v * Cos(at) <= 0 ? o : Mix(o, ink, (1 - Sm(w - soft, w + soft, d)) * In(rr, b ? r0 : (r0 + r1) / 2, r1, soft)); }
    static V3 Dial(double x, double y, double soft) { double r = Sqrt(x * x + y * y), age = Nz.F(x * 20 + 3, y * 20, 3, 4); V3 o = Mix(C(33, 40, 49), C(20, 24, 30), Sm(0.2, 1.0, r / Gus.GaugeR)) * (0.88 + 0.24 * age); return Mix(o, C(8, 8, 9), Sm(0.0630, 0.0655, r)); }
    static V3 Many(double x, double y, double soft)
    {
        V3 o = Dial(x, y, soft); double v = y - RevY; o = Tick(o, x, v, RevReach, 16, 4, RevArc - 0.0070, RevArc, 0.0011, soft); { double rr = Sqrt(x * x + v * v), a = Atan2(x, v) * 180 / PI; o = Mix(o, red, In(rr, RevArc + 0.0010, RevArc + 0.0040, soft) * In(a, RevReach * 0.75, RevReach, 0.6)); }
        for (int i = 0; i <= 4; i++) { double b = (-RevReach + 2 * RevReach * i / 4) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - 0.0515 * Sin(b), v - 0.0515 * Cos(b) + 0.0043, 0.0086, 0.00105, soft)); } o = Mix(o, ink, Mid("RPM", x, v - 0.0130, 0.0058, 0.0008, soft));
        o = Mix(o, C(120, 118, 108), 0.7 * Line(y + 0.0135, 0.0004, soft) * In(x, -0.055, 0.055, soft)); foreach (int k in new[] { -1, 1 }) { double u = x - k * LowX, w = y - LowY; o = Tick(o, u, w, LowReach, 4, 2, LowArc - 0.0050, LowArc, 0.0009, soft); o = Mix(o, k < 0 ? red : ink, Mid(k < 0 ? "E" : "C", u + 0.0180, w - 0.0035, 0.0078, 0.0010, soft)); o = Mix(o, k < 0 ? ink : red, Mid(k < 0 ? "F" : "H", u - 0.0180, w - 0.0035, 0.0078, 0.0010, soft)); o = Mix(o, ink, Mid(k < 0 ? "FUEL" : "TEMP", u, w + 0.0085, 0.0044, 0.0007, soft)); o = Mix(o, C(54, 56, 60), 1 - Sm(0.0030 - soft, 0.0030 + soft, Sqrt(u * u + w * w))); if (k > 0) { double b = -LowReach * 0.80 * PI / 180, dn = Abs(u * Cos(b) - w * Sin(b)); if (u * Sin(b) + w * Cos(b) > 0) o = Mix(o, red, (1 - Sm(0.0009 - soft, 0.0009 + soft, dn)) * (Sqrt(u * u + w * w) < 0.0215 ? 1 : 0)); } }
        return o;
    }
    static V3 Speed(double x, double y, double soft)
    {
        V3 o = Dial(x, y, soft); o = Tick(o, x, y, Sweep, DialTop / DialStep * 4, 2, 0.0530, 0.0610, 0.0012, soft); for (int i = 0; i <= DialTop; i += DialStep) { double b = (-Sweep + 2 * Sweep * i / DialTop) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - (i > 90 ? 0.0425 : 0.0440) * Sin(b), y - 0.0440 * Cos(b) + 0.0043, 0.0086, 0.00105, soft)); }
        o = Mix(o, ink, Mid(Unit.Name, x, y - 0.0170, 0.0060, 0.0008, soft)); double w = Rect(x, y, -0.0170, 0.0170, GearY - 0.0140, GearY + 0.0140, soft); o = Mix(o, C(112, 112, 108), w); o = Mix(o, C(9, 9, 10), Rect(x, y, -0.0157, 0.0157, GearY - 0.0127, GearY + 0.0127, soft)); return o;
    }
    static V3 Clock(double x, double y, double soft)
    {
        double R = Gus.ClockR, r = Sqrt(x * x + y * y), an = Atan2(x, y) / (2 * PI) * 12, dd = Abs(an - Round(an)) * r * 2 * PI / 12; V3 o = Mix(C(33, 40, 49), C(20, 24, 30), Sm(0.2, 1.0, r / R)); bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0008; return Mix(o, ink, (1 - Sm(hw - soft, hw + soft, dd)) * In(r, q ? 0.0165 : 0.0190, 0.0225, soft));
    }
    static byte[] Gauges()
    {
        int w = Gus.DashW, h = Gus.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 14; o[i + 2] = 15; o[i + 3] = 255; } double q = 1 / Gus.DashDpm; const int S = 2;
        Action<double, int, Func<double, double, double, V3>> draw = (R, left, f) => { int pw = (int)Round(2 * R * Gus.DashDpm); Parallel.For(0, Min(h - 2, pw + 2), j => { for (int i = 0; i < Min(w - left - 2, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = -R + (i + (a % S + 0.5) / S) * q, y = R - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260 + left, y * 260, 3, 2) - 0.5) * 0.0008; c = c + f(x + wb, y - wb, 0.00032); } c = c * (1.0 / (S * S)); double n = Nz.F((left + i) * 0.05, (2 + j) * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(92, 94, 96), 0.12 * Sm(0.55, 0.78, n)); int k = ((2 + j) * w + left + 2 + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } }); };
        draw(Gus.GaugeR, 0, Many); draw(Gus.GaugeR, Gus.Face1, Speed); draw(Gus.ClockR, Gus.ClockLeft, Clock); return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 23); Easel.PngA(Path.Combine(folder, "gustav_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "gustav_lore_dash.png"), Gus.DashW, Gus.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "gustav_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}
