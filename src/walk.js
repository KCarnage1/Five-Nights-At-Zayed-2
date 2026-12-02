/* Walking an animatronic around the building (Versus). Pure rules, no graphics: where a character may stand, which doorways are shut, how fast it goes.
 * The guest walks locally and the host checks every step with the same functions, so nobody can walk through a wall or into the office the wrong way. */
import { ROOMS, GAPS } from './layout.js';
import { CAST } from './ai.js';
export const R = 0.28; // body radius
export const SPEED = { walker: 2.3, crawler: 2.0, runner: 3.0, nuisance: 2.2 }; // metres per second
export const SPRINT = 1.6, STAM = 2.5, STAM_REST = 7; // a sprint lasts 2.5 s and takes 7 s to come back
export const OFFICE_GAP = { hall: 0, ventL: 12, ventR: 13 }; // the doorways into the office
const IN = (x, z, [x0, z0, x1, z1]) => x >= x0 && x <= x1 && z >= z0 && z <= z1;
export function roomAt(x, z) { for (const id in ROOMS) if (IN(x, z, ROOMS[id].b)) return id; return null; }
const gapRect = ([axis, c, lo, hi]) => (axis === 'z' ? [lo + R, c - 0.45, hi - R, c + 0.45] : [c - 0.45, lo + R, c + 0.45, hi - R]);
const gapRooms = GAPS.map(([axis, c, lo, hi]) => { const m = (lo + hi) / 2; return axis === 'z' ? [roomAt(m, c - 0.7), roomAt(m, c + 0.7)] : [roomAt(c - 0.7, m), roomAt(c + 0.7, m)]; });
export function allowedRooms(w) {
  const def = CAST[w], a = new Set(Object.keys(ROOMS).filter((r) => !r.startsWith('vent')));
  for (const n of def.entry) if (n.startsWith('vent')) a.add(n);
  if (def.kind === 'crawler') { a.add('ventL'); a.add('ventR'); }
  return a;
}
/* the doorways that are shut for this character right now */
export function blockedFor(w, S) {
  const def = CAST[w], blocked = new Set();
  for (const n in OFFICE_GAP) {
    if (!def.entry.includes(n) && !(def.kind === 'crawler' && n !== 'hall')) blocked.add(OFFICE_GAP[n]); // not this character's way in
    else if (S.seal && S.seal[n] > 0) blocked.add(OFFICE_GAP[n]); // a sealed vent
    else if (S.aimedAt === n && S.flashOn) blocked.add(OFFICE_GAP[n]); // the flashlight is on the way in
  }
  return blocked;
}
export function canStand(w, blocked, x, z, allowed = allowedRooms(w)) {
  for (const id of allowed) { const [x0, z0, x1, z1] = ROOMS[id].b; if (IN(x, z, [x0 + R, z0 + R, x1 - R, z1 - R])) return true; }
  for (let g = 0; g < GAPS.length; g++) { if (blocked.has(g)) continue; const [a, b] = gapRooms[g]; if (a && b && allowed.has(a) && allowed.has(b) && IN(x, z, gapRect(GAPS[g]))) return true; }
  return false;
}
/* move from (x, z) toward (nx, nz) in small steps, sliding along walls; returns the new position */
export function move(w, blocked, x, z, nx, nz) {
  const allowed = allowedRooms(w), dist = Math.hypot(nx - x, nz - z), n = Math.max(1, Math.ceil(dist / 0.15));
  for (let i = 1; i <= n; i++) {
    const tx = x + (nx - x) / n, tz = z + (nz - z) / n;
    if (canStand(w, blocked, tx, tz, allowed)) { x = tx; z = tz; } else if (canStand(w, blocked, tx, z, allowed)) x = tx; else if (canStand(w, blocked, x, tz, allowed)) z = tz; else break;
  }
  return [x, z];
}
export const centerOf = (room) => { const [x0, z0, x1, z1] = ROOMS[room].b; return [(x0 + x1) / 2, (z0 + z1) / 2]; };
export const speedOf = (w) => SPEED[CAST[w].kind] || 2.3;
