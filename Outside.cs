using System;
using System.Collections.Generic;
using System.Reflection;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Things that happen around the vehicle: the engine left running (heard from outside), cleaning the snow (timed action from the engine menu),
    /// the slowdown on uphill slopes, the car speed by surface and running over animals.
    /// </summary>
    public partial class Mod
    {
        // ------------------------------------------------------------------ engine left running: heard from outside

        readonly Dictionary<Veh, EngineOutside> idling = new Dictionary<Veh, EngineOutside>();
        float idleSaveT;

        /// <summary>The engine of this vehicle keeps sounding (from the vehicle itself, 3D) while it is left running.</summary>
        void StartIdle(Veh v)
        {
            try
            {
                if (v == null || v.root == null || !v.isRunning || !v.isTruck || !Settings.Sound()) return;
                if (!v.root.gameObject.activeInHierarchy || v.Broken || v.WithoutFuel) return;
                if (idling.ContainsKey(v)) return;
                idling[v] = new EngineOutside(v);
            }
            catch (Exception ex) { LoggerInstance.Warning("[Engine] could not keep the engine sound outside: " + ex.Message); }
        }

        void StopIdle(Veh v)
        {
            if (v == null) return;
            EngineOutside e;
            if (idling.TryGetValue(v, out e)) { try { e.Stop(); } catch (Exception) { } idling.Remove(v); }
        }

        void ClearIdle()
        {
            foreach (EngineOutside e in idling.Values) { try { e.Stop(); } catch (Exception) { } }
            idling.Clear();
        }

        /// <summary>Vehicles left running: they burn a little fuel at idle, and shut off when they run out or lose power.</summary>
        void TickIdle(float dt)
        {
            if (idling.Count == 0) return;
            List<Veh> stop = null;
            bool save = false;
            idleSaveT += dt;
            if (idleSaveT > 10f) { idleSaveT = 0f; save = true; }
            float sdt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            foreach (KeyValuePair<Veh, EngineOutside> kv in idling)
            {
                Veh v = kv.Key;
                if (v == current || v.root == null || !v.root.gameObject.activeInHierarchy || !v.isRunning)
                {
                    if (stop == null) stop = new List<Veh>();
                    stop.Add(v);
                    continue;
                }
                if (v.Broken)                                        // no power (aurora over), battery or part gone
                {
                    v.isRunning = false;
                    SaveVeh(v);
                    if (stop == null) stop = new List<Veh>();
                    stop.Add(v);
                    continue;
                }
                if (Settings.UseFuel())
                {
                    v.fuel = Mathf.Max(0f, v.fuel - 0.0002f * dt / v.Liters);
                    if (v.fuel <= 0.001f)
                    {
                        v.fuel = 0f;
                        v.isRunning = false;
                        SaveVeh(v);
                        if (stop == null) stop = new List<Veh>();
                        stop.Add(v);
                        continue;
                    }
                }
                if (save) SaveVeh(v);
                kv.Value.Tick(sdt);
            }
            if (stop != null) foreach (Veh v in stop) StopIdle(v);
        }

        // ------------------------------------------------------------------ uphill slopes

        float hillNow;

        /// <summary>
        /// Sine of the ground's slope along the vehicle's front: + nose up, - nose down (0 on the flat). Comes from the terrain normal
        /// that Drive() already smooths: its horizontal part has the length sin(angle) and points downhill. The gearbox uses it uphill.
        /// </summary>
        float SlopeForward()
        {
            hillNow = 0f;
            if (root == null) return 0f;
            Vector3 down = new Vector3(normalSmooth.x, 0f, normalSmooth.z);
            if (down.sqrMagnitude < 0.0009f) return 0f;
            float s = -Vector3.Dot(Flat(root.TransformDirection(fwdLocal)), down);
            hillNow = Mathf.Abs(s);
            return s;
        }

        // ---- the gear on the screen (bottom right): the gear, a rev bar (red near the limit) and MANUAL / AUTO
        void DrawGear(float W, float H)
        {
            float k = Ui.Sc;
            var r = new Rect(W - 150f * k, H - 210f * k, 110f * k, 92f * k);
            Ui.Fill(r, new Color(0.04f, 0.045f, 0.045f, 0.55f));
            Color c = gearbox.limiter ? Ui.Red : gearbox.gear == Gearbox.Reverse ? Ui.Amber : gearbox.gear == Gearbox.Neutral ? Ui.Gray : Ui.White;
            Ui.Text(new Rect(r.x, r.y + 4f * k, r.width, 50f * k), gearbox.Label(), 34f, c, TextAnchor.MiddleCenter, true);
            float rr = Mathf.Clamp01(gearbox.rpm);
            Ui.Bar(new Rect(r.x + 12f * k, r.y + 60f * k, r.width - 24f * k, 7f * k), rr, rr > 0.9f ? Ui.Red : Ui.Accent);
            Ui.Text(new Rect(r.x, r.y + 70f * k, r.width, 18f * k), gearbox.auto ? "AUTO" : "MANUAL", 10f, Ui.Gray, TextAnchor.MiddleCenter, false);
        }
        // ------------------------------------------------------------------ cleaning the snow from outside (engine menu, H key)

        const float CleanMaxSeconds = 30f;      // real seconds a vehicle covered in snow (100 %) takes; less snow, less time

        Veh cleaning;
        float cleanT, cleanTotal, cleanApplyT, cleanStartLevel;

        /// <summary>Called from the engine menu: starts the timed action on that vehicle.</summary>
        void StartClean(Veh v)
        {
            if (v == null || v.root == null) return;
            if (v.level <= 0.02f) { Notice(L.T("Ya está limpio", "It is already clean")); return; }
            cleaning = v;
            cleanT = 0f;
            cleanApplyT = 0f;
            cleanStartLevel = v.level;
            cleanTotal = Mathf.Max(2f, CleanMaxSeconds * Mathf.Clamp01(v.level));
            LoggerInstance.Msg("[Snow] cleaning '" + v.root.name + "' (" + Mathf.RoundToInt(v.level * 100f) + " %), it takes " + cleanTotal.ToString("0") + " s");
        }

        /// <summary>Progress of the cleaning. It is cancelled if the player gets in, walks away or presses Backspace.</summary>
        void HandleSnowOutside(bool seated)
        {
            if (cleaning == null) return;
            Camera cam = GameManager.GetMainCamera();
            if (seated || job != null || cam == null || cleaning.root == null)
            {
                cleaning = null; hint = "";
                return;
            }
            if ((cleaning.root.position - cam.transform.position).sqrMagnitude > 12f * 12f || Keys.Down(KeyCode.Backspace))
            {
                SaveVeh(cleaning);
                cleaning = null; hint = "";
                Notice(L.T("Limpieza interrumpida", "Cleaning interrupted"));
                return;
            }
            cleanT += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(cleanT / cleanTotal);
            hint = L.T("Limpiando la nieve... ", "Cleaning the snow... ") + Mathf.RoundToInt(p * 100f) + " %   (Backspace: " + L.T("cancelar", "cancel") + ")";
            cleanApplyT -= Time.unscaledDeltaTime;
            if (cleanApplyT <= 0f || p >= 1f)
            {
                cleanApplyT = 0.25f;
                cleaning.level = Mathf.Lerp(cleanStartLevel, 0f, p);
                Snow.Apply(cleaning.root, cleaning.level);
            }
            if (p >= 1f)
            {
                Veh v = cleaning;
                cleaning = null;
                v.level = 0f;
                v.hour = Climate.Hours();
                Snow.Apply(v.root, 0f);
                SaveVeh(v);
                LoggerInstance.Msg("[Snow] '" + v.root.name + "' cleaned");
                Notice(L.T("Nieve limpiada", "Snow cleaned"));
                hint = "";
            }
        }

        // ------------------------------------------------------------------ surface: road or not (cars only)

        Collider groundCol;                     // what the vehicle is standing on (set by Ground)
        float surfMul = 1f;                     // speed factor of the surface for cars, eased so there is no sudden jump
        readonly HashSet<string> surfSeen = new HashSet<string>();
        static readonly string[] roadWords = { "road", "runway", "asphalt", "highway", "pavement", "tarmac", "concrete", "street", "bridge", "rail" };

        /// <summary>True if the ground under the vehicle looks like a road (not the terrain, snow, grass...). Heuristic by collider type and names; the log says what was found.</summary>
        bool OnRoad()
        {
            Collider c = groundCol;
            if (c == null) return false;
            bool road = false;
            string info = "";
            try
            {
                if (c.GetType().Name != "TerrainCollider")
                {
                    info = c.name + "|" + (c.transform.parent != null ? c.transform.parent.name : "") + "|" + (c.sharedMaterial != null ? c.sharedMaterial.name : "");
                    string n = info.ToLowerInvariant();
                    foreach (string w in roadWords) if (n.Contains(w)) { road = true; break; }
                }
                else info = "Terrain";
                if (surfSeen.Count < 60 && surfSeen.Add(info + "=" + road))
                    LoggerInstance.Msg("[Surface] " + c.GetType().Name + " '" + info + "' -> " + (road ? "road" : "off-road"));
            }
            catch { }
            return road;
        }

        // ------------------------------------------------------------------ running over animals

        const float RunOverMin = 4.5f;          // m/s (about 16 km/h): below this the animal is only a obstacle
        float aiScanT;
        Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<BaseAi> aiCache;
        readonly HashSet<int> ranOver = new HashSet<int>();

        void RunOver(Vector3 pos, Vector3 fwd, float dt)
        {
            if (!Settings.RunOver() || Mathf.Abs(vel) < RunOverMin) return;
            // the game's own list of animals (searching the whole scene for them every half second made driving stutter)
            Il2CppSystem.Collections.Generic.List<BaseAi> ais = null;
            try { ais = BaseAiManager.m_BaseAis; } catch { ais = null; }
            if (ais == null)
            {
                aiScanT -= dt;
                if (aiScanT <= 0f || aiCache == null)
                {
                    aiScanT = 0.5f;
                    try { aiCache = UnityEngine.Object.FindObjectsOfType<BaseAi>(); } catch { aiCache = null; }
                }
                if (aiCache == null) return;
            }
            int count = ais != null ? ais.Count : aiCache.Length;
            float len = Cfg.F(Cfg.Length, Cfg.CarLength), wid = Cfg.F(Cfg.Width, Cfg.CarWidth);
            Vector3 rgt = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < count; i++)
            {
                BaseAi ai = ais != null ? ais[i] : aiCache[i];
                if (ai == null) continue;
                int id = ai.GetInstanceID();
                if (ranOver.Contains(id)) continue;
                Vector3 d = ai.transform.position - pos;
                if (Mathf.Abs(d.y) > 2.2f) continue;
                float along = Vector3.Dot(d, fwd), side = Vector3.Dot(d, rgt);
                bool inFront = vel > 0f ? (along > -len * 0.5f && along < len * 0.5f + 0.5f) : (along < len * 0.5f && along > -len * 0.5f - 0.5f);
                if (!inFront || Mathf.Abs(side) > wid * 0.5f + 0.4f) continue;
                if (!ai.gameObject.activeInHierarchy) continue;
                ranOver.Add(id);
                bool ok = KillAnimal(ai);
                LoggerInstance.Msg("[RunOver] '" + ai.name + "' at " + (Mathf.Abs(vel) * 3.6f).ToString("0") + " km/h: " + (ok ? "killed" : "could not be killed"));
                if (ok) vel *= 0.95f;
            }
        }

        static bool KillAnimal(BaseAi ai)
        {
            Type t = ai.GetType();
            bool called = false;
            try
            {
                MethodInfo best = null;
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (m.Name != "ApplyDamage") continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 0 || ps[0].ParameterType != typeof(float)) continue;
                    if (best == null || ps.Length < best.GetParameters().Length) best = m;
                }
                if (best != null)
                {
                    ParameterInfo[] ps = best.GetParameters();
                    var args = new object[ps.Length];
                    bool first = true;
                    for (int i = 0; i < ps.Length; i++)
                    {
                        Type pt = ps[i].ParameterType;
                        if (pt == typeof(float)) { args[i] = first ? 100000f : 0f; first = false; }
                        else if (pt == typeof(bool)) args[i] = false;
                        else if (pt == typeof(int)) args[i] = 0;
                        else if (pt == typeof(string)) args[i] = "";
                        else if (pt.IsEnum)
                        {
                            object val = null;
                            foreach (string nm in new[] { "Player", "Vehicle", "Unknown" })
                                if (Enum.IsDefined(pt, nm)) { val = Enum.Parse(pt, nm); break; }
                            if (val == null) { Array vs = Enum.GetValues(pt); val = vs.Length > 0 ? vs.GetValue(0) : Activator.CreateInstance(pt); }
                            args[i] = val;
                        }
                        else args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                    }
                    best.Invoke(ai, args);
                    called = true;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[RunOver] ApplyDamage failed: " + e.Message); }

            if (called && IsDead(ai)) return true;
            try
            {
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (m.Name != "SetAiMode") continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length != 1 || !ps[0].ParameterType.IsEnum || !Enum.IsDefined(ps[0].ParameterType, "Dead")) continue;
                    m.Invoke(ai, new object[] { Enum.Parse(ps[0].ParameterType, "Dead") });
                    return true;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[RunOver] SetAiMode failed: " + e.Message); }
            return called;                     // damage was applied but the state could not be read
        }

        static bool IsDead(BaseAi ai)
        {
            try
            {
                MethodInfo m = ai.GetType().GetMethod("GetAiMode", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (m != null) { object r = m.Invoke(ai, null); return r != null && r.ToString().IndexOf("Dead", StringComparison.OrdinalIgnoreCase) >= 0; }
            }
            catch { }
            return false;
        }
    }
}
