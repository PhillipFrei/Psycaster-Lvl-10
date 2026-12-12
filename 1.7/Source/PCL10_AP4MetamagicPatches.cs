using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>Knows when Extend was cast, so its own cast doesn't consume the buff.</summary>
public sealed class HediffCompProperties_AP4Extend : HediffCompProperties
{
    public HediffCompProperties_AP4Extend() => compClass = typeof(HediffComp_AP4Extend);
}
public sealed class HediffComp_AP4Extend : HediffComp
{
    public int startedTick = -1;
    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref startedTick, "PCL10_extendCastTick", -1);
    }
}

internal static class AP137ExtendTarget
{
    // Native Verb_CastAbility is also used for non-psycast gene abilities.
    internal static bool Compatible(Verb_CastAbility verb) =>
        verb?.Ability is Psycast && verb.verbProps != null && verb.verbProps.range > .1f;
}

/// <summary>Range extension is a per-caster check, not a global AbilityDef edit.</summary>
[HarmonyPatch]
internal static class Patch_AP4ExtendRange
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Verb), "CanHitTarget", new[] { typeof(LocalTargetInfo) });

    private static void Postfix(Verb __instance, LocalTargetInfo targ, ref bool __result)
    {
        if (__result || __instance is not Verb_CastAbility cast ||
            !AP137ExtendTarget.Compatible(cast) || cast.CasterPawn == null ||
            !targ.Cell.IsValid) return;
        Pawn caster = __instance.CasterPawn;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_ExtendHD");
        if (def == null || !caster.health.hediffSet.HasHediff(def) || caster.Map == null) return;
        float range = __instance.verbProps.range;
        if (!targ.Cell.InBounds(caster.Map) ||
            (targ.HasThing && targ.Thing.Map != caster.Map)) return;
        float distance = caster.Position.DistanceTo(targ.Cell);
        // Do not turn a native/foreign rejection inside the normal range into success.
        if (distance <= range || distance > range * 2f) return;
        if (!GenSight.LineOfSight(caster.Position, targ.Cell, caster.Map)) return;
        __result = true;
    }
}

[HarmonyPatch]
internal static class Patch_AP4ExtendConsumed
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Verb_CastAbility), "TryCastShot", Type.EmptyTypes);

    private static void Postfix(Verb_CastAbility __instance, bool __result)
    {
        if (!__result || !AP137ExtendTarget.Compatible(__instance) ||
            __instance.CasterPawn == null) return;
        Pawn caster = __instance.CasterPawn;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_ExtendHD");
        Hediff buff = def == null ? null : caster.health.hediffSet.GetFirstHediffOfDef(def);
        var comp = buff?.TryGetComp<HediffComp_AP4Extend>();
        if (buff == null || comp == null) return;
        if (comp.startedTick == Find.TickManager.TicksGame) return; // casting Extend itself
        caster.health.RemoveHediff(buff);
    }
}

[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.PreApplyDamage))]
[HarmonyPriority(Priority.First)]
internal static class Patch_AP4CausalitySave
{
    private static bool Prefix(DamageInfo dinfo, out bool absorbed, Pawn ___pawn)
    {
        absorbed = false;
        if (___pawn?.health?.hediffSet == null) return true;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_CausalityHD");
        Hediff state = def == null ? null : ___pawn.health.hediffSet.GetFirstHediffOfDef(def);
        var comp = state?.TryGetComp<HediffComp_AP4Causality>();
        if (comp == null) return true;
        if (!comp.TrySave(___pawn, dinfo)) return true;
        absorbed = true;
        return false;
    }
}
