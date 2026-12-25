using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the snowmobile: a hood that was white and has turned grey, a yellow and grey flash on its sides, black plastic and black tubes gone
/// pale with the years, a wooden crate, snow packed on skis, boards and track. Openings, louvres, lamps, seams and dials are drawn. Metres of the model.
/// </summary>
static class SledArt
{
    static readonly V3[] Yellow = Easel.R(84, 58, 16, 150, 106, 32, 188, 142, 56, 206, 172, 98), Grey = Easel.R(44, 46, 50, 84, 87, 92, 118, 121, 126, 150, 153, 157), Ink = Easel.R(12, 12, 14, 24, 25, 28, 42, 44, 48, 74, 77, 82);

    static void Colours()
    {
        Action<string, double[], double[]> a = (n, v, h) => { Easel.Ramps[n] = Easel.R(v); if (h != null) Easel.how[n] = h; };
        a("paint", new double[] { 82, 84, 86, 140, 141, 139, 176, 176, 171, 206, 206, 200 }, new[] { 0.42, 0.18, 0.42, 0.70, 0.14, 0.09, 0.25, 0.60 });
        a("hoodin", new double[] { 52, 49, 43, 98, 93, 82, 132, 126, 112, 162, 156, 140 }, new[] { 0.34, 0.16, 0.42, 0.60, 0, 0.09, 0.2, 0.5 });
        a("under", new double[] { 14, 14, 16, 30, 31, 34, 50, 52, 56, 90, 93, 98 }, new[] { 0.30, 0.18, 0.46, 0.60, 0.10, 0.06, 0.15, 0.55 }); a("dark", new double[] { 13, 13, 15, 28, 29, 32, 49, 51, 55, 92, 95, 100 }, new[] { 0.30, 0.16, 0.42, 0.65, 0.14, 0.03, 0.10, 0.60 });
        a("vinyl", new double[] { 20, 20, 22, 42, 43, 46, 68, 69, 72, 106, 108, 111 }, new[] { 0.34, 0.18, 0.46, 0.65, 0.14, 0.06, 0.15, 0.45 }); a("seat", new double[] { 13, 13, 14, 29, 29, 31, 51, 52, 55, 96, 98, 102 }, new[] { 0.30, 0.22, 0.40, 0.70, 0.18, 0.07, 0.15, 0.45 });
        a("dash", new double[] { 14, 14, 16, 30, 31, 34, 50, 52, 56, 90, 93, 98 }, new[] { 0.34, 0.14, 0.34, 0.60, 0.10, 0.02, 0.15, 0.70 }); a("strip", new double[] { 84, 58, 16, 148, 104, 32, 190, 144, 58, 210, 178, 104 }, new[] { 0.40, 0.12, 0.44, 0.55, 0.10, 0.01, 0, 0.45 });
        a("wood", new double[] { 40, 33, 27, 82, 68, 55, 120, 102, 82, 152, 136, 114 }, new[] { 0.42, 0.10, 0.62, 0.65, 0.08, 0.02, 0.10, 0.60 }); a("bay", new double[] { 14, 14, 16, 30, 31, 34, 48, 50, 54, 82, 85, 90 }, new[] { 0.32, 0.16, 0.46, 0.75, 0.10, 0.06, 0.15, 0.50 });
        Easel.Plastic = true; Easel.AxF = 99; Easel.AxR = -99; Easel.HubY = 0;      // nothing throws mud on it: only slush from below
        Easel.Bands = p => { double d = p.y - CreaseY(p.z); return 0.10 * Exp(-Pow((d - 0.016) / 0.018, 2)) - 0.12 * Exp(-Pow((d + 0.018) / 0.024, 2)) + 0.05 * Exp(-Pow((d + 0.120) / 0.05, 2)); };
        Easel.Base = Base; Easel.Detail = Detail;
    }
    static readonly Func<double, double> CreaseY = Cad.L(1.078, 0.456, 1.050, 0.458, 0.970, 0.482, 0.845, 0.534, 0.680, 0.586, 0.440, 0.622, 0.220, 0.636, 0.118, 0.632);

