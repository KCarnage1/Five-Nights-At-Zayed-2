# Trailer tooling
- `gameplay_capture.html` + `shoot_trailer.mjs`: scripted first-person capture built from the Blender models (three.js + Playwright). Not recorded from Unity.
- `trailer_audio.py`: synthesized score timed to the capture.
Re-create the models first with `tools/models/build_models.py` and `build_env.py` (needs `bpy`).
