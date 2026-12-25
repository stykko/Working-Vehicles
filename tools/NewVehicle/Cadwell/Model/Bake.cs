using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using static System.Math;

/// <summary>Makes the car as the game gets it: a light mesh, one picture with every colour, and pictures of the result to look at.</summary>
static class Bake
{
    public const int W = 4096, H = 2048, Strip = 192, Pad = 5; public const double Scale = 1.15, ShiftZ = 0.36;
    sealed class Place { public int X, Y, w, h; public bool Turn; public double Dpm; public Sheet S; }
    static Place[] of; static List<Place> own; static int[] swX = new int[40], swW = new int[40];
    static void Layout()
    {
        var sh = Mesh3.Sheets; of = new Place[sh.Count]; own = new List<Place>(); var key = new Dictionary<string, Place>(); var same = new Place[sh.Count];
        for (int i = 0; i < sh.Count; i++) { Sheet s = sh[i]; string k = $"{s.Name} {s.X1 - s.X0:0.00} {s.Y1 - s.Y0:0.000}"; Place p; if (!key.TryGetValue(k, out p)) { p = new Place { S = s }; key[k] = p; own.Add(p); } of[i] = p; }
        double lo = 200, hi = 2500; for (int it = 0; it < 24; it++) { double mid = (lo + hi) / 2; if (Fit(mid)) lo = mid; else hi = mid; } Fit(lo); Console.WriteLine($"{own.Count} sheets, {lo:0} points a metre");
        int x = 0; for (int i = 0; i < 40; i++) { int w = i == Mat.Chrome ? 420 : i == Mat.Paint || i == Mat.Satin ? 260 : i <= Mat.Dial ? 150 : 0; swX[i] = x; swW[i] = w; x += w; } if (x > W) throw new Exception("strip too long " + x);
    }
    static double Weight(Sheet s) { double f = s.Fine; if (s.Mat == Mat.Glass) return 0.05; if (s.Name == "dash") return s.Y1 > 0.224 && s.Y1 < 0.236 ? 1.55 : 0.62; if (s.Name == "card") return 0.95; if (s.Name.StartsWith("grille")) return 0.35; if (s.Name.StartsWith("plate")) return 1.5; if (s.Name == "bezel") return 0.7; if (s.Name == "roof" || s.Name == "deckFixed") return 0.75; if (s.Name == "cup") return 0.3; if (s.Name.StartsWith("mirror")) return 0.8; return f; }
    static bool Fit(double dpm)
    {
        foreach (var p in own) { p.Dpm = dpm * Weight(p.S); int a = (int)Ceiling((p.S.X1 - p.S.X0) * p.Dpm) + 2 * Pad, b = (int)Ceiling((p.S.Y1 - p.S.Y0) * p.Dpm) + 2 * Pad; p.Turn = b > a; p.w = Max(a, b); p.h = Min(a, b); if (p.w > W) return false; }
        var l = new List<Place>(own); l.Sort((a, b) => b.h != a.h ? b.h.CompareTo(a.h) : b.w.CompareTo(a.w)); var shelf = new List<int[]>(); int top = 0;   // shelves: y, height, x reached
        foreach (var p in l) { int[] best = null; foreach (var s in shelf) if (s[2] + p.w <= W && p.h <= s[1] && (best == null || s[1] < best[1])) best = s; if (best == null) { if (top + p.h > H - Strip) return false; best = new[] { top, p.h, 0 }; shelf.Add(best); top += p.h; } p.X = best[2]; p.Y = best[0]; best[2] += p.w; } return true;
    }
    static V2 Uv(Place p, V2 a) { double u = Pad + (a.x - p.S.X0) * p.Dpm, v = Pad + (a.y - p.S.Y0) * p.Dpm; return p.Turn ? new V2((p.X + v2(p, v, true)) / W, 1 - (p.Y + u2(p, u, true)) / H) : new V2((p.X + u) / W, 1 - (p.Y + v) / H); }
    static double u2(Place p, double u, bool t) { return u; } static double v2(Place p, double v, bool t) { return v; }
    static bool Tall(Place p) { return p.Turn; }

