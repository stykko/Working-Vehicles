using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>Own lettering of the Cadwell: a joined-up script and square capitals, drawn as strokes.</summary>
static class Pen
{
    static readonly Dictionary<char, double[]> script = new Dictionary<char, double[]> {
        { 'a', new[] { .10,.42, .50,.92, .32,1.0, .05,.62, .10,.10, .32,.02, .52,.45, .60,.98, .58,.40, .68,.04, .90,.30 } },
        { 'd', new[] { .10,.42, .48,.92, .30,1.0, .04,.62, .08,.10, .30,.02, .52,.45, .72,2.05, .62,.9, .60,.35, .70,.04, .92,.30 } },
        { 'w', new[] { .18,.75, .26,1.0, .22,.45, .32,.05, .50,.20, .62,.95, .60,.40, .72,.05, .92,.25, 1.0,.98, 1.06,.88, 1.25,.72 } },
        { 'e', new[] { .20,.55, .42,.85, .32,1.0, .14,.80, .12,.30, .32,.02, .60,.30 } },
        { 'l', new[] { .22,.95, .42,1.95, .32,2.2, .20,1.8, .16,.5, .28,.03, .52,.30 } },
        { 'o', new[] { .10,.42, .42,.95, .22,1.0, .04,.55, .14,.05, .38,.10, .50,.60, .40,.98, .50,.86, .76,.80 } },
        { 'n', new[] { .14,.80, .22,1.0, .20,.50, .18,.02, .24,.55, .46,1.0, .56,.80, .54,.30, .64,.03, .95,.34 } },
        { 'C', new[] { 1.00,1.70, .90,2.10, .62,2.20, .22,1.70, .06,.90, .22,.20, .60,.0, 1.02,.30 } },
        { 'G', new[] { 1.05,1.75, .92,2.12, .60,2.2, .20,1.7, .06,1.0, .22,.55, .55,.55, .95,1.15, .88,.3, .55,-.35, .15,-.30, .10,.0, .6,.15, 1.1,.32 } } };
    static readonly Dictionary<char, string> block = new Dictionary<char, string> {
        { 'G', "10,8 8,10 2,10 0,8 0,2 2,0 8,0 10,2 10,5 6,5" }, { 'O', "2,0 8,0 10,2 10,8 8,10 2,10 0,8 0,2 2,0" }, { 'L', "0,10 0,0 9,0" }, { 'D', "0,0 7,0 10,3 10,7 7,10 0,10 0,0" }, { 'E', "9,10 0,10 0,0 9,0|0,5 7,5" }, { 'N', "0,0 0,10 10,0 10,10" },
        { 'R', "0,0 0,10 8,10 10,8 10,6 8,5 0,5|6,5 10,0" }, { 'A', "0,0 4,10 6,10 10,0|2,4 8,4" }, { 'T', "0,10 10,10|5,10 5,0" }, { 'B', "0,0 0,10 7,10 9,8 9,6 7,5 0,5|7,5 10,4 10,1 8,0 0,0" }, { 'S', "10,9 8,10 2,10 0,8 0,6 2,5 8,5 10,4 10,2 8,0 2,0 0,1" }, { 'I', "5,0 5,10" }, { 'C', "10,8 8,10 2,10 0,8 0,2 2,0 8,0 10,2" }, { 'W', "0,10 3,0 5,6 7,0 10,10" }, { 'H', "0,0 0,10|10,0 10,10|0,5 10,5" }, { 'P', "0,0 0,10 8,10 10,8 10,6 8,4 0,4" }, { 'M', "0,0 0,10 5,4 10,10 10,0" }, { 'U', "0,10 0,2 2,0 8,0 10,2 10,10" }, { 'F', "9,10 0,10 0,0|0,5 7,5" },
        { '0', "2,0 8,0 10,2 10,8 8,10 2,10 0,8 0,2 2,0" }, { '1', "3,8 6,10 6,0" }, { '2', "0,8 2,10 8,10 10,8 10,6 0,0 10,0" }, { '3', "0,9 2,10 8,10 10,8 8,5 4,5|8,5 10,3 8,0 2,0 0,1" }, { '4', "8,0 8,10 0,3 10,3" }, { '5', "9,10 1,10 0,5 7,6 10,4 10,2 8,0 0,0" }, { '6', "9,10 3,10 0,6 0,2 2,0 8,0 10,2 10,4 8,6 0,5" }, { '7', "0,10 10,10 4,0" }, { '8', "2,5 0,7 2,10 8,10 10,7 8,5 2,5 0,3 2,0 8,0 10,3 8,5" }, { '9', "1,0 7,0 10,4 10,8 8,10 2,10 0,8 0,6 2,4 10,5" }, { '-', "2,5 8,5" }, { '.', "5,0 5,1" }, { 'K', "0,0 0,10|10,10 0,4|3,6 10,0" }, { '/', "1,0 9,10" }, { 'X', "0,0 10,10|0,10 10,0" }, { 'V', "0,10 5,0 10,10" }, { 'Y', "0,10 5,5 10,10|5,5 5,0" }, { 'Z', "0,10 10,10 0,0 10,0" }, { 'J', "8,10 8,2 6,0 2,0 0,2" }, { 'Q', "2,0 8,0 10,2 10,8 8,10 2,10 0,8 0,2 2,0|6,4 10,0" } };

