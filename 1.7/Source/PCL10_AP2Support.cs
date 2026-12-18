using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PsycasterLevel10;

/// <summary>Single effect engine for AP2 support psycasts. Every mode performs a real game action.</summary>
public sealed class CompProperties_AP2Support : CompProperties_AbilityEffect
{
    public string mode = "";
    public string effectHediff = "";
    public string spawnDef = "";
    public string thoughtDef = "";
    public float amount = 0f;
    public float radius = 0f;
    public bool targetAlliesOnly = true;

    public CompProperties_AP2Support() => compClass = typeof(CompAbilityEffect_AP2Support);
}

public sealed class CompAbilityEffect_AP2Support : CompAbilityEffect
{
    public new CompProperties_AP2Support Props => (CompProperties_AP2Support)props;

    public override void DrawEffectPreview(LocalTargetInfo target)
    {
        base.DrawEffectPreview(target);
        if (Props.radius <= 0f || Find.CurrentMap == null || parent.pawn?.Map != Find.CurrentMap) return;
        IntVec3 cell = Props.mode == "bloom" ? parent.pawn.Position : target.Cell;
        if (cell.IsValid && cell.InBounds(Find.CurrentMap)) GenDraw.DrawRadiusRing(cell, Props.radius);
    }

    private static bool IsValidOrbCell(Map map, IntVec3 cell)
    {
        if (map == null || !cell.IsValid || !cell.InBounds(map) || !cell.Walkable(map))
            return false;
        Room room = cell.GetRoom(map);
        return room != null && !room.UsesOutdoorTemperature;
    }

    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        if (!base.Valid(target, throwMessages)) return false;
        return ValidSupportTarget(target);
    }

    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        if (!base.CanApplyOn(target, dest)) return false;
        return ValidSupportTarget(target);
    }

    private bool ValidSupportTarget(LocalTargetInfo target)
    {
        if (Props.mode == "orb") return IsValidOrbCell(parent.pawn?.Map, target.Cell);
        if (Props.mode == "stone") return BlocksForChunk(target.Thing) != null;
        if (Props.mode == "repair") return target.Thing is Thing item && item.def.useHitPoints &&
            item.HitPoints<item.MaxHitPoints;
        if (Props.mode == "power")
        {
            if(target.Thing is Pawn pawn)
            {
                NeedDef energy=DefDatabase<NeedDef>.GetNamedSilentFail("Energy");
                return !pawn.Dead && energy!=null && pawn.needs?.TryGetNeed(energy)!=null;
            }
            return target.Thing?.TryGetComp<CompPowerBattery>()!=null;
        }
        return true;
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn caster = parent.pawn;
        if (caster == null || !caster.Spawned || !ValidSupportTarget(target)) return;
        Map map = caster.Map;
        // Direct casts always use the caster, including calls from external AI.
        if (Props.mode == "rain" || Props.mode == "bloom" || Props.effectHediff == "PCL10_EntropicFocusHD")
            target = new LocalTargetInfo(caster);
        Pawn targetPawn = target.Thing as Pawn;

        switch (Props.mode)
        {
            case "buff":
                if (targetPawn != null && !targetPawn.Dead)
                {
                    if (Props.effectHediff == "PCL10_HaemostasisHD")
                    {
                        StopExistingBleeding(targetPawn);
                        AP14WorldFx.Burst(map,targetPawn.Position,"haemostasis");
                    }
                    ApplyBuff(targetPawn, Props.effectHediff);
                }
                break;
            case "bloom":
                if (Props.effectHediff == MapComponent_AP1421HealingBloom.RecipientDefName)
                {
                    map.GetComponent<MapComponent_AP1421HealingBloom>()?.Activate(caster);
                    return; // the moving green aura replaces the generic purple wave
                }
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn == null || pawn.Dead || pawn.RaceProps.IsMechanoid) continue;
                    if (pawn.Position.DistanceTo(target.Cell) <= Props.radius)
                        ApplyBuff(pawn, Props.effectHediff);
                }
                break;
            case "orb":
                SpawnOrb(map, target.Cell);
                break;
            case "calm":
                if (targetPawn != null && !targetPawn.Dead)
                {
                    GainThought(targetPawn, Props.thoughtDef);
                    BoostMoodImmediately(targetPawn, 0.20f);
                }
                break;
            case "supply":
                if (targetPawn != null && !targetPawn.Dead)
                {
                    RefillNeeds(targetPawn, Props.amount);
                    GainThought(targetPawn, Props.thoughtDef);
                    BoostMoodImmediately(targetPawn, Props.amount >= 1f ? 0.30f : 0.10f);
                }
                break;
            case "awaken":
                if (targetPawn != null && !targetPawn.Dead) Awaken(targetPawn);
                break;
            case "worstHeal":
                if (targetPawn != null && !targetPawn.Dead && !targetPawn.RaceProps.IsMechanoid)
                {
                    if (HealthUtility.TryGetWorstHealthCondition(targetPawn, out _, out _))
                        HealthUtility.FixWorstHealthCondition(targetPawn);
                    // Original approved healing supplement. Same mutually exclusive
                    // HealingBoost family, not a second multiplicative healing tier.
                    ApplyBuff(targetPawn,"PCL10_HealingBoostPsychicHD");
                }
                break;
            case "purgeBad":
                if (targetPawn != null && !targetPawn.Dead) PurgeNegativeHealth(targetPawn);
                break;
            case "repair":
                if (target.Thing != null && target.Thing.def.useHitPoints)
                {
                    // AP13.8: amount is a fraction of maximum durability.
                    int restore = Math.Max(1, Mathf.RoundToInt(target.Thing.MaxHitPoints * Props.amount));
                    int missing = Math.Max(0, target.Thing.MaxHitPoints - target.Thing.HitPoints);
                    target.Thing.HitPoints += Math.Min(missing, restore);
                }
                break;
            case "power":
                ChargeEnergy(target.Thing, Props.amount);
                break;
            case "stone":
                ConvertChunk(caster, target.Thing);
                break;
            case "rain":
                WeatherDef rain = DefDatabase<WeatherDef>.GetNamedSilentFail("Rain");
                if (rain != null) map.weatherManager.TransitionTo(rain);
                break;
            case "extinguish":
                foreach (IntVec3 cell in GenRadial.RadialCellsAround(target.Cell, Props.radius, true))
                {
                    if (!cell.InBounds(map)) continue;
                    foreach (Thing thing in cell.GetThingList(map).ToList())
                        if (thing is Fire fire) fire.Destroy(DestroyMode.Vanish);
                }
                break;
        }

        FleckMaker.Static(target.Cell, map, FleckDefOf.PsycastAreaEffect, 1.25f);
    }

    private static void ApplyBuff(Pawn pawn, string name)
    {
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(name);
        if (def == null) return;
        // Tiers are mutually exclusive. Recasting same tier refreshes the duration.
        string group = name.StartsWith("PCL10_Speed", StringComparison.Ordinal) ? "PCL10_Speed" :
                       name.StartsWith("PCL10_HealingBoost", StringComparison.Ordinal) ? "PCL10_HealingBoost" :
                       name.StartsWith("PCL10_WorkFocus", StringComparison.Ordinal) ? "PCL10_WorkFocus" :
                       name.StartsWith("PCL10_HealingBloom", StringComparison.Ordinal) ? "PCL10_HealingBloom" : name;
        foreach (Hediff existing in pawn.health.hediffSet.hediffs
                     .Where(h => h.def.defName.StartsWith(group, StringComparison.Ordinal)).ToList())
            pawn.health.RemoveHediff(existing);
        pawn.health.AddHediff(def);
    }

    private void SpawnOrb(Map map, IntVec3 cell)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(Props.spawnDef);
        if (def == null || !IsValidOrbCell(map, cell)) return;
        Room room = cell.GetRoom(map);
        foreach (Thing other in map.listerThings.ThingsOfDef(def).ToList())
        {
            if (other.Spawned && other.Position.GetRoom(map) == room)
                other.Destroy(DestroyMode.Vanish);
        }
        GenSpawn.Spawn(ThingMaker.MakeThing(def), cell, map);
    }

    private static void GainThought(Pawn pawn, string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(name);
        if (thought != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
    }

    private static void BoostMoodImmediately(Pawn pawn, float amount)
    {
        if (pawn.needs?.mood != null)
            pawn.needs.mood.CurLevel = Math.Min(pawn.needs.mood.MaxLevel,
                pawn.needs.mood.CurLevel + amount);
    }

    private static void RefillNeeds(Pawn pawn, float amount)
    {
        if (pawn.needs == null) return;
        foreach (string defName in new[] { "Comfort", "Joy", "Rest" })
        {
            NeedDef def = DefDatabase<NeedDef>.GetNamedSilentFail(defName);
            Need need = def == null ? null : pawn.needs.TryGetNeed(def);
            if (need != null) need.CurLevel = Math.Min(need.MaxLevel, need.CurLevel + amount);
        }
    }

    private static void Awaken(Pawn pawn)
    {
        var stunner = pawn.stances?.stunner;
        if (stunner?.Stunned == true) stunner.StopStun();
        if (pawn.needs?.rest != null) pawn.needs.rest.CurLevel = pawn.needs.rest.MaxLevel;
        foreach (Hediff hediff in pawn.health.hediffSet.hediffs
                     .Where(h => h.def.defName is "Anesthetic" or "CatatonicBreakdown" or
                         "PsychicComa" or "PsychicShock" or "BrainShock" or
                         "CryptosleepSickness" or "XenogerminationComa").ToList())
            pawn.health.RemoveHediff(hediff);
        // Matches the reversible coma/shock states in the user's Cooler Psycasts reference.
        // Permanent brain destruction and unrelated disease are deliberately not removed.
    }

    private static void PurgeNegativeHealth(Pawn pawn)
    {
        // Preserve all beneficial hediffs, implants, psylink, and mechlink.
        foreach (Hediff hediff in pawn.health.hediffSet.hediffs
                     .Where(h => h.def.isBad && h.def != HediffDefOf.PsychicAmplifier).ToList())
        {
            if (hediff is Hediff_MissingPart missing && missing.Part != null)
                pawn.health.RestorePart(missing.Part);
            else if (pawn.health.hediffSet.hediffs.Contains(hediff))
                pawn.health.RemoveHediff(hediff);
        }
    }

    private static void ChargeEnergy(Thing target, float amount)
    {
        if (target is Pawn pawn)
        {
            NeedDef energy = DefDatabase<NeedDef>.GetNamedSilentFail("Energy");
            Need need = energy == null ? null : pawn.needs?.TryGetNeed(energy);
            if (need != null) need.CurLevel = Math.Min(need.MaxLevel, need.CurLevel + amount);
        }
        else
        {
            CompPowerBattery battery = target?.TryGetComp<CompPowerBattery>();
            if (battery != null) battery.AddEnergy(amount);
        }
    }

    private static void StopExistingBleeding(Pawn pawn)
    {
        // Treat existing bleeding wounds using RimWorld's native tending state.
        // This does not restore blood or directly reduce wound severity.
        foreach (Hediff wound in pawn.health.hediffSet.hediffs.ToList())
            if (wound.BleedRate > 0f && wound.TendableNow())
                wound.Tended(1f, 1f, 0);
    }

    private static ThingDef BlocksForChunk(Thing chunk)
    {
        if (chunk == null || !chunk.Spawned || !chunk.def.defName.StartsWith("Chunk", StringComparison.Ordinal))
            return null;
        string blockName = "Blocks" + chunk.def.defName.Substring(5);
        return DefDatabase<ThingDef>.GetNamedSilentFail(blockName);
    }

    internal static int BlockYield(float sensitivity)
    {
        if (!(sensitivity > 1f)) return 20;
        if (sensitivity >= 5f) return 100;
        return Mathf.RoundToInt(20f * sensitivity);
    }

    private static void ConvertChunk(Pawn caster, Thing chunk)
    {
        ThingDef blocks = BlocksForChunk(chunk);
        if (blocks == null || blocks.stackLimit < 1 || chunk.Map != caster.Map || chunk.stackCount < 1) return;
        Map map = chunk.Map;
        IntVec3 cell = chunk.Position;
        int remaining = BlockYield(caster.GetStatValue(StatDefOf.PsychicSensitivity));
        var placed = new List<Thing>();
        // Keep stacks separate from existing items so a failed placement can
        // be rolled back without touching any of the player's resources.
        bool consumed = false;
        try
        {
            while (remaining > 0)
            {
                int count = Math.Min(remaining, blocks.stackLimit);
                Thing product = ThingMaker.MakeThing(blocks);
                product.stackCount = count;
                placed.Add(product);
                if (!GenPlace.TryPlaceThing(product, cell, map, ThingPlaceMode.Near, null,
                    c => c.InBounds(map) && c.GetFirstItem(map) == null))
                {
                    if (caster.Faction == Faction.OfPlayer)
                        Messages.Message("PCL10_NoBlockSpace".Translate(),MessageTypeDefOf.RejectInput);
                    return;
                }
                remaining -= count;
            }
            if (chunk.stackCount == 1) chunk.Destroy(DestroyMode.Vanish);
            else chunk.SplitOff(1).Destroy(DestroyMode.Vanish);
            consumed = true;
        }
        finally
        {
            if (!consumed)
                foreach (Thing item in placed)
                    if (item.Spawned) item.Destroy(DestroyMode.Vanish);
        }
        AP14WorldFx.Burst(map,cell,"stone");
    }
}

