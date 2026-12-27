using HarmonyLib;
using KMod;
using TUNING;
using UnityEngine;
using static STRINGS.UI;

namespace CompactSuitDocks
{
    public sealed class Mod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterBuilding
    {
        private static void Prefix()
        {
            const string key = "STRINGS.BUILDINGS.PREFABS.COMPACTATMOSUITDOCK.";
            Strings.Add(key + "NAME", FormatAsLink("Compact Atmo Suit Dock", CompactDockConfig.ID.ToUpperInvariant()));
            Strings.Add(key + "DESC", "A compact atmo suit dock can charge up to ten suits simultaneously.");
            Strings.Add(key + "EFFECT",
                $"Stores up to ten {FormatAsLink("Atmo Suits", "ATMO_SUIT")} and refuels them with {FormatAsLink("Oxygen", "OXYGEN")}.\n\n" +
                $"Empties suits of {FormatAsLink("Polluted Water", "DIRTYWATER")}.\n\n" +
                $"Build next to an {FormatAsLink("Atmo Suit Checkpoint", "SUITMARKER")} to make Duplicants change into suits when passing by.");
            ModUtil.AddBuildingToPlanScreen("Equipment", CompactDockConfig.ID,
                BUILDINGS.PLANSUBCATEGORYSORTING[SuitLockerConfig.ID], SuitLockerConfig.ID);
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class RegisterResearch
    {
        private static void Postfix(Db __instance)
        {
            var tech = __instance.Techs.TryGetTechForTechItem(SuitLockerConfig.ID);
            if (tech != null && !tech.unlockedItemIDs.Contains(CompactDockConfig.ID))
                tech.AddUnlockedItemIDs(CompactDockConfig.ID);
        }
    }

    public sealed class CompactDockConfig : IBuildingConfig
    {
        public const string ID = "CompactAtmoSuitDock";

        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(ID, 1, 3, "changingarea_kanim",
                30, 30f, new[] { BUILDINGS.CONSTRUCTION_MASS_KG.TIER2[0] * DockRules.Count },
                MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.OnFloor,
                BUILDINGS.DECOR.BONUS.TIER1, NOISE_POLLUTION.NONE);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = DockRules.PeakWatts;
            def.InputConduitType = ConduitType.Gas;
            def.UtilityInputOffset = new CellOffset(0, 0);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.SuitIDs, ID);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            // The first slot doubles as the grid-visible SuitLocker. The vanilla
            // template uses AddOrGet, so it reuses this slot and creates the inlet.
            go.AddComponent<DockSlot>();
            new SuitLockerConfig().ConfigureBuildingTemplate(go, prefab_tag);
            go.GetComponent<AnimTileable>().tags = new Tag[] { ID, SuitLockerConfig.ID, SuitMarkerConfig.ID };
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            new SuitLockerConfig().DoPostConfigureComplete(go);
            for (int i = 1; i < DockRules.Count; i++)
            {
                go.AddComponent<Storage>().storageID = new Tag(ID + i);
                go.AddComponent<DockSlot>().OutfitTags = new[] { GameTags.AtmoSuit };
            }
            go.AddOrGet<SuitLocker.ReturnSuitWorkable>();
            go.AddOrGet<DockBank>();
        }
    }
}
