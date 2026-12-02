/* Versus, walking: the host checks every step the animatronic player takes; the guest walks locally and looks around in first person.
 * Balance: speed by kind, a short sprint, the flashlight shuts the way in and pushes you back if you linger, sealed vents are shut, the mask clears the office. */
import { roomAt, blockedFor, move, centerOf, speedOf, SPRINT, STAM, STAM_REST } from './walk.js';
export const nodeRoom = (n) => (n === 'stage' || n === 'ceiling' ? 'main' : n);
const BACK = { hall: 'main', ventL: 'partyL', ventR: 'partyR' }; // where a push from the light puts you
export function vsInit(S, G) {
  const v = S.vs; if (!v) return; const [x, z] = centerOf(nodeRoom(S.pos[v.who]));
  Object.assign(v, { walk: false, x, z, yaw: Math.PI, stam: STAM, stun: 0, lit: 0, moving: false, stepT: 0 }); G.vy = Math.PI; G.vp = 0;
}
/* host: take the guest's reported position, but never let it go faster than allowed or through anything shut */
export function hostWalk(G, dt, fx, onStep) {
  const S = G.S, v = S && S.vs; if (!v || !v.walk || S.dead || S.won) return; const w = v.who, node = S.pos[w];
  if (node !== 'office' && roomAt(v.x, v.z) !== nodeRoom(node)) [v.x, v.z] = centerOf(nodeRoom(node)); // the game moved it (the mask, a push): put the body there
  const req = G.coop && G.coop.vsReq; v.stun = Math.max(0, v.stun - dt); v.moving = false;
  if (req && v.stun <= 0) {
    v.yaw = req.yaw; const sp = !!req.sprint && v.stam > 0, step = speedOf(w) * (sp ? SPRINT : 1) * 1.35 * dt; let dx = req.x - v.x, dz = req.z - v.z; const d = Math.hypot(dx, dz);
    if (d > step) { dx *= step / d; dz *= step / d; }
    const [nx, nz] = move(w, blockedFor(w, S), v.x, v.z, v.x + dx, v.z + dz); v.moving = Math.hypot(nx - v.x, nz - v.z) > 0.002; v.x = nx; v.z = nz;
    v.stam = sp && v.moving ? Math.max(0, v.stam - dt) : Math.min(STAM, v.stam + dt * STAM / STAM_REST);
    v.sprint = sp && v.moving; if (v.moving) { v.stepT -= dt; if (v.stepT <= 0) { v.stepT = v.sprint ? 0.26 : 0.45; if (onStep) onStep(S.pos[w]); } }
  }
  const r = roomAt(v.x, v.z), at = S.pos[w];
  if (r && at !== 'office' && r !== nodeRoom(at)) { // crossed a doorway
    if (r === 'office') { S.pos[w] = 'office'; S.offT[w] = 0; fx.push({ type: 'enter', who: w, from: at === 'ventL' || at === 'ventR' ? at : 'hall' }); }
    else { S.pos[w] = r; fx.push({ type: 'move', who: w, from: at, to: r }); }
  }
  const here = S.pos[w]; // the light: it shuts the way in, and if you stay in it you are pushed back and dazzled
  if (S.flashOn && S.aimedAt === here && BACK[here]) { v.lit += dt; if (v.lit > 2) { v.lit = 0; v.stun = 2.5; S.pos[w] = BACK[here]; [v.x, v.z] = centerOf(BACK[here]); fx.push({ type: 'pushed', who: w, from: here, to: BACK[here] }); } } else v.lit = Math.max(0, v.lit - dt * 0.5);
}
/* guest: local movement and look, then tell the host */
let sendT = 0;
export function guestWalk(G, dt, send) {
  const S = G.S, v = S && S.vs; if (!v || !G.coop || !G.coop.walk || S.dead || S.won) return; const w = v.who, k = G.keys;
  if (k.arrowleft) G.vy += 1.9 * dt; if (k.arrowright) G.vy -= 1.9 * dt; // arrows turn; the mouse turns too (main.js)
  const f = (k.w || k.arrowup ? 1 : 0) - (k.s || k.arrowdown ? 1 : 0), r = (k.d ? 1 : 0) - (k.a ? 1 : 0), sp = !!k.shift && v.stam > 0 && (f || r);
  v.moving = false;
  if ((f || r) && !(v.stun > 0)) {
    const len = Math.hypot(f, r), sy = Math.sin(G.vy), cy = Math.cos(G.vy), dx = (-sy * f + cy * r) / len, dz = (-cy * f - sy * r) / len, sd = speedOf(w) * (sp ? SPRINT : 1) * dt;
    const [nx, nz] = move(w, blockedFor(w, S), v.x, v.z, v.x + dx * sd, v.z + dz * sd); v.moving = Math.hypot(nx - v.x, nz - v.z) > 0.002; v.x = nx; v.z = nz;
  }
  v.sprint = sp && v.moving;
  if (v.hx !== undefined && Math.hypot(v.hx - v.x, v.hz - v.z) > 2.2) { v.x = v.hx; v.z = v.hz; } // the host disagrees by a lot (a push, the mask): follow the host
  v.yaw = G.vy; sendT += dt; if (sendT >= 0.1) { sendT = 0; send({ x: +v.x.toFixed(2), z: +v.z.toFixed(2), yaw: +G.vy.toFixed(2), sprint: v.sprint ? 1 : 0 }); }
}
