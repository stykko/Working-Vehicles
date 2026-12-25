using System;
using System.Collections.Generic;

/// <summary>Finds which triangle a ray hits first.</summary>
public sealed unsafe class Bvh
{
    struct Node { public float ax, ay, az, bx, by, bz; public int first, count; }
    readonly Node[] nodes; int used; readonly int[] idx; readonly float[] tv; readonly bool[] clear; readonly float[] lo, hi, ce;
    public int[] Order { get { return idx; } }

    public Bvh(List<V3> P, List<int> T, Func<int, bool> seeThrough)
    {
        int n = T.Count / 3; idx = new int[n]; lo = new float[n * 3]; hi = new float[n * 3]; ce = new float[n * 3]; nodes = new Node[Math.Max(2, n * 2)];
        for (int i = 0; i < n; i++)
        {
            idx[i] = i; V3 a = P[T[i * 3]], b = P[T[i * 3 + 1]], c = P[T[i * 3 + 2]];
            for (int k = 0; k < 3; k++) { double x = k == 0 ? a.x : k == 1 ? a.y : a.z, y = k == 0 ? b.x : k == 1 ? b.y : b.z, z = k == 0 ? c.x : k == 1 ? c.y : c.z; lo[i * 3 + k] = (float)Math.Min(x, Math.Min(y, z)) - 1e-5f; hi[i * 3 + k] = (float)Math.Max(x, Math.Max(y, z)) + 1e-5f; ce[i * 3 + k] = 0.5f * (lo[i * 3 + k] + hi[i * 3 + k]); }
        }
        used = 1; Build(0, 0, n, 0); tv = new float[n * 9]; clear = new bool[n];
        for (int i = 0; i < n; i++) { int t = idx[i]; V3 a = P[T[t * 3]], b = P[T[t * 3 + 1]] - a, c = P[T[t * 3 + 2]] - a; int o = i * 9; tv[o] = (float)a.x; tv[o + 1] = (float)a.y; tv[o + 2] = (float)a.z; tv[o + 3] = (float)b.x; tv[o + 4] = (float)b.y; tv[o + 5] = (float)b.z; tv[o + 6] = (float)c.x; tv[o + 7] = (float)c.y; tv[o + 8] = (float)c.z; clear[i] = seeThrough(t); }
    }

    void Build(int at, int first, int count, int depth)
    {
        Node q; q.ax = q.ay = q.az = 1e30f; q.bx = q.by = q.bz = -1e30f; float cx0 = 1e30f, cy0 = 1e30f, cz0 = 1e30f, cx1 = -1e30f, cy1 = -1e30f, cz1 = -1e30f;
        for (int i = first; i < first + count; i++) { int t = idx[i] * 3; q.ax = Math.Min(q.ax, lo[t]); q.ay = Math.Min(q.ay, lo[t + 1]); q.az = Math.Min(q.az, lo[t + 2]); q.bx = Math.Max(q.bx, hi[t]); q.by = Math.Max(q.by, hi[t + 1]); q.bz = Math.Max(q.bz, hi[t + 2]); cx0 = Math.Min(cx0, ce[t]); cx1 = Math.Max(cx1, ce[t]); cy0 = Math.Min(cy0, ce[t + 1]); cy1 = Math.Max(cy1, ce[t + 1]); cz0 = Math.Min(cz0, ce[t + 2]); cz1 = Math.Max(cz1, ce[t + 2]); }
        q.first = first; q.count = count; if (count <= 4 || depth > 56) { nodes[at] = q; return; }
        const int B = 14; float best = float.MaxValue; int axis = -1, cut = 0; float* l = stackalloc float[6 * B]; int* c = stackalloc int[B];
        for (int k = 0; k < 3; k++)
        {
            float a = k == 0 ? cx0 : k == 1 ? cy0 : cz0, b = k == 0 ? cx1 : k == 1 ? cy1 : cz1; if (b - a < 1e-6f) continue; float s = B / (b - a) * 0.9999f; for (int j = 0; j < B; j++) { c[j] = 0; for (int e = 0; e < 3; e++) { l[j * 6 + e] = 1e30f; l[j * 6 + 3 + e] = -1e30f; } }
            for (int i = first; i < first + count; i++) { int t = idx[i] * 3, j = (int)((ce[t + k] - a) * s); c[j]++; for (int e = 0; e < 3; e++) { l[j * 6 + e] = Math.Min(l[j * 6 + e], lo[t + e]); l[j * 6 + 3 + e] = Math.Max(l[j * 6 + 3 + e], hi[t + e]); } }
            for (int p = 1; p < B; p++)
            {
                float cost = 0; for (int side = 0; side < 2; side++) { float x0 = 1e30f, y0 = 1e30f, z0 = 1e30f, x1 = -1e30f, y1 = -1e30f, z1 = -1e30f; int m = 0; for (int j = side == 0 ? 0 : p; j < (side == 0 ? p : B); j++) { if (c[j] == 0) continue; m += c[j]; x0 = Math.Min(x0, l[j * 6]); y0 = Math.Min(y0, l[j * 6 + 1]); z0 = Math.Min(z0, l[j * 6 + 2]); x1 = Math.Max(x1, l[j * 6 + 3]); y1 = Math.Max(y1, l[j * 6 + 4]); z1 = Math.Max(z1, l[j * 6 + 5]); } if (m == 0) { cost = float.MaxValue; break; } float dx = x1 - x0, dy = y1 - y0, dz = z1 - z0; cost += m * (dx * dy + dy * dz + dz * dx); }
                if (cost < best) { best = cost; axis = k; cut = p; }
            }
        }
        int mid; if (axis < 0) mid = first + count / 2; else { float a = axis == 0 ? cx0 : axis == 1 ? cy0 : cz0, b = axis == 0 ? cx1 : axis == 1 ? cy1 : cz1, s = B / (b - a) * 0.9999f; int i = first, j = first + count - 1; while (i <= j) { if ((int)((ce[idx[i] * 3 + axis] - a) * s) < cut) i++; else { int x = idx[i]; idx[i] = idx[j]; idx[j] = x; j--; } } mid = i; if (mid == first || mid == first + count) mid = first + count / 2; }
        int kids = used; used += 2; q.first = kids; q.count = 0; nodes[at] = q; Build(kids, first, mid - first, depth + 1); Build(kids + 1, mid, first + count - mid, depth + 1);
    }

