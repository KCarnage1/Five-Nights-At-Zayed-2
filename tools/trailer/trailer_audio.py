import numpy as np, subprocess, wave, os
SR = 44100; DUR = 38.5; N = int(SR * DUR); rng = np.random.default_rng(7)
L = np.zeros(N); R = np.zeros(N)
def t_(a, b): return np.arange(int(a * SR), min(N, int(b * SR)))
def put(sig, at, vol=1.0, pan=0.0):
    i = int(at * SR); sig = np.asarray(sig, dtype=np.float64)
    j = min(N, i + len(sig)); 
    if j <= i: return
    s = sig[:j - i] * vol; L[i:j] += s * (1 - max(0, pan)); R[i:j] += s * (1 + min(0, pan))
def env(n, a=0.01, d=0.2): e = np.ones(n); na = int(a * SR); e[:na] = np.linspace(0, 1, max(1, na)); nd = int(d * SR); e[-nd:] *= np.linspace(1, 0, nd) if nd < n else 1; return e
def tone(f, dur, vol=1.0, a=0.01, d=0.2, harm=()):
    t = np.arange(int(dur * SR)) / SR; s = np.sin(2 * np.pi * f * t)
    for h, v in harm: s += v * np.sin(2 * np.pi * f * h * t)
    return s * env(len(t), a, d) * vol
def noise(dur, vol=1.0, a=0.01, d=0.2, lp=None):
    x = rng.standard_normal(int(dur * SR))
    if lp: k = max(1, int(SR / lp)); x = np.convolve(x, np.ones(k) / k, mode='same') * 3
    return x * env(len(x), a, d) * vol
def mx(*a):
    n = max(len(x) for x in a); o = np.zeros(n)
    for x in a: o[:len(x)] += x
    return o