    /// <summary>One line for the whole word; heights: small letters 1, tall ones 2.2.</summary>
    public static List<V2> Word(string w, double slant, int per)
    {
        var k = new List<V2>(); double x = 0; foreach (char c in w) { double[] a = script[c]; for (int i = 0; i < a.Length; i += 2) k.Add(new V2(x + a[i], a[i + 1])); x = k[k.Count - 1].x; } var r = new List<V2>(); int n = k.Count;
        for (int i = 0; i + 1 < n; i++) { V2 a = k[Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Min(n - 1, i + 2)]; for (int j = 0; j < per; j++) { double t = j / (double)per, t2 = t * t, t3 = t2 * t; r.Add((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t2 + (b * 3 - a - c * 3 + d) * t3) * 0.5); } } r.Add(k[n - 1]); for (int i = 0; i < r.Count; i++) r[i] = new V2(r[i].x + r[i].y * slant, r[i].y); return r;
    }
    /// <summary>Capitals of height 1; 'wide' = width of a letter, 'gap' = room between two.</summary>
    public static List<List<V2>> Caps(string w, double wide, double gap)
    {
        var r = new List<List<V2>>(); double x = 0; foreach (char c in w) { string s; if (block.TryGetValue(c, out s)) foreach (string l in s.Split('|')) { var o = new List<V2>(); foreach (string q in l.Split(' ')) { string[] z = q.Split(','); o.Add(new V2(x + int.Parse(z[0]) * 0.1 * wide, int.Parse(z[1]) * 0.1)); } r.Add(o); } x += wide + gap; } return r;
    }
    public static double Far(List<List<V2>> l, V2 p) { double d = 1e9; foreach (var o in l) for (int i = 0; i + 1 < o.Count; i++) { V2 a = o[i], b = o[i + 1]; double ex = b.x - a.x, ey = b.y - a.y, t = ((p.x - a.x) * ex + (p.y - a.y) * ey) / Max(1e-12, ex * ex + ey * ey); t = t < 0 ? 0 : t > 1 ? 1 : t; double dx = p.x - a.x - ex * t, dy = p.y - a.y - ey * t, q = dx * dx + dy * dy; if (q < d) d = q; } return Sqrt(d); }
}

static partial class Cad
{
    /// <summary>A raised stroke of chrome on a surface: 'at' places a flat point, 'up' is the way out of the surface there.</summary>
    static void Stroke(Mesh3 m, List<V2> l, Func<V2, V3> at, Func<V2, V3> up, double wide, double high, int mat)
    {
        int n = l.Count; V3[] L = new V3[n], R = new V3[n], T = new V3[n], nl = new V3[n], nr = new V3[n];
        for (int i = 0; i < n; i++) { V3 c = at(l[i]), u = up(l[i]), d = at(l[Min(n - 1, i + 1)]) - at(l[Max(0, i - 1)]); V3 s = V3.Cross(u, d).Unit; double w = wide * (i == 0 || i == n - 1 ? 0.5 : 1); L[i] = c - s * w - u * 0.0008; R[i] = c + s * w - u * 0.0008; T[i] = c + u * high; nl[i] = (u * 0.75 - s).Unit; nr[i] = (u * 0.75 + s).Unit; }
        for (int i = 0; i + 1 < n; i++) { m.Quad(L[i], L[i + 1], T[i + 1], T[i], nl[i], nl[i + 1], nl[i + 1], nl[i], mat); m.Quad(R[i], R[i + 1], T[i + 1], T[i], nr[i], nr[i + 1], nr[i + 1], nr[i], mat); }
    }
    static Sheet Named(string n) { return Mesh3.Sheets.Find(q => q.Name == n); }

