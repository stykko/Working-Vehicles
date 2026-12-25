using System;
using System.Collections.Generic;

namespace SoundLab
{
    /// <summary>The engine turned over by its starter (it catches or it doesn't) and switched off: run with its own inertia.</summary>
    static class Runs
    {
        /// <summary>Seconds run before the sound begins, to be cut off after mixing (filters and pipes settle in them).</summary>
        public const double Lead = 0.30;

        /// <summary>Seconds of the cord's pulls (they last PullTime), and when the engine catches: in the second one.</summary>
        static readonly double[] Pulls = { 0.10, 1.26 }, PullsFail = { 0.08, 0.98, 1.90 }; const double PullTime = 0.46, Back = 0.52, CatchAt = 1.47;

        /// <summary>The snowmobile: an arm pulling a cord. The hand can only pull, and only while the pulley is not slower than the engine; then the spring winds the cord back.</summary>
        static Stems Cord(Spec s, bool ok, int seed)
        {
            double sec = (ok ? 3.75 : 3.0) + Lead; double[] pulls = ok ? Pulls : PullsFail; var cord = new float[(int)(sec * 32000) + 8]; double idle = Specs.Idle(s) * Math.PI / 30;
            Func<Stroke, double, double> control = (m, t) =>
            {
                double z = t - Lead, ext = 0, w = m.Omega; m.Locked = z < pulls[0]; m.Open = 0.06; m.FuelOn = ok && z >= CatchAt; m.Heat = 1;
                if (!ok && z > pulls[2] + 0.20 && z < pulls[2] + 0.31) { m.FuelOn = true; m.Heat = 0.45; }      // it coughs once
                int i = (int)(t * 32000);
                foreach (double p in pulls)
                {
                    double u = z - p; if (u < 0 || u > PullTime + 0.05 + Back) continue;
                    if (u < PullTime)
                    {
                        double hand = 64 * Math.Min(1, u / 0.13) * (0.94 + 0.06 * Math.Sin(19 * u)); if (w < hand) { ext = Math.Min(34, 5.0 * (hand - w)); }
                        if (i < cord.Length) cord[i] = (float)Math.Min(hand, Math.Max(w, hand * 0.55));
                    }
                    else if (u > PullTime + 0.05 && i < cord.Length) { double v = (u - PullTime - 0.05) / Back; cord[i] = (float)(-52 * Math.Min(1, v / 0.12) * (1 - 0.45 * v)); }
                }
                if (ext == 0 && !m.FuelOn) ext = -Math.Sign(w) * 3.2 * Math.Min(1, Math.Abs(w) / 1.5);      // dry seals and a stiff belt: it does not swing back and forth for long
                if (m.FuelOn && ok)
                {
                    // the throttle a little open, then let go: it runs up by itself and comes down slowly
                    double u = z - CatchAt; m.Open = u < 0.62 ? 0.16 : 0.007 + 0.153 * Math.Exp(-(u - 0.62) * 9);
                    double goal = u < 0.62 ? 52 + (345 - 52) * Math.Pow(Math.Min(1, u / 0.62), 0.8) : idle + (345 - idle) * Math.Exp(-(u - 0.62) * 1.75);
                    ext += Math.Max(-9, Math.Min(9, (goal - w) * 0.35));
                }
                return ext;
            };
            Stems o = Stroke.Free(s, new Duty { Open = 0.06, Vary = 0.16, Phase = 3, Miss = 0 }, sec, 0, 150, seed, control); int n = o.Exh.Length; o.Cord = new float[n]; Array.Copy(cord, o.Cord, Math.Min(n, cord.Length));
            foreach (double p in pulls) { o.Knocks.Add(new[] { Lead + p - 0.012, 0.50, 0.0005 }); o.Knocks.Add(new[] { Lead + p + 0.004, 0.75, 0.0004 }); if (p + PullTime + 0.05 + Back < sec - Lead) o.Knocks.Add(new[] { Lead + p + PullTime + 0.05 + Back, 0.55, 0.0010 }); }
            o.Info = "cord pulled " + pulls.Length + " times" + (ok ? ", catches at " + CatchAt.ToString("0.00") + " s" : ""); return o;
        }

