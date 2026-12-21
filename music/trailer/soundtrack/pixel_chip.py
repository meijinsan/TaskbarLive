"""A small, sample-free chip synth. All sequencer times are quarter notes."""
import numpy as np
from mastering import SR, ramp, perceptual

STEP = 60/128
BEAT = round(STEP * SR)
TAU = 2*np.pi


def _noise():
    # 15-bit shift register clocked by the noise channel.
    state = 1
    values = []
    for _ in range(32767):
        values.append((state & 1)*2 - 1)
        state = (state >> 1) | (((state ^ (state >> 1)) & 1) << 14)
    return np.array(values, dtype=float)


NOISE = _noise()


def pulse(p, duty):
    # Integrate the square wave across a short interval around each edge
    # to tame aliasing on the high notes.
    w = np.empty_like(p)
    w[1:] = np.diff(p)
    w[0] = w[1]
    q = (p - w/2) % 1
    high = np.clip((duty-q)/w, 0, 1) + np.maximum(0, (q+w-1)/w)
    return (high-duty) / np.sqrt(duty*(1-duty))


def triangle(p):
    return (16 - 2*np.abs(np.floor(p*32)%32 - 15.5)) / 15


def dry_voice(kind, p, t):
    # Fixed pulse widths keep the lead timbre stable through the attack.
    # Align the fundamental with the triangle, including at narrow duty.
    if kind == 'square':
        return .61*pulse(p-.0625,.375) + .65*triangle(p+.25)
    if kind == 'clarinet':
        return .39*pulse(p-.125,.25) + .89*triangle(p+.25) + .15*triangle(2*p)
    if kind == 'soft':
        return .94*triangle(p+.25) + .26*pulse(p,.5) + .14*triangle(2*p+.25)
    if kind == 'bass':
        return triangle(p)*1.22 + .32*pulse(p, .5) + .20*pulse(p*2, .25)
    if kind == 'tri':
        return triangle(p)*1.46
    if kind == 'reed':
        return .58*pulse(p,.25) + .48*triangle(p+.25) + .19*triangle(p*2)
    if kind == 'pluck':
        return .64*pulse(p,.125) + .54*triangle(p+.25)
    if kind == 'lead':
        return .82*pulse(p, .25 + .25*ramp((t-.05)/.005)) + .32*triangle(p+.25)
    if kind == 'bell':
        mod = .23*np.sin(2*TAU*p)*np.exp(-11*t)
        return np.rint(12*np.sin(TAU*(p+mod)))/10 + .22*pulse(p,.25)
    if kind == 'drive':
        # A quantized phase-modulated wave, for the solo's sustained bends.
        fm = (.105+.1*np.exp(-12*t))*np.sin(2*TAU*p)
        return np.rint(12*np.tanh(1.8*np.sin(TAU*(p+fm))))/16 + .45*pulse(p,.25)
    if kind == 'saw':
        return np.floor((p%1)*32)/17 - .91 + .65*pulse(p+.5,.5)
    raise ValueError(kind)


