"""Ronan — Emily, arranged for pulse, triangle, wavetable and noise channels.
All cues, including the three transport sounds, are generated from notes.
"""
from pathlib import Path
import sys
import numpy as np
from pixel_chip import Chip, BEAT, SR, ramp
from mastering import master

# Bass note, then chord voicing. B–A–E for the verse, F# major–A–E for
# the hook. The solo stretches the two opening chords across two bars each.
B = (35,(54,59,63,66))
A = (33,(52,57,61,64))
E = (28,(52,56,59,64))
FS = (30,(54,58,61,66))

# Notes use (quarter-note position, MIDI pitch, written value).
# Repeated vocal syllables become sustained notes with breaths at phrase ends.
VERSE = [
    (0,66,.5),(.5,66,.5),(1,59,1),(2,63,1),(3,64,1),
    (4,61,1.5),(6,61,1),(7,59,1),
    (8,61,1),(9,59,1.5)
]
LIFT = [(11,63,1),(12,64,3)]
HOOK = [
    (0,61,2),(2.5,61,.5),(3,63,1),
    (4,64,1.5),(5.5,63,.5),(6,61,1),(7,59,.5),
    (8,59,1.5),(10,59,1),(11,56,1),
    (12,59,1),(13,63,1),(14,64,1.5)
]
LAST = [
    (5,59,1),(6,61,1),(7,63,1),
    (8,64,2),(10,63,1),(11,61,1),
    (12,64,1.5),(13.5,63,.5),(14,61,1),(15,59,.5),
    (16,59,2.5)
]


def tune(c, notes, at, gain, voice='square', *, swing=False, octave=12, slides=None):
    def clock(b):
        return at + b + (1/6 if swing and b%1 == .5 else 0)

    slides = slides or {}
    for beat, key, value in notes:
        start = clock(beat)
        span = clock(beat+value)-start
        # Clear, even releases. The upbeat of a swing pair is shorter.
        length = span - min(.115, span*.17)
        accent = 1 if beat%4 == 0 else .94 if beat%1 == 0 else .84
        pitch = key + octave
        # Ease off the two highest guitar notes to balance their harmonics.
        trim = 1 - .033 * max(0, pitch-76) if voice == 'drive' else 1
        c.melody_note(start,pitch,length,voice,gain*accent*trim,
                      slide=slides.get(beat,0))


def stab(c, at, chord, duration, volume, patch='reed', decay=4):
    for j, key in enumerate(chord):
        c.note(at+.007*j, key, duration, volume, patch, (-1)**j*.49, decay=decay)


def arp(c, at, keys, volume=.077, step=.125):
    for j,key in enumerate(keys):
        c.note(at+j*step, key, step*.94, volume, 'pluck', .63 if j%2 else -.56, decay=5)


def backbeat(c, start, kicks, drive=1):
    for p in kicks:
        c.drum(start+p, 'kick', drive if p%1 == 0 else drive*.81)
    for p in (1,3):
        c.drum(start+p,'snare',drive,-.055)
    for j in range(8):
        c.drum(start+j*.5, 'open' if j==7 else 'hat', (.87 if j%2 else .45)*drive,.32)


def opening(song):
    c = Chip(32)
    for j,(root,keys) in enumerate((B,A,E,E, FS,A,E,E)):
        b = j*4
        kicks = (0,1.5,2) if j<4 else (0,1,2,3)
        backbeat(c,b,kicks)
        pattern = [(0,0,.83),(1,12,.32),(1.5,7,.39),(2,0,.81),(3,7,.37),(3.5,12,.35)]
        for at,delta,d in pattern:
            c.note(b+at,root+delta,d,.37 if delta==0 else .265,'bass',decay=.94)
        # Short offbeats under the tune. High fills only answer in its rests.
        for p in (.5,1.5,2.5,3.5):
            stab(c,b+p,keys,.28,.091 if j<4 else .098)
        if j%2==0:
            c.drum(b,'crash',.81,-.42)
    tune(c,VERSE+LIFT,0,.268)
    tune(c,HOOK,16,.268)
    for at,pitch,d in [(12,71,2.5),(16,70,1.75),(20,69,1.35),
                       (24,68,1.31),(26,68,.86),(30,71,1.33)]:
        c.note(at,pitch,d,.091,'tri',.51,decay=.64)
    for p,keys in [(5.5,(64,69)),(10.5,(68,71)),(15,(64,68,71,76)),
                   (18,(66,70)),(23.5,(64,69)),(25.5,(68,71))]:
        arp(c,p,keys,.087,.25)
    for j in range(4):
        c.drum(15+.25*j,'snare',.42+j*.16,j*.28-.45)
        c.drum(31+.25*j,'rim',.65+j*.1,.48-j*.28)
    c.mix(song,0,-14.25)


