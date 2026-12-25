using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The mod's own sounds as audio clips of the game (sounds.bin, made by tools\SoundLab; see SoundCodec). When something is about to
    /// need them they are unpacked away from the game thread and handed over one per frame, so nothing stutters.
    /// </summary>
    internal static class SoundBank
    {
        sealed class Entry
        {
            public PackedSound p;
            public volatile float[] pcm;      // unpacked, waiting to become a clip
            public volatile bool made, bad;
            public bool wanted;
            public AudioClip clip;
        }

        static readonly List<Entry> order = new List<Entry>();
        static readonly Dictionary<string, Entry> all = new Dictionary<string, Entry>();
        static readonly Dictionary<string, List<string>> takes = new Dictionary<string, List<string>>();     // "ratchet" -> ratchet0, ratchet1...
        static readonly Dictionary<string, int> lastTake = new Dictionary<string, int>();
        static readonly List<Entry> waiting = new List<Entry>();
        static readonly System.Random rnd = new System.Random();
        static bool read;

        /// <summary>How long a sound stays silent before it is stopped: a few of the mixer's blocks (21 ms each).</summary>
        public const float Settle = 0.07f;

        const int Piece = 8192;
        static Il2CppStructArray<float> piece;        // the samples go through this one, instead of leaving the game an array to clean up per sound

        static void Read()
        {
            if (read) return;
            read = true;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("WorkingVehicles.sounds.bin"))
                    foreach (PackedSound p in SoundCodec.ReadBank(s))
                    {
                        var e = new Entry { p = p };
                        order.Add(e);
                        all[p.name] = e;
                        if (p.loop || !char.IsDigit(p.name[p.name.Length - 1])) continue;
                        string family = p.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                        List<string> l;
                        if (!takes.TryGetValue(family, out l)) takes[family] = l = new List<string>();
                        l.Add(p.name);
                    }
            }
            catch (Exception e) { MelonLogger.Error("[Sound] could not read the sounds: " + e.Message); }
        }

        /// <summary>Everything there is, still packed (names, speeds, volumes).</summary>
        public static IEnumerable<PackedSound> All() { Read(); foreach (Entry e in order) yield return e.p; }

        /// <summary>These will be needed soon, in this order (names, or how the names begin).</summary>
        public static void Want(params string[] names)
        {
            Read();
            List<Entry> todo = null;
            foreach (string n in names)
                foreach (Entry e in order)
                {
                    if (e.wanted || !e.p.name.StartsWith(n, StringComparison.Ordinal)) continue;
                    e.wanted = true;
                    waiting.Add(e);
                    if (todo == null) todo = new List<Entry>();
                    todo.Add(e);
                }
            if (todo == null) return;
            Task.Run(() =>
            {
                foreach (Entry e in todo)
                    try
                    {
                        if (e.made || e.pcm != null) continue;
                        float[] d = SoundCodec.Unpack(e.p);
                        if (!e.made) e.pcm = d;                  // it was needed in the meantime, and unpacked there
                    }
                    catch (Exception) { e.bad = true; }
            });
        }

        /// <summary>Every frame: one more clip, if there is one waiting.</summary>
        public static void Tick()
        {
            for (int i = 0; i < waiting.Count; i++)
            {
                Entry e = waiting[i];
                if (!e.made && !e.bad)
                {
                    if (e.pcm == null) continue;          // still being unpacked
                    Make(e);
                }
                e.pcm = null;
                waiting.RemoveAt(i);
                return;
            }
        }

        /// <summary>The clip, or null while it is not ready. 'now' = the short ones: unpacked right here if they have to be.</summary>
        public static AudioClip Clip(string name, bool now = false)
        {
            Read();
            Entry e;
            if (name == null || !all.TryGetValue(name, out e) || e.bad) return null;
            if (e.made)
            {
                if (e.clip != null) return e.clip;
                e.made = false; e.wanted = false; e.pcm = null;       // the game threw it away: once more
            }
            if (e.pcm == null)
            {
                if (!now) { Want(name); return null; }
                try { e.pcm = SoundCodec.Unpack(e.p); } catch (Exception) { e.bad = true; return null; }
            }
            Make(e);
            return e.bad ? null : e.clip;
        }

        /// <summary>How loud it is meant to be played.</summary>
        public static float Gain(string name) { Read(); Entry e; return name != null && all.TryGetValue(name, out e) ? e.p.gain : 0f; }

        /// <summary>One of the takes of a sound ("ratchet" gives ratchet0, ratchet1...), never the same one twice in a row.</summary>
        public static string Any(string family)
        {
            Read();
            List<string> l;
            if (!takes.TryGetValue(family, out l)) return null;
            int last;
            if (!lastTake.TryGetValue(family, out last)) last = -1;
            int i = rnd.Next(l.Count);
            if (l.Count > 1 && i == last) i = (i + 1) % l.Count;
            lastTake[family] = i;
            return l[i];
        }

        static void Make(Entry e)
        {
            float[] d = e.pcm;
            e.made = true;
            e.pcm = null;
            try
            {
                AudioClip c = AudioClip.Create("WV_" + e.p.name, d.Length, 1, e.p.rate, false);
                if (piece == null) piece = new Il2CppStructArray<float>((long)Piece);
                if (d.Length < Piece)
                {
                    var small = new Il2CppStructArray<float>((long)d.Length);
                    d.AsSpan().CopyTo(small.AsSpan());
                    c.SetData(small, 0);
                }
                else
                    for (int at = 0; at < d.Length; at += Piece)
                    {
                        int from = Math.Min(at, d.Length - Piece);      // the last piece ends where the sound does
                        d.AsSpan(from, Piece).CopyTo(piece.AsSpan());
                        c.SetData(piece, from);
                    }
                c.hideFlags = HideFlags.DontUnloadUnusedAsset;
                e.clip = c;
            }
            catch (Exception x)
            {
                e.bad = true;
                MelonLogger.Warning("[Sound] " + e.p.name + ": " + x.Message);
            }
        }

        /// <summary>A source of sound on that object, set up the way the mod's sounds are ('blend' 0 = in your ears, 1 = out there).</summary>
        public static AudioSource Source(GameObject go, float blend, float min, float max)
        {
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = blend;
            s.dopplerLevel = 0f;
            s.minDistance = min;
            s.maxDistance = max;
            s.rolloffMode = AudioRolloffMode.Linear;
            return s;
        }
    }

    /// <summary>
    /// Sounds on their way out: nothing is cut off dead. The object goes quiet and, once the mixer has surely got to the silence, it is
    /// destroyed (done right away, the last bit heard would end in a click).
    /// </summary>
    internal static class FadeOut
    {
        sealed class One { public GameObject go; public AudioSource[] s; public float[] from; public float t, time, quiet; }
        static readonly List<One> list = new List<One>();

        public static void Add(GameObject go, float time, params AudioSource[] sources)
        {
            if (go == null) return;
            try
            {
                var o = new One { go = go, s = sources, from = new float[sources.Length], time = time };
                for (int i = 0; i < sources.Length; i++) o.from[i] = sources[i] != null && sources[i].isPlaying ? sources[i].volume : 0f;
                list.Add(o);
            }
            catch (Exception) { UnityEngine.Object.Destroy(go); }
        }

        public static void Tick(float dt)
        {
            for (int k = list.Count - 1; k >= 0; k--)
            {
                One o = list[k];
                if (o.t >= o.time) o.quiet += dt;                          // it was already silent since the last frame
                o.t += dt;
                bool over = o.quiet >= SoundBank.Settle;
                try
                {
                    if (o.go == null) over = true;                      // gone with its vehicle (another scene)
                    else if (over) UnityEngine.Object.Destroy(o.go);
                    else
                        for (int i = 0; i < o.s.Length; i++)
                            if (o.from[i] > 0f && o.s[i] != null) o.s[i].volume = o.from[i] * Math.Max(0f, 1f - o.t / o.time);
                }
                catch (Exception) { over = true; }
                if (over) list.RemoveAt(k);
            }
        }
    }
}
