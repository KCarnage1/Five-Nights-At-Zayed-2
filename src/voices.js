/* Character voices: short recorded lines (assets/voice/lines, listed in lines.json) that play when something happens to a character.
 * Idle lines are heard through the cameras. Each character has a short rest between lines so they never talk over each other. */
import { cfg } from './settings.js';
let man = null, loading = null, busy = 0; const last = {};
export function loadVoices() {
  if (!loading) loading = fetch('assets/voice/lines.json').then((r) => (r.ok ? r.json() : {})).then((j) => { man = j; }).catch(() => { man = {}; });
  return loading;
}
export function voice(who, ev, { vol = 1, gap = 6000 } = {}) {
  if (!cfg.voice || !man) return; const list = man[who] && man[who][ev]; if (!list || !list.length) return;
  const now = performance.now(); if (gap && now - (last[who + ev] || 0) < gap) return; if (busy >= 3) return; last[who + ev] = now;
  const a = new Audio('assets/voice/lines/' + list[Math.floor(Math.random() * list.length)] + '.m4a'); a.volume = Math.max(0, Math.min(1, cfg.master / 100 * cfg.sfx / 100 * vol));
  busy++; const done = () => { busy = Math.max(0, busy - 1); }; a.onended = done; a.onerror = done; a.play().catch(done);
}
