"""Original instrumental location themes. All score timings are in beats."""
from array import array
from functools import lru_cache
import math
from pathlib import Path
from random import Random
import wave

RATE = 22050
SOUNDS = Path(__file__).resolve().parents[1] / "Assets/sounds"
# Attack, decay, release, harmonic partials. The upper partials fade first.
VOICES = {
    "pad": (.86, 8, 1.15, (1, .24, .04)),
    "pulse": (.035, .46, .55, (1, .24, .06)),
    "bell": (.024, 1.09, 1.35, (1, .16, .046, .075)),
    "box": (.029, .93, 1.1, (1, .12, .09, .038)),
    "flute": (.16, 1.45, .81, (1, .105, .042)),
    "keys": (.032, 1.17, 1.26, (1, .24, .085, .032)),
    "muted": (.11, 1.3, .39, (1, .39, .31, .11, .13)),
    "dulcimer": (.005, .6, .82, (1, .35, .29, .06, .13)),
    "felt": (.014, 1.4, .94, (1, .24, .053)),
    "pizz": (.011, .36, .34, (1, .44, .31, .069)),
    "bass": (.025, .67, .27, (1, .23, .105)),
    "guitar": (.011, .83, .58, (1, .31, .25, .09, .12)),
    "marimba": (.012, .35, .45, (1, .03, .15, .33)),
    "accordion": (.064, 1.93, .31, (1, .33, .24, .11, .061)),
    "strings": (.41, 5, .76, (1, .51, .29, .10, .05)),
    "kick": (.006, .12, .12, (1, .12)),
    "brush": (.021, .16, .19, (1,)),

}


@lru_cache(maxsize=128)
def sound(voice, midi, duration):
    attack, decay, release, harmonics = VOICES[voice]
    omega = math.tau * 440 * 2 ** ((midi - 69) / 12)
    result = array('f')
    rng = Random(2301)
    air = 0
    for i in range(round((duration + release) * RATE)):
        t = i / RATE
        phase = omega * t
        if voice in ("flute", "strings", "accordion", "muted"):
            phase += .16 * math.sin(29 * t) * min(1, t * 2)
        if voice == "kick":
            phase += 5 * (1-math.exp(-45*t))
        upper = sum(w * math.sin(n * phase) for n, w in enumerate(harmonics[1:], 2))
        wavelet = math.sin(phase) + upper * math.exp(-t * .8)
        if voice == "brush":
            air += .34 * (rng.uniform(-1,1) - air)
            wavelet = air
        if voice in ("dulcimer", "accordion", "strings"):
            wavelet += .17 * math.sin(phase*1.004)
        fade = min(1, t / attack, (duration + release - t) / release)
        result.append(wavelet * math.exp(-t / decay) * (.5 - .5 * math.cos(math.pi * fade)))
    return result


class Score:
    def __init__(self, bpm, beats):
        self.samples = RATE * 60 / bpm
        self.track = array('f', [0]) * round(beats * self.samples)

    def note(self, voice, midi, onset, beats, level):
        start = round(onset * self.samples)
        # Carry note tails over the loop seam.
        for i, sample in enumerate(sound(voice, midi, beats * self.samples / RATE)):
            self.track[(start + i) % len(self.track)] += sample * level

    def write(self, path, target=4850):
        for delay, gain in ((.071, .105), (.133, .08), (.306, .067)):
            offset = round(delay * RATE)
            dry = self.track[:]
            for i in range(len(dry)):
                self.track[i] += dry[i - offset] * gain
        rms = math.sqrt(sum(x * x for x in self.track) / len(self.track))
        gain = min(26000 / max(map(abs, self.track)), target / rms)
        pcm = array('h', (round(x * gain) for x in self.track))
        path.parent.mkdir(parents=True, exist_ok=True)
        with wave.open(str(path), 'wb') as f:
            f.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
            f.writeframes(pcm.tobytes())
        print(path.stem, round(len(pcm) / RATE, 1), "s", round(rms * gain), "RMS", flush=True)