def swing(song):
    # The jazz bar keeps the square waves, but swaps straight eighths for
    # a swung grid, walking triangle bass and short, extended chords.
    c = Chip(16)
    for i,m in enumerate([42,46,49,46,45,49,52,51,40,44,47,49,47,44,42,40]):
        c.note(i,m,.86,.405,'tri',decay=2.1)
        c.note(i,m+12,.18,.093,'pluck',-.19,decay=15)
        c.drum(i,'hat',.94 if i%2 else .63,.41)
        if i%2:
            c.drum(i+2/3,'hat',.73,.41)
            c.drum(i,'rim',1.21,-.22)
            c.drum(i,'snare',.53)
        else:
            c.drum(i,'kick',.65)
    for j,keys in enumerate([(58,61,64,68),(57,61,64,68),(56,61,66,71),(56,59,63,66)]):
        for p,d in ((0,.69),(1+2/3,.31),(2+2/3,.88)):
            stab(c,4*j+p,keys,d,.127,'bell',6.1)
        for k in (1,3):
            c.note(4*j+k+2/3,keys[1],.24,.10,'reed',-.48,decay=4)
    tune(c,HOOK,0,.284,'clarinet',swing=True)
    for p,k in [(2,70),(2+1/3,66),(9+2/3,68),(15+2/3,71)]:
        c.note(p,k,.25,.117,'bell',.44,decay=4)
    for i in range(3):
        c.drum(15+i/3,'rim',.73+.12*i)
    c.mix(song,32,-15.05,.58)


def halftime(song):
    c = Chip(16)
    for j,(root,keys) in enumerate((B,A,E,E)):
        b = 4*j
        for p,d in ((0,1.75),(2.5,1.25)):
            stab(c,b+p,keys,d,.129,'bell',2.21)
        for p,delta,d in ((0,0,1.25),(1.5,7,.38),(3,0,.75)):
            c.note(b+p,root+delta,d,.425,'tri',decay=.54)
            c.note(b+p,root+delta+12,d,.098,'lead',decay=2.4)
            c.drum(b+p,'kick',.92 if p==0 else .74)
        c.drum(b+2,'snare',.88)
        c.drum(b+2,'rim',.55,.43)
        for k in range(4):
            c.drum(b+k,'hat',.42,-.29)
            c.drum(b+k+.5,'open' if k==3 else 'hat',.65,.35)
    tune(c,VERSE+[(11,61,1),(12,59,1.5),(14,64,1),(15,63,.5),(15.5,59,.5)],
         0,.305,'soft')
    c.mix(song,48,-15.14,.78)


def solo(c):
    # The 2:31 guitar phrase, with each run landing on the next chord.
    # Two bends survive as short pickups, the other pitches are discrete.
    notes = [
        (0,66,.5),(.5,64,.5),(1,63,1),(2,64,1),(3,66,1),
        (4,68,1),(5,66,.5),(5.5,71,1),(6.5,68,.5),(7,73,.5),(7.5,75,.5),
        (8,73,.5),(8.5,71,.5),(9,68,1),(10,71,1),(11,73,.5),(11.5,75,.5),
        (12,76,1),(13,73,.5),(13.5,71,.5),(14,68,.5),(14.5,71,.5),(15,78,1),
        (16,80,1),(17,76,.5),(17.5,75,.5),(18,71,1),(19,68,.5),(19.5,71,.5)
    ]
    tune(c,notes,0,.292,'drive',octave=0,slides={5.5:-2,7.5:-2})


