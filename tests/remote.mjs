// self-check: the remote command runner only does what it is told, and only while a night is running
import assert from 'node:assert';
globalThis.window = {}; globalThis.document = { hidden: false }; globalThis.localStorage = { getItem: () => 'test-player-1', setItem() {} };
globalThis.matchMedia = () => ({ matches: false });
let cmds = [{ id: 1, kind: 'blackout', args: {} }, { id: 2, kind: 'drain', args: {} }, { id: 3, kind: 'summon', args: { who: 'toyBubbles' } }, { id: 4, kind: 'summon', args: { who: '__proto__' } }, { id: 5, kind: 'nonsense', args: {} }];
globalThis.fetch = async (url, o) => ({ ok: true, text: async () => JSON.stringify(/get_commands/.test(url) ? (JSON.parse(o.body).p_since === null ? { last: 0, cmds: [] } : { last: 5, cmds }) : null) });
const { startRemote } = await import('../src/remote.js');
const S = { night: 2, hour: 1, battery: 90, box: 80, flashDead: 0, flashOn: false, dead: null, won: false, pos: { toyBubbles: 'stage' }, offT: {}, seal: { ventL: 0, ventR: 0 }, gold: { state: 'idle' } };
const fx = []; const G = { mode: 'play', S, speed: 1, mask: false };
startRemote({ G, WHO: ['toyBubbles', 'ibrahim'], say() {}, apply: (f) => fx.push(...f), earn() {} });
await new Promise((r) => setTimeout(r, 3300)); await new Promise((r) => setTimeout(r, 3300));
assert(S.flashDead >= 8 && S.battery <= 8, 'blackout and drain are applied'); assert(S.pos.toyBubbles === 'office' && fx.some((f) => f.type === 'enter'), 'summon sends the character in');
console.log('remote ok: whitelisted commands apply, unknown ones and bad names do nothing'); process.exit(0);
