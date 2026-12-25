using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Caprolet Suburbia 4x4 1994": a long, tall family truck with four doors, worn white with a dark strip along its sides and a blue cabin
    /// (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else painted (suburbia.*, made by tools\NewVehicle\Lore). It carries
    /// the injected V8 of around 1990 (HoodEfi.cs): the parts fit all four that do. What it opens behind is a tailgate, and the snow back there lies on its roof.
    /// Off in Mod Options as it comes.
    /// </summary>
    internal static class SuburbiaCar
    {
        // the face of its dashboard leans back a little
        static readonly Vector3 NDash = new Vector3(0f, -0.1322f, -0.9912f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Suburbia", family = "CarSedanSuburbia", name = "Caprolet Suburbia 4x4 1994",
            option = () => Settings.Suburbia(), kind = VehKind.Suburbia,
            looks = new[] { new CarLook("Suburbia", "suburbia") },

            eye = new Vector3(-0.4715f, 1.702f, 0.3525f), rearEye = new Vector3(-0.4715f, 1.6445f, -0.763f),
            steerAt = new Vector3(-0.4715f, 1.33975f, 0.824f), steerAxis = new Vector3(0f, 0.60f, -0.80f),
            wheels = new[] { new Vector3(-0.8832f, 0.460f, 2.1005f), new Vector3(0.8832f, 0.460f, 2.1005f), new Vector3(-0.8832f, 0.460f, -1.7405f), new Vector3(0.8832f, 0.460f, -1.7405f) },
            tyreRadius = 0.460f,
            front = new OwnDoors { hinge = new Vector3(1.08f, 1.08f, 1.4795f), grip = new Vector3(1.095f, 1.290f, 0.205f), exit = new Vector3(1.92f, 0.77f, 0.55f), drop = new Vector3(0.47f, 0.678f, 0.930f) },
            rear = new OwnDoors { hinge = new Vector3(1.08f, 1.08f, 0.059f), grip = new Vector3(1.095f, 1.290f, -0.918f), exit = new Vector3(1.92f, 0.77f, -0.55f), drop = new Vector3(0.47f, 0.678f, -0.150f) },
            hoodHinge = new Vector3(0f, 1.5295f, 1.508f), hoodSwing = -0.1333f,
            // the tailgate falls back until it lies flat; the snow behind lies on the roof
            trunkHinge = new Vector3(0f, 0.9039f, -3.132f), trunkSwing = -0.25f, roofSnow = true,
            // a round lid on the left, behind the wheel, that opens forward
            fuelHinge = new Vector3(-1.0800f, 1.0580f, -2.6740f), fuelTurn = Quaternion.identity, fuelSwing = 0.2778f,
            gloveHinge = new Vector3(0.5261f, 1.2443f, 1.1016f), visorHinge = new Vector3(0.385f, 1.9877f, 0.8478f), visorSwing = -0.31f, radioAt = new Vector3(-0.069f, 1.3685f, 1.084f),
            headLamp = new Vector3(0.704f, 1.194f, 2.920f), tailLamp = new Vector3(1.000f, 1.253f, -3.060f), cabinLamp = new Vector3(0f, 1.92f, 0.15f),

            length = 6.40f, width = 2.22f, height = 1.24f, halfBase = 1.9205f,

            // a wide square bay: the engine in the middle of it, battery and washer tank in its front corners beside the radiator
            engineKind = Parts.Modern,
            engine = new Vector3(0f, 0.574f, 1.9885f), engineSize = Built.SuburbiaSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.574f, 1.973f), scale = 0.745f, wide = 0.245f,
                frontPanel = false, frontWall = 1.0846f, frontZ = 0.940f, batteryX = 0.700f, tankX = -0.700f, radiator = 0.500f, panelFrom = 0.8426f, panelTo = 0.909f, lip = 0.145f,
                brakeX = -0.616f, braceY = 1.030f,
                f0 = new Vector2(1.1346f, 0.875f), f1 = new Vector2(0.9246f, 0.8195f), f2 = new Vector2(0.9246f, 0.030f), bolt = new Vector2(1.065f, 0.8534f), brace = new Vector2(1.1037f, 0.8627f)
            },

            // speed and revs are round dials beside each other, the fuel is the upper one of the small pair on the left; the clock over the gear on the right
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.4094f, 1.3309f, 1.0840f), n = NDash, length = 0.043f, reach = 128f },
                new OwnGauge { at = new Vector3(-0.6555f, 1.3746f, 1.0782f), n = NDash, length = 0.023f, reach = 62f },
                new OwnGauge { at = new Vector3(-0.5474f, 1.3309f, 1.0840f), n = NDash, length = 0.050f, reach = 128f }
            },
            speedScale = 200f, speedScaleMph = 140f,
            clockAt = new Vector3(-0.2990f, 1.3711f, 1.0787f), clockN = NDash, hourHand = 0.0164f, minuteHand = 0.0245f,
            gearAt = new Vector3(-0.2990f, 1.2850f, 1.0911f), gearN = NDash, gearSide = 0.034f,
            lightsSwitch = new Vector3(-0.1668f, 1.2625f, 1.0971f), trunkSwitch = new Vector3(-0.0690f, 1.2625f, 1.0971f), acSwitch = new Vector3(0.0288f, 1.2625f, 1.0971f), switchN = NDash,
            keyAt = new Vector3(-0.2220f, 1.2650f, 1.0949f), keyN = NDash,
            domeAt = new Vector3(0f, 2.050f, 0.10f),

            // in Pleasant Valley (formerPos: where earlier builds had it)
            startId = "suburbia1994", startScene = "RuralRegion",
            formerPos = new[] { new Vector3(1040f, 261.47f, 1745f) },
            startPos = new[] { new Vector3(2382.5586f, 52.904533f, 2247.4448f) },
            startRot = new[] { new Quaternion(-0.01971763f, -0.32332194f, -0.01140378f, 0.9460149f) }
        };
    }
}