import sys, math, bpy, bmesh
from mathutils import Vector as V
sys.path.insert(0,'/home/user/fnaz-diner-unity/tools/models')
import build_models as b
from kit import *
j=b.camel()
# joint world positions
P={n:world(e) for n,e in j.items() if hasattr(e,'type') and e.type=='EMPTY' and not n.startswith(('Finger','Thumb','FaceAnchor'))}
S=j['_S']
# 1) skin-modifier body from a stick skeleton
bm=bmesh.new(); vid={}
def vert(n,pos,r):
    v=bm.verts.new(pos); vid[n]=(v,r); return v
pel=P['Hips']; ch=P['Spine']+V((0,0,S['torso']*.5)); nk=P['Neck']; hd=P['Head']
chain=[('pel',pel,.2),('ch',ch,.24),('nk',nk,.07),('hd',hd,.07)]
vs={}
for n,p,r in chain: vs[n]=bm.verts.new(p)
for a,c in zip(chain,chain[1:]): bm.edges.new((vs[a[0]],vs[c[0]]))
def arm(side):
    sh=P['Shoulder'+side]; el=P['Elbow'+side]; wr=el+V((0,0,-S['al']))
    a=bm.verts.new(sh); e=bm.verts.new(el); w=bm.verts.new(wr)
    bm.edges.new((vs['ch'],a)); bm.edges.new((a,e)); bm.edges.new((e,w)); return a,e,w
def leg(side):
    hp=P['Hip'+side]; kn=P['Knee'+side]; an=kn+V((0,0,-S['lo']))
    h=bm.verts.new(hp); k=bm.verts.new(kn); a=bm.verts.new(an)
    bm.edges.new((vs['pel'],h)); bm.edges.new((h,k)); bm.edges.new((k,a)); return h,k,a
parts={'arm':[arm('L'),arm('R')],'leg':[leg('L'),leg('R')]}
me=bpy.data.meshes.new('body'); bm.to_mesh(me); bm.free()
ob=bpy.data.objects.new('BodySkin',me); bpy.context.scene.collection.objects.link(ob)
sk=ob.modifiers.new('skin','SKIN'); sk.use_smooth_shade=True
radii={0:(.2,.14),1:(.23,.17),2:(.07,.07),3:(.075,.075)}
bpy.context.view_layer.objects.active=ob
for i,v in enumerate(ob.data.skin_vertices[0].data):
    pass
sv=ob.data.skin_vertices[0].data
def setr(i,rx,ry): sv[i].radius=(rx,ry)
for i,(rx,ry) in radii.items(): setr(i,rx,ry)
# arms: indices 4..9 ; legs 10..15
for base,rs in ((4,[(.075,.07),(.062,.06),(.045,.045)]),(7,[(.075,.07),(.062,.06),(.045,.045)]),(10,[(.105,.1),(.075,.075),(.05,.05)]),(13,[(.105,.1),(.075,.075),(.05,.05)])):
    for k,r in enumerate(rs): setr(base+k,*r)
sv[0].use_root=True
ss=ob.modifiers.new('sub','SUBSURF'); ss.levels=2; ss.render_levels=2
m=mat('CamelFurSkin',(.74,.55,.32),.85); ob.data.materials.append(m)
# hide old primitive body parts
for o in list(bpy.data.objects):
    if o.type=='MESH' and o is not ob and any(o.name.startswith(p) for p in ('Torso','Belly','UpperArm','Forearm','Thigh','Shin','NeckTube','Pelvis')):
        o.hide_render=True
render_preview('/tmp/skinproto.png',objs_center=(0,0,1.45),cam=(3.2,-5.4,2.0),res=(700,1000),samples=20,lens=40)
