using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace PsycasterLevel10;

public static class PCL10_PsytrainerTrade
{
    public static readonly int[] MarketValues = { 1000, 2000, 3500, 5000, 7500, 10000, 15000, 20000, 30000, 50000 };
    // Weights apply to whole levels, independent of how many abilities a level has.
    public static readonly float[] LevelWeights = { 100f, 75f, 55f, 40f, 28f, 18f, 11f, 6f, 3f, 1f };
    public const string TradeTag = "PCL10_Psytrainer";

    public static AbilityDef? AbilityFor(ThingDef def)
    {
        var ability = def?.GetCompProperties<CompProperties_UseEffect_GainAbility>()?.ability;
        return ability != null && !string.IsNullOrEmpty(ability.defName) && ability.IsPsycast &&
            PCL10_AP12AI.Own(ability) && def!.defName == "Psytrainer_" + ability.defName &&
            ability.level >= 1 && ability.level <= 10 ? ability : null;
    }
}

// Decorate the game's implied definitions before registration/resolution; never create duplicates.
[HarmonyPatch(typeof(ThingDefGenerator_Neurotrainer), nameof(ThingDefGenerator_Neurotrainer.ImpliedThingDefs), new[] { typeof(bool) })]
public static class Patch_PCL10_PsytrainerDefinitions
{
    public static IEnumerable<ThingDef> Postfix(IEnumerable<ThingDef> __result)
    {
        foreach (var def in __result)
        {
            var ability = PCL10_PsytrainerTrade.AbilityFor(def);
            if (ability != null)
            {
                def.statBases ??= new List<StatModifier>();
                def.statBases.RemoveAll(s => s.stat == StatDefOf.MarketValue);
                def.statBases.Add(new StatModifier { stat = StatDefOf.MarketValue,
                    value = PCL10_PsytrainerTrade.MarketValues[ability.level - 1] });
                // Keep the normal category and use effects, but remove the unweighted exotic pool.
                def.tradeTags ??= new List<string>();
                def.tradeTags.Remove("ExoticMisc");
                if (!def.tradeTags.Contains(PCL10_PsytrainerTrade.TradeTag))
                    def.tradeTags.Add(PCL10_PsytrainerTrade.TradeTag);
            }
            yield return def;
        }
    }
}

[HarmonyPatch(typeof(DefGenerator), nameof(DefGenerator.GenerateImpliedDefs_PreResolve), new[] { typeof(bool) })]
public static class Patch_PCL10_PsytrainerCategoryStock
{
    private static readonly FieldInfo ExcludedDefs =
        AccessTools.Field(typeof(StockGenerator_Category), "excludedThingDefs");

    public static void Postfix()
    {
        if (ExcludedDefs == null || ExcludedDefs.FieldType != typeof(List<ThingDef>))
        {
            Log.Warning("[PCL10/AP13.4/TRAINER] Category stock exclusion field unavailable; no foreign stock generator modified.");
            return;
        }
        var own = DefDatabase<ThingDef>.AllDefs.Where(d => PCL10_PsytrainerTrade.AbilityFor(d) != null).ToList();
        // Category stock does not call HandlesThingDef when generating. Use its actual exclusion list.
        // Preserve all existing exclusions and vanilla psytrainers, including on XML hot reload.
        foreach (var trader in DefDatabase<TraderKindDef>.AllDefs)
        foreach (var generator in (trader.stockGenerators ?? new List<StockGenerator>()).OfType<StockGenerator_Category>())
        {
            var excluded = (List<ThingDef>?)ExcludedDefs.GetValue(generator) ?? new List<ThingDef>();
            foreach (var def in own)
                if (!excluded.Contains(def)) excluded.Add(def);
            ExcludedDefs.SetValue(generator, excluded);
        }
    }
}

public sealed class StockGenerator_PCL10Psytrainers : StockGenerator
{
    public override bool HandlesThingDef(ThingDef def) =>
        PCL10_PsytrainerTrade.AbilityFor(def) != null && def.tradeability != Tradeability.None;

    public override IEnumerable<Thing> GenerateThings(PlanetTile forTile, Faction? faction = null)
    {
        var available = DefDatabase<ThingDef>.AllDefs
            .Where(d => HandlesThingDef(d) && d.tradeability.TraderCanSell() && d.PlayerAcquirable
                && d.techLevel <= maxTechLevelGenerate).ToList();
        int slots = Rand.RangeInclusive(1, 3);
        for (int i = 0; i < slots && available.Count > 0; i++)
        {
            var levels = available.GroupBy(d => PCL10_PsytrainerTrade.AbilityFor(d)!.level).ToList();
            var level = levels.RandomElementByWeight(g => PCL10_PsytrainerTrade.LevelWeights[g.Key - 1]);
            var selected = level.RandomElement();
            available.Remove(selected);
            foreach (var thing in StockGeneratorUtility.TryMakeForStock(selected, 1, faction))
                yield return thing;
        }
    }
}
