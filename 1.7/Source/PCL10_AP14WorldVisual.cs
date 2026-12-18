using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// AP14: exclusively visual layers, independent of gameplay ticks and save-state.
// Materials are shared and alpha is quantized to avoid creating a material per frame.
public static class AP14WorldFx
{
    private static readonly Color32[] Palette = {
        new Color32(255,255,255,255),
        new Color32(81,197,221,255), new Color32(70,155,238,255),
        new Color32(93,105,215,255), new Color32(142,128,232,255),
        new Color32(179,134,241,255), new Color32(166,99,217,255),
        new Color32(206,88,193,255), new Color32(232,124,150,255),
        new Color32(236,82,96,255), new Color32(249,225,164,255)
    };
    public static Color Level(int level) => Palette[Mathf.Clamp(level,0,10)];
    private static readonly Dictionary<string, Texture2D> Textures = new();
    private const int MaxOverlayDrawsPerFrame = 384;
    private static int visualFrame = -1, overlayDraws;
    private static bool rendererFailed;
    public static void Draw(string mask, Vector3 pos, float size, Color tint, float opacity, float angle=0f)
        => DrawShape(mask,pos,size,tint,opacity,angle,1f);

    internal static void DrawGround(string mask, Vector3 pos, float size, Color tint, float opacity)
        => DrawShape(mask,pos,size,tint,opacity,0f,1f,true);

    // Non-square cosmetic beam segments use exactly the same renderer safeguards.
    internal static void DrawShape(string mask, Vector3 pos, float size, Color tint, float opacity, float angle, float widthScale, bool ground=false)
    {
        if (rendererFailed || size <= 0f || opacity <= 0f || Find.CurrentMap == null) return;
        try
        {
            int frame = Time.frameCount;
            if (frame != visualFrame) { visualFrame = frame; overlayDraws = 0; }
            if (overlayDraws >= MaxOverlayDrawsPerFrame) return;
            // Keep fields that partly overlap the viewport, including large shields.
            if (!Find.CameraDriver.CurrentViewRect.ExpandedBy(Mathf.CeilToInt(size*.75f)+2).Contains(pos.ToIntVec3()))
                return;
            tint.a = Mathf.Round(Mathf.Clamp01(opacity)*15f)/15f;
            if (tint.a <= 0f) return;
            string path = "PCL10/World/Effects/" + mask;
            if (!Textures.TryGetValue(path, out Texture2D tex))
            {
                tex = ContentFinder<Texture2D>.Get(path, false);
                Textures[path] = tex;
                if (tex == null || tex == BaseContent.BadTex)
                    Log.Warning("[PCL10/AP14.8] Missing optional effect texture: " + path);
            }
            if (tex == null || tex == BaseContent.BadTex) return;
            Material mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, tint);
            pos.y = ground ? AltitudeLayer.FloorEmplacement.AltitudeFor() + .005f
                           : AltitudeLayer.MoteOverheadLow.AltitudeFor() + .015f;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos,
                Quaternion.Euler(0f,angle,0f), new Vector3(size*widthScale,1f,size)), mat, 0);
            overlayDraws++;
        }
        catch (Exception ex)
        {
            // A renderer incompatibility must not break gameplay or flood Player.log.
            // Main ThingDef graphics remain in the native rendering path.
            rendererFailed = true;
            Log.Error("[PCL10/AP14.8] Optional animated overlays disabled for this session: " + ex);
        }
    }
    public static Vector3 OrbOffset(Thing thing)
    {
        float t = (Find.TickManager.TicksGame % 36000) / 60f;
        return new Vector3(0f,0f,.10f * Mathf.Sin(t*2.2f + thing.thingIDNumber*.173f));
    }
    public static void Burst(Map map, IntVec3 cell, string kind)
    {
        if (map == null || !cell.InBounds(map)) return;
        map.GetComponent<MapComponent_AP14WorldFx>()?.AddBurst(cell,kind);
    }
    public static void ShieldHit(Pawn pawn,int level)
    {
        if (pawn?.Spawned != true || pawn.Map == null) return;
        pawn.Map.GetComponent<MapComponent_AP14WorldFx>()?.AddBurst(pawn.Position,"shield",level);
    }
    public static void Beam(Map map, IntVec3 from, IntVec3 to, int level)
    {
        if (map == null || !from.InBounds(map) || !to.InBounds(map)) return;
        map.GetComponent<MapComponent_AP14WorldFx>()?.AddBeam(from,to,level);
    }
    public static void Impact(Map map, IntVec3 cell, int level, float radius, bool inward=false)
    {
        if (map == null || !cell.InBounds(map)) return;
        map.GetComponent<MapComponent_AP14WorldFx>()?.Add(cell,level,radius,inward);
    }
}

