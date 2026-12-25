using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using static System.Math;

/// <summary>
/// Paints a simple car the way the game's artists painted theirs: broad strokes of one colour, lighter in the middle of a panel and blue-black
/// toward its edges, pale worn corners, drawn gaps, salt and mud low down. No shine at all: the light comes from the game.
/// </summary>
static class Easel
{
    /// <summary>One sheet while it is being painted. In: 1 = on the sheet, 2 = just outside (painted too, so no seam shows).</summary>
    public sealed class Can
    {
        public Sh S; public string Of, Name, Look; public int w, h; public double Px; public bool Round, Out; public uint Seed; public V3[] R; public double[] K;
        public V3[] P, N, C, F; public V2[] Q; public byte[] In; public float[] Gap, Worn, Deep, Ao;
        public double Near(int i) { return Min(Gap[i], Min(Worn[i], Deep[i])); }
    }
    const int Pad = LowMain.Pad;
    public static double Sm(double a, double b, double v) { double t = (v - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
    public static V3 Mix(V3 a, V3 b, double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return a * (1 - t) + b * t; }
    public static V3 C(double r, double g, double b) { return new V3(r / 255, g / 255, b / 255); }
    static double Rnd(uint a, uint b) { unchecked { uint h = a * 374761393u + b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2654435761u; return (h ^ (h >> 15)) / 4294967296.0; } }

    // ------------------------------------------------------------------ colours: dark, middle, light, worn
    public static V3[] R(params double[] v) { var o = new V3[v.Length / 3]; for (int i = 0; i < o.Length; i++) o[i] = C(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]); return o; }
    public static readonly Dictionary<string, V3[]> Ramps = new Dictionary<string, V3[]> {
        { "paint", R(20, 21, 25, 40, 43, 49, 70, 74, 83, 124, 129, 138) }, { "trunkface", R(16, 17, 20, 34, 37, 42, 61, 65, 73, 112, 117, 126) }, { "roof", R(20, 21, 24, 37, 39, 44, 60, 63, 70, 104, 108, 116) },
        { "bumper", R(42, 44, 48, 84, 87, 92, 130, 133, 137, 178, 181, 184) }, { "grey", R(40, 42, 46, 80, 83, 88, 124, 127, 131, 172, 175, 178) }, { "trim", R(58, 61, 66, 108, 112, 118, 156, 160, 165, 196, 199, 202) },
        { "dark", R(13, 13, 15, 27, 28, 31, 48, 50, 54, 92, 95, 100) }, { "under", R(20, 20, 21, 38, 38, 39, 58, 57, 57, 92, 90, 88) }, { "jamb", R(17, 19, 22, 34, 37, 43, 58, 63, 71, 110, 116, 126) },
        { "bay", R(18, 19, 21, 38, 40, 43, 62, 65, 69, 112, 115, 119) }, { "bowl", R(16, 16, 17, 34, 34, 35, 55, 55, 56, 92, 92, 92) }, { "hoodin", R(18, 19, 22, 37, 40, 45, 60, 64, 71, 112, 117, 125) },
        { "rubber", R(15, 15, 16, 31, 31, 33, 52, 52, 54, 88, 89, 91) }, { "tread", R(17, 17, 18, 34, 34, 36, 56, 57, 59, 120, 125, 131) }, { "wheel", R(15, 15, 16, 31, 31, 33, 52, 52, 54, 88, 89, 91) }, { "wheelin", R(13, 13, 14, 27, 27, 28, 46, 46, 47, 82, 82, 83) },
        { "cap", R(40, 41, 43, 82, 84, 87, 126, 128, 130, 170, 172, 174) }, { "hub", R(18, 18, 20, 38, 38, 41, 66, 67, 71, 124, 126, 130) }, { "lamp", R(110, 110, 102, 164, 163, 150, 206, 205, 190, 230, 229, 218) }, { "cornerlamp", R(104, 103, 96, 152, 150, 139, 190, 188, 175, 220, 218, 206) },
        { "tail", R(46, 12, 12, 104, 24, 22, 148, 40, 34, 190, 88, 76) }, { "plate", R(84, 84, 80, 140, 140, 133, 176, 175, 166, 204, 203, 194) }, { "grille", R(9, 9, 10, 19, 20, 22, 34, 36, 39, 70, 73, 78) },
        { "seat", R(35, 16, 17, 78, 36, 35, 116, 62, 57, 154, 104, 96) }, { "vinyl", R(30, 14, 15, 66, 31, 30, 99, 52, 48, 140, 91, 84) }, { "card", R(31, 14, 15, 69, 32, 31, 104, 55, 51, 143, 95, 87) }, { "dash", R(28, 13, 14, 62, 29, 29, 95, 50, 47, 139, 91, 84) },
        { "cloth", R(34, 15, 16, 68, 30, 30, 98, 49, 46, 128, 76, 71) }, { "carpet", R(20, 10, 11, 42, 20, 21, 62, 33, 33, 88, 56, 54) }, { "wheelrim", R(38, 40, 41, 76, 79, 80, 112, 115, 115, 150, 153, 152) }, { "glassy", R(66, 76, 88, 104, 116, 128, 150, 162, 174, 190, 200, 208) } };
    /// <summary>The colour a brush would take: t from 0 (dark) over 0.5 and 1 (light) to 1.5 (worn through).</summary>
    public static V3 Tone(V3[] r, double t) { if (t <= 0) return r[0] * Max(0.45, 1 + t * 0.8); if (t < 0.5) return Mix(r[0], r[1], t * 2); if (t < 1) return Mix(r[1], r[2], t * 2 - 1); return Mix(r[2], r[3], (t - 1) * 2); }

    // how each is painted: tone, lighter in the middle of a panel, streaks, painted shade, light from above, how far the dark of an edge reaches (m), pale line beside a gap, pale worn corners
    public static readonly Dictionary<string, double[]> how = new Dictionary<string, double[]> {
        { "paint", new[] { 0.20, 0.30, 0.46, 0.60, 0.12, 0.17, 0.60, 0.80 } }, { "trunkface", new[] { 0.22, 0.26, 0.40, 0.70, 0.15, 0.08, 0.5, 0.7 } }, { "roof", new[] { 0.24, 0.24, 0.36, 0.5, 0.08, 0.14, 0.45, 0.85 } }, { "bumper", new[] { 0.34, 0.16, 0.42, 0.6, 0.30, 0.03, 0.3, 0.7 } },
        { "grey", new[] { 0.36, 0.14, 0.34, 0.5, 0.25, 0.015, 0, 0.5 } }, { "trim", new[] { 0.55, 0.10, 0.34, 0.5, 0.1, 0.008, 0, 0.3 } }, { "dark", new[] { 0.26, 0.16, 0.34, 0.6, 0.12, 0.05, 0.15, 0.45 } }, { "under", new[] { 0.20, 0.22, 0.44, 0.7, 0, 0.09, 0.1, 0.35 } },
        { "jamb", new[] { 0.24, 0.24, 0.36, 0.5, 0.1, 0.05, 0.4, 0.6 } }, { "bay", new[] { 0.22, 0.28, 0.44, 0.7, 0.1, 0.10, 0.3, 0.6 } }, { "bowl", new[] { 0.22, 0.24, 0.44, 0.8, 0.1, 0.12, 0.2, 0.5 } }, { "hoodin", new[] { 0.24, 0.24, 0.40, 0.4, 0, 0.09, 0.4, 0.6 } },
        { "rubber", new[] { 0.26, 0.16, 0.36, 0.6, 0.15, 0.03, 0, 0.35 } }, { "seat", new[] { 0.20, 0.40, 0.34, 0.75, 0.14, 0.11, 0.25, 0.55 } }, { "vinyl", new[] { 0.22, 0.32, 0.36, 0.75, 0.12, 0.10, 0.3, 0.6 } }, { "card", new[] { 0.22, 0.32, 0.36, 0.7, 0.12, 0.10, 0.3, 0.6 } },
        { "dash", new[] { 0.26, 0.30, 0.34, 0.75, 0.16, 0.06, 0.3, 0.75 } }, { "cloth", new[] { 0.26, 0.26, 0.40, 0.7, 0.0, 0.12, 0.1, 0.4 } }, { "carpet", new[] { 0.24, 0.22, 0.46, 0.8, 0.05, 0.12, 0.1, 0.3 } }, { "plate", new[] { 0.55, 0.20, 0.40, 0.4, 0, 0.02, 0, 0.3 } }, { "lamp", new[] { 0.62, 0.25, 0.30, 0.3, 0, 0.03, 0, 0.2 } },
        { "cornerlamp", new[] { 0.55, 0.30, 0.34, 0.4, 0, 0.03, 0, 0.3 } }, { "tail", new[] { 0.34, 0.40, 0.30, 0.4, 0, 0.03, 0, 0.2 } }, { "grille", new[] { 0.30, 0.20, 0.34, 0.6, 0, 0.03, 0, 0.2 } }, { "cap", new[] { 0.40, 0.20, 0.36, 0.6, 0, 0.02, 0, 0.5 } }, { "hub", new[] { 0.34, 0.20, 0.30, 0.3, 0, 0.02, 0, 0.7 } }, { "wheel", new[] { 0.34, 0.10, 0.36, 0, 0, 0.02, 0, 0 } }, { "wheelin", new[] { 0.28, 0.10, 0.40, 0, 0, 0.02, 0, 0.2 } }, { "tread", new[] { 0.36, 0, 0.40, 0, 0, 0.02, 0, 0 } }, { "wheelrim", new[] { 0.44, 0.10, 0.30, 0.5, 0.14, 0.01, 0, 0.4 } }, { "glassy", new[] { 0.45, 0.20, 0.20, 0.2, 0, 0.02, 0, 0.1 } } };

    // ------------------------------------------------------------------ the sheet laid out on the easel
    static Can Open(Sh s, string of)
    {
        var c = new Can { S = s, Of = of, Name = s.Name, Look = s.Look, w = (int)Ceiling((s.X1 - s.X0) * s.Dpm) + 2 * Pad, h = (int)Ceiling((s.Y1 - s.Y0) * s.Dpm) + 2 * Pad, Px = 1 / s.Dpm, R = Ramps[s.Look], K = how[s.Look] };
        c.Round = s.Look == "wheel" || s.Look == "wheelin" || s.Look == "lamp" || s.Look == "hub" || s.Look == "cap"; c.Out = s.Look == "paint" || s.Look == "roof" || s.Look == "bumper" || s.Look == "trunkface" || s.Look == "clad"; uint sd = 17; foreach (char k in of + s.Name) sd = sd * 31 + k; c.Seed = sd % 9973;
        int n = c.w * c.h; c.P = new V3[n]; c.N = new V3[n]; c.C = new V3[n]; c.F = new V3[n]; c.Q = new V2[n]; c.In = new byte[n]; c.Gap = new float[n]; c.Worn = new float[n]; c.Deep = new float[n]; c.Ao = new float[n];
        for (int t = 0; t < s.Count; t++)
        {
            var x = new double[3]; var y = new double[3]; for (int k = 0; k < 3; k++) { V2 q = s.Q[s.T[t * 3 + k]]; x[k] = Pad + (q.x - s.X0) * s.Dpm; y[k] = Pad + (s.Y1 - q.y) * s.Dpm; }
            double det = (x[1] - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (y[1] - y[0]); if (Abs(det) < 1e-9) continue; int x0 = Max(0, (int)Floor(x.Min())), x1 = Min(c.w - 1, (int)Ceiling(x.Max())), y0 = Max(0, (int)Floor(y.Min())), y1 = Min(c.h - 1, (int)Ceiling(y.Max()));
            for (int j = y0; j <= y1; j++) for (int i = x0; i <= x1; i++) { double px = i + 0.5, py = j + 0.5, b = ((px - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (py - y[0])) / det, d = ((x[1] - x[0]) * (py - y[0]) - (px - x[0]) * (y[1] - y[0])) / det, a = 1 - b - d; if (a < -1e-6 || b < -1e-6 || d < -1e-6) continue; int m = j * c.w + i; c.In[m] = 1; c.P[m] = s.P[s.T[t * 3]] * a + s.P[s.T[t * 3 + 1]] * b + s.P[s.T[t * 3 + 2]] * d; c.N[m] = (s.N[t * 3] * a + s.N[t * 3 + 1] * b + s.N[t * 3 + 2] * d).Unit; }
        }
        for (int j = 0; j < c.h; j++) for (int i = 0; i < c.w; i++) c.Q[j * c.w + i] = new V2(s.X0 + (i + 0.5 - Pad) * c.Px, s.Y1 - (j + 0.5 - Pad) * c.Px);
        for (int pass = 0; pass < Pad + 3; pass++) { var add = new List<(int, int)>(); for (int j = 0; j < c.h; j++) for (int i = 0; i < c.w; i++) { int m = j * c.w + i; if (c.In[m] != 0) continue; for (int k = 0; k < 8; k++) { int a = i + (k < 3 ? k - 1 : k == 3 ? -1 : k == 4 ? 1 : k - 6), b = j + (k < 3 ? -1 : k < 5 ? 0 : 1); if (a < 0 || b < 0 || a >= c.w || b >= c.h || c.In[b * c.w + a] == 0) continue; add.Add((m, b * c.w + a)); break; } } foreach (var q in add) { c.In[q.Item1] = 2; c.P[q.Item1] = c.P[q.Item2]; c.N[q.Item1] = c.N[q.Item2]; } }
        for (int m = 0; m < n; m++) { c.Gap[m] = c.Worn[m] = c.Deep[m] = 9; if (c.In[m] == 0) continue; V2 q = c.Q[m]; foreach (Seg e in s.Edge) { double dx = e.B.x - e.A.x, dy = e.B.y - e.A.y, l = dx * dx + dy * dy, t = l < 1e-12 ? 0 : Max(0, Min(1, ((q.x - e.A.x) * dx + (q.y - e.A.y) * dy) / l)), ex = q.x - e.A.x - dx * t, ey = q.y - e.A.y - dy * t; float d = (float)Sqrt(ex * ex + ey * ey); float[] to = e.Kind == 0 ? c.Gap : e.Kind == 1 ? c.Worn : c.Deep; if (d < to[m]) to[m] = d; } }
        return c;
    }

    /// <summary>The shade that is painted in: how open a place is, looked up every few dots.</summary>
    static void Shade(Can c, bool open)
    {
        if (c.Of == "wheel") { for (int i = 0; i < c.Ao.Length; i++) c.Ao[i] = 0.75f; return; }
        const int G = 4; Func<V3, V3> f = Rays.Pose(c.Of, open); V3 o0 = f(new V3(0, 0, 0)); int gw = c.w / G + 2, gh = c.h / G + 2; var v = new float[gw * gh]; double far = c.Out || c.Look == "under" ? 0.55 : 0.38;
        for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) { int at = -1; for (int b = 0; b < G && at < 0; b++) for (int a = 0; a < G; a++) { int x = i * G + (a + 2) % G, y = j * G + (b + 2) % G; if (x < c.w && y < c.h && c.In[y * c.w + x] == 1) { at = y * c.w + x; break; } } v[j * gw + i] = at < 0 ? -1 : (float)Rays.Ao(f(c.P[at]), (f(c.N[at]) - o0).Unit, far, 40, (uint)(at * 13 + 7)); }
        for (int pass = 0; pass < 3; pass++) { var w = (float[])v.Clone(); for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) if (v[j * gw + i] < 0) { float s = 0; int k = 0; for (int b = -1; b < 2; b++) for (int a = -1; a < 2; a++) { int x = i + a, y = j + b; if (x < 0 || y < 0 || x >= gw || y >= gh || v[y * gw + x] < 0) continue; s += v[y * gw + x]; k++; } if (k > 0) w[j * gw + i] = s / k; } v = w; }
        for (int j = 0; j < c.h; j++) for (int i = 0; i < c.w; i++) { double x = Max(0, (i - 1.5) / G), y = Max(0, (j - 1.5) / G); int a = Min(gw - 2, (int)x), b = Min(gh - 2, (int)y); double u = x - a, t = y - b; Func<int, int, double> g = (p, q) => { double r = v[(b + q) * gw + a + p]; return r < 0 ? 0.7 : r; }; c.Ao[j * c.w + i] = (float)((g(0, 0) * (1 - u) + g(1, 0) * u) * (1 - t) + (g(0, 1) * (1 - u) + g(1, 1) * u) * t); }
    }

    // ------------------------------------------------------------------ colours of a place, before the brush
    public static double AxF = 1.524, AxR = -1.524, HubY = 0.345;
    /// <summary>Salt and mud thrown up by the wheels: 0 to 1.</summary>
    public static double Dirt(V3 p, V3 n) { double w = Nz.F(p.x * 5 + 3, p.y * 5, p.z * 5, 4) - 0.5, z = Min(Abs(p.z - AxF), Abs(p.z - AxR)), r = Sqrt(z * z + (p.y - HubY) * (p.y - HubY)); return Max(Sm(0.44, 0.24, p.y + 0.26 * w), 0.85 * Sm(0.66, 0.45, r + 0.36 * w) * Sm(0.95, 0.75, p.y)) * Sm(0.9, 0.4, n.y); }
    /// <summary>Light and dark bands along the sides, that follow the folds of the metal: how much lighter at a place. This is the coupe's.</summary>
    public static Func<V3, double> Bands = p => 0.20 * Exp(-Pow((p.y - 0.725) / 0.065, 2)) - 0.20 * Exp(-Pow((p.y - 0.50) / 0.050, 2)) + 0.06 * Exp(-Pow((p.y - 0.40) / 0.04, 2));
    /// <summary>Parts of a sheet that have another colour under the brush (place, how light, the colour so far).</summary>
    public static Func<Can, int, double, V3, V3> Base;
    static V3 Colour(Can c, int i)
    {
        V3 p = c.P[i], n = c.N[i]; V2 q = c.Q[i]; double[] k = c.K; double big, st; double sd = c.Seed * 0.37;
        if (c.Round) { double r = q.Len, an = Atan2(q.y, q.x); big = Nz.F(q.x * 9 + sd, q.y * 9, 3, 3); st = Nz.F(Cos(an) * 1.6 + sd, Sin(an) * 1.6, r * 60, 3); }
        else if (c.Out) { bool f = Abs(n.z) > 0.72; big = Nz.F(p.z * 1.5 + 3, p.y * 3.4, p.x * 3.4, 3); st = f ? Nz.F(p.x * 2.6 + 9, p.y * 17, 5, 3) : Nz.F(p.z * 2.1, p.y * 15, p.x * 15 + 40, 3); }
        else { double a = q.x * Cos(c.S.Flow * PI / 180) + q.y * Sin(c.S.Flow * PI / 180), b = -q.x * Sin(c.S.Flow * PI / 180) + q.y * Cos(c.S.Flow * PI / 180); big = Nz.F(a * 3 + sd, b * 4.5, 2, 3); st = Nz.F(a * 4.5 + sd, b * 24, 8, 3); }
        double pat = Sm(0.36, 0.64, 0.55 * st + 0.45 * big), t = k[0] + k[1] * Sm(0, k[5], c.Near(i)) + k[2] * (pat - 0.5) + k[3] * (Min(1, c.Ao[i] * 1.12) - 0.80) + k[4] * n.y;
        if (c.Out && c.Look != "bumper" && Abs(n.x) > 0.35) t += Bands(p);
        V3 o = Tone(c.R, t); if (Base != null) o = Base(c, i, t, o); if (c.Out) { double up = Sm(0.72, 0.97, n.y); if (up > 0) o = Mix(o, C(106, 114, 127), 0.34 * up * Sm(0.46, 0.70, Nz.F(p.x * 4 + 5, p.y * 4, p.z * 2.2, 4))); }
        if (c.Out || c.Look == "under" || c.Name == "sill") { double m = Dirt(p, n) * (c.Look == "bumper" ? 0.6 : 1); if (m > 0.01) o = Mix(o, Mix(C(60, 56, 52), C(116, 115, 114), Sm(0.36, 0.66, Nz.F(p.x * 11, p.y * 11, p.z * 7, 4))), 0.62 * m); }
        return o;
    }

    // ------------------------------------------------------------------ the brush
    static void Strokes(Can c, double len, double wid, double cover, double alpha, double tone, double turn, uint seed)
    {
        double L = Min(len * (c.Round ? 0.35 : 1) / c.Px, 0.85 * Max(c.w, c.h)), W = Max(1.8, Min(wid / c.Px, 0.40 * Min(c.w, c.h))); int n = (int)(cover * c.w * c.h / (L * W)) + 2; uint sd = c.Seed * 7919 + seed * 104729;
        for (int s = 0; s < n; s++)
        {
            uint u = (uint)s; double cx = Rnd(sd, u * 8 + 1) * c.w, cy = Rnd(sd, u * 8 + 2) * c.h; int at = Min(c.h - 1, (int)cy) * c.w + Min(c.w - 1, (int)cx); if (c.In[at] == 0) continue; V2 q = c.Q[at]; double an = (c.Round ? Atan2(q.y, q.x) * 180 / PI + 90 : c.S.Flow) + turn * (Rnd(sd, u * 8 + 3) - 0.5) * 2; if (Rnd(sd, u * 8 + 4) < 0.5) an += 180;
            double ca = Cos(an * PI / 180), sa = -Sin(an * PI / 180), l = L * (0.6 + 0.6 * Rnd(sd, u * 8 + 5)), w = W * (0.7 + 0.6 * Rnd(sd, u * 8 + 6)), jt = 1 + tone * (Rnd(sd, u * 8 + 7) - 0.5) * 2, hue = (Rnd(sd, u * 8) - 0.5) * 0.05; V3 col = c.F[at] * jt; col = new V3(col.x * (1 - hue), col.y, col.z * (1 + hue)); double ex = Abs(ca) * l / 2 + Abs(sa) * w / 2, ey = Abs(sa) * l / 2 + Abs(ca) * w / 2, br = Max(1.5, w / 1.7), z = s * 3.7;
            int x0 = Max(0, (int)(cx - ex)), x1 = Min(c.w - 1, (int)(cx + ex) + 1), y0 = Max(0, (int)(cy - ey)), y1 = Min(c.h - 1, (int)(cy + ey) + 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                int m = y * c.w + x; if (c.In[m] == 0) continue; double dx = x + 0.5 - cx, dy = y + 0.5 - cy, a = (dx * ca + dy * sa) / l, b = (-dx * sa + dy * ca) / w; if (Abs(a) > 0.5 || Abs(b) > 0.5) continue; double h = Nz.V(b * br + z, a * 2.5 + z, 1.5), e = (1 - Sm(0.26, 0.50, Abs(b) + 0.16 * (h - 0.5))) * Sm(-0.5, -0.42, a) * (1 - Sm(0.10, 0.50, a + 0.5 * (h - 0.5))) * (0.30 + 0.70 * h) * alpha;
                if (e > 0) c.C[m] = c.C[m] * (1 - e) + col * e;
            }
        }
    }

    /// <summary>Gaps, worn corners and hollows, drawn by hand along the edges.</summary>
    static void Lines(Can c, int i)
    {
        V3 p = c.P[i], o = c.C[i]; double px = Max(0.0036, c.Px), nb = Nz.F(p.x * 17 + 1, p.y * 17, p.z * 9, 3), pale = c.K[6], worn = c.K[7]; double g = c.Gap[i], w = c.Worn[i], d = c.Deep[i]; g += (nb - 0.5) * px * 1.2; w += (nb - 0.5) * px * 1.2;
        if (d < 0.05) o = Mix(o, o * 0.40, 0.75 * (1 - Sm(0, 0.024, d)));
        if (w < 0.05) { o = Mix(o, Tone(c.R, 0.95), 0.30 * worn * (1 - Sm(0, 0.026, w))); o = Mix(o, Tone(c.R, 1.32), worn * (1 - Sm(px * 0.8, px * 2.3, w)) * (0.30 + 0.70 * Sm(0.36, 0.56, nb))); }
        if (g < 0.05 && pale > 0) { o = Mix(o, Tone(c.R, 1.22), pale * (1 - Sm(px * 0.6, px * 1.7, Abs(g - px * 3.4))) * (0.20 + 0.80 * Sm(0.38, 0.60, nb))); o = Mix(o, o * 0.22, 0.90 * (1 - Sm(px * 1.0, px * 2.2, g))); }
        c.C[i] = o;
    }

    /// <summary>Its body is of plastic: no rust on it.</summary>
    public static bool Plastic;
    /// <summary>Rust where water sits, and paint that came off.</summary>
    static void Wear(Can c, int i)
    {
        if (c.Of == "inside" || !c.Out && c.Look != "jamb" && c.Look != "bay" && c.Look != "under" && c.Look != "hoodin" && c.Look != "bowl" && c.Look != "grey") return; V3 p = c.P[i], o = c.C[i]; bool body = c.Look == "paint" || c.Look == "trunkface";
        double z = Min(Abs(p.z - AxF), Abs(p.z - AxR)), r = Sqrt(z * z + (p.y - HubY) * (p.y - HubY)), wet = !c.Out ? 0.55 : Max(Sm(0.36, 0.23, p.y), 0.9 * Sm(0.50, 0.42, r)); wet = Max(wet, 0.45 * Sm(0.03, 0.004, c.Near(i))); double f = Nz.F(p.x * 13 + 2, p.y * 13, p.z * 9, 4) + 0.10 * (Nz.V(p.x * 70, p.y * 70, p.z * 70) - 0.5), ru = Sm(0.735, 0.775, f + 0.15 * (wet - 0.45)) * (c.Look == "roof" || Plastic && (body || c.Look == "under" || c.Look == "hoodin") ? 0 : c.Look == "bumper" || c.Look == "grey" ? 0.55 : 0.8);
        if (ru > 0) { double k = Nz.F(p.x * 60, p.y * 60, p.z * 60, 2); o = Mix(o, Mix(C(52, 34, 28), C(94, 57, 41), k), ru); }
        // small chips, in groups
        if (body || c.Look == "bumper") { V2 q = c.Q[i]; const double cell = 0.030; int gx = (int)Floor(q.x / cell), gy = (int)Floor(q.y / cell); double best = 9; for (int b = -1; b < 2; b++) for (int a = -1; a < 2; a++) { uint h = (uint)((gx + a) * 7349 + (gy + b) * 9151 + 5000000); double many = 0.012 + 0.30 * Sm(0.60, 0.80, Nz.F((gx + a) * cell * 3.1 + 11, (gy + b) * cell * 3.1, 6, 2)); if (Rnd(h, 1) > many) continue; double cx = (gx + a + Rnd(h, 2)) * cell, cy = (gy + b + Rnd(h, 3)) * cell, s = 0.0020 + 0.0060 * Rnd(h, 4) * Rnd(h, 5), an = Rnd(h, 6) * 3.1, ca = Cos(an), sa = Sin(an), dx = q.x - cx, dy = q.y - cy, u = (dx * ca + dy * sa) * (0.35 + 0.4 * Rnd(h, 7)), v = -dx * sa + dy * ca, d = Sqrt(u * u + v * v) - s * (0.2 + 1.5 * Nz.V(q.x * 170, q.y * 170, 2)); best = Min(best, d); } o = Mix(o, Tone(c.R, 1.15), 0.50 * (1 - Sm(-c.Px * 0.4, c.Px * 0.5, best))); }
        c.C[i] = o;
    }

    // ------------------------------------------------------------------ all of it
    /// <summary>What is drawn on a sheet by its name (lamps, bars, seams): set by each car.</summary>
    public static Func<Can, int, V3, V3> Detail;
    /// <summary>Sheets that are only seen with something open.</summary>
    static bool Hidden(Sh s) { string l = s.Look, n = s.Name; return l == "jamb" || l == "bay" || l == "bowl" || l == "hoodin" || n.EndsWith("Rim") || n == "foldIn" || n.StartsWith("spare") || n.StartsWith("hollow") || n.StartsWith("hole") || n == "flange" || n == "cap" || n == "gloveIn"; }
    public static void Paint(Dictionary<string, Pc> all)
    { if (Unit.Only) return;
        int W = LowMain.W, H = LowMain.H; var px = new byte[W * H * 3]; for (int i = 0; i < px.Length; i++) px[i] = 30; var of = new Dictionary<Sh, string>(); foreach (var p in all) foreach (Sh s in p.Value.S) if (s.Of == null) of[s] = p.Key; var own = LowMain.Own(all).OrderByDescending(s => s.w * s.h).ToList(); var cans = new Can[own.Count]; Parallel.For(0, own.Count, i => cans[i] = Open(own[i], of[own[i]]));
        Parallel.ForEach(cans, c => { if (!Hidden(c.S)) Shade(c, false); }); Rays.Scene(all, true); Parallel.ForEach(cans, c => { if (Hidden(c.S)) Shade(c, true); }); Rays.Scene(all, false);
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(cans, true), c =>
        {
            int n = c.w * c.h; for (int i = 0; i < n; i++) if (c.In[i] != 0) c.C[i] = c.F[i] = Colour(c, i);
            Strokes(c, 0.50, 0.075, 2.2, 0.75, 0.16, 7, 1); Strokes(c, 0.21, 0.030, 1.8, 0.62, 0.17, 10, 2); Strokes(c, 0.075, 0.012, 1.0, 0.50, 0.20, 16, 3);
            for (int i = 0; i < n; i++) if (c.In[i] != 0) c.C[i] = c.C[i] * 0.78 + c.F[i] * 0.22;
            for (int i = 0; i < n; i++) if (c.In[i] != 0) Lines(c, i); if (Detail != null) for (int i = 0; i < n; i++) if (c.In[i] != 0) c.C[i] = Detail(c, i, c.C[i]); for (int i = 0; i < n; i++) if (c.In[i] != 0) Wear(c, i);
            for (int y = 0; y < c.h; y++) for (int x = 0; x < c.w; x++) { int i = y * c.w + x; if (c.In[i] == 0) continue; int X = c.S.X + (c.S.Turn ? y : x), Y = c.S.Y + (c.S.Turn ? x : y); if (X >= W || Y >= H) continue; double g = 1 + 0.05 * (Rnd((uint)i, c.Seed) - 0.5); int k = (Y * W + X) * 3; V3 o = c.C[i] * g; px[k] = Bt(o.x); px[k + 1] = Bt(o.y); px[k + 2] = Bt(o.z); }
        });
        // dark patches for the second side of sheets
        V3[] sw = { C(9, 9, 10), C(24, 24, 26), C(25, 26, 28), C(46, 20, 20), C(52, 54, 58) }; for (int k = 0; k < sw.Length; k++) for (int y = H - LowMain.Strip; y < H; y++) for (int x = k * 48; x < k * 48 + 48; x++) { double g = 0.9 + 0.2 * Nz.F(x * 0.3, y * 0.3, 4, 2); int m = (y * W + x) * 3; px[m] = Bt(sw[k].x * g); px[m + 1] = Bt(sw[k].y * g); px[m + 2] = Bt(sw[k].z * g); }
        Rays.Atlas = new Rays.Tex { W = W, H = H, Px = px };
    }
    public static byte Bt(double v) { return (byte)Max(0, Min(255, v * 255 + 0.5)); }

