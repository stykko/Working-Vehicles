using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.Math;

/// <summary>The whole car as rays meet it: for the shade that is painted on it, for the sheets one sees from behind, and to look for slits.</summary>
static class Rays
{
    public static Bvh B; public static Sh[] Who; public static int[] Tri; public static V3[] G; public static bool[] Clear; public static string[] Of; static int[] ord;
    public static List<V3> P; public static List<int> T;
    static readonly Func<V3, V3> Still = v => v;

    /// <summary>How a piece stands when it is open (or shut).</summary>
    public static Func<V3, V3> Pose(string n, bool open)
    {
        return open ? Car.Now.Open(n) ?? Still : Still;
    }
    public static IEnumerable<(Pc, Func<V3, V3>)> Placed(Dictionary<string, Pc> all, bool open)
    {
        foreach (var p in all) { V3[] at = null; if (Car.Now.At != null) { if (p.Key.StartsWith("track") && p.Key != "track0") continue; Car.Now.At.TryGetValue(p.Key, out at); if (at != null) foreach (V3 c in at) { if (c.x < 0 && p.Key == "wheel") yield return (p.Value, v => new V3(c.x - v.x, c.y + v.y, c.z - v.z)); else yield return (p.Value, v => c + v); } if (at != null) continue; } if (p.Key != "wheel") { yield return (p.Value, Pose(p.Key, open)); continue; } foreach (double z in new[] { Car.Now.AxF, Car.Now.AxR }) { double x = z > 0 ? Car.Now.XF : Car.Now.XR, y = Car.Now.HubY; yield return (p.Value, v => new V3(v.x + x, v.y + y, v.z + z)); yield return (p.Value, v => new V3(-v.x - x, v.y + y, z - v.z)); } }
    }
    public static void Scene(Dictionary<string, Pc> all, bool open)
    {
        P = new List<V3>(); T = new List<int>(); var w = new List<Sh>(); var k = new List<int>(); var cl = new List<bool>(); var of = new List<string>(); foreach (var q in Placed(all, open)) foreach (Sh s in q.Item1.S) { int b = P.Count; foreach (V3 v in s.P) P.Add(q.Item2(v)); foreach (int i in s.T) T.Add(b + i); for (int t = 0; t < s.Count; t++) { w.Add(s); k.Add(t); cl.Add(q.Item1.Glass); of.Add(q.Item1.Name); } }
        Who = w.ToArray(); Tri = k.ToArray(); Clear = cl.ToArray(); Of = of.ToArray(); B = new Bvh(P, T, t => Clear[t]); ord = B.Order; G = new V3[Who.Length]; for (int t = 0; t < G.Length; t++) G[t] = V3.Cross(P[T[t * 3 + 1]] - P[T[t * 3]], P[T[t * 3 + 2]] - P[T[t * 3]]).Unit;
    }