/// <summary>Visible temperature stabilizer with persisted lifetime; no map-wide temperature edits.</summary>
public sealed class CompProperties_ThermalOrb : CompProperties
{
    public float targetTemperature;
    public int durationTicks = 180000;
    public bool coolingOnly;
    public bool heatingOnly;
    public CompProperties_ThermalOrb() => compClass = typeof(CompThermalOrb);
}
public sealed class CompThermalOrb : ThingComp
{
    private int ageTicks;
    public CompProperties_ThermalOrb Props => (CompProperties_ThermalOrb)props;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref ageTicks, "PCL10_thermalOrbAge", 0);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        ageTicks += 250;
        if (ageTicks >= Props.durationTicks)
        {
            parent.Destroy(DestroyMode.Vanish);
            return;
        }
        if (!parent.Spawned) return;
        Room room = parent.Position.GetRoom(parent.Map);
        if (room == null || room.UsesOutdoorTemperature) return;
        float delta = Props.targetTemperature - room.Temperature;
        if (Math.Abs(delta) < 0.1f || (Props.coolingOnly && delta > 0f) ||
            (Props.heatingOnly && delta < 0f)) return;
        // Closed-loop, bounded heat exchange. Room leaks and external heat still participate.
        GenTemperature.PushHeat(parent.Position, parent.Map, Mathf.Clamp(delta * 125f, -2500f, 2500f));
    }

    public override string CompInspectStringExtra() =>
        "Zieltemperatur: " + Props.targetTemperature.ToString("F0") + " °C; Restdauer: " +
        Math.Max(0, (Props.durationTicks - ageTicks) / 2500f).ToString("F1") + " Spielstunden";
}

