using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Performance: the engine is built from about two thousand small shapes, and each one costs the game a draw call (plus
    /// another for its shadow). Once it is built, everything that never moves on its own is merged into one mesh per colour
    /// for each block (the fixed engine, each part, what is connected to a part, the battery...). Bolts, spark plugs, boots
    /// and what turns with the engine stay separate, because they move. The pieces as they were are kept (only their mesh and
    /// position) so Inspect engine can still tell which part is under the cursor.
    /// </summary>
    internal partial class Hood
    {
        public const string BakedName = "WV_Baked";

        /// <summary>A piece of a part before the merge: its mesh and where it was, in engine group space.</summary>
        public struct PickPiece { public int part; public Mesh mesh; public Matrix4x4 groupFromMesh; }
        readonly List<PickPiece> pickPieces = new List<PickPiece>();
        public List<PickPiece> PickPieces { get { return pickPieces; } }

        /// <summary>Low-resource mode (option) while the engine is being built: rounder shapes get fewer sides, no shadows.</summary>
        static bool lowDetail;
        static int Sides(int n) { return lowDetail ? Mathf.Max(6, (n + 1) / 2) : n; }

        void BakeAll()
        {
            Transform g = group.transform;
            var keep = new HashSet<IntPtr>();                       // what moves on its own
            foreach (Fastener f in fasteners) foreach (Transform m in f.movers) if (m != null) keep.Add(m.Pointer);
            foreach (Spinner s in spinners) if (s.t != null) keep.Add(s.t.Pointer);

            var blocks = new List<KeyValuePair<Transform, int>>();
            blocks.Add(new KeyValuePair<Transform, int>(g, -1));
            for (int i = 0; i < Parts.Count; i++)
            {
                if (pz[i] != null) blocks.Add(new KeyValuePair<Transform, int>(pz[i], i));
                if (attachGO[i] != null) blocks.Add(new KeyValuePair<Transform, int>(attachGO[i].transform, -1));
            }
            foreach (GameObject o in new[] { boresGO, studsGO, rockersGO })
                if (o != null) blocks.Add(new KeyValuePair<Transform, int>(o.transform, -1));
            if (batteryGO != null) blocks.Add(new KeyValuePair<Transform, int>(batteryGO.transform, BatteryPart));

            var stops = new HashSet<IntPtr>(keep);
            foreach (var b in blocks) stops.Add(b.Key.Pointer);

            int before = 0, after = 0;
            foreach (var b in blocks)
            {
                int n0, n1;
                Merge(b.Key, stops, b.Value >= 0 ? pickPieces : null, b.Value, g, out n0, out n1);
                before += n0; after += n1;
            }
            // bolts (head, washer and thread, some 230 pieces that cannot be merged because they turn): their own shadow is not seen, and
            // each one was drawn again for every shadow map
            foreach (Fastener f in fasteners)
                if (f.kind == "bolt")
                    foreach (Transform m in f.movers)
                        if (m != null)
                            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (lowDetail)
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            MelonLoader.MelonLogger.Msg("[Hood] engine merged: " + before + " shapes into " + after + " meshes" + (lowDetail ? " (low-resource mode: less detail, no shadows)" : ""));
        }

        /// <summary>
        /// Merges the shapes under 'block' (one mesh per material), except those under a transform in 'stops' (other blocks
        /// and what moves). With 'picks' the pieces are remembered for pointing at them (in 'g' space).
        /// </summary>
        static void Merge(Transform block, HashSet<IntPtr> stops, List<PickPiece> picks, int part, Transform g, out int merged, out int meshes)
        {
            merged = 0; meshes = 0;
            var groups = new Dictionary<IntPtr, List<CombineInstance>>();
            var mats = new Dictionary<IntPtr, Material>();
            var order = new List<IntPtr>();
            var done = new List<MeshRenderer>();
            Matrix4x4 toBlock = block.worldToLocalMatrix;
            Matrix4x4 toGroup = g != null ? g.worldToLocalMatrix : Matrix4x4.identity;
            foreach (MeshRenderer mr in block.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                Transform t0 = mr.transform;
                bool skip = t0 == block || t0.name == BakedName;
                for (Transform t = t0; !skip && t != block; t = t.parent)
                {
                    if (t == null || !t.gameObject.activeSelf) { skip = true; break; }
                    if (stops != null && stops.Contains(t.Pointer)) skip = true;
                }
                if (skip) continue;
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                Material m = mr.sharedMaterial;
                if (mf == null || mf.sharedMesh == null || m == null) continue;
                Matrix4x4 w = t0.localToWorldMatrix;
                IntPtr key = m.Pointer;
                List<CombineInstance> l;
                if (!groups.TryGetValue(key, out l)) { l = new List<CombineInstance>(); groups[key] = l; mats[key] = m; order.Add(key); }
                var ci = new CombineInstance();
                ci.mesh = mf.sharedMesh;
                ci.subMeshIndex = 0;
                ci.transform = toBlock * w;
                l.Add(ci);
                if (picks != null) picks.Add(new PickPiece { part = part, mesh = mf.sharedMesh, groupFromMesh = toGroup * w });
                done.Add(mr);
            }
            if (done.Count < 2) { if (picks != null) picks.RemoveRange(picks.Count - done.Count, done.Count); return; }   // nothing to gain

            foreach (IntPtr key in order)
            {
                var me = new Mesh();
                me.name = "WV_Merged";
                me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                me.CombineMeshes(groups[key].ToArray(), true, true);
                me.hideFlags = HideFlags.DontUnloadUnusedAsset;
                var o = new GameObject(BakedName);
                o.transform.SetParent(block, false);
                o.AddComponent<MeshFilter>().sharedMesh = me;
                o.AddComponent<MeshRenderer>().sharedMaterial = mats[key];
                meshes++;
            }
            // the original shapes go: whole when nothing hangs from them, only their mesh otherwise (a bolt can hang from a piece)
            foreach (MeshRenderer mr in done)
            {
                GameObject go = mr.gameObject;
                if (go.transform.childCount == 0) UnityEngine.Object.DestroyImmediate(go);
                else
                {
                    MeshFilter mf = go.GetComponent<MeshFilter>();
                    UnityEngine.Object.DestroyImmediate(mr);
                    if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
                }
            }
            merged = done.Count;
        }

        /// <summary>Merges everything under 'root' (wear marks, a part lying on the ground).</summary>
        static void MergeAll(Transform root)
        {
            try { int a, b; Merge(root, null, null, -1, null, out a, out b); }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Hood] could not merge '" + root.name + "': " + e.Message); }
        }
    }
}
