using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The engine of the snowmobile (SykooCar.cs): a little two-stroke single cooled by a fan, with everything that shares its bay. It fills the same part
    /// slots as the other engines, so saving, inspecting, wear and bolts work the same, each slot with what this engine has in its place (Parts.cs):
    /// magneto, spark plug, ignition coil, cooling shroud, head, gasket, cylinder with its piston, drive belt and its guard, exhaust, carburetor
    /// with its air box, recoil starter and fan. It has no battery: it starts by pulling the cord, and the magneto lights the lamps.
    ///
    /// Layout (engine group space, metres of the real one; x right, y up, z forward), everything in real width (KX = 1):
    ///   crankshaft across the vehicle (y 0.130, z 0): on its left end the drive clutch, on its right end the magneto, the fan and the recoil starter
    ///   jackshaft with the driven clutch (y 0.185, z -0.262), firewall z -0.39 (it leans), floor of the bay y -0.02
    /// </summary>
    internal partial class Hood
    {
        static bool stroke { get { return making == Parts.Stroke; } }

        static readonly Vector2 SCrank = new Vector2(0f, 0.130f), SJack = new Vector2(-0.262f, 0.185f);        // of the shafts: z, y
        const float SBelt = -0.1335f;                                                                          // x of the drive belt
        static readonly Quaternion ToLeft = Quaternion.Euler(0f, 0f, 90f);                                     // for shapes that point up: to the left

        static readonly Color castS = new Color(0.36f, 0.365f, 0.38f), finS = new Color(0.27f, 0.275f, 0.285f), rustS = new Color(0.30f, 0.185f, 0.125f), rustS2 = new Color(0.39f, 0.26f, 0.18f);
        static readonly Color sheaveS = new Color(0.50f, 0.51f, 0.53f), plastS = new Color(0.085f, 0.085f, 0.092f), bladeS = new Color(0.30f, 0.31f, 0.33f), fuelS = new Color(0.52f, 0.43f, 0.24f);

        /// <summary>A group seen from the left of the engine: its x is forward, its y up, its z to the left.</summary>
        static Transform LeftSide(Transform t, string name)
        {
            var b = new GameObject(name).transform;
            b.SetParent(t, false);
            b.localRotation = Quaternion.Euler(0f, -90f, 0f);
            return b;
        }

        /// <summary>A pipe that gets wider and narrower on its way (the two-stroke's exhaust).</summary>
        static GameObject Horn(Transform parent, string name, Vector3[] pts, float[] radii, Color c)
        {
            int sides = Sides(18), n = pts.Length;
            var p = new List<Vector3>(); var r = new List<float>();
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, n - 1)];
                for (int s = 0; s < 5; s++)
                {
                    float t = s / 5f, t2 = t * t, t3 = t2 * t;
                    p.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                    r.Add(Mathf.Lerp(radii[i], radii[i + 1], t));
                }
            }
            p.Add(pts[n - 1]); r.Add(radii[n - 1]);
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var tr = new List<int>();
            Vector3 side = Vector3.zero;
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 d = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                side = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized : (side - d * Vector3.Dot(side, d)).normalized;      // carried along: the rings do not twist
                Vector3 up = Vector3.Cross(side, d);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(p[i] + o * r[i]); nr.Add(o);
                }
            }
            for (int i = 0; i + 1 < p.Count; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * (sides + 1) + k, b = a + 1, e = a + sides + 1, f = e + 1;
                    if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[e] - v[a]), nr[a]) >= 0f) { tr.Add(a); tr.Add(b); tr.Add(f); tr.Add(a); tr.Add(f); tr.Add(e); }
                    else { tr.Add(a); tr.Add(f); tr.Add(b); tr.Add(a); tr.Add(e); tr.Add(f); }
                }
            return ObjMeshRaw(parent, name, Geo.FromLists(v, nr, tr, "WV_" + name), Vector3.zero, Quaternion.identity, c);
        }

        /// <summary>A ring of weld around a pipe.</summary>
        static void Weld(Transform t, Vector3 p, Vector3 dir, float r) { ObjMesh(t, "CordonEscape", Geo.Torus(r, 0.0022f, Sides(20), 5), p, Quaternion.FromToRotation(Vector3.up, dir), rustS2); }

        // ------------------------------------------------------------------ what stays

        static void StrokeLocked(Transform g)
        {
            // the plate that carries it, on four rubber mounts, on the two tubes of the bay
            RCube(g, "PlacaMotor", new Vector3(-0.010f, 0.016f, -0.020f), new Vector3(0.300f, 0.010f, 0.270f), gloss);
            foreach (float z in new[] { 0.090f, -0.130f })
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    Cyl(g, "TacoMotor", new Vector3(s * 0.132f, 0.002f, z), 0.034f, 0.020f, 'y', rubber);
                    Stud(g, "TuercaTaco", new Vector3(s * 0.132f, 0.0255f, z), 0.016f, 0.010f, 'y', silver);
                }
                Rod(vBay, "TravesanoMotor", new Vector3(-0.285f, -0.0165f, z), new Vector3(0.285f, -0.0165f, z), 0.020f, gloss);
            }

            // crankcase in two halves, one over the other, bolted along the flange; what it stands on; the seal on each side
            Cyl(g, "Carter", new Vector3(0f, SCrank.y, 0f), 0.164f, 0.138f, 'x', castS);
            RCube(g, "PieCarter", new Vector3(0f, 0.044f, 0f), new Vector3(0.132f, 0.048f, 0.150f), castS);
            RCube(g, "BridaCarter", new Vector3(0f, SCrank.y, 0f), new Vector3(0.144f, 0.018f, 0.198f), castS);
            RCube(g, "JuntaCarter", new Vector3(0f, SCrank.y, 0f), new Vector3(0.1448f, 0.0022f, 0.1988f), black);
            RCube(g, "CarterAlto", new Vector3(0f, 0.184f, 0f), new Vector3(0.150f, 0.036f, 0.190f), castS);
            for (int i = 0; i < 4; i++) RCube(g, "NervioCarter", new Vector3(-0.054f + i * 0.036f, 0.095f, 0.074f), new Vector3(0.006f, 0.060f, 0.020f), castS);
            foreach (float sz in new[] { -1f, 1f }) foreach (float x in new[] { -0.052f, 0f, 0.052f }) Stud(g, "PernoCarter", new Vector3(x, 0.143f, sz * 0.0885f), 0.0130f, 0.009f, 'y', silver);
            Cyl(g, "RetenCiguenal", new Vector3(-0.077f, SCrank.y, 0f), 0.086f, 0.016f, 'x', castS);
            Cyl(g, "PuntaCiguenal", new Vector3(-0.092f, SCrank.y, 0f), 0.030f, 0.030f, 'x', steel);
            Cyl(g, "PuntaCiguenal", new Vector3(0.100f, SCrank.y, 0f), 0.022f, 0.062f, 'x', steel);
            Cyl(g, "BoquillaPulso", new Vector3(-0.045f, 0.170f, -0.082f), 0.008f, 0.022f, 'z', copper);

            // what shows under the cylinder: the mouth of the crankcase and the connecting rod
            Cyl(g, "BocaCarter", new Vector3(0f, 0.2024f, 0f), 0.082f, 0.0016f, 'y', black);
            RCube(g, "Biela", new Vector3(0f, 0.228f, 0f), new Vector3(0.012f, 0.070f, 0.020f), steel);
            Cyl(g, "OjoBiela", new Vector3(0f, 0.264f, 0f), 0.030f, 0.014f, 'x', steel);

            // the fan's housing, open to the right, and its duct to the cooling shroud; at its bottom the coils of the magneto
            Rev(g, "CarcasaVentilador", Profile(0.040f, 0f, 0.124f, 0f, 0.128f, 0.004f, 0.128f, 0.078f, 0.121f, 0.078f, 0.121f, 0.007f, 0.040f, 0.007f, 0.040f, 0f), 40, new Vector3(0.0735f, SCrank.y, 0f), 'x', gloss);
            RCube(g, "DuctoVentilador", new Vector3(0.1150f, 0.2700f, 0f), new Vector3(0.0680f, 0.0800f, 0.1160f), gloss);
            Cyl(g, "PlatoEstator", new Vector3(0.0835f, SCrank.y, 0f), 0.128f, 0.0050f, 'x', alum);
            foreach (float s in new[] { -1f, 1f })
            {
                RCube(g, "BobinaEstator", new Vector3(0.0885f, SCrank.y + s * 0.040f, 0f), new Vector3(0.010f, 0.022f, 0.044f), copper);
                RCube(g, "NucleoEstator", new Vector3(0.0885f, SCrank.y + s * 0.040f, 0f), new Vector3(0.008f, 0.014f, 0.066f), steelDark);
            }
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
            {
                float q = a * Mathf.Deg2Rad;
                RCube(g, "OrejaCarcasa", new Vector3(0.1450f, SCrank.y + Mathf.Sin(q) * 0.1260f, Mathf.Cos(q) * 0.1260f), new Vector3(0.0130f, 0.0220f, 0.0220f), gloss).transform.localRotation = Quaternion.Euler(-a, 0f, 0f);
            }

            StrokeClutches(g);

            // jackshaft across the bay: its bearing by the driven clutch, the brake's disc, the case of the chain that goes down to the track
            Cyl(g, "EjeSecundario", new Vector3(0.0100f, SJack.y, SJack.x), 0.0210f, 0.4400f, 'x', steel);
            RCube(g, "SoporteEje", new Vector3(-0.0850f, SJack.y, SJack.x - 0.0400f), new Vector3(0.0120f, 0.0640f, 0.1500f), gloss);
            Rev(g, "CojineteEje", Profile(0f, 0f, 0.031f, 0f, 0.031f, 0.008f, 0.022f, 0.014f, 0f, 0.014f), 24, new Vector3(-0.0790f, SJack.y, SJack.x), 'x', castS);
            Cyl(g, "DiscoFreno", new Vector3(0.1850f, SJack.y, SJack.x), 0.1300f, 0.0045f, 'x', steel);
            Cyl(g, "CuboDisco", new Vector3(0.1850f, SJack.y, SJack.x), 0.0460f, 0.0180f, 'x', steelDark);
            RCube(g, "PinzaFreno", new Vector3(0.1850f, SJack.y + 0.0560f, SJack.x - 0.0220f), new Vector3(0.0480f, 0.0400f, 0.0520f), castS);
            Stud(g, "PernoPinza", new Vector3(0.2130f, SJack.y + 0.0660f, SJack.x - 0.0320f), 0.0120f, 0.0080f, 'x', silver);
            Stud(g, "PernoPinza", new Vector3(0.2130f, SJack.y + 0.0480f, SJack.x - 0.0120f), 0.0120f, 0.0080f, 'x', silver);
            Transform l = LeftSide(g, "LadoCadena");
            Vector2 low = new Vector2(-0.352f, 0.085f), mid = (SJack + low) * 0.5f;
            ObjMeshRaw(l, "CajaCadena", Extrude(HullOutline(SJack, 0.0560f, low, 0.0640f, mid, 40), 0.0400f, "s_cadena"), new Vector3(mid.x, mid.y, -0.2420f), Quaternion.identity, castS);
            ObjMeshRaw(l, "TapaCadena", Extrude(HullOutline(SJack, 0.0600f, low, 0.0680f, mid, 40), 0.0060f, "s_cadenaT"), new Vector3(mid.x, mid.y, -0.2650f), Quaternion.identity, castS);
            foreach (Vector2 b in new[] { new Vector2(-0.2100f, 0.2060f), new Vector2(-0.2680f, 0.2390f), new Vector2(-0.3160f, 0.2060f), new Vector2(-0.2340f, 0.1200f), new Vector2(-0.2920f, 0.0620f) })
                Stud(g, "PernoCadena", new Vector3(0.2710f, b.y, b.x), 0.0110f, 0.0070f, 'x', silver);

            // on the firewall (it stays there whatever the size of the engine): voltage regulator, fuel pump, the loom
            RCube(vBay, "Regulador", new Vector3(0.2050f, 0.3500f, -0.3570f), new Vector3(0.0700f, 0.0460f, 0.0220f), castS);
            for (int i = 0; i < 6; i++) RCube(vBay, "AletaRegulador", new Vector3(0.1780f + i * 0.0108f, 0.3500f, -0.3410f), new Vector3(0.0030f, 0.0440f, 0.0140f), castS);
            RCube(vBay, "BombaNafta", new Vector3(-0.1200f, 0.3700f, -0.3520f), new Vector3(0.0460f, 0.0460f, 0.0260f), castS);
            RCube(vBay, "TapaBomba", new Vector3(-0.1200f, 0.3700f, -0.3350f), new Vector3(0.0400f, 0.0400f, 0.0100f), black);
            foreach (float s in new[] { -1f, 1f }) Stud(vBay, "PernoBomba", new Vector3(-0.1200f + s * 0.0150f, 0.3700f + s * 0.0150f, -0.3290f), 0.0070f, 0.0040f, 'z', silver);
            TubeO(vBay, "MazoCables", new[] { new Vector3(0.1700f, 0.3560f, -0.3600f), new Vector3(0.1000f, 0.4180f, -0.3510f), new Vector3(-0.0400f, 0.4260f, -0.3500f), new Vector3(-0.1700f, 0.4100f, -0.3520f), new Vector3(-0.2200f, 0.3500f, -0.3610f) }, 0.0055f, black);
            TubeO(vBay, "MangueraTanque", new[] { new Vector3(-0.0600f, 0.2900f, -0.3830f), new Vector3(-0.0700f, 0.3200f, -0.3560f), new Vector3(-0.0860f, 0.3540f, -0.3500f), new Vector3(-0.0980f, 0.3620f, -0.3500f) }, 0.0045f, fuelS);
            TubeO(g, "MangueraPulso", new[] { new Vector3(-0.0450f, 0.1700f, -0.0920f), new Vector3(-0.0480f, 0.1760f, -0.1250f), new Vector3(-0.0740f, 0.2500f, -0.1900f), Half(-0.0850f, 0.3300f, -0.2900f), By(-0.0980f, 0.3780f, -0.3480f) }, 0.0045f, black);
            TubeO(g, "CableFreno", new[] { new Vector3(0.1850f, SJack.y + 0.0760f, SJack.x - 0.0300f), new Vector3(0.1800f, 0.3000f, -0.3000f), By(0.1500f, 0.3900f, -0.3500f), By(0.1200f, 0.4300f, -0.3640f) }, 0.0035f, black);
        }

        /// <summary>The two halves of the belt drive: the one on the crankshaft squeezes the belt when the engine turns fast (idling it lies loose at its
        /// bottom), the one on the jackshaft opens as the belt sinks into it.</summary>
        static void StrokeClutches(Transform g)
        {
            Transform d = new GameObject("EmbragueMotriz").transform;       // it turns with the engine: one object for all of it
            d.SetParent(g, false);
            d.localPosition = new Vector3(0f, SCrank.y, 0f);
            RevQ(d, "PoleaMotriz", Profile(0f, 0f, 0.0840f, 0f, 0.0880f, 0.0020f, 0.0880f, 0.0061f, 0.0220f, 0.0213f, 0f, 0.0213f), 40, new Vector3(-0.1010f, 0f, 0f), ToLeft, sheaveS);
            Cyl(d, "CuboMotriz", new Vector3(-0.1340f, 0f, 0f), 0.0440f, 0.0260f, 'x', steelDark);
            RevQ(d, "PoleaMotriz", Profile(0f, 0f, 0.0220f, 0f, 0.0880f, 0.0152f, 0.0880f, 0.0193f, 0.0840f, 0.0213f, 0f, 0.0213f), 40, new Vector3(-0.1447f, 0f, 0f), ToLeft, sheaveS);
            RevQ(d, "CubiertaMotriz", Profile(0f, 0f, 0.0560f, 0f, 0.0600f, 0.0040f, 0.0600f, 0.0260f, 0.0540f, 0.0320f, 0.0200f, 0.0350f, 0f, 0.0350f), 32, new Vector3(-0.1660f, 0f, 0f), ToLeft, castS);
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                RCube(d, "BrazoMotriz", new Vector3(-0.1800f, Mathf.Sin(a) * 0.0660f, Mathf.Cos(a) * 0.0660f), new Vector3(0.0240f, 0.0240f, 0.0200f), castS).transform.localRotation = Quaternion.Euler(-(90f + i * 120f), 0f, 0f);
                StudQ(d, "TornilloMotriz", new Vector3(-0.2010f, Mathf.Sin(a + 1.047f) * 0.0380f, Mathf.Cos(a + 1.047f) * 0.0380f), 0.0100f, 0.0060f, ToLeft, silver);
            }
            StudQ(d, "TornilloPolea", new Vector3(-0.2055f, 0f, 0f), 0.0260f, 0.0120f, ToLeft, silver);
            MergeAll(d);

            Vector3 c = new Vector3(0f, SJack.y, SJack.x);
            RevQ(g, "PoleaConducida", Profile(0f, 0f, 0.1010f, 0f, 0.1050f, 0.0020f, 0.1050f, 0.0050f, 0.0300f, 0.0222f, 0f, 0.0222f), 44, c + new Vector3(-0.1102f, 0f, 0f), ToLeft, sheaveS);
            RevQ(g, "PoleaConducida", Profile(0f, 0f, 0.0300f, 0f, 0.1050f, 0.0172f, 0.1050f, 0.0202f, 0.1010f, 0.0224f, 0f, 0.0224f), 44, c + new Vector3(-0.1346f, 0f, 0f), ToLeft, sheaveS);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f, q = a * Mathf.Deg2Rad;
                RCube(g, "NervioPolea", c + new Vector3(-0.1600f, Mathf.Sin(q) * 0.0680f, Mathf.Cos(q) * 0.0680f), new Vector3(0.0100f, 0.0080f, 0.0620f), sheaveS).transform.localRotation = Quaternion.Euler(-a, 0f, 0f);
            }
            RevQ(g, "LevaPolea", Profile(0f, 0f, 0.0420f, 0f, 0.0420f, 0.0100f, 0.0320f, 0.0120f, 0.0320f, 0.0260f, 0.0380f, 0.0280f, 0.0380f, 0.0340f, 0f, 0.0340f), 28, c + new Vector3(-0.1570f, 0f, 0f), ToLeft, steelDark);
            for (int i = 0; i < 4; i++) ObjMesh(g, "ResortePolea", Geo.Torus(0.0350f, 0.0018f, Sides(24), 5), c + new Vector3(-0.1705f - i * 0.0038f, 0f, 0f), RotAxis('x'), steel);
            StudQ(g, "TornilloConducida", c + new Vector3(-0.1950f, 0f, 0f), 0.0200f, 0.0100f, ToLeft, silver);
        }

        // ------------------------------------------------------------------ the parts

        /// <summary>One part of the two-stroke, on the engine or as a loose object.</summary>
        static void StrokePart(Transform t, int slot, bool prop)
        {
            switch (slot)
            {
                case Parts.Alternator: StrokeMagneto(t); break;
                case Parts.SparkPlugs: StrokePlug(t); break;
                case Parts.Cables: StrokeCoil(t, prop); break;
                case Parts.Cap: StrokeShroud(t); break;
                case Parts.Head: StrokeHead(t); break;
                case Parts.Gasket:
                    Rev(t, "JuntaCulata", Profile(0.0345f, 0f, 0.0600f, 0f, 0.0600f, 0.0022f, 0.0345f, 0.0022f, 0.0345f, 0f), 40, new Vector3(0f, 0.3180f, 0f), 'y', copper);
                    foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) Rev(t, "OjalJunta", Profile(0.0062f, 0f, 0.0125f, 0f, 0.0125f, 0.0022f, 0.0062f, 0.0022f, 0.0062f, 0f), 18, new Vector3(sx * 0.0470f, 0.3180f, sz * 0.0470f), 'y', copper);
                    break;
                case Parts.Camshaft: StrokeCylinder(t); break;
                case Parts.TimingBelt:
                    ObjMeshRaw(LeftSide(t, "LadoCorrea"), "CorreaMotriz", BeltMesh(BeltPath(new[] { new Pulley(SCrank, 0.0370f, 1), new Pulley(SJack, 0.0870f, 1) }, 0.0110f), -SBelt, 0.0310f, 0.0110f, 0.0030f, 0.0120f, "s_motriz"), Vector3.zero, Quaternion.identity, beltC);
                    break;
                case Parts.TimingCover: StrokeGuard(t); break;
                case Parts.AccBelt: StrokeExhaust(t); break;
                case Parts.AcCompressor: StrokeCarburetor(t); break;
                case Parts.Starter: StrokeRecoil(t); break;
                case Parts.Fan: StrokeFan(t); break;
            }
        }

        /// <summary>Cylinder of cast iron with its fins, the ports in front and behind, and the piston showing in it.</summary>
        static void StrokeCylinder(Transform t)
        {
            // its base reaches out in front and behind: there are its bolts, at hand once the exhaust and the carburetor are off (beside it is the fan's duct)
            RCube(t, "BaseCilindro", new Vector3(0f, 0.2080f, 0f), new Vector3(0.1500f, 0.0100f, 0.1900f), finS);
            Cyl(t, "CuerpoCilindro", new Vector3(0f, 0.2650f, 0f), 0.0980f, 0.1040f, 'y', finS);
            for (int i = 0; i < 7; i++) RCube(t, "AletaCilindro", new Vector3(0f, 0.2250f + i * 0.0140f, 0f), new Vector3(0.1300f, 0.0048f, 0.1300f), finS);
            Cyl(t, "CaraCilindro", new Vector3(0f, 0.3172f, 0f), 0.1200f, 0.0012f, 'y', steel);
            Cyl(t, "Camisa", new Vector3(0f, 0.3176f, 0f), 0.0700f, 0.0010f, 'y', black);
            Rev(t, "Piston", Profile(0f, 0f, 0.0330f, 0f, 0.0330f, 0.0004f, 0.0200f, 0.0012f, 0f, 0.0014f), 28, new Vector3(0f, 0.3172f, 0f), 'y', aluminum);
            RCube(t, "PuertoEscape", new Vector3(0f, 0.2580f, 0.0720f), new Vector3(0.0820f, 0.0460f, 0.0300f), finS);
            RCube(t, "PuertoAdmision", new Vector3(0f, 0.2500f, -0.0740f), new Vector3(0.0700f, 0.0460f, 0.0280f), finS);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            {
                Cyl(t, "EsparragoCulata", new Vector3(sx * 0.0470f, 0.3200f, sz * 0.0470f), 0.0100f, 0.0120f, 'y', silver);
                Bolt(t, "PernoCilindro", new Vector3(sx * 0.0580f, 0.2130f, sz * 0.0820f), 0.0140f, 'y', silver, 0.0240f);
            }
        }

        static void StrokeHead(Transform t)
        {
            Cyl(t, "BaseCulata", new Vector3(0f, 0.3262f, 0f), 0.1240f, 0.0120f, 'y', finS);
            Cyl(t, "CentroCulata", new Vector3(0f, 0.3450f, 0f), 0.0400f, 0.0340f, 'y', finS);
            for (int i = 0; i < 9; i++)
            {
                float z = -0.0560f + i * 0.0140f;
                RCube(t, "AletaCulata", new Vector3(0f, 0.3440f, z), new Vector3(Mathf.Abs(z) > 0.05f ? 0.0960f : 0.1280f, 0.0300f, 0.0042f), finS);
            }
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            {
                Cyl(t, "TorreCulata", new Vector3(sx * 0.0470f, 0.3450f, sz * 0.0470f), 0.0230f, 0.0340f, 'y', finS);
                Bolt(t, "PernoCulataWV", new Vector3(sx * 0.0470f, 0.3620f, sz * 0.0470f), 0.0170f, 'y', silver, 0.0380f);
            }
        }

        static readonly Vector3 SPlug = new Vector3(0f, 0.3620f, 0f);
        static void StrokePlug(Transform t)
        {
            Color ceramic = new Color(0.86f, 0.85f, 0.80f), body = new Color(0.58f, 0.59f, 0.61f);
            Vector3 p = SPlug;
            Rev(t, "RoscaBujia", Profile(0f, -0.017f, 0.0065f, -0.017f, 0.0065f, 0.003f, 0f, 0.003f), 14, p, 'y', body);
            for (int k = 0; k < 4; k++) Cyl(t, "FiletePerfil", p + new Vector3(0f, -0.013f + k * 0.0036f, 0f), 0.0145f, 0.0012f, 'y', silver);
            Cyl(t, "ElectrodoBujia", p + new Vector3(0f, -0.021f, 0f), 0.003f, 0.010f, 'y', black);
            Stud(t, "TuercaBujia", p + new Vector3(0f, 0.008f, 0f), 0.026f, 0.016f, 'y', silver);
            Cyl(t, "CuerpoBujia", p + new Vector3(0f, 0.020f, 0f), 0.019f, 0.010f, 'y', body);
            Rev(t, "AisladorBujia", Profile(0f, 0f, 0.0095f, 0f, 0.0095f, 0.010f, 0.0112f, 0.013f, 0.0095f, 0.016f, 0.0112f, 0.019f, 0.0095f, 0.022f, 0.0080f, 0.030f, 0f, 0.030f), 18, p + new Vector3(0f, 0.025f, 0f), 'y', ceramic);
            Cyl(t, "BorneBujia", p + new Vector3(0f, 0.060f, 0f), 0.0060f, 0.012f, 'y', copper);
        }

        /// <summary>The ignition coil on the firewall, its thick lead and the cap that goes over the plug.</summary>
        static void StrokeCoil(Transform t, bool prop)
        {
            Func<float, float, float, Vector3> at = (x, y, z) => prop ? new Vector3(x, y, z) : By(x, y, z);
            Transform b = new GameObject("GrupoBobina").transform;
            b.SetParent(t, false);
            if (!prop) { b.localPosition = vo; b.localScale = new Vector3(vs, vs, vs); }
            RCube(b, "SoporteBobina", new Vector3(0.0900f, 0.3780f, -0.3600f), new Vector3(0.0860f, 0.0400f, 0.0050f), gloss);
            RCube(b, "NucleoBobina", new Vector3(0.0900f, 0.3780f, -0.3460f), new Vector3(0.0560f, 0.0460f, 0.0180f), steelDark);
            RCube(b, "Bobina", new Vector3(0.0900f, 0.3780f, -0.3400f), new Vector3(0.0380f, 0.0360f, 0.0380f), black);
            Cyl(b, "TorreBobina", new Vector3(0.0900f, 0.3780f, -0.3150f), 0.0180f, 0.0160f, 'z', black);
            foreach (float s in new[] { -1f, 1f }) Bolt(b, "PernoBobina", new Vector3(0.0900f + s * 0.0350f, 0.3780f, -0.3575f), 0.0120f, 'z', silver, 0.0140f);
            Vector3 cap = SPlug + new Vector3(0f, 0.0400f, 0f);
            TubeO(t, "CableBujia", new[] { at(0.0900f, 0.3780f, -0.3080f), at(0.0880f, 0.3860f, -0.2700f), new Vector3(0.0600f, 0.4320f, -0.1600f), new Vector3(0.0240f, 0.4560f, -0.0600f), cap + new Vector3(0f, 0.0460f, -0.0060f), cap + new Vector3(0f, 0.0330f, 0f) }, 0.0050f, new Color(0.035f, 0.035f, 0.040f));
            Rev(t, "BotaBujia", Profile(0f, 0f, 0.0130f, 0f, 0.0140f, 0.004f, 0.0140f, 0.022f, 0.0090f, 0.034f, 0.0065f, 0.042f, 0f, 0.042f), 18, cap, 'y', new Color(0.045f, 0.045f, 0.05f));
            Rev(t, "TerminalBota", Profile(0f, 0f, 0.0105f, 0f, 0.0105f, 0.003f, 0f, 0.003f), 14, cap + new Vector3(0f, -0.0015f, 0f), 'y', silver);
        }

        /// <summary>The tin that keeps the fan's air around the cylinder and the head; the plug comes out through its roof.</summary>
        static void StrokeShroud(Transform t)
        {
            const float x0 = -0.0840f, x1 = 0.0840f, top = 0.3880f, w = 0.0030f, zz = 0.0820f;
            ObjMeshRaw(t, "TechoCampana", PlateHole(x0, x1, -zz, zz, 0.0240f, 0.004f, w, "s_techo"), new Vector3(0f, top, 0f), Quaternion.Euler(-90f, 0f, 0f), gloss);
            ObjMesh(t, "BordeTecho", Geo.Torus(0.0245f, 0.0026f, Sides(26), 6), new Vector3(0f, top + 0.0010f, 0f), Quaternion.identity, plastS);
            foreach (float s in new[] { -1f, 1f })
            {
                RCube(t, "PanelCampana", new Vector3(0f, 0.3420f, s * zz), new Vector3(x1 - x0, 0.0920f, w), gloss);
                foreach (float q in new[] { -1f, 1f }) RCube(t, "FaldaCampana", new Vector3(q * 0.0640f, 0.2600f, s * zz), new Vector3(0.0400f, 0.0760f, w), gloss);
                RCube(t, "NervioCampana", new Vector3(0f, 0.3420f, s * (zz + 0.0022f)), new Vector3(0.1300f, 0.0060f, 0.0030f), plastS);
                RCube(t, "PanelCampana", new Vector3(s * 0.0825f, 0.3040f, 0f), new Vector3(w, 0.1680f, zz * 2f), gloss);
            }
            // the hot air leaves through louvres on the left
            for (int i = 0; i < 6; i++) RCube(t, "PersianaCampana", new Vector3(x0 - 0.0010f, 0.2500f + i * 0.0220f, 0f), new Vector3(0.0070f, 0.0050f, 0.1100f), plastS).transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) Bolt(t, "PernoTapa", new Vector3(sx * 0.0660f, top + w * 0.5f, sz * 0.0640f), 0.0130f, 'y', silver, 0.0160f);
        }

        /// <summary>Flywheel with the magnets inside, on the end of the crankshaft.</summary>
        static void StrokeMagneto(Transform t)
        {
            Vector3 c = new Vector3(0f, SCrank.y, 0f);
            Rev(t, "Volante", Profile(0f, 0f, 0.0760f, 0f, 0.0800f, 0.0030f, 0.0800f, 0.0280f, 0.0740f, 0.0310f, 0.0340f, 0.0310f, 0.0280f, 0.0340f, 0f, 0.0340f), 36, c + new Vector3(0.0920f, 0f, 0f), 'x', steelDark);
            Cyl(t, "AroVolante", c + new Vector3(0.1070f, 0f, 0f), 0.1624f, 0.0080f, 'x', steel);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; Cyl(t, "AgujeroVolante", c + new Vector3(0.1232f, Mathf.Sin(a) * 0.0580f, Mathf.Cos(a) * 0.0580f), 0.0170f, 0.0010f, 'x', black); }
            Bolt(t, "TuercaVolante", c + new Vector3(0.1260f, 0f, 0f), 0.0290f, 'x', silver, 0.0300f);
            foreach (float s in new[] { -1f, 1f }) Bolt(t, "PernoVolante", c + new Vector3(0.1230f, s * 0.0400f, 0f), 0.0125f, 'x', silver, 0.0160f);
        }

        /// <summary>The blower's wheel: straight blades on a plate, bolted on the flywheel.</summary>
        static void StrokeFan(Transform t)
        {
            Vector3 c = new Vector3(0f, SCrank.y, 0f);
            Rev(t, "PlatoTurbina", Profile(0.0210f, 0f, 0.1130f, 0f, 0.1130f, 0.0030f, 0.0210f, 0.0030f, 0.0210f, 0f), 40, c + new Vector3(0.1280f, 0f, 0f), 'x', bladeS);
            Rev(t, "CuboTurbina", Profile(0.0210f, 0f, 0.0440f, 0f, 0.0440f, 0.0080f, 0.0400f, 0.0110f, 0.0210f, 0.0110f, 0.0210f, 0f), 30, c + new Vector3(0.1310f, 0f, 0f), 'x', bladeS);
            const int n = 18;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                var b = new GameObject("AspaTurbina").transform;
                b.SetParent(t, false);
                b.localPosition = c + new Vector3(0.1400f, 0f, 0f);
                b.localRotation = Quaternion.Euler(-a, 0f, 0f);
                RCube(b, "AspaTurbina", new Vector3(0f, 0.0060f, 0.0880f), new Vector3(0.0200f, 0.0032f, 0.0480f), bladeS).transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            }
            for (int i = 0; i < 3; i++) { float a = (90f + i * 120f) * Mathf.Deg2Rad; Bolt(t, "PernoVentilador", c + new Vector3(0.1420f, Mathf.Sin(a) * 0.0320f, Mathf.Cos(a) * 0.0320f), 0.0125f, 'x', silver, 0.0180f); }
        }

        /// <summary>The recoil starter: a lid with a grille over the fan, the cord coiled inside.</summary>
        static void StrokeRecoil(Transform t)
        {
            Vector3 c = new Vector3(0.1525f, SCrank.y, 0f);
            Rev(t, "TapaRetractil", Profile(0f, 0f, 0.1250f, 0f, 0.1270f, 0.0020f, 0.1270f, 0.0050f, 0.1150f, 0.0070f, 0.1080f, 0.0260f, 0.0680f, 0.0420f, 0f, 0.0440f), 44, c, 'x', plastS);
            const int n = 20;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                var b = new GameObject("RejillaRetractil").transform;
                b.SetParent(t, false);
                b.localPosition = c;
                b.localRotation = Quaternion.Euler(-a, 0f, 0f);
                RCube(b, "RejillaRetractil", new Vector3(0.0345f, 0f, 0.0880f), new Vector3(0.0030f, 0.0080f, 0.0360f), black).transform.localRotation = Quaternion.Euler(0f, -21.8f, 0f);
            }
            Rev(t, "CentroRetractil", Profile(0f, 0f, 0.0440f, 0f, 0.0440f, 0.0020f, 0.0380f, 0.0060f, 0f, 0.0070f), 32, c + new Vector3(0.0430f, 0f, 0f), 'x', new Color(0.62f, 0.52f, 0.20f));
            // where the cord comes out, high behind
            RCube(t, "GuiaCuerda", new Vector3(0.1700f, SCrank.y + 0.0960f, -0.0720f), new Vector3(0.0240f, 0.0260f, 0.0300f), plastS);
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
            {
                float q = a * Mathf.Deg2Rad;
                Vector3 p = new Vector3(c.x, SCrank.y + Mathf.Sin(q) * 0.1290f, Mathf.Cos(q) * 0.1290f);
                Cyl(t, "OrejaRetractil", p + new Vector3(0.0030f, 0f, 0f), 0.0250f, 0.0060f, 'x', plastS);
                Bolt(t, "PernoArranque", p + new Vector3(0.0060f, 0f, 0f), 0.0140f, 'x', silver, 0.0200f);
            }
        }

        /// <summary>The guard over the two pulleys and the belt.</summary>
        static void StrokeGuard(Transform t)
        {
            Transform l = LeftSide(t, "LadoGuarda");
            Vector2 a = SCrank, b = SJack, o = (a + b) * 0.5f;
            ObjMeshRaw(l, "GuardaCorrea", CoverMesh(HullOutline(a, 0.0980f, b, 0.1160f, o, 72), 0.1140f, 0.0030f, "s_guarda"), new Vector3(o.x, o.y, 0.1000f), Quaternion.identity, plastS);
            ObjMeshRaw(l, "RealceGuarda", Extrude(HullOutline(a, 0.0720f, b, 0.0900f, o, 60), 0.0040f, "s_guardaR"), new Vector3(o.x, o.y, 0.2150f), Quaternion.identity, gloss);
            for (int i = 0; i < 7; i++) RCube(l, "RanuraGuarda", new Vector3(-0.2300f + i * 0.0330f, o.y + 0.0020f, 0.2170f), new Vector3(0.0120f, 0.0900f - Mathf.Abs(i - 3) * 0.0050f, 0.0020f), black).transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            RCube(l, "AvisoGuarda", new Vector3(0.0420f, 0.1300f, 0.2172f), new Vector3(0.0300f, 0.0220f, 0.0014f), new Color(0.66f, 0.50f, 0.10f));
            // on its face, between the edge and the raised middle
            foreach (Vector2 p in SGuardBolts) BoltQ(t, "PernoTapaDist", new Vector3(-0.2140f, p.y, p.x), 0.0150f, ToLeft, silver, 0.0300f);
        }
        static readonly Vector2[] SGuardBolts = { new Vector2(0.0696f, 0.1788f), new Vector2(-0.1117f, 0.2495f), new Vector2(-0.3588f, 0.1498f) };

        /// <summary>Flange, expansion chamber curling round the front of the engine and tail pipe down through the floor. All of it rusty.</summary>
        static void StrokeExhaust(Transform t)
        {
            RCube(t, "BridaEscape", new Vector3(0f, 0.2580f, 0.0920f), new Vector3(0.0840f, 0.0460f, 0.0100f), rustS);
            var p = new[]
            {
                new Vector3(0f, 0.2580f, 0.0940f), new Vector3(-0.0040f, 0.2560f, 0.1260f), new Vector3(-0.0380f, 0.2440f, 0.1700f), new Vector3(-0.0880f, 0.2140f, 0.1920f), new Vector3(-0.1180f, 0.1660f, 0.2020f),
                new Vector3(-0.0980f, 0.1140f, 0.2140f), new Vector3(-0.0300f, 0.0880f, 0.2250f), new Vector3(0.0600f, 0.0880f, 0.2260f), new Vector3(0.1300f, 0.0980f, 0.2160f), new Vector3(0.1780f, 0.0980f, 0.1940f), new Vector3(0.2060f, 0.0600f, 0.1840f), new Vector3(0.2100f, -0.0300f, 0.1820f),
            };
            Horn(t, "CanoEscape", p, new[] { 0.0200f, 0.0205f, 0.0225f, 0.0270f, 0.0340f, 0.0420f, 0.0500f, 0.0500f, 0.0360f, 0.0180f, 0.0155f, 0.0155f }, rustS);
            foreach (int i in new[] { 2, 4, 6, 7, 9 }) Weld(t, p[i], (p[i + 1] - p[i - 1]).normalized, new[] { 0f, 0f, 0.0225f, 0f, 0.0340f, 0f, 0.0500f, 0.0500f, 0f, 0.0180f }[i]);
            // it hangs from the engine's plate
            RCube(t, "SoporteEscape", new Vector3(0.0150f, 0.0290f, 0.1720f), new Vector3(0.0260f, 0.0040f, 0.1300f), gloss);
            Cyl(t, "TacoEscape", new Vector3(0.0150f, 0.0360f, 0.2240f), 0.0240f, 0.0140f, 'y', rubber);
            foreach (float s in new[] { -1f, 1f })
            {
                Bolt(t, "PernoEscape", new Vector3(s * 0.0320f, 0.2580f, 0.0970f), 0.0150f, 'z', silver, 0.0240f);
                TubeO(t, "ResorteEscape", new[] { new Vector3(s * 0.0230f, 0.2400f, 0.0980f), new Vector3(s * 0.0260f - 0.0040f, 0.2380f, 0.1200f), new Vector3(s * 0.0240f - 0.0180f, 0.2350f, 0.1420f) }, 0.0036f, steel);
            }
        }

        /// <summary>Rubber flange, carburetor with its slide and bowl, air box behind it.</summary>
        static void StrokeCarburetor(Transform t)
        {
            RCube(t, "BridaAdmision", new Vector3(0f, 0.2500f, -0.0925f), new Vector3(0.0700f, 0.0440f, 0.0090f), castS);
            Cyl(t, "CodoAdmision", new Vector3(0f, 0.2500f, -0.1080f), 0.0480f, 0.0260f, 'z', rubber);
            Cyl(t, "Carburador", new Vector3(0f, 0.2500f, -0.1480f), 0.0440f, 0.0620f, 'z', zinc);
            RCube(t, "CuerpoCarburador", new Vector3(0f, 0.2540f, -0.1480f), new Vector3(0.0500f, 0.0500f, 0.0360f), zinc);
            Rev(t, "CubaCarburador", Profile(0f, 0f, 0.0160f, 0f, 0.0230f, 0.0060f, 0.0240f, 0.0300f, 0.0280f, 0.0320f, 0.0280f, 0.0370f, 0f, 0.0370f), 26, new Vector3(0f, 0.1960f, -0.1480f), 'y', zinc);
            Stud(t, "TaponCuba", new Vector3(0f, 0.1930f, -0.1480f), 0.0140f, 0.0080f, 'y', copper);
            Cyl(t, "TorreCorredera", new Vector3(0f, 0.2920f, -0.1480f), 0.0380f, 0.0340f, 'y', zinc);
            Rev(t, "TapaCorredera", Profile(0f, 0f, 0.0220f, 0f, 0.0220f, 0.0090f, 0.0170f, 0.0130f, 0.0070f, 0.0150f, 0.0055f, 0.0240f, 0f, 0.0240f), 24, new Vector3(0f, 0.3080f, -0.1480f), 'y', black);
            Cyl(t, "TornilloRalenti", new Vector3(-0.0300f, 0.2620f, -0.1480f), 0.0090f, 0.0160f, 'x', copper);
            Cyl(t, "EntradaNafta", new Vector3(-0.0330f, 0.2250f, -0.1480f), 0.0080f, 0.0200f, 'x', copper);
            // the clamps: their screws are what one loosens
            foreach (float z in new[] { -0.1120f, -0.1880f })
            {
                ObjMesh(t, "AbrazaderaCarb", Geo.Torus(0.0262f, 0.0030f, Sides(26), 6), new Vector3(0f, 0.2500f, z), RotAxis('z'), silver);
                RCube(t, "OrejaCarb", new Vector3(0.0290f, 0.2700f, z), new Vector3(0.0200f, 0.0100f, 0.0120f), silver);
                Bolt(t, "PernoCarburador", new Vector3(0.0320f, 0.2750f, z), 0.0120f, 'y', silver, 0.0160f);
            }
            Cyl(t, "BotaFiltro", new Vector3(0.0020f, 0.2510f, -0.1960f), 0.0500f, 0.0340f, 'z', rubber);
            RCube(t, "CajaFiltro", new Vector3(0.0280f, 0.2640f, -0.2660f), new Vector3(0.1700f, 0.0960f, 0.1120f), plastS);
            RCube(t, "TapaFiltro", new Vector3(0.0280f, 0.3170f, -0.2660f), new Vector3(0.1780f, 0.0120f, 0.1200f), gloss);
            for (int i = 0; i < 4; i++) RCube(t, "NervioFiltro", new Vector3(-0.0280f + i * 0.0370f, 0.3240f, -0.2660f), new Vector3(0.0070f, 0.0040f, 0.0960f), gloss);
            foreach (float s in new[] { -1f, 1f }) RCube(t, "BrocheFiltro", new Vector3(0.0280f + s * 0.0500f, 0.3080f, -0.2075f), new Vector3(0.0120f, 0.0300f, 0.0050f), silver);
            RCube(t, "TomaFiltro", new Vector3(0.0880f, 0.2920f, -0.2000f), new Vector3(0.0340f, 0.0260f, 0.0300f), plastS);
        }

        // ------------------------------------------------------------------ bolts and what turns

        void StrokeFasteners()
        {
            fasteners = new List<Fastener>();
            Vector3 up = Vector3.up, ahead = Vector3.forward, right = Vector3.right, left = Vector3.left;
            Add(Parts.Cap, null, "PernoTapa", new[] { "PernoTapa" }, 0.010f, a => up, 0.022f, true, true, "bolt");
            Add(Parts.Head, null, "PernoCulataWV", new[] { "PernoCulataWV" }, 0.012f, a => up, 0.036f, true, true, "bolt");
            Add(Parts.SparkPlugs, null, "TuercaBujia", null, 0.020f, a => up, 0.060f, true, true, "plug");
            Add(Parts.Cables, null, "BotaBujia", new[] { "BotaBujia", "TerminalBota" }, 0.020f, a => up, 0.030f, false, false, "clip");
            Add(Parts.Cables, null, "PernoBobina", new[] { "PernoBobina" }, 0.010f, a => ahead, 0.018f, true, true, "bolt");
            Add(Parts.Alternator, null, "TuercaVolante", new[] { "TuercaVolante" }, 0.012f, a => right, 0.026f, true, true, "bolt");
            Add(Parts.Alternator, null, "PernoVolante", new[] { "PernoVolante" }, 0.010f, a => right, 0.020f, true, true, "bolt");
            Add(Parts.Camshaft, null, "PernoCilindro", new[] { "PernoCilindro" }, 0.010f, a => up, 0.022f, true, true, "bolt");
            Add(Parts.TimingCover, null, "PernoTapaDist", new[] { "PernoTapaDist" }, 0.010f, a => left, 0.024f, true, true, "bolt");
            Add(Parts.AccBelt, null, "PernoEscape", new[] { "PernoEscape" }, 0.010f, a => ahead, 0.022f, true, true, "bolt");
            Add(Parts.AcCompressor, null, "PernoCarburador", new[] { "PernoCarburador" }, 0.010f, a => up, 0.018f, true, true, "bolt");
            Add(Parts.Starter, null, "PernoArranque", new[] { "PernoArranque" }, 0.010f, a => right, 0.022f, true, true, "bolt");
            Add(Parts.Fan, null, "PernoVentilador", new[] { "PernoVentilador" }, 0.010f, a => right, 0.018f, true, true, "bolt");
        }

        /// <summary>What turns with the crankshaft, that lies across: the drive clutch, the magneto and the fan. The top goes forwards.</summary>
        void StrokeSpinners()
        {
            AddSpinner(group.transform.Find("EmbragueMotriz"), SCrank, -1f, true);
            AddSpinner(pz[Parts.Alternator], SCrank, -1f, true);
            AddSpinner(pz[Parts.Fan], SCrank, -1f, true);
        }

        // ------------------------------------------------------------------ putting it together

        /// <summary>Everything of the two-stroke that goes in the part slots, plus what stays. Called by Build in place of the other engines' pieces.</summary>
        void StrokeBuild(Transform g)
        {
            MakeBay(g);
            StrokeLocked(g);
            for (int i = 0; i < Parts.Count; i++)
            {
                var t = new GameObject(Parts.Names[i]).transform;
                t.SetParent(g, false);
                pz[i] = t;
            }
            for (int i = 0; i < Parts.Turbo; i++) StrokePart(pz[i], i, false);
            // cables and hoses that go away with a part
            Color cable = new Color(0.045f, 0.045f, 0.05f);
            TubeO(g, "CableAcelerador", new[] { new Vector3(0f, 0.3300f, -0.1480f), new Vector3(0f, 0.3560f, -0.1600f), Half(0.0100f, 0.4000f, -0.2500f), By(0.0200f, 0.4240f, -0.3400f), By(0.0220f, 0.4260f, -0.3620f) }, 0.0035f, cable);
            TubeO(g, "LineaNafta", new[] { By(-0.1420f, 0.3620f, -0.3500f), By(-0.1560f, 0.3560f, -0.3300f), Half(-0.0850f, 0.3300f, -0.2300f), new Vector3(-0.0560f, 0.2600f, -0.1700f), new Vector3(-0.0480f, 0.2260f, -0.1480f), new Vector3(-0.0400f, 0.2250f, -0.1480f) }, 0.0042f, fuelS);
            TubeO(g, "CuerdaArranque", new[] { new Vector3(0.1700f, SCrank.y + 0.1000f, -0.0840f), new Vector3(0.1720f, 0.2700f, -0.1600f), By(0.2500f, 0.3060f, -0.2900f), By(0.2750f, 0.3060f, -0.3780f) }, 0.0030f, new Color(0.55f, 0.52f, 0.44f));
            TubeO(g, "CableMagneto", new[] { new Vector3(0.0760f, 0.0600f, -0.0940f), new Vector3(0.0780f, 0.0560f, -0.1500f), new Vector3(0.1300f, 0.1200f, -0.1900f), Half(0.1560f, 0.2600f, -0.2700f), By(0.1500f, 0.3300f, -0.3300f), By(0.1160f, 0.3620f, -0.3380f) }, 0.0045f, cable);
            Cyl(vBay, "GuiaCuerdaPanel", new Vector3(0.2750f, 0.3060f, -0.3720f), 0.0220f, 0.0120f, 'z', silver);
        }

        void StrokeAttachments(Transform g)
        {
            Attach(g, Parts.AcCompressor, "CableAcelerador", "LineaNafta");
            Attach(g, Parts.Starter, "CuerdaArranque");
            Attach(g, Parts.Cables, "CableMagneto");
        }
    }
}