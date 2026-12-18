using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// AP14.21.7: narrowly scoped workaround for a same-faction damage relation
// error seen in the B305 runtime log. Keep native armor and damage handling.
// Do not alter faction relations or global damage patches. The original source
// remains attached for all other faction combinations and all other psycasts.
internal static class AP1421FeedbackDamage
{
    [ThreadStatic] private static Pawn sameFactionVictim;

    internal static bool SameFaction(Pawn caster, Pawn victim) =>
        caster != null && victim != null && caster.Faction != null &&
        caster.Faction == victim.Faction;

    // Our hostile-only shields must not treat this specific unattributed hit
    // as hostile. Unrelated unattributed damage retains its existing semantics.
    internal static bool IsSameFactionFeedback(Pawn victim, DamageInfo info) =>
        sameFactionVictim != null && sameFactionVictim == victim &&
        info.Instigator == null && info.Def == DamageDefOf.Crush;

    internal static void ApplySameFaction(Pawn caster, Pawn victim, float amount)
    {
        if (victim == null || victim.Dead || !(amount > 0f)) return;
        Pawn previous = sameFactionVictim;
        sameFactionVictim = victim;
        try
        {
            var hit=victim.TakeDamage(new DamageInfo(DamageDefOf.Crush, amount, 0.3f, instigator: null));
            AP1428.Record(caster,victim,"PCL10_PsychicFeedback",hit);
        }
        finally
        {
            sameFactionVictim = previous;
        }
    }
}

/// <summary>AP3 active combat effects. All damage and status changes use normal RimWorld systems.</summary>
public sealed class CompProperties_AP3Combat : CompProperties_AbilityEffect
{
    public string mode = "";
    public float damage = 0f;
    public float radius = 0f;
    public float fireSize = 1f;
    public int stunTicks = 0;
    public string hediff = "";
    public string thought = "";
    public string thingDef = "";
    public int count = 3;
    public bool affectAllies = false;

    public CompProperties_AP3Combat() => compClass = typeof(CompAbilityEffect_AP3Combat);
}

public sealed class CompAbilityEffect_AP3Combat : CompAbilityEffect
{
    public new CompProperties_AP3Combat Props => (CompProperties_AP3Combat)props;

    // AP14.5: non-mechanoid pawns of any faction, within one adjacent tile
    // (including diagonals). Use the same rule for UI and direct comp calls.
    private static bool CanExecute(Pawn caster, Pawn victim) =>
        caster != null && caster.Spawned && !caster.Dead &&
        victim != null && victim != caster && victim.Spawned && !victim.Dead &&
        victim.Map == caster.Map && !victim.RaceProps.IsMechanoid &&
        caster.Position.DistanceTo(victim.Position) <= 1.5f &&
        !PsychicBarrierBlocks(victim, caster);

    // AP14.21.5: retain all previously valid pawn categories, including mechs,
    // but execute through the native death path rather than armor-checked damage.
    // Normal casts use native verb targeting (45 cells, Extend may double it).
    // Multicast validates its own center and radius before dispatching real comps.
    // Do not impose a second hard-coded range in this effect-level target guard.
    private static bool CanExecuteRanged(Pawn caster, Pawn victim) =>
        caster != null && caster.Spawned && !caster.Dead &&
        victim != null && victim != caster && victim.Spawned && !victim.Dead &&
        victim.Map == caster.Map &&
        !PsychicBarrierBlocks(victim, caster);

