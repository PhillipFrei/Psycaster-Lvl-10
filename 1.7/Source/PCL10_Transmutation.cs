using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace PsycasterLevel10;

[DefOf]
public static class PCL10_DefOf
{
    public static JobDef PCL10_TranscendNeuroformer;
    public static ThingDef PCL10_TranscendedNeuroformer;

    static PCL10_DefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PCL10_DefOf));
}

public sealed class CompProperties_NeuroformerTransmutation : CompProperties
{
    public int workTicks = 18000;

    public CompProperties_NeuroformerTransmutation() =>
        compClass = typeof(CompNeuroformerTransmutation);
}

/// <summary>
/// A level-6+ psycaster channels archotech resonance into a *normal* neuroformer.
/// Progress belongs to the item so the job can be interrupted and resumed.
/// </summary>
public sealed class CompNeuroformerTransmutation : ThingComp
{
    private float progress;
    public CompProperties_NeuroformerTransmutation Props =>
        (CompProperties_NeuroformerTransmutation)props;

    public float Progress => Math.Min(1f, progress / Math.Max(1f, Props.workTicks));

    internal bool CanWork(Pawn caster) => parent != null && !parent.Destroyed && parent.Spawned &&
        parent.def.defName == "PsychicAmplifier" && parent.stackCount > 0 && caster != null &&
        !caster.Dead && caster.Spawned && caster.Map == parent.Map && caster.IsFreeColonist &&
        caster.Faction == Faction.OfPlayer && !parent.IsForbidden(caster) &&
        AP134ItemUse.TryNativeLevel(caster, out int level) && level >= 6 && level <= 10;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref progress, "PCL10_transmutationProgress", 0f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            progress = float.IsFinite(progress) ? Math.Clamp(progress, 0f, Math.Max(1, Props.workTicks)) : 0f;
    }

    // A partly converted unit belongs to the original stack. Do not lose or copy
    // progress when ordinary hauling/stacking merges or splits neuroformers.
    public override bool AllowStackWith(Thing other)
    {
        if (progress > 0f) return false;
        return (other.TryGetComp<CompNeuroformerTransmutation>()?.progress ?? 0f) <= 0f;
    }

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        if (piece != parent && piece.TryGetComp<CompNeuroformerTransmutation>() is { } split)
            split.progress = 0f;
    }

    public override string CompInspectStringExtra() =>
        "PCL10_TransmutationProgress".Translate((Progress * 100f).ToString("F0"));

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        if (selPawn == null || !selPawn.IsFreeColonist || selPawn.Faction != Faction.OfPlayer ||
            !parent.Spawned || selPawn.Map != parent.Map) yield break;
        if (!AP134ItemUse.TryNativeLevel(selPawn, out int level) || level < 6 || level > 10)
        {
            yield return new FloatMenuOption("PCL10_NeedsLevelSix".Translate(), null);
            yield break;
        }
        if (!CanWork(selPawn) || !selPawn.CanReach(parent, PathEndMode.Touch, Danger.Some) || !selPawn.CanReserve(parent))
        {
            yield return new FloatMenuOption("PCL10_CannotReach".Translate(), null);
            yield break;
        }
        yield return new FloatMenuOption("PCL10_TransmuteNeuroformer".Translate(), () =>
        {
            if (!CanWork(selPawn) || !selPawn.CanReach(parent, PathEndMode.Touch, Danger.Some) || !selPawn.CanReserve(parent)) return;
            var job = JobMaker.MakeJob(PCL10_DefOf.PCL10_TranscendNeuroformer, parent);
            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }

    public bool AddProgress(float amount, Pawn caster)
    {
        if (!CanWork(caster) || !float.IsFinite(amount) || amount <= 0f) return false;
        int required = Math.Max(1, Props.workTicks);
        progress = Math.Min(required, progress + amount);
        if (progress < required) return false;

        Map map = parent.Map;
        IntVec3 at = parent.Position;
        Thing transcended = ThingMaker.MakeThing(PCL10_DefOf.PCL10_TranscendedNeuroformer);

        // Place the output first. A failed placement must not destroy the input
        // or reset the completed work; a later job can retry the placement.
        if (!GenPlace.TryPlaceThing(transcended, at, map, ThingPlaceMode.Near))
        {
            if (!transcended.Destroyed && !transcended.Spawned) transcended.Destroy(DestroyMode.Vanish);
            Log.Warning("[PCL10/AP13.4/TRANSMUTE] Output placement failed; input and progress retained.");
            return false;
        }
        progress = 0f;
        if (parent.stackCount > 1)
            parent.stackCount--;
        else
            parent.Destroy(DestroyMode.Vanish);
        Log.Message("[PCL10/AP13.4/TRANSMUTE] One normal neuroformer converted; one output placed.");
        FleckMaker.Static(at, map, FleckDefOf.PsycastAreaEffect, 1.5f);
        Messages.Message("PCL10_TransmutationCompleted".Translate(), caster, MessageTypeDefOf.PositiveEvent);
        return true;
    }
}

