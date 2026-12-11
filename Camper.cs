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
        }

        class CamperRoom
        {
            public GameObject go;
            public CamperData data;
            public Light day, night;
            public Material winMat;
            public readonly List<BoxSpec> spots = new List<BoxSpec>();
            public Vector3 spawn;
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
        static bool CamperAllowed(Veh v) { return v != null && v.isTruck && !v.isCar; }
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
                    if (room != null && room.go != null && !InRoom(pl.position, 0.4f)) Snap(room.spawn, 0f);
                }
                // just came out: same, next to the truck
                if (camperHoldExitT > 0f)
                {
                    camperHoldExitT -= dt;
                    if ((pl.position - arriveExit).sqrMagnitude > 16f) Snap(arriveExit, arriveYaw);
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
            if (seated || camperTransit != 0 || hoodMenu || garageMenu || confirmStore || job != null) return;
            if (!string.IsNullOrEmpty(hint)) return;
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return;
            Vector3 o = cam.transform.position, f = cam.transform.forward;
            CamperView best = null; float bestCos = 0.8f;
            foreach (CamperView cv in camperViews.Values)
            {
                if (cv.go == null || cv.v == null || cv.v.root == null) continue;
                Vector3 d = cv.frame.TransformPoint(cv.doorLocal) - o;
                float dist = d.magnitude;
                if (dist > 2.6f || dist < 0.05f) continue;
                float c = Vector3.Dot(f, d / dist);
                if (c > bestCos) { bestCos = c; best = cv; }
            }
            if (best == null) return;
            hint = "[" + Settings.KeyHood() + "] " + L.T("Entrar a la casa rodante", "Enter the motorhome");
            if (Input.GetKeyDown(Settings.KeyHood())) StartEnter(best);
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
                if (want && !has) { cv = AttachCamper(v); has = cv != null; }
                else if (!want && has) { UnityEngine.Object.Destroy(cv.go); camperViews.Remove(id); has = false; }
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

        CamperView AttachCamper(Veh v)
        {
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
            return L.T("Instalar casa rodante (tenés ", "Install motorhome (you have ") + CamperKit.Kit.CountInInventory() + ")";
        }

        void CamperAction(Veh v)
        {
            if (!CamperAllowed(v)) { Notice(L.T("La casa rodante solo va en camionetas", "The motorhome only fits trucks")); return; }
            string slot = Persistence.Slot(), key = CamperKey(v);
            CamperData d = CamperStore.Find(slot, key);
            if (d == null)
            {
                if (CamperKit.Kit.CountInInventory() <= 0) { Notice(L.T("Necesitás una ", "You need a ") + CamperKit.Kit.Name + L.T(" (se fabrica en el banco de trabajo)", " (made at the workbench)")); return; }
                if (!CamperKit.Kit.TakeOne()) { Notice(L.T("No pude sacar la carrocería del inventario", "Could not take the kit out of the inventory")); return; }
                CamperStore.Add(new CamperData { slot = slot, key = key });
                AttachCamper(v);
                hoodMenu = false;
                Notice(L.T("Casa rodante instalada: la puerta está atrás (", "Motorhome installed: the door is at the back (") + Settings.KeyHood() + ")");
                LoggerInstance.Msg("[Camper] installed on '" + v.root.name + "' (" + key + ")");
                return;
            }
            int items = d.items + CamperStore.Count(d.legacy);
            if (items > 0) { Notice(L.T("Sacá las cosas de adentro de la casa rodante antes de desmontarla (", "Take your things out of the motorhome before removing it (") + items + L.T(" objetos)", " items)")); return; }
            if (!CamperKit.Kit.GiveToPlayer()) { Notice(L.T("No pude devolver la carrocería al inventario", "Could not return the kit to the inventory")); return; }
            CamperStore.Remove(d);
            CamperView cv;
            if (camperViews.TryGetValue(v.root.GetInstanceID(), out cv))
            {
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

        void StartEnter(CamperView cv)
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
            CamperStore.SetInside(new CamperInside { slot = slot, key = key, uid = d.uid, outScene = outScene, outSave = outSave, exit = ex, yaw = yaw });
            DoorSound(cv.v, true);
            LoggerInstance.Msg("[Camper] going into the motorhome " + d.uid + " of '" + cv.v.root.name + "' from '" + outScene + "' (save '" + outSave + "')");
            BeginTransit(true, CamperBaseScene, CamperBaseScene + CamperSaveTag + d.uid, outScene, ex, outSave);
        }

        void StartExit()
        {
            if (camperTransit != 0) return;
            string slot = Persistence.Slot();
            SceneTransitionData td = GameManager.m_SceneTransitionData;
            string cur = room != null && room.data != null && !string.IsNullOrEmpty(room.data.uid) ? CamperBaseScene + CamperSaveTag + room.data.uid : SceneSaveName(td, Scene());
            if (room != null && room.data != null) room.data.items = CountRoomItems();
            CamperInside m = CamperStore.Inside(slot);
            if (m != null && !m.legacy && !string.IsNullOrEmpty(m.outScene))
            {
                arriveExit = m.exit; arriveYaw = m.yaw;
                BeginTransit(false, m.outScene, string.IsNullOrEmpty(m.outSave) ? m.outScene : m.outSave, m.outScene, m.exit, cur);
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
            // like the game when you go through a door: save, fade out, load
            try { SaveGameSystem.SaveGame("autosave", transitFromSave); }
            catch (Exception e) { LoggerInstance.Warning("[Camper] could not save before the trip: " + e.Message); }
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
                GameManager.LoadScene(transitScene, SaveGameSystem.GetCurrentSaveName());
            }
            catch (Exception e)
            {
                camperArrive = 0;
                LoggerInstance.Warning("[Camper] the scene could not be loaded: " + e);
                try { CameraFade.FadeIn(0.5f, 0f, null); } catch (Exception) { }
                Notice(L.T("No se pudo cambiar de escena (mirá el log)", "Could not change the scene (check the log)"));
            }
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
                        // no data for it (deleted file...): a room anyway, so the player can get out
                        LoggerInstance.Warning("[Camper] interior of an unknown motorhome (" + uid + "): built without data.");
                        d = new CamperData { slot = slot, key = "lost:" + uid, uid = uid };
                    }
                    BuildRoom(d);
                    inCamper = true;
                    camperHoldRoomT = 6f;
                    if (camperArrive == 1) Snap(room.spawn, 0f);
                    camperArrive = 0;
                    LoggerInstance.Msg("[Camper] inside the motorhome " + uid + " (scene '" + sceneName + "', save '" + cur + "')");
                    return;
                }
                if (camperArrive == 2 && sceneName == transitScene)
                {
                    camperArrive = 0;
                    Snap(arriveExit, arriveYaw);
                    camperHoldExitT = 3f;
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
            Vector3 door = cv.frame.TransformPoint(cv.doorLocal);
            Vector3 back = -cv.frame.forward; back.y = 0f; back = back.sqrMagnitude < 0.01f ? Vector3.back : back.normalized;
            Vector3 p = door + back * 1.0f;
            pos = new Vector3(p.x, door.y - 1.2f, p.z);
            RaycastHit[] hs = Physics.RaycastAll(new Vector3(p.x, door.y + 1.5f, p.z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (RaycastHit h in hs)
            {
                if (h.collider == null || h.collider.transform.IsChildOf(cv.v.root)) continue;
                string n = h.collider.transform.root.name;
                if (n.Contains("Player") || n.Contains("PLAYER")) continue;
                if (h.distance < best) { best = h.distance; pos = h.point + Vector3.up * 0.05f; }
            }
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
            r.alcove = bunkCache ?? SavedBunk() ?? CamperGeo.Alcove.For(2.05f, 0.95f, 1.45f);
            MeshData md = CamperGeo.Interior(r.spots, r.alcove);
            var go = new GameObject("WV_CamperRoom");
            go.SetActive(false);
            go.transform.position = d.room;
            go.transform.rotation = Quaternion.identity;
            r.go = go;
            Transform tr = go.transform;

            Part(tr, "WV_CamperInterior", PartMesh(md, CamperGeo.SubMain, "WV_CamperInteriorMesh"), CamperArt.IntMat(), true);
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
            }
            // daylight from the windows, and a faint glow at night so the room is not pitch black
            r.day = AddLight(tr, "WV_CamperDaylight", new Vector3(0f, r.alcove.H - 0.25f, 0.3f), new Color(0.80f, 0.86f, 1f), 8f, 0.9f);
            r.night = AddLight(tr, "WV_CamperNightGlow", new Vector3(0f, r.alcove.H - 0.3f, -0.6f), new Color(0.55f, 0.62f, 0.85f), 6f, 0.12f);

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
            if (r.day != null) r.day.intensity = 0.9f * r.dayNow;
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
            if (lp.y < -2f && Mathf.Abs(lp.x) < 8f && Mathf.Abs(lp.z) < 10f) { Snap(r.spawn, 0f); return; }

            camperSlowT -= dt;
            if (camperSlowT <= 0f) { camperSlowT = 0.5f; UpdateRoomLight(false); }

            if (camperTransit != 0) return;
            try { if (InterfaceManager.IsOverlayActiveCached()) return; } catch (Exception) { }

            // the door
            Vector3 o = r.go.transform.InverseTransformPoint(cam.transform.position);
            Vector3 dir = r.go.transform.InverseTransformDirection(cam.transform.forward);
            foreach (BoxSpec b in r.spots)
            {
                if (b.tag != "door") continue;
                float t;
                if (!RayBox(o, dir, b.c - b.s * 0.5f, b.c + b.s * 0.5f, out t) || t > 2.4f) continue;
                hint = "[" + Settings.KeyHood() + "] " + L.T("Salir de la casa rodante", "Leave the motorhome");
                if (Input.GetKeyDown(Settings.KeyHood())) StartExit();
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
