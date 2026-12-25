using System;

namespace SoundLab
{
    /// <summary>
    /// A single-cylinder two-stroke: the piston itself opens and closes the ports, the crankcase under it is the pump, a reed lets the charge
    /// in, and the exhaust is an expansion chamber. It fires every turn; to share the mixer with the four-strokes everything is still counted
    /// in cycles of 720 degrees (two turns).
    /// </summary>
    sealed class Stroke
    {
        const int SR = Motor.SR; const double Dt = 1.0 / SR, Dx = 0.016;
        readonly Spec s; readonly Duty d; readonly Random rnd; readonly int turns;
        readonly double ap, vc, cr, xEx, xTr, vCase, bore;
        readonly double[] rBurn, rPhase, rCharge, known;
        readonly Duct pipe, runner, snorkel; readonly Volume box;
        double freshCase;                                                    // the fresh part of what is in the crankcase (at idle, smoke blows back into it)
        double header;                                                       // how fresh the gas is in the first stretch of the exhaust: part of it comes back
        double m, E, fresh, mc, Ec, vWas, cWas, burnt, burnStart, burnLen, reed, reedV, eff, trapped; bool lit;
        long turn = long.MinValue; double lastTail, lastMouth, exFlow, inFlow;
        public double Theta, Omega, Pressure, GasTorque, ThrottleJet, Open, Heat = 1; public bool Locked, Ignition = true, FuelOn = true;
        /// <summary>The burns of the turns run from now on are remembered (to be repeated when the loop is recorded).</summary>
        public bool Learn, Repeat;
        public double ShareSum, EffSum, TorqueSum, Top; public int Burns; public long Steps;

        public Stroke(Spec spec, Duty duty, int seed, long tableLen, int turnCount, bool loop)
        {
            s = spec; d = duty; rnd = new Random(seed); turns = Math.Max(1, turnCount); Open = duty.Open;
            cr = s.Stroke / 2; ap = Math.PI * 0.25 * s.Bore * s.Bore; vc = ap * s.Stroke / (s.CR - 1); xEx = Travel(s.EVO); xTr = Travel(s.IVO);
            vCase = ap * s.Stroke * s.CaseRatio / (s.CaseRatio - 1); bore = Math.PI * 0.25 * s.RunnerDia * s.RunnerDia;
            rBurn = new double[turns]; rPhase = new double[turns]; rCharge = new double[turns]; known = new double[turns];
            for (int k = 0; k < turns; k++)
            {
                double g = Dsp.Gauss(rnd); rBurn[k] = Math.Max(0.55, 1 + d.Vary * g); rPhase[k] = d.Phase * (0.6 * g + 0.8 * Dsp.Gauss(rnd)); rCharge[k] = Math.Max(0.2, Math.Min(1.2, 1 + 0.7 * d.Vary * Dsp.Gauss(rnd)));
                if (rnd.NextDouble() < d.Miss) rCharge[k] *= 0.05 + 0.25 * rnd.NextDouble();
            }
            pipe = new Duct(Dx, 1.33, 620, Gas.Patm, s.Pipe);
            runner = new Duct(Dx, 1.4, 290, Gas.Patm * 0.97, new Piece(s.Runner[0], s.RunnerDia, 300, 0.03));
            box = new Volume(s.AirboxV, 1.4, Gas.Patm, Gas.Tatm + 8, Gas.Tatm + 10, 1); snorkel = new Duct(Dx, 1.4, Gas.Tatm + 5, Gas.Patm, s.Snorkel);
            int len = (int)Math.Max(1, tableLen);
            Spot(pipe, 2, 0.004, len, 120, 5200, loop);
            for (int i = 2; i < pipe.N - 2; i++) if (Math.Abs(pipe.A[i] - pipe.A[i - 1]) > 0.4 * Math.Min(pipe.A[i], pipe.A[i - 1])) { bool wide = pipe.A[i] > pipe.A[i - 1]; Spot(pipe, wide ? i - 1 : i, 0.005, len, 90, 4200, loop); }
            Spot(pipe, pipe.N - 4, 0.002, len, 160, 5600, loop);
            Spot(snorkel, 2, 0.008, len, 160, 5000, loop); Spot(snorkel, snorkel.N - 3, 0.005, len, 200, 5600, loop); Spot(runner, runner.N - 2, 0.006, len, 200, 6000, loop);
            m = 1.1e5 * vc * 4 / (Gas.R * 500); vWas = vc * 4; E = 1.1e5 * vWas / 0.35; cWas = vCase; mc = 1.0e5 * cWas / (Gas.R * 310); freshCase = 0.6 * mc; Ec = 1.0e5 * cWas / 0.4; first = true;
        }
        bool first;