// Move only the drawn sprite, not the thing, its temperature source or its cell.
public sealed class Thing_AP14FloatingOrb : ThingWithComps
{
    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        base.DrawAt(drawLoc + AP14WorldFx.OrbOffset(this), flip);
    }
}

// One small history per visible airborne object. No simulation RNG or persisted state.
public sealed class AP14FlightTrail
{
    private readonly Vector3[] samples = new Vector3[5];
    private int count, lastTick = -1;
    public void Draw(Thing thing, Vector3 pos, int level, float size)
    {
        if (!thing.Spawned || thing.Map != Find.CurrentMap || thing.Position.Fogged(thing.Map)) return;
        int now = Find.TickManager.TicksGame;
        if (lastTick < 0 || now < lastTick || now-lastTick > 12) count=0;
        if (count==0 || (now-lastTick>=2 && (pos-samples[0]).sqrMagnitude>.0004f))
        {
            for(int i=Math.Min(count,4);i>0;i--) samples[i]=samples[i-1];
            samples[0]=pos;
            count=Math.Min(count+1,5);
            lastTick=now;
        }
        for(int i=1;i<count;i++)
        {
            Vector3 delta=samples[i-1]-samples[i];
            IntVec3 sampleCell=samples[i].ToIntVec3();
            if(delta.sqrMagnitude>16f || !sampleCell.InBounds(thing.Map) || sampleCell.Fogged(thing.Map)) continue;
            float angle=Mathf.Atan2(delta.x,delta.z)*57.29578f;
            AP14WorldFx.Draw("Trail",samples[i],size*(1f-i*.12f),
                AP14WorldFx.Level(level),.55f*(1f-i/5f),angle);
        }
    }
}

