using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEngine;
using WorkingVehicles;

namespace SoundLab
{
    /// <summary>
    /// The mod's sound code at work (the same files that go into the mod) against an imitation of the game's mixer (FakeUnity.cs): test drives
    /// and a reel of the tools, written as WAV and spectrogram, plus the numbers that tell whether the loops stay in step.
    /// </summary>
    static class Preview
    {
        static readonly Dictionary<string, PackedSound> bank = new Dictionary<string, PackedSound>();
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        static FieldInfo Field(string n) { return typeof(WorkingVehicles.Engine).GetField(n, Hidden); }

        // ------------------------------------------------------------------ what is measured

        /// <summary>How far apart the audible engine loops are within the engine's cycle, and how much volume is missing while some come in.</summary>
        sealed class Meter
        {
            readonly WorkingVehicles.Engine engine;
            static readonly FieldInfo Fvoice = Field("voice"), Fmix = Field("mix"), Ffade = Field("fade"), Fgo = Field("go");
            public double Worst, Sum, Dip;
            public int N, Bad, Most, Dips;
            public string WorstAt = "", DipAt = "";
            public Meter(WorkingVehicles.Engine e) { engine = e; }

            public void Block()
            {
                var go = (GameObject)Fgo.GetValue(engine);
                if (go == null) return;
                var on = new List<AudioSource>();
                foreach (AudioSource s in go.sources) if (s.playing) on.Add(s);
                Most = Math.Max(Most, on.Count);
                if (on.Count == 0) return;
                AudioSource top = on[0];
                foreach (AudioSource s in on) if (s.vol > top.vol) top = s;
                double beat = Phase(top);
                foreach (AudioSource s in on)
                {
                    if (s == top || s.vol < 0.12f * top.vol || top.vol < 0.01f) continue;
                    double e = Phase(s) - beat;
                    e = Math.Abs(e - Math.Round(e));
                    N++; Sum += e; if (e > 0.05) Bad++;
                    if (e > Worst) { Worst = e; WorstAt = GameMixer.Clock.ToString("0.00") + " s " + s.clip.name + " vs " + top.clip.name; }
                }
                var v = (EngineVoice)Fvoice.GetValue(engine);
                float x = (float)Fmix.GetValue(engine), k = (x <= 0 ? 0 : x >= 1 ? 1 : (float)Math.Pow(x, 0.62)) * (float)Ffade.GetValue(engine) * Settings.Volume;
                double have = 0, want = 0;
                foreach (AudioSource s in on) have += s.vol * s.vol;
                foreach (float w in v.volume) want += w * k * w * k;
                if (want < 0.0004) return;
                double dip = 10 * Math.Log10(have / want);
                if (dip < -2) Dips++;
                if (dip < Dip) { Dip = dip; DipAt = GameMixer.Clock.ToString("0.00") + " s, " + v.rpm.ToString("0") + " rpm"; }
            }

            static double Phase(AudioSource s) { PackedSound p = bank[s.clip.name.Substring(3)]; double c = s.pos / (p.samples / (double)p.cycles); return c - Math.Floor(c); }

            public override string ToString()
            {
                return "loops " + (N == 0 ? "never two at once" : (Sum / N * 360).ToString("0.0") + " deg apart on average, worst " + (Worst * 360).ToString("0") + (Worst > 0.05 ? " (" + WorstAt + ")" : "") + ", " + (100.0 * Bad / N).ToString("0.00") + " % of the time over 18")
                    + "; worst dip " + Dip.ToString("0.0") + " dB" + (Dip < -2 ? " (" + DipAt + "; " + Dips + " blocks of " + GameMixer.Out.Count + " over 2 dB)" : "") + "; at most " + Most + " loops at once";
            }
        }

        // ------------------------------------------------------------------ a drive

