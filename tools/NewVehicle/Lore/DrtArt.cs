using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the compact hardtop of 1970: black that the sun has turned grey and chalky, a black vinyl roof, a black cabin with strips of wood,
/// silver slotted wheels. Everything small is drawn here: grille, lamps, reflectors, plate, dials, pleats. Metres of the model.
/// </summary>
static class DrtArt
{
    static readonly V3[] Chalk = Easel.R(42, 44, 49, 70, 73, 79, 98, 102, 108, 138, 142, 148), Black = Easel.R(12, 13, 15, 27, 29, 32, 47, 50, 54, 88, 92, 97), Wood = Easel.R(38, 24, 15, 74, 48, 30, 108, 74, 48, 150, 112, 80), Silver = Easel.R(48, 50, 53, 92, 95, 99, 132, 135, 139, 176, 179, 182);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        a("paint", new double[] { 14, 15, 18, 33, 35, 40, 54, 57, 63, 104, 108, 115 }); a("roof", new double[] { 13, 13, 14, 29, 29, 31, 47, 47, 50, 84, 85, 88 }); a("trunkface", new double[] { 14, 15, 18, 32, 34, 39, 52, 55, 61, 100, 104, 111 });
        a("trim", new double[] { 50, 53, 58, 97, 102, 108, 142, 147, 152, 188, 192, 195 }); a("seat", new double[] { 22, 22, 24, 50, 51, 55, 80, 82, 87, 128, 131, 137 }); a("vinyl", new double[] { 22, 22, 24, 48, 49, 53, 76, 78, 83, 122, 125, 131 });
        a("card", new double[] { 22, 22, 24, 49, 50, 54, 78, 80, 85, 125, 128, 134 }); a("dash", new double[] { 18, 19, 21, 42, 44, 48, 69, 72, 77, 114, 118, 124 }); a("cloth", new double[] { 38, 38, 41, 70, 71, 75, 99, 101, 106, 136, 139, 144 }); a("carpet", new double[] { 19, 18, 18, 39, 37, 37, 60, 58, 57, 90, 88, 86 });
        a("wheelrim", new double[] { 11, 11, 12, 25, 26, 28, 44, 46, 50, 82, 85, 90 }); a("spoke", new double[] { 48, 51, 55, 98, 102, 106, 148, 152, 155, 190, 193, 195 }); a("knob", new double[] { 12, 12, 13, 30, 31, 33, 52, 54, 57, 96, 99, 104 }); Easel.Ramps["wood"] = Wood;
        Easel.how["paint"] = new[] { 0.36, 0.24, 0.34, 0.60, 0.16, 0.16, 0.30, 0.65 }; Easel.how["roof"] = new[] { 0.40, 0.16, 0.30, 0.60, 0.10, 0.12, 0.2, 0.55 }; Easel.how["trunkface"] = new[] { 0.34, 0.14, 0.34, 0.70, 0.12, 0.05, 0.3, 0.5 };
        Easel.how["seat"] = new[] { 0.38, 0.22, 0.24, 0.85, 0.12, 0.09, 0.15, 0.35 }; Easel.how["vinyl"] = new[] { 0.36, 0.20, 0.28, 0.80, 0.10, 0.09, 0.15, 0.35 }; Easel.how["card"] = new[] { 0.38, 0.18, 0.28, 0.75, 0.10, 0.09, 0.1, 0.35 }; Easel.how["cloth"] = new[] { 0.40, 0.14, 0.28, 0.65, 0.0, 0.10, 0.1, 0.25 };
        Easel.how["wood"] = new[] { 0.46, 0.08, 0.40, 0.4, 0.1, 0.01, 0, 0.4 }; Easel.how["spoke"] = new[] { 0.50, 0.10, 0.34, 0.4, 0.1, 0.01, 0, 0.4 }; Easel.how["knob"] = new[] { 0.50, 0.20, 0.20, 0.4, 0.1, 0.01, 0, 0.2 };
        Easel.AxF = Drt.AxF; Easel.AxR = Drt.AxR; Easel.HubY = Drt.HubY;
        // light on the shoulder and over the fold along the side, dark below it; the lowest part catches the light of the ground
        Easel.Bands = p => { double u = p.y - Drt.Up(p.z), l = p.y - Drt.St; return u > 0 ? 0.12 : 0.13 * Exp(-Pow((l - 0.024) / 0.026, 2)) - 0.18 * Exp(-Pow((l + 0.034) / 0.040, 2)) + 0.08 * Exp(-Pow((p.y - 0.56) / 0.050, 2)) - 0.14 * Exp(-Pow((p.y - 0.42) / 0.060, 2)); };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    // ------------------------------------------------------------------ where the sun took the shine: x, z, half its width, half its length
    static readonly double[][] roofSpots = { new[] { 0.22, -0.55, 0.36, 0.26 }, new[] { -0.44, -0.12, 0.18, 0.20 } }, hoodSpots = { new[] { 0.28, 1.48, 0.28, 0.32 }, new[] { -0.44, 1.90, 0.20, 0.20 }, new[] { -0.40, 1.16, 0.18, 0.12 } }, lidSpots = { new[] { -0.26, -2.02, 0.30, 0.22 }, new[] { 0.42, -2.26, 0.18, 0.14 } };
    /// <summary>More than 0 inside a patch; its border is ragged.</summary>
    static double Spot(double[][] l, double x, double z) { double best = -9; foreach (var e in l) best = Max(best, 1 - Pow(Pow(Abs(x - e[0]) / e[2], 2.4) + Pow(Abs(z - e[1]) / e[3], 2.4), 1 / 2.4)); return best + 1.25 * (Nz.F(x * 5 + 2, z * 5, 3, 4) - 0.5) + 0.40 * (Nz.F(x * 24, z * 24 + 5, 8, 3) - 0.5); }
    /// <summary>More than 0 inside a rectangle with round corners: how far from its border.</summary>
    static double Inset(double x, double y, double x0, double x1, double y0, double y1, double r) { double dx = Max(x0 + r - x, x - x1 + r), dy = Max(y0 + r - y, y - y1 + r); return r - (dx > 0 && dy > 0 ? Sqrt(dx * dx + dy * dy) : Max(dx, dy)); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; string n = c.Name; bool inside = c.Of == "inside" || c.Of.StartsWith("door") || c.Of == "glove";
        switch (n)
        {
            case "roof": return Mix(o, Easel.Tone(Chalk, t - 0.04), 0.55 * Sm(-0.10, 0.16, Spot(roofSpots, p.x, p.z)));
            case "hood": return Mix(o, Easel.Tone(Chalk, t + 0.02), 0.80 * Sm(-0.10, 0.16, Spot(hoodSpots, p.x, p.z)));
            case "trunk": return Mix(o, Easel.Tone(Chalk, t + 0.02), 0.80 * Sm(-0.10, 0.16, Spot(lidSpots, p.x, p.z)));
            case "deckFixed": { double d = Drt.BackZ(Min(0.612, Abs(p.x))) - p.z; return d < 0.086 ? Easel.Tone(Easel.Ramps["roof"], t) : o; }
            case "kick": return Easel.Tone(Black, t);
            case "frameIn": case "pillarA": case "pillarA2": return Easel.Tone(Easel.Ramps["trim"], t - 0.16);
            case "pillarFoot": return Easel.Tone(Easel.Ramps["trim"], t);
            case "frontTop": case "frontLow": case "frontMid": case "lamps": return Easel.Tone(Silver, t);
            case "firewall": return Easel.Tone(Easel.Ramps["paint"], t - 0.12);
            case "hoodIn": case "hoodInF": case "trunkIn": case "trunkInB": return Easel.Tone(Easel.Ramps["paint"], t - 0.04);
            case "card": case "sidePanel": return p.y < 0.420 ? Easel.Tone(Easel.Ramps["carpet"], t + 0.05) : o;
            case "sideLow": return p.y < 0.420 ? Easel.Tone(Easel.Ramps["carpet"], t) : o;
            case "wall": return Easel.Tone(Easel.Ramps["carpet"], t);
            case "column": return Easel.Tone(Black, t + 0.10);
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(56, 34, 28), C(116, 70, 46), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.88 * k); }

