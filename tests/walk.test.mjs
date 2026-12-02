import assert from 'node:assert';
import { roomAt, canStand, move, blockedFor, allowedRooms, centerOf, speedOf } from '../src/walk.js';
const S0 = () => ({ seal: { ventL: 0, ventR: 0 }, aimedAt: null, flashOn: false });
// walk a list of waypoints, return where we end up
const route = (w, S, from, pts) => { let [x, z] = from; for (const [px, pz] of pts) { for (let i = 0; i < 400; i++) { const d = Math.hypot(px - x, pz - z); if (d < 0.05) break; [x, z] = move(w, blockedFor(w, S), x, z, x + (px - x) / d * Math.min(0.15, d), z + (pz - z) / d * Math.min(0.15, d)); } } return [x, z]; };
for (const r of ['office', 'hall', 'main', 'partyL', 'partyR', 'parts', 'kids', 'prize', 'game']) assert.strictEqual(roomAt(...centerOf(r)), r, 'center of ' + r);
// Toy Bubbles: main -> party room 1 -> left vent -> office, but never through a sealed vent
const toVent = [[-7, -13], [-11, -13], [-12, -3], [-10.5, -0.4], [-6, -0.4], [-3.6, -0.4]];
let S = S0(), end = route('toyBubbles', S, [0, -17], toVent); assert.strictEqual(roomAt(...end), 'ventL', 'reaches the left vent');
end = route('toyBubbles', S, end, [[-1, -0.4]]); assert.strictEqual(roomAt(...end), 'office', 'and gets into the office through it');
S = S0(); S.seal.ventL = 5; end = route('toyBubbles', S, [0, -17], toVent.concat([[-1, -0.4]])); assert.strictEqual(roomAt(...end), 'ventL', 'a sealed vent keeps it out');
S = S0(); S.aimedAt = 'ventL'; S.flashOn = true; end = route('toyBubbles', S, [0, -17], toVent.concat([[-1, -0.4]])); assert.strictEqual(roomAt(...end), 'ventL', 'the flashlight on the vent keeps it out');
// Toy Zayed uses the hallway, not the vents; Toy Bubbles cannot use the hallway
S = S0(); assert(!allowedRooms('toyZayed').has('ventL') && allowedRooms('toyBubbles').has('ventL') && allowedRooms('gelly').has('ventR'));
end = route('toyZayed', S, [0, -17], [[0, -13], [0, -8], [0, -3.5], [0, 0]]); assert.strictEqual(roomAt(...end), 'office', 'Zayed walks down the hall and in');
end = route('toyBubbles', S, [0, -17], [[0, -13], [0, -8], [0, -3.5], [0, 0]]); assert.notStrictEqual(roomAt(...end), 'office', 'Bubbles cannot use the hallway door');
S.aimedAt = 'hall'; S.flashOn = true; end = route('toyZayed', S, [0, -17], [[0, -13], [0, -8], [0, -3.5], [0, 0]]); assert.strictEqual(roomAt(...end), 'hall', 'the light in the hall stops Zayed at the door');
// walls are walls: cannot cut across the main hall wall into a party room away from the doorway
end = route('toyZayed', S0(), [-8, -17], [[-12, -17]]); assert(roomAt(...end) === 'main' || roomAt(...end) === 'prize', 'no walking through walls');
assert(speedOf('wSherbet') > speedOf('toyZayed'), 'the Falcon is the fastest');
assert(!canStand('toyZayed', new Set(), 100, 100), 'nowhere outside the building');
console.log('walk ok: rooms, doorways, vents, light and seals');
