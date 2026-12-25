using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SoundLab
{
    /// <summary>Something that rings when struck: its natural frequencies, how long each lasts (seconds to fall to 1/e) and how loud.</summary>
    sealed class Body
    {
        readonly List<double[]> modes = new List<double[]>();
        public Body(params double[] fTauGain) { for (int i = 0; i + 2 < fTauGain.Length; i += 3) modes.Add(new[] { fTauGain[i], fTauGain[i + 1] * 1e-3, fTauGain[i + 2] }); }

        /// <summary>Fills in the many small modes a real piece has between the main ones: that is what makes a blow a blow and not a note.</summary>
        public Body Dense(int seed, int n, double f0, double f1, double tauMs, double gain)
        {
            var r = new Random(seed);
            for (int i = 0; i < n; i++) { double x = (i + r.NextDouble()) / n; modes.Add(new[] { f0 * Math.Pow(f1 / f0, x), tauMs * 1e-3 * (0.6 + 0.8 * r.NextDouble()), gain * (0.5 + r.NextDouble()) * (r.NextDouble() < 0.5 ? -1 : 1) }); }
            return this;
        }

        public float[] Response(int sr, double pitch, Random r)
        {
            double longest = 0; foreach (double[] m in modes) longest = Math.Max(longest, m[1]);
            var h = new double[(int)(longest * 7 * sr) + 32];
            foreach (double[] m in modes)
            {
                double f = m[0] * pitch * (1 + 0.012 * (r.NextDouble() - 0.5)); if (f > sr * 0.46) continue;
                double w = 2 * Math.PI * f / sr, d = Math.Exp(-1 / (m[1] * sr)), a = m[2] * (0.85 + 0.3 * r.NextDouble()) * Math.Pow(w, 0.45) * 0.5, ph = 0;
                double env = a; for (int i = 0; i < h.Length && Math.Abs(env) > 1e-7; i++) { h[i] += env * Math.Sin(ph); ph += w; env *= d; }
            }
            var o = new float[h.Length]; for (int i = 0; i < o.Length; i++) o[i] = (float)h[i]; return o;
        }
    }

    /// <summary>A short scene of blows, scrapes and creaks, each on its own body.</summary>
    sealed class Scene
    {
        public const int SR = 44100;
        readonly Dictionary<Body, float[]> hits = new Dictionary<Body, float[]>(); readonly float[] loose; readonly int n; public readonly Random R; readonly double pitch;
        public Scene(double seconds, int seed) { n = (int)(seconds * SR); loose = new float[n]; R = new Random(seed); pitch = 0.96 + 0.08 * R.NextDouble(); }
        public double Any(double a, double b) { return a + (b - a) * R.NextDouble(); }

        float[] On(Body b) { float[] x; if (!hits.TryGetValue(b, out x)) hits[b] = x = new float[n]; return x; }

        /// <summary>A blow: the narrower the brighter ('widthMs').</summary>
        public void Hit(Body b, double t, double force, double widthMs)
        {
            float[] x = On(b); double w = Math.Max(0.6, widthMs * 1e-3 * SR), at = t * SR; int r = (int)Math.Ceiling(w); double norm = force / w;
            for (int j = -r; j <= r; j++) { int i = (int)at + j; double u = (i - at) / w; if (i < 0 || i >= n || u <= -1 || u >= 1) continue; x[i] += (float)(norm * (0.5 + 0.5 * Math.Cos(Math.PI * u))); }
        }

        /// <summary>Rubbing: a rain of tiny contacts between two moments, stronger in the middle of the move.</summary>
        public void Rub(Body b, double t0, double t1, double force, double perSecond, double widthMs, double grain = 1.0)
        {
            double t = t0; while (t < t1) { double x = (t - t0) / (t1 - t0), env = Math.Sin(Math.PI * Math.Min(1, x * 1.02)); Hit(b, t, force * env * Math.Exp(grain * Dsp.Gauss(R) - grain * grain / 2) * (R.NextDouble() < 0.5 ? -1 : 1), widthMs * Any(0.7, 1.4)); t += -Math.Log(1 - R.NextDouble()) / perSecond; }
        }

        /// <summary>A creak: it sticks and lets go, over and over, at a rate and force that change along the way.</summary>
        public void Creak(Body b, double t0, double t1, double rate0, double rate1, double force0, double force1, double widthMs)
        {
            double t = t0; while (t < t1) { double x = (t - t0) / (t1 - t0); Hit(b, t, (force0 + (force1 - force0) * x) * Any(0.65, 1.3), widthMs * Any(0.8, 1.25)); t += Any(0.78, 1.22) / (rate0 + (rate1 - rate0) * x); }
        }

        /// <summary>Air or cloth: a puff of filtered noise.</summary>
        public void Puff(double t0, double rise, double fall, double lo, double hi, double level)
        {
            var w = new float[n]; for (int i = 0; i < n; i++) { double t = i / (double)SR - t0; if (t < 0) continue; w[i] = (float)(Dsp.Gauss(R) * level * Math.Min(1, t / rise) * Math.Exp(-Math.Max(0, t - rise) / fall)); }
            Dsp.Add(loose, Dsp.Filter(w, false, Biquad.High(lo, 0.7, SR), Biquad.Low(hi, 0.7, SR)), 1);
        }

        /// <summary>A tone that glides (air popping out of a hollow).</summary>
        public void Glide(double t0, double f0, double f1, double tau, double level) { double ph = 0; for (int i = (int)(t0 * SR); i < n; i++) { double t = i / (double)SR - t0; ph += 2 * Math.PI * (f1 + (f0 - f1) * Math.Exp(-t / (tau * 0.5))) / SR; loose[i] += (float)(level * Math.Sin(ph) * Math.Exp(-t / tau) * Math.Min(1, t / 0.0006)); } }

        /// <summary>All together, heard under an open hood: a little of the sound comes back from the metal around.</summary>
        public float[] Render(double around = 0.10)
        {
            var o = new float[n]; Dsp.Add(o, loose, 1);
            foreach (var k in hits) { float[] y = Dsp.Convolve(k.Value, k.Key.Response(SR, pitch, R), false); Dsp.Add(o, y, 1); }
            if (around > 0)
            {
                var ir = new float[(int)(0.11 * SR)]; for (int k = 0; k < 420; k++) { double t = 0.0018 + 0.10 * Math.Pow(R.NextDouble(), 1.6); ir[(int)(t * SR)] += (float)(Dsp.Gauss(R) * Math.Exp(-t / 0.020)); }
                ir = Dsp.Filter(ir, false, Biquad.High(250, 0.7, SR), Biquad.Low(5200, 0.6, SR)); double e = Math.Sqrt(ir.Sum(v => (double)v * v)); ir = Dsp.Scale(ir, around / e);
                Dsp.Add(o, Dsp.Convolve(o, ir, false), 1);
            }
            o = Dsp.Filter(o, false, Biquad.High(70, 0.7, SR), Biquad.Low(15500, 0.6, SR));
            for (int i = 0; i < n; i++) o[i] *= (float)(Math.Min(1, i / 30.0) * Math.Min(1, (n - 1 - i) / (0.012 * SR)));
            return o;
        }
    }

    /// <summary>One sound for the bank.</summary>
    sealed class Clip { public string Name; public int SR; public float[] D; public bool Loop; public double Level; public double Rpm; public int Cycles; }

    static class Tools
    {
        // ---- what things are made of
        static Body Block(int s) { return new Body(172, 16, 0.5, 318, 13, 0.7, 545, 10, 0.7, 860, 8, 0.6, 1420, 6, 0.45).Dense(s, 40, 160, 4800, 4.5, 0.20); }
        static Body Rubber(int s) { return new Body(355, 6, 0.9, 740, 4.5, 1.0, 1330, 3.2, 0.6, 2080, 2, 0.35).Dense(s, 12, 250, 3200, 1.6, 0.2); }
        static Body Heavy(int s) { return new Body(138, 22, 0.9, 226, 19, 0.9, 342, 15, 0.7, 610, 12, 0.6, 1130, 11, 0.55, 1870, 9, 0.45, 2950, 7, 0.35).Dense(s, 46, 180, 6000, 5, 0.18); }
        static Body Cover(int s) { return new Body(415, 26, 0.7, 733, 30, 0.9, 1184, 28, 1.0, 1702, 24, 0.9, 2355, 19, 0.7, 3120, 15, 0.55, 4230, 11, 0.4).Dense(s, 26, 350, 7000, 6, 0.16); }
        static Body Small(int s) { return new Body(2350, 9, 0.6, 3620, 12, 0.8, 5480, 13, 0.9, 7900, 10, 0.6, 11200, 6, 0.3).Dense(s, 18, 1400, 11000, 2.5, 0.16); }
        static Body Belt(int s) { return new Body(118, 13, 1.0, 205, 10, 0.9, 385, 7, 0.6, 720, 4, 0.35).Dense(s, 14, 150, 2400, 2.5, 0.16); }
        static Body Plastic(int s) { return new Body(238, 6, 0.5, 415, 5, 0.4, 1260, 3, 0.7, 2110, 2.8, 1.0, 3320, 2.3, 0.8, 5230, 1.7, 0.5, 8200, 1.0, 0.3).Dense(s, 14, 900, 9000, 1.0, 0.2); }

        /// <summary>A part set in place ('off' = false) or taken away: what it is made of decides how it sounds.</summary>
        static float[] Part(int seed, string kind, bool off)
        {
            var s = new Scene(kind == "cover" ? 0.62 : 0.52, seed); Body b = Block(seed);
            Body m = kind == "heavy" ? Heavy(seed) : kind == "cover" ? Cover(seed) : kind == "small" ? Small(seed) : Belt(seed); double w = kind == "heavy" ? 0.35 : kind == "cover" ? 0.16 : kind == "small" ? 0.07 : 0.9;
            if (kind == "small")
            {
                double t = 0.008; int n = s.R.Next(3, 6); for (int i = 0; i < n; i++) { s.Hit(m, t, (off ? 0.55 : 0.70) * s.Any(0.5, 1.15), w * s.Any(0.8, 1.3)); s.Hit(b, t, 0.25 * s.Any(0.5, 1), 0.2); t += s.Any(0.028, 0.075); }
                s.Rub(m, 0.01, t, 0.03, 1300, 0.07, 0.8); return s.Render(0.12);
            }
            if (kind == "belt")
            {
                double t = 0.01; for (int i = 0; i < 3; i++) { s.Hit(m, t, (1.3 - 0.3 * i) * s.Any(0.75, 1.2), w); s.Rub(Rubber(seed), t, t + 0.06, 0.12, 1400, 0.25, 0.9); t += s.Any(0.07, 0.11); }
                return s.Render(0.08);
            }
            if (off)
            {
                s.Rub(m, 0.004, 0.12, 0.10, 1400, w * 0.6, 1.0); s.Creak(b, 0.02, 0.10, 60, 110, 0.08, 0.22, 0.25);
                s.Hit(m, 0.125, 1.0, w); s.Hit(b, 0.126, 0.9, 0.3); s.Rub(m, 0.13, 0.26, 0.06, 1000, w * 0.6, 1.0); s.Hit(m, s.Any(0.21, 0.25), 0.40, w); s.Hit(m, s.Any(0.29, 0.33), 0.18, w);
            }
            else
            {
                s.Hit(m, 0.006, 0.75, w); s.Hit(b, 0.007, 0.5, 0.3); s.Rub(m, 0.02, 0.13, 0.09, 1300, w * 0.6, 1.0);
                double t = s.Any(0.135, 0.16); s.Hit(m, t, 1.35, w * 1.15); s.Hit(b, t + 0.0008, 1.3, 0.35); s.Hit(m, t + s.Any(0.035, 0.05), 0.32, w); s.Hit(m, t + s.Any(0.07, 0.09), 0.14, w);
            }
            return s.Render(kind == "cover" ? 0.14 : 0.11);
        }

        static float[] Switch(int seed, bool on)
        {
            var s = new Scene(0.16, seed); Body p = Plastic(seed);
            s.Hit(p, 0.004, 0.32, 0.10); double t = 0.004 + s.Any(0.008, 0.011); s.Hit(p, t, on ? 1.0 : 0.85, 0.06); s.Hit(p, t + 0.0016, 0.40, 0.08); s.Hit(p, t + s.Any(0.055, 0.07), 0.16, 0.14);
            return s.Render(0.06);
        }

        // ---- sounds that go on
        const int LR = 32000;

        /// <summary>White noise that repeats with the loop, coloured.</summary>
        static float[] Hum(int n, int seed, params Biquad[] fs) { var r = new Random(seed); var w = new float[n]; for (int i = 0; i < n; i++) w[i] = (float)Dsp.Gauss(r); w = Dsp.Filter(w, true, fs); return Dsp.Scale(w, 1 / Math.Max(1e-9, Dsp.Rms(w))); }

        static float[] Fan()
        {
            int n = LR * 5; float[] a = Hum(n, 1, Biquad.High(90, 0.6, LR), Biquad.Low(900, 0.5, LR), Biquad.Peak(315, 2.2, 5, LR), Biquad.Peak(690, 2.6, 4, LR), Biquad.Peak(1240, 3, 5, LR)), h = Hum(n, 2, Biquad.High(1500, 0.6, LR), Biquad.Low(5200, 0.5, LR)), slow = Hum(n, 3, Biquad.Low(2.2, 0.6, LR)), wob = Hum(n, 4, Biquad.Low(1.2, 0.6, LR));
            var o = new float[n]; double ph = 0, sec = n / (double)LR, turn = Math.Round(36.4 * sec) / sec, acc = 0; foreach (float v in wob) acc += v; double mean = acc / n;
            for (int i = 0; i < n; i++)
            {
                ph += 2 * Math.PI * (turn * (1 + 0.0035 * (wob[i] - mean))) / LR; double g = 1 + 0.07 * slow[i];
                o[i] = (float)(g * (a[i] + 0.20 * h[i] * (1 + 0.15 * Math.Cos(ph)) + 0.17 * Math.Cos(19 * ph) + 0.06 * Math.Cos(38 * ph + 1) + 0.10 * Math.Cos(ph) + 0.12 * Math.Cos(2 * ph + 1)));
            }
            Seam(o, 200); return o;
        }

        /// <summary>Rounds the tallest peaks off, as any recording does ("k" times the average level is where it starts to bend).</summary>
        public static float[] Soft(float[] d, double k) { double m = k * Dsp.Rms(d); var o = new float[d.Length]; for (int i = 0; i < d.Length; i++) o[i] = (float)(m * Math.Tanh(d[i] / m)); return o; }

        /// <summary>Rounds off the tiny step left where a loop with a drifting tone closes.</summary>
        static void Seam(float[] d, int k) { double step = d[0] - (2 * d[d.Length - 1] - d[d.Length - 2]); for (int i = 0; i < k; i++) { double w = 0.5 * (1 - i / (double)k); d[i] -= (float)(step * w); d[d.Length - 1 - i] += (float)(step * w); } }

        /// <summary>
        /// Tires on packed snow as they are heard from the seat: a dull, steady roar that swells a little with the ground. No crunches: at
        /// speed there are so many that they were taken for electrical interference (the user).
        /// </summary>
        static float[] Snow()
        {
            int n = LR * 9; float[] low = Hum(n, 11, Biquad.High(36, 0.7, LR), Biquad.Low(130, 0.6, LR), Biquad.Peak(84, 1.4, 4, LR)), mid = Hum(n, 12, Biquad.High(120, 0.6, LR), Biquad.Low(480, 0.55, LR), Biquad.Peak(230, 1.3, 3, LR)),
                air = Hum(n, 14, Biquad.High(420, 0.55, LR), Biquad.Low(1100, 0.5, LR), Biquad.Low(2300, 0.6, LR)), sl = Hum(n, 13, Biquad.Low(1.3, 0.6, LR)), wave = Hum(n, 15, Biquad.High(2.5, 0.6, LR), Biquad.Low(8, 0.6, LR));
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = (float)(1.00 * low[i] * (1 + 0.10 * sl[i]) + 0.66 * mid[i] * (1 + 0.09 * sl[i] + 0.07 * wave[i]) + 0.17 * air[i] * (1 + 0.10 * sl[i] + 0.12 * wave[i]));
            return Soft(o, 3.4);
        }

        /// <summary>Fuel running into a tank: the stream in the neck and the bubbles it drags under (each one sings by its size and rises in pitch).</summary>
        static float[] Pour()
        {
            int n = LR * 6; var r = new Random(5); var o = new float[n]; float[] st = Hum(n, 21, Biquad.High(350, 0.6, LR), Biquad.Low(2600, 0.5, LR), Biquad.Peak(640, 1.6, 5, LR)), sl = Hum(n, 22, Biquad.Low(3, 0.6, LR)), deep = Hum(n, 23, Biquad.High(80, 0.7, LR), Biquad.Low(260, 0.6, LR));
            for (int i = 0; i < n; i++) o[i] = (float)(0.42 * st[i] * (1 + 0.22 * sl[i]) + 0.30 * deep[i] * (1 + 0.3 * sl[i]));
            double t = 0;
            while (true)
            {
                t += -Math.Log(1 - r.NextDouble()) / 62; if (t >= n / (double)LR) break;
                double f = 300 * Math.Pow(7.5, Math.Pow(r.NextDouble(), 0.8)), damp = Math.PI * f * (0.030 + 2.0e-5 * f), a = 1.25 * Math.Pow(420 / f, 0.55) * Math.Exp(0.6 * Dsp.Gauss(r) - 0.3), rise = 4 + 9 * r.NextDouble(), ph = 0; int i0 = (int)(t * LR), len = (int)(6.5 / damp * LR);
                for (int j = 0; j < len; j++) { double u = j / (double)LR; ph += 2 * Math.PI * f * (1 + rise * u) / LR; o[(i0 + j) % n] += (float)(a * Math.Sin(ph) * Math.Exp(-damp * u) * Math.Min(1, u / 0.0012)); }
            }
            return Soft(Dsp.Filter(o, true, Biquad.Peak(210, 2.2, 5, LR), Biquad.Peak(480, 2.0, 4, LR), Biquad.Low(5200, 0.6, LR)), 3.0);
        }

        /// <summary>The turbine: a soft, slightly unsteady tone around 1500 Hz under the rush of its air.</summary>
        static float[] Whistle()
        {
            int n = LR * 3; float[] air = Hum(n, 31, Biquad.High(900, 0.6, LR), Biquad.Low(4600, 0.55, LR), Biquad.Peak(1500, 2.5, 6, LR)), fm = Hum(n, 32, Biquad.High(0.6, 0.6, LR), Biquad.Low(7, 0.6, LR)), am = Hum(n, 33, Biquad.Low(9, 0.6, LR)), near = Hum(n, 34, Biquad.Band(1500, 28, LR));
            var o = new float[n]; double ph = 0, mean = 0; foreach (float v in fm) mean += v; mean /= n;
            for (int i = 0; i < n; i++) { ph += 2 * Math.PI * (1500 + 5.5 * (fm[i] - mean)) / LR; double g = 1 + 0.12 * am[i]; o[i] = (float)(g * (0.30 * Math.Sin(ph) + 0.05 * Math.Sin(2 * ph + 1) + 0.03 * Math.Sin(ph * 1.5)) + 0.10 * near[i] + 0.24 * air[i]); }
            Seam(o, 200); return o;
        }

        /// <summary>The blow-off valve: compressed air let out in one breath; in the third the wheel stalls against it and it flutters.</summary>
        static float[] Blow(int k)
        {
            double len = 0.55 + 0.12 * k; int n = (int)(len * LR); var r = new Random(41 + k); var o = new float[n]; double lp = 0, bp = 0, x0 = 0, ph = 0, l2 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)LR, x = Dsp.Gauss(r), f = 700 + 3000 * Math.Exp(-t * (5.5 - k)), w = 2 * Math.Sin(Math.PI * Math.Min(f, 7000) / LR);
                lp += w * bp; double hp = x - lp - 0.95 * bp; bp += w * hp;                      // a band of noise that closes down as the pressure falls
                double env = Math.Min(1, t / 0.007) * Math.Exp(-t * (6.0 - 1.1 * k)); if (t < 0.02) env *= 1 + 0.5 * (1 - t / 0.02);
                if (k == 2) { ph += 2 * Math.PI * (27 - 17 * t / len) / LR; double c = 0.5 + 0.5 * Math.Cos(ph); env *= 0.18 + 0.82 * c * c; }
                l2 += (bp - l2) * 0.75; o[i] = (float)((l2 + 0.10 * (x - x0)) * env); x0 = x;
            }
            o = Dsp.Filter(o, false, Biquad.High(320, 0.7, LR), Biquad.Peak(1050, 1.4, 3, LR), Biquad.Low(8500, 0.6, LR));
            for (int i = 0; i < n; i++) o[i] *= (float)Math.Min(1, (n - 1 - i) / (0.03 * LR)); return o;
        }

        static void Many(List<Clip> l, string name, int count, double level, Func<int, float[]> make) { for (int i = 0; i < count; i++) l.Add(new Clip { Name = name + i, SR = Scene.SR, D = make(100 + name.Length * 131 + name[0] * 7 + name[name.Length - 1] * 3 + i * 17), Level = level }); }

        /// <summary>Everything but the engines. 'Level' = the loudest 50 ms of the clip, in dB (what the ear compares).</summary>
        public static List<Clip> All()
        {
            var l = new List<Clip>();
            // a fine-toothed ratchet (the user chose it over a coarser one and over the three ticks of before)
            var fine = new Ratchet.Kind { Few = 18, Many = 25, Tooth = 0.0085, Was = -8 };
            for (int i = 0; i < 8; i++) { float[] d = Ratchet.Swing(4482 + i * 17, fine); l.Add(new Clip { Name = "ratchet" + i, SR = Scene.SR, D = d, Level = Loudest(d, Scene.SR) - 24.2 - HeardLoudest(d, Scene.SR) + 0.9 * Math.Sin(i * 2.4) }); }
            float[] boot = Old.Boot(); l.Add(new Clip { Name = "boot0", SR = Old.BootRate, D = boot, Level = Loudest(boot, Old.BootRate) + Dsp.Db(0.45) });          // as loud as the mod always played it
            foreach (string k in new[] { "heavy", "cover", "small", "belt" }) { string kk = k; double lv = k == "small" ? -23 : k == "belt" ? -20.5 : k == "cover" ? -20 : -19; Many(l, k + "off", 2, lv, s => Part(s, kk, true)); Many(l, k + "on", 2, lv + (k == "heavy" ? 1 : 0), s => Part(s, kk, false)); }
            Many(l, "switchon", 2, -25, s => Switch(s, true)); Many(l, "switchoff", 2, -25, s => Switch(s, false));
            l.Add(new Clip { Name = "fan", SR = LR, D = Fan(), Loop = true, Level = -13.9 }); l.Add(new Clip { Name = "snow", SR = LR, D = Snow(), Loop = true, Level = -22.5 }); l.Add(new Clip { Name = "pour", SR = LR, D = Pour(), Loop = true, Level = -28 }); l.Add(new Clip { Name = "whistle", SR = LR, D = Whistle(), Loop = true, Level = -9.6 });
            for (int k = 0; k < 3; k++) l.Add(new Clip { Name = "blow" + k, SR = LR, D = Blow(k), Level = -9.1 });
            return l;
        }

        /// <summary>K-weighted level of the loudest stretch of 50 ms (short sounds) or of the whole thing (loops).</summary>
        public static double Loudest(Clip c) { return c.Loop ? Dsp.Loudness(c.D, c.SR) : Loudest(c.D, c.SR); }
        /// <summary>The same between the K and A curves: what a short bright sound is worth to the ear at the low volume the mod is played at.</summary>
        public static double HeardLoudest(float[] d, int sr)
        {
            int w = 2048; double best = -120; for (int i = 0; i + w / 2 < d.Length; i += w / 4) { var p = new float[w]; Array.Copy(d, i, p, 0, Math.Min(w, d.Length - i)); best = Math.Max(best, (Dsp.Loudness(p, sr) + Old.A(p, sr)) / 2); } return best;
        }
        public static double Loudest(float[] d, int sr)
        {
            int w = (int)(0.05 * sr); double best = -120; for (int i = 0; i + w / 2 < d.Length; i += w / 4) { var p = new float[w]; Array.Copy(d, i, p, 0, Math.Min(w, d.Length - i)); best = Math.Max(best, Dsp.Loudness(p, sr)); } return best;
        }
    }

    static partial class Lab
    {
        static void ToolSheet(string dir)
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); Directory.CreateDirectory(dir); List<Clip> all = Tools.All(); var outs = new string[all.Count];
            System.Threading.Tasks.Parallel.For(0, all.Count, i =>
            {
                Clip c = all[i]; double pk = Dsp.Peak(c.D); outs[i] = c.Name.PadRight(11) + N(c.D.Length / (double)c.SR, "0.00") + " s peak/loudest " + N(Dsp.Db(pk) - Tools.Loudest(c)) + "  " + Short(c.D, c.SR);
                Wav.Write(Path.Combine(dir, c.Name + ".wav"), Norm(c.D, 0.9), c.SR); Picture.Spectrogram(Path.Combine(dir, c.Name + ".png"), Norm(c.D, 0.9), c.SR, 230, 150, Math.Min(1.0, c.D.Length / (double)c.SR)); Picture.Wave(Path.Combine(dir, c.Name + "_w.png"), c.D, 0, Math.Min(c.D.Length, c.SR), 230, 50);
            });
            foreach (string s in outs) Console.WriteLine(s); Console.WriteLine("(" + N(w.Elapsed.TotalSeconds) + " s)");
        }
    }
}
