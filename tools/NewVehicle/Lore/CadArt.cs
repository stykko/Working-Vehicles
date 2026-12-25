using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;

/// <summary>What is drawn on the sheets of the simple Cadwell: bars, lamps, plates, gauges, seams, the wheel. All of it by place in the car, a little crooked, as by hand.</summary>
static class CadArt
{
    public static double Sm(double a, double b, double v) { return Easel.Sm(a, b, v); }
    public static V3 Mix(V3 a, V3 b, double t) { return Easel.Mix(a, b, t); }
    public static V3 C(double r, double g, double b) { return Easel.C(r, g, b); }
    public static V3 Tn(string look, double t) { return Easel.Tone(Easel.Ramps[look], t); }
    public static double In(double v, double a, double b, double s) { return Sm(a - s, a + s, v) * (1 - Sm(b - s, b + s, v)); }
    public static double Rect(double x, double y, double x0, double x1, double y0, double y1, double s) { return In(x, x0, x1, s) * In(y, y0, y1, s); }
    /// <summary>A line of a width that varies a little, at distance d.</summary>
    public static double Line(double d, double half, double s) { return 1 - Sm(half - s, half + s, Abs(d)); }
    public static double Poly(List<V2> l, double x, double y) { double best = 9; for (int i = 0; i + 1 < l.Count; i++) { double dx = l[i + 1].x - l[i].x, dy = l[i + 1].y - l[i].y, t = Max(0, Min(1, ((x - l[i].x) * dx + (y - l[i].y) * dy) / Max(1e-12, dx * dx + dy * dy))), ex = x - l[i].x - dx * t, ey = y - l[i].y - dy * t; best = Min(best, Sqrt(ex * ex + ey * ey)); } return best; }
    public static double At(double[] zy, double z) { for (int i = 0; i + 3 < zy.Length; i += 2) { double a = zy[i], b = zy[i + 2]; if ((z - a) * (z - b) <= 0) return zy[i + 1] + (zy[i + 3] - zy[i + 1]) * (z - a) / (b - a); } return -9; }
    public static double Hash(int a, int b) { return Nz.V(a * 1.37 + 0.31, b * 2.11 + 0.47, 7.7); }
    /// <summary>Signs on a plate that nobody can read: six groups of short strokes. x and y from 0 to 1.</summary>
    public static double Signs(double x, double y, int seed, double s)
    {
        double m = 0; for (int k = 0; k < 6; k++) { double cx = 0.155 + 0.138 * k; if (Abs(x - cx) > 0.075) continue; V2 a = new V2(Hash(k, seed), Hash(k + 9, seed)); for (int i = 1; i < 4; i++) { V2 b = new V2(Hash(k + 20 * i, seed), i % 2 == 1 ? 0.15 + 0.2 * Hash(k, seed + i) : 0.85 - 0.2 * Hash(k, seed + i)); double ax = cx + (a.x - 0.5) * 0.100, ay = 0.18 + a.y * 0.58, bx = cx + (b.x - 0.5) * 0.100, by = 0.18 + b.y * 0.58; m = Max(m, Line(Poly(new List<V2> { new V2(ax * 2, ay), new V2(bx * 2, by) }, x * 2, y), 0.036, s)); a = b; } } return m;
    }
    static readonly double[] lowR = { -1.90, 0.290, -2.000, 0.293, -2.12, 0.302, -2.425, 0.330, -2.742, 0.372, -2.90, 0.465, -2.97, 0.545 }, lowF = { 1.90, 0.283, 2.05, 0.293, 2.45, 0.322 };
    public static V3 Slats(double u, int n, double s) { double t = u * n; t -= Floor(t); return Mix(C(14, 14, 15), C(92, 93, 95), Line(t - 0.5, 0.16, s)); }

