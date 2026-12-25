using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Il2Cpp;
using Il2CppTLD.ModularElectrolizer;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Working truck dashboard: three gauges (left large RPM, middle small fuel, right large speedometer)
    /// and two buttons (lights, air conditioning). The game's dashboard is part of the interior mesh, with no loose parts:
    /// that's why custom faces and needles are placed on top, in the exact spot (calculated automatically and adjustable with the dashboard adjustment key).
    /// </summary>
    internal partial class Dashboard
    {
        public const int Rpm = 0, Fuel = 1, Vel = 2, Lights = 3, Ac = 4, Trunk = 5, Dome = 6;
        static readonly string[] nameList =
        {
            "indicador IZQUIERDO (RPM, el grande)", "indicador del MEDIO (combustible, el chico)", "indicador DERECHO (velocímetro, el grande)",
            "botón de las LUCES", "botón del AIRE ACONDICIONADO"
        };
        static readonly string[] nameListEn =
        {
            "LEFT gauge (RPM, the big one)", "MIDDLE gauge (fuel, the small one)", "RIGHT gauge (speedometer, the big one)",
            "LIGHTS button", "A/C button"
        };

        struct Frame { public Vector3 p, n; public bool ok; }

        Transform root;
        Vector3 fwdL;
        GameObject group;
        readonly Frame[] frames = new Frame[5];
        readonly Transform[] needles = new Transform[3];
        readonly Renderer[] levers = new Renderer[3];
        readonly Transform[] leverT = new Transform[3];
        readonly Renderer[] leds = new Renderer[3];
        readonly List<Light> headlights = new List<Light>();
        readonly List<Light> rear = new List<Light>();
        // the game's original lights (the same ones that turn on with the aurora)
        readonly List<AuroraLightingSimple> elecSimple = new List<AuroraLightingSimple>();
        readonly List<AuroraModularElectrolizer> elecModular = new List<AuroraModularElectrolizer>();
        readonly List<Transform> elecObjects = new List<Transform>();
        bool elecOk;
        float checkLights = -1f;
        bool childrenManual;

        public bool lights, ac, trunkOpen;
        /// <summary>The bus: its second switch shuts the entry door (it has no A/C: the cab is open to the cold, the user).</summary>
        public bool doorClosed;
        public bool inAdjust;
        int step;
        readonly Frame[] fresh = new Frame[5];

        float rpmM, velM, fuelM = 0.7f, rpmNoise;
        /// <summary>The gearbox's revolutions per minute (set every frame while driving); below 0: worked out from the speed.</summary>
        public float gearRpm = -1f;
        /// <summary>The gearbox's label (N, R, 1..6, D1..D6) for the gear window on the dashboard; null hides it.</summary>
        public string gearLabel;
        Renderer gearR;
        Mesh gearMesh;
        int gearCell = -1;
        static Texture2D gearTex;
        static Material gearMat;
        public float fuel = 0.7f;          // 0..1 (used later, when there is fuel)
        int hover = -1;
        AudioSource srcAc, srcClick;
        float spinAc, gainAc;              // the blower: 0 stopped .. 1 at speed

        static Texture2D[] faces = new Texture2D[7];
        static Shader shWithoutLight, shColor;
        static bool shSearched;
        static readonly Dictionary<int, Material> matsColor = new Dictionary<int, Material>();
        static readonly Material[] matsFace = new Material[5];
        static readonly Material[] matsFaceLight = new Material[5];
        // the bus has its own faces (3 = revs up to 5000, 4 = speed up to 80 km/h): its diesel revs lower and it is slower
        int FaceIdx(int i) { return bus && i == Rpm ? 3 : bus && i == Vel ? 4 : i; }
        float RpmScale { get { return own != null ? own.revScale : bus ? 5000f : 6000f; } }
        /// <summary>The snowmobile: no cabin, so no dome light, no A/C and no trunk button.</summary>
        bool Sled { get { return own != null && own.sled; } }
        /// <summary>The old pickup: a heater on that switch, not A/C.</summary>
        bool Heater { get { return own != null && own.heater; } }
        /// <summary>What the last mark of the speed dial means, in km/h.</summary>
        float VelScale
        {
            get
            {
                if (!Settings.Mph()) return own != null ? own.speedScale : bus ? 80f : 100f;
                return (own != null ? own.speedScaleMph : bus ? 50f : 80f) * KmPerMile;
            }
        }
        const float KmPerMile = 1.609344f;
        static bool mphShown;
        /// <summary>Mod Options, km/h or mph: the dials of all vehicles change (they share their materials).</summary>
        public static void Units()
        {
            if (Settings.Mph() == mphShown) return;
            mphShown = Settings.Mph();
            foreach (int i in new[] { Vel, 4 })
            {
                if (matsFace[i] != null) matsFace[i].mainTexture = Face(InUnit(i));
                if (matsFaceLight[i] != null) matsFaceLight[i].mainTexture = Face(InUnit(i));
            }
            foreach (OwnCar o in OwnCar.All) foreach (CarLook l in o.looks) l.Units();
        }
        /// <summary>The picture of a face: 5 and 6 are the speed dials of the game's cars and of the bus in mph.</summary>
        static int InUnit(int i) { return !Settings.Mph() ? i : i == Vel ? 5 : i == 4 ? 6 : i; }
        readonly Renderer[] facesR = new Renderer[3];
        readonly Renderer[] armsR = new Renderer[3];
        readonly Color[] colNeedle = new Color[3];
        bool lit;

        // ------------------------------------------------------------------ creation

        public static Dashboard Create(Transform root, Vector3 fwdLocal, Vector3 eyeWorld, bool car = false)
        {
            try
            {
                var t = new Dashboard { root = root, car = car, bus = Bus.Is(root), own = OwnCar.Of(root), fwdL = fwdLocal.sqrMagnitude > 0.001f ? fwdLocal.normalized : Vector3.forward };
                t.Prepare(root.InverseTransformPoint(eyeWorld));
                return t;
            }
            catch (Exception e)
            {
                MelonLoader.MelonLogger.Warning("[Dashboard] could not build the dashboard: " + e);
                return null;
            }
        }

        void Prepare(Vector3 eyeL)
        {
            if ((own != null || !Load()) && !LockedList())
            {
                Values(eyeL);
                MelonLoader.MelonLogger.Msg("[Dashboard] positions calculated automatically (if they don't match the gauges, use the dashboard adjustment key)");
            }
            else MelonLoader.MelonLogger.Msg("[Dashboard] positions loaded from the adjustment file");
            Build();
            CreateHeadlights();
            if (!Sled) CreateDome(eyeL);
        }

        // ------------------------------------------------------------------ dome light (1.8.16; model and button 1.8.17)

        public bool dome;
        Light domeLight;
        GameObject domeGroup;
        Transform domeKey;
        Renderer domeLens, domeKeyR;
        Vector3 domeEye;

        /// <summary>
        /// A small lamp on the roof, a bit ahead of the driver's head and toward the middle of the cabin, with its rocker switch beside it.
        /// It sits on the real headliner (a ray against the interior model) unless the player placed it by hand.
        /// </summary>
        void CreateDome(Vector3 eyeL)
        {
            try
            {
                domeEye = eyeL;
                if (domeGroup != null) UnityEngine.Object.Destroy(domeGroup);
                Vector3 rgt = Vector3.Cross(Vector3.up, fwdL).normalized;
                Vector3 p = Vector3.zero, n = Vector3.down;
                bool placed = false;
                foreach (Lamps.Mark m in Lamps.Of(Garage.Family(root.name)))
                    if (m.kind == 'D') { p = m.p; n = m.n; placed = true; }
                if (!placed)
                {
                    Vector3 target = eyeL - rgt * Vector3.Dot(eyeL, rgt) * 0.85f + Vector3.up * 0.5f + fwdL * 0.4f;
                    Vector3 d = (target - eyeL).normalized, hp, hn;
                    if (Ray(Geometry(root), eyeL, d, 1.4f, out hp, out hn) && hn.y < -0.4f) { p = hp; n = hn.normalized; placed = true; }
                }
                if (!placed && bus)
                {
                    // the bus: on its headliner, measured on the model (flat there, y 3.286). The ray up hit the collision at 3.05 and the
                    // lamp hung under the roof (the user)
                    p = new Vector3(-0.35f, 3.282f, 3.75f); n = Vector3.down; placed = true;
                    MelonLoader.MelonLogger.Msg("[Dashboard] bus dome light on the headliner at " + p.ToString("F2"));
                }
                if (!placed)
                {
                    p = eyeL + Vector3.up * (car ? 0.16f : 0.22f) + fwdL * 0.22f; p -= rgt * Vector3.Dot(p, rgt) * 0.6f; n = Vector3.down;
                    // the pickup's headliner is not part of its interior model: straight up to the roof of its collision, which has the same height
                    // (the lamp hung 6 cm under it)
                    try
                    {
                        float best = float.MaxValue;
                        foreach (RaycastHit h in Physics.RaycastAll(root.TransformPoint(p - Vector3.up * 0.15f), root.up, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (h.collider == null || h.distance >= best || !h.collider.transform.IsChildOf(root) || h.collider.name.ToLowerInvariant().Contains("snow")) continue;
                            best = h.distance; p = root.InverseTransformPoint(h.point); placed = true;
                        }
                    }
                    catch (Exception) { }
                }

                domeGroup = new GameObject("WV_Dome");
                domeGroup.transform.SetParent(root, false);
                domeGroup.transform.localPosition = p;
                domeGroup.transform.localRotation = Quaternion.LookRotation(-n, UpOf(n, fwdL));
                Transform g = domeGroup.transform;
                Box(g, "Carcasa", new Vector3(0f, 0f, -0.010f), new Vector3(0.17f, 0.075f, 0.020f), Hood.Mat(new Color(0.46f, 0.44f, 0.41f)));
                Box(g, "Marco", new Vector3(0f, 0f, -0.0205f), new Vector3(0.142f, 0.056f, 0.003f), Hood.Mat(new Color(0.30f, 0.29f, 0.27f)));
                domeLens = Box(g, "Lente", new Vector3(0f, 0f, -0.0225f), new Vector3(0.128f, 0.044f, 0.003f), Hood.Mat(new Color(0.78f, 0.76f, 0.70f))).GetComponent<Renderer>();
                // rocker switch on the side of the lamp that faces the middle of the cabin... or the driver if the lamp is in the middle
                Box(g, "BaseBoton", new Vector3(0.112f, 0f, -0.006f), new Vector3(0.036f, 0.028f, 0.012f), Hood.Mat(new Color(0.10f, 0.10f, 0.11f)));
                domeKey = new GameObject("Tecla").transform;
                domeKey.SetParent(g, false);
                domeKey.localPosition = new Vector3(0.112f, 0f, -0.013f);
                domeKeyR = Box(domeKey, "Tecla", new Vector3(0f, 0f, -0.003f), new Vector3(0.024f, 0.016f, 0.008f), Hood.Mat(new Color(0.20f, 0.20f, 0.21f))).GetComponent<Renderer>();

                var lo = new GameObject("WV_DomeLight");
                lo.transform.SetParent(root, false);
                lo.transform.localPosition = p + n * 0.06f;
                domeLight = lo.AddComponent<Light>();
                lo.transform.SetParent(g, true);
                domeLight.type = LightType.Point;
                domeLight.range = 2.3f;
                domeLight.intensity = 0.9f;
                domeLight.color = new Color(1f, 0.86f, 0.62f);
                domeLight.shadows = LightShadows.None;
                domeLight.renderMode = LightRenderMode.ForcePixel;
                RefreshDome(false);
                MelonLoader.MelonLogger.Msg("[Dashboard] dome light " + (placed ? "on the roof" : "estimated (roof not found)") + " at " + p.ToString("F2"));
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] dome light: " + e.Message); }
        }

        bool domeHover;

        void RefreshDome(bool hover)
        {
            domeHover = hover;
            if (domeLight != null) domeLight.enabled = dome;
            if (domeLens != null) domeLens.sharedMaterial = dome ? MatGloss(new Color(1f, 0.93f, 0.74f)) : Hood.Mat(new Color(0.78f, 0.76f, 0.70f));
            if (domeKey != null) domeKey.localRotation = Quaternion.Euler(0f, dome ? 12f : -12f, 0f);
            if (domeKeyR != null) domeKeyR.sharedMaterial = Hood.Mat(hover ? new Color(0.42f, 0.42f, 0.44f) : new Color(0.20f, 0.20f, 0.21f));
        }

        /// <summary>Is the crosshair on the dome light's switch (or the lamp itself)?</summary>
        bool AimDome(Vector3 o, Vector3 f)
        {
            if (domeKey == null || domeGroup == null) return false;
            foreach (Transform t in new[] { domeKey, domeGroup.transform })
            {
                Vector3 d = t.position - o;
                float dist = d.magnitude;
                if (dist < 0.05f || dist > 1.9f) continue;
                float lim = Mathf.Atan2(t == domeKey ? 0.022f : 0.06f, dist) * Mathf.Rad2Deg + 1.3f;
                if (Vector3.Angle(f, d / dist) < lim) return true;
            }
            return false;
        }
        /// <param name="power">the vehicle has a battery with charge</param>
        public string ToggleDome(bool power)
        {
            if (Sled) { Click(true); return L.T("La moto de nieve no tiene luz de techo", "The snowmobile has no dome light"); }
            if (!dome && !power) { Click(true); return L.T("Sin batería: la luz de techo no enciende", "No battery: the dome light won't turn on"); }
            dome = !dome;
            RefreshDome(domeHover);
            Click(dome);
            return dome ? L.T("Luz de techo encendida", "Dome light on") : L.T("Luz de techo apagada", "Dome light off");
        }

        /// <summary>The battery died or was taken out: the dome light goes off.</summary>
        public void DomePower(bool power)
        {
            if (power || !dome) return;
            dome = false;
            RefreshDome(domeHover);
        }

        // ---- interior geometry (to find the dashboard with rays)
        class Geo3
        {
            public Vector3[] v;
            public int[] t;
        }
        static readonly Dictionary<int, Geo3> cacheGeo = new Dictionary<int, Geo3>();

        static Geo3 Geometry(Transform root)
        {
            Geo3 g;
            int id = root.GetInstanceID();
            if (cacheGeo.TryGetValue(id, out g)) return g;
            var vs = new List<Vector3>();
            var ts = new List<int>();
            var seen = new HashSet<string>();
            try
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string n = r.gameObject.name.ToLowerInvariant();
                    bool busBody = n.EndsWith("mainbody") && Bus.Is(root);     // the bus's interior is part of its single body mesh
                    if ((!n.Contains("interior") && !busBody) || n.Contains("door") || n.Contains("lod1") || n.Contains("lod2")) continue;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    if (!seen.Add(mf.sharedMesh.name)) continue;
                    Matrix4x4 m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    Vector3[] v = mf.sharedMesh.vertices;
                    int baseIx = vs.Count;
                    for (int i = 0; i < v.Length; i++) vs.Add(m.MultiplyPoint3x4(v[i]));
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                    {
                        int[] tr = mf.sharedMesh.GetTriangles(s);
                        for (int i = 0; i < tr.Length; i++) ts.Add(tr[i] + baseIx);
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] interior geometry: " + e.Message); }
            g = new Geo3 { v = vs.ToArray(), t = ts.ToArray() };
            cacheGeo[id] = g;
            MelonLoader.MelonLogger.Msg("[Dashboard] interior geometry: " + g.v.Length + " vertices, " + (g.t.Length / 3) + " triangles");
            return g;
        }

        static bool Ray(Geo3 g, Vector3 o, Vector3 d, float max, out Vector3 point, out Vector3 normal)
        {
            point = o; normal = -d;
            float best = max;
            bool exists = false;
            Vector3[] v = g.v; int[] t = g.t;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 e1 = b - a, e2 = c - a;
                Vector3 p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (det > -1e-8f && det < 1e-8f) continue;
                float inv = 1f / det;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float w = Vector3.Dot(d, q) * inv;
                if (w < 0f || u + w > 1f) continue;
                float tt = Vector3.Dot(e2, q) * inv;
                if (tt < 0.05f || tt >= best) continue;
                best = tt; exists = true;
                Vector3 nn = Vector3.Cross(e1, e2).normalized;
                if (Vector3.Dot(nn, d) > 0f) nn = -nn;
                normal = nn;
            }
            if (exists) point = o + d * best;
            return exists;
        }

        /// <summary>Buttons: lights, A/C and the trunk (cars: unlock; pickup: tailgate), placed right below the lights button.</summary>
        int Buttons { get { return bus || Sled ? 1 : car && (!Settings.CarTrunkButton() || own != null && own.bed) ? 2 : 3; } }     // the bus: only the lights (no A/C, no trunk; the door is opened on foot, the user)

        Frame BtnFrame(int j, float k)
        {
            if (j < 2) return frames[3 + j];
            Frame f = frames[3];
            if (own != null) { f.p = own.trunkSwitch; return f; }       // one more in its row of switches
            f.p = f.p - UpOf(f.n, fwdL) * 0.062f * k;
            return f;
        }

        // Initial positions: rays are cast from the driver's eyes toward where each gauge / button is in the normal view,
        // and the ray finds the dashboard's real surface (distance and tilt).
        void Values(Vector3 eyeL)
        {
            Geo3 g = Geometry(root);
            Vector3 rgt = Vector3.Cross(Vector3.up, fwdL).normalized;
            // (horizontal offset in degrees, vertical offset in degrees) of each element relative to looking straight ahead
            float[,] ang = { { -11.3f, 3.1f }, { -5.1f, 3.1f }, { 1.5f, 3.1f }, { 21.6f, -1.7f }, { 25.2f, -1.7f } };
            // the bus: you sit high and the instrument panel is low, behind the (almost flat) steering wheel: gauges 15° down, switches 19° down
            if (bus) ang = new float[,] { { -9f, -15f }, { -3.5f, -15f }, { 2f, -15f }, { 19f, -19f }, { 23f, -19f } };
            Vector3 nGroup = Vector3.zero;
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = Quaternion.AngleAxis(ang[i, 0], Vector3.up) * Quaternion.AngleAxis(-ang[i, 1], rgt) * fwdL;
                Vector3 p, n;
                if (!Ray(g, eyeL, d.normalized, 2.2f, out p, out n)) { p = eyeL + d.normalized * 0.8f; n = -fwdL; }
                frames[i] = new Frame { p = p, n = n, ok = true };
                if (i < 3) nGroup += n;
            }
            // the three gauges share the same tilt
            if (nGroup.sqrMagnitude > 0.01f)
            {
                nGroup.Normalize();
                for (int i = 0; i < 3; i++) frames[i].n = nGroup;
            }
        }

        // ---- already adjusted positions (they ship with the mod: nobody has to calibrate anything)
        public bool car;          // car: own adjustment file and own fixed positions
        public bool bus;          // prison bus: own adjustment file, positions worked out on its own dashboard (no fixed set yet)

        // Fixed positions for CARS (tuned in game, from WorkingVehicles_dashboard_car.txt). Same format as the truck set.
        static readonly string[] lockedSetCar =
        {
            "0|-0.5737466;1.2500631;1.1483138|-1.3345952E-07;-0.0023747745;-0.9999972",
            "1|-0.47225;1.2454014;1.1424682|-1.3345952E-07;-0.0023747745;-0.9999972",
            "2|-0.3626445;1.2472494;1.147333|-1.3345952E-07;-0.0023747745;-0.9999972",
            "3|-0.03830439;1.2117085;1.0586061|0.023979045;-0.025487674;-0.99938756",
            "4|0.024502099;1.2169034;1.0586624|0.023984458;-0.025505256;-0.9993869"
        };

        // Fixed positions for the PRISON BUS (tuned in game by the user, from WorkingVehicles_dashboard_bus.txt, size 1.54).
        static readonly string[] lockedSetBus =
        {
            "0|-0.79130155;1.9901032;4.2779956|0;0.31125268;-0.95032716",
            "1|-1.1675336;2.0064323;4.2833433|0;0.31125268;-0.95032716",
            "2|-1.0185721;1.9772016;4.27377|0;0.31125268;-0.95032716",
            "3|-0.41762394;2.0084567;4.2840066|0;0.3112527;-0.9503272",
            "4|-0.4156069;1.9269172;4.2573004|0;0.3112527;-0.9503272"
        };

        static readonly string[] lockedSetTruck =
        {
            "0|-0.58223164;1.459719;1.0756372|-9.933013E-07;-0.0023766332;-0.9999972",
            "1|-0.47383898;1.4523416;1.069798|-9.933013E-07;-0.0023766332;-0.9999972",
            "2|-0.3691669;1.4555166;1.0746597|-9.933013E-07;-0.0023766332;-0.9999972",
            "3|-0.035687923;1.4166596;0.986107|0.02397408;-0.025496311;-0.9993874",
            "4|0.03255564;1.4168577;0.99598587|0.023978107;-0.025502836;-0.9993871"
        };

        bool LockedList()
        {
            try
            {
                if (own != null) { OwnFrames(); return true; }
                string[] lockedSet = bus ? lockedSetBus : car ? lockedSetCar : lockedSetTruck;
                if (lockedSet.Length < 5) return false;
                foreach (string l in lockedSet)
                {
                    string[] p = l.Split('|');
                    int k = int.Parse(p[0], CultureInfo.InvariantCulture);
                    frames[k] = new Frame { p = ReadV(p[1]), n = ReadV(p[2]).normalized, ok = true };
                }
                MelonLoader.MelonLogger.Msg("[Dashboard] fixed positions of the mod (already adjusted)");
                return true;
            }
            catch (Exception) { return false; }
        }

        // ---- adjustment file
        string FilePath() { if (bus) return Cfg.DataFile("WorkingVehicles_dashboard_bus.txt", "WorkingVehicles_dashboard_bus.txt"); return car ? Cfg.DataFile("WorkingVehicles_dashboard_car.txt", "WorkingVehicles_dashboard_car.txt") : Cfg.DataFile("WorkingVehicles_dashboard.txt", "CamionetaConducible_tablero.txt"); }

        bool Load()
        {
            try
            {
                if (!File.Exists(FilePath())) return false;
                int n = 0;
                foreach (string l in File.ReadAllLines(FilePath()))
                {
                    string[] p = l.Split('|');
                    int k;
                    if (p.Length < 3 || !int.TryParse(p[0], out k) || k < 0 || k > 4) continue;
                    Vector3 pt = ReadV(p[1]), nm = ReadV(p[2]);
                    if (nm.sqrMagnitude < 0.5f) continue;
                    frames[k] = new Frame { p = pt, n = nm.normalized, ok = true };
                    n++;
                }
                return n == 5;
            }
            catch (Exception) { return false; }
        }

        static Vector3 ReadV(string s)
        {
            string[] c = s.Split(';');
            if (c.Length != 3) return Vector3.zero;
            return new Vector3(float.Parse(c[0], CultureInfo.InvariantCulture), float.Parse(c[1], CultureInfo.InvariantCulture), float.Parse(c[2], CultureInfo.InvariantCulture));
        }

        static string V(Vector3 v) { return v.x.ToString("R", CultureInfo.InvariantCulture) + ";" + v.y.ToString("R", CultureInfo.InvariantCulture) + ";" + v.z.ToString("R", CultureInfo.InvariantCulture); }

        void Save()
        {
            try
            {
                var sb = new StringBuilder();
                for (int i = 0; i < 5; i++) sb.AppendLine(i + "|" + V(frames[i].p) + "|" + V(frames[i].n));
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath()));
                File.WriteAllText(FilePath(), sb.ToString(), Encoding.UTF8);
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ materials and meshes

        static void FindShaders()
        {
            if (shSearched) return;
            shSearched = true;
            foreach (string n in new[] { "Unlit/Texture", "Sprites/Default", "UI/Default" })
            {
                Shader sh = Shader.Find(n);
                if (sh != null) { shWithoutLight = sh; break; }
            }
            foreach (string n in new[] { "Unlit/Color", "Sprites/Default", "UI/Default" })
            {
                Shader sh = Shader.Find(n);
                if (sh != null) { shColor = sh; break; }
            }
            MelonLoader.MelonLogger.Msg("[Dashboard] unlit shaders: faces = " + (shWithoutLight != null ? shWithoutLight.name : "none (the engine one is used)") + ", colors = " + (shColor != null ? shColor.name : "none (the engine one is used)"));
        }

        static Shader WithoutLight() { FindShaders(); return shWithoutLight; }

        static Texture2D Face(int i)
        {
            if (faces[i] != null) return faces[i];
            string[] shortName = { "dashboard_rpm.png", "dashboard_fuel.png", "dashboard_speed.png", "dashboard_rpm_bus.png", "dashboard_speed_bus.png", "dashboard_speed_mph.png", "dashboard_speed_bus_mph.png" };
            try
            {
                using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("WorkingVehicles." + shortName[i]))
                {
                    if (st != null)
                    {
                        var ms = new MemoryStream();
                        st.CopyTo(ms);
                        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                        if (ImageConversion.LoadImage(t, ms.ToArray()))
                        {
                            t.wrapMode = TextureWrapMode.Clamp;
                            t.filterMode = FilterMode.Bilinear;
                            t.anisoLevel = 4;
                            t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                            faces[i] = t;
                        }
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] face " + shortName[i] + ": " + e.Message); }
            return faces[i];
        }

        /// <summary>The gear window's picture: a 4x4 sheet of N, R, 1..6, D1..D6 (amber digits on a black LCD).</summary>
        static Material GearMat()
        {
            if (gearMat != null) return gearMat;
            try
            {
                using (Stream st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("WorkingVehicles.dashboard_gear.png"))
                {
                    if (st != null)
                    {
                        var ms = new MemoryStream();
                        st.CopyTo(ms);
                        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                        if (ImageConversion.LoadImage(t, ms.ToArray()))
                        {
                            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.anisoLevel = 4;
                            t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                            gearTex = t;
                        }
                    }
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] gear window: " + e.Message); }
            Shader sh = WithoutLight();
            Material m = sh != null ? new Material(sh) : new Material(Hood.Mat(Color.white));
            try { if (gearTex != null) m.mainTexture = gearTex; } catch (Exception) { }
            try { m.color = Color.white; } catch (Exception) { }
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            gearMat = m;
            return m;
        }

        static int GearCell(string label)
        {
            if (string.IsNullOrEmpty(label)) return -1;
            if (label == "N") return 0;
            if (label == "R") return 1;
            if (label == "D") return 14;
            int n;
            if (label[0] == 'D' && label.Length > 1 && int.TryParse(label.Substring(1), out n)) return n >= 1 && n <= 6 ? 7 + n : -1;
            if (int.TryParse(label, out n)) return n >= 1 && n <= 6 ? 1 + n : -1;
            return -1;
        }

        void SetGearCell(int cell)
        {
            if (gearMesh == null || cell == gearCell) return;
            gearCell = cell;
            if (cell < 0) return;
            float u0 = (cell % 4) / 4f, u1 = u0 + 0.25f, v1 = 1f - (cell / 4) / 4f, v0 = v1 - 0.25f;
            var uv = new Vector2[8];
            for (int s = 0; s < 2; s++)
            {
                uv[s * 4 + 0] = new Vector2(u0, v0); uv[s * 4 + 1] = new Vector2(u1, v0);
                uv[s * 4 + 2] = new Vector2(u1, v1); uv[s * 4 + 3] = new Vector2(u0, v1);
            }
            gearMesh.uv = uv;
        }

        static Material MatFace(int i)
        {
            if (matsFace[i] != null) return matsFace[i];
            Shader sh = WithoutLight();
            Material m = sh != null ? new Material(sh) : new Material(Hood.Mat(Color.white));
            try { m.mainTexture = Face(InUnit(i)); } catch (Exception) { }
            try { m.color = Color.white; } catch (Exception) { }
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            matsFace[i] = m;
            return m;
        }

        /// <summary>Face that receives the scene's light (dark at night, like the rest of the dashboard).</summary>
        static Material MatFaceLight(int i)
        {
            if (matsFaceLight[i] != null) return matsFaceLight[i];
            Material m = new Material(Hood.Mat(Color.white));
            try { m.mainTexture = Face(InUnit(i)); } catch (Exception) { }
            try { m.color = new Color(0.85f, 0.85f, 0.85f); } catch (Exception) { }
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            matsFaceLight[i] = m;
            return m;
        }

        /// <summary>With the engine running the gauges are lit by their own light; off, they are only visible if light reaches them.</summary>
        void Illuminate(bool on, bool force)
        {
            if (!force && on == lit) return;
            lit = on;
            if (own != null) IlluminateOwn(on);
            for (int i = 0; i < 3; i++)
            {
                if (facesR[i] != null) facesR[i].sharedMaterial = on ? MatFace(FaceIdx(i)) : MatFaceLight(FaceIdx(i));
                if (armsR[i] != null) armsR[i].sharedMaterial = on ? MatGloss(colNeedle[i]) : Hood.Mat(colNeedle[i] * 0.8f);
            }
        }

        /// <summary>Flat color that doesn't depend on light (needles, warning lights).</summary>
        static Material MatGloss(Color c)
        {
            int k = ((int)(c.r * 255f) << 16) | ((int)(c.g * 255f) << 8) | (int)(c.b * 255f);
            Material m;
            if (matsColor.TryGetValue(k, out m) && m != null) return m;
            FindShaders();
            Shader sh = shColor;
            if (sh != null)
            {
                m = new Material(sh);
                try { m.mainTexture = Texture2D.whiteTexture; } catch (Exception) { }
                m.color = c;
            }
            else m = new Material(Hood.Mat(c));
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            matsColor[k] = m;
            return m;
        }

        /// <summary>Rectangle with cut corners (headlight glass), visible from both sides.</summary>
        static Mesh Rect(float w, float h)
        {
            float a = w * 0.5f, b = h * 0.5f, c = Mathf.Min(a, b) * 0.35f;
            Vector2[] p = { new Vector2(-a + c, -b), new Vector2(a - c, -b), new Vector2(a, -b + c), new Vector2(a, b - c), new Vector2(a - c, b), new Vector2(-a + c, b), new Vector2(-a, b - c), new Vector2(-a, -b + c) };
            int n = p.Length;
            var v = new Vector3[n * 2 + 2]; var nr = new Vector3[n * 2 + 2]; var uv = new Vector2[n * 2 + 2];
            for (int i = 0; i < n; i++) { v[i] = new Vector3(p[i].x, p[i].y, 0f); nr[i] = -Vector3.forward; uv[i] = new Vector2(0.5f, 0.5f); v[n + i] = v[i]; nr[n + i] = Vector3.forward; uv[n + i] = uv[i]; }
            v[2 * n] = Vector3.zero; nr[2 * n] = -Vector3.forward; uv[2 * n] = new Vector2(0.5f, 0.5f);
            v[2 * n + 1] = Vector3.zero; nr[2 * n + 1] = Vector3.forward; uv[2 * n + 1] = new Vector2(0.5f, 0.5f);
            var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                t.Add(2 * n); t.Add(i); t.Add(j);
                t.Add(2 * n + 1); t.Add(n + j); t.Add(n + i);
            }
            var m = new Mesh();
            m.vertices = v; m.normals = nr; m.uv = uv; m.SetTriangles(t.ToArray(), 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh Disc(float r, int n)
        {
            var v = new Vector3[n + 1]; var uv = new Vector2[n + 1]; var nr = new Vector3[n + 1];
            v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f); nr[0] = -Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                v[i + 1] = new Vector3(cx * r, cy * r, 0f);
                uv[i + 1] = new Vector2(0.5f + cx * 0.5f, 0.5f + cy * 0.5f);
                nr[i + 1] = -Vector3.forward;
            }
            var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int a = i + 1, b = (i + 1) % n + 1;
                t.Add(0); t.Add(a); t.Add(b);       // both faces, so it doesn't depend on the winding direction
                t.Add(0); t.Add(b); t.Add(a);
            }
            var m = new Mesh { vertices = v, uv = uv, normals = nr };
            m.SetTriangles(t.ToArray(), 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh NeedleMesh(float length, float width)
        {
            var v = new[] { new Vector3(0f, length, 0f), new Vector3(-width, 0f, 0f), new Vector3(width, 0f, 0f), new Vector3(0f, -length * 0.2f, 0f) };
            var nr = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            var uv = new[] { new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0f) };
            var t = new[] { 0, 1, 2, 0, 2, 1, 3, 2, 1, 3, 1, 2 };
            var m = new Mesh { vertices = v, normals = nr, uv = uv };
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static GameObject Part(Transform parent, string names, Mesh m, Material mat, Vector3 pos)
        {
            var o = new GameObject(names);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = pos;
            o.AddComponent<MeshFilter>().sharedMesh = m;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return o;
        }

        static GameObject Box(Transform parent, string names, Vector3 pos, Vector3 size, Material mat)
        {
            GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = names;
            Collider col = o.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = pos;
            o.transform.localScale = size;
            o.GetComponent<Renderer>().sharedMaterial = mat;
            return o;
        }

        static Vector3 UpOf(Vector3 n, Vector3 fwd)
        {
            Vector3 u = Vector3.up - n * Vector3.Dot(Vector3.up, n);
            if (u.sqrMagnitude < 1e-4f) u = fwd;
            return u.normalized;
        }

        // ------------------------------------------------------------------ assembly

        /// <summary>Of the gauges and buttons (Mod Options); a car of the mod's own has its own ones, part of its model.</summary>
        float Size() { return own != null ? 1f : Settings.Tune(bus ? VehKind.Bus : car ? VehKind.Car : VehKind.Truck).dashboardSize; }
        float builtSize;

        void Build()
        {
            if (group != null) UnityEngine.Object.Destroy(group);
            group = new GameObject("WV_Dashboard");
            group.transform.SetParent(root, false);
            float k = builtSize = Size();

            // gauges: 0 = RPM (large), 1 = fuel (small), 2 = speedometer (large)
            float[] diam = { 0.088f, 0.050f, 0.088f };
            if (own != null) BuildOwn();
            else for (int i = 0; i < 3; i++)
            {
                Frame m = frames[i];
                float d = diam[i] * k;
                var frameT = new GameObject("Indicador" + i).transform;
                frameT.SetParent(group.transform, false);
                frameT.localPosition = m.p + m.n * 0.004f;
                frameT.localRotation = Quaternion.LookRotation(-m.n, UpOf(m.n, fwdL));
                facesR[i] = Part(frameT, "Cara", Disc(d * 0.5f, 48), MatFace(FaceIdx(i)), Vector3.zero).GetComponent<Renderer>();
                var piv = new GameObject("Aguja").transform;
                piv.SetParent(frameT, false);
                piv.localPosition = new Vector3(0f, 0f, -0.0013f);
                Color ca = i == 1 ? new Color(0.95f, 0.18f, 0.12f) : new Color(1f, 0.55f, 0.12f);
                colNeedle[i] = ca;
                armsR[i] = Part(piv, "Brazo", NeedleMesh(d * 0.40f, d * 0.035f), MatGloss(ca), Vector3.zero).GetComponent<Renderer>();
                Part(frameT, "Eje", Disc(d * 0.07f, 16), Hood.Mat(new Color(0.12f, 0.12f, 0.13f)), new Vector3(0f, 0f, -0.0022f));
                needles[i] = piv;
            }

            // the gear window (the user: on the dashboard instead of on the screen): a small LCD under the fuel gauge
            try
            {
                Frame fm = frames[1];
                if (own != null) fm.n = own.gearN;
                float side = own != null ? own.gearSide : 0.030f * k;
                var gw = new GameObject("Marcha").transform;
                gw.SetParent(group.transform, false);
                Vector3 up = UpOf(fm.n, fwdL);
                gw.localPosition = own != null ? own.gearAt + own.gearN * 0.0022f : fm.p + fm.n * 0.004f - up * (0.025f * k + 0.5f * side + 0.004f * k);
                gw.localRotation = Quaternion.LookRotation(-fm.n, up);
                float a = side * 0.5f;
                gearMesh = new Mesh();
                var v = new[] { new Vector3(-a, -a, 0f), new Vector3(a, -a, 0f), new Vector3(a, a, 0f), new Vector3(-a, a, 0f),
                                new Vector3(-a, -a, 0f), new Vector3(a, -a, 0f), new Vector3(a, a, 0f), new Vector3(-a, a, 0f) };
                var nr = new Vector3[8];
                for (int q = 0; q < 8; q++) nr[q] = q < 4 ? -Vector3.forward : Vector3.forward;
                gearMesh.vertices = v; gearMesh.normals = nr; gearMesh.uv = new Vector2[8];
                gearMesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 }, 0);
                gearMesh.RecalculateBounds();
                gearR = Part(gw, "Visor", gearMesh, GearMat(), new Vector3(0f, 0f, -0.0008f)).GetComponent<Renderer>();
                Box(gw, "Marco", new Vector3(0f, 0f, 0.001f), new Vector3(side * 1.12f, side * 1.12f, 0.003f), Hood.Mat(new Color(0.07f, 0.07f, 0.08f)));
                gearCell = -1;
                gearR.enabled = false;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] gear window: " + e.Message); }

            // buttons: 3 = lights, 4 = air conditioning
            for (int j = 0; j < Buttons; j++)
            {
                Frame m = BtnFrame(j, k);
                var frameT = new GameObject("Boton" + j).transform;
                frameT.SetParent(group.transform, false);
                frameT.localPosition = m.p + m.n * 0.003f;
                frameT.localRotation = Quaternion.LookRotation(-m.n, UpOf(m.n, fwdL));
                Material dark = Hood.Mat(new Color(0.10f, 0.10f, 0.11f));
                float wide = Sled ? 0.60f : 1f;             // (between the two dials of the snowmobile there is little room)
                Box(frameT, "Base", new Vector3(0f, 0f, -0.003f), own != null ? new Vector3(0.062f * wide, 0.025f, 0.008f) : new Vector3(0.036f, 0.030f, 0.008f) * k, dark);
                var pal = new GameObject("Palanca").transform;
                pal.SetParent(frameT, false);
                pal.localPosition = new Vector3(0f, 0f, -0.008f * k);
                GameObject p = Box(pal, "Tecla", new Vector3(0f, 0f, -0.003f * k), own != null ? new Vector3(0.040f * wide, 0.017f, 0.008f) : new Vector3(0.026f, 0.016f, 0.008f) * k, Hood.Mat(new Color(0.20f, 0.20f, 0.21f)));
                leverT[j] = pal;
                levers[j] = p.GetComponent<Renderer>();
                GameObject led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                led.name = "Luz";
                Collider col = led.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);
                led.transform.SetParent(frameT, false);
                led.transform.localPosition = own != null ? new Vector3(0.026f * wide, 0f, -0.0075f) : new Vector3(0f, 0.0105f * k, -0.0105f * k);
                led.transform.localScale = new Vector3(0.0055f, 0.0055f, 0.0055f) * k;
                leds[j] = led.GetComponent<Renderer>();
            }
            Illuminate(false, true);
            RefreshButtons();
        }

        readonly List<GameObject> lenses = new List<GameObject>();

        void CreateHeadlights()
        {
            foreach (Light l in headlights) if (l != null) UnityEngine.Object.Destroy(l.gameObject);
            foreach (GameObject g in lenses) if (g != null) UnityEngine.Object.Destroy(g);
            headlights.Clear(); lenses.Clear();
            if (own != null) { CreateLampsOwn(); return; }
            Vector3 rgt = Vector3.Cross(Vector3.up, fwdL).normalized;
            // headlight positions: the model's if valid; otherwise, calculated from the body size
            var pos = new List<Vector3>();
            var posT = new List<Vector3>();
            float back = -2.3f, halfT = 0.9f, lowT = 0f;
            try
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    bool isF = n.Contains("auroraelectrolizer_headlight"), isT = n.Contains("auroraelectrolizer_taillight");
                    if (!isF && !isT) continue;
                    Vector3 p = root.InverseTransformPoint(t.position);
                    MelonLoader.MelonLogger.Msg("[Dashboard] headlight of model '" + t.name + "' at (" + p.x.ToString("F2") + ", " + p.y.ToString("F2") + ", " + p.z.ToString("F2") + ")");
                    if (isF && p.magnitude > 0.5f && Vector3.Dot(p, fwdL) > 1f) pos.Add(p);
                    if (isT && p.magnitude > 0.5f && Vector3.Dot(p, fwdL) < -1f) posT.Add(p);
                }
            }
            catch (Exception) { }
            if (pos.Count != 2)
            {
                pos.Clear();
                float front = 2.3f, half = 0.9f, low = 0f;
                try
                {
                    bool exists = false; float fmax = 0f, fmin = 0f, wmax = 0f, ymin = 0f;
                    foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                    {
                        if (r == null || r.GetComponent<MeshFilter>() == null) continue;
                        if (group != null && r.transform.IsChildOf(group.transform)) continue;
                        string nr = r.gameObject.name.ToLowerInvariant();
                        if (nr.Contains("wheel") || nr.Contains("tire") || nr.Contains("snow") || nr.StartsWith("wv_")) continue;
                        if (nr.Contains("lod1") || nr.Contains("lod2") || nr.Contains("glass")) continue;
                        MeshFilter mfb = r.GetComponent<MeshFilter>();
                        if (mfb.sharedMesh == null) continue;
                        Bounds lb = mfb.sharedMesh.bounds;
                        float zf = -99f, zb = 99f, wmx = 0f, ymn = 99f;
                        for (int c = 0; c < 8; c++)
                        {
                            Vector3 corner = lb.center + new Vector3((c & 1) == 0 ? -lb.extents.x : lb.extents.x, (c & 2) == 0 ? -lb.extents.y : lb.extents.y, (c & 4) == 0 ? -lb.extents.z : lb.extents.z);
                            Vector3 q = root.InverseTransformPoint(mfb.transform.TransformPoint(corner));
                            float zz = Vector3.Dot(q, fwdL);
                            zf = Mathf.Max(zf, zz); zb = Mathf.Min(zb, zz);
                            wmx = Mathf.Max(wmx, Mathf.Abs(Vector3.Dot(q, rgt)));
                            ymn = Mathf.Min(ymn, q.y);
                        }
                        if (zf > 3.5f || zb < -3.5f) continue;
                        if (!exists || zf > fmax) fmax = zf;
                        if (!exists || zb < fmin) fmin = zb;
                        if (wmx < 1.4f && wmx > wmax) wmax = wmx;
                        if (!exists || ymn < ymin) ymin = ymn;
                        exists = true;
                    }
                    if (exists) { front = fmax; half = wmax; low = ymin; back = fmin; halfT = wmax; lowT = ymin; }
                }
                catch (Exception) { }
                MelonLoader.MelonLogger.Msg("[Dashboard] headlights calculated: front " + front.ToString("F2") + ", rear " + back.ToString("F2") + ", half width " + half.ToString("F2") + ", base " + low.ToString("F2"));
                float y = low + 1.05f;
                posT.Clear();
                posT.Add(fwdL * (back + 0.02f) + rgt * (-halfT * 0.52f) + Vector3.up * (lowT + 0.775f));
                posT.Add(fwdL * (back + 0.02f) + rgt * (halfT * 0.52f) + Vector3.up * (lowT + 0.775f));
                pos.Add(fwdL * (front - 0.285f) + rgt * (-half * 0.74f) + Vector3.up * y);
                pos.Add(fwdL * (front - 0.285f) + rgt * (half * 0.74f) + Vector3.up * y);
            }
            if (Bus.Is(root))
            {
                // the bus's lamps, measured on its model: the round headlights at the front of the fenders and the round lamps low on the rear
                // (the size-based guess above put them inside the bus, at the length of a truck)
                pos.Clear(); posT.Clear();
                pos.Add(new Vector3(-1.11f, 1.38f, 6.32f)); pos.Add(new Vector3(1.11f, 1.38f, 6.32f));     // ends at z 6.25: inside the lamp
                posT.Add(new Vector3(-1.03f, 0.29f, -6.06f)); posT.Add(new Vector3(1.03f, 0.29f, -6.06f));
            }
            // tuning: headlights lower and further back; taillights higher and a bit forward
            for (int i = 0; i < pos.Count; i++) pos[i] += -fwdL * 0.07f + Vector3.down * 0.13f;
            for (int i = 0; i < posT.Count; i++) posT[i] += fwdL * 0.03f + Vector3.up * 0.11f;
            // 1.8.17: the lamps glow with the vehicle's OWN texture (see Lamps.Lamp): the guessed positions above only say where to look.
            // The lamps the player marked (debug mode, lamp key) win; a side that was not marked uses the other side's mark, mirrored.
            body = Lamps.Read(root, group);
            var marks = Lamps.Of(Garage.Family(root.name), body);
            float mid = 0f;
            if (body.v.Length > 0)
            {
                float lo = 1e9f, hi = -1e9f;
                foreach (Vector3 q in body.v) { float s = Vector3.Dot(q, rgt); lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s); }
                mid = (lo + hi) * 0.5f;
            }
            int found = 0, byHand = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                bool rear = pass == 1;
                List<Vector3> guesses = rear ? posT : pos;
                Vector3 outward = rear ? -fwdL : fwdL;
                char kind = rear ? 'R' : 'F';
                foreach (Vector3 p0 in guesses)
                {
                    float side = Mathf.Sign(Vector3.Dot(p0, rgt) - mid);
                    Lamps.Mark own = null, other = null;
                    foreach (Lamps.Mark m in marks)
                    {
                        if (m.kind != kind) continue;
                        if (Mathf.Sign(Vector3.Dot(m.p, rgt) - mid) == side) own = m; else other = m;
                    }
                    int seed = -1;
                    bool marked = false;
                    Vector3 at = p0;
                    Lamps.Mark use = own;
                    if (use == null && other != null)
                    {
                        Vector3 mp = other.p - rgt * (2f * (Vector3.Dot(other.p, rgt) - mid));
                        Vector3 mn = other.n - rgt * (2f * Vector3.Dot(other.n, rgt));
                        use = new Lamps.Mark { kind = kind, p = mp, n = mn, w = other.w, h = other.h };
                    }
                    if (use != null)
                    {
                        seed = Lamps.Ray(body, use.p + use.n * 0.3f, -use.n, 0.6f, out at);
                        if (seed >= 0) { byHand++; marked = true; }
                    }
                    if (seed < 0) { seed = Lamps.Guess(body, p0, outward, rgt, rear); if (seed >= 0) at = body.c[seed]; }
                    string why, nameL = rear ? "WV_TailGlow" : "WV_HeadGlow";
                    Color tint = rear ? new Color(1f, 0.13f, 0.08f, 1f) : new Color(1f, 0.97f, 0.88f, 1f);
                    GameObject glow = marked && use.w > 0f ? Lamps.Cut(root, body, seed, use, tint, nameL, out why) : Lamps.Lamp(root, body, seed, at, tint, nameL, out why);
                    MelonLoader.MelonLogger.Msg("[Lamps] '" + root.name + "' " + (rear ? "taillight" : "headlight") + (side > 0f ? " right" : " left") + (use != null ? (own != null ? " (marked)" : " (mirrored mark)") : " (guessed)") + ": " + (glow != null ? "lit, " : "not lit, ") + why);
                    if (glow != null) { lenses.Add(glow); found++; }
                    // 1.8.21: the light that lights the world is back where it was up to 1.8.15 (the user liked it): the headlight's spot
                    // at the guessed spot, the taillight's red glow a little inside the rear. Only the glowing glass comes from the model.
                    if (!rear) { headlights.Add(NewLight(p0, true)); continue; }
                    var lr = new GameObject("WV_TailLight");
                    lr.transform.SetParent(root, false);
                    lr.transform.localPosition = p0 - fwdL * 0.22f;
                    Light lz = lr.AddComponent<Light>();
                    lz.type = LightType.Point; lz.range = 2.4f; lz.intensity = 0.55f; lz.color = new Color(1f, 0.1f, 0.05f);
                    lz.shadows = LightShadows.None; lz.renderMode = LightRenderMode.ForcePixel;
                    headlights.Add(lz);
                }
            }
            ApplyLights();
            MelonLoader.MelonLogger.Msg("[Lamps] '" + root.name + "': " + found + "/" + (pos.Count + posT.Count) + " lamps lit from the model's texture (" + byHand + " placed by hand), body mesh " + body.Tris + " triangles");
        }

        Lamps.Body body;

        void FindElectrolyzers()
        {
            elecSimple.Clear(); elecModular.Clear(); elecObjects.Clear(); elecOk = false;
            try
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (!n.Contains("auroraelectrolizer_headlight") && !n.Contains("auroraelectrolizer_taillight")) continue;
                    var sb = new StringBuilder();
                    foreach (Component c in t.GetComponents<Component>()) if (c != null) sb.Append(c.GetType().Name).Append(' ');
                    AuroraLightingSimple a = t.GetComponent<AuroraLightingSimple>();
                    AuroraModularElectrolizer m = t.GetComponent<AuroraModularElectrolizer>();
                    if (a == null && m == null) { a = t.GetComponentInParent<AuroraLightingSimple>(); m = t.GetComponentInParent<AuroraModularElectrolizer>(); }
                    MelonLoader.MelonLogger.Msg("[Dashboard] game light '" + t.name + "': components = " + sb + ", simple=" + (a != null) + ", modular=" + (m != null));
                    elecObjects.Add(t);
                    if (a != null && !elecSimple.Contains(a)) elecSimple.Add(a);
                    if (m != null && !elecModular.Contains(m)) elecModular.Add(m);
                }
                elecOk = elecSimple.Count + elecModular.Count > 0;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] game lights: " + e.Message); elecOk = false; }
            MelonLoader.MelonLogger.Msg("[Dashboard] lights: " + (elecOk ? "the game's originals are used (like with the aurora)" : "could not find the originals, using own lights"));
        }

        void PutChildrenManual(bool on)
        {
            foreach (Transform t in elecObjects)
            {
                if (t == null) continue;
                for (int i = 0; i < t.childCount; i++)
                {
                    Transform h = t.GetChild(i);
                    string nh = h.name.ToLowerInvariant();
                    if (nh == "light" || nh == "lightshaft") h.gameObject.SetActive(on);
                }
            }
            childrenManual = on;
        }

        bool ChildrenActive()
        {
            foreach (Transform t in elecObjects)
            {
                if (t == null) continue;
                for (int i = 0; i < t.childCount; i++)
                    if (t.GetChild(i).name.ToLowerInvariant() == "light" && t.GetChild(i).gameObject.activeSelf) return true;
            }
            return false;
        }

        Light NewLight(Vector3 pLocal, bool fore)
        {
            var go = new GameObject(fore ? "WV_Headlight" : "WV_TailLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pLocal;
            Vector3 dir = fore ? fwdL : -fwdL;
            Vector3 rgt = Vector3.Cross(Vector3.up, dir).normalized;
            go.transform.localRotation = Quaternion.AngleAxis(fore ? (Bus.Is(root) ? 8f : 3f) : 0f, rgt) * Quaternion.LookRotation(dir, Vector3.up);   // the bus's beams land closer
            Light l = go.AddComponent<Light>();
            if (fore)
            {
                l.type = LightType.Spot; l.spotAngle = 42f; l.range = 45f; l.intensity = 3.5f; l.renderMode = LightRenderMode.ForcePixel;
                l.color = new Color(1f, 0.93f, 0.78f);
            }
            else
            {
                l.type = LightType.Point; l.range = 1.0f; l.intensity = 0.35f;
                l.color = new Color(1f, 0.12f, 0.06f);
            }
            l.shadows = LightShadows.None;
            return l;
        }

        // ------------------------------------------------------------------ state

        void ApplyLights()
        {
            foreach (Light l in headlights) if (l != null) l.enabled = lights;
            foreach (GameObject g in lenses) if (g != null) g.SetActive(lights);
            if (!elecOk) return;
            try
            {
                foreach (AuroraLightingSimple a in elecSimple) if (a != null) a.SetExternalPowerState(lights);
                foreach (AuroraModularElectrolizer m in elecModular) if (m != null) m.ExternalPowerActive = lights;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Dashboard] SetExternalPowerState: " + e.Message); }
            if (!lights && childrenManual) PutChildrenManual(false);
            checkLights = lights ? 0.8f : -1f;
        }

        void RefreshButtons()
        {
            bool[] on = { lights, bus ? doorClosed : ac, trunkOpen };
            Color[] cOn = { new Color(0.25f, 1f, 0.3f), new Color(1f, 0.55f, 0.1f), new Color(0.35f, 0.65f, 1f) };
            for (int j = 0; j < 3; j++)
            {
                if (leds[j] != null) leds[j].sharedMaterial = on[j] ? MatGloss(cOn[j]) : Hood.Mat(new Color(0.08f, 0.08f, 0.08f));
                if (leverT[j] != null) leverT[j].localRotation = Quaternion.Euler(on[j] ? 11f : -11f, 0f, 0f);
                if (levers[j] != null) levers[j].sharedMaterial = Hood.Mat(hover == 3 + j ? new Color(0.42f, 0.42f, 0.44f) : new Color(0.20f, 0.20f, 0.21f));
            }
        }

        public string ToggleLights(bool broken)
        {
            if (!lights && broken) { Click(true); return Sled ? L.T("Las luces andan con el motor en marcha", "The lights work with the engine running") : L.T("Sin batería: las luces no encienden", "No battery: the lights won't turn on"); }
            lights = !lights; relight = false;
            ApplyLights(); RefreshButtons(); Click(lights);
            return lights ? L.T("Luces encendidas", "Lights on") : L.T("Luces apagadas", "Lights off");
        }

        public string ToggleTrunk()
        {
            Click(true);
            string r = WorkingVehicles.Trunk.Toggle(root, car);
            trunkOpen = WorkingVehicles.Trunk.IsOpen(root, car);
            RefreshButtons();
            return r;
        }

        /// <summary>The bus's door switch: opens or shuts the folding entry door.</summary>
        public string ToggleDoor()
        {
            string r = Bus.ToggleFrontDoor(root);
            doorClosed = Bus.FrontDoorClosed(root);
            RefreshButtons(); Click(!doorClosed);
            return r;
        }

        /// <summary>The door was opened or shut from elsewhere (on foot): the switch follows.</summary>
        public void SyncDoor()
        {
            bool c = Bus.FrontDoorClosed(root);
            if (c != doorClosed) { doorClosed = c; RefreshButtons(); }
        }

        public string ToggleAc(bool broken)
        {
            if (bus) { Click(true); return L.T("El bus no tiene aire acondicionado", "The bus has no air conditioning"); }
            if (Sled) { Click(true); return L.T("La moto de nieve no tiene aire acondicionado", "The snowmobile has no air conditioning"); }
            if (!ac && broken) { Click(true); return Heater ? L.T("Sin batería: la calefacción no funciona", "No battery: the heater won't work") : L.T("Sin batería: el aire no funciona", "No battery: the AC won't work"); }
            ac = !ac;
            RefreshButtons(); Click(ac);
            if (ac) StartAc();
            if (Heater) return ac ? L.T("Calefacción encendida", "Heater on") : L.T("Calefacción apagada", "Heater off");
            return ac ? L.T("Aire acondicionado (caliente) encendido", "Air conditioning (heat) on") : L.T("Aire acondicionado apagado", "Air conditioning off");
        }

        // ------------------------------------------------------------------ sound

        /// <summary>A switch: going on and going off do not sound the same.</summary>
        void Click(bool on)
        {
            try
            {
                if (!Settings.Sound()) return;
                if (srcClick == null)
                {
                    var go = new GameObject("WV_Click");
                    go.transform.SetParent(group != null ? group.transform : root, false);
                    srcClick = SoundBank.Source(go, 0.2f, 2f, 12f);
                }
                string n = SoundBank.Any(on ? "switchon" : "switchoff");
                srcClick.PlayOneShot(SoundBank.Clip(n, true), SoundBank.Gain(n));
            }
            catch (Exception) { }
        }

        void StartAc()
        {
            try
            {
                if (!Settings.Sound()) return;
                if (srcAc == null)
                {
                    var go = new GameObject("WV_Ac");
                    go.transform.SetParent(group != null ? group.transform : root, false);
                    srcAc = SoundBank.Source(go, 0.55f, 0.8f, 7f);
                    srcAc.clip = SoundBank.Clip("fan", true);
                    srcAc.loop = true;
                    srcAc.volume = 0f;
                    gainAc = SoundBank.Gain("fan");
                }
                if (!srcAc.isPlaying) srcAc.Play();
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ every frame

        bool relight;                      // no battery: the switch was left on, and the lamps come back with the engine

        /// <param name="acel">0..1 how hard the accelerator is pressed</param>
        public void Update(bool engineOn, bool broken, float velMs, float accel, float vmaxKmh, float dt)
        {
            if (group == null) return;
            if (Size() != builtSize) Build();           // another size in Mod Options
            if (broken && lights) { lights = false; relight = Sled; ApplyLights(); RefreshButtons(); }
            else if (relight && !broken) { relight = false; lights = true; ApplyLights(); RefreshButtons(); }
            Illuminate((engineOn && !broken) || lights, false);
            if (checkLights > 0f)
            {
                checkLights -= dt;
                if (checkLights <= 0f && lights && elecOk && !ChildrenActive())
                {
                    PutChildrenManual(true);
                    MelonLoader.MelonLogger.Msg("[Dashboard] the game did not turn on just the lights: they were turned on by hand");
                }
            }
            if (broken && ac) { ac = false; RefreshButtons(); }
            if (gearR != null)
            {
                int cell = engineOn && !broken ? GearCell(gearLabel) : -1;
                SetGearCell(cell);
                gearR.enabled = cell >= 0;
            }

            float kmh = Mathf.Abs(velMs) * 3.6f;
            // revolutions: idle with the engine running, rising with speed and with the accelerator
            float rpmObj = 0f;
            if (engineOn)
            {
                rpmNoise += dt;
                rpmObj = gearRpm >= 0f ? gearRpm + Mathf.Sin(rpmNoise * 9f) * 18f
                       : 850f + Mathf.Clamp01(kmh / Mathf.Max(vmaxKmh, 1f)) * 3900f + accel * 650f + Mathf.Sin(rpmNoise * 9f) * 18f;
            }
            rpmM = Mathf.Lerp(rpmM, rpmObj, 1f - Mathf.Exp(-(rpmObj > rpmM ? 9f : 6f) * dt));
            velM = Mathf.Lerp(velM, kmh, 1f - Mathf.Exp(-8f * dt));
            float fuelObj = engineOn || lights ? Mathf.Clamp01(fuel) : 0f;
            fuelM = Mathf.Lerp(fuelM, fuelObj, 1f - Mathf.Exp(-2f * dt));

            if (own != null) TickOwn(broken, dt);
            // angles (degrees, clockwise from above)
            else
            {
            if (needles[Rpm] != null) needles[Rpm].localRotation = Quaternion.Euler(0f, 0f, -(-135f + 270f * Mathf.Clamp01(rpmM / RpmScale)));
            if (needles[Vel] != null) needles[Vel].localRotation = Quaternion.Euler(0f, 0f, -(-135f + 270f * Mathf.Clamp01(velM / VelScale)));
            if (needles[Fuel] != null) needles[Fuel].localRotation = Quaternion.Euler(0f, 0f, -(-50f + 100f * Mathf.Clamp01(fuelM)));
            }

            // air: the blower takes a moment to pick up speed, and to wind down
            if (srcAc != null && (ac || spinAc > 0f))
            {
                spinAc = Mathf.MoveTowards(spinAc, ac ? 1f : 0f, dt / (ac ? 0.9f : 1.3f));
                srcAc.volume = Settings.VolumeAc() * gainAc * spinAc;
                srcAc.pitch = 0.62f + 0.38f * spinAc;
                if (spinAc <= 0f && srcAc.isPlaying) srcAc.Stop();
            }
        }

        /// <summary>When getting out: the air goes quiet (it is noted whether it was on).</summary>
        public void Pause()
        {
            hover = -1;
            inAdjust = false;
            RefreshButtons();
            if (srcAc != null) FadeOut.Add(srcAc.gameObject, 0.2f, srcAc);
            srcAc = null; spinAc = 0f;
            if (domeLight != null) domeLight.enabled = false;      // it only lives off the battery while someone is inside
            if (domeLens != null) domeLens.sharedMaterial = Hood.Mat(new Color(0.78f, 0.76f, 0.70f));
        }

        public void Resume() { if (ac) StartAc(); RefreshDome(false); }

        // ------------------------------------------------------------------ aiming and click

        /// <summary>Text to show over the crosshair if a button is being aimed at (or null).</summary>
        public string Aim(Camera cam, bool broken, out int which)
        {
            which = -1;
            if (group == null || cam == null) { SetHover(-1); return null; }
            Vector3 o = cam.transform.position, f = cam.transform.forward;
            float best = 999f;
            int hit = -1;
            float k = Size();
            for (int j = 0; j < Buttons; j++)
            {
                Vector3 p = root.TransformPoint(BtnFrame(j, k).p);
                Vector3 d = p - o;
                float dist = d.magnitude;
                if (dist < 0.05f || dist > 1.9f) continue;
                float ang = Vector3.Angle(f, d / dist);
                float lim = j == 2 && !car ? Mathf.Atan2(0.014f * k, dist) * Mathf.Rad2Deg + 0.5f      // the small one of the tailgate sits on the radio, which has to be aimed at too
                    : Mathf.Atan2(0.024f * k, dist) * Mathf.Rad2Deg + 1.3f;
                if (ang < lim && ang < best) { best = ang; hit = j; }
            }
            SetHover(hit < 0 ? -1 : 3 + hit);
            bool onDome = hit < 0 && AimDome(o, f);
            if (onDome != domeHover) RefreshDome(onDome);
            if (onDome) { which = Dome; return "[Click] " + (dome ? L.T("Apagar la luz de techo", "Turn the dome light off") : L.T("Encender la luz de techo", "Turn the dome light on")); }
            if (hit < 0) return null;
            which = 3 + hit;
            if (hit == 2) return "[Click] " + (car ? L.T("Desbloquear el maletero", "Unlock the trunk") : (trunkOpen ? L.T("Cerrar la compuerta trasera", "Close the tailgate") : L.T("Abrir la compuerta trasera", "Open the tailgate")));
            if (hit == 1 && bus) return "[Click] " + (doorClosed ? L.T("Abrir la puerta", "Open the door") : L.T("Cerrar la puerta", "Close the door"));
            if (hit == 1 && Heater) return "[Click] " + (ac ? L.T("Apagar la calefacción", "Turn the heater off") : L.T("Encender la calefacción", "Turn the heater on"));
            return hit == 0 ? "[Click] " + (lights ? L.T("Apagar las luces", "Turn lights off") : L.T("Encender las luces", "Turn lights on")) : "[Click] " + (ac ? L.T("Apagar el aire acondicionado", "Turn AC off") : L.T("Encender el aire acondicionado", "Turn AC on"));
        }

        void SetHover(int h)
        {
            if (h == hover) return;
            hover = h;
            RefreshButtons();
        }

        // ------------------------------------------------------------------ dashboard adjustment

        public void StartAdjust() { inAdjust = true; step = 0; }

        public string TextAdjust()
        {
            int k = Mathf.Min(step, 4);
            return L.T("AJUSTE DEL TABLERO (" + (step + 1) + "/5): poné la mira en el CENTRO del " + nameList[k] + " y apretá Enter\n" +
                   "Backspace = volver atrás   " + Settings.KeyDashboard() + " = cancelar   Supr = volver a las posiciones automáticas",
                   "DASHBOARD ADJUSTMENT (" + (step + 1) + "/5): aim at the CENTER of the " + nameListEn[k] + " and press Enter\n" +
                   "Backspace = go back   " + Settings.KeyDashboard() + " = cancel   Del = back to automatic positions");
        }

        /// <summary>Handles the adjustment mode keys. Returns a notice (or null).</summary>
        public string ProcessAdjust(Camera cam)
        {
            if (!inAdjust) return null;
            if (Keys.Down(Settings.KeyDashboard())) { inAdjust = false; return L.T("Ajuste del tablero cancelado", "Dashboard adjustment cancelled"); }
            if (Keys.Down(KeyCode.Backspace)) { step = Mathf.Max(0, step - 1); return null; }
            if (Keys.Down(KeyCode.Delete))
            {
                try { if (File.Exists(FilePath())) File.Delete(FilePath()); } catch (Exception) { }
                inAdjust = false;
                Vector3 eye = cam != null ? root.InverseTransformPoint(cam.transform.position) : Vector3.zero;
                if (!LockedList()) Values(eye);
                Build(); CreateHeadlights();
                return L.T("Tablero: posiciones originales del mod", "Dashboard: the mod's original positions");
            }
            if (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))
            {
                if (cam == null) return null;
                Vector3 o = root.InverseTransformPoint(cam.transform.position);
                Vector3 d = root.InverseTransformDirection(cam.transform.forward).normalized;
                Vector3 p, n;
                if (!Ray(Geometry(root), o, d, 2.5f, out p, out n)) return L.T("No encontré el tablero ahí: mirá más cerca del indicador", "Dashboard not found there: look closer at the gauge");
                fresh[step] = new Frame { p = p, n = n, ok = true };
                step++;
                if (step >= 5)
                {
                    // the three gauges share the same tilt
                    Vector3 nm = (fresh[0].n + fresh[1].n + fresh[2].n).normalized;
                    for (int i = 0; i < 3; i++) fresh[i].n = nm;
                    for (int i = 0; i < 5; i++) frames[i] = fresh[i];
                    Save();
                    inAdjust = false;
                    Build();
                    MelonLoader.MelonLogger.Msg("[Dashboard] positions saved in UserData\\" + (car ? "WorkingVehicles_dashboard_car.txt" : "WorkingVehicles_dashboard.txt"));
                    return L.T("Tablero ajustado y guardado", "Dashboard adjusted and saved");
                }
            }
            return null;
        }

        public void Destroy()
        {
            if (group != null) UnityEngine.Object.Destroy(group);
            try
            {
                foreach (AuroraLightingSimple a in elecSimple) if (a != null) a.SetExternalPowerState(false);
                foreach (AuroraModularElectrolizer m in elecModular) if (m != null) m.ExternalPowerActive = false;
                if (childrenManual) PutChildrenManual(false);
            }
            catch (Exception) { }
            foreach (Light l in headlights) if (l != null) UnityEngine.Object.Destroy(l.gameObject);
            foreach (GameObject g in lenses) if (g != null) UnityEngine.Object.Destroy(g);
            if (domeGroup != null) UnityEngine.Object.Destroy(domeGroup);
        }
    }
}
