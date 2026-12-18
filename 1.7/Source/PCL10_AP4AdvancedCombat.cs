using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

namespace PsycasterLevel10;

/// <summary>AP4 endgame combat, terrain and protected multi-tick gravity anchors.</summary>
public static class AP4AdvancedCombat
{
    private static DamageDef Damage(string defName) =>
        DefDatabase<DamageDef>.GetNamedSilentFail(defName) ?? DamageDefOf.Crush;

    // AP14.23.2: native internal burn injuries, not an armor-checked hit.
    // Use anatomical function tags rather than human-specific organ names.
    private const float GammaMaxDamagePerOrgan = 30f;
    private static readonly HashSet<string> GammaOrganTags = new()
    {
        "BloodPumpingSource", "BloodFiltrationSource", "BloodFiltrationLiver",
        "BloodFiltrationKidney", "BreathingSource", "MetabolismSource", "ConsciousnessSource"
    };

    private static bool IsGammaOrgan(Pawn pawn, BodyPartRecord part)
    {
        var set = pawn.health.hediffSet;
        return part != null && part.def != null && part.depth == BodyPartDepth.Inside &&
            part.def.alive &&
            part.def.tags != null && part.def.tags.Any(tag => tag != null && GammaOrganTags.Contains(tag.defName)) &&
            !set.PartIsMissing(part) && !set.PartOrAnyAncestorHasDirectlyAddedParts(part) &&
            set.GetPartHealth(part) > 0f;
    }

    internal static bool CanGammaRay(Pawn caster, Pawn pawn)
    {
        if (caster == null || !caster.Spawned || caster.Dead ||
            pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map != caster.Map ||
            pawn.RaceProps.IsMechanoid || pawn.health?.hediffSet == null) return false;
        // Preserve the explicit hostile-psycast barrier even though this spell
        // no longer goes through a DamageInfo event. Avoid same-faction relation lookup.
        HediffDef barrier = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_PsychicBarrierHD");
        if (barrier != null && pawn != caster &&
            (pawn.Faction == null || caster.Faction == null || pawn.Faction != caster.Faction) &&
            pawn.health.hediffSet.HasHediff(barrier) && pawn.HostileTo(caster)) return false;
        return DefDatabase<HediffDef>.GetNamedSilentFail("Burn") != null &&
            pawn.health.hediffSet.GetNotMissingParts().Any(part => IsGammaOrgan(pawn, part));
    }