    /// <summary>A small lamp on the side with its bright frame.</summary>
    static V3 Marker(V3 o, double z, double y, double z0, double z1, double y0, double y1, V3 lens, double s, double brk)
    {
        double k = Inset(z, y, z0, z1, y0, y1, 0.010); if (k < -0.02) return o; o = Mix(o, o * 0.35, 0.8 * Sm(-0.0060, -0.0015, k)); o = Mix(o, Tn("bumper", 1.0 + 0.4 * (brk - 0.5)), Sm(-0.0020 - s, -0.0020 + s, k)); o = Mix(o, C(20, 16, 14), Sm(0.0045, 0.0065, k));
        double t = z / 0.0125; t -= Floor(t); V3 l = lens * (0.72 + 0.36 * Sm(y0, y1, y)) * (1 - 0.22 * Line(t - 0.5, 0.12, 0.10)); l = Mix(l, C(196, 200, 203), 0.35 * Sm(0.60, 0.74, Nz.F(z * 26, y * 26 + 3, 5, 3))); return Mix(o, l, Sm(0.0065, 0.0065 + 2 * s, k));
    }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0060, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.84 + 0.5 * (brk - 0.5)); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- sides: one sharp fold runs from the lamps to the tail
            case "fenderF": case "door": case "quarter":
            {
                double up = Drt.Up(z), st = Drt.St; o = Mix(o, o * 0.60, 0.55 * In(y, up - 0.018, up - 0.002, 0.0060)); o = Mix(o, Tn("paint", 1.22), 0.55 * (0.35 + 0.65 * brk) * Line(y - up - 0.0040, 0.0044, s));
                o = Mix(o, o * 0.50, 0.60 * In(y, st - 0.026, st - 0.003, 0.0080)); o = Mix(o, Tn("paint", 1.28), 0.60 * (0.3 + 0.7 * brk) * Line(y - st - 0.0015, 0.0042, s));
                if (n == "fenderF") { o = Rust(p, o, 0.9 * Sm(0.44, 0.34, y) * Sm(1.24, 1.02, z)); o = Rust(p, o, 0.6 * Sm(0.50, 0.40, y) * Sm(1.80, 1.95, z)); o = Marker(o, z, y, 1.838, 2.026, 0.497, 0.562, C(226, 138, 44), s, brk); }
                if (n == "quarter") { double r = Sqrt((z - Drt.AxR) * (z - Drt.AxR) + (y - Drt.HubY) * (y - Drt.HubY)); o = Rust(p, o, Max(0.95 * Sm(0.50, 0.41, y) * Sm(-2.55, -2.30, z) * Sm(-1.75, -1.90, z), 0.80 * Sm(0.44, 0.34, y) * Sm(-1.06, -0.82, z))); if (y > 0.40) o = Rust(p, o, 0.70 * Sm(0.345, 0.285, r) * Sm(0.40, 0.30, Abs(z - Drt.AxR))); o = Marker(o, z, y, -2.488, -2.300, 0.605, 0.665, C(176, 34, 28), s, brk); }
                if (n == "door") { o = Rust(p, o, 0.75 * Sm(0.425, 0.380, y) * Sm(0.10, 0.45, z)); double hz = (z + 0.375) / 0.098, hy = (y - 0.862) / 0.020; o = Mix(o, o * 0.40, 0.75 * (1 - Sm(0.35, 1.0, hz * hz + hy * hy))); double r = Sqrt((z + 0.425) * (z + 0.425) + (y - 0.828) * (y - 0.828)); o = Mix(o, C(12, 12, 14), 1 - Sm(0.013, 0.017, r)); o = Mix(o, Tn("grey", 1.05), 1 - Sm(0.008, 0.011, r)); }
                break;
            }
            case "sill": o = Rust(p, o, 0.62 * Sm(0.342, 0.300, y) * Sm(0.30, 0.62, Nz.F(z * 2.2, 3, 7, 2))); break;
            case "fendTop": { double r = Sqrt((p.x - 0.800) * (p.x - 0.800) + (z - 1.060) * (z - 1.060)); o = Mix(o, C(16, 16, 18), 0.85 * (1 - Sm(0.014, 0.022, r))); break; }
            // ---------------------------------------------------------- hood, lid of the trunk, roof
            case "hood":
            {
                double w = 0.300 + 0.130 * Sm(0.95, 2.15, z), d = ax - w; o = Mix(o, o * 0.64, 0.55 * In(d, 0.002, 0.026, 0.007)); o = Mix(o, Tn("paint", 1.22), 0.55 * (0.3 + 0.7 * brk) * Line(d, 0.0038, s)); double v = Spot(hoodSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.25), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk);
                o = Rust(p, o, 0.50 * Sm(2.09, 2.18, z)); break;
            }
            case "roof":
            {
                // vinyl: grain, two seams along the car, a tear at one of them
                double gr = Nz.F(p.x * 130, p.y * 130, p.z * 130, 2); o = o * (0.88 + 0.24 * gr); foreach (double e in new[] { 0.420 }) { double d = ax - e * (1 - 0.10 * Sm(-0.60, -1.03, z)); o = Mix(o, o * 0.50, 0.75 * Line(d, 0.0030, 0.003)); o = Mix(o, Tn("roof", 1.25), 0.45 * (0.3 + 0.7 * brk) * Line(d - 0.0070, 0.0040, s)); }
                double tear = Sqrt(Pow((x - 0.44) / 0.050, 2) + Pow((z + 0.46) / 0.110, 2)) + 0.9 * (Nz.F(p.x * 18, 3, p.z * 18, 3) - 0.5); o = Mix(o, C(118, 112, 98) * (0.8 + 0.4 * gr), 0.85 * (1 - Sm(0.50, 0.58, tear))); o = Mix(o, C(10, 10, 11), 0.8 * Line(tear - 0.60, 0.06, 0.04)); break;
            }
            case "pillarR": { double gr = Nz.F(p.x * 130, p.y * 130, p.z * 130, 2); o = o * (0.88 + 0.24 * gr); double e = p.y - 0.981; o = Mix(o, o * 0.40, 0.75 * Line(e - 0.0100, 0.0030, 0.0025)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), 1 - Sm(0.0080 - s, 0.0080 + s, e)); break; }
            case "deckFixed": { double d = Drt.BackZ(Min(0.612, Abs(p.x))) - p.z + 0.6 * wob; o = Mix(o, Tn("trim", 1.0 + 0.4 * (brk - 0.5)), 1 - Sm(0.013 - s, 0.013 + s, d)); o = Mix(o, o * 0.45, 0.7 * Line(d - 0.0165, 0.0030, 0.003)); o = Mix(o, o * 0.45, 0.7 * Line(d - 0.0980, 0.0030, 0.003)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), Line(d - 0.0890, 0.0060, s)); break; }
            case "trunk": { double v = Spot(lidSpots, p.x, p.z); o = Mix(o, Tn("paint", 1.25), 0.35 * Line(v + 0.10, 0.030, 0.03) * brk); if (z < -2.42) { double r = Sqrt(x * x + (y - 0.834) * (y - 0.834)); o = Mix(o, C(10, 10, 12), 0.85 * (1 - Sm(0.0170, 0.0210, r))); o = Mix(o, bar, 1 - Sm(0.0140 - s, 0.0140 + s, r)); o = Mix(o, C(20, 20, 22), 0.8 * Line(r - 0.0080, 0.0014, s)); } else o = Mix(o, Tn("paint", 1.22), 0.50 * (0.3 + 0.7 * brk) * Line(p.z + 2.418 - 0.018 * Pow(ax / 0.6, 2.6), 0.0044, s)); break; }
            case "hoodIn": { double d = Min(Abs((z - 1.50) * 0.72 - x * 0.62), Abs((z - 1.50) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.50, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("paint", 0.80), 0.50 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("paint", 1.15), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            case "trunkIn": { double k = Min(Abs(near - 0.06), Abs(ax - 0.28)); o = Mix(o, o * 0.50, 0.7 * Line(k - 0.032, 0.009, 0.008)); o = Mix(o, Tn("paint", 0.80), 0.5 * (1 - Sm(0.010, 0.026, k))); break; }
            case "cowl": { double e = 0.899 - 0.130 * Pow(ax / 0.715, 2), t = ax / 0.0150, k = In(z, e - 0.062, e - 0.020, 0.003) * In(ax, 0.080, 0.560, 0.004); t -= Floor(t); o = Mix(o, o * 0.72, 0.6 * k); o = Mix(o, C(8, 8, 9), 0.92 * k * Line(t - 0.5, 0.26, 0.10)); break; }
            // ---------------------------------------------------------- front: one silver panel with two deep black windows
            case "frontTop": case "frontLow": case "frontMid":
            {
                double k = Inset(ax, y, Drt.GIn, Drt.GOut, Drt.GLow, Drt.GTop, 0.004); o = Mix(o, C(14, 14, 15), 0.90 * Line(k + 0.0105, 0.0034, s)); o = Mix(o, Tn("bumper", 1.15), 0.7 * (0.4 + 0.6 * brk) * Line(k + 0.0035, 0.0040, s)); if (n == "frontMid") { o = Mix(o, o * 0.55, 0.7 * Line(ax, 0.0050, 0.004)); }
                if (n == "frontLow") { double t = ax / 0.0125; t -= Floor(t); o = Mix(o, C(12, 12, 13), 0.85 * In(y, 0.5990, 0.6170, 0.002) * Line(t - 0.5, 0.24, 0.10)); } o = Rust(p, o, 0.45); break;
            }
            case "lamps":
            {
                double r = Sqrt((x - 0.708) * (x - 0.708) + (y - 0.704) * (y - 0.704)); o = Mix(o, C(13, 13, 14), 0.88 * (1 - Sm(0.104, 0.110, r))); o = Mix(o, Tn("bumper", 1.10), 0.7 * (0.4 + 0.6 * brk) * Line(r - 0.1125, 0.0040, s));
                double e = Sqrt(Pow((x - 0.708) / 1.0, 2) + Pow((y - 0.704) * 0.98, 2)); o = Mix(o, C(14, 14, 15), 0.90 * Line(e - 0.1310, 0.0040, s) * Sm(0.800, 0.812, x)); o = Mix(o, C(14, 14, 15), 0.60 * Sm(0.612, 0.606, y) * In(ax, 0.60, 0.82, 0.01)); o = Rust(p, o, 0.45); break;
            }
            case "grille":
            {
                double t = ax / 0.0088; t -= Floor(t); o = Mix(o, C(7, 7, 8), 0.80); o = Mix(o, Mix(C(34, 35, 38), C(66, 68, 72), 0.5 * brk + 0.5 * Sm(0.66, 0.75, y)), 0.85 * Line(t - 0.5, 0.17, 0.12)); o = Mix(o, C(7, 7, 8), 0.7 * Line(y - 0.700, 0.0030, 0.002)); double k = Inset(ax, y, 0.064, 0.576, 0.651, 0.747, 0.006); o = Mix(o, Tn("bumper", 0.95 + 0.4 * (brk - 0.5)), 0.92 * Line(k, 0.0042, s));
                k = Inset(ax, y, 0.452, 0.570, 0.668, 0.731, 0.004); o = Mix(o, C(9, 9, 10), 0.85 * Sm(-0.006, -0.002, k)); o = Mix(o, Tn("bumper", 1.0 + 0.3 * (brk - 0.5)), Sm(-s, s, k)); double u = ax / 0.0115; u -= Floor(u); V3 lens = Mix(C(120, 118, 110), C(196, 194, 184), 0.30 * brk + 0.70 * Sm(0.672, 0.728, y)) * (1 - 0.20 * Line(u - 0.5, 0.12, 0.10)); { double r = Sqrt((ax - 0.511) * (ax - 0.511) + (y - 0.700) * (y - 0.700)); lens = Mix(lens, C(206, 132, 66), 0.75 * (1 - Sm(0.010, 0.022, r))); } o = Mix(o, lens, Sm(0.0055, 0.0055 + 2 * s, k));
                o = Mix(o, o * 0.28, 0.75 * Sm(0.742, 0.758, y)); break;
            }
            case "headlamp":
            {
                double r = q.Len, sx = q.x / 0.083, sy = q.y / 0.083, t = q.x / 0.0185; V3 g = Mix(C(118, 120, 117), C(200, 200, 189), Sm(-0.9, 0.7, sy + 0.35 * sx)) * (0.94 + 0.10 * Nz.F(q.x * 60, 4, 2, 2)); t -= Floor(t); g = g * (1 - 0.13 * Line(t - 0.5, 0.10, 0.10)); g = Mix(g, C(214, 220, 224), 0.75 * Sm(0.56, 0.74, Nz.F(q.x * 24 + 8, q.y * 24, 5, 3) + 0.10 * sy));
                o = Mix(g, Tn("bumper", 0.80 + 0.35 * brk - 0.25 * Sm(0.088, 0.098, r)), Sm(0.0830 - s, 0.0830 + s, r)); o = Mix(o, C(18, 18, 20), 0.88 * Line(r - 0.0825, 0.0026, s)); break;
            }
            case "bumperF":
            {
                o = Mix(o, Tn("bumper", 1.05 + 0.3 * brk), 0.60 * In(y, 0.572, 0.606, 0.010)); o = Mix(o, o * 0.62, 0.50 * Sm(0.545, 0.500, y)); o = Mix(o, o * 0.55, 0.45 * Line(y - 0.5550, 0.0090, 0.008)); foreach (double bx in new[] { 0.330, 0.640 }) { double r = Sqrt((ax - bx) * (ax - bx) + (y - 0.560) * (y - 0.560)); o = Mix(o, o * 0.45, 0.7 * Line(r - 0.0095, 0.0018, s)); }
                double k = Inset(ax, y, -1, 0.190, 0.40, 0.545, 0.018); o = Mix(o, C(12, 12, 13), 0.93 * Sm(-s, s, k)); break;
            }
            // ---------------------------------------------------------- back: a bright panel over the whole width
            case "band": case "bandTop":
            {
                // the sky above, the dark road below: what chrome shows
                double v = Sm(0.752, 0.600, y); o = Mix(o, o * 0.50, 0.70 * In(v, 0.24, 0.62, 0.10) * (0.7 + 0.3 * brk)); o = Mix(o, Tn("bumper", 1.18), 0.55 * In(v, 0.02, 0.18, 0.04)); o = Mix(o, o * 0.45, 0.6 * Sm(0.625, 0.604, y)); o = Mix(o, Tn("bumper", 1.2), 0.55 * brk * Line(y - 0.7420, 0.0030, s));
                double k = Inset(ax, y, 0.424, 0.695, 0.621, 0.701, 0.012); o = Mix(o, o * 0.35, 0.8 * Sm(-0.0170, -0.0110, k)); o = Mix(o, Tn("bumper", 1.12 + 0.4 * (brk - 0.5)), Sm(-0.0110 - s, -0.0110 + s, k)); foreach (double bx in new[] { 0.250, 0.752 }) { double r = Sqrt((ax - bx) * (ax - bx) + (y - 0.668) * (y - 0.668)); o = Mix(o, C(16, 16, 17), 0.75 * Line(r - 0.0085, 0.0020, s)); } o = Rust(p, o, 0.45 * Sm(0.22, 0.36, ax)); break;
            }
            case "tail":
            {
                double t = ax / 0.0140, k = Inset(ax, y, 0.424, 0.695, 0.621, 0.701, 0.010); t -= Floor(t); V3 red = Tn("tail", 0.36 + 0.5 * (brk - 0.5) + 0.22 * Sm(0.625, 0.700, y)); red = Mix(red, red * 0.62, 0.55 * Line(t - 0.5, 0.12, 0.10)); V3 eye = Mix(C(118, 118, 113), C(192, 192, 184), 0.35 * brk + 0.65 * Sm(0.630, 0.692, y)) * (1 - 0.22 * Line(t - 0.5, 0.12, 0.10)); o = Mix(eye, red, Sm(0.4860 - s, 0.4860 + s, ax));
                o = Mix(o, C(200, 204, 207), 0.45 * Sm(0.62, 0.74, Nz.F(x * 26, y * 26 + 3, 5, 3))); foreach (double e in new[] { 0.486, 0.640 }) { o = Mix(o, C(20, 12, 12), 0.8 * Line(ax - e, 0.0055, 0.002)); o = Mix(o, Tn("bumper", 0.95), Line(ax - e, 0.0030, s)); } o = Mix(o, C(18, 12, 12), 0.88 * (1 - Sm(0.0030, 0.0060, k))); break;
            }
            case "bumperR": { o = Mix(o, Tn("bumper", 1.08 + 0.3 * brk), 0.60 * In(y, 0.572, 0.598, 0.006)); o = Mix(o, o * 0.62, 0.50 * Sm(0.555, 0.528, y)); foreach (double bx in new[] { 0.250, 0.752 }) { double r = Sqrt((ax - bx) * (ax - bx) + (y - 0.567) * (y - 0.567)); o = Mix(o, o * 0.45, 0.7 * Line(r - 0.0095, 0.0018, s)); } if (z < -2.60) { double k = Inset(ax, y, -1, 0.178, 0.40, 0.576, 0.012); o = Mix(o, C(14, 14, 15), 0.88 * Sm(-0.002, 0.002, k)); } break; }
            case "plateR.b": { double u = x / 0.305 + 0.5, v = (y - 0.416) / 0.152; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(30, 44, 66), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 17, 0.018)); o = Mix(o, C(44, 54, 72), 0.75 * Line(Min(Min(u, 1 - u) * 2.0, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * 2.0 - 0.74, 2) + Pow(v - 0.89, 2))))); break; }
            case "fuel": { double r = q.Len; o = Mix(o, C(9, 9, 10), 0.85 * Sm(Drt.FuelR - 0.0050, Drt.FuelR - 0.0025, r)); o = Mix(o, Tn("paint", 1.2), 0.5 * brk * Line(r - Drt.FuelR + 0.0075, 0.0026, s)); break; }
            case "mirrorIn.b": case "wheelIn": case "tread": case "spareTop": case "cap": return CadArt.Detail(c, i, o);
            case "mirrorB": { double r = q.Len; o = Mix(C(74, 86, 98), C(166, 178, 188), Sm(-0.05, 0.06, q.y + 0.4 * q.x + 0.02 * (brk - 0.5))); o = Mix(o, Tn("grey", 0.7), Sm(0.0500, 0.0525, r)); break; }
            // ---------------------------------------------------------- the wheel that came with the car: silver steel with five slots, a bright ring and a small cap
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 11, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.190)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.240) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.213, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.274, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.014, r - 0.190)));
                    double edge = Sm(0.278, 0.317, rr + 0.075 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.215, 0.272, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots)); break;
                }
                V3 silver = Tn("grey", 0.98 + 0.34 * m + 0.10 * sa); double h = (a / (2 * PI) + 0.25) * 5; h -= Floor(h); double tx = (h - 0.5) / 5 * 2 * PI * 0.122, ty = rr - 0.122, k = Inset(tx, ty, -0.0260, 0.0260, -0.0145, 0.0145, 0.0120);
                o = Mix(silver, silver * (0.70 + 0.5 * Sm(0.060, 0.098, rr)), 0.7 * In(rr, 0.055, 0.100, 0.008)); o = Mix(o, Tn("grey", 1.25), 0.55 * Line(rr - 0.0980, 0.0050, 0.004)); o = Mix(o, silver * 0.55, 0.75 * Sm(-0.0090, -0.0030, k)); o = Mix(o, Tn("grey", 1.22), 0.6 * Line(k + 0.0050, 0.0022, s) * (0.5 + 0.5 * brk)); o = Mix(o, C(9, 9, 10), Sm(-0.0015 - s, -0.0015 + s, k)); o = Mix(o, silver * 0.62, 0.7 * Sm(0.142, 0.151, rr));
                { double g = (a / (2 * PI) + 0.25) * 5 + 0.5; g -= Floor(g); double nx = r * Cos((g - 0.5) / 5 * 2 * PI) - 0.0735, ny = r * Sin((g - 0.5) / 5 * 2 * PI), nd = Sqrt(nx * nx + ny * ny); o = Mix(o, silver * 0.45, 0.8 * (1 - Sm(0.0085, 0.0120, nd))); o = Mix(o, Tn("bumper", 0.95), 1 - Sm(0.0075 - s, 0.0075 + s, nd)); o = Mix(o, C(12, 12, 13), 0.7 * (1 - Sm(0.0025, 0.0040, nd))); }
                double cap = 1 - Sm(0.0510 - s, 0.0510 + s, rr); o = Mix(o, o * 0.4, 0.7 * Line(rr - 0.0525, 0.0030, 0.003)); o = Mix(o, Tn("bumper", 0.88 + 0.34 * Exp(-Pow((rr - 0.043) / 0.005, 2)) - 0.42 * Exp(-Pow((rr - 0.034) / 0.0035, 2)) + 0.3 * m + 0.12 * sa), cap); o = Mix(o, C(22, 23, 26), 0.9 * (1 - Sm(0.0200 - s, 0.0200 + s, rr)));
                double rim = Sm(0.1530 - s, 0.1530 + s, rr); o = Mix(o, o * 0.35, 0.7 * Line(rr - 0.1515, 0.0035, 0.003)); o = Mix(o, Tn("bumper", 0.86 + 0.45 * Exp(-Pow((rr - 0.181) / 0.0055, 2)) - 0.40 * Exp(-Pow((rr - 0.170) / 0.0050, 2)) + 0.22 * Exp(-Pow((rr - 0.159) / 0.005, 2)) + 0.32 * m), rim); o = Mix(o, C(92, 60, 44), 0.60 * Sm(0.62, 0.74, Nz.F(q.x * 20 + 7, q.y * 20, 5, 4)));
                o = Mix(o, C(188, 197, 206), 0.82 * Sm(0.60, 0.70, u + 0.18 * (f - 0.5) + 0.06 * Sm(0.02, -0.16, q.y))); break;
            }
            // ---------------------------------------------------------- inside: benches in black vinyl, their middle in groups of narrow pleats
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"); if (back && c.N[i].z < -0.3) { o = Mix(o, o * 0.55, 0.7 * Line(p.y - 0.66, 0.006, 0.006)); if (front) o = Mix(o, o * 0.30, 0.85 * Line(p.x, 0.0045, 0.004)); break; }
                o = Mix(o, C(104, 100, 94), 0.28 * Sm(0.54, 0.72, Nz.F(p.x * 5 + 3, p.y * 5, p.z * 5, 4))); double w = front ? 0.585 : 0.480, k = back ? Inset(p.x, p.y, -w, w, front ? 0.480 : 0.470, front ? 0.835 : 0.835, 0.030) : front ? Inset(p.x, p.z, -w, w, -0.340, 0.130, 0.030) : Inset(p.x, p.z, -w, w, -1.250, -0.840, 0.030);
                if (k > 0) { double g = p.x / 0.195 + 0.5; g -= Floor(g); double e = (g - 0.5) * 0.195, t = e / 0.0165 + 0.5; t -= Floor(t); bool rib = Abs(e) < 0.0500; if (rib) { o = Mix(o, o * 0.42, 0.75 * (1 - Sm(0.0014, 0.0055, Abs(t - 0.5) * 0.0165))); o = Mix(o, Tn("seat", 1.28), 0.35 * brk * Line((t - 0.5) * 0.0165 - 0.0065, 0.0022, 0.002)); } else { o = Mix(o, Tn("seat", 0.95), 0.35); foreach (double b in back ? new[] { 0.60, 0.72 } : front ? new[] { -0.22, -0.10, 0.02 } : new[] { -1.12, -0.98 }) o = Mix(o, o * 0.50, 0.55 * Line((back ? p.y : p.z) - b, 0.0024, 0.004)); } o = Mix(o, o * 0.40, 0.7 * Line(Abs(e) - 0.0510, 0.0026, 0.003)); }
                o = Mix(o, o * 0.38, 0.80 * (1 - Sm(0.002, 0.008, Abs(k)))); o = Mix(o, Tn("seat", 1.32), 0.45 * (0.3 + 0.7 * brk) * Line(k + 0.0100, 0.0030, 0.002)); if (front && back) o = Mix(o, C(8, 8, 9), 0.90 * Line(p.x, 0.0050, 0.004)); break;
            }
            case "ceiling": foreach (double e in new[] { -0.06, -0.36, -0.66 }) { o = Mix(o, o * 0.50, 0.75 * (1 - Sm(0.002, 0.014, Abs(p.z - e)))); o = Mix(o, Tn("cloth", 1.2), 0.35 * Line(p.z - e - 0.017, 0.005, 0.004)); } o = Mix(o, C(66, 58, 48), 0.40 * Sm(0.60, 0.74, Nz.F(p.x * 3.2 + 8, p.z * 3.2, 5, 4))); break;
            case "floor":
            {
                o = o * (0.86 + 0.28 * Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)); double k = Rect(ax, z, 0.150, 0.620, 0.020, 0.330, 0.004), t = x / 0.030; t -= Floor(t); if (k > 0) { V3 m = Mix(C(22, 22, 23), C(50, 50, 52), 0.35 + 0.5 * brk) * (1 - 0.45 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(116, 118, 122), 0.50 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } break;
            }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "dashTop": { double k = Rect(ax, p.z, 0.060, 0.480, 0.690, 0.755, 0.003), t = x / 0.0125; t -= Floor(t); if (k > 0) o = Mix(o, Mix(o * 0.55, Tn("dash", 0.95), Line(t - 0.5, 0.22, 0.10)), 0.8 * k); o = Mix(o, C(84, 80, 70), 0.55 * (1 - Sm(0.0020, 0.0055, Abs(x - 0.30 - 0.05 * Sin(p.z * 22) - 0.02 * Sin(p.z * 61)))) * Sm(0.50, 0.55, p.z) * Sm(0.73, 0.68, p.z)); break; }
            case "glove": { double k = Min(Min(x - 0.215, 0.650 - x), Min(y - 0.874, 0.925 - y)); o = Mix(o, o * 0.62, 0.55 * Sm(0.45, 0.65, Nz.F(x * 7, y * 170, 3, 3))); o = Mix(o, Tn("trim", 1.0 + 0.4 * (brk - 0.5)), 1 - Sm(0.0035 - s, 0.0035 + s, k)); o = Mix(o, C(12, 10, 9), 0.7 * Line(k - 0.0050, 0.0012, 0.001)); break; }
            case "unit.b":
            {
                double k = Min(Min(x + 0.125, 0.275 - x), Min(y - 0.681, 0.743 - y)), t = (y - 0.690) / 0.0088; t -= Floor(t); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), Line(k - 0.0055, 0.0030, s)); double a = Max(Rect(x, y, -0.112, 0.022, 0.691, 0.733, s), Rect(x, y, 0.128, 0.262, 0.691, 0.733, s)); o = Mix(o, Mix(C(9, 9, 10), Tn("trim", 0.75), Line(t - 0.5, 0.20, 0.12)), a);
                foreach (double e in new[] { -0.045, 0.195 }) o = Mix(o, Tn("trim", 0.85), 0.9 * Line(x - e, 0.0022, s) * a); o = Mix(o, Easel.Tone(Wood, 0.55 + 0.3 * (brk - 0.5)), Rect(x, y, 0.034, 0.116, 0.693, 0.731, s)); foreach (double e in new[] { 0.056, 0.094 }) { double d = Sqrt((x - e) * (x - e) + (y - 0.712) * (y - 0.712)); o = Mix(o, C(13, 13, 14), 1 - Sm(0.0100, 0.0125, d)); o = Mix(o, Tn("trim", 1.1), 1 - Sm(0.0045 - s, 0.0045 + s, d)); } break;
            }
            case "card": case "sidePanel":
            {
                bool f = n == "card"; double z0 = f ? -0.420 : -0.900, z1 = f ? 0.530 : -0.520, k = Inset(z, y, z0, z1, 0.470, 0.835, 0.012); o = Mix(o, o * 0.40, 0.80 * Line(y - 0.8900, 0.0042, 0.004)); o = Mix(o, Tn("trim", 0.95 + 0.4 * (brk - 0.5)), Line(y - 0.8990, 0.0045, s) * 0.9);
                o = Mix(o, o * 0.40, 0.80 * Line(k, 0.0030, 0.003)); o = Mix(o, Tn("card", 1.28), 0.45 * (0.3 + 0.7 * brk) * Line(k - 0.0075, 0.0026, 0.002)); o = Mix(o, o * 0.40, 0.75 * Line(k - 0.0150, 0.0024, 0.002));
                if (k > 0.018) { if (y > 0.560) { double g = (z - z0) / 0.190; g -= Floor(g); double e = (g - 0.5) * 0.190, t = e / 0.0155 + 0.5; t -= Floor(t); if (Abs(e) < 0.031) o = Mix(o, o * 0.45, 0.7 * (1 - Sm(0.0012, 0.0050, Abs(t - 0.5) * 0.0155))); else foreach (double b in new[] { 0.640, 0.740 }) o = Mix(o, o * 0.50, 0.5 * Line(y - b, 0.0022, 0.003)); } else o = Mix(o, o * 0.40, 0.7 * Line(y - 0.5550, 0.0030, 0.003)); }
                o = Mix(o, o * 0.32, 0.8 * Line(y - 0.4320, 0.0038, 0.003)); o = Mix(o, Tn("trim", 0.85 + 0.3 * brk), Line(y - 0.4230, 0.0045, s) * 0.92); break;
            }
            case "ring": { double a = Drt.SteerAt.x - p.x; o = Mix(o, C(104, 104, 104), 0.30 * Sm(0.60, 0.68, Nz.F(p.x * 34, p.y * 34, p.z * 34, 3)) * Sm(0.02, 0.14, Abs(a))); break; }
            case "hub": { double r = q.Len; o = Tn("dash", 0.95 + 0.4 * (brk - 0.5)); o = Mix(o, Tn("bumper", 0.95 + 0.4 * (brk - 0.5)), In(r, 0.0400, 0.0480, s)); o = Mix(o, C(9, 9, 10), 0.8 * Line(r - 0.0385, 0.0020, s)); double t = q.y / 0.0085; t -= Floor(t); o = Mix(o, o * 0.55, 0.6 * Line(t - 0.5, 0.16, 0.10) * (1 - Sm(0.027, 0.030, r))); break; }
        }
        if (n.StartsWith("arm.")) { o = Mix(o, o * 0.45, 0.6 * Line(y - 0.650, 0.0030, 0.003)); }
        else if (n.StartsWith("brake.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); o = Mix(o, Tn("trim", 0.8), 0.8 * (1 - Sm(0.0035, 0.0055, near))); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.85 + p.z * 0.53) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }

    /// <summary>The dashboard: a long window with the dials in a silver frame, radio and clock beside it, below a strip of wood and one of brushed metal with the knobs.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        V3 bright = Tn("trim", 0.95 + 0.4 * (brk - 0.5)), black = C(12, 13, 15); if (y > 0.932) return o; if (Abs(x) > 0.700) return o;
        Action<double, double, double, double, V3, double> box = (x0, x1, y0, y1, col, rim) => { o = Mix(o, bright, 0.92 * Rect(x, y, x0 - rim, x1 + rim, y0 - rim, y1 + rim, s)); o = Mix(o, col, Rect(x, y, x0, x1, y0, y1, s)); };
        Action<double, double, double, V3> knob = (cx, cy, r, col) => { double d = Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); o = Mix(o, C(12, 12, 13), 0.85 * (1 - Sm(r, r + 0.005, d))); o = Mix(o, bright, 1 - Sm(r - 0.0015 - s, r - 0.0015 + s, d)); o = Mix(o, col, 1 - Sm(r * 0.62 - s, r * 0.62 + s, d)); };
        if (y > 0.8685)
        {
            box(Drt.WinX0, Drt.WinX1, Drt.WinY0, Drt.WinY1, black, 0.0040);
            box(-0.072, 0.130, 0.8760, 0.9240, black, 0.0030); if (x > -0.045 && x < 0.104) { o = Mix(o, C(108, 118, 110), Rect(x, y, -0.030, 0.090, 0.9000, 0.9170, s)); double t = (x + 0.030) / 0.0100; t -= Floor(t); o = Mix(o, C(24, 28, 27), 0.8 * Line(t - 0.5, 0.08, 0.06) * In(y, 0.9040, 0.9110, 0.001)); o = Mix(o, C(178, 60, 38), 0.95 * Line(x - 0.036, 0.0018, 0.001) * In(y, 0.9000, 0.9170, 0.001)); double u = (x + 0.030) / 0.024; u -= Floor(u); o = Mix(o, C(150, 151, 150), Rect(u, y, 0.12, 0.88, 0.8800, 0.8920, 0.001)); } knob(-0.055, 0.8995, 0.0130, C(30, 31, 33)); knob(0.113, 0.8995, 0.0130, C(30, 31, 33));
            box(Drt.ClockX - 0.0245, Drt.ClockX + 0.0245, 0.8750, 0.9250, black, 0.0030); return o;
        }
        if (y > 0.829) { o = Mix(o, bright, 0.90 * In(y, 0.8405, 0.8450, s)); return o; }
        if (y > 0.757)
        {
            double grain = Nz.F(x * 6, y * 190, 3, 3); V3 wood = Easel.Tone(Wood, 0.42 + 0.45 * (grain - 0.5) + 0.20 * (brk - 0.5)); o = Mix(o, wood, In(y, 0.7985, 0.8240, s)); V3 metal = Easel.Tone(Silver, 0.52 + 0.30 * (Nz.F(x * 5, y * 400, 6, 2) - 0.5) + 0.2 * (brk - 0.5)); o = Mix(o, metal, In(y, 0.7620, 0.7950, s)); o = Mix(o, bright, Line(y - 0.7968, 0.0022, s));
            foreach (double kx in new[] { -0.610, -0.550, -0.490 }) knob(kx, 0.7785, 0.0115, C(18, 18, 20)); { double d = Sqrt((x + 0.215) * (x + 0.215) + (y - 0.7785) * (y - 0.7785)); o = Mix(o, C(12, 12, 13), 0.85 * (1 - Sm(0.0145, 0.0180, d))); o = Mix(o, bright, 1 - Sm(0.0130 - s, 0.0130 + s, d)); o = Mix(o, C(14, 14, 15), Rect(x, y, -0.2165, -0.2135, 0.7725, 0.7845, s)); }
            box(-0.040, 0.150, 0.7690, 0.7885, black, 0.0020); foreach (double e in new[] { 0.7740, 0.7830 }) { o = Mix(o, C(120, 122, 124), 0.8 * Line(y - e, 0.0010, s) * In(x, -0.030, 0.140, s)); double k = e > 0.78 ? 0.030 : 0.095; o = Mix(o, bright, Rect(x, y, k - 0.0045, k + 0.0045, e - 0.0045, e + 0.0045, s)); } box(0.300, 0.420, 0.7680, 0.7890, C(20, 20, 22), 0.0020); return o;
        }
        return Mix(o, C(10, 10, 12), 0.45);
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(206, 203, 190), dim = C(124, 122, 114), red = C(188, 62, 42);
    /// <summary>Speed: from 0 to 120 between these places; fuel and revs are small dials whose needles turn around a place at their lower edge. The gear is shown by the mod in the empty box.</summary>
    static int DialTop => Unit.Of(200, 120); static int DialStep => Unit.Of(40, 20);
    public const double SpeedA = -0.5300, SpeedB = -0.3500, GearX = -0.3030, GearY = 0.9000, FuelX = -0.6040, RevX = -0.2370, PivY = 0.8820, Reach = 50, Arc = 0.0330;
    static V3 Window(double x, double y, double soft)
    {
        V3 o = Mix(C(12, 13, 15), C(26, 28, 32), Sm(0.873, 0.927, y) * (0.72 + 0.50 * (Nz.F(x * 40, y * 40, 4, 2) - 0.5)));
        foreach (double e in new[] { -0.5600, -0.3300, -0.2760, -0.1980 }) o = Mix(o, dim * 0.8, 1 - Sm(0.0007 - soft, 0.0007 + soft, Abs(x - e)));
        if (x > SpeedA - 0.012 && x < SpeedB + 0.0200)
        {
            const double line = 0.8965; double k = (x - SpeedA) / (SpeedB - SpeedA) * DialTop / DialStep * 4, r = Max(0, Min(DialTop / DialStep * 4, Round(k))), d = Abs(x - SpeedA - (SpeedB - SpeedA) * r / (DialTop / DialStep * 4)); int g = (int)r; bool ten = g % 2 == 0, big = g % 4 == 0; double hw = big ? 0.0012 : ten ? 0.0010 : 0.0006, low = big ? 0.8865 : ten ? 0.8885 : 0.8915;
            if (y < line && y > low) o = Mix(o, ten ? ink : dim, 1 - Sm(hw - soft, hw + soft, d)); if (x > SpeedA - 0.0012 && x < SpeedB + 0.0012) o = Mix(o, ink * 0.92, 1 - Sm(0.0008 - soft, 0.0008 + soft, Abs(y - line)));
            for (int i = 0; i <= DialTop; i += DialStep) o = Mix(o, ink, Mid(i.ToString(), x - SpeedA - (SpeedB - SpeedA) * i / DialTop, y - 0.9032, 0.0105, 0.0013, soft));
            double b = Rect(x, y, -0.4660, -0.4140, 0.8748, 0.8848, soft); o = Mix(o, C(8, 8, 9), b); { string n = "48750"; for (int i = 0; i < 5; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.4602 - 0.0101 * i, y - 0.8764, 0.0066, 0.0009, soft)); } return Mix(o, dim, Mid(Unit.Name, x + 0.3760, y - 0.8770, 0.0050, 0.0007, soft));
        }
        { double b = Rect(x, y, GearX - 0.0220, GearX + 0.0220, GearY - 0.0145, GearY + 0.0145, soft); o = Mix(o, dim, b); o = Mix(o, C(8, 8, 9), Rect(x, y, GearX - 0.0206, GearX + 0.0206, GearY - 0.0131, GearY + 0.0131, soft)); }
        foreach (double lx in new[] { -0.1640, -0.1320 }) { double b = Rect(x, y, lx - 0.0105, lx + 0.0105, 0.8945, 0.9055, soft); o = Mix(o, dim * 0.8, b); o = Mix(o, lx < -0.15 ? C(58, 14, 10) : C(60, 40, 10), Rect(x, y, lx - 0.0093, lx + 0.0093, 0.8957, 0.9043, soft)); }      // two warning lamps, off
        foreach (double cx in new[] { FuelX, RevX })
        {
            bool rev = cx == RevX; double px = x - cx, py = y - PivY; if (Abs(px) > 0.058) continue; double rr = Sqrt(px * px + py * py), a = Atan2(px, py) * 180 / PI; int parts = rev ? 6 : 4; double k = Max(0, Min(parts, Round((a + Reach) / (2 * Reach) * parts))), at = (-Reach + 2 * Reach * k / parts) * PI / 180, d = Abs(px * Cos(at) - py * Sin(at)); bool main = (int)k % 2 == 0;
            if (py > 0) o = Mix(o, main ? ink : dim, (1 - Sm((main ? 0.0012 : 0.0008) - soft, (main ? 0.0012 : 0.0008) + soft, d)) * In(rr, main ? 0.0270 : 0.0290, Arc, soft)); if (Abs(a) < Reach + 1) o = Mix(o, rev && a > Reach * 0.62 || !rev && a < -Reach * 0.70 ? red : ink * 0.9, 1 - Sm(0.0009 - soft, 0.0009 + soft, Abs(rr - Arc)));
            if (rev) for (int i = 0; i <= 6; i += 2) { double b = (-Reach + 2 * Reach * i / 6) * PI / 180; o = Mix(o, i == 6 ? red : ink, Mid(i.ToString(), px - 0.0390 * Sin(b), py - 0.0375 * Cos(b) + 0.0020, 0.0068, 0.0010, soft)); }
            else { o = Mix(o, red, Mid("E", px + 0.0335, y - 0.8950, 0.0085, 0.0012, soft)); o = Mix(o, ink, Mid("F", px - 0.0335, y - 0.8950, 0.0085, 0.0012, soft)); }
            o = Mix(o, C(6, 6, 7), 1 - Sm(0.0050 - soft, 0.0050 + soft, rr));
        }
        return o;
    }
    static V3 Clock(double x, double y, double soft)
    {
        double size = Drt.ClockR, r = Sqrt(x * x + y * y), e = r / size; V3 o = Mix(C(20, 22, 26), C(11, 12, 14), Sm(0.2, 1.0, e)); o = Mix(o, C(118, 121, 125), 0.85 * Line((e - 0.955) * size, 0.0011, soft)); double an = Atan2(x, y) / (2 * PI) * 12, dd = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0008; return Mix(o, ink, (1 - Sm(hw - soft, hw + soft, dd)) * In(r, q ? 0.0130 : 0.0150, 0.0180, soft));
    }
    static byte[] Gauges()
    {
        int w = Drt.DashW, h = Drt.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 14; o[i + 2] = 16; o[i + 3] = 255; } double q = 1 / Drt.DashDpm; const int S = 2;
        Action<double, double, double, double, int, int, Func<double, double, double, V3>> draw = (x0, x1, y0, y1, left, top, f) => { int pw = (int)Round((x1 - x0) * Drt.DashDpm), ph = (int)Round((y1 - y0) * Drt.DashDpm); Parallel.For(0, Min(h - top, ph + 2), j => { for (int i = 0; i < Min(w - left, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0010; c = c + f(x + wb, y - wb, 0.00032); } c = c * (1.0 / (S * S)); double n = Nz.F((left + i) * 0.05, (top + j) * 0.09, 6, 4), wear = 0.80 + 0.34 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.15 * Sm(0.55, 0.78, n)); int k = ((top + j) * w + left + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } }); };
        draw(Drt.WinX0, Drt.WinX1, Drt.WinY0, Drt.WinY1, 0, 0, Window); double r = Drt.ClockR; draw(-r, r, -r, r, 2, Drt.RoundTop, Clock); return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 21); Easel.PngA(Path.Combine(folder, "drt_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "drt_lore_dash.png"), Drt.DashW, Drt.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "drt_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}