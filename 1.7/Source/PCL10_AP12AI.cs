using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace PsycasterLevel10;

// AP12.1: independent, conservative native psycast selector. No direct job starts, no combat/path patches.
internal static class PCL10_AP12AI
{
    internal const string PowerfulPackage = "Mlie.PowerfulPsycastAI";
    internal static bool ExternalActive => ModsConfig.IsActive(PCL10_AP11OptionalAI.ForeignPackage) ||
        ModsConfig.IsActive(PowerfulPackage) || ModsConfig.IsActive("SaintWacko.AbilityAI");
    internal static bool Active => PsycasterLevel10Mod.Settings?.aiEnabled == true && !ExternalActive;
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
    {
        "SuperheroGenesBase.Mod", "SuperheroGenes.Villains", "SuperheroGenes.Heroes"
    };
    private static readonly HashSet<string> VanillaOffense = new(StringComparer.Ordinal)
    { "Stun", "Burden", "BlindingPulse", "VertigoPulse", "Berserk", "BerserkPulse" };
    private static readonly HashSet<string> VanillaSelf = new(StringComparer.Ordinal)
    { "Invisibility" };
    private static readonly HashSet<string> VanillaArea = new(StringComparer.Ordinal)
    { "BlindingPulse", "VertigoPulse", "BerserkPulse" };

    internal static bool Own(AbilityDef d) => d.defName.StartsWith("PCL10_", StringComparison.Ordinal) &&
        string.Equals(d.modContentPack?.PackageId, "phillipfrei.psycasterlvl10", StringComparison.OrdinalIgnoreCase);
    internal static bool Supported(AbilityDef d)
    {
        if (d == null || !d.IsPsycast || d.targetWorldCell || d.abilityClass == null ||
            !typeof(Psycast).IsAssignableFrom(d.abilityClass) || d.level < 1 || d.level > 10) return false;
        string package = d.modContentPack?.PackageId;
        if (string.IsNullOrEmpty(package) || Excluded.Contains(package) ||
            d.defName.StartsWith("SHG_", StringComparison.OrdinalIgnoreCase)) return false;
        var s = PsycasterLevel10Mod.Settings;
        if (s == null || s.aiDisabledCasts.Contains(d.defName)) return false;
        if (Own(d)) return s.aiOwn && PCL10_AP11OptionalAI.Approved(d.defName.Substring(6));
        bool vanilla = package.Equals("ludeon.rimworld.royalty", StringComparison.OrdinalIgnoreCase);
        if (vanilla) return s.aiVanilla && (VanillaOffense.Contains(d.defName) || VanillaSelf.Contains(d.defName));
        // Explicitly reviewed foreign profiles must be added here; never auto-enable unknown effects.
        return false;
    }

    internal static bool Eligible(Pawn p, bool requireFocus = true)
    {
        if (p == null || p.Dead || p.Downed || !p.RaceProps.Humanlike || p.IsPlayerControlled ||
            p.IsPrisoner || p.IsSlave || p.InMentalState || p.Faction == null ||
            Faction.OfPlayer == null || p.Faction == Faction.OfPlayer || p.HostFaction == Faction.OfPlayer ||
            p.abilities == null || p.psychicEntropy == null) return false;
        if (requireFocus && p.GetPsylinkLevel() <= 0) return false;
        return p.Faction.HostileTo(Faction.OfPlayer) ||
            (PsycasterLevel10Mod.Settings.aiAllies && p.Faction.RelationKindWith(Faction.OfPlayer) == FactionRelationKind.Ally);
    }

    internal static void Install()
    {
        var method = AccessTools.Method(typeof(PawnGroupKindWorker_Normal), "GeneratePawns",
            new[] { typeof(PawnGroupMakerParms), typeof(PawnGroupMaker), typeof(List<Pawn>), typeof(bool) });
        if (method == null) { Log.Warning("[PCL10/AP12] Group generation signature unavailable; generation disabled."); return; }
        new Harmony("phillipfrei.psycasterlvl10.ap12").Patch(method,
            postfix: new HarmonyMethod(AccessTools.Method(typeof(PCL10_AP12AI), nameof(Generate))) { priority = Priority.Last });
        if (ExternalActive) Log.Warning("[PCL10/AP12] External ability/psycast AI detected; independent AI and NPC generation are disabled.");
    }