    static void Plates(Mesh3 m)
    {
        // the rear plate folds down: the fuel cap is behind it, as on the real car. It is a piece of its own, with its back
        { var fu = new Mesh3(); fu.Skin("plateR", Mesh3.Round(Mesh3.Pts(-0.1525, 0.394, 0.1525, 0.394, 0.1525, 0.546, -0.1525, 0.546), 3, 0.008), null, null, p => new V3(p.x, p.y, -2.9505 - (p.y - 0.394) * 0.14), -1, Mat.Plate, 0.4, 0.4, 0.002, false, -1, 1.8); Func<double, double, V3> bk = (x, y) => new V3(x, y, -2.9505 - (y - 0.394) * 0.14 + 0.0022); fu.FlatTo(bk(-0.150, 0.396), bk(0.150, 0.396), bk(0.150, 0.544), bk(-0.150, 0.544), Mat.Satin, new V3(0, 0, 1)); Piece["fuel"] = fu; }
        // the cap at the bottom of its hollow
        { V3 c = new V3(0, 0.468, -2.8722), back = new V3(0, 0, -1); m.Lathe(c, back, Fine ? 28 : 18, Mat.Black, 0.0, 0.0400, 0.004, 0.0385); m.Lathe(c, back, Fine ? 28 : 18, Mat.Satin, 0.004, 0.0330, 0.017, 0.0330, 0.021, 0.0295, 0.021, 0.0001); m.Box(0, 0.468, -2.8975, 0.050, 0.011, 0.011, 0.003, Mat.Satin); }
        // GOLDEN in capitals low on both front fenders, read from the front backwards on the left and forwards on the right
        Sheet f = Named("fenderF"); foreach (int s in new[] { 1, -1 }) foreach (var l in Pen.Caps("GOLDEN", 0.034, 0.030)) { var q = new List<V2>(); foreach (V2 p in l) q.Add(new V2(p.x, p.y * 0.034)); Func<V2, V2> flat = p => SideAt(s > 0 ? 0.645 + p.x : 0.999 - p.x, 0.320 + p.y); Func<V2, V3> at = p => { V3 a = f.At(flat(p)); return new V3(a.x * s, a.y, a.z); }, up = p => { V3 a = Mesh3.Normal(f.At, flat(p), f.Side); return new V3(a.x * s, a.y, a.z); }; Stroke(m, q, at, up, 0.0032, 0.0028, Mat.Chrome); }
        // the model's name on the grille, on the car's left
        { var w = Pen.Word("Golden", 0.30, Fine ? 5 : 2); double k = 0.0245; Func<double, double> zg = L(0, 2.612, 0.085, 2.556, 0.165, 2.500, 0.293, 2.450, 0.387, 2.427); Func<V2, V3> at = p => { double x = 0.105 + p.x * k; return new V3(-x, 0.622 + p.y * k, zg(x) + 0.008); }; Stroke(m, w, at, p => new V3(-0.32, 0, 0.95).Unit, 0.0022, 0.0035, Mat.Chrome); }
    }

    static void Letters(Mesh3 t) { Sheet f = Named("lidFace"); if (f == null) return; var w = Pen.Word("Cadwell", 0.30, Fine ? 5 : 2); double k = 0.0285; Func<V2, V2> flat = p => new V2(0.405 + p.x * k, 0.618 + p.y * k); Stroke(t, w, p => f.At(flat(p)), p => Mesh3.Normal(f.At, flat(p), f.Side), 0.0024, 0.0035, Mat.Chrome); }
}
