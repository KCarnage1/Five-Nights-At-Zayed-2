/* FNAZ 2 brain: pure, seeded, no DOM. step(S, dt, input) advances the night and returns a list of effects.
 * Lore: one soul, four bodies; the Toy bodies are the new ones, the Withered bodies are the old ones from the first game. */

export const NODES = ['stage', 'main', 'game', 'prize', 'partyL', 'partyR', 'parts', 'kids', 'ceiling', 'hall', 'ventL', 'ventR', 'office'];
export const GRAPH = {
  stage: ['main'], main: ['hall', 'partyL', 'partyR', 'game', 'prize', 'stage'],
  game: ['main', 'partyR'], prize: ['main', 'partyL'],
  partyL: ['main', 'ventL', 'prize'], partyR: ['main', 'ventR', 'game'],
  parts: ['main'], kids: ['main'], ceiling: ['ventL', 'ventR', 'main'],
  hall: ['main'], ventL: ['partyL'], ventR: ['partyR']
};
/* who: {home, entry, speed: seconds between decisions (smaller = faster), kind} */
export const CAST = {
  toyZayed:   { home: 'stage', entry: ['hall'],  every: 5.0, kind: 'walker', body: 'zayed', toy: true },
  toyBubbles: { home: 'stage', entry: ['ventL'], every: 4.6, kind: 'walker', body: 'bubbles', toy: true },
  toyTaffy:   { home: 'stage', entry: ['ventR'], every: 4.8, kind: 'walker', body: 'taffy', toy: true },
  toySherbet: { home: 'stage', entry: ['hall'],  every: 6.0, kind: 'walker', body: 'sherbet', toy: true },
  wZayed:     { home: 'parts', entry: ['hall'],  every: 6.5, kind: 'walker', body: 'zayed', toy: false },
  wBubbles:   { home: 'parts', entry: ['ventL'], every: 6.2, kind: 'walker', body: 'bubbles', toy: false },
  wTaffy:     { home: 'parts', entry: ['ventR'], every: 6.4, kind: 'walker', body: 'taffy', toy: false },
  wSherbet:   { home: 'parts', entry: ['hall'],  every: 5.5, kind: 'runner', body: 'sherbet', toy: false },
  gelly:      { home: 'kids',  entry: ['ventL', 'ventR'], every: 4.9, kind: 'crawler' },
  bidoof:     { home: 'game',  entry: ['ventL'], every: 5.4, kind: 'nuisance' },
  ibrahim:    { home: 'prize', entry: [], every: 1, kind: 'puppet' }
};
export const WHO = Object.keys(CAST);
/* AI level (0-20) per night, 1..6, 7 = custom. */
export const LEVELS = {
  toyZayed:   [1, 2, 4, 6, 8, 11],
  toyBubbles: [2, 2, 5, 7, 9, 12],
  toyTaffy:   [0, 1, 3, 5, 8, 11],
  toySherbet: [0, 0, 0, 4, 6, 8],
  wZayed:     [0, 0, 2, 4, 7, 10],
  wBubbles:   [0, 0, 0, 4, 6, 9],
  wTaffy:     [0, 0, 0, 3, 6, 9],
  wSherbet:   [0, 3, 3, 3, 5, 7],
  gelly:      [0, 0, 0, 4, 7, 11],
  bidoof:     [4, 2, 3, 4, 5, 6],
  ibrahim:    [6, 6, 6, 6, 9, 12]
};
export const HOUR_SEC = 80;

/* The random numbers (mulberry32). The generator's state is the number S.rs, so the whole night is plain data. */
export const GOLD_CHANCE = [0, 0.45, 0.6, 0.75, 0.9, 1]; // by night: how likely a Golden Abdulla visit is when it is due
function grand(S) { const o = S.gold || { gs: 1 }; o.gs = (o.gs + 0x9E3779B9) >>> 0; let t = o.gs; t = Math.imul(t ^ (t >>> 16), 0x85ebca6b); t = Math.imul(t ^ (t >>> 13), 0xc2b2ae35); return ((t ^ (t >>> 16)) >>> 0) / 4294967296; }
export function rand(S) { S.rs = (S.rs + 0x6D2B79F5) >>> 0; let t = S.rs; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }

