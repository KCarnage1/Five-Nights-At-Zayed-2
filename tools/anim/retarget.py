"""Direction-based mocap retargeting: CMU BVH -> the joint-empty skeletons built by tools/models/build_models.py.
Each limb segment's world direction in the mocap is turned into the rotation of the matching joint (swing only; twist is ignored),
scaled so hips height / stride match the target. Keyframes land on the joint empties at the requested fps."""
import bpy, math
from mathutils import Vector, Quaternion, Matrix

MAP = {  # target joint -> (bone whose head starts the segment, bone whose head ends it) ; rest direction handled in code
    'Spine': ('Hips', 'Neck'), 'Head': ('Neck', 'Head_end'),
    'Arm0': ('{S}Arm', '{S}ForeArm'), 'Arm1': ('{S}ForeArm', '{S}Hand'),
    'Leg0': ('{S}UpLeg', '{S}Leg'), 'Leg1': ('{S}Leg', '{S}Foot'),
}

def import_bvh(path):
    before = set(bpy.data.objects)
    bpy.ops.import_anim.bvh(filepath=path, axis_forward='-Z', axis_up='Y', rotate_mode='NATIVE', global_scale=1.0, use_fps_scale=False, update_scene_fps=False, update_scene_duration=False)
    arm = [o for o in bpy.data.objects if o not in before and o.type == 'ARMATURE'][0]
    return arm

def _pos(arm, name):
    pb = arm.pose.bones.get(name)
    return arm.matrix_world @ pb.head if pb else None

def _end(arm, name):
    pb = arm.pose.bones[name]; return arm.matrix_world @ pb.tail

def retarget(arm, j, start, end, out_fps=24, in_fps=120, t0=1, root_scale=None, yaw_to=math.pi, tmap=None):
    """Keyframes joint empties `j` (dict from build_models) from the BVH armature. start/end in seconds of the clip. yaw_to = facing angle wanted."""
    sc = bpy.context.scene
    hip_h0 = None; frames = int((end - start) * out_fps)
    H = j['Hips'].location.z if j['Hips'].parent is None else j['Hips'].matrix_world.translation.z
    for k in range(frames):
        t = start + (tmap(k / out_fps) if tmap else k / out_fps); sc.frame_set(int(round(t * in_fps)) + 1)
        P = {n: _pos(arm, n) for n in ('Hips', 'Neck', 'Head', 'LeftUpLeg', 'RightUpLeg', 'LeftLeg', 'RightLeg', 'LeftFoot', 'RightFoot', 'LeftArm', 'RightArm', 'LeftForeArm', 'RightForeArm', 'LeftHand', 'RightHand')}
        P['Head_end'] = _end(arm, 'Head')
        if hip_h0 is None:
            hip_h0 = P['Hips'].z; origin = Vector((P['Hips'].x, P['Hips'].y, 0))
            hipz0 = j['Hips'].location.z
            hipline = (P['RightUpLeg'] - P['LeftUpLeg']); hipline.z = 0; hipline.normalize()
            facing0 = Vector((hipline.y, -hipline.x, 0))                 # forward = up x hipline-ish (checked visually)
            ang0 = math.atan2(facing0.y, facing0.x)
        rs = root_scale or (H / hip_h0)
        yawq = Quaternion((0, 0, 1), (math.atan2(-1, 0) - ang0))        # rotate whatever the clip faces onto -Y
        def R(v): return yawq @ v
        f = t0 + k
        # root motion (world XY travel, scaled) and hips height
        d = R(P['Hips'] - origin) * rs
        j['root'].location = (d.x, d.y, 0); j['root'].keyframe_insert('location', frame=f)
        j['Hips'].location.z = hipz0 + (P['Hips'].z - hip_h0) * rs; j['Hips'].keyframe_insert('location', index=2, frame=f)
        # world rotations, top-down
        up = Vector((0, 0, 1)); down = Vector((0, 0, -1))
        hl = R(P['RightUpLeg'] - P['LeftUpLeg']); hl.normalize()
        Rh = Vector((1, 0, 0)).rotation_difference(hl)                  # pelvis follows the hip line (yaw+roll)
        Wp = {'Hips': Rh}
        sd = R(P['Neck'] - P['Hips']).normalized(); Rs = up.rotation_difference(sd); Wp['Spine'] = Rs
        hd = R(P['Head_end'] - P['Neck']).normalized(); Rhd = up.rotation_difference(hd)
        def setj(name, parent, Wq):
            j[name].rotation_mode = 'QUATERNION'; j[name].rotation_quaternion = Wp[parent].inverted() @ Wq; j[name].keyframe_insert('rotation_quaternion', frame=f); Wp[name] = Wq
        j['Hips'].rotation_mode = 'QUATERNION'; j['Hips'].rotation_quaternion = Rh; j['Hips'].keyframe_insert('rotation_quaternion', frame=f)
        setj('Spine', 'Hips', Rs); setj('Neck', 'Spine', Rs); setj('Head', 'Neck', Rhd)
        # which of my joints is on which side: the one with smaller world x after facing -Y is the character's right? use names L=-x as built
        for sideJ, side in (('L', 'Left'), ('R', 'Right')):
            # mocap limb whose (yaw-corrected) x matches my joint side sign
            sx = j['Shoulder' + sideJ].matrix_world.translation.x
            cand = {s: R(P[s + 'Arm'] - P['Hips']).x for s in ('Left', 'Right')}
            useS = min(cand, key=lambda s: abs(cand[s] - sx))
            a0 = R(P[useS + 'ForeArm'] - P[useS + 'Arm']).normalized(); a1 = R(P[useS + 'Hand'] - P[useS + 'ForeArm']).normalized()
            setj('Shoulder' + sideJ, 'Spine', down.rotation_difference(a0)); setj('Elbow' + sideJ, 'Shoulder' + sideJ, down.rotation_difference(a1))
            hx = j['Hip' + sideJ].matrix_world.translation.x
            candl = {s: R(P[s + 'UpLeg'] - P['Hips']).x for s in ('Left', 'Right')}
            useL = min(candl, key=lambda s: abs(candl[s] - hx))
            l0 = R(P[useL + 'Leg'] - P[useL + 'UpLeg']).normalized(); l1 = R(P[useL + 'Foot'] - P[useL + 'Leg']).normalized()
            setj('Hip' + sideJ, 'Hips', down.rotation_difference(l0)); setj('Knee' + sideJ, 'Hip' + sideJ, down.rotation_difference(l1))
    return frames
