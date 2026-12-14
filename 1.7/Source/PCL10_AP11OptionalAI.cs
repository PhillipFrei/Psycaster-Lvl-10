using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace PsycasterLevel10;

/// <summary>Optional bridge to Metalocif AI Can Use Psycasts 1.3. Never references its DLL at build time.</summary>
internal static class PCL10_AP11OptionalAI
{
    internal const string ForeignPackage = "metalocif.aipsycasts";
    private const string ForeignOwner = "AIPsycasts";
    private const string OwnPrefix = "PCL10_";
    private static FieldInfo enabledField;
    private static FieldInfo maxField;
    private static FieldInfo scaleField;
    private static bool installed;
    private static bool warnedLayout;

    // Explicit, conservative list. New/interactive/irreversible casts are denied until individually reviewed.
    private static readonly HashSet<string> Enemy = new(StringComparer.Ordinal)
    {
        "Despair", "FlameShot", "Stun", "Frostbite", "ThermalShock",
        "ArmorBreak", "Strip", "Execute", "PsychicFeedback", "GammaRay",
        "ExecutionRange", "Timeshunt", "SkillDrain", "Entomb"
    };
    private static readonly Dictionary<string, float> EnemyArea = new(StringComparer.Ordinal)
    {
        ["Distortion"] = 7.9f, ["MassBurden"] = 5f, ["StunPulse"] = 4f,
        ["Dart"] = 3f, ["MassStun"] = 8f, ["DespairPulse"] = 10f,
        ["GravityPulse"] = 10f, ["ReverseGravity"] = 6f
    };
    private static readonly Dictionary<string, string> Healing = new(StringComparer.Ordinal)
    {
        ["Haemostasis"] = "PCL10_HaemostasisHD",
        ["HealingBoostI"] = "PCL10_HealingBoostIHD",
        ["HealingBoostII"] = "PCL10_HealingBoostIIHD",
        ["DeepRegeneration"] = "PCL10_DeepRegenerationHD",
        ["PsychicHealing"] = "", ["PurgeBad"] = ""
    };
    private static readonly Dictionary<string, string> Protection = new(StringComparer.Ordinal)
    {
        ["FateWeaving"] = "PCL10_FateShieldHD", ["FireShield"] = "PCL10_FireShieldHD",
        ["KineticShieldI"] = "PCL10_KineticShieldIHD", ["KineticShieldII"] = "PCL10_KineticShieldIIHD",
        ["Jitterskip"] = "PCL10_JitterskipHD", ["PotentialUnleashed"] = "PCL10_PotentialUnleashedHD",
        ["SpeedI"] = "PCL10_SpeedIHD", ["SpeedII"] = "PCL10_SpeedIIHD",
        ["SpeedIII"] = "PCL10_SpeedIIIHD"
    };
    private static readonly HashSet<string> Other = new(StringComparer.Ordinal)
    {
        "FrostOrb", "EmberOrb", "Phasing", "HealingBloomAscended", "TranscendentCausality"
    };

