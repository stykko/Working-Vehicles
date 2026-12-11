using System;
using System.Reflection;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using UnityEngine;

namespace WorkingVehicles
{
    /// <summary>
    /// An inventory item of the mod, made at runtime: there is no Unity project, so its prefab is a clone of a small game item
    /// (scrap metal) with the mod's model, data and icon. The game looks gear prefabs up by name or by addressables key (crafting result,
    /// loading a save, containers): those lookups are answered by the patches below. Same approach as the author's ColdBox mod.
    /// </summary>
    internal class ModGear
    {
        public readonly string ItemName, Guid;
        readonly Func<string> name, desc;
        readonly Func<MeshData> mesh;
        readonly Func<Material> mat;
        readonly Func<Texture2D> icon;
        readonly Func<float> kg;
        readonly Vector3 colSize;

        GameObject prefabGo;
        GearItem prefabGear;
        bool failed;

        public ModGear(string itemName, string guid, Func<string> name, Func<string> desc, Func<MeshData> mesh, Func<Material> mat, Func<Texture2D> icon, Func<float> kg, Vector3 colSize)
        {
            ItemName = itemName; Guid = guid; this.name = name; this.desc = desc; this.mesh = mesh; this.mat = mat; this.icon = icon; this.kg = kg; this.colSize = colSize;
        }

        public string Name { get { return name(); } }
        public string Description { get { return desc(); } }
        public Texture2D Icon { get { return icon(); } }

        public bool Is(GearItem gi)
        {
            try { return gi != null && gi.gameObject != null && gi.gameObject.name.StartsWith(ItemName, StringComparison.Ordinal); }
            catch (Exception) { return false; }
        }

        public GearItem GetPrefab()
        {
            if (prefabGear != null) return prefabGear;
            if (failed) return null;
            try { Build(); }
            catch (Exception e) { failed = true; MelonLoader.MelonLogger.Error("[Camper] could not build the item " + ItemName + ": " + e); }
            return prefabGear;
        }

        static GearItemData SourceData(GearItem g)
        {
            GearItemData src = null;
            try { src = g.GearItemData; } catch (Exception) { }
            if (src == null) { try { src = g.m_GearItemData; } catch (Exception) { } }
            if (src != null) return src;
            GameObject tmp = UnityEngine.Object.Instantiate(g.gameObject);
            try
            {
                GearItem tg = tmp.GetComponent<GearItem>();
                try { src = tg.m_GearItemData; } catch (Exception) { }
                if (src == null) { try { src = tg.GearItemData; } catch (Exception) { } }
            }
            finally { UnityEngine.Object.Destroy(tmp); }
            return src;
        }

