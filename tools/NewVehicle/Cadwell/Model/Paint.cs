using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>The colours of the Cadwell. The game draws plain colour only, so the shine of paint and chrome is painted in: sky above, dark horizon, snow below.</summary>
static class Brush
{
    public static V3 C(double r, double g, double b) { return new V3(r / 255, g / 255, b / 255); }
    public static V3 Mix(V3 a, V3 b, double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return a * (1 - t) + b * t; }
    public static double Sm(double a, double b, double v) { double t = (v - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
    static double In(double v, double a, double b, double s) { return Sm(a - s, a + s, v) * (1 - Sm(b - s, b + s, v)); }
    static double Nn(double x, double y, double z, int o = 3) { return Nz.F(x, y, z, o); }
    struct Key { public double y; public V3 c; } static Key K(double y, double r, double g, double b) { return new Key { y = y, c = C(r, g, b) }; }
    static V3 Ramp(double y, Key[] k) { if (y <= k[0].y) return k[0].c; for (int i = 0; i + 1 < k.Length; i++) if (y <= k[i + 1].y) return Mix(k[i].c, k[i + 1].c, (y - k[i].y) / (k[i + 1].y - k[i].y)); return k[k.Length - 1].c; }

    // what a glossy car shows outdoors on snow, by where the surface looks (-1 down .. 1 up)
    static readonly Key[] black = { K(-1, 66, 66, 68), K(-0.45, 62, 63, 66), K(-0.12, 47, 48, 52), K(-0.01, 25, 25, 29), K(0.09, 29, 30, 34), K(0.30, 42, 44, 50), K(0.65, 57, 60, 67), K(1, 72, 76, 85) };
    static readonly Key[] gold = { K(-1, 150, 124, 84), K(-0.45, 148, 121, 80), K(-0.12, 126, 100, 62), K(-0.01, 88, 67, 40), K(0.09, 96, 74, 45), K(0.30, 124, 98, 61), K(0.65, 158, 130, 86), K(1, 184, 158, 114) };
    static readonly Key[] chrome = { K(-1, 118, 115, 110), K(-0.6, 174, 171, 164), K(-0.22, 138, 135, 130), K(-0.03, 50, 48, 48), K(0.07, 72, 74, 78), K(0.26, 148, 154, 162), K(0.6, 206, 212, 219), K(1, 230, 234, 238) };
    static readonly Key[] satin = { K(-1, 98, 97, 95), K(-0.3, 128, 127, 124), K(0, 104, 104, 105), K(0.4, 146, 149, 152), K(1, 172, 176, 180) };
    public static bool Gold = false;
    static V3 Shade(V3 c, double ny) { return c * (0.86 + 0.20 * ny); }

    /// <summary>Colour of the small pieces that have no sheet of their own: by material, by where they look and by how shut in they are.</summary>
    public static V3 Swatch(int mat, double ao, double ny)
    {
        V3 c; switch (mat)
        {
            case Mat.Paint: c = Ramp(ny, Gold ? gold : black); break; case Mat.Chrome: c = Ramp(ny, chrome); break; case Mat.Satin: c = Ramp(ny, satin); break; case Mat.Cover: c = Ramp(ny, satin) * 1.08; break;
            case Mat.Dark: c = C(21, 21, 23); break; case Mat.Rubber: c = Shade(C(42, 41, 42), ny); break; case Mat.White: c = Shade(C(204, 200, 190), ny); break; case Mat.Lens: c = Shade(C(196, 199, 200), ny); break; case Mat.Lamp: c = Shade(C(202, 206, 206), ny); break;
            case Mat.Amber: c = Shade(C(206, 122, 34), ny); break; case Mat.Red: c = Shade(C(134, 20, 18), ny); break; case Mat.Badge: c = Shade(C(188, 150, 74), ny); break; case Mat.Leather: c = Shade(C(122, 27, 28), ny); break; case Mat.Carpet: c = Shade(C(92, 20, 21), ny); break;
            case Mat.Wood: c = Shade(C(112, 72, 38), ny); break; case Mat.Black: c = Shade(C(34, 33, 35), ny); break; case Mat.Liner: c = Shade(C(118, 28, 29), ny); break; case Mat.Plate: c = Shade(C(196, 194, 184), ny); break; case Mat.Dial: c = Shade(C(38, 36, 33), ny); break; case Mat.Gauge: c = C(16, 16, 18); break;
            case Mat.Under: c = Shade(C(76, 73, 70), ny); break; default: c = Shade(C(90, 90, 90), ny); break;
        }
        double k = mat == Mat.Chrome || mat == Mat.Satin || mat == Mat.Cover ? 0.30 : mat == Mat.Under ? 0.60 : 0.40; return c * (k + (1 - k) * ao);
    }

    static readonly Dictionary<string, List<List<V2>>> words = new Dictionary<string, List<List<V2>>>();
    /// <summary>1 on the ink of a word written from (x, y) with this height.</summary>
    static double Ink(string w, double x, double y, double h, double weight, double soft = 0.0006) { List<List<V2>> l; lock (words) if (!words.TryGetValue(w, out l)) words[w] = l = Pen.Caps(w, 0.62, 0.26); double wide = w.Length * 0.88 - 0.26; if (x < -h * 0.3 || x > (wide + 0.3) * h || y < -h * 0.3 || y > h * 1.3) return 0; return 1 - Sm(weight - soft, weight + soft, Pen.Far(l, new V2(x / h, y / h)) * h); }
    static double Wide(string w, double h) { return (w.Length * 0.88 - 0.26) * h; }

    // ------------------------------------------------------------------ outside
    static V3 Car(V3 q, V3 n, double edge)
    {
        double wob = (Nn(q.x * 1.7 + 4, q.y * 1.7, q.z * 1.3, 3) - 0.5); V3 c = Ramp(n.y + wob * 0.10, Gold ? gold : black); double big = Nn(q.x * 2.3, q.y * 2.3 + 9, q.z * 1.1, 4), fine = Nn(q.x * 40, q.y * 46, q.z * 9, 3), grit = Nn(q.x * 70, q.y * 70 + 3, q.z * 70, 2); c = c * (0.90 + 0.14 * big + 0.09 * (fine - 0.5)); double f = Gold ? 1.35 : 1.0;
        // edges where the paint is thin
        c = Mix(c, C(104, 105, 110) * f, 0.60 * (1 - Sm(0.0015, 0.0075, edge)) * Sm(0.35, 0.65, Nn(q.x * 14, q.y * 14, q.z * 14 + 5, 3)));
        // road salt and mud thrown up from the wheels and along the sill
        double low = 1 - Sm(0.22, 0.56, q.y + (big - 0.5) * 0.20), sp = 0; foreach (double az in new[] { Cad.AxF, Cad.AxR }) { double dz = q.z - az, dy = q.y - 0.34, r = Sqrt(dz * dz + dy * dy); double t = (1 - Sm(0.40, 0.74, r)) * (0.5 + 0.5 * Sm(0.12, -0.18, dz)); if (t > sp) sp = t; } if (n.y > 0.7) sp = 0; double dirt = Max(low * 0.62, sp * 0.60) * (0.45 + 0.75 * Nn(q.x * 9, q.y * 9, q.z * 5, 4)); dirt += 0.30 * Max(low, sp) * Sm(0.62, 0.74, grit); c = Mix(c, C(126, 120, 111), dirt);
        // rust from the bottom up and round the arches
        double rl = Nn(q.x * 11 + 2, q.y * 15, q.z * 11, 4), rb = (1 - Sm(0.215, 0.30, q.y)) * 0.85; double hubF = Abs(Sqrt(Pow(q.z - Cad.AxF, 2) + Pow(q.y - 0.36, 2)) - 0.435), hubR = Abs(Sqrt(Pow(q.z - Cad.AxR, 2) + Pow(q.y - 0.36, 2)) - 0.435); rb = Max(rb, 0.8 * (1 - Sm(0.0, 0.055, Min(hubF, hubR)))); double ru = Sm(0.80 - 0.42 * rb, 0.92 - 0.40 * rb, rl) * Sm(0.05, 0.5, rb); c = Mix(c, Mix(C(70, 42, 28), C(108, 66, 40), Nn(q.x * 40, q.y * 40, q.z * 40, 2)), ru * 0.88);
        // a few stone chips
        c = Mix(c, C(150, 148, 144), 0.55 * Sm(0.80, 0.86, Nn(q.x * 95, q.y * 95, q.z * 95, 1)) * Sm(0.60, 0.8, Nn(q.x * 6, q.y * 6, q.z * 6 + 8, 2))); return c;
    }

    static V3 Wood(double along, double across, double seed) { double f = Nn(along * 7 + seed, across * 210 + 2.2 * Nn(along * 9, seed, 1, 2), seed, 4), g = Nn(along * 70, across * 700, seed, 2); V3 c = Mix(C(76, 45, 24), C(134, 90, 50), Sm(0.28, 0.72, f)); return c * (0.88 + 0.24 * g); }
    static V3 Hide(V3 q, double tone) { double a = Nn(q.x * 7, q.y * 7, q.z * 7, 4), b = Nn(q.x * 60, q.y * 60, q.z * 60, 2), cr = Abs(Nn(q.x * 16 + 7, q.y * 16, q.z * 16, 4) - 0.5); V3 c = Mix(C(98, 20, 22), C(142, 36, 36), a) * tone; c = c * (0.94 + 0.12 * b); return Mix(c, C(164, 74, 68), 0.28 * (1 - Sm(0.0, 0.016, cr)) * Sm(0.5, 0.75, Nn(q.x * 4, q.y * 4 + 3, q.z * 4, 2))); }
    static V3 Pleat(V3 q, double u, double w) { double t = u / w; t -= Floor(t); double e = Min(t, 1 - t) * w, r = Sin(PI * t); V3 c = Hide(q, 0.74 + 0.42 * r); return Mix(C(38, 8, 9), c, 0.15 + 0.85 * Sm(0.0010, 0.0050, e)); }
    static V3 Seam(V3 c, double d) { d = Abs(d); c = Mix(C(40, 9, 10), c, 0.2 + 0.8 * Sm(0.0008, 0.0042, d)); double st = Abs(d - 0.0075); return Mix(c, C(168, 84, 78), 0.35 * (1 - Sm(0.0006, 0.0018, st))); }
    static V3 Seat(string part, V3 q, V3 n)
    {
        double ax = Abs(q.x); bool front = part.EndsWith("F"), back = part.StartsWith("back"); if (back && n.z < -0.25) { V3 b = Hide(q, 0.82); b = Seam(b, q.y - 0.64); return Seam(b, ax - 0.655); }
        double x0 = 0.105, x1 = 0.640; V3 c; if (ax < x0 || ax > x1) c = Hide(q, 0.98); else { double w = (x1 - x0) / 10; c = Pleat(q, ax - x0, w); } c = Seam(c, ax - x0); c = Seam(c, ax - x1);
        if (back) { double y = front ? 0.800 : 0.775; if (ax < x1) { c = Seam(c, q.y - y); c = Seam(c, q.y - y - 0.022); if (q.y > y && q.y < y + 0.022) c = Hide(q, 1.0); } } else { double z = front ? 0.246 : -0.888; c = Seam(c, q.z - z); if (q.z > z || q.y < (front ? 0.44 : 0.41)) c = Hide(q, 0.92); }
        // where people sat for fifty years
        double sit = front ? Exp(-Pow((q.x + 0.38) / 0.17, 2)) * 0.30 + Exp(-Pow((q.x - 0.38) / 0.17, 2)) * 0.12 : 0.10; c = Mix(c, C(158, 66, 60), sit * Sm(0.35, 0.7, Nn(q.x * 9, q.y * 9, q.z * 9, 4))); return c;
    }

    static V3 Vent(double x, double y, double x0, double x1, double y0, double y1) { V3 c = C(17, 17, 18); double u = (y - y0) / (y1 - y0) * 5; u -= Floor(u); c = Mix(C(58, 58, 60), c, Sm(0.16, 0.34, u)); double mid = Abs(x - (x0 + x1) / 2), v = (x - x0) / 0.0145; v -= Floor(v); c = Mix(C(40, 40, 42), c, Sm(0.10, 0.22, v)); return mid < 0.0035 ? C(74, 74, 76) : c; }
    static double Frame(double x, double y, double x0, double x1, double y0, double y1, double w) { double d = Max(Max(x0 - x, x - x1), Max(y0 - y, y - y1)); return 1 - Sm(w * 0.5, w, Abs(d)); }
    static bool Inside(double x, double y, double x0, double x1, double y0, double y1) { return x > x0 && x < x1 && y > y0 && y < y1; }

    // the black window: speed above, revolutions and fuel below. The needles are the game's (they move); so are the clock's hands
    public const double SpeedA = -0.510, SpeedB = -0.195, RpmA = -0.510, RpmB = -0.372, FuelA = -0.290, FuelB = -0.195;
    static void Scale(ref V3 o, double x, double y, double x0, double x1, int parts, int big, double line, double tall, double low, double soft)
    {
        double t = (x - x0) / (x1 - x0) * parts, r = Round(t), d = Abs(t - r) / parts * (x1 - x0); if (r < 0 || r > parts) { r = Max(0, Min(parts, r)); d = Abs(x - (x0 + (x1 - x0) * r / parts)); }
        bool b = (int)r % big == 0; if (y < line && y > (b ? tall : low)) o = Mix(C(214, 210, 196), o, Sm(b ? 0.0005 : 0.0003, (b ? 0.0005 : 0.0003) + soft, d)); if (x > x0 - 0.0006 && x < x1 + 0.0006) o = Mix(C(190, 187, 176), o, Sm(0.0005, 0.0005 + soft, Abs(y - line)));
    }
    public static V3 Window(double x, double y, double soft)
    {
        V3 o = C(13, 13, 15), w = C(222, 218, 204), dim = C(150, 146, 136);
        Scale(ref o, x, y, SpeedA, SpeedB, Unit.Of(20, 24), 2, 0.8475, 0.8362, 0.8412, soft);
        for (int i = 0; i <= Unit.Of(10, 12); i++) { string f = (i * Unit.Of(20, 10)).ToString(); double h = 0.0088; o = Mix(o, w, Ink(f, x - (SpeedA + (SpeedB - SpeedA) * i / Unit.Of(10, 12) - Wide(f, h) / 2), y - 0.8528, h, 0.0008, soft)); }
        o = Mix(o, dim, Ink(Unit.Name, x + 0.3525 + Wide(Unit.Name, 0.0046) / 2, y - 0.8658, 0.0046, 0.0005, soft * 0.8));
        o = Mix(o, C(70, 70, 72), 0.9 * (1 - Sm(0.0002, 0.0002 + soft, Abs(y - 0.8302))) * Sm(-0.536, -0.530, x) * Sm(-0.169, -0.175, x));
        Scale(ref o, x, y, RpmA, RpmB, 12, 2, 0.8135, 0.8062, 0.8096, soft);
        for (int i = 0; i <= 6; i++) { string f = i.ToString(); double h = 0.0062; o = Mix(o, i >= 6 ? C(214, 70, 48) : w, Ink(f, x - (RpmA + (RpmB - RpmA) * i / 6 - Wide(f, h) / 2), y - 0.8178, h, 0.0006, soft)); }
        o = Mix(o, dim, Ink("RPM", x + 0.5365, y - 0.8118, 0.0040, 0.0004, soft * 0.8)); o = Mix(o, dim, Ink("X1000", x + 0.3655, y - 0.8118, 0.0030, 0.0003, soft * 0.7));
        Scale(ref o, x, y, FuelA, FuelB, 8, 4, 0.8135, 0.8062, 0.8096, soft);
        o = Mix(o, C(214, 70, 48), Ink("E", x - (FuelA - Wide("E", 0.0062) / 2), y - 0.8178, 0.0062, 0.0006, soft)); o = Mix(o, w, Ink("F", x - (FuelB - Wide("F", 0.0062) / 2), y - 0.8178, 0.0062, 0.0006, soft)); o = Mix(o, dim, Ink("FUEL", x - ((FuelA + FuelB) / 2 - Wide("FUEL", 0.0042) / 2), y - 0.8186, 0.0042, 0.0004, soft * 0.8));
        return o;
    }
    public static V3 Clock(double x, double y, double soft)
    {
        double r = Sqrt((x + 0.092) * (x + 0.092) + (y - 0.838) * (y - 0.838)), an = Atan2(x + 0.092, y - 0.838) / (2 * PI) * 12, d = Abs(an - Round(an)) * r * 2 * PI / 12; bool q = ((int)Round(an) + 12) % 3 == 0; V3 o = C(15, 15, 17);
        if (r > (q ? 0.0195 : 0.0212) - soft && r < 0.0255 + soft) o = Mix(o, C(206, 202, 188), (1 - Sm(q ? 0.0011 : 0.0007, (q ? 0.0011 : 0.0007) + soft, d)) * Sm((q ? 0.0195 : 0.0212) - soft, q ? 0.0195 : 0.0212, r) * (1 - Sm(0.0255, 0.0255 + soft, r))); return Mix(o, C(96, 94, 88), 1 - Sm(0.0003, 0.0003 + soft, Abs(r - 0.0278)));
    }

    static V3 Panel(V3 q)    {
        double x = q.x, y = q.y; V3 bright = C(176, 178, 180);
        if (x > 0.012)
        {
            // before the passenger: wood between two pairs of vents
            if (x < 0.128) return Hide(q, 0.98); V3 c = Wood(x, y, 4); if (Inside(x, y, 0.205, 0.335, 0.806, 0.860)) c = Vent(x, y, 0.205, 0.335, 0.806, 0.860); if (Inside(x, y, 0.605, 0.745, 0.806, 0.860)) c = Vent(x, y, 0.605, 0.745, 0.806, 0.860); if (Inside(x, y, 0.435, 0.505, 0.8285, 0.8395)) c = C(196, 194, 188) * (0.86 + 0.2 * Nn(x * 90, y * 90, 1, 2)); foreach (double e in new[] { 0.205, 0.335, 0.605, 0.745 }) c = Mix(c, bright, 0.9 * (1 - Sm(0.0008, 0.0022, Abs(x - e)))); if (y > 0.8605 || y < 0.8045) c = Hide(q, 0.9); return Mix(c, bright, 0.95 * Max(1 - Sm(0.0008, 0.0024, Abs(y - 0.8600)), 1 - Sm(0.0008, 0.0024, Abs(y - 0.8050))));
        }
        // before the driver: black, with wood, a band of figures and a row of switches
        V3 k = C(25, 25, 27) * (0.9 + 0.2 * Nn(x * 120, y * 120, 2, 2)); if (x < -0.716 || x > 0.004) return k; if (y > 0.878 || y < 0.694) return k;
        V3 o = k; if (y > 0.797) { if (x < -0.603) o = Vent(y, x, 0.694, 0.878, -0.704, -0.606); else if (x < -0.545 || x > -0.160) o = Wood(x, y, 9); else o = C(13, 13, 15); }
        else if (y > 0.767) o = x < -0.603 ? Vent(y, x, 0.694, 0.878, -0.704, -0.606) : C(19, 19, 21); else o = x < -0.603 ? Vent(y, x, 0.694, 0.878, -0.704, -0.606) : Wood(x, y, 15);
        if (Inside(x, y, -0.541, -0.164, 0.801, 0.874)) o = Window(x, y, 0.0006);
        if (Inside(x, y, -0.128, -0.056, 0.808, 0.868)) o = Clock(x, y, 0.0006);
        if (y > 0.770 && y < 0.794 && x > -0.595) { double t = (x + 0.595) / 0.074; int i = (int)Floor(t); t -= i; if (i < 8 && t > 0.12 && t < 0.88) { o = C(30, 30, 33); if (Abs(y - 0.782) < 0.0009 && t > 0.35 && t < 0.65) o = C(180, 176, 166); } }
        if (Inside(x, y, -0.345, -0.185, 0.704, 0.762)) { o = C(18, 18, 20); if (Inside(x, y, -0.320, -0.210, 0.722, 0.752)) { o = C(34, 40, 36); double t = (x + 0.32) / 0.011; if (Abs(t - Round(t)) < 0.09 && y > 0.732 && y < 0.742) o = C(178, 168, 120); if (Abs(x + 0.262) < 0.0010) o = C(196, 70, 34); } if (y < 0.717 && y > 0.707) { double t = (x + 0.32) / 0.022; t -= Floor(t); if (x > -0.32 && x < -0.21 && t > 0.12 && t < 0.88) o = C(150, 150, 150); } o = Mix(o, bright, Frame(x, y, -0.345, -0.185, 0.704, 0.762, 0.003)); }
        o = Mix(o, bright, Frame(x, y, -0.7065, -0.008, 0.6955, 0.8765, 0.0034)); foreach (double e in new[] { -0.6035, -0.5435, -0.1625 }) if (y > 0.797 || e < -0.6) o = Mix(o, bright, 0.85 * (1 - Sm(0.0006, 0.0020, Abs(x - e)))); foreach (double e in new[] { 0.7970, 0.7670 }) if (x > -0.6035 && x < -0.008) o = Mix(o, bright, 0.85 * (1 - Sm(0.0006, 0.0020, Abs(y - e)))); return o;
    }

    static V3 Card(V3 q, V3 n)
    {
        double z = q.z, y = q.y; V3 c = Hide(q, y > 0.86 ? 1.04 : 0.96), bright = C(182, 184, 186);
        // carpet at the bottom, wood under the shoulder, a bright moulding that climbs toward the front
        double line = z > 0.36 ? 0.375 + Min(0.23, (z - 0.36) * 1.9) : 0.375; if (y < 0.352) { c = Mix(C(66, 14, 15), C(104, 24, 25), Nn(z * 220, y * 220, 3, 2)); } c = Seam(c, y - 0.353);
        double wx1 = 0.265 - Max(0, 0.845 - y) * -0.9, wx0 = -0.600; if (y > 0.803 && y < 0.862 && z > wx0 && z < wx1) { c = Wood(z, y, 21); double d = Min(Min(y - 0.803, 0.862 - y), Min(z - wx0, wx1 - z)); c = Mix(bright, c, Sm(0.0018, 0.0036, d)); } else if (y > 0.796 && y < 0.869 && z > wx0 - 0.007 && z < wx1 + 0.007) c = c * 0.62;
        double g = Abs(y - line) * (z > 0.36 && z < 0.481 ? 0.47 : 1); if (z > -0.70 && z < 0.482) { c = Mix(c, c * 0.45, 1 - Sm(0.004, 0.011, g)); c = Mix(bright * (0.85 + 0.25 * Nn(z * 30, y * 30, 1, 2)), c, Sm(0.0032, 0.0050, g)); }
        if (Inside(z, y, 0.190, 0.282, 0.628, 0.684)) { c = C(52, 14, 15); c = Mix(c, bright, 0.8 * Frame(z, y, 0.190, 0.282, 0.628, 0.684, 0.003)); } if (Inside(z, y, -0.135, 0.000, 0.418, 0.448)) { c = z < -0.068 ? C(132, 20, 18) : C(208, 208, 204); c = Mix(c, bright, Frame(z, y, -0.135, 0.000, 0.418, 0.448, 0.003)); } c = Seam(c, y - 0.905); return c;
    }

    static V3 Plate(V3 q, bool front)
    {
        double x = front ? -q.x : q.x, y = q.y - (front ? 0.293 : 0.394), n = Nn(q.x * 30, q.y * 30, 7, 4); V3 c = Mix(C(214, 212, 202), C(196, 203, 210), Sm(0.05, 0.152, y)); double hill = 0.060 + 0.030 * Nn(x * 16, 1, 5, 4) + 0.012 * Nn(x * 60, 2, 5, 2); if (y < hill + 0.018 && y > 0.02) c = Mix(c, C(168, 182, 190), 0.55);
        V3 ink = C(38, 48, 74); double a = Ink("GREAT BEAR", x + Wide("GREAT BEAR", 0.015) / 2, y - 0.124, 0.015, 0.0014), b = Ink("GLDN-70", x + Wide("GLDN-70", 0.0455) / 2, y - 0.050, 0.0455, 0.0040, 0.0008), d = Ink("1970", x + Wide("1970", 0.013) / 2, y - 0.013, 0.013, 0.0012); c = Mix(c, ink, Max(a, Max(b, d)) * (0.78 + 0.22 * n)); double e = Min(Min(x + 0.1525, 0.1525 - x), Min(y, 0.152 - y)); c = Mix(c, ink, 0.8 * (1 - Sm(0.0006, 0.0014, Abs(e - 0.0055)))); foreach (double sx in new[] { -0.105, 0.105 }) { double r = Sqrt(Pow(x - sx, 2) + Pow(y - 0.138, 2)); if (r < 0.0065) c = C(88, 86, 84) * (r < 0.0045 ? 1 : 0.5); c = Mix(c, C(134, 84, 48), 0.6 * (1 - Sm(0.006, 0.016, r + (y > 0.138 ? 0.008 : 0) + 0.01 * n))); }
        c = Mix(c, C(128, 120, 108), 0.55 * Sm(0.45, 0.75, n) + 0.25 * (1 - Sm(0, 0.05, y))); return c;
    }

    // ------------------------------------------------------------------ wheels: rubber, whitewall and chrome, with snow stuck on them. The wheel turns: nothing here knows where 'up' is
    static double Zig(double t) { t -= Floor(t); return 4 * Abs(t - 0.5) - 1; }
    static V3 Wheel(Sheet h, V2 p, double ao)
    {
        V3 c, q; double share, bare, veil = 0.05, dirt = 1, ditch = 0, press = 0;
        if (h.Name == "wheelCover")
        {
            double r = p.Len; q = new V3(p.x, p.y, 5.1); c = Ramp(0.36, satin) * (1.02 + 0.10 * (Nn(r * 900, 1, 2, 2) - 0.5)); c = Mix(c, C(118, 110, 100), 0.34 * Sm(0.45, 0.8, Nn(q.x * 16, q.y * 16, 5, 4))); share = 0.02 + 0.36 * Sm(0.094, 0.126, r); veil = 0.12;
        }
        else
        {
            bool tyre = h.Name == "tyre"; double th = p.x / (tyre ? Cad.Tyre : Cad.RingR), a, r; Cad.At(tyre, p.y, out a, out r); q = Cad.Spot(tyre, th, r, p.y); share = Cad.Share(tyre, a, r);
            double n1 = Nn(q.x * 46, q.y * 46, q.z * 46, 3), n2 = Nn(q.x * 9 + 5, q.y * 9, q.z * 9, 4);
            if (tyre)
            {
                c = C(40, 39, 40) * (0.88 + 0.24 * n1); double along = th * Cad.Tyre / (PI * Cad.Tyre / 32), z = Zig(along), b = Abs(a);
                if (r > 0.3462)
                {
                    // five ribs worn grey, zigzag grooves between them
                    double g = 0; foreach (double at in new[] { -0.046, -0.0155, 0.0155, 0.046 }) g = Max(g, 1 - Sm(0.0024, 0.0040, Abs(a - at - 0.0042 * z))); double cut = (1 - Sm(0.05, 0.10, Abs(z))) * Sm(0.004, 0.008, Min(Min(Abs(a), Abs(b - 0.031)), 9)) * 0.55; c = Mix(C(58, 57, 57) * (0.88 + 0.24 * n1), C(17, 17, 18), Max(g, cut)); share = share + (0.98 - share) * g; ditch = g; press = Sm(0.3462, 0.3515, r);
                }
                else if (b > 0.070 && r > 0.330) { double g = 1 - Sm(0.10, 0.22, Abs(Zig(along + 0.5) - 1)); c = Mix(C(50, 49, 49), C(18, 18, 19), g); share = Max(share, 0.86 * g); }
                if (a > 0) { double w = Sm(0.2212, 0.2230, r) * (1 - Sm(0.2630, 0.2648, r)); c = Mix(c, Mix(C(203, 199, 188) * (0.92 + 0.14 * n1), C(138, 130, 118), 0.12 + 0.40 * Sm(0.50, 0.80, Nn(q.x * 13, q.y * 13 + 4, q.z * 13, 4))), w); c = Mix(c, C(34, 33, 34), 0.75 * (1 - Sm(0.0006, 0.0022, Min(Abs(r - 0.2642), Abs(r - 0.2218))))); }
                c = Mix(c, C(112, 107, 100), 0.10 + 0.24 * Sm(0.35, 0.72, n2)); veil = 0.07;
            }
            else if (r > 0.1929) { double k = a < 0.1055 && r > 0.199 ? 0.75 : r > 0.1985 ? 0.35 : -0.5; c = Ramp(k * Cos(2 * th) * 0.9 + 0.12, chrome); c = Mix(c, C(112, 92, 72), 0.40 * Sm(0.60, 0.82, n2)); veil = 0; }
            else { c = C(30, 29, 31) * (0.88 + 0.24 * n1); c = Mix(c, C(96, 90, 84), 0.30 * Sm(0.35, 0.72, n2)); }
            if (tyre) dirt = 1 - 0.55 * Sm(0.335, 0.350, r);
        }
// packed snow with a crumbling edge, then loose grains farther out, then a breath of frost over everything
        bare = Cad.Bare(q, false); double d = share - bare, crumb = Nn(q.x * 150, q.y * 150, q.z * 150, 3) - 0.5, speck = Nn(q.x * 300 + 9, q.y * 300, q.z * 300, 2), body = Sm(-0.10, 0.16, d + 0.62 * crumb), halo = 0.46 * Sm(-0.62, 0.02, d) * (0.55 + 0.75 * speck), loose = Sm(0.50 + 0.30 * Sm(0, 0.42, -d), 0.66 + 0.30 * Sm(0, 0.42, -d), speck) * Sm(-0.50, -0.02, d) * 0.78, m = Max(body, Max(halo, Max(loose, veil * (0.5 + 1.0 * speck))));
        c = c * ((0.60 + 0.40 * ao) * (1 - 0.22 * Sm(-0.22, -0.02, d) * (1 - m))); double lump = Nn(q.x * 62 + 3, q.y * 62, q.z * 62, 3), deep = Sm(0.0, 0.42, d); V3 sn = Mix(C(206, 215, 226), C(250, 252, 255), 0.25 + 0.50 * deep + 1.0 * (lump - 0.36)); sn = Mix(sn, C(176, 171, 164), dirt * (0.03 + 0.30 * Sm(0.50, 0.80, Nn(q.x * 8, q.y * 8 + 20, q.z * 8, 4))) * (1 - 0.6 * deep)); sn = sn * ((0.88 + 0.12 * ao) * (1 - 0.64 * press * ditch * (1 - ditch))); return Mix(c, sn, m * (1 - 0.15 * press * (1 - ditch)));
    }

    /// <summary>The colour of a point of a sheet. q = where it is on the car, n = where it looks, edge = how far the rim of the sheet is.</summary>
    public static V3 At(Sheet h, V2 p, V3 q, V3 n, double ao, double edge)
    {
        V3 c; double k = 0.40;
        switch (h.Name)
        {
            case "fenderF": case "fenderTop": case "quarter": case "hipTop": case "deckFixed": case "pillar": case "door": case "deckLid": case "lidFace": c = Car(q, n, edge); break;
            case "roof": c = Car(q, n, edge); break;
            case "hood": c = Car(q, n, edge); { double strip = 1 - Sm(0.0032, 0.0046, Abs(q.x)); if (q.z < 2.42 && q.z > 0.70) c = Mix(c, Swatch(Mat.Chrome, 1, 0.55 + 6 * q.x * 10), strip); } break;
            case "plateF": case "plateR": c = Plate(q, h.Name == "plateF"); k = 0.55; break;
            case "grille": case "grilleLow": c = C(20, 20, 22); break;
            case "bezel": c = Ramp(n.y + 0.35 * Nn(q.x * 12, q.y * 12, 1, 2), satin); break;
            case "tyre": case "wheelRing": case "wheelCover": return Wheel(h, p, ao);
            case "mirror": case "mirrorIn": { double t = (p.y - h.Y0) / (h.Y1 - h.Y0) + 0.05 * (Nn(p.x * 22, 1, 2, 2) - 0.5); c = Mix(Mix(C(196, 198, 200), C(158, 163, 167), t * 2), C(104, 112, 116), Sm(0.42, 0.50, t)); c = Mix(c, Mix(C(170, 182, 194), C(208, 214, 220), (t - 0.55) * 2.2), Sm(0.52, 0.62, t)); break; }
            case "cup": c = C(30, 30, 32); break;
            case "floor": { double w = Nn(q.x * 260, q.z * 260, 1, 2), b = Nn(q.x * 5, q.z * 5, 4, 4); c = Mix(C(70, 15, 16), C(112, 26, 27), w) * (0.78 + 0.40 * b); foreach (double s in new[] { -0.395, 0.395 }) if (Inside(q.x, q.z, s - 0.20, s + 0.20, 0.20, 0.56)) { double e = Min(0.20 - Abs(q.x - s), Min(q.z - 0.20, 0.56 - q.z)), r = q.z * 60; r -= Floor(r); c = C(58, 17, 19) * (e < 0.012 ? 1.15 : 0.86 + 0.24 * Sm(0.2, 0.5, r)); } double mud = Sm(0.52, 0.74, Nn(q.x * 6 + 9, q.z * 6, 2, 4)); c = Mix(c, C(112, 104, 96), 0.38 * mud * Sm(-0.3, 0.2, q.z)); break; }
            case "seatF": case "backF": case "seatR": case "backR": c = Seat(h.Name, q, n); break;
            case "headrest": { double e = Min(Abs(Abs(q.x) - 0.265), Abs(Abs(q.x) - 0.525)); c = Hide(q, 1.0); c = Seam(c, e); break; }
            case "dash": if (q.y > 0.9195 && !(q.z < 0.349 && q.y < 0.921)) { c = Hide(q, 1.02); c = Mix(c, C(150, 82, 76), 0.38 * Sm(0.45, 0.72, q.z)); if (q.x < 0.10) c = Seam(c, q.z - 0.372); } else if (h.Y1 > 0.224 && h.Y1 < 0.236) c = Panel(q); else if (q.x < 0.012 && q.x > -0.722) c = C(27, 27, 29) * (0.9 + 0.2 * Nn(q.x * 90, q.y * 90, q.z * 90, 2)); else c = Hide(q, 0.92); break;
            case "card": c = Card(q, n); break;
            case "glove": { c = Hide(q, 0.94); double e = Min(Min(q.x - 0.235, 0.640 - q.x), Min(q.y - 0.620, 0.738 - q.y)); c = c * (0.6 + 0.4 * Sm(0, 0.006, e)); c = Seam(c, e - 0.012); break; }
            case "ceiling": { double w = Nn(q.x * 180, q.z * 180, 5, 2); c = C(112, 34, 34) * (0.88 + 0.2 * w) * (0.9 + 0.2 * Nn(q.x * 3, q.z * 3, 5, 3)); foreach (double z in new[] { -0.22, -0.56, -0.90 }) c = c * (0.62 + 0.38 * Sm(0, 0.007, Abs(q.z - z))); break; }
            case "shelf": c = Hide(q, 0.8); if (q.z < -1.60 && Abs(Abs(q.x) - 0.42) < 0.13) { double r = q.x * 90; r -= Floor(r); c = C(24, 22, 22) * (r < 0.3 ? 1.6 : 1); } else c = Mix(c, C(150, 92, 84), 0.35); break;
            case "visor": c = C(120, 38, 37) * (0.92 + 0.16 * Nn(q.x * 70, q.y * 70, q.z * 70, 2)); break;
            case "quarterIn": c = Hide(q, 0.92); if (q.y > 0.742 && q.y < 0.802 && q.z < -0.80 && q.z > -1.02) { c = Wood(q.z, q.y, 33); c = Mix(c, C(178, 180, 182), Frame(q.z, q.y, -1.02, -0.80, 0.742, 0.802, 0.004)); } break;
            case "hoodIn": { double pad = Sm(0.055, 0.075, Abs(p.x)) * Sm(0.80, 0.78, Abs(p.x)) * Sm(0.72, 0.74, p.y) * Sm(2.28, 2.26, p.y) * Sm(0.030, 0.050, Abs(p.y - 1.50)); c = Mix(C(66, 66, 69), C(50, 46, 43) * (0.8 + 0.4 * Nn(p.x * 60, p.y * 60, 3, 3)), pad); double q8 = (p.x + p.y) * 9, q9 = (p.x - p.y) * 9; q8 -= Floor(q8); q9 -= Floor(q9); if (pad > 0.9 && (Min(q8, 1 - q8) < 0.035 || Min(q9, 1 - q9) < 0.035)) c = c * 0.72; k = 0.75; break; }
            case "lidIn": case "lidFaceIn": c = C(44, 44, 47) * (0.85 + 0.3 * Nn(p.x * 6, p.y * 6, 3, 4)); k = 0.75; break;
            default: c = h.Mat == Mat.Liner || h.Mat == Mat.Leather ? Hide(q, 0.95) : Swatch(h.Mat, 1, n.y); break;
        }
        return c * (k + (1 - k) * ao);
    }
}