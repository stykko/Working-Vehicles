using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Sykoo Sunday Snowmobile 1990": a small utility snowmobile of 1990, white hood and long black seat, with a wooden crate on its rack (OwnCar.cs),
    /// made only as the vehicles of the game are: few shapes, everything else painted (sykoo.*, made by tools\NewVehicle\Lore). It rides on two skis and a
    /// track, has no cabin, and carries an engine of its own: a two-stroke single that starts by pulling a cord (HoodStroke.cs), so no battery either.
    /// Off in Mod Options as it comes.
    /// </summary>
    internal static class SykooCar
    {
        static readonly Vector3 NFace = new Vector3(0f, 0.6691f, -0.7431f);          // the box of the gauges looks at the rider

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Sykoo", family = "CarSedanSykoo", name = "Sykoo Sunday Snowmobile 1990",
            option = () => Settings.Sykoo(), kind = VehKind.Snowmobile,
            looks = new[] { new CarLook("Sykoo", "sykoo") },
            sled = true, noBattery = true, engineKind = Parts.Stroke, tank = 26f, sink = 0.030f,

            eye = new Vector3(0f, 1.4375f, -0.805f),
            steerAt = new Vector3(0f, 0.7130f, 0f), steerAxis = new Vector3(0f, 0.92f, -0.39f),
            // the skis, that steer, and the last wheels of the track
            wheels = new[] { new Vector3(-0.3910f, 0.2300f, 0.8280f), new Vector3(0.3910f, 0.2300f, 0.8280f), new Vector3(-0.1978f, 0.1380f, -1.3915f), new Vector3(0.1978f, 0.1380f, -1.3915f) },
            tyreRadius = 0.0978f, trackPitch = 0.0738f,
            // one gets on from either side: the "doors" are the two halves of the seat
            front = new OwnDoors { hinge = new Vector3(0.12f, 0.55f, -0.78f), grip = new Vector3(0.14f, 0.56f, -0.78f), exit = new Vector3(0.95f, 0.62f, -0.60f), drop = new Vector3(0.62f, 0.06f, -0.45f) },
            hoodHinge = new Vector3(0f, 0.4416f, 1.2305f), hoodSwing = 0.2000f,          // it tips forwards, over the nose
            trunkHinge = new Vector3(0f, 0.6866f, -1.2098f), trunkSwing = 0.2222f,       // the lid of the crate
            fuelHinge = new Vector3(0f, 0.7682f, -0.1208f), fuelTurn = Quaternion.identity, fuelSwing = 0.3000f,
            headLamp = new Vector3(0f, 0.8165f, 0.9590f), tailLamp = new Vector3(0f, 0.5083f, -1.6428f),

            length = 3.30f, width = 0.94f, height = 0.80f, halfBase = 1.11f, turn = 1.35f,

            engine = new Vector3(0f, 0.2070f, 0.5405f), engineSize = Built.SundaySize,
            bay = new Hood.V8Place { at = new Vector3(0f, 0.2070f, 0.5405f), scale = Built.SundaySize },

            // revs, fuel, speed: three round dials on one box
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.0909f, 0.9200f, 0.0046f), n = NFace, length = 0.0350f, reach = 122f },
                new OwnGauge { at = new Vector3(0.0840f, 0.9200f, 0.0046f), n = NFace, length = 0.0290f, reach = 58f },
                new OwnGauge { at = new Vector3(0f, 0.9200f, 0.0046f), n = NFace, length = 0.0410f, reach = 122f }
            },
            speedScale = 120f, speedScaleMph = 80f, revScale = 8000f,
            gearAt = new Vector3(0f, 0.9003f, -0.0131f), gearN = NFace, gearSide = 0.0170f,        // low on the dial of the speed, where its needle never gets
            lightsSwitch = new Vector3(-0.1553f, 0.9200f, 0.0046f), switchN = NFace,
            keyAt = new Vector3(0.1472f, 0.9200f, 0.0046f), keyN = NFace,

            // on the Coastal Highway (formerPos: where earlier builds had it)
            startId = "sunday1990", startScene = "CoastalRegion",
            formerPos = new[] { new Vector3(1181.6f, 265.7967f, 1344.6f), new Vector3(1105.002f, 261.2634f, 1690.603f) },
            startPos = new[] { new Vector3(345.906f, 189.07762f, 1155.1577f) },
            startRot = new[] { new Quaternion(0.01314416f, 0.5141613f, 0.01858915f, 0.85739136f) }
        };
    }
}