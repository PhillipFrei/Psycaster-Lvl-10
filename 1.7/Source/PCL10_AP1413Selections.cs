using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

// Only the five manual multi-stage psycasts are affected. Choose first,
// queue the original native cast second. No refund or entropy manipulation.
public sealed class AP1413Choice : IExposable
{
    public Pawn caster;
    public AbilityDef ability,spell;
    public SkillDef skill;
    public LocalTargetInfo primary,destination,secondary;
    public int mapId,rotation,expiresAt;
    public void ExposeData()
    {
        Scribe_References.Look(ref caster,"caster");
        Scribe_Defs.Look(ref ability,"ability");
        Scribe_Defs.Look(ref spell,"spell");
        Scribe_Defs.Look(ref skill,"skill");
        Scribe_TargetInfo.Look(ref primary,"primary");
        Scribe_TargetInfo.Look(ref destination,"destination");
        Scribe_TargetInfo.Look(ref secondary,"secondary");
        Scribe_Values.Look(ref mapId,"mapId");
        Scribe_Values.Look(ref rotation,"rotation");
        Scribe_Values.Look(ref expiresAt,"expiresAt");
    }
}
public sealed class GameComponent_AP1413Choices : GameComponent
{
    private List<AP1413Choice> pending=new();
    public GameComponent_AP1413Choices(Game game){}
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pending,"PCL10_AP1413PreparedCasts",LookMode.Deep);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)
        {
            pending??=new();
            pending.RemoveAll(p=>p==null || p.caster==null || p.ability==null);
        }
    }
    public void Put(AP1413Choice choice)
    {
        // Only one pending selection per caster, per spell. A new selection
        // replaces an abandoned one; stale jobs cannot execute a different target.
        pending.RemoveAll(p=>p.caster==choice.caster && p.ability==choice.ability);
        pending.Add(choice);
    }
    public void Clear(Pawn caster,AbilityDef ability)
        => pending.RemoveAll(p=>p.caster==caster && p.ability==ability);
    public AP1413Choice Take(Pawn caster,AbilityDef ability,LocalTargetInfo target)
    {
        var p=pending.FirstOrDefault(x=>x.caster==caster && x.ability==ability && x.primary.Equals(target));
        if(p!=null) pending.Remove(p);
        return p;
    }
    public override void GameComponentTick()
    {
        if(Find.TickManager.TicksGame%600==0)
            pending.RemoveAll(p=>p.caster==null || p.caster.Dead || p.caster.Destroyed ||
                p.expiresAt<=Find.TickManager.TicksGame);
    }
}
internal static class AP1413Selections
{
    private static readonly HashSet<string> Manual=new()
        {"PCL10_Learn","PCL10_SkillDrain","PCL10_Graftskip","PCL10_PerfectSkip","PCL10_Multicast"};
    [ThreadStatic] internal static bool Queuing;
    [ThreadStatic] internal static AP1413Choice Active;
    internal static bool IsManual(Ability a)=>a?.pawn?.Faction==Faction.OfPlayer &&
        a.def!=null && Manual.Contains(a.def.defName);
    private static GameComponent_AP1413Choices Store=>Current.Game?.GetComponent<GameComponent_AP1413Choices>();
    internal static AP1413Choice ActiveFor(Pawn caster,string name) =>
        Active?.caster==caster && Active.ability?.defName==name?Active:null;
    internal static AP1413Choice Take(Ability a,LocalTargetInfo target)=>Store?.Take(a.pawn,a.def,target);
    internal static bool Valid(Ability a,AP1413Choice c)
    {
        if(c==null || c.ability!=a.def || c.caster!=a.pawn || a.pawn?.Spawned!=true ||
            a.pawn.Dead || a.pawn.Map.uniqueID!=c.mapId || c.expiresAt<=Find.TickManager.TicksGame ||
            !c.primary.IsValid || !c.primary.Cell.InBounds(a.pawn.Map) ||
            (c.primary.Thing!=null && (!c.primary.Thing.Spawned || c.primary.Thing.Map!=a.pawn.Map)) ||
            !a.CanApplyOn(c.primary)) return false;
        Pawn target=c.primary.Thing as Pawn;
        switch(a.def.defName)
        {
            case "PCL10_Learn":
            case "PCL10_SkillDrain":
                if(target?.skills==null || target.Dead || c.skill==null) return false;
                SkillRecord skill=target.skills.GetSkill(c.skill);
                return skill!=null && !skill.TotallyDisabled &&
                    (a.def.defName=="PCL10_Learn" ||
                     ((c.skill==SkillDefOf.Shooting || c.skill==SkillDefOf.Melee) && skill.Level>=4));
            case "PCL10_Graftskip":
                return AP4TimeAndPawns.CanTransfer(a.pawn,target,c.secondary.Thing as Pawn);
            case "PCL10_PerfectSkip":
                return AP4TimeAndPawns.CanMoveTo(a.pawn,c.primary.Thing,a.pawn.Map,c.secondary.Cell,new Rot4(c.rotation));
            case "PCL10_Multicast":
                return c.spell!=null && AP4WeaponsMeta.HasMulticastTargets(a.pawn,c.primary.Cell) &&
                    AP4WeaponsMeta.MulticastChoices(a.pawn).Any(x=>x.def==c.spell);
        }
        return false;
    }
    private static void Submit(Ability a,AP1413Choice c)
    {
        if(Store==null || !Valid(a,c) || !a.CanCast)
        {
            Messages.Message("PCL10_SelectionInvalid".Translate(),MessageTypeDefOf.RejectInput);
            return;
        }
        Store.Put(c);
        Queuing=true;
        try {a.QueueCastingJob(c.primary,c.destination);}
        finally {Queuing=false;}
    }
    internal static void Open(Ability a,LocalTargetInfo target,LocalTargetInfo dest)
    {
        if(Store==null || a.pawn?.Map==null || !a.CanCast || !a.CanApplyOn(target)) return;
        Store.Clear(a.pawn,a.def);
        var c=new AP1413Choice{caster=a.pawn,ability=a.def,primary=target,destination=dest,
            mapId=a.pawn.Map.uniqueID,expiresAt=Find.TickManager.TicksGame+60000};
        Pawn p=target.Thing as Pawn;
        List<FloatMenuOption> menu=new();
        switch(a.def.defName)
        {
            case "PCL10_Learn":
            case "PCL10_SkillDrain":
                if(p?.skills==null) return;
                foreach(SkillRecord rec in p.skills.skills.Where(s=>!s.TotallyDisabled))
                {
                    if(a.def.defName=="PCL10_SkillDrain" &&
                        ((rec.def!=SkillDefOf.Shooting && rec.def!=SkillDefOf.Melee) || rec.Level<4)) continue;
                    SkillDef skill=rec.def;
                    menu.Add(new FloatMenuOption(skill.LabelCap,()=>{c.skill=skill;Submit(a,c);}));
                }
                break;
            case "PCL10_Multicast":
                foreach(Ability selected in AP4WeaponsMeta.MulticastChoices(a.pawn))
                {
                    AbilityDef spell=selected.def;
                    menu.Add(new FloatMenuOption(spell.LabelCap,()=>{c.spell=spell;Submit(a,c);}));
                }
                break;
            case "PCL10_Graftskip":
                menu.Add(new FloatMenuOption("PCL10_ChooseRecipient".Translate(),()=>
                {
                    var tp=new TargetingParameters{canTargetPawns=true,canTargetSelf=false,
                        canTargetAnimals=true,canTargetMechs=false,canTargetLocations=false,
                        validator=t=>AP4TimeAndPawns.CanTransfer(a.pawn,p,t.Thing as Pawn)};
                    Find.Targeter.BeginTargeting(tp,selected=>{c.secondary=selected;Submit(a,c);});
                }));
                break;
            case "PCL10_PerfectSkip":
                if(target.Thing==null) return;
                int count=target.Thing is Building?4:1;
                for(int i=0;i<count;i++)
                {
                    int rot=count==1?target.Thing.Rotation.AsInt:i;
                    menu.Add(new FloatMenuOption(count==1?"PCL10_ChooseDestination".Translate():
                        "PCL10_ChooseRotation".Translate(new Rot4(rot).ToString()),()=>
                    {
                        c.rotation=rot;
                        var tp=new TargetingParameters{canTargetLocations=true,canTargetPawns=false,
                            canTargetBuildings=false,canTargetItems=false,canTargetSelf=false,
                            validator=t=>AP4TimeAndPawns.CanMoveTo(a.pawn,target.Thing,a.pawn.Map,t.Cell,new Rot4(rot))};
                        Find.Targeter.BeginTargeting(tp,selected=>{c.secondary=selected;Submit(a,c);});
                    }));
                }
                break;
        }
        if(menu.Count>0) Find.WindowStack.Add(new FloatMenu(menu));
        else Messages.Message("PCL10_SelectionInvalid".Translate(),MessageTypeDefOf.RejectInput);
    }
}

