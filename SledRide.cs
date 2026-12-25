using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// What a snowmobile has instead of what a car has (OwnCar.sled): two skis that steer, a track that runs round, a handlebar, and nothing at all
    /// around who rides it.
    /// </summary>
    internal sealed partial class OwnCar
    {
        /// <summary>What only makes sense in a cabin, or comes in pairs: it goes when the sedan is dressed as a snowmobile.</summary>
        static readonly string[] cabinThings =
        {
            "CarSedanFrontGlass_Prefab", "CarSedanRearGlass_Prefab", "CarSedanGloveBox_Prefab", "CarSedanRadio_Prefab", "CarSedanLeftVisor_Prefab", "CarSedanRightVisor_Prefab",
            "AuroraElectrolizer_Interiorlight (1)", "AuroraElectrolizer_Headlight_Right (1)", "AuroraElectrolizer_Taillight_Right (1)",
            "VehicleBed", "ParticleKiller", "Reverb"            // nobody sleeps on it; the snow falls on the rider and nothing echoes
        };

        /// <summary>How many positions the track is modelled in, from one lug to the next one, and how far apart two lugs are (metres of the game).</summary>
        const int TrackSteps = 8;
        /// <summary>How far the handlebar turns to each side (degrees).</summary>
        const float BarTurns = 34f;
        public float trackPitch;

        /// <summary>The skis, each one on its pivot, the last wheels of the track and the track itself.</summary>
        void SkisAndTrack(Transform root, Transform body, Material mat)
        {
            for (int i = 0; i < 4; i++)
            {
                Transform w = Own(root, "OBJ_OwnWheel" + WheelNames[i], body);
                Show(root, w, i == 0 ? "skiL" : i == 1 ? "skiR" : "wheel", mat, false);
                w.localPosition = wheels[i];
                if (i > 1) w.localRotation = Body.Rolled(i, 0f);
            }
            Show(root, Own(root, "OBJ_OwnTrack", body), "track0", mat, false);
        }

        /// <summary>Takes something given in the vehicle's space to the hood, that carries the lamp: shut, both spaces are the same one.</summary>
        public void OnHood(Transform root, Transform t)
        {
            Transform hood = Named(root, "OBJ_CarSedanHood");
            if (hood != null) t.SetParent(hood, false);
        }

        /// <summary>The seat is its two "doors", one half each: nothing swings, and nothing sounds like a car's door.</summary>
        void SeatDoors(Transform root)
        {
            foreach (string s in new[] { "Left", "Right" })
            {
                Transform p = Named(root, "CarSedan" + s + "FrontDoor_Prefab");
                Swing(Named(p, "CarSedan" + s + "FrontDoorHinge"), Vector3.zero);
                VehicleDoor v = p != null ? p.GetComponent<VehicleDoor>() : null;
                if (v == null) continue;
                v.m_OpenAudio = ""; v.m_CloseAudio = "";
                v.m_Bed = null;
            }
        }

        /// <summary>What turns and runs, for the driving (Body).</summary>
        void SledPivots(Transform root, Body b)
        {
            b.barDegrees = BarTurns;
            b.rolls = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Transform w = Named(root, "OBJ_OwnWheel" + WheelNames[i]);
                if (w == null) continue;
                if (i > 1) { b.rolls[i] = w; continue; }
                b.pivotWheel[i] = Body.NewPivot(root, wheels[i], "Mod_Rueda" + i);         // a ski: it steers and does not roll
                w.SetParent(b.pivotWheel[i], true);
            }
            Transform t = Named(root, "OBJ_OwnTrack");
            var steps = new Mesh[TrackSteps];
            for (int i = 0; i < steps.Length; i++) if ((steps[i] = Look.Piece("track" + i)) == null) return;
            if (t == null) return;
            b.track = t.GetComponent<MeshFilter>(); b.trackSteps = steps; b.trackPitch = trackPitch;
        }
    }
}