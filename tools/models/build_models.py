import sys, math, random, os
sys.path.insert(0, os.path.dirname(__file__))
from kit import *
random.seed(7)
FACES = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../Assets/Resources/Faces"))
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../Assets/Resources/Models"))
PREV = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../docs/previews"))
V = Vector

def skeleton(spec):
    """Joint empties (identity rotation) at the same places as Characters.cs."""
    j = {}
    j['root'] = empty('Root', (0, 0, 0))
    j['Hips'] = empty('Hips', (0, 0, spec['hip']), j['root'])
    j['Spine'] = empty('Spine', (0, 0, spec['hip'] + spec['th'] * .25), j['Hips'])
    top = spec['hip'] + spec['th'] * .25 + spec['torso']
    j['Neck'] = empty('Neck', (0, 0, top), j['Spine'])
    j['Head'] = empty('Head', (0, 0, top + spec['neck']), j['Neck'])
    sx = spec['th'] * .75; sz = spec['hip'] + spec['th'] * .25 + spec['torso'] * .92
    j['ShoulderL'] = empty('ShoulderL', (-sx, 0, sz), j['Spine']); j['ShoulderR'] = empty('ShoulderR', (sx, 0, sz), j['Spine'])
    j['ElbowL'] = empty('ElbowL', (-sx, 0, sz - spec['au']), j['ShoulderL']); j['ElbowR'] = empty('ElbowR', (sx, 0, sz - spec['au']), j['ShoulderR'])
    hz = spec['hip'] - spec['th'] * .2; hx = spec['th'] * .38
    j['HipL'] = empty('HipL', (-hx, 0, hz), j['Hips']); j['HipR'] = empty('HipR', (hx, 0, hz), j['Hips'])
    j['KneeL'] = empty('KneeL', (-hx, 0, hz - spec['up']), j['HipL']); j['KneeR'] = empty('KneeR', (hx, 0, hz - spec['up']), j['HipR'])
    j['Jaw'] = empty('Jaw', (0, -spec['jawy'], top + spec['neck'] + 0.05), j['Head']) if 'jawy' in spec else None
    j['Tail'] = empty('Tail', (0, .12, spec['hip'] - .1), j['Hips'])
    j['FaceAnchor'] = empty('FaceAnchor', (0, -spec.get('faceY', .2), top + spec['neck'] + spec.get('faceZ', .17)), j['Head'])
    return j

def W(j, n): return world(j[n])


def build_hand(j, side, mats, claw=False, scale=1.0):
    """Palm + 4 fingers (2 joints each, knuckles) + thumb. Finger joints are empties so Unity can curl them."""
    s2 = -1 if side == 'L' else 1
    el = W(j, 'Elbow' + side); wrist = el + V((0, 0, -j['_S']['al']))
    skin, knuckle, nail = mats
    k = scale
    palm = part(sphere("Palm" + side, wrist + V((0, 0, -.04 * k)), .5, skin, None, 28, 16, 1, (.055 * k, .03 * k, .07 * k)), j['Elbow' + side])
    for i in range(4):
        x = wrist.x + (i - 1.5) * .026 * k * (1 if claw else 1.0); L1, L2 = (.075 if not claw else .11) * k, (.06 if not claw else .1) * k
        base = V((x, wrist.y - .01 * k, wrist.z - .09 * k))
        ja = empty(f"Finger{side}{i}A", base, j['Elbow' + side]); jb = empty(f"Finger{side}{i}B", base + V((0, 0, -L1)), ja)
        part(sphere(f"Knuckle{side}{i}", base, .5, knuckle, None, 14, 8, 0, (.016 * k, .016 * k, .016 * k)), ja)
        part(limb(f"Prox{side}{i}", base, base + V((0, 0, -L1)), .014 * k, .012 * k, skin, rings=4, seg=14), ja)
        part(sphere(f"Mid{side}{i}", base + V((0, 0, -L1)), .5, knuckle, None, 12, 8, 0, (.0125 * k,) * 3), jb)
        tip = base + V((0, -.004 * k, -L1 - L2))
        part(limb(f"Dist{side}{i}", base + V((0, 0, -L1)), tip, .012 * k, .007 * k, skin, rings=4, seg=14), jb)
        part(cone(f"Nail{side}{i}", tip + V((0, -.004 * k, .0)), .007 * k, .002 * k, (.035 if claw else .012) * k, nail, None, 8, (math.pi, 0, 0)), jb)
    ja = empty(f"Thumb{side}A", wrist + V((s2 * -.05 * k * -1 * -1, -.01, -.05 * k)) , j['Elbow' + side]); 
    part(limb("Thumb" + side, wrist + V((-s2 * .05 * k, -.01 * k, -.05 * k)), wrist + V((-s2 * .085 * k, -.03 * k, -.11 * k)), .015 * k, .01 * k, skin, rings=4, seg=14), ja)

