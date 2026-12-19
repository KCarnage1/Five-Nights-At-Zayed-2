# Animation pipeline (Blender, scripted)

- `retarget.py`: direction-based retargeting of CMU motion-capture (free, from the cmu-mocap BVH mirror) onto the joint-empty characters.
- `falcon_cutscene.py` / `falcon_cutscene_audio.py`: the Falcon entrance as a Blender stand-in (mocap creep + hand-keyed acting, 4-shot edit, DOF, motion blur). Needs the BVH `77_29` at `/home/user/cmu/data/077/` (git clone of the cmu-mocap mirror).
- Workflow follows blocking -> splining -> polish: mocap supplies the body, acting is keyed on top (anticipation before the head tilt and the lunge, eased holds, Bezier curves, arcs from direction-based limbs).