public sealed class JobDriver_TranscendNeuroformer : JobDriver
{
    private Thing Target => job.targetA.Thing;
    private CompNeuroformerTransmutation Component => Target?.TryGetComp<CompNeuroformerTransmutation>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        Component?.CanWork(pawn) == true && pawn.Reserve(Target, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

        Toil work = ToilMaker.MakeToil("PCL10_TranscendNeuroformer");
        work.initAction = () =>
        {
            if (Component?.CanWork(pawn) != true)
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
        };
        work.tickAction = () =>
        {
            var comp = Component;
            if (comp?.CanWork(pawn) != true)
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            if (comp.AddProgress(1f, pawn))
            {
                pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
                return;
            }
            if (comp.Progress >= 1f)
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            pawn.rotationTracker.FaceTarget(Target);
        };
        work.defaultCompleteMode = ToilCompleteMode.Never;
        work.WithProgressBar(TargetIndex.A, () => Component?.Progress ?? 0f);
        work.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        yield return work;
    }
}


// AP13.4: verify the native effect actually succeeded before DestroySelf is allowed.
// The native CompUsable runs independent, priority-ordered effects, catches their
// exceptions and continues. Keep that pipeline, including native confirmations,
// reachability, sounds, free choices and high-level trainer warnings.
internal static class AP134ItemUse
{
    internal static bool IsNeuroformer(ThingDef d) => d != null &&
        (d.defName == "PsychicAmplifier" || d == PCL10_DefOf.PCL10_TranscendedNeuroformer);

    internal static AbilityDef Trainer(ThingDef d)
    {
        if (d == null) return null;
        var a = d.GetCompProperties<CompProperties_UseEffect_GainAbility>()?.ability;
        return a != null && PCL10_AP12AI.Own(a) && AP13PsycastCatalog.Genuine(a) &&
            d.defName == "Psytrainer_" + a.defName ? a : null;
    }

    internal static bool TryNativeLevel(Pawn p, out int level)
    {
        level = 0;
        if (p?.health == null || p.Dead || !PsylinkLevelChange.NativeOnly(p)) return false;
        var h = p.health.hediffSet.hediffs.OfType<Hediff_Psylink>().SingleOrDefault();
        level = h?.level ?? 0;
        if (h != null && level < 1) return false;
        return level >= 0 && level <= 10 && p.GetPsylinkLevel() == level;
    }

    internal static bool Known(Pawn p, AbilityDef d) =>
        p?.abilities?.AllAbilitiesForReading.Any(a => a?.def == d) == true;