public sealed class CompProperties_AP14WorldVisual : CompProperties
{
    public string mode = "";
    public int level;
    public CompProperties_AP14WorldVisual() => compClass = typeof(Comp_AP14WorldVisual);
}
public sealed class Comp_AP14WorldVisual : ThingComp
{
    private CompProperties_AP14WorldVisual Props => (CompProperties_AP14WorldVisual)props;
    private int lastHit = -100000;
    public void NotifyHit() => lastHit = Find.TickManager.TicksGame;
    public override void PostDraw()
    {
        base.PostDraw();
        if (!parent.Spawned || parent.Map != Find.CurrentMap || parent.Position.Fogged(parent.Map)) return;
        int now = Find.TickManager.TicksGame;
        float t = (now % 36000) / 60f;
        float phase = t*2f + parent.thingIDNumber*.173f;
        float pulse = .5f+.5f*Mathf.Sin(phase);
        float size = parent.def.graphicData.drawSize.x;
        Vector3 p = parent.DrawPos;
        Color col = AP14WorldFx.Level(Props.level);
        switch (Props.mode)
        {
            case "cold": case "warm": case "frost": case "ember":
                if (parent is Thing_AP14FloatingOrb) p += AP14WorldFx.OrbOffset(parent);
                AP14WorldFx.Draw("Aura",p,size*1.35f,col,.14f+.10f*pulse);
                AP14WorldFx.Draw("EnergyRing",p,size*1.22f,col,.36f,t*22f);
                bool cold = Props.mode=="cold" || Props.mode=="frost";
                for (int i=0;i<3;i++)
                {
                    float a=phase*.6f+i*2.0944f;
                    Vector3 q=p+new Vector3(Mathf.Cos(a)*size*.50f,0f,Mathf.Sin(a)*size*.50f);
                    AP14WorldFx.Draw(cold?"FrostParticle":"FlameMask",q,size*.17f,
                        cold?new Color(.70f,.92f,1f):new Color(1f,.60f,.18f),.50f,a*57.2958f);
                }
                break;
            case "trap":
                AP14WorldFx.Draw("EnergyRing",p,size*1.15f,col,.35f+.25f*pulse);
                break;
            case "screen":
                var screen = parent.TryGetComp<Comp_AP3SkipScreen>();
                if (screen != null)
                {
                    float hit = Mathf.Clamp01(1f-(now-lastHit)/18f);
                    AP14WorldFx.Draw("ShieldField",p,screen.Props.radius*2f,col,.22f+.30f*hit);
                    AP14WorldFx.Draw("EnergyRing",p,screen.Props.radius*2f,col,.30f+.35f*hit);
                    AP14WorldFx.Draw("Aura",p,size*1.3f,col,.25f+.2f*pulse);
                }
                break;
            case "portal":
                AP14WorldFx.Draw("PortalSwirl",p,size*.82f,col,.32f,t*28f);
                AP14WorldFx.Draw("Aura",p,size*1.15f,col,.13f+.13f*pulse);
                break;
            case "gravity": case "reverse":
                var anchor=parent.TryGetComp<Comp_AP4GravityAnchor>();
                if(anchor!=null)
                {
                    float progress=anchor.VisualProgress;
                    float extent=anchor.Props.radius*2f;
                    float fraction=anchor.Props.reverse?progress:1f-progress;
                    AP14WorldFx.Draw("Shockwave",p,Mathf.Max(size,extent*fraction),col,.38f);
                    AP14WorldFx.Draw("EnergyRing",p,extent,col,.16f);
                    AP14WorldFx.Draw("Aura",p,size*1.2f,col,.28f+.24f*pulse);
                }
                break;
            case "rift":
                AP14WorldFx.Draw("Aura",p,size*1.15f,col,.16f+.18f*pulse);
                for(int i=0;i<3;i++)
                {
                    float a=phase+i*2.0944f;
                    AP14WorldFx.Draw("Shard",p+new Vector3(Mathf.Sin(a)*size*.42f,0f,
                        Mathf.Cos(a)*size*.37f),size*.12f,col,.35f+.15f*pulse,a*57.2958f);
                }
                break;
            case "boss":
                Color green=new Color(.58f,.91f,.72f);
                AP14WorldFx.Draw("Aura",p,size*1.25f,green,.20f+.15f*pulse);
                var boss=parent.TryGetComp<Comp_AP5SplinterBoss>();
                if(boss!=null && boss.Shield>0f)
                    AP14WorldFx.Draw("ShieldField",p,boss.Props.interceptRadius*2f,green,
                        .15f+.18f*Mathf.Clamp01(boss.Shield/boss.Props.shieldCapacity));
                break;
        }
    }
}

