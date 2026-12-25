using System;

namespace CamperTool
{
    /// <summary>
    /// The bus motorhome's own atlas (camper_bus.png; the rectangles are the B_ ones of CamperGeo.cs): sheet metal painted long ago in
    /// two colours, linoleum, a rubber aisle, bars, and plaid curtains. Same brush and same muted grade as the other rooms.
    /// </summary>
    internal static partial class TexGen
    {
        static float N(float x, float y, int s) { return Noise.Value(x, y, s); }

        /// <summary>A rivet: a small dome with its light above and its shadow below.</summary>
        static void Rivet(Img im, float x, float y, float rad)
        {
            im.Disc(x + 0.6f, y + 1.1f, rad + 0.9f, 0.10f, 0.11f, 0.10f, 0.45f);
            im.Get((int)x, (int)y, out float r, out float g, out float b, out float a);
            im.Disc(x, y, rad, r * 0.98f, g * 0.98f, b * 0.98f, 1f);
            im.Disc(x - rad * 0.25f, y - rad * 0.35f, rad * 0.55f, Math.Min(1f, r * 1.25f), Math.Min(1f, g * 1.25f), Math.Min(1f, b * 1.25f), 0.75f);
        }

        /// <summary>A seam between two sheets, down a column or along a row: a dark joint and a pale edge beside it.</summary>
        static void Seam(Img im, int x0, int y0, int x1, int y1, bool down)
        {
            for (int k = down ? y0 : x0; k < (down ? y1 : x1); k++)
            {
                int x = down ? x0 : k, y = down ? k : y0;
                im.Mul(x, y, 0.52f); im.Mul(down ? x + 1 : x, down ? y : y + 1, 0.74f);
                im.Mul(down ? x + 2 : x, down ? y : y + 2, 1.14f); im.Mul(down ? x - 1 : x, down ? y : y - 1, 1.06f);
            }
        }

