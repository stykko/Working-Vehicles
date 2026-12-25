using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace SoundLab
{
    /// <summary>Reading and writing .wav files (mono floats).</summary>
    static class Wav
    {
        public static void Write(string path, float[] d, int sr)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + d.Length * 2); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sr); w.Write(sr * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(d.Length * 2);
                foreach (float x in d) w.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, x)) * 32767f));
            }
        }

        public static float[] Read(string path, out int sr)
        {
            byte[] b = File.ReadAllBytes(path);
            sr = 44100; int ch = 1, bits = 16, fmt = 1;
            int i = 12;
            while (i + 8 <= b.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, i, 4);
                int len = BitConverter.ToInt32(b, i + 4);
                int at = i + 8;
                if (id == "fmt ")
                {
                    fmt = BitConverter.ToUInt16(b, at); ch = BitConverter.ToUInt16(b, at + 2); sr = BitConverter.ToInt32(b, at + 4); bits = BitConverter.ToUInt16(b, at + 14);
                    if (fmt == 0xFFFE && len >= 26) fmt = BitConverter.ToUInt16(b, at + 24);
                }
                else if (id == "data")
                {
                    if (len < 0 || at + len > b.Length) len = b.Length - at;
                    int bs = bits / 8, n = len / (bs * ch);
                    var d = new float[n];
                    for (int k = 0; k < n; k++)
                    {
                        double s = 0;
                        for (int c = 0; c < ch; c++)
                        {
                            int o = at + (k * ch + c) * bs;
                            if (fmt == 3 && bits == 32) s += BitConverter.ToSingle(b, o);
                            else if (bits == 16) s += BitConverter.ToInt16(b, o) / 32768.0;
                            else if (bits == 24) s += ((b[o] << 8 | b[o + 1] << 16 | b[o + 2] << 24) >> 8) / 8388608.0;
                            else if (bits == 32) s += BitConverter.ToInt32(b, o) / 2147483648.0;
                            else s += (b[o] - 128) / 128.0;
                        }
                        d[k] = (float)(s / ch);
                    }
                    return d;
                }
                i = at + len + (len & 1);
            }
            throw new InvalidDataException("no data chunk in " + path);
        }
    }

    static class Fft
    {
        /// <summary>In place, length a power of two. The inverse is scaled by 1/n.</summary>
        public static void Run(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double a = 2 * Math.PI / len * (inverse ? 1 : -1);
                int h = len / 2;
                var cw = new double[h]; var sw = new double[h];
                for (int k = 0; k < h; k++) { cw[k] = Math.Cos(a * k); sw[k] = Math.Sin(a * k); }
                for (int i = 0; i < n; i += len)
                    for (int k = 0; k < h; k++)
                    {
                        int p = i + k, q = p + h;
                        double xr = re[q] * cw[k] - im[q] * sw[k], xi = re[q] * sw[k] + im[q] * cw[k];
                        re[q] = re[p] - xr; im[q] = im[p] - xi; re[p] += xr; im[p] += xi;
                    }
            }
            if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }

        public static int Pow2(int n) { int p = 1; while (p < n) p <<= 1; return p; }
    }

    /// <summary>Second-order filter (the usual "cookbook" designs).</summary>
    sealed class Biquad
    {
        double b0, b1, b2, a1, a2, x1, x2, y1, y2;

        Biquad(double B0, double B1, double B2, double A0, double A1, double A2) { b0 = B0 / A0; b1 = B1 / A0; b2 = B2 / A0; a1 = A1 / A0; a2 = A2 / A0; }

        public double Run(double x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }

        public static Biquad Low(double f, double q, double sr) { double w = 2 * Math.PI * Math.Min(f, sr * 0.49) / sr, c = Math.Cos(w), a = Math.Sin(w) / (2 * q); return new Biquad((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); }
        public static Biquad High(double f, double q, double sr) { double w = 2 * Math.PI * Math.Min(f, sr * 0.49) / sr, c = Math.Cos(w), a = Math.Sin(w) / (2 * q); return new Biquad((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a); }
        public static Biquad Band(double f, double q, double sr) { double w = 2 * Math.PI * Math.Min(f, sr * 0.49) / sr, c = Math.Cos(w), a = Math.Sin(w) / (2 * q); return new Biquad(a, 0, -a, 1 + a, -2 * c, 1 - a); }
        public static Biquad Peak(double f, double q, double db, double sr) { double w = 2 * Math.PI * Math.Min(f, sr * 0.49) / sr, c = Math.Cos(w), a = Math.Sin(w) / (2 * q), A = Math.Pow(10, db / 40); return new Biquad(1 + a * A, -2 * c, 1 - a * A, 1 + a / A, -2 * c, 1 - a / A); }
        public static Biquad LowShelf(double f, double db, double sr) { double w = 2 * Math.PI * f / sr, c = Math.Cos(w), A = Math.Pow(10, db / 40), a = Math.Sin(w) / 2 * Math.Sqrt(2), s = 2 * Math.Sqrt(A) * a; return new Biquad(A * (A + 1 - (A - 1) * c + s), 2 * A * (A - 1 - (A + 1) * c), A * (A + 1 - (A - 1) * c - s), A + 1 + (A - 1) * c + s, -2 * (A - 1 + (A + 1) * c), A + 1 + (A - 1) * c - s); }
        public static Biquad HighShelf(double f, double db, double sr) { double w = 2 * Math.PI * Math.Min(f, sr * 0.49) / sr, c = Math.Cos(w), A = Math.Pow(10, db / 40), a = Math.Sin(w) / 2 * Math.Sqrt(2), s = 2 * Math.Sqrt(A) * a; return new Biquad(A * (A + 1 + (A - 1) * c + s), -2 * A * (A - 1 + (A + 1) * c), A * (A + 1 + (A - 1) * c - s), A + 1 - (A - 1) * c + s, 2 * (A - 1 - (A + 1) * c), A + 1 - (A - 1) * c - s); }
    }

    static class Dsp
    {
        public static double Db(double x) { return 20 * Math.Log10(Math.Max(1e-12, x)); }
        public static double FromDb(double d) { return Math.Pow(10, d / 20); }
        public static double Gauss(Random r) { return Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()); }

        public static double Peak(float[] d) { double m = 0; foreach (float x in d) m = Math.Max(m, Math.Abs(x)); return m; }
        public static double Rms(float[] d) { double s = 0; foreach (float x in d) s += (double)x * x; return Math.Sqrt(s / Math.Max(1, d.Length)); }
        public static float[] Scale(float[] d, double k) { var o = new float[d.Length]; for (int i = 0; i < d.Length; i++) o[i] = (float)(d[i] * k); return o; }
        public static void Add(float[] to, float[] d, double k) { for (int i = 0; i < Math.Min(to.Length, d.Length); i++) to[i] += (float)(d[i] * k); }

        /// <summary>Filters. For a loop the filters run over it until they settle, so the result closes on itself.</summary>
        public static float[] Filter(float[] d, bool loop, params Biquad[] fs)
        {
            var o = new float[d.Length];
            int warm = loop ? Math.Max(d.Length, 48000) : 0;
            for (int i = -warm; i < d.Length; i++)
            {
                double x = d[((i % d.Length) + d.Length) % d.Length];
                foreach (Biquad f in fs) x = f.Run(x);
                if (i >= 0) o[i] = (float)x;
            }
            return o;
        }

        /// <summary>Convolution with an impulse response. A loop wraps around; otherwise the tail is added at the end.</summary>
        public static float[] Convolve(float[] d, float[] ir, bool loop)
        {
            int n = d.Length, outLen = loop ? n : n + ir.Length - 1;
            int lead = loop ? ir.Length : 0;                       // the piece before the start, taken from the end of the loop
            int total = lead + n + ir.Length;
            int size = Fft.Pow2(total);
            var ar = new double[size]; var ai = new double[size]; var br = new double[size]; var bi = new double[size];
            for (int i = 0; i < lead + n; i++) ar[i] = d[(((i - lead) % n) + n) % n];
            for (int i = 0; i < ir.Length; i++) br[i] = ir[i];
            Fft.Run(ar, ai, false); Fft.Run(br, bi, false);
            for (int i = 0; i < size; i++) { double r = ar[i] * br[i] - ai[i] * bi[i]; ai[i] = ar[i] * bi[i] + ai[i] * br[i]; ar[i] = r; }
            Fft.Run(ar, ai, true);
            var o = new float[outLen];
            for (int i = 0; i < outLen; i++) o[i] = (float)ar[lead + i];
            return o;
        }

        /// <summary>Lower sample rate by a whole factor, with a proper low-pass first.</summary>
        public static float[] Decimate(float[] d, int factor, bool loop)
        {
            int half = 24 * factor;
            var h = new double[2 * half + 1];
            double sum = 0, fc = 0.46 / factor;
            for (int i = -half; i <= half; i++)
            {
                double s = i == 0 ? 2 * fc : Math.Sin(2 * Math.PI * fc * i) / (Math.PI * i);
                double w = 0.42 + 0.5 * Math.Cos(Math.PI * i / (half + 1)) + 0.08 * Math.Cos(2 * Math.PI * i / (half + 1));
                h[i + half] = s * w; sum += s * w;
            }
            int n = d.Length / factor;
            var o = new float[n];
            for (int k = 0; k < n; k++)
            {
                double a = 0; int c = k * factor;
                for (int i = -half; i <= half; i++)
                {
                    int j = c + i;
                    if (loop) j = ((j % d.Length) + d.Length) % d.Length; else if (j < 0 || j >= d.Length) continue;
                    a += d[j] * h[i + half];
                }
                o[k] = (float)(a / sum);
            }
            return o;
        }

        /// <summary>Loudness as the ear weighs it (ITU-R BS.1770 curve), in dB; not gated.</summary>
        public static double Loudness(float[] d, int sr)
        {
            // the standard's two filters, redesigned for the sample rate
            Biquad shelf = Biquad.HighShelf(1500, 4.0, sr), hp = Biquad.High(38, 0.5, sr);
            double s = 0; int n = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < d.Length; i++) { double y = hp.Run(shelf.Run(d[i])); if (pass == 1) { s += y * y; n++; } }
            return -0.691 + 10 * Math.Log10(s / Math.Max(1, n) + 1e-20);
        }

        /// <summary>Average power spectrum (Hann windows, half overlapped); a loop wraps around.</summary>
        public static double[] Spectrum(float[] d, int size, bool loop)
        {
            var p = new double[size / 2 + 1];
            int count = 0;
            for (int at = 0; loop ? at < d.Length : at + size <= d.Length; at += size / 2)
            {
                var re = new double[size]; var im = new double[size];
                for (int i = 0; i < size; i++) re[i] = d[(at + i) % d.Length] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / size));
                Fft.Run(re, im, false);
                for (int i = 0; i < p.Length; i++) p[i] += re[i] * re[i] + im[i] * im[i];
                count++;
            }
            for (int i = 0; i < p.Length; i++) p[i] /= Math.Max(1, count) * (size * 0.375 * size * 0.5);
            return p;
        }

        /// <summary>Third-octave levels in dB relative to the whole signal, from 25 Hz to 12.5 kHz.</summary>
        public static double[] Thirds(float[] d, int sr, bool loop, out double[] centers)
        {
            int size = Fft.Pow2(Math.Min(16384, Math.Max(2048, d.Length / 2)));
            double[] p = Spectrum(d, size, loop);
            double total = 0; foreach (double x in p) total += x;
            var c = new List<double>(); var l = new List<double>();
            for (int k = -16; k <= 11; k++)
            {
                double f = 1000 * Math.Pow(2, k / 3.0), lo = f * Math.Pow(2, -1 / 6.0), hi = f * Math.Pow(2, 1 / 6.0), s = 0;
                if (hi > sr / 2.0) break;
                for (int i = 0; i < p.Length; i++)
                {
                    // each bin spread over its width, so narrow low bands are not empty
                    double a = (i - 0.5) * sr / size, b = (i + 0.5) * sr / size;
                    double ov = Math.Min(b, hi) - Math.Max(a, lo);
                    if (ov > 0) s += p[i] * ov / (b - a);
                }
                c.Add(f); l.Add(10 * Math.Log10(s / Math.Max(1e-30, total) + 1e-12));
            }
            centers = c.ToArray();
            return l.ToArray();
        }

        /// <summary>
        /// How much of the sound repeats from one engine cycle to the next, per octave band (dB of repeating part over the rest).
        /// Real engines: high in the low bands, falling to about zero or below in the high ones. A synthetic buzz stays high everywhere.
        /// </summary>
        public static double[] Repeats(float[] d, int sr, double cycle, bool loop, out double[] centers)
        {
            var cs = new List<double>(); var os = new List<double>();
            for (double f = 62.5; f < sr / 2.8; f *= 2)
            {
                float[] b = Filter(d, loop, Biquad.High(f / 1.414, 0.707, sr), Biquad.High(f / 1.414, 0.707, sr), Biquad.Low(f * 1.414, 0.707, sr), Biquad.Low(f * 1.414, 0.707, sr));
                double xx = 0, xy = 0, yy = 0; int n = loop ? b.Length : b.Length - (int)cycle - 2;
                double best = -1;
                for (int off = -3; off <= 3; off++)
                {
                    xx = xy = yy = 0;
                    double lag = cycle + off * 0.25;
                    int l0 = (int)Math.Floor(lag); double fr = lag - l0;
                    for (int i = 0; i < n; i++)
                    {
                        double x = b[i], y = b[(i + l0) % b.Length] * (1 - fr) + b[(i + l0 + 1) % b.Length] * fr;
                        xx += x * x; xy += x * y; yy += y * y;
                    }
                    best = Math.Max(best, xy / Math.Sqrt(xx * yy + 1e-30));
                }
                best = Math.Max(0.001, Math.Min(0.999, best));
                cs.Add(f); os.Add(10 * Math.Log10(best / (1 - best)));
            }
            centers = cs.ToArray();
            return os.ToArray();
        }

        /// <summary>The length of the engine's cycle, in samples, near a guess (the lag with the highest likeness).</summary>
        public static double FindCycle(float[] d, double guess, double range)
        {
            int lo = (int)(guess * (1 - range)), hi = (int)(guess * (1 + range));
            int n = Math.Min(d.Length - hi - 2, 120000);
            if (n < guess) return guess;
            double best = -2; int at = (int)guess; var v = new Dictionary<int, double>();
            for (int lag = lo; lag <= hi; lag++)
            {
                double xx = 0, xy = 0, yy = 0;
                for (int i = 0; i < n; i += 2) { double x = d[i], y = d[i + lag]; xx += x * x; xy += x * y; yy += y * y; }
                double c = xy / Math.Sqrt(xx * yy + 1e-30); v[lag] = c;
                if (c > best) { best = c; at = lag; }
            }
            if (!v.ContainsKey(at - 1) || !v.ContainsKey(at + 1)) return at;
            double a = v[at - 1], b = v[at], e = v[at + 1], den = a - 2 * b + e;
            return Math.Abs(den) < 1e-12 ? at : at + 0.5 * (a - e) / den;
        }
    }

    /// <summary>Pictures of a sound: frequency (log scale, 25 Hz to 16 kHz) against time, bright = loud.</summary>
    static class Picture
    {
        public static void Spectrogram(string path, float[] d, int sr, int w, int h, double seconds)
        {
            int size = 2048, n = Math.Min(d.Length, (int)(seconds * sr));
            var db = new double[w, h]; double max = -200;
            System.Threading.Tasks.Parallel.For(0, w, x =>
            {
                int mid = (int)((x + 0.5) / w * n);
                // three window lengths: long for the low notes, short for the clicks
                var specs = new double[3][]; var sizes = new[] { 8192, 2048, 512 };
                for (int s = 0; s < 3; s++)
                {
                    int m = sizes[s]; var re = new double[m]; var im = new double[m];
                    for (int i = 0; i < m; i++) { int j = mid - m / 2 + i; if (j >= 0 && j < d.Length) re[i] = d[j] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / m)); }
                    Fft.Run(re, im, false);
                    specs[s] = new double[m / 2 + 1];
                    for (int i = 0; i <= m / 2; i++) specs[s][i] = (re[i] * re[i] + im[i] * im[i]) / (m * 0.375 * m) ;
                }
                for (int y = 0; y < h; y++)
                {
                    double f = 25 * Math.Pow(16000.0 / 25, 1 - (y + 0.5) / h);
                    if (f > sr * 0.49) { db[x, y] = -200; continue; }
                    int s = f < 250 ? 0 : f < 2000 ? 1 : 2;
                    double pos = f * sizes[s] / sr; int k = (int)pos; double fr = pos - k;
                    double e = specs[s][k] * (1 - fr) + specs[s][Math.Min(k + 1, sizes[s] / 2)] * fr;
                    db[x, y] = 10 * Math.Log10(e * sizes[s] + 1e-20) + 3 * Math.Log(f / 200, 2);   // tilted, so the quiet high end can be seen
                }
            });
            foreach (double v in db) max = Math.Max(max, v);
            var px = new byte[w * h * 3];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double v = Math.Max(0, Math.Min(1, 1 + (db[x, y] - max) / 75));
                    int o = (y * w + x) * 3;
                    px[o] = (byte)(255 * Math.Min(1, Math.Max(0, v * 2.4 - 0.55)));
                    px[o + 1] = (byte)(255 * Math.Min(1, Math.Max(0, v * 2.6 - 1.45)));
                    px[o + 2] = (byte)(255 * Math.Max(0, v < 0.45 ? v * 1.5 : v < 0.75 ? 0.675 - (v - 0.45) * 2.1 : (v - 0.75) * 4));
                }
            Png(path, px, w, h);
        }

        public static void Wave(string path, float[] d, int from, int count, int w, int h)
        {
            var px = new byte[w * h * 3]; double peak = 1e-9;
            for (int i = 0; i < count; i++) peak = Math.Max(peak, Math.Abs(d[(from + i) % d.Length]));
            for (int x = 0; x < w; x++)
            {
                double lo = 9, hi = -9;
                for (int i = (int)((double)x / w * count); i <= (int)((x + 1.0) / w * count); i++) { double v = d[(from + i) % d.Length] / peak; lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
                int a = (int)((1 - hi) * 0.5 * (h - 1)), b = (int)((1 - lo) * 0.5 * (h - 1));
                for (int y = Math.Max(0, a); y <= Math.Min(h - 1, b); y++) { int o = (y * w + x) * 3; px[o] = 120; px[o + 1] = 220; px[o + 2] = 255; }
            }
            Png(path, px, w, h);
        }

        static uint[] table;
        static uint Crc(byte[] b)
        {
            if (table == null) { var t = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; t[n] = c; } table = t; }
            uint r = 0xFFFFFFFF; foreach (byte x in b) r = table[(r ^ x) & 255] ^ (r >> 8); return r ^ 0xFFFFFFFF;
        }
        static void Chunk(Stream s, string id, byte[] data)
        {
            var b = new byte[4 + data.Length]; for (int i = 0; i < 4; i++) b[i] = (byte)id[i]; Array.Copy(data, 0, b, 4, data.Length);
            void Be(uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
            Be((uint)data.Length); s.Write(b, 0, b.Length); Be(Crc(b));
        }
        public static void Png(string path, byte[] rgb, int w, int h)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var raw = new MemoryStream();
            for (int y = 0; y < h; y++) { raw.WriteByte(0); raw.Write(rgb, y * w * 3, w * 3); }
            var z = new MemoryStream(); using (var q = new ZLibStream(z, CompressionLevel.Fastest, true)) { raw.Position = 0; raw.CopyTo(q); }
            using (var f = File.Create(path))
            {
                f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var hd = new byte[13]; hd[0] = (byte)(w >> 24); hd[1] = (byte)(w >> 16); hd[2] = (byte)(w >> 8); hd[3] = (byte)w; hd[4] = (byte)(h >> 24); hd[5] = (byte)(h >> 16); hd[6] = (byte)(h >> 8); hd[7] = (byte)h; hd[8] = 8; hd[9] = 2;
                Chunk(f, "IHDR", hd); Chunk(f, "IDAT", z.ToArray()); Chunk(f, "IEND", new byte[0]);
            }
        }
    }
}