/// <summary>Deep regeneration heals current injuries over time and restores one worst
/// permanent condition during a long uninterrupted treatment.</summary>
public sealed class HediffCompProperties_AP2Regeneration : HediffCompProperties
{
    public float healPerInterval = 0.8f;
    public int intervalTicks = 600;
    public int permanentRepairAt = 30000;
    public HediffCompProperties_AP2Regeneration() => compClass = typeof(HediffComp_AP2Regeneration);
}
public sealed class HediffComp_AP2Regeneration : HediffComp
{
    private int age;
    private bool repaired;
    public HediffCompProperties_AP2Regeneration Props =>
        (HediffCompProperties_AP2Regeneration)props;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref age, "PCL10_regenerationTicks", 0);
        Scribe_Values.Look(ref repaired, "PCL10_regeneratedPermanent", false);
    }

    public override void CompPostTick(ref float severityAdjustment)
    {
        base.CompPostTick(ref severityAdjustment);
        age++;
        if (parent?.pawn == null || parent.pawn.Dead) return;
        // The Ascended Bloom only heals while a living source is actually in range.
        if (parent.def.defName == MapComponent_AP1421HealingBloom.RecipientDefName)
        {
            if (age % Math.Max(1, Props.intervalTicks) == 0 &&
                parent.pawn.Map?.GetComponent<MapComponent_AP1421HealingBloom>()?.IsCovered(parent.pawn) == true)
                MapComponent_AP1421HealingBloom.HealInjuries(parent.pawn, Props.healPerInterval);
            return; // no permanent-condition repair from a long-lived overlapping aura
        }
        if (age % Math.Max(1, Props.intervalTicks) == 0)
        {
            Hediff_Injury injury = parent.pawn.health.hediffSet.hediffs
                .OfType<Hediff_Injury>().OrderByDescending(h => h.Severity).FirstOrDefault();
            injury?.Heal(Props.healPerInterval);
        }
        if (!repaired && age >= Props.permanentRepairAt)
        {
            repaired = true;
            if (HealthUtility.TryGetWorstHealthCondition(parent.pawn, out _, out _))
                HealthUtility.FixWorstHealthCondition(parent.pawn);
        }
    }
}