    public static void GammaRay(Pawn caster, LocalTargetInfo target, float damageBudget)
    {
        if (target.Thing is not Pawn pawn || !CanGammaRay(caster, pawn) || damageBudget <= 0f) return;
        HediffDef burn = DefDatabase<HediffDef>.GetNamedSilentFail("Burn");
        var parts = pawn.health.hediffSet.GetNotMissingParts().Where(part => IsGammaOrgan(pawn, part))
            .Select(part => (Part: part, Capacity: Mathf.Min(GammaMaxDamagePerOrgan, pawn.health.hediffSet.GetPartHealth(part))))
            .OrderByDescending(entry => entry.Capacity).ToList();
        // The entire eligible anatomy contributes. Allocate proportionally to
        // remaining (capped) organ health; no arbitrary three-organ / 50% limit.
        // Never overrun the budget or deal more than 30 HP to one organ.
        float remainingCapacity = parts.Sum(entry => entry.Capacity);
        float remainingBudget = Mathf.Min(damageBudget, remainingCapacity);
        Map castMap = caster.Map;
        // Keep the original beam and its endpoints before injuries change pawn state.
        AP14WorldFx.Beam(castMap,caster.Position,pawn.Position,8);
        var burns=new DamageWorker.DamageResult();
        var organs=new System.Collections.Generic.List<string>();
        foreach (var entry in parts)
        {
            if (pawn.Dead || !pawn.Spawned || pawn.Map != castMap ||
                remainingBudget <= 0f || remainingCapacity <= 0f) break;
            BodyPartRecord part = entry.Part;
            float share = Mathf.Min(remainingBudget, remainingBudget * entry.Capacity / remainingCapacity);
            remainingCapacity = Mathf.Max(0f, remainingCapacity - entry.Capacity);
            // Revalidate after earlier injuries, including foreign health hooks.
            if (!IsGammaOrgan(pawn, part)) continue;
            float severity = Mathf.Min(share, Mathf.Min(GammaMaxDamagePerOrgan, pawn.health.hediffSet.GetPartHealth(part)));
            if (severity <= 0f) continue;
            if (HediffMaker.MakeHediff(burn, pawn, part) is not Hediff_Injury injury) continue;
            injury.Severity = severity;
            // HediffSet.AddDirect handles zero-health part loss natively and
            // Pawn_HealthTracker.AddHediff checks downing/death. No TakeDamage call.
            injury.sourceLabel=AP1428.Name("PCL10_GammaRay");
            // BurnBase.canMerge: AddDirect may update a previous wound instead.
            var prior=pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>()
                .Where(h=>h.Part==part && h.def==burn).ToDictionary(h=>h,h=>h.Severity);
            pawn.health.AddHediff(injury, part);
            var active=pawn.health.hediffSet.hediffs;
            var linked=active.Contains(injury) ? injury :
                prior.FirstOrDefault(pair=>active.Contains(pair.Key) && pair.Key.Severity>pair.Value).Key;
            if(linked!=null)
            {
                linked.sourceLabel=injury.sourceLabel;
                burns.AddHediff(linked);
            }
            burns.AddPart(pawn,part);
            burns.totalDamageDealt+=severity;
            organs.Add(part.Label+" "+severity.ToString("0.##"));
            remainingBudget = Mathf.Max(0f, remainingBudget - severity);
        }
        if(organs.Count>0) AP1428.Record(caster,pawn,"PCL10_GammaRay",burns,string.Join(", ",organs));
        if (pawn.Spawned)
            FleckMaker.Static(pawn.Position, pawn.Map, FleckDefOf.PsycastAreaEffect, 1.8f);
    }

    public static void Meteor(Pawn caster, IntVec3 cell, bool colossal)
    {
        if (caster?.Map == null || !cell.InBounds(caster.Map)) return;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(
            colossal ? "PCL10_CataclysmSkyfaller" : "PCL10_AP4MeteorSkyfaller");
        if (def == null) return;
        if(SkyfallerMaker.SpawnSkyfaller(def, cell, caster.Map) is Skyfaller_AP4Meteor rock) rock.source=caster;
        FleckMaker.Static(cell, caster.Map, FleckDefOf.PsycastAreaEffect, 2.2f);
    }

    public static void GravityPulse(Pawn caster, IntVec3 cell)
    {
        SpawnAnchor(caster, cell, "PCL10_GravityAnchor", damageBuildings: true);
    }

    public static void ReverseGravity(Pawn caster, IntVec3 cell)
    {
        SpawnAnchor(caster, cell, "PCL10_ReverseGravityAnchor");
    }

