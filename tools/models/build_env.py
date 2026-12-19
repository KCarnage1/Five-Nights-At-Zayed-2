"""Set-dressing kit: modelled, textured props for the diner. Each prop is its own GLB (and FBX for Unity).
Facing: front is -Y in Blender (+Z in glTF/Unity). Animated parts are separate named nodes: VentGrate, DoorPanel, Handset, LockerDoor, PanelDoor, Lever, SlatL*/SlatR*."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import *
random.seed(11)
TEX = os.path.join(os.path.dirname(os.path.abspath(__file__)), "tex"); GLB = os.environ.get("FNAZ_GLB", "/tmp/fnaz_glb"); os.makedirs(GLB, exist_ok=True); FBX = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../Assets/Resources/Models/Props"))
V = Vector

def tmat(name, png, rough=.6, metal=0.0, emit=0.0, tile=(1, 1)):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(TEX, png)); t.extension = 'REPEAT'
    if tile != (1, 1):
        mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (tile[0], tile[1], 1); tc = nt.nodes.new("ShaderNodeTexCoord")
        nt.links.new(tc.outputs["UV"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit > 0: nt.links.new(t.outputs["Color"], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = emit
    return m

def new(name):
    kit.reset(); return empty(name, (0, 0, 0))
def parent_all(root, joint=None):
    bpy.context.view_layer.update()
    for o in list(bpy.data.objects):
        if o is root or o.parent is not None or o.type == 'EMPTY' and o.name != root.name and o.parent is not None: continue
        if o.type == 'MESH': part(o, joint or root)
def grid_uv(o): pass
def cyl(name, loc, r, h, m, seg=24, rot=(0, 0, 0), sub=0, bevel=0.0):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h, calc_uvs=True)
    o = mesh_obj(name, bm); o.location = loc; o.rotation_euler = rot; return kit._finish(o, m, None, True, sub, bevel)
def tube(name, pts, r, m, seg=10):
    o = None
    for i in range(len(pts) - 1): o = limb(f"{name}{i}", pts[i], pts[i + 1], r, r, m, rings=2, seg=seg)
    return o
def export(name, root):
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.parent is None and o is not root: part(o, root)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(filepath=f"{GLB}/{name}.glb", export_format='GLB', export_yup=True, use_selection=True, export_apply=True, export_image_format='JPEG', export_jpeg_quality=85, export_animations=False)
    os.makedirs(FBX, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=f"{FBX}/{name}.fbx", use_selection=True, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, add_leaf_bones=False, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True, path_mode='COPY', embed_textures=True)
    print("prop", name, os.path.getsize(f"{GLB}/{name}.glb") // 1024, "KB")

def metal(c=(0.35, 0.37, 0.4), r=.35): return mat("Metal", c, r, .85)
def black(): return mat("Black", (0.02, 0.02, 0.025), .4, .2)
def glow(c, s=6): return mat("Glow", c, .2, emit=c, strength=s)

# ----------------------------------------------------------------------------------------------------------------
def table():
    r = new("Table"); cloth = tmat("Cloth", "cloth.png", .9, tile=(3, 3)); wood = tmat("Wood", "wood.png", .4); m = metal()
    cyl("Base", (0, 0, .03), .42, .06, m, 32, sub=1, bevel=.01); cyl("Stem", (0, 0, .48), .07, .9, m, 24)
    cyl("Top", (0, 0, .95), .98, .06, wood, 48, bevel=.015)
    sk = cyl("Skirt", (0, 0, .78), 1.02, .36, cloth, 48, sub=0)   # tablecloth hanging over the edge
    for i in range(24):   # drape folds
        a = i / 24 * math.tau; sphere(f"Fold{i}", (math.cos(a) * 1.0, math.sin(a) * 1.0, .74), .5, cloth, None, 12, 8, 0, (.07, .07, .2))
    for k, (x, y) in enumerate(((.35, .3), (-.4, -.2))):   # party hats
        cone(f"Hat{k}", (x, y, 1.14), .1, .005, .26, mat(f"Hat{k}", (.9, .2, .5) if k else (.2, .6, .9), .5), None, 20)
        sphere(f"Pom{k}", (x, y, 1.28), .018, mat("Pom", (1, 1, 1), .8), None, 10, 6)
    cyl("Plate", (-.05, .45, .99), .2, .02, mat("Plate", (.95, .95, .92), .15), 28); cyl("Cake", (-.05, .45, 1.04), .13, .08, mat("Cake", (.95, .75, .8), .6), 24); sphere("Cherry", (-.05, .45, 1.1), .025, mat("Cherry", (.8, .05, .1), .2), None, 12, 8)
    cyl("Cup", (.45, -.35, 1.02), .05, .12, mat("Cup", (.9, .9, 1), .1), 16); cyl("Napkins", (0, 0, 1.0), .06, .07, m, 16)
    export("table", r)

def chair():
    r = new("Chair"); wood = tmat("Wood", "wood.png", .4); red = mat("Cushion", (.45, .06, .08), .6)
    box("Seat", (0, 0, .46), (.5, .5, .06), wood, None, .015, 1); box("Cushion", (0, 0, .52), (.44, .44, .08), red, None, .03, 2)
    for x in (-.21, .21):
        for y in (-.21, .21): limb(f"Leg{x}{y}", (x, y, 0), (x, y, .44), .022, .018, wood, rings=3, seg=12)
    box("BackTop", (0, .23, .98), (.5, .05, .08), wood, None, .015, 1)
    for i in range(4): box(f"Slat{i}", (-.18 + i * .12, .23, .74), (.05, .03, .42), wood, None, .008, 1)
    for x in (-.23, .23): limb(f"Post{x}", (x, .23, .46), (x, .23, .98), .022, .02, wood, rings=3, seg=12)
    export("chair", r)

def stage():
    r = new("Stage"); wood = tmat("Wood", "wood.png", .35, tile=(3, 2)); trim = mat("Trim", (.45, .06, .08), .5); back = tmat("Backdrop", "backdrop.png", .8)
    box("Platform", (0, 0, .25), (6.2, 4.4, .5), wood, None, .02, 1); box("TrimFront", (0, -2.2, .4), (6.3, .08, .24), trim, None, .02, 1)
    for i in range(3): box(f"Step{i}", (0, -2.5 - i * .0, .12 + i * 0), (1.6 - i * .3, .35, .08 + .0), wood, None, .01, 1).location = (0, -2.4 - (2 - i) * .3, .1 + i * .13)
    box("Backdrop", (0, 2.1, 1.9), (6.2, .12, 3.2), back, None, .01, 0); box("WingL", (-3.0, 1.2, 1.7), (.25, 1.8, 3.2), trim, None, .02, 1); box("WingR", (3.0, 1.2, 1.7), (.25, 1.8, 3.2), trim, None, .02, 1)
    bulb = glow((1, .75, .35), 8)
    for i in range(14): sphere(f"Bulb{i}", (-3.0 + i * 6.0 / 13, -2.28, .56), .035, bulb, None, 12, 8)
    box("Valance", (0, -1.9, 3.35), (6.2, .1, .34), trim, None, .02, 1)
    for i in range(20): cone(f"Tassel{i}", (-3.0 + i * 6.0 / 19, -1.9, 3.12), .04, .004, .14, mat("Gold", (.9, .7, .2), .3, .9), None, 8, (math.pi, 0, 0))
    sign = tmat("Sign", "sign.png", .4, emit=.6); box("SignBoard", (0, 2.0, 3.7), (2.4, .1, .6), sign, None, .01, 0).rotation_euler = (math.radians(8), 0, 0)
    export("stage", r)

def curtain():
    """Stage curtain: 9 + 9 deep-pleated velvet slats (separate nodes SlatL#/SlatR# so the game can slide and bulge them), valance with tassels, rod and rings."""
    r = new("Curtain")
    from build_map import pbr
    vel = pbr("Velvet", "velour_velvet", 1.1, tint=(0.32, 0.012, 0.03), px=1024)
    gold = mat("Gold", (.85, .62, .2), .3, .9); rope = mat("Rope", (.85, .7, .35), .6)
    n = 9; w = 6.0 / (2 * n); rng = random.Random(4)
    for side, nm in ((-1, "L"), (1, "R")):
        for i in range(n):
            bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap"); bmesh.ops.create_grid(bm, x_segments=18, y_segments=64, size=.5, calc_uvs=True)
            ph = rng.random() * 6.28; amp0 = .016 + rng.random() * .006; sag = rng.random() * .05
            for v in bm.verts:
                x, y = v.co.x, v.co.y + .5                                       # x in -.5..5, y in 0..1 (top to bottom reversed below)
                t = 1.0 - y                                                      # 0 at the rod, 1 at the hem
                amp = amp0 + (.062 - amp0) * t ** 1.4                            # pleats deepen toward the hem like hanging cloth
                fold = math.sin((x * 2.0 * 2 * math.pi) + ph) * amp + math.sin((x * 2.0 * 4 * math.pi) + ph * 1.7) * amp * .22
                lowf = math.sin(y * 5 + ph) * .012 * t
                v.co.z = fold + lowf + sag * t * x                               # depth (becomes -Y front)
                v.co.y = -(t) * 3.1                                              # hang down from 0 to -3.1
                v.co.x = x * w * 1.28
                if t > .93: v.co.y -= (math.sin(x * 12 + ph) * .5 + .5) * .06 * (t - .93) / .07   # scalloped hem
            o = mesh_obj(f"Slat{nm}{i}", bm); o.rotation_euler = (math.pi / 2, 0, 0); o.location = (side * (i + .5) * w, 0.0, 3.32)
            kit._finish(o, vel, None, True, 0)
    cyl("Rod", (0, 0, 3.4), .028, 6.5, gold, 20, (0, math.pi / 2, 0))
    for s_ in (-1, 1): sphere(f"Finial{s_}", (s_ * 3.28, 0, 3.4), .06, gold, None, 18, 12)
    for k in range(18):   # rings on the rod
        x = -2.85 + k * (5.7 / 17)
        bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=False, radius=.05, segments=20)
        # tiny torus via solidify
        o = mesh_obj(f"Ring{k}", bm); o.rotation_euler = (0, math.pi / 2, 0); o.location = (x, 0, 3.4)
        md = o.modifiers.new("w", 'WIREFRAME'); md.thickness = .012; kit._finish(o, gold, None, True, 0)
    # scalloped valance: a swag between each pair of rings, trimmed with a fringe
    cloth = vel
    for sw in range(6):
        x0 = -3.0 + sw; bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap"); bmesh.ops.create_grid(bm, x_segments=20, y_segments=8, size=.5, calc_uvs=True)
        for v in bm.verts:
            u = v.co.x + .5; vv = v.co.y + .5
            v.co.x = x0 + u * 1.0; sagc = math.sin(u * math.pi) * .26; v.co.z = 3.34 - vv * (.26 + sagc * .7) - 0.0
            v.co.y = -.06 - (1 - vv) * .06 - math.sin(u * math.pi) * .04 * (1 - vv)
        o = mesh_obj(f"Swag{sw}", bm); kit._finish(o, cloth, None, True, 0)
        for k in range(14):
            u = k / 13; zz = 3.34 - (.26 + math.sin(u * math.pi) * .26 * .7)
            cone(f"Fringe{sw}_{k}", (x0 + u, -.08, zz - .05), .012, .004, .1, rope, None, 8, (math.pi, 0, 0))
        tz = 3.34 - (.26 + .26 * .7) - .05
        cone(f"Tassel{sw}", (x0 + .5, -.1, tz - .04), .035, .008, .22, rope, None, 10, (math.pi, 0, 0)); sphere(f"TasselBall{sw}", (x0 + .5, -.1, tz + .04), .035, rope, None, 12, 8)
    export("curtain", r)