def rock(song):
    c = Chip(40)
    for j,(root,_) in enumerate((FS,FS,A,A,E,E,FS,A,E,E)):
        b = j*4
        backbeat(c,b, (0,1.5,2,2.75) if j%2==0 else (0,.75,2,3.5),1.02)
        if j%2==0:
            c.drum(b,'crash',1.08,.37)
        for i in range(8):
            pos = b+i*.5
            down = i in (0,3,4,6)
            c.note(pos,root+(12 if i==7 and j%2 else 0),.43 if down else .27,
                   .363 if down else .28,'bass')
            # Two chip voices in fifths alternate ringing and muted strums.
            if down or j>=6:
                for delta,pan in ((12,-.66),(19,.58)):
                    c.note(pos,root+delta,.442 if down else .211,.176 if down else .108,
                           'saw',pan,decay=2.1 if down else 8)
    solo(c)
    tune(c,LAST,16,.276)
    for b,n,d in [(24,73,1.71),(28,69,1.26),(32,68,2.17)]:
        c.note(b,n,d,.127,'tri',.35,decay=.55)
    tune(c,[(35,68,.5),(35.5,71,.5),(36,75,1),(37,76,2.5)],0,.249,'drive',octave=0)
    for j in range(8):
        c.drum(38+j*.25,'tom' if j<3 else 'snare',.41+.08*j,-.51+.14*j)
    c.mix(song,64,-13.93)


def finale(song):
    c = Chip(20)
    for j,(root,keys) in enumerate((FS,A,E,E)):
        b = 4*j
        for i in range(4):
            if b+i>=14:
                break
            if b+i<10:
                c.drum(b+i,'kick',1.12)
                c.drum(b+i+.5,'open',1.04,.32)
                if i%2:
                    c.drum(b+i,'snare',1.01,-.14)
            c.note(b+i+.5,root,.425,.39,'bass')
            c.note(b+i,root+12,.18,.22,'bass')
            stab(c,b+i+.25,keys,.685,.087,'saw',1.85)
            arp(c,b+i+.5,[keys[k] for k in (1,2,3,2)],.059)
    tune(c,[n for n in HOOK if n[0]<12],0,.284)
    c.drum(0,'crash',1.1,-.55)
    c.drum(8,'crash',1.14,.61)
    # The original closing drum break (around 3:32), rebuilt entirely on
    # pitched triangle and noise. Strip the backing away for the last hits.
    for b in (8,10,10.5,11.5,12,14,14.5,15.5,16):
        c.drum(b,'kick',1.1)
    for b in (9,11,13,15):
        c.drum(b,'snare',1.12)
        c.drum(b+.01,'rim',.82,.28)
    c.note(12,40,3.72,.24,'tri',decay=1.12)
    for i,n in enumerate((76,75,71,68)):
        c.note(12+i*.25,n,.187,.155-i*.023,'pluck',.6-.38*i)
    c.drum(16,'crash',1.05,.26)
    c.note(16,28,3.45,.458,'bass',decay=2.69)
    stab(c,16,(52,56,59,64,71),3.4,.188,'lead',2.87)
    for i,n in enumerate((71,76,80,83,88)):
        c.note(16.13+i*.22,n,2.12,.204,'bell',-.44+.22*i,decay=5,echo=.24)
    c.mix(song,104,-13.91,2.16)


def arrange(dst):
    song = np.zeros((124*BEAT,2))
    for section in (opening,swing,halftime,rock,finale):
        section(song)
    if not np.isfinite(song).all():
        raise ValueError('Invalid chip mix')
    master(song.copy(),dst.with_name('Emily-Pixel.wav'),1.052)
    # Two silent beats before Play, two beats of pause after 60 music beats.
    film = np.zeros((60*SR,2))
    film[2*BEAT:62*BEAT] = song[:60*BEAT]
    film[64*BEAT:] = song[60*BEAT:]
    film[62*BEAT-480:62*BEAT] *= ramp(np.linspace(1,0,480))[:,None]
    film[64*BEAT:64*BEAT+240] *= ramp(np.linspace(0,1,240))[:,None]
    # Use the same chip as the score for the play, pause and resume cues.
    for b,notes in ((2,(76,83)),(62,(76,71)),(64,(76,83))):
        cue = Chip(1)
        for i,key in enumerate(notes):
            cue.note(.108*i,key,.092,.132,'pluck',-.21,decay=17)
        i = b*BEAT-round(.185*BEAT)
        film[i:i+BEAT] += cue.music[:BEAT]
    master(film,dst,1.052)


if __name__ == '__main__':
    arrange(Path(sys.argv[1]))
