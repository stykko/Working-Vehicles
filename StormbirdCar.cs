using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Foster Stormbird Super 1989": a long low coupe with two doors, worn red with a thin black strip all round, a row of lamps across its tail and a
    /// grey cloth cabin (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else painted (stormbird.*, made by
    /// tools\NewVehicle\Lore). It carries the injected V8 of around 1990 (HoodEfi.cs): the parts fit all four that do. Off in Mod Options as it comes.
    /// </summary>
    internal static class StormbirdCar
    {
        // the face of its dashboard leans back a little
        static readonly Vector3 NDash = new Vector3(0f, -0.1269f, -0.9919f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Stormbird", family = "CarSedanStormbird", name = "Foster Stormbird Super 1989",
            option = () => Settings.Stormbird(), kind = VehKind.Stormbird,
            looks = new[] { new CarLook("Stormbird", "stormbird") },

            eye = new Vector3(-0.4140f, 1.259f, 0.1875f),
            steerAt = new Vector3(-0.4140f, 0.9085f, 0.6073f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.8855f, 0.3749f, 2.0103f), new Vector3(0.8855f, 0.3749f, 2.0103f), new Vector3(-0.8855f, 0.3749f, -1.2903f), new Vector3(0.8855f, 0.3749f, -1.2903f) },
            tyreRadius = 0.3749f,
            front = new OwnDoors { hinge = new Vector3(1.035f, 0.78f, 1.340f), grip = new Vector3(1.046f, 0.849f, -0.180f), exit = new Vector3(1.88f, 0.70f, 0.14f), drop = new Vector3(0.44f, 0.350f, 0.660f) },
            hoodHinge = new Vector3(0f, 1.0603f, 1.4813f), hoodSwing = -0.1333f,
            trunkHinge = new Vector3(0f, 1.0925f, -1.7618f), trunkSwing = 0.1528f,
            // a round lid on the right rear fender, that opens forward
            fuelHinge = new Vector3(0.9979f, 0.8326f, -1.8089f), fuelTurn = Quaternion.identity, fuelSwing = -0.2778f,
            gloveHinge = new Vector3(0.4773f, 0.8119f, 0.8938f), visorHinge = new Vector3(0.3393f, 1.4581f, 0.6130f), radioAt = new Vector3(0f, 0.6647f, 0.900f),
            headLamp = new Vector3(0.610f, 0.768f, 3.070f), tailLamp = new Vector3(0.805f, 0.835f, -2.390f), cabinLamp = new Vector3(0f, 1.40f, 0.10f),

            length = 5.79f, width = 2.10f, height = 0.96f, halfBase = 1.650f,

            // a long bay under a hood that falls low toward the nose: the panel of the radiator is low too
            engineKind = Parts.Modern,
            engine = new Vector3(0f, 0.230f, 1.984f), engineSize = Built.StormbirdSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.230f, 2.0335f), scale = 0.830f,
                frontPanel = false, frontWall = 0.830f, frontZ = 0.670f, batteryX = 0.595f, tankX = -0.595f, radiator = 0.455f, panelFrom = 0.450f, panelTo = 0.727f, lip = -0.236f, ledge = 0.981f,
                brakeX = -0.500f, braceY = 0.760f,
                f0 = new Vector2(0.805f, 0.781f), f1 = new Vector2(0.727f, 0.752f), f2 = new Vector2(0.727f, 0.015f), bolt = new Vector2(0.766f, 0.767f), brace = new Vector2(0.787f, 0.774f)
            },

            // a black hood over the dials: revs and speed beside each other, the fuel is the lower one of the small pair on the right; the clock over the gear in the middle
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.5026f, 0.9164f, 0.8744f), n = NDash, length = 0.044f, reach = 118f },
                new OwnGauge { at = new Vector3(-0.2363f, 0.8778f, 0.8794f), n = NDash, length = 0.017f, reach = 52f },
                new OwnGauge { at = new Vector3(-0.3140f, 0.9164f, 0.8744f), n = NDash, length = 0.044f, reach = 118f }
            },
            speedScale = 240f, speedScaleMph = 140f, revScale = 7000f,
            clockAt = new Vector3(-0.4083f, 0.9526f, 0.8698f), clockN = NDash, hourHand = 0.0125f, minuteHand = 0.0190f,
            gearAt = new Vector3(-0.4083f, 0.8826f, 0.8797f), gearN = NDash, gearSide = 0.034f,
            lightsSwitch = new Vector3(-0.0713f, 0.8175f, 0.8910f), trunkSwitch = new Vector3(0.0046f, 0.8175f, 0.8910f), acSwitch = new Vector3(0.0805f, 0.8175f, 0.8910f), switchN = NDash,
            keyAt = new Vector3(-0.2415f, 0.8035f, 0.8915f), keyN = NDash,
            domeAt = new Vector3(0f, 1.508f, 0.245f),

            // at the Forsaken Airfield (formerPos: where earlier builds had it)
            startId = "stormbird1989", startScene = "AirfieldRegion",
            plainPos = new Vector3(1076f, 260.98f, 1718f), plainRot = new Quaternion(0f, 0.1305f, 0f, 0.9914f),
            startPos = new[] { new Vector3(59.402466f, 159.82571f, -538.6788f) },
            startRot = new[] { new Quaternion(-0.02252152f, 0.551196f, -0.03400903f, 0.8333782f) }
        };
    }
}