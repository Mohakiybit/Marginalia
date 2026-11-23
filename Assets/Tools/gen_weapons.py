import numpy as np
from scipy.signal import butter, lfilter
from scipy.io import wavfile

SR = 44100
rng = np.random.default_rng(2026)
OUT = "/mnt/user-data/outputs/Marginalia/Audio/Weapons/"

def bp(x, lo, hi, order=2):
    b, a = butter(order, [lo/(SR/2), hi/(SR/2)], btype='band')
    return lfilter(b, a, x)

def lp(x, fc, order=2):
    b, a = butter(order, fc/(SR/2), btype='low')
    return lfilter(b, a, x)

def save(name, sig):
    sig = sig / (np.max(np.abs(sig)) + 1e-9) * 0.85
    fi = int(SR*0.003); sig[:fi] *= np.linspace(0, 1, fi)
    fo = int(SR*0.05);  sig[-fo:] *= np.linspace(1, 0, fo)
    wavfile.write(OUT + name, SR, (sig * 32767).astype(np.int16))
    print(name, round(len(sig)/SR, 2), "s")

def tvec(d): return np.arange(int(SR*d))/SR

def place(sig, snd, at):
    i = int(SR*at); n = min(len(snd), len(sig)-i)
    if n > 0: sig[i:i+n] += snd[:n]

# --- Evidence Camera: shutter click + rising charge whine + bright pop
t = tvec(0.8); sig = np.zeros_like(t)
click = lp(rng.standard_normal(int(SR*0.05)), 4000) * np.exp(-np.arange(int(SR*0.05))/SR*120)
place(sig, click*1.0, 0.0); place(sig, click*0.7, 0.07)
tw = tvec(0.35); f = 1800 + 4200*(tw/0.35)
whine = np.sin(2*np.pi*np.cumsum(f)/SR) * np.minimum(tw/0.05, 1) * 0.25
place(sig, whine, 0.1)
tp = tvec(0.4)
pop = bp(rng.standard_normal(len(tp)), 1500, 9000) * np.exp(-tp*18) + np.sin(2*np.pi*90*tp)*np.exp(-tp*20)
place(sig, pop*0.9, 0.45)
save("camera_flash.wav", sig)

# --- Music Box: five plucked tines
t = tvec(2.2); sig = np.zeros_like(t)
for k, (freq, at) in enumerate([(523.25,0.0),(659.25,0.28),(783.99,0.56),(659.25,0.84),(523.25,1.12)]):
    tn = tvec(1.0)
    tone = (np.sin(2*np.pi*freq*tn) + 0.35*np.sin(2*np.pi*freq*2.76*tn)*np.exp(-tn*9)
            + 0.2*np.sin(2*np.pi*freq*5.4*tn)*np.exp(-tn*14)) * np.exp(-tn*5.5)
    tn2 = tvec(0.01); tone[:len(tn2)] += rng.standard_normal(len(tn2))*0.3
    place(sig, tone*0.6, at)
save("music_box.wav", sig)

# --- Mirror raise: airy glass shimmer
t = tvec(0.55)
sig = sum(np.sin(2*np.pi*f*t + rng.uniform(0, 6.28)) * (0.15/(i+1)) for i, f in enumerate([2100, 2950, 3720, 4800]))
sig = sig * np.sin(np.pi*np.clip(t/0.55, 0, 1))**1.5
sig += bp(rng.standard_normal(len(t)), 3000, 9000) * 0.08 * np.sin(np.pi*np.clip(t/0.55, 0, 1))
save("mirror_raise.wav", sig)

# --- Mirror block: glass ping + low thud
t = tvec(1.0)
ping = sum(np.sin(2*np.pi*f*t) * a * np.exp(-t*d) for f, a, d in [(1850,1.0,5),(2650,0.6,7),(3920,0.35,10)])
thud = np.sin(2*np.pi*70*t*(1-0.3*t)) * np.exp(-t*25) * 1.2
sig = ping + thud + bp(rng.standard_normal(len(t)), 800, 6000)*np.exp(-t*40)*0.5
save("mirror_block.wav", sig)

# --- Mirror crack: ticking fractures + falling shards
t = tvec(1.1); sig = np.zeros_like(t)
for at, g in [(0.0,1.0),(0.05,0.7),(0.11,0.8),(0.19,0.5),(0.3,0.4)]:
    c = bp(rng.standard_normal(int(SR*0.04)), 2500, 12000) * np.exp(-np.arange(int(SR*0.04))/SR*160)
    place(sig, c*g, at)
for _ in range(14):
    f = rng.uniform(2500, 7000); at = rng.uniform(0.2, 0.9); tn = tvec(0.25)
    place(sig, np.sin(2*np.pi*f*tn)*np.exp(-tn*rng.uniform(18, 40))*rng.uniform(0.1, 0.3), at)
save("mirror_crack.wav", sig)

# --- Tuning fork: strike click + 440 Hz tone with its inharmonic overtone
t = tvec(3.2)
tone = np.sin(2*np.pi*440*t)*np.exp(-t*1.3) + 0.25*np.sin(2*np.pi*440*6.27*t)*np.exp(-t*14)
beat = 1 + 0.04*np.sin(2*np.pi*3*t)
sig = tone*beat
sig[:int(SR*0.02)] += rng.standard_normal(int(SR*0.02)) * 0.4
save("tuning_fork.wav", sig)
