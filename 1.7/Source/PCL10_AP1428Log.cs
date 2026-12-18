using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

// Keep the rendered account even when a pawn or a delayed caster is discarded.
public sealed class LogEntry_PCL10Spell : LogEntry_DamageResult
{
    private Pawn caster, victim;
    private string account;
    public LogEntry_PCL10Spell() : base(DefDatabase<LogEntryDef>.GetNamed("PCL10_SpellLog")) {}
    public LogEntry_PCL10Spell(Pawn source, Pawn target, string text) : this()
    { caster=source; victim=target; account=text; }
    public override bool Concerns(Thing t) => t!=null && (t==caster || t==victim);
    public override IEnumerable<Thing> GetConcerns()
    {
        if(caster!=null) yield return caster;
        if(victim!=null && victim!=caster) yield return victim;
    }
    protected override BodyDef DamagedBody() => victim?.RaceProps?.body;
    protected override string ToGameStringFromPOV_Worker(Thing pov,bool forceLog) => account ?? "?";
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref caster,"spellCaster");
        Scribe_References.Look(ref victim,"spellVictim");
        Scribe_Values.Look(ref account,"spellAccount");
    }
}

// Informational only. No stat stages, pain, bleeding or additional injury.
public sealed class Hediff_PCL10Cause : Hediff
{
    public override bool ShouldRemove => pawn!=null && !pawn.Dead;
    public override string LabelBase => sourceLabel ?? base.LabelBase;
}

internal static class AP1428
{
    internal struct Structures
    {
        private int count;
        private float damage;
        internal void Add(DamageWorker.DamageResult hit)
        {
            if(hit==null || hit.totalDamageDealt<=0f) return;
            count++;
            damage+=hit.totalDamageDealt;
        }
        internal void Report(Pawn caster,string id)
        {
            if(count>0) Record(caster,null,id,detail:"PCL10_StructureHits".Translate(count,damage.ToString("0.##")));
        }
    }

    internal static string Name(string id) =>
        DefDatabase<AbilityDef>.GetNamedSilentFail(id)?.LabelCap.ToString() ?? id;

    internal static void Record(Pawn caster, Thing target, string id, DamageWorker.DamageResult result=null,
        string detail=null, bool fatal=false, Hediff effect=null)
    {
        try
        {
            Pawn victim=target as Pawn;
            if(victim==null && caster==null) return;
            if(result!=null && victim==null && target is not Building) return;
            string spell=Name(id);
            string source=(caster?.LabelShortCap.ToString() ?? "?")+" · "+spell;
            string text=source;
            if(target!=null) text+=" → "+target.LabelShortCap;
            if(result!=null) text+=" · "+"PCL10_DamageAmount".Translate(result.totalDamageDealt.ToString("0.##"));
            if(!string.IsNullOrEmpty(detail)) text+=" · "+detail;
            bool killed=victim?.Dead==true && (fatal || (result!=null && result.totalDamageDealt>0));
            if(fatal && victim!=null && !victim.Dead && (id=="PCL10_Execute" || id=="PCL10_ExecutionRange"))
                text+=" · "+"PCL10_ExecutionSurvived".Translate();
            if(killed) text+=" · "+"PCL10_Fatal".Translate();
            var entry=new LogEntry_PCL10Spell(caster,victim,text);
            Find.BattleLog.Add(entry);
            if(result!=null && victim!=null) result.AssociateWithLog(entry);
            if(effect!=null) { effect.sourceLabel=spell; effect.combatLogText=text; }
            if(killed) MarkDeath(caster,victim,spell,text);
        }
        catch(Exception ex) { Log.WarningOnce("[PCL10] Spell log: "+ex,1428001); }
    }

    internal static void MarkDeath(Pawn caster,Pawn victim,string spell,string text)
    {
        try
        {
            if(victim?.Dead==true && victim.Corpse!=null && victim.health?.hediffSet!=null)
            {
                var cause=DefDatabase<HediffDef>.GetNamed("PCL10_SpellCause");
                if(victim.health.hediffSet.HasHediff(cause)) return;
                Hediff marker=HediffMaker.MakeHediff(cause,victim);
                marker.sourceLabel="PCL10_Cause".Translate(spell,caster?.LabelShortCap.ToString() ?? "?");
                marker.combatLogText=text;
                victim.health.hediffSet.AddDirect(marker);
            }
        }
        catch(Exception ex) { Log.WarningOnce("[PCL10] Spell log: "+ex,1428002); }
    }

    internal static void Stun(Pawn caster,Pawn target,string id,int ticks)
    {
        var stunner=target.stances?.stunner;
        if(stunner==null) return;
        int before=stunner.StunTicksLeft;
        stunner.StunFor(ticks,caster);
        if(stunner.StunTicksLeft>before) Record(caster,target,id);
    }
}
