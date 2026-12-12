using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Sounds of the engine work (Inspect engine): taking a part off / putting it in place (recorded takes, cleaned up and
    /// embedded as snd_part_out.bin: int32 count, then per take int32 samples + int16 samples, 24 kHz mono), a ratchet
    /// while a bolt turns and a rubber pop for boots and clamps (both synthesized).
    /// </summary>
    internal static class WorkSounds
    {
        const int SR = 24000;
        static AudioClip[] parts;
        static AudioClip ratchet, pop;
        static AudioSource src, srcLow;
        static bool loaded;
        static int last = -1;
        static readonly System.Random rnd = new System.Random(7);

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
                    parts = new AudioClip[n];
                    for (int i = 0; i < n; i++)
                    {
                        int len = r.ReadInt32();
                        var d = new float[len];
                        for (int j = 0; j < len; j++) d[j] = r.ReadInt16() / 32768f;
                        parts[i] = Make("WV_Part" + i, d);
                    }
                }
            }
            catch (Exception) { parts = null; }

            // ratchet: three sharp ticks of a pawl, metallic ring
            int nr = SR / 12;
            var c = new float[nr];
            for (int k = 0; k < 3; k++)
            {
                int start = k * SR / 60;
                float f = 3200f + k * 260f;
                for (int i = start; i < nr; i++)
                {
                    float t = (i - start) / (float)SR;
                    float x = (float)rnd.NextDouble() * 2f - 1f;
                    c[i] += (x * 0.55f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 5100f * t) * 0.2f) * Mathf.Exp(-t * 420f) * (k == 0 ? 0.9f : 0.6f);
                }
            }
            ratchet = Make("WV_Ratchet", c);

            // rubber pop: short low thump with a little air
            int np = SR / 9;
            var p = new float[np];
            float lp = 0f, ph = 0f;
            for (int i = 0; i < np; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(420f, 140f, Mathf.Min(1f, t * 25f)) / SR;
                float x = (float)rnd.NextDouble() * 2f - 1f;
                lp += (x - lp) * 0.18f;
                p[i] = (Mathf.Sin(ph) * 0.8f + lp * 0.5f) * Mathf.Exp(-t * 55f) * Mathf.Min(1f, t * 2000f);
            }
            pop = Make("WV_Pop", p);
            bootOn = MakeBoot(false);
        }

        static AudioClip bootOn;

        /// <summary>
        /// A spark plug boot: the rubber creaks against the plug (stick-slip, a soft band of noise around 600-1000 Hz) and then
        /// lets go with a muffled thump; put back, a shorter creak and the click of the terminal seating.
        /// </summary>
        static AudioClip MakeBoot(bool off)
        {
            float creak = off ? 0.085f : 0.05f, tail = off ? 0.07f : 0.04f;
            int n = (int)((creak + tail) * SR);
            var d = new float[n];
            float lp1 = 0f, lp2 = 0f, hp = 0f, prev = 0f, lpT = 0f, ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float x = (float)rnd.NextDouble() * 2f - 1f;
                // band of noise (high-pass then low-pass), the band rising as the rubber stretches
                hp = 0.92f * (hp + x - prev); prev = x;
                float cut = Mathf.Lerp(0.10f, 0.16f, Mathf.Clamp01(t / creak));
                lp1 += (hp - lp1) * cut;
                lp2 += (lp1 - lp2) * cut;
                float s = 0f;
                if (t < creak)
                {
                    float stick = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (off ? 70f : 95f) * t), 5f);
                    float env = Mathf.Min(1f, t / 0.012f) * (0.55f + 0.45f * t / creak);
                    s = lp2 * stick * env * 2.2f;
                }
                float u = t - creak;
                if (u >= 0f)
                {
                    if (off)
                    {
                        // muffled release: low thump plus soft air
                        ph += 2f * Mathf.PI * Mathf.Lerp(190f, 110f, Mathf.Clamp01(u * 30f)) / SR;
                        lpT += (x - lpT) * 0.06f;
                        s += (Mathf.Sin(ph) * 0.55f + lpT * 0.9f) * Mathf.Exp(-u * 70f) * Mathf.Min(1f, u * 900f);
                    }
                    else
                    {
                        // the terminal clicks onto the plug
                        s += (x * 0.5f + Mathf.Sin(2f * Mathf.PI * 2600f * u) * 0.5f) * Mathf.Exp(-u * 380f) * 0.8f;
                        lpT += (x - lpT) * 0.08f;
                        s += lpT * Mathf.Exp(-u * 90f) * 0.5f;
                    }
                }
                d[i] = s;
            }
            // fade the ends and level it
            float peak = 0.0001f;
            foreach (float a in d) peak = Mathf.Max(peak, Mathf.Abs(a));
            for (int i = 0; i < n; i++)
            {
                float fade = Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / (0.004f * SR));
                d[i] = d[i] / peak * 0.7f * fade;
            }
            return Make(off ? "WV_BootOff" : "WV_BootOn", d);
        }

        static AudioClip Make(string name, float[] d)
        {
            AudioClip c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            c.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return c;
        }

        static AudioSource Source(bool low)
        {
            AudioSource s = low ? srcLow : src;
            if (s != null) return s;
            var go = new GameObject(low ? "WV_WorkSoundLow" : "WV_WorkSound");
            UnityEngine.Object.DontDestroyOnLoad(go);
            s = go.AddComponent<AudioSource>();
            s.spatialBlend = 0f;
            s.playOnAwake = false;
            s.pitch = low ? 0.86f : 1f;
            if (low) srcLow = s; else src = s;
            return s;
        }

        static void Play(AudioClip c, float vol, bool low)
        {
            try
            {
                if (c == null || !Settings.Sound()) return;
                Source(low).PlayOneShot(c, vol);
            }
            catch (Exception) { }
        }

        static AudioClip AnyPart()
        {
            Load();
            if (parts == null || parts.Length == 0) return pop;
            int i = rnd.Next(parts.Length);
            if (parts.Length > 1 && i == last) i = (i + 1) % parts.Length;
            last = i;
            return parts[i];
        }

        public static void Remove() { Play(AnyPart(), 0.95f, false); }
        public static void Install() { Play(AnyPart(), 0.85f, true); }
        public static void Ratchet() { Load(); Play(ratchet, 0.32f, false); }
        public static void Pop() { Load(); Play(pop, 0.6f, false); }
        /// <summary>Spark plug boot pulled off ('off') or pushed back on.</summary>
        public static void Boot(bool off) { Load(); if (off) Play(pop, 0.6f, false); else Play(bootOn, 0.45f, false); }
    }
}
