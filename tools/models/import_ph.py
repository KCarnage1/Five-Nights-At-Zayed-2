"""Imports CC0 Poly Haven models (https://polyhaven.com, CC0) from a download folder, normalises them
(origin at the base centre, textures capped at 512 px) and exports GLB + FBX for the game.
Usage: python import_ph.py <download_dir> <glb_out_dir> <fbx_out_dir> [ids...]"""
import sys, os, json, math
import bpy
from mathutils import Vector
SRC, GLB, FBX = sys.argv[1:4]; IDS = sys.argv[4:] or sorted(d for d in os.listdir(SRC) if os.path.isdir(os.path.join(SRC, d)))
os.makedirs(GLB, exist_ok=True); os.makedirs(FBX, exist_ok=True); dims = {}
for i in IDS:
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, i, i + ".gltf"))
        for img in bpy.data.images:
            if img.size[0] > 512 or img.size[1] > 512: img.scale(min(512, img.size[0]), min(512, img.size[1]))
        meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        tops = [o for o in bpy.context.scene.objects if o.parent is None]
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
        mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        root = bpy.data.objects.new("ph_" + i, None); bpy.context.scene.collection.objects.link(root)
        root.location = ((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z)
        bpy.context.view_layer.update()
        for o in tops:
            if o is root: continue
            mw = o.matrix_world.copy(); o.parent = root; o.matrix_world = mw
        root.location = (0, 0, 0)    # moving the root moves the whole prop so its base-centre sits on the origin
        for o in tops:
            if o is not root: o.location = o.location - Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
        bpy.context.view_layer.update()
        dims[i] = [round(mx.x - mn.x, 3), round(mx.y - mn.y, 3), round(mx.z - mn.z, 3)]
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.gltf(filepath=f"{GLB}/ph_{i}.glb", export_format='GLB', export_yup=True, use_selection=True, export_apply=True, export_image_format='JPEG', export_jpeg_quality=82, export_animations=False)
        bpy.ops.export_scene.fbx(filepath=f"{FBX}/ph_{i}.fbx", use_selection=True, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, add_leaf_bones=False, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True, path_mode='COPY', embed_textures=True)
        print("ph ok", i, dims[i], flush=True)
    except Exception as e:
        print("ph FAIL", i, str(e)[:120], flush=True)
json.dump(dims, open(os.path.join(GLB, "dims.json"), "w"), indent=1)
