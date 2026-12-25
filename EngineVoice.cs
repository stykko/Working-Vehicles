using System;
using System.Collections.Generic;

namespace WorkingVehicles
{
    /// <summary>
    /// Which engine loops sound, how loud and at what pitch, for a given engine speed and load. There are two families of loops, each made at
    /// several speeds: pulling (throttle open) and coasting (throttle closed). At any moment at most four sound: the two nearest speeds of
    /// each family, blended. Plain C# (no Unity): the lab uses this same file to render what will be heard.
    /// </summary>
    internal sealed class EngineVoice
    {
        public sealed class Loop
        {
            public string name;
            public float rpm, gain;
            public int cycles, samples, rate;
            public bool pull;
        }

        public readonly Loop[] loops;
        public readonly float[] volume, pitch;       // per loop, set by Step
        public readonly bool[] near;                 // per loop, set by Step: it sounds or may in a moment (worth having it turning already, silent)
        public readonly float idle;                  // revolutions at idle
        public readonly float red;                   // revolutions at the rev limit (each vehicle has its own)
        public readonly bool governed;               // a diesel: at the limit its governor eases off the fuel, no spark is cut
        public float rpm, load;                      // what is sounding now
        readonly int[] pulls, coasts;                // indices sorted by speed
        readonly Random rnd = new Random(20817);
        float drift, driftTo, driftT, cutT, limitT, last01;

        const float IdleAt = 0.16f;                  // the gearbox's idle (0..1 of the rev limit)

        public EngineVoice(List<Loop> all, float idleRpm, float redRpm, bool governor)
        {
            loops = all.ToArray();
            idle = idleRpm; red = redRpm; rpm = idleRpm; governed = governor; last01 = IdleAt;
            volume = new float[loops.Length]; pitch = new float[loops.Length]; near = new bool[loops.Length];
            for (int i = 0; i < pitch.Length; i++) pitch[i] = 1f;
            pulls = Sorted(true); coasts = Sorted(false);
        }

        int[] Sorted(bool pull)
        {
            var l = new List<int>();
            for (int i = 0; i < loops.Length; i++) if (loops[i].pull == pull) l.Add(i);
            l.Sort((a, b) => loops[a].rpm.CompareTo(loops[b].rpm));
            return l.ToArray();
        }

        // ---- the start clip: the starter turns the engine, it catches, revs up by itself and settles; then the loops take over
        const float StartRuns = 1.35f;               // seconds into the clip: from here on it can be driven
        const float SettleFrom = 2.0f, SettleTo = 2.6f;
        /// <summary>The snowmobile starts by pulling a cord, twice: everything happens this much later in its clip.</summary>
        static float Later(string kind) { return kind == "sled" ? CordLater : 0f; }
        public const float CordLater = 0.80f;
        /// <summary>Seconds into the clip from which that engine runs by itself.</summary>
        public static float RunsAt(string kind) { return StartRuns + Later(kind); }

        // the engine speed heard in the clip from 1.3 s on, every 0.1 s (measured by the lab): the loops join in at that speed
        static readonly float[] gasStart = { 1685f, 1590f, 1490f, 1385f, 1270f, 1180f, 1080f, 1010f, 968f, 930f, 915f, 915f, 905f, 885f, 865f, 850f };
        static readonly float[] eightStart = { 1435f, 1260f, 1087f, 925f, 780f, 685f, 645f, 632f, 632f, 632f, 632f, 635f, 630f, 620f, 608f, 600f };
        static readonly float[] sledStart = { 3340f, 3250f, 3000f, 2760f, 2560f, 2380f, 2220f, 2095f, 2000f, 1930f, 1865f, 1812f, 1768f, 1730f, 1690f, 1660f };
        static readonly float[] sixStart = { 1277f, 1196f, 1090f, 967f, 849f, 739f, 671f, 636f, 624f, 625f, 625f, 634f, 640f, 640f, 620f, 600f };
        static readonly float[] efiStart = { 1633f, 1398f, 1163f, 924f, 758f, 698f, 676f, 678f, 682f, 690f, 694f, 699f, 712f, 716f, 708f, 700f };
        static readonly float[] dieselStart = { 722f, 718f, 712f, 705f, 697f, 688f, 680f, 672f, 668f, 665f, 662f, 660f, 658f, 655f, 652f, 650f };

        /// <param name="kind">the family of its loops: "gas", "v8", "efi", "six", "diesel" or "sled"</param>
        public static float StartRpm(string kind, float t)
        {
            float[] c = kind == "diesel" ? dieselStart : kind == "v8" ? eightStart : kind == "sled" ? sledStart : kind == "six" ? sixStart : kind == "efi" ? efiStart : gasStart;
            float x = Math.Max(0f, Math.Min(c.Length - 1.001f, (t - Later(kind) - 1.3f) * 10f));
            int i = (int)x;
            return c[i] + (c[i + 1] - c[i]) * (x - i);
        }
        /// <summary>How much of the loops is heard instead of the start clip (0..1): by itself once it has settled, right away if the driver accelerates.</summary>
        public static float HandOver(string kind, float now, float t, bool accelerates, float dt)
        {
            t -= Later(kind);
            if (t < StartRuns) return now;
            float auto = (t - SettleFrom) / (SettleTo - SettleFrom);
            if (accelerates || (now > 0f && auto < now)) now += dt / 0.18f;
            return Math.Max(0f, Math.Min(1f, Math.Max(now, auto)));
        }

