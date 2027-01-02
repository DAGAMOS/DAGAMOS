"""The quad bike itself, part by part, after the picture of the "ATV-M4".
The ground is Z = 0 and (0, 0, 0) is halfway between the axles."""
import numpy as np
from geometry import Part, bent, curve, soften, superellipse, sweep

AXLE, TRACK, WHEEL_R = .68, .475, .31
SEAT = (-.22, .86)                 # where the rider sits: Y and Z
PIVOT = np.array((0, .30, .93))    # the handlebars turn around here
GRIP = np.array((.40, .225, 1.13)) # middle of the right grip

KINDS = ["paint", "rubber", "rim", "metal", "plastic", "seat", "silver", "lamp", "red", "orange", "black", "writing"]


def wheel():
    """One wheel around (0,0,0). +X is the outside."""
    r, w = WHEEL_R, .125
    tire, rim, dark = Part(), Part(), Part()
    tire.lathe((0, 0, 0), (1, 0, 0), [(-w * .78, .165), (-w, .20), (-w * 1.02, .245), (-w * .86, r - .030), (-w * .6, r - .016), (0, r - .012),
                                       (w * .6, r - .016), (w * .86, r - .030), (w * 1.02, .245), (w, .20), (w * .78, .165)], 36)
    # The knobs: two rows of slanted bars that meet in the middle, and blocks on the shoulders.
    for i in range(20):
        for side in (-1, 1):
            a0 = 2 * np.pi * (i + (.5 if side > 0 else 0)) / 20
            def bend(g, a0=a0, side=side):
                x, t, h = g[..., 0], g[..., 1], g[..., 2]
                a = a0 + (t + .55 * np.abs(x)) / r
                drop = .060 * np.maximum(np.abs(x) / w - .55, 0) ** 1.5
                return np.stack([x, np.sin(a) * (r + h - drop), np.cos(a) * (r + h - drop)], -1)
            tire.box((side * .012, -.016, -.03), (side * .078, .014, .002), bend)
            tire.box((side * .090, -.022, -.05), (side * .128, .016, .002), bend)
    rim.lathe((0, 0, 0), (1, 0, 0), [(.088, .168), (.104, .176), (.108, .168), (.098, .158), (.060, .152), (.040, .140), (.046, .118),
                                      (.064, .100), (.066, .070), (.052, .058), (.052, .0)], 32)
    rim.lathe((0, 0, 0), (-1, 0, 0), [(.088, .168), (.104, .176), (.108, .168), (.098, .158), (.040, .150), (.030, 0)], 24)
    for i in range(12):     # round holes around the disc
        a = 2 * np.pi * i / 12
        dark.lathe((.0435, .129 * np.cos(a), .129 * np.sin(a)), (1, 0, 0), [(0, .0095), (.0035, .0095), (.0035, 0)], 8)
    hub = Part().lathe((.05, 0, 0), (1, 0, 0), [(0, .034), (.030, .032), (.036, .026), (.036, 0)], 16)
    for i in range(4):
        a = 2 * np.pi * (i + .5) / 4
        hub.lathe((.05, .060 * np.cos(a), .060 * np.sin(a)), (1, 0, 0), [(0, .010), (.022, .010), (.026, .007), (.026, 0)], 6)
    return {"rubber": tire, "rim": rim, "black": dark, "metal": hub}


