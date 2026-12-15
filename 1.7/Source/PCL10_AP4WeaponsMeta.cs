using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

/// <summary>Conjures, metamagic, ingredient recovery and organ/skill manipulation.</summary>
public static class AP4WeaponsMeta
{
    public static void GrantBuff(Pawn caster, string defName)
    {
        if (caster == null || caster.Dead) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
        if (def == null) return;
        foreach (Hediff old in caster.health.hediffSet.hediffs.Where(h => h.def == def).ToList())
            caster.health.RemoveHediff(old);
        Hediff buff = caster.health.AddHediff(def);
        var extended = buff?.TryGetComp<HediffComp_AP4Extend>();
        if (extended != null) extended.startedTick = Find.TickManager.TicksGame;
    }

    // AP14.22.1: selected pawn receives the blade in inventory, never equipment.
    // Native verb targeting owns the 20-cell range and Extend compatibility.
    internal static bool CanSummonBlade(Pawn caster, Pawn recipient) =>
        caster != null && caster.Spawned && !caster.Dead &&
        recipient != null && recipient.Spawned && !recipient.Dead &&
        recipient.Map == caster.Map && !recipient.RaceProps.Animal &&
        !recipient.RaceProps.IsMechanoid && recipient.equipment != null &&
        recipient.inventory?.innerContainer != null;

    public static void Summon(Pawn caster, bool blade, Pawn recipient = null)
    {
        Map map = caster?.Map;
        if (map == null) return;
        if (blade && !CanSummonBlade(caster, recipient)) return;
        ThingDef weapon = DefDatabase<ThingDef>.GetNamedSilentFail(
            blade ? "MeleeWeapon_PlasmaSword" : "Gun_ChargeRifle");
        if (weapon == null)
            weapon = DefDatabase<ThingDef>.GetNamedSilentFail(blade ? "MeleeWeapon_Gladius" : "Gun_AssaultRifle");
        if (weapon == null) return;
        Thing summoned = ThingMaker.MakeThing(weapon, weapon.MadeFromStuff ?
            DefDatabase<ThingDef>.GetNamedSilentFail("Steel") : null);
        if (summoned == null) return;

        if (blade)
        {
            // Register before transfer, so instance-based guards already apply.
            GameComponent_AP1413Temporary.Register(summoned, Find.TickManager.TicksGame + 60000);
            bool added = false;
            try
            {
                if (GameComponent_AP1413Temporary.IsConjuredWeapon(summoned, true))
                    added = recipient.inventory.innerContainer.TryAdd(summoned, false);
            }
            finally
            {
                // No ground fallback, no untracked item, no automatic equip.
                if (!added && !summoned.Destroyed) summoned.Destroy(DestroyMode.Vanish);
            }
            if (!added)
            {
                Messages.Message("PCL10_SkipbladeInventoryFailed".Translate(recipient.LabelShortCap), recipient, MessageTypeDefOf.RejectInput);
                return;
            }
            Messages.Message("PCL10_SkipbladeInventorySuccess".Translate(recipient.LabelShortCap), recipient,
                MessageTypeDefOf.PositiveEvent);
            return;
        }

        // Skiprifle retains the B344 ground summon until AP14.22.2.
        if (!GenPlace.TryPlaceThing(summoned, caster.Position, map, ThingPlaceMode.Near))
        {
            summoned.Destroy(DestroyMode.Vanish);
            return;
        }

        GameComponent_AP1413Temporary.Register(summoned, Find.TickManager.TicksGame + 60000);
        Messages.Message("PCL10_ConjuredWeapon".Translate(weapon.LabelCap), caster,
            MessageTypeDefOf.PositiveEvent);
    }

    public static void OrganSkip(Pawn caster, LocalTargetInfo target)
    {
        Pawn pawn = target.Thing as Pawn;
        if (pawn?.health == null || pawn.Dead) return;
        // Exact organ target list is intentionally narrow; cannot generate organs from nothing
        // except when the body topology still has a missing native part.
        Hediff_MissingPart organ = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>()
            .FirstOrDefault(h => h.Part != null && (h.Part.def.defName is
                "Heart" or "Lung" or "Kidney" or "Liver" or "Stomach"));
        if (organ != null)
            pawn.health.RestorePart(organ.Part);
        else
        {
            Hediff_Injury wound = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>()
                .Where(h => h.Part != null && (h.Part.def.defName is
                    "Heart" or "Lung" or "Kidney" or "Liver" or "Stomach"))
                .OrderByDescending(h => h.Severity).FirstOrDefault();
            wound?.Heal(wound.Severity);
        }
    }