        void Spot(Duct q, int cell, double gain, int len, double lo, double hi, bool loop)
        {
            var w = new float[len]; for (int i = 0; i < len; i++) w[i] = (float)Dsp.Gauss(rnd);
            w = Dsp.Filter(w, loop, Biquad.High(lo, 0.7, SR), Biquad.Low(hi, 0.6, SR), Biquad.Low(hi * 1.6, 0.6, SR));
            double r = Dsp.Rms(w); for (int i = 0; i < len; i++) w[i] = (float)(w[i] / r);
            q.Turbs.Add(new Duct.Turb { cell = Math.Max(1, Math.Min(q.N - 2, cell)), gain = gain, noise = w });
        }

        /// <summary>How far the piston is from the top (m).</summary>
        double Travel(double deg) { double a = deg * Math.PI / 180, sn = cr * Math.Sin(a); return cr * (1 - Math.Cos(a)) + s.Rod - Math.Sqrt(s.Rod * s.Rod - sn * sn); }
        double DxDth(double deg) { double a = deg * Math.PI / 180, sn = Math.Sin(a), cs = Math.Cos(a); return cr * sn + cr * cr * sn * cs / Math.Sqrt(s.Rod * s.Rod - cr * cr * sn * sn); }
        /// <summary>A port of that width uncovered by so much; its corners are round, so the first bit opens gradually.</summary>
        static double Port(double high, double wide) { return high <= 0 ? 0 : wide * high * Math.Min(1, 0.45 + high / 0.007); }

        void NewTurn(long t)
        {
            int k = (int)((t % turns + turns) % turns); double low = Math.Max(0, Math.Min(1, (0.6 - Open) / 0.6));
            burnStart = -18 + 9 * low * low + rPhase[k]; burnLen = (42 + 30 * low * low) * rBurn[k]; burnt = 0; lit = false; eff = 0; trapped = 0;
        }

