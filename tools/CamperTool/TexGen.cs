using System;

namespace CamperTool
{
    /// <summary>RGBA image with float channels (0..1) and the painting helpers used by the motorhome textures.</summary>
    internal class Img
    {
        public readonly int W, H;
        public readonly float[] p;     // r g b a

        public Img(int w, int h) { W = w; H = h; p = new float[w * h * 4]; }

        public void Get(int x, int y, out float r, out float g, out float b, out float a)
        {
            x = Math.Clamp(x, 0, W - 1); y = Math.Clamp(y, 0, H - 1);
            int i = (y * W + x) * 4;
            r = p[i]; g = p[i + 1]; b = p[i + 2]; a = p[i + 3];
        }

        public void Set(int x, int y, float r, float g, float b, float a = 1f)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = (y * W + x) * 4;
            p[i] = r; p[i + 1] = g; p[i + 2] = b; p[i + 3] = a;
        }

        /// <summary>Paints over with coverage 'k' (0..1).</summary>
        public void Blend(int x, int y, float r, float g, float b, float k)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || k <= 0f) return;
            if (k > 1f) k = 1f;
            int i = (y * W + x) * 4;
            p[i] += (r - p[i]) * k; p[i + 1] += (g - p[i + 1]) * k; p[i + 2] += (b - p[i + 2]) * k;
            p[i + 3] += (1f - p[i + 3]) * k;
        }

        public void Mul(int x, int y, float f)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = (y * W + x) * 4;
            p[i] *= f; p[i + 1] *= f; p[i + 2] *= f;
        }

        public void Rect(int x0, int y0, int x1, int y1, float r, float g, float b, float k = 1f)
        {
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) Blend(x, y, r, g, b, k);
        }

        /// <summary>Filled disc with a soft edge.</summary>
        public void Disc(float cx, float cy, float rad, float r, float g, float b, float k = 1f)
        {
            int x0 = (int)Math.Floor(cx - rad - 1), x1 = (int)Math.Ceiling(cx + rad + 1);
            int y0 = (int)Math.Floor(cy - rad - 1), y1 = (int)Math.Ceiling(cy + rad + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = (float)Math.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float c = Math.Clamp(rad - d + 0.5f, 0f, 1f);
                    if (c > 0f) Blend(x, y, r, g, b, c * k);
                }
        }

        public void Ring(float cx, float cy, float rad, float width, float r, float g, float b, float k = 1f)
        {
            int x0 = (int)(cx - rad - width - 2), x1 = (int)(cx + rad + width + 2);
            int y0 = (int)(cy - rad - width - 2), y1 = (int)(cy + rad + width + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = (float)Math.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float c = Math.Clamp(width * 0.5f - Math.Abs(d - rad) + 0.5f, 0f, 1f);
                    if (c > 0f) Blend(x, y, r, g, b, c * k);
                }
        }

        public byte[] ToRgba8()
        {
            var o = new byte[W * H * 4];
            for (int i = 0; i < o.Length; i++) o[i] = (byte)Math.Clamp((int)Math.Round(p[i] * 255f), 0, 255);
            return o;
        }
    }

    /// <summary>Hash noise, smooth value noise and fractal sums.</summary>
    internal static class Noise
    {
        public static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        public static float Value(float x, float y, int s)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        public static float Fbm(float x, float y, int s, int oct = 4)
        {
            float sum = 0f, amp = 0.5f, f = 1f, norm = 0f;
            for (int i = 0; i < oct; i++) { sum += Value(x * f, y * f, s + i * 31) * amp; norm += amp; amp *= 0.5f; f *= 2f; }
            return sum / norm;
        }
    }

    /// <summary>Paints the four motorhome images.</summary>
    internal static partial class TexGen
    {
        /// <summary>The painter's brush (the author's TLD brush, tools\CamperTool\assets\TLD_Brush.abr). Null: a soft round dab.</summary>
        public static BrushTip Tip;

        static float TipAt(float u, float v)
        {
            if (Tip != null) return Tip.At(u, v);
            float dx = u - 0.5f, dy = v - 0.5f;
            return Math.Clamp(1f - (float)Math.Sqrt(dx * dx + dy * dy) * 2.2f, 0f, 1f);
        }

        /// <summary>
        /// Hand-painted look of the game: many dabs of the brush, each a little lighter or darker (and warmer or cooler) than what is
        /// under it, at random sizes and angles, kept inside the rectangle. 'strength' is the largest change of value.
        /// </summary>
        static void Dabs(Img im, int x0, int y0, int x1, int y1, int count, float sMin, float sMax, float strength, int seed, float warm = 0.03f)
        {
            for (int i = 0; i < count; i++)
            {
                float cx = x0 + Noise.Hash(i, 0, seed) * (x1 - x0), cy = y0 + Noise.Hash(i, 1, seed) * (y1 - y0);
                float size = sMin + (sMax - sMin) * Noise.Hash(i, 2, seed);
                float ang = Noise.Hash(i, 3, seed) * 6.2832f;
                float val = (Noise.Hash(i, 4, seed) - 0.5f) * 2f * strength;
                float tw = (Noise.Hash(i, 5, seed) - 0.5f) * 2f * warm;
                float ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                float half = size * 0.72f;
                int bx0 = Math.Max(x0, (int)(cx - half)), bx1 = Math.Min(x1, (int)(cx + half) + 1);
                int by0 = Math.Max(y0, (int)(cy - half)), by1 = Math.Min(y1, (int)(cy + half) + 1);
                for (int y = by0; y < by1; y++)
                    for (int x = bx0; x < bx1; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        float u = (dx * ca + dy * sa) / size + 0.5f, v = (-dx * sa + dy * ca) / size + 0.5f;
                        float a = TipAt(u, v);
                        if (a <= 0.01f) continue;
                        int k = (y * im.W + x) * 4;
                        float f = 1f + val * a;
                        im.p[k] *= f * (1f + tw * a); im.p[k + 1] *= f; im.p[k + 2] *= f * (1f - tw * a);
                    }
            }
        }

        /// <summary>
        /// Watercolour pass over a rectangle: soften everything (a blur that never reads across the rectangle's edge), let the colour
        /// bleed in large soft blooms with darker "wet edges" where the pigment dried, and a fine paper grain. 'blur' in pixels,
        /// 'soft' how much of the blurred image is kept (0..1), 'bloom' the strength of the blooms and their edges.
        /// </summary>
        static void Watercolor(Img im, int x0, int y0, int x1, int y1, int blur, float soft, float bloom, int seed)
        {
            int w = x1 - x0, h = y1 - y0;
            var a = new float[w * h * 3];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int k = ((y + y0) * im.W + x + x0) * 4, j = (y * w + x) * 3;
                    a[j] = im.p[k]; a[j + 1] = im.p[k + 1]; a[j + 2] = im.p[k + 2];
                }
            var b = (float[])a.Clone();
            var tmp = new float[b.Length];
            for (int pass = 0; pass < 3; pass++)          // three box blurs ~ a gaussian
            {
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                        for (int c = 0; c < 3; c++)
                        {
                            float s = 0f; int n = 0;
                            for (int d = -blur; d <= blur; d++) { int xx = Math.Clamp(x + d, 0, w - 1); s += b[(y * w + xx) * 3 + c]; n++; }
                            tmp[(y * w + x) * 3 + c] = s / n;
                        }
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                        for (int c = 0; c < 3; c++)
                        {
                            float s = 0f; int n = 0;
                            for (int d = -blur; d <= blur; d++) { int yy = Math.Clamp(y + d, 0, h - 1); s += tmp[(yy * w + x) * 3 + c]; n++; }
                            b[(y * w + x) * 3 + c] = s / n;
                        }
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int k = ((y + y0) * im.W + x + x0) * 4, j = (y * w + x) * 3;
                    float gx = x + x0, gy = y + y0;
                    // blooms: a slow noise field; where it crosses its middle the pigment piled up (a thin darker line)
                    float n1 = Noise.Fbm(gx / 140f, gy / 140f, seed, 4);
                    float edge = (float)Math.Exp(-Math.Pow((n1 - 0.5f) / 0.05f, 2));
                    float n2 = Noise.Fbm(gx / 60f, gy / 60f, seed + 1, 3);
                    float edge2 = (float)Math.Exp(-Math.Pow((n2 - 0.5f) / 0.04f, 2));
                    float wash = 1f + (n1 - 0.5f) * 0.22f * bloom;                         // lighter / darker washes
                    float dark = 1f - bloom * (0.07f * edge + 0.035f * edge2);
                    float grain = 0.97f + 0.06f * Noise.Hash((int)gx, (int)gy, seed + 2) * (0.5f + 0.5f * Noise.Value(gx / 3f, gy / 3f, seed + 3));
                    float warmth = (n2 - 0.5f) * 0.06f * bloom;                                   // the colour drifts a little warm / cool
                    for (int c = 0; c < 3; c++)
                    {
                        float v = a[j + c] + (b[j + c] - a[j + c]) * soft;
                        v *= wash * dark * grain;
                        v *= c == 0 ? 1f + warmth : c == 2 ? 1f - warmth : 1f;
                        im.p[k + c] = Math.Clamp(v, 0f, 1f);
                    }
                }
        }

        /// <summary>
        /// The game's colour feel: less saturation, softer contrast, a touch of the cold blue air. Applied to a whole rectangle at the end.
        /// </summary>
        static void Grade(Img im, int x0, int y0, int x1, int y1, float sat, float contrast, float airK, float ar = 0.42f, float ag = 0.48f, float ab = 0.56f)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int k = (y * im.W + x) * 4;
                    float r = im.p[k], g = im.p[k + 1], b = im.p[k + 2];
                    float l = 0.30f * r + 0.59f * g + 0.11f * b;
                    r = l + (r - l) * sat; g = l + (g - l) * sat; b = l + (b - l) * sat;
                    r = 0.42f + (r - 0.42f) * contrast; g = 0.42f + (g - 0.42f) * contrast; b = 0.42f + (b - 0.42f) * contrast;
                    r += (ar - r) * airK; g += (ag - g) * airK; b += (ab - b) * airK;
                    im.p[k] = Math.Clamp(r, 0f, 1f); im.p[k + 1] = Math.Clamp(g, 0f, 1f); im.p[k + 2] = Math.Clamp(b, 0f, 1f);
                }
        }

        static void Col(string hex, out float r, out float g, out float b)
        {
            r = Convert.ToInt32(hex.Substring(0, 2), 16) / 255f;
            g = Convert.ToInt32(hex.Substring(2, 2), 16) / 255f;
            b = Convert.ToInt32(hex.Substring(4, 2), 16) / 255f;
        }

        /// <summary>Fills a region with a colour modulated by noise.</summary>
        static void Base(Img im, int x0, int y0, int x1, int y1, string hex, float noiseAmt, float scale, int seed)
        {
            Col(hex, out float r, out float g, out float b);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float n = 1f + (Noise.Fbm(x / scale, y / scale, seed) - 0.5f) * 2f * noiseAmt;
                    im.Set(x, y, r * n, g * n, b * n);
                }
        }

        /// <summary>Horizontal painted boards: grooves, a soft light from above, grime toward the bottom.</summary>
        static void PaintedBoards(Img im, int x0, int y0, int x1, int y1, string hex, int board, int seed, bool gradient)
        {
            Base(im, x0, y0, x1, y1, hex, 0.07f, 40f, seed);
            for (int y = y0; y < y1; y++)
            {
                int ly = y - y0;
                float t = (float)ly / (y1 - y0);
                for (int x = x0; x < x1; x++)
                {
                    int inBoard = ly % board;
                    float f = 1f;
                    if (inBoard == 0) f = 0.62f;
                    else if (inBoard == 1) f = 0.82f;
                    else if (inBoard == 2) f = 1.08f;
                    else if (inBoard == board - 1) f = 0.85f;
                    if (gradient) f *= 1.12f - 0.22f * t;
                    // brush strokes along the boards
                    f *= 0.96f + 0.08f * Noise.Value(x / 90f, y / 2.5f, seed + 7);
                    // grime and chipped paint
                    float grime = Noise.Fbm(x / 60f, y / 25f, seed + 3);
                    if (gradient && t > 0.75f) f *= 1f - (t - 0.75f) * 0.9f * grime;
                    im.Mul(x, y, f);
                    float chip = Noise.Fbm(x / 9f, y / 9f, seed + 11, 3);
                    if (chip > 0.80f) im.Blend(x, y, 0.42f, 0.44f, 0.46f, (chip - 0.80f) * 3f);
                }
            }
        }

        /// <summary>Thick stroke along a cubic Bézier: dark outline, gold fill, light edge. r0 -> r1 is the half width.</summary>
        static void GoldStroke(Img im, float[] P, float r0, float r1, int layer)
        {
            const int N = 260;
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N, u = 1f - t;
                float x = u * u * u * P[0] + 3 * u * u * t * P[2] + 3 * u * t * t * P[4] + t * t * t * P[6];
                float y = u * u * u * P[1] + 3 * u * u * t * P[3] + 3 * u * t * t * P[5] + t * t * t * P[7];
                float r = r0 + (r1 - r0) * t;
                if (layer == 0) im.Disc(x + 2f, y + 3f, r + 3.5f, 0.05f, 0.07f, 0.12f, 0.55f);       // shadow
                else if (layer == 1) im.Disc(x, y, r + 2.2f, 0.20f, 0.15f, 0.08f);                     // outline
                else if (layer == 2) im.Disc(x, y, r, 0.64f, 0.51f, 0.27f);                            // gold
                else im.Disc(x - r * 0.35f, y - r * 0.35f, Math.Max(0.6f, r * 0.35f), 0.80f, 0.70f, 0.46f, 0.45f);   // shine
            }
        }

        static void Spiral(Img im, float cx, float cy, float rad, float turns, float a0, float w0, float w1, int dir, int layer)
        {
            const int N = 300;
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                float ang = a0 + dir * t * turns * 2f * (float)Math.PI;
                float rr = rad * (1f - 0.85f * t);
                float x = cx + (float)Math.Cos(ang) * rr, y = cy + (float)Math.Sin(ang) * rr;
                float w = w0 + (w1 - w0) * t;
                if (layer == 0) im.Disc(x + 2f, y + 3f, w + 3.5f, 0.05f, 0.07f, 0.12f, 0.55f);
                else if (layer == 1) im.Disc(x, y, w + 2.2f, 0.20f, 0.15f, 0.08f);
                else if (layer == 2) im.Disc(x, y, w, 0.64f, 0.51f, 0.27f);
                else im.Disc(x - w * 0.35f, y - w * 0.35f, Math.Max(0.6f, w * 0.35f), 0.80f, 0.70f, 0.46f, 0.45f);
            }
            if (layer == 2) im.Disc(cx + (float)Math.Cos(a0 + dir * turns * 6.283f) * rad * 0.15f, cy + (float)Math.Sin(a0 + dir * turns * 6.283f) * rad * 0.15f, w1 + 2f, 0.64f, 0.51f, 0.27f);
        }

        /// <summary>The baroque scroll of the photo: a long S from the top of the rear down toward the middle, with curls and leaves.</summary>
        static void Ornament(Img im, float ox, float oy, float s)
        {
            for (int layer = 0; layer < 4; layer++)
            {
                Func<float[], float[]> T = a => { var o = new float[a.Length]; for (int i = 0; i < a.Length; i += 2) { o[i] = ox + a[i] * s; o[i + 1] = oy + a[i + 1] * s; } return o; };
                // main stem
                GoldStroke(im, T(new float[] { 40, 60, 160, 10, 230, 170, 360, 190 }), 9f * s, 7f * s, layer);
                GoldStroke(im, T(new float[] { 360, 190, 470, 205, 520, 110, 600, 140 }), 7f * s, 4f * s, layer);
                // big curl at the start and at the end
                Spiral(im, ox + 62 * s, oy + 110 * s, 52 * s, 1.15f, -1.9f, 8f * s, 3f * s, -1, layer);
                Spiral(im, ox + 612 * s, oy + 178 * s, 40 * s, 1.1f, -1.6f, 4f * s, 2f * s, 1, layer);
                // leaves and secondary curls
                GoldStroke(im, T(new float[] { 175, 80, 210, 20, 270, 15, 300, 45 }), 6f * s, 2f * s, layer);
                Spiral(im, ox + 300 * s, oy + 70 * s, 26 * s, 0.9f, -1.2f, 3f * s, 1.5f * s, 1, layer);
                GoldStroke(im, T(new float[] { 260, 180, 250, 250, 190, 290, 140, 270 }), 6f * s, 2f * s, layer);
                Spiral(im, ox + 145 * s, oy + 245 * s, 24 * s, 0.9f, 1.2f, 3f * s, 1.5f * s, -1, layer);
                GoldStroke(im, T(new float[] { 410, 200, 430, 260, 490, 290, 540, 265 }), 5f * s, 2f * s, layer);
                Spiral(im, ox + 540 * s, oy + 240 * s, 20 * s, 0.85f, 1.5f, 2.5f * s, 1.2f * s, -1, layer);
                GoldStroke(im, T(new float[] { 470, 150, 480, 90, 540, 60, 580, 80 }), 4.5f * s, 1.8f * s, layer);
                Spiral(im, ox + 575 * s, oy + 100 * s, 18 * s, 0.85f, -1.3f, 2.2f * s, 1.1f * s, 1, layer);
                // small leaves along the stem
                for (int k = 0; k < 5; k++)
                {
                    float bx = 90 + k * 55, by = 40 + k * 32;
                    GoldStroke(im, T(new float[] { bx, by, bx + 12, by - 30, bx + 35, by - 32, bx + 42, by - 18 }), 4f * s, 1f * s, layer);
                }
            }
        }

        // ================================================================ exterior atlas

        public static Img Exterior()
        {
            var im = new Img(1024, 1024);
            const string navy = "2c4260", navyDark = "1c2a3c";

            // side panel: boards, lighter blue band at the top (like the photo's overcab), gold scroll on the rear half
            PaintedBoards(im, 0, 0, 1024, 384, navy, 32, 1, true);
            for (int y = 0; y < 118; y++)
                for (int x = 0; x < 1024; x++)
                {
                    float k = y < 112 ? 0.55f : 0.55f * (118 - y) / 6f;
                    im.Blend(x, y, 0.30f, 0.40f, 0.52f, k * 0.8f * (0.9f + 0.1f * Noise.Value(x / 30f, y / 5f, 5)));
                }
            im.Rect(0, 112, 1024, 118, 0.08f, 0.12f, 0.22f, 0.8f);         // pinstripe
            im.Rect(0, 120, 1024, 123, 0.62f, 0.50f, 0.28f, 0.85f);
            Ornament(im, 30f, 30f, 0.92f);
            im.Rect(0, 0, 1024, 5, 0.06f, 0.08f, 0.14f, 0.9f);
            im.Rect(0, 379, 1024, 384, 0.06f, 0.08f, 0.14f, 0.9f);

            // plain boards
            PaintedBoards(im, 0, 384, 512, 640, navy, 32, 2, true);
            // roof: aluminium sheets with seams and grime
            Base(im, 512, 384, 1024, 640, "868d93", 0.08f, 50f, 3);
            for (int x = 512; x < 1024; x += 64) im.Rect(x, 384, x + 2, 640, 0.35f, 0.37f, 0.38f, 0.7f);
            for (int y = 384; y < 640; y++) for (int x = 512; x < 1024; x++) { float g = Noise.Fbm(x / 40f, y / 40f, 4); if (g > 0.6f) im.Blend(x, y, 0.35f, 0.32f, 0.26f, (g - 0.6f) * 1.5f); }

            // door: boards, frame, window at the top, a small gold curl, louvres at the bottom
            PaintedBoards(im, 0, 640, 256, 1024, navy, 24, 6, false);
            im.Rect(0, 640, 256, 652, 0.07f, 0.10f, 0.18f); im.Rect(0, 1012, 256, 1024, 0.07f, 0.10f, 0.18f);
            im.Rect(0, 640, 12, 1024, 0.07f, 0.10f, 0.18f); im.Rect(244, 640, 256, 1024, 0.07f, 0.10f, 0.18f);
            im.Rect(48, 680, 208, 800, 0.15f, 0.16f, 0.18f);
            im.Rect(48, 680, 208, 800, 0.36f, 0.33f, 0.30f);                                     // frame
            im.Rect(54, 686, 202, 794, 0.29f, 0.17f, 0.18f);                                     // sash
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
                    PaintPane(im, 58 + i * 73, 690 + j * 53, 58 + i * 73 + 67, 690 + j * 53 + 47, false, 95 + i + j * 2);
            for (int k = 0; k < 4; k++) im.Rect(70, 900 + k * 22, 186, 912 + k * 22, 0.06f, 0.08f, 0.13f, 0.85f);
            Spiral(im, 128, 850, 22, 1.0f, -1.5f, 3f, 1.5f, 1, 1); Spiral(im, 128, 850, 22, 1.0f, -1.5f, 3f, 1.5f, 1, 2);

            // glass: one pane, frosted like the game's windows seen from outside (each pane of a window maps all of it)
            PaintPane(im, 256, 640, 384, 768, false, 91);

            // trim: brushed dark aluminium
            for (int y = 640; y < 768; y++) for (int x = 384; x < 512; x++) { float n = 0.30f + 0.06f * Noise.Value(x / 40f, y / 1.5f, 8); im.Set(x, y, n, n * 1.02f, n * 1.06f); }
            // lights
            for (int y = 768; y < 832; y++) for (int x = 256; x < 320; x++) { float c = ((x / 6) + (y / 6)) % 2 == 0 ? 1f : 0.85f; im.Set(x, y, 0.52f * c, 0.13f * c, 0.11f * c); }
            for (int y = 768; y < 832; y++) for (int x = 320; x < 384; x++) { float c = ((x / 6) + (y / 6)) % 2 == 0 ? 1f : 0.85f; im.Set(x, y, 0.72f * c, 0.50f * c, 0.20f * c); }
            // snow
            for (int y = 768; y < 896; y++) for (int x = 384; x < 512; x++) { float n = 0.86f + 0.12f * Noise.Fbm(x / 12f, y / 12f, 9); im.Set(x, y, n * 0.95f, n * 0.97f, n); }
            // underside
            Base(im, 512, 640, 768, 768, "15171c", 0.25f, 20f, 10);
            // roof vent
            Base(im, 768, 640, 1024, 768, "c4c7c9", 0.05f, 30f, 11);
            for (int k = 0; k < 8; k++) im.Rect(790, 656 + k * 14, 1002, 664 + k * 14, 0.40f, 0.42f, 0.44f);
            // lower body (inside the bed)
            Base(im, 512, 768, 1024, 1024, navyDark, 0.15f, 30f, 12);
            // strap
            for (int y = 832; y < 1024; y++) for (int x = 256; x < 384; x++) { float n = 0.9f + 0.1f * ((y / 3) % 2); im.Set(x, y, 0.62f * n, 0.36f * n, 0.12f * n); if ((x - 256) % 40 < 2) im.Mul(x, y, 0.6f); }
            // kit label: crate boards with a white stencil of a motorhome
            PaintedBoards(im, 384, 896, 512, 1024, "6b5236", 16, 13, false);
            im.Rect(404, 940, 470, 980, 0.9f, 0.9f, 0.85f, 0.9f);
            im.Rect(470, 952, 494, 980, 0.9f, 0.9f, 0.85f, 0.9f);
            im.Rect(440, 928, 478, 944, 0.9f, 0.9f, 0.85f, 0.9f);
            im.Disc(420, 984, 7, 0.9f, 0.9f, 0.85f); im.Disc(482, 984, 7, 0.9f, 0.9f, 0.85f);

            // window frames (weathered grey-brown wood) and sashes / muntins (dark red-brown paint), like the game's houses
            TldWood(im, 512, 896, 768, 1024, 128, false, new[] { "6a6158", "625a51", "5c554d" }, 83, 0.30f, false, 0);
            TldWood(im, 768, 896, 1024, 1024, 128, false, new[] { "4f2d30", "48292c", "54312f" }, 84, 0.12f, false, 0);

            // hand-painted look: big soft dabs, then smaller ones, on every painted / metal part (not the glass or the lights)
            foreach (var rc in new[] { new[] { 0, 0, 1024, 384 }, new[] { 0, 384, 512, 640 }, new[] { 512, 384, 1024, 640 }, new[] { 0, 640, 256, 1024 },
                                        new[] { 384, 640, 512, 768 }, new[] { 512, 640, 1024, 1024 }, new[] { 256, 832, 384, 1024 }, new[] { 384, 896, 512, 1024 } })
            {
                int area = (rc[2] - rc[0]) * (rc[3] - rc[1]);
                Dabs(im, rc[0], rc[1], rc[2], rc[3], area / 9000 + 6, 90f, 220f, 0.10f, rc[0] * 7 + rc[1], 0.04f);
                Dabs(im, rc[0], rc[1], rc[2], rc[3], area / 2500 + 10, 30f, 80f, 0.07f, rc[0] * 13 + rc[1] + 1, 0.03f);
            }
            // weathering: lighter worn paint along the top of the side, grime toward the bottom
            for (int y = 0; y < 384; y++)
                for (int x = 0; x < 1024; x++)
                {
                    float t = y / 384f, n = Noise.Fbm(x / 70f, y / 30f, 51);
                    if (t > 0.72f) im.Mul(x, y, 1f - (t - 0.72f) * 0.55f * (0.6f + 0.8f * n));
                    if (t < 0.05f) im.Blend(x, y, 0.55f, 0.58f, 0.62f, (0.05f - t) * 6f * n);
                }
            Grade(im, 0, 0, 1024, 1024, 0.72f, 0.88f, 0.07f);
            return im;
        }

        // ================================================================ interior atlas

        /// <summary>
        /// Wood painted the way the game's own wood is (studied from its wall, floor and furniture textures): planks of a few muted
        /// colours side by side (browns, olive, a cool slate board now and then), each with soft dark edges and a dark gap between
        /// them, the "grain" made of long brush strokes along the plank (lighter, darker, cool blue-grey), staggered butt joints, and
        /// fine grit. 'width' is the plank width in pixels, 'vertical' the planks run along y, 'cool' how much blue-grey is in it.
        /// </summary>
        static void TldWood(Img im, int x0, int y0, int x1, int y1, int width, bool vertical, string[] pal, int seed, float cool, bool staggered = true, int gap = 4)
        {
            int len = vertical ? y1 - y0 : x1 - x0;
            var pr = new float[pal.Length]; var pg = new float[pal.Length]; var pb = new float[pal.Length];
            for (int i = 0; i < pal.Length; i++) Col(pal[i], out pr[i], out pg[i], out pb[i]);
            // 1) planks: colour per plank piece, streaky value along the plank, soft dark edges, gaps and joints
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int a = vertical ? x - x0 : y - y0, l = vertical ? y - y0 : x - x0;
                    int board = a / width, inB = a % width;
                    float off = Noise.Hash(board, 7, seed) * len;
                    float segLen = staggered ? len * (0.45f + 0.7f * Noise.Hash(board, 8, seed)) : len * 4f;
                    int seg = (int)((l + off) / segLen);
                    float inSeg = (l + off) - seg * segLen;
                    int ci = (int)(Noise.Hash(board * 31 + seg, 9, seed) * pal.Length) % pal.Length;
                    float tone = 0.86f + 0.24f * Noise.Hash(board * 31 + seg, 10, seed);
                    float r = pr[ci] * tone, g = pg[ci] * tone, b = pb[ci] * tone;
                    // the streaks: fine across, long along
                    float st = Noise.Fbm(a / 5f, l / 140f, seed + 1, 4);
                    float st2 = Noise.Value(a / 2.2f, l / 40f, seed + 2);
                    float v = 0.80f + 0.34f * st + 0.08f * (st2 - 0.5f);
                    // soft darker edges, a little light in the middle of the plank
                    float d = Math.Min(inB, width - 1 - inB);
                    v *= 1f - 0.34f * (float)Math.Exp(-d / (width * 0.13f)) + 0.05f * (float)Math.Sin(Math.PI * inB / width);
                    r *= v; g *= v; b *= v;
                    // gap between planks (ragged) and butt joints
                    float gw = gap + (Noise.Value(l / 18f, board, seed + 3) - 0.5f) * 2.4f;
                    bool dark = inB < gw || (staggered && (inSeg < 2.2f + Noise.Value(a / 4f, seg, seed + 4) * 1.5f));
                    if (dark) { r = 0.075f; g = 0.07f; b = 0.075f; }
                    im.Set(x, y, r, g, b);
                }
            // 2) long brush strokes along the planks (the grain): lighter, darker or cool blue-grey, using the TLD brush tip
            int nb = ((vertical ? x1 - x0 : y1 - y0) + width - 1) / width;
            int strokes = (int)((x1 - x0) * (y1 - y0) / 900f);
            for (int i = 0; i < strokes; i++)
            {
                int board = (int)(Noise.Hash(i, 20, seed) * nb);
                float across = board * width + gap + 1 + Noise.Hash(i, 21, seed) * (width - gap - 2);
                float along = Noise.Hash(i, 22, seed) * len;
                float sl = 90f + 260f * Noise.Hash(i, 23, seed) * Noise.Hash(i, 24, seed);
                float sw = 2f + (width - gap) * 0.45f * Noise.Hash(i, 25, seed);
                float kind = Noise.Hash(i, 26, seed);
                int mode; float k, tr = 0f, tg = 0f, tb = 0f;
                if (kind < cool) { mode = 0; tr = 0.30f; tg = 0.33f; tb = 0.40f; k = 0.38f; }        // cool blue-grey
                else if (kind < cool + (1f - cool) * 0.5f) { mode = 1; k = 0.30f; }                    // darker
                else { mode = 2; k = 0.22f; }                                                        // lighter
                int a0 = Math.Max(board * width + gap, (int)(across - sw)), a1 = Math.Min((board + 1) * width - 1, (int)(across + sw) + 1);
                int l0 = Math.Max(0, (int)(along - sl * 0.5f)), l1 = Math.Min(len, (int)(along + sl * 0.5f));
                for (int aa = a0; aa < a1; aa++)
                    for (int ll = l0; ll < l1; ll++)
                    {
                        int x = vertical ? x0 + aa : x0 + ll, y = vertical ? y0 + ll : y0 + aa;
                        if (x >= x1 || y >= y1) continue;
                        float u = (ll - (along - sl * 0.5f)) / sl, vv = (aa - (across - sw)) / (2f * sw);
                        float tip = TipAt(0.5f + (vv - 0.5f) * 0.9f, u);                                 // the tip stretched along the plank
                        float taper = (float)Math.Sin(Math.PI * Math.Clamp(u, 0f, 1f));
                        float al = tip * taper * k;
                        if (al <= 0.005f) continue;
                        int p = (y * im.W + x) * 4;
                        if (im.p[p] < 0.09f && im.p[p + 1] < 0.09f) continue;                           // never over a gap
                        if (mode == 1) { float f = 1f - al; im.p[p] *= f; im.p[p + 1] *= f; im.p[p + 2] *= f; }
                        else if (mode == 2) { float f = 1f + al * 0.8f; im.p[p] = Math.Min(1f, im.p[p] * f); im.p[p + 1] = Math.Min(1f, im.p[p + 1] * f); im.p[p + 2] = Math.Min(1f, im.p[p + 2] * f); }
                        else { im.p[p] += (tr - im.p[p]) * al; im.p[p + 1] += (tg - im.p[p + 1]) * al; im.p[p + 2] += (tb - im.p[p + 2]) * al; }
                    }
            }
            // 3) grit: little clusters of dark specks, a few light ones
            int clusters = (int)((x1 - x0) * (y1 - y0) / 6000f);
            for (int c = 0; c < clusters; c++)
            {
                float cx = x0 + Noise.Hash(c, 30, seed) * (x1 - x0), cy = y0 + Noise.Hash(c, 31, seed) * (y1 - y0);
                int n = 3 + (int)(Noise.Hash(c, 32, seed) * 12);
                bool light = Noise.Hash(c, 33, seed) > 0.8f;
                for (int s = 0; s < n; s++)
                {
                    int sx = (int)(cx + (Noise.Hash(c * 50 + s, 34, seed) - 0.5f) * 24f), sy = (int)(cy + (Noise.Hash(c * 50 + s, 35, seed) - 0.5f) * 24f);
                    if (sx < x0 || sy < y0 || sx >= x1 || sy >= y1) continue;
                    float rr = 0.5f + Noise.Hash(c * 50 + s, 36, seed) * 1.1f;
                    if (light) im.Disc(sx, sy, rr, 0.62f, 0.60f, 0.58f, 0.5f); else im.Disc(sx, sy, rr, 0.12f, 0.10f, 0.09f, 0.7f);
                }
            }
        }

        /// <summary>
        /// One window pane the way the game paints its glass: frost all around the edge (light, blotchy), a clearer middle with a
        /// ragged, angular edge, painterly variation, snow piled at the bottom, little specks and a few angular light chips.
        /// 'inside' = seen from inside (bright frosted white, grey-blue middle, dark hills); outside = dark blue middle, grey-blue frost.
        /// </summary>
        static void PaintPane(Img im, int x0, int y0, int x1, int y1, bool inside, int seed)
        {
            int w = x1 - x0, h = y1 - y0;
            // the clear middle is bounded by four jagged, straight-segment lines (angular like the game's glass): inset per side
            const int K = 7;
            var ins = new float[4, K + 1];
            for (int s = 0; s < 4; s++) for (int k = 0; k <= K; k++) ins[s, k] = inside ? 0.09f + 0.11f * Noise.Hash(s * 31 + k, 50, seed) : 0.05f + 0.08f * Noise.Hash(s * 31 + k, 50, seed);
            System.Func<int, float, float> Inset = (s, q) => { float f = Math.Clamp(q, 0f, 1f) * K; int k = Math.Min(K - 1, (int)f); float t = f - k; return ins[s, k] + (ins[s, k + 1] - ins[s, k]) * t; };
            float fr, fg, fb, cr, cg, cb, sr, sg, sbl;
            if (inside) { fr = 0.86f; fg = 0.90f; fb = 0.93f; cr = 0.60f; cg = 0.67f; cb = 0.75f; sr = 0.50f; sg = 0.57f; sbl = 0.66f; }
            else { fr = 0.50f; fg = 0.58f; fb = 0.66f; cr = 0.16f; cg = 0.22f; cb = 0.30f; sr = 0.55f; sg = 0.63f; sbl = 0.71f; }
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = (x - x0 + 0.5f) / w, v = (y - y0 + 0.5f) / h;          // v = 0 at the top
                    // signed distance into the clear middle (negative: in the frost)
                    float d = Math.Min(Math.Min(u - Inset(0, v), 1f - Inset(1, v) - u), Math.Min(v - Inset(2, u), 1f - Inset(3, u) - v));
                    d += 0.012f * (Noise.Value(u * 40f, v * 40f, seed + 1) - 0.5f);                 // a slightly feathered edge
                    float clear = Math.Clamp(d / 0.008f + 0.5f, 0f, 1f);
                    float halo = Math.Clamp(1f + d / 0.10f, 0f, 1f) * (1f - clear);     // the frost darkens a bit toward the middle
                    float n = Noise.Fbm(u * 4f, v * 4f, seed + 2, 4), n2 = Noise.Fbm(u * 12f, v * 12f, seed + 3, 3);
                    // frost
                    float fv = 0.92f + 0.16f * n + 0.06f * (n2 - 0.5f);
                    float r = fr * fv, g = fg * fv, b = fb * fv;
                    if (halo > 0f) { float k = halo * 0.22f; r -= (r - cr) * k; g -= (g - cg) * k; b -= (b - cb) * k; }
                    // the clear middle: painterly
                    float cv = 0.86f + 0.30f * n + 0.10f * (n2 - 0.5f);
                    float mr = cr * cv, mg = cg * cv, mb = cb * cv;
                    // snow / hills at the bottom of the clear part
                    float hill = (inside ? 0.70f : 0.76f) + 0.07f * (float)Math.Sin(u * 5.3f + seed) + 0.06f * (Noise.Value(u * 3f, 0.5f, seed + 4) - 0.5f) * 2f;
                    if (v > hill) { float hv = 0.92f + 0.12f * n; mr = sr * hv; mg = sg * hv; mb = sbl * hv; }
                    r += (mr - r) * clear; g += (mg - g) * clear; b += (mb - b) * clear;
                    im.Set(x, y, r, g, b);
                }
            // specks in the clear part and a few angular light chips
            int specks = w * h / 1400;
            for (int i = 0; i < specks; i++)
            {
                float sx = x0 + w * (0.15f + 0.7f * Noise.Hash(i, 40, seed)), sy = y0 + h * (0.15f + 0.7f * Noise.Hash(i, 41, seed));
                im.Disc(sx, sy, 0.6f + 1.0f * Noise.Hash(i, 42, seed), fr, fg, fb, 0.75f);
            }
            int chips = 2 + (int)(Noise.Hash(1, 43, seed) * 3);
            for (int i = 0; i < chips; i++)
            {
                float cx = x0 + w * (0.18f + 0.64f * Noise.Hash(i, 44, seed)), cy = y0 + h * (0.18f + 0.64f * Noise.Hash(i, 45, seed));
                float s = Math.Max(2.5f, Math.Min(w, h) * (0.025f + 0.03f * Noise.Hash(i, 46, seed)));
                float ang = Noise.Hash(i, 47, seed) * 3.14f, ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                for (int yy = (int)(cy - s * 1.5f); yy <= (int)(cy + s * 1.5f); yy++)
                    for (int xx = (int)(cx - s * 1.5f); xx <= (int)(cx + s * 1.5f); xx++)
                    {
                        float dx = xx - cx, dy = yy - cy, a = dx * ca + dy * sa, bb = -dx * sa + dy * ca;
                        if (Math.Abs(a) + Math.Abs(bb) * 1.4f < s) im.Blend(xx, yy, fr * 1.03f, fg * 1.03f, fb * 1.03f, 0.85f);
                    }
            }
        }

        /// <summary>Wooden boards with grain. 'vertical' = boards run along y.</summary>
        static void Boards(Img im, int x0, int y0, int x1, int y1, string hex, int width, bool vertical, int seed, float contrast)
        {
            Col(hex, out float r, out float g, out float b);
            int len = vertical ? y1 - y0 : x1 - x0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int a = vertical ? x - x0 : y - y0;      // across the boards
                    int l = vertical ? y - y0 : x - x0;      // along
                    int board = a / width;
                    float tone = 0.88f + 0.24f * Noise.Hash(board, 0, seed);
                    int joint = (int)(Noise.Hash(board, 1, seed) * len);
                    float grain = Noise.Value(a * 0.9f + Noise.Value(l / 40f, board, seed) * 6f, l / 60f, seed + 2);
                    float rings = 0.5f + 0.5f * (float)Math.Sin((a + Noise.Fbm(a / 8f, l / 80f, seed + 4) * 30f) * 0.9f);
                    float f = tone * (0.9f + 0.12f * grain * contrast + 0.08f * rings * contrast);
                    int inB = a % width;
                    if (inB == 0) f *= 0.45f; else if (inB == 1) f *= 0.75f; else if (inB == width - 1) f *= 0.88f;
                    if (Math.Abs(l - joint) < 2) f *= 0.55f;
                    // knots
                    float kx = Noise.Hash(board, 2, seed) * width, ky = Noise.Hash(board, 3, seed) * len;
                    float dk = (float)Math.Sqrt((inB - kx) * (inB - kx) * 4f + (l - ky) * (l - ky));
                    if (dk < 9f && Noise.Hash(board, 4, seed) > 0.55f) f *= 0.6f + 0.04f * dk;
                    im.Set(x, y, r * f, g * f, b * f);
                }
        }

        static void Fabric(Img im, int x0, int y0, int x1, int y1, string hex, int seed)
        {
            Col(hex, out float r, out float g, out float b);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float weave = ((x + y) % 4 < 2 ? 1.04f : 0.95f) * (0.92f + 0.16f * Noise.Hash(x, y, seed));
                    float n = 0.9f + 0.2f * Noise.Fbm(x / 20f, y / 20f, seed + 1);
                    im.Set(x, y, r * weave * n, g * weave * n, b * weave * n);
                }
        }

        static void Frame(Img im, int x0, int y0, int x1, int y1, int w, float f)
        {
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                    if (x < x0 + w || x >= x1 - w || y < y0 + w || y >= y1 - w) im.Mul(x, y, f);
        }

        public static Img Interior()
        {
            var im = new Img(1024, 1024);
            // floor: long boards running along the motorhome
            Boards(im, 0, 0, 512, 512, "5c4532", 32, true, 21, 0.7f);
            // walls: honey pine, tongue and groove
            Boards(im, 512, 0, 1024, 512, "8a7459", 24, true, 22, 0.5f);
            // ceiling: painted at the end (grey-washed planks in the game's way)
            // cupboard door: frame and a lighter panel, knob
            Boards(im, 256, 512, 512, 768, "8a5a32", 256, true, 24, 1f);
            Frame(im, 256, 512, 512, 768, 26, 0.72f);
            Frame(im, 282, 538, 486, 742, 4, 1.25f);
            im.Disc(468, 640, 8, 0.75f, 0.58f, 0.25f); im.Disc(466, 638, 3, 1f, 0.9f, 0.6f);
            // counter: cream laminate with speckles
            Base(im, 512, 512, 640, 640, "e3dccb", 0.04f, 10f, 25);
            for (int i = 0; i < 400; i++) im.Set(512 + (int)(Noise.Hash(i, 0, 26) * 128), 512 + (int)(Noise.Hash(i, 1, 26) * 128), 0.5f, 0.45f, 0.4f);
            // metal
            for (int y = 512; y < 640; y++) for (int x = 640; x < 768; x++) { float n = 0.62f + 0.08f * Noise.Value(x / 50f, y / 1.2f, 27); im.Set(x, y, n, n, n * 1.03f); }
            // cooktop: dark enamel, two burners
            Base(im, 640, 640, 768, 768, "1c1c1e", 0.08f, 20f, 28);
            foreach (int cy in new[] { 672, 736 }) { im.Ring(704, cy, 22, 4, 0.45f, 0.45f, 0.45f); im.Ring(704, cy, 12, 3, 0.35f, 0.35f, 0.35f); im.Disc(704, cy, 5, 0.25f, 0.25f, 0.25f); }
            // pillow / mattress canvas
            Fabric(im, 512, 640, 640, 768, "ddd6c6", 29);
            // wool blanket: red and black buffalo plaid with a cream stripe
            for (int y = 512; y < 768; y++)
                for (int x = 768; x < 1024; x++)
                {
                    bool bx = ((x - 768) / 32) % 2 == 0, by = ((y - 512) / 32) % 2 == 0;
                    float r, g, b;
                    if (bx && by) { r = 0.10f; g = 0.07f; b = 0.07f; }
                    else if (bx || by) { r = 0.45f; g = 0.08f; b = 0.07f; }
                    else { r = 0.68f; g = 0.12f; b = 0.10f; }
                    if ((y - 512) % 128 > 120) { r = 0.85f; g = 0.78f; b = 0.62f; }
                    float fz = 0.85f + 0.25f * Noise.Fbm(x / 6f, y / 6f, 30, 3);
                    im.Set(x, y, r * fz, g * fz, b * fz);
                }
            // rug: braided bands
            for (int y = 768; y < 1024; y++)
                for (int x = 0; x < 256; x++)
                {
                    int d = Math.Min(Math.Min(x, 255 - x), Math.Min(y - 768, 1023 - y));
                    int band = d / 12;
                    string[] pal = { "5a3a28", "8c6a3c", "3f4a3a", "a0522d", "6b5b45", "7a3b2e" };
                    Col(pal[band % pal.Length], out float r, out float g, out float b);
                    float br = (((x + y) / 3) % 2 == 0 ? 1.08f : 0.92f) * (0.9f + 0.2f * Noise.Hash(x / 2, y / 2, 31));
                    im.Set(x, y, r * br, g * br, b * br);
                }
            // cushion tweed
            Fabric(im, 256, 768, 512, 896, "4f5a3c", 32);
            // trim wood
            Boards(im, 256, 896, 512, 1024, "654a35", 128, false, 33, 0.7f);
            // door: boards with two raised panels
            Boards(im, 512, 768, 768, 1024, "6d523a", 256, true, 34, 0.7f);
            Frame(im, 512, 768, 768, 1024, 18, 0.72f);
            Frame(im, 548, 900, 732, 1000, 6, 0.8f);
            Frame(im, 548, 800, 732, 890, 6, 0.8f);
            // cast iron
            Base(im, 768, 768, 896, 896, "1d1d1f", 0.25f, 6f, 35);
            // dark walnut
            Boards(im, 896, 768, 1024, 896, "40302a", 128, false, 36, 0.7f);
            // brass
            for (int y = 896; y < 1024; y++) for (int x = 768; x < 896; x++) { float n = 0.85f + 0.2f * Noise.Fbm(x / 10f, y / 10f, 37); im.Set(x, y, 0.72f * n, 0.55f * n, 0.22f * n); }
            // hammered copper heat shield
            for (int y = 896; y < 1024; y++)
                for (int x = 896; x < 1024; x++)
                {
                    float d = Noise.Value(x / 7f, y / 7f, 38);
                    float n = 0.75f + 0.45f * d;
                    im.Set(x, y, 0.70f * n, 0.40f * n, 0.22f * n);
                }

            // hand-painted look on the boards (floor, walls, ceiling, trims, door), then the game's muted, slightly warm interior grade
            foreach (var rc in new[] { new[] { 0, 0, 512, 512 }, new[] { 512, 0, 1024, 512 }, new[] { 0, 512, 256, 768 }, new[] { 256, 896, 512, 1024 },
                                        new[] { 512, 768, 768, 1024 }, new[] { 896, 768, 1024, 896 } })
            {
                int area = (rc[2] - rc[0]) * (rc[3] - rc[1]);
                Dabs(im, rc[0], rc[1], rc[2], rc[3], area / 9000 + 6, 80f, 200f, 0.12f, rc[0] * 5 + rc[1] + 7, 0.05f);
                Dabs(im, rc[0], rc[1], rc[2], rc[3], area / 2500 + 10, 25f, 70f, 0.08f, rc[0] * 11 + rc[1] + 8, 0.04f);
            }
            Grade(im, 0, 0, 1024, 1024, 0.68f, 0.85f, 0.05f, 0.47f, 0.45f, 0.42f);

            // ceiling: grey-washed planks painted like the game's wood (kept from 1.3.2)
            TldWood(im, 0, 512, 256, 768, 22, true, new[] { "8c877f", "837f79", "7b7a7a", "88827a" }, 23, 0.20f, false, 3);
            Grade(im, 0, 512, 256, 768, 0.85f, 0.92f, 0.04f, 0.47f, 0.45f, 0.42f);

            // window frames (weathered grey-brown wood) and sashes / muntins (dark red-brown paint), like the game's houses
            TldWood(im, 256, 512, 512, 768, 256, false, new[] { "6d6359", "655b52", "5f584f" }, 81, 0.30f, false, 0);
            TldWood(im, 512, 512, 640, 640, 128, false, new[] { "4d2c2e", "472a2b", "51302f" }, 82, 0.12f, false, 0);
            Grade(im, 256, 512, 640, 768, 0.9f, 0.95f, 0.03f, 0.47f, 0.45f, 0.42f);
            return im;
        }

        // ================================================================ light atlas (windows, fire, lamp)

        public static Img Lights()
        {
            var im = new Img(256, 256);
            // one window pane seen from inside: bright frost, a clearer grey-blue middle, dark snowy hills (the game's frosted glass)
            PaintPane(im, 0, 0, 256, 256, true, 90);
            return im;
        }

        // ================================================================ box of nails (256 x 256)

        /// <summary>A nail lying along x: shaft from (x0, y) to (x0 + len, y), flat head at x0, point at the end.</summary>
        static void Nail(Img im, float x0, float y, float len, float w)
        {
            for (int x = (int)x0; x < (int)(x0 + len); x++)
            {
                float t = (x - x0) / len;
                float half = t > 0.85f ? w * 0.5f * (1f - t) / 0.15f : w * 0.5f;
                for (int yy = (int)(y - w); yy <= (int)(y + w); yy++)
                {
                    float d = Math.Abs(yy + 0.5f - y);
                    float c = Math.Clamp(half - d + 0.5f, 0f, 1f);
                    float shine = 0.55f + 0.30f * (1f - Math.Abs((yy + 0.5f - y) / Math.Max(0.5f, half)));
                    if (c > 0f) im.Blend(x, yy, shine * 0.78f, shine * 0.80f, shine * 0.84f, c);
                }
            }
            for (int yy = (int)(y - w * 1.6f); yy <= (int)(y + w * 1.6f); yy++)
                for (int x = (int)x0 - 2; x <= (int)x0 + 1; x++) im.Blend(x, yy, 0.42f, 0.44f, 0.47f, 1f);
        }

        public static Img Nails()
        {
            var im = new Img(256, 256);
            // cardboard everywhere, a bit worn
            Base(im, 0, 0, 256, 256, "a77d4f", 0.10f, 18f, 60);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) if ((x / 3) % 2 == 0 && y >= 128) im.Mul(x, y, 0.97f);
            // label (top): red band, white field with three big nails, a black border
            im.Rect(8, 8, 248, 120, 0.93f, 0.91f, 0.84f);
            im.Rect(8, 8, 248, 34, 0.72f, 0.10f, 0.08f);
            im.Rect(8, 94, 248, 120, 0.72f, 0.10f, 0.08f);
            for (int k = 0; k < 3; k++) Nail(im, 40 + k * 8, 50 + k * 14, 170, 4.5f);
            // "100" in dots on the band, as a size mark
            for (int k = 0; k < 3; k++) im.Ring(196 + k * 16, 21, 5, 2.5f, 0.95f, 0.92f, 0.85f);
            im.Rect(178, 14, 181, 28, 0.95f, 0.92f, 0.85f);
            // borders
            im.Rect(8, 8, 248, 10, 0.1f, 0.1f, 0.1f); im.Rect(8, 118, 248, 120, 0.1f, 0.1f, 0.1f);
            im.Rect(8, 8, 10, 120, 0.1f, 0.1f, 0.1f); im.Rect(246, 8, 248, 120, 0.1f, 0.1f, 0.1f);
            // end: a small nail drawing on cardboard
            im.Rect(140, 150, 244, 236, 0.90f, 0.88f, 0.80f);
            Nail(im, 150, 193, 84, 3.5f);
            im.Rect(140, 150, 244, 160, 0.72f, 0.10f, 0.08f);
            // side: tape strip
            im.Rect(0, 186, 128, 198, 0.80f, 0.70f, 0.48f, 0.8f);
            return im;
        }
    }
}
