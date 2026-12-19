import sys, os, math, random
sys.path.insert(0,'/home/user/fnaz-diner-unity/tools/models'); sys.path.insert(0,'/home/user/fnaz-diner-unity/tools/anim')
os.environ.setdefault("FNAZ_GLB","/tmp/fnaz_glb")
import build_models as bm, retarget as rt
from kit import *
from mathutils import Quaternion, Euler, Vector
FPS=24; DUR=10.4; NF=int(FPS*DUR)
j=bm.falcon(); sc=bpy.context.scene
def T(t): return 1+int(round(t*FPS))
# ---------------- set ----------------
def quad(name,loc,size,color,rough=.8,rot=(0,0,0)):
    b=bmesh.new(); bmesh.ops.create_grid(b,x_segments=1,y_segments=1,size=.5); o=mesh_obj(name,b); o.scale=(size[0],size[1],1); o.location=loc; o.rotation_euler=rot
    o.data.materials.append(mat(name+"M",color,rough)); return o
def boxm(name,loc,size,color,rough=.6):
    b=bmesh.new(); bmesh.ops.create_cube(b,size=1); o=mesh_obj(name,b); o.scale=size; o.location=loc; o.data.materials.append(mat(name+"M",color,rough)); return o
fl=quad("Floor",(0,2,0),(14,40),(0.06,0.05,0.045),.25)
# checker tile floor via shader
m=fl.data.materials[0]; nt=m.node_tree; ck=nt.nodes.new("ShaderNodeTexChecker"); ck.inputs["Scale"].default_value=26; ck.inputs["Color1"].default_value=(0.10,0.09,0.08,1); ck.inputs["Color2"].default_value=(0.03,0.028,0.026,1)
nt.links.new(ck.outputs["Color"],nt.nodes["Principled BSDF"].inputs["Base Color"]); nt.nodes["Principled BSDF"].inputs["Roughness"].default_value=.18
for sx in (-1,1):   # side walls with wainscot, chair rail, baseboard and pilasters
    x=sx*5.0
    quad(f"Wall{sx}",(x,2,1.6),(40,3.2),(0.16,0.07,0.075),.8,(math.pi/2,0,sx*math.pi/2*-1 if False else (math.pi/2)*0))
    w=bpy.data.objects[f"Wall{sx}"]; w.rotation_euler=(math.pi/2,0,math.pi/2*sx*-1)
    boxm(f"Wain{sx}",(x-sx*0.04,2,.55),(0.08,40,1.1),(0.07,0.035,0.03),.5)
    boxm(f"Rail{sx}",(x-sx*0.07,2,1.12),(0.12,40,0.07),(0.25,0.17,0.08),.4)
    boxm(f"Base{sx}",(x-sx*0.07,2,.09),(0.1,40,.18),(0.05,0.03,0.025),.5)
    for k in range(-2,9): boxm(f"Pil{sx}{k}",(x-sx*0.12,k*4.0,1.6),(0.22,.35,3.2),(0.12,0.06,0.06),.6)
quad("Ceil",(0,2,3.2),(14,40),(0.03,0.025,0.025),.9,(math.pi,0,0))
for k in range(-1,9): boxm(f"Beam{k}",(0,k*4.2,3.08),(10,.3,.22),(0.05,0.035,0.03),.7)
quad("EndWall",(0,-14,1.6),(14,3.2),(0.1,0.05,0.05),.8,(math.pi/2,0,0))
for side in (-1,1):   # dining tables + chairs along the aisle (silhouettes in the dark)
    for y in (-8,-3.5,6,10.5,15):
        x=side*3.2; boxm(f"Tt{side}{y}",(x,y,.74),(1.1,1.1,.07),(0.17,0.1,0.06),.4); boxm(f"Tl{side}{y}",(x,y,.37),(.12,.12,.74),(0.08,0.07,0.07),.4)
        for cx,cy in ((.9,0),(-.9,0),(0,.9),(0,-.9)): boxm(f"Ch{side}{y}{cx}{cy}",(x+cx,y+cy,.45),(.4,.4,.9 if False else .08),(0.2,0.04,0.05),.5); boxm(f"Cb{side}{y}{cx}{cy}",(x+cx*1.15,y+cy*1.15,.7),(.05+abs(cy)*.3,.05+abs(cx)*.3,.55),(0.2,0.04,0.05),.5)
def light(name,kind,loc,e,col,size=2):
    L=bpy.data.lights.new(name,kind); L.energy=e; L.color=col
    if kind=='AREA': L.size=size
    o=bpy.data.objects.new(name,L); o.location=loc; sc.collection.objects.link(o); return o
