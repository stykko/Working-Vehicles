using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Caprolet Brazer K7 4x4": a short, tall off-roader of 1970, orange and white with a strip of wood along its sides and a white hard top
    /// (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else painted (brazer.*, made by tools\NewVehicle\Lore). It carries
    /// the V8 of the mod's other cars: their parts fit all of them. Two doors; what it opens behind is a tailgate, and the snow back there lies on its
    /// roof. Off in Mod Options as it comes.
    /// </summary>
    internal static class BrazerCar
    {
        // the face of its dashboard leans back a little
        static readonly Vector3 NDash = new Vector3(0f, -0.1322f, -0.9912f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Brazer", family = "CarSedanBrazer", name = "Caprolet Brazer K7 4x4",
            option = () => Settings.Brazer(), kind = VehKind.Brazer,
            looks = new[] { new CarLook("Brazer", "brazer") },

            eye = new Vector3(-0.4715f, 1.760f, -0.085f),
            steerAt = new Vector3(-0.4715f, 1.4053f, 0.3928f), steerAxis = new Vector3(0f, 0.60f, -0.80f),
            wheels = new[] { new Vector3(-0.897f, 0.483f, 1.6992f), new Vector3(0.897f, 0.483f, 1.6992f), new Vector3(-0.897f, 0.483f, -1.3392f), new Vector3(0.897f, 0.483f, -1.3392f) },
            tyreRadius = 0.483f,
            front = new OwnDoors { hinge = new Vector3(1.06f, 1.15f, 0.893f), grip = new Vector3(1.067f, 1.410f, -0.130f), exit = new Vector3(1.90f, 0.77f, -0.02f), drop = new Vector3(0.47f, 0.735f, 0.480f) },
            hoodHinge = new Vector3(0f, 1.4835f, 1.1575f), hoodSwing = -0.1333f,
            // the tailgate falls back until it lies flat; the glass over it is part of the hard top, and so is the snow
            trunkHinge = new Vector3(0f, 0.9200f, -2.5248f), trunkSwing = -0.25f, roofSnow = true,
            // the cap, high on the left rear corner, opens forward
            fuelHinge = new Vector3(-1.0680f, 1.4270f, -2.1280f), fuelTurn = Quaternion.Euler(0f, 0f, -17.2f), fuelSwing = 0.2917f,
            gloveHinge = new Vector3(0.4514f, 1.2903f, 0.6727f), visorHinge = new Vector3(0.385f, 1.992f, 0.6055f), visorSwing = -0.31f, radioAt = new Vector3(-0.0115f, 1.395f, 0.6587f),
            headLamp = new Vector3(0.882f, 1.111f, 2.496f), tailLamp = new Vector3(1.018f, 1.060f, -2.500f), cabinLamp = new Vector3(0f, 1.95f, -0.30f),

            length = 5.30f, width = 2.18f, height = 1.25f, halfBase = 1.519f,

            // a wide square bay: the engine in the middle of it, battery and washer tank in its front corners beside the radiator
            engine = new Vector3(0f, 0.626f, 1.651f), engineSize = Built.BrazerSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.626f, 1.6355f), scale = 0.765f, wide = 0.245f,
                frontPanel = false, frontWall = 1.0817f, frontZ = 0.940f, batteryX = 0.700f, tankX = -0.700f, radiator = 0.500f, panelFrom = 0.780f, panelTo = 0.904f, lip = 0.135f,
                brakeX = -0.616f, braceY = 0.950f,
                f0 = new Vector2(1.190f, 0.815f), f1 = new Vector2(0.900f, 0.745f), f2 = new Vector2(0.900f, 0.030f), bolt = new Vector2(1.020f, 0.777f), brace = new Vector2(1.050f, 0.792f)
            },

            // two round dials and the clock between them, the fuel in the lower corner
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.3577f, 1.3999f, 0.6520f), n = NDash, length = 0.047f, reach = 128f },
                new OwnGauge { at = new Vector3(-0.6607f, 1.3275f, 0.6617f), n = NDash, length = 0.018f, reach = 55f },
                new OwnGauge { at = new Vector3(-0.5842f, 1.3999f, 0.6520f), n = NDash, length = 0.047f, reach = 128f }
            },
            speedScale = 200f, speedScaleMph = 140f,
            clockAt = new Vector3(-0.4709f, 1.4252f, 0.6487f), clockN = NDash, hourHand = 0.0180f, minuteHand = 0.0270f,
            gearAt = new Vector3(-0.4709f, 1.3391f, 0.6611f), gearN = NDash, gearSide = 0.033f,
            lightsSwitch = new Vector3(-0.1150f, 1.3142f, 0.6674f), trunkSwitch = new Vector3(-0.0173f, 1.3142f, 0.6674f), acSwitch = new Vector3(0.0805f, 1.3142f, 0.6674f), switchN = NDash,
            keyAt = new Vector3(-0.2145f, 1.3510f, 0.6625f), keyN = NDash,
            domeAt = new Vector3(0f, 2.080f, -0.25f),

            // in Blackrock (formerPos: where earlier builds had it)
            startId = "brazer1970", startScene = "BlackrockRegion",
            formerPos = new[] { new Vector3(1085.997f, 261.505f, 1763.499f), new Vector3(1141.202f, 264.4334f, 1760.85f) },
            startPos = new[] { new Vector3(-569.8463f, 103.41099f, -445.813f) },
            startRot = new[] { new Quaternion(0.01328253f, 0.47417694f, -0.06657597f, 0.87780833f) }
        };
    }
}
