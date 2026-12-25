using System;
using System.Collections.Generic;

namespace SoundLab
{
    /// <summary>How the engine's shaking and breathing reach the ear: metal that rings, the cab around the listener, and what each path lets through.</summary>
    static class Paths
    {
        /// <summary>
        /// A struck or shaken metal structure: many damped vibration modes spread over a band. 'who' picks where it is excited (each cylinder
        /// excites the same modes differently). 'knee0..knee1' = the band it radiates best.
        /// </summary>
        public static float[] Metal(int seed, int who, int sr, double seconds, int modes, double f0, double f1, double knee0, double knee1, double rise, double fall, double damp0, double damp1, double same)
        {
            var common = new Random(seed); var own = new Random(seed * 31 + who * 977 + 5);
            var h = new double[(int)(seconds * sr)];
            for (int k = 0; k < modes; k++)
            {
                double x = (k + common.NextDouble()) / modes, f = f0 * Math.Pow(f1 / f0, x), z = damp0 + (damp1 - damp0) * x; z *= 0.7 + 0.6 * common.NextDouble();
                double a = same * (common.NextDouble() < 0.5 ? -1 : 1) * (0.6 + 0.8 * common.NextDouble()) + (1 - same) * (own.NextDouble() < 0.5 ? -1 : 1) * (0.6 + 0.8 * own.NextDouble()), late = 0.0004 * common.NextDouble();
                if (f < knee0) a *= Math.Pow(f / knee0, rise / 6.02); if (f > knee1) a *= Math.Pow(f / knee1, -fall / 6.02);
                double w = 2 * Math.PI * f, wd = w * Math.Sqrt(1 - z * z); int at = (int)(late * sr);
                a *= z * 40;                                                 // the same energy whatever the damping
                double re = Math.Exp(-z * w / sr), cr = re * Math.Cos(wd / sr), ci = re * Math.Sin(wd / sr), yr = a, yi = 0;
                for (int i = at; i < h.Length; i++) { h[i] += yi; double t = yr * cr - yi * ci; yi = yr * ci + yi * cr; yr = t; if (yr * yr + yi * yi < 1e-14) break; }
            }
            var o = new float[h.Length]; for (int i = 0; i < o.Length; i++) o[i] = (float)h[i];
            return o;
        }

        /// <summary>Evens out a response: its third-octave levels are brought to the shape asked for (1 = fully), the fine ringing stays.</summary>
        public static float[] Even(float[] h, int sr, double strength, double lo, double hi, Func<double, double> want)
        {
            int size = Fft.Pow2(Math.Max(4096, h.Length * 2)), nb = (int)(3 * Math.Log(hi / lo, 2)) + 1; double[] goal = null;
            for (int round = 0; round < 4; round++)
            {
                var re = new double[size]; var im = new double[size]; for (int i = 0; i < h.Length; i++) re[i] = h[i];
                Fft.Run(re, im, false);
                var lev = new double[nb]; double avg = 0;
                for (int k = 0; k < nb; k++)
                {
                    double f = lo * Math.Pow(2, k / 3.0); int a = (int)(f / 1.122 * size / sr), b = Math.Max(a + 1, (int)(f * 1.122 * size / sr)); double e = 0;
                    for (int i = a; i < b; i++) e += re[i] * re[i] + im[i] * im[i]; lev[k] = 10 * Math.Log10(e / (b - a) + 1e-20) - want(f); avg += lev[k] / nb;
                }
                if (goal == null) { goal = new double[nb]; for (int k = 0; k < nb; k++) goal[k] = avg + (1 - strength) * (lev[k] - avg); }
                var fs = new Biquad[nb]; for (int k = 0; k < nb; k++) fs[k] = Biquad.Peak(lo * Math.Pow(2, k / 3.0), 3.6, Math.Max(-9, Math.Min(9, 0.7 * (goal[k] - lev[k]))), sr);
                h = Dsp.Filter(h, false, fs);
            }
            return h;
        }