    static readonly bool Open = Environment.GetEnvironmentVariable("CAD_OPEN") == "1"; public static byte[] Pic; public static Bvh B; public static Mesh3 Whole; static V3[] G;
    static double Ao(V3 q, V3 n, double far, int rays, uint seed, double off = 0.004)
    {
        V3 a = Abs(n.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0), u = V3.Cross(n, a).Unit, v = V3.Cross(n, u), o = q + n * off; double sum = 0; double r0 = (seed * 2654435761u % 1000) / 1000.0;
        for (int i = 0; i < rays; i++) { double e = (i + 0.5) / rays, ph = 2 * PI * (i * 0.61803398875 + r0), r = Sqrt(e), z = Sqrt(1 - e); V3 d = (u * (r * Cos(ph)) + v * (r * Sin(ph)) + n * z).Unit; float t = (float)far; int tri; float hu, hv; double hit = far; if (B.Hit(o, d, ref t, out tri, out hu, out hv, false)) hit = t; if (d.y < -0.01) hit = Min(hit, (o.y + 0.002) / -d.y); double k = hit / far; sum += k >= 1 ? 1 : k * k * (3 - 2 * k) * 0.9; } return sum / rays;
    }
    static double Rim(Sheet s, V2 p) { double d = 1e9; Action<List<V2>> go = l => { for (int i = 0; i < l.Count; i++) { V2 a = l[i], b = l[(i + 1) % l.Count]; if (Abs(a.x) < 0.002 && Abs(b.x) < 0.002) continue; double ex = b.x - a.x, ey = b.y - a.y, t = ((p.x - a.x) * ex + (p.y - a.y) * ey) / Max(1e-12, ex * ex + ey * ey); t = t < 0 ? 0 : t > 1 ? 1 : t; double dx = p.x - a.x - ex * t, dy = p.y - a.y - ey * t, q = dx * dx + dy * dy; if (q < d) d = q; } }; if (s.Edge != null) go(s.Edge); if (s.Holes != null) foreach (var h in s.Holes) go(h); return Sqrt(d); }