// AP14.21.3: source lifetime is persisted natively by its Hediff. The map cache
// is rebuilt after loading; recipients are short leases, never permanent sources.
public sealed class MapComponent_AP1421HealingBloom : MapComponent
{
    internal const string SourceDefName = "PCL10_AscendedBloomSourceHD";
    internal const string RecipientDefName = "PCL10_HealingBloomAscendedHD";
    private const float Radius = 10f;
    private const int Duration = 60000, LeaseTicks = 120, ScanInterval = 60;
    private readonly List<Pawn> sources = new();
    private readonly HashSet<Pawn> covered = new();
    private int lastScan = -1000;
    public MapComponent_AP1421HealingBloom(Map map) : base(map) {}

    private bool AliveHere(Pawn p) => p != null && !p.Dead && p.Spawned && p.Map == map;
    private bool Eligible(Pawn p) => AliveHere(p) && !p.RaceProps.IsMechanoid && p.health != null;
    private static Hediff FindHediff(Pawn p, string name) =>
        p?.health?.hediffSet?.hediffs.FirstOrDefault(h => h.def.defName == name);

    public bool IsCovered(Pawn p)
    {
        if (!Eligible(p)) return false;
        foreach (Pawn source in sources)
            if (AliveHere(source) && FindHediff(source, SourceDefName) != null &&
                p.Position.DistanceTo(source.Position) <= Radius)
                return true;
        return false;
    }

