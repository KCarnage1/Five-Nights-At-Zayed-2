# Five Nights at Zayed's: Shabubu's Revenge

An original first-person survival-horror game in Unity (2022.3 LTS), starring the Five Nights at Zayed's cast.
Walk the diner, close the stage curtains before the animatronics push through, run, hide, and survive five nights
until 6 AM. Night 5 adds the Falcon: boot the generator, keep the power alive, and never meet his eyes.

> Status: **prototype, written without access to a Unity editor.** The AI core is compiled and tested here
> (`dotnet run --project tools/check/Core`), and every Unity script is type-checked against real Unity reference
> assemblies (`dotnet build tools/check/Unity`), but **the game has not been run in Unity yet**. Expect first-run bugs.
> See `docs/VERIFICATION.md`.

## Run it
1. Install Unity **2022.3.45f1** (any 2022.3 LTS works) and open this folder as a project.
2. Press Play. There is no hand-made scene: `GameFlow` builds the whole world from code at start-up.
3. Builds: menu **FNAZ > Build Windows / macOS / Linux**, or CI (`.github/workflows/unity-build.yml`, needs Unity licence secrets).

## Controls
WASD move, Shift sprint (stamina), Ctrl/C crouch (hide under tables), mouse look, F flashlight, R swap battery,
G throw glass (distracts), E interact (hold for generator and reset), Tab pause.

## How the animatronics think
Every animatronic is a small pure-C# brain (`Assets/Scripts/Core`, no Unity dependency) driven by maths:
see `docs/AI.md`. The same code runs in unit tests and in bot simulations.

## Look and tech
- **Shaders** (`Assets/Resources/Shaders`): `Fnaz/PostFX` (aberration, bloom, grade, scanlines, vignette, grain; applied by `PostFx` to every camera), `Fnaz/Animatronic` (PBR plus rim fuzz, grime, emissive eyes) and `Fnaz/Velvet` (curtains).
- **Models**: characters and bespoke props are built by scripts in `tools/models` (Blender `bpy`), generic props are CC0 from Poly Haven (`docs/CREDITS.md`).
- **Fonts**: Bebas Neue, Cinzel and Inter (SIL OFL).
- **Cutscenes**: night intros and the Falcon's entrance (`GameFlow.StartFalconEntrance`).

## Layout
- `Assets/Scripts/Core` – AI maths, diner graph, brains, night director (tested)
- `Assets/Scripts/Game` – Unity layer: procedural animation rig, characters, diner builder, player, HUD, audio, game flow
- `Assets/Resources` – faces, 106 voice lines, captions
- `tools/check` – console tests/simulations and the Unity compile check
