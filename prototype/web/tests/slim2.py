import bpy,sys,os
src,dst=sys.argv[-2],sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
tot=0
for o in bpy.data.objects:
    if o.type=='MESH' and len(o.data.polygons)>1500 and not o.name.startswith("Face"):
        md=o.modifiers.new("d",'DECIMATE'); md.ratio=0.4; tot+=1
bpy.ops.export_scene.gltf(filepath=dst,export_format='GLB',export_image_format='JPEG',export_jpeg_quality=80,export_animations=False,export_yup=True,export_apply=True)
print("slim2",os.path.basename(dst),os.path.getsize(dst)//1024,"KB decimated",tot)
