using System;
using System.Collections.Generic;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The prison bus of the Blackrock prison yard ("OBJ_PrisonBus_Complete_Prefab", two of them). The game does not treat it as a vehicle:
    /// it has no VehicleDoor (you cannot sit) and its hood is part of the body mesh. This gives it, in memory (the game's files are not
    /// touched), a driver's seat (a VehicleDoor of its own, so the game's sitting and the whole mod work as with the other vehicles) and a
    /// tilting front end (the hood and fenders, cut out of the body, tilt forward on a hinge above the bumper).
    /// Spots measured on the model (root space, forward = +Z, ground at y 0).
    /// </summary>
    internal static class Bus
    {
        public const string PrisonScene = "BlackrockPrisonSurvivalZone";      // the only scene with the real bus
        public static bool Is(Transform r) { return r != null && r.name.ToLowerInvariant().Contains("prisonbus"); }

        public static readonly Vector3 Eye = new Vector3(-0.89f, 2.42f, 3.52f);        // driver's eyes
        static readonly Vector3 SeatCenter = new Vector3(-0.89f, 1.95f, 3.50f);         // driver's seat (cushion at y 1.68, backrest at z 3.22)
        static readonly Vector3 AisleSpot = new Vector3(0.05f, 0f, 3.75f);             // where you stand up when you leave the seat
        static readonly Vector3 HingeLocal = new Vector3(0f, 0.92f, 6.40f);            // front end hinge: above the bumper, under the grille
        public static readonly Vector3 EngineLocal = new Vector3(0f, 0.80f, 5.57f);    // engine base, under the front end (the inline 6 is longer toward the cab: a bit forward)
        static readonly Bounds HoodAim = new Bounds(new Vector3(0f, 1.45f, 5.55f), new Vector3(3.2f, 1.7f, 2.1f));
        static readonly Bounds SeatAim = new Bounds(SeatCenter, new Vector3(0.75f, 0.95f, 0.8f));
        const float HoodOpenDeg = 72f;    // the whole front end tilts forward
        const float HoodSpeed = 60f;      // degrees per second
        const float SlamLead = 0.53f;     // seconds from starting the closing sound to its bang (measured in the user's video: shut at 1.75 s, bang at 2.28 s)
        public const float EngineFromDeg = 4f;    // from here on the engine shows and the inner faces hide

        static readonly string[] names = { "OBJ_PrisonBus_Complete_Prefab", "OBJ_PrisonBus_Complete_Prefab (1)", "OBJ_PrisonBus_Complete_Prefab (2)", "OBJ_PrisonBus_Complete_Prefab (3)" };
        public static readonly List<Transform> buses = new List<Transform>();
        static readonly Dictionary<int, HoodState> hoods = new Dictionary<int, HoodState>();
        static readonly Dictionary<int, DoorState> doors = new Dictionary<int, DoorState>();
        // the folding entry door (two panels by the driver): aimed at from inside or outside
        static readonly Bounds DoorAim = new Bounds(new Vector3(1.40f, 1.55f, 3.82f), new Vector3(0.7f, 2.3f, 1.15f));
        class DoorState { public Transform right, left; public Quaternion openR, openL; public float t; public bool closed; public GameObject block; public bool slamPending; }
        static float scanT, sceneT = -1000f;

        class HoodState { public Transform hinge; public float angle; public bool open; public List<GameObject> inner = new List<GameObject>(), under = new List<GameObject>(); public bool innerShown = true; public bool slamPending; }

        public static void SceneLoaded()
        {
            sceneT = Time.realtimeSinceStartup;
            scanT = 2f;
            buses.Clear();
            hoods.Clear();
            doors.Clear();
        }

        // ------------------------------------------------------------------ handling (heavy and slow)

        /// <summary>The bus's value for a setting of the truck (Cfg.F asks this while you drive the bus).</summary>
        public static float Tune(MelonPreferences_Entry<float> e)
        {
            if (e == Cfg.Length) return 12.0f;
            if (e == Cfg.Width) return 2.8f;
            if (e == Cfg.Height) return 2.6f;
            if (e == Cfg.VelMaxKmh) return (58f + 12f * TurboWorks) * e.Value / 70f;     // the turbo: up to 70 km/h (slowest of all: car 100 > pickup 85 > bus 70)
            if (e == Cfg.VelBackKmh) return Mathf.Min(e.Value, 12f);
            if (e == Cfg.Acceleration) return e.Value * (0.4f + 0.22f * Boost);     // slow to get going; the spooled turbo pulls harder
            if (e == Cfg.Braking) return e.Value * (AirBrakes ? 0.55f : 0.30f);   // long braking; without its air compressor, much longer
            if (e == Cfg.BrakeHand) return e.Value * 0.6f;
            if (e == Cfg.Drag) return e.Value * 0.6f;              // keeps rolling
            if (e == Cfg.TurnMax) return e.Value * 0.85f;          // a bit wider than the pickup (0.55 turned too little, the user)
            return e.Value;
        }

        // ------------------------------------------------------------------ turbo (6-cylinder engine)

        /// <summary>0..1: how well the turbo works (0 = missing, broken or loose; full at 100 %).</summary>
        public static float TurboWorks;
        /// <summary>The air brake compressor (the A/C's slot on the bus) is in, tight and working: full brakes.</summary>
        public static bool AirBrakes = true;
        /// <summary>0..1: what the turbo adds right now (how well it works times how spooled it is).</summary>
        public static float Boost;
        static float spool;                 // 0..1: the turbine's speed (it takes a moment to spool up: turbo lag)
        static bool wasAccel;
        static AudioSource whistleSrc, blowSrc;
        static float whistleGain;
        static readonly System.Random rnd = new System.Random(4711);

        /// <summary>Every frame while the bus is driven: spool, boost and the turbo's sounds (whistle that rises with the load, and the
        /// blow-off valve's "pssh" when you let go of the throttle after pulling hard).</summary>
        public static void TurboTick(Veh v, bool accel, bool on, float vel, float vmax, float dt, bool shifting = false)
        {
            try
            {
                float cond = v.parts != null && v.parts.Length > Parts.Turbo ? v.parts[Parts.Turbo] : -1f;
                bool installed = cond >= 0f && !Bolts.AnyLoose(v, Parts.Turbo);
                AirBrakes = v.Works(Parts.AcCompressor) && !Bolts.AnyLoose(v, Parts.AcCompressor);
                float works = v.Works(Parts.Turbo) ? Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(Parts.Min, 1f, cond)) : 0f;
                TurboWorks = on ? works : 0f;
                // a broken turbo still spins with the exhaust: it whistles (rougher and weaker) but gives no boost
                float target = !on || !installed ? 0f : accel ? Mathf.Clamp01(0.35f + 0.65f * Mathf.Abs(vel) / Mathf.Max(1f, vmax)) : 0f;   // at idle it does not spin up
                // changing gear the foot comes off: the turbine keeps turning (it slows less than when you let go for good)
                if (shifting) { accel = false; target = spool * 0.8f; }
                spool = Mathf.MoveTowards(spool, target, (target > spool ? 0.75f : shifting ? 0.5f : 1.6f) * dt);
                Boost = TurboWorks * spool;
                if (!turboLogged && on)
                {
                    turboLogged = true;
                    MelonLogger.Msg("[Bus] turbo: " + (cond < 0f ? "not installed" : Parts.Pct(cond) + (installed ? "" : ", loose") + (TurboWorks > 0f ? ", works" : ", gives no boost")) + "; sound " + (Settings.Sound() ? "on" : "off (Sounds option)"));
                }

                bool sound = Settings.Sound() && installed && v.root != null;      // with the engine shut off it is heard winding down
                float k = (works > 0f ? works : 0.5f) * Settings.VolumeTurbo();
                Source(v.root);
                if (whistleSrc != null)
                {
                    float vol = sound ? Mathf.Min(1f, 0.06f * k * spool * spool) * whistleGain : 0f;   // silent at idle, it rises with the load and stays under the engine
                    whistleSrc.pitch = (works > 0f ? 0.70f : 0.55f) + 0.60f * spool;
                    whistleSrc.volume = vol;
                    if (vol > 0.002f && !whistleSrc.isPlaying) whistleSrc.Play();
                    else if (vol <= 0.002f && whistleSrc.isPlaying) whistleSrc.Stop();
                }
                // blow-off: letting go of the throttle with the turbo spooled (only a working turbo builds pressure)
                if (wasAccel && !accel && sound && TurboWorks > 0f && spool > (shifting ? 0.35f : 0.45f) && blowSrc != null && Settings.VolumeTurbo() > 0.01f)
                {
                    string n = SoundBank.Any("blow");
                    blowSrc.pitch = 0.94f + (float)rnd.NextDouble() * 0.12f;
                    blowSrc.PlayOneShot(SoundBank.Clip(n, true), Mathf.Min(1f, 0.25f * spool * TurboWorks * Settings.VolumeTurbo()) * SoundBank.Gain(n));
                }
                wasAccel = accel;
            }
            catch (Exception e) { if (!turboWarned) { turboWarned = true; MelonLogger.Warning("[Bus] turbo: " + e.Message); } }
        }
        static bool turboWarned, turboLogged;

        /// <summary>The bus is no longer driven: the turbo winds down and goes quiet.</summary>
        public static void TurboStop()
        {
            spool = 0f; Boost = 0f; TurboWorks = 0f; wasAccel = false; turboLogged = false;
            if (whistleSrc != null) FadeOut.Add(whistleSrc.gameObject, 0.12f, whistleSrc, blowSrc);
            whistleSrc = null; blowSrc = null;
        }

        // the sources ride with the bus being driven; 2D like the mod's other sounds (only heard while you drive it)
        static void Source(Transform bus)
        {
            if (whistleSrc != null && whistleGain > 0f && whistleSrc.transform.parent == bus) return;
            if (whistleSrc == null)
            {
                var go = new GameObject("WV_TurboSound");
                whistleSrc = SoundBank.Source(go, 0f, 3f, 40f);
                whistleSrc.loop = true;
                blowSrc = SoundBank.Source(go, 0f, 3f, 50f);
                whistleGain = 0f;
            }
            if (whistleGain <= 0f)
            {
                AudioClip c = SoundBank.Clip("whistle");         // null while it is being unpacked: it stays quiet
                if (c != null) { whistleSrc.clip = c; whistleGain = SoundBank.Gain("whistle"); }
            }
            whistleSrc.transform.SetParent(bus, false);
            whistleSrc.transform.localPosition = EngineLocal + new Vector3(0.4f, 0.5f, 0f);
        }

        // ------------------------------------------------------------------ finding and preparing

        /// <summary>
        /// Looks for the buses every 3 s during the 45 s after a scene loads (GameObject.Find by exact name: cheap, nothing else is searched)
        /// and prepares each one once. Also moves the hoods that are opening or closing.
        /// </summary>
        public static void Tick(float dt)
        {
            Garage.TickTextures();
            BusCache.Tick();
            if (Time.realtimeSinceStartup - sceneT < 45f)
            {
                scanT -= dt;
                if (scanT <= 0f)
                {
                    scanT = 3f;
                    foreach (string n in names)
                    {
                        GameObject g = GameObject.Find(n);
                        if (g != null) Prepare(g.transform);
                    }
                }
            }
            foreach (DoorState ds in doors.Values)
            {
                if (ds.right == null) continue;
                float goal = ds.closed ? 1f : 0f;
                if (Mathf.Abs(ds.t - goal) < 0.001f) continue;
                ds.t = Mathf.MoveTowards(ds.t, goal, 2.2f * dt);
                float e = Mathf.SmoothStep(0f, 1f, ds.t);
                ds.right.localRotation = Quaternion.Slerp(ds.openR, Quaternion.identity, e);   // shut: both panels flat in the doorway
                if (ds.left != null) ds.left.localRotation = Quaternion.Slerp(ds.openL, Quaternion.identity, e);
                if (ds.block != null) ds.block.SetActive(ds.t >= 0.999f);
                if (ds.slamPending && ds.t >= 0.999f)
                {
                    ds.slamPending = false;
                    try { Transform pl = GameManager.GetPlayerTransform(); if (pl != null) GameAudioManager.PlaySound("Play_SndMechMetalTractorDoorClose2", pl.gameObject); } catch (Exception) { }
                }
            }
            foreach (HoodState h in hoods.Values)
            {
                if (h.hinge == null) continue;
                float target = h.open ? HoodOpenDeg : 0f;
                // the underside and the back wall of the front end close the engine bay while it is shut (the engine is hidden then);
                // open, they would stand right in front of the engine: hidden as soon as it starts to lift
                bool showInner = h.angle < EngineFromDeg;      // together with the engine: hidden before it, the bay was seen empty
                if (showInner != h.innerShown)
                {
                    h.innerShown = showInner;
                    foreach (GameObject g in h.inner) if (g != null) g.SetActive(showInner);
                    foreach (GameObject g in h.under) if (g != null) g.SetActive(!showInner);
                }
                if (Mathf.Abs(h.angle - target) < 0.01f) continue;
                h.angle = Mathf.MoveTowards(h.angle, target, HoodSpeed * dt);
                h.hinge.localRotation = Quaternion.AngleAxis(h.angle, Vector3.right);
                // the bang when it lands shut, not when the click starts it down (the user): the sound starts a little before
                if (h.slamPending && !h.open && h.angle <= HoodSpeed * SlamLead)
                {
                    h.slamPending = false;
                    try { Transform pl = GameManager.GetPlayerTransform(); if (pl != null) GameAudioManager.PlaySound("Play_SndMechMetalPickupHoodClose1", pl.gameObject); } catch (Exception) { }
                }
            }
        }

        /// <summary>Makes a bus drivable (the ones of the prison yard, and the copies the garage builds). Once per object.</summary>
        /// <param name="copy">true for the copies the garage builds (in any region). Otherwise only the buses of the prison yard scene:
        /// the Blackrock region has stand-ins with the same name, seen from afar (one mesh, blurry texture, no collider). Kept as the model
        /// once, the bus came out blurry, then invisible and without collision in other regions.</param>
        public static void Prepare(Transform bus, bool copy = false)
        {
            if (bus == null || buses.Contains(bus)) return;
            if (!copy && bus.gameObject.scene.name != PrisonScene) return;
            buses.Add(bus);
            if (bus.Find("WV_BusDoor") != null) return;
            try
            {
                Garage.CacheTemplate(bus, true);           // untouched copy kept first: the garage builds the bus anywhere from it
                Transform hinge = CutHood(bus);
                if (hinge != null)
                {
                    var hs = new HoodState { hinge = hinge };
                    SplitInner(bus, hinge, hs.inner, hs.under);
                    hoods[bus.GetInstanceID()] = hs;
                }
                AddDoor(bus);
                FrontDoor(bus);
                if (copy) AddHull(bus);
                MelonLogger.Msg("[Bus] '" + bus.name + "' at " + bus.position.ToString("F1") + " prepared: driver's seat" + (hinge != null ? ", tilting hood" : ", NO hood (not found in the model)"));
            }
            catch (Exception e) { MelonLogger.Warning("[Bus] could not prepare '" + bus.name + "': " + e); }
        }

        /// <summary>
        /// The collision of the copies the garage builds. The game's own collision mesh of the bus comes pre-cooked: it cannot be read
        /// nor copied, and it goes with the prison scene. The visible body used instead closed the doorway (the player could not get in).
        /// So: a hollow box of simple boxes (floor, roof, walls, windshield, rear, low front end) with the front entry open, and a ramp
        /// over its steps. In the bus's space, measured on its model: body x ±1.70, inner walls at ±1.32, floor 0.86, windshield z 4.45,
        /// rear z -6.0, roof 3.05..3.34, doorway on the right (x 1.43) from z 3.33 to 4.32, up to y 2.1.
        /// </summary>
        static void AddHull(Transform bus)
        {
            int removed = 0;
            foreach (MeshCollider mc in bus.GetComponentsInChildren<MeshCollider>(true))
                if (mc != null && !mc.isTrigger) { UnityEngine.Object.Destroy(mc); removed++; }
            var hull = new GameObject("WV_BusHull");
            hull.layer = 11;
            hull.transform.SetParent(bus, false);
            Action<float, float, float, float, float, float> box = (x0, x1, y0, y1, z0, z1) =>
            {
                if (x1 - x0 < 0.01f || y1 - y0 < 0.01f || z1 - z0 < 0.01f) return;
                var b = hull.AddComponent<BoxCollider>();
                b.center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
                b.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            };
            // the doorway is 0.99 m wide, but the player is a capsule 1 m across (radius 0.50, log): the gap left is wider (invisible)
            const float zRear = -6.0f, zShield = 4.45f, zDoor0 = 3.12f, zDoor1 = 4.45f, floor = 0.85f, roof = 3.05f;
            // the rear door: opening x -0.47..0.47, steps 0.25 / 0.47 / 0.67 up to the floor at z -5.40; the gap left is wider (invisible)
            const float zRearIn = -5.40f, xRear = 0.66f;
            box(-1.70f, 0.85f, 0.40f, floor, zRearIn, zShield);           // floor, all but the stairwell and the rear steps
            box(-1.70f, -xRear, 0.40f, floor, zRear, zRearIn);            // floor beside the rear steps
            box(xRear, 0.85f, 0.40f, floor, zRear, zRearIn);
            box(0.85f, 1.70f, 0.40f, floor, zRear, zDoor0);               // floor beside the aisle, behind the stairwell
            box(0.85f, 1.70f, 0.40f, floor, zDoor1, zShield);             // and in front of it
            box(-1.70f, 1.70f, roof, 3.34f, zRear, zShield + 0.2f);       // roof
            box(-1.70f, -1.32f, floor, roof, zRear, zShield);             // left wall
            box(1.32f, 1.70f, floor, roof, zRear, zDoor0);                // right wall, behind the door
            box(1.32f, 1.70f, 2.90f, roof, zDoor0, zDoor1);               // above the door (the opening is free up to 2.6 m at least)
            box(1.32f, 1.70f, floor, roof, zDoor1, zShield);              // beside the windshield
            box(-1.70f, -xRear, 0.40f, roof, zRear, -5.62f);              // rear, beside the rear door
            box(xRear, 1.70f, 0.40f, roof, zRear, -5.62f);
            box(-xRear, xRear, 2.85f, roof, zRear, -5.62f);               // above the rear door
            box(-1.70f, 1.70f, floor, roof, zShield, zShield + 0.2f);     // dashboard and windshield
            box(-1.70f, 1.70f, 0.30f, 0.80f, zShield + 0.2f, 6.55f);      // low front end (bumper, under the engine: its bolts stay reachable)
            AddSteps(bus);
            AddRamp(bus, "WV_BusRearSteps", new Vector2(-7.7f, -0.35f), new Vector2(zRearIn, 0.85f), xRear * 2f);
            string pc = "";
            try
            {
                GameObject p = GameManager.GetPlayerObject();
                CharacterController cc = p != null ? p.GetComponent<CharacterController>() : null;
                if (cc != null) pc = "; player: height " + cc.height.ToString("0.00") + ", radius " + cc.radius.ToString("0.00") + ", step " + cc.stepOffset.ToString("0.00") + ", slope limit " + cc.slopeLimit.ToString("0");
            }
            catch (Exception) { }
            MelonLogger.Msg("[Bus] '" + bus.name + "': collision of simple boxes, front entry open (" + removed + " mesh collider(s) removed)" + pc);
        }

        /// <summary>An invisible ramp along the bus (z), from low (z, y) up to high (z, y), centred on x 0: the rear door's steps.</summary>
        static void AddRamp(Transform bus, string name, Vector2 low, Vector2 high, float width)
        {
            try
            {
                Vector2 d = high - low;
                float len = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;       // rises toward +z
                var go = new GameObject(name);
                go.layer = 11;
                go.transform.SetParent(bus, false);
                Quaternion rot = Quaternion.Euler(-ang, 0f, 0f);
                Vector3 up = rot * Vector3.up;
                Vector2 mid = (low + high) * 0.5f;
                const float thick = 0.1f;
                go.transform.localRotation = rot;
                go.transform.localPosition = new Vector3(0f, mid.y, mid.x) - up * (thick * 0.5f);
                go.AddComponent<BoxCollider>().size = new Vector3(width, thick, len + 0.1f);
                MelonLogger.Msg("[Bus] '" + bus.name + "': ramp over the rear steps (" + ang.ToString("0") + "°)");
            }
            catch (Exception e) { MelonLogger.Warning("[Bus] rear ramp: " + e.Message); }
        }

        /// <summary>An invisible ramp over the steps of the front entry (sill 0.26 m, step 0.51 m, floor 0.86 m: too high to walk up).</summary>
        static void AddSteps(Transform bus)
        {
            try
            {
                // (x, y) in the bus's space. The player only steps up 5 cm: the low end is buried, so uneven snow leaves no ledge (29°)
                Vector2 low = new Vector2(3.0f, -0.35f), high = new Vector2(0.85f, 0.85f);
                Vector2 d = high - low;
                float len = d.magnitude, ang = Mathf.Atan2(d.y, -d.x) * Mathf.Rad2Deg;       // rises toward -x
                var go = new GameObject("WV_BusSteps");
                go.layer = 11;
                go.transform.SetParent(bus, false);
                Quaternion rot = Quaternion.Euler(0f, 0f, -ang);
                Vector3 up = rot * Vector3.up;
                Vector2 mid = (low + high) * 0.5f;
                const float thick = 0.1f;
                go.transform.localRotation = rot;
                go.transform.localPosition = new Vector3(mid.x, mid.y, 3.785f) - up * (thick * 0.5f);
                go.AddComponent<BoxCollider>().size = new Vector3(len + 0.1f, thick, 1.3f);
                MelonLogger.Msg("[Bus] '" + bus.name + "': ramp over the entry steps (" + ang.ToString("0") + "°)");
            }
            catch (Exception e) { MelonLogger.Warning("[Bus] entry ramp: " + e.Message); }
        }

        /// <summary>The front end (hood, fenders, grille, headlights and the snow on it) cut out of the body onto a hinge.</summary>
        static Transform CutHood(Transform bus)
        {
            Renderer main = null, snow = null;
            foreach (Renderer r in bus.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.EndsWith("mainbody")) main = r;
                else if (n.EndsWith("_snow")) snow = r;
            }
            if (main == null) return null;
            int nMain, nSnow = 0;
            // the islands of the front end: between the windshield and the grille, from the wheel arches up to the hood; not the bumper,
            // the turn signals under the headlights nor the mirrors (they stay on the body). (1.8.28 tried only the lid, hinged at the
            // windshield: the user preferred this whole front end tilting forward.)
            Transform hinge = Body.CutRegion(bus, main, HingeLocal, "WV_BusHoodHinge", null,
                b => b.min.z >= 4.55f && b.max.z <= 6.62f && b.min.x >= -1.75f && b.max.x <= 1.75f && b.min.y >= 0.55f && b.max.y >= 0.95f && b.max.y <= 2.25f
                     && !(b.max.z < 4.7f && b.size.magnitude < 0.25f),     // not the side mirrors' small brackets at the windshield (they flew up with it)
                out nMain);
            if (hinge == null) return null;
            if (snow != null) Body.CutRegion(bus, snow, HingeLocal, "WV_BusHoodHinge", hinge, b => b.center.z > 4.5f && b.max.y < 2.7f, out nSnow);
            MelonLogger.Msg("[Bus] hood of '" + bus.name + "': " + nMain + " piece(s) of the body and " + nSnow + " of snow on the hinge");
            return hinge;
        }

        /// <summary>
        /// Splits every piece on the hood hinge in two: the faces looking down or back (toward the cab), which are the bottom and the back
        /// wall of the front end's closed box, go to a twin object that is hidden while the hood is open (they covered the engine).
        /// Done once, with the hood shut, so the bus's own axes say which way each face looks.
        /// </summary>
        static void SplitInner(Transform bus, Transform hinge, List<GameObject> inner, List<GameObject> under)
        {
            int moved = 0, stayed = 0, dark = 0;
            var filters = new List<MeshFilter>();
            foreach (MeshFilter mf in hinge.GetComponentsInChildren<MeshFilter>(true)) if (mf != null && mf.sharedMesh != null) filters.Add(mf);
            foreach (MeshFilter mf in filters)
            {
                try
                {
                    Mesh m = mf.sharedMesh;
                    if (!m.isReadable || m.subMeshCount != 1) continue;
                    Vector3[] v = m.vertices;
                    int[] t = m.GetTriangles(0);
                    var keep = new List<int>(); var hide = new List<int>(); var stay = new List<int>();
                    Transform tr = mf.transform;
                    MeshRenderer src = tr.GetComponent<MeshRenderer>();
                    bool snowy = src != null && src.sharedMaterial != null && src.sharedMaterial.name.ToLowerInvariant().Contains("snow");
                    // the texture, to find the faces painted black (the insides of the wheel arches and the radiator): they hid the engine
                    // and stood out as a black plate on the lifted front end (the user)
                    Color32[] px = null; int pw = 0;
                    Vector2[] uv = m.uv;
                    if (!snowy && src != null && uv != null && uv.Length == v.Length) px = SmallPixels(src.sharedMaterial, out pw);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 a = bus.InverseTransformPoint(tr.TransformPoint(v[t[i]]));
                        Vector3 b = bus.InverseTransformPoint(tr.TransformPoint(v[t[i + 1]]));
                        Vector3 c = bus.InverseTransformPoint(tr.TransformPoint(v[t[i + 2]]));
                        Vector3 n = Vector3.Cross(b - a, c - a);
                        if (n.sqrMagnitude < 1e-12f) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); continue; }
                        n.Normalize();
                        // the box's bottom and back wall, and the walls of the wheel arches that face the engine (black, over the wheels)
                        float cx = (a.x + b.x + c.x) / 3f, cy = (a.y + b.y + c.y) / 3f;
                        float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                        // (1.9.1: hiding the fenders' upper edges by the windshield while open broke the lifted front end into loose
                        // panels, and leaving the back of the fenders on the body moved the cut: both undone, the user)
                        bool archWall = Mathf.Abs(cx) > 0.55f && n.x * Mathf.Sign(cx) < -0.5f;
                        bool black = false;
                        if (px != null)
                        {
                            Vector2 u = (uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3f;
                            int x = Mathf.Clamp((int)((u.x - Mathf.Floor(u.x)) * pw), 0, pw - 1), y = Mathf.Clamp((int)((u.y - Mathf.Floor(u.y)) * pw), 0, pw - 1);
                            Color32 k = px[y * pw + x];
                            black = (k.r + k.g + k.b) / 765f < 0.12f;
                            if (black) dark++;
                        }
                        // the fenders' own skin (wider than the hood's sides, |x| 1.08): its back, facing the cab, and its outer side are seen
                        // from outside. Taken for the engine bay's back wall, a piece of the fender vanished on opening (the user)
                        bool skin = Mathf.Abs(cx) > 1.08f && ((n.z < -0.5f && !black) || n.x * Mathf.Sign(cx) > 0.5f);
                        List<int> dst = !skin && (n.y < -0.5f || n.z < -0.5f || archWall || black) ? hide : keep;
                        dst.Add(t[i]); dst.Add(t[i + 1]); dst.Add(t[i + 2]);
                    }
                    if (stay.Count > 0 && keep.Count + hide.Count > 0)
                    {
                        Mesh sm = UnityEngine.Object.Instantiate(m);
                        sm.name = m.name + "_stay";
                        sm.SetTriangles(stay.ToArray(), 0);
                        sm.RecalculateBounds();
                        sm.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        var sg = new GameObject(tr.name + "_stay");
                        sg.layer = tr.gameObject.layer;
                        sg.transform.SetParent(tr, false);
                        sg.transform.SetParent(bus, true);          // the hood is shut now: same place, but it does not lift
                        sg.AddComponent<MeshFilter>().sharedMesh = sm;
                        MeshRenderer sr = sg.AddComponent<MeshRenderer>();
                        if (src != null) { sr.sharedMaterials = src.sharedMaterials; sr.shadowCastingMode = src.shadowCastingMode; sr.receiveShadows = src.receiveShadows; }
                        stayed += stay.Count / 3;
                        var rest = new List<int>(keep); rest.AddRange(hide);
                        m.SetTriangles(rest.ToArray(), 0); m.RecalculateBounds();
                    }
                    if (hide.Count == 0 || keep.Count == 0) continue;
                    Mesh h = UnityEngine.Object.Instantiate(m);
                    h.name = m.name + "_inner";
                    h.SetTriangles(hide.ToArray(), 0);
                    h.RecalculateBounds();
                    h.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    m.SetTriangles(keep.ToArray(), 0);
                    m.RecalculateBounds();
                    var go = new GameObject(tr.name + "_inner");
                    go.layer = tr.gameObject.layer;
                    go.transform.SetParent(tr, false);
                    go.AddComponent<MeshFilter>().sharedMesh = h;
                    MeshRenderer dr = go.AddComponent<MeshRenderer>();
                    if (src != null) { dr.sharedMaterials = src.sharedMaterials; dr.shadowCastingMode = src.shadowCastingMode; dr.receiveShadows = src.receiveShadows; }
                    inner.Add(go);
                    moved += hide.Count / 3;

                    // the skin seen from inside, only while open: the same faces turned around, so the lifted front end looks solid
                    // instead of see-through (not for the snow on top)
                    if (!snowy)
                    {
                        Mesh u = UnityEngine.Object.Instantiate(m);
                        u.name = m.name + "_under";
                        var flip = new int[keep.Count];
                        for (int i = 0; i + 2 < keep.Count; i += 3) { flip[i] = keep[i]; flip[i + 1] = keep[i + 2]; flip[i + 2] = keep[i + 1]; }
                        Vector3[] nn = u.normals;
                        if (nn != null && nn.Length == v.Length) { for (int i = 0; i < nn.Length; i++) nn[i] = -nn[i]; u.normals = nn; }
                        u.SetTriangles(flip, 0);
                        u.RecalculateBounds();
                        u.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        var ug = new GameObject(tr.name + "_under");
                        ug.layer = tr.gameObject.layer;
                        ug.transform.SetParent(tr, false);
                        ug.AddComponent<MeshFilter>().sharedMesh = u;
                        MeshRenderer ur = ug.AddComponent<MeshRenderer>();
                        if (src != null) ur.sharedMaterials = src.sharedMaterials;
                        ur.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        ug.SetActive(false);
                        under.Add(ug);
                    }
                }
                catch (Exception e) { MelonLogger.Warning("[Bus] hood inner faces: " + e.Message); }
            }
            MelonLogger.Msg("[Bus] hood of '" + bus.name + "': " + moved + " inner face(s) hide while it is open (" + dark + " painted black), " + stayed + " stay on the body");
        }

        /// <summary>A small readable copy of a material's picture (the game's own textures cannot be read directly).</summary>
        static Color32[] SmallPixels(Material mat, out int size)
        {
            size = 256;
            try
            {
                Texture src = mat != null ? mat.mainTexture : null;
                if (src == null) return null;
                RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var c = new Texture2D(size, size, TextureFormat.RGBA32, false);
                c.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                c.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Color32[] px = c.GetPixels32();
                UnityEngine.Object.Destroy(c);
                return px;
            }
            catch (Exception e) { MelonLogger.Warning("[Bus] hood texture: " + e.Message); return null; }
        }

        /// <summary>
        /// A driver's seat the game understands: a VehicleDoor (camera at the driver's eyes, exit point in the aisle next to the seat).
        /// It is built inactive, so the game's Awake sees it complete.
        /// </summary>
        static void AddDoor(Transform bus)
        {
            var go = new GameObject("WV_BusDoor");
            go.SetActive(false);
            go.layer = 19;                                   // the layer of the game's car doors
            go.transform.SetParent(bus, false);
            go.transform.localPosition = SeatCenter;
            go.transform.localRotation = Quaternion.identity;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.62f, 0.75f, 0.62f);

            float floor = Floor(bus, AisleSpot, 0.82f);
            Transform cam = Child(bus, go.transform, "FrontLeftCameraDummy", Eye);
            Transform exit = Child(bus, go.transform, "ExitPointDriver", new Vector3(AisleSpot.x, floor + 0.02f, AisleSpot.z));
            Transform drop = Child(bus, go.transform, "ItemDropArea", new Vector3(AisleSpot.x, floor + 0.05f, AisleSpot.z));
            drop.gameObject.layer = 2;
            var dropBox = drop.gameObject.AddComponent<BoxCollider>();
            dropBox.isTrigger = true;
            dropBox.size = new Vector3(0.6f, 0.1f, 0.6f);

            VehicleDoor d = go.AddComponent<VehicleDoor>();
            d.m_CameraDummy = cam.gameObject;
            d.m_ExitPoint = exit.gameObject;
            d.m_ItemDropBox = dropBox;
            d.m_OpenAudio = "Play_SndMechMetalCarDoorOpen1";
            d.m_CloseAudio = "Play_SndMechMetalCarDoorClose1";
            d.m_BlockSavingWhileInside = false;
            go.SetActive(true);
            MelonLogger.Msg("[Bus] seat of '" + bus.name + "': floor of the aisle at y " + floor.ToString("F2"));
        }

        static Transform Child(Transform bus, Transform parent, string name, Vector3 busLocal)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = bus.TransformPoint(busLocal);
            g.transform.rotation = bus.rotation;
            return g.transform;
        }

        /// <summary>Height (bus space) of the bus's own floor at a spot.</summary>
        static float Floor(Transform bus, Vector3 local, float fallback)
        {
            try
            {
                Vector3 from = bus.TransformPoint(new Vector3(local.x, 2.6f, local.z));
                float best = float.MaxValue, y = fallback;
                foreach (RaycastHit h in Physics.RaycastAll(from, -bus.up, 3f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider == null || !h.collider.transform.IsChildOf(bus)) continue;
                    if (h.distance < best) { best = h.distance; y = bus.InverseTransformPoint(h.point).y; }
                }
                return y;
            }
            catch (Exception) { return fallback; }
        }

        // ------------------------------------------------------------------ what you are looking at

        /// <summary>The bus whose hood (or driver's seat) the ray points at, within reach; null if none.</summary>
        public static Transform Aimed(Ray ray, bool seat, float reach, out float dist)
        {
            dist = float.MaxValue;
            Transform best = null;
            Bounds aim = seat ? SeatAim : HoodAim;
            foreach (Transform b in buses)
            {
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                if ((b.position - ray.origin).sqrMagnitude > 400f) continue;
                Ray local = new Ray(b.InverseTransformPoint(ray.origin), b.InverseTransformDirection(ray.direction));
                float d;
                if (!aim.IntersectRay(local, out d)) continue;
                if (aim.Contains(local.origin)) d = 0f;
                if (d <= reach && d < dist) { dist = d; best = b; }
            }
            return best;
        }

        /// <summary>The model's folding entry door: its two panels (folded open in the model) learn their open pose.</summary>
        static void FrontDoor(Transform bus)
        {
            try
            {
                Transform r = null, l = null;
                foreach (Transform t in bus.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.EndsWith("frontentryrightpanel")) r = t;
                    else if (n.EndsWith("frontentryleftpanel")) l = t;
                }
                if (r == null) { MelonLogger.Msg("[Bus] '" + bus.name + "': no entry door panels"); return; }
                var ds = new DoorState { right = r, left = l, openR = r.localRotation, openL = l != null ? l.localRotation : Quaternion.identity };
                // shut, the doorway blocks the player (a thin box where the panels lie)
                var b = new GameObject("WV_BusEntryDoorBlock");
                b.layer = r.gameObject.layer;
                b.transform.SetParent(bus, false);
                b.transform.localPosition = new Vector3(1.42f, 1.52f, 3.82f);
                var bc = b.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.08f, 2.4f, 0.98f);
                b.SetActive(false);
                ds.block = b;
                doors[bus.GetInstanceID()] = ds;
            }
            catch (Exception e) { MelonLogger.Warning("[Bus] entry door: " + e.Message); }
        }

        public static bool HasFrontDoor(Transform bus) { return bus != null && doors.ContainsKey(bus.GetInstanceID()); }

        public static bool FrontDoorClosed(Transform bus)
        {
            DoorState ds;
            return bus != null && doors.TryGetValue(bus.GetInstanceID(), out ds) && ds.closed;
        }

        /// <summary>Opens or shuts the bus's entry door; returns the line for the screen.</summary>
        public static string ToggleFrontDoor(Transform bus)
        {
            DoorState ds;
            if (bus == null || !doors.TryGetValue(bus.GetInstanceID(), out ds)) return L.T("Este bus no tiene puerta", "This bus has no door");
            ds.closed = !ds.closed;
            ds.slamPending = ds.closed;
            if (!ds.closed)
            {
                if (ds.block != null) ds.block.SetActive(false);
                try { Transform pl = GameManager.GetPlayerTransform(); if (pl != null) GameAudioManager.PlaySound("Play_SndMechMetalTractorDoorOpen2", pl.gameObject); } catch (Exception) { }
            }
            return ds.closed ? L.T("Puerta cerrada", "Door closed") : L.T("Puerta abierta", "Door open");
        }

        /// <summary>The bus whose entry door the ray points at, within reach; null if none.</summary>
        public static Transform AimedDoor(Ray ray, float reach)
        {
            Transform best = null; float dist = float.MaxValue;
            foreach (Transform b in buses)
            {
                if (b == null || !b.gameObject.activeInHierarchy || !doors.ContainsKey(b.GetInstanceID())) continue;
                if ((b.position - ray.origin).sqrMagnitude > 400f) continue;
                Ray local = new Ray(b.InverseTransformPoint(ray.origin), b.InverseTransformDirection(ray.direction));
                float d;
                if (!DoorAim.IntersectRay(local, out d)) continue;
                if (DoorAim.Contains(local.origin)) d = 0f;
                if (d <= reach && d < dist) { dist = d; best = b; }
            }
            return best;
        }

        public static bool HoodOpen(Transform bus)
        {
            HoodState h;
            return bus != null && hoods.TryGetValue(bus.GetInstanceID(), out h) && h.open;
        }

        public static bool HasHood(Transform bus) { return bus != null && hoods.ContainsKey(bus.GetInstanceID()); }

        public static void ToggleHood(Transform bus)
        {
            HoodState h;
            if (bus == null || !hoods.TryGetValue(bus.GetInstanceID(), out h)) return;
            h.open = !h.open;
            h.slamPending = !h.open;                       // closing: the sound plays when it lands (Tick)
            if (!h.open) return;
            try
            {
                Transform pl = GameManager.GetPlayerTransform();
                if (pl != null) GameAudioManager.PlaySound("Play_SndMechMetalPickupHoodOpen1", pl.gameObject);
            }
            catch (Exception) { }
        }

        public static VehicleDoor Door(Transform bus)
        {
            Transform t = bus != null ? bus.Find("WV_BusDoor") : null;
            return t != null ? t.GetComponent<VehicleDoor>() : null;
        }
    }

    public partial class Mod
    {
        /// <summary>On foot: open or close the bus's hood (click on it). Sitting at the wheel is the game's own "hold to enter" on the seat.</summary>
        void BusTick(float dt, bool seated)
        {
            Bus.Tick(dt);
            if (seated || driving || hoodMenu || garageMenu || trailerMenu || confirmStore || job != null || inCamper || Bus.buses.Count == 0) return;
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return;
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            float dSeat, dHood;
            if (Bus.Aimed(ray, true, 1.8f, out dSeat) != null) return;      // looking at the driver's seat: the game shows its own prompt
            Transform doorBus = Bus.AimedDoor(ray, 2.4f);
            if (doorBus != null)
            {
                string dl = L.T("Clic: ", "Click: ") + (Bus.FrontDoorClosed(doorBus) ? L.T("abrir la puerta", "open the door") : L.T("cerrar la puerta", "close the door"));
                if (string.IsNullOrEmpty(hint)) hint = dl;
                else if (!hint.Contains(dl)) hint = hint + "   |   " + dl;
                if (Keys.Click(0)) Notice(Bus.ToggleFrontDoor(doorBus));
                return;
            }
            Transform hoodBus = Bus.Aimed(ray, false, 3.2f, out dHood);
            if (hoodBus == null || !Bus.HasHood(hoodBus)) return;
            bool open = Bus.HoodOpen(hoodBus);
            string line = L.T("Clic: ", "Click: ") + (open ? L.T("cerrar el capó", "close the hood") : L.T("abrir el capó", "open the hood"));
            if (string.IsNullOrEmpty(hint)) hint = line;
            else if (!hint.Contains(line)) hint = hint + "   |   " + line;
            if (Keys.Click(0)) Bus.ToggleHood(hoodBus);
        }
    }
}