        void Build()
        {
            GearItem baseGear = null; string baseName = null;
            foreach (string n in CamperKit.BaseCandidates) { baseGear = CamperKit.Vanilla(n); if (baseGear != null) { baseName = n; break; } }
            if (baseGear == null) { failed = true; MelonLoader.MelonLogger.Error("[Camper] no base item could be loaded: " + ItemName + " is not available."); return; }

            var holder = new GameObject("WV_Holder_" + ItemName);
            holder.SetActive(false);                     // the template never wakes up
            UnityEngine.Object.DontDestroyOnLoad(holder);
            GearItemData src = SourceData(baseGear);

            GameObject go = UnityEngine.Object.Instantiate(baseGear.gameObject, holder.transform);
            go.name = ItemName;
            go.transform.localScale = Vector3.one;
            foreach (Component c in go.GetComponents<Component>())
            {
                if (c == null) continue;
                if (c.TryCast<Transform>() != null || c.TryCast<GearItem>() != null || c.TryCast<ObjectGuid>() != null || c.TryCast<Rigidbody>() != null) continue;
                UnityEngine.Object.DestroyImmediate(c);
            }
            for (int i = go.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(go.transform.GetChild(i).gameObject);

            var vis = new GameObject("WV_Model_" + ItemName);
            vis.transform.SetParent(go.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = CamperArt.ToMesh(mesh(), "WV_Mesh_" + ItemName);
            vis.AddComponent<MeshRenderer>().sharedMaterial = mat();
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = colSize;
            box.center = new Vector3(0f, colSize.y * 0.5f, 0f);

            GearItem gear = go.GetComponent<GearItem>();
            if (gear == null) throw new InvalidOperationException("the clone lost its GearItem");
            var rends = go.GetComponentsInChildren<MeshRenderer>(true);
            var arr = new Il2CppReferenceArray<MeshRenderer>(rends.Length);
            for (int i = 0; i < rends.Length; i++) arr[i] = rends[i];
            gear.m_MeshRenderers = arr;
            gear.m_SkinnedMeshRenderers = new Il2CppReferenceArray<SkinnedMeshRenderer>(0);
            Rigidbody body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            gear.m_RigidBody = body;

            GearItemData data = src != null ? UnityEngine.Object.Instantiate(src) : ScriptableObject.CreateInstance<GearItemData>();
            data.name = ItemName;
            var title = new LocalizedString(); title.m_LocalizationID = Name;
            var text = new LocalizedString(); text.m_LocalizationID = Description;
            data.m_LocalizedName = title;
            data.m_LocalizedDescription = text;
            data.m_BaseWeight = ItemWeight.FromKilograms(Mathf.Max(0.1f, kg()));
            Texture2D ic = icon();
            if (ic != null)
            {
                var iconData = ScriptableObject.CreateInstance<GearItemInventoryIconSimpleData>();
                iconData.m_Icon = ic;
                UnityEngine.Object.DontDestroyOnLoad(iconData);
                data.m_IconData = iconData;
            }
            try { data.m_PrefabReference = new AssetReferenceGearItem(Guid); }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] could not set the prefab reference of " + ItemName + ": " + e.Message); }
            data.m_MaxHP = 100f;
            data.m_DailyHPDecay = 0f;
            UnityEngine.Object.DontDestroyOnLoad(data);
            gear.m_GearItemData = data;

            prefabGo = go;
            prefabGear = gear;
            MelonLoader.MelonLogger.Msg("[Camper] item " + ItemName + " ready (cloned from " + baseName + ").");
        }

        /// <summary>A live copy (in the world, or under 'parent'). Null if the item is not available.</summary>
        public GearItem Spawn(Transform parent = null)
        {
            if (GetPrefab() == null) return null;
            GameObject inst = UnityEngine.Object.Instantiate(prefabGo);
            inst.name = ItemName;
            if (parent != null) inst.transform.SetParent(parent, false);
            inst.SetActive(true);
            GearItem gi = inst.GetComponent<GearItem>();
            try { gi.ManualStart(); } catch (Exception) { }
            return gi;
        }

        public bool GiveToPlayer()
        {
            try
            {
                GearItem gi = Spawn();
                if (gi == null) return false;
                PlayerManager pm = GameManager.GetPlayerManagerComponent();
                if (pm != null) pm.AddItemToPlayerInventory(gi, false, true);
                else GameManager.GetInventoryComponent().AddGear(gi, true);
                return true;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] could not put " + ItemName + " in the inventory: " + e.Message); return false; }
        }

        Il2CppSystem.Collections.Generic.List<GearItem> InInventory()
        {
            var list = new Il2CppSystem.Collections.Generic.List<GearItem>();
            Inventory inv = GameManager.GetInventoryComponent();
            if (inv == null || inv.m_Items == null) return list;
            var items = inv.m_Items;
            for (int i = 0; i < items.Count; i++)
            {
                GearItemObject w = items[i];
                if (w == null) continue;
                GearItem g = w.m_GearItem;
                if (g == null || !Is(g)) continue;
                InProgressCraftItem ip = null;
                try { ip = g.GetComponent<InProgressCraftItem>(); } catch (Exception) { }
                if (ip != null && ip.ProgressHasStarted() && !ip.IsProgressComplete()) continue;      // half-finished: not usable yet
                list.Add(g);
            }
            return list;
        }

        public int CountInInventory()
        {
            try { return InInventory().Count; }
            catch (Exception) { return 0; }
        }

        public bool TakeOne()
        {
            try
            {
                var l = InInventory();
                if (l.Count == 0) return false;
                GameManager.GetInventoryComponent().DestroyGear(l[0]);
                return true;
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] could not take " + ItemName + ": " + e.Message); return false; }
        }
    }