        static void Drive(string kind, string dir, double fps, double callCost, bool cold, int seed)
        {
            bool bus = kind == "bus", cad = kind == "cad", sled = kind == "sled", six = kind == "six", efi = kind == "efi", car = kind == "car" || cad || sled || six || efi;
            GameMixer.Reset();
            GameMixer.CallCost = callCost;
            var rnd = new Random(seed);
            var v = new Veh { root = new GameObject(kind).transform, isBus = bus, isCar = car, Engine = bus ? Parts.Diesel : cad ? Parts.Eight : sled ? Parts.Stroke : six ? Parts.Six : efi ? Parts.Modern : Parts.Four }; string voice = WorkingVehicles.Engine.Kind(v);
            var engine = new WorkingVehicles.Engine();
            var box = new Gearbox();
            box.Bind(v, bus ? Gearbox.Kind.Bus : cad ? Gearbox.Kind.Eight : sled ? Gearbox.Kind.Belt : six ? Gearbox.Kind.Six : efi ? Gearbox.Kind.Modern : car ? Gearbox.Kind.Car : Gearbox.Kind.Truck);
            var meter = new Meter(engine);
            GameMixer.AfterBlock = meter.Block;
            int gears = box.Gears;
            float vel = 0f, vmax = (bus ? 70f : cad ? 115f : sled ? 70f : six ? 92f : efi ? 125f : car ? 100f : 85f) / 3.6f, accel = bus ? 2.0f : car ? 3.4f : 2.8f, starts = 0f;
            double t = 0, nextRpm = 0;
            EngineOutside outside = null;
            bool sitting = true;
            var log = new List<string>();
            var rpms = new System.Text.StringBuilder();
            FieldInfo fv = Field("voice");

            // one frame of the game, in the order the mod does things
            Action<bool, bool, bool> frame = (w, s, off) =>
            {
                double d = 1 / fps * (1 + 0.25 * (rnd.NextDouble() - 0.5));
                if (rnd.Next(400) == 0) d += 0.05;                      // now and then one takes much longer
                t += d;
                GameMixer.To(t);
                float dt = (float)Math.Min(d, 0.05), sdt = (float)Math.Min(d, 0.1);
                SoundBank.Tick(); FadeOut.Tick(sdt); engine.Tick(sdt);
                if (outside != null) outside.Tick(sdt);
                if (sitting)
                {
                    if (starts > 0f) { starts -= dt; if (starts <= 0f) { v.isRunning = true; engine.TurnOn(v); } }
                    if (off && v.isRunning) { v.isRunning = false; engine.ShutDown(); }
                    bool on = v.isRunning, braking;
                    vel = Math.Min(box.Step(vel, on, w, s, accel, 5f, 0.5f, vmax, 4f, 0f, 1f, dt, out braking), vmax);
                    if (on) engine.Drive(v, box, dt); else engine.ShutDown();
                    engine.Tires(v, Math.Min(1f, vel / vmax), dt);
                    var ev = (EngineVoice)fv.GetValue(engine);
                    if (t >= nextRpm && on && ev != null) { nextRpm = t + 0.25; rpms.Append((int)ev.rpm).Append(ev.load > 0.5f ? "+ " : "- "); }
                }
                GameMixer.EndFrame();
            };
            Action<string> say = s => log.Add(s + " " + (int)t / 60 + ":" + ((int)t % 60).ToString("00"));
            Action<double, bool, bool, bool> run = (sec, w, s, off) => { double end = t + sec; while (t < end) { if (cold && t < 1) Thread.Sleep(1); frame(w, s, off); } };
            Action<int> gear = g => { while (box.gear != g) { int was = box.gear; if (was < g) box.ShiftUp(vel); else box.ShiftDown(vel); if (box.gear == was) break; } };

            WorkingVehicles.Engine.Prepare(v);
            if (cold) { v.isRunning = true; engine.TurnOn(v); say("sat down in it, already running"); }
            else
            {
                for (int i = 0; i < 1000 && !Ready(WorkingVehicles.Engine.Kind(v) + "_"); i++) { Thread.Sleep(2); SoundBank.Tick(); }       // the seconds between sitting down and the key
                engine.PlayStarter(v, true); starts = EngineVoice.RunsAt(voice); say("start");
            }
            run(sled ? 5.8 : 5.0, false, false, false);
            say("a touch of gas"); run(0.55, true, false, false); run(1.6, false, false, false);
            say("up to the limiter"); run(1.0, true, false, false); run(2.0, false, false, false);
            for (int g = 1; g <= gears; g++)
            {
                gear(g); say("gear " + g);
                double end = t + (g < gears ? 6 : 9), least = t + 0.6;
                while (t < least || (t < end && box.rpm < (g < gears ? 0.93f : 0.995f))) frame(true, false, false);
            }
            say("flat out"); run(2.5, true, false, false);
            say("coasting"); run(3.0, false, false, false);
            say("braking, down the gears");
            while (vel > 0.3f) { if (box.gear > 1 && !box.Shifting && box.rpm < 0.45f) gear(box.gear - 1); frame(false, true, false); }
            gear(0); run(1.5, false, false, false);
            say("off from high up"); run(0.7, true, false, false); run(2.6, false, false, true);
            say("again, and out of the seat with it running"); engine.PlayStarter(v, true); starts = EngineVoice.RunsAt(voice); run(sled ? 5.0 : 4.2, false, false, false);
            engine.CutStarter(); engine.TurnOff(); sitting = false; outside = new EngineOutside(v);
            Thread.Sleep(60);
            run(3.0, false, false, false);
            say("off, from outside"); v.isRunning = false; outside.Stop(); outside = null; run(2.0, false, false, false);

            Console.WriteLine(kind + " at " + fps + " fps" + (callCost > 1e-5 ? ", slow calls" : "") + (cold ? ", cold" : "") + ": " + meter);
            foreach (string s in GameMixer.Log.Distinct()) Console.WriteLine("   log: " + s);
            Console.WriteLine("   cut off while heard: " + GameMixer.Cuts.Count + (GameMixer.Cuts.Count > 0 ? " (" + string.Join(", ", GameMixer.Cuts.Take(6)) + ")" : ""));
            if (dir == null) return;
            float[] o = GameMixer.Sound(), m = Dsp.Scale(o, Math.Min(0.95 / Dsp.Peak(o), Dsp.FromDb(-17 - Dsp.Loudness(o, GameMixer.SR))));
            Wav.Write(Path.Combine(dir, kind + ".wav"), m, GameMixer.SR);
            Picture.Spectrogram(Path.Combine(dir, kind + ".png"), m, GameMixer.SR, 1500, 400, m.Length / (double)GameMixer.SR);
            Console.WriteLine("   " + string.Join(", ", log) + "\n   peak " + Dsp.Db(Dsp.Peak(o)).ToString("0.0") + " dB at volume 1; rpm every 1/4 s (+ pulling): " + rpms);
            var lv = new System.Text.StringBuilder("   level every second (K, dB at volume 1):");
            for (int i = 0; i + GameMixer.SR <= o.Length; i += GameMixer.SR) lv.Append(" " + Dsp.Loudness(o.Skip(i).Take(GameMixer.SR).ToArray(), GameMixer.SR).ToString("0"));
            Console.WriteLine(lv);
        }