        /// <summary>
        /// The inside of a cab, by the images of the source in its walls: what makes a small closed space sound closed. Each bounce loses
        /// some of everything and more of the highs.
        /// </summary>
        public static float[] Cab(int sr, double seconds, double lx, double ly, double lz, double[] src, double[] ear, double absorb, double dull, int seed)
        {
            int n = (int)(seconds * sr); var h = new double[n]; const double c = 335; var rnd = new Random(seed);
            int mx = (int)(c * seconds / (2 * lx)) + 1, my = (int)(c * seconds / (2 * ly)) + 1, mz = (int)(c * seconds / (2 * lz)) + 1;
            double keep = Math.Sqrt(1 - absorb);
            // one low-pass per number of bounces: groups of equal order are added apart and filtered together
            const int G = 24; var g = new double[G][]; for (int k = 0; k < G; k++) g[k] = new double[n];
            for (int ix = -mx; ix <= mx; ix++) for (int iy = -my; iy <= my; iy++) for (int iz = -mz; iz <= mz; iz++)
                for (int q = 0; q < 8; q++)
                {
                    double x = 2 * ix * lx + ((q & 1) == 0 ? src[0] : -src[0]) - ear[0], y = 2 * iy * ly + ((q & 2) == 0 ? src[1] : -src[1]) - ear[1], z = 2 * iz * lz + ((q & 4) == 0 ? src[2] : -src[2]) - ear[2];
                    int b = Math.Abs(ix - (q & 1)) + Math.Abs(ix) + Math.Abs(iy - ((q >> 1) & 1)) + Math.Abs(iy) + Math.Abs(iz - ((q >> 2) & 1)) + Math.Abs(iz);
                    double d = Math.Sqrt(x * x + y * y + z * z), t = d / c * sr * (b == 0 ? 1 : 1 + 0.012 * (rnd.NextDouble() - 0.5));   // walls are not perfect planes
                    int i = (int)t; if (i >= n - 1) continue;
                    double a = Math.Pow(keep, b) / Math.Max(0.35, d), fr = t - i; int o = Math.Min(b, G - 1);
                    g[o][i] += a * (1 - fr); g[o][i + 1] += a * fr;
                }
            for (int k = 0; k < G; k++)
            {
                double al = 1 / (1 + dull * k), y = 0;                       // the more bounces the duller
                for (int i = 0; i < n; i++) { y += (g[k][i] - y) * al; h[i] += y; }
            }
            var ev = new float[n]; for (int i = 0; i < n; i++) ev[i] = (float)h[i]; ev = Even(ev, sr, 0.6, 150, 8000, f => -1.2 * Math.Log(f / 500, 2)); for (int i = 0; i < n; i++) h[i] = ev[i];
            // the first arrival sets the level; the start is moved to time zero
            int first = 0; while (first < n && Math.Abs(h[first]) < 1e-9) first++;
            double e = 0; for (int i = 0; i < n; i++) e += h[i] * h[i];
            var r = new float[n - first]; double s = 1 / Math.Sqrt(e);
            // thin panels and windows give way to the lowest notes: there the space does not ring, the sound simply arrives
            double kl = 1 - Math.Exp(-2 * Math.PI * 170 / sr), lp = 0, ld = 0;
            for (int i = 0; i < r.Length; i++)
            {
                double fade = Math.Min(1, (r.Length - i) / (0.15 * r.Length)), v = h[first + i] * s * fade;
                lp += (v - lp) * kl; ld += ((i == 0 ? 1.0 : 0) - ld) * kl; r[i] = (float)(v - lp + ld);
            }
            return r;
        }
    }

    /// <summary>One knock, tick or thud somewhere in the engine's cycle.</summary>
    struct Blow { public double at, force, width; public int who; }

