using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static System.Math;
using static CadArt;

/// <summary>
/// The paint of the simple off-roader of 1970: worn orange with a white band and a strip of old wood along the sides, a white hard top, dull chrome in front,
/// steel wheels with a ring of slots; inside black with an orange dashboard and seats with a check. Everything small is drawn here. Metres of the model.
/// </summary>
static class BrzArt
{
    static readonly V3[] White = Easel.R(82, 82, 79, 134, 133, 128, 180, 178, 171, 214, 213, 207), Wood = Easel.R(26, 18, 14, 52, 36, 27, 82, 60, 45, 124, 98, 78), Black = Easel.R(10, 10, 11, 23, 23, 25, 42, 42, 45, 84, 85, 88), Alloy = Easel.R(56, 56, 58, 102, 102, 103, 148, 148, 147, 188, 188, 186), Amber = Easel.R(86, 40, 12, 152, 78, 24, 200, 118, 44, 224, 168, 106);

    static void Colours()
    {
        Action<string, double[]> a = (n, v) => Easel.Ramps[n] = Easel.R(v);
        double[] orange = { 66, 30, 14, 128, 60, 25, 176, 92, 40, 204, 146, 102 }, black = { 12, 12, 13, 26, 26, 28, 46, 46, 49, 86, 87, 90 };
        a("paint", orange); a("trunkface", orange); a("hoodin", new double[] { 44, 21, 12, 88, 43, 21, 126, 68, 34, 160, 112, 80 }); a("gatein", new double[] { 52, 25, 13, 102, 50, 23, 146, 78, 37, 180, 126, 90 });
        a("roof", new double[] { 80, 81, 79, 132, 132, 128, 176, 175, 169, 212, 212, 207 }); a("roofin", new double[] { 62, 62, 60, 106, 105, 101, 144, 142, 136, 180, 178, 172 }); a("gasket", new double[] { 9, 9, 10, 20, 20, 21, 36, 36, 38, 66, 67, 70 }); a("bezel", new double[] { 10, 10, 11, 23, 23, 25, 42, 42, 45, 90, 92, 95 });
        a("seat", black); a("vinyl", black); a("card", new double[] { 11, 11, 12, 24, 24, 26, 43, 43, 46, 82, 83, 86 }); a("dash", orange); a("dashpad", new double[] { 11, 11, 12, 24, 24, 25, 44, 44, 46, 88, 88, 90 }); a("mat", new double[] { 11, 11, 11, 24, 23, 23, 42, 40, 39, 82, 78, 74 }); a("kick", black);
        a("wheelrim", new double[] { 11, 11, 12, 26, 26, 28, 48, 48, 51, 92, 93, 96 }); a("spoke", new double[] { 14, 14, 15, 32, 32, 34, 58, 58, 61, 108, 109, 112 }); a("knob", new double[] { 12, 12, 13, 30, 30, 32, 58, 58, 61, 120, 121, 124 }); a("cap", new double[] { 14, 14, 15, 32, 32, 34, 56, 56, 58, 96, 97, 98 });
        Action<string, double[]> h = (n, v) => Easel.how[n] = v;
        h("paint", new[] { 0.36, 0.22, 0.36, 0.60, 0.16, 0.15, 0.30, 0.70 }); h("trunkface", new[] { 0.36, 0.20, 0.36, 0.65, 0.14, 0.08, 0.3, 0.65 }); h("hoodin", new[] { 0.28, 0.20, 0.38, 0.40, 0, 0.09, 0.3, 0.6 }); h("gatein", new[] { 0.30, 0.22, 0.38, 0.60, 0.10, 0.09, 0.3, 0.6 }); h("roof", new[] { 0.44, 0.16, 0.32, 0.50, 0.12, 0.12, 0.25, 0.60 });
        h("roofin", new[] { 0.34, 0.20, 0.34, 0.60, 0.0, 0.12, 0.2, 0.4 }); h("gasket", new[] { 0.34, 0.10, 0.34, 0.4, 0.1, 0.02, 0, 0.45 }); h("bezel", new[] { 0.32, 0.16, 0.34, 0.6, 0, 0.03, 0, 0.3 }); h("seat", new[] { 0.32, 0.24, 0.32, 0.65, 0.18, 0.09, 0.2, 0.6 }); h("vinyl", new[] { 0.32, 0.22, 0.34, 0.65, 0.16, 0.09, 0.2, 0.6 });
        h("card", new[] { 0.32, 0.22, 0.34, 0.60, 0.12, 0.09, 0.2, 0.55 }); h("dash", new[] { 0.34, 0.24, 0.32, 0.70, 0.16, 0.06, 0.2, 0.75 }); h("dashpad", new[] { 0.32, 0.22, 0.34, 0.65, 0.20, 0.06, 0.2, 0.7 }); h("mat", new[] { 0.28, 0.24, 0.44, 0.75, 0.06, 0.12, 0.1, 0.35 }); h("kick", new[] { 0.30, 0.20, 0.36, 0.60, 0.10, 0.09, 0.2, 0.4 }); h("spoke", new[] { 0.40, 0.14, 0.30, 0.4, 0.14, 0.01, 0, 0.6 }); h("knob", new[] { 0.42, 0.10, 0.30, 0.4, 0.2, 0.01, 0, 0.5 });
        Easel.AxF = Brz.AxF; Easel.AxR = Brz.AxR; Easel.HubY = Brz.HubY;
        // light on the shoulder, dark under the trim and where the side turns in below
        Easel.Bands = p => p.y > Brz.Belt ? 0 : 0.12 * Exp(-Pow((p.y - 1.262) / 0.030, 2)) - 0.08 * Exp(-Pow((p.y - 1.205) / 0.022, 2)) + 0.05 * Exp(-Pow((p.y - 0.98) / 0.07, 2)) - 0.16 * Exp(-Pow((p.y - 0.560) / 0.035, 2));
        Easel.Base = Base; Easel.Detail = Detail;
    }

    static V3 Grain(V3 p, double t) { return Easel.Tone(Wood, t + 0.10 + 0.70 * (Nz.F(p.z * 4 + 3, p.y * 90, p.x * 4 + 2, 4) - 0.5)); }
    static readonly HashSet<string> side = new HashSet<string> { "fenderUp", "fenderLow", "quarterUp", "quarterLow", "door", "cornerUp", "cornerLow", "chinS" };

    static V3 Base(Easel.Can c, int i, double t, V3 o)
    {
        V3 p = c.P[i]; double y = p.y, w = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.004;
        if (side.Contains(c.Name)) { y += w; double z = Max(-2.33, Min(1.985, p.z)); return y > Brz.Ty(z) ? o : y > Brz.Tu(z) ? Easel.Tone(White, t + 0.04) : y > Brz.Tl(z) ? Grain(p, t) : o; }
        switch (c.Name)
        {
            case "gate": y += w; return y > 1.160 ? o : y > 0.982 || y < 0.896 && y > 0.812 ? Easel.Tone(White, t + 0.04) : y > 0.896 ? Grain(new V3(p.z, p.y, p.x), t) : o;
            case "jamb": case "sillR": case "gateTop": case "gateLow": case "gateSide": return Easel.Tone(Easel.Ramps["paint"], t - 0.12);
            case "card": return p.y > 1.170 + w ? Easel.Tone(Easel.Ramps["paint"], t) : o;
            case "dash": return p.y > 1.318 || p.y < 1.104 ? Easel.Tone(Easel.Ramps["dashpad"], t) : o;
            case "gloveIn": return o;
        }
        return o;
    }

