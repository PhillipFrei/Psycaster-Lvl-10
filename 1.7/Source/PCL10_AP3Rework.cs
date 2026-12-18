using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

/// <summary>Actual travelling burn projectile, not an instant invisible impact.</summary>
public sealed class Projectile_PCL10FlameBolt : Bullet
{
    private readonly AP14FlightTrail visualTrail = new();
    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        visualTrail.Draw(this,DrawPos,2,.55f);
        base.DrawAt(drawLoc,flip);
    }

    protected override void Impact(Thing hitThing, bool blockedByShield = false)
    {
        if (Map != null && Position.IsValid && Position.InBounds(Map))
            FireUtility.TryStartFireIn(Position, Map, 1.1f, Launcher);
        var shooter=Launcher as Pawn;
        var victim=hitThing as Pawn;
        bool alive=victim!=null && !victim.Dead && !blockedByShield;
        base.Impact(hitThing, blockedByShield);
        // Bullet.Impact already creates the ranged log and links the injury.
        if(alive && victim.Dead)
            AP1428.MarkDeath(shooter,victim,AP1428.Name("PCL10_FlameShot"),null);
    }
}

/// <summary>On-landing debris damages pawns and buildings after a visible aerial descent.</summary>
public sealed class Skyfaller_PCL10Dart : Skyfaller
{
    private readonly AP14FlightTrail visualTrail = new();
    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        visualTrail.Draw(this,DrawPos,4,1.7f);
        base.DrawAt(drawLoc,flip);
    }

    public Pawn caster;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref caster, "PCL10_dartCaster");
    }

    protected override void Impact()
    {
        Map landingMap = Map;
        IntVec3 landingCell = Position;
        var structures=new AP1428.Structures();
        if (Map != null && Position.InBounds(Map))
        {
            HashSet<Thing> hit = new();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(Position, 3f, true))
            {
                if (!cell.InBounds(Map)) continue;
                foreach (Thing target in cell.GetThingList(Map).ToList())
                {
                    if (target is not (Pawn or Building) || !hit.Add(target)) continue;
                    DamageDef damage = DefDatabase<DamageDef>.GetNamedSilentFail("Bomb");
                    if (damage == null) continue;
                    var result=target.TakeDamage(new DamageInfo(damage, 55f, 0.3f));
                    if(target is Building) structures.Add(result);
                    else AP1428.Record(caster,target,"PCL10_Dart",result);
                }
            }
            structures.Report(caster,"PCL10_Dart");
            AP14WorldFx.Impact(Map, Position, 4, 3f);
            FleckMaker.Static(Position, Map, FleckDefOf.PsycastAreaEffect, 2f);
        }
        base.Impact();
        if (landingMap != null && landingCell.InBounds(landingMap))
        {
            LeaveShipChunks(landingMap, landingCell);
            LeaveBonusDebris(landingMap, landingCell);
        }
    }

    // One mutually exclusive roll per landing; no implants, corpses or body parts.
    // All entries are verified Core ThingDefs, no DLC or Workshop dependency.
    private static void LeaveBonusDebris(Map map, IntVec3 origin)
    {
        float roll = Rand.Value;
        string bonusName = roll < .01f ? "ComponentSpacer" :
            roll < .05f ? "ChunkMechanoidSlag" : null;
        if (bonusName == null) return;
        ThingDef bonusDef = DefDatabase<ThingDef>.GetNamedSilentFail(bonusName);
        if (bonusDef == null)
        {
            Log.Warning("[PCL10] Orbital debris: bonus definition unavailable: " + bonusName);
            return;
        }
        Thing bonus = ThingMaker.MakeThing(bonusDef);
        bonus.stackCount = 1;
        if (!GenPlace.TryPlaceThing(bonus, origin, map, ThingPlaceMode.Near))
        {
            bonus.Destroy(DestroyMode.Vanish);
            Log.Warning("[PCL10] Orbital debris: no safe location for bonus debris.");
        }
    }

    // Native 2x2 wrecks, placed after impact so the spell cannot damage its own loot.
    // Refuse occupied footprints rather than wiping buildings, pawns or items.
    private static void LeaveShipChunks(Map map, IntVec3 origin)
    {
        ThingDef chunk = DefDatabase<ThingDef>.GetNamedSilentFail("ShipChunk");
        if (chunk == null)
        {
            Log.Warning("[PCL10] Orbital debris: native ShipChunk definition unavailable.");
            return;
        }

        int requested = Rand.RangeInclusive(5, 6);
        int placed = 0;
        foreach (IntVec3 at in GenRadial.RadialCellsAround(origin, 12f, true)
                     .Where(c => c.InBounds(map)).OrderBy(c => c.DistanceTo(origin)))
        {
            if (placed >= requested) break;
            if (!GenAdj.OccupiedRect(at, Rot4.North, chunk.size).Cells.All(
                    c => c.InBounds(map) && c.Standable(map) && c.GetThingList(map).Count == 0))
                continue;
            GenSpawn.Spawn(chunk, at, map, Rot4.North);
            placed++;
        }
        if (placed < requested)
            Log.Warning("[PCL10] Orbital debris: only " + placed + "/" + requested +
                        " native wrecks fit safely at the impact site.");
    }
}