    public static void PngA(string file, int w, int h, byte[] px)
    { if (Unit.Only && !file.EndsWith("_dash.png")) return; file = Unit.File(file);
        using (var o = File.Create(file)) { o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); var table = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; } Func<int, byte[]> be = v => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; Action<string, byte[]> chunk = (name, d) => { var id = System.Text.Encoding.ASCII.GetBytes(name); o.Write(be(d.Length)); o.Write(id); o.Write(d); uint c = 0xFFFFFFFF; foreach (byte b in id) c = table[(c ^ b) & 255] ^ (c >> 8); foreach (byte b in d) c = table[(c ^ b) & 255] ^ (c >> 8); o.Write(be((int)(c ^ 0xFFFFFFFF))); }; var hd = new List<byte>(); hd.AddRange(be(w)); hd.AddRange(be(h)); hd.AddRange(new byte[] { 8, 6, 0, 0, 0 }); chunk("IHDR", hd.ToArray()); var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(px, y * w * 4, w * 4); } chunk("IDAT", ms.ToArray()); chunk("IEND", new byte[0]); }
    }

    /// <summary>The panes: thick painted frost along every edge that thins out unevenly, a few soft patches, clear in the middle.</summary>
    public static byte[] Frost(int G, uint seed)
    { if (Unit.Only) return new byte[G * G * 4];
        var d = new byte[G * G * 4]; double s = seed * 3.1; Parallel.For(0, G, j => { for (int i = 0; i < G; i++)
        {
            double x = (i + 0.5) / G, y = 1 - (j + 0.5) / G, big = Nz.F(x * 5 + s, y * 5, 4, 4), fine = Nz.F(x * 38 + s + 2 * big, y * 38, 9, 3), wisp = Nz.F(x * 9 + y * 6 + s, y * 26 - x * 8, 17, 3), e = Min(Min(x, 1 - x) * 1.55, Min(y * 1.0, (1 - y) * 1.35));
            double edge = Sm(0.215, 0.015, e + 0.26 * (big - 0.5) + 0.07 * (fine - 0.5)), soft = Sm(0.34, 0.06, e + 0.30 * (big - 0.5)), patch = Sm(0.60, 0.80, big + 0.12 * (wisp - 0.5)) * 0.24, al = Min(0.93, 0.075 + 0.86 * edge * (0.70 + 0.45 * fine) + 0.20 * soft * (0.5 + wisp) + patch * (0.4 + fine)); double t = Min(1, 0.25 + 0.75 * edge * (0.45 + 0.9 * fine));
            V3 c = Mix(C(112, 121, 130), C(196, 206, 214), t); int k = (j * G + i) * 4; d[k] = Bt(c.x); d[k + 1] = Bt(c.y); d[k + 2] = Bt(c.z); d[k + 3] = Bt(al);
        } }); return d;
    }
}