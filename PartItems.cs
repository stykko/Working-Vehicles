using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The engine parts as REAL items of the game's inventory.
    /// The game has no "alternator" or "cylinder head", so each part is a tool item from the game (the first one that exists in
    /// the list) to which the mod gives the part's name and remembers which one it is by its unique identifier (GUID), which the game
    /// saves with the saved game. The part's condition is the item's condition. They can be dropped and picked up like any item.
    /// If any of this fails (there is no base item or no GUID), the mod uses the old "pack" system.
    /// </summary>
    internal static class PartItems
    {
        static readonly string[] pool = { "GEAR_Hammer", "GEAR_Hacksaw", "GEAR_Prybar", "GEAR_Hatchet", "GEAR_SimpleTools", "GEAR_Knife" };
        static int failures;
        /// <summary>If it already failed several times, old parts are not converted automatically (avoids creating and deleting items endlessly).</summary>
        public static bool Blocked { get { return failures >= 2; } }
        static string slotLoaded;
        static readonly Dictionary<string, int> registry = new Dictionary<string, int>();   // GUID -> part type
        static readonly Mesh[,] meshes = new Mesh[Parts.TypeCount, 4];            // by type and wear level (see Hood.LevelOf)
        static readonly Il2CppReferenceArray<Material>[,] mats = new Il2CppReferenceArray<Material>[Parts.TypeCount, 4];
        static float sweepT;

        static string FilePath { get { return Cfg.DataFile("WorkingVehicles_partitems.txt", "CamionetaConducible_piezasitem.txt", 0); } }

        /// <summary>Are inventory items used? (option on and no failures creating them)</summary>
        public static bool Active { get { return Settings.PartsInventory(); } }

        /// <summary>Reads an identifier by reflection from an object, trying several member names (the API changed in game 2.58).</summary>
        static string ReadId(object o, params string[] names)
        {
            if (o == null) return "";
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (string n in names)
            {
                try
                {
                    for (Type t = o.GetType(); t != null; t = t.BaseType)
                    {
                        System.Reflection.MethodInfo m = t.GetMethod(n, F | System.Reflection.BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                        object v = null;
                        if (m != null) v = m.Invoke(o, null);
                        else
                        {
                            System.Reflection.PropertyInfo pi = t.GetProperty(n, F | System.Reflection.BindingFlags.DeclaredOnly);
                            if (pi != null && pi.GetIndexParameters().Length == 0) v = pi.GetValue(o, null);
                            else
                            {
                                System.Reflection.FieldInfo fi = t.GetField(n, F | System.Reflection.BindingFlags.DeclaredOnly);
                                if (fi != null) v = fi.GetValue(o);
                            }
                        }
                        if (v != null)
                        {
                            string str = v.ToString();
                            if (!string.IsNullOrEmpty(str) && str != "0" && !str.StartsWith("0000000000")) return str;
                        }
                    }
                }
                catch (Exception) { }
            }
            return "";
        }

        /// <summary>Asks the game to give the item a unique identifier (trying several ways) and returns it.</summary>
        static string CreateGuid(GearItem g)
        {
            string id = Guid(g);
            if (!string.IsNullOrEmpty(id)) return id;
            GameObject go = g.gameObject;
            try { g.ForceGUIDSetup(); } catch (Exception e) { MelonLoader.MelonLogger.Msg("[Parts] ForceGUIDSetup: " + e.Message); }
            id = Guid(g);
            if (!string.IsNullOrEmpty(id)) return id;
            try
            {
                ObjectGuid og = ObjectGuid.GetObjectGuidFromGO(go);
                if (og == null) { ObjectGuid.MaybeAttachObjectGuidAndRegister(go, go.name); og = ObjectGuid.GetObjectGuidFromGO(go); }
                if (og != null)
                {
                    try { og.MaybeRuntimeRegister(); } catch (Exception e) { MelonLoader.MelonLogger.Msg("[Parts] MaybeRuntimeRegister: " + e.Message); }
                    // Get() and m_Guid were removed in game 2.58: they are looked up by reflection
                    id = ReadId(og, "Get", "m_Guid", "m_RuntimeCachedPdid", "GetPdid", "Pdid", "m_Pdid");
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Msg("[Parts] ObjectGuid: " + e.Message); }
            if (string.IsNullOrEmpty(id)) id = Guid(g);
            if (string.IsNullOrEmpty(id)) id = ReadId(g, "m_RuntimeCachedPdid", "GetPdid", "Pdid", "m_Pdid", "m_Guid");
            return id ?? "";
        }

        static string Guid(GearItem g)
        {
            if (g == null) return "";
            string id = "";
            try { id = ObjectGuid.GetGuidFromGameObject(g.gameObject); }
            catch (Exception) { }
            if (string.IsNullOrEmpty(id)) id = ReadId(g, "m_RuntimeCachedPdid", "GetPdid", "Pdid", "m_Pdid");
            return id ?? "";
        }

        // ------------------------------------------------------------------ per-game registry

        public static void Ensure(string slot)
        {
            if (slotLoaded == slot) return;
            slotLoaded = slot;
            registry.Clear();
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    string[] p = line.Split('|');
                    if (p.Length != 3 || p[0] != slot) continue;
                    int type;
                    if (int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out type) && type >= 0 && type < Parts.TypeCount)
                        registry[p[1]] = type;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] could not read the registry: " + e.Message); }
            MelonLoader.MelonLogger.Msg("[Parts] parts registered in this saved game: " + registry.Count);
        }

        static void SaveRegistry()
        {
            try
            {
                var lines = new List<string>();
                if (File.Exists(FilePath))
                    foreach (string l in File.ReadAllLines(FilePath))
                    {
                        string[] p = l.Split('|');
                        if (p.Length == 3 && (p[0] != slotLoaded || registry.Count == 0)) lines.Add(l);   // an empty registry never wipes what was saved
                    }
                foreach (KeyValuePair<string, int> kv in registry) lines.Add(slotLoaded + "|" + kv.Key + "|" + kv.Value);
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] could not save the registry: " + e.Message); }
        }

        // ------------------------------------------------------------------ inventory

        // The name, description and icon are changed with patches (see Patches), there is no need to touch the item.
        static void NameItem(GearItem g, int type) { }

        static readonly Dictionary<int, int> perInstance = new Dictionary<int, int>();   // live item -> type
        public const string Marker = "WV_PART:";
        /// <summary>Old marker (Spanish), still read so parts already stored in saved games are recovered.</summary>
        public const string OldMarker = "CAMIONETA_PIEZA:";

        public const string Suf = "_CP";

        /// <summary>Name of the base item without the part mark (so the game recognizes it when saving / creating).</summary>
        public static string BaseOf(string n)
        {
            if (string.IsNullOrEmpty(n)) return n;
            return System.Text.RegularExpressions.Regex.Replace(n, Suf + "[0-9]+", "");
        }

        /// <summary>The part number written after the mark in an item name (two digits since 1.5.0), -1 if none.</summary>
        static int TypeInName(string n)
        {
            int ip = n.IndexOf(Suf, StringComparison.Ordinal);
            if (ip < 0) return -1;
            int a = ip + Suf.Length, b = a;
            while (b < n.Length && b - a < 2 && char.IsDigit(n[b])) b++;
            int t;
            if (b == a || !int.TryParse(n.Substring(a, b - a), NumberStyles.Integer, CultureInfo.InvariantCulture, out t)) return -1;
            return t >= 0 && t < Parts.TypeCount ? t : -1;
        }

        /// <summary>Gives the item the part's own name (e.g. GEAR_Knife_CP5) so the game doesn't mix it up with real knives, hammers, etc.</summary>
        static void Rename(GearItem g, int type)
        {
            try
            {
                string n = g.gameObject.name;
                string fresh = BaseOf(n) + Suf + type.ToString(CultureInfo.InvariantCulture);
                if (n != fresh) g.gameObject.name = fresh;
            }
            catch (Exception) { }
        }

        /// <summary>The inventory remembers each item's name in its own list: it is updated so it matches.</summary>
        static void FixList()
        {
            try
            {
                Inventory inv = GameManager.GetInventoryComponent();
                if (inv == null) return;
                var items = inv.m_Items;
                if (items == null) return;
                for (int i = 0; i < items.Count; i++)
                {
                    GearItemObject w = items[i];
                    if (w == null) continue;
                    GearItem gi = w.m_GearItem;
                    int t;
                    if (gi == null || !IsPart(gi, out t)) continue;
                    string n = gi.gameObject.name;
                    if (w.m_GearItemName != n) w.m_GearItemName = n;
                }
            }
            catch (Exception) { }
        }

        static bool IsBase(string n)
        {
            foreach (string p in pool) if (n.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Is this item an engine part? Returns its type.</summary>
        public static bool IsPart(GearItem g, out int type)
        {
            type = -1;
            try
            {
                if (g == null) return false;
                GameObject go = g.gameObject;
                if (go == null) return false;
                int id = go.GetInstanceID();
                if (perInstance.TryGetValue(id, out type)) return true;
                int tn = TypeInName(go.name);
                if (tn >= 0) { type = tn; perInstance[id] = tn; return true; }
                type = -1;
                if (registry.Count == 0 || !IsBase(go.name)) return false;
                if (registry.TryGetValue(Guid(g), out type)) { perInstance[id] = type; return true; }
                type = -1;
                return false;
            }
            catch (Exception) { type = -1; return false; }
        }

        /// <summary>Called when saving: leaves the part's mark inside the data the game saves for the item.</summary>
        public static void OnSave(GearItem g, GearItemSaveDataProxy proxy)
        {
            int t;
            if (proxy == null || !IsPart(g, out t)) return;
            proxy.m_StackableItemSerialized = Marker + t.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Called when loading an item from the saved game: if it carries the mark, it becomes the part again.</summary>
        public static void OnLoad(GearItem g, GearItemSaveDataProxy proxy)
        {
            try
            {
                if (g == null || proxy == null) return;
                string m = proxy.m_StackableItemSerialized;
                if (string.IsNullOrEmpty(m)) return;
                string mk = m.StartsWith(Marker, StringComparison.Ordinal) ? Marker : (m.StartsWith(OldMarker, StringComparison.Ordinal) ? OldMarker : null);
                if (mk == null) return;
                int t;
                if (!int.TryParse(m.Substring(mk.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out t) || t < 0 || t >= Parts.TypeCount) return;
                perInstance[g.gameObject.GetInstanceID()] = t;
                Rename(g, t);
                Model(g, t);
                MelonLoader.MelonLogger.Msg("[Parts] part recovered on load: " + Parts.Names[t]);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] on load: " + e.Message); }
        }

        static readonly Texture2D[] icons = new Texture2D[Parts.TypeCount];
        static readonly bool[] iconTried = new bool[Parts.TypeCount];

        /// <summary>The icon if it was already taken (never renders: safe to call while drawing the screens).</summary>
        public static Texture2D CachedIcon(int type) { return type >= 0 && type < Parts.TypeCount ? icons[type] : null; }

        static readonly Texture2D[] panelIcons = new Texture2D[Parts.TypeCount];

        /// <summary>
        /// The picture for the engine screens: the model's picture turned into a light grey drawing with its shading, like the
        /// drawn icons of the other parts (the black belts and dark castings are invisible on the dark panel otherwise).
        /// </summary>
        public static Texture2D PanelIcon(int type)
        {
            if (type < 0 || type >= Parts.TypeCount) return null;
            if (panelIcons[type] != null) return panelIcons[type];
            Texture2D src = icons[type];
            if (src == null) return null;
            try
            {
                var px = src.GetPixels32();
                int n = px.Length;
                for (int i = 0; i < n; i++)
                {
                    Color32 c = px[i];
                    if (c.a == 0) continue;
                    float lum = (0.30f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * (0.50f + 0.45f * Mathf.Pow(lum, 0.55f))), 0, 255);
                    px[i] = new Color32(v, v, v, c.a);
                }
                var t = new Texture2D(src.width, src.height, TextureFormat.ARGB32, false);
                t.SetPixels32(px);
                t.Apply();
                t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                panelIcons[type] = t;
            }
            catch (Exception) { panelIcons[type] = src; }
            return panelIcons[type];
        }

        /// <summary>The part's inventory icon: a picture of its 3D model, taken once.</summary>
        public static Texture2D Icon(int type)
        {
            if (icons[type] != null) return icons[type];
            if (iconTried[type]) return null;
            iconTried[type] = true;
            GameObject model = null, camGO = null, l1 = null, l2 = null;
            RenderTexture rt = null;
            try
            {
                model = Hood.CreateObject(type);
                model.transform.position = new Vector3(type * 200f, -3000f - type * 200f, 0f);
                model.transform.rotation = Quaternion.Euler(24f, -38f, 0f);
                Bounds b = new Bounds(model.transform.position, Vector3.zero);
                bool first = true;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                camGO = new GameObject("WV_IconCam");
                Camera cam = camGO.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(0.05f, b.extents.magnitude * 0.95f);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 20f;
                cam.transform.position = b.center + new Vector3(0f, 0f, -5f);
                cam.transform.rotation = Quaternion.identity;
                l1 = new GameObject("IconoLuz1");
                Light a = l1.AddComponent<Light>();
                a.type = LightType.Directional; a.intensity = 1.1f; a.color = Color.white;
                l1.transform.position = b.center;
                l1.transform.rotation = Quaternion.Euler(40f, -25f, 0f);
                l2 = new GameObject("IconoLuz2");
                Light c = l2.AddComponent<Light>();
                c.type = LightType.Directional; c.intensity = 0.55f; c.color = new Color(0.85f, 0.9f, 1f);
                l2.transform.position = b.center;
                l2.transform.rotation = Quaternion.Euler(-20f, 150f, 0f);

                rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(256, 256, TextureFormat.ARGB32, false);
                tex.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                cam.targetTexture = null;
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                icons[type] = tex;
                MelonLoader.MelonLogger.Msg("[Parts] icon of '" + Parts.Names[type] + "' generated");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] could not generate the icon: " + e.Message); }
            finally
            {
                try { if (rt != null) RenderTexture.ReleaseTemporary(rt); } catch (Exception) { }
                // DestroyImmediate: with Destroy the model stayed alive until the end of the frame and showed up in the next part's picture (the icons looked overlapped)
                if (camGO != null) UnityEngine.Object.DestroyImmediate(camGO);
                if (l1 != null) UnityEngine.Object.DestroyImmediate(l1);
                if (l2 != null) UnityEngine.Object.DestroyImmediate(l2);
                if (model != null) UnityEngine.Object.DestroyImmediate(model);
            }
            return icons[type];
        }

        /// <summary>Name of the game object that acts as the part's body (to show it in the menu).</summary>
        public static string ObjectBase(int type) { return pool[type % pool.Length].Replace("GEAR_", ""); }

        /// <summary>Engine parts in the inventory, of that type (-1 = all).</summary>
        static List<GearItem> FromInventory(int type)
        {
            var res = new List<GearItem>();
            Inventory inv = GameManager.GetInventoryComponent();
            if (inv == null) return res;
            var items = inv.m_Items;
            if (items == null) return res;
            for (int i = 0; i < items.Count; i++)
            {
                GearItemObject w = items[i];
                if (w == null) continue;
                GearItem g = w.m_GearItem;
                int t;
                if (g != null && IsPart(g, out t) && (type < 0 || t == type)) res.Add(g);
            }
            return res;
        }

        public static int HowMany(int type)
        {
            try { return Active ? FromInventory(type).Count : 0; }
            catch (Exception) { return 0; }
        }

        public static int Total()
        {
            try { return Active ? FromInventory(-1).Count : 0; }
            catch (Exception) { return 0; }
        }

        /// <summary>Takes the part of that type with the best condition out of the inventory and returns its condition (-1 if there is none).</summary>
        public static float Take(int type)
        {
            try
            {
                Ensure(Persistence.Slot());
                GearItem best = null;
                foreach (GearItem g in FromInventory(type))
                    if (best == null || g.GetNormalizedCondition() > best.GetNormalizedCondition()) best = g;
                if (best == null) return -1f;
                float c = Mathf.Clamp01(best.GetNormalizedCondition());
                string guid = Guid(best);
                Inventory inv = GameManager.GetInventoryComponent();
                inv.DestroyGear(best);
                registry.Remove(guid);
                perInstance.Remove(best.gameObject.GetInstanceID());
                SaveRegistry();
                return c;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] could not take the part out of the inventory: " + e.Message); return -1f; }
        }

        /// <summary>Creates the part as an inventory item. false if it couldn't be done (then the old pack is used).</summary>
        public static bool Give(int type, float condition)
        {
            GearItem g = null;
            GearItem installed = null;
            try
            {
                if (!Active) return false;
                Ensure(Persistence.Slot());
                PlayerManager pm = GameManager.GetPlayerManagerComponent();
                if (pm == null) return false;
                string used = null;
                for (int k = 0; k < pool.Length && g == null; k++)
                {
                    string n = pool[(type + k) % pool.Length];
                    try { g = GearItem.InstantiateGearItem(n); }
                    catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] could not create '" + n + "': " + e.Message); }
                    if (g != null) used = n;
                }
                if (g == null)
                {
                    MelonLoader.MelonLogger.Warning("[Parts] no base item could be created.");
                    return false;
                }
                Rename(g, type);
                try { g.SetNormalizedHP(Mathf.Clamp(condition, Parts.Floor, 1f), false); } catch (Exception) { }
                installed = pm.AddItemToPlayerInventory(g, false, true);
                if (installed == null) installed = g;
                string guid = CreateGuid(installed);
                if (string.IsNullOrEmpty(guid))
                {
                    MelonLoader.MelonLogger.Warning("[Parts] the game gave no identifier to '" + used + "' (item " + installed.gameObject.name + ").");
                    try { GameManager.GetInventoryComponent().DestroyGear(installed); } catch (Exception) { }
                    failures++;
                    return false;
                }
                failures = 0;
                registry[guid] = type;
                perInstance[installed.gameObject.GetInstanceID()] = type;
                Rename(installed, type);
                FixList();
                SaveRegistry();
                NameItem(installed, type);
                Model(installed, type);
                MelonLoader.MelonLogger.Msg("[Parts] " + Parts.Names[type] + " created on '" + used + "' (id " + guid + ")");
                return true;
            }
            catch (Exception e)
            {
                MelonLoader.MelonLogger.Warning("[Parts] could not create the part: " + e.Message);
                // do not leave an unregistered copy in the inventory (it was duplicating endlessly)
                try { GearItem x = installed ?? g; if (x != null) GameManager.GetInventoryComponent().DestroyGear(x); } catch (Exception) { }
                failures++;
                return false;
            }
        }

        static readonly Dictionary<string, Mesh> locals = new Dictionary<string, Mesh>();
        static readonly int[] notices = new int[Parts.TypeCount];

        /// <summary>The part's mesh expressed in the space of each of the item's MeshFilters (so it doesn't end up small/rotated if the base item has its own scale or rotation).</summary>
        static Mesh MeshFor(int type, int level, MeshFilter mf, GearItem g)
        {
            // the base item can have its own scale (hammer 0.27, knife 1.2...): it is compensated so the part comes out at its real size
            float rs = g.transform.lossyScale.x;
            if (rs < 0.01f) return null;
            rs = Mathf.Max(0.05f, Mathf.Round(rs * 20f) / 20f);   // in steps: while the game scales the item up/down, meshes are reused
            float insp = 1f;
            float f = Settings.SizeParts() / rs * insp;
            Matrix4x4 rel = mf.transform.worldToLocalMatrix * g.transform.localToWorldMatrix;
            if (rel.GetColumn(0).magnitude < 1e-6f || rel.GetColumn(1).magnitude < 1e-6f || rel.GetColumn(2).magnitude < 1e-6f) return null;
            string cacheKey = type + "L" + level + "|" + Mathf.Round(f * 1000f).ToString(CultureInfo.InvariantCulture) + "|";
            for (int i = 0; i < 16; i++) cacheKey += Mathf.Round(rel[i] * 1000f).ToString(CultureInfo.InvariantCulture) + ",";
            Mesh m;
            if (locals.TryGetValue(cacheKey, out m) && m != null) return m;
            if (locals.Count > 300) locals.Clear();
            Mesh src = meshes[type, level];
            m = new Mesh();
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            Vector3[] v = src.vertices;
            Vector3[] nr = src.normals;
            Matrix4x4 nm = rel.inverse.transpose;
            for (int i = 0; i < v.Length; i++) v[i] = rel.MultiplyPoint3x4(v[i] * f);
            for (int i = 0; i < nr.Length; i++) nr[i] = nm.MultiplyVector(nr[i]).normalized;
            m.vertices = v;
            m.normals = nr;
            m.uv = src.uv;
            m.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++) m.SetTriangles(src.GetTriangles(s), s);
            m.RecalculateBounds();
            m.name = "WV_Part" + type;
            locals[cacheKey] = m;
            return m;
        }

        static string V3(Vector3 v) { return "(" + v.x.ToString("F3", CultureInfo.InvariantCulture) + ", " + v.y.ToString("F3", CultureInfo.InvariantCulture) + ", " + v.z.ToString("F3", CultureInfo.InvariantCulture) + ")"; }
        static int noticesGen;
        static void Notice(string t) { if (noticesGen++ < 12) MelonLoader.MelonLogger.Msg("[Parts] " + t); }

        /// <summary>Does this model hang from another game object (another GearItem) that is inside this one?</summary>
        static bool OfOtherObject(Transform t, Transform root)
        {
            try
            {
                while (t != null && t.Pointer != root.Pointer)
                {
                    if (t.GetComponent<GearItem>() != null) return true;
                    t = t.parent;
                }
            }
            catch (Exception) { }
            return false;
        }

        /// <summary>Changes the item's 3D model to the part's (the game item stays the same).</summary>
        public static void Model(GearItem g, int type)
        {
            Repair.Prepare(g, type);
            try
            {
                int level = Hood.LevelOf(Mathf.Clamp01(g.GetNormalizedCondition()));
                if (meshes[type, level] != null && Near(g)) return;      // the model is not touched while inspecting
                if (meshes[type, level] == null)
                {
                    Mesh m; Material[] ms;
                    Hood.BuildMesh(type, level, out m, out ms);
                    var arr = new Il2CppReferenceArray<Material>(ms.Length);
                    for (int i = 0; i < ms.Length; i++) arr[i] = ms[i];
                    meshes[type, level] = m;
                    mats[type, level] = arr;
                }
                var filters = g.GetComponentsInChildren<MeshFilter>(true);
                if (filters.Length == 0) Notice("'" + g.gameObject.name + "' has no MeshFilter (another kind of model?): renderers = " + g.GetComponentsInChildren<Renderer>(true).Length);
                foreach (MeshFilter mf in filters)
                {
                    MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null) { Notice("'" + mf.name + "' has no MeshRenderer"); continue; }
                    // only the models of THIS item (not those of another item hanging from it)
                    if (OfOtherObject(mf.transform, g.transform)) { Notice("model of '" + mf.name + "' ignored: it hangs from another object"); continue; }
                    Mesh fresh = MeshFor(type, level, mf, g);
                    if (fresh == null) { Notice("could not compute the mesh for " + g.gameObject.name + "' (object scale " + V3(g.transform.lossyScale) + ")"); continue; }
                    live[g.gameObject.GetInstanceID()] = g;
                    types[g.gameObject.GetInstanceID()] = type;
                    if (mf.sharedMesh != null && mf.sharedMesh.Pointer == fresh.Pointer) continue;
                    mf.sharedMesh = fresh;
                    mr.sharedMaterials = mats[type, level];
                    if (notices[type] < 3)
                    {
                        notices[type]++;
                        Vector3 e = mr.bounds.size;
                        MelonLoader.MelonLogger.Msg("[Parts] model of '" + Parts.Names[type] + "' placed on " + g.gameObject.name + ": object scale " + V3(g.transform.lossyScale) + ", mesh scale " + V3(mf.transform.lossyScale) + ", visible size " + V3(e));
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Parts] could not change the model: " + e.Message); }
        }

        /// <summary>A complete set of new parts (70-100 %).</summary>
        public static int Generate(int kind)
        {
            int n = 0;
            for (int i = 0; i < Parts.CountFor(kind == Parts.Diesel); i++)
                if (Give(Parts.TypeOf(i, kind), 0.7f + UnityEngine.Random.value * 0.3f)) n++;
            return n;
        }

        /// <summary>Is the part right up against the camera (the game brings it close like that to inspect it or hold it in hand)?</summary>
        static bool Near(GearItem g)
        {
            try
            {
                if (g == null) return false;
                if (examined != IntPtr.Zero && g.Pointer == examined) return true;
                PlayerManager pm = GameManager.GetPlayerManagerComponent();
                if (pm == null) return false;
                GearItem insp = pm.GearItemBeingInspected();
                return insp != null && insp.Pointer == g.Pointer;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Called by the game when it places / updates the item on the inspection screen: shrinks the part so it fits comfortably on screen.</summary>
        public static void FitInspection(PlayerManager pm)
        {
            try
            {
                if (!Active || pm == null) return;
                FitGear(pm.GearItemBeingInspected());
            }
            catch (Exception) { }
        }

        static Panel_Inventory_Examine examine;
        static bool examineSearched;
        public static void ResetExamine() { examine = null; examineSearched = false; }
        static IntPtr examined, examinedLast;          // the part on that screen, now and a moment ago

        /// <summary>
        /// The inventory's examine / repair screen also shows the part in inspection space, but it doesn't go through PlayerManager: the panel
        /// is checked directly. There the game holds things 0.4 m from the camera, so at their real size the parts covered the texts: all
        /// of them are shown as big as the game's own things (a pot).
        /// </summary>
        static void FitExamine()
        {
            examinedLast = examined;
            examined = IntPtr.Zero;
            try
            {
                if (!Active) return;
                if (examine == null)
                {
                    // FindObjectOfType doesn't find inactive objects and returned null every frame (very heavy): it is searched only once, including inactive ones
                    if (examineSearched) return;
                    examineSearched = true;
                    var all = Resources.FindObjectsOfTypeAll<Panel_Inventory_Examine>();
                    if (all != null && all.Length > 0) examine = all[0];
                    if (examine == null) return;
                }
                GearItem g = examine.m_GearItem;
                if (g == null || !examine.gameObject.activeInHierarchy) return;
                Camera cam = GameManager.GetMainCamera();
                if (cam == null) return;
                float far = (cam.transform.position - g.transform.position).magnitude, ext = 0f;
                int type;
                if (far > 1.2f || !IsPart(g, out type)) return;     // (the part is not on the examine screen)
                examined = g.Pointer;
                foreach (Renderer rd in g.GetComponentsInChildren<Renderer>(false))
                {
                    if (rd == null || !rd.enabled) continue;
                    Vector3 s = rd.bounds.size;
                    ext = Math.Max(ext, Math.Max(s.x, Math.Max(s.y, s.z)));
                }
                float target = Settings.SizeInspection() * 0.68f * Math.Max(0.25f, Math.Min(0.6f, far));
                if (ext < 0.001f || (examined == examinedLast && Math.Abs(ext / target - 1f) < 0.35f)) return;       // (once: how big it looks changes if it turns)
                g.transform.localScale = g.transform.localScale * (target / ext);
            }
            catch (Exception) { examine = null; examineSearched = false; }
        }

        static void FitGear(GearItem g)
        {
            try
            {
                if (g == null) return;
                int type;
                if (!IsPart(g, out type)) return;
                float ext = 0f;
                bool first = true;
                Bounds b = new Bounds();
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled) continue;
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                if (first) return;
                ext = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (ext < 0.001f) return;
                float target = Settings.SizeInspection() * 0.75f;      // maximum size (in meters) seen when inspecting it
                if (ext <= target * 1.02f) return;
                float k = target / ext;
                g.transform.localScale = g.transform.localScale * k;
                if (inspNotices++ < 6) MelonLoader.MelonLogger.Msg("[Parts] inspection of '" + Parts.Names[type] + "': size " + ext.ToString("F2", CultureInfo.InvariantCulture) + " m -> " + target.ToString("F2", CultureInfo.InvariantCulture) + " m");
            }
            catch (Exception) { }
        }
        static int inspNotices;

        static readonly Dictionary<int, bool> nearLast = new Dictionary<int, bool>();
        static readonly Dictionary<int, GearItem> live = new Dictionary<int, GearItem>();
        static readonly Dictionary<int, int> types = new Dictionary<int, int>();
        static readonly Dictionary<int, float> scLast = new Dictionary<int, float>();

        /// <summary>Every frame: if the game changed a part's scale (when grabbing / inspecting / dropping it), the model is adjusted right away.</summary>
        static void Fast()
        {
            FitExamine();
            if (live.Count == 0) return;
            fastList.Clear();
            foreach (KeyValuePair<int, GearItem> kv0 in live) fastList.Add(kv0);       // reused list: nothing is allocated every frame
            foreach (KeyValuePair<int, GearItem> kv in fastList)
            {
                try
                {
                    GearItem g = kv.Value;
                    if (g == null || g.gameObject == null) { live.Remove(kv.Key); types.Remove(kv.Key); scLast.Remove(kv.Key); nearLast.Remove(kv.Key); continue; }
                    float rs = Mathf.Round(g.transform.lossyScale.x * 20f) / 20f;
                    float before; bool near = Near(g), cBefore;
                    bool sameSc = scLast.TryGetValue(kv.Key, out before) && Mathf.Abs(before - rs) < 0.001f;
                    bool sameNear = nearLast.TryGetValue(kv.Key, out cBefore) && cBefore == near;
                    if (sameSc && sameNear) continue;
                    scLast[kv.Key] = rs;
                    nearLast[kv.Key] = near;
                    int t;
                    if (types.TryGetValue(kv.Key, out t)) Model(g, t);
                }
                catch (Exception) { live.Remove(kv.Key); }
            }
        }

        static readonly List<KeyValuePair<int, GearItem>> fastList = new List<KeyValuePair<int, GearItem>>();
        static int lastCount = -1;

        // the search through every item of the game, done a slice per frame
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<GearItem> fullList;
        static int fullIdx, fullFound;
        static bool fullRenamed;
        static float fullT = 5f;
        static float sizeSeen = -1f;
        const int FullPerFrame = 150;
        static readonly Dictionary<int, int> levelLast = new Dictionary<int, int>();
        static readonly HashSet<int> plain = new HashSet<int>();     // items already seen that can never be a part (other kinds of item)

        /// <summary>A scene was loaded: the whole search runs again soon (the parts lying in that scene get their model).</summary>
        public static void SceneLoaded() { if (fullT > 5f) fullT = 5f; }

        /// <summary>
        /// Every so often it looks for the parts and puts the model on them, because the game doesn't save those changes. The inventory
        /// is checked every few seconds (cheap); the search through every item of the game (the heaviest thing the mod did, a stutter
        /// every 3 s) now runs only after a scene loads and then about once a minute, spread over several frames.
        /// </summary>
        public static void Sweep(float dt)
        {
            Fast();
            if (!Active) { fullList = null; return; }
            try
            {
                float size = Settings.SizeParts();
                if (size != sizeSeen)                                       // the option was changed: the parts lying around follow at once
                {
                    if (sizeSeen > 0f) { levelLast.Clear(); fullT = 0f; sweepT = 0f; }
                    sizeSeen = size;
                }
                if (fullList != null) StepFull();
                sweepT -= dt;
                if (sweepT <= 0f)
                {
                    sweepT = 3f * Settings.ScanScale();
                    SweepInventory();
                }
                fullT -= dt;
                if (fullT <= 0f && fullList == null)
                {
                    fullT = Settings.LowResources() ? 150f : 60f;
                    fullList = Resources.FindObjectsOfTypeAll<GearItem>();
                    fullIdx = 0; fullFound = 0; fullRenamed = false;
                }
            }
            catch (Exception e) { fullList = null; MelonLoader.MelonLogger.Warning("[Parts] " + e.Message); }
        }

        static void StepFull()
        {
            int end = Mathf.Min(fullList.Length, fullIdx + FullPerFrame);
            for (; fullIdx < end; fullIdx++)
            {
                try
                {
                    GearItem g = fullList[fullIdx];
                    if (g == null) continue;
                    GameObject go = g.gameObject;
                    if (go == null || !go.scene.IsValid()) continue;
                    int t;
                    if (!PartQuick(g, go, out t)) continue;
                    fullFound++;
                    if (Touch(g, t)) fullRenamed = true;
                }
                catch (Exception) { }
            }
            if (fullIdx < fullList.Length) return;
            fullList = null;
            if (fullRenamed) FixList();
            if (fullFound != lastCount) { lastCount = fullFound; MelonLoader.MelonLogger.Msg("[Parts] engine parts in the game: " + fullFound + " (registered: " + registry.Count + ")"); }
        }

        /// <summary>The parts in the player's inventory.</summary>
        static void SweepInventory()
        {
            Inventory inv = GameManager.GetInventoryComponent();
            if (inv == null) return;
            var items = inv.m_Items;
            if (items == null) return;
            bool renamed = false;
            for (int i = 0; i < items.Count; i++)
            {
                try
                {
                    GearItemObject w = items[i];
                    GearItem g = w != null ? w.m_GearItem : null;
                    if (g == null) continue;
                    GameObject go = g.gameObject;
                    if (go == null) continue;
                    int t;
                    if (!PartQuick(g, go, out t)) continue;
                    if (Touch(g, t)) renamed = true;
                }
                catch (Exception) { }
            }
            if (renamed) FixList();
        }

        /// <summary>IsPart, remembering the items that are of another kind (their name is not read again).</summary>
        static bool PartQuick(GearItem g, GameObject go, out int t)
        {
            t = -1;
            int id = go.GetInstanceID();
            if (perInstance.TryGetValue(id, out t)) return true;
            if (plain.Contains(id)) return false;
            string n = go.name;
            if (TypeInName(n) < 0 && !IsBase(n))
            {
                if (plain.Count > 50000) plain.Clear();
                plain.Add(id);
                return false;
            }
            return IsPart(g, out t);
        }

        /// <summary>Puts the name and model on a part, unless it already has them (same part, same wear level). True if renamed.</summary>
        static bool Touch(GearItem g, int t)
        {
            GameObject go = g.gameObject;
            int id = go.GetInstanceID();
            float cond = g.GetNormalizedCondition();
            int level = Hood.LevelOf(Mathf.Clamp01(cond));
            GearItem lg; int lt, ll;
            if (cond >= Parts.Floor && !Repair.Pending && live.TryGetValue(id, out lg) && lg != null && types.TryGetValue(id, out lt) && lt == t
                && levelLast.TryGetValue(id, out ll) && ll == level) return false;
            string before = go.name;
            Rename(g, t);
            Model(g, t);
            levelLast[id] = level;
            return go.name != before;
        }
    }
}
