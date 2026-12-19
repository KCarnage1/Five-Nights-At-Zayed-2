import numpy as np, wave, subprocess
SR=44100; D=10.4; n=int(SR*D); t=np.arange(n)/SR; rng=np.random.default_rng(5)
def seg(a,b,at=.01,rel=.2):
    e=np.zeros(n); i0=int(a*SR); i1=min(n,int(b*SR)); x=np.arange(i1-i0)/SR; e[i0:i1]=np.minimum(1,x/at)*np.exp(-x/rel*3); return e
def lp(x,fc):
    a=np.exp(-2*np.pi*fc/SR); y=np.zeros_like(x); s=0.
    for i in range(len(x)): s=(1-a)*x[i]+a*s; y[i]=s
    return y
mix=np.zeros(n)
# room tone: low hum + air, tension drone grows to 7.0
hum=np.sin(2*np.pi*50*t)*.5+np.sin(2*np.pi*100.3*t)*.2; air=lp(rng.normal(0,1,n),900)*.6
mix+=(hum*.035+air*.03)*(1-0.9*((t>5.5)&(t<6.2)))      # near silence once he stops
drone=(np.sin(2*np.pi*43*t)+.6*np.sin(2*np.pi*43.6*t)+.3*np.sin(2*np.pi*86.4*t))*(.02+.12*np.clip((t-5.8)/1.4,0,1)**2)*(t<9.7)
mix+=drone
# footsteps: soft padded thuds from the real step schedule (mocap time 1.0.. with a slowdown from 3.0 s into the take)
def clip_to_scene(c):  # inverse of tmap
    if c<=3.0: return c
    dl=1.2; x=dl-np.sqrt(max(0,dl*dl-2*dl*(c-3.0))); return 3.0+x
steps=[]; c=1.55
while c<4.5:
    steps.append(clip_to_scene(c)+1.0); c+=0.56
for i,s in enumerate(steps):
    if s>5.4: break
    amp=0.25+0.75*min(1,(s-1.2)/3.0)
    i0=int(s*SR); L=int(.35*SR); x=np.arange(L)/SR
    thud=np.sin(2*np.pi*(70-30*x*3)*x)*np.exp(-x*22)+lp(rng.normal(0,1,L),700)*np.exp(-x*40)*.6
    creak=np.sin(2*np.pi*(180+40*np.sin(i))*x)*np.exp(-x*8)*.05
    if i0+L<n: mix[i0:i0+L]+=(thud+creak)*amp*.55*(1 if i%2 else .85)
# servo/creak sounds: head tilt 6.0-6.9, arms 7.3-8.4
def servo(a,b,f0,f1,amp):
    i0=int(a*SR); i1=int(b*SR); x=np.linspace(0,1,i1-i0); f=f0+(f1-f0)*x; ph=np.cumsum(f)/SR
    w=(np.sin(2*np.pi*ph)+.4*np.sin(4*np.pi*ph+1)+.15*rng.normal(0,1,i1-i0))*np.sin(np.pi*x)**1.5
    mix[i0:i1]+=w*amp
servo(6.0,6.9,320,520,.045); servo(7.3,8.5,240,430,.06); servo(8.8,9.0,500,300,.05)
# eye ignition: electrical crackle flicker 6.2-7.0, flare at 7.0
cr=lp(rng.normal(0,1,n),6000)*((rng.random(n)>.985)*1.0); cr=lp(cr,3000)*30
mix+=cr*((t>6.2)&(t<7.0))*.06*(0.5+0.5*np.sin(2*np.pi*14*t))
mix+=(np.sin(2*np.pi*(52-20*np.clip(t-7,0,1))*t)*seg(7.0,8.2,.004,.7)*.55+lp(rng.normal(0,1,n),2500)*seg(7.0,7.35,.002,.12)*.3)
# voice (real clip)
v=subprocess.run(["ffmpeg","-v","error","-i","/home/user/fnaz-diner-unity/Assets/Resources/Voice/falcon_guard.mp3","-f","f32le","-ac","1","-ar",str(SR),"-"],capture_output=True).stdout
v=np.frombuffer(v,dtype=np.float32); i0=int(7.6*SR); m=min(len(v),n-i0); mix[i0:i0+m]+=v[:m]/max(.2,np.abs(v).max())*.8
# lunge: whoosh 9.0-9.6, impact slam + scream at 9.6, then ringing
wh=lp(rng.normal(0,1,n),400+np.clip(t-9.0,0,.6).mean()*0)*seg(9.0,9.65,.4,.5)*(t<9.62)*.9
mix+=wh*np.clip((t-9.0)/.6,0,1)
f=500+1400*np.clip((t-9.55)/.4,0,1); ph=np.cumsum(f)/SR; saw=2*(ph%1)-1
mix+=saw*seg(9.58,10.2,.01,.3)*.32+lp(rng.normal(0,1,n),5000)*seg(9.6,9.9,.001,.1)*.6+np.sin(2*np.pi*36*t)*seg(9.6,10.4,.002,.5)*.9
mix+=np.sin(2*np.pi*3200*t)*seg(9.7,10.4,.02,.6)*.03   # tinnitus ring
mix=np.tanh(mix*1.15)*.9
pcm=(mix*32767).astype(np.int16)
with wave.open("audio2.wav","wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
print("ok",len(steps))