    private static void SpawnAnchor(Pawn caster, IntVec3 cell, string defName, bool damageBuildings = false)
    {
        if (caster?.Map == null || !cell.InBounds(caster.Map)) return;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def == null) return;
        Thing anchor = GenSpawn.Spawn(ThingMaker.MakeThing(def), cell, caster.Map);
        if (anchor.TryGetComp<Comp_AP4GravityAnchor>() is { } comp)
        {
            comp.owner = caster;
            comp.damageBuildings = damageBuildings;
        }
    }

    public static void Entomb(Pawn caster, LocalTargetInfo target)
    {
        Pawn victim = target.Thing as Pawn;
        if (caster?.Map == null || victim?.Map != caster.Map || victim.Dead) return;
        Map map = caster.Map;
        ThingDef wallDef = DefDatabase<ThingDef>.GetNamedSilentFail("Wall");
        ThingDef stone = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksGranite");
        if (wallDef == null || stone == null) return;
        int walls=0;
        foreach (IntVec3 offset in new[] {
                     new IntVec3(1,0,0), new IntVec3(-1,0,0),
                     new IntVec3(0,0,1), new IntVec3(0,0,-1),
                     new IntVec3(1,0,1), new IntVec3(-1,0,-1),
                     new IntVec3(1,0,-1), new IntVec3(-1,0,1)})
        {
            IntVec3 tile = victim.Position + offset;
            if (!tile.InBounds(map) || !tile.Standable(map) ||
                tile.GetThingList(map).Any(t => t is Pawn or Building)) continue;
            try
            {
                Thing wall = GenSpawn.Spawn(ThingMaker.MakeThing(wallDef, stone), tile, map);
                GameComponent_AP1413Temporary.Register(wall, Find.TickManager.TicksGame + 15000);
                walls++;
            }
            catch (Exception ex) { Log.Warning("[PCL10] Entomb wall skipped: " + ex.Message); }
        }
        if(walls>0) AP1428.Record(caster,victim,"PCL10_Entomb");
        FleckMaker.Static(victim.Position, map, FleckDefOf.PsycastAreaEffect, 1.5f);
    }

    public static void Annihilate(Pawn caster, IntVec3 cell)
    {
        if (caster?.Map == null || !cell.InBounds(caster.Map)) return;
        Map map = caster.Map;
        TerrainDef terrain = DefDatabase<TerrainDef>.GetNamedSilentFail("WaterDeep");
        if (terrain == null) return;
        int changed=0, destroyed=0;
        foreach (IntVec3 at in GenRadial.RadialCellsAround(cell, 5f, true))
        {
            if (!at.InBounds(map)) continue;
            // A multi-cell building must not be destroyed via an unprotected part
            // of its footprint when another occupied cell is protected.
            if (AnnihilateProtectedCell(map, at)) continue;
            var buildings = at.GetThingList(map).OfType<Building>().ToList();
            if (buildings.Any(building => GenAdj.CellsOccupiedBy(
                    building.Position, building.Rotation, building.def.size)
                    .Any(occupied => AnnihilateProtectedCell(map, occupied))))
                continue;
            foreach (Building building in buildings)
            {
                building.Destroy(DestroyMode.Vanish);
                if(building.Destroyed) destroyed++;
            }
            bool different=at.GetTerrain(map)!=terrain;
            map.terrainGrid.SetTerrain(at, terrain);
            if(different && at.GetTerrain(map)==terrain) changed++;
        }
        AP1428.Record(caster,null,"PCL10_Annihilate",detail:"PCL10_TerrainLog".Translate(changed,destroyed));
        FleckMaker.Static(cell, map, FleckDefOf.PsycastAreaEffect, 2.8f);
    }

    private static bool AnnihilateProtectedCell(Map map, IntVec3 cell) =>
        !cell.InBounds(map) || map.areaManager.Home[cell] ||
        cell.GetThingList(map).Any(t => t is Pawn ||
            t.def.defName.Contains("Monolith", StringComparison.OrdinalIgnoreCase) ||
            t.def.defName.Contains("Archotech", StringComparison.OrdinalIgnoreCase) ||
            t.def.defName.Contains("Terminal", StringComparison.OrdinalIgnoreCase));

    public static void Cataclysm(Pawn caster, IntVec3 cell)
    {
        if (caster?.Map == null || !cell.InBounds(caster.Map)) return;
        Meteor(caster, cell, colossal: true);
        foreach (IntVec3 at in GenRadial.RadialCellsAround(cell, 13f, true))
        {
            if (!at.InBounds(caster.Map)) continue;
            if (Rand.Chance(.32f))
                FireUtility.TryStartFireIn(at, caster.Map, 1.8f, caster);
        }
        SpawnAnchor(caster, cell, "PCL10_GravityAnchor"); // Cataclysm keeps its existing structural damage.
    }

    public static void Causality(Pawn caster, IntVec3 cell)
    {
        if (caster?.Map == null || !cell.InBounds(caster.Map)) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_CausalityHD");
        if (def == null) return;
        foreach (Pawn pawn in caster.Map.mapPawns.AllPawnsSpawned)
        {
            if (pawn.Dead || pawn.Position.DistanceTo(cell) > 8f) continue;
            foreach (Hediff old in pawn.health.hediffSet.hediffs.Where(h => h.def == def).ToList())
                pawn.health.RemoveHediff(old);
            pawn.health.AddHediff(def);
        }
    }
}

