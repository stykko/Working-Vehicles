using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;

/// <summary>
/// The wheel of the light model, around its own middle (+x = the outer side): tyre, chrome ring, the hollow behind it and the cover, with the snow
/// that a car on these roads never loses. It turns, so nothing on it depends on where 'up' is; half a turn is drawn and used twice.
/// </summary>
static partial class Cad
{
    public const double RingR = 0.170;
    sealed class Section { public double[] S; public Func<double, double> A, R; public double Len; }
    static Section Cut(bool smooth, params double[] q) { int n = q.Length / 2; var s = new double[n]; var a = new double[n * 2]; var r = new double[n * 2]; for (int i = 0; i < n; i++) { if (i > 0) s[i] = s[i - 1] + Sqrt(Pow(q[i * 2] - q[i * 2 - 2], 2) + Pow(q[i * 2 + 1] - q[i * 2 - 1], 2)); a[i * 2] = r[i * 2] = s[i]; a[i * 2 + 1] = q[i * 2]; r[i * 2 + 1] = q[i * 2 + 1]; } return new Section { S = s, A = smooth ? C(a) : L(a), R = smooth ? C(r) : L(r), Len = s[n - 1] }; }
    // along the axle, radius: from the inner bead over the tread to the outer bead; then over the chrome ring and down into the hollow
    static readonly Section tyreCut = Cut(true, -0.085, 0.200, -0.100, 0.235, -0.108, 0.275, -0.100, 0.320, -0.086, 0.343, -0.070, 0.353, -0.035, 0.3545, 0, 0.355, 0.035, 0.3545, 0.070, 0.353, 0.086, 0.343, 0.0945, 0.332, 0.100, 0.320, 0.1040, 0.302, 0.1065, 0.285, 0.1085, 0.264, 0.1090, 0.250, 0.1072, 0.236, 0.1040, 0.222, 0.0980, 0.206);
    static readonly Section ringCut = Cut(false, 0.0960, 0.2065, 0.1040, 0.2040, 0.1060, 0.1990, 0.1030, 0.1930, 0.1000, 0.1925, 0.1000, 0.1310);
    static readonly Func<double, double> coverX = L(0.0380, 0.1230, 0.0900, 0.1190, 0.1250, 0.1130);
    public static void At(bool tyre, double s, out double a, out double r) { Section c = tyre ? tyreCut : ringCut; a = c.A(s); r = c.R(s); }

    // ---- snow
    static double[] Table(int oct) { var l = new double[60000]; uint h = 12345; Func<double> rnd = () => { h = h * 1664525u + 1013904223u; return (h >> 8) / 16777216.0; }; for (int i = 0; i < l.Length; i++) l[i] = Nz.F(rnd() * 300, rnd() * 300, rnd() * 300, oct); Array.Sort(l); return l; }
    static readonly double[] coarse = Table(2), fine = Table(5);
    static double Rank(double[] t, double v) { int lo = 0, hi = t.Length; while (lo < hi) { int k = (lo + hi) / 2; if (t[k] < v) lo = k + 1; else hi = k; } return lo / (double)t.Length; }
    /// <summary>A place on the wheel for the noise: the circle closes after half a turn.</summary>
    public static V3 Spot(bool tyre, double th, double r, double s) { return new V3(Cos(2 * th) * r * 0.5, Sin(2 * th) * r * 0.5, s + (tyre ? 0 : tyreCut.Len)); }
    /// <summary>From 0 to 1, evenly spread: snow lies where this is below the share of the place.</summary>
    public static double Bare(V3 q, bool shape) { double x = q.x * 15 + 7.3, y = q.y * 15 + 2.1, z = q.z * 15 + 4.7; return shape ? Rank(coarse, Nz.F(x, y, z, 2)) : Rank(fine, Nz.F(x, y, z, 5)); }
    // it gathers in rings: on the tread and its shoulder, at the foot of the whitewall and in the outer corner of the hollow; the rest is only dusted
    static readonly Func<double, double> shareSide = L(0.206, 0.62, 0.213, 0.46, 0.224, 0.12, 0.236, 0.05, 0.256, 0.06, 0.268, 0.16, 0.292, 0.30, 0.312, 0.62, 0.328, 0.84, 0.346, 0.84, 0.3505, 0.54, 0.355, 0.44), shareHollow = L(0.131, 0.44, 0.137, 0.26, 0.146, 0.10, 0.158, 0.24, 0.172, 0.60, 0.183, 0.86, 0.1926, 0.95), heapSide = L(0.206, 0.0040, 0.240, 0.0040, 0.280, 0.0065, 0.310, 0.0090, 0.332, 0.0080, 0.346, 0.0055, 0.3535, 0.0035);
    /// <summary>How much of a place is under snow.</summary>
    public static double Share(bool tyre, double a, double r) { if (!tyre) return r > 0.1926 ? 0.16 : shareHollow(r); return a < -0.080 && r < 0.346 ? 0.58 : shareSide(r); }
    static double Smooth(double a, double b, double v) { double t = Max(0, Min(1, (v - a) / (b - a))); return t * t * (3 - 2 * t); }
    static double Heap(bool tyre, double th, double s)
    {
        double a, r; At(tyre, s, out a, out r); double k = Smooth(-0.04, 0.55, Share(tyre, a, r) - Bare(Spot(tyre, th, r, s), true)); Section c = tyre ? tyreCut : ringCut;
        if (tyre) return k * (a < -0.080 && r < 0.346 ? 0.011 : heapSide(r)) * Smooth(0, 0.012, s) * Smooth(0, 0.010, c.Len - s); return k * (r > 0.1926 ? 0.0025 * Smooth(0, 0.004, s) : 0.0110 * Smooth(0.135, 0.180, r) + 0.0030);
    }
    static V3 On(bool tyre, V2 p)
    {
        Section c = tyre ? tyreCut : ringCut; double th = p.x / (tyre ? Tyre : RingR), s = Max(0, Min(c.Len, p.y)), h = 1e-4, a = c.A(s), r = c.R(s), da = c.A(Min(c.Len, s + h)) - c.A(Max(0, s - h)), dr = c.R(Min(c.Len, s + h)) - c.R(Max(0, s - h)), l = Sqrt(da * da + dr * dr), t = Heap(tyre, th, s);
        a += -dr / l * t; r += da / l * t; return new V3(a, r * Cos(th), r * Sin(th));
    }

