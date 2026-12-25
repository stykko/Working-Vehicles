using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple long coupe of 1989: worn red with a thin black strip all round, black frames round the windows, silver wheels with five leaning blades;
/// inside grey cloth, a black dashboard with a grey lower half. Everything small is drawn here. Metres of the model.
/// </summary>
static class BirdArt
{
    static readonly V3[] Alloy = Easel.R(60, 60, 62, 108, 108, 110, 156, 156, 156, 198, 198, 197), Grey = Easel.R(26, 27, 29, 54, 56, 59, 86, 88, 92, 128, 130, 133), Black = Easel.R(23, 24, 26, 50, 52, 55, 80, 83, 87, 126, 129, 133), Band = Easel.R(10, 10, 11, 24, 25, 27, 43, 45, 48, 82, 85, 90);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        double[] body = { 38, 13, 12, 80, 27, 23, 124, 46, 37, 172, 100, 86 }, grey = { 40, 41, 43, 82, 83, 87, 124, 126, 130, 168, 170, 173 }, black = { 23, 24, 26, 50, 52, 55, 80, 83, 87, 126, 129, 133 };
        a("paint", body); a("bumper", body); a("hoodin", new double[] { 28, 11, 10, 60, 23, 20, 94, 38, 32, 138, 82, 72 }); a("amber", new double[] { 86, 40, 12, 152, 78, 24, 200, 118, 44, 224, 168, 106 });
        a("roofin", new double[] { 58, 58, 57, 108, 108, 107, 148, 148, 146, 186, 186, 183 }); a("gasket", new double[] { 9, 9, 10, 20, 20, 21, 36, 36, 38, 66, 67, 70 }); a("taildark", new double[] { 16, 8, 8, 36, 17, 16, 60, 28, 26, 100, 60, 54 });
        a("seat", grey); a("vinyl", grey); a("card", grey); a("dash", grey); a("dashpad", black); a("dashbox", black); a("mat", new double[] { 20, 20, 22, 44, 45, 48, 70, 72, 76, 108, 110, 114 }); a("kick", new double[] { 24, 25, 27, 52, 53, 56, 82, 84, 88, 124, 126, 130 });
        a("wheelrim", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 59, 102, 103, 106 }); a("spoke", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 59, 102, 103, 106 }); a("hub", new double[] { 14, 14, 15, 31, 31, 33, 54, 54, 57, 100, 101, 104 }); a("knob", new double[] { 12, 12, 13, 30, 30, 32, 58, 58, 61, 120, 121, 124 });
        Action<string, double[]> h = (n, v) => Easel.how[n] = v;
        h("paint", new[] { 0.42, 0.18, 0.34, 0.55, 0.14, 0.12, 0.26, 0.66 }); h("bumper", new[] { 0.42, 0.17, 0.34, 0.55, 0.14, 0.09, 0.22, 0.58 }); h("hoodin", new[] { 0.32, 0.18, 0.36, 0.40, 0, 0.09, 0.3, 0.6 }); h("amber", new[] { 0.42, 0.18, 0.30, 0.4, 0, 0.02, 0, 0.3 }); h("taildark", new[] { 0.40, 0.16, 0.32, 0.5, 0.1, 0.03, 0, 0.5 });
        h("roofin", new[] { 0.36, 0.20, 0.34, 0.60, 0.0, 0.10, 0.2, 0.4 }); h("gasket", new[] { 0.34, 0.10, 0.34, 0.4, 0.1, 0.02, 0, 0.45 }); h("seat", new[] { 0.38, 0.24, 0.32, 0.65, 0.18, 0.08, 0.2, 0.6 }); h("vinyl", new[] { 0.36, 0.22, 0.34, 0.65, 0.16, 0.08, 0.2, 0.6 });
        h("card", new[] { 0.38, 0.22, 0.34, 0.60, 0.12, 0.08, 0.2, 0.55 }); h("dash", new[] { 0.40, 0.22, 0.32, 0.65, 0.16, 0.06, 0.2, 0.7 }); h("dashpad", new[] { 0.42, 0.22, 0.34, 0.65, 0.20, 0.06, 0.2, 0.7 }); h("dashbox", new[] { 0.42, 0.22, 0.34, 0.65, 0.20, 0.06, 0.2, 0.7 }); h("mat", new[] { 0.32, 0.24, 0.42, 0.75, 0.06, 0.12, 0.1, 0.35 }); h("kick", new[] { 0.34, 0.20, 0.36, 0.60, 0.10, 0.09, 0.2, 0.4 }); h("spoke", new[] { 0.40, 0.14, 0.30, 0.4, 0.14, 0.01, 0, 0.6 }); h("knob", new[] { 0.42, 0.10, 0.30, 0.4, 0.2, 0.01, 0, 0.5 });
        Easel.AxF = Bird.AxF; Easel.AxR = Bird.AxR; Easel.HubY = Bird.HubY;
        // light on the shoulder over the fold, dark under it and where the side turns in below
        Easel.Bands = p => { if (p.y > Bird.Belt) return 0; double f = p.y - Bird.Ty(p.z); return 0.12 * Exp(-Pow((f - 0.012) / 0.016, 2)) - 0.10 * Exp(-Pow((f + 0.030) / 0.024, 2)) + 0.07 * Exp(-Pow((p.y - 0.660) / 0.050, 2)) - 0.16 * Exp(-Pow((p.y - 0.262) / 0.035, 2)); };
        Easel.Base = Base; Easel.Detail = Detail;
    }

    static readonly HashSet<string> side = new HashSet<string> { "fenderUp", "fenderLow", "quarterUp", "quarterLow", "quarterTop", "door" };

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; double y = p.y, w = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.004;
        switch (c.Name)
        {
            case "sillH": return Easel.Tone(Easel.Ramps["paint"], t - 0.10);
            case "noseBand": case "rearBand": return Easel.Tone(Band, t);
            case "dash": return y > 0.690 + w ? Easel.Tone(Black, t) : o;
            case "stack.b": case "stack.d": return Easel.Tone(Black, t);
        }
        return o;
    }
    const double Box0 = -0.600, Box1 = -0.110;

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(54, 34, 26), C(104, 62, 42), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.85 * k); }
    static V3 Slush(V3 p, V3 o, double lo, double hi, double k) { return Mix(o, Mix(C(70, 64, 59), C(132, 129, 125), Nz.F(p.z * 9, p.y * 9, p.x * 9, 4)), k * Sm(hi, lo, p.y + 0.14 * (Nz.F(p.z * 6 + 2, p.y * 6, p.x * 6, 4) - 0.5))); }
    /// <summary>A lens with fine ribs, a bright middle and frost in its lower corner.</summary>
    static V3 Lens(V3 p, double t, double low, double brk, V3 dark, V3 lit) { t -= Floor(t); V3 g = Mix(dark, lit, 0.35 + 0.65 * brk); g = g * (1 - 0.20 * Line(t - 0.5, 0.14, 0.10)); return Mix(g, C(208, 214, 219), 0.62 * Sm(0.62, 0.76, Nz.F(p.x * 13 + 8, p.y * 13, p.z * 13, 3) + 0.24 * low)); }
    const double St0 = 0.557, St1 = 0.579;      // the black strip along the sides

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0040, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); string n = c.Name;
        if (side.Contains(n))
        {
            if (n == "quarterTop") return Rust(p, o, 0.20);
            // the fold, the thin black strip, the line pressed in low between the wheels
            { double f = y - Bird.Ty(p.z) + 0.004; o = Mix(o, Tn("paint", 1.25), 0.40 * (0.3 + 0.7 * brk) * Line(f, 0.0030, s) * (z > -2.05 ? 1 : 0)); }
            { double k = Min(y - St0, St1 - y); o = Mix(o, o * 0.55, 0.6 * Line(k, 0.0035, 0.004)); V3 b = Mix(C(19, 19, 21), C(60, 61, 64), 0.45 * brk + 0.35 * Sm(0.570, 0.577, y)); o = Mix(o, b, Sm(-s, s, k)); }
            if (z > -1.05 && z < 1.00) { double yk = 0.346 + 0.016 * z; o = Mix(o, o * 0.55, 0.55 * Line(y - yk + 0.004, 0.0045, 0.004)); o = Mix(o, Tn("paint", 1.2), 0.35 * brk * Line(y - yk - 0.005, 0.0035, 0.003)); }
            if (n == "fenderLow" || n == "quarterLow")
            {
                double d = Poly(n == "fenderLow" ? archF : archR, z, y); if (y > 0.34 || d < 0.05) { o = Mix(o, o * 0.60, 0.6 * (1 - Sm(0.006, 0.024, d))); o = Mix(o, Tn("paint", 1.3), 0.45 * brk * Line(d - 0.0140, 0.0040, 0.003)); } o = Rust(p, o, n == "fenderLow" ? 0.65 * (1 - Sm(0.02, 0.09, d)) + 0.25 * Sm(0.34, 0.27, y) : 0.90 * (1 - Sm(0.02, 0.13, d)) + 0.30 * Sm(0.34, 0.27, y));
            }
            if (n == "quarterLow" && x > 0) { double e = Sqrt(Pow(z - Bird.CapZ, 2) + Pow(y - Bird.CapY, 2)) - Bird.CapR; o = Mix(o, o * 0.40, 0.75 * Line(e, 0.0028, s)); }
            if (n == "door")
            {
                double hz = -0.470, r = Sqrt(Pow(z - hz + 0.050, 2) + Pow(y - 0.690, 2)); o = Mix(o, o * 0.50, 0.6 * (1 - Sm(0.0, 0.014, Max(Abs(z - hz) - 0.082, Abs(y - 0.740) - 0.030)))); o = Mix(o, C(12, 13, 15), 1 - Sm(0.0105, 0.0125, r)); o = Mix(o, Easel.Tone(Alloy, 0.75), 1 - Sm(0.0080 - s, 0.0080 + s, r)); o = Mix(o, C(20, 20, 20), 0.9 * Rect(z - hz + 0.050, y - 0.690, -0.0012, 0.0012, -0.0045, 0.0045, s));
                { double k = Rect(z, y, -0.520, -0.430, 0.786, 0.802, s); o = Mix(o, C(15, 15, 17), 0.95 * k); double t = (z + 0.520) / 0.018; t -= Floor(t); o = Mix(o, C(120, 121, 122), 0.7 * k * Rect(t, y, 0.30, 0.70, 0.791, 0.797, 0.001)); } o = Rust(p, o, 0.50 * Sm(0.32, 0.24, y));
            }
            return Slush(p, o, 0.24, 0.40, 0.50);
        }
        switch (n)
        {
            // ---------------------------------------------------------- hood, cowl, roof
            case "hood": { double e = Cad.L(1.1, 0.185, 2.4, 0.165)(z); o = Mix(o, Tn("paint", 1.25), 0.40 * (0.3 + 0.7 * brk) * Line(ax - e, 0.007, 0.008)); o = Mix(o, o * 0.70, 0.40 * Line(ax - e - 0.024, 0.013, 0.012)); o = Rust(p, o, 0.45 * Sm(2.25, 2.40, z)); break; }
            case "lip": o = Rust(p, o, 0.5); break;
            case "cowl": { double t = x / 0.0200; t -= Floor(t); o = Mix(o, C(7, 7, 8), 0.85 * Line(t - 0.5, 0.24, 0.10) * In(ax, 0.03, 0.60, 0.004)); break; }
            case "roof": o = Mix(o, o * 0.55, 0.45 * Line(ax - 0.575, 0.004, 0.004)); o = Mix(o, C(112, 106, 94), 0.16 * Sm(0.56, 0.74, Nz.F(x * 5 + 2, z * 3.2, 5, 4))); break;
            case "quarterSide": { double k = near; o = Rust(p, o, 0.16); double b = Bird.Belt + 0.019; if (z > -1.22) o = Mix(o, Mix(C(16, 16, 18), C(46, 47, 50), 0.5 * brk), 0.95 * Sm(b + s, b - s, y)); if (y < 1.262) o = Mix(o, C(17, 17, 19), 0.95 * Sm(-0.592 - s, -0.592 + s, z)); break; }
            case "header": case "pillarF": case "rearF": case "rearL": o = Rust(p, o, 0.25); break;
            case "doorFrame": o = Mix(o, Tn("gasket", 1.3), 0.35 * brk * Line(near - 0.012, 0.003, 0.003)); break;
            case "hoodIn": { double d = Min(Abs((z - 1.70) * 0.72 - x * 0.62), Abs((z - 1.70) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.070)); o = Mix(o, o * 0.55, 0.75 * Line(k - 0.034, 0.010, 0.008)); o = Mix(o, Tn("hoodin", 0.55), 0.50 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("hoodin", 1.0), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            // ---------------------------------------------------------- lid of the trunk
            case "deck": case "quarterTop": o = Rust(p, o, 0.22); break;
            case "deckE": o = Rust(p, o, 0.16); break;
            case "deckB": o = Slush(new V3(p.z, p.y, p.x), o, 0.78, 0.92, 0.30); o = Rust(p, o, 0.40 * Sm(0.855, 0.820, y)); break;
            case "lidIn": { double k = Min(Abs(near - 0.06), Abs(ax - 0.28)); o = Mix(o, o * 0.50, 0.7 * Line(k - 0.032, 0.009, 0.008)); o = Mix(o, Tn("hoodin", 0.55), 0.5 * (1 - Sm(0.010, 0.026, k))); break; }
            case "bowlFloor": { double t = x / 0.045; t -= Floor(t); o = Mix(o, o * 0.7, 0.5 * Line(t - 0.5, 0.10, 0.10)); o = Rust(p, o, 0.30); break; }
            // ---------------------------------------------------------- front
            case "mouth": { V3 m = Mix(C(7, 7, 8), C(24, 25, 27), 0.5 * brk); o = Mix(m, C(178, 186, 194), 0.45 * Sm(0.68, 0.78, Nz.F(x * 7 + 11, y * 9, 4, 4) + 0.2 * Sm(0.62, 0.60, y))); break; }
            case "lampM": case "lamp":
            {
                double e = near - 0.004, r = Sqrt(Pow((ax - 0.530) * 0.75, 2) + Pow(y - 0.668, 2)), r2 = Sqrt(Pow((ax - 0.330) * 0.8, 2) + Pow(y - 0.655, 2)); V3 g = Lens(p, x / 0.0150, Sm(0.645, 0.61, y), Max(1 - Sm(0.03, 0.10, r), 0.8 * (1 - Sm(0.02, 0.06, r2))), C(96, 100, 101), C(220, 221, 213)); g = Mix(g, g * 0.55, 0.6 * Line(ax - 0.412, 0.0030, 0.003));
                o = Mix(C(12, 12, 13), g, Sm(-s, s, e)); break;
            }
            case "turn": case "turnS": { double e = near - 0.003; V3 g = Lens(p, y / 0.0130, Sm(0.645, 0.61, y), brk, C(158, 78, 22), C(222, 134, 50)); o = Mix(C(20, 14, 10), g, Sm(-s, s, e)); break; }
            case "noseTop": case "rearTop": o = Rust(p, o, 0.12); o = Mix(o, o * 0.62, 0.5 * Sm(0.010, 0.002, near)); break;
            case "noseBand": case "rearBand": { double e = Sm(0.004, 0.012, near); o = Mix(o, Easel.Tone(Band, 1.15), 0.35 * brk * Line(y - 0.580, 0.003, 0.003)); o = o * (0.85 + 0.15 * e); o = Mix(o, C(150, 158, 166), 0.16 * Sm(0.62, 0.74, Nz.F(p.x * 9 + p.z * 5, p.y * 9, 3, 3))); break; }
            case "noseLow":
            {
                if (z > 2.2) { double e = Max(Min(Min(ax - 0.244, 0.444 - ax), Min(y - 0.447, 0.508 - y)), Min(0.520 - ax, Min(y - 0.354, 0.390 - y))); o = Mix(o, o * 0.5, 0.7 * Line(e, 0.004, 0.004)); o = Mix(o, Mix(C(7, 7, 8), C(26, 27, 29), 0.5 * brk), Sm(-s, s, e)); double f = Min(Min(ax - 0.552, 0.676 - ax), Min(y - 0.354, 0.402 - y)); o = Mix(o, C(12, 12, 13), Sm(-0.006 - s, -0.006 + s, f)); o = Mix(o, Lens(p, x / 0.0120, Sm(0.38, 0.355, y), brk, C(100, 104, 104), C(208, 209, 200)), Sm(-s, s, f)); }
                { double f = Min(Min(z - 1.915, 2.125 - z), Min(y - 0.424, 0.478 - y)); if (ax > 0.78) { o = Mix(o, C(20, 14, 10), Sm(-0.004 - s, -0.004 + s, f)); o = Mix(o, Lens(p, z / 0.0130, Sm(0.45, 0.42, y), brk, C(158, 78, 22), C(222, 134, 50)), Sm(-s, s, f)); } } o = Slush(p, o, 0.27, 0.40, 0.45); break;
            }
            case "rearLow": { double e = Min(Min(ax - 0.180, 0.640 - ax), Min(y - 0.352, 0.376 - y)); if (z < -2.35) { o = Mix(o, o * 0.5, 0.7 * Line(e, 0.004, 0.004)); o = Mix(o, C(10, 10, 11), Sm(-s, s, e)); } double f = Min(Min(-1.960 - z, z + 2.120), Min(y - 0.440, 0.486 - y)); if (ax > 0.78) { o = Mix(o, C(18, 10, 9), Sm(-0.004 - s, -0.004 + s, f)); o = Mix(o, Lens(p, z / 0.0130, Sm(0.46, 0.44, y), brk, Tn("tail", 0.62), Tn("tail", 1.12)), Sm(-s, s, f)); } o = Slush(p, o, 0.34, 0.46, 0.50); break; }
            // ---------------------------------------------------------- back
            case "plateR.b": { double u = x / 0.300 + 0.5, v = (y - 0.629) / 0.150; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(40, 52, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 12, 0.018)); o = Mix(o, C(52, 62, 88), 0.75 * Line(Min(Min(u, 1 - u) * 2.0, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); break; }
            case "tailM": o = Mix(o, o * 0.5, 0.5 * Sm(0.02, 0.0, near)); break;
            case "tail":
            {
                bool outer = ax > 0.6585; double e = Min(Min(y - 0.6505, 0.8015 - y), outer ? ax - 0.6620 : Min(ax - 0.1850, 0.6550 - ax)); bool clear = ax < 0.2360; if (!outer) e = Min(e, Abs(ax - 0.2370) - 0.0022);
                V3 g = clear ? Lens(p, x / 0.0140, Sm(0.70, 0.66, y), brk, C(136, 134, 128), C(204, 202, 192)) : Lens(p, y / 0.0150, Sm(0.69, 0.655, y), brk, Tn("tail", 0.62), Tn("tail", 1.12)); g = Mix(g, g * 0.45, 0.8 * Line(y - 0.726, 0.0030, s)); o = Mix(Mix(C(14, 10, 10), C(40, 24, 22), 0.4 * brk), g, Sm(-s, s, e)); break;
            }
            case "sillH": case "cornerT": o = Rust(p, o, 0.25); break;
            case "fuel": { double e = near; o = Mix(o, o * 0.7, 0.5 * Line(e - 0.003, 0.003, 0.003)); break; }
            case "neck": { double r = q.Len; o = r < 0.034 ? Mix(o, Tn("dark", 1.2), 0.6) : Mix(o, C(20, 20, 21), 0.6); if (r < 0.030) o = Mix(o, C(120, 120, 118), 0.5 * Line(q.x, 0.004, 0.002)); break; }
            // ---------------------------------------------------------- the wheel: a low tyre, a silver cast wheel with five broad blades that lean one way
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 6, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.004 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5; const double R1 = 0.2130;
                if (r > R1)
                {
                    o = Mix(o, Tn("rubber", 1.05), 0.50 * Exp(-Pow((rr - 0.252) / 0.014, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.228, 0.0026, 0.003)); o = Mix(o, C(9, 9, 10), 0.75 * Line(rr - 0.282, 0.0030, 0.003)); double t = a / (2 * PI) * 48; t -= Floor(t); o = Mix(o, C(8, 8, 9), 0.8 * Line(t - 0.5, 0.11, 0.05) * Sm(0.288, 0.296, r)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.008, r - R1)));
                    double edge = Sm(0.272, 0.306, rr + 0.060 * (u - 0.5) + 0.016 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.22, 0.27, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.86 * edge, 0.70 * dots));
                }
                else
                {
                    double h = (a + 7.0 * (r - 0.145)) / (2 * PI) * 5; h -= Floor(h); double off = (h - 0.5) * 2 * PI * r / 5, hole = 1 - Pow(Pow(Abs(off) / (0.016 + 0.110 * (r - 0.090)), 3) + Pow(Abs(r - 0.1490) / 0.0430, 3), 1 / 3.0); hole *= 0.024; double sh = 0.62 + 0.42 * Exp(-Pow((rr - 0.2050) / 0.0045, 2)) - 0.40 * Exp(-Pow((rr - 0.1965) / 0.0040, 2)) + 0.12 * Cos(a * 2 + 0.6) + 0.20 * m + 0.26 * (r > 0.092 ? Cos(2 * PI * (h - 0.18)) : 0);
                    o = Easel.Tone(Alloy, sh); o = Mix(o, Easel.Tone(Alloy, 1.25), 0.60 * brk * Line(hole + 0.0030, 0.0022, s)); o = Mix(o, Mix(C(9, 9, 10), C(36, 34, 33), 0.5 * brk * Sm(0.010, 0.0, hole)), Sm(-s, s, hole));
                    if (r < 0.088) { double t2 = 0.70 + 0.30 * Exp(-Pow((r - 0.082) / 0.005, 2)) + 0.18 * m + 0.10 * Cos(a * 2 + 0.9); o = Easel.Tone(Alloy, t2); o = Mix(o, C(20, 20, 21), 0.8 * Line(r - 0.0880, 0.0024, s)); o = Mix(o, Easel.Tone(Alloy, 0.35), 0.55 * Line(r - 0.030, 0.0024, s)); }
                    o = Mix(o, C(74, 62, 52), 0.40 * Sm(0.54, 0.70, Nz.F(q.x * 16 + 7, q.y * 16, 5, 4))); o = Mix(o, C(190, 199, 207), 0.62 * Sm(0.66, 0.74, Nz.F(q.x * 9 + 1, q.y * 9, 12, 4) + 0.12 * (f - 0.5) + 0.10 * Sm(0.02, -0.12, q.y)));
                }
                break;
            }
            case "tread":
            {
                double a = Atan2(p.y, p.z) / (2 * PI) * 44, w = p.x / 0.092, t = a + 0.22 * Sin(w * 5.2), f = Nz.F(p.y * 60, p.z * 60, p.x * 60, 2); t -= Floor(t); double g = Abs(w) > 0.45 ? Line(t - 0.5, 0.12, 0.05) : 0; g = Max(g, Max(Line(Abs(w) - 0.45, 0.05, 0.04), 0.9 * Line(w, 0.05, 0.04))); o = Mix(o, C(7, 7, 8), 0.88 * g); o = Mix(o, Mix(C(150, 160, 170), C(204, 211, 218), f), 0.80 * g * Sm(0.44, 0.60, Nz.F(p.y * 5 + 2, p.z * 5, p.x * 12, 3)) + 0.35 * Sm(0.62, 0.72, f)); break;
            }
            case "wheelIn": return CadArt.Detail(c, i, o);
            case "mirrorB.b": { V3 g = Mix(C(66, 76, 88), C(158, 170, 182), Sm(-0.05, 0.05, (y - 0.930) + 0.4 * (ax - 0.925) + 0.05 * (brk - 0.5))); o = Mix(Tn("dark", 0.35), g, Sm(0.006, 0.009, near)); break; }
            case "mirrorIn.b": { V3 g = Mix(C(66, 74, 84), C(150, 160, 170), Sm(-0.05, 0.05, (y - 1.240) + 0.3 * x)); o = Mix(Tn("dark", 0.35), g, Sm(0.005, 0.008, near)); break; }
            // ---------------------------------------------------------- cabin
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"); V3 nn = c.N[i]; if (back && front && nn.z < -0.3) { o = Mix(o, o * 0.50, 0.70 * Line(p.y - 0.62, 0.005, 0.004)); break; } if (back && !front && nn.z < -0.3) { o = Easel.Tone(Easel.Ramps["mat"], 0.55 + 0.2 * (brk - 0.5)); break; }
                double cx = front ? 0.360 : back ? 0.335 : 0.275, hw = front ? 0.150 : back ? 0.265 : 0.215, w = back ? p.y : p.z, w0 = back ? front ? 0.540 : 0.545 : front ? -0.27 : -0.985, w1 = back ? front ? 0.915 : 0.835 : front ? 0.150 : -0.665, dx = ax - cx, e = Min(hw - Abs(dx), Min(w - w0, w1 - w));
                // cloth with a weave in the middle, smooth bolsters with a seam, cross seams
                if (e > 0) { o = o * (0.90 + 0.30 * Nz.F(p.x * 90, p.y * 90, p.z * 90, 2)); o = Mix(o, C(150, 151, 153), 0.22 * brk); double t = (w - w0) / 0.105; t -= Floor(t); o = Mix(o, o * 0.45, 0.75 * Line(t < 0.5 ? t : t - 1, 0.030, 0.022)); o = Mix(o, Tn("seat", 1.3), 0.35 * brk * Line((t < 0.5 ? t : t - 1) - 0.06, 0.025, 0.02)); }
                o = Mix(o, o * 0.38, 0.80 * Line(e, 0.0040, 0.003)); o = Mix(o, Tn("seat", 1.35), 0.40 * brk * Line(e + 0.010, 0.0034, 0.002)); break;
            }
            case "ceiling": o = Mix(o, C(96, 90, 78), 0.28 * Sm(0.56, 0.74, Nz.F(x * 4, z * 4, 5, 4))); break;
            case "shelf": { double e = 1 - Sqrt(Pow((ax - 0.420) / 0.130, 2) + Pow((z + 1.440) / 0.075, 2)), t = x / 0.0095; t -= Floor(t); o = Mix(o, Mix(C(12, 12, 13), C(36, 37, 39), Line(t - 0.5, 0.2, 0.1)), Sm(-0.02, 0.02, e)); break; }
            case "sideIn": case "headerR": o = Mix(o, C(96, 90, 78), 0.22 * Sm(0.56, 0.74, Nz.F(p.x * 5 + p.z * 4, y * 3, 5, 4))); break;
            case "floor": { o = o * (0.80 + 0.40 * Nz.F(p.x * 70, p.y * 70, p.z * 70, 2)); if (n == "floor") { double t = x / 0.030; t -= Floor(t); double k = Rect(ax, z, 0.170, 0.580, 0.16, 0.66, 0.005); o = Mix(o, Mix(C(18, 18, 20), C(40, 41, 43), Line(t - 0.5, 0.28, 0.08)), 0.85 * k); } o = Mix(o, C(122, 125, 129), 0.30 * Sm(0.60, 0.74, Nz.F(x * 9, y * 9, z * 9, 4))); break; }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "brow.f": break;
            case "dashTop": { double k = Rect(ax, z, 0.080, 0.520, 0.640, 0.690, s), t = x / 0.0155; t -= Floor(t); o = Mix(o, Mix(C(8, 8, 9), Tn("dashpad", 0.8), Line(t - 0.5, 0.20, 0.10)), 0.85 * k); break; }
            case "glove": { double k = Min(Min(x - Bird.GlX0, Bird.GlX1 - x), Min(y - Bird.GlY0, Bird.GlY1 - y)); o = Mix(o, C(9, 13, 19), 0.75 * (1 - Sm(0.0015, 0.0045, k))); o = Mix(o, Tn("dash", 1.35), 0.5 * brk * Line(k - 0.0085, 0.0024, s)); o = Mix(o, C(12, 13, 15), 0.9 * Rect(x, y, 0.385, 0.445, 0.776, 0.796, s)); o = Mix(o, Easel.Tone(Grey, 0.7), 0.8 * Rect(x, y, 0.392, 0.438, 0.786, 0.7915, s)); break; }
            case "card":
            {
                // a dark hollow for the opener, a cloth field, a pocket with the loudspeaker
                double e = Min(Min(0.46 - z, z + 0.50), Min(y - 0.655, 0.800 - y)); if (y > 0.835) { o = Mix(o, o * 0.4, 0.7 * Line(y - 0.845, 0.004, 0.003)); break; } if (e > 0) o = Mix(o * (0.90 + 0.30 * Nz.F(p.y * 90, p.z * 90, 3, 2)), C(150, 151, 153), 0.20 * brk); o = Mix(o, o * 0.38, 0.80 * Line(e, 0.0040, 0.003)); o = Mix(o, Tn("card", 1.35), 0.40 * brk * Line(e + 0.009, 0.0030, 0.002));
                double f = Min(Min(0.46 - z, z + 0.46), Min(y - 0.315, 0.470 - y)); o = Mix(o, o * 0.42, 0.75 * Line(f, 0.0040, 0.003)); { double r = Sqrt(Pow(z - 0.36, 2) + Pow(y - 0.392, 2)), t = y / 0.0085; t -= Floor(t); o = Mix(o, Mix(C(13, 14, 16), C(38, 40, 44), Line(t - 0.5, 0.2, 0.1)), 1 - Sm(0.060 - s, 0.060 + s, r)); } o = Mix(o, C(120, 116, 110), 0.28 * Sm(0.42, 0.30, y) * Sm(0.50, 0.70, Nz.F(z * 8, y * 8, 5, 4))); break;
            }
            case "trimR": case "trimF": { o = Mix(o, o * 0.45, 0.65 * Line(y - 0.800, 0.0036, 0.003) * (z > -1.60 ? 1 : 0)); break; }
            case "armrest.u": o = Mix(o, o * 0.45, 0.7 * Line(near - 0.012, 0.0028, 0.003)); break;
            case "stack.b": o = Stack(x, p.y, s, brk, o); break;
            case "hub.f": { o = Mix(o, C(7, 7, 8), 0.7 * Line(near - 0.012, 0.0026, s)); double e = 1 - Sqrt(Pow(q.x / 0.022, 2) + Pow(q.y / 0.011, 2)); o = Mix(o, Easel.Tone(Grey, 0.75), 0.75 * Line(e, 0.10, 0.06)); break; }
            case "ring": o = o * (0.88 + 0.24 * Nz.F(p.x * 90, p.y * 90, p.z * 90, 2)); break;
            case "spoke": o = Mix(o, C(7, 7, 8), 0.7 * Line(near - 0.010, 0.0022, s)); break;
            case "support": o = Mix(o, o * 0.4, 0.6 * Line(ax - 0.36, 0.006, 0.005)); break;
        }
        if (n.StartsWith("brake.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.8 + p.z * 0.6) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        return o;
    }
    static readonly List<V2> archF = Arch(Bird.arF), archR = Arch(Bird.arR);
    static List<V2> Arch(V2[] a) { var l = new List<V2>(); foreach (V2 p in a) if (p.y > 0.250) l.Add(p); return l; }

    static V3 Vent(V3 o, double x, double y, double x0, double x1, double y0, double y1, double s) { double k = Rect(x, y, x0, x1, y0, y1, s), t = (y - y0) / 0.0140, u = (x - x0) / ((x1 - x0) / 3.0); t -= Floor(t); u -= Floor(u); o = Mix(o, C(10, 12, 16), 0.85 * Rect(x, y, x0 - 0.004, x1 + 0.004, y0 - 0.004, y1 + 0.004, 0.002)); V3 g = Mix(C(7, 8, 10), Tn("dash", 0.85), Line(t - 0.5, 0.19, 0.10)); g = Mix(g, Tn("dash", 0.95), 0.8 * Line(u - 0.5, 0.07, 0.05)); return Mix(o, g, k); }
    static V3 Knob(V3 o, double x, double y, double cx, double cy, double R, double turn, double s) { double dx = x - cx, dy = y - cy, r = Sqrt(dx * dx + dy * dy), a = turn * PI / 180; o = Mix(o, C(9, 9, 10), 1 - Sm(R + 0.004 - s, R + 0.004 + s, r)); double t = Atan2(dx, dy) * 180 / PI / 30; t = Abs(t - Round(t)); o = Mix(o, C(196, 196, 190), 0.75 * Line(t, 0.06, 0.05) * In(r, R * 1.06, R * 1.22, 0.0006) * (dy > -R * 0.6 ? 1 : 0)); o = Mix(o, Easel.Tone(Black, 0.62), 1 - Sm(R * 0.80 - s, R * 0.80 + s, r)); o = Mix(o, Easel.Tone(Black, 1.0), 0.9 * Line(dx * Cos(a) - dy * Sin(a), R * 0.16, s) * (r < R * 0.78 ? 1 : 0)); return Mix(o, C(210, 210, 204), Line(dx * Cos(a) - dy * Sin(a), 0.0009, s) * (r < R * 0.76 && dx * Sin(a) + dy * Cos(a) > R * 0.2 ? 1 : 0)); }
    public const double SwY = 0.7110; public static readonly double[] SwX = { -0.0620, 0.0040, 0.0700 };
    /// <summary>The dashboard: a black pad above, the black box with the gauges, blue vents and the black plate of the heater beside it, the glovebox.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        if (y > 0.868) return Mix(o, C(6, 7, 9), 0.7 * Line(y - 0.872, 0.0036, 0.003)); bool box = x > Box0 && x < Box1 && y > 0.690;
        if (box)
        {
            double k = Min(Min(x - Bird.PlX0, Bird.PlX1 - x), Min(y - Bird.PlY0, Bird.PlY1 - y)) + 0.007; o = Mix(o, o * 0.45, 0.7 * Sm(-0.012, 0.0, k)); o = Mix(o, C(9, 9, 10), Sm(-s, s, k)); o = Mix(o, C(6, 7, 9), 0.8 * Line(Min(Min(x - Box0, Box1 - x), y - 0.690), 0.0034, 0.003));
            // two blocks of keys beside the gauges, a hollow below on each side
            foreach (double e in new[] { -0.5680, -0.1450 }) { double g = (y - 0.768) / 0.040; if (g > 0 && g < 2) { g -= Floor(g); o = Mix(o, C(10, 10, 11), 0.9 * Rect(x, g, e - 0.022, e + 0.022, 0.03, 0.97, s)); double r = Rect(x, g, e - 0.018, e + 0.018, 0.14, 0.86, s); o = Mix(o, Easel.Tone(Black, 0.70 + 0.3 * (brk - 0.5)), r); double dx = (x - e) / 0.006, dy = g / 0.15; dx -= Floor(dx); dy -= Floor(dy); o = Mix(o, C(24, 25, 27), 0.5 * r * (Pow(dx - 0.5, 2) + Pow(dy - 0.5, 2) < 0.08 ? 1 : 0)); } }
            foreach (double[] e in new[] { new[] { -0.570, -0.440 }, new[] { -0.262, -0.200 } }) o = Mix(o, C(13, 14, 15), 0.85 * Rect(x, y, e[0], e[1], 0.698, 0.718, 0.003)); o = Mix(o, Easel.Tone(Grey, 0.55), 0.8 * Rect(x, y, -0.530, -0.480, 0.703, 0.713, s)); return o;
        }
        if (y < 0.690) { o = Mix(o, C(9, 9, 11), 0.7 * Line(y - 0.688, 0.0036, 0.003)); return o; }
        // the hollow behind the lid of the glovebox
        { double k = Min(Min(x - Bird.GlX0 - 0.010, Bird.GlX1 - 0.010 - x), Min(y - Bird.GlY0 - 0.010, Bird.GlY1 - 0.010 - y)); if (k > -0.004) { o = Mix(o, o * 0.45, 0.8 * (1 - Sm(0, 0.004, Abs(k)))); o = Mix(o, Mix(C(9, 10, 12), C(22, 24, 28), Sm(0.76, 0.71, y)), Sm(-s, s, k)); } }
        o = Vent(o, x, y, -0.700, -0.618, 0.800, 0.856, s); o = Vent(o, x, y, 0.645, 0.720, 0.800, 0.856, s); if (x > 0.130) { o = Mix(o, o * 0.5, 0.6 * Line(y - 0.826, 0.003, 0.003) * (x < 0.64 ? 1 : 0)); return o; } if (x < Box0) return o;
        // the middle: two vents, the plate of the heater with its turning knobs and the keys
        o = Vent(o, x, y, -0.088, 0.002, 0.812, 0.862, s); o = Vent(o, x, y, 0.014, 0.104, 0.812, 0.862, s); { double k = Min(Min(x + 0.098, 0.112 - x), Min(y - 0.682, 0.800 - y)); o = Mix(o, o * 0.5, 0.6 * Line(k, 0.003, 0.003)); o = Mix(o, Easel.Tone(Black, 0.50 + 0.25 * (brk - 0.5)), Sm(-s, s, k)); }
        o = Knob(o, x, y, -0.0580, 0.7650, 0.0215, -40, s); o = Knob(o, x, y, 0.0070, 0.7650, 0.0215, 20, s); o = Knob(o, x, y, 0.0720, 0.7650, 0.0215, 70, s); foreach (double e in SwX) o = Mix(o, C(7, 7, 8), 0.95 * Rect(x, y, e - 0.0195, e + 0.0195, SwY - 0.0195, SwY + 0.0195, s)); return o;
    }
    /// <summary>Under it the radio and an open pocket.</summary>
    static V3 Stack(double x, double y, double s, double brk, V3 o)
    {
        { double k = Rect(x, y, -0.100, 0.100, 0.545, 0.610, s); o = Mix(o, C(9, 9, 10), 0.7 * Rect(x, y, -0.104, 0.104, 0.541, 0.614, s)); o = Mix(o, Easel.Tone(Grey, 0.32 + 0.3 * (brk - 0.5)), 0.9 * k); if (k > 0.3) { o = Mix(o, Mix(C(20, 34, 32), C(44, 74, 66), brk), Rect(x, y, -0.045, 0.045, 0.583, 0.602, s)); double g = (x + 0.055) / 0.0220; if (g > 0 && g < 5) { g -= Floor(g); o = Mix(o, Easel.Tone(Grey, 0.95), 0.9 * Rect(g, y, 0.12, 0.88, 0.553, 0.567, 0.0015)); } foreach (double e in new[] { -0.078, 0.078 }) o = Knob(o, x, y, e, 0.578, 0.0125, 0, s); } }
        o = Mix(o, C(7, 7, 8), 0.9 * Rect(x, y, -0.094, 0.094, 0.455, 0.520, 0.003)); return o;
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(214, 214, 208), dim = C(128, 129, 126), red = C(212, 74, 38), yellow = C(214, 178, 52);
    /// <summary>The needles turn around the middle of their dials: this far to each side.</summary>
    public const double Reach = 118, ReachFuel = 52;
    static int DialTop => Unit.Of(240, 140); static int DialStep => Unit.Of(40, 20);
    static V3 Dial(int which, double x, double y, double R, double soft)
    {
        double r = Sqrt(x * x + y * y), a = Atan2(x, y) * 180 / PI; V3 o = Mix(C(17, 17, 18), C(12, 12, 13), Sm(0.2, 1.0, r / R));
        Action<double, int, double, double, double, V3> tick = (reach, parts, r0, r1, half, col) => { double k = Max(0, Min(parts, Round((a + reach) / (2 * reach) * parts))), at = (-reach + 2 * reach * k / parts) * PI / 180, d = Abs(x * Cos(at) - y * Sin(at)); if (x * Sin(at) + y * Cos(at) > 0) o = Mix(o, col, (1 - Sm(half - soft, half + soft, d)) * In(r, r0 * R, r1 * R, soft)); };
        if (which == 0 || which >= 4)
        {
            tick(ReachFuel, 8, 0.74, 0.90, 0.0004, dim); tick(ReachFuel, 2, 0.62, 0.90, 0.0008, ink); string le = which == 0 ? "E" : which == 6 ? "C" : "L", ri = which == 0 ? "F" : "H"; bool hot = which == 6; o = Mix(o, hot ? dim : red, Mid(le, x + 0.0120, y + 0.0020, 0.0052, 0.0008, soft)); o = Mix(o, hot ? red : ink, Mid(ri, x - 0.0120, y + 0.0020, 0.0052, 0.0008, soft)); o = Mix(o, dim, Mid(which == 0 ? "FUEL" : which == 4 ? "OIL" : which == 5 ? "VOLT" : "TEMP", x, y + 0.0118, 0.0040, 0.0006, soft));
            if (which != 0) { double b = (which == 5 ? 6 : which == 4 ? -8 : -20) * PI / 180, d = Abs(x * Cos(b) - y * Sin(b)); o = Mix(o, C(222, 120, 48), (x * Sin(b) + y * Cos(b) > 0 ? 1 : 0) * (1 - Sm(0.0006 - soft, 0.0006 + soft, d)) * In(r, 0, 0.74 * R, soft)); o = Mix(o, C(30, 30, 31), 1 - Sm(0.0026 - soft, 0.0026 + soft, r)); }
            return o;
        }
        if (which == 1)
        {
            tick(Reach, DialTop / DialStep * 4, 0.88, 0.96, 0.0004, dim); tick(Reach, DialTop / DialStep * 2, 0.84, 0.96, 0.0007, ink); tick(Reach, DialTop / DialStep, 0.80, 0.96, 0.0012, ink); for (int i = 0; i <= DialTop; i += DialStep) { double b = (-Reach + 2 * Reach * i / (double)DialTop) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - 0.0300 * Sin(b), y - 0.0310 * Cos(b) + 0.0035, 0.0070, 0.0010, soft)); }
            double bx = Rect(x, y, -0.0140, 0.0140, -0.0285, -0.0195, soft); o = Mix(o, dim, bx); o = Mix(o, C(9, 9, 10), Rect(x, y, -0.0134, 0.0134, -0.0279, -0.0201, soft)); string n = "096413"; for (int i = 0; i < 6; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.0105 - 0.0042 * i, y + 0.0264, 0.0047, 0.0007, soft)); return Mix(o, dim, Mid(Unit.Name, x, y - 0.0115, 0.0048, 0.0007, soft));
        }
        if (which == 2)
        {
            tick(Reach, 28, 0.88, 0.96, 0.0005, dim); tick(Reach, 14, 0.84, 0.96, 0.0008, ink); tick(Reach, 7, 0.80, 0.96, 0.0013, ink); if (a > Reach * (2 * 5.0 / 7 - 1) && a < Reach + 1) o = Mix(o, a > Reach * (2 * 5.9 / 7 - 1) ? red : yellow, In(r, 0.900 * R, 0.965 * R, soft)); for (int i = 0; i <= 7; i++) { double b = (-Reach + 2 * Reach * i / 7.0) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - 0.0300 * Sin(b), y - 0.0300 * Cos(b) + 0.0038, 0.0076, 0.0011, soft)); } o = Mix(o, dim, Mid("RPM", x, y - 0.0135, 0.0046, 0.0007, soft)); return Mix(o, dim, Mid("X1000", x, y - 0.0070, 0.0036, 0.0006, soft));
        }
        { double an = Atan2(x, y) / (2 * PI) * 12, d = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0011 : 0.0006; o = Mix(o, ink, (1 - Sm(hw - soft, hw + soft, d)) * In(r, (q ? 0.68 : 0.78) * R, 0.92 * R, soft)); } return o;
    }
    static V3 Panel(double x, double y, double soft)
    {
        double[][] all = { new[] { Bird.FuelX, Bird.FuelY, Bird.SmallR }, new[] { Bird.SpdX, Bird.BigY, Bird.BigR }, new[] { Bird.RevX, Bird.BigY, Bird.BigR }, new[] { Bird.ClockX, Bird.ClockY, Bird.ClockR }, new[] { Bird.FuelX, Bird.OilY, Bird.SmallR }, new[] { Bird.VoltX, Bird.OilY, Bird.SmallR }, new[] { Bird.VoltX, Bird.FuelY, Bird.SmallR } };
        for (int k = 0; k < 7; k++) { double dx = x - all[k][0], dy = y - all[k][1]; if (dx * dx + dy * dy < all[k][2] * all[k][2]) return Dial(k, dx, dy, all[k][2], soft); }
        V3 o = C(14, 14, 15); foreach (double e in new[] { -0.4845, -0.3900, -0.3200, -0.2255 }) o = Mix(o, C(5, 5, 6), 1 - Sm(0.0007 - soft, 0.0007 + soft, Abs(x - e))); double gx = Bird.ClockX, gy = Bird.GearY; o = Mix(o, dim, Rect(x, y, gx - 0.0170, gx + 0.0170, gy - 0.0165, gy + 0.0165, soft)); o = Mix(o, C(9, 9, 10), Rect(x, y, gx - 0.0161, gx + 0.0161, gy - 0.0156, gy + 0.0156, soft)); return o;
    }
    static byte[] Gauges()
    {
        int w = Bird.DashW, h = Bird.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 14; o[i + 3] = 255; } double q = 1 / Bird.DashDpm; const int S = 2; int ph = (int)Round((Bird.PlY1 - Bird.PlY0) * Bird.DashDpm);
        Parallel.For(0, Min(h, ph + 2), j => { for (int i = 0; i < w; i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = Bird.PlX0 + (i + (a % S + 0.5) / S) * q, y = Bird.PlY1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0005; c = c + Panel(x + wb, y - wb, 0.00025); } c = c * (1.0 / (S * S)); double n = Nz.F(i * 0.05, j * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.12 * Sm(0.55, 0.78, n)); int k = (j * w + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } });
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 61); Easel.PngA(Path.Combine(folder, "bird_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "bird_lore_dash.png"), Bird.DashW, Bird.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "bird_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}