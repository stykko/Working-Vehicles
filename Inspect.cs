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

        class PickMesh { public int part; public Transform tf; public Vector3[] v; public int[] t; public Bounds b; public Fastener f; public bool fixedM; public Matrix4x4 meshFromGroup, groupFromMesh; }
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
                insPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(off.y, -1f, 1f)) * Mathf.Rad2Deg, 20f, 80f);
                insYaw = Mathf.Atan2(-off.x, -off.z) * Mathf.Rad2Deg;
                insDist = 1.05f;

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
                PrepareIcons();
                BuildPickCache();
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
                if (insVeh != null) { SaveVeh(insVeh); LoggerInstance.Msg("[Inspect] closed"); }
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
            Veh v = insVeh;
            if (seated || v == null || v.root == null || v.hood == null || v.hood.Group == null || !v.hood.opened || insCam == null)
            {
                EndInspect();
                return;
            }
            Transform pj = GameManager.GetPlayerTransform();
            if (pj != null && (pj.position - v.hood.PointEngine()).sqrMagnitude > 64f) { EndInspect(); return; }
            if (Input.GetKeyDown(Settings.KeyHood()) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Escape)) { EndInspect(); return; }

            Transform g = v.hood.Group;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector3 mouse = Input.mousePosition;
            Vector3 dm = mouse - insMouse;
            insMouse = mouse;

            // orbit (right button), pan (middle button or WASD / QE), zoom (wheel)
            if (Input.GetMouseButton(1))
            {
                insYaw += dm.x * 0.25f;
                insPitch = Mathf.Clamp(insPitch - dm.y * 0.25f, -5f, 88f);
            }
            Vector3 pan = Vector3.zero;
            if (Input.GetMouseButton(2)) pan += (-dm.x * insCam.transform.right - dm.y * insCam.transform.up) * (0.0012f * insDist);
            float ks = 0.6f * insDist * dt;
            Vector3 fw = insCam.transform.forward; fw -= g.up * Vector3.Dot(fw, g.up);
            if (fw.sqrMagnitude > 0.0001f) fw.Normalize();
            if (Input.GetKey(KeyCode.W)) pan += fw * ks;
            if (Input.GetKey(KeyCode.S)) pan -= fw * ks;
            if (Input.GetKey(KeyCode.D)) pan += insCam.transform.right * ks;
            if (Input.GetKey(KeyCode.A)) pan -= insCam.transform.right * ks;
            if (Input.GetKey(KeyCode.E)) pan += g.up * ks;
            if (Input.GetKey(KeyCode.Q)) pan -= g.up * ks;
            if (pan.sqrMagnitude > 0f)
            {
                Vector3 p = insPivot + g.InverseTransformVector(pan);
                insPivot = new Vector3(Mathf.Clamp(p.x, -0.9f, 0.9f), Mathf.Clamp(p.y, 0f, 1.1f), Mathf.Clamp(p.z, -0.8f, 0.8f));
            }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) insDist = Mathf.Clamp(insDist * (1f - wheel * 0.12f), 0.22f, 2.2f);

            PlaceInspectCamera();
            PickInspect();

            if (Input.GetKeyDown(KeyCode.F))
            {
                Vector3? focus = insHovF != null ? insHovF.World : insHovSlot >= 0 ? v.hood.SlotWorld(insHovSlot) : insHovPart >= 0 ? v.hood.SlotWorld(insHovPart) : (Vector3?)null;
                if (focus.HasValue) { insPivot = g.InverseTransformPoint(focus.Value); insDist = Mathf.Min(insDist, 0.5f); }
            }
            // arrows: left / right change the mode, up / down go through the list of parts
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)) SetMode(v, !insAssemble);
            if (Input.GetKeyDown(KeyCode.DownArrow)) Select(v, insSel < 0 ? 0 : (insSel + 1) % Hood.Slots);
            if (Input.GetKeyDown(KeyCode.UpArrow)) Select(v, insSel < 0 ? Hood.Slots - 1 : (insSel - 1 + Hood.Slots) % Hood.Slots);

            if (Input.GetMouseButtonDown(0)) InspectClick();
            UpdateHold(v, dt);
            UpdateBlink(dt);
            WorkNoise(v);
            if (!insAssemble) PlugsOut(v);
        }

        static int RowPart(int row) { return row == 0 ? Hood.BatteryPart : row - 1; }

        void SetMode(Veh v, bool assemble)
        {
            CancelHold();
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
            int p = RowPart(row);
            insBlinkPart = p;
            insBlinkT = 3f;
            if (!SlotInstalled(v, p))
            {
                insBlinkCol = SlotOffered(v, p) ? BlinkGreen : BlinkYellow;
                if (p != Hood.BatteryPart) foreach (int o in Parts.Over[p]) if (SlotInstalled(v, o)) insBlinkRed.Add(o);
                return;
            }
            if (!insAssemble)
            {
                List<int> b = p == Hood.BatteryPart ? new List<int>() : Parts.Blocking(p, v.parts);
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
        }

        void UpdateHold(Veh v, float dt)
        {
            Fastener f = insHold;
            if (f == null) return;
            if (!Input.GetMouseButton(0) || (Input.mousePosition - insHoldMouse).magnitude > 60f * Ui.Sc || !Present(v, f)) { CancelHold(); return; }
            insHoldT += dt;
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
            if (insHold != null) insHold.target = insHoldFrom;     // let go: it goes back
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
            var verts = new Dictionary<IntPtr, Vector3[]>();
            var tris = new Dictionary<IntPtr, int[]>();
            foreach (Hood.PickPiece pp in h.PickPieces)
            {
                if (pp.mesh == null) continue;
                try
                {
                    Vector3[] vv; int[] tt;
                    if (!verts.TryGetValue(pp.mesh.Pointer, out vv)) { vv = pp.mesh.vertices; tt = pp.mesh.triangles; verts[pp.mesh.Pointer] = vv; tris[pp.mesh.Pointer] = tt; }
                    else tt = tris[pp.mesh.Pointer];
                    if (vv == null || tt == null || tt.Length < 3) continue;
                    insMeshes.Add(new PickMesh { part = pp.part, v = vv, t = tt, b = pp.mesh.bounds, fixedM = true, groupFromMesh = pp.groupFromMesh, meshFromGroup = pp.groupFromMesh.inverse });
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
                    if (!skip) AddPick(mf, p, owner, done);
                }
            }
            // bolts that stay on the engine but belong to a part (the belt tensioners)
            foreach (Fastener f in h.Fasteners)
                foreach (Transform m in f.movers)
                    if (m != null)
                        foreach (MeshFilter mf in m.GetComponentsInChildren<MeshFilter>(true)) AddPick(mf, f.part, owner, done);
        }

        void AddPick(MeshFilter mf, int p, Dictionary<IntPtr, Fastener> owner, HashSet<IntPtr> done)
        {
            Mesh me = mf.sharedMesh;
            if (me == null || !done.Add(mf.transform.Pointer)) return;
            try
            {
                var pm = new PickMesh { part = p, tf = mf.transform, v = me.vertices, t = me.triangles, b = me.bounds };
                if (pm.v == null || pm.t == null || pm.t.Length < 3) return;
                Fastener f;
                if (owner.TryGetValue(mf.transform.Pointer, out f)) pm.f = f;
                insMeshes.Add(pm);
            }
            catch (Exception) { }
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

        Texture2D PartIcon(int p) { return p >= Parts.OldCount && p < Parts.Count ? PartItems.PanelIcon(p) : null; }

        /// <summary>Pictures of the parts that have no drawn icon (taken from their 3D model, once, outside of the drawing).</summary>
        void PrepareIcons()
        {
            for (int p = Parts.OldCount; p < Parts.Count; p++)
                try { PartItems.Icon(p); PartItems.PanelIcon(p); } catch (Exception) { }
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
                for (int p = 0; p < Hood.Slots; p++)
                {
                    Rect lr;
                    if (SlotLabel(v, p, H, out lr) && lr.Contains(mg)) { insHovSlot = p; break; }
                }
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
                float best = float.MaxValue;
                Vector3 bestG = og;
                PickMesh hit = null;
                foreach (PickMesh pm in insMeshes)
                {
                    if (pm.part >= 0 && pm.part < Hood.Slots && !on[pm.part]) continue;
                    Matrix4x4 toMesh, fromMesh;
                    if (pm.fixedM) { toMesh = pm.meshFromGroup; fromMesh = pm.groupFromMesh; }
                    else
                    {
                        if (pm.tf == null) continue;
                        if (pm.f != null) { if (!Present(v, pm.f)) continue; }
                        else if (!pm.tf.gameObject.activeInHierarchy) continue;
                        fromMesh = w2g * pm.tf.localToWorldMatrix;
                        toMesh = fromMesh.inverse;
                    }
                    Vector3 o = toMesh.MultiplyPoint3x4(og);
                    Vector3 d = toMesh.MultiplyVector(dg);
                    float tb;
                    if (!pm.b.IntersectRay(new Ray(o, d), out tb)) continue;
                    float dl = d.magnitude;
                    if (dl < 1e-6f) continue;
                    float t = RayMesh(o, d / dl, pm.v, pm.t);
                    if (t < 0f) continue;
                    Vector3 hg = fromMesh.MultiplyPoint3x4(o + d / dl * t);
                    float dist = (hg - og).magnitude;
                    if (dist < best) { best = dist; bestG = hg; hit = pm; }
                }
                if (hit != null)
                {
                    insHovPart = hit.part;
                    insHovF = hit.f;
                    if (insHovF == null)
                    {
                        // close to a fastener of that part: that is what you meant
                        Vector3 hp = gT.TransformPoint(bestG);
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

        // Möller–Trumbore, nearest hit distance along a unit direction (-1 = none)
        static float RayMesh(Vector3 o, Vector3 d, Vector3[] v, int[] t)
        {
            float best = -1f;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 e1 = b - a, e2 = c - a;
                Vector3 p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (det > -1e-9f && det < 1e-9f) continue;
                float inv = 1f / det;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float w = Vector3.Dot(d, q) * inv;
                if (w < 0f || u + w > 1f) continue;
                float dist = Vector3.Dot(e2, q) * inv;
                if (dist > 0f && (best < 0f || dist < best)) best = dist;
            }
            return best;
        }

        /// <summary>Where the "+ part" label of an empty place is drawn (GUI coordinates).</summary>
        bool SlotLabel(Veh v, int p, float H, out Rect r)
        {
            r = new Rect();
            if (!SlotOffered(v, p)) return false;
            Vector3 sp = insCam.WorldToScreenPoint(v.hood.SlotWorld(p));
            if (sp.z <= 0f) return false;
            float k = Ui.Sc;
            string label = "+ " + SlotName(p);
            float fs = Ui.FontFit(17f, k);
            float w = Ui.TextWidth(label, fs, true) + 22f * k, hh = 28f * k;
            r = new Rect(sp.x - w * 0.5f, H - sp.y - hh * 0.5f, w, hh);
            return true;
        }

        /// <summary>A missing part whose base is in place: its empty spot can be clicked to put it back.</summary>
        bool SlotOffered(Veh v, int p)
        {
            if (SlotInstalled(v, p)) return false;
            if (p == Hood.BatteryPart) return true;
            if (Parts.MissingBase(p, v.parts) >= 0) return false;
            foreach (int o in Parts.Over[p]) if (SlotInstalled(v, o)) return false;
            return true;
        }

        string BlockedBy(Veh v, int p)
        {
            if (p == Hood.BatteryPart || v.parts == null) return null;
            List<int> b = Parts.Blocking(p, v.parts);
            return b.Count > 0 ? Parts.NameOf(b[0]) : null;
        }

        static string SlotName(int p) { return p == Hood.BatteryPart ? L.T("Batería", "Battery") : Parts.NameOf(p); }

        int Have(int p)
        {
            if (p == Hood.BatteryPart) return BatteriesInInventory();
            return PartItems.Active ? PartItems.HowMany(p) : Storage.HowMany(p);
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
            int m = Bolts.Get(v)[p], n = 0;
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
            // a spark plug, once unscrewed, comes out of its hole (it is not left sitting there to be screwed in again by mistake)
            if (f.kind == "plug") f.popped = !wasLoose;
            v.hood.SetLoose(mask, false);
            if (v.isRunning) v.isRunning = false;
            if (f.kind == "clip") { if (wasLoose) WorkSounds.Boot(false); else WorkSounds.Pop(); }   // pulled off: the old pop; pushed back on: the new click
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

        float insTick;

        /// <summary>The ratchet while a bolt is turning.</summary>
        void WorkNoise(Veh v)
        {
            bool turning = false;
            foreach (Fastener f in v.hood.Fasteners) if (f.tool && f.Moving) { turning = true; break; }
            if (!turning) { insTick = 0f; return; }
            insTick -= Time.unscaledDeltaTime;
            if (insTick <= 0f) { WorkSounds.Ratchet(); insTick = 0.16f; }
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
                    if (!PartItems.Give(p, v.parts[p])) { Notice(L.T("No pude pasarla al inventario", "Could not move it to the inventory")); return; }
                }
                else Storage.pack.Add(new InPack { type = p, condition = v.parts[p] });
                Notice(Parts.NameOf(p) + L.T(" retirada (está en tu inventario)", " removed (it's in your inventory)"));
                v.parts[p] = -1f;
                mask[p] = 0;
                ChangeOfParts(v);
            }
            WorkSounds.Remove();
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
                int b = Parts.MissingBase(p, v.parts);
                if (b >= 0) { Notice(L.T("Primero instalá: ", "Install first: ") + Parts.NameOf(b)); return; }
                foreach (int o in Parts.Over[p])
                    if (SlotInstalled(v, o)) { Notice(L.T("Primero sacá: ", "Remove first: ") + Parts.NameOf(o)); return; }
                float c = PartItems.Active ? PartItems.Take(p) : Storage.TakeBest(p);
                if (c < 0f) { Notice(L.T("No tenés ", "You don't have ") + Parts.NameOf(p) + L.T(" en el inventario", " in your inventory")); return; }
                v.parts[p] = c;
                Notice(Parts.NameOf(p) + (tight ? L.T(" instalada", " installed") : L.T(" puesta: ahora ajustá sus tornillos", " in place: now tighten its bolts")));
                ChangeOfParts(v);
            }
            WorkSounds.Install();
            mask[p] = tight ? 0 : v.hood.AllBits(p);  // a part that was just put in place is not tightened yet (easy mode: it is)
            v.hood.SetLoose(mask, true);
            BuildPickCache();
            LoggerInstance.Msg("[Inspect] " + (p == Hood.BatteryPart ? "battery" : Parts.NameIn[p]) + " put on '" + v.root.name + "'");
        }

        // ------------------------------------------------------------------ drawing

        void DrawInspect(float W, float H)
        {
            Veh v = insVeh;
            if (v == null || v.hood == null || insCam == null) return;
            float k = Ui.Sc;
            Hood h = v.hood;

            // markers of the fasteners: they show up as the cursor gets close (and all of the selected part's while it blinks)
            Vector3 mouse = Input.mousePosition;
            bool blinking = insBlinkT > 0f;
            foreach (Fastener f in h.Fasteners)
            {
                if (!Present(v, f)) continue;
                Vector3 sp = insCam.WorldToScreenPoint(f.World);
                if (sp.z <= 0f) continue;
                bool hov = f == insHovF || f == insHold;
                float d = Vector2.Distance(new Vector2(sp.x, sp.y), new Vector2(mouse.x, mouse.y));
                float alpha = hov || (blinking && f.part == insBlinkPart) ? 1f : Mathf.Clamp01(1f - (d - 45f * k) / (110f * k));
                if (alpha < 0.04f) continue;
                bool reach = BlockedBy(v, f.part) == null;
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
                for (int p = 0; p < Hood.Slots; p++)
                {
                    Rect r;
                    if (!SlotLabel(v, p, H, out r)) continue;
                    string label = "+ " + SlotName(p);
                    float fs = Ui.FontFit(17f, k);
                    bool hov = p == insHovSlot;
                    bool sel = blinking && p == insBlinkPart;
                    Ui.Fill(r, hov ? new Color(0.20f, 0.30f, 0.26f, 0.92f) : sel ? new Color(0.16f, 0.24f, 0.18f, 0.90f) : new Color(0.06f, 0.07f, 0.08f, 0.80f));
                    Ui.Fill(new Rect(r.x, r.y, 3f * k, r.height), Have(p) > 0 ? Ui.Green : Ui.Red);
                    Ui.Text(r, label, fs, hov || sel ? Ui.White : new Color(0.85f, 0.87f, 0.86f), TextAnchor.MiddleCenter, true);
                }

            // state of the parts
            float rowH = Mathf.Min(50f * k, (H - 270f * k) / Hood.Slots);
            Rect box = new Rect(24f * k, 24f * k, 470f * k, 158f * k + rowH * Hood.Slots);
            string mot = v.Reason();
            Ui.Panel(box, L.T("Inspeccionar motor", "Inspect engine"), mot == null ? L.T("Listo para arrancar", "Ready to start") : L.T("No arranca: ", "Won't start: ") + mot, mot == null ? Ui.Green : Ui.Red, 7);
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
            for (int i = 0; i < Hood.Slots; i++)
            {
                int p = i == 0 ? Hood.BatteryPart : i - 1;
                Rect row = new Rect(box.x + 22f * k, y, box.width - 44f * k, rowH);
                y += rowH;
                float c = p == Hood.BatteryPart ? (v.battery ? v.batteryCondition : -1f) : v.parts[p];
                string value, tag = ""; Color cv = Ui.White, ct = Ui.Gray, cb = Ui.Sage; float bar = 0f;
                if (c >= 0f)
                {
                    value = Parts.Pct(c); bar = c;
                    if (c <= Parts.Min) { cv = cb = Ui.Red; }
                    else if (c < Parts.Worn) { cv = cb = Ui.Amber; }
                    int total = h.CountOf(p), loose = LooseCount(v, p);
                    if (total > 0)
                    {
                        tag = loose == 0 ? L.T("ajustada", "tight") : loose + "/" + total + L.T(" flojos", " loose");
                        if (loose > 0) ct = Ui.Amber;
                    }
                }
                else { value = L.T("FALTA", "MISSING"); cv = Ui.Red; tag = L.T("tenés ", "you have ") + Have(p); }
                bool hov = i == insSel || p == insHovPart || p == insHovSlot || (insHovF != null && insHovF.part == p);
                Ui.IconRow(row, k * 0.84f * Mathf.Min(1f, rowH / (50f * k)), i, SlotName(p), value, tag, cv, ct, hov, bar, cb, p == Hood.BatteryPart ? null : PartIcon(p));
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