# New music uses independent tunes and accompaniments.
# Each lead bar is a series of (beat, semitones from tonic, length).
FORGED = (
    ((0,0,.8), (1.5,3,.8), (2.5,7,1.3)), ((.5,10,.5), (1.5,7,1.1)),
    ((0,2,.75), (1,5,1.1), (3,8,.75)), ((0,7,1.4), (2,3,.8), (3,2,.65)),
    ((0,0,1.3), (2,7,.6), (3,12,.8)), ((0,10,1.4), (2,8,1.45)),
    ((0,7,.9), (1.25,5,.65), (2.5,2,1.15)), ((0,0,2.4),),
)
ARENA = (
    ((0,7,.8), (1,7,.46), (1.75,9,.48), (2.5,12,1.25)),
    ((0,14,1.32), (1.5,12,.9), (3,9,.52)),
    ((.5,5,.9), (2,9,.65), (3,7,.7)), ((0,7,1.5), (2.5,4,1)),
    ((0,7,.7), (1,12,.5), (2,16,1.4)), ((0,14,1.9), (2.5,12,1.15)),
    ((0,9,.85), (1.5,5,.8), (2.75,7,1)), ((0,12,2.7),),
)
YUGRA = (
    ((0,0,1.1), (1.5,5,.6), (2.3,7,.47)), ((.2,9,1.22), (1.7,7,.95)),
    ((.5,3,.94), (2,5,.64)), ((0,0,2.55),),
    ((.5,7,.46), (1,12,.85), (2.25,14,.63)), ((0,12,1.26), (1.6,9,1.05)),
    ((0,7,.85), (1,5,.78), (2,3,.86)), ((0,0,2.45),),
)
WALTZ = (
    ((0,7,1.2), (1.5,12,.43), (2,15,.8)), ((0,14,.9), (1,12,.82), (2,7,.78)),
    ((.5,8,.4), (1,12,1.63)), ((0,11,.85), (1,7,1.5)),
    ((0,15,.7), (1,14,.4), (1.5,12,.4), (2,17,.76)), ((0,15,.9), (1,12,.85), (2,8,.85)),
    ((0,7,1.65), (2,11,.83)), ((0,12,2.3),),
)
SQUARE = (
    ((0,4,.83), (1.5,7,1.2), (3,12,.8)), ((0,16,1.75), (2,14,1.65)),
    ((0,16,1.4), (2.5,14,.43), (3,11,.8)), ((0,9,1.15), (1.5,7,1.76)),
    ((0,9,1.45), (2.5,12,.46), (3,16,.8)), ((0,19,1.55), (2,16,1.55)),
    ((0,14,1.35), (1.5,11,.78), (2.75,7,.85)), ((0,12,2.7),),
)


def melody(score, voice, tonic, start, notes, level):
    for beat, pitch, length in notes:
        score.note(voice, tonic+pitch, start+beat, length, level)


def save(score, folder, name, rms=3900):
    score.write(SOUNDS / folder / "Resources/WalkMusic" / (name + ".wav"), rms)


def forged():
    # Echoes of metalwork over a slow, irregular hammered-dulcimer pattern.
    score = Score(72, 64)
    harmony = ((0,3,7), (-2,2,7), (-4,0,5), (-5,-1,2), (0,3,7), (-4,0,5), (-5,-1,2), (0,3,7))
    for bar in range(16):
        t = 4*bar
        chord = harmony[bar % 8]
        score.note("felt", 48+chord[0], t, 3.2, .30)
        for beat, index in ((.5,1), (1.25,2), (2.75,0), (3.25,1)):
            score.note("dulcimer", 60+chord[index], t+beat, .55, .11)
        lead = FORGED[bar % 8]
        if bar == 11:
            lead = ((.5,8,.65), (1.5,7,.5), (2.25,5,.52), (3,2,.82))
        melody(score, "dulcimer" if bar < 8 else "bell", 72 if bar < 8 else 60, t, lead, .37)
        if bar >= 8:
            score.note("strings", 60+chord[2], t+.45, 3.1, .14)
    save(score, "ForgedFiguresPark", "forged-figures-park")