/// <summary>Time-limited spawned walls are tracked independently of the cast and save-safe.</summary>
public sealed class MapComponent_AP4Entomb : MapComponent
{
    private List<Thing> temporaryWalls = new();
    private List<int> expireAt = new();
    public MapComponent_AP4Entomb(Map map) : base(map) {}

    public void Register(Thing wall, int expireTick)
    {
        temporaryWalls.Add(wall);
        expireAt.Add(expireTick);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref temporaryWalls, "PCL10_entombWalls", LookMode.Reference);
        Scribe_Collections.Look(ref expireAt, "PCL10_entombExpires", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            temporaryWalls ??= new List<Thing>();
            expireAt ??= new List<int>();
        }
    }

    internal bool Contains(Thing thing) => temporaryWalls.Contains(thing);
    public override void MapComponentTick()
    {
        if(temporaryWalls.Count==0 || Current.Game?.GetComponent<GameComponent_AP1413Temporary>()==null) return;
        for(int i=0;i<Math.Min(temporaryWalls.Count,expireAt.Count);i++)
            GameComponent_AP1413Temporary.Register(temporaryWalls[i],expireAt[i]);
        temporaryWalls.Clear(); expireAt.Clear();
    }
}

/// <summary>Three damaging pulling pulses with saved age, caster and per-pulse schedule.</summary>
public sealed class CompProperties_AP4GravityAnchor : CompProperties
{
    public float radius = 14f;
    public int waves = 3;
    public int intervalTicks = 60;
    public float damage = 30f;
    public int stunTicks = 180;
    public bool reverse;
    public CompProperties_AP4GravityAnchor() => compClass = typeof(Comp_AP4GravityAnchor);
}
public sealed class Comp_AP4GravityAnchor : ThingComp
{
    private int age;
    private int done;
    internal bool damageBuildings;
    private bool reverseLaunched;
    private List<Pawn> reverseFallback=new();
    public Pawn owner;
    public CompProperties_AP4GravityAnchor Props => (CompProperties_AP4GravityAnchor)props;
    public float VisualProgress => (age % Math.Max(1, Props.intervalTicks)) / (float)Math.Max(1, Props.intervalTicks);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref age, "PCL10_gravityAge", 0);
        Scribe_Values.Look(ref done, "PCL10_gravityDone", 0);
        Scribe_References.Look(ref owner, "PCL10_gravityCaster");
        Scribe_Values.Look(ref damageBuildings, "PCL10_gravityStructures", false);
        Scribe_Values.Look(ref reverseLaunched,"PCL10_reverseLaunched",false);
        Scribe_Collections.Look(ref reverseFallback,"PCL10_reverseFallback",LookMode.Reference);
        reverseFallback??=new();
    }

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.Spawned) return;
        age++;
        Map map = parent.Map;
        if (map == null) return;
        if(Props.reverse) {TickReverse(map);return;}
        if (age % Math.Max(1, Props.intervalTicks) != 0) return;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (pawn.Dead || pawn == owner || pawn.Position.DistanceTo(parent.Position) > Props.radius) continue;

            if (!Props.reverse)
            {
                for (int step = 0; step < 5; step++)
                {
                    IntVec3 next = pawn.Position +
                        new IntVec3(Math.Sign(parent.Position.x - pawn.Position.x), 0,
                                    Math.Sign(parent.Position.z - pawn.Position.z));
                    if (!next.InBounds(map) || !next.Standable(map) ||
                        next.GetThingList(map).OfType<Pawn>().Any()) break;
                    pawn.Position = next;
                    pawn.Notify_Teleported();
                }
            }
            DamageDef def = DamageDefOf.Crush;
            AP1428.Record(owner,pawn,damageBuildings?"PCL10_GravityPulse":"PCL10_ArchotechCataclysm",pawn.TakeDamage(new DamageInfo(def, Props.damage, 10f, instigator: owner)));
            pawn.stances?.stunner?.StunFor(Props.stunTicks, owner);
            FleckMaker.Static(pawn.Position, map, FleckDefOf.PsycastAreaEffect, Props.reverse ? 2f : 1f);
        }
        if (damageBuildings && parent.Spawned)
        {
            // Snapshot before damage changes the grid. A multi-cell building
            // gets one hit per wave even when its origin is outside the ring.
            var seen = new HashSet<Building>();
            var targets = new List<Building>();
            foreach (var cell in GenRadial.RadialCellsAround(parent.Position, Props.radius, true))
            {
                if (!cell.InBounds(map)) continue;
                foreach (var thing in cell.GetThingList(map))
                    if (thing is Building b && b.def.useHitPoints && b.def.destroyable &&
                        b.def.building?.isNaturalRock != true && seen.Add(b)) targets.Add(b);
            }
            var structures=new AP1428.Structures();
            foreach (Building building in targets)
                if (building.Spawned && building.Map == map && !building.Destroyed)
                    structures.Add(building.TakeDamage(new DamageInfo(DamageDefOf.Crush, Props.damage, 10f, instigator: owner)));
            structures.Report(owner,"PCL10_GravityPulse");
        }
        if (!parent.Spawned) return;
        AP14WorldFx.Impact(map, parent.Position, 8, Props.radius, !Props.reverse);
        done++;
        if (done >= Props.waves) parent.Destroy(DestroyMode.Vanish);
    }

    private void TickReverse(Map map)
    {
        if(!reverseLaunched)
        {
            reverseLaunched=true;
            ThingDef flyerDef=DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_ReverseGravityFlyer");
            foreach(Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if(pawn.Dead || pawn==owner || pawn.Position.DistanceTo(parent.Position)>Props.radius) continue;
                if(flyerDef==null || !TryLift(pawn,map,flyerDef)) reverseFallback.Add(pawn);
            }
        }
        if(age<Math.Max(1,Props.intervalTicks)) return;
        // Only pawns for which the native flyer could not be created use the
        // old delayed hit. Successful flyers receive damage exclusively on landing.
        foreach(Pawn pawn in reverseFallback)
            if(pawn?.Spawned==true && !pawn.Dead && pawn.Map==map)
                PawnFlyer_AP1414Reverse.ApplyLanding(pawn,owner,Props.damage,Props.stunTicks);
        reverseFallback.Clear();
        AP14WorldFx.Impact(map,parent.Position,8,Props.radius);
        parent.Destroy(DestroyMode.Vanish);
    }
    private bool TryLift(Pawn pawn,Map map,ThingDef def)
    {
        IntVec3 origin=pawn.Position;
        if(!origin.Standable(map)) return false;
        PawnFlyer flyer=null;
        try
        {
            flyer=PawnFlyer.MakeFlyer(def,pawn,origin,null,null,true,null,null,LocalTargetInfo.Invalid);
            if(flyer==null)
            {
                if(!pawn.Spawned && !pawn.Destroyed) GenSpawn.Spawn(pawn,origin,map);
                return false;
            }
            if(flyer is PawnFlyer_AP1414Reverse reverse)
            {reverse.owner=owner;reverse.damage=Props.damage;reverse.stunTicks=Props.stunTicks;}
            GenSpawn.Spawn(flyer,origin,map);
            return true;
        }
        catch(Exception ex)
        {
            Log.Error("[PCL10/AP14.14] Reverse gravity native lift failed: "+ex);
            if(!pawn.Spawned && !pawn.Destroyed)
            {
                if(flyer!=null && flyer.GetDirectlyHeldThings().Contains(pawn))
                    flyer.GetDirectlyHeldThings().Remove(pawn);
                GenSpawn.Spawn(pawn,origin,map);
            }
            if(flyer!=null && !flyer.Destroyed) flyer.Destroy(DestroyMode.Vanish);
            return false;
        }
    }
}

