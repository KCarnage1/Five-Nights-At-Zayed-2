# Brief for the AI building this game from scratch

You are starting a fresh build. This file tells you what to make, in what order, and what the owner will and won't accept. Read it fully before you write code. `HANDOVER.md` describes the earlier attempt (use it as a parts bin, not as a design you must follow).

## 1. The product
**Five Nights at Zayed's: Shabubu's Revenge**: a first-person 3D horror game. You are **Rashid**, a night guard in a dark diner. Survive 12 AM to 6 AM, five nights, while four animatronics hunt you:

| Who | Behaviour | Role |
|---|---|---|
| **Zayed the Camel** | Moves only while you are not looking at him (weeping angel) | Core threat from night 1 |
| **Bubbles the Cat** | Drawn to noise (running) and to your flashlight; also punishes camping in one spot after 30 s | Noise/stealth |
| **Taffy the Goat** | Remembers where you hide (lockers get less safe each use); escapes if his stage curtain stays open | Curtain/memory |
| **Sherbet the Falcon** | **Night 5 only.** Tall, spindly, wide grin, angry amber eyes. Appears behind you; eye contact for 0.3 s makes him vanish for 3 s, then he returns behind you and lunges unless a door/locker blocks him | Finale |

Core loop each night: the **power is down** (red emergency light only) -> walk to the generator in the east hall and hold to boot it -> the clock starts -> use a flashlight (battery, swap with spare), close the stage curtains, hide (lockers AND under tables), reset the breaker when it trips, survive. Night 5 adds a surge/blackout and the Falcon. Ending: the phone guy's confession (FNAZ 1 ending). Also: difficulty select (Easy/Normal/Hard), custom night, 17 achievements with an animated popup, a short story cutscene before every night, and a Night 5 Falcon entrance cutscene.

