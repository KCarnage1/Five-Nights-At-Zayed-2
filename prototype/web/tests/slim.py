import bpy,sys,os
src,dst,px=sys.argv[-3],sys.argv[-2],int(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
n=0
for im in bpy.data.images:
    if im.size[0]>px or im.size[1]>px: im.scale(px,px); n+=1
bpy.ops.export_scene.gltf(filepath=dst,export_format='GLB',export_image_format='JPEG',export_jpeg_quality=72,export_animations=False,export_yup=True)
print("slim",os.path.basename(dst),os.path.getsize(dst)//1024,"KB scaled",n)
