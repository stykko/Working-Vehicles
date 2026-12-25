using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Menzer Denz 420top": a long four-door saloon of 1987, champagne grey outside and brown inside (OwnCar.cs), made only as the vehicles of the
    /// game are: few shapes, everything else painted (menzer.*, made by tools\NewVehicle\Lore). It carries the injected V8 of around 1990 (HoodEfi.cs): the parts
    /// fit all four that do. Off in Mod Options as it comes.
    /// </summary>
    internal static class MenzerCar
    {
        // the faces of its dashboard: the panel of the gauges, the wooden console with the switches, the lower edge with the lock
        static readonly Vector3 NPanel = new Vector3(0f, -0.1240f, -0.9923f), NConsole = new Vector3(0f, 0.1961f, -0.9806f), NLock = new Vector3(0f, 0.0550f, -0.9985f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Menzer", family = "CarSedanMenzer", name = "Menzer Denz 420top",
            option = () => Settings.Menzer(), kind = VehKind.Menzer,
            looks = new[] { new CarLook("Menzer", "menzer") },

            eye = new Vector3(-0.443f, 1.374f, 0.228f), rearEye = new Vector3(-0.443f, 1.311f, -0.790f),
            steerAt = new Vector3(-0.4428f, 0.9948f, 0.7165f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.888f, 0.368f, 2.125f), new Vector3(0.888f, 0.368f, 2.125f), new Vector3(-0.888f, 0.368f, -1.405f), new Vector3(0.888f, 0.368f, -1.405f) },
            tyreRadius = 0.368f,
            front = new OwnDoors { hinge = new Vector3(1.03f, 0.85f, 1.16f), grip = new Vector3(1.03f, 0.95f, 0.60f), exit = new Vector3(1.85f, 0.77f, 0.19f), drop = new Vector3(0.46f, 0.38f, 0.735f) },
            rear = new OwnDoors { hinge = new Vector3(1.03f, 0.85f, 0.07f), grip = new Vector3(1.03f, 0.95f, -0.46f), exit = new Vector3(1.85f, 0.77f, -0.84f), drop = new Vector3(0.46f, 0.38f, -0.40f) },
            hoodHinge = new Vector3(0f, 1.0868f, 1.3720f), hoodSwing = -0.1333f,
            trunkHinge = new Vector3(0f, 1.0983f, -1.6985f), trunkSwing = 0.1528f,
            // a small lid on the right rear fender, that opens forward
            fuelHinge = new Vector3(0.9959f, 1.0235f, -1.3903f), fuelTurn = Quaternion.Euler(0f, 0f, 19.8f), fuelSwing = -0.2917f,
            gloveHinge = new Vector3(0.4715f, 0.8970f, 0.9005f), visorHinge = new Vector3(0.371f, 1.5134f, 0.7580f), radioAt = new Vector3(0f, 0.7705f, 0.8430f),
            headLamp = new Vector3(0.759f, 0.797f, 2.885f), tailLamp = new Vector3(0.759f, 0.815f, -2.690f), cabinLamp = new Vector3(0f, 1.50f, -0.15f),

            length = 6.00f, width = 2.14f, height = 1.0f, halfBase = 1.765f,

            engineKind = Parts.Modern,
            engine = new Vector3(0f, 0.290f, 1.830f), engineSize = Built.MenzerSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.290f, 1.910f), scale = 0.8797033f,
                frontPanel = false, frontWall = 1.000f, frontZ = 0.845f, batteryX = 0.590f, hotLine = new Vector2(0.500f, 0.590f), hornZ = 0.870f, barWidth = 1.570f, lip = -0.006f,
                f0 = new Vector2(0.870f, 0.649f), f1 = new Vector2(0.665f, 0.474f), f2 = new Vector2(0.640f, 0.030f), bolt = new Vector2(0.7665f, 0.5635f), brace = new Vector2(0.806f, 0.658f)
            },

            // three round dials on one black panel: fuel, speed, revs with the clock in their lower part
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.3059f, 1.0323f, 0.9076f), n = NPanel, length = 0.034f, reach = 128f },
                new OwnGauge { at = new Vector3(-0.5796f, 1.0323f, 0.9076f), n = NPanel, length = 0.032f, reach = 58f },
                new OwnGauge { at = new Vector3(-0.4428f, 1.0323f, 0.9076f), n = NPanel, length = 0.034f, reach = 128f }
            },
            speedScale = 240f, speedScaleMph = 140f,
            clockAt = new Vector3(-0.3059f, 1.0107f, 0.9103f), clockN = NPanel, hourHand = 0.0078f, minuteHand = 0.0109f,
            gearAt = new Vector3(-0.3743f, 1.0323f, 0.9080f), gearN = NPanel, gearSide = 0.030f,
            lightsSwitch = new Vector3(-0.0805f, 0.9373f, 0.8879f), trunkSwitch = new Vector3(0f, 0.9373f, 0.8879f), acSwitch = new Vector3(0.0805f, 0.9373f, 0.8879f), switchN = NConsole,
            keyAt = new Vector3(-0.2358f, 0.9338f, 0.8950f), keyN = NLock,
            domeAt = new Vector3(0f, 1.625f, 0.10f),

            // in Milton (formerPos: where earlier builds had it)
            startId = "menzer1987", startScene = "MountainTownRegion",
            formerPos = new[] { new Vector3(1127.2f, 261.813f, 1737.8f), new Vector3(1130f, 261.8827f, 1737f) },
            startPos = new[] { new Vector3(1152.5438f, 263.31622f, 1714.1128f) },
            startRot = new[] { new Quaternion(-0.01725668f, 0.9996279f, 0.00459457f, 0.02062318f) }
        };
    }
}