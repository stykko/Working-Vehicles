using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>The vehicles that have a panel of options of their own (Settings.Tune).</summary>
    internal enum VehKind { Truck, Car, Bus, Cadwell, Oldfield, Foster, Snowmobile, FosterG1, Menzer, Brazer, Gustav, Arrow, Suburbia, Stallion, Stormbird, Wagon, Haul }

    /// <summary>What the player can adjust of each vehicle in Mod Options.</summary>
    internal struct Tuning
    {
        public Vector3 camera;                                   // the driver's eyes, from where the model puts them
        public float engineHeight, engineSize, engineForward;    // of the engine under the hood: its size, and what is added to its place
        public float dashboardSize, steeringSpeed, steeringAdjust, kmPerLiter;
        public float volume;                                     // of its engine, times the general volume (1 = as it comes)
        public float topSpeed, trunkKg;                          // only the mod's own vehicles: km/h on the road, and what fits in the trunk (0 = the game's)
    }

    /// <summary>What every vehicle comes with, most of it tuned in the game by the user. It is what the options say until the player moves them, and
    /// what is used when the ModSettings mod is missing.</summary>
    internal static class Built
    {
        public const float TruckX = -0.13091224f, TruckY = 0.095655054f, TruckHeight = -0.26515353f, TruckSize = 0.8729342f;
        public const float CarX = -0.014245629f, CarY = 0.0012105405f, CarHeight = -0.21307018f, CarSize = 0.9774481f;
        public const float BusHeight = -0.26515353f, BusSize = 1.3512282f, BusDashboard = 1.5f;
        public const float CadwellSize = 0.9774481f, OldfieldSize = 0.99203146f, FosterSize = 1.1f;
        /// <summary>The V8's parts when they are loose: one size, the three cars share them.</summary>
        public const float LooseV8 = CadwellSize;
        /// <summary>The mod's own vehicles are modelled in real metres: this is how much bigger they are in the game, whose cars are too.</summary>
        public const float Scale = 1.15f;
        /// <summary>The snowmobile's engine too.</summary>
        public const float SundaySize = Scale;
        /// <summary>The inline six too: a big engine for the tall and narrow bay of the pickup.</summary>
        public const float FosterG1Size = 1.15f;
        /// <summary>A long and low bay: the V8 fills it from the firewall to the radiator.</summary>
        public const float MenzerSize = 1.05f;
        /// <summary>The V8 of the Caprolet Brazer: it fills its bay.</summary>
        public const float BrazerSize = 1.1f;
        /// <summary>The inline six of the Caprolet Gustav: as long as its bay allows.</summary>
        public const float GustavSize = 1.22f;
        /// <summary>The V8 in the short bay of the Dorge Arrow 1970.</summary>
        public const float ArrowSize = 1.02f;
        /// <summary>The V8 in the wide, short bay of the Suburbia.</summary>
        public const float SuburbiaSize = 0.916f;
        /// <summary>The Stallion's bay is short and its hood falls low over the radiator.</summary>
        public const float StallionSize = 0.88f;
        /// <summary>The Foster Stormbird: the V8 fills its long low bay with a slightly smaller engine.</summary>
        public const float StormbirdSize = 0.90f;
        /// <summary>The inline six in the Menzer Denz estate: its hood is lower than the old pickups'.</summary>
        public const float WagonSize = 1.12f;
        public const float KmPerLiter = 11f;
        /// <summary>Top speed of the mod's own vehicles (km/h).</summary>
        public const float CadwellTop = 168f, OldfieldTop = 174f, FosterTop = 164f, SnowmobileTop = 74f, FosterG1Top = 102f, MenzerTop = 200f, BrazerTop = 142f,
                           GustavTop = 112f, ArrowTop = 172f, SuburbiaTop = 142f, StallionTop = 184f, StormbirdTop = 178f, WagonTop = 134f;
        /// <summary>What fits in a trunk (the sedan's of the game, that all of them have) and in the trailer.</summary>
        public const float TrunkKg = 40f, SnowmobileKg = 20f, HaulKg = 100f;

        public static Tuning Of(VehKind kind)
        {
            var t = new Tuning { engineSize = 1f, dashboardSize = 1f, steeringSpeed = 1f, kmPerLiter = KmPerLiter, volume = 1f };
            switch (kind)
            {
                case VehKind.Truck: t.camera.x = TruckX; t.camera.y = TruckY; t.engineHeight = TruckHeight; t.engineSize = TruckSize; break;
                case VehKind.Car: t.camera.x = CarX; t.camera.y = CarY; t.engineHeight = CarHeight; t.engineSize = CarSize; break;
                case VehKind.Bus: t.engineHeight = BusHeight; t.engineSize = BusSize; t.dashboardSize = BusDashboard; break;
                case VehKind.Cadwell: t.engineSize = CadwellSize; break;
                case VehKind.Oldfield: t.engineSize = OldfieldSize; break;
                case VehKind.Foster: t.engineSize = FosterSize; break;
                case VehKind.Snowmobile: t.engineSize = SundaySize; break;
                case VehKind.FosterG1: t.engineSize = FosterG1Size; break;
                case VehKind.Wagon: t.engineSize = WagonSize; break;
                case VehKind.Stormbird: t.engineSize = StormbirdSize; break;
                case VehKind.Stallion: t.engineSize = StallionSize; break;
                case VehKind.Suburbia: t.engineSize = SuburbiaSize; break;
                case VehKind.Arrow: t.engineSize = ArrowSize; break;
                case VehKind.Gustav: t.engineSize = GustavSize; break;
                case VehKind.Brazer: t.engineSize = BrazerSize; break;
                case VehKind.Menzer: t.engineSize = MenzerSize; break;
            }
            switch (kind)
            {
                case VehKind.Cadwell: t.topSpeed = CadwellTop; break;
                case VehKind.Oldfield: t.topSpeed = OldfieldTop; break;
                case VehKind.Foster: t.topSpeed = FosterTop; break;
                case VehKind.Snowmobile: t.topSpeed = SnowmobileTop; break;
                case VehKind.FosterG1: t.topSpeed = FosterG1Top; break;
                case VehKind.Menzer: t.topSpeed = MenzerTop; break;
                case VehKind.Brazer: t.topSpeed = BrazerTop; break;
                case VehKind.Gustav: t.topSpeed = GustavTop; break;
                case VehKind.Arrow: t.topSpeed = ArrowTop; break;
                case VehKind.Suburbia: t.topSpeed = SuburbiaTop; break;
                case VehKind.Stallion: t.topSpeed = StallionTop; break;
                case VehKind.Stormbird: t.topSpeed = StormbirdTop; break;
                case VehKind.Wagon: t.topSpeed = WagonTop; break;
            }
            if (t.topSpeed > 0f) t.trunkKg = kind == VehKind.Snowmobile ? SnowmobileKg : TrunkKg;
            else if (kind == VehKind.Haul) t.trunkKg = HaulKg;
            return t;
        }
    }
}