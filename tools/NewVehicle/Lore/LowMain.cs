using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using static System.Math;

/// <summary>Makes the simple version of a car: sheets on one picture, the picture itself, the file for the game and pictures to look at.</summary>
static class LowMain
{
    public static int W = 2048, H = 1024; public const int Strip = 16, Pad = 3; public const double Scale = 1.15; public static double ShiftZ = 0.36;
    static readonly string[] sw = { "void", "dark", "under", "red", "grey" };
    /// <summary>The plain dark patch used for the second side of a sheet.</summary>
    public static V2 Swatch(Sh s) { int k = s.Look == "void" ? 0 : s.Look == "seat" || s.Look == "vinyl" || s.Look == "card" || s.Look == "cloth" || s.Look == "carpet" || s.Look == "dash" || s.Look == "wheelrim" ? Car.Now.Cabin : s.Look == "bumper" || s.Look == "grey" ? 4 : s.Look == "under" || s.Look == "bay" || s.Look == "paint" || s.Look == "roof" || s.Look == "jamb" ? 2 : 1; return new V2((k * 48 + 24.0) / W, 1 - (H - Strip * 0.5) / H); }
    public static V2 Uv(Sh s, V2 q) { if (s.Look == "void") return Swatch(s); V2 p = Pixel(s, q); return new V2(p.x / W, 1 - p.y / H); }
    /// <summary>Where a point of the drawing lies on the picture, in dots.</summary>
    public static V2 Pixel(Sh a, V2 q) { Sh s = a.Src; double u = Pad + (q.x - s.X0) * s.Dpm, v = Pad + (s.Y1 - q.y) * s.Dpm; return s.Turn ? new V2(s.X + v, s.Y + u) : new V2(s.X + u, s.Y + v); }
    /// <summary>Each pane has the whole picture of the frost: across (or along) and up.</summary>
    public static V2 Pane(Pc g, V3 p) { double y0 = 1e9, y1 = -1e9, w0 = 1e9, w1 = -1e9; bool wide = g.Name == "glass_front" || g.Name == "glass_rear"; foreach (Sh s in g.S) foreach (V3 q in s.P) { double w = wide ? q.x : q.z; w0 = Min(w0, w); w1 = Max(w1, w); y0 = Min(y0, q.y); y1 = Max(y1, q.y); } double v = (p.y - y0) / (y1 - y0); if (!wide) return new V2((p.z - w0) / (w1 - w0), v); double[] h = g.Name == "glass_front" ? Car.Now.FrontHalf : Car.Now.RearHalf; foreach (Sh s in g.S) if (s.Name == "glass_corner" && Abs(p.x) > h[0] * 1.1) { double a0 = 1e9, a1 = -1e9; foreach (V3 q in s.P) { double w = Abs(q.x) + q.z; a0 = Min(a0, w); a1 = Max(a1, w); } return new V2((Abs(p.x) + p.z - a0) / (a1 - a0), v); }      // a window round the corner of a cab: a picture of its own
        return new V2(0.5 + 0.5 * p.x / (h[0] + (h[1] - h[0]) * v), v); }

