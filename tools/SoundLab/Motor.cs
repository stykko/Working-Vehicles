using System;
using System.Collections.Generic;

namespace SoundLab
{
    /// <summary>What an engine is: sizes, timing and pipes. Angles in crank degrees after the firing dead centre (0..720).</summary>
    sealed class Spec
    {
        public string Name; public bool Diesel, Two, Injected;                         // Two: a two-stroke (EVO, IVO = exhaust and transfer ports, degrees after the top)
        public double ExWide, TrWide, CaseRatio, ReedArea;                   // two-stroke: widths of its ports (m), how much the crankcase squeezes, the reed (m2)
        public int NC; public double Bore, Stroke, Rod, CR;
        public int[] Order;                                                  // cylinders in the order they fire
        public double EVO, EVC, IVO, IVC, ExDia, ExLift, InDia, InLift, Cd = 0.65;
        public double[] Primary, Runner; public double PrimaryDia, RunnerDia;
        public double CollectorV, PlenumV, AirboxV, TurbineArea;
        public Piece[] Pipe, Hose, Snorkel;
        public int[] Bank;                                                   // a V engine: which of its two manifolds each cylinder breathes into (null = one for all)
        public Piece[] Pipe2; public double Far = 1;                         // the second bank's own exhaust, and how much of it is heard (its tail is on the far side)
        public double Inertia, Friction0, Friction1;                         // kg m2, N m, N m per rad/s
        public double[] Trim;                                                // each cylinder a little different
        public double WallHot = 560, WallPipe = 440;
    }

    /// <summary>How it is being run.</summary>
    sealed class Duty
    {
        public double Map = 0.4;                                             // gasoline: manifold pressure (bar) the throttle is set for
        public double Boost = 1.0, Fuel = 0.12;                              // diesel: charge pressure (bar), fuel (1 = full load)
        public double Vary = 0.10, Phase = 3.0;                              // cycle to cycle: burn length (fraction), timing (degrees)
        public double Miss = 0;                                              // chance of a very weak burn
        public double Open = 0.5;                                            // two-stroke: how open the carburetor is (0..1)
    }

    /// <summary>The recorded signals of a run, 32 kHz.</summary>
    sealed class Stems
    {
        public int SR = 32000, NC; public double Rpm; public int Cycles; public bool Loop;
        public float[] Exh, Tail, Intake, Throttle, Pipe, Theta;             // tail flow change, tail speed, intake flow change, throttle jet, pressure in the front pipe, crank angle (degrees, float is enough modulo 720)
        public float[][] Cyl;                                                // cylinder pressures (Pa)
        public float[] Omega;                                                // rad/s
        public string Info = "";
        public float[] Crank;                                                // starter motor: its load 0..1 while engaged, -1 otherwise (null = no starter)
        public float[] Cord;                                                 // starting cord: speed of its pulley (rad/s), negative while it winds back
        public List<double[]> Knocks = new List<double[]>();                 // single blows: time (s), force, width (s)
    }

    /// <summary>A running engine: cylinders, valves, burning, and the gas in every pipe.</summary>
    sealed class Motor
    {
        public const int SR = 96000, Down = 3;
        const double Dt = 1.0 / SR, Dx = 0.016;
        readonly Spec s; readonly Duty d; readonly Random rnd;
        readonly double ap, vc, crankR;
        readonly double[] offset, m, E, fresh, vPrev, burnPrev, heat, burnStart, burnLen, pre, thPrev;
        readonly long[] cycleOf;
        readonly Duct[] exh, run; readonly Duct pipe, hose, snorkel;
        readonly Volume[] coll; readonly Volume plenum, airbox, turbineOut; readonly Duct pipe2;
        double throttle, mapAvg;
        public double Theta, Omega, Heat = 1; public bool Locked, Ignition = true, FuelOn = true;
        readonly double[,] rBurn, rPhase, rCharge; readonly int cycles;
        double lastTail, lastMouth, exFlow, inFlow;
        double gasTorque;