def poster(who):
    r = new("Poster_" + who); frame = mat("Frame", (.2, .12, .06), .4); img = tmat("Art", f"poster_{who}.png", .4)
    box("Frame", (0, 0, 0), (.62, .05, .88), frame, None, .012, 1); bm = bmesh.new(); bm.loops.layers.uv.new("UVMap"); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=.5, calc_uvs=True)
    o = mesh_obj("Art", bm); o.rotation_euler = (math.pi / 2, 0, 0); o.scale = (.54, .8, 1); o.location = (0, -.03, 0); kit._finish(o, img, None, True)
    export("poster_" + who, r)

def arcade():
    r = new("Arcade"); body = mat("Cab", (.08, .05, .14), .35); neon = glow((.9, .2, 1), 4)
    box("Body", (0, 0, .85), (.8, .8, 1.7), body, None, .02, 1); box("Top", (0, .05, 1.78), (.82, .7, .12), body, None, .02, 1)
    box("Marquee", (0, -.36, 1.74), (.7, .06, .22), tmat("Marquee", "marquee.png", .3, emit=2.5), None, .01, 0)
    sc = tmat("Screen", "arcade_screen.png", .2, emit=2.0); box("Screen", (0, -.37, 1.25), (.6, .04, .5), sc, None, .01, 0).rotation_euler = (math.radians(-8), 0, 0)
    box("Panel", (0, -.42, .93), (.74, .38, .08), black(), None, .02, 1).rotation_euler = (math.radians(-12), 0, 0)
    limb("Stick", (-.15, -.5, .94), (-.15, -.52, 1.04), .012, .012, metal(), rings=2, seg=10); sphere("Ball", (-.15, -.52, 1.07), .03, mat("Red", (.8, .05, .05), .2), None, 14, 10)
    for i, c in enumerate(((.9, .2, .2), (.2, .8, .3), (.2, .5, .95))): cyl(f"Btn{i}", (.05 + i * .09, -.5, .955), .028, .02, mat(f"B{i}", c, .2), 14, (math.radians(-12), 0, 0))
    box("CoinDoor", (0, -.41, .5), (.22, .03, .3), metal(), None, .01, 0); box("Slot", (0, -.43, .55), (.03, .01, .08), glow((1, .8, .2), 5), None, 0, 0)
    for s in (-1, 1): box(f"Strip{s}", (s * .4, -.1, .85), (.02, .7, 1.5), neon, None, .005, 0)
    export("arcade", r)