    // ------------------------------------------------------------------ places on the picture
    sealed class Rc { public int x, y, w, h; }
    static bool Fit(List<Sh> l, double dpm)
    {
        foreach (Sh s in l) { s.Dpm = dpm * s.Fine; int a = (int)Ceiling((s.X1 - s.X0) * s.Dpm) + 2 * Pad, b = (int)Ceiling((s.Y1 - s.Y0) * s.Dpm) + 2 * Pad; s.Turn = b > a; s.w = Max(a, b); s.h = Min(a, b); if (s.w > W || s.h > H) return false; }
        var free = new List<Rc> { new Rc { x = 0, y = 0, w = W, h = H - Strip } }; foreach (Sh s in l.OrderByDescending(q => q.w * 0.35 + q.h).ThenByDescending(q => q.w))
        {
            Rc best = null; long score = long.MaxValue; bool stand = false; foreach (Rc f in free) for (int k = 0; k < 2; k++) { int a = k == 0 ? s.w : s.h, b = k == 0 ? s.h : s.w; if (a > f.w || b > f.h) continue; long q = Min(f.w - a, f.h - b) * 10000L + f.y + f.x / 8; if (q < score) { score = q; best = f; stand = k == 1; } } if (best == null) return false;
            if (stand) { int t = s.w; s.w = s.h; s.h = t; s.Turn = !s.Turn; } s.X = best.x; s.Y = best.y; var next = new List<Rc>(); foreach (Rc f in free) { if (s.X >= f.x + f.w || s.X + s.w <= f.x || s.Y >= f.y + f.h || s.Y + s.h <= f.y) { next.Add(f); continue; } if (s.X > f.x) next.Add(new Rc { x = f.x, y = f.y, w = s.X - f.x, h = f.h }); if (s.X + s.w < f.x + f.w) next.Add(new Rc { x = s.X + s.w, y = f.y, w = f.x + f.w - s.X - s.w, h = f.h }); if (s.Y > f.y) next.Add(new Rc { x = f.x, y = f.y, w = f.w, h = s.Y - f.y }); if (s.Y + s.h < f.y + f.h) next.Add(new Rc { x = f.x, y = s.Y + s.h, w = f.w, h = f.y + f.h - s.Y - s.h }); }
            free = next.Where((a, i) => !next.Where((b, j) => j != i && a.x >= b.x && a.y >= b.y && a.x + a.w <= b.x + b.w && a.y + a.h <= b.y + b.h && (j < i || a.x != b.x || a.y != b.y || a.w != b.w || a.h != b.h)).Any()).ToList();
        }
        return true;
    }
    public static List<Sh> Own(Dictionary<string, Pc> all) { var l = new List<Sh>(); foreach (var p in all.Values) if (!p.Glass) foreach (Sh s in p.S) if (s.Of == null && s.Look != "void") l.Add(s); return l; }
    static void Layout(Dictionary<string, Pc> all)
    {
        foreach (var p in all.Values) foreach (Sh s in p.S) s.Size(); var l = Own(all); double lo = 60, hi = 900; for (int i = 0; i < 18; i++) { double m = (lo + hi) / 2; if (Fit(l, m)) lo = m; else hi = m; } Fit(l, lo); double used = l.Sum(s => (double)s.w * s.h); Console.WriteLine($"{l.Count} sheets, {lo:0} points a metre, {used / (W * (H - Strip)) * 100:0} % of the picture in use");
    }

