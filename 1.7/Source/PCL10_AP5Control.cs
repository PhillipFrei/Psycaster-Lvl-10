using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace PsycasterLevel10;

/// <summary>
/// Boss-controlled colonist remains a living pawn but acts against the colony,
/// casting eligible known transcendent psycasts when targets are available.
/// The Splinter never controls its only possible opposing colonist.
/// </summary>
public sealed class MentalState_AP5SplinterControlled : MentalState
{
    private int castsAttempted;

    public override RandomSocialMode SocialModeMax() => RandomSocialMode.Off;

    public override bool ForceHostileTo(Thing t)
    {
        if (t == null || t == pawn || t.def?.defName == "PCL10_ArchotechSplinter")
            return false;
        return t is Pawn other && other.Spawned && !other.Dead &&
               other.Faction == Faction.OfPlayer && other != pawn;
    }

    public override void MentalStateTick(int delta)
    {
        if (pawn?.Map == null || pawn.Dead || pawn.Downed ||
            !pawn.IsHashIntervalTick(420) ||
            pawn.stances?.stunner?.StunTicksLeft > 0) return;

        List<Pawn> targets = pawn.Map.mapPawns.FreeColonists
            .Where(other => other.Spawned && !other.Dead && other != pawn &&
                            other.Position.DistanceTo(pawn.Position) <= 25f)
            .ToList();

        if (targets.Count == 0) return;
        Pawn target = targets.RandomElement();

        // Some new high-level psycasts are not appropriate for NPC use
        // (Reverse Time, Mind Control, Unmake, etc). Keep a narrow attack whitelist.
        string[] allowed =
        {
            "PCL10_GammaRay",
            "PCL10_ExecutionRange",
            "PCL10_DespairPulse",
            "PCL10_GravityPulse"
        };

        Ability spell = pawn.abilities?.AllAbilitiesForReading
            .Where(a => a?.def != null && allowed.Contains(a.def.defName) &&
                        a.CanCast && a.CanApplyOn(new LocalTargetInfo(target)))
            .OrderBy(a => a.def.defName).FirstOrDefault();

        if (spell != null)
        {
            try
            {
                spell.Activate(new LocalTargetInfo(target), new LocalTargetInfo(target));
                castsAttempted++;
                if (target.Spawned)
                    FleckMaker.Static(target.Position, pawn.Map,
                        FleckDefOf.PsycastAreaEffect, 1.3f);
                return;
            }
            catch (Exception ex)
            {
                Log.Warning("[PCL10] Controlled psycaster ability failed: " + ex.Message);
            }
        }

        // If no eligible attack spell is learned, the control still visibly
        // manifests as occasional weak psychic backlash.
        if (target.Spawned)
        {
            target.TakeDamage(new DamageInfo(DamageDefOf.Crush, 8f,
                .25f, instigator: pawn));
            FleckMaker.Static(target.Position, pawn.Map,
                FleckDefOf.PsycastAreaEffect, .8f);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref castsAttempted, "PCL10_controlledCasts", 0);
    }
}
