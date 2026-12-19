# Handoff (state at the time the session moved to a local machine)

Branch with everything: `unity-diner` (remote `backup`). Commit message convention: exactly "Update", no co-author trailers.

## Done
- Unity project (`Assets/`), pure C# core tests (`tools/check/Core`), Unity compile check (`tools/check/Unity`). Nothing has run in Unity yet.
- Models rebuilt in Blender (`tools/models`): Camel/Cat/Goat with mascot heads and wrapped photo faces, Falcon with grin, velvet curtain.
- Real FNAZ 1 phone captions with exact timings (`Assets/Resources/CaptionsTimed.txt`).
- Cutscene system with real map coordinates (`Cutscenes.cs`), Falcon entrance choreography (`GameFlow.cs`).
- Mocap pipeline (`tools/anim`): CMU 77_29 creeping walk retargeted to the Falcon; Blender stand-in video `docs/previews/falcon_cutscene_standin.mp4`.
- Browser prototype: `prototype/web/index_v1.html` (three.js, v1, published as an artifact). Assets in `prototype/web/assets` are v2 (slimmed textures, decimated characters, props, FNAZ 1 phone1 voice + captions).

## In progress / next
1. Browser prototype v2 (the user said v1 has many bugs and looks low quality): add a real loading screen with progress, 3D title scene, wall collision (rasterise shell triangles into an XZ grid), furnished dining rooms (table/chair/arcade/balloons/bunting props), walk/idle animation by rotating the joint nodes (HipL/R, KneeL/R, ShoulderL/R, ElbowL/R, Head), bloom + grain post effects, pause menu, drag-to-look fallback when pointer lock is refused, night-intro card, phone call with timed captions after the generator boots.
2. Artifact hosting only serves certain file types: embed .glb as base64 inside .json files and decode in the page (renaming .glb to another extension was blocked).
3. Unity: open in 2022.3, fix compile/runtime errors, import models, check shaders/FBX orientation.
4. Waiting on the user: Hugging Face token (environment settings) for AI image-to-3D; Discord bot token (network secret for discord.com, prefix `Bot`) to post the announcement. Never post to Discord before the user approves the exact message.