        /// <summary>Starts from this speed, without gliding to it.</summary>
        public void Jump(float toRpm, float toLoad) { rpm = toRpm; load = toLoad; }

        /// <summary>An engine speed as the gearbox counts it (0..1 of the rev limit).</summary>
        public float At01(float r) { return IdleAt + (r - idle) / (red - idle) * (1f - IdleAt); }

        /// <summary>One frame of driving: what the gearbox does, as it should be heard. 'least' = not below this speed (rpm; the start clip is still settling).</summary>
        public void Drive(Gearbox box, float least, float dt)
        {
            float r = box.rpm, t = box.throttle;
            bool limit = box.limiter;
            // flat out in the last gear: it just stays up there (the spark cut would go on and on)
            if (limit && box.gear >= box.Gears) { r = 1f; limit = false; }
            // changing gear the foot is off; going down, it gives a touch of gas to bring the engine up to the new gear
            if (box.Shifting) t = t > 0f && r > last01 + 0.002f ? 0.55f : 0f;
            last01 = r;
            if (least > 0f) r = Math.Max(r, At01(least));
            Step(r, t, limit, dt);
        }

        /// <param name="rpm01">the gearbox's revolutions, 0..1 of the rev limit</param>
        /// <param name="throttle">0..1</param>
        /// <param name="limiter">at the rev limit: the spark is cut on and off</param>
        public void Step(float rpm01, float throttle, bool limiter, float dt)
        {
            // it never turns perfectly even: it hunts a little, most at idle
            driftT -= dt;
            if (driftT <= 0f) { driftT = 0.35f + 0.8f * (float)rnd.NextDouble(); driftTo = 2f * (float)rnd.NextDouble() - 1f; }
            drift += (driftTo - drift) * (1f - (float)Math.Exp(-2.2f * dt));

            float x = Math.Max(0f, Math.Min(1.08f, (rpm01 - IdleAt) / (1f - IdleAt)));
            float goal = idle + x * (red - idle), was = rpm;
            rpm += (goal - rpm) * (1f - (float)Math.Exp(-13f * dt));

            float want = Math.Max(0f, Math.Min(1f, throttle)), rate = want > load ? 14f : 8f;
            // the gearbox touches the limit on and off, frame by frame: here it holds, so it sounds the same at any frame rate
            limitT = throttle <= 0.01f ? 0f : limiter ? 0.12f : limitT - dt;
            if (limitT <= 0f) cutT = 0f;
            else if (governed) { want *= 0.45f; rate = 6f; }
            else
            {
                cutT += dt;
                if (cutT % 0.09f < 0.042f) want = 0f;
                rate = 45f;
            }
            load += (want - load) * (1f - (float)Math.Exp(-rate * dt));
            if (load < 0.004f) load = 0f; else if (load > 0.996f) load = 1f;

            float now = rpm * (1f + drift * (0.004f + 0.011f * Math.Max(0f, 1f - x * 8f)));
            float ahead = now + (rpm - was) / Math.Max(dt, 0.001f) * 0.12f;      // where it will be in a moment
            for (int i = 0; i < volume.Length; i++) { volume[i] = 0f; near[i] = false; pitch[i] = now / loops[i].rpm; }
            Near(pulls, Math.Min(now, ahead), Math.Max(now, ahead)); Near(coasts, Math.Min(now, ahead), Math.Max(now, ahead));
            Blend(pulls, now, Power(load));
            Blend(coasts, now, Power(1f - load));
        }

        /// <summary>The loops on both sides of every speed between those two, and one more above (pulling away, the revs jump).</summary>
        void Near(int[] set, float lo, float hi)
        {
            for (int k = 0; k < set.Length; k++)
                near[set[k]] = (k + 1 >= set.Length || loops[set[k + 1]].rpm > lo) && (k < 2 || loops[set[k - 2]].rpm < hi);
        }

        /// <summary>Between equal amplitude and equal power: the loops share their firing beat (it adds up in step) but not their texture.</summary>
        static float Power(float w) { return w <= 0f ? 0f : (float)Math.Pow(w, 0.62); }

        void Blend(int[] set, float now, float weight)
        {
            if (set.Length == 0) return;
            int hi = 0;
            while (hi < set.Length && loops[set[hi]].rpm < now) hi++;
            int a = set[Math.Max(0, hi - 1)], b = set[Math.Min(set.Length - 1, hi)];
            float wb = 0f;
            if (a != b)
            {
                float x = (float)(Math.Log(now / loops[a].rpm) / Math.Log(loops[b].rpm / loops[a].rpm));
                x = Math.Max(0f, Math.Min(1f, (x - 0.2f) / 0.6f));       // each loop sounds by itself near its own speed
                wb = x * x * (3f - 2f * x);
            }
            Add(a, weight * Power(1f - wb));
            if (a != b) Add(b, weight * Power(wb));
        }

        void Add(int i, float w) { if (w > 0.004f) volume[i] += w * loops[i].gain; }
    }
}