        public Motor(Spec spec, Duty duty, int seed, long tableLen, int cycleCount, bool loop)
        {
            s = spec; d = duty; rnd = new Random(seed); cycles = Math.Max(1, cycleCount);
            int n = s.NC; crankR = s.Stroke / 2; ap = Math.PI * 0.25 * s.Bore * s.Bore; vc = ap * s.Stroke / (s.CR - 1);
            offset = new double[n]; m = new double[n]; E = new double[n]; fresh = new double[n]; vPrev = new double[n]; burnPrev = new double[n]; heat = new double[n];
            burnStart = new double[n]; burnLen = new double[n]; pre = new double[n]; thPrev = new double[n]; cycleOf = new long[n];
            for (int k = 0; k < n; k++) offset[s.Order[k]] = 720.0 * k / n;
            rBurn = new double[cycles, n]; rPhase = new double[cycles, n]; rCharge = new double[cycles, n];
            for (int c = 0; c < cycles; c++)
                for (int k = 0; k < n; k++)
                {
                    double g = Dsp.Gauss(rnd);
                    rBurn[c, k] = Math.Max(0.6, 1 + d.Vary * g); rPhase[c, k] = d.Phase * (0.6 * g + 0.8 * Dsp.Gauss(rnd)); rCharge[c, k] = Math.Max(0.2, 1 + 0.35 * d.Vary * Dsp.Gauss(rnd));
                    if (rnd.NextDouble() < d.Miss) rCharge[c, k] *= 0.15 + 0.35 * rnd.NextDouble();
                }
            double gx = 1.33, gi = 1.4, Th = 850, map = s.Diesel ? d.Boost * 1e5 : d.Map * 1e5;
            exh = new Duct[n]; run = new Duct[n];
            for (int c = 0; c < n; c++)
            {
                exh[c] = new Duct(Dx, gx, Th, Gas.Patm, new Piece(s.Primary[c], s.PrimaryDia, s.WallHot, 0.035));
                run[c] = new Duct(Dx, gi, 310, map, new Piece(s.Runner[c], s.RunnerDia, 320, 0.03));
            }
            int nc = s.TurbineArea > 0 || s.Bank != null ? 2 : 1;
            coll = new Volume[nc]; for (int k = 0; k < nc; k++) coll[k] = new Volume(s.CollectorV / nc, gx, Gas.Patm, Th, s.WallHot, 6);
            if (s.TurbineArea > 0) turbineOut = new Volume(0.0015, gx, Gas.Patm, Th * 0.9, s.WallHot, 4);
            pipe = new Duct(Dx, gx, 650, Gas.Patm, s.Pipe);
            if (s.Pipe2 != null) pipe2 = new Duct(Dx, gx, 650, Gas.Patm, s.Pipe2);
            plenum = new Volume(s.PlenumV, gi, map, 310, 315, 2);
            hose = new Duct(Dx, gi, Gas.Tatm + 15, s.Diesel ? map : Gas.Patm, s.Hose) { Relaxed = true };
            if (!s.Diesel) { airbox = new Volume(s.AirboxV, gi, Gas.Patm, Gas.Tatm + 8, Gas.Tatm + 10, 1); snorkel = new Duct(Dx, gi, Gas.Tatm + 5, Gas.Patm, s.Snorkel); }
            // turbulence: at the front pipe, wherever the exhaust pipe widens or narrows, near the tail, and in the intake
            int len = (int)Math.Max(1, tableLen);
            foreach (Duct q in pipe2 == null ? new[] { pipe } : new[] { pipe, pipe2 })
            {
                Spot(q, 2, 0.003, len, 90, 3200, loop);
                for (int i = 2; i < q.N - 2; i++) if (Math.Abs(q.A[i] - q.A[i - 1]) > 0.4 * Math.Min(q.A[i], q.A[i - 1])) { bool wide = q.A[i] > q.A[i - 1]; Spot(q, wide ? i - 1 : i, 0.005, len, 70, 2600, loop); }
                Spot(q, q.N - 6, 0.002, len, 120, 4200, loop);
            }
            Spot(hose, hose.N / 3, 0.008, len, 120, 5000, loop);
            if (snorkel != null) { Spot(snorkel, 3, 0.008, len, 120, 4500, loop); Spot(snorkel, snorkel.N - 3, 0.005, len, 200, 5000, loop); }
            for (int c = 0; c < n; c++)
            {
                double th = Local(c, 0), T = 500, p0 = 1.1e5; vPrev[c] = Vol(th); thPrev[c] = th; cycleOf[c] = -1; m[c] = p0 * vPrev[c] / (Gas.R * T); E[c] = p0 * vPrev[c] / 0.35; NewCycle(c, 0);
            }
            throttle = s.Diesel ? 0 : Math.Max(1e-5, map / (Gas.R * 310) * ap * s.Stroke * n * 0.8 * 10 / 250);
            mapAvg = map;
        }

