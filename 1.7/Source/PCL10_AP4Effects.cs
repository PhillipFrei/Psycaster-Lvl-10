using System;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>AP4 dispatch; each declared psycast mode performs an actual world action.</summary>
public sealed class CompProperties_AP4Effect : CompProperties_AbilityEffect
{
    public string mode = "";
    public float damage;

    public CompProperties_AP4Effect() => compClass = typeof(CompAbilityEffect_AP4Effect);
}

public sealed class CompAbilityEffect_AP4Effect : CompAbilityEffect
{
    public new CompProperties_AP4Effect Props => (CompProperties_AP4Effect)props;

    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        if (!base.Valid(target, throwMessages)) return false;
        return ValidEffectTarget(target);
    }

    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        if (!base.CanApplyOn(target, dest)) return false;
        return ValidEffectTarget(target);
    }
    public override void DrawEffectPreview(LocalTargetInfo target)
    {
        base.DrawEffectPreview(target);
        if (!target.IsValid || Find.CurrentMap == null || parent.pawn?.Map != Find.CurrentMap ||
            !target.Cell.InBounds(Find.CurrentMap)) return;
        if (Props.mode == "fertility")
        {
            var cells = new System.Collections.Generic.List<IntVec3>(25);
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            {
                IntVec3 c = target.Cell + new IntVec3(x,0,z);
                if (c.InBounds(Find.CurrentMap)) cells.Add(c);
            }
            GenDraw.DrawFieldEdges(cells);
            return;
        }
        float radius = Props.mode switch
        {
            "gravitypulse" => 10f, "reversegravity" => 6f, "meteor" => 7f,
            "cataclysm" => 13f, "multicast" => 6f, "annihilate" => 5f,
            "causality" => 8f, _ => 0f
        };
        if (radius > 0f) GenDraw.DrawRadiusRing(target.Cell, radius);
        if (Props.mode == "cataclysm") GenDraw.DrawRadiusRing(target.Cell, 10f);
    }

    private bool ValidEffectTarget(LocalTargetInfo target)
    {
        Pawn caster = parent.pawn;
        if (caster?.Map == null) return false;
        Pawn pawn = target.Thing as Pawn;
        return Props.mode switch
        {
            "phase" => AP4TimeAndPawns.CanPhase(caster, target.Cell),
            "mindcontrol" => pawn != null && !pawn.Dead && caster.Faction != null,
            "reversetime" => pawn != null && !pawn.Dead,
            "resurrect" => target.Thing is Corpse,
            "unmake" => target.Thing != null && AP4WeaponsMeta.CanUnmake(target.Thing),
            "perfectskip" => AP4TimeAndPawns.CanPerfectSkip(caster,target.Thing),
            "skilldrain" => pawn != null && !pawn.Dead && pawn.skills != null &&
                (EligibleSkill(pawn,SkillDefOf.Shooting) || EligibleSkill(pawn,SkillDefOf.Melee)) &&
                !pawn.health.hediffSet.HasHediff(DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_SkillDrainHD")),
            "graftskip" => pawn != null && !pawn.Dead && pawn.health.hediffSet.hediffs.Exists(h=>h is Hediff_Injury),
            "timeshunt" => pawn != null && !pawn.Dead && pawn!=caster,
            "gammaray" => AP4AdvancedCombat.CanGammaRay(caster, pawn),
            "summonblade" or "summonrifle" => AP4WeaponsMeta.CanSummonWeapon(caster, pawn),
            "multicast" => AP4WeaponsMeta.HasMulticastTargets(caster,target.Cell),
            "organSkip" => pawn != null && !pawn.Dead,
            _ => true,
        };
    }

    private static bool EligibleSkill(Pawn pawn,SkillDef def)
    {
        SkillRecord skill=pawn.skills?.GetSkill(def);
        return skill!=null && !skill.TotallyDisabled && skill.Level>=4;
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn caster = parent.pawn;
        if (caster?.Map == null || !ValidEffectTarget(target)) return;

        switch (Props.mode)
        {
            case "timeshunt": AP4TimeAndPawns.Timeshunt(caster, target); break;
            case "illusion": AP4TimeAndPawns.Illusion(caster, target); break;
            case "phase": AP4TimeAndPawns.Phase(caster, target.Cell); break;
            case "perfectskip": AP4TimeAndPawns.PerfectSkip(caster, target); break;
            case "portal": AP4TimeAndPawns.Portal(caster, target.Cell); break;
            case "graftskip": AP4TimeAndPawns.Graftskip(caster, target); break;
            case "mindcontrol": AP4TimeAndPawns.MindControl(caster, target); break;
            case "reversetime": AP4TimeAndPawns.ReverseTime(caster, target); break;
            case "resurrect": AP4TimeAndPawns.Resurrect(caster, target); break;

            case "summonblade": AP4WeaponsMeta.Summon(caster, true, target.Thing as Pawn); break;
            case "summonrifle": AP4WeaponsMeta.Summon(caster, false, target.Thing as Pawn); break;
            case "echo": AP4WeaponsMeta.GrantBuff(caster, "PCL10_EchoHD"); break;
            case "extend": AP4WeaponsMeta.GrantBuff(caster, "PCL10_ExtendHD"); break;
            case "embed": AP4WeaponsMeta.Embed(caster, target.Cell); break;
            case "organskip": AP4WeaponsMeta.OrganSkip(caster, target); break;
            case "fertility": AP4WeaponsMeta.Fertility(caster, target); break;
            case "skilldrain": AP4WeaponsMeta.SkillDrain(caster, target); break;
            case "multicast": AP4WeaponsMeta.Multicast(caster, target.Cell); break;
            case "unmake": AP4WeaponsMeta.Unmake(caster, target); break;

            case "meteor": AP4AdvancedCombat.Meteor(caster, target.Cell, false); break;
            case "entomb": AP4AdvancedCombat.Entomb(caster, target); break;
            case "gammaray": AP4AdvancedCombat.GammaRay(caster, target, Props.damage); break;
            case "gravitypulse": AP4AdvancedCombat.GravityPulse(caster, target.Cell); break;
            case "reversegravity": AP4AdvancedCombat.ReverseGravity(caster, target.Cell); break;
            case "annihilate": AP4AdvancedCombat.Annihilate(caster, target.Cell); break;
            case "cataclysm": AP4AdvancedCombat.Cataclysm(caster, target.Cell); break;
            case "causality": AP4AdvancedCombat.Causality(caster, target.Cell); break;
            default:
                Log.Error("[PCL10] Unknown AP4 psycast mode " + Props.mode);
                break;
        }
    }
}
