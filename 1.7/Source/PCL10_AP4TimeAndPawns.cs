using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

namespace PsycasterLevel10;

/// <summary>Teleportation, temporary pawn changes and high-level health manipulations.</summary>
public static class AP4TimeAndPawns
{
    internal static bool IsFreeLanding(IntVec3 cell, Map map) =>
        map != null && cell.IsValid && cell.InBounds(map) && cell.Standable(map) &&
        !cell.GetThingList(map).OfType<Pawn>().Any();

    internal static bool CanPhase(Pawn caster, IntVec3 destination) =>
        caster?.Map != null && destination != caster.Position &&
        caster.Position.DistanceTo(destination) <= 18f &&
        IsFreeLanding(destination, caster.Map);

    internal static IntVec3 FreeLandingNear(IntVec3 origin, Map map)
    {
        if (map == null || !origin.InBounds(map)) return IntVec3.Invalid;
        IntVec3 preferred = CellFinder.StandableCellNear(origin, map, 3f);
        if (IsFreeLanding(preferred, map) && preferred.DistanceTo(origin) <= 3f)
            return preferred;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(origin, 3f, true))
            if (IsFreeLanding(cell, map)) return cell;
        return IntVec3.Invalid;
    }

    public static void Phase(Pawn caster, IntVec3 destination)
    {
        // Use the same validation before casting and immediately before movement.
        if (!CanPhase(caster, destination)) return;
        caster.Position = destination;
        caster.Notify_Teleported();
        FleckMaker.Static(destination, caster.Map, FleckDefOf.PsycastAreaEffect, 1.5f);
    }

    public static void PerfectSkip(Pawn caster, LocalTargetInfo selected)
    {
        Thing thing = selected.Thing;
        if (caster?.Map == null || thing == null || !thing.Spawned ||
            thing.Map != caster.Map || thing is not (Pawn or Building)) return;

        Map map = caster.Map;
        var paramsDest = new TargetingParameters
        {
            canTargetLocations = true,
            canTargetPawns = false,
            canTargetBuildings = false,
            canTargetItems = false,
            canTargetSelf = false
        };
        // Choose rotation explicitly, then placement. Cannot affect invalid/occupied cells.
        if (thing is Building)
        {
            List<FloatMenuOption> orientations = new();
            for (int i = 0; i < 4; i++)
            {
                Rot4 rot = new(i);
                orientations.Add(new FloatMenuOption("Drehung: " + rot.ToString(), () =>
                    Find.Targeter.BeginTargeting(paramsDest, destination =>
                        MoveThing(thing, map, destination.Cell, rot))));
            }
            Find.WindowStack.Add(new FloatMenu(orientations));
        }
        else
            Find.Targeter.BeginTargeting(paramsDest, destination =>
                MoveThing(thing, map, destination.Cell, thing.Rotation));
    }

    private static void MoveThing(Thing thing, Map map, IntVec3 destination, Rot4 rot)
    {
        if (thing == null || !thing.Spawned || thing.Map != map ||
            !destination.InBounds(map) || !destination.Standable(map)) return;
        if (thing is Pawn && destination.GetThingList(map).OfType<Pawn>().Any()) return;
        if (thing is Building)
        {
            // Validate the ENTIRE rotated building footprint, not just its anchor cell.
            foreach (IntVec3 footprint in GenAdj.CellsOccupiedBy(destination, rot, thing.def.size))
            {
                if (!footprint.InBounds(map) || !footprint.Standable(map) ||
                    footprint.GetThingList(map).Any(t => t is Building || t is Pawn))
                    return;
            }
        }

        // Explicit validation prevents replacing an occupied structure.
        thing.DeSpawn(DestroyMode.Vanish);
        GenSpawn.Spawn(thing, destination, map, rot);
        if (thing is Pawn pawn) pawn.Notify_Teleported();
        FleckMaker.Static(destination, map, FleckDefOf.PsycastAreaEffect, 1.5f);
    }

    public static void Illusion(Pawn caster, LocalTargetInfo target)
    {
        Map map = caster?.Map;
        if (map == null || !target.Cell.InBounds(map) || !target.Cell.Standable(map)) return;
        PawnKindDef kind = caster.kindDef;
        Pawn decoy = PawnGenerator.GeneratePawn(kind, caster.Faction);
        if (decoy == null) return;
        decoy.Name = new NameSingle("Illusion");
        GenSpawn.Spawn(decoy, target.Cell, map);
        HediffDef illusion = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_IllusionHD");
        if (illusion != null) decoy.health.AddHediff(illusion);
        FleckMaker.Static(decoy.Position, map, FleckDefOf.PsycastAreaEffect, 2f);
    }

    public static void Timeshunt(Pawn caster, LocalTargetInfo target)
    {
        Pawn victim = target.Thing as Pawn;
        if (caster?.Map == null || victim?.Map != caster.Map || victim.Dead ||
            victim == caster) return;
        ThingDef riftDef = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_TimeshuntRift");
        if (riftDef == null) return;
        Map map = victim.Map;
        IntVec3 original = victim.Position;
        Thing rift = GenSpawn.Spawn(ThingMaker.MakeThing(riftDef), original, map);
        Comp_AP4Timeshunt holder = rift.TryGetComp<Comp_AP4Timeshunt>();
        if (holder == null) { rift.Destroy(DestroyMode.Vanish); return; }
        victim.DeSpawn(DestroyMode.Vanish);
        if (!holder.Store(victim))
        {
            // Do not lose a pawn when the native container rejects it.
            GenSpawn.Spawn(victim, original, map);
            victim.Notify_Teleported();
            rift.Destroy(DestroyMode.Vanish);
            return;
        }
        FleckMaker.Static(original, map, FleckDefOf.PsycastAreaEffect, 2f);
    }

    public static void Portal(Pawn caster, IntVec3 cell)
    {
        Map map = caster?.Map;
        if (map == null || !cell.InBounds(map) || !cell.Standable(map)) return;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_PortalThing");
        if (def == null) return;
        Thing portal = GenSpawn.Spawn(ThingMaker.MakeThing(def), cell, map);
        Comp_AP4Portal comp = portal.TryGetComp<Comp_AP4Portal>();
        if (comp == null) return;
        // Portals may link across *already loaded* settlement maps, not just one map.
        Comp_AP4Portal partner = Find.Maps
            .SelectMany(activeMap => activeMap.listerThings.ThingsOfDef(def))
            .Where(t => t != portal && t.Spawned)
            .Select(t => t.TryGetComp<Comp_AP4Portal>())
            .FirstOrDefault(c => c != null && c.AvailableForLink);
        if (partner != null)
        {
            comp.linked = partner.parent;
            partner.linked = portal;
        }
    }

    public static void Graftskip(Pawn caster, LocalTargetInfo target)
    {
        Pawn injured = target.Thing as Pawn;
        if (caster?.Map == null || injured?.Map != caster.Map || injured.Dead) return;
        Hediff_Injury wound = injured.health.hediffSet.hediffs
            .OfType<Hediff_Injury>().OrderByDescending(h => h.Severity).FirstOrDefault();
        if (wound == null) return;

        if (caster.Faction != Faction.OfPlayer)
        {
            Pawn nearest = caster.Map.mapPawns.AllPawnsSpawned.Where(p => !p.Dead && p.HostileTo(caster)
                && p.Position.DistanceTo(injured.Position) <= 10f)
                .OrderBy(p => p.Position.DistanceTo(injured.Position)).FirstOrDefault();
            TransferWound(caster, injured, nearest, wound);
            return;
        }

        // Separate recipient selection ensures the injury isn't dumped into an arbitrary pawn.
        var paramsTarget = new TargetingParameters
        {
            canTargetPawns = true, canTargetSelf = false, canTargetAnimals = true,
            canTargetMechs = false
        };
        Find.Targeter.BeginTargeting(paramsTarget, destination =>
            TransferWound(caster, injured, destination.Thing as Pawn, wound));
    }

    private static void TransferWound(Pawn caster, Pawn source, Pawn recipient, Hediff_Injury wound)
    {
        if (caster?.Map == null || source?.Map != caster.Map ||
            recipient?.Map != caster.Map || source.Dead || recipient.Dead ||
            !recipient.HostileTo(caster) || !source.health.hediffSet.hediffs.Contains(wound) ||
            source.Position.DistanceTo(recipient.Position) > 10f) return;
        BodyPartRecord part = recipient.health.hediffSet.GetNotMissingParts()
            .FirstOrDefault(p => p.def == wound.Part?.def);
        if (part == null) return;
        float severity = wound.Severity;
        Hediff transferred = recipient.health.AddHediff(wound.def, part);
        if (transferred is not Hediff_Injury newWound) return;
        newWound.Severity = Math.Min(severity, 50f);
        source.health.RemoveHediff(wound);
        FleckMaker.Static(recipient.Position, recipient.Map, FleckDefOf.PsycastAreaEffect, 1.25f);
    }

    public static void MindControl(Pawn caster, LocalTargetInfo target)
    {
        Pawn victim = target.Thing as Pawn;
        if (caster?.Faction == null || victim == null || victim.Dead ||
            victim.Faction == caster.Faction) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_MindControlHD");
        if (def == null || victim.health.hediffSet.HasHediff(def)) return;
        Hediff hediff = victim.health.AddHediff(def);
        var control = hediff?.TryGetComp<HediffComp_AP4Control>();
        if (control == null) { if (hediff != null) victim.health.RemoveHediff(hediff); return; }
        control.original = victim.Faction;
        control.controlling = caster.Faction;
        control.active = true;
        HarmfulCast.Report(caster, victim, -75);
        victim.SetFaction(caster.Faction);
    }

    public static void ReverseTime(Pawn caster, LocalTargetInfo target)
    {
        Pawn pawn = target.Thing as Pawn;
        if (pawn == null || pawn.Dead) return;
        // Intentionally also strips good implants, psylink and mechlink.
        foreach (Hediff_AddedPart h in pawn.health.hediffSet.hediffs
                     .OfType<Hediff_AddedPart>().Where(h => h.Part != null).ToList())
            if (!pawn.Dead && pawn.health.hediffSet.hediffs.Contains(h))
                pawn.health.RestorePart(h.Part);
        foreach (Hediff_MissingPart h in pawn.health.hediffSet.hediffs
                     .OfType<Hediff_MissingPart>().Where(h => h.Part != null).ToList())
            if (!pawn.Dead && pawn.health.hediffSet.hediffs.Contains(h))
                pawn.health.RestorePart(h.Part);
        foreach (Hediff h in pawn.health.hediffSet.hediffs.ToList())
            if (!pawn.Dead && pawn.health.hediffSet.hediffs.Contains(h))
                pawn.health.RemoveHediff(h);
    }

    public static void Resurrect(Pawn caster, LocalTargetInfo target)
    {
        if (target.Thing is not Corpse corpse || corpse.InnerPawn == null) return;
        ResurrectionUtility.TryResurrect(corpse.InnerPawn);
    }
}

