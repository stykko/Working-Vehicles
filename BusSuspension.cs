using System;
using System.Collections.Generic;

namespace WorkingVehicles
{
    /// <summary>
    /// Front suspension of the prison bus, in the bus's own space (metres): two frame rails up to the bumper, a leaf spring under each one
    /// sitting on the model's axle (a bar at y 0.55..0.67, z 5.58..5.70), its hanger, shackle and U-bolts, and a shock absorber.
    /// Everything stays below the engine's accessories. Only numbers here: Hood.BusSuspension makes the shapes.
    /// </summary>
    internal static class BusSuspensionShapes
    {
        public const int Frame = 0, Spring = 1, Steel = 2, Rubber = 3, Shock = 4;

        /// <summary>A box (a = center, b = size, pitch in degrees around x) or a round rod from a to b with radius r (sides = 6: a nut).</summary>
        public struct Piece { public bool box; public float ax, ay, az, bx, by, bz, r, pitch; public int color, sides; public string name; }

        static void Box(List<Piece> l, string n, int c, float x, float y, float z, float sx, float sy, float sz, float pitch = 0f)
        { l.Add(new Piece { box = true, name = n, color = c, ax = x, ay = y, az = z, bx = sx, by = sy, bz = sz, pitch = pitch }); }
        static void Rod(List<Piece> l, string n, int c, float x0, float y0, float z0, float x1, float y1, float z1, float r, int sides = 0)
        { l.Add(new Piece { name = n, color = c, ax = x0, ay = y0, az = z0, bx = x1, by = y1, bz = z1, r = r, sides = sides }); }

        const float AxleZ = 5.64f, X = 0.6675f;            // the axle; middle of the rail and the spring
        const float LeafY = 0.722f, Curve = 0.10f;         // main leaf at the axle; how much it curves up toward the ends
        const float LeftIn = 0.085f;                       // the model's left wheel sits 11 cm further in than the right one: room for it to steer
        static float Leaf(float dz) { return LeafY + Curve * dz * dz; }