def vent():
    r = new("Vent"); duct = mat("Duct", (.12, .12, .14), .5, .7); frame = metal((.5, .52, .55), .3)
    box("Frame", (0, 0, 0), (1.1, .08, .8), frame, None, .02, 1); box("Inside", (0, .12, 0), (.95, .3, .65), black(), None, .0, 0); box("DuctBack", (0, .5, 0), (.9, 1.2, .6), duct, None, .01, 0)
    piv = empty("VentGrate", (0, -.07, .38), r)
    bpy.context.view_layer.update()
    for i in range(7): part(box(f"Bar{i}", (0, -.07, .33 - i * .105), (.96, .03, .045), frame, None, .01, 1), piv)
    for x in (-.46, .46): part(box(f"Rail{x}", (x, -.07, 0), (.04, .035, .78), frame, None, .008, 1), piv)
    part(box("GrateHandle", (0, -.1, -.25), (.2, .03, .03), metal(), None, .008, 1), piv)
    for x in (-.5, .5):
        for z in (-.34, .34): cyl(f"Screw{x}{z}", (x, -.05, z), .018, .02, metal(), 10, (math.pi / 2, 0, 0))
    export("vent", r)

def desk():
    r = new("Desk"); wood = tmat("Wood", "wood.png", .35); m = metal(); scr = glow((.2, 1, .6), 3)
    box("Top", (0, 0, .75), (1.8, .8, .06), wood, None, .015, 1)
    for x in (-.8, .8): box(f"Side{x}", (x, 0, .38), (.08, .74, .72), wood, None, .012, 1)
    box("Back", (0, .36, .4), (1.6, .04, .6), wood, None, .01, 0)
    for i in range(3): box(f"Drawer{i}", (.5, -.37, .64 - i * .2), (.55, .03, .17), tmat("W2", "wood.png", .4), None, .01, 1); cyl(f"Knob{i}", (.5, -.4, .64 - i * .2), .018, .03, m, 12, (math.pi / 2, 0, 0))
    # CRT monitor
    box("MonBody", (0, .15, 1.0), (.6, .5, .45), mat("Beige", (.7, .68, .6), .5), None, .03, 2); box("Bezel", (0, -.1, 1.0), (.56, .03, .42), mat("Bz", (.55, .53, .46), .5), None, .02, 1)
    box("Screen", (0, -.12, 1.0), (.46, .02, .33), scr, None, .01, 0); box("Stand", (0, .15, .8), (.3, .26, .06), mat("Beige", (.7, .68, .6), .5), None, .01, 1)
    box("Keyboard", (0, -.2, .8), (.5, .17, .035), mat("Kb", (.6, .58, .52), .5), None, .01, 1)
    for i in range(3):
        for j in range(10): box(f"Key{i}{j}", (-.21 + j * .047, -.24 + i * .045, .825), (.036, .036, .014), mat("K", (.85, .83, .78), .5), None, .004, 0)
    # phone with a separate handset
    box("PhoneBase", (.65, -.12, .8), (.28, .24, .07), mat("Ph", (.08, .08, .35), .3), None, .02, 2)
    hs = empty("Handset", (.65, -.12, .87), r); bpy.context.view_layer.update()
    part(limb("HandsetBar", (.52, -.12, .87), (.78, -.12, .87), .026, .026, mat("Ph", (.08, .08, .35), .3), rings=3, seg=14), hs)
    for x in (.52, .78): part(sphere(f"Cup{x}", (x, -.12, .87), .5, mat("Ph", (.08, .08, .35), .3), None, 16, 10, 1, (.045, .04, .04)), hs)
    tube("Cord", [V((.65, -.2, .8)), V((.7, -.28, .78)), V((.55, -.32, .78)), V((.5, -.25, .8))], .006, black(), 8)
    # lamp, mug, papers, battery
    box("LampBase", (-.65, .1, .79), (.18, .18, .03), m, None, .01, 1); limb("Arm1", (-.65, .1, .8), (-.55, .0, 1.05), .012, .012, m, rings=2, seg=10); limb("Arm2", (-.55, .0, 1.05), (-.7, -.1, 1.15), .012, .012, m, rings=2, seg=10)
    cone("Shade", (-.72, -.12, 1.12), .09, .03, .12, mat("Shade", (.1, .3, .15), .4, .5), None, 18, (math.radians(25), 0, 0)); sphere("Bulb", (-.72, -.12, 1.08), .028, glow((1, .85, .5), 12), None, 10, 8)
    cyl("Mug", (-.35, -.2, .84), .045, .1, mat("Mug", (.9, .9, .85), .3), 18); box("Papers", (-.2, -.1, .785), (.22, .3, .012), mat("Paper", (.9, .88, .8), .8), None, 0, 0).rotation_euler = (0, 0, .2)
    cyl("Battery", (.2, -.28, .83), .02, .06, glow((.3, 1, .4), 4), 12)
    export("desk", r)

