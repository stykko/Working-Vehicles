using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Menzer Denz 300 Wagon 1982": a square family estate with four doors and a large lid behind, worn ivory with a thin black strip, a rack on its
    /// roof and a tan leather cabin (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else painted (wagon.*, made by
    /// tools\NewVehicle\Lore). It carries the inline six of the pickups: their parts fit. The window behind goes up with its lid, and the
    /// snow back there lies on the roof. Off in Mod Options as it comes.
    /// </summary>
    internal static class WagonCar
    {
        // the faces of its dashboard: the panel of the gauges, the console with the switches, the lower edge with the lock
        static readonly Vector3 NPanel = new Vector3(0f, -0.1240f, -0.9923f), NConsole = new Vector3(0f, 0.1961f, -0.9806f), NLock = new Vector3(0f, 0.0550f, -0.9985f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Wagon", family = "CarSedanWagon", name = "Menzer Denz 300 Wagon 1982",
            option = () => Settings.Wagon(), kind = VehKind.Wagon,
            looks = new[] { new CarLook("Wagon", "wagon") },

            eye = new Vector3(-0.443f, 1.374f, 0.150f), rearEye = new Vector3(-0.443f, 1.311f, -0.600f),
            steerAt = new Vector3(-0.4428f, 0.9867f, 0.6107f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.8625f, 0.3542f, 1.9671f), new Vector3(0.8625f, 0.3542f, 1.9671f), new Vector3(-0.8625f, 0.3542f, -1.2471f), new Vector3(0.8625f, 0.3542f, -1.2471f) },
            tyreRadius = 0.3542f,
            front = new OwnDoors { hinge = new Vector3(1.01f, 0.85f, 1.24f), grip = new Vector3(1.025f, 0.973f, 0.189f), exit = new Vector3(1.85f, 0.77f, 0.14f), drop = new Vector3(0.46f, 0.38f, 0.660f) },
            rear = new OwnDoors { hinge = new Vector3(1.01f, 0.85f, 0.027f), grip = new Vector3(1.025f, 0.973f, -0.914f), exit = new Vector3(1.85f, 0.77f, -0.80f), drop = new Vector3(0.46f, 0.38f, -0.320f) },
            hoodHinge = new Vector3(0f, 1.1328f, 1.2915f), hoodSwing = -0.1333f,
            trunkHinge = new Vector3(0f, 1.6422f, -1.9515f), trunkSwing = 0.1722f, hatch = true, roofSnow = true,
            // a square lid on the right rear fender, that opens forward
            fuelHinge = new Vector3(1.0086f, 0.7188f, -1.8469f), fuelTurn = Quaternion.identity, fuelSwing = -0.2778f,
            gloveHinge = new Vector3(0.4715f, 0.8947f, 0.7924f), visorHinge = new Vector3(0.365f, 1.5513f, 0.7349f), radioAt = new Vector3(0f, 0.7705f, 0.7395f),
            headLamp = new Vector3(0.767f, 0.808f, 2.780f), tailLamp = new Vector3(0.909f, 0.702f, -2.490f), cabinLamp = new Vector3(0f, 1.53f, -0.15f),

            length = 5.70f, width = 2.10f, height = 1.0f, halfBase = 1.6071f,

            engineKind = Parts.Six,
            engine = new Vector3(0f, 0.290f, 1.7720f), engineSize = Built.WagonSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.290f, 1.8565f), scale = 0.840f,
                frontPanel = false, frontWall = 0.8125f, radiator = 0.455f,
                batteryX = 0.560f, batteryY = 0.212f, frontZ = -0.485f,
                brakeX = -0.5271f, braceY = 0.4877f, column = new Vector3(0f, -0.40f, 0.9165f), columnLength = 0.345f,
                f0 = new Vector2(0.8967f, 0.718f), f1 = new Vector2(0.812f, 0.6815f), f2 = new Vector2(0.812f, 0.015f), bolt = new Vector2(0.854f, 0.700f)
            },
            heater = true,

            // three round dials on one black panel: fuel, speed, revs with the clock in their lower part
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.3059f, 1.0300f, 0.8044f), n = NPanel, length = 0.034f, reach = 128f },
                new OwnGauge { at = new Vector3(-0.5796f, 1.0300f, 0.8044f), n = NPanel, length = 0.032f, reach = 58f },
                new OwnGauge { at = new Vector3(-0.4428f, 1.0300f, 0.8044f), n = NPanel, length = 0.034f, reach = 128f }
            },
            speedScale = 200f, speedScaleMph = 140f, revScale = 5000f,
            clockAt = new Vector3(-0.3059f, 1.0084f, 0.8071f), clockN = NPanel, hourHand = 0.0078f, minuteHand = 0.0109f,
            gearAt = new Vector3(-0.3743f, 1.0300f, 0.8048f), gearN = NPanel, gearSide = 0.030f,
            lightsSwitch = new Vector3(-0.0805f, 0.9373f, 0.7844f), trunkSwitch = new Vector3(0f, 0.9373f, 0.7844f), acSwitch = new Vector3(0.0805f, 0.9373f, 0.7844f), switchN = NConsole,
            keyAt = new Vector3(-0.2358f, 0.9315f, 0.7915f), keyN = NLock,
            domeAt = new Vector3(0f, 1.640f, 0.05f),

            // beside a wooden house, near the trailer
            // on the Coastal Highway (formerPos: where earlier builds had it)
            startId = "wagon1982", startScene = "CoastalRegion",
            formerPos = new[] { new Vector3(1040f, 261.455f, 1727f) },
            startPos = new[] { new Vector3(703.5154f, 30.736118f, -102.9751f) },
            startRot = new[] { new Quaternion(0.01381266f, 0.01866708f, -0.04562825f, 0.9986886f) }
        };
    }
}
