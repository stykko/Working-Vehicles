using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static System.Math;

/// <summary>The game only draws the outer side of a triangle. This looks at the car from everywhere and lists the places where one looks through the back of a sheet.</summary>
static class Leak
{
    sealed class Spot { public int Out, In; public V3 Lo = new V3(99, 99, 99), Hi = new V3(-99, -99, -99); public string From = ""; public Dictionary<string, int> Behind = new Dictionary<string, int>(); }
    static readonly string[] matName = new string[40];
    static Bvh B; static V3[] G; static string[] who; static bool[] glass; static int[] ord; static int[] local; static string[] of;
    /// <summary>Triangles of a sheet that look the other way than the sheet itself (thin ones along a crease): turned round.</summary>
    public static void Flips()
    {
        int n = 0; var where = new List<string>(); foreach (var p in Cad.Piece) { if (p.Key == "wheel") continue; Mesh3 m = p.Value; for (int t = 0; t < m.M.Count; t++) { if (m.C[t] < 0) continue; int a = m.T[t * 3], b = m.T[t * 3 + 1], c = m.T[t * 3 + 2]; Sheet s = Mesh3.Sheets[m.C[t]]; V2 q = new V2((m.U[a].x + m.U[b].x + m.U[c].x) / 3, (m.U[a].y + m.U[b].y + m.U[c].y) / 3); V3 g = V3.Cross(m.P[b] - m.P[a], m.P[c] - m.P[a]); if (g.Len < 1e-9) continue; V3 w = m.N[a] + m.N[b] + m.N[c], o = Mesh3.Normal(s.At, q, s.Side); V3 at = (m.P[a] + m.P[b] + m.P[c]) * (1 / 3.0); if (s.At(q).x * at.x < 0) o = new V3(-o.x, o.y, o.z); double d1 = V3.Dot(g.Unit, o), d2 = V3.Dot(g.Unit, w.Unit); if (d1 > -0.25) continue; where.Add($"{p.Key}:{s.Name} ({at.x:0.000} {at.y:0.000} {at.z:0.000}) sheet {d1:0.00} corners {d2:0.00} area {g.Len * 5000:0.0} cm2"); m.T[t * 3 + 1] = c; m.T[t * 3 + 2] = b; n++; } } Console.WriteLine($"{n} triangles turned round; odd ones: {where.Count}"); if (Environment.GetEnvironmentVariable("CAD_WHO") == "1") foreach (string w in where.Take(40)) Console.WriteLine("  " + w);
    }
    /// <summary>For every piece the triangles that somebody can see from behind: the baker gives them a second side.</summary>
    public static readonly Dictionary<string, HashSet<int>> Backs = new Dictionary<string, HashSet<int>>();
    public static void Find()
    {
        Backs.Clear(); foreach (bool open in new[] { false, true })
        {
            Scene(open); var cams = new List<(string, V3, V3, double)>(); Cams(cams, open, 6); foreach (V3 e in eyes) foreach (V3 d in new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0.001), new V3(0, -1, 0.001), new V3(0, 0, 1), new V3(0, 0, -1) }) cams.Add(("in", e, e + d, 90));
            var hit = new int[who.Length]; const int w = 330, h = 220; Parallel.ForEach(cams, cam => { V3 f = (cam.Item3 - cam.Item2).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); int H = cam.Item1 == "in" ? w : h; double foc = 0.5 * H / Tan(cam.Item4 * PI / 360); for (int y = 0; y < H; y++) for (int x = 0; x < w; x++) { V3 d = (f * foc + r * (x + 0.5 - w * 0.5) - up * (y + 0.5 - H * 0.5)).Unit; int back; V3 at; double gap; bool pane; See(cam.Item2, d, out back, out at, out gap, out pane); if (back >= 0 && gap > 0.012) System.Threading.Interlocked.Increment(ref hit[back]); } });
            if (!open) { const int side = 200; var from = Places(); Parallel.For(0, from.Count, e => { V3 o = from[e]; foreach (V3 f in new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0), new V3(0, -1, 0), new V3(0, 0, 1), new V3(0, 0, -1) }) { V3 r = Abs(f.y) > 0.5 ? new V3(1, 0, 0) : V3.Cross(new V3(0, 1, 0), f), up = V3.Cross(f, r); for (int y = 0; y < side; y++) for (int x = 0; x < side; x++) { int back; V3 at; double gap; bool pane; See(o, (f + r * ((x + 0.5) * 2 / side - 1) + up * ((y + 0.5) * 2 / side - 1)).Unit, out back, out at, out gap, out pane); if (back >= 0 && gap > 0.012 && !pane) System.Threading.Interlocked.Increment(ref hit[back]); } } }); }
            for (int t = 0; t < hit.Length; t++) if (hit[t] > 0 && !who[t].EndsWith(":hoodIn") && !who[t].EndsWith(":lidIn") && !who[t].EndsWith(":lidFaceIn")) { HashSet<int> l; if (!Backs.TryGetValue(of[t], out l)) Backs[of[t]] = l = new HashSet<int>(); l.Add(local[t]); }
        }
        if (Environment.GetEnvironmentVariable("CAD_WHO") == "1") foreach (bool open in new[] { false, true }) { Scene(open); var l = new Dictionary<string, int[]>(); for (int t = 0; t < who.Length; t++) { int[] c; if (!l.TryGetValue(who[t], out c)) l[who[t]] = c = new int[2]; c[1]++; if (Has(t)) c[0]++; } Console.WriteLine(string.Join("\n", l.Where(p => p.Value[0] > 0).OrderByDescending(p => p.Value[0]).Take(40).Select(p => $"  {p.Key}: {p.Value[0]} of {p.Value[1]}"))); break; }
        int n = 0; foreach (var p in Backs) n += p.Value.Count * (p.Key == "wheel" ? 4 : 1); Console.WriteLine($"{n} triangles need a second side: {string.Join(", ", Backs.Select(p => p.Key + " " + p.Value.Count))}");
    }

    static void Scene(bool open)
    {
        foreach (var f in typeof(Mat).GetFields()) matName[(int)f.GetValue(null)] = f.Name;
        var P = new List<V3>(); var T = new List<int>(); var W = new List<string>(); var gl = new List<bool>(); var O = new List<string>(); var K = new List<int>();
        Action<string, Mesh3, Func<V3, V3>> add = (name, m, f) => { int b = P.Count; foreach (V3 v in m.P) P.Add(f(v)); foreach (int i in m.T) T.Add(b + i); for (int t = 0; t < m.M.Count; t++) { O.Add(name); K.Add(t); gl.Add(m.M[t] == Mat.Glass); W.Add(name + ":" + (m.C[t] >= 0 ? Mesh3.Sheets[m.C[t]].Name : matName[m.M[t]])); } };
        foreach (var p in Cad.Piece)
        {
            if (p.Key == "wheel") continue; Func<V3, V3> f = v => v;
            if (open && (p.Key == "hood" || p.Key == "trunk" || p.Key == "glove" || p.Key == "fuel"))
            {
                double an = (p.Key == "hood" ? -52 : p.Key == "trunk" ? 58 : p.Key == "glove" ? -40 : 100) * PI / 180, ca = Cos(an), sa = Sin(an), hz = p.Key == "hood" ? 0.68 : p.Key == "trunk" ? -1.70 : p.Key == "glove" ? (0.900 - 0.36) / 1.15 : (-3.033 - 0.36) / 1.15, hy = p.Key == "hood" ? 0.90 : p.Key == "trunk" ? 0.93 : p.Key == "glove" ? 0.714 / 1.15 : 0.453 / 1.15;
                f = v => new V3(v.x, hy + (v.y - hy) * ca - (v.z - hz) * sa, hz + (v.y - hy) * sa + (v.z - hz) * ca);
            }
            add(p.Key, p.Value, f);
        }
        foreach (double z in new[] { Cad.AxF, Cad.AxR }) { double x = z > 0 ? 0.826 : 0.824; add("wheel", Cad.Piece["wheel"], v => v + new V3(x, Cad.HubY + 0.008, z)); add("wheel", Cad.Piece["wheel"].Other(), v => v + new V3(-x, Cad.HubY + 0.008, z)); }
        B = new Bvh(P, T, t => gl[t]); ord = B.Order; of = O.ToArray(); local = K.ToArray(); who = W.ToArray(); glass = gl.ToArray(); G = new V3[who.Length]; for (int t = 0; t < G.Length; t++) G[t] = V3.Cross(P[T[t * 3 + 1]] - P[T[t * 3]], P[T[t * 3 + 2]] - P[T[t * 3]]).Unit;
    }

    /// <summary>What the game shows along a ray: the first outer side. back = first sheet seen from behind before it (-1 = none), at = where, pane = went through glass.</summary>
    static int See(V3 o, V3 d, out int back, out V3 at, out double gap, out bool pane)
    {
        back = -1; at = o; gap = 0; pane = false; double run = 0, first = 0;
        for (int k = 0; k < 40; k++)
        {
            float t = 60; if (d.y < -1e-6) t = Min(60, (float)(o.y / -d.y)); int tri; float u, v; if (t <= 0 || !B.Hit(o, d, ref t, out tri, out u, out v, false)) { gap = 99; return -1; }
            int q = ord[tri]; run += t; V3 h = o + d * t; if (glass[q]) { pane = true; } else if (V3.Dot(G[q], d) < 0 || Second && back != q && Has(q)) { gap = back >= 0 ? run - first : 0; return q; } else if (back < 0) { back = q; at = h; first = run; }
            o = h + d * 1e-4; run += 1e-4;
        }
        gap = 99; return -1;
    }

    public static bool Second; static bool Has(int q) { HashSet<int> l; return Backs.TryGetValue(of[q], out l) && l.Contains(local[q]); }
    static void Cams(List<(string, V3, V3, double)> c, bool open, int step = 12)
    {
        for (int a = 0; a < 360; a += step)
        {
            double r = a * PI / 180, sx = Sin(r), cz = Cos(r); double k = 1 / Max(Abs(sx) / 0.95, Abs(cz) / 2.75); V3 rim = new V3(sx * k, 0.62, cz * k), n = new V3(sx, 0, cz * 0.7).Unit;
            foreach (double y in new[] { 0.35, 0.75, 1.15, 1.5, 1.9 }) { c.Add(($"out a{a} y{y:0.0} far", rim + n * 3 + new V3(0, y - 0.62, 0), new V3(0, 0.6, rim.z * 0.5), 60)); c.Add(($"out a{a} y{y:0.0} near", rim + n * 0.9 + new V3(0, y - 0.62, 0), rim, 95)); }
        }
        if (open) foreach (double x in new[] { -0.8, -0.3, 0.3, 0.8 }) { c.Add(($"bay x{x}", new V3(x, 1.5, 3.0), new V3(0, 0.6, 1.6), 80)); c.Add(($"bay side x{x}", new V3(Sign(x) * 1.5, 1.5, 1.6 + x), new V3(0, 0.6, 1.5), 80)); c.Add(($"trunk x{x}", new V3(x, 1.4, -3.5), new V3(0, 0.6, -2.3), 80)); }
    }
    static readonly V3[] eyes = { new V3(-0.395, 1.175, -0.135), new V3(0.395, 1.175, -0.135), new V3(-0.30, 1.10, 0.0), new V3(0.30, 1.10, 0.0), new V3(0, 1.15, -0.05) };

    static List<V3> Places() { var from = new List<V3>(eyes); foreach (double x in new[] { -0.55, -0.25, 0.0, 0.25, 0.55 }) foreach (double y in new[] { 0.62, 0.85, 1.02, 1.14 }) foreach (double z in new[] { -1.05, -0.72, -0.30, 0.10 }) from.Add(new V3(x, y, z)); return from; }
    /// <summary>Slits of the cabin: rays from many places inside that get out without meeting a sheet or a glass, gathered by where they leave the cabin.</summary>
    public static void Holes()
    {
        Scene(false); var from = Places();
        var found = new Dictionary<string, List<(V3, V3)>>(); object gate = new object(); const int n = 260;
        Parallel.For(0, from.Count, e =>
        {
            var mine = new List<(V3, V3)>(); V3 o = from[e]; foreach (V3 f in new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0), new V3(0, -1, 0), new V3(0, 0, 1), new V3(0, 0, -1) }) { V3 r = Abs(f.y) > 0.5 ? new V3(1, 0, 0) : V3.Cross(new V3(0, 1, 0), f), up = V3.Cross(f, r); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { V3 d = (f + r * ((x + 0.5) * 2 / n - 1) + up * ((y + 0.5) * 2 / n - 1)).Unit; int back; V3 at; double gap; bool pane; if (See(o, d, out back, out at, out gap, out pane) >= 0 || pane || back >= 0) continue; int near = 0; foreach (var w in new[] { r, up, r * -1, up * -1 }) { V3 d2 = (d + w * 2e-5).Unit; if (See(o, d2, out back, out at, out gap, out pane) < 0 && !pane && back < 0) near++; } if (near < 2) continue; mine.Add((o, d)); } }
            lock (gate) foreach (var h in mine) { double k = 9; foreach (double t in new[] { (0.79 - h.Item1.x) / h.Item2.x, (-0.79 - h.Item1.x) / h.Item2.x, (0.25 - h.Item1.y) / h.Item2.y, (1.33 - h.Item1.y) / h.Item2.y, (0.60 - h.Item1.z) / h.Item2.z, (-1.5 - h.Item1.z) / h.Item2.z }) if (t > 0 && t < k) k = t; V3 p = h.Item1 + h.Item2 * k; string key = $"{(p.x > 0 ? "R" : "L")} y {Round(p.y * 10) / 10:0.0} z {Round(p.z * 5) / 5:0.0}"; List<(V3, V3)> l; if (!found.TryGetValue(key, out l)) found[key] = l = new List<(V3, V3)>(); l.Add((h.Item1, p)); }
        });
        Console.WriteLine($"holes from {from.Count} places: {found.Values.Sum(l => l.Count)} rays"); foreach (var p in found.OrderByDescending(p => p.Value.Count).Take(34)) { var l = p.Value; V3 a = l[l.Count / 2].Item1, b = l[l.Count / 2].Item2; Console.WriteLine($"  {p.Key}: {l.Count} rays from {l.Select(q => q.Item1.x + " " + q.Item1.y + " " + q.Item1.z).Distinct().Count()} places, x {l.Min(q => q.Item2.x):0.00}..{l.Max(q => q.Item2.x):0.00} y {l.Min(q => q.Item2.y):0.000}..{l.Max(q => q.Item2.y):0.000} z {l.Min(q => q.Item2.z):0.000}..{l.Max(q => q.Item2.z):0.000}, one from ({a.x:0.00} {a.y:0.00} {a.z:0.00}) to ({b.x:0.000} {b.y:0.000} {b.z:0.000})"); }
    }

    public static void Run(string folder, string how)
    {
        if (how == "holes") { Holes(); return; }
        bool open = how == "open"; Scene(open); var cams = new List<(string, V3, V3, double)>(); Cams(cams, open);
        foreach (V3 e in eyes) foreach (V3 d in new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0.001), new V3(0, -1, 0.001), new V3(0, 0, 1), new V3(0, 0, -1) }) cams.Add(($"in {e.x:0.00}", e, e + d, 90));
        var all = new Dictionary<string, Spot>[2] { new Dictionary<string, Spot>(), new Dictionary<string, Spot>() }; var holes = new Dictionary<string, int>(); var insideSees = new Dictionary<string, int>(); object gate = new object(); const int w = 270, h = 180;
        Parallel.ForEach(cams, cam =>
        {
            bool ins = cam.Item1.StartsWith("in"); var mine = new Dictionary<string, Spot>(); var hol = new Dictionary<string, int>(); var saw = new Dictionary<string, int>(); V3 f = (cam.Item3 - cam.Item2).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); int H = ins ? w : h; double foc = 0.5 * H / Tan(cam.Item4 * PI / 360);
            for (int y = 0; y < H; y++) for (int x = 0; x < w; x++)
            {
                V3 d = (f * foc + r * (x + 0.5 - w * 0.5) - up * (y + 0.5 - H * 0.5)).Unit; int back; V3 at; double gap; bool pane; int q = See(cam.Item2, d, out back, out at, out gap, out pane); if (ins && !pane && back < 0 && q >= 0) { int n0; saw.TryGetValue(who[q], out n0); saw[who[q]] = n0 + 1; }
                if (back < 0) { if (ins && q < 0 && !pane) { double k = 9; foreach (double t in new[] { (0.95 - cam.Item2.x) / d.x, (-0.95 - cam.Item2.x) / d.x, (0.22 - cam.Item2.y) / d.y, (1.36 - cam.Item2.y) / d.y, (0.72 - cam.Item2.z) / d.z, (-2.0 - cam.Item2.z) / d.z }) if (t > 0 && t < k) k = t; V3 e = cam.Item2 + d * k; string key = $"x {Round(e.x * 10) / 10:0.0} y {Round(e.y * 10) / 10:0.0} z {Round(e.z * 10) / 10:0.0}"; int n; hol.TryGetValue(key, out n); hol[key] = n + 1; } continue; }
                if (gap < 0.02) continue; string nm = (ins ? "IN  " : "OUT ") + who[back] + (at.x > 0.02 ? " R" : at.x < -0.02 ? " L" : " M"); Spot s; if (!mine.TryGetValue(nm, out s)) mine[nm] = s = new Spot { From = cam.Item1 }; if (q < 0) s.Out++; else s.In++; s.Lo = new V3(Min(s.Lo.x, at.x), Min(s.Lo.y, at.y), Min(s.Lo.z, at.z)); s.Hi = new V3(Max(s.Hi.x, at.x), Max(s.Hi.y, at.y), Max(s.Hi.z, at.z)); string bh = q < 0 ? "nothing" : who[q]; int c; s.Behind.TryGetValue(bh, out c); s.Behind[bh] = c + 1;
            }
            lock (gate) { foreach (var p in mine) { Spot s; if (!all[0].TryGetValue(p.Key, out s)) { all[0][p.Key] = p.Value; continue; } if (p.Value.Out + p.Value.In > s.Out + s.In) s.From = p.Value.From; s.Out += p.Value.Out; s.In += p.Value.In; s.Lo = new V3(Min(s.Lo.x, p.Value.Lo.x), Min(s.Lo.y, p.Value.Lo.y), Min(s.Lo.z, p.Value.Lo.z)); s.Hi = new V3(Max(s.Hi.x, p.Value.Hi.x), Max(s.Hi.y, p.Value.Hi.y), Max(s.Hi.z, p.Value.Hi.z)); foreach (var b in p.Value.Behind) { int c; s.Behind.TryGetValue(b.Key, out c); s.Behind[b.Key] = c + b.Value; } } foreach (var p in hol) { int c; holes.TryGetValue(p.Key, out c); holes[p.Key] = c + p.Value; } foreach (var p in saw) { int c; insideSees.TryGetValue(p.Key, out c); insideSees[p.Key] = c + p.Value; } }
        });
        Console.WriteLine($"{cams.Count} cameras, {who.Length} triangles, {(open ? "open" : "closed")}"); foreach (var p in all[0].OrderByDescending(p => p.Value.Out * 4 + p.Value.In).Take(60)) { Spot s = p.Value; if (s.Out + s.In < 12) break; Console.WriteLine($"{p.Key,-34} to nothing {s.Out,6}  to something {s.In,6}  x {s.Lo.x:0.00}..{s.Hi.x:0.00} y {s.Lo.y:0.00}..{s.Hi.y:0.00} z {s.Lo.z:0.00}..{s.Hi.z:0.00}  best from [{s.From}] behind: {string.Join(", ", s.Behind.OrderByDescending(b => b.Value).Take(4).Select(b => b.Key + " " + b.Value))}"); }
        Console.WriteLine("-- holes in the cabin (no sheet at all, no glass)"); foreach (var p in holes.OrderByDescending(p => p.Value).Take(30)) if (p.Value >= 6) Console.WriteLine($"  {p.Key}: {p.Value}");
        Console.WriteLine("-- what is seen from the seats: " + string.Join(", ", insideSees.OrderByDescending(p => p.Value).Select(p => p.Key + " " + p.Value)));
    }

    /// <summary>A picture with what the game would show: red = one looks through to the outside, yellow = through a sheet to something else.</summary>
    public static void Shot(string file, string view)
    {
        double[] v = Array.ConvertAll(view.Split(','), q => double.Parse(q, System.Globalization.CultureInfo.InvariantCulture)); const int w = 960, h = 640; V3 eye = new V3(v[0], v[1], v[2]), f = (new V3(v[3], v[4], v[5]) - eye).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 0.5 * h / Tan(v[6] * PI / 360); var o = new byte[w * h * 3]; V3 L = new V3(0.4, 0.75, 0.5).Unit;
        Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { V3 d = (f * foc + r * (x + 0.5 - w * 0.5) - up * (y + 0.5 - h * 0.5)).Unit; int back; V3 at; double gap; bool pane; int q = See(eye, d, out back, out at, out gap, out pane); double c = q < 0 ? (d.y < 0 ? 0.75 : 0.60) : 0.18 + 0.5 * Max(0, V3.Dot(G[q], L)) + 0.12 * Abs(V3.Dot(G[q], d)); double R = c, Gg = c, Bb = q < 0 ? c * 1.15 : c; if (back >= 0 && gap > 0.02) { if (q < 0) { R = 1; Gg *= 0.25; Bb *= 0.25; } else { R = 0.95; Gg = 0.85 * (0.5 + c * 0.5); Bb *= 0.2; } } int i = (y * w + x) * 3; o[i] = (byte)(Min(1, R) * 255); o[i + 1] = (byte)(Min(1, Gg) * 255); o[i + 2] = (byte)(Min(1, Bb) * 255); } }); Tracer.Png(file, w, h, o);
    }
}