    /// <summary>
    /// The items of the motorhome and their recipes:
    /// - Motorhome body kit: at the workbench, from reclaimed wood (boards), scrap metal (sheets, frame and fittings) and cloth
    ///   (insulation and seals), with tools, many hours of work (can be split in several sessions).
    /// </summary>
    internal static class CamperKit
    {
        internal static readonly string[] BaseCandidates = { "GEAR_ScrapMetal", "GEAR_Hinge", "GEAR_Rope", "GEAR_Charcoal" };
        internal const string KitBlueprint = "BLUEPRINT_WV_Camper";

        public static readonly ModGear Kit = new ModGear("GEAR_WV_CamperKit", "3f0c4a1e7b2d4c0e9a6b5d8c2e1f4a70",
            () => L.T("Carrocería de casa rodante", "Motorhome body kit"),
            () => L.T("Paneles, marcos, aislación y herrajes para armar una casa rodante sobre una camioneta (no sirve para autos). Acercate a una camioneta, abrí el capó y elegí \"Instalar casa rodante\" en el menú del motor.",
                      "Panels, frames, insulation and fittings to build a motorhome on a truck (not on cars). Go to a truck, open the hood and choose \"Install motorhome\" in the engine menu."),
            CamperGeo.Kit, CamperArt.ExtMat, CamperArt.Icon, () => Cfg.CamperKitKg.Value, new Vector3(0.92f, 0.45f, 0.64f));

        // The box of nails of 1.2.0 - 1.3.3: no longer craftable nor used (the game has no nails of its own; the recipe takes
        // scrap metal instead). Still defined so boxes already in a save load fine.
        public static readonly ModGear Nails = new ModGear("GEAR_WV_NailBox", "9b27d5e04c8a4f1fb3e6a2c71d0e5b38",
            () => L.T("Caja de clavos", "Box of nails"),
            () => L.T("Clavos forjados a mano con chatarra. Ya no hacen falta para la carrocería de la casa rodante.",
                      "Nails forged by hand from scrap metal. No longer needed for the motorhome body kit."),
            CamperGeo.NailBox, CamperArt.NailsMat, CamperArt.NailsIcon, () => Cfg.NailsKg.Value, new Vector3(0.17f, 0.08f, 0.12f));

        static readonly ModGear[] all = { Kit, Nails };

        public static ModGear Of(GearItem gi) { foreach (ModGear g in all) if (g.Is(gi)) return g; return null; }
        public static ModGear Named(string n) { foreach (ModGear g in all) if (n == g.ItemName) return g; return null; }
        public static ModGear ByGuid(string guid) { foreach (ModGear g in all) if (guid == g.Guid) return g; return null; }
        public static bool IsKit(GearItem gi) { return Of(gi) != null; }

        static GameObject parkHolder;
        static readonly System.Collections.Generic.Dictionary<string, GearItem> parked = new System.Collections.Generic.Dictionary<string, GearItem>();

        /// <summary>A copy of a game item, parked asleep (only used as a template / ingredient). LoadGearItemPrefab does not exist since game 2.58.</summary>
        internal static GearItem Vanilla(string name)
        {
            GearItem g;
            if (parked.TryGetValue(name, out g) && g != null) return g;
            try
            {
                GearItem inst = GearItem.InstantiateGearItem(name);
                if (inst == null) return null;
                if (parkHolder == null) { parkHolder = new GameObject("WV_VanillaHolder"); UnityEngine.Object.DontDestroyOnLoad(parkHolder); }
                inst.gameObject.name = name;
                inst.transform.SetParent(parkHolder.transform, false);
                inst.gameObject.SetActive(false);
                parked[name] = inst;
                return inst;
            }
            catch (Exception) { return null; }
        }

