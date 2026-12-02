/* Online co-op. The host is the Guard (office, flashlight, mask) and runs the whole night. The guest is the Operator: only they can use
 * the cameras and wind the music box, and they see what the cameras see. Snapshots go to the guest 10 times a second. */
import { createNet, cleanCode, PROTO } from './net.js';
import { nexts, CAST } from './ai.js';
import { vsInit, guestWalk } from './vswalk.js';
import { roomAt } from './walk.js';
/* Versus: the host is still the Guard; the guest plays one animatronic and moves it room by room, with a wait between moves. */
const VS_WHO = ['toyZayed', 'toyBubbles', 'toyTaffy', 'toySherbet', 'wZayed', 'wBubbles', 'wTaffy', 'wSherbet', 'gelly', 'bidoof'];
const PLACE_NAME = { office: 'The office', ceiling: 'The ceiling', hall: 'The hallway', ventL: 'Left vent', ventR: 'Right vent' };

const PLACES = new Set(['stage', 'main', 'game', 'prize', 'partyL', 'partyR', 'parts', 'kids', 'ceiling', 'hall', 'ventL', 'ventR', 'office']);
const PINGS = { mask: 'Mask on!', hall: 'Light the hallway!', left: 'Left vent!', right: 'Right vent!', wind: 'Wind the music box!', ok: 'Got it', thx: 'Nice!' };

