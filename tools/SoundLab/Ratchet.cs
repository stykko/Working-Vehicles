using System;

namespace SoundLab
{
    /// <summary>
    /// The ratchet. The first ones rang like glass over a knock of wood: every click was the same chord, with the handle and the block under it.
    /// Real ones, measured: a click is a burst of some 2 ms in which the pawl chatters on the tooth, nearly all of it is over 3 kHz, it falls
    /// 13 dB in 4 ms, the next one is only half like it (the pawl never lands on the same spot) and the hand goes slow, fast, slow. Over that goes
    /// the tick the mod always had (a breath of noise and two short notes): the user missed it.
    /// </summary>
    static class Ratchet
    {
        const int SR = Scene.SR;

        /// <summary>The head of the tool: natural frequencies (Hz), how long they last (ms to 1/e), how strong.</summary>
        static readonly double[] head = { 3300, 1.0, 0.16, 3980, 1.4, 0.30, 4700, 1.0, 0.20, 6200, 1.5, 0.42, 7120, 2.4, 1.00, 8400, 1.5, 0.52, 9650, 2.5, 0.72, 10250, 2.8, 0.62, 11350, 2.3, 0.56, 12800, 1.6, 0.40, 14300, 1.4, 0.36, 15900, 1.1, 0.26 };

        /// <summary>How a kind of ratchet is: teeth passed in a swing, seconds each takes, how much of the old tick (dB against the new click).</summary>
        public sealed class Kind { public int Few, Many; public double Tooth, Was; }

        static double Any(Random r, double a, double b) { return a + (b - a) * r.NextDouble(); }

        /// <summary>One tooth. 'steel' gets the pawl chattering on it, 'was' the tick of before.</summary>
        static void Click(float[] steel, float[] was, double at, double force, double pitch, Random r)
        {
            int n = head.Length / 3, i0 = (int)(at * SR), len = Math.Min(steel.Length - i0, (int)(0.030 * SR)); if (len <= 0) return;
            var gain = new double[n]; for (int m = 0; m < n; m++) gain[m] = head[m * 3 + 2] * Math.Exp(0.55 * Dsp.Gauss(r)) * (r.NextDouble() < 0.5 ? -1 : 1);
            int hits = r.Next(3, 7); double dt = 0; var one = new double[len]; double wanted = force * Math.Exp(0.13 * Dsp.Gauss(r)); force = 1;
            for (int h = 0; h < hits; h++)
            {
                double f = force * (h == 0 ? Any(r, 0.55, 1.0) : Any(r, 0.35, 1.05) * Math.Exp(-dt / 0.0014)) * (r.NextDouble() < 0.25 ? -1 : 1), width = 1.5e-5 * Any(r, 0.7, 1.5), from = at + dt; int a = (int)Math.Ceiling(from * SR);
                for (int m = 0; m < n; m++)
                {
                    double hz = head[m * 3] * pitch * (1 + 0.006 * Dsp.Gauss(r)); if (hz > SR * 0.46) continue;
                    double w = 2 * Math.PI * hz, tau = head[m * 3 + 1] * 1e-3, g = f * gain[m] * Math.Exp(-0.5 * w * width * w * width); for (int i = a; i < i0 + len; i++) { double t = i / (double)SR - from; one[i - i0] += g * Math.Sin(w * t) * Math.Exp(-t / tau); }
                }
                for (int i = a; i < Math.Min(i0 + len, a + 260); i++) { double t = i / (double)SR - from; one[i - i0] += f * 0.55 * Dsp.Gauss(r) * Math.Exp(-t / 0.00055); }          // the many small ones, too short to be notes
                dt += Any(r, 0.00016, 0.00062);
            }
            double size = 0; foreach (double v in one) size += v * v; size = wanted * 9 / Math.Sqrt(size + 1e-12); for (int i = 0; i < len; i++) steel[i0 + i] += (float)(one[i] * size); force = wanted;      // as strong as the hand made it, whatever the notes
            double f1 = Any(r, 3150, 3750), f2 = Any(r, 4900, 5300), p1 = Any(r, 0, 6.28), p2 = Any(r, 0, 6.28);
            for (int i = i0; i < i0 + len; i++) { double t = i / (double)SR - at; if (t < 0) continue; double x = r.NextDouble() * 2 - 1; was[i] += (float)(force * (x * 0.55 + Math.Sin(2 * Math.PI * f1 * t + p1) * 0.45 + Math.Sin(2 * Math.PI * f2 * t + p2) * 0.2) * Math.Exp(-t * 420) * Math.Min(1, t * 9000)); }
        }

        /// <summary>When every tooth passes, in a swing of the hand that starts quick, runs and brakes.</summary>
        static double[] Teeth(int n, double T, Random r)
        {
            double a = Any(r, 0.45, 0.75), b = Any(r, 0.95, 1.45), sum = 0; var way = new double[601]; for (int i = 1; i <= 600; i++) { double u = (i - 0.5) / 600; sum += Math.Pow(u, a) * Math.Pow(1 - u, b); way[i] = sum; }
            var o = new double[n]; double first = Any(r, 0.25, 0.75); for (int k = 0; k < n; k++) { double want = (k + first + 0.035 * Dsp.Gauss(r) * (k > 0 && k < n - 1 ? 1 : 0)) / n * sum; int i = 1; while (i < 600 && way[i] < want) i++; o[k] = T * (i - (way[i] - want) / Math.Max(1e-12, way[i] - way[i - 1])) / 600; } Array.Sort(o); return o;
        }