[HarmonyPatch(typeof(Ability),nameof(Ability.QueueCastingJob),new[]{typeof(LocalTargetInfo),typeof(LocalTargetInfo)})]
internal static class Patch_AP1413QueueChoice
{
    private static bool Prefix(Ability __instance,LocalTargetInfo target,LocalTargetInfo destination)
    {
        if(AP1413Selections.Queuing || !AP1413Selections.IsManual(__instance)) return true;
        AP1413Selections.Open(__instance,target,destination);
        return false;
    }
}
[HarmonyPatch(typeof(Psycast),nameof(Psycast.Activate),new[]{typeof(LocalTargetInfo),typeof(LocalTargetInfo)})]
internal static class Patch_AP1413ActivateChoice
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(Psycast __instance,LocalTargetInfo target,ref bool __result,out AP1413Choice __state)
    {
        __state=AP1413Selections.Active;
        if(!AP1413Selections.IsManual(__instance)) return true;
        var c=AP1413Selections.Take(__instance,target);
        if(!AP1413Selections.Valid(__instance,c))
        {
            __result=false;
            Messages.Message("PCL10_SelectionInvalid".Translate(),MessageTypeDefOf.RejectInput);
            return false;
        }
        AP1413Selections.Active=c;
        return true;
    }
    private static Exception Finalizer(Exception __exception,AP1413Choice __state)
    {
        AP1413Selections.Active=__state;
        return __exception;
    }
}