export function newNight(night, seed = 1, opts = {}) {
  const lv = {}; WHO.forEach((w) => { lv[w] = opts.levels ? opts.levels[w] || 0 : LEVELS[w][Math.min(night, 6) - 1]; });
  const S = { night, rs: seed >>> 0, t: 0, hour: 0, lv, pos: {}, acc: {}, since: {}, hold: {}, box: 100, boxOut: 0, battery: 100, flashDead: 0, flashOn: false, aimedAt: null, aimT: 0,
    mods: Object.assign({ drain: 1, charge: 1, box: 1, revive: 0, maskSpeed: 12, strike: 1 }, opts.mods || {}), mask: 0, seal: { ventL: 0, ventR: 0 }, sealCd: { ventL: 0, ventR: 0 }, cheat: null, dead: null, won: false, runT: {}, offT: {}, inv: !!opts.inv, wind: false };
  S.gold = { state: 'idle', wait: 30 + grand(S) * 60, n: 0, lit: false, t: 0, gs: (seed * 2654435761) >>> 0 }; // its own random stream, so it never shifts the rest of the night
  if (opts.vs) { S.vs = { who: opts.vs, cd: 0 }; S.gold.n = 99; S.mods.box = 0; } // versus: a person moves this one animatronic; nothing else acts on its own
  WHO.forEach((w) => { S.pos[w] = CAST[w].home; S.acc[w] = rand(S) * CAST[w].every; S.since[w] = 0; });
  return S;
}

export const nexts = (w, at) => {
  let ns = GRAPH[at] ? GRAPH[at].slice() : [];
  if (w === 'gelly') { if (at === 'kids') ns = ['main']; if (at === 'main') ns = ['ceiling', 'kids']; if (at === 'ceiling') ns = ['ventL', 'ventR', 'ceiling']; }
  else { ns = ns.filter((n) => n !== 'ceiling' && n !== 'kids'); }
  return ns;
};
const dist = (w, from, to) => { // BFS distance within the cast's own graph
  if (from === to) return 0; const seen = { [from]: 0 }, q = [from];
  while (q.length) { const c = q.shift(); for (const n of nexts(w, c)) if (!(n in seen)) { seen[n] = seen[c] + 1; if (n === to) return seen[n]; q.push(n); } }
  return 99;
};
export function toward(w, at, S) {
  const ent = CAST[w].entry; if (!ent.length) return null;
  const ns = nexts(w, at); if (!ns.length) return null;
  let target = ent[0]; if (ent.length > 1) target = ent[(w.length + Math.floor(S.t / 30)) % ent.length];
  const best = Math.min(...ns.map((n) => dist(w, n, target)));
  const good = ns.filter((n) => dist(w, n, target) === best);
  return rand(S) < 0.62 ? good[Math.floor(rand(S) * good.length)] : ns[Math.floor(rand(S) * ns.length)];
}

