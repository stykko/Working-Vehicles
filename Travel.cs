using System;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Driving to another region. Near a transition of the map that leads to another outdoor region, a hint appears
    /// ("[Enter] Travel to ..."). The player gets out, the vehicle goes into the garage (with everything it carries, motorhome included),
    /// the game loads the region through that same transition, and the vehicle is built again a few meters in front of the player.
    /// </summary>
    public partial class Mod
    {
        string travelHint = "";
        float travelScanT;
        LoadScene travelTarget;
        string travelDest;
        int travelState;                 // 0 = nothing, 1 = getting out of the vehicle, 2 = the region is loading
        float travelT;
        Veh travelVeh;
        VehicleDoor travelDoor;
        string pendingId, pendingSlot;
        float pendingT;
        int sceneLoads, pendingLoads;

        static string RegionName(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return "?";
            string n = scene.Replace("_SANDBOX", "").Replace("_DLC01", "");
            if (n.EndsWith("Region")) n = n.Substring(0, n.Length - "Region".Length);
            return n;
        }

        /// <summary>While driving: looks for a transition to another outdoor region close to the vehicle.</summary>
        void TravelDriving(float dt)
        {
            travelHint = "";
            if (travelState != 0 || root == null || current == null || !Cfg.TravelEnabled.Value) return;
            travelScanT -= dt;
            if (travelScanT <= 0f)
            {
                travelScanT = 0.5f;
                ScanTransitions(root.position);
            }
            if (travelTarget == null || menuOpen || Radio.menu) return;
            KeyCode key = Cfg.Key(Cfg.TravelKey, KeyCode.Return);
            travelHint = "[" + key + "] " + L.T("Viajar con el vehículo a ", "Drive to ") + RegionName(travelDest);
            if (Input.GetKeyDown(key)) StartTravel();
        }

        void ScanTransitions(Vector3 at)
        {
            travelTarget = null; travelDest = null;
            float best = Mathf.Max(5f, Cfg.TravelRadius.Value);
            string here = Scene();
            try
            {
                var list = LoadScene.m_LoadScenesList;
                if (list != null)
                    for (int i = 0; i < list.Count; i++) Consider(list[i], null, at, here, ref best);
            }
            catch (Exception) { }
            try
            {
                foreach (LoadingZone z in UnityEngine.Object.FindObjectsOfType<LoadingZone>())
                    if (z != null) Consider(z.m_PartnerLoadScene, z.m_Collider, at, here, ref best);
            }
            catch (Exception) { }
        }

        void Consider(LoadScene ls, Collider zone, Vector3 at, string here, ref float best)
        {
            if (ls == null || ls.gameObject == null || !ls.gameObject.activeInHierarchy) return;
            string dest = null;
            try { dest = ls.m_SceneToLoad; } catch (Exception) { }
            if (string.IsNullOrEmpty(dest) || dest == here) return;
            bool outdoor = false;
            try { outdoor = GameManager.IsOutDoorsScene(dest); } catch (Exception) { }
            if (!outdoor) return;
            Collider c = zone != null ? zone : ls.GetComponent<Collider>();
            Vector3 p = c != null ? c.bounds.ClosestPoint(at) : ls.transform.position;
            float d = (p - at).magnitude;
            if (d < best) { best = d; travelTarget = ls; travelDest = dest; }
        }

        void StartTravel()
        {
            if (travelTarget == null || current == null || root == null) return;
            travelVeh = current;
            travelDoor = inVeh != null ? inVeh.m_VehicleDoorUsed : null;
            travelState = 1;
            travelT = 0f;
            LoggerInstance.Msg("[Travel] '" + root.name + "' to '" + travelDest + "' (transition '" + travelTarget.name + "')");
            PlayerInVehicle pv = GameManager.GetPlayerInVehicle();
            Stop("travel to another region");
            try { if (pv != null && travelDoor != null) pv.ExitVehicle(travelDoor); }
            catch (Exception e) { LoggerInstance.Warning("[Travel] could not get out of the vehicle: " + e.Message); }
            Notice(L.T("Viajando a ", "Travelling to ") + RegionName(travelDest) + "...");
        }

        /// <summary>Every frame (unpaused): the steps of the trip.</summary>
        void TravelTick(float dt)
        {
            if (travelState == 1)
            {
                travelT += dt;
                PlayerInVehicle pv = GameManager.GetPlayerInVehicle();
                bool busy = pv != null && (pv.IsInside() || pv.IsEntering() || pv.IsTransitioning);
                if (busy && travelT < 6f) return;
                travelState = 0;
                if (travelVeh == null || travelVeh.root == null || travelTarget == null) { LoggerInstance.Warning("[Travel] the vehicle or the transition is gone: trip cancelled."); return; }
                GarageEntry e = StoreVehicle(travelVeh, true);
                if (e == null) { Notice(L.T("No se pudo preparar el viaje (mirá el log)", "Could not prepare the trip (check the log)")); return; }
                pendingId = e.id;
                pendingSlot = Persistence.Slot();
                pendingT = 0f;
                pendingLoads = sceneLoads;
                try
                {
                    travelState = 2;
                    travelTarget.Activate();
                    LoggerInstance.Msg("[Travel] vehicle " + e.id + " packed, loading '" + travelDest + "'");
                }
                catch (Exception ex)
                {
                    travelState = 0;
                    LoggerInstance.Warning("[Travel] the game did not start the transition: " + ex.Message);
                    Notice(L.T("No se pudo viajar: el vehículo quedó en el garaje (", "Could not travel: the vehicle is in the garage (") + Settings.KeyGarage() + ")");
                    pendingId = null;
                }
                return;
            }
            if (pendingId == null) return;
            if (pendingSlot != Persistence.Slot()) { pendingId = null; travelState = 0; return; }
            pendingT += dt;
            if (pendingT > 120f)
            {
                pendingId = null; travelState = 0;
                Notice(L.T("Tu vehículo quedó en el garaje (", "Your vehicle is in the garage (") + Settings.KeyGarage() + ")");
                return;
            }
            // wait for the new region and the player to be ready
            if (sceneLoads == pendingLoads) return;                        // still the old region
            if (Time.realtimeSinceStartup - lastLoad < 2.5f) return;
            string sc = Scene();
            bool outdoor = false;
            try { outdoor = GameManager.IsOutDoorsScene(sc); } catch (Exception) { }
            Transform pl = GameManager.GetPlayerTransform();
            Camera cam = GameManager.GetMainCamera();
            if (!outdoor || pl == null || cam == null) return;
            travelState = 0;

            GarageEntry ge = Garage.Find(pendingSlot, pendingId);
            pendingId = null;
            if (ge == null || !ge.stored) return;
            Vector3 f = cam.transform.forward; f.y = 0f; f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            Vector3 pos, dir;
            FreeSpot(pl.position, f, out pos, out dir);
            Transform r = Build(ge, pos, dir);
            if (r != null)
            {
                Notice(L.T("Llegaste a ", "You arrived at ") + RegionName(sc) + L.T(" con tu vehículo", " with your vehicle"));
                LoggerInstance.Msg("[Travel] vehicle " + ge.id + " placed in '" + sc + "' at " + pos);
            }
            else Notice(L.T("El vehículo quedó en el garaje (", "The vehicle is in the garage (") + Settings.KeyGarage() + ")");
        }

        /// <summary>A flat, free place in front of the player for the vehicle.</summary>
        static void FreeSpot(Vector3 from, Vector3 fwd, out Vector3 pos, out Vector3 dir)
        {
            dir = fwd;
            pos = from + fwd * 8f;
            bool first = true;
            foreach (float dist in new[] { 8f, 11f, 6f, 14f })
                foreach (float ang in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f })
                {
                    Vector3 d = Quaternion.AngleAxis(ang, Vector3.up) * fwd;
                    Vector3 p = from + d * dist;
                    RaycastHit hit;
                    if (!Physics.Raycast(new Vector3(p.x, from.y + 25f, p.z), Vector3.down, out hit, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (first) { first = false; pos = hit.point + Vector3.up * 0.05f; dir = d; }
                    if (hit.normal.y < 0.88f) continue;
                    bool free = true;
                    foreach (Collider c in Physics.OverlapBox(hit.point + Vector3.up * 1.5f, new Vector3(1.2f, 0.9f, 3.0f), Quaternion.LookRotation(d), ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (c == null || c.GetIl2CppType().Name == "TerrainCollider") continue;
                        string n = c.transform.root.name;
                        if (n.Contains("Player") || n.Contains("PLAYER")) continue;
                        free = false; break;
                    }
                    if (!free) continue;
                    pos = hit.point + Vector3.up * 0.05f;
                    dir = d;
                    return;
                }
        }
    }
}
