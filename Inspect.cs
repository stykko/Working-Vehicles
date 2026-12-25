using System;
using System.Collections.Generic;
using System.Reflection;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// "Inspect engine" (from the engine menu): the view leaves the player and orbits the open engine with the mouse, like a
    /// workshop game. Every bolt, spark plug, boot and terminal clamp is loosened or tightened with a click, and a part whose
    /// fasteners are all loose (and with nothing mounted on top) is taken off with a click; a missing part is put back the
    /// same way and then has to be tightened. The player stands still meanwhile (the game's own "Locked" control mode).
    /// </summary>
    public partial class Mod
    {
        bool inspecting;
        Veh insVeh;
        GameObject insGO;
        Camera insCam, insMain;
        int insMainMask;
        readonly List<Camera> insOff = new List<Camera>();
        PlayerControlMode insPrev = PlayerControlMode.Normal;
        float insYaw, insPitch, insDist = 1f;
        Vector3 insPivot;                       // orbit centre, in the engine group's space
        Vector3 insMouse;
        Fastener insHovF;
        int insHovPart = -1, insHovSlot = -1;
        string insTip = "";
        bool insTipBad;

        // mode (left / right arrows): take apart (loosen, remove) or put together (install, tighten)
        bool insAssemble;
        // part list (up / down arrows): the selected part blinks green if it can come off (yellow if not, the ones in its way red)
        int insSel = -1;
        float insBlinkT;
        int insBlinkPart = -1;
        Color insBlinkCol;
        readonly List<int> insBlinkRed = new List<int>();
        // a fastener being turned: keep the button down until it is done
        Fastener insHold;
        float insHoldT, insHoldDur, insHoldFrom;
        Vector3 insHoldMouse;

        static readonly Color BlinkGreen = new Color(0.25f, 0.95f, 0.35f), BlinkYellow = new Color(1f, 0.85f, 0.15f), BlinkRed = new Color(1f, 0.18f, 0.12f);

        // Plain numbers on purpose: in this game every operation of Vector3, Matrix4x4 or Bounds is a call into the engine (about ten per
        // triangle pointed at, on hundreds of pieces: it halved the frame rate while inspecting).
        class PickMesh
        {
            public int part; public Transform tf; public Fastener f; public bool fixedM;
            public float[] v; public int[] t;                      // x, y, z of each vertex
            public float cx, cy, cz, ex, ey, ez;                   // bounds
            public readonly float[] to = new float[12];            // engine space -> mesh space, by rows
        }
        float insPickT;                                            // time left to look again at what is under the cursor
        readonly int[] insHave = new int[Hood.Slots];
        float insHaveT;                                            // the inventory is counted twice a second, not every frame
        string insReason; float insReasonT;
        int insFrames; float insSecs; double insMsUpdate, insMsDraw;      // what the inspection costs (logged when it closes)
        readonly System.Diagnostics.Stopwatch insWatch = new System.Diagnostics.Stopwatch();
        readonly List<PickMesh> insMeshes = new List<PickMesh>();

        internal static bool CursorWanted;
        static bool cursorPatched;

        // ------------------------------------------------------------------ start / end

        void StartInspect(Veh v)
        {
            if (v == null || v.hood == null || v.hood.Group == null || !v.hood.opened) { Notice(L.T("Abrí el capó primero", "Open the hood first")); return; }
            Camera main = GameManager.GetMainCamera();
            if (main == null) return;
            try
            {
                PatchCursor();
                insVeh = v;
                ApplyHood(v);
                Transform g = v.hood.Group;

                insGO = new GameObject("WV_InspectCam");
                insCam = insGO.AddComponent<Camera>();
                insCam.CopyFrom(main);
                insCam.nearClipPlane = 0.02f;
                insCam.fieldOfView = 55f;
                insCam.depth = main.depth + 2f;
                insMain = main;
                insMainMask = main.cullingMask;
                insOff.Clear();
                foreach (Camera c in main.GetComponentsInChildren<Camera>(true))
                    if (c != null && c != main && c.enabled) { c.enabled = false; insOff.Add(c); }
                main.cullingMask = 0;

                // start from where the player is looking, a little closer
                Vector3 pivotW = v.hood.PointEngine();
                insPivot = g.InverseTransformPoint(pivotW);
                Vector3 off = Quaternion.Inverse(g.rotation) * (main.transform.position - pivotW);
                if (off.sqrMagnitude < 0.01f) off = new Vector3(0f, 0.7f, 0.7f);
                off.Normalize();
                // (the mod's own cars: higher and farther away, for from in front the camera began between the grille and the radiator)
                // (the game's vehicles too: in front of a pickup it began behind the grille, all dark, and beside the bus in among its pipes)
                bool sled = v.Sled;                         // (its little engine stands free under the hood: closer, and from any side)
                insPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(off.y, -1f, 1f)) * Mathf.Rad2Deg, sled ? 34f : v.own != null ? 48f : v.isBus ? 38f : 42f, 80f);
                insYaw = Mathf.Atan2(-off.x, -off.z) * Mathf.Rad2Deg;
                insDist = sled ? 0.95f : v.own != null ? 1.4f : v.isBus ? 1.8f : 1.15f;

                PlayerManager pm = GameManager.GetPlayerManagerComponent();
                if (pm != null)
                {
                    insPrev = pm.GetControlMode();
                    if (insPrev == PlayerControlMode.Locked) insPrev = PlayerControlMode.Normal;
                    pm.SetControlMode(PlayerControlMode.Locked);
                }
                Hood.BoltSpeed = 8f;                       // the bolt follows the hand (the time is in the hold, see HoldTime)
                insAssemble = false;
                insSel = -1;
                insBlinkT = 0f; insBlinkPart = -1; insBlinkRed.Clear();
                insHold = null;
                PrepareIcons(v.Engine);
                WorkSounds.Prepare();
                BuildPickCache();
                insFrames = 0; insSecs = 0f; insMsUpdate = insMsDraw = 0.0;
                StateChanged();
                inspecting = true;
                CursorWanted = true;
                insMouse = Input.mousePosition;
                LoggerInstance.Msg("[Inspect] engine of '" + v.root.name + "': " + v.hood.Fasteners.Count + " fasteners, " + insMeshes.Count + " meshes to point at");
            }
            catch (Exception e)
            {
                LoggerInstance.Error("[Inspect] could not start: " + e);
                EndInspect();
            }
        }

        void EndInspect()
        {
            try { StopBlink(); CancelHold(); } catch (Exception) { }
            bool was = inspecting;
            inspecting = false;
            CursorWanted = false;
            try { if (insMain != null) insMain.cullingMask = insMainMask; } catch (Exception) { }
            foreach (Camera c in insOff) try { if (c != null) c.enabled = true; } catch (Exception) { }
            insOff.Clear();
            try { if (insGO != null) UnityEngine.Object.Destroy(insGO); } catch (Exception) { }
            insGO = null; insCam = null; insMain = null;
            if (was)
            {
                try
                {
                    PlayerManager pm = GameManager.GetPlayerManagerComponent();
                    if (pm != null && pm.GetControlMode() == PlayerControlMode.Locked) pm.SetControlMode(insPrev);
                }
                catch (Exception) { }
                try { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; } catch (Exception) { }
                if (insVeh != null)
                {
                    SaveVeh(insVeh);
                    int n = Math.Max(1, insFrames);
                    LoggerInstance.Msg("[Inspect] closed: " + (insFrames / Math.Max(0.01f, insSecs)).ToString("F0") + " fps on average; the mod per frame: " + (insMsUpdate / n).ToString("F2") + " ms looking, " + (insMsDraw / n).ToString("F2") + " ms drawing");
                }
            }
            insMeshes.Clear();
            insHovF = null; insHovPart = insHovSlot = -1;
            insVeh = null;
        }

        void PatchCursor()
        {
            if (cursorPatched) return;
            cursorPatched = true;
            try
            {
                MethodInfo m = typeof(InterfaceManager).GetMethod("ShouldEnableMousePointer", BindingFlags.Public | BindingFlags.Static);
                if (m != null) HarmonyInstance.Patch(m, postfix: new HarmonyLib.HarmonyMethod(typeof(Mod).GetMethod(nameof(PostMousePointer), BindingFlags.NonPublic | BindingFlags.Static)));
                else LoggerInstance.Warning("[Inspect] InterfaceManager.ShouldEnableMousePointer not found: the cursor may hide");
            }
            catch (Exception e) { LoggerInstance.Warning("[Inspect] cursor patch: " + e.Message); }
        }

        static void PostMousePointer(ref bool __result) { if (CursorWanted) __result = true; }

        // ------------------------------------------------------------------ every frame

        void UpdateInspect(bool seated)
        {
            insFrames++; insSecs += Time.unscaledDeltaTime;
            insWatch.Restart();
            InspectFrame(seated);
            insMsUpdate += insWatch.Elapsed.TotalMilliseconds;
        }

        /// <summary>A part or a bolt changed: what was remembered for a moment (pointed part, inventory, why it does not start) is looked up again.</summary>
        void StateChanged() { insPickT = insHaveT = insReasonT = 0f; }

        void InspectFrame(bool seated)
        {
            Veh v = insVeh;
            if (seated || v == null || v.root == null || v.hood == null || v.hood.Group == null || !v.hood.opened || insCam == null)
            {
                EndInspect();
                return;
            }
            Transform pj = GameManager.GetPlayerTransform();
            if (pj != null && (pj.position - v.hood.PointEngine()).sqrMagnitude > 64f) { EndInspect(); return; }
            if (Keys.Down(Settings.KeyHood()) || Keys.Down(KeyCode.Backspace) || Keys.Down(KeyCode.Escape)) { EndInspect(); return; }

            Transform g = v.hood.Group;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector3 mouse = Input.mousePosition;
            Vector3 dm = mouse - insMouse;
            insMouse = mouse;

            // orbit (right button), pan (middle button or WASD / QE), zoom (wheel)
            if (Keys.Mouse(1))
            {
                insYaw += dm.x * 0.25f;
                insPitch = Mathf.Clamp(insPitch - dm.y * 0.25f, -5f, 88f);
            }
            Vector3 pan = Vector3.zero;
            if (Keys.Mouse(2)) pan += (-dm.x * insCam.transform.right - dm.y * insCam.transform.up) * (0.0012f * insDist);
            float ks = 0.6f * insDist * dt;
            Vector3 fw = insCam.transform.forward; fw -= g.up * Vector3.Dot(fw, g.up);
            if (fw.sqrMagnitude > 0.0001f) fw.Normalize();
            if (Keys.Held(KeyCode.W)) pan += fw * ks;
            if (Keys.Held(KeyCode.S)) pan -= fw * ks;
            if (Keys.Held(KeyCode.D)) pan += insCam.transform.right * ks;
            if (Keys.Held(KeyCode.A)) pan -= insCam.transform.right * ks;
            if (Keys.Held(KeyCode.E)) pan += g.up * ks;
            if (Keys.Held(KeyCode.Q)) pan -= g.up * ks;
            if (pan.sqrMagnitude > 0f)
            {
                Vector3 p = insPivot + g.InverseTransformVector(pan);
                insPivot = new Vector3(Mathf.Clamp(p.x, -0.9f, 0.9f), Mathf.Clamp(p.y, 0f, 1.1f), Mathf.Clamp(p.z, -0.8f, v.own != null ? 1.2f : 0.8f));
            }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) insDist = Mathf.Clamp(insDist * (1f - wheel * 0.12f), 0.22f, 2.2f);

            PlaceInspectCamera();
            // 30 times a second is enough to follow the cursor; a click always looks first
            insPickT -= dt; insHaveT -= dt; insReasonT -= dt;
            if (insPickT <= 0f || Keys.Click(0) || Keys.Down(KeyCode.F)) { insPickT = 0.033f; PickInspect(); }

            if (Keys.Down(KeyCode.F))
            {
                Vector3? focus = insHovF != null ? insHovF.World : insHovSlot >= 0 ? v.hood.SlotWorld(insHovSlot) : insHovPart >= 0 ? v.hood.SlotWorld(insHovPart) : (Vector3?)null;
                if (focus.HasValue) { insPivot = g.InverseTransformPoint(focus.Value); insDist = Mathf.Min(insDist, 0.5f); }
            }
            // arrows: left / right change the mode, up / down go through the list of parts
            if (Keys.Down(KeyCode.LeftArrow) || Keys.Down(KeyCode.RightArrow)) SetMode(v, !insAssemble);
            if (Keys.Down(KeyCode.DownArrow)) Select(v, insSel < 0 ? 0 : (insSel + 1) % Rows(v));
            if (Keys.Down(KeyCode.UpArrow)) Select(v, insSel < 0 ? Rows(v) - 1 : (insSel - 1 + Rows(v)) % Rows(v));

            if (Keys.Click(0)) InspectClick();
            UpdateHold(v, dt);
            UpdateBlink(dt);
            WorkSounds.Tick(dt);
            if (!insAssemble) PlugsOut(v);
        }

        static int RowPart(Veh v, int row) { return v != null && v.NoBattery ? row : row == 0 ? Hood.BatteryPart : row - 1; }
        /// <summary>Rows of the list: the battery (if it has one) and the parts of this engine (the turbo, the last part, only on the bus).</summary>
        static int Rows(Veh v) { return (v != null && v.NoBattery ? 0 : 1) + Parts.CountFor(v != null && v.isBus); }

        void SetMode(Veh v, bool assemble)
        {
            CancelHold();
            StateChanged();
            insAssemble = assemble;
            if (assemble)
            {
                // plugs that came out are back in the hand, sitting in their holes, ready to be screwed in
                foreach (Fastener f in v.hood.Fasteners)
                    if (f.popped) { f.popped = false; f.Apply(); }
            }
            Notice(assemble ? L.T("Modo: ARMAR (instalar piezas y ajustar)", "Mode: ASSEMBLE (install parts and tighten)")
                            : L.T("Modo: DESARMAR (aflojar y sacar piezas)", "Mode: TAKE APART (loosen and remove parts)"));
            if (insSel >= 0) Select(v, insSel);
        }

        /// <summary>Selects a row of the list and makes its part blink: green if it can come off now (or, assembling, if it is
        /// in place and tight / can be installed), yellow if not; the parts in its way blink red.</summary>
        void Select(Veh v, int row)
        {
            StopBlink();
            insSel = row;
            int p = RowPart(v, row);
            insBlinkPart = p;
            insBlinkT = 3f;
            if (!SlotInstalled(v, p))
            {
                insBlinkCol = SlotOffered(v, p) ? BlinkGreen : BlinkYellow;
                if (p != Hood.BatteryPart) foreach (int o in Parts.OverOf(p, v.Engine)) if (SlotInstalled(v, o)) insBlinkRed.Add(o);
                return;
            }
            if (!insAssemble)
            {
                List<int> b = p == Hood.BatteryPart ? new List<int>() : Parts.Blocking(p, v.parts, v.Engine);
                insBlinkCol = b.Count == 0 ? BlinkGreen : BlinkYellow;
                insBlinkRed.AddRange(b);
            }
            else insBlinkCol = LooseCount(v, p) == 0 ? BlinkGreen : BlinkYellow;
        }

        void UpdateBlink(float dt)
        {
            if (insBlinkT <= 0f || insVeh == null) return;
            insBlinkT -= dt;
            if (insBlinkT <= 0f) { StopBlink(); return; }
            float a = 0.25f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f));
            Hood h = insVeh.hood;
            if (insBlinkPart >= 0 && SlotInstalled(insVeh, insBlinkPart)) h.Highlight(insBlinkPart, insBlinkCol, a);
            foreach (int o in insBlinkRed) h.Highlight(o, BlinkRed, a);
        }

        void StopBlink()
        {
            if (insVeh != null && insVeh.hood != null)
            {
                if (insBlinkPart >= 0) insVeh.hood.Highlight(insBlinkPart, Color.white, 0f);
                foreach (int o in insBlinkRed) insVeh.hood.Highlight(o, Color.white, 0f);
            }
            insBlinkT = 0f;
            insBlinkRed.Clear();
        }

        // ---- turning a fastener: hold the button

        float HoldTime(Fastener f)
        {
            if (!f.tool) return 0.35f;
            float k = ToolLevel() >= 2 ? 0.7f : 1f;
            switch (f.kind)
            {
                case "plug": return 1.3f * k;
                case "clamp": return 0.8f * k;
                default: return 1.0f * k;
            }
        }

        void StartHold(Veh v, Fastener f)
        {
            string blk = BlockedBy(v, f.part);
            if (blk != null) { Notice(L.T("Primero sacá: ", "Remove first: ") + blk); return; }
            if (f.tool && ToolLevel() == 0) { Notice(L.T("Necesitás herramientas simples o de calidad", "You need simple or quality tools")); return; }
            if (f.Loose != insAssemble)
            {
                Notice(insAssemble ? L.T("Ya está ajustado (pasá a DESARMAR con las flechas para aflojarlo)", "Already tight (switch to TAKE APART with the arrows to loosen it)")
                                   : L.T("Ya está flojo (pasá a ARMAR con las flechas para ajustarlo)", "Already loose (switch to ASSEMBLE with the arrows to tighten it)"));
                return;
            }
            insHold = f;
            insHoldT = 0f;
            insHoldDur = HoldTime(f);
            insHoldFrom = f.Loose ? 1f : 0f;
            insHoldMouse = Input.mousePosition;
            WorkSounds.Hold(f.kind, insHoldDur);
        }

        void UpdateHold(Veh v, float dt)
        {
            Fastener f = insHold;
            if (f == null) return;
            if (!Keys.Mouse(0) || (Input.mousePosition - insHoldMouse).magnitude > 60f * Ui.Sc || !Present(v, f)) { CancelHold(); return; }
            insHoldT += dt;
            WorkSounds.HoldTick(insHoldT);
            float frac = Mathf.Clamp01(insHoldT / insHoldDur);
            f.target = Mathf.Lerp(insHoldFrom, 1f - insHoldFrom, frac);
            if (frac >= 1f)
            {
                insHold = null;
                ToggleFastener(v, f);
            }
        }

        void CancelHold()
        {
            if (insHold != null) { insHold.target = insHoldFrom; WorkSounds.HoldCancel(); }     // let go: it goes back
            insHold = null;
        }

        /// <summary>After the game moved the player and the camera: put our camera in its place and keep the cursor free.</summary>
        void LateInspect()
        {
            if (!inspecting) return;
            if (Time.timeScale < 0.01f || insCam == null || insVeh == null || insVeh.hood == null || insVeh.hood.Group == null) { EndInspect(); return; }
            PlaceInspectCamera();
            try { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } catch (Exception) { }
        }

        void PlaceInspectCamera()
        {
            Transform g = insVeh.hood.Group;
            Vector3 pivotW = g.TransformPoint(insPivot);
            Vector3 dir = Quaternion.Euler(insPitch, insYaw, 0f) * Vector3.back;
            Vector3 pos = pivotW + g.rotation * dir * insDist;
            insCam.transform.position = pos;
            insCam.transform.rotation = Quaternion.LookRotation(pivotW - pos, g.up);
        }

        // ------------------------------------------------------------------ pointing at things

        void BuildPickCache()
        {
            insMeshes.Clear();
            if (insCam == null || insVeh == null || insVeh.hood == null) return;     // easy mode works from the engine menu, outside the inspection
            Hood h = insVeh.hood;
            var owner = new Dictionary<IntPtr, Fastener>();
            foreach (Fastener f in h.Fasteners)
                foreach (Transform m in f.movers)
                    if (m != null)
                        foreach (Transform c in m.GetComponentsInChildren<Transform>(true)) owner[c.Pointer] = f;   // washer and thread count as the bolt
            var done = new HashSet<IntPtr>();
            // the pieces of each part as they were before the merge (they never move: their place is stored, in engine space)
            var flat = new Dictionary<IntPtr, PickMesh>();
            foreach (Hood.PickPiece pp in h.PickPieces)
            {
                if (pp.mesh == null) continue;
                try
                {
                    var pm = new PickMesh { part = pp.part, fixedM = true };
                    if (!Flatten(pm, pp.mesh, flat)) continue;
                    Rows(pm.to, pp.groupFromMesh.inverse);
                    insMeshes.Add(pm);
                }
                catch (Exception) { }
            }
            for (int p = 0; p < Hood.Slots; p++)
            {
                Transform o = h.SlotObject(p);
                if (o == null) continue;
                foreach (MeshFilter mf in o.GetComponentsInChildren<MeshFilter>(true))
                {
                    // the merged meshes are already there as their pieces; wear marks are only paint
                    bool skip = false;
                    for (Transform t = mf.transform; t != null && t != o; t = t.parent)
                        if (t.name == Hood.BakedName || t.name == "WV_Wear") { skip = true; break; }
                    if (!skip) AddPick(mf, p, owner, done, flat);
                }
            }
            // bolts that stay on the engine but belong to a part (the belt tensioners)
            foreach (Fastener f in h.Fasteners)
                foreach (Transform m in f.movers)
                    if (m != null)
                        foreach (MeshFilter mf in m.GetComponentsInChildren<MeshFilter>(true)) AddPick(mf, f.part, owner, done, flat);
        }

        void AddPick(MeshFilter mf, int p, Dictionary<IntPtr, Fastener> owner, HashSet<IntPtr> done, Dictionary<IntPtr, PickMesh> flat)
        {
            Mesh me = mf.sharedMesh;
            if (me == null || !done.Add(mf.transform.Pointer)) return;
            try
            {
                var pm = new PickMesh { part = p, tf = mf.transform };
                if (!Flatten(pm, me, flat)) return;
                Fastener f;
                if (owner.TryGetValue(mf.transform.Pointer, out f)) pm.f = f;
                insMeshes.Add(pm);
            }
            catch (Exception) { }
        }

        /// <summary>The shape of a mesh as plain numbers (shared by all the pieces that use the same mesh). false = nothing to point at.</summary>
        static bool Flatten(PickMesh pm, Mesh me, Dictionary<IntPtr, PickMesh> flat)
        {
            PickMesh s;
            if (!flat.TryGetValue(me.Pointer, out s))
            {
                s = new PickMesh();
                Vector3[] v = me.vertices;
                int[] t = me.triangles;
                if (v != null && t != null && t.Length >= 3)
                {
                    s.v = new float[v.Length * 3];
                    for (int i = 0; i < v.Length; i++) { s.v[i * 3] = v[i].x; s.v[i * 3 + 1] = v[i].y; s.v[i * 3 + 2] = v[i].z; }
                    s.t = t;
                    Bounds b = me.bounds;
                    s.cx = b.m_Center.x; s.cy = b.m_Center.y; s.cz = b.m_Center.z;
                    s.ex = b.m_Extents.x + 1e-5f; s.ey = b.m_Extents.y + 1e-5f; s.ez = b.m_Extents.z + 1e-5f;
                }
                flat[me.Pointer] = s;
            }
            pm.v = s.v; pm.t = s.t;
            pm.cx = s.cx; pm.cy = s.cy; pm.cz = s.cz; pm.ex = s.ex; pm.ey = s.ey; pm.ez = s.ez;
            return s.v != null;
        }

        static void Rows(float[] r, Matrix4x4 m)
        {
            r[0] = m.m00; r[1] = m.m01; r[2] = m.m02; r[3] = m.m03;
            r[4] = m.m10; r[5] = m.m11; r[6] = m.m12; r[7] = m.m13;
            r[8] = m.m20; r[9] = m.m21; r[10] = m.m22; r[11] = m.m23;
        }

        bool SlotInstalled(Veh v, int p)
        {
            if (p == Hood.BatteryPart) return v.battery;
            return v.parts != null && p < v.parts.Length && v.parts[p] >= 0f;
        }

        /// <summary>The fastener is there to be turned: its part is installed and it was not unscrewed all the way out.</summary>
        bool Present(Veh v, Fastener f)
        {
            return f.parent != null && f.parent.gameObject.activeInHierarchy && SlotInstalled(v, f.part) && !f.Gone;
        }

        Texture2D PartIcon(int p, int kind) { int ty = Parts.TypeOf(p, kind); return ty >= Parts.OldCount ? PartItems.PanelIcon(ty) : null; }

        /// <summary>Pictures of the parts that have no drawn icon (taken from their 3D model, once, outside of the drawing).</summary>
        void PrepareIcons(int kind)
        {
            for (int i = 0; i < Parts.CountFor(kind == Parts.Diesel); i++)
            {
                int ty = Parts.TypeOf(i, kind);
                if (ty < Parts.OldCount) continue;
                try { PartItems.Icon(ty); PartItems.PanelIcon(ty); } catch (Exception) { }
            }
        }

        void PickInspect()
        {
            Veh v = insVeh;
            Hood h = v.hood;
            insHovF = null; insHovPart = insHovSlot = -1;
            insTip = ""; insTipBad = false;
            Vector3 mouse = Input.mousePosition;
            float sc = Ui.Sc;

            // a missing part's empty place (a label on screen, only when assembling, and only the label itself)
            if (insAssemble)
            {
                float H = Screen.height;
                Vector2 mg = new Vector2(mouse.x, H - mouse.y);
                LayoutSlots(v, H);
                for (int p = 0; p < Hood.Slots; p++)
                    if (slotRect[p].m_Width > 0f && slotRect[p].Contains(mg)) { insHovSlot = p; break; }
            }

            if (insHovSlot < 0)
            {
                // the nearest mesh under the cursor
                Ray r = insCam.ScreenPointToRay(mouse);
                // everything in engine space: the fixed pieces need no call to the game at all (this runs every frame)
                Transform gT = h.Group;
                Matrix4x4 w2g = gT.worldToLocalMatrix;
                Vector3 og = w2g.MultiplyPoint3x4(r.origin), dg = w2g.MultiplyVector(r.direction);
                var on = new bool[Hood.Slots];
                for (int p = 0; p < Hood.Slots; p++) on[p] = SlotInstalled(v, p);
                float best = float.MaxValue;                // along the ray, the same measure in every piece's space
                PickMesh hit = null;
                Matrix4x4 g2w = gT.localToWorldMatrix;
                Fastener lastF = null; bool lastOn = false;
                foreach (PickMesh pm in insMeshes)
                {
                    if (pm.part >= 0 && pm.part < Hood.Slots && !on[pm.part]) continue;
                    if (!pm.fixedM)
                    {
                        if (pm.f != null)
                        {
                            // the pieces of a bolt (head, washer, thread) come one after the other
                            if (pm.f != lastF) { lastF = pm.f; lastOn = Present(v, lastF); }
                            if (!lastOn || pm.tf == null) continue;
                        }
                        else if (pm.tf == null || !pm.tf.gameObject.activeInHierarchy) continue;
                        Rows(pm.to, pm.tf.worldToLocalMatrix * g2w);
                    }
                    float t = RayMesh(pm, og.x, og.y, og.z, dg.x, dg.y, dg.z, best);
                    if (t >= 0f && t < best) { best = t; hit = pm; }
                }
                if (hit != null)
                {
                    insHovPart = hit.part;
                    insHovF = hit.f;
                    if (insHovF == null)
                    {
                        // close to a fastener of that part: that is what you meant
                        Vector3 hp = r.origin + r.direction * best;
                        float near = 0.025f * Mathf.Max(0.5f, h.Group.lossyScale.x);
                        foreach (Fastener f in h.Fasteners)
                        {
                            if (f.part != hit.part || !Present(v, f)) continue;
                            float fd = (f.World - hp).magnitude;
                            if (fd < near) { near = fd; insHovF = f; }
                        }
                    }
                }
            }
            insTip = TipFor(v, out insTipBad);
        }

        // Möller-Trumbore in plain numbers: how far along the ray (engine space) the nearest triangle closer than 'max' is (-1 = none)
        static float RayMesh(PickMesh m, float gx, float gy, float gz, float hx, float hy, float hz, float max)
        {
            float[] k = m.to;
            float ox = k[0] * gx + k[1] * gy + k[2] * gz + k[3], oy = k[4] * gx + k[5] * gy + k[6] * gz + k[7], oz = k[8] * gx + k[9] * gy + k[10] * gz + k[11];
            float dx = k[0] * hx + k[1] * hy + k[2] * hz, dy = k[4] * hx + k[5] * hy + k[6] * hz, dz = k[8] * hx + k[9] * hy + k[10] * hz;

            // the box first: almost every piece ends here
            float lo = 0f, hi = max;
            if (!Slab(ox - m.cx, dx, m.ex, ref lo, ref hi) || !Slab(oy - m.cy, dy, m.ey, ref lo, ref hi) || !Slab(oz - m.cz, dz, m.ez, ref lo, ref hi)) return -1f;

            float[] v = m.v; int[] t = m.t;
            float best = -1f;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i] * 3, b = t[i + 1] * 3, c = t[i + 2] * 3;
                float ax = v[a], ay = v[a + 1], az = v[a + 2];
                float ux = v[b] - ax, uy = v[b + 1] - ay, uz = v[b + 2] - az;
                float wx = v[c] - ax, wy = v[c + 1] - ay, wz = v[c + 2] - az;
                float px = dy * wz - dz * wy, py = dz * wx - dx * wz, pz = dx * wy - dy * wx;
                float det = ux * px + uy * py + uz * pz;
                if (det > -1e-12f && det < 1e-12f) continue;
                float inv = 1f / det;
                float sx = ox - ax, sy = oy - ay, sz = oz - az;
                float u = (sx * px + sy * py + sz * pz) * inv;
                if (u < 0f || u > 1f) continue;
                float qx = sy * uz - sz * uy, qy = sz * ux - sx * uz, qz = sx * uy - sy * ux;
                float w = (dx * qx + dy * qy + dz * qz) * inv;
                if (w < 0f || u + w > 1f) continue;
                float dist = (wx * qx + wy * qy + wz * qz) * inv;
                if (dist > 0f && dist < max) { max = dist; best = dist; }
            }
            return best;
        }

        static bool Slab(float o, float d, float e, ref float lo, ref float hi)
        {
            if (d > -1e-9f && d < 1e-9f) return o >= -e && o <= e;
            float a = (-e - o) / d, b = (e - o) / d;
            if (a > b) { float s = a; a = b; b = s; }
            if (a > lo) lo = a;
            if (b < hi) hi = b;
            return lo <= hi;
        }

        /// <summary>Where the "+ part" labels of the empty places are drawn (GUI coordinates; no width = no label). Places next to each other get theirs one under the other.</summary>
        void LayoutSlots(Veh v, float H)
        {
            float k = Ui.Sc, hh = 28f * k, gap = 3f * k, fs = Ui.FontFit(17f, k);
            for (int p = 0; p < slotRect.Length; p++)
            {
                slotRect[p] = default(Rect);
                if (!SlotOffered(v, p)) continue;
                Vector3 sp = insCam.WorldToScreenPoint(v.hood.SlotWorld(p));
                if (sp.z <= 0f) continue;
                float w = Ui.TextWidth("+ " + SlotName(p), fs, true) + 22f * k, x = sp.x - w * 0.5f, y = H - sp.y - hh * 0.5f;
                for (int o = 0; o < p; o++)
                {
                    Rect q = slotRect[o];
                    if (q.m_Width <= 0f || x >= q.m_XMin + q.m_Width || q.m_XMin >= x + w || y >= q.m_YMin + hh + gap || q.m_YMin >= y + hh + gap) continue;
                    y = q.m_YMin + hh + gap;
                    o = -1;                             // lower now: it may cover another one
                }
                slotRect[p] = new Rect(x, y, w, hh);
            }
        }
        readonly Rect[] slotRect = new Rect[Hood.Slots];

        /// <summary>A missing part whose base is in place: its empty spot can be clicked to put it back.</summary>
        bool SlotOffered(Veh v, int p)
        {
            if (SlotInstalled(v, p)) return false;
            if (p == Hood.BatteryPart) return !v.NoBattery;
            if (!Parts.Fits(p, v.isBus)) return false;
            if (Parts.MissingBase(p, v.parts, v.Engine) >= 0) return false;
            foreach (int o in Parts.OverOf(p, v.Engine)) if (SlotInstalled(v, o)) return false;
            return true;
        }

        string BlockedBy(Veh v, int p)
        {
            if (p == Hood.BatteryPart || v.parts == null) return null;
            List<int> b = Parts.Blocking(p, v.parts, v.Engine);
            return b.Count > 0 ? Parts.NameFor(b[0], v.Engine) : null;
        }

        /// <summary>Name of a part on this screen. On the engine itself, whose it is goes without saying ("V8 fan": loose in the inventory it does say so).</summary>
        string SlotName(int p)
        {
            if (p == Hood.BatteryPart) return L.T("Batería", "Battery");
            int kind = insVeh != null ? insVeh.Engine : Parts.Four;
            string full = Parts.NameFor(p, kind), s;
            if (kind < Parts.Eight) return full;
            if (!shortNames.TryGetValue(full, out s))
            {
                s = full;
                foreach (string w in ownWords) s = s.Replace(w, "");
                shortNames[full] = s = char.ToUpperInvariant(s[0]) + s.Substring(1);
            }
            return s;
        }
        readonly Dictionary<string, string> shortNames = new Dictionary<string, string>();
        static readonly string[] ownWords = { "Injected V8 ", " V8 inyección", "V8 ", " V8", "Snowmobile ", " de moto", "Inline-6 ", " L6" };
        int InsType(int p) { return Parts.TypeOf(p, insVeh != null ? insVeh.Engine : Parts.Four); }

        /// <summary>How many of that part the player carries (looked up twice a second: it goes through the whole inventory).</summary>
        int Have(int p)
        {
            if (insHaveT <= 0f)
            {
                insHaveT = 0.5f;
                for (int i = 0; i < insHave.Length; i++) insHave[i] = -1;
            }
            if (insHave[p] < 0) insHave[p] = HaveNow(p);
            return insHave[p];
        }

        int HaveNow(int p)
        {
            if (p == Hood.BatteryPart) return BatteriesInInventory();
            return PartItems.Active ? PartItems.HowMany(InsType(p)) : Storage.HowMany(InsType(p));
        }

        /// <summary>0 no tools, 1 simple tools, 2 quality tools.</summary>
        static int ToolLevel()
        {
            try
            {
                Inventory inv = GameManager.GetInventoryComponent();
                if (inv == null) return 0;
                if (inv.GetNumGearWithName("GEAR_HighQualityTools") > 0) return 2;
                if (inv.GetNumGearWithName("GEAR_SimpleTools") > 0) return 1;
            }
            catch (Exception) { }
            return 0;
        }

        static string FastenerName(Fastener f)
        {
            switch (f.kind)
            {
                case "plug": return L.T("bujía", "spark plug");
                case "clip": return L.T("capuchón", "boot");
                case "clamp": return L.T("borne", "terminal clamp");
                default: return L.T("tornillo", "bolt");
            }
        }

        int LooseCount(Veh v, int p)
        {
            return LooseBits(Bolts.Get(v)[p]);
        }

        static int LooseBits(int m)
        {
            int n = 0;
            for (int b = 0; b < 30; b++) if (((m >> b) & 1) != 0) n++;
            return n;
        }

        string TipFor(Veh v, out bool bad)
        {
            bad = false;
            Hood h = v.hood;
            if (insHovSlot >= 0)
            {
                int n = Have(insHovSlot);
                if (n <= 0) { bad = true; return L.T("Falta: ", "Missing: ") + SlotName(insHovSlot) + L.T(" · no tenés una en el inventario", " · you don't have one in your inventory"); }
                return L.T("Clic: instalar ", "Click: install ") + SlotName(insHovSlot) + L.T(" (tenés ", " (you have ") + n + ")";
            }
            if (insHovF != null)
            {
                Fastener f = insHovF;
                string what = FastenerName(f) + " · " + SlotName(f.part);
                string blk = BlockedBy(v, f.part);
                if (blk != null) { bad = true; return what + L.T(" · primero sacá: ", " · remove first: ") + blk; }
                if (f.tool && ToolLevel() == 0) { bad = true; return what + L.T(" · necesitás herramientas (simples o de calidad)", " · you need tools (simple or quality)"); }
                bool loose = f.Loose;
                if (insAssemble)
                {
                    if (!loose) return what + L.T(" · ajustado", " · tight");
                    if (f.kind == "plug") return what + L.T(" · mantené clic: enroscar", " · hold click: screw in");
                    if (f.kind == "clip") return what + L.T(" · mantené clic: poner", " · hold click: put on");
                    return what + L.T(" · mantené clic: ajustar", " · hold click: tighten");
                }
                if (loose) return what + L.T(" · flojo", " · loose");
                if (f.kind == "plug") return what + L.T(" · mantené clic: desenroscar y sacar", " · hold click: unscrew and take out");
                if (f.kind == "clip") return what + L.T(" · mantené clic: soltar", " · hold click: pull off");
                return what + L.T(" · mantené clic: aflojar", " · hold click: loosen");
            }
            if (insHovPart >= 0)
            {
                int p = insHovPart;
                float c = p == Hood.BatteryPart ? v.batteryCondition : v.parts[p];
                string what = SlotName(p) + " " + Parts.Pct(c);
                int total = h.CountOf(p), loose = LooseCount(v, p);
                if (insAssemble) return what + (loose > 0 ? " · " + loose + L.T(" por ajustar", " to tighten") : L.T(" · ajustada", " · tight"));
                string blk = BlockedBy(v, p);
                if (blk != null) { bad = true; return what + L.T(" · primero sacá: ", " · remove first: ") + blk; }
                if (loose < total) return what + " · " + (total - loose) + L.T(" por aflojar", " still tight");
                return what + L.T(" · clic: sacar", " · click: take off");
            }
            return "";
        }

        // ------------------------------------------------------------------ actions

        void InspectClick()
        {
            Veh v = insVeh;
            if (insHold != null) return;
            if (insHovSlot >= 0) { if (!v.hood.Busy) InstallSlot(v, insHovSlot); return; }
            if (insHovF != null) { StartHold(v, insHovF); return; }
            if (insHovPart >= 0 && !insAssemble && !v.hood.Busy) RemoveSlot(v, insHovPart);
        }

        void ToggleFastener(Veh v, Fastener f)
        {
            string blk = BlockedBy(v, f.part);
            if (blk != null) { Notice(L.T("Primero sacá: ", "Remove first: ") + blk); return; }
            if (f.tool && ToolLevel() == 0) { Notice(L.T("Necesitás herramientas simples o de calidad", "You need simple or quality tools")); return; }
            int[] mask = Bolts.Get(v);
            bool wasLoose = ((mask[f.part] >> f.bit) & 1) != 0;
            mask[f.part] ^= 1 << f.bit;
            StateChanged();
            // a spark plug, once unscrewed, comes out of its hole (it is not left sitting there to be screwed in again by mistake)
            if (f.kind == "plug") f.popped = !wasLoose;
            v.hood.SetLoose(mask, false);
            if (v.isRunning) v.isRunning = false;
        }

        /// <summary>Plugs that came out: when the last one is out, the set goes to the inventory by itself.</summary>
        void PlugsOut(Veh v)
        {
            int p = Parts.SparkPlugs;
            if (!SlotInstalled(v, p) || v.hood.Busy) return;
            int n = 0;
            foreach (Fastener f in v.hood.Fasteners)
            {
                if (f.part != p) continue;
                if (!f.Gone) return;
                n++;
            }
            if (n > 0) RemoveSlot(v, p);
        }

        /// <summary>What a part is made of, for the sound it makes when it is handled (see WorkSounds.Part).</summary>
        static string Stuff(int p, int kind)
        {
            if (kind == Parts.Stroke)
                switch (Parts.Slot(p))
                {
                    case Parts.Alternator: case Parts.Head: case Parts.Camshaft: case Parts.AccBelt: return "heavy";     // magneto, head, cylinder, exhaust
                    case Parts.Cap: case Parts.TimingCover: case Parts.Starter: case Parts.Fan: return "cover";          // shroud, belt guard, recoil starter, fan
                    case Parts.Gasket: case Parts.TimingBelt: return "belt";
                    default: return "small";             // plug, coil, carburetor
                }
            switch (p)
            {
                case Hood.BatteryPart:
                case Parts.Alternator: case Parts.Head: case Parts.Camshaft: case Parts.AcCompressor: case Parts.Starter: case Parts.Turbo: return "heavy";
                case Parts.Cap: case Parts.TimingCover: case Parts.Fan: return "cover";
                case Parts.Gasket: case Parts.TimingBelt: case Parts.AccBelt: return "belt";
                default: return "small";                 // spark plugs, wires, glow plugs
            }
        }

        void RemoveSlot(Veh v, int p)
        {
            if (!SlotInstalled(v, p)) return;
            string blk = BlockedBy(v, p);
            if (blk != null) { Notice(L.T("Primero sacá: ", "Remove first: ") + blk); return; }
            int[] mask = Bolts.Get(v);
            int left = v.hood.CountOf(p) - LooseCount(v, p);
            if (left > 0) { Notice(L.T("Faltan aflojar ", "Still to loosen: ") + left); return; }
            if (p == Hood.BatteryPart)
            {
                ActionBattery(v);
                if (!v.battery) mask[p] = 0;
            }
            else
            {
                if (PartItems.Active)
                {
                    if (!PartItems.Give(Parts.TypeOf(p, v.Engine), v.parts[p])) { Notice(L.T("No pude pasarla al inventario", "Could not move it to the inventory")); return; }
                }
                else Storage.pack.Add(new InPack { type = Parts.TypeOf(p, v.Engine), condition = v.parts[p] });
                Notice(Parts.NameFor(p, v.Engine) + L.T(" retirada (está en tu inventario)", " removed (it's in your inventory)"));
                v.parts[p] = -1f;
                mask[p] = 0;
                ChangeOfParts(v);
            }
            WorkSounds.Part(Stuff(p, v.Engine), false);
            StateChanged();
            v.hood.SetLoose(mask, true);
            LoggerInstance.Msg("[Inspect] " + (p == Hood.BatteryPart ? "battery" : Parts.NameIn[p]) + " taken off '" + v.root.name + "'");
        }

        /// <summary>Easy mode (option): the part comes off or goes on from the engine menu, with no bolts to turn.</summary>
        void EasyPart(Veh v, int p)
        {
            if (v == null || v.hood == null) return;
            if (SlotInstalled(v, p))
            {
                int[] mask = Bolts.Get(v);
                mask[p] = v.hood.AllBits(p);              // everything that holds it counts as loose
                RemoveSlot(v, p);
                if (SlotInstalled(v, p)) { mask[p] = 0; v.hood.SetLoose(mask, true); }    // it could not come off (something in the way): it stays as it was
            }
            else InstallSlot(v, p, true);
        }

        void InstallSlot(Veh v, int p) { InstallSlot(v, p, false); }

        void InstallSlot(Veh v, int p, bool tight)
        {
            int[] mask = Bolts.Get(v);
            if (p == Hood.BatteryPart)
            {
                ActionBattery(v);
                if (!v.battery) return;
            }
            else
            {
                int b = Parts.MissingBase(p, v.parts, v.Engine);
                if (b >= 0) { Notice(L.T("Primero instalá: ", "Install first: ") + Parts.NameFor(b, v.Engine)); return; }
                foreach (int o in Parts.OverOf(p, v.Engine))
                    if (SlotInstalled(v, o)) { Notice(L.T("Primero sacá: ", "Remove first: ") + Parts.NameFor(o, v.Engine)); return; }
                float c = PartItems.Active ? PartItems.Take(Parts.TypeOf(p, v.Engine)) : Storage.TakeBest(Parts.TypeOf(p, v.Engine));
                if (c < 0f) { Notice(L.T("No tenés ", "You don't have ") + Parts.NameFor(p, v.Engine) + L.T(" en el inventario", " in your inventory")); return; }
                v.parts[p] = c;
                Notice(Parts.NameFor(p, v.Engine) + (tight ? L.T(" instalada", " installed") : L.T(" puesta: ahora ajustá sus tornillos", " in place: now tighten its bolts")));
                ChangeOfParts(v);
            }
            WorkSounds.Part(Stuff(p, v.Engine), true);
            StateChanged();
            mask[p] = tight ? 0 : v.hood.AllBits(p);  // a part that was just put in place is not tightened yet (easy mode: it is)
            v.hood.SetLoose(mask, true);
            BuildPickCache();
            LoggerInstance.Msg("[Inspect] " + (p == Hood.BatteryPart ? "battery" : Parts.NameIn[p]) + " put on '" + v.root.name + "'");
        }

        // ------------------------------------------------------------------ drawing

        void DrawInspect(float W, float H)
        {
            insWatch.Restart();
            DrawInspectNow(W, H);
            insMsDraw += insWatch.Elapsed.TotalMilliseconds;
        }

        readonly int[] insReach = new int[Hood.Slots];     // this frame: 0 not looked up, 1 free, 2 something in the way

        void DrawInspectNow(float W, float H)
        {
            Veh v = insVeh;
            if (v == null || v.hood == null || insCam == null) return;
            float k = Ui.Sc;
            Hood h = v.hood;

            // markers of the fasteners: they show up as the cursor gets close (and all of the selected part's while it blinks)
            Vector3 mouse = Input.mousePosition;
            bool blinking = insBlinkT > 0f;
            Array.Clear(insReach, 0, insReach.Length);
            foreach (Fastener f in h.Fasteners)
            {
                if (!Present(v, f)) continue;
                Vector3 sp = insCam.WorldToScreenPoint(f.World);
                if (sp.z <= 0f) continue;
                bool hov = f == insHovF || f == insHold;
                float mx = sp.x - mouse.x, my = sp.y - mouse.y, d = (float)Math.Sqrt(mx * mx + my * my);
                float alpha = hov || (blinking && f.part == insBlinkPart) ? 1f : Mathf.Clamp01(1f - (d - 45f * k) / (110f * k));
                if (alpha < 0.04f) continue;
                if (insReach[f.part] == 0) insReach[f.part] = BlockedBy(v, f.part) == null ? 1 : 2;
                bool reach = insReach[f.part] == 1;
                bool todo = insAssemble ? f.Loose : !f.Loose;          // what this mode would do with it
                float s = (hov ? 11f : 6f) * k;
                Color c = !reach ? new Color(0.5f, 0.5f, 0.5f, 0.35f) : todo ? (f.Loose ? Ui.Amber : new Color(0.90f, 0.92f, 0.90f)) : new Color(0.45f, 0.47f, 0.46f);
                if (hov) c = Ui.Accent;
                c.a = (reach ? 0.95f : 0.35f) * alpha;
                Ui.Fill(new Rect(sp.x - s * 0.5f - k, H - sp.y - s * 0.5f - k, s + 2f * k, s + 2f * k), new Color(0f, 0f, 0f, 0.55f * alpha));
                Ui.Fill(new Rect(sp.x - s * 0.5f, H - sp.y - s * 0.5f, s, s), c);
                if (f == insHold)
                {
                    // progress of the turn under the marker
                    float pw = 34f * k, frac = Mathf.Clamp01(insHoldT / Mathf.Max(0.01f, insHoldDur));
                    Rect pb = new Rect(sp.x - pw * 0.5f, H - sp.y + 10f * k, pw, 5f * k);
                    Ui.Fill(pb, new Color(0f, 0f, 0f, 0.7f));
                    Ui.Fill(new Rect(pb.x, pb.y, pw * frac, pb.height), Ui.Accent);
                }
            }

            // empty places of missing parts (only when assembling)
            if (insAssemble)
            {
                LayoutSlots(v, H);
                for (int p = 0; p < Hood.Slots; p++)
                {
                    Rect r = slotRect[p];
                    if (r.m_Width <= 0f) continue;
                    string label = "+ " + SlotName(p);
                    float fs = Ui.FontFit(17f, k);
                    bool hov = p == insHovSlot;
                    bool sel = blinking && p == insBlinkPart;
                    Ui.Fill(r, hov ? new Color(0.20f, 0.30f, 0.26f, 0.92f) : sel ? new Color(0.16f, 0.24f, 0.18f, 0.90f) : new Color(0.06f, 0.07f, 0.08f, 0.80f));
                    Ui.Fill(new Rect(r.x, r.y, 3f * k, r.height), Have(p) > 0 ? Ui.Green : Ui.Red);
                    Ui.Text(r, label, fs, hov || sel ? Ui.White : new Color(0.85f, 0.87f, 0.86f), TextAnchor.MiddleCenter, true);
                }
            }

            // state of the parts
            int rows = Rows(v);
            float rowH = Mathf.Min(50f * k, (H - 270f * k) / rows);
            Rect box = new Rect(24f * k, 24f * k, 470f * k, 158f * k + rowH * rows);
            if (insReasonT <= 0f) { insReasonT = 0.25f; insReason = v.Reason(); }
            string mot = insReason;
            int[] looseMask = Bolts.Get(v);
            Ui.Panel(box, NameOf(v), mot == null ? L.T("Listo para arrancar", "Ready to start") : L.T("No arranca: ", "Won't start: ") + mot, mot == null ? Ui.Green : Ui.Red, 7);
            // mode tabs
            {
                float ty = box.y + 100f * k, tw = (box.width - 44f * k - 8f * k) * 0.5f, th = 30f * k;
                for (int m = 0; m < 2; m++)
                {
                    bool on = (m == 1) == insAssemble;
                    Rect tr = new Rect(box.x + 22f * k + m * (tw + 8f * k), ty, tw, th);
                    Ui.Paint(tr, on ? new Color(0f, 56f / 255f, 84f / 255f) : new Color(32f / 255f, 38f / 255f, 40f / 255f));
                    string lbl = m == 0 ? L.T("< Desarmar", "< Take apart") : L.T("Armar >", "Assemble >");
                    Ui.Text(tr, Ui.Upper(lbl), Ui.FontFit(16f, k), on ? Ui.White : new Color(0.6f, 0.62f, 0.62f), TextAnchor.MiddleCenter, false);
                }
            }
            float y = box.y + 140f * k;
            for (int i = 0; i < rows; i++)
            {
                int p = RowPart(v, i);
                Rect row = new Rect(box.x + 22f * k, y, box.width - 44f * k, rowH);
                y += rowH;
                float c = p == Hood.BatteryPart ? (v.battery ? v.batteryCondition : -1f) : v.parts[p];
                string value, tag = ""; Color cv = Ui.White, ct = Ui.Gray, cb = Ui.Sage; float bar = 0f;
                if (c >= 0f)
                {
                    value = Parts.Pct(c); bar = c;
                    if (c <= Parts.Min) { cv = cb = Ui.Red; }
                    else if (c < Parts.Worn) { cv = cb = Ui.Amber; }
                    int total = h.CountOf(p), loose = LooseBits(looseMask[p]);
                    if (total > 0)
                    {
                        tag = loose == 0 ? L.T("ajustada", "tight") : loose + "/" + total + L.T(" flojos", " loose");
                        if (loose > 0) ct = Ui.Amber;
                    }
                }
                else { value = L.T("FALTA", "MISSING"); cv = Ui.Red; tag = L.T("tenés ", "you have ") + Have(p); }
                bool hov = i == insSel || p == insHovPart || p == insHovSlot || (insHovF != null && insHovF.part == p);
                Ui.IconRow(row, k * 0.84f * Mathf.Min(1f, rowH / (50f * k)), p == Hood.BatteryPart ? 0 : p + 1, SlotName(p), value, tag, cv, ct, hov, bar, cb, p == Hood.BatteryPart ? null : PartIcon(p, insVeh != null ? insVeh.Engine : Parts.Four));
            }
            Ui.KeysAt(W * 0.5f, H - 46f * k, L.T("Izq./Der.", "Left/Right"), L.T("Modo", "Mode"), L.T("Arr./Abajo", "Up/Down"), L.T("Pieza", "Part"), L.T("Clic izq.", "Left click"), L.T("Usar", "Use"), L.T("Clic der.", "Right drag"), L.T("Girar", "Orbit"),
                L.T("Rueda", "Wheel"), "Zoom", L.T("WASD/QE", "WASD/QE"), L.T("Mover", "Move"), "F", L.T("Centrar", "Focus"), Settings.KeyHood().ToString(), L.T("Salir", "Exit"));

            // what is under the cursor
            if (!string.IsNullOrEmpty(insTip))
            {
                Vector3 m = Input.mousePosition;
                float fs = Ui.FontFit(18f, k);
                float w = Ui.TextWidth(insTip, fs, false) + 24f * k, hh = 30f * k;
                float x = Mathf.Min(m.x + 18f * k, W - w - 8f * k);
                Rect r = new Rect(x, Mathf.Min(H - m.y + 14f * k, H - hh - 8f * k), w, hh);
                Ui.Fill(r, new Color(0.05f, 0.06f, 0.07f, 0.90f));
                Ui.Fill(new Rect(r.x, r.y, 3f * k, r.height), insTipBad ? Ui.Red : Ui.Accent);
                Ui.Text(r, insTip, fs, insTipBad ? new Color(1f, 0.75f, 0.70f) : Ui.White, TextAnchor.MiddleCenter, false);
            }
            if (noticeT > 0f) Ui.Notice(W, H, notice, false);
        }
    }
}