    static float Enter(Node* q, float ox, float oy, float oz, float ix, float iy, float iz, float t)
    {
        float x0 = (q->ax - ox) * ix, x1 = (q->bx - ox) * ix, y0 = (q->ay - oy) * iy, y1 = (q->by - oy) * iy, z0 = (q->az - oz) * iz, z1 = (q->bz - oz) * iz; if (x0 > x1) { float a = x0; x0 = x1; x1 = a; } if (y0 > y1) { float a = y0; y0 = y1; y1 = a; } if (z0 > z1) { float a = z0; z0 = z1; z1 = a; }
        float n = x0 > y0 ? x0 : y0; if (z0 > n) n = z0; float f = x1 < y1 ? x1 : y1; if (z1 < f) f = z1; return f >= n && f > 0 && n < t ? (n > 0 ? n : 0) : 1e30f;
    }

    /// <summary>any = only asks whether something is in the way (glass is not).</summary>
    public bool Hit(V3 o, V3 d, ref float t, out int tri, out float u, out float v, bool any, bool outer = false)
    {
        tri = -1; u = v = 0; float ox = (float)o.x, oy = (float)o.y, oz = (float)o.z, dx = (float)d.x, dy = (float)d.y, dz = (float)d.z; if (Math.Abs(dx) < 1e-9f) dx = 1e-9f; if (Math.Abs(dy) < 1e-9f) dy = 1e-9f; if (Math.Abs(dz) < 1e-9f) dz = 1e-9f; float ix = 1 / dx, iy = 1 / dy, iz = 1 / dz; int* st = stackalloc int[128]; int sp = 0, n = 0;
        fixed (Node* N = nodes) fixed (float* V = tv)
        {
            for (; ; )
            {
                Node* q = N + n;
                if (q->count > 0)
                {
                    for (int i = q->first, e = i + q->count; i < e; i++)
                    {
                        float* p = V + i * 9; float ax = p[3], ay = p[4], az = p[5], bx = p[6], by = p[7], bz = p[8], hx = dy * bz - dz * by, hy = dz * bx - dx * bz, hz = dx * by - dy * bx, det = ax * hx + ay * hy + az * hz; if (det > -1e-14f && det < 1e-14f || outer && det < 0 && !clear[i]) continue;
                        float inv = 1 / det, sx = ox - p[0], sy = oy - p[1], sz = oz - p[2], uu = (sx * hx + sy * hy + sz * hz) * inv; if (uu < 0 || uu > 1) continue; float qx = sy * az - sz * ay, qy = sz * ax - sx * az, qz = sx * ay - sy * ax, vv = (dx * qx + dy * qy + dz * qz) * inv; if (vv < 0 || uu + vv > 1) continue;
                        float tt = (bx * qx + by * qy + bz * qz) * inv; if (tt > 1e-5f && tt < t) { if (any) { if (clear[i]) continue; t = tt; tri = i; return true; } t = tt; tri = i; u = uu; v = vv; }
                    }
                    if (sp == 0) break; n = st[--sp]; continue;
                }
                int l = q->first; float tl = Enter(N + l, ox, oy, oz, ix, iy, iz, t), tr = Enter(N + l + 1, ox, oy, oz, ix, iy, iz, t);
                if (tl < 1e30f && tr < 1e30f) { if (tl < tr) { st[sp++] = l + 1; n = l; } else { st[sp++] = l; n = l + 1; } } else if (tl < 1e30f) n = l; else if (tr < 1e30f) n = l + 1; else { if (sp == 0) break; n = st[--sp]; }
            }
        }
        return tri >= 0;
    }
}