        /// <summary>Where paint is gone: rusty steel with a pale broken rim. 'amount' 0..1 per pixel comes from 'how'.</summary>
        static void Worn(Img im, int x0, int y0, int x1, int y1, int seed, Func<float, float, float> how)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float h = how((x - x0) / (float)(x1 - x0), (y - y0) / (float)(y1 - y0));
                    if (h <= 0f) continue;
                    float n = Noise.Fbm(x / 17f, y / 13f, seed, 4) * 0.72f + Noise.Fbm(x / 4.5f, y / 4.5f, seed + 1, 3) * 0.28f;
                    float cut = 0.86f - 0.42f * h, d = n - cut;
                    if (d > 0f)
                    {
                        float t = Noise.Fbm(x / 7f, y / 9f, seed + 2, 3);
                        im.Blend(x, y, 0.23f + 0.15f * t, 0.145f + 0.075f * t, 0.10f + 0.03f * t, Math.Min(1f, d * 22f));
                    }
                    else if (d > -0.022f) im.Mul(x, y, 1.13f);
                }
        }

        /// <summary>Dark runs of dirty water that come down from a row.</summary>
        static void Runs(Img im, int x0, int y0, int x1, int y1, int count, int seed, float k, float r = 0.26f, float g = 0.20f, float b = 0.14f)
        {
            for (int i = 0; i < count; i++)
            {
                float x = x0 + Noise.Hash(i, 1, seed) * (x1 - x0), len = (y1 - y0) * (0.18f + 0.75f * Noise.Hash(i, 2, seed) * Noise.Hash(i, 3, seed)), w = 1.2f + 4.5f * Noise.Hash(i, 4, seed);
                for (int y = y0; y < y0 + len && y < y1; y++)
                {
                    float t = (y - y0) / len, cx = x + (N(y / 24f, i, seed + 5) - 0.5f) * 5f, ww = w * (1f - 0.55f * t);
                    for (int px = (int)(cx - ww - 1); px <= cx + ww + 1; px++)
                    {
                        if (px < x0 || px >= x1) continue;
                        float c = Math.Clamp(1f - Math.Abs(px + 0.5f - cx) / ww, 0f, 1f);
                        im.Blend(px, y, r, g, b, c * k * (1f - t) * (0.6f + 0.4f * N(px / 2f, y / 9f, seed + 6)));
                    }
                }
            }
        }

        static void Scratches(Img im, int x0, int y0, int x1, int y1, int count, int seed, float light, float k)
        {
            for (int i = 0; i < count; i++)
            {
                float x = x0 + Noise.Hash(i, 1, seed) * (x1 - x0), y = y0 + Noise.Hash(i, 2, seed) * (y1 - y0), a = (Noise.Hash(i, 3, seed) - 0.5f) * 1.1f, len = 8f + 60f * Noise.Hash(i, 4, seed) * Noise.Hash(i, 5, seed);
                bool dark = Noise.Hash(i, 6, seed) > 0.6f;
                for (float t = 0f; t < len; t += 0.7f)
                {
                    int px = (int)(x + Math.Cos(a) * t), py = (int)(y + Math.Sin(a) * t);
                    if (px < x0 || py < y0 || px >= x1 || py >= y1) continue;
                    float f = (float)Math.Sin(Math.PI * t / len) * k;
                    if (dark) im.Blend(px, py, 0.12f, 0.11f, 0.10f, f); else im.Blend(px, py, light, light * 0.97f, light * 0.88f, f);
                }
            }
        }

        /// <summary>A bay of the lower half: two green sheets, riveted, rusty along the floor. 'grille': with the heater's grille.</summary>
        static void LowerBay(Img im, int x0, int y0, int x1, int y1, int seed, bool grille)
        {
            Base(im, x0, y0, x1, y1, "52655a", 0.10f, 46f, seed);
            Dabs(im, x0, y0, x1, y1, 46, 60f, 170f, 0.15f, seed + 1, 0.05f);
            Dabs(im, x0, y0, x1, y1, 150, 16f, 60f, 0.10f, seed + 2, 0.04f);
            int h = y1 - y0, mid = (x0 + x1) / 2;
            for (int y = y0; y < y1; y++)
            {
                float t = (y - y0) / (float)h;
                for (int x = x0; x < x1; x++) im.Mul(x, y, 1.05f - 0.20f * t * t);
            }
            Seam(im, mid, y0, mid, y1, true);
            Seam(im, x0, y0 + 24, x1, y0 + 24, false);
            for (int x = x0 + 14; x < x1; x += 28) Rivet(im, x, y0 + 32, 2.5f);
            for (int y = y0 + 50; y < y1 - 26; y += 28) { Rivet(im, mid - 8, y, 2.5f); Rivet(im, mid + 10, y, 2.5f); }
            for (int x = x0 + 14; x < x1; x += 28) Rivet(im, x, y1 - 38, 2.5f);
            // where the seats were bolted to the wall: a row of filled holes with their rust
            foreach (float u in new[] { 0.14f, 0.36f, 0.64f, 0.86f })
            {
                float cx = x0 + u * (x1 - x0), cy = y0 + h * 0.56f;
                im.Disc(cx, cy, 6.5f, 0.24f, 0.20f, 0.17f, 0.55f); im.Disc(cx, cy, 3.6f, 0.10f, 0.09f, 0.08f, 0.9f);
            }
            if (grille)
            {
                int gx0 = x0 + 58, gx1 = x0 + 200, gy0 = y0 + 116, gy1 = y0 + 200;
                im.Rect(gx0 - 9, gy0 - 9, gx1 + 9, gy1 + 9, 0.255f, 0.30f, 0.275f, 0.92f);
                for (int x = gx0 - 9; x < gx1 + 9; x++) { im.Mul(x, gy0 - 9, 1.3f); im.Mul(x, gy1 + 8, 0.55f); }
                for (int y = gy0 - 9; y < gy1 + 9; y++) { im.Mul(gx0 - 9, y, 1.2f); im.Mul(gx1 + 8, y, 0.6f); }
                for (int y = gy0; y < gy1; y += 12)
                {
                    im.Rect(gx0, y, gx1, y + 7, 0.055f, 0.06f, 0.06f, 0.95f);
                    for (int x = gx0; x < gx1; x++) im.Mul(x, y + 7, 1.35f);
                }
                foreach (int cx in new[] { gx0 - 4, gx1 + 4 }) foreach (int cy in new[] { gy0 - 4, gy1 + 4 }) Rivet(im, cx, cy, 2.2f);
            }
            Runs(im, x0, y0 + 26, x1, y1, 22, seed + 7, 0.34f);
            Worn(im, x0, y0, x1, y1, seed + 8, (u, v) => Math.Max(v > 0.62f ? (v - 0.62f) * 2.7f : 0f, 0.20f + 0.10f * (float)Math.Sin(u * 9f + seed)));
            Scratches(im, x0, y0 + 40, x1, y1 - 20, 70, seed + 9, 0.52f, 0.5f);
        }

        /// <summary>The cream sheets, from the strip to the ceiling: a cover strip with rivets above the windows, runs of dirty water, soot at the top.</summary>
        static void UpperSheets(Img im, int x0, int y0, int x1, int y1, int seed)
        {
            Base(im, x0, y0, x1, y1, "a29b86", 0.07f, 70f, seed);
            Dabs(im, x0, y0, x1, y1, 70, 80f, 220f, 0.10f, seed + 1, 0.05f);
            Dabs(im, x0, y0, x1, y1, 260, 20f, 70f, 0.065f, seed + 2, 0.04f);
            int h = y1 - y0;
            for (int y = y0; y < y1; y++)
            {
                float v = 1f - (y - y0) / (float)h;                       // 0 at the strip, 1 at 1.8 m above it
                float soot = Math.Clamp((v - 0.55f) / 0.45f, 0f, 1f);
                for (int x = x0; x < x1; x++)
                {
                    float n = Noise.Fbm(x / 46f, y / 30f, seed + 3, 4);
                    im.Mul(x, y, 1f - 0.26f * soot * (0.45f + n));
                    im.Blend(x, y, 0.44f, 0.37f, 0.25f, soot * 0.20f * n);
                    if (v < 0.10f) im.Mul(x, y, 0.86f + 1.4f * v);        // dirt lies on the strip
                }
            }
            int band = y1 - (int)(h * (1.99f - 0.88f) / 1.8f);           // 1.99 m above the floor
            Seam(im, x0, band, x1, band, false); Seam(im, x0, band - 26, x1, band - 26, false);
            for (int y = band - 24; y < band; y++) for (int x = x0; x < x1; x++) im.Mul(x, y, 1.05f);
            for (int x = x0 + 14; x < x1; x += 28) Rivet(im, x, band - 12, 2.6f);
            int mid = (x0 + x1) / 2;
            Seam(im, mid, y0, mid, band - 26, true);
            Seam(im, mid, band + 3, mid, y1, true);
            for (int y = band + 26; y < y1; y += 28) { Rivet(im, mid - 8, y, 2.4f); Rivet(im, mid + 10, y, 2.4f); }
            Runs(im, x0, band + 2, x1, y1, 34, seed + 5, 0.30f, 0.33f, 0.25f, 0.16f);
            Runs(im, x0, y0, x1, band - 26, 14, seed + 6, 0.24f, 0.30f, 0.24f, 0.17f);
            Worn(im, x0, y0, x1, y1, seed + 7, (u, v) => Math.Max(0.10f, v > 0.93f ? (v - 0.93f) * 9f : 0f));
            Scratches(im, x0, y0 + h / 2, x1, y1, 60, seed + 8, 0.74f, 0.35f);
        }

        static void Linoleum(Img im, int x0, int y0, int x1, int y1, int seed)
        {
            const int Nx = 4, Ny = 6;
            float tw = (x1 - x0) / (float)Nx, th = (y1 - y0) / (float)Ny;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float fx = (x - x0) / tw, fy = (y - y0) / th;
                    int i = (int)fx, j = (int)fy;
                    float ex = Math.Min(fx - i, i + 1 - fx) * tw, ey = Math.Min(fy - j, j + 1 - fy) * th, e = Math.Min(ex, ey);
                    bool pale = (i + j) % 2 == 0;
                    float tone = 0.93f + 0.14f * Noise.Hash(i, j, seed);
                    float r = pale ? 0.455f : 0.300f, g = pale ? 0.425f : 0.285f, b = pale ? 0.355f : 0.255f;
                    // the marbled look of old linoleum
                    float m = Noise.Fbm(x / 15f + 3f * N(x / 40f, y / 40f, seed + 1), y / 34f, seed + 2 + (pale ? 0 : 9), 4);
                    tone *= 0.84f + 0.32f * m;
                    if (e < 1.1f) tone *= 0.62f; else if (e < 3f) tone *= 0.90f;
                    im.Set(x, y, r * tone, g * tone, b * tone);
                }
            Dabs(im, x0, y0, x1, y1, 40, 50f, 150f, 0.13f, seed + 3, 0.04f);
            // worn where people stepped, dirty along the edges
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = (x - x0) / (float)(x1 - x0), edge = Math.Min(u, 1f - u);
                    float n = Noise.Fbm(x / 38f, y / 38f, seed + 4, 4);
                    if (edge < 0.10f) im.Mul(x, y, 0.74f + 2.6f * edge);
                    if (n > 0.58f) im.Blend(x, y, 0.33f, 0.31f, 0.27f, (n - 0.58f) * 2.6f);
                    float d = Noise.Fbm(x / 9f, y / 9f, seed + 5, 3);
                    if (d > 0.70f) im.Blend(x, y, 0.15f, 0.135f, 0.115f, (d - 0.70f) * 2.8f);
                }
            Scratches(im, x0, y0, x1, y1, 70, seed + 6, 0.55f, 0.35f);
        }

        static void RubberAisle(Img im, int x0, int y0, int x1, int y1, int seed)
        {
            int w = x1 - x0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int a = x - x0, near = Math.Min(a, w - 1 - a);
                    float n = Noise.Fbm(x / 30f, y / 42f, seed, 4);
                    if (near < 9)
                    {
                        // the aluminium edging
                        float v = 0.40f + 0.10f * N(x / 1.5f, y / 40f, seed + 1) + 0.07f * n;
                        if (near == 8) v *= 0.45f; else if (near == 0) v *= 0.7f; else if (near == 3 || near == 4) v *= 1.16f;
                        im.Set(x, y, v, v * 0.985f, v * 0.94f);
                        continue;
                    }
                    int rib = (a - 9) % 9;
                    float f = rib < 1 ? 0.55f : rib < 3 ? 0.85f : rib < 5 ? 1.25f : rib < 7 ? 1.08f : 0.8f;
                    float mid = 1f - Math.Abs(a - w * 0.5f) / (w * 0.5f);        // the middle is worn smooth and pale with dust
                    float wear = Math.Clamp(mid * 1.25f - 0.25f, 0f, 1f) * (0.55f + 0.7f * n);
                    f = f + (1.02f - f) * wear * 0.55f;
                    float c = (0.150f + 0.075f * wear) * f * (0.86f + 0.28f * n);
                    im.Set(x, y, c * 1.03f, c, c * 0.95f);
                }
            for (int y = y0 + 20; y < y1; y += 69) { Rivet(im, x0 + 4, y, 2.1f); Rivet(im, x1 - 5, y, 2.1f); }
            Dabs(im, x0 + 9, y0, x1 - 9, y1, 24, 40f, 120f, 0.16f, seed + 2, 0.03f);
            // dried mud
            for (int y = y0; y < y1; y++) for (int x = x0 + 9; x < x1 - 9; x++)
                {
                    float d = Noise.Fbm(x / 20f, y / 26f, seed + 3, 4);
                    if (d > 0.60f) im.Blend(x, y, 0.27f, 0.235f, 0.185f, Math.Min(0.6f, (d - 0.60f) * 3.6f));
                }
        }

        /// <summary>Metal along x: brushed, with a light edge above and a dark one below.</summary>
        static void MetalStrip(Img im, int x0, int y0, int x1, int y1, float tone, float r, float g, float b, float dirt, int seed)
        {
            int h = y1 - y0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float t = (y - y0) / (float)h, v = tone * (0.90f + 0.22f * N(x / 60f, y / 1.3f, seed) + 0.16f * (Noise.Fbm(x / 34f, y / 12f, seed + 1) - 0.5f));
                    if (t < 0.12f) v *= 1.18f; else if (t > 0.85f) v *= 0.66f;
                    float d = Noise.Fbm(x / 13f, y / 9f, seed + 2, 3);
                    im.Set(x, y, v * r, v * g, v * b);
                    if (d > 1f - dirt) im.Blend(x, y, 0.21f, 0.16f, 0.11f, (d - 1f + dirt) * 3f);
                }
        }

        static void Plaid(Img im, int x0, int y0, int x1, int y1, int seed)
        {
            const int P = 64;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int px = (x - x0) % P, py = (y - y0) % P;
                    // muted brick red, charcoal bands, a thin pale line: the thread of each band crosses over the other
                    float r = 0.40f, g = 0.155f, b = 0.125f;
                    bool bx = px < 26, by = py < 26, over = ((x + y) & 3) < 2;
                    if (bx && by) { r = 0.105f; g = 0.085f; b = 0.085f; }
                    else if (bx || by) { r = 0.225f; g = 0.105f; b = 0.095f; }
                    if (px >= 43 && px < 46 && over || py >= 43 && py < 46 && !over) { r = 0.60f; g = 0.53f; b = 0.40f; }
                    float f = (over ? 1.05f : 0.93f) * (0.88f + 0.24f * Noise.Hash(x, y, seed)) * (0.82f + 0.34f * Noise.Fbm(x / 30f, y / 46f, seed + 1));
                    float t = (y - y0) / (float)(y1 - y0);
                    if (t < 0.07f) f *= 0.62f + 5f * t;                          // the shade of the rod
                    if (t > 0.945f) f *= 0.80f; if (Math.Abs(t - 0.945f) < 0.006f) f *= 0.7f;     // hem
                    // daylight bleached the edge beside the window
                    im.Set(x, y, r * f, g * f, b * f);
                }
            Dabs(im, x0, y0, x1, y1, 40, 30f, 110f, 0.14f, seed + 2, 0.04f);
        }

        static void Copy(Img from, int sx0, int sy0, Img to, int x0, int y0, int w, int h)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { from.Get(sx0 + x, sy0 + y, out float r, out float g, out float b, out float a); to.Set(x0 + x, y0 + y, r, g, b); }
        }

        /// <summary>'inside': the picture of the other rooms, for the door and its wood (the same motorhome door).</summary>
        public static Img Bus(Img inside)
        {
            var im = new Img(1024, 1024);
            for (int i = 0; i < im.p.Length; i += 4) { im.p[i] = 0.2f; im.p[i + 1] = 0.2f; im.p[i + 2] = 0.2f; im.p[i + 3] = 1f; }
            LowerBay(im, 0, 0, 512, 256, 301, false);
            LowerBay(im, 512, 0, 1024, 256, 331, true);
            UpperSheets(im, 0, 256, 512, 768, 361);
            Linoleum(im, 512, 256, 800, 672, 391);
            RubberAisle(im, 800, 256, 1008, 672, 421);
            MetalStrip(im, 512, 672, 1008, 704, 0.50f, 1f, 0.985f, 0.94f, 0.30f, 451);     // the strip under the windows
            MetalStrip(im, 512, 704, 1008, 736, 0.34f, 1f, 0.99f, 0.96f, 0.36f, 461);      // bars
            // window frames: dark steel
            Base(im, 512, 736, 768, 864, "3a403d", 0.12f, 26f, 471);
            Dabs(im, 512, 736, 768, 864, 40, 20f, 80f, 0.16f, 472, 0.04f);
            Worn(im, 512, 736, 768, 864, 473, (u, v) => 0.20f);
            // the ribs: the green of the lower half, a shade darker, with their bolts (the picture goes from the floor, left, to the ceiling)
            Base(im, 512, 864, 768, 992, "46574e", 0.10f, 30f, 481);
            Dabs(im, 512, 864, 768, 992, 40, 20f, 90f, 0.14f, 482, 0.04f);
            Worn(im, 512, 864, 768, 992, 483, (u, v) => v > 0.86f ? 0.62f : 0.20f);
            for (int y = 878; y < 992; y += 16) Rivet(im, 640, y, 1.0f);
            Plaid(im, 768, 736, 1024, 992, 491);
            Base(im, 448, 896, 512, 960, "1b1c1c", 0.16f, 9f, 501);
            Base(im, 384, 960, 512, 1024, "8a7430", 0.12f, 14f, 511);
            for (int y = 960; y < 1024; y++) for (int x = 384; x < 512; x++) { float n = Noise.Fbm(x / 6f, y / 8f, 512, 4); if (n > 0.47f) im.Blend(x, y, 0.15f, 0.145f, 0.135f, Math.Min(0.92f, (n - 0.47f) * 7f)); }
            Grade(im, 0, 0, 1024, 1024, 0.86f, 0.95f, 0.04f, 0.45f, 0.46f, 0.45f);
            // the door and its wood come as they are, already graded
            Copy(inside, 512, 768, im, 0, 768, 256, 256);
            Copy(inside, 256, 896, im, 256, 768, 256, 128);
            Copy(inside, 896, 768, im, 256, 896, 128, 128);
            Copy(inside, 800, 928, im, 384, 896, 64, 64);
            return im;
        }
    }
}