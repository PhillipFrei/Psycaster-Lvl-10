using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// Cosmetic-only cache of existing health and thought state. No new Hediff or
// duration, no global per-frame scan, no RNG, no gameplay/save-state mutation.
public sealed class MapComponent_AP147PawnVisual : MapComponent
{
    private sealed class State
    {
        public Pawn pawn;
        public bool speed,heal,despair;
        public HediffComp_AP3Protection fate;
        public Hediff fireShield;
        public Hediff kinetic;
        public Hediff causality;
        public Vector3 lastPos;
        public bool hasLast;
        public readonly Vector3[] trail = new Vector3[4];
        public int count, lastMove;
    }
    private readonly Dictionary<Pawn,State> active = new();
    private readonly HashSet<Pawn> seen = new();
    private readonly List<Pawn> remove = new();
    private int lastScan=-1000;
    public MapComponent_AP147PawnVisual(Map map) : base(map) {}

    private void Refresh(int now)
    {
        seen.Clear();
        foreach(Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if(pawn.Dead) continue;
            bool speed=false,heal=false,despair=false;
            HediffComp_AP3Protection fate=null;
            Hediff fireShield=null;
            Hediff kinetic=null;
            Hediff causality=null;
            foreach(Hediff h in pawn.health.hediffSet.hediffs)
            {
                switch(h.def.defName)
                {
                    case "PCL10_SpeedIHD": speed=true; break;
                    case "PCL10_HealingBoostIHD": heal=true; break;
                    case "PCL10_FateShieldHD": fate=h.TryGetComp<HediffComp_AP3Protection>(); break;
                    case "PCL10_FireShieldHD": fireShield=h; break;
                    case "PCL10_KineticShieldIHD": case "PCL10_KineticShieldIIHD": kinetic=h; break;
                    case "PCL10_CausalityHD":
                        if(h.TryGetComp<HediffComp_AP4Causality>()!=null) causality=h;
                        break;
                }
            }
            var memories=pawn.needs?.mood?.thoughts?.memories;
            if(memories!=null)
                foreach(Thought_Memory m in memories.Memories)
                    if(m.def.defName=="PCL10_DespairThought") { despair=true; break; }
            if(!speed && !heal && !despair && fate==null && fireShield==null && kinetic==null && causality==null) continue;
            seen.Add(pawn);
            if(!active.TryGetValue(pawn,out State state))
            {
                state=new State{pawn=pawn};
                active.Add(pawn,state);
            }
            state.speed=speed; state.heal=heal; state.despair=despair; state.fate=fate;
            state.fireShield=fireShield;
            state.kinetic=kinetic;
            state.causality=causality;
            if(!speed) {state.count=0;state.hasLast=false;}
        }
        remove.Clear();
        foreach(var pair in active) if(!seen.Contains(pair.Key)) remove.Add(pair.Key);
        foreach(Pawn p in remove) active.Remove(p);
        lastScan=now;
    }
    public override void MapComponentTick()
    {
        base.MapComponentTick();
        if(map!=Find.CurrentMap) {active.Clear();lastScan=-1000;return;}
        int now=Find.TickManager.TicksGame;
        if(now-lastScan>=30 || now<lastScan) Refresh(now);
        if(now%6!=0) return;
        foreach(State state in active.Values)
        {
            Pawn p=state.pawn;
            if(!state.speed || !p.Spawned || p.Dead || p.Map!=map) continue;
            Vector3 at=p.DrawPos;
            float moved=state.hasLast?(at-state.lastPos).sqrMagnitude:0f;
            if(state.hasLast && moved>4f) state.count=0;
            if(state.hasLast && p.pather?.Moving==true && moved>.0004f && moved<=4f)
            {
                for(int i=Math.Min(state.count,3);i>0;i--) state.trail[i]=state.trail[i-1];
                state.trail[0]=state.lastPos;
                state.count=Math.Min(state.count+1,4);
                state.lastMove=now;
            }
            state.lastPos=at; state.hasLast=true;
            if(now-state.lastMove>=24) state.count=0;
        }
    }
    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        if(map!=Find.CurrentMap || active.Count==0) return;
        int now=Find.TickManager.TicksGame;
        Color col=AP14WorldFx.Level(1);
        foreach(State state in active.Values)
        {
            Pawn p=state.pawn;
            if(!p.Spawned || p.Dead || p.Map!=map || p.Position.Fogged(map)) continue;
            Vector3 at=p.DrawPos;
            float pulse=.5f+.5f*Mathf.Sin(now*.045f+p.thingIDNumber*.173f);
            if(state.fireShield!=null && p.health.hediffSet.hediffs.Contains(state.fireShield))
            {
                Color blue=new Color(.18f,.55f,1f,1f);
                AP14WorldFx.DrawGround("Aura",at,1.85f,blue,.36f+.15f*pulse);
                AP14WorldFx.DrawGround("EnergyRing",at,1.48f,blue,.18f+.10f*pulse);
            }
            if(state.kinetic!=null && p.health.hediffSet.hediffs.Contains(state.kinetic))
                AP14WorldFx.DrawGround("KineticSeal",at,2f,Color.white,.80f);
            if(state.speed)
                for(int i=0;i<state.count;i++)
                {
                    IntVec3 cell=state.trail[i].ToIntVec3();
                    if(!cell.InBounds(map) || cell.Fogged(map)) continue;
                    AP14WorldFx.Draw("Trail",state.trail[i],.5f-i*.07f,col,
                        .45f*(1f-i/4f)*Mathf.Clamp01(1f-(now-state.lastMove)/24f));
                }
            if(state.heal)
                AP14WorldFx.Draw("Aura",at,1.35f,col,.16f+.15f*pulse);
            if(state.despair)
                AP14WorldFx.Draw("EnergyRing",at,1.05f,col,.12f+.12f*pulse,-now*.3f);
            // AP14.21.4: five independently twinkling white stars follow the
            // protected pawn. Check the actual cached Hediff on each draw so a
            // consumed or expired charge stops rendering even before Refresh.
            if(state.causality!=null && p.health.hediffSet.hediffs.Contains(state.causality))
            {
                const int starCount=5;
                float phase=(now%36000)*.018f+p.thingIDNumber*.137f;
                for(int i=0;i<starCount;i++)
                {
                    float angle=phase+i*(2f*Mathf.PI/starCount);
                    float twinkle=.5f+.5f*Mathf.Sin(now*.135f+i*2.39f+p.thingIDNumber*.17f);
                    Vector3 q=at+new Vector3(Mathf.Cos(angle)*.58f,0f,Mathf.Sin(angle)*.61f+.08f);
                    IntVec3 cell=q.ToIntVec3();
                    if(!cell.InBounds(map) || cell.Fogged(map)) continue;
                    AP14WorldFx.Draw("Spark",q,.26f+.17f*twinkle,Color.white,.40f+.60f*twinkle);
                }
            }
            if(state.fate!=null && state.fate.FateChargesLeft>0)
            {
                AP14WorldFx.Draw("ShieldField",at,1.3f,col,.15f+.13f*pulse);
                for(int i=0;i<state.fate.FateChargesLeft;i++)
                {
                    Vector3 q=at+new Vector3((i-1)*.18f,0f,.60f);
                    AP14WorldFx.Draw("Spark",q,.14f,col,.8f);
                }
            }
        }
    }
}
