using System;
using System.Collections.Generic;
using System.IO;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the trailer: black frame gone rusty, bright chequer plate against stones, boards, cartons with tape, a plate and a sticker with the maple leaf.
/// The green of the box is only painted for the case that the game's own picture of the container is missing. Metres of the model.
/// </summary>
static class HaulArt
{
    static void Colours()
    {
        Action<string, double[], double[]> a = (n, v, h) => { Easel.Ramps[n] = Easel.R(v); if (h != null) Easel.how[n] = h; };
        a("paint", new double[] { 62, 72, 70, 104, 122, 116, 140, 162, 155, 172, 188, 182 }, new[] { 0.44, 0.16, 0.46, 0.60, 0.10, 0.09, 0.20, 0.60 });
        a("jamb", new double[] { 44, 51, 50, 82, 95, 91, 116, 133, 128, 150, 165, 160 }, new[] { 0.40, 0.18, 0.42, 0.65, 0.08, 0.06, 0.25, 0.60 });
        a("dark", new double[] { 15, 15, 17, 33, 33, 36, 57, 57, 60, 98, 100, 104 }, new[] { 0.36, 0.16, 0.44, 0.60, 0.16, 0.03, 0.10, 0.70 }); a("under", new double[] { 15, 15, 16, 30, 30, 31, 47, 47, 48, 78, 78, 79 }, new[] { 0.28, 0.18, 0.46, 0.60, 0, 0.09, 0.1, 0.35 });
        a("grey", new double[] { 40, 41, 44, 80, 82, 85, 118, 120, 122, 160, 163, 165 }, new[] { 0.42, 0.14, 0.42, 0.55, 0.20, 0.012, 0.10, 0.60 }); a("guard", new double[] { 66, 69, 73, 112, 116, 120, 150, 154, 157, 190, 193, 195 }, new[] { 0.40, 0.14, 0.50, 0.55, 0.10, 0.05, 0.20, 0.50 });
        a("ply", new double[] { 46, 38, 28, 92, 77, 57, 128, 108, 80, 156, 137, 108 }, new[] { 0.44, 0.14, 0.52, 0.80, 0.06, 0.09, 0.15, 0.40 }); a("deckwood", new double[] { 30, 26, 22, 64, 55, 45, 95, 83, 68, 128, 115, 98 }, new[] { 0.38, 0.12, 0.62, 0.80, 0.05, 0.05, 0.10, 0.45 });
        a("carton", new double[] { 62, 46, 30, 118, 90, 60, 156, 122, 84, 184, 154, 116 }, new[] { 0.46, 0.14, 0.40, 0.75, 0.14, 0.04, 0.10, 0.60 }); a("rubber", new double[] { 14, 14, 15, 29, 29, 31, 49, 49, 51, 84, 85, 87 }, new[] { 0.30, 0.16, 0.40, 0.6, 0.1, 0.03, 0, 0.5 });
        a("amber", new double[] { 84, 36, 8, 150, 72, 18, 192, 108, 40, 214, 150, 88 }, new[] { 0.45, 0.30, 0.30, 0.4, 0, 0.01, 0, 0.3 }); a("wheel", new double[] { 15, 15, 16, 31, 31, 33, 52, 52, 54, 88, 89, 91 }, null);
        Easel.Plastic = false; Easel.AxF = Haul.WheelAt.z; Easel.AxR = -99; Easel.HubY = Haul.WheelAt.y; Easel.Bands = p => 0; Easel.Base = Base; Easel.Detail = Detail;
    }

