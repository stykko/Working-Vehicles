using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The engine of the mod's own cars of the sixties and seventies (OwnCar.cs; those of around 1990 have its injected brother, HoodEfi.cs, built on this file): a big 90 degree V8 of 1970 (two banks of four, pushrods, a four-barrel carburetor under a round air cleaner,
    /// distributor in front) with its whole bay. It fills the same part slots as the other engines, so saving, inspecting, wear and bolts
    /// work the same: "valve cover" = the two covers, "cylinder head" = the two heads with the manifolds, "camshaft" = the rocker arms (a
    /// pushrod engine carries its camshaft inside the block), "timing belt" = the timing chain.
    ///
    /// Layout (engine group space, metres; x right, y up, z forward), everything in real width (KX = 1):
    ///   crankshaft (0, 0.20)      camshaft (0, 0.354)      water pump and fan (0, 0.475)
    ///   block z -0.36 .. 0.30     timing chain z 0.3125    belts z 0.432 / 0.446 / 0.460    fan z 0.52    radiator z 0.70
    /// Each bank has its own axes (see Bank): y = up along the cylinders, x = across, both from the crankshaft.
    /// </summary>
    internal partial class Hood
    {
        static int making;                 // the kind of engine being built (whole, or one of its loose parts): Parts.Four, Parts.Diesel...
        static bool v8 { get { return making == Parts.Eight || making == Parts.Modern; } }
        /// <summary>Engines of the mod's own vehicles (the V8, the snowmobile's, the inline six): in real width, with simpler edges.</summary>
        static bool light { get { return making >= Parts.Eight; } }

        /// <summary>The bay of one car: what is around the V8 is built to fit it. Its numbers are told in a space of their own ('at' and 'scale' say
        /// where it is in the car): what is bolted to the car stays on its walls whatever the size of the engine.</summary>
        internal sealed class V8Place
        {
            public Vector3 at; public float scale = 1f;
            public bool frontPanel;        // the panel behind the grille with the hood's latch is ours; if not, the car's model has one and only the latch is
            public float frontWall;        // the back of that panel: the radiator never gets past it
            public float frontZ, hornZ;    // battery and washer tank in the front corners; the horns (0: none)
            public float batteryX = 0.560f, tankX = -0.560f;
            public Vector2 hotLine = new Vector2(0.545f, 0.450f);   // where the A/C's thin line goes through the radiator's panel
            public float radiator = 0.429f; // the widest radiator that fits (half of it, with its tanks)
            public float barWidth;         // over the radiator, from fender to fender (0: the radiator is held by the car's own front panel)
            public float panelFrom = 0.434f, panelTo = 0.774f; // the panels at the radiator's sides, that end against the inner fenders
            public float ledge = 1.070f;   // where the ledge of the car's own front panel is, that carries the latch, the stops and the straps
            public float lip;              // the car's own front panel is this much higher: so are the latch and the hood's rubber stops
            public float brakeX = -0.480f, braceY = 0.730f;    // on the firewall: the brake booster, where the braces leave its middle
            public Vector2 f0, f1, f2;     // section of the inner fender (right side; x, y): its top edge, its fold, its foot
            public float wide;             // how much further out than in a car the inner fenders stand: pipes and cables go along them
            public Vector2 bolt, brace;    // on it: its bolts, the end of the brace that comes from the middle of the firewall
            // the bay of the inline six (HoodSix.cs) uses the first ones and these: how high the battery stands; which way the steering column goes on from
            // the firewall (at brakeX, braceY) and how far, to its box
            public float batteryY, columnLength;
            public Vector3 column;
        }
        static V8Place vp;
        static Vector3 vo; static float vs = 1f;   // the bay's space in the engine's: p is at vo + vs * p
        static Transform vBay;                     // what is bolted to the car hangs from here

        /// <summary>The bay's space for an engine of size 'k' that stands at 'at' (in the car).</summary>
        static void V8Space(V8Place p, Vector3 at, float k) { vp = p; vs = p.scale / k; vo = (p.at - at) * (1f / k); }
        /// <summary>A place of the bay, in engine space.</summary>
        static Vector3 By(float x, float y, float z) { return new Vector3(vo.x + vs * x, vo.y + vs * y, vo.z + vs * z); }
        static Vector3 By(Vector3 p) { return By(p.x, p.y, p.z); }
        /// <summary>Across the bay: what runs along the inner fenders of a car runs along those of this one.</summary>
        static float Fx(float x) { return vp.wide == 0f ? x : x + Mathf.Sign(x) * vp.wide * Mathf.Clamp01((Mathf.Abs(x) - 0.450f) / 0.150f); }
        /// <summary>Half way between a place of the engine and the same one of the bay.</summary>
        static Vector3 Half(float x, float y, float z) { return (new Vector3(x, y, z) + By(x, y, z)) * 0.5f; }
        /// <summary>The face of the firewall, in engine space.</summary>
        static float WallAt { get { return vo.z - 0.700f * vs; } }
        /// <summary>A place behind the heads, told for a firewall at -0.70: all of it closer together when the real one is nearer.</summary>
        static Vector3 Back(float x, float y, float z) { return new Vector3(x, y, z < -0.30f ? -0.30f + (z + 0.30f) * (-0.30f - WallAt) / 0.40f : z); }
        /// <summary>Half the radiator with its tanks, and how far forward it stands.</summary>
        static float RadHalf { get { return Mathf.Min(0.429f, vp.radiator * vs); } }
        static float RadZ { get { return Mathf.Min(0.700f, vo.z + vp.frontWall * vs - 0.120f); } }

        const float S45 = 0.70710678f;
        static readonly Vector2 VCrank = new Vector2(0f, 0.20f), VCam = new Vector2(0f, 0.354f), VPump = new Vector2(0f, 0.475f);
        static readonly Vector2 VAlt = new Vector2(-0.465f, 0.435f), VAc = new Vector2(0.43f, 0.45f), VSteer = new Vector2(-0.30f, 0.225f);
        static readonly Vector3 VDist = new Vector3(0.06f, 0.545f, 0.265f);        // under the distributor cap
        const float VChainZ = 0.3125f, VMid = -0.03f;
        const float PlugAcross = 0.083f, PlugUp = 0.369f, PlugLean = 25f;          // the spark plugs' seats, in the bank's axes, and how far they lean out

        // paint
        static readonly Color vPaint = new Color(0.070f, 0.135f, 0.275f), vBlueCover = new Color(0.085f, 0.170f, 0.350f), vBlueLight = new Color(0.120f, 0.215f, 0.410f);
        /// <summary>What block, pump and bell housing are painted: blue on the old V8, bare dark iron on the injected one.</summary>
        static Color vBlue { get { return efi ? eIron : vPaint; } }
        static readonly Color chrome = new Color(0.68f, 0.69f, 0.71f), gloss = new Color(0.064f, 0.064f, 0.070f), gold = new Color(0.72f, 0.53f, 0.16f), zinc = new Color(0.52f, 0.47f, 0.34f);
        static readonly Color sheetV = new Color(0.135f, 0.130f, 0.126f), sheetV2 = new Color(0.180f, 0.174f, 0.168f);

        /// <summary>Cylinder i of a bank (0 = rearmost); the right bank sits a little further forward (the rods share the crank pins).</summary>
        static float Vz(int i, float side) { return -0.255f + 0.15f * i + side * 0.010f; }
        /// <summary>Lines between and around the cylinders, 0..4.</summary>
        static float Vs(int j, float side) { return -0.33f + 0.15f * j + side * 0.010f; }
        /// <summary>A place given in the bank's axes ('up' from the crankshaft, 'across' outward), in engine space.</summary>
        static Vector3 Vp(float side, float across, float up, float z) { return new Vector3(side * S45 * (up + across), VCrank.y + S45 * (up - across), z); }

        /// <summary>A group with the bank's axes: y along the cylinders, x across. Outward is +x on the right bank and -x on the left one.</summary>
        static Transform Bank(Transform t, float side, string name)
        {
            var b = new GameObject(name).transform;
            b.SetParent(t, false);
            b.localPosition = new Vector3(VCrank.x, VCrank.y, 0f);
            b.localRotation = Quaternion.Euler(0f, 0f, -45f * side);
            return b;
        }

        // ------------------------------------------------------------------ more shapes

        static GameObject StudQ(Transform parent, string name, Vector3 pos, float diam, float length, Quaternion rot, Color c)
        {
            Vector3 dir = rot * Vector3.up;
            GameObject o = ObjMesh(parent, name, Geo.Prism(6, diam * 0.5f, length * 0.78f, diam * 0.07f), pos + dir * (length * 0.11f), rot, c);
            ObjMesh(parent, name + "Arandela", Geo.Prism(Sides(20), diam * 0.56f, length * 0.22f, 0.0004f), pos - dir * (length * 0.39f), rot, new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f));
            return o;
        }

        static GameObject RevQ(Transform parent, string name, Vector2[] profile, int sides, Vector3 pos, Quaternion rot, Color c)
        {
            return ObjMeshRaw(parent, name, Geo.Revolution(profile, Sides(sides), true, false, null), pos, rot, c);
        }

        /// <summary>Round bar between two points, of any diameter.</summary>
        static GameObject Rod(Transform parent, string name, Vector3 a, Vector3 b, float diam, Color c)
        {
            Vector3 d = b - a;
            return ObjMeshRaw(parent, name, Geo.Prism(Sides(18), diam * 0.5f, d.magnitude, diam * 0.05f), (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), c);
        }

        /// <summary>Box between two points: 'width' sideways, 'height' upwards.</summary>
        static GameObject Beam(Transform parent, string name, Vector3 a, Vector3 b, float width, float height, Color c)
        {
            Vector3 d = b - a;
            float r = Mathf.Min(0.008f, Mathf.Min(width, height) * 0.35f);
            return ObjMeshRaw(parent, name, Geo.Box(new Vector3(width, height, d.magnitude), r, 2), (a + b) * 0.5f, Quaternion.LookRotation(d, Vector3.up), c);
        }

        /// <summary>The outline around two circles (a chain case, a timing cover), seen from 'o'.</summary>
        static Vector2[] HullOutline(Vector2 a, float ra, Vector2 b, float rb, Vector2 o, int n)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float w = i * Mathf.PI * 2f / n, dx = Mathf.Cos(w), dy = Mathf.Sin(w), best = 0.01f;
                // the furthest of a chain of circles between the two, along the ray from 'o'
                for (int k = 0; k <= 24; k++)
                {
                    float f = k / 24f, r = Mathf.Lerp(ra, rb, f);
                    Vector2 c = Vector2.Lerp(a, b, f) - o;
                    float m = c.x * dx + c.y * dy, q = r * r - (c.x * c.x + c.y * c.y - m * m);
                    if (q >= 0f) best = Mathf.Max(best, m + Mathf.Sqrt(q));
                }
                p[i] = new Vector2(dx, dy) * best;
            }
            return p;
        }

        /// <summary>A cast cover: front plate and a wall all around, open behind. The outline is star shaped around the origin; z from 0 (open) to 'depth'.</summary>
        static Mesh CoverMesh(Vector2[] o, float depth, float thick, string key)
        {
            Mesh m;
            if (Geo.Cached(key, out m)) return m;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var tr = new List<int>();
            int n = o.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % n], ia = a * (1f - thick / a.magnitude), ib = b * (1f - thick / b.magnitude);
                Vector3 nn = new Vector3(b.y - a.y, -(b.x - a.x), 0f).normalized;
                Quad(v, nr, tr, new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), new Vector3(b.x, b.y, depth), new Vector3(a.x, a.y, depth), nn);
                Quad(v, nr, tr, new Vector3(ia.x, ia.y, 0f), new Vector3(ib.x, ib.y, 0f), new Vector3(ib.x, ib.y, depth - thick), new Vector3(ia.x, ia.y, depth - thick), -nn);
                Quad(v, nr, tr, new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), new Vector3(ib.x, ib.y, 0f), new Vector3(ia.x, ia.y, 0f), Vector3.back);
            }
            for (int f = 0; f < 2; f++)
            {
                float z = f == 0 ? depth : depth - thick;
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

        /// <summary>A flat plate with a round hole around the origin: from the circle of radius 'r' to the rectangle x0..x1, y0..y1 (or to 'rim' outside the circle, where the rectangle is nearer).</summary>
        static Mesh PlateHole(float x0, float x1, float y0, float y1, float r, float rim, float thick, string key)
        {
            Mesh m;
            if (Geo.Cached(key, out m)) return m;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var tr = new List<int>();
            var w = new List<float>();
            for (int i = 0; i < 64; i++) w.Add(i * Mathf.PI * 2f / 64f);
            foreach (Vector2 q in new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) }) { float a = Mathf.Atan2(q.y, q.x); w.Add(a < 0f ? a + Mathf.PI * 2f : a); }
            w.Sort();
            float h = thick * 0.5f;
            Func<float, Vector2> outer = a =>
            {
                float c = Mathf.Cos(a), s = Mathf.Sin(a), t = 1e9f;
                if (c > 1e-5f) t = Mathf.Min(t, x1 / c); else if (c < -1e-5f) t = Mathf.Min(t, x0 / c);
                if (s > 1e-5f) t = Mathf.Min(t, y1 / s); else if (s < -1e-5f) t = Mathf.Min(t, y0 / s);
                return new Vector2(c, s) * Mathf.Max(t, r + rim);
            };
            for (int i = 0; i < w.Count; i++)
            {
                float a = w[i], b = i + 1 < w.Count ? w[i + 1] : w[0] + Mathf.PI * 2f;
                if (b - a < 1e-4f) continue;
                Vector2 ia = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, ib = new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r, oa = outer(a), ob = outer(b);
                Quad(v, nr, tr, new Vector3(ia.x, ia.y, h), new Vector3(oa.x, oa.y, h), new Vector3(ob.x, ob.y, h), new Vector3(ib.x, ib.y, h), Vector3.forward);
                Quad(v, nr, tr, new Vector3(ia.x, ia.y, -h), new Vector3(oa.x, oa.y, -h), new Vector3(ob.x, ob.y, -h), new Vector3(ib.x, ib.y, -h), Vector3.back);
                Vector2 e = ob - oa; Vector3 nn = new Vector3(e.y, -e.x, 0f).normalized;
                Quad(v, nr, tr, new Vector3(oa.x, oa.y, -h), new Vector3(ob.x, ob.y, -h), new Vector3(ob.x, ob.y, h), new Vector3(oa.x, oa.y, h), nn);
            }
            m = Geo.FromLists(v, nr, tr, key);
            Geo.Keep(key, m);
            return m;
        }

        /// <summary>Part of a ring around the origin, from angle 'from' to 'to' (degrees), z from 0 to 'depth'.</summary>
        static Mesh ArcBand(float r0, float r1, float depth, float from, float to, string key)
        {
            Mesh m;
            if (Geo.Cached(key, out m)) return m;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var tr = new List<int>();
            int n = Mathf.CeilToInt((to - from) / 6f);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1) / (float)n) * Mathf.Deg2Rad;
                Vector3 da = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), db = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f), up = new Vector3(0f, 0f, depth), mid = (da + db).normalized;
                Quad(v, nr, tr, da * r1, db * r1, db * r1 + up, da * r1 + up, mid);
                Quad(v, nr, tr, da * r0, db * r0, db * r0 + up, da * r0 + up, -mid);
                Quad(v, nr, tr, da * r0 + up, db * r0 + up, db * r1 + up, da * r1 + up, Vector3.forward);
                Quad(v, nr, tr, da * r0, db * r0, db * r1, da * r1, Vector3.back);
                if (i == 0) Quad(v, nr, tr, da * r0, da * r1, da * r1 + up, da * r0 + up, new Vector3(da.y, -da.x, 0f));
                if (i == n - 1) Quad(v, nr, tr, db * r0, db * r1, db * r1 + up, db * r0 + up, new Vector3(-db.y, db.x, 0f));
            }
            m = Geo.FromLists(v, nr, tr, key);
            Geo.Keep(key, m);
            return m;
        }

        /// <summary>Points every 'step' metres along the curve a tube takes through 'pts', with the direction at each one.</summary>
        static List<KeyValuePair<Vector3, Vector3>> Along(Vector3[] pts, float step, float from, float to)
        {
            var r = new List<Vector3>();
            int n = pts.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, n - 1)];
                for (int s = 0; s < 16; s++)
                {
                    float t = s / 16f, t2 = t * t, t3 = t2 * t;
                    r.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            r.Add(pts[n - 1]);
            float total = 0f;
            for (int i = 1; i < r.Count; i++) total += (r[i] - r[i - 1]).magnitude;
            var l = new List<KeyValuePair<Vector3, Vector3>>();
            float at = 0f, next = from;
            for (int i = 1; i < r.Count; i++)
            {
                Vector3 d = r[i] - r[i - 1];
                float len = d.magnitude;
                while (len > 1e-6f && next <= at + len)
                {
                    if (next > total - to) return l;
                    l.Add(new KeyValuePair<Vector3, Vector3>(r[i - 1] + d * ((next - at) / len), d / len));
                    next += step;
                }
                at += len;
            }
            return l;
        }

        /// <summary>A thick rubber hose with rings all along (the flexible radiator hose of the time) and a clamp at each end.</summary>
        static void RingHose(Transform parent, string name, string clamp, Vector3[] pts, float radius, float step)
        {
            TubeO(parent, name, pts, radius, rubber);
            Color ring = new Color(0.075f, 0.075f, 0.080f);
            foreach (var p in Along(pts, step, 0.045f, 0.045f))
                ObjMesh(parent, name, Geo.Torus(radius, 0.0032f, Sides(18), 5), p.Key, Quaternion.FromToRotation(Vector3.up, p.Value), ring);
            var ends = Along(pts, 1000f, 0.018f, 0f);
            Vector3 dl = (pts[pts.Length - 1] - pts[pts.Length - 2]).normalized;
            if (ends.Count > 0) ObjMesh(parent, clamp, Geo.Torus(radius * 1.03f, 0.0040f, Sides(24), 6), ends[0].Key, Quaternion.FromToRotation(Vector3.up, ends[0].Value), silver);
            ObjMesh(parent, clamp, Geo.Torus(radius * 1.03f, 0.0040f, Sides(24), 6), pts[pts.Length - 1] - dl * 0.018f, Quaternion.FromToRotation(Vector3.up, dl), silver);
        }

        /// <summary>A pulley with V grooves: 'n' of them from z 'back' on, each 0.014 wide.</summary>
        static GameObject VPulley(Transform parent, string name, Vector2 c, float back, float r, int n, Color col)
        {
            var p = new List<Vector2> { new Vector2(0f, 0f), new Vector2(r, 0f) };
            for (int i = 0; i < n; i++)
            {
                float z = 0.002f + i * 0.014f;
                p.Add(new Vector2(r, z)); p.Add(new Vector2(r - 0.012f, z + 0.005f)); p.Add(new Vector2(r - 0.012f, z + 0.007f)); p.Add(new Vector2(r, z + 0.012f));
            }
            float end = 0.002f + n * 0.014f;
            p.Add(new Vector2(r, end)); p.Add(new Vector2(r - 0.014f, end)); p.Add(new Vector2(r - 0.018f, end - 0.006f)); p.Add(new Vector2(0f, end - 0.006f));
            return ObjMeshRaw(parent, name, Geo.Revolution(p.ToArray(), Sides(36), false, false, null), new Vector3(c.x, c.y, back), RotAxis('z'), col);
        }

        // ------------------------------------------------------------------ what stays on the engine

        static void V8Locked(Transform g)
        {
            // oil pan: deep behind, shallow in front, with its flange and bolts
            RCube(g, "Carter", new Vector3(0f, 0.076f, -0.13f), new Vector3(0.25f, 0.088f, 0.40f), gloss);
            RCube(g, "Carter", new Vector3(0f, 0.099f, 0.17f), new Vector3(0.24f, 0.042f, 0.24f), gloss);
            RCube(g, "BridaCarter", new Vector3(0f, 0.121f, VMid), new Vector3(0.345f, 0.012f, 0.655f), gloss);
            Cyl(g, "TaponCarter", new Vector3(0f, 0.031f, -0.20f), 0.034f, 0.012f, 'y', silver);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 7; i++) Stud(g, "PernoCarter", new Vector3(s * 0.163f, 0.131f, -0.32f + i * 0.097f), 0.016f, 0.010f, 'y', silver);

            // block: crankcase and the two banks at 90 degrees, with casting ribs, core plugs and the decks the heads sit on
            RCube(g, "Bloque", new Vector3(0f, 0.192f, VMid), new Vector3(0.31f, 0.135f, 0.66f), vBlue);
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(g, s, "BancoBloque");
                float z = VMid + s * 0.010f;
                RCube(b, "Banco", new Vector3(0f, 0.160f, z), new Vector3(0.21f, 0.208f, 0.64f), vBlue);
                RCube(b, "Cubierta", new Vector3(0f, 0.2648f, z), new Vector3(0.205f, 0.0024f, 0.635f), iron);
                for (int j = 0; j <= 4; j++) RCube(b, "NervioBloque", new Vector3(s * 0.107f, 0.175f, Mathf.Clamp(Vs(j, s), -0.325f, 0.265f)), new Vector3(0.012f, 0.16f, 0.020f), vBlue);
                for (int i = 0; i < 4; i++) Cyl(b, "TaponAgua", new Vector3(s * 0.106f, 0.205f, Vz(i, s)), 0.046f, 0.010f, 'x', rust2);
                RCube(g, "Falda", new Vector3(s * 0.150f, 0.215f, VMid), new Vector3(0.05f, 0.05f, 0.64f), vBlue);
            }
            // the valley between the banks: the lifters' tin, seen when the heads and the manifold are off
            RCube(g, "ChapaValle", new Vector3(0f, 0.396f, VMid), new Vector3(0.175f, 0.024f, 0.62f), new Color(0.13f, 0.13f, 0.14f));
            for (int i = 0; i < 5; i++) RCube(g, "NervioValle", new Vector3(0f, 0.410f, -0.27f + i * 0.12f), new Vector3(0.14f, 0.008f, 0.016f), new Color(0.13f, 0.13f, 0.14f));
            for (int i = 0; i < 8; i++)
                foreach (float s in new[] { -1f, 1f })
                    Rod(g, "Empujador", Vp(s, -0.070f, 0.150f, -0.295f + i * 0.075f), Vp(s, -0.062f, 0.262f, -0.295f + i * 0.075f), 0.009f, steel);

            // front face, camshaft end, crank sprocket: what the timing cover hides
            RCube(g, "FrenteBloque", new Vector3(0f, 0.265f, 0.296f), new Vector3(0.236f, 0.300f, 0.012f), vBlue);
            Cyl(g, "PlacaLevas", new Vector3(VCam.x, VCam.y, 0.3035f), 0.080f, 0.005f, 'z', iron);
            Cyl(g, "PuntaLevas", new Vector3(VCam.x, VCam.y, 0.3125f), 0.030f, 0.020f, 'z', steel);
            ObjMesh(g, "PinonCiguenal", Sprocket(0.029f, 14, 0.018f), new Vector3(VCrank.x, VCrank.y, VChainZ), Quaternion.identity, steel);
            Cyl(g, "CuboCiguenal", new Vector3(VCrank.x, VCrank.y, 0.330f), 0.044f, 0.050f, 'z', steelDark);
            foreach (Vector2 p in V8CoverBolts) Cyl(g, "BujeTapaDist", new Vector3(p.x, p.y, 0.3065f), 0.018f, 0.013f, 'z', vBlue);

            // the crankshaft's nose and the hole of the pulley's bolt: what is left once the timing cover came off with the pulley (V8CrankPulley)
            Cyl(g, "PuntaCiguenal", new Vector3(VCrank.x, VCrank.y, 0.3700f), 0.034f, 0.040f, 'z', steel);
            Cyl(g, "RoscaCiguenal", new Vector3(VCrank.x, VCrank.y, 0.3903f), 0.018f, 0.002f, 'z', black);

            // water pump: body, its two feet on the block, pulley (the fan's clutch comes off with the fan)
            Rev(g, "BombaAgua", Profile(0f, 0f, 0.058f, 0f, 0.062f, 0.006f, 0.062f, 0.032f, 0.050f, 0.044f, 0.028f, 0.052f, 0.026f, 0.086f, 0f, 0.086f), 32, new Vector3(VPump.x, VPump.y, 0.337f), 'z', vBlue);
            foreach (float s in new[] { -1f, 1f })
            {
                TubeO(g, "PieBomba", new[] { new Vector3(s * 0.040f, 0.458f, 0.356f), new Vector3(s * 0.088f, 0.424f, 0.350f), new Vector3(s * 0.128f, 0.402f, 0.330f), new Vector3(s * 0.138f, 0.392f, 0.298f) }, 0.024f, vBlue);
                RCube(g, "BridaBomba", new Vector3(s * 0.138f, 0.392f, 0.302f), new Vector3(0.070f, 0.070f, 0.012f), vBlue).transform.localRotation = Quaternion.Euler(0f, 0f, -45f * s);
                Stud(g, "PernoBomba", new Vector3(s * 0.166f, 0.392f, 0.312f), 0.017f, 0.012f, 'z', silver);
                Stud(g, "PernoBomba", new Vector3(s * 0.138f, 0.364f, 0.312f), 0.017f, 0.012f, 'z', silver);
            }
            for (int i = 0; i < 5; i++) { float a = (90f + i * 72f) * Mathf.Deg2Rad; Stud(g, "PernoBomba", new Vector3(VPump.x + Mathf.Cos(a) * 0.052f, VPump.y + Mathf.Sin(a) * 0.052f, 0.374f), 0.013f, 0.008f, 'z', silver); }
            if (efi) EfiLocked(g);
            else
            {
            VPulley(g, "PoleaAgua", VPump, 0.4235f, 0.060f, 2, gloss);

            // distributor housing (driven by the camshaft: it stays with the block) and its vacuum advance
            Cyl(g, "CuerpoDistribuidor", new Vector3(VDist.x, 0.462f, VDist.z), 0.042f, 0.130f, 'y', alum);
            Rev(g, "CuerpoDistribuidor", Profile(0f, 0f, 0.030f, 0f, 0.044f, 0.010f, 0.044f, 0.030f, 0f, 0.030f), 28, new Vector3(VDist.x, VDist.y - 0.030f, VDist.z), 'y', alum);
            Rev(g, "CapsulaVacio", Profile(0f, 0f, 0.022f, 0f, 0.024f, 0.004f, 0.022f, 0.014f, 0.008f, 0.020f, 0f, 0.020f), 24, new Vector3(VDist.x + 0.012f, VDist.y - 0.014f, VDist.z + 0.050f), 'z', chrome);
            TubeO(g, "VacioDistribuidor", new[] { new Vector3(VDist.x + 0.012f, VDist.y - 0.014f, VDist.z + 0.072f), new Vector3(0.105f, 0.560f, 0.325f), new Vector3(0.118f, 0.585f, 0.150f), new Vector3(0.062f, 0.566f, 0.040f) }, 0.0035f, rubber);
            }

            // engine mounts, dipstick, fuel pump, oil filter, starter side
            foreach (float s in new[] { -1f, 1f })
            {
                RCube(g, "SoporteMotor", new Vector3(s * 0.195f, 0.175f, 0.10f), new Vector3(0.080f, 0.060f, 0.080f), iron);
                Cyl(g, "TacoMotor", new Vector3(s * 0.225f, 0.128f, 0.10f), 0.085f, 0.040f, 'y', rubber);
                RCube(g, "Travesano", new Vector3(s * 0.300f, 0.075f, 0.10f), new Vector3(0.340f, 0.060f, 0.110f), gloss);
            }
            TubeO(g, "TuboVarilla", new[] { new Vector3(0.150f, 0.150f, VMid), new Vector3(0.270f, 0.180f, VMid), new Vector3(0.385f, 0.300f, VMid), new Vector3(0.412f, 0.430f, VMid), new Vector3(0.418f, 0.520f, VMid) }, 0.0065f, silver);
            ObjMesh(g, "AroVarilla", Geo.Torus(0.013f, 0.0026f, 18, 6), new Vector3(0.418f, 0.540f, VMid), RotAxis('x'), new Color(0.85f, 0.68f, 0.12f));
            if (!efi) Rev(g, "BombaNafta", Profile(0f, 0f, 0.036f, 0f, 0.040f, 0.005f, 0.040f, 0.012f, 0.032f, 0.018f, 0.028f, 0.044f, 0.020f, 0.050f, 0f, 0.050f), 26, new Vector3(0.172f, 0.290f, 0.345f), 'y', zinc);
            if (!efi) RCube(g, "BridaNafta", new Vector3(0.140f, 0.300f, 0.318f), new Vector3(0.060f, 0.050f, 0.030f), vBlue);
            Vector3 of = new Vector3(0.62f, -0.72f, 0.31f).normalized;
            Rod(g, "BaseFiltroAceite", new Vector3(0.160f, 0.215f, 0.215f), new Vector3(0.160f, 0.215f, 0.215f) + of * 0.030f, 0.088f, alum);
            Rod(g, "FiltroAceite", new Vector3(0.160f, 0.215f, 0.215f) + of * 0.030f, new Vector3(0.160f, 0.215f, 0.215f) + of * 0.140f, 0.082f, new Color(0.72f, 0.70f, 0.64f));
            Rod(g, "BandaFiltro", new Vector3(0.160f, 0.215f, 0.215f) + of * 0.070f, new Vector3(0.160f, 0.215f, 0.215f) + of * 0.096f, 0.0835f, new Color(0.10f, 0.20f, 0.46f));

            // converter housing behind
            Rev(g, "BridaTrasera", Profile(0f, 0f, 0.196f, 0f, 0.196f, 0.022f, 0f, 0.022f), 44, new Vector3(0f, 0.235f, -0.384f), 'z', vBlue);
            Cyl(g, "BocaArranque", new Vector3(0.222f, 0.142f, -0.358f), 0.112f, 0.062f, 'z', alum);
            RCube(g, "BocaArranque", new Vector3(0.160f, 0.165f, -0.364f), new Vector3(0.130f, 0.100f, 0.040f), alum);
            for (int i = 0; i < 9; i++) { float a = (i * 40f + 10f) * Mathf.Deg2Rad; Stud(g, "PernoCampana", new Vector3(Mathf.Cos(a) * 0.183f, 0.235f + Mathf.Sin(a) * 0.183f, -0.358f), 0.018f, 0.012f, 'z', silver); }
            // the bell housing and, under the cabin, the gearbox; the steering box on the left with its shaft and its arm
            // (they end at the firewall: with a big engine close to it, the bell housing is what goes under the cabin)
            float hl = Mathf.Clamp(-0.384f - WallAt, 0.050f, 0.210f), hs = hl / 0.210f, gl = -0.384f - hl - WallAt;
            RevQ(g, "Campana", Profile(0f, 0f, 0.196f, 0f, 0.196f, 0.014f * hs, 0.186f, 0.024f * hs, 0.128f, 0.180f * hs, 0.112f, hl, 0f, hl), 40, new Vector3(0f, 0.235f, -0.384f), Quaternion.Euler(-90f, 0f, 0f), alum);
            if (gl > 0.020f) RevQ(g, "CajaCambios", Profile(0f, 0f, 0.105f, 0f, 0.105f, gl, 0f, gl), 32, new Vector3(0f, 0.235f, -0.384f - hl), Quaternion.Euler(-90f, 0f, 0f), iron);
            RCube(vBay, "CajaDireccion", new Vector3(-0.575f, 0.120f, 0.020f), new Vector3(0.090f, 0.110f, 0.170f), iron);
            Cyl(vBay, "CajaDireccion", new Vector3(-0.575f, 0.183f, 0.040f), 0.074f, 0.024f, 'y', alum);
            Rod(vBay, "EjeVolante", new Vector3(-0.570f, 0.145f, -0.060f), new Vector3(-0.500f, 0.300f, -0.700f), 0.022f, steelDark);
            Rod(vBay, "BrazoDireccion", new Vector3(-0.570f, 0.066f, 0.050f), new Vector3(-0.480f, 0.052f, 0.130f), 0.026f, steelDark);
            // power steering pump on the lower left with its reservoir and cap, and its pulley
            Cyl(g, "BombaDireccion", new Vector3(VSteer.x, VSteer.y, 0.375f), 0.094f, 0.075f, 'z', gloss);
            RCube(g, "TanqueDireccion", new Vector3(VSteer.x, VSteer.y + 0.050f, 0.372f), new Vector3(0.082f, 0.060f, 0.070f), gloss);
            Cyl(g, "TapaDireccion", new Vector3(VSteer.x - 0.010f, VSteer.y + 0.092f, 0.372f), 0.036f, 0.026f, 'y', gloss);
            Cyl(g, "EjeDireccion", new Vector3(VSteer.x, VSteer.y, 0.430f), 0.024f, 0.050f, 'z', steel);
            if (!efi) VPulley(g, "PoleaDireccion", VSteer, 0.4515f, 0.052f, 1, gloss);
            Bar(g, "SoporteDireccion", new Vector2(-0.150f, 0.270f), new Vector2(VSteer.x, VSteer.y), 0.330f, 0.050f, 0.012f, iron);
            TubeO(g, "MangueraDireccion", new[] { new Vector3(-0.340f, 0.225f, 0.360f), new Vector3(-0.430f, 0.250f, 0.340f), By(Fx(-0.560f), 0.220f, 0.240f), By(Fx(-0.590f), 0.140f, 0.060f) }, 0.010f, rubber);
            TubeO(g, "MangueraDireccion", new[] { new Vector3(-0.340f, 0.255f, 0.360f), new Vector3(-0.440f, 0.290f, 0.330f), By(Fx(-0.575f), 0.250f, 0.200f), By(Fx(-0.600f), 0.140f, 0.000f) }, 0.010f, rubber);

            // brackets of the alternator and of the A/C compressor, on the front of the block; the slotted arm with the bolt that keeps the belts tight
            Bar(g, "SoporteAlternadorV", new Vector2(-0.185f, 0.332f), new Vector2(VAlt.x - 0.030f, VAlt.y - 0.094f), 0.312f, 0.046f, 0.014f, iron);
            if (!efi)
            {
                Bar(g, "BrazoTensorAcc", new Vector2(-0.150f, 0.505f), new Vector2(-0.398f, 0.530f), 0.3925f, 0.026f, 0.007f, steelDark);
                Rod(g, "SeparadorTensor", new Vector3(-0.150f, 0.470f, 0.310f), new Vector3(-0.150f, 0.505f, 0.390f), 0.022f, iron);
                Bolt(g, "TornilloTensorAcc", new Vector3(-0.398f, 0.530f, 0.3965f), 0.018f, 'z', silver, 0.024f);
            }
            Bar(g, "SoporteCompresor", new Vector2(0.185f, 0.345f), new Vector2(0.352f, 0.430f), 0.312f, 0.060f, 0.016f, iron);
            RCube(g, "SoporteCompresor", new Vector3(0.352f, 0.450f, 0.353f), new Vector3(0.044f, 0.135f, 0.078f), iron);

            // wiring along the engine, oil sender, earth strap
            Cyl(g, "SensorAceite", new Vector3(0.050f, 0.455f, -0.330f), 0.030f, 0.050f, 'y', chrome);
            TubeO(g, "MazoCables", new[] { new Vector3(-0.520f, 0.480f, 0.215f), By(Fx(-0.585f), 0.445f, 0.110f), By(Fx(-0.590f), 0.420f, -0.250f), By(Fx(-0.545f), 0.372f, -0.500f), By(-0.420f, 0.360f, -0.620f), By(-0.330f, 0.372f, -0.692f) }, 0.011f, rubber);
            TubeO(g, "TrenzaMasa", new[] { Back(0.200f, 0.300f, -0.340f), Back(0.205f, 0.255f, -0.520f), By(0.200f, 0.270f, -0.692f) }, 0.006f, new Color(0.30f, 0.30f, 0.31f));
        }

        // ------------------------------------------------------------------ the bay around it

        /// <summary>The sloping inner fender of one side, with its bolts.</summary>
        static void InnerFender(Transform c, float s)
        {
            Vector2 rise = (vp.f0 - vp.f1).normalized;                       // up along the upper part of the right one
            float lean = Mathf.Atan2(rise.y, rise.x) * Mathf.Rad2Deg;
            Vector3 p0 = new Vector3(s * vp.f0.x, vp.f0.y, 0.020f), p1 = new Vector3(s * vp.f1.x, vp.f1.y, 0.020f), p2 = new Vector3(s * vp.f2.x, vp.f2.y, 0.020f);
            foreach (var e in new[] { new[] { p0, p1 }, new[] { p1, p2 } })
            {
                Vector3 d = e[1] - e[0];
                ObjMeshRaw(c, "GuardabarroInterior", Geo.Box(new Vector3(0.010f, d.magnitude + 0.004f, 1.360f), 0.003f, 1), (e[0] + e[1]) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), sheetV);
            }
            for (int i = 0; i < 4; i++) StudQ(c, "TornilloPanel", new Vector3(s * vp.bolt.x, vp.bolt.y, -0.480f + i * 0.330f), 0.018f, 0.010f, Quaternion.Euler(0f, 0f, lean * s), silver);
        }

        static void V8Bay(Transform g)
        {
            Transform c = vBay;                                             // what is bolted to the car, in the bay's own measures
            Vector2 rise = (vp.f0 - vp.f1).normalized;                       // up along the upper part of the right inner fender
            float lean = Mathf.Atan2(rise.y, rise.x) * Mathf.Rad2Deg;
            // radiator with side tanks, its cap, the shroud with the ring around the fan, the A/C condenser in front of it: they go with the engine
            // (its size and its fan), as wide and as far forward as the bay lets them
            float rw = RadHalf, rc = rw - 0.049f, rt = rw - 0.027f, rz = RadZ, rd = rz - 0.700f;
            Cube(g, "Radiador", new Vector3(0f, 0.390f, rz), new Vector3(rc * 2f, 0.500f, 0.060f), new Color(0.09f, 0.09f, 0.10f));
            int fins = Mathf.FloorToInt((rc - 0.018f) / 0.040f);
            for (int i = -fins; i <= fins; i++) Cube(g, "AletaRadiador", new Vector3(i * 0.040f, 0.390f, rz + 0.033f), new Vector3(0.008f, 0.480f, 0.006f), new Color(0.20f, 0.20f, 0.21f));
            foreach (float s in new[] { -1f, 1f }) RCube(g, "TanqueRadiador", new Vector3(s * rt, 0.390f, rz), new Vector3(0.054f, 0.540f, 0.080f), gloss);
            Cyl(g, "CuelloRadiador", new Vector3(rt, 0.668f, rz), 0.040f, 0.030f, 'y', gloss);
            Rev(g, "TaponRadiador", Profile(0f, 0f, 0.033f, 0f, 0.036f, 0.004f, 0.036f, 0.010f, 0.024f, 0.015f, 0.022f, 0.022f, 0f, 0.022f), 24, new Vector3(rt, 0.680f, rz), 'y', chrome);
            bool bar = vp.barWidth > 0f;
            if (bar) TubeO(g, "DerrameRadiador", new[] { new Vector3(rt, 0.672f, rz - 0.020f), new Vector3(rt + 0.048f, 0.660f, rz - 0.045f), new Vector3(rt + 0.063f, 0.450f, rz - 0.035f), new Vector3(rt + 0.063f, 0.100f, rz - 0.030f) }, 0.006f, rubber);
            else TubeO(g, "DerrameRadiador", new[] { new Vector3(rt, 0.672f, rz - 0.020f), new Vector3(rt + 0.018f, 0.664f, rz - 0.050f), new Vector3(rt + 0.024f, 0.450f, rz - 0.052f), new Vector3(rt + 0.024f, 0.100f, rz - 0.052f) }, 0.006f, rubber);       // behind its tank: the battery stands beside it
            float px = rc - 0.020f, ring = 0.150f + rd;
            ObjMesh(g, "ChapaVentilador", PlateHole(-px, px, 0.130f - VPump.y, 0.655f - VPump.y, 0.236f, 0.004f, 0.006f, "v8chapaVentilador" + Mathf.RoundToInt(px * 1000f)), new Vector3(VPump.x, VPump.y, rz - 0.045f), Quaternion.identity, gloss);
            if (ring > 0.020f) ObjMesh(g, "AroVentilador", ArcBand(0.234f, 0.243f, ring, 142f, 398f, "v8aroVentilador" + Mathf.RoundToInt(ring * 1000f)), new Vector3(VPump.x, VPump.y, 0.508f), Quaternion.identity, gloss);
            ObjMesh(g, "LabioAroVentilador", ArcBand(0.234f, 0.250f, 0.006f, 142f, 398f, "v8labioVentilador"), new Vector3(VPump.x, VPump.y, 0.503f), Quaternion.identity, gloss);
            Cube(g, "Condensador", new Vector3(0f, 0.360f, rz + 0.100f), new Vector3(rc * 2f - 0.020f, 0.440f, 0.030f), new Color(0.07f, 0.07f, 0.075f));
            for (int i = 0; i < 11; i++) Cube(g, "TuboCondensador", new Vector3(0f, 0.170f + i * 0.038f, rz + 0.117f), new Vector3(rc * 2f - 0.010f, 0.007f, 0.006f), new Color(0.17f, 0.17f, 0.18f));
            // lower hose, behind the belts and under them to the right tank
            RingHose(g, "MangueraInferior", "AbrazaderaMangueraInf", new[] { new Vector3(0.052f, 0.497f, 0.378f), new Vector3(0.140f, 0.500f, 0.386f), new Vector3(0.238f, 0.440f, 0.386f), new Vector3(0.286f, 0.300f, 0.386f), new Vector3(0.302f, 0.170f, 0.440f), new Vector3(rt - 0.032f, 0.140f, rz - 0.110f), new Vector3(rt, 0.170f, rz - 0.025f) }, 0.027f, 0.020f);

            // the wall that carries the radiator, its top bar with the two straps, and the panel behind the grille
            foreach (float s in new[] { -1f, 1f })
            {
                RCube(c, "PanelRadiador", new Vector3(s * (vp.panelFrom + vp.panelTo) * 0.5f, 0.352f, 0.705f), new Vector3(vp.panelTo - vp.panelFrom, 0.636f, 0.016f), sheetV);
                float xs = Mathf.Min(0.330f, rc - 0.050f);
                if (bar)
                {
                    RCube(c, "NervioPanel", new Vector3(s * 0.612f, 0.400f, 0.694f), new Vector3(0.280f, 0.020f, 0.010f), sheetV2);
                    RCube(c, "NervioPanel", new Vector3(s * 0.612f, 0.200f, 0.694f), new Vector3(0.280f, 0.020f, 0.010f), sheetV2);
                    RCube(g, "AgarreRadiador", new Vector3(s * xs, 0.690f, rz + 0.042f), new Vector3(0.036f, 0.012f, 0.190f), gloss);
                    RCube(g, "AgarreRadiador", new Vector3(s * xs, 0.630f, rz + 0.136f), new Vector3(0.036f, 0.130f, 0.010f), gloss);
                    Stud(g, "TornilloPanel", new Vector3(s * xs, 0.700f, rz - 0.010f), 0.020f, 0.010f, 'y', silver);
                }
                else
                {
                    // held by two straps from the ledge of the car's own front panel
                    Vector3 ledge = By(0f, 0.794f + vp.lip, vp.ledge), on = new Vector3(s * xs, 0.648f, rz - 0.020f);
                    ledge.x = on.x;
                    Vector3 way = (ledge - on).normalized;
                    Beam(g, "AgarreRadiador", on, ledge, 0.040f, 0.010f, gloss);
                    foreach (Vector3 q in new[] { on + way * 0.024f, ledge - way * 0.020f }) Stud(g, "TornilloPanel", q + new Vector3(0f, 0.009f, 0f), 0.020f, 0.010f, 'y', silver);
                }
                InnerFender(c, s);
                // the cowl braces: round bars from the middle of the firewall to the fenders
                Vector3 a = new Vector3(s * 0.130f, vp.braceY, -0.700f), b = new Vector3(s * vp.brace.x, vp.brace.y, 0.060f);
                Rod(c, "Tirante", a, b, 0.019f, gloss);
                RCube(c, "PlacaTirante", b + new Vector3(0f, -0.004f, 0f), new Vector3(0.060f, 0.008f, 0.050f), gloss);
                Stud(c, "TornilloTirante", b + new Vector3(0f, 0.012f, 0f), 0.022f, 0.012f, 'y', silver);
                RCube(c, "PlacaTirante", a + new Vector3(0f, -0.006f, 0.010f), new Vector3(0.050f, 0.040f, 0.010f), gloss);
                // rubber stops of the hood on the front panel
                foreach (float x in new[] { 0.300f, 0.540f })
                {
                    float foot = vp.frontPanel ? 0.655f : 0.755f + vp.lip, top = !vp.frontPanel ? 0.812f + vp.lip : x < 0.4f ? 0.738f : 0.708f, sz = vp.frontPanel ? 1.150f : vp.ledge - 0.002f;
                    Rod(c, "TopeCapot", new Vector3(s * x, foot, sz), new Vector3(s * x, top - 0.010f, sz), 0.012f, silver);
                    Cyl(c, "TopeCapot", new Vector3(s * x, top - 0.007f, sz), 0.026f, 0.014f, 'y', new Color(0.42f, 0.24f, 0.12f));
                }
            }
            if (bar) RCube(c, "BarraRadiador", new Vector3(0f, 0.680f, 0.700f), new Vector3(vp.barWidth, 0.014f, 0.090f), sheetV);
            if (vp.frontPanel)
            {
                RCube(c, "BarraFrente", new Vector3(0f, 0.660f, 1.150f), new Vector3(1.570f, 0.014f, 0.125f), sheetV);
                RCube(c, "NervioPanel", new Vector3(0f, 0.669f, 1.150f), new Vector3(1.240f, 0.008f, 0.024f), sheetV2);
                for (int i = 0; i < 6; i++) Stud(c, "TornilloPanel", new Vector3(-0.650f + i * 0.260f, 0.670f, 1.195f), 0.016f, 0.008f, 'y', silver);
                RCube(c, "Cerradura", new Vector3(0f, 0.650f, 1.090f), new Vector3(0.090f, 0.090f, 0.030f), zinc);
                RCube(c, "TrabaCapot", new Vector3(0f, 0.704f, 1.090f), new Vector3(0.050f, 0.024f, 0.014f), chrome);
                Rod(c, "SoporteCerradura", new Vector3(0f, 0.020f, 1.095f), new Vector3(0f, 0.610f, 1.095f), 0.030f, gloss);
            }
            else
            {
                RCube(c, "Cerradura", new Vector3(0f, 0.764f + vp.lip, vp.ledge - 0.008f), new Vector3(0.090f, 0.060f, 0.026f), zinc);
                RCube(c, "TrabaCapot", new Vector3(0f, 0.802f + vp.lip, vp.ledge - 0.008f), new Vector3(0.050f, 0.024f, 0.014f), chrome);
            }

            // washer tank (yellow, front left) with its cap, pump and hose; two horns
            float fz = vp.frontZ, wx = vp.tankX;
            if (efi) EfiAirBox(c);
            else
            {
            RCube(c, "DepositoLavaparabrisas", new Vector3(wx, 0.400f, fz), new Vector3(0.220f, 0.330f, 0.200f), new Color(0.78f, 0.47f, 0.05f));
            RCube(c, "CuelloLavaparabrisas", new Vector3(wx, 0.578f, fz), new Vector3(0.120f, 0.040f, 0.120f), new Color(0.78f, 0.47f, 0.05f));
            Cyl(c, "TaponLavaparabrisas", new Vector3(wx, 0.606f, fz), 0.066f, 0.020f, 'y', gloss);
            TubeO(c, "MangueraLava", new[] { new Vector3(wx + 0.060f, 0.560f, fz - 0.060f), new Vector3(wx + 0.090f, 0.640f, Mathf.Min(0.800f, fz - 0.100f)), new Vector3(Fx(-0.540f), 0.6500f, 0.700f), new Vector3(Fx(-0.690f), 0.630f, 0.340f), new Vector3(Fx(-0.660f), 0.640f, -0.400f), new Vector3(-0.300f, 0.690f, -0.690f) }, 0.005f, rubber);
            }
            if (vp.hornZ > 0f)
                foreach (float s in new[] { -1f, 1f })
                    Rev(c, "Bocina", Profile(0f, 0f, 0.030f, 0f, 0.034f, 0.030f, 0.018f, 0.036f, 0.020f, 0.080f, 0.050f, 0.130f, 0.046f, 0.130f, 0f, 0.085f), 28, new Vector3(s * 0.190f, 0.520f + s * 0.030f, vp.hornZ), 'z', gloss);

            // firewall: the pad, the brake booster with its master cylinder (driver's side), the heater box with the blower, the wiper motor
            RCube(c, "AislanteCentral", new Vector3(0f, 0.430f, -0.705f), new Vector3(1.300f, 0.560f, 0.014f), new Color(0.105f, 0.100f, 0.096f));
            Vector3 br = new Vector3(vp.brakeX, 0.520f, 0f);
            Rev(c, "ServoFreno", Profile(0f, 0f, 0.100f, 0f, 0.118f, 0.018f, 0.122f, 0.040f, 0.126f, 0.044f, 0.122f, 0.050f, 0.104f, 0.092f, 0.040f, 0.104f, 0f, 0.104f), 40, new Vector3(br.x, br.y, -0.698f), 'z', gloss);
            RCube(c, "CilindroMaestro", new Vector3(br.x, br.y + 0.008f, -0.515f), new Vector3(0.084f, 0.070f, 0.150f), efi ? eWhite : rust2);
            Cyl(c, "CilindroMaestro", new Vector3(br.x, br.y - 0.018f, -0.560f), 0.050f, 0.130f, 'z', efi ? eCast : rust2);
            RCube(c, "TapaMaestro", new Vector3(br.x, br.y + 0.049f, -0.515f), new Vector3(0.092f, 0.014f, 0.156f), efi ? ePlast : chrome);
            if (!efi) TubeO(c, "AlambreMaestro", new[] { new Vector3(br.x - 0.047f, br.y + 0.010f, -0.515f), new Vector3(br.x - 0.046f, br.y + 0.060f, -0.515f), new Vector3(br.x, br.y + 0.066f, -0.515f), new Vector3(br.x + 0.046f, br.y + 0.060f, -0.515f), new Vector3(br.x + 0.047f, br.y + 0.010f, -0.515f) }, 0.003f, chrome);
            TubeO(c, "FrenoLinea1", new[] { new Vector3(br.x + 0.042f, br.y - 0.010f, -0.490f), new Vector3(br.x + 0.080f, 0.470f, -0.470f), new Vector3(br.x + 0.060f, 0.380f, -0.530f), new Vector3(Fx(-0.560f), 0.300f, -0.560f), new Vector3(Fx(-0.625f), 0.200f, -0.300f) }, 0.004f, silver);
            TubeO(c, "FrenoLinea2", new[] { new Vector3(br.x + 0.042f, br.y - 0.010f, -0.540f), new Vector3(br.x + 0.090f, 0.460f, -0.580f), new Vector3(-0.200f, 0.470f, -0.680f), new Vector3(0.130f, 0.480f, -0.692f) }, 0.004f, silver);
            RCube(c, "CajonCalefaccion", new Vector3(0.400f, 0.480f, -0.648f), new Vector3(0.440f, 0.340f, 0.110f), sheetV2);
            RCube(c, "CajonCalefaccion", new Vector3(0.400f, 0.480f, -0.590f), new Vector3(0.360f, 0.026f, 0.010f), gloss);
            Rev(c, "MotorVentilacion", Profile(0f, 0f, 0.092f, 0f, 0.092f, 0.010f, 0.066f, 0.014f, 0.066f, 0.092f, 0.050f, 0.104f, 0.022f, 0.108f, 0f, 0.108f), 34, new Vector3(0.535f, 0.545f, -0.594f), 'z', gloss);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Stud(c, "TornilloPanel", new Vector3(0.535f + Mathf.Cos(a) * 0.080f, 0.545f + Mathf.Sin(a) * 0.080f, -0.580f), 0.013f, 0.008f, 'z', silver); }
            RCube(c, "MotorLimpia", new Vector3(-0.130f, 0.640f, -0.665f), new Vector3(0.120f, 0.070f, 0.070f), zinc);
            Cyl(c, "MotorLimpia", new Vector3(-0.225f, 0.640f, -0.650f), 0.078f, 0.090f, 'x', new Color(0.74f, 0.71f, 0.62f));
            Cyl(c, "BombaLava", new Vector3(-0.130f, 0.640f, -0.610f), 0.052f, 0.044f, 'z', new Color(0.74f, 0.71f, 0.62f));
            Cyl(c, "TapaValvulaVacio", new Vector3(0.105f, 0.650f, -0.670f), 0.066f, 0.060f, 'z', gloss);
            Vector2 reg = vp.f1 + rise * 0.0568f + new Vector2(-rise.y, rise.x) * 0.023f;       // flat on the inner fender
            RCube(c, "ReguladorTension", new Vector3(reg.x, reg.y, 0.420f), new Vector3(0.036f, 0.080f, 0.100f), gloss).transform.localRotation = Quaternion.Euler(0f, 0f, lean - 90f);
            for (int i = 0; i < 3; i++) Cyl(c, "Pasacables", new Vector3(-0.330f + i * 0.120f, 0.372f - (i % 2) * 0.030f, -0.697f), 0.044f, 0.016f, 'z', rubber);
        }
        // ------------------------------------------------------------------ what goes with the heads: air cleaner, hoses, exhaust pipes

        static void V8Tied(Transform g)
        {
            const float z0 = VMid;
            float rw = RadHalf, rc = rw - 0.049f, rt = rw - 0.027f, rz = RadZ;          // the radiator (see V8Bay)
            if (efi) EfiTied(g, rt, rz);
            else
            {
            // round air cleaner: black pan and lid, bright band, wing nut, the gold V8 facing whoever opens the hood
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.070f, 0f, 0.100f, 0.006f, 0.205f, 0.006f, 0.216f, 0.014f, 0.216f, 0.028f, 0f, 0.028f), 60, new Vector3(0f, 0.606f, z0), 'y', gloss);
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.2170f, 0f, 0.2195f, 0.004f, 0.2195f, 0.017f, 0.2170f, 0.021f, 0f, 0.021f), 60, new Vector3(0f, 0.633f, z0), 'y', chrome);
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.219f, 0f, 0.2225f, 0.004f, 0.2210f, 0.011f, 0.206f, 0.019f, 0.130f, 0.027f, 0.122f, 0.031f, 0.100f, 0.031f, 0.030f, 0.034f, 0f, 0.034f), 60, new Vector3(0f, 0.653f, z0), 'y', gloss);
            Cyl(g, "FiltroRedondo", new Vector3(0f, 0.692f, z0), 0.024f, 0.014f, 'y', chrome);
            foreach (float s in new[] { -1f, 1f }) RCube(g, "FiltroRedondo", new Vector3(s * 0.017f, 0.701f, z0), new Vector3(0.024f, 0.016f, 0.006f), chrome);
            Vector3 em = new Vector3(0f, 0.6815f, z0 + 0.158f);
            foreach (float s in new[] { -1f, 1f })
                RCube(g, "FiltroRedondo", em + new Vector3(0.022f + s * 0.0085f, 0f, 0f), new Vector3(0.0070f, 0.005f, 0.040f), gold).transform.localRotation = Quaternion.Euler(4f, -s * 24f, 0f);
            foreach (float s in new[] { -1f, 1f })
                ObjMesh(g, "FiltroRedondo", Geo.Torus(s < 0f ? 0.0085f : 0.0095f, 0.0030f, 22, 6), em + new Vector3(-0.020f, -s * 0.0007f, s * 0.0095f), Quaternion.Euler(4f, 0f, 0f), gold);
            // the snout, to the front left, with the little vacuum motor of the hot air flap
            Vector3 sa = new Vector3(-0.150f, 0.650f, 0.105f), sb = new Vector3(-0.350f, 0.640f, 0.365f);
            Beam(g, "FiltroRedondo", sa, sb, 0.082f, 0.046f, gloss);
            Vector3 sd = (sb - sa).normalized;
            Beam(g, "FiltroRedondo", sb - sd * 0.012f, sb + sd * 0.020f, 0.096f, 0.056f, gloss);
            Beam(g, "FiltroRedondo", sb + sd * 0.012f, sb + sd * 0.0215f, 0.080f, 0.040f, new Color(0.015f, 0.015f, 0.015f));
            Rev(g, "FiltroRedondo", Profile(0f, 0f, 0.023f, 0f, 0.025f, 0.004f, 0.021f, 0.012f, 0.006f, 0.016f, 0f, 0.016f), 24, sa + sd * 0.110f + new Vector3(0f, 0.021f, 0f), 'y', new Color(0.46f, 0.56f, 0.66f));

            // upper radiator hose, from the thermostat over the front of the engine to the left tank
            RingHose(g, "MangueraSuperior", "AbrazaderaManguera", new[] { new Vector3(-0.070f, 0.577f, 0.262f), new Vector3(-0.082f, 0.606f, 0.330f), new Vector3(-0.185f, 0.655f, 0.450f), new Vector3(-Mathf.Min(0.320f, rt - 0.030f), 0.640f, rz - 0.120f), new Vector3(0.006f - rt, 0.592f, rz - 0.050f), new Vector3(-rt, 0.580f, rz - 0.024f) }, 0.030f, 0.021f);
            // heater hoses to the box on the right
            TubeO(g, "MangueraCalefaccion", new[] { new Vector3(0.095f, 0.520f, 0.205f), new Vector3(0.140f, 0.590f, 0.080f), new Vector3(0.215f, 0.612f, -0.210f), Back(0.250f, 0.620f, -0.430f), By(0.290f, 0.580f, -0.590f) }, 0.013f, rubber);
            // fuel line from the pump to the carburetor
            TubeO(g, "LineaNafta", new[] { new Vector3(0.195f, 0.325f, 0.352f), new Vector3(0.212f, 0.440f, 0.332f), new Vector3(0.180f, 0.555f, 0.300f), new Vector3(0.118f, 0.590f, 0.180f), new Vector3(0.045f, 0.580f, 0.075f) }, 0.0045f, silver);
            Rod(g, "LineaNafta", new Vector3(0.206f, 0.395f, 0.342f), new Vector3(0.212f, 0.440f, 0.332f), 0.026f, chrome);
            // vacuum to the brake booster, throttle cable
            TubeO(g, "VacioServo", new[] { new Vector3(-0.030f, 0.530f, -0.262f), Back(-0.090f, 0.585f, -0.360f), Back(-0.260f, 0.660f, -0.480f), By(vp.brakeX + 0.060f, 0.660f, -0.560f), By(vp.brakeX + 0.030f, 0.600f, -0.590f) }, 0.009f, rubber);
            TubeO(g, "CableAcelerador", new[] { new Vector3(-0.078f, 0.572f, -0.060f), new Vector3(-0.130f, 0.592f, -0.200f), Back(-0.300f, 0.640f, -0.480f), By(-0.370f, 0.610f, -0.695f) }, 0.004f, aluminum);
            }
            // the other heater hose, from the water pump round the right side
            TubeO(g, "MangueraCalefaccion", new[] { new Vector3(0.032f, 0.515f, 0.354f), new Vector3(0.085f, 0.547f, 0.352f), new Vector3(0.165f, 0.553f, 0.346f), new Vector3(0.270f, 0.566f, 0.352f), new Vector3(0.430f, 0.562f, 0.345f), new Vector3(0.560f, 0.500f, 0.285f), By(Fx(0.622f), 0.395f, 0.130f), By(Fx(0.622f), 0.380f, -0.220f), By(Fx(0.560f), 0.372f, -0.480f), By(0.450f, 0.380f, -0.590f) }, 0.013f, rubber);
            // A/C: the thick cold line back to the box on the firewall, the thin hot one ahead through the panel to the condenser
            TubeO(g, "LineaACBaja", new[] { new Vector3(VAc.x + 0.020f, VAc.y + 0.080f, 0.258f), new Vector3(VAc.x + 0.052f, 0.578f, 0.215f), Half(0.568f, 0.500f, 0.140f), By(Fx(0.622f), 0.440f, 0.010f), By(Fx(0.622f), 0.430f, -0.240f), By(Fx(0.575f), 0.425f, -0.500f), By(Fx(0.540f), 0.422f, -0.595f) }, 0.014f, rubber);
            Vector3 hot = new Vector3(VAc.x + 0.048f, VAc.y + 0.058f, 0.258f), hot2 = new Vector3(VAc.x + 0.080f, 0.548f, 0.300f);
            if (vp.barWidth > 0f)
            {
                // through the panel; where the battery stands right behind it, over the battery's corner
                Vector2 h = vp.hotLine;
                Vector3 cond = new Vector3(rc - 0.005f, 0.440f, rz + 0.100f);
                var way = new List<Vector3> { hot, hot2, new Vector3(0.562f, 0.535f, 0.400f), Half(h.x + 0.035f, h.y + 0.020f, 0.560f), By(h.x, h.y, 0.700f) };
                if (h.y > 0.500f) { way.Add(new Vector3(rw + 0.021f, h.y - 0.010f, rz + 0.075f)); way.Add(new Vector3(rc + 0.010f, 0.520f, rz + 0.107f)); }
                else way.Add(new Vector3(rw + 0.021f, 0.440f, rz + 0.090f));
                way.Add(cond);
                TubeO(g, "LineaACAlta", way.ToArray(), 0.010f, silver);
                Cyl(vBay, "Pasacables", new Vector3(h.x, h.y, 0.696f), 0.036f, 0.012f, 'z', rubber);
            }
            else TubeO(g, "LineaACAlta", new[] { hot, new Vector3(VAc.x + 0.075f, 0.576f, 0.305f), new Vector3(0.475f, 0.578f, 0.430f), new Vector3(rw + 0.055f, 0.545f, rz - 0.080f), new Vector3(rw + 0.040f, 0.505f, rz + 0.070f), new Vector3(rc - 0.005f, 0.460f, rz + 0.100f) }, 0.010f, silver);      // over the battery, round the side of the radiator
            // exhaust pipes from the ends of the manifolds, down and back
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 o = Vp(s, 0.150f, 0.305f, -0.300f);
                TubeO(g, "CanoEscape", new[] { o + new Vector3(0f, 0f, 0.030f), Back(o.x + s * 0.006f, o.y - 0.010f, o.z - 0.030f), Back(o.x + s * 0.030f, o.y - 0.070f, o.z - 0.110f), Back(s * 0.350f, 0.100f, -0.520f), Back(s * 0.340f, 0.060f, -0.700f) }, 0.033f, efi ? eTube : rust);
            }
        }

        /// <summary>The battery sits at the front right corner (in the bay's space).</summary>
        static Vector3 V8BatteryAt() { return new Vector3(vp.batteryX, 0.420f, vp.frontZ); }

        /// <summary>Its tray, hold-down and cables: the red one along the fender to the starter, the black one to the front of the engine.</summary>
        static void V8BatteryTray(Transform engine, Vector3 at)
        {
            Transform g = vBay;
            RCube(g, "BandejaBateria", at + new Vector3(0f, -0.108f, 0f), new Vector3(0.390f, 0.016f, 0.260f), gloss);
            foreach (float s in new[] { -1f, 1f }) RCube(g, "ReborBandeja", at + new Vector3(0f, -0.090f, s * 0.124f), new Vector3(0.390f, 0.040f, 0.010f), gloss);
            RCube(g, "SoporteBateria", at + new Vector3(0f, -0.250f, 0.080f), new Vector3(0.070f, 0.270f, 0.070f), gloss);
            RCube(g, "SoporteBateria", at + new Vector3(0.110f, -0.140f, 0f), new Vector3(0.230f, 0.050f, 0.050f), gloss);
            foreach (float s in new[] { -1f, 1f })
            {
                Rod(g, "VarillaBateria", at + new Vector3(s * 0.183f, -0.100f, 0f), at + new Vector3(s * 0.183f, 0.128f, 0f), 0.008f, silver);
                Stud(g, "TuercaBateria", at + new Vector3(s * 0.183f, 0.133f, 0f), 0.018f, 0.010f, 'y', silver);
            }
            RCube(g, "BarraBateria", at + new Vector3(0f, 0.122f, 0f), new Vector3(0.390f, 0.007f, 0.022f), gloss);
            Vector3 more = at + new Vector3(-0.100f, 0.150f, 0.030f), minus = at + new Vector3(0.100f, 0.150f, 0.030f);
            TubeO(engine, "CableArranque", new[] { By(more), By(at.x - 0.075f, 0.612f, at.z - 0.040f), By(at.x, 0.610f, 0.790f), By(Fx(0.590f), 0.590f, 0.700f), By(Fx(0.625f), 0.480f, 0.570f), By(Fx(0.622f), 0.320f, 0.330f), By(Fx(0.590f), 0.270f, 0.080f), Half(0.450f, 0.235f, -0.090f), new Vector3(0.300f, 0.210f, -0.166f), new Vector3(0.237f, 0.206f, -0.178f) }, 0.009f, red);
            TubeO(engine, "CableMasa", new[] { By(minus), By(at.x + 0.095f, 0.612f, at.z - 0.050f), By(at.x + 0.090f, 0.600f, 0.790f), By(Fx(0.635f), 0.570f, 0.700f), By(Fx(0.600f), 0.380f, 0.560f), Half(0.480f, 0.300f, 0.400f), new Vector3(0.352f, 0.345f, 0.352f) }, 0.009f, rubber);
            if (vp.panelFrom < 0.500f) foreach (float x in new[] { 0.590f, 0.635f }) Cyl(g, "Pasacables", new Vector3(x, x < 0.6f ? 0.590f : 0.570f, 0.696f), 0.032f, 0.012f, 'z', rubber);
        }

        // ------------------------------------------------------------------ gaskets, heads and manifolds

        static void V8Gaskets(Transform t, bool prop)
        {
            Color sheet = new Color(0.52f, 0.47f, 0.41f), dark = new Color(0.03f, 0.03f, 0.03f);
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoJunta");
                if (prop) { b.localRotation = Quaternion.identity; b.localPosition = new Vector3(s * 0.112f, 0f, 0f); }
                RCube(b, "JuntaCulata", new Vector3(0f, 0.2692f, VMid + s * 0.010f), new Vector3(0.206f, 0.0060f, 0.645f), sheet);
                for (int i = 0; i < 4; i++)
                {
                    ObjMesh(b, "AroCilindro", Geo.Torus(0.057f, 0.0030f, 28, 6), new Vector3(0f, 0.2722f, Vz(i, s)), Quaternion.identity, new Color(0.62f, 0.60f, 0.56f));
                    Cyl(b, "AgujeroJunta", new Vector3(0f, 0.2716f, Vz(i, s)), 0.108f, 0.0020f, 'y', dark);
                }
                for (int j = 0; j <= 4; j++)
                    foreach (float x in new[] { -0.084f, 0.084f }) Cyl(b, "AgujeroPerno", new Vector3(x, 0.2718f, Mathf.Clamp(Vs(j, s), -0.330f, 0.272f)), 0.018f, 0.0016f, 'y', dark);
            }
        }

        static void V8Heads(Transform t)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoCulata");
                float z = VMid + s * 0.010f;
                RCube(b, "Culata", new Vector3(0f, 0.3185f, z), new Vector3(0.200f, 0.091f, 0.640f), vBlue);
                // underneath (the heads as an object): combustion chambers with their valves
                for (int i = 0; i < 4; i++)
                {
                    Cyl(b, "CamaraCombustion", new Vector3(0f, 0.2734f, Vz(i, s)), 0.104f, 0.0020f, 'y', new Color(0.05f, 0.05f, 0.05f));
                    foreach (float q in new[] { -1f, 1f }) Cyl(b, "Valvula", new Vector3(0f, 0.2726f, Vz(i, s) + q * 0.024f), q < 0f ? 0.042f : 0.036f, 0.0024f, 'y', q < 0f ? silver : rust);
                }
                RCube(b, "PlacaCulata", new Vector3(0f, 0.3185f, z + 0.321f), new Vector3(0.150f, 0.060f, 0.006f), vBlue);
                for (int i = 0; i < 4; i++)
                {
                    RCube(b, "AsientoBujia", new Vector3(s * 0.084f, 0.3620f, Vz(i, s)), new Vector3(0.036f, 0.0110f, 0.042f), vBlue);
                    RCube(b, "PuertoEscape", new Vector3(s * 0.106f, 0.3050f, Vz(i, s)), new Vector3(0.022f, 0.056f, 0.078f), rust2);
                    foreach (float q in new[] { -1f, 1f }) StudQ(b, "TuercaEscape", new Vector3(s * 0.121f, 0.3050f, Vz(i, s) + q * 0.034f), 0.014f, 0.012f, Quaternion.Euler(0f, 0f, -90f * s), silver);
                    // cast iron exhaust manifold: four stubs into a log along the head
                    Rod(b, "RamalEscape", new Vector3(s * 0.114f, 0.3050f, Vz(i, s)), new Vector3(s * 0.150f, 0.3050f, Vz(i, s) - 0.012f), 0.054f, rust);
                }
                Rev(b, "ColectorEscape", Profile(0f, 0f, 0.026f, 0f, 0.034f, 0.012f, 0.036f, 0.200f, 0.033f, 0.490f, 0.022f, 0.508f, 0f, 0.508f), 26, new Vector3(s * 0.150f, 0.3050f, -0.292f), 'z', rust);
                for (int i = 0; i < 3; i++) Rev(b, "AroEscape", Profile(0f, 0f, 0.0375f, 0f, 0.0375f, 0.010f, 0f, 0.010f), 24, new Vector3(s * 0.150f, 0.3050f, Vs(i + 1, s) - 0.005f), 'z', rust2);
                // the manifold's flange on the inner face of the head, with its bolts
                RCube(b, "BridaAdmision", new Vector3(-s * 0.108f, 0.3220f, z), new Vector3(0.018f, 0.074f, 0.600f), vBlue);
                for (int j = 0; j <= 4; j++) StudQ(b, "PernoAdmision", new Vector3(-s * 0.1215f, 0.3480f, Mathf.Clamp(Vs(j, s), -0.310f, 0.250f)), 0.017f, 0.013f, Quaternion.Euler(0f, 0f, 90f * s), silver);
            }

            // intake manifold: plenum, eight runners, water passages in front and behind, thermostat with its neck
            RCube(t, "CamaraAdmision", new Vector3(0f, 0.503f, VMid), new Vector3(0.165f, 0.052f, 0.330f), vBlue);
            RCube(t, "AsientoCarburador", new Vector3(0f, 0.533f, VMid), new Vector3(0.150f, 0.018f, 0.195f), vBlue);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                {
                    float z = Vz(i, s), zi = VMid + (z - VMid) * 0.55f;
                    TubeO(t, "RamalAdmision", new[] { new Vector3(s * 0.050f, 0.508f, zi), new Vector3(s * 0.098f, 0.524f, Mathf.Lerp(zi, z, 0.55f)), new Vector3(s * 0.138f, 0.512f, Mathf.Lerp(zi, z, 0.93f)), new Vector3(s * 0.162f, 0.490f, z) }, 0.029f, vBlue);
                }
            RCube(t, "PasoAgua", new Vector3(0f, 0.492f, 0.205f), new Vector3(0.275f, 0.046f, 0.046f), vBlue);
            RCube(t, "PasoAgua", new Vector3(0f, 0.492f, -0.280f), new Vector3(0.275f, 0.040f, 0.040f), vBlue);
            Rev(t, "CajaTermostato", Profile(0f, 0f, 0.040f, 0f, 0.040f, 0.010f, 0.030f, 0.012f, 0.029f, 0.026f, 0f, 0.030f), 26, new Vector3(-0.070f, 0.514f, 0.205f), 'y', vBlue);
            TubeO(t, "CuelloTermostato", new[] { new Vector3(-0.070f, 0.530f, 0.205f), new Vector3(-0.070f, 0.562f, 0.212f), new Vector3(-0.070f, 0.576f, 0.240f), new Vector3(-0.070f, 0.578f, 0.278f) }, 0.0255f, vBlue);
            foreach (float s in new[] { -1f, 1f }) Stud(t, "PernoTermostato", new Vector3(-0.070f + s * 0.033f, 0.529f, 0.205f), 0.014f, 0.010f, 'y', silver);
            Cyl(t, "SondaTemperatura", new Vector3(0.095f, 0.523f, 0.205f), 0.030f, 0.024f, 'y', copper);

            // ignition coil lying on the manifold, beside the distributor
            Cyl(t, "Bobina", new Vector3(0.137f, 0.547f, 0.198f), 0.052f, 0.100f, 'z', gloss);
            Cyl(t, "TapaBobina", new Vector3(0.137f, 0.547f, 0.252f), 0.050f, 0.010f, 'z', new Color(0.10f, 0.09f, 0.08f));
            Cyl(t, "TorreBobina", new Vector3(0.137f, 0.547f, 0.266f), 0.022f, 0.022f, 'z', new Color(0.10f, 0.09f, 0.08f));
            RCube(t, "SoporteBobina", new Vector3(0.137f, 0.519f, 0.196f), new Vector3(0.050f, 0.014f, 0.040f), iron);
            ObjMesh(t, "AroBobina", Geo.Torus(0.0265f, 0.0024f, 24, 6), new Vector3(0.137f, 0.547f, 0.196f), RotAxis('z'), silver);

            // four-barrel carburetor (its top goes into the air cleaner)
            RCube(t, "Carburador", new Vector3(0f, 0.548f, VMid), new Vector3(0.138f, 0.012f, 0.182f), black);
            RCube(t, "Carburador", new Vector3(0f, 0.570f, VMid - 0.004f), new Vector3(0.112f, 0.034f, 0.150f), zinc);
            RCube(t, "Carburador", new Vector3(0f, 0.573f, VMid + 0.078f), new Vector3(0.078f, 0.036f, 0.034f), zinc);
            Rev(t, "Carburador", Profile(0f, 0f, 0.066f, 0f, 0.068f, 0.004f, 0.068f, 0.020f, 0.058f, 0.022f, 0.058f, 0.010f, 0f, 0.010f), 34, new Vector3(0f, 0.586f, VMid), 'y', zinc);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) Cyl(t, "Carburador", new Vector3(x * 0.027f, 0.5965f, VMid + z * 0.026f), z > 0f ? 0.036f : 0.046f, 0.002f, 'y', new Color(0.02f, 0.02f, 0.02f));
            Cyl(t, "Cebador", new Vector3(0.070f, 0.573f, VMid - 0.045f), 0.046f, 0.028f, 'x', gloss);
            Cyl(t, "EjeAcelerador", new Vector3(-0.070f, 0.552f, VMid - 0.036f), 0.008f, 0.040f, 'x', silver);
            RCube(t, "PalancaAcelerador", new Vector3(-0.080f, 0.562f, VMid - 0.036f), new Vector3(0.004f, 0.044f, 0.014f), silver);
            Stud(t, "EntradaNafta", new Vector3(0.030f, 0.577f, VMid + 0.100f), 0.020f, 0.014f, 'z', copper);
        }

        // ------------------------------------------------------------------ valve covers and rockers

        static void V8Covers(Transform t, bool prop)
        {
            var o = new[] { new Vector2(-0.066f, -0.036f), new Vector2(0.066f, -0.036f), new Vector2(0.066f, 0.010f), new Vector2(0.060f, 0.022f), new Vector2(0.046f, 0.032f), new Vector2(-0.046f, 0.032f), new Vector2(-0.060f, 0.022f), new Vector2(-0.066f, 0.010f) };
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoTapa");
                if (prop) { b.localRotation = Quaternion.identity; b.localPosition = new Vector3(s * 0.110f, 0f, 0f); }     // as an object: side by side, lying flat
                float z = VMid + s * 0.010f, x = -s * 0.012f;
                RCube(b, "JuntaTapa", new Vector3(x, 0.3660f, z), new Vector3(0.166f, 0.0036f, 0.616f), rubber);
                RCube(b, "BridaTapa", new Vector3(x, 0.3706f, z), new Vector3(0.172f, 0.0070f, 0.622f), vBlueCover);
                ObjMesh(b, "CuerpoTapa", Extrude(o, 0.600f, "v8tapaValvulas"), new Vector3(x, 0.4095f, z), Quaternion.identity, vBlueCover);
                foreach (float q in new[] { -1f, 1f }) RCube(b, "NervioTapa", new Vector3(x + q * 0.026f, 0.4420f, z), new Vector3(0.010f, 0.0050f, 0.480f), vBlueLight);
                foreach (float q in new[] { -1f, 1f }) RCube(b, "NervioTapa", new Vector3(x, 0.4420f, z + q * 0.240f), new Vector3(0.062f, 0.0050f, 0.010f), vBlueLight);
                // bolts around the flange: two inside, two outside between the spark plugs
                foreach (float zb in new[] { Vz(0, s), Vz(3, s) }) Bolt(b, "PernoTapa", new Vector3(-s * 0.0888f, 0.3741f, zb), 0.0145f, 'y', silver, 0.030f);
                foreach (float zb in new[] { Vs(1, s), Vs(3, s) }) Bolt(b, "PernoTapa", new Vector3(s * 0.0648f, 0.3741f, zb), 0.0145f, 'y', silver, 0.030f);
                if (s > 0f)
                {
                    // oil filler: neck and bright twist cap; behind it the breather hose to the air cleaner
                    Rev(b, "BocaAceite", Profile(0f, 0f, 0.026f, 0f, 0.024f, 0.004f, 0.024f, 0.016f, 0f, 0.016f), 26, new Vector3(x, 0.4410f, 0.130f), 'y', vBlueCover);
                    Rev(b, "TaponAceite", Profile(0f, 0f, 0.030f, 0f, 0.032f, 0.003f, 0.032f, 0.011f, 0.027f, 0.015f, 0f, 0.016f), 28, new Vector3(x, 0.4560f, 0.130f), 'y', chrome);
                    RCube(b, "OrejaTapon", new Vector3(x, 0.4745f, 0.130f), new Vector3(0.046f, 0.010f, 0.009f), chrome);
                }
                Rev(b, "BocaRespiradero", Profile(0f, 0f, 0.018f, 0f, 0.018f, 0.006f, 0.011f, 0.010f, 0.011f, 0.026f, 0f, 0.026f), 20, new Vector3(x, 0.4410f, -0.235f), 'y', s > 0f ? gloss : chrome);
            }
            if (prop) return;
            TubeO(t, "MangueraRespiradero", new[] { Vp(1f, -0.012f, 0.4640f, -0.235f), Vp(1f, -0.012f, 0.4960f, -0.232f), new Vector3(0.285f, 0.610f, -0.205f), new Vector3(0.205f, 0.622f, -0.120f) }, 0.0095f, rubber);
            TubeO(t, "MangueraVentilacion", new[] { Vp(-1f, -0.012f, 0.4640f, -0.235f), Vp(-1f, -0.014f, 0.4920f, -0.230f), new Vector3(-0.225f, 0.590f, -0.200f), new Vector3(-0.130f, 0.568f, -0.130f), new Vector3(-0.066f, 0.551f, -0.090f) }, 0.0085f, rubber);
        }

        /// <summary>The rocker arms of both banks on their shafts: what moves the valves of a pushrod engine, under the valve covers.</summary>
        static void V8Rockers(Transform t, bool prop)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(t, s, "BancoBalancines");
                if (prop) { b.localRotation = Quaternion.identity; b.localPosition = new Vector3(s * 0.070f, 0f, 0f); }
                float z = VMid + s * 0.010f, x = -s * 0.012f;
                Cyl(b, "EjeBalancines", new Vector3(x, 0.3985f, z), 0.0180f, 0.610f, 'z', silver);
                for (int j = 0; j <= 4; j++)
                {
                    float zs = Mathf.Clamp(Vs(j, s), -0.315f, 0.258f);
                    RCube(b, "SoporteBalancin", new Vector3(x, 0.3840f, zs), new Vector3(0.034f, 0.038f, 0.026f), alum);
                    Cyl(b, "TapaCojinete", new Vector3(x, 0.3985f, zs), 0.0270f, 0.024f, 'z', alum);
                    Bolt(b, "PernoTapaLeva", new Vector3(x, 0.4100f, zs), 0.0140f, 'y', silver, 0.036f);
                }
                for (int i = 0; i < 4; i++)
                    foreach (float q in new[] { -1f, 1f })
                    {
                        float zr = Vz(i, s) + q * 0.031f, tilt = ((i * 2 + (q > 0f ? 1 : 0)) % 3 - 1) * 5f;
                        GameObject r = RCube(b, "Balancin", new Vector3(x, 0.4040f, zr), new Vector3(0.090f, 0.0170f, 0.0200f), steel);
                        r.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                        Cyl(b, "CuboBalancin", new Vector3(x, 0.3985f, zr), 0.0280f, 0.0240f, 'z', steel);
                        Rod(b, "VarillaEmpuje", new Vector3(-s * 0.052f, 0.3660f, zr), new Vector3(-s * 0.050f, 0.4000f, zr), 0.0085f, silver);
                    }
            }
        }

        // ------------------------------------------------------------------ spark plugs, distributor cap and wires

        /// <summary>Which way a spark plug points, in engine space.</summary>
        static Vector3 V8PlugAxis(float side) { float a = (45f + PlugLean) * Mathf.Deg2Rad; return new Vector3(side * Mathf.Sin(a), Mathf.Cos(a), 0f); }
        static Vector3 V8PlugSeat(float side, int i) { return Vp(side, PlugAcross, PlugUp, Vz(i, side)); }

        static void V8Plugs(Transform t, bool prop)
        {
            Color ceramic = new Color(0.86f, 0.85f, 0.80f), body = new Color(0.58f, 0.59f, 0.61f);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                {
                    var p = new GameObject("BujiaV8").transform;
                    p.SetParent(t, false);
                    if (prop) p.localPosition = new Vector3(s * 0.034f, 0f, (i - 1.5f) * 0.068f);
                    else { p.localPosition = V8PlugSeat(s, i); p.localRotation = Quaternion.FromToRotation(Vector3.up, V8PlugAxis(s)); }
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

        const float V8ClipAt = 65f;            // degrees from the side towards the front
        /// <summary>Which way a clip of the distributor cap looks, seen from above: s -1 the left one, +1 the right one.</summary>
        static Vector3 V8Clip(float s) { float a = V8ClipAt * Mathf.Deg2Rad; return new Vector3(s * Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        static void V8Wires(Transform t, bool prop)
        {
            Color bakelite = new Color(0.10f, 0.09f, 0.08f), cable = new Color(0.035f, 0.035f, 0.040f), comb = new Color(0.12f, 0.12f, 0.13f);
            Vector3 cap = VDist;
            Rev(t, "TapaDistribuidor", Profile(0f, 0f, 0.047f, 0f, 0.047f, 0.028f, 0.044f, 0.034f, 0.042f, 0.042f, 0f, 0.042f), 36, cap, 'y', bakelite);
            // its two clips look forwards, where a hand gets in between the hoses
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 d = V8Clip(s);
                Cyl(t, "BrocheTapa", cap + d * 0.047f + new Vector3(0f, 0.010f, 0f), 0.011f, 0.036f, 'y', silver);
                ObjMesh(t, "ArgollaBroche", Geo.Torus(0.0075f, 0.0020f, 12, 6), cap + d * 0.052f + new Vector3(0f, 0.002f, 0f), Quaternion.FromToRotation(Vector3.up, d), silver);
            }
            var tower = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = (22.5f + i * 45f) * Mathf.Deg2Rad;
                tower[i] = cap + new Vector3(Mathf.Cos(a) * 0.0320f, 0.058f, Mathf.Sin(a) * 0.0320f);
                Rev(t, "TorreTapa", Profile(0f, 0f, 0.0088f, 0f, 0.0088f, 0.018f, 0f, 0.018f), 12, new Vector3(tower[i].x, cap.y + 0.042f, tower[i].z), 'y', bakelite);
                Rev(t, "BotaTorre", Profile(0f, 0f, 0.0108f, 0f, 0.0100f, 0.015f, 0.0070f, 0.022f, 0f, 0.022f), 14, tower[i] + new Vector3(0f, -0.004f, 0f), 'y', cable);
            }
            Vector3 towerC = cap + new Vector3(0f, 0.064f, 0f);
            Rev(t, "TorreCentral", Profile(0f, 0f, 0.0105f, 0f, 0.0105f, 0.024f, 0f, 0.024f), 12, cap + new Vector3(0f, 0.042f, 0f), 'y', bakelite);
            Rev(t, "BotaCentral", Profile(0f, 0f, 0.0130f, 0f, 0.0120f, 0.018f, 0.0080f, 0.026f, 0f, 0.026f), 14, towerC + new Vector3(0f, -0.004f, 0f), 'y', cable);

            // which tower feeds which cylinder: the ones on each side of the cap go to the bank of that side, the front ones to the front cylinders
            int[][] order = { new[] { 4, 3, 5, 2 }, new[] { 7, 0, 6, 1 } };      // left bank, right bank; cylinder 3 (front) .. 0 (rear)
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f;
                for (int n = 0; n < 4; n++)
                {
                    int i = 3 - n;
                    Vector3 tw = tower[order[k][n]], axis = V8PlugAxis(s), seat = V8PlugSeat(s, i), end = seat + axis * 0.088f;
                    Quaternion q = Quaternion.FromToRotation(Vector3.up, axis);
                    if (prop)
                    {
                        // as an object: the cap with its wires in a bunch
                        axis = Vector3.up; q = Quaternion.identity;
                        end = cap + new Vector3(s * (0.10f + n * 0.020f), 0.010f, -0.10f - n * 0.075f);
                        TubeO(t, "CableBujia", new[] { tw + new Vector3(0f, 0.012f, 0f), tw + new Vector3(s * 0.012f, 0.045f, -0.020f), Vector3.Lerp(tw, end, 0.6f) + new Vector3(0f, 0.045f, 0f), end + new Vector3(0f, 0.010f, 0f) }, 0.0058f, cable);
                    }
                    else
                    {
                        float over = s < 0f ? 0.640f : 0.622f, h = n * 0.0065f, zl = 0.196f - n * 0.008f;
                        // up from the tower, over the front of the valve cover, back along its outer side above the plugs, down into the boot
                        var p = new List<Vector3>
                        {
                            tw + new Vector3(0f, 0.012f, 0f), new Vector3(Mathf.Lerp(tw.x, s * 0.10f, 0.45f), over - 0.004f + h * 0.4f, 0.268f + (n - 1.5f) * 0.010f),
                            new Vector3(s * 0.225f, 0.593f + h, 0.262f - n * 0.004f), new Vector3(s * 0.340f, 0.536f + h, 0.232f - n * 0.006f), new Vector3(s * (0.405f + n * 0.004f), 0.496f + h * 0.6f, zl),
                        };
                        if (i < 3) p.Add(new Vector3(s * (0.424f + n * 0.003f), 0.486f + h * 0.6f, Mathf.Lerp(zl, end.z, 0.6f)));
                        p.Add(end + new Vector3(s * 0.012f, 0.026f, 0.014f));
                        p.Add(end - axis * 0.004f);
                        TubeO(t, "CableBujia", p.ToArray(), 0.0058f, cable);
                    }
                    Vector3 foot = end - axis * 0.054f;
                    RevQ(t, "BotaBujia", Profile(0f, 0f, 0.0160f, 0f, 0.0168f, 0.016f, 0.0130f, 0.040f, 0.0085f, 0.054f, 0f, 0.055f), 16, foot, q, cable);
                    RevQ(t, "TerminalBota", Profile(0f, 0f, 0.0130f, 0f, 0.0130f, 0.004f, 0f, 0.004f), 14, foot - axis * 0.0015f, q, silver);
                }
                if (prop) continue;
                RCube(t, "PeineCables", new Vector3(s * 0.342f, 0.545f, 0.228f), new Vector3(0.014f, 0.040f, 0.032f), comb).transform.localRotation = Quaternion.Euler(0f, 0f, 45f * s);
                RCube(t, "PeineCables", new Vector3(s * 0.4245f, 0.4965f, 0.085f), new Vector3(0.026f, 0.034f, 0.010f), comb);
                RCube(t, "PeineCables", new Vector3(s * 0.4275f, 0.4990f, -0.065f), new Vector3(0.026f, 0.030f, 0.010f), comb);
            }
            // from the coil to the middle of the cap
            Vector3 coil = prop ? cap + new Vector3(0.11f, 0.02f, 0.06f) : new Vector3(0.137f, 0.547f, 0.276f);
            TubeO(t, "CableBobina", new[] { towerC + new Vector3(0f, 0.012f, 0f), towerC + new Vector3(0.012f, 0.038f, 0.014f), coil + new Vector3(-0.018f, 0.055f, 0.040f), coil + new Vector3(0f, 0.004f, 0.030f), coil }, 0.0064f, cable);
        }

        // ------------------------------------------------------------------ front of the engine

        static readonly Vector2[] V8CoverBolts =
        {
            new Vector2(-0.1040f, 0.1500f), new Vector2(0.1040f, 0.1500f), new Vector2(-0.1100f, 0.2440f), new Vector2(0.1100f, 0.2440f), new Vector2(-0.1060f, 0.3380f), new Vector2(0.1060f, 0.3380f),
        };

        /// <summary>Timing chain with the camshaft's sprocket: one big bolt in the middle holds it.</summary>
        static void V8Chain(Transform t)
        {
            ObjMesh(t, "PinonLevas", Sprocket(0.057f, 28, 0.016f), new Vector3(VCam.x, VCam.y, VChainZ), Quaternion.identity, steel);
            Cyl(t, "CuboPinonLevas", new Vector3(VCam.x, VCam.y, 0.3215f), 0.052f, 0.005f, 'z', steelDark);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Cyl(t, "AlivianePinon", new Vector3(VCam.x + Mathf.Cos(a) * 0.037f, VCam.y + Mathf.Sin(a) * 0.037f, 0.3207f), 0.016f, 0.001f, 'z', steelDark); }
            Bolt(t, "PernoPinonV8", new Vector3(VCam.x, VCam.y, 0.3240f), 0.0200f, 'z', silver, 0.020f);
            var path = BeltPath(new[] { new Pulley(VCrank, 0.0285f, 1), new Pulley(VCam, 0.0565f, 1) }, 0.0050f);
            ObjMesh(t, "CadenaDistribucion", BeltMesh(path, VChainZ, 0.0130f, 0.0050f, 0.0018f, 0.0090f, "v8cadena"), Vector3.zero, Quaternion.identity, new Color(0.27f, 0.27f, 0.28f));
        }

        static void V8TimingCover(Transform t)
        {
            Vector2 o = new Vector2(0f, 0.270f);
            ObjMesh(t, "TapaDistribucion", CoverMesh(HullOutline(VCrank, 0.1040f, VCam, 0.0920f, o, 60), 0.0360f, 0.0050f, "v8tapaDist"), new Vector3(o.x, o.y, 0.3000f), Quaternion.identity, alum);
            Rev(t, "RetenCiguenal", Profile(0.024f, 0f, 0.046f, 0f, 0.044f, 0.008f, 0.026f, 0.008f, 0.024f, 0f), 34, new Vector3(VCrank.x, VCrank.y, 0.3360f), 'z', alum);
            RCube(t, "NervioTapaDist", new Vector3(0f, 0.318f, 0.3370f), new Vector3(0.010f, 0.110f, 0.006f), alum);
            foreach (float s in new[] { -1f, 1f }) Bar(t, "NervioTapaDist", new Vector2(s * 0.034f, 0.250f), new Vector2(s * 0.048f, 0.372f), 0.3370f, 0.009f, 0.006f, alum);
            foreach (Vector2 p in V8CoverBolts)
            {
                Cyl(t, "OrejaTapaDist", new Vector3(p.x, p.y, 0.3240f), 0.0230f, 0.0220f, 'z', alum);
                Bolt(t, "PernoTapaDist", new Vector3(p.x, p.y, 0.3350f), 0.0140f, 'z', silver, 0.030f);
            }
            if (efi) EfiCrankPulley(t); else V8CrankPulley(t);
        }

        /// <summary>Damper, three-belt pulley and the big bolt that holds them on the crankshaft, and the timing tab. They sit in front of the timing
        /// cover: it only comes off once that bolt is out too, and they come off with it (the user; they used to stay in the air before the cover).</summary>
        static void V8CrankPulley(Transform t)
        {
            Rev(t, "CrankDamper", Profile(0f, 0f, 0.079f, 0f, 0.081f, 0.003f, 0.081f, 0.022f, 0.077f, 0.024f, 0.077f, 0.027f, 0.081f, 0.029f, 0.081f, 0.048f, 0.077f, 0.051f, 0f, 0.051f), 40, new Vector3(VCrank.x, VCrank.y, 0.352f), 'z', steelDark);
            VPulley(t, "CrankPulley", VCrank, 0.4235f, 0.085f, 3, gloss);
            Bolt(t, "TornilloPolea", new Vector3(VCrank.x, VCrank.y, 0.4610f), 0.038f, 'z', silver, 0.060f);
            Beam(t, "MarcaDistribucion", new Vector3(0.0863f, 0.2691f, 0.333f), new Vector3(0.078f, 0.262f, 0.390f), 0.022f, 0.004f, chrome);
        }

        /// <summary>Three V belts: the alternator's, the A/C compressor's (both around the water pump) and the power steering's.</summary>
        static void V8Belts(Transform t)
        {
            const float th = 0.0080f;
            ObjMesh(t, "CorreaAccesorios", BeltMesh(BeltPath(new[] { new Pulley(VCrank, 0.079f, 1), new Pulley(VPump, 0.054f, 1), new Pulley(VAlt, 0.0355f, 1) }, th), 0.4315f, 0.0100f, th, 0f, 0f, "v8a"), Vector3.zero, Quaternion.identity, beltC);
            ObjMesh(t, "CorreaAccesorios", BeltMesh(BeltPath(new[] { new Pulley(VCrank, 0.079f, 1), new Pulley(VAc, 0.055f, 1), new Pulley(VPump, 0.054f, 1) }, th), 0.4455f, 0.0100f, th, 0f, 0f, "v8b"), Vector3.zero, Quaternion.identity, beltC);
            ObjMesh(t, "CorreaAccesorios", BeltMesh(BeltPath(new[] { new Pulley(VCrank, 0.079f, 1), new Pulley(VSteer, 0.046f, 1) }, th), 0.4595f, 0.0100f, th, 0f, 0f, "v8c"), Vector3.zero, Quaternion.identity, beltC);
        }

        /// <summary>The long six-cylinder A/C compressor of the time: a black drum with bright heads, on the front right.</summary>
        static void V8AcCompressor(Transform t)
        {
            float x = VAc.x, y = VAc.y;
            Cyl(t, "CuerpoCompresor", new Vector3(x, y, 0.3250f), 0.1200f, 0.1200f, 'z', gloss);
            Rev(t, "CabezaCompresor", Profile(0f, 0f, 0.052f, 0f, 0.0625f, 0.008f, 0.0625f, 0.024f, 0f, 0.024f), 34, new Vector3(x, y, 0.2440f), 'z', alum);
            Rev(t, "CabezaCompresor", Profile(0f, 0f, 0.0625f, 0f, 0.0625f, 0.016f, 0.050f, 0.026f, 0.032f, 0.030f, 0f, 0.030f), 34, new Vector3(x, y, 0.3840f), 'z', alum);
            for (int i = 0; i < 2; i++) Cyl(t, "ZunchoCompresor", new Vector3(x, y, 0.2980f + i * 0.054f), 0.1240f, 0.0080f, 'z', steelDark);
            for (int i = 0; i < 6; i++) { float a = (i * 60f + 20f) * Mathf.Deg2Rad; StudQ(t, "PernoCabezaComp", new Vector3(x + Mathf.Cos(a) * 0.044f, y + Mathf.Sin(a) * 0.044f, 0.2410f), 0.011f, 0.008f, Quaternion.Euler(-90f, 0f, 0f), silver); }
            Rev(t, "PuertoCompresor", Profile(0f, 0f, 0.013f, 0f, 0.013f, 0.024f, 0f, 0.024f), 18, new Vector3(x + 0.020f, y + 0.058f, 0.2580f), 'y', silver);
            Rev(t, "PuertoCompresor", Profile(0f, 0f, 0.011f, 0f, 0.011f, 0.024f, 0f, 0.024f), 18, new Vector3(x + 0.048f, y + 0.036f, 0.2580f), 'y', silver);
            // clutch: grooved pulley, the plate with its three springs, centre nut
            VPulley(t, "PoleaCompresor", VAc, 0.4235f, 0.0610f, 2, gloss);
            Rev(t, "PlacaEmbragueAC", Profile(0f, 0f, 0.048f, 0f, 0.048f, 0.005f, 0.020f, 0.008f, 0f, 0.008f), 30, new Vector3(x, y, 0.4520f), 'z', new Color(0.22f, 0.22f, 0.23f));
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2f / 3f; RCube(t, "PlacaEmbragueAC", new Vector3(x + Mathf.Cos(a) * 0.030f, y + Mathf.Sin(a) * 0.030f, 0.4590f), new Vector3(0.034f, 0.012f, 0.004f), steelDark).transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); }
            Stud(t, "TornilloCompresor", new Vector3(x, y, 0.4650f), 0.0170f, 0.0100f, 'z', silver);
            // ears on the bracket, on the side of the engine, and their bolts
            foreach (float ey in new[] { 0.4050f, 0.4950f })
            {
                RCube(t, "OrejaCompresor", new Vector3(0.3620f, ey, 0.3975f), new Vector3(0.0560f, 0.0300f, 0.0110f), alum);
                Bolt(t, "PernoCompresor", new Vector3(0.3500f, ey, 0.4030f), 0.0160f, 'z', silver, 0.030f);
            }
        }

        static void V8Fan(Transform t)
        {
            Color blade = efi ? ePlast2 : new Color(0.30f, 0.31f, 0.33f);
            Vector3 c = new Vector3(VPump.x, VPump.y, 0f);
            // the clutch behind it, with its cooling fins
            Rev(t, "Embrague", Profile(0f, 0f, 0.040f, 0f, 0.056f, 0.006f, 0.056f, 0.036f, 0.044f, 0.046f, 0f, 0.046f), 32, c + new Vector3(0f, 0f, 0.455f), 'z', alum);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; RCube(t, "EspiralEmbrague", c + new Vector3(Mathf.Cos(a) * 0.049f, Mathf.Sin(a) * 0.049f, 0.482f), new Vector3(0.018f, 0.003f, 0.030f), alum).transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); }
            Rev(t, "CuboVentilador", Profile(0.030f, 0f, 0.068f, 0f, 0.071f, 0.004f, 0.071f, 0.016f, 0.067f, 0.019f, 0.030f, 0.019f, 0.030f, 0f), 36, c + new Vector3(0f, 0f, 0.5010f), 'z', gloss);
            GameObject f = ObjMesh(t, "AspasVentilador", FanBlades(), c + new Vector3(0f, 0f, 0.5110f), Quaternion.identity, blade);
            f.transform.localScale = new Vector3(0.93f, 0.93f, 0.93f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Bolt(t, "PernoVentilador", c + new Vector3(Mathf.Cos(a) * 0.0490f, Mathf.Sin(a) * 0.0490f, 0.5200f), 0.0140f, 'z', silver, 0.0240f);
            }
        }

        // ------------------------------------------------------------------ what you see when a part is missing

        void V8Internal(Transform g)
        {
            boresGO = new GameObject("Cilindros"); boresGO.transform.SetParent(g, false);
            studsGO = new GameObject("PernosCulata"); studsGO.transform.SetParent(g, false);
            rockersGO = new GameObject("Resortes"); rockersGO.transform.SetParent(g, false);
            Color dark = new Color(0.03f, 0.03f, 0.03f);
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(boresGO.transform, s, "BancoCilindros"), st = Bank(studsGO.transform, s, "BancoEsparragos"), r = Bank(rockersGO.transform, s, "BancoResortes");
                for (int i = 0; i < 4; i++)
                {
                    float z = Vz(i, s);
                    Cyl(b, "Camisa", new Vector3(0f, 0.2664f, z), 0.110f, 0.0020f, 'y', dark);
                    ObjMesh(b, "AroCamisa", Geo.Torus(0.056f, 0.0030f, 28, 6), new Vector3(0f, 0.2672f, z), Quaternion.identity, new Color(0.50f, 0.50f, 0.48f));
                    Cyl(b, "AroPiston", new Vector3(0f, 0.2676f, z), 0.100f, 0.0014f, 'y', new Color(0.12f, 0.12f, 0.12f));
                    Cyl(b, "Piston", new Vector3(0f, 0.2684f, z), 0.094f, 0.0014f, 'y', aluminum);
                    foreach (float q in new[] { -1f, 1f })
                    {
                        Rev(r, "ResorteValvula", Profile(0f, 0f, 0.0145f, 0f, 0.0145f, 0.005f, 0.0125f, 0.0075f, 0.0145f, 0.010f, 0.0125f, 0.0125f, 0.0145f, 0.015f, 0.0125f, 0.0175f, 0.0145f, 0.020f, 0.0145f, 0.024f, 0f, 0.024f), 16, new Vector3(s * 0.026f, 0.3645f, z + q * 0.031f), 'y', new Color(0.16f, 0.14f, 0.12f));
                        Cyl(r, "PlatilloValvula", new Vector3(s * 0.026f, 0.3895f, z + q * 0.031f), 0.0220f, 0.0030f, 'y', silver);
                    }
                }
                for (int j = 0; j <= 4; j++)
                    foreach (float x in new[] { -0.084f, 0.084f }) Cyl(st, "HeadStud", new Vector3(x, 0.2720f, Mathf.Clamp(Vs(j, s), -0.330f, 0.272f)), 0.0150f, 0.0160f, 'y', silver);
            }
        }

        // ------------------------------------------------------------------ bolts and what turns

        void V8Fasteners()
        {
            // head bolts: along the inner edge of each head, under the valve covers
            foreach (float s in new[] { -1f, 1f })
            {
                Transform b = Bank(pz[Parts.Head], s, "BancoPernos");
                for (int j = 0; j <= 4; j++) Bolt(b, "PernoCulataWV", new Vector3(-s * 0.0600f, 0.3640f, Mathf.Clamp(Vs(j, s), -0.315f, 0.258f)), 0.0200f, 'y', silver, 0.050f);
            }
            Transform alt = pz[Parts.Alternator].Find("Alternador");
            if (alt != null) Bolt(alt, "PernoOrejaSup", new Vector3(0f, 0.076f, 0.053f), 0.018f, 'z', silver, 0.034f);
            if (batteryGO != null) foreach (float sx in new[] { -1f, 1f }) Clamp(batteryGO.transform, new Vector3(sx * 0.10f, 0.150f, 0.08f), sx);

            fasteners = new List<Fastener>();
            Vector3 fw = Vector3.forward;
            Func<Vector3, Vector3> bank = a => new Vector3(a.x < 0f ? -S45 : S45, S45, 0f), plug = a => V8PlugAxis(a.x < 0f ? -1f : 1f), front = a => fw;
            Add(Parts.Cap, null, "PernoTapa", new[] { "PernoTapa" }, 0.012f, bank, 0.032f, true, true, "bolt");
            Add(Parts.Head, null, "PernoCulataWV", new[] { "PernoCulataWV" }, 0.012f, bank, 0.045f, true, true, "bolt");
            Add(Parts.SparkPlugs, null, "TuercaBujia", null, 0.022f, plug, 0.065f, true, true, "plug");
            Add(Parts.Cables, null, "BotaBujia", new[] { "BotaBujia", "TerminalBota" }, 0.020f, plug, 0.035f, false, false, "clip");
            Add(Parts.Cables, null, "BrocheTapa", new[] { "BrocheTapa", "ArgollaBroche" }, 0.012f, a => efi ? bank(a) : V8Clip(a.x >= VDist.x ? 1f : -1f), 0.014f, false, false, "clip");
            Add(Parts.Alternator, null, "PernoOreja", new[] { "PernoOreja" }, 0.012f, front, 0.030f, true, true, "bolt");
            Add(Parts.Alternator, null, "PernoOrejaSup", new[] { "PernoOrejaSup" }, 0.012f, front, 0.030f, true, true, "bolt");
            Add(Parts.Camshaft, null, "PernoTapaLeva", new[] { "PernoTapaLeva" }, 0.010f, bank, 0.026f, true, true, "bolt");
            Add(Parts.TimingBelt, null, "PernoPinonV8", new[] { "PernoPinonV8" }, 0.010f, front, 0.018f, true, true, "bolt");
            Add(Parts.TimingCover, null, "PernoTapaDist", new[] { "PernoTapaDist" }, 0.010f, front, 0.022f, true, true, "bolt");
            Add(Parts.TimingCover, null, "TornilloPolea", new[] { "TornilloPolea" }, 0.010f, front, 0.034f, true, true, "bolt");      // the last one of the cover: the bolts saved as loose keep their numbers
            Add(Parts.AcCompressor, null, "PernoCompresor", new[] { "PernoCompresor" }, 0.010f, front, 0.026f, true, true, "bolt");
            Add(Parts.Starter, null, "PernoArranque", new[] { "PernoArranque" }, 0.010f, front, 0.024f, true, true, "bolt");
            Add(Parts.Fan, null, "PernoVentilador", new[] { "PernoVentilador" }, 0.010f, front, 0.020f, true, true, "bolt");
            Add(Parts.AccBelt, group.transform, "TornilloTensorAcc", new[] { "TornilloTensorAcc" }, 0.010f, front, 0.016f, true, true, "bolt");
            Add(BatteryPart, null, "AbrazaderaBorne", new[] { "AbrazaderaBorne" }, 0.012f, a => Vector3.up, 0.03f, true, false, "clamp");
        }

        static Dictionary<string, KeyValuePair<Vector2, float>> V8Spinners()
        {
            return new Dictionary<string, KeyValuePair<Vector2, float>>
            {
                { "CrankPulley", Pair(VCrank, 1f) }, { "CrankDamper", Pair(VCrank, 1f) }, { "TornilloPolea", Pair(VCrank, 1f) }, { "PinonCiguenal", Pair(VCrank, 1f) }, { "CuboCiguenal", Pair(VCrank, 1f) },
                { "PoleaAgua", Pair(VPump, 1.47f) },
                { "PoleaCompresor", Pair(VAc, 1.44f) }, { "PlacaEmbragueAC", Pair(VAc, 1.44f) }, { "TornilloCompresor", Pair(VAc, 1.44f) },
                { "PoleaDireccion", Pair(VSteer, 1.70f) }, { "PinonLevas", Pair(VCam, 0.5f) }, { "CuboPinonLevas", Pair(VCam, 0.5f) }, { "AlivianePinon", Pair(VCam, 0.5f) }, { "PuntaLevas", Pair(VCam, 0.5f) },
            };
        }

        // ------------------------------------------------------------------ putting it together

        /// <summary>What is bolted to the vehicle and not to the engine hangs from here: it stays where it is whatever the size of the engine.</summary>
        static void MakeBay(Transform g)
        {
            vBay = new GameObject("WV_Bay").transform;
            vBay.SetParent(g, false);
            vBay.localPosition = vo;
            vBay.localScale = new Vector3(vs, vs, vs);
        }

        /// <summary>Everything of the V8 that goes in the part slots, plus what stays. Called by Build in place of the other engines' pieces.</summary>
        void V8Build(Transform g)
        {
            MakeBay(g);
            V8Locked(g);
            V8Bay(g);
            V8Tied(g);
            for (int i = 0; i < Parts.Count; i++)
            {
                var t = new GameObject(Parts.Names[i]).transform;
                t.SetParent(g, false);
                pz[i] = t;
            }
            for (int i = 0; i < Parts.Turbo; i++) V8Part(pz[i], i, false);
            V8Internal(g);
        }

        /// <summary>One part of the V8, on the engine or as a loose object.</summary>
        static void V8Part(Transform t, int slot, bool prop)
        {
            switch (slot)
            {
                case Parts.Alternator: Alternator(t, prop); break;
                case Parts.SparkPlugs: V8Plugs(t, prop); break;
                case Parts.Cables: if (efi) EfiWires(t, prop); else V8Wires(t, prop); break;
                case Parts.Cap: if (efi) EfiCovers(t, prop); else V8Covers(t, prop); break;
                case Parts.Head: if (efi) EfiHeads(t); else V8Heads(t); break;
                case Parts.Gasket: V8Gaskets(t, prop); break;
                case Parts.Camshaft: V8Rockers(t, prop); break;
                case Parts.TimingBelt: V8Chain(t); break;
                case Parts.TimingCover: V8TimingCover(t); break;
                case Parts.AccBelt: if (efi) EfiBelt(t); else V8Belts(t); break;
                case Parts.AcCompressor: if (efi) EfiAcCompressor(t); else V8AcCompressor(t); break;
                case Parts.Starter: Starter(t); break;
                case Parts.Fan: V8Fan(t); break;
            }
        }

        void V8Attachments(Transform g)
        {
            Attach(g, Parts.Head, "FiltroRedondo", "MangueraSuperior", "AbrazaderaManguera", "MangueraCalefaccion", "LineaNafta", "VacioServo", "VacioDistribuidor", "CableAcelerador", "CanoEscape", "DuctoAire", "AbrazaderaDucto", "MedidorAire");
            Attach(g, Parts.AcCompressor, "LineaACAlta", "LineaACBaja");
            Attach(g, Parts.Starter, "CableArranque");
            Attach(g, Parts.Fan, "ChapaVentilador", "AroVentilador", "LabioAroVentilador");      // the shroud has to come out with the fan
        }
    }
}