    public static void Fertility(Pawn caster, LocalTargetInfo target)
    {
        Map map = caster?.Map;
        if (map == null || !target.Cell.IsValid || !target.Cell.InBounds(map)) return;
        map.GetComponent<MapComponent_AP138Fields>()?.AddGrowth(target.Cell);
    }

    public static void SkillDrain(Pawn caster, LocalTargetInfo target)
    {
        if (caster?.psychicEntropy == null || target.Thing is not Pawn victim ||
            victim.Dead || victim.skills == null) return;
        List<SkillDef> validSkills = new();
        foreach (SkillDef skill in new[] { SkillDefOf.Shooting, SkillDefOf.Melee })
        {
            SkillRecord record = victim.skills.GetSkill(skill);
            if (record != null && !record.TotallyDisabled && record.Level >= 4)
                validSkills.Add(skill);
        }
        if (validSkills.Count == 0) return;
        var prepared=AP1413Selections.ActiveFor(caster,"PCL10_SkillDrain");
        if(prepared!=null)
        {
            if(validSkills.Contains(prepared.skill)) DrainChosenSkill(caster,victim,prepared.skill);
            return;
        }
        if (caster.Faction != Faction.OfPlayer || validSkills.Count == 1)
        {
            DrainChosenSkill(caster, victim, validSkills[0]);
            return;
        }
        var options = new List<FloatMenuOption>();
        foreach (SkillDef skill in validSkills)
        {
            SkillDef choice = skill;
            options.Add(new FloatMenuOption(choice.LabelCap, () =>
                DrainChosenSkill(caster, victim, choice)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void DrainChosenSkill(Pawn caster, Pawn victim, SkillDef skill)
    {
        if (caster?.psychicEntropy == null || victim?.skills == null ||
            caster.Dead || !caster.Spawned || victim.Dead || !victim.Spawned ||
            victim.Map != caster.Map) return;
        SkillRecord chosen = victim.skills.GetSkill(skill);
        if (chosen == null || chosen.TotallyDisabled || chosen.Level < 4) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_SkillDrainHD");
        if (def == null || victim.health.hediffSet.HasHediff(def)) return;
        Hediff status = victim.health.AddHediff(def);
        var comp = status.TryGetComp<HediffComp_AP4SkillDrain>();
        if (comp == null) { victim.health.RemoveHediff(status); return; }
        comp.skillDef = chosen.def;
        comp.amount = 4;
        comp.active = true;
        chosen.Level = Math.Max(0, chosen.Level - 4);
        caster.psychicEntropy.OffsetPsyfocusDirectly(Math.Min(.5f, 1f - caster.psychicEntropy.CurrentPsyfocus));
    }

    public static void Embed(Pawn caster, IntVec3 cell)
    {
        if (caster?.Map == null || !cell.InBounds(caster.Map) ||
            !cell.Standable(caster.Map)) return;
        var choices = CompatiblePsycasts(caster, "PCL10_EmbedPsycast").ToList();
        if (choices.Count == 0) return;
        List<FloatMenuOption> menu = new();
        foreach (Ability spell in choices)
        {
            Ability selected = spell;
            menu.Add(new FloatMenuOption(selected.def.LabelCap, () =>
            {
                if (caster.Dead || !cell.InBounds(caster.Map)) return;
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_EmbedTrap");
                if (def == null) return;
                var thing = GenSpawn.Spawn(ThingMaker.MakeThing(def), cell, caster.Map);
                var comp = thing.TryGetComp<Comp_AP4EmbedTrap>();
                if (comp != null)
                {
                    comp.owner = caster;
                    comp.spell = selected.def;
                }
            }));
        }
        Find.WindowStack.Add(new FloatMenu(menu));
    }

    public static void Multicast(Pawn caster, IntVec3 target)
    {
        if (caster?.Map == null || !target.InBounds(caster.Map)) return;
        Map castMap = caster.Map;
        var candidates = castMap.mapPawns.AllPawnsSpawned.Where(p => !p.Dead && p != caster
            && p.Position.DistanceTo(target) <= 6f).ToList();
        if (candidates.Count == 0) return;
        var choices = CompatiblePsycasts(caster, "PCL10_Multicast").ToList();
        var prepared=AP1413Selections.ActiveFor(caster,"PCL10_Multicast");
        if(prepared!=null)
        {
            Ability selected=choices.FirstOrDefault(a=>a.def==prepared.spell);
            if(selected!=null)
                foreach(Pawn victim in candidates)
                    if(victim.Spawned && !victim.Dead && victim.Map==castMap &&
                        victim.Position.DistanceTo(target)<=6f) TriggerAbilityComps(selected,victim);
            return;
        }
        List<FloatMenuOption> menu = new();
        foreach (Ability spell in choices)
        {
            Ability selected = spell;
            menu.Add(new FloatMenuOption(selected.def.LabelCap, () =>
            {
                if (caster.Dead || !caster.Spawned || caster.Map != castMap ||
                    caster.abilities == null || !caster.abilities.AllAbilitiesForReading.Contains(selected)) return;
                foreach (Pawn victim in candidates)
                    if (victim.Spawned && !victim.Dead && victim.Map == castMap &&
                        victim.Position.DistanceTo(target) <= 6f)
                        TriggerAbilityComps(selected, victim);
            }));
        }
        if (menu.Count > 0) Find.WindowStack.Add(new FloatMenu(menu));
    }

    // Only noninteractive, single-pawn effects: no area, map, spawn or meta recursion.
    private static readonly HashSet<string> MulticastSingleTargets = new()
    {
        "PCL10_Ignite","PCL10_FlameShot","PCL10_Stun","PCL10_Frostbite",
        "PCL10_ThermalShock","PCL10_Despair","PCL10_ArmorBreak","PCL10_Strip",
        "PCL10_PsychicFeedback","PCL10_GammaRay","PCL10_ExecutionRange"
    };
    private static IEnumerable<Ability> CompatiblePsycasts(Pawn caster, string excluding)
    {
        return caster.abilities.AllAbilitiesForReading.Where(ability =>
            ability.def != null && MulticastSingleTargets.Contains(ability.def.defName) &&
            ability.def.defName != excluding && ability.def.hostile &&
            ability.def.abilityClass != null && typeof(Psycast).IsAssignableFrom(ability.def.abilityClass));
    }
    internal static IEnumerable<Ability> MulticastChoices(Pawn caster)
        => caster?.abilities==null ? Enumerable.Empty<Ability>() : CompatiblePsycasts(caster,"PCL10_Multicast");
    internal static bool HasMulticastTargets(Pawn caster,IntVec3 center)
        => caster?.Map != null && center.InBounds(caster.Map) && caster.abilities != null &&
            CompatiblePsycasts(caster,"PCL10_Multicast").Any() &&
            caster.Map.mapPawns.AllPawnsSpawned.Any(p=>p!=caster && !p.Dead && p.Position.DistanceTo(center)<=6f);

    public static bool TriggerAbilityComps(Ability ability, Pawn victim)
    {
        if (ability?.def == null || !MulticastSingleTargets.Contains(ability.def.defName) ||
            victim?.Map == null || !victim.Spawned || victim.Dead) return false;
        Pawn caster=ability.pawn;
        if(caster?.Map!=victim.Map || caster.Dead || !caster.Spawned) return false;
        HediffDef barrier=DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_PsychicBarrierHD");
        if(barrier!=null && victim.HostileTo(caster) && victim.health.hediffSet.HasHediff(barrier)) return false;
        if(!ability.CanApplyOn(new LocalTargetInfo(victim))) return false;
        // A complete, player-selected compatible spell is applied via its real comps;
        // not an arbitrary hidden damage substitute.
        var compField = AccessTools.Field(typeof(Ability), "comps");
        if (compField?.GetValue(ability) is not IEnumerable<CompAbilityEffect> comps) return false;
        bool applied = false;
        foreach (CompAbilityEffect comp in comps)
        {
            if (comp is not (CompAbilityEffect_AP3Combat or CompAbilityEffect_AP4Effect)) continue;
            try
            {
                var target = new LocalTargetInfo(victim);
                if (!comp.Valid(target) || !comp.CanApplyOn(target, LocalTargetInfo.Invalid)) continue;
                comp.Apply(target, LocalTargetInfo.Invalid);
                applied = true;
            }
            catch (Exception ex) { Log.Warning("[PCL10] Stored psycast failed: " + ex.Message); }
        }
        return applied;
    }

    public static bool CanUnmake(Thing thing)
    {
        if (thing == null || !thing.Spawned || thing is Pawn || thing is Corpse ||
            GameComponent_AP1413Temporary.IsTemporary(thing)) return false;
        if (thing.def.CostList?.Count > 0 || thing.def.costStuffCount > 0) return true;
        return DefDatabase<RecipeDef>.AllDefsListForReading.Any(r =>
            r.ProducedThingDef == thing.def && r.ingredients?.Count > 0);
    }

    public static void Unmake(Pawn caster, LocalTargetInfo target)
    {
        Thing thing = target.Thing;
        if (caster?.Map == null || thing?.Map != caster.Map || !CanUnmake(thing)) return;
        Map map = thing.Map;
        IntVec3 pos = thing.Position;
        ThingDef stuff = thing.Stuff;
        int count = Math.Max(1, thing.stackCount);
        Dictionary<ThingDef, int> materials = new();

        static void Add(Dictionary<ThingDef,int> dict, ThingDef def, int amount)
        {
            if (def == null || amount <= 0) return;
            dict[def] = dict.TryGetValue(def, out int prior) ? prior + amount : amount;
        }

        RecipeDef recipe = DefDatabase<RecipeDef>.AllDefsListForReading.FirstOrDefault(r =>
            r.ProducedThingDef == thing.def && r.ingredients?.Count > 0);
        if (recipe != null)
        {
            int produced = Math.Max(1, recipe.products?.FirstOrDefault(p => p.thingDef == thing.def)?.count ?? 1);
            foreach (IngredientCount ingredient in recipe.ingredients)
            {
                ThingDef chosen = stuff != null && ingredient.filter?.Allows(stuff) == true
                    ? stuff
                    : ingredient.filter?.AllowedThingDefs
                        .Where(d => recipe.fixedIngredientFilter == null ||
                                    recipe.fixedIngredientFilter.Allows(d))
                        .OrderBy(d => d.defName).FirstOrDefault();
                if (chosen != null)
                    Add(materials, chosen, Mathf.FloorToInt(ingredient.GetBaseCount() * count / produced));
            }
        }
        if (materials.Count == 0)
        {
            if (thing.def.CostList != null)
                foreach (ThingDefCountClass ingredient in thing.def.CostList)
                    Add(materials, ingredient.thingDef, ingredient.count * count);
            if (stuff != null) Add(materials, stuff, thing.def.costStuffCount * count);
        }
        if (materials.Count == 0) return;
        thing.Destroy(DestroyMode.Vanish);
        foreach (var pair in materials)
        {
            int remaining = pair.Value;
            while (remaining > 0)
            {
                int n = Math.Min(remaining, Math.Max(1, pair.Key.stackLimit));
                Thing material = ThingMaker.MakeThing(pair.Key);
                material.stackCount = n;
                GenPlace.TryPlaceThing(material, pos, map, ThingPlaceMode.Near);
                remaining -= n;
            }
        }
    }
}

/// <summary>Spawned conjured things expire even when carried, equipped or in a container.</summary>
public sealed class MapComponent_AP4Conjures : MapComponent
{
    private List<Thing> items = new();
    private List<int> expires = new();
    public MapComponent_AP4Conjures(Map map) : base(map) {}
    public void Add(Thing item, int tick) { items.Add(item); expires.Add(tick); }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref items, "PCL10_conjures", LookMode.Reference);
        Scribe_Collections.Look(ref expires, "PCL10_conjureExpires", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            items ??= new List<Thing>();
            expires ??= new List<int>();
        }
    }
    internal bool Contains(Thing thing) => items.Contains(thing);
    public override void MapComponentTick()
    {
        if (items.Count==0 || Current.Game?.GetComponent<GameComponent_AP1413Temporary>()==null) return;
        for(int i=0;i<Math.Min(items.Count,expires.Count);i++)
            GameComponent_AP1413Temporary.Register(items[i],expires[i]);
        items.Clear(); expires.Clear();
    }
}

public sealed class HediffCompProperties_AP4SkillDrain : HediffCompProperties
{
    public HediffCompProperties_AP4SkillDrain() => compClass = typeof(HediffComp_AP4SkillDrain);
}
public sealed class HediffComp_AP4SkillDrain : HediffComp
{
    public SkillDef skillDef;
    public int amount;
    public bool active;
    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Defs.Look(ref skillDef, "PCL10_drainedSkill");
        Scribe_Values.Look(ref amount, "PCL10_drainAmount", 0);
        Scribe_Values.Look(ref active, "PCL10_drainActive", false);
    }
    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        if (active && parent.pawn?.skills != null && skillDef != null)
        {
            SkillRecord skill = parent.pawn.skills.GetSkill(skillDef);
            if (skill != null) skill.Level = Math.Min(20, skill.Level + amount);
        }
        active = false;
    }
}

