using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Dorge Arrow 1970": a compact two-door hardtop of 1970, black with a black vinyl roof and a black cabin (OwnCar.cs), made only as the vehicles of
    /// the game are: few shapes, everything else painted (arrow.*, made by tools\NewVehicle\Lore). It carries the V8 of the mod's other cars: their parts
    /// fit all of them. Off in Mod Options as it comes.
    /// </summary>
    internal static class ArrowCar
    {
        // the faces of its dashboard: the leaning window of the dials, the metal strip with the knobs below
        static readonly Vector3 NWindow = new Vector3(0f, -0.2425f, -0.9701f), NStrip = new Vector3(0f, -0.3124f, -0.9499f);      // both lean toward the driver at the top: looking a little down

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Arrow", family = "CarSedanArrow", name = "Dorge Arrow 1970",
            option = () => Settings.Arrow(), kind = VehKind.Arrow,
            looks = new[] { new CarLook("Arrow", "arrow") },

            eye = new Vector3(-0.414f, 1.363f, 0.220f),
            steerAt = new Vector3(-0.414f, 0.9568f, 0.6613f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.8303f, 0.368f, 1.9815f), new Vector3(0.8303f, 0.368f, 1.9815f), new Vector3(-0.8303f, 0.368f, -1.2615f), new Vector3(0.8303f, 0.368f, -1.2615f) },
            tyreRadius = 0.368f,
            front = new OwnDoors { hinge = new Vector3(1.01f, 0.82f, 1.26f), grip = new Vector3(1.02f, 0.99f, -0.05f), exit = new Vector3(1.82f, 0.77f, 0.19f), drop = new Vector3(0.44f, 0.38f, 0.69f) },
            hoodHinge = new Vector3(0f, 1.0868f, 1.2685f), hoodSwing = -0.1333f,
            trunkHinge = new Vector3(0f, 1.0925f, -1.4800f), trunkSwing = 0.1528f,
            // a round lid on the left rear fender, that opens forward
            fuelHinge = new Vector3(-1.0178f, 0.9430f, -1.6675f), fuelTurn = Quaternion.identity, fuelSwing = 0.2778f,
            gloveHinge = new Vector3(0.4974f, 1.0063f, 0.8315f), visorHinge = new Vector3(0.368f, 1.4674f, 0.5498f), radioAt = new Vector3(0.0334f, 1.0344f, 0.8301f),
            headLamp = new Vector3(0.814f, 0.810f, 2.850f), tailLamp = new Vector3(0.6435f, 0.760f, -2.655f), cabinLamp = new Vector3(0f, 1.45f, -0.15f),

            length = 5.76f, width = 2.05f, height = 1.0f, halfBase = 1.6215f,

            engine = new Vector3(0f, 0.290f, 1.740f), engineSize = Built.ArrowSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.290f, 1.7593f), scale = 0.830f,
                frontPanel = false, frontWall = 1.073f, frontZ = 0.880f, batteryX = 0.590f, tankX = -0.590f, radiator = 0.407f, panelFrom = 0.642f, panelTo = 0.762f, lip = -0.033f,
                brakeX = -0.500f, braceY = 0.780f,
                f0 = new Vector2(0.852f, 0.715f), f1 = new Vector2(0.665f, 0.480f), f2 = new Vector2(0.640f, 0.030f), bolt = new Vector2(0.7615f, 0.6035f), brace = new Vector2(0.790f, 0.700f)
            },

            // one long window: fuel and revs are small dials with needles that turn, the speed slides along between them; the revs are as far left as the rim of
            // the steering wheel asks, or it would hide their needle from the driver; the clock is beside the radio
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.2726f, 1.0143f, 0.8320f), n = NWindow, length = 0.037f, reach = 50f },
                new OwnGauge { at = new Vector3(-0.6946f, 1.0143f, 0.8320f), n = NWindow, length = 0.037f, reach = 50f },
                new OwnGauge { at = new Vector3(-0.6095f, 1.0224f, 0.8300f), to = new Vector3(-0.4025f, 1.0224f, 0.8300f), n = NWindow, length = 0.036f }
            },
            clockAt = new Vector3(0.1932f, 1.0339f, 0.8272f), clockN = NWindow, hourHand = 0.0115f, minuteHand = 0.0170f,
            gearAt = new Vector3(-0.3485f, 1.0350f, 0.8270f), gearN = NWindow, gearSide = 0.028f,
            lightsSwitch = new Vector3(-0.7015f, 0.8953f, 0.8482f), trunkSwitch = new Vector3(-0.6325f, 0.8953f, 0.8482f), acSwitch = new Vector3(-0.5635f, 0.8953f, 0.8482f), switchN = NStrip,
            keyAt = new Vector3(-0.2473f, 0.8953f, 0.8478f), keyN = NStrip,
            domeAt = new Vector3(0f, 1.556f, 0.05f),

            // in the Zone of Contamination (formerPos: where earlier builds had it)
            startId = "arrow1970", startScene = "MiningRegion",
            plainPos = new Vector3(1067f, 261.4548f, 1763f), plainRot = new Quaternion(0f, 0.1305f, 0f, 0.9914f),
            startPos = new[] { new Vector3(443.83032f, 236.37779f, 206.56299f) },
            startRot = new[] { new Quaternion(-0.04184965f, -0.2998681f, 0.00855168f, 0.9530239f) }
        };
    }
}