        public void Step(double theta, double omega, long n)
        {
            Theta = theta; Omega = omega; const double dt = Dt;
            double th = theta % 360; if (th < 0) th += 360; long tn = (long)Math.Floor((theta + 180) / 360);   // a new turn of the engine begins at the bottom
            if (tn != turn) { turn = tn; NewTurn(tn); }
            double x = Travel(th), V = vc + ap * x, Vc = vCase - ap * x;
            if (first) { first = false; m *= V / vWas; E *= V / vWas; mc *= Vc / cWas; Ec *= Vc / cWas; vWas = V; cWas = Vc; }
            double g = 1.36, T0 = E * (g - 1) / (m * Gas.R); g = 1.395 - 0.085 * Math.Max(0, Math.Min(1, (T0 - 350) / 1900));
            double p = (g - 1) * E / vWas, T = p * vWas / (m * Gas.R), pk = 0.4 * Ec / cWas, Tk = pk * cWas / (mc * Gas.R);
            // the ports
            double ae = s.Cd * Math.Min(Port(x - xEx, s.ExWide), pipe.A[0]), at = s.Cd * Port(x - xTr, s.TrWide), dme, dEe, dmr, dEr, dmc, dEc;
            pipe.ThroughOpening(false, p, T, g, ae, out dme, out dEe);
            double dmt = pk >= p ? Gas.Orifice(pk, Tk, p, 1.4, at) : -Gas.Orifice(p, T, pk, g, at), dEt = dmt >= 0 ? dmt * 3.5 * Gas.R * Tk : dmt * g / (g - 1) * Gas.R * T;
            // the reed: a springy tongue that the suction of the crankcase pulls open and that slaps shut
            double wr = 2 * Math.PI * 190, push = (runner.p[0] - pk) / 9000.0;
            reedV += (wr * wr * (Math.Min(1.6, push) - reed) - 2 * 0.16 * wr * reedV) * dt; reed += reedV * dt;
            if (reed < 0) { reed = 0; if (reedV < 0) reedV = 0; } else if (reed > 1) { reed = 1; if (reedV > 0) reedV *= -0.2; }
            runner.ThroughOpening(false, pk, Tk, 1.4, s.Cd * s.ReedArea * reed, out dmr, out dEr);
            // the carburetor
            runner.ThroughOpening(true, box.p, box.T, 1.4, 0.7 * bore * Open, out dmc, out dEc); box.Add(-dmc * dt, -dEc * dt); ThrottleJet = dmc * Math.Max(0, box.p - runner.p[runner.N - 1]);
            // what is fresh and what is burnt in the cylinder
            double share = Math.Max(0, Math.Min(1, fresh / m));
            double pure = Math.Max(0, Math.Min(1, freshCase / mc)), given = dmt >= 0 ? dmt * pure : dmt * share; freshCase = Math.Max(0, freshCase - (given + dmr * (dmr > 0 ? pure : 1)) * dt);
            double lost = 0.12 * Math.Max(0, given), out1 = Math.Max(0, dme);      // some of the new charge slips straight through
            if (out1 > 0) header += (Math.Min(1, share + lost / Math.Max(1e-6, out1)) - header) * Math.Min(1, out1 * dt / 1.1e-4);
            fresh = Math.Max(0, fresh + (given - lost - (dme > 0 ? dme * share : dme * header)) * dt);
            // burning: a charge with too much old smoke in it hardly lights, and what did not burn makes the next one stronger
            double t = th > 180 ? th - 360 : th, q = 0; int k = (int)((turn % turns + turns) % turns);
            if (t >= burnStart && t < 90)
            {
                if (!lit)
                {
                    lit = true; trapped = fresh; double y = Math.Max(0, Math.Min(1, (share - 0.14) / 0.20)); eff = Repeat ? known[k] : y * y * (3 - 2 * y) * rCharge[k]; if (Learn) known[k] = eff;
                    if (!FuelOn || !Ignition || omega <= 0) eff = 0; ShareSum += share; EffSum += eff; Burns++;
                }
                double z = (t - burnStart) / burnLen, b = z <= 0 ? 0 : z > 1.4 ? 1 : 1 - Math.Exp(-5 * z * z * z);
                if (b > burnt) { q = (b - burnt) * eff * Heat * trapped / 14.0 * 44e6 * 0.82; fresh = Math.Max(0, fresh - (b - burnt) * eff * trapped); burnt = b; }
            }
            double sp = 2 * s.Stroke * Math.Abs(omega) / (2 * Math.PI), hw = 130 * Math.Pow(s.Bore, -0.2) * Math.Pow(p * 1e-5, 0.8) * Math.Pow(T, -0.55) * Math.Pow(2.28 * sp + 1.5, 0.8);
            double wall = hw * (2 * ap + 4 * (V - vc) / s.Bore) * (T - 440) * dt;
            m = Math.Max(1e-7, m + (dmt - dme) * dt); E = Math.Max(3.0, E + (dEt - dEe) * dt + q - wall - p * (V - vWas)); vWas = V;
            mc = Math.Max(1e-7, mc - (dmt + dmr) * dt); Ec = Math.Max(3.0, Ec - (dEt + dEr) * dt - pk * (Vc - cWas) + 7 * (325 - Tk) * dt); cWas = Vc;
            Pressure = p; GasTorque = (p - pk) * ap * DxDth(th); TorqueSum += GasTorque; Steps++; if (p > Top) Top = p;
            pipe.Open(dt, Gas.Tatm); exFlow = 1.2 * pipe.MouthSpeed * pipe.A[pipe.N - 1];
            double x1, y1; snorkel.ToVolume(false, box, 1, out x1, out y1); box.Add(x1 * dt, y1 * dt); box.Cool(dt); snorkel.Open(dt, Gas.Tatm); inFlow = 1.2 * snorkel.MouthSpeed * snorkel.A[snorkel.N - 1];
            pipe.Inside(dt); pipe.Advance(dt, n); runner.Inside(dt); runner.Advance(dt, n); snorkel.Inside(dt); snorkel.Advance(dt, n);
        }

        void Record(Motor.Rec r, int i)
        {
            r.exh[i] = (float)((exFlow - lastTail) * SR); r.intake[i] = (float)((inFlow - lastMouth) * SR); r.tail[i] = (float)pipe.MouthSpeed; r.thr[i] = (float)ThrottleJet; r.pipe[i] = (float)(pipe.p[6] - Gas.Patm);
            double t = Theta % 720.0; r.theta[i] = (float)(t < 0 ? t + 720 : t); r.omega[i] = (float)Omega; r.cyl[0][i] = (float)Pressure;
        }
        void Keep() { lastTail = exFlow; lastMouth = inFlow; }