    public void Activate(Pawn caster)
    {
        if (!AliveHere(caster) || caster.health == null) return;
        HediffDef sourceDef = DefDatabase<HediffDef>.GetNamedSilentFail(SourceDefName);
        if (sourceDef == null) return;
        Hediff source = FindHediff(caster, SourceDefName);
        if (source == null)
        {
            caster.health.AddHediff(sourceDef);
            source = FindHediff(caster, SourceDefName);
        }
        var timer = source?.TryGetComp<HediffComp_Disappears>();
        if (timer != null) timer.ticksToDisappear = Duration;
        Sync(caster);
    }

    internal static void HealInjuries(Pawn p, float budget)
    {
        if (p?.health == null || p.Dead || budget <= 0f) return;
        foreach (Hediff_Injury injury in p.health.hediffSet.hediffs.OfType<Hediff_Injury>()
                     .Where(h => h.Severity > 0f).OrderByDescending(h => h.Severity).ToList())
        {
            if (budget <= 0f || p.Dead) break;
            float amount = Math.Min(budget, injury.Severity);
            injury.Heal(amount);
            budget -= amount;
        }
    }

    private void Sync(Pawn castBy = null)
    {
        lastScan = Find.TickManager.TicksGame;
        HediffDef recipientDef = DefDatabase<HediffDef>.GetNamedSilentFail(RecipientDefName);
        if (recipientDef == null) return;
        var pawns = map.mapPawns.AllPawnsSpawned.ToList();
        sources.Clear();
        covered.Clear();
        foreach (Pawn p in pawns)
            if (AliveHere(p) && FindHediff(p, SourceDefName) != null) sources.Add(p);
        foreach (Pawn p in pawns)
        {
            if (!AliveHere(p) || p.health == null) continue;
            Hediff buff = FindHediff(p, RecipientDefName);
            if (!IsCovered(p))
            {
                if (buff != null) p.health.RemoveHediff(buff);
                continue;
            }
            covered.Add(p);
            bool newlyCovered = buff == null;
            if (newlyCovered)
            {
                // Preserve the original mutually exclusive HealingBloom family.
                foreach (Hediff old in p.health.hediffSet.hediffs
                    .Where(h => h.def.defName.StartsWith("PCL10_HealingBloom", StringComparison.Ordinal)).ToList())
                    p.health.RemoveHediff(old);
                p.health.AddHediff(recipientDef);
                buff = FindHediff(p, RecipientDefName);
            }
            var timer = buff?.TryGetComp<HediffComp_Disappears>();
            if (timer != null) timer.ticksToDisappear = LeaseTicks;
            // Initial 5 HP only at casting, not each re-entry or overlapping cast.
            if (newlyCovered && castBy != null && AliveHere(castBy) &&
                p.Position.DistanceTo(castBy.Position) <= Radius)
                HealInjuries(p, 5f);
        }
    }

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        int now = Find.TickManager.TicksGame;
        if (now < lastScan || now - lastScan >= ScanInterval) Sync();
    }

    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        if (map != Find.CurrentMap) return;
        int now = Find.TickManager.TicksGame;
        Color green = new Color(.30f, 1f, .43f);
        foreach (Pawn p in sources)
        {
            if (!AliveHere(p) || p.Position.Fogged(map) || FindHediff(p, SourceDefName) == null) continue;
            float pulse = .5f + .5f * Mathf.Sin(now * .045f);
            AP14WorldFx.Draw("EnergyRing", p.DrawPos, Radius * 2f, green, .25f + .12f * pulse);
        }
        foreach (Pawn p in covered)
        {
            if (!Eligible(p) || p.Position.Fogged(map) || !IsCovered(p)) continue;
            float pulse = .5f + .5f * Mathf.Sin(now * .06f + p.thingIDNumber * .173f);
            AP14WorldFx.Draw("Aura", p.DrawPos, 1.65f, green, .30f + .25f * pulse);
            AP14WorldFx.Draw("EnergyRing", p.DrawPos, 1.25f, green, .22f + .18f * pulse, now * .35f);
        }
    }
}