def foot(j, side, mats, hoof=False):
    s2 = -1 if side == 'L' else 1
    kn = W(j, 'Knee' + side); ank = kn + V((0, 0, -j['_S']['lo']))
    skin, dark = mats
    if hoof:
        part(cone("Hoof" + side, ank + V((0, -.03, -.05)), .075, .095, .1, dark, None, 20), j['Knee' + side])
    else:
        part(box("Shoe" + side, ank + V((0, -.09, -.04)), (.12, .3, .09), skin, None, .03, 2), j['Knee' + side])
        part(sphere("Toe" + side, ank + V((0, -.22, -.035)), .5, skin, None, 24, 12, 1, (.075, .08, .05)), j['Knee' + side])

def humanoid(S, bodym, accm, metal, skin_hand, claw=False, hoof=False, tailm=None):
    """Body shared by the cast: pelvis, shaped torso with panel seams, vertebral neck, ball joints, ridged limbs, hands, feet."""
    j = skeleton(S); j['_S'] = S
    hips, spine, neck, head = W(j, 'Hips'), W(j, 'Spine'), W(j, 'Neck'), W(j, 'Head')
    part(box("Pelvis", hips, (S['th'] * 1.0, S['th'] * .62, S['th'] * .3), metal, None, .03, 2), j['Hips'])
    part(sphere("Torso", spine + V((0, 0, S['torso'] * .5)), .5, bodym, None, 56, 28, 2, (S['th'] * .68, S['th'] * .42, S['torso'] * .54)), j['Spine'])
    part(sphere("Belly", spine + V((0, -S['th'] * .15, S['torso'] * .32)), .5, accm, None, 40, 20, 2, (S['th'] * .5, S['th'] * .3, S['torso'] * .3)), j['Spine'])
    for i in range(3):   # stitched panel seams across the torso
        z = spine.z + S['torso'] * (.3 + i * .22)
        part(limb(f"Seam{i}", (-S['th'] * .55, -S['th'] * .33, z), (S['th'] * .55, -S['th'] * .33, z), .007, .007, metal, rings=6, seg=8), j['Spine'])
    for i in range(7):
        part(cone(f"Vert{i}", (0, .02, spine.z + S['torso'] + i / 6 * S['neck']), .075, .075, .03, metal), j['Neck'] if i else j['Spine'])
    part(limb("NeckTube", (0, .02, neck.z - .04), (0, .02, head.z + .02), .07, .06, bodym, rings=10, ridge=.1), j['Neck'])
    for s, side in ((-1, 'L'), (1, 'R')):
        sh, el = W(j, 'Shoulder' + side), W(j, 'Elbow' + side); hp, kn = W(j, 'Hip' + side), W(j, 'Knee' + side)
        part(sphere("ShBall" + side, sh, .5, metal, None, 28, 14, 1, (.08, .08, .08)), j['Shoulder' + side])
        part(limb("UpperArm" + side, sh, el, .07, .058, bodym, rings=12, ridge=.06), j['Shoulder' + side])
        part(sphere("ElBall" + side, el, .5, metal, None, 28, 14, 1, (.07, .07, .07)), j['Elbow' + side])
        part(limb("Forearm" + side, el, el + V((0, 0, -S['al'])), .062, .045, accm, rings=12, ridge=.06), j['Elbow' + side])
        build_hand(j, side, (skin_hand, metal, accm), claw=claw)
        part(sphere("HipBall" + side, hp, .5, metal, None, 28, 14, 1, (.095, .095, .095)), j['Hip' + side])
        part(limb("Thigh" + side, hp, kn, .105, .075, bodym, rings=14, ridge=.05), j['Hip' + side])
        part(sphere("KnBall" + side, kn, .5, metal, None, 28, 14, 1, (.08, .08, .08)), j['Knee' + side])
        part(limb("Shin" + side, kn, kn + V((0, 0, -S['lo'])), .07, .05, accm, rings=14, ridge=.05), j['Knee' + side])
        foot(j, side, (accm, metal), hoof=hoof)
    return j

