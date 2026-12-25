using System;
using MelonLoader;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>Options. Saved in UserData\WorkingVehicles.cfg (editable with Notepad, with the game closed).</summary>
    internal static class Cfg
    {
        public static MelonPreferences_Entry<bool> Enabled, InvertTurnView, CorrectLimitView, DebugEntry, ExitOnLoad, Reports;
        public static MelonPreferences_Entry<float> VelMaxKmh, VelBackKmh, Acceleration, Braking, BrakeHand, Drag, TurnMax, Length, Width, Height, NormalGround, MarginObjects, SteeringDegrees, WheelsDegrees, SteeringForward, SteeringDown;
        // Same driving values for CARS (separate entries; start equal to the truck's)
        public static MelonPreferences_Entry<float> CarVelMaxKmh, CarVelBackKmh, CarAcceleration, CarBraking, CarBrakeHand, CarDrag, CarTurnMax, CarLength, CarWidth, CarHeight;
        /// <summary>True while the vehicle being driven is a car (set by Mod).</summary>
        public static bool CarNow;
        public static bool BusNow;      // driving the prison bus: its own values (Bus.Tune)
        public static OwnCar Own;       // driving a car of the mod's own: its sizes (OwnCar.Tune)
        public static float F(MelonPreferences_Entry<float> truck, MelonPreferences_Entry<float> car) { if (BusNow) return Bus.Tune(truck); if (Own != null) return Own.Tune(car); return (CarNow ? car : truck).Value; }
        public static MelonPreferences_Entry<string> TAccelerate, TBrake, TLeft, TRight, TBrakeHand;
        // motorhome and travel between regions (1.1.0)
        public static MelonPreferences_Entry<float> CamperKitKg, CamperCraftHours, CamperExtraWidth, CamperOffsetUp, CamperOffsetForward, NailsKg;
        public static MelonPreferences_Entry<int> CamperMetal, CamperWood, CamperCloth;
        public static MelonPreferences_Entry<string> CamperInteriorScene;

        static string folder;
        /// <summary>Where the mod keeps what belongs to the saved games (UserData; the test bench can put it elsewhere).</summary>
        internal static string Folder
        {
            get { return folder ?? (folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "UserData")); }
            set { folder = value; }
        }
        internal static string UserFile(string name) { return System.IO.Path.Combine(Folder, name); }

        static readonly System.Collections.Generic.HashSet<string> merged = new System.Collections.Generic.HashSet<string>();

        /// <summary>
        /// Path of a data file in UserData. Data from the old (Spanish) file name is never lost: if the new file is missing or empty it is copied,
        /// and if it exists but lacks some saved games (slotField = position of the saved-game name in each line, -1 = none), those lines are added.
        /// The old file is never modified or deleted.
        /// </summary>
        public static string DataFile(string newName, string oldName, int slotField = -1)
        {
            string dir = Folder;
            string np = System.IO.Path.Combine(dir, newName), op = System.IO.Path.Combine(dir, oldName);
            if (!merged.Add(newName)) return np;
            try
            {
                if (!System.IO.File.Exists(op)) return np;
                if (!System.IO.File.Exists(np) || new System.IO.FileInfo(np).Length == 0) { System.IO.File.Copy(op, np, true); return np; }
                if (slotField < 0) return np;
                var have = new System.Collections.Generic.HashSet<string>();
                var lines = new System.Collections.Generic.List<string>(System.IO.File.ReadAllLines(np));
                foreach (string l in lines) { string[] q = l.Split('|'); if (q.Length > slotField) have.Add(q[slotField]); }
                bool added = false;
                foreach (string l in System.IO.File.ReadAllLines(op))
                {
                    string[] q = l.Split('|');
                    if (q.Length > slotField && !have.Contains(q[slotField])) { lines.Add(l); added = true; }
                }
                if (added) { System.IO.File.WriteAllLines(np, lines.ToArray()); MelonLoader.MelonLogger.Msg("[Data] saved games recovered from " + oldName); }
            }
            catch (Exception) { }
            return np;
        }

        static readonly string[,] OldKeys =
        {
            { "Activado", "Enabled" },
            { "VelocidadMaximaKmh", "MaxSpeedKmh" },
            { "VelocidadMarchaAtrasKmh", "MaxReverseSpeedKmh" },
            { "Aceleracion", "Acceleration" },
            { "Frenado", "Braking" },
            { "FrenoDeMano", "Handbrake" },
            { "Inercia", "Drag" },
            { "GiroMaximoGradosPorSeg", "MaxTurnDegPerSec" },
            { "LargoColision", "CollisionLength" },
            { "AnchoColision", "CollisionWidth" },
            { "AltoColision", "CollisionHeight" },
            { "PendienteMaxima", "MaxSlope" },
            { "MargenObjetos", "ObjectMargin" },
            { "VolanteGrados", "SteeringWheelDegrees" },
            { "RuedasGrados", "WheelDegrees" },
            { "VolanteDistanciaAdelante", "SteeringSearchForward" },
            { "VolanteDistanciaAbajo", "SteeringSearchDown" },
            { "CorregirLimiteDeVista", "FixViewLimit" },
            { "InvertirGiroVista", "InvertViewTurn" },
            { "TeclaAcelerar", "KeyAccelerate" },
            { "TeclaFrenar", "KeyBrake" },
            { "TeclaIzquierda", "KeyLeft" },
            { "TeclaDerecha", "KeyRight" },
            { "TeclaFrenoMano", "KeyHandbrake" },
            { "SalirAlCargar", "ExitOnLoad" },
            { "EscribirInformes", "WriteReports" },
            { "Depurar", "DebugMessages" }
        };

        /// <summary>If only the old .cfg (Spanish names) exists, it is converted to the new file so nobody loses their settings.</summary>
        static void MigrateCfg()
        {
            try
            {
                string dir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "UserData");
                string np = System.IO.Path.Combine(dir, "WorkingVehicles.cfg"), op = System.IO.Path.Combine(dir, "CamionetaConducible.cfg");
                if (System.IO.File.Exists(np) || !System.IO.File.Exists(op)) return;
                string t = System.IO.File.ReadAllText(op).Replace("[CamionetaConducible]", "[WorkingVehicles]");
                for (int i = 0; i < OldKeys.GetLength(0); i++)
                    t = System.Text.RegularExpressions.Regex.Replace(t, "(?m)^" + OldKeys[i, 0] + "(\\s*=)", OldKeys[i, 1] + "$1");
                System.IO.File.WriteAllText(np, t);
            }
            catch (Exception) { }
        }

        public static void Init()
        {
            MigrateCfg();
            var cat = MelonPreferences.CreateCategory("WorkingVehicles", "Working Vehicles");
            cat0 = cat;
            cat.SetFilePath("UserData/WorkingVehicles.cfg");

            Enabled = cat.CreateEntry("Enabled", true, "Mod enabled", "Main switch (keys are changed in Mod Options).");
            VelMaxKmh = cat.CreateEntry("MaxSpeedKmh", 70f, "Top speed (km/h)", "");
            VelBackKmh = cat.CreateEntry("MaxReverseSpeedKmh", 20f, "Top reverse speed (km/h)", "");
            Acceleration = cat.CreateEntry("Acceleration", 4f, "Acceleration (m/s²)", "How long it takes to get going. Higher = more agile.");
            Braking = cat.CreateEntry("Braking", 10f, "Braking (m/s²)", "Force when pressing S while going forward.");
            BrakeHand = cat.CreateEntry("Handbrake", 14f, "Handbrake (m/s²)", "");
            Drag = cat.CreateEntry("Drag", 1.6f, "Deceleration without accelerating (m/s²)", "Lower = the vehicle keeps rolling longer.");
            TurnMax = cat.CreateEntry("MaxTurnDegPerSec", 55f, "Maximum turn rate (°/s)", "");
            Length = cat.CreateEntry("CollisionLength", 4.6f, "Collision box length (m)", "");
            Width = cat.CreateEntry("CollisionWidth", 1.9f, "Collision box width (m)", "");
            Height = cat.CreateEntry("CollisionHeight", 1.3f, "Collision box height (m)", "");
            CarVelMaxKmh = cat.CreateEntry("Car_MaxSpeedKmh", 70f, "CAR top speed (km/h)", "Same as the truck's, for cars.");
            CarVelBackKmh = cat.CreateEntry("Car_MaxReverseSpeedKmh", 20f, "CAR top reverse speed (km/h)", "");
            CarAcceleration = cat.CreateEntry("Car_Acceleration", 4f, "CAR acceleration (m/s²)", "");
            CarBraking = cat.CreateEntry("Car_Braking", 10f, "CAR braking (m/s²)", "");
            CarBrakeHand = cat.CreateEntry("Car_Handbrake", 14f, "CAR handbrake (m/s²)", "");
            CarDrag = cat.CreateEntry("Car_Drag", 1.6f, "CAR deceleration without accelerating (m/s²)", "");
            CarTurnMax = cat.CreateEntry("Car_MaxTurnDegPerSec", 55f, "CAR maximum turn rate (°/s)", "");
            CarLength = cat.CreateEntry("Car_CollisionLength", 4.6f, "CAR collision box length (m)", "");
            CarWidth = cat.CreateEntry("Car_CollisionWidth", 1.9f, "CAR collision box width (m)", "");
            CarHeight = cat.CreateEntry("Car_CollisionHeight", 1.3f, "CAR collision box height (m)", "");
            NormalGround = cat.CreateEntry("MaxSlope", 0.7f, "Maximum slope (0.7 = about 45°)", "Surfaces steeper than this count as a wall.");
            MarginObjects = cat.CreateEntry("ObjectMargin", 1.2f, "Margin for carrying objects (m)", "Loose objects (dropped things, boxes) within this distance of the truck travel with it.");
            SteeringDegrees = cat.CreateEntry("SteeringWheelDegrees", 100f, "How far the steering wheel turns to the stop (degrees)", "");
            WheelsDegrees = cat.CreateEntry("WheelDegrees", 30f, "How far the front wheels turn with the steering wheel at the stop (degrees)", "");
            SteeringForward = cat.CreateEntry("SteeringSearchForward", 0.55f, "Where to look for the steering wheel: meters forward from your eyes", "Only if the steering wheel is not detected properly.");
            SteeringDown = cat.CreateEntry("SteeringSearchDown", 0.30f, "Where to look for the steering wheel: meters down from your eyes", "Only if the steering wheel is not detected properly.");
            CorrectLimitView = cat.CreateEntry("FixViewLimit", true, "Move the head turn limit along with the truck", "If the view gets stuck or jumps when turning, try false.");
            InvertTurnView = cat.CreateEntry("InvertViewTurn", false, "Invert the direction the view turns", "If the view turns the wrong way when the truck turns, set it to true.");
            TAccelerate = cat.CreateEntry("KeyAccelerate", "W", "Accelerate key", "Unity names: W, UpArrow, Space, LeftShift...");
            TBrake = cat.CreateEntry("KeyBrake", "S", "Brake / reverse key", "");
            TLeft = cat.CreateEntry("KeyLeft", "A", "Left key", "");
            TRight = cat.CreateEntry("KeyRight", "D", "Right key", "");
            TBrakeHand = cat.CreateEntry("KeyHandbrake", "Space", "Handbrake key", "");
            ExitOnLoad = cat.CreateEntry("ExitOnLoad", true, "When loading a saved game while inside a vehicle, take the player out and leave them next to the door", "Prevents the game from seating you in another vehicle or another place on load.");
            Reports = cat.CreateEntry("WriteReports", false, "Write report files to UserData", "Diagnostics only (hierarchy, meshes, glass, camera). Currently on (development); off by default in the public version.");
            DebugEntry = cat.CreateEntry("DebugMessages", false, "Debug messages", "Writes to the MelonLoader console what the mod is doing (useful while testing).");

            // recipes (read when the game starts). 1.3.4: no more boxes of nails, the scrap metal covers them too (new key, so it
            // replaces the 25 of before)
            CamperWood = cat.CreateEntry("CamperKit_ReclaimedWood", 40, "Motorhome kit recipe: reclaimed wood (boards)", "Read when the game starts.");
            CamperMetal = cat.CreateEntry("CamperKit_ScrapMetalTotal", 37, "Motorhome kit recipe: scrap metal (sheets, frame and fittings)", "");
            CamperCloth = cat.CreateEntry("CamperKit_Cloth", 12, "Motorhome kit recipe: cloth (insulation and seals)", "");
            CamperCraftHours = cat.CreateEntry("CamperKit_Hours", 24f, "Motorhome kit: hours of work at the workbench", "All at once or in several sessions. Good tools shorten it.");
            CamperKitKg = cat.CreateEntry("CamperKit_WeightKg", 25f, "Motorhome kit weight (kg)", "");
            NailsKg = cat.CreateEntry("NailBox_WeightKg", 1f, "Box of nails weight (kg)", "Only for boxes of nails made with 1.2.0 to 1.3.3 (no longer craftable).");
            CamperInteriorScene = cat.CreateEntry("Camper_InteriorScene", "DamTrailerB", "Motorhome interior: game scene used as its base", "An interior scene of the game (only used as a container: the motorhome's room is built beside it, and each motorhome has its own save). Default DamTrailerB.");
            CamperExtraWidth = cat.CreateEntry("Camper_FitExtraWidth", 0f, "Motorhome body: extra half width (m)", "Fine adjustment if the body looks too narrow or too wide on the truck.");
            CamperOffsetUp = cat.CreateEntry("Camper_FitOffsetUp", 0f, "Motorhome body: move up (m)", "Fine adjustment (negative = down).");
            CamperOffsetForward = cat.CreateEntry("Camper_FitOffsetForward", 0f, "Motorhome body: move forward (m)", "Fine adjustment (negative = back).");

            cat.SaveToFile(false);
        }

        /// <summary>Reports and debug messages: only with debug mode on (in Mod Options) and its option in the .cfg.</summary>
        public static bool Report { get { return Settings.Debug() && Reports != null && Reports.Value; } }
        public static bool DebugLog { get { return Settings.Debug() && DebugEntry != null && DebugEntry.Value; } }

        static MelonPreferences_Category cat0;
        public static void Save() { if (cat0 != null) cat0.SaveToFile(false); }

        public static KeyCode Key(MelonPreferences_Entry<string> e, KeyCode perDefault)
        {
            try { return (KeyCode)Enum.Parse(typeof(KeyCode), e.Value, true); }
            catch (Exception) { return perDefault; }
        }
    }
}
