using System;

namespace SoundLab
{
    /// <summary>
    /// The engines of the mod: an old 2.4 liter gasoline inline four (cars and pickups), a 6.8 liter diesel inline six (the prison bus),
    /// the 8.2 liter gasoline V8 of the big old cars, the 250 cc two-stroke single of the snowmobile the 3.6 liter gasoline inline six of the old pickup and the injected 5 liter V8 of the cars of around 1990.
    /// </summary>
    static class Specs
    {
        public static Spec Gasoline()
        {
            return new Spec
            {
                Name = "gas", NC = 4, Bore = 0.092, Stroke = 0.090, Rod = 0.152, CR = 8.6, Order = new[] { 0, 2, 3, 1 },
                EVO = 128, EVC = 376, IVO = 346, IVC = 592, ExDia = 0.037, ExLift = 0.0095, InDia = 0.043, InLift = 0.0100,
                Primary = new[] { 0.46, 0.34, 0.30, 0.42 }, PrimaryDia = 0.038, Runner = new[] { 0.34, 0.30, 0.31, 0.35 }, RunnerDia = 0.038,
                CollectorV = 0.0009, PlenumV = 0.0028, AirboxV = 0.006,
                Pipe = new[]
                {
                    new Piece(1.30, 0.050, 520), new Piece(0.28, 0.115, 430, 0.05, 90), new Piece(0.55, 0.048, 380)
                },
                Hose = new[] { new Piece(0.45, 0.060, 290) }, Snorkel = new[] { new Piece(0.35, 0.055, 275) },
                Inertia = 0.24, Friction0 = 16, Friction1 = 0.035, Trim = new[] { 1.00, 0.95, 1.04, 0.98 }
            };
        }

        /// <summary>
        /// The big V8 of 1970: long and slow, low revs. Its crank has the pins crossed, so with the order 1-5-6-3-4-2-7-8 each bank fires
        /// unevenly (90, 180, 270, 180 degrees apart). Each bank has its own exhaust, and one is heard more than the other: from that comes the burble
        /// (recordings of this kind of engine: tones at 1.5, 2.5, 5.5 and 6.5 times the turning of the crank, almost as strong as the beat of the firing).
        /// </summary>
        public static Spec Eight()
        {
            return new Spec
            {
                Name = "v8", NC = 8, Bore = 0.1092, Stroke = 0.1093, Rod = 0.1715, CR = 9.6, Order = new[] { 0, 4, 5, 2, 3, 1, 6, 7 }, Bank = new[] { 0, 1, 0, 1, 0, 1, 0, 1 },
                EVO = 122, EVC = 382, IVO = 342, IVC = 600, ExDia = 0.0413, ExLift = 0.0113, InDia = 0.0508, InLift = 0.0112,
                Primary = new[] { 0.44, 0.44, 0.33, 0.33, 0.22, 0.22, 0.14, 0.14 }, PrimaryDia = 0.042,
                Runner = new[] { 0.34, 0.30, 0.24, 0.26, 0.26, 0.24, 0.30, 0.34 }, RunnerDia = 0.046,
                CollectorV = 0.0022, PlenumV = 0.0040, AirboxV = 0.0110, Far = 0.22,
                Pipe = new[] { new Piece(1.10, 0.060, 520), new Piece(0.26, 0.112, 430, 0.05, 50), new Piece(0.42, 0.057, 380) },
                Pipe2 = new[] { new Piece(1.26, 0.060, 520), new Piece(0.26, 0.112, 430, 0.05, 50), new Piece(0.36, 0.057, 380) },
                Hose = new[] { new Piece(0.18, 0.085, 290) }, Snorkel = new[] { new Piece(0.32, 0.066, 275) },
                Inertia = 0.62, Friction0 = 44, Friction1 = 0.10, Trim = new[] { 1.00, 0.96, 1.04, 0.97, 1.03, 0.98, 1.02, 0.95 }
            };
        }

        /// <summary>
        /// The snowmobile's: one cylinder of 72 x 61 mm cooled by a fan, a reed, a fat silenced expansion chamber tuned for some 6500 rpm.
        /// </summary>
        public static Spec Sled()
        {
            return new Spec
            {
                Name = "sled", Two = true, NC = 1, Bore = 0.072, Stroke = 0.061, Rod = 0.115, CR = 11.0, Order = new[] { 0 }, EVO = 97, IVO = 121, ExWide = 0.036, TrWide = 0.070, CaseRatio = 1.40, ReedArea = 0.00080,
                Runner = new[] { 0.10 }, RunnerDia = 0.034, AirboxV = 0.0032, Snorkel = new[] { new Piece(0.16, 0.034, 275) },
                Pipe = new[]
                {
                    new Piece(0.28, 0.040, 640, 0.035), Piece.Cone(0.30, 0.040, 0.088, 560), new Piece(0.16, 0.088, 500), Piece.Cone(0.17, 0.088, 0.029, 480), new Piece(0.13, 0.028, 450, 0.04),
                    Piece.Cone(0.05, 0.030, 0.084, 420), new Piece(0.15, 0.084, 400, 0.05, 1300), Piece.Cone(0.05, 0.084, 0.031, 390), new Piece(0.15, 0.030, 360, 0.05, 700)
                },
                Inertia = 0.021, Friction0 = 1.7, Friction1 = 0.0025, Trim = new[] { 1.0 }, WallHot = 640
            };
        }

