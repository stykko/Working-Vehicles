using System;
using System.Collections.Generic;
using static System.Math;

public static class Nz
{
    static uint H(int x, int y, int z) { unchecked { uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2246822519u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 15; h *= 2654435761u; return h ^ (h >> 16); } }
    public static double V(double x, double y, double z)
    {
        int i = (int)Floor(x), j = (int)Floor(y), k = (int)Floor(z); double u = x - i, v = y - j, w = z - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w); const double q = 1.0 / 4294967295.0;
        double a = H(i, j, k) * (1 - u) + H(i + 1, j, k) * u, b = H(i, j + 1, k) * (1 - u) + H(i + 1, j + 1, k) * u, c = H(i, j, k + 1) * (1 - u) + H(i + 1, j, k + 1) * u, d = H(i, j + 1, k + 1) * (1 - u) + H(i + 1, j + 1, k + 1) * u; return ((a * (1 - v) + b * v) * (1 - w) + (c * (1 - v) + d * v) * w) * q;
    }
    public static double F(double x, double y, double z, int oct = 4) { double s = 0, a = 0.5, t = 0; for (int i = 0; i < oct; i++) { s += a * V(x, y, z); t += a; a *= 0.5; x = x * 2.03 + 3.1; y = y * 2.01 + 7.7; z = z * 2.05 + 1.3; } return s / t; }
}

public static class Land
{
    static double S(double a, double b, double x) { double t = Max(0, Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

    /// <summary>Snow: flat around the car, two tracks behind it, hills far away.</summary>
    public static double H(double x, double z)
    {
        double r = Sqrt(x * x + z * z), far = S(9, 90, r), h = 0.06 + 0.10 * (Nz.F(x * 0.45, 2.2, z * 0.45, 3) - 0.5) * S(2.0, 7, r) + 0.018 * (Nz.F(x * 2.7, 4.4, z * 2.7, 3) - 0.5) + far * 9.0 * (Nz.F(x * 0.017 + 3, 1.1, z * 0.017, 4) - 0.36);
        double wob = 0.10 * Sin(z * 0.16) * S(-3, -14, z), track = S(2.25, 1.9, z) * (1 - S(26, 50, r)), d = Abs(Abs(x - wob) - 0.87); double rut = Exp(-Pow(d / 0.135, 6)), lip = Exp(-Pow((d - 0.20) / 0.06, 2)); double deep = (h + 0.004 - (r < 9 ? 0 : h - 0.07)) * rut * track; return h - deep + 0.022 * lip * track * (0.5 + Nz.V(x * 9, 1, z * 9));
    }

    public static void Ground(Mesh3 m)
    {
        var rs = new List<double>(); double r = 0; while (r < 5.5) { rs.Add(r); r += 0.05; } while (r < 700) { rs.Add(r); r *= 1.045; } const int A = 640; int b = m.P.Count;
        foreach (double q in rs) for (int k = 0; k < A; k++) { double a = 2 * PI * k / A, x = q * Cos(a), z = q * Sin(a); double e = Max(0.02, q * 0.004); m.Add(new V3(x, H(x, z), z), new V3(H(x - e, z) - H(x + e, z), 2 * e, H(x, z - e) - H(x, z + e))); }
        for (int i = 0; i + 1 < rs.Count; i++) for (int k = 0; k < A; k++) { int a0 = b + i * A + k, a1 = b + i * A + (k + 1) % A, b0 = a0 + A, b1 = a1 + A; if (i > 0) m.Tri(a0, a1, b1, Mat.Ground); m.Tri(a0, b1, b0, Mat.Ground); }
    }

    public static void Pines(Mesh3 m)
    {
        var g = new Random(5); int made = 0; for (int n = 0; n < 900 && made < 170; n++) { double a = g.NextDouble() * 2 * PI, r = 15 + 85 * Sqrt(g.NextDouble()), x = r * Cos(a), z = r * Sin(a); if (Nz.F(x * 0.05, 9, z * 0.05, 2) < 0.47) continue; if (Abs(x) < 4.5 && z < 0) continue; Pine(m, g, x, z, 4.5 + 6 * g.NextDouble()); made++; }
    }
    static void Pine(Mesh3 m, Random g, double x, double z, double h)
    {
        double y0 = H(x, z) - 0.1; m.Lathe(new V3(x, y0, z), new V3(0, 1, 0), 8, Mat.Bark, 0, h * 0.022, h * 0.9, h * 0.006); int L = 9 + g.Next(3); double turn = g.NextDouble() * 6;
        for (int k = 0; k < L; k++)
        {
            double t = k / (double)L, y = y0 + h * (0.12 + 0.80 * t), r = h * 0.20 * Pow(1 - t, 0.85) * (0.86 + 0.28 * g.NextDouble()) + 0.05, up = h * 0.15 * (1 - 0.45 * t); const int N = 18; int c = m.Add(new V3(x, y + up, z), new V3(0, 1, 0)), first = m.P.Count;
            for (int i = 0; i < N; i++) { double a = turn + k + 2 * PI * i / N, q = r * ((i & 1) == 0 ? 1.0 : 0.62) * (0.88 + 0.24 * g.NextDouble()); m.Add(new V3(x + q * Cos(a), y - 0.10 * r + ((i & 1) == 0 ? -0.10 * r : 0.05 * r), z + q * Sin(a)), new V3(0.75 * Cos(a), 0.65, 0.75 * Sin(a))); }
            int low = m.Add(new V3(x, y + 0.12 * up, z), new V3(0, -1, 0)); for (int i = 0; i < N; i++) { int p = first + i, q = first + (i + 1) % N; m.Tri(c, q, p, Mat.Pine); m.Tri(low, p, q, Mat.Bark); }
        }
    }
}