using System;
using System.Collections.Generic;
using SoundLab;

// The few things of Unity, MelonLoader and the mod that the mod's sound code needs. With them the very same files that go into the mod
// (SoundBank, EngineSound, EngineVoice, Sounds, Gearbox) run here, against an imitation of the game's mixer.

namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    class Il2CppStructArray<T>
    {
        readonly T[] d;
        public Il2CppStructArray(long n) { d = new T[n]; }
        Il2CppStructArray(T[] a) { d = a; }
        public Span<T> AsSpan() { return d; }
        public static implicit operator Il2CppStructArray<T>(T[] a) { return new Il2CppStructArray<T>(a); }
    }
}

namespace MelonLoader
{
    static class MelonLogger
    {
        public static void Msg(string s) { GameMixer.Log.Add(s); }
        public static void Warning(string s) { GameMixer.Log.Add("WARNING " + s); }
        public static void Error(string s) { GameMixer.Log.Add("ERROR " + s); }
    }
}

namespace UnityEngine
{
    static class Mathf
    { public static float Sqrt(float a) { return (float)Math.Sqrt(a); }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Abs(float a) { return Math.Abs(a); }
        public static float Sign(float a) { return a >= 0f ? 1f : -1f; }
        public static float Sin(float a) { return (float)Math.Sin(a); }
        public static float Exp(float a) { return (float)Math.Exp(a); }
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float InverseLerp(float a, float b, float v) { return a == b ? 0f : Clamp01((v - a) / (b - a)); }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return a + (b - a) * t; }
        public static float MoveTowards(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; }
    }

    struct Vector3 { public float x, y, z; public static Vector3 zero { get { return new Vector3(); } } }
    enum HideFlags { None = 0, DontUnloadUnusedAsset = 32 }
    enum AudioRolloffMode { Logarithmic, Linear }

    /// <summary>As in Unity, a destroyed object counts as null.</summary>
    class Object
    {
        internal bool gone;
        public HideFlags hideFlags;
        static bool None(Object o) { return o is null || o.gone; }
        public static bool operator ==(Object a, Object b) { return None(a) || None(b) ? None(a) == None(b) : ReferenceEquals(a, b); }
        public static bool operator !=(Object a, Object b) { return !(a == b); }
        public override bool Equals(object o) { return this == (o as Object); }
        public override int GetHashCode() { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this); }
        public static void Destroy(Object o) { GameMixer.Destroy(o, 0f); }
        public static void Destroy(Object o, float t) { GameMixer.Destroy(o, t); }
        public static void DontDestroyOnLoad(Object o) { }
    }

    class Transform : Object
    {
        public Transform parent;
        public GameObject gameObject;
        public Vector3 localPosition, position;
        public void SetParent(Transform p, bool stay) { parent = p; }
        public Vector3 InverseTransformPoint(Vector3 v) { return v; }
    }

    class GameObject : Object
    {
        public readonly Transform transform = new Transform();
        public readonly string name;
        public bool activeInHierarchy = true;
        internal readonly List<AudioSource> sources = new List<AudioSource>();
        public GameObject(string n) { name = n; transform.gameObject = this; }
        public T AddComponent<T>() where T : AudioSource, new() { var s = new T(); sources.Add(s); GameMixer.All.Add(s); return s; }
    }

    class AudioClip : Object
    {
        internal float[] d;
        public string name;
        public int samples, frequency;
        public float length { get { return samples / (float)frequency; } }
        public static AudioClip Create(string n, int count, int channels, int rate, bool stream) { return new AudioClip { name = n, d = new float[count], samples = count, frequency = rate }; }
        public bool SetData(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> a, int at) { a.AsSpan().CopyTo(d.AsSpan(at)); return true; }
    }

    /// <summary>A source as the game's sound engine treats it: what the game thread sets counts from the next block on.</summary>
    class AudioSource : Object
    {
        public AudioClip clip;
        public bool loop, playOnAwake;
        public float spatialBlend, dopplerLevel, minDistance, maxDistance;
        public AudioRolloffMode rolloffMode;
        public int priority;
        internal bool playing, fresh;
        internal double pos;
        internal float vol = 1f, rate = 1f, was;
        internal int start, wait;
        internal float tail;                  // the loudest of the last samples mixed
        public float volume { get { return vol; } set { GameMixer.Call(); vol = Math.Max(0f, Math.Min(1f, value)); } }
        public float pitch { get { return rate; } set { GameMixer.Call(); rate = value; } }
        public bool isPlaying { get { GameMixer.Call(); return playing; } }
        public int timeSamples { get { GameMixer.Call(); return playing ? (int)pos : start; } set { GameMixer.Call(); if (playing) pos = value; else start = value; } }
        public float time { get { return timeSamples / (float)clip.frequency; } }
        public void Play() { GameMixer.Call(); if (clip == null) return; GameMixer.Cut(this, "played again"); pos = GameMixer.Unruly ? 0 : start; start = 0; playing = true; fresh = true; wait = GameMixer.Unruly ? 1 : 0; }
        public void Stop() { GameMixer.Call(); GameMixer.Cut(this, "stopped"); playing = false; start = 0; }
        public void PlayOneShot(AudioClip c, float v) { GameMixer.Call(); if (c != null) GameMixer.OneShots.Add(new AudioSource { clip = c, vol = v * vol, rate = rate, playing = true, fresh = true }); }
    }
}