    /// <summary>What the game shows along a ray: the first outer side (or the second side of a sheet that has one). back = the first sheet seen from behind before it.</summary>
    public static int See(V3 o, V3 d, out double far, out int back, out bool pane, bool second = true)
    {
        back = -1; pane = false; far = 0; for (int k = 0; k < 40; k++)
        {
            float t = 60; if (d.y < -1e-6) t = (float)Min(60, o.y / -d.y); int tri; float u, v; if (t <= 0 || !B.Hit(o, d, ref t, out tri, out u, out v, false)) { far += t; return -1; }
            int q = ord[tri]; far += t; if (Clear[q]) pane = true; else if (V3.Dot(G[q], d) < 0 || second && Who[q].Back.Contains(Tri[q])) return q; else if (back < 0) back = q; o = o + d * (t + 1e-4); far += 1e-4;
        }
        return -1;
    }

/// <summary>The same as See, sure of itself: two rays right beside it must tell the same (a single one can slip between two triangles that touch).</summary>
    static V3 Mid(int t) { return (P[T[t * 3]] + P[T[t * 3 + 1]] + P[T[t * 3 + 2]]) * (1 / 3.0); }
    static bool Sure(V3 o, V3 d, Func<int, int, bool, bool> same) { V3 a = V3.Cross(d, Abs(d.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Unit, b = V3.Cross(d, a); foreach (V3 w in new[] { a * 3e-4 + b * 1e-4, a * -2e-4 + b * 2.7e-4 }) { double far; int back; bool pane; int q = See(o, (d + w).Unit, out far, out back, out pane, false); if (!same(q, back, pane)) return false; } return true; }

    public struct Cam { public string Name; public V3 Eye, At; public double Fov; public bool In; }
    public static List<Cam> Cams(bool open, int step)
    {
        var c = new List<Cam>(); for (int a = 0; a < 360; a += step) { double r = a * PI / 180, sx = Sin(r), cz = Cos(r), k = 1 / Max(Abs(sx) / Car.Now.HalfW, Abs(cz) / Car.Now.HalfL); V3 rim = new V3(sx * k, 0.62, cz * k + Car.Now.MidZ), n = new V3(sx, 0, cz * 0.7).Unit; foreach (double y in new[] { 0.35, 0.75, 1.15, 1.5, 1.9 }) { c.Add(new Cam { Name = $"far {a} {y}", Eye = rim + n * 3 + new V3(0, y - 0.62, 0), At = new V3(0, 0.6, rim.z * 0.5), Fov = 60 }); c.Add(new Cam { Name = $"near {a} {y}", Eye = rim + n * 0.9 + new V3(0, y - 0.62, 0), At = rim, Fov = 95 }); } }
        if (open) foreach (double x in new[] { -0.8, -0.3, 0.3, 0.8 }) { c.Add(new Cam { Name = "bay " + x, Eye = new V3(x, 1.5, 3.0), At = new V3(0, 0.6, 1.6), Fov = 80 }); c.Add(new Cam { Name = "bay side " + x, Eye = new V3(Sign(x) * 1.5, 1.5, 1.6 + x), At = new V3(0, 0.6, 1.5), Fov = 80 }); c.Add(new Cam { Name = "trunk " + x, Eye = new V3(x, 1.4, -3.5), At = new V3(0, 0.6, -2.3), Fov = 80 }); if (Car.Now.Doors) c.Add(new Cam { Name = "door " + x, Eye = new V3(Sign(x) * 1.7, 1.45, x * 0.5 - 0.3), At = new V3(0, 0.7, -0.1), Fov = 80 }); }
        foreach (V3 e in Car.Now.Eyes) foreach (V3 d in new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0.001), new V3(0, -1, 0.001), new V3(0, 0, 1), new V3(0, 0, -1) }) c.Add(new Cam { Name = $"in {e.x} {e.z}", Eye = e, At = e + d, Fov = 92, In = true }); return c;
    }
    static void Sweep(List<Cam> cams, int w, int h, Action<Cam, int, int, V3, object> pixel, Func<object> bag, Action<object> done) { Parallel.ForEach(cams, cam => { object o = bag(); int H = cam.In ? w : h; V3 f = (cam.At - cam.Eye).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 0.5 * H / Tan(cam.Fov * PI / 360); for (int y = 0; y < H; y++) for (int x = 0; x < w; x++) pixel(cam, x, y, (f * foc + r * (x + 0.5 - w * 0.5) - up * (y + 0.5 - H * 0.5)).Unit, o); lock (done) done(o); }); }