    static readonly bool Only = Environment.GetEnvironmentVariable("CAD_ONLY") == "wheel"; static bool Turns(Sheet s) { return s.Name == "tyre" || s.Name.StartsWith("wheel"); }
    /// <summary>The shade on a wheel: its own hollows, and the arch as it is all round (the wheel turns, the arch does not).</summary>
    static double Shade(V3 q, V3 n, uint seed)
    {
        V3 hub = new V3(0.826, Cad.HubY + 0.008, Cad.AxF); double own = Ao(q + hub, n, 0.07, 40, seed, 0.003), arch = 0; const int N = 8; for (int i = 0; i < N; i++) { double an = 2 * PI * (i + 0.5) / N, ca = Cos(an), sa = Sin(an); Func<V3, V3> r = v => new V3(v.x, v.y * ca - v.z * sa, v.y * sa + v.z * ca); arch += Ao(r(q) + hub, r(n), 0.9, 16, seed + (uint)i * 31, 0.022) / N; } return own * arch;
    }
    static bool Cabin(string n) { return n == "floor" || n == "kick" || n == "dash" || n.StartsWith("seat") || n.StartsWith("back") || n == "headrest" || n == "ceiling" || n == "rail" || n == "pillarA" || n == "header" || n == "quarterIn" || n == "pillarC" || n == "cove" || n == "shelf" || n == "card" || n == "visor" || n == "glove" || n == "mirrorIn"; }
    static void Fill()
    {
        Pic = new byte[W * H * 3]; for (int i = 0; i < Pic.Length; i += 3) { Pic[i] = 40; Pic[i + 1] = 38; Pic[i + 2] = 38; }
        const int G4 = 4; foreach (var p in own)
        {
            if (Only && !Turns(p.S)) continue;
            Sheet s = p.S; int w = p.Turn ? p.h : p.w, h = p.Turn ? p.w : p.h, gw = w / G4 + 2, gh = h / G4 + 2; var ao = new double[gw, gh]; double far = Cabin(s.Name) ? 0.55 : 0.9; int rays = 40;
            Func<double, double, V2> flat = (i, j) => new V2(s.X0 + (i + 0.5 - Pad) / p.Dpm, s.Y0 + (j + 0.5 - Pad) / p.Dpm);
            Parallel.For(0, gh, j => { for (int i = 0; i < gw; i++) { V2 a = flat(Min(w - Pad, Max(Pad, i * G4)), Min(h - Pad, Max(Pad, j * G4))); V3 q = s.At(a), n = Mesh3.Normal(s.At, a, s.Side); if (Turns(s)) { ao[i, j] = Shade(q, n, (uint)(i * 7919 + j * 104729 + 13)); continue; } ao[i, j] = Ao(q, n, far, rays, (uint)(i * 7919 + j * 104729 + 13), s.Mat == Mat.Paint ? 0.011 : 0.004); } });
            // smooth it a little: the grain of few rays must not show
            var sm = new double[gw, gh]; for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) { double t = 0, c = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int a = i + x, b = j + y; if (a < 0 || b < 0 || a >= gw || b >= gh) continue; double k = x == 0 && y == 0 ? 2 : 1; t += ao[a, b] * k; c += k; } sm[i, j] = t / c; }
            Parallel.For(0, h, j => { for (int i = 0; i < w; i++) { V2 a = flat(i, j); V3 q = s.At(a), n = Mesh3.Normal(s.At, a, s.Side); double fx = i / (double)G4, fy = j / (double)G4; int x = (int)fx, y = (int)fy; fx -= x; fy -= y; double o = (sm[x, y] * (1 - fx) + sm[x + 1, y] * fx) * (1 - fy) + (sm[x, y + 1] * (1 - fx) + sm[x + 1, y + 1] * fx) * fy; V3 c = Brush.At(s, a, q, n, o, Rim(s, a)); int px = p.X + (p.Turn ? j : i), py = p.Y + (p.Turn ? i : j); if (px < W && py < H) Set(px, py, c); } });
        }
        Parallel.For(H - Strip, H, y => { for (int m = 0; m < 40; m++) for (int x = 0; x < swW[m]; x++) { double a = Max(0, Min(1, (x - 6) / (swW[m] - 12.0))), ny = Max(-1, Min(1, 1 - 2 * (y - (H - Strip) - 6) / (Strip - 12.0))); Set(swX[m] + x, y, Brush.Swatch(m, a, ny)); } });
    }
    static byte Bt(double v) { return (byte)Max(0, Min(255, v * 255 + 0.5)); } static void Set(int x, int y, V3 c) { int i = (y * W + x) * 3; Pic[i] = Bt(c.x); Pic[i + 1] = Bt(c.y); Pic[i + 2] = Bt(c.z); }
    static V2 SwUv(int m, double ao, double ny) { return new V2((swX[m] + 6 + ao * (swW[m] - 12)) / W, 1 - (H - Strip + 6 + (1 - ny) * 0.5 * (Strip - 12)) / H); }

    public sealed class Part { public string Name; public bool Glass; public List<V3> P = new List<V3>(), N = new List<V3>(); public List<V2> U = new List<V2>(); public List<int> T = new List<int>(); }
    public static List<Part> Parts = new List<Part>();
    static void Split(string name, Mesh3 m, Func<V3, V3> toCar)
    {
        var ao = new double[m.P.Count]; Parallel.For(0, ao.Length, i => { ao[i] = Ao(toCar(m.P[i]), m.N[i], name == "inside" || name == "steering" ? 0.45 : 0.40, 48, (uint)i * 31 + 7); }); Part a = new Part { Name = name }; var ka = new Dictionary<(int, int), int>(); var panes = new Dictionary<string, Part>(); var kg = new Dictionary<(string, int), int>();
        for (int t = 0; t < m.M.Count; t++)
        {
            int mat = m.M[t], sh = m.C[t]; string pane = null; if (mat == Mat.Glass) { V3 c = (m.P[m.T[t * 3]] + m.P[m.T[t * 3 + 1]] + m.P[m.T[t * 3 + 2]]) * (1 / 3.0); pane = sh < 0 ? (c.z > 0 ? "glass_front" : "glass_rear") : Mesh3.Sheets[sh].Name == "glassDoor" ? (c.x > 0 ? "glass_doorR" : "glass_doorL") : c.x > 0 ? "glass_quarterR" : "glass_quarterL"; }
            for (int k = 0; k < 3; k++)
            {
                int v = m.T[t * 3 + k], id; if (pane != null) { Part g; if (!panes.TryGetValue(pane, out g)) panes[pane] = g = new Part { Name = pane, Glass = true }; if (!kg.TryGetValue((pane, v), out id)) { id = g.P.Count; kg[(pane, v)] = id; g.P.Add(m.P[v]); g.N.Add(m.N[v]); g.U.Add(new V2(0, 0)); } g.T.Add(id); continue; }
                var key = (v, sh >= 0 ? 1000 + sh : mat); if (!ka.TryGetValue(key, out id)) { id = a.P.Count; ka[key] = id; a.P.Add(m.P[v]); a.N.Add(m.N[v]); a.U.Add(sh >= 0 ? Uv(of[sh], m.U[v]) : SwUv(mat, ao[v], m.N[v].y)); } a.T.Add(id);
            }
        }
        HashSet<int> back; if (Leak.Backs.TryGetValue(name, out back)) { var kb = new Dictionary<(int, int), int>(); foreach (int t in back) { int mat = m.M[t], sh = m.C[t]; if (mat == Mat.Glass) continue; int sw = Other(mat, sh); for (int k = 0; k < 3; k++) { int v = m.T[t * 3 + (k == 0 ? 0 : 3 - k)], id; if (!kb.TryGetValue((v, sw), out id)) { id = a.P.Count; kb[(v, sw)] = id; V3 n = m.N[v] * -1; a.P.Add(m.P[v]); a.N.Add(n); a.U.Add(SwUv(sw, Ao(toCar(m.P[v]), n, 0.40, 32, (uint)v * 17 + 3), n.y)); } a.T.Add(id); } } }
        if (a.T.Count > 0) Parts.Add(a);
        foreach (var g in panes.Values)
        {
            // each pane has the whole picture of the dust: across (or along) and up
            bool wide = g.Name == "glass_front" || g.Name == "glass_rear"; double y0 = 1e9, y1 = -1e9, w0 = 1e9, w1 = -1e9; foreach (V3 p in g.P) { double w = wide ? p.x : p.z; w0 = Min(w0, w); w1 = Max(w1, w); y0 = Min(y0, p.y); y1 = Max(y1, p.y); }
            for (int i = 0; i < g.P.Count; i++) { double v = (g.P[i].y - y0) / (y1 - y0), w = wide ? g.P[i].x : g.P[i].z, half = wide ? (g.Name == "glass_front" ? 0.821 + (0.634 - 0.821) * v : 0.702 + (0.600 - 0.702) * v) : 0; g.U[i] = wide ? new V2(0.5 + 0.5 * w / half, v) : new V2((w - w0) / (w1 - w0), v); } Parts.Add(g);
        }
    }
    /// <summary>Colour of the back of a sheet: trims stay as they are, painted and lined sheets show dark metal.</summary>
    static int Other(int mat, int sheet) { if (sheet < 0) return mat == Mat.Lens || mat == Mat.Lamp || mat == Mat.Amber || mat == Mat.Red ? Mat.Dark : mat; string n = Mesh3.Sheets[sheet].Name; if (Turns(Mesh3.Sheets[sheet])) return Mat.Rubber; return mat == Mat.Chrome || mat == Mat.Satin || mat == Mat.Dark || mat == Mat.Black ? mat : n == "visor" || n == "rail" ? Mat.Liner : Mat.Under; }
    static void Raw(string name, Mesh3 m) { var a = new Part { Name = name }; a.P.AddRange(m.P); a.N.AddRange(m.N); a.U.AddRange(m.U); a.T.AddRange(m.T); Parts.Add(a); }

    // ------------------------------------------------------------------ pictures of their own: the gauges and the dust on the glass
    static void Small(string folder)
    {
        int w = Cad.DashW, h = Cad.DashH; var o = new byte[w * h * 4]; const int S = 3; double q = 1 / Cad.DashDpm; Action<double, double, int, bool> draw = (x0, y1, top, clock) => { int pw = (int)Round((clock ? Cad.ClkX1 - Cad.ClkX0 : Cad.WinX1 - Cad.WinX0) * Cad.DashDpm), ph = (int)Round((clock ? Cad.ClkY1 - Cad.ClkY0 : Cad.WinY1 - Cad.WinY0) * Cad.DashDpm); Parallel.For(0, Min(h - top, ph + 2), j => { for (int i = 0; i < Min(w, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q; c = c + (clock ? Brush.Clock(x, y, 0.00022) : Brush.Window(x, y, 0.00022)); } c = c * (1.0 / (S * S)); int k = ((top + j) * w + i) * 4; o[k] = Bt(c.x); o[k + 1] = Bt(c.y); o[k + 2] = Bt(c.z); o[k + 3] = 255; } }); };
        for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 15; o[i + 3] = 255; } draw(Cad.WinX0, Cad.WinY1, 0, false); draw(Cad.ClkX0, Cad.ClkY1, Cad.ClkTop, true); PngA(Path.Combine(folder, "cadwell_dash.png"), w, h, o);
        // dust and a little frost toward the edges; almost nothing in the middle
        const int G = 512; var d = new byte[G * G * 4]; Parallel.For(0, G, j => { for (int i = 0; i < G; i++) { double x = (i + 0.5) / G, y = 1 - (j + 0.5) / G, e = Min(Min(x, 1 - x) * 1.7, Min(y * 1.1, (1 - y) * 1.5)), n = Nz.F(x * 9, y * 9, 4, 4), f = Nz.F(x * 46 + 3 * n, y * 46, 9, 4), st = Nz.F(x * 60, y * 5 + 2 * n, 17, 3); double frost = Brush.Sm(0.115 + 0.10 * (n - 0.5), 0.0, e) * (0.35 + 0.85 * f), dust = 0.050 + 0.055 * Brush.Sm(0.42, 0.72, n) + 0.035 * Brush.Sm(0.55, 0.75, st); double al = Min(0.86, dust + 0.62 * frost); V3 c = Brush.Mix(new V3(0.60, 0.63, 0.65), new V3(0.86, 0.90, 0.94), Min(1, frost * 1.5)); int k = (j * G + i) * 4; d[k] = Bt(c.x); d[k + 1] = Bt(c.y); d[k + 2] = Bt(c.z); d[k + 3] = Bt(al); } }); PngA(Path.Combine(folder, "cadwell_glass.png"), G, G, d);
    }
    static void PngA(string file, int w, int h, byte[] px)
    {
        using (var o = File.Create(file)) { o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); var table = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; } Func<int, byte[]> be = v => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; Action<string, byte[]> chunk = (name, d) => { var id = System.Text.Encoding.ASCII.GetBytes(name); o.Write(be(d.Length)); o.Write(id); o.Write(d); uint c = 0xFFFFFFFF; foreach (byte b in id) c = table[(c ^ b) & 255] ^ (c >> 8); foreach (byte b in d) c = table[(c ^ b) & 255] ^ (c >> 8); o.Write(be((int)(c ^ 0xFFFFFFFF))); }; var hd = new List<byte>(); hd.AddRange(be(w)); hd.AddRange(be(h)); hd.AddRange(new byte[] { 8, 6, 0, 0, 0 }); chunk("IHDR", hd.ToArray()); var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(px, y * w * 4, w * 4); } chunk("IDAT", ms.ToArray()); chunk("IEND", new byte[0]); }
    }

    // ------------------------------------------------------------------ pictures as the game would show it: plain colour, sun and sky
    static V3 Lin(double u, double v) { double x = u * W - 0.5, y = (1 - v) * H - 0.5; int x0 = (int)Floor(x), y0 = (int)Floor(y); double fx = x - x0, fy = y - y0; V3 c = new V3(0, 0, 0); for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int X = Max(0, Min(W - 1, x0 + i)), Y = Max(0, Min(H - 1, y0 + j)), k = (Y * W + X) * 3; double q = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy); c = c + new V3(Pow(Pic[k] / 255.0, 2.2), Pow(Pic[k + 1] / 255.0, 2.2), Pow(Pic[k + 2] / 255.0, 2.2)) * q; } return c; }
    public static void Shoot(string file, V3 eye, Func<double, double, V3> dir, int w, int h, int ss, V3 sun)
    {
        var P = new List<V3>(); var N = new List<V3>(); var U = new List<V2>(); var T = new List<int>(); var gl = new List<bool>(); Action<Part, Func<V3, V3>, bool> add = (p, f, flip) => { int b = P.Count; for (int i = 0; i < p.P.Count; i++) { P.Add(f(p.P[i])); N.Add(flip ? new V3(-p.N[i].x, p.N[i].y, -p.N[i].z) : p.N[i]); U.Add(p.U[i]); } for (int i = 0; i < p.T.Count; i++) T.Add(b + p.T[i]); for (int i = 0; i < p.T.Count / 3; i++) gl.Add(p.Glass); };
        foreach (var p in Parts) { if (Open && (p.Name == "hood" || p.Name == "trunk")) { double an = (p.Name == "hood" ? -52 : 58) * PI / 180, ca = Cos(an), sa = Sin(an), hz = p.Name == "hood" ? 0.68 : -1.70, hy = p.Name == "hood" ? 0.90 : 0.93; Func<V3, V3> tn = v => new V3(v.x, v.y * ca - v.z * sa, v.y * sa + v.z * ca); int n0 = N.Count; add(p, q => { V3 e = tn(new V3(q.x, q.y - hy, q.z - hz)); return new V3(e.x, e.y + hy, e.z + hz); }, false); for (int i = n0; i < N.Count; i++) N[i] = tn(N[i]); continue; } if (p.Name == "wheel") { foreach (double z in new[] { Cad.AxF, Cad.AxR }) { double x = z > 0 ? 0.826 : 0.824; add(p, q => q + new V3(x, Cad.HubY + 0.008, z), false); add(p, q => new V3(-q.x - x, q.y + Cad.HubY + 0.008, z - q.z), true); } } else add(p, q => q, false); }
        var bv = new Bvh(P, T, t => gl[t]); int[] ord = bv.Order; V3 snow = new V3(0.62, 0.66, 0.74); var o = new byte[w * h * 3]; V3 sc = new V3(1.0, 0.90, 0.76) * 1.75, up = new V3(0.60, 0.70, 0.86) * 1.05, side = new V3(0.55, 0.60, 0.68) * 0.92, dn = new V3(0.60, 0.62, 0.66) * 0.80; Func<V3, V3> sky = d => { double t = Max(0, d.y); return Brush.Mix(new V3(0.70, 0.76, 0.84), new V3(0.34, 0.48, 0.68), Pow(t, 0.6)); };
        Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { V3 sum = new V3(0, 0, 0); for (int s = 0; s < ss; s++) { V3 d = dir(x + ((s % 2) + 0.5) / 2.0 - 0.0, y + ((s / 2) + 0.5) / Max(1.0, ss / 2.0)), org = eye; V3 c = new V3(0, 0, 0); double thr = 1; for (int b = 0; b < 8; b++) { float t = 1e9f; int tri; float hu, hv; bool hit = bv.Hit(org, d, ref t, out tri, out hu, out hv, false, true); double tg = d.y < -1e-6 ? -org.y / d.y : 1e9; if (!hit || tg < t) { if (tg < 400) { V3 g = org + d * tg; float ts = 1e9f; int q; float a1, a2; bool dark = bv.Hit(g + new V3(0, 0.002, 0), sun, ref ts, out q, out a1, out a2, true); double n = 0.90 + 0.18 * Nz.F(g.x * 1.5, 1, g.z * 1.5, 4); double near = 1; { double dx = Max(0, Abs(g.x) - 0.95), dz = Max(0, Abs(g.z) - 2.75), r = Sqrt(dx * dx + dz * dz); near = 0.45 + 0.55 * Brush.Sm(0, 0.8, r); } V3 l = up * near + (dark ? new V3(0, 0, 0) : sc * Max(0, sun.y)); V3 f = new V3(snow.x * l.x, snow.y * l.y, snow.z * l.z) * n * 0.55; f = Brush.Mix(f, sky(new V3(0, 0, 1)), Brush.Sm(15, 200, tg)); c = c + f * thr; } else c = c + sky(d) * thr; break; } tri = ord[tri]; int A = T[tri * 3], Bb = T[tri * 3 + 1], C = T[tri * 3 + 2]; V3 pos = org + d * t; if (gl[tri]) { V3 gn = N[A]; double fr = 0.10 + 0.55 * Pow(1 - Abs(V3.Dot(gn, d)), 4); V3 rd = d - gn * (2 * V3.Dot(gn, d)); c = c + sky(rd) * (thr * fr * 0.8); thr *= (1 - fr) * 0.86; org = pos + d * 0.0008; continue; } double w0 = 1 - hu - hv; V3 nn = (N[A] * w0 + N[Bb] * hu + N[C] * hv).Unit; V3 fn = V3.Cross(P[Bb] - P[A], P[C] - P[A]).Unit; if (V3.Dot(fn, d) > 0) { org = pos + d * 0.0008; if (b == 7) c = c + new V3(1, 0, 1) * thr; continue; } double uu = U[A].x * w0 + U[Bb].x * hu + U[C].x * hv, vv = U[A].y * w0 + U[Bb].y * hu + U[C].y * hv; V3 al = Lin(uu, vv); double nl = V3.Dot(nn, sun); bool sh = true; if (nl > 0) { float ts = 1e9f; int q; float a1, a2; V3 so = pos + fn * 0.004; sh = false; for (int z = 0; z < 6; z++) { ts = 1e9f; if (!bv.Hit(so, sun, ref ts, out q, out a1, out a2, false)) break; if (gl[ord[q]]) { so = so + sun * (ts + 0.001); continue; } sh = true; break; } } V3 am = nn.y > 0 ? Brush.Mix(side, up, nn.y) : Brush.Mix(side, dn, -nn.y); V3 li = am + (sh ? new V3(0, 0, 0) : sc * nl); c = c + new V3(al.x * li.x, al.y * li.y, al.z * li.z) * thr; break; } sum = sum + c; } sum = sum * (1.0 / ss); int k = (y * w + x) * 3; o[k] = Tone(sum.x); o[k + 1] = Tone(sum.y); o[k + 2] = Tone(sum.z); } });
        Tracer.Png(file, w, h, o);
    }
    static byte Tone(double v) { v *= 1.15; v = v / (1 + v * 0.22); return Bt(Pow(Max(0, Min(1, v)), 1 / 2.2)); }

    /// <summary>What a pixel of a picture shows: ex,ey,ez,lx,ly,lz,fov,px,py for pictures of 840 x 560.</summary>
    static void What(string s)
    {
        var who = new List<string>(); foreach (var p in Cad.Piece) if (p.Key != "wheel") for (int t = 0; t < p.Value.M.Count; t++) who.Add(p.Key + " " + (p.Value.C[t] >= 0 ? Mesh3.Sheets[p.Value.C[t]].Name : "mat " + p.Value.M[t]));
        double[] v = Array.ConvertAll(s.Split(new char[] { (char)44 }), D); for (int k = 7; k + 1 < v.Length; k += 2) { V3 eye = new V3(v[0], v[1], v[2]), f = (new V3(v[3], v[4], v[5]) - eye).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 420 / Tan(v[6] * PI / 360); V3 d = (f * foc + r * (v[k] - 420) - up * (v[k + 1] - 280)).Unit, o = eye; string l = v[k] + "," + v[k + 1] + ": "; for (int i = 0; i < 7; i++) { float t = 1e9f; int tri; float a, b; if (!B.Hit(o, d, ref t, out tri, out a, out b, false)) break; V3 q = o + d * t; int id = B.Order[tri]; l += (id < who.Count ? who[id] : "wheel") + $" ({q.x:0.000} {q.y:0.000} {q.z:0.000}) > "; o = q + d * 0.0006; } Console.WriteLine(l); }
    }

    /// <summary>Lists what stands out of the bodywork by less than 6 cm (it leaves dark spots and shows through).</summary>
    static void Poke(List<V3> P, List<int> T)
    {
        var who = new List<string>(); foreach (var p in Cad.Piece) if (p.Key != "wheel") for (int t = 0; t < p.Value.M.Count; t++) who.Add(p.Key + " " + (p.Value.C[t] >= 0 ? Mesh3.Sheets[p.Value.C[t]].Name : "mat " + p.Value.M[t])); var ord = B.Order; var seen = new Dictionary<string, List<V3>>();
        foreach (var h in Mesh3.Sheets) { if (h.Mat != Mat.Paint) continue; for (double x = h.X0 + 0.01; x < h.X1; x += 0.012) for (double y = h.Y0 + 0.01; y < h.Y1; y += 0.012) { V2 a = new V2(x, y); if (!Cutter.Within(h.Edge, h.Holes, a) || Rim(h, a) < 0.012) continue; V3 q = h.At(a), n = Mesh3.Normal(h.At, a, h.Side); float t = 0.06f; int tri; float u, v; if (B.Hit(q + n * 0.004, n, ref t, out tri, out u, out v, false)) { int o = ord[tri]; string k = h.Name + " <- " + (o < who.Count ? who[o] : "wheel"); List<V3> l; if (!seen.TryGetValue(k, out l)) seen[k] = l = new List<V3>(); l.Add(q); } } }
        foreach (var k in seen) { V3 lo = k.Value[0], hi = lo; foreach (V3 q in k.Value) { lo = new V3(Min(lo.x, q.x), Min(lo.y, q.y), Min(lo.z, q.z)); hi = new V3(Max(hi.x, q.x), Max(hi.y, q.y), Max(hi.z, q.z)); } Console.WriteLine($"{k.Key}: {k.Value.Count} points, x {lo.x:0.000}..{hi.x:0.000} y {lo.y:0.000}..{hi.y:0.000} z {lo.z:0.000}..{hi.z:0.000}"); }
    }

    static void Save(string file)
    {
        // whole numbers of a fifth of a millimetre, in the game's size and in the frame of the car's root (wheels, steering wheel: about their own centre)
        using (var fs = File.Create(file)) using (var gz = new GZipStream(fs, CompressionLevel.Optimal)) using (var w = new BinaryWriter(gz))
        {
            w.Write(0x57444143); w.Write(Parts.Count); foreach (var p in Parts)
            {
                bool local = p.Name == "wheel" || p.Name == "steering"; w.Write(p.Name); w.Write(p.Glass); w.Write(p.P.Count); w.Write(p.T.Count); foreach (V3 v in p.P) { V3 q = (p.Name == "steering" ? v - Cad.SteerAt : v) * Scale + (local ? new V3(0, 0, 0) : new V3(0, 0, ShiftZ)); foreach (double a in new[] { q.x, q.y, q.z }) { double f = Round(a * 5000); if (Abs(f) > 32767) throw new Exception(p.Name + " too far " + a); w.Write((short)f); } }
                foreach (V3 n in p.N) { w.Write((sbyte)Round(n.x * 127)); w.Write((sbyte)Round(n.y * 127)); w.Write((sbyte)Round(n.z * 127)); } foreach (V2 u in p.U) { w.Write((ushort)Round(Max(0, Min(1, u.x)) * 65535)); w.Write((ushort)Round(Max(0, Min(1, u.y)) * 65535)); } foreach (int i in p.T) w.Write((ushort)i);
            }
        }
    }
    static double D(string s) { return double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    // <cams> <folder> <step> <black|gold> <size of the pictures 0..1> views...
    static void Main(string[] a)
    {
        System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; var sw = System.Diagnostics.Stopwatch.StartNew(); Cad.Fine = false; Mesh3.Step = D(a[2]); Brush.Gold = a[3] == "gold"; Cad.Build(); Cad.Extras(); Layout(); Leak.Flips();
        var P = new List<V3>(); var T = new List<int>(); var see = new List<bool>(); Action<Mesh3, Func<V3, V3>> add = (m, f) => { int b = P.Count; foreach (V3 v in m.P) P.Add(f(v)); foreach (int i in m.T) T.Add(b + i); foreach (int i in m.M) see.Add(i == Mat.Glass); }; foreach (var p in Cad.Piece) if (p.Key != "wheel") add(p.Value, v => v); foreach (double z in new[] { Cad.AxF, Cad.AxR }) { double x = z > 0 ? 0.826 : 0.824; add(Cad.Piece["wheel"], v => v + new V3(x, Cad.HubY + 0.008, z)); add(Cad.Piece["wheel"].Other(), v => v + new V3(-x, Cad.HubY + 0.008, z)); } B = new Bvh(P, T, t => see[t]);
        if (a[4] == "leak" || a[4] == "open" || a[4] == "holes") { if (Environment.GetEnvironmentVariable("CAD_BACKS") == "1") { Leak.Find(); Leak.Second = true; } Leak.Run(a[1], a[4]); for (int i = 5; i < a.Length; i++) Leak.Shot(Path.Combine(a[1], "leak" + (i - 5) + ".png"), a[i]); return; } if (a[4] == "poke") { Poke(P, T); return; } if (a[4] == "clear") { Cad.Clear(); return; } if (a[4] == "what") { What(a[5]); return; } if (!Only) Leak.Find(); Fill(); Console.WriteLine($"painted {sw.Elapsed.TotalSeconds:0.0} s"); if (Only) { var o = new Dictionary<string, Mesh3> { { "wheel", Cad.Piece["wheel"] } }; Cad.Piece.Clear(); Cad.Loose.Clear(); Cad.Piece["wheel"] = o["wheel"]; } foreach (var p in Cad.Piece) { V3 off = p.Key == "wheel" ? new V3(0.826, Cad.HubY + 0.008, Cad.AxF) : new V3(0, 0, 0); Split(p.Key, p.Value, v => v + off); } var seen = new List<Part>(Parts); foreach (var l in Cad.Loose) Raw(l.Key, l.Value); int nt = 0, nv = 0; foreach (var p in Parts) { nt += p.T.Count / 3 * (p.Name == "wheel" ? 4 : 1); nv += p.P.Count; V3 lo = new V3(9, 9, 9), hi = new V3(-9, -9, -9); foreach (V3 q in p.P) { lo = new V3(Min(lo.x, q.x), Min(lo.y, q.y), Min(lo.z, q.z)); hi = new V3(Max(hi.x, q.x), Max(hi.y, q.y), Max(hi.z, q.z)); } double dz = p.Name == "wheel" ? 0 : ShiftZ; Console.WriteLine($"  {p.Name}: {p.T.Count / 3} triangles, {p.P.Count} corners, game box x {lo.x * Scale:0.000}..{hi.x * Scale:0.000} y {lo.y * Scale:0.000}..{hi.y * Scale:0.000} z {lo.z * Scale + dz:0.000}..{hi.z * Scale + dz:0.000}"); } Console.WriteLine($"{nt} triangles, {nv} corners, {sw.Elapsed.TotalSeconds:0.0} s");
        if (!Only) { Tracer.Png(Path.Combine(a[1], "cadwell_" + a[3] + ".png"), W, H, Pic); Save(Path.Combine(a[1], "cadwell.bin")); Small(a[1]); Dxt.Save(Path.Combine(a[1], "cadwell_" + a[3] + ".tex"), W, H, Pic, Path.Combine(a[1], "decoded.png")); } Console.WriteLine($"compressed {sw.Elapsed.TotalSeconds:0.0} s"); if (Environment.GetEnvironmentVariable("CAD_SNOW") != "1") Parts = seen; else Parts.RemoveAll(q => q.Name.StartsWith("glow") || q.Name == "dashface"); double k = D(a[4]); int w = (int)(1200 * k), h = (int)(800 * k);
        for (int i = 5; i < a.Length; i++) { int c = a[i].IndexOf(':'); string name = c < 0 ? a[i] : a[i].Substring(0, c); V3 eye, look; Func<double, double, V3> dir; if (c < 0) { double[] cam = Photo.Cam(a[0], name); eye = new V3(cam[0], cam[1], cam[2]); look = new V3(0, 0.6, 0); dir = (u, v) => Photo.Ray(cam, u / k, v / k); } else { double[] v = Array.ConvertAll(a[i].Substring(c + 1).Split(','), D); eye = new V3(v[0], v[1], v[2]); look = new V3(v[3], v[4], v[5]); V3 f = (look - eye).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 0.5 * w / Tan(v[6] * PI / 360); dir = (x, y) => (f * foc + r * (x - w * 0.5) - up * (y - h * 0.5)).Unit; } double az = Atan2(eye.x - look.x, eye.z - look.z) + 0.8; Shoot(Path.Combine(a[1], "g_" + name + ".png"), eye, dir, w, h, 4, new V3(Sin(az) * 0.8, 0.55, Cos(az) * 0.8).Unit); }
        Console.WriteLine($"done {sw.Elapsed.TotalSeconds:0.0} s");
    }
}