namespace WorkingVehicles
{
    static class Settings
    {
        public static bool Auto = false;
        public static float Volume = 1f;
        public static bool AutomaticGearbox() { return Auto; }
        public static bool Sound() { return true; }
        public static bool Debug() { return true; }
        public static float VolumeEngine() { return Volume; }
        public struct Values { public float volume; }
        public static Values Tune(VehKind k) { return new Values { volume = 1f }; }
    }
    enum VehKind { Pickup, Sedan, Bus, Eldorado, Snowmobile, OldPickup }
    static class Parts { public const int Four = 0, Diesel = 1, Eight = 2, Stroke = 3, Six = 4, Modern = 5; }
    static class L { public static string T(string es, string en) { return en; } }
    static class Bus { public static readonly UnityEngine.Vector3 EngineLocal = new UnityEngine.Vector3(); }
    class Hood { public UnityEngine.Vector3 PointEngine() { return UnityEngine.Vector3.zero; } }
    class Veh
    {
        public UnityEngine.Transform root; public bool isBus, isCar, isRunning; public Hood hood; public int Engine; public VehKind Kind;
        public bool Sled { get { return Engine == Parts.Stroke; } }
    }
}

namespace SoundLab
{
    /// <summary>
    /// The game's mixer, imitated: blocks of 1024 samples at 48 kHz on its own clock (that is how the game is set up), linear interpolation,
    /// volume changes eased over 64 samples. The game thread's calls take a little time each, so now and then a block is mixed between two of
    /// them, as in the real thing.
    /// </summary>
    static class GameMixer
    {
        public const int SR = 48000, Block = 1024, Ease = 64;
        public static readonly List<UnityEngine.AudioSource> All = new List<UnityEngine.AudioSource>(), OneShots = new List<UnityEngine.AudioSource>();
        public static readonly List<string> Log = new List<string>();
        public static readonly List<float[]> Out = new List<float[]>();
        public static Action AfterBlock;
        public static double Clock, CallCost = 3e-6;
        /// <summary>The worst it could be: the position asked for before playing is ignored, and what is played starts a block late.</summary>
        public static bool Unruly;
        static long blocks;
        static readonly List<KeyValuePair<double, UnityEngine.Object>> doomed = new List<KeyValuePair<double, UnityEngine.Object>>();

        public static void Reset() { All.Clear(); OneShots.Clear(); Log.Clear(); Out.Clear(); doomed.Clear(); Clock = 0; blocks = 0; AfterBlock = null; Cuts.Clear(); }

        /// <summary>The sounds that ended while they could still be heard (that is a click).</summary>
        public static readonly List<string> Cuts = new List<string>();
        public static void Cut(UnityEngine.AudioSource s, string how)
        {
            if (s.playing && s.tail > 0.0006f) Cuts.Add(Clock.ToString("0.00") + " s " + s.clip.name + " " + how + " at " + Dsp.Db(s.tail).ToString("0") + " dB");
            s.tail = 0f;
        }
        public static void Call() { Clock += CallCost; Run(); }
        public static void To(double t) { if (t > Clock) Clock = t; Run(); }
        static void Run() { while ((blocks + 1) * Block / (double)SR <= Clock) { Mix(); blocks++; if (AfterBlock != null) AfterBlock(); } }

        public static void Destroy(UnityEngine.Object o, float t) { if (!(o is null)) doomed.Add(new KeyValuePair<double, UnityEngine.Object>(Clock + t, o)); }
        /// <summary>At the end of the frame, as Unity does.</summary>
        public static void EndFrame()
        {
            for (int i = doomed.Count - 1; i >= 0; i--)
            {
                if (doomed[i].Key > Clock) continue;
                var g = doomed[i].Value as UnityEngine.GameObject; doomed[i].Value.gone = true; doomed.RemoveAt(i);
                if (!(g is null)) { g.transform.gone = true; foreach (UnityEngine.AudioSource s in g.sources) { Cut(s, "destroyed"); s.gone = true; s.playing = false; All.Remove(s); } }
            }
        }

        static void Mix()
        {
            var o = new float[Block];
            foreach (UnityEngine.AudioSource s in All) if (s.playing) { if (s.wait > 0) s.wait--; else Add(o, s); }
            foreach (UnityEngine.AudioSource s in OneShots) Add(o, s);
            OneShots.RemoveAll(s => !s.playing);
            Out.Add(o);
        }

        static void Add(float[] o, UnityEngine.AudioSource s)
        {
            float[] d = s.clip.d;
            int n = d.Length;
            double step = s.rate * s.clip.frequency / SR, p = s.pos;
            float v0 = s.fresh ? s.vol : s.was, v1 = s.vol;
            s.fresh = false; s.was = v1; s.tail = 0f;
            for (int i = 0; i < o.Length; i++, p += step)
            {
                if (p >= n) { if (!s.loop) { s.playing = false; return; } p -= n; }
                int k = (int)p; double f = p - k;
                float b = k + 1 < n ? d[k + 1] : s.loop ? d[0] : 0f, v = i < Ease ? v0 + (v1 - v0) * i / Ease : v1;
                float y = (float)(d[k] * (1 - f) + b * f) * v;
                o[i] += y;
                if (i >= o.Length - 200) s.tail = Math.Max(s.tail, Math.Abs(y));
            }
            if (p >= n) { if (s.loop) p -= n; else { s.playing = false; return; } }
            s.pos = p;
        }

        public static float[] Sound() { var r = new float[Out.Count * Block]; for (int i = 0; i < Out.Count; i++) Out[i].CopyTo(r, i * Block); return r; }
    }
}
