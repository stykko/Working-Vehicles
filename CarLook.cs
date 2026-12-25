using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// One look of a car of the mod's own: its pieces, its paint, its windows and the face of its gauges. They come inside the mod and are read
    /// the first time they are needed, then kept for the whole game session. All the looks of a car have the same pieces, each in the same
    /// place, so a car that is out there can change from one to another without anything else noticing (Change).
    /// </summary>
    internal sealed class CarLook
    {
        public readonly string tag;                             // "Cadwell_HD": its meshes and materials are named with it
        readonly string binFile, texFile, glassFile, dashFile;
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        Texture2D texPaint, texGlass, texDash, texMph;
        Material matPaint, matGlass, matFace, matFaceDark;

        /// <param name="files">the start of its files' names: name.bin, name.tex, name_glass.png, name_dash.png</param>
        public CarLook(string tag, string files, string tex = null)
        {
            this.tag = tag;
            binFile = files + ".bin"; texFile = tex ?? files + ".tex"; glassFile = files + "_glass.png"; dashFile = files + "_dash.png";
        }

        // ------------------------------------------------------------------ the shapes

        static byte[] Unpack(string file)
        {
            using (Stream st = typeof(CarLook).Assembly.GetManifestResourceStream("WorkingVehicles." + file))
            using (var gz = new GZipStream(st, CompressionMode.Decompress))
            using (var ms = new MemoryStream())
            {
                gz.CopyTo(ms);
                return ms.ToArray();
            }
        }

        void Load()
        {
            Mesh m;
            if (meshes.TryGetValue("body", out m) && m != null) return;
            meshes.Clear();
            float t0 = Time.realtimeSinceStartup;
            int tris = 0;
            using (var br = new BinaryReader(new MemoryStream(Unpack(binFile))))
            {
                if (br.ReadInt32() != 0x57444143) throw new Exception(binFile + ": unknown format");
                int n = br.ReadInt32();
                for (int k = 0; k < n; k++)
                {
                    string name = br.ReadString();
                    bool window = br.ReadBoolean();
                    int nv = br.ReadInt32(), ni = br.ReadInt32();
                    var v = new Vector3[nv]; var nr = new Vector3[nv]; var uv = new Vector2[nv]; var t = new int[ni];
                    for (int i = 0; i < nv; i++) { v[i].x = br.ReadInt16() / 5000f; v[i].y = br.ReadInt16() / 5000f; v[i].z = br.ReadInt16() / 5000f; }
                    for (int i = 0; i < nv; i++) { nr[i].x = br.ReadSByte() / 127f; nr[i].y = br.ReadSByte() / 127f; nr[i].z = br.ReadSByte() / 127f; }
                    for (int i = 0; i < nv; i++) { uv[i].x = br.ReadUInt16() / 65535f; uv[i].y = br.ReadUInt16() / 65535f; }
                    for (int i = 0; i < ni; i++) t[i] = br.ReadUInt16();
                    m = new Mesh { name = tag + "_" + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                    m.vertices = v; m.normals = nr; m.uv = uv;
                    m.SetTriangles(t, 0);
                    m.RecalculateBounds();
                    meshes[name] = m;
                    if (window)
                    {
                        // what is seen has an inner side too, with the glass of the game's sedan (InsideLike); what is felt stays as it was
                        m.name = tag + "_felt_" + name;
                        meshes["felt_" + name] = m;
                        var gv = new Vector3[nv * 2]; var gn = new Vector3[nv * 2]; var gu = new Vector2[nv * 2]; var back = new int[ni];
                        Vector2[] iu = OnSedanGlass(name, uv, t);
                        for (int i = 0; i < nv; i++)
                        {
                            gv[i] = gv[nv + i] = v[i];
                            gn[i] = gn[nv + i] = nr[i];                    // the light comes through it from outside, as in the game's own
                            gu[i] = uv[i]; gu[nv + i] = iu[i];
                        }
                        for (int i = 0; i < ni; i += 3) { back[i] = nv + t[i]; back[i + 1] = nv + t[i + 2]; back[i + 2] = nv + t[i + 1]; }
                        var g = new Mesh { name = tag + "_" + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                        g.vertices = gv; g.normals = gn; g.uv = gu;
                        g.subMeshCount = 2;
                        g.SetTriangles(t, 0); g.SetTriangles(back, 1);
                        g.RecalculateBounds();
                        meshes[name] = g;
                    }
                    if (name.StartsWith("glass_door"))
                    {
                        // a mesh is only felt from its outer side; the window of a door from inside too: looking out of it is looking at the door ("Leave vehicle")
                        var fv = new Vector3[nv * 2]; var ft = new int[ni * 2];
                        for (int i = 0; i < nv; i++)
                        {
                            fv[i] = fv[nv + i] = v[i];
                            fv[nv + i].x -= nr[i].x * 0.003f; fv[nv + i].y -= nr[i].y * 0.003f; fv[nv + i].z -= nr[i].z * 0.003f;
                        }
                        for (int i = 0; i < ni; i += 3)
                        {
                            ft[i] = t[i]; ft[i + 1] = t[i + 1]; ft[i + 2] = t[i + 2];
                            ft[ni + i] = nv + t[i]; ft[ni + i + 1] = nv + t[i + 2]; ft[ni + i + 2] = nv + t[i + 1];
                        }
                        var f = new Mesh { name = tag + "_felt_" + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                        f.vertices = fv;
                        f.SetTriangles(ft, 0);
                        f.RecalculateBounds();
                        if (meshes["felt_" + name] != null) UnityEngine.Object.Destroy(meshes["felt_" + name]);
                        meshes["felt_" + name] = f;
                    }
                    tris += ni / 3;
                }
            }
            MelonLoader.MelonLogger.Msg("[" + tag + "] model read: " + meshes.Count + " pieces, " + tris + " triangles, " + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0") + " ms");
        }

        /// <summary>
        /// Where each point of a window falls in the picture of the glass of the game's sedan, edge on edge: its frost is painted along the edges
        /// of that car's windows (the windshield in the middle of the picture, mirrored; the rear window above; the window of a front door below).
        /// </summary>
        /// <param name="uv">across the window and up, from 0 to 1</param>
        static Vector2[] OnSedanGlass(string name, Vector2[] uv, int[] tri)
        {
            int n = uv.Length;
            var r = new Vector2[n];
            bool front = name == "glass_front";
            if (front || name == "glass_rear")
            {
                var up = new float[n];
                for (int i = 0; i < n; i++)
                {
                    // its lower and upper edges are curved: up is measured between them
                    float u = uv[i].x, lo = 1f, hi = 0f;
                    for (int k = 0; k < n; k++) if (Math.Abs(uv[k].x - u) < 0.03f) { lo = Math.Min(lo, uv[k].y); hi = Math.Max(hi, uv[k].y); }
                    up[i] = hi - lo > 0.1f ? (uv[i].y - lo) / (hi - lo) : uv[i].y;
                    if ((up[i] < 0.01f || up[i] > 0.99f) && uv[i].y > 0.2f && uv[i].y < 0.8f)
                    {
                        // half way up a leaning side (a window much narrower above): its column goes on up to the corner
                        float left = 1f, right = 0f, no;
                        for (int k = 0; k < n; k++) if (uv[k].y > 0.8f) { left = Math.Min(left, uv[k].x); right = Math.Max(right, uv[k].x); }
                        UpAndDown(uv, tri, u, out lo, out no); UpAndDown(uv, tri, Math.Max(left, Math.Min(right, u)), out no, out hi);
                        up[i] = (uv[i].y - lo) / (hi - lo);
                    }
                }
                for (int i = 0; i < tri.Length; i += 3)
                {
                    // a cut corner: with its three points on one edge the picture would be smeared all over it
                    int p = tri[i], q = tri[i + 1], s = tri[i + 2];
                    if (up[p] < 0.001f && up[q] < 0.001f && up[s] < 0.001f) { int m = uv[p].y >= uv[q].y ? p : q; if (uv[s].y > uv[m].y) m = s; up[m] = uv[m].y; }
                    else if (up[p] > 0.999f && up[q] > 0.999f && up[s] > 0.999f) { int m = uv[p].y <= uv[q].y ? p : q; if (uv[s].y < uv[m].y) m = s; up[m] = uv[m].y; }
                }
                for (int i = 0; i < n; i++)
                {
                    float t = up[i], u = uv[i].x;
                    float a = front ? 0.974f - 0.060f * t : 0.012f + 0.110f * t, b = front ? 0.026f + 0.060f * t : 0.986f - 0.110f * t;
                    r[i].x = a + (b - a) * u;
                    float bottom = front ? 0.350f : 0.677f, top = front ? 0.664f : 0.994f - 0.13f * Math.Max(0f, Math.Abs(r[i].x - 0.5f) - 0.21f);
                    r[i].y = bottom + (top - bottom) * t;
                }
                return r;
            }
            // the side windows, like that of a front door: one edge upright, the other leaning
            float lo0, hi0, lo1, hi1;
            Across(uv, tri, 0.02f, out lo0, out hi0); Across(uv, tri, 0.90f, out lo1, out hi1);
            bool uprightHigh = Math.Abs(hi1 - hi0) <= Math.Abs(lo1 - lo0);
            for (int i = 0; i < n; i++)
            {
                // both edges as straight lines: following the rounding of the corners smeared the picture along the upper edge
                float t = uv[i].y;
                float s = uprightHigh ? (1f - uv[i].x) / (1f - lo0 - (lo1 - lo0) * t / 0.9f) : uv[i].x / (hi0 + (hi1 - hi0) * t / 0.9f);
                s = Math.Min(s, 1.04f);
                float lean = t < 0.47f ? 0.430f + 0.128f * t / 0.47f : t < 0.86f ? 0.558f + 0.112f * (t - 0.47f) / 0.39f : 0.670f + 0.070f * (t - 0.86f) / 0.14f;
                r[i].x = 0.990f + (lean + 0.008f - 0.990f) * s;
                r[i].y = 0.010f + 0.322f * t;
            }
            return r;
        }

        /// <summary>From where to where a window goes, from below, at a place across it.</summary>
        static void UpAndDown(Vector2[] uv, int[] tri, float at, out float lo, out float hi)
        {
            var o = new Vector2[uv.Length];
            for (int i = 0; i < o.Length; i++) { o[i].x = uv[i].y; o[i].y = uv[i].x; }
            Across(o, tri, at, out lo, out hi);
        }

        /// <summary>From where to where a window goes at a height.</summary>
        static void Across(Vector2[] uv, int[] tri, float at, out float lo, out float hi)
        {
            lo = 1f; hi = 0f;
            for (int i = 0; i < tri.Length; i++)
            {
                Vector2 a = uv[tri[i]], b = uv[tri[i % 3 == 2 ? i - 2 : i + 1]];
                float d = b.y - a.y;
                if (at < Math.Min(a.y, b.y) - 0.0005f || at > Math.Max(a.y, b.y) + 0.0005f) continue;
                if (Math.Abs(d) < 0.001f) { lo = Math.Min(lo, Math.Min(a.x, b.x)); hi = Math.Max(hi, Math.Max(a.x, b.x)); continue; }
                float x = a.x + (b.x - a.x) * (at - a.y) / d;
                lo = Math.Min(lo, x); hi = Math.Max(hi, x);
            }
        }

        /// <summary>One of its pieces. Null if it has none by that name.</summary>
        public Mesh Piece(string name)
        {
            Mesh m;
            Load();
            return meshes.TryGetValue(name, out m) ? m : null;
        }

        /// <summary>Which of this look's pieces is this mesh? Null if it is not one of them.</summary>
        string NameOf(Mesh m)
        {
            string n = m != null ? m.name : null;
            return n != null && n.Length > tag.Length + 1 && n[tag.Length] == '_' && n.StartsWith(tag, StringComparison.Ordinal) ? n.Substring(tag.Length + 1) : null;
        }

        // ------------------------------------------------------------------ the pictures

        /// <summary>The paint: already compressed for the graphics card, with its small versions.</summary>
        Texture2D Paint()
        {
            if (texPaint != null) return texPaint;
            byte[] raw = Unpack(texFile);
            if (BitConverter.ToInt32(raw, 0) != 0x58545743) throw new Exception(texFile + ": unknown format");
            int w = BitConverter.ToInt32(raw, 4), h = BitConverter.ToInt32(raw, 8);
            var t = new Texture2D(w, h, TextureFormat.DXT1, true, false) { name = tag + "_paint", hideFlags = HideFlags.DontUnloadUnusedAsset };
            GCHandle pin = GCHandle.Alloc(raw, GCHandleType.Pinned);
            try { t.LoadRawTextureData(IntPtr.Add(pin.AddrOfPinnedObject(), 16), raw.Length - 16); }
            finally { pin.Free(); }
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8;
            t.Apply(false, true);
            return texPaint = t;
        }

        static Texture2D Picture(ref Texture2D t, string file)
        {
            if (t != null) return t;
            using (Stream st = typeof(CarLook).Assembly.GetManifestResourceStream("WorkingVehicles." + file))
            using (var ms = new MemoryStream())
            {
                st.CopyTo(ms);
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = file, hideFlags = HideFlags.DontUnloadUnusedAsset };
                ImageConversion.LoadImage(t, ms.ToArray());
                t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8;
            }
            return t;
        }

        // ------------------------------------------------------------------ the materials

        static Shader Find(string name)
        {
            Shader s = Shader.Find(name);
            if (s != null) return s;
            foreach (Shader x in Resources.FindObjectsOfTypeAll<Shader>()) if (x != null && x.name == name) return x;
            return Shader.Find("Legacy Shaders/Diffuse");
        }

        /// <summary>A material of the game's own kind (its fog and light treat the car like the rest), without the other vehicle's pictures.</summary>
        public static Material Like(Material src, string shader, string name, Texture tex)
        {
            Material m = src != null ? new Material(src) : new Material(Find(shader));
            m.name = name;
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (tex != null) m.mainTexture = tex;
            m.mainTextureScale = Vector2.one; m.mainTextureOffset = Vector2.zero;
            if (m.HasProperty("_DetailStrength")) m.SetFloat("_DetailStrength", 0f);
            // the parked vehicles of the game blend their lower part with the snow of the ground they stand on: not one that moves
            if (m.HasProperty("_EnableTerrainMaterialBlending")) m.SetFloat("_EnableTerrainMaterialBlending", 0f);
            try { m.DisableKeyword("_ENABLETERRAINMATERIALBLENDING_ON"); } catch (Exception) { }
            return m;
        }

        /// <summary>The donor's snow, as a copy of our own: the game may unload the original with its region.</summary>
        public static Material Snow(Material src, string name)
        {
            Material m = Like(src, "Shader Forge/TLD_StandardSnow", name, null);
            if (src == null) { m.color = new Color(0.90f, 0.93f, 0.97f); return m; }
            foreach (string p in src.GetTexturePropertyNames())
            {
                Texture2D s = src.GetTexture(p) != null ? src.GetTexture(p).TryCast<Texture2D>() : null;
                if (s == null) continue;
                var rt = new RenderTexture(s.width, s.height, 0, RenderTextureFormat.ARGB32, s.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                rt.useMipMap = s.mipmapCount > 1; rt.autoGenerateMips = rt.useMipMap;
                rt.Create();
                Graphics.Blit(s, rt);
                rt.wrapMode = s.wrapMode; rt.filterMode = s.filterMode; rt.anisoLevel = s.anisoLevel;
                rt.hideFlags = HideFlags.DontUnloadUnusedAsset;
                m.SetTexture(p, rt);
                m.SetTextureScale(p, src.GetTextureScale(p));
            }
            return m;
        }

        public static Material Unlit(Color c, Texture tex)
        {
            Shader sh = null;
            foreach (string s in tex != null ? new[] { "Unlit/Texture", "Sprites/Default", "UI/Default" } : new[] { "Sprites/Default", "UI/Default", "Unlit/Color" })
            {
                sh = Shader.Find(s);
                if (sh != null) break;
            }
            Material m = sh != null ? new Material(sh) : new Material(Hood.Mat(Color.white));
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            try { m.mainTexture = tex != null ? tex : Texture2D.whiteTexture; } catch (Exception) { }
            try { m.color = c; } catch (Exception) { }
            return m;
        }

        /// <summary>Its paint, made (once) like the bodywork of a vehicle of the game.</summary>
        public Material PaintLike(Material src) { return matPaint != null ? matPaint : (matPaint = Like(src, "Shader Forge/TLD_StandardDiffuse", tag + "_Paint", Paint())); }

        /// <summary>Its windows, made (once) like those of a vehicle of the game.</summary>
        public Material GlassLike(Material src) { return matGlass != null ? matGlass : (matGlass = Like(src, "Shader Forge/TLD_StandardTransparent", tag + "_Glass", Picture(ref texGlass, glassFile))); }

        static Material matInside;
        /// <summary>
        /// The inner side of the windows of all our cars: the glass of the game's sedan itself, with the frost the game painted on it. They had no
        /// inner side: with the car covered in snow, from the seat it was clear glass (the user, who asked for the same as the original cars).
        /// It comes and goes with the snow (Glass, Extras.cs): on a clean car there is nothing, as before.
        /// </summary>
        public static Material InsideLike(Material src)
        {
            if (matInside != null || src == null) return matInside;
            Material m = new Material(src) { name = "Own_GlassInside", hideFlags = HideFlags.DontUnloadUnusedAsset };
            foreach (string p in src.GetTexturePropertyNames())
            {
                Texture2D s = src.GetTexture(p) != null ? src.GetTexture(p).TryCast<Texture2D>() : null;
                if (s != null) m.SetTexture(p, Garage.OwnTexture(s));          // the game may unload the original with its region
            }
            if (m.HasProperty("_Color")) { Color c = m.GetColor("_Color"); c.a = 1f; m.SetColor("_Color", c); }      // the donor may have been cleaned
            return matInside = m;
        }

        /// <summary>
        /// The picture of the gauges in the unit of the options. In mph it is the same picture with another speed dial: only that piece comes with the
        /// mod (name_dash_mph.png, and in dials_mph.txt where it goes), and it is made the first time somebody asks for it.
        /// </summary>
        Texture2D Gauges()
        {
            Texture2D km = Picture(ref texDash, dashFile);
            if (!Settings.Mph()) return km;
            if (texMph != null) return texMph;
            try
            {
                string name = dashFile.Replace(".png", "");
                int left = -1, top = 0;
                using (Stream st = typeof(CarLook).Assembly.GetManifestResourceStream("WorkingVehicles.dials_mph.txt"))
                using (var r = new StreamReader(st))
                    for (string l = r.ReadLine(); l != null; l = r.ReadLine())
                    {
                        string[] w = l.Split(' ');
                        if (w.Length == 3 && w[0] == name) { left = int.Parse(w[1]); top = int.Parse(w[2]); }
                    }
                if (left < 0) return km;
                Texture2D piece = null;
                Picture(ref piece, name + "_mph.png");
                Color32[] all = km.GetPixels32(), px = piece.GetPixels32();
                int aw = km.width, ah = km.height, pw = piece.width, ph = piece.height;
                for (int y = 0; y < ph; y++) Array.Copy(px, y * pw, all, (ah - top - ph + y) * aw + left, pw);      // the rows go from the bottom up
                UnityEngine.Object.Destroy(piece);
                var t = new Texture2D(aw, ah, TextureFormat.RGBA32, true) { name = name + "_mph", hideFlags = HideFlags.DontUnloadUnusedAsset };
                t.SetPixels32(all);
                t.Apply(true);
                t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8;
                texMph = t;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[CarLook] " + dashFile + " in mph: " + e.Message); return km; }
            return texMph;
        }

        /// <summary>The option changed: every car with this look shows the other unit.</summary>
        public void Units()
        {
            if (matFace != null) matFace.mainTexture = Gauges();
            if (matFaceDark != null) matFaceDark.mainTexture = Gauges();
        }

        /// <summary>The window of the gauges and the clock's dial: lit = by their own bulbs, whatever light the scene has.</summary>
        public Material Face(bool lit)
        {
            if (matFace == null) { matFace = Unlit(Color.white, Gauges()); matFace.name = tag + "_FaceLit"; }
            if (matFaceDark == null)
            {
                matFaceDark = new Material(Hood.Mat(Color.white)) { name = tag + "_FaceDark", hideFlags = HideFlags.DontUnloadUnusedAsset };
                matFaceDark.mainTexture = Gauges();
                matFaceDark.color = new Color(0.85f, 0.85f, 0.85f);
            }
            return lit ? matFace : matFaceDark;
        }

        // ------------------------------------------------------------------ from one look to another

        /// <summary>
        /// A car dressed in the look 'from' (one in the world, or the sleeping model they are copied from) takes the look 'to': each piece its other
        /// shape and picture. Whatever it is doing goes on: doors, hood, engine, load. Returns how many pieces changed.
        /// </summary>
        public static int Change(Transform root, CarLook from, CarLook to)
        {
            int n = 0;
            if (root == null || from == to) return n;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                string piece = f != null ? from.NameOf(f.sharedMesh) : null;
                Mesh m = piece != null ? to.Piece(piece) : null;
                if (m == null) continue;
                f.sharedMesh = m;
                n++;
                MeshRenderer r = f.GetComponent<MeshRenderer>();
                Material old = r != null ? r.sharedMaterial : null;
                if (old == null) continue;
                string k = old.name;
                if (k.StartsWith(from.tag + "_Paint", StringComparison.Ordinal)) r.sharedMaterial = to.PaintLike(from.matPaint);
                else if (k.EndsWith("_FaceLit", StringComparison.Ordinal)) r.sharedMaterial = to.Face(true);
                else if (k.EndsWith("_FaceDark", StringComparison.Ordinal)) r.sharedMaterial = to.Face(false);
                else if (k == from.tag + "_Glass") r.sharedMaterial = to.GlassLike(from.matGlass);
                else if (k.Contains("_Glass")) old.mainTexture = to.GlassLike(from.matGlass).mainTexture;       // its windows are already its own (their frost comes and goes: Glass)
            }
            foreach (MeshCollider c in root.GetComponentsInChildren<MeshCollider>(true))
            {
                string piece = c != null ? from.NameOf(c.sharedMesh) : null;
                Mesh m = piece != null ? to.Piece(piece) : null;
                if (m != null) c.sharedMesh = m;
            }
            return n;
        }
    }
}