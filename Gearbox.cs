using System;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The gearbox: forward gears, neutral and reverse. Each gear has its own top speed (where the engine reaches its rev limit) and
    /// its own pull: the low gears pull hard (they climb what the high ones can't), the high ones go fast. Manual (arrow up / down)
    /// or automatic (Options). The engine's revolutions (0..1 of the rev limit) drive the sound, the rev counter and the HUD.
    /// Car: fast (5 gears, long); truck: 5 gears, a bit shorter; prison bus: 6 short gears, slow and strong in the low ones; the mod's own cars:
    /// the fastest, three very long gears and a big V8 that pulls from low down and never turns fast; the snowmobile: no gears at all, a belt
    /// between two pulleys that open and close, so the engine is always up where it pulls; the old pickups and the estate: four gears, a slow and willing six; the cars
    /// of around 1990: an injected V8 that revs higher, with four gears.
    /// </summary>
    internal class Gearbox
    {
        /// <summary>What takes the engine to the wheels of each kind of vehicle.</summary>
        public enum Kind { Truck, Car, Bus, Eight, Belt, Six, Modern }

        public const int Reverse = -1, Neutral = 0;
        public const float Idle = 0.16f;

        // per kind of vehicle: share of the top speed reached in each gear at the rev limit, and how hard each gear pulls
        static readonly float[] carTop = { 0.24f, 0.42f, 0.62f, 0.82f, 1.00f };
        static readonly float[] carPull = { 1.75f, 1.35f, 1.05f, 0.82f, 0.66f };
        static readonly float[] truckTop = { 0.20f, 0.37f, 0.57f, 0.78f, 1.00f };
        static readonly float[] truckPull = { 1.90f, 1.45f, 1.08f, 0.82f, 0.64f };
        static readonly float[] eightTop = { 0.40f, 0.70f, 1.00f };
        static readonly float[] eightPull = { 2.05f, 1.32f, 0.88f };
        static readonly float[] sixTop = { 0.23f, 0.44f, 0.71f, 1.00f };
        static readonly float[] sixPull = { 2.10f, 1.52f, 1.06f, 0.78f };
        static readonly float[] modernTop = { 0.29f, 0.52f, 0.76f, 1.00f };
        static readonly float[] modernPull = { 2.00f, 1.44f, 1.06f, 0.82f };
        static readonly float[] busTop = { 0.14f, 0.26f, 0.40f, 0.56f, 0.76f, 1.00f };
        static readonly float[] busPull = { 2.30f, 1.80f, 1.40f, 1.08f, 0.84f, 0.66f };
        // the belt: one "gear"; it pulls hardest from standing still and less and less as it goes faster (BeltPull)
        static readonly float[] beltTop = { 1.00f };
        static readonly float[] beltPull = { 1.00f };
        const float BeltGrips = 0.10f;    // below this share of the top speed the pulleys let go of the belt: the engine idles

        public int gear = Neutral;
        public float rpm;                 // 0..1 of the rev limit (Idle at rest)
        public float throttle;            // 0..1 what the engine was given this frame
        public bool limiter;              // at the rev limit right now
        public bool auto;
        float shiftT, holdT, netA, limT;
        object bound;
        float[] top = truckTop, pull = truckPull;
        float shiftTime = 0.35f, slipRpm = 0.32f;
        public float redlineRpm = 5200f;  // for the rev counter on the dashboard
        float idleRpm;                    // what it shows idling (0 = the usual scale)

        /// <summary>The snowmobile's belt drive, and whether there is no belt on it: the engine turns alone.</summary>
        bool belt;
        public bool slack;
        /// <summary>How much of its pull the engine has left (parts missing that it can run without).</summary>
        public float force = 1f;

        public int Gears { get { return top.Length; } }
        public bool Shifting { get { return shiftT > 0f; } }

        /// <summary>Takes the vehicle the player sat in: its gear ratios; a new vehicle starts in neutral (manual) or first (automatic).</summary>
        public void Bind(object veh, Kind kind)
        {
            auto = Settings.AutomaticGearbox();
            if (ReferenceEquals(veh, bound)) return;
            bound = veh;
            idleRpm = 0f; belt = false; slack = false; force = 1f;
            switch (kind)
            {
                case Kind.Bus: top = busTop; pull = busPull; shiftTime = 0.5f; slipRpm = 0.38f; redlineRpm = 4000f; break;
                case Kind.Eight: top = eightTop; pull = eightPull; shiftTime = 0.40f; slipRpm = 0.34f; redlineRpm = 4600f; idleRpm = 600f; break;
                case Kind.Belt: top = beltTop; pull = beltPull; shiftTime = 0f; slipRpm = 0.60f; redlineRpm = 8000f; idleRpm = 1500f; belt = true; break;
                case Kind.Six: top = sixTop; pull = sixPull; shiftTime = 0.42f; slipRpm = 0.33f; redlineRpm = 4000f; idleRpm = 600f; break;
                case Kind.Modern: top = modernTop; pull = modernPull; shiftTime = 0.34f; slipRpm = 0.32f; redlineRpm = 5500f; idleRpm = 700f; break;
                case Kind.Car: top = carTop; pull = carPull; shiftTime = 0.28f; slipRpm = 0.30f; redlineRpm = 6000f; break;
                default: top = truckTop; pull = truckPull; shiftTime = 0.35f; slipRpm = 0.32f; redlineRpm = 5000f; break;
            }
            gear = auto ? 1 : Neutral;
            rpm = Idle; shiftT = 0f; holdT = 0f; netA = 0f;
        }

        public void Unbind() { bound = null; }

        /// <summary>Speed (m/s) the gear reaches at the rev limit. 'vGear' = the vehicle's top speed in the last gear; 'vBack' = in reverse.</summary>
        public float TopOf(int g, float vGear, float vBack)
        {
            if (g == Reverse) return Mathf.Max(0.5f, vBack);
            if (g < 1) return 1f;
            return Mathf.Max(0.5f, top[Mathf.Min(g, top.Length) - 1] * vGear);
        }

        float PullOf(int g) { return g == Reverse ? 1.6f : g < 1 ? 0f : pull[Mathf.Min(g, pull.Length) - 1]; }
        /// <summary>The belt climbs from one pulley to the other as it goes faster: what a gearbox does in steps.</summary>
        static float BeltPull(float wheel) { float x = wheel < 0f ? 0f : wheel > 1f ? 1f : wheel; return 1.90f - 1.30f * x; }

        /// <summary>How hard the engine pulls at 'r' revolutions: weak just above idle, full in the middle, fading close to the limit.</summary>
        static float Torque(float r)
        {
            float t = Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.45f, r)));
            if (r > 0.92f) t *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.92f, 1f, r));
            return t;
        }

        /// <summary>Manual: one gear up (arrow up). R -> N -> 1 -> ... </summary>
        public string ShiftUp(float vel)
        {
            if (gear >= top.Length) return null;
            Change(gear + 1, vel);
            return null;
        }

        /// <summary>Manual: one gear down (arrow down). ... -> 1 -> N -> R; reverse only when (almost) stopped.</summary>
        public string ShiftDown(float vel)
        {
            if (gear <= Reverse) return null;
            if (gear - 1 == Reverse && vel > 1f) return L.T("Pará el vehículo para poner reversa", "Stop the vehicle to put it in reverse");
            Change(gear - 1, vel);
            return null;
        }

        void Change(int g, float vel)
        {
            if (g == gear) return;
            bool clutch = g != Neutral && (gear != Neutral || Mathf.Abs(vel) > 0.5f);
            gear = g;
            shiftT = belt ? 0f : clutch ? shiftTime : (g == Neutral ? 0f : 0.12f);
            holdT = 0f;
        }

        /// <summary>
        /// One frame of driving. Returns the new speed (m/s, + forward). 'w'/'s' = accelerator/brake keys; 'a' = the vehicle's
        /// acceleration (m/s²), 'brake' and 'drag' its braking and rolling loss; 'vGear' the top speed in the last gear, 'vBack' in
        /// reverse; 'slope' = sine of the ground's slope along the vehicle's front (+ nose up); 'k' = the uphill option.
        /// </summary>
        public float Step(float vel, bool on, bool w, bool s, float a, float brake, float drag, float vGear, float vBack, float slope, float k, float dt, out bool braking)
        {
            braking = false;
            float v0 = vel;
            bool thr;
            if (auto)
            {
                // automatic: W forward, S brakes and, once stopped, backs up (the gearbox picks D or R on its own)
                if (gear == Neutral) gear = 1;
                if (w && !s && gear == Reverse && vel >= -0.3f) { gear = 1; shiftT = 0.12f; holdT = 0f; }
                if (s && !w && gear >= 1 && vel <= 0.3f) { gear = Reverse; shiftT = 0.12f; holdT = 0f; }
                thr = on && ((w && !s && gear >= 1) || (s && !w && gear == Reverse));
                braking = (w && !s && gear == Reverse && vel < -0.3f) || (s && !w && gear >= 1 && vel > 0.3f) || (w && s);
            }
            else
            {
                thr = on && w && !s && gear != Neutral;
                braking = s;
            }
            // the accelerator also revs the engine in neutral and while the clutch is down (shifting)
            bool rev = on && w && !s && !thr && (gear == Neutral || shiftT > 0f);
            if (slack && thr) { thr = false; rev = true; }              // no belt: the engine turns alone
            throttle = thr || rev ? 1f : 0f;

            float dir = gear == Reverse ? -1f : 1f;
            float gTop = TopOf(gear, vGear, vBack);
            float wheel = gear == Neutral ? 0f : vel * dir / gTop;       // the gear's revolutions from the wheels (<0: rolling the other way)
            bool engaged = on && gear != Neutral && shiftT <= 0f && !slack;
            limiter = false;

            if (shiftT > 0f) shiftT -= dt;
            holdT += dt;

            if (braking)
            {
                vel = Mathf.MoveTowards(vel, 0f, brake * dt);
            }
            else if (thr && engaged)
            {
                if (belt)
                {
                    if (wheel < 0.995f) vel += dir * a * BeltPull(wheel) * Torque(rpm) * force * dt;     // at its top speed it stays there: nothing cuts the spark
                }
                else if (wheel >= 0.995f) limiter = true;               // rev limit: it does not go faster in this gear
                else
                {
                    float tq = Torque(rpm) * force;
                    if (wheel < 0.2f && top[Mathf.Clamp(gear, 1, top.Length) - 1] > 0.45f && gear >= 1) tq *= 0.4f;   // pulling away in a high gear: it struggles
                    vel += dir * a * PullOf(gear) * tq * dt;
                }
            }
            else
            {
                // rolling: in gear the engine holds it back a bit more than in neutral
                float loss = !on ? drag * 2.5f : engaged ? drag * (1f + 0.35f * rpm) : drag * 0.6f;
                vel = Mathf.MoveTowards(vel, 0f, loss * dt);
            }

            // over the gear's limit (after shifting down too fast): the engine brakes it to the gear's speed
            if (engaged && wheel > 1.02f) vel = Mathf.MoveTowards(vel, dir * gTop, 4f * dt);

            // uphill: gravity takes speed away (the low gears have the pull to beat it); downhill is left as it was
            if (k > 0.001f && Mathf.Abs(vel) > 0.01f)
            {
                float up = Mathf.Sign(vel) * slope;
                if (up > 0.02f)
                {
                    float nv = vel - Mathf.Sign(vel) * 9.81f * up * k * dt;
                    vel = Mathf.Sign(nv) != Mathf.Sign(vel) ? 0f : nv;
                }
            }

            netA = Mathf.Lerp(netA, (vel - v0) / Mathf.Max(dt, 0.001f) * dir, 1f - Mathf.Exp(-3f * dt));
            Revs(vel, on, thr || rev, vGear, vBack, dt);
            if (auto) AutoShift(vel, thr, vGear, vBack);
            return vel;
        }

        void Revs(float vel, bool on, bool thr, float vGear, float vBack, float dt)
        {
            if (!on) { rpm = Mathf.MoveTowards(rpm, 0f, 1.5f * dt); return; }
            float target;
            float rate;
            if (gear == Neutral || slack)
            {
                target = thr ? 1f : Idle;
                rate = target > rpm ? 1.8f : 1.1f;
                if (thr && rpm >= 0.99f) limiter = true;            // revved up to the limit standing still
            }
            else if (belt)
            {
                // pulling, it goes straight up to where it is strongest and the belt does the rest; let go, the track turns it until the pulleys open
                float wheel = Mathf.Abs(vel) / TopOf(gear, vGear, vBack);
                target = thr ? slipRpm + 0.36f * Mathf.Sqrt(Mathf.Clamp01(wheel)) : wheel > BeltGrips ? Mathf.Max(0.24f, wheel * 0.80f) : Idle;
                rate = target > rpm ? 1.5f : 0.9f;
            }
            else
            {
                float wheel = Mathf.Abs(vel) / TopOf(gear, vGear, vBack);
                target = Mathf.Max(wheel, thr && shiftT <= 0f ? slipRpm : Idle);   // pulling away the clutch slips: the engine stays up
                rate = shiftT > 0f ? 2.5f : 5f;
            }
            rpm = Mathf.MoveTowards(rpm, target, rate * dt);
            if (limiter)
            {
                limT += dt;
                rpm = 1f - 0.035f * Mathf.Abs(Mathf.Sin(limT * 22f));     // bouncing on the limiter
            }
            rpm = Mathf.Clamp(rpm, 0f, 1.08f);
        }

        void AutoShift(float vel, bool thr, float vGear, float vBack)
        {
            if (gear < 1 || shiftT > 0f) return;
            if (vel < 0.5f) { if (gear != 1) { gear = 1; holdT = 0f; } return; }
            if (holdT < 0.7f) return;
            float wheel = vel / TopOf(gear, vGear, vBack);
            if (gear < top.Length && (wheel > 0.88f || (!thr && wheel > 0.62f)))
            {
                Change(gear + 1, vel);
                return;
            }
            if (gear > 1)
            {
                float lower = vel / TopOf(gear - 1, vGear, vBack);
                bool lugging = thr && netA < 0.25f && wheel < 0.62f;      // going up a hill: it can't hold its speed, a lower gear pulls harder
                if (lower < 0.85f && (wheel < 0.34f || lugging)) Change(gear - 1, vel);
            }
        }

        /// <summary>What the HUD shows: N, R, 1..6 (manual) or D1..D6 (automatic); D alone with the belt, that has no gears.</summary>
        public string Label()
        {
            if (gear == Neutral) return "N";
            if (gear == Reverse) return "R";
            return belt ? "D" : (auto ? "D" : "") + gear;
        }

        /// <summary>For the rev counter on the dashboard (revolutions per minute).</summary>
        public float DisplayRpm()
        {
            if (rpm <= 0.001f) return 0f;
            if (idleRpm > 0f) return rpm < Idle ? idleRpm * rpm / Idle : idleRpm + (rpm - Idle) / (1f - Idle) * (redlineRpm - idleRpm);
            return 800f + rpm * (redlineRpm - 800f);
        }
    }
}
