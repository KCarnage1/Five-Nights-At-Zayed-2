"""Blender (bpy) modelling kit for the FNAZ cast. Run headless: python build_models.py
Characters face -Y in Blender (exports to +Z in Unity). Joints are empties with identity rotation so the C# rig can drive them."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

KEEP = False   # lineup scenes build several characters into one scene

def reset():
    if KEEP: return
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, color, rough=0.5, metal=0.0, emit=None, strength=0.0, coat=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if "Coat Weight" in b.inputs: b.inputs["Coat Weight"].default_value = coat
    if emit is not None:
        b.inputs["Emission Color"].default_value = (*emit, 1); b.inputs["Emission Strength"].default_value = strength
    return m

def _finish(o, m, parent, smooth=True, sub=0, bevel=0.0):
    if m is not None: o.data.materials.append(m)
    if parent is not None: o.parent = parent
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    if bevel > 0:
        md = o.modifiers.new("bevel", "BEVEL"); md.width = bevel; md.segments = 3; md.limit_method = 'ANGLE'
    if sub > 0:
        md = o.modifiers.new("sub", "SUBSURF"); md.levels = sub; md.render_levels = sub
    return o

def mesh_obj(name, bm):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def sphere(name, loc, r, m, parent=None, seg=40, rings=20, sub=0, scale=(1, 1, 1), rot=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
    o = mesh_obj(name, bm); o.location = loc; k = r if scale == (1, 1, 1) else r / 0.5   # with a scale tuple, r=.5 means 'scale = radii'
    o.scale = (k * scale[0], k * scale[1], k * scale[2]); o.rotation_euler = rot
    return _finish(o, m, parent, True, sub)

def box(name, loc, size, m, parent=None, bevel=0.02, sub=1, rot=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    o = mesh_obj(name, bm); o.location = loc; o.scale = size; o.rotation_euler = rot
    return _finish(o, m, parent, True, sub, bevel)

def cone(name, loc, r1, r2, depth, m, parent=None, seg=24, rot=(0, 0, 0), sub=0):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=depth)
    o = mesh_obj(name, bm); o.location = loc; o.rotation_euler = rot
    return _finish(o, m, parent, True, sub)

def limb(name, p0, p1, r0, r1, m, parent=None, rings=10, ridge=0.0, seg=28):
    """Tapered capsule from p0 to p1 with optional ridges (animatronic segments)."""
    p0 = Vector(p0); p1 = Vector(p1); d = p1 - p0; L = d.length
    bm = bmesh.new(); N = rings
    verts = []
    for i in range(N + 1):
        t = i / N; r = r0 + (r1 - r0) * t
        r *= 1.0 + ridge * (1 if i % 2 == 0 else -0.6) * math.sin(math.pi * t) if ridge else 1.0
        ring = [bm.verts.new((math.cos(2 * math.pi * k / seg) * r, math.sin(2 * math.pi * k / seg) * r, t * L)) for k in range(seg)]
        verts.append(ring)
    for i in range(N):
        for k in range(seg):
            bm.faces.new((verts[i][k], verts[i][(k + 1) % seg], verts[i + 1][(k + 1) % seg], verts[i + 1][k]))
    c0 = bm.verts.new((0, 0, -r0 * 0.6)); c1 = bm.verts.new((0, 0, L + r1 * 0.6))
    for k in range(seg):
        bm.faces.new((verts[0][(k + 1) % seg], verts[0][k], c0)); bm.faces.new((verts[N][k], verts[N][(k + 1) % seg], c1))
    o = mesh_obj(name, bm)
    z = Vector((0, 0, 1)); q = z.rotation_difference(d.normalized()); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = q; o.location = p0
    return _finish(o, m, parent, True, 1)

def empty(name, loc, parent=None):
    e = bpy.data.objects.new(name, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 0.05
    bpy.context.scene.collection.objects.link(e); e.location = loc
    if parent is not None:
        bpy.context.view_layer.update()   # parent's world matrix must be current or children accumulate offsets
        e.parent = parent; e.matrix_parent_inverse = parent.matrix_world.inverted()
    return e

def world(e):
    bpy.context.view_layer.update(); return e.matrix_world.translation.copy()

def part(o, joint):
    """Re-parent a mesh to a joint while keeping its world transform."""
    bpy.context.view_layer.update()
    mw = o.matrix_world.copy(); o.parent = joint; o.matrix_parent_inverse = joint.matrix_world.inverted(); o.matrix_world = mw

def bolt_ring(name, center, radius, count, m, parent, axis='z', size=0.012):
    for i in range(count):
        a = 2 * math.pi * i / count
        p = Vector(center) + (Vector((math.cos(a) * radius, math.sin(a) * radius, 0)) if axis == 'z' else Vector((0, math.cos(a) * radius, math.sin(a) * radius)))
        sphere(f"{name}{i}", p, size, m, parent, 10, 6)

def render_preview(path, objs_center=(0, 0, 1.2), cam=(3.6, -6.0, 1.9), res=(900, 1100), samples=24, bg=(0.02, 0.02, 0.03), lens=38):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.device = 'CPU'
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.film_transparent = False
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*bg, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.5; sc.world = w
    cd = bpy.data.cameras.new("c"); cd.lens = lens; co = bpy.data.objects.new("c", cd); sc.collection.objects.link(co); sc.camera = co
    co.location = cam; d = Vector(objs_center) - Vector(cam); co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    def light(n, loc, e, col, kind='AREA', size=3):
        L = bpy.data.lights.new(n, kind); L.energy = e; L.color = col
        if kind == 'AREA': L.size = size
        o = bpy.data.objects.new(n, L); o.location = loc; sc.collection.objects.link(o)
        o.rotation_euler = (Vector(objs_center) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    light("key", (3, -4, 5), 900, (1, 0.85, 0.65)); light("rim", (-4, 3, 3), 600, (0.4, 0.5, 1.0)); light("fill", (-3, -4, 1.5), 120, (1, 0.9, 0.9))
    floor = bpy.data.objects.new("floor", bpy.data.meshes.new("floor")); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=20); bm.to_mesh(floor.data); bm.free()
    floor.data.materials.append(mat("floor", (0.08, 0.06, 0.05), 0.35)); sc.collection.objects.link(floor)
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)

def export_fbx(path, root):
    bpy.ops.object.select_all(action='DESELECT')
    def sel(o):
        o.select_set(True)
        for c in o.children: sel(c)
    sel(root)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=True, add_leaf_bones=False, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True,
                             mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False)


def face_decal(name, png, loc, width, parent_joint, glow=0.55):
    """The cast's photo face as a plane on the front of the head (faces -Y). Lit enough to stay readable in the dark."""
    img = bpy.data.images.load(png); feather_face(img); ratio = img.size[1] / max(1, img.size[0])
    bm = bmesh.new(); bm.loops.layers.uv.new("UVMap"); bmesh.ops.create_grid(bm, x_segments=60, y_segments=60, size=0.5, calc_uvs=True)
    for v in bm.verts:   # square -> disc mapping (keeps every vertex, so the rim is a smooth circle instead of grid stair-steps)
        x, y = v.co.x * 2, v.co.y * 2; v.co.x = x * math.sqrt(1 - y * y / 2) * 0.5 * 0.82; v.co.y = y * math.sqrt(1 - x * x / 2) * 0.5 * 0.82
    o = mesh_obj(name, bm); o.scale = (width, width * ratio, 1); o.location = loc; o.rotation_euler = (math.pi / 2, 0, 0)
    m = bpy.data.materials.new(name + "Mat"); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = img
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tex.outputs["Color"], bs.inputs["Base Color"]); nt.links.new(tex.outputs["Color"], bs.inputs["Emission Color"])
    bs.inputs["Emission Strength"].default_value = glow; bs.inputs["Roughness"].default_value = 0.8
    nt.links.new(bs.outputs["BSDF"], out.inputs["Surface"])
    o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
    sk = bpy.data.objects.get("Skull")
    if sk is not None:   # wrap the photo onto the skull so it follows the curve instead of floating as a flat card
        bpy.context.view_layer.update()
        md = o.modifiers.new("wrap", 'SHRINKWRAP'); md.target = sk; md.wrap_method = 'PROJECT'; md.use_project_z = True; md.use_negative_direction = True; md.use_positive_direction = False; md.offset = 0.004
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="wrap")
    part(o, parent_joint); return o


