using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The front of the engine and the parts added in 1.5.0: camshaft, timing belt and its cover, accessory (serpentine) belt,
    /// A/C compressor and starter motor. Everything here is built in real engine space (no side compression: KX = 1).
    ///
    /// Layout (engine group space, metres; x right / exhaust side, y up, z forward):
    ///   crankshaft (0, 0.20)          cam axis (0, 0.585)            water pump (0, 0.43)
    ///   timing belt plane z 0.318     timing cover z 0.300 .. 0.342   accessory belt plane z 0.370
    ///   alternator (-0.234, 0.24)     A/C compressor (0.26, 0.14)    belt tensioner (-0.16, 0.40)
    /// </summary>
    internal partial class Hood
    {
        static readonly Color steel = new Color(0.36f, 0.37f, 0.39f);
        static readonly Color steelDark = new Color(0.22f, 0.22f, 0.24f);
        static readonly Color beltC = new Color(0.045f, 0.045f, 0.05f);
        static readonly Color coverC = new Color(0.11f, 0.11f, 0.12f);

        const float BeltZ = 0.370f, TimingZ = 0.318f;
        static readonly Vector2 CrankC = new Vector2(0f, 0.20f), CamC = new Vector2(0f, 0.585f), PumpC = new Vector2(0f, 0.43f);
        static readonly Vector2 AltC = new Vector2(-0.234f, 0.24f), AcC = new Vector2(0.26f, 0.14f), AccTens = new Vector2(-0.16f, 0.40f);
        static readonly Vector2 DistTens = new Vector2(0.062f, 0.40f);

        // ------------------------------------------------------------------ what stays on the engine

        /// <summary>Crank sprocket, the two tensioners (their bolts are what you loosen to take a belt off), the bosses the
        /// timing cover screws into and the compressor bracket.</summary>
        void TimingLocked(Transform g)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                ObjMesh(g, "PinonCiguenal", Sprocket(0.030f, 18, 0.020f), new Vector3(CrankC.x, CrankC.y, TimingZ), Quaternion.identity, steel);
                Cyl(g, "CuboCiguenal", new Vector3(CrankC.x, CrankC.y, 0.334f), 0.036f, 0.012f, 'z', steelDark);

                // timing belt tensioner: arm on a pivot, smooth roller, and its bolt
                Cyl(g, "PivoteTensorDist", new Vector3(0.075f, 0.345f, 0.315f), 0.016f, 0.030f, 'z', steelDark);
                Bar(g, "BrazoTensorDist", new Vector2(0.075f, 0.345f), DistTens, 0.305f, 0.016f, 0.006f, steelDark);
                Rev(g, "PoleaTensorDist", Profile(0f, 0f, 0.021f, 0f, 0.021f, 0.002f, 0.020f, 0.003f, 0.020f, 0.017f, 0.021f, 0.018f, 0.021f, 0.020f, 0f, 0.020f), 28, new Vector3(DistTens.x, DistTens.y, 0.308f), 'z', silver);
                Bolt(g, "TornilloTensorDist", new Vector3(DistTens.x, DistTens.y, 0.328f), 0.014f, 'z', silver, 0.020f);

                // accessory belt tensioner
                Cyl(g, "PivoteTensorAcc", new Vector3(-0.12f, 0.33f, 0.330f), 0.024f, 0.060f, 'z', steelDark);
                Bar(g, "BrazoTensorAcc", new Vector2(-0.12f, 0.33f), AccTens, 0.356f, 0.022f, 0.008f, steelDark);
                Rev(g, "PoleaTensorAcc", Profile(0f, 0f, 0.032f, 0f, 0.032f, 0.003f, 0.030f, 0.004f, 0.030f, 0.016f, 0.032f, 0.017f, 0.032f, 0.020f, 0f, 0.020f), 32, new Vector3(AccTens.x, AccTens.y, 0.360f), 'z', silver);
                Bolt(g, "TornilloTensorAcc", new Vector3(AccTens.x, AccTens.y, 0.380f), 0.018f, 'z', silver, 0.020f);

                // bosses on the block / head the timing cover bolts go into (the top two would hang in the air once the cover is off)
                foreach (Vector2 p in CoverBolts)
                    if (p.y < 0.6f) Cyl(g, "BujeTapaDist", new Vector3(p.x, p.y, 0.318f), 0.012f, 0.036f, 'z', iron);

                // A/C compressor bracket on the right of the block
                RCube(g, "SoporteCompresor", new Vector3(0.178f, 0.14f, 0.3025f), new Vector3(0.050f, 0.11f, 0.065f), iron);
            }
            finally { KX = kx0; }
        }

        static readonly Vector2[] CoverBolts =
        {
            new Vector2(-0.070f, 0.32f), new Vector2(0.070f, 0.32f),
            new Vector2(-0.075f, 0.46f), new Vector2(0.075f, 0.46f),
            new Vector2(-0.040f, 0.656f), new Vector2(0.040f, 0.656f),
        };

        // ------------------------------------------------------------------ camshaft

        /// <summary>Shaft with eight lobes and five journals, the five bearing caps with two bolts each, and the toothed sprocket in front.</summary>
        static void Camshaft(Transform t)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                float y = CamC.y;
                Cyl(t, "EjeLevas", new Vector3(0f, y, 0.005f), 0.024f, 0.59f, 'z', steel);
                // firing order 1-3-4-2: each cylinder's lobes a quarter turn apart; exhaust ~110 degrees after intake
                // (inline 6, firing order 1-5-3-6-2-4: a third of a turn apart)
                float[] phase = NC == 6 ? new[] { 0f, 240f, 120f, 120f, 240f, 0f } : new[] { 0f, 270f, 90f, 180f };
                for (int i = 0; i < NC; i++)
                {
                    ObjMesh(t, "Leva", Lobe(0.018f, 0.010f, 0.015f), new Vector3(0f, y, Zc(i) - 0.03f), Quaternion.Euler(0f, 0f, phase[i]), steel);
                    ObjMesh(t, "Leva", Lobe(0.018f, 0.010f, 0.015f), new Vector3(0f, y, Zc(i) + 0.03f), Quaternion.Euler(0f, 0f, phase[i] + 110f), steel);
                }
                for (int j = 0; j <= NC; j++)
                {
                    float z = Zs(j);
                    Cyl(t, "MunonLeva", new Vector3(0f, y, z), 0.034f, 0.024f, 'z', silver);
                    RCube(t, "TapaCojinete", new Vector3(0f, y + 0.012f, z), new Vector3(0.075f, 0.024f, 0.026f), alum);
                    foreach (float sx in new[] { -1f, 1f })
                        Bolt(t, "PernoTapaLeva", new Vector3(sx * 0.028f, y + 0.024f, z), 0.013f, 'y', silver, 0.030f);
                }
                // sprocket (twice the crank sprocket: the cam turns at half speed), hub, bolt and timing mark
                Cyl(t, "CuboPinonLevas", new Vector3(0f, y, 0.305f), 0.046f, 0.012f, 'z', steelDark);
                ObjMesh(t, "PinonLevas", Sprocket(0.064f, 36, 0.020f), new Vector3(0f, y, TimingZ), Quaternion.identity, steel);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    Cyl(t, "AlivianePinon", new Vector3(Mathf.Cos(a) * 0.036f, y + Mathf.Sin(a) * 0.036f, TimingZ + 0.0102f), 0.026f, 0.001f, 'z', steelDark);
                }
                Stud(t, "TornilloPinon", new Vector3(0f, y, 0.331f), 0.024f, 0.010f, 'z', silver);
                RCube(t, "MarcaPinon", new Vector3(0f, y + 0.055f, TimingZ + 0.0105f), new Vector3(0.004f, 0.012f, 0.002f), new Color(0.9f, 0.9f, 0.8f));
            }
            finally { KX = kx0; }
        }

        // ------------------------------------------------------------------ timing belt and cover

        static void TimingBelt(Transform t, bool prop)
        {
            var path = BeltPath(new[]
            {
                new Pulley(CrankC, 0.030f, 1), new Pulley(DistTens, 0.021f, -1), new Pulley(CamC, 0.064f, 1),
            }, 0.004f);
            ObjMesh(t, "CorreaDistribucion", BeltMesh(path, TimingZ, 0.018f, 0.004f, 0.0018f, 0.0095f, "dist"), Vector3.zero, Quaternion.identity, beltC);
        }

        static void TimingCover(Transform t)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                const float R = 0.088f, z0 = 0.300f, zf = 0.342f;
                float zc = (z0 + zf) * 0.5f, depth = zf - z0;
                RCube(t, "TapaDistribucion", new Vector3(0f, (0.29f + CamC.y) * 0.5f, zf - 0.003f), new Vector3(2f * R, CamC.y - 0.29f, 0.006f), coverC);
                Cyl(t, "TapaDistSup", new Vector3(0f, CamC.y, zf - 0.003f), 2f * R, 0.006f, 'z', coverC);
                Rev(t, "FaldonTapaDist", Profile(R, 0f, R, depth, R - 0.006f, depth, R - 0.006f, 0f), 44, new Vector3(0f, CamC.y, z0), 'z', coverC);
                foreach (float sx in new[] { -1f, 1f })
                    RCube(t, "ParedTapaDist", new Vector3(sx * (R - 0.003f), (0.29f + CamC.y) * 0.5f, zc), new Vector3(0.006f, CamC.y - 0.29f, depth), coverC);
                RCube(t, "LabioTapaDist", new Vector3(0f, 0.293f, zc), new Vector3(2f * R, 0.006f, depth), coverC);
                // stamped ribs and the opening around the water pump shaft
                for (int i = 0; i < 3; i++)
                    RCube(t, "NervioTapaDist", new Vector3(0f, 0.34f + i * 0.045f, zf + 0.0015f), new Vector3(2f * R - 0.03f, 0.008f, 0.004f), new Color(0.15f, 0.15f, 0.16f));
                Rev(t, "ArandelaBomba", Profile(0.040f, 0f, 0.040f, 0.004f, 0.031f, 0.004f, 0.031f, 0f), 32, new Vector3(PumpC.x, PumpC.y, zf), 'z', rubber);
                foreach (Vector2 p in CoverBolts)
                    Bolt(t, "PernoTapaDist", new Vector3(p.x, p.y, zf), 0.014f, 'z', silver, 0.024f);
            }
            finally { KX = kx0; }
        }

        // ------------------------------------------------------------------ accessory belt

        static void AccBelt(Transform t)
        {
            var path = BeltPath(new[]
            {
                new Pulley(CrankC, 0.088f, 1), new Pulley(AcC, 0.062f, 1), new Pulley(PumpC, 0.060f, 1),
                new Pulley(AccTens, 0.032f, -1), new Pulley(AltC, 0.040f, 1),
            }, 0.005f);
            ObjMesh(t, "CorreaAccesorios", BeltMesh(path, BeltZ, 0.017f, 0.005f, 0f, 0f, "acc"), Vector3.zero, Quaternion.identity, beltC);
        }

        // ------------------------------------------------------------------ air brake compressor (the bus)

        /// <summary>The prison bus's air brake compressor, on the A/C's bracket and belt: a cast crankcase behind the pulley, one finned
        /// cylinder pointing out of the engine with its head, the unloader valve and the brass outlet of the line to the air tanks.
        /// The ears and their bolts are the A/C compressor's (same names, so the same unbolting works).</summary>
        static void AirCompressor(Transform t)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                Color body = new Color(0.20f, 0.21f, 0.22f), brass = new Color(0.66f, 0.50f, 0.22f);
                float x = AcC.x, y = AcC.y;
                Cyl(t, "CarterCompresorAire", new Vector3(x, y, 0.285f), 0.112f, 0.130f, 'z', body);
                Cyl(t, "TapaCarterCompresor", new Vector3(x, y, 0.218f), 0.096f, 0.010f, 'z', iron);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f + 0.4f;
                    Stud(t, "PernoTapaCompresor", new Vector3(x + Mathf.Cos(a) * 0.038f, y + Mathf.Sin(a) * 0.038f, 0.210f), 0.010f, 0.007f, 'z', silver);
                }
                Cyl(t, "NarizCompresor", new Vector3(x, y, 0.351f), 0.050f, 0.012f, 'z', iron);
                // the cylinder, out to the side, with its cooling fins and the head
                Cyl(t, "CilindroCompresorAire", new Vector3(0.335f, y, 0.28f), 0.078f, 0.070f, 'x', body);
                for (int i = 0; i < 4; i++)
                    Cyl(t, "AletaCompresorAire", new Vector3(0.312f + i * 0.016f, y, 0.28f), 0.098f, 0.004f, 'x', body);
                RCube(t, "CulataCompresorAire", new Vector3(0.379f, y, 0.28f), new Vector3(0.022f, 0.095f, 0.095f), iron);
                for (int i = 0; i < 4; i++)
                {
                    float sy = i < 2 ? -1f : 1f, sz = i % 2 == 0 ? -1f : 1f;
                    Stud(t, "PernoCulataCompresor", new Vector3(0.391f, y + sy * 0.034f, 0.28f + sz * 0.034f), 0.011f, 0.008f, 'x', silver);
                }
                Cyl(t, "ValvulaDescarga", new Vector3(0.379f, y + 0.058f, 0.305f), 0.022f, 0.020f, 'y', silver);
                Cyl(t, "SalidaAire", new Vector3(0.379f, y + 0.060f, 0.255f), 0.024f, 0.024f, 'y', brass);
                // grooved pulley in the belt plane (no clutch: it always turns) and its nut
                Rev(t, "PoleaCompresor", Profile(0f, 0f, 0.062f, 0f, 0.062f, 0.008f, 0.056f, 0.010f, 0.062f, 0.012f, 0.062f, 0.016f, 0.056f, 0.018f, 0.062f, 0.020f, 0.062f, 0.028f, 0f, 0.028f), 36, new Vector3(x, y, 0.356f), 'z', black);
                Stud(t, "TornilloCompresor", new Vector3(x, y, 0.388f), 0.018f, 0.010f, 'z', silver);
                foreach (float ey in new[] { 0.105f, 0.178f })
                {
                    RCube(t, "OrejaCompresor", new Vector3(0.205f, ey, 0.342f), new Vector3(0.032f, 0.024f, 0.014f), iron);
                    Bolt(t, "PernoCompresor", new Vector3(0.200f, ey, 0.349f), 0.015f, 'z', silver, 0.030f);
                }
            }
            finally { KX = kx0; }
        }

        // ------------------------------------------------------------------ A/C compressor

        static void AcCompressor(Transform t)
        {
            if (diesel) { AirCompressor(t); return; }      // the prison bus: no A/C, the air brakes' compressor in its place (the user)
            float kx0 = KX; KX = 1f;
            try
            {
                float x = AcC.x, y = AcC.y;
                Cyl(t, "CuerpoCompresor", new Vector3(x, y, 0.280f), 0.116f, 0.140f, 'z', aluminum);
                for (int i = 0; i < 5; i++)
                    Cyl(t, "AletaCompresor", new Vector3(x, y, 0.232f + i * 0.024f), 0.124f, 0.005f, 'z', alum);
                Cyl(t, "CabezaCompresor", new Vector3(x, y, 0.203f), 0.100f, 0.022f, 'z', iron);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f + 0.3f;
                    Stud(t, "PernoCabezaComp", new Vector3(x + Mathf.Cos(a) * 0.041f, y + Mathf.Sin(a) * 0.041f, 0.190f), 0.011f, 0.008f, 'z', silver);
                }
                Cyl(t, "PuertoCompresorA", new Vector3(0.243f, 0.205f, 0.25f), 0.026f, 0.030f, 'y', silver);
                Cyl(t, "PuertoCompresorB", new Vector3(0.281f, 0.205f, 0.25f), 0.022f, 0.030f, 'y', silver);
                RCube(t, "FichaCompresor", new Vector3(0.318f, 0.165f, 0.31f), new Vector3(0.020f, 0.026f, 0.030f), new Color(0.07f, 0.07f, 0.08f));
                Cyl(t, "NarizCompresor", new Vector3(x, y, 0.351f), 0.050f, 0.012f, 'z', alum);
                // grooved pulley in the belt plane, clutch plate and centre bolt
                Rev(t, "PoleaCompresor", Profile(0f, 0f, 0.062f, 0f, 0.062f, 0.008f, 0.056f, 0.010f, 0.062f, 0.012f, 0.062f, 0.016f, 0.056f, 0.018f, 0.062f, 0.020f, 0.062f, 0.028f, 0f, 0.028f), 36, new Vector3(x, y, 0.356f), 'z', black);
                Rev(t, "PlacaEmbragueAC", Profile(0f, 0f, 0.046f, 0f, 0.046f, 0.006f, 0f, 0.006f), 28, new Vector3(x, y, 0.384f), 'z', new Color(0.16f, 0.16f, 0.17f));
                Stud(t, "TornilloCompresor", new Vector3(x, y, 0.394f), 0.014f, 0.008f, 'z', silver);
                // mounting ears on the bracket and their bolts
                foreach (float ey in new[] { 0.105f, 0.178f })
                {
                    RCube(t, "OrejaCompresor", new Vector3(0.205f, ey, 0.342f), new Vector3(0.032f, 0.024f, 0.014f), alum);
                    Bolt(t, "PernoCompresor", new Vector3(0.200f, ey, 0.349f), 0.015f, 'z', silver, 0.030f);
                }
            }
            finally { KX = kx0; }
        }

        // ------------------------------------------------------------------ starter motor

        static void Starter(Transform t)
        {
            float kx0 = KX; KX = 1f;
            // on the bus's longer engine the starter stays bolted to the bell housing: it moves back with it as ONE piece (not stretched:
            // stretched, its body and its flange came apart)
            if (Mapped(t))
            {
                var grp = new GameObject("ArranqueBus").transform;
                grp.SetParent(t, false);
                grp.localPosition = new Vector3(0f, 0f, MapZ(-0.318f) + 0.318f);
                t = grp;
            }
            try
            {
                Color body = new Color(0.13f, 0.13f, 0.14f);
                float x = v8 ? 0.225f : l6 ? -0.205f : -0.225f, y = 0.14f;            // the V8's is on the other side: the gearbox takes its left
                Cyl(t, "CuerpoArranque", new Vector3(x, y, -0.205f), 0.090f, 0.190f, 'z', body);
                for (int i = 0; i < 2; i++)
                    Cyl(t, "BandaArranque", new Vector3(x, y, -0.27f + i * 0.11f), 0.094f, 0.010f, 'z', steelDark);
                Rev(t, "TapaArranque", Profile(0f, 0f, 0.045f, 0f, 0.044f, 0.010f, 0.036f, 0.020f, 0.020f, 0.026f, 0f, 0.027f), 28, new Vector3(x, y, -0.110f), 'z', body);
                Cyl(t, "NarizArranque", new Vector3(x, y, -0.322f), 0.054f, 0.036f, 'z', aluminum);
                // solenoid on top with its two terminals
                Cyl(t, "Solenoide", new Vector3(x, y + 0.066f, -0.245f), 0.048f, 0.110f, 'z', new Color(0.30f, 0.30f, 0.32f));
                Cyl(t, "TapaSolenoide", new Vector3(x, y + 0.066f, -0.188f), 0.044f, 0.008f, 'z', black);
                Stud(t, "BorneSolenoide", new Vector3(x - 0.012f, y + 0.066f, -0.180f), 0.012f, 0.010f, 'z', copper);
                Stud(t, "BorneSolenoide", new Vector3(x + 0.012f, y + 0.066f, -0.180f), 0.010f, 0.010f, 'z', copper);
                // flange and its two bolts into the bell housing notch
                if (v8 || l6)
                {
                    // both bolts on the outer side, one above the other
                    float o = v8 ? 1f : -1f;
                    RCube(t, "OrejaArranque", new Vector3(x + o * 0.036f, y + 0.004f, -0.318f), new Vector3(0.080f, 0.116f, 0.012f), aluminum);
                    foreach (float sy in new[] { -0.036f, 0.044f }) Bolt(t, "PernoArranque", new Vector3(x + o * 0.062f, y + sy, -0.312f), 0.017f, 'z', silver, 0.028f);
                }
                else
                {
                RCube(t, "OrejaArranque", new Vector3(x, y, -0.318f), new Vector3(0.130f, 0.032f, 0.012f), aluminum);
                foreach (float sx in new[] { -1f, 1f })
                    Bolt(t, "PernoArranque", new Vector3(x + sx * 0.050f, y, -0.312f), 0.015f, 'z', silver, 0.028f);
                }
            }
            finally { KX = kx0; }
        }

        // ------------------------------------------------------------------ fan

        static readonly Color shroudC = new Color(0.07f, 0.07f, 0.08f);

        /// <summary>Seven curved, twisted plastic blades on a hub that bolts (4 bolts) to the fan clutch on the water pump.</summary>
        static void Fan(Transform t)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                Vector3 c = new Vector3(PumpC.x, PumpC.y, 0f);
                Rev(t, "CuboVentilador", Profile(0.034f, 0f, 0.070f, 0f, 0.073f, 0.004f, 0.073f, 0.026f, 0.069f, 0.030f, 0.034f, 0.030f, 0.034f, 0f), 36, c + new Vector3(0f, 0f, 0.440f), 'z', plastLight);
                ObjMesh(t, "AspasVentilador", FanBlades(), c + new Vector3(0f, 0f, 0.455f), Quaternion.identity, plastLight);
                for (int i = 0; i < 4; i++)
                {
                    float a = (45f + i * 90f) * Mathf.Deg2Rad;
                    Bolt(t, "PernoVentilador", c + new Vector3(Mathf.Cos(a) * 0.050f, Mathf.Sin(a) * 0.050f, 0.470f), 0.013f, 'z', silver, 0.024f);
                }
            }
            finally { KX = kx0; }
        }

        static Mesh FanBlades()
        {
            Mesh m;
            if (Geo.Cached("aspasVentilador", out m)) return m;
            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var tr = new List<int>();
            const int NS = 12, NC = 5, Blades = 7;
            const float rootR = 0.060f, tipR = 0.236f, th = 0.0035f;
            var grid = new Vector3[NS + 1, NC + 1];
            var nrm = new Vector3[NS + 1, NC + 1];
            for (int i = 0; i <= NS; i++)
            {
                float s = i / (float)NS;
                float r = Mathf.Lerp(rootR, tipR, s);
                float chord = Mathf.Lerp(0.046f, 0.088f, Mathf.Sqrt(s));
                if (s > 0.78f) chord *= Mathf.Sqrt(Mathf.Max(0.04f, 1f - Mathf.Pow((s - 0.78f) / 0.22f, 2f)));   // rounded tip
                float pitch = Mathf.Lerp(40f, 18f, s) * Mathf.Deg2Rad;
                float sweep = 0.026f * s * s;                                                                  // the tip leans back
                Vector3 cv = new Vector3(Mathf.Cos(pitch), 0f, Mathf.Sin(pitch));
                Vector3 nv = new Vector3(-Mathf.Sin(pitch), 0f, Mathf.Cos(pitch));
                for (int j = 0; j <= NC; j++)
                {
                    float u = j / (float)NC - 0.5f;
                    float camber = 0.006f * (1f - 4f * u * u);
                    grid[i, j] = new Vector3(sweep, r, 0f) + cv * (u * chord) + nv * camber;
                    nrm[i, j] = nv;
                }
            }
            for (int b = 0; b < Blades; b++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, b * 360f / Blades);
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < NS; i++)
                        for (int j = 0; j < NC; j++)
                        {
                            Vector3 n = nrm[i, j] * side;
                            Vector3 off = nrm[i, j] * (th * 0.5f * side);
                            Quad(v, nr, tr, q * (grid[i, j] + off), q * (grid[i + 1, j] + off), q * (grid[i + 1, j + 1] + off), q * (grid[i, j + 1] + off), q * n);
                        }
            }
            m = Geo.FromLists(v, nr, tr, "aspasVentilador");
            Geo.Keep("aspasVentilador", m);
            return m;
        }

        /// <summary>The fan shroud on the radiator: a ring around the blades and four arms to the radiator tanks.</summary>
        static void FanShroud(Transform g)
        {
            float kx0 = KX; KX = 1f;
            try
            {
                Rev(g, "AroVentilador", Profile(0.255f, 0f, 0.263f, 0f, 0.263f, 0.060f, 0.255f, 0.060f, 0.255f, 0f), 56, new Vector3(PumpC.x, PumpC.y, 0.490f), 'z', shroudC);
                Rev(g, "LabioAroVentilador", Profile(0.255f, 0f, 0.292f, 0f, 0.292f, 0.006f, 0.255f, 0.006f, 0.255f, 0f), 56, new Vector3(PumpC.x, PumpC.y, 0.548f), 'z', shroudC);
                foreach (float deg in new[] { 30f, 150f, 210f, 330f })
                {
                    float a = deg * Mathf.Deg2Rad;
                    Vector2 p = PumpC + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.285f;
                    Vector2 q = new Vector2(Mathf.Sign(p.x) * 0.36f, Mathf.Clamp(p.y, 0.12f, 0.60f));
                    Bar(g, "BrazoAroVentilador", p, q, 0.556f, 0.022f, 0.006f, shroudC);
                }
            }
            finally { KX = kx0; }
        }

        // ------------------------------------------------------------------ engine running: what turns

        class Spinner { public Transform t; public Vector3 pos, ctr, axis; public Quaternion rot; public float ratio; public Fastener bolt; }
        readonly List<Spinner> spinners = new List<Spinner>();
        float spinAngle;
        /// <summary>Set every frame by the mod: engine running and the player outside the vehicle (no animation while driving).</summary>
        public bool Animate;

        /// <summary>The pulleys, sprockets, camshaft and fan, with the speed of each one relative to the crankshaft.</summary>
        void GatherSpinners()
        {
            spinners.Clear();
            if (group == null) return;
            Transform g = group.transform;
            if (Kind == Parts.Stroke) { StrokeSpinners(); return; }
            bool injected = Kind == Parts.Modern, eight = Kind == Parts.Eight || injected, inline6 = Kind == Parts.Six;
            var by = injected ? EfiSpinners() : eight ? V8Spinners() : inline6 ? SixSpinners() : new Dictionary<string, KeyValuePair<Vector2, float>>
            {
                { "CrankPulley", Pair(CrankC, 1f) }, { "CrankDamper", Pair(CrankC, 1f) }, { "TornilloPolea", Pair(CrankC, 1f) },
                { "PinonCiguenal", Pair(CrankC, 1f) }, { "CuboCiguenal", Pair(CrankC, 1f) },
                { "PoleaAgua", Pair(PumpC, 1.47f) }, { "Embrague", Pair(PumpC, 1.47f) }, { "EspiralEmbrague", Pair(PumpC, 1.47f) }, { "EspiralEmbrague2", Pair(PumpC, 1.47f) },
                { "PoleaTensorAcc", Pair(AccTens, -2.75f) }, { "PoleaTensorDist", Pair(DistTens, -1.43f) },
                { "PoleaCompresor", Pair(AcC, 1.42f) }, { "PlacaEmbragueAC", Pair(AcC, 1.42f) }, { "TornilloCompresor", Pair(AcC, 1.42f) },
                { "EjeLevas", Pair(CamC, 0.5f) }, { "Leva", Pair(CamC, 0.5f) }, { "MunonLeva", Pair(CamC, 0.5f) }, { "PinonLevas", Pair(CamC, 0.5f) },
                { "CuboPinonLevas", Pair(CamC, 0.5f) }, { "AlivianePinon", Pair(CamC, 0.5f) }, { "TornilloPinon", Pair(CamC, 0.5f) }, { "MarcaPinon", Pair(CamC, 0.5f) },
            };
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            {
                KeyValuePair<Vector2, float> e;
                if (t == g || t.parent == null) continue;
                if (by.TryGetValue(t.name, out e)) AddSpinner(t, e.Key, e.Value);
                else if (t.name.StartsWith("PoleaAlt", StringComparison.Ordinal)) AddSpinner(t, eight ? VAlt : AltC, eight ? 2f : 2.2f);
            }
            if (pz[Parts.Fan] != null) AddSpinner(pz[Parts.Fan], eight ? VPump : inline6 ? LnPump : PumpC, inline6 ? SixPumpTurns : injected ? EfiPumpTurns : 1.47f);
        }

        static KeyValuePair<Vector2, float> Pair(Vector2 c, float r) { return new KeyValuePair<Vector2, float>(c, r); }

        /// <summary>'c' is the shaft seen from the front (x, y), or from the right side (z, y) when it lies 'across' the vehicle.</summary>
        void AddSpinner(Transform t, Vector2 c, float ratio, bool across = false)
        {
            if (t == null) return;
            Transform g = group.transform;
            Vector3 tg = g.InverseTransformPoint(t.position);
            spinners.Add(new Spinner
            {
                t = t, pos = t.localPosition, rot = t.localRotation, ratio = ratio,
                ctr = t.parent.InverseTransformPoint(g.TransformPoint(across ? new Vector3(tg.x, c.y, c.x) : new Vector3(c.x, c.y, tg.z))),
                axis = t.parent.InverseTransformDirection(g.TransformDirection(across ? Vector3.right : Vector3.forward)).normalized,
                bolt = fasteners.Find(f => f.movers.Exists(m => m != null && m.Pointer == t.Pointer)),
            });
        }

        void Spin(float dt)
        {
            spinAngle = (spinAngle + dt * 1300f) % 36000f;
            foreach (Spinner s in spinners)
            {
                if (s.t == null) continue;
                Quaternion q = Quaternion.AngleAxis(-spinAngle * s.ratio, s.axis);
                s.t.localRotation = q * s.rot;
                s.t.localPosition = s.ctr + q * (s.pos - s.ctr);
                if (s.bolt != null && s.bolt.shown > 0f) s.t.localPosition += s.axis * (s.bolt.travel * s.bolt.shown);      // loose: it turns with the pulley, but out of its seat
            }
        }

        // ------------------------------------------------------------------ highlight (Inspect engine: the selected part blinks)

        readonly Dictionary<int, List<Tinted>> hlLists = new Dictionary<int, List<Tinted>>();

        List<Tinted> HighlightList(int p)
        {
            List<Tinted> l;
            if (hlLists.TryGetValue(p, out l)) return l;
            l = new List<Tinted>();
            var seen = new HashSet<IntPtr>();
            var roots = new List<Transform>();
            Transform o = SlotObject(p);
            if (o != null) roots.Add(o);
            foreach (Fastener f in fasteners)
                if (f.part == p) foreach (Transform m in f.movers) if (m != null) roots.Add(m);   // the belt tensioner bolts
            foreach (Transform r0 in roots)
                foreach (Renderer r in r0.GetComponentsInChildren<Renderer>(true))
                {
                    if (!seen.Add(r.Pointer)) continue;
                    Material m = r.sharedMaterial;
                    if (m == null) continue;
                    l.Add(new Tinted { r = r, baseColor = m.color });
                }
            hlLists[p] = l;
            return l;
        }

        /// <summary>Tints a part toward 'c' ('amount' 0 = its normal colour, with its wear).</summary>
        public void Highlight(int p, Color c, float amount)
        {
            if (!EnsureBuilt()) return;
            try
            {
                if (propBlock == null) propBlock = new MaterialPropertyBlock();
                bool worn = p >= 0 && p < Parts.Count && shownCond[p] > -1f;
                foreach (Tinted t in HighlightList(p))
                {
                    if (t.r == null) continue;
                    Color b = worn ? Aged(t.baseColor, shownCond[p]) : t.baseColor;
                    Color k = Color.Lerp(b, c, amount);
                    k.a = b.a;
                    t.r.GetPropertyBlock(propBlock);
                    propBlock.SetColor("_Color", k);
                    t.r.SetPropertyBlock(propBlock);
                }
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ bolts

        /// <summary>
        /// A real bolt for the fasteners: hex head with chamfer, a thin washer face and a threaded shank that goes into the hole
        /// (long enough that, loosened, it is still in the hole). The head carries the name (the fastener finds it by name);
        /// washer and shank hang from it, so they move with it. 'seat' is where the washer touches the surface,
        /// 'd' the head size across corners, 'shank' the length of thread under the surface.
        /// </summary>
        static GameObject Bolt(Transform parent, string name, Vector3 seat, float d, char axis, Color c, float shank)
        {
            return BoltQ(parent, name, seat, d, RotAxis(axis), c, shank);
        }

        /// <summary>Bolt pointing wherever 'rot' turns "up" (Bolt only knows +x, +y and +z).</summary>
        static GameObject BoltQ(Transform parent, string name, Vector3 seat, float d, Quaternion rot, Color c, float shank)
        {
            Vector3 dir = rot * Vector3.up;
            float wt = d * 0.12f, hh = d * 0.46f;
            GameObject head = ObjMesh(parent, name, Geo.Prism(6, d * 0.5f, hh, d * 0.07f), seat + dir * (wt + hh * 0.5f), rot, c);
            Color dim = new Color(c.r * 0.82f, c.g * 0.82f, c.b * 0.82f);
            var w = new GameObject("Arandela");
            w.transform.SetParent(head.transform, false);
            w.transform.localPosition = new Vector3(0f, -(hh * 0.5f + wt * 0.5f), 0f);
            w.AddComponent<MeshFilter>().sharedMesh = Geo.Prism(Sides(20), d * 0.58f, wt, 0.0003f);
            w.AddComponent<MeshRenderer>().sharedMaterial = Mat(dim);
            var s = new GameObject("Rosca");
            s.transform.SetParent(head.transform, false);
            s.transform.localPosition = new Vector3(0f, -(hh * 0.5f + wt), 0f);
            s.AddComponent<MeshFilter>().sharedMesh = Thread(d * 0.30f, shank);
            s.AddComponent<MeshRenderer>().sharedMaterial = Mat(dim);
            return head;
        }

        /// <summary>Threaded shank from the surface (y 0) down to -len, with a chamfered tip.</summary>
        static Mesh Thread(float r, float len)
        {
            int sides = Sides(light ? 8 : 10);
            string key = (light ? "rosca8_" : "rosca") + Mathf.RoundToInt(r * 100000f) + "_" + Mathf.RoundToInt(len * 100000f) + "_" + sides;
            Mesh m;
            if (Geo.Cached(key, out m)) return m;
            float pitch = Mathf.Max(0.0012f, r * (light ? 0.8f : 0.45f));
            var p = new List<Vector2> { new Vector2(0f, -len), new Vector2(r * 0.70f, -len), new Vector2(r * 0.86f, -len + r * 0.25f) };
            for (float y = -len + pitch; y < -0.0005f; y += pitch)
            {
                p.Add(new Vector2(r * 0.84f, y - pitch * 0.5f));
                p.Add(new Vector2(r, y));
            }
            p.Add(new Vector2(r * 0.92f, 0f));
            p.Add(new Vector2(0f, 0f));
            m = Geo.Revolution(p.ToArray(), sides, false, false, key);
            return m;
        }

        /// <summary>A flat bar (bracket / tensioner arm) between two points of the XY plane, at depth z.</summary>
        static GameObject Bar(Transform parent, string name, Vector2 a, Vector2 b, float z, float width, float thick, Color c)
        {
            Vector2 d = b - a;
            GameObject o = RCube(parent, name, new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, z), new Vector3(d.magnitude + width, width, thick), c);
            o.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            return o;
        }

        // ------------------------------------------------------------------ belts

        struct Pulley
        {
            public Vector2 c; public float r; public int side;
            public Pulley(Vector2 c, float r, int side) { this.c = c; this.r = r; this.side = side; }
        }

        /// <summary>
        /// Centre line of a belt around pulleys taken in counter-clockwise order. side +1: the pulley is inside the loop (the belt
        /// wraps its outside); side -1: an idler pressing on the back of the belt from outside. Straight runs are the exact
        /// tangents between consecutive pulleys, arcs follow each pulley.
        /// </summary>
        static List<Vector2> BeltPath(Pulley[] p, float thick)
        {
            int n = p.Length;
            var inPt = new Vector2[n];
            var outPt = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Pulley a = p[i], b = p[(i + 1) % n];
                float ra = a.r + thick * 0.5f, rb = b.r + thick * 0.5f;
                Vector2 D = b.c - a.c;
                float dist = D.magnitude;
                float k = a.side * ra - b.side * rb;
                float th = Mathf.Atan2(D.y, D.x) + Mathf.Asin(Mathf.Clamp(k / Mathf.Max(dist, 1e-5f), -1f, 1f));
                Vector2 L = new Vector2(-Mathf.Sin(th), Mathf.Cos(th));
                outPt[i] = a.c - a.side * ra * L;
                inPt[(i + 1) % n] = b.c - b.side * rb * L;
            }
            var path = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                Pulley q = p[i];
                float a0 = Mathf.Atan2(inPt[i].y - q.c.y, inPt[i].x - q.c.x);
                float a1 = Mathf.Atan2(outPt[i].y - q.c.y, outPt[i].x - q.c.x);
                if (q.side > 0) { while (a1 < a0) a1 += Mathf.PI * 2f; }
                else { while (a1 > a0) a1 -= Mathf.PI * 2f; }
                float r = (inPt[i] - q.c).magnitude;
                int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / (6f * Mathf.Deg2Rad)));
                for (int s = 0; s <= steps; s++)
                {
                    float a = Mathf.Lerp(a0, a1, s / (float)steps);
                    path.Add(q.c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }
            return path;
        }

        /// <summary>
        /// A closed flat band along the path (in the XY plane at depth z): 'width' along Z, 'thick' across. With 'tooth' &gt; 0 the
        /// inside gets square teeth every 'toothPitch' metres (timing belt). Flat-shaded, four faces.
        /// </summary>
        static Mesh BeltMesh(List<Vector2> path, float z, float width, float thick, float tooth, float toothPitch, string tag)
        {
            // even spacing so the teeth come out regular
            float step = tooth > 0f ? toothPitch * 0.25f : 0.004f;
            var pts = new List<Vector2>();
            int n0 = path.Count;
            float carry = 0f;
            for (int i = 0; i < n0; i++)
            {
                Vector2 a = path[i], b = path[(i + 1) % n0];
                float len = (b - a).magnitude;
                if (len < 1e-7f) continue;
                float u = carry;
                while (u < len) { pts.Add(Vector2.Lerp(a, b, u / len)); u += step; }
                carry = u - len;
            }
            int n = pts.Count;
            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var tr = new List<int>();
            var outerP = new Vector2[n];
            var innerP = new Vector2[n];
            var R = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 tg = (pts[(i + 1) % n] - pts[(i - 1 + n) % n]).normalized;
                R[i] = new Vector2(tg.y, -tg.x);                       // right of the travel: outside of the loop
                float inner = thick * 0.5f + (tooth > 0f && ((i / 2) % 2 == 0) ? tooth : 0f);
                outerP[i] = pts[i] + R[i] * (thick * 0.5f);
                innerP[i] = pts[i] - R[i] * inner;
            }
            float zf = z + width * 0.5f, zb = z - width * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 Ro = (R[i] + R[j]).normalized;
                // outside face
                Quad(v, nr, tr, new Vector3(outerP[i].x, outerP[i].y, zb), new Vector3(outerP[j].x, outerP[j].y, zb), new Vector3(outerP[j].x, outerP[j].y, zf), new Vector3(outerP[i].x, outerP[i].y, zf), new Vector3(Ro.x, Ro.y, 0f));
                // inside face
                Quad(v, nr, tr, new Vector3(innerP[i].x, innerP[i].y, zf), new Vector3(innerP[j].x, innerP[j].y, zf), new Vector3(innerP[j].x, innerP[j].y, zb), new Vector3(innerP[i].x, innerP[i].y, zb), new Vector3(-Ro.x, -Ro.y, 0f));
                // front and back edges
                Quad(v, nr, tr, new Vector3(innerP[i].x, innerP[i].y, zf), new Vector3(outerP[i].x, outerP[i].y, zf), new Vector3(outerP[j].x, outerP[j].y, zf), new Vector3(innerP[j].x, innerP[j].y, zf), Vector3.forward);
                Quad(v, nr, tr, new Vector3(innerP[j].x, innerP[j].y, zb), new Vector3(outerP[j].x, outerP[j].y, zb), new Vector3(outerP[i].x, outerP[i].y, zb), new Vector3(innerP[i].x, innerP[i].y, zb), Vector3.back);
                // tooth flanks (where the inside steps in or out)
                if (tooth > 0f && Mathf.Abs((innerP[j] - pts[j]).magnitude - (innerP[i] - pts[i]).magnitude) > 1e-5f)
                {
                    Vector2 tg = (pts[j] - pts[i]).normalized;
                    Vector2 a = pts[j] - R[j] * (thick * 0.5f), b = pts[j] - R[j] * (thick * 0.5f + tooth);
                    Quad(v, nr, tr, new Vector3(a.x, a.y, zb), new Vector3(b.x, b.y, zb), new Vector3(b.x, b.y, zf), new Vector3(a.x, a.y, zf), new Vector3(tg.x, tg.y, 0f));
                    Quad(v, nr, tr, new Vector3(a.x, a.y, zf), new Vector3(b.x, b.y, zf), new Vector3(b.x, b.y, zb), new Vector3(a.x, a.y, zb), new Vector3(-tg.x, -tg.y, 0f));
                }
            }
            return Geo.FromLists(v, nr, tr, "WV_Belt_" + tag);
        }

        // a flat quad; the winding is fixed afterwards so it faces 'normal'
        static void Quad(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }

        // ------------------------------------------------------------------ extruded outlines (sprockets, cam lobes)

        /// <summary>An outline in the XY plane (star-shaped around the origin) extruded along Z, centred, flat-shaded sides.</summary>
        static Mesh Extrude(Vector2[] o, float depth, string key)
        {
            Mesh m;
            if (Geo.Cached(key, out m)) return m;
            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var tr = new List<int>();
            int n = o.Length;
            float h = depth * 0.5f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % n];
                Vector2 e = b - a;
                Vector3 nn = new Vector3(e.y, -e.x, 0f).normalized;
                if (Vector2.Dot(new Vector2(nn.x, nn.y), (a + b) * 0.5f) < 0f) nn = -nn;
                Quad(v, nr, tr, new Vector3(a.x, a.y, -h), new Vector3(b.x, b.y, -h), new Vector3(b.x, b.y, h), new Vector3(a.x, a.y, h), nn);
            }
            for (int f = 0; f < 2; f++)
            {
                float z = f == 0 ? h : -h;
                Vector3 nn = f == 0 ? Vector3.forward : Vector3.back;
                int c = v.Count;
                v.Add(new Vector3(0f, 0f, z)); nr.Add(nn);
                for (int i = 0; i < n; i++) { v.Add(new Vector3(o[i].x, o[i].y, z)); nr.Add(nn); }
                for (int i = 0; i < n; i++)
                {
                    int a = c + 1 + i, b = c + 1 + (i + 1) % n;
                    if (Vector3.Dot(Vector3.Cross(v[a] - v[c], v[b] - v[c]), nn) >= 0f) { tr.Add(c); tr.Add(a); tr.Add(b); }
                    else { tr.Add(c); tr.Add(b); tr.Add(a); }
                }
            }
            m = Geo.FromLists(v, nr, tr, key);
            Geo.Keep(key, m);
            return m;
        }

        /// <summary>Toothed pulley: 'teeth' rounded-square teeth on radius r.</summary>
        static Mesh Sprocket(float r, int teeth, float depth)
        {
            int per = 6;
            var o = new Vector2[teeth * per];
            for (int i = 0; i < teeth; i++)
                for (int k = 0; k < per; k++)
                {
                    float a = (i + k / (float)per) * Mathf.PI * 2f / teeth;
                    bool top = k >= 1 && k <= 3;
                    o[i * per + k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (top ? r : r - 0.0028f);
                }
            return Extrude(o, depth, "pinon" + Mathf.RoundToInt(r * 10000f) + "_" + teeth + "_" + Mathf.RoundToInt(depth * 10000f));
        }

        /// <summary>Cam lobe: base circle with a smooth nose pointing to +X.</summary>
        static Mesh Lobe(float baseR, float lift, float depth)
        {
            var o = new Vector2[64];
            for (int i = 0; i < o.Length; i++)
            {
                float a = i * Mathf.PI * 2f / o.Length;
                float c = Mathf.Cos(a);
                float r = baseR + lift * (c > 0f ? Mathf.Pow(c, 2.4f) : 0f);
                o[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return Extrude(o, depth, "leva" + Mathf.RoundToInt(baseR * 10000f) + "_" + Mathf.RoundToInt(lift * 10000f));
        }
    }
}