        void Spot(Duct q, int cell, double gain, int len, double lo, double hi, bool loop)
        {
            var w = new float[len]; for (int i = 0; i < len; i++) w[i] = (float)Dsp.Gauss(rnd);
            w = Dsp.Filter(w, loop, Biquad.High(lo, 0.7, SR), Biquad.Low(hi, 0.6, SR), Biquad.Low(hi * 1.6, 0.6, SR));
            double r = Dsp.Rms(w); for (int i = 0; i < len; i++) w[i] = (float)(w[i] / r);
            q.Turbs.Add(new Duct.Turb { cell = Math.Max(1, Math.Min(q.N - 2, cell)), gain = gain, noise = w });
        }

        double Local(int c, double theta) { double t = (theta - offset[c]) % 720.0; return t < 0 ? t + 720 : t; }

        double Vol(double th)
        {
            double a = th * Math.PI / 180, sn = crankR * Math.Sin(a);
            return vc + ap * (crankR * (1 - Math.Cos(a)) + s.Rod - Math.Sqrt(s.Rod * s.Rod - sn * sn));
        }

        double DxDth(double th)                                              // piston speed per radian
        {
            double a = th * Math.PI / 180, sn = Math.Sin(a), cs = Math.Cos(a);
            return crankR * sn + crankR * crankR * sn * cs / Math.Sqrt(s.Rod * s.Rod - crankR * crankR * sn * sn);
        }

        static double Lift(double th, double open, double close)
        {
            if (th < open) th += 720; double x = (th - open) / (close - open);
            if (x <= 0 || x >= 1) return 0;
            double q = Math.Sin(Math.PI * x);
            return q * Math.Sqrt(q);
        }
        static double Area(double dia, double lift) { return Math.Min(Math.PI * dia * lift, 0.8 * Math.PI * 0.25 * dia * dia); }

        void NewCycle(int c, long cycle)
        {
            int k = (int)(((cycle % cycles) + cycles) % cycles);
            double low = s.Diesel ? 1 - Math.Min(1, d.Fuel / 0.5) : Math.Max(0, Math.Min(1, (0.85 - d.Map) / 0.5));
            if (s.Diesel) { burnStart[c] = -4 + 5 * low + rPhase[k, c]; burnLen[c] = 62 - 22 * low; pre[c] = 0.10 + 0.20 * low; burnLen[c] *= rBurn[k, c]; }
            else { burnStart[c] = -22 + 8 * low + rPhase[k, c]; burnLen[c] = (50 + 24 * low) * rBurn[k, c]; }
            heat[c] = rCharge[k, c] * s.Trim[c];
        }

        static double Wiebe(double x, double a, double e) { return x <= 0 ? 0 : x >= 1.4 ? 1 : 1 - Math.Exp(-a * Math.Pow(x, e)); }

        double Burnt(int c, double th)
        {
            double t = th > 540 ? th - 720 : th;                             // -180..540
            double x = (t - burnStart[c]) / burnLen[c];
            if (x <= 0) return 0;
            if (!s.Diesel) return Wiebe(x, 5, 3.0);
            // diesel: the fuel that mixed before it lit burns at once (the knock), the rest as it mixes
            double quick = (t - burnStart[c]) / 9.0;
            return pre[c] * Wiebe(quick, 5, 2.6) + (1 - pre[c]) * Wiebe(x, 5, 1.9);
        }