    internal static void Install()
    {
        if (installed || !ModsConfig.IsActive(ForeignPackage)) return;
        try
        {
            Type foreign = AccessTools.TypeByName("AIPsycasts.PatchPawnGroupKindWorkerNormal_GeneratePsycasters");
            Type selfPatch = AccessTools.TypeByName("AIPsycasts.JobGiver_AIFightEnemy_NotSelfCastHarmfulAbility");
            if (foreign == null || selfPatch == null)
            {
                Log.Warning("[PCL10/AP11] AI mod is active but its known 1.3 classes were not loaded; bridge disabled.");
                return;
            }
            enabledField = AccessTools.Field(foreign, "enabledAbilities");
            maxField = AccessTools.Field(foreign, "maxPsycastLvAllowed");
            scaleField = AccessTools.Field(foreign, "psycastScaleMonth");
            MethodInfo foreignTranspiler = AccessTools.Method(selfPatch, "Transpiler");
            MethodInfo fight = AccessTools.Method(typeof(JobGiver_AIFightEnemy), "GetAbilityJob",
                new[] { typeof(Pawn), typeof(Thing) });
            MethodInfo target = AccessTools.Method(typeof(Ability), "AICanTargetNow", new[] { typeof(LocalTargetInfo) });
            MethodInfo job = AccessTools.Method(typeof(Ability), "GetJob",
                new[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo) });
            MethodInfo generate = AccessTools.Method(typeof(PawnGroupKindWorker_Normal), "GeneratePawns",
                new[] { typeof(PawnGroupMakerParms), typeof(PawnGroupMaker), typeof(List<Pawn>), typeof(bool) });
            if (enabledField?.FieldType != typeof(Dictionary<string, bool>) ||
                maxField?.FieldType != typeof(int) || scaleField?.FieldType != typeof(int) ||
                foreignTranspiler == null || target == null || job == null || generate == null ||
                !VerifiedFightLayout(fight))
            {
                Log.Warning("[PCL10/AP11] Unknown AI/RimWorld method layout. No compatibility patches applied.");
                return;
            }
            var h = new Harmony("phillipfrei.psycasterlvl10.ap11");
            // Prevent the old transpiler from running when the foreign mod initializes later.
            // If it already ran, remove only that exact patch, not other patches or the foreign mod.
            h.Patch(foreignTranspiler, prefix: Method(nameof(ReplaceForeignTranspiler), Priority.First));
            if (Harmony.GetPatchInfo(fight)?.Transpilers.Any(p => p.PatchMethod == foreignTranspiler) == true)
                h.Unpatch(fight, foreignTranspiler);
            h.Patch(fight, transpiler: Method(nameof(VerifiedSelfTranspiler), Priority.Last),
                postfix: Method(nameof(FallbackFightJob), Priority.Last));
            h.Patch(target, postfix: Method(nameof(GuardTarget), Priority.Last));
            h.Patch(job, prefix: Method(nameof(GuardJob), Priority.First));
            var late = Method(nameof(ExtendGeneratedPsycasters), Priority.Last);
            late.after = new[] { ForeignOwner };
            h.Patch(generate, postfix: late);
            installed = true;
            Log.Message("[PCL10/AP11] Optional AI bridge installed. Per-ability AI mod settings are respected.");
        }
        catch (Exception ex)
        {
            installed = false;
            Log.Warning("[PCL10/AP11] Optional AI bridge could not initialize: " + ex);
        }
    }

    private static HarmonyMethod Method(string name, int priority) =>
        new HarmonyMethod(AccessTools.Method(typeof(PCL10_AP11OptionalAI), name)) { priority = priority };

    // Verified against the uploaded Assembly-CSharp.dll: static Job GetAbilityJob(Pawn, Thing).
    // We check the actual field-load pattern and local types instead of assuming 1.6 local positions.
    private static bool VerifiedFightLayout(MethodInfo method)
    {
        if (method == null || !method.IsStatic || method.ReturnType != typeof(Job)) return false;
        var body = method.GetMethodBody();
        var field = AccessTools.Field(typeof(TargetingParameters), "canTargetSelf");
        if (body == null || field == null || body.LocalVariables.Count < 5 ||
            body.LocalVariables[0].LocalType != typeof(List<Ability>) ||
            body.LocalVariables[4].LocalType != typeof(int)) return false;
        byte[] bytes = body.GetILAsByteArray();
        byte[] token = BitConverter.GetBytes(field.MetadataToken);
        int matches = 0;
        for (int i = 0; i + 5 < bytes.Length; i++)
            if (bytes[i] == 0x7b && bytes.Skip(i + 1).Take(4).SequenceEqual(token) &&
                (bytes[i + 5] == 0x2c || bytes[i + 5] == 0x39)) matches++;
        return matches == 1;
    }

    private static bool ReplaceForeignTranspiler(IEnumerable<CodeInstruction> __0,
        ref IEnumerable<CodeInstruction> __result)
    {
        __result = __0;
        return false;
    }

    private static IEnumerable<CodeInstruction> VerifiedSelfTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = instructions.ToList();
        var field = AccessTools.Field(typeof(TargetingParameters), "canTargetSelf");
        var getter = AccessTools.PropertyGetter(typeof(List<Ability>), "Item");
        var matches = new List<int>();
        for (int i = 5; i + 1 < list.Count; i++)
        {
            if (list[i].opcode != OpCodes.Ldfld || !Equals(list[i].operand, field)) continue;
            if (list[i + 1].opcode != OpCodes.Brfalse && list[i + 1].opcode != OpCodes.Brfalse_S) continue;
            if (list[i + 1].labels.Count != 0 || list[i + 1].blocks.Count != 0) continue;
            if (list[i - 5].opcode != OpCodes.Ldloc_0 ||
                (list[i - 4].opcode != OpCodes.Ldloc_S && list[i - 4].opcode != OpCodes.Ldloc) ||
                list[i - 3].opcode != OpCodes.Callvirt || !Equals(list[i - 3].operand, getter)) continue;
            if (list[i - 2].operand is not MethodInfo v || v.Name != "get_verb" ||
                list[i - 1].operand is not MethodInfo t || t.Name != "get_targetParams") continue;
            matches.Add(i);
        }
        if (matches.Count != 1)
        {
            if (!warnedLayout)
            {
                warnedLayout = true;
                Log.Warning("[PCL10/AP11] AI self-cast instruction pattern changed; no unsafe IL inserted.");
            }
            return list;
        }
        int at = matches[0];
        // Reuse the actual ability list/index/get_Item instructions from the matched stack expression.
        // Our predicate takes only Ability, so it never loads argument 1 (Thing) as a Pawn.
        list.InsertRange(at + 1, new[]
        {
            new CodeInstruction(list[at - 5].opcode, list[at - 5].operand),
            new CodeInstruction(list[at - 4].opcode, list[at - 4].operand),
            new CodeInstruction(list[at - 3].opcode, list[at - 3].operand),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PCL10_AP11OptionalAI), nameof(SelfSafe))),
            new CodeInstruction(OpCodes.And)
        });
        return list;
    }

    private static bool SelfSafe(Ability ability) =>
        ability != null && ability.pawn != null && ability.AICanTargetNow(ability.pawn);

    private static bool Own(AbilityDef d) => d?.defName?.StartsWith(OwnPrefix, StringComparison.Ordinal) == true;
    private static string Key(AbilityDef d) => d.defName.Substring(OwnPrefix.Length);
    internal static bool Approved(string k) => Enemy.Contains(k) || EnemyArea.ContainsKey(k) ||
        Healing.ContainsKey(k) || Protection.ContainsKey(k) || Other.Contains(k);
    private static bool Enabled(AbilityDef d) =>
        enabledField?.GetValue(null) is Dictionary<string, bool> enabled &&
        enabled.TryGetValue(d.defName, out bool yes) && yes;
    private static bool Npc(Pawn p) => p != null && p.Faction != null && p.Faction != Faction.OfPlayer &&
        p.HostFaction != Faction.OfPlayer && !p.IsPlayerControlled && p.RaceProps.Humanlike;
    private static bool OwnNpc(Ability a) => installed && a != null && Own(a.def) && Npc(a.pawn);
    private static bool LivingOnMap(Pawn p, Map map) => p != null && p.Spawned && p.Map == map && !p.Dead;
    private static bool Foe(Pawn p, Pawn caster) => LivingOnMap(p, caster.Map) && p != caster && !p.Downed && p.HostileTo(caster);
    private static bool Friend(Pawn p, Pawn caster) => LivingOnMap(p, caster.Map) && p.Faction == caster.Faction && !p.RaceProps.IsMechanoid;
    private static bool Has(Pawn p, string name) =>
        !string.IsNullOrEmpty(name) && p.health.hediffSet.hediffs.Any(h => h.def.defName == name);
    private static bool Injured(Pawn p) => p.health.summaryHealth.SummaryHealthPercent < .95f ||
        p.health.hediffSet.hediffs.Any(h => h.def.isBad && h.def != HediffDefOf.PsychicAmplifier);
    private static bool ThreatNear(Pawn p, Pawn caster) =>
        p.Map.mapPawns.AllPawnsSpawned.Any(q => Foe(q, caster) && q.Position.InHorDistOf(p.Position, 25f));

    private static bool BetterBuffAlready(Pawn p, string k)
    {
        if (k == "SpeedI") return Has(p, "PCL10_SpeedIIHD") || Has(p, "PCL10_SpeedIIIHD");
        if (k == "SpeedII") return Has(p, "PCL10_SpeedIIIHD");
        if (k == "HealingBoostI") return Has(p, "PCL10_HealingBoostIIHD");
        if (k == "KineticShieldI") return Has(p, "PCL10_KineticShieldIIHD");
        return false;
    }

    internal static bool Allowed(Ability a, LocalTargetInfo target, bool requireExternalSetting = true)
    {
        Pawn caster = a.pawn;
        if (!caster.Spawned || caster.Map == null || !target.IsValid || (requireExternalSetting && !Enabled(a.def)) ||
            a.def.level > caster.GetPsylinkLevel()) return false;
        string k = Key(a.def);
        if (!Approved(k)) return false;
        Map map = caster.Map;
        Pawn p = target.Pawn;
        if (Enemy.Contains(k))
        {
            if (!Foe(p, caster)) return false;
            if (k == "FlameShot" && map.mapPawns.AllPawnsSpawned.Any(q =>
                LivingOnMap(q, map) && !q.HostileTo(caster) && q.Position.InHorDistOf(p.Position, 2f))) return false;
            if (k == "Stun") return p.stances?.stunner?.StunTicksLeft <= 5;
            if (k == "Strip") return p.apparel != null && p.apparel.WornApparel.Count > 0;
            if (k == "ArmorBreak") return !Has(p, "PCL10_ArmorBreakHD");
            if (k == "SkillDrain") return p.skills != null && caster.psychicEntropy != null;
            return true;
        }
        if (EnemyArea.TryGetValue(k, out float radius))
        {
            if (!target.Cell.InBounds(map)) return false;
            // Do not assume the effect's friendly-fire protection is sufficient (e.g. falling debris).
            var nearby = map.mapPawns.AllPawnsSpawned.Where(q => LivingOnMap(q, map) &&
                q.Position.InHorDistOf(target.Cell, radius)).ToList();
            return nearby.Count(q => Foe(q, caster)) >= 2 && nearby.All(q => q.HostileTo(caster));
        }
        if (Healing.TryGetValue(k, out string heal))
        {
            if (!Friend(p, caster) || Has(p, heal) || BetterBuffAlready(p, k)) return false;
            return k == "Haemostasis" ? p.health.hediffSet.BleedRateTotal > 0f : Injured(p);
        }
        if (Protection.TryGetValue(k, out string shield))
        {
            if (!Friend(p, caster) || Has(p, shield) || BetterBuffAlready(p, k)) return false;
            return ThreatNear(p, caster);
        }
        if (k == "Phasing")
        {
            return p == caster && !Has(caster, "PCL10_PhasingHD") &&
                map.mapPawns.AllPawnsSpawned.Any(q => Foe(q, caster) &&
                    q.Position.InHorDistOf(caster.Position, 20f) &&
                    !GenSight.LineOfSight(caster.Position, q.Position, map));
        }
        if (k == "HealingBloomAscended" || k == "TranscendentCausality")
        {
            if (k == "HealingBloomAscended" && p != caster) return false;
            float r = k == "HealingBloomAscended" ? 10f : 8f;
            string hd = k == "HealingBloomAscended" ? "PCL10_HealingBloomAscendedHD" : "PCL10_CausalityHD";
            return target.Cell.InBounds(map) && map.mapPawns.AllPawnsSpawned.Count(q => Friend(q, caster) &&
                q.Position.InHorDistOf(target.Cell, r) && !Has(q, hd) &&
                (k == "HealingBloomAscended" ? Injured(q) : ThreatNear(q, caster))) >= 2;
        }
        if (k == "FrostOrb" || k == "EmberOrb")
        {
            if (!target.Cell.InBounds(map) || !target.Cell.Walkable(map)) return false;
            Room room = target.Cell.GetRoom(map);
            if (room == null || room.UsesOutdoorTemperature || caster.Position.GetRoom(map) == room) return false;
            var occupants = map.mapPawns.AllPawnsSpawned.Where(q => LivingOnMap(q, map) &&
                q.Position.GetRoom(map) == room).ToList();
            if (!occupants.Any(q => Foe(q, caster)) || occupants.Any(q => !q.HostileTo(caster))) return false;
            // Avoid refreshing an existing temperature orb or counteracting an earlier cast.
            foreach (string defName in new[] { "PCL10_FrostOrbThing", "PCL10_EmberOrbThing" })
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (def != null && map.listerThings.ThingsOfDef(def).Any(t => t.Spawned && t.Position.GetRoom(map) == room))
                    return false;
            }
            return k == "FrostOrb" ? room.Temperature > -15f : room.Temperature < 90f;
        }
        return false;
    }

    private static void GuardTarget(Ability __instance, LocalTargetInfo __0, ref bool __result)
    {
        if (__result && OwnNpc(__instance)) __result = Allowed(__instance, __0);
    }

    private static bool GuardJob(Ability __instance, LocalTargetInfo __0, ref Job __result)
    {
        if (!OwnNpc(__instance) || Allowed(__instance, __0)) return true;
        __result = null;
        return false;
    }

    // Vanilla often tests only the enemy or self, not wounded allies or location-only targets.
    // Only add a candidate if vanilla/other mods did not already find an ability job.
    // Always go through native CanCast, AICanTargetNow, verb hit checks and GetJob.
    private static void FallbackFightJob(Pawn __0, Thing __1, ref Job __result)
    {
        Pawn caster = __0;
        if (!installed || __result != null || !Npc(caster) || !caster.Spawned ||
            caster.abilities == null || __1 is not Pawn enemy || !Foe(enemy, caster)) return;
        Map map = caster.Map;
        var allies = map.mapPawns.AllPawnsSpawned.Where(p => Friend(p, caster))
            .OrderBy(p => p.health.summaryHealth.SummaryHealthPercent).Take(12).ToList();
        foreach (Ability a in caster.abilities.AllAbilitiesForReading.Where(a => Own(a.def) && Enabled(a.def))
            .OrderBy(a => Healing.ContainsKey(Key(a.def)) ? 0 : Protection.ContainsKey(Key(a.def)) ? 1 : 2)
            .ThenByDescending(a => a.def.level))
        {
            string k = Key(a.def);
            if (!Approved(k) || !a.CanCast) continue;
            var targets = new List<LocalTargetInfo>();
            if (Enemy.Contains(k)) targets.Add(enemy);
            else if (EnemyArea.ContainsKey(k) || k == "FrostOrb" || k == "EmberOrb")
                targets.Add(enemy.Position);
            else if (k == "Phasing" || k == "HealingBloomAscended") targets.Add(caster);
            else if (k == "TranscendentCausality")
            {
                targets.Add(caster.Position);
                foreach (Pawn ally in allies) targets.Add(ally.Position);
            }
            else foreach (Pawn ally in allies) targets.Add(ally);
            foreach (LocalTargetInfo target in targets)
            {
                if (!Allowed(a, target) || !a.AICanTargetNow(target)) continue;
                if (target.Pawn != caster && !a.verb.CanHitTarget(target)) continue;
                Job candidate = a.GetJob(target, target);
                if (candidate == null) continue;
                __result = candidate;
                return;
            }
        }
    }

    // Extend only newly generated hostile, already level-six psycasters. The external mod must
    // have its maximum set to six, a supported enabled high-level cast, and enough growth time.
    // Respect AP1's player transcendence gate; the bypass is scoped to this NPC level-up.
    private static void ExtendGeneratedPsycasters(List<Pawn> __2)
    {
        if (!installed || PsycasterLevel10Mod.Settings?.enableAdvancedEnemyPsylinks != true ||
            maxField?.GetValue(null) is not int foreignMax || foreignMax != 5 || __2 == null ||
            scaleField?.GetValue(null) is not int scale) return;
        foreach (Pawn pawn in __2)
        {
            if (!Npc(pawn) || !pawn.Faction.HostileTo(Faction.OfPlayer) || pawn.abilities == null ||
                pawn.GetPsylinkLevel() != 6 || pawn.Dead) continue;
            var amplifier = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.PsychicAmplifier) as Hediff_Psylink;
            if (amplifier == null) continue;
            for (int level = 7; level <= 10; level++)
            {
                if (scale > 0 && (long)Find.TickManager.TicksGame < (long)(level - 1) * scale) break;
                var before = pawn.abilities.AllAbilitiesForReading.Select(a => a.def).ToHashSet();
                var candidates = DefDatabase<AbilityDef>.AllDefsListForReading.Where(d =>
                    Own(d) && d.level == level && Approved(Key(d)) && Enabled(d) && !before.Contains(d)).ToList();
                if (candidates.Count == 0 || !Rand.Chance(.20f)) break;
                try
                {
                    TranscendGate.PermitCount++;
                    amplifier.ChangeLevel(1);
                }
                finally { TranscendGate.PermitCount--; }
                if (pawn.GetPsylinkLevel() != level) break;
                foreach (Ability gained in pawn.abilities.AllAbilitiesForReading.ToList())
                    if (!before.Contains(gained.def) && gained.def.level == level)
                        pawn.abilities.RemoveAbility(gained.def);
                pawn.abilities.GainAbility(candidates.RandomElement());
            }
        }
    }
}