    /// <summary>Marks the triangles that somebody can see from behind; they get a second, dark side.</summary>
    public static void Backs(Dictionary<string, Pc> all, bool tell)
    {
        var from = new Dictionary<string, string>(); foreach (var p in all.Values) foreach (Sh s in p.S) s.Back.Clear(); foreach (bool open in new[] { false, true })
        {
            Scene(all, open); var hit = new int[Who.Length]; Sweep(Cams(open, 8), 330, 220, (c, x, y, d, o) => { int back; double far; bool pane; int q = See(c.Eye, d, out far, out back, out pane, false); if (back < 0 || hit[back] > 3) return; double gap = 99, run = 0; { float t = 60; int tri; float u, v; V3 a = c.Eye; for (int k = 0; k < 40; k++) { t = 60; if (!B.Hit(a, d, ref t, out tri, out u, out v, false)) break; run += t; if (ord[tri] == back) break; a = a + d * (t + 1e-4); run += 1e-4; } if (q >= 0) gap = far - run; } if (gap > 0.012 && Sure(c.Eye, d, (q2, b2, p2) => b2 >= 0 && Who[b2] == Who[back]) && System.Threading.Interlocked.Increment(ref hit[back]) == 1 && tell) lock (from) { string k = Of[back] + ":" + Who[back].Name; if (!from.ContainsKey(k)) from[k] = $"[{c.Name}{(open ? " open" : "")}] then {(q < 0 ? "outside" : Of[q] + ":" + Who[q].Name)} {gap:0.00} m on, at {(c.Eye + d * run).x:0.000} {(c.Eye + d * run).y:0.000} {(c.Eye + d * run).z:0.000} looks {G[back].x:0.0} {G[back].y:0.0} {G[back].z:0.0}"; } }, () => null, o => { });
            for (int t = 0; t < hit.Length; t++) if (hit[t] > 0) Who[t].Back.Add(Tri[t]);
        }
        int n = 0; var l = new Dictionary<string, int[]>(); foreach (var p in all) foreach (Sh s in p.Value.S) { n += s.Back.Count * (p.Key == "wheel" ? 4 : 1); int[] c; if (!l.TryGetValue(p.Key + ":" + s.Name, out c)) l[p.Key + ":" + s.Name] = c = new int[2]; c[0] += s.Back.Count; c[1] += s.Count; } Console.WriteLine($"{n} triangles need a second side"); if (tell) Console.WriteLine(string.Join("\n", l.Where(p => p.Value[0] > 0).OrderByDescending(p => p.Value[0]).Take(45).Select(p => $"  {p.Key} {p.Value[0]}/{p.Value[1]} {(from.ContainsKey(p.Key) ? from[p.Key] : "")}")));
    }

/// <summary>Places where one sheet comes out through another: from points on the bodywork up to 5 cm outward.</summary>
    public static void Poke(Dictionary<string, Pc> all)
    {
        Scene(all, false); var seen = new Dictionary<string, List<V3>>(); for (int t = 0; t < Who.Length; t++)
        {
            Sh s = Who[t]; if (s.Look != "paint" && s.Look != "roof" && s.Look != "bumper" && s.Look != "trunkface" && s.Look != "cloth" && s.Look != "vinyl" && s.Look != "card" && s.Look != "seat" && s.Look != "dash") continue; V3 a = P[T[t * 3]], b = P[T[t * 3 + 1]], c = P[T[t * 3 + 2]]; int n = (int)Ceiling(Max((b - a).Len, Max((c - b).Len, (a - c).Len)) / 0.03);
            for (int i = 1; i < n; i++) for (int j = 1; i + j < n; j++) { V3 q = a + (b - a) * (i / (double)n) + (c - a) * (j / (double)n); float f = 0.05f; int tri; float u, v; if (!B.Hit(q + G[t] * 0.002, G[t], ref f, out tri, out u, out v, true)) continue; int z = ord[tri]; if (Who[z] == s || V3.Dot(G[z], G[t]) < 0.3) continue; string k = Of[t] + ":" + s.Name + " <- " + Of[z] + ":" + Who[z].Name; List<V3> l; if (!seen.TryGetValue(k, out l)) seen[k] = l = new List<V3>(); l.Add(q); }
        }
        Console.WriteLine("-- sheets that come out through others"); foreach (var k in seen.OrderByDescending(k => k.Value.Count).Take(30)) { V3 lo = k.Value[0], hi = lo; foreach (V3 q in k.Value) { lo = new V3(Min(lo.x, q.x), Min(lo.y, q.y), Min(lo.z, q.z)); hi = new V3(Max(hi.x, q.x), Max(hi.y, q.y), Max(hi.z, q.z)); } Console.WriteLine($"  {k.Value.Count,4} {k.Key}  x {lo.x:0.00}..{hi.x:0.00} y {lo.y:0.00}..{hi.y:0.00} z {lo.z:0.00}..{hi.z:0.00}"); }
    }

