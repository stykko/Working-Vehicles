using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Math;

struct Rng { uint s; public double a1, a2; public bool Even; public Rng(uint a) { a1 = a2 = 0; Even = false; s = a * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; Next(); Next(); } public double Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s * (1.0 / 4294967296.0); } }

public sealed class Tracer
{
    readonly V3[] N, G; readonly int[] T, Mt, order; readonly Bvh B; public V3 Sun = new V3(-0.62, 0.40, 0.68).Unit; public V3 SunCol = new V3(1.0, 0.74, 0.47) * 2.3; public V3 Body = new V3(0.012, 0.012, 0.013); public string Mode = "look";
    public Tracer(Mesh3 m)
    {
        N = m.N.ToArray(); T = m.T.ToArray(); Mt = m.M.ToArray(); G = new V3[Mt.Length]; for (int i = 0; i < G.Length; i++) G[i] = V3.Cross(m.P[T[i * 3 + 1]] - m.P[T[i * 3]], m.P[T[i * 3 + 2]] - m.P[T[i * 3]]).Unit; B = new Bvh(m.P, m.T, t => Mt[t] == Mat.Glass); order = B.Order;
    }

    static double S(double a, double b, double x) { double t = Max(0, Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
    static V3 L(V3 a, V3 b, double t) { return a + (b - a) * t; }
    static V3 Mul(V3 a, V3 b) { return new V3(a.x * b.x, a.y * b.y, a.z * b.z); }
    static readonly V3 Horizon = new V3(0.80, 0.70, 0.62), Zenith = new V3(0.27, 0.41, 0.62);

    V3 Sky(V3 d)
    {
        double y = Max(0, d.y); V3 c = L(Horizon, Zenith, Pow(y, 0.42)); double sd = Max(0, V3.Dot(d, Sun)); c += new V3(1.0, 0.60, 0.30) * (0.22 * Pow(sd, 5) + 0.7 * Pow(sd, 90)); double cl = Nz.F(d.x / (y + 0.22) * 1.3, 3.3, d.z / (y + 0.22) * 2.6, 4); c = L(c, new V3(0.92, 0.84, 0.78), 0.5 * S(0.50, 0.72, cl) * S(0.02, 0.2, y));
        double az = Atan2(d.x, d.z); for (int k = 0; k < 2; k++) { double u = az * (k == 0 ? 2.1 : 3.7) + k * 5 + 40, r = (k == 0 ? 0.075 : 0.035) + (k == 0 ? 0.13 : 0.08) * (Nz.F(u, 7.7 + k, 0.4, 5) - 0.32); if (d.y < r) { double snow = S(0.42, 0.58, Nz.F(u * 5, d.y * 34, 2.5, 4)); V3 rock = L(new V3(0.30, 0.34, 0.42), new V3(0.72, 0.72, 0.76), snow); c = L(rock, Horizon, k == 0 ? 0.55 : 0.36); } }
        return c;
    }

    struct Look { public V3 c; public double gloss, rough, spec, shin; }

    Look Surface(int mat, V3 p, V3 n)
    {
        Look o = new Look { gloss = 0, rough = 0.1, spec = 0, shin = 20 }; double low = S(1.05, 0.50, p.y);
        switch (mat)
        {
            case Mat.Ground: { double f = Nz.F(p.x * 9, 1, p.z * 9, 4); o.c = L(new V3(0.20, 0.20, 0.215), new V3(0.27, 0.27, 0.285), f); return o; }
            case Mat.Paint: { o.c = Body; o.gloss = 1; o.rough = 0.02; o.spec = 0.30; o.shin = 160; break; }
            case Mat.Chrome: o.c = new V3(0.10, 0.10, 0.10); o.gloss = 9; o.rough = 0.05; o.spec = 0.6; o.shin = 90; break;
            case Mat.Satin: o.c = new V3(0.30, 0.31, 0.33); o.gloss = 3.5; o.rough = 0.22; o.spec = 0.4; o.shin = 30; break;
            case Mat.Cover: { double an = Atan2(p.y - 0.353, p.z - (p.z > 0 ? 1.524 : -1.524)); o.c = new V3(0.42, 0.43, 0.45) * (0.75 + 0.35 * Pow(Abs(Cos(an * 2 + 0.6)), 3)); o.gloss = 3; o.rough = 0.25; o.spec = 0.5; o.shin = 30; break; }
            case Mat.Rubber: o.c = new V3(0.035, 0.035, 0.038); o.spec = 0.05; o.shin = 12; break;
            case Mat.White: o.c = new V3(0.78, 0.77, 0.73); break;
            case Mat.Lens: { double rib = 0.5 + 0.5 * Cos(p.y * 900); o.c = L(new V3(0.50, 0.52, 0.53), new V3(0.85, 0.86, 0.86), rib); o.gloss = 1.6; o.rough = 0.02; o.spec = 0.5; o.shin = 120; break; }
            case Mat.Lamp: { double rib = 0.5 + 0.5 * Cos(p.x * 420); o.c = L(new V3(0.62, 0.64, 0.64), new V3(0.95, 0.93, 0.86), rib); o.gloss = 1.6; o.rough = 0.02; o.spec = 0.5; o.shin = 120; break; }
            case Mat.Amber: o.c = new V3(0.85, 0.42, 0.03); o.gloss = 1; o.rough = 0.03; o.spec = 0.4; o.shin = 100; break;
            case Mat.Red: o.c = new V3(0.50, 0.025, 0.02); o.gloss = 1; o.rough = 0.03; o.spec = 0.4; o.shin = 100; break;
            case Mat.Badge: o.c = new V3(0.75, 0.52, 0.18); o.gloss = 3; o.rough = 0.2; o.spec = 0.4; o.shin = 40; break;
            case Mat.Plate: o.c = new V3(0.72, 0.71, 0.66); break;
            case Mat.Leather: o.c = new V3(0.30, 0.030, 0.028); o.gloss = 0.5; o.rough = 0.2; o.spec = 0.1; break;
            case Mat.Carpet: o.c = new V3(0.17, 0.018, 0.018); break;
            case Mat.Wood: { double f = Nz.F(p.x * 4, p.y * 40, p.z * 40, 4); o.c = L(new V3(0.20, 0.11, 0.055), new V3(0.40, 0.25, 0.13), f); o.gloss = 0.6; break; }
            case Mat.Liner: o.c = new V3(0.42, 0.10, 0.09); break;
            default: o.c = new V3(0.022, 0.022, 0.024); break;
        }
        if (Mode == "clay" && mat != Mat.Ground) { V3 g = mat == Mat.Paint ? new V3(0.55, 0.55, 0.55) : L(new V3(0.35, 0.35, 0.35), o.c, 0.35); o = new Look { c = g }; }
        return o;
    }

    static V3 Around(V3 n, double c, double phi) { V3 u = V3.Cross(n, Abs(n.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Unit, v = V3.Cross(n, u); double s = Sqrt(Max(0, 1 - c * c)); return (u * (s * Cos(phi)) + v * (s * Sin(phi)) + n * c).Unit; }

    V3 Path(V3 o, V3 d, ref Rng g, int depth, int through)
    {
        float t = 1e9f, u, v; int i; if (!B.Hit(o, d, ref t, out i, out u, out v, false)) return Sky(d); int tr = order[i]; if (Mode == "back") { double fc = V3.Dot(G[tr], d); if (fc > 0) return new V3(1.6, 0.05, 1.2); return new V3(0.55, 0.6, 0.62) * (0.25 - 0.75 * fc); } V3 p = o + d * t, n = (N[T[tr * 3]] * (1 - u - v) + N[T[tr * 3 + 1]] * u + N[T[tr * 3 + 2]] * v).Unit, gn = G[tr]; if (V3.Dot(gn, d) > 0) gn = gn * -1; if (V3.Dot(n, gn) < 0) n = n * -1; double nd = V3.Dot(n, d); if (nd > -0.02) n = (n - d * (nd + 0.02)).Unit; int mat = Mt[tr]; Look k;
        if (mat == Mat.Glass)
        {
            double cos = -V3.Dot(n, d), F = Min(1, 1.7 * (0.04 + 0.96 * Pow(1 - cos, 5))), frost = 0.03 + 0.30 * S(0.52, 0.76, Nz.F(p.x * 2.4 + 1, p.y * 2.4, p.z * 2.4, 5));
            if (depth == 0 && through == 0) { V3 r0 = (d - n * (2 * V3.Dot(n, d))).Unit, back = Path(p + gn * 4e-4, r0, ref g, 1, 1), seen = Mul(Path(p + d * 6e-4, d, ref g, 0, 1), new V3(0.82, 0.87, 0.85)); double lit = Max(0, V3.Dot(n, Sun)); V3 ice = Mul(new V3(0.78, 0.83, 0.88), Sky(new V3(0.1, 0.9, 0.1).Unit) * 0.8 + SunCol * (0.6 * lit)); return L(L(seen, ice, frost), back, F); }
            if (g.Next() < F && depth < 4) { V3 rf = d - n * (2 * V3.Dot(n, d)); return Path(p + gn * 4e-4, rf.Unit, ref g, depth + 1, through); }
            if (g.Next() > frost) return through > 6 ? new V3(0.1, 0.1, 0.1) : Mul(Path(p + d * 6e-4, d, ref g, depth, through + 1), new V3(0.82, 0.87, 0.85)); k = new Look { c = new V3(0.78, 0.83, 0.88), rough = 0.1 };
        }
        else k = Surface(mat, p, n);
        if (mat == Mat.Ground) { double e = 0.012, q = 24; double h0 = Nz.F(p.x * q, 5, p.z * q, 3); n = (n + new V3(h0 - Nz.F((p.x + e) * q, 5, p.z * q, 3), 0, h0 - Nz.F(p.x * q, 5, (p.z + e) * q, 3)) * (0.35 * Exp(-t * 0.05))).Unit; }
        V3 col = new V3(0, 0, 0); V3 e0 = p + gn * 4e-4;
        // sun
        V3 sd = Around(Sun, 1 - 0.00035 * g.Next(), 2 * PI * g.Next()); double nl = V3.Dot(n, sd); if (nl > 0 && V3.Dot(gn, sd) > 0) { float far = 400f; int j; float a, b; if (!B.Hit(e0, sd, ref far, out j, out a, out b, true)) { col += Mul(k.c, SunCol) * nl; if (k.spec > 0) { V3 h = (sd - d).Unit; col += SunCol * (k.spec * (k.shin + 8) / 8 * Pow(Max(0, V3.Dot(n, h)), k.shin) * nl); } } }
        // mirror-like part
        V3 shine = new V3(0, 0, 0); double keep = 1; if (k.gloss > 0 && k.gloss < 9 && depth == 0) { double cos = Max(0, -V3.Dot(n, d)), F = Min(1, k.gloss * (0.04 + 0.96 * Pow(1 - cos, 5))); V3 rf = (d - n * (2 * V3.Dot(n, d))).Unit; rf = Around(rf, Pow(g.Next(), k.rough * k.rough), 2 * PI * g.Next()); if (V3.Dot(rf, gn) < 0.01) rf = (rf + gn * (0.02 - V3.Dot(rf, gn))).Unit; shine = Path(e0, rf, ref g, 2, through) * F; keep = 1 - F; }
        else if (k.gloss > 0 && depth < 4) { double cos = Max(0, -V3.Dot(n, d)), F = k.gloss >= 9 ? 0.72 : Min(1, k.gloss * (0.04 + 0.96 * Pow(1 - cos, 5))); if (g.Next() < F) { V3 rf = (d - n * (2 * V3.Dot(n, d))).Unit; rf = Around(rf, Pow(g.Next(), k.rough * k.rough), 2 * PI * g.Next()); if (V3.Dot(rf, gn) < 0.01) rf = (rf + gn * (0.02 - V3.Dot(rf, gn))).Unit; return col * 0.6 + Path(e0, rf, ref g, depth + 1, through) * (k.gloss >= 9 ? 0.95 : 1); } }
        if (depth < 3) { double r = g.Next(), q2 = g.Next(); if (depth == 0 && g.Even) { r = g.a1; q2 = g.a2; g.Even = false; } V3 dir = Around(n, Sqrt(1 - r), 2 * PI * q2); if (V3.Dot(dir, gn) > 0) col += Mul(k.c, Path(e0, dir, ref g, depth + 1, through)); } else col += k.c * 0.25;
        col = col * keep + shine;
        if (depth == 0) { double f = 1 - Exp(-Max(0, t - 8) * 0.0085); col = L(col, Horizon * 0.98, f); }
        return col;
    }

    static double Film(double x) { x = Max(0, x); return Min(1, x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14)); }

    public byte[] Shoot(V3 eye, V3 look, double fov, int W, int Hh, int spp, double exposure) { V3 f = (look - eye).Unit, r = V3.Cross(new V3(0, 1, 0), f).Unit, up = V3.Cross(f, r); double foc = 0.5 * W / Tan(fov * PI / 360); return Shoot(eye, (u, v) => (f * foc + r * (u - W * 0.5) + up * (Hh * 0.5 - v)).Unit, W, Hh, spp, exposure); }
    public byte[] Shoot(V3 eye, Func<double, double, V3> dir, int W, int Hh, int spp, double exposure)
    {
        var px = new byte[W * Hh * 3];
        Parallel.For(0, Hh, y => { for (int x = 0; x < W; x++) { var g = new Rng((uint)(y * W + x + 1)); V3 c = new V3(0, 0, 0); double o1 = g.Next(), o2 = g.Next(), o3 = g.Next(), o4 = g.Next(); for (int s = 0; s < spp; s++) { g.a1 = (o1 + s * 0.7548776662466927) % 1; g.a2 = (o2 + s * 0.5698402909980532) % 1; g.Even = true; double dx = x + (o3 + s * 0.6180339887498949) % 1 - W * 0.5, dy = Hh * 0.5 - y - (o4 + (s + 0.5) / spp) % 1; V3 q = Path(eye, dir(W * 0.5 + dx, Hh * 0.5 - dy), ref g, 0, 0); double m = Max(q.x, Max(q.y, q.z)); if (m > 6) q = q * (6 / m); c += q; } double vx = (x - W * 0.5) / W, vy = (y - Hh * 0.5) / W; c = c * (exposure / spp * (1 - 0.55 * (vx * vx + vy * vy))); int i = (y * W + x) * 3; px[i] = (byte)(255 * Pow(Film(c.x), 1 / 2.2) + 0.5); px[i + 1] = (byte)(255 * Pow(Film(c.y), 1 / 2.2) + 0.5); px[i + 2] = (byte)(255 * Pow(Film(c.z), 1 / 2.2) + 0.5); } }); return px;
    }

    public static void Png(string file, int w, int h, byte[] rgb)
    {
        using (var o = File.Create(file))
        {
            o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); var table = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; }
            Func<int, byte[]> be = v => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; Action<string, byte[]> chunk = (name, d) => { var id = Encoding.ASCII.GetBytes(name); o.Write(be(d.Length)); o.Write(id); o.Write(d); uint c = 0xFFFFFFFF; foreach (byte b in id) c = table[(c ^ b) & 255] ^ (c >> 8); foreach (byte b in d) c = table[(c ^ b) & 255] ^ (c >> 8); o.Write(be((int)(c ^ 0xFFFFFFFF))); };
            var hd = new List<byte>(); hd.AddRange(be(w)); hd.AddRange(be(h)); hd.AddRange(new byte[] { 8, 2, 0, 0, 0 }); chunk("IHDR", hd.ToArray()); var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgb, y * w * 3, w * 3); } chunk("IDAT", ms.ToArray()); chunk("IEND", new byte[0]);
        }
    }
}

