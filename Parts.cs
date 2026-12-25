using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>The engine parts (besides the battery, which is a game item).</summary>
    internal static class Parts
    {
        public const int Count = 15;
        /// <summary>Parts saved by versions before 1.5.0 (the first six keep their numbers; 1.5.x saved twelve, the fan came in 1.6.0, the turbo in 1.8.31, the glow plugs in 1.8.32).</summary>
        public const int OldCount = 6;
        public const int Alternator = 0, SparkPlugs = 1, Cables = 2, Cap = 3, Head = 4, Gasket = 5,
                         Camshaft = 6, TimingBelt = 7, TimingCover = 8, AccBelt = 9, AcCompressor = 10, Starter = 11, Fan = 12,
                         Turbo = 13, GlowPlugs = 14;    // the prison bus's diesel inline 6 only (always the LAST slots: the lists of the other vehicles just stop before them)

        // ---- part TYPES (what an item, a dropped part or a part in the pack is). 0..Count-1: the parts of the trucks and cars, plus the
        //      bus-only turbo and glow plugs; Count + slot: the bus's own version of a shared slot (its diesel engine is another engine:
        //      "truck" parts, injectors instead of spark plugs, injection lines instead of ignition wires). A slot of a vehicle takes the
        //      type TypeOf(slot, kind of engine) and nothing else. From V8First on, the same for the engines of the mod's own vehicles, one
        //      after the other (the numbers are saved: a new engine goes at the end).
        public const int V8First = Count + Turbo;
        public const int TypeCount = V8First + 4 * Turbo;

        /// <summary>Kinds of engine: the 4-cylinder of the trucks and cars, the bus's diesel, and those of the mod's own vehicles: the V8 of the
        /// cars, the two-stroke single of the snowmobile, the petrol inline six of the old pickups and the estate, the fuel-injected V8 of the cars of around 1990.</summary>
        public const int Four = 0, Diesel = 1, Eight = 2, Stroke = 3, Six = 4, Modern = 5;

        /// <summary>The first part type of an engine.</summary>
        static int First(int kind) { return kind == Diesel ? Count : kind >= Eight ? V8First + (kind - Eight) * Turbo : 0; }
        public static int KindOf(int type) { return type >= V8First ? Eight + (type - V8First) / Turbo : type >= Turbo ? Diesel : Four; }
        public static int Slot(int type) { return type >= Count ? type - First(KindOf(type)) : type; }
        public static bool BusType(int type) { return KindOf(type) == Diesel; }
        public static int TypeOf(int slot, int kind) { return slot >= Turbo || kind == Four ? slot : slot + First(kind); }

        public static readonly string[] Names =
        {
            "Alternador", "Bujías", "Cables de encendido", "Tapa de balancín", "Culata", "Junta de culata",
            "Árbol de levas", "Correa de distribución", "Tapa de distribución", "Correa de accesorios", "Compresor de A/C", "Motor de arranque", "Ventilador",
            "Turbo", "Calentadores",
            "Alternador de camión", "Inyectores", "Líneas de inyección", "Tapa de balancín de camión", "Culata de camión", "Junta de culata de camión",
            "Árbol de levas de camión", "Correa de distribución de camión", "Tapa de distribución de camión", "Correa de accesorios de camión",
            "Compresor de aire (frenos)", "Motor de arranque de camión", "Ventilador de camión",
            "Alternador V8", "Bujías V8", "Cables de encendido V8", "Tapas de válvulas V8", "Culatas V8", "Juntas de culata V8",
            "Balancines V8", "Cadena de distribución V8", "Tapa de distribución V8", "Correas de accesorios V8", "Compresor de A/C V8", "Motor de arranque V8", "Ventilador V8",
            "Magneto de moto", "Bujía de moto", "Bobina de moto", "Campana de aire de moto", "Culata de moto", "Junta de culata de moto",
            "Cilindro de moto", "Correa de moto", "Guarda de correa de moto", "Escape de moto", "Carburador de moto", "Arranque a cuerda de moto", "Turbina de aire de moto",
            "Dínamo L6", "Bujías L6", "Cables de encendido L6", "Tapa de válvulas L6", "Culata L6", "Junta de culata L6",
            "Balancines L6", "Cadena de distribución L6", "Tapa de distribución L6", "Correa de accesorios L6", "Bomba de agua L6", "Motor de arranque L6", "Ventilador L6",
            "Alternador V8 inyección", "Bujías V8 inyección", "Bobinas y cables V8 inyección", "Tapas de válvulas V8 inyección", "Culatas V8 inyección", "Juntas de culata V8 inyección",
            "Balancines V8 inyección", "Cadena de distribución V8 inyección", "Tapa de distribución V8 inyección", "Correa de accesorios V8 inyección", "Compresor de A/C V8 inyección", "Motor de arranque V8 inyección", "Ventilador V8 inyección"
        };

        public static readonly string[] NameIn =
        {
            "Alternator", "Spark plugs", "Ignition wires", "Valve cover", "Cylinder head", "Head gasket",
            "Camshaft", "Timing belt", "Timing cover", "Accessory belt", "A/C compressor", "Starter motor", "Fan",
            "Turbo", "Glow plugs",
            "Truck alternator", "Injectors", "Injection lines", "Truck valve cover", "Truck cylinder head", "Truck head gasket",
            "Truck camshaft", "Truck timing belt", "Truck timing cover", "Truck accessory belt",
            "Air brake compressor", "Truck starter motor", "Truck fan",
            "V8 alternator", "V8 spark plugs", "V8 ignition wires", "V8 valve covers", "V8 cylinder heads", "V8 head gaskets",
            "V8 rocker arms", "V8 timing chain", "V8 timing cover", "V8 accessory belts", "V8 A/C compressor", "V8 starter motor", "V8 fan",
            "Snowmobile magneto", "Snowmobile spark plug", "Snowmobile ignition coil", "Snowmobile fan shroud", "Snowmobile cylinder head", "Snowmobile head gasket",
            "Snowmobile cylinder", "Snowmobile drive belt", "Snowmobile belt guard", "Snowmobile exhaust", "Snowmobile carburetor", "Snowmobile recoil starter", "Snowmobile cooling fan",
            "Inline-6 generator", "Inline-6 spark plugs", "Inline-6 ignition wires", "Inline-6 valve cover", "Inline-6 cylinder head", "Inline-6 head gasket",
            "Inline-6 rocker arms", "Inline-6 timing chain", "Inline-6 timing cover", "Inline-6 accessory belt", "Inline-6 water pump", "Inline-6 starter motor", "Inline-6 fan",
            "Injected V8 alternator", "Injected V8 spark plugs", "Injected V8 coils and wires", "Injected V8 valve covers", "Injected V8 cylinder heads", "Injected V8 head gaskets",
            "Injected V8 rocker arms", "Injected V8 timing chain", "Injected V8 timing cover", "Injected V8 accessory belt", "Injected V8 A/C compressor", "Injected V8 starter motor", "Injected V8 fan"
        };

        /// <summary>The part exists on that engine: the turbo and glow plugs only on the bus's diesel; every other slot on all of them.</summary>
        public static bool Fits(int i, bool bus) { return i < Turbo || bus; }

        /// <summary>How many parts the engine has (the bus-only ones are the last: the other vehicles stop before them).</summary>
        public static int CountFor(bool bus) { return bus ? Count : Turbo; }

        /// <summary>Name of a part type (item, dropped part).</summary>
        public static string NameOf(int type)
        {
            return L.En ? NameIn[type] : Names[type];
        }

        /// <summary>Name of a slot of an engine (the bus and the mod's own cars carry parts of their own).</summary>
        public static string NameFor(int slot, int kind) { return NameOf(TypeOf(slot, kind)); }

        // What each part sits on: to install it these must be in place, and to remove one of them this part must come off first.
        public static readonly int[][] Needs =
        {
            /* Alternator   */ new int[0],
            /* SparkPlugs   */ new[] { Head },
            /* Cables       */ new[] { SparkPlugs },
            /* Cap          */ new[] { Head },
            /* Head         */ new[] { Gasket },
            /* Gasket       */ new int[0],
            /* Camshaft     */ new[] { Head },
            /* TimingBelt   */ new[] { Camshaft },
            /* TimingCover  */ new int[0],
            /* AccBelt      */ new[] { Alternator, AcCompressor },
            /* AcCompressor */ new int[0],
            /* Starter      */ new int[0],
            /* Fan          */ new int[0],
            /* Turbo        */ new int[0],
            /* GlowPlugs    */ new[] { Head },
        };

        /// <summary>What a part sits on, in that engine: the V8's chain turns the camshaft inside the block, it has nothing to do with the rocker arms;
        /// its belts run on the crankshaft's pulley, which comes off with the timing cover (on the others the cover ends above the pulley). On the
        /// two-stroke the gasket, the exhaust and the carburetor are bolted to the cylinder (slot Camshaft), the fan to the magneto's flywheel. The inline
        /// six is as the V8, with its fan bolted on the water pump (slot AcCompressor).</summary>
        public static int[] NeedsOf(int p, int kind)
        {
            if ((kind == Eight || kind == Six || kind == Modern) && p == TimingBelt) return None;
            if ((kind == Eight || kind == Six || kind == Modern) && p == AccBelt) return NeedsBeltsV8;
            if (kind == Six && p == Fan) return OnPump;
            if (kind == Stroke)
                switch (p)
                {
                    case Gasket: case AccBelt: case AcCompressor: return OnCylinder;
                    case Fan: return OnFlywheel;
                    case Camshaft: case TimingBelt: return None;
                }
            return Needs[p];
        }
        static readonly int[] None = new int[0], NeedsBeltsV8 = { Alternator, AcCompressor, TimingCover }, OnCylinder = { Camshaft }, OnFlywheel = { Alternator }, OnPump = { AcCompressor };

        // What is in the way of a part without holding it: it must be out both to take the part off and to put it back
        // (the valve cover over the camshaft, the timing cover over the belt, the accessory belt over the timing cover, the fan over the accessory belt).
        static readonly int[][] Over =
        {
            new int[0], new int[0], new int[0], new int[0], new int[0], new int[0],
            /* Camshaft    */ new[] { Cap },
            /* TimingBelt  */ new[] { TimingCover },
            /* TimingCover */ new[] { AccBelt },
            /* AccBelt     */ new[] { Fan },
            new int[0], new int[0], new int[0],
            /* Turbo       */ new int[0],
            /* GlowPlugs   */ new int[0],
        };

        /// <summary>What is in the way of a part, in that engine: on the two-stroke the lead of the coil goes over its shroud, the belt has its guard, the
        /// recoil starter covers the fan.</summary>
        public static int[] OverOf(int p, int kind)
        {
            if (kind != Stroke) return Over[p];
            return p == Cap ? OverShroud : p == TimingBelt ? Over[TimingBelt] : p == Fan ? OverFan : None;
        }
        static readonly int[] OverShroud = { Cables }, OverFan = { Starter };

        /// <summary>The engine starts and runs without it (the A/C, the belt that drives the alternator, the timing cover, the fan;
        /// the bus without its turbo runs too, only with less power). The glow plugs are NOT optional: a cold diesel does not start without them.
        /// The two-stroke runs without its drive belt (but does not move), its guard, its shroud, its fan and its exhaust (with less power).
        /// The inline six runs without its water pump, but its heater does not.</summary>
        public static bool Optional(int i, int kind)
        {
            if (kind == Stroke) return i == Cap || i == TimingBelt || i == TimingCover || i == AccBelt || i == Fan;
            return i == TimingCover || i == AccBelt || i == AcCompressor || i == Fan || i == Turbo;
        }

        /// <summary>The parts that have to come off before 'p' can (installed ones only, if 'installed' is given).</summary>
        public static List<int> Blocking(int p, float[] installed, int kind)
        {
            var r = new List<int>();
            for (int j = 0; j < Count; j++)
            {
                if (j == p) continue;
                if (installed != null && (j >= installed.Length || installed[j] < 0f)) continue;
                if (Array.IndexOf(NeedsOf(j, kind), p) >= 0 || Array.IndexOf(OverOf(p, kind), j) >= 0) r.Add(j);
            }
            return r;
        }

        /// <summary>The parts that have to be in place before 'p' can be installed and are not.</summary>
        public static int MissingBase(int p, float[] installed, int kind)
        {
            foreach (int b in NeedsOf(p, kind)) if (installed == null || b >= installed.Length || installed[b] < 0f) return b;
            return -1;
        }

        /// <summary>A part list saved by an older version (six parts): the new ones are added, installed, with the wear this vehicle always gets.</summary>
        public static float[] Upgrade(float[] c, Vector3 orig)
        {
            if (c == null || c.Length >= Count) return c;
            float[] init = Initial(orig);
            var r = new float[Count];
            for (int i = 0; i < Count; i++) r[i] = i < c.Length ? c[i] : i >= Turbo ? -2f : Mathf.Max(0.45f, init[i]);   // -2: saved before that bus part existed (GetVeh decides)
            return r;
        }

        public const float Min = 0.20f;       // below this the part is useless
        /// <summary>Parts never wear below this: at 0 % the game marks an item as worn out for good and hides its Repair button.</summary>
        public const float Floor = 0.01f;
        public const float Worn = 0.50f;      // below this the engine starts worse

        /// <summary>Initial state of a truck that hasn't been saved yet: everything installed, with different wear (always the same for the same truck).</summary>
        public static float[] Initial(Vector3 orig)
        {
            var rnd = new System.Random(unchecked((int)(orig.x * 100f) * 73856093 ^ (int)(orig.z * 100f) * 19349663));
            var c = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                double u = rnd.NextDouble();
                c[i] = u < 0.12 ? (float)(0.05 + rnd.NextDouble() * 0.14) : (float)(0.35 + rnd.NextDouble() * 0.65);
            }
            c[Turbo] = -1f;          // only the bus has them (InitialBus)
            c[GlowPlugs] = -1f;
            return c;
        }

        /// <summary>The prison bus as you find it: it has sat in the yard for years. The turbo and the glow plugs are broken (they have to be
        /// repaired at a workbench: without glow plugs it does not start), and the rest is worn but works: its parts exist nowhere else.
        /// (The battery is missing too, like on every vehicle.)</summary>
        public static float[] InitialBus(Vector3 orig)
        {
            float[] c = Initial(orig);
            var rnd = new System.Random(unchecked((int)(orig.z * 100f) * 83492791 ^ (int)(orig.x * 100f) * 2654435));
            for (int i = 0; i < Turbo; i++) c[i] = Mathf.Clamp(c[i] < 0f ? 0.6f : c[i], 0.26f, 0.80f);
            c[Turbo] = (float)(0.06 + rnd.NextDouble() * 0.08);                 // 6..14 %: useless until repaired
            c[GlowPlugs] = (float)(0.04 + rnd.NextDouble() * 0.08);             // 4..12 %
            c[SparkPlugs] = (float)(0.30 + rnd.NextDouble() * 0.15);            // injectors
            c[Cables] = (float)(0.28 + rnd.NextDouble() * 0.15);                // injection lines
            c[Starter] = (float)(0.30 + rnd.NextDouble() * 0.15);
            c[AccBelt] = (float)(0.30 + rnd.NextDouble() * 0.15);
            return c;
        }

        /// <summary>
        /// The mod's own vehicles, as they are found: a matter of luck, different in every saved game. Each one had a better or a worse life, and with
        /// it come more or fewer parts that are worn (below 50 %) or useless until repaired at a workbench (below 20 %). Nothing is missing: the
        /// parts of their engines exist nowhere else.
        /// </summary>
        public static float[] InitialOwn()
        {
            var rnd = new System.Random(Guid.NewGuid().GetHashCode());
            var c = new float[Count];
            double life = rnd.NextDouble(), useless = 0.03 + 0.20 * life, worn = 0.12 + 0.28 * life;       // on average 2 useless and 3 or 4 worn out of 13
            for (int i = 0; i < Count; i++)
            {
                double u = rnd.NextDouble(), r = rnd.NextDouble();
                c[i] = (float)(u < useless ? 0.05 + r * 0.14 : u < useless + worn ? 0.21 + r * 0.28 : 0.50 + r * 0.38);
            }
            c[Turbo] = -1f;
            c[GlowPlugs] = -1f;
            return c;
        }

        /// <summary>How the engine of a vehicle nobody has touched yet is.</summary>
        public static float[] InitialFor(Veh v) { return v.isBus ? InitialBus(v.orig) : v.own != null ? InitialOwn() : Initial(v.orig); }

        public static string Pct(float c) { return Mathf.RoundToInt(Mathf.Clamp01(c) * 100f) + "%"; }
    }

    internal class Loose
    {
        public int type;
        public float condition;
        public string scene;
        public Vector3 pos;
        public GameObject go;
    }

    internal class InPack
    {
        public int type;
        public float condition;
    }

    /// <summary>
    /// The parts the player carries ("pack") and the ones left on the ground, per saved game.
    /// Saved in UserData\WorkingVehicles_parts.txt (old name: CamionetaConducible_piezas.txt, migrated automatically).
    /// </summary>
    internal static class Storage
    {
        public static readonly List<InPack> pack = new List<InPack>();
        public static readonly List<Loose> ground = new List<Loose>();
        static string slotLoaded, said;

        /// <summary>A game was loaded: read again what goes with it.</summary>
        public static void Revert() { slotLoaded = null; }

        static string FilePath { get { return Cfg.DataFile("WorkingVehicles_parts.txt", "CamionetaConducible_piezas.txt", 1); } }
        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static string S(float f) { return f.ToString("R", CultureInfo.InvariantCulture); }

        /// <summary>Loads the data of the current saved game (if the game changed, reads again).</summary>
        public static void Ensure(string slot)
        {
            if (slotLoaded == slot) return;
            bool again = said == slot;
            if (!again) MelonLoader.MelonLogger.Msg("[Parts] saved game '" + slot + "' (before: '" + (said ?? "none") + "')");
            slotLoaded = said = slot;
            foreach (Loose s in ground) if (s.go != null) UnityEngine.Object.Destroy(s.go);
            pack.Clear();
            ground.Clear();
            try
            {
                if (!SavedFiles.Exists(FilePath)) return;
                foreach (string line in SavedFiles.Read(FilePath))
                {
                    string[] p = line.Split('|');
                    if (p.Length < 4 || p[1] != slot) continue;
                    int type = int.Parse(p[2], CultureInfo.InvariantCulture);
                    if (type < 0 || type >= Parts.TypeCount) continue;
                    float condition = Mathf.Clamp01(F(p[3]));
                    if (p[0] == "M") pack.Add(new InPack { type = type, condition = condition });
                    else if (p[0] == "S" && p.Length == 6)
                    {
                        string[] q = p[5].Split(';');
                        ground.Add(new Loose { type = type, condition = condition, scene = p[4], pos = new Vector3(F(q[0]), F(q[1]), F(q[2])) });
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("Could not read the saved parts: " + e.Message); }
            if (!again) MelonLoader.MelonLogger.Msg("[Parts] loaded: " + pack.Count + " in the pack, " + ground.Count + " on the ground");
        }

        public static void Save(string slot)
        {
            try
            {
                var otherSet = new List<string>();
                if (SavedFiles.Exists(FilePath))
                    foreach (string line in SavedFiles.Read(FilePath))
                    {
                        string[] p = line.Split('|');
                        if (p.Length >= 2 && p[1] != slot) otherSet.Add(line);
                    }
                foreach (InPack m in pack) otherSet.Add("M|" + slot + "|" + m.type + "|" + S(m.condition));
                foreach (Loose s in ground)
                    otherSet.Add("S|" + slot + "|" + s.type + "|" + S(s.condition) + "|" + s.scene + "|" + S(s.pos.x) + ";" + S(s.pos.y) + ";" + S(s.pos.z));
                if (otherSet.Count == 0 && !SavedFiles.Exists(FilePath)) return;
                SavedFiles.Write(FilePath, otherSet);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("Could not save the parts: " + e.Message); }
        }

        /// <summary>Takes the part of that type with the best condition out of the pack. Returns -1 if there is none.</summary>
        public static float TakeBest(int type)
        {
            int best = -1;
            for (int i = 0; i < pack.Count; i++)
                if (pack[i].type == type && (best < 0 || pack[i].condition > pack[best].condition)) best = i;
            if (best < 0) return -1f;
            float c = pack[best].condition;
            pack.RemoveAt(best);
            return c;
        }

        public static int HowMany(int type)
        {
            int n = 0;
            foreach (InPack m in pack) if (m.type == type) n++;
            return n;
        }

        public static string Summary()
        {
            if (pack.Count == 0) return L.T("vacía", "empty");
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < pack.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(Parts.NameOf(pack[i].type)).Append(' ').Append(Parts.Pct(pack[i].condition));
            }
            return sb.ToString();
        }
    }
}
