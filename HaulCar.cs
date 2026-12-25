using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The numbers of the "Last Resort" cargo trailer: a small container of the cannery of Bleak Inlet on one axle, to be towed by any vehicle
    /// but the snowmobile (Trailer.cs). Metres of the game, in its own space: x right, y up, z forward, the ground at y 0, the box around z 0.
    /// </summary>
    internal static class HaulCar
    {
        public static readonly OwnCar Car = new OwnCar
        {
            word = "Haul", family = "CarSedanHaul", name = "Last Resort Cargo Trailer",
            option = Settings.Haul, kind = VehKind.Haul,
            looks = new[] { new CarLook("Haul", "haul") },
            trailer = new TrailerPlan
            {
                coupler = new Vector3(0f, 0.5313f, 2.5358f),
                axle = -0.184f, track = 1.041f, wheel = new Vector3(1.0408f, 0.391f, -0.184f), radius = 0.391f,
                hinge = new Vector3(0.8188f, 0f, -1.6445f), swing = 118f,
                doors = new Vector3(0f, 1.417f, -1.652f),
                boxAt = new Vector3(0f, 1.475f, -0.069f), boxSize = new Vector3(1.81f, 1.71f, 3.08f),
                leg = new Vector3(0f, 0f, 2.070f), legUp = 0.345f, legDown = 0.170f,
                load = "GEAR_CannedSardines", loadCount = 8
            },
            tank = 0f, noBattery = true, turn = 1f,
            length = 4.4f, width = 2.4f, height = 2.0f, halfBase = 1.0f,
            // in Pleasant Valley (formerPos: where earlier builds had it)
            startId = "haul1987", startScene = "RuralRegion",
            formerPos = new[] { new Vector3(1192.5f, 265.917f, 1338.5f), new Vector3(1090.0f, 261.359f, 1726.0f) },
            startPos = new[] { new Vector3(657.188f, 139.31923f, 2278.7761f) },
            startRot = new[] { new Quaternion(0.07754319f, -0.7800402f, -0.07253818f, 0.6166544f) }
        };
    }
}