// Native flyer owns and serializes the airborne pawn. One landing damage pass,
// at the same damage and stun values previously applied by the ground anchor.
public sealed class PawnFlyer_AP1414Reverse : PawnFlyer
{
    public Pawn owner;
    public float damage=50f;
    public int stunTicks=180;
    private bool landed;
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref owner,"PCL10_reverseOwner");
        Scribe_Values.Look(ref damage,"PCL10_reverseDamage",50f);
        Scribe_Values.Look(ref stunTicks,"PCL10_reverseStun",180);
        Scribe_Values.Look(ref landed,"PCL10_reverseLanded",false);
    }
    protected override void RespawnPawn()
    {
        Pawn pawn=FlyingPawn;
        base.RespawnPawn();
        if(landed || pawn?.Spawned!=true || pawn.Dead) return;
        landed=true;
        ApplyLanding(pawn,owner,damage,stunTicks);
    }
    internal static void ApplyLanding(Pawn pawn,Pawn owner,float damage,int stunTicks)
    {
        AP1428.Record(owner,pawn,"PCL10_ReverseGravity",pawn.TakeDamage(new DamageInfo(DamageDefOf.Crush,damage,10f,instigator:owner)));
        if(!pawn.Spawned || pawn.Dead) return;
        pawn.stances?.stunner?.StunFor(stunTicks,owner);
        FleckMaker.Static(pawn.Position,pawn.Map,FleckDefOf.PsycastAreaEffect,2f);
    }
}

