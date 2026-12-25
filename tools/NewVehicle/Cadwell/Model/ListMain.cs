using System; using System.Collections.Generic; using System.Linq; using static System.Math;
static class Program
{
    static void Main(string[] a)
    {
        Cad.Fine = a[0] == "fine"; Mesh3.Step = double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); Cad.Build(); int all = 0; foreach (var p in Cad.Piece) { all += p.Value.Count * (p.Key == "wheel" ? 4 : 1); Console.WriteLine($"{p.Key}: {p.Value.Count} tris {p.Value.P.Count} corners"); } Console.WriteLine("all " + all);
        var nm = typeof(Mat).GetFields().Where(f => f.IsLiteral).ToDictionary(f => (int)f.GetRawConstantValue(), f => f.Name); var loose = new SortedDictionary<int, int>(); foreach (var p in Cad.Piece.Values) for (int t = 0; t < p.M.Count; t++) if (p.C[t] < 0) { int q; loose.TryGetValue(p.M[t], out q); loose[p.M[t]] = q + 1; } Console.WriteLine("without sheet: " + string.Join(", ", loose.Select(q => nm[q.Key] + " " + q.Value)));
        int i = 0; foreach (var h in Mesh3.Sheets) { int n = 0; foreach (var p in Cad.Piece.Values) n += p.C.Count(q => q == i); Console.WriteLine($"{i++} {h.Name} {nm[h.Mat]} x {h.X0:0.00}..{h.X1:0.00} y {h.Y0:0.00}..{h.Y1:0.00} fine {h.Fine:0.00} tris {n}"); }
    }
}