using System;
using System.Collections.Generic;
using System.IO;

namespace CamperTool
{
    /// <summary>A grayscale brush tip: 0 = transparent, 1 = full paint.</summary>
    internal sealed class BrushTip
    {
        public int W, H;
        public float[] A;
        public float At(float u, float v)
        {
            // bilinear, u/v in 0..1
            float x = u * (W - 1), y = v * (H - 1);
            if (x < 0 || y < 0 || x > W - 1 || y > H - 1) return 0f;
            int x0 = (int)x, y0 = (int)y, x1 = Math.Min(x0 + 1, W - 1), y1 = Math.Min(y0 + 1, H - 1);
            float fx = x - x0, fy = y - y0;
            float a = A[y0 * W + x0] + (A[y0 * W + x1] - A[y0 * W + x0]) * fx;
            float b = A[y1 * W + x0] + (A[y1 * W + x1] - A[y1 * W + x0]) * fx;
            return a + (b - a) * fy;
        }
    }

    /// <summary>Reads the sampled brushes of a Photoshop .abr file (versions 6.1 / 6.2: 8-bit tips, raw or PackBits).</summary>
    internal static class Abr
    {
        static int I32(byte[] b, int p) { return (b[p] << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3]; }
        static int I16(byte[] b, int p) { return (short)((b[p] << 8) | b[p + 1]); }

        public static List<BrushTip> Load(string path, List<string> log)
        {
            var tips = new List<BrushTip>();
            byte[] b = File.ReadAllBytes(path);
            int ver = I16(b, 0), sub = I16(b, 2);
            log.Add("abr version " + ver + "." + sub);
            if (ver != 6) return tips;
            int p = 4;
            while (p + 12 <= b.Length)
            {
                string key = System.Text.Encoding.ASCII.GetString(b, p + 4, 4);
                int len = I32(b, p + 8);
                if (key == "samp")
                {
                    int q = p + 12, end = q + len;
                    while (q + 4 < end)
                    {
                        int size = I32(b, q);
                        int start = q + 4, next = start + size;
                        int r = start + (sub == 1 ? 47 : 301);
                        int top = I32(b, r), left = I32(b, r + 4), bottom = I32(b, r + 8), right = I32(b, r + 12);
                        int depth = I16(b, r + 16), comp = b[r + 18];
                        int w = right - left, h = bottom - top;
                        log.Add("brush " + tips.Count + ": " + w + " x " + h + ", depth " + depth + ", compression " + comp);
                        if (w > 0 && h > 0 && w < 8000 && h < 8000 && depth == 8)
                        {
                            var img = new byte[w * h];
                            int d = r + 19;
                            if (comp == 0) Array.Copy(b, d, img, 0, w * h);
                            else
                            {
                                var rows = new int[h];
                                for (int y = 0; y < h; y++) { rows[y] = (ushort)I16(b, d); d += 2; }
                                for (int y = 0; y < h; y++)
                                {
                                    int rowEnd = d + rows[y], x = 0;
                                    while (d < rowEnd)
                                    {
                                        sbyte c = (sbyte)b[d++];
                                        if (c >= 0) { for (int k = 0; k <= c; k++) { if (x < w) img[y * w + x] = b[d]; x++; d++; } }
                                        else if (c != -128) { byte v = b[d++]; for (int k = 0; k <= -c; k++) { if (x < w) img[y * w + x] = v; x++; } }
                                    }
                                }
                            }
                            var t = new BrushTip { W = w, H = h, A = new float[w * h] };
                            for (int i = 0; i < img.Length; i++) t.A[i] = img[i] / 255f;
                            tips.Add(t);
                        }
                        q = next;
                        while ((q - (p + 12)) % 4 != 0) q++;
                    }
                }
                p += 12 + len;
                while (p % 4 != 0 && p < b.Length) p++;
            }
            return tips;
        }
    }
}