        static bool Ready(string kind) { foreach (string n in bank.Keys) if (n.StartsWith(kind) && !n.Contains("outside") && SoundBank.Clip(n) == null) return false; return true; }

        // ------------------------------------------------------------------ the tools

        static void Reel(string dir)
        {
            GameMixer.Reset();
            GameMixer.CallCost = 3e-6;
            double t = 0;
            var log = new List<string>();
            WorkSounds.Prepare();
            Action<double> run = sec => { double end = t + sec; while (t < end) { t += 1 / 60.0; GameMixer.To(t); WorkSounds.Tick(1 / 60f); FadeOut.Tick(1 / 60f); GameMixer.EndFrame(); } };
            Action<string> say = s => log.Add(s + " 0:" + ((int)t).ToString("00"));
            Action<string, string, float, float> hold = (what, kind, time, until) =>
            {
                say(what);
                WorkSounds.Hold(kind, time);
                float h = 0f;
                while (h < Math.Min(time, until)) { h += 1 / 60f; WorkSounds.HoldTick(h); run(1 / 60.0); }
                if (until < time) WorkSounds.HoldCancel();
                run(0.75);
            };
            run(0.3);
            hold("bolt, loosening", "bolt", 1.0f, 9f); hold("bolt, tightening", "bolt", 1.0f, 9f);
            hold("the same with quality tools", "bolt", 0.7f, 9f); hold("(tightening)", "bolt", 0.7f, 9f);
            hold("let go right away", "bolt", 1.0f, 0.12f); hold("let go half way", "bolt", 1.0f, 0.5f);
            hold("spark plug", "plug", 1.3f, 9f); hold("battery clamp", "clamp", 0.8f, 9f);
            hold("rubber boot", "clip", 0.35f, 9f);
            foreach (string k in new[] { "heavy", "cover", "small", "belt" }) { say(k + " part off and on"); WorkSounds.Part(k, false); run(1.0); WorkSounds.Part(k, true); run(1.2); }
            AudioSource src = SoundBank.Source(new GameObject("reel"), 0f, 1f, 9f);
            say("switches");
            foreach (string k in new[] { "switchon", "switchoff" }) { string n = SoundBank.Any(k); src.PlayOneShot(SoundBank.Clip(n, true), SoundBank.Gain(n)); run(0.7); }
            foreach (string k in new[] { "fan", "snow", "pour", "whistle" })
            {
                var go = new GameObject(k);
                AudioSource s = SoundBank.Source(go, 0f, 1f, 9f);
                s.clip = SoundBank.Clip(k, true);
                s.loop = true;
                s.volume = SoundBank.Gain(k) * (float)Dsp.FromDb(-24 - Tools.Loudest(new Clip { D = Dsp.Scale(s.clip.d, SoundBank.Gain(k)), SR = s.clip.frequency, Loop = true }));
                say(k); s.Play(); run(1.8); FadeOut.Add(go, 0.12f, s); run(0.3);
            }
            for (int k = 0; k < 3; k++) { say("blow-off"); src.PlayOneShot(SoundBank.Clip("blow" + k, true), 0.25f * SoundBank.Gain("blow" + k)); run(1.1); }
            float[] o = GameMixer.Sound(), m = Dsp.Scale(o, 0.95 / Dsp.Peak(o));
            Wav.Write(Path.Combine(dir, "tools.wav"), m, GameMixer.SR);
            Picture.Spectrogram(Path.Combine(dir, "tools.png"), m, GameMixer.SR, 1500, 400, m.Length / (double)GameMixer.SR);
            Console.WriteLine("tools: " + string.Join(", ", log) + "; peak " + Dsp.Db(Dsp.Peak(o)).ToString("0.0") + " dB");
            foreach (string s in GameMixer.Log.Distinct()) Console.WriteLine("   log: " + s);
            Console.WriteLine("   cut off while heard: " + GameMixer.Cuts.Count + (GameMixer.Cuts.Count > 0 ? " (" + string.Join(", ", GameMixer.Cuts.Take(6)) + ")" : ""));
        }