    static int WheelSheet(string name, int mat, double fine, double x0, double y0, double x1, double y1, Func<V2, V3> at) { Mesh3.Sheets.Add(new Sheet { Name = name, At = at, Side = 1, Mat = mat, Fine = fine, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, Edge = Mesh3.Pts(x0, y0, x1, y0, x1, y1, x0, y1), Holes = new List<List<V2>>() }); return Mesh3.Sheets.Count - 1; }

    static void Wheel(Mesh3 m)
    {
        if (Fine) { CleanWheel(m); return; }
        const int K = 24; V3 c = new V3(0, 0, 0), ax = new V3(1, 0, 0);
        int t = WheelSheet("tyre", Mat.Rubber, 1.15, 0, 0, PI * Tyre, tyreCut.Len, p => On(true, p)), g = WheelSheet("wheelRing", Mat.Black, 1.15, 0, 0, PI * RingR, ringCut.Len, p => On(false, p)), v = WheelSheet("wheelCover", Mat.Cover, 1.0, -0.125, -0.125, 0.125, 0.125, p => new V3(coverX(p.Len), p.x, p.y));
        m.Turned(t, K, tyreCut.S); double[] s = ringCut.S; m.Turned(g, K, new[] { s[0], s[1], s[2], s[3] }); m.Turned(g, K, new[] { s[3], s[4], s[4] + 0.012, s[4] + 0.028, s[4] + 0.045, s[5] });
        double[] rr = { 0.125, 0.108, 0.090, 0.038 }; int b = m.P.Count; for (int i = 0; i <= 2 * K; i++) foreach (double r in rr) { double th = PI * i / K; V2 q = new V2(Cos(th) * r, Sin(th) * r); int id = m.Add(Mesh3.Sheets[v].At(q), Mesh3.Normal(Mesh3.Sheets[v].At, q * 0.999, 1)); m.U[id] = q; }
        for (int i = 0; i < 2 * K; i++) for (int j = 0; j + 1 < rr.Length; j++) { int a = b + i * rr.Length + j, d = a + rr.Length; m.Facing(a, d, d + 1, Mat.Cover, v); m.Facing(a, d + 1, a + 1, Mat.Cover, v); }
        m.Lathe(c, ax, 2 * K, Mat.Chrome, 0.1000, 0.1330, 0.1130, 0.1320, 0.1150, 0.1290, 0.1130, 0.1250); m.Lathe(c, ax, 24, Mat.Chrome, 0.1230, 0.0384, 0.1270, 0.0370, 0.1280, 0.0310); m.Lathe(c, ax, 24, Mat.Badge, 0.1280, 0.0310, 0.1310, 0.0001); m.Lathe(c, ax * -1, 24, Mat.Under, -0.02, 0.2, 0.0, 0.1, 0.01, 0.0001);
    }

