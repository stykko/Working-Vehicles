using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>The running mod, kept in its own class: touching a static member of Mod itself would run its static initializers too early.</summary>
    /// <summary>With the engine menu or Inspect engine open the player does not walk (W, A, S, D); looking around still works.</summary>
    [HarmonyPatch(typeof(InputManager), nameof(InputManager.GetPlayerMovement))]
    internal static class Patch_FreezeMovement
    {
        static void Postfix(ref Vector2 __result)
        {
            try { if (ModRef.Instance != null && ModRef.Instance.FreezeMove) __result = Vector2.zero; } catch (Exception) { }
        }
    }
    internal static class ModRef
    {
        internal static Mod Instance;
        internal static void SyncNow() { try { if (Instance != null) Instance.SyncLiveNow(); } catch (Exception) { } }
        internal static void Reverted() { try { if (Instance != null) Instance.CamperReverted(); } catch (Exception) { } }

        // things to do a moment later (real time, also while the game is paused)
        static readonly System.Collections.Generic.List<KeyValuePair<float, Action>> later = new System.Collections.Generic.List<KeyValuePair<float, Action>>();
        internal static void Later(float seconds, Action a) { later.Add(new KeyValuePair<float, Action>(Time.realtimeSinceStartup + seconds, a)); }
        internal static void RunLater()
        {
            if (later.Count == 0) return;
            float now = Time.realtimeSinceStartup;
            for (int i = later.Count - 1; i >= 0; i--)
            {
                if (later[i].Key > now) continue;
                Action a = later[i].Value;
                later.RemoveAt(i);
                try { a(); } catch (Exception e) { MelonLoader.MelonLogger.Warning("[Later] " + e.Message); }
            }
        }
    }

    /// <summary>Changes the name, description and icon the inventory shows for the engine parts.</summary>
    internal static class Patches
    {
        public static void Apply(HarmonyLib.Harmony h)
        {
            foreach (string m in new[] { "GetDisplayNameWithoutConditionForInventoryInterfaces", "GetBasicDisplayNameForInventoryInterfaces", "GetDisplayNameForInventoryInterfaces", "GetTitleToDisplayWhenSelected", "get_DisplayName", "get_DisplayNameWithCondition", "GetCraftingDisplayName" })
                Patch(h, typeof(GearItem), m, new Type[0], "PostName");
            foreach (string m in new[] { "GetDescriptionToDisplayOnInventoryScreen", "GetDescription", "get_Description" })
                Patch(h, typeof(GearItem), m, new Type[0], "PostDescription");
            Patch(h, typeof(GearItem), "GetInventoryIconTexture", new Type[0], "PostIcon");
            Patch(h, typeof(InventoryGridItem), "Refresh", new[] { typeof(GearItem), typeof(int) }, "PostRefresh");
            Patch(h, typeof(InventoryGridItem), "RefreshDataItem", new[] { typeof(InventoryGridDataItem), typeof(int) }, "PostRefreshData");
            Patch(h, typeof(GearItemCoverflow), "SetGearItem", new[] { typeof(GearItem), typeof(string), typeof(bool) }, "PostCoverflow");
            // save / load: the part's mark travels inside the saved game
            Patch(h, typeof(GearItem), "Serialize", new[] { typeof(bool) }, "PostSave");
            Patch(h, typeof(GearItem), "Deserialize", new[] { typeof(GearItemSaveDataProxy), typeof(bool) }, "PostLoad");
            // the part's own name (GEAR_Knife_CP5) never reaches the save file or the lookup of the base object
            Patch(h, typeof(Inventory), "Serialize", new Type[0], "PostSerializeInventory");
            Patch(h, typeof(GearItem), "CreateSaveData", new Type[0], "PostCreateData");
            // the vehicle's position is only written when the game saves; on load it goes back to what was saved
            Patch(h, typeof(SaveGameSystem), "SaveGlobalData", new[] { typeof(SlotData) }, "PostSaveGame");
            Patch(h, typeof(SaveGameSystem), "RestoreGlobalData", new[] { typeof(string) }, "PostLoadGame");
            Patch(h, typeof(PlayerManager), "SetGearTransformForInspection", new Type[0], "PostInspection");
            Patch(h, typeof(PlayerManager), "UpdateGearTransformForInspection", new Type[0], "PostInspection");
            // seated, "Leave vehicle" only while looking toward the door (the game offers it whatever you look at)
            Patch(h, typeof(PlayerManager), "GetInteractiveObjectUnderCrosshairs", new[] { typeof(float) }, "PostUnderCrosshairs");
            Patch(h, typeof(IceCrackingTrigger), "FallInWater", new Type[0], null, "PreFallInWater");
            Patch(h, typeof(Wind), "PlayerShelteredFromWind", new Type[0], "PostSheltered");
            Patch(h, typeof(Wind), "UpdateWindOcclusion", new Type[0], "PostOcclusion");
            Patch(h, typeof(Wind), "GetWindChill", new Type[0], "PostWindChill");
            Patch(h, typeof(Weather), "GetCurrentWindchill", new Type[0], "PostWindChill");
            Patch(h, typeof(Weather), "GetCurrentTemperatureWithWindchill", new Type[0], null, "PreFeel");
            Patch(h, typeof(Freezing), "CalculateBodyTemperature", new Type[0], null, "PreFeel");
            Patch(h, typeof(GearItem), "LoadGearItemPrefab", new[] { typeof(string) }, null, "PreNameBase");
            Patch(h, typeof(GearItem), "InstantiateGearItem", new[] { typeof(string) }, null, "PreNameBase");
            // every overload that takes the prefab by name (their last arguments changed between game versions)
            foreach (MethodInfo m in typeof(GearItem).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (m.Name != "InstantiateAndDeserializeGearItem") continue;
                var ps = m.GetParameters();
                if (ps.Length < 2 || ps[0].ParameterType != typeof(string)) continue;
                try
                {
                    h.Patch(m, prefix: new HarmonyMethod(typeof(Patches).GetMethod("PreNameBase", BindingFlags.Public | BindingFlags.Static)));
                    MelonLoader.MelonLogger.Msg("[Patches] GearItem.InstantiateAndDeserializeGearItem(string, " + ps[1].ParameterType.Name + ", ...) patched");
                }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Patches] InstantiateAndDeserializeGearItem: " + e.Message); }
            }
        }

        static void Patch(HarmonyLib.Harmony h, Type type, string method, Type[] args, string post, string pre = null)
        {
            try
            {
                MethodInfo orig = type.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static, null, args, null);
                if (orig == null) { MelonLoader.MelonLogger.Warning("[Patches] does not exist: " + type.Name + "." + method); return; }
                HarmonyMethod hpost = post != null ? new HarmonyMethod(typeof(Patches).GetMethod(post, BindingFlags.Public | BindingFlags.Static)) : null;
                HarmonyMethod hpre = pre != null ? new HarmonyMethod(typeof(Patches).GetMethod(pre, BindingFlags.Public | BindingFlags.Static)) : null;
                h.Patch(orig, prefix: hpre, postfix: hpost);
                MelonLoader.MelonLogger.Msg("[Patches] " + type.Name + "." + method + " patched");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Patches] " + method + ": " + e.Message); }
        }

        /// <summary>
        /// Thin ice does not break while the player sits in a vehicle: the game would drop them in the water and put them back on the shore while
        /// the vehicle stays where it is. Vehicles stop before it (Mod.IceSpeed); this is for one that was already standing on it.
        /// </summary>
        public static bool PreFallInWater(IceCrackingTrigger __instance)
        {
            if (ModRef.Instance == null || !ModRef.Instance.InVehicle) return true;
            __instance.m_IceCrackingTimer = __instance.m_SecondsBeforeIceCracks;
            return false;
        }

        public static void PostUnderCrosshairs(ref GameObject __result)
        {
            try
            {
                Mod m = ModRef.Instance;
                if (m == null) return;
                if (m.Riding) __result = m.RiderAim();
                else if (__result != null && (m.OwnButton || m.HideExit(__result) || m.OutOfReach(__result))) __result = null;
            }
            catch (Exception) { }
        }

        // For the game, whoever sits in a vehicle is out of the wind: not on the snowmobile, where only what stands in the way of the wind counts.
        static float windLookT; static bool windCut;
        static bool RiderSheltered(Wind w)
        {
            if (Time.realtimeSinceStartup >= windLookT)
            {
                windLookT = Time.realtimeSinceStartup + 0.5f;
                windCut = w.IsPositionOccludedFromWind(GameManager.GetMainCamera().transform.position);
            }
            return windCut;
        }
        public static void PostSheltered(Wind __instance, ref bool __result)
        {
            try { if (__result && ModRef.Instance != null && ModRef.Instance.Riding) __result = RiderSheltered(__instance); } catch (Exception) { }
        }
        public static void PostOcclusion(Wind __instance)
        {
            try { if (ModRef.Instance != null && ModRef.Instance.Riding && __instance.m_PlayerOccluded) __instance.m_PlayerOccluded = RiderSheltered(__instance); } catch (Exception) { }
        }
        internal static int chillAsked;
        static float RiderChill()
        {
            Wind w = GameManager.GetWindComponent();
            float less = w.m_OcclusionReduceWindchillPercent;       // what the game takes off behind a wall
            chillAsked++;
            return w.GetBaseWindChill() * (RiderSheltered(w) ? 1f - Mathf.Clamp01(less > 1f ? less / 100f : less) : 1f);
        }
        /// <summary>The body reads the wind chill where the game left it: zero for whoever sits in a vehicle.</summary>
        public static void PreFeel()
        {
            try { if (ModRef.Instance != null && ModRef.Instance.Riding) GameManager.GetWindComponent().m_WindChill = RiderChill(); } catch (Exception) { }
        }
        public static void PostWindChill(ref float __result)
        {
            try { if (ModRef.Instance != null && ModRef.Instance.Riding) __result = RiderChill(); } catch (Exception) { }
        }

        static PropertyInfo saveName;
        public static void PostSaveGame(object __0)
        {
            ModRef.SyncNow();
            try { Persistence.Confirm(); } catch (Exception) { }
            string name = null;                            // by reflection: its base class is in another assembly of the game; without a name, it goes to the disk at once
            try { if (saveName == null) saveName = typeof(SlotData).GetProperty("m_InternalName"); if (__0 != null && saveName != null) name = (string)saveName.GetValue(__0); } catch (Exception) { }
            SavedFiles.Saved(name);
        }
        public static void PostLoadGame(string __0) { try { Persistence.GameLoaded(__0); } catch (Exception) { } ModRef.Reverted(); }

        public static void PostInspection(PlayerManager __instance)
        {
            PartItems.FitInspection(__instance);
        }

        public static void PostSerializeInventory(ref string __result)
        {
            try { if (__result != null && __result.Contains(PartItems.Suf)) __result = PartItems.BaseOf(__result); } catch (Exception) { }
        }

        public static void PostCreateData(ref GearSaveData __result)
        {
            try
            {
                if (__result == null) return;
                string n = __result.m_PrefabName;
                if (n != null && n.Contains(PartItems.Suf)) __result.m_PrefabName = PartItems.BaseOf(n);
            }
            catch (Exception) { }
        }

        public static void PreNameBase(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length == 0) return;
                string n = __args[0] as string;
                if (n != null && n.Contains(PartItems.Suf)) __args[0] = PartItems.BaseOf(n);
            }
            catch (Exception) { }
        }

        public static void PostCoverflow(GearItemCoverflow __instance, object[] __args)
        {
            try
            {
                int t;
                GearItem gi = __args[0] as GearItem;
                if (gi == null || !PartItems.IsPart(gi, out t)) return;
                Texture2D tx = PartItems.Icon(t);
                if (tx != null)
                {
                    if (__instance.m_Texture != null) __instance.m_Texture.mainTexture = tx;
                    if (__instance.m_TextureWithDamage != null) __instance.m_TextureWithDamage.mainTexture = tx;
                }
                if (__instance.m_Label != null) __instance.m_Label.text = Parts.NameOf(t);
                if (!noticeI) { noticeI = true; MelonLoader.MelonLogger.Msg("[Patches] large part icon applied"); }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Patches] coverflow: " + e.Message); }
        }

        public static void PostRefreshData(InventoryGridItem __instance, object[] __args)
        {
            try
            {
                InventoryGridDataItem d = __args[0] as InventoryGridDataItem;
                if (d == null || d.m_GearItem == null) return;
                Mark(__instance, d.m_GearItem);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Patches] refresh data: " + e.Message); }
        }

        static void Mark(InventoryGridItem it, GearItem gi)
        {
            int t;
            if (gi == null || !PartItems.IsPart(gi, out t)) return;
            if (it.m_NameLabel != null) it.m_NameLabel.text = Parts.NameOf(t);
            Texture2D tx = PartItems.Icon(t);
            if (tx != null && it.m_GearSprite != null) it.m_GearSprite.mainTexture = tx;
        }

        static bool noticeN, noticeI;

        public static void PostSave(GearItem __instance, ref GearItemSaveDataProxy __result) { try { PartItems.OnSave(__instance, __result); } catch (Exception) { } }
        public static void PostLoad(GearItem __instance, object[] __args) { try { PartItems.OnLoad(__instance, __args[0] as GearItemSaveDataProxy); } catch (Exception) { } }

        public static void PostRefresh(InventoryGridItem __instance, object[] __args)
        {
            try
            {
                int t;
                GearItem gi = __args[0] as GearItem;
                if (gi == null || !PartItems.IsPart(gi, out t)) return;
                if (__instance.m_NameLabel != null) __instance.m_NameLabel.text = Parts.NameOf(t);
                Texture2D tx = PartItems.Icon(t);
                if (tx != null && __instance.m_GearSprite != null) __instance.m_GearSprite.mainTexture = tx;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Patches] refresh: " + e.Message); }
        }

        public static void PostName(GearItem __instance, ref string __result)
        {
            ModGear mg = CamperKit.Of(__instance); if (mg != null) { __result = mg.Name; return; }
            int t;
            if (PartItems.IsPart(__instance, out t)) { __result = Parts.NameOf(t); if (!noticeN) { noticeN = true; MelonLoader.MelonLogger.Msg("[Patches] part name applied: " + __result); } }
        }

        public static void PostDescription(GearItem __instance, ref string __result)
        {
            ModGear mg = CamperKit.Of(__instance); if (mg != null) { __result = mg.Description; return; }
            int t;
            if (PartItems.IsPart(__instance, out t) && t == Parts.Turbo)
                __result = L.T("Turbo del motor diésel de 6 cilindros del bus de la prisión. Sin él el bus anda, pero con menos fuerza. Se instala desde el menú del motor del bus. Estado: ", "Turbocharger of the prison bus's 6-cylinder diesel. The bus runs without it, only with less power. Install it from the bus's engine menu. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t) && t == Parts.GlowPlugs)
                __result = L.T("Los seis calentadores del motor diésel del bus de la prisión: calientan los cilindros para el arranque en frío. Sin ellos el bus no arranca. Estado: ", "The six glow plugs of the prison bus's diesel: they warm the cylinders for a cold start. The bus does not start without them. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t) && Parts.BusType(t))
                __result = L.T("Pieza del motor diésel de 6 cilindros del bus de la prisión: no sirve en las camionetas ni en los autos. Se instala desde el menú del motor del bus. Estado: ", "Part of the prison bus's 6-cylinder diesel: it does not fit the trucks or the cars. Install it from the bus's engine menu. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t) && Parts.KindOf(t) == Parts.Stroke)
                __result = L.T("Pieza del motor de dos tiempos de la moto de nieve Sykoo Sunday 1990: no sirve en ningún otro vehículo. Se instala desde el menú del motor. Estado: ", "Part of the two-stroke engine of the Sykoo Sunday Snowmobile 1990: it does not fit any other vehicle. Install it from the engine menu. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t) && Parts.KindOf(t) == Parts.Six)
                __result = L.T("Pieza del motor de seis cilindros en línea de la Foster G1, la Caprolet Gustav y la Menzer Denz Wagon: sirve en las tres y en ningún otro vehículo. Se instala desde el menú del motor. Estado: ", "Part of the inline six of the Foster G1, the Caprolet Gustav and the Menzer Denz Wagon: it fits all three, and no other vehicle. Install it from the engine menu. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t) && Parts.KindOf(t) == Parts.Modern)
                __result = L.T("Pieza del motor V8 a inyección de la Menzer Denz 420top, la Caprolet Suburbia, el Foster Stallion y el Foster Stormbird: sirve en los cuatro y en ningún otro vehículo. Se instala desde el menú del motor. Estado: ", "Part of the fuel-injected V8 of the Menzer Denz 420top, the Caprolet Suburbia, the Foster Stallion and the Foster Stormbird: it fits all four, and no other vehicle. Install it from the engine menu. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t) && Parts.KindOf(t) == Parts.Eight)
                __result = L.T("Pieza del motor V8 de los autos más viejos del mod (Cadwell, Oldfield, Foster Nebula, Brazer y Arrow): sirve en todos ellos y en ningún otro vehículo. Se instala desde el menú del motor. Estado: ", "Part of the V8 of the mod's older cars (Cadwell, Oldfield, Foster Nebula, Brazer and Arrow): it fits all of them, and no other vehicle. Install it from the engine menu. Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
            else if (PartItems.IsPart(__instance, out t))
                __result = L.T("Pieza del motor de las camionetas y los autos del juego. Se instala desde el menú del motor (mirá el motor con el capó abierto). Estado: ", "Engine part of the game's trucks and cars. Install it from the engine menu (inspect the engine with the hood open). Condition: ") + Parts.Pct(__instance.GetNormalizedCondition()) + ".";
        }

        public static void PostIcon(GearItem __instance, ref Texture2D __result)
        {
            ModGear mg = CamperKit.Of(__instance); if (mg != null) { Texture2D ic = mg.Icon; if (ic != null) __result = ic; return; }
            int t;
            if (!PartItems.IsPart(__instance, out t)) return;
            Texture2D tx = PartItems.Icon(t);
            if (tx != null) __result = tx;
        }
    }
}