def door_steel():
    r = new("OfficeDoor"); haz = tmat("Hazard", "hazard.png", .5, tile=(4, 1)); m = metal((.3, .32, .36), .4)
    for s in (-1, 1): box(f"Jamb{s}", (s * 2.05, 0, 1.6), (.2, .35, 3.2), m, None, .02, 1)
    box("Head", (0, 0, 3.25), (4.3, .35, .3), m, None, .02, 1); box("HazardHead", (0, -.19, 3.25), (4.3, .02, .26), haz, None, 0, 0)
    pan = empty("DoorPanel", (0, 0, 0), r); bpy.context.view_layer.update()
    part(box("Panel", (0, 0, 1.55), (3.9, .18, 3.0), mat("Steel", (.33, .35, .4), .35, .9), None, .02, 1), pan)
    part(box("Stripe", (0, -.1, .3), (3.8, .02, .5), haz, None, 0, 0), pan); part(box("Window", (0, -.1, 2.4), (.9, .02, .24), glow((.5, .7, 1), 1.5), None, .01, 0), pan)
    for i in range(3): part(box(f"Rib{i}", (0, -.1, .95 + i * .45), (3.7, .02, .06), m, None, .005, 0), pan)
    for x in (-1.8, 1.8):
        for z in (.2, 2.9): part(sphere(f"Rivet{x}{z}", (x, -.11, z), .022, m, None, 8, 6), pan)
    box("ButtonPanel", (2.35, -.2, 1.3), (.3, .1, .5), black(), None, .02, 1); cyl("Red", (2.35, -.27, 1.45), .05, .03, glow((1, .1, .1), 5), 14, (math.pi / 2, 0, 0)); cyl("Green", (2.35, -.27, 1.25), .05, .03, glow((.1, 1, .2), 5), 14, (math.pi / 2, 0, 0))
    export("door_steel", r)

