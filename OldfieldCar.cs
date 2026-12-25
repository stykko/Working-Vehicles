using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Oldfield Dynamo 1961": a four-door sedan of 1961 (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else
    /// painted (oldfield.*, made by tools\NewVehicle\Lore). It carries the same V8 as the Cadwell, a little smaller:
    /// their parts fit both. Off in Mod Options as it comes.
    /// </summary>
    internal static class OldfieldCar
    {
        // the faces of its dashboard: the long window on top, the oval gauges under it, the strip with the switches
        static readonly Vector3 NWindow = new Vector3(0f, -0.0830f, -0.9966f), NOval = new Vector3(0f, 0.0739f, -0.9973f), NStrip = new Vector3(0f, -0.1738f, -0.9848f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Oldfield", family = "CarSedanOldfield", name = "Oldfield Dynamo 1961",
            option = () => Settings.Oldfield(), kind = VehKind.Oldfield,
            looks = new[] { new CarLook("Oldfield", "oldfield") },

            eye = new Vector3(-0.443f, 1.420f, 0.228f), rearEye = new Vector3(-0.443f, 1.357f, -0.813f),
            steerAt = new Vector3(-0.443f, 1.006f, 0.722f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.851f, 0.405f, 2.156f), new Vector3(0.851f, 0.405f, 2.156f), new Vector3(-0.851f, 0.405f, -1.436f), new Vector3(0.851f, 0.405f, -1.436f) },
            tyreRadius = 0.405f,
            front = new OwnDoors { hinge = new Vector3(1.04f, 0.85f, 1.12f), grip = new Vector3(1.04f, 0.98f, 0.55f), exit = new Vector3(1.85f, 0.77f, 0.19f), drop = new Vector3(0.46f, 0.40f, 0.735f) },
            rear = new OwnDoors { hinge = new Vector3(1.04f, 0.85f, -0.01f), grip = new Vector3(1.04f, 0.98f, -0.53f), exit = new Vector3(1.85f, 0.77f, -0.87f), drop = new Vector3(0.46f, 0.40f, -0.42f) },
            hoodHinge = new Vector3(0f, 1.087f, 1.389f), hoodSwing = -0.1333f,
            trunkHinge = new Vector3(0f, 1.098f, -1.635f), trunkSwing = 0.1528f,
            // a small lid on the left rear fender, that opens forward
            fuelHinge = new Vector3(-1.035f, 1.001f, -1.747f), fuelTurn = Quaternion.Euler(0f, 0f, -19.8f), fuelSwing = 0.2917f,
            gloveHinge = new Vector3(0.405f, 0.945f, 0.907f), visorHinge = new Vector3(0.408f, 1.587f, 0.660f), radioAt = new Vector3(-0.079f, 1.056f, 0.925f),
            headLamp = new Vector3(0.751f, 0.815f, 2.896f), tailLamp = new Vector3(0.843f, 0.834f, -2.931f), cabinLamp = new Vector3(0f, 1.55f, -0.15f),

            length = 6.16f, width = 2.21f, height = 1.0f, halfBase = 1.80f,

            engine = new Vector3(0f, 0.290f, 1.910f), engineSize = Built.OldfieldSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.290f, 1.910f), scale = 0.8797033f,
                frontPanel = false, frontWall = 1.000f, frontZ = 0.845f, batteryX = 0.590f, hotLine = new Vector2(0.500f, 0.590f), hornZ = 0.870f, barWidth = 1.570f,
                f0 = new Vector2(0.870f, 0.655f), f1 = new Vector2(0.665f, 0.480f), f2 = new Vector2(0.640f, 0.030f), bolt = new Vector2(0.7665f, 0.5695f), brace = new Vector2(0.806f, 0.664f)
            },

            // the revs and the fuel are needles that turn, in the outer ovals (the clock is the one between them); the speed slides along the window
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.5946f, 0.9574f, 0.8991f), n = NOval, length = 0.041f, reach = 62f },
                new OwnGauge { at = new Vector3(-0.2726f, 0.9574f, 0.8991f), n = NOval, length = 0.041f, reach = 62f },
                new OwnGauge { at = new Vector3(-0.5520f, 1.0569f, 0.9203f), to = new Vector3(-0.3203f, 1.0569f, 0.9203f), n = NWindow, length = 0.030f }
            },
            clockAt = new Vector3(-0.4336f, 0.9764f, 0.9005f), clockN = NOval, hourHand = 0.0135f, minuteHand = 0.0205f,
            gearAt = new Vector3(-0.2496f, 1.0557f, 0.9204f), gearN = NWindow, gearSide = 0.030f,
            lightsSwitch = new Vector3(-0.5141f, 0.9154f, 0.9134f), trunkSwitch = new Vector3(-0.4140f, 0.9154f, 0.9134f), acSwitch = new Vector3(-0.3186f, 0.9154f, 0.9134f), switchN = NStrip,
            keyAt = new Vector3(-0.2323f, 0.9154f, 0.9128f), keyN = NStrip,
            domeAt = new Vector3(0f, 1.678f, 0.10f),

            startId = "oldfield1961",
            startPos = new[] { new Vector3(1048.001f, 261.557f, 1756.499f) },
            startRot = new[] { new Quaternion(0.023282453f, 0.8565167f, -0.026599264f, 0.5149073f) }
        };
    }
}
