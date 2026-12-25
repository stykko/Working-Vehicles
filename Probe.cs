using System;
using System.IO;
using System.Text;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Debug mode only. Writes to UserData\WorkingVehicles_probe.txt everything about an object of the scene that the game does not
    /// treat as a vehicle (the Blackrock prison bus): its whole hierarchy with positions, sizes, components, meshes and colliders.
    /// - On scene load, every top object whose name contains "bus" is written once.
    /// - F8 writes the object under the crosshair (its top object in the scene).
    /// </summary>
    internal static class Probe
    {
        static string lastScene;
        static float scanAt = -1f;

        static string FilePath { get { return Path.Combine(Directory.GetCurrentDirectory(), "UserData", "WorkingVehicles_probe.txt"); } }

        public static void Tick()
        {
            if (!Settings.Debug()) return;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene != lastScene) { lastScene = scene; scanAt = Time.realtimeSinceStartup + 8f; }
            if (scanAt > 0f && Time.realtimeSinceStartup > scanAt) { scanAt = -1f; ScanByName("bus"); }
            if (Keys.Down(KeyCode.F8)) UnderCrosshair();
        }

        static void ScanByName(string word)
        {
            try
            {
                int n = 0;
                var seen = new System.Collections.Generic.HashSet<int>();
                foreach (Transform t in UnityEngine.Object.FindObjectsOfType<Transform>())
                {
                    if (t == null || !t.name.ToLowerInvariant().Contains(word)) continue;
                    Transform top = t;
                    while (top.parent != null && top.parent.name.ToLowerInvariant().Contains(word)) top = top.parent;
                    if (!seen.Add(top.GetInstanceID())) continue;
                    Write(top, "name contains '" + word + "'");
                    n++;
                    if (n >= 6) break;
                }
                MelonLoader.MelonLogger.Msg("[Probe] scene '" + lastScene + "': " + n + " object(s) with '" + word + "' in the name written to UserData\\WorkingVehicles_probe.txt");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Probe] scan: " + e.Message); }
        }

        static void UnderCrosshair()
        {
            try
            {
                Camera cam = GameManager.GetMainCamera();
                if (cam == null) return;
                RaycastHit hit;
                if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 30f, ~0, QueryTriggerInteraction.Ignore))
                {
                    MelonLoader.MelonLogger.Msg("[Probe] F8: nothing under the crosshair");
                    return;
                }
                Transform t = hit.collider.transform;
                Transform top = t;
                while (top.parent != null) top = top.parent;
                // a scene root that holds a whole area is too big: stop at the first parent that is at least 40 m across
                Transform pick = t;
                while (pick.parent != null && Size(pick.parent) < 40f) pick = pick.parent;
                Write(pick, "F8 at '" + t.name + "' (" + hit.point.ToString("F2") + "), scene root '" + top.name + "'");
                MelonLoader.MelonLogger.Msg("[Probe] F8: '" + pick.name + "' written to UserData\\WorkingVehicles_probe.txt");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Probe] F8: " + e.Message); }
        }

        static bool exported;

        /// <summary>
        /// The bus's meshes, in the bus's own coordinates, as .obj files in UserData\WorkingVehicles_bus (one group per material), so
        /// the hood, the steering wheel and the seats can be found in them. Once per session. Stays on this computer.
        /// </summary>
        static void ExportObj(Transform root)
        {
            if (exported) return;
            exported = true;
            try
            {
                string dir = Path.Combine(Directory.GetCurrentDirectory(), "UserData", "WorkingVehicles_bus");
                Directory.CreateDirectory(dir);
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                int files = 0;
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = mf.sharedMesh;
                    if (m == null || !m.isReadable) continue;
                    var sb = new StringBuilder();
                    sb.AppendLine("# " + mf.name + " in the coordinates of " + root.name);
                    Vector3[] v = m.vertices;
                    Vector2[] uv = m.uv;
                    foreach (Vector3 p in v)
                    {
                        Vector3 q = root.InverseTransformPoint(mf.transform.TransformPoint(p));
                        sb.Append("v ").Append(q.x.ToString("0.####", ci)).Append(' ').Append(q.y.ToString("0.####", ci)).Append(' ').Append(q.z.ToString("0.####", ci)).AppendLine();
                    }
                    bool hasUv = uv != null && uv.Length == v.Length;
                    if (hasUv) foreach (Vector2 u in uv) sb.Append("vt ").Append(u.x.ToString("0.####", ci)).Append(' ').Append(u.y.ToString("0.####", ci)).AppendLine();
                    Material[] mats = mf.GetComponent<Renderer>() != null ? mf.GetComponent<Renderer>().sharedMaterials : new Material[0];
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        sb.AppendLine("g sub" + s + "_" + (s < mats.Length && mats[s] != null ? mats[s].name : "none"));
                        int[] t = m.GetTriangles(s);
                        for (int i = 0; i + 2 < t.Length; i += 3)
                        {
                            int a = t[i] + 1, b = t[i + 1] + 1, c = t[i + 2] + 1;
                            if (hasUv) sb.Append("f ").Append(a).Append('/').Append(a).Append(' ').Append(b).Append('/').Append(b).Append(' ').Append(c).Append('/').Append(c).AppendLine();
                            else sb.Append("f ").Append(a).Append(' ').Append(b).Append(' ').Append(c).AppendLine();
                        }
                    }
                    File.WriteAllText(Path.Combine(dir, mf.name + ".obj"), sb.ToString());
                    files++;
                }
                MelonLoader.MelonLogger.Msg("[Probe] bus meshes exported: " + files + " file(s) in UserData\\WorkingVehicles_bus");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Probe] export: " + e.Message); }
        }

        /// <summary>How the game builds a vehicle door (to give the bus one): the first doors of the scene, with what they hold.</summary>
        static void DumpDoors()
        {
            try
            {
                var sb = new StringBuilder();
                int n = 0;
                foreach (VehicleDoor d in UnityEngine.Object.FindObjectsOfType<VehicleDoor>())
                {
                    if (d == null) continue;
                    Transform root = d.transform;
                    while (root.parent != null && root.parent.parent != null && Size(root.parent) < 12f) root = root.parent;
                    sb.AppendLine("=== door '" + d.name + "' of '" + root.name + "' | scene '" + lastScene + "' ===");
                    sb.Append("  layer ").Append(d.gameObject.layer).Append(" tag ").Append(d.gameObject.tag).Append(" at ").Append(root.InverseTransformPoint(d.transform.position).ToString("F2")).Append(" | ");
                    foreach (Component c in d.GetComponents<Component>()) if (c != null) sb.Append(c.GetIl2CppType().Name).Append(' ');
                    sb.AppendLine();
                    Collider col = d.GetComponent<Collider>();
                    if (col != null) sb.AppendLine("  collider " + col.GetIl2CppType().Name + (col.isTrigger ? " trigger" : "") + " size " + col.bounds.size.ToString("F2"));
                    sb.AppendLine("  open '" + d.m_OpenAudio + "' close '" + d.m_CloseAudio + "' block saving " + d.m_BlockSavingWhileInside + " bed " + (d.m_Bed != null ? d.m_Bed.name : "none"));
                    if (d.m_CameraDummy != null) sb.AppendLine("  camera dummy '" + d.m_CameraDummy.name + "' at " + root.InverseTransformPoint(d.m_CameraDummy.transform.position).ToString("F2") + " rot " + (Quaternion.Inverse(root.rotation) * d.m_CameraDummy.transform.rotation).eulerAngles.ToString("F0") + " parent '" + (d.m_CameraDummy.transform.parent != null ? d.m_CameraDummy.transform.parent.name : "-") + "'");
                    if (d.m_ExitPoint != null) sb.AppendLine("  exit point '" + d.m_ExitPoint.name + "' at " + root.InverseTransformPoint(d.m_ExitPoint.transform.position).ToString("F2"));
                    if (d.m_ItemDropBox != null) sb.AppendLine("  item drop box '" + d.m_ItemDropBox.name + "' at " + root.InverseTransformPoint(d.m_ItemDropBox.transform.position).ToString("F2") + " size " + d.m_ItemDropBox.size.ToString("F2"));
                    sb.AppendLine("  door object's own hierarchy:");
                    var sub = new StringBuilder();
                    Walk(sub, d.transform, root, 2);
                    sb.Append(sub.ToString());
                    if (++n >= 4) break;
                }
                if (n > 0) File.AppendAllText(FilePath, sb.ToString() + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Probe] doors: " + e.Message); }
        }

        static float Size(Transform t)
        {
            Bounds b = new Bounds(t.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any ? b.size.magnitude : 0f;
        }

        static void Write(Transform root, string why)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== " + root.name + " | scene '" + lastScene + "' | " + why + " | " + DateTime.Now + " ===");
            sb.AppendLine("world pos " + root.position.ToString("F2") + " rot " + root.eulerAngles.ToString("F1") + " lossy scale " + root.lossyScale.ToString("F3") + ", total size " + Size(root).ToString("F1") + " m");
            Walk(sb, root, root, 0);
            sb.AppendLine();
            File.AppendAllText(FilePath, sb.ToString(), Encoding.UTF8);
        }

        static void Walk(StringBuilder sb, Transform t, Transform root, int level)
        {
            string pad = new string(' ', level * 2);
            Vector3 lp = root.InverseTransformPoint(t.position);
            sb.Append(pad).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (INACTIVE)")
              .Append(" | at ").Append(lp.ToString("F2")).Append(" rot ").Append(t.localEulerAngles.ToString("F0"))
              .Append(" scale ").Append(t.localScale.ToString("F2")).Append(" layer ").Append(t.gameObject.layer);
            var comps = new StringBuilder();
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null) continue;
                string n = c.GetIl2CppType().Name;
                if (n == "Transform") continue;
                comps.Append(n).Append(' ');
            }
            if (comps.Length > 0) sb.Append(" | ").Append(comps.ToString().Trim());
            MeshFilter mf = t.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh m = mf.sharedMesh;
                sb.Append(" | mesh '").Append(m.name).Append("' readable ").Append(m.isReadable).Append(" verts ").Append(m.vertexCount)
                  .Append(" subs ").Append(m.subMeshCount).Append(" size ").Append(m.bounds.size.ToString("F2"));
            }
            Renderer r = t.GetComponent<Renderer>();
            if (r != null)
            {
                sb.Append(" | mats ");
                foreach (Material mm in r.sharedMaterials) sb.Append(mm != null ? mm.name + "(" + (mm.shader != null ? mm.shader.name : "?") + ")" : "null").Append(", ");
            }
            Collider col = t.GetComponent<Collider>();
            if (col != null) sb.Append(" | collider ").Append(col.GetIl2CppType().Name).Append(col.isTrigger ? " trigger" : "").Append(" size ").Append(col.bounds.size.ToString("F2"));
            sb.AppendLine();
            for (int i = 0; i < t.childCount; i++) Walk(sb, t.GetChild(i), root, level + 1);
        }
    }
}