def eye(j, name, pos, r, white, iris, lid, side, slit=False):
    part(sphere(name + "W", pos, .5, white, None, 28, 16, 1, (r, r * .55, r)), j['Head'])
    part(sphere(name + "I", pos + V((0, -r * .45, 0)), .5, iris, None, 24, 14, 0, (r * (.28 if slit else .6), r * .2, r * (.7 if slit else .6))), j['Head'])
    part(sphere(name + "H", pos + V((side * r * .15, -r * .62, r * .25)), .5, mat("Glint", (1, 1, 1), .05, emit=(1, 1, 1), strength=3), None, 10, 6, 0, (r * .1,) * 3), j['Head'])
    part(sphere(name + "Lid", pos + V((0, -r * .15, r * .55)), .5, lid, None, 24, 12, 0, (r * 1.05, r * .6, r * .55)), j['Head'])

# ------------------------------------------------------------------------------------------------
def camel():
    reset()
    S = dict(hip=.95, torso=.85, neck=.5, up=.5, lo=.5, th=.5, au=.42, al=.42, jawy=.1, faceY=.2, faceZ=.17)
    fur = mat("CamelFur", (0.74, 0.55, 0.32), .85); fur2 = mat("CamelFur2", (0.47, 0.32, 0.17), .85); metal = mat("CamelMetal", (0.14, 0.14, 0.15), .35, .9)
    cloth = mat("CamelCloth", (0.8, 0.12, 0.12), .7); eyew = mat("EyeW", (.95, .93, .88), .15); iris = mat("CamelIris", (.1, .05, .02), .1, coat=.8)
    j = humanoid(S, fur, fur2, metal, fur2)
    hips, spine, neck, head = W(j, 'Hips'), W(j, 'Spine'), W(j, 'Neck'), W(j, 'Head')
    part(sphere("Hump", spine + V((0, .26, S['torso'] * .72)), .5, fur, None, 40, 22, 2, (.26, .26, .3)), j['Spine'])
    part(sphere("Hump2", spine + V((0, .3, S['torso'] * .55)), .5, fur2, None, 28, 14, 1, (.2, .06, .2)), j['Spine'])
    for i in range(14):   # fur tufts along the hump and chest
        a = i / 14 * math.tau; part(cone(f"Tuft{i}", spine + V((math.cos(a) * .2, .3 + math.sin(a) * .12, S['torso'] * .78)), .03, .004, .12, fur2, None, 8, (math.radians(-20), 0, a)), j['Spine'])
    hc = head + V((0, 0, .2))
    part(sphere("Skull", hc, .5, fur, None, 48, 28, 2, (.23, .27, .22)), j['Head'])
    part(sphere("Muzzle", hc + V((0, -.2, -.06)), .5, fur2, None, 40, 22, 2, (.14, .16, .11)), j['Head'])
    part(sphere("Nose", hc + V((0, -.345, -.03)), .5, mat("Nose", (.05, .03, .03), .3), None, 20, 12, 1, (.045, .025, .03)), j['Head'])
    for s in (-1, 1):
        eye(j, f"Eye{s}", hc + V((s * .11, -.21, .07)), .06, eyew, iris, fur2, s)
        part(sphere(f"Ear{s}", hc + V((s * .22, .0, .15)), .5, fur2, None, 24, 14, 1, (.06, .04, .14), (0, s * .5, s * .35)), j['Head'])
        part(sphere(f"EarIn{s}", hc + V((s * .22, -.02, .15)), .5, cloth, None, 20, 10, 0, (.04, .03, .1), (0, s * .5, s * .35)), j['Head'])
        part(sphere(f"Nostril{s}", hc + V((s * .02, -.365, -.025)), .5, mat("Dark", (0, 0, 0), .9), None, 10, 6, 0, (.008, .008, .008)), j['Head'])
        part(box(f"Lash{s}", hc + V((s * .11, -.235, .135)), (.1, .015, .015), metal, None, .004, 1, (0, -s * .25, 0)), j['Head'])
    part(box("Mouth", hc + V((0, -.3, -.11)), (.2, .02, .015), metal, None, .004, 1), j['Head'])
    face_decal("FaceZayed", "/tmp/facebake/zayed.png", hc + V((0, -.29, .0)), .36, j['Head'])
    for i in range(9): part(cone(f"Crest{i}", hc + V(((i - 4) * .032, .02, .27)), .02, .004, .11, fur2, None, 8, (math.radians(-18), 0, (i - 4) * math.radians(8))), j['Head'])
    part(sphere("BowL", neck + V((-.09, -.08, .0)), .5, cloth, None, 24, 12, 1, (.09, .05, .06), (0, 0, .3)), j['Neck'])
    part(sphere("BowR", neck + V((.09, -.08, .0)), .5, cloth, None, 24, 12, 1, (.09, .05, .06), (0, 0, -.3)), j['Neck'])
    part(sphere("BowK", neck + V((0, -.08, 0)), .5, cloth, None, 16, 10, 1, (.04, .045, .04)), j['Neck'])
    for i in range(3): part(sphere(f"Button{i}", spine + V((0, -S['th'] * .38, S['torso'] * (.3 + i * .18))), .5, metal, None, 16, 10, 1, (.022,) * 3), j['Spine'])
    grow_head(j['Head'], hc, 1.65, lift=.03, drop=("Muzzle","Nose","Nostril","Eye","Lash","Mouth"))
    fur_detail(("CamelFur","CamelFur2"), 0.014, 0.05)
    return j

