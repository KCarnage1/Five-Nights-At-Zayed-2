# Art pipeline

**Today (works without any account):** characters and bespoke props are scripted in Blender (`tools/models/build_models.py`, `build_env.py`), generic props are CC0 Poly Haven
(`tools/models/import_ph.py`), everything exports to FBX in `Assets/Resources/Models`. `Characters.Model()` loads a character, auto-orients it from its own skeleton and drives it
with the procedural `RigAnimator`.

**Higher detail (needs a Hugging Face token in `HF_TOKEN`):** `tools/models/ai3d_generate.py` makes an original concept image per character (FLUX Krea) and turns it into a textured 3D
mesh (Hunyuan3D-2). The result is a single static mesh, so it has to be rigged before it can move:
1. Import the GLB in Blender, apply scale, remove the baked background plane if any.
2. Build the same joint empties used by `skeleton()` in `build_models.py` (Hips, Spine, Neck, Head, ShoulderL/R, ElbowL/R, HipL/R, KneeL/R, Jaw, Tail, FaceAnchor), place them on the mesh.
3. Split the mesh by region (`Separate by loose parts` / vertex groups) and parent each part to its joint (rigid animatronic style, no skinning needed).
4. Export FBX to `Assets/Resources/Models/<Name>.fbx`. `Characters.Model()` picks it up automatically.
