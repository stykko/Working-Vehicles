using System;
using System.IO;

namespace SoundLab
{
    /// <summary>The mod's sounds as they were before the bank (their formulas), only to measure how loud they were: the new ones keep the player's volumes meaning the same.</summary>
    static class Old
    {
        static float[] Normal(float[] d, double p) { return Dsp.Scale(d, p / Dsp.Peak(d)); }

        public static float[] Engine()
        {
            const int SR = 32000; int n = SR; var m = new float[n]; var rnd = new Random(11); int ex = 24; var jit = new double[ex]; for (int i = 0; i < ex; i++) jit[i] = 0.85 + 0.3 * rnd.NextDouble(); double lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)SR, ph = t * ex, loc = (ph - Math.Floor(ph)) / ex, env = Math.Exp(-loc * 95), v = Math.Sin(2 * Math.PI * 48 * loc) * 0.8 + Math.Sin(2 * Math.PI * 96 * loc) * 0.45 + Math.Sin(2 * Math.PI * 144 * loc) * 0.25 + (rnd.NextDouble() * 2 - 1) * 0.08, s = v * env * jit[(int)ph % ex];
                s += 0.22 * Math.Sin(2 * Math.PI * 24 * t) + 0.16 * Math.Sin(2 * Math.PI * 48 * t + 0.7) + 0.07 * Math.Sin(2 * Math.PI * 96 * t + 1.9); lp += (s - lp) * 0.35; m[i] = (float)lp;
            }
            return Normal(m, 0.8);
        }

        /// <summary>Played faster or slower, as AudioSource.pitch does.</summary>
        public static float[] Pitch(float[] d, double p) { int n = (int)(d.Length * 3 / p); var o = new float[n]; for (int i = 0; i < n; i++) { double x = i * p; int k = (int)x; double f = x - k; o[i] = (float)(d[k % d.Length] * (1 - f) + d[(k + 1) % d.Length] * f); } return o; }

        public static float[] Ratchet()
        {
            const int SR = 24000; int n = SR / 12; var c = new float[n]; var r = new Random(7);
            for (int k = 0; k < 3; k++) { int st = k * SR / 60; double f = 3200 + k * 260; for (int i = st; i < n; i++) { double t = (i - st) / (double)SR, x = r.NextDouble() * 2 - 1; c[i] += (float)((x * 0.55 + Math.Sin(2 * Math.PI * f * t) * 0.45 + Math.Sin(2 * Math.PI * 5100 * t) * 0.2) * Math.Exp(-t * 420) * (k == 0 ? 0.9 : 0.6)); } }
            return c;
        }

        /// <summary>As it was heard while a bolt was held: those three ticks every 0.16 s.</summary>
        public static float[] RatchetHeld(double sec) { const int SR = 24000; var o = new float[(int)(sec * SR)]; float[] r = Ratchet(); for (double t = 0; t < sec - 0.05; t += 0.16) for (int i = 0, at = (int)(t * SR); i < r.Length && at + i < o.Length; i++) o[at + i] += r[i] * 0.32f; return o; }

        public static float[] Pop()
        {
            const int SR = 24000; int n = SR / 9; var p = new float[n]; double lp = 0, ph = 0; var r = new Random(7);
            for (int i = 0; i < n; i++) { double t = i / (double)SR; ph += 2 * Math.PI * (420 + (140 - 420) * Math.Min(1, t * 25)) / SR; double x = r.NextDouble() * 2 - 1; lp += (x - lp) * 0.18; p[i] = (float)((Math.Sin(ph) * 0.8 + lp * 0.5) * Math.Exp(-t * 55) * Math.Min(1, t * 2000)); }
            return p;
        }

        public const int BootRate = 24000;

        /// <summary>
        /// The rubber boot of a spark plug going on (a short creak and the click of the terminal), exactly as the mod drew it before there was a
        /// bank: same formulas and same random numbers. The user wants it for pushing it on and for pulling it off.
        /// </summary>
        public static float[] Boot()
        {
            const int SR = BootRate; var rnd = new Random(7); float[] on;
            for (int k = 0; k < 3; k++) for (int i = k * SR / 60; i < SR / 12; i++) rnd.NextDouble();      // the noise of the ratchet and of the pop was drawn first
            for (int i = 0; i < SR / 9; i++) rnd.NextDouble();
            const float creak = 0.05f, tail = 0.04f; on = new float[(int)((creak + tail) * SR)]; float lp1 = 0f, lp2 = 0f, hp = 0f, prev = 0f, lpT = 0f, peak = 0.0001f;
            for (int i = 0; i < on.Length; i++)
            {
                float t = i / (float)SR, x = (float)rnd.NextDouble() * 2f - 1f, s = 0f, u = t - creak; hp = 0.92f * (hp + x - prev); prev = x;
                float cut = Lerp(0.10f, 0.16f, t / creak); lp1 += (hp - lp1) * cut; lp2 += (lp1 - lp2) * cut;
                if (t < creak) s = lp2 * MathF.Pow(0.5f + 0.5f * MathF.Sin(2f * MathF.PI * 95f * t), 5f) * MathF.Min(1f, t / 0.012f) * (0.55f + 0.45f * t / creak) * 2.2f;
                if (u >= 0f) { s += (x * 0.5f + MathF.Sin(2f * MathF.PI * 2600f * u) * 0.5f) * MathF.Exp(-u * 380f) * 0.8f; lpT += (x - lpT) * 0.08f; s += lpT * MathF.Exp(-u * 90f) * 0.5f; }
                on[i] = s; peak = MathF.Max(peak, MathF.Abs(s));
            }
            for (int i = 0; i < on.Length; i++) on[i] = on[i] / peak * 0.7f * MathF.Min(1f, Math.Min(i, on.Length - 1 - i) / (0.004f * SR));
            return on;
        }

        static float Lerp(float a, float b, float t) { return a + (b - a) * Math.Max(0f, Math.Min(1f, t)); }
        public static float[] Noise(int sr, double sec, double peak, params double[] ks) { int n = (int)(sr * sec); var r = new Random(5); var o = new float[n]; var l = new double[ks.Length]; for (int i = 0; i < n; i++) { double x = r.NextDouble() * 2 - 1; for (int k = 0; k < ks.Length; k++) { l[k] += (x - l[k]) * ks[k]; x = l[k]; } o[i] = (float)x; } return Normal(o, peak); }

        public static float[] Ac()
        {
            int n = 32000 * 3; var r = new Random(5); var a = new float[n]; double l1 = 0, l2 = 0, l3 = 0; for (int i = 0; i < n; i++) { double x = r.NextDouble() * 2 - 1; l1 += (x - l1) * 0.30; l2 += (l1 - l2) * 0.22; l3 += (l2 - l3) * 0.08; a[i] = (float)((l2 - l3) * 1.4 + l3 * 0.4); } return Normal(a, 0.7);
        }

        public static float[] Whistle()
        {
            const int SR = 24000; int n = SR; var r = new Random(4711); var d = new float[n]; double lp = 0, hp = 0, pv = 0; for (int i = 0; i < n; i++) { double t = i / (double)SR, x = r.NextDouble() * 2 - 1; hp = 0.95 * (hp + x - pv); pv = x; lp += (hp - lp) * 0.35; d[i] = (float)((Math.Sin(2 * Math.PI * 1500 * t) * 0.30 + Math.Sin(2 * Math.PI * 3000 * t) * 0.05) * 0.9 + lp * 0.55); } return Normal(d, 0.8);
        }

        public static float[] Blow()
        {
            const int SR = 24000; int m = (int)(0.42 * SR); var r = new Random(4711); var b = new float[m]; double l1 = 0, l2 = 0, h = 0, pv = 0; for (int i = 0; i < m; i++) { double t = i / (double)SR, x = r.NextDouble() * 2 - 1; h = 0.90 * (h + x - pv); pv = x; double cut = 0.55 + (0.12 - 0.55) * t / 0.42; l1 += (h - l1) * cut; l2 += (l1 - l2) * cut; b[i] = (float)(l2 * Math.Min(1, t / 0.012) * Math.Exp(-t * 5.5)); } return Normal(b, 0.85);
        }

        /// <summary>A-weighted level (dB): closer than K to what is heard at the low volumes the mod is played at.</summary>
        public static double A(float[] d, int sr)
        {
            int size = Fft.Pow2(Math.Min(d.Length, 1 << 17)); if (size > d.Length) size /= 2; double e = 0; int blocks = 0;
            for (int at = 0; at + size <= d.Length; at += size, blocks++)
            {
                var re = new double[size]; var im = new double[size]; for (int i = 0; i < size; i++) re[i] = d[at + i]; Fft.Run(re, im, false);
                for (int k = 1; k < size / 2; k++) { double f = k * (double)sr / size, f2 = f * f, ra = 12194.0 * 12194.0 * f2 * f2 / ((f2 + 20.6 * 20.6) * Math.Sqrt((f2 + 107.7 * 107.7) * (f2 + 737.9 * 737.9)) * (f2 + 12194.0 * 12194.0)) * 1.2589; e += 2 * (re[k] * re[k] + im[k] * im[k]) * ra * ra / ((double)size * size); }
            }
            return 10 * Math.Log10(e / Math.Max(1, blocks) + 1e-20);
        }
    }

    static partial class Lab
    {
        static void OldLevels(string takes)
        {
            float[] e = Old.Engine(); Func<string, float[], int, double, string> show = (n, d, sr, v) => n + ": K " + N(Dsp.Loudness(d, sr) + Dsp.Db(v)) + ", A " + N(Old.A(d, sr) + Dsp.Db(v)) + ", loudest 50 ms K " + N(Tools.Loudest(d, sr) + Dsp.Db(v));
            foreach (double r in new[] { 0.18, 0.40, 0.65, 0.92 }) { double pg = 0.55 + (2.4 - 0.55) * r, pd = 0.40 + (1.65 - 0.40) * r, v = 0.55 + 0.45 * r; Console.WriteLine(show("old engine rpm " + N(r, "0.00") + " car (pitch " + N(pg, "0.00") + ")", Old.Pitch(e, pg), 32000, v) + "   | bus: " + show("", Old.Pitch(e, pd), 32000, v)); }
            Console.WriteLine(show("ratchet 0.32", Old.Ratchet(), 24000, 0.32)); Console.WriteLine(show("pop 0.6", Old.Pop(), 24000, 0.6));
            using (var r = new BinaryReader(File.OpenRead(takes))) { int n = r.ReadInt32(); for (int i = 0; i < n; i++) { int len = r.ReadInt32(); var d = new float[len]; for (int j = 0; j < len; j++) d[j] = r.ReadInt16() / 32768f; Console.WriteLine(show("take " + i + " 0.95", d, 24000, 0.95) + "  " + Short(d, 24000)); } }
            Console.WriteLine(show("roll (per volume 1)", Old.Noise(32000, 2, 0.7, 0.12, 0.25), 32000, 1)); Console.WriteLine(show("A/C (per volume 1)", Old.Ac(), 32000, 1)); Console.WriteLine(show("refuel 0.18", Old.Noise(24000, 2, 0.6, 0.16, 0.12), 24000, 0.18)); Console.WriteLine(show("whistle (per volume 1)", Old.Whistle(), 24000, 1)); Console.WriteLine(show("blow-off (per volume 1)", Old.Blow(), 24000, 1));
        }
    }
}