export const SEAL_SEC = 5, SEAL_COOL = 11; // a sealed vent holds for 5 seconds, then needs 11 to recharge
/* input: {seal:'ventL'|'ventR'|undefined (one press), mask:boolean, flash:boolean, aim:'hall'|'ventL'|'ventR'|null, cam:node|null, wind:boolean} */
export function step(S, dt, input) {
  const fx = []; if (S.dead || S.won) return fx;
  S.t += dt; S.hour = Math.floor(S.t / HOUR_SEC);
  if (S.hour >= 6) { S.won = true; fx.push({ type: 'win' }); return fx; }
  const hb = S.hour >= 4 ? 2 : S.hour >= 2 ? 1 : 0; // later hours are harder
  // mask: eases up and down, can't be worn with the cameras up
  S.mask += ((input.mask && (!input.cam || input.coop) ? 1 : 0) - S.mask) * Math.min(1, dt * S.mods.maskSpeed);
  const masked = S.mask > 0.75;
  // vent seals: close one vent for a few seconds, then it has to recharge
  for (const v of ['ventL', 'ventR']) {
    if (S.seal[v] > 0) { S.seal[v] -= dt; if (S.seal[v] <= 0) { S.seal[v] = 0; S.sealCd[v] = SEAL_COOL; fx.push({ type: 'unseal', v }); } } else if (S.sealCd[v] > 0) S.sealCd[v] = Math.max(0, S.sealCd[v] - dt);
  }
  if ((input.seal === 'ventL' || input.seal === 'ventR') && S.seal[input.seal] <= 0 && S.sealCd[input.seal] <= 0) { S.seal[input.seal] = SEAL_SEC; fx.push({ type: 'seal', v: input.seal }); }
  // flashlight and battery
  if (S.flashDead > 0) S.flashDead -= dt;
  S.flashOn = !!input.flash && S.battery > 0 && S.flashDead <= 0 && !masked && !input.freezeLight;
  if (S.cheat && S.cheat.battery) S.battery = 100;
  if (S.flashOn) S.battery = Math.max(0, S.battery - dt * (100 / 55) * S.mods.drain); else S.battery = Math.min(100, S.battery + dt * 1.4 * S.mods.charge);
  S.aimedAt = S.flashOn ? input.aim || null : null;
  S.wind = !!input.wind && input.cam === 'prize';
  if (S.cheat && S.cheat.freeze) return fx;
  // versus: the person playing the animatronic asks to move; one move at a time, with a wait between moves
  if (S.vs) {
    const w = S.vs.who, def = CAST[w], at = S.pos[w], to = input.vsMove; S.vs.cd = Math.max(0, S.vs.cd - dt);
    if (to && S.vs.cd <= 0 && at !== 'office' && !S.dead) {
      if (to === 'office') {
        if (def.entry.includes(at)) {
          if (S.seal[at] > 0 || S.aimedAt === at) { leave(S, w, fx, nexts(w, at)[0] || at, true); S.vs.cd = 3; } // a sealed vent or the flashlight pushes you back
          else { S.pos[w] = 'office'; S.offT[w] = 0; fx.push({ type: 'enter', who: w, from: at }); S.vs.cd = 1; }
        }
      } else if (nexts(w, at).includes(to)) { S.pos[w] = to; fx.push({ type: 'move', who: w, from: at, to }); S.vs.cd = def.kind === 'runner' ? 1.2 : def.kind === 'crawler' ? 2 : 2.6; }
    }
  }
  // Golden Abdulla: appears in the hall now and then. Put the mask on, or turn the flashlight off if it was on, and he vanishes. Ignore him and the game ends.
  const g = S.gold, gc = GOLD_CHANCE[Math.min(5, S.night - 1)];
  if (g.state === 'idle') {
    if (gc > 0 && S.hour >= 2 && g.n < 2) { g.wait -= dt; if (g.wait <= 0) { if (grand(S) < gc) { g.state = 'here'; g.t = 0; g.lit = S.flashOn; g.n++; fx.push({ type: 'golden' }); } else g.wait = 40; } }
  } else {
    g.t += dt;
    if (masked || (g.lit && !S.flashOn)) { g.state = 'idle'; g.wait = 90 + grand(S) * 90; fx.push({ type: 'goldengone' }); }
    else if (g.t > 3.5) { if (!S.inv && !revive(S, 'golden', fx)) { S.dead = 'golden'; fx.push({ type: 'kill', who: 'golden' }); return fx; } g.state = 'idle'; g.wait = 90; }
  }
  for (const w of WHO) {
    const def = CAST[w], lvl = Math.min(20, S.lv[w] + (S.lv[w] > 0 ? hb : 0)); if (lvl <= 0 && w !== 'ibrahim') continue;
    const at = S.pos[w];
    if (def.kind === 'puppet') { puppet(S, dt, lvl, fx); continue; }
    if (def.kind === 'runner' && !(S.vs && S.vs.who === w)) { runner(S, w, dt, lvl, input, fx); continue; }
    if (at === 'office') { // inside the office: they strike unless you are masked
      S.offT[w] = (S.offT[w] || 0) + dt;
      if (def.kind === 'nuisance') { S.flashDead = Math.max(S.flashDead, 1.5); if (masked && S.offT[w] > 1.2) leave(S, w, fx, 'main'); else if (S.offT[w] > 14) leave(S, w, fx, 'hall'); continue; }
      if (masked && def.kind !== 'runner') { if (S.offT[w] > 1.0 + rand(S) * 1.2) leave(S, w, fx, def.kind === 'crawler' ? 'ceiling' : 'main'); }
      // strike: night 1 grace and the assist multiplier from settings (1 = normal, 1.25 = a quarter more time before they strike)
      else if (S.offT[w] > (3.4 + (S.night === 1 ? 1.2 : S.night === 2 ? 0 : 0) - Math.min(1.2, lvl * 0.06)) * S.mods.strike) { if (!S.inv) { if (revive(S, w, fx)) continue; S.dead = w; fx.push({ type: 'kill', who: w }); return fx; } }
      continue;
    }
    if (S.vs && S.vs.who === w) continue; // a person moves this one
    S.acc[w] += dt;
    if (S.acc[w] < def.every) continue;
    S.acc[w] = 0;
    if (rand(S) * 20 >= lvl) continue;
    if (def.entry.includes(at)) { // at the door of the office: try to come in
      if (S.seal[at] > 0) { leave(S, w, fx, nexts(w, at)[0], true); continue; } // the vent is sealed: they cannot get in
      if (S.aimedAt === at && rand(S) < 0.7) { leave(S, w, fx, nexts(w, at)[0], true); continue; } // the light pushes them back
      if (S.night <= 2 && (S.pos.wSherbet === 'hall' || WHO.some((o) => o !== w && S.pos[o] === 'office' && CAST[o].kind !== 'nuisance'))) continue; // nights 1-2: one real threat at a time, never two kill clocks together
      S.pos[w] = 'office'; S.offT[w] = 0; fx.push({ type: 'enter', who: w, from: at }); continue;
    }
    const n = toward(w, at, S); if (n) { S.pos[w] = n; fx.push({ type: 'move', who: w, from: at, to: n }); }
  }
  return fx;
}