def arena(match):
    # A quiet brass call outside, with a tighter bass and brushed beat for penalties.
    score = Score(102 if match else 86, 64)
    harmony = ((0,4,7), (-2,2,5), (-3,0,4), (-5,-1,2),
               (0,4,7), (-3,0,4), (-5,-1,2), (0,4,7))
    for bar in range(16):
        t = 4*bar
        a, b, c = harmony[bar % 8]
        for beat, pitch in ((0,a), (1.5,c-12), (2.5,a), (3.5,b-12)) if match else ((0,a), (2.5,c-12)):
            score.note("bass", 50+pitch, t+beat, .75, .36)
        for beat in ((.5, 1.75, 2.75, 3.25) if match else (1.25,3)):
            for pitch in (b,c,a+12):
                score.note("keys", 62+pitch, t+beat, .31, .088)
        if match:
            for beat in (0,2.5):
                score.note("kick", 37, t+beat, .26, .29)
            for beat in (1,3):
                score.note("brush", 48, t+beat, .18, .18)
        motif = ARENA[bar % 8]
        if match and bar % 4 == 2:
            motif = ((.5,5,.45),(1.25,5,.35),(1.75,7,.35),(2.25,9,.55),(3.25,7,.58))
        melody(score, "muted" if bar < 8 or match else "keys", 62, t, motif, .35)
    save(score, "DonbassArena", "arena-penalties" if match else "donbass-arena-base", 3900)


def yugorsky(chasing):
    # The flute's open intervals become a soft plucked motif as the calf takes off.
    score = Score(104 if chasing else 66, 48)
    harmony = ((0,7), (0,9), (-5,3), (0,7), (5,12), (3,10), (-5,5), (0,7))
    for bar in range(16):
        t = 3*bar
        a, b = harmony[bar % 8]
        score.note("bass" if chasing else "strings", 50+a, t, 1.45 if chasing else 2.55, .19)
        score.note("strings", 50+b, t+.3, 2.25, .085)
        if chasing:
            for beat, pitch, level in ((0,0,.15), (.45,7,.08), (1,12,.1), (1.5,7,.09), (2,0,.15), (2.5,12,.08)):
                score.note("marimba", 62+a+pitch, t+beat, .29, level)
        else:
            score.note("guitar", 62+a, t+.48, .82, .18)
            if bar % 4 != 3:
                score.note("guitar", 62+b, t+1.93, .58, .12)
        motif = YUGRA[bar % 8]
        if bar >= 8 and bar % 4 == 0:
            motif = ((.5,12,.79), (1.5,9,.57), (2.25,5,.55))
        melody(score, "guitar" if chasing else "flute", 62 if chasing else 74, t, motif, .43)
    save(score, "YugorskyPark", "mammoth-trail" if chasing else "yugorsky-park", 3450)


def circus(show):
    # Celesta and violin in the foyer, accordion and pizzicato on the ring.
    score = Score(94 if show else 72, 48)
    harmony = ((0,3,7), (0,3,7), (-4,0,5), (-5,-1,2), (3,7,10), (-4,0,5), (-5,-1,2), (0,3,7))
    for bar in range(16):
        t = 3*bar
        a, b, c = harmony[bar % 8]
        score.note("pizz" if show else "felt", 48+a, t, .85, .29)
        for beat in (1,2):
            for pitch in (b,c,a+12):
                score.note("accordion" if show else "pizz", 60+pitch, t+beat, .34, .092)
        motif = WALTZ[bar % 8]
        if show and bar in (3,7,11,15):
            motif = ((0,7,.3), (.5,8,.31), (1,11,.45), (1.75,12,1.05))
        voice = ("accordion" if bar < 8 else "marimba") if show else ("box" if bar < 8 else "strings")
        melody(score, voice, 60 if show else 72, t, motif, .38)
    save(score, "CircusKosmos", "circus-lanterns" if show else "circus-kosmos")


def square():
    # A piano carol with a broad string counterline that rises on the second verse.
    score = Score(77, 64)
    harmony = ((0,4,7), (5,9,12), (4,7,11), (-3,0,4), (5,9,12), (0,4,7), (-5,-1,2), (0,4,7))
    for bar in range(16):
        t = 4*bar
        a, b, c = harmony[bar % 8]
        score.note("felt", 43+a, t, 3.15, .31)
        score.note("strings", 55+b, t+.2, 3.25, .16)
        score.note("strings", 55+c, t+.5, 3.17, .12)
        if bar >= 8:
            score.note("bell", 79+c, t+2, 1.65, .15)
        melody(score, "felt", 67, t, SQUARE[bar % 8], .51)
    save(score, "CentralPark", "central-park")


if __name__ == "__main__":
    forged()
    arena(False)
    arena(True)
    yugorsky(False)
    yugorsky(True)
    circus(False)
    circus(True)
    square()