    private static bool CanFeedback(Pawn caster, Pawn victim) =>
        caster != null && caster.Spawned && !caster.Dead &&
        victim != null && victim != caster && victim.Spawned && !victim.Dead &&
        victim.Map == caster.Map && victim.health != null &&
        !PsychicBarrierBlocks(victim, caster);

    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        bool native = base.Valid(target, throwMessages);
        bool valid = native && ValidCombatTarget(target);
        if (!valid && throwMessages && (Props.mode == "executeMelee" || Props.mode == "execute"))
            TraceExecution(target.Thing as Pawn, native ? "target rejected" : "native validation rejected");
        return valid;
    }

    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        if (!base.CanApplyOn(target, dest)) return false;
        return ValidCombatTarget(target);
    }

    private void TraceExecution(Pawn p, string result)
    {
        Pawn caster = parent.pawn;
        if (p == null || caster == null) return;
        Log.Message($"[PCL10/AP14.24] {Props.mode} {result} caster={caster.thingIDNumber} target={p.thingIDNumber} faction={p.Faction?.def.defName} dead={p.Dead} mech={p.RaceProps.IsMechanoid} distance={caster.Position.DistanceTo(p.Position)} barrier={(!p.Dead && PsychicBarrierBlocks(p,caster))}");
    }

    public override void DrawEffectPreview(LocalTargetInfo target)
    {
        base.DrawEffectPreview(target);
        float radius = Props.mode switch
        {
            "chemfuel" => 2.4f, "trapraise" => 3f, _ => Props.radius
        };
        if (radius > 0f && target.IsValid && parent.pawn?.Map == Find.CurrentMap &&
            Find.CurrentMap != null && target.Cell.InBounds(Find.CurrentMap))
            GenDraw.DrawRadiusRing(target.Cell, radius);
    }

    private bool ValidCombatTarget(LocalTargetInfo target)
    {
        if (Props.mode == "firebeam")
            return target.IsValid && parent.pawn?.Map != null && target.Cell.InBounds(parent.pawn.Map)
                && target.Cell != parent.pawn.Position && (!target.HasThing || target.Thing is Pawn or Building);
        if (Props.mode == "executeMelee") return CanExecute(parent.pawn, target.Thing as Pawn);
        if (Props.mode == "execute") return CanExecuteRanged(parent.pawn, target.Thing as Pawn);
        if (Props.mode == "feedback") return CanFeedback(parent.pawn, target.Thing as Pawn);
        if (Props.mode == "despair") return target.Thing is Pawn pawn && !pawn.Dead && pawn.needs?.mood != null;
        if (Props.mode == "ignite" && target.Thing is Pawn burnTarget)
            return !burnTarget.Dead && burnTarget.CanEverAttachFire();
        return true;
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn caster = parent.pawn;
        if (caster?.Map == null) return;
        Map map = caster.Map;
        Pawn direct = target.Thing as Pawn;
        IntVec3 cell = target.Cell;
        if (!cell.IsValid || !cell.InBounds(map)) return;
        // A protective psychic barrier negates *this mod's* direct hostile psycasts.
        // Undirected environmental fires and third-party abilities need separate checks.
        if (Props.mode == "executeMelee" || Props.mode == "execute")
        {
            TraceExecution(direct, "apply");
            if (!ValidCombatTarget(target)) return;
        }
        if (Props.mode == "firebeam" && !ValidCombatTarget(target)) return;
        if (Props.mode != "firebeam" && direct != null && PsychicBarrierBlocks(direct, caster)) return;

        switch (Props.mode)
        {
            case "ignite":
                if (direct != null)
                {
                    if (!direct.Dead && direct.CanEverAttachFire())
                    {
                        direct.TryAttachFire(Math.Max(.5f, Props.fireSize), caster);
                        if(direct.IsBurning()) AP1428.Record(caster,direct,parent.def.defName);
                    }
                }
                else FireUtility.TryStartFireIn(cell, map, Math.Max(.5f, Props.fireSize), caster);
                AP14WorldFx.Burst(map,cell,"ignite");
                break;
            case "firebolt":
                LaunchFireBolt(caster, target);
                break;
            case "chemfuel":
                CreateChemfuelPool(caster, cell, map);
                break;
            case "frostbite":
                Damage(direct ?? target.Thing, caster, "Frostbite", Props.damage, "Cut");
                break;
            case "thermalshock":
                Damage(direct ?? target.Thing, caster, "Burn", Props.damage);
                break;
            case "stun":
                if (direct != null && EnemyOrAllowed(caster, direct))
                    AP1428.Stun(caster,direct,parent.def.defName,Props.stunTicks);
                break;
            case "stunArea":
                foreach (Pawn pawn in Targets(map, cell, Props.radius, caster))
                    AP1428.Stun(caster,pawn,parent.def.defName,Props.stunTicks);
                break;
            case "burden":
            case "distortion":
            case "armorbreak":
                if (Props.radius <= 0f && direct != null && EnemyOrAllowed(caster, direct))
                    AddHediff(direct, Props.hediff);
                else
                    foreach (Pawn pawn in Targets(map, cell, Props.radius, caster))
                        AddHediff(pawn, Props.hediff);
                break;
            case "despair":
                if (direct != null && !direct.Dead && direct.needs?.mood != null && EnemyOrAllowed(caster, direct))
                {
                    ApplyThought(direct, Props.thought);
                    AP14WorldFx.Burst(map,cell,"despair");
                }
                break;
            case "despairArea":
                foreach (Pawn pawn in Targets(map, cell, Props.radius, caster))
                    ApplyThought(pawn, Props.thought);
                break;
            case "executeMelee":
                if (CanExecute(caster, direct))
                {
                    direct.Kill(null);
                    AP1428.Record(caster,direct,parent.def.defName,fatal:true);
                }
                TraceExecution(direct, "after Kill");
                break;
            case "execute":
                if (CanExecuteRanged(caster, direct))
                {
                    direct.Kill(null);
                    AP1428.Record(caster,direct,parent.def.defName,fatal:true);
                    TraceExecution(direct, "after Kill");
                    if (!direct.Dead)
                        Log.Warning("[PCL10/AP14.21.5] Ranged execution: native Kill returned without death (possible external protection): " + direct);
                }
                break;
            case "feedback":
                if (CanFeedback(caster, direct))
                {
                    float sensitivity = Mathf.Clamp(direct.GetStatValue(StatDefOf.PsychicSensitivity), 0f, 4f);
                    float amount = Props.damage * sensitivity;
                    if (AP1421FeedbackDamage.SameFaction(caster, direct))
                        AP1421FeedbackDamage.ApplySameFaction(caster, direct, amount);
                    else
                        Damage(direct, caster, "Crush", amount);
                }
                break;
            case "strip":
                if (direct != null && EnemyOrAllowed(caster, direct))
                {
                    int before=direct.apparel?.WornApparel.Count ?? 0;
                    StripApparel(direct);
                    if(before>0 && direct.apparel.WornApparel.Count<before) AP1428.Record(caster,direct,parent.def.defName);
                }
                break;
            case "dart":
                SpawnOrbitalDebris(caster, cell, map);
                break;
            case "firestorm":
                AreaBlast(map, cell, caster, Props.radius, Props.damage, "Burn", ignite: true);
                break;
            case "firebeam":
                FireBeam(map, caster, cell);
                break;
            case "trapraise":
                RaiseTraps(map, caster, cell);
                break;
            case "massreflect":
                map.GetComponent<MapComponent_AP138Fields>()?.AddReflection(caster, cell, Props.radius);
                break;
        }

        FleckMaker.Static(cell, map, FleckDefOf.PsycastAreaEffect, 1.4f);
    }

    private static bool PsychicBarrierBlocks(Pawn pawn, Pawn caster) =>
        pawn != null && caster != null && pawn != caster &&
        !AP1421FeedbackDamage.SameFaction(caster, pawn) &&
        pawn.HostileTo(caster) && pawn.health.hediffSet.HasHediff(
            DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_PsychicBarrierHD"));

    private bool EnemyOrAllowed(Pawn caster, Pawn pawn) =>
        !pawn.Dead && !PsychicBarrierBlocks(pawn, caster);

    private IEnumerable<Pawn> Targets(Map map, IntVec3 cell, float radius, Pawn caster) =>
        map.mapPawns.AllPawnsSpawned.Where(p => !p.Dead && p.Position.DistanceTo(cell) <= radius
            && !PsychicBarrierBlocks(p, caster)).ToList();

    private void Damage(Thing thing, Pawn caster, string damageName, float amount, string fallback = "Crush")
    {
        if (thing == null || amount <= 0f ||
            (thing is Pawn targetPawn && PsychicBarrierBlocks(targetPawn, caster))) return;
        DamageDef def = DefDatabase<DamageDef>.GetNamedSilentFail(damageName)
            ?? DefDatabase<DamageDef>.GetNamedSilentFail(fallback);
        if (def == null) return;
        var hit=thing.TakeDamage(new DamageInfo(def, amount, 0.3f, instigator: caster));
        AP1428.Record(caster,thing,parent.def.defName,hit);
    }

    private void AddHediff(Pawn pawn, string defName)
    {
        if (pawn == null || pawn.Dead) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        if (def == null) return;
        foreach (Hediff old in pawn.health.hediffSet.hediffs.Where(h => h.def == def).ToList())
            pawn.health.RemoveHediff(old);
        var added=pawn.health.AddHediff(def);
        if(added==null) return;
        if(Props.mode=="armorbreak" && added.TryGetComp<HediffComp_BrokenArmor>() is { } broken)
            DamageApparel(pawn,(int)Props.damage,broken);
        AP1428.Record(parent.pawn,pawn,parent.def.defName,effect:added);
    }

    private void ApplyThought(Pawn pawn, string defName)
    {
        ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(defName);
        if (thought != null && pawn.needs?.mood?.thoughts?.memories is { } memories)
        {
            memories.TryGainMemory(thought);
            if(memories.Memories.Any(m=>m.def==thought)) AP1428.Record(parent.pawn,pawn,parent.def.defName);
        }
    }

    private static void DamageApparel(Pawn pawn, int damage, HediffComp_BrokenArmor broken)
    {
        if (pawn.apparel == null || damage <= 0) return;
        foreach (Apparel piece in pawn.apparel.WornApparel.Where(broken.Covers).ToList())
            piece.HitPoints = Math.Max(1, piece.HitPoints - damage);
    }

    private static void StripApparel(Pawn pawn)
    {
        if (pawn.apparel == null || !pawn.Spawned) return;
        foreach (Apparel piece in pawn.apparel.WornApparel.ToList())
            pawn.apparel.TryDrop(piece, out _, pawn.Position, forbid: false);
    }


    private static void LaunchFireBolt(Pawn caster, LocalTargetInfo target)
    {
        if (caster?.Map == null) return;
        ThingDef projectileDef = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_FlameBoltProjectile");
        if (projectileDef == null) return;
        Projectile projectile = GenSpawn.Spawn(ThingMaker.MakeThing(projectileDef), caster.Position, caster.Map)
            as Projectile;
        projectile?.Launch(caster, caster.DrawPos, target, target, ProjectileHitFlags.IntendedTarget);
    }

    private static void CreateChemfuelPool(Pawn caster, IntVec3 center, Map map)
    {
        ThingDef pool = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_ChemfuelPool");
        if (pool == null || !center.InBounds(map)) return;
        int made = 0;
        foreach (IntVec3 at in GenRadial.RadialCellsAround(center, 2.4f, true))
        {
            if (made >= 12) break;
            if (!at.InBounds(map) || !at.Walkable(map) || at.GetThingList(map).Any(t => t.def == pool)) continue;
            Thing entity = GenSpawn.Spawn(ThingMaker.MakeThing(pool), at, map);
            var component = entity.TryGetComp<Comp_AP4ChemfuelPool>();
            if (component != null) component.owner = caster;
            made++;
        }
    }

    private static void SpawnOrbitalDebris(Pawn caster, IntVec3 cell, Map map)
    {
        ThingDef falling = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_DartSkyfaller");
        if (falling == null) return;
        Skyfaller skyfaller = SkyfallerMaker.SpawnSkyfaller(falling, cell, map);
        if (skyfaller is Skyfaller_PCL10Dart dart)
            dart.caster = caster;
        // Actual damage is applied on landing by the custom falling-object definition.
    }

    private void AreaBlast(Map map, IntVec3 cell, Pawn caster, float radius, float damage, string kind, bool ignite)
    {
        foreach (Pawn pawn in Targets(map, cell, radius, caster))
            Damage(pawn, caster, kind, damage);
        // Firestorm creates a visible field of actual flames, irrespective of faction.
        if (ignite)
            foreach (IntVec3 at in GenRadial.RadialCellsAround(cell, radius, true))
                if (at.InBounds(map) && Rand.Chance(.4f))
                    FireUtility.TryStartFireIn(at, map, Math.Max(.5f, Props.fireSize), caster);
    }

    private void FireBeam(Map map, Pawn caster, IntVec3 target)
    {
        IntVec3 origin = caster.Position;
        float len = origin.DistanceTo(target);
        int steps = Math.Max(1, Mathf.CeilToInt(len * 2f));
        HashSet<Thing> hit = new();
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            IntVec3 cell = new(Mathf.RoundToInt(Mathf.Lerp(origin.x, target.x, t)), 0,
                               Mathf.RoundToInt(Mathf.Lerp(origin.z, target.z, t)));
            if (cell == origin || !cell.InBounds(map)) continue;
            foreach (Thing thing in cell.GetThingList(map).ToList())
            {
                if (thing == caster || !hit.Add(thing)) continue;
                if (thing is Pawn pawn && !EnemyOrAllowed(caster, pawn)) continue;
                if (thing is Pawn || thing is Building)
                    Damage(thing, caster, "Burn", Props.damage);
            }
            if (i % 3 == 0 || i == steps) FleckMaker.Static(cell, map, FleckDefOf.PsycastAreaEffect, .45f);
            if (Rand.Chance(.3f)) FireUtility.TryStartFireIn(cell, map, Props.fireSize, caster);
        }
    }

    private void RaiseTraps(Map map, Pawn caster, IntVec3 center)
    {
        ThingDef trap = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_PsychicTrap");
        if (trap == null) return;
        int made = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, 3f, true))
        {
            if (made >= Props.count) break;
            if (!cell.InBounds(map) || !cell.Standable(map)) continue;
            if (cell.GetThingList(map).Any(t => t is Pawn || t.def == trap || t.def.Fillage == FillCategory.Full))
                continue;
            Thing placed = GenSpawn.Spawn(ThingMaker.MakeThing(trap), cell, map);
            var comp = placed.TryGetComp<Comp_AP3PsychicTrap>();
            if (comp != null) comp.owner = caster;
            made++;
        }
    }

    internal static void ReflectProjectiles(Map map, Pawn caster, IntVec3 cell, float radius)
    {
        // Snapshot only when at least one projectile is present. Avoid hundreds
        // of short-lived LINQ lists per tick while the six-hour field is active.
        List<Projectile> incoming = null;
        foreach (IntVec3 at in GenRadial.RadialCellsAround(cell, radius, true))
        {
            if (!at.InBounds(map)) continue;
            foreach (Thing thing in at.GetThingList(map))
                if (thing is Projectile p)
                    (incoming ??= new List<Projectile>()).Add(p);
        }
        if (incoming == null) return;
        foreach (Projectile p in incoming)
        {
            if (!p.Spawned || p.Map != map) continue;
            Thing launcher = p.Launcher;
            if (launcher == null || !launcher.Spawned ||
                launcher.Map != map || !launcher.HostileTo(caster)) continue;
            IntVec3 at = p.Position;
            Projectile reflected = null;
            try
            {
                if (ThingMaker.MakeThing(p.def) is not Projectile newProjectile) continue;
                reflected = newProjectile;
                GenSpawn.Spawn(reflected, at, map);
                reflected.Launch(caster, p.DrawPos, launcher, launcher, ProjectileHitFlags.IntendedTarget);
                p.Destroy(DestroyMode.Vanish);
            }
            catch (Exception exception)
            {
                if (reflected != null && !reflected.Destroyed) reflected.Destroy(DestroyMode.Vanish);
                Log.WarningOnce("[PCL10] Projectile reflect skipped: " + exception.Message,
                    Gen.HashCombineInt(p.def.shortHash, 138));
                continue;
            }
            FleckMaker.Static(at, map, FleckDefOf.PsycastAreaEffect, .65f);
        }
    }
}