        /// <summary>drive [outDir] car,truck,bus,cad,sled,tools : writes them. drive [any] test : only the numbers, in worse conditions.</summary>
        public static void Run(string dir, string what)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            foreach (PackedSound p in SoundBank.All()) bank[p.name] = p;
            if (bank.Count == 0) { Console.WriteLine("no sounds.bin inside: build again after making it"); return; }
            if (what.StartsWith("test"))
                foreach (string k in what.Length > 5 ? what.Substring(5).Split('+') : new[] { "car", "bus", "cad", "sled", "six", "efi" })
                {
                    Drive(k, null, 45, 3e-6, true, 4);              // first: nothing is unpacked yet
                    Drive(k, null, 30, 3e-6, false, 1); Drive(k, null, 144, 3e-6, false, 2); Drive(k, null, 60, 6e-5, false, 3);
                    GameMixer.Unruly = true; Console.WriteLine("  (the worst the game could do)"); Drive(k, null, 60, 3e-6, false, 6); Drive(k, null, 30, 3e-6, false, 7); GameMixer.Unruly = false;
                }
            else
            {
                Directory.CreateDirectory(dir);
                foreach (string k in what.Split(',')) if (k == "tools") Reel(dir); else Drive(k, dir, 60, 3e-6, false, 5);
            }
            Console.WriteLine("(" + w.Elapsed.TotalSeconds.ToString("0.0") + " s)");
        }
    }
}