public sealed class HediffCompProperties_AP4Control : HediffCompProperties
{
    public HediffCompProperties_AP4Control() => compClass = typeof(HediffComp_AP4Control);
}
public sealed class HediffComp_AP4Control : HediffComp
{
    public Faction original, controlling;
    public bool active;
    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_References.Look(ref original, "PCL10_controlOriginal");
        Scribe_References.Look(ref controlling, "PCL10_controlFaction");
        Scribe_Values.Look(ref active, "PCL10_controlActive", false);
    }
    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        Pawn pawn = parent.pawn;
        if (active && pawn != null && !pawn.Dead && pawn.Faction == controlling)
            pawn.SetFaction(original);
        active = false;
    }
}

public sealed class HediffCompProperties_AP4Illusion : HediffCompProperties
{
    public HediffCompProperties_AP4Illusion() => compClass = typeof(HediffComp_AP4Illusion);
}
public sealed class HediffComp_AP4Illusion : HediffComp
{
    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        Pawn pawn = parent.pawn;
        if (pawn != null && !pawn.Destroyed)
            pawn.Destroy(DestroyMode.Vanish);
    }
}

/// <summary>Holds the vanished pawn in a serialized ThingOwner until its scheduled return.</summary>
public sealed class CompProperties_AP4Timeshunt : CompProperties
{
    public int lifespanTicks = 15000;
    public CompProperties_AP4Timeshunt() => compClass = typeof(Comp_AP4Timeshunt);
}
public sealed class Comp_AP4Timeshunt : ThingComp, IThingHolder
{
    private ThingOwner<Pawn> contents;
    private int age;
    public CompProperties_AP4Timeshunt Props => (CompProperties_AP4Timeshunt)props;

