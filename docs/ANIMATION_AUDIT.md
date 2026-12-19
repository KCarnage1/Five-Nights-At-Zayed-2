# Animation and cutscene audit

Principles checked (Disney's 12, game-animation practice, the cutscene notes in CUTSCENES.md): anticipation, follow-through, easing, readable silhouettes, no pops between states, text paced to reading speed, camera that shows something.

## Mistakes found and fixed
| Problem | Fix |
|---|---|
| Cutscene cameras used guessed coordinates (desk at z=-1.5; real desk is z=-7.5, stage at x=-9/0/9) so shots showed empty space | All shots rewritten from DinerMap/Diner.cs positions, aimed at the real animatronics, desk, generator and exit |
| Captions up to 80 characters in 3 s shots (about 25 characters/s) | Shot length now = caption length / 16 per second + a beat |
| Night title went through the same queue as the story captions and delayed them 2.6 s | Title is now a toast, captions stay in step with the shots |
| Hard cuts between shots | 0.18 s dip to black either side of each cut |
| New mood layers (Perform, Pound, Reach, Stagger) set joints directly, so changing mood popped | Each layer has an eased weight and blends over the base pose |
| Pound was a plain sine (no anticipation) | Slow wind-up, fast strike, settle |

## Known remaining weaknesses
- No eyelid/ear joints, so no blinking or ear follow-through (needs joints in the models).
- No foot planting or IK; feet slide slightly on turns.
- Nothing here has run in Unity; shot framing is calculated, not seen.