/// <summary>Saved flammable field: light it with Ignite, Firestorm or other real fire.</summary>
public sealed class CompProperties_AP4ChemfuelPool : CompProperties
{
    public int lifespanTicks = 15000;
    public CompProperties_AP4ChemfuelPool() => compClass = typeof(Comp_AP4ChemfuelPool);
}
public sealed class Comp_AP4ChemfuelPool : ThingComp
{
    private int age;
    private bool burning;
    public Pawn owner;
    public CompProperties_AP4ChemfuelPool Props => (CompProperties_AP4ChemfuelPool)props;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref age, "PCL10_fuelAge", 0);
        Scribe_Values.Look(ref burning, "PCL10_fuelBurning", false);
        Scribe_References.Look(ref owner, "PCL10_fuelCaster");
    }

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.Spawned) return;
        Map map = parent.Map;
        if (++age >= Props.lifespanTicks) { parent.Destroy(DestroyMode.Vanish); return; }
        if (map == null) return;

        if (!burning && parent.Position.GetThingList(map).Any(t => t is Fire))
            burning = true;
        if (!burning) return;
        if (age % 60 != 0) return;

        FireUtility.TryStartFireIn(parent.Position, map, 1.3f, owner);
        foreach (Thing thing in parent.Position.GetThingList(map).OfType<Pawn>().ToList())
            AP1428.Record(owner,thing,"PCL10_Chemfuelskip",thing.TakeDamage(new DamageInfo(DamageDefOf.Burn, 6f, instigator: owner)));
        FleckMaker.Static(parent.Position, map, FleckDefOf.PsycastAreaEffect, .45f);
    }

    public override string CompInspectStringExtra() =>
        (burning ? "Brennender Chemfuel" : "Entzündbares Chemfuel") +
        " — " + Math.Max(0, (Props.lifespanTicks - age) / 2500f).ToString("F1") + " h";
}

/// <summary>
/// Broad direct-cast barrier integration. Intercepts native Verb_CastAbility
/// before non-damage comps run; nonstandard modded invocation paths still need testing.
/// </summary>
[HarmonyPatch]
internal static class Patch_AP4GeneralPsycastBarrier
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Verb_CastAbility), "TryCastShot");

    private static bool Prefix(Verb_CastAbility __instance)
    {
        if (__instance?.CasterPawn == null) return true;
        Pawn target = __instance.CurrentTarget.Thing as Pawn;
        if (target == null || !target.Spawned || !target.HostileTo(__instance.CasterPawn)) return true;
        HediffDef barrier = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_PsychicBarrierHD");
        if (barrier == null || !target.health.hediffSet.HasHediff(barrier)) return true;
        try
        {
            // Access the active Ability by reflection to remain compatible with
            // different Royalty wrappers; do not cancel non-psycast technologies.
            var field = AccessTools.Field(typeof(Verb_CastAbility), "ability");
            if (field?.GetValue(__instance) is Ability ability &&
                ability.def != null && ability.def.abilityClass != null &&
                typeof(Psycast).IsAssignableFrom(ability.def.abilityClass))
            {
                FleckMaker.Static(target.Position, target.Map, FleckDefOf.PsycastAreaEffect, 1.2f);
                return false;
            }
        }
        catch (Exception ex) { Log.Warning("[PCL10] Psychic barrier check: " + ex.Message); }
        return true;
    }
}
