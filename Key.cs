using System;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The ignition key: a small lock with its key on the dashboard. Aim at it and hold the click to start or stop the engine.
    /// Also here: "Leave vehicle" only shows (and works) while looking toward the door.
    /// </summary>
    public partial class Mod
    {
        // ------------------------------------------------------------------ leaving the vehicle

        const float DoorViewDeg = 50f;      // how far to the door's side you have to look
        const float DoorDownDeg = 35f;      // the same looking down at the door itself, which from the seat is less to the side than its window

        /// <summary>One of the mod's own buttons is under the crosshair: only its label shows (the tailgate's button sits on the game's radio).</summary>
        internal bool OwnButton { get { return driving && dashboardLine.Length > 0; } }

        /// <summary>
        /// Seated, the game offers the door whatever you look at (its fallback when nothing else is under the crosshair), so "Leave
        /// vehicle" was always on screen. True = 'o' is a door and the player is not looking toward the way out.
        /// </summary>
        internal bool HideExit(GameObject o)
        {
            if (!driving || root == null || dummyCam == null || inVeh == null || o == null) return false;
            VehicleDoor used = inVeh.m_VehicleDoorUsed;
            if (used == null || o != used.gameObject || used.m_ExitPoint == null) return false;
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return false;

            // in the vehicle's own space, so a slope does not matter
            Vector3 f = fwdLocal; f.y = 0f;
            Vector3 look = root.InverseTransformDirection(cam.transform.forward);
            float down = -look.y;                                                       // 0 = level, 1 = straight down
            look.y = 0f;
            if (f.sqrMagnitude < 1e-4f || look.sqrMagnitude < 1e-4f) return false;
            Vector3 way = root.InverseTransformPoint(used.m_ExitPoint.transform.position) - root.InverseTransformPoint(dummyCam.position);
            float side = Vector3.Dot(way, Vector3.Cross(Vector3.up, f.normalized));     // the way out: + right, - left
            if (Mathf.Abs(side) < 0.1f) return false;
            float need = DoorViewDeg;
            Vector2 lim = inVeh.m_YawLimitDegrees;                                      // never beyond what the seat lets you turn
            float most = Mathf.Max(Mathf.Abs(lim.x), Mathf.Abs(lim.y));
            if (most > 1f) need = Mathf.Min(need, most * 0.75f);
            if (current == null || !current.isBus) need = Mathf.Lerp(need, Mathf.Min(need, DoorDownDeg), (down - 0.3f) / 0.3f);     // the bus's way out is the aisle, not a door beside the seat
            return Vector3.SignedAngle(f, look, Vector3.up) * Mathf.Sign(side) < need;
        }

        IntPtr lidLooked;
        bool lidIs;

        /// <summary>
        /// The hood, the trunk and the fuel cap are outside: nobody reaches them from the seat. In the mod's own cars the crosshair could slip between the
        /// dashboard and the windshield and meet the hood, and a click while driving opened it in front of the driver.
        /// </summary>
        internal bool OutOfReach(GameObject o)
        {
            if (!driving || o == null) return false;
            if (o.Pointer == lidLooked) return lidIs;
            lidLooked = o.Pointer;
            string n = o.name;
            return lidIs = n.Contains("HoodDoor") || n.Contains("TrunkDoor") || n.Contains("FuelCover") || n.Contains("Tailgate") || n.Contains("TailGate");
        }

        /// <summary>The player rides the snowmobile: out in the open, with nothing around.</summary>
        internal bool Riding { get { return driving && current != null && current.Sled && root != null && dummyCam != null && inVeh != null; } }

        Transform riderOf;
        readonly VehicleDoor[] riderSide = new VehicleDoor[2];      // the two halves of the seat, which are its "doors": left, right

        /// <summary>
        /// What can be used from the seat of the snowmobile. The game offers the way out when the crosshair meets the vehicle around the player, and here there
        /// is none; it offers instead whatever is in reach, the hood and the doors of the houses included. So: getting off, to the side one looks at, or nothing.
        /// </summary>
        internal GameObject RiderAim()
        {
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return null;
            Vector3 f = fwdLocal; f.y = 0f;
            Vector3 look = root.InverseTransformDirection(cam.transform.forward); look.y = 0f;
            if (f.sqrMagnitude < 1e-4f || look.sqrMagnitude < 1e-4f) return null;
            float a = Vector3.SignedAngle(f, look, Vector3.up);
            if (Mathf.Abs(a) < DoorViewDeg) return null;
            if (riderOf != root)
            {
                riderOf = root; riderSide[0] = riderSide[1] = null;
                foreach (VehicleDoor d in root.GetComponentsInChildren<VehicleDoor>(true))
                    if (d.m_ExitPoint != null) riderSide[root.InverseTransformPoint(d.m_ExitPoint.transform.position).x < 0f ? 0 : 1] = d;
            }
            VehicleDoor way = riderSide[a < 0f ? 0 : 1];
            if (way == null) way = inVeh.m_VehicleDoorUsed;
            return way != null ? way.gameObject : null;
        }

        // ------------------------------------------------------------------ where the key goes

        struct KeySpot { public Vector3 p, n; }

        // placed by hand in game by the author, one per kind of vehicle: position and facing, in vehicle space
        static readonly KeySpot keyTruck = new KeySpot { p = new Vector3(-0.2791f, 1.2475f, 1.0935f), n = new Vector3(0f, 0f, -1f) };
        static readonly KeySpot keyCar = new KeySpot { p = new Vector3(-0.2951f, 1.0174f, 1.1661f), n = new Vector3(0f, 0f, -1f) };
        static readonly KeySpot keyBus = new KeySpot { p = new Vector3(-0.8460f, 1.8570f, 4.1486f), n = new Vector3(0.5590f, 0.2562f, -0.7886f) };

        // ------------------------------------------------------------------ the model

        const float KeyOff = 0f, KeyOn = 40f, KeyStart = 75f;

        void EnsureKey(Veh v)
        {
            if (v == null || v.keyTried || v.root == null) return;
            v.keyTried = true;
            try
            {
                if (!v.isTruck) return;                         // other vehicles (experimental option) have no spot for it
                KeySpot s = v.own != null ? new KeySpot { p = v.own.keyAt, n = v.own.keyN } : v.isBus ? keyBus : v.isCar ? keyCar : keyTruck;
                Transform old = v.root.Find("WV_Key");
                if (old != null) { old.gameObject.SetActive(false); UnityEngine.Object.Destroy(old.gameObject); }

                var go = new GameObject("WV_Key");
                go.transform.SetParent(v.root, false);
                go.transform.position = v.root.TransformPoint(s.p);
                Vector3 kn = v.root.TransformDirection(s.n).normalized, up = v.root.up;
                Vector3 ku = up - kn * Vector3.Dot(up, kn);
                go.transform.rotation = Quaternion.LookRotation(kn, ku.sqrMagnitude > 1e-4f ? ku.normalized : v.root.forward);
                int layer = v.root.gameObject.layer;
                Renderer wr = v.body != null && v.body.pivotSteering != null ? v.body.pivotSteering.GetComponentInChildren<Renderer>() : null;
                if (wr != null) layer = wr.gameObject.layer;

                Material dark = Hood.Mat(new Color(0.16f, 0.16f, 0.17f));
                Material steel = Hood.Mat(new Color(0.58f, 0.56f, 0.52f));
                Material black = Hood.Mat(new Color(0.07f, 0.07f, 0.07f));
                // the lock: a short barrel with a bezel
                KeyPiece(go.transform, "Barrel", Geo.Prism(18, 0.017f, 0.02f, 0.003f), dark, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), layer);
                KeyPiece(go.transform, "Bezel", Geo.Prism(18, 0.021f, 0.004f, 0.0015f), steel, new Vector3(0f, 0f, 0.009f), Quaternion.Euler(90f, 0f, 0f), layer);
                // the key turns around the barrel's axis
                var turn = new GameObject("Turn").transform;
                turn.SetParent(go.transform, false);
                turn.localPosition = new Vector3(0f, 0f, 0.011f);
                KeyPiece(turn, "Shank", Geo.Box(new Vector3(0.0035f, 0.009f, 0.016f), 0.001f, 1), steel, new Vector3(0f, 0f, 0.007f), Quaternion.identity, layer);
                KeyPiece(turn, "Head", Geo.Box(new Vector3(0.006f, 0.026f, 0.024f), 0.003f, 2), black, new Vector3(0f, 0f, 0.026f), Quaternion.identity, layer);
                KeyPiece(turn, "Ring", Geo.Torus(0.009f, 0.0013f, 14, 6), steel, new Vector3(0f, -0.004f, 0.045f), Quaternion.Euler(0f, 0f, 90f), layer);
                v.keyRoot = go.transform;
                v.keyTurn = turn;
                v.keyAngle = v.isRunning ? KeyOn : KeyOff;
                turn.localRotation = Quaternion.AngleAxis(v.keyAngle, Vector3.forward);
            }
            catch (Exception e) { LoggerInstance.Warning("[Key] could not place the ignition key: " + e.Message); }
        }

        static void KeyPiece(Transform parent, string name, Mesh mesh, Material mat, Vector3 lp, Quaternion lr, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            go.transform.localRotation = lr;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.layer = layer;
        }

        // ------------------------------------------------------------------ using it

        int keyPhase = -1;           // -1 resting, 0 turning, 1 held while the starter cranks, 2 springing back
        bool keyWantsOn;
        float keyT, keyHold;

        /// <summary>Aiming at the key: hold the click to start or stop the engine. True if the key is under the crosshair.</summary>
        bool KeyAim(Veh v)
        {
            EnsureKey(v);
            Camera cam = GameManager.GetMainCamera();
            if (v.keyRoot == null || cam == null) return false;
            Vector3 d = v.keyRoot.TransformPoint(new Vector3(0f, 0f, 0.03f)) - cam.transform.position;
            float dist = d.magnitude;
            bool aimed = dist < 1.3f && dist > 0.05f && Vector3.Angle(cam.transform.forward, d) < Mathf.Max(2.5f, Mathf.Rad2Deg * Mathf.Atan2(0.035f, dist));
            if (!aimed) { keyHold = 0f; return false; }
            if (keyPhase >= 0 || startsT > 0f) { keyHold = 0f; return true; }
            dashboardLine = v.isRunning ? L.T("[Mantené el clic] Apagar el motor", "[Hold click] Turn the engine off") : L.T("[Mantené el clic] Arrancar el motor", "[Hold click] Start the engine");
            if (!Keys.Mouse(0)) { keyHold = 0f; return true; }
            keyHold += Time.deltaTime;
            if (keyHold >= 0.2f) { keyHold = 0f; keyPhase = 0; keyT = 0f; keyWantsOn = !v.isRunning; }
            return true;
        }

        /// <summary>Every frame while seated: the key turning, or going to where the engine's state leaves it (also when the menu starts it).</summary>
        void TickKey(float dt)
        {
            Veh v = current;
            if (v == null || v.keyTurn == null) { keyPhase = -1; return; }
            float rest = v.isRunning ? KeyOn : KeyOff, before = v.keyAngle;
            keyT += dt;
            if (keyPhase == 0)
            {
                float to = keyWantsOn ? KeyStart : KeyOff;
                v.keyAngle = Mathf.MoveTowards(v.keyAngle, to, 260f * dt);
                if (Mathf.Abs(v.keyAngle - to) < 0.01f)
                {
                    if (keyWantsOn != v.isRunning) ToggleEngine();
                    keyPhase = keyWantsOn ? 1 : -1; keyT = 0f;
                }
            }
            else if (keyPhase == 1) { if (startsT <= 0f && keyT > 0.12f) keyPhase = 2; }
            else
            {
                v.keyAngle = Mathf.MoveTowards(v.keyAngle, rest, 300f * dt);
                if (Mathf.Abs(v.keyAngle - rest) < 0.01f) keyPhase = -1;
            }
            if (v.keyAngle != before) v.keyTurn.localRotation = Quaternion.AngleAxis(v.keyAngle, Vector3.forward);
        }
    }
}
