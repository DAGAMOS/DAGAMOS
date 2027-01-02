"""The quad bike itself, part by part, after the picture of the "ATV-M4".
The ground is Z = 0 and (0, 0, 0) is halfway between the axles."""
import numpy as np
from geometry import Part, curve, superellipse

AXLE, TRACK, WHEEL_R = .68, .475, .31
SEAT = (-.22, .86)                 # where the rider sits: Y and Z
PIVOT = np.array((0, .30, .93))    # the handlebars turn around here
GRIP = np.array((.40, .225, 1.13)) # middle of the right grip

KINDS = ["paint", "rubber", "rim", "metal", "plastic", "seat", "silver", "lamp", "red", "orange", "black"]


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
    switch = Part().box((.225, .245, 1.105), (.262, .300, 1.160)).lathe((.243, .272, 1.160), (0, 0, 1), [(0, .026), (.030, .026), (.034, .022), (.034, 0)], 12)
    plastic.add(switch.mirror())
    for s in (-1, 1):       # cables down to the frame
        plastic.tube(curve([(s * .25, .31, 1.13), (s * .20, .40, 1.15), (s * .10, .40, 1.06), (s * .05, .36, .93)], 5), .0055, 5)
    # The headlight pod on top: a rounded wedge, wider at the lens.
    pod = [superellipse(y, 0, z, w, h, 3.2, 24) for y, z, w, h in
           ((.325, 1.095, .050, .030), (.345, 1.098, .078, .050), (.40, 1.100, .104, .072), (.46, 1.092, .112, .080), (.492, 1.084, .106, .074))]
    paint.loft(pod)
    plastic.loft([superellipse(.488, 0, 1.082, .094, .062, 3.2, 24), superellipse(.500, 0, 1.079, .090, .058, 3.2, 24)])
    lamp.loft([superellipse(.498, 0, 1.079, .078, .047, 3.2, 24), superellipse(.508, 0, 1.077, .070, .041, 3.0, 24), superellipse(.512, 0, 1.076, .030, .018, 2.5, 24)])
    return {"metal": metal, "plastic": plastic, "paint": paint, "lamp": lamp, "rubber": rubber}


def across(lanes, cols):
    """A surface between lanes that run front to back. Each lane is (x, [(y, z), ...])."""
    count = 18
    rows = []
    for x, path in lanes:
        c = curve(path, 8)
        d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]
        at = np.linspace(0, d[-1], count)
        rows.append(np.c_[np.full(count, x), np.interp(at, d, c[:, 0]), np.interp(at, d, c[:, 1])])
    rows = np.array(rows)
    return np.stack([curve(rows[:, k], cols) for k in range(count)])[::-1] # from the back to the front; left to right