/// <summary>Halves only the terrain movement cost while Speed III is active.</summary>
[HarmonyPatch]
internal static class Patch_AP2SpeedTerrain
{
    private static System.Reflection.MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Pawn_PathFollower), "CostToMoveIntoCell",
            new[] { typeof(Pawn), typeof(IntVec3) });

    // Do not let an incompatible game build abort the other PatchAll registrations.
    [HarmonyPrepare]
    private static bool Prepare()
    {
        if (TargetMethod() is System.Reflection.MethodInfo method && method.ReturnType == typeof(float))
            return true;
        Log.Warning("[PCL10/AP13.7] Speed III terrain patch skipped: expected float CostToMoveIntoCell(Pawn, IntVec3).");
        return false;
    }

    // RimWorld 1.7.5028 returns Single, not Int32. Harmony by-ref results must match.
    private static void Postfix(Pawn pawn, IntVec3 c, ref float __result)
    {
        if (pawn?.Map == null || !c.InBounds(pawn.Map)) return;
        if (!pawn.health.hediffSet.HasHediff(
                DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_SpeedIIIHD"))) return;
        TerrainDef terrain = c.GetTerrain(pawn.Map);
        if (terrain == null) return;
        int penalty = Math.Max(0, terrain.pathCost);
        // Do not increase an already lower cost supplied by another patch.
        if (__result > 1f)
            __result = Math.Max(1f, __result - Mathf.RoundToInt(penalty * 0.5f));
    }
}