function leave(S, w, fx, to, pushed) { const from = S.pos[w]; S.pos[w] = to; S.offT[w] = 0; S.acc[w] = -3; fx.push({ type: pushed ? 'pushed' : 'leave', who: w, from, to }); }

function runner(S, w, dt, lvl, input, fx) { // wSherbet: runs the hallway; the flashlight is the answer, the mask is not
  const at = S.pos[w];
  if (at === 'hall') {
    S.runT[w] = (S.runT[w] || 0) + dt;
    if (S.aimedAt === 'hall') S.hold[w] = (S.hold[w] || 0) + dt; else S.hold[w] = Math.max(0, (S.hold[w] || 0) - dt * 0.5);
    if (S.hold[w] > 1.0) { S.pos[w] = 'parts'; S.runT[w] = 0; S.hold[w] = 0; S.acc[w] = -6; fx.push({ type: 'pushed', who: w, from: 'hall', to: 'parts' }); return; }
    if (S.runT[w] > 4.6) { if (!S.inv && !revive(S, w, fx)) { S.dead = w; fx.push({ type: 'kill', who: w }); } else { S.pos[w] = 'parts'; S.runT[w] = 0; } }
    return;
  }
  S.acc[w] += dt; if (S.acc[w] < CAST[w].every) return; S.acc[w] = 0;
  if (rand(S) * 20 < lvl && !(S.night <= 2 && WHO.some((o) => S.pos[o] === 'office'))) { S.pos[w] = 'hall'; S.runT[w] = 0; fx.push({ type: 'run', who: w }); }
}

function puppet(S, dt, lvl, fx) { // Ibrahim: the music box has to be wound, or he comes
  if (S.boxOut > 0) { // he is out of the box
    S.boxOut += dt; S.pos.ibrahim = S.boxOut > 6 ? 'hall' : 'prize';
    if (S.box > 25 && S.boxOut < 7) { S.boxOut = 0; S.pos.ibrahim = 'prize'; fx.push({ type: 'boxsafe' }); return; }
    if (S.boxOut > 11) { if (!S.inv && !revive(S, 'ibrahim', fx)) { S.dead = 'ibrahim'; fx.push({ type: 'kill', who: 'ibrahim' }); } else { S.boxOut = 0; S.box = 60; } }
    return;
  }
  if (S.wind) S.box = Math.min(100, S.box + dt * 26);
  else S.box = Math.max(0, S.box - dt * (0.55 + lvl * 0.07) * S.mods.box);
  if (S.cheat && S.cheat.box) S.box = 100;
  if (S.box <= 0) { S.boxOut = 0.001; fx.push({ type: 'boxout' }); }
}

/* Lucky Charm (from the shop): the first would-be kill of a night is turned away instead. */
function revive(S, w, fx) { if (S.mods.revive > 0) { S.mods.revive--; if (S.pos[w] === 'office') { S.pos[w] = 'main'; S.offT[w] = 0; S.acc[w] = -6; } fx.push({ type: 'revived', who: w }); return true; } return false; }

/* A pure version of step for the Rust port and for tests: the night goes in as plain data, the next night and the effects come out. */
export function stepJson(S, dt, input) {
  const next = JSON.parse(JSON.stringify(S)); const fx = step(next, dt, input || {});
  return { S: next, fx };
}