for i,(x,y) in enumerate(((-4.4,-6),(4.4,-1),(-4.4,5),(4.4,10),(-4.4,14))): light(f"em{i}",'POINT',(x,y,2.7),160,(1,0.07,0.04))
back=light("backlight",'AREA',(0,13,2.6),900,(0.75,0.82,1.0),2.5); back.rotation_euler=(math.radians(100),0,0)   # cold light behind him: long shadows toward you, rim on his silhouette
eyeL=light("eyeglow",'POINT',(0,0,0),0,(1,0.5,0.08)); eyeL.parent=j['Head']; eyeL.location=(0,-.25,.2)
# ---------------- mocap: creep and pause (CMU 77_34), 0.5-5.0 s of the clip mapped onto scene 1.0-5.5 s ----------------
arm=rt.import_bvh('/home/user/cmu/data/077/77_29.bvh'); arm.hide_render=True
off=bpy.data.objects.new("Offset",None); sc.collection.objects.link(off); j['root'].parent=off
def tmap(u):   # clip time for u seconds into the take: normal speed, then he decelerates to a stop over 1.2 s (no mocap pause needed)
    dstart,dlen=3.0,1.2
    if u<=dstart: return u
    x=min(u-dstart,dlen); return dstart+x-(x*x)/(2*dlen)
nfr=rt.retarget(arm,j,1.0,5.5,out_fps=FPS,t0=T(1.0),tmap=tmap)

tlast=T(5.5)-1   # the take is 4.5 s long (frames T(1.0)..T(5.5)), the last 1.2 s are the slow-down
# the root travel: put the end of the walk 3.0 m behind the camera
sc.frame_set(tlast); endy=j['root'].location.y
off.location=(0,3.0-endy,0)
# hold the pose until acting starts, then 'unfold' from the hunched creep to the tall, rigid reveal
J=['Hips','Spine','Neck','Head','ShoulderL','ShoulderR','ElbowL','ElbowR','HipL','HipR','KneeL','KneeR']
for n in J: j[n].rotation_mode='QUATERNION'
sc.frame_set(tlast)
cur={n:j[n].rotation_quaternion.copy() for n in J}; hipz=j['Hips'].location.z
def qk(n,t,q): j[n].rotation_quaternion=q; j[n].keyframe_insert('rotation_quaternion',frame=T(t))
def E(x=0,y=0,z=0): return Euler((math.radians(x),math.radians(y),math.radians(z)),'XYZ').to_quaternion()
for n in J: qk(n,5.5,cur[n])
j['Hips'].location.z=hipz; j['Hips'].keyframe_insert('location',index=2,frame=T(5.5))
rest_hip=hipz-0  # reached by key at 7.2 (tall)
j['Hips'].location.z=1.35; j['Hips'].keyframe_insert('location',index=2,frame=T(7.0))
ident=Quaternion((1,0,0,0))
for n in ('Hips','Spine','Neck','HipL','HipR','KneeL','KneeR','ElbowL','ElbowR','ShoulderL','ShoulderR'): qk(n,7.0,ident if n not in ('Hips',) else cur['Hips'])
# head: tilt (anticipation: a small dip first), snap upright, then hold on the lens
qk('Head',5.9,cur['Head']); qk('Head',6.2,E(-5,0,-3)*cur['Head']); qk('Head',6.7,E(10,0,26)); qk('Head',7.5,E(10,0,26)); qk('Head',7.75,E(-4,0,-3)); qk('Head',9.0,E(-4,0,-3))
# arms: rise slowly after he is upright (7.3 -> 8.6), hands curl by raising elbows; settle with overshoot
for n,sg in (('ShoulderL',-1),('ShoulderR',1)):
    qk(n,7.0,ident); qk(n,7.4,E(8,sg*4,0)); qk(n,8.4,E(-80,sg*60,0)); qk(n,8.65,E(-74,sg*55,0)); qk(n,9.0,E(-70,sg*55,0))
for n in ('ElbowL','ElbowR'): qk(n,7.0,ident); qk(n,8.4,E(-35,0,0)); qk(n,9.0,E(-40,0,0))
# lunge 9.0-9.6: wind back first (anticipation), then throw everything forward
qk('Spine',8.8,ident); qk('Spine',9.0,E(10,0,0)); qk('Spine',9.5,E(-38,0,0))
qk('Head',9.0,E(-4,0,-3)); qk('Head',9.5,E(30,0,0))
for n,sg in (('ShoulderL',-1),('ShoulderR',1)): qk(n,9.0,E(-70,sg*55,0)); qk(n,9.5,E(-115,sg*22,0))
j['Hips'].location.z=1.35; j['Hips'].keyframe_insert('location',index=2,frame=T(9.0)); j['Hips'].location.z=1.1; j['Hips'].keyframe_insert('location',index=2,frame=T(9.5))
off.keyframe_insert('location',frame=T(9.0)); off.location=(0,3.0-endy-(3.0-0.0)+0.35,0); off.keyframe_insert('location',frame=T(9.55))
# eyes dark until 6.3, flicker, flare at 7.0
eyes=[m for m in bpy.data.materials if m.name=="FalconEye"][0]; em=eyes.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"]
for t,v in ((0,0),(6.2,0),(6.35,3),(6.5,0),(6.7,8),(6.85,1),(7.0,28),(9.6,34)): em.default_value=v; em.keyframe_insert("default_value",frame=T(t))
for t,v in ((0,0),(6.2,0),(6.7,90),(7.0,300),(9.6,360)): eyeL.data.energy=v; eyeL.data.keyframe_insert("energy",frame=T(t))
def fcs(ob):
    ad=ob.animation_data
    if not ad or not ad.action: return []
    out=[]
    for ly in ad.action.layers:
        for st in ly.strips:
            for cb in st.channelbags: out+=list(cb.fcurves)
    return out
