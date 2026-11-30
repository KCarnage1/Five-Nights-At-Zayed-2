/* Admin remote: while a night is running the game sends a short summary of it every 3 seconds, and the admin can send back a few fixed in-game events.
 * Nothing else can be sent, nothing is shown to the admin but the summary, and it all stops when "Show that I am online" is off in Settings. */
import * as Online from './online.js';
import { cfg } from './settings.js';
const num = (v, lo, hi) => Math.max(lo, Math.min(hi, Number(v) || lo));
export function startRemote({ G, WHO, say, apply, earn }) {
  const pid = Online.getPid(); let since = null;
  const live = () => cfg.share && !document.hidden;
  setInterval(() => {
    if (!live()) return; const S = G.S;
    const st = G.mode === 'play' && S ? { g: 2, n: S.night, h: S.hour, b: Math.round(S.battery), x: Math.round(S.box), m: G.mask ? 1 : 0, l: S.flashOn ? 1 : 0, c: G.cam || '', s: [S.seal.ventL > 0 ? 1 : 0, S.seal.ventR > 0 ? 1 : 0], gd: S.gold.state === 'here' ? 1 : 0, p: WHO.map((w) => S.pos[w]).join(',') } : { g: 2 };
    Online.rpc('report_state', { p_id: pid, p_state: st }, 4000).catch(() => {});
  }, 3000);
  function run(c) {
    const S = G.S, a = c.args || {}, playing = G.mode === 'play' && S && !S.dead && !S.won && !G.scareWho && !G.guest;
    if (c.kind === 'msg' && typeof a.text === 'string') say('Message from the admin: ' + a.text.slice(0, 160), 8000);
    else if (c.kind === 'give') { const n = Math.round(num(a.coins, 0, 500)); earn(n); say('A gift from the admin: ' + n + ' coins.', 4000); }
    else if (!playing) return;
    else if (c.kind === 'summon' && WHO.includes(a.who) && a.who !== 'ibrahim') { S.pos[a.who] = 'office'; S.offT[a.who] = 0; apply([{ type: 'enter', who: a.who, from: a.who === 'gelly' || a.who === 'bidoof' ? 'ventL' : 'hall' }]); }
    else if (c.kind === 'speed') { const old = G.speed; G.speed = num(a.mult, 0.5, 3); setTimeout(() => { G.speed = old; }, num(a.sec, 1, 60) * 1000); }
    else if (c.kind === 'blackout') { S.flashDead = Math.max(S.flashDead, num(a.sec || 8, 1, 15)); say('The flashlight died.', 2500); }
    else if (c.kind === 'drain') S.battery = Math.min(S.battery, 8);
    else if (c.kind === 'unwind') S.box = Math.min(S.box, 12);
    else if (c.kind === 'golden' && S.gold.state === 'idle') { S.gold.state = 'here'; S.gold.t = 0; S.gold.lit = S.flashOn; apply([{ type: 'golden' }]); }
  }
  async function poll() {
    if (!live()) return;
    try { const r = await Online.rpc('get_commands', { p_id: pid, p_since: since }, 5000); if (r) { if (since !== null) r.cmds.forEach(run); since = r.last; } } catch (e) { /* offline */ }
  }
  poll(); setInterval(poll, 3000);
}
