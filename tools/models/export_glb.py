import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import build_models as bm
from kit import *
OUT = "/home/user/trailer/glb"
for n in sys.argv[1:]:
    j = getattr(bm, n)()
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{n}.glb", export_format='GLB', export_yup=True, use_selection=True, export_apply=True, export_image_format='JPEG', export_jpeg_quality=80, export_animations=False)
    print("glb", n, os.path.getsize(f"{OUT}/{n}.glb") // 1024, "KB")
