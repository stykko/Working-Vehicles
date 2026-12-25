using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Il2Cpp;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace WorkingVehicles
{
    /// <summary>Gradually removes and restores the snow the game puts on the hood, roof and trunk. The wheels are not touched.</summary>
    internal static class Snow
    {
        static readonly Dictionary<int, List<GameObject>> parts = new Dictionary<int, List<GameObject>>();

        static List<GameObject> Discover(Transform root)
        {
            int id = root.GetInstanceID();
            List<GameObject> list;
            if (parts.TryGetValue(id, out list)) return list;
            list = new List<GameObject>();
            int blended = 0;

            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                GameObject go = r.gameObject;
                string n = go.name.ToLowerInvariant();
                if (n.Contains("tire") || n.Contains("wheel") || n.Contains("rueda")) continue;
                // the bus's hood snow comes in two objects: its back wall (facing the cab) is a child, apart so it can hide while the hood
                // is open (Bus.SplitInner). It goes with its parent: counted as a piece of its own, the hood had snow without its back
                // wall from 67 % to 100 %, and from the driver's seat you could see right through it (the user)
                if (go.transform.parent != null && n == go.transform.parent.name.ToLowerInvariant() + "_inner") continue;

                bool any = false, every = true;
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                foreach (Material m in mats)
                {
                    bool s = m != null && m.name.ToLowerInvariant().Contains("snow");
                    any |= s;
                    every &= s;
                }

                bool perName = n.Contains("snow") && !n.Contains("door") && !n.Contains("hood");
                if (!(every || perName))
                {
                    if (any) blended++;
                    continue;
                }
                // Never touch a part that is also a door, a box or the vehicle's bed.
                if (go.GetComponent<VehicleDoor>() != null || go.GetComponent<Container>() != null || go.GetComponent<Bed>() != null) continue;
                if (!go.activeSelf) continue;
                list.Add(go);
            }

            // Fixed "random" order so the snow comes back evenly and not in patches.
            var rnd = new System.Random(root.name.GetHashCode());
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                GameObject t = list[i]; list[i] = list[j]; list[j] = t;
            }
            parts[id] = list;
            if (Cfg.DebugLog)
                MelonLoader.MelonLogger.Msg("[Snow] '" + root.name + "': " + list.Count + " snow parts" + (blended > 0 ? " (" + blended + " meshes mix snow with something else and were left alone)" : "") + ".");
            return list;
        }

        /// <param name="nivel">0 = no snow, 1 = all the snow</param>
        public static void Apply(Transform root, float level)
        {
            if (root == null) return;
            if (level >= 0.999f && !parts.ContainsKey(root.GetInstanceID())) { Glass.Apply(root, 1f); return; }
            List<GameObject> l = Discover(root);
            int n = l.Count;
            for (int i = 0; i < n; i++)
            {
                if (l[i] == null) continue;
                bool ver = level >= (i + 1f) / n - 0.0001f;
                if (l[i].activeSelf != ver) l[i].SetActive(ver);
            }
            Glass.Apply(root, level);
        }
    }

    /// <summary>
    /// Snow on the windows. We don't know in advance which properties the glass material has, so the
    /// material is copied (only for that vehicle) and whatever looks like snow / frost / dirt and the color opacity are turned down.
    /// 35 % always remains so it doesn't look fully transparent. What was found is saved in WorkingVehicles_glass.txt.
    /// </summary>
    internal static class Glass
    {
        class Prop { public string names; public bool color; public float f0; public Color c0; }
        class Pane { public Material mat; public List<Prop> props = new List<Prop>(); public Material orig; public bool car, inside; }

        // the prison bus's windows have their frost and snow painted in their own picture: lowering its opacity was not enough, and a
        // plain picture looked like plastic (the user). Clean, they take the pickups' glass (its shader, picture and see-through, kept
        // as the mod's own copy so it survives the region it came from), and their own back when the snow returns
        static Material carGlass;
        static float carGlassAlpha = 1f;
        static float carGlassT = -999f;
        static Material CarGlass()
        {
            if (carGlass != null) return carGlass;
            if (Time.realtimeSinceStartup - carGlassT < 30f) return null;      // looked for not long ago: not loaded here
            carGlassT = Time.realtimeSinceStartup;
            try
            {
                Material src = null;
                foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (m == null) continue;
                    string n = m.name;
                    if (n.StartsWith("OBJ_CarTruckGlass_Mat")) { src = m; break; }
                    if (src == null && n.StartsWith("OBJ_CarSedanGlass")) src = m;
                }
                if (src == null) return null;
                var k = new Material(src) { name = "WV_BusCarGlass", hideFlags = HideFlags.DontUnloadUnusedAsset };
                foreach (string p in src.GetTexturePropertyNames())
                {
                    Texture2D s = src.GetTexture(p) != null ? src.GetTexture(p).TryCast<Texture2D>() : null;
                    if (s == null) continue;
                    var rt = new RenderTexture(s.width, s.height, 0, RenderTextureFormat.ARGB32, s.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                    rt.useMipMap = s.mipmapCount > 1; rt.autoGenerateMips = rt.useMipMap;
                    rt.Create();
                    Graphics.Blit(s, rt);
                    rt.wrapMode = s.wrapMode; rt.filterMode = s.filterMode; rt.anisoLevel = s.anisoLevel;
                    rt.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    k.SetTexture(p, rt);
                }
                if (k.HasProperty("_Color")) carGlassAlpha = k.GetColor("_Color").a;
                carGlass = k;
                MelonLoader.MelonLogger.Msg("[Glass] the bus takes the glass of '" + src.name + "' when its windows are clean");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Glass] car glass for the bus: " + e.Message); }
            return carGlass;
        }
        static readonly Dictionary<int, List<Pane>> perVehicle = new Dictionary<int, List<Pane>>();
        static readonly string[] keys = { "snow", "frost", "ice", "dirt", "grime", "cover", "condens" };
        const float Rest = 0.35f;
        const float RestBus = 0.06f;

        static bool Has(string n)
        {
            n = n.ToLowerInvariant();
            foreach (string c in keys) if (n.Contains(c)) return true;
            return false;
        }

        public static void Apply(Transform root, float level)
        {
            try
            {
                int id = root.GetInstanceID();
                List<Pane> list;
                if (!perVehicle.TryGetValue(id, out list))
                {
                    if (level >= 0.999f && !Bus.Is(root)) return;          // nothing is touched until needed (the bus: its frost made solid, below)
                    list = Prepare(root);
                    perVehicle[id] = list;
                }
                // the prison bus has its frost painted in the window texture itself: clean, almost nothing of it stays
                bool bus = Bus.Is(root);
                float rest = Mathf.Lerp(bus ? RestBus : Rest, 1f, Mathf.Clamp01(level));
                foreach (Pane c in list)
                {
                    if (c.mat == null) continue;
                    if (bus && c.orig != null)
                    {
                        Material cg = level < 0.5f ? CarGlass() : null;
                        bool car = cg != null;
                        if (car != c.car)
                        {
                            c.car = car;
                            Material from = car ? cg : c.orig;
                            c.mat.shader = from.shader;
                            c.mat.CopyPropertiesFromMaterial(from);
                            c.mat.renderQueue = from.renderQueue;
                        }
                        if (car)
                        {
                            // like the pickups when clean: their own glass, 35 % of its see-through left
                            if (c.mat.HasProperty("_Color")) { Color k = c.mat.GetColor("_Color"); k.a = carGlassAlpha * Mathf.Lerp(Rest, 1f, Mathf.Clamp01(level)); c.mat.SetColor("_Color", k); }
                            continue;
                        }
                    }
                    // the inner side of the windows of our own cars goes away completely: clean, they are clear glass from the seat (the user likes them so)
                    float f = c.inside ? Mathf.Clamp01(level) : rest;
                    foreach (Prop p in c.props)
                    {
                        // the bus's own picture has its frost and snow painted in: with a lot of snow it is drawn at full strength. (Swapping to
                        // clean glass while seated changed the windows as the player sat down, the user. The "see-through snow on the hood"
                        // was not the glass: see Snow.Discover.)
                        if (p.color) { Color k = p.c0; k.a = bus && p.names == "_Color" ? Mathf.Lerp(p.c0.a * f, 1f, Mathf.InverseLerp(0.5f, 1f, level)) : p.c0.a * f; c.mat.SetColor(p.names, k); }
                        else c.mat.SetFloat(p.names, p.f0 * f);
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Glass] " + e.Message); }
        }

        static List<Pane> Prepare(Transform root)
        {
            var list = new List<Pane>();
            var sb = new StringBuilder();
            sb.AppendLine("=== " + root.name + " (" + DateTime.Now + ") ===");
            bool bus = Bus.Is(root);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var shared = r.sharedMaterials;
                if (shared == null) continue;
                bool exists = false;
                foreach (Material m in shared)
                    if (m != null) { string n = m.name.ToLowerInvariant(); if ((n.Contains("glass") || n.Contains("window") || n.Contains("windshield")) && !n.Contains("snow")) exists = true; }
                if (!exists) continue;

                var inst = r.materials;                       // own copies for this renderer
                for (int i = 0; i < inst.Length; i++)
                {
                    Material m = inst[i];
                    if (m == null) continue;
                    string n = m.name.ToLowerInvariant();
                    if (!(n.Contains("glass") || n.Contains("window") || n.Contains("windshield")) || n.Contains("snow")) continue;

                    var c = new Pane { mat = m, inside = n.Contains("glassinside") };
                    if (bus) c.orig = new Material(m) { hideFlags = HideFlags.DontUnloadUnusedAsset };
                    sb.AppendLine("Renderer '" + r.gameObject.name + "'  material '" + m.name + "'  shader '" + (m.shader != null ? m.shader.name : "?") + "'");
                    try
                    {
                        Shader sh = m.shader;
                        int count = sh.GetPropertyCount();
                        for (int k = 0; k < count; k++)
                        {
                            string pn = sh.GetPropertyName(k);
                            string type = sh.GetPropertyType(k).ToString();
                            bool touched = false;
                            if ((type == "Float" || type == "Range") && (Has(pn) || (bus && pn == "_DetailStrength"))) { c.props.Add(new Prop { names = pn, f0 = m.GetFloat(pn) }); touched = true; }
                            else if (type == "Color" && (Has(pn) || pn == "_Color" || pn == "_BaseColor" || pn == "_TintColor"))
                            { c.props.Add(new Prop { names = pn, color = true, c0 = m.GetColor(pn) }); touched = true; sb.AppendLine("      value " + m.GetColor(pn)); }
                            sb.AppendLine("    " + pn + " (" + type + ")" + (touched ? "   <- se ajusta" : ""));
                        }
                    }
                    catch (Exception e) { sb.AppendLine("    could not list properties: " + e.Message); }
                    list.Add(c);
                }
            }
            if (list.Count == 0) sb.AppendLine("No glass materials found.");
            try
            {
                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "UserData", "WorkingVehicles_glass.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                if (Cfg.Report) File.AppendAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception) { }
            return list;
        }
    }

    /// <summary>In-game time and weather, to know how much snow builds up again.</summary>
    internal static class Climate
    {
        public static float Hours()
        {
            try
            {
                TimeOfDay t = GameManager.GetTimeOfDayComponent();
                return t != null ? t.GetHoursPlayedNotPaused() : -1f;
            }
            catch (Exception) { return -1f; }
        }

        /// <summary>Fraction of "full snow" that builds up per in-game hour.</summary>
        public static float Pace()
        {
            float r = 1f / 24f;          // on its own, it all comes back in a day
            try
            {
                Weather w = GameManager.GetWeatherComponent();
                if (w != null && !w.IsIndoorScene())
                {
                    if (w.IsBlizzard()) r += 0.5f;          // blizzard: in 2 hours
                    else if (w.IsHeavySnow()) r += 0.25f;   // heavy snowfall: in 4 hours
                    else if (w.IsSnowing() || w.IsLightSnow()) r += 0.1f;
                }
            }
            catch (Exception) { }
            return r;
        }
    }

    /// <summary>
    /// Removes motion blur if the option is on; if it is turned off, restores it.
    /// The game has the effect in the camera's post-process layer (PostProcessLayer.motionBlurSettings) and also
    /// an "old" ImageEffects MotionBlur on the "ImageEffectCamera" camera. Both are turned off, every frame,
    /// because the game can turn them back on. What it found is saved in UserData\WorkingVehicles_camera.txt.
    /// </summary>
    internal static class Blur
    {
        class Layer { public PostProcessLayer layer; public bool here; }
        static readonly List<Layer> layers = new List<Layer>();
        static readonly List<Behaviour> oldOnes = new List<Behaviour>();
        static float scanT;
        static int lastCont = -1;
        static bool dump;
        static bool qualityForced;
        static float qualityT;
        static QualityMotionBlur qualityOrig;

        /// <summary>A scene was loaded: look for the blur effects again soon (new cameras may have come with it).</summary>
        public static void SceneLoaded() { if (scanT > 1f) scanT = 1f; }

        // The game decides the blur according to graphics quality (QualityLevelSettings.m_MotionBlurQuality).
        static void Quality(bool turnOff)
        {
            try
            {
                QualitySettingsManager qm = GameManager.GetQualitySettingsManager();
                if (qm == null) return;
                QualityLevelSettings q = qm.GetCurrentQualitySettings();
                if (q == null) return;
                if (turnOff)
                {
                    if (q.m_MotionBlurQuality == QualityMotionBlur.Off || Time.unscaledTime < qualityT) return;
                    qualityT = Time.unscaledTime + 5f;
                    if (!qualityForced) { qualityOrig = q.m_MotionBlurQuality; qualityForced = true; }
                    MelonLoader.MelonLogger.Msg("[MotionBlur] game blur quality: " + q.m_MotionBlurQuality + " -> Off");
                    q.m_MotionBlurQuality = QualityMotionBlur.Off;
                    qm.ApplyCurrentQualitySettings();
                }
                else if (qualityForced)
                {
                    qualityForced = false;
                    q.m_MotionBlurQuality = qualityOrig;
                    qm.ApplyCurrentQualitySettings();
                    MelonLoader.MelonLogger.Msg("[MotionBlur] blur quality restored: " + qualityOrig);
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[MotionBlur] quality: " + e.Message); }
        }

        public static void Update(float dt)
        {
            try
            {
                bool remove = Settings.RemoveBlur();
                Quality(remove);
                if (!remove)
                {
                    if (layers.Count > 0 || oldOnes.Count > 0)
                    {
                        foreach (Layer c in layers)
                            if (c.layer != null) { MotionBlur mb = c.layer.motionBlurSettings; if (mb != null) mb.enabled.value = c.here; }
                        foreach (Behaviour b in oldOnes) if (b != null) b.enabled = true;
                        layers.Clear();
                        oldOnes.Clear();
                        lastCont = -1;
                    }
                    return;
                }

                scanT -= dt;
                if (scanT <= 0f)
                {
                    // once found, searched again only every 20 s (the search goes through every script of the game)
                    scanT = layers.Count > 0 || oldOnes.Count > 0 ? 20f : 3f;
                    var diag = dump ? null : new StringBuilder();
                    foreach (PostProcessLayer l in UnityEngine.Object.FindObjectsOfType<PostProcessLayer>())
                    {
                        if (l == null) continue;
                        MotionBlur mb = l.motionBlurSettings;
                        if (diag != null) diag.AppendLine("PostProcessLayer on '" + l.gameObject.name + "': motionBlurSettings " + (mb != null ? "enabled=" + mb.enabled.value : "none"));
                        if (mb == null) continue;
                        bool ya = false;
                        foreach (Layer c in layers) if (c.layer != null && c.layer.Pointer == l.Pointer) ya = true;
                        if (!ya) layers.Add(new Layer { layer = l, here = mb.enabled.value });
                    }
                    foreach (Camera cam in UnityEngine.Object.FindObjectsOfType<Camera>())
                    {
                        if (cam == null) continue;
                        if (diag != null) diag.AppendLine("Camera '" + cam.gameObject.name + "':");
                        foreach (Behaviour b in cam.GetComponents<Behaviour>())
                        {
                            if (b == null) continue;
                            string n = b.ToString() + " " + b.GetType().Name;
                            if (diag != null) diag.AppendLine("    " + n + (b.enabled ? "" : "  (apagado)"));
                            if (!n.Contains("MotionBlur")) continue;
                            bool ya = false;
                            foreach (Behaviour o in oldOnes) if (o != null && o.Pointer == b.Pointer) ya = true;
                            if (!ya) oldOnes.Add(b);
                        }
                    }
                    if (diag != null)
                    {
                        dump = true;
                        try
                        {
                            string filePath = Path.Combine(Directory.GetCurrentDirectory(), "UserData", "WorkingVehicles_camera.txt");
                            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                            if (Cfg.Report) File.WriteAllText(filePath, diag.ToString(), Encoding.UTF8);
                        }
                        catch (Exception) { }
                    }
                    int cont = layers.Count * 1000 + oldOnes.Count;
                    if (cont != lastCont)
                    {
                        lastCont = cont;
                        MelonLoader.MelonLogger.Msg("[MotionBlur] post-process layers turned off: " + layers.Count + ", old effects turned off: " + oldOnes.Count);
                    }
                }

                foreach (Layer c in layers)
                    if (c.layer != null) { MotionBlur mb = c.layer.motionBlurSettings; if (mb != null && mb.enabled.value) mb.enabled.value = false; }
                foreach (Behaviour b in oldOnes) if (b != null && b.enabled) b.enabled = false;
            }
            catch (Exception e)
            {
                MelonLoader.MelonLogger.Warning("[MotionBlur] " + e.Message);
                layers.Clear();
                oldOnes.Clear();
            }
        }
    }

    /// <summary>Writes the whole vehicle hierarchy to a file, to find out which parts exist (steering wheel, snow, etc.).</summary>
    internal static class Hierarchy
    {
        static readonly HashSet<string> made = new HashSet<string>();

        public static void Dump(Transform root)
        {
            if (!made.Add(root.name)) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== " + root.name + " (" + DateTime.Now + ") ===");
                Walk(sb, root, root, 0);
                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "UserData", "WorkingVehicles_hierarchy.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                if (Cfg.Report) File.AppendAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception) { }
        }

        static void Walk(StringBuilder sb, Transform t, Transform root, int level)
        {
            sb.Append(new string(' ', level * 2)).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (INACTIVO)");
            Renderer r = t.GetComponent<Renderer>();
            if (r != null)
            {
                sb.Append("  [mats: ");
                foreach (Material m in r.sharedMaterials) sb.Append(m != null ? m.name : "null").Append(", ");
                sb.Append("]");
                MeshFilter mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) sb.Append(" [malla " + mf.sharedMesh.name + " tam " + mf.sharedMesh.bounds.size + "]");
            }
            sb.AppendLine();
            for (int i = 0; i < t.childCount; i++) Walk(sb, t.GetChild(i), root, level + 1);
        }
    }
}