def steering():
    metal, plastic, paint, lamp, rubber = Part(), Part(), Part(), Part(), Part()
    half = curve([(0, .315, 1.045), (.08, .315, 1.05), (.16, .300, 1.105), (.25, .270, 1.13), (.34, .240, 1.13), (.475, .205, 1.13)], 5)
    metal.tube(np.vstack([half[:0:-1] * (-1, 1, 1), half]), .0125, 8)
    metal.tube([(0, .33, .86), (0, .315, 1.05)], .024, 10)
    metal.box((-.05, .29, 1.03), (.05, .345, 1.072))
    one = Part()
    along = np.array((.135, -.035, 0)) / np.hypot(.135, .035)
    one.lathe(GRIP - along * .065, along, [(0, .0135), (0, .026), (.006, .026), (.008, .0185)] + [(.012 + .01 * k, .0185 + .0016 * (k % 2)) for k in range(12)]
              + [(.134, .0185), (.136, .023), (.144, .023), (.146, .018), (.146, 0)], 12)
    rubber.add(one.mirror())
    lever = Part().tube(curve([(.285, .315, 1.135), (.33, .335, 1.130), (.40, .318, 1.126), (.475, .285, 1.124)], 4), .0065, 6)
    lever.box((.262, .245, 1.110), (.305, .318, 1.152))
    metal.add(lever.mirror())
    switch = Part().box((.225, .245, 1.105), (.262, .300, 1.160)).lathe((.243, .272, 1.160), (0, 0, 1), [(0, .024), (.014, .024), (.018, .020), (.018, 0)], 12)
    plastic.add(switch.mirror())
    for s in (-1, 1):       # cables down to the frame
        plastic.tube(curve([(s * .25, .31, 1.13), (s * .20, .40, 1.15), (s * .10, .40, 1.06), (s * .05, .36, .93)], 5), .0055, 5)
    # The headlight pod on top: an angular visor with the lamp set into it.
    def pod(y, top, low, w, tilt=0.):      # tilt moves the top backward
        h = top - low
        pts = [(-.60 * w, low), (-.88 * w, low + .10 * h), (-w, low + .48 * h), (-.90 * w, top - .22 * h), (-.62 * w, top)]
        ring = pts + [(-x, z) for x, z in pts[::-1]]
        return soften(soften(np.array([(x, y - tilt * (z - low) / h, z) for x, z in ring])))
    paint.loft([pod(.335, 1.130, 1.030, .070), pod(.350, 1.150, 1.005, .100), pod(.440, 1.165, .985, .118, .01), pod(.545, 1.150, .972, .114, .03), pod(.560, 1.138, .978, .104, .03)])
    face = lambda y, zt, zb, wt, wb: np.array([(-wb, y, zb), (-wt, y - .022, zt), (wt, y - .022, zt), (wb, y, zb)])
    plastic.loft([face(.545, 1.088, .984, .087, .073), face(.5655, 1.086, .986, .085, .071)])
    lamp.loft([face(.560, 1.080, .992, .078, .065), face(.5695, 1.078, .994, .076, .063), face(.575, 1.066, 1.006, .060, .050)])
    plastic.loft([face(.345, 1.130, 1.040, .070, .055), face(.322, 1.128, 1.042, .066, .050)])       # the display that faces the rider
    metal.tube([(-.045, .40, 1.0), (-.045, .33, .93)], .010, 6)
    metal.tube([(.045, .40, 1.0), (.045, .33, .93)], .010, 6)
    return {"metal": metal, "plastic": plastic, "paint": paint, "lamp": lamp, "rubber": rubber}