    /// <summary>What the ear gets of an engine from one place (the driver's seat or beside it).</summary>
    sealed class Listener
    {
        public double Exhaust, Body, Knock, Ticks, Intake, Hiss, Fan, Gears, Leak, Starter;   // level of each path (dB)
        public double LeakFrom = 180, LeakCut = 0, ExhaustTilt = 0, ExhaustCut = 400, IntakeCut = 900, BodyCut = 160, MetalCut = 6000, MetalShelf = 0;
        public double[] Cab;                                                 // length, height, width; null = outdoors
        public double Absorb = 0.4, Dull = 0.25, Low = 32, Drive = 0;
        public double[] Muffle, Shell;                                       // what the packing of the silencer does to the exhaust, and the walls of the pipe to what goes through them: frequency, width (Q), dB, one after the other
    }

    static class Mixer
    {
        const int SR = 32000;

        /// <summary>The moments (in samples) at which cylinder 'c' passes 'deg' degrees after its firing dead centre.</summary>
        static List<double> When(Stems s, double offset, double deg)
        {
            var l = new List<double>(); int n = s.Theta.Length; double want = (offset + deg) % 720; if (want < 0) want += 720;
            for (int i = s.Loop ? 0 : 1; i < n; i++)
            {
                double a = s.Theta[(i - 1 + n) % n] - want, b = s.Theta[i] - want;
                if (a > 360) a -= 720; if (a < -360) a += 720; if (b > 360) b -= 720; if (b < -360) b += 720;
                if (a < 0 && b >= 0 && b - a < 90) l.Add(i - 1 + a / (a - b));
            }
            return l;
        }

        static float[] Strike(Stems s, List<Blow> blows, int who)
        {
            var o = new float[s.Theta.Length];
            foreach (Blow b in blows)
            {
                if (b.who != who) continue;
                double w = b.width * SR; int r = (int)Math.Ceiling(w);
                for (int j = -r; j <= r; j++)
                {
                    int i = (int)Math.Floor(b.at) + j; double x = (i - b.at) / w; if (x <= -1 || x >= 1) continue;
                    int k = i; if (s.Loop) k = ((k % o.Length) + o.Length) % o.Length; else if (k < 0 || k >= o.Length) continue;
                    o[k] += (float)(b.force * (0.5 + 0.5 * Math.Cos(Math.PI * x)));
                }
            }
            return o;
        }

        static float[] Noise(Stems s, int seed, double lo, double hi)
        {
            var r = new Random(seed); var w = new float[s.Theta.Length]; for (int i = 0; i < w.Length; i++) w[i] = (float)Dsp.Gauss(r);
            w = Dsp.Filter(w, s.Loop, Biquad.High(lo, 0.7, SR), Biquad.Low(hi, 0.7, SR)); return Dsp.Scale(w, 1 / Math.Max(1e-9, Dsp.Rms(w)));
        }

        static float[] Diff(float[] d, bool loop) { var o = new float[d.Length]; for (int i = 0; i < d.Length; i++) o[i] = i > 0 ? d[i] - d[i - 1] : loop ? d[0] - d[d.Length - 1] : 0; return o; }

