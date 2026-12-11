using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using WorkingVehicles;

namespace CamperTool
{
    internal class Tex
    {
        public readonly Img im;
        public Tex(Img im) { this.im = im; }

        public void Sample(float u, float v, out float r, out float g, out float b, out float a)
        {
            float x = u * im.W - 0.5f, y = (1f - v) * im.H - 0.5f;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            im.Get(x0, y0, out float r00, out float g00, out float b00, out float a00);
            im.Get(x0 + 1, y0, out float r10, out float g10, out float b10, out float a10);
            im.Get(x0, y0 + 1, out float r01, out float g01, out float b01, out float a01);
            im.Get(x0 + 1, y0 + 1, out float r11, out float g11, out float b11, out float a11);
            r = Lerp(Lerp(r00, r10, fx), Lerp(r01, r11, fx), fy);
            g = Lerp(Lerp(g00, g10, fx), Lerp(g01, g11, fx), fy);
            b = Lerp(Lerp(b00, b10, fx), Lerp(b01, b11, fx), fy);
            a = Lerp(Lerp(a00, a10, fx), Lerp(a01, a11, fx), fy);
        }

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    }

    /// <summary>A mesh to draw: one texture per sub-mesh (null = flat colour), unshaded sub-meshes, an offset.</summary>
    internal class Model
    {
        public MeshData m;
        public Tex[] tex;
        public bool[] unlit;
        public float[] color = { 0.6f, 0.6f, 0.6f };
        public Vector3 offset;
    }

    /// <summary>Tiny software renderer (perspective-correct, z-buffer, back-face culling with Unity's winding).</summary>
    internal class Raster
    {
        public readonly int W, H;
        readonly float[] col, zb;
        Vector3 eye, fw, rt, up;
        float fpx;
        public Vector3 sun = new Vector3(-0.4f, -0.8f, 0.45f).normalized;
        public float ambient = 0.42f;
        public bool pointLight;
        public Vector3 lampPos;
        public float lampPower = 2.2f;

        public Raster(int w, int h, float r, float g, float b, float a)
        {
            W = w; H = h;
            col = new float[w * h * 4];
            zb = new float[w * h];
            for (int i = 0; i < w * h; i++) { col[i * 4] = r; col[i * 4 + 1] = g; col[i * 4 + 2] = b; col[i * 4 + 3] = a; zb[i] = float.MaxValue; }
        }

        public void Camera(Vector3 eye, Vector3 target, float fovDeg)
        {
            this.eye = eye;
            fw = (target - eye).normalized;
            rt = Vector3.Cross(Vector3.up, fw).normalized;
            up = Vector3.Cross(fw, rt).normalized;
            fpx = H * 0.5f / (float)Math.Tan(fovDeg * Math.PI / 360.0);
        }

        bool Project(Vector3 p, out float sx, out float sy, out float z)
        {
            Vector3 d = p - eye;
            z = Vector3.Dot(d, fw);
            sx = sy = 0f;
            if (z < 0.03f) return false;
            sx = W * 0.5f + Vector3.Dot(d, rt) / z * fpx;
            sy = H * 0.5f - Vector3.Dot(d, up) / z * fpx;
            return true;
        }

        public void Draw(Model md)
        {
            MeshData m = md.m;
            for (int s = 0; s < m.sub.Length; s++)
            {
                List<int> t = m.sub[s];
                Tex tx = md.tex != null && s < md.tex.Length ? md.tex[s] : null;
                bool unlit = md.unlit != null && s < md.unlit.Length && md.unlit[s];
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    int i0 = t[i], i1 = t[i + 1], i2 = t[i + 2];
                    Vector3 p0 = m.v[i0] + md.offset, p1 = m.v[i1] + md.offset, p2 = m.v[i2] + md.offset;
                    Vector3 fn = Vector3.Cross(p1 - p0, p2 - p0);
                    if (Vector3.Dot(fn, eye - p0) <= 0f) continue;            // back face
                    // clip against the near plane (a big floor or wall crossing the camera must not vanish)
                    var poly = new List<(Vector3 p, Vector2 t)> { (p0, m.uv[i0]), (p1, m.uv[i1]), (p2, m.uv[i2]) };
                    var clipped = new List<(Vector3 p, Vector2 t)>();
                    for (int a = 0; a < poly.Count; a++)
                    {
                        var A = poly[a]; var B = poly[(a + 1) % poly.Count];
                        float da = Vector3.Dot(A.p - eye, fw) - Near, db = Vector3.Dot(B.p - eye, fw) - Near;
                        if (da >= 0f) clipped.Add(A);
                        if ((da >= 0f) != (db >= 0f))
                        {
                            float k = da / (da - db);
                            clipped.Add((A.p + (B.p - A.p) * k, A.t + (B.t - A.t) * k));
                        }
                    }
                    for (int c = 1; c + 1 < clipped.Count; c++)
                    {
                        var q0 = clipped[0]; var q1 = clipped[c]; var q2 = clipped[c + 1];
                        if (!Project(q0.p, out float x0, out float y0, out float z0) || !Project(q1.p, out float x1, out float y1, out float z1) || !Project(q2.p, out float x2, out float y2, out float z2)) continue;
                        Tri(x0, y0, z0, x1, y1, z1, x2, y2, z2, q0.t, q1.t, q2.t, m.n[i0], q0.p, q1.p, q2.p, tx, unlit, md.color);
                    }
                }
            }
        }