def cat():
    reset()
    S = dict(hip=.78, torso=.7, neck=.35, up=.42, lo=.4, th=.46, au=.36, al=.36, jawy=.1, faceY=.2, faceZ=.15)
    pink = mat("CatPink", (0.93, 0.5, 0.7), .75); white = mat("CatWhite", (0.97, 0.93, 0.95), .7); metal = mat("CatMetal", (0.14, 0.14, 0.16), .35, .9)
    purple = mat("CatBow", (0.55, 0.15, 0.7), .5); eyew = mat("EyeW", (.95, .95, .98), .15); iris = mat("CatIris", (.1, .6, .35), .1, emit=(.1, .8, .4), strength=1.5, coat=.8)
    j = humanoid(S, pink, white, metal, white)
    hips, spine, neck, head = W(j, 'Hips'), W(j, 'Spine'), W(j, 'Neck'), W(j, 'Head')
    hc = head + V((0, 0, .17))
    part(sphere("Skull", hc, .5, pink, None, 48, 28, 2, (.27, .24, .21)), j['Head'])
    part(sphere("Snout", hc + V((0, -.2, -.07)), .5, white, None, 32, 18, 2, (.12, .1, .08)), j['Head'])
    part(sphere("Nose", hc + V((0, -.295, -.03)), .5, mat("CatNose", (.9, .3, .4), .3), None, 14, 8, 1, (.035, .02, .025)), j['Head'])
    for s in (-1, 1):
        eye(j, f"Eye{s}", hc + V((s * .12, -.2, .05)), .075, eyew, iris, pink, s)
        part(cone(f"Ear{s}", hc + V((s * .16, .0, .26)), .09, .008, .24, pink, None, 24, (0, s * .12, s * .3)), j['Head'])
        part(cone(f"EarIn{s}", hc + V((s * .16, -.03, .25)), .06, .006, .19, white, None, 24, (0, s * .12, s * .3)), j['Head'])
        for k in range(3):   # whiskers
            ang = (k - 1) * .22
            part(limb(f"Whisk{s}{k}", hc + V((s * .06, -.27, -.07 + k * .015)), hc + V((s * .33, -.3, -.07 + k * .015 + ang * .3)), .004, .0015, white, rings=4, seg=8), j['Head'])
    face_decal("FaceBubbles", "/tmp/facebake/bubbles.png", hc + V((0, -.29, .0)), .36, j['Head'])
    part(sphere("BowL", hc + V((.12, -.06, .27)), .5, purple, None, 24, 12, 1, (.1, .04, .07), (0, 0, -.4)), j['Head'])
    part(sphere("BowR", hc + V((.26, -.06, .3)), .5, purple, None, 24, 12, 1, (.1, .04, .07), (0, 0, .4)), j['Head'])
    part(sphere("BowK", hc + V((.19, -.06, .285)), .5, purple, None, 14, 8, 1, (.04,) * 3), j['Head'])
    tl = W(j, 'Tail')
    for i in range(8):   # segmented curling tail
        part(sphere(f"Tail{i}", tl + V((math.sin(i * .5) * .08, .12 + i * .06, -.02 + i * .05)), .5, pink if i % 2 else white, None, 18, 10, 1, (.05 - i * .003,) * 3), j['Tail'])
    grow_head(j['Head'], hc, 1.65, lift=.03, drop=("Snout","Nose","Eye","Whisk"))
    fur_detail(("CatPink","CatWhite"), 0.014, 0.05)
    return j