/// <summary>Visible meteoric fall, damaging structures and pawns when it lands.</summary>
public sealed class Skyfaller_AP4Meteor : Skyfaller
{
    public Pawn source;
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref source,"PCL10_meteorSource");
    }
    private readonly AP14FlightTrail visualTrail = new();
    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        bool cataclysm = def.defName == "PCL10_CataclysmSkyfaller";
        if (cataclysm)
        {
            // Keep the original saveable impact timer, but draw a stationary
            // warning at the target rather than any descending rock or trail.
            if (Map != null && Map == Find.CurrentMap && Position.InBounds(Map) && !Position.Fogged(Map))
                AP14WorldFx.Draw("EnergyRing", Position.ToVector3Shifted(), 3f,
                    AP14WorldFx.Level(10), .55f);
            return;
        }
        visualTrail.Draw(this,DrawPos,7,1.6f);
        base.DrawAt(drawLoc,flip);
    }

    protected override void DrawDropSpotShadow()
    {
        if (def.defName != "PCL10_CataclysmSkyfaller") base.DrawDropSpotShadow();
    }

    // OrbitalStrike is the native visual/lifetime base, NOT PowerBeam (which
    // deals its own repeated flame damage). The new def has only a beam comp.
    private static void SpawnCataclysmBeam(Map map, IntVec3 cell)
    {
        OrbitalStrike beam = null;
        Rand.PushState();
        try
        {
            var beamDef = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_CataclysmBeamVisual");
            if (beamDef == null) return;
            beam = ThingMaker.MakeThing(beamDef) as OrbitalStrike;
            if (beam == null) return;
            beam.duration = 180;
            GenSpawn.Spawn(beam, cell, map);
            beam.StartStrike();
        }
        catch (Exception ex)
        {
            if (beam != null && !beam.Destroyed) beam.Destroy(DestroyMode.Vanish);
            Log.Warning("[PCL10/AP14.19] Cataclysm beam visual unavailable: " + ex.Message);
        }
        finally { Rand.PopState(); }
    }

    protected override void Impact()
    {
        if (Map != null && Position.InBounds(Map))
        {
            bool cataclysm = def.defName == "PCL10_CataclysmSkyfaller";
            float radius = cataclysm ? 13f : 7f;
            float dmg = cataclysm ? 190f : 110f;
            string spell=cataclysm?"PCL10_ArchotechCataclysm":"PCL10_Meteor";
            var structures=new AP1428.Structures();
            HashSet<Thing> hit = new();
            foreach (IntVec3 at in GenRadial.RadialCellsAround(Position, radius, true))
            {
                if (!at.InBounds(Map)) continue;
                foreach (Thing thing in at.GetThingList(Map).ToList())
                    if ((thing is Pawn or Building) && hit.Add(thing))
                    {
                        var result=thing.TakeDamage(new DamageInfo(DamageDefOf.Bomb, dmg));
                        if(thing is Building) structures.Add(result);
                        else AP1428.Record(source,thing,spell,result);
                    }
            }
            structures.Report(source,spell);
            if (cataclysm)
            {
                SpawnCataclysmBeam(Map, Position);
                AP14WorldFx.Impact(Map, Position, 10, radius);
            }
            else PopulateNativeMeteorite();
            FleckMaker.Static(Position, Map, FleckDefOf.PsycastAreaEffect, 3f);
        }
        // Only our custom damage pass runs: neither custom skyfaller defines a
        // native explosion. Base.Impact performs the normal delivery of contents.
        base.Impact();
    }

    private void PopulateNativeMeteorite()
    {
        // Generate only at impact, including previously saved in-flight meteors.
        // Existing payloads must not be generated a second time.
        if (innerContainer.Count > 0) return;
        ThingSetMakerDef maker = DefDatabase<ThingSetMakerDef>.GetNamedSilentFail("Meteorite");
        if (maker?.root == null)
        {
            Log.Warning("[PCL10] Meteor: native Meteorite generator unavailable.");
            return;
        }
        foreach (Thing rock in maker.root.Generate())
            if (!innerContainer.TryAdd(rock))
            {
                rock.Destroy(DestroyMode.Vanish);
                Log.Warning("[PCL10] Meteor: native payload could not be inserted.");
            }
    }
}

/// <summary>Protects one pawn once against the next qualifying hostile strike, matching Fate Weaving.</summary>
public sealed class HediffCompProperties_AP4Causality : HediffCompProperties
{
    public HediffCompProperties_AP4Causality() => compClass = typeof(HediffComp_AP4Causality);
}
public sealed class HediffComp_AP4Causality : HediffComp
{
    public bool TrySave(Pawn pawn, DamageInfo info)
    {
        // Same qualification as individual Fate Weaving; no lethality prediction.
        if (pawn == null || pawn.Dead || info.Def == null || info.Amount <= 0f ||
            !info.Def.ExternalViolenceFor(pawn)) return false;
        if (AP1421FeedbackDamage.IsSameFactionFeedback(pawn, info)) return false;
        if (info.Instigator != null && !info.Instigator.HostileTo(pawn)) return false;
        if (info.HitPart != null && info.HitPart.depth != BodyPartDepth.Outside) return false;
        pawn.health.RemoveHediff(parent);
        if (pawn.Spawned)
            FleckMaker.Static(pawn.Position, pawn.Map, FleckDefOf.PsycastAreaEffect, 2f);
        return true;
    }
}
