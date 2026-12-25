using System;
using System.Collections.Generic;
using System.Numerics;

namespace SoundLab
{
    /// <summary>Gas flow building blocks: pipes solved along their length, volumes, and flow through valves and throttles.</summary>
    static class Gas
    {
        public const double R = 287.0, Patm = 101325.0, Tatm = 268.0;      // a cold day

        /// <summary>Mass flow (kg/s) through an opening from a reservoir at p1, T1 to a lower pressure p2.</summary>
        public static double Orifice(double p1, double T1, double p2, double g, double area)
        {
            if (area <= 0 || p1 <= p2) return 0;
            double pr = p2 / p1, crit = Math.Pow(2 / (g + 1), g / (g - 1));
            double lin = 1;
            if (pr < crit) pr = crit;
            else if (pr > 0.99) { lin = (1 - pr) / 0.01; pr = 0.99; }       // no infinite slope around zero flow
            double f = Math.Sqrt(2 * g / (g - 1) * (Math.Pow(pr, 2 / g) - Math.Pow(pr, (g + 1) / g)));
            return area * p1 / Math.Sqrt(R * T1) * f * lin;
        }
    }

    /// <summary>A closed volume (plenum, collector, filter box): mass and energy, no motion.</summary>
    sealed class Volume
    {
        public double V, g, m, E, Tw, Loss;                                 // Loss: W/K to the walls
        public double p { get { return (g - 1) * E / V; } }
        public double r { get { return m / V; } }
        public double T { get { return (g - 1) * E / (m * Gas.R); } }
        public Volume(double v, double gam, double p0, double T0, double tw, double loss) { V = v; g = gam; m = p0 * v / (Gas.R * T0); E = p0 * v / (g - 1); Tw = tw; Loss = loss; }
        public void Add(double dm, double dE) { m += dm; E += dE; }
        public void Cool(double dt) { if (Loss > 0) E -= Loss * (T - Tw) * dt; }
    }

    /// <summary>
    /// A pipe: density, speed and pressure along its length (quasi one-dimensional Euler equations; second-order MUSCL-Hancock scheme with the
    /// HLLC flux). Its section may change, so mufflers are just wide stretches of the same pipe.
    /// </summary>
    sealed class Duct
    {
        public readonly int N; public readonly double Dx, G;
        public readonly double[] A, Af, Dia, Fric, Drag, Tw, Hot;
        public readonly double[] r, u, p;
        readonly double[] q1, q2, q3, rm, um, pm, rp, up, pp;
        public readonly double[] F1, F2, F3;                                // flux through each face, per area
        public readonly List<Turb> Turbs = new List<Turb>();

        /// <summary>Turbulence at a cell: pressure fluctuations proportional to the dynamic pressure of the flow.</summary>
        public sealed class Turb { public int cell; public double gain; public float[] noise; }

        /// <summary>'shape': pairs of (length, diameter) one after the other; a pair of diameters makes a cone.</summary>
        public Duct(double dx, double g, double T0, double p0, params Piece[] shape)
        {
            G = g;
            double L = 0; foreach (Piece s in shape) L += s.L;
            N = Math.Max(4, (int)Math.Round(L / dx)); Dx = L / N;
            int M = N + 1 + 2 * W;                                          // room for whole vectors: the cells past the end stay at rest
            A = new double[M]; Dia = new double[M]; Fric = new double[M]; Drag = new double[M]; Tw = new double[M]; Hot = new double[M];
            Af = new double[M]; F1 = new double[M]; F2 = new double[M]; F3 = new double[M];
            r = new double[M]; u = new double[M]; p = new double[M]; q1 = new double[M]; q2 = new double[M]; q3 = new double[M];
            rm = new double[M]; um = new double[M]; pm = new double[M]; rp = new double[M]; up = new double[M]; pp = new double[M];
            for (int i = 0; i < M; i++) { A[i] = 1; Dia[i] = 1; Tw[i] = 300; rm[i] = rp[i] = 1; pm[i] = pp[i] = 1e5; Rest(i); }
            for (int i = 0; i < N; i++)
            {
                double x = (i + 0.5) * Dx; Piece s = shape[shape.Length - 1]; double at = 0;
                foreach (Piece t in shape) { if (x < at + t.L) { s = t; break; } at += t.L; }
                double k = Math.Max(0, Math.Min(1, (x - at) / s.L)), d = s.D0 + (s.D1 - s.D0) * k;
                Dia[i] = d; A[i] = Math.PI * 0.25 * d * d; Fric[i] = s.Friction; Drag[i] = s.Drag; Tw[i] = s.Wall; Hot[i] = s.Heat;
                r[i] = p0 / (Gas.R * T0); u[i] = 0; p[i] = p0;
                q1[i] = r[i]; q2[i] = 0; q3[i] = p[i] / (G - 1);
            }
            Af[0] = A[0]; Af[N] = A[N - 1];
            for (int i = 1; i < N; i++)
            {
                double a = Math.Min(A[i - 1], A[i]), b = Math.Max(A[i - 1], A[i]);
                Af[i] = b > 1.6 * a ? a : 0.5 * (a + b);                     // a step: the opening is the narrow one; a cone: the mean
            }
        }