def body():
    paint, plastic, metal, seat, silver, lamp, red, orange, black, rubber = (Part() for _ in range(10))

    # ----- Painted bodywork -----
    front = [(.10, [(1.00, .735), (.90, .800), (.74, .855), (.58, .905), (.44, .945), (.34, .950)]),
             (.20, [(1.00, .725), (.90, .788), (.74, .838), (.58, .872), (.44, .880), (.33, .850)]),
             (.27, [(1.01, .705), (.92, .760), (.76, .800), (.60, .805), (.44, .770), (.30, .690)]),
             (.34, [(1.03, .700), (.94, .765), (.78, .808), (.60, .800), (.42, .735), (.28, .590)]),
             (.50, [(1.04, .670), (.95, .742), (.79, .788), (.60, .780), (.41, .705), (.26, .530)]),
             (.585, [(1.03, .630), (.95, .700), (.79, .748), (.60, .742), (.40, .665), (.25, .480)]),
             (.600, [(1.02, .590), (.94, .660), (.79, .712), (.60, .708), (.40, .632), (.25, .450)])]
    g = across(front, 3)
    paint.add(Part().sheet(g, .012).mirror())
    hood = across([(-.11, [(1.00, .738), (.90, .803), (.74, .858), (.58, .908), (.44, .948), (.34, .953)]),
                   (0, [(1.005, .745), (.90, .815), (.74, .872), (.58, .925), (.44, .965), (.34, .970)]),
                   (.11, [(1.00, .738), (.90, .803), (.74, .858), (.58, .908), (.44, .948), (.34, .953)])], 5)
    paint.sheet(hood, .012)
    rear = [(.13, [(-.34, .760), (-.50, .825), (-.70, .855), (-.90, .855), (-1.06, .835), (-1.14, .800)]),
            (.24, [(-.30, .690), (-.46, .795), (-.68, .842), (-.90, .845), (-1.07, .825), (-1.15, .785)]),
            (.33, [(-.27, .600), (-.43, .745), (-.66, .822), (-.90, .830), (-1.08, .808), (-1.16, .765)]),
            (.50, [(-.25, .530), (-.41, .700), (-.64, .795), (-.90, .808), (-1.09, .785), (-1.17, .735)]),
            (.585, [(-.24, .480), (-.40, .660), (-.64, .755), (-.90, .768), (-1.09, .742), (-1.17, .690)]),
            (.600, [(-.24, .450), (-.40, .625), (-.64, .718), (-.90, .730), (-1.09, .705), (-1.165, .655)])]
    paint.add(Part().sheet(across(rear, 3), .012).mirror())
    # The tank between your knees, narrowing down to the engine.
    tank = lambda y, top, low, w, p=3.0: superellipse(y, 0, (top + low) / 2, w, (top - low) / 2, p, 28)
    paint.loft([tank(y, t, l, w) for y, t, l, w in ((-.36, .790, .58, .150), (-.28, .800, .56, .165), (-.10, .815, .55, .170), (.02, .870, .55, .180), (.12, .925, .56, .190),
                                                     (.26, .955, .58, .200), (.40, .945, .62, .205), (.50, .900, .64, .190))])
    paint.loft([tank(y, t, l, w) for y, t, l, w in ((-1.10, .800, .66, .17), (-.90, .830, .66, .19), (-.60, .830, .64, .18), (-.34, .790, .60, .15))])

    # ----- Black plastic: dash, grille, footwells, fuel cap -----
    plastic.loft([superellipse(y, 0, z, w, h, 3, 24) for y, z, w, h in ((.22, .955, .085, .020), (.30, .965, .105, .030), (.44, .965, .105, .030), (.52, .935, .080, .020))])
    plastic.lathe((0, .135, .925), (0, -.25, 1), [(0, .040), (.020, .040), (.026, .034), (.026, 0)], 16)
    plastic.loft([superellipse(y, 0, z, w, h, 4, 24) for y, z, w, h in ((.80, .640, .26, .100), (.94, .635, .28, .095), (.985, .635, .27, .080))])
    nose = Part().loft([superellipse(y, .285, z, w, h, 3.5, 20) for y, z, w, h in ((.86, .655, .115, .070), (.985, .645, .125, .065), (1.003, .642, .118, .058))])
    plastic.add(nose.mirror())
    for k in range(9):      # the mesh in the grille
        x = -.16 + .04 * k
        black.tube([(x - .035, .987, .575), (x + .035, .987, .700)], .0035, 4)
        black.tube([(x + .035, .990, .575), (x - .035, .990, .700)], .0035, 4)
    step = Part()
    step.sheet(np.array([[(x, y, z) for x in (.15, .30, .43)] for y, z in ((-.30, .36), (-.24, .285), (.0, .275), (.22, .285), (.28, .36))]), .018)
    for y in np.linspace(-.19, .18, 9):
        step.box((.19, y - .007, .278), (.42, y + .007, .294))
    step.sheet(np.array([[(.435, y, z) for y, z in ((a, b), (a, c))] for a, b, c in ((.27, .34, .46), (.22, .27, .40), (-.22, .27, .40), (-.27, .34, .46))]), .014)
    step.sheet(np.array([[(.155, y, .27 + .30 * v), (.150, y, .40 + .18 * v)] for y, v in ((.30, 1.0), (.10, .8), (-.10, .8), (-.32, 1.0))]), .012)
    step.sheet(np.array([[(x, .30, .36), (x, .36, .60)] for x in (.16, .30, .42, .52)]), .012)
    step.sheet(np.array([[(x, -.30, .36), (x, -.335, .58)] for x in (.52, .42, .30, .16)]), .012)
    plastic.add(step.mirror())
    plastic.loft([superellipse(y, 0, z, w, h, 4, 20) for y, z, w, h in ((-1.15, .655, .22, .065), (-1.10, .66, .26, .080), (-.90, .68, .26, .070))])
    plastic.box((-.085, -1.165, .46), (.085, -1.10, .62))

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
    bar.tube(curve([(.165, .90, .36), (.165, 1.04, .40), (.170, 1.135, .50), (.170, 1.165, .64), (.170, 1.145, .78), (.170, 1.07, .845), (.170, .97, .83)], 4), .0165, 8)
    bar.tube(curve([(.170, 1.150, .760), (.28, 1.140, .765), (.375, 1.10, .755), (.410, 1.065, .70), (.400, 1.07, .60), (.345, 1.10, .535), (.25, 1.135, .520), (.168, 1.140, .520)], 4), .0140, 8)
    bar.tube(curve([(.405, 1.065, .70), (.420, .98, .69), (.400, .88, .64)], 3), .012, 7)
    metal.add(bar.mirror())
    for y, z in ((1.158, .700), (1.155, .585), (1.118, .470)):
        metal.tube([(-.17, y, z), (.17, y, z)], .0125, 7)
    silver.sheet(np.array([[(x * w, y, z) for x in (-1, 0, 1)] for y, z, w in ((.40, .215, .13), (.84, .225, .15), (.98, .300, .15), (1.07, .390, .13), (1.10, .440, .11))]), .010)
    metal.lathe((-.085, 1.085, .505), (1, 0, 0), [(0, 0), (0, .038), (.014, .038), (.016, .026), (.154, .026), (.156, .038), (.17, .038), (.17, 0)], 14)
    for z in np.linspace(.035, .135, 7):
        silver.lathe((-.085 + z, 1.085, .505), (1, 0, 0), [(0, .0265), (.007, .031), (.014, .0265)], 12)
    silver.tube(curve([(0, 1.13, .475), (0, 1.14, .42), (.018, 1.14, .385), (.0, 1.14, .360), (-.028, 1.14, .375), (-.03, 1.14, .400)], 5), .0085, 7)

    # ----- Lights -----
    eye = Part().loft([np.array([(.190, y, .610), (.190 + e, y, .688 - e), (.385 - e, y - .02, .700 - e), (.375, y - .02, .640), (.330, y - .01, .596 + e)])[::-1]
                       for y, e in ((1.000, 0), (1.014, .002), (1.020, .012))])
    lamp.add(eye.mirror())
    red.loft([superellipse(y, 0, .735, w, .024, 4, 16) for y, w in ((-1.185, .070), (-1.170, .078), (-1.12, .078))])
    tail, blink = Part(), Part()
    tail.loft([superellipse(y, .385, .735, w, .026, 4, 16) for y, w in ((-1.192, .055), (-1.178, .062), (-1.12, .062))])
    blink.loft([superellipse(y, .487, .735, w, .025, 4, 16) for y, w in ((-1.186, .032), (-1.172, .038), (-1.12, .038))])
    red.add(tail.mirror())
    orange.add(blink.mirror())

    # ----- Rear rack -----
    rack = Part()
    h = .935
    loop = curve([(.0, -.50, h), (.33, -.50, h), (.405, -.535, h), (.43, -.62, h), (.43, -1.02, h), (.40, -1.12, h), (.33, -1.15, h), (0, -1.15, h)], 4)
    rack.tube(loop, .0135, 8)
    for x in (.14, .29):
        rack.tube([(x, -.50, h), (x, -1.15, h)], .0095, 6)
    rack.tube(curve([(.43, -.66, h), (.43, -.68, h + .052), (.43, -.76, h + .060), (.43, -.92, h + .060), (.43, -.99, h + .050), (.43, -1.01, h)], 3), .0105, 6)
    rack.tube([(.25, -.58, h), (.25, -.56, .80)], .011, 6)
    rack.tube([(.30, -1.02, h), (.30, -1.00, .80)], .011, 6)
    metal.add(rack.mirror())
    for y in (-.66, -.82, -.99):
        metal.tube([(-.43, y, h), (.43, y, h)], .0095, 6)
    metal.tube(curve([(-.33, -1.15, h), (-.31, -1.155, h + .06), (-.24, -1.16, h + .072), (.24, -1.16, h + .072), (.31, -1.155, h + .06), (.33, -1.15, h)], 3), .0115, 7)
    metal.tube(curve([(-.30, -.50, h), (-.28, -.495, h + .04), (-.22, -.49, h + .05), (.22, -.49, h + .05), (.28, -.495, h + .04), (.30, -.50, h)], 3), .0105, 7)

    # ----- Exhaust, tow ball -----
    silver.lathe((.235, -.72, .600), (.05, -1, .03), [(0, .03), (.02, .058), (.36, .062), (.375, .052), (.380, .040), (.43, .036), (.435, .030), (.36, .028), (.36, 0)], 20)
    silver.tube(curve([(.235, -.73, .600), (.20, -.60, .56), (.17, -.35, .52), (.16, -.15, .53)], 4), .021, 8)
    metal.box((-.03, -1.20, .395), (.03, -.80, .425))
    silver.lathe((0, -1.165, .425), (0, 0, 1), [(0, .014), (.02, .014), (.028, .024), (.045, .027), (.062, .020), (.068, 0)], 12)
    return {"paint": paint, "plastic": plastic, "metal": metal, "seat": seat, "silver": silver, "lamp": lamp, "red": red, "orange": orange, "black": black, "rubber": rubber}


# Writing on the bodywork: (picture, which side it is seen from, middle (across, up), width, tilt in degrees).
# From the side, "across" is Y; from above it is Y too.
DECALS = [(name, side, middle, width, tilt * (1 if side == "right" else -1)) for side in ("right", "left") for name, middle, width, tilt in
          (("name", (.135, .775), .205, 14), ("tie", (.655, .730), .19, 4), ("tie", (-.86, .748), .19, 0), ("label", (-.235, .690), .05, 0), ("unit", (-.07, .690), .13, 0))]