    /// <summary>What one sees through the open hood that does not belong there: from all around the engine, as the view that inspects it goes.</summary>
    public static void Bay(Dictionary<string, Pc> all, double y0, double z0, double z1, double x0, double lip0 = 0.03)
    {
        Scene(all, true); var found = new Dictionary<string, (int, V3, V3, string)>(); var cell = new Dictionary<string, (int, V3, V3, string)>(); var cams = new List<Cam>(); for (int a = 0; a < 360; a += 12) foreach (double p in new[] { 12.0, 24, 36, 48, 62, 78 }) foreach (double r in new[] { 0.6, 1.0, 1.5, 1.9 }) { double e = p * PI / 180, b = a * PI / 180; V3 at = new V3(0, y0 - 0.12, (z0 + z1) / 2); cams.Add(new Cam { Name = $"{a} {p} {r}", Eye = at + new V3(Sin(b) * Cos(e), Sin(e), Cos(b) * Cos(e)) * r, At = at, Fov = 68 }); }
        Sweep(cams, 420, 260, (c, x, y, d, o) => { if (d.y > -0.05 || c.Eye.y < y0) return; V3 g = c.Eye + d * ((y0 - c.Eye.y) / d.y); if (Abs(g.x) > x0 || g.z < z0 || g.z > z1) return; { float t = (float)(g - c.Eye).Len; int tri; float u, w; if (B.Hit(c.Eye, d, ref t, out tri, out u, out w, true)) return; } double far; int back; bool pane; int q = See(c.Eye, d, out far, out back, out pane); string n = q < 0 ? "outside" : Of[q] + ":" + Who[q].Name; V3 hit = c.Eye + d * far; if (hit.y > y0 + 0.02 || q >= 0 && back < 0 && Who[q].Look == "bay") return; { double ze = d.z > 0 ? z1 : z0; bool lip = z1 > 0 ? d.z > 0 : d.z < 0; if (q < 0 && lip && g.y + d.y * (ze - g.z) / d.z > y0 - lip0) return; }   // out over the front (or rear) edge: fine if (q >= 0 && back < 0 && hit.y > y0 - 0.10) return;
            if (back >= 0) n += " past the back of " + Of[back] + ":" + Who[back].Name; if (!Sure(c.Eye, d, (q2, b2, p2) => q2 < 0 ? q < 0 : q >= 0 && Who[q2] == Who[q])) return; lock (found) { if (q < 0) { string k = $"{Round(Abs(g.x) / 0.03) * 0.03:0.00} {Round(g.z / 0.03) * 0.03:0.00}"; (int, V3, V3, string) h; if (!cell.TryGetValue(k, out h)) h = (0, d, g, c.Name); cell[k] = (h.Item1 + 1, h.Item2, h.Item3, h.Item4); } (int, V3, V3, string) v; if (!found.TryGetValue(n, out v)) v = (0, g, g, c.Name); found[n] = (v.Item1 + 1, new V3(Min(v.Item2.x, g.x), Min(v.Item2.y, hit.y), Min(v.Item2.z, g.z)), new V3(Max(v.Item3.x, g.x), Max(v.Item3.y, hit.y), Max(v.Item3.z, g.z)), v.Item4); } }, () => null, o => { });
        Console.WriteLine($"-- through the open hood, {cams.Count} views"); foreach (var p in cell.OrderByDescending(p => p.Value.Item1).Take(14)) { var q = p.Value; Console.WriteLine($"     to the ground at x z {p.Key}: {q.Item1} rays, one at {q.Item3.x:0.000} {q.Item3.y:0.000} {q.Item3.z:0.000} going {q.Item2.x:0.00} {q.Item2.y:0.00} {q.Item2.z:0.00} [{q.Item4}]"); } foreach (var p in found.OrderByDescending(p => p.Value.Item1).Take(24)) { var q = p.Value; Console.WriteLine($"  {q.Item1,6}  {p.Key}   opening x {q.Item2.x:0.000}..{q.Item3.x:0.000} z {q.Item2.z:0.000}..{q.Item3.z:0.000}, seen at y {q.Item2.y:0.00}..{q.Item3.y:0.00} [{q.Item4}]"); }
    }