        // ------------------------------------------------------------------ recipes

        static bool kitDone, gaveUp;
        static float nextTry;
        static int attempts;

        /// <summary>Every frame (cheap): adds the recipes once the game's blueprints are loaded.</summary>
        internal static void Tick()
        {
            if (kitDone || gaveUp || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 3f;
            try
            {
                if (GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive()) return;
                BlueprintManager bm = BlueprintManager.s_Instance;
                if (bm == null || !bm.m_IsInitialized || bm.m_AllBlueprints == null || bm.m_AllBlueprints.Count == 0) return;
                foreach (BlueprintData b in bm.m_AllBlueprints)
                {
                    if (b == null) continue;
                    if (b.name == KitBlueprint) kitDone = true;
                }
                attempts++;
                if (!kitDone) kitDone = RegisterKit(bm);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] recipes: " + e); }
            if (attempts >= 10 && !kitDone) { gaveUp = true; MelonLoader.MelonLogger.Error("[Camper] the motorhome recipes could not be added (see the messages above)."); }
        }

        static BlueprintData Template(BlueprintManager bm, CraftingLocation where)
        {
            foreach (BlueprintData b in bm.m_AllBlueprints)
            {
                if (b == null || b.m_CraftedResultGear == null || b.name.StartsWith("BLUEPRINT_WV_")) continue;
                if (b.m_RequiredCraftingLocation == where && b.m_CraftingResultType == CraftingResult.StandardGear) return b;
            }
            return null;
        }

        static ToolsItem Tool(params string[] names)
        {
            foreach (string n in names)
            {
                GearItem g = Vanilla(n);
                ToolsItem t = g != null ? g.GetComponent<ToolsItem>() : null;
                if (t != null) return t;
            }
            return null;
        }

        static BlueprintData NewBlueprint(BlueprintData template, string name, GearItem result, int minutes, object[] gear)
        {
            BlueprintData bp = UnityEngine.Object.Instantiate(template);
            bp.name = name;
            UnityEngine.Object.DontDestroyOnLoad(bp);
            Type t = typeof(BlueprintData);
            SetArray(bp, t, "m_RequiredGear", gear);
            SetArray(bp, t, "m_RequiredPowder", new object[0]);
            SetArray(bp, t, "m_RequiredLiquid", new object[0]);
            bp.m_CraftedResultGear = result;
            bp.m_CraftedResultCount = 1;
            bp.m_CraftingResultType = CraftingResult.StandardGear;
            bp.m_DurationMinutes = minutes;
            bp.m_XPModesToDisable = new Il2CppSystem.Collections.Generic.List<ExperienceModeType>();
            bp.m_AppearsInStoryOnly = false;
            bp.m_AppearsInSurvivalOnly = false;
            bp.m_Locked = false;
            bp.m_IgnoreLockInSurvival = true;
            bp.m_UsesPhoto = false;
            return bp;
        }

        static bool RegisterKit(BlueprintManager bm)
        {
            GearItem kit = Kit.GetPrefab();
            if (kit == null) { MelonLoader.MelonLogger.Error("[Camper] kit recipe: the mod's items are not available."); return false; }
            GearItem metal = Vanilla("GEAR_ScrapMetal"), wood = Vanilla("GEAR_ReclaimedWoodB"), cloth = Vanilla("GEAR_Cloth");
            ToolsItem tools = Tool("GEAR_SimpleTools", "GEAR_HighQualityTools");
            if (metal == null || wood == null || cloth == null || tools == null)
            {
                MelonLoader.MelonLogger.Error("[Camper] kit recipe: ingredient missing: scrap metal=" + (metal != null) + ", reclaimed wood=" + (wood != null) + ", cloth=" + (cloth != null) + ", tools=" + (tools != null));
                return false;
            }
            BlueprintData bench = Template(bm, CraftingLocation.Workbench);
            if (bench == null) { MelonLoader.MelonLogger.Error("[Camper] no workbench recipe to copy."); return false; }
            int nw = Mathf.Max(1, Cfg.CamperWood.Value), nm = Mathf.Max(1, Cfg.CamperMetal.Value), nc = Mathf.Max(1, Cfg.CamperCloth.Value);
            BlueprintData bp = NewBlueprint(bench, KitBlueprint, kit, Mathf.RoundToInt(TotalHours * 60f),
                new[] { Req(wood, nw), Req(metal, nm), Req(cloth, nc) });
            bp.m_RequiredCraftingLocation = CraftingLocation.Workbench;
            bp.m_RequiredTool = tools;
            bp.m_OptionalTools = new Il2CppReferenceArray<ToolsItem>(0);
            bp.m_FilteredOptionalTools = new Il2CppSystem.Collections.Generic.List<ToolsItem>();
            bm.m_AllBlueprints.Add(bp);
            MelonLoader.MelonLogger.Msg("[Camper] recipe added at the workbench: motorhome kit = " + nw + "x reclaimed wood + " + nm + "x scrap metal + " + nc + "x cloth + " + tools.name + ", " + TotalHours.ToString("0.#") + " h");
            return true;
        }

        static object Req(GearItem item, int count)
        {
            Type bpType = typeof(BlueprintData);
            Type arrType = bpType.GetProperty("m_RequiredGear").PropertyType;
            Type elemType = arrType.GetGenericArguments()[0];
            object e = Activator.CreateInstance(elemType);
            elemType.GetProperty("m_Item").SetValue(e, item);
            elemType.GetProperty("m_Count").SetValue(e, count);
            PropertyInfo units = elemType.GetProperty("m_Units");
            if (units != null) { try { units.SetValue(e, Enum.Parse(units.PropertyType, "Count")); } catch (Exception) { } }
            return e;
        }

        static void SetArray(object target, Type type, string prop, object[] elements)
        {
            PropertyInfo p = type.GetProperty(prop);
            object arr = Activator.CreateInstance(p.PropertyType, new object[] { (long)elements.Length });
            PropertyInfo indexer = p.PropertyType.GetProperty("Item", new[] { typeof(int) });
            for (int i = 0; i < elements.Length; i++) indexer.SetValue(arr, elements[i], new object[] { i });
            p.SetValue(target, arr);
        }

        // ------------------------------------------------------------------ hours of work (kit)
        // The workbench lets you spend a few hours at a time on a long recipe. The runtime item has no half-finished state of its own,
        // so the hours are counted here (saved with the motorhome data) and the kit is handed over when the whole time was spent.

        internal static float TotalHours { get { return Mathf.Clamp(Cfg.CamperCraftHours.Value, 0.5f, 96f); } }
        static float sessionHours;

        internal static void SessionStarted(float hours) { sessionHours = hours; }

        static void Credit(float hours, string why)
        {
            if (hours <= 0f) return;
            string slot = Persistence.Slot();
            float h = CamperStore.CraftHours(slot) + hours;
            CamperStore.SetCraftHours(slot, h);
            MelonLoader.MelonLogger.Msg("[Camper] crafting " + why + ": +" + hours.ToString("0.00") + " h, total " + h.ToString("0.00") + " / " + TotalHours.ToString("0.00") + " h");
        }

        internal static void SessionFinished() { Credit(sessionHours, "session finished"); sessionHours = 0f; }
        internal static void SessionInterrupted(float hours) { Credit(hours, "session cancelled"); sessionHours = 0f; }

        /// <summary>A moment after a kit session ended: gives the kit if the time is complete (unless the game already did).</summary>
        internal static void AfterKitSession(int before)
        {
            string slot = Persistence.Slot();
            int after = Kit.CountInInventory();
            if (after > before) { CamperStore.SetCraftHours(slot, 0f); return; }      // the game handed it over itself
            float h = CamperStore.CraftHours(slot);
            if (h + 0.01f >= TotalHours)
            {
                if (Kit.GiveToPlayer()) { CamperStore.SetCraftHours(slot, 0f); Message(Kit.Name + L.T(" lista: está en tu inventario.", " is ready: it is in your inventory.")); }
                else MelonLoader.MelonLogger.Error("[Camper] the crafted kit could not be put in the inventory.");
            }
            else
            {
                int pct = Mathf.Clamp(Mathf.FloorToInt(h / TotalHours * 100f), 0, 99);
                Message(Kit.Name + ": " + pct + L.T(" % hecho. Volvé al banco de trabajo y dedicale las ", " % done. Go back to the workbench and spend the remaining ") + (TotalHours - h).ToString("0.#") + L.T(" h que faltan.", " h on it."));
            }
        }

        internal static void Message(string t)
        {
            try { HUDMessage.AddMessage(t, false, true); } catch (Exception) { }
        }
    }

