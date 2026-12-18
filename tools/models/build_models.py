import sys, math, random, os
sys.path.insert(0, os.path.dirname(__file__))
from kit import *
random.seed(7)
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
    part(box("Pelvis", hips, (S['th'] * 1.1, S['th'] * .7, S['th'] * .55), metal, None, .03, 1), j['Hips'])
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
        part(sphere("Palm" + side, hand, .5, dark, None, 24, 14, 1, (.05, .03, .07)), j['Elbow' + side])
        for f in range(3):
            a = (f - 1) * .22
            base = hand + V((a * .2, -.02, -.04)); tip = base + V((a * .3, -.09, -.2))
            part(limb(f"Talon{side}{f}", base, tip, .016, .004, bone, rings=5, seg=12), j['Elbow' + side])
        part(limb("Thumb" + side, hand + V((-s * .03, .0, -.02)), hand + V((-s * .09, -.06, -.1)), .014, .004, bone, rings=4, seg=12), j['Elbow' + side])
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
