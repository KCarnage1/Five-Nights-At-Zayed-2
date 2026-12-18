"""Assembles the whole prop kit into one diner scene and renders it (a real look at the set dressing)."""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import kit, build_env as be
from kit import *
kit.reset(); kit.KEEP = True
before = set(); last = {}
def fake_export(name, root):
    bpy.context.view_layer.update()
    for o in list(bpy.data.objects):
        if o not in before and o.type == 'MESH' and o.parent is None: part(o, root)
    last['root'] = root
be.export = fake_export
def build(fn, *a):
    global before
    before = set(bpy.data.objects); fn(*a); return last['root']
def place(fn, x, y, z=0, rz=0, s=1.0, *a):
    r = build(fn, *a); r.location = (x, y, z); r.rotation_euler = (0, 0, math.radians(rz)); r.scale = (s, s, s); return r
FL = box("Floor", (0, 3, -.05), (22, 20, .1), be.tmat("Tiles", "tiles.png", .3, tile=(11, 10)), None, 0, 0)
for k in range(7): place(be.wall_panel, -9 + k * 3, 12.6, 0)
for k in range(6): r = place(be.wall_panel, -10.5, 11 - k * 3, 0, 90)
place(be.stage, 0, 10.2, 0); c = place(be.curtain, 0, 8.0, .5)
for x, who in ((-7, "zayed"), (-5.4, "bubbles"), (5.4, "taffy"), (7, "sherbet")): place(be.poster, x, 12.45, 1.7, 0, 1.0, who)
for i in range(3): place(be.arcade, 9 + i * .0, 7 - i * 1.4, 0, 90)
place(be.vent, -3.2, 12.45, 1.0); place(be.balloons, 4.6, 6.2); place(be.bunting, 0, 12.2, 3.0)
for x, y in ((-6, 3), (-1.5, 2), (3.5, 2.5)):
    place(be.table, x, y)
    for k in range(4): a = k * math.pi / 2; r = place(be.chair, x + math.sin(a) * 1.5, y + math.cos(a) * 1.5, 0, -math.degrees(a) + 180)
for x in (-5, 0, 5): place(be.pendant, x, 3, 3.3)
place(be.shelf, -9.6, 4, 0, 90); place(be.locker, -9.7, 7.5, 0, 90); place(be.prize_box, 9.2, 10.6, 0, 200)
sc = bpy.context.scene
def light(n, loc, e, col, kind='SPOT', tgt=(0, 6, 1.2), size=3, angle=70):
    L = bpy.data.lights.new(n, kind); L.energy = e; L.color = col
    if kind == 'SPOT': L.spot_size = math.radians(angle); L.spot_blend = .6
    if kind == 'AREA': L.size = size
    o = bpy.data.objects.new(n, L); o.location = loc; sc.collection.objects.link(o); o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
light("key", (0, -8, 7), 9000, (1, .75, .5)); light("stageL", (0, 6, 4), 6000, (1, .6, .4), 'SPOT', (0, 10, 1.5), angle=60); light("fill", (-8, 0, 3), 900, (.3, .4, 1), 'AREA', size=6)
for x in (-5, 0, 5): light(f"lamp{x}", (x, 3, 2.9), 350, (1, .7, .4), 'POINT')
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.01, .012, .03, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1; sc.world = w
sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1600, 900
cd = bpy.data.cameras.new("c"); cd.lens = 24; co = bpy.data.objects.new("c", cd); sc.collection.objects.link(co); sc.camera = co
co.location = (1.5, -7.5, 3.4); co.rotation_euler = (Vector((0.5, 8.5, 1.3)) - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = "/home/user/fnaz-diner-unity/docs/previews/set_dressing.png"; bpy.ops.render.render(write_still=True); print("set render done")