export function initCoop(ctx) {
  const { G, $, esc, toast, Snd } = ctx;
  const net = createNet(); G.net = net;
  let acc = 0, pendingFx = [], inpT = 0, lastInp = '', lobbyNight = 1, started = false, lobbyMode = 'coop', vsPick = 'toyBubbles', vsTimer = 0;
  const screen = (html) => { const s = $('#screen'); s.hidden = false; s.className = 'screen'; s.innerHTML = html; return s; };
  let modeHook = null;
  const back = () => { leave(); ctx.home(); };

  function vsOff() { clearInterval(vsTimer); vsTimer = 0; const v = $('#vsp'); if (v) v.remove(); document.body.classList.remove('vs-guest'); }
  function leave() { vsOff(); net.send('leave', 1); setTimeout(() => net.close(), 60); G.coop = null; G.guest = false; started = false; document.body.classList.remove('coop-guest', 'coop-host'); const p = $('#partner'); if (p) p.hidden = true; const k = $('#pings'); if (k) k.hidden = true; }

  function menu() {
    screen(`<div class="panel"><h2>Online co-op</h2><p>Two players, one night. The <b>Guard</b> holds the office: flashlight and mask. The <b>Operator</b> has the cameras and the music box. Neither of you can do the other's job, so talk (use the quick messages).</p>
      <div class="btnrow"><button class="pri" id="chost">Host a game</button><button id="cjoin">Join a game</button><button id="cbk">Back</button></div>
      <p class="hint">Peer-to-peer: the game goes straight between you. A small matchmaking server only introduces you. If it can't connect, both of you need an internet connection that allows WebRTC.</p></div>`);
    $('#chost').onclick = hostLobby; $('#cjoin').onclick = () => joinLobby(); $('#cbk').onclick = ctx.home;
  }

  async function hostLobby() {
    screen(`<div class="panel"><h2>Hosting</h2><p id="cstat" class="pulse">Opening a room…</p></div>`);
    try { await net.host(); } catch (e) { return fail(net.error || 'Could not open a room.'); }
    const render = () => {
      const link = location.origin + location.pathname + '?join=' + net.code; const on = net.state === 'connected';
      screen(`<div class="panel"><h2>Hosting</h2><p>Room code</p><div class="code">${net.code}</div>
        <div class="btnrow"><button id="ccopy">Copy code</button><button id="clink">Copy invite link</button></div>
        <p id="cstat" class="${on ? '' : 'pulse'}">${on ? 'Partner connected · ' + Math.max(1, net.ping) + ' ms' : 'Waiting for your partner…'}</p>
        <div class="row"><label for="cn">Night</label><select id="cn">${[1, 2, 3, 4, 5, 6].map((n) => `<option value="${n}" ${n === lobbyNight ? 'selected' : ''} ${n > ctx.unlocked() ? 'disabled' : ''}>Night ${n}</option>`).join('')}</select></div>
        <div class="row"><label for="cm">Mode</label><select id="cm"><option value="coop" ${lobbyMode === 'coop' ? 'selected' : ''}>Co-op: your friend runs the cameras</option><option value="versus" ${lobbyMode === 'versus' ? 'selected' : ''}>Versus: your friend plays an animatronic</option></select></div>
        <div class="btnrow"><button class="pri" id="cgo" ${on ? '' : 'disabled'}>Start night</button><button id="cbk">Leave</button></div></div>`);
      $('#ccopy').onclick = () => copy(net.code); $('#clink').onclick = () => copy(link); $('#cn').onchange = (e) => { lobbyNight = +e.target.value; }; $('#cm').onchange = (e) => { lobbyMode = e.target.value === 'versus' ? 'versus' : 'coop'; net.send('mode', { mode: lobbyMode }); }; $('#cbk').onclick = back;
      $('#cgo').onclick = () => { const seed = (Date.now() & 0xffff) + 1; net.send('start', { night: lobbyNight, seed, mode: lobbyMode, who: vsPick }); begin(lobbyNight, seed, 'host', lobbyMode, vsPick); };
    };
    render(); const off = net.onState((st, err) => { if (G.mode === 'play' || !net.role) return; if (st === 'connected') { net.send('hello', {}); net.send('mode', { mode: lobbyMode }); render(); } if (st === 'lost') { toast(err || 'Partner left'); net.reopen(); render(); } if (st === 'error') { off(); fail(err); } });
    const tick = setInterval(() => { if (!net.role || G.mode === 'play') { clearInterval(tick); return; } const el = $('#cstat'); if (el && net.state === 'connected') el.textContent = 'Partner connected · ' + Math.max(1, net.ping) + ' ms'; }, 1000);
  }

  function joinLobby(code = '') {
    screen(`<div class="panel"><h2>Join a game</h2><div class="row"><label for="cc">Room code</label><input id="cc" class="sm code-in" maxlength="5" autocomplete="off" autocapitalize="characters" value="${esc(code)}" placeholder="ABCDE"></div><p id="cstat"></p>
      <div class="btnrow"><button class="pri" id="cj">Join</button><button id="cbk">Back</button></div></div>`);
    const inp = $('#cc'); inp.oninput = () => { inp.value = cleanCode(inp.value); }; $('#cbk').onclick = menu; inp.focus();
    const go = async () => {
      const el = $('#cstat'); el.className = 'pulse'; el.textContent = 'Connecting…'; $('#cj').disabled = true;
      try { await net.join(inp.value); } catch (e) { el.className = ''; el.textContent = net.error || 'Could not connect.'; $('#cj').disabled = false; return; }
      screen(`<div class="panel"><h2>Connected</h2><p id="vsInfo">You are the <b>Operator</b>: cameras and the music box.</p><div class="row" id="vsPick" hidden><label for="vsSel">Your animatronic</label><select id="vsSel">${VS_WHO.map((w) => `<option value="${w}" ${w === vsPick ? 'selected' : ''}>${esc(ctx.NAMES[w])}</option>`).join('')}</select></div><p class="pulse" id="cstat">Waiting for the host to start the night…</p><div class="btnrow"><button id="cbk">Leave</button></div></div>`); const vi = $('#vsInfo'), vp = $('#vsPick'), showMode = () => { const vs = lobbyMode === 'versus'; if (vp) vp.hidden = !vs; if (vi) vi.innerHTML = vs ? 'Versus: you play an <b>animatronic</b>. Pick one, then get into the guard\'s office.' : 'You are the <b>Operator</b>: cameras and the music box.'; }; showMode(); net.send('pick', { who: vsPick }); if ($('#vsSel')) $('#vsSel').onchange = (e) => { vsPick = VS_WHO.includes(e.target.value) ? e.target.value : vsPick; net.send('pick', { who: vsPick }); }; modeHook = showMode; $('#cbk').onclick = back;
    };
    $('#cj').onclick = go; inp.onkeydown = (e) => { if (e.key === 'Enter') go(); };
    if (code.length === 5) go();
  }
  const fail = (msg) => { net.close(); screen(`<div class="panel"><h2>Could not connect</h2><p>${esc(msg)}</p><div class="btnrow"><button class="pri" id="cr">Try again</button><button id="cbk">Back</button></div></div>`); $('#cr').onclick = menu; $('#cbk').onclick = ctx.home; };
  const copy = (t) => { try { navigator.clipboard.writeText(t); toast('Copied'); } catch (e) { toast(t); } };

  /* ---- starting and syncing a night ---- */
  function begin(night, seed, role, mode = 'coop', who = 'toyBubbles') {
    const versus = mode === 'versus' && VS_WHO.includes(who); started = true; G.coop = { role, versus, who, vsMove: null, vsReq: null, walk: false, remote: { cam: null, wind: false }, partnerCam: null }; G.guest = role === 'guest'; vsOff();
    document.body.classList.toggle('coop-guest', G.guest); document.body.classList.toggle('coop-host', !G.guest);
    ctx.startNight(night, { seed, coop: role, label: (versus ? 'Versus' : 'Co-op') + ' · Night ' + night, vs: versus ? who : undefined, levels: versus ? { [who]: 5 } : undefined });
    if (versus && G.S) vsInit(G.S, G);
    if (G.guest && versus && !matchMedia('(pointer:coarse)').matches) { G.coop.walk = true; G.S.vs.walk = true; G.cam = null; $('#camUI').hidden = true; document.body.classList.add('vs-guest'); vsTimer = setInterval(vsPanel, 150); net.send('wm', { walk: true }); }
    else if (G.guest) { G.cam = versus ? (ctx.CAMS[CAST[who].home] ? CAST[who].home : 'stage') : (G.camLast || 'stage'); $('#camUI').hidden = false; ctx.selectCam(G.cam); if (versus) { document.body.classList.add('vs-guest'); vsTimer = setInterval(vsPanel, 150); } }
    setPanels();
  }
  function setPanels() {
    let p = $('#partner'); if (!p) { p = document.createElement('div'); p.id = 'partner'; $('#hud').appendChild(p); } p.hidden = false; p.textContent = G.guest ? (G.coop.versus ? 'You: ' + ctx.NAMES[G.coop.who] : 'Guard: holding the office') : (G.coop.versus ? 'Animatronic: ' + ctx.NAMES[G.coop.who] : 'Operator: connecting…');
    let k = $('#pings'); if (!k) { k = document.createElement('div'); k.id = 'pings'; document.body.appendChild(k); k.addEventListener('pointerdown', (e) => { const b = e.target.closest('button'); if (b) { e.stopPropagation(); sendPing(b.dataset.k); } }); }
    k.hidden = false; k.innerHTML = Object.entries(PINGS).map(([id, t]) => `<button data-k="${id}">${t}</button>`).join('');
  }
  const sendPing = (id) => { if (!PINGS[id]) return; net.send('chat', id); Snd.click(); ctx.say('You: ' + PINGS[id], 1500); };

  net.on('start', (d) => { if (net.role !== 'guest' || !d) return; begin(+d.night || 1, +d.seed || 1, 'guest', d.mode === 'versus' ? 'versus' : 'coop', VS_WHO.includes(d.who) ? d.who : 'toyBubbles'); });
  net.on('mode', (d) => { if (net.role === 'guest' && d) { lobbyMode = d.mode === 'versus' ? 'versus' : 'coop'; if (modeHook) modeHook(); } });
  net.on('pick', (d) => { if (net.role === 'host' && d && VS_WHO.includes(d.who)) { vsPick = d.who; net.send('mode', { mode: lobbyMode }); } }); // the guest's pick doubles as "I am ready": answer with the mode, in case the first one arrived before the guest was listening
  net.on('mv', (d) => { if (G.coop && !G.guest && G.coop.versus && !G.coop.walk && d && typeof d.to === 'string' && PLACES.has(d.to)) G.coop.vsMove = d.to; });
  net.on('wm', (d) => { if (G.coop && !G.guest && G.coop.versus && d && G.S && G.S.vs) { G.coop.walk = !!d.walk; G.S.vs.walk = !!d.walk; G.coop.vsReq = null; G.coop.vsMove = null; if (d.walk) vsInit(G.S, G), G.S.vs.walk = true; } });
  net.on('wp', (d) => { if (G.coop && !G.guest && G.coop.walk && d && Number.isFinite(d.x) && Number.isFinite(d.z) && Number.isFinite(d.yaw) && Math.abs(d.x) < 40 && Math.abs(d.z) < 60) G.coop.vsReq = { x: d.x, z: d.z, yaw: d.yaw, sprint: !!d.sprint }; }); // step() checks that the move is possible
  net.on('hello', (d) => { if (d && d.v !== undefined && d.v !== PROTO) toast('Your partner has a different game version. Update both.'); });
  net.on('chat', (id) => { if (PINGS[id]) { ctx.say((G.guest ? 'Guard' : 'Operator') + ': ' + PINGS[id], 2600); Snd.chime(); } });
  net.on('inp', (d) => { if (!G.coop || G.guest || !d) return; G.coop.remote.cam = d.cam && ctx.CAMS[d.cam] ? d.cam : null; G.coop.remote.wind = !!d.wind; G.coop.partnerCam = G.coop.remote.cam; });
  /* Everything from the other player is checked before it touches the game: only known fields, known characters and known places. */
  const NUM = ['t', 'hour', 'box', 'boxOut', 'battery', 'flashDead', 'mask'], FX = new Set(['move', 'enter', 'run', 'pushed', 'boxout', 'boxsafe', 'revived', 'kill', 'win', 'leave', 'seal', 'unseal', 'golden', 'goldengone']), num = (v) => (typeof v === 'number' && Number.isFinite(v) ? v : null);
  function takeSnap(d) {
    const s = d.s || {}, S = G.S;
    for (const k of NUM) { const v = num(s[k]); if (v !== null) S[k] = v; }
    if (Array.isArray(s.seal)) { S.seal.ventL = s.seal[0] ? 5 : 0; S.seal.ventR = s.seal[1] ? 5 : 0; } if (S.vs && num(s.vcd) !== null) S.vs.cd = s.vcd;
    if (Array.isArray(s.vw) && S.vs && s.vw.length === 5 && s.vw.every((n) => Number.isFinite(n))) { S.vs.hx = s.vw[0]; S.vs.hz = s.vw[1]; S.vs.stam = s.vw[3]; S.vs.stun = s.vw[4]; if (S.vs.hz !== undefined && !G.coop.walk) { S.vs.x = s.vw[0]; S.vs.z = s.vw[1]; } }
    if (typeof s.flashOn === 'boolean') S.flashOn = s.flashOn; if (typeof s.won === 'boolean') S.won = s.won;
    S.aimedAt = typeof s.aimedAt === 'string' && PLACES.has(s.aimedAt) ? s.aimedAt : null; S.dead = typeof s.dead === 'string' && ctx.NAMES[s.dead] ? s.dead : null;
    if (s.pos && typeof s.pos === 'object') for (const w of Object.keys(ctx.NAMES)) if (typeof s.pos[w] === 'string' && PLACES.has(s.pos[w])) S.pos[w] = s.pos[w];
    if (d.from && typeof d.from === 'object') for (const w of Object.keys(ctx.NAMES)) if (typeof d.from[w] === 'string' && PLACES.has(d.from[w])) G.from[w] = d.from[w];
    const fx = Array.isArray(d.fx) ? d.fx.slice(0, 40).filter((f) => f && FX.has(f.type) && (f.who === undefined || ctx.NAMES[f.who]) && (f.from === undefined || PLACES.has(f.from)) && (f.to === undefined || PLACES.has(f.to))) : [];
    if (fx.length) ctx.apply(fx);
  }
  net.on('snap', (d) => { if (G.guest && G.S && d && typeof d === 'object') takeSnap(d); });
  net.onState((st, err) => {
    if (st === 'lost' && !started && net.role === 'guest' && G.mode !== 'play') { toast(err || 'The host left'); G.coop = null; G.guest = false; net.close(); ctx.leaveToMenu('The host closed the room.'); return; } // host left before the night started
    if (st !== 'lost' || !started) return; started = false;
    if (G.guest) { toast(err || 'The host left'); G.coop = null; G.guest = false; G.cam = null; ctx.leaveToMenu('The host disconnected. The night ended.'); net.close(); }
    else if (G.coop) { toast('Your partner left. The cameras are yours again.'); G.coop = null; document.body.classList.remove('coop-host'); const p = $('#partner'); if (p) p.hidden = true; const k = $('#pings'); if (k) k.hidden = true; net.reopen(); const rt = $('#rt'); if (rt && (G.mode === 'dead' || G.mode === 'won')) { rt.textContent = 'Play again (solo)'; rt.onclick = () => ctx.startNight(G.S.night, {}); } }
  });

  /* every frame */
  function hostTick(dt, fx) {
    if (!G.coop || G.guest) return; pendingFx.push(...fx); acc += dt;
    const p = $('#partner'); if (p) p.textContent = G.coop.versus ? 'Animatronic: ' + ctx.NAMES[G.coop.who] + ' · ' + (ctx.CAMS[G.S.pos[G.coop.who]] ? ctx.CAMS[G.S.pos[G.coop.who]].name : G.S.pos[G.coop.who]) : G.coop.partnerCam ? 'Operator watching: ' + ctx.CAMS[G.coop.partnerCam].name : 'Operator: cameras down';
    if (acc >= 0.1) { acc = 0; const S = G.S; net.send('snap', { s: { t: S.t, hour: S.hour, pos: S.pos, box: S.box, boxOut: S.boxOut, battery: S.battery, flashOn: S.flashOn, flashDead: S.flashDead, mask: S.mask, aimedAt: S.aimedAt, dead: S.dead, won: S.won, seal: [S.seal.ventL > 0 ? 1 : 0, S.seal.ventR > 0 ? 1 : 0], vcd: S.vs ? S.vs.cd : 0, vw: S.vs && S.vs.walk ? [+S.vs.x.toFixed(2), +S.vs.z.toFixed(2), +S.vs.yaw.toFixed(2), +S.vs.stam.toFixed(2), +S.vs.stun.toFixed(2)] : 0 }, from: G.from, fx: pendingFx }); pendingFx = []; }
  }
  function guestTick(dt) {
    if (!G.guest) return; if (G.coop && G.coop.versus && G.coop.walk) { guestWalk(G, dt, (m) => net.send('wp', m)); return; } inpT += dt; const cur = JSON.stringify({ cam: G.cam, wind: !!G.wind });
    if (cur !== lastInp || inpT > 0.4) { lastInp = cur; inpT = 0; net.send('inp', { cam: G.cam, wind: !!G.wind }); }
  }
  /* walking mode: a small status box. The 3D view and the controls are the game's own (main.js) */
  function walkPanel(S, w, at) {
    let p = $('#vsp'); if (!p) { p = document.createElement('div'); p.id = 'vsp'; document.body.appendChild(p); p.addEventListener('pointerdown', (e) => { const b = e.target.closest('button[data-sw]'); if (b) { e.stopPropagation(); setWalk(false); } }); }
    const v = S.vs, nm = (n) => (ctx.CAMS[n] && ctx.CAMS[n].name) || PLACE_NAME[n] || n, aim = S.aimedAt === 'hall' ? 'the hall' : S.aimedAt === 'ventL' ? 'the left vent' : S.aimedAt === 'ventR' ? 'the right vent' : '';
    const guard = [S.mask > 0.75 ? 'MASK ON' : 'no mask', S.flashOn ? 'light on' + (aim ? ' toward ' + aim : '') : 'light off', S.seal.ventL > 0 ? 'left vent SEALED' : '', S.seal.ventR > 0 ? 'right vent SEALED' : ''].filter(Boolean).join(' · ');
    const room = nm(roomAt(v.x, v.z) || at), route = def => (def.entry.includes('hall') ? 'the hallway' : def.entry.map((n) => nm(n)).join(' or ')), way = CAST[w].entry.length ? route(CAST[w]) : '';
    p.innerHTML = `<b>You are ${esc(ctx.NAMES[w])}</b><span>${esc(room)}</span><small>Guard: ${esc(guard)}</small><small>Your way into the office: ${esc(way)}. WASD to walk, mouse to look (click the picture first), Shift to sprint. ${v.stun > 0 ? 'DAZZLED by the light!' : ''}</small><i><u style="width:${Math.round(Math.max(0, Math.min(1, v.stam / 2.5)) * 100)}%"></u></i><button class="sm" data-sw="1">Use buttons instead</button>`;
  }
  function setWalk(on) { G.coop.walk = on; if (G.S && G.S.vs) { G.S.vs.walk = on; if (on) vsInit(G.S, G), G.S.vs.walk = true; } net.send('wm', { walk: on }); const p = $('#vsp'); if (p) p.remove(); if (on) { G.cam = null; $('#camUI').hidden = true; } else { const w = G.coop.who; G.cam = ctx.CAMS[CAST[w].home] ? CAST[w].home : 'stage'; $('#camUI').hidden = false; ctx.selectCam(G.cam); } }
  /* the animatronic player's controls: where you are, where you can go, and what the guard is doing */
  function vsPanel() {
    const S = G.S; if (!S || !S.vs || !G.guest || !G.coop) return; const w = G.coop.who, at = S.pos[w], def = CAST[w], cd = S.vs.cd;
    if (G.coop.walk) { walkPanel(S, w, at); return; }
    let p = $('#vsp'); if (!p) { p = document.createElement('div'); p.id = 'vsp'; document.body.appendChild(p); p.addEventListener('pointerdown', (e) => { const b = e.target.closest('button[data-mv]'); if (b && !b.disabled) { e.stopPropagation(); net.send('mv', { to: b.dataset.mv }); Snd.click(); } }); }
    const nm = (n) => (ctx.CAMS[n] && ctx.CAMS[n].name) || PLACE_NAME[n] || n, aim = S.aimedAt === 'hall' ? 'the hall' : S.aimedAt === 'ventL' ? 'the left vent' : S.aimedAt === 'ventR' ? 'the right vent' : '';
    const guard = [S.mask > 0.75 ? 'MASK ON' : 'no mask', S.flashOn ? 'light on' + (aim ? ' toward ' + aim : '') : 'light off', S.seal.ventL > 0 ? 'left vent SEALED' : '', S.seal.ventR > 0 ? 'right vent SEALED' : ''].filter(Boolean).join(' · ');
    const off = cd > 0 ? 'disabled' : '', moves = at === 'office' ? '<em>You are in the office. Hold on: the guard has to be caught without the mask.</em>' : nexts(w, at).map((n) => `<button data-mv="${n}" ${off}>${esc(nm(n))}</button>`).join('') + (def.entry.includes(at) ? `<button data-mv="office" class="go" ${off}>GO FOR THE OFFICE</button>` : '');
    p.innerHTML = `<b>You are ${esc(ctx.NAMES[w])}</b><span>${esc(nm(at))}</span><small>Guard: ${esc(guard)}</small><div class="mv">${moves}</div><i><u style="width:${Math.round((1 - Math.min(1, cd / 3)) * 100)}%"></u></i>`;
    if (ctx.CAMS[at] && G.cam !== at) ctx.selectCam(at);
  }
  function again() { if (!G.coop || G.guest || !G.S) return; const night = G.S.night, seed = (Date.now() & 0xffff) + 1, mode = G.coop.versus ? 'versus' : 'coop', who = G.coop.who; net.send('start', { night, seed, mode, who }); begin(night, seed, 'host', mode, who); }
  return { again, menu, hostLobby, joinLobby, hostTick, guestTick, sendPing, net, leave, active: () => !!G.coop };
}