    /// <summary>Harmony patches for the mod's items (applied one by one, so a missing method in another game version only skips that patch).</summary>
    internal static class CamperKitPatches
    {
        public static void Apply(HarmonyLib.Harmony h)
        {
            Type ar = typeof(UnityEngine.AddressableAssets.AssetReference);
            P(h, typeof(GearItem), "InstantiateGearItem", new[] { typeof(string) }, "PreByName");
            P(h, typeof(GearItem), "InstantiateGearItem", new[] { ar }, "PreByRef");
            // loading saved items: every overload, by name or by addressables key (their last arguments changed between game versions)
            foreach (MethodInfo m in typeof(GearItem).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (m.Name != "InstantiateAndDeserializeGearItem") continue;
                var ps = m.GetParameters();
                if (ps.Length < 3) continue;
                string pre = ps[0].ParameterType == typeof(string) ? "PreByNameData" : ar.IsAssignableFrom(ps[0].ParameterType) ? "PreByRefData" : null;
                if (pre == null) continue;
                try { h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(CamperKitPatches).GetMethod(pre, BindingFlags.Public | BindingFlags.Static))); }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] patch InstantiateAndDeserializeGearItem: " + e.Message); }
            }
            P(h, typeof(Panel_Crafting), "OnCraftingSuccess", new Type[0], "PreCraftSuccess");
            P(h, typeof(CraftingOperation), "StartCrafting", null, "PreCraftStart");
            P(h, typeof(CraftingOperation), "HandleInterrupt", null, "PreCraftInterrupt");
            Post(h, typeof(PlayerManager), "IsHitPointOutOfBounds", "PostOutOfBounds");
            Post(h, typeof(PlayerManager), "DoPositionCheck", "PostPositionCheck");
        }

