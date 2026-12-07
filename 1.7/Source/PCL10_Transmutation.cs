using System;
using System.Collections.Generic;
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

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref progress, "PCL10_transmutationProgress", 0f);
    }

    public override string CompInspectStringExtra() =>
        "Archotech-Transzendenz: " + (Progress * 100f).ToString("F0") + " %";

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        if (selPawn == null || !selPawn.IsColonist) yield break;
        if (selPawn.GetPsylinkLevel() < 6)
        {
            yield return new FloatMenuOption("Transzendenz erfordert Psylink-Level 6", null);
            yield break;
        }
        if (!selPawn.CanReach(parent, PathEndMode.Touch, Danger.Some))
        {
            yield return new FloatMenuOption("Neuroformer nicht erreichbar", null);
            yield break;
        }
        yield return new FloatMenuOption("Neuroformer transzendieren (Archotech-Ritual)", () =>
        {
            var job = JobMaker.MakeJob(PCL10_DefOf.PCL10_TranscendNeuroformer, parent);
            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }

    public bool AddProgress(float amount, Pawn caster)
    {
        if (parent == null || !parent.Spawned || caster == null || caster.GetPsylinkLevel() < 6) return false;
        progress = Math.Min(Props.workTicks, progress + Math.Max(0f, amount));
        if (progress < Props.workTicks) return false;

        Map map = parent.Map;
        IntVec3 at = parent.Position;
        Thing transcended = ThingMaker.MakeThing(PCL10_DefOf.PCL10_TranscendedNeuroformer);

        if (parent.stackCount > 1)
            parent.stackCount--;
        else
            parent.Destroy(DestroyMode.Vanish);

        // A stack must never yield a new item on every following work tick.
        progress = 0f;
        GenSpawn.Spawn(transcended, at, map);
        FleckMaker.Static(at, map, FleckDefOf.PsycastAreaEffect, 1.5f);
        Messages.Message("Transzendierter Psylink-Neuroformer erschaffen.", caster, MessageTypeDefOf.PositiveEvent);
        return true;
    }
}

public sealed class JobDriver_TranscendNeuroformer : JobDriver
{
    private Thing Target => job.targetA.Thing;
    private CompNeuroformerTransmutation Component => Target?.TryGetComp<CompNeuroformerTransmutation>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(Target, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

        Toil work = ToilMaker.MakeToil("PCL10_TranscendNeuroformer");
        work.initAction = () =>
        {
            if (pawn.GetPsylinkLevel() < 6)
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
        };
        work.tickAction = () =>
        {
            if (Component == null || pawn.GetPsylinkLevel() < 6) return;
            if (Component.AddProgress(1f, pawn))
            {
                pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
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
