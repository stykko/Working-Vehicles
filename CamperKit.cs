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
    ///   (insulation and seals), with tools, many hours of work (all at once or in several sessions).
    /// </summary>
    internal static class CamperKit
    {
        internal static readonly string[] BaseCandidates = { "GEAR_ScrapMetal", "GEAR_Hinge", "GEAR_Rope", "GEAR_Charcoal" };
        internal const string KitBlueprint = "BLUEPRINT_WV_Camper", BusKitBlueprint = "BLUEPRINT_WV_BusCamper";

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

        /// <summary>The prison bus's motorhome: a door in the cage behind the driver that leads to a large empty room. A quarter more materials than the truck's, the same hours of work and weight.</summary>
        public static readonly ModGear BusKit = new ModGear("GEAR_WV_BusCamperKit", "c81e4b7d2a9f4e05b3d6a17c95e2f048",
            () => L.T("Kit de casa rodante para bus de prisión", "Prison bus motorhome kit"),
            () => L.T("Una puerta nueva, paneles, aislación y herrajes para convertir el bus de prisión en una casa rodante grande y vacía. Acercate al bus, abrí el capó y elegí \"Instalar casa rodante\" en el menú del motor: la puerta queda en la reja detrás del conductor.",
                      "A new door, panels, insulation and fittings to turn the prison bus into a large, empty motorhome. Go to the bus, open the hood and choose \"Install motorhome\" in the engine menu: the door goes in the cage behind the driver."),
            CamperGeo.Kit, CamperArt.ExtMat, CamperArt.Icon, () => Cfg.CamperKitKg.Value, new Vector3(0.92f, 0.45f, 0.64f));

        static readonly ModGear[] all = { Kit, BusKit, Nails };

        /// <summary>The kit of the recipe at work (the truck's or the bus's): set when the game asks about a recipe of the mod.</summary>
        internal static ModGear active = Kit;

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

        static bool kitDone, busDone, gaveUp;
        static float nextTry;
        static int attempts;

        /// <summary>Every frame (cheap): adds the recipes once the game's blueprints are loaded.</summary>
        internal static void Tick()
        {
            if (gaveUp || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 3f;
            try
            {
                if (GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive()) { debtSlot = null; return; }
                if (kitDone && busDone) { PayDebt(); return; }
                BlueprintManager bm = BlueprintManager.s_Instance;
                if (bm == null || !bm.m_IsInitialized || bm.m_AllBlueprints == null || bm.m_AllBlueprints.Count == 0) return;
                foreach (BlueprintData b in bm.m_AllBlueprints)
                {
                    if (b == null) continue;
                    if (b.name == KitBlueprint) kitDone = true;
                    if (b.name == BusKitBlueprint) busDone = true;
                }
                attempts++;
                if (!kitDone) kitDone = RegisterKit(bm, Kit, KitBlueprint, 1, 1f);
                if (kitDone && !busDone) busDone = RegisterKit(bm, BusKit, BusKitBlueprint, 1.25f, 1f);      // same hours as the truck's (the user)
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] recipes: " + e); }
            if (attempts >= 10 && !(kitDone && busDone)) { gaveUp = true; MelonLoader.MelonLogger.Error("[Camper] the motorhome recipes could not be added (see the messages above)."); }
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

        static bool RegisterKit(BlueprintManager bm, ModGear which, string bpName, float times, float hoursTimes)
        {
            GearItem kit = which.GetPrefab();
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
            int nw = Mathf.RoundToInt(Mathf.Max(1, Cfg.CamperWood.Value) * times), nm = Mathf.RoundToInt(Mathf.Max(1, Cfg.CamperMetal.Value) * times), nc = Mathf.RoundToInt(Mathf.Max(1, Cfg.CamperCloth.Value) * times);
            BlueprintData bp = NewBlueprint(bench, bpName, kit, Mathf.RoundToInt(TotalHours * hoursTimes * 60f),
                new[] { Req(wood, nw), Req(metal, nm), Req(cloth, nc) });
            bp.m_RequiredCraftingLocation = CraftingLocation.Workbench;
            bp.m_RequiredTool = tools;
            bp.m_RequiresLight = false;                  // many hours at a time: nightfall must not cut it
            bp.m_OptionalTools = new Il2CppReferenceArray<ToolsItem>(0);
            bp.m_FilteredOptionalTools = new Il2CppSystem.Collections.Generic.List<ToolsItem>();
            bm.m_AllBlueprints.Add(bp);
            MelonLoader.MelonLogger.Msg("[Camper] recipe added at the workbench: " + which.ItemName + " = " + nw + "x reclaimed wood + " + nm + "x scrap metal + " + nc + "x cloth + " + tools.name + ", " + (TotalHours * hoursTimes).ToString("0.#") + " h");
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

        // ------------------------------------------------------------------ the work at the bench (kit)
        // The game does it all: it shortens the time with good tools (24 h -> 18 h), takes the materials in proportion to the hours worked
        // and keeps a half-made kit (with its percentage, saved with the item) to go on later. So never count hours here: up to 1.8.5 the
        // mod did, and asked for 6 more hours after the game had finished. The selector starts at the whole time left.

        internal static float TotalHours { get { return Mathf.Clamp(Cfg.CamperCraftHours.Value, 0.5f, 96f); } }

        internal static int neededMinutes;          // what the game asks for the whole work, with the tools and bench in use
        internal static bool whole;                 // the session covers all the work left

        internal static bool IsKitRecipe(BlueprintData bp)
        {
            try
            {
                if (bp == null) return false;
                if (bp.name == BusKitBlueprint) { active = BusKit; return true; }
                if (bp.name == KitBlueprint) { active = Kit; return true; }
                return false;
            }
            catch (Exception) { return false; }
        }

        internal static void SessionStarted(float hours)
        {
            whole = neededMinutes > 0 && hours * 60f >= neededMinutes - 1f;
            MelonLoader.MelonLogger.Msg("[Camper] crafting started: " + hours.ToString("0.##") + " h of " + (neededMinutes / 60f).ToString("0.##") + " h (whole work: " + whole + ")");
        }

        /// <summary>The session ended. The game hands the kit over itself (to the pack or to the bench's container); if it did not, the mod does.</summary>
        internal static void SessionFinished(bool handedOver, InProgressCraftItem half)
        {
            bool give = whole && !handedOver;
            MelonLoader.MelonLogger.Msg("[Camper] crafting finished (whole work: " + whole + ", handed over by the game: " + handedOver + ")");
            whole = false;
            if (!give) { if (!handedOver) TellProgress(half); return; }
            if (active.GiveToPlayer()) Message(active.Name + L.T(" lista: está en tu inventario.", " is ready: it is in your inventory."));
            else MelonLoader.MelonLogger.Error("[Camper] the crafted kit could not be put in the inventory.");
        }

        /// <summary>The kit is half made: how much, and that it can be continued.</summary>
        internal static void TellProgress(InProgressCraftItem half)
        {
            if (half == null || half.IsProgressComplete() || !half.ProgressHasStarted()) return;
            int pct = Mathf.Clamp(Mathf.FloorToInt(half.m_PercentComplete), 0, 99);
            MelonLoader.MelonLogger.Msg("[Camper] half-made kit: " + half.m_PercentComplete.ToString("0.0") + " %");
            Message(active.Name + ": " + pct + L.T(" % hecho. Podés seguir en el banco de trabajo cuando quieras.", " % done. You can go on at the workbench whenever you want."));
        }

        static float debtT;
        static string debtSlot;

        /// <summary>
        /// Up to 1.8.5 the mod counted 24 hours by itself: with good tools the game finished (and charged every material) in 18, and
        /// the player was told to craft 6 more. Whoever was left like that has already paid for the kit: it is given when the game loads.
        /// </summary>
        static void PayDebt()
        {
            string slot = Persistence.Slot();
            if (string.IsNullOrEmpty(slot) || slot != debtSlot) { debtSlot = slot; debtT = Time.unscaledTime + 8f; return; }
            if (Time.unscaledTime < debtT) return;
            debtT = Time.unscaledTime + 5f;
            float h = CamperStore.CraftHours(slot);
            if (h <= 0f) return;
            Inventory inv = GameManager.GetInventoryComponent();
            if (inv == null || inv.m_Items == null || inv.m_Items.Count == 0) return;      // not loaded yet
            if (h >= TotalHours * 0.7f)
            {
                if (!Kit.GiveToPlayer()) return;
                Message(Kit.Name + L.T(" lista: está en tu inventario (te faltaba por un error de la versión anterior).", " is ready: it is in your inventory (an error of the previous version kept it from you)."));
            }
            MelonLoader.MelonLogger.Msg("[Camper] hours of an older version: " + h.ToString("0.##") + " of " + TotalHours.ToString("0.##") + (h >= TotalHours * 0.7f ? ": kit given" : ": cleared"));
            CamperStore.SetCraftHours(slot, 0f);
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
                if (ps.Length < 3 || ps[1].ParameterType == typeof(string)) continue;      // the text versions read the data and call the others
                string pre = ps[0].ParameterType == typeof(string) ? "PreByNameData" : ar.IsAssignableFrom(ps[0].ParameterType) ? "PreByRefData" : null;
                if (pre == null) continue;
                try { h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(CamperKitPatches).GetMethod(pre, BindingFlags.Public | BindingFlags.Static))); }
                catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] patch InstantiateAndDeserializeGearItem: " + e.Message); }
            }
            // what is crafted is created from its addressables key, which the mod's items do not have in the game's files
            P(h, typeof(PlayerManager), "InstantiateItemInPlayerInventory", new[] { typeof(AssetReferenceGearItem), typeof(int), typeof(float), typeof(PlayerManager.InventoryInstantiateFlags) }, "PreGiveByRef");
            P(h, typeof(CraftingOperation), "ConsumeMaterialsUsedForCrafting", null, "PreConsume");
            P(h, typeof(Panel_Crafting), "OnCraftingSuccess", new Type[0], "PreCraftSuccess");
            P(h, typeof(CraftingOperation), "StartCrafting", null, "PreCraftStart");
            P(h, typeof(Panel_Crafting), "CraftingStart", new Type[0], "PrePanelStart");
            Post(h, typeof(CraftingRequirementContainer), "RefreshCraftingTimeDisplay", "PostTimeDisplay");
            P(h, typeof(CraftingOperation), "HandleSuccess", null, "PreHandleSuccess");
            Post(h, typeof(CraftingOperation), "HandleSuccess", "PostHandleSuccess");
            P(h, typeof(CraftingOperation), "ApplyCraftingProgress", null, "PreProgress");
            Post(h, typeof(CraftingOperation), "HandleInterrupt", "PostCraftInterrupt");
            Post(h, typeof(PlayerManager), "IsHitPointOutOfBounds", "PostOutOfBounds");
            Post(h, typeof(PlayerManager), "DoPositionCheck", "PostPositionCheck");
            Post(h, typeof(BlueprintDisplayItem), "Setup", "PostRecipeRow");
        }

        /// <summary>The picture in the workbench's list of recipes: the kits have none in the game's files, so their row was empty.</summary>
        public static void PostRecipeRow(BlueprintDisplayItem __instance, BlueprintData bpi)
        {
            try
            {
                ModGear g = bpi == null ? null : bpi.name == CamperKit.KitBlueprint ? CamperKit.Kit : bpi.name == CamperKit.BusKitBlueprint ? CamperKit.BusKit : null;
                if (g != null && __instance.m_Icon != null) __instance.m_Icon.mainTexture = g.Icon;
            }
            catch (Exception) { }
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
                Restore(__result, __args);
                return __result == null;
            }
            catch (Exception) { return true; }
        }

        /// <summary>The saved state of the item (how much of a half-made kit is done, condition, place...). If it cannot be read the item is kept as new.</summary>
        static void Restore(GearItem gi, object[] args)
        {
            if (gi == null) return;
            try
            {
                if (args.Length > 4 && args[4] is Il2CppSystem.Action<GearItem> before) before.Invoke(gi);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] before restoring " + gi.name + ": " + e.Message); }
            try
            {
                var data = args[1] as GearItemSaveDataProxy;
                if (data == null) return;
                gi.Deserialize(data, args.Length > 3 && args[3] is bool fix && fix);
                InProgressCraftItem half = gi.m_InProgressCraftItem;
                if (half != null) MelonLoader.MelonLogger.Msg("[Camper] loaded a half-made " + gi.name + ": " + half.m_PercentComplete.ToString("0.0") + " %");
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] restoring " + gi.name + ": " + e.Message); }
        }

        /// <summary>The game puts something crafted (half made or finished) in the pack: the mod's items are made from the mod's own prefab.</summary>
        public static bool PreGiveByRef(PlayerManager __instance, object[] __args, ref GearItem __result)
        {
            ModGear g;
            try { g = OurRef(__args[0]); if (g == null) return true; }
            catch (Exception) { return true; }
            GearItem made = null;
            try
            {
                GearItem prefab = g.GetPrefab();
                if (prefab != null) made = __instance.InstantiateItemInPlayerInventoryFromPrefab(prefab, (int)__args[1], (float)__args[2], (PlayerManager.InventoryInstantiateFlags)__args[3]);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] creating " + g.ItemName + ": " + e.Message); }
            try
            {
                if (made == null) { made = g.Spawn(); if (made != null) __instance.AddItemToPlayerInventory(made, false, true); }
            }
            catch (Exception e) { MelonLoader.MelonLogger.Error("[Camper] could not create " + g.ItemName + ": " + e.Message); }
            MelonLoader.MelonLogger.Msg("[Camper] " + g.ItemName + " created for the workbench: " + (made != null) + " (" + __args[3] + ")");
            __result = made;
            return false;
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
                Restore(__result, __args);
                return __result == null;
            }
            catch (Exception) { return true; }
        }

        /// <summary>The hours can be chosen, but the selector starts at the whole time left: pressing Craft makes the kit in one go.</summary>
        public static void PostTimeDisplay(CraftingRequirementContainer __instance)
        {
            try
            {
                Panel_Crafting p = __instance.m_OwnerPanel;
                CraftingRequirementTimeSelect s = __instance.m_TimeSelect;
                if (p == null || s == null || !CamperKit.IsKitRecipe(p.SelectedBPI) || !s.IsEnabled()) return;
                s.m_DisplayedCraftingTime = s.m_TotalCraftingTime;
                s.Refresh();
            }
            catch (Exception) { }
        }

        public static void PrePanelStart(Panel_Crafting __instance)
        {
            try
            {
                CamperKit.neededMinutes = 0;
                if (!CamperKit.IsKitRecipe(__instance.SelectedBPI)) return;
                CamperKit.neededMinutes = __instance.GetFinalCraftingTimeWithAllModifiers();
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] crafting time: " + e.Message); }
        }

        public static void PreCraftStart(CraftingOperation __instance, object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 6) return;
                if (!CamperKit.IsKitRecipe(__args[2] as BlueprintData)) return;
                __instance.m_LastCraftedItem = null;                 // to know, at the end, whether this session handed something over
                CamperKit.SessionStarted(Convert.ToSingle(__args[5]));
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] crafting start: " + e.Message); }
        }

        public static void PreCraftSuccess(Panel_Crafting __instance)
        {
            try
            {
                if (!CamperKit.IsKitRecipe(__instance.SelectedBPI)) return;
                CraftingOperation op = __instance.m_CraftingOperation;
                if (op == null) return;
                CamperKit.SessionFinished(op.LastCraftedItem != null, op.CurrentWorkInProgress);
            }
            catch (Exception e) { MelonLoader.MelonLogger.Warning("[Camper] crafting success: " + e.Message); }
        }

        /// <summary>Cut short: what was done stays in the half-made kit (the game keeps it, with the materials already used).</summary>
        public static void PostCraftInterrupt(CraftingOperation __instance)
        {
            try { if (CamperKit.IsKitRecipe(__instance.Blueprint)) CamperKit.TellProgress(__instance.CurrentWorkInProgress); }
            catch (Exception) { }
        }

        /// <summary>Safety: with nowhere to keep the progress (no half-made kit) a partial session takes no materials.</summary>
        public static bool PreConsume(CraftingOperation __instance)
        {
            try
            {
                if (!CamperKit.IsKitRecipe(__instance.Blueprint) || CamperKit.whole || __instance.CurrentWorkInProgress != null) return true;
                MelonLoader.MelonLogger.Error("[Camper] there is no half-made kit to keep the progress: no materials taken.");
                CamperKit.Message(CamperKit.active.Name + L.T(": no se pudo guardar lo avanzado. No gastaste materiales; hacela de una sola vez.", ": the progress could not be kept. No materials were used; craft it in one go."));
                return false;
            }
            catch (Exception) { return true; }
        }

        /// <summary>A session of all the time left always completes the kit, whatever the rounding of the hours.</summary>
        public static void PreProgress(CraftingOperation __instance, ref float __0)
        {
            try { if (CamperKit.whole && finishing && CamperKit.IsKitRecipe(__instance.Blueprint)) __0 = Mathf.Max(__0, 1000f); }     // the game caps it at 100 %
            catch (Exception) { }
        }

        static bool finishing;
        public static void PreHandleSuccess() { finishing = true; }
        public static void PostHandleSuccess() { finishing = false; }
    }
}