    /// <summary>How near the turned wheel comes to the bodywork: the deepest point inside the ring that the rolling tyre sweeps, for each steering angle.</summary>
    public static void Clear()
    {
        var top = new Dictionary<int, double>(); foreach (bool snow in new[] { false, true })
        {
            top.Clear(); for (int i = 0; i <= 260; i++) { double s = tyreCut.Len * i / 260; for (int k = 0; k < 120; k++) { V3 q = snow ? On(true, new V2(PI * Tyre * k / 120, s)) : new V3(tyreCut.A(s), tyreCut.R(s), 0); double r = Sqrt(q.y * q.y + q.z * q.z); int c = (int)Floor(q.x * 500); double o; if (!top.TryGetValue(c, out o) || r > o) top[c] = r; } }
            Console.WriteLine((snow ? "with snow" : "bare tyre") + $": widest {top.Values.Max():0.0000} m, from {top.Keys.Min() * 0.002:0.000} to {(top.Keys.Max() + 1) * 0.002:0.000} along the axle");
            foreach (bool front in new[] { true, false }) foreach (int deg in front ? new[] { -40, -34, -28, -20, -10, 0, 10, 20, 28, 34, 40 } : new[] { 0 })
            {
                double an = deg * PI / 180, ca = Cos(an), sa = Sin(an); var all = new Dictionary<string, (double, V3)>(); V3 hub = new V3(front ? 0.826 : 0.824, HubY + 0.008, front ? AxF : AxR);
                foreach (var pc in Piece) { if (pc.Key == "wheel" || pc.Key.StartsWith("glass")) continue; Mesh3 m = pc.Value; for (int t = 0; t < m.M.Count; t++) { V3 A = m.P[m.T[t * 3]], B = m.P[m.T[t * 3 + 1]], D = m.P[m.T[t * 3 + 2]]; if ((A - hub).Len > 0.9) continue; string who = pc.Key + " " + (m.C[t] >= 0 ? Mesh3.Sheets[m.C[t]].Name : "mat " + m.M[t]); int n = Max(1, (int)Ceiling(Max((A - B).Len, Max((B - D).Len, (D - A).Len)) / 0.012)); for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) { V3 p = A + (B - A) * (i / (double)n) + (D - A) * (j / (double)n), q = p - hub; double x = q.x * ca - q.z * sa, z = q.x * sa + q.z * ca, r = Sqrt(q.y * q.y + z * z), o; if (r < 0.17 || !top.TryGetValue((int)Floor(x * 500), out o)) continue; (double, V3) w; if (!all.TryGetValue(who, out w) || o - r > w.Item1) all[who] = (o - r, p); } } }
                Console.WriteLine($"   {(front ? "front" : "rear")} {deg,4} degrees: " + string.Join("; ", all.Where(w => w.Value.Item1 > -0.015).OrderByDescending(w => w.Value.Item1).Take(7).Select(w => $"{w.Key} {w.Value.Item1 * 1000:0} mm at {w.Value.Item2.x:0.000} {w.Value.Item2.y:0.000} {w.Value.Item2.z:0.000}")));
            }
        }
    }
}

public sealed partial class Mesh3
{
    /// <summary>A sheet that goes round the axle: k pieces for the half turn that is drawn, then the same again for the other half. rows = where it is cut along its section.</summary>
    public void Turned(int sheet, int k, double[] rows)
    {
        Sheet h = Sheets[sheet]; int n = rows.Length, all = 2 * k; double w = h.X1; var at = new V3[all, n]; for (int i = 0; i < all; i++) for (int j = 0; j < n; j++) { V3 q = h.At(new V2(w * (i % k) / k, rows[j])); at[i, j] = i < k ? q : new V3(q.x, -q.y, -q.z); }
        int b = P.Count; for (int half = 0; half < 2; half++) for (int i = 0; i <= k; i++) for (int j = 0; j < n; j++) { int g = (half * k + i) % all; int id = Add(at[g, j], V3.Cross(at[(g + 1) % all, j] - at[(g + all - 1) % all, j], at[g, Math.Min(n - 1, j + 1)] - at[g, Math.Max(0, j - 1)]) * h.Side); U[id] = new V2(w * i / k, rows[j]); }
        for (int half = 0; half < 2; half++) for (int i = 0; i < k; i++) for (int j = 0; j + 1 < n; j++) { int a = b + (half * (k + 1) + i) * n + j, c = a + n; Facing(a, c, c + 1, h.Mat, sheet); Facing(a, c + 1, a + 1, h.Mat, sheet); }
    }
    public void Facing(int a, int b, int c, int mat, int sheet) { Both(a, b, c, mat, sheet); }
}