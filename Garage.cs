using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>A vehicle kept in the garage, or placed in the world after leaving it. Everything it had travels with it.</summary>
    internal class GarageEntry
    {
        public string slot;
        public string id;            // unique, stays the same for the whole life of the vehicle
        public string family;        // model ("CarSedan", "CarTruck"...), used to find the model to build it from
        public string label;         // what the menu shows
        public string scene;         // region where it is standing (when it is not stored)
        public bool stored = true;   // true = in the garage (not in the world)
        public float builtT = -100f; // when it was last built / restored (real time)
        public string cont = "";    // contents of the glovebox / trunk (game containers), serialized by the game
        public string paint = "";   // a sedan of the game: which of its paints it has ("-": none of them)
        public Data d = new Data();  // position / rotation (when placed) and all the stats: steering, snow, battery, parts, fuel
    }

    /// <summary>
    /// The garage: lets you store a vehicle (it disappears from the world) and bring it back anywhere, in any region,
    /// with the same parts, battery, fuel, snow and steering wheel it had.
    /// Written to UserData\WorkingVehicles_garage.txt when the game saves (like the rest of the vehicle data).
    /// </summary>
    internal static class Garage
    {
        static readonly List<GarageEntry> list = new List<GarageEntry>();
        static bool loaded;
        static string FilePath { get { return Cfg.UserFile("WorkingVehicles_garage.txt"); } }

        public static void Reload() { list.Clear(); loaded = false; Load(); }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!SavedFiles.Exists(FilePath)) return;
                foreach (string line in SavedFiles.Read(FilePath))
                {
                    string[] p = line.Split('|');
                    if (p.Length != 15 && p.Length != 16) continue;
                    string[] o = p[6].Split(';'), q = p[7].Split(';');
                    if (o.Length != 3 || q.Length != 4) continue;
                    var e = new GarageEntry { slot = p[0], id = p[1], family = p[2], stored = p[3] == "1", scene = p[4], label = p[5] };
                    e.d.pos = new Vector3(Persistence.F(o[0]), Persistence.F(o[1]), Persistence.F(o[2]));
                    e.d.rot = new Quaternion(Persistence.F(q[0]), Persistence.F(q[1]), Persistence.F(q[2]), Persistence.F(q[3]));
                    e.d.steering = Persistence.F(p[8]);
                    e.d.level = Mathf.Clamp01(Persistence.F(p[9]));
                    e.d.hour = Persistence.F(p[10]);
                    e.d.battery = p[11] == "1";
                    e.d.batteryCondition = Mathf.Clamp01(Persistence.F(p[12]));
                    e.d.parts = Persistence.ReadParts(p[13], e.d.pos);
                    e.d.fuel = Mathf.Clamp01(Persistence.F(p[14]));
                    e.cont = p.Length == 16 ? p[15] : "";
                    int at = e.cont.StartsWith("P,") ? 0 : e.cont.IndexOf(";P,", StringComparison.Ordinal);       // the paint goes behind the contents (older versions pass over it)
                    if (at >= 0) { e.paint = e.cont.Substring(e.cont.IndexOf("P,", at, StringComparison.Ordinal) + 2); e.cont = e.cont.Substring(0, at); }
                    list.Add(e);
                }
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] could not read the garage: " + ex.Message); }
        }

        /// <summary>Writes the garage to the file (only when the game saves).</summary>
        public static void Confirm()
        {
            Load();
            try
            {
                var l = new List<string>();
                foreach (GarageEntry e in list)
                {
                    l.Add(e.slot + "|" + e.id + "|" + e.family + "|" + (e.stored ? "1" : "0") + "|" + (e.scene ?? "") + "|" + (e.label ?? "").Replace('|', '/')
                        + "|" + Persistence.S(e.d.pos.x) + ";" + Persistence.S(e.d.pos.y) + ";" + Persistence.S(e.d.pos.z)
                        + "|" + Persistence.S(e.d.rot.x) + ";" + Persistence.S(e.d.rot.y) + ";" + Persistence.S(e.d.rot.z) + ";" + Persistence.S(e.d.rot.w)
                        + "|" + Persistence.S(e.d.steering) + "|" + Persistence.S(e.d.level) + "|" + Persistence.S(e.d.hour)
                        + "|" + (e.d.battery ? "1" : "0") + "|" + Persistence.S(e.d.batteryCondition) + "|" + Persistence.WriteParts(e.d.parts) + "|" + Persistence.S(e.d.fuel) + "|" + (e.cont ?? "")
                        + (e.paint.Length > 1 ? (string.IsNullOrEmpty(e.cont) ? "P," : ";P,") + e.paint : ""));
                }
                SavedFiles.Write(FilePath, l);
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] could not save the garage: " + ex.Message); }
        }

        public static List<GarageEntry> All(string slot)
        {
            Load();
            var r = new List<GarageEntry>();
            foreach (GarageEntry e in list) if (e.slot == slot) r.Add(e);
            return r;
        }

        /// <summary>One of the player's vehicles stands near this place of a region.</summary>
        public static bool AnyNear(string slot, string scene, Vector3 p, float dist)
        {
            Load();
            foreach (GarageEntry e in list)
                if (e.slot == slot && !e.stored && e.scene == scene && (e.d.pos - p).sqrMagnitude < dist * dist) return true;
            return false;
        }

        public static GarageEntry Find(string slot, string id)
        {
            Load();
            foreach (GarageEntry e in list) if (e.slot == slot && e.id == id) return e;
            return null;
        }

        public static void Add(GarageEntry e) { Load(); list.Add(e); }

        // ------------------------------------------------------------------ models (to build the vehicle again in another region)

        /// <summary>"ENCAMPMENT_CarSedan_town4(Clone)" -> "CarSedan_town4".</summary>
        public const string BusFamily = "OBJ_PrisonBus_Complete_Prefab";

        public static string Family(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string n = name.Replace("(Clone)", "").Trim();
            if (n.StartsWith("ENCAMPMENT_")) n = n.Substring("ENCAMPMENT_".Length);
            if (n.IndexOf("prisonbus", StringComparison.OrdinalIgnoreCase) >= 0) return BusFamily;   // "OBJ_PrisonBus_Complete_Prefab (1)": one model
            return n;     // the exact variant ("CarSedan_town4"): each one has its own color
        }

        public static string Display(string family)
        {
            string f = family.ToLowerInvariant();
            if (f.Contains("prisonbus")) return L.T("Bus de prisión", "Prison bus");
            OwnCar own = OwnCar.OfFamily(f);
            if (own != null) return own.name;
            if (f.Contains("sedan")) return L.T("Sedán", "Sedan");
            if (f.Contains("truck")) return L.T("Camioneta", "Truck");
            return family;
        }


        // ------------------------------------------------------------------ glovebox / trunk (game containers)
        // The copy of a vehicle comes with new, uninspected containers (the loot would be rolled again and what the player left
        // inside lost). So what the game itself serializes for each container is saved and given back. Done by reflection
        // so a different game version cannot break the mod; the log says what worked.

        const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static bool dumped;

        static object GetM(object o, params string[] names)
        {
            Type t = o.GetType();
            foreach (string n in names)
            {
                try
                {
                    FieldInfo f = t.GetField(n, BF);
                    if (f != null) return f.GetValue(o);
                    PropertyInfo pr = t.GetProperty(n, BF);
                    if (pr != null && pr.CanRead) return pr.GetValue(o, null);
                }
                catch (Exception) { }
            }
            return null;
        }

        static bool SetM(object o, bool v, params string[] names)
        {
            Type t = o.GetType();
            foreach (string n in names)
            {
                try
                {
                    FieldInfo f = t.GetField(n, BF);
                    if (f != null && f.FieldType == typeof(bool)) { f.SetValue(o, v); return true; }
                    PropertyInfo pr = t.GetProperty(n, BF);
                    if (pr != null && pr.CanWrite && pr.PropertyType == typeof(bool)) { pr.SetValue(o, v, null); return true; }
                }
                catch (Exception) { }
            }
            return false;
        }

        static int CountOf(string text, string what)
        {
            int n = 0, i = 0;
            while ((i = text.IndexOf(what, i, StringComparison.Ordinal)) >= 0) { n++; i += what.Length; }
            return n;
        }

        static void CallNoArgs(object o, string name)
        {
            MethodInfo m = o.GetType().GetMethod(name, BF, null, Type.EmptyTypes, null);
            if (m != null) m.Invoke(o, null);
        }

        static void DumpOnce(Container c)
        {
            if (dumped) return;
            dumped = true;
            try
            {
                var sb = new StringBuilder("[Garage] Container API:");
                foreach (MethodInfo m in c.GetType().GetMethods(BF | BindingFlags.DeclaredOnly))
                    if (!m.IsSpecialName) sb.Append(' ').Append(m.Name).Append('/').Append(m.GetParameters().Length);
                foreach (FieldInfo f in c.GetType().GetFields(BF | BindingFlags.DeclaredOnly)) sb.Append(" [").Append(f.Name).Append(']');
                MelonLoader.MelonLogger.Msg(sb.ToString());
            }
            catch (Exception) { }
        }

        /// <summary>Everything the game keeps in the containers of this vehicle (glovebox, trunk), ready to save in the file.</summary>
        public static string CaptureContainers(Transform root, bool log = true)
        {
            var parts = new List<string>();
            try
            {
                int i = 0;
                foreach (Container c in root.GetComponentsInChildren<Container>(true))
                {
                    int idx = i++;
                    if (c == null) continue;
                    if (log) DumpOnce(c);
                    object insp = GetM(c, "m_Inspected", "Inspected", "m_IsInspected");
                    string ser = null;
                    try
                    {
                        MethodInfo m = c.GetType().GetMethod("Serialize", BF, null, Type.EmptyTypes, null);
                        bool off = c.m_DisableSerialization;                     // (a copy's: only the mod saves what is inside)
                        if (off) c.m_DisableSerialization = false;
                        try { if (m != null && m.ReturnType == typeof(string)) ser = (string)m.Invoke(c, null); }
                        finally { if (off) c.m_DisableSerialization = true; }
                    }
                    catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] Container.Serialize failed: " + ex.Message); }
                    int cpBefore = 0, mk = 0;
                    if (ser != null)
                    {
                        // the engine parts of the mod are renamed items (GEAR_..._CP3): the game cannot rebuild them by that name,
                        // so the mod's mark is removed (same as the game's own saves) and the part comes back from the mark inside the data
                        cpBefore = CountOf(ser, PartItems.Suf);
                        mk = CountOf(ser, PartItems.Marker);
                        ser = PartItems.BaseOf(ser);
                    }
                    bool inspected = insp is bool && (bool)insp;
                    parts.Add(idx + "," + (inspected ? "1" : "0") + "," + (ser == null ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(ser))));
                    if (log) MelonLoader.MelonLogger.Msg("[Garage] container #" + idx + " '" + c.name + "': inspected=" + inspected + ", " + (ser == null ? "no data (the game has no Serialize())" : ser.Length + " chars saved") + (log && (cpBefore > 0 || mk > 0) ? "; engine parts inside: names " + cpBefore + ", marks " + mk : ""));
                }
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] could not read the containers: " + ex.Message); }
            return string.Join(";", parts.ToArray());
        }

        /// <summary>
        /// A copy of a vehicle must not bring loot of its own: the model was copied from a vehicle in the world, so its glovebox / trunk
        /// can carry the items the game had put there (or its list of items still to create, or its loot table). They would show up again
        /// even if the player took them from the original (1.8.0 fix). The item objects inside the copy are destroyed and the lists
        /// emptied; the game's own data (restored right after) is the only content.
        /// The game must not save them either: when it loads there is no vehicle yet, and it moved everything that was inside to the region's
        /// lost and found box, once more every time (1.9.1).
        /// </summary>
        public static void EmptyCopy(Transform root)
        {
            int items = 0, lists = 0;
            try
            {
                var kill = new List<GameObject>();
                foreach (GearItem g in root.GetComponentsInChildren<GearItem>(true)) if (g != null && g.transform != root) kill.Add(g.gameObject);
                foreach (GameObject g in kill) { if (g != null) { UnityEngine.Object.DestroyImmediate(g); items++; } }
                foreach (Container c in root.GetComponentsInChildren<Container>(true))
                {
                    if (c == null) continue;
                    foreach (string n in new[] { "m_Items", "m_GearToInstantiate" })
                    {
                        object list = GetM(c, n);
                        if (list == null) continue;
                        try { CallNoArgs(list, "Clear"); lists++; } catch (Exception) { }
                    }
                    SetNull(c, "m_LootTablePrefab");
                    SetNull(c, "m_LootTableData");
                    SetM(c, true, "m_RolledSpawnChance");
                    SetM(c, false, "m_NotPopulated");
                    c.m_DisableSerialization = true;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not empty the copy: " + e.Message); }
            if (items > 0 || lists > 0) MelonLoader.MelonLogger.Msg("[Garage] copy of '" + root.name + "' emptied: " + items + " item(s) of the model removed, " + lists + " container list(s) cleared");
        }

        /// <summary>
        /// The copy starts with everything shut and working. A vehicle goes into the garage with its hood open: its original, hidden after that,
        /// has the game's own opening switched off. Copied like that, the hood said "opening" and never moved (a player's video, 1.8.25),
        /// or it was stuck open. The copy is asleep: the game sets its opening up when it wakes.
        /// </summary>
        static void ShutCopy(Transform root)
        {
            int on = 0, cut = 0; string shut = "";
            try
            {
                foreach (iTween t in root.GetComponentsInChildren<iTween>(true)) if (t != null) { UnityEngine.Object.DestroyImmediate(t); cut++; }      // a movement cut halfway
                foreach (OpenClose o in root.GetComponentsInChildren<OpenClose>(true)) if (o != null && !o.enabled) { o.enabled = true; on++; }
                foreach (iTweenEvent e in root.GetComponentsInChildren<iTweenEvent>(true))
                {
                    Quaternion q;
                    if (e == null || !GameModel.ShutHinge(e.name, out q) || Quaternion.Angle(e.transform.localRotation, q) < 3f) continue;      // (the models differ by less than one degree)
                    e.transform.localRotation = q;
                    shut += (shut.Length > 0 ? ", " : "") + e.name;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not shut the copy of '" + root.name + "': " + e.Message); }
            if (on > 0 || cut > 0 || shut.Length > 0) MelonLoader.MelonLogger.Msg("[Garage] copy of '" + root.name + "': " + cut + " unfinished movement(s) removed, " + on + " opening(s) switched back on, shut: " + (shut.Length > 0 ? shut : "none"));
        }

        public static void MarkAllInspected(Transform root)
        {
            try
            {
                foreach (Container c in root.GetComponentsInChildren<Container>(true))
                {
                    if (c == null) continue;
                    SetM(c, true, "m_Inspected", "Inspected", "m_IsInspected");
                    try { CallNoArgs(c, "MarkAsInspected"); } catch (Exception) { }
                }
            }
            catch (Exception) { }
        }

        static void SetNull(object o, string name)
        {
            try
            {
                Type t = o.GetType();
                PropertyInfo pr = t.GetProperty(name, BF);
                if (pr != null && pr.CanWrite && !pr.PropertyType.IsValueType) { pr.SetValue(o, null, null); return; }
                FieldInfo f = t.GetField(name, BF);
                if (f != null && !f.FieldType.IsValueType) f.SetValue(o, null);
            }
            catch (Exception) { }
        }

        /// <summary>Puts back the contents of the containers (and marks them inspected, so the loot is not rolled again).</summary>
        public static void RestoreContainers(Transform root, string data)
        {
            if (string.IsNullOrEmpty(data)) return;
            try
            {
                var cs = new List<Container>();
                foreach (Container c in root.GetComponentsInChildren<Container>(true)) cs.Add(c);
                foreach (string part in data.Split(';'))
                {
                    string[] q = part.Split(',');
                    if (q.Length != 3) continue;
                    int idx;
                    if (!int.TryParse(q[0], out idx) || idx < 0 || idx >= cs.Count || cs[idx] == null) continue;
                    Container c = cs[idx];
                    bool ok = false;
                    if (q[2].Length > 0)
                    {
                        try
                        {
                            string ser = PartItems.BaseOf(Encoding.UTF8.GetString(Convert.FromBase64String(q[2])));
                            MethodInfo m = null;
                            foreach (MethodInfo mm in c.GetType().GetMethods(BF))
                                if (mm.Name == "Deserialize" && mm.GetParameters().Length == 2 && mm.GetParameters()[0].ParameterType == typeof(string)) { m = mm; break; }
                            if (m != null)
                            {
                                ParameterInfo[] pi = m.GetParameters();
                                MelonLoader.MelonLogger.Msg("[Garage] Deserialize(" + pi[0].ParameterType.Name + " " + pi[0].Name + ", " + pi[1].ParameterType.Name + " " + pi[1].Name + ")");
                                try { CallNoArgs(c, "DestroyAllGear"); } catch (Exception) { }
                                // second parameter: unknown to us (a flag): tried as false, then true
                                foreach (bool flag in new[] { false, true })
                                {
                                    try
                                    {
                                        object second = pi[1].ParameterType == typeof(bool) ? (object)flag : (pi[1].ParameterType.IsValueType ? Activator.CreateInstance(pi[1].ParameterType) : null);
                                        m.Invoke(c, new object[] { ser, second });
                                        ok = true;
                                        break;
                                    }
                                    catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] Deserialize(flag " + flag + ") failed: " + (ex.InnerException != null ? ex.InnerException.Message : ex.Message)); }
                                    if (pi[1].ParameterType != typeof(bool)) break;
                                }
                            }
                            else MelonLoader.MelonLogger.Warning("[Garage] this game has no Container.Deserialize(string, x)");
                        }
                        catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] Container.Deserialize failed: " + (ex.InnerException != null ? ex.InnerException.Message : ex.Message)); }
                    }
                    OwnCar own = q[1] == "0" && ok ? OwnCar.Of(root) : null;
                    if (own != null && own.trailer != null) SetM(c, false, "m_Inspected", "Inspected", "m_IsInspected");        // nobody has searched it yet: its load is still to be found
                    else if (q[1] == "1" || ok) { SetM(c, true, "m_Inspected", "Inspected", "m_IsInspected"); try { CallNoArgs(c, "MarkAsInspected"); } catch (Exception) { } }
                    MelonLoader.MelonLogger.Msg("[Garage] container #" + idx + " '" + c.name + "': " + (ok ? "contents restored" : q[1] == "1" ? "marked inspected (no data to restore)" : "left as is"));
                }
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] could not restore the containers: " + ex.Message); }
        }

        static GameObject container;
        static readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>();

        static void EnsureContainer()
        {
            if (container != null) return;
            container = new GameObject("WV_Garage");
            container.SetActive(false);                       // everything inside stays asleep (no Awake / OnEnable)
            UnityEngine.Object.DontDestroyOnLoad(container);  // and survives the changes of region
        }

        static void StripMod(Transform root)
        {
            var kill = new List<GameObject>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t == root) continue;
                if (t.name.StartsWith("WV_") || t.name.StartsWith("Mod_Pieza_")) kill.Add(t.gameObject);
            }
            foreach (GameObject g in kill) if (g != null) UnityEngine.Object.Destroy(g);
        }

        /// <summary>
        /// The copies must not carry the map icon of the vehicle they were copied from. The game keeps the map icons it has met
        /// (MapDetail) beyond the saved game they belong to, so the copies of one game showed up on the map of another one.
        /// </summary>
        public static void StripMapIcons(GameObject g)
        {
            try
            {
                if (g == null) return;
                int n = 0;
                foreach (MapDetail m in g.GetComponentsInChildren<MapDetail>(true))
                    if (m != null) { UnityEngine.Object.DestroyImmediate(m); n++; }
                if (n > 0) MelonLoader.MelonLogger.Msg("[Garage] '" + g.name + "': " + n + " map icon(s) removed from the copy");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not remove the map icon of '" + (g != null ? g.name : "?") + "': " + e.Message); }
        }

        static bool HasMainBody(Transform r)
        {
            foreach (Renderer x in r.GetComponentsInChildren<Renderer>(true))
                if (x != null && x.gameObject.name.ToLowerInvariant().EndsWith("mainbody")) return true;
            return false;
        }

        /// <summary>Keeps a sleeping copy of this vehicle (model) so it can be built again in any region.</summary>
        /// <param name="pristineBus">only Bus.Prepare passes true: the bus is kept BEFORE the mod cuts its front end and adds its seat</param>
        public static void CacheTemplate(Transform r, bool pristineBus = false)
        {
            try
            {
                if (r == null || OwnCar.Of(r) != null || (Bus.Is(r) && !pristineBus)) return;      // a bus already prepared by the mod is never kept as the model (the mod's own cars are dressed over a sedan: OwnModel)
                if (Bus.Is(r) && !HasMainBody(r)) { MelonLoader.MelonLogger.Msg("[Garage] '" + r.name + "' in '" + r.gameObject.scene.name + "' is a stand-in seen from afar: not kept as the bus model"); return; }
                string fam = Family(r.name);
                GameObject ex;
                if (templates.TryGetValue(fam, out ex) && ex != null) return;
                EnsureContainer();
                GameObject c = UnityEngine.Object.Instantiate(r.gameObject, container.transform);
                c.name = Bus.Is(r) ? fam : r.name.Replace("(Clone)", "");
                StripMod(c.transform);
                StripMapIcons(c);
                EmptyCopy(c.transform);
                ShutCopy(c.transform);
                foreach (ReplaceMaterial m in c.GetComponentsInChildren<ReplaceMaterial>(true)) if (m != null) UnityEngine.Object.DestroyImmediate(m);      // it gave each copy another paint at random (see Repaint)
                if (Bus.Is(r)) { OwnAssets(c); BusCache.Schedule(c); }     // its meshes and textures only exist in the prison scene: they go when it unloads (kept on disk too)
                templates[fam] = c;
                MelonLoader.MelonLogger.Msg("[Garage] model of '" + fam + "' kept to build it in other regions.");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not keep the model of '" + (r != null ? r.name : "?") + "': " + e.Message); }
        }

        /// <summary>
        /// Gives the kept copy its own meshes, materials and textures. The prison bus is only in the Blackrock prison yard, and the game
        /// unloads that scene's assets with it: the copy built in another region came out invisible, without its hood or steering wheel.
        /// </summary>
        static void OwnAssets(GameObject c)
        {
            int meshes = 0, mats = 0, texs = 0;
            var meshCopy = new Dictionary<int, Mesh>();
            var matCopy = new Dictionary<int, Material>();
            var texCopy = new Dictionary<int, Texture>();
            Func<Mesh, Mesh> mesh = m =>
            {
                if (m == null) return null;
                Mesh k;
                if (meshCopy.TryGetValue(m.GetInstanceID(), out k)) return k;
                k = UnityEngine.Object.Instantiate(m);
                k.name = m.name;
                k.hideFlags = HideFlags.DontUnloadUnusedAsset;
                meshCopy[m.GetInstanceID()] = k;
                meshes++;
                return k;
            };
            Func<Texture, Texture> tex = t =>
            {
                Texture2D s = t != null ? t.TryCast<Texture2D>() : null;
                if (s == null) return t;
                Texture k;
                if (texCopy.TryGetValue(s.GetInstanceID(), out k)) return k;
                try
                {
                    // drawn into a render texture: it exists on the GPU at once (a new Texture2D does not yet, and the copy came out black)
                    k = OwnTexture(s);
                    texs++;
                }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] texture '" + s.name + "' not copied: " + e.Message); k = s; }
                texCopy[s.GetInstanceID()] = k;
                return k;
            };
            Func<Material, Material> mat = m =>
            {
                if (m == null) return null;
                Material k;
                if (matCopy.TryGetValue(m.GetInstanceID(), out k)) return k;
                k = new Material(m);
                k.name = m.name;
                k.hideFlags = HideFlags.DontUnloadUnusedAsset;
                foreach (string p in m.GetTexturePropertyNames())
                {
                    Texture t = m.GetTexture(p);
                    if (t != null) k.SetTexture(p, tex(t));
                }
                matCopy[m.GetInstanceID()] = k;
                mats++;
                return k;
            };
            try
            {
                foreach (MeshFilter f in c.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) f.sharedMesh = mesh(f.sharedMesh);
                // the game's collision meshes come pre-cooked and cannot be read: their copies were empty (no collision at all). The
                // object's own visible mesh (readable, already copied) is used instead; without one, the collider goes
                int cols = 0;
                foreach (MeshCollider mc in c.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (mc == null) continue;
                    MeshFilter f = mc.GetComponent<MeshFilter>();
                    Mesh src = f != null && f.sharedMesh != null ? f.sharedMesh : (mc.sharedMesh != null && mc.sharedMesh.isReadable ? mesh(mc.sharedMesh) : null);
                    if (src == null) { UnityEngine.Object.DestroyImmediate(mc); continue; }
                    mc.sharedMesh = null;
                    mc.sharedMesh = src;
                    cols++;
                }
                MelonLoader.MelonLogger.Msg("[Garage] '" + c.name + "': " + cols + " collider(s) on its own meshes");
                int lm = 0;
                foreach (Renderer rd in c.GetComponentsInChildren<Renderer>(true))
                {
                    // baked into the prison yard's lightmap: anywhere else it would read another region's (it came out black)
                    if (rd.lightmapIndex >= 0 && rd.lightmapIndex < 65534) lm++;
                    rd.lightmapIndex = -1;
                    rd.realtimeLightmapIndex = -1;
                    rd.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                    Material[] ms = rd.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = mat(ms[i]);
                    rd.sharedMaterials = ms;
                }
                MelonLoader.MelonLogger.Msg("[Garage] '" + c.name + "': own copies of " + meshes + " mesh(es), " + mats + " material(s), " + texs + " texture(s); " + lm + " renderer(s) taken off the lightmap");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not copy the assets of '" + c.name + "': " + e); }
        }

        /// <summary>A copy of a picture of the game that stays when its region is unloaded.</summary>
        public static RenderTexture OwnTexture(Texture2D s)
        {
            var n = new RenderTexture(s.width, s.height, 0, RenderTextureFormat.ARGB32, s.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            n.useMipMap = s.mipmapCount > 1;
            n.autoGenerateMips = n.useMipMap;
            n.Create();
            Graphics.Blit(s, n);
            // the game streams texture detail by distance: when the bus is kept (on loading the yard) only its blurry levels may be
            // in memory. The full ones are asked for and the copy is drawn again once they are there (TickTextures)
            if (s.streamingMipmaps && s.loadedMipmapLevel > 0) { s.requestedMipmapLevel = 0; redo.Add(new Redo { src = s, dst = n, t0 = Time.realtimeSinceStartup }); }
            n.name = s.name;
            n.wrapMode = s.wrapMode; n.filterMode = s.filterMode; n.anisoLevel = s.anisoLevel;
            n.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return n;
        }

        class Redo { public Texture2D src; public RenderTexture dst; public float t0; }
        static readonly List<Redo> redo = new List<Redo>();
        public static int RedoPending { get { return redo.Count; } }

        /// <summary>The bus model from disk (see BusCache) when the prison yard has not been visited in this game session.</summary>
        static bool busDiskFailed;
        static GameObject BusFromDisk()
        {
            if (busDiskFailed || !BusCache.Exists()) return null;
            EnsureContainer();
            GameObject g = BusCache.Load(container.transform);
            if (g != null) { g.name = BusFamily; templates[BusFamily] = g; }
            else busDiskFailed = true;              // not tried again in this game session
            return g;
        }

        /// <summary>Draws again the kept copies whose source had only its blurry levels loaded, once the full ones arrive (20 s at most).</summary>
        public static void TickTextures()
        {
            if (redo.Count == 0) return;
            for (int i = redo.Count - 1; i >= 0; i--)
            {
                Redo r = redo[i];
                try
                {
                    bool gone = r.src == null || r.dst == null;
                    bool ready = !gone && r.src.loadedMipmapLevel == 0;
                    bool late = Time.realtimeSinceStartup - r.t0 > 20f;
                    if (!gone && !ready && !late) continue;
                    if (!gone)
                    {
                        Graphics.Blit(r.src, r.dst);
                        try { r.src.ClearRequestedMipmapLevel(); } catch (Exception) { }
                        MelonLoader.MelonLogger.Msg("[Garage] texture '" + r.dst.name + "' copied again " + (ready ? "with its full detail" : "(full detail did not arrive: level " + r.src.loadedMipmapLevel + ")"));
                    }
                }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] texture copied again: " + e.Message); }
                redo.RemoveAt(i);
            }
        }

        /// <summary>Log of the colliders of a vehicle built from the garage (the copied bus had none, the user said).</summary>
        public static void LogColliders(Transform r)
        {
            try
            {
                var sb = new StringBuilder("[Garage] colliders of '" + r.name + "':");
                int n = 0;
                foreach (Collider c in r.GetComponentsInChildren<Collider>(true))
                {
                    if (c == null) continue;
                    n++;
                    MeshCollider mc = c.TryCast<MeshCollider>();
                    sb.Append(" | ").Append(c.name).Append(" layer ").Append(c.gameObject.layer).Append(c.enabled && c.gameObject.activeInHierarchy ? "" : " OFF").Append(c.isTrigger ? " trigger" : "");
                    if (mc != null) sb.Append(" mesh ").Append(mc.sharedMesh != null ? mc.sharedMesh.vertexCount + " verts" : "NONE");
                    sb.Append(" size ").Append(c.bounds.size.ToString("F1"));
                }
                MelonLoader.MelonLogger.Msg(sb.Append(" (").Append(n).Append(")").ToString());
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] colliders: " + e.Message); }
        }

        public static bool HasTemplate(string family)
        {
            GameObject g;
            if (templates.TryGetValue(family, out g) && g != null) return true;
            return family == BusFamily && BusFromDisk() != null;
        }

        /// <summary>The model for this family: the one kept, or (if none) one found among the vehicles/models the game has loaded.</summary>
        public static GameObject TemplateFor(string family, Func<VehicleDoor, Transform> rootOf)
        {
            GameObject g;
            if (templates.TryGetValue(family, out g) && g != null) return g;
            if (family == BusFamily) return BusFromDisk();
            OwnCar own = OwnCar.OfFamily(family);
            if (own != null) return OwnModel(own, rootOf);
            if (!TruckLook.Knows(family)) foreach (KeyValuePair<string, GameObject> kv in templates)      // saved by an older version (no variant): any of that model
                if (kv.Value != null && family.IndexOf('_') < 0 && kv.Key.StartsWith(family + "_") && kv.Key.IndexOf("Damaged", StringComparison.Ordinal) < 0) return kv.Value;
            try
            {
                foreach (VehicleDoor d in Resources.FindObjectsOfTypeAll<VehicleDoor>())
                {
                    if (d == null) continue;
                    Transform r = rootOf(d);
                    if (r == null || Family(r.name) != family) continue;
                    CacheTemplate(r);
                    if (templates.TryGetValue(family, out g) && g != null) return g;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] looking for a model of '" + family + "': " + e.Message); }
            return ByName(family);
        }

        static readonly HashSet<string> noLook = new HashSet<string>();

        /// <summary>
        /// The model of a sedan or a truck that the region does not have. All the sedans that are not wrecks are the same one but for their paint
        /// (Repaint): any that was kept will do. A truck gets its own look over any other one (OriginalFrom). If nothing at all was kept, it is
        /// made from the list of its pieces (GameModel): the vehicles stand where they were left in any region.
        /// </summary>
        static GameObject ByName(string family)
        {
            if (OwnCar.CanLend(family))
            {
                foreach (KeyValuePair<string, GameObject> kv in templates) if (kv.Value != null && OwnCar.CanLend(kv.Key)) return kv.Value;
                return Made("CarSedan", family);
            }
            if (!TruckLook.Knows(family) || noLook.Contains(family)) return null;
            GameObject any = null;
            foreach (KeyValuePair<string, GameObject> kv in templates)
            {
                if (kv.Value == null || !TruckLook.Knows(kv.Key)) continue;
                if (TruckLook.LookOf(kv.Key) == TruckLook.LookOf(family)) return kv.Value;
                any = kv.Value;
            }
            if (any == null)
            {
                any = Made("CarTruck", "CarTruck");
                if (any == null || TruckLook.LookOf(family) == "CarTruck") return any;
            }
            GameObject g = OriginalFrom(family, any);
            if (g == null) noLook.Add(family);
            return g;
        }

        static GameObject Made(string what, string family)
        {
            EnsureContainer();
            GameObject g = GameModel.Build(what, "ENCAMPMENT_" + family, container.transform);
            if (g != null) templates[family] = g;
            return g;
        }

        /// <summary>The paints of the game's sedan ("OBJ_CarSedanGreen_A01"): the game chooses one at random for each and remembers it, but only in its own region.</summary>
        static readonly System.Text.RegularExpressions.Regex sedanPaint = new System.Text.RegularExpressions.Regex("^OBJ_CarSedan(Green|Grey|Orange|Purple)?_A01");

        /// <summary>The paint of this vehicle, to give it back wherever it is built. "-": it is not a sedan of the game.</summary>
        public static string PaintOf(Transform r)
        {
            try
            {
                if (r != null && OwnCar.CanLend(Family(r.name)))
                    foreach (Renderer x in r.GetComponentsInChildren<Renderer>(true))
                    {
                        if (x == null || x.name.IndexOf("CarSedanBase", StringComparison.Ordinal) < 0) continue;
                        foreach (Material m in x.sharedMaterials)
                        {
                            var f = m != null ? sedanPaint.Match(m.name) : null;
                            if (f != null && f.Success) return f.Value;
                        }
                    }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] paint of '" + r.name + "': " + e.Message); }
            return "-";
        }

        /// <summary>Gives a sedan just built the paint it had.</summary>
        public static void Repaint(Transform r, string paint)
        {
            if (string.IsNullOrEmpty(paint) || paint == "-") return;
            try
            {
                Material p = TruckLook.GetPaint("!" + paint + ".mat");
                if (p == null) { MelonLoader.MelonLogger.Warning("[Garage] paint not found: " + paint); return; }
                foreach (Renderer x in r.GetComponentsInChildren<Renderer>(true))
                {
                    if (x == null) continue;
                    var ms = x.sharedMaterials;
                    bool any = false;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (ms[i] == null) continue;
                        var f = sedanPaint.Match(ms[i].name);
                        if (f.Success && f.Value != paint) { ms[i] = p; any = true; }
                    }
                    if (any) x.sharedMaterials = ms;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not paint '" + r.name + "' " + paint + ": " + e.Message); }
        }

        /// <summary>The sleeping model of one of the mod's own cars takes the look chosen in the options (the cars built from now on are copies of it).</summary>
        public static void OwnFollow(OwnCar own)
        {
            GameObject g;
            if (templates.TryGetValue(own.family, out g) && g != null) own.Follow(g.transform);
        }

        /// <summary>A car of the mod's own, dressed over a sedan of the game (a kept one, or any the game has loaded; never a wreck). Null if there is none.</summary>
        static GameObject OwnModel(OwnCar own, Func<VehicleDoor, Transform> rootOf)
        {
            if (own.fails >= 3) return null;
            GameObject donor = null;
            foreach (KeyValuePair<string, GameObject> kv in templates) if (kv.Value != null && OwnCar.CanLend(kv.Key)) { donor = kv.Value; break; }
            if (donor == null)
            {
                try
                {
                    foreach (VehicleDoor d in Resources.FindObjectsOfTypeAll<VehicleDoor>())
                    {
                        Transform r = d != null ? rootOf(d) : null;
                        if (r == null || !OwnCar.CanLend(Family(r.name))) continue;
                        CacheTemplate(r);
                        if (templates.TryGetValue(Family(r.name), out donor) && donor != null) break;
                    }
                }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] looking for a sedan for the " + own.name + ": " + e.Message); }
            }
            if (donor == null) donor = ByName("CarSedan");
            if (donor == null) return null;
            EnsureContainer();
            GameObject c = own.Template(donor, container.transform);
            if (c != null) templates[own.family] = c; else own.fails++;
            return c;
        }

        /// <summary>The original model of a truck, built over another truck of the region (see TruckLook) and kept. Null if it could not be done.</summary>
        public static GameObject OriginalFrom(string family, GameObject donor)
        {
            GameObject c = null;
            try
            {
                EnsureContainer();
                c = UnityEngine.Object.Instantiate(donor, container.transform);
                c.name = donor.name;
                StripMapIcons(c);
                if (TruckLook.Apply(c, family))
                {
                    c.name = "ENCAMPMENT_" + family;
                    templates[family] = c;
                    return c;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not build the original look of '" + family + "': " + e); }
            if (c != null) UnityEngine.Object.Destroy(c);
            return null;
        }

        /// <summary>Do both look the same? (numbered copies; all the cars that are not wrecks share model and paint)</summary>
        public static bool SameLook(string a, string b)
        {
            OwnCar oa = OwnCar.OfFamily(a), ob = OwnCar.OfFamily(b);
            if (oa != null || ob != null) return oa == ob;
            if (TruckLook.LookOf(a) == TruckLook.LookOf(b)) return true;
            return a.Contains("Sedan") && b.Contains("Sedan") && !a.Contains("Damaged") && !b.Contains("Damaged");
        }

        /// <summary>
        /// The closest model to use when the vehicle's own one is not loaded (the models only exist inside the regions where the game has
        /// that vehicle, and the copies kept are lost when the game closes). Same kind only (truck for truck, car for car), never a wreck,
        /// and with at least as many containers as it had, so nothing stored in it is lost. Null if there is none.
        /// </summary>
        public static GameObject SubstituteFor(GarageEntry e, Func<VehicleDoor, Transform> rootOf, Func<Transform, int> kindOf)
        {
            string fl = e.family.ToLowerInvariant();
            if (fl.Contains("prisonbus") || OwnCar.OfFamily(fl) != null) return null;          // the bus and the mod's own cars are only ever built as themselves (their model: see TemplateFor)
            int kind = !fl.Contains("truck") && !fl.Contains("pickup") && fl.Contains("car") ? 2 : 1;
            try
            {
                foreach (VehicleDoor d in Resources.FindObjectsOfTypeAll<VehicleDoor>())
                {
                    if (d == null) continue;
                    Transform r = rootOf(d);
                    if (r != null && !HasTemplate(Family(r.name)) && kindOf(r) == kind) CacheTemplate(r);
                }
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] looking for a similar model: " + ex.Message); }
            int need = string.IsNullOrEmpty(e.cont) ? 0 : e.cont.Split(';').Length;
            GameObject best = null;
            int bestScore = -1;
            foreach (KeyValuePair<string, GameObject> kv in templates)
            {
                if (kv.Value == null || kv.Key.IndexOf("damaged", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (Bus.Is(kv.Value.transform) || OwnCar.OfFamily(kv.Key) != null) continue;        // never a truck built as the bus, nor a sedan as one of ours
                if (kindOf(kv.Value.transform) != kind) continue;
                if (kv.Value.GetComponentsInChildren<Container>(true).Length < need) continue;
                int score = 0;                                   // letters the two names share from the start
                while (score < kv.Key.Length && score < e.family.Length && kv.Key[score] == e.family[score]) score++;
                if (score > bestScore) { bestScore = score; best = kv.Value; }
            }
            if (best == null)
            {
                GameObject g = ByName(kind == 2 ? "CarSedan" : "CarTruck");
                if (g != null && g.GetComponentsInChildren<Container>(true).Length >= need) best = g;
            }
            return best;
        }
    }

    public partial class Mod
    {
        // garage menu (F3)
        bool garageMenu;
        int selGarage;
        // confirmation to store a vehicle (from the engine menu)
        bool confirmStore;
        int selConfirm = 1;
        float garageT, garageWorldT;
        readonly Dictionary<string, Transform> live = new Dictionary<string, Transform>();

        static readonly string[] optionsConfirm = { "Sí, guardar el vehículo", "No, cancelar" };

        // ------------------------------------------------------------------ every frame (on foot)

        void GarageTick(float dt)
        {
            garageT += dt;
            garageWorldT -= dt;
            if (garageT > 1.5f * Settings.ScanScale()) { garageT = 0f; SyncLive(false); }
            if (garageWorldT <= 0f) { garageWorldT = 2f * Settings.ScanScale(); PlaceStoredInWorld(); ClearStarts(); }

            if (confirmStore) return;                                   // the confirmation has priority (handled in HandleHood)
            if (CamperBusy)                                             // no vehicles out of the garage inside the motorhome
            {
                if (Keys.Down(Settings.KeyGarage())) Notice(L.T("El garaje no se puede usar adentro de la casa rodante", "The garage cannot be used inside the motorhome"));
                garageMenu = false;
                return;
            }
            if (Keys.Down(Settings.KeyGarage()) && !hoodMenu && (Keys.Held(KeyCode.LeftShift) || Keys.Held(KeyCode.RightShift)))
            {
                garageMenu = false;
                RecoverNearest();           // Shift + garage key: brings the closest moved vehicle in front of the player
                return;
            }
            if (Keys.Down(Settings.KeyGarage()) && !hoodMenu) { garageMenu = !garageMenu; selGarage = 0; return; }
            if (!garageMenu) return;

            List<GarageEntry> items = Stored();
            if (Keys.Down(KeyCode.Backspace)) { garageMenu = false; return; }
            int n = items.Count + 1;                                   // + "close"
            if (Keys.Down(KeyCode.DownArrow)) selGarage = (selGarage + 1) % n;
            if (Keys.Down(KeyCode.UpArrow)) selGarage = (selGarage + n - 1) % n;
            if (selGarage >= n) selGarage = 0;
            if (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))
            {
                if (selGarage >= items.Count) { garageMenu = false; return; }
                if (SpawnFromGarage(items[selGarage])) garageMenu = false;
            }
        }

        /// <summary>What the garage menu lists: only what the player stored, never a vehicle that is standing somewhere (the user's wish).</summary>
        List<GarageEntry> Stored()
        {
            var r = new List<GarageEntry>();
            foreach (GarageEntry e in Garage.All(Persistence.Slot())) if (e.stored && !Unwanted(e)) r.Add(e);
            return r;
        }

        /// <summary>The vehicle of an entry, if it is standing in this region now.</summary>
        Transform Standing(GarageEntry e)
        {
            Transform r;
            return !e.stored && live.TryGetValue(e.id, out r) && r != null ? r : null;
        }

        // ------------------------------------------------------------------ the place where one of the mod's own cars waits

        // the ones just put in the place that the mod chose for them, and since when (real time)
        readonly Dictionary<string, float> startsToSee = new Dictionary<string, float>();

        /// <summary>
        /// The game chooses which houses of a region stand and which are burnt, in every saved game anew: what is free ground in one has a wall in
        /// another. A car that still waits where the mod put it, with something of the region inside it, goes to the closest free place.
        /// </summary>
        void ClearStarts()
        {
            if (startsToSee.Count == 0) return;
            float now = Time.realtimeSinceStartup;
            if (now - lastLoad < 5f) return;                                    // (the region is still choosing)
            foreach (string id in new List<string>(startsToSee.Keys))
            {
                if (now - startsToSee[id] < 3f) continue;
                startsToSee.Remove(id);
                try
                {
                    GarageEntry e = Garage.Find(Persistence.Slot(), id);
                    Transform r = e != null ? Standing(e) : null;
                    Veh v = r != null ? GetVeh(r) : null;
                    if (v == null || v.own == null || !OwnCar.Untouched(e)) continue;
                    Collider c = InsideOf(v);
                    if (c == null) continue;
                    Vector3 from = r.position;
                    bool ok = BringTo(v, from + Vector3.up * 1.7f, Flat(r.forward));
                    LoggerInstance.Msg("[Garage] '" + c.name + "' stands where '" + e.label + "' waits: " + (ok ? "moved from " + from.ToString("F0") + " to " + r.position.ToString("F0") : "no free place around it, it stays"));
                }
                catch (Exception ex) { LoggerInstance.Warning("[Garage] could not look at the place of a vehicle: " + ex.Message); }
            }
        }

        /// <summary>Something of the region (a wall, a tree, a rock: not the ground, nor another vehicle, nor small things) inside the body of one of our cars.</summary>
        Collider InsideOf(Veh v)
        {
            Transform r = v.root;
            float tall = v.own.height;
            var half = new Vector3(v.own.width * 0.42f, Math.Max(0.25f, (tall - 0.60f) * 0.5f), v.own.length * 0.46f);
            foreach (Collider c in Physics.OverlapBox(r.position + r.up * (0.50f + half.y), half, r.rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c == null || c.gameObject.layer == 8 || c.transform.IsChildOf(r) || OnVehicle(c) || c.attachedRigidbody != null) continue;
                Vector3 s = c.bounds.size;
                if (Math.Max(s.x, Math.Max(s.y, s.z)) < 1f) continue;
                Transform pl = GameManager.GetPlayerTransform();
                if (pl != null && c.transform.IsChildOf(pl)) continue;
                return c;
            }
            return null;
        }

        // ------------------------------------------------------------------ store

        /// <summary>Called from the engine menu once confirmed (and, quietly, to carry the vehicle to another region). Returns its garage entry.</summary>
        GarageEntry StoreVehicle(Veh v, bool quiet = false)
        {
            try
            {
                if (v == null || v.root == null) return null;
                if (v.towed != null) Unhitch(v.towed);
                if (v.tug != null) Unhitch(v);
                string slot = Persistence.Slot();
                Transform r = v.root;
                string fam = Garage.Family(r.name);
                Garage.CacheTemplate(r);     // (it is kept already if the vehicle was seen before; otherwise now)

                GarageEntry e = v.gid != null ? Garage.Find(slot, v.gid) : null;
                if (e == null)
                {
                    e = new GarageEntry { slot = slot, id = Guid.NewGuid().ToString("N").Substring(0, 12), family = fam };
                    Garage.Add(e);
                }
                string where = SceneOf(r) ?? Scene();
                e.stored = true;
                e.scene = where;
                e.label = Garage.Display(fam) + " (" + where + ")";
                FillEntry(e, v);
                e.cont = Garage.CaptureContainers(r);
                e.d.isRunning = false;

                // original vehicle of the game: stays hidden in its region, for good
                if (v.gid == null)
                    Persistence.Save(slot, new Data { orig = v.orig, pos = r.position, rot = r.rotation, steering = v.steering, isRunning = false, level = v.level, hour = v.hour, battery = v.battery, batteryCondition = v.batteryCondition, parts = v.parts, fuel = v.fuel, stored = true });

                CamperOnStore(v, e.id);          // its motorhome (if any) goes with it
                if (v.dashboard != null) v.dashboard.Destroy();
                vehs.Remove(r.GetInstanceID());
                camperViews.Remove(r.GetInstanceID());
                live.Remove(e.id);
                hoodMenu = false; hoodVeh = null; confirmStore = false;
                if (v.gid == null) r.gameObject.SetActive(false);
                else UnityEngine.Object.Destroy(r.gameObject);

                if (!quiet) Notice((v.Trailer ? L.T("Tráiler guardado en el garaje (", "Trailer stored in the garage (") : L.T("Vehículo guardado en el garaje (", "Vehicle stored in the garage (")) + Settings.KeyGarage() + ")");
                LoggerInstance.Msg("[Garage] stored '" + e.label + "' (" + e.id + "): fuel " + Mathf.RoundToInt(e.d.fuel * 100f) + " %, battery " + (e.d.battery ? Parts.Pct(e.d.batteryCondition) : "none"));
                return e;
            }
            catch (Exception ex) { LoggerInstance.Warning("[Garage] could not store the vehicle: " + ex); confirmStore = false; return null; }
        }

        static void FillEntry(GarageEntry e, Veh v)
        {
            e.d.pos = v.root != null ? v.root.position : e.d.pos;
            e.d.rot = v.root != null ? v.root.rotation : e.d.rot;
            e.d.steering = v.steering;
            e.d.level = v.level;
            e.d.hour = v.hour;
            e.d.battery = v.battery;
            e.d.batteryCondition = v.batteryCondition;
            e.d.parts = v.parts != null ? (float[])v.parts.Clone() : null;
            e.d.fuel = v.fuel;
            e.d.isRunning = v.isRunning;
            if (e.paint == "" && v.root != null) e.paint = Garage.PaintOf(v.root);
        }

        /// <summary>Updates the garage data of a vehicle that was brought out of the garage (called when the vehicle is saved).</summary>
        void SaveGarageVehicle(Veh v) { SaveGarageVehicle(v, true); }

        /// <summary>containers = false keeps what was read last time from the glovebox / trunk (reading them is the slow part).</summary>
        void SaveGarageVehicle(Veh v, bool containers)
        {
            GarageEntry e = Garage.Find(Persistence.Slot(), v.gid);
            if (e == null) return;
            if (Time.realtimeSinceStartup - e.builtT < 3f) containers = false;     // just rebuilt: the containers may not have settled, what was saved of them stays
            string sc = SceneOf(v.root);
            if (sc == null) return;                                  // its scene is not loaded (region unloading): keep what was saved before
            FillEntry(e, v);
            if (!containers) { e.stored = false; e.scene = sc; return; }
            string cont = Garage.CaptureContainers(v.root, false);
            if (Mathf.Abs((e.cont ?? "").Length - cont.Length) > 60) LoggerInstance.Msg("[Garage] contents of '" + e.label + "' (" + e.id + ") changed: " + (e.cont ?? "").Length + " -> " + cont.Length + " chars");
            e.cont = cont;
            e.stored = false;
            if (e.scene != sc) LoggerInstance.Msg("[Garage] '" + e.label + "' (" + e.id + ") is now in scene '" + sc + "' (was '" + e.scene + "'), active scene '" + Scene() + "'");
            e.scene = sc;
        }

        /// <summary>
        /// The scene the vehicle really lives in (where it was created), not the active scene: when entering a building or changing region
        /// the active scene changes before the old one is gone, and the vehicle would be saved as belonging to the wrong place.
        /// Null if that scene is not loaded (the vehicle is about to disappear with it).
        /// </summary>
        static string SceneOf(Transform r)
        {
            try
            {
                if (r == null) return null;
                UnityEngine.SceneManagement.Scene s = r.gameObject.scene;
                if (!s.IsValid() || !s.isLoaded) return null;
                if (s.name == "DontDestroyOnLoad") return Scene();
                return s.name;
            }
            catch (Exception) { return Scene(); }
        }

        // garage vehicles the player was close to at the last sync
        readonly HashSet<int> nearGarage = new HashSet<int>();

        /// <summary>Everything, containers included (when the game saves).</summary>
        void SyncLive() { SyncLive(true); }

        /// <summary>
        /// Keeps the data of the vehicles brought out of the garage up to date. The glovebox / trunk can only change with the player
        /// next to the vehicle, so they are read again only then (and once more as the player walks away): reading them for every
        /// vehicle every 1.5 s cost a stutter with full trunks.
        /// </summary>
        void SyncLive(bool all)
        {
            Transform pl = all ? null : GameManager.GetPlayerTransform();
            foreach (Veh v in vehs.Values)
            {
                if (v.gid == null || v.root == null) continue;
                bool read = all;
                if (!all)
                {
                    int id = v.root.GetInstanceID();
                    bool near = pl == null || (pl.position - v.root.position).sqrMagnitude < 12f * 12f;
                    read = near || nearGarage.Contains(id);
                    if (near) nearGarage.Add(id); else nearGarage.Remove(id);
                }
                SaveGarageVehicle(v, read);
            }
        }

        // ------------------------------------------------------------------ bring out

        bool SpawnFromGarage(GarageEntry e)
        {
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return false;
            Transform there;
            if (live.TryGetValue(e.id, out there) && there != null)              // never the same vehicle twice
            {
                LoggerInstance.Warning("[Garage] '" + e.label + "' (" + e.id + ") already stands in '" + Scene() + "' at " + there.position.ToString("F1") + ": not built again");
                Notice(L.T("Ese vehículo ya está en esta región", "That vehicle is already in this region"));
                return false;
            }
            Vector3 f = cam.transform.forward; f.y = 0f;
            f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            Vector3 right, p;
            if (!RoomFor(e.family, cam.transform.position, f, out p, out right)) { Notice(L.T("Acá no entra: buscá un lugar más abierto", "It does not fit here: find a more open place")); return false; }
            Transform r = Build(e, p, right);
            if (r == null) return false;
            SettleOnGround(r);
            Veh tv;
            if (vehs.TryGetValue(r.GetInstanceID(), out tv) && tv.Trailer) { StandTrailer(tv); Notice(L.T("Tráiler sacado del garaje", "Trailer taken out of the garage") + RoomWhere()); return true; }
            if (tv != null) StandVehicle(tv);
            Notice(L.T("Vehículo sacado del garaje", "Vehicle taken out of the garage") + RoomWhere());
            return true;
        }

        /// <summary>
        /// Lays a vehicle that was just brought to a place along the ground under its four wheels, as when it is driven: put down level, the
        /// long bus sank its nose in a slope and left its tail in the air. Where one corner is on a rock or a ledge it stays level.
        /// </summary>
        void StandVehicle(Veh v)
        {
            Transform r = v.root;
            bool carWas = Cfg.CarNow, busWas = Cfg.BusNow;
            OwnCar ownWas = Cfg.Own;
            float half, side;
            Cfg.CarNow = v.isCar; Cfg.BusNow = v.isBus; Cfg.Own = v.own;
            half = v.own != null ? v.own.halfBase : Cfg.F(Cfg.Length, Cfg.CarLength) * 0.4f;
            side = Cfg.F(Cfg.Width, Cfg.CarWidth) * 0.5f;
            Cfg.CarNow = carWas; Cfg.BusNow = busWas; Cfg.Own = ownWas;

            Vector3 eye, f = Front(r, r.GetComponentInChildren<VehicleDoor>(true), out eye); f.y = 0f;
            f = f.sqrMagnitude < 0.01f ? Flat(r.forward) : f.normalized;
            Vector3 s = Vector3.Cross(Vector3.up, f), p = r.position, a, b, c, d;
            footTow = r;                                  // its own body does not count as ground
            float top = p.y + (v.isBus ? 1.7f : 1.2f);     // (a low roof beside it is not its ground)
            bool ok = Ground(p + f * half + s * side, p.y, top, out a) & Ground(p + f * half - s * side, p.y, top, out b)
                    & Ground(p - f * half + s * side, p.y, top, out c) & Ground(p - f * half - s * side, p.y, top, out d);
            footTow = null;
            if (!ok) return;
            float pitch = (a.y + b.y - c.y - d.y) * 0.5f / (2f * half), roll = (a.y + c.y - b.y - d.y) * 0.5f / (2f * side), twist = Mathf.Abs(a.y + d.y - b.y - c.y) * 0.5f;
            if (Mathf.Abs(pitch) > 0.45f || Mathf.Abs(roll) > 0.35f || twist > 0.7f) return;
            Vector3 n = Vector3.Cross(b - c, a - d);
            if (n.y < 0f) n = -n;
            p.y = (a.y + b.y + c.y + d.y) * 0.25f + 0.02f - (v.own != null ? v.own.sink : 0f);
            r.SetPositionAndRotation(p, Quaternion.FromToRotation(r.up, n.normalized) * r.rotation);
        }

        // metres from the player, degrees to a side of where they look, 0 = lying across that way or 1 = along it: the best places first
        static List<Vector3> roomSteps;
        static float RoomCost(Vector3 s) { return s.x + Math.Abs(s.y) * 0.07f + s.z * 2f + (s.y < 0f ? 0.01f : 0f); }

        static List<Vector3> RoomSteps()
        {
            if (roomSteps != null) return roomSteps;
            var l = new List<Vector3>();
            foreach (float d in new[] { 6.5f, 8f, 10f, 12.5f, 15f, 18f })
                foreach (float a in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f, 145f, -145f, 180f })
                    for (int along = 0; along < 2; along++) l.Add(new Vector3(d, a, along));
            l.Sort((x, y) => RoomCost(x).CompareTo(RoomCost(y)));
            return roomSteps = l;
        }

        float roomSide;                                // to which side of the player's view the last place found is, in degrees
        Dictionary<string, int> roomWhy;               // what was wrong with the places, when somebody asks
        static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider> roomBuf = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider>(8);

        void NoRoom(string why)
        {
            if (roomWhy == null) return;
            int n; roomWhy.TryGetValue(why, out n); roomWhy[why] = n + 1;
        }

        /// <summary>For the notices: where the vehicle is, when the player is not looking that way.</summary>
        string RoomWhere()
        {
            float a = Math.Abs(roomSide);
            if (a < 60f) return "";
            return a > 125f ? L.T(" (detrás tuyo)", " (behind you)") : roomSide > 0f ? L.T(" (a tu derecha)", " (on your right)") : L.T(" (a tu izquierda)", " (on your left)");
        }

        /// <summary>
        /// Where a vehicle that is brought out fits: right in front of the player, lying across the way they look, or the closest free place
        /// around if a wall, a tree or another vehicle is there. Level ground before a slope, in sight before behind something. False if there is no
        /// place at all: in a narrow clearing the vehicles were left one on top of the other.
        /// </summary>
        bool RoomFor(string family, Vector3 eye, Vector3 f, out Vector3 place, out Vector3 right)
        {
            if (FindRoom(family, eye, f, out place, out right)) return true;
            roomWhy = new Dictionary<string, int>();
            FindRoom(family, eye, f, out place, out right);
            var why = new List<string>();
            foreach (KeyValuePair<string, int> w in roomWhy) why.Add(w.Key + " " + w.Value);
            roomWhy = null;
            LoggerInstance.Msg("[Garage] no room for a " + family + " around " + eye.ToString("F0") + " in '" + Scene() + "': " + string.Join(", ", why.ToArray()));
            return false;
        }

        bool FindRoom(string family, Vector3 eye, Vector3 f, out Vector3 place, out Vector3 right)
        {
            bool bus = family == Garage.BusFamily, any = false;
            var half = new Vector3(bus ? 1.45f : 1.25f, 0.5f, bus ? 6.5f : 3.2f);      // (with some air around it)
            float reach = half.z * 0.75f, wide = half.x * 0.8f, anyCost = 0f;
            place = eye; right = Vector3.right; roomSide = 0f;
            BorderPrepare();
            foreach (Vector3 s in RoomSteps())
            {
                if (any && RoomCost(s) > anyCost + 6f) break;                       // a level place, but too far away
                if (s.z > 0f && s.x < half.z + 2.5f) continue;                      // (along the way: on top of the player)
                Vector3 d = Quaternion.AngleAxis(s.y, Vector3.up) * f, side = s.z > 0f ? d : Vector3.Cross(Vector3.up, d), wing = Vector3.Cross(Vector3.up, side), p = eye + d * s.x;
                RaycastHit hit;
                if (!Physics.Raycast(new Vector3(p.x, eye.y + 3f + s.x * 0.15f, p.z), Vector3.down, out hit, 80f, ~0, QueryTriggerInteraction.Ignore)) { NoRoom("nothing below"); continue; }
                p = hit.point;
                float over = p.y - eye.y + 1.7f, most = 2.2f + (s.x - 6.5f) * 0.2f;
                bool earth = hit.collider != null && (hit.collider.gameObject.layer == 8 || hit.collider.name.StartsWith("Terrain"));
                if (over < -most || over > (earth ? most : 1.2f)) { NoRoom("too high or low"); continue; }
                if (!earth && OnVehicle(hit.collider)) { NoRoom("another vehicle"); continue; }

                // the ground under its four corners: how steep, and whether they stand on the same plane
                float a = 0f, b = 0f, c = 0f, e = 0f;
                bool ok = RoomCorner(p + side * reach + wing * wide, earth, ref a) && RoomCorner(p + side * reach - wing * wide, earth, ref b)
                       && RoomCorner(p - side * reach + wing * wide, earth, ref c) && RoomCorner(p - side * reach - wing * wide, earth, ref e);
                float mid = (a + b + c + e) * 0.25f, pitch = (a + b - c - e) * 0.25f / reach, roll = (a + c - b - e) * 0.25f / wide, twist = Math.Abs(a + e - b - c) * 0.25f, bump = p.y - mid;
                if (!ok || Math.Abs(pitch) > 0.42f || Math.Abs(roll) > 0.33f || twist > 0.35f || bump > 0.5f || bump < -0.9f) { NoRoom("uneven"); continue; }
                if (IceDistance(p.x, p.y + 0.5f, p.z, 9f) < half.z + 1f) { NoRoom("thin ice"); continue; }

                // free of anything higher than what may be under it, along the ground
                Vector3 ahead = side + Vector3.up * pitch, n = Vector3.Cross(ahead, wing + Vector3.up * roll).normalized, at = new Vector3(p.x, mid, p.z) + n * 1.25f;
                Quaternion q = Quaternion.LookRotation(ahead, n);
                if (Physics.CheckBox(at, half, q, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (roomWhy != null)
                    {
                        int k = Physics.OverlapBoxNonAlloc(at, half, roomBuf, q, ~0, QueryTriggerInteraction.Ignore);
                        NoRoom(k > 0 && roomBuf[0] != null ? roomBuf[0].name : "something");
                    }
                    continue;
                }
                bool best = Math.Abs(pitch) < 0.22f && Math.Abs(roll) < 0.2f && twist < 0.2f && Math.Abs(bump) < 0.35f && !Physics.Linecast(eye, at + n * 0.4f, ~0, QueryTriggerInteraction.Ignore);
                if (!best && any) continue;
                place = new Vector3(p.x, p.y + 0.05f, p.z); right = side; roomSide = s.y;
                any = true; anyCost = RoomCost(s);
                if (best) break;
            }
            if (any && roomWhy == null && anyCost > 6.6f)
                LoggerInstance.Msg("[Garage] something in front of the player: the vehicle goes " + (place - eye).magnitude.ToString("0.0") + " m away, " + roomSide.ToString("0") + " degrees to a side");
            return any;
        }

        /// <summary>
        /// The ground under one corner. What lies on it is no ground: the hood of the next vehicle passed for a gentle slope, and the second one that
        /// was brought out to the same spot stood inside the first.
        /// </summary>
        bool RoomCorner(Vector3 at, bool earth, ref float y)
        {
            RaycastHit hit;
            Vector3 from = new Vector3(at.x, at.y + 2.5f, at.z);
            if (!Physics.Raycast(from, Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            y = hit.point.y;
            Collider c = hit.collider;
            if (c == null || c.gameObject.layer == 8) return true;
            if (OnVehicle(c)) return false;
            RaycastHit below;                                                       // (a bridge or a floor is ground, if the middle stands on it too)
            return !earth || !Physics.Raycast(from, Vector3.down, out below, 8f, 1 << 8, QueryTriggerInteraction.Ignore) || y - below.point.y < 0.4f;
        }

        bool OnVehicle(Collider c)
        {
            Transform t = c.transform;
            foreach (Veh v in vehs.Values) if (v.root != null && t.IsChildOf(v.root)) return true;
            return false;
        }

        /// <summary>
        /// Puts a vehicle just brought out on the ground under its whole body: the spot in front of the player was measured with one ray,
        /// which may land on a rock or a bollard (the long bus was left floating). Median of 5 points of its footprint, its own parts ignored.
        /// </summary>
        static void SettleOnGround(Transform r)
        {
            try
            {
                Bounds b = new Bounds(r.position, Vector3.zero);
                bool any = false;
                foreach (Renderer rd in r.GetComponentsInChildren<Renderer>())
                {
                    if (rd == null || !rd.enabled) continue;
                    if (!any) { b = rd.bounds; any = true; } else b.Encapsulate(rd.bounds);
                }
                if (!any) return;
                Transform pl = GameManager.GetPlayerTransform();
                var ys = new List<float>();
                float[] fx = { 0f, 0.35f, -0.35f, 0.35f, -0.35f }, fz = { 0f, 0.35f, 0.35f, -0.35f, -0.35f };
                for (int k = 0; k < 5; k++)
                {
                    Vector3 o = new Vector3(b.center.x + b.extents.x * 2f * fx[k], b.max.y + 2f, b.center.z + b.extents.z * 2f * fz[k]);
                    RaycastHit[] hits = Physics.RaycastAll(o, Vector3.down, b.size.y + 12f, ~0, QueryTriggerInteraction.Ignore);
                    float best = float.MaxValue, y = 0f;
                    foreach (RaycastHit h in hits)
                    {
                        if (h.collider == null) continue;
                        Transform t = h.collider.transform;
                        if (t == r || t.IsChildOf(r) || (pl != null && (t == pl || t.IsChildOf(pl)))) continue;
                        if (h.distance < best) { best = h.distance; y = h.point.y; }
                    }
                    if (best < float.MaxValue) ys.Add(y);
                }
                if (ys.Count < 3) return;
                ys.Sort();
                float g = ys[ys.Count / 2];
                if (Mathf.Abs(g - r.position.y) > 1.5f)
                    MelonLoader.MelonLogger.Msg("[Garage] '" + r.name + "': ground under it " + (g - r.position.y).ToString("+0.00;-0.00") + " m away (a roof, a ledge?): left where it was");
                else if (Mathf.Abs(g - r.position.y) > 0.03f)
                {
                    MelonLoader.MelonLogger.Msg("[Garage] '" + r.name + "' set on the ground: " + (g - r.position.y).ToString("+0.00;-0.00") + " m");
                    OwnCar own = OwnCar.Of(r);
                    r.position = new Vector3(r.position.x, g + 0.02f - (own != null ? own.sink : 0f), r.position.z);
                }
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[Garage] could not set the vehicle on the ground: " + ex.Message); }
        }

        /// <summary>Builds the vehicle from its model and gives it back everything it had. 'frontDir' = where its front should point.</summary>
        Transform Build(GarageEntry e, Vector3 pos, Vector3 frontDir)
        {
            try
            {
                GameObject model = Garage.TemplateFor(e.family, RootOf);
                if (model == null)
                {
                    // its own model is not loaded: the original is built over the closest one. If that fails, the closest one is used as it is
                    // (e.family is kept, so it gets its own look back when possible)
                    model = Garage.SubstituteFor(e, RootOf, KindOf);
                    GameObject original = model != null && !Garage.SameLook(e.family, Garage.Family(model.name)) ? Garage.OriginalFrom(e.family, model) : null;
                    if (original != null) model = original;
                    else if (model != null && !Garage.SameLook(e.family, Garage.Family(model.name)))
                    {
                        LoggerInstance.Msg("[Garage] the model '" + e.family + "' of '" + e.label + "' (" + e.id + ") is not loaded: built with '" + model.name + "'");
                        Notice(L.T("Tu vehículo aparece con otro modelo: el suyo solo existe en su región", "Your vehicle has a different model: its own only exists in its region"));
                    }
                }
                if (model == null)
                {
                    if (e.family == Garage.BusFamily)
                        Notice(L.T("El modelo del bus solo existe en el patio de la prisión de Blackrock: pasá por ahí una vez en esta sesión de juego", "The bus model only exists in the Blackrock prison yard: go there once in this game session"));
                    else
                        Notice(L.T("Falta el modelo: acercate a un vehículo del mismo tipo (", "Model not available: get near a vehicle of the same type (") + Garage.Display(e.family) + ")");
                    return null;
                }
                GameObject go = UnityEngine.Object.Instantiate(model, pos, Quaternion.identity);
                go.name = model.name;                         // keeps the "ENCAMPMENT_..." name the mod relies on
                go.transform.SetParent(null);
                go.SetActive(true);
                Transform r = go.transform;
                Garage.Repaint(r, e.paint);
                if (Bus.Is(r)) { Bus.Prepare(r, true); Garage.LogColliders(r); }    // its seat, its tilting front end (the model is the untouched bus)

                // turn it so its front points where we want
                VehicleDoor d = r.GetComponentInChildren<VehicleDoor>(true);
                Vector3 eye;
                Vector3 front = Front(r, d, out eye); front.y = 0f;
                if (front.sqrMagnitude > 0.01f && frontDir.sqrMagnitude > 0.01f)
                {
                    float ang = Vector3.SignedAngle(front.normalized, frontDir.normalized, Vector3.up);
                    r.rotation = Quaternion.AngleAxis(ang, Vector3.up) * r.rotation;
                }
                r.position = pos;

                Veh v = GetVeh(r);
                v.gid = e.id;
                v.orig = r.position;
                v.isRunning = false;
                v.steering = e.d.steering;
                v.level = e.d.level; v.levelSaved = v.level; v.hour = e.d.hour;
                v.battery = e.d.battery;
                v.batteryCondition = e.d.batteryCondition;
                v.parts = e.d.parts != null ? (float[])e.d.parts.Clone() : v.Trailer ? null : Parts.InitialFor(v);
                v.fuel = e.d.fuel;
                seen.Add(r.GetInstanceID());
                live[e.id] = r;

                if (v.level < 0.999f) Snow.Apply(r, v.level);
                if (Mathf.Abs(v.steering) > 0.5f && !v.Trailer) PrepareBody(v, d);
                Garage.EmptyCopy(r);
                Garage.RestoreContainers(r, e.cont);
                if (!v.Trailer) Garage.MarkAllInspected(r);
                if (v.own != null) v.own.SetRoom(r);
                if (v.Trailer && v.fuel >= OwnCar.LoadWaits)       // it stands in the world for the first time: its load (it goes to its record at once: it is not given twice)
                {
                    v.own.Fill(r);
                    v.fuel = 0f;
                    e.cont = Garage.CaptureContainers(r, false);
                }
                e.builtT = Time.realtimeSinceStartup;

                e.stored = false;
                e.scene = SceneOf(r) ?? Scene();
                FillEntry(e, v);
                LoggerInstance.Msg("[Garage] '" + e.label + "' (" + e.id + ") brought out at " + pos + " in '" + Scene() + "': fuel " + Mathf.RoundToInt(e.d.fuel * 100f) + " %");
                return r;
            }
            catch (Exception ex) { LoggerInstance.Warning("[Garage] could not bring the vehicle out: " + ex); return null; }
        }

        static bool SceneLoaded(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(name)) return false;
                UnityEngine.SceneManagement.Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(name);
                return s.IsValid() && s.isLoaded;
            }
            catch (Exception) { return false; }
        }

        // when the model of a vehicle standing in this region was first missed (real time)
        readonly Dictionary<string, float> missingSince = new Dictionary<string, float>();

        /// <summary>
        /// The vehicle's own model is not loaded. After a few seconds (the region may still be loading) a similar one can be used; if there
        /// is none either, the vehicle goes to the garage with everything it has, instead of being nowhere. True = build it now.
        /// </summary>
        bool BuildWithoutModel(GarageEntry e)
        {
            float now = Time.realtimeSinceStartup, since;
            if (!missingSince.TryGetValue(e.id, out since) || since < lastLoad) { missingSince[e.id] = now; return false; }
            if (now - since < 4f) return false;
            if (Garage.SubstituteFor(e, RootOf, KindOf) != null) { missingSince.Remove(e.id); return true; }
            if (now - since < 25f) return false;
            missingSince.Remove(e.id);
            if (OwnCar.Untouched(e)) return false;             // nobody has found it yet: it is not given away
            e.stored = true;
            LoggerInstance.Warning("[Garage] no model for '" + e.family + "' in '" + e.scene + "': '" + e.label + "' (" + e.id + ") moved to the garage");
            Notice(L.T("Tu vehículo no se pudo armar en esta región: está en el garaje (", "Your vehicle could not be built in this region: it is in the garage (") + Settings.KeyGarage() + ")");
            return false;
        }

        /// <summary>One of the mod's own cars while its option is off: it is nowhere (not in the world, nor in the garage), but nothing of it is lost.</summary>
        static bool Unwanted(GarageEntry e) { OwnCar own = OwnCar.OfFamily(e.family); return own != null && !own.On; }

        float ownTickT;

        /// <summary>
        /// Mod Options: one of the mod's own cars changed. The one in the world takes the chosen look, whatever it is doing; switched off, it leaves
        /// (when nobody is using it) and its place, load, parts and fuel wait in the garage's list for the day it is switched on again.
        /// </summary>
        void OwnTick(float dt)
        {
            ownTickT -= dt;
            if (ownTickT > 0f) return;
            ownTickT = 1f;
            Dashboard.Units();
            foreach (OwnCar own in OwnCar.All)
            {
                int want = own.option();
                if (want != own.shown && ShowOwn(own, want > 0)) own.shown = want;
                if (!own.RoomChanged()) continue;
                foreach (Transform r in live.Values) { Veh v = r != null ? GetVeh(r) : null; if (v != null && v.own == own) own.SetRoom(r); }
            }
        }

        /// <summary>False: it has to leave, but somebody is using it. It is tried again.</summary>
        bool ShowOwn(OwnCar own, bool wanted)
        {
            if (wanted) Garage.OwnFollow(own);
            foreach (GarageEntry e in Garage.All(Persistence.Slot()))
            {
                Transform r;
                if (OwnCar.OfFamily(e.family) != own || !live.TryGetValue(e.id, out r) || r == null) continue;
                if (wanted) { own.Follow(r); continue; }
                Veh v = GetVeh(r);
                if ((driving && current == v) || playerInVehicle || inspecting || job != null) return false;        // in use: later
                if (hoodVeh == v) { hoodMenu = false; hoodVeh = null; confirmStore = false; }
                if (v.towed != null) Unhitch(v.towed);
                if (v.tug != null) Unhitch(v);
                SaveGarageVehicle(v, true);
                if (v.dashboard != null) v.dashboard.Destroy();
                vehs.Remove(r.GetInstanceID());
                live.Remove(e.id);
                UnityEngine.Object.Destroy(r.gameObject);
                LoggerInstance.Msg("[" + own.word + "] switched off: it leaves the world, and will be back at " + e.d.pos + " in '" + e.scene + "'");
            }
            return true;
        }

        string placeScene;                   // the active scene when it was last looked at, and since when (real time)
        float placeSince;

        /// <summary>Vehicles that were left standing in this region reappear (the game does not know them) when the region loads.</summary>
        void PlaceStoredInWorld()
        {
            string sc = Scene();
            float now = Time.realtimeSinceStartup;
            if (sc != placeScene) { placeScene = sc; placeSince = now; }
            // a region is the active scene up to seconds before it has finished loading: vehicles are not built in the middle of that
            if (!toldScenes.Contains(sc) && now - placeSince < 20f) return;
            foreach (OwnCar own in OwnCar.All) own.EnsureIn(Persistence.Slot());
            foreach (GarageEntry e in Garage.All(Persistence.Slot()))
            {
                if (e.stored || Unwanted(e)) continue;
                if (e.scene != sc && !SceneLoaded(e.scene)) continue;
                Transform alive;
                if (live.TryGetValue(e.id, out alive) && alive != null) continue;
                if (!Garage.HasTemplate(e.family) && Garage.TemplateFor(e.family, RootOf) == null && !BuildWithoutModel(e)) continue;   // it will be tried again
                Vector3 p0 = e.d.pos; Quaternion q0 = e.d.rot;
                // same position and rotation as it was left: restored exactly after building it
                Transform r = Build(e, p0, q0 * Vector3.forward);
                if (r != null)
                {
                    r.SetPositionAndRotation(p0, q0); e.d.pos = p0; e.d.rot = q0;
                    if (OwnCar.Untouched(e)) startsToSee[e.id] = Time.realtimeSinceStartup;
                    LoggerInstance.Msg("[Garage] '" + e.label + "' (" + e.id + ") put back in scene '" + e.scene + "' at " + p0 + " (active scene '" + sc + "')");
                }
            }
        }

        // ------------------------------------------------------------------ drawing

        /// <summary>"MountainTownRegion": "Mountain Town", or whatever the game calls it in its language.</summary>
        static string RegionName(string scene)
        {
            try
            {
                string n = InterfaceManager.GetNameForScene(scene);
                if (!string.IsNullOrEmpty(n)) return n;
            }
            catch (Exception) { }
            return scene;
        }

        void DrawGarage(float W, float H)
        {
            float e = Ui.Sc;
            if (confirmStore && hoodVeh != null)
            {
                string name = Garage.Display(Garage.Family(hoodVeh.root != null ? hoodVeh.root.name : ""));
                float[] hh = { 50f * e, 50f * e };
                float hp = 82f * e + hh[0] + hh[1] + 56f * e + 14f * e + 30f * e;
                Rect b = new Rect(W * 0.5f - 270f * e, H * 0.5f - hp * 0.5f, 540f * e, hp);
                Rect u = Ui.Panel(b, hoodVeh.Trailer ? L.T("Guardar tráiler", "Store trailer") : L.T("Guardar vehículo", "Store vehicle"), name + L.T(": desaparece del mundo", ": leaves the world"), Ui.Yellow);
                float y = u.y;
                Ui.Text(new Rect(u.x + 22f * e, y, u.width - 44f * e, 28f * e), (hoodVeh.Trailer ? L.T("Se guarda con su carga. Lo sacás con ", "Its load is kept with it. Take it out with ") : L.T("Se guardan piezas, batería y combustible. Lo sacás con ", "Parts, battery and fuel are kept. Take it out with ")) + Settings.KeyGarage(), 15f, Ui.Gray, TextAnchor.MiddleLeft, false);
                y += 30f * e;
                for (int i = 0; i < 2; i++)
                {
                    Ui.Row(new Rect(u.x, y, u.width, hh[i]), i == 0 ? (hoodVeh.Trailer ? L.T("Sí, guardar el tráiler", "Yes, store the trailer") : L.T("Sí, guardar el vehículo", "Yes, store the vehicle")) : L.T("No, cancelar", "No, cancel"), "", Ui.Gray, i == selConfirm, -1f, Ui.Green);
                    y += hh[i];
                }
                Ui.Footer(b, L.T("Flechas", "Arrows"), L.T("Mover", "Move"), "Enter", L.T("Elegir", "Select"), "Backspace", L.T("Cancelar", "Cancel"));
                return;
            }

            if (!garageMenu) return;
            List<GarageEntry> items = Stored();
            int shown = Mathf.Min(items.Count, 10);
            int first = Mathf.Clamp(selGarage - 9, 0, Mathf.Max(0, items.Count - shown));
            float rowH = 58f * e;
            float hPanel = 82f * e + (shown + 1) * rowH + 56f * e + 14f * e + (items.Count == 0 ? 26f * e : 0f);
            Rect box = new Rect(W * 0.5f - 290f * e, H * 0.5f - hPanel * 0.5f, 580f * e, hPanel);
            string sub = items.Count == 0 ? L.T("No hay vehículos guardados", "No stored vehicles") : items.Count + (items.Count == 1 ? L.T(" vehículo guardado", " stored vehicle") : L.T(" vehículos guardados", " stored vehicles"));
            Rect uu = Ui.Panel(box, L.T("Garaje", "Garage"), sub, Ui.Accent);
            float yy = uu.y;
            for (int i = first; i < first + shown; i++)
            {
                GarageEntry it = items[i];
                float f = it.d.fuel;
                Color cf = f > 0.25f ? Ui.Green : f > 0.1f ? Ui.Yellow : Ui.Red;
                string what = Garage.Display(it.family) + " (" + RegionName(it.scene) + ")";
                if (OwnCar.LitersOf(it.family) <= 0f) Ui.Row(new Rect(uu.x, yy, uu.width, rowH), what, "", Ui.Gray, i == selGarage, -1f, Ui.Green);      // the trailer has no tank
                else Ui.Row(new Rect(uu.x, yy, uu.width, rowH), what, Mathf.RoundToInt(f * OwnCar.LitersOf(it.family)) + " L", cf, i == selGarage, f, cf);
                yy += rowH;
            }
            int below = items.Count - first - shown;
            Ui.Row(new Rect(uu.x, yy, uu.width, rowH), L.T("Cerrar", "Close"), below > 0 ? L.T("más abajo: ", "more below: ") + below : first > 0 ? L.T("más arriba: ", "more above: ") + first : "", Ui.Gray, selGarage >= items.Count, -1f, Ui.Green);
            yy += rowH;
            Ui.Footer(box, L.T("Flechas", "Arrows"), L.T("Mover", "Move"), "Enter", L.T("Sacar", "Take out"), Settings.KeyGarage().ToString(), L.T("Cerrar", "Close"));
        }

        /// <summary>Handles the confirmation keys. Returns true while the confirmation is open.</summary>
        bool HandleConfirmStore()
        {
            if (!confirmStore) return false;
            if (hoodVeh == null || hoodVeh.root == null) { confirmStore = false; return false; }
            if (Keys.Down(KeyCode.Backspace) || Keys.Down(Settings.KeyHood())) { confirmStore = false; return true; }
            if (Keys.Down(KeyCode.DownArrow) || Keys.Down(KeyCode.UpArrow)) selConfirm = 1 - selConfirm;
            if (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))
            {
                if (selConfirm == 0) StoreVehicle(hoodVeh);
                else confirmStore = false;
            }
            return true;
        }
    }
}
