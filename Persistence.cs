using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>What is remembered about each vehicle (per saved game).</summary>
    internal class Data
    {
        public string slot;
        public Vector3 orig, pos;
        public Quaternion rot = Quaternion.identity;
        public bool snowRemoved;
        public float steering;        // degrees; positive = to the right
        public bool isRunning;
        public float level = 1f;     // accumulated snow: 0 = clean, 1 = as the game brings it
        public float hour = -1f;     // in-game hours at the last snow update
        public bool battery;         // battery installed (trucks)
        public float batteryCondition = 1f;   // battery condition (0..1)
        public float[] parts;           // condition of each engine part (-1 = not there); null = no data
        public float fuel = 0.4f; // tank: 0..1
        public bool stored;           // in the garage: the original vehicle stays hidden
    }

    /// <summary>
    /// The files that go with a saved game, in step with the game's own. At every door the game only keeps its state in memory (a save called
    /// "autosave"); it reaches the disk later, under the name of the saved game. The mod's files wait here until then: written at once, quitting
    /// after a door left them ahead of the game (a part taken off an engine, or a motorhome kit, that never got into the saved backpack).
    /// </summary>
    internal static class SavedFiles
    {
        const string InMemory = "autosave";
        static readonly Dictionary<string, string[]> waiting = new Dictionary<string, string[]>();

        public static bool Exists(string path) { return waiting.ContainsKey(path) || File.Exists(path); }
        public static string[] Read(string path) { string[] l; return waiting.TryGetValue(path, out l) ? l : File.ReadAllLines(path); }
        public static void Write(string path, List<string> lines) { waiting[path] = lines.ToArray(); }

        public static bool IsInMemory(string name) { return string.Equals(name, InMemory, StringComparison.OrdinalIgnoreCase); }

        /// <summary>The game saved under that name: to the disk, unless it was its save in memory.</summary>
        public static void Saved(string name) { if (!IsInMemory(name)) Flush(); }

        /// <summary>The game loaded that save: one from the disk leaves aside what was waiting.</summary>
        public static void Loaded(string name) { if (!IsInMemory(name)) waiting.Clear(); }

        public static void Forget() { waiting.Clear(); }

        public static void Flush()
        {
            if (waiting.Count == 0) return;
            foreach (KeyValuePair<string, string[]> f in new List<KeyValuePair<string, string[]>>(waiting))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(f.Key));
                    File.WriteAllLines(f.Key, f.Value);
                    waiting.Remove(f.Key);
                }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Saves] could not write " + Path.GetFileName(f.Key) + ": " + e.Message); }      // it stays waiting for the next save
            }
        }
    }

    /// <summary>Which vehicle the player was sitting in (for when the game is saved and quit while inside).</summary>
    internal class Marker
    {
        public string slot;
        public Vector3 orig;
        public string door;
    }

    /// <summary>
    /// The game doesn't know we moved the vehicles, so on load it always puts them in their original place.
    /// Here the state of each vehicle (identified by its original position) is saved, per saved game, in
    /// UserData\WorkingVehicles_positions.txt (old name migrated automatically): position, rotation, snow, steering wheel and engine.
    /// </summary>
    internal static class Persistence
    {
        /// <summary>When a game is loaded, anything unsaved is discarded and the file is read again.</summary>
        public static void Revert()
        {
            list.Clear();
            loaded = false;
            Load();
            Garage.Reload();
            CamperStore.Revert();
            Bolts.Revert();
            Stations.Revert();
            Storage.Revert();
        }

        static readonly List<Data> list = new List<Data>();
        static bool loaded;
        static string FilePath { get { return Cfg.DataFile("WorkingVehicles_positions.txt", "CamionetaConducible_posiciones.txt", 0); } }

        public static string Slot()
        {
            try
            {
                string s = SaveGameSystem.GetCurrentSaveName();
                if (string.IsNullOrEmpty(s)) return "default";
                s = s.Replace('|', '_');
                int g = Generation(s);
                return g > 0 ? s + "#" + g : s;
            }
            catch (Exception) { return "default"; }
        }

        // ---- reused save names. The game names a save after a number it reuses once that save is deleted: a NEW game can get the
        // name of an old, deleted one (sandbox29...) and would inherit its vehicles, parts, fuel and loot. Each time a
        // new game begins with a name that still has data, the mod starts a new "generation" of that name: the old data is left aside.
        static Dictionary<string, int> gens;
        static string GensPath { get { return Cfg.UserFile("WorkingVehicles_saves.txt"); } }

        static int Generation(string name)
        {
            if (gens == null)
            {
                gens = new Dictionary<string, int>();
                try
                {
                    if (File.Exists(GensPath))
                        foreach (string line in File.ReadAllLines(GensPath))
                        {
                            string[] p = line.Split('|');
                            int g;
                            if (p.Length == 2 && int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out g)) gens[p[0]] = g;
                        }
                }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Saves] " + e.Message); }
            }
            int r;
            return gens.TryGetValue(name, out r) ? r : 0;
        }

        /// <summary>No saved game is being played: the game is starting, or in its main menu. The mod does nothing there (the name the game
        /// holds at that moment is not that of the game that is about to be played).</summary>
        public static bool InMenu { get { return inMenu; } }
        static bool inMenu = true;
        static bool restored;                 // since the menu, the game read a save from the disk

        /// <summary>A scene was loaded. The first one after the main menu begins a game: a saved one, or a new one.</summary>
        public static void SceneLoaded(string scene)
        {
            if (string.IsNullOrEmpty(scene) || scene == "Boot" || scene == "Empty") return;
            if (scene.StartsWith("MainMenu", StringComparison.Ordinal))
            {
                inMenu = true; restored = false;
                SavedFiles.Forget(); Revert();            // what was not saved is gone (a new game would have written it)
                return;
            }
            if (!inMenu) return;
            inMenu = false;
            try
            {
                string name = SaveGameSystem.GetCurrentSaveName();
                if (!string.IsNullOrEmpty(name) && !restored && !SaveKnown(name)) NewGame(name);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Saves] " + e.Message); }
        }

        /// <summary>The game loaded that save: what the mod had in memory goes back to what the files say.</summary>
        public static void GameLoaded(string name)
        {
            SavedFiles.Loaded(name);
            if (!SavedFiles.IsInMemory(name)) restored = true;
            Revert();
        }

        /// <summary>There is a save with that name: the game has it in its list, or its file exists.</summary>
        static bool SaveKnown(string name)
        {
            try { if (SaveGameSlots.HasSaveSlot(name)) return true; } catch (Exception) { }
            string file = null;
            try { file = SaveGameDataPC.GetFullPath(name); } catch (Exception) { }
            if (string.IsNullOrEmpty(file)) file = Path.Combine(Path.Combine(Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hinterland"), "TheLongDark"), "Survival"), name);
            return File.Exists(file);
        }

        /// <summary>A new game begins under that name: if the files still have something of an older one, a new generation of the name.</summary>
        static void NewGame(string name)
        {
            string key = name.Replace('|', '_');
            int g0 = Generation(key);
            if (!HasData(g0 > 0 ? key + "#" + g0 : key)) return;
            gens[key] = g0 + 1;
            var lines = new List<string>();
            foreach (var kv in gens) lines.Add(kv.Key + "|" + kv.Value.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(Path.GetDirectoryName(GensPath));
            File.WriteAllLines(GensPath, lines.ToArray());
            MelonLoader.MelonLogger.Msg("[Saves] new game '" + name + "' reuses the name of a deleted save: its old vehicles are left aside (data key now '" + key + "#" + gens[key] + "')");
        }

        /// <summary>Any of the mod's files still has something of the saved game with that key (its lines begin with it, some after a mark).</summary>
        static bool HasData(string slot)
        {
            foreach (string f in Directory.GetFiles(Path.GetDirectoryName(GensPath), "WorkingVehicles_*.txt"))
            {
                if (string.Equals(Path.GetFileName(f), Path.GetFileName(GensPath), StringComparison.OrdinalIgnoreCase)) continue;
                foreach (string line in File.ReadLines(f))
                {
                    int a = line.IndexOf('|');
                    if (a < 0) continue;
                    if (a == slot.Length && string.CompareOrdinal(line, 0, slot, 0, a) == 0) return true;
                    int b = line.IndexOf('|', a + 1);
                    if (b == a + 1 + slot.Length && string.CompareOrdinal(line, a + 1, slot, 0, slot.Length) == 0) return true;
                }
            }
            return false;
        }

        internal static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        internal static string S(float f) { return f.ToString("R", CultureInfo.InvariantCulture); }

        /// <summary>The part conditions as saved. A list from before 1.5.0 (six parts) gets the new parts added (see Parts.Upgrade).</summary>
        internal static float[] ReadParts(string t, Vector3 orig)
        {
            if (string.IsNullOrEmpty(t)) return null;
            string[] q = t.Split(';');
            if (q.Length < Parts.OldCount || q.Length > Parts.Count) return null;
            var r = new float[q.Length];
            for (int i = 0; i < r.Length; i++) r[i] = F(q[i]);
            return Parts.Upgrade(r, orig);
        }

        internal static string WriteParts(float[] c)
        {
            if (c == null || c.Length != Parts.Count) return "";
            var q = new string[c.Length];
            for (int i = 0; i < c.Length; i++) q[i] = S(c[i]);
            return string.Join(";", q);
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
                    string[] p = line.Split('|');
                    if (p.Length != 4 && p.Length != 5 && p.Length != 7 && p.Length != 9 && p.Length != 11 && p.Length != 12 && p.Length != 13 && p.Length != 14) continue;
                    string[] o = p[1].Split(';'), q = p[2].Split(';'), r = p[3].Split(';');
                    if (o.Length != 3 || q.Length != 3 || r.Length != 4) continue;
                    Vector3 orig = new Vector3(F(o[0]), F(o[1]), F(o[2]));
                    list.Add(new Data
                    {
                        slot = p[0],
                        orig = orig,
                        pos = new Vector3(F(q[0]), F(q[1]), F(q[2])),
                        rot = new Quaternion(F(r[0]), F(r[1]), F(r[2]), F(r[3])),
                        snowRemoved = p.Length >= 5 && p[4] == "1",
                        steering = p.Length >= 7 ? F(p[5]) : 0f,
                        isRunning = p.Length >= 7 && p[6] == "1",
                        level = p.Length >= 9 ? Mathf.Clamp01(F(p[7])) : (p.Length >= 5 && p[4] == "1" ? 0f : 1f),
                        hour = p.Length >= 9 ? F(p[8]) : -1f,
                        battery = p.Length >= 11 && p[9] == "1",
                        batteryCondition = p.Length >= 11 ? Mathf.Clamp01(F(p[10])) : 1f,
                        parts = p.Length >= 12 ? ReadParts(p[11], orig) : null,
                        fuel = p.Length >= 13 ? Mathf.Clamp01(F(p[12])) : 0.4f,
                        stored = p.Length == 14 && p[13] == "1"
                    });
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("Could not read the saved positions: " + e.Message); }
        }

        /// <summary>One of the game's own vehicles was left near this place in this saved game.</summary>
        public static bool AnyNear(string slot, Vector3 p, float dist)
        {
            Load();
            foreach (Data e in list)
                if (e.slot == slot && !e.stored && (e.pos - p).sqrMagnitude < dist * dist) return true;
            return false;
        }

        public static Data Find(string slot, Vector3 orig)
        {
            Load();
            foreach (Data e in list)
                if (e.slot == slot && (e.orig - orig).sqrMagnitude < 1f) return e;
            return null;
        }


        public static void Save(string slot, Data d)
        {
            Load();
            Data ex = Find(slot, d.orig);
            if (ex == null) { ex = new Data { slot = slot, orig = d.orig }; list.Add(ex); }
            ex.pos = d.pos; ex.rot = d.rot; ex.snowRemoved = d.snowRemoved; ex.steering = d.steering; ex.isRunning = d.isRunning; ex.level = d.level; ex.hour = d.hour; ex.battery = d.battery; ex.batteryCondition = d.batteryCondition; ex.parts = d.parts; ex.fuel = d.fuel; ex.stored = d.stored;
        }

        /// <summary>What is in memory goes to the files (see SavedFiles). It is only called when the game saves:
        /// so, if you quit without saving, the truck goes back to where it was at the last save.</summary>
        public static void Confirm()
        {
            Load();
            try
            {
                var l = new List<string>();
                foreach (Data e in list)
                    l.Add(e.slot + "|" + S(e.orig.x) + ";" + S(e.orig.y) + ";" + S(e.orig.z)
                          + "|" + S(e.pos.x) + ";" + S(e.pos.y) + ";" + S(e.pos.z)
                          + "|" + S(e.rot.x) + ";" + S(e.rot.y) + ";" + S(e.rot.z) + ";" + S(e.rot.w)
                          + "|" + (e.level < 0.5f ? "1" : "0") + "|" + S(e.steering) + "|" + (e.isRunning ? "1" : "0") + "|" + S(e.level) + "|" + S(e.hour) + "|" + (e.battery ? "1" : "0") + "|" + S(e.batteryCondition) + "|" + WriteParts(e.parts) + "|" + S(e.fuel) + "|" + (e.stored ? "1" : "0"));
                SavedFiles.Write(FilePath, l);
                Garage.Confirm();
                CamperStore.Confirm();
                Bolts.Confirm();
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("Could not save the vehicle state: " + e.Message); }
        }

    }
}