    public Comp_AP4Timeshunt() => contents = new ThingOwner<Pawn>(this);
    public ThingOwner GetDirectlyHeldThings() => contents;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, contents);
    public bool Store(Pawn pawn) => contents.TryAdd(pawn, true);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref contents, "PCL10_stasisPawn", this);
        Scribe_Values.Look(ref age, "PCL10_stasisAge", 0);
        contents ??= new ThingOwner<Pawn>(this);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.Spawned) return;
        if (age < Props.lifespanTicks && ++age < Props.lifespanTicks) return;
        if (contents.Count > 0)
        {
            Pawn pawn = contents[0];
            if (pawn != null && !pawn.Destroyed)
            {
                IntVec3 where = AP4TimeAndPawns.FreeLandingNear(parent.Position, parent.Map);
                // Keep the pawn safely serialized until a valid return cell is free.
                if (!where.IsValid) return;
                contents.Remove(pawn);
                GenSpawn.Spawn(pawn, where, parent.Map);
                pawn.Notify_Teleported();
            }
            else contents.Remove(pawn);
        }
        parent.Destroy(DestroyMode.Vanish);
    }
}
/// <summary>Same-map portal pair, maintained as real saveable world objects.</summary>
public sealed class CompProperties_AP4Portal : CompProperties
{
    public int lifespanTicks = 60000;
    public CompProperties_AP4Portal() => compClass = typeof(Comp_AP4Portal);
}
public sealed class Comp_AP4Portal : ThingComp
{
    public Thing linked;
    private int age;
    private int blockTransferUntil;
    public CompProperties_AP4Portal Props => (CompProperties_AP4Portal)props;
    public bool AvailableForLink =>
        parent.Spawned && age < Props.lifespanTicks &&
        (linked == null || linked.Destroyed);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref linked, "PCL10_portalLinked");
        Scribe_Values.Look(ref age, "PCL10_portalAge", 0);
        Scribe_Values.Look(ref blockTransferUntil, "PCL10_portalBlockedUntil", 0);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (++age >= Props.lifespanTicks) { parent.Destroy(DestroyMode.Vanish); return; }
        if (!parent.Spawned || linked?.Spawned != true || age < blockTransferUntil) return;
        foreach (Pawn pawn in parent.Position.GetThingList(parent.Map).OfType<Pawn>().ToList())
        {
            var other = linked.TryGetComp<Comp_AP4Portal>();
            Map destinationMap = linked.Map;
            IntVec3 landing = AP4TimeAndPawns.FreeLandingNear(linked.Position, destinationMap);
            if (!landing.IsValid) continue;
            if (destinationMap != pawn.Map)
            {
                pawn.DeSpawn(DestroyMode.Vanish);
                GenSpawn.Spawn(pawn, landing, destinationMap);
            }
            else pawn.Position = landing;
            pawn.Notify_Teleported();
            if (other != null) other.blockTransferUntil = other.age + 120;
            blockTransferUntil = age + 120;
            FleckMaker.Static(landing, destinationMap, FleckDefOf.PsycastAreaEffect, 1f);
            break;
        }
    }
}

internal static class HarmfulCast
{
    // Called only for successful non-damaging hostile effects, before ownership changes.
    internal static void Report(Pawn caster, Pawn victim, int delta)
    {
        Faction player = Faction.OfPlayer;
        Faction home = victim.HomeFaction;
        if (caster.Faction != player || home == null || home == player ||
            home.HostileTo(player) || victim.IsSlaveOfColony ||
            victim.IsQuestLodger() || victim.IsQuestHelper()) return;
        player.TryAffectGoodwillWith(home, delta, true, true, HistoryEventDefOf.UsedHarmfulAbility);
    }
}