/// <summary>Temporary psychic trap triggers on its tile and detonates in a 3x3 square.</summary>
public sealed class CompProperties_AP3PsychicTrap : CompProperties
{
    public int lifetimeTicks = 120000;
    public float damage = 24f;
    public CompProperties_AP3PsychicTrap() => compClass = typeof(Comp_AP3PsychicTrap);
}
public sealed class Comp_AP3PsychicTrap : ThingComp
{
    public Pawn owner;
    private int age;
    public CompProperties_AP3PsychicTrap Props => (CompProperties_AP3PsychicTrap)props;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref owner, "PCL10_trapOwner");
        Scribe_Values.Look(ref age, "PCL10_trapAge", 0);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (++age >= Props.lifetimeTicks) { parent.Destroy(DestroyMode.Vanish); return; }
        if (!parent.Spawned || owner == null) return;
        Map map = parent.Map;
        IntVec3 center = parent.Position;
        if (!center.GetThingList(map).OfType<Pawn>().Any(p => !p.Dead)) return;

        // Snapshot the exact square before damage can modify the thing grid.
        HashSet<Pawn> targets = new();
        List<IntVec3> cells = new();
        for (int dx = -1; dx <= 1; dx++)
        for (int dz = -1; dz <= 1; dz++)
        {
            IntVec3 cell = new(center.x + dx, center.y, center.z + dz);
            if (!cell.InBounds(map)) continue;
            cells.Add(cell);
            foreach (Pawn pawn in cell.GetThingList(map).OfType<Pawn>())
            {
                if (pawn.Dead) continue;
                targets.Add(pawn);
            }
        }

        Pawn instigator = owner;
        parent.Destroy(DestroyMode.Vanish); // One-shot, even if damage triggers other events.
        AP14WorldFx.Impact(map, center, 2, .6f);
        foreach (IntVec3 cell in cells)
            FleckMaker.Static(cell, map, FleckDefOf.PsycastAreaEffect, 1.2f);

        DamageDef def = DefDatabase<DamageDef>.GetNamedSilentFail("Stab");
        if (def == null) return;
        foreach (Pawn pawn in targets)
        {
            if (pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;
            var hit=pawn.TakeDamage(new DamageInfo(def, Props.damage, instigator: instigator));
            AP1428.Record(instigator,pawn,"PCL10_Trapraise",hit);
        }
    }
}
