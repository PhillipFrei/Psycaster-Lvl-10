"""85 active individually drawn, deliberately low-detail pictograms for the PCL10 gizmos.

Uniform 64px geometry and a shared 4x antialiasing pipeline. This module
draws ONLY the central glyph; the original background, level colors, frames,
abbreviation and level number remain exactly as before. All art is original.
"""
import math
from PIL import ImageDraw
from gizmo_refinements import REFINED_NAMES, draw_refined

MOTIF_NAMES = set("""FrostOrb EmberOrb Phasing ColdOrb Frostbite WarmOrb Ignite FlameShot ThermalShock
FireShield Firestorm ArchofireBeam ArchotechCataclysm Haemostasis
HealingBoostI HealingBoostII DeepRegeneration
HealingBloomAscended PsychicHealing PurgeBad Resurrect SpeedI SpeedII
SpeedIII Phase Jitterskip FateWeaving KineticShieldI
KineticShieldII PsychicBarrier Skipscreen ComfortShield
TranscendentCausality PsychicCalm Despair DespairPulse Wohnkomfort
FullSupply Awaken Guidance Learn SkillDrain WorkFocusI WorkFocusII
Brickgate EntropicMend Stun StunPulse MassStun PsychicFeedback
GammaRay EntropicFocus InduceRain Extinguish Distortion Illusion
MindControl Trapraise Entomb Skipblade Execute
ExecutionRange ArmorBreak Strip Skiprifle Timeshunt Portal
PerfectSkip MassBurden GravityPulse ReverseGravity Dart Meteor
Graftskip ReverseTime Unmake VanometricCharge FertilitySkip
BeastBond Extend Multicast MassReflect PotentialUnleashed
Chemfuelskip Annihilate""".split())


