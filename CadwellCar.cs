using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Cadwell Golden 1970": a big two-door coupe of 1970, the first car of the mod's own (OwnCar.cs). A simple
    /// model, painted like the vehicles of the game (cadwell_lore.*, made by tools\NewVehicle\Lore).
    /// </summary>
    internal static class CadwellCar
    {
        // the panel of its dashboard leans back a little: a point on it from its x and y
        static readonly Vector3 N = new Vector3(0f, 0.0417f, -0.99913f);
        static Vector3 P(float x, float y) { return new Vector3(x, y, 0.85335f + (y - 0.92575f) * 0.0417f); }

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Cadwell", family = "CarSedanCadwell", name = "Cadwell Golden 1970",
            option = () => Settings.Cadwell(), kind = VehKind.Cadwell,
            looks = new[] { new CarLook("Cadwell_Lore", "cadwell_lore") },

            eye = new Vector3(-0.454f, 1.351f, 0.205f),
            steerAt = new Vector3(-0.454f, 0.9476f, 0.6734f), steerAxis = new Vector3(0f, 0.40f, -0.9165f),
            wheels = new[] { new Vector3(-0.950f, 0.406f, 2.1126f), new Vector3(0.950f, 0.406f, 2.1126f), new Vector3(-0.948f, 0.406f, -1.3926f), new Vector3(0.948f, 0.406f, -1.3926f) },
            tyreRadius = 0.408f,
            front = new OwnDoors { hinge = new Vector3(1.018f, 0.85f, 1.020f), grip = new Vector3(1.02f, 0.88f, 0.28f), exit = new Vector3(1.85f, 0.77f, 0.19f), drop = new Vector3(0.46f, 0.34f, 0.66f) },
            hoodHinge = new Vector3(0f, 1.035f, 1.142f), hoodSwing = -0.145f,
            trunkHinge = new Vector3(0f, 1.0695f, -1.595f), trunkSwing = 0.160f,
            // behind the rear plate, that comes all the way down
            fuelHinge = new Vector3(0f, 0.453f, -3.033f), fuelTurn = Quaternion.Euler(0f, 0f, -90f), fuelSwing = -0.280f,
            gloveHinge = new Vector3(0.503f, 0.714f, 0.900f), visorHinge = new Vector3(0.377f, 1.457f, 0.512f), radioAt = new Vector3(-0.305f, 0.843f, 0.900f),
            headLamp = new Vector3(0.703f, 0.729f, 3.10f), tailLamp = new Vector3(1.010f, 0.847f, -2.95f), cabinLamp = new Vector3(0f, 1.40f, -0.15f),

            length = 6.4f, width = 2.25f, height = 1.0f, halfBase = 1.75f,       // the fastest of all

            // the engine: its battery's foot on the floor of the bay, its back against the wall of the cabin
            engine = new Vector3(0f, 0.255f, 1.852f), engineSize = Built.CadwellSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.255f, 1.852f), scale = 0.9774481f,
                frontPanel = true, frontWall = 1.087f, frontZ = 0.960f, hornZ = 0.960f, barWidth = 1.585f,
                f0 = new Vector2(0.792f, 0.700f), f1 = new Vector2(0.665f, 0.480f), f2 = new Vector2(0.640f, 0.030f), bolt = new Vector2(0.728f, 0.592f), brace = new Vector2(0.735f, 0.700f)
            },

            // scales in a long window: the speed above, the revs and the fuel under it; the clock is on the wood
            gauges = new[]
            {
                new OwnGauge { at = P(-0.5865f, 0.9313f), to = P(-0.4278f, 0.9313f), n = N, length = 0.0125f },
                new OwnGauge { at = P(-0.3335f, 0.9313f), to = P(-0.22425f, 0.9313f), n = N, length = 0.0125f },
                new OwnGauge { at = P(-0.5865f, 0.9680f), to = P(-0.22425f, 0.9680f), n = N, length = 0.0180f }
            },
            clockAt = P(-0.1058f, 0.9637f), clockN = N, hourHand = 0.0165f, minuteHand = 0.0250f,
            gearAt = P(-0.3703f, 0.9378f), gearN = N, gearSide = 0.023f,
            trunkSwitch = new Vector3(-0.3013f, 0.8993f, 0.85225f), lightsSwitch = new Vector3(-0.2162f, 0.8993f, 0.85225f), acSwitch = new Vector3(-0.1311f, 0.8993f, 0.85225f), switchN = N,
            keyAt = new Vector3(-0.1035f, 0.8453f, 0.8490f), keyN = N,          // on the wood, right of the radio's knobs
            domeAt = new Vector3(0f, 1.531f, 0.12f),

            // in Pleasant Valley (formerPos: where earlier builds had it)
            startId = "cadwell1970", startScene = "RuralRegion",
            formerPos = new[] { new Vector3(1085f, 261.0491f, 1747.299f), new Vector3(1024.599f, 262.0701f, 1862.7f) },
            startPos = new[] { new Vector3(2307.5212f, 50.743313f, 2290.5173f) },
            startRot = new[] { new Quaternion(0f, 0.7675387f, 0f, 0.6410026f) }
        };
    }
}
