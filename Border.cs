using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// 1.8.16. Region transitions are a wall for vehicles: driving into one, the game teleported the player to the next region and the
    /// vehicle stayed behind out of reach. The transitions are found once per scene (and again every couple of minutes while driving);
    /// checking them each frame is only a few box distance tests.
    /// Also: Shift + garage key brings back the closest vehicle the player has moved.
    /// </summary>
    public partial class Mod
    {
        readonly List<Bounds> borders = new List<Bounds>();
        string borderScene;
        float borderScanAt = -999f, borderNoticeT = -999f;

        /// <summary>When sitting down: the transitions of this scene (searched only if the scene changed or it has been a while).</summary>
        void BorderPrepare()
        {
            string sc = Scene();
            if (sc == borderScene && Time.realtimeSinceStartup - borderScanAt < 120f) return;
            borders.Clear();
            borderScene = sc;
            borderScanAt = Time.realtimeSinceStartup;
            try
            {
                foreach (LoadingZone z in UnityEngine.Object.FindObjectsOfType<LoadingZone>())
                {
                    if (z == null || !z.gameObject.activeInHierarchy) continue;
                    string dest = null;
                    try { if (z.m_PartnerLoadScene != null) dest = z.m_PartnerLoadScene.m_SceneToLoad; } catch (Exception) { }
                    if (dest != null && dest == sc) continue;
                    Collider c = null;
                    try { c = z.m_Collider; } catch (Exception) { }
                    if (c == null) c = z.GetComponent<Collider>();
                    if (c != null) borders.Add(c.bounds);
                }
            }
            catch (Exception e) { LoggerInstance.Warning("[Border] loading zones: " + e.Message); }
            try
            {
                var list = LoadScene.m_LoadScenesList;
                if (list != null)
                    for (int i = 0; i < list.Count; i++)
                    {
                        LoadScene ls = list[i];
                        if (ls == null || !ls.gameObject.activeInHierarchy) continue;
                        string dest = ls.m_SceneToLoad;
                        if (string.IsNullOrEmpty(dest) || dest == sc) continue;
                        bool outdoor = false;
                        try { outdoor = GameManager.IsOutDoorsScene(dest); } catch (Exception) { }
                        if (!outdoor) continue;                                     // doors of buildings are not walked through
                        Collider c = ls.GetComponent<Collider>();
                        if (c != null && c.isTrigger) borders.Add(c.bounds);
                    }
            }
            catch (Exception e) { LoggerInstance.Warning("[Border] transitions: " + e.Message); }
            ThinIceFind();
            LoggerInstance.Msg("[Border] '" + sc + "': " + borders.Count + " region transition(s) and " + thinIce.Count + " patch(es) of thin ice closed to vehicles");
        }

        // ------------------------------------------------------------------ thin ice

        /// <summary>A patch of ice that breaks under the player (the game's own trigger), inside a ball that lets the far ones be skipped with plain sums.</summary>
        struct ThinIce { public IceCrackingTrigger owner; public Collider c; public float x, y, z, r, low, high; }
        readonly List<ThinIce> thinIce = new List<ThinIce>();
        float iceNoticeT = -999f;

        /// <summary>The driver does not fall through the ice: see Patches.PreFallInWater.</summary>
        internal bool InVehicle { get { return driving; } }

        void ThinIceFind()
        {
            thinIce.Clear();
            try
            {
                IceCrackingManager m = GameManager.GetIceCrackingManager();
                var list = m != null ? m.m_IceFallTriggers : null;
                for (int i = 0; list != null && i < list.Count; i++)
                {
                    IceCrackingTrigger t = list[i];
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    foreach (Collider c in t.GetComponentsInChildren<Collider>())
                    {
                        if (c == null || !c.enabled || !c.isTrigger) continue;
                        Bounds b = c.bounds;
                        Vector3 o = b.center, e = b.extents;
                        thinIce.Add(new ThinIce { owner = t, c = c, x = o.x, y = o.y, z = o.z, r = (float)Math.Sqrt(e.x * e.x + e.y * e.y + e.z * e.z), low = o.y - e.y, high = o.y + e.y });
                    }
                }
            }
            catch (Exception e) { LoggerInstance.Warning("[Border] thin ice: " + e.Message); }
        }

        /// <summary>Getting out on thin ice: the player has all the seconds the game gives to walk off it.</summary>
        void ThinIceRest()
        {
            try
            {
                for (int i = 0; i < thinIce.Count; i++)
                {
                    IceCrackingTrigger t = thinIce[i].owner;
                    if (t != null && t.m_PlayerInTrigger) t.m_IceCrackingTimer = t.m_SecondsBeforeIceCracks;
                }
            }
            catch (Exception e) { LoggerInstance.Warning("[Border] thin ice: " + e.Message); }
        }

        /// <summary>
        /// Distance from a point to the closest thin ice, at most `most`. A little above or below it counts as being at its height (the slope
        /// of a shore), but not a bridge.
        /// </summary>
        float IceDistance(float x, float y, float z, float most)
        {
            float best = most;
            for (int i = 0; i < thinIce.Count; i++)
            {
                ThinIce t = thinIce[i];
                float dx = x - t.x, dy = y - t.y, dz = z - t.z, reach = best + t.r + 2.5f;
                if (dx * dx + dy * dy + dz * dz > reach * reach || t.c == null || !t.c.enabled) continue;
                float h = y;
                if (h < t.low && t.low - h < 2.5f) h = t.low + 0.05f; else if (h > t.high && h - t.high < 2.5f) h = t.high - 0.05f;
                Vector3 q = t.c.ClosestPoint(new Vector3(x, h, z));
                float ex = q.x - x, ey = q.y - h, ez = q.z - z, d = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez);
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>
        /// Thin ice is closed to vehicles like a region transition: the game dropped the driver in the water, again and again, while the vehicle
        /// went on. The fastest it may go in that direction so that it still stops before the ice that breaks (0 at its edge).
        /// </summary>
        float IceSpeed(Vector3 pos, Vector3 dir, float v)
        {
            if (thinIce.Count == 0) return v;
            const float Brake = 9f, Near = 0.6f, Gap = 0.5f;
            float half = Cfg.F(Cfg.Length, Cfg.CarLength) * 0.5f, far = Gap + 1f + v * v / (2f * Brake), x = pos.x, y = pos.y + 0.5f, z = pos.z, dx = dir.x, dz = dir.z;
            if (IceDistance(x, y, z, half + far + 1f) >= half + far + 1f) return v;      // none near
            if (IceDistance(x, y, z, 0.1f) < 0.05f) return v;                              // it was already standing on thin ice: it can leave
            for (float t = 0f; t < far; )
            {
                float d = IceDistance(x + dx * (half + t), y, z + dz * (half + t), far + 1f);
                if (d < Near)
                {
                    if (Time.realtimeSinceStartup - iceNoticeT > 4f)
                    {
                        iceNoticeT = Time.realtimeSinceStartup;
                        Notice(L.T("Hielo fino: no aguanta el peso de un vehículo", "Thin ice: it won't hold the weight of a vehicle"));
                    }
                    return t <= Gap ? 0f : Math.Min(v, (float)Math.Sqrt(2f * Brake * (t - Gap)));
                }
                t += Math.Max(d - Near * 0.5f, 0.5f);
            }
            return v;
        }

        /// <summary>True if this step would take the front of the vehicle into (or right next to) a region transition.</summary>
        bool BorderAhead(Vector3 pos, Vector3 dir, Vector3 step)
        {
            if (borders.Count == 0) return false;
            if (Time.realtimeSinceStartup - borderScanAt > 120f) BorderPrepare();
            float halfLen = Cfg.F(Cfg.Length, Cfg.CarLength) * 0.5f, halfW = Cfg.F(Cfg.Width, Cfg.CarWidth) * 0.5f;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized * halfW;
            Vector3 nose = pos + dir * halfLen;
            const float Margin = 3f;              // the player sits at least ~1.5 m behind the nose
            for (int i = 0; i < borders.Count; i++)
            {
                Bounds b = borders[i];
                b.Expand(new Vector3(0f, 6f, 0f));   // the vehicle's height does not matter, only where it is on the map
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 p = nose + side * k;
                    float now = b.SqrDistance(p), next = b.SqrDistance(p + step);
                    if (next < Margin * Margin && next <= now)
                    {
                        if (Time.realtimeSinceStartup - borderNoticeT > 4f)
                        {
                            borderNoticeT = Time.realtimeSinceStartup;
                            Notice(L.T("No se puede cambiar de región en el vehículo: guardalo en el garaje (menú del motor) y cruzá a pie",
                                       "You can't change region in a vehicle: store it in the garage (engine menu) and cross on foot"));
                            LoggerInstance.Msg("[Border] vehicle stopped at a region transition near " + b.center.ToString("F0"));
                        }
                        return true;
                    }
                }
            }
            return false;
        }

        bool physicsOn;

        static bool Ctrl() { return Keys.Held(KeyCode.LeftControl) || Keys.Held(KeyCode.RightControl); }

        float restT;

        // ------------------------------------------------------------------ Shift + garage key: bring back the closest vehicle

        /// <summary>
        /// Brings the closest vehicle the player has moved (taken out of the garage or driven away from where the game had it) in front of
        /// the player: for vehicles left out of reach, for example at a region transition. If none has been moved, the closest one.
        /// </summary>
        void RecoverNearest()
        {
            try
            {
                Camera cam = GameManager.GetMainCamera();
                if (cam == null) return;
                Vector3 o = cam.transform.position;
                Veh best = null, bestAny = null;
                float d1 = float.MaxValue, d2 = float.MaxValue;
                foreach (Veh v in vehs.Values)
                {
                    if (v == null || !(v.isTruck || v.Trailer) || v.root == null || !v.root.gameObject.activeInHierarchy) continue;
                    float d = (v.root.position - o).sqrMagnitude;
                    if (d < 10f * 10f) continue;                                     // already next to the player
                    bool moved = v.gid != null || (v.root.position - v.orig).sqrMagnitude > 25f;
                    if (moved && d < d1) { d1 = d; best = v; }
                    if (d < d2) { d2 = d; bestAny = v; }
                }
                if (best == null) best = bestAny;
                if (best == null) { Notice(L.T("No hay ningún vehículo en esta región para traer", "There is no vehicle in this region to bring")); return; }

                Vector3 f = cam.transform.forward; f.y = 0f;
                f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
                Vector3 from = best.root.position;
                if (!BringTo(best, o, f)) { Notice(L.T("Acá no entra: buscá un lugar más abierto", "It does not fit here: find a more open place")); return; }
                Notice(L.T("Vehículo traído hasta acá (estaba a ", "Vehicle brought here (it was ") + Mathf.RoundToInt((from - o).magnitude) + L.T(" m)", " m away)") + RoomWhere());
            }
            catch (Exception e) { LoggerInstance.Warning("[Garage] could not bring the vehicle: " + e.Message); }
        }

        /// <summary>Stands a vehicle in front of somebody who is at 'o' looking along 'f', or in the closest free place. False if it fits nowhere: it stays where it was.</summary>
        bool BringTo(Veh best, Vector3 o, Vector3 f)
        {
            try
            {
                Transform r = best.root;
                Vector3 right, p;
                if (!RoomFor(Garage.Family(r.name), o, f, out p, out right)) return false;

                Vector3 from = r.position;
                VehicleDoor door = r.GetComponentInChildren<VehicleDoor>(true);
                Vector3 eye;
                Vector3 front = Front(r, door, out eye); front.y = 0f;
                Quaternion rot = Quaternion.LookRotation(Flat(r.forward), Vector3.up);
                if (front.sqrMagnitude > 0.01f)
                    rot = Quaternion.AngleAxis(Vector3.SignedAngle(front.normalized, right, Vector3.up), Vector3.up) * Quaternion.Euler(0f, r.eulerAngles.y, 0f);
                if (best.towed != null) Unhitch(best.towed);
                if (best.tug != null) Unhitch(best);
                r.SetPositionAndRotation(p, rot);
                SettleOnGround(r);
                if (best.Trailer) StandTrailer(best); else StandVehicle(best);
                SaveVeh(best);
                LoggerInstance.Msg("[Garage] '" + r.name + "' brought from " + from.ToString("F0") + " to " + p.ToString("F0") + " in '" + Scene() + "'");
                return true;
            }
            catch (Exception e) { LoggerInstance.Warning("[Garage] could not bring the vehicle: " + e.Message); return false; }
        }
    }
}