        /// <summary>One time step at the crank angle 'theta' (degrees, always growing in a loop).</summary>
        public void Step(double theta, double omega, long n)
        {
            Theta = theta; Omega = omega;
            int nc = s.NC; double dt = Dt;
            double sp = 2 * s.Stroke * Math.Abs(omega) / (2 * Math.PI);
            gasTorque = 0;
            for (int k = 0; k < coll.Length; k++) coll[k].Cool(dt);
            for (int c = 0; c < nc; c++)
            {
                double th = Local(c, theta);
                long cyc = (long)Math.Floor((theta - offset[c] + 180) / 720.0);  // a new cycle begins at bottom dead centre before the compression ends
                if (cyc != cycleOf[c]) { cycleOf[c] = cyc; NewCycle(c, cyc); burnPrev[c] = 0; }
                double V = Vol(th), T = 0, g = 1.36;
                double T0 = E[c] * (g - 1) / (m[c] * Gas.R); g = 1.395 - 0.085 * Math.Max(0, Math.Min(1, (T0 - 350) / 1900));
                double pc = (g - 1) * E[c] / vPrev[c]; T = pc * vPrev[c] / (m[c] * Gas.R);
                // valves
                double ae = s.Cd * Area(s.ExDia, s.ExLift * Lift(th, s.EVO, s.EVC)), ai = s.Cd * Area(s.InDia, s.InLift * Lift(th, s.IVO, s.IVC));
                double dm, dE, dmi, dEi;
                exh[c].ThroughOpening(false, pc, T, g, ae, out dm, out dE);
                run[c].ThroughOpening(false, pc, T, g, ai, out dmi, out dEi);
                fresh[c] = Math.Max(0, fresh[c] - dmi * dt);
                if (th > s.EVO && th < s.EVO + 40) fresh[c] = 0;
                // burning
                double q = 0;
                {
                    double b = Burnt(c, th);
                    if (FuelOn && Ignition && omega > 0 && b > burnPrev[c] && (th > 600 || th < s.EVO))
                    {
                        double total = s.Diesel ? d.Fuel * m[c] / 21.0 * 43e6 * 0.93 : fresh[c] / 15.7 * 44e6 * 0.90;
                        q = (b - burnPrev[c]) * total * heat[c] * Heat;
                    }
                    if (th > 600 || th < s.EVO) burnPrev[c] = Math.Max(burnPrev[c], b);
                }
                double hw = 130 * Math.Pow(s.Bore, -0.2) * Math.Pow(pc * 1e-5, 0.8) * Math.Pow(T, -0.55) * Math.Pow(2.28 * sp + 1.5, 0.8);
                double wall = hw * (2 * ap + 4 * (V - vc) / s.Bore) * (T - 430) * dt;
                m[c] = Math.Max(1e-7, m[c] - (dm + dmi) * dt);
                E[c] = Math.Max(5.0, E[c] - (dE + dEi) * dt + q - wall - pc * (V - vPrev[c]));
                vPrev[c] = V;
                gasTorque += (pc - 1.0e5) * ap * DxDth(th);
                P[c] = pc;
                // far ends of the port pipes
                double a1, b1; Volume k = coll.Length == 2 ? coll[s.Bank != null ? s.Bank[c] : c * 2 / nc] : coll[0];
                exh[c].ToVolume(true, k, 1, out a1, out b1); k.Add(a1 * dt, b1 * dt);
                run[c].ToVolume(true, plenum, 1, out a1, out b1); plenum.Add(a1 * dt, b1 * dt);
            }
            double x1, y1;
            if (turbineOut != null)
            {
                foreach (Volume k in coll)
                {
                    double dmT = k.p > turbineOut.p ? Gas.Orifice(k.p, k.T, turbineOut.p, k.g, s.TurbineArea / 2) : -Gas.Orifice(turbineOut.p, turbineOut.T, k.p, k.g, s.TurbineArea / 2);
                    double hT = dmT * k.g / (k.g - 1) * Gas.R * (dmT > 0 ? k.T * 0.96 : turbineOut.T);
                    k.Add(-dmT * dt, -hT * dt); turbineOut.Add(dmT * dt, hT * dt);
                }
                turbineOut.Cool(dt);
                pipe.ToVolume(false, turbineOut, 1, out x1, out y1); turbineOut.Add(x1 * dt, y1 * dt);
            }
            else { pipe.ToVolume(false, coll[0], 1, out x1, out y1); coll[0].Add(x1 * dt, y1 * dt); }
            pipe.Open(dt, Gas.Tatm); exFlow = 1.2 * pipe.MouthSpeed * pipe.A[pipe.N - 1];      // sound: the volume pushed out, whatever its temperature
            if (pipe2 != null)
            {
                pipe2.ToVolume(false, coll[1], 1, out x1, out y1); coll[1].Add(x1 * dt, y1 * dt);
                pipe2.Open(dt, Gas.Tatm); exFlow += s.Far * 1.2 * pipe2.MouthSpeed * pipe2.A[pipe2.N - 1];
            }
            // intake
            plenum.Cool(dt);
            if (s.Diesel)
            {
                hose.ToVolume(false, plenum, 1, out x1, out y1); plenum.Add(x1 * dt, y1 * dt);
                hose.ThroughOpening(true, d.Boost * 1e5, 315, 1.4, hose.A[hose.N - 1] * 0.55, out x1, out y1);
                inFlow = -x1; ThrottleJet = hose.u[hose.N - 1];
            }
            else
            {
                hose.ThroughOpening(false, plenum.p, plenum.T, 1.4, throttle, out x1, out y1); plenum.Add(-x1 * dt, -y1 * dt);
                ThrottleJet = -x1 * Math.Max(0, Gas.Patm - plenum.p);
                hose.ToVolume(true, airbox, 1, out x1, out y1); airbox.Add(x1 * dt, y1 * dt);
                snorkel.ToVolume(false, airbox, 1, out x1, out y1); airbox.Add(x1 * dt, y1 * dt); airbox.Cool(dt);
                snorkel.Open(dt, Gas.Tatm); inFlow = 1.2 * snorkel.MouthSpeed * snorkel.A[snorkel.N - 1];
                mapAvg += (plenum.p - mapAvg) * dt / 0.12;
            }
            for (int c = 0; c < nc; c++) { exh[c].Inside(dt); run[c].Inside(dt); exh[c].Advance(dt, n); run[c].Advance(dt, n); }
            pipe.Inside(dt); pipe.Advance(dt, n); hose.Inside(dt); hose.Advance(dt, n);
            if (pipe2 != null) { pipe2.Inside(dt); pipe2.Advance(dt, n); }
            if (snorkel != null) { snorkel.Inside(dt); snorkel.Advance(dt, n); }
        }