# smooth every f-curve (Bezier, auto-clamped) so nothing is linear
for ob in list(bpy.data.objects)+[off]:
    for fc in fcs(ob):
        for kp in fc.keyframe_points: kp.interpolation='BEZIER'; kp.handle_left_type='AUTO_CLAMPED'; kp.handle_right_type='AUTO_CLAMPED'
# ---------------- camera + editing ----------------
cd=bpy.data.cameras.new("c"); cam=bpy.data.objects.new("c",cd); sc.collection.objects.link(cam); sc.camera=cam
cd.dof.use_dof=True; cd.dof.aperture_fstop=1.8; cd.dof.focus_object=j['Head']
def shot(t):
    """returns (location, look-at, vertical fov, shake, focus_override)"""
    rnd=random.Random(int(t*1000))
    if t<3.2:   # A: your POV, facing away; slow breath, the dread is behind you
        u=t/3.2; pos=Vector((math.sin(t*.7)*.02, 0, 1.62+math.sin(t*1.6)*.012)); yaw=math.radians(-0.0)+math.sin(t*.35)*.03
        look=Vector((math.sin(yaw)*4, -5, 1.45+0.1*math.sin(t*.5))); return pos,look,62-2*u,.002,None
    if t<5.6:   # B: low and wide, he creeps toward you and stops
        u=(t-3.2)/2.4; pos=Vector((0.55-.15*u,-0.9,0.78)); look=Vector((0,8,1.7+.3*u)); return pos,look,58-4*u,.003,None
    if t<9.2:   # C: the reveal, a slow vertigo push (lens narrows, camera drifts back)
        u=(t-5.6)/3.6; e=u*u*(3-2*u); pos=Vector((0.1,-0.4-0.55*e,1.5)); look=Vector((0,3.0,2.05+0.4*e)); sh=.0025+.004*e
        return pos,look,52-(52-30)*e,sh,None
    u=(t-9.2)/1.2   # D: the lunge
    pos=Vector((0.08,-0.2,1.45)); look=Vector((0,3.0-3.0*min(u,1)*.65,2.0-0.4*min(u,1))); return pos,look,32-6*min(u,1),.03+.05*min(u,1),None
for f in range(1,NF+1):
    t=(f-1)/FPS; pos,look,fov,sh,_=shot(t); rnd=random.Random(f)
    pos=pos+Vector((rnd.uniform(-1,1),rnd.uniform(-1,1),rnd.uniform(-1,1)))*sh; look=look+Vector((rnd.uniform(-1,1),0,rnd.uniform(-1,1)))*sh*3
    cam.location=pos; cam.rotation_euler=(look-pos).to_track_quat('-Z','Y').to_euler()
    hf=2*math.atan(math.tan(math.radians(fov)/2)*16/9); cd.lens=18/math.tan(hf/2)
    cam.keyframe_insert("location",frame=f); cam.keyframe_insert("rotation_euler",frame=f); cd.keyframe_insert("lens",frame=f)
for fc in fcs(cam):
    for kp in fc.keyframe_points: kp.interpolation='LINEAR'   # cuts between shots must be hard cuts; the per-frame keys already hold the smooth motion
# ---------------- render ----------------
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=int(os.environ.get("SAMPLES","16")); sc.cycles.use_denoising=True
sc.render.resolution_x=int(os.environ.get("W","1024")); sc.render.resolution_y=int(os.environ.get("H","576")); sc.render.fps=FPS
sc.render.use_motion_blur=True; sc.render.motion_blur_shutter=0.5
sc.render.threads_mode='FIXED'; sc.render.threads=int(os.environ.get("THREADS","1"))
sc.frame_start=int(os.environ.get("F0","1")); sc.frame_end=int(os.environ.get("F1",str(NF)))
w=bpy.data.worlds.new("w"); w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(0.004,0.003,0.005,1); sc.world=w
sc.view_settings.view_transform='Standard'
sc.render.image_settings.file_format='PNG'; sc.render.filepath=os.environ.get("OUT","/home/user/cut/v2/f_")
bpy.ops.render.render(animation=True); print("done")
