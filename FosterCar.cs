using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Foster Nebula 1964": a two-door hardtop of 1964, wine red outside and ivory inside (OwnCar.cs), made only as the vehicles of the game
    /// are: few shapes, everything else painted (foster.*, made by tools\NewVehicle\Lore). It carries the V8 of the mod's other cars:
    /// their parts fit all three. Off in Mod Options as it comes.
    /// </summary>
    internal static class FosterCar
    {
        // the faces of its dashboard: the long window on top, the two round tubes at its ends, the bright strip with the switches
        static readonly Vector3 NWindow = new Vector3(0f, -0.1474f, -0.9891f), NTube = new Vector3(0f, 0f, -1f), NStrip = new Vector3(0f, 0.0665f, -0.9978f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Foster", family = "CarSedanFoster", name = "Foster Nebula 1964",
            option = () => Settings.Foster(), kind = VehKind.Foster,
            looks = new[] { new CarLook("Foster", "foster") },

            eye = new Vector3(-0.443f, 1.432f, 0.228f),
            steerAt = new Vector3(-0.4428f, 1.0523f, 0.7223f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.880f, 0.405f, 2.099f), new Vector3(0.880f, 0.405f, 2.099f), new Vector3(-0.880f, 0.405f, -1.379f), new Vector3(0.880f, 0.405f, -1.379f) },
            tyreRadius = 0.405f,
            front = new OwnDoors { hinge = new Vector3(1.08f, 0.85f, 1.254f), grip = new Vector3(1.08f, 0.98f, 0.52f), exit = new Vector3(1.88f, 0.77f, 0.19f), drop = new Vector3(0.46f, 0.40f, 0.735f) },
            hoodHinge = new Vector3(0f, 1.1328f, 1.3318f), hoodSwing = -0.1333f,
            trunkHinge = new Vector3(0f, 1.1845f, -1.6468f), trunkSwing = 0.1528f,
            // a small lid between the tail lamps, hinged along its lower edge: it falls back onto the bumper
            fuelHinge = new Vector3(0f, 0.7981f, -2.8991f), fuelTurn = Quaternion.Euler(0f, 0f, -90f), fuelSwing = -0.2167f,
            gloveHinge = new Vector3(0.595f, 0.9959f, 0.8913f), visorHinge = new Vector3(0.417f, 1.5675f, 0.6257f), radioAt = new Vector3(0.055f, 1.026f, 0.896f),
            headLamp = new Vector3(0.869f, 0.845f, 2.836f), tailLamp = new Vector3(0.889f, 0.905f, -2.885f), cabinLamp = new Vector3(0f, 1.55f, -0.15f),

            length = 6.13f, width = 2.28f, height = 1.0f, halfBase = 1.74f,

            // a big engine for a big bay (the user): it fills it from the firewall to the front panel, that carries the radiator between the battery and the washer tank
            engine = new Vector3(0f, 0.290f, 1.810f), engineSize = Built.FosterSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.290f, 1.8614f), scale = 0.8601543f,
                frontPanel = false, frontWall = 1.024f, frontZ = 0.845f, batteryX = 0.606f, tankX = -0.600f, radiator = 0.407f, panelFrom = 0.642f, panelTo = 0.786f, lip = 0.034f,
                brakeX = -0.520f, braceY = 0.820f,
                f0 = new Vector2(0.883f, 0.676f), f1 = new Vector2(0.665f, 0.480f), f2 = new Vector2(0.640f, 0.030f), bolt = new Vector2(0.7773f, 0.5840f), brace = new Vector2(0.800f, 0.676f)
            },

            // the revs and the fuel are needles that turn, in the tubes; the speed slides along the window; the clock is on the strip, right of the radio
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.7268f, 1.0971f, 0.9008f), n = NTube, length = 0.041f, reach = 62f },
                new OwnGauge { at = new Vector3(-0.2139f, 1.0971f, 0.9008f), n = NTube, length = 0.041f, reach = 62f },
                new OwnGauge { at = new Vector3(-0.6463f, 1.1213f, 0.9052f), to = new Vector3(-0.3680f, 1.1213f, 0.9052f), n = NWindow, length = 0.040f }
            },
            clockAt = new Vector3(0.2484f, 1.0258f, 0.8896f), clockN = NTube, hourHand = 0.0135f, minuteHand = 0.0205f,
            gearAt = new Vector3(-0.3105f, 1.1132f, 0.9064f), gearN = NWindow, gearSide = 0.030f,
            lightsSwitch = new Vector3(-0.7682f, 1.0258f, 0.8913f), trunkSwitch = new Vector3(-0.7015f, 1.0258f, 0.8913f), acSwitch = new Vector3(-0.6348f, 1.0258f, 0.8913f), switchN = NStrip,
            keyAt = new Vector3(-0.2818f, 1.0258f, 0.8907f), keyN = NStrip,
            domeAt = new Vector3(0f, 1.676f, 0.10f),

            // in Pleasant Valley (formerPos: where earlier builds had it)
            startId = "foster1964", startScene = "RuralRegion",
            formerPos = new[] { new Vector3(1114.5f, 260.6995f, 1705.5f), new Vector3(1187.5f, 265.7386f, 1347f) },
            startPos = new[] { new Vector3(1686.0206f, 41.782223f, 1829.986f) },
            startRot = new[] { new Quaternion(-0.00155792f, -0.50599533f, -0.01415472f, 0.8624187f) }
        };
    }
}