        public static Stems Start(Spec s, bool ok, int seed)
        {
            if (s.Two) return Cord(s, ok, seed);
            bool di = s.Diesel, big = s.NC == 8, mid = !di && s.NC == 6; double sec = (ok ? 2.7 : 3.0) + Lead; var crank = new float[(int)(sec * 32000) + 8]; for (int i = 0; i < crank.Length; i++) crank[i] = -1;
            bool efi = s.Injected; double stall = di ? 1050 : efi ? 390 : big ? 620 : mid ? 330 : 195, free = (di ? 205 : efi ? 270 : big ? 255 : mid ? 235 : 285) * Math.PI / 30, begin = Lead + (di ? 0.10 : 0.07), catches = ok ? Lead + (di ? 0.90 : efi ? 0.66 : big ? 0.80 : mid ? 0.88 : 0.72) : 99, until = ok ? 99 : Lead + 2.30, drop = -1;
            double idle = Specs.Idle(s) * Math.PI / 30, air = efi ? 1.5 : big ? 2.4 : mid ? 1.5 : 1, hold = efi ? 2.0 : big ? 2.6 : mid ? 1.7 : 1; bool engaged = true;      // eight big cylinders breathe and pull that much more
            var d = di ? new Duty { Boost = 1.0, Fuel = 0.35, Vary = 0.16, Phase = 1.6 } : new Duty { Map = 0.9, Vary = 0.22, Phase = 5 };
            Func<Motor, double, double> control = (m, t) =>
            {
                double w = m.Omega, ext = 0;
                m.Locked = t < begin; if (t < begin) { m.FuelOn = false; if (!di) m.SetThrottle(26e-6 * air); return 0; }
                double z = t - Lead;
                bool weak = !ok && ((z > 0.98 && z < 1.12) || (z > 1.50 && z < 1.60) || (z > 1.88 && z < 2.02));
                m.FuelOn = t >= catches || weak; m.Heat = weak ? (di ? 0.26 : 0.20) : 1;
                if (engaged)
                {
                    if (t >= until || (ok && w > free * 1.35)) { engaged = false; drop = t; }
                    else { ext = Math.Max(0, stall * (1 - w / free)) * Math.Min(1, (t - begin) / 0.025); int i = (int)(t * 32000); if (i >= 0 && i < crank.Length) crank[i] = (float)Math.Min(1, ext / stall * 1.6); }
                }
                if (ok && t >= catches)
                {
                    double u = t - catches;
                    if (!di) { double x = Math.Min(1, u / 0.40); m.SetThrottle((44 - (big ? 34 : mid ? 33.5 : 25) * x) * air * 1e-6); if (u > 0.28) ext += hold * Math.Max(-26, Math.Min(14, (idle * (1 + 0.45 * Math.Exp(-(u - 0.28) * 4)) - w) * 1.6)); }
                    else { double goal = idle * (1 + 0.45 * Math.Exp(-u * 2.6)); d.Fuel = Math.Max(0.02, Math.Min(0.5, 0.13 + 0.025 * (goal - w))); if (u < 0.35) d.Fuel = Math.Max(d.Fuel, 0.30); }
                }
                return ext;
            };
            Stems o = Motor.Free(s, d, sec, 0, di ? 62 : 95, seed, control);
            o.Crank = new float[o.Exh.Length]; for (int i = 0; i < o.Exh.Length; i++) o.Crank[i] = crank[Math.Min(i, crank.Length - 1)];
            o.Knocks.Add(new[] { begin - 0.050, 0.8, 0.0006 }); o.Knocks.Add(new[] { begin - 0.006, 1.3, 0.0004 }); if (drop > 0) o.Knocks.Add(new[] { drop + 0.012, 0.35, 0.0005 });
            o.Info = "starter let go at " + (drop - Lead).ToString("0.00") + " s";
            return o;
        }

        public static Stems Stop(Spec s, int seed)
        {
            bool di = s.Diesel; double rpm = Specs.Idle(s);
            if (s.Two) return Stroke.Free(s, new Duty { Open = 0.007, Vary = 0.20, Phase = 4.5 }, 1.5 + Lead, rpm, 0, seed, (m, t) => { if (t > Lead + 0.05) { m.FuelOn = false; m.Ignition = false; } return t < Lead + 0.05 ? (rpm * Math.PI / 30 - m.Omega) * 0.35 : 0; }, 0.9);
            var d = di ? new Duty { Boost = 1.0, Fuel = 0.13, Vary = 0.08, Phase = 0.8 } : new Duty { Map = s.NC == 8 ? 0.34 : s.NC == 6 ? 0.35 : 0.36, Vary = 0.17, Phase = 5 };
            return Motor.Free(s, d, (di ? 1.9 : 1.7) + Lead, rpm, 0, seed, (m, t) => { if (t < -0.2) m.Trim(1.0 / Motor.SR, d.Map); if (t > Lead + 0.05) { m.FuelOn = false; m.Ignition = false; } return t < Lead + 0.05 ? (rpm * Math.PI / 30 - m.Omega) * 3 : 0; }, 1.0);
        }
    }
}