    // Only at ordinary NPC group generation; never upgrades existing map pawns or player pawns.
    private static void Generate(List<Pawn> __2)
    {
        if (!Active || __2 == null || Current.Game == null) return;
        var s = PsycasterLevel10Mod.Settings;
        var byLevel = DefDatabase<AbilityDef>.AllDefsListForReading.Where(Supported)
            .GroupBy(d => d.level).ToDictionary(g => g.Key, g => g.ToList());
        foreach (Pawn p in __2)
        {
            if (!Eligible(p, false) || !p.Faction.HostileTo(Faction.OfPlayer) || p.GetPsylinkLevel() != 0 ||
                !Rand.Chance(s.aiEnemyChance)) continue;
            bool high = s.aiMaxLevel > 6 && Rand.Chance(s.aiHighChance);
            int min = high ? 7 : 1, max = high ? s.aiMaxLevel : 6;
            var choices = Enumerable.Range(min, max - min + 1)
                .Where(l => s.aiWeights[l - 1] > 0 && byLevel.ContainsKey(l)).ToList();
            if (choices.Count == 0) continue;
            int roll = Rand.Range(0, choices.Sum(l => s.aiWeights[l - 1]));
            int level = choices.Last();
            foreach (int l in choices) { roll -= s.aiWeights[l - 1]; if (roll < 0) { level = l; break; } }
            var before = p.abilities.AllAbilitiesForReading.Select(a => a.def).ToHashSet();
            // The permit is scoped to this generated NPC. Existing player progression stays unchanged.
            try
            {
                TranscendGate.PermitCount++;
                PawnUtility.ChangePsylinkLevel(p, level, false);
            }
            finally { TranscendGate.PermitCount--; }
            int actual = p.GetPsylinkLevel();
            if (actual <= 0) continue;
            foreach (var a in p.abilities.AllAbilitiesForReading.ToList())
                if (a.def.IsPsycast && !before.Contains(a.def)) p.abilities.RemoveAbility(a.def);
            // At least one cast of the attained level; up to one per lower level, and the configured cap on high casts.
            int highCount = 0;
            for (int l = actual; l >= 1; l--)
            {
                if (l > 6 && highCount >= s.aiMaxHighCasts) continue;
                if (!byLevel.TryGetValue(l, out var pool)) continue;
                var available = pool.Where(d => !p.abilities.AllAbilitiesForReading.Any(a => a.def == d)).ToList();
                if (available.Count == 0) continue;
                p.abilities.GainAbility(available.RandomElement());
                if (l > 6) highCount++;
            }
        }
    }

    private sealed class Memo { internal int next; }
    private static readonly ConditionalWeakTable<Pawn, Memo> Evaluations = new();

