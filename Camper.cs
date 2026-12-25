using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The motorhome: a body built on the bed of a truck (only trucks, never cars), installed and removed from the engine (hood) menu
    /// with the crafted kit. Its rear door leads to a REAL INTERIOR: the game loads an interior scene (like going into any house) with a
    /// save file of its own for each motorhome, and the mod puts the motorhome's room in it, empty, for the player to furnish. What the
    /// player leaves inside is saved by the game itself. Leaving through the door loads the region again, next to the truck.
    /// </summary>
    public partial class Mod
    {
        class CamperView
        {
            public Veh v;
            public GameObject go;
            public Transform frame;
            public CamperFit fit;
            public GameObject cover;
            public Vector3 doorLocal;
            public bool hasDoor2;                   // the bus: its rear door too (from outside)
            public Vector3 door2Local;
        }

        class CamperRoom
        {
            public GameObject go;
            public CamperData data;
            public Light day, day2, night;
            public Material winMat;
            public readonly List<BoxSpec> spots = new List<BoxSpec>();
            public Vector3 spawn;
            public bool hasSpawn2;                  // the bus's room: the player appears at the door they came in by
            public Vector3 spawn2;
            public float spawnYaw;
            public float dayNow = -1f;
            public CamperGeo.Alcove alcove = new CamperGeo.Alcove();
        }

        const string CamperSaveTag = "_WVCamper";
        static string CamperBaseScene { get { string s = Cfg.CamperInteriorScene.Value; return string.IsNullOrEmpty(s) ? "DamTrailerB" : s.Trim(); } }

        readonly Dictionary<int, CamperView> camperViews = new Dictionary<int, CamperView>();
        float camperScanT, camperSlowT;
        CamperRoom room;
        bool inCamper;

        // the trip through the door: 1 = saving and fading out, then the scene is loaded
        int camperTransit;
        float camperTransitT, camperFadeTime;
        bool transitIn;
        string transitScene, transitSave, transitLastOutdoor, transitFromSave;
        Vector3 transitPos;
        // arriving: 1 = in the motorhome, 2 = outside
        int camperArrive;
        float camperHoldRoomT, camperHoldExitT;
        Vector3 arriveExit;
        float arriveYaw;
        bool camperLegacyChecked;
        string camperLegacySlot;

        static string CamperKey(Veh v) { return v == null ? null : v.gid != null ? "g:" + v.gid : CamperStore.KeyOrig(v.orig); }
        static bool CamperAllowed(Veh v) { return v != null && (v.isBus || (v.isTruck && !v.isCar)); }
        /// <summary>The kit a vehicle takes: the prison bus has its own.</summary>
        static ModGear KitFor(Veh v) { return v != null && v.isBus ? CamperKit.BusKit : CamperKit.Kit; }
        bool CamperBusy { get { return inCamper || camperTransit != 0 || camperArrive != 0; } }

        // ------------------------------------------------------------------ every frame

        /// <summary>Every frame, also while paused or loading: the trip through the door, and keeping the player in place on arrival.</summary>
        void CamperEarly()
        {
            try
            {
                float dt = Time.unscaledDeltaTime;
                if (camperTransit != 0) TickCamperTransit(dt);
                if (GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive()) return;
                Transform pl = GameManager.GetPlayerTransform();
                if (pl == null) return;

                // just arrived in the motorhome: the game may still move the player to its own spawn point for a moment
                if (camperHoldRoomT > 0f)
                {
                    camperHoldRoomT -= dt;
                    if (room != null && room.go != null && !InRoom(pl.position, 0.4f)) Snap(room.spawn, room.spawnYaw);
                }
                // just came out: same, next to the truck
                if (camperHoldExitT > 0f)
                {
                    camperHoldExitT -= dt;
                    if (arriveBusKey != null) HoldInBus(pl);
                    else if ((pl.position - arriveExit).sqrMagnitude > 16f) Snap(arriveExit, arriveYaw);
                    if (camperHoldExitT <= 0f) arriveBusKey = null;
                }

                // a game saved inside the motorhome of version 1.1.0 (a room high above the truck): put the player back on the ground
                string slot = Persistence.Slot();
                if (!camperLegacyChecked || camperLegacySlot != slot)
                {
                    if (Time.realtimeSinceStartup - lastLoad < 1.5f) return;
                    camperLegacyChecked = true; camperLegacySlot = slot;
                    CamperInside m = CamperStore.Inside(slot);
                    if (m != null && m.legacy)
                    {
                        if (m.outScene == Scene()) { Snap(m.exit, m.yaw); LoggerInstance.Msg("[Camper] game saved inside a motorhome of version 1.1.0: player put back next to the truck."); }
                        CamperStore.ClearInside(slot);
                    }
                }
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] " + e.Message); }
        }

        /// <summary>Every frame while on foot (after the engine menu): keeps the bodies on the trucks, the doors and the room.</summary>
        void CamperTick(float dt, bool seated)
        {
            camperScanT -= dt;
            if (camperScanT <= 0f) { camperScanT = 1f; SyncCamperViews(); }
            if (inCamper) { TickRoom(dt); return; }
            if (bunkCache == null && !bunkTried && camperTransit == 0 && Time.realtimeSinceStartup - lastLoad > 6f) { bunkTried = true; BunkAlcove(); }
            if (seated || camperTransit != 0 || hoodMenu || garageMenu || trailerMenu || confirmStore || job != null) return;
            if (!string.IsNullOrEmpty(hint)) return;
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return;
            Vector3 o = cam.transform.position, f = cam.transform.forward;
            CamperView best = null; float bestCos = 0.8f; bool bestRear = false;
            foreach (CamperView cv in camperViews.Values)
            {
                if (cv.go == null || cv.v == null || cv.v.root == null) continue;
                for (int k = 0; k < (cv.hasDoor2 ? 2 : 1); k++)
                {
                    if (cv.v.isBus)
                    {
                        // the cage door only from the cab, inside the bus; the rear door only from outside, behind it (not through a window)
                        Vector3 lo = cv.v.root.InverseTransformPoint(o);
                        if (k == 0 && (Mathf.Abs(lo.x) > 1.3f || lo.z < 1.4f || lo.z > 4.5f || lo.y < 0.9f || lo.y > 3.1f)) continue;
                        if (k == 1 && (Mathf.Abs(lo.x) > 1.6f || lo.z > -6.0f)) continue;
                    }
                    Vector3 d = cv.frame.TransformPoint(k == 0 ? cv.doorLocal : cv.door2Local) - o;
                    float dist = d.magnitude;
                    if (dist > 2.6f || dist < 0.05f) continue;
                    float c = Vector3.Dot(f, d / dist);
                    if (c > bestCos) { bestCos = c; best = cv; bestRear = k == 1; }
                }
            }
            if (best == null) return;
            hint = "[" + Settings.KeyHood() + "] " + L.T("Entrar a la casa rodante", "Enter the motorhome");
            if (Keys.Down(Settings.KeyHood())) StartEnter(best, bestRear);
        }

        void SyncCamperViews()
        {
            string slot = Persistence.Slot();
            var dead = new List<int>();
            foreach (KeyValuePair<int, CamperView> kv in camperViews)
                if (kv.Value.go == null || kv.Value.v == null || kv.Value.v.root == null) dead.Add(kv.Key);
            foreach (int id in dead) camperViews.Remove(id);
            foreach (Veh v in vehs.Values)
            {
                if (!CamperAllowed(v) || v.root == null) continue;
                int id = v.root.GetInstanceID();
                bool want = CamperStore.Find(slot, CamperKey(v)) != null;
                CamperView cv;
                bool has = camperViews.TryGetValue(id, out cv) && cv.go != null;
                if (want && !has && (!v.isBus || Bus.buses.Contains(v.root))) { cv = AttachCamper(v); has = cv != null; }
                else if (!want && has) { if (v.isBus) BusCamperParts(v.root, false); UnityEngine.Object.Destroy(cv.go); camperViews.Remove(id); has = false; }
                if (has && cv.cover != null)
                {
                    bool snow = v.level > 0.3f;
                    if (cv.cover.activeSelf != snow) cv.cover.SetActive(snow);
                }
            }
        }

        // ------------------------------------------------------------------ the body on the truck

        static bool ModObject(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name.StartsWith("WV_") || t.name.StartsWith("Mod_")) return true;
            return false;
        }

        static int TruckLayer(Transform root)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                if (c != null && !c.isTrigger && !ModObject(c.transform, root)) return c.gameObject.layer;
            return root.gameObject.layer;
        }

        /// <summary>Measures the truck (in the body's own space: x right, y up, z forward) and decides where the body goes.</summary>
        CamperFit FitCamper(Transform root, Transform frame, Vector3 eyeWorld, out float centerX)
        {
            var fit = new CamperFit();
            Vector3 mn = new Vector3(1e9f, 1e9f, 1e9f), mx = new Vector3(-1e9f, -1e9f, -1e9f);
            int n = 0;
            // the hood (it is open while installing from the engine menu) and the snow (it comes and goes) would change the measures
            var skip = new List<Transform>();
            foreach (Transform h in root.GetComponentsInChildren<Transform>(true))
            {
                string hn = h.name.ToLowerInvariant();
                if (hn.Contains("hoodhinge") || (hn.Contains("door") && hn.Contains("hinge"))) skip.Add(h);
            }
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || !r.enabled || ModObject(r.transform, root)) continue;
                if (r.TryCast<ParticleSystemRenderer>() != null) continue;
                bool skipIt = r.gameObject.name.ToLowerInvariant().Contains("snow");
                foreach (Transform h in skip) if (r.transform.IsChildOf(h)) { skipIt = true; break; }
                if (!skipIt)
                {
                    var ms = r.sharedMaterials;
                    if (ms != null) foreach (Material m in ms) if (m != null && m.name.ToLowerInvariant().Contains("snow")) { skipIt = true; break; }
                }
                if (skipIt) continue;
                Bounds wb = r.bounds;
                if (wb.size.magnitude > 12f || wb.size.magnitude < 0.01f) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Bounds lb; Transform lt;
                if (mf != null && mf.sharedMesh != null) { lb = mf.sharedMesh.bounds; lt = r.transform; }
                else { lb = wb; lt = null; }
                for (int k = 0; k < 8; k++)
                {
                    Vector3 c = lb.center + Vector3.Scale(lb.extents, new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1));
                    Vector3 w = lt != null ? lt.TransformPoint(c) : c;
                    Vector3 p = frame.InverseTransformPoint(w);
                    mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p);
                }
                n++;
            }
            centerX = 0f;
            Vector3 eye = frame.InverseTransformPoint(eyeWorld);
            if (n > 0)
            {
                centerX = (mn.x + mx.x) * 0.5f;
                fit.hw = Mathf.Clamp((mx.x - mn.x) * 0.5f - 0.2f, 0.8f, 1.05f);
                fit.zRear = mn.z + 0.12f;
                fit.zCab = eye.z - 0.55f;
                fit.yRoof = Mathf.Clamp(mx.y, eye.y + 0.25f, eye.y + 0.75f);
                float len = fit.zCab - fit.zRear;
                if (len < 1.4f || len > 3.4f) fit.zRear = fit.zCab - 2.55f;
            }
            fit.hw += Cfg.CamperExtraWidth.Value;
            fit.yRoof += Cfg.CamperOffsetUp.Value;
            fit.zRear += Cfg.CamperOffsetForward.Value;
            fit.zCab += Cfg.CamperOffsetForward.Value;
            fit.yRail = fit.yRoof - 0.55f;
            fit.yBed = fit.yRoof - 0.85f;
            LoggerInstance.Msg("[Camper] '" + root.name + "': " + n + " renderers, size " + (mx - mn) + ", eyes at " + eye + " -> body: " + fit);
            return fit;
        }

        // ------------------------------------------------------------------ the prison bus: a new door in the cage behind the driver

        /// <summary>Where the player stands when coming out of the bus's motorhome (bus space): in the aisle in front of the door.</summary>
        static readonly Vector3 BusExitLocal = new Vector3(0f, 0.90f, 2.30f);
        string arriveBusKey;

        /// <summary>
        /// The pieces of the bus the motorhome changes: the game's cage door (it stands open) and rear door (also open) are hidden while
        /// the motorhome's doors take their place, and the four seats of the cab, behind the driver, go away (cut out of the body once).
        /// </summary>
        void BusCamperParts(Transform root, bool installed)
        {
            try
            {
                foreach (Renderer rd in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (rd == null) continue;
                    if (rd.name.IndexOf("frontHoldDoor", StringComparison.OrdinalIgnoreCase) >= 0) rd.enabled = !installed;
                }
                foreach (Renderer rd2 in root.GetComponentsInChildren<Renderer>(true))
                    if (rd2 != null && rd2.name.IndexOf("rearBusDoor", StringComparison.OrdinalIgnoreCase) >= 0) rd2.enabled = !installed;
                Transform seats = root.Find("WV_BusSeats");
                if (seats == null && installed) seats = CutBusSeats(root);
                if (seats != null) seats.gameObject.SetActive(!installed);
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] bus parts: " + e.Message); }
        }

        /// <summary>The four seats between the cage and the driver's seat, cut out of the body onto an object of their own (so they can be hidden).</summary>
        Transform CutBusSeats(Transform root)
        {
            Renderer main = null;
            foreach (Renderer rd in root.GetComponentsInChildren<Renderer>(true))
                if (rd != null && rd.name.EndsWith("mainBody", StringComparison.OrdinalIgnoreCase) && !ModObject(rd.transform, root)) { main = rd; break; }
            if (main == null) { LoggerInstance.Warning("[Camper] the bus's body was not found: its seats stay"); return null; }
            var found = new List<string>();
            int n;
            Transform p = Body.CutRegion(root, main, Vector3.zero, "WV_BusSeats", null, b =>
            {
                bool take = b.min.z >= 1.40f && b.max.z <= 3.20f && b.min.y >= 0.80f && b.max.y <= 2.20f && (b.max.x <= -0.15f || b.min.x >= 0.15f)
                            && b.size.x < 1.2f && b.size.z < 1.6f;
                if (take) found.Add(b.center.ToString("F2") + " " + b.size.ToString("F2"));
                return take;
            }, out n);
            LoggerInstance.Msg("[Camper] seats of the bus's cab: " + n + " piece(s) cut out: " + string.Join(" | ", found.ToArray()));
            return p;
        }

        CamperView AttachBusCamper(Veh v)
        {
            try
            {
                Transform r = v.root;
                var go = new GameObject("WV_Camper");
                go.transform.SetParent(r, false);
                // the cage door and the boards over the cage
                var door = new GameObject("WV_BusCamperDoor");
                door.transform.SetParent(go.transform, false);
                door.AddComponent<MeshFilter>().sharedMesh = PartMesh(CamperGeo.BusDoor(), CamperGeo.SubMain, "WV_BusCamperDoorMesh");
                door.AddComponent<MeshRenderer>().sharedMaterial = CamperArt.IntMat();
                // the motorhome's wooden rear door, in place of the game's (open) one
                var rear = new GameObject("WV_BusCamperRearDoor");
                rear.transform.SetParent(go.transform, false);
                rear.AddComponent<MeshFilter>().sharedMesh = PartMesh(CamperGeo.BusRearDoor(), CamperGeo.SubMain, "WV_BusCamperRearDoorMesh");
                rear.AddComponent<MeshRenderer>().sharedMaterial = CamperArt.ExtMat();
                // boxes the player cannot walk through (the bus's copies lose the cage's own colliders): the cage, the rear door
                var cg = new GameObject("WV_BusCamperDoorCol");
                cg.layer = 11;
                cg.transform.SetParent(go.transform, false);
                BoxCollider bc = cg.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 2.0f, 1.475f); bc.size = new Vector3(2.64f, 2.25f, 0.08f);
                bc = cg.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.7f, -5.84f); bc.size = new Vector3(1.4f, 2.4f, 0.12f);
                // the windows behind the cage: boarded, with three of frosted glass on each side
                MeshData sides = CamperGeo.BusSides();
                var sb = new GameObject("WV_BusCamperBoards");
                sb.transform.SetParent(go.transform, false);
                sb.AddComponent<MeshFilter>().sharedMesh = PartMesh(sides, CamperGeo.SubMain, "WV_BusCamperBoardsMesh");
                sb.AddComponent<MeshRenderer>().sharedMaterial = CamperArt.IntMat();
                var sg = new GameObject("WV_BusCamperGlass");
                sg.transform.SetParent(go.transform, false);
                sg.AddComponent<MeshFilter>().sharedMesh = PartMesh(sides, CamperGeo.SubLight, "WV_BusCamperGlassMesh");
                if (busGlassMat == null) busGlassMat = CamperArt.LitWinMat("WV_BusCamperGlass");      // lit: unlit, it glowed at night
                sg.AddComponent<MeshRenderer>().sharedMaterial = busGlassMat;
                BusCamperParts(r, true);
                var cv = new CamperView { v = v, go = go, frame = go.transform, fit = null, cover = null, doorLocal = CamperGeo.BusDoorPoint, hasDoor2 = true, door2Local = CamperGeo.BusRearDoorPoint };
                camperViews[r.GetInstanceID()] = cv;
                LoggerInstance.Msg("[Camper] motorhome doors placed in the bus '" + r.name + "' (" + CamperKey(v) + ")");
                return cv;
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] could not place the bus's doors: " + e); return null; }
        }

        /// <summary>Where you stand when you come out by the bus's rear door: behind it, on the ground, facing away from the bus.</summary>
        static void BusRearExit(Transform root, out Vector3 pos, out float yaw)
        {
            Vector3 back = -root.forward; back.y = 0f; back = back.sqrMagnitude < 0.01f ? Vector3.back : back.normalized;
            pos = OutBehind(root, root.TransformPoint(new Vector3(0f, 1.0f, -6.0f)), back, 1.9f);
            yaw = Quaternion.LookRotation(back, Vector3.up).eulerAngles.y;
        }

        // to the side (x) and further back (y) from the place right behind a door
        static readonly Vector2[] outSteps =
        {
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1.3f, 0f), new Vector2(-1.3f, 0f), new Vector2(1.3f, 1f), new Vector2(-1.3f, 1f), new Vector2(2.4f, 0f), new Vector2(-2.4f, 0f),
            new Vector2(2.4f, -1.8f), new Vector2(-2.4f, -1.8f), new Vector2(0f, 3f), new Vector2(0f, 5f)
        };
        static readonly Collider[] outBuf = new Collider[32];

        /// <summary>
        /// The ground right behind a door of the vehicle or, if something stands there (another vehicle, a trailer, a tree), the closest free
        /// place around it: nobody comes out on a roof or inside a wall.
        /// </summary>
        static Vector3 OutBehind(Transform root, Vector3 door, Vector3 back, float far)
        {
            Vector3 side = Vector3.Cross(Vector3.up, back), first = door + back * far;
            first.y = root.position.y + 0.05f;
            bool any = false;
            foreach (Vector2 s in outSteps)
            {
                Vector3 p = door + back * (far + s.y) + side * s.x, g = Vector3.zero;
                float best = float.MaxValue;
                foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, door.y + 2.5f, p.z), Vector3.down, 11f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider == null || h.distance >= best || NotInTheWay(h.collider, root)) continue;
                    best = h.distance; g = h.point;
                }
                if (best == float.MaxValue) continue;
                if (!any) { any = true; first = g + Vector3.up * 0.05f; }
                // as high as the ground must be there, going by how the vehicle stands: any higher, it is the top of something
                Vector3 flat = root.InverseTransformPoint(new Vector3(p.x, root.position.y, p.z)); flat.y = 0f;
                if (Mathf.Abs(g.y - root.TransformPoint(flat).y) > 0.75f) continue;
                int n = Physics.OverlapCapsuleNonAlloc(g + Vector3.up * 0.72f, g + Vector3.up * 1.35f, 0.42f, outBuf, ~0, QueryTriggerInteraction.Ignore);
                bool free = true;
                for (int i = 0; i < n && free; i++) if (outBuf[i] != null && !NotInTheWay(outBuf[i], root)) free = false;
                if (free) return g + Vector3.up * 0.05f;
            }
            return first;
        }

        static bool NotInTheWay(Collider c, Transform root)
        {
            if (c.transform.IsChildOf(root)) return true;
            string n = c.transform.root.name;
            return n.Contains("Player") || n.Contains("PLAYER");
        }

        // the bus's own ceiling for the bus's room: taken once from the bus model saved on disk (BusCache), kept for the session
        static Material busGlassMat;
        static Mesh busCeilMesh;
        static Material busCeilMat;
        static float busCeilRise;
        static bool busCeilTried;

        /// <summary>
        /// Takes the inside of the bus's roof (the faces of its body looking down, above the windows) from the saved bus model and fits
        /// it to the room: stretched to its width and length, its lowest edge on top of the room's walls. False if it cannot.
        /// </summary>
        bool BusCeiling()
        {
            if (busCeilMesh != null) return true;
            if (busCeilTried) return false;
            busCeilTried = true;
            var tmp = new GameObject("WV_BusCeilingSource");
            tmp.SetActive(false);
            try
            {
                GameObject bus = BusCache.Load(tmp.transform);
                if (bus == null) { LoggerInstance.Msg("[Camper] no saved bus model: the bus's room gets a flat ceiling"); return false; }
                MeshFilter mf = null;
                foreach (MeshFilter f in bus.GetComponentsInChildren<MeshFilter>(true))
                    if (f != null && f.sharedMesh != null && f.name.EndsWith("mainBody", StringComparison.OrdinalIgnoreCase)) { mf = f; break; }
                MeshRenderer mr = mf != null ? mf.GetComponent<MeshRenderer>() : null;
                if (mf == null || mr == null) { LoggerInstance.Warning("[Camper] the saved bus model has no body: flat ceiling"); return false; }
                Mesh src = mf.sharedMesh;
                Vector3[] v = src.vertices, nr = src.normals;
                Vector2[] uv = src.uv;
                Transform bt = bus.transform, ft = mf.transform;
                var p = new Vector3[v.Length];
                var nn = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    p[i] = bt.InverseTransformPoint(ft.TransformPoint(v[i]));
                    nn[i] = nr.Length == v.Length ? bt.InverseTransformDirection(ft.TransformDirection(nr[i])) : Vector3.down;
                }
                // the roof's inside: faces above the windows, between the side walls, looking down; on the sub-mesh that has most of them
                int bestSub = -1; List<int> bestTris = null;
                for (int s = 0; s < src.subMeshCount; s++)
                {
                    int[] tri = src.GetTriangles(s);
                    var keep = new List<int>();
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        bool ok = true; Vector3 ns = Vector3.zero;
                        for (int k = 0; k < 3 && ok; k++)
                        {
                            Vector3 q = p[tri[i + k]];
                            ok = q.y >= 2.78f && Mathf.Abs(q.x) <= 1.42f && q.z >= -5.7f && q.z <= 4.5f;
                            ns += nn[tri[i + k]];
                        }
                        if (ok && ns.y < -0.9f) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                    }
                    if (bestTris == null || keep.Count > bestTris.Count) { bestTris = keep; bestSub = s; }
                }
                if (bestTris == null || bestTris.Count < 30) { LoggerInstance.Warning("[Camper] the bus's roof was not found in its model: flat ceiling"); return false; }
                float yMin = 1e9f, yMax = -1e9f, xMax = 0f, zMin = 1e9f, zMax = -1e9f;
                foreach (int i in bestTris)
                {
                    yMin = Mathf.Min(yMin, p[i].y); yMax = Mathf.Max(yMax, p[i].y); xMax = Mathf.Max(xMax, Mathf.Abs(p[i].x));
                    zMin = Mathf.Min(zMin, p[i].z); zMax = Mathf.Max(zMax, p[i].z);
                }
                float hx = CamperGeo.BusRW * 0.5f, hz = CamperGeo.BusRL * 0.5f, sx = hx / Mathf.Max(0.5f, xMax);
                var ov = new List<Vector3>(); var on = new List<Vector3>(); var ouv = new List<Vector2>(); var ot = new List<int>();
                foreach (int i in bestTris)
                {
                    Vector3 q = p[i];
                    ov.Add(new Vector3(q.x * sx, q.y - yMin + CamperGeo.BusWallH, -hz + (q.z - zMin) / Mathf.Max(0.5f, zMax - zMin) * CamperGeo.BusRL));
                    on.Add(nn[i]);
                    ouv.Add(uv.Length == v.Length ? uv[i] : Vector2.zero);
                    ot.Add(ot.Count);
                }
                var m = new Mesh { name = "WV_BusRoomCeiling", hideFlags = HideFlags.DontUnloadUnusedAsset };
                m.vertices = ov.ToArray(); m.normals = on.ToArray(); m.uv = ouv.ToArray(); m.triangles = ot.ToArray();
                m.RecalculateBounds();
                Material[] mats = mr.sharedMaterials;
                busCeilMat = bestSub < mats.Length ? mats[bestSub] : null;
                if (busCeilMat == null) { UnityEngine.Object.Destroy(m); return false; }
                busCeilMesh = m;
                busCeilRise = yMax - yMin;
                // everything else the model brought is let go (meshes, other materials and their textures)
                var keepTex = new HashSet<int>();
                var seenMat = new HashSet<int>();
                var keepMats = new List<Material> { busCeilMat };
                foreach (Material km in keepMats)
                {
                    if (km == null) continue;
                    seenMat.Add(km.GetInstanceID());
                    foreach (string pn in km.GetTexturePropertyNames()) { Texture tx = km.GetTexture(pn); if (tx != null) keepTex.Add(tx.GetInstanceID()); }
                }
                foreach (MeshRenderer r2 in bus.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (Material mt in r2.sharedMaterials)
                    {
                        if (mt == null || mt == busCeilMat || !seenMat.Add(mt.GetInstanceID())) continue;
                        foreach (string pn in mt.GetTexturePropertyNames()) { Texture tx = mt.GetTexture(pn); if (tx != null && !keepTex.Contains(tx.GetInstanceID())) { keepTex.Add(tx.GetInstanceID()); UnityEngine.Object.Destroy(tx); } }
                        UnityEngine.Object.Destroy(mt);
                    }
                foreach (MeshFilter f in bus.GetComponentsInChildren<MeshFilter>(true)) if (f != null && f.sharedMesh != null) UnityEngine.Object.Destroy(f.sharedMesh);
                LoggerInstance.Msg("[Camper] the bus's own ceiling for its room: " + (bestTris.Count / 3) + " faces of '" + busCeilMat.name + "', " + busCeilRise.ToString("0.00") + " m high in the middle");
                return true;
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] the bus's ceiling: " + e.Message); return false; }
            finally { UnityEngine.Object.Destroy(tmp); }
        }

        /// <summary>Coming out into the bus: keep the player on its floor until the garage has built it, then put them in front of the door.</summary>
        void HoldInBus(Transform pl)
        {
            foreach (Veh v in vehs.Values)
            {
                if (v == null || v.root == null || !v.isBus || CamperKey(v) != arriveBusKey) continue;
                if (v.gid != null && v.root.Find("WV_BusHull") == null) break;          // a copy without its collision yet
                Vector3 f = v.root.forward; f.y = 0f;
                arriveExit = v.root.TransformPoint(BusExitLocal);
                arriveYaw = Quaternion.LookRotation(f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized, Vector3.up).eulerAngles.y;
                Snap(arriveExit, arriveYaw);
                LoggerInstance.Msg("[Camper] out of the motorhome, inside the bus '" + v.root.name + "'");
                arriveBusKey = null;
                camperHoldExitT = 1.5f;
                return;
            }
            if (pl.position.y < arriveExit.y - 0.3f || (pl.position - arriveExit).sqrMagnitude > 16f) Snap(arriveExit, arriveYaw);
        }

        CamperView AttachCamper(Veh v)
        {
            if (v != null && v.isBus) return AttachBusCamper(v);
            try
            {
                Transform r = v.root;
                VehicleDoor d = r.GetComponentInChildren<VehicleDoor>(true);
                Vector3 eye;
                Vector3 fwd = Front(r, d, out eye);
                Vector3 fl = r.InverseTransformDirection(fwd); fl.y = 0f;
                if (fl.sqrMagnitude < 0.001f) fl = Vector3.forward;

                var go = new GameObject("WV_Camper");
                go.transform.SetParent(r, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.LookRotation(fl.normalized, Vector3.up);
                Vector3 ls = r.lossyScale;
                if (Mathf.Abs(ls.x - 1f) > 0.01f || Mathf.Abs(ls.y - 1f) > 0.01f || Mathf.Abs(ls.z - 1f) > 0.01f)
                    go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, ls.x), 1f / Mathf.Max(0.01f, ls.y), 1f / Mathf.Max(0.01f, ls.z));

                float cx;
                CamperFit fit = FitCamper(r, go.transform, eye, out cx);
                go.transform.position += go.transform.right * cx;

                var cols = new List<BoxSpec>();
                var body = new GameObject("WV_CamperBody");
                body.transform.SetParent(go.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = CamperArt.ToMesh(CamperGeo.Exterior(fit, cols), "WV_CamperBodyMesh");
                body.AddComponent<MeshRenderer>().sharedMaterial = CamperArt.ExtMat();

                var cover = new GameObject("WV_CamperRoofCover");
                cover.transform.SetParent(go.transform, false);
                cover.AddComponent<MeshFilter>().sharedMesh = CamperArt.ToMesh(CamperGeo.RoofSnow(fit), "WV_CamperRoofCoverMesh");
                cover.AddComponent<MeshRenderer>().sharedMaterial = CamperArt.ExtMat();
                cover.SetActive(v.level > 0.3f);

                int layer = TruckLayer(r);
                foreach (BoxSpec b in cols)
                {
                    var cg = new GameObject("WV_CamperCol_" + b.tag);
                    cg.layer = layer;
                    cg.transform.SetParent(go.transform, false);
                    cg.transform.localPosition = b.c;
                    cg.AddComponent<BoxCollider>().size = b.s;
                }

                var cv = new CamperView { v = v, go = go, frame = go.transform, fit = fit, cover = cover, doorLocal = CamperGeo.DoorPoint(fit) };
                camperViews[r.GetInstanceID()] = cv;
                LoggerInstance.Msg("[Camper] motorhome body placed on '" + r.name + "' (" + CamperKey(v) + ")");
                return cv;
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] could not place the body: " + e); return null; }
        }

        // ------------------------------------------------------------------ engine (hood) menu

        string CamperRowLabel(Veh v)
        {
            CamperData d = CamperStore.Find(Persistence.Slot(), CamperKey(v));
            if (d != null) return L.T("Desmontar la casa rodante", "Remove the motorhome");
            return L.T("Instalar casa rodante (tenés ", "Install motorhome (you have ") + KitFor(v).CountInInventory() + ")";
        }

        void CamperAction(Veh v)
        {
            if (!CamperAllowed(v)) { Notice(L.T("La casa rodante solo va en camionetas", "The motorhome only fits trucks")); return; }
            string slot = Persistence.Slot(), key = CamperKey(v);
            CamperData d = CamperStore.Find(slot, key);
            if (d == null)
            {
                if (v.towed != null) { Notice(L.T("Desenganchá el tráiler primero", "Unhitch the trailer first")); return; }
                ModGear kit = KitFor(v);
                if (kit.CountInInventory() <= 0) { Notice(L.T("Necesitás: ", "You need a ") + kit.Name + L.T(" (se fabrica en el banco de trabajo)", " (made at the workbench)")); return; }
                if (!kit.TakeOne()) { Notice(L.T("No pude sacar la carrocería del inventario", "Could not take the kit out of the inventory")); return; }
                CamperStore.Add(new CamperData { slot = slot, key = key, bus = v.isBus });
                AttachCamper(v);
                hoodMenu = false;
                if (v.isBus) Notice(L.T("Casa rodante instalada: la puerta está en la reja detrás del conductor (", "Motorhome installed: the door is in the cage behind the driver (") + Settings.KeyHood() + ")");
                else Notice(L.T("Casa rodante instalada: la puerta está atrás (", "Motorhome installed: the door is at the back (") + Settings.KeyHood() + ")");
                LoggerInstance.Msg("[Camper] installed on '" + v.root.name + "' (" + key + ")");
                return;
            }
            int items = d.items + CamperStore.Count(d.legacy);
            if (items > 0) { Notice(L.T("Sacá las cosas de adentro de la casa rodante antes de desmontarla (", "Take your things out of the motorhome before removing it (") + items + (items == 1 ? L.T(" objeto)", " item)") : L.T(" objetos)", " items)"))); return; }
            if (!KitFor(v).GiveToPlayer()) { Notice(L.T("No pude devolver la carrocería al inventario", "Could not return the kit to the inventory")); return; }
            CamperStore.Remove(d);
            CamperView cv;
            if (camperViews.TryGetValue(v.root.GetInstanceID(), out cv))
            {
                if (v.isBus) BusCamperParts(v.root, false);
                if (cv.go != null) UnityEngine.Object.Destroy(cv.go);
                camperViews.Remove(v.root.GetInstanceID());
            }
            hoodMenu = false;
            Notice(L.T("Casa rodante desmontada: la carrocería está en tu inventario", "Motorhome removed: the kit is in your inventory"));
            LoggerInstance.Msg("[Camper] removed from '" + v.root.name + "' (" + key + ")");
        }

        /// <summary>An original truck goes to the garage and gets a garage id: its motorhome follows it.</summary>
        void CamperOnStore(Veh v, string newId)
        {
            try
            {
                if (v == null || v.gid != null) return;
                CamperStore.Rekey(Persistence.Slot(), CamperKey(v), "g:" + newId);
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ going in and out (a real change of scene)

        bool transitRear, exitRear;

        void StartEnter(CamperView cv, bool rear = false)
        {
            if (camperTransit != 0 || cv == null || cv.v == null || cv.v.root == null) return;
            string slot = Persistence.Slot(), key = CamperKey(cv.v);
            CamperData d = CamperStore.Find(slot, key);
            if (d == null) return;
            if (string.IsNullOrEmpty(d.uid)) d.uid = CamperData.NewUid();
            SceneTransitionData td = GameManager.m_SceneTransitionData;
            string outScene = Scene();
            string outSave = SceneSaveName(td, outScene);
            Vector3 ex; float yaw;
            ExitSpot(cv, out ex, out yaw);
            var mark = new CamperInside { slot = slot, key = key, uid = d.uid, outScene = outScene, outSave = outSave, exit = ex, yaw = yaw };
            if (cv.hasDoor2) { mark.hasExit2 = true; BusRearExit(cv.v.root, out mark.exit2, out mark.yaw2); }
            CamperStore.SetInside(mark);
            transitRear = rear;
            DoorSound(cv.v, true);
            LoggerInstance.Msg("[Camper] going into the motorhome " + d.uid + " of '" + cv.v.root.name + "' from '" + outScene + "' (save '" + outSave + "')");
            BeginTransit(true, CamperBaseScene, CamperBaseScene + CamperSaveTag + d.uid, outScene, ex, outSave);
        }

        void StartExit(bool rear = false)
        {
            if (camperTransit != 0) return;
            exitRear = false;
            string slot = Persistence.Slot();
            SceneTransitionData td = GameManager.m_SceneTransitionData;
            string cur = room != null && room.data != null && !string.IsNullOrEmpty(room.data.uid) ? CamperBaseScene + CamperSaveTag + room.data.uid : SceneSaveName(td, Scene());
            if (room != null && room.data != null) room.data.items = CountRoomItems();
            CamperInside m = CamperStore.Inside(slot);
            if (m != null && !m.legacy && !string.IsNullOrEmpty(m.outScene))
            {
                arriveExit = m.exit; arriveYaw = m.yaw;
                if (rear && m.hasExit2) { arriveExit = m.exit2; arriveYaw = m.yaw2; exitRear = true; }
                BeginTransit(false, m.outScene, string.IsNullOrEmpty(m.outSave) ? m.outScene : m.outSave, m.outScene, arriveExit, cur);
                return;
            }
            // no mark (data lost): back to the last region, where the game saved the player when they went in
            string last = td != null ? td.m_LastOutdoorScene : null;
            if (string.IsNullOrEmpty(last)) { Notice(L.T("No sé a qué región volver (mirá el log)", "I do not know which region to go back to (check the log)")); LoggerInstance.Warning("[Camper] no way out: no mark and no last outdoor scene."); return; }
            arriveExit = td.m_PosBeforeInteriorLoad; arriveYaw = 0f;
            BeginTransit(false, last, last, last, td.m_PosBeforeInteriorLoad, cur);
        }

        void BeginTransit(bool goingIn, string scene, string save, string lastOutdoor, Vector3 pos, string currentSave)
        {
            transitIn = goingIn; transitScene = scene; transitSave = save; transitLastOutdoor = lastOutdoor; transitPos = pos;
            transitFromSave = string.IsNullOrEmpty(currentSave) ? Scene() : currentSave;
            // like the game when you go through a door: fade out, and LoadScene saves (in memory) and loads
            camperFadeTime = 0.8f;
            try { camperFadeTime = Mathf.Clamp(GameManager.m_SceneTransitionFadeOutTime, 0.3f, 2f); } catch (Exception) { }
            try { CameraFade.FadeOut(camperFadeTime, 0f, null); } catch (Exception) { }
            camperTransit = 1;
            camperTransitT = 0f;
        }

        void TickCamperTransit(float dt)
        {
            camperTransitT += dt;
            if (camperTransit != 1 || camperTransitT < camperFadeTime + 0.25f) return;
            camperTransit = 0;
            try
            {
                SceneTransitionData old = GameManager.m_SceneTransitionData;
                var td = new SceneTransitionData();
                td.m_SceneSaveFilenameCurrent = transitFromSave;
                td.m_SceneSaveFilenameNextLoad = transitSave;
                td.m_LastOutdoorScene = transitLastOutdoor;
                td.m_PosBeforeInteriorLoad = transitPos;
                td.m_TeleportPlayerSaveGamePosition = true;
                if (old != null) { td.m_GameRandomSeed = old.m_GameRandomSeed; td.m_Location = old.m_Location; }
                GameManager.m_SceneTransitionData = td;
                camperArrive = transitIn ? 1 : 2;
                LoggerInstance.Msg("[Camper] loading '" + transitScene + "' (save '" + transitSave + "')");
                DropStrayScene();
                GameManager.LoadScene(transitScene, transitFromSave);
            }
            catch (Exception e)
            {
                camperArrive = 0;
                LoggerInstance.Warning("[Camper] the scene could not be loaded: " + e);
                try { CameraFade.FadeIn(0.5f, 0f, null); } catch (Exception) { }
                Notice(L.T("No se pudo cambiar de escena (mirá el log)", "Could not change the scene (check the log)"));
            }
        }

        /// <summary>Until 1.9.0 each trip also saved the scene under the name of the saved game itself: that copy, which nobody reads, is taken out of the save.</summary>
        static void DropStrayScene()
        {
            try
            {
                string own = SaveGameSystem.GetCurrentSaveName();
                foreach (string slot in new[] { "autosave", own })
                    if (!string.IsNullOrEmpty(own) && SaveGameSlots.HasFilenameInSlot(slot, own)) SaveGameSlots.DeleteFileFromSlot(slot, own);
            }
            catch (Exception) { }
        }

        /// <summary>Like the game after going in through any door: the game is saved, to the disk, once the room is in place.</summary>
        void SaveInside()
        {
            try
            {
                if (!inCamper || room == null || room.go == null || camperTransit != 0) return;
                if (SaveGameSystem.IsRestoreInProgress() || SaveGameSystem.IsSceneRestoreInProgress()) { ModRef.Later(1f, SaveInside); return; }
                GameManager.TriggerSurvivalSaveAndDisplayHUDMessage();
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] could not save after going in: " + e.Message); }
        }

        /// <summary>A scene was loaded and set up: arriving in the motorhome (also when loading a game saved inside it) or outside.</summary>
        void CamperSceneInitialized(string sceneName)
        {
            try
            {
                if (GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive()) return;
                SceneTransitionData td = GameManager.m_SceneTransitionData;
                string cur = SceneSaveName(td, "");
                int i = cur.IndexOf(CamperSaveTag, StringComparison.Ordinal);
                if (i > 0 && sceneName == cur.Substring(0, i))           // (its other parts, _SANDBOX..., come with it and are skipped)
                {
                    string uid = cur.Substring(i + CamperSaveTag.Length);
                    if (room != null && room.go != null) return;
                    string slot = Persistence.Slot();
                    CamperData d = CamperStore.FindUid(slot, uid);
                    if (d == null)
                    {
                        // no data for it (deleted file...): a room anyway, so the player can get out (a bus's if the mark says so)
                        LoggerInstance.Warning("[Camper] interior of an unknown motorhome (" + uid + "): built without data.");
                        d = new CamperData { slot = slot, key = "lost:" + uid, uid = uid };
                    }
                    BuildRoom(d);
                    inCamper = true;
                    camperHoldRoomT = 6f;
                    if (room.hasSpawn2 && transitRear) { room.spawn = room.spawn2; room.spawnYaw = 0f; }
                    transitRear = false;
                    if (camperArrive == 1) { Snap(room.spawn, room.spawnYaw); ModRef.Later(1.5f, SaveInside); }
                    camperArrive = 0;
                    LoggerInstance.Msg("[Camper] inside the motorhome " + uid + " (scene '" + sceneName + "', save '" + cur + "')");
                    return;
                }
                if (camperArrive == 2 && sceneName == transitScene)
                {
                    camperArrive = 0;
                    Snap(arriveExit, arriveYaw);
                    camperHoldExitT = 3f;
                    // the bus: the player comes out inside it, but the garage builds it a few seconds after the scene loads
                    CamperInside mk = CamperStore.Inside(Persistence.Slot());
                    CamperData bd = mk != null ? CamperStore.Find(Persistence.Slot(), mk.key) : null;
                    arriveBusKey = bd != null && bd.bus && !exitRear ? mk.key : null;
                    exitRear = false;
                    if (arriveBusKey != null) camperHoldExitT = 25f;
                    CamperStore.ClearInside(Persistence.Slot());
                    LoggerInstance.Msg("[Camper] out of the motorhome, in '" + sceneName + "' next to the truck");
                }
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] arriving: " + e); }
        }

        /// <summary>The save name of the scene being played: the game keeps it in NextLoad (Current is the scene it came from).</summary>
        static string SceneSaveName(SceneTransitionData td, string fallback)
        {
            if (td == null) return fallback;
            if (!string.IsNullOrEmpty(td.m_SceneSaveFilenameNextLoad)) return td.m_SceneSaveFilenameNextLoad;
            if (!string.IsNullOrEmpty(td.m_SceneSaveFilenameCurrent)) return td.m_SceneSaveFilenameCurrent;
            return fallback;
        }

        /// <summary>A scene was loaded: a room of an unloaded scene is gone.</summary>
        void CamperSceneLoaded()
        {
            if (room != null && room.go == null) { room = null; inCamper = false; }
            if (room == null) inCamper = false;
        }

        /// <summary>Puts the player there at once (like the game's fast travel): position and where they look.</summary>
        static void Snap(Vector3 pos, float yaw)
        {
            try
            {
                GameObject p = GameManager.GetPlayerObject();
                if (p == null) return;
                CharacterController cc = p.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                try { p.transform.position = pos; }
                finally { if (cc != null) cc.enabled = true; }
                vp_FPSCamera cam = GameManager.GetVpFPSCamera();
                if (cam != null)
                {
                    cam.m_Yaw = yaw; cam.m_TargetYaw = yaw; cam.m_CurrentYaw = yaw;
                    cam.m_Pitch = 0f; cam.m_TargetPitch = 0f; cam.m_CurrentPitch = 0f;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] could not move the player: " + e.Message); }
        }

        void DoorSound(Veh v, bool open)
        {
            try
            {
                if (v == null || v.root == null) return;
                VehicleDoor d = v.root.GetComponentInChildren<VehicleDoor>(true);
                string s = d != null ? (open ? d.m_OpenAudio : d.m_CloseAudio) : null;
                Transform pl = GameManager.GetPlayerTransform();
                if (!string.IsNullOrEmpty(s) && pl != null) GameAudioManager.PlaySound(s, pl.gameObject);
            }
            catch (Exception) { }
        }

        /// <summary>Where you stand when you come out: behind the rear door, on the ground, facing away from the truck.</summary>
        static void ExitSpot(CamperView cv, out Vector3 pos, out float yaw)
        {
            if (cv.v.isBus)
            {
                // inside the bus, in front of the door, facing the windshield (the aisle's floor is at 0.86 m)
                pos = cv.v.root.TransformPoint(BusExitLocal);
                Vector3 f = cv.v.root.forward; f.y = 0f;
                yaw = Quaternion.LookRotation(f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized, Vector3.up).eulerAngles.y;
                return;
            }
            Vector3 door = cv.frame.TransformPoint(cv.doorLocal);
            Vector3 back = -cv.frame.forward; back.y = 0f; back = back.sqrMagnitude < 0.01f ? Vector3.back : back.normalized;
            pos = OutBehind(cv.v.root, door, back, 1.0f);
            yaw = Quaternion.LookRotation(back, Vector3.up).eulerAngles.y;
        }

        // ------------------------------------------------------------------ the room (inside the interior scene)

        static Mesh PartMesh(MeshData d, int sub, string name)
        {
            var m = new Mesh();
            m.name = name;
            m.vertices = d.v.ToArray();
            m.normals = d.n.ToArray();
            m.uv = d.uv.ToArray();
            var cols = new Color[d.v.Count];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            m.colors = cols;
            m.SetTriangles(d.sub[sub].ToArray(), 0);
            m.RecalculateBounds();
            return m;
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, bool shadows)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        static Light AddLight(Transform parent, string name, Vector3 at, Color c, float range, float intensity)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = at;
            Light l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>
        /// Where the room goes in the interior scene, the first time: beside the scene's own building, at the height of its floor and
        /// with the layer of its floor (so the game treats the room's floor like any floor). Saved, so the room never moves.
        /// </summary>
        // the game's beds the over-cab bunk must take (Rustic Bed variants and the safehouse "quilted" bed)
        static readonly string[] BunkBeds =
        {
            "Assets/ArtAssets/Env/Objects/OBJ_Furniture_Rustic/OBJ_Rustic_Bed_A_Prefab.prefab",
            "Assets/ArtAssets/Env/Objects/OBJ_Furniture_Rustic/OBJ_Rustic_Bed_B_Prefab.prefab",
            "Assets/ArtAssets/Env/Objects/OBJ_Furniture_Rustic/OBJ_Rustic_Bed_C_Prefab.prefab",
            "Assets/Prefabs/Interactive/INTERACTIVE_SafehouseBed.prefab",
        };
        static CamperGeo.Alcove bunkCache;
        static bool bunkTried;

        /// <summary>
        /// The size of the over-cab bunk: just enough for the largest of the game's beds above (measured once from their prefabs:
        /// meshes and box colliders), with a few centimetres to spare. If they cannot be measured, a size for a double bed.
        /// </summary>
        CamperGeo.Alcove BunkAlcove()
        {
            if (bunkCache != null) return bunkCache;
            float L = 0f, W = 0f, Hh = 0f;
            foreach (string key in BunkBeds)
            {
                Vector3 s;
                if (!MeasurePrefab(key, out s)) continue;
                float len = Mathf.Max(s.x, s.z), wid = Mathf.Min(s.x, s.z);
                LoggerInstance.Msg("[Camper] bed '" + key.Substring(key.LastIndexOf('/') + 1) + "': " + len.ToString("0.00") + " x " + wid.ToString("0.00") + " m, " + s.y.ToString("0.00") + " m high");
                if (len > 3f || wid > 2.4f || s.y > 2f) continue;          // not a bed alone (whole set, effects...)
                L = Mathf.Max(L, len); W = Mathf.Max(W, wid); Hh = Mathf.Max(Hh, s.y);
            }
            if (L <= 0f) { L = 2.05f; W = 1.45f; Hh = 0.95f; LoggerInstance.Warning("[Camper] the game's beds could not be measured: bunk sized for a double bed."); }
            else
            {
                // remembered, so the room is the same size even when a game is loaded inside the motorhome (no measuring there)
                try { System.IO.File.WriteAllText(BunkFile(), string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.000} {1:0.000} {2:0.000}", L, W, Hh)); }
                catch (Exception e) { LoggerInstance.Warning("[Camper] could not remember the bunk size: " + e.Message); }
            }
            bunkCache = CamperGeo.Alcove.For(L, Hh, W);
            LoggerInstance.Msg("[Camper] over-cab bunk for a bed of " + L.ToString("0.00") + " x " + W.ToString("0.00") + " x " + Hh.ToString("0.00") + " m: " + bunkCache);
            return bunkCache;
        }

        static string BunkFile() { return System.IO.Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "WorkingVehicles_bunk.txt"); }

        /// <summary>The bunk measured in an earlier session (bed length, width, height), or null.</summary>
        static CamperGeo.Alcove SavedBunk()
        {
            try
            {
                string p = BunkFile();
                if (!System.IO.File.Exists(p)) return null;
                string[] s = System.IO.File.ReadAllText(p).Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                return CamperGeo.Alcove.For(float.Parse(s[0], ci), float.Parse(s[2], ci), float.Parse(s[1], ci));
            }
            catch { return null; }
        }

        /// <summary>Size of a prefab (its meshes and box colliders, in its own space), loaded from the game's addressables.</summary>
        bool MeasurePrefab(string key, out Vector3 size)
        {
            size = Vector3.zero;
            try
            {
                var h = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<GameObject>(new Il2CppSystem.Object(Il2CppInterop.Runtime.IL2CPP.ManagedStringToIl2Cpp(key)));
                GameObject go = h.WaitForCompletion();
                if (go == null) return false;
                Matrix4x4 toRoot = go.transform.worldToLocalMatrix;
                bool any = false; Bounds b = new Bounds();
                Action<Matrix4x4, Vector3, Vector3> add = (mtx, c, e) =>
                {
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                        p = mtx.MultiplyPoint3x4(p);
                        if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                    }
                };
                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    Bounds mb = mf.sharedMesh.bounds;
                    add(toRoot * mf.transform.localToWorldMatrix, mb.center, mb.extents);
                }
                foreach (BoxCollider bc in go.GetComponentsInChildren<BoxCollider>(true))
                {
                    if (bc == null || bc.isTrigger) continue;
                    add(toRoot * bc.transform.localToWorldMatrix, bc.center, bc.size * 0.5f);
                }
                if (!any) return false;
                size = b.size;
                return true;
            }
            catch (Exception e) { LoggerInstance.Warning("[Camper] could not measure '" + key + "': " + e.Message); return false; }
        }

        /// <summary>Layers the game's placement ray (moving / placing things, furniture) and its physics can hit.</summary>
        static void PlacementMasks(out int place, out int pos, out int phys)
        {
            place = pos = phys = 0;
            try { place = PlayerManager.GetLayerMaskForPlaceMeshRaycast(); } catch (Exception) { }
            try { pos = PlayerManager.GetLayerMaskForPlacementPosition(); } catch (Exception) { }
            try { phys = Utils.m_PhysicalCollisionLayerMask; } catch (Exception) { }
        }

        static bool Has(int mask, int layer) { return mask == 0 || layer < 0 || layer > 31 ? mask == 0 : (mask & (1 << layer)) != 0; }

        /// <summary>
        /// A layer the placement ray hits (else things cannot be moved or placed on the room: the ray goes through it). Order: the layer
        /// of the scene's own floor or walls if the ray hits it, then the game's usual ground / building layers, then any layer it hits.
        /// </summary>
        static int PlacementLayer(int sceneLayer, bool wall)
        {
            int place, pos, phys;
            PlacementMasks(out place, out pos, out phys);
            // never Decoration (what the player places: the ray skips it, and furniture mode would treat the room as furniture)
            var order = new List<int>();
            int deco = 6;
            try { deco = vp_Layer.Decoration; } catch (Exception) { }
            try
            {
                if (wall) { order.Add(vp_Layer.Buildings); order.Add(vp_Layer.Ground); }
                else { order.Add(vp_Layer.Ground); order.Add(vp_Layer.Buildings); }
            }
            catch (Exception) { order.Add(wall ? 11 : 8); order.Add(wall ? 8 : 11); }
            order.Add(sceneLayer);
            try { order.Add(vp_Layer.TerrainObject); order.Add(vp_Layer.Default); } catch (Exception) { }
            order.RemoveAll(l => l == deco);
            foreach (int l in order) if (l >= 0 && l < 32 && Has(place, l) && Has(pos, l) && Has(phys, l)) return l;
            foreach (int l in order) if (l >= 0 && l < 32 && Has(place, l) && Has(phys, l)) return l;
            for (int l = 0; l < 32; l++) if (l != deco && place != 0 && Has(place, l) && Has(phys, l)) return l;
            return wall ? 11 : 8;
        }

        void PlaceRoom(CamperData d, out int layer)
        {
            layer = 0;
            int place, pos, phys;
            PlacementMasks(out place, out pos, out phys);
            Bounds all = new Bounds(); bool any = false;
            Collider floor = null; float bestArea = 0f;
            foreach (Collider c in UnityEngine.Object.FindObjectsOfType<Collider>())
            {
                try
                {
                    if (c == null || c.isTrigger || !c.enabled) continue;
                    GameObject g = c.gameObject;
                    if (!g.scene.IsValid() || g.scene.name == "DontDestroyOnLoad") continue;
                    string rn = c.transform.root.name;
                    if (rn.StartsWith("WV_") || rn.Contains("Player") || rn.Contains("PLAYER")) continue;
                    if (c.GetComponentInParent<GearItem>() != null) continue;
                    Bounds b = c.bounds;
                    if (b.size.magnitude > 400f) continue;
                    if (!any) { all = b; any = true; } else all.Encapsulate(b);
                    float area = b.size.x * b.size.z;
                    // the scene's floor: large, flat, and on a layer the placement ray hits
                    if (b.size.y < 1.0f && area > bestArea && Has(place, g.layer) && Has(phys, g.layer) && g.layer != 6 && c.GetComponentInParent<DecorationItem>() == null) { bestArea = area; floor = c; }
                }
                catch (Exception) { }
            }
            layer = floor != null ? floor.gameObject.layer : -1;
            if (d.hasRoom) return;
            float y = floor != null ? floor.bounds.max.y : any ? all.min.y : 0f;
            d.room = any ? new Vector3(all.max.x + 40f, y, all.center.z) : new Vector3(200f, y, 200f);
            d.hasRoom = true;
            LoggerInstance.Msg("[Camper] room of " + d.uid + " placed at " + d.room + " (scene building " + (any ? all.ToString() : "none") + ", floor layer " + layer + ")");
        }

        void BuildRoom(CamperData d)
        {
            int sceneLayer;
            PlaceRoom(d, out sceneLayer);
            int floorLayer = PlacementLayer(sceneLayer, false), wallLayer = PlacementLayer(sceneLayer, true);
            {
                int place, pos, phys;
                PlacementMasks(out place, out pos, out phys);
                string names = "";
                try { names = " (Ground " + vp_Layer.Ground + ", Buildings " + vp_Layer.Buildings + ", Gear " + vp_Layer.Gear + ", Default " + vp_Layer.Default + ")"; } catch (Exception) { }
                LoggerInstance.Msg("[Camper] room layers: floor " + floorLayer + ", walls " + wallLayer + ", scene floor " + sceneLayer
                    + " | placement ray mask 0x" + place.ToString("X8") + ", position mask 0x" + pos.ToString("X8") + ", physics mask 0x" + phys.ToString("X8") + names);
            }
            var r = new CamperRoom { data = d };
            // measured beforehand, in the region (loading assets while a scene loads is not safe); a double bed if not yet
            MeshData md;
            bool gameCeiling = false;
            if (d.bus)
            {
                r.alcove = new CamperGeo.Alcove();
                gameCeiling = BusCeiling();
                md = CamperGeo.BusInterior(r.spots, r.alcove, gameCeiling ? CamperGeo.BusWallH + busCeilRise : CamperGeo.BusRH, gameCeiling);
                r.spawnYaw = 180f;              // came in from the cab: facing the rear
            }
            else
            {
                r.alcove = bunkCache ?? SavedBunk() ?? CamperGeo.Alcove.For(2.05f, 0.95f, 1.45f);
                md = CamperGeo.Interior(r.spots, r.alcove);
            }
            var go = new GameObject("WV_CamperRoom");
            go.SetActive(false);
            go.transform.position = d.room;
            go.transform.rotation = Quaternion.identity;
            r.go = go;
            Transform tr = go.transform;

            GameObject inside = Part(tr, "WV_CamperInterior", PartMesh(md, CamperGeo.SubMain, "WV_CamperInteriorMesh"), d.bus ? CamperArt.BusMat() : CamperArt.IntMat(), true);
            if (d.bus) inside.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;       // (see the ceiling)
            if (gameCeiling)
            {
                var ceil = new GameObject("WV_CamperBusCeiling");
                ceil.transform.SetParent(tr, false);
                ceil.AddComponent<MeshFilter>().sharedMesh = busCeilMesh;
                MeshRenderer cr = ceil.AddComponent<MeshRenderer>();
                cr.sharedMaterial = busCeilMat;
                cr.lightmapIndex = -1;
                cr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;      // a real roof: the sun of the scene came straight through it and lit only the floor
            }
            r.winMat = CamperArt.LightMat("WV_CamperWindows");
            Part(tr, "WV_CamperWindows", PartMesh(md, CamperGeo.SubLight, "WV_CamperWindowsMesh"), r.winMat, false);

            foreach (BoxSpec b in r.spots)
            {
                if (b.tag == "col" || b.tag == "floor")
                {
                    bool isFloor = b.tag == "floor";
                    var cg = new GameObject(isFloor ? "WV_CamperFloor" : "WV_CamperWall");
                    cg.layer = isFloor ? floorLayer : wallLayer;
                    cg.transform.SetParent(tr, false);
                    cg.transform.localPosition = b.c;
                    cg.AddComponent<BoxCollider>().size = b.s;
                }
                else if (b.tag == "spawn") r.spawn = d.room + b.c;
                else if (b.tag == "spawn2") { r.spawn2 = d.room + b.c; r.hasSpawn2 = true; }
            }
            // daylight from the windows, and a faint glow at night so the room is not pitch black
            r.day = AddLight(tr, "WV_CamperDaylight", new Vector3(0f, r.alcove.H - 0.25f, 0.3f), new Color(0.80f, 0.86f, 1f), 8f, 0.9f);
            r.night = AddLight(tr, "WV_CamperNightGlow", new Vector3(0f, r.alcove.H - 0.3f, -0.6f), new Color(0.55f, 0.62f, 0.85f), 6f, 0.12f);
            if (d.bus)
            {
                // the bus's room is twice as long: a daylight for each half, and a glow that reaches both ends
                r.day2 = AddLight(tr, "WV_CamperDaylight2", new Vector3(0f, 1.3f, -2.3f), r.day.color, 9f, 0.9f);
                r.day.range = 9f;
                r.night.range = 10f;
                // low, at the height of the windows: up at the ceiling it made a bright spot on the bus's roof
                r.day.transform.localPosition = new Vector3(0f, 1.3f, 2.3f);
                r.night.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            }

            go.SetActive(true);
            room = r;
            placeLogLeft = 30; placeLast = (MeshLocationCategory)(-1);
            UpdateRoomLight(true);

            // what was in the wardrobe and the pantry of version 1.1.0 goes on the floor, along the right wall
            if (!string.IsNullOrEmpty(d.legacy))
            {
                int n = CamperStore.UnpackOnFloor(d.legacy, tr, new Vector3(0.05f, 0f, -0.6f));
                d.legacy = "";
                if (n > 0) Notice(L.T("Lo que tenías en el armario y la alacena quedó en el piso (", "What you had in the wardrobe and the pantry is on the floor (") + n + ")");
            }
        }

        internal bool CamperPointInRoom(Vector3 p) { return inCamper && InRoom(p, 0.5f); }

        int placeLogLeft;
        MeshLocationCategory placeLast = (MeshLocationCategory)(-1);

        /// <summary>Diagnostics: what the game says about placing something in the room (changes only, a few lines per visit).</summary>
        internal void CamperPlacementResult(PlayerManager pm, MeshLocationCategory result)
        {
            if (!inCamper || placeLogLeft <= 0 || result == placeLast) return;
            placeLast = result;
            placeLogLeft--;
            string hitInfo = "nothing";
            try
            {
                Camera cam = GameManager.GetMainCamera();
                RaycastHit h;
                if (cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out h, 10f, PlayerManager.GetLayerMaskForPlaceMeshRaycast()))
                    hitInfo = "'" + h.collider.name + "' layer " + h.collider.gameObject.layer + " at " + h.distance.ToString("0.00") + " m";
            }
            catch (Exception) { }
            string what = "";
            try { GameObject o = pm.GetObjectToPlace(); if (o != null) what = o.name; } catch (Exception) { }
            LoggerInstance.Msg("[Camper] placing '" + what + "' in the room: " + result + ", placement ray hits " + hitInfo);
        }

        bool InRoom(Vector3 p, float margin)
        {
            if (room == null || room.go == null) return false;
            Vector3 lp = room.go.transform.InverseTransformPoint(p);
            CamperGeo.Alcove a = room.alcove ?? new CamperGeo.Alcove();
            float zMin = -CamperGeo.RL * 0.5f, zMax = CamperGeo.RL * 0.5f + a.depth;
            return Mathf.Abs(lp.x) < CamperGeo.RW * 0.5f + margin && lp.z > zMin - margin && lp.z < zMax + margin && lp.y > -margin - 0.3f && lp.y < a.H + margin;
        }

        /// <summary>Things left in the room (on the floor, on whatever the player put there...).</summary>
        int CountRoomItems()
        {
            if (room == null || room.go == null) return 0;
            int n = 0;
            try
            {
                foreach (GearItem g in UnityEngine.Object.FindObjectsOfType<GearItem>())
                {
                    if (g == null || !g.gameObject.activeInHierarchy || g.m_InPlayerInventory) continue;
                    if (InRoom(g.transform.position, 0.5f)) n++;
                }
            }
            catch (Exception) { }
            return n;
        }

        /// <summary>Called when the game saves: how many things are in the room.</summary>
        void CamperSyncNow() { try { if (inCamper && room != null && room.data != null) room.data.items = CountRoomItems(); } catch (Exception) { } }

        static float BusDaylight = 2f;

        /// <summary>Daylight in the windows.</summary>
        void UpdateRoomLight(bool force)
        {
            CamperRoom r = room;
            if (r == null || r.go == null) return;
            float day = 0.05f;
            try
            {
                TimeOfDay tod = GameManager.GetTimeOfDayComponent();
                if (tod != null) day = tod.IsDay() ? 1f : 0.05f;
                Weather w = GameManager.GetWeatherComponent();
                if (w != null && day > 0.5f && (w.IsBlizzard() || w.IsHeavySnow())) day = 0.55f;
            }
            catch (Exception) { }
            r.dayNow = r.dayNow < 0f || force ? day : Mathf.MoveTowards(r.dayNow, day, 0.05f);
            if (r.winMat != null) r.winMat.color = new Color(r.dayNow, r.dayNow, r.dayNow * 0.95f + 0.05f, 1f);
            if (r.day != null) r.day.intensity = (r.day2 != null ? BusDaylight : 0.9f) * r.dayNow;
            if (r.day2 != null) r.day2.intensity = BusDaylight * r.dayNow;
        }

        void TickRoom(float dt)
        {
            CamperRoom r = room;
            if (r == null || r.go == null) { inCamper = false; room = null; return; }
            Transform pl = GameManager.GetPlayerTransform();
            Camera cam = GameManager.GetMainCamera();
            if (pl == null || cam == null) return;

            // safety: fell through the floor
            Vector3 lp = r.go.transform.InverseTransformPoint(pl.position);
            if (lp.y < -2f && Mathf.Abs(lp.x) < 8f && Mathf.Abs(lp.z) < 10f) { Snap(r.spawn, r.spawnYaw); return; }

            camperSlowT -= dt;
            if (camperSlowT <= 0f) { camperSlowT = 0.5f; UpdateRoomLight(false); }

            if (camperTransit != 0) return;
            try { if (InterfaceManager.IsOverlayActiveCached()) return; } catch (Exception) { }

            // the door
            Vector3 o = r.go.transform.InverseTransformPoint(cam.transform.position);
            Vector3 dir = r.go.transform.InverseTransformDirection(cam.transform.forward);
            foreach (BoxSpec b in r.spots)
            {
                if (b.tag != "door" && b.tag != "door2") continue;
                float t;
                if (!RayBox(o, dir, b.c - b.s * 0.5f, b.c + b.s * 0.5f, out t) || t > 2.4f) continue;
                hint = "[" + Settings.KeyHood() + "] " + L.T("Salir de la casa rodante", "Leave the motorhome");
                if (Keys.Down(Settings.KeyHood())) StartExit(b.tag == "door2");
                return;
            }
        }

        static bool RayBox(Vector3 o, Vector3 d, Vector3 mn, Vector3 mx, out float t)
        {
            t = 0f;
            float t0 = -1e9f, t1 = 1e9f;
            for (int i = 0; i < 3; i++)
            {
                float oi = i == 0 ? o.x : i == 1 ? o.y : o.z, di = i == 0 ? d.x : i == 1 ? d.y : d.z;
                float a = i == 0 ? mn.x : i == 1 ? mn.y : mn.z, b = i == 0 ? mx.x : i == 1 ? mx.y : mx.z;
                if (Mathf.Abs(di) < 1e-6f) { if (oi < a || oi > b) return false; continue; }
                float ta = (a - oi) / di, tb = (b - oi) / di;
                if (ta > tb) { float s = ta; ta = tb; tb = s; }
                t0 = Mathf.Max(t0, ta); t1 = Mathf.Min(t1, tb);
                if (t0 > t1) return false;
            }
            if (t1 < 0f) return false;
            t = Mathf.Max(0f, t0);
            return true;
        }
    }
}
