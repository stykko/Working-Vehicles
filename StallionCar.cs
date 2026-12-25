using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Foster Stallion LX 1987": a small sporty hatchback with two doors, worn dark blue with a black strip low along its sides and a blue cloth cabin
    /// (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else painted (stallion.*, made by tools\NewVehicle\Lore). It carries
    /// the injected V8 of around 1990 (HoodEfi.cs): the parts fit all four that do. What it opens behind is the whole hatch, with the rear window in it.
    /// Off in Mod Options as it comes.
    /// </summary>
    internal static class StallionCar
    {
        // the face of its dashboard leans back a little
        static readonly Vector3 NDash = new Vector3(0f, -0.1269f, -0.9919f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Stallion", family = "CarSedanStallion", name = "Foster Stallion LX 1987",
            option = () => Settings.Stallion(), kind = VehKind.Stallion,
            looks = new[] { new CarLook("Stallion", "stallion") },

            eye = new Vector3(-0.4083f, 1.248f, 0.176f),
            steerAt = new Vector3(-0.4083f, 0.920f, 0.5728f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.8372f, 0.3588f, 1.8280f), new Vector3(0.8372f, 0.3588f, 1.8280f), new Vector3(-0.8372f, 0.3588f, -1.1080f), new Vector3(0.8372f, 0.3588f, -1.1080f) },
            tyreRadius = 0.3588f,
            front = new OwnDoors { hinge = new Vector3(0.998f, 0.75f, 1.165f), grip = new Vector3(1.012f, 0.906f, -0.198f), exit = new Vector3(1.82f, 0.70f, 0.12f), drop = new Vector3(0.44f, 0.350f, 0.660f) },
            hoodHinge = new Vector3(0f, 1.0235f, 1.2973f), hoodSwing = -0.1333f,
            // the hatch goes up with the rear window in it
            trunkHinge = new Vector3(0f, 1.5157f, -0.7440f), trunkSwing = 0.1528f, hatch = true,
            // a square lid on the right rear fender, that opens forward
            fuelHinge = new Vector3(0.9718f, 0.8326f, -1.6617f), fuelTurn = Quaternion.identity, fuelSwing = -0.2778f,
            gloveHinge = new Vector3(0.4773f, 0.8119f, 0.8938f), visorHinge = new Vector3(0.3249f, 1.4373f, 0.5929f), radioAt = new Vector3(0f, 0.6647f, 0.900f),
            headLamp = new Vector3(0.518f, 0.736f, 2.760f), tailLamp = new Vector3(0.7705f, 0.8395f, -2.040f), cabinLamp = new Vector3(0f, 1.38f, 0.10f),

            length = 5.24f, width = 2.01f, height = 0.96f, halfBase = 1.468f,

            // a short bay under a hood that falls low: a smaller engine, the radiator close to its fan
            engineKind = Parts.Modern,
            engine = new Vector3(0f, 0.245f, 1.800f), engineSize = Built.StallionSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.245f, 1.8495f), scale = 0.830f,
                frontPanel = false, frontWall = 0.745f, frontZ = 0.585f, batteryX = 0.595f, tankX = -0.595f, radiator = 0.455f, panelFrom = 0.450f, panelTo = 0.728f, lip = -0.212f, ledge = 0.900f,
                brakeX = -0.500f, braceY = 0.600f,
                f0 = new Vector2(0.800f, 0.619f), f1 = new Vector2(0.722f, 0.586f), f2 = new Vector2(0.722f, 0.015f), bolt = new Vector2(0.761f, 0.6025f), brace = new Vector2(0.782f, 0.6115f)
            },

            // a square black box: revs and speed beside each other, the fuel is the lower one of the small pair on the right; the clock over the gear in the middle
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.5026f, 0.9164f, 0.8744f), n = NDash, length = 0.044f, reach = 118f },
                new OwnGauge { at = new Vector3(-0.2363f, 0.8778f, 0.8794f), n = NDash, length = 0.017f, reach = 52f },
                new OwnGauge { at = new Vector3(-0.3140f, 0.9164f, 0.8744f), n = NDash, length = 0.044f, reach = 118f }
            },
            speedScale = 200f, speedScaleMph = 140f, revScale = 7000f,
            clockAt = new Vector3(-0.4083f, 0.9526f, 0.8698f), clockN = NDash, hourHand = 0.0125f, minuteHand = 0.0190f,
            gearAt = new Vector3(-0.4083f, 0.8826f, 0.8797f), gearN = NDash, gearSide = 0.034f,
            lightsSwitch = new Vector3(-0.0713f, 0.8175f, 0.8910f), trunkSwitch = new Vector3(0.0046f, 0.8175f, 0.8910f), acSwitch = new Vector3(0.0805f, 0.8175f, 0.8910f), switchN = NDash,
            keyAt = new Vector3(-0.2415f, 0.8035f, 0.8915f), keyN = NDash,
            domeAt = new Vector3(0f, 1.495f, 0.245f),

            // at the Forsaken Airfield (formerPos: where earlier builds had it)
            startId = "stallion1987", startScene = "AirfieldRegion",
            plainPos = new Vector3(1049f, 261.56f, 1718f), plainRot = new Quaternion(0f, 0.6088f, 0f, 0.7934f),
            startPos = new[] { new Vector3(115.876915f, 160.14806f, -628.8909f) },
            startRot = new[] { new Quaternion(0f, 0.9602783f, 0f, 0.27904433f) }
        };
    }
}