    /// <summary>Snow that has been trodden or packed on: many = how much of the place it takes.</summary>
    static V3 Snow(V3 p, V3 o, double many, double size = 1)
    {
        double f = 0.62 * Nz.F(p.x * 11 / size + 3, p.y * 11 / size, p.z * 7 / size, 4) + 0.38 * Nz.F(p.x * 46 / size, p.y * 46 / size + 7, p.z * 34 / size, 3), k = Sm(0.70 - 0.42 * many, 0.78 - 0.40 * many, f); return k <= 0 ? o : Mix(o, Mix(C(134, 146, 162), C(196, 205, 216), Nz.F(p.x * 21, p.y * 21 + 5, p.z * 21, 3) * 1.25), 0.92 * k);
    }
    static V3 Rust(V3 p, V3 o, double many) { double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 11 + 4, p.y * 18, p.z * 12, 4)); return k <= 0 ? o : Mix(o, Mix(C(50, 33, 28), C(104, 64, 43), Nz.F(p.x * 60, p.y * 60, p.z * 60, 2)), 0.80 * k); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i], n = c.N[i]; string s = c.Name;
        if (s == "blade") return Snow(p, o, 0.72 * Sm(0.60, 0.20, Abs(p.z) / 0.55), 0.8);
        if (s == "belt") return Snow(p, o, 0.62, 0.7); if (s.StartsWith("lug")) return Snow(p, o, 0.34, 0.6);
        if (s == "board") return Snow(p, o, 0.66, 0.9); if (s == "tunnelT") return Snow(p, o, 0.60, 0.8); if (s == "toe") return Snow(p, o, 0.60 * Sm(0.34, 0.17, p.y), 0.8);
        if (s == "spring" || s.StartsWith("saddle") || s.StartsWith("shoe")) return Snow(p, o, 0.32, 0.6);
        return o;
    }

    static double Ragged(V3 p, double k) { return (Nz.F(p.z * 30 + 4, p.y * 30, p.x * 8, 3) - 0.5) * k; }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 31, p.y * 31, p.z * 31 + 9, 2) - 0.5) * 0.0040, x = p.x + wob, y = p.y + wob, z = p.z - wob, ax = Abs(x); V3 slot = C(13, 13, 15), lip = Tn("paint", 1.25);
        switch (c.Name)
        {
            // ---------------------------------------------------------- hood
            case "side":
            {
                double cy = CreaseY(p.z); if (p.y < cy - 0.004)
                {
                    // a thin dark line and the flash behind it: black, yellow, grey
                    double worn = Sm(0.28, 0.46, Nz.F(p.z * 17, p.y * 40, 5, 3)), ln = cy - 0.082; if (z > 0.535 && z < 0.985) o = Mix(o, Easel.Tone(Ink, 0.7), 0.85 * worn * Line(y - ln - 0.010, 0.0022, s));
                    double e = Ragged(p, 0.020), sl = (y - 0.500) * 0.55; double k = In(y, 0.524, 0.572, s) * In(z - sl * 1.6, 0.150, 0.300 + (y - 0.524) * 3.4 + e, s) * (1 - Line(y - 0.5385, 0.0016, s)) * (1 - Line(y - 0.5555, 0.0016, s)); o = Mix(o, Easel.Tone(Ink, 0.55), 0.92 * k * Sm(0.22, 0.34, Nz.F(p.z * 24, p.y * 70, 2, 3)));
                    double b = In(y, 0.458, 0.508, s); o = Mix(o, Easel.Tone(Yellow, 0.75), 0.95 * worn * b * In(z - sl, 0.315, 0.405, s)); o = Mix(o, Easel.Tone(Grey, 0.80), 0.90 * worn * b * In(z - sl, 0.120, 0.304, s) * (1 - 0.8 * Line(y - 0.483, 0.0012, s)));
                }
                // latch of black rubber where it meets the pan
                { double k = Rect(z, y, 0.545, 0.580, 0.386, 0.436, s); o = Mix(o, Easel.Tone(Ink, 0.4 + 0.5 * In(z, 0.553, 0.572, s)), k); o = Mix(o, Tn("trim", 0.5), 0.8 * Rect(z, y, 0.551, 0.574, 0.424, 0.431, s)); } return o;
            }
            case "deck":
            {
                // openings of the nose, with a pale lip under each
                Action<double, double, double, double> hole = (x0, x1, z0, z1) => { double k = Rect(ax, z, x0, x1, z0, z1, s), l = Rect(ax, z, x0 - 0.003, x1 + 0.003, z0 - 0.005, z1 + 0.007, s); o = Mix(o, Tn("paint", 0.25), 0.55 * l); o = Mix(o, lip, 0.8 * Rect(ax, z, x0, x1, z1, z1 + 0.005, s)); o = Mix(o, slot, k); };
                hole(-0.02, 0.112, 0.912, 0.934); hole(-0.02, 0.112, 0.956, 0.978); hole(0.152, 0.226, 0.856, 0.888); hole(0.152, 0.212, 0.910, 0.938);
                double rib = Line(ax - 0.131, 0.0030, s) * In(z, 0.800, 1.000, 0.012); o = Mix(o, lip, 0.55 * rib); o = Mix(o, Tn("paint", 0.10), 0.45 * Line(ax - 0.1375, 0.0026, s) * In(z, 0.800, 1.000, 0.012)); return o;
            }
            case "podF":
            {
                double y0 = Low0, t = (p.y - y0) / (0.788 - y0), w = Sled.LampX, a = ax; double k = In(t, Sled.LampT0, Sled.LampT1, s * 6) * (1 - Sm(w - s, w + s, a)), f = In(t, Sled.LampT0 - 0.075, Sled.LampT1 + 0.065, s * 6) * (1 - Sm(w + 0.010 - s, w + 0.010 + s, a)); o = Mix(o, Easel.Tone(Ink, 0.45), f);
                if (k > 0) { double rib = 0.5 + 0.5 * Cos(x * 2 * PI / 0.0135), mid = Exp(-Pow((t - 0.63) / 0.16, 2) - Pow(x / 0.050, 2)); V3 g = Mix(C(120, 122, 118), C(196, 196, 184), 0.30 + 0.30 * rib + 0.40 * mid); g = Mix(g, C(92, 94, 92), 0.45 * Sm(0.45, 0.70, Nz.F(p.x * 26, p.y * 26, 3, 3))); o = Mix(o, g, k); } return o;
            }
            case "humpT":
            {
                double u = z - 0.10 * (ax - 0.14); if (ax > 0.070 && ax < 0.212) { double n = (u - 0.440) / 0.0245, r = Floor(n), v = n - r; if (r >= 0 && r < 6) { double k = In(v, 0.22, 0.66, s / 0.0245) * In(ax, 0.078, 0.204, s); o = Mix(o, slot, 0.95 * k); o = Mix(o, lip, 0.6 * In(v, 0.68, 0.84, s / 0.0245) * In(ax, 0.078, 0.204, s)); } }
                { double k = Rect(x, z, -0.052, 0.052, 0.318, 0.352, s); o = Mix(o, Mix(Easel.Tone(Grey, 0.35), Easel.Tone(Grey, 0.9), 0.7 * Sm(0.3, 0.7, Sin(z * 900) * 0.5 + 0.5)), 0.8 * k * Sm(0.25, 0.5, Nz.F(p.x * 60, 2, p.z * 60, 3))); } return o;
            }
            // ---------------------------------------------------------- pan, tunnel, boards
            case "pan":
                { double k = Rect(z, y, 0.225, 0.310, 0.288, 0.318, s); o = Mix(o, Easel.Tone(Ink, 0.3), Rect(z, y, 0.220, 0.315, 0.283, 0.323, s)); o = Mix(o, Mix(C(128, 62, 20), C(186, 104, 44), 0.5 + 0.5 * Sin(z * 1400) * Sin(y * 1400)), k); }
                { double v = (z - 0.660) / 0.030, r = Floor(v); if (r >= 0 && r < 5) o = Mix(o, slot, 0.85 * In(v - r, 0.25, 0.65, s / 0.03) * In(y, 0.285, 0.345, s)); }
                { double k = Sm(0.60, 0.68, Nz.F(p.z * 7, p.y * 90, p.x * 5, 3)) * Sm(0.45, 0.60, Nz.F(p.z * 3 + 5, p.y * 6, 2, 2)); o = Mix(o, Tn("under", 1.3), 0.45 * k); } return o;
            case "tunnel":
                o = Rust(p, o, 0.32); { double k = Rect(z, y, -0.175, -0.095, 0.318, 0.338, s); o = Mix(o, C(168, 172, 174), 0.9 * k); k = Rect(z, y, -1.195, -1.110, 0.312, 0.340, s); o = Mix(o, Mix(C(112, 22, 20), C(168, 52, 42), 0.5 + 0.5 * Sin(z * 1400) * Sin(y * 1400)), k); }
                { double v = (z + 1.05) / 0.17, r = v - Floor(v) - 0.5, d = Sqrt(r * r * 0.0289 + Pow(y - 0.352, 2)); o = Mix(o, Tn("dark", 1.2), 0.8 * (1 - Sm(0.0045 - s, 0.0045 + s, d))); } return o;
            case "board": case "toe":
                { double u = (x - 0.200) / 0.034, v = (c.Name == "toe" ? p.y : z) / 0.040, ru = u - Floor(u) - 0.5, rv = v - Floor(v) - 0.5, d = Sqrt(ru * ru * 0.034 * 0.034 + rv * rv * 0.0016); double snowy = Sm(0.30, 0.55, o.x); o = Mix(o, C(10, 10, 12), 0.85 * (1 - 0.8 * snowy) * (1 - Sm(0.0078 - s, 0.0078 + s, d))); } return o;
            case "knee": { double k = Sm(0.50, 0.70, Nz.F(p.x * 8, p.y * 8, 4, 3)); return Mix(o, Tn("dark", 1.0), 0.35 * k); }
            case "hoopLow": case "hoopHigh": case "post": case "loop": case "bumper": case "edge": case "spring": return Rust(p, o, 0.42);
            case "tailLamp": { double k = Line(p.y - 0.442, 0.0016, s); o = Mix(o, C(60, 12, 12), 0.6 * k); return Mix(o, C(150, 40, 34), 0.5 * Line(ax - 0.06, 0.028, 0.004)); }
            case "bayB": o = Rust(p, o, 0.18); { double v = p.x / 0.052, w = p.y / 0.052, rv = v - Floor(v) - 0.5, rw = w - Floor(w) - 0.5, d = Sqrt(rv * rv + rw * rw) * 0.052; if (p.y > 0.20 && p.y < 0.33 && p.x > -0.24 && p.x < -0.08) o = Mix(o, slot, 0.8 * (1 - Sm(0.012 - s, 0.012 + s, d))); } return o;
            case "bayF": return Rust(p, o, 0.26);
            // ---------------------------------------------------------- crate
            case "crateB": case "crateF": case "crateS": case "holeB": case "holeF": case "holeS":
                { double v = (p.y - 0.388) / 0.0657, r = Floor(v), g = Min(v - r, 1 - v + r) * 0.0657; bool rim = r < 0.5 && v < 0.05 || v > 2.95; double k = 0.93 + 0.14 * Hash((int)r, c.Name.Length + (int)(p.z * 3)); o = o * k; if (!rim) o = Mix(o, C(17, 14, 12), 0.92 * (1 - Sm(0.0016, 0.0042, g))); if (c.Name.StartsWith("hole")) o = o * 0.72; return Knots(p.x + p.z, p.y, o, s); }
            case "holeD": return o * 0.62;
            case "tank":
                o = Mix(o, Tn("vinyl", 1.25), 0.42 * Sm(0.44, 0.66, Nz.F(p.x * 6, p.y * 5, p.z * 5 + 3, 3)) * Sm(0.50, 0.62, p.y)); { double k = Rect(x, z, -0.04, 0.040, -0.245, -0.205, s); o = Mix(o, Mix(C(150, 140, 96), C(70, 66, 52), Sm(0.2, 0.6, Sin(z * 800) * 0.5 + 0.5)), 0.75 * k * Sm(0.30, 0.5, Nz.F(p.x * 60, 3, p.z * 60, 3))); } return o;
            case "seat":
            {
                // seams, and a strip of tape over a tear
                double w = SeamX(p), a = Line(w, 0.0022, s), b = Line(z + 0.560, 0.0022, s) + Line(z + 0.815, 0.0022, s); if (p.y > 0.47) o = Mix(o, o * 0.30, 0.85 * Min(1, a + b)); o = Mix(o, Tn("seat", 1.25), 0.45 * Min(1, Line(w - 0.0048, 0.0016, s) + (p.y > 0.50 ? Line(z + 0.5545, 0.0014, s) + Line(z + 0.8095, 0.0014, s) : 0)));
                double u = p.x * 0.985 + (z + 0.905) * 0.17, v = (z + 0.905) * 0.985 - p.x * 0.17 + 0.0; double k = (1 - Sm(0.078 - s, 0.078 + s, u + Ragged(p, 0.006))) * In(v, -0.026, 0.026, s); o = Mix(o, Mix(C(96, 100, 104), C(146, 150, 154), 0.35 + 0.6 * Nz.F(p.x * 9, p.z * 70, 3, 3)), 0.92 * k); return o;
            }
            case "cap": { double r = q.Len, an = Atan2(q.y, q.x) / (2 * PI) * 16, k = Abs(an - Round(an)); return r > 0.036 ? Mix(o, o * 0.4, 0.8 * Sm(0.18, 0.10, k)) : o; }
            case "grip": { double v = q.x / 0.0085, k = Abs(v - Round(v)); return Mix(o, o * 0.45, 0.75 * Sm(0.26, 0.14, k)); }
            case "dashFace":
                for (int k = 0; k < 3; k++) { double r = Sqrt(Pow(p.x - Sled.DialX[k], 2) + Pow(V3.Dot(p - Sled.FaceAt, Sled.FaceUp), 2)) - Sled.DialR[k]; o = Mix(o, Tn("trim", 0.45), 0.85 * In(r, -0.0005, 0.0030, s)); o = Mix(o, o * 0.4, 0.6 * In(r, 0.0030, 0.0050, s)); } return o;
            case "wheel":
                { double r = q.Len; if (r > 0.0625 && r < 0.0675) return Mix(o, o * 0.35, 0.8); if (r < 0.061) { double an = Atan2(q.y, q.x) / (2 * PI) * 5; an = (an - Floor(an) - 0.5) * 2 * PI / 5; double dx = r * Cos(an) - 0.043, dy = r * Sin(an), d = Sqrt(dx * dx + dy * dy); o = Mix(o, C(9, 9, 10), 1 - Sm(0.0125 - s, 0.0125 + s, d)); o = Mix(o, Tn("dark", 1.3), 0.7 * Line(d - 0.0145, 0.0013, s)); } return Snow(p, o, 0.16, 0.5); }
        }
        if (c.Name.StartsWith("lid") || c.Name.StartsWith("slat") || c.Name.StartsWith("batten") || c.Name == "crateRim")
        {
            if (c.Name == "lid.u" || c.Name == "lid.d") { double v = (p.z + 1.399) / 0.0872, r = Floor(v), g = Min(v - r, 1 - v + r) * 0.0872; o = o * (0.93 + 0.14 * Hash((int)r, 5)); o = Mix(o, C(17, 14, 12), 0.92 * (1 - Sm(0.0016, 0.0042, g))); } o = Knots(p.x, p.z, o, s);
            foreach (double nx in new[] { -0.17, 0.0, 0.17 }) foreach (double nz in new[] { -1.130, -1.310 }) if (c.Name == "slat.u") o = Mix(o, C(48, 40, 36), 0.9 * (1 - Sm(0.0045 - s, 0.0045 + s, Sqrt(Pow(p.x - nx, 2) + Pow(p.z - nz, 2))))); return o;
        }
        if (c.Name.StartsWith("tools.")) return Mix(o, o * 0.4, 0.7 * Line(p.y - 0.385, 0.0018, s));
        return o;
    }
    static readonly double Low0 = FrontLow();
    static double FrontLow() { double w = 0.118 / Cad.L(0.935, 0.225, 0.815, 0.278)(0.862), m = Cad.L(0.940, 0.566, 0.850, 0.637)(0.862), h = Cad.L(0.935, 0.535, 0.815, 0.602)(0.862); return m + (h - m) * w * w - 0.006; }
    /// <summary>How far from the seam along the upper edge of the seat.</summary>
    static double SeamX(V3 p) { return p.x < 0.15 ? 9 : (p.y - (Cad.L(-0.330, 0.532, -0.375, 0.564, -0.480, 0.568, -0.640, 0.560, -0.800, 0.574, -0.940, 0.583, -1.000, 0.570, -1.030, 0.522)(p.z) - 0.010)); }
    static V3 Knots(double a, double b, V3 o, double s) { double g = 0; int ga = (int)Floor(a / 0.21), gb = (int)Floor(b / 0.066); for (int i = -1; i < 2; i++) { double h = Hash(ga + i, gb * 3 + 1); if (h < 0.62) continue; double cx = (ga + i + 0.2 + 0.6 * Hash(ga + i, gb + 40)) * 0.21, cy = (gb + 0.3 + 0.4 * Hash(gb, ga + i)) * 0.066, d = Sqrt(Pow((a - cx) * 0.55, 2) + Pow(b - cy, 2)); g = Max(g, 1 - Sm(0.0035, 0.0065, d)); } return Mix(o, C(38, 29, 23), 0.75 * g); }

    // ------------------------------------------------------------------ the faces of the gauges
    /// <summary>Degrees that each needle turns to both sides of upright, and the ends of the scales.</summary>
    public const double Reach = 122, ReachFuel = 58; public const int TopRpm = 8; public static int TopSpeed => Unit.Of(120, 80);
    static readonly V3 ink = C(196, 193, 180), dim = C(128, 126, 118), red = C(186, 58, 42);
    static V3 Dial(int which, double x, double y, double soft)
    {
        double R = Sled.DialR[which], r = Sqrt(x * x + y * y), e = r / R; V3 o = Mix(C(22, 24, 27), C(12, 13, 15), Sm(0.2, 1.0, e)); o = Mix(o, C(104, 107, 111), 0.85 * Line((e - 0.965) * R, 0.0010, soft)); double reach = which == 2 ? ReachFuel : Reach; int parts = which == 0 ? TopRpm * 2 : which == 1 ? TopSpeed / 5 : 4;
        double a = Atan2(x, y) * 180 / PI, k = Max(0, Min(parts, Round((a + reach) / (2 * reach) * parts))), at = (-reach + 2 * reach * k / parts) * PI / 180, d = Abs(x * Cos(at) - y * Sin(at)), ahead = x * Sin(at) + y * Cos(at); int step = which == 0 ? 2 : which == 1 ? 4 : 2; bool main = (int)k % step == 0; bool hot = which == 0 && k >= 13;
        if (ahead > 0) o = Mix(o, hot ? red : main ? ink : dim, (1 - Sm((main ? 0.0011 : 0.0006) - soft, (main ? 0.0011 : 0.0006) + soft, d)) * In(r, R * (main ? 0.76 : 0.83), R * 0.90, soft));
        if (Abs(a) < reach + 1) o = Mix(o, hot || which == 2 && a < -reach * 0.62 ? red : ink * 0.85, 1 - Sm(0.0006 - soft, 0.0006 + soft, Abs(r - R * 0.90)));
        if (which < 2) { int n = which == 0 ? TopRpm : TopSpeed / 20; for (int i = 0; i <= n; i++) { double b = (-reach + 2 * reach * i / n) * PI / 180, h = which == 0 ? 0.0066 : 0.0064; o = Mix(o, which == 0 && i >= 7 ? red : ink, Mid((which == 0 ? i : i * 20).ToString(), x - R * 0.585 * Sin(b), y - R * 0.585 * Cos(b) + h / 2, h, 0.0008, soft)); } if (which == 1) o = Mix(o, dim, Mid(Unit.Name, x, y + R * 0.42, 0.0050, 0.0007, soft)); }
        else { o = Mix(o, red, Mid("E", x + R * 0.62, y + R * 0.10, 0.0080, 0.0010, soft)); o = Mix(o, ink, Mid("F", x - R * 0.62, y + R * 0.10, 0.0080, 0.0010, soft)); }
        return o;
    }
    static byte[] Gauges()
    {
        int w = Sled.DashW, h = Sled.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 14; o[i + 2] = 16; o[i + 3] = 255; } double q = 1 / Sled.DashDpm; const int S = 3;
        for (int k = 0; k < 3; k++) { int m = k, left = k * 170 + 2, top = 2; double r = Sled.DialR[k]; int n = (int)Round(2 * r * Sled.DashDpm); Parallel.For(0, n + 2, j => { for (int i = 0; i < n + 2 && left + i < w; i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) c = c + Dial(m, -r + (i + (a % S + 0.5) / S) * q, r - (j + (a / S + 0.5) / S) * q, 0.00026); c = c * (1.0 / (S * S)); double z = Nz.F((left + i) * 0.05, (top + j) * 0.09, 6, 4); V3 d = Mix(c * (0.82 + 0.32 * z), C(96, 98, 102), 0.12 * Sm(0.55, 0.78, z)); int at = ((top + j) * w + left + i) * 4; o[at] = Easel.Bt(d.x); o[at + 1] = Easel.Bt(d.y); o[at + 2] = Easel.Bt(d.z); } }); }
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Easel.PngA(Path.Combine(folder, "sled_lore_dash.png"), Sled.DashW, Sled.DashH, Gauges()); Dxt.Save(Path.Combine(folder, "sled_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}