def decay(sig, rate): t = np.arange(len(sig)) / SR; return sig * np.exp(-t * rate)
def load(path, start=0, dur=None, lowpass=None):
    cmd = ['ffmpeg', '-v', 'error', '-ss', str(start)] + (['-t', str(dur)] if dur else []) + ['-i', path, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-']
    x = np.frombuffer(subprocess.run(cmd, capture_output=True).stdout, dtype=np.float32).astype(np.float64)
    if lowpass: k = max(1, int(SR / lowpass)); x = np.convolve(x, np.ones(k) / k, mode='same')
    return x
V = '/home/user/fnaz-diner-unity/Assets/Resources/Voice/'
# ---- bed: drone that tightens as the trailer goes on --------------------------------------------------------------
t = np.arange(N) / SR; tension = np.clip(t / 29, 0, 1) ** 1.4
drone = (np.sin(2 * np.pi * 55 * t) * .5 + np.sin(2 * np.pi * 55.6 * t) * .4 + np.sin(2 * np.pi * 110.3 * t) * .12 * (1 + tension) + np.sin(2 * np.pi * (220 + 40 * tension) * t) * .02 * tension)
drone *= (0.10 + 0.12 * tension) * np.where(t < 29.45, 1, 0.0)
hiss = np.convolve(rng.standard_normal(N), np.ones(30) / 30, mode='same') * 0.04 * (0.3 + tension) * np.where(t < 29.45, 1, 0.0)
L += drone + hiss; R += drone * .96 + hiss * .9
# ---- 0-5 s: phone rings, then the phone guy ------------------------------------------------------------------------
for k in (0.6, 1.5):
    ring = (np.sin(2 * np.pi * 1400 * np.arange(int(.35 * SR)) / SR) + np.sin(2 * np.pi * 1700 * np.arange(int(.35 * SR)) / SR)) * .5
    ring *= (np.sin(2 * np.pi * 22 * np.arange(len(ring)) / SR) > 0) * 0.8 + .2; put(ring * env(len(ring), .01, .05), k, .22)
put(load(V + 'phone1.mp3', 0, 2.6, lowpass=5200), 2.4, .55)
# ---- 5-11 s: walking, curtain -------------------------------------------------------------------------------------
def step(vol=1.0, rate=1.0): return mx(decay(noise(.18, 1, .002, .1, lp=600), 18) * vol, decay(tone(70 * rate, .2, 1, .001, .1), 22) * vol * .8)
for k in np.arange(5.4, 10.6, .62): put(step(.5), k, 1, pan=0.1 * np.sin(k))
put(noise(.9, .7, .15, .35, lp=3000) * np.sin(np.linspace(0, np.pi, int(.9 * SR))), 9.0, .5)      # curtain swish
for k in (10.0, 10.5): put(decay(tone(90, .5, 1, .001, .2, ((2, .4),)), 14), k, .5)                  # something pushes from behind it
# ---- 11-17 s: the Camel ---------------------------------------------------------------------------------------------
put(decay(tone(45, 1.6, 1, .01, .8, ((2, .5), (3, .3))), 3), 11.2, .55)
put(load(V + 'zayed2.mp3', 0, 2.4), 11.35, .9, pan=-.3)
for k in np.arange(13.15, 14.2, .26): put(step(.9, .8), k, 1, pan=-.3 + (k - 13.1) * .3)
for k in np.arange(15.95, 16.4, .22): put(step(1.0, .8), k, 1, pan=.1)
put(decay(tone(60, 1.2, 1, .002, .5, ((2, .6),)), 5), 14.95, .6)                                      # sting when he's suddenly closer
# ---- 16.6-19.5 s: sprint, door slam, power fault -----------------------------------------------------------------
for k in np.arange(16.6, 19.4, .30): put(step(.9, 1.1), k, 1, pan=.05 * np.sin(k * 3))
put(noise(2.7, .3, .3, .5, lp=2500) * (0.5 + 0.5 * np.sin(np.arange(int(2.7 * SR)) / SR * 14)), 16.6, .7)   # ragged breathing
put(mx(decay(noise(.7, 1, .002, .3, lp=900), 6), decay(tone(50, .8, 1, .001, .4), 5) * 1.3), 19.55, 1.0)      # door slam
sw = np.arange(int(1.6 * SR)) / SR; put(np.sin(2 * np.pi * (500 * np.exp(-sw * 2.0) + 30) * sw) * np.exp(-sw * 1.1), 20.15, .8)  # power dies
alarm = np.arange(int(1.9 * SR)) / SR; put(np.sin(2 * np.pi * 220 * alarm) * (np.sin(2 * np.pi * 3 * alarm) > 0) * .22 * env(len(alarm), .01, .3), 20.4, .45)
for i, k in enumerate(np.linspace(20.8, 21.9, 14)): put(tone(500 + i * 60, .06, 1, .002, .03), k, .22)        # hold-to-reset ticks
put(tone(880, .5, 1, .005, .35, ((2, .3),)), 21.95, .25)
# ---- 22.5-25 s: generator boot --------------------------------------------------------------------------------------
gb = np.arange(int(2.5 * SR)) / SR; sweep = np.sin(2 * np.pi * np.cumsum(35 + 140 * (gb / 2.5) ** 2) / SR); sweep *= (0.2 + gb / 2.5) * env(len(gb), .2, .05)
put(sweep, 22.5, .5); put(noise(2.5, .5, .3, .05, lp=1500) * (gb / 2.5), 22.5, .35)
put(mx(decay(tone(38, 1.8, 1, .001, 1.0, ((2, .7), (3, .5), (5, .3))), 2.2), decay(noise(1.2, 1, .001, .5, lp=1200), 3)), 24.9, 1.0)   # the blackout hit
# ---- 25-29.4 s: heartbeat, the Falcon ----------------------------------------------------------------------------
def beat(): return decay(tone(52, .35, 1, .002, .25), 14)
tt = 25.2; rate = 1.0
while tt < 29.3: put(beat(), tt, .85); put(beat(), tt + .21, .6); rate = 1.0 + (tt - 25) * .22; tt += 0.95 / rate
put(load(V + 'falcon_guard.mp3'), 26.15, 1.0, pan=.25)
for k in np.arange(26.75, 28.35, .32): put(mx(decay(tone(58, .3, 1, .001, .2, ((2, .6),)), 12) * 1.2, step(1.0, .9)), k, 1)  # heavy footsteps from behind
sh = np.arange(int(.7 * SR)) / SR; put(noise(.7, .5, .1, .3, lp=2500) * np.sin(np.pi * sh / .7), 27.45, .6)          # whip-turn
put(noise(.6, .6, .02, .3, lp=3500) * np.exp(-np.arange(int(.6 * SR)) / SR * 4), 28.4, .7)                                # he vanishes
# ---- jumpscare 28.9 ---------------------------------------------------------------------------------------------------
js = np.arange(int(.62 * SR)) / SR
scream = (rng.standard_normal(len(js)) * .55 + np.sin(2 * np.pi * (780 + 520 * np.sin(js * 38)) * js) * .5 + np.sin(2 * np.pi * 1480 * js) * .35) * np.exp(-js * 3.2)
put(scream, 28.9, 1.0); put(decay(tone(45, .5, 1, .001, .3, ((2, .9), (3, .8))), 7), 28.9, 1.1)
mask = t >= 29.45; L[mask] *= 0.0; R[mask] *= 0.0
# ---- 30.4 on: title, trophy chime, end card ----------------------------------------------------------------------------
put(decay(tone(41, 3.0, 1, .01, 1.2, ((2, .5), (3, .35))), .9), 30.4, .5)
for k, f in enumerate((659.3, 830.6, 987.8, 1318.5)):
    put(decay(tone(f, 1.6, 1, .005, .6, ((2, .25),)), 2.6), 31.5 + k * .09, .24)
put(mx(decay(tone(36, 3.4, 1, .01, 1.4, ((2, .6), (3, .4), (4, .25))), .7), decay(noise(2.5, 1, .01, 1.5, lp=700), 1.1)), 34.2, .8)
for k, f in enumerate((220, 329.6, 440, 554.4)): put(decay(tone(f, 3, 1, .3, 1.2), .9) * .5, 34.4 + k * .2, .09)
# ---- master ----------------------------------------------------------------------------------------------------------
fade = np.clip((DUR - t) / 1.5, 0, 1); L *= fade; R *= fade
m = max(np.abs(L).max(), np.abs(R).max()); L, R = L / m * .9, R / m * .9
pcm = (np.stack([L, R], axis=1) * 32767).astype(np.int16)
with wave.open('/home/user/trailer/audio/trailer.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
print('audio ok', DUR)
