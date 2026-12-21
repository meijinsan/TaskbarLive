"""Stereo mastering and per-frame spectrum for Taskbar Live."""
import wave
import numpy as np

SR = 48000


def times(n):
    return np.arange(n) / SR


def ramp(x):
    u = np.clip(x, 0, 1)
    return u * u * (3 - 2 * u)


def shape(a, seconds, start=.002, end=.035):
    return ramp(a / start) * ramp((seconds - a) / end)


def perceptual(v):
    # Compare 400 ms blocks above the noise floor with an approximate
    # treble shelf and a rolloff below 45 Hz. No normalization on rests.
    block = SR*2//5
    seg = v[:len(v)//block*block].reshape(-1,block,2)
    f = np.fft.rfftfreq(seg.shape[1], 1 / SR)
    eq = (1 + 1.48 * f**4/(f**4 + 1590**4)) * (f*f/(f*f + 40**2))**2
    p = np.sum(abs(np.fft.rfft(seg,axis=1))**2*eq[None,:,None],axis=(1,2))*2 / seg.shape[1]**2
    return 10 * np.log10(p[p > p.mean()*.1].mean()) - .69


def master(out, dst, level=1.10):
    # Linked look-ahead mastering gain. Preserve the attack in both channels.
    out *= level
    block = abs(out).reshape(-1,240,2).max(axis=(1,2))
    g = np.minimum(1,.847/np.maximum(block,.001))
    for k in range(1,len(g)):
        g[k]=min(g[k],g[k-1]+.046)
    for k in reversed(range(len(g)-1)):
        g[k]=min(g[k],g[k+1]+.19)
    gain = np.interp(np.arange(len(out))/240,np.arange(len(g)),np.minimum(g,np.roll(g,1)))
    out *= gain[:,None]
    out *= shape(times(len(out)),len(out)/SR,.003,.29)[:,None]
    assert abs(out).max() < .86
    # Real soundtrack energies for app animation and the trailer's spectrum bars.
    raw = np.pad(out.mean(axis=1), 2048)
    wind = np.hanning(4096)
    spectrum = np.array([np.abs(np.fft.rfft(raw[i:i+4096]*wind))**2 for i in range(0,len(out),800)])
    bins = [2,6,10,15,23,36,59,92,130,184,250,340,488,640,960,1460]
    bands = np.stack([spectrum[:,a:b].sum(axis=1)**.5 for a,b in zip(bins,bins[1:])],axis=1)
    bands = (bands/np.maximum(1,np.percentile(bands,97,axis=0))).clip(0,1)**.66
    for i in range(1,len(bands)):
        bands[i]=np.maximum(bands[i],.865*bands[i-1])
    np.rint(bands*255).astype('u1').tofile(dst.with_suffix('.bands'))
    with wave.open(str(dst),'wb') as f:
        f.setparams((2,2,SR,len(out),'NONE','PCM'))
        f.writeframes(np.rint(out*32767).astype('<i2').tobytes())
