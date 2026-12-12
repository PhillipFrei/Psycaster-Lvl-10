using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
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
