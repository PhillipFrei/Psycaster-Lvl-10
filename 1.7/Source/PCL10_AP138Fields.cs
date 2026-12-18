using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// Absolute game tick expiration, serialized per map; no change to global plant defs.
public sealed class AP138Field : IExposable
{
    public IntVec3 center;
    public int expiresAt;
    public float radius;
    public Pawn owner;
    public void ExposeData()
    {
        Scribe_Values.Look(ref center, "center");
        Scribe_Values.Look(ref expiresAt, "expiresAt");
        Scribe_Values.Look(ref radius, "radius");
        Scribe_References.Look(ref owner, "owner");
    }
}

public sealed class MapComponent_AP138Fields : MapComponent
{
    public const int ReflectionTicks = 15000;
    public const int GrowthTicks = 30000;
    public const float GrowthMultiplier = 10f;
    private List<AP138Field> reflections = new();
    private List<AP138Field> growth = new();

    public MapComponent_AP138Fields(Map map) : base(map) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref reflections, "PCL10_AP138Reflections", LookMode.Deep);
        Scribe_Collections.Look(ref growth, "PCL10_AP138Growth", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            reflections ??= new();
            growth ??= new();
            reflections.RemoveAll(f => f == null);
            growth.RemoveAll(f => f == null);
        }
    }

    internal void AddReflection(Pawn owner, IntVec3 cell, float radius)
    {
        if (owner == null || owner.Map != map || !cell.InBounds(map) || radius <= 0f) return;
        int now = Find.TickManager.TicksGame;
        // An identical cast refreshes the same area rather than duplicating it.
        reflections.RemoveAll(f => f.owner == owner && f.center == cell && f.radius == radius);
        reflections.Add(new AP138Field { center = cell, owner = owner, radius = radius,
            expiresAt = now + ReflectionTicks });
        CompAbilityEffect_AP3Combat.ReflectProjectiles(map, owner, cell, radius);
    }

    internal void AddGrowth(IntVec3 cell)
    {
        if (!cell.InBounds(map)) return;
        growth.RemoveAll(f => f.center == cell);
        growth.Add(new AP138Field { center = cell, expiresAt = Find.TickManager.TicksGame + GrowthTicks });
    }

    internal bool Accelerates(IntVec3 cell, int now)
    {
        if (!cell.InBounds(map)) return false;
        foreach (var f in growth)
            if (now < f.expiresAt && Math.Abs(cell.x - f.center.x) <= 2 &&
                Math.Abs(cell.z - f.center.z) <= 2)
                return true; // overlapping fields do not multiply each other
        return false;
    }

    // Render directly from saved field state; no extra duration, field objects,
    // simulation ticks or serialized visual state.
    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        if(map!=Find.CurrentMap || (growth.Count==0 && reflections.Count==0)) return;
        int now=Find.TickManager.TicksGame;
        Color col=AP14WorldFx.Level(6);
        float pulse=.5f+.5f*Mathf.Sin((now%36000)*.025f);
        foreach(var f in growth)
        {
            if(f==null || now>=f.expiresAt || !f.center.InBounds(map)) continue;
            // Precisely the same inclusive 5x5 cells as Accelerates().
            for(int x=-2;x<=2;x++)
                for(int z=-2;z<=2;z++)
                {
                    IntVec3 at=f.center+new IntVec3(x,0,z);
                    if(!at.InBounds(map) || at.Fogged(map)) continue;
                    bool edge=Math.Abs(x)==2 || Math.Abs(z)==2;
                    AP14WorldFx.Draw("Aura",at.ToVector3Shifted(),.94f,col,
                        edge?.24f+.10f*pulse:.10f+.04f*pulse);
                }
        }
        foreach(var f in reflections)
        {
            if(f==null || now>=f.expiresAt || f.owner==null || f.owner.Destroyed ||
                f.radius<=0f || !f.center.InBounds(map) || f.center.Fogged(map)) continue;
            Vector3 p=f.center.ToVector3Shifted();
            // The ring mask has 8 transparent edge pixels per side at 256px.
            AP14WorldFx.DrawGround("EnergyRing",p,f.radius*2f*256f/240f,col,.28f+.10f*pulse);
            AP14WorldFx.DrawGround("MassReflectSeal",p,3.5f,Color.white,.80f);
        }
    }

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        int now = Find.TickManager.TicksGame;
        for (int i = reflections.Count - 1; i >= 0; i--)
        {
            var f = reflections[i];
            if (now >= f.expiresAt || f.owner == null || f.owner.Destroyed)
                reflections.RemoveAt(i);
            else
                CompAbilityEffect_AP3Combat.ReflectProjectiles(map, f.owner, f.center, f.radius);
        }
        if (growth.Count != 0 && now % 60 == 0)
            growth.RemoveAll(f => now >= f.expiresAt);
    }
}

[HarmonyPatch(typeof(Plant), nameof(Plant.GrowthRate), MethodType.Getter)]
internal static class Patch_AP138PlantGrowth
{
    private static void Postfix(Plant __instance, ref float __result)
    {
        if (__result <= 0f || !__instance.Spawned) return;
        var fields = __instance.Map?.GetComponent<MapComponent_AP138Fields>();
        if (fields != null && fields.Accelerates(__instance.Position, Find.TickManager.TicksGame))
            __result *= MapComponent_AP138Fields.GrowthMultiplier;
    }
}