    public static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0060, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.78 + 0.5 * (brk - 0.5)); string n = c.Name;
        switch (n)
        {
            // ---------------------------------------------------------- sides
            case "fenderF": case "door": case "quarter":
            {
                if (c.Of != "body" && c.Of != "doorR") break;
                // a bright strip along the sill, and a wider one from the wheels to the bumpers
                double k = Line(y - 0.236, 0.010, s) * Sm(-1.075, -1.060, z) * Sm(1.035, 1.015, z); o = Mix(o, o * 0.35, 0.8 * Line(y - 0.251, 0.004, s) * (z > -1.08 && z < 1.04 ? 1 : 0)); o = Mix(o, bar, k * (0.55 + 0.45 * brk));
                double[] low = n == "fenderF" ? lowF : lowR; double e = At(low, z), wide = n == "fenderF" ? 0.030 : 0.036 + 0.078 * Sm(-2.70, -2.90, z); if (n != "door" && e > 0 && (n == "quarter" ? z < -1.97 : z > 1.94)) { o = Mix(o, o * 0.3, 0.8 * Line(y - e - wide - 0.005, 0.004, s)); o = Mix(o, bar, (1 - Sm(wide - s, wide + s, y - e)) * (0.75 + 0.25 * brk)); }
                if (n == "fenderF") { o = Mix(o, C(20, 21, 23), Rect(z, y, 2.118, 2.292, 0.428, 0.500, s)); o = Mix(o, bar, Rect(z, y, 2.122, 2.288, 0.432, 0.496, s)); o = Mix(o, Mix(C(112, 56, 22), C(186, 108, 40), Sm(0.436, 0.480, y) * 0.7 + 0.3 * brk), Rect(z, y, 2.134, 2.276, 0.443, 0.485, s)); }
                if (n == "quarter") { double r = Sqrt((z + 2.50) * (z + 2.50) + (y - 0.605) * (y - 0.605)); o = Mix(o, C(18, 19, 21), 1 - Sm(0.044, 0.048, r)); o = Mix(o, bar, 1 - Sm(0.038 - s, 0.038 + s, r)); o = Mix(o, Mix(C(84, 20, 18), C(146, 36, 30), 0.5 + 0.5 * Sm(0.59, 0.63, y)), 1 - Sm(0.029 - s, 0.029 + s, r)); o = Mix(o, C(170, 104, 42), 1 - Sm(0.012 - s, 0.012 + s, r)); }
                if (n == "door") { double hz = (z + 0.62) / 0.115, hy = (y - 0.822) / 0.026; o = Mix(o, o * 0.35, 0.75 * (1 - Sm(0.35, 1.0, hz * hz + hy * hy))); double r = Sqrt((z + 0.632) * (z + 0.632) + (y - 0.762) * (y - 0.762)); o = Mix(o, C(15, 16, 18), 1 - Sm(0.013, 0.017, r)); o = Mix(o, Tn("grey", 1.0), 1 - Sm(0.009, 0.012, r)); }
                // the fold low on the side: light above, dark below
                o = Mix(o, Tn("paint", 1.12), 0.42 * brk * Line(y - 0.549, 0.0032, s)); o = Mix(o, o * 0.62, 0.55 * Line(y - 0.533, 0.010, 0.008)); break;
            }
            // ---------------------------------------------------------- hood and trunk
            case "hood": foreach (var l in Cad.LidLines) { double d = Poly(l, Abs(q.x), q.y); bool mid = l == Cad.LidLines[2]; o = Mix(o, o * 0.66, (mid ? 0.4 : 0.5) * (1 - Sm(0.002, 0.020, d))); o = Mix(o, Tn("paint", 1.2), (mid ? 0.40 : 0.55) * (0.25 + 0.75 * brk) * Line(d, 0.0032, s)); } break;
            case "trunk": { o = Mix(o, o * 0.7, 0.4 * (1 - Sm(0.002, 0.018, Abs(q.x)))); o = Mix(o, Tn("paint", 1.15), 0.38 * brk * Line(q.x, 0.003, s)); break; }
            case "hoodIn":
            {
                // pressed ribs: a frame, and two that cross
                double d1 = Abs(ax * 0.5 + (z - 1.45) * 0.62), d2 = d1, d = Min(d1, d2); d = Min(Abs((z - 1.45) * 0.80 - q.x * 0.98), Abs((z - 1.45) * 0.80 + q.x * 0.98)) / 1.26; double f = Abs(c.Near(i) - 0.075), k = Min(d, f); o = Mix(o, o * 0.50, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("hoodin", 0.95), 0.55 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("hoodin", 1.3), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break;
            }
            case "trunkIn": { double k = Min(Abs(c.Near(i) - 0.06), Min(Abs(ax - 0.33), 9)); o = Mix(o, o * 0.50, 0.7 * Line(k - 0.032, 0.009, 0.008)); o = Mix(o, Tn("hoodin", 0.9), 0.5 * (1 - Sm(0.010, 0.026, k))); break; }
            case "trunkFace": { double r = Sqrt(x * x + (y - 0.700) * (y - 0.700)); o = Mix(o, C(12, 12, 14), 1 - Sm(0.019, 0.024, r)); o = Mix(o, bar, 1 - Sm(0.013, 0.016, r)); o = Mix(o, C(14, 14, 16), Line(x, 0.0018, s) * (r < 0.009 ? 1 : 0)); break; }
            // ---------------------------------------------------------- front
            case "grille": { double t = (y - 0.550) / 0.0445, k = Floor(t); t -= k; o = Mix(o, o * 0.5, Line(Abs(x) - 0.21, 0.006, s)); if (k >= 0 && k < 4) { o = Mix(o, C(6, 6, 7), 0.8 * Line(t - 0.24, 0.12, 0.08)); o = Mix(o, Tn("bumper", 0.62 + 0.55 * brk), Line(t - 0.50, 0.15, 0.06)); o = Mix(o, Tn("bumper", 1.25), 0.65 * brk * Line(t - 0.60, 0.05, 0.05)); } break; }
            case "lamps": { double r = 9; foreach (double cx in new[] { 0.5325, 0.6905 }) r = Min(r, Sqrt((x - cx) * (x - cx) + (y - 0.634) * (y - 0.634))); o = Mix(o, C(7, 7, 8), 1 - Sm(0.092, 0.110, r)); o = Mix(o, bar * 0.85, Line(r - 0.0835, 0.0050, s)); break; }
            case "headlamp":
            {
                double r = q.Len, sx = q.x / 0.066, sy = q.y / 0.066; V3 g = Mix(C(120, 122, 118), C(200, 200, 188), Sm(-0.9, 0.7, sy + 0.35 * sx)); g = g * (0.94 + 0.10 * Nz.F(q.x * 60, 4, 2, 2)); double t = q.x / 0.0165; t -= Floor(t); g = g * (1 - 0.13 * Line(t - 0.5, 0.10, 0.10)); g = Mix(g, C(214, 220, 224), 0.75 * Sm(0.56, 0.74, Nz.F(q.x * 24 + 3, q.y * 24, 5, 3) + 0.10 * sy)); o = Mix(g, Tn("bumper", 0.75 + 0.3 * brk), Sm(0.0655 - s, 0.0655 + s, r)); o = Mix(o, C(20, 20, 22), 0.85 * Line(r - 0.0645, 0.0022, s)); break;
            }
            case "cornerLamp": { double k = Max(Line(y - 0.560, 0.014, s), Line(y - 0.782, 0.014, s)); o = Mix(o * (0.80 + 0.28 * Sm(0.56, 0.74, y)), C(186, 192, 196), 0.55 * Sm(0.50, 0.70, Nz.F(p.x * 20, p.y * 13, p.z * 20, 4))); o = Mix(o, C(22, 23, 25), 0.8 * Max(Line(y - 0.5775, 0.0035, s), Line(y - 0.7645, 0.0035, s))); o = Mix(o, bar, k); break; }
            case "bumperF":
            {
                o = Mix(o, Tn("bumper", 1.0 + 0.3 * brk), 0.55 * In(y, 0.535, 0.560, 0.006)); o = Mix(o, o * 0.42, 0.7 * Line(y - 0.526, 0.0065, 0.005)); double k = Rect(ax, y, 0.205, 0.600, 0.432, 0.502, s); o = Mix(o, C(9, 9, 10), k); if (k > 0) { double t = (y - 0.432) / 0.070 * 2; t -= Floor(t); o = Mix(o, Tn("bumper", 0.55), k * Line(t - 0.5, 0.12, 0.06)); } o = Mix(o, Tn("bumper", 1.15), 0.5 * brk * Line(y - 0.508, 0.0028, s) * In(ax, 0.20, 0.605, s)); break;
            }
            case "bumperR": { o = Mix(o, Tn("bumper", 1.0 + 0.3 * brk), 0.6 * In(y, 0.560, 0.602, 0.006)); o = Mix(o, o * 0.36, 0.8 * Line(y - 0.550, 0.0060, 0.005)); if (p.z < -2.80) { o = Mix(o, C(14, 14, 16), Rect(ax, y, 0.352, 0.560, 0.458, 0.512, s)); o = Mix(o, Mix(C(150, 150, 142), C(198, 198, 188), brk), Rect(ax, y, 0.362, 0.550, 0.467, 0.503, s)); } break; }
            case "plateF.f": case "plateR.b": { double u = (n == "plateF.f" ? -x : x) / 0.310 + 0.5, v = (y - (n == "plateF.f" ? 0.291 : 0.394)) / 0.160; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(38, 42, 52), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, n == "plateF.f" ? 3 : 3, 0.018)); o = Mix(o, C(54, 58, 66), 0.75 * Line(Min(Min(u, 1 - u) * 1.94, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); o = Mix(o, C(40, 32, 28), 0.7 * (1 - Sm(0.012, 0.030, Sqrt(Pow(Abs(u - 0.5) * 1.94 - 0.72, 2) + Pow(v - 0.89, 2))))); break; }
            case "cowl": { double t = (ax + 0.012) / 0.034; t -= Floor(t); if (ax < 0.72) { double k = In(c.Q[i].y, 0.014, 0.060, 0.006); o = Mix(o, C(6, 6, 7), 0.85 * k * Line(t - 0.5, 0.24, 0.08)); } break; }
            // ---------------------------------------------------------- back
            case "tail": { double e = Min(Min(q.x - c.S.X0, c.S.X1 - q.x), Min(q.y - c.S.Y0, c.S.Y1 - q.y)); o = Tn("tail", 0.42 + 0.5 * (brk - 0.5)); o = Mix(o, C(176, 60, 48), 0.55 * (1 - Sm(0.004, 0.020, Abs(q.y - (c.S.Y0 + c.S.Y1) * 0.5)))); double t = q.x / 0.030; t -= Floor(t); o = o * (1 - 0.30 * Line(t - 0.5, 0.07, 0.06)); o = Mix(o, C(16, 8, 9), 1 - Sm(0.0065, 0.0095, e)); o = Mix(o, bar, 1 - Sm(0.0048 - s * 0.6, 0.0048 + s * 0.6, e)); break; }
            case "cap": { double r = q.Len; o = Mix(o, C(20, 20, 22), Line(r - 0.034, 0.003, s)); o = Mix(o, Tn("cap", 1.2), Rect(q.x, q.y, -0.026, 0.026, -0.007, 0.007, s)); o = Mix(o, C(20, 20, 22), 0.7 * Line(Abs(q.y) - 0.009, 0.0018, s) * In(q.x, -0.026, 0.026, s)); break; }
            // ---------------------------------------------------------- small things outside
            case "mirror.b": case "mirrorIn.b": { double e = near; V3 g = Mix(C(66, 76, 88), C(150, 162, 174), Sm(-0.3, 0.6, (q.x - c.S.X0) / (c.S.X1 - c.S.X0) - 0.6 * (q.y - c.S.Y0) / (c.S.Y1 - c.S.Y0) + 0.5 * (brk - 0.5))); o = Mix(Tn("dark", 0.35), g, Sm(0.006, 0.009, e)); break; }
            case "sill": { if (p.y > 0.268) { double t = p.z / 0.030; t -= Floor(t); o = Mix(o, C(14, 14, 16), 0.5 * Line(t - 0.5, 0.14, 0.08) * In(p.x, 0.765, 0.835, 0.005)); } break; }
            // ---------------------------------------------------------- the wheel: rubber with rough snow at its edge, a plain cover
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5);
                if (r > 0.2125)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.268) / 0.016, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.240, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.301, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.016, r - 0.2125)));
                    double edge = Sm(0.306, 0.345, rr + 0.075 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.235, 0.30, r); V3 snow = Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f); o = Mix(o, snow, Max(0.94 * edge, 0.75 * dots));
                }
                else
                {
                    double sh = 0.62 + 0.30 * Exp(-Pow((rr - 0.196) / 0.007, 2)) - 0.42 * Exp(-Pow((rr - 0.181) / 0.0055, 2)) + 0.24 * Exp(-Pow((rr - 0.152) / 0.022, 2)) - 0.14 * Exp(-Pow((rr - 0.108) / 0.018, 2)) - 0.50 * Exp(-Pow((rr - 0.0795) / 0.0050, 2)) + 0.18 * Exp(-Pow((rr - 0.066) / 0.006, 2)) + 0.12 * (1 - Sm(0.0, 0.05, r));
                    sh += 0.10 * Cos(a * 2 + 0.6) * Sm(0.02, 0.09, r) + 0.42 * (Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5); o = Tn("bumper", sh); o = Mix(o, C(84, 58, 44), 0.45 * Sm(0.62, 0.76, Nz.F(q.x * 20 + 7, q.y * 20, 5, 4)) * Sm(0.10, 0.19, r)); o = Mix(o, C(190, 199, 207), 0.75 * Sm(0.60, 0.72, u + 0.18 * (f - 0.5) + 0.05 * Sm(0.12, 0.20, r)));
                }
                break;
            }
            case "wheelIn": { double r = q.Len; o = Mix(o, Tn("dark", 0.6 + 0.3 * brk), 1 - Sm(0.188, 0.192, r)); o = Mix(o, C(7, 7, 8), 0.8 * Line(r - 0.192, 0.006, s)); o = Mix(o, C(140, 150, 160), 0.8 * Sm(0.300, 0.350, r + 0.09 * (Nz.F(q.x * 14, q.y * 14, 5, 4) - 0.5))); break; }
            case "tread":
            {
                double w = (q.y - c.S.Y0) / (c.S.Y1 - c.S.Y0), l = c.S.X1 - c.S.X0, t = (q.x - c.S.X0) / l * 44, zig = Abs(((w * 3) % 1) - 0.5) * 0.9, a = t + zig + 0.10 * brk; a -= Floor(a); double groove = Max(Line(a - 0.5, 0.13, 0.05), Max(Line(w - 1 / 3.0, 0.030, 0.014), Line(w - 2 / 3.0, 0.030, 0.014))), u = Nz.F(q.x * 9, q.y * 14, 4, 4), f = Nz.F(q.x * 60, q.y * 60, 6, 2); V3 snow = Mix(C(112, 122, 134), C(188, 197, 206), 0.2 + 0.8 * f);
                o = Mix(o, C(8, 8, 9), 0.75 * groove); o = Mix(o, snow, Max(0.85 * groove * Sm(0.30, 0.50, u), 0.88 * Sm(0.44, 0.60, u + 0.22 * (f - 0.5)) * (1 - 0.55 * groove))); break;
            }
            case "spareTop": { double r = q.Len; o = Tn("under", 0.7 + 0.4 * (brk - 0.5) - 0.4 * Line(r - 0.185, 0.012, 0.008) - 0.4 * Line(r - 0.075, 0.008, 0.006)); o = Mix(o, C(98, 60, 42), 0.6 * Sm(0.52, 0.66, Nz.F(q.x * 16, q.y * 16, 9, 4))); break; }
            // ---------------------------------------------------------- inside
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool front = n.EndsWith("F"), back = n.StartsWith("back"); if (back && c.N[i].z < -0.3) { o = Mix(o, o * 0.55, 0.7 * Line(p.y - 0.64, 0.006, 0.006)); break; } double e0 = 0.105, e1 = 0.640; o = Mix(o, Tn("seat", 1.10), 0.34 * Exp(-Pow((ax - 0.38) / 0.17, 2)) * Sm(0.34, 0.62, Nz.F(p.x * 8, p.y * 8, p.z * 8, 4)));
                double t = (ax - e0) / (e1 - e0) * 6, lim = back ? (front ? 0.800 : 0.775) : 9; if (ax > e0 && ax < e1 && p.y < lim && (back || (front ? p.z < 0.235 : p.z < -0.90)) && (back || p.y > 0.41)) { double k = Abs(t - Round(t)) * (e1 - e0) / 6; if (Round(t) > 0 && Round(t) < 6) { o = Mix(o, o * 0.44, 0.78 * (1 - Sm(0.002, 0.016, k)) * (0.55 + 0.45 * brk)); o = Mix(o, Tn("seat", 1.25), 0.20 * brk * Line(k - 0.017, 0.004, 0.003)); } }
                foreach (double e in new[] { e0, e1 }) { double k = Abs(ax - e); o = Mix(o, o * 0.38, 0.85 * (1 - Sm(0.002, 0.012, k))); o = Mix(o, Tn("seat", 1.3), 0.32 * brk * Line(k - 0.012, 0.0030, 0.002)); } if (back && ax < e1) o = Mix(o, o * 0.38, 0.85 * (1 - Sm(0.002, 0.012, Abs(p.y - lim)))); if (!back && ax < e1 && front) o = Mix(o, o * 0.40, 0.80 * (1 - Sm(0.002, 0.012, Abs(p.z - 0.240)))); break;
            }
            case "headrest": { double k = Abs(p.x - Sign(p.x) * 0.395); o = Mix(o, o * 0.5, 0.5 * Line(k - 0.115, 0.004, 0.004)); break; }
            case "ceiling": foreach (double e in new[] { -0.22, -0.56, -0.90 }) { o = Mix(o, o * 0.45, 0.75 * (1 - Sm(0.002, 0.014, Abs(p.z - e)))); o = Mix(o, Tn("cloth", 1.0), 0.35 * Line(p.z - e - 0.017, 0.005, 0.004)); } break;
            case "floor": foreach (double sx in new[] { -1.0, 1.0 }) { double k = Rect(x, z, sx < 0 ? -0.66 : 0.14, sx < 0 ? -0.14 : 0.66, 0.02, 0.60, 0.004); if (k > 0) { double t = z / 0.034; t -= Floor(t); V3 m = Mix(C(20, 20, 21), C(44, 44, 46), 0.35 + 0.5 * brk) * (1 - 0.45 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(116, 118, 122), 0.55 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } } break;
            case "dash": o = Dash(p, x, y, s, brk, o); break;
            case "glove": { double k = Min(Min(x - 0.235, 0.640 - x), Min(y - 0.620, 0.738 - y)); o = Mix(o, o * 0.42, 0.6 * Line(k - 0.020, 0.0030, 0.003)); o = Mix(o, Tn("vinyl", 1.2), 0.35 * brk * Line(k - 0.026, 0.0024, 0.002)); break; }
            case "card":
            {
                // carpet below, a moulding that climbs to the front, the switches of the windows, a lamp for the feet
                if (p.y < 0.352) o = Mix(o, Tn("carpet", 0.35 + 0.5 * brk), 0.85); o = Mix(o, o * 0.35, 0.85 * Line(p.y - 0.354, 0.005, 0.004)); double line = p.z > 0.36 ? 0.400 + Min(0.23, (p.z - 0.36) * 1.9) : 0.400, g = Abs(y - line) * (p.z > 0.36 && p.z < 0.481 ? 0.47 : 1); o = Mix(o, o * 0.35, 0.7 * Line(g - 0.007, 0.0035, 0.003)); o = Mix(o, Tn("grey", 0.95 + 0.3 * brk), Line(g, 0.0045, s) * 0.9);
                if (Rect(z, y, 0.170, 0.300, 0.610, 0.700, s) > 0) { o = Mix(o, C(16, 14, 15), Rect(z, y, 0.180, 0.290, 0.622, 0.690, s)); foreach (double e in new[] { 0.212, 0.258 }) o = Mix(o, Tn("grey", 0.9), Rect(z, y, e - 0.013, e + 0.013, 0.642, 0.672, s)); } o = Mix(o, C(17, 15, 16), Rect(z, y, -0.145, 0.010, 0.432, 0.474, s)); o = Mix(o, C(118, 26, 22), Rect(z, y, -0.137, -0.070, 0.440, 0.466, s)); o = Mix(o, C(178, 176, 164), Rect(z, y, -0.064, 0.002, 0.440, 0.466, s));
                o = Mix(o, o * 0.45, 0.6 * Line(p.y - 0.838, 0.006, 0.006)); o = Mix(o, Tn("card", 1.2), 0.35 * brk * Line(p.y - 0.850, 0.003, 0.002)); break;
            }
            case "hub": { double r = q.Len; o = Mix(o, Tn("grey", 0.9), 0.85 * Line(r - 0.0385, 0.0032, s)); o = Mix(o, C(10, 10, 11), 0.6 * Line(r - 0.0445, 0.0026, 0.002)); break; }
        }
        return o;
    }

    /// <summary>The dashboard: vents, a black window for the gauges, a clock, a row of switches and the radio.</summary>
    static V3 Dash(V3 p, double x, double y, double s, double brk, V3 o)
    {
        V3 bright = Tn("grey", 0.95 + 0.35 * brk); if (p.y > 0.895 || p.y < 0.665) return o;
        if (x > 0.09)
        {
            if (y < 0.800) return o; foreach (double[] r in new[] { new[] { 0.205, 0.335 }, new[] { 0.605, 0.745 } }) { double k = Rect(x, y, r[0], r[1], 0.808, 0.858, s); if (k > 0) o = Mix(o, Slats((y - 0.808) / 0.050, 4, 0.08), k); o = Mix(o, bright, 0.8 * (Rect(x, y, r[0] - 0.006, r[1] + 0.006, 0.802, 0.864, s) - Rect(x, y, r[0], r[1], 0.808, 0.858, s))); }
            o = Mix(o, o * 0.4, 0.7 * Line(y - 0.792, 0.005, 0.004)); return o;
        }
        if (x < -0.7165 || x > 0.0045) return o; V3 k0 = Mix(C(17, 17, 18), C(44, 44, 47), 0.15 + 0.55 * brk * Sm(0.67, 0.86, y)); V3 c = k0;
        double v = Rect(x, y, -0.704, -0.612, 0.700, 0.872, s); if (v > 0) c = Mix(c, Slats((x + 0.704) / 0.092, 5, 0.08), v);
        Action<double, double, double, double, V3> box = (x0, x1, y0, y1, col) => { double a = Rect(x, y, x0 - 0.0055, x1 + 0.0055, y0 - 0.0055, y1 + 0.0055, s), b = Rect(x, y, x0, x1, y0, y1, s); c = Mix(c, bright, a * 0.9); c = Mix(c, col, b); };
        box(-0.541, -0.164, 0.801, 0.874, C(12, 12, 14)); box(-0.128, -0.056, 0.808, 0.868, C(13, 13, 15));
        if (y > 0.768 && y < 0.796 && x > -0.595) { double t = (x + 0.595) / 0.074; int i = (int)Floor(t); t -= i; if (i < 8) { c = Mix(c, C(66, 67, 70), Rect(t, y, 0.14, 0.86, 0.771, 0.793, 0.04 * 0.02 + 0.002)); c = Mix(c, C(24, 24, 26), Rect(t, y, 0.18, 0.82, 0.7735, 0.7905, 0.002)); c = Mix(c, C(150, 148, 140), 0.8 * Line(y - 0.782, 0.0016, 0.0012) * In(t, 0.36, 0.64, 0.03)); } }
        box(-0.345, -0.185, 0.704, 0.758, C(20, 20, 22)); c = Mix(c, C(58, 64, 60), Rect(x, y, -0.318, -0.212, 0.726, 0.750, s)); c = Mix(c, C(150, 60, 34), 0.8 * Line(x + 0.262, 0.0016, 0.001) * In(y, 0.726, 0.750, 0.001)); { double t = (x + 0.318) / 0.0265; t -= Floor(t); if (x > -0.318 && x < -0.212) c = Mix(c, C(118, 118, 118), Rect(t, y, 0.14, 0.86, 0.7085, 0.7205, 0.001)); }
        double e = Max(Max(-0.7165 - x, x - 0.0045), Max(0.672 - y, y - 0.892)); return Mix(c, C(8, 8, 9), 0.75 * Sm(-0.022, -0.002, e));
    }

    // ------------------------------------------------------------------ gauges, larger and rougher than the detailed car's; same places, because the needles are the game's
    static readonly Dictionary<string, List<List<V2>>> words = new Dictionary<string, List<List<V2>>>();
    public static double Ink(string w, double x, double y, double h, double weight, double soft) { List<List<V2>> l; lock (words) if (!words.TryGetValue(w, out l)) words[w] = l = Pen.Caps(w, 0.62, 0.26); double wide = w.Length * 0.88 - 0.26; if (x < -h * 0.3 || x > (wide + 0.3) * h || y < -h * 0.3 || y > h * 1.3) return 0; return 1 - Sm(weight - soft, weight + soft, Pen.Far(l, new V2(x / h, y / h)) * h); }
    public static double Mid(string w, double x, double y, double h, double weight, double soft) { return Ink(w, x + (w.Length * 0.88 - 0.26) * h / 2, y, h, weight, soft); }
    static int DialTop => Unit.Of(200, 120); static int DialStep => Unit.Of(40, 20);
    static V3 Window(double x, double y, double soft)
    {
        V3 o = C(14, 14, 16), w = C(198, 194, 180), dim = C(118, 115, 107); double sx = Brush.SpeedA, sl = Brush.SpeedB - sx; Action<double, double, int, int, double, double, double> scale = (x0, x1, parts, big, line, tall, low) => { double t = (x - x0) / (x1 - x0) * parts, r = Max(0, Min(parts, Round(t))), d = Abs(x - (x0 + (x1 - x0) * r / parts)); bool b = (int)r % big == 0; if (y < line && y > (b ? tall : low)) o = Mix(o, b ? w : dim, 1 - Sm((b ? 0.0009 : 0.0006) - soft, (b ? 0.0009 : 0.0006) + soft, d)); if (x > x0 - 0.0009 && x < x1 + 0.0009) o = Mix(o, w * 0.9, 1 - Sm(0.0007 - soft, 0.0007 + soft, Abs(y - line))); };
        scale(sx, sx + sl, DialTop / DialStep * 2, 2, 0.8475, 0.8362, 0.8412); for (int i = 0; i <= DialTop; i += DialStep) o = Mix(o, w, Mid(i.ToString(), x - sx - sl * i / DialTop, y - 0.8530, 0.0112, 0.0013, soft)); scale(Brush.RpmA, Brush.RpmB, 6, 2, 0.8135, 0.8062, 0.8096); for (int i = 0; i <= 6; i += 2) o = Mix(o, i == 6 ? C(178, 58, 40) : w, Mid(i.ToString(), x - Brush.RpmA - (Brush.RpmB - Brush.RpmA) * i / 6, y - 0.8175, 0.0078, 0.0010, soft));
        scale(Brush.FuelA, Brush.FuelB, 4, 2, 0.8135, 0.8062, 0.8096); o = Mix(o, C(178, 58, 40), Mid("E", x - Brush.FuelA, y - 0.8175, 0.0078, 0.0010, soft)); o = Mix(o, w, Mid("F", x - Brush.FuelB, y - 0.8175, 0.0078, 0.0010, soft)); o = Mix(o, C(52, 52, 54), 0.9 * (1 - Sm(0.0004, 0.0004 + soft, Abs(y - 0.8308))) * In(x, -0.530, -0.175, 0.004)); return Mix(o, dim, Mid(Unit.Name, x + 0.3310, y - 0.8112, 0.0060, 0.0008, soft));
    }
    static V3 Clock(double x, double y, double soft) { double dx = x + 0.092, dy = y - 0.838, r = Sqrt(dx * dx + dy * dy), an = Atan2(dx, dy) / (2 * PI) * 12, d = Abs(an - Round(an)) * r * 2 * PI / 12; bool b = ((int)Round(an) + 12) % 3 == 0; V3 o = C(16, 16, 18); double hw = b ? 0.0014 : 0.0008; o = Mix(o, C(192, 188, 174), (1 - Sm(hw - soft, hw + soft, d)) * In(r, b ? 0.0195 : 0.0215, 0.0252, soft)); return Mix(o, C(120, 117, 110), 1 - Sm(0.0006 - soft, 0.0006 + soft, Abs(r - 0.0275))); }
    public static byte[] Gauges()
    {
        int w = Cad.DashW, h = Cad.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 14; o[i + 1] = 14; o[i + 2] = 16; o[i + 3] = 255; } double q = 1 / Cad.DashDpm; const int S = 2;
        Action<double, double, double, double, int, Func<double, double, double, V3>> draw = (x0, x1, y0, y1, top, f) => { int pw = (int)Round((x1 - x0) * Cad.DashDpm), ph = (int)Round((y1 - y0) * Cad.DashDpm); Parallel.For(0, Min(h - top, ph + 2), j => { for (int i = 0; i < Min(w, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0011; c = c + f(x + wb, y - wb, 0.00034); } c = c * (1.0 / (S * S)); double n = Nz.F(i * 0.05, j * 0.09, 6, 4), wear = 0.80 + 0.34 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.16 * Sm(0.55, 0.78, n)); int k = ((top + j) * w + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } }); };
        draw(Cad.WinX0, Cad.WinX1, Cad.WinY0, Cad.WinY1, 0, Window); draw(Cad.ClkX0, Cad.ClkX1, Cad.ClkY0, Cad.ClkY1, (int)Cad.ClkTop, Clock); return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Easel.Detail = Detail; Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 4); Easel.PngA(Path.Combine(folder, "cadwell_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "cadwell_lore_dash.png"), Cad.DashW, Cad.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "cadwell_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}