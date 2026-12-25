using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>Where a vehicle wears the ball of a hitch, in its own space, and the ball itself while it pulls something.</summary>
    internal sealed class Tail
    {
        public Vector3 at, fwd;
        public GameObject ball;
    }

    /// <summary>What moves on the trailer: its wheels, the leg it stands on, its left door (the right one is the lid of a trunk for the game, which opens it), its springs.</summary>
    internal sealed class TrailerBody
    {
        readonly Transform root, hinge, left, leg;
        readonly Transform[] wheels = new Transform[2];
        readonly GameObject tins;
        readonly Container box;
        readonly TrailerPlan plan;
        static Quaternion upright;
        float rolled, opened = 999f;

        public float pitch, roll;                 // radians: nose up +, right side up +
        public float yL, vL, gL, yR, vR, gR;      // each wheel: its height, how fast it goes up, the ground under it the last time
        public bool springs;                      // the wheels already have a height
        public bool stands;                       // its leg has been put on the ground
        public float alone;                       // seconds that it has waited for the vehicle it was hitched to

        public TrailerBody(Veh v)
        {
            root = v.root; plan = v.own.trailer;
            upright = Quaternion.Inverse(Quaternion.AngleAxis(90f, Vector3.forward));
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "CarSedanTrunkHinge") hinge = t;
                else if (n == "OBJ_HaulLeft") left = t;
                else if (n == OwnCar.LegName) leg = t;
                else if (n == OwnCar.WheelName + "0") wheels[0] = t;
                else if (n == OwnCar.WheelName + "1") wheels[1] = t;
                else if (n == OwnCar.TinsName) tins = t.gameObject;
            }
            box = root.GetComponentInChildren<Container>(true);
        }

        /// <summary>The left door does what the game does with the right one.</summary>
        public void Doors()
        {
            if (hinge == null || left == null) return;
            Quaternion turn = root.rotation, q = upright * Quaternion.Inverse(turn) * hinge.rotation;
            float a = 2f * Mathf.Atan2(q.x, q.w) * 57.29578f;
            if (a > 180f) a -= 360f; else if (a < -180f) a += 360f;
            float by = a - opened;
            if (by < 0.02f && by > -0.02f) return;
            if ((opened > -0.5f || opened > 900f) && tins != null && box != null) tins.SetActive(box.GetNumGearWithName(plan.load) > 0);       // they begin to open: is there any left?
            opened = a;
            left.rotation = turn * Quaternion.AngleAxis(-a, Vector3.up);
        }

        public void Roll(float metres)
        {
            rolled = (rolled + metres / plan.radius * 57.29578f) % 360f;
            for (int i = 0; i < 2; i++) if (wheels[i] != null) wheels[i].localRotation = Body.Rolled(i, rolled);
        }

        /// <summary>The leg, this much higher (+) or lower than when the trailer stands level on flat ground.</summary>
        public void Leg(float y) { if (leg != null) leg.localPosition = new Vector3(0f, Mathf.Clamp(y, -plan.legDown, plan.legUp), 0f); }
    }

    /// <summary>
    /// The trailer in the world (its model and doors: Trailer.cs, HaulCar.cs). On foot, looking at its coupler, a small panel: hitch it to the
    /// vehicle whose tail is there, clean its snow, keep it in the garage. While its vehicle is driven it follows the ball: its axle rolls
    /// behind, on the ground, and it stops the vehicle when it runs into something. Its record (GarageEntry) says that it was left hitched where
    /// the other vehicles keep their steering.
    /// </summary>
    public partial class Mod
    {
        const float TowSpeed = 0.87f, TowForce = 0.80f;      // what is left of the top speed and of the pull with it behind
        const float Jack = 55f;                              // degrees between the vehicle and the trailer: any further, the box would touch the bumper
        const float HitchReach = 3.5f;                       // metres from the ball to the coupler: that much it is pulled by hand

        readonly List<Veh> trailers = new List<Veh>();
        Transform footTow, ownTow;                           // on foot: the one that is being set on the ground; the last one that Own() left out
        bool trailerMenu;
        Veh trailerVeh, trailerTug;
        int selTrailer;
        float trailerScanT, linkT;

        /// <summary>The trailer that the rays of the driving do not see.</summary>
        Transform TowRoot { get { return current != null && current.towed != null ? current.towed.root : footTow; } }

        static TrailerBody BodyOf(Veh t) { return t.trailerBody ?? (t.trailerBody = new TrailerBody(t)); }

        /// <summary>Does this thing belong to a trailer?</summary>
        bool OnTrailer(Transform x)
        {
            foreach (Veh t in trailers) if (t.root != null && x.IsChildOf(t.root)) return true;
            return false;
        }

        // ------------------------------------------------------------------ the ball

        /// <summary>Right behind the vehicle, in the middle, as high as the trailer's coupler when it stands level. Of a vehicle of the game, the tail is that of its biggest mesh: the body.</summary>
        Tail TailOf(Veh v)
        {
            if (v.tail != null) return v.tail;
            var t = v.tail = new Tail();
            Vector3 eye;
            t.fwd = FrontLocal(v.root, v.root.GetComponentInChildren<VehicleDoor>(true), out eye);
            Vector3 right = Vector3.Cross(Vector3.up, t.fwd);
            float end = -2.6f, mid = 0f, most = 0f;
            string of = "its model";
            if (v.own != null) end = v.own.TailEnd;
            else
                foreach (MeshFilter f in v.root.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = f != null ? f.sharedMesh : null;
                    if (m == null || f.GetComponent<MeshRenderer>() == null) continue;
                    string n = f.name.ToLowerInvariant();
                    if (n.Contains("snow") || n.StartsWith("wv_") || n.StartsWith("mod_")) continue;
                    Bounds b = m.bounds;
                    Vector3 c = b.center, e = b.extents;
                    float z0 = 1e9f, x0 = 1e9f, x1 = -1e9f, z1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 p = v.root.InverseTransformPoint(f.transform.TransformPoint(new Vector3(c.x + ((k & 1) == 0 ? -e.x : e.x), c.y + ((k & 2) == 0 ? -e.y : e.y), c.z + ((k & 4) == 0 ? -e.z : e.z))));
                        float z = Vector3.Dot(p, t.fwd), x = Vector3.Dot(p, right);
                        z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
                    }
                    float size = (x1 - x0) * (y1 - y0) * (z1 - z0);
                    if (size <= most) continue;
                    most = size; end = z0; mid = (x0 + x1) * 0.5f; of = "'" + f.name + "'";
                }
            t.at = t.fwd * (end - 0.11f) + right * mid + Vector3.up * HaulCar.Car.trailer.coupler.y;
            LoggerInstance.Msg("[Haul] the tail of '" + v.root.name + "' (from " + of + "): ball at " + t.at.ToString("F2"));
            return t;
        }

        /// <summary>The vehicle whose ball is closest to the trailer's coupler, up to so many metres.</summary>
        Veh TugFor(Veh t, float within)
        {
            Vector3 c = t.root.TransformPoint(t.own.trailer.coupler);
            Veh best = null;
            foreach (Veh v in vehs.Values)
            {
                if (!v.isTruck || v.Sled || v.root == null || v.towed != null || !v.root.gameObject.activeInHierarchy) continue;
                if ((v.root.position - c).sqrMagnitude > 14f * 14f) continue;
                Vector3 b = v.root.TransformPoint(TailOf(v).at) - c;
                float d = Mathf.Sqrt(b.x * b.x + b.z * b.z);
                if (d < within && Mathf.Abs(b.y) < 2f) { within = d; best = v; }
            }
            return best;
        }

        bool HasCamper(Veh v) { return CamperAllowed(v) && CamperStore.Find(Persistence.Slot(), CamperKey(v)) != null; }

        // ------------------------------------------------------------------ hitched, or on its own

        /// <summary>again: it was left hitched and both are where they were (the saved game was just loaded).</summary>
        void Hitch(Veh t, Veh v, bool again)
        {
            t.tug = v; v.towed = t;
            t.steering = 1f;
            Tail tail = TailOf(v);
            if (tail.ball == null) tail.ball = t.own.Ball(v.root, tail.at, Quaternion.LookRotation(tail.fwd, Vector3.up));
            TrailerBody b = BodyOf(t);
            b.Leg(t.own.trailer.legUp);
            b.springs = false; b.stands = true; b.alone = 0f;
            LoggerInstance.Msg("[Haul] hitched to '" + v.root.name + "'" + (again ? " again" : ""));
            if (again) return;
            footTow = t.root;
            for (int i = 0; i < 3; i++) Tow(t, v, 0f, false);        // how it leans says where its wheels are, and these how it leans
            footTow = null;
            WorkSounds.Part("heavy", true);
            SaveVeh(t, false);
        }

        void Unhitch(Veh t)
        {
            Veh v = t.tug;
            t.tug = null;
            t.steering = 0f;
            if (v != null)
            {
                if (ReferenceEquals(v.towed, t)) v.towed = null;
                if (v.tail != null && v.tail.ball != null) UnityEngine.Object.Destroy(v.tail.ball);
                if (v.tail != null) v.tail.ball = null;
            }
            if (t.root == null) return;
            FootDown(t);
            SaveVeh(t, false);
            LoggerInstance.Msg("[Haul] on its own at " + t.root.position.ToString("F1"));
        }

        /// <summary>Its leg goes down to the ground. If the ground is too far or too near for it, the trailer is levelled first.</summary>
        void FootDown(Veh t)
        {
            TrailerPlan p = t.own.trailer;
            BodyOf(t).stands = true;
            Vector3 foot = t.root.TransformPoint(p.leg), g;
            footTow = t.root;
            bool ok = Ground(foot, foot.y, out g);
            footTow = null;
            if (!ok) return;
            float y = t.root.InverseTransformPoint(g).y;
            if (y > p.legUp + 0.02f || y < -p.legDown - 0.02f) StandTrailer(t);
            else BodyOf(t).Leg(y);
        }

        /// <summary>On its wheels and its leg, along the ground there is under it.</summary>
        void StandTrailer(Veh t)
        {
            TrailerPlan p = t.own.trailer;
            Transform r = t.root;
            Vector3 f = Flat(r.forward), side = Vector3.Cross(Vector3.up, f), a = r.TransformPoint(new Vector3(0f, 0f, p.axle)), gl, gr, gf;
            footTow = r;
            bool ok = Ground(a - side * p.track, a.y, a.y + 1.2f, out gl) & Ground(a + side * p.track, a.y, a.y + 1.2f, out gr) & Ground(a + f * (p.leg.z - p.axle), a.y, a.y + 1.2f, out gf);
            footTow = null;
            TrailerBody b = BodyOf(t);
            b.springs = false; b.stands = true;
            if (!ok) return;
            a.y = (gl.y + gr.y) * 0.5f;
            Quaternion q = Turned(f, side, Mathf.Clamp(Mathf.Atan2(gf.y - a.y, p.leg.z - p.axle), -0.35f, 0.35f), Mathf.Clamp(Mathf.Atan2(gr.y - gl.y, 2f * p.track), -0.30f, 0.30f));
            r.SetPositionAndRotation(a - q * new Vector3(0f, 0f, p.axle), q);
            b.Leg(r.InverseTransformPoint(gf).y);
        }

        /// <summary>A turn whose front looks along f and up by 'pitch', and whose right side is 'roll' higher (radians; f and side level).</summary>
        static Quaternion Turned(Vector3 f, Vector3 side, float pitch, float roll)
        {
            Vector3 f3 = f * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch), s3 = side * Mathf.Cos(roll) + Vector3.up * Mathf.Sin(roll);
            return Quaternion.LookRotation(f3, Vector3.Cross(f3, s3));
        }

        /// <summary>Now and then: the ones that were left hitched find their vehicle again; the ones whose vehicle is gone stand on their own. The doors, every frame.</summary>
        void TrailerTick(float dt)
        {
            linkT -= dt;
            if (linkT <= 0f)
            {
                linkT = 0.5f;
                trailers.Clear();
                foreach (Veh v in vehs.Values) if (v.Trailer && v.root != null) trailers.Add(v);
                foreach (Veh t in trailers) Links(t);
            }
            if (driving || trailers.Count == 0) return;
            Transform pl = GameManager.GetPlayerTransform();
            if (pl == null) return;
            Vector3 o = pl.position;
            foreach (Veh t in trailers) if (t.root != null && (t.root.position - o).sqrMagnitude < 40f * 40f) BodyOf(t).Doors();
        }

        void Links(Veh t)
        {
            TrailerBody b = BodyOf(t);
            if (t.tug != null) { if (t.tug.root == null) Unhitch(t); return; }
            if (t.steering < 0.5f) { if (!b.stands) FootDown(t); return; }
            Veh v = TugFor(t, 0.8f);
            if (v != null) { Hitch(t, v, true); return; }
            b.alone += 0.5f;
            if (b.alone > 30f) Unhitch(t);
        }

        // ------------------------------------------------------------------ towing

        /// <summary>Where the trailer looks (level) once its ball is there: along the line from its axle to the ball. back: metres that the vehicle
        /// goes back with nobody turning the wheel; that much it straightens behind it, or nobody could reverse with it.</summary>
        static Vector3 TowDir(Vector3 ball, Vector3 axle, Vector3 nose, float back)
        {
            Vector3 d = Flat(ball - axle);
            float a = Vector3.SignedAngle(nose, d, Vector3.up), to = a;
            if (back > 0f) to = Mathf.MoveTowards(a, 0f, (10f + 0.45f * Mathf.Abs(a)) * back);
            to = Mathf.Clamp(to, -Jack, Jack);
            return to == a ? d : Quaternion.AngleAxis(to, Vector3.up) * nose;
        }

        /// <summary>The vehicle is in its new place: the trailer goes to where its ball takes it. dt 0: at once.</summary>
        void Tow(Veh t, Veh v, float dt, bool steers)
        {
            TrailerPlan p = t.own.trailer;
            TrailerBody b = BodyOf(t);
            Tail tail = TailOf(v);
            Transform r = t.root;
            // the point over the middle of its axle, as high as the coupler: from there to the ball is straight ahead, however the trailer leans
            Vector3 ball = v.root.TransformPoint(tail.at), over = new Vector3(0f, p.coupler.y, p.axle), a0 = r.TransformPoint(over);
            Vector3 d = TowDir(ball, a0, Flat(v.root.TransformDirection(tail.fwd)), !steers && vel < -0.02f ? -vel * dt : 0f), side = Vector3.Cross(Vector3.up, d);
            if (!b.springs)
            {
                b.pitch = Mathf.Asin(Mathf.Clamp(r.forward.y, -0.7f, 0.7f));
                b.roll = Mathf.Asin(Mathf.Clamp(r.right.y, -0.5f, 0.5f));
            }
            float len = p.coupler.z - p.axle, high = p.coupler.y;
            Quaternion lies = Turned(d, side, b.pitch, b.roll);
            Vector3 a1 = ball - lies * new Vector3(0f, high, len), across = lies * new Vector3(p.track, 0f, 0f), gl, gr;

            Collider under = groundCol;                       // that is the vehicle's: the road or the snow it goes on
            float rises = across.y, top = a1.y + WheelStep + Math.Abs(vel * dt);
            bool l = Ground(a1 - across, a1.y, top - rises, out gl), rt = Ground(a1 + across, a1.y, top + rises, out gr);
            groundCol = under;
            if (dt <= 0f || !b.springs)
            {
                b.yL = b.gL = l ? gl.y : a1.y; b.yR = b.gR = rt ? gr.y : a1.y;
                b.vL = b.vR = 0f;
                b.springs = true;
            }
            else
            {
                if (l) Follow(ref b.yL, ref b.vL, ref b.gL, gl.y, dt);
                if (rt) Follow(ref b.yR, ref b.vR, ref b.gR, gr.y, dt);
            }
            b.roll = Mathf.Asin(Mathf.Clamp((b.yR - b.yL) / (2f * p.track), -0.5f, 0.5f));
            high *= Mathf.Cos(b.roll);
            b.pitch = Mathf.Asin(Mathf.Clamp((ball.y - (b.yL + b.yR) * 0.5f) / Mathf.Sqrt(len * len + high * high), -0.75f, 0.75f)) - Mathf.Atan2(high, len);
            Quaternion q = Turned(d, side, b.pitch, b.roll);
            r.SetPositionAndRotation(ball - q * p.coupler, q);
            if (dt > 0f) b.Roll(Vector3.Dot(r.TransformPoint(over) - a0, d));
        }

        /// <summary>One wheel on its spring; over a hole it falls.</summary>
        static void Follow(ref float y, ref float vy, ref float before, float ground, float dt)
        {
            float gv = Mathf.Clamp((ground - before) / dt, -6f, 6f);
            before = ground;
            if (y - ground > 0.35f) { vy = Mathf.Max(vy - 20f * dt, -60f); y = Mathf.Max(y + vy * dt, ground); return; }
            Spring(ref y, ref vy, ground, gv, 13f, 0.5f, dt);
            Stop(ref y, ref vy, ground, gv, 0.05f);
        }

        /// <summary>Would the trailer run into something if its vehicle went there, turning so many degrees? A box goes ahead of it, from 0.45 m above the ground to its roof, like the vehicle's own (Blocked): what is lower, its wheels go over.</summary>
        bool TowBlocked(Vector3 pos, float dy)
        {
            Veh t = current.towed;
            if (t == null || t.root == null) return false;
            TrailerPlan p = t.own.trailer;
            Tail tail = TailOf(current);
            Quaternion turn = Quaternion.AngleAxis(dy, Vector3.up);
            Vector3 ball0 = root.TransformPoint(tail.at), ball1 = pos + turn * (ball0 - root.position), a0 = t.root.TransformPoint(new Vector3(0f, p.coupler.y, p.axle));
            Vector3 d0 = ball0 - a0;
            d0.y = 0f;
            float far = d0.magnitude;
            if (far < 0.5f) return false;
            Vector3 d1 = TowDir(ball1, a0, turn * Flat(root.TransformDirection(tail.fwd)), 0f);
            float low = 0.45f, top = p.boxAt.y + p.boxSize.y * 0.5f - 0.05f;
            Vector3 c0 = t.root.TransformPoint(new Vector3(0f, (low + top) * 0.5f, p.boxAt.z)), c1 = ball1 - d1 * far;
            c1.y = a0.y;
            c1 += Quaternion.AngleAxis(Vector3.SignedAngle(d0, d1, Vector3.up), Vector3.up) * (c0 - a0);
            Vector3 up = t.root.up;
            if (up.y < 0.5f) up = Vector3.up;
            Vector3 way = Vector3.ProjectOnPlane(c1 - c0, up);
            float dist = way.magnitude;
            if (dist < 0.0005f) return false;
            way /= dist;
            var half = new Vector3(p.track + 0.08f, (top - low) * 0.5f, p.boxSize.z * 0.5f - 0.02f);
            int n = Physics.BoxCastNonAlloc(c0, half, way, hitBuf, Quaternion.LookRotation(Vector3.ProjectOnPlane(d1, up), up), dist + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Stops(hitBuf[i], t.root.position, up, way)) return true;
            return false;
        }

        // ------------------------------------------------------------------ on foot: its panel

        void TrailerLook(bool seated)
        {
            if (trailers.Count == 0 || seated || camperTransit != 0 || inCamper || hoodMenu || garageMenu || confirmStore || cleaning != null || job != null) return;
            if (!string.IsNullOrEmpty(hint)) return;
            Camera cam = GameManager.GetMainCamera();
            if (cam == null) return;
            Vector3 o = cam.transform.position, f = cam.transform.forward;
            foreach (Veh t in trailers)
            {
                if (t.root == null) continue;
                Vector3 to = t.root.TransformPoint(t.own.trailer.coupler) - o;
                float m = to.magnitude;
                if (m > 2.6f || m < 0.01f || Vector3.Dot(f, to) < 0.93f * m) continue;
                hint = "[" + Settings.KeyHood() + "] " + (t.tug != null ? L.T("Desenganchar el tráiler", "Unhitch the trailer") : L.T("Tráiler: enganchar, limpiar o guardar", "Trailer: hitch, clean or store"));
                if (Keys.Down(Settings.KeyHood())) { trailerMenu = true; trailerVeh = t; selTrailer = 0; trailerScanT = 0f; }
                return;
            }
        }

        const int TrailerRows = 4;

        /// <summary>The panel's keys. True while it is open (nothing else of the mod listens then).</summary>
        bool TrailerMenu(bool seated)
        {
            if (!trailerMenu) return false;
            Veh t = trailerVeh;
            Camera cam = GameManager.GetMainCamera();
            if (seated || job != null || cam == null || t == null || t.root == null || (t.root.TransformPoint(t.own.trailer.coupler) - cam.transform.position).sqrMagnitude > 4f * 4f)
            {
                if (confirmStore) { confirmStore = false; hoodVeh = null; }
                trailerMenu = false;
                return false;
            }
            if (confirmStore)
            {
                HandleConfirmStore();
                if (confirmStore) return true;
                if (hoodVeh == null) trailerMenu = false;       // it is in the garage
                hoodVeh = null;
                return true;
            }
            trailerScanT -= Time.unscaledDeltaTime;
            if (trailerScanT <= 0f) { trailerScanT = 0.3f; trailerTug = t.tug == null ? TugFor(t, HitchReach) : null; }
            if (Keys.Down(KeyCode.Backspace) || Keys.Down(Settings.KeyHood())) { trailerMenu = false; return true; }
            if (Keys.Down(KeyCode.DownArrow)) selTrailer = (selTrailer + 1) % TrailerRows;
            if (Keys.Down(KeyCode.UpArrow)) selTrailer = (selTrailer + TrailerRows - 1) % TrailerRows;
            if (!Keys.Down(KeyCode.Return) && !Keys.Down(KeyCode.KeypadEnter)) return true;
            if (selTrailer == 2) { hoodVeh = t; confirmStore = true; selConfirm = 1; return true; }
            trailerMenu = false;
            if (selTrailer == 1) StartClean(t);
            else if (selTrailer == 0)
            {
                if (t.tug != null) { Unhitch(t); WorkSounds.Part("heavy", false); Notice(L.T("Tráiler desenganchado", "Trailer unhitched")); }
                else if (trailerTug == null || trailerTug.root == null) Notice(L.T("Acercá la cola de un vehículo a la punta del tráiler", "Bring the tail of a vehicle close to the front of the trailer"));
                else if (HasCamper(trailerTug)) Notice(L.T("Con la casa rodante instalada no puede llevar un tráiler", "With the motorhome on, it can't tow a trailer"));
                else { Hitch(t, trailerTug, false); Notice(L.T("Tráiler enganchado: ", "Trailer hitched: ") + NameOf(trailerTug)); }
            }
            return true;
        }

        /// <summary>The model's name, as the garage and the engine's screens show it.</summary>
        static string NameOf(Veh v)
        {
            if (v == null || v.root == null) return "";
            if (v.shownName == null || v.shownEn != L.En) { v.shownName = Garage.Display(Garage.Family(v.root.name)); v.shownEn = L.En; }
            return v.shownName;
        }

        void DrawTrailer(float W, float H)
        {
            Veh t = trailerVeh;
            if (t == null || t.root == null) return;
            float e = Ui.Sc, row = 52f * e, high = 98f * e + TrailerRows * row + 70f * e;
            var box = new Rect(W * 0.5f - 290f * e, H * 0.5f - high * 0.5f, 580f * e, high);
            bool there = trailerTug != null && trailerTug.root != null;
            string sub = t.tug != null ? L.T("Enganchado: ", "Hitched to: ") + NameOf(t.tug) : there ? L.T("Suelto, con un vehículo adelante", "On its own, with a vehicle in front") : L.T("Suelto: no hay un vehículo adelante", "On its own: no vehicle in front");
            Rect u = Ui.Panel(box, t.own.name, sub, Ui.Accent);
            for (int i = 0; i < TrailerRows; i++)
            {
                string name = i == 0 ? (t.tug != null ? L.T("Desenganchar", "Unhitch") : L.T("Enganchar", "Hitch")) : i == 1 ? L.T("Limpiar la nieve", "Clean the snow") : i == 2 ? L.T("Guardar en el garaje", "Store in the garage") : L.T("Cerrar", "Close");
                string val = i == 0 ? (t.tug != null ? "" : there ? NameOf(trailerTug) : L.T("sin vehículo", "no vehicle")) : i == 1 ? Mathf.RoundToInt(t.level * 100f) + " %" : "";
                Ui.Row(new Rect(u.x, u.y + i * row, u.width, row), name, val, i == 0 && !there ? Ui.Gray : Ui.White, i == selTrailer, -1f, Ui.Green);
            }
            Ui.Footer(box, L.T("Flechas", "Arrows"), L.T("Mover", "Move"), "Enter", L.T("Elegir", "Select"), Settings.KeyHood().ToString(), L.T("Cerrar", "Close"));
        }
    }
}