def goat():
    reset()
    S = dict(hip=.88, torso=.8, neck=.4, up=.46, lo=.46, th=.52, au=.4, al=.4, jawy=.1, faceY=.2, faceZ=.16)
    wool = mat("GoatWool", (0.93, 0.88, 0.78), .9); horn = mat("GoatHorn", (0.35, 0.26, 0.17), .45, coat=.3); hoofm = mat("GoatHoof", (0.1, 0.08, 0.07), .4, .2)
    metal = mat("GoatMetal", (0.14, 0.14, 0.15), .35, .9); eyew = mat("EyeW", (.96, .92, .6), .15); pupil = mat("GoatPupil", (0.02, 0.02, 0.02), .1, coat=.8)
    j = humanoid(S, wool, mat("GoatLeg", (0.55, 0.44, 0.33), .8), metal, wool, hoof=True)
    hips, spine, neck, head = W(j, 'Hips'), W(j, 'Spine'), W(j, 'Neck'), W(j, 'Head')
    hc = head + V((0, 0, .18))
    part(sphere("Skull", hc, .5, wool, None, 48, 28, 2, (.23, .26, .22)), j['Head'])
    part(sphere("Muzzle", hc + V((0, -.2, -.07)), .5, wool, None, 36, 20, 2, (.12, .14, .1)), j['Head'])
    part(sphere("Nose", hc + V((0, -.325, -.04)), .5, mat("GoatNose", (.25, .18, .16), .35), None, 16, 10, 1, (.05, .02, .03)), j['Head'])
    for s in (-1, 1):
        eye(j, f"Eye{s}", hc + V((s * .13, -.19, .04)), .07, eyew, pupil, wool, s, slit=True)   # horizontal goat pupils
        part(sphere(f"Ear{s}", hc + V((s * .28, -.02, .0)), .5, wool, None, 24, 14, 1, (.14, .04, .06), (0, 0, s * -.35)), j['Head'])
        prev = hc + V((s * .1, .05, .22))
        for k in range(1, 7):   # ridged spiral horns
            t = k / 6; pos = hc + V((s * (.1 + math.sin(t * 2.1) * .13), .05 + math.sin(t * 3.1) * .1, .22 + t * .26))
            part(limb(f"Horn{s}{k}", prev, pos, .045 - (k - 1) * .005, .04 - k * .005, horn, rings=3, seg=14, ridge=.12), j['Head']); prev = pos
    face_decal("FaceTaffy", "/tmp/facebake/taffy.png", hc + V((0, -.29, .0)), .36, j['Head'])
    for i in range(6): part(cone(f"Beard{i}", hc + V(((i - 2.5) * .02, -.25, -.19 - (i % 2) * .02)), .016, .004, .1 + (i % 3) * .02, wool, None, 8, (math.radians(172), 0, 0)), j['Head'])
    for i in range(8): part(cone(f"Wool{i}", hc + V(((i - 3.5) * .045, .0, .22)), .035, .005, .1, wool, None, 8, (math.radians(-10), 0, (i - 3.5) * math.radians(8))), j['Head'])
    tl = W(j, 'Tail'); part(sphere("TailPuff", tl + V((0, .14, -.04)), .5, wool, None, 20, 12, 1, (.07, .07, .09)), j['Tail'])
    grow_head(j['Head'], hc, 1.65, lift=.03, drop=("Muzzle","Nose","Eye"))
    fur_detail(("GoatWool","GoatLeg"), 0.014, 0.05)
    return j