    static V3 Snow(V3 p, V3 o, double many, double size = 1) { double f = 0.62 * Nz.F(p.x * 9 / size + 3, p.y * 9 / size, p.z * 7 / size, 4) + 0.38 * Nz.F(p.x * 40 / size, p.y * 40 / size + 7, p.z * 34 / size, 3), k = Sm(0.70 - 0.42 * many, 0.78 - 0.40 * many, f); return k <= 0 ? o : Mix(o, Mix(C(134, 146, 162), C(196, 205, 216), Nz.F(p.x * 21, p.y * 21 + 5, p.z * 21, 3) * 1.25), 0.92 * k); }
    static V3 Rust(V3 p, V3 o, double many) { double k = Sm(0.80 - 0.30 * many, 0.86 - 0.30 * many, Nz.F(p.x * 8 + 4, p.y * 11, p.z * 7, 4)); return k <= 0 ? o : Mix(o, Mix(C(52, 34, 28), C(110, 68, 45), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.82 * k); }

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; string s = c.Name;
        if (s == "fender") return Snow(p, o, 0.50 * Sm(0.62, 0.40, p.y) + 0.20, 0.8); if (s.StartsWith("arm") || s.StartsWith("tongue") || s.StartsWith("sillB")) return Snow(p, o, c.N[i].y > 0.7 ? 0.60 : 0.10, 0.8); if (s == "floor") return Snow(p, o, 0.55 * Sm(-1.05, -1.40, p.z), 0.8);
        return o;
    }

    // the maple leaf of the flag, 2 high round its middle
    static readonly List<V2> leaf = Leaf();
    static List<V2> Leaf()
    {
        double[] a = { -90, 2030, -45, 1167, -156, 1069, -1015, 1220, -899, 900, -919, 827, -1860, 65, -1648, -34, -1614, -113, -1800, -685, -1258, -570, -1185, -608, -1080, -855, -657, -401, -546, -458, -750, -1510, -423, -1321, -332, -1348, 0, -2000 }; var l = new List<V2>(); for (int i = 0; i < a.Length; i += 2) l.Add(new V2(a[i] / 2000, -a[i + 1] / 2000)); for (int i = l.Count - 2; i >= 0; i--) l.Add(new V2(-l[i].x, l[i].y)); l.Add(l[0]); return l;
    }
    /// <summary>1 inside the leaf: x, y from its middle in halves of its height.</summary>
    static double Maple(double x, double y, double soft)
    {
        if (Abs(x) > 1.1 || Abs(y) > 1.15) return 0; bool ins = false; for (int i = 0; i + 1 < leaf.Count; i++) { V2 a = leaf[i], b = leaf[i + 1]; if (a.y > y != b.y > y && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) ins = !ins; } double d = Poly(leaf, x, y); return ins ? Sm(-soft, soft, d) : Sm(-soft, soft, -d);
    }

