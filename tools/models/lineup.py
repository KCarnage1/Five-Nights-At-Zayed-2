"""Renders the whole cast on a stage for the title screen / announcements. python lineup.py"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import kit, build_models as bm
from kit import *
PREV = bm.PREV; os.makedirs(PREV, exist_ok=True)
kit.reset(); kit.KEEP = True
SH = float(os.environ.get("SHIFT", "0")); OUTN = os.environ.get("OUTN", "lineup.png")
cast = [("camel", -3.4 + SH, 0.0), ("cat", -1.15 + SH, 0.2), ("goat", 1.15 + SH, 0.2), ("falcon", 3.6 + SH, -0.6)]
roots = []
for n, x, y in cast:
    j = getattr(bm, n)(); r = j['root']; r.location = (x, y, 0.35); r.rotation_euler = (0, 0, math.radians(-8 if x < 0 else 8)); roots.append(r)
# stage, back wall and curtains
sc = bpy.context.scene
stage = box("Stage", (SH, 0, 0.17), (16, 4.5, .35), mat("StageWood", (0.12, 0.07, 0.05), .35), None, .02, 1)
wall = box("Wall", (SH, 3.2, 2.2), (18, .2, 5), mat("Wall", (0.05, 0.06, 0.11), .9), None, .0, 0)
red = mat("Curtain", (0.45, 0.04, 0.07), .85)
for s in (-1, 1):
    for k in range(7): box(f"Cur{s}{k}", (0, 2.6, 2.3), (.55, .12, 4.8), red, None, .03, 1).location.x = SH + s * (4.6 + k * .45)
# lights: warm key, blue rim from behind, per-character spots
def light(n, loc, e, col, kind='SPOT', target=(0, 0, 1.4), size=2.0, blend=.5, angle=55):
    L = bpy.data.lights.new(n, kind); L.energy = e; L.color = col
    if kind == 'SPOT': L.spot_size = math.radians(angle); L.spot_blend = blend
    if kind == 'AREA': L.size = size
    o = bpy.data.objects.new(n, L); o.location = loc; sc.collection.objects.link(o)
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
for n, x, y in cast[:3]: light("spot" + n, (x * .6, -5, 6), 5200, (1, .68, .45), 'SPOT', (x, y, 1.5), angle=38)
light("falconRim", (3.6 + SH, 2.0, 3.0), 2500, (.4, .55, 1.0), 'SPOT', (3.6 + SH, -.6, 1.8), angle=45)
light("blueFill", (0, -6, 3), 400, (.25, .35, .9), 'AREA', size=8)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.01, 0.015, 0.04, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1; sc.world = w
sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = True
sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
cd = bpy.data.cameras.new("c"); cd.lens = 34; co = bpy.data.objects.new("c", cd); sc.collection.objects.link(co); sc.camera = co
CX = float(os.environ.get('CAMX', SH * 0.62)); CD = float(os.environ.get('CAMD', '8.2'))
co.location = (CX, -CD, 2.2); co.rotation_euler = (Vector((CX, 0, 1.7)) - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = os.path.join(PREV, OUTN); bpy.ops.render.render(write_still=True)
print("lineup done")