def generator():
    r = new("Generator"); body = mat("GenBody", (.12, .22, .14), .4, .5); m = metal(); haz = tmat("Hazard", "hazard.png", .5, tile=(6, 1))
    box("Base", (0, 0, .15), (2.8, 1.3, .3), m, None, .02, 1); box("Block", (0, 0, .75), (2.2, 1.0, .9), body, None, .04, 2)
    for i in range(9): box(f"Fin{i}", (-.9 + i * .225, -.52, .75), (.05, .05, .8), m, None, .01, 0)
    cyl("Tank", (.0, .1, 1.55), .42, 1.7, body, 32, (0, math.pi / 2, 0)); 
    for x in (-.6, 0, .6): cyl(f"Band{x}", (x, .1, 1.55), .435, .08, m, 32, (0, math.pi / 2, 0))
    cyl("Exhaust", (-.9, .3, 2.0), .09, 1.1, m, 18); cone("ExhaustCap", (-.9, .3, 2.6), .12, .09, .1, m, None, 18)
    tube("Pipe", [V((.4, .55, 1.0)), V((.4, .55, 1.6)), V((-.3, .55, 1.9))], .05, mat("Cu", (.7, .4, .2), .3, .9), 14)
    box("Panel", (.7, -.52, 1.0), (.7, .08, .6), black(), None, .02, 1)
    for i in range(2): cyl(f"Gauge{i}", (.55 + i * .3, -.58, 1.17), .1, .03, mat("Dial", (.9, .9, .85), .2), 24, (math.pi / 2, 0, 0)); limb(f"Needle{i}", (.55 + i * .3, -.6, 1.17), (.55 + i * .3 + .05 * (i * 2 - 1), -.6, 1.22), .006, .002, mat("Nd", (.9, .1, .1), .3), rings=2, seg=6)
    box("Screen", (.7, -.58, .9), (.5, .03, .18), glow((.2, 1, .5), 3), None, .01, 0)
    for i in range(3): limb(f"Lever{i}", (.5 + i * .2, -.57, .75), (.5 + i * .2, -.62, .88), .012, .012, mat("Lv", (.8, .1, .1), .3), rings=2, seg=8)
    box("HazardBand", (0, -.66, .35), (2.6, .02, .12), haz, None, 0, 0)
    export("generator", r)

