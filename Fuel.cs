using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>Data of the trucks' fuel tank (diesel).</summary>
    internal static class DataTank
    {
        public const float Capacity = 60f;        // liters (Veh.Liters: the snowmobile's is smaller)
        public const float Airflow = 4f;            // liters per second when filling at the pump
    }

    /// <summary>
    /// A truck's fuel cap: it opens like the hood (the game itself rotates the "...FuelCoverHinge" hinge).
    /// </summary>
    internal class Tank
    {
        Transform root, hinge;
        Quaternion rotClosed;
        Renderer[] parts;
        public bool open;
        const float AngleOpenState = 12f;
        OpenClose door; bool moving; float movingT;
        bool fixedPoint;                    // the prison bus: a filler neck on its side, no cover (the model has none)
        Vector3 local;

        /// <summary>The prison bus has no fuel cover in its model (it could not be filled, the user): a screw-cap filler neck on its left
        /// side, behind the front wheel, always ready (measured on the model: the skin is at x -1.43 there).</summary>
        public static Tank CreateBus(Transform root)
        {
            try
            {
                var tq = new Tank { root = root, fixedPoint = true, open = true, local = new Vector3(-1.47f, 0.95f, 2.0f) };
                if (root.Find("WV_BusFiller") == null)
                {
                    var g = new GameObject("WV_BusFiller");
                    g.transform.SetParent(root, false);
                    g.transform.localPosition = new Vector3(-1.43f, 0.95f, 2.0f);
                    Part(g.transform, new Vector3(-0.012f, 0f, 0f), new Vector3(0.15f, 0.012f, 0.15f), new Color(0.10f, 0.10f, 0.11f));   // recess ring
                    Part(g.transform, new Vector3(-0.030f, 0f, 0f), new Vector3(0.09f, 0.022f, 0.09f), new Color(0.55f, 0.56f, 0.58f));   // cap
                    Part(g.transform, new Vector3(-0.044f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.07f), new Color(0.45f, 0.46f, 0.48f));  // grip
                }
                MelonLoader.MelonLogger.Msg("[Fuel] '" + root.name + "': bus filler neck on the left side");
                return tq;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Fuel] bus filler: " + e.Message); return null; }
        }

        static void Part(Transform parent, Vector3 pos, Vector3 scale, Color c)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Collider col = p.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);       // the cylinder's axis across the bus (out of its side)
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = Hood.Mat(c);
        }

        public static Tank Create(Transform root)
        {
            try
            {
                Transform h = null;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.ToLowerInvariant().Contains("fuelcoverhinge")) { h = t; break; }
                if (h == null)
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        string n = t.name.ToLowerInvariant();
                        if (n.Contains("fuelcover") && !n.Contains("snow")) { h = t; break; }
                    }
                if (h == null) { MelonLoader.MelonLogger.Msg("[Fuel] '" + root.name + "': fuel cap not found"); return null; }
                var tq = new Tank { root = root, hinge = h };
                tq.parts = h.GetComponentsInChildren<Renderer>(true);
                tq.rotClosed = Quaternion.Inverse(root.rotation) * Hood.ClosedRotation(h, ref tq.door, out tq.moving);      // it can have been left open
                MelonLoader.MelonLogger.Msg("[Fuel] '" + root.name + "': fuel cap '" + h.name + "'");
                return tq;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Fuel] cap: " + e.Message); return null; }
        }

        public void Update()
        {
            if (fixedPoint) { open = true; return; }
            if (hinge == null || root == null) return;
            if (moving)
            {
                movingT += Time.deltaTime;
                if (movingT < 4f && door != null && door.m_Animating) return;
                bool still;
                rotClosed = Quaternion.Inverse(root.rotation) * Hood.ClosedRotation(hinge, ref door, out still);
                moving = false;
            }
            Quaternion rel = Quaternion.Inverse(root.rotation) * hinge.rotation;
            open = Quaternion.Angle(rel, rotClosed) > AngleOpenState;
        }

        public Vector3 Point()
        {
            if (fixedPoint && root != null) return root.TransformPoint(local);
            try
            {
                if (parts != null && parts.Length > 0)
                {
                    Bounds b = parts[0].bounds;
                    for (int i = 1; i < parts.Length; i++) if (parts[i] != null) b.Encapsulate(parts[i].bounds);
                    return b.center;
                }
            }
            catch (Exception) { }
            return hinge != null ? hinge.position : root.position;
        }
    }

    /// <summary>Fuel pumps in the world (found by name around the player).</summary>
    internal static class Pumps
    {
        public class Pump { public Transform root; public Vector3 center; }
        public static readonly List<Pump> near = new List<Pump>();
        static readonly HashSet<string> logged = new HashSet<string>();

        static bool IsPump(string names)
        {
            string n = names.ToLowerInvariant();
            if (n.Contains("surtidor")) return true;
            return n.Contains("pump") && !n.Contains("water") && !n.Contains("pumpkin") && !n.Contains("hand");
        }

        /// <param name="diagnostico">if no pumps are found, logs the names of what is around</param>
        public static void Scan(Vector3 o, float radius, bool diagnostic)
        {
            near.Clear();
            try
            {
                var boxes = new Dictionary<int, Bounds>();
                var roots = new Dictionary<int, Transform>();
                var others = new List<string>();
                foreach (Collider c in Physics.OverlapSphere(o, radius, ~0, QueryTriggerInteraction.Collide))
                {
                    if (c == null) continue;
                    Transform m = null;
                    int rises = 0;
                    for (Transform a = c.transform; a != null && rises < 6; a = a.parent, rises++)
                        if (IsPump(a.name)) m = a;
                    if (m != null)
                    {
                        int id = m.GetInstanceID();
                        if (boxes.ContainsKey(id)) { Bounds b = boxes[id]; b.Encapsulate(c.bounds); boxes[id] = b; }
                        else { boxes[id] = c.bounds; roots[id] = m; }
                    }
                    else if (diagnostic)
                    {
                        Transform t = c.transform;
                        string shortName = t.name + (t.parent != null ? "  <  " + t.parent.name : "");
                        if (!others.Contains(shortName)) others.Add(shortName);
                    }
                }
                foreach (var kv in roots) near.Add(new Pump { root = kv.Value, center = boxes[kv.Key].center });
                if (near.Count > 0)
                {
                    foreach (Pump b in near)
                        if (logged.Add("B" + b.root.name)) MelonLoader.MelonLogger.Msg("[Fuel] pump found: '" + b.root.name + "'");
                }
                else if (diagnostic && others.Count > 0)
                {
                    string cacheKey = string.Join(",", others.ToArray());
                    if (logged.Add(cacheKey))
                    {
                        var l = new List<string>();
                        for (int i = 0; i < others.Count && i < 40; i++) l.Add(others[i]);
                        MelonLoader.MelonLogger.Msg("[Fuel] no pumps by name; objects with colliders around: " + string.Join(" | ", l.ToArray()));
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Fuel] pump search: " + e.Message); }
        }
    }

    /// <summary>
    /// 1.8.16: limited fuel (option). Each gas station (the pumps within 30 m of each other) starts with the amount set in Mod Options
    /// and keeps what is left, per saved game, in UserData\WorkingVehicles_stations.txt. Off: the pumps never run dry.
    /// </summary>
    internal static class Stations
    {
        class St { public string slot, scene; public Vector3 pos; public float liters; }
        static readonly List<St> list = new List<St>();
        static bool loaded, dirty;
        static string FilePath { get { return Cfg.UserFile("WorkingVehicles_stations.txt"); } }

        public static void Revert() { list.Clear(); loaded = false; dirty = false; }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            list.Clear();
            try
            {
                if (!SavedFiles.Exists(FilePath)) return;
                foreach (string l in SavedFiles.Read(FilePath))
                {
                    string[] q = l.Split('|');
                    if (q.Length < 6) continue;
                    list.Add(new St { slot = q[0], scene = q[1], pos = new Vector3(Persistence.F(q[2]), Persistence.F(q[3]), Persistence.F(q[4])), liters = Persistence.F(q[5]) });
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Fuel] stations: " + e.Message); }
        }

        public static void Save()
        {
            if (!dirty) return;
            dirty = false;
            try
            {
                var lines = new List<string>();
                foreach (St s in list)
                    lines.Add(s.slot + "|" + s.scene + "|" + Persistence.S(s.pos.x) + "|" + Persistence.S(s.pos.y) + "|" + Persistence.S(s.pos.z) + "|" + Persistence.S(s.liters));
                SavedFiles.Write(FilePath, lines);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Fuel] saving stations: " + e.Message); }
        }

        static St Get(Vector3 pump, bool create)
        {
            Load();
            string slot = Persistence.Slot(), sc = Scene();
            St best = null;
            float bd = 30f * 30f;
            foreach (St s in list)
            {
                if (s.slot != slot || s.scene != sc) continue;
                float d = (s.pos - pump).sqrMagnitude;
                if (d < bd) { bd = d; best = s; }
            }
            if (best == null && create)
            {
                best = new St { slot = slot, scene = sc, pos = pump, liters = Settings.StationLiters() };
                list.Add(best);
                dirty = true;
                MelonLoader.MelonLogger.Msg("[Fuel] new gas station in '" + sc + "' at " + pump.ToString("F0") + ": " + Mathf.RoundToInt(best.liters) + " L");
            }
            return best;
        }

        static string Scene()
        {
            try { return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } catch (Exception) { return "?"; }
        }

        /// <summary>Liters left at the station of this pump (infinite with the option off).</summary>
        public static float Left(Vector3 pump)
        {
            if (!Settings.LimitedFuel()) return float.PositiveInfinity;
            return Get(pump, true).liters;
        }

        /// <summary>Takes up to 'liters' from the station; returns what it really gave.</summary>
        public static float Take(Vector3 pump, float liters)
        {
            if (!Settings.LimitedFuel()) return liters;
            St s = Get(pump, true);
            float g = Mathf.Min(liters, Mathf.Max(0f, s.liters));
            if (g > 0f) { s.liters -= g; dirty = true; }
            return g;
        }
    }

    /// <summary>Fuel running into a tank or a can.</summary>
    internal class SoundLoad
    {
        AudioSource src;
        GameObject go;

        public void Play(bool on, Vector3 pos)
        {
            try
            {
                if (!on)
                {
                    if (go != null) FadeOut.Add(go, 0.12f, src);
                    go = null; src = null;
                    return;
                }
                if (!Settings.Sound()) return;
                if (go == null)
                {
                    go = new GameObject("WV_Refuel");
                    src = SoundBank.Source(go, 0.8f, 1f, 9f);
                    src.clip = SoundBank.Clip("pour", true);
                    src.loop = true;
                    src.volume = SoundBank.Gain("pour");
                }
                go.transform.position = pos;
                if (!src.isPlaying) src.Play();
            }
            catch (Exception) { }
        }
    }
}
