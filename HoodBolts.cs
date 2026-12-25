using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// One thing that holds a part in place: a bolt, a spark plug (screwed in whole), a rubber boot or clip pulled off by hand,
    /// or a battery terminal clamp. Loosened, it sits raised out of its seat; tightened, back in place.
    /// </summary>
    internal class Fastener
    {
        public int part, bit;                 // part (Hood slot) and its bit in the part's mask
        public Transform parent;              // the part's object (or the battery)
        public Vector3 local, axis;           // seat and outward direction, in the parent's space
        public float travel;                  // how far it comes out when loose
        public bool tool, spin;               // needs tools; turns while it moves
        public string kind;                   // bolt, plug, clip, clamp
        public float shown, target;           // 0 tight .. 1 loose (shown follows target)
        public bool popped;                   // a spark plug unscrewed all the way: once it is out it is no longer drawn
        public readonly List<Transform> movers = new List<Transform>();
        public readonly List<Vector3> home = new List<Vector3>();
        public readonly List<Quaternion> homeRot = new List<Quaternion>();
        public readonly List<Vector3> dirIn = new List<Vector3>();

        public bool Loose { get { return target > 0.5f; } }
        public bool Moving { get { return Math.Abs(shown - target) > 0.001f; } }
        public Vector3 World { get { return parent.TransformPoint(local + axis * (travel * shown)); } }

        public bool Gone { get { return popped && shown >= 0.999f; } }

        public void Apply()
        {
            bool hide = Gone;
            for (int k = 0; k < movers.Count; k++)
            {
                Transform m = movers[k];
                if (m == null) continue;
                m.localPosition = home[k] + dirIn[k] * (travel * shown);
                if (spin) m.localRotation = Quaternion.AngleAxis(-shown * (kind == "plug" ? 1440f : 900f), dirIn[k]) * homeRot[k];
                if (m.gameObject.activeSelf == hide) m.gameObject.SetActive(!hide);
            }
        }
    }

    /// <summary>The fasteners of the engine model: found by name among the shapes of each part, plus the bolts this file adds.</summary>
    internal partial class Hood
    {
        public const int BatteryPart = Parts.Count;          // the battery takes the slot after the six parts
        public const int Slots = Parts.Count + 1;

        List<Fastener> fasteners = new List<Fastener>();
        readonly int[] allBits = new int[Slots];
        readonly Vector3[] slotCenter = new Vector3[Slots];   // group space
        readonly Bounds[] slotBounds = new Bounds[Slots];     // group space
        public static float BoltSpeed = 2.5f;                 // shown units per second (1 = a full loosen)

        public List<Fastener> Fasteners { get { EnsureBuilt(); return fasteners; } }
        public Transform Group { get { EnsureBuilt(); return group != null ? group.transform : null; } }
        public int AllBits(int part) { EnsureBuilt(); return allBits[part]; }
        public int CountOf(int part) { EnsureBuilt(); int n = 0; foreach (Fastener f in fasteners) if (f.part == part) n++; return n; }

        public Transform SlotObject(int part) { EnsureBuilt(); return part == BatteryPart ? (batteryGO != null ? batteryGO.transform : null) : pz[part]; }
        public Vector3 SlotWorld(int part) { EnsureBuilt(); return group != null ? group.transform.TransformPoint(slotCenter[part]) : PointEngine(); }
        public Bounds SlotBounds(int part) { EnsureBuilt(); return slotBounds[part]; }

        // ---- building

        void BuildFasteners()
        {
            if (v8) V8Fasteners(); else if (stroke) StrokeFasteners(); else if (l6) SixFasteners(); else FourFasteners();
            for (int p = 0; p < Slots; p++) MeasureSlot(p);
            if (Settings.Debug())
            {
                var s = new List<string>();
                for (int p = 0; p < Slots; p++) s.Add((p == BatteryPart ? "battery" : Parts.NameIn[p]) + " " + CountOf(p));
                MelonLoader.MelonLogger.Msg("[Inspect] fasteners: " + string.Join(", ", s));
            }
        }

        void FourFasteners()
        {
            float kx0 = KX;
            KX = 1f;
            try
            {
                // cylinder head bolts: beside the camshaft, on the cam carrier (top at 0.562), hidden under the valve cover
                foreach (float sx in new[] { -1f, 1f })
                    for (int i = 0; i <= NC; i++)
                        Bolt(pz[Parts.Head], "PernoCulataWV", new Vector3(sx * 0.095f, 0.562f, Zs(i)), 0.022f, 'y', silver, 0.050f);
                // the alternator's upper ear had a hole and no bolt
                Transform alt = pz[Parts.Alternator].Find("Alternador");
                if (alt != null) Bolt(alt, "PernoOrejaSup", new Vector3(0f, 0.076f, 0.053f), 0.018f, 'z', silver, 0.034f);
                // battery terminal clamps: a split ring around each post, its pinch bolt and the cable lug
                if (batteryGO != null)
                    foreach (float sx in new[] { -1f, 1f })
                        Clamp(batteryGO.transform, new Vector3(sx * 0.10f, 0.150f, 0.08f), sx);
            }
            finally { KX = kx0; }

            fasteners = new List<Fastener>();
            Vector3 up = Vector3.up, fw = Vector3.forward;
            Transform g = group.transform;
            Add(Parts.Cap, null, "PernoTapa", new[] { "PernoTapa" }, 0.012f, a => up, 0.035f, true, true, "bolt");
            Add(Parts.Head, null, "PernoCulataWV", new[] { "PernoCulataWV" }, 0.012f, a => up, 0.045f, true, true, "bolt");
            Add(Parts.SparkPlugs, null, "TuercaBujia", null, 0.022f, a => up, 0.065f, true, true, "plug");
            Add(Parts.Cables, null, "BotaBujia", new[] { "BotaBujia", "TerminalBota" }, 0.02f, a => up, 0.035f, false, false, "clip");
            float capX = 0.12f * WidthCore;
            Add(Parts.Cables, null, "BrocheTapa", new[] { "BrocheTapa", "ArgollaBroche" }, 0.009f, a => new Vector3(a.x >= capX ? 1f : -1f, 0f, 0f), 0.014f, false, false, "clip");
            Add(Parts.Alternator, null, "PernoOreja", new[] { "PernoOreja" }, 0.012f, a => fw, 0.030f, true, true, "bolt");
            Add(Parts.Alternator, null, "PernoOrejaSup", new[] { "PernoOrejaSup" }, 0.012f, a => fw, 0.030f, true, true, "bolt");
            Add(Parts.Camshaft, null, "PernoTapaLeva", new[] { "PernoTapaLeva" }, 0.010f, a => up, 0.026f, true, true, "bolt");
            Add(Parts.TimingCover, null, "PernoTapaDist", new[] { "PernoTapaDist" }, 0.010f, a => fw, 0.020f, true, true, "bolt");
            Add(Parts.AcCompressor, null, "PernoCompresor", new[] { "PernoCompresor" }, 0.010f, a => fw, 0.026f, true, true, "bolt");
            Add(Parts.Starter, null, "PernoArranque", new[] { "PernoArranque" }, 0.010f, a => fw, 0.024f, true, true, "bolt");
            Add(Parts.Fan, null, "PernoVentilador", new[] { "PernoVentilador" }, 0.010f, a => fw, 0.020f, true, true, "bolt");
            Add(Parts.Turbo, null, "PernoTurbo", new[] { "PernoTurbo" }, 0.010f, a => Vector3.right, 0.024f, true, true, "bolt");   // bus only: the nuts of the turbine flange
            Add(Parts.GlowPlugs, null, "TuercaCalentador", new[] { "TuercaCalentador" }, 0.010f, a => up, 0.024f, true, true, "bolt");   // bus only: the two nuts of the glow plugs' bar
            Add(Parts.Cables, null, "TuercaLinea", new[] { "TuercaLinea" }, 0.010f, a => up, 0.020f, true, true, "bolt");   // bus: the injection line nuts
            // the belts come off by slacking their tensioner: its bolt stays on the engine but belongs to the belt
            Add(Parts.TimingBelt, g, "TornilloTensorDist", new[] { "TornilloTensorDist" }, 0.010f, a => fw, 0.014f, true, true, "bolt");
            Add(Parts.AccBelt, g, "TornilloTensorAcc", new[] { "TornilloTensorAcc" }, 0.010f, a => fw, 0.014f, true, true, "bolt");
            Add(BatteryPart, null, "AbrazaderaBorne", new[] { "AbrazaderaBorne" }, 0.012f, a => up, 0.03f, true, false, "clamp");
        }

        /// <summary>The battery clamp: a split ring around the post (it lifts off whole), its pinch bolt and the lug of the cable.</summary>
        void Clamp(Transform bat, Vector3 seat, float sx)
        {
            Color lead = new Color(0.50f, 0.48f, 0.44f);
            GameObject ring = ObjMesh(bat, "AbrazaderaBorne", Geo.Revolution(Profile(0.0215f, -0.011f, 0.0215f, 0.011f, 0.0205f, 0.012f, 0.0200f, 0.012f, 0.0200f, -0.012f, 0.0215f, -0.011f), 28, false, false, "abrazaderaBorne"), seat, Quaternion.identity, lead);
            Transform r = ring.transform;
            var ear = new GameObject("OrejaBorne");
            ear.transform.SetParent(r, false);
            ear.transform.localPosition = new Vector3(0f, 0f, -0.028f);
            ear.AddComponent<MeshFilter>().sharedMesh = Geo.Box(new Vector3(0.020f, 0.018f, 0.016f), 0.002f, 2);
            ear.AddComponent<MeshRenderer>().sharedMaterial = Mat(lead);
            var bolt = new GameObject("TornilloBorne");
            bolt.transform.SetParent(r, false);
            bolt.transform.localPosition = new Vector3(0.013f, 0f, -0.028f);
            bolt.transform.localRotation = RotAxis('x');
            bolt.AddComponent<MeshFilter>().sharedMesh = Geo.Prism(6, 0.0065f, 0.006f, 0.0008f);
            bolt.AddComponent<MeshRenderer>().sharedMaterial = Mat(silver);
            var lug = new GameObject("TerminalCableBorne");
            lug.transform.SetParent(r, false);
            lug.transform.localPosition = new Vector3(0f, 0.004f, -0.048f);
            lug.AddComponent<MeshFilter>().sharedMesh = Geo.Box(new Vector3(0.014f, 0.006f, 0.026f), 0.002f, 2);
            lug.AddComponent<MeshRenderer>().sharedMaterial = Mat(sx < 0f ? red : rubber);
        }

        void Add(int part, Transform root, string anchor, string[] prefixes, float gatherR, Func<Vector3, Vector3> axisOf, float travel, bool tool, bool spin, string kind)
        {
            Transform parent = root != null ? root : SlotObject(part);
            if (parent == null) return;
            Transform[] all = parent.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in all)
            {
                if (t.name != anchor) continue;
                Vector3 a = parent.InverseTransformPoint(t.position);
                var f = new Fastener { part = part, parent = parent, local = a, axis = axisOf(a).normalized, travel = travel, tool = tool, spin = spin, kind = kind };
                var picked = new List<Transform>();
                foreach (Transform m in all)
                {
                    if (m == parent || m.GetComponent<Renderer>() == null) continue;
                    if (prefixes != null)
                    {
                        bool ok = false;
                        foreach (string pr in prefixes) if (m.name.StartsWith(pr, StringComparison.Ordinal)) { ok = true; break; }
                        if (!ok) continue;
                    }
                    Vector3 d = parent.InverseTransformPoint(m.position) - a;
                    float along = Vector3.Dot(d, f.axis);
                    if (Mathf.Abs(along) > 0.09f || (d - f.axis * along).magnitude > gatherR) continue;
                    picked.Add(m);
                }
                // a piece hanging from another one that already moves (washer and thread of a bolt) goes along with it
                foreach (Transform m in picked)
                {
                    bool child = false;
                    for (Transform up2 = m.parent; up2 != null && up2 != parent; up2 = up2.parent)
                        if (picked.Contains(up2)) { child = true; break; }
                    if (child) continue;
                    f.movers.Add(m);
                    f.home.Add(m.localPosition);
                    f.homeRot.Add(m.localRotation);
                    f.dirIn.Add(m.parent.InverseTransformDirection(parent.TransformDirection(f.axis)).normalized);
                }
                if (f.movers.Count == 0) continue;
                f.bit = CountOf(part);
                if (f.bit >= 30) continue;
                allBits[part] |= 1 << f.bit;
                fasteners.Add(f);
            }
        }

        // centre and box of each part in group space, from the meshes themselves (also right while hidden)
        void MeasureSlot(int p)
        {
            Transform o = SlotObject(p);
            if (o == null) return;
            Matrix4x4 toGroup = group.transform.worldToLocalMatrix;
            bool first = true;
            Bounds b = new Bounds();
            foreach (MeshFilter mf in o.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 m = toGroup * mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    Vector3 q = m.MultiplyPoint3x4(corner);
                    if (first) { b = new Bounds(q, Vector3.zero); first = false; } else b.Encapsulate(q);
                }
            }
            if (first) b = new Bounds(group.transform.InverseTransformPoint(o.position), Vector3.one * 0.1f);
            b.Expand(0.01f);
            slotBounds[p] = b;
            slotCenter[p] = b.center;
        }

        // ---- state

        /// <summary>Which fasteners are loose (bit per fastener, one mask per slot). 'snap' jumps there without the animation.</summary>
        public void SetLoose(int[] mask, bool snap)
        {
            if (mask == null) return;
            if (group == null) { pendLoose = (int[])mask.Clone(); return; }
            // bits of bolts this engine doesn't have (an older version had other bolts there) would leave a part "loose" for ever
            for (int p = 0; p < Slots && p < mask.Length; p++) mask[p] &= allBits[p];
            foreach (Fastener f in fasteners)
            {
                f.target = ((mask[f.part] >> f.bit) & 1) != 0 ? 1f : 0f;
                if (snap) f.popped = false;
                if (snap && f.shown != f.target) { f.shown = f.target; f.Apply(); }
                else if (snap) f.Apply();
            }
        }

        public bool Busy { get { if (group == null) return false; foreach (Fastener f in fasteners) if (f.Moving) return true; return false; } }

        void AnimateFasteners(float dt)
        {
            foreach (Fastener f in fasteners)
            {
                if (!f.Moving) continue;
                f.shown = Mathf.MoveTowards(f.shown, f.target, dt * BoltSpeed);
                f.Apply();
            }
        }
    }

    /// <summary>Which fasteners are loose on each vehicle, per saved game (UserData\WorkingVehicles_bolts.txt). Written when the game saves.</summary>
    internal static class Bolts
    {
        static readonly Dictionary<string, int[]> map = new Dictionary<string, int[]>();
        static bool loaded;
        static string FilePath { get { return Cfg.UserFile("WorkingVehicles_bolts.txt"); } }

        static string Key(Veh v)
        {
            string id = v.gid ?? (Mathf.RoundToInt(v.orig.x * 10f) + ";" + Mathf.RoundToInt(v.orig.y * 10f) + ";" + Mathf.RoundToInt(v.orig.z * 10f));
            return Persistence.Slot() + "|" + id;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            map.Clear();
            try
            {
                if (!SavedFiles.Exists(FilePath)) return;
                foreach (string line in SavedFiles.Read(FilePath))
                {
                    int cut = line.LastIndexOf('|');
                    if (cut <= 0) continue;
                    string[] q = line.Substring(cut + 1).Split(';');
                    var m = new int[Hood.Slots];
                    for (int i = 0; i < m.Length && i < q.Length; i++) int.TryParse(q[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out m[i]);
                    // older versions had fewer parts and the battery right after them (1.4.0: six, 1.5.x: twelve): the battery moves to its slot
                    if (q.Length > Parts.OldCount && q.Length < Hood.Slots)
                    {
                        m[Hood.BatteryPart] = m[q.Length - 1];
                        m[q.Length - 1] = 0;
                    }
                    m[Parts.GlowPlugs] &= 3;                    // two nuts hold them since 1.9.1 (there were six): a loose one of the others could never be tightened
                    map[line.Substring(0, cut)] = m;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Inspect] could not read the bolts file: " + e.Message); }
        }

        /// <summary>The loose masks of the vehicle (created all tight).</summary>
        public static int[] Get(Veh v)
        {
            Load();
            string k = Key(v);
            int[] m;
            if (!map.TryGetValue(k, out m)) { m = new int[Hood.Slots]; map[k] = m; }
            return m;
        }

        public static bool AnyLoose(Veh v, int part)
        {
            Load();
            int[] m;
            return map.TryGetValue(Key(v), out m) && m[part] != 0;
        }

        /// <summary>The game saved: write what is in memory (a game quit without saving keeps the last saved state).</summary>
        public static void Confirm()
        {
            Load();
            try
            {
                var l = new List<string>();
                foreach (var kv in map)
                {
                    bool any = false;
                    foreach (int x in kv.Value) if (x != 0) any = true;
                    if (!any) continue;
                    var q = new string[kv.Value.Length];
                    for (int i = 0; i < q.Length; i++) q[i] = kv.Value[i].ToString(CultureInfo.InvariantCulture);
                    l.Add(kv.Key + "|" + string.Join(";", q));
                }
                SavedFiles.Write(FilePath, l);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Inspect] could not save the bolts: " + e.Message); }
        }

        /// <summary>A game was loaded: forget what was not saved.</summary>
        public static void Revert() { loaded = false; Load(); }
    }
}
