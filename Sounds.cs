using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Sounds of the work on the engine (Inspect engine). The tool on each kind of fastener, stroke by stroke while the click is held; and
    /// a part coming off or going on: the author's recorded takes (snd_part_out.bin: int32 count, then per take int32 samples + int16
    /// samples, 24 kHz mono) plus what that part is made of and what it weighs. All but the takes come from the SoundBank.
    /// </summary>
    internal static class WorkSounds
    {
        const int SR = 24000;
        static AudioClip[] takes;
        static bool loaded;
        static int last = -1, next;
        static GameObject home;
        static readonly AudioSource[] mouths = new AudioSource[6];
        static readonly System.Random rnd = new System.Random();

        struct Stroke { public float at; public string sound; }
        static readonly List<Stroke> strokes = new List<Stroke>();
        static int done;
        static AudioSource lastStroke, hushed;

        /// <summary>The inspection starts: everything ready before the first bolt.</summary>
        public static void Prepare()
        {
            if (!Settings.Sound()) return;
            SoundBank.Want("ratchet", "boot", "small", "heavy", "cover", "belt");
            Load();
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("WorkingVehicles.snd_part_out.bin"))
                using (var r = new BinaryReader(s))
                {
                    int n = r.ReadInt32();
                    takes = new AudioClip[n];
                    for (int i = 0; i < n; i++)
                    {
                        int len = r.ReadInt32();
                        var d = new float[len];
                        for (int j = 0; j < len; j++) d[j] = r.ReadInt16() / 32768f;
                        AudioClip c = AudioClip.Create("WV_Part" + i, d.Length, 1, SR, false);
                        c.SetData(d, 0);
                        c.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        takes[i] = c;
                    }
                }
            }
            catch (Exception) { takes = null; }
        }

        // ---- playing

        static AudioSource Play(AudioClip c, float vol, float pitch)
        {
            try
            {
                if (c == null || !Settings.Sound()) return null;
                int i = next;
                next = (next + 1) % mouths.Length;
                AudioSource s = mouths[i];
                if (s == null)
                {
                    if (home == null) { home = new GameObject("WV_WorkSound"); UnityEngine.Object.DontDestroyOnLoad(home); }
                    mouths[i] = s = SoundBank.Source(home, 0f, 1f, 50f);
                }
                if (hushed == s) hushed = null;
                s.clip = c;
                s.volume = vol;
                s.pitch = pitch;
                s.Play();
                return s;
            }
            catch (Exception) { return null; }
        }

        /// <summary>One of the takes of that sound, never quite the same (a boot always is: there is one take, and it stays as it was).</summary>
        static AudioSource Hit(string family)
        {
            string n = SoundBank.Any(family);
            return n == null ? null : Play(SoundBank.Clip(n, true), SoundBank.Gain(n), family == "boot" ? 1f : 0.97f + 0.06f * (float)rnd.NextDouble());
        }

        // ---- parts

        /// <summary>A part comes off or goes on. 'stuff': "heavy" (castings), "cover" (sheet metal), "belt" (rubber, gasket) or "small".</summary>
        public static void Part(string stuff, bool on)
        {
            Load();
            if (takes != null && takes.Length > 0)
            {
                int i = rnd.Next(takes.Length);
                if (takes.Length > 1 && i == last) i = (i + 1) % takes.Length;
                last = i;
                Play(takes[i], on ? 0.85f : 0.95f, on ? 0.86f : 1f);
            }
            Hit(stuff + (on ? "on" : "off"));
        }

        // ---- fasteners

        /// <summary>
        /// The click goes down on a fastener that will take 'time' seconds: what will be heard, and when. With a tool, only the ratchet, swing
        /// after swing until it is done (the user: no bolt cracking loose, no creak of the last pull). A rubber boot or the clip of the
        /// distributor cap goes on and comes off by hand: the same click at the end both ways (the user's choice).
        /// </summary>
        public static void Hold(string kind, float time)
        {
            strokes.Clear();
            done = 0;
            if (kind == "clip") { strokes.Add(new Stroke { at = time * 0.99f, sound = "boot" }); return; }
            // the hand is not a clock: every swing starts a little before or after its moment
            int n = Math.Max(1, (int)Math.Round(time / 0.33f));
            for (int i = 0; i < n; i++) strokes.Add(new Stroke { at = i == 0 ? 0f : (i + 0.12f * ((float)rnd.NextDouble() - 0.5f)) * time / n, sound = "ratchet" });
        }

        /// <summary>While it is held (and once more when it is done).</summary>
        public static void HoldTick(float t)
        {
            while (done < strokes.Count && t >= strokes[done].at) lastStroke = Hit(strokes[done++].sound);
        }

        /// <summary>The click was let go before it was done: the stroke under way goes quiet.</summary>
        public static void HoldCancel()
        {
            strokes.Clear();
            done = 0;
            hushed = lastStroke;
            lastStroke = null;
        }

        /// <summary>Every frame of the inspection.</summary>
        public static void Tick(float dt)
        {
            if (hushed == null) return;
            try
            {
                float v = hushed.volume * (float)Math.Exp(-60f * dt);
                if (v > 0.002f && hushed.isPlaying) { hushed.volume = v; return; }
                hushed.Stop();
            }
            catch (Exception) { }
            hushed = null;
        }
    }
}