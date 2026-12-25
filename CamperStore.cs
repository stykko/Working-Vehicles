using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>A motorhome installed on a truck. 'key' = the truck: "g:&lt;garage id&gt;" or "o:x;y;z" (original position of a game truck).</summary>
    internal class CamperData
    {
        public string slot, key;
        public string uid;                  // the motorhome's own id: its interior is saved by the game under this name
        public int items;                   // things left inside (counted when the player leaves and when the game saves)
        public bool hasRoom;                // where its room is, inside the interior scene (fixed after the first visit)
        public Vector3 room;
        public string legacy = "";          // contents of the wardrobe and pantry of version 1.1.0, put on the floor at the next visit
        public bool bus;                    // the prison bus's motorhome: its door is in the cage behind the driver, its room is larger

        public static string NewUid() { return Guid.NewGuid().ToString("N").Substring(0, 12); }
    }

    /// <summary>The player is inside a motorhome: where to go back when leaving (saved with the game).</summary>
    internal class CamperInside
    {
        public string slot, key, uid, outScene, outSave;
        public Vector3 exit;
        public float yaw;
        public bool hasExit2;               // the bus: a second way out, by its rear door (outside, behind the bus)
        public Vector3 exit2;
        public float yaw2;
        public bool legacy;                 // a mark of version 1.1.0 (room built in the sky over the truck)
        public Vector3 legacyRoom;
    }

    /// <summary>
    /// Motorhome data, per saved game, in UserData\WorkingVehicles_campers.txt. Like the rest of the mod's data it is only written
    /// when the game saves (and read again when a game is loaded), so quitting without saving goes back to the last save.
    /// What is inside the motorhome is saved by the game itself, with its interior scene.
    /// </summary>
    internal static class CamperStore
    {
        static readonly List<CamperData> list = new List<CamperData>();
        static readonly List<CamperInside> inside = new List<CamperInside>();
        static readonly Dictionary<string, float> hours = new Dictionary<string, float>();
        static bool loaded;
        static string FilePath { get { return Cfg.UserFile("WorkingVehicles_campers.txt"); } }

        static string B(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? "")); }
        static string U(string s) { try { return Encoding.UTF8.GetString(Convert.FromBase64String(s ?? "")); } catch (Exception) { return ""; } }
        static string V(Vector3 v) { return Persistence.S(v.x) + ";" + Persistence.S(v.y) + ";" + Persistence.S(v.z); }
        static Vector3 V(string s) { string[] q = s.Split(';'); return new Vector3(Persistence.F(q[0]), Persistence.F(q[1]), Persistence.F(q[2])); }

        static string Join(string a, string b)
        {
            if (string.IsNullOrEmpty(a)) return b ?? "";
            if (string.IsNullOrEmpty(b)) return a;
            return a + "," + b;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!SavedFiles.Exists(FilePath)) return;
                foreach (string line in SavedFiles.Read(FilePath))
                {
                    try
                    {
                        string[] p = line.Split('|');
                        if (p[0] == "C2" && p.Length >= 9)
                            list.Add(new CamperData { slot = p[1], key = p[2], uid = p[3], items = int.Parse(p[4]), hasRoom = p[5] == "1", room = V(p[6]), legacy = U(p[7]), bus = p.Length >= 10 && p[8] == "1" });
                        else if (p[0] == "C" && p.Length == 8)      // version 1.1.0: the wardrobe and pantry go to the floor of the new interior
                            list.Add(new CamperData { slot = p[1], key = p[2], uid = CamperData.NewUid(), legacy = Join(U(p[5]), U(p[6])) });
                        else if (p[0] == "I2" && p.Length >= 9)
                            {
                            var m = new CamperInside { slot = p[1], key = p[2], uid = p[3], outScene = p[4], outSave = p[5], exit = V(p[6]), yaw = Persistence.F(p[7]) };
                            if (p.Length >= 11 && p[8].Length > 0) { m.hasExit2 = true; m.exit2 = V(p[8]); m.yaw2 = Persistence.F(p[9]); }
                            inside.Add(m);
                        }
                        else if (p[0] == "I" && p.Length == 8)
                            inside.Add(new CamperInside { slot = p[1], key = p[2], outScene = p[3], legacy = true, legacyRoom = V(p[4]), exit = V(p[5]), yaw = Persistence.F(p[6]) });
                        else if (p[0] == "H" && p.Length == 3)
                            hours[p[1]] = Persistence.F(p[2]);
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] could not read the motorhome data: " + e.Message); }
        }

        /// <summary>Writes everything (called when the game saves).</summary>
        public static void Confirm()
        {
            Load();
            try
            {
                var l = new List<string>();
                foreach (CamperData d in list)
                    l.Add("C2|" + d.slot + "|" + d.key + "|" + d.uid + "|" + d.items + "|" + (d.hasRoom ? "1" : "0") + "|" + V(d.room) + "|" + B(d.legacy) + "|" + (d.bus ? "1" : "0") + "|");
                foreach (CamperInside m in inside)
                {
                    if (m.legacy) l.Add("I|" + m.slot + "|" + m.key + "|" + m.outScene + "|" + V(m.legacyRoom) + "|" + V(m.exit) + "|" + Persistence.S(m.yaw) + "|");
                    else l.Add("I2|" + m.slot + "|" + m.key + "|" + m.uid + "|" + m.outScene + "|" + m.outSave + "|" + V(m.exit) + "|" + Persistence.S(m.yaw) + "|"
                                + (m.hasExit2 ? V(m.exit2) + "|" + Persistence.S(m.yaw2) + "|" : ""));
                }
                foreach (KeyValuePair<string, float> kv in hours)
                    if (kv.Value > 0f) l.Add("H|" + kv.Key + "|" + Persistence.S(kv.Value));
                SavedFiles.Write(FilePath, l);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] could not save the motorhome data: " + e.Message); }
        }

        /// <summary>A game was loaded: what was not saved is discarded.</summary>
        public static void Revert()
        {
            list.Clear(); inside.Clear(); hours.Clear();
            loaded = false;
            Load();
        }

        public static CamperData Find(string slot, string key)
        {
            Load();
            if (key == null) return null;
            foreach (CamperData d in list) if (d.slot == slot && SameKey(d.key, key)) return d;
            return null;
        }

        public static CamperData FindUid(string slot, string uid)
        {
            Load();
            if (string.IsNullOrEmpty(uid)) return null;
            foreach (CamperData d in list) if (d.slot == slot && d.uid == uid) return d;
            return null;
        }

        /// <summary>Same truck? Garage ids must match exactly; original trucks by position (within a meter, like the rest of the mod).</summary>
        static bool SameKey(string a, string b)
        {
            if (a == b) return true;
            if (a == null || b == null || !a.StartsWith("o:") || !b.StartsWith("o:")) return false;
            try { return (V(a.Substring(2)) - V(b.Substring(2))).sqrMagnitude < 1f; }
            catch (Exception) { return false; }
        }

        public static void Add(CamperData d) { Load(); if (string.IsNullOrEmpty(d.uid)) d.uid = CamperData.NewUid(); list.Add(d); }
        public static void Remove(CamperData d) { Load(); list.Remove(d); }

        /// <summary>The truck got a new identity (an original truck stored in the garage): its motorhome goes with it.</summary>
        public static void Rekey(string slot, string oldKey, string newKey)
        {
            CamperData d = Find(slot, oldKey);
            if (d != null) { d.key = newKey; MelonLoader.MelonLogger.Msg("[Camper] motorhome moved from " + oldKey + " to " + newKey); }
            foreach (CamperInside m in inside) if (m.slot == slot && SameKey(m.key, oldKey)) m.key = newKey;
        }

        public static float CraftHours(string slot) { Load(); float h; return hours.TryGetValue(slot, out h) ? h : 0f; }
        public static void SetCraftHours(string slot, float h) { Load(); hours[slot] = Mathf.Max(0f, h); }

        public static CamperInside Inside(string slot)
        {
            Load();
            foreach (CamperInside m in inside) if (m.slot == slot) return m;
            return null;
        }

        public static void SetInside(CamperInside m)
        {
            Load();
            inside.RemoveAll(x => x.slot == m.slot);
            inside.Add(m);
        }

        public static void ClearInside(string slot) { Load(); inside.RemoveAll(x => x.slot == slot); }

        public static string KeyOrig(Vector3 orig) { return "o:" + V(orig); }

        // ------------------------------------------------------------------ items of version 1.1.0
        // Each item was saved the same way the game saves it (GearItem.SerializeToString) with the name of its prefab.

        public static int Count(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return 0;
            return packed.Split(',').Length;
        }

        /// <summary>Recreates those items on the floor, in rows, from 'start' toward +x / +z of the room.</summary>
        public static int UnpackOnFloor(string packed, Transform room, Vector3 start)
        {
            if (string.IsNullOrEmpty(packed) || room == null) return 0;
            int ok = 0, bad = 0, n = 0;
            foreach (string it in packed.Split(','))
            {
                string[] q = it.Split(':');
                if (q.Length != 2) { bad++; continue; }
                string prefab = U(q[0]), data = U(q[1]);
                if (string.IsNullOrEmpty(prefab)) { bad++; continue; }
                try
                {
                    GearItem gi = GearItem.InstantiateAndDeserializeGearItem(prefab, data, (Transform)null, false);
                    if (gi == null) { bad++; MelonLoader.MelonLogger.Warning("[Camper] could not recreate '" + prefab + "'"); continue; }
                    Vector3 local = start + new Vector3((n % 4) * 0.35f, 0.05f, (n / 4) * 0.35f);
                    gi.transform.position = room.TransformPoint(local);
                    gi.transform.rotation = room.rotation;
                    if (!gi.gameObject.activeSelf) gi.gameObject.SetActive(true);
                    n++; ok++;
                }
                catch (Exception e) { bad++; MelonLoader.MelonLogger.Warning("[Camper] could not recreate '" + prefab + "': " + e.Message); }
            }
            MelonLoader.MelonLogger.Msg("[Camper] items of the old wardrobe / pantry put on the floor: " + ok + (bad > 0 ? ", " + bad + " lost" : ""));
            return ok;
        }
    }

    /// <summary>Textures, materials and meshes of the motorhome (the textures are embedded in the DLL, made by tools\CamperTool).</summary>
    internal static class CamperArt
    {
        static Texture2D ext, intr, busIn, win, icon;
        static Material extMat, intMat, busMat;
        static Shader lit, unlit;
        static bool searched;

        static Texture2D Load(string file, bool mips)
        {
            try
            {
                using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("WorkingVehicles." + file))
                {
                    if (st == null) { MelonLoader.MelonLogger.Warning("[Camper] missing texture " + file); return null; }
                    var ms = new MemoryStream();
                    st.CopyTo(ms);
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips);
                    if (!ImageConversion.LoadImage(t, ms.ToArray())) return null;
                    t.name = "WV_" + file;
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear;
                    t.anisoLevel = mips ? 4 : 0;
                    t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    return t;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] texture " + file + ": " + e.Message); return null; }
        }

        static void Shaders()
        {
            if (searched) return;
            searched = true;
            foreach (string n in new[] { "Legacy Shaders/Diffuse", "Standard" }) { lit = Shader.Find(n); if (lit != null) break; }
            // Sprites/Default first: unlit AND tinted by the material color (the windows get darker at night)
            foreach (string n in new[] { "Sprites/Default", "Unlit/Texture", "UI/Default", "Legacy Shaders/Self-Illumin/Diffuse" }) { unlit = Shader.Find(n); if (unlit != null) break; }
            if (unlit == null) unlit = lit;
            MelonLoader.MelonLogger.Msg("[Camper] shaders: " + (lit != null ? lit.name : "none") + " / " + (unlit != null ? unlit.name : "none"));
        }

        static Material Make(Shader s, Texture2D t, string name)
        {
            Material m;
            if (s != null) m = new Material(s);
            else m = new Material(Hood.Mat(Color.white));
            m.name = name;
            m.color = Color.white;
            if (t != null) m.mainTexture = t;
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return m;
        }

        public static Material ExtMat()
        {
            if (extMat != null) return extMat;
            Shaders();
            if (ext == null) ext = Load("camper_ext.png", true);
            extMat = Make(lit, ext, "WV_CamperBody");
            return extMat;
        }

        public static Material IntMat()
        {
            if (intMat != null) return intMat;
            Shaders();
            if (intr == null) intr = Load("camper_int.png", true);
            intMat = Make(lit, intr, "WV_CamperInside");
            return intMat;
        }

        /// <summary>The inside of the bus's motorhome: a room with a look of its own (the pickup's keeps the wooden one).</summary>
        public static Material BusMat()
        {
            if (busMat != null) return busMat;
            Shaders();
            if (busIn == null) busIn = Load("camper_bus.png", true);
            if (busIn == null) return IntMat();
            busMat = Make(lit, busIn, "WV_CamperBusInside");
            return busMat;
        }

        /// <summary>A new unlit material on the light atlas (one per room: the windows follow the daylight and the fire flickers).</summary>
        public static Material LightMat(string name)
        {
            Shaders();
            if (win == null) win = Load("camper_win.png", true);
            return Make(unlit, win, name);
        }

        /// <summary>The frosted glass, lit like any surface (dark at night): the bus's windows seen from outside.</summary>
        public static Material LitWinMat(string name)
        {
            Shaders();
            if (win == null) win = Load("camper_win.png", true);
            return Make(lit, win, name);
        }

        public static Texture2D Icon()
        {
            if (icon == null) icon = Load("camper_icon.png", false);
            return icon;
        }

        static Texture2D nails, nailsIcon;
        static Material nailsMat;

        public static Material NailsMat()
        {
            if (nailsMat != null) return nailsMat;
            Shaders();
            if (nails == null) nails = Load("camper_nails.png", true);
            nailsMat = Make(lit, nails, "WV_NailBox");
            return nailsMat;
        }

        public static Texture2D NailsIcon()
        {
            if (nailsIcon == null) nailsIcon = Load("nails_icon.png", false);
            return nailsIcon;
        }

        public static Mesh ToMesh(MeshData d, string name)
        {
            var m = new Mesh();
            m.name = name;
            if (d.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = d.v.ToArray();
            m.normals = d.n.ToArray();
            m.uv = d.uv.ToArray();
            m.subMeshCount = d.sub.Length;
            for (int s = 0; s < d.sub.Length; s++) m.SetTriangles(d.sub[s].ToArray(), s);
            m.RecalculateBounds();
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return m;
        }
    }
}