**The owner wants it to look and feel like a proper, professionally made horror game**: real lighting (red emergency -> warm -> blackout), a flashlight with a beam, fog and dust, post-processing, readable HUD, a loading screen, a good title screen (stacked wordmark FIVE NIGHTS / AT / ZAYED'S, "SHABUBU'S REVENGE" under it, blue CRT tint, scanlines, two-column menu), pause menu, smooth animation. Do not ship placeholder-looking boxes and empty rooms.

## 2. Hard rules from the owner
1. Everything is **original**: do not copy another game's code, assets or characters. The mechanics are inspired by free-roam survival games; the cast, map, art and levels are ours.
2. Use the **FNAZ 1 voice lines** (42 mp3) and **FNAZ 2** lines (63 clips) already in `Assets/Resources/Voice`. Captions come from the FNAZ 1 source text, never from auto-transcription: `Assets/Resources/Captions.txt` (per clip) and `CaptionsTimed.txt` (exact timings).
3. Fonts: no rounded toy font. Use Bebas Neue (display), Cinzel Bold (accent), Inter (body).
4. The animatronics' **faces are photos** (`Assets/Resources/Faces`) shown on the heads. The Falcon's only expression is the grin.
5. Git: commit message exactly `Update`, no co-author or session trailers, never add an AI as a contributor. Push only to the branch the owner names. No pull requests unless asked.
6. Secrets: never ask the owner to paste a token into chat; they set them in the environment settings. Never write a webhook, bot token or password into a file. **Post to Discord only after the owner approves the exact text.**
7. Be honest in every report: say what you ran and what you only wrote.

## 3. Choose the platform, then commit to it
- If **Unity 2022.3 LTS is installed and runnable**: build in Unity (Built-in pipeline). Open `Assets/` and fix what breaks first (section 5, step 1).
- If you **cannot run Unity**: build the playable game in **three.js (browser)** instead, and keep the Unity project as the long-term target. A game nobody can run is worth nothing; run what you ship.
Either way, put game logic in a **pure, testable module** (no engine calls) and unit-test it.

## 4. Quality bar (what "high quality" means here)
**Animation** (the owner loved a mocap-driven Falcon cutscene): work blocking -> splining -> polish. Anticipation before every big move, eased holds, arcs, overlap, no linear interpolation, never a dead-still camera. Ease mood blends so poses never pop. Use real mocap where possible: CMU BVH clips are in `tools/anim/mocap` (creeping walk 77_29 is the Falcon's creep); the retargeter is `tools/anim/retarget.py` (limb directions -> joint rotations; keep the BVH armature visible or its pose will not update).
**Cutscenes**: 3 shots per night, hard cuts with a 0.18 s dip to black, shot length = caption length / 16 characters per second + a beat, always skippable, camera positions taken from the real map (never guessed). Falcon entrance: dead silence -> head pulled around -> vertigo push -> head tilt -> eyes ignite -> arms rise -> "It be the night guard!" -> lunge. Reference render: `docs/previews/falcon_cutscene_standin.mp4`.
**Camera/light**: depth of field and motion blur in pre-rendered scenes; in-game bloom, grain, vignette, scanlines, flashlight spot with a cookie, volumetric-looking cone, dust motes.
**Audio**: layered ambience, heartbeat that follows fear, footsteps tied to movement speed, no clipping, voice lines ducking the mix.
**UX**: loading screen with real progress, pause menu, rebindable-looking controls screen, objective text, subtitles on by default.

## 5. Order of work
1. **Make something run.** Pick the platform (section 3). Boot to the title screen, then walk the diner, in the first hour. Fix errors before adding features.
2. **Reuse the tested logic.** `Assets/Scripts/Core` is pure C# (hazard maths `P = 1 - e^(-lambda dt)`, brains for the four animatronics, power/battery, waypoint graph, director) with tests in `tools/check/Core` that print `ALL PASSED`. Port it directly if you stay in C#; port its rules (not guesses) if you change language, and port the tests too.
3. **World.** Use the shell and props (section 6). Furnish every room; collision from the shell geometry; stage with curtains at x = -9, 0, 9 (z = 14); generator room (19, -6); office desk z = -7.5; player spawn (0, 1.62, -6.2); kitchen (-19, 7); storage (19, 7); exit door (-9, -1.4).
4. **Characters + animation.** Joint names the code relies on: Hips, Spine, Neck, Head, ShoulderL/R, ElbowL/R, HipL/R, KneeL/R, Jaw, Tail, FaceAnchor (characters face +Z). Walk, creep, run, search, pound-on-door, reach, lunge, stagger, perform (stage idle). Hook mood to AI state.
5. **Systems.** Power, flashlight and battery, curtains, lockers and under-table hiding, breaker reset, noise, sanity, phone call per night (real audio + timed captions), achievements, saves, difficulty.
6. **Presentation.** Lighting states, post effects, HUD, menus, cutscenes (nights 1-5), Falcon entrance, jumpscares (camera snaps to the face, flash, scream, return to menu), ending.
7. **Balance.** The old simulation bots won almost every night, so difficulty is untested. Make the bots dumber, add noise to the maths, and tune until a careful human wins about half of nights 4-5.
8. **Verify and report**: tests green, build runs, screenshots or a recorded capture of the real running game, and a list of known bugs.

## 6. Assets you can use (all in this repo)
- Characters: `Assets/Resources/Models/{Camel,Cat,Goat,Falcon}.fbx` (rebuild: `tools/models/build_models.py`). They are stiff, mannequin-like bodies with large heads and wrapped photo faces. Improve them if you can (sculpt, or AI image-to-3D via `tools/models/ai3d_generate.py` which needs the owner's Hugging Face token in the environment settings).
- Map and props: `Assets/Resources/Models/Props/*` (diner shell, curtain with pleated slats, table, chair, arcade, stage, desk, generator, breaker, locker, shelf, posters, bunting, balloons, 56 Poly Haven props `ph_*`, vintage flashlight). PBR textures in `tools/models/tex_pbr`.
- Browser-ready GLB assets, slimmed: `prototype/web/assets`. If you host through an artifact page, embed GLBs as base64 inside `.json` files (only certain file types are served; renaming files to dodge that was blocked).
- Voices, captions, faces, fonts: `Assets/Resources/{Voice,Captions*.txt,Faces,Fonts}`.
- Mocap: `tools/anim/mocap/*.bvh` (CMU, free).
- Shaders: `Assets/Resources/Shaders` (post FX, animatronic surface, velvet, light shaft). Never run; expect fixes.
- Licenses and credits: `docs/CREDITS.md`.

## 7. Mistakes the last attempt made (do not repeat)
- Guessed coordinates for cameras and props; wrong by 6 metres. Read `DinerMap.cs` and `Diner.cs`.
- Wrote lots of code that never ran, so errors piled up. Run early, run often.
- Shipped a browser prototype with no loading screen, no wall collision, empty rooms, static characters, and no fallback when mouse capture is refused. These are the first things the owner complained about.
- Used auto-transcribed captions with errors ("Kirk operations"). Use the official text.
- Trusted a flat screenshot instead of playing. Test the actual loop: boot generator, get chased, die, restart, win.
- Tried to get around a platform restriction by renaming files. Use the documented route or ask.

## 8. How to talk to the owner
Short, plain, honest. Say what changed, what you verified and what you did not. When you need their action, say it in one paragraph at the end, with the exact steps and where to click (environment settings for tokens). Send them videos/screens of what runs, not descriptions.
