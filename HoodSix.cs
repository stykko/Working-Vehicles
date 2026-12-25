using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The petrol inline six of the mod's own vehicles (the "Foster G1 1948", the "Caprolet Gustav Deluxe 1955", the "Menzer Denz 300 Wagon 1982"): the grey cast-iron pushrod six of the old pickups, after the user's
    /// pictures of a rebuilt 221. One long head with the intake cast on its right side, a single carburetor under an oil-bath air cleaner and the
    /// exhaust manifold below it; spark plugs, distributor, coil, oil filter and fuel pump on the left; a generator instead of an alternator.
    /// It has no A/C but a heater: the slot of the compressor is its water pump. "Camshaft" = the rocker arms, "timing belt" = the chain, as in the
    /// V8 (HoodV8.cs), whose shapes and bay (V8Place, vBay) it borrows. Any own vehicle can carry it: engineKind = Parts.Six.
    ///
    /// Layout (engine group space, metres; x right, y up, z forward), in real width (KX = 1):
    ///   crankshaft (0, 0.20)    camshaft (-0.052, 0.296)    water pump and fan (0, 0.405)    generator (0.235, 0.300)
    ///   block z -0.36 .. 0.30   block's deck y 0.413        head y 0.4195 .. 0.5005          valve cover up to y 0.582
    ///   timing chain z 0.3125   belt z 0.4315               fan z 0.51                       radiator z 0.70
    /// </summary>
    internal partial class Hood
    {
        static bool l6 { get { return making == Parts.Six; } }

        static readonly Vector2 LnCrank = new Vector2(0f, 0.200f), LnCam = new Vector2(-0.052f, 0.296f), LnPump = new Vector2(0f, 0.405f), LnGen = new Vector2(0.235f, 0.300f);
        static readonly Vector2 LnCoverO = new Vector2(-0.022f, 0.244f);            // the timing cover's outline is told from here
        const float LnMid = -0.030f, LnChainZ = 0.3125f, LnBeltZ = 0.4315f;
        static readonly Vector3 LnCarb = new Vector3(0.135f, 0.5100f, -0.035f);     // on the intake, under the carburetor
        static readonly Vector3 LnDist = new Vector3(-0.192f, 0.335f, 0.205f);      // under the distributor's cap
        const float LnDistLean = 22f, LnPlugLean = 55f;                              // how far the distributor and the spark plugs lean out to the left (degrees)

        // paint: engine grey, black for what is bolted on
        static readonly Color sGrey = new Color(0.345f, 0.355f, 0.365f), sCover = new Color(0.390f, 0.400f, 0.410f), sDark = new Color(0.270f, 0.278f, 0.287f);
        static readonly Color sFan = new Color(0.560f, 0.420f, 0.090f), sWire = new Color(0.215f, 0.220f, 0.230f);

        /// <summary>Cylinder i, 0 = the rearmost of the six.</summary>
        static float Sz(int i) { return -0.2925f + 0.105f * i; }
        /// <summary>Lines between and around the cylinders, 0..6.</summary>
        static float Sl(int j) { return -0.345f + 0.105f * j; }
        /// <summary>Up, leaning so many degrees to the left.</summary>
        static Vector3 SixLeft(float lean) { float a = lean * Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f); }
        static Vector3 SixPlugSeat(int i) { return new Vector3(-0.0880f, 0.4550f, Sz(i)); }

        /// <summary>A plain rubber hose with a clamp at each end.</summary>
        static void PlainHose(Transform parent, string name, string clamp, Vector3[] pts, float radius)
        {
            TubeO(parent, name, pts, radius, rubber);
            int n = pts.Length;
            Vector3 a = (pts[1] - pts[0]).normalized, b = (pts[n - 1] - pts[n - 2]).normalized;
            ObjMesh(parent, clamp, Geo.Torus(radius * 1.03f, 0.0036f, Sides(22), 6), pts[0] + a * 0.016f, Quaternion.FromToRotation(Vector3.up, a), silver);
            ObjMesh(parent, clamp, Geo.Torus(radius * 1.03f, 0.0036f, Sides(22), 6), pts[n - 1] - b * 0.016f, Quaternion.FromToRotation(Vector3.up, b), silver);
        }

        // ------------------------------------------------------------------ what stays on the engine

        static void SixLocked(Transform g)
        {
            // oil pan: deep behind, shallow in front, with its flange and bolts
            RCube(g, "Carter", new Vector3(0f, 0.062f, -0.155f), new Vector3(0.205f, 0.112f, 0.360f), gloss);
            RCube(g, "Carter", new Vector3(0f, 0.094f, 0.150f), new Vector3(0.195f, 0.050f, 0.270f), gloss);
            RCube(g, "BridaCarter", new Vector3(0f, 0.1195f, LnMid), new Vector3(0.284f, 0.010f, 0.655f), gloss);
            Cyl(g, "TaponCarter", new Vector3(0.050f, 0.005f, -0.250f), 0.032f, 0.010f, 'y', silver);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 7; i++) Stud(g, "PernoCarter", new Vector3(s * 0.1325f, 0.1290f, -0.320f + i * 0.097f), 0.014f, 0.009f, 'y', silver);

            // block: the crankcase, the row of cylinders on it, the camshaft's side bulging on the left; ribs, the rails along it, core plugs, the deck
            RCube(g, "Bloque", new Vector3(0f, 0.187f, LnMid), new Vector3(0.245f, 0.125f, 0.660f), sGrey);
            RCube(g, "Bloque", new Vector3(0f, 0.328f, LnMid), new Vector3(0.186f, 0.166f, 0.660f), sGrey);
            RCube(g, "Bloque", new Vector3(-0.088f, 0.292f, LnMid), new Vector3(0.052f, 0.094f, 0.655f), sGrey);
            RCube(g, "Cubierta", new Vector3(0f, 0.4116f, LnMid), new Vector3(0.182f, 0.0024f, 0.655f), iron);
            foreach (float s in new[] { -1f, 1f }) RCube(g, "RielBloque", new Vector3(s * 0.1235f, 0.2330f, LnMid), new Vector3(0.018f, 0.020f, 0.640f), sGrey);
            for (int j = 1; j < 6; j++)
            {
                RCube(g, "NervioBloque", new Vector3(0.0945f, 0.3200f, Sl(j)), new Vector3(0.012f, 0.140f, 0.018f), sGrey);
                RCube(g, "NervioBloque", new Vector3(-0.0945f, 0.3720f, Sl(j)), new Vector3(0.012f, 0.058f, 0.018f), sGrey);
                if (j != 3) RCube(g, "NervioBloque", new Vector3(-0.1225f, 0.1850f, Sl(j)), new Vector3(0.012f, 0.080f, 0.016f), sGrey);
            }
            foreach (int i in new[] { 0, 2, 3, 5 }) Cyl(g, "TaponAgua", new Vector3(0.0940f, 0.3300f, Sz(i)), 0.044f, 0.008f, 'x', rust2);

            // front face with the seat of the water pump, camshaft end, crank sprocket: what the timing cover hides
            ObjMesh(g, "FrenteBloque", Extrude(HullOutline(LnCrank, 0.110f, LnCam, 0.084f, LnCoverO, 40), 0.012f, "l6frente"), new Vector3(LnCoverO.x, LnCoverO.y, 0.2960f), Quaternion.identity, sGrey);
            RCube(g, "AsientoBomba", new Vector3(0f, 0.3870f, 0.3000f), new Vector3(0.186f, 0.042f, 0.014f), sGrey);
            Cyl(g, "PasoBomba", new Vector3(0f, 0.3870f, 0.3068f), 0.034f, 0.002f, 'z', black);
            foreach (float s in new[] { -1f, 1f }) Cyl(g, "PasoBomba", new Vector3(s * 0.078f, 0.3840f, 0.3068f), 0.010f, 0.002f, 'z', black);
            Cyl(g, "PlacaLevas", new Vector3(LnCam.x, LnCam.y, 0.3035f), 0.070f, 0.005f, 'z', iron);
            Cyl(g, "PuntaLevas", new Vector3(LnCam.x, LnCam.y, 0.3125f), 0.028f, 0.020f, 'z', steel);
            ObjMesh(g, "PinonCiguenal", Sprocket(0.0245f, 13, 0.018f), new Vector3(LnCrank.x, LnCrank.y, LnChainZ), Quaternion.identity, steel);
            Cyl(g, "CuboCiguenal", new Vector3(LnCrank.x, LnCrank.y, 0.330f), 0.040f, 0.050f, 'z', steelDark);
            foreach (Vector2 p in SixCoverBolts) Cyl(g, "BujeTapaDist", new Vector3(p.x, p.y, 0.3055f), 0.018f, 0.011f, 'z', sGrey);
            // the crankshaft's nose and the hole of the pulley's bolt: what is left once the timing cover came off with the pulley
            Cyl(g, "PuntaCiguenal", new Vector3(LnCrank.x, LnCrank.y, 0.3700f), 0.034f, 0.040f, 'z', steel);
            Cyl(g, "RoscaCiguenal", new Vector3(LnCrank.x, LnCrank.y, 0.3903f), 0.018f, 0.002f, 'z', black);

            // left side: the distributor leaning out of the block with its vacuum capsule, the oil filter hanging under it
            Vector3 da = SixLeft(LnDistLean);
            Quaternion dq = Quaternion.FromToRotation(Vector3.up, da);
            RCube(g, "BujeDistribuidor", new Vector3(-0.1300f, 0.2150f, LnDist.z), new Vector3(0.062f, 0.062f, 0.072f), sGrey);
            Rod(g, "CuerpoDistribuidor", LnDist - da * 0.130f, LnDist - da * 0.024f, 0.040f, iron);
            RevQ(g, "CuerpoDistribuidor", Profile(0f, 0f, 0.028f, 0f, 0.044f, 0.012f, 0.044f, 0.030f, 0f, 0.030f), 26, LnDist - da * 0.030f, dq, iron);
            RevQ(g, "CapsulaVacio", Profile(0f, 0f, 0.022f, 0f, 0.024f, 0.004f, 0.022f, 0.014f, 0.008f, 0.020f, 0f, 0.020f), 22, LnDist - da * 0.016f + new Vector3(0f, 0f, -0.046f), Quaternion.FromToRotation(Vector3.up, Vector3.back), zinc);
            Vector3 fa = new Vector3(-0.172f, 0.190f, 0.228f), fd = new Vector3(-0.30f, -0.95f, 0.05f).normalized;
            RCube(g, "BaseFiltroAceite", new Vector3(-0.1480f, 0.1880f, 0.2280f), new Vector3(0.070f, 0.036f, 0.066f), sDark);
            Rod(g, "BaseFiltroAceite", fa, fa + fd * 0.022f, 0.076f, sDark);
            Rod(g, "FiltroAceite", fa + fd * 0.022f, fa + fd * 0.122f, 0.080f, new Color(0.600f, 0.270f, 0.070f));
            Rod(g, "BandaFiltro", fa + fd * 0.050f, fa + fd * 0.074f, 0.0812f, new Color(0.66f, 0.63f, 0.56f));

            // mounts, fuel pump with its glass bowl, coil, dipstick
            foreach (float s in new[] { -1f, 1f })
            {
                RCube(g, "SoporteMotor", new Vector3(s * 0.1600f, 0.1780f, 0.0750f), new Vector3(0.090f, 0.060f, 0.080f), iron);
                Cyl(g, "TacoMotor", new Vector3(s * 0.2050f, 0.1280f, 0.0750f), 0.080f, 0.040f, 'y', rubber);
                RCube(g, "Travesano", new Vector3(s * 0.2900f, 0.0780f, 0.0750f), new Vector3(0.310f, 0.058f, 0.110f), gloss);
            }
            RCube(g, "BridaNafta", new Vector3(-0.1350f, 0.2050f, -0.0300f), new Vector3(0.034f, 0.056f, 0.064f), zinc);
            Rev(g, "BombaNafta", Profile(0f, 0f, 0.030f, 0f, 0.038f, 0.006f, 0.038f, 0.014f, 0.031f, 0.020f, 0.027f, 0.040f, 0.018f, 0.048f, 0f, 0.048f), 24, new Vector3(-0.1820f, 0.1950f, -0.0300f), 'y', zinc);
            Rev(g, "VasoNafta", Profile(0f, 0f, 0.013f, 0f, 0.020f, 0.006f, 0.021f, 0.034f, 0f, 0.034f), 20, new Vector3(-0.1820f, 0.1610f, -0.0300f), 'y', new Color(0.62f, 0.52f, 0.30f));
            RCube(g, "SoporteBobina", new Vector3(-0.1120f, 0.3720f, -0.0750f), new Vector3(0.042f, 0.030f, 0.044f), iron);
            Cyl(g, "Bobina", new Vector3(-0.1400f, 0.3720f, -0.0750f), 0.050f, 0.100f, 'z', gloss);
            ObjMesh(g, "AroBobina", Geo.Torus(0.0256f, 0.0024f, 22, 6), new Vector3(-0.1400f, 0.3720f, -0.0750f), RotAxis('z'), silver);
            Cyl(g, "TapaBobina", new Vector3(-0.1400f, 0.3720f, -0.0210f), 0.048f, 0.010f, 'z', new Color(0.10f, 0.09f, 0.08f));
            Cyl(g, "TorreBobina", new Vector3(-0.1400f, 0.3720f, -0.0070f), 0.021f, 0.022f, 'z', new Color(0.10f, 0.09f, 0.08f));
            TubeO(g, "TuboVarilla", new[] { new Vector3(-0.110f, 0.225f, -0.205f), new Vector3(-0.140f, 0.262f, -0.205f), new Vector3(-0.176f, 0.350f, -0.208f), new Vector3(-0.186f, 0.436f, -0.210f) }, 0.0060f, silver);
            ObjMesh(g, "AroVarilla", Geo.Torus(0.0120f, 0.0024f, 16, 6), new Vector3(-0.187f, 0.454f, -0.210f), RotAxis('x'), steel);

            // bell housing behind, with the starter's place on the left, and what fits of the gearbox before the firewall
            Rev(g, "BridaTrasera", Profile(0f, 0f, 0.172f, 0f, 0.172f, 0.022f, 0f, 0.022f), 40, new Vector3(0f, 0.222f, -0.384f), 'z', sGrey);
            Cyl(g, "BocaArranque", new Vector3(-0.202f, 0.142f, -0.358f), 0.108f, 0.060f, 'z', iron);
            RCube(g, "BocaArranque", new Vector3(-0.145f, 0.165f, -0.364f), new Vector3(0.120f, 0.095f, 0.040f), iron);
            for (int i = 0; i < 8; i++) { float a = (i * 45f + 22.5f) * Mathf.Deg2Rad; if (i != 4) Stud(g, "PernoCampana", new Vector3(Mathf.Cos(a) * 0.159f, 0.222f + Mathf.Sin(a) * 0.159f, -0.358f), 0.018f, 0.012f, 'z', silver); }
            float hl = Mathf.Clamp(-0.384f - WallAt, 0.050f, 0.210f), hs = hl / 0.210f, gl = -0.384f - hl - WallAt;
            RevQ(g, "Campana", Profile(0f, 0f, 0.172f, 0f, 0.172f, 0.014f * hs, 0.162f, 0.024f * hs, 0.120f, 0.180f * hs, 0.105f, hl, 0f, hl), 36, new Vector3(0f, 0.222f, -0.384f), Quaternion.Euler(-90f, 0f, 0f), iron);
            if (gl > 0.020f) RevQ(g, "CajaCambios", Profile(0f, 0f, 0.100f, 0f, 0.100f, gl, 0f, gl), 28, new Vector3(0f, 0.222f, -0.384f - hl), Quaternion.Euler(-90f, 0f, 0f), iron);

            // right side: the shelf of the generator; the slotted arm whose bolt keeps the belt tight
            RCube(g, "SoporteDinamo", new Vector3(0.1780f, 0.2100f, 0.2450f), new Vector3(0.150f, 0.016f, 0.150f), iron);
            Bar(g, "SoporteDinamo", new Vector2(0.1200f, 0.2000f), new Vector2(0.2350f, 0.2240f), 0.3180f, 0.034f, 0.014f, iron);
            Rod(g, "SeparadorTensor", new Vector3(0.0780f, 0.3350f, 0.3000f), new Vector3(0.0780f, 0.3350f, 0.3890f), 0.020f, iron);
            Bar(g, "BrazoTensorAcc", new Vector2(0.0780f, 0.3350f), new Vector2(0.2350f, 0.3740f), 0.3925f, 0.024f, 0.006f, steelDark);
            Bolt(g, "TornilloTensorAcc", new Vector3(0.0780f, 0.3350f, 0.3955f), 0.018f, 'z', silver, 0.024f);

            // wiring: from the coil and the oil sender back to the firewall; the earth strap
            Cyl(g, "SensorAceite", new Vector3(-0.1250f, 0.2800f, -0.1300f), 0.026f, 0.036f, 'x', zinc);
            TubeO(g, "MazoCables", new[] { new Vector3(-0.146f, 0.394f, -0.030f), new Vector3(-0.168f, 0.404f, -0.110f), new Vector3(-0.150f, 0.402f, -0.260f), new Vector3(-0.150f, 0.425f, -0.400f), By(-0.210f, 0.480f, -0.690f) }, 0.008f, rubber);
            TubeO(g, "TrenzaMasa", new[] { new Vector3(0.090f, 0.300f, -0.340f), new Vector3(0.115f, 0.345f, -0.410f), By(0.110f, 0.420f, -0.690f) }, 0.005f, new Color(0.30f, 0.30f, 0.31f));
        }

        // ------------------------------------------------------------------ the bay around it

        /// <summary>The bay of a pickup of the forties is almost empty: an upright radiator in front, the steering box, a few things on the firewall.</summary>
        static void SixBay(Transform g)
        {
            // radiator: narrow and tall, a tank above and another below, the cap in the middle
            float rw = RadHalf, rc = rw - 0.018f, rz = SixRadZ;
            Color core = new Color(0.09f, 0.09f, 0.10f);
            Cube(g, "Radiador", new Vector3(0f, 0.300f, rz), new Vector3(rc * 2f, 0.460f, 0.054f), core);
            int fins = Mathf.FloorToInt((rc - 0.012f) / 0.032f);
            for (int i = -fins; i <= fins; i++) Cube(g, "AletaRadiador", new Vector3(i * 0.032f, 0.300f, rz - 0.029f), new Vector3(0.006f, 0.452f, 0.005f), new Color(0.20f, 0.20f, 0.21f));
            foreach (float s in new[] { -1f, 1f }) RCube(g, "MarcoRadiador", new Vector3(s * (rc + 0.008f), 0.300f, rz), new Vector3(0.018f, 0.500f, 0.070f), gloss);
            RCube(g, "TanqueRadiador", new Vector3(0f, 0.0480f, rz), new Vector3(rw * 2f, 0.050f, 0.074f), gloss);
            var dome = new[] { new Vector2(-rw, -0.040f), new Vector2(rw, -0.040f), new Vector2(rw, 0.012f), new Vector2(rw - 0.022f, 0.034f), new Vector2(rw - 0.075f, 0.048f), new Vector2(0.075f - rw, 0.048f), new Vector2(0.022f - rw, 0.034f), new Vector2(-rw, 0.012f) };
            ObjMesh(g, "TanqueRadiador", Extrude(dome, 0.086f, "l6tanque" + Mathf.RoundToInt(rw * 1000f)), new Vector3(0f, 0.5700f, rz), Quaternion.identity, gloss);
            Cyl(g, "CuelloRadiador", new Vector3(0f, 0.6240f, rz), 0.040f, 0.022f, 'y', gloss);
            Rev(g, "TaponRadiador", Profile(0f, 0f, 0.033f, 0f, 0.036f, 0.004f, 0.036f, 0.010f, 0.024f, 0.015f, 0.022f, 0.022f, 0f, 0.022f), 24, new Vector3(0f, 0.6330f, rz), 'y', chrome);
            TubeO(g, "DerrameRadiador", new[] { new Vector3(-0.018f, 0.624f, rz), new Vector3(-0.060f, 0.632f, rz - 0.020f), new Vector3(0.012f - rw, 0.600f, rz - 0.054f), new Vector3(0.006f - rw, 0.450f, rz - 0.044f), new Vector3(0.006f - rw, 0.040f, rz - 0.046f) }, 0.0050f, rubber);
            Cyl(g, "BocaRadiador", new Vector3(0.1500f, 0.5760f, rz - 0.058f), 0.040f, 0.040f, 'z', gloss);
            Cyl(g, "BocaRadiador", new Vector3(-0.1400f, 0.0500f, rz - 0.050f), 0.040f, 0.040f, 'z', gloss);
            // two straps to the car's own front panel
            foreach (float s in new[] { -1f, 1f })
                foreach (float y in new[] { 0.190f, 0.440f })
                {
                    Vector3 on = new Vector3(s * (rw - 0.004f), y, rz + 0.026f), at = By(0f, 0f, vp.frontWall);
                    at.x = s * (rw + 0.012f); at.y = y;
                    Beam(g, "AgarreRadiador", on, at, 0.034f, 0.050f, gloss);
                }

            // steering: the column out of the firewall, straight on from the wheel, into its box on the frame
            Transform c = vBay;
            Vector3 col = new Vector3(vp.brakeX, vp.braceY, -0.700f), way = vp.column.normalized, box = col + way * vp.columnLength;
            Rod(c, "EjeVolante", col, box, 0.034f, gloss);
            Rod(c, "EjeVolante", col, col + way * 0.012f, 0.090f, rubber);
            Rod(c, "CajaDireccion", box - way * 0.020f, box + way * 0.110f, 0.074f, iron);
            RCube(c, "CajaDireccion", box + way * 0.060f + new Vector3(-0.012f, -0.012f, 0f), new Vector3(0.100f, 0.090f, 0.110f), iron);
            Stud(c, "TapaDireccion", box + way * 0.050f + new Vector3(0f, 0.045f, 0f), 0.022f, 0.012f, 'y', silver);

            // a car has inner fenders (the old pickups' own models close their bays)
            if (vp.f0.x > 0f) foreach (float s in new[] { -1f, 1f }) InnerFender(c, s);

            // on the firewall: the regulator of the generator, the starter's relay, grommets
            RCube(c, "ReguladorTension", new Vector3(0.330f, 0.480f, -0.680f), new Vector3(0.110f, 0.090f, 0.040f), gloss);
            for (int i = 0; i < 3; i++) Stud(c, "BorneRegulador", new Vector3(0.295f + i * 0.035f, 0.428f, -0.680f), 0.012f, 0.012f, 'y', copper);
            RCube(c, "BaseRegulador", new Vector3(0.330f, 0.480f, -0.697f), new Vector3(0.150f, 0.070f, 0.006f), zinc);
            foreach (Vector2 p in new[] { new Vector2(0.110f, 0.480f), new Vector2(0.175f, 0.480f), new Vector2(-0.210f, 0.480f), new Vector2(-0.110f, 0.540f) })
                Cyl(c, "Pasacables", new Vector3(p.x, p.y, -0.697f), 0.040f, 0.014f, 'z', rubber);
        }

        /// <summary>How far forward the radiator stands: a hand's breadth from the fan, or against the car's front panel when that is nearer.</summary>
        static float SixRadZ { get { return Mathf.Min(0.700f, vo.z + vp.frontWall * vs - 0.052f); } }

        // ------------------------------------------------------------------ what goes with the head: air cleaner, hoses, exhaust pipe

        static void SixTied(Transform g)
        {
            float rz = SixRadZ;
            // the oil-bath air cleaner: a cup with a wide lid over it, a band between them, the wing nut
            Vector3 f = new Vector3(LnCarb.x, 0f, LnCarb.z);
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.030f, 0f, 0.050f, 0.004f, 0.080f, 0.006f, 0.086f, 0.012f, 0.086f, 0.046f, 0f, 0.046f), 40, f + new Vector3(0f, 0.5960f, 0f), 'y', gloss);
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.0885f, 0f, 0.0885f, 0.009f, 0f, 0.009f), 40, f + new Vector3(0f, 0.6340f, 0f), 'y', silver);
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.098f, 0f, 0.104f, 0.005f, 0.104f, 0.014f, 0.098f, 0.026f, 0.080f, 0.036f, 0.046f, 0.043f, 0f, 0.045f), 44, f + new Vector3(0f, 0.6440f, 0f), 'y', gloss);
            Cyl(g, "FiltroRedondo", f + new Vector3(0f, 0.6940f, 0f), 0.022f, 0.012f, 'y', silver);
            foreach (float s in new[] { -1f, 1f }) RCube(g, "FiltroRedondo", f + new Vector3(s * 0.015f, 0.7010f, 0f), new Vector3(0.021f, 0.014f, 0.005f), silver);

            // upper radiator hose, from the thermostat over the right side of the fan
            PlainHose(g, "MangueraSuperior", "AbrazaderaManguera", new[] { new Vector3(0.067f, 0.508f, 0.3650f), new Vector3(0.078f, 0.556f, 0.3820f), new Vector3(0.118f, 0.614f, 0.4400f), new Vector3(0.150f, 0.626f, 0.5400f), new Vector3(0.151f, 0.598f, rz - 0.085f), new Vector3(0.150f, 0.578f, rz - 0.048f) }, 0.0235f);
            // lower one, from the bottom of the radiator round the left of the fan up to the pump: it goes with the pump
            PlainHose(g, "MangueraInferior", "AbrazaderaMangueraInf", new[] { new Vector3(-0.100f, 0.449f, 0.3500f), new Vector3(-0.150f, 0.440f, 0.3680f), new Vector3(-0.198f, 0.352f, 0.4200f), new Vector3(-0.205f, 0.220f, 0.5000f), new Vector3(-0.168f, 0.100f, rz - 0.105f), new Vector3(-0.140f, 0.052f, rz - 0.040f) }, 0.0215f);
            // the heater's two hoses: from the back of the head, and along the intake from the thermostat's housing
            TubeO(g, "MangueraCalefaccion", new[] { new Vector3(0.036f, 0.470f, -0.350f), new Vector3(0.046f, 0.476f, -0.392f), Half(0.080f, 0.460f, -0.430f), By(0.110f, 0.480f, -0.690f) }, 0.0110f, rubber);
            TubeO(g, "MangueraCalefaccion", new[] { new Vector3(0.080f, 0.468f, 0.3080f), new Vector3(0.118f, 0.494f, 0.3040f), new Vector3(0.178f, 0.512f, 0.2300f), new Vector3(0.206f, 0.510f, 0.0800f), new Vector3(0.208f, 0.506f, -0.1300f), new Vector3(0.186f, 0.500f, -0.3200f), By(0.175f, 0.480f, -0.690f) }, 0.0110f, rubber);
            // fuel: from the pump on the left, round the back of the engine, to the carburetor
            TubeO(g, "LineaNafta", new[] { new Vector3(-0.182f, 0.243f, -0.030f), new Vector3(-0.196f, 0.290f, -0.050f), new Vector3(-0.176f, 0.330f, -0.150f), new Vector3(-0.132f, 0.400f, -0.310f), new Vector3(-0.060f, 0.470f, -0.374f), new Vector3(0.080f, 0.508f, -0.372f), new Vector3(0.140f, 0.548f, -0.250f), new Vector3(0.140f, 0.556f, -0.092f) }, 0.0042f, copper);
            // vacuum for the distributor: round the front of the valve cover
            TubeO(g, "VacioDistribuidor", new[] { new Vector3(-0.186f, 0.321f, 0.138f), new Vector3(-0.182f, 0.340f, 0.112f), new Vector3(-0.128f, 0.420f, 0.292f), new Vector3(-0.070f, 0.520f, 0.314f), new Vector3(0.040f, 0.552f, 0.312f), new Vector3(0.112f, 0.545f, 0.180f), new Vector3(0.132f, 0.536f, 0.012f) }, 0.0034f, silver);
            // throttle: a rod from the firewall, a bell crank on the head
            TubeO(g, "CableAcelerador", new[] { new Vector3(0.176f, 0.538f, -0.058f), new Vector3(0.150f, 0.530f, -0.200f), new Vector3(0.060f, 0.524f, -0.372f), By(-0.110f, 0.540f, -0.690f) }, 0.0036f, aluminum);
            // exhaust pipe, from the middle of the manifold down and back
            TubeO(g, "CanoEscape", new[] { new Vector3(0.180f, 0.386f, -0.060f), new Vector3(0.184f, 0.330f, -0.066f), new Vector3(0.188f, 0.210f, -0.140f), new Vector3(0.180f, 0.095f, -0.290f), new Vector3(0.168f, 0.060f, Mathf.Max(-0.520f, WallAt + 0.010f)) }, 0.0270f, rust);
        }

        /// <summary>The battery stands at the right, by the firewall, lying along the car (in the bay's space).</summary>
        static Vector3 SixBatteryAt() { return new Vector3(vp.batteryX, vp.batteryY, vp.frontZ); }
        static readonly Quaternion SixBatteryTurn = Quaternion.Euler(0f, -90f, 0f);       // its terminals look at the engine

        /// <summary>Its tray, hold-down and cables: the red one behind the engine to the starter, the black one to the block.</summary>
        static void SixBatteryTray(Transform engine, Vector3 at)
        {
            Transform g = vBay;
            RCube(g, "BandejaBateria", at + new Vector3(0f, -0.108f, 0f), new Vector3(0.250f, 0.016f, 0.384f), gloss);
            foreach (float s in new[] { -1f, 1f })
            {
                RCube(g, "ReborBandeja", at + new Vector3(s * 0.120f, -0.090f, 0f), new Vector3(0.010f, 0.040f, 0.384f), gloss);
                Rod(g, "VarillaBateria", at + new Vector3(0f, -0.100f, s * 0.181f), at + new Vector3(0f, 0.128f, s * 0.181f), 0.008f, silver);
                Stud(g, "TuercaBateria", at + new Vector3(0f, 0.133f, s * 0.181f), 0.018f, 0.010f, 'y', silver);
            }
            RCube(g, "BarraBateria", at + new Vector3(0f, 0.122f, 0f), new Vector3(0.022f, 0.007f, 0.386f), gloss);
            Vector3 more = at + new Vector3(-0.030f, 0.150f, -0.100f), minus = at + new Vector3(-0.030f, 0.150f, 0.100f);
            float zb = Mathf.Max(-0.430f, WallAt + 0.030f);              // between the bell housing and the firewall
            TubeO(engine, "CableArranque", new[] { By(more), By(more + new Vector3(-0.050f, 0.030f, -0.010f)), new Vector3(0.170f, 0.420f, zb), new Vector3(0f, 0.430f, zb), new Vector3(-0.150f, 0.390f, zb + 0.010f), new Vector3(-0.232f, 0.310f, -0.330f), new Vector3(-0.244f, 0.254f, -0.190f), new Vector3(-0.232f, 0.216f, -0.148f), new Vector3(-0.217f, 0.206f, -0.170f) }, 0.0085f, red);
            TubeO(engine, "CableMasa", new[] { By(minus), By(minus + new Vector3(-0.045f, 0.022f, 0f)), Half(0.232f, 0.300f, -0.260f), new Vector3(0.150f, 0.262f, -0.270f), new Vector3(0.124f, 0.215f, -0.270f) }, 0.0085f, rubber);
        }

        // ------------------------------------------------------------------ gasket, head and manifolds

        static void SixGasket(Transform t)
        {
            Color dark = new Color(0.03f, 0.03f, 0.03f);
            RCube(t, "JuntaCulata", new Vector3(0f, 0.4160f, LnMid), new Vector3(0.184f, 0.0060f, 0.658f), new Color(0.52f, 0.47f, 0.41f));
            for (int i = 0; i < 6; i++)
            {
                ObjMesh(t, "AroCilindro", Geo.Torus(0.0470f, 0.0026f, 26, 6), new Vector3(0f, 0.4190f, Sz(i)), Quaternion.identity, new Color(0.62f, 0.60f, 0.56f));
                Cyl(t, "AgujeroJunta", new Vector3(0f, 0.4184f, Sz(i)), 0.090f, 0.0020f, 'y', dark);
            }
            foreach (float s in new[] { -1f, 1f })
                for (int j = 0; j <= 6; j++) Cyl(t, "AgujeroPerno", new Vector3(s * 0.0720f, 0.4186f, Mathf.Clamp(Sl(j), -0.342f, 0.282f)), 0.016f, 0.0016f, 'y', dark);
        }

        static void SixHead(Transform t)
        {
            RCube(t, "Culata", new Vector3(0f, 0.4600f, LnMid), new Vector3(0.172f, 0.0810f, 0.655f), sGrey);
            // underneath (the head as an object): combustion chambers with their valves
            for (int i = 0; i < 6; i++)
            {
                Cyl(t, "CamaraCombustion", new Vector3(0f, 0.4199f, Sz(i)), 0.086f, 0.0020f, 'y', new Color(0.05f, 0.05f, 0.05f));
                foreach (float q in new[] { -1f, 1f }) Cyl(t, "Valvula", new Vector3(0f, 0.4191f, Sz(i) + q * 0.021f), q < 0f ? 0.038f : 0.032f, 0.0024f, 'y', q < 0f ? silver : rust);
            }
            // left side: a rib between every two spark plugs, their seats in the hollows
            for (int j = 0; j <= 6; j++) RCube(t, "NervioCulata", new Vector3(-0.0880f, 0.4560f, Mathf.Clamp(Sl(j), -0.340f, 0.280f)), new Vector3(0.018f, 0.070f, j == 0 || j == 6 ? 0.026f : 0.034f), sGrey);
            Vector3 lean = SixLeft(LnPlugLean);
            for (int i = 0; i < 6; i++) Rod(t, "AsientoBujia", SixPlugSeat(i) - lean * 0.020f, SixPlugSeat(i) - lean * 0.0015f, 0.040f, sGrey);

            // right side: the intake, cast in one piece with the head: a long pipe with the carburetor's pad in its middle
            RCube(t, "AdmisionCulata", new Vector3(0.1050f, 0.4670f, -0.035f), new Vector3(0.052f, 0.048f, 0.540f), sGrey);
            Rev(t, "AdmisionCulata", Profile(0f, 0f, 0.022f, 0f, 0.032f, 0.012f, 0.034f, 0.100f, 0.034f, 0.460f, 0.032f, 0.548f, 0.022f, 0.560f, 0f, 0.560f), 22, new Vector3(0.1340f, 0.4680f, -0.315f), 'z', sGrey);
            RCube(t, "AsientoCarburador", new Vector3(LnCarb.x, 0.5000f, LnCarb.z), new Vector3(0.092f, 0.020f, 0.110f), sGrey);
            // exhaust manifold: six stubs into one iron pipe under the intake, its outlet in the middle
            for (int i = 0; i < 6; i++) Rod(t, "RamalEscape", new Vector3(0.0820f, 0.4310f, Sz(i)), new Vector3(0.1700f, 0.4140f, Sz(i) * 0.93f), 0.034f, rust);
            Rev(t, "ColectorEscape", Profile(0f, 0f, 0.018f, 0f, 0.026f, 0.010f, 0.028f, 0.180f, 0.030f, 0.250f, 0.028f, 0.330f, 0.026f, 0.530f, 0.018f, 0.540f, 0f, 0.540f), 22, new Vector3(0.1760f, 0.4130f, -0.300f), 'z', rust);
            foreach (float z in new[] { -0.180f, 0.080f }) Rev(t, "AroEscape", Profile(0f, 0f, 0.0310f, 0f, 0.0310f, 0.010f, 0f, 0.010f), 22, new Vector3(0.1760f, 0.4130f, z), 'z', rust2);
            Rod(t, "SalidaEscape", new Vector3(0.1800f, 0.4100f, -0.060f), new Vector3(0.1800f, 0.3860f, -0.060f), 0.058f, rust);
            RCube(t, "BridaEscape", new Vector3(0.1800f, 0.3830f, -0.060f), new Vector3(0.062f, 0.012f, 0.104f), rust2);
            foreach (float s in new[] { -1f, 1f }) Stud(t, "TuercaEscape", new Vector3(0.1800f, 0.3950f, -0.060f + s * 0.042f), 0.014f, 0.012f, 'y', silver);
            RCube(t, "CajaCalor", new Vector3(0.1640f, 0.4440f, -0.040f), new Vector3(0.050f, 0.036f, 0.080f), rust2);

            // thermostat's housing with its neck, on the front; the temperature sender beside it
            Rev(t, "CajaTermostato", Profile(0f, 0f, 0.031f, 0f, 0.031f, 0.010f, 0.025f, 0.014f, 0.023f, 0.030f, 0f, 0.032f), 24, new Vector3(0.0520f, 0.4660f, 0.2970f), 'z', sGrey);
            TubeO(t, "CuelloTermostato", new[] { new Vector3(0.0520f, 0.4660f, 0.3180f), new Vector3(0.0530f, 0.4700f, 0.3400f), new Vector3(0.0600f, 0.4870f, 0.3580f), new Vector3(0.0680f, 0.5140f, 0.3665f) }, 0.0205f, sGrey);
            foreach (float s in new[] { -1f, 1f }) Stud(t, "PernoTermostato", new Vector3(0.0520f + s * 0.0250f, 0.4660f - s * 0.0160f, 0.3110f), 0.013f, 0.010f, 'z', silver);
            Cyl(t, "SondaTemperatura", new Vector3(-0.0450f, 0.4700f, 0.3060f), 0.022f, 0.020f, 'z', copper);

            // one-barrel carburetor (its top goes into the air cleaner), with its bowl in front and the levers outside
            Vector3 c = new Vector3(LnCarb.x, 0f, LnCarb.z);
            RCube(t, "Carburador", c + new Vector3(0f, 0.5130f, 0f), new Vector3(0.080f, 0.008f, 0.092f), black);
            RCube(t, "Carburador", c + new Vector3(0f, 0.5260f, 0f), new Vector3(0.062f, 0.020f, 0.070f), zinc);
            Rev(t, "Carburador", Profile(0f, 0f, 0.030f, 0f, 0.030f, 0.020f, 0.033f, 0.026f, 0.033f, 0.044f, 0.040f, 0.048f, 0.040f, 0.060f, 0.030f, 0.060f, 0.030f, 0.054f, 0f, 0.054f), 26, c + new Vector3(0f, 0.5330f, 0f), 'y', zinc);
            Cyl(t, "Carburador", c + new Vector3(0f, 0.5880f, 0f), 0.056f, 0.0016f, 'y', new Color(0.02f, 0.02f, 0.02f));
            Rev(t, "Carburador", Profile(0f, 0f, 0.022f, 0f, 0.025f, 0.004f, 0.025f, 0.036f, 0.028f, 0.038f, 0.028f, 0.044f, 0f, 0.044f), 22, c + new Vector3(0f, 0.5300f, 0.050f), 'y', zinc);
            Cyl(t, "Cebador", c + new Vector3(0.0420f, 0.5620f, 0f), 0.034f, 0.020f, 'x', gloss);
            Cyl(t, "EjeAcelerador", c + new Vector3(0.0360f, 0.5260f, -0.012f), 0.008f, 0.030f, 'x', silver);
            RCube(t, "PalancaAcelerador", c + new Vector3(0.0410f, 0.5330f, -0.018f), new Vector3(0.004f, 0.034f, 0.014f), silver);
            Stud(t, "EntradaNafta", c + new Vector3(0.005f, 0.5560f, -0.050f), 0.018f, 0.020f, 'z', copper);
        }

        // ------------------------------------------------------------------ valve cover and rockers

        static void SixCover(Transform t)
        {
            var o = new[] { new Vector2(-0.0660f, -0.0370f), new Vector2(0.0660f, -0.0370f), new Vector2(0.0660f, 0.0080f), new Vector2(0.0610f, 0.0220f), new Vector2(0.0480f, 0.0320f), new Vector2(0.0250f, 0.0370f), new Vector2(-0.0250f, 0.0370f), new Vector2(-0.0480f, 0.0320f), new Vector2(-0.0610f, 0.0220f), new Vector2(-0.0660f, 0.0080f) };
            RCube(t, "JuntaTapa", new Vector3(0f, 0.5023f, LnMid), new Vector3(0.1520f, 0.0036f, 0.6300f), rubber);
            RCube(t, "BridaTapa", new Vector3(0f, 0.5070f, LnMid), new Vector3(0.1580f, 0.0070f, 0.6360f), sCover);
            ObjMesh(t, "CuerpoTapa", Extrude(o, 0.5700f, "l6tapa"), new Vector3(0f, 0.5450f, LnMid), Quaternion.identity, sCover);
            // its ends slope down to the flange, as a pressed cover's do
            foreach (float s in new[] { -1f, 1f })
            {
                var e = new Vector2[o.Length];
                for (int i = 0; i < e.Length; i++) e[i] = new Vector2(o[i].x * 0.94f, i < 2 ? o[i].y : (o[i].y + 0.037f) * 0.80f - 0.037f);
                ObjMesh(t, "CuerpoTapa", Extrude(e, 0.0200f, "l6tapaPunta"), new Vector3(0f, 0.5450f, LnMid + s * 0.2950f), Quaternion.identity, sCover);
            }
            foreach (float s in new[] { -1f, 1f }) RCube(t, "NervioTapa", new Vector3(s * 0.0200f, 0.5820f, -0.0750f), new Vector3(0.0090f, 0.0050f, 0.4000f), sCover);
            // six bolts around the flange; the middle one of the right side stands clear of the carburetor
            foreach (float z in new[] { -0.2850f, -0.0200f, 0.2450f }) Bolt(t, "PernoTapa", new Vector3(-0.0725f, 0.5105f, z), 0.0145f, 'y', silver, 0.030f);
            foreach (float z in new[] { -0.2850f, 0.1100f, 0.2450f }) Bolt(t, "PernoTapa", new Vector3(0.0725f, 0.5105f, z), 0.0145f, 'y', silver, 0.030f);
            // the oil filler: a high cap that breathes, at the front end
            Rev(t, "BocaAceite", Profile(0f, 0f, 0.024f, 0f, 0.022f, 0.004f, 0.022f, 0.018f, 0f, 0.018f), 24, new Vector3(0f, 0.5800f, 0.2050f), 'y', sCover);
            Rev(t, "TaponAceite", Profile(0f, 0f, 0.032f, 0f, 0.034f, 0.003f, 0.034f, 0.030f, 0.030f, 0.038f, 0.018f, 0.043f, 0f, 0.044f), 28, new Vector3(0f, 0.5950f, 0.2050f), 'y', gloss);
        }

        /// <summary>The rocker arms on their shaft, over the head: twelve of them, four stands.</summary>
        static void SixRockers(Transform t)
        {
            Cyl(t, "EjeBalancines", new Vector3(0f, 0.5365f, LnMid), 0.0170f, 0.6200f, 'z', silver);
            for (int j = 0; j <= 6; j += 2)
            {
                float z = Mathf.Clamp(Sl(j), -0.3300f, 0.2700f);
                RCube(t, "SoporteBalancin", new Vector3(0f, 0.5180f, z), new Vector3(0.0340f, 0.0350f, 0.0250f), alum);
                Cyl(t, "TapaCojinete", new Vector3(0f, 0.5365f, z), 0.0260f, 0.0230f, 'z', alum);
                Bolt(t, "PernoTapaLeva", new Vector3(0f, 0.5480f, z), 0.0140f, 'y', silver, 0.036f);
            }
            for (int i = 0; i < 6; i++)
                foreach (float q in new[] { -1f, 1f })
                {
                    float z = Sz(i) + q * 0.0220f, tilt = ((i * 2 + (q > 0f ? 1 : 0)) % 3 - 1) * 5f;
                    RCube(t, "Balancin", new Vector3(0f, 0.5410f, z), new Vector3(0.0860f, 0.0160f, 0.0180f), steel).transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                    Cyl(t, "CuboBalancin", new Vector3(0f, 0.5365f, z), 0.0260f, 0.0220f, 'z', steel);
                    Rod(t, "VarillaEmpuje", new Vector3(-0.0370f, 0.4995f, z), new Vector3(-0.0360f, 0.5380f, z), 0.0080f, silver);
                }
        }

        // ------------------------------------------------------------------ spark plugs, distributor cap and wires

        static void SixPlugs(Transform t, bool prop)
        {
            Color ceramic = new Color(0.86f, 0.85f, 0.80f), body = new Color(0.58f, 0.59f, 0.61f);
            for (int i = 0; i < 6; i++)
            {
                var p = new GameObject("BujiaL6").transform;
                p.SetParent(t, false);
                if (prop) p.localPosition = new Vector3((i % 2 - 0.5f) * 0.068f, 0f, (i / 2 - 1f) * 0.068f);
                else { p.localPosition = SixPlugSeat(i); p.localRotation = Quaternion.FromToRotation(Vector3.up, SixLeft(LnPlugLean)); }
                Rev(p, "RoscaBujia", Profile(0f, -0.017f, 0.0065f, -0.017f, 0.0065f, 0.003f, 0f, 0.003f), 14, Vector3.zero, 'y', body);
                for (int k = 0; k < 4; k++) Cyl(p, "FiletePerfil", new Vector3(0f, -0.013f + k * 0.0036f, 0f), 0.0145f, 0.0012f, 'y', silver);
                Cyl(p, "ElectrodoBujia", new Vector3(0f, -0.021f, 0f), 0.003f, 0.010f, 'y', black);
                Stud(p, "TuercaBujia", new Vector3(0f, 0.008f, 0f), 0.030f, 0.016f, 'y', silver);
                Cyl(p, "CuerpoBujia", new Vector3(0f, 0.021f, 0f), 0.021f, 0.012f, 'y', body);
                Rev(p, "AisladorBujia", Profile(0f, 0f, 0.0105f, 0f, 0.0105f, 0.010f, 0.0125f, 0.013f, 0.0125f, 0.016f, 0.0105f, 0.019f, 0.0125f, 0.022f, 0.0105f, 0.025f, 0.0125f, 0.028f, 0.0105f, 0.031f, 0.0095f, 0.036f, 0f, 0.036f), 18, new Vector3(0f, 0.027f, 0f), 'y', ceramic);
                Cyl(p, "BorneBujia", new Vector3(0f, 0.069f, 0f), 0.0055f, 0.014f, 'y', copper);
                Rev(p, "TuercaBorne", Profile(0f, 0f, 0.0085f, 0f, 0.0085f, 0.007f, 0f, 0.007f), 12, new Vector3(0f, 0.069f, 0f), 'y', copper);
            }
        }

        /// <summary>Which way a clip of the distributor's cap looks: outwards, one to the front (s +1) and the other to the back.</summary>
        static Vector3 SixClip(float s) { const float a = 48f * 0.01745329f; return Quaternion.FromToRotation(Vector3.up, SixLeft(LnDistLean)) * new Vector3(-Mathf.Cos(a), 0f, s * Mathf.Sin(a)); }

        static void SixWires(Transform t, bool prop)
        {
            Color bakelite = new Color(0.10f, 0.09f, 0.08f), boot = new Color(0.045f, 0.045f, 0.050f), comb = new Color(0.12f, 0.12f, 0.13f);
            Vector3 cap = LnDist, up = prop ? Vector3.up : SixLeft(LnDistLean);
            Quaternion q = Quaternion.FromToRotation(Vector3.up, up);
            RevQ(t, "TapaDistribuidor", Profile(0f, 0f, 0.047f, 0f, 0.047f, 0.028f, 0.044f, 0.034f, 0.042f, 0.042f, 0f, 0.042f), 34, cap, q, bakelite);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 d = prop ? Quaternion.Inverse(Quaternion.FromToRotation(Vector3.up, SixLeft(LnDistLean))) * SixClip(s) : SixClip(s);
                Rod(t, "BrocheTapa", cap + d * 0.047f - up * 0.008f, cap + d * 0.047f + up * 0.028f, 0.011f, silver);
                ObjMesh(t, "ArgollaBroche", Geo.Torus(0.0075f, 0.0020f, 12, 6), cap + d * 0.052f + up * 0.002f, Quaternion.FromToRotation(Vector3.up, d), silver);
            }
            // towers: from the one nearest to the front spark plug round the cap to the rearmost, so that the wires never cross
            var tower = new Vector3[6];
            for (int n = 0; n < 6; n++)
            {
                float a = (30f - n * 60f) * Mathf.Deg2Rad;
                Vector3 r = q * new Vector3(Mathf.Cos(a) * 0.0300f, 0f, Mathf.Sin(a) * 0.0300f);
                tower[n] = cap + r + up * 0.058f;
                RevQ(t, "TorreTapa", Profile(0f, 0f, 0.0088f, 0f, 0.0088f, 0.018f, 0f, 0.018f), 12, cap + r + up * 0.042f, q, bakelite);
                RevQ(t, "BotaTorre", Profile(0f, 0f, 0.0108f, 0f, 0.0100f, 0.015f, 0.0070f, 0.022f, 0f, 0.022f), 14, tower[n] - up * 0.004f, q, boot);
            }
            Vector3 middle = cap + up * 0.064f;
            RevQ(t, "TorreCentral", Profile(0f, 0f, 0.0105f, 0f, 0.0105f, 0.024f, 0f, 0.024f), 12, cap + up * 0.042f, q, bakelite);
            RevQ(t, "BotaCentral", Profile(0f, 0f, 0.0130f, 0f, 0.0120f, 0.018f, 0.0080f, 0.026f, 0f, 0.026f), 14, middle - up * 0.004f, q, boot);

            for (int n = 0; n < 6; n++)
            {
                int i = 5 - n;
                Vector3 tw = tower[n], axis = SixLeft(LnPlugLean), end = SixPlugSeat(i) + axis * 0.088f;
                if (prop)
                {
                    // as an object: the cap with its wires in a bunch
                    axis = Vector3.up;
                    end = cap + new Vector3(n % 2 == 0 ? 0.060f : -0.060f, 0.010f, -0.100f - n * 0.050f);
                    TubeO(t, "CableBujia", new[] { tw + up * 0.012f, tw + new Vector3(0f, 0.045f, -0.020f), Vector3.Lerp(tw, end, 0.6f) + new Vector3(0f, 0.045f, 0f), end + new Vector3(0f, 0.010f, 0f) }, 0.0058f, sWire);
                }
                else
                {
                    // up from the tower, back along the head outside the plugs, in over them and down into the boot
                    float h = n * 0.0075f;
                    var p = new List<Vector3> { tw + up * 0.012f, tw + up * 0.046f + new Vector3(-0.004f, 0f, 0f) };
                    if (n == 0) p.Add(new Vector3(-0.214f, 0.486f, 0.236f));
                    else
                    {
                        p.Add(new Vector3(-0.232f - n * 0.002f, 0.500f + h * 0.5f, 0.205f - n * 0.010f));
                        if (n > 1) p.Add(new Vector3(-0.212f, 0.543f + h, Mathf.Lerp(0.150f, end.z + 0.060f, 0.35f)));
                        p.Add(new Vector3(-0.200f, 0.549f + h * 0.7f, end.z + 0.048f));
                    }
                    p.Add(end + axis * 0.026f + new Vector3(0f, 0.012f, 0.006f));
                    p.Add(end - axis * 0.004f);
                    TubeO(t, "CableBujia", p.ToArray(), 0.0058f, sWire);
                }
                Quaternion b = Quaternion.FromToRotation(Vector3.up, axis);
                Vector3 foot = end - axis * 0.054f;
                RevQ(t, "BotaBujia", Profile(0f, 0f, 0.0160f, 0f, 0.0168f, 0.016f, 0.0130f, 0.040f, 0.0085f, 0.054f, 0f, 0.055f), 16, foot, b, boot);
                RevQ(t, "TerminalBota", Profile(0f, 0f, 0.0130f, 0f, 0.0130f, 0.004f, 0f, 0.004f), 14, foot - axis * 0.0015f, b, silver);
            }
            if (!prop)
                foreach (float z in new[] { 0.090f, -0.115f })
                    RCube(t, "PeineCables", new Vector3(-0.2090f, 0.5640f, z), new Vector3(0.016f, 0.050f, 0.010f), comb);
            // from the coil to the middle of the cap
            Vector3 coil = prop ? cap + new Vector3(-0.110f, 0.020f, 0.060f) : new Vector3(-0.1400f, 0.3720f, 0.0030f);
            TubeO(t, "CableBobina", prop ? new[] { middle + up * 0.012f, middle + up * 0.050f + new Vector3(-0.020f, 0f, 0.014f), coil + new Vector3(0f, 0.050f, 0f), coil }
                                         : new[] { middle + up * 0.012f, middle + up * 0.040f + new Vector3(0.006f, 0f, -0.020f), new Vector3(-0.192f, 0.424f, 0.098f), new Vector3(-0.146f, 0.386f, 0.046f), coil }, 0.0064f, sWire);
        }

        // ------------------------------------------------------------------ front of the engine

        static readonly Vector2[] SixCoverBolts =
        {
            new Vector2(-0.0830f, 0.1320f), new Vector2(0.0830f, 0.1320f), new Vector2(-0.1170f, 0.2450f), new Vector2(0.0890f, 0.2480f), new Vector2(-0.1030f, 0.3470f), new Vector2(0.0120f, 0.3340f),
        };

        /// <summary>Timing chain with the camshaft's sprocket: one big bolt in the middle holds it.</summary>
        static void SixChain(Transform t)
        {
            ObjMesh(t, "PinonLevas", Sprocket(0.0490f, 26, 0.016f), new Vector3(LnCam.x, LnCam.y, LnChainZ), Quaternion.identity, steel);
            Cyl(t, "CuboPinonLevas", new Vector3(LnCam.x, LnCam.y, 0.3215f), 0.046f, 0.005f, 'z', steelDark);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Cyl(t, "AlivianePinon", new Vector3(LnCam.x + Mathf.Cos(a) * 0.0330f, LnCam.y + Mathf.Sin(a) * 0.0330f, 0.3207f), 0.0130f, 0.001f, 'z', steelDark); }
            Bolt(t, "PernoPinonL6", new Vector3(LnCam.x, LnCam.y, 0.3240f), 0.0200f, 'z', silver, 0.020f);
            var path = BeltPath(new[] { new Pulley(LnCrank, 0.0240f, 1), new Pulley(LnCam, 0.0485f, 1) }, 0.0050f);
            ObjMesh(t, "CadenaDistribucion", BeltMesh(path, LnChainZ, 0.0130f, 0.0050f, 0.0018f, 0.0090f, "l6cadena"), Vector3.zero, Quaternion.identity, new Color(0.27f, 0.27f, 0.28f));
        }

        /// <summary>The timing cover comes off with the crankshaft's pulley and its big bolt, that stand in front of it (as the V8's).</summary>
        static void SixTimingCover(Transform t)
        {
            Vector2 o = LnCoverO;
            ObjMesh(t, "TapaDistribucion", CoverMesh(HullOutline(LnCrank, 0.0900f, LnCam, 0.0660f, o, 56), 0.0360f, 0.0050f, "l6tapaDist"), new Vector3(o.x, o.y, 0.3000f), Quaternion.identity, sDark);
            Rev(t, "RetenCiguenal", Profile(0.024f, 0f, 0.046f, 0f, 0.044f, 0.008f, 0.026f, 0.008f, 0.024f, 0f), 32, new Vector3(LnCrank.x, LnCrank.y, 0.3360f), 'z', sDark);
            Rev(t, "NervioTapaDist", Profile(0.030f, 0f, 0.040f, 0f, 0.040f, 0.004f, 0.030f, 0.004f, 0.030f, 0f), 30, new Vector3(LnCam.x, LnCam.y, 0.3355f), 'z', sDark);
            foreach (Vector2 p in SixCoverBolts)
            {
                Cyl(t, "OrejaTapaDist", new Vector3(p.x, p.y, 0.3230f), 0.0220f, 0.0240f, 'z', sDark);
                Bolt(t, "PernoTapaDist", new Vector3(p.x, p.y, 0.3350f), 0.0140f, 'z', silver, 0.030f);
            }
            Rev(t, "CrankDamper", Profile(0f, 0f, 0.030f, 0f, 0.030f, 0.024f, 0.070f, 0.030f, 0.076f, 0.034f, 0.076f, 0.058f, 0.070f, 0.062f, 0f, 0.062f), 36, new Vector3(LnCrank.x, LnCrank.y, 0.3560f), 'z', steelDark);
            VPulley(t, "CrankPulley", LnCrank, 0.4235f, 0.085f, 1, gloss);
            Bolt(t, "TornilloPolea", new Vector3(LnCrank.x, LnCrank.y, 0.4335f), 0.038f, 'z', silver, 0.060f);
        }

        /// <summary>A single V belt: crankshaft, generator, water pump.</summary>
        static void SixBelt(Transform t)
        {
            const float th = 0.0080f;
            ObjMesh(t, "CorreaAccesorios", BeltMesh(BeltPath(new[] { new Pulley(LnCrank, 0.079f, 1), new Pulley(LnGen, 0.0355f, 1), new Pulley(LnPump, 0.054f, 1) }, th), LnBeltZ, 0.0100f, th, 0f, 0f, "l6correa"), Vector3.zero, Quaternion.identity, beltC);
        }

        /// <summary>The water pump (in the A/C compressor's slot): it feeds the radiator and the heater, and carries the fan.</summary>
        static void SixPumpPart(Transform t)
        {
            float x = LnPump.x, y = LnPump.y;
            Rev(t, "BombaAgua", Profile(0f, 0f, 0.046f, 0f, 0.049f, 0.005f, 0.049f, 0.030f, 0.040f, 0.042f, 0.024f, 0.050f, 0.022f, 0.108f, 0f, 0.108f), 30, new Vector3(x, y, 0.3160f), 'z', sGrey);
            foreach (float s in new[] { -1f, 1f })
            {
                Bar(t, "OrejaBomba", new Vector2(x + s * 0.020f, 0.3920f), new Vector2(s * 0.0780f, 0.3840f), 0.3145f, 0.034f, 0.014f, sGrey);
                Bolt(t, "PernoCompresor", new Vector3(s * 0.0780f, 0.3840f, 0.3215f), 0.0160f, 'z', silver, 0.030f);
            }
            TubeO(t, "BocaBomba", new[] { new Vector3(-0.0240f, 0.4240f, 0.3440f), new Vector3(-0.0620f, 0.4390f, 0.3460f), new Vector3(-0.1080f, 0.4510f, 0.3510f) }, 0.0190f, sGrey);
            for (int i = 0; i < 4; i++) { float a = (45f + i * 90f) * Mathf.Deg2Rad; Stud(t, "PernoBomba", new Vector3(x + Mathf.Cos(a) * 0.0400f, y + Mathf.Sin(a) * 0.0400f, 0.3560f), 0.011f, 0.008f, 'z', silver); }
            VPulley(t, "PoleaAgua", LnPump, 0.4235f, 0.060f, 1, gloss);
            Cyl(t, "PoleaAgua", new Vector3(x, y, 0.4360f), 0.050f, 0.012f, 'z', steelDark);
        }

        /// <summary>The generator of the time: a long black drum with a band over its brushes, a fan behind its pulley, two ears.</summary>
        static void SixGenerator(Transform t, bool prop)
        {
            float x = LnGen.x, y = LnGen.y;
            Cyl(t, "CuerpoDinamo", new Vector3(x, y, 0.2500f), 0.1130f, 0.2060f, 'z', gloss);
            Cyl(t, "BandaDinamo", new Vector3(x, y, 0.1860f), 0.1160f, 0.0440f, 'z', steelDark);
            RCube(t, "BandaDinamo", new Vector3(x - 0.0400f, y + 0.0440f, 0.1860f), new Vector3(0.018f, 0.018f, 0.016f), silver);
            Rev(t, "TapaDinamo", Profile(0f, 0f, 0.030f, 0f, 0.034f, 0.006f, 0.054f, 0.010f, 0.0575f, 0.014f, 0.0575f, 0.022f, 0f, 0.022f), 32, new Vector3(x, y, 0.1290f), 'z', iron);
            Rev(t, "TapaDinamo", Profile(0f, 0f, 0.0575f, 0f, 0.0575f, 0.010f, 0.048f, 0.018f, 0.024f, 0.024f, 0.022f, 0.036f, 0f, 0.036f), 32, new Vector3(x, y, 0.3520f), 'z', iron);
            foreach (float s in new[] { -1f, 1f }) Stud(t, "TornilloPasante", new Vector3(x + s * 0.0420f, y, 0.1330f), 0.012f, 0.010f, 'z', silver);
            foreach (float z in new[] { 0.2200f, 0.2500f })
            {
                Cyl(t, "BorneDinamo", new Vector3(x + 0.0240f, y + 0.0540f, z), 0.018f, 0.008f, 'y', new Color(0.10f, 0.09f, 0.08f));
                Stud(t, "BorneDinamo", new Vector3(x + 0.0240f, y + 0.0620f, z), 0.011f, 0.010f, 'y', copper);
            }
            // pulley with its fan
            Cyl(t, "EjePolea", new Vector3(x, y, 0.4100f), 0.018f, 0.060f, 'z', silver);
            Cyl(t, "PoleaAltPlato", new Vector3(x, y, 0.4060f), 0.0980f, 0.0030f, 'z', steelDark);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; RCube(t, "PoleaAltAleta", new Vector3(x + Mathf.Cos(a) * 0.0360f, y + Mathf.Sin(a) * 0.0360f, 0.4000f), new Vector3(0.024f, 0.004f, 0.012f), steelDark).transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); }
            VPulley(t, "PoleaAlternador", LnGen, 0.4235f, 0.0415f, 1, gloss);
            Stud(t, "TuercaPolea", new Vector3(x, y, 0.4390f), 0.022f, 0.012f, 'z', silver);
            // ears: the lower one on the shelf's front plate, the upper one held by the slotted arm
            RCube(t, "OrejaInferior", new Vector3(x, y - 0.0680f, 0.3320f), new Vector3(0.036f, 0.044f, 0.013f), iron);
            Bolt(t, "PernoOreja", new Vector3(x, y - 0.0760f, 0.3385f), 0.018f, 'z', silver, 0.034f);
            RCube(t, "OrejaTrasera", new Vector3(x, y - 0.0660f, 0.1800f), new Vector3(0.034f, 0.030f, 0.013f), iron);
            RCube(t, "OrejaSuperior", new Vector3(x, y + 0.0680f, 0.3820f), new Vector3(0.032f, 0.038f, 0.014f), iron);
            RCube(t, "OrejaSuperior", new Vector3(x, y + 0.0560f, 0.3660f), new Vector3(0.032f, 0.016f, 0.030f), iron);
            Bolt(t, "PernoOrejaSup", new Vector3(x, y + 0.0740f, prop ? 0.3890f : 0.3955f), 0.018f, 'z', silver, 0.030f);
            if (prop) return;
            TubeO(t, "CableBateria", new[] { new Vector3(x + 0.024f, y + 0.068f, 0.2200f), new Vector3(x + 0.052f, y + 0.078f, 0.1500f), new Vector3(0.300f, 0.374f, 0.000f), new Vector3(0.306f, 0.390f, -0.200f), By(0.295f, 0.424f, -0.660f) }, 0.0055f, red);
        }

        /// <summary>The fan of the time: six broad pressed blades on a spider, bolted with a spacer to the pump's pulley.</summary>
        static void SixFan(Transform t)
        {
            Vector3 c = new Vector3(LnPump.x, LnPump.y, 0f);
            Rev(t, "SeparadorVentilador", Profile(0f, 0f, 0.036f, 0f, 0.036f, 0.006f, 0.030f, 0.010f, 0.030f, 0.050f, 0.040f, 0.054f, 0.040f, 0.060f, 0f, 0.060f), 28, c + new Vector3(0f, 0f, 0.4420f), 'z', gloss);
            for (int i = 0; i < 3; i++) RCube(t, "AraniaVentilador", c + new Vector3(0f, 0f, 0.5055f), new Vector3(0.1900f, 0.0280f, 0.0050f), sFan).transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f + 30f);
            ObjMesh(t, "AspasVentilador", SixBlades(), c + new Vector3(0f, 0f, 0.5100f), Quaternion.identity, sFan);
            Cyl(t, "CuboVentilador", c + new Vector3(0f, 0f, 0.5090f), 0.0760f, 0.0060f, 'z', sFan);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Bolt(t, "PernoVentilador", c + new Vector3(Mathf.Cos(a) * 0.0250f, Mathf.Sin(a) * 0.0250f, 0.5120f), 0.0140f, 'z', silver, 0.0240f);
            }
        }

        static Mesh SixBlades()
        {
            Mesh m;
            if (Geo.Cached("l6aspas", out m)) return m;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var tr = new List<int>();
            float[] at = { 0f, 0.30f, 0.62f, 0.90f, 1f }, chord = { 0.040f, 0.066f, 0.082f, 0.086f, 0.066f };
            const int NC = 3;
            const float rootR = 0.046f, tipR = 0.192f, th = 0.0024f;
            var grid = new Vector3[at.Length, NC + 1];
            for (int i = 0; i < at.Length; i++)
            {
                float pitch = Mathf.Lerp(34f, 26f, at[i]) * Mathf.Deg2Rad;
                Vector3 along = new Vector3(Mathf.Cos(pitch), 0f, Mathf.Sin(pitch)), off = new Vector3(-Mathf.Sin(pitch), 0f, Mathf.Cos(pitch));
                for (int j = 0; j <= NC; j++)
                {
                    float u = j / (float)NC - 0.5f;
                    grid[i, j] = new Vector3(0f, Mathf.Lerp(rootR, tipR, at[i]), 0f) + along * (u * chord[i]) + off * (0.007f * (1f - 4f * u * u));
                }
            }
            for (int b = 0; b < 6; b++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, b * 60f);
                for (int i = 0; i < at.Length - 1; i++)
                    for (int j = 0; j < NC; j++)
                    {
                        Vector3 p0 = grid[i, j], p1 = grid[i + 1, j], p2 = grid[i + 1, j + 1], p3 = grid[i, j + 1], n = Vector3.Cross(p1 - p0, p3 - p0).normalized;
                        if (n.z < 0f) n = -n;
                        foreach (float s in new[] { -1f, 1f })
                        {
                            Vector3 d = n * (th * 0.5f * s);
                            Quad(v, nr, tr, q * (p0 + d), q * (p1 + d), q * (p2 + d), q * (p3 + d), q * (n * s));
                        }
                    }
            }
            m = Geo.FromLists(v, nr, tr, "l6aspas");
            Geo.Keep("l6aspas", m);
            return m;
        }

        // ------------------------------------------------------------------ what you see when a part is missing

        void SixInternal(Transform g)
        {
            boresGO = new GameObject("Cilindros"); boresGO.transform.SetParent(g, false);
            studsGO = new GameObject("PernosCulata"); studsGO.transform.SetParent(g, false);
            rockersGO = new GameObject("Resortes"); rockersGO.transform.SetParent(g, false);
            Transform b = boresGO.transform, st = studsGO.transform, r = rockersGO.transform;
            Color dark = new Color(0.03f, 0.03f, 0.03f);
            for (int i = 0; i < 6; i++)
            {
                float z = Sz(i);
                Cyl(b, "Camisa", new Vector3(0f, 0.4132f, z), 0.092f, 0.0020f, 'y', dark);
                ObjMesh(b, "AroCamisa", Geo.Torus(0.0462f, 0.0026f, 26, 6), new Vector3(0f, 0.4140f, z), Quaternion.identity, new Color(0.50f, 0.50f, 0.48f));
                Cyl(b, "AroPiston", new Vector3(0f, 0.4144f, z), 0.082f, 0.0014f, 'y', new Color(0.12f, 0.12f, 0.12f));
                Cyl(b, "Piston", new Vector3(0f, 0.4152f, z), 0.076f, 0.0014f, 'y', aluminum);
                foreach (float q in new[] { -1f, 1f })
                {
                    Rev(r, "ResorteValvula", Profile(0f, 0f, 0.0125f, 0f, 0.0125f, 0.005f, 0.0108f, 0.0075f, 0.0125f, 0.010f, 0.0108f, 0.0125f, 0.0125f, 0.015f, 0.0108f, 0.0175f, 0.0125f, 0.020f, 0.0125f, 0.024f, 0f, 0.024f), 16, new Vector3(0.0340f, 0.5005f, z + q * 0.0220f), 'y', new Color(0.30f, 0.14f, 0.09f));
                    Cyl(r, "PlatilloValvula", new Vector3(0.0340f, 0.5255f, z + q * 0.0220f), 0.0200f, 0.0030f, 'y', silver);
                }
            }
            foreach (float s in new[] { -1f, 1f })
                for (int j = 0; j <= 6; j++) Cyl(st, "HeadStud", new Vector3(s * 0.0720f, 0.4185f, Mathf.Clamp(Sl(j), -0.342f, 0.282f)), 0.0130f, 0.0160f, 'y', silver);
        }

        // ------------------------------------------------------------------ bolts and what turns

        void SixFasteners()
        {
            // head bolts: along both sides of the rockers, under the valve cover
            foreach (float s in new[] { -1f, 1f })
                for (int j = 0; j <= 6; j += 2) Bolt(pz[Parts.Head], "PernoCulataWV", new Vector3(s * 0.0545f, 0.5005f, Mathf.Clamp(Sl(j), -0.3300f, 0.2700f)), 0.0180f, 'y', silver, 0.050f);
            if (batteryGO != null) foreach (float sx in new[] { -1f, 1f }) Clamp(batteryGO.transform, new Vector3(sx * 0.10f, 0.150f, 0.08f), sx);

            fasteners = new List<Fastener>();
            Vector3 fw = Vector3.forward, top = Vector3.up, lean = SixLeft(LnPlugLean);
            Func<Vector3, Vector3> front = a => fw, up = a => top, plug = a => lean;
            Add(Parts.Cap, null, "PernoTapa", new[] { "PernoTapa" }, 0.012f, up, 0.032f, true, true, "bolt");
            Add(Parts.Head, null, "PernoCulataWV", new[] { "PernoCulataWV" }, 0.012f, up, 0.045f, true, true, "bolt");
            Add(Parts.SparkPlugs, null, "TuercaBujia", null, 0.022f, plug, 0.065f, true, true, "plug");
            Add(Parts.Cables, null, "BotaBujia", new[] { "BotaBujia", "TerminalBota" }, 0.020f, plug, 0.035f, false, false, "clip");
            Add(Parts.Cables, null, "BrocheTapa", new[] { "BrocheTapa", "ArgollaBroche" }, 0.014f, a => SixClip(a.z >= LnDist.z ? 1f : -1f), 0.014f, false, false, "clip");
            Add(Parts.Alternator, null, "PernoOreja", new[] { "PernoOreja" }, 0.012f, front, 0.030f, true, true, "bolt");
            Add(Parts.Alternator, null, "PernoOrejaSup", new[] { "PernoOrejaSup" }, 0.012f, front, 0.026f, true, true, "bolt");
            Add(Parts.Camshaft, null, "PernoTapaLeva", new[] { "PernoTapaLeva" }, 0.010f, up, 0.026f, true, true, "bolt");
            Add(Parts.TimingBelt, null, "PernoPinonL6", new[] { "PernoPinonL6" }, 0.010f, front, 0.018f, true, true, "bolt");
            Add(Parts.TimingCover, null, "PernoTapaDist", new[] { "PernoTapaDist" }, 0.010f, front, 0.022f, true, true, "bolt");
            Add(Parts.TimingCover, null, "TornilloPolea", new[] { "TornilloPolea" }, 0.010f, front, 0.034f, true, true, "bolt");
            Add(Parts.AcCompressor, null, "PernoCompresor", new[] { "PernoCompresor" }, 0.010f, front, 0.026f, true, true, "bolt");
            Add(Parts.Starter, null, "PernoArranque", new[] { "PernoArranque" }, 0.010f, front, 0.024f, true, true, "bolt");
            Add(Parts.Fan, null, "PernoVentilador", new[] { "PernoVentilador" }, 0.010f, front, 0.020f, true, true, "bolt");
            Add(Parts.AccBelt, group.transform, "TornilloTensorAcc", new[] { "TornilloTensorAcc" }, 0.010f, front, 0.016f, true, true, "bolt");
            Add(BatteryPart, null, "AbrazaderaBorne", new[] { "AbrazaderaBorne" }, 0.012f, up, 0.03f, true, false, "clamp");
        }

        static Dictionary<string, KeyValuePair<Vector2, float>> SixSpinners()
        {
            const float gen = 0.079f / 0.0355f;
            return new Dictionary<string, KeyValuePair<Vector2, float>>
            {
                { "CrankPulley", Pair(LnCrank, 1f) }, { "CrankDamper", Pair(LnCrank, 1f) }, { "TornilloPolea", Pair(LnCrank, 1f) }, { "PinonCiguenal", Pair(LnCrank, 1f) }, { "CuboCiguenal", Pair(LnCrank, 1f) },
                { "PoleaAgua", Pair(LnPump, SixPumpTurns) }, { "PoleaAlternador", Pair(LnGen, gen) }, { "PoleaAltPlato", Pair(LnGen, gen) }, { "PoleaAltAleta", Pair(LnGen, gen) },
                { "PinonLevas", Pair(LnCam, 0.5f) }, { "CuboPinonLevas", Pair(LnCam, 0.5f) }, { "AlivianePinon", Pair(LnCam, 0.5f) }, { "PuntaLevas", Pair(LnCam, 0.5f) },
            };
        }
        const float SixPumpTurns = 0.079f / 0.054f;

        // ------------------------------------------------------------------ putting it together

        /// <summary>Everything of the six that goes in the part slots, plus what stays. Called by Build in place of the other engines' pieces.</summary>
        void SixBuild(Transform g)
        {
            MakeBay(g);
            SixLocked(g);
            SixBay(g);
            SixTied(g);
            for (int i = 0; i < Parts.Count; i++)
            {
                var t = new GameObject(Parts.Names[i]).transform;
                t.SetParent(g, false);
                pz[i] = t;
            }
            for (int i = 0; i < Parts.Turbo; i++) SixPart(pz[i], i, false);
            SixInternal(g);
        }

        /// <summary>One part of the six, on the engine or as a loose object.</summary>
        static void SixPart(Transform t, int slot, bool prop)
        {
            switch (slot)
            {
                case Parts.Alternator: SixGenerator(t, prop); break;
                case Parts.SparkPlugs: SixPlugs(t, prop); break;
                case Parts.Cables: SixWires(t, prop); break;
                case Parts.Cap: SixCover(t); break;
                case Parts.Head: SixHead(t); break;
                case Parts.Gasket: SixGasket(t); break;
                case Parts.Camshaft: SixRockers(t); break;
                case Parts.TimingBelt: SixChain(t); break;
                case Parts.TimingCover: SixTimingCover(t); break;
                case Parts.AccBelt: SixBelt(t); break;
                case Parts.AcCompressor: SixPumpPart(t); break;
                case Parts.Starter: Starter(t); break;
                case Parts.Fan: SixFan(t); break;
            }
        }

        void SixAttachments(Transform g)
        {
            Attach(g, Parts.Head, "FiltroRedondo", "MangueraSuperior", "AbrazaderaManguera", "MangueraCalefaccion", "LineaNafta", "VacioDistribuidor", "CableAcelerador", "CanoEscape");
            Attach(g, Parts.AcCompressor, "MangueraInferior", "AbrazaderaMangueraInf");
            Attach(g, Parts.Starter, "CableArranque");
        }
    }
}
