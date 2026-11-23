import numpy as np
from scipy.signal import butter, lfilter
from scipy.io import wavfile
SR=44100; rng=np.random.default_rng(77)
B="/mnt/user-data/outputs/Marginalia/Audio/"
def bp(x,lo,hi,o=2):
    b,a=butter(o,[lo/(SR/2),hi/(SR/2)],btype='band'); return lfilter(b,a,x)
def lp(x,fc,o=2):
    b,a=butter(o,fc/(SR/2),btype='low'); return lfilter(b,a,x)
def tv(d): return np.arange(int(SR*d))/SR
def save(path,sig,loop=False,peak=0.85):
    sig=sig/(np.max(np.abs(sig))+1e-9)*peak
    if not loop:
        fi=int(SR*0.003); sig[:fi]*=np.linspace(0,1,fi)
        fo=int(SR*0.04); sig[-fo:]*=np.linspace(1,0,fo)
    wavfile.write(B+path,SR,(sig*32767).astype(np.int16)); print(path,round(len(sig)/SR,2))
def place(sig,snd,at):
    i=int(SR*at); n=min(len(snd),len(sig)-i)
    if n>0: sig[i:i+n]+=snd[:n]

# ambience loop 20s: low drone + filtered wind, loops by using whole-cycle sines
t=tv(20)
drone=sum(np.sin(2*np.pi*f*t+p)*a for f,p,a in [(55,0,1),(82.5,1,.5),(110,2,.3),(41.25,3,.6)])
wind=lp(rng.standard_normal(len(t)),400)
wind=wind*(0.6+0.4*np.sin(2*np.pi*0.1*t))  # 0.1Hz * 20s = whole cycles
save("Ambience/ambience_loop.wav",drone*0.5+wind*3.0,loop=True,peak=0.6)

# safe room hum 10s
t=tv(10)
hum=np.sin(2*np.pi*120*t)*.5+np.sin(2*np.pi*240*t)*.2+np.sin(2*np.pi*60*t)*.4
save("Ambience/safe_hum.wav",hum*(0.8+0.2*np.sin(2*np.pi*0.5*t)),loop=True,peak=0.4)

# drips
for i,f in enumerate([1400,1900,1100]):
    t=tv(0.5); fr=f*(1+0.8*np.exp(-t*40))
    s=np.sin(2*np.pi*np.cumsum(fr)/SR)*np.exp(-t*25)
    place(s,s*0.3,0.12) if False else None
    save(f"Ambience/drip_0{i+1}.wav",s,peak=0.6)
# creaks
for i,(f0,f1,d) in enumerate([(90,140,1.2),(200,120,0.9),(70,110,1.6)]):
    t=tv(d); f=np.linspace(f0,f1,len(t))+8*np.sin(2*np.pi*13*t)
    saw=((np.cumsum(f)/SR)%1)*2-1
    s=bp(saw+0.3*rng.standard_normal(len(t)),150,1800)*np.sin(np.pi*t/d)
    save(f"Ambience/creak_0{i+1}.wav",s,peak=0.7)

# doors
t=tv(1.0); f=np.linspace(110,170,len(t))+6*np.sin(2*np.pi*17*t)
s=bp((((np.cumsum(f)/SR)%1)*2-1)+0.4*rng.standard_normal(len(t)),180,2000)*np.sin(np.pi*t)**0.7
save("Doors/door_open.wav",s,peak=0.7)
t=tv(0.5); thud=np.sin(2*np.pi*70*t)*np.exp(-t*18)+bp(rng.standard_normal(len(t)),200,1500)*np.exp(-t*30)*0.5
save("Doors/door_close.wav",thud,peak=0.8)
t=tv(0.35); rat=bp(rng.standard_normal(len(t)),400,3000)*(np.exp(-t*40)+np.exp(-(t-0.12)*40)*(t>0.12))
save("Doors/door_locked.wav",rat,peak=0.7)
t=tv(0.7); s=np.zeros(len(t))
place(s,bp(rng.standard_normal(int(SR*.06)),800,6000)*np.exp(-tv(.06)*70),0.0)
place(s,np.sin(2*np.pi*660*tv(.5))*np.exp(-tv(.5)*9)*.5,0.08)
save("Doors/door_unlock.wav",s,peak=0.7)

# UI / events
def chime(freqs,step,dur=0.9):
    t=tv(dur+step*len(freqs)); s=np.zeros(len(t))
    for i,f in enumerate(freqs):
        tt=tv(dur); place(s,(np.sin(2*np.pi*f*tt)+.3*np.sin(2*np.pi*2*f*tt))*np.exp(-tt*4),i*step)
    return s
save("UI/puzzle_solved.wav",chime([523.25,659.25,783.99,1046.5],0.12),peak=0.7)
t=tv(0.6); f=np.linspace(220,110,len(t)); s=np.sign(np.sin(2*np.pi*np.cumsum(f)/SR))*np.exp(-t*5)*.5
save("UI/puzzle_fail.wav",lp(s,1500),peak=0.6)
t=tv(0.5); s=bp(rng.standard_normal(len(t)),2000,8000)*np.sin(np.pi*t/0.5)**2*np.exp(-t*3)
save("UI/note_pickup.wav",s,peak=0.5)
save("UI/key_jingle.wav",chime([1318.5,1568,1976],0.09,0.7),peak=0.7)
save("UI/escape.wav",chime([392,523.25,659.25,783.99,1046.5],0.25,2.0),peak=0.8)
# alarm bell 3s
t=tv(3.0); s=np.zeros(len(t))
for k in range(12):
    tt=tv(0.5); place(s,(np.sin(2*np.pi*880*tt)+.5*np.sin(2*np.pi*1320*tt)+.3*np.sin(2*np.pi*2210*tt))*np.exp(-tt*9),k*0.25)
save("UI/vault_alarm.wav",s,peak=0.9)
# curator alert: low rising growl
t=tv(1.4); f=60+40*(t/1.4)**2; g=np.sign(np.sin(2*np.pi*np.cumsum(f)/SR))*(0.6+0.4*np.sin(2*np.pi*23*t))
s=lp(g,700)*np.sin(np.pi*t/1.4)**0.6+0.15*bp(rng.standard_normal(len(t)),300,2500)*(t/1.4)
save("UI/curator_alert.wav",s,peak=0.85)