# ------------------------------------------------------------------------------------------------
def falcon():
    reset()
    S = dict(hip=1.35, torso=.8, neck=.45, up=.75, lo=.8, th=.36, au=.78, al=.85, jawy=.18, faceY=.2, faceZ=.17)
    j = skeleton(S)
    dark = mat("FalconDark", (0.16, 0.10, 0.06), .55); brown = mat("FalconBrown", (0.30, 0.19, 0.10), .6)
    cream = mat("FalconCream", (0.86, 0.76, 0.56), .5); bone = mat("FalconBone", (0.9, 0.86, 0.74), .35)
    metal = mat("FalconMetal", (0.12, 0.12, 0.13), .35, .9); beakm = mat("FalconBeak", (0.35, 0.28, 0.16), .35, .1, coat=.6)
    eyem = mat("FalconEye", (1, .45, .05), .1, emit=(1, .5, .08), strength=9); mouth = mat("FalconMouth", (0.03, 0.01, 0.02), .8)
    hips, spine, neck, head = W(j, 'Hips'), W(j, 'Spine'), W(j, 'Neck'), W(j, 'Head')
    # --- pelvis / torso / spine
    part(box("Pelvis", hips, (S['th'] * 1.0, S['th'] * .62, S['th'] * .3), metal, None, .03, 1), j['Hips'])
    tz = spine + V((0, 0, S['torso'] * .5))
    part(sphere("Torso", tz, .5, dark, None, 48, 24, 1, (S['th'] * 1.25 * .62, S['th'] * .75 * .75, S['torso'] * .52)), j['Spine'])
    for i in range(7):   # barred cream breast feathers
        z = spine.z + S['torso'] * (.2 + i * .1)
        part(sphere(f"Bar{i}", (0, -S['th'] * .27, z), .5, cream, None, 32, 12, 1, (S['th'] * (.62 - abs(i - 3) * .03), .07, .045)), j['Spine'])
    for i in range(6):   # rib hints + chest plate rivets
        z = spine.z + S['torso'] * (.18 + i * .12)
        for s in (-1, 1): part(sphere(f"Rib{i}{s}", (s * S['th'] * .65, 0, z), .5, brown, None, 16, 8, 0, (.05, .12, .035)), j['Spine'])
    for i in range(9):   # vertebrae / neck discs
        z = spine.z + S['torso'] + (i / 8) * S['neck']
        part(cone(f"Vert{i}", (0, .02, z), .09 - i * .004, .09 - i * .004, .035, metal), j['Neck'] if i > 0 else j['Spine'])
    part(limb("NeckTube", (0, .02, neck.z - .05), (0, .02, head.z + .02), .075, .06, brown, rings=12, ridge=.12), j['Neck'])
    # --- head: cream falcon skull, dark crown, malar stripes, brow
    hc = head + V((0, 0, .2))
    part(sphere("Skull", hc, .5, cream, None, 48, 28, 2, (.24, .29, .31)), j['Head'])
    part(sphere("Crown", hc + V((0, .06, .09)), .5, dark, None, 40, 20, 1, (.23, .27, .21)), j['Head'])
    for s in (-1, 1):
        part(sphere(f"Malar{s}", hc + V((s * .12, -.215, -.09)), .5, dark, None, 20, 14, 1, (.03, .03, .15)), j['Head'])   # teardrop under each eye
        part(box(f"Brow{s}", hc + V((s * .1, -.235, .105)), (.14, .06, .045), dark, None, .01, 1, (0, -s * .5, 0)), j['Head'])
        part(sphere(f"Eye{s}", hc + V((s * .1, -.248, .045)), .5, eyem, None, 24, 14, 0, (.055, .03, .035), (0, -s * .35, 0)), j['Head'])
        part(sphere(f"Lid{s}", hc + V((s * .1, -.252, .085)), .5, dark, None, 24, 14, 0, (.07, .03, .035), (0, -s * .5, 0)), j['Head'])
        for k in range(3): part(cone(f"Crest{s}{k}", hc + V((s * (.05 + k * .035), .12, .2 - k * .02)), .02, .003, .16, dark, None, 8, (math.radians(-35 - k * 6), 0, s * math.radians(12 + k * 8))), j['Head'])
    # --- beak: hooked upper, hinged lower with teeth
    bp = hc + V((0, -.26, -.1))
    part(limb("BeakU1", bp + V((0, .02, .06)), bp + V((0, -.16, .03)), .07, .055, beakm, rings=6), j['Head'])
    part(limb("BeakU2", bp + V((0, -.16, .03)), bp + V((0, -.27, -.05)), .055, .015, beakm, rings=5, seg=20), j['Head'])
    jaw = W(j, 'Jaw')
    part(limb("BeakL", jaw + V((0, .0, -.01)), jaw + V((0, -.2, -.04)), .05, .02, beakm, rings=6, seg=20), j['Jaw'])
    for i in range(7):
        t = i / 6; y = -.04 - t * .17
        part(cone(f"TeethU{i}", bp + V((0, y + .02, -.045 - t * .04)), .012, .002, .06 - t * .02, bone, None, 8, (math.pi, 0, 0)), j['Head'])
        part(cone(f"TeethL{i}", jaw + V((0, y + .03, .01 + t * -.03)), .01, .002, .055 - t * .02, bone, None, 8, (0, 0, 0)), j['Jaw'])
    part(sphere("Tongue", jaw + V((0, -.08, -.01)), .5, mat("Tongue", (0.5, .08, .1), .5), None, 16, 10, 1, (.03, .08, .015)), j['Jaw'])
    # --- arms: feathered, ball joints, talon hands
    for s, side in ((-1, 'L'), (1, 'R')):
        sh, el = W(j, 'Shoulder' + side), W(j, 'Elbow' + side); hand = el + V((0, 0, -S['al']))
        part(sphere("ShBall" + side, sh, .5, metal, None, 32, 16, 1, (.075, .075, .075)), j['Shoulder' + side])
        part(limb("UpperArm" + side, sh, el, .075, .06, brown, rings=12, ridge=.08), j['Shoulder' + side])
        for i in range(8):   # layered shoulder/forearm feathers
            t = i / 7; z = sh.z - .1 - t * .62
            part(sphere(f"UFeather{side}{i}", (sh.x + s * (.07 + t * .03), .0, z), .5, brown if i % 2 else dark, None, 18, 10, 0, (.025, .09 + t * .05, .13), (0, 0, s * math.radians(8))), j['Shoulder' + side])
        part(sphere("ElBall" + side, el, .5, metal, None, 28, 14, 1, (.07, .07, .07)), j['Elbow' + side])
        part(limb("Forearm" + side, el, hand, .065, .042, dark, rings=12, ridge=.1), j['Elbow' + side])
        for i in range(10):
            t = i / 9; z = el.z - .1 - t * .62
            part(sphere(f"FFeather{side}{i}", (el.x + s * (.05 + t * .02), .0, z), .5, brown if i % 2 else cream, None, 18, 10, 0, (.02, .08, .16 + t * .05), (0, 0, s * math.radians(14))), j['Elbow' + side])
        j['_S'] = S; build_hand(j, side, (dark, metal, bone), claw=True, scale=1.15)
    # --- legs: thigh, knee ball, shin, taloned foot
    for s, side in ((-1, 'L'), (1, 'R')):
        hp, kn = W(j, 'Hip' + side), W(j, 'Knee' + side); ank = kn + V((0, 0, -S['lo']))
        part(sphere("HipBall" + side, hp, .5, metal, None, 28, 14, 1, (.09, .09, .09)), j['Hip' + side])
        part(limb("Thigh" + side, hp, kn, .11, .075, brown, rings=14, ridge=.06), j['Hip' + side])
        for i in range(7): part(sphere(f"Plume{side}{i}", (hp.x + s * .07, .02, hp.z - .1 - i * .09), .5, cream if i % 2 else brown, None, 16, 8, 0, (.02, .06, .08)), j['Hip' + side])
        part(sphere("KnBall" + side, kn, .5, metal, None, 28, 14, 1, (.075, .075, .075)), j['Knee' + side])
        part(limb("Shin" + side, kn, ank, .07, .045, dark, rings=14, ridge=.08), j['Knee' + side])
        for f in range(3):
            a = (f - 1) * .28
            part(limb(f"Toe{side}{f}", ank, ank + V((a * .22, -.24, -.045)), .03, .008, bone, rings=5, seg=12), j['Knee' + side])
        part(limb("Hallux" + side, ank, ank + V((0, .12, -.04)), .024, .006, bone, rings=4, seg=12), j['Knee' + side])
    # --- mantle: overlapping back feathers, shoulder pauldrons, exposed cables at the joints
    for row in range(5):
        for k in range(-3, 4):
            z = spine.z + S['torso'] * (.92 - row * .16)
            part(sphere(f"Mantle{row}_{k}", (k * .065, .115 + row * .004, z), .5, dark if (row + k) % 2 else brown, None, 20, 12, 0, (.04, .02, .11), (math.radians(8), 0, k * math.radians(5))), j['Spine'])
    for s2, side in ((-1, 'L'), (1, 'R')):
        sh = W(j, 'Shoulder' + side)
        part(sphere("Pauldron" + side, sh + V((s2 * .03, .0, .04)), .5, brown, None, 32, 16, 1, (.11, .1, .07)), j['Shoulder' + side])
        for i in range(3): part(sphere(f"PaulF{side}{i}", sh + V((s2 * (.06 + i * .02), -.02, .0 - i * .06)), .5, dark, None, 14, 8, 0, (.03, .06, .09)), j['Shoulder' + side])
        for c in range(4):   # cables running along the forearm
            a = c * 1.6; el = W(j, 'Elbow' + side)
            part(limb(f"Cable{side}{c}", el + V((s2 * .03 * math.cos(a), .04 * math.sin(a) - .03, -.05)), el + V((s2 * .03 * math.cos(a), .04 * math.sin(a) - .03, -.55)), .008, .008, metal, rings=6, seg=10), j['Elbow' + side])
    # --- tail fan
    tl = W(j, 'Tail')
    for i in range(-3, 4):
        part(sphere(f"TailF{i}", tl + V((i * .06, .12, -.14)), .5, brown if i % 2 else cream, None, 18, 10, 0, (.025, .035, .30), (math.radians(-14), 0, i * math.radians(7))), j['Tail'])
    # --- the grin: a wide, upturned smile of small teeth across the face under the beak (the only expression he has)
    pts = []
    for i in range(13):
        x = (i - 6) / 6 * .17; pts.append(hc + V((x, -.215 - (1 - (x / .17) ** 2) * .09, -.15 + (x / .17) ** 2 * .08)))
    for a, b in zip(pts, pts[1:]): part(limb("Grin", a, b, .0085, .0085, mouth, rings=1, seg=8), j['Head'])
    for i, pt in enumerate(pts):
        if i % 1 == 0: part(cone(f"GrinTooth{i}", pt + V((0, -.004, .0)), .0095, .002, .045, bone, None, 6, (math.pi, 0, 0)), j['Head']); part(cone(f"GrinToothL{i}", pt + V((0, -.004, -.012)), .008, .002, .035, bone, None, 6, (0, 0, 0)), j['Head'])
    for s2 in (-1, 1): part(sphere(f"GrinCorner{s2}", pts[0 if s2 < 0 else -1] + V((0, -.004, .012)), .5, mouth, None, 10, 6, 0, (.012, .01, .012)), j['Head'])
    fur_detail(("FalconBrown", "FalconDark", "FalconCream"), 0.010, 0.035)
    return j

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); os.makedirs(PREV, exist_ok=True)
    which = sys.argv[1:] or ["falcon"]
    for w in which:
        j = globals()[w]()
        if os.environ.get("PREVIEW") == "head":
            render_preview(os.path.join(PREV, w + "_head.png"), objs_center=(0, -0.25, 2.85), cam=(0.5, -2.4, 3.0), res=(900, 900), samples=40, lens=60); continue
        render_preview(os.path.join(PREV, w + ".png"), objs_center=(0, 0, 1.45), cam=(3.2, -5.4, 2.0), res=(800, 1100), samples=24, lens=40)
        export_fbx(os.path.join(OUT, w.capitalize() + ".fbx"), j['root'])
        print("built", w)