        /// <summary>
        /// The old pickup's: 93.5 x 88 mm, low compression, everything narrow. It fires evenly (three beats a turn), but its intake and its exhaust are two plain
        /// pipes along the head with one mouth each: the intake's in the middle, the exhaust's behind it. So the front three do not sound like the rear three, and that
        /// growl under the hum is its voice.
        /// </summary>
        public static Spec Six()
        {
            return new Spec
            {
                Name = "six", NC = 6, Bore = 0.0935, Stroke = 0.0879, Rod = 0.150, CR = 7.6, Order = new[] { 0, 4, 2, 5, 1, 3 },
                EVO = 126, EVC = 372, IVO = 348, IVC = 586, ExDia = 0.0365, ExLift = 0.0093, InDia = 0.0425, InLift = 0.0096,
                Primary = new[] { 0.52, 0.40, 0.28, 0.15, 0.12, 0.23 }, PrimaryDia = 0.040, Runner = new[] { 0.35, 0.24, 0.13, 0.14, 0.25, 0.36 }, RunnerDia = 0.041,
                CollectorV = 0.0011, PlenumV = 0.0018, AirboxV = 0.0052,
                Pipe = new[]
                {
                    new Piece(1.55, 0.049, 520), new Piece(0.40, 0.112, 430, 0.05, 80), new Piece(1.15, 0.047, 360)
                },
                Hose = new[] { new Piece(0.09, 0.060, 290) }, Snorkel = new[] { new Piece(0.14, 0.062, 275) },
                Inertia = 0.44, Friction0 = 27, Friction1 = 0.060, Trim = new[] { 0.97, 0.92, 1.00, 1.05, 1.07, 0.99 }
            };
        }

        /// <summary>
        /// The injected V8 of around 1990: 101.6 x 76.2 mm, short stroke, so it turns easily and higher than the big old one. Thin tubular manifolds, a catalyst and a
        /// muffler on each side with a pipe that joins both, long intake runners from one plenum: the same uneven beat of each bank underneath, but tighter and smoother.
        /// </summary>
        public static Spec Modern()
        {
            return new Spec
            {
                Name = "efi", Injected = true, NC = 8, Bore = 0.1016, Stroke = 0.0762, Rod = 0.1293, CR = 9.2, Order = new[] { 0, 7, 3, 2, 5, 4, 6, 1 }, Bank = new[] { 0, 1, 0, 1, 0, 1, 0, 1 },
                EVO = 122, EVC = 378, IVO = 344, IVC = 594, ExDia = 0.0375, ExLift = 0.0112, InDia = 0.0455, InLift = 0.0113,
                Primary = new[] { 0.52, 0.52, 0.41, 0.41, 0.33, 0.33, 0.30, 0.30 }, PrimaryDia = 0.0385,
                Runner = new[] { 0.43, 0.41, 0.40, 0.40, 0.40, 0.40, 0.41, 0.43 }, RunnerDia = 0.042,
                CollectorV = 0.0010, PlenumV = 0.0052, AirboxV = 0.0085, Far = 0.34,
                Pipe = new[] { new Piece(0.62, 0.055, 560), new Piece(0.24, 0.100, 520, 0.05, 40), new Piece(1.05, 0.054, 440), new Piece(0.36, 0.115, 400, 0.05, 55), new Piece(0.55, 0.052, 360) },
                Pipe2 = new[] { new Piece(0.70, 0.055, 560), new Piece(0.24, 0.100, 520, 0.05, 40), new Piece(0.99, 0.054, 440), new Piece(0.36, 0.115, 400, 0.05, 55), new Piece(0.60, 0.052, 360) },
                Hose = new[] { new Piece(0.62, 0.074, 290) }, Snorkel = new[] { new Piece(0.24, 0.062, 275) },
                Inertia = 0.32, Friction0 = 27, Friction1 = 0.055, Trim = new[] { 1.00, 0.98, 1.02, 0.98, 1.02, 0.99, 1.01, 0.97 }
            };
        }

        public static Spec[] All() { return new[] { Gasoline(), Diesel(), Eight(), Sled(), Six(), Modern() }; }
        /// <summary>Its idling speed.</summary>
        public static double Idle(Spec s) { return s.Two ? 1500 : s.Diesel ? 650 : s.Injected ? 700 : s.NC >= 6 ? 600 : 850; }

        public static Spec Diesel()
        {
            return new Spec
            {
                Name = "diesel", Diesel = true, NC = 6, Bore = 0.108, Stroke = 0.124, Rod = 0.200, CR = 17.0, Order = new[] { 0, 4, 2, 5, 1, 3 },
                EVO = 132, EVC = 372, IVO = 350, IVC = 575, ExDia = 0.044, ExLift = 0.0105, InDia = 0.048, InLift = 0.0108,
                Primary = new[] { 0.36, 0.25, 0.16, 0.17, 0.26, 0.35 }, PrimaryDia = 0.046, Runner = new[] { 0.24, 0.20, 0.18, 0.18, 0.20, 0.24 }, RunnerDia = 0.050,
                CollectorV = 0.0024, PlenumV = 0.0060, TurbineArea = 0.0013,
                Pipe = new[]
                {
                    new Piece(1.50, 0.085, 480), new Piece(0.46, 0.180, 420, 0.05, 80), new Piece(0.80, 0.085, 360)
                },
                Hose = new[] { new Piece(0.90, 0.065, 320) },
                Inertia = 1.15, Friction0 = 60, Friction1 = 0.16, Trim = new[] { 1.00, 0.93, 1.06, 0.97, 1.05, 0.95 }
            };
        }
    }
}
