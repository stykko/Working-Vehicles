using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// 1.8.17. The headlights and taillights glow with the vehicle's OWN texture: the triangles of the model that carry the lamp's glass
    /// are found (by where they are and by the colour of the texture under them) and copied a few millimetres in front of the body with
    /// a material that does not depend on the scene's light, brightened. The lit shape is exactly the lamp of the model, for any vehicle,
    /// including models added later. Where the lamps of a model are known, they come from the marks shipped with the mod (Builtin).
    /// </summary>
    internal static class Lamps
    {
        /// <summary>The outside of the body in the vehicle's local space, with texture coordinates and the material of each triangle.</summary>
        public class Body
        {
            public Vector3[] v;
            public Vector2[] uv;
            public int[] t;               // 3 per triangle
            public int[] mat;             // material index per triangle
            public Vector3[] n, c;        // normal and centre per triangle
            public readonly List<Material> mats = new List<Material>();
            public int Tris { get { return t.Length / 3; } }
        }

        public static Body Read(Transform root, GameObject skip)
        {
            var vs = new List<Vector3>(); var uvs = new List<Vector2>(); var ts = new List<int>(); var ms = new List<int>();
            var b = new Body();
            var seen = new HashSet<int>();
            try
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null) continue;
                    if (skip != null && r.transform.IsChildOf(skip.transform)) continue;
                    string nm = r.gameObject.name.ToLowerInvariant();
                    if (nm.Contains("interior") || nm.Contains("wheel") || nm.Contains("tire") || nm.Contains("snow") || nm.StartsWith("wv_") || nm.Contains("lod1") || nm.Contains("lod2")) continue;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    if (!seen.Add(mf.GetInstanceID())) continue;
                    Mesh mesh = mf.sharedMesh;
                    Matrix4x4 m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    Vector3[] v = mesh.vertices;
                    Vector2[] uv = mesh.uv;
                    int baseIx = vs.Count;
                    for (int i = 0; i < v.Length; i++) { vs.Add(m.MultiplyPoint3x4(v[i])); uvs.Add(uv != null && i < uv.Length ? uv[i] : Vector2.zero); }
                    var shared = r.sharedMaterials;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        Material mat = shared != null && shared.Length > 0 ? shared[Mathf.Min(s, shared.Length - 1)] : null;
                        int mi = b.mats.IndexOf(mat);
                        if (mi < 0) { b.mats.Add(mat); mi = b.mats.Count - 1; }
                        int[] tr = mesh.GetTriangles(s);
                        for (int i = 0; i + 2 < tr.Length; i += 3)
                        {
                            ts.Add(tr[i] + baseIx); ts.Add(tr[i + 1] + baseIx); ts.Add(tr[i + 2] + baseIx);
                            ms.Add(mi);
                        }
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Lamps] body: " + e.Message); }
            b.v = vs.ToArray(); b.uv = uvs.ToArray(); b.t = ts.ToArray(); b.mat = ms.ToArray();
            int n = b.Tris;
            b.n = new Vector3[n]; b.c = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = b.v[b.t[3 * i]], bb = b.v[b.t[3 * i + 1]], cc = b.v[b.t[3 * i + 2]];
                b.n[i] = Vector3.Cross(bb - a, cc - a).normalized;
                b.c[i] = (a + bb + cc) / 3f;
            }
            return b;
        }

        /// <summary>First triangle hit by a ray (local space), either side. -1 if none.</summary>
        public static int Ray(Body g, Vector3 o, Vector3 d, float max, out Vector3 point)
        {
            point = o;
            int hit = -1;
            float best = max;
            Vector3[] v = g.v; int[] t = g.t;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], e1 = v[t[i + 1]] - a, e2 = v[t[i + 2]] - a;
                Vector3 p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (det > -1e-9f && det < 1e-9f) continue;
                float inv = 1f / det;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float w = Vector3.Dot(d, q) * inv;
                if (w < 0f || u + w > 1f) continue;
                float tt = Vector3.Dot(e2, q) * inv;
                if (tt < 0.01f || tt >= best) continue;
                best = tt; hit = i / 3;
            }
            if (hit >= 0) point = o + d * best;
            return hit;
        }

        // ------------------------------------------------------------------ texture colours (a small readable copy of each texture)

        static readonly Dictionary<int, Texture2D> copies = new Dictionary<int, Texture2D>();

        static Texture MainTex(Material m)
        {
            if (m == null) return null;
            try { if (m.mainTexture != null) return m.mainTexture; } catch (Exception) { }
            try { if (m.HasProperty("_MainTex")) return m.GetTexture("_MainTex"); } catch (Exception) { }
            return null;
        }

        static Texture2D Copy(Texture src)
        {
            if (src == null) return null;
            Texture2D c;
            int id = src.GetInstanceID();
            if (copies.TryGetValue(id, out c)) return c;
            c = null;
            try
            {
                const int S = 256;
                RenderTexture rt = RenderTexture.GetTemporary(S, S, 0, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                c = new Texture2D(S, S, TextureFormat.RGBA32, false);
                c.ReadPixels(new Rect(0, 0, S, S), 0, 0);
                c.Apply();
                c.wrapMode = TextureWrapMode.Repeat;
                c.hideFlags = HideFlags.DontUnloadUnusedAsset;
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Lamps] reading texture '" + src.name + "': " + e.Message); c = null; }
            copies[id] = c;
            return c;
        }

        /// <summary>Colour of the texture at the middle of a triangle (grey if it cannot be read).</summary>
        public static Color Texel(Body g, int tri)
        {
            Material m = g.mats[g.mat[tri]];
            Texture2D c = Copy(MainTex(m));
            if (c == null) return new Color(0.5f, 0.5f, 0.5f);
            Vector2 uv = (g.uv[g.t[3 * tri]] + g.uv[g.t[3 * tri + 1]] + g.uv[g.t[3 * tri + 2]]) / 3f;
            try { uv = Vector2.Scale(uv, m.mainTextureScale) + m.mainTextureOffset; } catch (Exception) { }
            Color col = c.GetPixelBilinear(uv.x, uv.y);
            try { col *= m.color; } catch (Exception) { }
            return col;
        }

        /// <summary>Colour of the texture at a point of a triangle.</summary>
        public static Color At(Body g, int tri, Vector3 p)
        {
            Material m = g.mats[g.mat[tri]];
            Texture2D c = Copy(MainTex(m));
            if (c == null) return new Color(0.5f, 0.5f, 0.5f);
            Vector2 uv = UvAt(g, tri, p, m);
            return c.GetPixelBilinear(uv.x, uv.y);
        }

        static float Lum(Color c) { return c.r * 0.3f + c.g * 0.55f + c.b * 0.15f; }
        static float Red(Color c) { return c.r - Mathf.Max(c.g, c.b); }

        // ------------------------------------------------------------------ finding a lamp

        /// <summary>
        /// The triangle where a lamp is, guessed near 'near' on the face of the body that looks along 'outward': the brightest glass
        /// (headlight) or the reddest one (taillight) on that side of the vehicle. -1 if nothing looks like a lamp.
        /// </summary>
        public static int Guess(Body g, Vector3 near, Vector3 outward, Vector3 right, bool rear)
        {
            int n = g.Tris;
            float most = -1e9f;
            for (int i = 0; i < n; i++) most = Mathf.Max(most, Vector3.Dot(g.c[i], outward));
            float side = Mathf.Sign(Vector3.Dot(near, right));
            int best = -1;
            float bestScore = -1e9f;
            for (int i = 0; i < n; i++)
            {
                if (Vector3.Dot(g.n[i], outward) < 0.5f) continue;
                if (Vector3.Dot(g.c[i], outward) < most - 0.7f) continue;               // only the front (or rear) face
                if (Mathf.Sign(Vector3.Dot(g.c[i], right)) != side) continue;           // its own side
                if (Mathf.Abs(Vector3.Dot(g.c[i], right)) < 0.2f) continue;             // not the middle (grille, plate)
                Color col = Texel(g, i);
                float q = rear ? Red(col) : Lum(col);
                if (rear ? q < 0.15f : q < 0.42f) continue;
                float score = q - (g.c[i] - near).magnitude * 0.25f;
                if (score > bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        static Shader glowShader;
        static bool glowSearched;

        static Shader GlowShader()
        {
            if (glowSearched) return glowShader;
            glowSearched = true;
            foreach (string s in new[] { "Sprites/Default", "UI/Default", "Unlit/Transparent" })
            {
                Shader sh = Shader.Find(s);
                if (sh != null) { glowShader = sh; break; }
            }
            return glowShader;
        }

        /// <summary>Texture coordinates (with the material's tiling) of a point on a triangle.</summary>
        static Vector2 UvAt(Body g, int tri, Vector3 p, Material m)
        {
            Vector3 a = g.v[g.t[3 * tri]], b = g.v[g.t[3 * tri + 1]], c = g.v[g.t[3 * tri + 2]];
            Vector3 v0 = b - a, v1 = c - a, v2 = p - a;
            float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d11 = Vector3.Dot(v1, v1), d20 = Vector3.Dot(v2, v0), d21 = Vector3.Dot(v2, v1);
            float den = d00 * d11 - d01 * d01;
            float wb = 1f / 3f, wc = 1f / 3f;
            if (Mathf.Abs(den) > 1e-12f) { wb = (d11 * d20 - d01 * d21) / den; wc = (d00 * d21 - d01 * d20) / den; }
            Vector2 uv = g.uv[g.t[3 * tri]] * (1f - wb - wc) + g.uv[g.t[3 * tri + 1]] * wb + g.uv[g.t[3 * tri + 2]] * wc;
            return Tiled(uv, m);
        }

        static Vector2 Tiled(Vector2 uv, Material m)
        {
            try { return Vector2.Scale(uv, m.mainTextureScale) + m.mainTextureOffset; } catch (Exception) { return uv; }
        }

        /// <summary>
        /// 1.8.19. One lamp. If the lamp is its own piece of the model (the pickup's headlight glass: a square of two triangles), the whole
        /// piece lights up in one even colour. If it is only painted on a bigger panel (the pickup's taillights on the tailgate), its shape is
        /// cut out of the texture (Painted).
        /// </summary>
        public static GameObject Lamp(Transform root, Body g, int tri, Vector3 at, Color tint, string name, out string why)
        {
            why = null;
            if (tri < 0) { why = "no seed"; return null; }
            List<int> piece = Piece(g, tri, at);
            if (piece != null) return Flat(root, g, piece, tint, name, out why);
            return Painted(root, g, tri, at, tint, name, out why);
        }

        const float PieceMax = 0.32f;      // a lamp piece fits within this distance of the marked spot

        static long Key(Vector3 p) { return ((long)Mathf.RoundToInt(p.x * 500f) * 73856093L) ^ ((long)Mathf.RoundToInt(p.y * 500f) * 19349663L) ^ ((long)Mathf.RoundToInt(p.z * 500f) * 83492791L); }

        /// <summary>
        /// The lamp's own piece: the seed triangle and the triangles that continue its face (sharing an edge, same plane) or that share a
        /// corner with the same colour, all within PieceMax of the spot. Null if the seed triangle itself is bigger than a lamp (painted lamp).
        /// </summary>
        static List<int> Piece(Body g, int seed, Vector3 at)
        {
            for (int k = 0; k < 3; k++) if ((g.v[g.t[3 * seed + k]] - at).magnitude > PieceMax) return null;
            var corners = new Dictionary<long, List<int>>();
            for (int i = 0; i < g.Tris; i++)
            {
                if (g.mat[i] != g.mat[seed] || (g.c[i] - at).sqrMagnitude > 0.8f * 0.8f) continue;
                for (int k = 0; k < 3; k++)
                {
                    long kk = Key(g.v[g.t[3 * i + k]]);
                    List<int> l;
                    if (!corners.TryGetValue(kk, out l)) { l = new List<int>(); corners[kk] = l; }
                    l.Add(i);
                }
            }
            Color sc = Texel(g, seed);
            var res = new List<int>();
            var seen = new HashSet<int> { seed };
            var open = new Queue<int>();
            open.Enqueue(seed);
            while (open.Count > 0 && res.Count < 200)
            {
                int i = open.Dequeue();
                res.Add(i);
                var shared = new Dictionary<int, int>();
                for (int k = 0; k < 3; k++)
                {
                    List<int> l;
                    if (!corners.TryGetValue(Key(g.v[g.t[3 * i + k]]), out l)) continue;
                    foreach (int j in l) { int n; shared.TryGetValue(j, out n); shared[j] = n + 1; }
                }
                foreach (var kv in shared)
                {
                    int j = kv.Key;
                    if (seen.Contains(j)) continue;
                    bool inside = true;
                    for (int k = 0; k < 3 && inside; k++) inside = (g.v[g.t[3 * j + k]] - at).magnitude <= PieceMax;
                    if (!inside) continue;
                    float dn = Vector3.Dot(g.n[j], g.n[i]);
                    bool ok = kv.Value >= 2 && dn > 0.97f;                                   // the other half of the same face
                    if (!ok && dn > 0.6f)
                    {
                        Color c = Texel(g, j);
                        ok = Mathf.Abs(c.r - sc.r) + Mathf.Abs(c.g - sc.g) + Mathf.Abs(c.b - sc.b) < 0.25f;
                    }
                    if (!ok) continue;
                    seen.Add(j);
                    open.Enqueue(j);
                }
            }
            return res;
        }

        /// <summary>The piece's triangles, a few millimetres out of the body, in one even colour that does not depend on the scene's light.</summary>
        static GameObject Flat(Transform root, Body g, List<int> tris, Color tint, string name, out string why)
        {
            why = null;
            try
            {
                var v = new Vector3[tris.Count * 3]; var uv = new Vector2[tris.Count * 3]; var t = new int[tris.Count * 3];
                for (int i = 0; i < tris.Count; i++)
                {
                    int tr = tris[i];
                    for (int k = 0; k < 3; k++)
                    {
                        v[3 * i + k] = g.v[g.t[3 * tr + k]] + g.n[tr] * 0.004f;
                        uv[3 * i + k] = new Vector2(0.5f, 0.5f);
                        t[3 * i + k] = 3 * i + k;
                    }
                }
                why = "own piece of the model: " + tris.Count + " triangles";
                return Plain(root, v, uv, t, tint, name);
            }
            catch (Exception e) { why = e.Message; return null; }
        }

        /// <summary>These faces in one even colour that does not depend on the scene's light.</summary>
        static GameObject Plain(Transform root, Vector3[] v, Vector2[] uv, int[] t, Color tint, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = t;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            Shader sh = GlowShader();
            Material m = sh != null ? new Material(sh) : new Material(Shader.Find("Unlit/Color"));
            try { m.mainTexture = Texture2D.whiteTexture; } catch (Exception) { }
            try { m.color = tint; } catch (Exception) { }
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        /// <summary>
        /// 1.8.17b. One lamp, cut out of the vehicle's own texture: starting at the point the lamp was found at, the texels of the same
        /// colour around it (a flood fill in the texture, at most ~22 cm of body around) make a small transparent texture where only the lamp
        /// is visible. It is drawn over the triangles around that point, a few millimetres out of the body, bright and unlit. This works
        /// whether the lamp is its own piece of the model or only painted on a flat panel (the pickup's taillights are painted on the
        /// tailgate). A fill that runs over most of the area is paint, not a lamp, and is dropped.
        /// </summary>
        static GameObject Painted(Transform root, Body g, int tri, Vector3 at, Color tint, string name, out string why)
        {
            why = null;
            if (tri < 0) { why = "no seed"; return null; }
            Material src = g.mats[g.mat[tri]];
            Texture tex = MainTex(src);
            if (tex == null) { why = "no texture"; return null; }
            RenderTexture rt = null, prev = RenderTexture.active;
            try
            {
                // size of the copy and texels per metre around the lamp
                float s = Mathf.Min(1f, 2048f / Mathf.Max(tex.width, tex.height));
                int W = Mathf.Max(8, Mathf.RoundToInt(tex.width * s)), H = Mathf.Max(8, Mathf.RoundToInt(tex.height * s));
                float px = 0f, wl = 0f;
                for (int k = 0; k < 3; k++)
                {
                    int i0 = g.t[3 * tri + k], i1 = g.t[3 * tri + (k + 1) % 3];
                    Vector2 du = Tiled(g.uv[i1], src) - Tiled(g.uv[i0], src);
                    px += new Vector2(du.x * W, du.y * H).magnitude;
                    wl += (g.v[i1] - g.v[i0]).magnitude;
                }
                float perM = wl > 1e-5f ? px / wl : 400f;
                int rad = Mathf.Clamp(Mathf.RoundToInt(0.22f * perM), 6, 180);

                Vector2 uvRaw = UvAt(g, tri, at, src);
                Vector2 tile = new Vector2(Mathf.Floor(uvRaw.x), Mathf.Floor(uvRaw.y));
                int sx = Mathf.Clamp(Mathf.FloorToInt((uvRaw.x - tile.x) * W), 0, W - 1), sy = Mathf.Clamp(Mathf.FloorToInt((uvRaw.y - tile.y) * H), 0, H - 1);
                int x0 = Mathf.Max(0, sx - rad), y0 = Mathf.Max(0, sy - rad);
                int nx = Mathf.Min(W, sx + rad + 1) - x0, ny = Mathf.Min(H, sy + rad + 1) - y0;

                rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var part = new Texture2D(nx, ny, TextureFormat.RGBA32, false);
                part.ReadPixels(new Rect(x0, y0, nx, ny), 0, 0);
                part.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt); rt = null;
                var raw = part.GetPixels32();
                var px32 = new Color32[nx * ny];
                for (int i = 0; i < px32.Length; i++) px32[i] = raw[i];
                UnityEngine.Object.Destroy(part);

                // seed colour: the 3x3 texels around the point
                int cx = sx - x0, cy = sy - y0;
                float sr = 0f, sg = 0f, sb = 0f; int sn = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = cx + dx, yy = cy + dy;
                        if (xx < 0 || yy < 0 || xx >= nx || yy >= ny) continue;
                        Color32 c = px32[yy * nx + xx]; sr += c.r; sg += c.g; sb += c.b; sn++;
                    }
                sr /= sn; sg /= sn; sb /= sn;

                // flood fill of the same colour, inside the circle. The tolerance goes down until the fill stops running over the
                // paint around (a dirty or shaded lamp needs a wide one, a lamp painted next to paint of a similar colour a narrow one)
                bool[] inLamp = null;
                int filled = 0;
                float disc = Mathf.PI * rad * rad;
                float usedTol = 0f;
                foreach (float Tol in new[] { 120f, 95f, 75f, 58f, 44f, 32f })
                {
                inLamp = new bool[nx * ny];
                var stack = new Stack<int>();
                stack.Push(cy * nx + cx);
                filled = 0;
                while (stack.Count > 0)
                {
                    int i = stack.Pop();
                    if (inLamp[i]) continue;
                    int x = i % nx, y = i / nx;
                    int ddx = x + x0 - sx, ddy = y + y0 - sy;
                    if (ddx * ddx + ddy * ddy > rad * rad) continue;
                    Color32 c = px32[i];
                    if (Mathf.Abs(c.r - sr) + Mathf.Abs(c.g - sg) + Mathf.Abs(c.b - sb) > Tol) continue;
                    inLamp[i] = true; filled++;
                    if (x > 0) stack.Push(i - 1);
                    if (x < nx - 1) stack.Push(i + 1);
                    if (y > 0) stack.Push(i - nx);
                    if (y < ny - 1) stack.Push(i + nx);
                }
                usedTol = Tol;
                if (filled <= 0.45f * disc) break;
                }
                if (filled < 12) { why = "lamp too small in the texture"; return null; }
                if (filled > 0.45f * disc) { why = "the colour runs over the whole area even with a narrow tolerance (paint, not a lamp): " + filled + " of " + Mathf.RoundToInt(disc) + " texels"; return null; }

                // the lamp alone, everything else transparent (and the border always transparent: the texture is clamped)
                var outPx = new Color32[nx * ny];
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        int i = y * nx + x;
                        bool edge = x == 0 || y == 0 || x == nx - 1 || y == ny - 1;
                        Color32 c = px32[i];
                        outPx[i] = inLamp[i] && !edge ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);   // flat colour (the tint), the lamp's shape
                    }
                var mask = new Texture2D(nx, ny, TextureFormat.RGBA32, false);
                mask.SetPixels32(outPx);
                mask.Apply();
                mask.wrapMode = TextureWrapMode.Clamp;
                mask.filterMode = FilterMode.Bilinear;

                // the triangles around the point, facing the same way, with their texture coordinates moved into the small texture
                Vector3 sn3 = g.n[tri];
                var vs = new List<Vector3>(); var uvs = new List<Vector2>(); var ts = new List<int>();
                float reach = (rad + 2f) / perM + 0.05f;
                for (int i = 0; i < g.Tris; i++)
                {
                    if (g.mat[i] != g.mat[tri]) continue;
                    if (Vector3.Dot(g.n[i], sn3) < 0.6f) continue;
                    bool near = false;
                    for (int k = 0; k < 3 && !near; k++) near = (g.v[g.t[3 * i + k]] - at).sqrMagnitude < reach * reach;
                    if (i != tri && !near && (g.c[i] - at).sqrMagnitude > reach * reach) continue;
                    Vector3 off = g.n[i] * 0.004f;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 u = Tiled(g.uv[g.t[3 * i + k]], src) - tile;
                        vs.Add(g.v[g.t[3 * i + k]] + off);
                        uvs.Add(new Vector2((u.x * W - x0) / nx, (u.y * H - y0) / ny));
                        ts.Add(vs.Count - 1);
                    }
                }
                if (ts.Count == 0) { why = "no triangles around"; return null; }
                var mesh = new Mesh { name = name };
                mesh.vertices = vs.ToArray(); mesh.uv = uvs.ToArray(); mesh.triangles = ts.ToArray();
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                Shader sh = GlowShader();
                Material m = sh != null ? new Material(sh) : new Material(src);
                m.mainTexture = mask;
                try { m.color = tint; } catch (Exception) { }
                mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                why = "cut out of the texture: " + filled + " texels (tolerance " + usedTol + "), " + (ts.Count / 3) + " triangles";
                return go;
            }
            catch (Exception e) { why = e.Message; return null; }
            finally
            {
                if (rt != null) { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
            }
        }
        // ------------------------------------------------------------------ lamps marked in game

        public class Mark { public char kind; public Vector3 p, n; public float w, h; }   // kind: F front, R rear; w, h: half its width and height, if it is a rectangle whose size is known

        /// <summary>
        /// A lamp painted on the front or the rear whose place and size are known: that rectangle (its corners a little cut) of the faces
        /// behind it, a few millimetres out, in one even colour.
        /// </summary>
        public static GameObject Cut(Transform root, Body g, int tri, Mark m, Color tint, string name, out string why)
        {
            why = null;
            float c = Math.Min(m.w, m.h) * 0.25f;
            // the sides of the rectangle and of its corners: inside where a * x + b * y <= d
            var a = new[] { 1f, -1f, 0f, 0f, 0.7071f, 0.7071f, -0.7071f, -0.7071f };
            var b = new[] { 0f, 0f, 1f, -1f, 0.7071f, -0.7071f, 0.7071f, -0.7071f };
            float e = (m.w + m.h - c) * 0.7071f;
            var d = new[] { m.w, m.w, m.h, m.h, e, e, e, e };
            var vs = new List<Vector3>(); var uvs = new List<Vector2>(); var ts = new List<int>();
            float reach = m.w + m.h;
            for (int i = 0; i < g.Tris; i++)
            {
                if (g.mat[i] != g.mat[tri] || Vector3.Dot(g.n[i], g.n[tri]) < 0.6f) continue;
                var poly = new List<Vector3>();
                float z = 99f;
                for (int k = 0; k < 3; k++) { Vector3 q = g.v[g.t[3 * i + k]]; poly.Add(q); z = Math.Min(z, Math.Abs(q.z - m.p.z)); }
                if (z > reach + 0.3f) continue;
                for (int s = 0; s < a.Length && poly.Count > 2; s++)
                {
                    var cut = new List<Vector3>();
                    for (int k = 0; k < poly.Count; k++)
                    {
                        Vector3 p = poly[k], q = poly[(k + 1) % poly.Count];
                        float dp = a[s] * (p.x - m.p.x) + b[s] * (p.y - m.p.y) - d[s], dq = a[s] * (q.x - m.p.x) + b[s] * (q.y - m.p.y) - d[s];
                        if (dp <= 0f) cut.Add(p);
                        if ((dp <= 0f) != (dq <= 0f)) { float t = dp / (dp - dq); cut.Add(new Vector3(p.x + (q.x - p.x) * t, p.y + (q.y - p.y) * t, p.z + (q.z - p.z) * t)); }
                    }
                    poly = cut;
                }
                if (poly.Count < 3) continue;
                int first = vs.Count;
                foreach (Vector3 q in poly) { vs.Add(q + g.n[i] * 0.004f); uvs.Add(new Vector2(0.5f, 0.5f)); }
                for (int k = 2; k < poly.Count; k++) { ts.Add(first); ts.Add(first + k - 1); ts.Add(first + k); }
            }
            if (ts.Count == 0) { why = "nothing of the body there"; return null; }
            why = "its own rectangle: " + (ts.Count / 3) + " triangles";
            return Plain(root, vs.ToArray(), uvs.ToArray(), ts.ToArray(), tint, name);
        }

        public static List<Mark> Of(string family, Body g = null) { return Builtin(family, g); }

        /// <summary>
        /// Lamps marked in game by the author, shipped with the mod. The other colour
        /// variants of the same model use them too: a mark that does not land on a variant's body falls back to the automatic search.
        /// </summary>
        static List<Mark> Builtin(string family, Body g)
        {
            var l = new List<Mark>();
            string f = (family ?? "").ToLowerInvariant();
            if (f.Contains("prisonbus"))
            {
                // the outer lamp of each pair of round headlights, and the outer round lamp of each pair at the bottom of the rear
                l.Add(new Mark { kind = 'F', p = new Vector3(-1.24f, 1.25f, 6.51f), n = new Vector3(0f, 0f, 1f) });
                l.Add(new Mark { kind = 'F', p = new Vector3(1.24f, 1.25f, 6.51f), n = new Vector3(0f, 0f, 1f) });
                l.Add(new Mark { kind = 'R', p = new Vector3(-1.11f, 0.35f, -5.96f), n = new Vector3(0f, 0f, -1f) });
                l.Add(new Mark { kind = 'R', p = new Vector3(1.11f, 0.35f, -5.96f), n = new Vector3(0f, 0f, -1f) });
            }
            else if (OwnCar.OfFamily(f) != null) l.Add(new Mark { kind = 'D', p = OwnCar.OfFamily(f).domeAt, n = Vector3.down });      // the mod's own cars: only the dome light, their lamps come with the model
            else if (f.Contains("sedan"))
            {
                l.Add(new Mark { kind = 'F', p = new Vector3(-0.5632713f, 0.83821f, 2.8365276f), n = new Vector3(0.020841086f, -0.09773141f, 0.9949946f) });
                l.Add(new Mark { kind = 'F', p = new Vector3(0.59603196f, 0.8510114f, 2.8381588f), n = new Vector3(-0.01896367f, -0.09949577f, 0.99485725f) });
                l.Add(new Mark { kind = 'R', p = new Vector3(-0.6730138f, 0.8966685f, -2.492816f), n = new Vector3(7.919205E-07f, 0.3365828f, -0.9416539f) });
                l.Add(new Mark { kind = 'R', p = new Vector3(0.6335738f, 0.8805692f, -2.4985704f), n = new Vector3(0f, 0.33658427f, -0.9416534f) });
            }
            else if (f.Contains("truck"))
            {
                l.Add(new Mark { kind = 'F', p = new Vector3(-0.7387742f, 1.1173359f, 2.662839f), n = new Vector3(-0.29009703f, 0.000103765335f, 0.9569972f) });
                l.Add(new Mark { kind = 'F', p = new Vector3(0.8202145f, 1.1572456f, 2.643149f), n = new Vector3(0.2900972f, 0.000104741724f, 0.95699716f) });
                // the lamps behind are only painted, and the paint of the common blue pickup has them somewhere else: two wide ones low, beside the
                // plate (the others: round ones high, at the corners)
                Vector3 at;
                int k = g != null ? Ray(g, new Vector3(0.45f, 1.1f, -3.4f), Vector3.forward, 1.2f, out at) : -1;
                Material paint = k >= 0 ? g.mats[g.mat[k]] : null;
                if (paint != null && paint.name.StartsWith("OBJ_CarTruck_A01"))
                {
                    l.Add(new Mark { kind = 'R', p = new Vector3(-0.590f, 0.705f, -2.84f), n = new Vector3(0f, 0f, -1f), w = 0.142f, h = 0.046f });
                    l.Add(new Mark { kind = 'R', p = new Vector3(0.600f, 0.705f, -2.84f), n = new Vector3(0f, 0f, -1f), w = 0.142f, h = 0.046f });
                }
                else
                {
                    l.Add(new Mark { kind = 'R', p = new Vector3(-0.84333915f, 1.2594037f, -2.8550053f), n = new Vector3(0.00039505487f, 0.31389174f, -0.94945866f) });
                    l.Add(new Mark { kind = 'R', p = new Vector3(0.84972954f, 1.2526343f, -2.8571963f), n = new Vector3(0f, 0.31826264f, -0.94800264f) });
                }
            }
            return l;
        }
    }
}