        /// <summary>Every path of the engine to one ear. 'parts' (may be null) receives each path by itself, for measuring.</summary>
        public static float[] Mix(Spec sp, Stems s, Listener e, int seed, Dictionary<string, float[]> parts)
        {
            int n = s.Theta.Length; bool loop = s.Loop, two = sp.Two; var rnd = new Random(seed);
            var off = new double[sp.NC]; for (int k = 0; k < sp.NC; k++) off[sp.Order[k]] = 720.0 * k / sp.NC;
            var front = new float[n]; var rear = new float[n];
            Action<string, float[], double, bool> put = (name, d, db, back) =>
            {
                double g = Dsp.FromDb(db); Dsp.Add(back ? rear : front, d, g);
                if (parts != null) parts[name] = Dsp.Scale(d, g);
            };

            // exhaust: the changing flow at the tail pipe, plus the rush of its jet
            float[] ex = Dsp.Filter(s.Exh, loop, Biquad.High(e.Low, 0.7, SR), Biquad.HighShelf(260, e.ExhaustTilt, SR), Biquad.Low(e.ExhaustCut, 0.55, SR));
            if (e.Muffle != null) for (int i = 0; i + 2 < e.Muffle.Length; i += 3) ex = Dsp.Filter(ex, loop, Biquad.Peak(e.Muffle[i], e.Muffle[i + 1], e.Muffle[i + 2], SR));
            float[] jet = Noise(s, seed + 1, 250, 3800);
            for (int i = 0; i < n; i++) { double v = Math.Abs(s.Tail[i]) / 40.0; jet[i] = (float)(jet[i] * v * v * v * 0.25); }
            Dsp.Add(ex, Dsp.Filter(jet, loop, Biquad.Low(e.ExhaustCut * 3, 0.6, SR)), 1);
            put("exhaust", ex, e.Exhaust, true);
            // the front pipe and its joints also let some of the raw pulses out
            float[] leak = Dsp.Filter(Diff(s.Pipe, loop), loop, Biquad.High(e.LeakFrom, 0.7, SR), Biquad.Low(e.LeakCut > 0 ? e.LeakCut : e.IntakeCut * 1.6, 0.6, SR));
            if (e.Shell != null) for (int i = 0; i + 2 < e.Shell.Length; i += 3) leak = Dsp.Filter(leak, loop, Biquad.Peak(e.Shell[i], e.Shell[i + 1], e.Shell[i + 2], SR));
            put("leak", Dsp.Scale(leak, 1e-3), e.Leak, false);

            // the block shaken by the gas pressure: the slow part through the mounts into the body, the sharp part as knock through the metal
            var body = new float[n]; var knock = new float[n];
            for (int c = 0; c < sp.NC; c++)
            {
                float[] p = Dsp.Filter(s.Cyl[c], loop, Biquad.High(18, 0.7, SR));
                double w = 0.75 + 0.5 * new Random(seed + 40 + c).NextDouble();
                Dsp.Add(body, p, 1e-6 * w);
                float[] j = Diff(Diff(p, loop), loop);
                // the air-cooled one has thin fins all around: they ring higher and longer than an iron block with water in it
                if (two) knock = Sum(knock, Dsp.Convolve(Dsp.Scale(j, 1e-4), Paths.Even(Paths.Metal(411, c, SR, 0.07, 90, 420, 9000, 1500, 3600, 4, 9, 0.030, 0.011, 1), SR, 0.55, 420, 9000, f => f < 1500 ? 4 * Math.Log(f / 1500, 2) : f > 3600 ? -9 * Math.Log(f / 3600, 2) : 0), loop));
                else knock = Sum(knock, Dsp.Convolve(Dsp.Scale(j, 1e-4), Paths.Even(Paths.Metal(301, c, SR, 0.06, 120, 260, 7000, 700, 2300, 3, 10, 0.055, 0.022, 0.55), SR, 0.75, 300, 7000, f => f < 700 ? 3 * Math.Log(f / 700, 2) : f > 2300 ? -10 * Math.Log(f / 2300, 2) : 0), loop));
            }
            // an inline four also shakes twice a turn by the weight of its pistons, more the faster it turns
            if (sp.NC == 4) for (int i = 0; i < n; i++) { double q = s.Omega[i] / 300; body[i] += (float)(0.9 * q * q * Math.Cos(2 * s.Theta[i] * Math.PI / 180)); }
            // a single one shakes the whole machine once a turn
            if (two) for (int i = 0; i < n; i++) { double q = s.Omega[i] / 420; body[i] += (float)(0.7 * Math.Min(1.6, q * q) * Math.Cos(s.Theta[i] * Math.PI / 180)); }
            put("body", Dsp.Filter(body, loop, Biquad.High(e.Low, 0.7, SR), Biquad.Low(e.BodyCut, 0.6, SR), Biquad.Low(e.BodyCut * 1.7, 0.6, SR)), e.Body, false);
            for (int i = 0; i < n; i++) knock[i] *= (float)Math.Min(4, Math.Pow(Math.Max(20, Math.Abs(s.Omega[i])) / (sp.Diesel ? 105.0 : two ? 330.0 : 200.0), sp.Diesel ? -0.7 : -0.9));   // the knock grows much faster than the ear likes: held back
            put("knock", Metal(knock, e, loop), e.Knock, false);

            // valves landing on their seats and lifters taking up their play, the pistons slapping over, injectors (diesel)
            var blows = new List<Blow>();
            for (int c = 0; c < sp.NC; c++)
            {
                double own = 0.7 + 0.6 * new Random(seed + 90 + c).NextDouble();
                Action<double, double, double> ev = (deg, force, width) =>
                {
                    foreach (double t in When(s, off[c], deg))
                    {
                        double rev = Math.Abs(s.Omega[(int)Math.Min(n - 1, Math.Max(0, t))]) / 100;
                        blows.Add(new Blow { at = t + (rnd.NextDouble() - 0.5) * 4, force = force * own * (0.75 + 0.5 * rnd.NextDouble()) * Math.Pow(rev, 0.75), width = width, who = c });
                    }
                };
                if (two)
                    // no valves: the rings pass over the edges of the ports, the reed slaps shut, the piston knocks from one side to the other
                    for (int turn = 0; turn < 720; turn += 360) { ev(turn + sp.EVO, 0.35, 0.00016); ev(turn + sp.IVO, 0.22, 0.00016); ev(turn + 360 - sp.EVO, 0.30, 0.00016); ev(turn + 72, 0.45, 0.00022); ev(turn + 352, 0.40, 0.00030); ev(turn + 190, 0.30, 0.00035); }
                else { ev(sp.IVC - 4, 1.0, 0.00013); ev(sp.EVC - 4, 0.9, 0.00013); ev(sp.IVO + 6, 0.45, 0.00018); ev(sp.EVO + 6, 0.65, 0.00018); }
                for (int turn = 0; turn < (two ? 720 : 360); turn += 360) foreach (double t in When(s, off[c], turn + 9))
                {
                    double pr = s.Cyl[c][(int)Math.Min(n - 1, Math.Max(0, t))] / 5e6;
                    blows.Add(new Blow { at = t, force = 0.9 * own * pr * (0.8 + 0.4 * rnd.NextDouble()), width = 0.00045, who = c });
                }
                if (sp.Diesel) ev(-9, 0.55, 0.00010);
            }
            var ticks = new float[n];
            for (int c = 0; c < sp.NC; c++) ticks = Sum(ticks, Dsp.Convolve(Strike(s, blows, c), Paths.Even(Paths.Metal(733, c, SR, 0.05, 150, 420, 11500, 1700, 4200, 8, 8, 0.060, 0.026, 0.45), SR, 0.75, 450, 11000, f => f < 1700 ? 8 * Math.Log(f / 1700, 2) : f > 4200 ? -8 * Math.Log(f / 4200, 2) : 0), loop));
            put("ticks", Metal(ticks, e, loop), e.Ticks, false);

            // intake: the pulses at its mouth and the hiss of the throttle
            put("intake", Dsp.Filter(s.Intake, loop, Biquad.High(e.Low, 0.7, SR), Biquad.Low(e.IntakeCut, 0.6, SR)), e.Intake, false);
            float[] hiss = Noise(s, seed + 2, 500, 5200); double jm = 1e-9; foreach (float v in s.Throttle) jm = Math.Max(jm, Math.Abs(v));
            double th = sp.Diesel ? 1.0 / 60 : 1.0 / 450; for (int i = 0; i < n; i++) hiss[i] *= (float)Math.Min(3, Math.Abs(s.Throttle[i]) * th);
            put("hiss", Metal(hiss, e, loop), e.Hiss, false);

            // fan, belts and gears: air and meshing teeth that follow the crank
            float[] fan = Noise(s, seed + 3, 140, 1500), belt = Noise(s, seed + 4, 900, 6000); var gear = new float[n];
            double turns = 0, prev = s.Theta[0]; int teeth = sp.Diesel ? 43 : 0; var gn = Noise(s, seed + 5, 8, 60);
            for (int i = 0; i < n; i++)
            {
                double q = Math.Abs(s.Omega[i]) / 200, a = s.Theta[i] * Math.PI / 180;
                if (two)
                {
                    // a small fast fan in its housing, driven by a belt: it whirs, and its blades whistle with the revs
                    double v = Math.Pow(q / 2, 2.2); fan[i] = (float)(v * (fan[i] * 0.55 + belt[i] * 0.60 + 0.42 * Math.Cos(20.5 * a) * (1 + 0.35 * gn[i]) + 0.16 * Math.Cos(41 * a + 1) + 0.10 * gn[i] * Math.Cos(61.5 * a + 2))); continue;
                }
                fan[i] = (float)(fan[i] * Math.Pow(q, 1.7) * (1 + 0.35 * Math.Cos(6.5 * a + 1)) + 0.25 * Math.Pow(q, 1.7) * Math.Cos(6.5 * a));
                fan[i] += (float)(belt[i] * 0.22 * Math.Pow(q, 1.3) * (1 + 0.5 * Math.Cos(2 * a) + 0.25 * Math.Cos(a + 2)));
                if (teeth > 0) gear[i] = (float)(Math.Pow(q, 1.4) * (1 + 0.45 * Math.Cos(sp.NC / 2.0 * a) + 0.35 * gn[i]) * (Math.Cos(teeth * a) + 0.45 * Math.Cos(2 * teeth * a + 1) + 0.2 * Math.Cos(3 * teeth * a + 2)));
            }
            put("fan", Metal(fan, e, loop), e.Fan, false);
            if (teeth > 0) put("gears", Metal(gear, e, loop), e.Gears, false);

            // the starting cord: a rope running off its pulley under a metal lid (it zips, higher the faster), then the spring winding it back
            if (s.Cord != null)
            {
                var rope = Noise(s, seed + 6, 900, 7000); var wob = Noise(s, seed + 7, 20, 260); var lid = new float[n]; double ph = 0, pw = 0;
                for (int i = 0; i < n; i++)
                {
                    double c = s.Cord[i], v = Math.Abs(c) / 60; if (v < 0.02) continue; bool back = c < 0; ph += 2 * Math.PI * Math.Abs(c) * 0.066 / 0.0034 / SR; pw += Math.Abs(c) * 3 / SR;
                    double zip = Math.Cos(ph + 1.3 * wob[i]) * 0.55 + 0.25 * Math.Cos(2 * ph + 2.1 * wob[i]) + rope[i] * 0.60, tick = Math.Exp(-(pw / (2 * Math.PI) % 1) * 16) * rope[i];
                    lid[i] = (float)(Math.Pow(v, 1.3) * (back ? 0.42 * zip + 0.75 * tick : zip));
                }
                put("cord", Metal(Dsp.Convolve(lid, Paths.Even(Paths.Metal(911, 0, SR, 0.05, 110, 380, 9500, 900, 3800, 5, 8, 0.050, 0.026, 1), SR, 0.7, 380, 9000, f => f < 900 ? 5 * Math.Log(f / 900, 2) : f > 3800 ? -8 * Math.Log(f / 3800, 2) : 0), false), e, false), e.Starter, false);
            }

            // the starter: its pinion's teeth follow the crank, the motor sings with its speed and groans under each compression
            if (s.Crank != null)
            {
                int ring = sp.Diesel ? 138 : 129, pin = sp.Diesel ? 11 : 10; double mt = 0, wm = 0, was = -1; var st = new float[n]; var brush = Noise(s, seed + 6, 1100, 7500);
                double load = 0;
                for (int i = 0; i < n; i++)
                {
                    double c = s.Crank[i]; bool on = c >= 0; if (on) { wm = Math.Abs(s.Omega[i]) * ring / pin; load += (c - load) / (0.004 * SR); } else { wm *= Math.Exp(-1.0 / (0.16 * SR)); load *= 1 - 1 / (0.01 * SR); }
                    mt = (mt + wm / SR) % (2 * Math.PI * 1000); double q = wm / 300, tq = Math.Pow(q, 0.8);
                    double teeth2 = (0.10 + 0.90 * load) * (Math.Cos(pin * mt) + 0.7 * Math.Cos(2 * pin * mt + 1) + 0.45 * Math.Cos(3 * pin * mt + 2) + 0.3 * Math.Cos(4 * pin * mt + 0.5)) * (1 + 0.25 * Math.Cos(mt));
                    double arm = 0.22 * (Math.Cos(29 * mt) + 0.5 * Math.Cos(58 * mt + 1)) + 0.30 * Math.Cos(4 * mt) + 0.2 * Math.Cos(2 * mt + 1);
                    st[i] = (float)(tq * (teeth2 + arm + 0.55 * brush[i] * (0.35 + 0.65 * load) * (1 + 0.4 * Math.Cos(4 * mt))));
                    was = c;
                }
                put("starter", Metal(Dsp.Convolve(st, Paths.Even(Paths.Metal(911, 0, SR, 0.05, 110, 300, 9000, 700, 3200, 5, 8, 0.055, 0.030, 1), SR, 0.7, 300, 8000, f => f < 700 ? 5 * Math.Log(f / 700, 2) : f > 3200 ? -8 * Math.Log(f / 3200, 2) : 0), false), e, false), e.Starter, false);
            }
            if (s.Knocks.Count > 0)
            {
                var kl = new List<Blow>(); foreach (double[] k in s.Knocks) kl.Add(new Blow { at = k[0] * SR, force = k[1], width = k[2], who = 0 });
                put("clack", Metal(Dsp.Convolve(Strike(s, kl, 0), Paths.Even(Paths.Metal(917, 0, SR, 0.12, 90, 160, 8000, 500, 2600, 5, 9, 0.035, 0.020, 1), SR, 0.6, 200, 8000, f => f > 2600 ? -9 * Math.Log(f / 2600, 2) : 0), false), e, false), e.Starter + (two ? 12 : 17), false);
            }

            // the place it is heard from
            float[] o;
            if (e.Cab != null)
            {
                double L = e.Cab[0], H = e.Cab[1], W = e.Cab[2]; double[] ear = { Math.Min(0.75, L * 0.55), H * 0.72, W * 0.26 };
                float[] f = Dsp.Convolve(front, Paths.Cab(SR, L > 4 ? 0.30 : 0.12, L, H, W, new[] { 0.04, H * 0.22, W * 0.5 }, ear, e.Absorb, e.Dull, 3), loop);
                float[] r = Dsp.Convolve(rear, Paths.Cab(SR, L > 4 ? 0.30 : 0.12, L, H, W, new[] { L * 0.92, 0.05, W * 0.62 }, ear, e.Absorb, e.Dull, 4), loop);
                o = Sum(f, r);
            }
            else
            {
                // outdoors: the engine through the grille and the ground's reflection
                o = Sum(front, rear); var ground = new float[90]; ground[0] = 1; ground[41] = 0.45f; ground[42] = 0.2f; o = Dsp.Convolve(o, ground, loop);
            }
            if (o.Length > n) Array.Resize(ref o, n);
            if (e.Drive > 0) { double k = e.Drive / Dsp.Rms(o) * 0.35; for (int i = 0; i < n; i++) o[i] = (float)(Math.Tanh(o[i] * k) / k); }
            return o;
        }

        static float[] Metal(float[] d, Listener e, bool loop) { return Dsp.Filter(d, loop, Biquad.Low(e.MetalCut, 0.6, SR), Biquad.HighShelf(1200, e.MetalShelf, SR)); }
        static float[] Sum(float[] a, float[] b) { var o = new float[Math.Max(a.Length, b.Length)]; for (int i = 0; i < o.Length; i++) o[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0); return o; }
    }
}
