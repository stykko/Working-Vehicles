using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The fuel-injected V8 of around 1990, for the mod's own vehicles of those years (the user: Stallion, Stormbird, Suburbia and Menzer 420top "should
    /// have a more modern V8"). Underneath it is the small brother of HoodV8.cs: the same block, chain, rockers and places of the bolts (so its shapes,
    /// its bay and its helpers are shared: 'v8' is true for both, 'efi' only for this one). What one sees is of its time: bare aluminium heads, covers and
    /// intake, a plenum with eight curved runners over the injectors and their rails, a throttle body fed by a rubber duct from a square filter box in
    /// the corner, a coil pack on each valve cover instead of a distributor, tubular exhaust manifolds and one flat belt for everything.
    ///
    /// Every part has the same fasteners, in the same order, as in the old V8: a vehicle that had that one keeps what was loose on it.
    /// </summary>
    internal partial class Hood
    {
        static bool efi { get { return making == Parts.Modern; } }

        static readonly Color eIron = new Color(0.105f, 0.108f, 0.115f), eCast = new Color(0.335f, 0.342f, 0.350f), eBare = new Color(0.410f, 0.418f, 0.428f);
        static readonly Color ePlast = new Color(0.050f, 0.050f, 0.054f), ePlast2 = new Color(0.085f, 0.085f, 0.090f), eTube = new Color(0.300f, 0.270f, 0.235f), eWhite = new Color(0.660f, 0.655f, 0.600f);

        static readonly Vector2 EfiIdler = new Vector2(0.245f, 0.522f);      // the pulley that keeps the belt tight, on its back
        const float EfiBeltZ = 0.4315f, EfiPulleyBack = 0.4185f, EfiCrankR = 0.0810f, EfiPumpR = 0.0600f, EfiAcR = 0.0580f, EfiSteerR = 0.0520f, EfiIdlerR = 0.0350f;

        /// <summary>A pulley for the flat ribbed belt: two rims, fine grooves between them.</summary>
        static GameObject RibPulley(Transform parent, string name, Vector2 c, float r, Color col)
        {
            var p = new List<Vector2> { new Vector2(0f, 0f), new Vector2(r + 0.0030f, 0f), new Vector2(r + 0.0030f, 0.0020f) };
            for (int i = 0; i < 4; i++) { p.Add(new Vector2(r - 0.0024f, 0.0045f + i * 0.0055f)); p.Add(new Vector2(r, 0.0072f + i * 0.0055f)); }
            p.Add(new Vector2(r + 0.0030f, 0.0260f)); p.Add(new Vector2(r - 0.0100f, 0.0260f)); p.Add(new Vector2(r - 0.0130f, 0.0200f)); p.Add(new Vector2(0f, 0.0200f));
            return ObjMeshRaw(parent, name, Geo.Revolution(p.ToArray(), Sides(34), false, false, null), new Vector3(c.x, c.y, EfiPulleyBack), RotAxis('z'), col);
        }

        // ------------------------------------------------------------------ what stays

        /// <summary>In place of the distributor, the mechanical fuel pump and the three-belt pulleys of the old one.</summary>
        static void EfiLocked(Transform g)
        {
            RibPulley(g, "PoleaAgua", VPump, EfiPumpR, gloss);
            RibPulley(g, "PoleaDireccion", VSteer, EfiSteerR, gloss);
            // the arm that holds the alternator from above, the one of the belt's tensioner with its pulley and its bolt
            Rod(g, "SeparadorTensor", new Vector3(-0.150f, 0.462f, 0.300f), new Vector3(-0.150f, 0.462f, 0.372f), 0.022f, eCast);
            Bar(g, "SoporteAlternadorV", new Vector2(-0.150f, 0.462f), new Vector2(-0.420f, 0.492f), 0.3665f, 0.028f, 0.010f, eCast);
            Bar(g, "BrazoTensorAcc", new Vector2(0.336f, 0.450f), EfiIdler, 0.4040f, 0.034f, 0.014f, eCast);
            Rev(g, "PoleaTensorAcc", Profile(0f, 0f, EfiIdlerR + 0.0025f, 0f, EfiIdlerR + 0.0025f, 0.0020f, EfiIdlerR, 0.0025f, EfiIdlerR, 0.0235f, EfiIdlerR + 0.0025f, 0.0240f, EfiIdlerR + 0.0025f, 0.0260f, 0.0220f, 0.0260f, 0.0200f, 0.0200f, 0f, 0.0200f), 30, new Vector3(EfiIdler.x, EfiIdler.y, EfiPulleyBack), 'z', ePlast2);
            Bolt(g, "TornilloTensorAcc", new Vector3(EfiIdler.x, EfiIdler.y, 0.4430f), 0.0200f, 'z', silver, 0.026f);

            // on the fenders, where they are high enough: the overflow tank of the radiator on the left, the box of the fuses on the right
            if (vp.f1.y < 0.550f) return;
            Transform c = vBay;
            Vector3 tank = new Vector3(0.052f - vp.f1.x, vp.f1.y - 0.082f, -0.110f), box = new Vector3(vp.f1.x - 0.050f, vp.f1.y - 0.048f, -0.200f);
            RCube(c, "TanqueExpansion", tank, new Vector3(0.082f, 0.140f, 0.220f), eWhite);
            Cyl(c, "TapaExpansion", tank + new Vector3(0f, 0.078f, 0.060f), 0.042f, 0.020f, 'y', ePlast);
            RCube(c, "CajaFusibles", box, new Vector3(0.084f, 0.070f, 0.180f), ePlast);
            RCube(c, "TapaFusibles", box + new Vector3(0f, 0.040f, 0f), new Vector3(0.090f, 0.018f, 0.188f), ePlast2);
        }

        /// <summary>The square box of the air filter, in the corner where the old one has its washer tank: it stands on the car.</summary>
        static void EfiAirBox(Transform c)
        {
            float x = vp.tankX, z = vp.frontZ;
            RCube(c, "CajaAire", new Vector3(x, 0.395f, z), new Vector3(0.218f, 0.250f, 0.196f), ePlast);
            RCube(c, "TapaCajaAire", new Vector3(x, 0.540f, z), new Vector3(0.226f, 0.040f, 0.204f), ePlast2);
            for (int i = -1; i <= 1; i++) RCube(c, "NervioCajaAire", new Vector3(x + i * 0.056f, 0.5615f, z), new Vector3(0.012f, 0.006f, 0.150f), ePlast2);
            foreach (float s in new[] { -1f, 1f }) RCube(c, "TrabaCajaAire", new Vector3(x + s * 0.060f, 0.522f, z - 0.103f), new Vector3(0.022f, 0.044f, 0.008f), silver);
            RCube(c, "TomaCajaAire", new Vector3(x, 0.330f, z + 0.108f), new Vector3(0.130f, 0.070f, 0.050f), ePlast);
            RCube(c, "SoporteCajaAire", new Vector3(x, 0.150f, z), new Vector3(0.070f, 0.260f, 0.070f), gloss);
        }

        // ------------------------------------------------------------------ what goes with the heads

        static void EfiTied(Transform g, float rt, float rz)
        {
            // from the filter box: the air meter, then the ringed duct over the alternator and across the front of the engine to the throttle body
            Vector3 a = By(vp.tankX + 0.015f, 0.522f, vp.frontZ - 0.094f), b = a + new Vector3(0f, 0.014f, -0.066f), m = Vector3.Lerp(a, b, 0.55f);
            Rod(g, "MedidorAire", a, b, 0.078f, eCast);
            RCube(g, "MedidorAire", m + new Vector3(0f, 0.044f, 0f), new Vector3(0.034f, 0.024f, 0.040f), ePlast);
            Vector3 p1 = new Vector3(Mathf.Lerp(b.x, -0.470f, 0.45f), Mathf.Max(b.y + 0.040f, 0.578f), Mathf.Min(b.z - 0.060f, 0.440f));
            RingHose(g, "DuctoAire", "AbrazaderaDucto", new[] { b + new Vector3(0f, -0.003f, 0.014f), new Vector3(Mathf.Lerp(b.x, p1.x, 0.10f), Mathf.Lerp(b.y, p1.y, 0.50f), Mathf.Lerp(b.z, p1.z, 0.45f)), p1, new Vector3(-0.420f, 0.618f, 0.352f), new Vector3(-0.290f, 0.628f, 0.324f), new Vector3(-0.150f, 0.630f, 0.322f), new Vector3(-0.050f, 0.624f, 0.310f), new Vector3(-0.004f, 0.616f, 0.274f), new Vector3(0f, 0.615f, 0.236f) }, 0.0350f, 0.0190f);

            // upper radiator hose: from the thermostat under the duct to the left tank
            RingHose(g, "MangueraSuperior", "AbrazaderaManguera", new[] { new Vector3(-0.078f, 0.549f, 0.262f), new Vector3(-0.080f, 0.549f, 0.300f), new Vector3(-0.092f, 0.556f, 0.345f), new Vector3(-0.140f, 0.600f, 0.392f), new Vector3(-0.232f, 0.640f, 0.446f), new Vector3(-Mathf.Min(0.320f, rt - 0.030f), 0.636f, rz - 0.120f), new Vector3(0.006f - rt, 0.592f, rz - 0.050f), new Vector3(-rt, 0.580f, rz - 0.024f) }, 0.0270f, 0.021f);
            TubeO(g, "MangueraCalefaccion", new[] { new Vector3(0.066f, 0.500f, -0.305f), new Vector3(0.082f, 0.522f, -0.345f), Back(0.180f, 0.590f, -0.440f), By(0.290f, 0.580f, -0.590f) }, 0.013f, rubber);
            // fuel: there and back along the firewall
            foreach (float s in new[] { -1f, 1f })
                TubeO(g, "LineaNafta", new[] { new Vector3(s * 0.084f, 0.572f, -0.268f), new Vector3(s * 0.080f, 0.570f, -0.300f), Back(-0.040f + s * 0.040f, 0.548f, -0.390f), Back(-0.070f + s * 0.012f, 0.500f, -0.500f), By(-0.070f + s * 0.012f, 0.480f, -0.692f) }, 0.0045f, silver);
            // vacuum to the brake booster, throttle cable, breathers of the covers to the plenum
            TubeO(g, "VacioServo", new[] { new Vector3(-0.034f, 0.626f, -0.226f), new Vector3(-0.060f, 0.634f, -0.275f), Back(-0.260f, 0.652f, -0.480f), By(vp.brakeX + 0.060f, 0.660f, -0.560f), By(vp.brakeX + 0.030f, 0.600f, -0.590f) }, 0.009f, rubber);
            TubeO(g, "CableAcelerador", new[] { new Vector3(-0.075f, 0.652f, 0.206f), new Vector3(-0.100f, 0.676f, 0.120f), new Vector3(-0.150f, 0.686f, -0.120f), Back(-0.290f, 0.662f, -0.480f), By(-0.370f, 0.610f, -0.695f) }, 0.004f, ePlast);
        }

        // ------------------------------------------------------------------ heads, exhaust and intake manifolds

        static void EfiHeads(Transform t)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoCulata");
                float z = VMid + s * 0.010f;
                RCube(b, "Culata", new Vector3(0f, 0.3185f, z), new Vector3(0.200f, 0.091f, 0.640f), eCast);
                RCube(b, "NervioCulata", new Vector3(s * 0.101f, 0.3440f, z), new Vector3(0.008f, 0.014f, 0.620f), eCast);
                for (int i = 0; i < 4; i++)
                {
                    Cyl(b, "CamaraCombustion", new Vector3(0f, 0.2734f, Vz(i, s)), 0.104f, 0.0020f, 'y', new Color(0.05f, 0.05f, 0.05f));
                    foreach (float q in new[] { -1f, 1f }) Cyl(b, "Valvula", new Vector3(0f, 0.2726f, Vz(i, s) + q * 0.024f), q < 0f ? 0.042f : 0.036f, 0.0024f, 'y', q < 0f ? silver : rust);
                }
                RCube(b, "PlacaCulata", new Vector3(0f, 0.3185f, z + 0.321f), new Vector3(0.150f, 0.060f, 0.006f), eBare);
                foreach (float q in new[] { -1f, 1f }) Stud(b, "TornilloPlaca", new Vector3(q * 0.060f, 0.3185f, z + 0.3265f), 0.014f, 0.008f, 'z', silver);
                RCube(b, "BridaEscape", new Vector3(s * 0.1060f, 0.3050f, z), new Vector3(0.0120f, 0.0560f, 0.600f), eTube);
                Vector3 end = Vp(s, 0.152f, 0.297f, -0.278f);
                for (int i = 0; i < 4; i++)
                {
                    float zi = Vz(i, s);
                    RCube(b, "AsientoBujia", new Vector3(s * 0.084f, 0.3620f, zi), new Vector3(0.036f, 0.0110f, 0.042f), eCast);
                    foreach (float q in new[] { -1f, 1f }) StudQ(b, "TuercaEscape", new Vector3(s * 0.1165f, 0.3050f, zi + q * 0.034f), 0.014f, 0.012f, Quaternion.Euler(0f, 0f, -90f * s), silver);
                    // four thin pipes, each on a lane of its own, into one
                    float ax = i == 2 ? 0.158f : i == 3 ? 0.186f : 0.172f, up = i <= 1 ? 0.300f : i == 2 ? 0.262f : 0.268f;
                    var p = new List<Vector3> { Vp(s, 0.110f, 0.3050f, zi), Vp(s, 0.142f, 0.3040f, zi - 0.004f) };
                    if (i > 0) { p.Add(Vp(s, ax, Mathf.Lerp(0.304f, up, 0.75f), zi - 0.050f)); p.Add(Vp(s, ax, up, zi - 0.095f)); if (i > 1) p.Add(Vp(s, ax, up, -0.170f)); }
                    p.Add(end + new Vector3(0f, 0f, 0.022f)); p.Add(end + new Vector3(0f, 0f, -0.004f));
                    TubeO(t, "RamalEscape", p.ToArray(), 0.0185f, eTube);
                }
                Rev(t, "ColectorEscape", Profile(0f, 0f, 0.034f, 0f, 0.036f, 0.006f, 0.036f, 0.040f, 0.026f, 0.054f, 0f, 0.054f), 26, end + new Vector3(0f, 0f, -0.032f), 'z', eTube);
                RCube(b, "BridaAdmision", new Vector3(-s * 0.108f, 0.3220f, z), new Vector3(0.018f, 0.074f, 0.600f), eCast);
                for (int j = 0; j <= 4; j++) StudQ(b, "PernoAdmision", new Vector3(-s * 0.1215f, 0.3480f, Mathf.Clamp(Vs(j, s), -0.310f, 0.250f)), 0.017f, 0.013f, Quaternion.Euler(0f, 0f, 90f * s), silver);
            }

            // lower half of the intake, that closes the valley: feet of the runners, injectors, their rails and the harness along them
            RCube(t, "BaseAdmision", new Vector3(0f, 0.490f, VMid), new Vector3(0.262f, 0.050f, 0.566f), eCast);
            RCube(t, "BaseAdmision", new Vector3(0f, 0.548f, VMid), new Vector3(0.072f, 0.074f, 0.320f), eCast);
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = Vz(i, s), zi = VMid + (z - VMid) * 0.74f;
                    RCube(t, "PieRamal", new Vector3(s * 0.126f, 0.5180f, z), new Vector3(0.058f, 0.012f, 0.074f), eBare);
                    TubeO(t, "RamalAdmision", new[] { new Vector3(s * 0.045f, 0.622f, zi), new Vector3(s * 0.098f, 0.640f, Mathf.Lerp(zi, z, 0.25f)), new Vector3(s * 0.146f, 0.632f, Mathf.Lerp(zi, z, 0.50f)), new Vector3(s * 0.172f, 0.594f, Mathf.Lerp(zi, z, 0.78f)), new Vector3(s * 0.160f, 0.550f, Mathf.Lerp(zi, z, 0.95f)), new Vector3(s * 0.136f, 0.517f, z) }, 0.0235f, eBare);
                    Rod(t, "Inyector", new Vector3(s * 0.104f, 0.512f, z), new Vector3(s * 0.085f, 0.568f, z), 0.019f, ePlast);
                    RCube(t, "FichaInyector", new Vector3(s * 0.108f, 0.548f, z), new Vector3(0.018f, 0.014f, 0.020f), ePlast2);
                }
                Rod(t, "RielInyectores", new Vector3(s * 0.082f, 0.572f, -0.282f), new Vector3(s * 0.082f, 0.572f, 0.215f), 0.0185f, silver);
                TubeO(t, "MazoInyectores", new[] { new Vector3(s * 0.112f, 0.560f, 0.190f), new Vector3(s * 0.112f, 0.562f, 0.050f), new Vector3(s * 0.112f, 0.560f, -0.120f), new Vector3(s * 0.112f, 0.560f, -0.275f) }, 0.0060f, rubber);
            }
            Rev(t, "ReguladorNafta", Profile(0f, 0f, 0.020f, 0f, 0.021f, 0.010f, 0.026f, 0.012f, 0.026f, 0.016f, 0.020f, 0.028f, 0f, 0.030f), 22, new Vector3(0.082f, 0.572f, 0.212f), 'z', zinc);

            // the plenum with its ribs, the throttle body in front of it: flange, body, bore, position sensor, idle valve, lever of the cable
            RCube(t, "CamaraAdmision", new Vector3(0f, 0.619f, VMid), new Vector3(0.134f, 0.076f, 0.410f), eBare);
            for (int i = -2; i <= 2; i++) RCube(t, "NervioAdmision", new Vector3(i * 0.0235f, 0.6580f, VMid), new Vector3(0.0085f, 0.0060f, 0.340f), eCast);
            RCube(t, "CuerpoAcelerador", new Vector3(0f, 0.615f, 0.183f), new Vector3(0.122f, 0.084f, 0.018f), eCast);
            RCube(t, "CuerpoAcelerador", new Vector3(0f, 0.615f, 0.206f), new Vector3(0.094f, 0.074f, 0.036f), eBare);
            Rev(t, "CuerpoAcelerador", Profile(0f, 0f, 0.0330f, 0f, 0.0330f, 0.022f, 0f, 0.022f), 28, new Vector3(0f, 0.615f, 0.222f), 'z', eCast);
            foreach (Vector2 q in new[] { new Vector2(-0.052f, 0.584f), new Vector2(0.052f, 0.584f), new Vector2(-0.052f, 0.646f), new Vector2(0.052f, 0.646f) }) Stud(t, "TornilloAcelerador", new Vector3(q.x, q.y, 0.1955f), 0.013f, 0.008f, 'z', silver);
            RCube(t, "SensorAcelerador", new Vector3(0.057f, 0.613f, 0.210f), new Vector3(0.024f, 0.036f, 0.030f), ePlast);
            Cyl(t, "ValvulaRalenti", new Vector3(0.018f, 0.664f, 0.206f), 0.030f, 0.030f, 'y', ePlast);
            Cyl(t, "EjeAcelerador", new Vector3(-0.058f, 0.618f, 0.206f), 0.010f, 0.034f, 'x', silver);
            RCube(t, "PalancaAcelerador", new Vector3(-0.074f, 0.634f, 0.206f), new Vector3(0.004f, 0.048f, 0.018f), silver);

            // thermostat at the front of the base, its neck looking forward under the duct; temperature sender
            Rev(t, "CajaTermostato", Profile(0f, 0f, 0.038f, 0f, 0.038f, 0.010f, 0.029f, 0.012f, 0.027f, 0.022f, 0f, 0.026f), 26, new Vector3(-0.078f, 0.5130f, 0.222f), 'y', eCast);
            TubeO(t, "CuelloTermostato", new[] { new Vector3(-0.078f, 0.522f, 0.222f), new Vector3(-0.078f, 0.542f, 0.228f), new Vector3(-0.078f, 0.549f, 0.248f), new Vector3(-0.078f, 0.549f, 0.282f) }, 0.0230f, eCast);
            foreach (float s in new[] { -1f, 1f }) Stud(t, "PernoTermostato", new Vector3(-0.078f + s * 0.031f, 0.527f, 0.222f), 0.013f, 0.010f, 'y', silver);
            Cyl(t, "SondaTemperatura", new Vector3(0.040f, 0.523f, 0.232f), 0.022f, 0.024f, 'y', copper);
        }

        // ------------------------------------------------------------------ valve covers, coils and wires

        static void EfiCovers(Transform t, bool prop)
        {
            var o = new[] { new Vector2(-0.068f, -0.036f), new Vector2(0.068f, -0.036f), new Vector2(0.066f, 0.022f), new Vector2(0.058f, 0.031f), new Vector2(-0.058f, 0.031f), new Vector2(-0.066f, 0.022f) };
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoTapa");
                if (prop) { b.localRotation = Quaternion.identity; b.localPosition = new Vector3(s * 0.110f, 0f, 0f); }
                float z = VMid + s * 0.010f, x = -s * 0.012f;
                RCube(b, "JuntaTapa", new Vector3(x, 0.3660f, z), new Vector3(0.166f, 0.0036f, 0.616f), rubber);
                RCube(b, "BridaTapa", new Vector3(x, 0.3706f, z), new Vector3(0.172f, 0.0070f, 0.622f), eCast);
                ObjMesh(b, "CuerpoTapa", Extrude(o, 0.600f, "efiTapaValvulas"), new Vector3(x, 0.4095f, z), Quaternion.identity, eCast);
                for (int i = -2; i <= 2; i++) RCube(b, "NervioTapa", new Vector3(x + i * 0.0215f, 0.4415f, z), new Vector3(0.0070f, 0.0060f, 0.560f), eBare);
                foreach (float zb in new[] { Vz(0, s), Vz(3, s) }) Bolt(b, "PernoTapa", new Vector3(-s * 0.0888f, 0.3741f, zb), 0.0145f, 'y', silver, 0.030f);
                foreach (float zb in new[] { Vs(1, s), Vs(3, s) }) Bolt(b, "PernoTapa", new Vector3(s * 0.0648f, 0.3741f, zb), 0.0145f, 'y', silver, 0.030f);
                if (s > 0f)
                {
                    Rev(b, "BocaAceite", Profile(0f, 0f, 0.027f, 0f, 0.025f, 0.004f, 0.025f, 0.012f, 0f, 0.012f), 26, new Vector3(x, 0.4420f, -0.030f), 'y', eCast);
                    Rev(b, "TaponAceite", Profile(0f, 0f, 0.031f, 0f, 0.033f, 0.003f, 0.033f, 0.013f, 0.029f, 0.017f, 0f, 0.018f), 28, new Vector3(x, 0.4520f, -0.030f), 'y', ePlast);
                    RCube(b, "OrejaTapon", new Vector3(x, 0.4720f, -0.030f), new Vector3(0.048f, 0.010f, 0.010f), ePlast);
                }
                Rev(b, "BocaRespiradero", Profile(0f, 0f, 0.016f, 0f, 0.016f, 0.008f, 0.010f, 0.011f, 0.010f, 0.024f, 0f, 0.024f), 20, new Vector3(x, 0.4420f, -0.255f), 'y', ePlast);
                if (!prop) TubeO(t, s > 0f ? "MangueraRespiradero" : "MangueraVentilacion", new[] { Vp(s, -0.012f, 0.4640f, -0.255f), Vp(s, -0.014f, 0.4900f, -0.262f), new Vector3(s * 0.205f, 0.628f, -0.284f), new Vector3(s * 0.110f, 0.632f, -0.276f), new Vector3(s * 0.042f, 0.626f, -0.228f) }, 0.0085f, rubber);
            }
        }

        /// <summary>A pack of coils lying on the front of each valve cover, four towers with the wires of its bank, and the plug of the harness (the "clip").</summary>
        static void EfiWires(Transform t, bool prop)
        {
            const float zp = 0.150f;
            Color cable = new Color(0.035f, 0.035f, 0.040f);
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoBobinas");
                if (prop) { b.localRotation = Quaternion.identity; b.localPosition = new Vector3(s * 0.090f, 0f, 0f); }
                float x = -s * 0.014f;
                RCube(b, "BaseBobinas", new Vector3(x, 0.4475f, zp), new Vector3(0.078f, 0.0060f, 0.156f), steelDark);
                RCube(b, "PaqueteBobinas", new Vector3(x, 0.4660f, zp), new Vector3(0.064f, 0.0330f, 0.138f), ePlast);
                RCube(b, "NucleoBobinas", new Vector3(x, 0.4640f, zp), new Vector3(0.071f, 0.0130f, 0.126f), new Color(0.24f, 0.24f, 0.25f));
                foreach (float q in new[] { -1f, 1f }) Stud(b, "TornilloBobinas", new Vector3(x + s * 0.026f, 0.4530f, zp + q * 0.072f), 0.012f, 0.008f, 'y', silver);
                RCube(b, "BrocheTapa", new Vector3(x - s * 0.0180f, 0.4910f, zp + 0.040f), new Vector3(0.0230f, 0.0190f, 0.0360f), ePlast2);
                RCube(b, "ArgollaBroche", new Vector3(x - s * 0.0180f, 0.5020f, zp + 0.040f), new Vector3(0.0120f, 0.0050f, 0.0160f), new Color(0.36f, 0.09f, 0.07f));
                for (int n = 0; n < 4; n++)
                {
                    int i = 3 - n;                                     // the front tower feeds the front cylinder
                    float zt = zp + 0.048f - n * 0.032f;
                    Rev(b, "TorreBobinas", Profile(0f, 0f, 0.0100f, 0f, 0.0092f, 0.0160f, 0f, 0.0160f), 14, new Vector3(x + s * 0.0140f, 0.4815f, zt), 'y', ePlast);
                    Rev(b, "BotaTorre", Profile(0f, 0f, 0.0118f, 0f, 0.0110f, 0.0160f, 0.0072f, 0.0240f, 0f, 0.0240f), 14, new Vector3(x + s * 0.0140f, 0.4900f, zt), 'y', cable);
                    Vector3 axis = V8PlugAxis(s), end = V8PlugSeat(s, i) + axis * 0.088f;
                    Quaternion q = Quaternion.FromToRotation(Vector3.up, axis);
                    if (prop)
                    {
                        // as an object: the wires lie beside their coils
                        axis = Vector3.up; q = Quaternion.identity;
                        Vector3 tw = b.localPosition + new Vector3(x + s * 0.0140f, 0.5120f, zt);
                        end = b.localPosition + new Vector3(s * (0.095f + n * 0.018f), 0.4900f, zt - 0.020f - n * 0.055f);
                        TubeO(t, "CableBujia", new[] { tw, tw + new Vector3(s * 0.012f, 0.026f, -0.004f), Vector3.Lerp(tw, end, 0.6f) + new Vector3(0f, 0.034f, 0f), end + new Vector3(0f, 0.012f, 0f), end }, 0.0058f, cable);
                    }
                    else
                    {
                        // over the edge of the cover and back along it, above the boots of the ones before, down into its own
                        float h = n * 0.0110f, zc = zt - 0.010f - n * 0.004f;
                        var p = new List<Vector3> { Vp(s, 0f, 0.5120f, zt), Vp(s, 0.014f, 0.5330f, zt - 0.003f), Vp(s, 0.062f, 0.5270f, zc) };
                        if (n > 0) { p.Add(Vp(s, 0.102f, 0.4960f + h, Mathf.Lerp(zc, end.z, 0.30f))); p.Add(Vp(s, 0.116f, 0.4900f + h * 0.8f, end.z + 0.046f)); }
                        p.Add(end + axis * 0.026f + new Vector3(0f, 0f, n > 0 ? 0.012f : 0.002f));
                        p.Add(end - axis * 0.004f);
                        TubeO(t, "CableBujia", p.ToArray(), 0.0058f, cable);
                    }
                    Vector3 foot = end - axis * 0.054f;
                    RevQ(t, "BotaBujia", Profile(0f, 0f, 0.0160f, 0f, 0.0168f, 0.016f, 0.0130f, 0.040f, 0.0085f, 0.054f, 0f, 0.055f), 16, foot, q, cable);
                    RevQ(t, "TerminalBota", Profile(0f, 0f, 0.0130f, 0f, 0.0130f, 0.004f, 0f, 0.004f), 14, foot - axis * 0.0015f, q, silver);
                }
                if (prop) continue;
                RCube(b, "PeineCables", new Vector3(s * 0.1130f, 0.5100f, -0.040f), new Vector3(0.0240f, 0.0420f, 0.0100f), ePlast2);
                TubeO(t, "CableBobina", new[] { Vp(s, -0.032f, 0.4930f, zp + 0.024f), Vp(s, -0.052f, 0.4930f, zp - 0.010f), Vp(s, -0.084f, 0.4560f, 0.060f), Vp(s, -0.088f, 0.4440f, -0.080f), Vp(s, -0.088f, 0.4440f, -0.290f), Back(s * 0.200f, 0.520f, -0.400f), By(s * 0.170f, 0.480f, -0.690f) }, 0.0060f, cable);
            }
        }

        // ------------------------------------------------------------------ front of the engine

        /// <summary>Damper, ribbed pulley and the big bolt: they come off with the timing cover, as on the old one.</summary>
        static void EfiCrankPulley(Transform t)
        {
            Rev(t, "CrankDamper", Profile(0f, 0f, 0.079f, 0f, 0.081f, 0.003f, 0.081f, 0.022f, 0.077f, 0.024f, 0.077f, 0.027f, 0.081f, 0.029f, 0.081f, 0.048f, 0.077f, 0.051f, 0f, 0.051f), 40, new Vector3(VCrank.x, VCrank.y, 0.352f), 'z', steelDark);
            Cyl(t, "CrankDamper", new Vector3(VCrank.x, VCrank.y, 0.4110f), 0.0900f, 0.0180f, 'z', steelDark);
            RibPulley(t, "CrankPulley", VCrank, EfiCrankR, gloss);
            for (int i = 0; i < 4; i++) { float a = (i * 90f + 45f) * Mathf.Deg2Rad; Cyl(t, "CrankPulley", new Vector3(VCrank.x + Mathf.Cos(a) * 0.045f, VCrank.y + Mathf.Sin(a) * 0.045f, 0.4390f), 0.0240f, 0.0016f, 'z', new Color(0.02f, 0.02f, 0.02f)); }
            Bolt(t, "TornilloPolea", new Vector3(VCrank.x, VCrank.y, 0.4470f), 0.038f, 'z', silver, 0.060f);
        }

        /// <summary>One flat belt for everything: crankshaft, A/C, over the tensioner's back, water pump, alternator, power steering.</summary>
        static void EfiBelt(Transform t)
        {
            const float th = 0.0050f;
            ObjMesh(t, "CorreaAccesorios", BeltMesh(BeltPath(new[] { new Pulley(VCrank, EfiCrankR, 1), new Pulley(VAc, EfiAcR, 1), new Pulley(EfiIdler, EfiIdlerR, -1), new Pulley(VPump, EfiPumpR, 1), new Pulley(VAlt, 0.0400f, 1), new Pulley(VSteer, EfiSteerR, 1) }, th), EfiBeltZ, 0.0205f, th, 0f, 0f, "efiCorrea"), Vector3.zero, Quaternion.identity, beltC);
        }

        /// <summary>The compact A/C compressor of those years: a ribbed aluminium body, its clutch with the ribbed pulley.</summary>
        static void EfiAcCompressor(Transform t)
        {
            float x = VAc.x, y = VAc.y;
            Cyl(t, "CuerpoCompresor", new Vector3(x, y, 0.3450f), 0.1040f, 0.1280f, 'z', eCast);
            Rev(t, "CabezaCompresor", Profile(0f, 0f, 0.046f, 0f, 0.056f, 0.008f, 0.056f, 0.034f, 0f, 0.034f), 34, new Vector3(x, y, 0.2440f), 'z', eBare);
            Rev(t, "CabezaCompresor", Profile(0f, 0f, 0.056f, 0f, 0.056f, 0.012f, 0.044f, 0.022f, 0.030f, 0.026f, 0f, 0.026f), 34, new Vector3(x, y, 0.3880f), 'z', eBare);
            for (int i = 0; i < 8; i++) { float a = i * 45f * Mathf.Deg2Rad; RCube(t, "NervioCompresor", new Vector3(x + Mathf.Cos(a) * 0.0520f, y + Mathf.Sin(a) * 0.0520f, 0.3320f), new Vector3(0.0100f, 0.0120f, 0.1080f), eCast).transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f); }
            for (int i = 0; i < 5; i++) { float a = (i * 72f + 20f) * Mathf.Deg2Rad; StudQ(t, "PernoCabezaComp", new Vector3(x + Mathf.Cos(a) * 0.040f, y + Mathf.Sin(a) * 0.040f, 0.2410f), 0.011f, 0.008f, Quaternion.Euler(-90f, 0f, 0f), silver); }
            Rev(t, "PuertoCompresor", Profile(0f, 0f, 0.013f, 0f, 0.013f, 0.030f, 0f, 0.030f), 18, new Vector3(x + 0.020f, y + 0.050f, 0.2580f), 'y', silver);
            Rev(t, "PuertoCompresor", Profile(0f, 0f, 0.011f, 0f, 0.011f, 0.032f, 0f, 0.032f), 18, new Vector3(x + 0.048f, y + 0.026f, 0.2580f), 'y', silver);
            RibPulley(t, "PoleaCompresor", VAc, EfiAcR, gloss);
            Rev(t, "PlacaEmbragueAC", Profile(0f, 0f, 0.044f, 0f, 0.044f, 0.005f, 0.020f, 0.008f, 0f, 0.008f), 30, new Vector3(x, y, 0.4400f), 'z', new Color(0.22f, 0.22f, 0.23f));
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2f / 3f; RCube(t, "PlacaEmbragueAC", new Vector3(x + Mathf.Cos(a) * 0.028f, y + Mathf.Sin(a) * 0.028f, 0.4465f), new Vector3(0.032f, 0.012f, 0.004f), steelDark).transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); }
            Stud(t, "TornilloCompresor", new Vector3(x, y, 0.4530f), 0.0170f, 0.0100f, 'z', silver);
            foreach (float ey in new[] { 0.4050f, 0.4950f })
            {
                RCube(t, "OrejaCompresor", new Vector3(0.3620f, ey, 0.3975f), new Vector3(0.0560f, 0.0300f, 0.0110f), eCast);
                Bolt(t, "PernoCompresor", new Vector3(0.3500f, ey, 0.4030f), 0.0160f, 'z', silver, 0.030f);
            }
        }

        static Dictionary<string, KeyValuePair<Vector2, float>> EfiSpinners()
        {
            const float ac = EfiCrankR / EfiAcR;
            return new Dictionary<string, KeyValuePair<Vector2, float>>
            {
                { "CrankPulley", Pair(VCrank, 1f) }, { "CrankDamper", Pair(VCrank, 1f) }, { "TornilloPolea", Pair(VCrank, 1f) }, { "PinonCiguenal", Pair(VCrank, 1f) }, { "CuboCiguenal", Pair(VCrank, 1f) },
                { "PoleaAgua", Pair(VPump, EfiPumpTurns) }, { "PoleaTensorAcc", Pair(EfiIdler, -EfiCrankR / EfiIdlerR) },
                { "PoleaCompresor", Pair(VAc, ac) }, { "PlacaEmbragueAC", Pair(VAc, ac) }, { "TornilloCompresor", Pair(VAc, ac) },
                { "PoleaDireccion", Pair(VSteer, EfiCrankR / EfiSteerR) }, { "PinonLevas", Pair(VCam, 0.5f) }, { "CuboPinonLevas", Pair(VCam, 0.5f) }, { "AlivianePinon", Pair(VCam, 0.5f) }, { "PuntaLevas", Pair(VCam, 0.5f) },
            };
        }
        const float EfiPumpTurns = EfiCrankR / EfiPumpR;
    }
}