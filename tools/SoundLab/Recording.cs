using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SoundLab
{
    /// <summary>What a recording of the game sounds like (the sound of a video, for example), in numbers and in a picture.</summary>
    static class Recording
    {
        static readonly double[] edges = { 25, 100, 250, 700, 2000, 5000, 10000, 16000 };

        public static float[] Band(float[] d, double lo, double hi, int sr)
        {
            var y = (float[])d.Clone();
            foreach (double q in new[] { 0.541, 1.307 }) y = Dsp.Filter(y, false, Biquad.High(lo, q, sr), Biquad.Low(hi, q, sr));
            return y;
        }

        /// <summary>Its spectrogram, and every half second how loud each band is (and how much its peaks stand out: over some 14 dB there are clicks).</summary>
        public static void Look(string wav, string png, double from, double to)
        {
            int sr; float[] d = Wav.Read(wav, out sr);
            int a = (int)Math.Min(d.Length, from * sr), b = (int)Math.Min(d.Length, to * sr);
            var x = new float[b - a]; Array.Copy(d, a, x, 0, x.Length);
            Picture.Spectrogram(png, x, sr, 1800, 700, x.Length / (double)sr);
            Console.WriteLine(Path.GetFileName(wav) + " " + sr + " Hz, " + (x.Length / (double)sr).ToString("0.0") + " s, peak " + Dsp.Db(Dsp.Peak(x)).ToString("0.0") + " dB; every 0.5 s, level/peaks in dB: 25-100-250-700-2k-5k-10k-16k Hz");
            var bands = new List<float[]>();
            for (int k = 0; k + 1 < edges.Length; k++) bands.Add(Band(x, edges[k], edges[k + 1], sr));
            int step = sr / 2;
            for (int i = 0; i + step <= x.Length; i += step)
            {
                var l = new StringBuilder((from + i / (double)sr).ToString("0.0").PadLeft(6));
                foreach (float[] y in bands)
                {
                    double e = 0, m = 0;
                    for (int j = i; j < i + step; j++) { e += y[j] * (double)y[j]; m = Math.Max(m, Math.Abs(y[j])); }
                    e = Math.Sqrt(e / step);
                    l.Append((Dsp.Db(e).ToString("0") + "/" + (Dsp.Db(m) - Dsp.Db(e)).ToString("0")).PadLeft(8));
                }
                Console.WriteLine(l);
            }
        }

        /// <summary>
        /// An engine's signature: its strongest tones up to 600 Hz (dB under the strongest), and once the length of its cycle is found (two turns
        /// of the crank), how strong each half order is. The order it fires at is half its number of cylinders; what a V8 has between them is its burble.
        /// </summary>
        public static void Orders(string wav, double lo, double hi)
        {
            int sr; float[] d = Wav.Read(wav, out sr); int size = 1; while (size < d.Length) size <<= 1; size = Math.Max(size, 1 << 18);
            var re = new double[size]; var im = new double[size]; for (int i = 0; i < d.Length; i++) re[i] = d[i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / d.Length)); Fft.Run(re, im, false);
            double bin = sr / (double)size; int top = (int)(1500 / bin); var p = new double[top]; for (int i = 0; i < top; i++) p[i] = Math.Sqrt(re[i] * re[i] + im[i] * im[i]);
            double wide = Math.Max(2 * sr / (double)d.Length, 0.6);
            Func<double, double> at = f => { double m = 0; for (int i = Math.Max(1, (int)((f - wide) / bin)); i <= Math.Min(top - 1, (int)((f + wide) / bin) + 1); i++) m = Math.Max(m, p[i]); return m; };
            // the cycle: the lag at which the sound repeats best
            int n = d.Length; float[] low = Dsp.Filter(d, false, Biquad.High(25, 0.7, sr), Biquad.Low(700, 0.7, sr)); double best = -1, cyc = 0; var tried = new List<double[]>();
            for (double rpm = hi; rpm >= lo; rpm *= 0.997)
            {
                int lag = (int)Math.Round(120.0 / rpm * sr); if (lag > n / 2) break; double a = 0, b = 0, c = 0; for (int i = 0; i + lag < n; i += 3) { a += low[i] * (double)low[i + lag]; b += low[i] * (double)low[i]; c += low[i + lag] * (double)low[i + lag]; }
                double q = a / Math.Sqrt(b * c + 1e-30); tried.Add(new[] { rpm, q }); if (q > best) { best = q; cyc = lag / (double)sr; }
            }
            var o = new StringBuilder(Path.GetFileName(wav) + " " + (d.Length / (double)sr).ToString("0.0") + " s: repeats best at");
            tried.Sort((x, y) => y[1].CompareTo(x[1])); var said = new List<double>(); foreach (double[] t in tried) { bool near = false; foreach (double s in said) if (Math.Abs(s / t[0] - 1) < 0.03) near = true; if (near) continue; said.Add(t[0]); o.Append(" " + t[0].ToString("0") + " rpm (" + t[1].ToString("0.00") + ")"); if (said.Count >= 5) break; }
            var pk = new List<double[]>(); for (int i = 3; i < (int)(600 / bin); i++) { bool m = p[i] > 0; for (int j = Math.Max(1, i - (int)(2.5 / bin)); j <= i + (int)(2.5 / bin) && m; j++) if (p[j] > p[i]) m = false; if (m) pk.Add(new[] { i * bin, p[i] }); }
            pk.Sort((x, y) => y[1].CompareTo(x[1])); double mx = pk[0][1]; pk = pk.GetRange(0, Math.Min(16, pk.Count)); pk.Sort((x, y) => x[0].CompareTo(y[0]));
            o.Append("\n   tones"); foreach (double[] t in pk) o.Append(" " + t[0].ToString("0.0") + ":" + Dsp.Db(t[1] / mx).ToString("0"));
            foreach (double r in said.GetRange(0, Math.Min(3, said.Count))) { double f0 = r / 120, m = 0; for (int k = 1; k <= 24; k++) m = Math.Max(m, at(k * f0)); o.Append("\n   orders at " + r.ToString("0") + " rpm:"); for (int k = 1; k <= 24; k++) o.Append(" " + (k / 2.0).ToString("0.#") + ":" + Dsp.Db(at(k * f0) / m).ToString("0")); }
            Console.WriteLine(o);
        }

        /// <summary>One click inside a recording.</summary>
        public sealed class Tick { public double At, Db; public double[] Oct = new double[8], Fall = new double[4]; public float[] Wave; }

        static readonly double[] fallEdges = { 700, 2000, 5000, 10000, 16000 };

        static double[] Envelope(float[] d, int sr, double ms) { var e = new double[d.Length]; double k = 1 - Math.Exp(-1 / (ms * 1e-3 * sr)), a = 0; for (int i = 0; i < d.Length; i++) { a += (d[i] * (double)d[i] - a) * k; e[i] = a; } return e; }

        /// <summary>Finds the clicks of a ratchet and measures each: when, how loud, in which octaves, how fast every band dies away.</summary>
        public static List<Tick> Find(float[] d, int sr)
        {
            float[] hi = Dsp.Filter(d, false, Biquad.High(900, 0.7, sr)); double[] e = Envelope(hi, sr, 0.35); double top = 0; foreach (double v in e) top = Math.Max(top, v);
            var l = new List<Tick>(); int gap = (int)(0.0042 * sr), back = (int)(0.004 * sr); var bands = new double[4][]; for (int b = 0; b < 4; b++) bands[b] = Envelope(Band(d, fallEdges[b], Math.Min(fallEdges[b + 1], sr * 0.45), sr), sr, 0.25);
            for (int i = back; i < e.Length - 8; i++)
            {
                if (e[i] < top * 0.0016) continue; bool best = true; for (int j = Math.Max(0, i - gap); j <= Math.Min(e.Length - 1, i + gap) && best; j++) if (e[j] > e[i] || (e[j] == e[i] && j < i)) best = false; if (!best) continue;
                double low = 1e9; for (int j = i - back; j < i; j++) low = Math.Min(low, e[j]); if (e[i] < low * 5) continue;
                var c = new Tick { At = i / (double)sr, Db = 10 * Math.Log10(e[i] + 1e-20), Wave = new float[(int)(0.006 * sr)] }; int s = Math.Max(0, i - (int)(0.0012 * sr)); for (int j = 0; j < c.Wave.Length && s + j < hi.Length; j++) c.Wave[j] = hi[s + j];
                int m = 1024; var re = new double[m]; var im = new double[m]; int len = (int)(0.010 * sr); for (int j = 0; j < len && s + j < d.Length; j++) re[j] = d[s + j] * (j < 12 ? j / 12.0 : j > len * 0.6 ? 0.5 + 0.5 * Math.Cos(Math.PI * (j - len * 0.6) / (len * 0.4)) : 1); Fft.Run(re, im, false);
                for (int k = 1; k < m / 2; k++) { int o = (int)Math.Round(Math.Log(k * (double)sr / m / 125, 2)); if (o >= 0 && o < 8) c.Oct[o] += re[k] * re[k] + im[k] * im[k]; } double sum = 0; foreach (double v in c.Oct) sum += v; for (int o = 0; o < 8; o++) c.Oct[o] = 10 * Math.Log10(c.Oct[o] / sum + 1e-9);
                for (int b = 0; b < 4; b++) { int p = i; for (int j = Math.Max(0, i - 40); j < Math.Min(e.Length, i + 60); j++) if (bands[b][j] > bands[b][p]) p = j; int q = p; while (q < e.Length - 1 && bands[b][q] > bands[b][p] * 0.05) q++; c.Fall[b] = (q - p) * 1000.0 / sr; }
                l.Add(c);
            }
            return l;
        }

        static double Alike(float[] a, float[] b, int slack)
        {
            double best = 0; for (int s = -slack; s <= slack; s++) { double x = 0, y = 0, z = 0; for (int i = Math.Max(0, -s); i < Math.Min(a.Length, b.Length - s); i++) { x += a[i] * (double)a[i]; y += b[i + s] * (double)b[i + s]; z += a[i] * (double)b[i + s]; } best = Math.Max(best, Math.Abs(z) / Math.Sqrt(x * y + 1e-20)); } return best;
        }

        /// <summary>The numbers that tell a real ratchet from a drawn one: rhythm, octaves of a click and how much they change, how long they ring, the likeness of one click to the next, what is heard between them and the notes that stand out.</summary>
        public static void Clicks(string wav, string png, double from, double to)
        {
            int sr; float[] d = Wav.Read(wav, out sr); int a = (int)Math.Min(d.Length, from * sr), n = (int)Math.Min(d.Length, to * sr) - a; var x = new float[n]; Array.Copy(d, a, x, 0, n); List<Tick> l = Find(x, sr); var o = new StringBuilder(); Func<double, string, string> F = (v, f) => v.ToString(f, System.Globalization.CultureInfo.InvariantCulture);
            if (png != "-") { Picture.Spectrogram(png, x, sr, 1500, 420, n / (double)sr); Picture.Wave(png.Replace(".png", "_w.png"), x, 0, n, 1500, 130); }
            o.Append(Path.GetFileName(wav) + ": " + l.Count + " clicks in " + F(n / (double)sr, "0.00") + " s, peak " + F(Dsp.Db(Dsp.Peak(x)), "0.0") + " dB\n   at (ms) / dB:"); foreach (Tick c in l) o.Append(" " + F(c.At * 1000, "0") + "/" + F(c.Db - l[0].Db, "0"));
            Func<Func<Tick, double>, string> both = g => { double m = 0, s = 0; foreach (Tick c in l) m += g(c); m /= Math.Max(1, l.Count); foreach (Tick c in l) s += (g(c) - m) * (g(c) - m); return F(m, "0.0") + "±" + F(Math.Sqrt(s / Math.Max(1, l.Count)), "0.0"); };
            o.Append("\n   octaves 125..16k:"); for (int k = 0; k < 8; k++) { int kk = k; o.Append(" " + both(c => c.Oct[kk])); }
            o.Append("\n   ms to fall 13 dB, 0.7-2k 2-5k 5-10k 10-16k:"); for (int b = 0; b < 4; b++) { int bb = b; o.Append(" " + both(c => c.Fall[bb])); } o.Append(", loudness of each " + both(c => c.Db) + " dB");
            double like = 0; int pairs = 0; for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < Math.Min(l.Count, i + 12); j++) { like += Alike(l[i].Wave, l[j].Wave, (int)(0.0009 * sr)); pairs++; } o.Append("\n   one click like another: " + F(like / Math.Max(1, pairs), "0.00"));
            // between the clicks
            double[] e = Envelope(Dsp.Filter(x, false, Biquad.High(900, 0.7, sr)), sr, 0.8); var q = new List<double>(); for (int i = 0; i + 1 < l.Count; i++) if (l[i + 1].At - l[i].At < 0.08) { double m = 1e9; for (int j = (int)(l[i].At * sr); j < (int)(l[i + 1].At * sr); j++) m = Math.Min(m, e[j]); q.Add(10 * Math.Log10(m + 1e-20) - (l[i].Db + l[i + 1].Db) / 2); } q.Sort(); if (q.Count > 0) o.Append("; quietest between two: " + F(q[q.Count / 2], "0") + " dB under them");
            // notes: what stands out of the average click over its own smooth shape
            int M = 4096; var p = new double[M / 2]; foreach (Tick c in l) { var re = new double[M]; var im = new double[M]; int s = Math.Max(0, (int)((c.At - 0.0012) * sr)), len = (int)(0.012 * sr); double en = 0; for (int j = 0; j < len && s + j < n; j++) { re[j] = x[s + j] * (0.5 + 0.5 * Math.Cos(Math.PI * j / len)); en += re[j] * re[j]; } Fft.Run(re, im, false); for (int k = 0; k < M / 2; k++) p[k] += (re[k] * re[k] + im[k] * im[k]) / (en + 1e-20); }
            var notes = new List<KeyValuePair<double, double>>(); for (int k = 20; k < M / 2 - 20; k++) { double f = k * (double)sr / M; if (f < 300 || f > 15000) continue; if (p[k] < p[k - 1] || p[k] < p[k + 1]) continue; int w0 = (int)(k * 0.80), w1 = Math.Min(M / 2 - 1, (int)(k * 1.25)); double m = 0; for (int j = w0; j <= w1; j++) m += p[j]; m /= w1 - w0 + 1; double up = 10 * Math.Log10(p[k] / m); if (up > 2.5) notes.Add(new KeyValuePair<double, double>(up, f)); }
            notes.Sort((u, v) => v.Key.CompareTo(u.Key)); o.Append("\n   notes over the average click:"); for (int i = 0; i < Math.Min(9, notes.Count); i++) o.Append(" " + F(notes[i].Value, "0") + "(+" + F(notes[i].Key, "0") + ")"); Console.WriteLine(o);
        }
    }
}