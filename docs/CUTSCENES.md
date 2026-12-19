# Cutscene design notes

Sources read: Game Developer ("The Problem of the Cutscene", "10 design lessons from 30 years of horror games"), Microsoft Dev blog "The Art of the Authentic Cutscene", GameDev.net on horror animation/cinematics.

**Rules we follow**
- Earn the scene: one short story beat per night (about 9 s), always skippable (Space after 0.8 s).
- The camera is an actor: every shot eases between two keyframes (position, look target, lens), with a little handheld drift; never a dead static frame.
- Cut on a change of more than 30 degrees, and keep the cut count low (3 shots per night).
- Take control away rarely: scenes happen only at the night start and the Night 5 Falcon entrance; chases and scares stay in the player's hands.
- Control returns in the pose the scene ended on, so nothing snaps.
- Text and sound carry the story; nothing is explained outright (same as FNAZ 1/2).

**Implementation**: `Assets/Scripts/Game/Cutscenes.cs` holds `Shot` keyframes (position A->B, look A->B, lens A->B, caption, sound, shake) per night, evaluated by `Cutscenes.Evaluate`. Story beats come from `FiveNightsAtZayeds/fnaz2/docs/lore-bible.md`: Rashid, the unwritten order, Qerh Cooperations, the Zayeds as one soul in four bodies (patience, nerve, memory, hunger).