    // ------------------------------------------------------------------ the file for the game
    static int nt, nv;
    static void Save(string file, Dictionary<string, Pc> all, Dictionary<string, Mesh3> loose, V3 steerAt)
    {
        using (var fs = File.Create(file)) using (var gz = new GZipStream(fs, CompressionLevel.Optimal)) using (var w = new BinaryWriter(gz))
        {
            w.Write(0x57444143); w.Write(all.Count + loose.Count); Action<string, bool, List<V3>, List<V3>, List<V2>, List<int>> put = (name, glass, P, N, U, T) =>
            {
                bool local = name == "wheel" || name == "steering" || Car.Now.At != null && Car.Now.At.ContainsKey(name); w.Write(name); w.Write(glass); w.Write(P.Count); w.Write(T.Count); if (P.Count > 65535) throw new Exception(name + " too big"); foreach (V3 v in P) { V3 q = (name == "steering" ? v - steerAt : v) * Scale + (local ? new V3(0, 0, 0) : new V3(0, 0, ShiftZ)); foreach (double a in new[] { q.x, q.y, q.z }) { double f = Round(a * 5000); if (Abs(f) > 32767 || double.IsNaN(f)) throw new Exception(name + " too far " + a); w.Write((short)f); } }
                foreach (V3 n in N) { w.Write((sbyte)Round(n.x * 127)); w.Write((sbyte)Round(n.y * 127)); w.Write((sbyte)Round(n.z * 127)); } foreach (V2 u in U) { w.Write((ushort)Round(Max(0, Min(1, u.x)) * 65535)); w.Write((ushort)Round(Max(0, Min(1, u.y)) * 65535)); } foreach (int i in T) w.Write((ushort)i); int k = name == "wheel" ? Car.Now.At != null ? 2 : 4 : name.StartsWith("track") && name != "track0" ? 0 : 1; nt += T.Count / 3 * k; nv += P.Count * k;
            };
            foreach (var p in all) { List<V3> P, N; List<V2> U; List<int> T; Flat(p.Value, out P, out N, out U, out T); put(p.Key, p.Value.Glass, P, N, U, T); } foreach (var l in loose) put(l.Key, false, l.Value.P, l.Value.N, l.Value.U, l.Value.T);
        }
        Console.WriteLine($"{Path.GetFileName(file)}: {nt} triangles, {nv} corners in all, {new FileInfo(file).Length / 1024} kB");
    }
    /// <summary>One mesh of a piece: a corner is shared when place, normal and colour are the same.</summary>
    static void Flat(Pc p, out List<V3> P, out List<V3> N, out List<V2> U, out List<int> T)
    {
        var a = new List<V3>(); var n = new List<V3>(); var u = new List<V2>(); var t = new List<int>(); var key = new Dictionary<(int, int, int, int, int, int), int>(); Func<double, double, int> r = (v, k) => (int)Round(v * k); Action<V3, V3, V2> add = (x, m, q) => { var id = (r(x.x, 5000), r(x.y, 5000), r(x.z, 5000), r(m.x, 60) * 200 + r(m.y, 60), r(m.z, 60), r(q.x, 16000) * 20000 + r(q.y, 16000)); int i; if (!key.TryGetValue(id, out i)) { i = a.Count; key[id] = i; a.Add(x); n.Add(m); u.Add(q); } t.Add(i); };
        foreach (Sh s in p.S) for (int i = 0; i < s.Count; i++) { for (int k = 0; k < 3; k++) { int c = s.T[i * 3 + k]; add(s.P[c], s.N[i * 3 + k], p.Glass ? Pane(p, s.P[c]) : Uv(s, s.Q[c])); } if (s.Back.Contains(i)) for (int k = 2; k >= 0; k--) add(s.P[s.T[i * 3 + k]], s.N[i * 3 + k] * -1, Swatch(s)); }
        P = a; N = n; U = u; T = t;
    }