        static void Post(HarmonyLib.Harmony h, Type type, string method, string post)
        {
            try
            {
                const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                MethodInfo orig = null;
                foreach (MethodInfo m in type.GetMethods(F)) if (m.Name == method) { orig = m; break; }
                if (orig == null) { MelonLoader.MelonLogger.Warning("[Camper] patch target missing: " + type.Name + "." + method); return; }
                h.Patch(orig, postfix: new HarmonyLib.HarmonyMethod(typeof(CamperKitPatches).GetMethod(post, BindingFlags.Public | BindingFlags.Static)));
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] patch " + type.Name + "." + method + ": " + e.Message); }
        }

        /// <summary>The motorhome's room is beside the interior scene's own building: never "out of bounds" for placing things.</summary>
        public static void PostOutOfBounds(RaycastHit hit, ref bool __result)
        {
            try { if (__result && ModRef.Instance != null && ModRef.Instance.CamperPointInRoom(hit.point)) __result = false; }
            catch (Exception) { }
        }

        /// <summary>Diagnostics only: what the game answers when placing something in the room.</summary>
        public static void PostPositionCheck(PlayerManager __instance, MeshLocationCategory __result)
        {
            try { if (ModRef.Instance != null) ModRef.Instance.CamperPlacementResult(__instance, __result); }
            catch (Exception) { }
        }