        public int CellAt(double x) { return Math.Max(0, Math.Min(N - 1, (int)(x / Dx))); }

        static readonly int W = Vector<double>.Count;
        void Rest(int i) { r[i] = 1; u[i] = 0; p[i] = 1e5; q1[i] = 1; q2[i] = 0; q3[i] = 1e5 / (G - 1); }

        static Vector<double> At(double[] a, int i) { return new Vector<double>(a, i); }
        static Vector<double> Lim(Vector<double> a, Vector<double> b)                              // van Leer
        {
            Vector<double> ab = a * b;
            return Vector.ConditionalSelect(Vector.GreaterThan(ab, Vector<double>.Zero), new Vector<double>(2) * ab / (a + b), Vector<double>.Zero);
        }

        static void Hllc(double rl, double ul, double pl, double rr, double ur, double pr, double g, out double f1, out double f2, out double f3)
        {
            double cl = Math.Sqrt(g * pl / rl), cr = Math.Sqrt(g * pr / rr);
            double sl = Math.Min(ul - cl, ur - cr), sr = Math.Max(ul + cl, ur + cr);
            double El = pl / (g - 1) + 0.5 * rl * ul * ul, Er = pr / (g - 1) + 0.5 * rr * ur * ur;
            if (sl >= 0) { f1 = rl * ul; f2 = rl * ul * ul + pl; f3 = ul * (El + pl); return; }
            if (sr <= 0) { f1 = rr * ur; f2 = rr * ur * ur + pr; f3 = ur * (Er + pr); return; }
            double ss = (pr - pl + rl * ul * (sl - ul) - rr * ur * (sr - ur)) / (rl * (sl - ul) - rr * (sr - ur));
            if (ss >= 0)
            {
                double k = rl * (sl - ul) / (sl - ss);
                double e = k * (El / rl + (ss - ul) * (ss + pl / (rl * (sl - ul))));
                f1 = rl * ul + sl * (k - rl); f2 = rl * ul * ul + pl + sl * (k * ss - rl * ul); f3 = ul * (El + pl) + sl * (e - El);
            }
            else
            {
                double k = rr * (sr - ur) / (sr - ss);
                double e = k * (Er / rr + (ss - ur) * (ss + pr / (rr * (sr - ur))));
                f1 = rr * ur + sr * (k - rr); f2 = rr * ur * ur + pr + sr * (k * ss - rr * ur); f3 = ur * (Er + pr) + sr * (e - Er);
            }
        }