def breaker():
    r = new("BreakerPanel"); m = metal((.4, .42, .46), .35)
    box("Box", (0, 0, 0), (.9, .22, 1.3), m, None, .02, 1); box("Inner", (0, -.1, 0), (.78, .05, 1.16), black(), None, .01, 0)
    for i in range(8):
        for j in range(2): box(f"Sw{i}{j}", (-.27 + j * .54, -.14, .45 - i * .12), (.12, .03, .07), mat("Sw", (.75, .75, .7), .3), None, .005, 0)
    for i in range(7): tube(f"Wire{i}", [V((-.3, -.12, .5 - i * .14)), V((-.1, -.12, .45 - i * .14)), V((.1, -.12, .52 - i * .14))], .007, mat("Wr", (.8 if i % 2 else .1, .1, .1), .5), 6)
    box("Slot", (0, -.14, 0), (.1, .03, .5), mat("Slot", (.05, .05, .05), .5), None, .005, 0)
    lv = empty("Lever", (0, -.16, .2), r); bpy.context.view_layer.update()
    part(limb("LeverRod", (0, -.16, .2), (0, -.2, .45), .02, .02, mat("Red", (.85, .05, .05), .3), rings=3, seg=12), lv); part(sphere("LeverKnob", (0, -.2, .47), .045, mat("Red", (.85, .05, .05), .3), None, 14, 10), lv)
    pd = empty("PanelDoor", (-.45, -.13, 0), r); bpy.context.view_layer.update(); part(box("DoorSlab", (-.0, -.17, 0), (.86, .03, 1.24), m, None, .02, 1), pd)
    part(box("Warn", (.0, -.19, .45), (.36, .01, .2), tmat("Hazard", "hazard.png", .5), None, 0, 0), pd)
    export("breaker", r)

