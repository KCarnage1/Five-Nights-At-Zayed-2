"""Animates the Falcon (stalk -> sprint) toward the camera and renders frames for the trailer."""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import kit, build_models as bm
from kit import *
OUT = "/home/user/trailer/falcon"; N = int(os.environ.get("FRAMES", "72")); FPS = 24
j = bm.falcon(); sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = N
D = math.radians
def key(o, f): o.keyframe_insert("rotation_euler", frame=f); o.keyframe_insert("location", frame=f)
root = j['root']; hips0 = j['Hips'].location.copy()
phase = 0.0
for f in range(1, N + 1):
    t = (f - 1) / (N - 1); sprint = max(0.0, (t - .55) / .45)           # stalk for the first half, then he runs
    stride = 4.2 + (15 - 4.2) * sprint; phase += stride / FPS
    s, c = math.sin(phase), math.cos(phase)
    swing = 20 + 40 * sprint; knee = 42 + 38 * sprint; asw = 8 + 22 * sprint; raise_ = 18 + 40 * sprint; lean = 14 + 12 * sprint
    crouch = .12 * (1 - sprint); bob = abs(math.sin(phase)) * (.02 + .06 * sprint)
    root.location = (0, -t * 7.0 - 0.0, 0.35 * 0)
    h = j['Hips']; h.location = (hips0.x, hips0.y, hips0.z - crouch + bob - .0)
    h.rotation_euler = (0, 0, D(s * (1.5 + 2.5 * sprint)))
    j['Spine'].rotation_euler = (D(-lean), 0, D(-s * 2)); j['Neck'].rotation_euler = (D(lean * .6) + D(math.sin(phase * 2.3) * 1.5), D(math.sin(phase * .7) * 4), 0)
    j['Head'].rotation_euler = (D(lean * .4), D(math.sin(phase * 1.1) * 6), D(math.sin(phase * 3.1) * 2 * (1 + sprint)))
    j['HipL'].rotation_euler = (D(s * swing), 0, 0); j['HipR'].rotation_euler = (D(-s * swing), 0, 0)
    j['KneeL'].rotation_euler = (D(max(0, -c) * knee), 0, 0); j['KneeR'].rotation_euler = (D(max(0, c) * knee), 0, 0)
    j['ShoulderL'].rotation_euler = (D(-s * asw), D(-raise_ * .9), 0); j['ShoulderR'].rotation_euler = (D(s * asw), D(raise_ * .9), 0)
    j['ElbowL'].rotation_euler = (D(-(40 + max(0, s) * 20 + 20 * sprint)), 0, 0); j['ElbowR'].rotation_euler = (D(-(40 + max(0, -s) * 20 + 20 * sprint)), 0, 0)
    if j.get('Jaw'): j['Jaw'].rotation_euler = (D(32 * (.15 + .85 * sprint) * (.6 + .4 * math.sin(f * 1.7))), 0, 0)
    if j.get('Tail'): j['Tail'].rotation_euler = (D(math.sin(phase * 2) * 6), D(math.sin(phase * .5) * 14), 0)
    for k in ('Hips', 'Spine', 'Neck', 'Head', 'HipL', 'HipR', 'KneeL', 'KneeR', 'ShoulderL', 'ShoulderR', 'ElbowL', 'ElbowR', 'Jaw', 'Tail'):
        if j.get(k) is not None: key(j[k], f)
    key(root, f)
    # finger curl
    for side in "LR":
        for i in range(4):
            a, b = bpy.data.objects.get(f"Finger{side}{i}A"), bpy.data.objects.get(f"Finger{side}{i}B")
            curl = 25 + 35 * sprint + (math.sin(phase * 1.5 + i) * 8)
            for o, m in ((a, 1.0), (b, 1.3)):
                if o is not None: o.rotation_euler = (D(curl * m), 0, 0); o.keyframe_insert("rotation_euler", frame=f)
# set / lighting
floor = box("Floor", (0, -3, -0.05), (14, 30, .1), mat("Floor", (0.07, 0.05, 0.05), .3), None, .0, 0)
wall = box("Wall", (0, 7, 2.5), (14, .2, 6), mat("WallBack", (0.04, 0.05, 0.09), .9), None, .0, 0)
for sgn in (-1, 1): box(f"Side{sgn}", (sgn * 6, -3, 2.5), (.2, 30, 6), mat("Side", (0.05, 0.04, 0.07), .9), None, .0, 0)
for i in range(6):   # hanging bulbs down the aisle, flickering
    L = bpy.data.lights.new(f"bulb{i}", 'POINT'); L.energy = 900; L.color = (1, .62, .35); L.shadow_soft_size = .15
    o = bpy.data.objects.new(f"bulb{i}", L); o.location = (0, 4 - i * 3.2, 3.2); sc.collection.objects.link(o)
    for f in range(1, N + 1):
        o["flk"] = 1.0; L.energy = 900 * (0.15 if ((f * 7 + i * 13) % 17 == 0) else (0.8 + 0.2 * math.sin(f * .9 + i))); L.keyframe_insert("energy", frame=f)
Lk = bpy.data.lights.new("redfill", 'AREA'); Lk.energy = 500; Lk.color = (1, .05, .1); Lk.size = 6
o = bpy.data.objects.new("redfill", Lk); o.location = (0, 8, 1.5); o.rotation_euler = (math.radians(90), 0, 0); sc.collection.objects.link(o)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.005, 0.008, 0.02, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1; sc.world = w
cd = bpy.data.cameras.new("c"); cd.lens = 32; co = bpy.data.objects.new("c", cd); sc.collection.objects.link(co); sc.camera = co
for f in range(1, N + 1):
    t = (f - 1) / (N - 1); co.location = (math.sin(t * 2.0) * .35, -t * 5.2 - 8.0 + 1.0, 1.45 + math.sin(t * 6) * .03)
    tgt = Vector((0, -t * 7.0, 1.9)); co.rotation_euler = (tgt - co.location).to_track_quat('-Z', 'Y').to_euler(); co.keyframe_insert("location", frame=f); co.keyframe_insert("rotation_euler", frame=f)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = int(os.environ.get("SPP", "14")); sc.cycles.use_denoising = True
sc.render.resolution_x, sc.render.resolution_y = 1280, 720
sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = OUT + "/f"
bpy.ops.render.render(animation=True)
print("falcon frames done")