    internal static string Rejection(ThingDef d, Pawn p)
    {
        if (IsNeuroformer(d))
        {
            if (!TryNativeLevel(p, out int level))
                return "PCL10: Uneindeutiger Psylink; Neuroformer nicht verbraucht.";
            if (d == PCL10_DefOf.PCL10_TranscendedNeuroformer)
                return level >= 6 && level < 10 ? null : "PCL10: Transzendierter Neuroformer erfordert Psylink 6–9.";
            return level < 6 ? null : "PCL10: Normaler Neuroformer nur bis Psylink 6.";
        }
        var a = Trainer(d);
        if (a == null) return null;
        if (p?.abilities == null || p.Dead || p.GetPsylinkLevel() < 1)
            return "PCL10: Ein vorhandener Psylink ist erforderlich.";
        // AP10 explicitly permits early learning after the native warning.
        return Known(p, a) ? "PCL10: Dieser Psycast ist bereits bekannt." : null;
    }

    internal sealed class UseState
    {
        internal Thing item;
        internal Pawn pawn;
        internal AbilityDef ability;
        internal int levelBefore;
        internal int stackBefore;
        internal bool consumptionAuthorized;
        internal bool EffectSucceeded()
        {
            if (ability != null) return Known(pawn, ability);
            return TryNativeLevel(pawn, out int after) && after == levelBefore + 1;
        }
    }

    [ThreadStatic] private static List<UseState> active;
    internal static UseState FindState(Thing item, Pawn p) =>
        active?.LastOrDefault(s => ReferenceEquals(s.item, item) && ReferenceEquals(s.pawn, p));

    internal static bool Begin(Thing item, Pawn p, out UseState state)
    {
        state = null;
        if (item == null || (!IsNeuroformer(item.def) && Trainer(item.def) == null)) return true;
        string reason = Rejection(item.def, p);
        if (item.Destroyed || item.stackCount <= 0 || p == null || p.Dead)
            reason ??= "PCL10: Gegenstand oder Benutzer nicht verfügbar.";
        if (active?.Any(s => ReferenceEquals(s.item, item)) == true)
            reason ??= "PCL10: Neuroformer/Psytrainer wird bereits verwendet.";
        // A foreign patch may remove or reorder the consume component. Do not
        // grant an upgrade when this would produce an indefinitely reusable item.
        CompUseEffect effect = IsNeuroformer(item.def)
            ? (CompUseEffect)item.TryGetComp<CompUseEffect_InstallImplant>()
            : item.TryGetComp<CompUseEffect_GainAbility>();
        var destroy = item.TryGetComp<CompUseEffect_DestroySelf>();
        var comps = (item as ThingWithComps)?.AllComps;
        int effectCount = IsNeuroformer(item.def)
            ? (comps?.OfType<CompUseEffect_InstallImplant>().Count() ?? 0)
            : (comps?.OfType<CompUseEffect_GainAbility>().Count() ?? 0);
        int destroyCount = comps?.OfType<CompUseEffect_DestroySelf>().Count() ?? 0;
        // The native pipeline invokes every use-effect comp. Reject duplicate
        // upgrade/consume comps on these items rather than executing them twice.
        if (effect == null || destroy == null || effectCount != 1 || destroyCount != 1 ||
            !(effect.OrderPriority > destroy.OrderPriority))
            reason ??= "PCL10: Unvereinbare Verwendungseffekte; Item nicht verbraucht.";
        if (reason != null)
        {
            if (p != null) Messages.Message(reason, p, MessageTypeDefOf.RejectInput);
            Log.Warning("[PCL10/AP13.4/USE] " + item.def.defName + " | rejected=" + reason);
            return false;
        }
        state = new UseState { item = item, pawn = p, ability = Trainer(item.def),
            levelBefore = p.GetPsylinkLevel(), stackBefore = item.stackCount };
        active ??= new List<UseState>();
        active.Add(state);
        return true;
    }