        /// <summary>The flux through the inner faces (the two ends are set by what is connected there).</summary>
        public void Inside(double dt)
        {
            Vector<double> h = new Vector<double>(0.5 * dt / Dx), g = new Vector<double>(G), half = new Vector<double>(0.5), low = new Vector<double>(0.3), zero = Vector<double>.Zero;
            for (int i = 1; i < N - 1; i += W)
            {
                Vector<double> R0 = At(r, i), U0 = At(u, i), P0 = At(p, i), a0 = At(Af, i), a1 = At(Af, i + 1);
                Vector<double> dr = Lim(R0 - At(r, i - 1), At(r, i + 1) - R0), du = Lim(U0 - At(u, i - 1), At(u, i + 1) - U0), dp = Lim(P0 - At(p, i - 1), At(p, i + 1) - P0);
                Vector<double> ax = (a1 - a0) / At(A, i); ax = Vector.ConditionalSelect(Vector.LessThan(Vector.Abs(ax), low), ax, zero);
                Vector<double> dv = du + U0 * ax;
                Vector<double> rs = R0 - h * (U0 * dr + R0 * dv), us = U0 - h * (U0 * du + dp / R0), ps = P0 - h * (U0 * dp + g * P0 * dv);
                Vector<long> ok = Vector.BitwiseAnd(Vector.GreaterThan(rs, low * R0), Vector.GreaterThan(ps, low * P0));
                rs = Vector.ConditionalSelect(ok, rs, R0); us = Vector.ConditionalSelect(ok, us, U0); ps = Vector.ConditionalSelect(ok, ps, P0);
                dr = half * Vector.ConditionalSelect(ok, dr, zero); du = half * Vector.ConditionalSelect(ok, du, zero); dp = half * Vector.ConditionalSelect(ok, dp, zero);
                (rs - dr).CopyTo(rm, i); (us - du).CopyTo(um, i); (ps - dp).CopyTo(pm, i);
                (rs + dr).CopyTo(rp, i); (us + du).CopyTo(up, i); (ps + dp).CopyTo(pp, i);
            }
            foreach (int e in ends) { rm[e] = rp[e] = r[e]; um[e] = up[e] = u[e]; pm[e] = pp[e] = p[e]; }      // first order next to the ends
            double e1 = F1[N], e2 = F2[N], e3 = F3[N];
            Vector<double> gm = new Vector<double>(1 / (G - 1));
            for (int i = 1; i < N; i += W)
            {
                Vector<double> rl = At(rp, i - 1), ul = At(up, i - 1), pl = At(pp, i - 1), rr = At(rm, i), ur = At(um, i), pr = At(pm, i);
                Vector<double> cl = Vector.SquareRoot(g * pl / rl), cr = Vector.SquareRoot(g * pr / rr);
                Vector<double> sl = Vector.Min(ul - cl, ur - cr), sr = Vector.Max(ul + cl, ur + cr);
                Vector<double> ml = rl * ul, mr = rr * ur, El = pl * gm + half * ml * ul, Er = pr * gm + half * mr * ur;
                Vector<double> kl = rl * (sl - ul), kr = rr * (sr - ur);
                Vector<double> ss = (pr - pl + ml * (sl - ul) - mr * (sr - ur)) / (kl - kr);
                Vector<long> left = Vector.GreaterThanOrEqual(ss, zero);
                // the side the contact wave leaves behind; beyond the sonic speed its own flux alone (s = 0)
                Vector<double> r0 = Vector.ConditionalSelect(left, rl, rr), u0 = Vector.ConditionalSelect(left, ul, ur), p0 = Vector.ConditionalSelect(left, pl, pr);
                Vector<double> E0 = Vector.ConditionalSelect(left, El, Er), k0 = Vector.ConditionalSelect(left, kl, kr), sw = Vector.ConditionalSelect(left, sl, sr);
                Vector<double> s = Vector.ConditionalSelect(left, Vector.Min(sl, zero), Vector.Max(sr, zero));
                Vector<double> k = k0 / (sw - ss), m0 = r0 * u0;
                Vector<double> e0 = k * (E0 / r0 + (ss - u0) * (ss + p0 / k0));
                (m0 + s * (k - r0)).CopyTo(F1, i); (m0 * u0 + p0 + s * (k * ss - m0)).CopyTo(F2, i); (u0 * (E0 + p0) + s * (e0 - E0)).CopyTo(F3, i);
            }
            F1[N] = e1; F2[N] = e2; F3[N] = e3;
        }
        int[] ends { get { return endCells ?? (endCells = new[] { 0, N - 1 }); } }
        int[] endCells;

        public void Advance(double dt, long n)
        {
            double g = G;
            for (int t = 0; t < Turbs.Count; t++)
            {
                Turb s = Turbs[t]; int i = s.cell;
                q2[i] += dt / Dx * s.gain * 0.5 * r[i] * u[i] * u[i] * s.noise[n % s.noise.Length];
            }
            Vector<double> kd = new Vector<double>(dt / Dx), vdt = new Vector<double>(dt), one = Vector<double>.One, two = new Vector<double>(2), half = new Vector<double>(0.5), gm = new Vector<double>(g - 1);
            Vector<double> Rg = new Vector<double>(Gas.R), cp8 = new Vector<double>(0.125 * g / (g - 1) * Gas.R), eight = new Vector<double>(8), four = new Vector<double>(4 * dt), rmin = new Vector<double>(0.02), pmin = new Vector<double>(2000);
            for (int i = 0; i < N; i += W)
            {
                Vector<double> a0 = At(Af, i), a1 = At(Af, i + 1), k = kd / At(A, i), P0 = At(p, i), R0 = At(r, i), dia = At(Dia, i), fr = At(Fric, i);
                Vector<double> m = At(q1, i) - k * (a1 * At(F1, i + 1) - a0 * At(F1, i));
                Vector<double> j = At(q2, i) - k * (a1 * At(F2, i + 1) - a0 * At(F2, i) - P0 * (a1 - a0));
                Vector<double> e = At(q3, i) - k * (a1 * At(F3, i + 1) - a0 * At(F3, i));
                m = Vector.Max(m, rmin);
                Vector<double> au = Vector.Abs(j / m);
                j /= one + vdt * (fr * au / (two * dia) + At(Drag, i));
                Vector<double> hw = (fr * cp8 * R0 * au + eight) * At(Hot, i);
                e -= four * hw * (P0 / (R0 * Rg) - At(Tw, i)) / dia;
                Vector<double> v = j / m, ke = half * j * v, pn = Vector.Max(gm * (e - ke), pmin);
                e = pn / gm + ke;
                m.CopyTo(q1, i); j.CopyTo(q2, i); e.CopyTo(q3, i); m.CopyTo(r, i); v.CopyTo(u, i); pn.CopyTo(p, i);
            }
            for (int i = N; i < N + W; i++) Rest(i);
        }

