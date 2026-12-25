using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The prison bus model kept on disk (UserData\WorkingVehicles_bus_model), written from the player's own game the first time the
    /// prison yard is visited. The bus only exists in that scene: without this, after every restart the player had to go back to the
    /// yard before the garage could build it anywhere else. Meshes, materials (shader by name), textures (PNG) and the hierarchy; the
    /// game's own components (shelter trigger, lights...) are not kept. Nothing of it ships with the mod.
    /// </summary>
    internal static class BusCache
    {
        const int Format = 1;
        static string Dir { get { return Path.Combine(Directory.GetCurrentDirectory(), "UserData", "WorkingVehicles_bus_model"); } }
        static string ModelFile { get { return Path.Combine(Dir, "model.bin"); } }

        public static bool Exists() { try { return File.Exists(ModelFile); } catch (Exception) { return false; } }

        // ------------------------------------------------------------------ saving (spread over frames)

        static GameObject pending;                  // the kept bus model, waiting for its full textures
        static List<Texture> texList;
        static List<byte[]> pngs;
        static List<bool> linear;
        static bool saving;

        /// <summary>Called when the real bus model is kept: it is written to disk once its textures have their full detail.</summary>
        public static void Schedule(GameObject template)
        {
            if (template == null || Exists() || saving) return;
            pending = template;
        }

        public static void Tick()
        {
            if (pending == null) return;
            try
            {
                if (!saving)
                {
                    if (Garage.RedoPending > 0) return;           // the copies are drawn again with their full detail first
                    saving = true;
                    texList = new List<Texture>(); pngs = new List<byte[]>(); linear = new List<bool>();
                    foreach (Renderer r in pending.GetComponentsInChildren<Renderer>(true))
                        foreach (Material m in r.sharedMaterials)
                        {
                            if (m == null) continue;
                            foreach (string p in m.GetTexturePropertyNames())
                            {
                                Texture t = m.GetTexture(p);
                                if (t != null && !texList.Contains(t)) texList.Add(t);
                            }
                        }
                    return;
                }
                if (pngs.Count < texList.Count)               // one picture a frame (encoding a big one takes a moment)
                {
                    bool lin;
                    pngs.Add(Encode(texList[pngs.Count], out lin));
                    linear.Add(lin);
                    return;
                }
                Write(pending);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[BusCache] could not save the bus model: " + e); }
            pending = null; saving = false; texList = null; pngs = null; linear = null;
        }

        static byte[] Encode(Texture t, out bool lin)
        {
            int w = t.width, h = t.height;
            RenderTexture rt = t.TryCast<RenderTexture>();
            Texture2D t2 = t.TryCast<Texture2D>();
            lin = rt != null ? !rt.sRGB : (t2 != null && !t2.isDataSRGB);
            RenderTexture tmp = null;
            if (rt == null)
            {
                tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, lin ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                Graphics.Blit(t, tmp);
                rt = tmp;
            }
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false, lin);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            read.Apply(false, false);
            RenderTexture.active = prev;
            if (tmp != null) RenderTexture.ReleaseTemporary(tmp);
            byte[] png = ImageConversion.EncodeToPNG(read);
            UnityEngine.Object.Destroy(read);
            return png;
        }

        static void Write(GameObject root)
        {
            Directory.CreateDirectory(Dir);
            var meshes = new List<Mesh>();
            var mats = new List<Material>();
            var nodes = new List<Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) nodes.Add(t);
            foreach (Transform t in nodes)
            {
                MeshFilter f = t.GetComponent<MeshFilter>();
                if (f != null && f.sharedMesh != null && !meshes.Contains(f.sharedMesh)) meshes.Add(f.sharedMesh);
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                if (r != null) foreach (Material m in r.sharedMaterials) if (m != null && !mats.Contains(m)) mats.Add(m);
            }
            for (int i = 0; i < pngs.Count; i++) File.WriteAllBytes(Path.Combine(Dir, "tex" + i + ".png"), pngs[i]);

            string tmpFile = ModelFile + ".tmp";
            using (var bw = new BinaryWriter(File.Create(tmpFile)))
            {
                bw.Write("WVBUS"); bw.Write(Format);
                // textures
                bw.Write(texList.Count);
                for (int i = 0; i < texList.Count; i++)
                {
                    Texture t = texList[i];
                    bw.Write(t.name ?? ""); bw.Write(linear[i]); bw.Write((int)t.wrapMode); bw.Write((int)t.filterMode); bw.Write(t.anisoLevel);
                }
                // materials
                bw.Write(mats.Count);
                foreach (Material m in mats)
                {
                    bw.Write(m.name ?? ""); bw.Write(m.shader != null ? m.shader.name : ""); bw.Write(m.renderQueue);
                    var kw = m.shaderKeywords;
                    int nk = kw != null ? kw.Length : 0;
                    bw.Write(nk);
                    for (int k = 0; k < nk; k++) bw.Write(kw[k] ?? "");
                    var props = new List<KeyValuePair<string, string>>();
                    Shader sh = m.shader;
                    int count = sh != null ? sh.GetPropertyCount() : 0;
                    bw.Write(count);
                    for (int k = 0; k < count; k++)
                    {
                        string pn = sh.GetPropertyName(k);
                        string type = sh.GetPropertyType(k).ToString();
                        bw.Write(pn);
                        if (type == "Texture")
                        {
                            bw.Write((byte)3);
                            Texture tx = m.GetTexture(pn);
                            bw.Write(tx != null ? texList.IndexOf(tx) : -1);
                            Vector2 s = m.GetTextureScale(pn), o = m.GetTextureOffset(pn);
                            bw.Write(s.x); bw.Write(s.y); bw.Write(o.x); bw.Write(o.y);
                        }
                        else if (type == "Color") { bw.Write((byte)1); Color c = m.GetColor(pn); bw.Write(c.r); bw.Write(c.g); bw.Write(c.b); bw.Write(c.a); }
                        else if (type == "Vector") { bw.Write((byte)2); Vector4 v = m.GetVector(pn); bw.Write(v.x); bw.Write(v.y); bw.Write(v.z); bw.Write(v.w); }
                        else { bw.Write((byte)0); bw.Write(m.GetFloat(pn)); }
                    }
                }
                // meshes
                bw.Write(meshes.Count);
                foreach (Mesh m in meshes)
                {
                    bw.Write(m.name ?? "");
                    Vector3[] v = m.vertices; Vector3[] n = m.normals; Vector4[] tg = m.tangents; Vector2[] uv = m.uv; Color[] col = m.colors;
                    bw.Write(v.Length); foreach (Vector3 x in v) { bw.Write(x.x); bw.Write(x.y); bw.Write(x.z); }
                    bw.Write(n.Length); foreach (Vector3 x in n) { bw.Write(x.x); bw.Write(x.y); bw.Write(x.z); }
                    bw.Write(tg.Length); foreach (Vector4 x in tg) { bw.Write(x.x); bw.Write(x.y); bw.Write(x.z); bw.Write(x.w); }
                    bw.Write(uv.Length); foreach (Vector2 x in uv) { bw.Write(x.x); bw.Write(x.y); }
                    bw.Write(col.Length); foreach (Color x in col) { bw.Write(x.r); bw.Write(x.g); bw.Write(x.b); bw.Write(x.a); }
                    bw.Write(m.subMeshCount);
                    for (int s = 0; s < m.subMeshCount; s++) { int[] tri = m.GetTriangles(s); bw.Write(tri.Length); foreach (int i in tri) bw.Write(i); }
                }
                // hierarchy
                bw.Write(nodes.Count);
                foreach (Transform t in nodes)
                {
                    bw.Write(t.name ?? "");
                    bw.Write(t == root.transform ? -1 : nodes.IndexOf(t.parent));
                    Vector3 p = t.localPosition; Quaternion q = t.localRotation; Vector3 sc = t.localScale;
                    bw.Write(p.x); bw.Write(p.y); bw.Write(p.z); bw.Write(q.x); bw.Write(q.y); bw.Write(q.z); bw.Write(q.w); bw.Write(sc.x); bw.Write(sc.y); bw.Write(sc.z);
                    bw.Write(t.gameObject.layer); bw.Write(t.gameObject.activeSelf);
                    MeshFilter f = t.GetComponent<MeshFilter>();
                    bw.Write(f != null && f.sharedMesh != null ? meshes.IndexOf(f.sharedMesh) : -1);
                    MeshRenderer r = t.GetComponent<MeshRenderer>();
                    bw.Write(r != null);
                    if (r != null)
                    {
                        Material[] ms = r.sharedMaterials;
                        bw.Write(ms.Length); foreach (Material m in ms) bw.Write(m != null ? mats.IndexOf(m) : -1);
                        bw.Write((int)r.shadowCastingMode); bw.Write(r.receiveShadows); bw.Write(r.enabled);
                    }
                    MeshCollider mc = t.GetComponent<MeshCollider>();
                    bool col = mc != null && !mc.isTrigger && mc.sharedMesh != null;
                    bw.Write(col);
                    if (col) bw.Write(meshes.IndexOf(mc.sharedMesh));
                }
            }
            if (File.Exists(ModelFile)) File.Delete(ModelFile);
            File.Move(tmpFile, ModelFile);
            MelonLoader.MelonLogger.Msg("[BusCache] bus model saved to disk (" + meshes.Count + " meshes, " + mats.Count + " materials, " + texList.Count + " textures): it can now be built in any region after a restart");
        }

        // ------------------------------------------------------------------ loading

        /// <summary>Builds the bus model from disk under 'parent' (asleep). Null if there is none or it could not be read.</summary>
        public static GameObject Load(Transform parent)
        {
            if (!Exists()) return null;
            float t0 = Time.realtimeSinceStartup;
            try
            {
                using (var br = new BinaryReader(File.OpenRead(ModelFile)))
                {
                    if (br.ReadString() != "WVBUS" || br.ReadInt32() != Format) { MelonLoader.MelonLogger.Msg("[BusCache] the saved bus model is of another version: ignored"); return null; }
                    int nt = br.ReadInt32();
                    var texs = new Texture2D[nt];
                    for (int i = 0; i < nt; i++)
                    {
                        string name = br.ReadString(); bool lin = br.ReadBoolean(); int wrap = br.ReadInt32(), filter = br.ReadInt32(), aniso = br.ReadInt32();
                        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, lin);
                        ImageConversion.LoadImage(t, File.ReadAllBytes(Path.Combine(Dir, "tex" + i + ".png")), false);
                        t.name = name; t.wrapMode = (TextureWrapMode)wrap; t.filterMode = (FilterMode)filter; t.anisoLevel = aniso;
                        t.Apply(true, true);
                        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        texs[i] = t;
                    }
                    int nm = br.ReadInt32();
                    var mats = new Material[nm];
                    var shaders = new Dictionary<string, Shader>();
                    for (int i = 0; i < nm; i++)
                    {
                        string name = br.ReadString(), shName = br.ReadString(); int queue = br.ReadInt32();
                        Shader sh = FindShader(shName, shaders);
                        var m = new Material(sh) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                        int nk = br.ReadInt32();
                        for (int k = 0; k < nk; k++) m.EnableKeyword(br.ReadString());
                        int np = br.ReadInt32();
                        for (int k = 0; k < np; k++)
                        {
                            string pn = br.ReadString(); byte type = br.ReadByte();
                            if (type == 3)
                            {
                                int ti = br.ReadInt32(); float sx = br.ReadSingle(), sy = br.ReadSingle(), ox = br.ReadSingle(), oy = br.ReadSingle();
                                if (m.HasProperty(pn)) { if (ti >= 0 && ti < nt) m.SetTexture(pn, texs[ti]); m.SetTextureScale(pn, new Vector2(sx, sy)); m.SetTextureOffset(pn, new Vector2(ox, oy)); }
                            }
                            else if (type == 1) { var c = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle()); if (m.HasProperty(pn)) m.SetColor(pn, c); }
                            else if (type == 2) { var v = new Vector4(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle()); if (m.HasProperty(pn)) m.SetVector(pn, v); }
                            else { float f = br.ReadSingle(); if (m.HasProperty(pn)) m.SetFloat(pn, f); }
                        }
                        m.renderQueue = queue;
                        mats[i] = m;
                    }
                    int nme = br.ReadInt32();
                    var meshes = new Mesh[nme];
                    for (int i = 0; i < nme; i++)
                    {
                        var m = new Mesh { name = br.ReadString(), hideFlags = HideFlags.DontUnloadUnusedAsset };
                        var v = new Vector3[br.ReadInt32()]; for (int k = 0; k < v.Length; k++) v[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        var n = new Vector3[br.ReadInt32()]; for (int k = 0; k < n.Length; k++) n[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        var tg = new Vector4[br.ReadInt32()]; for (int k = 0; k < tg.Length; k++) tg[k] = new Vector4(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        var uv = new Vector2[br.ReadInt32()]; for (int k = 0; k < uv.Length; k++) uv[k] = new Vector2(br.ReadSingle(), br.ReadSingle());
                        var col = new Color[br.ReadInt32()]; for (int k = 0; k < col.Length; k++) col[k] = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                        m.vertices = v;
                        if (n.Length == v.Length) m.normals = n;
                        if (tg.Length == v.Length) m.tangents = tg;
                        if (uv.Length == v.Length) m.uv = uv;
                        if (col.Length == v.Length) m.colors = col;
                        int subs = br.ReadInt32();
                        m.subMeshCount = subs;
                        for (int s = 0; s < subs; s++) { var tri = new int[br.ReadInt32()]; for (int k = 0; k < tri.Length; k++) tri[k] = br.ReadInt32(); m.SetTriangles(tri, s); }
                        m.RecalculateBounds();
                        meshes[i] = m;
                    }
                    int nn = br.ReadInt32();
                    var objs = new GameObject[nn];
                    for (int i = 0; i < nn; i++)
                    {
                        var go = new GameObject(br.ReadString());
                        int parentIdx = br.ReadInt32();
                        go.transform.SetParent(parentIdx >= 0 && parentIdx < i ? objs[parentIdx].transform : parent, false);
                        go.transform.localPosition = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        go.transform.localRotation = new Quaternion(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        go.transform.localScale = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        go.layer = br.ReadInt32();
                        bool active = br.ReadBoolean();
                        int mi = br.ReadInt32();
                        if (mi >= 0 && mi < nme) go.AddComponent<MeshFilter>().sharedMesh = meshes[mi];
                        if (br.ReadBoolean())
                        {
                            var r = go.AddComponent<MeshRenderer>();
                            int c = br.ReadInt32();
                            var ms = new Material[c];
                            for (int k = 0; k < c; k++) { int x = br.ReadInt32(); ms[k] = x >= 0 && x < nm ? mats[x] : null; }
                            r.sharedMaterials = ms;
                            r.shadowCastingMode = (UnityEngine.Rendering.ShadowCastingMode)br.ReadInt32();
                            r.receiveShadows = br.ReadBoolean();
                            r.enabled = br.ReadBoolean();
                        }
                        if (br.ReadBoolean()) { int ci = br.ReadInt32(); if (ci >= 0 && ci < nme) go.AddComponent<MeshCollider>().sharedMesh = meshes[ci]; }
                        go.SetActive(active);
                        objs[i] = go;
                    }
                    if (nn == 0) return null;
                    MelonLoader.MelonLogger.Msg("[BusCache] bus model built from disk in " + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0") + " ms (" + nme + " meshes, " + nm + " materials, " + nt + " textures)");
                    return objs[0];
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[BusCache] could not build the bus model from disk: " + e.Message); }
            return null;
        }

        static Shader FindShader(string name, Dictionary<string, Shader> seen)
        {
            Shader s;
            if (seen.TryGetValue(name, out s)) return s;
            s = Shader.Find(name);
            if (s == null)
                foreach (Shader x in Resources.FindObjectsOfTypeAll<Shader>())
                    if (x != null && x.name == name) { s = x; break; }
            if (s == null)
            {
                s = Shader.Find(name.Contains("Transparent") ? "Shader Forge/TLD_StandardTransparent" : "Shader Forge/TLD_StandardDiffuse");
                if (s == null) s = Shader.Find("Standard");
                MelonLoader.MelonLogger.Msg("[BusCache] shader '" + name + "' not loaded here: '" + (s != null ? s.name : "none") + "' used instead");
            }
            seen[name] = s;
            return s;
        }
    }
}
