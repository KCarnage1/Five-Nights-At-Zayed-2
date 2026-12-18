# What is verified and what is not

Verified in CI-style checks (no Unity editor involved):
- `dotnet run -c Release --project tools/check/Core`: maths, pathing, curtains, Camel freeze, Falcon gaze/vanish (3 s), power-fault loop, bot simulations.
- `dotnet build tools/check/Unity`: all Unity-facing scripts type-check against Unity 2021.3 reference assemblies.

**Not verified** (needs a Unity editor): everything at runtime: rendering, lighting values, animation feel, physics/collision, audio mix, IMGUI layout, performance, the editor build script (`Assets/Editor`), and the EditMode tests.
Voice captions in `Assets/Resources/Captions.txt` are automatic transcripts and need proofreading.
Characters are primitive-shape models with the cast's photo faces; there are no hand-made models or animation clips (all animation is procedural).
