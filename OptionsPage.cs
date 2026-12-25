using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using ModSettings;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// Finishing touches for the panels of the options page. ModSettings can hide lines, but it does not know about panels, so three things of it get a
    /// hand here, only for this mod's page. Each one stands alone: without them (another version of ModSettings) the page still works.
    /// - Opening a panel is not a change that has to be applied.
    /// - The scroll bar counted the hidden lines as if they were there: it went on and on over nothing.
    /// - The lines of a panel stand a bit to the right, and the ones that open them have a colour of their own.
    /// </summary>
    internal static class OptionsPage
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const float Row = 33f;                              // height of a line, as ModSettings has it
        static readonly Color Title = new Color(0.98f, 0.80f, 0.42f);

        static Dictionary<FieldInfo, object> applied;
        static FieldInfo menuItems, grid, mods, over, current, slider, bar, view;
        static MethodInfo scroll;

        public static void Install()
        {
            Assembly a = typeof(ModSettingsBase).Assembly;
            Type builder = a.GetType("ModSettings.ModSettingsGUIBuilder", true), gui = a.GetType("ModSettings.ModSettingsGUI", true), tab = a.GetType("ModSettings.ModTab", true);
            var h = new HarmonyLib.Harmony("WorkingVehicles.OptionsPage");
            Try("opening a panel", () =>
            {
                applied = (Dictionary<FieldInfo, object>)Need(typeof(ModSettingsBase).GetField("confirmedValues", Any), "confirmedValues").GetValue(Options.I);
                h.Patch(Need(builder.GetMethod("SetSettingsField", Any), "SetSettingsField"), prefix: My(nameof(PreSet)));
            });
            Try("the scroll bar", () =>
            {
                grid = Need(tab.GetField("uiGrid", Any), "uiGrid"); mods = Need(tab.GetField("modSettings", Any), "modSettings"); over = Need(tab.GetField("scrollBarHeight", Any), "scrollBarHeight");
                current = Need(gui.GetField("currentTab", Any), "currentTab"); slider = Need(gui.GetField("scrollBarSlider", Any), "scrollBarSlider");
                bar = Need(gui.GetField("scrollBar", Any), "scrollBar"); view = Need(gui.GetField("scrollPanel", Any), "scrollPanel");
                scroll = Need(gui.GetMethod("OnScroll", Any), "OnScroll");
                h.Patch(Need(gui.GetMethod("ResizeScrollBar", Any), "ResizeScrollBar"), prefix: My(nameof(PreResize)));
            });
            Try("the look of the lines", () =>
            {
                menuItems = Need(builder.BaseType.GetField("menuItems", Any), "menuItems");
                h.Patch(Need(builder.GetMethod("AddSettings", Any), "AddSettings"), prefix: My(nameof(PreAdd)), postfix: My(nameof(PostAdd)));
            });
        }

        static void Try(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Options] " + what + ": as ModSettings does it (" + e.Message + ")"); }
        }
        static T Need<T>(T m, string name) where T : class { if (m == null) throw new MissingMemberException(name); return m; }
        static HarmonyMethod My(string name) { return new HarmonyMethod(typeof(OptionsPage).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)); }

        static bool PreSet(ModSettingsBase __0, FieldInfo __1, object __2)
        {
            if (!(__0 is Options) || !Options.IsPanel(__1)) return true;
            __1.SetValue(__0, __2);
            applied[__1] = __2;                             // when the menu closes, what was not applied goes back: not this
            return false;
        }

        static bool PreResize(object __instance, object __0)
        {
            try
            {
                if (__0 == null || !((List<ModSettingsBase>)mods.GetValue(__0)).Contains(Options.I)) return true;
                Transform g = ((UIGrid)grid.GetValue(__0)).transform;
                int n = 0;
                for (int i = 0; i < g.childCount; i++) if (g.GetChild(i).gameObject.activeSelf) n++;
                float seen = ((UIPanel)view.GetValue(__instance)).height, was = Math.Max(0f, (float)over.GetValue(__0)), now = n * Row - seen;
                over.SetValue(__0, now);
                if (!ReferenceEquals(current.GetValue(__instance), __0)) return false;
                var s = (UISlider)slider.GetValue(__instance);
                float at = s.value * was;                   // the page stays where it was
                s.GetComponent<ScrollbarThumbResizer>().SetNumSteps((int)seen, (int)(n * Row));
                s.value = now > 0f ? Mathf.Clamp01(at / now) : 0f;
                scroll.Invoke(__instance, new object[] { s, false });
                ((GameObject)bar.GetValue(__instance)).SetActive(now > 0f);
                return false;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Options] scroll bar: " + e.Message); return true; }
        }

        static void PreAdd(object __instance, ModSettingsBase __0, out int __state)
        {
            __state = -1;
            try { if (__0 is Options) __state = ((Il2CppSystem.Collections.Generic.List<GameObject>)menuItems.GetValue(__instance)).Count; }
            catch (Exception) { }
        }

        static void PostAdd(object __instance, ModSettingsBase __0, int __state)
        {
            if (__state < 0) return;
            try
            {
                var lines = (Il2CppSystem.Collections.Generic.List<GameObject>)menuItems.GetValue(__instance);
                FieldInfo[] f = typeof(Options).GetFields(BindingFlags.Instance | BindingFlags.Public);
                for (int i = 0; i < f.Length && __state + i < lines.Count; i++)
                {
                    Transform line = lines[__state + i].transform, label = line.Find("Label");
                    if (label == null) label = line.Find("Label_FOV");
                    if (label == null) continue;
                    if (!Options.IsPanel(f[i])) { label.localPosition += new Vector3(28f, 0f, 0f); continue; }
                    UILabel l = label.GetComponent<UILabel>();
                    if (l != null) l.color = Title;
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Options] look of the lines: " + e.Message); }
        }
    }
}