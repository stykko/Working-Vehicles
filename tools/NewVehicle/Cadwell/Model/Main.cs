using System; using System.Collections.Generic; using System.IO; using static System.Math;
static class Program
{
    static double D(string s) { return double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    static bool Open = Environment.GetEnvironmentVariable("CAD_OPEN") == "1"; public static Mesh3 Whole(bool open = false)
    {
        var a = new Mesh3(); foreach (var p in Cad.Piece) { if (p.Key == "wheel" || (Open && (p.Key == "hood" || p.Key == "trunk"))) continue; a.Join(p.Value); }
        var w = Cad.Piece["wheel"]; var l = w.Other(); foreach (double z in new[] { Cad.AxF, Cad.AxR }) { double x = z > 0 ? 0.826 : 0.824; a.Put(w, p => p + new V3(x, Cad.HubY + 0.008, z), n => n); a.Put(l, p => p + new V3(-x, Cad.HubY + 0.008, z), n => n); } return a;
    }
    // <cams.txt> <folder> <size 0..1> <samples> <mode: look|clay|back> photo names or name:ex,ey,ez,lx,ly,lz,fov ...
    static void Main(string[] a)
    {
        System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; var sw = System.Diagnostics.Stopwatch.StartNew(); Cad.Build(); foreach (var p in Cad.Piece) { int bad = 0; foreach (V3 v in p.Value.P) if (double.IsNaN(v.x + v.y + v.z)) bad++; Console.WriteLine($"{p.Key}: {p.Value.Count} triangles, {p.Value.P.Count} corners{(bad > 0 ? ", BAD " + bad : "")}"); }
        var m = Whole(); if (a[4] != "back") Stage.Flat(m); var tr = new Tracer(m) { Mode = a[4] }; double k = D(a[2]); int W = (int)(1200 * k), H = (int)(800 * k), n = int.Parse(a[3]); Console.WriteLine($"{m.Count} triangles, ready {sw.Elapsed.TotalSeconds:0.0} s");
        for (int i = 5; i < a.Length; i++) { double t0 = sw.Elapsed.TotalSeconds; int c = a[i].IndexOf(':'); Action<V3, V3> lamp = (from, to) => { double az = Atan2(from.x - to.x, from.z - to.z) + 0.75; tr.Sun = new V3(Sin(az) * 0.8, 0.62, Cos(az) * 0.8).Unit; }; string name = c < 0 ? a[i] : a[i].Substring(0, c); byte[] px; if (c < 0) { double[] cam = Photo.Cam(a[0], name); lamp(new V3(cam[0], cam[1], cam[2]), new V3(0, 0.6, 0)); px = tr.Shoot(new V3(cam[0], cam[1], cam[2]), (u, v) => Photo.Ray(cam, u / k, v / k), W, H, n, 0.60); } else { double[] v = Array.ConvertAll(a[i].Substring(c + 1).Split(','), D); lamp(new V3(v[0], v[1], v[2]), new V3(v[3], v[4], v[5])); px = tr.Shoot(new V3(v[0], v[1], v[2]), new V3(v[3], v[4], v[5]), v[6], W, H, n, 0.60); } Tracer.Png(Path.Combine(a[1], "r_" + name + ".png"), W, H, px); Console.WriteLine($"{name}: {sw.Elapsed.TotalSeconds - t0:0.0} s"); }
    }
}
static class Stage { public static void Flat(Mesh3 m) { double q = 40; V3 u = new V3(0, 1, 0); m.Quad(new V3(-q, 0, -q), new V3(-q, 0, q), new V3(q, 0, q), new V3(q, 0, -q), u, u, u, u, Mat.Ground); } }