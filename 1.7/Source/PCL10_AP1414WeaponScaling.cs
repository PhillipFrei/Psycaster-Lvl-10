using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// Only the tracked, conjured instance is affected; ordinary native weapons
// retain their original stats. 50 is the AP14.22.1 approved blade primary-hit baseline.
[HarmonyPatch(typeof(Verb_MeleeAttackDamage),"DamageInfosToApply")]
internal static class Patch_AP1414Blade
{
    private static void Postfix(Verb_MeleeAttackDamage __instance,ref IEnumerable<DamageInfo> __result)
    {
        Pawn pawn=__instance.CasterPawn;
        if(pawn==null || !GameComponent_AP1413Temporary.IsConjuredWeapon(__instance.EquipmentSource,true)) return;
        float sensitivity=Math.Max(0f,pawn.GetStatValue(StatDefOf.PsychicSensitivity));
        StatDef melee=DefDatabase<StatDef>.GetNamedSilentFail("MeleeDamageFactor");
        float amount=50f*sensitivity*(melee==null?1f:pawn.GetStatValue(melee));
        __result=ScalePrimary(__result,amount);
    }
    private static IEnumerable<DamageInfo> ScalePrimary(IEnumerable<DamageInfo> source,float amount)
    {
        bool first=true;
        foreach(DamageInfo original in source)
        {
            DamageInfo hit=original;
            if(first) {hit.SetAmount(amount);first=false;}
            yield return hit;
        }
    }
}

// Snapshot sensitivity at launch, including save/load while the projectile
// is in flight. Rifle baseline and native burst are deliberately unchanged.
public sealed class GameComponent_AP1414ProjectileScaling : GameComponent
{
    private List<Projectile> shots=new();
    private List<float> factors=new();
    public GameComponent_AP1414ProjectileScaling(Game game){}
    internal static void Record(Projectile shot,float factor)
    {
        var c=Current.Game?.GetComponent<GameComponent_AP1414ProjectileScaling>();
        if(c==null || shot==null) return;
        int i=c.shots.IndexOf(shot);
        if(i>=0) c.factors[i]=factor;
        else {c.shots.Add(shot);c.factors.Add(factor);}
    }
    internal static float Factor(Projectile shot)
    {
        var c=Current.Game?.GetComponent<GameComponent_AP1414ProjectileScaling>();
        int i=c?.shots.IndexOf(shot)??-1;
        return i<0?1f:c.factors[i];
    }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref shots,"PCL10_AP1414Shots",LookMode.Reference);
        Scribe_Collections.Look(ref factors,"PCL10_AP1414Factors",LookMode.Value);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)
        {
            shots??=new();factors??=new();
            int n=Math.Min(shots.Count,factors.Count);
            if(shots.Count>n) shots.RemoveRange(n,shots.Count-n);
            if(factors.Count>n) factors.RemoveRange(n,factors.Count-n);
        }
    }
    public override void GameComponentTick()
    {
        if(Find.TickManager.TicksGame%60!=0) return;
        for(int i=shots.Count-1;i>=0;i--)
            if(shots[i]==null || shots[i].Destroyed) {shots.RemoveAt(i);factors.RemoveAt(i);}
    }
}
[HarmonyPatch(typeof(Projectile),nameof(Projectile.Launch),new[]{typeof(Thing),typeof(Vector3),typeof(LocalTargetInfo),typeof(LocalTargetInfo),typeof(ProjectileHitFlags),typeof(bool),typeof(Thing),typeof(ThingDef)})]
internal static class Patch_AP1414RifleLaunch
{
    private static void Postfix(Projectile __instance,Thing launcher,Thing equipment)
    {
        if(launcher is Pawn pawn && GameComponent_AP1413Temporary.IsConjuredWeapon(equipment,false))
            GameComponent_AP1414ProjectileScaling.Record(__instance,Math.Max(0f,pawn.GetStatValue(StatDefOf.PsychicSensitivity)));
    }
}
[HarmonyPatch(typeof(Projectile),nameof(Projectile.DamageAmount),MethodType.Getter)]
internal static class Patch_AP1414RifleDamage
{
    private static void Postfix(Projectile __instance,ref int __result)
    {
        float factor=GameComponent_AP1414ProjectileScaling.Factor(__instance);
        if(factor!=1f) __result=Math.Max(0,Mathf.RoundToInt(__result*factor));
    }
}