    /// <summary>The gauges of the detailed Cadwell (the same as Baker.Small paints, without baking the car).</summary>
    static void FineDash(string folder)
    {
        int w = Cad.DashW, h = Cad.DashH; var o = new byte[w * h * 4]; const int S = 3; double q = 1 / Cad.DashDpm; Func<double, byte> bt = v => (byte)Max(0, Min(255, v * 255 + 0.5));
        for (int i = 0; i < o.Length; i += 4) { o[i] = 13; o[i + 1] = 13; o[i + 2] = 15; o[i + 3] = 255; }
        Action<double, double, int, bool> draw = (x0, y1, top, clock) => { int pw = (int)Round((clock ? Cad.ClkX1 - Cad.ClkX0 : Cad.WinX1 - Cad.WinX0) * Cad.DashDpm), ph = (int)Round((clock ? Cad.ClkY1 - Cad.ClkY0 : Cad.WinY1 - Cad.WinY0) * Cad.DashDpm); for (int j = 0; j < Min(h - top, ph + 2); j++) for (int i = 0; i < Min(w, pw + 2); i++) { V3 c = new V3(0, 0, 0); for (int a = 0; a < S * S; a++) { double x = x0 + (i + (a % S + 0.5) / S) * q, y = y1 - (j + (a / S + 0.5) / S) * q; c = c + (clock ? Brush.Clock(x, y, 0.00022) : Brush.Window(x, y, 0.00022)); } c = c * (1.0 / (S * S)); int n = ((top + j) * w + i) * 4; o[n] = bt(c.x); o[n + 1] = bt(c.y); o[n + 2] = bt(c.z); o[n + 3] = 255; } };
        draw(Cad.WinX0, Cad.WinY1, 0, false); draw(Cad.ClkX0, Cad.ClkY1, Cad.ClkTop, true); Easel.PngA(Path.Combine(folder, "cadwell_dash.png"), w, h, o);
    }
    static double D(string s) { return double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    // <car> <folder> <what: list|clay|gray|paint|slits|what> <size 0..1> views name:ex,ey,ez,lx,ly,lz,fov[,open]
    static void Main(string[] a)
    {
        System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; var sw = System.Diagnostics.Stopwatch.StartNew(); Mesh3.Step = 1; string mode = a[2]; Car car = Car.Now = Car.Get(a[0]); W = car.AtlasW; H = car.AtlasH; ShiftZ = car.Shift; car.Build(); var all = car.Low; var loose = car.Loose; Whole.Shut = !car.Doors; Directory.CreateDirectory(a[1]);
        foreach (var p in all) foreach (Sh s in p.Value.S) foreach (V3 v in s.P) if (double.IsNaN(v.x + v.y + v.z)) throw new Exception("bad corner in " + p.Key + " " + s.Name); Whole.Normals(all.Values); Whole.Edges(all.Values);
        if (mode == "list") { int sum = 0; foreach (var p in all) { int n = p.Value.S.Sum(s => s.Count), k = p.Key == "wheel" ? car.At != null ? 2 : 4 : p.Key.StartsWith("track") && p.Key != "track0" ? 0 : 1; sum += n * k; if (k == 0) continue; Console.WriteLine($"{p.Key}: {n}{(k > 1 ? " x 4" : "")}   " + string.Join(" ", p.Value.S.Where(s => s.Of == null).Select(s => s.Name + " " + s.Count))); } foreach (var l in loose) Console.WriteLine($"{l.Key}: {l.Value.M.Count}"); Console.WriteLine($"{sum} triangles without snow"); return; }
        if (mode == "dash") { Unit.Only = true; Rays.Atlas = new Rays.Tex(); foreach (bool mph in new[] { false, true }) { Unit.Mph = mph; car.Art(all, a[1]); if (a[0] == "cad") FineDash(a[1]); } Console.WriteLine($"gauges {sw.Elapsed.TotalSeconds:0.0} s"); return; }
        if (mode == "poke") { Rays.Poke(all); return; } if (mode == "bay") { Rays.Backs(all, false); Rays.Bay(all, D(a[3]), D(a[4]), D(a[5]), D(a[6]), a.Length > 7 ? D(a[7]) : 0.03); return; } if (mode != "slits" || a.Length > 3) Rays.Backs(all, mode == "backs"); if (mode == "backs") return; if (mode == "slits") { Rays.Slits(all); return; } if (mode == "what") { Rays.Scene(all, false); for (int i = 3; i < a.Length; i++) Rays.What(a[i]); return; }
        Layout(all); if (mode == "paint") { Rays.Scene(all, false); car.Art(all, a[1]); Console.WriteLine($"painted {sw.Elapsed.TotalSeconds:0.0} s"); Save(Path.Combine(a[1], car.File + ".bin"), all, loose, car.SteerAt); }
        double z = D(a[3]); int w = (int)(1200 * z), h = (int)(800 * z); for (int i = 4; i < a.Length; i++) { int c = a[i].IndexOf(':'); string[] v = a[i].Substring(c + 1).Split(','); double[] q = v.Take(7).Select(D).ToArray(); string ex = string.Join(",", v.Skip(7)); Rays.Shoot(Path.Combine(a[1], "l_" + a[i].Substring(0, c) + ".png"), all, ex.Contains("snow") ? loose : null, mode, ex.Contains("open"), new V3(q[0], q[1], q[2]), new V3(q[3], q[4], q[5]), q[6], w, h, 4); }
        Console.WriteLine($"done {sw.Elapsed.TotalSeconds:0.0} s");
    }
}