// Short-lived purely cosmetic impact rings survive the removal of the source object.
// No gameplay state is stored in this component; bounded list and only current map drawn.
public sealed class MapComponent_AP14WorldFx : MapComponent
{
    private sealed class Event
    {
        public IntVec3 cell, origin;
        public int level,start;
        public float radius;
        public bool inward;
        public string kind;
    }
    private readonly List<Event> events = new();
    public MapComponent_AP14WorldFx(Map map) : base(map) {}
    public void Add(IntVec3 cell,int level,float radius,bool inward)
    {
        if(events.Count>=48) events.RemoveAt(0);
        events.Add(new Event{cell=cell,level=level,radius=radius,inward=inward,start=Find.TickManager.TicksGame});
    }
    public void AddBurst(IntVec3 cell,string kind,int level=1)
    {
        if(events.Count>=48) events.RemoveAt(0);
        events.Add(new Event{cell=cell,level=level,radius=1f,kind=kind,start=Find.TickManager.TicksGame});
    }
    public void AddBeam(IntVec3 from,IntVec3 to,int level)
    {
        if(events.Count>=48) events.RemoveAt(0);
        events.Add(new Event{cell=to,origin=from,level=level,kind="beam",start=Find.TickManager.TicksGame});
    }
    public override void MapComponentTick()
    {
        base.MapComponentTick();
        int now=Find.TickManager.TicksGame;
        events.RemoveAll(e=>now-e.start>=48);
    }
    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        if(map!=Find.CurrentMap || events.Count==0) return;
        int now=Find.TickManager.TicksGame;
        foreach(var e in events)
        {
            if (e.cell.Fogged(map)) continue;
            float age=now-e.start;
            float f=Mathf.Clamp01(age/48f);
            Color col=AP14WorldFx.Level(e.level);
            Vector3 p=e.cell.ToVector3Shifted();
            if(e.kind=="beam")
            {
                if(age<24f) DrawBeam(e,p,1f-age/24f);
                continue;
            }
            if(e.kind!=null)
            {
                DrawBurst(e,p,f);
                continue;
            }
            if(age<14f) AP14WorldFx.Draw("ImpactFlash",p,Mathf.Min(e.radius*2f,4f+age*.25f),col,.8f*(1f-age/14f));
            float scale=e.inward?1f-f:f;
            AP14WorldFx.Draw("Shockwave",p,Mathf.Max(.4f,e.radius*2f*scale),col,.65f*(1f-f));
        }
    }
    // A continuous-looking line of overlapping stretched aura segments. Limit
    // sampling to 64 and skip obscured cells; the shared per-frame cap still applies.
    private void DrawBeam(Event e,Vector3 end,float fade)
    {
        Vector3 start=e.origin.ToVector3Shifted();
        Vector3 delta=end-start;
        float length=delta.magnitude;
        Color col=AP14WorldFx.Level(e.level);
        if(length<.1f)
        {
            AP14WorldFx.Draw("ImpactFlash",end,1.4f,col,.85f*fade);
            return;
        }
        int segments=Mathf.Clamp(Mathf.CeilToInt(length),1,64);
        float angle=Mathf.Atan2(delta.x,delta.z)*57.29578f;
        for(int i=0;i<segments;i++)
        {
            Vector3 at=start+delta*((i+.5f)/segments);
            IntVec3 cell=at.ToIntVec3();
            if(!cell.InBounds(map) || cell.Fogged(map)) continue;
            AP14WorldFx.DrawShape("Aura",at,length/segments+ .4f,col,.85f*fade,angle,.30f);
        }
        AP14WorldFx.Draw("ImpactFlash",end,1.4f,col,.9f*fade);
    }
    private static void DrawBurst(Event e,Vector3 p,float f)
    {
        Color psychic=AP14WorldFx.Level(e.level);
        if(e.kind=="shield")
        {
            // Short shared reaction for actual full or partial absorption.
            float fade=Mathf.Clamp01(1f-f*2f);
            AP14WorldFx.Draw("ShieldField",p,1.3f+.35f*f,psychic,.7f*fade);
            AP14WorldFx.Draw("EnergyRing",p,1.1f+.8f*f,psychic,.85f*fade);
            return;
        }
        if(e.kind=="stone" || e.kind=="ignite")
        {
            bool fire=e.kind=="ignite";
            Color element=fire?new Color(1f,.57f,.18f):new Color(.72f,.68f,.60f);
            for(int i=0;i<6;i++)
            {
                float a=i*1.0472f+e.cell.x*.17f+e.cell.z*.11f;
                Vector3 q=p+new Vector3(Mathf.Cos(a),0f,Mathf.Sin(a))*(.15f+f*.75f);
                AP14WorldFx.Draw(fire?"FlameMask":"Shard",q,.32f*(1f-.5f*f),element,.75f*(1f-f),a*57.2958f);
            }
        }
        if(e.kind=="haemostasis")
            AP14WorldFx.Draw("ImpactFlash",p,1.1f+.4f*f,new Color(1f,.76f,.76f),.65f*(1f-f));
        AP14WorldFx.Draw("EnergyRing",p,.65f+1.1f*f,psychic,.5f*(1f-f));
        if(e.kind=="fate" || e.kind=="despair")
            AP14WorldFx.Draw("ImpactFlash",p,1.15f,psychic,.55f*(1f-f));
    }
}