class Pen:
    def __init__(self, d, accent, white, aa=4):
        self.d, self.a, self.w, self.aa = d, accent, white, aa
        self.dark = (21, 32, 48, 255)

    def u(self, x):
        return round(x * self.aa)

    def L(self, points, c=None, width=3):
        # A single line vocabulary: antialiased rounded strokes for bold
        # silhouettes, with fine 2px detail strokes left uncluttered.
        color = c or self.w
        coords = [(self.u(x), self.u(y)) for x, y in points]
        thickness = max(1, self.u(width))
        self.d.line(coords, fill=color, width=thickness, joint="curve")
        if width >= 3 and len(coords) >= 2:
            radius = thickness / 2
            for x, y in (coords[0], coords[-1]):
                self.d.ellipse((round(x-radius), round(y-radius),
                                round(x+radius), round(y+radius)), fill=color)

    def P(self, points, c=None):
        self.d.polygon([(self.u(x), self.u(y)) for x, y in points],
                       fill=c or self.w)

    def C(self, x, y, r, c=None, fill=None, width=3):
        self.d.ellipse((self.u(x-r), self.u(y-r),
                        self.u(x+r), self.u(y+r)), outline=c or self.w,
                       fill=fill, width=self.u(width))

    def E(self, x0, y0, x1, y1, c=None, fill=None, width=3):
        self.d.ellipse((self.u(x0), self.u(y0), self.u(x1), self.u(y1)),
                       outline=c or self.w, fill=fill, width=self.u(width))

    def R(self, x0, y0, x1, y1, c=None, fill=None, radius=2, width=3):
        self.d.rounded_rectangle((self.u(x0), self.u(y0),
                                  self.u(x1), self.u(y1)),
                                 radius=self.u(radius), outline=c or self.w,
                                 fill=fill, width=self.u(width))

    def A(self, x0, y0, x1, y1, c=None, width=3, head=5):
        self.L([(x0, y0), (x1, y1)], c, width)
        angle = math.atan2(y1-y0, x1-x0)
        for t in (angle+2.55, angle-2.55):
            self.L([(x1, y1), (x1+head*math.cos(t),
                               y1+head*math.sin(t))], c, width)

    def arc(self, bbox, start, end, c=None, width=3):
        self.d.arc(tuple(self.u(v) for v in bbox), start, end,
                   fill=c or self.w, width=self.u(width))

    def X(self, x, y, r=4, c=None, width=3):
        self.L([(x-r,y-r),(x+r,y+r)],c,width)
        self.L([(x-r,y+r),(x+r,y-r)],c,width)

    def plus(self, x, y, r=5, c=None, width=3):
        self.L([(x-r,y),(x+r,y)],c,width)
        self.L([(x,y-r),(x,y+r)],c,width)

    def drop(self, x=32, y=27, k=1):
        self.P([(x,y-15*k),(x-11*k,y+1*k),(x-11*k,y+7*k),
                (x-7*k,y+13*k),(x+7*k,y+13*k),
                (x+11*k,y+7*k),(x+11*k,y+1*k)])

    def flame(self,x=32,y=27,k=1):
        self.P([(x,y-17*k),(x+7*k,y-7*k),(x+5*k,y-1*k),
                (x+11*k,y-4*k),(x+11*k,y+8*k),(x+5*k,y+15*k),
                (x-5*k,y+15*k),(x-11*k,y+8*k),(x-9*k,y-1*k),
                (x-3*k,y-10*k)])
        self.P([(x,y-1*k),(x+5*k,y+7*k),(x+1*k,y+13*k),
                (x-4*k,y+11*k)],self.a)

    def heart(self,x=32,y=26,k=1):
        self.C(x-7*k,y-6*k,7*k,fill=self.w,width=1)
        self.C(x+7*k,y-6*k,7*k,fill=self.w,width=1)
        self.P([(x-14*k,y-6*k),(x+14*k,y-6*k),
                (x+14*k,y+2*k),(x,y+17*k),
                (x-14*k,y+2*k)])

    def shield(self,x=32,y=27,k=1, filled=True):
        pts=[(x,y-17*k),(x+14*k,y-11*k),(x+13*k,y+6*k),
             (x,y+18*k),(x-13*k,y+6*k),(x-14*k,y-11*k)]
        self.P(pts)
        if not filled:
            self.P([(x,y-11*k),(x+8*k,y-7*k),(x+8*k,y+4*k),
                    (x,y+11*k),(x-8*k,y+4*k),(x-8*k,y-7*k)],self.dark)

    def person(self,x=32,y=28,k=1):
        self.C(x,y-11*k,4*k,fill=self.w,width=1)
        self.L([(x,y-6*k),(x,y+8*k)],width=max(2,round(3*k)))
        self.L([(x-7*k,y),(x+7*k,y)],width=max(2,round(3*k)))
        self.L([(x,y+8*k),(x-6*k,y+15*k)],width=max(2,round(3*k)))
        self.L([(x,y+8*k),(x+6*k,y+15*k)],width=max(2,round(3*k)))

    def head(self,x=31,y=28,k=1):
        self.C(x,y-5*k,11*k,fill=self.w,width=1)
        self.P([(x-5*k,y+3*k),(x+5*k,y+3*k),
                (x+8*k,y+15*k),(x-8*k,y+15*k)])
        self.C(x,y-5*k,4*k,fill=self.a,width=1)

    def snow(self,x=32,y=27,r=13):
        for deg in range(0,180,60):
            t=math.radians(deg)
            self.L([(x-r*math.cos(t),y-r*math.sin(t)),
                    (x+r*math.cos(t),y+r*math.sin(t))],width=2)

    def sun(self,x=32,y=27,r=9):
        self.C(x,y,r,fill=self.w,width=1)
        for deg in range(0,360,45):
            t=math.radians(deg)
            self.L([(x+(r+3)*math.cos(t),y+(r+3)*math.sin(t)),
                    (x+(r+8)*math.cos(t),y+(r+8)*math.sin(t))],width=2)

    def bolt(self,x=32,y=27,k=1):
        self.P([(x+1*k,y-17*k),(x-11*k,y+2*k),(x-1*k,y+2*k),
                (x-5*k,y+16*k),(x+13*k,y-6*k),(x+2*k,y-6*k)])

    def book(self,x=32,y=28,k=1):
        self.P([(x-17*k,y-11*k),(x-3*k,y-8*k),
                (x-3*k,y+13*k),(x-17*k,y+9*k)])
        self.P([(x+17*k,y-11*k),(x+3*k,y-8*k),
                (x+3*k,y+13*k),(x+17*k,y+9*k)])
        self.L([(x,y-7*k),(x,y+13*k)],self.a,2)

    def gear(self,x=32,y=28,r=10):
        pts=[]
        for i in range(24):
            ang=2*math.pi*i/24
            rad=r+3 if i%3==0 else r
            pts.append((x+rad*math.cos(ang),y+rad*math.sin(ang)))
        self.P(pts)
        self.C(x,y,r*.44,fill=self.dark,width=2)

    def star(self,x=32,y=28,r=16):
        pts=[]
        for i in range(10):
            t=-math.pi/2 + i*math.pi/5
            z=r if i%2==0 else r*.46
            pts.append((x+z*math.cos(t),y+z*math.sin(t)))
        self.P(pts)

    def brick(self,x=32,y=28):
        self.R(x-14,y-11,x+14,y+11,fill=self.w,radius=1,width=2)
        self.L([(x-14,y),(x+14,y)],self.a,2)
        self.L([(x,y-11),(x,y)],self.a,2)
        self.L([(x-7,y),(x-7,y+11)],self.a,2)
        self.L([(x+8,y),(x+8,y+11)],self.a,2)

    def cube(self,x=31,y=28,k=1):
        self.P([(x,y-13*k),(x+13*k,y-6*k),
                (x+13*k,y+9*k),(x,y+16*k),
                (x-13*k,y+9*k),(x-13*k,y-6*k)])
        self.L([(x,y),(x,y+16*k)],self.a,2)
        self.L([(x-13*k,y-6*k),(x,y),(x+13*k,y-6*k)],self.a,2)

    def portal(self,x=32,y=28,rx=12,ry=17):
        self.E(x-rx,y-ry,x+rx,y+ry,width=3)
        self.E(x-rx+5,y-ry+5,x+rx-5,y+ry-5,
               c=self.a,width=2)

    def crosshair(self,x=32,y=28,r=13):
        self.C(x,y,r,width=2)
        self.C(x,y,4,fill=self.a,width=2)
        for dx,dy in [(0,-1),(0,1),(-1,0),(1,0)]:
            self.L([(x+dx*(r+2),y+dy*(r+2)),
                    (x+dx*(r+8),y+dy*(r+8))],width=2)


