using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>One of the three gauges of a car of the mod's own: where its needle stands at zero and at the end of the scale.</summary>
    internal struct OwnGauge
    {
        public Vector3 at, to, n;          // a needle that slides goes from 'at' to 'to'; one that turns stands on 'at'. n: out of the dashboard
        public float length;
        public float reach;                // degrees that it turns to each side; 0 = it slides
    }

    /// <summary>A pair of doors of a car of the mod's own. Given for the right side; the left one is its mirror.</summary>
    internal sealed class OwnDoors
    {
        public Vector3 hinge, grip;        // the box one aims at
        public Vector3 exit;               // where one comes out
        public Vector3 drop;               // the floor in front of the seat: what is dropped from it lands there
    }

    /// <summary>
    /// A car of the mod's own. Its model, paint and gauges come inside the mod, in one look or more (CarLook), made by tools\NewVehicle: nothing
    /// of it is the game's. What makes a vehicle work in the game (seats, doors, hinges, trunk, glovebox, radio, bed, aurora lamps) is lent by a
    /// sedan: a sleeping copy of one is stripped of its body and gets ours.
    /// Everything is given in the car's own space, metres of the game: x right, y up, z forward, the ground at y 0. The cars themselves are only
    /// numbers: CadwellCar.cs, OldfieldCar.cs, FosterCar.cs, BrazerCar.cs, ArrowCar.cs, which carry the V8 of 1970 (HoodV8.cs), MenzerCar.cs, SuburbiaCar.cs,
    /// StallionCar.cs, StormbirdCar.cs with the injected one of 1990 (HoodEfi.cs), SykooCar.cs, a snowmobile (SledRide.cs) with a two-stroke,
    /// and G1Car.cs, GustavCar.cs and WagonCar.cs, two pickups and an estate with an inline six (HoodSix.cs). HaulCar.cs is the trailer, which is no car at all (Trailer.cs, Towing.cs).
    /// </summary>
    internal sealed partial class OwnCar
    {
        static OwnCar[] all;
        public static OwnCar[] All { get { return all ?? (all = new[] { CadwellCar.Car, OldfieldCar.Car, FosterCar.Car, SykooCar.Car, G1Car.Car, MenzerCar.Car, BrazerCar.Car, GustavCar.Car, ArrowCar.Car, SuburbiaCar.Car, StallionCar.Car, StormbirdCar.Car, WagonCar.Car, HaulCar.Car }); } }

        /// <summary>Which of them is this vehicle? Null: none, one of the game's.</summary>
        public static OwnCar Of(Transform r) { return r != null ? OfFamily(r.name) : null; }
        public static OwnCar OfFamily(string f)
        {
            if (f != null)
                foreach (OwnCar c in All) if (f.IndexOf(c.word, StringComparison.OrdinalIgnoreCase) >= 0) return c;
            return null;
        }

        /// <summary>What the tank of a vehicle of the garage holds (litres).</summary>
        public static float LitersOf(string family) { OwnCar c = OfFamily(family); return c != null ? c.tank : DataTank.Capacity; }

        // ------------------------------------------------------------------ what each car says of itself

        /// <summary>The word that its family, and so its object in the world, carries; the family has "Sedan" in it: the rest of the mod treats it as a car.</summary>
        public string word, family, name;
        /// <summary>Its option in Mod Options: 0 = not in the game, 1.. = which of its looks.</summary>
        public Func<int> option;
        /// <summary>Its group of adjustments there (camera, engine, steering...).</summary>
        public VehKind kind;
        /// <summary>All of them have the same pieces, each in the same place.</summary>
        public CarLook[] looks;

        /// <summary>Eyes of the driver, and of who sits behind (the seats of the right are their mirror).</summary>
        public Vector3 eye, rearEye;
        public Vector3 steerAt, steerAxis;                  // the axis points at the driver
        public Vector3 hoodHinge, trunkHinge, gloveHinge, visorHinge, fuelHinge, radioAt, headLamp, tailLamp, cabinLamp;
        public Quaternion fuelTurn;                         // the donor's hinge has its axis upright: turned to lie along this car's
        public float hoodSwing, trunkSwing, fuelSwing;      // how far they open, in turns of 360 degrees (the sedan's open little)
        public Vector3[] wheels;                            // front left, front right, rear left, rear right
        public float tyreRadius;
        public OwnDoors front, rear;                        // rear: null in a coupe

        // size for the driving (the collision box is centred on the car's origin)
        public float length, width, height, halfBase;
        public float turn = 0.88f;                          // long wheelbase: turns a bit wider than any car

        /// <summary>A snowmobile: skis in front and a track, a seat with no cabin around it, a handlebar (SledRide.cs). It has one lamp in front and one behind.</summary>
        public bool sled;
        public float tank = DataTank.Capacity;              // litres
        public float sink;                                  // how deep it stands in the snow (skis and track; wheels carry their own snow)
        /// <summary>It has no battery at all: its engine starts by hand, and the lights live off the running engine.</summary>
        public bool noBattery;
        /// <summary>Turns its sun visors swing about their front edge; 0 = as far as the sedan's, whose lining is flat.</summary>
        public float visorSwing;
        /// <summary>A pickup: its "trunk" is the tailgate, and the snow behind lies in the bed, not on the lid.</summary>
        public bool bed;
        /// <summary>What it opens behind is a tailgate under a fixed roof, and that snow lies on the roof: it stays there.</summary>
        public bool roofSnow;
        /// <summary>What it opens behind is a whole hatch: the rear window is in it and goes up with it.</summary>
        public bool hatch;
        /// <summary>It has a heater, that lives off the engine's hot water, instead of A/C.</summary>
        public bool heater;

        /// <summary>Which engine it carries (Parts.Eight...), the engine model's origin and its size as they come (1 = the model as it is), and the bay around it.</summary>
        public int engineKind = Parts.Eight;
        public Vector3 engine;
        public float engineSize = 1f;
        public Hood.V8Place bay;

        /// <summary>Where its engine stands and its size, with what Mod Options says now. A bigger engine keeps its back where it was: it grows towards the radiator.</summary>
        public void EngineAt(out Vector3 at, out float k)
        {
            Tuning t = Settings.Tune(kind);
            k = t.engineSize;
            at = engine + new Vector3(0f, t.engineHeight, t.engineForward + 0.35f * (k - engineSize));
        }

        public OwnGauge[] gauges;                           // revs, fuel, speed
        public float speedScale = 200f, speedScaleMph = 120f, revScale = 6000f;   // what the last marks of the dials say (km/h, mph, rpm)
        public Vector3 clockAt, clockN;
        public float hourHand, minuteHand;
        public Vector3 gearAt, gearN;                       // the little screen with the gear
        public float gearSide;
        public Vector3 lightsSwitch, acSwitch, trunkSwitch, switchN, keyAt, keyN, domeAt;

        public string startId, startScene = "MountainTownRegion";
        /// <summary>Where it waits to be found; the places after the first are for a saved game with another vehicle standing there.</summary>
        public Vector3[] startPos;
        public Quaternion[] startRot;
        /// <summary>Where earlier versions put it (all in Milton): the ones still waiting there, that nobody has touched, go to the new place.</summary>
        public Vector3[] formerPos = new Vector3[0];
        /// <summary>For the ones that wait in a region of the DLC: their place in Milton for the players who do not have it.</summary>
        public Vector3 plainPos;
        public Quaternion plainRot;
        const string Milton = "MountainTownRegion";
        bool Plain { get { return plainPos.y != 0f && !HasTales(); } }

        static int tales = -1;
        /// <summary>
        /// Can this player go to the regions of the DLC "Tales from the Far Territory"? While the game does not know yet: yes, and it is asked again.
        /// </summary>
        static bool HasTales()
        {
            if (tales >= 0) return tales == 1;
            try
            {
                var m = Il2CppTLD.OptionalContent.OptionalContentManager.Instance;
                if (m == null || !m.IsReadyToBeUsed) return true;
                var all = m.GetAllConfigs();
                var said = new System.Text.StringBuilder();
                int n = 0, owned = 0;
                foreach (var c in all)
                {
                    if (c == null) continue;
                    bool has = m.IsContentOwned(c);
                    said.Append(c.name).Append(has ? " yes, " : " no, ");
                    if (!c.name.Contains("DLC01")) continue;
                    n++;
                    if (has) owned++;
                }
                MelonLoader.MelonLogger.Msg("[OwnCar] content of the game: " + said + "the regions of the DLC " + (n == 0 || owned > 0 ? "count" : "do not count"));
                tales = n == 0 || owned > 0 ? 1 : 0;
                return tales == 1;
            }
            catch (Exception e) { tales = 1; MelonLoader.MelonLogger.Warning("[OwnCar] could not ask for the DLC: " + e.Message); return true; }
        }
        const float StartRoom = 9f;                         // metres to the centre of any other vehicle

        // while the game runs
        public int shown = -1;                              // the option as it was last seen (WVMod.OwnTick)
        public int fails;                                   // times that its model could not be built (Garage.OwnModel)

        string RootName { get { return "ENCAMPMENT_" + family; } }
        void Say(string s) { MelonLoader.MelonLogger.Msg("[" + word + "] " + s); }
        void Warn(string s) { MelonLoader.MelonLogger.Warning("[" + word + "] " + s); }

        float roomKg = -1f;                                  // what the trunks in the world hold now
        /// <summary>Mod Options: has what fits in its trunk changed since the last time it was asked?</summary>
        public bool RoomChanged()
        {
            float kg = Settings.Tune(kind).trunkKg;
            if (kg == roomKg) return false;
            roomKg = kg;
            return true;
        }
        /// <summary>What fits in the trunk of this one (kg), as Mod Options says. What is already inside stays, even if it is more.</summary>
        public void SetRoom(Transform root)
        {
            Transform gate = Named(root, "CarSedanTrunkDoor_Prefab");
            if (gate == null) return;
            foreach (Container k in gate.GetComponents<Container>()) k.m_Capacity = Il2CppTLD.IntBackedUnit.ItemWeight.FromKilograms(Settings.Tune(kind).trunkKg);
        }

        /// <summary>The car's own driving values; everything else as any car.</summary>
        public float Tune(MelonLoader.MelonPreferences_Entry<float> e)
        {
            if (e == Cfg.CarLength) return length;
            if (e == Cfg.CarWidth) return width;
            if (e == Cfg.CarHeight) return height;
            if (e == Cfg.CarTurnMax) return e.Value * turn;
            return e.Value;
        }

        // ------------------------------------------------------------------ in the world

        int FreePlace(string slot)
        {
            for (int i = 0; i < startPos.Length; i++)
                if (!Persistence.AnyNear(slot, startPos[i], StartRoom) && !Garage.AnyNear(slot, startScene, startPos[i], StartRoom)) return i;
            return 0;
        }

        static bool Same(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 0.25f; }

        /// <summary>Its record gets the place where it has to wait.</summary>
        void Place(GarageEntry e, string slot)
        {
            bool plain = Plain;
            int at = plain ? 0 : FreePlace(slot);
            e.scene = plain ? Milton : startScene;
            e.label = name + " (" + e.scene + ")";
            e.d.pos = plain ? plainPos : startPos[at];
            e.d.rot = plain ? plainRot : startRot[at];
        }

        /// <summary>Still where an earlier version of the mod left it waiting.</summary>
        bool Former(GarageEntry e)
        {
            if (e.id != startId || e.stored || e.scene != Milton) return false;
            foreach (Vector3 p in formerPos) if (Same(e.d.pos, p)) return true;
            return plainPos.y != 0f && Same(e.d.pos, plainPos) && !Plain;
        }
        /// <summary>With the option on, every saved game has one, waiting in its place until somebody finds it.</summary>
        public void EnsureIn(string slot)
        {
            if (!On || string.IsNullOrEmpty(slot) || slot == "default") return;        // not wanted, or no saved game yet
            foreach (GarageEntry e in Garage.All(slot))
                if (OfFamily(e.family) == this)
                {
                    if (Former(e))
                    {
                        Vector3 was = e.d.pos;
                        Place(e, slot);
                        Say("it still waited where earlier versions put it, " + was + ": now in '" + e.scene + "' at " + e.d.pos);
                    }
                    return;
                }
            var n = new GarageEntry { slot = slot, id = startId, family = family, stored = false };
            Place(n, slot);
            n.d.level = 1f; n.d.hour = -1f;
            n.d.battery = false; n.d.batteryCondition = 1f;
            n.d.parts = trailer != null ? null : Parts.InitialOwn();
            n.d.fuel = trailer != null ? LoadWaits : 0.30f;
            Garage.Add(n);
            Say("this saved game had none: it waits in '" + n.scene + "' at " + n.d.pos);
        }

        /// <summary>One of these cars, still where the mod put it.</summary>
        public static bool Untouched(GarageEntry e)
        {
            OwnCar c = OfFamily(e.family);
            if (c == null || e.id != c.startId || e.stored) return false;
            if (e.scene == c.startScene) foreach (Vector3 p in c.startPos) if (Same(e.d.pos, p)) return true;
            return c.plainPos.y != 0f && e.scene == Milton && Same(e.d.pos, c.plainPos);
        }

        /// <summary>Can this model of the game be dressed as one of ours? Any sedan that is not a wreck.</summary>
        public static bool CanLend(string f) { return f != null && f.Contains("Sedan") && !f.Contains("Damaged") && OfFamily(f) == null; }

        // ------------------------------------------------------------------ its looks

        /// <summary>The look chosen in Mod Options.</summary>
        internal CarLook Look { get { return looks[Mathf.Clamp(option() - 1, 0, looks.Length - 1)]; } }

        /// <summary>Does the player want it in the game? (Mod Options: yes until they switch it off)</summary>
        public bool On { get { return option() > 0; } }

        /// <summary>One that is standing somewhere (or the sleeping model) changes to the look chosen now, if it has another one.</summary>
        public void Follow(Transform root)
        {
            CarLook now = Look;
            int n = 0;
            foreach (CarLook l in looks) if (l != now) n += CarLook.Change(root, l, now);
            if (n > 0) Say(now.tag + ": " + n + " pieces changed on '" + root.name + "'");
        }
        static Material matSnow, matHead, matTail;

        /// <summary>The window of the gauges and the clock's dial: lit = by their own bulbs, whatever light the scene has.</summary>
        public Material Face(bool lit) { return Look.Face(lit); }

        /// <summary>The lamps' glass, glowing (a few millimetres in front of the painted one).</summary>
        public GameObject Glow(Transform root, bool tail)
        {
            Mesh m = Look.Piece(tail ? "glow_tail" : "glow_head");
            if (m == null) return null;
            Transform on = !tail && sled ? Named(root, "OBJ_CarSedanHood") : null;          // the snowmobile carries its lamp on the hood
            if (matHead == null) matHead = CarLook.Unlit(new Color(1f, 0.97f, 0.88f), null);
            if (matTail == null) matTail = CarLook.Unlit(new Color(1f, 0.13f, 0.08f), null);
            var go = new GameObject(tail ? "WV_TailGlow" : "WV_HeadGlow");
            go.transform.SetParent(on != null ? on : root, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = tail ? matTail : matHead;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>The face of the gauges and of the clock, on the dashboard.</summary>
        public Renderer DashFace(Transform parent)
        {
            Mesh m = Look.Piece("dashface");
            if (m == null) return null;
            var go = new GameObject("Caras");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Face(false);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        // ------------------------------------------------------------------ dressing a sedan

        /// <summary>The model, ready to be copied into the world: a sedan of the game (asleep) dressed as this car. Null if no sedan is loaded.</summary>
        public GameObject Template(GameObject donor, Transform container)
        {
            GameObject c = null;
            try
            {
                if (donor == null) return null;
                float t0 = Time.realtimeSinceStartup;
                Dump(donor.transform, word + "_donor");
                c = UnityEngine.Object.Instantiate(donor, container);
                c.name = RootName;
                Garage.StripMapIcons(c);
                Dress(c);
                Garage.EmptyCopy(c.transform);
                Dump(c.transform, word + "_dressed");
                Say("built on '" + donor.name + "' in " + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0") + " ms");
                return c;
            }
            catch (Exception e)
            {
                Warn("could not be built on '" + (donor != null ? donor.name : "?") + "': " + e);
                if (c != null) UnityEngine.Object.Destroy(c);
                return null;
            }
        }

        static Transform Named(Transform root, string name)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == name) return t;
            return null;
        }

        static void Remove(Transform root, string name)
        {
            Transform t = Named(root, name);
            if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        static T Get<T>(Transform t) where T : Component
        {
            T c = t.GetComponent<T>();
            return c != null ? c : t.gameObject.AddComponent<T>();
        }

        static HashSet<int> kept;      // renderers and colliders that are ours, while dressing

        /// <summary>'t' shows one of our pieces (they are all modelled in place, in the car's own space).</summary>
        void Show(Transform root, Transform t, string piece, Material mat, bool solid, bool shadow = true)
        {
            if (t == null) { Warn("the sedan has no object for '" + piece + "'"); return; }
            Mesh m = Look.Piece(piece);
            if (m == null) { Warn("no piece '" + piece + "'"); return; }
            t.localScale = Vector3.one;
            t.SetPositionAndRotation(root.position, root.rotation);
            Get<MeshFilter>(t).sharedMesh = m;
            MeshRenderer r = Get<MeshRenderer>(t);
            r.sharedMaterials = new Material[] { mat };
            r.enabled = true;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            kept.Add(r.GetInstanceID());
            t.gameObject.SetActive(true);
            if (!solid) return;
            MeshCollider c = Get<MeshCollider>(t);
            c.convex = false;
            c.sharedMesh = m;
            kept.Add(c.GetInstanceID());
        }

        /// <summary>One of its windows: our glass on the outside, the game's own on the inside (CarLook.InsideLike).</summary>
        void Window(Transform root, Transform t, string piece, Material glass, Material inner)
        {
            Show(root, t, piece, glass, true, false);
            if (t == null) return;
            if (inner != null) t.GetComponent<MeshRenderer>().sharedMaterials = new Material[] { glass, inner };
            Mesh felt = Look.Piece("felt_" + piece);
            if (felt != null) t.GetComponent<MeshCollider>().sharedMesh = felt;
        }

        /// <summary>
        /// One of the game's moving parts (its prefab object, the hinge the game turns, what hangs from it) taken to its place in this car.
        /// The prefabs are stretched boxes with the hinge stretched back: both go to no scale at all, or what turns would come out skewed.
        /// </summary>
        /// <param name="at">where our hinge is</param>
        /// <param name="turn">turns the prefab, to have the donor's hinge axis lie along ours</param>
        /// <param name="grip">where the prefab itself goes (the box one aims at), if not at the hinge</param>
        Transform Hinge(Transform root, string prefab, string hinge, string part, Vector3 at, Quaternion turn, Vector3? grip = null)
        {
            Transform p = Named(root, prefab), h = Named(p, hinge), o = Named(h, part);
            if (o == null) { Warn("the sedan has no '" + prefab + "/" + hinge + "/" + part + "'"); return null; }
            Unscale(p);
            Unscale(h);
            for (Transform a = o.parent; a != null && a != h; a = a.parent) Unscale(a);
            p.rotation = turn * p.rotation;
            p.position = root.TransformPoint(grip ?? at);
            h.position = root.TransformPoint(at);
            return o;
        }

        /// <summary>No scale: the boxes of the object keep the size they had (one of the sedan's doors is the opposite one, mirrored).</summary>
        static void Unscale(Transform t)
        {
            Vector3 s = t.localScale;
            t.localScale = Vector3.one;
            foreach (BoxCollider b in t.GetComponents<BoxCollider>())
            {
                if (b == null) continue;
                Vector3 z = Vector3.Scale(b.size, s);
                b.size = new Vector3(Mathf.Abs(z.x), Mathf.Abs(z.y), Mathf.Abs(z.z));
                b.center = Vector3.Scale(b.center, s);
            }
        }

        static void At(Transform root, Transform t, Vector3 p) { if (t != null) t.position = root.TransformPoint(p); }

        /// <summary>One of the aurora's lamps: its lights hang, each in its own place, from an object that stays at the car's origin.</summary>
        void Lamp(Transform root, string name, Vector3 p)
        {
            Transform l = Named(root, name), b = Named(l, "Light");
            if (b == null) { Warn("the sedan has no '" + name + "'"); return; }
            Vector3 by = root.TransformPoint(p) - b.position;
            for (int i = 0; i < l.childCount; i++) l.GetChild(i).position += by;
        }

        /// <summary>How far one of the game's hinges turns (in turns of 360 degrees): each opening and closing has its amount in the prefab.</summary>
        void Swing(Transform h, Vector3 turns)
        {
            int done = 0;
            if (h != null)
                foreach (iTweenEvent e in h.GetComponents<iTweenEvent>())
                {
                    var v = e != null ? e.vector3s : null;
                    if (v == null || v.Length == 0 || (e.tweenName != "open" && e.tweenName != "close")) continue;
                    v[0] = e.tweenName == "open" ? turns : -turns;
                    e.vector3s = v;
                    done++;
                }
            if (done != 2) Warn("'" + (h != null ? h.name : "a hinge") + "': " + done + " movements of 2");
        }

        /// <summary>The same place on the right side (sx 1) or on the left (sx -1).</summary>
        static Vector3 Side(Vector3 p, float sx) { return new Vector3(sx * p.x, p.y, p.z); }

        /// <summary>Both doors of a row, each with its window, its seat, the place where one comes out and the floor where things are dropped.</summary>
        void Doors(Transform root, bool back, OwnDoors d, Vector3 seat, Material paint, Material glass, Material inner)
        {
            string row = back ? "Rear" : "Front";
            foreach (string s in new[] { "Left", "Right" })
            {
                float sx = s == "Left" ? -1f : 1f;
                string side = (back ? "B" : "") + (s == "Left" ? "L" : "R");
                string prefab = "CarSedan" + s + row + "Door_Prefab";
                string of = "CarSedan" + (back ? "Left" : s) + row;         // the sedan's right rear door is its left one mirrored: what hangs from it is called "Left" too
                Transform p = Named(root, prefab);
                Transform o = Hinge(root, prefab, of + "DoorHinge", "OBJ_" + of + "Door", Side(d.hinge, sx), Quaternion.identity, Side(d.grip, sx));
                if (p == null || o == null) continue;
                Show(root, o, "door" + side, paint, true);
                Transform pane = Named(o, "OBJ_" + of + "DoorGlass");
                if (glass == null) { if (pane != null) UnityEngine.Object.DestroyImmediate(pane.gameObject); }
                else
                {
                    Window(root, pane, "glass_door" + side, glass, inner);
                    if (pane != null) pane.gameObject.layer = o.gameObject.layer;
                }
                Remove(p, "OBJ_CarSedan" + row + "DoorA");
                if (back) Swing(Named(p, of + "DoorHinge"), new Vector3(0f, sx * -0.038f, 0f));      // mirrored, the right one turned the other way
                VehicleDoor v = p.GetComponent<VehicleDoor>();
                if (v == null) continue;
                if (v.m_CameraDummy != null) At(root, v.m_CameraDummy.transform, new Vector3(sx * -seat.x - Built.CarX, seat.y - Built.CarY, seat.z));
                if (v.m_ExitPoint != null) At(root, v.m_ExitPoint.transform, Side(d.exit, sx));
                Drop(root, v, Side(d.drop, sx));
            }
        }

        /// <summary>The box on the floor where the game puts what is dropped from this seat.</summary>
        static void Drop(Transform root, VehicleDoor v, Vector3 p)
        {
            BoxCollider b = v.m_ItemDropBox;
            if (b == null) return;
            Transform t = b.transform;
            t.localScale = Vector3.one;
            t.SetPositionAndRotation(root.TransformPoint(p), root.rotation);
            b.center = Vector3.zero;
            b.size = new Vector3(0.50f, 0.04f, 0.26f);
        }

        void Dress(GameObject copy)
        {
            Transform root = copy.transform;
            root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity; root.localScale = Vector3.one;
            kept = new HashSet<int>();

            // the materials: of the game's own kind
            Material sBody = null, sGlass = null, sSnow = null;
            foreach (MeshRenderer r in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string n = m.name.ToLowerInvariant();
                    if (n.Contains("snow")) sSnow = m;
                    else if (n.Contains("glass")) sGlass = m;
                    else if (n.Contains("carsedan") && !n.Contains("interior")) sBody = m;
                }
            }
            bool panes = !sled && trailer == null;
            Material matPaint = Look.PaintLike(sBody), matGlass = panes ? Look.GlassLike(sGlass) : null, matInner = panes ? CarLook.InsideLike(sGlass) : null;
            if (matSnow == null) matSnow = CarLook.Snow(sSnow, "Own_Snow");

            foreach (LODGroup g in copy.GetComponentsInChildren<LODGroup>(true)) if (g != null) UnityEngine.Object.DestroyImmediate(g);
            if (trailer != null) { DressTrailer(root, matPaint, sBody); kept = null; return; }
            // not in this car: the loose things lying around, the game's engine, what the mod cut out of the sedan; in a coupe, the rear doors
            foreach (string n in new[] { "GearSpawners", "OBJ_CarSedanEngine_Prefab", "Mod_Volante", "Mod_Rueda0", "Mod_Rueda1" }) Remove(root, n);
            if (rear == null) foreach (string n in new[] { "CarSedanLeftRearDoor_Prefab", "CarSedanRightRearDoor_Prefab" }) Remove(root, n);
            if (sled) foreach (string n in cabinThings) Remove(root, n);

            // body and inside
            Transform body = Named(root, "OBJ_CarSedanBase_Prefab"), inside = Named(root, "OBJ_CarSedanInteriorDetail_Prefab");
            Show(root, body, "body", matPaint, true);
            Show(root, inside, "inside", matPaint, true);
            if (!sled)
            {
                Window(root, Named(root, "CarSedanFrontGlass_Prefab"), "glass_front", matGlass, matInner);
                Window(root, Named(root, "CarSedanRearGlass_Prefab"), "glass_rear", matGlass, matInner);
                foreach (string s in new[] { "R", "L" })
                    if (Look.Piece("glass_quarter" + s) != null) Window(root, Own(root, "OBJ_CarSedanQuarterGlass" + s, inside), "glass_quarter" + s, matGlass, matInner);
            }

            // doors
            Doors(root, false, front, eye, matPaint, matGlass, matInner);
            if (rear != null) Doors(root, true, rear, rearEye, matPaint, matGlass, matInner);
            if (sled) SeatDoors(root);

            // hood, trunk, glovebox, fuel flap, sun visors
            Transform hood = Hinge(root, "CarSedanHoodDoor_Prefab", "CarSedanHoodHinge", "OBJ_CarSedanHood", hoodHinge, Quaternion.identity);
            Show(root, hood, "hood", matPaint, true);
            Snow(root, Named(hood, "TRN_SnowCarHood_Prefab"), "Obj_SnowCarHood_LOD0", "snow_hood");
            Transform trunk = Hinge(root, "CarSedanTrunkDoor_Prefab", "CarSedanTrunkHinge", "OBJ_CarSedanTrunk", trunkHinge, Quaternion.identity);
            Show(root, trunk, "trunk", matPaint, true);
            Transform behind = Named(trunk, "TRN_SnowCarTrunk_Prefab"), pane = hatch ? Named(root, "CarSedanRearGlass_Prefab") : null;
            if (pane != null && trunk != null)      // aiming at its window is aiming at it, as with the doors. Beside the metal, not under it: with a collider below it, the metal itself offers nothing
            {
                pane.SetParent(trunk.parent, true);
                pane.gameObject.layer = trunk.gameObject.layer;
            }
            if ((bed || roofSnow) && behind != null) behind.SetParent(root, true);
            if (bed)       // a tailgate has no key (the game never finds it locked), and what it shuts is not called a trunk
            {
                Transform gate = Named(root, "CarSedanTrunkDoor_Prefab");
                foreach (Lock l in gate.GetComponents<Lock>()) l.m_ChanceLocked = 0f;
                foreach (Container k in gate.GetComponents<Container>()) { var bedName = new LocalizedString(); bedName.m_LocalizationID = "WV.bed"; k.m_LocalizedDisplayName = bedName; }
            }
            Snow(root, behind, "Obj_SnowB_LOD0", "snow_trunk");
            Snow(root, Named(root, "TRN_SnowCarTop_Prefab"), "Obj_SnowCarTop_LOD0", "snow_roof");
            if (!sled) Show(root, Hinge(root, "CarSedanGloveBox_Prefab", "CarSedanGloveBoxLidHinge", "OBJ_CarSedanGloveBoxLid", gloveHinge, Quaternion.identity), "glove", matPaint, true);
            Show(root, Hinge(root, "CarSedanFuelCover_Prefab", "CarSedanFuelCoverHinge", "OBJ_CarSedanFuelCover", fuelHinge, fuelTurn), "fuel", matPaint, true);
            Swing(Named(root, "CarSedanHoodHinge"), new Vector3(hoodSwing, 0f, 0f));
            Swing(Named(root, "CarSedanTrunkHinge"), new Vector3(trunkSwing, 0f, 0f));
            Swing(Named(root, "CarSedanFuelCoverHinge"), new Vector3(0f, fuelSwing, 0f));
            if (!sled) foreach (string s in new[] { "Left", "Right" })
            {
                Show(root, Hinge(root, "CarSedan" + s + "Visor_Prefab", "CarSedan" + s + "VisorHinge", "OBJ_CarSedan" + s + "Visor", Side(visorHinge, s == "Left" ? -1f : 1f), Quaternion.identity), "visor" + (s == "Left" ? "L" : "R"), matPaint, true);
                if (visorSwing != 0f) Swing(Named(root, "CarSedan" + s + "VisorHinge"), new Vector3(visorSwing, 0f, 0f));
            }

            // steering wheel and wheels: objects of their own, so nothing has to be cut out of the model
            Transform st = Own(root, "OBJ_OwnSteer", inside);
            Show(root, st, "steering", matPaint, false);
            st.localPosition = steerAt;
            if (sled) SkisAndTrack(root, body, matPaint);
            else for (int i = 0; i < 4; i++)
            {
                Transform w = Own(root, "OBJ_OwnWheel" + WheelNames[i], body);
                Show(root, w, "wheel", matPaint, false);
                w.localPosition = wheels[i];
                w.localRotation = Body.Rolled(i, 0f);      // the same wheel, turned round on the left
            }

            // radio, the aurora's lamps
            Transform radio = Named(root, "CarSedanRadio_Prefab");
            if (radio != null)
            {
                radio.localScale = Vector3.one;
                radio.SetPositionAndRotation(root.TransformPoint(radioAt), root.rotation);
                BoxCollider b = radio.GetComponent<BoxCollider>();
                if (b != null) { b.center = Vector3.zero; b.size = new Vector3(0.24f, 0.075f, 0.12f); }
            }
            foreach (string s in new[] { "Left", "Right" })
            {
                float sx = s == "Left" ? -1f : 1f;
                if (sled && s == "Right") break;                    // it has one of each
                Lamp(root, "AuroraElectrolizer_Headlight_" + s + " (1)", new Vector3(sx * headLamp.x, headLamp.y, headLamp.z + 0.12f));
                Lamp(root, "AuroraElectrolizer_Taillight_" + s + " (1)", new Vector3(sx * tailLamp.x, tailLamp.y, tailLamp.z - 0.20f));
            }
            if (!sled) Lamp(root, "AuroraElectrolizer_Interiorlight (1)", cabinLamp);
            // what is left of the sedan's body
            int gone = 0;
            foreach (MeshRenderer r in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null || kept.Contains(r.GetInstanceID())) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                UnityEngine.Object.DestroyImmediate(r);
                if (f != null) UnityEngine.Object.DestroyImmediate(f);
                gone++;
            }
            foreach (MeshCollider c in copy.GetComponentsInChildren<MeshCollider>(true))
                if (c != null && !c.isTrigger && !kept.Contains(c.GetInstanceID())) { UnityEngine.Object.DestroyImmediate(c); gone++; }

            // every piece of ours has to lie exactly in the car's space
            foreach (MeshRenderer r in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null) continue;
                Transform t = r.transform;
                Vector3 ls = t.lossyScale;
                if (Mathf.Abs(ls.x - 1f) > 0.002f || Mathf.Abs(ls.y - 1f) > 0.002f || Mathf.Abs(ls.z - 1f) > 0.002f) Warn("'" + t.name + "' has scale " + ls.ToString("F3"));
            }
            Say("dressed: " + kept.Count + " parts of its own, " + gone + " of the sedan removed");
            kept = null;
        }

        /// <summary>An object that the sedan does not have. It takes the layer of a similar one.</summary>
        static Transform Own(Transform root, string name, Transform like)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            if (like != null) go.layer = like.gameObject.layer;
            return go.transform;
        }

        /// <summary>The snow lying on a panel: it goes with it, and the mod melts it like any vehicle's.</summary>
        void Snow(Transform root, Transform prefab, string obj, string piece)
        {
            if (prefab == null) { Warn("the sedan has no snow for '" + piece + "'"); return; }
            prefab.gameObject.SetActive(true);
            Unscale(prefab);
            prefab.SetPositionAndRotation(root.position, root.rotation);
            Show(root, Named(prefab, obj), piece, matSnow, false);
            var rest = new List<GameObject>();
            for (int i = 0; i < prefab.childCount; i++) if (prefab.GetChild(i).name != obj) rest.Add(prefab.GetChild(i).gameObject);
            foreach (GameObject g in rest) UnityEngine.Object.DestroyImmediate(g);
        }

        /// <summary>The steering wheel and the front wheels on their pivots (Body.Create: here nothing has to be cut out of a mesh).</summary>
        public void Pivots(Transform root, Body b)
        {
            Transform st = Named(root, "OBJ_OwnSteer");
            if (st != null)
            {
                b.pivotSteering = Body.NewPivot(root, steerAt, "Mod_Volante");
                b.axisSteering = steerAxis.normalized;
                st.SetParent(b.pivotSteering, true);
            }
            b.tyre = tyreRadius;
            if (sled) { SledPivots(root, b); return; }
            b.rolls = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Transform w = b.rolls[i] = Named(root, "OBJ_OwnWheel" + WheelNames[i]);
                if (w == null || i > 1) continue;
                b.pivotWheel[i] = Body.NewPivot(root, wheels[i], "Mod_Rueda" + i);
                w.SetParent(b.pivotWheel[i], true);
            }
        }

        static readonly string[] WheelNames = { "FL", "FR", "RL", "RR" };

        /// <summary>What it is made of, to a file (only in the developer's test build).</summary>
        static partial void Dump(Transform root, string what);
    }
}
