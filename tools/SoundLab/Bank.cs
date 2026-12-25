using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using WorkingVehicles;

namespace SoundLab
{
    /// <summary>Packs a sound the way SoundCodec.Unpack (the mod) reads it.</summary>
    static class Packer
    {
        sealed class Bits
        {
            readonly List<byte> o = new List<byte>(); int cur, used;
            public void Put(int v, int n) { for (int i = n - 1; i >= 0; i--) { cur = (cur << 1) | (v >> i & 1); if (++used == 8) { o.Add((byte)cur); cur = 0; used = 0; } } }
            public byte[] Done() { while (used != 0) Put(0, 1); return o.ToArray(); }
        }

        public static byte[] Pack(float[] d, int shift)
        {
            int n = d.Length, top = 32767 >> shift; double k = 32768.0 / (1 << shift); var v = new int[n];
            for (int i = 0; i < n; i++) v[i] = Math.Max(-top, Math.Min(top, (int)Math.Round(d[i] * k)));
            var w = new Bits(); Func<int, int> at = i => i < 0 ? 0 : v[i]; var z = new int[SoundCodec.Block]; var best = new int[SoundCodec.Block];
            for (int s = 0; s < n; s += SoundCodec.Block)
            {
                int m = Math.Min(SoundCodec.Block, n - s), bo = 0, bk = 0; long bb = long.MaxValue;
                for (int order = 0; order < 4; order++)
                {
                    for (int j = 0; j < m; j++) { int i = s + j, g = order == 0 ? 0 : order == 1 ? at(i - 1) : order == 2 ? 2 * at(i - 1) - at(i - 2) : 3 * at(i - 1) - 3 * at(i - 2) + at(i - 3), e = v[i] - g; z[j] = (e << 1) ^ (e >> 31); }
                    for (int q = 0; q < 15; q++) { long b = 0; for (int j = 0; j < m; j++) { int u = z[j] >> q; b += u >= SoundCodec.Escape ? SoundCodec.Escape + SoundCodec.RawBits : u + 1 + q; } if (b < bb) { bb = b; bo = order; bk = q; Array.Copy(z, best, m); } }
                }
                w.Put(bo, 2); w.Put(bk, 4);
                for (int j = 0; j < m; j++) { int u = best[j] >> bk; if (u >= SoundCodec.Escape) { w.Put(0, SoundCodec.Escape); w.Put(best[j], SoundCodec.RawBits); } else { w.Put(1, u + 1); w.Put(best[j] & ((1 << bk) - 1), bk); } }
            }
            return w.Done();
        }