    static V3 Ribs(V3 o, double t, double s, double brk)
    {
        t /= 0.133; t -= Floor(t); double w = s / 0.133 + 0.02; double g = In(t, 0.10, 0.44, w); o = Mix(o, Tn("paint", 0.02), 0.72 * g); o = Mix(o, Tn("paint", 1.25), 0.55 * brk * Line(t - 0.52, 0.030, w)); return Mix(o, C(94, 66, 52), 0.35 * Sm(0.66, 0.80, brk) * Line(t - 0.08, 0.02, w));
    }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; string n = c.Name; double s = c.Px * 0.75, brk = Nz.F(p.x * 23 + 3, p.y * 23, p.z * 17, 3), x = p.x, y = p.y, z = p.z, u = (q.x - c.S.X0) / Max(1e-6, c.S.X1 - c.S.X0), v = (q.y - c.S.Y0) / Max(1e-6, c.S.Y1 - c.S.Y0);
        if (n.StartsWith("side")) return Ribs(o, z + 10, s, brk); if (n == "front") return Ribs(o, x + 10, s, brk); if (n == "corner") return Ribs(o, (z - x) * 0.707 + 10, s, brk);
        if (n.StartsWith("carton") || n.StartsWith("open") && n != "openIn" || n.StartsWith("flap") && n != "flap")
        {
            // tape along the middle of the lid and a little way down, a wet edge below, crushed corners
            V3 tape = Mix(C(122, 100, 70), C(188, 168, 128), 0.35 + 0.5 * brk); if (n.EndsWith(".u")) { o = Mix(o, C(52, 38, 26), 0.75 * Line(v - 0.5, 0.004, 0.004)); o = Mix(o, tape, 0.80 * In(v, 0.42, 0.58, 0.01)); } if (n.EndsWith(".b")) o = Mix(o, tape, 0.80 * In(u, 0.445, 0.555, 0.006) * Sm(0.80 + 0.03 * brk, 0.83 + 0.03 * brk, v)); if (n.EndsWith(".r") || n.EndsWith(".l")) o = Mix(o, tape, 0.80 * In(u, 0.42, 0.58, 0.01) * Sm(0.78, 0.81, v + 0.02 * brk));
            o = Mix(o, C(58, 44, 32), 0.50 * Sm(0.30, 0.02, v + 0.30 * (brk - 0.5)) * (n.EndsWith(".u") ? 0 : 1)); return Mix(o, o * 0.62, 0.45 * Sm(0.60, 0.74, Nz.F(p.x * 6 + 7, p.y * 6, p.z * 6, 4)));
        }
        if (n == "flag" || n == "plate.b")
        {
            V3 white = Mix(C(150, 150, 146), C(206, 206, 200), 0.3 + 0.7 * brk), red = Mix(C(116, 26, 24), C(172, 46, 38), 0.2 + 0.8 * brk); double worn = Sm(0.30, 0.42, Nz.F(x * 40, y * 40, 7, 3));
            if (n == "flag") { double k = Max(1 - In(u, 0.25, 0.75, 0.012), Maple((u - 0.5) * 2 / 0.84 * 1.875 * 0.5 * 2, (v - 0.5) / 0.42, 0.03)); V3 f = Mix(white, red, k); f = Mix(f, C(128, 146, 140), 0.85 * (1 - worn)); return Mix(f, o * 0.4, 0.5 * Sm(0.02, 0.0, Min(Min(u, 1 - u) * 2, Min(v, 1 - v)))); }
            o = white; double kx = (u - 0.5) * 2, ky = (v - 0.5) * 2; o = Mix(o, red, Maple(kx / 0.34, (ky - 0.02) / 0.62, 0.05)); V3 ink = C(34, 44, 78); for (int j = 0; j < 3; j++) foreach (double side in new[] { -1.0, 1.0 }) { double cx = side * (0.42 + 0.18 * j); double h = Hash(j + 3, (int)(side * 5)); double b = In(kx, cx - 0.060, cx + 0.060, 0.012) * In(ky, -0.44, 0.40, 0.03); double hole = In(kx, cx - 0.026, cx + 0.026, 0.012) * (h > 0.5 ? In(ky, 0.06, 0.26, 0.03) : In(ky, -0.44, -0.10, 0.03)); double cut = h > 0.35 ? In(ky, -0.10, -0.02, 0.02) * Sm(cx - 0.02, cx, kx) : 0; o = Mix(o, ink, 0.9 * b * (1 - hole) * (1 - cut) * (0.45 + 0.55 * worn)); }
            o = Mix(o, red, 0.8 * worn * In(ky, 0.62, 0.72, 0.02) * In(Abs(kx), -1, 0.52, 0.02)); foreach (double bx in new[] { -0.80, 0.80 }) o = Mix(o, C(40, 32, 28), 0.85 * (1 - Sm(0.035, 0.055, Sqrt(Pow((kx - bx) * 2, 2) + Pow(ky - 0.66, 2))))); return Mix(o, C(92, 88, 82), 0.45 * Sm(0.55, 0.70, Nz.F(x * 14, y * 14, 5, 4)));
        }
        switch (n)
        {
            case "leaf": { double e = Min(Min(u, 1 - u) * 0.692, Min(v, 1 - v) * 1.32); o = Mix(o, Tn("paint", 0.1), 0.6 * Line(e - 0.050, 0.0045, 0.004)); return Mix(o, Tn("paint", 1.2), 0.4 * brk * Line(e - 0.060, 0.004, 0.004)); }
            case "guard":
            {
                double cell = 0.038, a = q.x / cell, b = q.y / cell; int ia = (int)Floor(a), ib = (int)Floor(b); double fa = a - ia - 0.5, fb = b - ib - 0.5, t = ((ia + ib) & 1) == 0 ? 1 : -1, l = (fa + fb * t) * 0.707, w = (fb - fa * t) * 0.707, d = Sqrt(l * l * 0.45 + w * w * 9), k = 1 - Sm(0.24, 0.36, d);
                o = Mix(o, Tn("guard", 1.35), 0.75 * k); o = Mix(o, Tn("guard", 0.05), 0.45 * (1 - k) * Sm(0.62, 0.40, d) ); o = Mix(o, Tn("guard", 0.0), 0.55 * Sm(0.52, 0.72, Nz.F(p.x * 5, p.y * 7, p.z * 5 + 4, 4))); return Rust(p, o, 0.10 + 0.25 * Sm(0.66, 0.55, y));
            }
            case "wallF": case "wall": case "ceiling":
            {
                double t = n == "wallF" ? x + 0.70 : z + 1.40, m = t / 0.837; m -= Floor(m); double edge = Min(m, 1 - m) * 0.837; o = Mix(o, C(26, 21, 16), 0.80 * (1 - Sm(0.0020, 0.0055, edge))); { double a = Abs(edge - 0.030), b = (n == "ceiling" ? x + 5 : y) / 0.26; b = Abs(b - Floor(b) - 0.5) * 0.26; o = Mix(o, C(48, 42, 36), 0.8 * (1 - Sm(0.0050, 0.0080, Sqrt(a * a + b * b)))); }
                double grain = Nz.F(t * 3 + 7, (n == "ceiling" ? x : y) * 34, 3, 3); o = o * (0.90 + 0.22 * grain); if (n != "ceiling") o = Mix(o, C(44, 36, 30), 0.45 * Sm(0.95, 0.60, y + 0.20 * (brk - 0.5))); return Mix(o, C(66, 74, 70), 0.30 * Sm(0.58, 0.72, Nz.F(p.x * 3, p.y * 3 + 9, p.z * 3, 4)));
            }
            case "floor": { double t = (x + 0.70) / 0.140, r = Floor(t), g = Min(t - r, 1 - t + r) * 0.140; o = o * (0.86 + 0.26 * Hash((int)r, 4)); o = Mix(o, C(11, 10, 9), 0.90 * (1 - Sm(0.0022, 0.0060, g))); double e = (z + 2 + 0.45 * Hash((int)r, 9)) / 1.3; e = Abs(e - Floor(e) - 0.5) * 1.3; o = Mix(o, C(11, 10, 9), 0.85 * (1 - Sm(0.0020, 0.0050, e))); return Mix(o, Tn("deckwood", 1.35), 0.40 * Sm(0.60, 0.72, Nz.F(x * 26, 3, z * 3, 3))); }
            case "leafIn": { double e = Min(Min(u, 1 - u) * 0.692, Min(v, 1 - v) * 1.32); o = Mix(o, o * 0.45, 0.65 * Line(e - 0.055, 0.006, 0.005)); foreach (double h in new[] { 0.33, 0.67 }) { o = Mix(o, o * 0.45, 0.6 * Line(v - h - 0.020, 0.004, 0.003)); o = Mix(o, Tn("jamb", 1.2), 0.5 * brk * Line(v - h + 0.004, 0.012, 0.004)); } return Rust(p, o, 0.15 + 0.35 * Sm(0.80, 0.58, y)); }
            case "tailLamp.b": case "sideLamp.r": o = Mix(o, o * 0.45, 0.6 * Line(u - 0.36, 0.010, 0.01)); return Mix(o, C(206, 120, 104), 0.35 * (1 - Sm(0.10, 0.24, Sqrt(Pow(u - 0.66, 2) + Pow((v - 0.6) * 0.5, 2)))));
            case "wheelIn": case "tread": return CadArt.Detail(c, i, o);
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), nu = Nz.F(q.x * 14 + 11, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.006 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.200)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.55 * Exp(-Pow((rr - 0.262) / 0.018, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.232, 0.0030, 0.003)); o = Mix(o, C(10, 10, 11), 0.75 * Line(rr - 0.294, 0.0040, 0.003)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.012, r - 0.200)));
                    double edge = Sm(0.296, 0.336, rr + 0.075 * (nu - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (nu - 0.5)) * Sm(0.23, 0.29, r); return Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.94 * edge, 0.75 * dots));
                }
                // white steel: eight round holes, five nuts, the grease cap
                V3 g = Easel.Tone(Easel.R(74, 75, 76, 128, 129, 128, 164, 165, 162, 194, 195, 191), 0.60 + 0.50 * m + 0.12 * sa - 0.45 * Exp(-Pow((rr - 0.158) / 0.009, 2)) + 0.25 * Exp(-Pow((rr - 0.190) / 0.006, 2))); double h = (a / (2 * PI) + 0.0625) * 8; h -= Floor(h); { double dx = r * Cos((h - 0.5) / 8 * 2 * PI) - 0.134, dy = r * Sin((h - 0.5) / 8 * 2 * PI), d = Sqrt(dx * dx + dy * dy); g = Mix(g, C(9, 9, 10), 0.95 * (1 - Sm(0.0170, 0.0205, d))); g = Mix(g, C(196, 196, 192), 0.45 * Line(d - 0.0235, 0.0016, 0.0015)); }
                double b5 = (a / (2 * PI) + 0.25) * 5; b5 -= Floor(b5); { double dx = r * Cos((b5 - 0.5) / 5 * 2 * PI) - 0.086, dy = r * Sin((b5 - 0.5) / 5 * 2 * PI), d = Sqrt(dx * dx + dy * dy); g = Mix(g, C(30, 30, 32), 0.85 * (1 - Sm(0.0085, 0.0120, d))); g = Mix(g, C(140, 142, 142), 0.7 * (1 - Sm(0.0040, 0.0060, d))); }
                g = Mix(g, C(98, 63, 44), 0.75 * Sm(0.56, 0.70, Nz.F(q.x * 17 + 7, q.y * 17, 5, 4))); double cap = 1 - Sm(0.0480, 0.0510, rr); o = Mix(g, Tn("grey", 0.65 + 0.5 * m - 0.35 * Exp(-Pow((rr - 0.034) / 0.006, 2))), cap); o = Mix(o, C(10, 10, 11), 0.7 * Line(rr - 0.0520, 0.0026, 0.002)); return Mix(o, C(188, 197, 206), 0.75 * Sm(0.62, 0.72, nu + 0.18 * (f - 0.5)));
            }
        }
        if (n == "arm.r" || n == "arm.l" || n.StartsWith("beam") || n.StartsWith("skirt") || n.StartsWith("bumper") || n.StartsWith("sillB") || n.StartsWith("coupler") || n.StartsWith("socket") || n.StartsWith("tongue") || n.StartsWith("tube") || n.StartsWith("shaft") || n.StartsWith("foot") || n == "fender" || n == "spring" || n.StartsWith("axle") || n == "chain" || n.StartsWith("arm")) return Rust(p, o, 0.40);
        if (n.StartsWith("lock") || n.StartsWith("clasp") || n.StartsWith("handle") || n.StartsWith("hinge") || n.StartsWith("keep") || n.StartsWith("spareArm")) return Rust(p, o, 0.34);
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder) { Colours(); Easel.Paint(all); Dxt.Save(Path.Combine(folder, "haul_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png")); }
}