        const float Near = 0.05f;

        void Tri(float x0, float y0, float z0, float x1, float y1, float z1, float x2, float y2, float z2,
                 Vector2 t0, Vector2 t1, Vector2 t2, Vector3 n, Vector3 p0, Vector3 p1, Vector3 p2, Tex tx, bool unlit, float[] flat)
        {
            int minX = Math.Max(0, (int)Math.Floor(Math.Min(x0, Math.Min(x1, x2)))), maxX = Math.Min(W - 1, (int)Math.Ceiling(Math.Max(x0, Math.Max(x1, x2))));
            int minY = Math.Max(0, (int)Math.Floor(Math.Min(y0, Math.Min(y1, y2)))), maxY = Math.Min(H - 1, (int)Math.Ceiling(Math.Max(y0, Math.Max(y1, y2))));
            float area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
            if (Math.Abs(area) < 1e-6f) return;
            float iz0 = 1f / z0, iz1 = 1f / z1, iz2 = 1f / z2;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((x1 - px) * (y2 - py) - (x2 - px) * (y1 - py)) / area;
                    float w1 = ((x2 - px) * (y0 - py) - (x0 - px) * (y2 - py)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f) continue;
                    float iz = w0 * iz0 + w1 * iz1 + w2 * iz2;
                    float z = 1f / iz;
                    int k = y * W + x;
                    if (z >= zb[k]) continue;
                    float r, g, b, a = 1f;
                    if (tx != null)
                    {
                        float u = (w0 * t0.x * iz0 + w1 * t1.x * iz1 + w2 * t2.x * iz2) * z;
                        float v = (w0 * t0.y * iz0 + w1 * t1.y * iz1 + w2 * t2.y * iz2) * z;
                        tx.Sample(u, v, out r, out g, out b, out a);
                    }
                    else { r = flat[0]; g = flat[1]; b = flat[2]; }
                    if (!unlit)
                    {
                        float l = ambient + (1f - ambient) * Math.Max(0f, Vector3.Dot(n, -sun));
                        if (pointLight)
                        {
                            Vector3 wp = (p0 * (w0 * iz0) + p1 * (w1 * iz1) + p2 * (w2 * iz2)) * z;
                            Vector3 d = lampPos - wp;
                            float dist = d.magnitude;
                            l = ambient + lampPower * Math.Max(0f, Vector3.Dot(n, d * (1f / Math.Max(dist, 0.01f)))) / (1f + dist * dist * 0.8f);
                            r *= 1.05f; b *= 0.9f;      // warm light
                        }
                        r *= l; g *= l; b *= l;
                    }
                    zb[k] = z;
                    col[k * 4] = r; col[k * 4 + 1] = g; col[k * 4 + 2] = b; col[k * 4 + 3] = 1f;
                }
        }

        public Img ToImg()
        {
            var im = new Img(W, H);
            Array.Copy(col, im.p, col.Length);
            return im;
        }
    }

    internal static class Png
    {
        static readonly uint[] crcTable = MakeTable();

        static uint[] MakeTable()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[n] = c;
            }
            return t;
        }

        static uint Crc(byte[] type, byte[] data)
        {
            uint c = 0xFFFFFFFFu;
            foreach (byte b in type) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
            foreach (byte b in data) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFFu;
        }

        static void Chunk(Stream s, string type, byte[] data)
        {
            byte[] t = System.Text.Encoding.ASCII.GetBytes(type);
            WriteBE(s, (uint)data.Length);
            s.Write(t, 0, 4);
            s.Write(data, 0, data.Length);
            WriteBE(s, Crc(t, data));
        }

        static void WriteBE(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }

        public static void Save(Img im, string path, bool alpha)
        {
            byte[] px = im.ToRgba8();
            int bpp = alpha ? 4 : 3;
            var raw = new MemoryStream();
            for (int y = 0; y < im.H; y++)
            {
                raw.WriteByte(0);
                for (int x = 0; x < im.W; x++)
                {
                    int i = (y * im.W + x) * 4;
                    raw.WriteByte(px[i]); raw.WriteByte(px[i + 1]); raw.WriteByte(px[i + 2]);
                    if (alpha) raw.WriteByte(px[i + 3]);
                }
            }
            var z = new MemoryStream();
            using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) { raw.Position = 0; raw.CopyTo(zs); }
            using (var f = File.Create(path))
            {
                f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var ih = new MemoryStream();
                WriteBE(ih, (uint)im.W); WriteBE(ih, (uint)im.H);
                ih.WriteByte(8); ih.WriteByte((byte)(alpha ? 6 : 2)); ih.WriteByte(0); ih.WriteByte(0); ih.WriteByte(0);
                Chunk(f, "IHDR", ih.ToArray());
                Chunk(f, "IDAT", z.ToArray());
                Chunk(f, "IEND", new byte[0]);
            }
        }
    }
}