        public readonly double[] P = new double[12];
        public double ThrottleJet;
        public double GasTorque { get { return gasTorque; } }
        public double PlenumBar { get { return plenum.p * 1e-5; } }
        public double Swept { get { return ap * s.Stroke * s.NC; } }

        /// <summary>Opens or closes the throttle a little toward the manifold pressure asked for (gasoline, while warming up).</summary>
        public void Trim(double dt, double target)
        {
            if (s.Diesel) return;
            double e = (target * 1e5 - mapAvg) / (target * 1e5);
            throttle = Math.Max(2e-6, Math.Min(0.002, throttle * Math.Exp(Math.Max(-1, Math.Min(1, e)) * dt * 9)));
        }
        public void SetThrottle(double k) { throttle = k; }
        public double ThrottleArea { get { return throttle; } }

        // ---- recording
        internal sealed class Rec
        {
            public readonly float[] exh, tail, intake, thr, pipe, theta, omega; public readonly float[][] cyl;
            public Rec(int n, int nc) { exh = new float[n]; tail = new float[n]; intake = new float[n]; thr = new float[n]; pipe = new float[n]; theta = new float[n]; omega = new float[n]; cyl = new float[nc][]; for (int c = 0; c < nc; c++) cyl[c] = new float[n]; }
        }
        void Record(Rec r, int i)
        {
            r.exh[i] = (float)((exFlow - lastTail) * SR); r.intake[i] = (float)((inFlow - lastMouth) * SR);
            r.tail[i] = (float)pipe.MouthSpeed; r.thr[i] = (float)ThrottleJet; r.pipe[i] = (float)(pipe.p[8] - Gas.Patm + (pipe2 != null ? s.Far * (pipe2.p[8] - Gas.Patm) : 0));
            double t = Theta % 720.0; r.theta[i] = (float)(t < 0 ? t + 720 : t); r.omega[i] = (float)Omega;
            for (int c = 0; c < s.NC; c++) r.cyl[c][i] = (float)P[c];
        }
        void Keep() { lastTail = exFlow; lastMouth = inFlow; }

        internal static Stems Pack(Rec r, int nc, bool loop)
        {
            var o = new Stems { NC = nc, Loop = loop };
            o.Exh = Dsp.Decimate(r.exh, Down, loop); o.Tail = Dsp.Decimate(r.tail, Down, loop); o.Intake = Dsp.Decimate(r.intake, Down, loop); o.Throttle = Dsp.Decimate(r.thr, Down, loop); o.Pipe = Dsp.Decimate(r.pipe, Down, loop);
            o.Theta = new float[o.Exh.Length]; o.Omega = new float[o.Exh.Length];
            for (int i = 0; i < o.Theta.Length; i++) { o.Theta[i] = r.theta[i * Down]; o.Omega[i] = r.omega[i * Down]; }
            o.Cyl = new float[nc][]; for (int c = 0; c < nc; c++) o.Cyl[c] = Dsp.Decimate(r.cyl[c], Down, loop);
            return o;
        }

