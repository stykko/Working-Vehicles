using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Builds the original look of a truck in a region that does not have it. The game has no whole-truck prefabs (the trucks only exist
    /// inside the region scenes), but the meshes and paints they are made of can be loaded anywhere by name. trucks.txt lists, for each truck
    /// of the game, its pieces: name, position, mesh and materials (names and numbers only, no game files). Another truck of the region
    /// lends everything that works (doors, hinges, glovebox, lights, seats: the same in all of them) and gets the pieces of the original.
    /// </summary>
    internal static class TruckLook
    {
        class Node { public string path, key, mesh, mats, col; public int layer; public Vector3 pos, scale; public Quaternion rot; }

        static Dictionary<string, List<Node>> looks;
        static readonly Dictionary<string, Dictionary<string, Mesh>> models = new Dictionary<string, Dictionary<string, Mesh>>();
        static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();

        /// <summary>"RailwayTruck (2)" -> "RailwayTruck": numbered copies look the same.</summary>
        public static string LookOf(string family) { return Regex.Replace(family ?? "", @" \(\d+\)$", ""); }

        /// <summary>The same piece has slightly different names in each truck: one common name (same rule used to write trucks.txt).</summary>
        static string Norm(string n)
        {
            n = LookOf(n).ToLowerInvariant();
            foreach (string x in new[] { "carrailwaytruck", "carrailtruck", "railwaytruck", "railtruck", "cartruck" }) n = n.Replace(x, "truck");
            n = n.Replace("truck_blackrock", "truck").Replace("blackrock_truck", "truck").Replace("blackrock", "").Replace("_withsnow", "").Replace("doorandsnow_", "door_");
            return n.Replace("snow_top", "topsnow").Replace("trn_", "obj_");
        }

        static void Load()
        {
            if (looks != null) return;
            looks = new Dictionary<string, List<Node>>();
            try
            {
                using (Stream st = typeof(TruckLook).Assembly.GetManifestResourceStream("WorkingVehicles.trucks.txt"))
                using (var rd = new StreamReader(st))
                {
                    List<Node> cur = null;
                    string l;
                    while ((l = rd.ReadLine()) != null)
                    {
                        string[] q = l.Split('\t');
                        if (q[0] == "V") { looks[q[1]] = cur = new List<Node>(); continue; }
                        if (q[0] != "N" || cur == null) continue;
                        var n = new Node { path = q[1], key = q[2], mesh = q[5], mats = q[6], col = q[7], rot = Quaternion.identity, scale = Vector3.one };
                        int.TryParse(q[3], out n.layer);
                        string[] p = q[4].Split(' ');
                        if (p.Length == 10)
                        {
                            float[] v = Array.ConvertAll(p, s => float.Parse(s, CultureInfo.InvariantCulture));
                            n.pos = new Vector3(v[0], v[1], v[2]);
                            n.rot = new Quaternion(v[3], v[4], v[5], v[6]);
                            n.scale = new Vector3(v[7], v[8], v[9]);
                        }
                        cur.Add(n);
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Garage] could not read the truck list: " + e.Message); }
        }

        internal static Il2CppSystem.Object Key(string k) { return new Il2CppSystem.Object(Il2CppInterop.Runtime.IL2CPP.ManagedStringToIl2Cpp(k)); }

        /// <summary>"mesh name@asset" -> the mesh, loaded from the game.</summary>
        internal static Mesh GetMesh(string what)
        {
            int at = what.IndexOf('@');
            string name = what.Substring(0, at), file = what.Substring(at + 1).Replace("~", "Assets/ArtAssets/Env/Objects/");
            Dictionary<string, Mesh> m;
            Mesh r;
            if (models.TryGetValue(file, out m) && m.TryGetValue(name, out r) && r != null) return r;
            models[file] = m = new Dictionary<string, Mesh>();
            GameObject go = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<GameObject>(Key(file)).WaitForCompletion();
            if (go != null)
                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                    if (mf != null && mf.sharedMesh != null) m[mf.sharedMesh.name] = mf.sharedMesh;
            return m.TryGetValue(name, out r) ? r : null;
        }

        internal static Material GetPaint(string what)
        {
            string file = what.Replace("!", "Assets/ArtAssets/Materials/Unique/");
            Material r;
            if (paints.TryGetValue(file, out r) && r != null) return r;
            r = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Material>(Key(file)).WaitForCompletion();
            paints[file] = r;
            return r;
        }

        static void Index(Transform t, string key, Dictionary<string, Transform> map)
        {
            var used = new Dictionary<string, int>();
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                string n = Norm(c.name);
                int dup;
                used.TryGetValue(n, out dup);
                used[n] = dup + 1;
                string k = (key == "" ? "" : key + "/") + n + (dup > 0 ? "#" + dup : "");
                map[k] = c;
                Index(c, k, map);
            }
        }

        /// <summary>Is this truck in the list?</summary>
        public static bool Knows(string family) { Load(); return looks.ContainsKey(LookOf(family)); }

        /// <summary>
        /// Gives 'copy' (a sleeping copy of any truck) the look of 'family'. False if that truck is not in the list or a piece could not be
        /// loaded: everything is loaded before touching the copy, so it is never left half done.
        /// </summary>
        public static bool Apply(GameObject copy, string family)
        {
            Load();
            List<Node> nodes;
            if (!looks.TryGetValue(LookOf(family), out nodes)) return false;

            var meshes = new Dictionary<Node, Mesh>();
            var cols = new Dictionary<Node, Mesh>();
            var mats = new Dictionary<Node, Material[]>();
            foreach (Node n in nodes)
            {
                if (n.mesh != "-")
                {
                    Mesh m = GetMesh(n.mesh);
                    if (m == null) { MelonLoader.MelonLogger.Warning("[Garage] look of '" + family + "': mesh not found: " + n.mesh); return false; }
                    meshes[n] = m;
                    string[] q = n.mats.Split('|');
                    var a = new Material[q.Length];
                    for (int i = 0; i < q.Length; i++)
                    {
                        a[i] = GetPaint(q[i]);
                        if (a[i] == null) { MelonLoader.MelonLogger.Warning("[Garage] look of '" + family + "': paint not found: " + q[i]); return false; }
                    }
                    mats[n] = a;
                }
                if (n.col != "-") { Mesh m = GetMesh(n.col); if (m != null) cols[n] = m; }
            }

            Transform root = copy.transform;
            var map = new Dictionary<string, Transform>();
            Index(root, "", map);
            map[""] = root;

            // the levels of detail are not used: one truck, always with its best meshes
            foreach (LODGroup g in copy.GetComponentsInChildren<LODGroup>(true)) if (g != null) UnityEngine.Object.DestroyImmediate(g);

            var kept = new HashSet<int>();      // renderers and colliders of the original
            var own = new HashSet<int>();       // objects of the original
            own.Add(root.GetInstanceID());
            foreach (Node n in nodes)
            {
                Transform t;
                if (!map.TryGetValue(n.key, out t) || t == null)
                {
                    int s = n.key.LastIndexOf('/');
                    Transform parent;
                    if (!map.TryGetValue(s < 0 ? "" : n.key.Substring(0, s), out parent) || parent == null) continue;
                    var go = new GameObject(n.path.Substring(n.path.LastIndexOf('/') + 1));
                    t = go.transform;
                    t.SetParent(parent, false);
                    map[n.key] = t;
                }
                own.Add(t.GetInstanceID());
                if (n.key != "")
                {
                    t.localPosition = n.pos; t.localRotation = n.rot; t.localScale = n.scale;
                    t.gameObject.layer = n.layer;
                }
                Mesh m;
                if (meshes.TryGetValue(n, out m))
                {
                    MeshFilter f = t.GetComponent<MeshFilter>();
                    if (f == null) f = t.gameObject.AddComponent<MeshFilter>();
                    MeshRenderer r = t.GetComponent<MeshRenderer>();
                    if (r == null) r = t.gameObject.AddComponent<MeshRenderer>();
                    f.sharedMesh = m;
                    r.sharedMaterials = mats[n];
                    r.enabled = true;
                    t.gameObject.SetActive(true);
                    kept.Add(r.GetInstanceID());
                }
                if (cols.TryGetValue(n, out m))
                {
                    MeshCollider c = t.GetComponent<MeshCollider>();
                    if (c == null) c = t.gameObject.AddComponent<MeshCollider>();
                    c.sharedMesh = m;
                    kept.Add(c.GetInstanceID());
                }
            }

            // what is left of the other truck's body
            var emptied = new List<Transform>();
            foreach (MeshRenderer r in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null || kept.Contains(r.GetInstanceID())) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                emptied.Add(r.transform);
                UnityEngine.Object.DestroyImmediate(r);
                if (f != null) UnityEngine.Object.DestroyImmediate(f);
            }
            foreach (MeshCollider c in copy.GetComponentsInChildren<MeshCollider>(true))
                if (c != null && !c.isTrigger && !kept.Contains(c.GetInstanceID())) { emptied.Add(c.transform); UnityEngine.Object.DestroyImmediate(c); }

            // and the objects that held it: empty ones with the same names (e.g. a second "engine") would confuse the searches by name
            int gone = 0;
            foreach (Transform e in emptied)
            {
                Transform t = e;
                while (t != null && !own.Contains(t.GetInstanceID()) && t.childCount == 0 && t.GetComponents<Component>().Length == 1)
                {
                    Transform parent = t.parent;
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                    gone++;
                    t = parent;
                }
            }
            MelonLoader.MelonLogger.Msg("[Garage] original look of '" + family + "' built on '" + copy.name + "': " + meshes.Count + " pieces, " + cols.Count + " colliders, " + gone + " empty objects removed");
            return true;
        }
    }
}