public sealed class CompProperties_AP4EmbedTrap : CompProperties
{
    public int lifespanTicks = 60000;
    public CompProperties_AP4EmbedTrap() => compClass = typeof(Comp_AP4EmbedTrap);
}
public sealed class Comp_AP4EmbedTrap : ThingComp
{
    public Pawn owner;
    public AbilityDef spell;
    private int age;
    public CompProperties_AP4EmbedTrap Props => (CompProperties_AP4EmbedTrap)props;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref owner, "PCL10_embedOwner");
        Scribe_Defs.Look(ref spell, "PCL10_embedSpell");
        Scribe_Values.Look(ref age, "PCL10_embedAge", 0);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (++age >= Props.lifespanTicks) { parent.Destroy(DestroyMode.Vanish); return; }
        if (!parent.Spawned || owner?.abilities == null || spell == null || !owner.Spawned) return;
        foreach (Pawn victim in parent.Position.GetThingList(parent.Map).OfType<Pawn>().ToList())
        {
            if (!victim.HostileTo(owner) || victim.Dead) continue;
            Ability ability = owner.abilities.AllAbilitiesForReading.FirstOrDefault(a => a.def == spell);
            if (ability != null) AP4WeaponsMeta.TriggerAbilityComps(ability, victim);
            parent.Destroy(DestroyMode.Vanish);
            return;
        }
    }
}

