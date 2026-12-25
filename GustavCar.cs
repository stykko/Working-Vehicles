using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The "Caprolet Gustav Deluxe 1955": the round half-ton pickup of 1955 with a window in each rear corner of its cab, silver grey, a wooden bed and a
    /// bench of cloth (OwnCar.cs), made only as the vehicles of the game are: few shapes, everything else painted (gustav.*, made by tools\NewVehicle\Lore).
    /// It carries the grey inline six of the Foster G1 (HoodSix.cs): their parts fit both. A heater instead of A/C; its tailgate is the "trunk", and the
    /// bed holds what a trunk holds. Off in Mod Options as it comes.
    /// </summary>
    internal static class GustavCar
    {
        // the face with the two round dials leans back a little; the knobs are on the lower edge
        static readonly Vector3 NDash = new Vector3(0f, 0.0757f, -0.9971f), NKnobs = new Vector3(0f, -0.222f, -0.975f);

        public static readonly OwnCar Car = new OwnCar
        {
            word = "Gustav", family = "CarSedanGustav", name = "Caprolet Gustav Deluxe 1955",
            option = () => Settings.Gustav(), kind = VehKind.Gustav,
            looks = new[] { new CarLook("Gustav", "gustav") },

            eye = new Vector3(-0.4313f, 1.725f, 0.177f),
            steerAt = new Vector3(-0.4313f, 1.3398f, 0.5105f), steerAxis = new Vector3(0f, 0.6293f, -0.7771f),
            wheels = new[] { new Vector3(-0.8453f, 0.4221f, 1.8940f), new Vector3(0.8453f, 0.4221f, 1.8940f), new Vector3(-0.9028f, 0.4221f, -1.4940f), new Vector3(0.9028f, 0.4221f, -1.4940f) },
            tyreRadius = 0.4221f,
            front = new OwnDoors { hinge = new Vector3(0.98f, 1.05f, 0.953f), grip = new Vector3(0.991f, 1.394f, 0.068f), exit = new Vector3(1.92f, 0.77f, 0.22f), drop = new Vector3(0.44f, 0.620f, 0.560f) },
            hoodHinge = new Vector3(0f, 1.4893f, 1.2235f), hoodSwing = -0.1333f,
            // the tailgate falls back until it lies flat, and the snow of the bed stays in the bed
            trunkHinge = new Vector3(0f, 0.7533f, -2.6566f), trunkSwing = -0.25f, bed = true,
            // the cap, on the corner behind the right door, looks out and back: it hangs from its lower edge, and the mouth of the tank is seen
            fuelHinge = new Vector3(0.9798f, 1.2972f, -0.1634f), fuelTurn = Quaternion.FromToRotation(Vector3.up, new Vector3(-0.4229f, 0f, -0.9062f)), fuelSwing = 0.2600f,
            gloveHinge = new Vector3(0f, 1.2765f, 0.8210f), visorHinge = new Vector3(0.325f, 1.956f, 0.777f), visorSwing = -0.33f, radioAt = new Vector3(0.0046f, 1.311f, 0.810f),
            headLamp = new Vector3(0.8648f, 1.0120f, 2.586f), tailLamp = new Vector3(0.8993f, 0.7234f, -2.6175f), cabinLamp = new Vector3(0f, 1.96f, -0.02f),

            length = 5.60f, width = 2.20f, height = 1.15f, halfBase = 1.694f, tank = 66f,

            engineKind = Parts.Six,
            engine = new Vector3(0f, 0.500f, 1.7107f), engineSize = Built.GustavSize,
            bay = new Hood.V8Place
            {
                at = new Vector3(0f, 0.500f, 1.8287f), scale = 0.95f,
                frontPanel = false, frontWall = 0.697f, radiator = 0.400f,
                batteryX = 0.400f, batteryY = 0.212f, frontZ = -0.485f,
                brakeX = -0.4539f, braceY = 0.330f, column = new Vector3(0f, -0.6293f, 0.7771f), columnLength = 0.345f
            },
            heater = true,

            // the left dial has the revs above and the fuel below, the right one the speed; the clock is in the plate of the loudspeaker
            gauges = new[]
            {
                new OwnGauge { at = new Vector3(-0.5635f, 1.3478f, 0.8241f), n = NDash, length = 0.046f, reach = 56f },
                new OwnGauge { at = new Vector3(-0.5923f, 1.2984f, 0.8204f), n = NDash, length = 0.027f, reach = 44f },
                new OwnGauge { at = new Vector3(-0.3013f, 1.3524f, 0.8245f), n = NDash, length = 0.065f, reach = 132f }
            },
            revScale = 4000f,
            clockAt = new Vector3(0.0046f, 1.3570f, 0.8248f), clockN = NDash, hourHand = 0.0145f, minuteHand = 0.0215f,
            gearAt = new Vector3(-0.3013f, 1.3122f, 0.8214f), gearN = NDash, gearSide = 0.026f,
            lightsSwitch = new Vector3(-0.5980f, 1.2420f, 0.8268f), acSwitch = new Vector3(-0.5290f, 1.2420f, 0.8268f), switchN = NKnobs,      // its tailgate has no lock: no button for it
            keyAt = new Vector3(-0.1725f, 1.2443f, 0.8072f), keyN = new Vector3(0f, 0f, -1f),
            domeAt = new Vector3(0f, 2.088f, 0.160f),

            // in Blackrock (formerPos: where earlier builds had it)
            startId = "gustav1955", startScene = "BlackrockRegion",
            formerPos = new[] { new Vector3(1126.601f, 260.9973f, 1653.001f), new Vector3(1121f, 261.99f, 1738f) },
            startPos = new[] { new Vector3(187.33618f, 178.83965f, -255.09064f) },
            startRot = new[] { new Quaternion(-0.02665709f, -0.1736437f, 0.0206214f, 0.98423177f) }
        };
    }
}