        // ---- the ends

        /// <summary>An end on a volume. 'last' = the far end. Returns mass and energy (per second) that go INTO the volume.</summary>
        public void ToVolume(bool last, Volume v, double open, out double dm, out double dE)
        {
            int f = last ? N : 0, i = last ? N - 1 : 0;
            Af[f] = A[i] * open;
            if (last) Hllc(r[i], u[i], p[i], v.r, 0, v.p, G, out F1[f], out F2[f], out F3[f]);
            else Hllc(v.r, 0, v.p, r[i], u[i], p[i], G, out F1[f], out F2[f], out F3[f]);
            double s = (last ? 1 : -1) * Af[f];
            dm = s * F1[f]; dE = s * F3[f];
        }

        /// <summary>An end behind a small opening (valve, throttle) to a reservoir at p1, T1, g1. Returns the mass flow INTO the pipe and its energy.</summary>
        public void ThroughOpening(bool last, double p1, double T1, double g1, double area, out double dm, out double dE)
        {
            int f = last ? N : 0, i = last ? N - 1 : 0;
            Af[f] = A[i];
            double T0 = p[i] / (r[i] * Gas.R), cp1 = g1 / (g1 - 1) * Gas.R, cp0 = G / (G - 1) * Gas.R;
            dm = p1 >= p[i] ? Gas.Orifice(p1, T1, p[i], g1, area) : -Gas.Orifice(p[i], T0, p1, G, area);
            if (Relaxed) { dm = 0.5 * (dm + held); held = dm; }                // a wide opening next to a small pressure step would flip back and forth every step
            dE = dm >= 0 ? dm * cp1 * T1 : dm * (cp0 * T0 + 0.5 * u[i] * u[i]);
            double s = last ? -1 : 1, j = s * dm / Af[f];                      // mass flux along +x
            double rf = dm >= 0 ? p[i] / (Gas.R * T1) : r[i];
            F1[f] = j; F2[f] = p[i] + j * j / rf; F3[f] = s * dE / Af[f];
        }

        double uLow, held;
        public bool Relaxed;

        /// <summary>The far end open to the air (with the air's own inertia and what is lost as sound). Returns the mass flow going out.</summary>
        public double Open(double dt, double Ta)
        {
            int i = N - 1; double c = Math.Sqrt(G * p[i] / r[i]), rc = r[i] * c;
            double tau = 0.61 * 0.5 * Dia[i] / c, al = dt / (tau + dt);
            double uf = (u[i] + (p[i] - Gas.Patm) / rc + (1 - al) * uLow) / (2 - al);
            double pf = Gas.Patm + rc * (1 - al) * (uf - uLow);
            uLow += al * (uf - uLow);
            uf = Math.Max(-0.95 * c, Math.Min(0.95 * c, uf));
            double rf = uf >= 0 ? r[i] * Math.Pow(Math.Max(0.2, pf / p[i]), 1 / G) : pf / (Gas.R * Ta);
            F1[N] = rf * uf; F2[N] = rf * uf * uf + pf; F3[N] = uf * (pf * G / (G - 1) + 0.5 * rf * uf * uf);
            Af[N] = A[i];
            MouthSpeed = uf;
            return F1[N] * Af[N];
        }
        public double MouthSpeed;
    }

    /// <summary>A stretch of pipe.</summary>
    struct Piece
    {
        public double L, D0, D1, Friction, Drag, Wall, Heat;
        public Piece(double l, double d, double wall, double friction = 0.03, double drag = 0, double heat = 1) { L = l; D0 = D1 = d; Wall = wall; Friction = friction; Drag = drag; Heat = heat; }
        public static Piece Cone(double l, double d0, double d1, double wall) { var p = new Piece(l, d0, wall); p.D1 = d1; return p; }
    }
}