def locker():
    r = new("Locker"); m = mat("LockerBlue", (.12, .2, .28), .4, .6); dark = black()
    box("Body", (0, 0, 1.1), (1.0, .85, 2.2), m, None, .02, 1); box("Inside", (0, -.1, 1.1), (.88, .7, 2.05), dark, None, 0, 0)
    d = empty("LockerDoor", (-.5, -.43, 0), r); bpy.context.view_layer.update()
    part(box("Slab", (.48, -.45, 1.1), (.94, .05, 2.12), m, None, .02, 1), d)
    for i in range(7): part(box(f"Slit{i}", (.48, -.49, 1.7 - i * .06), (.5, .01, .02), dark, None, 0, 0), d)
    part(box("Handle", (.8, -.5, 1.1), (.04, .05, .2), metal(), None, .01, 1), d); part(box("Plate", (.48, -.49, 1.9), (.18, .01, .1), mat("Plate", (.85, .8, .3), .3, .7), None, 0, 0), d)
    export("locker", r)

def shelf():
    r = new("Shelf"); wood = tmat("Wood", "wood.png", .5); m = metal()
    for x in (-.55, .55):
        for y in (-.2, .2): limb(f"Post{x}{y}", (x, y, 0), (x, y, 2.1), .025, .025, m, rings=2, seg=10)
    cb = mat("Cardboard", (.55, .4, .25), .8)
    for i in range(4):
        box(f"Board{i}", (0, 0, .25 + i * .6), (1.2, .5, .04), wood, None, .01, 1)
        for k in range(3): box(f"Box{i}{k}", (-.38 + k * .38, 0, .25 + i * .6 + .13), (.3 + .04 * (k % 2), .32, .22 + .05 * (i % 2)), cb, None, .01, 1)
        cyl(f"Can{i}", (.5, .0, .25 + i * .6 + .1), .05, .16, mat("Can", (.8, .2, .2), .3, .6), 14)
    export("shelf", r)

def pendant():
    r = new("Pendant"); m = mat("Shade", (.5, .1, .1), .4, .5)
    limb("Cord", (0, 0, 0), (0, 0, -.8), .008, .008, black(), rings=2, seg=8); cone("Shade", (0, 0, -.95), .26, .05, .24, m, None, 24); sphere("Bulb", (0, 0, -1.02), .06, glow((1, .8, .5), 14), None, 14, 10)
    cyl("Cap", (0, 0, -.02), .05, .04, metal(), 12)
    export("pendant", r)

def balloons():
    r = new("Balloons"); cols = [(.9, .15, .2), (.2, .5, .95), (.95, .8, .15), (.2, .8, .4), (.8, .3, .85)]
    for i, c in enumerate(cols):
        x, y, z = (i - 2) * .16, ((i * 7) % 3 - 1) * .1, 1.9 + (i % 3) * .14; m = mat(f"Bal{i}", c, .15, coat=1.0)
        sphere(f"B{i}", (x, y, z), .5, m, None, 28, 18, 1, (.13, .13, .16)); cone(f"Knot{i}", (x, y, z - .17), .02, .005, .04, m, None, 8, (math.pi, 0, 0))
        tube(f"Str{i}", [V((x, y, z - .19)), V((x * .6, y * .6, z * .5)), V((0, 0, .02))], .0035, mat("String", (.9, .9, .9), .5), 6)
    cyl("Weight", (0, 0, .03), .07, .06, mat("Wt", (.3, .3, .35), .4, .6), 14)
    export("balloons", r)