    internal static Job Choose(Pawn caster)
    {
        if (!Active || !Eligible(caster) || !caster.Spawned || caster.Map == null) return null;
        Job current = caster.CurJob;
        // Never displace a forced job, ability, or an active job belonging to any foreign mod.
        // Ordinary vanilla combat jobs may be reconsidered by the normal ThinkTree.
        if (current != null && (current.playerForced || current.ability != null || current.def.abilityCasting ||
            current.def.forceCompleteBeforeNextJob ||
            !string.Equals(current.def.modContentPack?.PackageId, "ludeon.rimworld", StringComparison.OrdinalIgnoreCase))) return null;
        var memo = Evaluations.GetValue(caster, _ => new Memo());
        int now = Find.TickManager.TicksGame;
        if (now < memo.next) return null;
        memo.next = now + 90;
        var s = PsycasterLevel10Mod.Settings;
        if (caster.psychicEntropy.CurrentPsyfocus < (s.aiResourceMode == 0 ? .25f : s.aiResourceMode == 1 ? .10f : 0f))
            return null;
        var pawns = caster.Map.mapPawns.AllPawnsSpawned.Where(p => !p.Dead && p.Spawned &&
            p.Position.InHorDistOf(caster.Position, 45f)).ToList();
        var enemies = pawns.Where(p => p != caster && !p.Downed && p.HostileTo(caster))
            .OrderBy(p => p.Position.DistanceToSquared(caster.Position)).Take(12).ToList();
        if (enemies.Count == 0) return null;
        var allies = pawns.Where(p => p.Faction == caster.Faction && !p.RaceProps.IsMechanoid)
            .OrderBy(p => p.health.summaryHealth.SummaryHealthPercent).Take(12).ToList();
        if (!allies.Contains(caster)) allies.Add(caster);
        Ability best = null; LocalTargetInfo bestTarget = LocalTargetInfo.Invalid; float bestScore = 0f;
        foreach (Ability a in caster.abilities.AllAbilitiesForReading)
        {
            if (!Supported(a.def) || a.def.level > caster.GetPsylinkLevel() || !a.CanCast) continue;
            bool own = Own(a.def);
            string key = own ? a.def.defName.Substring(6) : a.def.defName;
            bool area = own ? new[] { "Distortion", "MassBurden", "StunPulse", "Dart", "MassStun", "DespairPulse",
                "GravityPulse", "ReverseGravity", "FrostOrb", "EmberOrb", "HealingBloomAscended", "TranscendentCausality" }.Contains(key)
                : VanillaArea.Contains(key);
            var targets = new List<LocalTargetInfo>();
            foreach (Pawn p in enemies) { targets.Add(p); if (area) targets.Add(p.Position); }
            foreach (Pawn p in allies) { targets.Add(p); if (area && own) targets.Add(p.Position); }
            foreach (var target in targets)
            {
                if (own ? !PCL10_AP11OptionalAI.Allowed(a, target, false) :
                    !VanillaAllowed(a, target, caster, pawns)) continue;
                if (!a.AICanTargetNow(target) || !a.CanApplyOn(target)) continue;
                if (!a.verb.CanHitTarget(target)) continue;
                float score = Score(key, target, caster, area);
                if (score <= bestScore) continue;
                best = a; bestTarget = target; bestScore = score;
            }
        }
        if (best == null) return null;
        Job job = best.GetJob(bestTarget, bestTarget);
        return job != null && job.ability == best ? job : null;
    }

    private static bool VanillaAllowed(Ability a, LocalTargetInfo target, Pawn caster, List<Pawn> nearby)
    {
        string k = a.def.defName;
        Pawn p = target.Pawn;
        if (VanillaSelf.Contains(k))
            return p == caster && !caster.health.hediffSet.hediffs.Any(h => h.def.defName == "Invisibility");
        if (!VanillaOffense.Contains(k) || p == null || p.Downed || !p.HostileTo(caster)) return false;
        if (k == "Stun" && p.stances?.stunner?.StunTicksLeft > 5) return false;
        if (VanillaArea.Contains(k))
        {
            // Conservative 10-tile clearance. Only the selected enemy, never an arbitrary cell.
            var affected = nearby.Where(q => q.Position.InHorDistOf(target.Cell, 10f)).ToList();
            return affected.Count(q => !q.Downed && q.HostileTo(caster)) >= 2 &&
                affected.All(q => q.HostileTo(caster));
        }
        return true;
    }

    private static float Score(string key, LocalTargetInfo t, Pawn caster, bool area)
    {
        Pawn p = t.Pawn;
        float score = 35f;
        if (p != null && p.Faction == caster.Faction)
        {
            float injury = 1f - p.health.summaryHealth.SummaryHealthPercent;
            score = 20f + injury * 60f;
            if (key == "Haemostasis") score += Math.Min(50f, p.health.hediffSet.BleedRateTotal * 20f);
            if (key == "PsychicHealing" || key == "PurgeBad") score += injury * 40f;
        }
        else if (area) score += 12f;
        else if (p != null && p.HostileTo(caster))
            score += 8f * p.health.summaryHealth.SummaryHealthPercent;
        return score - .4f * t.Cell.DistanceTo(caster.Position);
    }
}

// Normal game job selection, not a periodic pawn scan or a global job interception.
public sealed class JobGiver_PCL10Psycasts : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn) => PCL10_AP12AI.Choose(pawn);
}
