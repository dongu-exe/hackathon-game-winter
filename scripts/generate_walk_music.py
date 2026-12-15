"""Winter Lanterns variations. Self-contained synthesis, all timings in beats."""
from array import array
from functools import lru_cache
import math
from pathlib import Path
import wave

RATE = 22050
SOUNDS = Path(__file__).resolve().parents[1] / "Assets/sounds"
# Location, resource, tempo, metre, tonic, lead, harmony and two four-bar phrases.
SCORES = (
    ("ForgedFiguresPark", "forged-figures-park", 76, 4, 48, "bell", (0, 5, 3, 4, 0, 2, 1, 4),
     (2, 4, 7, 5, 5, 3, 1, 4, 2, 0, 4, 6, 5, 3, 1, 0)),
    ("DonbassArena", "donbass-arena-base", 80, 4, 50, "keys", (5, 3, 0, 4, 5, 3, 1, 4),
     (5, 7, 5, 3, 4, 2, 1, 4, 7, 5, 3, 5, 3, 1, 4, 1)),
    ("YugorskyPark", "yugorsky-park", 72, 4, 48, "flute", (0, 2, 3, 0, 5, 1, 3, 4),
     (4, 2, 4, 6, 7, 5, 4, 2, 5, 7, 8, 5, 3, 5, 4, 1)),
    ("CircusKosmos", "circus-kosmos", 76, 3, 51, "box", (0, 4, 4, 0, 3, 1, 4, 0),
     (2, 4, 6, 4, 1, 4, 2, 0, 3, 5, 3, 1, 4, 6, 7, 2)),
    ("CircusKosmos", "circus-lanterns", 80, 3, 51, "bell", (0, 3, 1, 4, 5, 3, 4, 0),
     (4, 2, 3, 5, 3, 1, 4, 6, 7, 5, 3, 5, 4, 1, 0, 2)),
    ("CentralPark", "central-park", 74, 4, 53, "keys", (0, 3, 5, 4, 2, 3, 4, 0),
     (2, 4, 5, 3, 2, 0, 1, 4, 4, 6, 7, 5, 6, 4, 2, 0)),
)
# Attack, decay, release, harmonic partials. The upper partials fade first.
VOICES = {
    "pad": (.86, 8, 1.15, (1, .24, .04)),
    "pulse": (.035, .46, .55, (1, .24, .06)),
    "bell": (.024, 1.09, 1.35, (1, .16, .046, .075)),
    "box": (.029, .93, 1.1, (1, .12, .09, .038)),
    "flute": (.16, 1.45, .81, (1, .105, .042)),
    "keys": (.032, 1.17, 1.26, (1, .24, .085, .032)),
}


@lru_cache(maxsize=128)
def sound(voice, midi, duration):
    attack, decay, release, harmonics = VOICES[voice]
    omega = math.tau * 440 * 2 ** ((midi - 69) / 12)
    result = array('f')
    for i in range(round((duration + release) * RATE)):
        t = i / RATE
        phase = omega * t
        if voice == "flute":
            phase += .065 * math.sin(29 * t) * min(1, t * 2)
        upper = sum(w * math.sin(n * phase) for n, w in enumerate(harmonics[1:], 2))
        wavelet = math.sin(phase) + upper * math.exp(-t * .8)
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


def render(folder, name, bpm, metre, root, lead, progression, melody):
    score = Score(bpm, 16 * metre)

    def play(voice, degree, onset, duration, level):
        octave, step = divmod(degree, 7)
        midi = root + 12 * octave + (0, 2, 4, 5, 7, 9, 11)[step]
        score.note(voice, midi, bar * metre + onset, duration, level)

    for bar in range(16):
        chord = progression[bar % 8]
        # Close inversions keep the sustained chords in the menu's warm register.
        for d in (chord, chord + 2, chord + 4):
            play("pad", d if d <= 6 else d - 7, 0, metre - 1.15, .175)
        steps = (0, 4, 2, 4) if metre == 4 else (0, 2, 4)
        for j, step in enumerate(steps):
            if j == metre - 1 and bar % 4 == 3:
                continue
            play("pulse", chord + step, j, .74, (.19, .092, .124, .085)[j])
        a, b = melody[bar % 8 * 2:bar % 8 * 2 + 2]
        second = bar >= 8
        # The answer changes timbre and contour on the return of each phrase.
        if second and bar % 4 in (0, 2):
            a, b = b, a
        play(lead, a + 14, 0, 1.85, .58)
        if bar % 4 != 3:
            answer = "bell" if second or lead in ("keys", "flute") else lead
            play(answer, b + 14, 2 if metre == 4 else 1.5, 1.52, .45)
        elif bar != 15:
            play("keys", chord + 9, metre - 1, 1.05, .24)
        if second and bar % 4 == 1:
            play("bell", chord + 11, 1, 1.14, .14)

    score.write(SOUNDS / folder / "Resources" / "WalkMusic" / (name + ".wav"))


if __name__ == "__main__":
    for score in SCORES:
        render(*score)
