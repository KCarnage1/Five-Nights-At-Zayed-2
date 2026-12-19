# Brief: the "free-roam diner survival" part only

Scope for the new build: **gameplay mechanics only**, the style of free-roam, curtain-and-generator survival games (the owner calls the reference *Those Nights at Fredbear's*). Nothing here covers lore, voice lines, achievements, cutscenes, menus or art direction; ask the owner for those separately.

**Legal and honesty line.** Mechanics and genre conventions are fair to reuse. Do not copy that game's characters, names, art, maps, audio or code, and do not recreate its levels. The owner confirmed it is inspiration only. Use the owner's own cast below, original names, an original diner layout.

## 1. The loop
First person. You walk freely around a dark diner at night. Survive from 12 AM to 6 AM (a real 6-minute or longer clock, owner's choice per difficulty) while animatronics try to reach you.
1. **Power is out.** Red emergency light only, the clock is frozen, nothing moves.
2. **Boot the power**: reach the generator room (east hall) and hold the action key about 3.5 s. Lights come on with a flicker; the clock and AI start.
3. **Survive**: flashlight, curtains, hiding, breaker repairs. Any animatronic that reaches you triggers a jumpscare and the night restarts.
4. **6 AM**: night complete, next night unlocks.

## 2. Controls and player
WASD move, mouse look, Shift sprint (stamina bar, **sprinting is loud**), Ctrl/C crouch (quiet), F flashlight, E interact (hold for timed actions), R swap battery, Esc pause. Head bob, footstep sounds that match speed, stamina that drains while sprinting and regenerates while walking.
**Flashlight**: spot light with a soft cookie, battery 100% draining about 1.2%/s, flicker below 20%, 2-3 spare batteries on the map. Light attracts the Cat.

## 3. The four threats (each needs a sound or sight cue before it kills)
Chance per second that a roaming monster acts is a Poisson process: `P = 1 - e^(-lambda * dt)`, `lambda = base * level/20 * (1 + 0.12 * hour)`. Level 0 never acts. Later hours are 12% more aggressive per hour.

| Name | Rule |
|---|---|
| **Zayed the Camel** | "Weeping angel". Never moves while you are looking at him (in view and in line of sight); moves toward you when unseen; sprints (4.8 m/s) if he has a clear line and you look away. |
| **Bubbles the Cat** | Hears you. Rate is multiplied by `1 + 3*noise + 1.5*flashlight`; noise is 1 sprinting, 0.3 walking, 0 still or crouched. **Anti-camping**: standing in one spot for 30 s sends her to you. |
| **Taffy the Goat** | Searches. Remembers every locker you use; a reused locker is searched with chance `1-(1-p0)^(1+uses)`. If he saw you go in, he finds you. |
| **Sherbet the Falcon** | **Final night only.** After the generator boots, a blackout. He spawns behind you and approaches. Eye contact for 0.3 s makes him vanish for 3 s, then he returns right behind you and lunges unless a door or locker blocks him. Design: tall, spindly, grin, angry amber eyes. |

## 4. Stage curtains
Each animatronic starts on a stage behind a curtain. A closed curtain gains pressure at `(0.0025 + 0.0055*level/20) * (1 + 0.12*hour)` per second. At 0.5 and 0.8 you hear knocks; at 1.0 the curtain flies open and the animatronic is released. Pull it tight (hold E) to reset the pressure. An open curtain releases its animatronic with chance `1 - e^(-lambda*dt)`. Give a 25 s grace period at the start of each night.

## 5. Hiding
Two kinds: **lockers** (look through the slats, limited head turn, loud to exit) and **under tables** (cheap, close to enemies). Hidden = not seen, but Taffy's memory rule above applies.

## 6. Power and repairs
Power is a resource: door +0.30%/s, monitor +0.12%/s, base +0.05%/s. At 0 the door opens and all stage animatronics are released. On the final night a power fault hits every hour: hold E at the monitor for 3 s (reset), wait 21 s, then throw the breaker near the stage. Barricades seal the kitchen and storage doors from 3 AM.
**Sanity** drains while you stand still in the dark and recovers when you move or repair; low sanity adds screen shake and false sounds.

## 7. Map (use these coordinates, in metres, y up)
Office with desk (0, -7.5), player spawn (0, 1.62, -6.2); entry (0, 1.5); three dining rooms at z = 7 (x = -8, 0, 8); three stages at z = 14 (x = -9, 0, 9) with curtains; kitchen (-19, 7); storage (19, 7); generator room (19, -6); exit door (-9, -1.4). Waypoint graph and Dijkstra are in `Assets/Scripts/Core/DinerMap.cs` with tests.

## 8. Difficulty and nights
Night 1 Camel; 2 adds Cat; 3 adds Goat; 4 all three faster; 5 the Falcon plus all of the above. Easy / Normal / Hard scale the base rates, battery drain and grace period. The earlier simulation bots won almost every night, so tune with weaker bots and noise until a careful human wins about half of nights 4-5.

## 9. How to build it
1. Put every rule above in a **pure, engine-free module** with unit tests (the C# in `Assets/Scripts/Core` already does this and passes its tests: `cd tools/check/Core && dotnet run -c Release`). Port it exactly, keep its tests.
2. Build a runnable greybox first (walk, flashlight, generator, one monster). Run it. Then add the rest.
3. Every threat needs a telegraph (knock, footstep, light flicker, growl) before it can kill you.
4. Verify by playing: boot generator, close a curtain, get chased, hide, die, restart, win a night.

## 10. Out of scope here
Story, voices, achievements, cutscenes, title screen art, character modelling. If asked later, see `BRIEF_FOR_NEW_AI.md` and `HANDOVER.md`.
