using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Foster G1 1948": the half-ton pickup of a farm, dark green, with a wooden bed and a bench for two (OwnCar.cs), made only as the vehicles of
    /// the game are: few shapes, everything else painted (geeone.*, made by tools\NewVehicle\Lore). It has an engine of its own, a grey inline six
    /// (HoodSix.cs), and a heater where the others have A/C. Its tailgate is the "trunk": the bed holds what a trunk holds. Off in Mod Options as it comes.
    /// Its word can not have "Foster" in it: that is how the Nebula is told apart.
    /// </summary>
    internal static class G1Car
    {
        // the plate with the gauges and the grille of the heater lean back a little; the knobs are under the edge of the plate
        static readonly Vector3 NDash = new Vector3(0f, 0.0633f, -0.998f), NKnobs = new Vector3(0f, -0.21f, -0.978f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Geeone", family = "CarSedanGeeone", name = "Foster G1 1948",
            option = () => Settings.FosterG1(), kind = VehKind.FosterG1,
            looks = new[] { new CarLook("Geeone", "geeone") },

            eye = new Vector3(-0.414f, 1.725f, 0.177f),
            steerAt = new Vector3(-0.4198f, 1.2880f, 0.5335f), steerAxis = new Vector3(0f, 0.6293f, -0.7771f),
            wheels = new[] { new Vector3(-0.8878f, 0.4025f, 1.8652f), new Vector3(0.8878f, 0.4025f, 1.8652f), new Vector3(-0.8878f, 0.4025f, -1.4652f), new Vector3(0.8878f, 0.4025f, -1.4652f) },
            tyreRadius = 0.4025f,
            front = new OwnDoors { hinge = new Vector3(0.93f, 1.05f, 0.994f), grip = new Vector3(0.948f, 1.300f, 0.180f), exit = new Vector3(1.83f, 0.77f, 0.25f), drop = new Vector3(0.44f, 0.600f, 0.560f) },
            hoodHinge = new Vector3(0f, 1.4835f, 1.1775f), hoodSwing = -0.1333f,
            // the tailgate falls back until it lies flat, and the snow of the bed stays in the bed
            trunkHinge = new Vector3(0f, 0.7429f, -2.5784f), trunkSwing = -0.25f, bed = true,
            // the cap, on the corner behind the right door, looks out and back: it hangs from its lower edge, and the mouth of the tank is seen
            fuelHinge = new Vector3(0.8761f, 1.2282f, -0.1733f), fuelTurn = Quaternion.FromToRotation(Vector3.up, new Vector3(-0.60f, 0f, -0.80f)), fuelSwing = 0.2600f,
            gloveHinge = new Vector3(0f, 1.2857f, 0.8026f), visorHinge = new Vector3(0.290f, 1.952f, 0.799f), visorSwing = -0.33f, radioAt = new Vector3(-0.009f, 1.245f, 0.800f),
            headLamp = new Vector3(0.5693f, 0.8257f, 2.615f), tailLamp = new Vector3(0.8556f, 0.7372f, -2.5508f), cabinLamp = new Vector3(0f, 2.00f, -0.02f),

            length = 5.45f, width = 2.12f, height = 1.15f, halfBase = 1.665f, tank = 60f,

            engineKind = Parts.Six,
            engine = new Vector3(0f, 0.500f, 1.674f), engineSize = Built.FosterG1Size,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.500f, 1.799f), scale = 1f,
                frontPanel = false, frontWall = 0.741f, radiator = 0.340f,
                batteryX = 0.400f, batteryY = 0.212f, frontZ = -0.485f,
                brakeX = -0.4198f, braceY = 0.330f, column = new Vector3(0f, -0.6293f, 0.7771f), columnLength = 0.345f
            },
            heater = true,

            // revs and fuel in the two small windows on top, the speed on the big round one; the clock is in the grille of the heater
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.3025f, 1.3622f, 0.8003f), n = NDash, length = 0.040f, reach = 44f },
                new OwnGauge { at = new Vector3(-0.4083f, 1.3622f, 0.8003f), n = NDash, length = 0.040f, reach = 44f },
                new OwnGauge { at = new Vector3(-0.5543f, 1.3513f, 0.7996f), n = NDash, length = 0.052f, reach = 132f }
            },
            revScale = 4000f,
            clockAt = new Vector3(-0.0092f, 1.3685f, 0.7800f), clockN = NDash, hourHand = 0.0145f, minuteHand = 0.0215f,
            gearAt = new Vector3(-0.3025f, 1.3229f, 0.7978f), gearN = NDash, gearSide = 0.026f,
            lightsSwitch = new Vector3(-0.5808f, 1.2478f, 0.8048f), acSwitch = new Vector3(-0.5118f, 1.2478f, 0.8048f), switchN = NKnobs,      // its tailgate has no lock: no button for it
            keyAt = new Vector3(-0.2588f, 1.2363f, 0.7911f), keyN = new Vector3(0f, 0f, -1f),
            domeAt = new Vector3(0f, 2.140f, 0.160f),

            startId = "fosterg1948",
            // in the empty one of the two open sheds of the farm, looking out; if something is parked there, in the yard in front of them
            startPos = new[] { new Vector3(572.3991f, 222.1988f, 1491.2010f), new Vector3(582.9997f, 220.1799f, 1512.0000f) },
            startRot = new[] { new Quaternion(0.03076404f, -0.03619161f, 0.042724498f, 0.9979571f), new Quaternion(-0.011918113f, 0.8658411f, 0.015405527f, 0.4999399f) }
        };
    }
}