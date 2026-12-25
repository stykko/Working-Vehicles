using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The dashboard of the mod's own cars (OwnCar.cs). The gauges are part of the model, always in their place (nothing to adjust): here are
    /// their needles, that slide along a scale or turn, and the hands of the clock, that shows the game's time while the battery has power.
    /// </summary>
    internal partial class Dashboard
    {
        /// <summary>Null: a vehicle of the game.</summary>
        public OwnCar own;

        const float OwnOff = 0.0034f;           // the needles, in front of the painted face
        const float OwnOver = 0.0005f;          // the hands of the clock and the needles that turn: right on their dial, or seen from the seat they are not in its middle
        Renderer ownFaces;
        Transform ownHour, ownMinute;
        readonly Renderer[] ownHandsR = new Renderer[2];
        readonly Quaternion[] ownRot = new Quaternion[3];
        static readonly Color ownHand = new Color(0.90f, 0.88f, 0.74f);
        float ownClockT;

        /// <summary>Where the three gauges and the two switches are.</summary>
        void OwnFrames()
        {
            for (int i = 0; i < 3; i++)
            {
                OwnGauge q = own.gauges[i];
                frames[i] = new Frame { p = q.reach > 0f ? q.at : (q.at + q.to) * 0.5f, n = q.n, ok = true };
            }
            frames[3] = new Frame { p = own.lightsSwitch, n = own.switchN, ok = true };
            frames[4] = new Frame { p = own.acSwitch, n = own.switchN, ok = true };
        }

        void BuildOwn()
        {
            ownFaces = own.DashFace(group.transform);
            for (int i = 0; i < 3; i++)
            {
                OwnGauge q = own.gauges[i];
                ownRot[i] = Quaternion.LookRotation(-q.n, UpOf(q.n, fwdL));
                var piv = new GameObject("Aguja" + i).transform;
                piv.SetParent(group.transform, false);
                piv.localPosition = q.at + q.n * (q.reach > 0f ? OverFace(q.at, q.n) + 0.0004f : OwnOff);
                piv.localRotation = ownRot[i];
                Color c = i == Fuel ? new Color(0.95f, 0.18f, 0.12f) : new Color(1f, 0.55f, 0.12f);
                colNeedle[i] = c;
                armsR[i] = Box(piv, "Brazo", new Vector3(0f, q.reach > 0f ? q.length * 0.42f : 0f, 0f), new Vector3(0.0022f, q.length, 0.0008f), MatGloss(c)).GetComponent<Renderer>();
                needles[i] = piv;
            }
            ownHour = ownMinute = null;
            if (own.hourHand <= 0f) return;                     // no clock in the snowmobile
            Transform clock = new GameObject("Reloj").transform;
            clock.SetParent(group.transform, false);
            clock.localPosition = own.clockAt + own.clockN * OverFace(own.clockAt, own.clockN);
            clock.localRotation = Quaternion.LookRotation(-own.clockN, UpOf(own.clockN, fwdL));
            ownHour = OwnHand(clock, 0, own.hourHand, 0.0026f, 0f);
            ownMinute = OwnHand(clock, 1, own.minuteHand, 0.0018f, -0.0004f);
            Part(clock, "Eje", Disc(0.0024f, 12), Hood.Mat(new Color(0.45f, 0.44f, 0.40f)), new Vector3(0f, 0f, -0.0009f));
            ownHour.localRotation = Quaternion.Euler(0f, 0f, -304f); ownMinute.localRotation = Quaternion.Euler(0f, 0f, -48f);      // stopped at ten past ten
            ownClockT = 0f;
        }

        /// <summary>How far out of a place of the dashboard its painted face is there, and a hair more.</summary>
        float OverFace(Vector3 at, Vector3 n)
        {
            try
            {
                Mesh m = ownFaces != null ? ownFaces.GetComponent<MeshFilter>().sharedMesh : null;
                if (m == null) return OwnOff;
                Vector3[] v = m.vertices;
                int[] t = m.triangles;
                float best = 1f;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]] - a, c = v[t[i + 2]] - a, h = Vector3.Cross(n, c), s = at - a;
                    float d = Vector3.Dot(b, h);
                    if (Mathf.Abs(d) < 1e-9f) continue;
                    float x = Vector3.Dot(s, h) / d;
                    Vector3 q = Vector3.Cross(s, b);
                    float y = Vector3.Dot(n, q) / d, far = Vector3.Dot(c, q) / d;
                    if (x < -0.001f || y < -0.001f || x + y > 1.001f || Mathf.Abs(far) > 0.02f || Mathf.Abs(far) >= Mathf.Abs(best)) continue;
                    best = far;
                }
                return best < 1f ? best + OwnOver : OwnOff;
            }
            catch (System.Exception) { return OwnOff; }
        }

        Transform OwnHand(Transform clock, int i, float length, float width, float z)
        {
            Transform t = new GameObject(i == 0 ? "Horas" : "Minutos").transform;
            t.SetParent(clock, false);
            ownHandsR[i] = Box(t, "Brazo", new Vector3(0f, length * 0.42f, z), new Vector3(width, length, 0.0006f), Hood.Mat(ownHand)).GetComponent<Renderer>();
            return t;
        }

        void IlluminateOwn(bool on)
        {
            if (ownFaces != null) ownFaces.sharedMaterial = own.Face(on);
            foreach (Renderer r in ownHandsR) if (r != null) r.sharedMaterial = on ? MatGloss(ownHand) : Hood.Mat(ownHand * 0.8f);
        }

        /// <param name="f">0 = the beginning of the scale, 1 = its end</param>
        void MoveOwn(int i, float f)
        {
            if (needles[i] == null) return;
            OwnGauge q = own.gauges[i];
            if (q.reach > 0f) needles[i].localRotation = ownRot[i] * Quaternion.Euler(0f, 0f, q.reach * (1f - 2f * f));
            else needles[i].localPosition = Vector3.Lerp(q.at, q.to, f) + q.n * OwnOff;
        }

        void TickOwn(bool noPower, float dt)
        {
            MoveOwn(Rpm, Mathf.Clamp01(rpmM / RpmScale));
            MoveOwn(Vel, Mathf.Clamp01(velM / VelScale));
            MoveOwn(Fuel, Mathf.Clamp01(fuelM));
            ownClockT -= dt;
            if (noPower || ownClockT > 0f || ownHour == null) return;
            ownClockT = 0.5f;
            TimeOfDay t = GameManager.GetTimeOfDayComponent();
            if (t == null) return;
            float m = t.GetMinutes(), h = t.GetHour() % 12 + m / 60f;
            ownHour.localRotation = Quaternion.Euler(0f, 0f, -h * 30f);
            ownMinute.localRotation = Quaternion.Euler(0f, 0f, -m * 6f);
        }

        /// <summary>Its lamps: the glass that glows comes with the model; the beams and the red glow, like every vehicle's. The snowmobile has one of each,
        /// and its lamp is on the hood: the beam goes with it when the hood is opened.</summary>
        void CreateLampsOwn()
        {
            foreach (bool tail in new[] { false, true })
            {
                GameObject g = own.Glow(root, tail);
                if (g != null) lenses.Add(g);
            }
            Vector3 h = own.headLamp, b = own.tailLamp;
            foreach (float s in new[] { -1f, 1f })
            {
                if (own.sled && s > 0f) break;                  // one in front and one behind
                Light beam = NewLight(new Vector3(s * h.x, h.y, h.z + 0.06f), true);
                if (own.sled) own.OnHood(root, beam.transform);
                headlights.Add(beam);
                Light l = NewLight(new Vector3(s * b.x, b.y, b.z - 0.30f), false);
                l.range = 2.4f; l.intensity = 0.55f; l.color = new Color(1f, 0.1f, 0.05f); l.renderMode = LightRenderMode.ForcePixel;
                headlights.Add(l);
            }
            ApplyLights();
        }
    }
}
