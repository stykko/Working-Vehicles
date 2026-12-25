using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// A whole sedan or truck of the game, made in a region that has none to copy. The game has no whole-vehicle prefabs (they only exist inside
    /// the region scenes), but everything they are made of can be loaded anywhere by name: meshes, paints, sounds, tables. models.txt lists the
    /// objects of one sedan and one truck, with the components of each and their values (names and numbers only, no game files), as the test
    /// bench writes it down from a vehicle standing in a region (tools\DevTest\DevModel.cs and MakeModels.ps1).
    /// </summary>
    internal static class GameModel
    {
        static Dictionary<string, List<string[]>> lists;
        static readonly Dictionary<string, UnityEngine.Object> assets = new Dictionary<string, UnityEngine.Object>();
        static readonly Dictionary<string, Il2CppSystem.Type> types = new Dictionary<string, Il2CppSystem.Type>();
        static readonly HashSet<string> failed = new HashSet<string>();
        static Mesh cube;

        static void Load()
        {
            if (lists != null) return;
            lists = new Dictionary<string, List<string[]>>();
            try
            {
                using (Stream st = typeof(GameModel).Assembly.GetManifestResourceStream("WorkingVehicles.models.txt"))
                using (var rd = new StreamReader(st))
                {
                    List<string[]> cur = null;
                    string l;
                    while ((l = rd.ReadLine()) != null)
                    {
                        string[] q = l.Split('\t');
                        if (q[0] == "V") lists[q[1]] = cur = new List<string[]>();
                        else if (cur != null) cur.Add(q);
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Model] could not read the list of models: " + e.Message); }
        }

        static float[] Numbers(string s) { return Array.ConvertAll(s.Split(' '), x => float.Parse(x, CultureInfo.InvariantCulture)); }
        static int Int(string s) { return int.Parse(s, CultureInfo.InvariantCulture); }

        static UnityEngine.Object Asset(string path)
        {
            UnityEngine.Object o;
            if (assets.TryGetValue(path, out o) && o != null) return o;
            o = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<UnityEngine.Object>(TruckLook.Key(path)).WaitForCompletion();
            if (o == null) throw new Exception("not in this game: " + path);
            assets[path] = o;
            return o;
        }

        static Mesh MeshOf(string what)
        {
            if (what == "-") return null;
            if (what != "Cube")
            {
                Mesh m = TruckLook.GetMesh(what);
                if (m == null) throw new Exception("mesh not found: " + what);
                return m;
            }
            if (cube == null)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube = g.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(g);
            }
            return cube;
        }

        static Il2CppSystem.Type TypeOf(string name)
        {
            Il2CppSystem.Type t;
            if (types.TryGetValue(name, out t)) return t;
            t = Il2CppSystem.Type.GetType(name);
            if (t == null) throw new Exception("class not found: " + name);
            types[name] = t;
            return t;
        }

        /// <summary>The next component of this kind of an object: some come along with another one that needs them.</summary>
        static Component Next(GameObject g, Il2CppSystem.Type t, HashSet<int> used)
        {
            foreach (Component c in g.GetComponents(t)) if (c != null && c.GetIl2CppType().FullName == t.FullName && used.Add(c.GetInstanceID())) return c;
            Component n = g.AddComponent(t);
            if (n == null) throw new Exception("'" + t.FullName + "' cannot be added to '" + g.name + "'");
            used.Add(n.GetInstanceID());
            return n;
        }

        static T Next<T>(GameObject g, HashSet<int> used) where T : Component { return Next(g, Il2CppInterop.Runtime.Il2CppType.Of<T>(), used).Cast<T>(); }

        /// <summary>The values of a script with what it points to: "@n12" the object 12, "@t12" its place, "@c12.3" its component 3, "@a..." something the game loads by that name, "@g..." an item.</summary>
        static string Fill(string js, Dictionary<int, Transform> nodes, Dictionary<string, Component> comps)
        {
            var sb = new StringBuilder(js.Length + 64);
            int last = 0, i;
            while ((i = js.IndexOf("\"@", last, StringComparison.Ordinal)) >= 0)
            {
                int e = js.IndexOf('"', i + 2);
                string w = js.Substring(i + 3, e - i - 3);
                UnityEngine.Object o;
                switch (js[i + 2])
                {
                    case 'n': o = nodes[Int(w)].gameObject; break;
                    case 't': o = nodes[Int(w)]; break;
                    case 'c': o = comps[w]; break;
                    case 'g': o = Asset(w).Cast<GameObject>().GetComponent<GearItem>(); break;
                    default: o = Asset(w); break;
                }
                sb.Append(js, last, i - last).Append(o != null ? o.GetInstanceID() : 0);
                last = e + 1;
            }
            return sb.Append(js, last, js.Length - last).ToString();
        }

        /// <summary>How a door, lid or cover of the game's sedan or truck stands when it is shut (its hinge, in its parent's space).</summary>
        public static bool ShutHinge(string name, out Quaternion rot)
        {
            Load();
            if (shut == null)
            {
                shut = new Dictionary<string, Quaternion>();
                foreach (List<string[]> l in lists.Values)
                    foreach (string[] q in l)
                    {
                        if (q[0] != "N" || !q[6].EndsWith("Hinge")) continue;
                        float[] v = Numbers(q[7]);
                        shut[q[6]] = new Quaternion(v[3], v[4], v[5], v[6]);
                    }
            }
            return shut.TryGetValue(name, out rot);
        }
        static Dictionary<string, Quaternion> shut;

        /// <summary>Makes it asleep, inside 'parent' (which must be off). Null if something it needs is not in this version of the game: it is not tried again.</summary>
        public static GameObject Build(string what, string name, Transform parent)
        {
            Load();
            List<string[]> lines;
            if (failed.Contains(what) || !lists.TryGetValue(what, out lines)) return null;
            float t0 = Time.realtimeSinceStartup;
            GameObject top = null;
            string doing = "";
            try
            {
                var nodes = new Dictionary<int, Transform>();
                var comps = new Dictionary<string, Component>();
                var values = new List<KeyValuePair<Component, string>>();
                var used = new HashSet<int>();
                Transform t = null;
                int at = 0, k = 0;
                foreach (string[] q in lines)
                {
                    if (q[0] == "N")
                    {
                        at = Int(q[1]); k = 0;
                        int up = Int(q[2]);
                        doing = q[6];
                        var g = new GameObject(top == null ? name : q[6]);
                        t = g.transform;
                        t.SetParent(top == null ? parent : nodes[up], false);
                        if (top == null) top = g;
                        g.layer = Int(q[4]);
                        if (q[5] != "Untagged") try { g.tag = q[5]; } catch (Exception) { }
                        float[] v = Numbers(q[7]);
                        t.localPosition = new Vector3(v[0], v[1], v[2]);
                        t.localRotation = new Quaternion(v[3], v[4], v[5], v[6]);
                        t.localScale = new Vector3(v[7], v[8], v[9]);
                        if (q[3] == "0") g.SetActive(false);
                        nodes[at] = t;
                        continue;
                    }
                    Component c = null;
                    switch (q[0])
                    {
                        case "F": { var f = Next<MeshFilter>(t.gameObject, used); f.sharedMesh = MeshOf(q[1]); c = f; break; }
                        case "R":
                        {
                            var r = Next<MeshRenderer>(t.gameObject, used);
                            string[] p = q[1].Split('|');
                            var ms = new Material[p.Length];
                            for (int i = 0; i < p.Length; i++)
                            {
                                ms[i] = p[i] == "-" ? null : TruckLook.GetPaint(p[i]);
                                if (ms[i] == null && p[i] != "-") throw new Exception("paint not found: " + p[i]);
                            }
                            r.sharedMaterials = ms;
                            r.shadowCastingMode = (UnityEngine.Rendering.ShadowCastingMode)Int(q[2]);
                            r.receiveShadows = q[3] == "1";
                            r.enabled = q[4] == "1";
                            r.lightProbeUsage = (UnityEngine.Rendering.LightProbeUsage)Int(q[5]);
                            r.reflectionProbeUsage = (UnityEngine.Rendering.ReflectionProbeUsage)Int(q[6]);
                            c = r;
                            break;
                        }
                        case "K":
                        {
                            var m = Next<MeshCollider>(t.gameObject, used);
                            m.sharedMesh = MeshOf(q[1]);
                            m.convex = q[2] == "1";
                            if (q[3] == "1") m.isTrigger = true;
                            m.enabled = q[4] == "1";
                            c = m;
                            break;
                        }
                        case "B":
                        {
                            var b = Next<BoxCollider>(t.gameObject, used);
                            float[] v = Numbers(q[1]);
                            b.center = new Vector3(v[0], v[1], v[2]);
                            b.size = new Vector3(v[3], v[4], v[5]);
                            b.isTrigger = q[2] == "1";
                            b.enabled = q[3] == "1";
                            c = b;
                            break;
                        }
                        case "L":
                        {
                            var l = Next<Light>(t.gameObject, used);
                            float[] v = Numbers(q[2]);
                            l.type = (LightType)Int(q[1]);
                            l.color = new Color(v[0], v[1], v[2], v[3]);
                            l.intensity = v[4]; l.range = v[5]; l.spotAngle = v[6]; l.innerSpotAngle = v[7]; l.shadowStrength = v[8]; l.bounceIntensity = v[9];
                            l.shadows = (LightShadows)Int(q[3]);
                            l.renderMode = (LightRenderMode)Int(q[4]);
                            l.cullingMask = Int(q[5]);
                            if (q[6] != "-") l.cookie = Asset(q[6]).Cast<Texture>();
                            l.enabled = q[7] == "1";
                            c = l;
                            break;
                        }
                        case "P":
                        {
                            var b = Next<Rigidbody>(t.gameObject, used);
                            b.isKinematic = q[1] == "1";
                            b.useGravity = q[2] == "1";
                            b.mass = Numbers(q[3])[0];
                            c = b;
                            break;
                        }
                        case "S":
                        {
                            c = Next(t.gameObject, TypeOf(q[1]), used);
                            if (q[2] == "0") c.Cast<Behaviour>().enabled = false;
                            if (q[3] != "{}") values.Add(new KeyValuePair<Component, string>(c, q[3]));
                            break;
                        }
                    }
                    if (c != null) comps[at + "." + k] = c;
                    k++;
                }
                foreach (KeyValuePair<Component, string> v in values)
                {
                    doing = v.Key.name + " " + v.Key.GetIl2CppType().Name;
                    JsonUtility.FromJsonOverwrite(Fill(v.Value, nodes, comps), v.Key);
                }
                MelonLoader.MelonLogger.Msg("[Model] '" + name + "' made from its list: " + nodes.Count + " objects, " + comps.Count + " components, in " + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0") + " ms");
                return top;
            }
            catch (Exception e)
            {
                MelonLoader.MelonLogger.Warning("[Model] '" + what + "' could not be made (" + doing + "): " + e.Message);
                failed.Add(what);
                if (top != null) UnityEngine.Object.DestroyImmediate(top);
                return null;
            }
        }
    }
}