def bunting():
    r = new("Bunting"); cols = [(.9, .15, .2), (.2, .5, .95), (.95, .8, .15), (.2, .8, .4), (.8, .3, .85)]
    pts = [V((-1.5 + i * 3 / 24, 0, -math.sin(i / 24 * math.pi) * .2)) for i in range(25)]; tube("Line", pts, .006, black(), 6)
    for i in range(24):
        p = pts[i] + V((3 / 48, 0, 0)); bm = bmesh.new(); a = bm.verts.new((p.x - .06, 0, p.z)); b = bm.verts.new((p.x + .06, 0, p.z)); c = bm.verts.new((p.x, 0, p.z - .17)); bm.faces.new((a, b, c))
        o = mesh_obj(f"Flag{i}", bm); kit._finish(o, mat(f"F{i}", cols[i % 5], .6), None, False)
    export("bunting", r)

def exit_door():
    r = new("ExitDoor"); wood = tmat("Wood", "wood.png", .4); m = metal()
    box("FrameT", (0, 0, 2.55), (2.2, .2, .15), wood, None, .015, 1)
    for s in (-1, 1): box(f"FrameS{s}", (s * 1.07, 0, 1.25), (.15, .2, 2.5), wood, None, .015, 1)
    for s in (-1, 1): box(f"Leaf{s}", (s * .5, -.02, 1.22), (.98, .08, 2.4), wood, None, .02, 1); box(f"Glass{s}", (s * .5, -.07, 1.7), (.6, .01, .8), glow((.5, .6, .8), .8), None, .01, 0)
    box("PanicBar", (0, -.1, 1.05), (1.7, .05, .07), m, None, .015, 1); box("ExitSign", (0, -.05, 2.8), (.9, .06, .34), tmat("Exit", "exit.png", .3, emit=3), None, .01, 0)
    export("exit_door", r)

def wall_panel():
    r = new("WallPanel"); wp = tmat("Wallpaper", "wallpaper.png", .85, tile=(3, 3)); wood = tmat("Wood", "wood.png", .4, tile=(2, 1))
    box("Upper", (0, 0, 2.35), (3.0, .16, 2.1), wp, None, 0, 0); box("Wainscot", (0, -.02, .65), (3.0, .2, 1.3), wood, None, .01, 0)
    box("Chair", (0, -.12, 1.32), (3.0, .06, .06), wood, None, .01, 1); box("Base", (0, -.1, .08), (3.0, .08, .16), wood, None, .01, 1); box("Crown", (0, -.08, 3.36), (3.0, .12, .1), wood, None, .01, 1)
    export("wall_panel", r)

def prize_box():
    r = new("PrizeBox"); b = mat("Box", (.08, .06, .1), .35, .1); rb = mat("Ribbon", (.8, .1, .15), .35)
    box("Crate", (0, 0, 1.2), (1.8, 1.8, 2.4), b, None, .03, 2); box("RibbonA", (0, 0, 1.2), (.22, 1.86, 2.46), rb, None, .01, 1); box("RibbonB", (0, 0, 1.2), (1.86, .22, 2.46), rb, None, .01, 1)
    for s in (-1, 1): sphere(f"Bow{s}", (s * .22, 0, 2.52), .5, rb, None, 24, 14, 1, (.24, .1, .16), (0, 0, s * .5))
    sphere("BowK", (0, 0, 2.5), .06, rb, None, 14, 10)
    export("prize_box", r)

if __name__ == "__main__":
    os.makedirs(GLB, exist_ok=True)
    names = sys.argv[1:] or ["table", "chair", "stage", "curtain", "arcade", "vent", "desk", "door_steel", "generator", "breaker", "locker", "shelf", "pendant", "balloons", "bunting", "exit_door", "wall_panel", "prize_box"] + ["poster_" + w for w in ("zayed", "bubbles", "taffy", "sherbet", "golden")]
    for n in names:
        if n.startswith("poster_"): poster(n[7:])
        else: globals()[n]()