class Chip:
    def __init__(self, beats):
        self.end = beats * BEAT
        self.size = self.end + 2*BEAT
        self.music = np.zeros((self.size, 2))
        self.kit = np.zeros_like(self.music)
        self.melody = np.zeros(self.size)
        self.last_release = 0
        self.sends = np.zeros_like(self.music)
        self.duck = np.ones(self.size)

    def put(self, at, x, gain, pan=0, drum=False):
        buf = self.kit if drum else self.music
        i = round(at*BEAT)
        n = min(len(x), self.size-i)
        if n <= 0:
            return
        buf[i:i+n] += x[:n,None] * (gain*np.sqrt([1-pan, 1+pan]))

    def note(self, at, midi, length, gain=.21, kind='lead', pan=0, *,
             bend=(), vibrato=0, decay=0, echo=0, attack=.002):
        # Tracker pitch effects update at 120 Hz, with continuous oscillator phase.
        n = round(length*BEAT)
        t = np.arange(n)/SR
        ticks = np.floor(t*120)/120
        pitch = np.full(n, float(midi))
        if bend:
            pitch += np.interp(ticks/STEP, *zip(*bend))
        if vibrato:
            pitch += vibrato*np.sin(TAU*5.8*ticks)*ramp((ticks-.075)/.14)
        freq = 440*2**((pitch-69)/12)
        p = np.cumsum(freq)/SR
        voice = dry_voice(kind, p, t)
        # Discrete volume steps inside a very short anti-click envelope.
        level = (.78+.22*np.exp(-25*ticks))*np.exp(-decay*ticks)
        env = np.round(31*level)/31 * ramp(t/attack)*ramp((t[-1]-t)/.009)
        x = voice * env
        self.put(at, x, gain, pan)
        if midi >= 50:
            i = round(at*BEAT)
            n = min(len(x), self.size-i)
            self.sends[i:i+n] += x[:n,None] * gain*np.sqrt([1+pan, 1-pan])
        if echo:
            self.put(at+.75, x, gain*echo, .57)
            self.put(at+1.5, x, gain*echo*.48, -.61)

    def melody_note(self, at, midi, beats, kind, gain, *, slide=0):
        """One dry voice, independent of the backing delays and kick pump."""
        start, end = round(at*BEAT), round((at+beats)*BEAT)
        if start < self.last_release or end > self.end or end <= start:
            raise ValueError(f'Overlapping or out-of-range lead at beat {at}')
        self.last_release = end
        t = np.arange(end-start)/SR
        hz = 440 * 2**((midi-69)/12)
        if slide:
            # Two short guitar pickups. Settle at the intended pitch by 60 ms.
            semitones = slide * (1-ramp(t/.06))
            phase = np.cumsum(hz * 2**(semitones/12))/SR
        else:
            phase = t * hz
        tail = t[-1]-t
        env = ramp(t/.005)*ramp(tail/.022)
        env *= (.76+.24*np.exp(-15*t))*np.exp(-(.82 if kind=='soft' else .32)*t)
        self.melody[start:end] = gain * env * dry_voice(kind,phase,t)

    def drum(self, at, name, strength=1, pan=0):
        length, rate, volume, decay = {
            'kick':(.28, 6600, .75, 10), 'snare':(.205, 13200, .315, 17),
            'tom':(.21, 4000, .49, 13), 'hat':(.067, 19500, .155, 43),
            'open':(.185, 18300, .162, 17), 'crash':(.63, 21200, .128, 6),
            'rim':(.079, 8500, .21, 35)
        }[name]
        n = round(SR*length)
        t = np.arange(n)/SR
        bits = NOISE[(np.floor(t*rate).astype(int) + round(at*377)) % len(NOISE)]
        if name == 'kick':
            phase = 49*t + 3.95*(1-np.exp(-47*t)) + .43*(1-np.exp(-940*t))
            x = 1.03*triangle(phase) + .275*pulse(phase,.5) + .31*bits*np.exp(-250*t)
            i = round(at*BEAT)
            self.duck[i:i+n] = np.minimum(self.duck[i:i+n], 1-.36*np.exp(-23*t))
        elif name in ('snare','tom','rim'):
            base = {'snare':185, 'tom':117, 'rim':433}[name]
            phase = base*t + 3.1*(1-np.exp(-65*t))
            noise = {'snare':.93,'tom':.21,'rim':.59}[name]
            x = bits*noise + (1.23-.75*noise)*pulse(phase,.5)*np.exp(-10*t)
        else:
            x = (bits - np.roll(bits,2))*.8
        x *= np.round(31*np.exp(-decay*t))/31 * ramp(t/.0006)*ramp((t[-1]-t)/.009)
        self.put(at,x,volume*strength,pan,True)

    def mix(self, song, start, loudness, pump=1):
        # Short spill between patterns, high frequency rolloff for headphones.
        t = np.arange(self.size)/SR
        # A quiet cross-channel echo widens the high parts. The bass and
        # drum transients stay centred so they survive small mono speakers.
        for delay, side, amount in ((769,0,.171),(1361,1,.175),(5609,0,.081),(8441,1,.086)):
            self.music[delay:,side] += self.sends[:-delay,side]*amount
        x = self.music * self.duck[:,None]**pump + self.kit + self.melody[:,None]
        f = np.fft.rfftfreq(self.size,1/SR)
        eq = (1+(f/9400)**8)**-.5 * (1-.32*f**2/(3300**2+f**2))
        eq *= f**2/(f**2 + 27**2)
        x = np.fft.irfft(np.fft.rfft(x,axis=0)*eq[:,None],n=self.size,axis=0)
        x *= (ramp(t/.001)*ramp((self.end/SR+.39-t)/.39))[:,None]
        x *= 10**((loudness-perceptual(x[:self.end]))/20)
        i = start*BEAT
        n = min(len(x), len(song)-i)
        song[i:i+n] += x[:n]