def draw_glyph(d, name, accent, white):
    p=Pen(d,accent,white)
    if name in REFINED_NAMES:
        draw_refined(p, name)
        return
    a,w=p.a,p.w
    L,C,E,P,R,A,arc=p.L,p.C,p.E,p.P,p.R,p.A,p.arc

    # Level 1 & 2: self-evident pictograms; no more repeated central glyphs.
    if name=="FrostOrb":
        R(16,12,48,44,fill=None,radius=2,width=2)
        p.snow(32,26,12);L([(22,39),(42,39)],a,3)
    elif name=="EmberOrb":
        R(16,12,48,44,fill=None,radius=2,width=2)
        p.flame(32,28,.77);L([(21,39),(43,39)],a,3)
    elif name=="Phasing":
        R(25,11,30,44,fill=a,radius=1,width=2)
        R(39,11,44,44,fill=a,radius=1,width=2)
        p.person(18,28,.52);p.person(35,28,.58)
        A(12,43,51,43,w,2,4)
    elif name=="ColdOrb":
        C(32,27,18,width=3);p.snow(32,27,10)
    elif name=="Frostbite":
        R(22,20,40,40,fill=w,radius=5)
        for x in (23,28,33,38):L([(x,17),(x,27)],a,2)
        p.snow(39,18,8)
    elif name=="WarmOrb":
        C(32,27,18,width=3);p.sun(32,27,7)
    elif name=="Ignite":
        L([(19,41),(35,18)],width=5)
        L([(21,39),(33,22)],a,2)
        p.flame(39,17,.60)
    elif name=="FlameShot":
        for y in (18,28,38):L([(12,y),(24,y)],a,2)
        p.flame(37,27,.87)
    elif name=="ThermalShock":
        R(26,12,36,37,fill=w,radius=5)
        C(31,40,8,fill=w,width=2)
        L([(31,18),(31,39)],a,3)
        p.snow(18,24,5);p.flame(45,28,.32)
    elif name=="FireShield":
        p.shield(filled=False);p.flame(32,28,.56)
    elif name=="Firestorm":
        arc((13,12,48,44),195,340,w,4)
        arc((18,17,42,38),10,155,a,3)
        p.flame(20,19,.43);p.flame(41,23,.50);p.flame(32,38,.44)
    elif name=="ArchofireBeam":
        L([(12,26),(51,26)],width=5)
        L([(12,26),(51,26)],a,2)
        for x in (25,43):C(x,26,8,width=2)
        p.flame(49,26,.42)
    elif name=="ArchotechCataclysm":
        C(34,28,16,width=2)
        p.star(34,28,11)
        L([(11,9),(22,18)],a,3)
        p.flame(14,32,.41);p.flame(49,38,.38)
    elif name=="Haemostasis":
        p.drop(31,28,.82)
        L([(19,30),(43,30)],a,4)
        L([(21,24),(21,36)],w,3)
    elif name=="HealingBoostI":
        p.heart(32,27,.93)
        p.plus(32,27,5,a,3)
    elif name=="HealingBoostII":
        p.heart(32,27,.76)
        p.plus(32,28,5,a,3)
        for x,y in [(15,16),(49,16),(15,40),(49,40)]:
            L([(x-2,y),(x+2,y)],width=2)
    elif name=="DeepRegeneration":
        L([(14,15),(14,41),(49,41),(49,15)],width=3)
        for x in (22,28,36,42):L([(x,21),(x,34)],width=2)
        A(21,36,29,30,a,2,4);A(44,36,36,30,a,2,4)
    elif name=="HealingBloom":
        for i in range(6):
            t=i*math.pi/3
            x,y=32+11*math.cos(t),28+11*math.sin(t)
            C(x,y,6,fill=w,width=1)
        C(32,28,7,fill=a,width=2)
        p.plus(32,28,4,w,2)
    elif name=="HealingBloomAscended":
        C(32,28,19,width=2)
        for i in range(8):
            t=i*math.pi/4
            x,y=32+11*math.cos(t),28+11*math.sin(t)
            C(x,y,5,fill=w,width=1)
        C(32,28,7,fill=a,width=2);p.plus(32,28,4,w,2)
    elif name=="PsychicHealing":
        p.head(31,27,.95)
        p.plus(31,21,6,a,3)
        p.star(46,15,5)
    elif name=="PurgeBad":
        C(29,28,14,width=3)
        for x,y in [(22,22),(35,24),(28,34)]:C(x,y,3,fill=a,width=1)
        L([(17,42),(44,13)],w,5)
    elif name=="Resurrect":
        R(13,20,50,43,fill=None,radius=10,width=3)
        L([(13,43),(50,43)],width=3)
        p.person(32,22,.55);A(33,34,33,12,a,3,4)
    elif name=="SpeedI":
        P([(19,26),(28,25),(33,38),(46,38),(46,43),(18,43)],w)
        L([(11,32),(20,32)],a,3)
    elif name=="SpeedII":
        C(34,16,5,fill=w,width=1)
        L([(34,21),(29,29),(41,31)],width=4)
        L([(29,29),(19,39),(29,41)],width=4)
        L([(29,29),(44,37)],width=4)
        for y in (21,28):L([(12,y),(22,y)],a,2)
    elif name=="SpeedIII":
        for i,x in enumerate((19,31,43)):
            p.person(x,29,.55)
            L([(x-7,17),(x-12,17)],a,2)
        L([(15,44),(49,44)],a,2)
    elif name=="Phase":
        R(29,11,35,44,fill=a,radius=1,width=2)
        p.person(22,28,.62)
        p.person(44,28,.62)
        L([(34,28),(39,28)],a,2)
    elif name=="Jitterskip":
        p.person(41,26,.67)
        L([(12,25),(25,25)],width=4)
        A(24,33,34,15,a,3,5)
    elif name=="FateWeaving":
        arc((16,12,44,42),40,240,w,3)
        arc((22,12,50,42),210,400,w,3)
        C(33,28,4,fill=a,width=1)
    elif name=="FateWeavingGroup":
        for x,y in [(18,25),(32,15),(46,25)]:
            C(x,y,6,width=3);C(x,y,2,fill=a,width=1)
        L([(18,31),(32,39),(46,31)],width=3)
    elif name=="KineticShieldI":
        p.shield(28,27,.83,filled=False)
        L([(44,25),(51,25)],width=4);A(50,25,42,25,a,2,4)
    elif name=="KineticShieldII":
        p.shield(30,27,.8,filled=False)
        C(30,27,18,width=2)
        for y in (18,27,36):L([(47,y),(52,y)],a,3)
    elif name=="PsychicBarrier":
        C(32,27,19,width=3)
        p.head(32,28,.66)
        L([(18,15),(24,10)],a,2)
    elif name=="Skipscreen":
        arc((12,8,51,48),175,365,w,4)
        L([(14,37),(50,37)],width=3)
        A(47,24,52,15,a,2,5)
        L([(37,30),(47,30)],width=3)
    elif name=="ComfortShield":
        p.shield(filled=False)
        p.snow(25,27,5)
        p.sun(39,27,4)
    elif name=="TranscendentCausality":
        p.person(31,28,.65)
        L([(42,12),(42,41)],a,4)
        A(48,24,43,24,w,3,4)
        p.star(42,24,5)
    elif name=="PsychicCalm":
        p.head(24,28,.72)
        for y in (18,28,38):
            arc((34,y-5,51,y+5),170,350,w,2)
    elif name=="Despair":
        C(32,29,17,fill=w,width=1)
        C(26,24,2,fill=a,width=1);C(38,24,2,fill=a,width=1)
        arc((22,29,42,44),195,345,a,3)
        L([(15,13),(49,13)],a,3)
    elif name=="DespairPulse":
        for x in (19,32,45):
            C(x,29,7,fill=w,width=1)
            arc((x-4,28,x+4,36),200,340,a,2)
        arc((10,7,54,30),200,340,a,4)
    elif name=="Wohnkomfort":
        R(19,24,45,38,fill=w,radius=4)
        R(15,21,22,43,fill=w,radius=3)
        R(42,21,49,43,fill=w,radius=3)
        L([(19,43),(45,43)],a,3)
        p.star(35,16,5)
    elif name=="FullSupply":
        for y in (16,28,40):
            R(15,y-4,49,y+4,fill=w,radius=2)
            L([(20,y),(45,y)],a,3)
    elif name=="Awaken":
        P([(10,28),(22,18),(32,15),(42,18),(54,28),
           (42,38),(32,41),(22,38)],w)
        C(32,28,8,fill=a,width=1)
        C(32,28,3,fill=w,width=1)
        for x in (18,32,46):L([(x,11),(x,15)],a,2)
    elif name=="Guidance":
        p.book(29,30,.76)
        A(36,33,47,17,a,3,5)
    elif name=="Learn":
        p.book(31,34,.78)
        p.star(35,14,7)
        L([(19,17),(22,20)],a,2)
    elif name=="SkillDrain":
        p.head(24,31,.64)
        p.star(43,15,8)
        A(34,27,40,20,a,3,4)
    elif name=="WorkFocusI":
        p.gear(26,28,9)
        L([(35,36),(47,16)],width=5)
        C(47,14,4,c=a,width=3)
    elif name=="WorkFocusII":
        p.gear(24,23,9)
        p.gear(41,35,9)
    elif name=="Brickgate":
        p.cube(19,26,.65)
        A(28,27,36,27,a,2,4)
        p.brick(43,29)
    elif name=="EntropicMend":
        p.gear(31,28,13)
        L([(22,17),(31,27)],a,4)
        A(42,18,39,35,a,2,4)
    elif name=="Stun":
        p.head(23,31,.69)
        p.bolt(43,23,.68)
    elif name=="StunPulse":
        p.bolt(32,26,.79)
        C(32,27,20,c=a,width=2)
        for y in (16,39):L([(13,y),(17,y)],width=2)
    elif name=="MassStun":
        for x in (19,32,45):
            C(x,36,6,fill=w,width=1)
            L([(x,29),(x+4,20)],a,3)
        L([(12,15),(22,19),(31,13),(40,19),(52,14)],width=3)
    elif name=="PsychicFeedback":
        p.head(22,29,.66)
        A(41,18,42,34,w,3,5)
        A(39,35,30,17,a,3,5)
    elif name=="GammaRay":
        for y in (21,26,31):L([(12,y),(45,y)],width=2)
        p.crosshair(43,26,10)
    elif name=="EntropicFocus":
        p.head(32,28,.65)
        C(32,28,18,c=a,width=2)
        arc((11,7,53,49),0,130,w,3)
        arc((11,7,53,49),180,305,w,3)
    elif name=="InduceRain":
        for x,y,r in [(24,25,8),(33,20,10),(43,27,7)]:
            C(x,y,r,fill=w,width=1)
        R(19,25,48,32,fill=w,radius=3)
        for x in (24,34,44):L([(x,35),(x-4,43)],a,3)
    elif name=="Extinguish":
        p.flame(29,26,.7)
        L([(17,38),(45,15)],a,4)
        p.drop(44,35,.38)
    elif name=="Distortion":
        for x in (19,32,45):
            L([(x,13),(x-4,24),(x+3,33),(x,43)],width=2)
        for y in (17,29,41):
            L([(15,y),(26,y-3),(38,y+3),(49,y)],a,2)
    elif name=="Illusion":
        p.person(25,28,.73)
        p.person(40,28,.73)
        L([(18,12),(34,12)],a,2)
    elif name=="MindControl":
        p.head(32,32,.76)
        for x in (23,32,41):L([(x,15),(32+(x-32)*.65,24)],a,2)
        L([(19,12),(45,12)],width=4)
    elif name=="Trapraise":
        L([(13,41),(51,41)],a,3)
        for x in (18,30,42):
            P([(x-6,40),(x,20),(x+5,40)],w)
    elif name=="EmbedPsycast":
        P([(32,10),(49,19),(49,36),(32,45),(15,36),(15,19)],w)
        P([(32,16),(43,22),(43,33),(32,39),(21,33),(21,22)],p.dark)
        p.star(32,28,11)
    elif name=="Entomb":
        p.person(32,28,.6)
        for x in (14,48):
            p.brick(x,29)
        L([(17,14),(46,14)],a,3)
    elif name=="Skipblade":
        p.portal(32,28,16,19)
        P([(40,10),(44,16),(28,35),(24,31)],w)
        L([(22,29),(30,38)],width=3)
    elif name=="Execute":
        P([(33,10),(40,10),(37,31),(32,35)],w)
        L([(27,32),(44,32)],a,4)
        p.X(32,42,5,w,3)
    elif name=="ExecutionRange":
        p.crosshair(32,28,14)
        L([(13,15),(23,19)],a,2)
        L([(41,37),(51,43)],a,2)
    elif name=="ArmorBreak":
        P([(22,16),(32,11),(43,16),(45,28),(39,43),(25,43),(19,28)],w)
        L([(33,13),(26,26),(36,32),(31,42)],a,4)
    elif name=="Strip":
        p.head(31,33,.52)
        P([(20,12),(44,12),(41,21),(23,21)],w)
        A(47,30,47,14,a,3,4)
    elif name=="Skiprifle":
        P([(13,20),(41,20),(41,24),(51,24),(51,30),(38,30),
           (33,42),(25,42),(27,30),(13,30)],w)
        L([(17,25),(43,25)],a,2)
        C(50,22,4,c=a,width=2)
    elif name=="Echo":
        for y in (19,34):
            P([(26,y-5),(38,y-5),(45,y),(38,y+5),(26,y+5)],w)
            L([(13,y),(23,y)],a,2)
    elif name=="Timeshunt":
        P([(20,11),(44,11),(32,26)],w)
        P([(20,44),(44,44),(32,30)],w)
        L([(18,11),(46,11)],a,3)
        L([(18,44),(46,44)],a,3)
        p.person(32,27,.43)
    elif name=="Portal":
        p.portal(20,28,7,17)
        p.portal(44,28,7,17)
        A(28,28,37,28,a,2,3)
    elif name=="PerfectSkip":
        p.cube(20,28,.64)
        A(29,28,37,28,a,2,4)
        p.cube(44,28,.64)
        L([(41,16),(49,16)],a,3)
    elif name=="MassBurden":
        P([(19,15),(45,15),(40,28),(24,28)],w)
        p.person(32,34,.46)
        A(32,27,32,35,a,2,3)
    elif name=="GravityPulse":
        C(32,28,6,fill=w,width=1)
        A(32,10,32,20,a,3,4);A(32,46,32,36,a,3,4)
        A(13,28,23,28,a,3,4);A(51,28,41,28,a,3,4)
    elif name=="ReverseGravity":
        p.person(32,27,.79)
        A(45,43,45,13,a,3,6)
        L([(17,41),(39,41)],width=3)
        L([(16,20),(16,28)],a,2)
    elif name=="Dart":
        P([(31,10),(42,16),(39,26),(29,30),(21,19)],w)
        L([(22,9),(17,18)],a,2)
        A(33,31,33,43,a,3,4)
    elif name=="Meteor":
        P([(36,10),(45,17),(48,26),(40,34),(30,31),(25,20)],w)
        L([(14,10),(22,17)],a,3)
        P([(15,40),(25,35),(32,40),(40,35),(50,40),(50,44),(15,44)],w)
    elif name=="Graftskip":
        L([(13,34),(22,25),(28,30)],width=5)
        L([(51,34),(42,25),(36,30)],width=5)
        A(28,18,36,18,a,2,4)
        p.plus(31,35,4,a,2)
    elif name=="OrganSkip":
        p.portal(20,28,7,13);p.portal(44,28,7,13)
        P([(30,18),(36,17),(39,23),(37,33),(32,38),
           (27,33),(27,26)],w)
        L([(29,20),(34,28)],a,2)
    elif name=="ReverseTime":
        C(32,28,17,width=3)
        L([(32,28),(32,17),(39,24)],a,3)
        arc((12,8,52,48),150,300,a,3)
        p.X(44,16,3,w,2)
    elif name=="Unmake":
        p.cube(26,29,.74)
        for x,y in [(41,16),(48,24),(43,35),(50,41)]:
            R(x-3,y-3,x+3,y+3,fill=w,radius=0,width=1)
        L([(36,23),(39,21)],a,2)
    elif name=="VanometricCharge":
        R(21,16,43,42,fill=None,radius=3)
        R(27,12,37,16,fill=w,radius=1)
        p.bolt(32,28,.7)
    elif name=="FertilitySkip":
        L([(32,42),(32,23)],width=3)
        E(15,17,31,29,fill=a,width=2)
        E(33,14,49,26,fill=a,width=2)
        L([(24,43),(41,43)],width=3)
    elif name=="BeastBond":
        for x,y in [(20,20),(29,15),(39,15),(47,20)]:
            C(x,y,4,fill=w,width=1)
        E(23,27,43,42,fill=w,width=1)
        C(33,34,3,fill=a,width=1)
    elif name=="Extend":
        C(32,28,7,width=2)
        C(32,28,15,c=a,width=2)
        for dx,dy in [(1,0),(-1,0),(0,1),(0,-1)]:
            A(32+dx*17,28+dy*17,32+dx*24,28+dy*24,w,2,3)
    elif name=="Multicast":
        C(16,28,5,fill=w,width=1)
        for x,y in [(45,15),(45,28),(45,41)]:
            A(24,28,x-6,y,a,2,3)
            C(x,y,5,fill=w,width=1)
    elif name=="MassReflect":
        for y in (15,28,41):
            A(45,y,21,y,a,2,5)
        L([(47,11),(50,28),(47,45)],width=3)
    elif name=="PotentialUnleashed":
        p.star(32,28,18)
        C(32,28,6,fill=a,width=1)
    elif name=="Chemfuelskip":
        p.drop(32,27,.9)
        C(32,34,7,fill=a,width=1)
        L([(42,37),(49,43)],w,3)
    elif name=="Annihilate":
        C(32,23,14,fill=w,width=1)
        R(24,32,40,44,fill=w,radius=3)
        for x in (26,38):C(x,23,4,fill=a,width=1)
        L([(29,37),(29,44)],a,2)
        L([(35,37),(35,44)],a,2)
    else:
        raise ValueError(f"No original pictogram designed for {name}")