        public static float[] Swing(int seed, Kind k)
        {
            var r = new Random(seed); int teeth = r.Next(k.Few, k.Many + 1); double T = teeth * k.Tooth * Any(r, 0.90, 1.12), pitch = Any(r, 0.975, 1.025), start = 0.004; double[] at = Teeth(teeth, T, r); double t0 = at[0]; for (int i = 0; i < at.Length; i++) at[i] += start - t0;
            double end = at[at.Length - 1]; int n = (int)((end + 0.085) * SR); float[] steel = new float[n], was = new float[n];
            for (int i = 0; i < at.Length; i++)
            {
                double step = i == 0 ? at[1] - at[0] : at[i] - at[i - 1], quick = Math.Min(1.3, k.Tooth / Math.Max(1e-4, step)), f = 0.50 + 0.42 * quick; Click(steel, was, at[i], f, pitch, r);
            }
            if (r.NextDouble() < 0.7) { double g = end + Any(r, 0.024, 0.040); Click(steel, was, g, 0.34 * Any(r, 0.8, 1.2), pitch, r); }          // the hand turns round: the pawl takes the slack
            // the old tick had a dull floor that a ratchet does not have
            was = Dsp.Filter(was, false, Biquad.High(2100, 0.7, SR), Biquad.High(1500, 0.7, SR)); steel = Dsp.Filter(steel, false, Biquad.High(2300, 0.6, SR));
            double es = Dsp.Rms(steel), ew = Dsp.Rms(was); var o = new float[n]; for (int i = 0; i < n; i++) o[i] = (float)(steel[i] / es + was[i] / ew * Dsp.FromDb(k.Was));
            // the pawl sliding up the teeth: hardly heard, but it is what joins the clicks
            var rub = new float[n]; double s = 0; int c = 0; for (int i = 0; i < n; i++) { double t = i / (double)SR; while (c + 1 < at.Length && at[c + 1] < t) c++; double want = t < at[0] || t > end ? 0 : 0.018 / Math.Max(0.006, c + 1 < at.Length ? at[c + 1] - at[c] : 0.03); s += (want - s) * 0.002; rub[i] = (float)(Dsp.Gauss(r) * s); }
            rub = Dsp.Filter(rub, false, Biquad.High(3800, 0.7, SR), Biquad.Low(9500, 0.7, SR)); Dsp.Add(o, rub, 0.10);
            // what comes back from the metal around: a few quick echoes and a breath of the engine bay
            var ir = new float[(int)(0.07 * SR)]; for (int i = 0; i < 9; i++) { double t = 0.0009 + 0.013 * Math.Pow(r.NextDouble(), 1.4); ir[(int)(t * SR)] += (float)(Any(r, 0.5, 1) * Math.Exp(-t / 0.006) * (r.NextDouble() < 0.5 ? -1 : 1)); } for (int i = 60; i < ir.Length; i++) ir[i] += (float)(0.035 * Dsp.Gauss(r) * Math.Exp(-i / (double)SR / 0.014));
            ir = Dsp.Filter(ir, false, Biquad.High(900, 0.7, SR), Biquad.Low(6500, 0.6, SR)); double e = 0; foreach (float v in ir) e += v * (double)v; Dsp.Add(o, Dsp.Convolve(o, ir, false), 0.24 / Math.Sqrt(e));
            o = Dsp.Filter(o, false, Biquad.High(700, 0.7, SR), Biquad.Low(17000, 0.6, SR)); for (int i = 0; i < n; i++) o[i] *= (float)(Math.Min(1, i / 20.0) * Math.Min(1, (n - 1 - i) / (0.020 * SR))); return o;
        }
    }

    static partial class Lab
    {
        /// <summary>swing out.wav few many tooth(ms) was(dB) every(s) times: a held bolt with that kind of ratchet.</summary>
        static void Swings(string[] a)
        {
            Func<int, double> v = i => double.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture); var k = new Ratchet.Kind { Few = (int)v(2), Many = (int)v(3), Tooth = v(4) / 1000, Was = v(5) }; int times = (int)v(7); var o = new float[(int)((times * v(6) + 0.35) * Scene.SR)]; var r = new Random(3);
            for (int i = 0; i < times; i++) { float[] s = Ratchet.Swing(501 + i * 17, k); double g = Dsp.FromDb(-24 - Tools.Loudest(s, Scene.SR)); int at = (int)((0.02 + i * v(6) + (i > 0 ? 0.03 * (r.NextDouble() - 0.5) : 0)) * Scene.SR); for (int j = 0; j < s.Length && at + j < o.Length; j++) o[at + j] += (float)(s[j] * g); } Wav.Write(a[1], o, Scene.SR);
        }
    }
}
