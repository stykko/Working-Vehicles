using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Truck hood: opens by rotating the hinge and shows a 4-cylinder engine built from simple shapes
    /// (inline 4, gasoline with fuel injection). The removable parts
    /// (alternator, spark plugs, wires, valve cover, cylinder head, gasket) and the battery are only visible when installed.
    /// </summary>
    internal partial class Hood
    {
        public Transform root;
        public bool car;                   // car: uses the car engine height / size
        public bool bus;                   // the prison bus: its own engine height / size / position
        public OwnCar own;                 // one of the mod's own vehicles: its engine (HoodV8.cs, HoodStroke.cs, HoodSix.cs) and the bay around it
        /// <summary>Which engine it has (Parts.Four, Parts.Diesel...).</summary>
        int Kind { get { return bus ? Parts.Diesel : own != null ? own.engineKind : Parts.Four; } }
        Transform hinge;
        Renderer[] partsHood;
        readonly List<GameObject> engineOriginal = new List<GameObject>();
        GameObject group, batteryGO, boresGO, studsGO, rockersGO;
        readonly Transform[] pz = new Transform[Parts.Count];
        Vector3 posLocal;                  // position of the engine group (in truck space)
        Quaternion rotClosedRel;          // closed rotation of the hinge relative to the truck
        float lastH = float.NaN, lastK = float.NaN;
        public bool opened;               // the hood is open (the game itself opens it when you hold the click)
        Vector3 fLocal;                    // the vehicle's front (truck space, along its floor), kept to build the engine later
        float[] pendCond; bool pendBat; int[] pendLoose;   // state that arrived before the engine was built
        const float AngleOpen = 15f;   // from how many degrees it counts as open

        static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
        static Shader shader;
        static bool shaderSearched;
        static Material template;


        // ------------------------------------------------------------------ creation

        public static Hood Create(Transform root, Vector3 frontLocal, bool car = false)
        {
            try
            {
                var c = new Hood { root = root, car = car, bus = Bus.Is(root), own = OwnCar.Of(root) };
                return c.Assemble(frontLocal) ? c : null;
            }
            catch (Exception e)
            {
                MelonLoader.MelonLogger.Warning("[Hood] could not prepare the hood of '" + root.name + "': " + e.Message);
                return null;
            }
        }

        bool Assemble(Vector3 frontLocal)
        {
            // Hinge: the one called "...HoodHinge". If missing, the hood piece itself.
            foreach (Transform h in root.GetComponentsInChildren<Transform>(true))
            {
                string n = h.name.ToLowerInvariant();
                if (n.Contains("hoodhinge")) { hinge = h; break; }
            }
            if (hinge == null)
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    string n = r.gameObject.name.ToLowerInvariant();
                    if (n.Contains("hood") && !n.Contains("snow")) { hinge = r.transform.parent != null ? r.transform.parent : r.transform; break; }
                }
            }
            if (hinge == null)
            {
                MelonLoader.MelonLogger.Warning("[Hood] '" + root.name + "': hood not found, there will be no engine.");
                return false;
            }
            partsHood = hinge.GetComponentsInChildren<Renderer>(true);

            Quaternion asFound = hinge.rotation;
            rotClosedRel = Quaternion.Inverse(root.rotation) * Closed();
            bool wasOpen = !bus && Quaternion.Angle(asFound, root.rotation * rotClosedRel) > 1f;
            if (wasOpen) hinge.rotation = root.rotation * rotClosedRel;       // what follows is measured with the hood closed

            // The game's original engine (hidden while ours is shown) and its cavity.
            var cavity = new List<Renderer>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (!n.Contains("engine")) continue;
                if (r.transform.IsChildOf(hinge)) continue;
                cavity.Add(r);
            }
            foreach (Transform h in root.GetComponentsInChildren<Transform>(true))
            {
                string n = h.name.ToLowerInvariant();
                if (n.Contains("engine") && n.Contains("prefab") && !n.Contains("sound") && !h.IsChildOf(hinge) && h.GetComponentInChildren<Renderer>(true) != null)
                { engineOriginal.Add(h.gameObject); break; }
            }

            // Where the engine goes, measured in the vehicle's own space: with boxes level with the horizon, the engine of a vehicle left on a
            // slope came out lower and further back than on the flat (9 cm each way on a slope of 10 degrees).
            Bounds bay = OwnLimits(root, cavity.Count > 0 ? cavity.ToArray() : partsHood);
            posLocal = new Vector3(bay.center.x, bay.min.y - (cavity.Count > 0 ? 0.12f : 0.35f), bay.center.z);
            if (Bus.Is(root)) posLocal = Bus.EngineLocal;       // the bus's front end goes down to the wheel arches: its bounds say nothing about the engine
            if (own != null) { float k; own.EngineAt(out posLocal, out k); }     // measured in its bay

            if (wasOpen) hinge.rotation = asFound;

            // the engine model (hundreds of pieces) is built the first time this hood is opened, not when the scene loads:
            // building it for every vehicle of a region on load was the big frame drop at every transition
            fLocal = frontLocal;

            if (Cfg.DebugLog) MelonLoader.MelonLogger.Msg("[Hood] '" + root.name + "': hinge '" + hinge.name + "', engine in " + posLocal + ", game engine " + (engineOriginal.Count > 0 ? engineOriginal[0].name : "not found") + " (built when the hood opens)");
            return true;
        }

        OpenClose door; bool moving; float movingT;       // the hood was still moving when its closed position was taken: it is taken again

        /// <summary>The hinge as it is with the hood closed. The hood can already be open here: in a game saved with it open, or opened from out
        /// of the range where the vehicles are prepared. Taken as closed, the engine stayed hidden with the hood open and came out when closing it (the user, with the bus).</summary>
        Quaternion Closed()
        {
            if (bus) return hinge.parent != null ? hinge.parent.rotation : hinge.rotation;      // our own hinge, closed at zero (Bus.Tick)
            return ClosedRotation(hinge, ref door, out moving);
        }

        /// <summary>How one of the game's hinges stands with its door closed, even if it is open now. 'moving': it is turning right now, ask again when it stops.</summary>
        internal static Quaternion ClosedRotation(Transform hinge, ref OpenClose door, out bool moving)
        {
            moving = false;
            try
            {
                if (door == null) door = hinge.GetComponentInParent<OpenClose>();
                if (door == null) door = hinge.GetComponentInChildren<OpenClose>(true);
                moving = door != null && door.m_Animating;
                if (door != null && door.m_IsOpen)
                    foreach (iTweenEvent e in hinge.GetComponents<iTweenEvent>())
                    {
                        // what the game's opening turned (in turns of 360 degrees), taken back
                        var v = e != null && e.tweenName == "open" && e.type == iTweenEvent.TweenType.RotateBy ? e.vector3s : null;
                        if (v == null || v.Length == 0) continue;
                        Vector3 a = v[0];
                        return hinge.rotation * Quaternion.Inverse(Quaternion.Euler(a.x * 360f, a.y * 360f, a.z * 360f));
                    }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Hood] closed position of '" + hinge.name + "': " + e.Message); }
            return hinge.rotation;
        }

        /// <summary>Builds the engine model if it is not there yet (the first time the hood opens or something needs its pieces).</summary>
        public bool EnsureBuilt()
        {
            if (group != null) return true;
            if (hinge == null || root == null) return false;
            try
            {
                float t0 = Time.realtimeSinceStartup;
                Build(fLocal);
                group.SetActive(false);
                if (pendCond != null) Apply(pendCond, pendBat);
                if (pendLoose != null) SetLoose(pendLoose, true);
                pendCond = null; pendLoose = null;
                MelonLoader.MelonLogger.Msg("[Hood] '" + root.name + "': engine built (" + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0") + " ms)");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Hood] could not build the engine of '" + root.name + "': " + e.Message); }
            return group != null;
        }


        static Bounds Limits(Renderer[] rs)
        {
            Bounds b = new Bounds();
            bool first = true;
            foreach (Renderer r in rs)
            {
                if (r == null) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            if (first) b = new Bounds(Vector3.zero, Vector3.one);
            return b;
        }

        /// <summary>The box around some pieces, square with the vehicle whatever slope it stands on.</summary>
        static Bounds OwnLimits(Transform root, Renderer[] rs)
        {
            Bounds b = new Bounds();
            bool first = true;
            foreach (Renderer r in rs)
            {
                if (r == null) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                bool world = r.isPartOfStaticBatch || mf == null || mf.sharedMesh == null;      // merged by the game with other things: only its box in the world is its own
                Bounds q = world ? r.bounds : mf.sharedMesh.bounds;
                Vector3 c = q.center, e = q.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = new Vector3((i & 1) == 0 ? c.x + e.x : c.x - e.x, (i & 2) == 0 ? c.y + e.y : c.y - e.y, (i & 4) == 0 ? c.z + e.z : c.z - e.z);
                    p = root.InverseTransformPoint(world ? p : r.transform.TransformPoint(p));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            if (first) b = new Bounds(Vector3.up, Vector3.one);
            return b;
        }

        // ------------------------------------------------------------------ state

        static float ShowDistance { get { return Settings.LowResources() ? 15f : 30f; } }
        static int camFrame = -1;
        static Vector3 camPos;
        static bool camOk;

        static bool Near(Vector3 p)
        {
            if (camFrame != Time.frameCount)
            {
                camFrame = Time.frameCount;
                Camera c = Il2Cpp.GameManager.GetMainCamera();
                camOk = c != null;
                if (camOk) camPos = c.transform.position;
            }
            return !camOk || (p - camPos).sqrMagnitude < ShowDistance * ShowDistance;
        }

        /// <summary>Every frame: checks whether the game opened the hood and, if so, shows the engine (and hides the original).</summary>
        public void Update()
        {
            if (hinge == null || root == null) return;
            if (moving)
            {
                movingT += Time.deltaTime;
                if (movingT < 4f && door != null && door.m_Animating) return;
                rotClosedRel = Quaternion.Inverse(root.rotation) * Closed();
                moving = false;
            }
            Quaternion rel = Quaternion.Inverse(root.rotation) * hinge.rotation;
            float lift = Quaternion.Angle(rel, rotClosedRel);
            opened = lift > AngleOpen;
            bool seen = bus ? lift > Bus.EngineFromDeg : opened;      // the bus: as soon as its inner faces hide
            if (group == null && (!seen || !Near(root.position) || !EnsureBuilt())) return;

            // The engine model (hundreds of pieces) is only shown while you are near: with many open hoods around the map it made the game lag.
            bool show = seen && Near(root.position);
            if (group.activeSelf != show)
            {
                group.SetActive(show);
                foreach (GameObject g in engineOriginal) if (g != null) g.SetActive(!show);
            }
            if (show)
            {
                // Fine adjustments from Mod Options (engine height and size)
                Vector3 lp; float k;
                Place(out lp, out k);
                if (own != null || bus) CheckBay(lp, k);
                Vector3 shake = Vector3.zero;
                if (Animate)
                {
                    // engine running and the player outside: pulleys, fan and camshaft turn, the engine shakes a little on its mounts
                    Spin(Time.deltaTime);
                    float tt = Time.time;
                    shake = new Vector3(Mathf.Sin(tt * 53f) * 0.0007f, Mathf.Sin(tt * 61f + 1.3f) * 0.0005f, Mathf.Sin(tt * 47f + 2.1f) * 0.0003f);
                }
                // only touched when it changes: moving the group makes Unity update every piece under it
                if (Settings.Debug() && (lp.y != lastH || k != lastK))
                {
                    lastH = lp.y; lastK = k;
                    MelonLoader.MelonLogger.Msg("[Hood] '" + root.name + "' (" + (own != null ? own.name : bus ? "bus" : car ? "car" : "truck") + "): engine at " + lp.ToString("F3") + ", size " + k.ToString("F3"));
                }
                lp += shake;
                if (lp != shownPos) { shownPos = lp; group.transform.localPosition = lp; }
                if (k != shownK) { shownK = k; group.transform.localScale = new Vector3(k, k, k); }
                AnimateFasteners(Time.deltaTime);
            }
        }

        Vector3 shownPos = new Vector3(float.NaN, 0f, 0f);
        float shownK = float.NaN;

        /// <summary>Where the engine goes (in the vehicle's space) and its size, with what Mod Options says now.</summary>
        void Place(out Vector3 at, out float k)
        {
            if (own != null) { own.EngineAt(out at, out k); return; }
            Tuning t = Settings.Tune(bus ? VehKind.Bus : car ? VehKind.Car : VehKind.Truck);
            at = posLocal;
            at.y += t.engineHeight; at.z += t.engineForward;
            k = t.engineSize;
        }

        Vector3 builtAt; float builtK, staleT;
        /// <summary>The engine was built for another size or place than the one in Mod Options, and this one has things that depend on it, between the
        /// engine and the body (the V8's hoses, the bus's suspension): the mod makes another Hood.</summary>
        public bool Stale { get; private set; }
        void CheckBay(Vector3 at, float k)
        {
            bool same = Mathf.Abs(k - builtK) < 0.0005f && (at - builtAt).sqrMagnitude < 0.0000003f;
            staleT = same ? 0f : staleT + Time.unscaledDeltaTime;
            if (staleT > 0.35f) Stale = true;                 // not while a slider is being moved
        }

        /// <summary>Takes the engine model away (the hood of the vehicle stays): another Hood is going to make it again.</summary>
        public void Discard()
        {
            foreach (GameObject g in engineOriginal) if (g != null) g.SetActive(true);
            if (group != null) { group.transform.SetParent(null, false); UnityEngine.Object.Destroy(group); }
            group = null;
        }

        public Vector3 PointHood()
        {
            return partsHood != null && partsHood.Length > 0 ? Limits(partsHood).center : hinge.position;
        }

        public Vector3 PointEngine()
        {
            Vector3 at; float k;
            Place(out at, out k);
            return root.TransformPoint(at + new Vector3(0f, 0.25f, 0f));
        }

        /// <summary>Shows only what is installed. 'cond' &lt; 0 = the part is not there.</summary>
        public void Apply(float[] condition, bool battery)
        {
            if (group == null) { if (condition != null) { pendCond = (float[])condition.Clone(); pendBat = battery; } return; }
            for (int i = 0; i < Parts.Count; i++)
                if (pz[i] != null) pz[i].gameObject.SetActive(condition[i] >= 0f);
            if (batteryGO != null) batteryGO.SetActive(battery);
            if (boresGO != null) boresGO.SetActive(condition[Parts.Gasket] < 0f);
            if (studsGO != null) studsGO.SetActive(condition[Parts.Head] < 0f);
            if (rockersGO != null) rockersGO.SetActive(condition[Parts.Head] >= 0f && condition[Parts.Cap] < 0f);
            for (int i = 0; i < Parts.Count; i++)
                if (attachGO[i] != null) attachGO[i].SetActive(condition[i] >= 0f);
            for (int i = 0; i < Parts.Count; i++)
                if (condition[i] >= 0f) Wear(i, condition[i]);
        }

        // ------------------------------------------------------------------ visible wear

        static int ageLevel;                                            // used while a part is being built: ages the colors of its materials
        static readonly float[] LevelCond = { 1f, 0.75f, 0.45f, 0.18f };

        /// <summary>How worn a part looks: 0 new (85 % or more), 1 used, 2 worn, 3 ruined.</summary>
        public static int LevelOf(float cond) { return cond >= 0.85f ? 0 : cond >= 0.60f ? 1 : cond >= 0.35f ? 2 : 3; }

        // A new part is clean and slightly bright; as it wears, metal darkens and rusts, rubber and plastic dry out and turn dusty grey.
        static Color Aged(Color b, float cond)
        {
            float w = 1f - Mathf.Clamp01(cond);                            // 0 new .. 1 dead
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((w - 0.05f) / 0.80f));
            float lum = 0.3f * b.r + 0.59f * b.g + 0.11f * b.b;
            Color target = lum < 0.13f
                ? new Color(Mathf.Min(1f, b.r + 0.16f), Mathf.Min(1f, b.g + 0.15f), Mathf.Min(1f, b.b + 0.14f))                          // dried rubber / plastic
                : Color.Lerp(b * 0.45f, new Color(0.40f, 0.20f, 0.08f), 0.75f);                                                          // dirty, rusty metal
            Color c = Color.Lerp(b * (cond > 0.9f ? 1.08f : 1f), target, k * 0.92f);
            c.a = b.a;
            return c;
        }

        class Tinted { public Renderer r; public Color baseColor; }
        readonly List<Tinted>[] tinted = new List<Tinted>[Parts.Count];
        readonly float[] shownCond = Filled(Parts.Count, -5f);
        readonly int[] shownLevel = Filled(Parts.Count, -1);
        static T[] Filled<T>(int n, T x) { var a = new T[n]; for (int i = 0; i < n; i++) a[i] = x; return a; }
        readonly GameObject[] wearGroup = new GameObject[Parts.Count];
        static MaterialPropertyBlock propBlock;

        // Color through a property block (the shared materials of the engine are not touched) plus the oil / rust marks of the level.
        void Wear(int i, float cond)
        {
            try
            {
                if (pz[i] == null) return;
                if (tinted[i] == null)
                {
                    tinted[i] = new List<Tinted>();
                    foreach (Renderer r in pz[i].GetComponentsInChildren<Renderer>(true))
                    {
                        Material m = r.sharedMaterial;
                        if (m == null) continue;
                        tinted[i].Add(new Tinted { r = r, baseColor = m.color });
                    }
                }
                if (Mathf.Abs(shownCond[i] - cond) >= 0.01f)
                {
                    shownCond[i] = cond;
                    if (propBlock == null) propBlock = new MaterialPropertyBlock();
                    foreach (Tinted t in tinted[i])
                    {
                        if (t.r == null) continue;
                        Color c = Aged(t.baseColor, cond);
                        t.r.GetPropertyBlock(propBlock);
                        propBlock.SetColor("_Color", c);
                        t.r.SetPropertyBlock(propBlock);
                    }
                }
                int lv = Settings.LowResources() ? 0 : LevelOf(cond);           // low-resource mode: no oil and rust marks
                if (lv != shownLevel[i])
                {
                    shownLevel[i] = lv;
                    if (wearGroup[i] != null) UnityEngine.Object.Destroy(wearGroup[i]);
                    wearGroup[i] = lv > 0 ? Weather(pz[i], i, lv) : null;
                }
            }
            catch (Exception e)
            {
                if (!wearFailed) { wearFailed = true; MelonLoader.MelonLogger.Warning("[Hood] visible wear unavailable: " + e.Message); }
            }
        }
        static bool wearFailed;

        struct Spot { public Vector3 p, n; public float size; }

        /// <summary>Oil stains, rust patches and drips glued to the part's own surfaces (flat discs lying on faces that look up, thin streaks on the sides).
        /// The more worn the part, the more of them. The marks are always the same for the same part and level.</summary>
        static GameObject Weather(Transform root, int type, int level)
        {
            int saved = ageLevel;
            ageLevel = 0;
            var grp = new GameObject("WV_Wear");
            grp.transform.SetParent(root, false);
            try
            {
                var tops = new List<Spot>();
                var sides = new List<Spot>();
                var rnd = new System.Random(type * 7919 + level * 104729 + 17);
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || mf.transform.IsChildOf(grp.transform)) continue;
                    Mesh me = mf.sharedMesh;
                    Vector3[] v; int[] tr;
                    try { v = me.vertices; tr = me.triangles; }
                    catch (Exception) { continue; }                      // a mesh that cannot be read is skipped
                    if (v == null || tr == null) continue;
                    Matrix4x4 m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    int nt = tr.Length / 3;
                    int step = Mathf.Max(1, nt / 2500);
                    for (int ti = rnd.Next(step); ti < nt; ti += step)
                    {
                        Vector3 a = m.MultiplyPoint3x4(v[tr[ti * 3]]), b = m.MultiplyPoint3x4(v[tr[ti * 3 + 1]]), c = m.MultiplyPoint3x4(v[tr[ti * 3 + 2]]);
                        Vector3 cr = Vector3.Cross(b - a, c - a);
                        float area = cr.magnitude * 0.5f;
                        if (area < 0.00012f) continue;
                        Vector3 n = cr.normalized;
                        var sp = new Spot { p = (a + b + c) / 3f, n = n, size = Mathf.Clamp(Mathf.Sqrt(area) * 0.9f, 0.012f, 0.050f) };
                        if (n.y > 0.7f) tops.Add(sp);
                        else if (Mathf.Abs(n.y) < 0.3f) sides.Add(sp);
                    }
                }
                int oil = level == 1 ? 2 : level == 2 ? 4 : 7;
                int rust = level == 1 ? 1 : level == 2 ? 5 : 9;
                int drips = level == 1 ? 0 : level == 2 ? 2 : 5;
                Color oilC = new Color(0.035f, 0.030f, 0.025f);
                for (int i = 0; i < oil && tops.Count > 0; i++)
                {
                    Spot sp = tops[rnd.Next(tops.Count)];
                    Disc(grp.transform, sp, sp.size * (0.8f + (float)rnd.NextDouble() * 0.5f), 0.0009f, oilC);
                    if (level >= 2) Disc(grp.transform, new Spot { p = sp.p + new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f) * sp.size * 0.8f, n = sp.n, size = sp.size }, sp.size * 0.45f, 0.0011f, oilC);
                }
                for (int i = 0; i < rust && (tops.Count + sides.Count) > 0; i++)
                {
                    List<Spot> src = (sides.Count > 0 && (tops.Count == 0 || rnd.Next(3) == 0)) ? sides : tops;
                    Spot sp = src[rnd.Next(src.Count)];
                    float d = sp.size * (0.6f + (float)rnd.NextDouble() * 0.6f);
                    Disc(grp.transform, sp, d, 0.0010f, new Color(0.27f, 0.12f, 0.05f));
                    Disc(grp.transform, sp, d * 0.70f, 0.0013f, new Color(0.45f, 0.21f, 0.08f));
                    Disc(grp.transform, sp, d * 0.32f, 0.0016f, new Color(0.58f, 0.30f, 0.11f));
                }
                for (int i = 0; i < drips && sides.Count > 0; i++)
                {
                    Spot sp = sides[rnd.Next(sides.Count)];
                    float len = 0.035f + (float)rnd.NextDouble() * 0.05f;
                    GameObject st = Shape(grp.transform, PrimitiveType.Cube, "Goteo", sp.p + sp.n * 0.0012f + new Vector3(0f, -len * 0.5f, 0f), new Vector3(0.005f, len, 0.0016f), oilC);
                    st.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, sp.n);
                }
            }
            catch (Exception e)
            {
                MelonLoader.MelonLogger.Warning("[Hood] wear marks of part " + type + ": " + e.Message);
            }
            finally { ageLevel = saved; }
            MergeAll(grp.transform);
            return grp;
        }

        // flat disc lying on a surface, slightly sunk into it so it cannot float
        static void Disc(Transform parent, Spot sp, float diameter, float thickness, Color c)
        {
            GameObject o = Shape(parent, PrimitiveType.Cylinder, "Mancha", sp.p + sp.n * (thickness * 0.5f), new Vector3(diameter, thickness * 0.5f, diameter), c);
            o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, sp.n);
        }

        // ------------------------------------------------------------------ colors

        static readonly Color black = new Color(0.07f, 0.07f, 0.08f);
        static Color block = new Color(0.17f, 0.18f, 0.19f);
        static Color headC = new Color(0.24f, 0.25f, 0.26f);
        static readonly Color silver = new Color(0.55f, 0.56f, 0.58f);
        static readonly Color aluminum = new Color(0.40f, 0.41f, 0.43f);
        static readonly Color rust = new Color(0.34f, 0.20f, 0.12f);
        static readonly Color blue = new Color(0.10f, 0.22f, 0.52f);
        static readonly Color rubber = new Color(0.05f, 0.05f, 0.05f);
        static readonly Color copper = new Color(0.60f, 0.35f, 0.15f);
        static readonly Color red = new Color(0.55f, 0.06f, 0.06f);
        static Color alum = new Color(0.56f, 0.57f, 0.59f);         // cast aluminum (cylinder head)
        static readonly Color iron = new Color(0.14f, 0.14f, 0.15f);       // dark cast iron
        static readonly Color rust2 = new Color(0.27f, 0.17f, 0.12f);       // rustier casting
        static readonly Color plastLight = new Color(0.80f, 0.79f, 0.72f);   // light plastic of the fan

        // ------------------------------------------------------------------ the engine

        void Build(Vector3 frontLocal)
        {
            Place(out builtAt, out builtK);
            if (own != null) { posLocal = builtAt; V8Space(own.bay, builtAt, builtK); }
            group = new GameObject("WV_Engine");
            group.transform.SetParent(root, false);
            group.transform.localPosition = posLocal;
            group.transform.localRotation = Quaternion.LookRotation(frontLocal.sqrMagnitude > 0.001f ? frontLocal : Vector3.forward, Vector3.up);
            Transform g = group.transform;

            KX = WidthCore;
            lowDetail = Settings.LowResources();
            bool six = Bus.Is(root);                // the prison bus: inline 6 with a turbo
            NC = six ? 6 : 4; ZK = six ? 1.5f : 1f; mapRoot = g; mapOff = false; Diesel(six); making = Kind;
            wallZ = six ? (BusWallZ - builtAt.z) / builtK : float.NaN;
            try
            {
            if (v8) { KX = 1f; V8Build(g); }
            else if (stroke) { KX = 1f; StrokeBuild(g); }
            else if (l6) { KX = 1f; SixBuild(g); }
            else
            {
            Locked(g);
            Details(g);
            MoreDetails(g);
            ExtraDetails(g);
            if (six) BusSuspension(g);
            Firewall(g);
            TimingLocked(g);
            if (six) CabClear(g);
            for (int i = 0; i < Parts.Count; i++)
            {
                var t = new GameObject(Parts.Names[i]).transform;
                t.SetParent(g, false);
                pz[i] = t;
            }
            Gasket(pz[Parts.Gasket]);
            Head(pz[Parts.Head], false);
            Cap(pz[Parts.Cap]);
            if (six) { Injectors(pz[Parts.SparkPlugs], false); InjectionLines(pz[Parts.Cables]); GlowPlugs(pz[Parts.GlowPlugs]); }
            else { SparkPlugs(pz[Parts.SparkPlugs]); Cables(pz[Parts.Cables], false); }
            Alternator(pz[Parts.Alternator], false);
            Camshaft(pz[Parts.Camshaft]);
            TimingBelt(pz[Parts.TimingBelt], false);
            TimingCover(pz[Parts.TimingCover]);
            AccBelt(pz[Parts.AccBelt]);
            AcCompressor(pz[Parts.AcCompressor]);
            Starter(pz[Parts.Starter]);
            Fan(pz[Parts.Fan]);
            if (six) Turbo(pz[Parts.Turbo], false);
            Internal(g);
            }
            }
            catch (Exception) { wallZ = float.NaN; making = Parts.Four; vp = null; vBay = null; throw; }
            finally { KX = 1f; }
            try
            {
                if (own == null || !own.noBattery) Battery(g);
                Attachments(g);
                try { BuildFasteners(); }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Inspect] could not prepare the engine bolts: " + e.Message); }
            }
            finally { NC = 4; ZK = 1f; mapRoot = null; mapOff = false; Diesel(false); wallZ = float.NaN; making = Parts.Four; vp = null; vBay = null; }
            try { GatherSpinners(); }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Hood] engine animation: " + e.Message); }
            try { BakeAll(); }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Hood] could not merge the engine meshes: " + e.Message); }
            finally { lowDetail = false; }
        }


        // ---- what cannot be removed (inline-4 engine: narrow, long iron block, exhaust on the right, intake on the left)
        static void Locked(Transform g)
        {
            if (!diesel) Cube(g, "Piso", new Vector3(0f, 0.01f, -0.06f), new Vector3(1.6f, 0.02f, 1.42f), new Color(0.06f, 0.06f, 0.07f));

            // stamped sheet-metal oil pan with flange and plug
            RCube(g, "Carter", new Vector3(0f, 0.10f, -0.02f), new Vector3(0.34f, 0.10f, 0.52f), black);
            Cyl(g, "CarterBajo", new Vector3(0f, 0.07f, -0.02f), 0.30f, 0.50f, 'z', black);
            RCube(g, "BridaCarter", new Vector3(0f, 0.155f, 0f), new Vector3(0.44f, 0.02f, 0.60f), iron);
            Cyl(g, "TaponCarter", new Vector3(0f, 0.012f, -0.10f), 0.04f, 0.03f, 'y', silver);
            for (int i = 0; i < 8; i++)
            {
                Stud(g, "PernoCarter", new Vector3(0.21f, 0.168f, -0.27f + i * 0.077f), 0.02f, 0.016f, 'y', silver);
                Stud(g, "PernoCarter", new Vector3(-0.21f, 0.168f, -0.27f + i * 0.077f), 0.02f, 0.016f, 'y', silver);
            }

            // iron block: flat side faces with vertical ribs, water plugs and bosses
            RCube(g, "Bloque", new Vector3(0f, 0.28f, 0f), new Vector3(0.39f, 0.24f, 0.60f), block);
            RCube(g, "FaldaBloque", new Vector3(0f, 0.185f, 0f), new Vector3(0.43f, 0.05f, 0.62f), block);
            RCube(g, "CubiertaSuperior", new Vector3(0f, 0.3965f, 0f), new Vector3(0.42f, 0.007f, 0.62f), iron);
            foreach (float sx in new[] { -1f, 1f })
            {
                for (int i = 0; i <= NC; i++)
                    RCube(g, "NervioBloque", new Vector3(sx * 0.203f, 0.285f, Zs(i)), new Vector3(0.016f, 0.21f, 0.022f), iron);
                for (int i = 0; i < NC; i++)
                    Cyl(g, "TaponAgua", new Vector3(sx * 0.208f, 0.33f, Zc(i)), 0.045f, 0.014f, 'x', rust2);
                RCube(g, "RefuerzoInferior", new Vector3(sx * 0.206f, 0.215f, 0f), new Vector3(0.014f, 0.035f, 0.56f), iron);
            }
            Cyl(g, "SensorPresion", new Vector3(0.215f, 0.25f, -0.05f), 0.025f, 0.04f, 'x', silver);

            // bell housing (round block flange with the starter notch)
            Rev(g, "BridaTrasera", Profile(0f, 0f, 0.205f, 0f, 0.205f, 0.030f, 0.190f, 0.036f, 0.190f, 0.090f, 0f, 0.090f), 40, new Vector3(0f, 0.30f, -0.345f), 'z', iron);
            Cyl(g, "CuelloCampana", new Vector3(0f, 0.30f, -0.3675f), 0.39f, 0.046f, 'z', headC);   // closes the gap between the block flange and the bell housing
            Cyl(g, "Campana", new Vector3(0f, 0.30f, -0.45f), 0.38f, 0.12f, 'z', headC);
            Cyl(g, "BridaCampana", new Vector3(0f, 0.30f, -0.51f), 0.42f, 0.02f, 'z', aluminum);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                Stud(g, "PernoCampana", new Vector3(Mathf.Cos(a) * 0.195f, 0.30f + Mathf.Sin(a) * 0.195f, -0.335f), 0.022f, 0.02f, 'z', silver);
            }
            RCube(g, "MuescaArranque", new Vector3(-0.255f, 0.15f, -0.385f), new Vector3(0.10f, 0.10f, 0.08f), iron);

            // crankshaft pulley with damper (the timing cover, the belts and the A/C compressor are parts: see HoodTiming.cs),
            // water pump (its shaft comes out between the two runs of the timing belt) and clutch fan
            Rev(g, "CrankPulley", Profile(0f, 0f, 0.088f, 0f, 0.088f, 0.012f, 0.078f, 0.014f, 0.088f, 0.016f, 0.088f, 0.024f, 0.078f, 0.026f, 0.088f, 0.028f, 0.088f, 0.040f, 0f, 0.040f), 40, new Vector3(0f, 0.20f, 0.345f), 'z', black);
            Rev(g, "CrankDamper", Profile(0f, 0f, 0.068f, 0f, 0.068f, 0.014f, 0f, 0.014f), 32, new Vector3(0f, 0.20f, 0.382f), 'z', silver);
            Stud(g, "TornilloPolea", new Vector3(0f, 0.20f, 0.405f), 0.034f, 0.02f, 'z', silver);
            RCube(g, "MarcaDistribucion", new Vector3(0f, 0.288f, 0.37f), new Vector3(0.008f, 0.014f, 0.006f), new Color(0.9f, 0.9f, 0.8f));
            Cyl(g, "BombaAgua", new Vector3(0f, 0.43f, 0.330f), 0.060f, 0.056f, 'z', aluminum);
            Rev(g, "PoleaAgua", Profile(0f, 0f, 0.060f, 0f, 0.060f, 0.006f, 0.052f, 0.008f, 0.060f, 0.010f, 0.060f, 0.022f, 0f, 0.022f), 28, new Vector3(0f, 0.43f, 0.358f), 'z', black);
            Rev(g, "Embrague", Profile(0f, 0f, 0.052f, 0f, 0.052f, 0.040f, 0.040f, 0.050f, 0f, 0.050f), 28, new Vector3(0f, 0.43f, 0.386f), 'z', new Color(0.12f, 0.12f, 0.13f));
            ObjMesh(g, "EspiralEmbrague", Geo.Torus(0.026f, 0.004f, 24, 6), new Vector3(0f, 0.43f, 0.438f), RotAxis('z'), silver);
            ObjMesh(g, "EspiralEmbrague2", Geo.Torus(0.014f, 0.003f, 20, 6), new Vector3(0f, 0.43f, 0.438f), RotAxis('z'), silver);

            KX = 1f;   // fan and radiator: full width
            // the fan itself is a part (HoodTiming.cs); its shroud stays: a ring around it with four arms to the radiator tanks
            FanShroud(g);

            // radiator: core, fins, tanks, cap
            Cube(g, "Radiador", new Vector3(0f, 0.36f, 0.60f), new Vector3(0.74f, 0.50f, 0.07f), new Color(0.09f, 0.09f, 0.10f));
            for (int i = 0; i < 18; i++)
                Cube(g, "AletaRadiador", new Vector3(-0.34f + i * 0.04f, 0.36f, 0.638f), new Vector3(0.008f, 0.48f, 0.006f), new Color(0.26f, 0.26f, 0.27f));
            Cube(g, "DepositoIzq", new Vector3(-0.39f, 0.36f, 0.60f), new Vector3(0.06f, 0.54f, 0.10f), black);
            Cube(g, "DepositoDer", new Vector3(0.39f, 0.36f, 0.60f), new Vector3(0.06f, 0.54f, 0.10f), black);
            Cyl(g, "TaponRadiador", new Vector3(0.30f, 0.64f, 0.60f), 0.055f, 0.04f, 'y', silver);
            Cyl(g, "CuelloRadiador", new Vector3(0.30f, 0.62f, 0.60f), 0.04f, 0.04f, 'y', black);
            // upper hose to the thermostat (left side of the cylinder head), lower hose under the belts to the water pump inlet
            TubeO(g, "MangueraSuperior", new[] { new Vector3(-0.39f, 0.58f, 0.58f), new Vector3(-0.31f, 0.58f, 0.47f), new Vector3(-0.20f, 0.555f, 0.385f), new Vector3(-0.175f, 0.546f, 0.338f) }, 0.024f, rubber);
            TubeO(g, "MangueraInferior", new[] { new Vector3(0.39f, 0.16f, 0.58f), new Vector3(0.24f, 0.06f, 0.48f), new Vector3(0.12f, 0.05f, 0.36f), new Vector3(0.10f, 0.09f, 0.31f) }, 0.026f, rubber);
            // hose clamps: thin bands around the hose ends (not discs)
            ObjMesh(g, "AbrazaderaManguera", Geo.Torus(0.0255f, 0.0035f, 24, 6), new Vector3(-0.378f, 0.58f, 0.5635f), Quaternion.LookRotation(new Vector3(0.08f, 0f, -0.11f)) * RotAxis('z'), silver);
            ObjMesh(g, "AbrazaderaManguera", Geo.Torus(0.0255f, 0.0035f, 24, 6), new Vector3(-0.178f, 0.547f, 0.345f), Quaternion.LookRotation(new Vector3(-0.025f, 0.009f, 0.047f)) * RotAxis('z'), silver);
            KX = WidthCore;

            // filters, starter, brake booster, engine mounts
            Cyl(g, "FiltroAceite", new Vector3(0.26f, 0.15f, 0.12f), 0.085f, 0.13f, 'y', blue);
            Cyl(g, "BaseFiltroAceite", new Vector3(0.26f, 0.08f, 0.12f), 0.10f, 0.02f, 'y', aluminum);
            Cyl(g, "FiltroCombustible", new Vector3(-0.46f, 0.28f, -0.10f), 0.07f, 0.16f, 'y', new Color(0.55f, 0.55f, 0.50f));
            RCube(g, "SoporteFiltroComb", new Vector3(-0.46f, 0.20f, -0.10f), new Vector3(0.09f, 0.03f, 0.09f), black);
            Cyl(g, "ServoFreno", new Vector3(-0.30f, 0.52f, -0.62f), 0.22f, 0.12f, 'z', black);
            Cyl(g, "CilindroMaestro", new Vector3(-0.30f, 0.52f, -0.53f), 0.05f, 0.12f, 'z', silver);
            Cube(g, "DepositoFreno", new Vector3(-0.30f, 0.575f, -0.51f), new Vector3(0.06f, 0.05f, 0.09f), new Color(0.70f, 0.68f, 0.55f));
            foreach (float sx in new[] { -1f, 1f })
            {
                Cube(g, "ApoyoMotor", new Vector3(sx * 0.28f, 0.17f, 0f), new Vector3(0.10f, 0.06f, 0.14f), rubber);
                Cube(g, "SoporteApoyo", new Vector3(sx * 0.37f, 0.13f, 0f), new Vector3(0.12f, 0.03f, 0.14f), block);
            }
            // oil dipstick
            Cable(g, new Vector3(0.22f, 0.24f, 0.18f), new Vector3(0.22f, 0.50f, 0.18f), 0.004f, new Color(0.7f, 0.6f, 0.2f));
            ObjMesh(g, "AroVarilla", Geo.Torus(0.011f, 0.0025f, 16, 6), new Vector3(0.22f, 0.52f, 0.18f), RotAxis('x'), new Color(0.9f, 0.75f, 0.2f));   // the dipstick handle: a ring standing up
            Cyl(g, "TuboVarilla", new Vector3(0.22f, 0.36f, 0.18f), 0.014f, 0.30f, 'y', silver);

            // air filter box (on the left) with airflow meter and air intake
            RCube(g, "CajaFiltroAire", new Vector3(-0.54f, 0.58f, -0.14f), new Vector3(0.22f, 0.16f, 0.36f), new Color(0.07f, 0.07f, 0.08f));
            RCube(g, "TapaFiltroAire", new Vector3(-0.54f, 0.668f, -0.14f), new Vector3(0.235f, 0.022f, 0.375f), iron);
            foreach (float sx in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                    Cyl(g, "BrocheFiltroAire", new Vector3(-0.54f + sx * 0.108f, 0.655f, -0.26f + i * 0.12f), 0.018f, 0.02f, 'y', silver);
            RCube(g, "MedidorCaudal", new Vector3(-0.54f, 0.58f, -0.355f), new Vector3(0.14f, 0.13f, 0.08f), iron);
            RCube(g, "ConectorMedidor", new Vector3(-0.45f, 0.61f, -0.355f), new Vector3(0.03f, 0.05f, 0.05f), black);
            TubeO(g, "TomaAire", new[] { new Vector3(-0.54f, 0.58f, 0.04f), new Vector3(-0.56f, 0.60f, 0.22f), new Vector3(-0.50f, 0.60f, 0.42f) }, 0.045f, rubber);

            if (diesel) { DieselLocked(g); return; }
            // distributor on the rear of the cylinder head, and coil
            Cyl(g, "CuerpoDistribuidor", new Vector3(0.12f, 0.505f, -0.355f), 0.065f, 0.10f, 'y', aluminum);
            Cyl(g, "BaseDistribuidor", new Vector3(0.12f, 0.45f, -0.345f), 0.085f, 0.03f, 'z', aluminum);
            Cyl(g, "CapsulaVacio", new Vector3(0.19f, 0.50f, -0.37f), 0.035f, 0.07f, 'z', silver);
            Cyl(g, "Bobina", new Vector3(0.03f, 0.58f, -0.40f), 0.05f, 0.10f, 'y', new Color(0.05f, 0.05f, 0.06f));
            Cyl(g, "TorreBobina", new Vector3(0.03f, 0.64f, -0.40f), 0.022f, 0.025f, 'y', new Color(0.10f, 0.10f, 0.11f));
            RCube(g, "SoporteBobina", new Vector3(0.03f, 0.53f, -0.40f), new Vector3(0.07f, 0.014f, 0.07f), iron);
        }

        // ---- more engine bay: A/C compressor and lines, catalytic converter with oxygen sensor, strut towers, brake lines
        static void ExtraDetails(Transform g)
        {
            float kx0 = KX;
            Color connector = new Color(0.07f, 0.07f, 0.08f);
            Color steel = new Color(0.28f, 0.28f, 0.30f);
            try
            {
                KX = WidthCore;
                if (diesel)
                {
                    // the bus: no A/C. The air line from the brake compressor's outlet (real x 0.379, y 0.212, z 0.255) back to the tanks
                    Color braid = new Color(0.44f, 0.45f, 0.47f);
                    TubeO(g, "LineaAireCompresor", new[] { new Vector3(0.379f / WidthCore, 0.214f, 0.255f), new Vector3(0.52f, 0.25f, 0.20f), new Vector3(0.60f, 0.26f, 0.04f), new Vector3(0.62f, 0.30f, -0.40f), new Vector3(0.58f, 0.45f, -0.69f) }, 0.010f, braid);
                    for (int i = 0; i < 3; i++)
                        Cyl(g, "AbrazaderaLineaAire", new Vector3(0.61f, 0.285f, -0.05f - i * 0.15f), 0.024f, 0.012f, 'y', black);
                }
                else
                {
                // receiver-drier and the A/C lines (the compressor itself is a part, see HoodTiming.cs: the lines end in
                // fittings on its rear head, at (0.24..0.28, 0.20, 0.25) in real engine space)
                Cyl(g, "SecadorAC", new Vector3(0.47f, 0.24f, 0.56f), 0.055f, 0.18f, 'y', silver);
                Cyl(g, "TapaSecador", new Vector3(0.47f, 0.335f, 0.56f), 0.040f, 0.014f, 'y', black);
                Cyl(g, "BridaSecador", new Vector3(0.47f, 0.145f, 0.56f), 0.062f, 0.010f, 'y', aluminum);
                TubeO(g, "LineaACAlta", new[] { new Vector3(0.31f, 0.228f, 0.25f), new Vector3(0.36f, 0.26f, 0.34f), new Vector3(0.44f, 0.20f, 0.48f), new Vector3(0.47f, 0.145f, 0.56f) }, 0.008f, aluminum);
                TubeO(g, "LineaACBaja", new[] { new Vector3(0.36f, 0.228f, 0.25f), new Vector3(0.44f, 0.27f, 0.18f), new Vector3(0.60f, 0.26f, 0.04f), new Vector3(0.62f, 0.30f, -0.40f), new Vector3(0.58f, 0.45f, -0.69f) }, 0.009f, aluminum);
                TubeO(g, "LineaSecador", new[] { new Vector3(0.47f, 0.34f, 0.56f), new Vector3(0.50f, 0.36f, 0.48f), new Vector3(0.60f, 0.30f, 0.30f), new Vector3(0.60f, 0.27f, 0.10f) }, 0.006f, aluminum);
                for (int i = 0; i < 3; i++)
                    Cyl(g, "AbrazaderaLineaAC", new Vector3(0.61f, 0.285f, -0.05f - i * 0.15f), 0.022f, 0.012f, 'y', black);
                }

                // catalytic converter with flanges and the oxygen sensor on the exhaust pipe
                Cyl(g, "Catalizador", new Vector3(0.35f, 0.105f, -0.43f), 0.115f, 0.30f, 'z', steel);
                Cyl(g, "CatalizadorBorde", new Vector3(0.35f, 0.105f, -0.28f), 0.100f, 0.014f, 'z', iron);
                Cyl(g, "CatalizadorBorde", new Vector3(0.35f, 0.105f, -0.58f), 0.100f, 0.014f, 'z', iron);
                for (int i = 0; i < 3; i++)
                    Cyl(g, "AroCatalizador", new Vector3(0.35f, 0.105f, -0.50f + i * 0.07f), 0.120f, 0.008f, 'z', new Color(0.20f, 0.20f, 0.21f));
                Stud(g, "SondaO2Tuerca", new Vector3(0.342f, 0.250f, -0.17f), 0.026f, 0.014f, 'y', silver);
                Cyl(g, "SondaO2", new Vector3(0.342f, 0.285f, -0.17f), 0.020f, 0.050f, 'y', silver);
                TubeO(g, "CableSondaO2", new[] { new Vector3(0.342f, 0.31f, -0.17f), new Vector3(0.30f, 0.40f, -0.20f), new Vector3(0.16f, 0.46f, -0.32f), new Vector3(0.12f, 0.50f, -0.40f) }, 0.004f, rubber);
                RCube(g, "FichaSondaO2", new Vector3(0.12f, 0.50f, -0.41f), new Vector3(0.024f, 0.020f, 0.030f), connector);

                // brake lines from the master cylinder
                TubeO(g, "FrenoLinea1", new[] { new Vector3(-0.33f, 0.50f, -0.53f), new Vector3(-0.48f, 0.47f, -0.50f), new Vector3(-0.60f, 0.40f, -0.35f), new Vector3(-0.66f, 0.26f, -0.20f) }, 0.004f, silver);
                TubeO(g, "FrenoLinea2", new[] { new Vector3(-0.27f, 0.50f, -0.54f), new Vector3(-0.10f, 0.46f, -0.60f), new Vector3(0.05f, 0.40f, -0.67f) }, 0.004f, silver);
                Cyl(g, "UnionFreno", new Vector3(-0.48f, 0.47f, -0.50f), 0.014f, 0.020f, 'x', copper);

                // strut towers (the car's inner fenders), with plate and three nuts. The bus has none: leaf springs on its axle (BusSuspension)
                KX = 1f;
                if (!diesel) foreach (float sx in new[] { -1f, 1f })
                {
                    Vector3 tw = new Vector3(sx * 0.72f, 0.50f, sx < 0f ? 0.16f : -0.05f);
                    Cyl(g, "TorreAmortiguador", tw, 0.15f, 0.30f, 'y', new Color(0.08f, 0.08f, 0.09f));
                    Cyl(g, "PlacaTorre", new Vector3(tw.x, 0.655f, tw.z), 0.17f, 0.014f, 'y', new Color(0.12f, 0.12f, 0.13f));
                    Cyl(g, "VastagoTorre", new Vector3(tw.x, 0.680f, tw.z), 0.026f, 0.040f, 'y', silver);
                    for (int i = 0; i < 3; i++)
                    {
                        float an = i * Mathf.PI * 2f / 3f + (sx < 0f ? 0.4f : 1.2f);
                        Stud(g, "TuercaTorre", new Vector3(tw.x + Mathf.Cos(an) * 0.055f, 0.669f, tw.z + Mathf.Sin(an) * 0.055f), 0.020f, 0.012f, 'y', silver);
                    }
                    RCube(g, "RefuerzoTorre", new Vector3(sx * 0.77f, 0.30f, tw.z), new Vector3(0.05f, 0.30f, 0.12f), new Color(0.08f, 0.08f, 0.09f));
                }
            }
            finally { KX = kx0; }
        }

        /// <summary>The bus's front suspension (BusSuspension.cs). It is given in the bus's space, whatever the height and size of the engine: it
        /// has to meet the axle and the bumper of the game's model.</summary>
        void BusSuspension(Transform g)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                float k = builtK;
                Vector3 at = builtAt;                   // as Update places the group
                Quaternion back = Quaternion.Inverse(g.localRotation);
                var h = new GameObject("SuspensionBus").transform;
                h.SetParent(g, false);
                h.localRotation = back;
                h.localPosition = back * -at / k;
                h.localScale = Vector3.one / k;

                Color[] colors = { new Color(0.085f, 0.085f, 0.09f), new Color(0.23f, 0.17f, 0.13f), new Color(0.30f, 0.29f, 0.28f), rubber, new Color(0.36f, 0.25f, 0.07f) };
                foreach (BusSuspensionShapes.Piece p in BusSuspensionShapes.All())
                {
                    Vector3 a = new Vector3(p.ax, p.ay, p.az), b = new Vector3(p.bx, p.by, p.bz);
                    Color c = colors[p.color];
                    if (p.box)
                    {
                        float r = Mathf.Min(0.004f, Mathf.Min(b.x, Mathf.Min(b.y, b.z)) * 0.3f);
                        ObjMeshRaw(h, p.name, Geo.Box(b, r, 1), a, Quaternion.Euler(p.pitch, 0f, 0f), c);
                        continue;
                    }
                    Vector3 d = b - a;
                    ObjMeshRaw(h, p.name, Geo.Prism(p.sides > 0 ? p.sides : Sides(16), p.r, d.magnitude, p.r * 0.12f), (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), c);
                }
                BusFirewall(h);
            }
            finally { KX = kx0; }
        }

        const float BusWallZ = 4.661f;                 // face of the panel, in the bus's space (the cab's front wall is at 4.653, its inner wall at 4.619)
        static float wallZ = float.NaN;                // the same in engine space, while the bus's engine is being built: nothing goes past it into the cab

        /// <summary>The opening of the cab's front wall (x ±0.878, y 1.101..1.663), closed by a panel of its size. It was a sheet of 2.2 x 1.4 m
        /// half a metre inside the cab, seen from the seats with the hood open (the user).</summary>
        static void BusFirewall(Transform h)
        {
            Color sheet = new Color(0.10f, 0.11f, 0.12f), pad = new Color(0.045f, 0.045f, 0.05f), rib = new Color(0.14f, 0.14f, 0.15f);
            ObjMeshRaw(h, "ParedFuego", Geo.Box(new Vector3(1.780f, 0.588f, 0.008f), 0.002f, 1), new Vector3(0f, 1.382f, BusWallZ - 0.004f), Quaternion.identity, sheet);
            ObjMeshRaw(h, "AislanteCentral", Geo.Box(new Vector3(1.60f, 0.44f, 0.006f), 0.002f, 1), new Vector3(0f, 1.382f, BusWallZ + 0.002f), Quaternion.identity, pad);
            for (int i = 0; i < 4; i++)
                ObjMeshRaw(h, "NervioParedV", Geo.Box(new Vector3(0.028f, 0.50f, 0.012f), 0.003f, 1), new Vector3(-0.66f + i * 0.44f, 1.382f, BusWallZ + 0.003f), Quaternion.identity, rib);
            Mesh bolt = Geo.Prism(6, 0.010f, 0.010f, 0.001f);
            for (int i = 0; i < 5; i++)
                foreach (float y in new[] { 1.110f, 1.654f })
                    ObjMeshRaw(h, "PernoPared", bolt, new Vector3(-0.86f + i * 0.43f, y, BusWallZ + 0.004f), RotAxis('z'), silver);
            foreach (float s in new[] { -1f, 1f })
                ObjMeshRaw(h, "PernoPared", bolt, new Vector3(s * 0.86f, 1.382f, BusWallZ + 0.004f), RotAxis('z'), silver);
        }

        /// <summary>The bus: the pieces of the engine that end up whole behind the cab's wall (gearbox, brake servo...) are taken away.</summary>
        static void CabClear(Transform g)
        {
            var gone = new List<GameObject>();
            Matrix4x4 toG = g.worldToLocalMatrix;
            for (int i = 0; i < g.childCount; i++)
            {
                Transform t = g.GetChild(i);
                MeshFilter mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                Matrix4x4 m = toG * t.localToWorldMatrix;
                float front = float.MinValue;
                for (int c = 0; c < 8; c++)
                    front = Mathf.Max(front, m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f))).z);
                if (front <= wallZ + 0.003f) gone.Add(t.gameObject);
            }
            foreach (GameObject o in gone) UnityEngine.Object.DestroyImmediate(o);
        }

        /// <summary>A hose or cable against the cab's wall of the bus: the end that goes through it is cut at the wall; one that only passes
        /// behind it and comes back runs along it. null = it is all behind.</summary>
        static Vector3[] AtWall(Vector3[] q, float radius)
        {
            if (float.IsNaN(wallZ) || q.Length < 2) return q;
            bool first = q[0].z >= wallZ, last = q[q.Length - 1].z >= wallZ;
            if (first && last)
            {
                for (int i = 0; i < q.Length; i++) q[i].z = Mathf.Max(q[i].z, wallZ + radius);
                return q;
            }
            if (!first && !last) return null;
            var l = new List<Vector3>();
            int n = q.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = first ? q[i] : q[n - 1 - i];                       // from the end that is on this side
                if (p.z >= wallZ) { l.Add(p); continue; }
                Vector3 a = l[l.Count - 1];
                p = Vector3.Lerp(a, p, (a.z - wallZ) / (a.z - p.z));
                if ((p - a).sqrMagnitude > 0.000025f) l.Add(p);
                break;
            }
            return l.Count < 2 ? null : l.ToArray();
        }

        // ---- firewall (the back of the engine bay, which would otherwise show the cabin), gearbox and accessories
        static void Firewall(Transform g)
        {
            float kx0 = KX;
            KX = 1f;
            Color sheet = new Color(0.10f, 0.11f, 0.12f);
            Color insulator = new Color(0.045f, 0.045f, 0.05f);
            Color pl = new Color(0.14f, 0.14f, 0.15f);
            // (the bus's cab has its own wall with an opening: BusFirewall closes just that)
            if (!diesel)
            {
                // main sheet covering the full width and height of the opening, with the upper step (covers the window frame)
                Cube(g, "ParedFuego", new Vector3(0f, 0.52f, -0.725f), new Vector3(1.64f, 1.06f, 0.03f), sheet);
                // insulating pad, stamping ribs and sealant bead
                RCube(g, "AislanteCentral", new Vector3(-0.05f, 0.50f, -0.705f), new Vector3(1.10f, 0.70f, 0.014f), insulator);
                for (int i = 0; i < 3; i++)
                    RCube(g, "NervioPared", new Vector3(0f, 0.20f + i * 0.34f, -0.708f), new Vector3(1.55f, 0.022f, 0.012f), pl);
                for (int i = 0; i < 4; i++)
                    RCube(g, "NervioParedV", new Vector3(-0.60f + i * 0.40f, 0.50f, -0.708f), new Vector3(0.022f, 0.90f, 0.012f), pl);
                // windshield wiper: motor and shaft
                Cyl(g, "MotorLimpia", new Vector3(0.62f, 0.84f, -0.66f), 0.09f, 0.11f, 'x', new Color(0.12f, 0.12f, 0.13f));
                Cyl(g, "EjeLimpia", new Vector3(0.40f, 0.86f, -0.66f), 0.012f, 0.18f, 'y', silver);
                // heater box with its two pipes and rubber grommet
                RCube(g, "CajonCalefaccion", new Vector3(0.38f, 0.56f, -0.665f), new Vector3(0.34f, 0.30f, 0.07f), black);
                Cyl(g, "CanoCalefA", new Vector3(-0.20f, 0.66f, -0.69f), 0.040f, 0.060f, 'z', silver);
                Cyl(g, "CanoCalefB", new Vector3(0.02f, 0.66f, -0.69f), 0.040f, 0.060f, 'z', silver);
                Cyl(g, "PasacablesA", new Vector3(-0.22f, 0.58f, -0.700f), 0.07f, 0.020f, 'z', rubber);
                Cyl(g, "PasacablesB", new Vector3(-0.38f, 0.50f, -0.700f), 0.05f, 0.020f, 'z', rubber);
                Cyl(g, "PasacablesC", new Vector3(-0.42f, 0.52f, -0.700f), 0.04f, 0.020f, 'z', rubber);
                // fuse and relay box on the left fender
                RCube(g, "CajaRele", new Vector3(-0.70f, 0.56f, -0.55f), new Vector3(0.16f, 0.12f, 0.24f), black);
                RCube(g, "TapaCajaRele", new Vector3(-0.70f, 0.625f, -0.55f), new Vector3(0.17f, 0.012f, 0.25f), pl);
                for (int i = 0; i < 6; i++)
                    RCube(g, "Rele", new Vector3(-0.70f + (i % 2 - 0.5f) * 0.06f, 0.65f, -0.62f + (i / 2) * 0.065f), new Vector3(0.04f, 0.035f, 0.05f), new Color(0.16f, 0.16f, 0.18f));
                // gearbox and mount (behind the bell housing)
                Cyl(g, "CajaCambios", new Vector3(0f, 0.30f, -0.615f), 0.30f, 0.20f, 'z', headC);
                Cyl(g, "AroCajaCambios", new Vector3(0f, 0.30f, -0.52f), 0.34f, 0.02f, 'z', aluminum);
                RCube(g, "TravesanoCaja", new Vector3(0f, 0.12f, -0.60f), new Vector3(0.50f, 0.04f, 0.10f), pl);
            }
            // coolant expansion tank and washer fluid reservoir
            RCube(g, "DepositoExpansion", new Vector3(0.48f, 0.60f, 0.47f), new Vector3(0.10f, 0.18f, 0.07f), new Color(0.78f, 0.78f, 0.70f));
            Cyl(g, "TaponExpansion", new Vector3(0.48f, 0.70f, 0.47f), 0.05f, 0.02f, 'y', new Color(0.15f, 0.15f, 0.16f));
            Cable(g, new Vector3(0.48f, 0.52f, 0.47f), new Vector3(0.38f, 0.60f, 0.58f), 0.010f, rubber);
            RCube(g, "DepositoLavaparabrisas", new Vector3(-0.62f, 0.48f, 0.45f), new Vector3(0.14f, 0.22f, 0.10f), new Color(0.70f, 0.72f, 0.74f));
            Cyl(g, "TaponLavaparabrisas", new Vector3(-0.62f, 0.60f, 0.45f), 0.05f, 0.02f, 'y', new Color(0.12f, 0.20f, 0.45f));
            KX = kx0;
        }

        // ---- more detail on the engine: hardware, sensors, tensioner, clamps
        static void MoreDetails(Transform g)
        {
            Color connector = new Color(0.07f, 0.07f, 0.08f);
            // oil pressure sensor with its connector
            Cyl(g, "SensorAceite", new Vector3(0.213f, 0.30f, 0.20f), 0.026f, 0.034f, 'x', silver);
            RCube(g, "FichaAceite", new Vector3(0.236f, 0.30f, 0.20f), new Vector3(0.020f, 0.022f, 0.030f), connector);
            // oil filter ridges and mount
            for (int i = 0; i < 4; i++)
                Cyl(g, "EstriaFiltro", new Vector3(0.26f, 0.105f + i * 0.030f, 0.12f), 0.088f, 0.006f, 'y', new Color(0.07f, 0.16f, 0.40f));
            // engine ground strap to the body
            TubeO(g, "TrenzaMasa", new[] { new Vector3(-0.21f, 0.34f, 0.12f), new Vector3(-0.32f, 0.26f, 0.20f), new Vector3(-0.50f, 0.30f, 0.12f) }, 0.007f, new Color(0.25f, 0.25f, 0.26f));
            // hood rods and supports, oil pan bolts and hydraulic clutch housing
            Cyl(g, "CilindroEmbrague", new Vector3(-0.22f, 0.20f, -0.46f), 0.035f, 0.10f, 'z', silver);
            TubeO(g, "TuboEmbrague", new[] { new Vector3(-0.22f, 0.20f, -0.51f), new Vector3(-0.36f, 0.22f, -0.60f), new Vector3(-0.40f, 0.30f, -0.69f) }, 0.006f, silver);
        }

        // ---- details attached to the engine: vacuum hoses, wiring, steering, hardware
        static void Details(Transform g)
        {
            Color plastic = new Color(0.14f, 0.14f, 0.15f);
            Color cableYellow = new Color(0.65f, 0.55f, 0.10f), cableNeg = new Color(0.04f, 0.04f, 0.04f), cableBlue = new Color(0.12f, 0.20f, 0.45f);

            // heater hoses with clamps (from the thermostat housing on the left of the cylinder head)
            TubeO(g, "MangueraCalefaccion", new[] { new Vector3(-0.2244f, 0.545f, 0.236f), new Vector3(-0.27f, 0.64f, 0.15f), new Vector3(-0.30f, 0.72f, -0.30f), new Vector3(-0.26f, 0.66f, -0.67f) }, 0.014f, rubber);
            TubeO(g, "MangueraCalefaccion2", new[] { new Vector3(0.24f, 0.30f, 0.20f), new Vector3(0.26f, 0.38f, -0.10f), new Vector3(0.10f, 0.60f, -0.40f), new Vector3(0.02f, 0.66f, -0.67f) }, 0.014f, rubber);
            Cyl(g, "AbrazaderaManguera", new Vector3(-0.2244f, 0.545f, 0.232f), 0.032f, 0.010f, 'z', silver);

            // wiring harness along the left side, with clips
            Cable(g, new Vector3(-0.26f, 0.32f, 0.35f), new Vector3(-0.26f, 0.34f, -0.45f), 0.014f, cableNeg);
            Cable(g, new Vector3(-0.26f, 0.34f, -0.45f), new Vector3(-0.22f, 0.58f, -0.69f), 0.014f, cableNeg);
            Cable(g, new Vector3(-0.25f, 0.36f, 0.30f), new Vector3(-0.25f, 0.37f, -0.40f), 0.006f, cableYellow);
            Cable(g, new Vector3(-0.25f, 0.37f, 0.10f), new Vector3(-0.22f, 0.25f, 0.18f), 0.006f, cableBlue);
            for (int i = 0; i < 6; i++)
                Cube(g, "GrapaCable", new Vector3(-0.26f, 0.33f, 0.30f - i * 0.14f), new Vector3(0.025f, 0.03f, 0.02f), plastic);

            // ground cable
            Cable(g, new Vector3(0.45f, 0.30f, 0.20f), new Vector3(0.20f, 0.20f, 0.00f), 0.012f, cableNeg);

            // vacuum hoses: from the intake manifold to the distributor, the brake booster and the valves
            if (!diesel) TubeO(g, "VacioDistribuidor", new[] { new Vector3(-0.34f, 0.69f, 0.10f), new Vector3(-0.28f, 0.74f, -0.05f), new Vector3(-0.05f, 0.76f, -0.25f), new Vector3(0.10f, 0.60f, -0.34f), new Vector3(0.19f, 0.52f, -0.36f) }, 0.005f, cableNeg);
            TubeO(g, "VacioServo", new[] { new Vector3(-0.38f, 0.64f, -0.10f), new Vector3(-0.44f, 0.72f, -0.30f), new Vector3(-0.38f, 0.70f, -0.50f), new Vector3(-0.30f, 0.58f, -0.56f) }, 0.009f, rubber);
            TubeO(g, "VacioValvula", new[] { new Vector3(-0.34f, 0.69f, 0.18f), new Vector3(-0.44f, 0.70f, 0.24f), new Vector3(-0.48f, 0.62f, 0.30f) }, 0.005f, cableNeg);
            if (!diesel) TubeO(g, "VacioRegulador", new[] { new Vector3(-0.26f, 0.60f, 0.27f), new Vector3(-0.30f, 0.70f, 0.20f), new Vector3(-0.34f, 0.69f, 0.14f) }, 0.005f, cableBlue);
            TubeO(g, "VacioCanister", new[] { new Vector3(-0.34f, 0.69f, -0.02f), new Vector3(-0.46f, 0.72f, 0.0f), new Vector3(-0.56f, 0.70f, 0.14f) }, 0.006f, cableNeg);
            RCube(g, "ArbolVacio", new Vector3(-0.30f, 0.735f, -0.06f), new Vector3(0.03f, 0.02f, 0.05f), plastic);

            // fuel line from the rail to the firewall (gasoline; the diesel's lines are in DieselLocked)
            if (!diesel) TubeO(g, "CombustibleEntrada", new[] { new Vector3(-0.26f, 0.585f, -0.25f), new Vector3(-0.30f, 0.62f, -0.40f), new Vector3(-0.36f, 0.52f, -0.69f) }, 0.007f, new Color(0.10f, 0.10f, 0.10f));
            if (!diesel) TubeO(g, "CombustibleRetorno", new[] { new Vector3(-0.26f, 0.585f, 0.25f), new Vector3(-0.28f, 0.66f, 0.10f), new Vector3(-0.40f, 0.64f, -0.30f), new Vector3(-0.42f, 0.50f, -0.69f) }, 0.007f, new Color(0.10f, 0.10f, 0.10f));

            // throttle linkage (cable to the pedal)
            TubeO(g, "CableAcelerador", new[] { new Vector3(-0.40f, 0.675f, -0.31f), new Vector3(-0.44f, 0.72f, -0.40f), new Vector3(-0.38f, 0.76f, -0.69f) }, 0.004f, aluminum);

        }

        // ---- head gasket: sheet with reinforcement rings, cylinder, water, oil and bolt holes
        static void Gasket(Transform t)
        {
            Color sheet = new Color(0.52f, 0.47f, 0.41f);
            Color edge = new Color(0.20f, 0.17f, 0.14f);
            RCube(t, "JuntaCulata", new Vector3(0f, 0.404f, 0f), new Vector3(0.40f, 0.008f, 0.60f), sheet);
            RCube(t, "BordeJunta", new Vector3(0f, 0.4025f, 0f), new Vector3(0.41f, 0.004f, 0.61f), edge);
            for (int i = 0; i < NC; i++)
            {
                ObjMesh(t, "AroCilindro", Geo.Torus(0.054f, 0.0035f, 28, 8), new Vector3(0f, 0.4085f, Zc(i)), Quaternion.identity, new Color(0.62f, 0.60f, 0.56f));
                Cyl(t, "AgujeroJunta", new Vector3(0f, 0.4082f, Zc(i)), 0.098f, 0.002f, 'y', new Color(0.03f, 0.03f, 0.03f));
            }
            for (int i = 0; i <= NC; i++)
            {
                Cyl(t, "AgujeroPerno", new Vector3(0.15f, 0.4085f, Zs(i)), 0.026f, 0.002f, 'y', new Color(0.03f, 0.03f, 0.03f));
                Cyl(t, "AgujeroPerno", new Vector3(-0.15f, 0.4085f, Zs(i)), 0.026f, 0.002f, 'y', new Color(0.03f, 0.03f, 0.03f));
            }
            for (int i = 0; i < 3; i++)
            {
                float z = -0.14f + i * 0.14f;
                Cyl(t, "AgujeroAgua", new Vector3(0.10f, 0.4085f, z), 0.016f, 0.002f, 'y', new Color(0.03f, 0.03f, 0.03f));
                Cyl(t, "AgujeroAgua", new Vector3(-0.10f, 0.4085f, z), 0.016f, 0.002f, 'y', new Color(0.03f, 0.03f, 0.03f));
            }
            Cyl(t, "AgujeroAceite", new Vector3(0f, 0.4085f, 0.27f), 0.012f, 0.002f, 'y', new Color(0.03f, 0.03f, 0.03f));
        }

        // ---- aluminum cylinder head with the intake manifold (left: runners, plenum, throttle body and injectors)
        //      and the cast iron exhaust manifold (right: ports joined in pairs, heat shield and pipe)
        static void Head(Transform t, bool prop)
        {
            RCube(t, "Culata", new Vector3(0f, 0.475f, 0f), new Vector3(0.40f, 0.13f, 0.60f), alum);
            // combustion chambers: round recesses with a ring and the valves, on the two large faces of the cylinder head
            Color cavity = new Color(0.05f, 0.05f, 0.05f), rim = new Color(0.55f, 0.55f, 0.52f);
            foreach (float yc in new[] { 0.4095f, 0.5405f })
                for (int i = 0; i < NC; i++)
                {
                    float sg = yc > 0.5f ? 1f : -1f;
                    ObjMesh(t, "AroCamara", Geo.Torus(0.05f, 0.004f, 28, 8), new Vector3(0f, yc + sg * 0.001f, Zc(i)), Quaternion.identity, rim);
                    Cyl(t, "CamaraCombustion", new Vector3(0f, yc, Zc(i)), 0.098f, 0.003f, 'y', cavity);
                    Cyl(t, "ValvulaAdmision", new Vector3(-0.022f, yc + sg * 0.002f, Zc(i)), 0.026f, 0.003f, 'y', silver);
                    Cyl(t, "ValvulaEscape", new Vector3(0.022f, yc + sg * 0.002f, Zc(i)), 0.022f, 0.003f, 'y', rust);
                }
            foreach (float x in new[] { -0.20f, 0.20f })
                foreach (float y in new[] { 0.41f, 0.54f })
                    Cyl(t, "AristaCulata", new Vector3(x, y, 0f), 0.05f, 0.60f, 'z', alum);
            // cast ribs on the sides and the spark plug well
            for (int i = 0; i <= NC; i++)
            {
                RCube(t, "NervioCulata", new Vector3(-0.208f, 0.475f, Zs(i)), new Vector3(0.012f, 0.11f, 0.016f), alum);
                RCube(t, "NervioCulata", new Vector3(0.208f, 0.475f, Zs(i)), new Vector3(0.012f, 0.11f, 0.016f), alum);
            }
            for (int i = 0; i < NC; i++)
                Cyl(t, "PozoBujia", new Vector3(0.208f, 0.545f, Zc(i)), 0.050f, 0.020f, 'y', alum);
            // thermostat housing on the front left corner (the front of the head is taken by the cam sprocket and the timing belt)
            // a cast box bolted to the side of the head and a gooseneck that turns forward into the upper radiator hose
            RCube(t, "CajaTermostato", new Vector3(-0.216f, 0.540f, 0.270f), new Vector3(0.036f, 0.052f, 0.060f), alum);
            RCube(t, "TapaTermostato", new Vector3(-0.218f, 0.5705f, 0.276f), new Vector3(0.040f, 0.010f, 0.050f), alum);
            TubeO(t, "CuelloTermostato", new[] { new Vector3(-0.220f, 0.556f, 0.280f), new Vector3(-0.222f, 0.562f, 0.305f), new Vector3(-0.224f, 0.550f, 0.330f), new Vector3(-0.224f, 0.546f, 0.346f) }, 0.019f, alum);
            ObjMesh(t, "BordeTermostato", Geo.Torus(0.0205f, 0.0028f, 22, 6), new Vector3(-0.224f, 0.546f, 0.336f), RotAxis('z'), alum);
            foreach (float z in new[] { 0.256f, 0.296f })
                Stud(t, "PernoTermostato", new Vector3(-0.218f, 0.578f, z), 0.013f, 0.008f, 'y', silver);

            // -------- intake (left)
            Color alum2 = new Color(0.50f, 0.51f, 0.53f);
            for (int i = 0; i < NC; i++)
            {
                float z = Zc(i);
                RCube(t, "BridaAdmision", new Vector3(-0.225f, 0.48f, z), new Vector3(0.03f, 0.075f, 0.10f), alum2);
                TubeO(t, "RamalAdmision", new[] { new Vector3(-0.23f, 0.48f, z), new Vector3(-0.285f, 0.495f, z), new Vector3(-0.325f, 0.56f, z * 0.9f), new Vector3(-0.34f, 0.625f, z * 0.72f) }, 0.030f, alum2);
                // injector with its connector, resting on the runner (gasoline: a diesel injects straight into the cylinders)
                if (diesel) continue;
                Cyl(t, "Inyector", new Vector3(-0.262f, 0.545f, z), 0.022f, 0.060f, 'y', black);
                RCube(t, "ConectorInyector", new Vector3(-0.262f, 0.583f, z), new Vector3(0.020f, 0.016f, 0.028f), silver);
            }
            // fuel rail and pressure regulator
            if (!diesel)
            {
                Cyl(t, "RielCombustible", new Vector3(-0.262f, 0.596f, 0f), 0.017f, 0.52f, 'z', silver);
                Cyl(t, "ReguladorPresion", new Vector3(-0.262f, 0.596f, 0.285f), 0.048f, 0.050f, 'z', silver);
                Esf(t, "TapaRegulador", new Vector3(-0.262f, 0.596f, 0.312f), 0.040f, silver);
            }
            // long plenum with ribs and the throttle body at the end
            Rev(t, "CamaraAdmision", Profile(0f, -0.250f, 0.030f, -0.250f, 0.045f, -0.232f, 0.045f, 0.232f, 0.030f, 0.250f, 0f, 0.250f), 28, new Vector3(-0.34f, 0.64f, 0f), 'z', alum2);
            for (int i = 0; i < 6; i++)
                Cyl(t, "NervioCamara", new Vector3(-0.34f, 0.64f, -0.20f + i * 0.08f), 0.098f, 0.008f, 'z', alum2);
            RCube(t, "SoporteAdmision", new Vector3(-0.34f, 0.57f, 0.18f), new Vector3(0.050f, 0.045f, 0.040f), alum2);
            Cyl(t, "BridaCuerpo", new Vector3(-0.34f, 0.64f, -0.258f), 0.096f, 0.014f, 'z', alum2);
            Rev(t, "CuerpoAceleracion", Profile(0f, -0.046f, 0.036f, -0.046f, 0.036f, 0.046f, 0f, 0.046f), 28, new Vector3(-0.34f, 0.64f, -0.31f), 'z', alum2);
            Cyl(t, "EjeMariposa", new Vector3(-0.34f, 0.64f, -0.31f), 0.009f, 0.100f, 'x', silver);
            RCube(t, "PalancaAcelerador", new Vector3(-0.395f, 0.655f, -0.31f), new Vector3(0.006f, 0.060f, 0.014f), silver);
            Cyl(t, "PoleaAcelerador", new Vector3(-0.402f, 0.675f, -0.31f), 0.034f, 0.010f, 'x', silver);
            RCube(t, "SensorMariposa", new Vector3(-0.285f, 0.64f, -0.31f), new Vector3(0.028f, 0.030f, 0.036f), black);
            Cyl(t, "ValvulaAireRalenti", new Vector3(-0.34f, 0.695f, -0.30f), 0.030f, 0.040f, 'y', black);
            // air hose to the filter box
            if (prop) TubeO(t, "MangueraAire", new[] { new Vector3(-0.34f, 0.64f, -0.350f), new Vector3(-0.36f, 0.64f, -0.425f), new Vector3(-0.40f, 0.62f, -0.44f) }, 0.036f, rubber);
            else TubeO(t, "MangueraAire", new[] { new Vector3(-0.34f, 0.64f, -0.350f), new Vector3(-0.36f, 0.64f, -0.425f), new Vector3(-0.47f, 0.60f, -0.455f), new Vector3(-0.54f, 0.58f, -0.40f) }, 0.036f, rubber);
            for (int i = 0; i < 2; i++)
                Cyl(t, "AbrazaderaAire", new Vector3(-0.34f, 0.64f, -0.345f - i * 0.012f), 0.088f, 0.008f, 'z', silver);

            // intake flange bolts (two per cylinder)
            for (int i = 0; i < NC; i++)
                for (int k = 0; k < 2; k++)
                    Stud(t, "PernoBridaAdm", new Vector3(-0.245f, 0.455f + k * 0.050f, Zc(i) + (k == 0 ? -0.038f : 0.038f)), 0.014f, 0.016f, 'x', silver);

            // -------- exhaust (right): rusty cast iron
            Color cast = rust, cast2 = rust2;
            for (int i = 0; i < NC; i++)
            {
                float z = Zc(i);
                RCube(t, "BridaEscape", new Vector3(0.225f, 0.47f, z), new Vector3(0.03f, 0.075f, 0.09f), cast2);
                Stud(t, "EspaldaEscape", new Vector3(0.245f, 0.50f, z + 0.045f), 0.014f, 0.016f, 'x', silver);
                TubeO(t, "PuertoEscape", new[] { new Vector3(0.23f, 0.47f, z), new Vector3(0.285f, 0.45f, z * 0.85f), new Vector3(0.31f, 0.43f, z * 0.60f) }, 0.030f, cast);
                Esf(t, "AbultamientoEscape", new Vector3(0.28f, 0.45f, z * 0.88f), 0.062f, cast2);
            }
            for (int i = 0; i < NC; i++)
                for (int k = 0; k < 2; k++)
                    Stud(t, "TuercaBridaEsc", new Vector3(0.245f, 0.440f + k * 0.060f, Zc(i) + (k == 0 ? 0.040f : -0.040f)), 0.016f, 0.016f, 'x', silver);
            // two manifolds (cylinders 1-2 and 3-4) joined into a single central outlet
            Rev(t, "ColectorA", Profile(0f, -0.13f, 0.034f, -0.13f, 0.046f, -0.11f, 0.046f, 0.11f, 0.034f, 0.13f, 0f, 0.13f), 22, new Vector3(0.31f, 0.43f, -0.14f), 'z', cast);
            Rev(t, "ColectorB", Profile(0f, -0.13f, 0.034f, -0.13f, 0.046f, -0.11f, 0.046f, 0.11f, 0.034f, 0.13f, 0f, 0.13f), 22, new Vector3(0.31f, 0.43f, 0.14f), 'z', cast);
            Rev(t, "ColectorCentral", Profile(0f, -0.07f, 0.040f, -0.07f, 0.050f, -0.05f, 0.050f, 0.05f, 0.040f, 0.07f, 0f, 0.07f), 22, new Vector3(0.325f, 0.41f, 0f), 'z', cast2);
            ObjMesh(t, "CosturaEscapeA", Geo.Torus(0.047f, 0.006f, 22, 6), new Vector3(0.31f, 0.43f, -0.02f), RotAxis('z'), cast2);
            ObjMesh(t, "CosturaEscapeB", Geo.Torus(0.047f, 0.006f, 22, 6), new Vector3(0.31f, 0.43f, 0.02f), RotAxis('z'), cast2);
            // downward outlet flange and exhaust pipe
            Cyl(t, "BridaSalidaEscape", new Vector3(0.325f, 0.345f, 0f), 0.090f, 0.020f, 'y', cast2);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Stud(t, "ExhaustStud", new Vector3(0.325f + Mathf.Cos(a) * 0.036f, 0.335f, Mathf.Sin(a) * 0.036f), 0.014f, 0.022f, 'y', silver);
            }
            if (prop) TubeO(t, "ExhaustPipe", new[] { new Vector3(0.325f, 0.36f, 0f), new Vector3(0.335f, 0.28f, -0.05f), new Vector3(0.345f, 0.20f, -0.14f) }, 0.036f, cast);
            else TubeO(t, "ExhaustPipe", new[] { new Vector3(0.325f, 0.36f, 0f), new Vector3(0.335f, 0.28f, -0.05f), new Vector3(0.35f, 0.14f, -0.30f), new Vector3(0.35f, 0.06f, -0.62f) }, 0.036f, cast);
            // stamped heat shield with ribs and spacers
            GameObject sup = RCube(t, "ProtectorCalor", new Vector3(0.315f, 0.508f, 0f), new Vector3(0.150f, 0.008f, 0.50f), silver);
            sup.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            for (int i = 0; i < 4; i++)
            {
                GameObject nv = RCube(t, "NervaduraProtector", new Vector3(0.275f + i * 0.036f, 0.514f - i * 0.006f, 0f), new Vector3(0.008f, 0.005f, 0.46f), new Color(0.46f, 0.47f, 0.49f));
                nv.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            }
            for (int i = 0; i < 3; i++)
            {
                float zz = -0.20f + i * 0.20f;
                Cyl(t, "SeparadorProtector", new Vector3(0.265f, 0.490f, zz), 0.016f, 0.030f, 'y', silver);
                Stud(t, "PernoProtector", new Vector3(0.265f, 0.512f, zz), 0.018f, 0.010f, 'y', silver);
            }
            RCube(t, "FaldonProtector", new Vector3(0.392f, 0.455f, 0f), new Vector3(0.006f, 0.100f, 0.30f), silver);
        }

        // ---- valve cover: aluminum casting painted red, rim with a lip,
        //      five studs with cap nuts on the axis and the oil filler cap
        static void Cap(Transform t)
        {
            Color c = diesel ? new Color(0.10f, 0.10f, 0.11f) : new Color(0.60f, 0.09f, 0.07f);
            Color c2 = diesel ? new Color(0.07f, 0.07f, 0.08f) : new Color(0.48f, 0.07f, 0.06f);
            Color c3 = diesel ? new Color(0.42f, 0.43f, 0.45f) : new Color(0.70f, 0.19f, 0.14f);       // lighter relief (edges)
            // rubber gasket, flange, and the body with a stepped plateau
            RCube(t, "JuntaTapa", new Vector3(0f, 0.543f, 0f), new Vector3(0.352f, 0.008f, 0.592f), rubber);
            RCube(t, "BridaTapa", new Vector3(0f, 0.556f, 0f), new Vector3(0.362f, 0.018f, 0.600f), c2);
            RCube(t, "CuerpoTapa", new Vector3(0f, 0.590f, 0f), new Vector3(0.300f, 0.056f, 0.560f), c);
            RCube(t, "EscalonTapa", new Vector3(0f, 0.624f, 0f), new Vector3(0.262f, 0.020f, 0.520f), c);
            RCube(t, "MesetaTapa", new Vector3(0f, 0.637f, 0f), new Vector3(0.228f, 0.012f, 0.480f), c2);
            // raised lip around the plateau
            RCube(t, "RebordeLargoI", new Vector3(-0.108f, 0.6445f, 0f), new Vector3(0.010f, 0.007f, 0.470f), c3);
            RCube(t, "RebordeLargoD", new Vector3(0.108f, 0.6445f, 0f), new Vector3(0.010f, 0.007f, 0.470f), c3);
            RCube(t, "RebordeCortoA", new Vector3(0f, 0.6445f, 0.232f), new Vector3(0.218f, 0.007f, 0.010f), c3);
            RCube(t, "RebordeCortoB", new Vector3(0f, 0.6445f, -0.232f), new Vector3(0.218f, 0.007f, 0.010f), c3);
            // cast ribs on the sides
            for (int i = 0; i < 7; i++)
            {
                float z = -0.24f + i * 0.08f;
                RCube(t, "NervioLateral", new Vector3(0.148f, 0.590f, z), new Vector3(0.008f, 0.046f, 0.014f), c2);
                RCube(t, "NervioLateral", new Vector3(-0.148f, 0.590f, z), new Vector3(0.008f, 0.046f, 0.014f), c2);
            }
            // fixing bolts around the flange (as on a real cover: none on the top): the washer sits on the flange (top at 0.565)
            // and the thread goes down into the cylinder head; the flange is wide enough that nothing overlaps the cover body
            for (int i = 0; i < 4; i++)
            {
                float z = -0.225f + i * 0.15f;
                foreach (float sx in new[] { -1f, 1f })
                    Bolt(t, "PernoTapa", new Vector3(sx * 0.168f, 0.565f, z), 0.016f, 'y', silver, 0.040f);
            }
            // oil filler: a molded neck on the plateau and the black plastic cap screwed onto it, ONE solid piece resting on the plateau
            float py = 0.642f;
            Vector3 po = new Vector3(0f, py, 0.165f);
            Rev(t, "TaponAceite", Profile(0f, 0f, 0.048f, 0f, 0.048f, 0.005f, 0.042f, 0.009f, 0.042f, 0.013f, 0.039f, 0.015f, 0.039f, 0.029f, 0.034f, 0.034f, 0f, 0.034f), 32, po, 'y', diesel ? new Color(0.78f, 0.62f, 0.08f) : new Color(0.07f, 0.07f, 0.08f));
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                GameObject e = RCube(t, "EstriaTapon", new Vector3(po.x + Mathf.Cos(a) * 0.0405f, py + 0.0225f, po.z + Mathf.Sin(a) * 0.0405f), new Vector3(0.005f, 0.012f, 0.005f), new Color(0.11f, 0.11f, 0.12f));
                e.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            RCube(t, "MarcaTapon", new Vector3(po.x, py + 0.0345f, po.z), new Vector3(0.046f, 0.003f, 0.009f), new Color(0.13f, 0.13f, 0.14f));
            // breather (PCV) with a hose to the intake
            Rev(t, "BocaRespiradero", Profile(0f, 0f, 0.020f, 0f, 0.020f, 0.012f, 0.014f, 0.016f, 0.014f, 0.030f, 0f, 0.030f), 20, new Vector3(0f, 0.641f, -0.160f), 'y', c2);
            TubeO(t, "MangueraRespiradero", new[] { new Vector3(0f, 0.664f, -0.160f), new Vector3(-0.04f, 0.690f, -0.185f), new Vector3(-0.14f, 0.688f, -0.205f), new Vector3(-0.23f, 0.672f, -0.205f) }, 0.012f, rubber);
            // flat raised plate and a long rib on the plateau (no marks or letters)
            RCube(t, "PlacaLisa", new Vector3(-0.060f, 0.6445f, -0.040f), new Vector3(0.050f, 0.004f, 0.300f), c3);
            RCube(t, "NervioMeseta", new Vector3(-0.088f, 0.6445f, -0.040f), new Vector3(0.008f, 0.006f, 0.380f), c2);
        }

        // ---- spark plugs (gasoline engine): thread, hex nut, body, ribbed ceramic insulator and terminal
        static void SparkPlugs(Transform t, bool prop = false)
        {
            Color ceramic = new Color(0.86f, 0.85f, 0.80f);
            Color body = new Color(0.58f, 0.59f, 0.61f);
            for (int i = 0; i < NC; i++)
            {
                float z = prop ? (i - (NC - 1) * 0.5f) * 0.075f : Zc(i);   // as an object: all of them together
                float x = 0.205f;
                // threaded part with sealing washer and electrode
                Rev(t, "RoscaBujia", Profile(0f, 0f, 0.0065f, 0f, 0.0065f, 0.020f, 0f, 0.020f), 14, new Vector3(x, 0.534f, z), 'y', body);
                for (int k = 0; k < 5; k++)
                    Cyl(t, "FiletePerfil", new Vector3(x, 0.538f + k * 0.0035f, z), 0.0145f, 0.0012f, 'y', silver);
                Cyl(t, "ElectrodoBujia", new Vector3(x, 0.530f, z), 0.003f, 0.010f, 'y', black);
                Stud(t, "TuercaBujia", new Vector3(x, 0.559f, z), 0.030f, 0.016f, 'y', silver);
                Cyl(t, "CuerpoBujia", new Vector3(x, 0.572f, z), 0.021f, 0.012f, 'y', body);
                // insulator with ribs
                Rev(t, "AisladorBujia", Profile(0f, 0f, 0.0105f, 0f, 0.0105f, 0.010f, 0.0125f, 0.013f, 0.0125f, 0.016f, 0.0105f, 0.019f, 0.0125f, 0.022f, 0.0105f, 0.025f, 0.0125f, 0.028f, 0.0105f, 0.031f, 0.0095f, 0.036f, 0f, 0.036f), 20, new Vector3(x, 0.578f, z), 'y', ceramic);
                Cyl(t, "BorneBujia", new Vector3(x, 0.620f, z), 0.0055f, 0.014f, 'y', copper);
                Rev(t, "TuercaBorne", Profile(0f, 0f, 0.0085f, 0f, 0.0085f, 0.007f, 0f, 0.007f), 12, new Vector3(x, 0.620f, z), 'y', copper);
            }
        }

        // ---- spark plug wires: distributor cap with four towers and the coil one, wires with rubber boots
        static void Cables(Transform t, bool prop)
        {
            Color bakelite = new Color(0.10f, 0.09f, 0.08f);
            Color cable = new Color(0.04f, 0.04f, 0.045f);
            Vector3 cap = new Vector3(0.12f, 0.56f, -0.355f);
            // distributor cap with clips
            Rev(t, "TapaDistribuidor", Profile(0f, 0f, 0.046f, 0f, 0.046f, 0.030f, 0.040f, 0.036f, 0.038f, 0.044f, 0f, 0.044f), 32, cap, 'y', bakelite);
            foreach (float s in new[] { -1f, 1f })
            {
                Cyl(t, "BrocheTapa", new Vector3(cap.x + s * 0.044f, cap.y + 0.012f, cap.z), 0.010f, 0.034f, 'y', silver);
                ObjMesh(t, "ArgollaBroche", Geo.Torus(0.007f, 0.0018f, 12, 6), new Vector3(cap.x + s * 0.046f, cap.y + 0.003f, cap.z), RotAxis('z'), silver);
            }
            // towers: one per spark plug (4, or 6 on the bus) + 1 central for the coil
            Vector3[] tower = new Vector3[NC];
            for (int i = 0; i < NC; i++)
            {
                float a = (NC == 4 ? 135f - i * 30f : 150f - i * 24f) * Mathf.Deg2Rad;
                tower[i] = new Vector3(cap.x + Mathf.Cos(a) * 0.030f, cap.y + 0.062f, cap.z + Mathf.Sin(a) * 0.030f);
                Rev(t, "TorreTapa", Profile(0f, 0f, 0.010f, 0f, 0.010f, 0.020f, 0f, 0.020f), 12, new Vector3(tower[i].x, cap.y + 0.044f, tower[i].z), 'y', bakelite);
            }
            Vector3 towerC = new Vector3(cap.x, cap.y + 0.070f, cap.z);
            Rev(t, "TorreCentral", Profile(0f, 0f, 0.011f, 0f, 0.011f, 0.026f, 0f, 0.026f), 12, new Vector3(cap.x, cap.y + 0.044f, cap.z), 'y', bakelite);
            for (int i = 0; i < NC; i++)
            {
                float zp = prop ? (i - 1.5f) * 0.075f : Zc(i);
                Vector3 end = prop ? new Vector3(cap.x - 0.30f + (i - 1.5f) * 0.02f, cap.y + 0.02f, cap.z + 0.10f + i * 0.085f) : new Vector3(0.205f, 0.640f, zp);
                Vector3 m1 = tower[i] + new Vector3(0.015f, 0.045f, 0.040f);
                Vector3 m2 = prop ? Vector3.Lerp(m1, end, 0.55f) + new Vector3(0f, 0.06f, 0f) : new Vector3(0.19f, 0.69f + 0.004f * i, Mathf.Lerp(tower[i].z, zp, 0.7f));
                TubeO(t, "CableBujia" + i, new[] { tower[i] + new Vector3(0f, 0.010f, 0f), m1, m2, end }, 0.0062f, cable);
                // rubber boot on the distributor side and on the spark plug side
                Rev(t, "BotaTorre", Profile(0f, 0f, 0.0125f, 0f, 0.0115f, 0.018f, 0.008f, 0.026f, 0f, 0.026f), 14, tower[i] + new Vector3(0f, -0.004f, 0f), 'y', cable);
                Rev(t, "BotaBujia", Profile(0f, 0f, 0.0155f, 0f, 0.0165f, 0.012f, 0.0125f, 0.030f, 0.008f, 0.040f, 0f, 0.040f), 16, end + new Vector3(0f, -0.038f, 0f), 'y', cable);
                Rev(t, "TerminalBota", Profile(0f, 0f, 0.0125f, 0f, 0.0125f, 0.004f, 0f, 0.004f), 14, end + new Vector3(0f, -0.039f, 0f), 'y', silver);
            }
            // coil wire (high voltage) to the central tower
            Vector3 coilEnd = prop ? new Vector3(cap.x - 0.04f, cap.y + 0.04f, cap.z - 0.14f) : new Vector3(0.03f, 0.66f, -0.40f);
            TubeO(t, "CableBobina", new[] { towerC + new Vector3(0f, 0.012f, 0f), towerC + new Vector3(-0.02f, 0.045f, -0.02f), Vector3.Lerp(towerC, coilEnd, 0.6f) + new Vector3(0f, 0.04f, 0f), coilEnd }, 0.0068f, cable);
            Rev(t, "BotaCentral", Profile(0f, 0f, 0.0135f, 0f, 0.0125f, 0.020f, 0.0085f, 0.030f, 0f, 0.030f), 14, towerC + new Vector3(0f, -0.006f, 0f), 'y', cable);
            // plastic separator comb (installed) that groups the wires
            if (!prop)
            {
                RCube(t, "PeineCables", new Vector3(0.195f, 0.683f, -0.120f), new Vector3(0.020f, 0.012f, 0.150f), new Color(0.12f, 0.12f, 0.13f));
                RCube(t, "PeineCables", new Vector3(0.165f, 0.700f, -0.290f), new Vector3(0.020f, 0.012f, 0.060f), new Color(0.12f, 0.12f, 0.13f));
            }
        }

        // ---- alternator with its belt: housings with ventilation slots, mounting ears, grooved pulley and regulator
        static void Alternator(Transform t, bool prop)
        {
            Vector3 c = v8 ? new Vector3(VAlt.x, VAlt.y, 0.335f) : new Vector3(-0.30f, 0.24f, 0.27f);
            var gr = new GameObject("Alternador").transform;
            gr.SetParent(t, false);
            gr.localPosition = new Vector3(c.x * KX, c.y, Mapped(t) ? MapZ(c.z) : c.z);
            if (v8 && !prop) gr.localRotation = Quaternion.Euler(0f, 0f, -30f);      // the lower ear looks outwards: its bolt is easy to reach
            float kx0 = KX;
            KX = 1f;                                 // the alternator is round: it is not compressed
            Color housing = new Color(0.17f, 0.17f, 0.18f);
            Color stator = new Color(0.46f, 0.47f, 0.49f);
            Color front = new Color(0.40f, 0.41f, 0.43f);
            // rear housing, stator and front housing (the alternator axis is Z)
            Rev(gr, "CarcasaTrasera", Profile(0f, -0.082f, 0.038f, -0.082f, 0.052f, -0.075f, 0.058f, -0.062f, 0.060f, -0.048f, 0.060f, -0.015f, 0f, -0.015f), 36, Vector3.zero, 'z', housing);
            Rev(gr, "Estator", Profile(0f, -0.015f, 0.0585f, -0.015f, 0.0585f, 0.026f, 0f, 0.026f), 36, Vector3.zero, 'z', stator);
            Rev(gr, "AroEstator", Profile(0f, 0.002f, 0.0605f, 0.002f, 0.0605f, 0.006f, 0f, 0.006f), 36, Vector3.zero, 'z', new Color(0.30f, 0.31f, 0.33f));
            Rev(gr, "CarcasaDelantera", Profile(0f, 0.026f, 0.060f, 0.026f, 0.060f, 0.040f, 0.052f, 0.056f, 0.034f, 0.068f, 0.030f, 0.070f, 0.030f, 0.080f, 0f, 0.080f), 36, Vector3.zero, 'z', front);
            // ventilation slots around the rear and front housings
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                GameObject r1 = RCube(gr, "RanuraVentilacion", new Vector3(Mathf.Cos(a) * 0.060f, Mathf.Sin(a) * 0.060f, -0.040f), new Vector3(0.005f, 0.020f, 0.036f), new Color(0.03f, 0.03f, 0.03f));
                r1.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                float b2 = a + Mathf.PI / 14f;
                GameObject r2 = RCube(gr, "RanuraDelantera", new Vector3(Mathf.Cos(b2) * 0.058f, Mathf.Sin(b2) * 0.058f, 0.044f), new Vector3(0.005f, 0.016f, 0.012f), new Color(0.03f, 0.03f, 0.03f));
                r2.transform.localRotation = Quaternion.Euler(0f, 0f, b2 * Mathf.Rad2Deg);
            }
            // mounting ears with holes and bolts
            RCube(gr, "OrejaSuperior", new Vector3(0f, 0.070f, 0.046f), new Vector3(0.040f, 0.034f, 0.014f), front);
            Cyl(gr, "AgujeroOreja", new Vector3(0f, 0.076f, 0.046f), 0.016f, 0.016f, 'z', new Color(0.03f, 0.03f, 0.03f));
            RCube(gr, "OrejaInferior", new Vector3(0f, -0.070f, 0.040f), new Vector3(0.040f, 0.030f, 0.014f), front);
            Bolt(gr, "PernoOreja", new Vector3(0f, -0.072f, 0.047f), 0.018f, 'z', silver, 0.034f);
            RCube(gr, "OrejaTrasera", new Vector3(0f, -0.068f, -0.060f), new Vector3(0.036f, 0.028f, 0.012f), housing);
            // long through bolts (four)
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f;
                Stud(gr, "TornilloPasante", new Vector3(Mathf.Cos(a) * 0.048f, Mathf.Sin(a) * 0.048f, -0.088f), 0.014f, 0.012f, 'z', silver);
            }
            // grooved pulley, shaft and nut
            Rev(gr, "EjePolea", Profile(0f, 0.078f, 0.011f, 0.078f, 0.011f, 0.116f, 0f, 0.116f), 16, Vector3.zero, 'z', silver);
            Rev(gr, "PoleaAlternador", Profile(0f, 0.084f, 0.040f, 0.084f, 0.040f, 0.0865f, 0.0355f, 0.0885f, 0.040f, 0.0905f, 0.040f, 0.0935f, 0.0355f, 0.0955f, 0.040f, 0.0975f, 0.040f, 0.1005f, 0.0355f, 0.1025f, 0.040f, 0.1045f, 0.040f, 0.1085f, 0.034f, 0.1085f, 0f, 0.1085f), 36, Vector3.zero, 'z', silver);
            Stud(gr, "TuercaPolea", new Vector3(0f, 0f, 0.1175f), 0.024f, 0.014f, 'z', black);
            // regulator and connectors at the rear
            RCube(gr, "Regulador", new Vector3(0f, 0.012f, -0.092f), new Vector3(0.070f, 0.046f, 0.018f), black);
            RCube(gr, "Conector", new Vector3(0.030f, 0.030f, -0.108f), new Vector3(0.030f, 0.024f, 0.022f), new Color(0.04f, 0.04f, 0.05f));
            Stud(gr, "BorneBateria", new Vector3(-0.030f, 0.030f, -0.098f), 0.014f, 0.014f, 'z', copper);
            Rev(gr, "BotaBorne", Profile(0f, -0.098f, 0.018f, -0.098f, 0.015f, -0.112f, 0.009f, -0.118f, 0f, -0.118f), 16, new Vector3(-0.030f, 0.030f, 0f), 'z', red);
            // bracket on the block
            RCube(gr, "SoporteAlternador", new Vector3(0f, -0.088f, 0.020f), new Vector3(0.060f, 0.026f, 0.130f), block);
            KX = kx0;
            if (prop) return;

            // cable to the battery, from the B+ terminal at the back of the alternator (the belt is its own part: HoodTiming.cs)
            if (v8) { TubeO(t, "CableBateria", new[] { new Vector3(VAlt.x - 0.011f, VAlt.y + 0.041f, 0.218f), new Vector3(-0.505f, 0.490f, 0.170f), By(-0.570f, 0.455f, 0.095f), By(-0.588f, 0.440f, 0.000f) }, 0.007f, red); return; }
            TubeO(t, "CableBateria", new[] { new Vector3(-0.2615f, 0.27f, 0.17f), new Vector3(-0.36f, 0.30f, 0.10f), new Vector3(-0.42f, 0.32f, -0.20f) }, 0.007f, red);
        }

        // ---- turbocharger (prison bus): bolted beside the exhaust manifold on the right. The shaft runs front to back: the cast-iron
        //      turbine housing behind (fed by an elbow from the manifold, the downpipe leaving from its back), the bearing housing with its
        //      oil lines in the middle, the aluminum compressor in front (air filter cone on top, the charge pipe going over the valve cover
        //      to the front of the intake plenum) and the wastegate actuator. Placed in final engine space (no stretch), real width.
        static void Turbo(Transform t, bool prop)
        {
            float kx0 = KX; bool m0 = mapOff;
            KX = 1f; mapOff = true;
            try
            {
                Color cast = rust, cast2 = rust2, al = new Color(0.60f, 0.61f, 0.63f), al2 = new Color(0.50f, 0.51f, 0.53f);
                const float x = 0.43f, y = 0.45f;
                float zT = -0.20f, zC = -0.075f, zM = -0.14f;            // turbine, compressor and bearing housing along the shaft
                // turbine: snail housing (body + volute ring), inlet flange with its four nuts on the inboard side
                Cyl(t, "CarcasaTurbina", new Vector3(x, y, zT), 0.140f, 0.060f, 'z', cast);
                ObjMesh(t, "VolutaTurbina", Geo.Torus(0.068f, 0.020f, 26, 8), new Vector3(x, y, zT), RotAxis('z'), cast2);
                Cyl(t, "SalidaTurbina", new Vector3(x, y, zT - 0.042f), 0.070f, 0.026f, 'z', cast2);
                // the flange sticks out above and below the inlet pipe: its nuts sit well clear of it, easy to reach
                RCube(t, "BridaTurbo", new Vector3(0.345f, y, zT), new Vector3(0.012f, 0.165f, 0.085f), cast2);
                Cyl(t, "EntradaTurbina", new Vector3(0.375f, y, zT), 0.060f, 0.050f, 'x', cast);
                foreach (float sy in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        Bolt(t, "PernoTurbo", new Vector3(0.351f, y + sy * 0.064f, zT + sz * 0.026f), 0.016f, 'x', silver, 0.022f);
                // bearing housing (center section) with its oil fittings
                Cyl(t, "CuerpoCentral", new Vector3(x, y, zM), 0.060f, 0.070f, 'z', iron);
                Cyl(t, "AroCentral", new Vector3(x, y, zM - 0.030f), 0.090f, 0.010f, 'z', silver);
                Cyl(t, "AroCentral", new Vector3(x, y, zM + 0.030f), 0.090f, 0.010f, 'z', silver);
                Cyl(t, "RacorAceite", new Vector3(x, y + 0.040f, zM), 0.016f, 0.024f, 'y', copper);
                Cyl(t, "RetornoAceite", new Vector3(x, y - 0.040f, zM), 0.024f, 0.024f, 'y', iron);
                // compressor: aluminum housing, volute, inlet bell and the outlet going up
                Cyl(t, "CarcasaCompresor", new Vector3(x, y, zC), 0.160f, 0.050f, 'z', al);
                ObjMesh(t, "VolutaCompresor", Geo.Torus(0.078f, 0.022f, 26, 8), new Vector3(x, y, zC - 0.006f), RotAxis('z'), al2);
                Rev(t, "BocaCompresor", Profile(0f, 0f, 0.046f, 0f, 0.042f, 0.012f, 0.036f, 0.034f, 0f, 0.034f), 24, new Vector3(x, y, zC + 0.025f), 'z', al);
                Cyl(t, "SalidaCompresor", new Vector3(x + 0.050f, y + 0.070f, zC - 0.004f), 0.050f, 0.060f, 'y', al2);
                // wastegate actuator: a can on a bracket, its rod down to the turbine
                Cyl(t, "ValvulaAlivio", new Vector3(x + 0.085f, y + 0.020f, zM), 0.060f, 0.040f, 'x', black);
                Cable(t, new Vector3(x + 0.085f, y - 0.005f, zM), new Vector3(x + 0.060f, y - 0.040f, zT + 0.010f), 0.003f, silver);
                RCube(t, "SoporteAlivio", new Vector3(x + 0.072f, y + 0.020f, zM + 0.004f), new Vector3(0.006f, 0.050f, 0.040f), iron);
                if (prop) return;

                // elbow from the exhaust manifold to the turbine inlet, downpipe from the turbine to the back
                TubeO(t, "CodoTurbo", new[] { new Vector3(0.285f, 0.415f, zM), new Vector3(0.315f, 0.440f, zT + 0.020f), new Vector3(0.345f, y, zT) }, 0.026f, cast);
                TubeO(t, "TuboBajada", new[] { new Vector3(x, y, zT - 0.050f), new Vector3(x + 0.010f, y - 0.080f, zT - 0.110f), new Vector3(x - 0.010f, 0.200f, -0.440f), new Vector3(x - 0.030f, 0.080f, -0.720f) }, 0.030f, cast);
                // oil feed from the block and return to the pan
                TubeO(t, "AceiteTurbo", new[] { new Vector3(0.20f, 0.360f, zM + 0.02f), new Vector3(0.30f, 0.560f, zM + 0.01f), new Vector3(x, y + 0.055f, zM) }, 0.0045f, silver);
                TubeO(t, "RetornoTurbo", new[] { new Vector3(x, y - 0.052f, zM), new Vector3(0.36f, 0.250f, zM + 0.02f), new Vector3(0.24f, 0.175f, zM + 0.04f) }, 0.009f, rubber);
                // air: a cone filter on top of the compressor inlet, and the charge pipe over the valve cover to the plenum. The pipe goes up
                // behind the filter, 6 cm clear of it (it ran through the filter, the user)
                TubeO(t, "MangueraFiltroTurbo", new[] { new Vector3(x, y, zC + 0.055f), new Vector3(x, y + 0.060f, zC + 0.110f), new Vector3(x, y + 0.160f, zC + 0.120f) }, 0.032f, rubber);
                Rev(t, "FiltroConico", Profile(0f, 0f, 0.040f, 0f, 0.052f, 0.020f, 0.044f, 0.110f, 0f, 0.110f), 24, new Vector3(x, y + 0.165f, zC + 0.120f), 'y', new Color(0.55f, 0.12f, 0.10f));
                Cyl(t, "TapaFiltroConico", new Vector3(x, y + 0.278f, zC + 0.120f), 0.088f, 0.008f, 'y', silver);
                TubeO(t, "TuboPresion", new[] { new Vector3(x + 0.050f, y + 0.100f, zC - 0.004f), new Vector3(x + 0.038f, 0.680f, -0.110f), new Vector3(0.24f, 0.785f, -0.030f), new Vector3(-0.09f, 0.785f, 0.130f), new Vector3(-0.24f, 0.705f, 0.212f), new Vector3(-0.265f, 0.645f, 0.236f) }, 0.028f, al2);
                foreach (Vector3 cp in new[] { new Vector3(x + 0.050f, y + 0.100f, zC - 0.004f), new Vector3(x, y + 0.155f, zC + 0.120f) })
                    Cyl(t, "AbrazaderaTurbo", cp, 0.066f, 0.010f, 'y', silver);
            }
            finally { KX = kx0; mapOff = m0; }
        }

        // ---- what is connected to a part (hoses, lines, cables) goes away with it: left behind it would hang in the air
        readonly GameObject[] attachGO = new GameObject[Parts.Count];

        void Attachments(Transform g)
        {
            if (v8) { V8Attachments(g); return; }
            if (stroke) { StrokeAttachments(g); return; }
            if (l6) { SixAttachments(g); return; }
            Attach(g, Parts.Head, "MangueraSuperior", "AbrazaderaManguera", "MangueraCalefaccion", "VacioDistribuidor", "VacioServo", "VacioValvula",
                   "VacioRegulador", "VacioCanister", "ArbolVacio", "CombustibleEntrada", "CombustibleRetorno", "CableAcelerador",
                   "Catalizador", "CatalizadorBorde", "AroCatalizador", "SondaO2Tuerca", "SondaO2TuercaArandela", "SondaO2", "CableSondaO2", "FichaSondaO2",
                   // the air filter box, held by the hose of the throttle body (it was left floating beside the engine, the user)
                   "CajaFiltroAire", "TapaFiltroAire", "BrocheFiltroAire", "MedidorCaudal", "ConectorMedidor", "TomaAire");
            Attach(g, Parts.AcCompressor, "LineaACAlta", "LineaACBaja", "AbrazaderaLineaAC", "LineaAireCompresor", "AbrazaderaLineaAire");
            Attach(g, Parts.Starter, "CableArranque");
        }

        void Attach(Transform g, int part, params string[] names)
        {
            var set = new HashSet<string>(names);
            var list = new List<Transform>();
            for (int i = 0; i < g.childCount; i++)
            {
                Transform c = g.GetChild(i);
                if (set.Contains(c.name)) list.Add(c);
            }
            if (list.Count == 0) return;
            var box = new GameObject("Conexiones_" + Parts.NameIn[part]);
            box.transform.SetParent(g, false);
            foreach (Transform c in list) c.SetParent(box.transform, true);
            attachGO[part] = box;
        }

        // ---- what you see when a part is missing: cylinders, studs and rocker arms
        void Internal(Transform g)
        {
            boresGO = new GameObject("Cilindros");
            boresGO.transform.SetParent(g, false);
            for (int i = 0; i < NC; i++)
            {
                // cylinder: dark opening with the liner ring and the aluminum piston with its rings, a little lower down
                Cyl(boresGO.transform, "Camisa", new Vector3(0f, 0.4015f, Zc(i)), 0.104f, 0.004f, 'y', new Color(0.03f, 0.03f, 0.03f));
                ObjMesh(boresGO.transform, "AroCamisa", Geo.Torus(0.052f, 0.004f, 28, 8), new Vector3(0f, 0.4035f, Zc(i)), Quaternion.identity, new Color(0.50f, 0.50f, 0.48f));
                Cyl(boresGO.transform, "AroPiston", new Vector3(0f, 0.4040f, Zc(i)), 0.088f, 0.002f, 'y', new Color(0.12f, 0.12f, 0.12f));
                Cyl(boresGO.transform, "Piston", new Vector3(0f, 0.4050f, Zc(i)), 0.078f, 0.003f, 'y', aluminum);
                Cyl(boresGO.transform, "BulonPiston", new Vector3(0f, 0.4068f, Zc(i)), 0.018f, 0.002f, 'y', silver);
            }
            studsGO = new GameObject("PernosCulata");
            studsGO.transform.SetParent(g, false);
            for (int i = 0; i <= NC; i++)
            {
                Cyl(studsGO.transform, "HeadStud", new Vector3(0.15f, 0.41f, Zs(i)), 0.022f, 0.02f, 'y', silver);
                Cyl(studsGO.transform, "HeadStud", new Vector3(-0.15f, 0.41f, Zs(i)), 0.022f, 0.02f, 'y', silver);
            }
            rockersGO = new GameObject("Balancines");
            rockersGO.transform.SetParent(g, false);
            Transform b = rockersGO.transform;
            Cube(b, "SoporteArbol", new Vector3(0f, 0.552f, 0f), new Vector3(0.30f, 0.02f, 0.56f), headC);
            // lower halves of the camshaft bearings (the camshaft and its caps are a part: HoodTiming.cs)
            for (int j = 0; j <= NC; j++)
            {
                RCube(b, "AsientoLeva", new Vector3(0f, 0.5735f, Zs(j)), new Vector3(0.096f, 0.023f, 0.026f), alum);
            }
            for (int i = 0; i < NC; i++)
            {
                Cube(b, "Balancin", new Vector3(0.075f, 0.572f, Zc(i) - 0.03f), new Vector3(0.05f, 0.025f, 0.03f), aluminum);
                Cube(b, "Balancin", new Vector3(-0.075f, 0.572f, Zc(i) + 0.03f), new Vector3(0.05f, 0.025f, 0.03f), aluminum);
                Cyl(b, "ResorteValvula", new Vector3(0.11f, 0.565f, Zc(i) - 0.03f), 0.03f, 0.04f, 'y', rust);
                Cyl(b, "ResorteValvula", new Vector3(-0.11f, 0.565f, Zc(i) + 0.03f), 0.03f, 0.04f, 'y', rust);
            }
        }

        // ---- battery, tray and cables (the battery is a game item)
        void Battery(Transform g)
        {
            bool bay = v8 || l6;                                                    // those engines have a bay with measures of its own
            Vector3 bpos = v8 ? V8BatteryAt() : l6 ? SixBatteryAt() : new Vector3(0.58f, 0.42f, 0.30f);   // at radiator height (the V8: ahead of the radiator; the six: by the firewall)
            if (v8) V8BatteryTray(g, bpos); else if (l6) SixBatteryTray(g, bpos); else BatteryTray(g, bpos);

            batteryGO = new GameObject("Bateria");
            batteryGO.transform.SetParent(g, false);
            batteryGO.transform.localPosition = bay ? By(bpos) : bpos;
            if (bay) batteryGO.transform.localScale = new Vector3(vs, vs, vs);
            if (l6) batteryGO.transform.localRotation = SixBatteryTurn;
            Transform b = batteryGO.transform;
            Cube(b, "Caja", Vector3.zero, new Vector3(0.34f, 0.20f, 0.22f), new Color(0.08f, 0.10f, 0.16f));
            Cube(b, "Tapa", new Vector3(0f, 0.105f, 0f), new Vector3(0.35f, 0.02f, 0.23f), new Color(0.16f, 0.18f, 0.24f));
            Cyl(b, "BorneMas", new Vector3(-0.10f, 0.14f, 0.08f), 0.04f, 0.05f, 'y', new Color(0.60f, 0.08f, 0.08f));
            Cyl(b, "BorneMenos", new Vector3(0.10f, 0.14f, 0.08f), 0.04f, 0.05f, 'y', new Color(0.12f, 0.12f, 0.12f));
            Cube(b, "Etiqueta", new Vector3(0f, 0.02f, -0.116f), new Vector3(0.22f, 0.10f, 0.005f), new Color(0.75f, 0.70f, 0.20f));
            for (int i = 0; i < 3; i++)
                Cyl(b, "TaponCelda", new Vector3(-0.09f + i * 0.09f, 0.12f, -0.05f), 0.035f, 0.01f, 'y', new Color(0.25f, 0.27f, 0.32f));
            batteryGO.SetActive(false);
        }

        static void BatteryTray(Transform g, Vector3 bpos)
        {
            Cube(g, "BandejaBateria", bpos + new Vector3(0f, -0.07f, 0f), new Vector3(0.40f, 0.03f, 0.28f), new Color(0.10f, 0.10f, 0.11f));
            if (diesel)
            {
                // the bus: no floor plate (it cut through the axle), the tray hangs from the frame rail
                Cube(g, "SoporteBateria", new Vector3(bpos.x, 0.270f, bpos.z), new Vector3(0.05f, 0.150f, 0.05f), new Color(0.12f, 0.12f, 0.13f));
                Cube(g, "BrazoBateria", new Vector3(0.5615f, 0.205f, bpos.z), new Vector3(0.090f, 0.030f, 0.07f), new Color(0.12f, 0.12f, 0.13f));
            }
            else Cube(g, "SoporteBateria", new Vector3(bpos.x, (bpos.y - 0.07f) * 0.5f, bpos.z), new Vector3(0.05f, bpos.y - 0.08f, 0.05f), new Color(0.12f, 0.12f, 0.13f));
            if (!diesel) Cube(g, "PieSoporte", new Vector3(bpos.x, 0.03f, bpos.z), new Vector3(0.22f, 0.02f, 0.22f), new Color(0.12f, 0.12f, 0.13f));
            Cube(g, "ReborBandeja", bpos + new Vector3(0f, -0.045f, 0.14f), new Vector3(0.40f, 0.03f, 0.02f), new Color(0.10f, 0.10f, 0.11f));
            Cable(g, bpos + new Vector3(-0.16f, -0.05f, -0.10f), bpos + new Vector3(-0.16f, 0.12f, -0.10f), 0.006f, aluminum);   // hold-down clamp
            Cable(g, bpos + new Vector3(0.16f, -0.05f, -0.10f), bpos + new Vector3(0.16f, 0.12f, -0.10f), 0.006f, aluminum);
            Vector3 terminalMore = bpos + new Vector3(-0.10f, 0.12f, 0.08f);
            Vector3 terminalMinus = bpos + new Vector3(0.10f, 0.12f, 0.08f);
            // positive cable to the starter (left side of the engine): along the right fender and over the bell housing
            // (on the bus it goes outside the turbo: straight back it ran through the compressor)
            if (diesel)
                TubeO(g, "CableArranque", new[] { terminalMore, new Vector3(0.50f, 0.590f, 0.30f), new Vector3(0.58f, 0.575f, PreZ(0.14f)), new Vector3(0.620f, 0.50f, PreZ(-0.05f)), new Vector3(0.600f, 0.47f, PreZ(-0.30f)), new Vector3(0.45f, 0.50f, -0.37f), new Vector3(0.0f, 0.70f, -0.38f), new Vector3(-0.20f, 0.58f, -0.38f), new Vector3(-0.25f, 0.36f, -0.37f), new Vector3(-0.237f, 0.206f, PreZ(-0.182f + MapZ(-0.318f) + 0.318f)) }, 0.008f, red);
            else TubeO(g, "CableArranque", new[] { terminalMore, terminalMore + new Vector3(-0.02f, 0.05f, -0.08f), new Vector3(0.45f, 0.47f, 0.05f), new Vector3(0.40f, 0.50f, -0.45f), new Vector3(0.0f, 0.60f, -0.60f), new Vector3(-0.24f, 0.30f, -0.40f), new Vector3(-0.237f, 0.206f, ZK == 1f ? -0.182f : PreZ(-0.182f + MapZ(-0.318f) + 0.318f)) }, 0.008f, red);   // to the solenoid (on the bus it moved back with the starter)
            Cable(g, terminalMinus, new Vector3(0.20f, 0.30f, -0.10f), 0.014f, rubber);
        }

        // ------------------------------------------------------------------ loose part (object on the ground)

        /// <summary>A physical object shaped like the part, which can be left on the ground and picked up.</summary>
        public static GameObject CreateObject(int type) { return CreateObject(type, 0); }

        /// <summary>The part as an object. 'level' is how worn it looks (0 new .. 3 ruined, see LevelOf): the colors age and oil / rust marks are added.</summary>
        public static GameObject CreateObject(int type, int level)
        {
            ageLevel = Mathf.Clamp(level, 0, 3);
            try { return CreateObjectNow(type, ageLevel); }
            finally { ageLevel = 0; }
        }

        static GameObject CreateObjectNow(int type, int level)
        {
            lowDetail = false;                       // a part as an object always has full detail
            var rootObj = new GameObject("WV_Part_" + Parts.Names[type]);
            var inner = new GameObject("Modelo").transform;
            inner.SetParent(rootObj.transform, false);

            int slot = Parts.Slot(type);
            bool bus = Parts.BusType(type);          // a part of the bus's diesel: built 6-cylinder, in its colors
            making = Parts.KindOf(type);
            KX = light ? 1f : WidthCore;
            if (bus) { NC = 6; ZK = 1.5f; mapRoot = inner; mapOff = false; Diesel(true); }
            try
            {
                if (v8) V8Part(inner, slot, true);
                else if (stroke) StrokePart(inner, slot, true);
                else if (l6) SixPart(inner, slot, true);
                else switch (slot)
                {
                    case Parts.Alternator: Alternator(inner, true); break;
                    case Parts.SparkPlugs: if (bus) Injectors(inner, true); else SparkPlugs(inner, true); break;
                    case Parts.Cables: if (bus) InjectionLines(inner); else Cables(inner, true); break;
                    case Parts.GlowPlugs: GlowPlugs(inner); break;
                    case Parts.Cap: Cap(inner); break;
                    case Parts.Head: Head(inner, true); break;
                    case Parts.Camshaft: Camshaft(inner); break;
                    case Parts.TimingBelt: TimingBelt(inner, true); break;
                    case Parts.TimingCover: TimingCover(inner); break;
                    case Parts.AccBelt: AccBelt(inner); break;
                    case Parts.AcCompressor: AcCompressor(inner); break;
                    case Parts.Starter: Starter(inner); break;
                    case Parts.Fan: Fan(inner); break;
                    case Parts.Turbo: Turbo(inner, true); break;
                    default: Gasket(inner); break;
                }
            }
            finally { KX = 1f; making = Parts.Four; if (bus) { NC = 4; ZK = 1f; mapRoot = null; Diesel(false); } }
            if (level > 0) Weather(inner, slot, level);
            MergeAll(inner);

            // center the model, at the size it has on the engine
            Renderer[] rs = inner.GetComponentsInChildren<Renderer>(true);
            Bounds b = Limits(rs);
            // every part is exactly as big as when mounted: one scale per engine (they used to have a size of their own each, and the 4-cylinder
            // head came out bigger than the 6-cylinder one, the user). The pickups and cars share their parts: the pickup's engine size is used
            int kind = Parts.KindOf(type);
            float k = kind == Parts.Eight || kind == Parts.Modern ? Built.LooseV8 : kind == Parts.Stroke ? Built.SundaySize : kind == Parts.Six ? Built.FosterG1Size : Settings.Tune(bus ? VehKind.Bus : VehKind.Truck).engineSize;
            inner.localScale = new Vector3(k, k, k);
            inner.localPosition = -b.center * k;

            // no physics: it stays exactly where you leave it (with physics it sank into the ground and got lost)
            return rootObj;
        }

        /// <summary>Single mesh (one submesh per color) with the part's model, to put on a game object.</summary>
        public static void BuildMesh(int type, int level, out Mesh meshObj, out Material[] materialsOut)
        {
            GameObject o = CreateObject(type, level);
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var order = new List<Material>();
            Matrix4x4 aLocal = o.transform.worldToLocalMatrix;
            foreach (MeshFilter mf in o.GetComponentsInChildren<MeshFilter>(true))
            {
                MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mf.sharedMesh == null || mr.sharedMaterial == null) continue;
                Material m = mr.sharedMaterial;
                if (!groups.ContainsKey(m)) { groups[m] = new List<CombineInstance>(); order.Add(m); }
                var ci = new CombineInstance();
                ci.mesh = mf.sharedMesh;
                ci.subMeshIndex = 0;
                ci.transform = aLocal * mf.transform.localToWorldMatrix;
                groups[m].Add(ci);
            }
            var segments = new List<CombineInstance>();
            foreach (Material m in order)
            {
                var sub = new Mesh();
                sub.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                sub.CombineMeshes(groups[m].ToArray(), true, true);
                var ci = new CombineInstance();
                ci.mesh = sub;
                ci.subMeshIndex = 0;
                ci.transform = Matrix4x4.identity;
                segments.Add(ci);
            }
            meshObj = new Mesh();
            meshObj.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            meshObj.CombineMeshes(segments.ToArray(), false, false);
            meshObj.hideFlags = HideFlags.DontUnloadUnusedAsset;
            materialsOut = order.ToArray();
            UnityEngine.Object.Destroy(o);
        }

        /// <summary>Half the height of the object (to rest it on the ground).</summary>
        public static float SemiHeight(GameObject go)
        {
            Bounds b = Limits(go.GetComponentsInChildren<Renderer>(true));
            return Mathf.Max(0.03f, b.extents.y);
        }

        // ------------------------------------------------------------------ shapes

        internal static Material Mat(Color c)
        {
            int k = ((int)(c.r * 255f) << 16) | ((int)(c.g * 255f) << 8) | (int)(c.b * 255f) | (ageLevel << 24);
            Material m;
            if (materials.TryGetValue(k, out m) && m != null) return m;

            if (!shaderSearched)
            {
                shaderSearched = true;
                string[] candidates = { "Legacy Shaders/Diffuse", "Standard", "Sprites/Default", "UI/Default", "Unlit/Color" };
                foreach (string n in candidates)
                {
                    Shader s = Shader.Find(n);
                    if (s != null) { shader = s; break; }
                }
                MelonLoader.MelonLogger.Msg("[Hood] engine shader: " + (shader != null ? shader.name : "none (a game material is copied)"));
            }

            if (shader != null) m = new Material(shader);
            else
            {
                if (template == null)
                {
                    foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
                        if (r != null && r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("truck")) { template = r.sharedMaterial; break; }
                }
                m = template != null ? new Material(template) : new Material(Shader.Find("Hidden/Internal-Colored"));
                try { m.mainTexture = null; } catch (Exception) { }
            }
            m.color = Paint.TurnOff(ageLevel > 0 ? Aged(c, LevelCond[ageLevel]) : c);
            try { Texture2D pt = Paint.Textura(); if (pt != null) m.mainTexture = pt; } catch (Exception) { }
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            materials[k] = m;
            return m;
        }

        static GameObject Shape(Transform parent, PrimitiveType type, string names, Vector3 pos, Vector3 sc, Color c)
        {
            GameObject o = GameObject.CreatePrimitive(type);
            o.name = names;
            Collider col = o.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = pos;
            o.transform.localScale = sc;
            Renderer r = o.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = Mat(c);
            return o;
        }

        // ------------------------------------------------------------------ higher-quality shapes (see Geo.cs)

        static Quaternion RotAxis(char axis)
        {
            if (axis == 'x') return Quaternion.Euler(0f, 0f, -90f);
            if (axis == 'z') return Quaternion.Euler(90f, 0f, 0f);
            return Quaternion.identity;
        }

        // ---- the 6-cylinder engine of the prison bus: the same engine, built longer. While Build runs for the bus, NC = 6 and the z of
        //      everything placed in engine space goes through MapZ: the front (pulleys, belts, fan, radiator: z >= ZF) stays where it is, the
        //      cylinder zone (ZR..ZF) stretches 1.5 times backwards and what is behind it (bell housing, gearbox, firewall) moves back 0.28 m.
        //      Small pieces keep their size (only their place moves); long ones (block, head, cover, rails, manifolds) stretch with the zone.
        //      The loops over the cylinders use NC with Zc / Zs, which give the place BEFORE the stretch. With ZK = 1 nothing changes.
        static int NC = 4;
        static float ZK = 1f;
        const float ZF = 0.28f, ZR = -0.28f;
        static Transform mapRoot;
        static bool mapOff;

        static float MapZ(float z)
        {
            if (ZK == 1f || z >= ZF) return z;
            if (z >= ZR) return ZF - (ZF - z) * ZK;
            return z - (ZF - ZR) * (ZK - 1f);
        }
        static float PreZ(float z) { return ZK == 1f ? z : ZF - (ZF - z) / ZK; }
        /// <summary>Place of cylinder i (0 = the rearmost), as given to the shapes (before the stretch).</summary>
        static float Zc(int i) { return PreZ(0.21f - (NC - 1 - i) * 0.14f); }
        /// <summary>Place of the j-th bolt / journal line between and around the cylinders (0..NC).</summary>
        static float Zs(int j) { return PreZ(0.28f - (NC - j) * 0.14f); }

        /// <summary>The shape is placed in engine space (directly under the engine group, or under parts / groups that sit at its origin).</summary>
        static bool Mapped(Transform parent)
        {
            if (ZK == 1f || mapOff || mapRoot == null) return false;
            for (Transform p = parent; p != null; p = p.parent)
            {
                if (p == mapRoot) return true;
                if (p.localPosition != Vector3.zero || p.localRotation != Quaternion.identity || p.localScale != Vector3.one) return false;
            }
            return false;
        }

        /// <summary>Center and length along z through the stretch: long pieces stretch, short ones only move.</summary>
        static void MapSpan(ref float zc, ref float len)
        {
            if (len > 0.25f)
            {
                float a = MapZ(zc - len * 0.5f), b = MapZ(zc + len * 0.5f);
                zc = (a + b) * 0.5f; len = b - a;
            }
            else zc = MapZ(zc);
        }

        static GameObject ObjMesh(Transform parent, string names, Mesh m, Vector3 pos, Quaternion rot, Color c)
        {
            if (Mapped(parent))
            {
                // a mesh placed at the origin carries its own engine-space geometry (the belts): its points are mapped, not its place
                if (pos == Vector3.zero && rot == Quaternion.identity) m = MapMesh(m);
                else pos.z = MapZ(pos.z);
            }
            return ObjMeshRaw(parent, names, m, pos, rot, c);
        }

        static Mesh MapMesh(Mesh m)
        {
            Mesh copy = UnityEngine.Object.Instantiate(m);
            var vs = copy.vertices;
            for (int i = 0; i < vs.Length; i++) { Vector3 v = vs[i]; v.z = MapZ(v.z); vs[i] = v; }
            copy.vertices = vs;
            copy.RecalculateBounds();
            return copy;
        }

        // ---- the prison bus's engine is a DIESEL: painted green cast iron instead of the grey block and aluminum head, a black valve
        //      cover, and no ignition (injectors, a common rail, a high-pressure pump and glow plugs instead of spark plugs, wires and distributor)
        static bool diesel;

        static void Diesel(bool on)
        {
            diesel = on;
            block = on ? new Color(0.15f, 0.22f, 0.17f) : new Color(0.17f, 0.18f, 0.19f);
            headC = on ? new Color(0.19f, 0.27f, 0.21f) : new Color(0.24f, 0.25f, 0.26f);
            alum = on ? new Color(0.24f, 0.33f, 0.26f) : new Color(0.56f, 0.57f, 0.59f);
        }

        /// <summary>Injectors (bus): screwed into the head where the spark plugs go, a steel body with its hex, the fuel inlet on top and
        /// the leak-off stub. The hex keeps the spark plug's name so the same unscrewing works.</summary>
        static void Injectors(Transform t, bool prop)
        {
            Color steel = new Color(0.52f, 0.53f, 0.55f), dark = new Color(0.16f, 0.16f, 0.17f), brass = new Color(0.66f, 0.50f, 0.22f);
            for (int i = 0; i < NC; i++)
            {
                float z = prop ? (i - (NC - 1) * 0.5f) * 0.075f : Zc(i);
                float x = 0.205f;
                Rev(t, "RoscaInyector", Profile(0f, 0f, 0.0075f, 0f, 0.0075f, 0.022f, 0f, 0.022f), 14, new Vector3(x, 0.532f, z), 'y', steel);
                Cyl(t, "ToberaInyector", new Vector3(x, 0.528f, z), 0.006f, 0.010f, 'y', dark);
                Stud(t, "TuercaBujia", new Vector3(x, 0.559f, z), 0.032f, 0.016f, 'y', silver);
                Cyl(t, "CuerpoInyector", new Vector3(x, 0.586f, z), 0.026f, 0.038f, 'y', steel);
                Cyl(t, "CollarInyector", new Vector3(x, 0.607f, z), 0.031f, 0.006f, 'y', dark);
                Cyl(t, "CabezaInyector", new Vector3(x, 0.619f, z), 0.020f, 0.018f, 'y', steel);
                Cyl(t, "EntradaInyector", new Vector3(x, 0.632f, z), 0.010f, 0.012f, 'y', brass);
                Cyl(t, "RetornoInyector", new Vector3(x - 0.017f, 0.613f, z), 0.007f, 0.016f, 'x', brass);
            }
        }

        /// <summary>Injection lines (bus): the common rail along the exhaust side of the head, one steel line from it to each injector with
        /// its nut on the injector's inlet (the nuts are what you loosen), the rail's brackets and pressure sensor.</summary>
        static void InjectionLines(Transform t)
        {
            Color steel = new Color(0.58f, 0.59f, 0.61f), rail = new Color(0.40f, 0.41f, 0.43f);
            const float rx = 0.262f, ry = 0.600f;
            float z0 = Zc(0) - 0.05f, z1 = Zc(NC - 1) + 0.05f;
            Cyl(t, "RielComun", new Vector3(rx, ry, (z0 + z1) * 0.5f), 0.024f, z1 - z0, 'z', rail);
            Cyl(t, "TapaRiel", new Vector3(rx, ry, z1 + 0.008f), 0.028f, 0.016f, 'z', silver);
            Cyl(t, "SensorRiel", new Vector3(rx, ry, z0 - 0.012f), 0.026f, 0.024f, 'z', black);
            for (int j = 1; j < NC; j += 2)
                RCube(t, "SoporteRiel", new Vector3(rx - 0.012f, ry - 0.022f, Zs(j)), new Vector3(0.030f, 0.012f, 0.022f), iron);
            for (int i = 0; i < NC; i++)
            {
                float z = Zc(i);
                Cyl(t, "SalidaRiel", new Vector3(rx, ry + 0.016f, z), 0.012f, 0.012f, 'y', silver);
                TubeO(t, "LineaInyeccion", new[] { new Vector3(rx, ry + 0.020f, z), new Vector3(rx - 0.006f, 0.662f, z), new Vector3(0.222f, 0.668f, z), new Vector3(0.205f, 0.652f, z) }, 0.0035f, steel);
                Stud(t, "TuercaLinea", new Vector3(0.205f, 0.640f, z), 0.016f, 0.012f, 'y', silver);
            }
        }

        /// <summary>Glow plugs (bus): one per cylinder, standing in the edge of the head on the intake side, in the open gap between the valve
        /// cover and the intake plenum. A copper bar clipped onto their terminals joins them; it is held by two big nuts facing up: they are
        /// what you loosen (there used to be six small ones low between the intake runners: tedious, the user).</summary>
        static void GlowPlugs(Transform t)
        {
            Color bar = new Color(0.62f, 0.38f, 0.16f), steel = new Color(0.58f, 0.59f, 0.61f), cap = new Color(0.07f, 0.07f, 0.08f);
            const float x = -0.2154f, top = 0.600f;                                        // top = upper face of the bar
            float back = 0.04f;                                                            // clear of the thermostat housing and its hose (front)
            for (int i = 0; i < NC; i++)
            {
                float z = Zc(i) - back;
                Stud(t, "HexCalentador", new Vector3(x, 0.571f, z), 0.018f, 0.012f, 'y', silver);
                Cyl(t, "CuerpoCalentador", new Vector3(x, 0.586f, z), 0.011f, 0.020f, 'y', steel);
                Rev(t, "CapuchonCalentador", Profile(0f, 0f, 0.0085f, 0f, 0.0085f, 0.008f, 0.0065f, 0.012f, 0f, 0.013f), 16, new Vector3(x, top, z), 'y', cap);
            }
            float za = Zc(0) - back, zb = Zc(NC - 1) - back;
            Cube(t, "BarraCalentadores", new Vector3(x, top - 0.0015f, (za + zb) * 0.5f), new Vector3(0.0205f, 0.003f, zb - za + 0.018f), bar);
            // the nuts, between two plugs each: not further forward, where the turbo's charge pipe hides them from someone in front of the bus
            foreach (float z in new[] { (Zc(1) + Zc(2)) * 0.5f - back, (Zc(NC - 3) + Zc(NC - 2)) * 0.5f - back })
            {
                Cyl(t, "PosteCalentadores", new Vector3(x, 0.577f, z), 0.017f, 0.040f, 'y', iron);
                BoltQ(t, "TuercaCalentador", new Vector3(x, top, z), 0.021f, Quaternion.identity, silver, 0.018f);
            }
            // feed wire: from a ring terminal on the bar's rear end back to the firewall
            Cyl(t, "TerminalCalentadores", new Vector3(x, top + 0.001f, za - 0.004f), 0.013f, 0.003f, 'y', silver);
            TubeO(t, "CableCalentadores", new[] { new Vector3(x, top + 0.003f, za - 0.006f), new Vector3(x, top + 0.012f, za - 0.028f), new Vector3(x - 0.010f, 0.600f, -0.340f), new Vector3(x - 0.022f, 0.585f, -0.420f) }, 0.0045f, red);
        }

        /// <summary>What a diesel has bolted on for good instead of the distributor and the coil: the high-pressure pump on the back of the
        /// head (driven by the camshaft) with its line to the rail, and the fuel filter with its hoses.</summary>
        static void DieselLocked(Transform g)
        {
            Color pump = new Color(0.22f, 0.23f, 0.24f), steel = new Color(0.58f, 0.59f, 0.61f);
            Cyl(g, "BombaAltaPresion", new Vector3(0.12f, 0.505f, -0.355f), 0.085f, 0.11f, 'y', pump);
            Cyl(g, "BaseBomba", new Vector3(0.12f, 0.45f, -0.345f), 0.095f, 0.03f, 'z', iron);
            RCube(g, "CabezaBomba", new Vector3(0.12f, 0.570f, -0.355f), new Vector3(0.060f, 0.026f, 0.060f), silver);
            Cyl(g, "ValvulaBomba", new Vector3(0.167f, 0.530f, -0.355f), 0.022f, 0.030f, 'x', black);
            TubeO(g, "LineaAltaPresion", new[] { new Vector3(0.12f, 0.584f, -0.355f), new Vector3(0.18f, 0.626f, -0.340f), new Vector3(0.262f, 0.614f, Zc(0) - 0.065f) }, 0.0045f, steel);
            // fuel filter where the coil was: a cream canister under a cast head, and the hose to the pump
            Cyl(g, "FiltroGasoil", new Vector3(-0.005f, 0.552f, -0.338f), 0.075f, 0.12f, 'y', new Color(0.78f, 0.74f, 0.62f));
            Cyl(g, "CabezalFiltro", new Vector3(-0.005f, 0.622f, -0.338f), 0.088f, 0.022f, 'y', iron);
            RCube(g, "SoporteFiltro", new Vector3(-0.005f, 0.495f, -0.345f), new Vector3(0.07f, 0.014f, 0.07f), iron);
            TubeO(g, "MangueraFiltro", new[] { new Vector3(0.025f, 0.630f, -0.338f), new Vector3(0.070f, 0.645f, -0.345f), new Vector3(0.105f, 0.575f, -0.350f) }, 0.006f, rubber);
            TubeO(g, "MangueraTanque", new[] { new Vector3(-0.035f, 0.630f, -0.338f), new Vector3(-0.080f, 0.625f, -0.360f), new Vector3(-0.100f, 0.560f, -0.420f) }, 0.006f, rubber);
        }

        static GameObject ObjMeshRaw(Transform parent, string names, Mesh m, Vector3 pos, Quaternion rot, Color c)
        {
            var o = new GameObject(names);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = new Vector3(pos.x * KX, pos.y, pos.z);
            o.transform.localRotation = rot;
            o.AddComponent<MeshFilter>().sharedMesh = m;
            o.AddComponent<MeshRenderer>().sharedMaterial = Mat(c);
            return o;
        }

        /// <summary>Box with rounded edges.</summary>
        static GameObject RCube(Transform parent, string names, Vector3 pos, Vector3 size, Color c)
        {
            size.x *= KX;
            if (Mapped(parent)) MapSpan(ref pos.z, ref size.z);
            float small = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), r = Mathf.Min(0.008f, small * 0.35f);
            return ObjMeshRaw(parent, names, Geo.Box(size, r, light ? (small > 0.045f ? 2 : 1) : 3), pos, Quaternion.identity, c);      // the V8 has many more pieces: simpler edges
        }

        /// <summary>Hex bolt head / nut with a thin washer (decoration: the bolts you can loosen use Bolt). 'length' is the total height; points toward 'axis'.</summary>
        static GameObject Stud(Transform parent, string names, Vector3 pos, float diam, float length, char axis, Color c)
        {
            Quaternion rot = RotAxis(axis);
            Vector3 dir = rot * Vector3.up;
            GameObject cab = ObjMesh(parent, names, Geo.Prism(6, diam * 0.5f, length * 0.78f, diam * 0.07f), pos + dir * (length * 0.11f), rot, c);
            ObjMesh(parent, names + "Arandela", Geo.Prism(Sides(light ? 12 : 20), diam * 0.56f, length * 0.22f, 0.0004f), pos - dir * (length * 0.39f), rot, new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f));
            return cab;
        }

        /// <summary>Surface of revolution: the profile (radius, height) rotates around the given axis.</summary>
        static GameObject Rev(Transform parent, string names, Vector2[] profile, int sides, Vector3 pos, char axis, Color c)
        {
            if (Mapped(parent))
            {
                // along z (pulleys, collectors, the plenum): the profile's height is its length; a long one stretches with the engine
                float y0 = float.MaxValue, y1 = float.MinValue;
                if (axis == 'z') foreach (Vector2 p in profile) { y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
                if (axis == 'z' && y1 - y0 > 0.25f)
                {
                    float a = MapZ(pos.z + y0), b = MapZ(pos.z + y1), k = (b - a) / (y1 - y0);
                    var q = new Vector2[profile.Length];
                    for (int i = 0; i < q.Length; i++) q[i] = new Vector2(profile[i].x, (profile[i].y - y0) * k);
                    profile = q;
                    pos.z = a;
                }
                else pos.z = MapZ(pos.z);
            }
            return ObjMeshRaw(parent, names, Geo.Revolution(profile, Sides(sides), true, false, null), pos, RotAxis(axis), c);
        }

        /// <summary>Tube / hose / cable that curves smoothly through the points.</summary>
        static GameObject TubeO(Transform parent, string names, Vector3[] pts, float radius, Color c)
        {
            bool map = Mapped(parent);
            var q = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++) q[i] = new Vector3(pts[i].x * KX, pts[i].y, map ? MapZ(pts[i].z) : pts[i].z);
            if (map) { q = AtWall(q, radius); if (q == null) return null; }
            return ObjMeshRaw(parent, names, lowDetail ? Geo.Tube(q, radius, 6, 3) : Geo.Tube(q, radius, 10, 6), Vector3.zero, Quaternion.identity, c);
        }

        static Vector2[] Profile(params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return p;
        }

        // Lateral compression of the engine (an inline-4 engine is narrow): applied to the positions and measurements on X.
        const float WidthCore = 0.78f;
        static float KX = 1f;

        static GameObject Cube(Transform parent, string names, Vector3 pos, Vector3 size, Color c)
        {
            pos.x *= KX; size.x *= KX;
            if (Mapped(parent)) MapSpan(ref pos.z, ref size.z);
            return Shape(parent, PrimitiveType.Cube, names, pos, size, c);
        }

        static GameObject Esf(Transform parent, string names, Vector3 pos, float diam, Color c)
        {
            pos.x *= KX;
            if (Mapped(parent)) pos.z = MapZ(pos.z);
            return Shape(parent, PrimitiveType.Sphere, names, pos, new Vector3(diam, diam, diam), c);
        }

        /// <summary>Cylinder of diameter 'diam' and length 'largo', pointing along the axis 'eje' (x, y or z).</summary>
        static GameObject Cyl(Transform parent, string names, Vector3 pos, float diam, float length, char axis, Color c)
        {
            pos.x *= KX;
            if (Mapped(parent)) { if (axis == 'z') MapSpan(ref pos.z, ref length); else pos.z = MapZ(pos.z); }
            if (axis == 'x') length *= KX;
            GameObject o = Shape(parent, PrimitiveType.Cylinder, names, pos, new Vector3(diam, length * 0.5f, diam), c);
            if (axis == 'x') o.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            else if (axis == 'z') o.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return o;
        }

        /// <summary>Pipe / cable: a thin cylinder between two points.</summary>
        static GameObject Cable(Transform parent, Vector3 a, Vector3 b, float radius, Color c)
        {
            a.x *= KX; b.x *= KX;
            if (Mapped(parent))
            {
                a.z = MapZ(a.z); b.z = MapZ(b.z);
                Vector3[] q = AtWall(new[] { a, b }, radius);
                if (q == null) return null;
                a = q[0]; b = q[1];
            }
            Vector3 d = b - a;
            float length = d.magnitude;
            GameObject o = Shape(parent, PrimitiveType.Cylinder, "Cable", (a + b) * 0.5f, new Vector3(radius * 2f, length * 0.5f, radius * 2f), c);
            if (length > 0.0001f) o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            return o;
        }
    }
}