/// <summary>Next-shot Echo: launches exactly one more projectile, using a recursion guard.</summary>
[HarmonyPatch]
internal static class Patch_AP4EchoProjectile
{
    [ThreadStatic] private static bool replaying;
    private static IEnumerable<MethodBase> TargetMethods() =>
        typeof(Projectile).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(m => m.Name == "Launch" && m.GetParameters().Length >= 5);

    private static void Postfix(Projectile __instance, object[] __args)
    {
        if (replaying || __instance?.Map == null || __args?.Length < 5 ||
            __args[0] is not Pawn caster || caster.Dead) return;
        HediffDef echo = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_EchoHD");
        if (echo == null || !caster.health.hediffSet.HasHediff(echo)) return;
        if (__args[1] is not Vector3 origin || __args[2] is not LocalTargetInfo used ||
            __args[3] is not LocalTargetInfo intended) return;
        replaying = true;
        try
        {
            caster.health.RemoveHediff(caster.health.hediffSet.GetFirstHediffOfDef(echo));
            Projectile other = GenSpawn.Spawn(ThingMaker.MakeThing(__instance.def),
                __instance.Position, __instance.Map) as Projectile;
            other?.Launch(caster, origin, used, intended, ProjectileHitFlags.IntendedTarget);
        }
        finally { replaying = false; }
    }
}
