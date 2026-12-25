using System;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// The keyboard and the mouse as the mod reads them. With one of the game's own screens open (the backpack, the map, a container, an item
    /// held up to look at it...) they belong to that screen: for the mod nothing is pressed.
    /// </summary>
    internal static class Keys
    {
        static int frame = -1;
        static bool taken;

        /// <summary>Is a screen of the game open right now? (asked to the game once per frame)</summary>
        public static bool Taken
        {
            get
            {
                if (frame == Time.frameCount) return taken;
                frame = Time.frameCount;
                try
                {
                    taken = InterfaceManager.IsOverlayActiveCached();
                    if (!taken)
                    {
                        PlayerManager pm = GameManager.GetPlayerManagerComponent();
                        taken = pm != null && pm.IsInspectModeActive();
                    }
                }
                catch (Exception) { taken = false; }
                return taken;
            }
        }

        public static bool Down(KeyCode k) { return Input.GetKeyDown(k) && !Taken; }
        public static bool Held(KeyCode k) { return Input.GetKey(k) && !Taken; }
        public static bool Click(int button) { return Input.GetMouseButtonDown(button) && !Taken; }
        public static bool Mouse(int button) { return Input.GetMouseButton(button) && !Taken; }
    }
}