def body():
    paint, plastic, metal, seat, silver, lamp, red, orange, black, rubber = (Part() for _ in range(10))

    # ----- Fenders: one side view each, pulled across from the inner edge to the outer edge, then folded down -----
    FRONT = curve([(.925, .600), (1.000, .655), (1.010, .740), (.975, .792), (.90, .815), (.78, .834), (.64, .846), (.52, .842), (.44, .812), (.385, .745), (.345, .660), (.325, .590)], 4)
    REAR = curve([(-.345, .590), (-.365, .670), (-.410, .752), (-.480, .806), (-.60, .834), (-.80, .842), (-1.00, .838), (-1.085, .820), (-1.125, .765), (-1.160, .700)], 4)
    def fender(path, start, end):
        """start and end: how much of the line the inner columns leave out (that is where the lights go)."""
        cols = [(.215, .012, start, 1 - end), (.235, .002, start, 1 - end), (.340, 0, start, 1 - end), (.430, 0, start * .95, 1 - end * .95), (.480, 0, start * .55, 1 - end * .6),
                (.495, -.007, start * .5, 1 - end * .5), (.535, -.007, start * .45, 1 - end * .4), (.566, .016, start * .42, 1 - end * .35), (.572, .072, start * .42, 1 - end * .35)]
        return Part().sheet(sweep(path, cols), .010)
    paint.add(fender(FRONT, .148, 0).mirror())
    paint.add(fender(REAR, 0, .030).mirror())
    # Below the paint the fenders go on in black plastic, down to the footboards.
    legs = Part()
    wide = [(.215, .012, 0, 1), (.240, 0, 0, 1), (.535, -.004, 0, 1), (.564, .018, 0, 1), (.569, .070, 0, 1)]
    legs.sheet(sweep(curve([(.327, .600), (.305, .500), (.275, .400), (.232, .276)], 3), wide, 10), .010)
    legs.sheet(sweep(curve([(-.232, .276), (-.275, .400), (-.315, .500), (-.343, .600)], 3), wide, 10), .010)
    for y in (.338, -.358):         # the screws along the seam
        for x in (.30, .46):
            legs.lathe((x, y, .585), (0, -1 if y > 0 else 1, 0), [(0, .008), (.006, .007), (.006, 0)], 8)

    plastic.add(legs.mirror())

    # ----- Hood and nose -----
    rows = []                       # (y, height in the middle, height at the crease, half width of the crease, height at the edge)
    for y, zm, zc, wc, ze in ((1.022, .692, .698, .150, .712), (1.024, .722, .724, .150, .734), (1.000, .768, .764, .155, .768), (.93, .800, .794, .150, .792), (.80, .832, .824, .140, .806),
                              (.68, .856, .846, .130, .820), (.58, .880, .868, .125, .826), (.48, .905, .890, .125, .822), (.38, .920, .900, .130, .800)):
        half = [(0, zm), (wc * .55, zm - .001), (wc, zc), (wc + .030, zc - .010), (.222, ze)]
        rows.append([(-x, y - .05 * (x / .222) ** 2 * .3 * (y > .95), z) for x, z in half[:0:-1]] + [(x, y - .05 * (x / .222) ** 2 * .3 * (y > .95), z) for x, z in half])
    paint.sheet(np.array(rows)[:, ::-1], .010)

    # ----- The tank between your knees, narrowing down to the engine -----
    def tank(y, top, low, w, flat):
        pts = [(-.45 * w, low), (-.80 * w, low + .05), (-w, low + .45 * (top - low)), (-.97 * w, top - .065), (-flat, top)]
        return np.array([(x, y, z) for x, z in pts + [(-x, z) for x, z in pts[::-1]]])
    paint.loft([tank(*r) for r in ((-.52, .800, .640, .210, .150), (-.42, .795, .600, .219, .150), (-.28, .790, .560, .218, .140), (-.10, .810, .580, .205, .125), (.03, .868, .630, .208, .115),
                                   (.15, .908, .645, .215, .110), (.28, .925, .645, .220, .110), (.40, .915, .660, .222, .115), (.50, .890, .700, .215, .120))])
    paint.loft([tank(*r) for r in ((-1.085, .812, .690, .225, .190), (-.90, .832, .690, .230, .200), (-.60, .828, .680, .230, .200), (-.45, .800, .660, .225, .180))])
    vent = Part().slab([(.212, .165, .745), (.212, .235, .765), (.212, .215, .690), (.212, .175, .700)], (.012, 0, 0))
    black.add(vent.mirror())

    # ----- Black plastic: tank cover, dash, grille, footboards -----
    strip = lambda y, z, w: np.array([(-w, y, z - .035), (-w * .86, y, z), (w * .86, y, z), (w, y, z - .035)])
    plastic.loft([strip(*r) for r in ((.035, .880, .095), (.12, .922, .105), (.24, .944, .110), (.36, .952, .110), (.42, .958, .108))])
    plastic.loft([strip(*r) for r in ((.40, .962, .100), (.455, .960, .100), (.560, .912, .118), (.630, .880, .128), (.645, .862, .126))])
    metal.slab([(-.030, .505, .939), (.030, .505, .939), (.030, .555, .9165), (-.030, .555, .9165)], (0, .0018, .004))   # maker's plate on the dash
    plastic.lathe((0, .175, .928), (0, -.20, 1), [(0, .040), (.022, .040), (.028, .034), (.028, 0)], 12)
    # The housing around the headlights and the grille.
    shell = lambda y, zt, zb, w: np.array([(-w * .45, y, zb), (-w * .93, y, zb + .035), (-w, y, zb + .09), (-w * .98, y, zt), (w * .98, y, zt), (w, y, zb + .09), (w * .93, y, zb + .035), (w * .45, y, zb)])
    plastic.loft([shell(.80, .790, .560, .440), shell(.90, .785, .545, .455), shell(.965, .768, .548, .450), shell(.985, .750, .560, .435)])
    plastic.loft([shell(.90, .700, .440, .190), shell(.985, .700, .470, .190), shell(.998, .695, .480, .182)])
    weave = lambda zt, zb, w, y: [[(x + .042 * d, y, zb), (x - .042 * d, y, zt)] for d in (-1, 1) for x in np.linspace(-w, w, 11)]
    black.slab([(-.150, .998, .590), (.150, .998, .590), (.160, .998, .688), (-.160, .998, .688)], (0, .004, 0))
    black.slab([(-.145, .998, .490), (.145, .998, .490), (.148, .998, .555), (-.148, .998, .555)], (0, .004, 0))
    for line in weave(.686, .592, .112, 1.004) + weave(.553, .492, .102, 1.004):
        metal.tube(line, .0026, 4)
    step = Part()
    step.sheet(np.array([[(x, y, z) for x in (.15, .30, .45, .566)] for y, z in ((-.25, .292), (-.235, .285), (.235, .285), (.25, .292))]), .020)
    for y in np.linspace(-.19, .18, 9):
        step.box((.24, y - .007, .283), (.50, y + .007, .296))
    step.sheet(np.array([[(x, y, z) for y in (-.25, .25)] for x, z in ((.566, .318), (.570, .255))]), .012)
    plastic.add(step.mirror())
    # Liners in the wheel arches, so you can't look through the bike.
    liner = Part()
    for a, b, top in ((.33, .88, .770), (-.36, -1.02, .790)):
        ends = sorted((a, b))
        liner.slab([(.205, ends[0], .44), (.205, ends[1], .52), (.205, ends[1], top), (.205, ends[0], top)], (.012, 0, 0))
    plastic.add(liner.mirror())

    # ----- Seat -----
    seat.loft([superellipse(y, 0, z, w, h, 2.7, 28) for y, z, w, h in
               ((.115, .895, .060, .020), (.085, .885, .100, .045), (-.02, .855, .125, .050), (-.15, .825, .150, .050), (-.28, .822, .172, .052), (-.42, .836, .180, .056),
                (-.53, .856, .172, .056), (-.60, .868, .145, .045), (-.625, .870, .100, .020))])

    # ----- Engine and frame -----
    metal.loft([superellipse(y, 0, z, w, h, 4, 20) for y, z, w, h in ((-.50, .42, .10, .10), (-.36, .41, .14, .14), (.28, .41, .14, .14), (.46, .42, .10, .10))])
    motor = Part().lathe((.13, -.10, .42), (1, 0, 0), [(0, .135), (.045, .130), (.060, .115), (.060, .080), (.072, .074), (.072, 0)], 24)
    for a in np.arange(6) * np.pi / 3:
        motor.lathe((.19, -.10 + .098 * np.cos(a), .42 + .098 * np.sin(a)), (1, 0, 0), [(0, .009), (.008, .008), (.008, 0)], 6)
    motor.lathe((.12, .12, .40), (1, 0, 0), [(0, .09), (.04, .085), (.05, .07), (.05, 0)], 18)
    silver.add(motor.mirror())
    for k in range(6):
        silver.box((-.13, -.04 - .004 * k, .535 + .016 * k), (.13, .16 - .004 * k, .543 + .016 * k))
    rails = Part()
    rails.tube(curve([(.15, -.62, .58), (.16, -.42, .34), (.16, -.20, .255), (.16, .22, .255), (.16, .46, .32), (.15, .80, .55)], 4), .016, 7)
    for y0, y1, z in ((.60, .76, .30), (-.60, -.76, .30)):                 # lower and upper arms to each wheel
        for dz, tip in ((0, -.035), (.13, .055)):
            rails.tube([(.11, y0, z + dz), (.37, np.sign(y0) * AXLE, WHEEL_R + tip)], .013, 6)
            rails.tube([(.11, y1, z + dz), (.37, np.sign(y0) * AXLE, WHEEL_R + tip)], .013, 6)
        rails.box((.345, np.sign(y0) * AXLE - .03, WHEEL_R - .06), (.385, np.sign(y0) * AXLE + .03, WHEEL_R + .08))
        rails.tube([(.05, np.sign(y0) * AXLE, .34), (.44, np.sign(y0) * AXLE, WHEEL_R)], .017, 8)
    metal.add(rails.mirror())
    metal.box((-.12, .52, .28), (.12, .84, .46))
    metal.box((-.12, -.84, .28), (.12, -.52, .46))
    shocks, springs = Part(), Part()
    for y in (.60, -.74):
        top, low = np.array((.20, y, .74)), np.array((.335, y + .01, .33))
        d = (low - top) / np.linalg.norm(low - top)
        shocks.tube([top, low], .014, 8)
        shocks.lathe(top + d * .05, d, [(0, 0), (0, .036), (.012, .036), (.012, 0)], 12)
        shocks.lathe(top + d * .31, d, [(0, 0), (0, .036), (.012, .036), (.012, 0)], 12)
        s = np.cross(d, (0, 1, 0)); s /= np.linalg.norm(s); u = np.cross(d, s)
        t = np.linspace(0, 1, 44)[:, None]
        springs.tube(top + d * (.062 + .245 * t) + .030 * (np.cos(t * 44) * s + np.sin(t * 44) * u), .0062, 5)
    metal.add(shocks.mirror())
    silver.add(springs.mirror())

    # ----- Bull bar, skid plate and winch -----
    bar = Part()
    bar.ribbon(curve([(.165, .985, .345), (.165, 1.050, .400), (.165, 1.098, .500), (.165, 1.125, .640), (.165, 1.098, .760), (.165, 1.062, .815), (.165, 1.030, .838)], 4), .019, .011)
    bar.tube(bent([(.160, 1.108, .760), (.260, 1.104, .772), (.450, 1.040, .772), (.462, 1.040, .655), (.300, 1.100, .585), (.160, 1.120, .565)], .050), .0155, 8)
    bar.tube(bent([(.375, 1.075, .617), (.345, 1.060, .530), (.160, 1.092, .465)], .045), .0125, 8)
    bar.tube([(.165, 1.085, .735), (.175, .96, .720)], .012, 6)
    bar.tube([(.165, 1.060, .430), (.130, .90, .420)], .012, 6)
    metal.add(bar.mirror())
    for y, z in ((1.108, .760), (1.120, .565), (1.092, .465)):
        metal.tube([(-.165, y, z), (.165, y, z)], .0155 if z > .5 else .0125, 8)
    skid = lambda y, z, w: [(-w, y, z), (-w * .55, y, z - .012), (w * .55, y, z - .012), (w, y, z)]
    silver.sheet(np.array([skid(.40, .225, .12), skid(.86, .225, .125), skid(.985, .262, .145), skid(1.045, .330, .175), skid(1.050, .368, .180)]), .010)
    metal.box((-.090, .985, .360), (.090, 1.050, .375))
    for s in (-1, 1):                # winch: two cheeks, a drum with cable, rollers in front and the hook
        metal.box((s * .078, .995, .365), (s * .096, 1.088, .455))
        metal.tube([(s * .060, 1.082, .375), (s * .060, 1.082, .445)], .010, 8)
    metal.tube([(-.090, 1.035, .415), (.090, 1.035, .415)], .027, 12)
    for k in range(9):
        silver.lathe((-.062 + .0135 * k, 1.035, .415), (1, 0, 0), [(0, .0275), (.0067, .032), (.0135, .0275)], 12)
    metal.tube([(-.078, 1.084, .440), (.078, 1.084, .440)], .009, 8)
    metal.tube([(-.078, 1.084, .380), (.078, 1.084, .380)], .009, 8)
    silver.tube(curve([(0, 1.098, .425), (0, 1.104, .375), (.018, 1.106, .340), (.012, 1.106, .305), (-.014, 1.106, .300), (-.030, 1.106, .322), (-.028, 1.106, .345)], 5), .0085, 7)

    # ----- Headlights: cut like in the picture, wider outside, wrapped a little around the corner -----
    eye = Part()
    shape = np.array([(.226, 1.010, .618), (.205, 1.012, .664), (.230, 1.004, .722), (.404, .966, .742), (.362, .980, .632)])
    middle = shape.mean(0)
    grow = lambda k, out: middle + (shape - middle) * k + (.010, out, 0)
    black.add(Part().loft([grow(1.16, -.030), grow(1.16, .004), grow(1.10, .008)]).mirror())
    eye.loft([grow(1.0, -.02), grow(1.0, .012), grow(.92, .019), grow(.5, .023)])
    lamp.add(eye.mirror())

    # ----- Rear: lights set into the paint, the black column between them -----
    back = lambda z: -1.092 - .55 * (.820 - z)       # where the painted end of the rear fenders is at this height
    light = lambda pts, d: np.array([(x, back(z) - d, z) for x, z in pts])
    tail, blink, rim = Part(), Part(), Part()
    rim.loft([light([(.262, .742), (.300, .700), (.492, .735), (.498, .786), (.290, .786)], d) for d in (-.02, .010)])
    tail.loft([light([(.274, .743), (.304, .709), (.384, .724), (.384, .778), (.294, .778)], d) for d in (0, .016, .019)])
    blink.loft([light([(.390, .725), (.484, .742), (.489, .778), (.390, .778)], d) for d in (0, .016, .019)])
    black.add(rim.mirror()); red.add(tail.mirror()); orange.add(blink.mirror())
    column = lambda z, w, y: np.array([(-w, y, z), (-w, -.98, z), (w, -.98, z), (w, y, z)])
    plastic.loft([column(*r) for r in ((.500, .105, -1.120), (.560, .125, -1.140), (.660, .150, -1.158), (.700, .190, -1.158), (.790, .205, -1.118), (.815, .195, -1.098))])
    black.loft([np.array([(x, y - .55 * (.77 - z), z) for x, z in ((-.072, .712), (.072, .712), (.112, .768), (-.112, .768))]) for y in (-1.125, -1.140)])
    red.loft([np.array([(x, y - .55 * (.77 - z), z) for x, z in ((-.064, .719), (.064, .719), (.098, .761), (-.098, .761))]) for y in (-1.135, -1.150, -1.153)])
    plastic.slab([(-.095, -1.155, .590), (.095, -1.155, .590), (.105, -1.166, .668), (-.105, -1.166, .668)], (0, -.008, 0))
    metal.box((-.075, -1.050, .300), (.075, -.90, .440))                                 # the gearbox behind it
    frame = Part()
    frame.tube([(.172, -1.150, .690), (.125, -1.130, .560), (.100, -1.060, .285)], .0125, 8)
    metal.add(frame.mirror())
    metal.box((-.135, -1.085, .245), (.135, -1.045, .292))                               # tow bar with its square socket
    metal.box((-.034, -1.110, .238), (.034, -1.040, .300))
    black.box((-.020, -1.1115, .251), (.020, -1.105, .287))

    # ----- Rear rack, as in the "rear cargo rack" drawing -----
    h, r = .893, .0135
    rack = Part()
    # The outer tube: from the back along the side to the front, around the corner and back along the seat.
    rack.tube(bent([(0, -1.120, h), (.520, -1.120, h), (.520, -.546, h), (.205, -.546, h), (.205, -.70, h)], .065, 6), r, 8)
    rack.tube([(.205, -.64, h), (.205, -1.12, h)], .0115, 8)                             # lengthwise
    rack.tube([(.365, -.546, h), (.365, -1.12, h)], .0100, 8)
    rack.tube(bent([(.520, -.740, h), (.514, -.765, h + .065), (.514, -.865, h + .065), (.520, -.890, h)], .025), .0105, 7)   # side handle
    for x, y in ((.43, -.62), (.43, -1.04), (.205, -.70), (.205, -1.06)):               # feet, standing on the fender
        rack.tube([(x, y, h), (x, y, .822)], .0100, 7)
        rack.lathe((x, y, .834), (0, 0, 1), [(0, .022), (.010, .022), (.012, .012), (.012, 0)], 10)
    metal.add(rack.mirror())
    for y in (-.700, -.905):                                                             # crosswise
        metal.tube([(-.520, y, h), (.520, y, h)], .0115, 8)
    hoop = bent([(.285, -1.120, h), (.235, -1.130, h + .085), (0, -1.130, h + .085)], .035)
    metal.tube(np.vstack([hoop, (hoop * (-1, 1, 1))[-2::-1]]), .0125, 8)                 # the high bar at the back

    # ----- Exhaust -----
    silver.lathe((.285, -.70, .610), (-.10, -1, -.02), [(0, .03), (.02, .050), (.36, .054), (.375, .046), (.380, .036), (.43, .032), (.435, .024), (.36, .022), (.36, 0)], 20)
    silver.tube(curve([(.285, -.71, .610), (.25, -.60, .56), (.19, -.35, .52), (.17, -.15, .53)], 4), .021, 8)
    return {"paint": paint, "plastic": plastic, "metal": metal, "seat": seat, "silver": silver, "lamp": lamp, "red": red, "orange": orange, "black": black, "rubber": rubber}


