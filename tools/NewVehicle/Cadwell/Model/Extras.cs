using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>Pieces the game needs that are not part of the car's own look: snow lying on it, lamps when they are lit, faces of the gauges.</summary>
static partial class Cad
{
    /// <summary>Pieces with their own texture coordinates; they throw no shade on the car's picture.</summary>
    public static readonly Dictionary<string, Mesh3> Loose = new Dictionary<string, Mesh3>();
    // the picture of the gauges: 1024 x 512; the window is its top band, the clock under it (real metres)
    public const double WinX0 = -0.541, WinX1 = -0.164, WinY0 = 0.801, WinY1 = 0.874, ClkX0 = -0.128, ClkX1 = -0.056, ClkY0 = 0.808, ClkY1 = 0.868, DashDpm = 1024 / (WinX1 - WinX0);
    public const int DashW = 1024, DashH = 512, ClkTop = 210;
    static V3 DashAt(double x, double y, double off) { V3 n = new V3(0, 0.0417, -1).Unit; return new V3(x, y, 0.429 + (y - 0.805) * 0.0417) + n * off; }

    public static Mesh3 SnowOn(Func<V2, V3> at, double side, Func<double, double, V2> spot, double wide, double lng, int nu, int nv, double thick, double seed)
    {
        Func<double, double> sp = t => 0.5 - 0.5 * Cos(PI * t); Func<double, double, V3> f = (a, b) =>
        {
            double u = sp(a), v = sp(b); V2 p = spot(u, v); double d = Min(Min(u, 1 - u) * wide, Min(v, 1 - v) * lng), e = Pow(Sm(0, 0.13, d + 0.03 * (Nz.F(p.x * 5 + seed, p.y * 5, 2, 2) - 0.5) * Sm(0, 0.03, d)), 0.62), h = -0.007 + (thick * (0.72 + 0.62 * Nz.F(p.x * 2.6 + seed, p.y * 2.6, seed, 3)) + 0.007) * e;
            return at(p) + Mesh3.Normal(at, p, side) * h;
        };
        var m = new Mesh3(); m.Grid(f, nu, nv, 1, Mat.White); V3 s = new V3(0, 0, 0); foreach (V3 n in m.N) s = s + n; if (s.y < 0) { m = new Mesh3(); m.Grid(f, nu, nv, -1, Mat.White); } double z0 = 1e9; foreach (V3 q in m.P) z0 = Min(z0, q.z); for (int i = 0; i < m.P.Count; i++) m.U[i] = new V2(0.5 + m.P[i].x * 0.6, (m.P[i].z - z0) * 0.6); return m;     // never below 0 nor above 1: the file only keeps that much
    }

    public static void Extras()
    {
        Loose.Clear();
        // snow: hood, lid of the trunk, roof. It thins out to nothing at its edges and sinks a little under the paint there
        Loose["snow_hood"] = SnowOn(Hood, -1, (u, v) => { double z = 0.72 + 1.66 * v, x = Min(0.80, hoodX(z) - 0.035); return new V2(-x + 2 * x * u, z); }, 1.6, 1.66, 16, 16, 0.050, 3);
        Func<double, double> lid = C(0, -2.095, 0.12, -2.060, 0.25, -2.013, 0.40, -1.970, 0.553, -1.920, 0.656, -1.816, 0.75, -1.690);
        Loose["snow_trunk"] = SnowOn(Deck, -1, (u, v) => { double x = (u * 2 - 1) * 0.745, z0 = -2.715, z1 = lid(Abs(x)); return new V2(x, z0 + (z1 - z0) * v); }, 1.49, 0.8, 16, 12, 0.055, 11);
        Loose["snow_roof"] = SnowOn(Roof, -1, (u, v) => { double k = u * 2 - 1, zf = 0.135 - 0.03, zb = -1.275 + 0.03, x0 = 0.60 * k; double f = wtZ(Abs(x0)) - 0.035, r = btZ(Abs(x0) * 0.95) + 0.035, z = r + (f - r) * v, x = k * (RoofEdgeX(Max(zb, Min(zf, z))) - 0.045); return new V2(x, z); }, 1.2, 1.5, 16, 14, 0.060, 23);
        // lit lamps: the glass of the four headlights and of the two tail lamps, a little in front of the glass
        var gh = new Mesh3(); foreach (double cx in new[] { 0.5325, 0.6905 }) gh.Lathe(new V3(cx, 0.634, 2.3765), new V3(0, 0, 1), 20, Mat.Lamp, 0.012, 0.0655, 0.020, 0.050, 0.026, 0.028, 0.028, 0.0001); gh.Mirror(0, 0); Loose["glow_head"] = gh;
        var gt = new Mesh3(); { V3 ot = new V3(0.898, 0.848, -2.793), it = new V3(0.868, 0.847, -2.793), ob = new V3(0.905, 0.630, -2.961), ib = new V3(0.856, 0.622, -2.930); var S = new List<V3[]>(); for (int i = 0; i <= 4; i++) { double k = i / 4.0; V3 a = it + (ib - it) * k, b = ot + (ob - ot) * k, w = new V3(0.2, 0.35, -0.9).Unit; double p = 0.012 * (i == 0 || i == 4 ? 0.3 : 1) + 0.0028; S.Add(new[] { a + w * 0.0028, a + (b - a) * 0.30 + w * p, a + (b - a) * 0.75 + w * p, b + w * 0.0028 }); } gt.Loft(S, new[] { false, true, true, false }, 2, 1, -1, Mat.Red, false); } gt.Mirror(0, 0); Loose["glow_tail"] = gt;
        // faces of the gauges and of the clock: they light up
        var df = new Mesh3(); Action<double, double, double, double, double> face = (x0, x1, y0, y1, top) => { V3 n = new V3(0, 0.0417, -1).Unit; int i = df.Add(DashAt(x0, y0, 0.0011), n); df.Add(DashAt(x1, y0, 0.0011), n); df.Add(DashAt(x1, y1, 0.0011), n); df.Add(DashAt(x0, y1, 0.0011), n); double w = (x1 - x0) * DashDpm / DashW, h = (y1 - y0) * DashDpm / DashH, t = 1 - top / DashH; df.U[i] = new V2(0, t - h); df.U[i + 1] = new V2(w, t - h); df.U[i + 2] = new V2(w, t); df.U[i + 3] = new V2(0, t); df.Tri(i, i + 1, i + 2, Mat.Dial); df.Tri(i, i + 2, i + 3, Mat.Dial); df.Orient(); };
        face(WinX0, WinX1, WinY0, WinY1, 0); face(ClkX0, ClkX1, ClkY0, ClkY1, ClkTop); Loose["dashface"] = df;
        foreach (var l in Loose) l.Value.Orient();
    }
}