        static void P(HarmonyLib.Harmony h, Type type, string method, Type[] args, string pre)
        {
            try
            {
                const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                MethodInfo orig = null;
                if (args != null) orig = type.GetMethod(method, F, null, args, null);
                else foreach (MethodInfo m in type.GetMethods(F)) if (m.Name == method) { orig = m; break; }
                if (orig == null) { MelonLoader.MelonLogger.Warning("[Camper] patch target missing: " + type.Name + "." + method); return; }
                h.Patch(orig, prefix: new HarmonyLib.HarmonyMethod(typeof(CamperKitPatches).GetMethod(pre, BindingFlags.Public | BindingFlags.Static)));
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] patch " + type.Name + "." + method + ": " + e.Message); }
        }

        public static bool PreByName(object[] __args, ref GearItem __result)
        {
            try
            {
                ModGear g = __args[0] is string n ? CamperKit.Named(n) : null;
                if (g == null) return true;
                __result = g.Spawn();
                return __result == null;
            }
            catch (Exception) { return true; }
        }

        public static bool PreByNameData(object[] __args, ref GearItem __result)
        {
            try
            {
                ModGear g = __args[0] is string n ? CamperKit.Named(n) : null;
                if (g == null) return true;
                __result = g.Spawn(__args[2] as Transform);
                return __result == null;
            }
            catch (Exception) { return true; }
        }

        static ModGear OurRef(object o)
        {
            var r = o as UnityEngine.AddressableAssets.AssetReference;
            return r != null ? CamperKit.ByGuid(r.AssetGUID) : null;
        }

        public static bool PreByRef(object[] __args, ref GearItem __result)
        {
            try
            {
                ModGear g = OurRef(__args[0]);
                if (g == null) return true;
                __result = g.Spawn();
                return __result == null;
            }
            catch (Exception) { return true; }
        }

        public static bool PreByRefData(object[] __args, ref GearItem __result)
        {
            try
            {
                ModGear g = OurRef(__args[0]);
                if (g == null) return true;
                __result = g.Spawn(__args[2] as Transform);
                return __result == null;
            }
            catch (Exception) { return true; }
        }

        public static void PreCraftSuccess(Panel_Crafting __instance)
        {
            try
            {
                BlueprintData bp = __instance.SelectedBPI;
                if (bp == null) return;
                if (bp.name == CamperKit.KitBlueprint)
                {
                    int before = CamperKit.Kit.CountInInventory();
                    CamperKit.SessionFinished();
                    ModRef.Later(1.0f, () => CamperKit.AfterKitSession(before));
                }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] crafting success: " + e.Message); }
        }

        public static void PreCraftStart(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 6) return;
                BlueprintData bp = __args[2] as BlueprintData;
                if (bp == null || bp.name != CamperKit.KitBlueprint) return;
                float hours = Convert.ToSingle(__args[5]);
                MelonLoader.MelonLogger.Msg("[Camper] crafting started: " + hours.ToString("0.##") + " h of work");
                CamperKit.SessionStarted(hours);
            }
            catch (Exception) { }
        }

        public static void PreCraftInterrupt(CraftingOperation __instance)
        {
            try
            {
                BlueprintData bp = __instance.Blueprint;
                if (bp == null || bp.name != CamperKit.KitBlueprint) return;
                float dur = __instance.m_RealTimeDuration;
                float frac = dur > 0.01f ? Mathf.Clamp01(__instance.m_RealTimeElapsed / dur) : 0f;
                CamperKit.SessionInterrupted(__instance.m_HoursToSpendCrafting * frac);
            }
            catch (Exception) { }
        }
    }
}
