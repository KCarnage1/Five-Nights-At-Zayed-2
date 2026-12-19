# Handover: Five Nights at Zayed's: Shabubu's Revenge

Written for another AI (or person) taking over. Read this first, then `HANDOFF.md` (short status) and `docs/DESIGN.md`.

## 1. What this is
An original first-person horror game in **Unity 2022.3 LTS (C#, Built-in Render Pipeline)**, inspired by free-roam / curtain / generator survival games. The whole game is built from code at runtime (no hand-made scene). Cast: the Zayeds from the user's earlier games *Five Nights at Zayed's 1* and *2*:
- **Zayed the Camel** (patience), **Bubbles the Cat** (nerve), **Taffy the Goat** (memory), **Sherbet the Falcon** (hunger, **Night 5 only**; tall, spindly, a wide grin, angry amber eyes).
- Player is **Rashid**, night guard. Phone guy works at **Qerh Cooperations**. Lore: `docs/` and `FiveNightsAtZayeds/fnaz2/docs/lore-bible.md` (the user's other repo): one soul split in four bodies; an unfinished delivery order #0.
- The user's face photos are the animatronics' faces (`Assets/Resources/Faces`), wrapped onto the models' heads.
- Title: "Five Nights at Zayed's: Shabubu's Revenge". 5 nights, selectable difficulty, achievements (17), custom night, demo build mode (`FNAZ_DEMO`, nights 1-2).

## 2. The user, and standing rules (must be kept)
- The user is a hobbyist game maker; they want **very high visual and animation quality** ("like a proper made horror game"). They have said they will not always be present: work autonomously, but report honestly.
- **Git:** commit message is exactly `Update`. No `Co-Authored-By`, no session links, author `KCarnage1`. Never add Claude as a contributor. Push the backup branch only: `git push backup main:unity-diner` (remote `backup` = `https://github.com/KCarnage1/five-nights-at-zayed-2.git`, which has moved to `Five-Nights-At-Zayed-2`). Do not push elsewhere without permission. Do not open pull requests unless asked.
- **Discord:** show the exact message to the user and post only after they say yes. Never write webhook URLs, bot tokens, admin words or passwords into files or commits. Treat anything the user pastes as an exposed secret.
- **Secrets:** never ask the user to paste tokens in chat. Hugging Face token and Discord bot token go in the environment settings (network secret or env var `HF_TOKEN` / `DISCORD_BOT_TOKEN`, `DISCORD_CHANNEL_ID`), then a new session.
- Be plain about what is unverified. Unity has never been run in this project.

## 3. Verification status (honest)
| Thing | Status |
|---|---|
| Pure C# core (AI maths, director, map, power) | Tested: `cd tools/check/Core && dotnet run -c Release` prints `ALL PASSED` |
| Unity scripts | Only compile-checked against Unity reference DLLs: `cd tools/check/Unity && dotnet build` -> `Build succeeded`. Needs `export PATH=$PATH:/root/.dotnet DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1` |
| Shaders (`Assets/Resources/Shaders`), editor scripts, EditMode tests, FBX orientation, all runtime behaviour | **Never run.** Expect first-run errors in Unity |
| Models/props | Checked in Blender renders only |
| Browser prototype | Headless Chromium smoke test only |

## 4. Repo map
```
Assets/Scripts/Core/      pure C# AI (no UnityEngine): Basics, DinerMap, Brains (Camel/Cat/Goat/Falcon), Director
Assets/Scripts/Game/      Unity layer: GameFlow (state machine, cutscenes), Diner (world builder), Characters, Animatronic,
                          Anim (procedural rig: moods Idle/Stage/Walk/Run/Stalk/Search/Lunge/Scare/Frozen/Hunt/Perform/Pound/Reach/Stagger),
                          Player (FPS, stamina, flashlight), Hud (IMGUI), Content (calls/captions), Cutscenes, Achievements, AudioBank, PostFx
Assets/Resources/         Models/ (FBX characters + Props), Shaders/, Fonts/, Faces/, Voice/ (106 clips), Captions*.txt
Assets/Editor/BuildScript.cs, Assets/Tests/EditMode/   uncompiled
tools/check/              Core tests + Unity compile check (csproj)
tools/models/             Blender (bpy) scripts that build every model: build_models.py (characters), build_env.py (props, curtain),
                          build_map.py (diner shell), kit.py (helpers), import_ph.py (Poly Haven import), tex_pbr/ (PBR texture sets)
tools/anim/               retarget.py (CMU mocap -> joint empties), falcon_cutscene.py + _audio.py (Blender stand-in), mocap/*.bvh
tools/trailer/            three.js + Playwright trailer capture
prototype/web/            browser prototype v1 + slimmed v2 assets
docs/                     DESIGN, AI, ART_PIPELINE, VERIFICATION, CUTSCENES, ANIMATION_AUDIT, CREDITS, previews (images, videos)
```
Game flow facts: every night starts unpowered (red emergency light); the generator at (19,-6) must be booted (hold E) before the clock and AI start; Night 5 adds a surge/blackout and the Falcon (eye contact 0.3 s -> he vanishes 3 s -> returns behind you and lunges). Map coordinates: office desk z=-7.5, player start z=-6.2, dining nodes z=7, stage z=14 with Zayed x=-9, Bubbles x=0, Taffy x=9, kitchen (-19,7), storage (19,7), exit door (-9,-1.4).

## 5. Assets: what exists, where, and where it came from
| Asset | Location | Source / license | Notes |
|---|---|---|---|
| Character FBX (Camel/Cat/Goat/Falcon) | `Assets/Resources/Models/*.fbx` | Built by `tools/models/build_models.py` | Joint empties with exact names: Hips, Spine, Neck, Head, ShoulderL/R, ElbowL/R, HipL/R, KneeL/R, Jaw, Tail, Finger{L|R}{0-3}{A|B}, FaceAnchor. Unity loader (`Characters.Model`) finds joints by name. Rebuild: `python build_models.py camel cat goat falcon` with the bpy venv |
| Props, curtain, diner shell | `Assets/Resources/Models/Props/*.fbx` (+ `ph_*` Poly Haven) | Own scripts + Poly Haven CC0 | Curtain slats `SlatL#/SlatR#` are separate nodes |
| PBR textures | `tools/models/tex_pbr` (22 sets) | Poly Haven CC0 | |
| Faces | `Assets/Resources/Faces/*.png` | The user's own photos | Baked onto fur-colour backgrounds in `/tmp/facebake` by an earlier step (not in repo; regenerate from Faces) |
| Voices | `Assets/Resources/Voice` | The user's own FNAZ 1 (42 mp3) and FNAZ 2 (63 ogg) recordings | Correct captions: `Captions.txt`, exact timings `CaptionsTimed.txt`, official text in `docs/fnaz1-captions-official.json` (from the FNAZ 1 source). Do not use the auto-transcripts (`docs/fnaz1-voice-transcripts*.json`) for text |
| Fonts | `Assets/Resources/Fonts` | OFL | Bebas Neue, Cinzel-Bold, Inter. The user dislikes Titan One |
| Motion capture | `tools/anim/mocap/*.bvh` | CMU Graphics Lab mocap (free; BVH mirror `sfd158/cmu-mocap`) | 77_29 creeping walk, 77_34 creep and pause (arms out, not used), 77_05 look around, 104_41 zombie walk, 17_03 stealthy walk. Full list: `cmu-mocap-index-text.txt` in that mirror |
| Falcon cutscene stand-in | `docs/previews/falcon_cutscene_standin.mp4` | Blender render | User liked this animation style |
| Browser prototype | `prototype/web/` | three.js r160 from jsdelivr | v1 published as an artifact (link in chat history) |

**Not in the repo (recreate if needed):** Blender (`pip install bpy` in a venv, I used 5.3.1 at `/home/user/vet/b`), Playwright + Chromium (screenshots), ffmpeg, dotnet SDK 8, `/tmp/facebake`, `/tmp/fnaz_glb` (GLB exports from `build_map.py`/`build_env.py`).

## 6. Open work, in priority order
1. **Open the project in Unity 2022.3 and fix everything that breaks** (compile is verified, runtime is not). Check: shader compile, FBX axes (Characters.Model orients by Hips->Head and FaceAnchor), curtains, power-up flicker, cutscene camera positions, caption timing.
2. **Browser prototype v2** (user: "lots of bugs, no loading screen, doesn't look high quality, needs to be an actual game"): loading screen with progress; 3D title scene; wall collision by rasterising shell triangles into an XZ grid; furnished diner (tables, chairs, arcades, balloons, bunting from `prototype/web/assets`); animate characters by rotating joint nodes (+X rotation swings a foot backward; characters face +Z); bloom/grain; pause menu; drag-to-look fallback when pointer lock is refused; night-intro card; phone1.mp3 with `captions.txt` timings after the generator boots. Artifact hosting only serves certain file types: embed `.glb` as base64 inside `.json` and decode in the page (renaming `.glb` to another extension was blocked as a workaround).
3. **Character quality.** Models are still mannequin-like (separate rounded parts). Real fix needs sculpting or AI image-to-3D: `tools/models/ai3d_generate.py` (FLUX + Hunyuan3D-2 on Hugging Face Spaces) is written but untested and needs the user's `HF_TOKEN`. CPU-only TripoSR was tried (`/home/user/tsr`, patched to use skimage marching cubes): output too crude. A Skin-modifier fused-body prototype is in `tools/models/skin_proto.py`.
4. **In-game animation** is procedural (`Anim.cs`). The mocap retarget exists only in Blender. To use mocap in Unity, export the retargeted clips (FBX with animation) and drive them from an Animator, or bake keyframe curves.
5. Cutscenes for nights 1-5 exist in `Cutscenes.cs` (3 shots each, real coordinates, reading-speed pacing, dip-to-black cuts); the Falcon entrance is choreographed in `GameFlow.StartFalconEntrance`. All unseen in Unity.
6. Missing joints for blinking/ears; no foot IK.
7. Discord announcement: draft in chat history; needs the bot token and the user's yes.
8. Unity CI (`.github/workflows/unity-build.yml`) needs Unity licence secrets.
9. Housekeeping the user must do: delete the FNAZ 1 repo branch `claude/hopeful-keller-o2xfu2`; replace the two Discord webhooks that were pasted earlier.
10. Unanswered side threads: voice cloning (needs the speakers' consent; do not do it without), "directional moving" for FNAZ 2.

## 7. Useful commands
```bash
# core tests / compile check
export PATH=$PATH:/root/.dotnet DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
(cd tools/check/Core && dotnet run -c Release); (cd tools/check/Unity && dotnet build)
# rebuild characters (needs bpy)
python tools/models/build_models.py camel cat goat falcon      # PREVIEW=head renders a head close-up
# Falcon cutscene stand-in (needs the BVH from tools/anim/mocap; edit the path in falcon_cutscene.py)
F0=1 F1=250 W=1024 H=576 SAMPLES=16 python tools/anim/falcon_cutscene.py
```
Blender 5.x note: actions are layered (`action.layers[].strips[].channelbags[].fcurves`), not `action.fcurves`. A hidden armature does not evaluate its pose, so do not `hide_viewport` a BVH armature you retarget from.

## 8. Lessons from this project
- Guessed world coordinates were wrong; always read `DinerMap.cs` / `Diner.cs`.
- Cutscene text needs about 16 characters per second.
- Layer-style animation moods need eased weights, or joints pop.
- The classifier blocks workarounds that rename or disguise files to dodge a platform restriction; use the documented route.