    /// <summary>Slits: a ray that goes much deeper than its neighbours on two opposite sides, which lie close to each other.</summary>
    public static void Slits(Dictionary<string, Pc> all)
    {
        foreach (bool open in new[] { false, true })
        {
            Scene(all, open); var cams = Cams(open, 9); if (!open) foreach (double x in new[] { -0.45, 0.0, 0.45 }) foreach (double y in new[] { 0.62, 0.95, 1.14 }) foreach (double z in Car.Now.Seats) foreach (V3 d in new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0.001), new V3(0, -1, 0.001), new V3(0, 0, 1), new V3(0, 0, -1) }) cams.Add(new Cam { Name = "in", Eye = new V3(x, y, z), At = new V3(x, y, z) + d, Fov = 92, In = true });
            var found = new Dictionary<string, (int, V3, V3, string)>(); const int w = 420, h = 280; Parallel.ForEach(cams, cam =>
            {
                int H = cam.In ? w : h; V3 f = (cam.At - cam.Eye).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 0.5 * H / Tan(cam.Fov * PI / 360); var dist = new double[w * H]; var who = new int[w * H]; Func<int, int, V3> dir = (x, y) => (f * foc + r * (x + 0.5 - w * 0.5) - up * (y + 0.5 - H * 0.5)).Unit;
                for (int y = 0; y < H; y++) for (int x = 0; x < w; x++) { double far; int back; bool pane; who[y * w + x] = See(cam.Eye, dir(x, y), out far, out back, out pane); dist[y * w + x] = pane && who[y * w + x] < 0 ? -1 : far; }
                for (int y = 2; y < H - 2; y++) for (int x = 2; x < w - 2; x++)
                {
                    double d = dist[y * w + x]; if (d < 0) continue; for (int k = 0; k < 2; k++) { int s = k == 0 ? 1 : w, i = y * w + x; for (int m = 1; m <= 2; m++) { double a = dist[i - s * m], b = dist[i + s * m]; if (a < 0 || b < 0 || who[i - s * m] < 0 || who[i + s * m] < 0) continue; double near = Max(a, b); if (Abs(a - b) > 0.02 + 0.02 * near || d < near + 0.05) continue; if (V3.Dot(G[who[i - s * m]], G[who[i + s * m]]) < 0.2) continue;
                        string an = Of[who[i - s * m]] + ":" + Who[who[i - s * m]].Name, bn = Of[who[i + s * m]] + ":" + Who[who[i + s * m]].Name, key = (string.CompareOrdinal(an, bn) < 0 ? an + " | " + bn : bn + " | " + an) + " > " + (who[i] < 0 ? "outside" : Of[who[i]] + ":" + Who[who[i]].Name); V3 at = cam.Eye + dir(x, y) * near; int deep = who[i]; if (!Sure(cam.Eye, dir(x, y), (q2, b2, p2) => q2 < 0 ? deep < 0 : deep >= 0 && Who[q2] == Who[deep])) { k = 2; break; } lock (found) { (int, V3, V3, string) q; if (!found.TryGetValue(key, out q)) q = (0, at, at, cam.Name); found[key] = (q.Item1 + 1, new V3(Min(q.Item2.x, at.x), Min(q.Item2.y, at.y), Min(q.Item2.z, at.z)), new V3(Max(q.Item3.x, at.x), Max(q.Item3.y, at.y), Max(q.Item3.z, at.z)), q.Item4); } k = 2; break; } }
                }
            });
            Console.WriteLine($"-- slits, {(open ? "open" : "closed")}: {found.Values.Sum(q => q.Item1)} rays"); foreach (var p in found.OrderByDescending(p => p.Value.Item1).Take(Environment.GetEnvironmentVariable("LORE_MANY") == "1" ? 60 : 24)) { var q = p.Value; if (q.Item1 < 4) break; Console.WriteLine($"  {q.Item1,5}  {p.Key}   x {q.Item2.x:0.00}..{q.Item3.x:0.00} y {q.Item2.y:0.00}..{q.Item3.y:0.00} z {q.Item2.z:0.00}..{q.Item3.z:0.00} [{q.Item4}]"); }
        }
    }

    /// <summary>How much sky a place sees, from 0 to 1.</summary>
    public static double Ao(V3 q, V3 n, double far, int rays, uint seed, double off = 0.006)
    {
        V3 a = Abs(n.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0), u = V3.Cross(n, a).Unit, v = V3.Cross(n, u), o = q + n * off; double sum = 0, r0 = (seed * 2654435761u % 1000) / 1000.0;
        for (int i = 0; i < rays; i++) { double e = (i + 0.5) / rays, ph = 2 * PI * (i * 0.61803398875 + r0), r = Sqrt(e), z = Sqrt(1 - e); V3 d = (u * (r * Cos(ph)) + v * (r * Sin(ph)) + n * z).Unit; float t = (float)far; int tri; float hu, hv; double hit = far; if (B.Hit(o, d, ref t, out tri, out hu, out hv, true)) { t = (float)far; double run = 0; V3 p = o; for (int k = 0; k < 6; k++) { t = (float)(far - run); if (t <= 0 || !B.Hit(p, d, ref t, out tri, out hu, out hv, false)) break; if (!Clear[ord[tri]]) { hit = run + t; break; } p = p + d * (t + 1e-4); run += t + 1e-4; } } if (d.y < -0.01) hit = Min(hit, (o.y + 0.002) / -d.y); double g = Max(0, hit / far); sum += g >= 1 ? 1 : g * g * (3 - 2 * g) * 0.9; } return sum / rays;
    }

    // ------------------------------------------------------------------ pictures: plain colour, sun and sky, as the game shows it
    static byte Bt(double v) { return (byte)Max(0, Min(255, v * 255 + 0.5)); }
    static byte Tone(double v) { v *= 1.15; v = v / (1 + v * 0.22); return Bt(Pow(Max(0, Min(1, v)), 1 / 2.2)); }
    public static readonly Dictionary<string, V3> clay = new Dictionary<string, V3> { { "paint", new V3(0.30, 0.33, 0.38) }, { "roof", new V3(0.26, 0.29, 0.34) }, { "bumper", new V3(0.62, 0.62, 0.62) }, { "grey", new V3(0.62, 0.62, 0.62) }, { "lamp", new V3(0.85, 0.85, 0.75) }, { "cornerlamp", new V3(0.80, 0.55, 0.2) }, { "tail", new V3(0.7, 0.12, 0.1) }, { "plate", new V3(0.8, 0.8, 0.7) }, { "seat", new V3(0.5, 0.18, 0.17) }, { "vinyl", new V3(0.42, 0.15, 0.14) }, { "card", new V3(0.45, 0.16, 0.15) }, { "dash", new V3(0.40, 0.16, 0.15) }, { "carpet", new V3(0.22, 0.1, 0.1) }, { "cloth", new V3(0.36, 0.17, 0.16) }, { "jamb", new V3(0.2, 0.22, 0.25) }, { "bay", new V3(0.2, 0.2, 0.21) }, { "under", new V3(0.13, 0.13, 0.13) }, { "dark", new V3(0.12, 0.12, 0.13) }, { "void", new V3(0.02, 0.02, 0.02) }, { "trim", new V3(0.5, 0.5, 0.5) }, { "wheel", new V3(0.4, 0.4, 0.42) }, { "tread", new V3(0.14, 0.14, 0.14) }, { "rubber", new V3(0.14, 0.14, 0.14) }, { "snow", new V3(0.85, 0.9, 0.97) }, { "grille", new V3(0.25, 0.25, 0.27) }, { "trunkface", new V3(0.27, 0.30, 0.35) }, { "hoodin", new V3(0.22, 0.23, 0.25) }, { "bowl", new V3(0.15, 0.15, 0.16) }, { "wheelin", new V3(0.2, 0.2, 0.2) }, { "cap", new V3(0.4, 0.4, 0.4) }, { "hub", new V3(0.5, 0.5, 0.5) }, { "wheelrim", new V3(0.55, 0.55, 0.52) }, { "glassy", new V3(0.5, 0.6, 0.7) }, { "glass", new V3(0.6, 0.7, 0.8) } };
    public sealed class Tex { public int W, H; public byte[] Px; public V3 At(double u, double v) { double x = u * W - 0.5, y = (1 - v) * H - 0.5; int x0 = (int)Floor(x), y0 = (int)Floor(y); double fx = x - x0, fy = y - y0; V3 c = new V3(0, 0, 0); for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int X = Max(0, Min(W - 1, x0 + i)), Y = Max(0, Min(H - 1, y0 + j)), k = (Y * W + X) * 3; c = c + new V3(Pow(Px[k] / 255.0, 2.2), Pow(Px[k + 1] / 255.0, 2.2), Pow(Px[k + 2] / 255.0, 2.2)) * ((i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy)); } return c; } }
    public static Tex Atlas; public static byte[] GlassPx; public const int GlassN = 512;
    /// <summary>mode: clay (plain colours and the edges of the triangles), paint, gray.</summary>
    public static void Shoot(string file, Dictionary<string, Pc> all, Dictionary<string, Mesh3> loose, string mode, bool open, V3 eye, V3 look, double fov, int w, int h, int ss)
    {
        var P = new List<V3>(); var N = new List<V3>(); var U = new List<V2>(); var T = new List<int>(); var kind = new List<byte>(); var col = new List<V3>(); var id = new List<(Sh, int)>();
        foreach (var q in Placed(all, open)) { V3 o0 = q.Item2(new V3(0, 0, 0)); foreach (Sh s in q.Item1.S) for (int t = 0; t < s.Count; t++) foreach (int side in s.Back.Contains(t) ? new[] { 1, -1 } : new[] { 1 }) { for (int k = 0; k < 3; k++) { int c = side > 0 ? k : 2 - k, i = s.T[t * 3 + c]; T.Add(P.Count); P.Add(q.Item2(s.P[i])); N.Add((q.Item2(s.N[t * 3 + c]) - o0).Unit * side); U.Add(side < 0 ? LowMain.Swatch(s) : q.Item1.Glass ? LowMain.Pane(q.Item1, s.P[i]) : LowMain.Uv(s, s.Q[i])); } kind.Add((byte)(q.Item1.Glass ? 1 : side < 0 ? 2 : 0)); V3 cc; if (!clay.TryGetValue(s.Look, out cc)) cc = new V3(0.5, 0.2, 0.5); col.Add(side < 0 ? cc * 0.25 : cc); id.Add((s, t)); } }
        if (loose != null) foreach (var l in loose) { if (!l.Key.StartsWith("snow")) continue; Func<V3, V3> f = Pose(l.Key == "snow_hood" ? "hood" : l.Key == "snow_trunk" ? "trunk" : "body", open); V3 o0 = f(new V3(0, 0, 0)); Mesh3 m = l.Value; int b = P.Count; for (int i = 0; i < m.P.Count; i++) { P.Add(f(m.P[i])); N.Add((f(m.N[i]) - o0).Unit); U.Add(new V2(0, 0)); } foreach (int i in m.T) T.Add(b + i); for (int t = 0; t < m.M.Count; t++) { kind.Add(3); col.Add(clay["snow"]); id.Add((null, t)); } }
        var bv = new Bvh(P, T, t => kind[t] == 1); int[] or = bv.Order; V3 f0 = (look - eye).Unit, r = V3.Cross(new V3(0, 1, 0), f0).Unit, up0 = V3.Cross(f0, r); double foc = 0.5 * w / Tan(fov * PI / 360), az = Atan2(eye.x - look.x, eye.z - look.z) + 0.8; V3 sun = new V3(Sin(az) * 0.8, 0.55, Cos(az) * 0.8).Unit;
        V3 snow = new V3(0.62, 0.66, 0.74), sc = new V3(1.0, 0.90, 0.76) * 1.75, up = new V3(0.60, 0.70, 0.86) * 1.05, sideL = new V3(0.55, 0.60, 0.68) * 0.92, dn = new V3(0.60, 0.62, 0.66) * 0.80; Func<V3, V3, double, V3> mix = (a, b, t) => a + (b - a) * t; Func<V3, V3> sky = d => mix(new V3(0.70, 0.76, 0.84), new V3(0.34, 0.48, 0.68), Pow(Max(0, d.y), 0.6)); var o = new byte[w * h * 3];
        Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { V3 sum = new V3(0, 0, 0); for (int s = 0; s < ss; s++) { V3 d = (f0 * foc + r * (x + (s % 2 + 0.5) / 2 - w * 0.5) - up0 * (y + (s / 2 + 0.5) / Max(1.0, ss / 2.0) - h * 0.5)).Unit, org = eye, c = new V3(0, 0, 0), thr = new V3(1, 1, 1); for (int b = 0; b < 12; b++) {
            float t = 1e9f; int tri; float hu, hv; bool hit = bv.Hit(org, d, ref t, out tri, out hu, out hv, false, true); double tg = d.y < -1e-6 ? -org.y / d.y : 1e9; if (!hit || tg < t) { V3 q; if (tg < 400) { V3 g = org + d * tg; float ts = 1e9f; int z; float a1, a2; bool dark = bv.Hit(g + new V3(0, 0.002, 0), sun, ref ts, out z, out a1, out a2, true); double dx = Max(0, Abs(g.x) - Car.Now.HalfW), dz = Max(0, Abs(g.z - Car.Now.MidZ) - Car.Now.HalfL), near = 0.45 + 0.55 * Max(0, Min(1, Sqrt(dx * dx + dz * dz) / 0.8)); V3 l = up * near + (dark ? new V3(0, 0, 0) : sc * sun.y); q = mix(new V3(snow.x * l.x, snow.y * l.y, snow.z * l.z) * (0.55 * (0.90 + 0.18 * Nz.F(g.x * 1.5, 1, g.z * 1.5, 4))), sky(new V3(0, 0, 1)), Max(0, Min(1, (tg - 15) / 185))); } else q = sky(d); c = c + new V3(q.x * thr.x, q.y * thr.y, q.z * thr.z); break; }
            tri = or[tri]; int A = T[tri * 3], Bb = T[tri * 3 + 1], C = T[tri * 3 + 2]; V3 pos = org + d * t, fn = V3.Cross(P[Bb] - P[A], P[C] - P[A]).Unit; double w0 = 1 - hu - hv; double uu = U[A].x * w0 + U[Bb].x * hu + U[C].x * hv, vv = U[A].y * w0 + U[Bb].y * hu + U[C].y * hv;
            if (kind[tri] == 1) { V3 gc = new V3(0.6, 0.66, 0.72); double al = 0.10; if (mode == "paint" && GlassPx != null) { int gx = Max(0, Min(GlassN - 1, (int)(uu * GlassN))), gy = Max(0, Min(GlassN - 1, (int)((1 - vv) * GlassN))), k = (gy * GlassN + gx) * 4; gc = new V3(Pow(GlassPx[k] / 255.0, 2.2), Pow(GlassPx[k + 1] / 255.0, 2.2), Pow(GlassPx[k + 2] / 255.0, 2.2)); al = GlassPx[k + 3] / 255.0; } V3 li0 = sideL + sc * 0.25; c = c + new V3(gc.x * li0.x * thr.x, gc.y * li0.y * thr.y, gc.z * li0.z * thr.z) * al; thr = thr * (1 - al); org = pos + d * 0.0008; continue; }
            if (mode == "holes" && kind[tri] != 3 && (kind[tri] == 2 || V3.Dot(fn, d) > 0)) { c = c + new V3(1.5 * thr.x, 0, 1.5 * thr.z); break; }      // what shows its wrong side
            if (V3.Dot(fn, d) > 0) { org = pos + d * 0.0008; continue; }
            V3 nn = (N[A] * w0 + N[Bb] * hu + N[C] * hv).Unit, alb = kind[tri] == 3 ? col[tri] : mode == "paint" ? Atlas.At(uu, vv) : mode == "gray" ? new V3(0.42, 0.42, 0.42) : col[tri]; if (mode != "paint" && kind[tri] != 3) alb = new V3(Pow(alb.x, 1.6), Pow(alb.y, 1.6), Pow(alb.z, 1.6));
            if (mode == "clay" && kind[tri] != 3) { V3 pa = P[A], pb = P[Bb], pc = P[C]; double ar = V3.Cross(pb - pa, pc - pa).Len, e = Min(w0 * ar / (pc - pb).Len, Min(hu * ar / (pa - pc).Len, hv * ar / (pb - pa).Len)), px = (pos - eye).Len / foc; if (e < px * 0.7) alb = alb * 0.35 + new V3(0.02, 0.02, 0.02); }
            double nl = V3.Dot(nn, sun); bool sh = true; if (nl > 0) { float ts = 1e9f; int q; float a1, a2; sh = bv.Hit(pos + fn * 0.006, sun, ref ts, out q, out a1, out a2, true); } V3 am = nn.y > 0 ? mix(sideL, up, nn.y) : mix(sideL, dn, -nn.y), li = am + (sh ? new V3(0, 0, 0) : sc * nl); c = c + new V3(alb.x * li.x * thr.x, alb.y * li.y * thr.y, alb.z * li.z * thr.z); break; } sum = sum + c; } sum = sum * (1.0 / ss); int kk = (y * w + x) * 3; o[kk] = Tone(sum.x); o[kk + 1] = Tone(sum.y); o[kk + 2] = Tone(sum.z); } });
        Tracer.Png(file, w, h, o);
    }
    /// <summary>What lies along the rays of some pixels (for pictures of 840 x 560).</summary>
    public static void What(string s)
    {
        double[] v = Array.ConvertAll(s.Split(','), q => double.Parse(q, System.Globalization.CultureInfo.InvariantCulture)); for (int k = 7; k + 1 < v.Length; k += 2) { V3 e = new V3(v[0], v[1], v[2]), f = (new V3(v[3], v[4], v[5]) - e).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 420 / Tan(v[6] * PI / 360); V3 d = (f * foc + r * (v[k] - 420) - up * (v[k + 1] - 280)).Unit, o = e; string l = v[k] + "," + v[k + 1] + ": "; for (int i = 0; i < 7; i++) { float t = 1e9f; int tri; float a, b; if (!B.Hit(o, d, ref t, out tri, out a, out b, false)) break; V3 q = o + d * t; int z = ord[tri]; l += $"{Of[z]}:{Who[z].Name}{(V3.Dot(G[z], d) > 0 ? " (behind)" : "")} ({q.x:0.000} {q.y:0.000} {q.z:0.000}) > "; o = q + d * 0.0006; } Console.WriteLine(l); }
    }
}