        public static List<Piece> All()
        {
            var l = new List<Piece>();
            foreach (float s in new[] { -1f, 1f })
            {
                int first = l.Count;
                // frame rail: a channel open toward the engine, from the cab to the bumper
                Box(l, "Larguero", Frame, s * 0.6965f, 0.8075f, 5.42f, 0.007f, 0.085f, 1.58f);
                Box(l, "Larguero", Frame, s * 0.6645f, 0.8465f, 5.42f, 0.059f, 0.007f, 1.58f);
                Box(l, "Larguero", Frame, s * 0.6645f, 0.7685f, 5.42f, 0.059f, 0.007f, 1.58f);
                // bracket from the engine mount to the rail
                Box(l, "SoporteMotor", Frame, s * 0.530f, 0.743f, 5.38f, 0.200f, 0.030f, 0.13f);
                Box(l, "SoporteMotor", Frame, s * 0.632f, 0.790f, 5.38f, 0.010f, 0.110f, 0.13f);

                // leaf spring: five leaves, each one shorter and under the one before
                float[] half = { 0.50f, 0.42f, 0.33f, 0.24f, 0.15f };
                for (int i = 0; i < half.Length; i++)
                {
                    int n = Math.Max(2, (int)Math.Ceiling(half[i] / 0.06f) * 2);
                    float dz = 2f * half[i] / n;
                    for (int j = 0; j < n; j++)
                    {
                        float a = -half[i] + j * dz, b = a + dz, slope = (Leaf(b) - Leaf(a)) / dz;
                        Box(l, "Ballesta", Spring, s * X, (Leaf(a) + Leaf(b)) * 0.5f - i * 0.0105f, AxleZ + (a + b) * 0.5f,
                            0.055f, 0.0095f, dz * 1.03f, -(float)(Math.Atan(slope) * 180.0 / Math.PI));
                    }
                }
                // rebound clips around the leaves
                foreach (float dz in new[] { -0.27f, 0.27f })
                    Box(l, "GrapaBallesta", Steel, s * X, Leaf(dz) - 0.012f, AxleZ + dz, 0.062f, 0.040f, 0.022f, -(float)(Math.Atan(2f * Curve * dz) * 180.0 / Math.PI));

                // front end: the eye in its hanger, bolted to the rail; back end: the shackle that lets the spring stretch
                float zf = AxleZ + 0.50f, zr = AxleZ - 0.50f, ye = Leaf(0.50f);
                Rod(l, "OjoBallesta", Spring, s * (X - 0.028f), ye, zf, s * (X + 0.028f), ye, zf, 0.0135f);
                Rod(l, "OjoBallesta", Spring, s * (X - 0.028f), ye, zr, s * (X + 0.028f), ye, zr, 0.0135f);
                foreach (float k in new[] { -1f, 1f })
                {
                    float xp = s * X + k * 0.0385f;
                    Box(l, "SoporteBallesta", Frame, xp, 0.772f, zf, 0.008f, 0.090f, 0.070f);
                    Box(l, "Gemela", Steel, xp, 0.772f, zr - 0.012f, 0.008f, 0.086f, 0.034f, -25f);
                }
                Rod(l, "PernoBallesta", Steel, s * (X - 0.050f), ye, zf, s * (X + 0.050f), ye, zf, 0.0085f, 6);
                Rod(l, "PernoBallesta", Steel, s * (X - 0.050f), ye, zr, s * (X + 0.050f), ye, zr, 0.0085f, 6);
                Rod(l, "PernoBallesta", Steel, s * (X - 0.050f), 0.798f, zr - 0.024f, s * (X + 0.050f), 0.798f, zr - 0.024f, 0.0085f, 6);

                // the spring on the axle: seat, plate on top and the U-bolts with their nuts
                Box(l, "AsientoBallesta", Steel, s * X, 0.668f, AxleZ, 0.080f, 0.016f, 0.150f);
                Box(l, "PlacaBallesta", Steel, s * X, 0.733f, AxleZ, 0.094f, 0.011f, 0.170f);
                foreach (float kx in new[] { -1f, 1f })
                    foreach (float kz in new[] { -1f, 1f })
                    {
                        float x = s * X + kx * 0.037f, z = AxleZ + kz * 0.071f;
                        Rod(l, "AbarconBallesta", Steel, x, 0.566f, z, x, 0.756f, z, 0.0062f);
                        Rod(l, "TuercaAbarcon", Steel, x, 0.7385f, z, x, 0.7495f, z, 0.0115f, 6);
                    }

                // shock absorber: from the axle (behind it) up to the side of the rail
                const float xs = 0.747f, y0 = 0.625f, z0 = 5.530f, y1 = 0.822f, z1 = 5.405f;
                Box(l, "SoporteAmortiguador", Steel, s * xs, y0, 5.560f, 0.030f, 0.044f, 0.070f);
                Func<float, float> ay = t => y0 + (y1 - y0) * t, az = t => z0 + (z1 - z0) * t;
                Rod(l, "CuerpoAmortiguador", Shock, s * xs, ay(0.08f), az(0.08f), s * xs, ay(0.55f), az(0.55f), 0.0225f);
                Rod(l, "VastagoAmortiguador", Steel, s * xs, ay(0.50f), az(0.50f), s * xs, ay(0.95f), az(0.95f), 0.0080f);
                Rod(l, "GuardapolvoAmortiguador", Rubber, s * xs, ay(0.60f), az(0.60f), s * xs, ay(0.93f), az(0.93f), 0.0260f);
                Rod(l, "BujeAmortiguador", Rubber, s * (xs - 0.018f), y0, z0, s * (xs + 0.018f), y0, z0, 0.0170f);
                Rod(l, "BujeAmortiguador", Rubber, s * (xs - 0.018f), y1, z1, s * (xs + 0.018f), y1, z1, 0.0170f);
                Rod(l, "PernoAmortiguador", Steel, s * 0.698f, y1, z1, s * (xs + 0.028f), y1, z1, 0.0085f, 6);
                Rod(l, "PernoAmortiguador", Steel, s * (xs - 0.026f), y0, z0, s * (xs + 0.028f), y0, z0, 0.0085f, 6);

                // rivets of the brackets on the outer side of the rail
                foreach (float z in new[] { 4.80f, 5.31f, 5.45f, 6.115f, 6.165f })
                    foreach (float y in new[] { 0.790f, 0.828f })
                        Rod(l, "RemacheLarguero", Steel, s * 0.699f, y, z, s * 0.7045f, y, z, 0.0070f);

                if (s < 0f) for (int i = first; i < l.Count; i++) { Piece p = l[i]; p.ax += LeftIn; if (!p.box) p.bx += LeftIn; l[i] = p; }
            }
            return l;
        }
    }
}