def plates():
    """The item picture of the armor kit: three steel plates with bolts, leaning on each other."""
    metal, silver = Part(), Part()
    for k, (w, tall) in enumerate(((.30, .44), (.25, .35), (.19, .25))):
        y = .07 * k
        edge = [(-w, .0), (w, .0), (w, tall - .07), (w - .07, tall), (-w + .07, tall), (-w, tall - .07)]
        lean = lambda x, z, out: (x, y - .25 * z + out, z)
        (metal if k % 2 == 0 else silver).slab([lean(x, z, 0) for x, z in edge], (0, .022, .005))
        for x, z in ((-w + .04, .04), (w - .04, .04), (w - .07, tall - .05), (-w + .07, tall - .05)):
            metal.lathe(lean(x, z, .020), (0, 1, .25), [(0, .016), (.008, .014), (.008, 0)], 8)
    return {"metal": metal, "silver": silver}


# Writing on the bodywork: (what, which side it is seen from, middle (forward, up), width, tilt in degrees).
DECALS = [(name, side, middle, width, tilt * (1 if side == "right" else -1)) for side in ("right", "left") for name, middle, width, tilt in
          (("name", (.225, .815), .19, 3), ("tie", (.655, .800), .17, -2), ("tie", (-.80, .797), .17, 0), ("label", (-.255, .700), .050, 0), ("unit", (-.130, .700), .12, 0))]