    internal static void End(UseState state)
    {
        if (state == null) return;
        try
        {
            int remaining = state.item.Destroyed ? 0 : state.item.stackCount;
            bool succeeded = state.EffectSucceeded();
            int consumed = state.stackBefore - remaining;
            if ((succeeded && consumed != 1) || (!succeeded && consumed != 0))
                Log.Warning("[PCL10/AP13.4/USE] Native transaction mismatch; inspect foreign patches. " +
                    state.item.def.defName + " | effectSucceeded=" + succeeded + " | consumed=" + consumed);
            Log.Message("[PCL10/AP13.4/USE] " + state.item.def.defName + " | beforeLevel=" + state.levelBefore +
                " | afterLevel=" + state.pawn.GetPsylinkLevel() + " | effectSucceeded=" + succeeded +
                " | consumeAuthorized=" + state.consumptionAuthorized + " | stackBefore=" + state.stackBefore +
                " | stackAfter=" + remaining);
        }
        finally { active?.Remove(state); }
    }
}

[HarmonyPatch(typeof(CompUseEffect_InstallImplant), nameof(CompUseEffect_InstallImplant.CanBeUsedBy), new[] { typeof(Pawn) })]
internal static class Patch_AP134ImplantAvailability
{
    private static void Postfix(CompUseEffect_InstallImplant __instance, Pawn __0, ref AcceptanceReport __result)
    {
        if (!__result.Accepted || !AP134ItemUse.IsNeuroformer(__instance.parent.def)) return;
        string reason = AP134ItemUse.Rejection(__instance.parent.def, __0);
        if (reason != null) __result = reason;
    }
}

[HarmonyPatch(typeof(CompUseEffect_InstallImplant), nameof(CompUseEffect_InstallImplant.DoEffect), new[] { typeof(Pawn) })]
internal static class Patch_AP134ImplantPreflight
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(CompUseEffect_InstallImplant __instance, Pawn __0) =>
        !AP134ItemUse.IsNeuroformer(__instance.parent.def) ||
        AP134ItemUse.Rejection(__instance.parent.def, __0) == null;
}

[HarmonyPatch(typeof(CompUseEffect_GainAbility), nameof(CompUseEffect_GainAbility.CanBeUsedBy), new[] { typeof(Pawn) })]
internal static class Patch_AP134TrainerAvailability
{
    private static void Postfix(CompUseEffect_GainAbility __instance, Pawn __0, ref AcceptanceReport __result)
    {
        if (!__result.Accepted || AP134ItemUse.Trainer(__instance.parent.def) == null) return;
        string reason = AP134ItemUse.Rejection(__instance.parent.def, __0);
        if (reason != null) __result = reason;
    }
}

[HarmonyPatch(typeof(CompUsable), nameof(CompUsable.UsedBy), new[] { typeof(Pawn) })]
internal static class Patch_AP134UseTransaction
{
    private static bool Prefix(CompUsable __instance, Pawn __0, out AP134ItemUse.UseState __state) =>
        AP134ItemUse.Begin(__instance.parent, __0, out __state);

    private static Exception Finalizer(AP134ItemUse.UseState __state, Exception __exception)
    {
        try { AP134ItemUse.End(__state); }
        catch (Exception ex) { Log.Warning("[PCL10/AP13.4/USE] Audit failed: " + ex.Message); }
        return __exception;
    }
}

[HarmonyPatch(typeof(CompUseEffect_DestroySelf), nameof(CompUseEffect_DestroySelf.DoEffect), new[] { typeof(Pawn) })]
internal static class Patch_AP134ConsumeOnlyOnSuccess
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(CompUseEffect_DestroySelf __instance, Pawn __0)
    {
        var state = AP134ItemUse.FindState(__instance.parent, __0);
        if (state == null) return true; // Other items and unrelated direct effects remain native.
        if (state.consumptionAuthorized || !state.EffectSucceeded())
        {
            Log.Warning("[PCL10/AP13.4/USE] Consumption blocked: no verified new level/ability or repeated consume.");
            return false;
        }
        state.consumptionAuthorized = true;
        return true;
    }
}
