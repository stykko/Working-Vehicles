using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>What a trailer is besides its model: where it is hitched, its axle, its doors, what it holds.</summary>
    internal sealed class TrailerPlan
    {
        public Vector3 coupler;            // the middle of the ball it is hitched to
        public float axle;                 // its place along the trailer
        public float track;                // from the middle to where a wheel stands
        public Vector3 wheel;              // the right one (the left one is its mirror)
        public float radius;
        public Vector3 hinge;              // of the right door; the left one is its mirror
        public float swing;                // degrees that they open
        public Vector3 doors;              // the middle of both
        public Vector3 boxAt, boxSize;     // the box, solid
        public Vector3 leg;                // where it stands on the ground in front
        public float legUp, legDown;       // how much the leg goes up when it is towed, and how much it can still reach down
        public string load; public int loadCount;      // what is in it when it is found
    }

    internal sealed partial class OwnCar
    {
        /// <summary>A trailer: no engine, no seats, nothing of a car but the trunk, which is its box. Null in everything that drives.</summary>
        public TrailerPlan trailer;

        // ------------------------------------------------------------------ dressing: of the sedan only the trunk stays (its lid is the right door)

        void DressTrailer(Transform root, Material paint, Material gamePaint)
        {
            donorPaint = gamePaint;
            Transform body = Named(root, "OBJ_CarSedanBase_Prefab"), gate = Named(root, "CarSedanTrunkDoor_Prefab");
            int solid = body.gameObject.layer; string metal = body.gameObject.tag;
            var rest = new List<GameObject>();
            for (int i = 0; i < root.childCount; i++) if (root.GetChild(i) != gate) rest.Add(root.GetChild(i).gameObject);
            foreach (GameObject g in rest) UnityEngine.Object.DestroyImmediate(g);
            Remove(root, "TRN_SnowCarTrunk_Prefab");

            // the box: what the game opens is the right door; the left one does the same on its own side (TrailerBody)
            Quaternion upright = Quaternion.AngleAxis(90f, Vector3.forward);       // the donor's lid turns about x: ours about y
            Transform right = Hinge(root, "CarSedanTrunkDoor_Prefab", "CarSedanTrunkHinge", "OBJ_CarSedanTrunk", trailer.hinge, upright, trailer.doors);
            Leaf(root, right, "trunk", paint);
            Sheet(root, Under(root, right, "OBJ_HaulSheetR"), "skintrunk", paint);
            Transform left = Under(root, gate, "OBJ_HaulLeft");
            left.position = root.TransformPoint(Side(trailer.hinge, -1f));
            Transform leaf = Under(root, left, "OBJ_HaulDoorL");
            left.gameObject.layer = leaf.gameObject.layer = right.gameObject.layer; leaf.gameObject.tag = right.gameObject.tag;
            Leaf(root, leaf, "leaf", paint);
            Sheet(root, Under(root, leaf, "OBJ_HaulSheetL"), "skinleaf", paint);
            Swing(Named(root, "CarSedanTrunkHinge"), new Vector3(-trailer.swing / 360f, 0f, 0f));
            foreach (Lock l in gate.GetComponents<Lock>()) { l.m_ChanceLocked = 0f; l.SetLockState(LockState.Unlocked); }
            foreach (Container k in gate.GetComponents<Container>())
            {
                var called = new LocalizedString(); called.m_LocalizationID = "WV.haulBox";
                k.m_LocalizedDisplayName = called;
                k.m_Inspected = false;
            }

            // the rest of it
            foreach (string p in new[] { "body", "inside" }) Show(root, Under(root, root, p == "body" ? "OBJ_HaulFrame" : InsideName), p, paint, false);
            Sheet(root, Under(root, root, "OBJ_HaulSheets"), "skin", paint);
            Sheet(root, Under(root, Named(root, InsideName), "OBJ_HaulLabels"), "skinlabels", null);
            Sheet(root, Under(root, Named(root, InsideName), TinsName), "skintins", null);
            Show(root, Under(root, root, LegName), "leg", paint, false);
            for (int i = 0; i < 2; i++)
            {
                Transform w = Under(root, root, WheelName + i);
                Show(root, w, "wheel", paint, false);
                w.localPosition = Side(trailer.wheel, i == 0 ? -1f : 1f);
                w.localRotation = Body.Rolled(i, 0f);
            }
            foreach (string s in new[] { "roof", "hood" }) Show(root, Under(root, root, "OBJ_SnowHaul_" + (s == "roof" ? "top" : "low")), "snow_" + s, matSnow, false);

            // what one walks and drives into: a few boxes. The doors are felt by themselves, a hand's breadth behind the big one
            Transform hull = Under(root, root, "OBJ_HaulHull");
            hull.gameObject.layer = solid; hull.gameObject.tag = metal;
            Solid(hull, trailer.boxAt, trailer.boxSize);
            Solid(hull, new Vector3(0f, 0.53f, 1.98f), new Vector3(0.36f, 0.16f, 1.16f));                    // drawbar
            Solid(hull, new Vector3(0f, 0.76f, trailer.leg.z), new Vector3(0.12f, 0.50f, 0.12f));            // the tube of the leg
            foreach (float sx in new[] { -1f, 1f }) Solid(hull, new Vector3(sx * 1.04f, 0.50f, trailer.axle), new Vector3(0.30f, 0.80f, 1.10f));
            Say("dressed: " + kept.Count + " parts of its own" + (matContainer != null ? ", with the game's container picture" : ""));
        }

        /// <summary>What its record says in the place of the fuel until its load has been put in it (GarageEntry): once, the first time it stands in the world.</summary>
        public const float LoadWaits = 1f;

        /// <summary>The first time it stands in the world: what it carries when it is found.</summary>
        public void Fill(Transform root)
        {
            foreach (Container k in root.GetComponentsInChildren<Container>(true))
            {
                if (k == null) continue;
                for (int i = 0; i < trailer.loadCount; i++) k.InstantiateGearPrefabInContainer(trailer.load);
                Say("loaded: " + k.GetNumGearWithName(trailer.load) + " " + trailer.load);
                return;
            }
        }

        public const string InsideName = "OBJ_HaulInside", TinsName = "OBJ_HaulTins", LegName = "OBJ_HaulLeg", WheelName = "OBJ_HaulWheel";

        /// <summary>A new object, hanging from 'on', that lies in the car's own space.</summary>
        static Transform Under(Transform root, Transform on, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(on, false);
            go.transform.SetPositionAndRotation(root.position, root.rotation);
            return go.transform;
        }

        /// <summary>One of its doors. A box is what the click finds: the sheets are pieces of their own, so the mesh of a door has no outside.</summary>
        void Leaf(Transform root, Transform t, string piece, Material paint)
        {
            foreach (MeshCollider c in t.GetComponents<MeshCollider>()) UnityEngine.Object.DestroyImmediate(c);
            Show(root, t, piece, paint, false);
            Mesh m = Look.Piece(piece);
            if (m == null) return;
            Bounds b = m.bounds;
            Solid(t, b.center, b.size);
        }

        static void Solid(Transform t, Vector3 at, Vector3 size) { BoxCollider b = t.gameObject.AddComponent<BoxCollider>(); b.center = at; b.size = size; }

        /// <summary>Where the car ends behind (metres along its front).</summary>
        public float TailEnd { get { Mesh m = Look.Piece("body"); return m != null ? m.bounds.min.z : -length * 0.5f; } }

        /// <summary>The ball, with its bar, that a vehicle wears behind while it pulls this one.</summary>
        public GameObject Ball(Transform on, Vector3 at, Quaternion turn)
        {
            Mesh m = Look.Piece("hitch");
            if (m == null) return null;
            var go = new GameObject("WV_Hitch");
            go.transform.SetParent(on, false);
            go.transform.localPosition = at; go.transform.localRotation = turn;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = Look.PaintLike(null);
            return go;
        }

        // ------------------------------------------------------------------ the sheets that show the game's own pictures
        // The cannery's containers of Bleak Inlet and its tins of sardines are in every copy of the game: the mod only says which part of
        // their pictures goes on which sheet. If a picture is not there, the sheets keep the mod's paint, and labels and tins are not drawn.

        const string ContainerPicture = "Assets/ArtAssets/Textures/Unique/OBJ_CargoContainer_A.tga", TinPicture = "Assets/ArtAssets/Textures/Unique/GEAR_CannedSardines_Dif.tga";
        static readonly Dictionary<string, Mesh> sheets = new Dictionary<string, Mesh>();
        static Material matContainer, matTins;

        static Texture2D GamePicture(string address)
        {
            try
            {
                var h = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Texture2D>(new Il2CppSystem.Object(Il2CppInterop.Runtime.IL2CPP.ManagedStringToIl2Cpp(address)));
                Texture2D t = h.WaitForCompletion();
                if (t == null) return null;
                t.requestedMipmapLevel = 0;
                return t;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Haul] the game's picture '" + address + "' is not there: " + e.Message); return null; }
        }

        /// <summary>'t' shows one of the sheets with a picture of the game on it. own: the paint it gets when the picture is missing (null: it is not drawn).</summary>
        void Sheet(Transform root, Transform t, string piece, Material own)
        {
            bool tin = piece == "skinlabels" || piece == "skintins";
            Material m = tin ? matTins : matContainer;
            if (m == null)
            {
                Texture2D pic = GamePicture(tin ? TinPicture : ContainerPicture);
                if (pic != null) m = CarLook.Like(donorPaint, "Shader Forge/TLD_StandardDiffuse", tin ? "Haul_Tins" : "Haul_Container", pic);
                if (tin) matTins = m; else matContainer = m;
            }
            if (m == null && own == null) { UnityEngine.Object.DestroyImmediate(t.gameObject); return; }
            Show(root, t, piece, m != null ? m : own, false);
            if (m == null) return;
            Mesh k;
            if (!sheets.TryGetValue(piece, out k) || k == null) sheets[piece] = k = Laid(Look.Piece(piece), piece);
            t.GetComponent<MeshFilter>().sharedMesh = k;
        }
        static Material donorPaint;

        /// <summary>The same sheet with every triangle on its place of the picture. The places are given in real metres (the model is 1.15 times as big).</summary>
        static Mesh Laid(Mesh m, string piece)
        {
            Vector3[] v = m.vertices, n = m.normals;
            int[] t = m.triangles;
            var p = new Vector3[t.Length]; var q = new Vector3[t.Length]; var uv = new Vector2[t.Length]; var tri = new int[t.Length];
            for (int i = 0; i < t.Length; i++) { p[i] = v[t[i]]; q[i] = n[t[i]]; tri[i] = i; }
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                float nx = (q[i].x + q[i + 1].x + q[i + 2].x) / 3f, ny = (q[i].y + q[i + 1].y + q[i + 2].y) / 3f, nz = (q[i].z + q[i + 1].z + q[i + 2].z) / 3f;
                float my = (p[i].y + p[i + 1].y + p[i + 2].y) / 3f / Built.Scale, mz = (p[i].z + p[i + 1].z + p[i + 2].z) / 3f / Built.Scale;
                for (int k = i; k < i + 3; k++)
                {
                    float x = p[k].x / Built.Scale, y = p[k].y / Built.Scale, z = p[k].z / Built.Scale, a, b;
                    if (piece == "skinlabels" || piece == "skintins") { a = 0f; b = 0f; }
                    else Container2D(piece, nx, ny, nz, my, mz, x, y, z, out a, out b);
                    uv[k].x = a / 2048f; uv[k].y = 1f - b / 2048f;
                }
            }
            if (piece == "skinlabels") Whole(p, q, uv, 0.27f, 0.75f, 0.08f, 0.42f, false);
            if (piece == "skintins") Whole(p, q, uv, 0.025f, 0.835f, 0.015f, 0.485f, true);
            var r = new Mesh { name = "Haul_" + piece + "_laid", hideFlags = HideFlags.DontUnloadUnusedAsset };
            r.vertices = p; r.normals = q; r.uv = uv;
            r.SetTriangles(tri, 0);
            r.RecalculateBounds();
            return r;
        }

        // the box in real metres: half its width, the cut corners, back and front, below, where the sheets end and the rail begins, its top
        const float BW = 0.780f, BC = 0.130f, BR = -1.400f, BF = 1.280f, BB = 0.540f, BS = 1.895f, BT = 1.980f;

        /// <summary>A point of the box on the picture of the containers (2048 dots, from above): the plain sheet, the rail under it, and the ribs with the brand, from which each side is cut.</summary>
        static void Container2D(string piece, float nx, float ny, float nz, float my, float mz, float x, float y, float z, out float a, out float b)
        {
            const float dots = 305.5f;                     // a metre of ribs
            float edge = 0.1838f * dots;                   // a cut corner
            float ribs = 2043f - (y - BB) / (BS - BB) * 403f;
            if (piece == "skintrunk") { a = 560f + x * 300f; b = 1172f + (1.892f - y) * 300f; return; }
            if (piece == "skinleaf") { a = 410f + x * 300f; b = 1172f + (1.892f - y) * 300f; return; }
            if (ny > 0.7f) { a = 780f + (z - BR) * 288f; b = 1162f + (x + 0.80f) / 1.60f * 432f; return; }                                       // roof
            if (ny < -0.7f || my > BS || nz < -0.9f)                                                                                         // rail, what frames the doors, slivers
            {
                bool post = nz < -0.9f && Mathf.Abs(x) > 0.69f && my < BT;
                float along = post ? y : Mathf.Abs(nx) > 0.9f ? z : x, up = post ? (Mathf.Abs(x) - 0.700f) / 0.080f : my > BS ? (y - BS) / (BT - BS) : (y - BB) / 0.030f;
                a = 620f + along * 240f; b = 1628f - Mathf.Clamp01(up) * 18f; return;
            }
            b = ribs;
            if (nx > 0.9f || nx < -0.9f)
            {
                // the picture's brand goes in the middle of the side; what would fall before its beginning is taken a stretch of ribs further on, where they are the same
                float s = nx > 0f ? z - BR : (BF - BC) - z, ms = nx > 0f ? mz - BR : (BF - BC) - mz;
                a = 245f + (s - 1.275f) * dots + (ms < 0.56f ? 1133f : 0f);
                return;
            }
            float front = 634.5f + edge;
            if (nz > 0.9f) { a = front + (0.650f - x) * dots; return; }
            a = nx > 0f ? 634.5f + (BW - x) / BC * edge : front + 1.300f * dots + (-x - 0.650f) / BC * edge;
        }

        /// <summary>Every four-cornered sheet shows the same part of a picture, upright for who stands behind the trailer. tins: only the lids do; their sides are bare metal.</summary>
        static void Whole(Vector3[] p, Vector3[] n, Vector2[] uv, float a0, float a1, float b0, float b1, bool tins)
        {
            for (int i = 0; i + 5 < p.Length; i += 6)
            {
                bool lid = !tins || n[i].y > 0.7f;
                float cx = 0f, cy = 0f, cz = 0f, len = 0f, ux = 1f, uz = 0f;
                float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
                for (int k = i; k < i + 6; k++) { x0 = Math.Min(x0, p[k].x); x1 = Math.Max(x1, p[k].x); y0 = Math.Min(y0, p[k].y); y1 = Math.Max(y1, p[k].y); z0 = Math.Min(z0, p[k].z); z1 = Math.Max(z1, p[k].z); }
                cx = (x0 + x1) / 2f; cy = (y0 + y1) / 2f; cz = (z0 + z1) / 2f;
                if (tins && lid)
                {
                    // the long side of the lid: of a triangle's three edges, the one of middle length
                    var e = new List<Vector3>();
                    for (int k = 0; k < 3; k++) { Vector3 d; d.x = p[i + (k + 1) % 3].x - p[i + k].x; d.y = 0f; d.z = p[i + (k + 1) % 3].z - p[i + k].z; e.Add(d); }
                    e.Sort((s, r) => (s.x * s.x + s.z * s.z).CompareTo(r.x * r.x + r.z * r.z));
                    len = (float)Math.Sqrt(e[1].x * e[1].x + e[1].z * e[1].z);
                    ux = e[1].x / len; uz = e[1].z / len;
                    if (ux < 0f) { ux = -ux; uz = -uz; }
                }
                for (int k = i; k < i + 6; k++)
                {
                    float a, b;
                    if (!lid) { a = 0.88f + 0.10f * (p[k].x > cx ? 1f : 0f); b = 0.60f + 0.04f * (p[k].y > cy ? 0f : 1f); }
                    else if (tins)
                    {
                        float dx = p[k].x - cx, dz = p[k].z - cz;
                        a = Mathf.Lerp(a0, a1, 0.5f + (dx * ux + dz * uz) / len); b = Mathf.Lerp(b0, b1, 0.5f - (-dx * uz + dz * ux) / (len * 0.577f));
                    }
                    else { a = Mathf.Lerp(a0, a1, (p[k].x - x0) / (x1 - x0)); b = Mathf.Lerp(b1, b0, (p[k].y - y0) / (y1 - y0)); }
                    uv[k].x = a; uv[k].y = 1f - b;
                }
            }
        }
    }
}