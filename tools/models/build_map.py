"""
The diner's architecture as one modelled shell (walls with wainscot/rail/crown/baseboards, door frames, windows, beamed ceiling, real PBR floors).
Authored in Unity axes (x right, y up, z forward) and converted to Blender (x, -z, y), which exports back to the same axes.
Textures: Poly Haven CC0 (tools/models/tex_pbr, see docs/CREDITS.md). Run: python build_map.py
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import kit
from kit import *
V = Vector
HERE = os.path.dirname(os.path.abspath(__file__)); PBR = os.path.join(HERE, "tex_pbr")
OUT = os.environ.get("FNAZ_GLB", "/tmp/fnaz_glb"); FBX = os.path.abspath(os.path.join(HERE, "../../Assets/Resources/Models/Props")); PREV = os.path.abspath(os.path.join(HERE, "../../docs/previews"))
H = 3.4

def pbr(name, tex, size=1.5, rough_boost=0.0, tint=(1, 1, 1), px=1024):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    def img(fn, nc=False):
        p = os.path.join(PBR, tex, fn)
        if not os.path.exists(p): return None
        i = bpy.data.images.load(p); i.name = f"{name}_{fn}"
        if max(i.size) > px: i.scale(px, px)
        if nc: i.colorspace_settings.name = 'Non-Color'
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = i; return n
    d, nr, ro = img("diff.jpg"), img("nor.jpg", True), img("rough.jpg", True)
    if d is not None:
        if tint != (1, 1, 1):
            mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1.0; mx.inputs[7].default_value = (*tint, 1)
            nt.links.new(d.outputs["Color"], mx.inputs[6]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
        else: nt.links.new(d.outputs["Color"], b.inputs["Base Color"])
    if nr is not None:
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 1.0; nt.links.new(nr.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if ro is not None: nt.links.new(ro.outputs["Color"], b.inputs["Roughness"])
    m["uvsize"] = size; return m

class MB:
    """Mesh builder in Unity axes with world-space UVs (1 UV unit = `size` metres per material)."""
    def __init__(self, name): self.name = name; self.bm = bmesh.new(); self.uv = self.bm.loops.layers.uv.new("UVMap"); self.mats = []
    def mi(self, m):
        if m not in self.mats: self.mats.append(m)
        return self.mats.index(m)
    @staticmethod
    def cv(p): return (p[0], -p[2], p[1])
    def quad(self, pts, m):
        p = [V(x) for x in pts]; n = (p[1] - p[0]).cross(p[2] - p[0]).normalized(); size = m["uvsize"]
        ax = (0, 1) if abs(n.z) > .7 else ((2, 1) if abs(n.x) > .7 else (0, 2))
        vs = [self.bm.verts.new(self.cv(q)) for q in p]
        try: f = self.bm.faces.new(vs)
        except ValueError: return
        f.material_index = self.mi(m); f.smooth = False
        for loop, q in zip(f.loops, p): loop[self.uv].uv = (q[ax[0]] / size, q[ax[1]] / size)
    def box(self, x0, x1, y0, y1, z0, z1, m, faces="all", mm=None):
        mm = mm or {}
        def mat(k): return mm.get(k, m)
        P = lambda x, y, z: (x, y, z)
        if faces == "all" or "py" in faces: self.quad([P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0)], mat("py"))
        if faces == "all" or "ny" in faces: self.quad([P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)], mat("ny"))
        if faces == "all" or "px" in faces: self.quad([P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)], mat("px"))
        if faces == "all" or "nx" in faces: self.quad([P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), P(x0, y0, z0)], mat("nx"))
        if faces == "all" or "pz" in faces: self.quad([P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1)], mat("pz"))
        if faces == "all" or "nz" in faces: self.quad([P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0)], mat("nz"))
    def build(self):
        me = bpy.data.meshes.new(self.name); self.bm.to_mesh(me); self.bm.free()
        for m in self.mats: me.materials.append(m)
        o = bpy.data.objects.new(self.name, me); bpy.context.scene.collection.objects.link(o); return o

def wall_decor(mb, mats, a, b, n, gaps=(), skip_top=False):
    """Decorates one wall face. a->b runs along the wall, n is the unit normal pointing into the room, gaps are (t0,t1) doorway spans in metres from a."""
    a = V(a); b = V(b); n = V(n); d = (b - a); L = d.length; d = d.normalized()
    def P(s, y, off=0.0): return a + d * s + V((0, y, 0)) + n * off
    spans = []; cur = 0.0
    for g0, g1 in sorted(gaps): 
        if g0 > cur: spans.append((cur, g0, False))
        spans.append((g0, g1, True)); cur = g1
    if cur < L: spans.append((cur, L, False))
    def slab(s0, s1, y0, y1, o0, o1, m, **kw):
        # axis-aligned box along the wall from s0..s1, between offsets o0..o1 out of the wall, y0..y1
        pa, pb = P(s0, y0, o0), P(s1, y1, o1)
        mb.box(min(pa.x, pb.x), max(pa.x, pb.x), min(pa.y, pb.y), max(pa.y, pb.y), min(pa.z, pb.z), max(pa.z, pb.z), m, **kw)
    for s0, s1, door in spans:
        top0 = 2.55 if door else 0.0
        if not door:
            slab(s0, s1, 0.14, 1.18, 0.0, 0.05, mats["wood"])                                    # wainscot base board
            k = max(1, int((s1 - s0) / 0.9)); w = (s1 - s0) / k                                  # raised panels
            for i in range(k):
                slab(s0 + i * w + 0.12, s0 + (i + 1) * w - 0.12, 0.30, 1.02, 0.05, 0.085, mats["wood2"])
            slab(s0, s1, 0.0, 0.16, 0.0, 0.09, mats["wood2"])                                    # baseboard
            slab(s0, s1, 1.18, 1.27, 0.0, 0.10, mats["wood2"])                                   # chair rail
        y0 = 1.27 if not door else top0
        pts = [P(s0, y0, 0.01), P(s0, 3.28, 0.01), P(s1, 3.28, 0.01), P(s1, y0, 0.01)]           # wallpaper (faces into the room)
        mb.quad(pts if ((pts[1] - pts[0]).cross(pts[2] - pts[0])).dot(n) > 0 else pts[::-1], mats["paper"])
        slab(s0, s1, 3.22, H, 0.0, 0.11, mats["wood2"]); slab(s0, s1, 3.12, 3.22, 0.0, 0.06, mats["wood"])   # crown moulding in two steps
        if door:                                                                                 # door frame: two jambs and a header
            slab(s0 - 0.12, s0, 0.0, 2.6, 0.0, 0.12, mats["wood2"]); slab(s1, s1 + 0.12, 0.0, 2.6, 0.0, 0.12, mats["wood2"]); slab(s0 - 0.12, s1 + 0.12, 2.5, 2.62, 0.0, 0.12, mats["wood2"])

def window(mb, mats, center, axis_dir, n, width=1.5):
    c = V(center); d = V(axis_dir).normalized(); n = V(n); hw = width / 2
    def P(s, y, off=0.0): return c + d * s + V((0, y, 0)) + n * off
    def slab(s0, s1, y0, y1, o0, o1, m):
        pa, pb = P(s0, y0, o0), P(s1, y1, o1); mb.box(min(pa.x, pb.x), max(pa.x, pb.x), min(pa.y, pb.y), max(pa.y, pb.y), min(pa.z, pb.z), max(pa.z, pb.z), m)
    slab(-hw, hw, 1.05, 2.55, -0.02, 0.012, mats["night"])
    for s0, s1 in ((-hw - .09, -hw), (hw, hw + .09)): slab(s0, s1, 1.0, 2.6, 0.0, 0.14, mats["wood2"])
    slab(-hw - .09, hw + .09, 2.55, 2.64, 0.0, 0.14, mats["wood2"]); slab(-hw - .12, hw + .12, 0.94, 1.05, 0.0, 0.2, mats["wood2"])
    slab(-0.03, 0.03, 1.05, 2.55, 0.0, 0.1, mats["wood2"])
    for y in (1.55, 2.05): slab(-hw, hw, y - .025, y + .025, 0.0, 0.1, mats["wood2"])

def build():
    kit.reset()
    paper = pbr("Wallpaper", "decrepit_wallpaper", 1.6, tint=(0.8, 0.6, 0.6)); wood = pbr("Wainscot", "dark_paneled_wood", 1.4, tint=(0.75, 0.6, 0.55), px=512); wood2 = pbr("Trim", "wooden_panels", 1.4, tint=(0.55, 0.4, 0.33), px=512)
    tiles = pbr("TilesMain", "checkered_pavement_tiles", 2.4, tint=(0.8, 0.8, 0.85)); lino = pbr("Lino", "old_linoleum_flooring_01", 2.0, px=512); concrete = pbr("Plaster", "damaged_plaster", 2.0, px=512)
    metalp = pbr("MetalFloor", "metal_plate", 1.5, px=512); ceil = pbr("Ceiling", "ceiling_interior", 2.0, tint=(.7, .7, .7), px=512); stagew = pbr("StageWood", "wood_floor_deck", 1.6, px=512)
    night = mat("NightGlass", (0.015, 0.03, 0.08), .1, emit=(0.05, 0.1, 0.3), strength=0.6); night["uvsize"] = 1.0
    mats = dict(paper=paper, wood=wood, wood2=wood2, night=night)
    mb = MB("DinerShell")
    # --- floors and ceilings -------------------------------------------------------------------------------------------
    rooms = {"main": (-14, 14, -1.5, 17, tiles), "kitchen": (-24, -14, 2, 12, lino), "storage": (14, 24, 2, 12, concrete), "hall": (17, 21, -9, 2, metalp), "office": (-5, 5, -9, -1.5, lino)}
    for k, (x0, x1, z0, z1, fm) in rooms.items():
        mb.quad([(x0, 0.0, z0), (x0, 0.0, z1), (x1, 0.0, z1), (x1, 0.0, z0)], fm)
        mb.quad([(x0, H, z0), (x1, H, z0), (x1, H, z1), (x0, H, z1)], ceil)
    for z in (1.0, 6.6, 12.2): mb.box(-14, 14, 3.12, H, z, z + 0.32, wood2, mm={"ny": wood})          # beams across the dining room
    # --- walls: (a, b, inward normal, doorway gaps along a->b) --------------------------------------------------------------
    walls = [((-14, 0, 17), (14, 0, 17), (0, 0, -1), []),                                   # north (stage wall)
             ((-14, 0, -1.5), (-14, 0, 17), (1, 0, 0), [(8.5 - 0.0, 11.5)]),                  # west, kitchen door at z=7
             ((14, 0, 17), (14, 0, -1.5), (-1, 0, 0), [(8.5, 11.5)]),                         # east, storage door at z=7
             ((-14, 0, -1.5), (14, 0, -1.5), (0, 0, 1), [(12.0, 16.0)]),                      # south, office doorway x -2..2
             ((-24, 0, 2), (-24, 0, 12), (1, 0, 0), []), ((-24, 0, 12), (-14, 0, 12), (0, 0, -1), []), ((-14, 0, 2), (-24, 0, 2), (0, 0, 1), []),
             ((14, 0, 12), (24, 0, 12), (0, 0, -1), []), ((24, 0, 12), (24, 0, 2), (-1, 0, 0), []), ((24, 0, 2), (14, 0, 2), (0, 0, 1), [(3.5, 6.5)]),
             ((17, 0, 2), (17, 0, -9), (1, 0, 0), []), ((21, 0, -9), (21, 0, 2), (-1, 0, 0), []), ((17, 0, -9), (21, 0, -9), (0, 0, 1), []),
             ((-5, 0, -1.5), (-5, 0, -9), (1, 0, 0), []), ((5, 0, -9), (5, 0, -1.5), (-1, 0, 0), []), ((-5, 0, -9), (5, 0, -9), (0, 0, 1), []),
             ((-2, 0, -1.5), (2, 0, -1.5), (0, 0, -1), [])]
    # the south wall runs west->east so its gap offsets are measured from x=-14: office doorway is x in [-2,2] -> s in [12,16]
    for a, b, n, gaps in walls:
        wm = dict(mats)
        if abs(a[0]) > 14 and abs(b[0]) > 14 or (a[0] >= 14 or b[0] >= 14) and (a[2] < 2): wm = dict(mats, paper=concrete)   # back rooms: bare plaster above the wainscot
        wall_decor(mb, wm, a, b, n, gaps)
    # --- windows on the long walls (night outside) ------------------------------------------------------------------------------
    for z in (3.5, 13.5): window(mb, mats, (-13.99, 0, z), (0, 0, 1), (1, 0, 0)); window(mb, mats, (13.99, 0, z), (0, 0, 1), (-1, 0, 0))
    # --- stage floors (the platforms themselves are part of the stage prop) ---------------------------------------------------------
    o = mb.build()
    # emergency exit sign and a baseboard heater strip are placed by the game; export just the shell
    bpy.ops.object.select_all(action='SELECT')
    os.makedirs(OUT, exist_ok=True); os.makedirs(FBX, exist_ok=True)
    root = empty("DinerShellRoot", (0, 0, 0)); o.parent = root
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/diner_shell.glb", export_format='GLB', export_yup=True, use_selection=False, export_apply=True, export_image_format='JPEG', export_jpeg_quality=85, export_animations=False)
    bpy.ops.export_scene.fbx(filepath=f"{FBX}/diner_shell.fbx", use_selection=False, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, add_leaf_bones=False, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True, path_mode='COPY', embed_textures=True)
    print("shell", os.path.getsize(f"{OUT}/diner_shell.glb") // 1024, "KB;", len(o.data.polygons), "faces")
    return o

if __name__ == "__main__":
    o = build()
    if "--render" in sys.argv:
        sc = bpy.context.scene
        def light(n, loc, e, col, kind='POINT', size=1):
            L = bpy.data.lights.new(n, kind); L.energy = e; L.color = col
            ob = bpy.data.objects.new(n, L); ob.location = loc; sc.collection.objects.link(ob)
        for x in (-9, -3, 3, 9):
            for z in (2, 9, 15): light(f"b{x}{z}", (x, -z, 3.0), 700, (1, .72, .45))
        w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.01, .012, .03, 1); sc.world = w
        sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1600, 900
        cd = bpy.data.cameras.new("c"); cd.lens = 20; co = bpy.data.objects.new("c", cd); sc.collection.objects.link(co); sc.camera = co
        # camera in Blender coords: Unity (0,1.6,0.2) looking toward +Z (north wall) -> Blender (x,-z,y)
        co.location = (-6, -0.0, 1.7); co.rotation_euler = (Vector((2.5, -16.5, 1.6)) - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, "map_shell.png"); bpy.ops.render.render(write_still=True); print("render done")
