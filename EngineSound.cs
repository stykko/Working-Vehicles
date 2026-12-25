using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The engine as the driver hears it: the starter, the engine running, shutting off, and the tires on the snow. The car and the pickup
    /// have a petrol four, the prison bus its own diesel six, the mod's own cars a big V8, those of around 1990 a smaller injected one, the snowmobile a two-stroke single, the old pickups a petrol six. It runs on loops made at several engine speeds, pulling and coasting
    /// (EngineVoice says which ones and how loud), all kept at the same point of the engine's cycle: that way going from one to the next is
    /// not heard as two engines. The sounds are in sounds.bin (tools\SoundLab makes them; nothing is recorded or taken from anywhere).
    /// </summary>
    internal sealed class Engine
    {
        sealed class Track
        {
            public EngineVoice.Loop loop;
            public AudioSource s;
            public double cycle;              // samples in one engine cycle (two turns)
            public bool ready, on, locked;    // it has its clip; it is playing; it is in step with the others
            public bool wanted;
            public float want, env, heard, age, lastErr, nudge, quiet;
        }

        const float Silent = 0.0004f;         // turning in step but not needed yet (not zero: the game may stop following a sound with no volume)

        Veh veh;
        EngineVoice voice;
        Track[] tracks;
        GameObject go, startGo, stopGo, tiresGo;
        AudioSource startSrc, stopSrc, tiresSrc;
        float startGain, tiresGain, tiresVol;
        bool startOk;
        int lead = -1;                        // the loop that sets the beat
        float mix = 1f;                       // 0 = the start clip, 1 = the loops
        float fade;
        bool dying;
        float dying01;
        int seeks;
        float worst;
        readonly System.Random rnd = new System.Random();
        static bool warned;

        // ------------------------------------------------------------------ what each vehicle has

        public static string Kind(Veh v) { switch (v.Engine) { case Parts.Diesel: return "diesel"; case Parts.Eight: return "v8"; case Parts.Stroke: return "sled"; case Parts.Six: return "six"; case Parts.Modern: return "efi"; default: return "gas"; } }
        /// <summary>Its idling speed, and the one it does not go over (rpm).</summary>
        public static int IdleOf(Veh v) { switch (v.Engine) { case Parts.Diesel: return 650; case Parts.Eight: case Parts.Six: return 600; case Parts.Modern: return 700; case Parts.Stroke: return 1500; default: return 850; } }
        static float RedOf(Veh v) { switch (v.Engine) { case Parts.Diesel: return 2900f; case Parts.Eight: return 4600f; case Parts.Stroke: return 8000f; case Parts.Six: return 4000f; case Parts.Modern: return 5500f; default: return v.isCar ? 6000f : 5000f; } }
        /// <summary>The loop after the idling one.</summary>
        static string NextOf(Veh v) { switch (v.Engine) { case Parts.Diesel: case Parts.Eight: case Parts.Six: return "800"; case Parts.Modern: return "930"; case Parts.Stroke: return "1950"; default: return "1150"; } }

        /// <summary>Where the engine is, in the vehicle's space.</summary>
        public static Vector3 At(Veh v)
        {
            try { if (v.hood != null) return v.root.InverseTransformPoint(v.hood.PointEngine()); } catch (Exception) { }
            return v.isBus ? Bus.EngineLocal : Vector3.zero;
        }

        /// <summary>Someone sat down: this engine's sounds get ready, the first ones to be heard first.</summary>
        public static void Prepare(Veh v)
        {
            if (!Settings.Sound()) return;
            string k = Kind(v) + "_", second = NextOf(v);
            SoundBank.Want(k + "start", k + "idle", k + "off_" + second, k + "on_" + IdleOf(v), k + "on_" + second, k + "stop", k + "off", k + "on", k + "fail", "snow", "switch");
            if (v.isBus) SoundBank.Want("whistle", "blow"); else SoundBank.Want("fan");
        }

        static List<EngineVoice.Loop> Loops(string kind)
        {
            var l = new List<EngineVoice.Loop>();
            foreach (PackedSound p in SoundBank.All())
                if (p.loop && p.rpm > 0f && p.name.StartsWith(kind + "_", StringComparison.Ordinal) && !p.name.Contains("outside"))
                    l.Add(new EngineVoice.Loop { name = p.name, rpm = p.rpm, gain = p.gain, cycles = p.cycles, samples = p.samples, rate = p.rate, pull = p.name.Contains("_on_") });
            return l;
        }

        /// <summary>How loud the engine of this vehicle is: the general volume and its own (Mod Options).</summary>
        public static float Level(Veh v)
        {
            float x = Settings.VolumeEngine();
            if (v != null) x *= Settings.Tune(v.Kind).volume;
            return x < 0f ? 0f : x > 1f ? 1f : x;
        }
        static float Share(float x) { return x <= 0f ? 0f : x >= 1f ? 1f : (float)Math.Pow(x, 0.62); }

        static GameObject Place(string name, Veh v)
        {
            var g = new GameObject(name);
            g.transform.SetParent(v.root, false);
            g.transform.localPosition = At(v);
            return g;
        }

        static AudioSource Speaker(GameObject g, bool outside)
        {
            // inside: in the cab with you, but a bit of it comes from where the engine is; outside: it is where the vehicle is
            AudioSource s = outside ? SoundBank.Source(g, 1f, 4f, 55f) : SoundBank.Source(g, 0.35f, 3f, 45f);
            s.priority = 20;
            return s;
        }

        void Warn(string what, Exception e)
        {
            if (warned) return;
            warned = true;
            MelonLogger.Warning("[Sound] engine, " + what + ": " + e.Message);
        }

        // ------------------------------------------------------------------ starter

        /// <summary>The starter turns: the engine catches (and settles into idle in the same take), or it does not.</summary>
        public void PlayStarter(Veh v, bool ok)
        {
            try
            {
                CutStarter();
                if (stopGo != null) FadeOut.Add(stopGo, 0.08f, stopSrc);
                stopGo = null; stopSrc = null;
                if (v == null || v.root == null || !Settings.Sound()) return;
                string n = Kind(v) + (ok ? "_start" : "_fail");
                AudioClip c = SoundBank.Clip(n, true);
                if (c == null) return;
                startOk = ok;
                startGain = SoundBank.Gain(n);
                startGo = Place("WV_Starter", v);
                startSrc = Speaker(startGo, false);
                startSrc.clip = c;
                startSrc.volume = Level(v) * startGain;
                startSrc.Play();
                UnityEngine.Object.Destroy(startGo, c.length + 0.3f);
            }
            catch (Exception e) { Warn("starter", e); }
        }

        /// <summary>Left the seat with the starter still turning.</summary>
        public void CutStarter()
        {
            if (startGo != null) FadeOut.Add(startGo, 0.1f, startSrc);
            startGo = null; startSrc = null;
        }

        // ------------------------------------------------------------------ running

        /// <summary>The engine runs. After the starter its take goes on and the loops take over from it; already running, they just come in.</summary>
        public void TurnOn(Veh v)
        {
            try
            {
                if (go != null) Quiet(0.12f);
                if (v == null || v.root == null || !Settings.Sound()) return;
                veh = v;
                Prepare(v);
                voice = new EngineVoice(Loops(Kind(v)), IdleOf(v), RedOf(v), v.isBus);
                if (voice.loops.Length == 0) return;
                go = Place("WV_Engine", v);
                tracks = new Track[voice.loops.Length];
                for (int i = 0; i < tracks.Length; i++)
                {
                    EngineVoice.Loop l = voice.loops[i];
                    var t = new Track { loop = l, cycle = l.samples / (double)l.cycles, s = Speaker(go, false) };
                    t.s.loop = true;
                    tracks[i] = t;
                }
                lead = -1; dying = false; fade = 0f; seeks = 0; worst = 0f;
                bool starting = startOk && startSrc != null && startSrc.isPlaying;
                mix = starting ? 0f : 1f;
                voice.Jump(starting ? EngineVoice.StartRpm(Kind(v), startSrc.time) : voice.idle, 0f);
            }
            catch (Exception e) { Warn("turning on", e); }
        }

        /// <summary>Every frame while the engine runs with someone at the wheel.</summary>
        public void Drive(Veh v, Gearbox box, float dt)
        {
            try
            {
                if (!Settings.Sound()) { if (go != null || startGo != null) { CutStarter(); TurnOff(); } return; }
                if (go == null || veh != v || dying) TurnOn(v);
                if (go == null) return;
                float least = 0f;
                if (mix < 1f)
                {
                    float t = startSrc != null && startSrc.isPlaying ? startSrc.time : 99f;
                    mix = EngineVoice.HandOver(Kind(v), mix, t, box.throttle > 0f, dt);
                    if (t < 90f) { least = EngineVoice.StartRpm(Kind(v), t); startSrc.volume = Level(v) * startGain * Share(1f - mix); }
                }
                voice.Drive(box, least, dt);
                Sound(dt);
            }
            catch (Exception e) { Warn("running", e); }
        }

        void Sound(float dt)
        {
            fade = Math.Min(1f, fade + dt / 0.25f);
            float k = Level(veh) * Share(mix) * fade;

            // the loudest one sets the beat (once chosen it stays, unless it gets much quieter than another)
            int loud = -1;
            for (int i = 0; i < tracks.Length; i++)
            {
                Track t = tracks[i];
                if (t.on && !t.s.isPlaying) t.on = false;           // the vehicle was hidden for a moment: it comes in again
                if (t.on && t.locked && (loud < 0 || t.heard > tracks[loud].heard)) loud = i;
            }
            if (lead < 0 || !tracks[lead].on || (loud >= 0 && tracks[lead].heard < 0.5f * tracks[loud].heard)) lead = loud;
            double beat = lead < 0 ? 0.0 : Phase(tracks[lead]);

            float need = 0f, have = 0f;
            for (int i = 0; i < tracks.Length; i++)
            {
                Track t = tracks[i];
                t.want = voice.volume[i] * k;
                t.wanted = voice.near[i] || voice.volume[i] > 0f;
                t.quiet = t.heard <= Silent ? t.quiet + dt : 0f;
                if (!t.wanted)
                {
                    if (!t.on) continue;
                    t.heard = Math.Max(Silent, t.heard * (float)Math.Exp(-70f * dt));
                    if (t.quiet < SoundBank.Settle) continue;           // the mixer may not have got to the silence yet: stopped now, it would click
                    t.s.Stop();
                    t.on = false;
                    if (lead == i) lead = -1;
                    continue;
                }
                need += t.want * t.want;
                if (!t.on)
                {
                    if (!Begin(t, voice.pitch[i], beat)) continue;
                    if (lead < 0) { lead = i; beat = Phase(t); t.locked = true; t.env = 1f; }
                }
                else if (i != lead) InStep(t, beat, dt);
                else t.nudge = 0f;
                if (t.locked) t.env = Math.Min(1f, t.env + dt / 0.05f);
                have += t.want * t.want * t.env * t.env;
            }
            // while one is still coming in, the others make up for it
            float lift = have > 0f && have < need ? Math.Min(1.7f, (float)Math.Sqrt(need / have)) : 1f;

            // all the speeds one right after the other: a block mixed between two of them would put them out of step
            for (int i = 0; i < tracks.Length; i++) if (tracks[i].on) tracks[i].s.pitch = voice.pitch[i] * (1f + tracks[i].nudge);
            for (int i = 0; i < tracks.Length; i++)
            {
                Track t = tracks[i];
                if (!t.on) continue;
                if (t.wanted) t.heard = Math.Max(Silent, t.want * t.env * lift);
                t.s.volume = t.heard;
            }
        }

        static double Phase(Track t) { double c = t.s.timeSamples / t.cycle; return c - Math.Floor(c); }
        static float Wrap(double cycles) { return (float)(cycles - Math.Round(cycles)); }        // -0.5 .. 0.5

        /// <summary>A loop starts turning, silent, at the point of the cycle where the others are. False if its clip is not ready yet.</summary>
        bool Begin(Track t, float pitch, double beat)
        {
            if (!t.ready)
            {
                AudioClip c = SoundBank.Clip(t.loop.name);
                if (c == null) return false;
                t.s.clip = c;
                t.ready = true;
            }
            t.s.volume = Silent;
            t.s.pitch = pitch;
            t.s.timeSamples = (int)((rnd.Next(t.loop.cycles - 1) + beat) * t.cycle);
            t.s.Play();
            t.on = true; t.locked = false;
            t.env = 0f; t.age = 0f; t.lastErr = 9f; t.nudge = 0f; t.heard = Silent; t.quiet = 0f;
            return true;
        }

        /// <summary>
        /// Keeps a loop at the same point of the engine's cycle as the one that leads. The game moves the sounds in blocks of some 20 ms, on
        /// its own thread: now and then one starts a block late, or one of the two positions is read half way through (that is why a
        /// difference only counts when it is seen twice).
        /// </summary>
        void InStep(Track t, double beat, float dt)
        {
            t.age += dt;
            float err = Wrap(beat - Phase(t));                          // + it is behind
            bool twice = Math.Abs(Wrap(err - t.lastErr)) < 0.02f;
            t.lastErr = err;
            if (Math.Abs(err) < 0.03f) { if (twice) t.locked = true; }
            else if (twice && (!t.locked || t.heard < 0.1f * tracks[lead].heard))
            {
                double at = t.s.timeSamples + err * t.cycle;            // not heard yet: straight to its place
                if (at < 0.0) at += t.loop.samples; else if (at >= t.loop.samples) at -= t.loop.samples;
                t.s.timeSamples = (int)at;
                t.lastErr = 9f;
                seeks++;
            }
            if (t.age > 0.3f) t.locked = true;                          // whatever happens, it has to be heard
            if (t.locked && twice && t.heard > 0.2f * tracks[lead].heard) worst = Math.Max(worst, Math.Abs(err));
            t.nudge = t.locked && twice ? Math.Max(-0.04f, Math.Min(0.04f, err * 600f / voice.rpm)) : 0f;     // heard: it catches up little by little
        }

        // ------------------------------------------------------------------ shutting off

        /// <summary>The key, no fuel, no battery, something broke: the engine runs down and stops (nothing happens if it was not running).</summary>
        public void ShutDown()
        {
            if (go == null || dying) return;
            if (mix < 1f) { CutStarter(); fade = Math.Min(fade, mix); mix = 1f; }
            dying = true;
            dying01 = voice.At01(voice.rpm);
        }

        /// <summary>Every frame, driven or not.</summary>
        public void Tick(float dt)
        {
            if (!dying) return;
            try
            {
                if (go == null || veh.root == null) { dying = false; return; }
                dying01 = Math.Max(0.16f, dying01 - 1.1f * dt);         // from high up it comes down to idle speed first
                voice.Step(dying01, 0f, false, dt);
                Sound(dt);
                if (voice.rpm < voice.idle * 1.12f) Finish();
            }
            catch (Exception e) { dying = false; Warn("stopping", e); }
        }

        /// <summary>Nobody at the wheel any more.</summary>
        public void TurnOff()
        {
            try
            {
                Finish();
                if (tiresGo != null) FadeOut.Add(tiresGo, 0.15f, tiresSrc);
            }
            catch (Exception e) { Warn("turning off", e); }
            tiresGo = null; tiresSrc = null;
        }

        /// <summary>The loops go; if the engine was shutting off, its last turns are heard.</summary>
        void Finish()
        {
            bool stops = dying;
            dying = false;
            if (go == null) return;
            if (stops && veh.root != null) stopGo = PlayStop(veh, false, out stopSrc);
            Quiet(stops ? 0.1f : 0.15f);
        }

        void Quiet(float time)
        {
            if (Settings.Debug() && worst > 0f) MelonLogger.Msg("[Sound] engine loops: put in step " + seeks + " times, worst heard " + (worst * 360f).ToString("0") + " degrees off");
            var s = new List<AudioSource>();
            if (tracks != null) foreach (Track t in tracks) if (t != null && t.on) s.Add(t.s);
            FadeOut.Add(go, time, s.ToArray());
            go = null; tracks = null; lead = -1;
        }

        /// <summary>The engine stops: a last few turns and the mounts settling.</summary>
        public static GameObject PlayStop(Veh v, bool outside, out AudioSource src)
        {
            src = null;
            string n = Kind(v) + "_stop";
            AudioClip c = Settings.Sound() ? SoundBank.Clip(n, true) : null;
            if (c == null) return null;
            GameObject g = Place("WV_EngineStop", v);
            src = Speaker(g, outside);
            src.clip = c;
            src.volume = Level(v) * SoundBank.Gain(n);
            src.Play();
            UnityEngine.Object.Destroy(g, c.length + 0.3f);
            return g;
        }

        // ------------------------------------------------------------------ tires

        /// <summary>Every frame at the wheel: the tires on the snow, with the engine or without it. 'speed' = 0..1 of the top speed (0 in the air).</summary>
        public void Tires(Veh v, float speed, float dt)
        {
            try
            {
                float want = Settings.Sound() ? Level(v) * Math.Min(1f, speed * 5f) * (0.25f + 0.75f * Math.Min(1f, speed)) : 0f;
                if (tiresGo == null)
                {
                    if (want < 0.0005f) return;
                    AudioClip c = SoundBank.Clip("snow");
                    if (c == null) return;
                    tiresGain = SoundBank.Gain("snow");
                    tiresGo = new GameObject("WV_Tires");
                    tiresGo.transform.SetParent(v.root, false);
                    tiresSrc = Speaker(tiresGo, false);
                    tiresSrc.clip = c;
                    tiresSrc.loop = true;
                    tiresVol = 0f;
                }
                tiresVol += (want - tiresVol) * (1f - (float)Math.Exp(-14f * dt));
                bool playing = tiresSrc.isPlaying;
                if (want <= 0f && tiresVol < 0.0005f) { if (playing) tiresSrc.Stop(); return; }
                tiresSrc.volume = tiresVol * tiresGain;
                tiresSrc.pitch = 0.8f + 0.6f * Math.Min(1f, speed);
                if (!playing) { tiresSrc.timeSamples = rnd.Next(tiresSrc.clip.samples); tiresSrc.Play(); }
            }
            catch (Exception e) { Warn("tires", e); }
        }
    }

    /// <summary>An engine left running with nobody at the wheel: one idling loop, heard from where the vehicle is.</summary>
    internal sealed class EngineOutside
    {
        readonly Veh veh;
        readonly string name;
        GameObject go;
        AudioSource s;
        float fade, drift, driftTo, driftT;
        static readonly System.Random rnd = new System.Random();

        public EngineOutside(Veh v)
        {
            veh = v;
            name = Engine.Kind(v) + "_outside_" + Engine.IdleOf(v);
            SoundBank.Want(name, Engine.Kind(v) + "_stop");
        }

        public void Tick(float dt)
        {
            if (!Settings.Sound()) { if (go != null) Quiet(); return; }
            if (go == null)
            {
                AudioClip c = SoundBank.Clip(name);
                if (c == null) return;                    // still being unpacked
                go = new GameObject("WV_EngineOutside");
                go.transform.SetParent(veh.root, false);
                go.transform.localPosition = Engine.At(veh);
                s = SoundBank.Source(go, 1f, 4f, 55f);
                s.priority = 40;
                s.clip = c;
                s.loop = true;
                s.volume = 0f;
                s.timeSamples = rnd.Next(c.samples);
                fade = 0f;
            }
            if (!s.isPlaying) s.Play();
            // it does not turn perfectly even
            driftT -= dt;
            if (driftT <= 0f) { driftT = 0.4f + 0.9f * (float)rnd.NextDouble(); driftTo = 2f * (float)rnd.NextDouble() - 1f; }
            drift += (driftTo - drift) * (1f - (float)Math.Exp(-2.2f * dt));
            fade = Math.Min(1f, fade + dt / 0.35f);
            s.pitch = 1f + 0.014f * drift;
            s.volume = Engine.Level(veh) * SoundBank.Gain(name) * fade;
        }

        /// <summary>It stops sounding: someone sat down at the wheel, or it was really shut off (then it is heard stopping).</summary>
        public void Stop()
        {
            AudioSource src;
            if (go != null && !veh.isRunning && veh.root != null && veh.root.gameObject.activeInHierarchy) Engine.PlayStop(veh, true, out src);
            Quiet();
        }

        void Quiet() { if (go != null) FadeOut.Add(go, 0.12f, s); go = null; s = null; }
    }
}