        /// <summary>To another sampling rate (band-limited). A loop keeps closing exactly.</summary>
        public static float[] Resample(float[] d, int from, int to, bool loop)
        {
            if (from == to) return d; int n = (int)Math.Round(d.Length * (double)to / from), H = 34; double step = loop ? d.Length / (double)n : from / (double)to, cut = Math.Min(1.0, to / (double)from) * 0.95; var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                double p = i * step, sum = 0; int k0 = (int)Math.Floor(p);
                for (int k = k0 - H + 1; k <= k0 + H; k++)
                {
                    double x = p - k, y = Math.PI * cut * x, s = Math.Abs(y) < 1e-9 ? 1 : Math.Sin(y) / y, c = 0.5 + 0.5 * Math.Cos(Math.PI * x / H); int q = k;
                    if (loop) { q %= d.Length; if (q < 0) q += d.Length; } else if (q < 0 || q >= d.Length) continue;
                    sum += d[q] * s * c * cut;
                }
                o[i] = (float)sum;
            }
            return o;
        }
    }

    static partial class Lab
    {
        const int EngineRate = 24000;

        /// <summary>Between the K and A weightings: at the low volume the mod is played, the ear is somewhere between the two.</summary>
        static double Heard(float[] d, int sr) { return (Dsp.Loudness(d, sr) + Old.A(d, sr)) / 2; }

        /// <summary>How loud each loop has to be (dB, with the volume option at 1): the old sound's own curve, louder pulling and softer coasting.</summary>
        static double Target(Point p)
        {
            bool di = p.Spec.Diesel, big = p.Spec.NC == 8, six = !di && p.Spec.NC == 6, two = p.Spec.Two; double x = two ? (p.Rpm - 1500) / 6500 : di ? (p.Rpm - 650) / 2250 : p.Spec.Injected ? (p.Rpm - 700) / 4800 : big ? (p.Rpm - 600) / 4000 : six ? (p.Rpm - 600) / 3400 : (p.Rpm - 850) / 5150;
            double[] xs = { 0, 0.297, 0.635, 1 }, ys = two ? new[] { -31.8, -27.4, -23.6, -21.2 } : di ? new[] { -33.2, -28.9, -25.3, -22.5 } : p.Spec.Injected ? new[] { -32.4, -27.9, -24.4, -21.8 } : big ? new[] { -32.0, -27.6, -24.4, -22.0 } : six ? new[] { -32.0, -27.8, -24.4, -21.9 } : new[] { -32.2, -27.9, -24.3, -21.6 };
            int i = x < xs[1] ? 0 : x < xs[2] ? 1 : 2; double y = ys[i] + (ys[i + 1] - ys[i]) * (x - xs[i]) / (xs[i + 1] - xs[i]);
            return p.Kind == "idle" ? y : p.Kind == "on" ? y + 1.2 : y - 2.6 - 1.2 * x;
        }

        sealed class Item { public string Name; public int SR; public float[] D; public bool Loop; public double Gain, Rpm; public int Cycles, Shift; public string Note = ""; }

        /// <summary>Stores a sound near full scale and remembers in 'Gain' what brings it back; the few peaks that would not fit are rounded off.</summary>
        static Item Fit(string name, float[] d, int sr, bool loop, double gain, int shift)
        {
            double k = 6.0; float[] o = d; string note = "";
            while (Dsp.Peak(o) * gain > 0.97 && k > 1.2) { o = Tools.Soft(d, k * Dsp.Peak(d) / (6.0 * Dsp.Rms(d))); k *= 0.93; note = " peaks rounded"; }
            double pk = Dsp.Peak(o); return new Item { Name = name, SR = sr, D = Dsp.Scale(o, 0.98 / pk), Loop = loop, Gain = gain * pk / 0.98, Shift = shift, Note = note };
        }

        static void MakeBank(string stems, string file)
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); List<Point> pts = Points(); var loops = new Item[pts.Count]; var outs = new Item[pts.Count]; var idleK = new Dictionary<string, double>(); var lines = new string[pts.Count];
            Parallel.For(0, pts.Count, i =>
            {
                Point p = pts[i]; Stems s = Read(Path.Combine(stems, p.Name + ".bin"));
                float[] m = Packer.Resample(Mixer.Mix(p.Spec, s, Ears.For(p.Spec, true), 9, null), 32000, EngineRate, true); double k = Dsp.FromDb(Target(p) - Heard(m, EngineRate));
                loops[i] = Fit(p.Name, m, EngineRate, true, k, 5); loops[i].Rpm = s.Rpm; loops[i].Cycles = s.Cycles;
                lines[i] = p.Name.PadRight(17) + " target " + N(Target(p)) + "  K " + N(Dsp.Loudness(m, EngineRate) + Dsp.Db(k)) + "  A " + N(Old.A(m, EngineRate) + Dsp.Db(k)) + "  gain " + N(loops[i].Gain, "0.000");
                if (p.Kind != "idle") return;
                lock (idleK) idleK[p.Spec.Name] = k;
                float[] o = Packer.Resample(Mixer.Mix(p.Spec, s, Ears.For(p.Spec, false), 9, null), 32000, EngineRate, true);
                outs[i] = Fit(p.Name.Replace("idle", "outside"), o, EngineRate, true, Dsp.FromDb(Target(p) - 0.5 - Heard(o, EngineRate)), 5); outs[i].Rpm = s.Rpm; outs[i].Cycles = s.Cycles;
            });
            Spec[] spec = Specs.All(); var runs = new Item[spec.Length * 3]; var curves = new string[runs.Length];
            Parallel.For(0, runs.Length, i =>
            {
                Spec sp = spec[i / 3]; int kind = i % 3; Stems s = kind == 2 ? Runs.Stop(sp, 21) : Runs.Start(sp, kind == 0, 21); float[] m = Packer.Resample(Cut(Mixer.Mix(sp, s, Ears.For(sp, true), 9, null)), 32000, EngineRate, false);
                runs[i] = Fit(sp.Name + (kind == 0 ? "_start" : kind == 1 ? "_fail" : "_stop"), m, EngineRate, false, idleK[sp.Name], 5);
                var rp = new System.Text.StringBuilder(); for (double t = Runs.Lead; t < s.Exh.Length / 32000.0 - 0.02; t += 0.1) rp.Append(N(s.Omega[(int)(t * 32000)] * 30 / Math.PI, "0") + "f, "); curves[i] = runs[i].Name + ": " + s.Info + "; loudness " + N(Dsp.Loudness(m, EngineRate) + Dsp.Db(idleK[sp.Name])) + "\n   rpm each 0.1 s: " + rp;
            });
            List<Clip> tools = Tools.All(); var small = new Item[tools.Count];
            Parallel.For(0, tools.Count, i => { Clip c = tools[i]; small[i] = Fit(c.Name, c.D, c.SR, c.Loop, Dsp.FromDb(c.Level - Tools.Loudest(c)), c.Loop ? 6 : 4); });

            var all = loops.Concat(outs.Where(o => o != null)).Concat(runs).Concat(small).ToList(); var packed = new byte[all.Count][]; var errs = new double[all.Count];
            Parallel.For(0, all.Count, i =>
            {
                Item t = all[i]; packed[i] = Packer.Pack(t.D, t.Shift);
                float[] back = SoundCodec.Unpack(new PackedSound { samples = t.D.Length, shift = t.Shift, data = packed[i] }); double e = 0; for (int j = 0; j < back.Length; j++) e = Math.Max(e, Math.Abs(back[j] - Math.Max(-0.99994, Math.Min(0.99994, t.D[j])))); errs[i] = e * 32768 / (1 << t.Shift);
            });
            using (var o = new BinaryWriter(File.Create(file)))
            {
                o.Write(SoundCodec.Magic); o.Write(all.Count);
                for (int i = 0; i < all.Count; i++) { Item t = all[i]; o.Write(t.Name); o.Write(t.SR); o.Write(t.D.Length); o.Write(t.Loop); o.Write((float)t.Gain); o.Write((float)t.Rpm); o.Write(t.Cycles); o.Write((byte)t.Shift); o.Write(packed[i].Length); o.Write(packed[i]); }
            }
            foreach (string s in lines) Console.WriteLine(s); foreach (string s in curves) Console.WriteLine(s);
            foreach (Item t in outs.Where(o => o != null).Concat(runs)) Console.WriteLine(t.Name.PadRight(17) + " gain " + N(t.Gain, "0.000") + t.Note); Console.WriteLine("peaks rounded: " + string.Join(" ", all.Where(t => t.Note != "").Select(t => t.Name)));
            Console.WriteLine("loudest gain " + N(all.Max(t => t.Gain), "0.000") + ", worst unpacking error " + N(errs.Max(), "0.00") + " steps (0.5 is perfect)");
            Func<Func<Item, bool>, string> size = f => { long b = 0, n = 0; for (int i = 0; i < all.Count; i++) if (f(all[i])) { b += packed[i].Length; n += all[i].D.Length; } return N(b / 1024.0, "0") + " KB (" + N(b * 8.0 / n, "0.0") + " bits per sample)"; };
            Console.WriteLine(all.Count + " sounds, " + N(new FileInfo(file).Length / 1048576.0, "0.00") + " MB: engines " + size(t => t.Rpm > 0) + ", starts " + size(t => t.Name.Contains("_") && t.Rpm == 0) + ", tools " + size(t => t.SR == 44100) + ", other loops " + size(t => t.SR == 32000) + "  (" + N(w.Elapsed.TotalSeconds) + " s)");
        }
    }
}