        /// <summary>A loop that closes on itself, as Motor.Loop. The last loop before the recorded one decides which turns fire well and which hardly do.</summary>
        public static Stems Loop(Spec s, Duty d, double rpm, int cycles, double wander, int seed, double warm)
        {
            int len = (int)Math.Round(cycles * 120.0 / rpm * 32000); long L = len * (long)Motor.Down; rpm = cycles * 120.0 * 32000 / len;
            var rnd = new Random(seed + 77); int nh = Math.Max(4, cycles * 2); var amp = new double[nh]; var ph = new double[nh]; double sum = 0;
            for (int k = 1; k < nh; k++) { double f = k / (double)cycles, a = f / (0.03 + f * f) * (0.5 + rnd.NextDouble()); amp[k] = a; ph[k] = rnd.NextDouble() * 2 * Math.PI; sum += a * a / 2; }
            for (int k = 1; k < nh; k++) amp[k] *= wander / Math.Sqrt(sum);
            double w0 = rpm * Math.PI / 30, degPerStep = 720.0 * cycles / L; var e = new Stroke(s, d, seed, L, cycles * 2, true);
            long start = -(1 + (long)Math.Ceiling(Math.Max(0, warm * SR - L) / L)) * L - (warm * SR > L ? 0 : (long)(0.35 * SR)); const int More = 1500; var r = new Motor.Rec((int)L, 1); double diff = 0, all = 0;
            for (long n = start; n < L + More; n++)
            {
                double x = 2 * Math.PI * (((n % L) + L) % L) / L, dev = 0, dv = 0;
                for (int k = 1; k < nh; k++) { double q = k * x + ph[k]; dev += amp[k] / k * Math.Sin(q); dv += amp[k] * Math.Cos(q); }
                double th = n * degPerStep + dev / (2 * Math.PI) * 720.0 * cycles;
                // the turn under way at the seam is counted from its bottom dead centre, half a turn before
                e.Learn = n >= -L - SR / 20 && n < 0; e.Repeat = n >= 0; if (n == 0) { e.ShareSum = e.EffSum = e.TorqueSum = e.Top = 0; e.Burns = 0; e.Steps = 0; }
                e.Step(th, w0 * (1 + dv), ((n % L) + L) % L);
                if (n >= 0 && n < L) e.Record(r, (int)n);
                if (n >= L) { double v = (e.exFlow - e.lastTail) * SR, u = r.exh[n - L]; diff += (v - u) * (v - u); all += u * u; }
                e.Keep();
            }
            Stems o = Motor.Pack(r, 1, true); o.Rpm = rpm; o.Cycles = cycles;
            o.Info = "pull " + (e.TorqueSum / e.Steps - s.Friction0 - s.Friction1 * w0).ToString("0.0") + " Nm, top " + (e.Top * 1e-5).ToString("0") + " bar, fresh " + (e.ShareSum / Math.Max(1, e.Burns)).ToString("0.00") + ", burns " + (e.EffSum / Math.Max(1, e.Burns)).ToString("0.00") + ", seam " + (100 * Math.Sqrt(diff / Math.Max(1e-9, all))).ToString("0.00") + " %";
            return o;
        }

        /// <summary>A run with its own speed, as Motor.Free.</summary>
        public static Stems Free(Spec s, Duty d, double seconds, double rpm0, double theta0, int seed, Func<Stroke, double, double> control, double warm = 0)
        {
            int len = (int)(seconds * 32000); var r = new Motor.Rec(len * Motor.Down, 1); var e = new Stroke(s, d, seed, SR * 3, 128, false); double th = theta0, w = rpm0 * Math.PI / 30;
            for (long n = -(long)(warm * SR); n < len * Motor.Down; n++)
            {
                double ext = control(e, n / (double)SR), fr = Math.Sign(w) * Math.Min(1, Math.Abs(w) / 0.8) * (s.Friction0 + s.Friction1 * Math.Abs(w));
                if (e.Locked) w = 0; else if (n >= 0) w += (e.GasTorque - fr + ext) / s.Inertia * Dt;
                th += w * Dt * 180 / Math.PI; e.Step(th, w, ((n % (SR * 3)) + SR * 3) % (SR * 3));
                if (n >= 0) e.Record(r, (int)n);
                e.Keep();
            }
            Stems o = Motor.Pack(r, 1, false); o.Rpm = rpm0; return o;
        }
    }
}