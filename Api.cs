using System;
using System.Collections.Generic;
using System.Globalization;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// A small public API for other mods (Pleasant Valley Life uses it for the townspeople's vehicles). It only reads and writes the same
    /// per-vehicle state the mod already keeps (engine parts, battery, fuel, position, engine on/off) and saves it the same way; nothing of
    /// the player's own use of the vehicles changes. Vehicles are named by their id: the original position the mod already identifies them
    /// by, written "x;y;z" with two decimals. Other mods should call it by reflection (type "WorkingVehicles.Api") so they do not need
    /// this mod to be installed.
    /// </summary>
    public static class Api
    {
        /// <summary>Version of this API (raised when something is added).</summary>
        public const int Version = 1;

        static Mod M { get { return ModRef.Instance; } }

        public static string IdOf(Vector3 orig) { return orig.x.ToString("0.00", CultureInfo.InvariantCulture) + ";" + orig.y.ToString("0.00", CultureInfo.InvariantCulture) + ";" + orig.z.ToString("0.00", CultureInfo.InvariantCulture); }

        /// <summary>
        /// The motor vehicles (trucks and cars) in the loaded scenes, one line each: "id|object name|x|y|z|yaw|car(0/1)|running(0/1)".
        /// Vehicles kept in the garage are left out, and so is the trailer; the ones brought out of the garage have an id that starts with "g:".
        /// </summary>
        public static string[] Vehicles() { return M != null ? M.ApiVehicles() : new string[0]; }

        /// <summary>The vehicle's root object (null if it is not in a loaded scene).</summary>
        public static Transform Root(string id) { return M != null ? M.ApiVeh(id)?.root : null; }

        /// <summary>Why it cannot run (the mod's own message: battery, missing or broken part, loose bolts...) or "fuel"; null = it can.</summary>
        public static string Problem(string id)
        {
            Veh v = M != null ? M.ApiVeh(id) : null;
            if (v == null) return "not found";
            string r = v.Reason();
            if (r != null) return r;
            if (v.WithoutFuel) return L.T("sin combustible", "out of fuel");
            return null;
        }

        /// <summary>True while the player is sitting in it.</summary>
        public static bool PlayerInside(string id) { return M != null && M.ApiPlayerInside(id); }

        /// <summary>Condition of each engine part (-1 = not there), the battery last: a copy.</summary>
        public static float[] Condition(string id)
        {
            Veh v = M != null ? M.ApiVeh(id) : null;
            if (v == null) return null;
            var r = new List<float>();
            if (v.parts != null) r.AddRange(v.parts);
            r.Add(v.NoBattery ? 1f : v.battery ? v.batteryCondition : -1f);      // one that needs no battery: nothing missing there
            return r.ToArray();
        }

        /// <summary>Its front, in world space, as the mod uses it to drive (from the driver's door and seat); zero if unknown.</summary>
        public static Vector3 Forward(string id) { return M != null ? M.ApiForward(id) : Vector3.zero; }

        /// <summary>Gives it a charged battery if it has none and tops the tank up to 'minFuel' (0..1): an owner keeping it ready.</summary>
        public static void Ready(string id, float minFuel) { if (M != null) M.ApiReady(id, minFuel); }

        /// <summary>Starts or stops the engine (it is heard from outside like any vehicle left running). False if it cannot start.</summary>
        public static bool Engine(string id, bool on) { return M != null && M.ApiEngine(id, on); }

        /// <summary>
        /// Somebody else drove it: puts it at pos/rot and, for the metres driven with the engine on, wears the parts and burns fuel with the
        /// mod's own rates (Mod Options). Returns the problem that stopped it on the way, or null.
        /// </summary>
        public static string Drove(string id, Vector3 pos, Quaternion rot, float metres) { return M != null ? M.ApiDrove(id, pos, rot, metres) : "no mod"; }

        /// <summary>
        /// A mechanic's service: installs any missing part, brings every part below 'to' up to it, tightens loose bolts and charges the
        /// battery. Returns how many things were fixed.
        /// </summary>
        public static int Service(string id, float to) { return M != null ? M.ApiService(id, to) : 0; }

        /// <summary>Why the engine cannot run because of its parts (fuel left out), or null when every part lets it run.</summary>
        public static string Fault(string id)
        {
            Veh v = M != null ? M.ApiVeh(id) : null;
            if (v == null) return "not found";
            return v.Reason();
        }

        /// <summary>
        /// Wears one part down to the given condition (0-1), as if it had failed on the road. Used by other mods for a breakdown; the
        /// part is then repaired with this mod's own tools and spare parts. Returns the part's name, or null when the vehicle is not
        /// found. part &lt; 0 picks one at random.
        /// </summary>
        public static string Damage(string id, int part, float to) { return M != null ? M.ApiDamage(id, part, to) : null; }

        /// <summary>The number of parts and their names, in the order Condition() gives them.</summary>
        public static int PartCount { get { return Parts.Count; } }
    }

    public partial class Mod
    {
        // the vehicles of the loaded scenes for other mods: a copy, searched again at most once a second
        List<VehicleDoor> apiDoors;
        float apiDoorsT = -10f;
        List<VehicleDoor> ApiDoors()
        {
            if (apiDoors == null || Time.unscaledTime - apiDoorsT > 1f)
            {
                apiDoors = new List<VehicleDoor>(FindDoors(Time.realtimeSinceStartup - lastLoad < 40f));
                apiDoorsT = Time.unscaledTime;
            }
            return apiDoors;
        }

        internal Veh ApiVeh(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (Veh v in vehs.Values)
                if (v != null && v.root != null && VehId(v) == id) return v.Trailer ? null : v;       // the trailer is not a motor vehicle
            // not seen yet: look through the vehicles of the loaded scenes
            foreach (VehicleDoor d in ApiDoors())
            {
                Transform r = d != null ? RootOf(d) : null;
                if (r == null || !IsTruckRoot(r)) continue;
                Veh v = GetVeh(r);
                if (VehId(v) == id) return v.Trailer ? null : v;
            }
            return null;
        }

        internal Vector3 ApiForward(string id)
        {
            Veh v = ApiVeh(id);
            if (v == null) return Vector3.zero;
            foreach (VehicleDoor d in ApiDoors())
            {
                if (d == null || RootOf(d) != v.root) continue;
                Vector3 eye;
                return Front(v.root, d, out eye);
            }
            return Vector3.zero;
        }

        internal string[] ApiVehicles()
        {
            var res = new List<string>();
            var done = new HashSet<int>();
            foreach (VehicleDoor d in ApiDoors())
            {
                Transform r = d != null ? RootOf(d) : null;
                if (r == null || !IsTruckRoot(r) || !r.gameObject.activeInHierarchy || !done.Add(r.GetInstanceID())) continue;
                Veh v = GetVeh(r);
                if (v.Trailer) continue;
                Vector3 p = r.position;
                res.Add(VehId(v) + "|" + r.name + "|" + p.x.ToString("0.00", CultureInfo.InvariantCulture) + "|" + p.y.ToString("0.00", CultureInfo.InvariantCulture)
                    + "|" + p.z.ToString("0.00", CultureInfo.InvariantCulture) + "|" + r.eulerAngles.y.ToString("0.0", CultureInfo.InvariantCulture)
                    + "|" + (v.isCar ? 1 : 0) + "|" + (v.isRunning ? 1 : 0));
            }
            return res.ToArray();
        }

        internal bool ApiPlayerInside(string id) { return current != null && current.root != null && VehId(current) == id; }

        /// <summary>A vehicle's API id: its original position for the scene's own vehicles, "g:" + the garage id for copies brought out of the garage.</summary>
        internal static string VehId(Veh v) { return v.gid != null ? "g:" + v.gid : Api.IdOf(v.orig); }

        internal void ApiReady(string id, float minFuel)
        {
            Veh v = ApiVeh(id);
            if (v == null || !v.isTruck) return;
            if (!v.battery && !v.NoBattery) { v.battery = true; v.batteryCondition = 1f; }
            v.fuel = Mathf.Max(v.fuel, Mathf.Clamp01(minFuel));
            SaveVeh(v);
        }

        internal bool ApiEngine(string id, bool on)
        {
            Veh v = ApiVeh(id);
            if (v == null || v == current) return false;
            if (on)
            {
                if (v.Broken || v.WithoutFuel) return false;
                v.isRunning = true;
                StartIdle(v);
            }
            else
            {
                v.isRunning = false;
                StopIdle(v);
            }
            SaveVeh(v);
            return true;
        }

        internal string ApiDrove(string id, Vector3 pos, Quaternion rot, float metres)
        {
            Veh v = ApiVeh(id);
            if (v == null) return "not found";
            if (v == current) return "player inside";
            v.root.SetPositionAndRotation(pos, rot);
            if (v.isRunning && metres > 0f && v.isTruck)
            {
                // wear: the same rate as WearParts (Mod Options, % per 10 km), without the player's notices
                float per10 = Settings.WearPer10Km();
                if (per10 > 0f && v.parts != null)
                {
                    float loss = per10 / 100f * metres / 10000f;
                    for (int i = 0; i < Parts.Count && i < v.parts.Length; i++)
                    {
                        if (v.parts[i] < 0f || i == Parts.TimingCover) continue;
                        v.parts[i] = Mathf.Max(Parts.Floor, v.parts[i] - loss);
                    }
                }
                // fuel: the same consumption by distance as Consume
                if (Settings.UseFuel()) v.fuel = Mathf.Max(0f, v.fuel - metres / (Settings.Tune(v.Kind).kmPerLiter * 1000f) / v.Liters);
            }
            string problem = null;
            if (v.isRunning && (v.Broken || v.WithoutFuel))
            {
                problem = v.Reason() ?? L.T("sin combustible", "out of fuel");
                v.isRunning = false;
                StopIdle(v);
            }
            SaveVeh(v);
            return problem;
        }

        internal string ApiDamage(string id, int part, float to)
        {
            Veh v = ApiVeh(id);
            if (v == null || !v.isTruck) return null;
            if (v.parts == null) v.parts = Parts.InitialFor(v);
            if (part < 0 || part >= Parts.Count) part = UnityEngine.Random.Range(0, Parts.CountFor(v.isBus));
            if (!Parts.Fits(part, v.isBus)) return null;          // the turbo: only the bus has one
            v.parts[part] = Mathf.Clamp(to, Parts.Floor, 1f);
            try { ApplyHood(v); } catch (Exception) { }
            SaveVeh(v);
            LoggerInstance.Msg("[Api] part " + part + " of '" + v.root.name + "' worn down to " + v.parts[part].ToString("0.00") + ": " + (v.Reason() ?? "still runs"));
            return "part " + part;
        }

        internal int ApiService(string id, float to)
        {
            Veh v = ApiVeh(id);
            if (v == null || !v.isTruck) return 0;
            to = Mathf.Clamp(to, Parts.Worn, 1f);
            int n = 0;
            if (v.parts == null) v.parts = Parts.InitialFor(v);
            for (int i = 0; i < Parts.Count && i < v.parts.Length; i++)
                if (Parts.Fits(i, v.isBus) && v.parts[i] < to) { v.parts[i] = to; n++; }
            int[] bolts = Bolts.Get(v);
            for (int i = 0; i < bolts.Length; i++) if (bolts[i] != 0) { bolts[i] = 0; n++; }
            if (!v.NoBattery && (!v.battery || v.batteryCondition < to)) { v.battery = true; v.batteryCondition = 1f; n++; }
            try { ApplyHood(v); } catch (Exception) { }   // installed parts show again under the hood
            SaveVeh(v);
            LoggerInstance.Msg("[Api] service of '" + v.root.name + "': " + n + " things fixed");
            return n;
        }
    }
}