def feather_face(img, inner=0.55):
    """Blends the photo's border into its own background colour with an oval falloff, so the face melts into the fur instead of showing a square."""
    import numpy as np
    w, h = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bg = px[2, 2, :3].copy()
    yy, xx = np.mgrid[0:h, 0:w]; r = np.sqrt(((xx + .5) / w * 2 - 1) ** 2 + ((yy + .5) / h * 2 - 1) ** 2)
    t = np.clip((r - inner) / (1.0 - inner), 0, 1)[..., None]; t = t * t * (3 - 2 * t)
    px[..., :3] = px[..., :3] * (1 - t) + bg * t; img.pixels = px.reshape(-1).tolist(); img.update()
    return bg

def grow_head(joint, center, k, drop=(), lift=0.0):
    """Scales every mesh on a head joint about `center` by k (mascot-sized head) and deletes the parts a photo face replaces."""
    bpy.context.view_layer.update()
    T = Matrix.Translation(Vector(center) + Vector((0, 0, lift))) @ Matrix.Scale(k, 4) @ Matrix.Translation(-Vector(center))
    for o in [o for o in bpy.data.objects if o.parent == joint and o.type == 'MESH']:
        if any(o.name.startswith(d) for d in drop): bpy.data.objects.remove(o, do_unlink=True); continue
        o.matrix_world = T @ o.matrix_world

def fur_detail(material_names, strength=0.012, scale=0.045, depth=2):
    """Adds clumpy relief to the fur/feather meshes (a Displace modifier after the subdivision), baked in when exporting."""
    tex = bpy.data.textures.new("furNoise", 'CLOUDS'); tex.noise_scale = scale; tex.noise_depth = depth
    n = 0
    for o in bpy.data.objects:
        if o.type != 'MESH' or "Face" in o.name or not o.data.materials: continue
        if o.data.materials[0] is None or o.data.materials[0].name not in material_names: continue
        md = o.modifiers.new("fur", 'DISPLACE'); md.texture = tex; md.strength = strength; md.mid_level = 0.5; md.direction = 'NORMAL'; n += 1
    return n
