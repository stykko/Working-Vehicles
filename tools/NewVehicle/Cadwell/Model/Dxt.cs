using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using static System.Math;

/// <summary>Packs the car's picture the way graphics cards read it (BC1, with its smaller copies), so the game only has to upload it.</summary>
static class Dxt
{
    static readonly double[] toLin = new double[256]; static Dxt() { for (int i = 0; i < 256; i++) toLin[i] = Pow(i / 255.0, 2.2); }
    static int To565(double r, double g, double b) { int R = (int)Round(Max(0, Min(255, r)) * 31 / 255), G = (int)Round(Max(0, Min(255, g)) * 63 / 255), B = (int)Round(Max(0, Min(255, b)) * 31 / 255); return R << 11 | G << 5 | B; }
    static void From565(int c, double[] o, int k) { int R = c >> 11 & 31, G = c >> 5 & 63, B = c & 31; o[k] = R << 3 | R >> 2; o[k + 1] = G << 2 | G >> 4; o[k + 2] = B << 3 | B >> 2; }
    static double Try(double[] p, int c0, int c1, double[] pal, int[] ix)
    {
        From565(c0, pal, 0); From565(c1, pal, 3); for (int k = 0; k < 3; k++) { pal[6 + k] = (2 * pal[k] + pal[3 + k]) / 3; pal[9 + k] = (pal[k] + 2 * pal[3 + k]) / 3; } double sum = 0;
        for (int i = 0; i < 16; i++) { double best = 1e18; for (int j = 0; j < 4; j++) { double dr = p[i * 3] - pal[j * 3], dg = p[i * 3 + 1] - pal[j * 3 + 1], db = p[i * 3 + 2] - pal[j * 3 + 2], e = dr * dr * 0.9 + dg * dg * 1.4 + db * db * 0.7; if (e < best) { best = e; ix[i] = j; } } sum += best; } return sum;
    }
    static void Block(double[] p, byte[] o, int at)
    {
        double mr = 0, mg = 0, mb = 0; for (int i = 0; i < 16; i++) { mr += p[i * 3]; mg += p[i * 3 + 1]; mb += p[i * 3 + 2]; } mr /= 16; mg /= 16; mb /= 16; double rr = 0, rg = 0, rb = 0, gg = 0, gb = 0, bb = 0; for (int i = 0; i < 16; i++) { double r = p[i * 3] - mr, g = p[i * 3 + 1] - mg, b = p[i * 3 + 2] - mb; rr += r * r; rg += r * g; rb += r * b; gg += g * g; gb += g * b; bb += b * b; }
        double ax = 0.577, ay = 0.577, az = 0.577; for (int k = 0; k < 8; k++) { double x = rr * ax + rg * ay + rb * az, y = rg * ax + gg * ay + gb * az, z = rb * ax + gb * ay + bb * az, l = Sqrt(x * x + y * y + z * z); if (l < 1e-9) break; ax = x / l; ay = y / l; az = z / l; }
        double lo = 1e9, hi = -1e9; for (int i = 0; i < 16; i++) { double t = (p[i * 3] - mr) * ax + (p[i * 3 + 1] - mg) * ay + (p[i * 3 + 2] - mb) * az; lo = Min(lo, t); hi = Max(hi, t); } double cut = (hi - lo) / 24; hi -= cut; lo += cut;
        int c0 = To565(mr + ax * hi, mg + ay * hi, mb + az * hi), c1 = To565(mr + ax * lo, mg + ay * lo, mb + az * lo); var pal = new double[12]; var ix = new int[16]; var bi = new int[16]; double err = Try(p, c0, c1, pal, ix); int b0 = c0, b1 = c1; Array.Copy(ix, bi, 16);
        for (int pass = 0; pass < 3; pass++)
        {
            double aa = 0, ab = 0, b2 = 0; var u = new double[3]; var v = new double[3]; for (int i = 0; i < 16; i++) { double w = ix[i] == 0 ? 1 : ix[i] == 1 ? 0 : ix[i] == 2 ? 2 / 3.0 : 1 / 3.0, q = 1 - w; aa += w * w; ab += w * q; b2 += q * q; for (int k = 0; k < 3; k++) { u[k] += w * p[i * 3 + k]; v[k] += q * p[i * 3 + k]; } } double det = aa * b2 - ab * ab; if (Abs(det) < 1e-9) break;
            c0 = To565((u[0] * b2 - v[0] * ab) / det, (u[1] * b2 - v[1] * ab) / det, (u[2] * b2 - v[2] * ab) / det); c1 = To565((v[0] * aa - u[0] * ab) / det, (v[1] * aa - u[1] * ab) / det, (v[2] * aa - u[2] * ab) / det); double e = Try(p, c0, c1, pal, ix); if (e >= err) break; err = e; b0 = c0; b1 = c1; Array.Copy(ix, bi, 16);
        }
        if (b0 == b1) { for (int i = 0; i < 16; i++) bi[i] = 0; if (b0 == 0) b0 = 1; else b1 = b0 - 1; } else if (b0 < b1) { int t = b0; b0 = b1; b1 = t; for (int i = 0; i < 16; i++) bi[i] ^= 1; }
        o[at] = (byte)b0; o[at + 1] = (byte)(b0 >> 8); o[at + 2] = (byte)b1; o[at + 3] = (byte)(b1 >> 8); uint bits = 0; for (int i = 0; i < 16; i++) bits |= (uint)bi[i] << (i * 2); o[at + 4] = (byte)bits; o[at + 5] = (byte)(bits >> 8); o[at + 6] = (byte)(bits >> 16); o[at + 7] = (byte)(bits >> 24);
    }
    // the picture comes with its first row on top; graphics cards of Unity read the first row as the bottom one
    public static void Save(string file, int w, int h, byte[] rgb, string look)
    { if (Unit.Only) return;
        var px = new byte[w * h * 3]; for (int y = 0; y < h; y++) Array.Copy(rgb, y * w * 3, px, (h - 1 - y) * w * 3, w * 3); int W = w, H = h, levels = 0; double worst = 0;
        using (var fs = File.Create(file)) using (var gz = new GZipStream(fs, CompressionLevel.Optimal)) using (var o = new BinaryWriter(gz))
        {
            int n = 1; for (int a = Max(w, h); a > 1; a >>= 1) n++; o.Write(0x58545743); o.Write(w); o.Write(h); o.Write(n);
            while (true)
            {
                int bw = Max(1, (w + 3) / 4), bh = Max(1, (h + 3) / 4); var d = new byte[bw * bh * 8]; int cw = w, ch = h; var cp = px; Parallel.For(0, bh, by => { var p = new double[48]; for (int bx = 0; bx < bw; bx++) { for (int i = 0; i < 16; i++) { int x = Min(cw - 1, bx * 4 + i % 4), y = Min(ch - 1, by * 4 + i / 4), k = (y * cw + x) * 3; p[i * 3] = cp[k]; p[i * 3 + 1] = cp[k + 1]; p[i * 3 + 2] = cp[k + 2]; } Block(p, d, (by * bw + bx) * 8); } }); o.Write(d); levels++;
                if (levels == 1 && look != null) worst = Look(look, w, h, d, px); if (w == 1 && h == 1) break; int nw = Max(1, w / 2), nh = Max(1, h / 2); var q = new byte[nw * nh * 3]; Parallel.For(0, nh, y => { for (int x = 0; x < nw; x++) for (int k = 0; k < 3; k++) { int x0 = Min(cw - 1, x * 2), x1 = Min(cw - 1, x * 2 + 1), y0 = Min(ch - 1, y * 2), y1 = Min(ch - 1, y * 2 + 1); double s = (toLin[cp[(y0 * cw + x0) * 3 + k]] + toLin[cp[(y0 * cw + x1) * 3 + k]] + toLin[cp[(y1 * cw + x0) * 3 + k]] + toLin[cp[(y1 * cw + x1) * 3 + k]]) / 4; q[(y * nw + x) * 3 + k] = (byte)Round(Pow(s, 1 / 2.2) * 255); } }); px = q; w = nw; h = nh;
            }
        }
        Console.WriteLine($"packed picture {W}x{H}, {levels} sizes, {new FileInfo(file).Length / 1048576.0:0.00} MB, mean error {worst:0.00} of 255");
    }
    static double Look(string file, int w, int h, byte[] d, byte[] px)
    {
        var o = new byte[w * h * 3]; int bw = w / 4; double[] sum = new double[h / 4]; Parallel.For(0, h / 4, by => { var pal = new double[12]; for (int bx = 0; bx < bw; bx++) { int at = (by * bw + bx) * 8, c0 = d[at] | d[at + 1] << 8, c1 = d[at + 2] | d[at + 3] << 8; From565(c0, pal, 0); From565(c1, pal, 3); for (int k = 0; k < 3; k++) { pal[6 + k] = (2 * pal[k] + pal[3 + k]) / 3; pal[9 + k] = (pal[k] + 2 * pal[3 + k]) / 3; } uint bits = (uint)(d[at + 4] | d[at + 5] << 8 | d[at + 6] << 16 | d[at + 7] << 24); for (int i = 0; i < 16; i++) { int j = (int)(bits >> (i * 2) & 3), x = bx * 4 + i % 4, y = by * 4 + i / 4; for (int k = 0; k < 3; k++) { double v = pal[j * 3 + k]; o[((h - 1 - y) * w + x) * 3 + k] = (byte)v; sum[by] += Abs(v - px[(y * w + x) * 3 + k]); } } } }); Tracer.Png(file, w, h, o); double t = 0; foreach (double a in sum) t += a; return t / (w * h * 3.0);
    }
}