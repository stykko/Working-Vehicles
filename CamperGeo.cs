using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>A rectangle of a texture atlas, in UV (0..1, v up).</summary>
    internal struct R
    {
        public float u0, v0, u1, v1;

        /// <summary>From a pixel rectangle (origin top-left) of a square atlas of side S. Inset a little so mipmaps do not bleed.</summary>
        public static R Px(int x0, int y0, int x1, int y1, int S = 1024)
        {
            float k = 2.5f;
            return new R { u0 = (x0 + k) / S, u1 = (x1 - k) / S, v0 = 1f - (y1 - k) / S, v1 = 1f - (y0 + k) / S };
        }

        public float U(float t) { return u0 + (u1 - u0) * t; }
        public float V(float t) { return v0 + (v1 - v0) * t; }
    }

    /// <summary>A box (center and size) with a name: colliders and the spots the player can use (door, bed, cupboards...).</summary>
    internal struct BoxSpec
    {
        public string tag;
        public Vector3 c, s;
        public BoxSpec(string tag, Vector3 c, Vector3 s) { this.tag = tag; this.c = c; this.s = s; }
    }

    /// <summary>Mesh under construction: vertices, normals, uvs and one triangle list per material.</summary>
    internal class MeshData
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int>[] sub;

        public MeshData(int subs)
        {
            sub = new List<int>[subs];
            for (int i = 0; i < subs; i++) sub[i] = new List<int>();
        }

        /// <summary>Quad: corner o, edges ru (texture u) and rv (texture v). It faces Cross(rv, ru).</summary>
        public void Face(Vector3 o, Vector3 ru, Vector3 rv, R r, int s)
        {
            Vector3 nn = Vector3.Cross(rv, ru).normalized;
            int b = v.Count;
            v.Add(o); v.Add(o + ru); v.Add(o + ru + rv); v.Add(o + rv);
            for (int i = 0; i < 4; i++) n.Add(nn);
            uv.Add(new Vector2(r.u0, r.v0)); uv.Add(new Vector2(r.u1, r.v0)); uv.Add(new Vector2(r.u1, r.v1)); uv.Add(new Vector2(r.u0, r.v1));
            List<int> t = sub[s];
            t.Add(b); t.Add(b + 3); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 1);
        }

        /// <summary>Convex polygon with its own uvs, facing 'normal' (the winding is fixed here if needed).</summary>
        public void Poly(Vector3[] p, Vector2[] uvs, Vector3 normal, int s)
        {
            Vector3 nn = normal.normalized;
            int b = v.Count;
            for (int i = 0; i < p.Length; i++) { v.Add(p[i]); n.Add(nn); uv.Add(uvs[i]); }
            bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), nn) < 0f;
            List<int> t = sub[s];
            for (int i = 1; i + 1 < p.Length; i++)
            {
                if (!flip) { t.Add(b); t.Add(b + i); t.Add(b + i + 1); }
                else { t.Add(b); t.Add(b + i + 1); t.Add(b + i); }
            }
        }

        /// <summary>Box facing out. Rects in the order +X, -X, +Y, -Y, +Z, -Z (null entry = face left out).</summary>
        public void Box(Vector3 c, Vector3 size, R?[] f, int s)
        {
            Vector3 h = size * 0.5f;
            float x0 = c.x - h.x, x1 = c.x + h.x, y0 = c.y - h.y, y1 = c.y + h.y, z0 = c.z - h.z, z1 = c.z + h.z;
            if (f[0].HasValue) Face(new Vector3(x1, y0, z0), new Vector3(0, 0, size.z), new Vector3(0, size.y, 0), f[0].Value, s);
            if (f[1].HasValue) Face(new Vector3(x0, y0, z1), new Vector3(0, 0, -size.z), new Vector3(0, size.y, 0), f[1].Value, s);
            if (f[2].HasValue) Face(new Vector3(x0, y1, z0), new Vector3(size.x, 0, 0), new Vector3(0, 0, size.z), f[2].Value, s);
            if (f[3].HasValue) Face(new Vector3(x1, y0, z0), new Vector3(-size.x, 0, 0), new Vector3(0, 0, size.z), f[3].Value, s);
            if (f[4].HasValue) Face(new Vector3(x1, y0, z1), new Vector3(-size.x, 0, 0), new Vector3(0, size.y, 0), f[4].Value, s);
            if (f[5].HasValue) Face(new Vector3(x0, y0, z0), new Vector3(size.x, 0, 0), new Vector3(0, size.y, 0), f[5].Value, s);
        }

        public void Box(Vector3 c, Vector3 size, R all, int s) { Box(c, size, new R?[] { all, all, all, all, all, all }, s); }

        /// <summary>Box given by its two corners.</summary>
        public void BoxMM(float x0, float y0, float z0, float x1, float y1, float z1, R?[] f, int s)
        {
            Box(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), f, s);
        }

        public void BoxMM(float x0, float y0, float z0, float x1, float y1, float z1, R all, int s)
        {
            BoxMM(x0, y0, z0, x1, y1, z1, new R?[] { all, all, all, all, all, all }, s);
        }
    }

    /// <summary>Where the motorhome goes on a given truck (in the truck's own space: x right, y up, z forward).</summary>
    internal class CamperFit
    {
        public float hw = 0.95f;      // half width of the body
        public float zRear = -2.55f;  // rear end of the bed
        public float zCab = 0.0f;     // back wall of the cab
        public float yRoof = 1.80f;   // cab roof
        public float yRail = 1.25f;   // bed rails
        public float yBed = 0.95f;    // bed floor

        // derived sizes of the shell
        public float X { get { return hw + 0.04f; } }
        public float Xi { get { return hw - 0.13f; } }
        public float ZR { get { return zRear - 0.10f; } }
        public float ZC { get { return zCab - 0.03f; } }
        public float YT { get { return yRoof + 0.80f; } }
        public float YOB { get { return yRoof + 0.07f; } }
        public float ZNB { get { return ZC + 0.78f; } }
        public float ZNT { get { return ZC + 1.08f; } }

        public override string ToString()
        {
            return "hw " + hw.ToString("0.00") + ", rear z " + zRear.ToString("0.00") + ", cab z " + zCab.ToString("0.00") + ", roof y " + yRoof.ToString("0.00") + ", rails y " + yRail.ToString("0.00") + ", bed y " + yBed.ToString("0.00");
        }
    }

    /// <summary>
    /// The motorhome, built from code: the shell that goes on the truck, its interior (a room of its own, like any house of the game)
    /// and the kit item. Plain geometry only (no game types), so the preview tool (tools\CamperTool) can draw exactly the same thing.
    /// </summary>
    internal static class CamperGeo
    {
        // ---------------------------------------------------------------- exterior atlas (camper_ext.png, 1024 x 1024)
        public static readonly R E_SIDE = R.Px(0, 0, 1024, 384);
        public static readonly R E_PLANK = R.Px(0, 384, 512, 640);
        public static readonly R E_ROOF = R.Px(512, 384, 1024, 640);
        public static readonly R E_DOOR = R.Px(0, 640, 256, 1024);
        public static readonly R E_GLASS = R.Px(256, 640, 384, 768);
        public static readonly R E_TRIM = R.Px(384, 640, 512, 768);
        public static readonly R E_RED = R.Px(256, 768, 320, 832);
        public static readonly R E_AMBER = R.Px(320, 768, 384, 832);
        public static readonly R E_SNOW = R.Px(384, 768, 512, 896);
        public static readonly R E_UNDER = R.Px(512, 640, 768, 768);
        public static readonly R E_VENT = R.Px(768, 640, 1024, 768);
        public static readonly R E_DARK = R.Px(512, 768, 1024, 896);
        public static readonly R E_WFRAME = R.Px(512, 896, 768, 1024);     // window frames: weathered grey-brown wood
        public static readonly R E_SASH = R.Px(768, 896, 1024, 1024);      // window sashes and muntins: dark red-brown paint
        public static readonly R E_STRAP = R.Px(256, 832, 384, 1024);
        public static readonly R E_KITLBL = R.Px(384, 896, 512, 1024);

        // ---------------------------------------------------------------- interior atlas (camper_int.png, 1024 x 1024)
        public static readonly R I_FLOOR = R.Px(0, 0, 512, 512);
        public static readonly R I_WALL = R.Px(512, 0, 1024, 512);
        public static readonly R I_CEIL = R.Px(0, 512, 256, 768);
        public static readonly R I_CAB = R.Px(256, 512, 512, 768);       // (unused since 1.2.0) now the window frame wood:
        public static readonly R I_WFRAME = R.Px(256, 512, 512, 768);
        public static readonly R I_SASH = R.Px(512, 512, 640, 640);       // window sashes and muntins (was the counter)
        public static readonly R I_COUNTER = R.Px(512, 512, 640, 640);
        public static readonly R I_METAL = R.Px(640, 512, 768, 640);
        public static readonly R I_COOK = R.Px(640, 640, 768, 768);
        public static readonly R I_PILLOW = R.Px(512, 640, 640, 768);
        public static readonly R I_BLANKET = R.Px(768, 512, 1024, 768);
        public static readonly R I_RUG = R.Px(0, 768, 256, 1024);
        public static readonly R I_CUSH = R.Px(256, 768, 512, 896);
        public static readonly R I_TRIM = R.Px(256, 896, 512, 1024);
        public static readonly R I_DOOR = R.Px(512, 768, 768, 1024);
        public static readonly R I_STOVE = R.Px(768, 768, 896, 896);
        public static readonly R I_DWOOD = R.Px(896, 768, 1024, 896);
        public static readonly R I_BRASS = R.Px(768, 896, 896, 1024);
        public static readonly R I_SHIELD = R.Px(896, 896, 1024, 1024);

        // ---------------------------------------------------------------- light atlas (camper_win.png, 256 x 256): drawn without shading
        public static readonly R W_WIN = R.Px(0, 0, 256, 256, 256);      // one frosted pane (each pane of a window maps all of it)
        public static readonly R W_FIRE = R.Px(0, 128, 128, 256, 256);
        public static readonly R W_LAMP = R.Px(128, 128, 256, 256, 256);

        // ---------------------------------------------------------------- box of nails (camper_nails.png, 256 x 256)
        public static readonly R N_LABEL = R.Px(0, 0, 256, 128, 256);
        public static readonly R N_SIDE = R.Px(0, 128, 128, 256, 256);
        public static readonly R N_END = R.Px(128, 128, 256, 256, 256);

        // materials of the meshes
        public const int SubMain = 0, SubLight = 1, SubFire = 2;

        // ---------------------------------------------------------------- exterior

        /// <summary>The shell. Sub-mesh 0 only (exterior atlas). Also returns its colliders.</summary>
        public static MeshData Exterior(CamperFit f, List<BoxSpec> colliders)
        {
            var m = new MeshData(1);
            float X = f.X, Xi = f.Xi, zR = f.ZR, zC = f.ZC, yR = f.yRail, yT = f.YT, yOB = f.YOB, zNB = f.ZNB, zNT = f.ZNT;

            // side profile (z, y), counter-clockwise: bottom rear, bottom front, up the front wall, under the overcab, nose, roof
            var P = new Vector2[] { new Vector2(zR, yR), new Vector2(zC, yR), new Vector2(zC, yOB), new Vector2(zNB, yOB), new Vector2(zNT, yT), new Vector2(zR, yT) };
            R[] edge = { E_UNDER, E_PLANK, E_UNDER, E_PLANK, E_ROOF, E_PLANK };
            for (int i = 0; i < P.Length; i++)
            {
                Vector2 a = P[i], b = P[(i + 1) % P.Length];
                Vector2 d = b - a;
                Vector3 nn = new Vector3(0f, -d.x, d.y).normalized;     // outward normal of a counter-clockwise profile
                R r = edge[i];
                var pts = new[] { new Vector3(-X, a.y, a.x), new Vector3(X, a.y, a.x), new Vector3(X, b.y, b.x), new Vector3(-X, b.y, b.x) };
                var uvs = new[] { new Vector2(r.u0, r.v0), new Vector2(r.u1, r.v0), new Vector2(r.u1, r.v1), new Vector2(r.u0, r.v1) };
                if (i == 4) uvs = new[] { new Vector2(r.u0, r.v1), new Vector2(r.u1, r.v1), new Vector2(r.u1, r.v0), new Vector2(r.u0, r.v0) };
                m.Poly(pts, uvs, nn, SubMain);
            }
            // the two sides: the main box (a rectangle) and the overcab (a quad), mapped together on the painted side panel
            float zMin = zR, zMax = zNT;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * X;
                Vector3 nn = new Vector3(side, 0f, 0f);
                System.Func<float, float, Vector2> UV = (z, y) => new Vector2(E_SIDE.U((z - zMin) / (zMax - zMin)), E_SIDE.V((y - yR) / (yT - yR)));
                m.Poly(new[] { new Vector3(x, yR, zR), new Vector3(x, yR, zC), new Vector3(x, yT, zC), new Vector3(x, yT, zR) },
                       new[] { UV(zR, yR), UV(zC, yR), UV(zC, yT), UV(zR, yT) }, nn, SubMain);
                m.Poly(new[] { new Vector3(x, yOB, zC), new Vector3(x, yOB, zNB), new Vector3(x, yT, zNT), new Vector3(x, yT, zC) },
                       new[] { UV(zC, yOB), UV(zNB, yOB), UV(zNT, yT), UV(zC, yT) }, nn, SubMain);
            }

            // lower part, inside the bed
            m.BoxMM(-Xi, f.yBed, f.zRear + 0.06f, Xi, yR, zC, E_DARK, SubMain);

            // rear door with its handle and a step plate
            float dy0 = yR + 0.05f, dy1 = yT - 0.12f;
            m.Face(new Vector3(-0.33f, dy0, zR - 0.006f), new Vector3(0.66f, 0f, 0f), new Vector3(0f, dy1 - dy0, 0f), E_DOOR, SubMain);
            m.Box(new Vector3(0.235f, dy0 + (dy1 - dy0) * 0.45f, zR - 0.03f), new Vector3(0.11f, 0.03f, 0.04f), E_TRIM, SubMain);
            m.Box(new Vector3(0.235f, dy0 + (dy1 - dy0) * 0.45f, zR - 0.015f), new Vector3(0.03f, 0.05f, 0.02f), E_TRIM, SubMain);

            // ladder at the rear, right of the door
            for (int k = -1; k <= 1; k += 2)
                m.Box(new Vector3(0.66f + k * 0.13f, (yR + yT + 0.06f) * 0.5f, zR - 0.05f), new Vector3(0.035f, yT + 0.06f - yR, 0.035f), E_TRIM, SubMain);
            for (float y = yR + 0.2f; y < yT; y += 0.28f)
                m.Box(new Vector3(0.66f, y, zR - 0.05f), new Vector3(0.26f, 0.025f, 0.025f), E_TRIM, SubMain);
            for (int k = -1; k <= 1; k += 2)
                m.Box(new Vector3(0.66f + k * 0.13f, yT - 0.15f, zR - 0.025f), new Vector3(0.03f, 0.03f, 0.05f), E_TRIM, SubMain);

            // lights: red at the back, amber marker lights on the front
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(k * (X - 0.09f), yT - 0.09f, zR - 0.015f), new Vector3(0.11f, 0.06f, 0.03f), E_RED, SubMain);
                m.Box(new Vector3(k * (X - 0.09f), yR + 0.12f, zR - 0.015f), new Vector3(0.08f, 0.12f, 0.03f), E_RED, SubMain);
                m.Box(new Vector3(k * (X - 0.10f), yT + 0.025f, zNT - 0.06f), new Vector3(0.07f, 0.05f, 0.05f), E_AMBER, SubMain);
            }

            // corner trims
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * X;
                m.Box(new Vector3(x, (yR + yT) * 0.5f, zR), new Vector3(0.05f, yT - yR + 0.04f, 0.05f), E_TRIM, SubMain);
                m.Box(new Vector3(x, yT, (zR + zNT) * 0.5f - 0.02f), new Vector3(0.05f, 0.05f, zNT - zR + 0.02f), E_TRIM, SubMain);
                m.Box(new Vector3(x, (yR + yOB) * 0.5f, zC), new Vector3(0.05f, yOB - yR, 0.05f), E_TRIM, SubMain);
                m.Box(new Vector3(x, yOB, (zC + zNB) * 0.5f), new Vector3(0.05f, 0.05f, zNB - zC), E_TRIM, SubMain);
                m.Box(new Vector3(x, yR, (zR + zC) * 0.5f), new Vector3(0.05f, 0.04f, zC - zR), E_TRIM, SubMain);
                // tie-downs to the bed
                m.Box(new Vector3(k * (X - 0.06f), yR - 0.13f, zR + 0.35f), new Vector3(0.035f, 0.26f, 0.035f), E_TRIM, SubMain);
                m.Box(new Vector3(k * (X - 0.06f), yR - 0.13f, zC - 0.30f), new Vector3(0.035f, 0.26f, 0.035f), E_TRIM, SubMain);
            }

            // side windows (front part of the main box) and the two little windows of the nose
            float wz0 = zC - 0.88f, wz1 = zC - 0.26f, wy0 = yR + 0.33f, wy1 = yT - 0.27f;
            for (int k = -1; k <= 1; k += 2)
                PaneWindow(m, new Vector3(k * X, (wy0 + wy1) * 0.5f, (wz0 + wz1) * 0.5f), new Vector3(k, 0f, 0f), Vector3.up, wz1 - wz0, wy1 - wy0,
                           Panes(wz1 - wz0, 0.28f, 3), Panes(wy1 - wy0, 0.30f, 3), E_GLASS, SubMain, E_SASH, E_WFRAME, SubMain, 0.06f, 0.04f, true);
            {
                Vector3 a = new Vector3(0f, yOB, zNB), b = new Vector3(0f, yT, zNT);
                Vector3 dir = b - a;
                Vector3 nn = Vector3.Cross(Vector3.right, dir).normalized;     // points forward / down (out of the nose)
                if (nn.z < 0f) nn = -nn;
                for (int k = -1; k <= 1; k += 2)
                {
                    float xa = k < 0 ? -0.62f : 0.12f, xb = k < 0 ? -0.12f : 0.62f;
                    Vector3 p0 = a + dir * 0.30f + nn * 0.006f, p1 = a + dir * 0.82f + nn * 0.006f;
                    m.Poly(new[] { new Vector3(xa, p0.y, p0.z), new Vector3(xb, p0.y, p0.z), new Vector3(xb, p1.y, p1.z), new Vector3(xa, p1.y, p1.z) },
                           new[] { new Vector2(E_GLASS.u0, E_GLASS.v0), new Vector2(E_GLASS.u1, E_GLASS.v0), new Vector2(E_GLASS.u1, E_GLASS.v1), new Vector2(E_GLASS.u0, E_GLASS.v1) }, nn, SubMain);
                }
            }

            // roof: vent and the stovepipe of the stove inside
            m.Box(new Vector3(0f, yT + 0.045f, zR + 1.05f), new Vector3(0.50f, 0.09f, 0.50f), new R?[] { E_TRIM, E_TRIM, E_VENT, null, E_TRIM, E_TRIM }, SubMain);
            m.Box(new Vector3(X - 0.32f, yT + 0.20f, zR + 0.45f), new Vector3(0.11f, 0.40f, 0.11f), E_TRIM, SubMain);
            m.Box(new Vector3(X - 0.32f, yT + 0.42f, zR + 0.45f), new Vector3(0.20f, 0.03f, 0.20f), E_TRIM, SubMain);

            colliders.Add(new BoxSpec("shell", new Vector3(0f, (yR + yT) * 0.5f, (zR + zC) * 0.5f), new Vector3(2f * X, yT - yR, zC - zR)));
            colliders.Add(new BoxSpec("overcab", new Vector3(0f, (yOB + yT) * 0.5f, (zC + zNT) * 0.5f - 0.1f), new Vector3(2f * X, yT - yOB, zNT - zC - 0.2f)));
            colliders.Add(new BoxSpec("tub", new Vector3(0f, (f.yBed + yR) * 0.5f, (f.zRear + 0.06f + zC) * 0.5f), new Vector3(2f * Xi, yR - f.yBed, zC - f.zRear - 0.06f)));
            return m;
        }

        /// <summary>Snow on the roof (shown with the vehicle's snow).</summary>
        public static MeshData RoofSnow(CamperFit f)
        {
            var m = new MeshData(1);
            float X = f.X;
            m.Box(new Vector3(0f, f.YT + 0.04f, (f.ZR + f.ZNT) * 0.5f), new Vector3(2f * X - 0.10f, 0.08f, f.ZNT - f.ZR - 0.14f), E_SNOW, SubMain);
            return m;
        }

        /// <summary>The middle of the rear door (truck space) and its outward direction.</summary>
        public static Vector3 DoorPoint(CamperFit f) { return new Vector3(0f, (f.yRail + f.YT) * 0.5f, f.ZR - 0.02f); }

        // ---------------------------------------------------------------- interior (a room of its own)

        public const float RW = 2.3f, RL = 4.4f, RH = 2.1f;
        static float HX { get { return RW * 0.5f; } }
        static float HZ { get { return RL * 0.5f; } }

        /// <summary>
        /// The over-cab bunk alcove, the "fold" of the body that goes over the cab: a raised floor in front of the room, full width,
        /// open toward the room. Sized for the game's beds (the mod measures them): 'depth' forward, 'floorY' its floor above the room's
        /// floor, 'clear' the free height above it. The room's ceiling goes up if the bed needs it.
        /// </summary>
        internal class Alcove
        {
            public float depth = 1.55f, floorY = 1.0f, clear = 1.1f;
            public float H { get { return Mathf.Max(RH, floorY + clear); } }

            /// <summary>An alcove where a bed of that size (length, height, width in metres) fits with a few centimetres to spare.</summary>
            public static Alcove For(float bedL, float bedH, float bedW)
            {
                var a = new Alcove();
                bedL = Mathf.Clamp(bedL, 1.6f, 2.7f); bedW = Mathf.Clamp(bedW, 0.7f, 2.0f); bedH = Mathf.Clamp(bedH, 0.3f, 1.5f);
                // across the room if it fits (like the real ones), else lengthwise
                a.depth = bedL + 0.10f <= RW ? bedW + 0.14f : bedL + 0.14f;
                a.clear = bedH + 0.18f;
                // the floor at the height of a cab roof, lower if the bed is tall (the room never under 2.1 m)
                a.floorY = Mathf.Clamp(RH - a.clear, 0.85f, 1.10f);
                return a;
            }

            public override string ToString() { return "depth " + depth.ToString("0.00") + " m, floor at " + floorY.ToString("0.00") + " m, free height " + clear.ToString("0.00") + " m, ceiling " + H.ToString("0.00") + " m"; }
        }

        /// <summary>
        /// The inside of the motorhome: EMPTY on purpose (floor, ceiling, walls, the door, the windows and the over-cab bunk alcove), so
        /// the player furnishes it with whatever they want, like any house of the game. Origin: middle of the floor; +z toward the cab,
        /// -z toward the door. Sub-meshes: 0 = shaded (interior atlas), 1 = windows (light atlas, unshaded), 2 = unused.
        /// 'spots' gets the colliders ("col" walls, "floor" floors), the door ("door") and where the player appears ("spawn").
        /// </summary>
        public static MeshData Interior(List<BoxSpec> spots, Alcove a = null)
        {
            if (a == null) a = new Alcove();
            var m = new MeshData(3);
            float hx = HX, hz = HZ, H = a.H, D = a.depth, fy = a.floorY, ze = hz + D;     // ze: end wall of the alcove

            // floor, ceiling (over the alcove too), side walls (along the alcove too), rear wall
            m.Face(new Vector3(-hx, 0f, -hz), new Vector3(RW, 0f, 0f), new Vector3(0f, 0f, RL), I_FLOOR, SubMain);
            m.Face(new Vector3(hx, H, -hz), new Vector3(-RW, 0f, 0f), new Vector3(0f, 0f, RL + D), I_CEIL, SubMain);
            m.Face(new Vector3(-hx, 0f, -hz), new Vector3(0f, 0f, RL), new Vector3(0f, H, 0f), I_WALL, SubMain);            // left
            m.Face(new Vector3(hx, 0f, hz), new Vector3(0f, 0f, -RL), new Vector3(0f, H, 0f), I_WALL, SubMain);             // right
            m.Face(new Vector3(hx, 0f, -hz), new Vector3(-RW, 0f, 0f), new Vector3(0f, H, 0f), I_WALL, SubMain);            // rear (door wall)
            // front wall: only up to the alcove's floor (above it the room opens into the alcove)
            m.Face(new Vector3(-hx, 0f, hz), new Vector3(RW, 0f, 0f), new Vector3(0f, fy - 0.08f, 0f), I_WALL, SubMain);

            // the alcove: its floor (a thick slab with a lip), side walls, end wall
            m.Face(new Vector3(-hx, fy, hz), new Vector3(RW, 0f, 0f), new Vector3(0f, 0f, D), I_FLOOR, SubMain);
            m.BoxMM(-hx, fy - 0.08f, hz - 0.06f, hx, fy + 0.03f, hz + 0.02f, new R?[] { null, null, I_DWOOD, I_DWOOD, null, I_DWOOD }, SubMain);   // front lip
            m.Face(new Vector3(-hx, fy, hz), new Vector3(0f, 0f, D), new Vector3(0f, H - fy, 0f), I_WALL, SubMain);         // left
            m.Face(new Vector3(hx, fy, ze), new Vector3(0f, 0f, -D), new Vector3(0f, H - fy, 0f), I_WALL, SubMain);         // right
            m.Face(new Vector3(-hx, fy, ze), new Vector3(RW, 0f, 0f), new Vector3(0f, H - fy, 0f), I_WALL, SubMain);        // end
            // a beam across the opening, at the ceiling
            m.BoxMM(-hx, H - 0.10f, hz - 0.05f, hx, H, hz + 0.05f, new R?[] { null, null, null, I_DWOOD, I_DWOOD, I_DWOOD }, SubMain);

            // skirting, ceiling trim and roof beams (part of the building, not furniture)
            R?[] trimX = { I_TRIM, I_TRIM, I_TRIM, null, I_TRIM, I_TRIM };
            m.BoxMM(-hx, 0f, -hz, -hx + 0.03f, 0.09f, hz, trimX, SubMain);
            m.BoxMM(hx - 0.03f, 0f, -hz, hx, 0.09f, hz, trimX, SubMain);
            m.BoxMM(-hx + 0.03f, 0f, hz - 0.03f, hx - 0.03f, 0.09f, hz, trimX, SubMain);
            m.BoxMM(-hx, H - 0.06f, -hz, -hx + 0.04f, H, ze, trimX, SubMain);
            m.BoxMM(hx - 0.04f, H - 0.06f, -hz, hx, H, ze, trimX, SubMain);
            for (float z = -hz + 0.9f; z < hz - 0.5f; z += 1.1f)
                m.BoxMM(-hx, H - 0.05f, z, hx, H, z + 0.07f, new R?[] { null, null, null, I_DWOOD, I_DWOOD, I_DWOOD }, SubMain);
            // a step stool's worth of ladder: two rungs fixed to the front wall, to climb into the bunk
            for (int k = 0; k < 2; k++)
            {
                float y = fy * (0.36f + 0.33f * k);
                m.BoxMM(hx - 0.62f, y - 0.025f, hz - 0.07f, hx - 0.18f, y + 0.025f, hz, I_DWOOD, SubMain);
            }
            for (int k = -1; k <= 1; k += 2)
                m.BoxMM(hx - 0.40f + k * 0.22f - 0.02f, 0f, hz - 0.06f, hx - 0.40f + k * 0.22f + 0.02f, fy - 0.08f, hz, I_DWOOD, SubMain);

            // rear wall: the door (with its window) and its frame
            m.Face(new Vector3(0.36f, 0f, -hz + 0.012f), new Vector3(-0.72f, 0f, 0f), new Vector3(0f, 1.95f, 0f), I_DOOR, SubMain);
            m.BoxMM(-0.42f, 0f, -hz, -0.36f, 2.01f, -hz + 0.05f, I_TRIM, SubMain);
            m.BoxMM(0.36f, 0f, -hz, 0.42f, 2.01f, -hz + 0.05f, I_TRIM, SubMain);
            m.BoxMM(-0.42f, 1.95f, -hz, 0.42f, 2.01f, -hz + 0.05f, I_TRIM, SubMain);
            PaneWindow(m, new Vector3(0f, 1.50f, -hz + 0.012f), new Vector3(0f, 0f, 1f), Vector3.up, 0.40f, 0.40f, 2, 2, W_WIN, SubLight, I_SASH, I_WFRAME, SubMain, 0.035f, 0.025f, false);
            m.Box(new Vector3(-0.27f, 0.98f, -hz + 0.07f), new Vector3(0.05f, 0.05f, 0.08f), I_BRASS, SubMain);            // door knob
            spots.Add(new BoxSpec("door", new Vector3(0f, 1.0f, -hz + 0.05f), new Vector3(0.72f, 1.95f, 0.1f)));
            spots.Add(new BoxSpec("spawn", new Vector3(0f, 0.05f, -hz + 0.85f), Vector3.zero));

            // windows: one on each side of the room, and the two little windows of the nose at the end of the alcove
            SideWindow(m, -1f, -0.70f, 0.30f);
            SideWindow(m, 1f, 0.40f, 1.30f);
            float wy0 = fy + Mathf.Min(0.30f, a.clear * 0.28f), wy1 = Mathf.Min(H - 0.15f, wy0 + 0.40f);
            for (int k = -1; k <= 1; k += 2)
            {
                float xa = k < 0 ? -0.85f : 0.20f, xb = k < 0 ? -0.20f : 0.85f;
                PaneWindow(m, new Vector3((xa + xb) * 0.5f, (wy0 + wy1) * 0.5f, ze), new Vector3(0f, 0f, -1f), Vector3.up, xb - xa, wy1 - wy0,
                           Panes(xb - xa, 0.26f, 3), Panes(wy1 - wy0, 0.28f, 2), W_WIN, SubLight, I_SASH, I_WFRAME, SubMain, 0.055f, 0.045f, true);
            }

            // skylight
            PaneWindow(m, new Vector3(0f, H, -0.45f), new Vector3(0f, -1f, 0f), new Vector3(0f, 0f, 1f), 0.52f, 0.52f, 2, 2, W_WIN, SubLight, I_SASH, I_WFRAME, SubMain, 0.05f, 0.04f, false);

            // the shell: thick colliders all around. Floors are "floor" (the game's ground layer), walls "col".
            float t = 0.3f, L = RL + D;
            spots.Add(new BoxSpec("floor", new Vector3(0f, -t * 0.5f, 0f), new Vector3(RW + 2f * t, t, RL + 2f * t)));
            spots.Add(new BoxSpec("floor", new Vector3(0f, fy - t * 0.5f, hz + D * 0.5f), new Vector3(RW, t, D)));                       // alcove floor
            spots.Add(new BoxSpec("col", new Vector3(0f, H + t * 0.5f, -hz + L * 0.5f), new Vector3(RW + 2f * t, t, L + 2f * t)));        // ceiling
            spots.Add(new BoxSpec("col", new Vector3(-hx - t * 0.5f, H * 0.5f, -hz + L * 0.5f), new Vector3(t, H, L)));
            spots.Add(new BoxSpec("col", new Vector3(hx + t * 0.5f, H * 0.5f, -hz + L * 0.5f), new Vector3(t, H, L)));
            spots.Add(new BoxSpec("col", new Vector3(0f, H * 0.5f, -hz - t * 0.5f), new Vector3(RW, H, t)));                             // rear
            spots.Add(new BoxSpec("col", new Vector3(0f, (fy - t) * 0.5f, hz + t * 0.5f), new Vector3(RW, fy - t, t)));                 // front, under the alcove
            spots.Add(new BoxSpec("col", new Vector3(0f, (fy + H) * 0.5f, ze + t * 0.5f), new Vector3(RW, H - fy, t)));                  // alcove end
            return m;
        }

        /// <summary>A window on the left (side -1) or right (side +1) wall, between z0 and z1, with its frame.</summary>
        static void SideWindow(MeshData m, float side, float z0, float z1)
        {
            float y0 = 0.98f, y1 = 1.58f;
            PaneWindow(m, new Vector3(side * HX, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(-side, 0f, 0f), Vector3.up, z1 - z0, y1 - y0,
                       Panes(z1 - z0, 0.24f, 4), 2, W_WIN, SubLight, I_SASH, I_WFRAME, SubMain, 0.07f, 0.05f, true);
        }

        /// <summary>How many panes across a size: about one every pane metres, at most max.</summary>
        static int Panes(float size, float pane, int max) { return System.Math.Max(1, System.Math.Min(max, (int)(size / pane + 0.5f))); }

        /// <summary>A box between two corners given in any order.</summary>
        static void Slab(MeshData m, Vector3 p, Vector3 q, R r, int s)
        {
            m.BoxMM(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y), Mathf.Max(p.z, q.z), r, s);
        }

        /// <summary>
        /// A window like the game's houses: a thick wooden frame (stepped, so it reads bevelled) with a deeper sill, a painted sash
        /// around the glass, muntins splitting it into cols x rows panes, and each pane mapping the whole frosted-glass picture (every
        /// pane has its own frost, like the game's glass). c is the middle of the opening on the wall surface, nrm points to the
        /// side the window is seen from, up runs along the wall. Must be axis aligned (the bars are boxes).
        /// </summary>
        internal static void PaneWindow(MeshData m, Vector3 c, Vector3 nrm, Vector3 up, float w, float h, int cols, int rows,
                                        R glass, int glassSub, R sash, R frame, int sub, float fw, float fd, bool sill)
        {
            Vector3 N = nrm.normalized, U = up.normalized, A = Vector3.Cross(N, U);
            System.Func<float, float, float, Vector3> P = (a, u, n) => c + A * a + U * u + N * n;
            float hw = w * 0.5f, hh = h * 0.5f, sb = Mathf.Min(0.03f, w * 0.08f), mw = 0.022f, sd = 0.028f;
            float gw = w - 2f * sb, gh = h - 2f * sb;
            float pw = (gw - (cols - 1) * mw) / cols, ph = (gh - (rows - 1) * mw) / rows;
            // glass panes, every other one mirrored so they do not all look alike
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                {
                    float a0 = -hw + sb + i * (pw + mw), u0 = -hh + sb + j * (ph + mw);
                    R g = glass;
                    if (((i + j * 3) & 1) == 1) { g.u0 = glass.u1; g.u1 = glass.u0; }
                    m.Face(P(a0, u0, 0.004f), A * pw, U * ph, g, glassSub);
                }
            // sash around the glass and the muntins
            Slab(m, P(-hw, -hh, 0f), P(hw, -hh + sb, sd), sash, sub);
            Slab(m, P(-hw, hh - sb, 0f), P(hw, hh, sd), sash, sub);
            Slab(m, P(-hw, -hh + sb, 0f), P(-hw + sb, hh - sb, sd), sash, sub);
            Slab(m, P(hw - sb, -hh + sb, 0f), P(hw, hh - sb, sd), sash, sub);
            for (int i = 1; i < cols; i++)
            {
                float a0 = -hw + sb + i * pw + (i - 1) * mw;
                Slab(m, P(a0, -hh + sb, 0f), P(a0 + mw, hh - sb, sd * 0.8f), sash, sub);
            }
            for (int j = 1; j < rows; j++)
            {
                float u0 = -hh + sb + j * ph + (j - 1) * mw;
                Slab(m, P(-hw + sb, u0, 0f), P(hw - sb, u0 + mw, sd * 0.8f), sash, sub);
            }
            // the frame: an outer step and a deeper inner step next to the opening (reads as a bevelled moulding)
            float fo = fw * 0.55f, fi = fw - fo;
            Slab(m, P(-hw - fw, hh + fi, 0f), P(hw + fw, hh + fw, fd * 0.6f), frame, sub);              // top, outer
            Slab(m, P(-hw - fi, hh, 0f), P(hw + fi, hh + fi, fd), frame, sub);                          // top, inner
            Slab(m, P(-hw - fw, -hh - fw, 0f), P(-hw - fi, hh + fi, fd * 0.6f), frame, sub);           // sides, outer
            Slab(m, P(hw + fi, -hh - fw, 0f), P(hw + fw, hh + fi, fd * 0.6f), frame, sub);
            Slab(m, P(-hw - fi, -hh, 0f), P(-hw, hh, fd), frame, sub);                                  // sides, inner
            Slab(m, P(hw, -hh, 0f), P(hw + fi, hh, fd), frame, sub);
            if (sill)
                Slab(m, P(-hw - fw - 0.03f, -hh - fw, 0f), P(hw + fw + 0.03f, -hh, fd + 0.035f), frame, sub);   // sill: wider and deeper
            else
            {
                Slab(m, P(-hw - fw, -hh - fw, 0f), P(hw + fw, -hh - fi, fd * 0.6f), frame, sub);
                Slab(m, P(-hw - fi, -hh - fi, 0f), P(hw + fi, -hh, fd), frame, sub);
            }
        }

        // ---------------------------------------------------------------- kit (the inventory item: the motorhome body, packed)

        /// <summary>A packed crate of panels with two straps. About 0.9 x 0.42 x 0.62 m, standing on y = 0.</summary>
        public static MeshData Kit()
        {
            var m = new MeshData(1);
            float w = 0.90f, h = 0.42f, d = 0.62f;
            m.Box(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), new R?[] { E_KITLBL, E_PLANK, E_ROOF, E_UNDER, E_PLANK, E_PLANK }, SubMain);
            for (int k = -1; k <= 1; k += 2)
                m.Box(new Vector3(k * 0.24f, h * 0.5f, 0f), new Vector3(0.07f, h + 0.012f, d + 0.012f), new R?[] { null, null, E_STRAP, E_STRAP, E_STRAP, E_STRAP }, SubMain);
            m.Box(new Vector3(0f, h + 0.015f, d * 0.5f - 0.03f), new Vector3(0.30f, 0.03f, 0.03f), E_TRIM, SubMain);       // handle
            return m;
        }

        /// <summary>A cardboard box of nails, label on top. About 16 x 7 x 11 cm, standing on y = 0.</summary>
        public static MeshData NailBox()
        {
            var m = new MeshData(1);
            float w = 0.16f, h = 0.07f, d = 0.11f;
            m.Box(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), new R?[] { N_END, N_END, N_LABEL, N_SIDE, N_SIDE, N_SIDE }, SubMain);
            return m;
        }
    }
}
