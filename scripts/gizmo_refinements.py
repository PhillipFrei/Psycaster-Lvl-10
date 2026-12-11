"""Clarity-focused refinements of AP6c pictograms at real Gizmo sizes.

Retains each glyph's established meaning, keeps the original dark card,
frame, colours, labels and geometric drawing vocabulary, and concentrates
visual weight in a single large silhouette rather than tiny sub-shapes.

These 22 selected replacements intentionally share the same Pen primitives
as all other 65 individual drawings. No external images or assets.
"""
import math

REFINED_NAMES = set("""DeepRegeneration OrganSkip Graftskip ArchofireBeam
Jitterskip Phase MassStun Entomb Firestorm FateWeavingGroup
DespairPulse PsychicFeedback MindControl TranscendentCausality
GammaRay EntropicFocus FateWeaving KineticShieldI KineticShieldII
HealingBoostII Extend PsychicBarrier""".split())


def draw_refined(p, name):
    """Draw on an existing Pen (64px coordinates, 4x supersampling)."""
    a, w = p.a, p.w
    L,P,C,E,R,A,arc = p.L,p.P,p.C,p.E,p.R,p.A,p.arc

    if name == "DeepRegeneration":
        # A large, visibly repaired BONE and a single healing cross,
        # not multiple parallel stitches resembling a fence.
        L([(20,20),(44,35)],w,9)
        for x,y in ((17,19),(23,16),(41,39),(47,36)):
            C(x,y,6,fill=w,width=1)
        L([(28,23),(33,26),(30,30),(35,33)],a,3)
        p.plus(44,17,5,a,3)

    elif name == "OrganSkip":
        # The organ is now the primary recognizable shape; the two skip
        # portals are only simple arcs flanking it.
        P([(32,12),(39,12),(45,17),(46,24),(41,30),
           (41,36),(35,43),(28,42),(23,37),(23,30),
           (19,24),(23,17)],w)
        C(25,25,5,fill=p.dark,width=1)
        L([(28,24),(34,22)],a,3)
        arc((10,15,28,41),95,265,a,3)
        arc((38,15,56,41),275,445,a,3)

    elif name == "Graftskip":
        # Two unmistakable limb bands and one BIG transfer arrow.
        R(11,14,30,22,fill=w,radius=3,width=2)
        R(35,34,54,42,fill=w,radius=3,width=2)
        p.X(26,18,3,a,2)
        p.X(39,38,3,a,2)
        A(27,25,38,31,a,4,6)

    elif name == "ArchofireBeam":
        # A single broad beam with a large, separate impact flare.
        P([(11,23),(34,23),(39,19),(39,34),(34,30),(11,30)],w)
        L([(12,26),(37,26)],a,3)
        P([(43,13),(46,21),(54,25),(47,29),(43,41),
           (40,32),(35,28),(40,23)],w)
        C(44,27,4,fill=a,width=2)

    elif name == "Jitterskip":
        # Incoming bullet -> diagonal dodge -> ONE large pawn.
        P([(12,26),(22,22),(22,30)],w)
        L([(12,26),(22,26)],w,3)
        p.person(41,28,.93)
        A(23,39,33,16,a,4,6)

    elif name == "Phase":
        # A single pawn whose body visibly crosses a wall.
        p.person(31,28,1.04)
        R(32,12,39,43,fill=a,radius=1,width=2)
        L([(38,20),(46,20)],w,3)
        L([(38,36),(46,36)],w,3)

    elif name == "MassStun":
        # Three distinct pawn busts and ONE shared bolt, rather than a cloud.
        for x in (20,32,44):
            C(x,30,6,fill=w,width=1)
            R(x-5,36,x+5,43,fill=w,radius=2,width=2)
        p.bolt(32,14,.44)
        L([(27,17),(21,23)],a,3)
        L([(37,17),(43,23)],a,3)

    elif name == "Entomb":
        # Thick left/right brick walls, one large trapped person.
        for x0 in (11,45):
            R(x0,12,x0+8,43,fill=w,radius=1,width=2)
            for y in (23,34):
                L([(x0,y),(x0+8,y)],a,2)
        p.person(32,28,.96)

    elif name == "Firestorm":
        # Three separate substantial flames (not one indistinct ring).
        p.flame(20,22,.58)
        p.flame(43,22,.58)
        p.flame(32,36,.57)
        arc((15,13,49,44),205,330,a,3)

    elif name == "FateWeavingGroup":
        # Three white knots, joined by ONE thick unmistakable thread.
        for x,y in ((19,21),(32,34),(45,21)):
            C(x,y,7,width=4)
            L([(x-3,y-3),(x+3,y+3)],a,2)
        L([(24,25),(28,30),(36,30),(40,25)],w,4)

    elif name == "DespairPulse":
        # Big sad face, the two OUTGOING waves clearly distinguish Pulse.
        C(32,28,12,fill=w,width=1)
        for x in (27,37):
            C(x,24,2,fill=a,width=1)
        arc((25,29,39,39),192,348,a,3)
        arc((12,10,52,46),120,235,a,3)
        arc((12,10,52,46),305,420,a,3)

    elif name == "PsychicFeedback":
        # Outgoing psychic wave hits a wall, then visibly returns.
        p.head(20,29,.91)
        L([(36,13),(36,43)],w,4)
        A(30,20,45,20,a,3,5)
        A(46,34,29,34,w,3,6)

    elif name == "MindControl":
        # Large head and only TWO robust puppet strings.
        p.head(32,32,1.0)
        L([(16,11),(48,11)],w,4)
        L([(23,11),(26,25)],a,3)
        L([(41,11),(38,25)],a,3)

    elif name == "TranscendentCausality":
        # One pawn, one solid psychic barrier, and one stopped projectile.
        # Avoid a star burst that looks like a second tiny character.
        p.person(22,28,.94)
        L([(38,13),(38,43)],a,5)
        A(53,26,45,26,w,4,5)
        C(40,26,4,fill=w,width=1)
        L([(38,17),(41,19)],w,2)
        L([(38,35),(41,33)],w,2)

    elif name == "GammaRay":
        # A thin, precise, uninterrupted ray, not a target sight.
        C(14,28,6,fill=w,width=1)
        L([(18,28),(45,28)],w,3)
        L([(20,28),(44,28)],a,1)
        P([(45,17),(48,24),(54,28),(48,32),(45,39),(42,32),(39,28),(42,24)],w)

    elif name == "EntropicFocus":
        # Incoming energy clearly charges the main head (not a bubble).
        p.head(32,30,.93)
        A(10,22,21,24,a,4,5)
        A(54,22,43,24,a,4,5)
        p.bolt(32,12,.37)

    elif name == "FateWeaving":
        # Distinct woven figure-eight knot, NOT a circular clock.
        arc((13,17,36,39),35,325,w,4)
        arc((28,17,51,39),215,505,w,4)
        L([(26,23),(38,34)],a,3)
        C(32,28,3,fill=w,width=1)

    elif name == "KineticShieldI":
        # One straightforward defensive plate, one large projectile.
        p.shield(25,28,.92,filled=False)
        P([(45,24),(53,28),(45,32)],w)
        L([(39,28),(45,28)],a,3)

    elif name == "KineticShieldII":
        # Two thick overlapping barriers, three heavy projectiles.
        p.shield(24,28,.91,filled=False)
        arc((11,8,47,47),285,420,a,4)
        for y in (17,28,39):
            P([(46,y-4),(54,y),(46,y+4)],w)

    elif name == "HealingBoostII":
        # Substantial heart and two EXTRA healing marks. No tiny
        # corner pinstripes; differentiates sharply from tier I.
        p.heart(30,27,.96)
        p.plus(29,28,6,a,3)
        p.plus(46,17,5,w,3)
        p.plus(46,39,4,w,3)

    elif name == "Extend":
        # Central target plus only TWO long opposing range extensions,
        # not a full reticle like Execution Range.
        C(32,28,10,width=3)
        A(20,28,10,28,a,4,5)
        A(44,28,54,28,a,4,5)

    elif name == "PsychicBarrier":
        # A complete protection globe around a recognizable psychic
        # head and one small OUTSIDE reflected bolt.
        C(28,27,18,width=4)
        p.head(28,29,.78)
        p.bolt(49,19,.47)

    else:
        raise KeyError(f"No readability refinement for {name}")