        /// <summary>A loop of 'cycles' whole engine cycles at a steady speed that closes on itself: everything random repeats with the loop.</summary>
        public static Stems Loop(Spec s, Duty d, double rpm, int cycles, double wander, int seed, double warm)
        {
            int len = (int)Math.Round(cycles * 120.0 / rpm * 32000); long L = len * (long)Down;
            rpm = cycles * 120.0 * 32000 / len;
            var rnd = new Random(seed + 77);
            // the speed is never perfectly even: slow hunting plus small differences from one cycle to the next
            int nh = Math.Max(4, cycles * 2); var amp = new double[nh]; var ph = new double[nh];
            double sum = 0;
            for (int k = 1; k < nh; k++) { double f = k / (double)cycles; double a = f / (0.03 + f * f) * (0.5 + rnd.NextDouble()); amp[k] = a; ph[k] = rnd.NextDouble() * 2 * Math.PI; sum += a * a / 2; }
            for (int k = 1; k < nh; k++) amp[k] *= wander / Math.Sqrt(sum);  // 'wander' = rms change of speed (fraction)
            double w0 = rpm * Math.PI / 30;
            var mot = new Motor(s, d, seed, L, cycles, true);
            double degPerStep = 720.0 * cycles / L;
            bool trims = !s.Diesel && d.Map < 0.6; long start = -((long)Math.Ceiling(warm * SR / (double)L) + (trims ? 1 : 0)) * L, trimEnd = trims ? -L : -L / 4;   // nearly closed throttle: a whole loop to settle after the last touch
            var r = new Rec((int)L, s.NC);
            for (long n = start; n < L; n++)
            {
                double x = 2 * Math.PI * (((n % L) + L) % L) / L, dev = 0, dv = 0;
                for (int k = 1; k < nh; k++) { double q = k * x + ph[k]; dev += amp[k] / k * Math.Sin(q); dv += amp[k] * Math.Cos(q); }
                double th = n * degPerStep + dev / (2 * Math.PI) * 720.0 * cycles;
                mot.Step(th, w0 * (1 + dv), ((n % L) + L) % L);
                if (n < trimEnd) mot.Trim(Dt, d.Map);
                if (n >= 0) mot.Record(r, (int)n);
                mot.Keep();
            }
            Stems o = Pack(r, s.NC, true); o.Rpm = rpm; o.Cycles = cycles;
            o.Info = "MAP " + mot.PlenumBar.ToString("0.00") + " bar, throttle " + (mot.throttle * 1e6).ToString("0") + " mm2";
            return o;
        }

        /// <summary>A run with its own speed (starting, stopping): 'control' is asked every step for the outside torque and may change the engine's state.</summary>
        public static Stems Free(Spec s, Duty d, double seconds, double rpm0, double theta0, int seed, Func<Motor, double, double> control, double warm = 0)
        {
            int len = (int)(seconds * 32000); var r = new Rec(len * Down, s.NC);
            var mot = new Motor(s, d, seed, SR * 3, 64, false);
            double th = theta0, w = rpm0 * Math.PI / 30;
            for (long n = -(long)(warm * SR); n < len * Down; n++)
            {
                double t = n / (double)SR;
                double ext = control(mot, t);
                double fr = Math.Sign(w) * Math.Min(1, Math.Abs(w) / 0.8) * (s.Friction0 + s.Friction1 * Math.Abs(w));
                if (mot.Locked) w = 0; else if (n >= 0) w += (mot.GasTorque - fr + ext) / s.Inertia * Dt;
                th += w * Dt * 180 / Math.PI;
                mot.Step(th, w, ((n % (SR * 3)) + SR * 3) % (SR * 3));
                if (n >= 0) mot.Record(r, (int)n);
                mot.Keep();
            }
            Stems o = Pack(r, s.NC, false); o.Rpm = rpm0;
            return o;
        }
    }
}