    static V3 Rust(V3 p, V3 o, double many) { if (many <= 0) return o; double k = Sm(0.80 - 0.30 * many, 0.85 - 0.30 * many, Nz.F(p.x * 9 + 4, p.y * 16, p.z * 16, 4)); return k <= 0 ? o : Mix(o, Mix(C(54, 34, 26), C(104, 62, 42), Nz.F(p.x * 50, p.y * 50, p.z * 50, 2)), 0.85 * k); }
    /// <summary>A slim bright bar with a dark line under it.</summary>
    static V3 Bar(V3 o, double d, double half, double s, double brk) { o = Mix(o, C(18, 17, 17), 0.80 * Line(d + half + 0.0022, 0.0022, s)); return Mix(o, Tn("bumper", 0.98 + 0.55 * (brk - 0.5) + 0.25 * Sm(-half, half, d)), Line(d, half, s)); }

    static V3 Detail(Easel.Can c, int i, V3 o)
    {
        V3 p = c.P[i]; V2 q = c.Q[i]; double s = c.Px * 0.75, wob = (Nz.F(p.x * 23, p.y * 23, p.z * 23 + 9, 2) - 0.5) * 0.0040, x = p.x + wob, y = p.y + wob, z = p.z - wob, brk = Sm(0.30, 0.55, Nz.F(p.x * 15 + 4, p.y * 15, p.z * 8, 3)), near = c.Near(i), ax = Abs(x); V3 bar = Tn("bumper", 0.92 + 0.5 * (brk - 0.5)); string n = c.Name;
        if (side.Contains(n))
        {
            double zz = Max(-2.33, Min(1.985, z)), ty = Brz.Ty(zz), tu = Brz.Tu(zz), tl = Brz.Tl(zz); bool tailend = n == "cornerUp" || n == "cornerLow";
            o = Bar(o, y - ty - 0.0045, 0.0036, s, brk); o = Bar(o, y - ty + 0.0075, 0.0030, s, brk); o = Bar(o, y - tu, 0.0042, s, brk); o = Bar(o, y - tl, 0.0042, s, brk); if (y < tu - 0.004 && y > tl + 0.004) { double t = (y - tl) / (tu - tl) * 4; t -= Floor(t); o = Mix(o, o * 0.45, 0.65 * Line(t < 0.5 ? t : t - 1, 0.07, 0.05)); }
            if (tailend) return o;
            if (n == "fenderLow") { o = Marker(o, z - 1.845, y - 0.962, s, false, brk); double d = Poly(archF, z, y); o = Mix(o, o * 0.62, 0.6 * (1 - Sm(0.004, 0.020, d))); o = Rust(p, o, 0.95 * (1 - Sm(0.03, 0.13, d)) + 0.45 * Sm(0.66, 0.58, y)); }
            if (n == "quarterLow") { o = Marker(o, z + 2.142, y - 1.000, s, true, brk); double d = Poly(archR, z, y); o = Mix(o, o * 0.62, 0.6 * (1 - Sm(0.004, 0.020, d))); o = Rust(p, o, 1.0 * (1 - Sm(0.03, 0.15, d)) + 0.55 * Sm(0.72, 0.62, y)); }
            if (n == "door")
            {
                // the hollow behind the handle, the lock under the trim
                double hz = (z + 0.270) / 0.118, hy = (y - 1.216) / 0.024; o = Mix(o, o * 0.40, 0.70 * (1 - Sm(0.40, 1.0, hz * hz + hy * hy))); double r = Sqrt(Pow(z + 0.310, 2) + Pow(y - 1.112, 2)); o = Mix(o, C(22, 21, 20), 1 - Sm(0.0115, 0.0140, r)); o = Mix(o, Tn("bumper", 1.0), 1 - Sm(0.0085 - s, 0.0085 + s, r)); o = Mix(o, C(20, 20, 20), 0.9 * Rect(z + 0.310, y - 1.112, -0.0012, 0.0012, -0.0045, 0.0045, s)); o = Rust(p, o, 0.60 * Sm(0.63, 0.56, y));
            }
            // slush and salt along the bottom
            o = Mix(o, Mix(C(66, 60, 55), C(136, 134, 131), Nz.F(z * 9, y * 9, 3, 4)), 0.62 * Sm(0.70, 0.55, y + 0.14 * (Nz.F(z * 6 + 2, y * 6, p.x * 3, 4) - 0.5))); return o;
        }
        switch (n)
        {
            // ---------------------------------------------------------- hood, cowl, roof
            case "hood": { o = Mix(o, Tn("paint", 1.30), 0.45 * (0.3 + 0.7 * brk) * Line(ax - 0.004, 0.0032, s)); o = Mix(o, o * 0.62, 0.40 * Line(ax - 0.013, 0.006, 0.006)); double e = 0.745 - 0.02 * Sm(1.2, 2.0, z); o = Mix(o, Tn("paint", 1.25), 0.35 * brk * Line(ax - e, 0.006, 0.006)); o = Mix(o, o * 0.66, 0.35 * Line(ax - e - 0.022, 0.012, 0.010)); o = Rust(p, o, 0.55 * Sm(1.90, 2.05, z)); break; }
            case "lip": o = Rust(p, o, 0.7); break;
            case "cowl": { double k = In(z, 0.752, 0.806, 0.003) * In(ax, 0.030, 0.640, 0.004), t = x / 0.0200; t -= Floor(t); o = Mix(o, C(9, 9, 9), 0.92 * k * Line(t - 0.5, 0.26, 0.10)); o = Mix(o, Tn("paint", 1.25), 0.4 * brk * k * Line(t, 0.10, 0.08)); break; }
            case "roof": { double k = Min(Abs(z - 0.02), Abs(z + 1.92)); o = Mix(o, o * 0.55, 0.45 * Line(ax - 0.655, 0.004, 0.004)); foreach (double e in new[] { 0.16, 0.42 }) { o = Mix(o, Tn("roof", 1.25), 0.40 * brk * Line(ax - e, 0.005, 0.005) * In(z, -1.72, 0.12, 0.03)); o = Mix(o, o * 0.70, 0.45 * Line(ax - e - 0.014, 0.007, 0.007) * In(z, -1.72, 0.12, 0.03)); } o = Mix(o, C(98, 92, 76), 0.38 * Sm(0.55, 0.72, Nz.F(x * 5 + 2, z * 3.2, 5, 4))); break; }
            case "hardSide": case "gateUp": { o = Mix(o, C(104, 96, 78), 0.34 * Sm(0.56, 0.74, Nz.F(p.x * 5 + p.z * 5, y * 2.0, 7, 4))); if (n == "hardSide") { o = Mix(o, o * 0.45, 0.70 * Line(y - 1.352, 0.0030, 0.003)); } else { o = Mix(o, o * 0.45, 0.65 * Line(y - 1.352, 0.0030, 0.003)); double e = Min(Abs(ax - (0.756 - 0.42 * Max(0, y - 1.40) * 0.55)), 9); o = Mix(o, o * 0.50, 0.65 * Line(e, 0.0032, 0.003) * Sm(1.36, 1.37, y)); o = Mix(o, o * 0.50, 0.65 * Line(y - 1.838, 0.0032, 0.003)); foreach (double h in new[] { -0.372, 0.372 }) o = Mix(o, C(112, 70, 48), 0.55 * Line(x - h, 0.020, 0.018) * In(y, 1.70, 1.80, 0.02) * Sm(0.42, 0.62, Nz.F(x * 60, y * 5, 3, 3))); } break; }
            case "roofLip": case "ledge": o = Mix(o, o * 0.6, 0.4); break;
            case "header": case "pillarF": o = Rust(p, o, 0.45); break;
            case "gasketF": case "gasketS": case "gasketR": { o = Mix(o, Tn("bumper", 0.95 + 0.5 * (brk - 0.5)), 0.72 * Line(near - 0.0085, 0.0028, s)); break; }
            case "hoodIn": { double d = Min(Abs((z - 1.45) * 0.72 - x * 0.62), Abs((z - 1.45) * 0.72 + x * 0.62)) / 0.95, k = Min(d, Abs(near - 0.075)); o = Mix(o, o * 0.50, 0.75 * Line(k - 0.036, 0.010, 0.008)); o = Mix(o, Tn("hoodin", 0.55), 0.55 * (1 - Sm(0.012, 0.030, k))); o = Mix(o, Tn("hoodin", 1.0), 0.40 * brk * Line(k - 0.024, 0.0030, s)); break; }
            // ---------------------------------------------------------- tailgate
            case "gate":
            {
                o = Bar(o, y - 1.160, 0.0042, s, brk); o = Bar(o, y - 1.018, 0.0038, s, brk); o = Bar(o, y - 0.982, 0.0032, s, brk); o = Bar(o, y - 0.896, 0.0032, s, brk); o = Bar(o, y - 0.863, 0.0038, s, brk); o = Bar(o, y - 0.812, 0.0036, s, brk); o = Mix(o, o * 0.45, 0.55 * Rect(ax, y, -1, 0.076, 1.124, 1.170, 0.004));
                o = Mix(o, Mix(C(66, 60, 55), C(136, 134, 131), Nz.F(x * 9, y * 9, 3, 4)), 0.50 * Sm(0.98, 0.80, y + 0.22 * (Nz.F(x * 6 + 2, y * 6, 3, 4) - 0.5))); o = Rust(p, o, 0.55 * Sm(0.90, 0.81, y)); break;
            }
            case "gateIn": { double t = (ax + 0.0) / 0.150; t -= Floor(t); double k = In(y, 0.880, 1.255, 0.012) * (ax < 0.750 ? 1 : 0); o = Mix(o, Tn("gatein", 1.25), 0.45 * k * brk * Line(t - 0.30, 0.030, 0.03)); o = Mix(o, o * 0.50, 0.70 * k * Line(t - 0.70, 0.030, 0.03)); o = Mix(o, C(30, 28, 27), 0.75 * Rect(ax, y, -1, 0.115, 1.272, 1.318, 0.004)); o = Mix(o, Tn("bumper", 1.0), 0.9 * Rect(ax, y, -1, 0.090, 1.286, 1.304, s)); o = Rust(p, o, 0.5); break; }
            // ---------------------------------------------------------- front
            case "frame": { double k = Sm(0.030, 0.012, near); o = o * (0.90 + 0.25 * Sm(0.78, 1.16, y)); o = Mix(o, C(12, 12, 13), 0.90 * Sm(Brz.Lamp.z + 0.022, Brz.Lamp.z + 0.004, z) * Sm(1.112, 1.104, y) * Sm(0.832, 0.840, y) * Sm(0.886, 0.880, ax)); o = Rust(p, o, 0.60); break; }
            case "grille":
            {
                double t = x / 0.0585, u = (y - 0.838) / 0.0381; t -= Floor(t); u -= Floor(u); V3 m = Mix(C(8, 8, 9), C(26, 26, 28), 0.6 * brk); m = Mix(m, C(60, 62, 64), 0.5 * Line(Abs(ax - 0.20) - 0.004, 0.006, s)); double b = Max(Line(t - 0.5, 0.0036 / 0.0585 + 0.01, s / 0.0585), Line(u < 0.5 ? u : u - 1, 0.0034 / 0.0381 + 0.01, s / 0.0381)); double sh = Max(Line(t - 0.60, 0.05, 0.05), Line(u < 0.5 ? u + 0.13 : u - 0.87, 0.07, 0.05)); m = Mix(m, C(4, 4, 5), 0.6 * sh); m = Mix(m, Tn("bumper", 0.62 + 0.55 * (brk - 0.5)), b);
                m = Mix(m, C(178, 186, 194), 0.80 * Sm(0.62, 0.72, Nz.F(x * 7 + 3, y * 9, 4, 4) + 0.30 * Sm(0.92, 0.82, y))); o = m * (0.55 + 0.45 * Sm(1.118, 1.070, y)); break;
            }
            case "bezel": { double e = Min(Min(ax - 0.666, 0.866 - ax), Min(y - 0.864, 1.072 - y)); o = Mix(o, Tn("bumper", 0.90 + 0.5 * (brk - 0.5)), 0.95 * Line(e, 0.0060, s)); double r = Sqrt(Pow(ax - Brz.Lamp.x, 2) + Pow(y - Brz.Lamp.y, 2)); o = Mix(o, C(6, 6, 7), 0.8 * (1 - Sm(0.096, 0.112, r))); break; }
            case "headlamp": { double r = q.Len, t = q.x / 0.0145; t -= Floor(t); if (r > 0.0915) { o = Mix(o, Tn("bumper", 0.95), 0.9); break; } V3 g = Mix(C(108, 111, 108), C(206, 206, 195), Sm(0.088, 0.012, r)); g = Mix(g, C(232, 232, 224), 0.6 * (1 - Sm(0.010, 0.028, r))); g = g * (1 - 0.18 * Line(t - 0.5, 0.12, 0.10)); g = Mix(g, C(210, 217, 223), 0.80 * Sm(0.60, 0.72, Nz.F(q.x * 14 + 8, q.y * 14, 5, 3) + 0.28 * Sm(-0.02, -0.08, q.y))); o = Mix(g, C(14, 14, 15), 0.9 * Line(r - 0.0900, 0.0026, s)); break; }
            case "bumperF":
            {
                if (z < 1.90) { o = Rust(p, o, 0.7); break; } o = Mix(o, Easel.Tone(White, 0.66 + 0.5 * (brk - 0.5)), 0.45 * In(y, 0.628, 0.725, 0.010)); o = Mix(o, C(26, 24, 23), 0.65 * Line(y - 0.727, 0.0028, s));
                { double k = Min(Min(ax - 0.428, 0.650 - ax), Min(y - 0.628, 0.706 - y)), t = (x - 0.43) / 0.0110; t -= Floor(t); o = Mix(o, C(20, 18, 17), 0.95 * Sm(-0.004 - s, -0.004 + s, k)); V3 g = Easel.Tone(Amber, 0.62 + 0.6 * (brk - 0.5)) * (1 - 0.20 * Line(t - 0.5, 0.16, 0.10)); g = Mix(g, C(206, 212, 216), 0.6 * Sm(0.62, 0.74, Nz.F(x * 13, y * 13, 3, 3))); o = Mix(o, g, Sm(0.005 - s, 0.005 + s, k)); }
                foreach (double e in new[] { 0.290, 0.800 }) { double r = Sqrt(Pow(ax - e, 2) + Pow(y - 0.660, 2)); o = Mix(o, C(30, 28, 27), 1 - Sm(0.013, 0.016, r)); o = Mix(o, Tn("bumper", 1.1), 1 - Sm(0.010 - s, 0.010 + s, r)); } o = Rust(p, o, 0.50);
                { double u = -x / 0.300 + 0.5, v = (y - 0.592) / 0.128, k = 2.34; if (u > -0.02 && u < 1.02 && v > -0.04 && v < 1.04) { double e = Min(Min(u, 1 - u) * k, Min(v, 1 - v)); V3 pl = Mix(Tn("plate", 0.8 + 0.4 * (brk - 0.5)), C(206, 208, 206), 0.35 * brk); pl = Mix(pl, C(40, 52, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 12, 0.018)); pl = Mix(pl, C(52, 62, 88), 0.75 * Line(e - 0.055, 0.012, 0.010)); o = Mix(o, C(16, 15, 15), 0.8 * Sm(-0.05, -0.01, e)); o = Mix(o, pl, Sm(-0.01, 0.01, e)); } } break;
            }
            case "bumperR": { if (z > -2.30) { o = Rust(p, o, 0.7); break; } o = Mix(o, Easel.Tone(White, 0.62 + 0.5 * (brk - 0.5)), 0.35 * In(y, 0.692, 0.762, 0.010)); o = Mix(o, C(26, 24, 23), 0.65 * Line(y - 0.7650, 0.0028, s)); foreach (double e in new[] { 0.300, 0.780 }) { double r = Sqrt(Pow(ax - e, 2) + Pow(y - 0.726, 2)); o = Mix(o, C(30, 28, 27), 1 - Sm(0.013, 0.016, r)); o = Mix(o, Tn("bumper", 1.1), 1 - Sm(0.010 - s, 0.010 + s, r)); } o = Rust(p, o, 0.60); break; }
            case "bumperTop": case "bumperTopR": o = Rust(p, o, 0.65); break;
            case "plateR.b": { double u = x / 0.305 + 0.5, v = (y - 0.629) / 0.152, k = 2.0; o = Mix(o, C(206, 208, 206), 0.35 * brk); o = Mix(o, C(40, 52, 84), 0.80 * (0.6 + 0.4 * brk) * Signs(u, v, 12, 0.018)); o = Mix(o, C(52, 62, 88), 0.75 * Line(Min(Min(u, 1 - u) * k, Min(v, 1 - v)) - 0.055, 0.012, 0.010)); break; }
            case "tail":
            {
                double b = Min(Min(1.158 - y, y - 0.829), near), t = y / 0.0125; t -= Floor(t); V3 g = Mix(Tn("tail", 0.80 + 0.5 * (brk - 0.5)), Mix(C(150, 146, 138), C(204, 202, 192), brk), Sm(1.062 - s, 1.062 + s, y)); g = g * (1 - 0.22 * Line(t - 0.5, 0.15, 0.10)); g = Mix(g, C(12, 10, 10), 0.85 * Line(y - 1.062, 0.0030, s)); g = Mix(g, C(204, 210, 214), 0.65 * Sm(0.62, 0.74, Nz.F(p.x * 13 + 2, p.y * 13, p.z * 13, 3) + 0.25 * Sm(0.880, 0.830, y)));
                o = Mix(Rust(p, bar, 0.6), g, Sm(0.0100 - s, 0.0100 + s, b)); o = Mix(o, C(14, 12, 12), 0.8 * Line(b - 0.0105, 0.0018, s)); break;
            }
            case "neck": case "fuel": { double r = q.Len; o = Mix(o, C(7, 7, 8), 0.7 * Line(r - 0.030, 0.0030, s)); break; }
            // ---------------------------------------------------------- the wheel: a tall tyre with coarse blocks, a silver steel disc with a ring of slots
            case "wheel":
            {
                double r = q.Len, a = Atan2(q.y, q.x), ca = Cos(a), sa = Sin(a), u = Nz.F(q.x * 14 + 6, q.y * 14, 3, 4), f = Nz.F(q.x * 70, q.y * 70, 8, 2), rr = r + 0.005 * (Nz.F(ca * 3 + 5, sa * 3, r * 20, 3) - 0.5), m = Nz.F(ca * 2.4 + 3, sa * 2.4, r * 42, 3) - 0.5;
                if (r > 0.2280)
                {
                    double t = a / (2 * PI) * 34; t -= Floor(t); o = Mix(o, Tn("rubber", 1.05), 0.50 * Exp(-Pow((rr - 0.300) / 0.020, 2))); o = Mix(o, C(9, 9, 10), 0.7 * Line(rr - 0.258, 0.0030, 0.003)); o = Mix(o, C(9, 9, 10), 0.75 * Line(rr - 0.352, 0.0036, 0.003)); o = Mix(o, C(8, 8, 9), 0.85 * Line(t - 0.5 - 0.18 * Sin(r * 90), 0.11, 0.04) * Sm(0.362, 0.372, r)); o = Mix(o, Tn("rubber", 1.25), 0.40 * brk * Line(t - 0.72 - 0.18 * Sin(r * 90), 0.05, 0.04) * Sm(0.362, 0.372, r)); o = Mix(o, C(9, 9, 10), 0.8 * (1 - Sm(0.0, 0.010, r - 0.2280)));
                    double edge = Sm(0.362, 0.408, rr + 0.080 * (u - 0.5) + 0.020 * (f - 0.5)), dots = Sm(0.70, 0.76, f + 0.30 * (u - 0.5)) * Sm(0.26, 0.33, r); o = Mix(o, Mix(C(120, 130, 142), C(196, 204, 212), 0.25 + 0.75 * f), Max(0.86 * edge, 0.75 * dots));
                }
                else
                {
                    double sh = 0.60 + 0.45 * Exp(-Pow((rr - 0.2215) / 0.0050, 2)) - 0.60 * Exp(-Pow((rr - 0.2060) / 0.0060, 2)) + 0.20 * Exp(-Pow((rr - 0.140) / 0.009, 2)) - 0.28 * Exp(-Pow((rr - 0.110) / 0.011, 2)) + 0.14 * Cos(a * 2 + 0.6) * Sm(0.02, 0.09, r) + 0.26 * m; o = Easel.Tone(Alloy, sh);
                    double h = a / (2 * PI) * 12; h -= Floor(h); double along = Abs(h - 0.5) * 2 * PI * r / 12, d = Sqrt(Pow(Max(0, along - 0.0165), 2) + Pow(r - 0.1640, 2)); o = Mix(o, Easel.Tone(Alloy, 1.25), 0.55 * brk * Line(d - 0.0150, 0.0026, s)); o = Mix(o, C(10, 10, 11), 1 - Sm(0.0110 - s, 0.0110 + s, d));
                    if (r < 0.090) { double t2 = 0.80 + 0.35 * Exp(-Pow((r - 0.078) / 0.008, 2)) - 0.45 * Exp(-Pow((r - 0.052) / 0.006, 2)) + 0.2 * m; o = Easel.Tone(Alloy, t2); o = Mix(o, C(20, 20, 21), 0.8 * Line(r - 0.0880, 0.0028, s)); o = Mix(o, C(24, 24, 26), 0.8 * (1 - Sm(0.026, 0.030, r))); }
                    o = Mix(o, C(74, 58, 46), 0.45 * Sm(0.52, 0.68, Nz.F(q.x * 16 + 7, q.y * 16, 5, 4))); o = Mix(o, C(190, 199, 207), 0.72 * Sm(0.64, 0.72, Nz.F(q.x * 9 + 1, q.y * 9, 12, 4) + 0.12 * (f - 0.5) + 0.10 * Sm(0.02, -0.14, q.y)));
                }
                break;
            }
            case "tread":
            {
                double a = Atan2(p.y, p.z) / (2 * PI) * 34, w = p.x / 0.108, t = a + 0.22 * Sin(w * 5.2), f = Nz.F(p.y * 60, p.z * 60, p.x * 60, 2); t -= Floor(t); double t2 = a + 0.5 + 0.22 * Sin(w * 5.2); t2 -= Floor(t2); double g = Abs(w) > 0.42 ? Line(t - 0.5, 0.13, 0.05) : Line(t2 - 0.5, 0.13, 0.05); g = Max(g, Max(Line(Abs(w) - 0.42, 0.05, 0.04), 0.9 * Line(w - 0.05 * Sin(a * 6.283), 0.045, 0.04))); o = Mix(o, C(7, 7, 8), 0.88 * g); o = Mix(o, Mix(C(150, 160, 170), C(204, 211, 218), f), 0.80 * g * Sm(0.44, 0.60, Nz.F(p.y * 5 + 2, p.z * 5, p.x * 12, 3)) + 0.35 * Sm(0.62, 0.72, f)); break;
            }
            case "wheelIn": return CadArt.Detail(c, i, o);
            case "mirrorB.b": { V3 g = Mix(C(66, 76, 88), C(158, 170, 182), Sm(-0.05, 0.05, (y - 1.384) + 0.4 * (ax - 0.985) + 0.05 * (brk - 0.5))); o = Mix(Tn("dark", 0.35), g, Sm(0.006, 0.009, near)); break; }
            case "mirrorIn.b": { V3 g = Mix(C(66, 74, 84), C(150, 160, 170), Sm(-0.05, 0.05, (y - 1.728) + 0.3 * x)); o = Mix(Tn("dark", 0.35), g, Sm(0.005, 0.008, near)); break; }
            // ---------------------------------------------------------- cabin
            case "seatF": case "seatR": case "backF": case "backR":
            {
                bool back = n[0] == 'b', front = n.EndsWith("F"); V3 nn = c.N[i]; double mid = front ? 0.415 : 0.285, k = Abs(ax - mid); if (back && nn.z < -0.3) { o = Mix(o, o * 0.50, 0.70 * Line(p.y - (front ? 1.02 : 1.08), 0.005, 0.004)); break; }
                double wide = front ? 0.178 : 0.215, w = back ? p.y : p.z, w0 = back ? front ? 0.985 : 1.055 : front ? -0.40 : -1.385, w1 = back ? front ? 1.352 : 1.388 : front ? 0.105 : -0.935, e = Min(wide - k, Min(w - w0, w1 - w));
                if (e > -0.012)
                {
                    // the check: broad pale and dark bands across each other, thin white lines between them
                    double u = (ax - mid) / 0.0680 + 0.5, v = (w - w0) / 0.0680; u -= Floor(u); v -= Floor(v); double thr = 0.90 + 0.20 * Nz.F(p.x * 160, p.y * 160, p.z * 160, 1); Func<double, double> band = b => 0.34 + 0.42 * In(b, 0.08, 0.40, 0.02) - 0.22 * In(b, 0.55, 0.85, 0.02) + 0.40 * Line(b - 0.47, 0.035, 0.02) + 0.30 * Line(b - 0.93, 0.030, 0.02); double g = 0.5 * (band(u) + band(v)); V3 cl = Mix(C(22, 22, 24), C(176, 173, 164), g) * thr; cl = Mix(cl, C(86, 78, 66), 0.35 * Sm(0.52, 0.72, Nz.F(p.x * 6 + 3, p.y * 6, p.z * 6, 4)));
                    o = Mix(o, cl * (0.62 + 0.55 * c.Ao[i]), Sm(0.004, 0.007, e)); o = Mix(o, C(9, 9, 9), 0.85 * Line(e - 0.003, 0.0040, 0.003));
                }
                o = Mix(o, Tn("seat", 1.35), 0.50 * (0.3 + 0.7 * brk) * Line(e + 0.012, 0.0036, 0.002)); if (k > wide + 0.01 && !back) { double t = (w + 5) / 0.052; t -= Floor(t); o = Mix(o, o * 0.55, 0.5 * Line(t - 0.5, 0.05, 0.04)); } if (k > wide + 0.01 && back) { double t = w / 0.052; t -= Floor(t); o = Mix(o, o * 0.55, 0.5 * Line(t - 0.5, 0.05, 0.04)); } break;
            }
            case "ceiling": { double t = (z + 3) / 0.36; t -= Floor(t); o = Mix(o, o * 0.62, 0.45 * Line(t - 0.5, 0.020, 0.02)); o = Mix(o, C(92, 84, 66), 0.35 * Sm(0.56, 0.74, Nz.F(x * 4, z * 4, 5, 4))); break; }
            case "sideIn": case "rearIn": o = Mix(o, C(92, 84, 66), 0.35 * Sm(0.56, 0.74, Nz.F(p.x * 5 + p.z * 4, y * 3, 5, 4))); break;
            case "floor": case "floorB": case "floorS": case "floorT":
            {
                o = o * (0.80 + 0.40 * Nz.F(p.x * 70, p.y * 70, p.z * 70, 2)); if (n == "floor") { double k = Rect(ax, z, 0.170, 0.700, 0.020, 0.560, 0.005), t = x / 0.030; t -= Floor(t); if (k > 0) { V3 m = Mix(C(17, 16, 16), C(43, 40, 39), 0.35 + 0.5 * brk) * (1 - 0.45 * Line(t - 0.5, 0.17, 0.08)); m = Mix(m, C(116, 118, 122), 0.50 * Sm(0.56, 0.72, Nz.F(x * 11, y * 11, z * 11, 4))); o = Mix(o, m, k); } }
                else { double t = x / 0.075; t -= Floor(t); if (z < -1.60) o = Mix(o, o * 0.50, 0.6 * Line(t - 0.5, 0.10, 0.05)); o = Mix(o, C(120, 124, 128), 0.45 * Sm(0.60, 0.74, Nz.F(x * 7, y * 7, z * 7, 4) + 0.12 * Sm(-1.9, -2.25, z))); } break;
            }
            case "dash": o = Dash(x, y, s, brk, o); break;
            case "dashTop": { double k = Rect(ax, z, 0.100, 0.620, 0.600, 0.655, s), t = x / 0.0155; t -= Floor(t); o = Mix(o, Mix(C(8, 8, 8), Tn("dashpad", 0.8), Line(t - 0.5, 0.20, 0.10)), 0.85 * k); break; }
            case "glove": { double k = Min(Min(x - 0.180, 0.605 - x), Min(y - 1.122, 1.288 - y)); o = Mix(o, C(20, 14, 11), 0.75 * (1 - Sm(0.0015, 0.0045, k))); o = Mix(o, Tn("paint", 1.30), 0.5 * brk * Line(k - 0.0085, 0.0024, s)); o = Mix(o, o * 0.55, 0.55 * Line(k - 0.022, 0.0030, 0.003)); double r = Sqrt(Pow(x - 0.392, 2) + Pow(y - 1.262, 2)); o = Mix(o, o * 0.5, 0.6 * (1 - Sm(0.014, 0.024, r))); break; }
            case "card":
            {
                double e = Min(Min(z + 0.340, 0.540 - z), Min(y - 0.690, 1.130 - y)); o = Mix(o, C(9, 9, 9), 0.75 * Line(y - 1.170, 0.0040, 0.003)); o = Mix(o, Tn("bumper", 0.95), 0.55 * brk * Line(y - 1.1615, 0.0028, s)); if (y > 1.17) break;
                double t = z / 0.0330; t -= Floor(t); if (e > 0 && y < 0.905) { o = o * (1 + 0.20 * Line(t - 0.45, 0.14, 0.12)); o = Mix(o, o * 0.32, 0.85 * Line(t < 0.5 ? t : t - 1, 0.080, 0.06)); } o = Mix(o, o * 0.32, 0.85 * Line(e, 0.0042, 0.003) * Sm(1.14, 1.13, y)); if (e > 0) { o = Mix(o, o * 0.32, 0.85 * Line(y - 0.905, 0.0042, 0.003)); o = Mix(o, Tn("card", 1.35), 0.45 * brk * Line(y - 0.9135, 0.0030, 0.002)); } double r = Sqrt(Pow(z - 0.205, 2) + Pow(y - 1.055, 2)); o = Mix(o, Tn("bumper", 0.8), 1 - Sm(0.020 - s, 0.020 + s, r)); o = Mix(o, C(120, 116, 110), 0.30 * Sm(0.78, 0.64, y) * Sm(0.50, 0.70, Nz.F(z * 8, y * 8, 5, 4))); break;
            }
            case "trimR": case "trimF": case "trimB": { double t = (z + 5) / 0.0330; t -= Floor(t); if (y < 1.20 && y > 1.055) { o = Mix(o, o * 0.40, 0.75 * Line(t < 0.5 ? t : t - 1, 0.080, 0.06)); } o = Mix(o, o * 0.35, 0.8 * Line(y - 1.205, 0.0042, 0.003)); break; }
            case "speaker": { double r = q.Len, u = q.x / 0.0085, v = q.y / 0.0085; u -= Floor(u); v -= Floor(v); if (r < 0.060) o = Mix(o, C(5, 5, 6), 0.75 * (1 - Sm(0.18, 0.34, Sqrt(Pow(u - 0.5, 2) + Pow(v - 0.5, 2))))); o = Mix(o, Tn("bumper", 0.8), 0.6 * Line(r - 0.064, 0.0024, s)); break; }
            case "console.f": case "console.b": o = Mix(o, o * 0.45, 0.6 * Line(near - 0.016, 0.0030, 0.002)); if (n == "console.f") o = Mix(o, Tn("bumper", 0.85 + 0.4 * (brk - 0.5)), 0.85 * Rect(ax, y, -1, 0.085, 0.900, 0.945, s)); break;
            case "consoleTop.u": o = Mix(o, o * 0.45, 0.6 * Line(near - 0.022, 0.0030, 0.002)); o = Mix(o, Tn("vinyl", 1.35), 0.45 * brk * Line(near - 0.029, 0.0026, 0.002)); break;
            case "cups.u": foreach (double e in new[] { -0.052, 0.052 }) { double r = Sqrt(Pow(x - e, 2) + Pow(z + 0.045, 2)); o = Mix(o, C(9, 9, 10), 1 - Sm(0.034 - s, 0.034 + s, r)); } break;
            case "vent.b": { double cx = p.x > 0 ? 0.700 : -0.700, t = (y - 1.018) / 0.0170; t -= Floor(t); double k = Rect(Abs(p.x - cx), y, -1, 0.042, 1.026, 1.098, s); o = Mix(o, Mix(C(7, 7, 8), C(66, 66, 69), Line(t - 0.5, 0.17, 0.10)), k); o = Mix(o, Tn("bumper", 0.95), 0.75 * Line(Max(Abs(p.x - cx) - 0.043, Abs(y - 1.062) - 0.037), 0.0020, s)); break; }
            case "hub.f": { double cx = (c.S.X0 + c.S.X1) / 2, cy = (c.S.Y0 + c.S.Y1) / 2, u = Abs(q.x - cx), v = Abs(q.y - cy); o = Mix(o, C(6, 6, 7), 0.75 * Line(Max(u - 0.036, v - 0.026), 0.0024, s)); o = Mix(o, Tn("bumper", 0.9), 0.7 * Line(Max(u - 0.020, v - 0.008), 0.0018, s)); break; }
            case "spoke": o = Mix(o, Tn("bumper", 0.80 + 0.4 * (brk - 0.5)), 0.55 * Line(near - 0.007, 0.0024, s)); break;
            case "ring": o = o * (0.88 + 0.24 * Nz.F(p.x * 90, p.y * 90, p.z * 90, 2)); break;
            case "support": o = Mix(o, o * 0.4, 0.6 * Line(ax - 0.44, 0.006, 0.005)); break;
        }
        if (n.StartsWith("brake.") || n.StartsWith("park.")) { double t = x / 0.0125; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gas.")) { double t = (p.y * 0.8 + p.z * 0.6) / 0.0145; t -= Floor(t); o = Mix(o, C(9, 9, 10), 0.7 * Line(t - 0.5, 0.18, 0.10)); }
        else if (n.StartsWith("gate") && n.Contains("H")) o = Rust(p, o, 0.8);
        return o;
    }
    static readonly List<V2> archF = Arch(Brz.arF), archR = Arch(Brz.arR);
    static List<V2> Arch(V2[] a) { var l = new List<V2>(); foreach (V2 p in a) if (p.y > 0.56) l.Add(p); return l; }
    /// <summary>The lamp on the side: two small bars in a black frame.</summary>
    static V3 Marker(V3 o, double dz, double dy, double s, bool rear, double brk) { double k = Min(0.062 - Abs(dz), 0.031 - Abs(dy)); o = Mix(o, C(15, 14, 14), Sm(-s, s, k)); V3 g = rear ? Tn("tail", 0.85 + 0.5 * (brk - 0.5)) : Easel.Tone(Amber, 0.70 + 0.5 * (brk - 0.5)); double b = Min(0.053 - Abs(dz), 0.0088 - Abs(Abs(dy) - 0.0130)); return Mix(o, g, Sm(-s, s, b)); }

    static V3 Vent(V3 o, double x, double y, double x0, double x1, double y0, double y1, double s) { double k = Rect(x, y, x0, x1, y0, y1, s), t = (x - x0) / 0.0165, u = (y - y0) / ((y1 - y0) / 2.0); t -= Floor(t); o = Mix(o, Tn("bumper", 0.85), 0.85 * Rect(x, y, x0 - 0.004, x1 + 0.004, y0 - 0.004, y1 + 0.004, 0.002)); V3 g = Mix(C(7, 7, 8), C(58, 58, 60), Line(t - 0.5, 0.17, 0.10)); g = Mix(g, C(76, 76, 78), 0.8 * Line(u - 1, 0.13, 0.06)); return Mix(o, g, k); }
    public const double SwY = 1.1430; public static readonly double[] SwX = { -0.1000, -0.0150, 0.0700 };
    /// <summary>The dashboard: a black plate with a bright border round the gauges, in the middle the vents, the radio and a plate with three switches.</summary>
    static V3 Dash(double x, double y, double s, double brk, V3 o)
    {
        if (y > 1.318) return o; o = Mix(o, C(14, 11, 10), 0.7 * Line(y - 1.318, 0.0036, 0.003)); if (y < 1.104) return o; o = Mix(o, C(14, 11, 10), 0.7 * Line(y - 1.104, 0.0036, 0.003));
        { double k = Min(Min(x - Brz.PlX0, Brz.PlX1 - x), Min(y - Brz.PlY0, Brz.PlY1 - y)) + 0.014; o = Mix(o, C(20, 13, 10), 0.7 * Sm(-0.010, 0.0, k)); o = Mix(o, Rust(new V3(x, y, 0), Tn("bumper", 1.0 + 0.4 * (brk - 0.5)), 0.4), Sm(-s, s, k)); o = Mix(o, C(11, 11, 12), Sm(0.0065 - s, 0.0065 + s, k)); }
        // the lamp switch on the far left, the lock beside the plate
        { double d = Sqrt(Pow(x + 0.660, 2) + Pow(y - 1.245, 2)); o = Mix(o, o * 0.4, 0.6 * (1 - Sm(0.018, 0.028, d))); o = Mix(o, C(12, 12, 13), 1 - Sm(0.0165 - s, 0.0165 + s, d)); o = Mix(o, C(120, 120, 118), 0.8 * Line(d - 0.0120, 0.0016, s)); }
        // the box behind its lid
        { double k = Min(Min(x - 0.190, 0.595 - x), Min(y - 1.134, 1.278 - y)); if (k > -0.004) { o = Mix(o, o * 0.45, 0.8 * (1 - Sm(0, 0.004, Abs(k)))); o = Mix(o, Mix(C(10, 9, 9), C(24, 22, 21), Sm(1.180, 1.134, y)), Sm(-s, s, k)); } }
        if (x < -0.185 || x > 0.165) return o; { double k = Min(Min(x + 0.170, 0.150 - x), Min(y - 1.112, 1.306 - y)); o = Mix(o, Tn("bumper", 0.90 + 0.4 * (brk - 0.5)), 0.9 * Sm(-s, s, k)); o = Mix(o, C(14, 14, 15), Sm(0.004 - s, 0.004 + s, k)); if (k < 0.004) return o; }
        o = Vent(o, x, y, -0.155, -0.018, 1.2560, 1.2950, s); o = Vent(o, x, y, -0.002, 0.135, 1.2560, 1.2950, s);
        { double k = Rect(x, y, -0.110, 0.090, 1.1900, 1.2360, s); o = Mix(o, C(9, 9, 10), 0.95 * k); if (k > 0.3) { o = Mix(o, Mix(C(70, 84, 66), C(116, 134, 104), brk), Rect(x, y, -0.062, 0.042, 1.2140, 1.2290, s)); double g = (x + 0.062) / 0.0208; g -= Floor(g); if (x > -0.062 && x < 0.042) o = Mix(o, C(96, 96, 98), 0.85 * Rect(g, y, 0.14, 0.86, 1.1955, 1.2060, 0.0012)); } foreach (double e in new[] { -0.086, 0.066 }) { double r = Sqrt((x - e) * (x - e) + (y - 1.2130) * (y - 1.2130)); o = Mix(o, C(126, 126, 127), 1 - Sm(0.0130 - s, 0.0130 + s, r)); o = Mix(o, C(26, 26, 27), 1 - Sm(0.0088 - s, 0.0088 + s, r)); } }
        foreach (double e in SwX) o = Mix(o, C(5, 5, 6), 0.95 * Rect(x, y, e - 0.0200, e + 0.0200, SwY - 0.0200, SwY + 0.0200, s)); return o;
    }

    // ------------------------------------------------------------------ the gauges' own picture: read by day, lit at night
    static readonly V3 ink = C(212, 210, 200), dim = C(128, 127, 121), red = C(196, 62, 40), amber = C(206, 140, 58);
    /// <summary>The needles turn around the middle of their dials: this far to each side.</summary>
    public const double Reach = 128, ReachFuel = 55;
    static int DialTop => Unit.Of(200, 140); static int DialStep => Unit.Of(40, 20);
    static V3 Dial(int which, double x, double y, double R, double soft)
    {
        double r = Sqrt(x * x + y * y), a = Atan2(x, y) * 180 / PI; V3 o = Mix(C(17, 17, 18), C(11, 11, 12), Sm(0.2, 1.0, r / R)); o = Mix(o, C(150, 150, 150), 0.9 * Line(r - R + 0.0014, 0.0013, soft));
        Action<double, int, double, double, double, V3> tick = (reach, parts, r0, r1, half, col) => { double k = Max(0, Min(parts, Round((a + reach) / (2 * reach) * parts))), at = (-reach + 2 * reach * k / parts) * PI / 180, d = Abs(x * Cos(at) - y * Sin(at)); if (x * Sin(at) + y * Cos(at) > 0) o = Mix(o, col, (1 - Sm(half - soft, half + soft, d)) * In(r, r0 * R, r1 * R, soft)); };
        if (which == 0 || which == 4)
        {
            tick(ReachFuel, 4, 0.66, 0.84, 0.0005, dim); tick(ReachFuel, 2, 0.60, 0.84, 0.0008, ink); if (which == 0) { o = Mix(o, red, Mid("E", x + 0.0118, y + 0.0038, 0.0052, 0.0008, soft)); o = Mix(o, ink, Mid("F", x - 0.0118, y + 0.0038, 0.0052, 0.0008, soft)); o = Mix(o, dim, Mid("FUEL", x, y + 0.0140, 0.0036, 0.0006, soft)); }
            else { o = Mix(o, dim, Mid("C", x + 0.0118, y + 0.0038, 0.0052, 0.0008, soft)); o = Mix(o, red, Mid("H", x - 0.0118, y + 0.0038, 0.0052, 0.0008, soft)); o = Mix(o, dim, Mid("TEMP", x, y + 0.0140, 0.0036, 0.0006, soft)); double b = -18 * PI / 180, d = Abs(x * Cos(b) - y * Sin(b)); o = Mix(o, C(200, 96, 40), (x * Sin(b) + y * Cos(b) > 0 ? 1 : 0) * (1 - Sm(0.0006 - soft, 0.0006 + soft, d)) * In(r, 0, 0.72 * R, soft)); o = Mix(o, C(30, 30, 31), 1 - Sm(0.0026 - soft, 0.0026 + soft, r)); }
            return o;
        }
        if (which == 1)
        {
            tick(Reach, DialTop / DialStep * 4, 0.86, 0.94, 0.0006, dim); tick(Reach, DialTop / DialStep * 2, 0.82, 0.94, 0.0009, ink); tick(Reach, DialTop / DialStep, 0.78, 0.94, 0.0014, ink); for (int i = 0; i <= DialTop; i += DialStep) { double b = (-Reach + 2 * Reach * i / (double)DialTop) * PI / 180; o = Mix(o, ink, Mid(i.ToString(), x - 0.0355 * Sin(b), y - 0.0355 * Cos(b) + 0.0036, 0.0074, 0.0011, soft)); }
            double bx = Rect(x, y, -0.0150, 0.0150, -0.0300, -0.0205, soft); o = Mix(o, dim, bx); o = Mix(o, C(9, 9, 10), Rect(x, y, -0.0143, 0.0143, -0.0293, -0.0212, soft)); string n = "148320"; for (int i = 0; i < 6; i++) o = Mix(o, ink * 0.9, Mid(n[i].ToString(), x + 0.0115 - 0.0046 * i, y + 0.0278, 0.0052, 0.0008, soft)); return Mix(o, dim, Mid(Unit.Name, x, y - 0.0130, 0.0056, 0.0008, soft));
        }
        if (which == 2)
        {
            tick(Reach, 24, 0.86, 0.94, 0.0006, dim); tick(Reach, 12, 0.82, 0.94, 0.0009, ink); tick(Reach, 6, 0.78, 0.94, 0.0014, ink); if (a > Reach * 0.67 && a < Reach + 1) o = Mix(o, red, In(r, 0.875 * R, 0.945 * R, soft)); for (int i = 0; i <= 6; i++) { double b = (-Reach + 2 * Reach * i / 6.0) * PI / 180; o = Mix(o, i > 5 ? red : ink, Mid(i.ToString(), x - 0.0360 * Sin(b), y - 0.0360 * Cos(b) + 0.0044, 0.0088, 0.0012, soft)); } o = Mix(o, dim, Mid("RPM", x, y + 0.0250, 0.0052, 0.0008, soft)); return Mix(o, dim, Mid("X1000", x, y + 0.0330, 0.0040, 0.0006, soft));
        }
        { double an = Atan2(x, y) / (2 * PI) * 12, d = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; double hw = q ? 0.0013 : 0.0007; o = Mix(o, ink, (1 - Sm(hw - soft, hw + soft, d)) * In(r, (q ? 0.68 : 0.76) * R, 0.88 * R, soft)); } return o;
    }
    static V3 Panel(double x, double y, double soft)
    {
        double[][] all = { new[] { Brz.FuelX, Brz.SmallY, Brz.SmallR }, new[] { Brz.SpdX, Brz.BigY, Brz.BigR }, new[] { Brz.RevX, Brz.BigY, Brz.BigR }, new[] { Brz.ClockX, Brz.ClockY, Brz.ClockR }, new[] { Brz.TempX, Brz.SmallY, Brz.SmallR } };
        foreach (int k in new[] { 1, 2, 3, 0, 4 }) { double dx = x - all[k][0], dy = y - all[k][1]; if (dx * dx + dy * dy < all[k][2] * all[k][2]) return Dial(k, dx, dy, all[k][2], soft); }
        V3 o = C(20, 20, 21); double gx = Brz.ClockX, gy = Brz.GearY; o = Mix(o, dim, Rect(x, y, gx - 0.0160, gx + 0.0160, gy - 0.0165, gy + 0.0165, soft)); o = Mix(o, C(9, 9, 10), Rect(x, y, gx - 0.0151, gx + 0.0151, gy - 0.0156, gy + 0.0156, soft)); foreach (int k in new[] { -1, 1 }) o = Mix(o, k < 0 ? red * 0.55 : amber * 0.55, Rect(x, y, gx + 0.034 * k - 0.0060, gx + 0.034 * k + 0.0060, gy - 0.0140, gy - 0.0060, soft)); return o;
    }
    static byte[] Gauges()
    {
        int w = Brz.DashW, h = Brz.DashH; var o = new byte[w * h * 4]; for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 14; o[i + 3] = 255; } double q = 1 / Brz.DashDpm; const int S = 2; int ph = (int)Round((Brz.PlY1 - Brz.PlY0) * Brz.DashDpm);
        Parallel.For(0, Min(h, ph + 2), j => { for (int i = 0; i < w; i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = Brz.PlX0 + (i + (a % S + 0.5) / S) * q, y = Brz.PlY1 - (j + (a / S + 0.5) / S) * q, wb = (Nz.F(x * 260, y * 260, 3, 2) - 0.5) * 0.0006; c = c + Panel(x + wb, y - wb, 0.00028); } c = c * (1.0 / (S * S)); double n = Nz.F(i * 0.05, j * 0.09, 6, 4), wear = 0.84 + 0.28 * n; V3 d = Mix(c * wear, C(96, 98, 102), 0.12 * Sm(0.55, 0.78, n)); int k = (j * w + i) * 4; o[k] = Easel.Bt(d.x); o[k + 1] = Easel.Bt(d.y); o[k + 2] = Easel.Bt(d.z); } });
        return o;
    }

    public static void Run(Dictionary<string, Pc> all, string folder)
    {
        Colours(); Easel.Paint(all); Rays.GlassPx = Easel.Frost(Rays.GlassN, 37); Easel.PngA(Path.Combine(folder, "brazer_lore_glass.png"), Rays.GlassN, Rays.GlassN, Rays.GlassPx); Easel.PngA(Path.Combine(folder, "brazer_lore_dash.png"), Brz.DashW, Brz.DashH, Gauges());
        Dxt.Save(Path.Combine(folder, "brazer_lore.tex"), LowMain.W, LowMain.H, Rays.Atlas.Px, Path.Combine(folder, "atlas.png"));
    }
}
