using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SoundLab
{
    /// <summary>One loop to make: an engine at a speed, pulling ("on"), closed throttle ("off") or idling.</summary>
    sealed class Point
    {
        public string Name, Kind; public Spec Spec; public Duty Duty; public double Rpm, Wander; public int Cycles;
    }

    static partial class Lab
    {
        static string N(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); }
        static float[] Norm(float[] d, double peak) { return Dsp.Scale(d, peak / Math.Max(1e-12, Dsp.Peak(d))); }

        public static readonly double[] GasRpm = { 850, 1150, 1550, 2100, 2800, 3700, 4800, 6000 }, DieselRpm = { 650, 800, 1000, 1250, 1550, 1900, 2350, 2900 }, EightRpm = { 600, 800, 1080, 1450, 1950, 2600, 3500, 4600 }, SledRpm = { 1500, 1950, 2550, 3300, 4200, 5300, 6600, 8000 }, SixRpm = { 600, 800, 1050, 1380, 1800, 2350, 3050, 4000 }, ModernRpm = { 700, 930, 1240, 1650, 2200, 2950, 4000, 5500 };

        public static List<Point> Points()
        {
            var l = new List<Point>();
            foreach (double r in GasRpm)
            {
                int cy = (int)Math.Round((r < 900 ? 3.4 : 3.2 - 0.1 * (r - 850) / 1000) * r / 120);
                double x = (r - 850) / 5150;
                l.Add(new Point { Name = "gas_on_" + r, Kind = "on", Spec = Specs.Gasoline(), Rpm = r, Cycles = cy, Wander = 0.0035, Duty = new Duty { Map = 0.80, Vary = 0.075 - 0.035 * x, Phase = 1.8 - 0.5 * x } });
                if (r < 900) l.Add(new Point { Name = "gas_idle_" + r, Kind = "idle", Spec = Specs.Gasoline(), Rpm = r, Cycles = 48, Wander = 0.007, Duty = new Duty { Map = 0.36, Vary = 0.17, Phase = 5 } });
                else l.Add(new Point { Name = "gas_off_" + r, Kind = "off", Spec = Specs.Gasoline(), Rpm = r, Cycles = cy, Wander = 0.0035, Duty = new Duty { Map = 0.31, Vary = 0.14, Phase = 3.6 } });
            }
            foreach (double r in DieselRpm)
            {
                int cy = (int)Math.Round((r < 700 ? 3.6 : 3.3) * r / 120);
                double x = (r - 650) / 2250;
                l.Add(new Point { Name = "diesel_on_" + r, Kind = "on", Spec = Specs.Diesel(), Rpm = r, Cycles = cy, Wander = 0.003, Duty = new Duty { Boost = 1.12 + 0.75 * x, Fuel = 0.70 + 0.12 * x, Vary = 0.04, Phase = 0.5 } });
                if (r < 700) l.Add(new Point { Name = "diesel_idle_" + r, Kind = "idle", Spec = Specs.Diesel(), Rpm = r, Cycles = 36, Wander = 0.005, Duty = new Duty { Boost = 1.0, Fuel = 0.13, Vary = 0.08, Phase = 0.8 } });
                else l.Add(new Point { Name = "diesel_off_" + r, Kind = "off", Spec = Specs.Diesel(), Rpm = r, Cycles = cy, Wander = 0.003, Duty = new Duty { Boost = 1.03 + 0.2 * x, Fuel = 0.06, Vary = 0.08, Phase = 0.8 } });
            }
            foreach (double r in EightRpm)
            {
                int cy = (int)Math.Round((r < 700 ? 3.6 : 3.4) * r / 120);
                double x = (r - 600) / 4000;
                l.Add(new Point { Name = "v8_on_" + r, Kind = "on", Spec = Specs.Eight(), Rpm = r, Cycles = cy, Wander = 0.0035, Duty = new Duty { Map = 0.78, Vary = 0.080 - 0.035 * x, Phase = 2.0 - 0.6 * x } });
                if (r < 700) l.Add(new Point { Name = "v8_idle_" + r, Kind = "idle", Spec = Specs.Eight(), Rpm = r, Cycles = 32, Wander = 0.007, Duty = new Duty { Map = 0.34, Vary = 0.19, Phase = 5.5 } });
                else l.Add(new Point { Name = "v8_off_" + r, Kind = "off", Spec = Specs.Eight(), Rpm = r, Cycles = cy, Wander = 0.0035, Duty = new Duty { Map = 0.29, Vary = 0.16, Phase = 4.0, Miss = 0.05 } });
            }
            foreach (double r in SledRpm)
            {
                int cy = (int)Math.Round((r < 1600 ? 3.4 : 3.1) * r / 120);
                double x = (r - 1500) / 6500;
                l.Add(new Point { Name = "sled_on_" + r, Kind = "on", Spec = Specs.Sled(), Rpm = r, Cycles = cy, Wander = 0.0040, Duty = new Duty { Open = 0.42 + 0.40 * x, Vary = 0.150 - 0.030 * x, Phase = 2.4 - 0.4 * x } });
                if (r < 1600) l.Add(new Point { Name = "sled_idle_" + r, Kind = "idle", Spec = Specs.Sled(), Rpm = r, Cycles = 50, Wander = 0.010, Duty = new Duty { Open = 0.007, Vary = 0.20, Phase = 4.5, Miss = 0.06 } });
                else l.Add(new Point { Name = "sled_off_" + r, Kind = "off", Spec = Specs.Sled(), Rpm = r, Cycles = cy, Wander = 0.0040, Duty = new Duty { Open = 0.010 + 0.028 * x, Vary = 0.18, Phase = 4.0, Miss = 0.05 } });
            }
            foreach (double r in SixRpm)
            {
                int cy = (int)Math.Round((r < 700 ? 3.6 : 3.3) * r / 120);
                double x = (r - 600) / 3400;
                l.Add(new Point { Name = "six_on_" + r, Kind = "on", Spec = Specs.Six(), Rpm = r, Cycles = cy, Wander = 0.0035, Duty = new Duty { Map = 0.80, Vary = 0.080 - 0.035 * x, Phase = 2.0 - 0.6 * x } });
                if (r < 700) l.Add(new Point { Name = "six_idle_" + r, Kind = "idle", Spec = Specs.Six(), Rpm = r, Cycles = 34, Wander = 0.007, Duty = new Duty { Map = 0.35, Vary = 0.18, Phase = 5.2 } });
                else l.Add(new Point { Name = "six_off_" + r, Kind = "off", Spec = Specs.Six(), Rpm = r, Cycles = cy, Wander = 0.0035, Duty = new Duty { Map = 0.30, Vary = 0.15, Phase = 3.8, Miss = 0.03 } });
            }
            foreach (double r in ModernRpm)
            {
                int cy = (int)Math.Round((r < 800 ? 3.6 : 3.4 - 0.1 * (r - 700) / 1000) * r / 120);
                double x = (r - 700) / 4800;
                l.Add(new Point { Name = "efi_on_" + r, Kind = "on", Spec = Specs.Modern(), Rpm = r, Cycles = cy, Wander = 0.0032, Duty = new Duty { Map = 0.80, Vary = 0.060 - 0.028 * x, Phase = 1.5 - 0.5 * x } });
                if (r < 800) l.Add(new Point { Name = "efi_idle_" + r, Kind = "idle", Spec = Specs.Modern(), Rpm = r, Cycles = 38, Wander = 0.005, Duty = new Duty { Map = 0.35, Vary = 0.13, Phase = 3.8 } });
                else l.Add(new Point { Name = "efi_off_" + r, Kind = "off", Spec = Specs.Modern(), Rpm = r, Cycles = cy, Wander = 0.0032, Duty = new Duty { Map = 0.30, Vary = 0.12, Phase = 3.0, Miss = 0.02 } });
            }
            return l;
        }

        // ---- the simulated signals are kept on disk, so the mix can be tuned without simulating again
        static void Save(string path, Stems s)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(s.NC); w.Write(s.Rpm); w.Write(s.Cycles); w.Write(s.Loop); w.Write(s.Info ?? ""); w.Write(s.Exh.Length);
                var all = new List<float[]> { s.Exh, s.Tail, s.Intake, s.Throttle, s.Pipe, s.Theta, s.Omega }; all.AddRange(s.Cyl);
                foreach (float[] a in all) { var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); w.Write(b); }
            }
        }
        static Stems Read(string path)
        {
            using (var r = new BinaryReader(File.OpenRead(path)))
            {
                var s = new Stems { NC = r.ReadInt32(), Rpm = r.ReadDouble(), Cycles = r.ReadInt32(), Loop = r.ReadBoolean(), Info = r.ReadString() }; int n = r.ReadInt32();
                Func<float[]> a = () => { var o = new float[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, o, 0, n * 4); return o; };
                s.Exh = a(); s.Tail = a(); s.Intake = a(); s.Throttle = a(); s.Pipe = a(); s.Theta = a(); s.Omega = a(); s.Cyl = new float[s.NC][]; for (int c = 0; c < s.NC; c++) s.Cyl[c] = a();
                return s;
            }
        }

        static partial void Extra(string[] a, ref int code)
        {
            code = 0;
            switch (a[0])
            {
                case "sim": Simulate(a[1], a.Length > 2 ? a[2] : "", a.Length > 3 ? double.Parse(a[3], CultureInfo.InvariantCulture) : 1); return;
                case "paths": PathOrders(a[1], a[2]); return;
                case "chamber": Chambers(); return;
                case "runs": RunAll(a[1], a.Length > 2 ? a[2] : ""); return;
                case "tools": ToolSheet(a[1]); return;
                case "old": OldLevels(a[1]); return;
                case "swing": Swings(a); return;
                case "heard": for (int i = 1; i < a.Length; i++) { int sr; float[] d = Wav.Read(a[i], out sr); Console.WriteLine(Path.GetFileName(a[i]) + ": K " + N(Tools.Loudest(d, sr)) + ", heard " + N(Tools.HeardLoudest(d, sr))); } return;
                case "oldratchet": Wav.Write(a[1], Old.RatchetHeld(1.0), 24000); return;
                case "bank": MakeBank(a[1], a[2]); return;
                case "drive": Preview.Run(a[1], a[2]); return;
                case "look": Recording.Look(a[1], a[2], a.Length > 3 ? double.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture) : 0, a.Length > 4 ? double.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture) : 1e9); return;
                case "orders": for (int i = 3; i < a.Length; i++) Recording.Orders(a[i], double.Parse(a[1], CultureInfo.InvariantCulture), double.Parse(a[2], CultureInfo.InvariantCulture)); return;
                case "clicks": Recording.Clicks(a[1], a[2], a.Length > 3 ? double.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture) : 0, a.Length > 4 ? double.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture) : 1e9); return;
                case "mix": MixAll(a[1], a[2], a.Length > 3 ? a[3] : "", a.Length > 4); return;
            }
            code = 1;
        }

        /// <summary>How strong each half order is, in every path to the driver's ear by itself and in the whole (dB under the loudest order of the whole).</summary>
        static void PathOrders(string stems, string names)
        {
            foreach (string name in names.Split(','))
            {
                Point p = Points().First(q => q.Name == name); Stems s = Read(Path.Combine(stems, name + ".bin"));
                foreach (bool inside in new[] { true, false })
                {
                    var parts = new Dictionary<string, float[]>(); float[] m = Mixer.Mix(p.Spec, s, Ears.For(p.Spec, inside), 9, parts); parts[inside ? "INSIDE" : "OUTSIDE"] = m; double top = 0; int half = p.Spec.Two ? 12 : p.Spec.NC;
                    Func<float[], int, double> order = (d, k) => { double re = 0, im = 0, w = 2 * Math.PI * k * s.Cycles / d.Length; for (int i = 0; i < d.Length; i++) { re += d[i] * Math.Cos(w * i); im += d[i] * Math.Sin(w * i); } return Math.Sqrt(re * re + im * im) / d.Length; };
                    var lev = new Dictionary<string, double[]>(); Parallel.ForEach(parts.ToList(), q => { var o = new double[2 * half + 1]; for (int k = 1; k <= 2 * half; k++) o[k] = order(q.Value, k); lock (lev) lev[q.Key] = o; });
                    foreach (string z in new[] { "INSIDE", "OUTSIDE" }) if (lev.ContainsKey(z)) foreach (double v in lev[z]) top = Math.Max(top, v);
                    Console.WriteLine(name + (inside ? " inside" : " outside") + "   order " + string.Join("", Enumerable.Range(1, 2 * half).Select(k => N(k / 2.0, "0.#").PadLeft(5))));
                    foreach (string k in lev.Keys.OrderByDescending(q => lev[q].Sum(v => v * v))) Console.WriteLine("   " + k.PadRight(22) + string.Join("", lev[k].Skip(1).Select(v => Dsp.Db(v / top) < -60 ? "    ." : N(Dsp.Db(v / top), "0").PadLeft(5))) + "    all " + N(Dsp.Db(Dsp.Rms(parts[k]) / top), "0"));
                }
            }
        }

        /// <summary>The two-stroke with several exhausts: the pull (N m) at a few speeds, to choose the one that suits it.</summary>
        static void Chambers()
        {
            var l = new List<Spec>(); var name = new List<string>();
            foreach (double head in new[] { 0.16, 0.22, 0.28 }) foreach (double open in new[] { 0.22, 0.30 }) foreach (double belly in new[] { 0.08, 0.16 }) foreach (double sting in new[] { 0.024, 0.028 })
            {
                Spec s = Specs.Sled(); s.Pipe[0].L = head; s.Pipe[1].L = open; s.Pipe[2].L = belly; s.Pipe[3].D1 = sting + 0.001; s.Pipe[4].D0 = s.Pipe[4].D1 = sting; l.Add(s); name.Add("head " + N(head, "0.00") + " cone " + N(open, "0.00") + " belly " + N(belly, "0.00") + " stinger " + N(sting, "0.000"));
            }
            double[] at = { 3300, 4200, 5300, 6000, 6600, 7300, 8000 }; var o = new string[l.Count * at.Length];
            Parallel.For(0, o.Length, i => { double r = at[i % at.Length]; string t = Stroke.Loop(l[i / at.Length], new Duty { Open = 0.8, Vary = 0.02, Phase = 0.5 }, r, 8, 0.002, 5, 0.35).Info; o[i] = t.Substring(5, t.IndexOf(' ', 5) - 5); });
            for (int i = 0; i < l.Count; i++) Console.WriteLine(name[i] + ": " + string.Join("  ", Enumerable.Range(0, at.Length).Select(k => N(at[k], "0") + ":" + o[i * at.Length + k])));
        }

        /// <param name="size">1 = the real thing; less = shorter loops, to try things quickly</param>
        static void Simulate(string dir, string only, double size)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            var pts = Points().Where(p => only == "" || only.Split(',').Any(o => p.Name.StartsWith(o))).OrderByDescending(p => p.Spec.NC * p.Cycles / p.Rpm).ToList();
            Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(pts, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = 10 }, p =>
            {
                int cy = Math.Max(6, (int)(p.Cycles * size)), sd = p.Name.GetHashCodeStable(); double warm = size < 1 ? 0.6 : 1.2;
                Stems s = p.Spec.Two ? Stroke.Loop(p.Spec, p.Duty, p.Rpm, cy, p.Wander, sd, warm) : Motor.Loop(p.Spec, p.Duty, p.Rpm, cy, p.Wander, sd, warm);
                Save(Path.Combine(dir, p.Name + ".bin"), s); if (p.Spec.Two) lock (pts) Console.WriteLine(p.Name + ": " + s.Info);
            });
            Console.WriteLine(pts.Count + " runs in " + N(w.Elapsed.TotalSeconds) + " s");
        }

        /// <summary>The sound's balance in one line: octaves (dB of the total) and how peaky it is.</summary>
        public static string Short(float[] m, int sr)
        {
            var o = new System.Text.StringBuilder("oct"); double tot = Dsp.Rms(m);
            foreach (double f in new[] { 31.5, 63, 125, 250, 500, 1000, 2000, 4000, 8000 })
            {
                float[] b = Dsp.Filter(m, true, Biquad.High(f / 1.414, 0.54, sr), Biquad.High(f / 1.414, 1.31, sr), Biquad.Low(Math.Min(sr * 0.47, f * 1.414), 0.54, sr), Biquad.Low(Math.Min(sr * 0.47, f * 1.414), 1.31, sr));
                o.Append(" " + (f < 1000 ? N(f, "0") : N(f / 1000, "0") + "k") + ":" + N(Dsp.Db(Dsp.Rms(b) / tot), "0"));
            }
            return o + "  crest " + N(Dsp.Db(Dsp.Peak(m) / tot), "0");
        }

        static int GetHashCodeStable(this string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; }

        /// <summary>Takes the settling time off the front, with a very short fade so nothing clicks.</summary>
        static float[] Cut(float[] d) { int k = (int)(Runs.Lead * 32000); var o = new float[d.Length - k]; for (int i = 0; i < o.Length; i++) o[i] = (float)(d[i + k] * Math.Min(1, i / 160.0) * Math.Min(1, (o.Length - 1 - i) / 960.0)); return o; }

        /// <summary>Starting, failing to start and stopping, for every engine (or only the one asked for).</summary>
        static void RunAll(string dir, string only)
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); Directory.CreateDirectory(dir); Spec[] spec = Specs.All().Where(q => only == "" || q.Name == only).ToArray(); var outs = new string[spec.Length * 3];
            Parallel.For(0, outs.Length, i =>
            {
                Spec sp = spec[i / 3]; int kind = i % 3; string name = sp.Name + (kind == 0 ? "_start" : kind == 1 ? "_fail" : "_stop");
                Stems s = kind == 2 ? Runs.Stop(sp, 21) : Runs.Start(sp, kind == 0, 21);
                var rp = new System.Text.StringBuilder(); for (double t = Runs.Lead; t < s.Exh.Length / 32000.0; t += 0.1) { double a = 0; int c = 0; for (int k = (int)(t * 32000); k < Math.Min(s.Omega.Length, (int)((t + 0.1) * 32000)); k++) { a += s.Omega[k]; c++; } rp.Append(" " + N(a / Math.Max(1, c) * 30 / Math.PI, "0")); }
                var parts = new Dictionary<string, float[]>(); float[] m = Cut(Mixer.Mix(sp, s, Ears.For(sp, true), 9, parts)); foreach (string k in parts.Keys.ToList()) parts[k] = Cut(parts[k]); double total = Dsp.Loudness(m, 32000);
                outs[i] = name + ": " + s.Info + "; loudness " + N(total) + "; " + string.Join(", ", parts.Select(k => k.Key + " " + N(Dsp.Loudness(k.Value, 32000) - total, "0"))) + "\n    rpm each 0.1 s:" + rp + "\n    " + Short(m, 32000);
                Wav.Write(Path.Combine(dir, name + ".wav"), Norm(m, 0.9), 32000); Picture.Spectrogram(Path.Combine(dir, name + ".png"), Norm(m, 0.9), 32000, 480, 300, m.Length / 32000.0); Picture.Wave(Path.Combine(dir, name + "_w.png"), m, 0, m.Length, 480, 120);
            });
            foreach (string o in outs) Console.WriteLine(o); Console.WriteLine("(" + N(w.Elapsed.TotalSeconds) + " s)");
        }

        static void MixAll(string stems, string dir, string only, bool detail)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            var pts = Points().Where(p => only == "" || only.Split(',').Any(o => p.Name.StartsWith(o))).Where(p => File.Exists(Path.Combine(stems, p.Name + ".bin"))).ToList();
            var outs = new string[pts.Count];
            Parallel.For(0, pts.Count, i =>
            {
                Point p = pts[i]; Stems s = Read(Path.Combine(stems, p.Name + ".bin"));
                foreach (bool inside in new[] { true, false })
                {
                    var parts = new Dictionary<string, float[]>();
                    float[] m = Mixer.Mix(p.Spec, s, Ears.For(p.Spec, inside), 9, parts);
                    double total = Dsp.Loudness(m, s.SR);
                    string name = p.Name + (inside ? "_in" : "_out");
                    outs[i] += name + ": loudness " + N(total) + " dB; paths " + string.Join(", ", parts.Select(k => k.Key + " " + N(Dsp.Loudness(k.Value, s.SR) - total, "0"))) + (detail || !inside ? "\n" : "");
                    if (detail) outs[i] += Program.Describe("  ", Norm(m, 0.9), s.SR, s.Rpm, true) + "\n"; else if (inside) outs[i] += "\n    " + Short(m, s.SR) + "\n";
                    var two = new float[(int)(Math.Max(4.0, 1) * s.SR)]; float[] nm = Norm(m, 0.9); for (int k = 0; k < two.Length; k++) two[k] = nm[k % nm.Length];
                    Wav.Write(Path.Combine(dir, name + ".wav"), two, s.SR);
                    Picture.Spectrogram(Path.Combine(dir, name + ".png"), two, s.SR, 480, 300, 1.0);
                    Picture.Wave(Path.Combine(dir, name + "_w.png"), m, 0, (int)(2 * 120.0 / s.Rpm * s.SR), 480, 120);
                }
            });
            foreach (string s in outs) Console.Write(s);
            Console.WriteLine("(" + N(w.Elapsed.TotalSeconds) + " s)");
        }
    }

    /// <summary>Where the engines are heard from.</summary>
    static class Ears
    {
        public static Listener For(Spec s, bool inside)
        {
            // the cars of around 1990: a smaller, padded cab, two quiet pipes to the back; the long rubber duct of the intake lies right under the hood
            if (s.Injected) return inside
                ? new Listener { Exhaust = 6, ExhaustTilt = 8, Leak = 55, LeakFrom = 300, LeakCut = 3000, Body = 5, Knock = -5, Ticks = -21, Intake = 38, Starter = -21, Hiss = -5, Fan = 0, ExhaustCut = 2500, IntakeCut = 1500, BodyCut = 150, MetalCut = 6500, MetalShelf = -3, Cab = new[] { 1.9, 1.15, 1.45 }, Absorb = 0.48, Dull = 0.36, Drive = 1.0 }
                : new Listener { Exhaust = 7, ExhaustTilt = 9, Leak = 51, LeakFrom = 300, LeakCut = 3400, Body = -20, Knock = -5, Ticks = -23, Intake = 28, Starter = -16, Hiss = -7, Fan = 3, ExhaustCut = 4200, IntakeCut = 2500, BodyCut = 150, MetalCut = 9000, MetalShelf = 0, Drive = 0.8 };
            // the long car: quiet and padded inside, its two pipes breathe under the floor; the engine is far ahead behind a thick wall
            if (s.NC == 8) return inside
                ? new Listener { Exhaust = 0, ExhaustTilt = 9, Leak = 64, LeakFrom = 300, LeakCut = 2800, Body = 4, Knock = -5, Ticks = -16, Intake = 25, Starter = -22, Hiss = -3, Fan = 7, ExhaustCut = 2300, IntakeCut = 1100, BodyCut = 140, MetalCut = 6500, MetalShelf = -3, Cab = new[] { 2.3, 1.15, 1.6 }, Absorb = 0.48, Dull = 0.36, Drive = 1.0 }
                : new Listener { Exhaust = 4, ExhaustTilt = 9, Leak = 59, LeakFrom = 300, LeakCut = 3200, Body = -20, Knock = -5, Ticks = -19, Intake = 18, Starter = -16, Hiss = -6, Fan = 5, ExhaustCut = 4000, IntakeCut = 2200, BodyCut = 140, MetalCut = 9000, MetalShelf = 0, Drive = 0.8 };
            // the snowmobile has no cab: the engine is right in front of the rider under a plastic hood, its exhaust comes out low by the feet
            if (s.Two) return inside
                ? new Listener { Exhaust = 3, ExhaustTilt = 6, Leak = 38, LeakFrom = 200, LeakCut = 1700, Body = 21, Knock = 4, Ticks = -13, Intake = 28, Starter = -9, Hiss = 18, Fan = 17, ExhaustCut = 1150, IntakeCut = 1800, BodyCut = 170, MetalCut = 7500, MetalShelf = -2, Drive = 0.9, Muffle = new[] { 1400, 1.0, -9, 330, 0.8, 6 }, Shell = new[] { 680, 1.1, -12, 340, 1.0, 3 } }
                : new Listener { Exhaust = 6, ExhaustTilt = 6, Leak = 35, LeakFrom = 200, LeakCut = 2100, Body = -4, Knock = 2, Ticks = -15, Intake = 24, Starter = -11, Hiss = 14, Fan = 14, ExhaustCut = 1500, IntakeCut = 2400, BodyCut = 170, MetalCut = 9000, MetalShelf = 0, Drive = 0.8, Muffle = new[] { 1400, 1.0, -8, 330, 0.8, 6 }, Shell = new[] { 680, 1.1, -11, 340, 1.0, 3 } };
            // the old pickup: a bare sheet-metal cab close behind the engine, one thin pipe that comes out behind the cab
            if (!s.Diesel && s.NC == 6) return inside
                ? new Listener { Exhaust = 1, ExhaustTilt = 8, Leak = 57, LeakFrom = 300, LeakCut = 2800, Body = 4, Knock = -3, Ticks = -18, Intake = 28, Starter = -22, Hiss = -6, Fan = 3, ExhaustCut = 2000, IntakeCut = 1250, BodyCut = 145, MetalCut = 6500, MetalShelf = -3, Cab = new[] { 1.5, 1.15, 1.35 }, Absorb = 0.36, Dull = 0.30, Drive = 1.0 }
                : new Listener { Exhaust = 2, ExhaustTilt = 9, Leak = 53, LeakFrom = 300, LeakCut = 3200, Body = -20, Knock = -4, Ticks = -21, Intake = 20, Starter = -16, Hiss = -8, Fan = 4, ExhaustCut = 4000, IntakeCut = 2400, BodyCut = 145, MetalCut = 9000, MetalShelf = 0, Drive = 0.8 };
            if (!s.Diesel) return inside
                ? new Listener { Exhaust = -3, ExhaustTilt = 7, Leak = 50, Body = 5, Knock = -1, Ticks = -15, Intake = 39, Starter = -22, Hiss = -6, Fan = 2, ExhaustCut = 1800, IntakeCut = 1400, BodyCut = 150, MetalCut = 7000, MetalShelf = -3, Cab = new[] { 1.5, 1.2, 1.5 }, Absorb = 0.42, Dull = 0.30, Drive = 1.0 }
                : new Listener { Exhaust = 0, ExhaustTilt = 9, Leak = 46, Body = -20, Knock = -3, Ticks = -21, Intake = 26, Starter = -16, Hiss = -10, Fan = 2, ExhaustCut = 4000, IntakeCut = 2500, BodyCut = 150, MetalCut = 9000, MetalShelf = 0, Drive = 0.8 };
            return inside
                ? new Listener { Exhaust = 0, ExhaustTilt = 8, Leak = 58, Body = 0, Knock = -3.5, Ticks = -14, Intake = 6, Starter = -20, Hiss = 5, Fan = 11, Gears = 11, ExhaustCut = 1700, IntakeCut = 900, BodyCut = 140, MetalCut = 6500, MetalShelf = -3, Cab = new[] { 9.0, 2.0, 2.35 }, Absorb = 0.26, Dull = 0.35, Drive = 1.0 }
                : new Listener { Exhaust = 4, ExhaustTilt = 9, Leak = 56, Body = -20, Knock = -3, Ticks = -18, Intake = 2, Starter = -16, Hiss = 0, Fan = 8, Gears = 6, ExhaustCut = 3500, IntakeCut = 1500, BodyCut = 140, MetalCut = 8000, MetalShelf = 0, Drive = 0.8 };
        }
    }
}
