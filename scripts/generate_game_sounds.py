"""Short gameplay cues for winter locations. Original procedural synthesis, CC0."""
from math import exp, sin, tau
from pathlib import Path
from random import Random
import struct
import wave

RATE = 44100
OUT = Path(__file__).resolve().parents[1] / 'Assets/sounds/Rewards/Resources/RewardSounds'


def note(mix, start, duration, level, pitch, harmonics=(1,), decay=4, attack=.005,
         noise=0, cutoff=.25):
    """Add an enveloped oscillator with a swept fundamental and filtered air noise."""
    phase = air = bass = 0
    for i in range(round(duration * RATE)):
        t = i / RATE
        u = t / duration
        phase += tau * (pitch(u) if callable(pitch) else pitch) / RATE
        tone = sum(gain * sin(n * phase) for n, gain in enumerate(harmonics, 1))
        if noise:
            air += cutoff * (rng.uniform(-1, 1) - air)
            bass += .018 * (air - bass)
            tone += (air - bass) * noise
        envelope = min(1, t / attack, (duration - t) / .025) * exp(-decay * u)
        mix[round(start * RATE) + i] += level * envelope * tone


def cue(name, seconds):
    def render(fill):
        samples = [0.] * round(seconds * RATE)
        fill(samples)
        gain = 25200 / max(map(abs, samples))
        with wave.open(str(OUT / (name + '.wav')), 'wb') as out:
            out.setparams((1, 2, RATE, 0, 'NONE', ''))
            out.writeframes(struct.pack('<%dh' % len(samples), *(round(x * gain) for x in samples)))
        return fill
    return render


rng = Random(8811)


@cue('calf-wake', 1.53)
def wake(m):
    note(m, 0, .92, .6, lambda u: 77 + 41*u, (1, .34, .18), 2, .14, 1.5, .08)
    for i, f in enumerate((392, 587.33, 783.99, 987.77, 1174.66)):
        note(m, .11*i, 1.08, .39, f, (1, .21, .08), 5, .025)
        note(m, .11*i+.024, 1, .11, f*2.013, decay=7)


@cue('calf-startle', .91)
def call(m):
    # A short, breathy trumpet, rising sharply and breaking into a falling squeal.
    def pitch(u):
        return 183 + 244*(1-exp(-13*u)) - 207*u*u + 10*sin(34*u) + 2*sin(139*u)
    note(m, 0, .88, .6, pitch, (1, .74, .44, .33, .21, .18, .07), 1.6, .13, .52, .21)
    note(m, .053, .82, .37, lambda u: .493*pitch(u), (1, .06, .4), 1.2, .08, .8, .13)
    note(m, .53, .37, .33, lambda u: 147-77*u, (1, .41), 3, .04, 1.6, .06)


@cue('calf-step', .29)
def step(m):
    note(m, 0, .26, 1, lambda u: 57 + 74*exp(-16*u), (1, .29), 6, .004, .6, .17)
    note(m, .012, .18, .59, 0, noise=2, cutoff=.43)
    note(m, .061, .22, .45, 70, noise=1.6, cutoff=.15)


@cue('shot-wide', .84)
def miss(m):
    note(m, 0, .38, .82, 0, decay=2, attack=.086, noise=2.3, cutoff=.13)
    for i, f in enumerate((392, 293.66)):
        note(m, i*.145+.067, .6, .49, lambda u: f-38*u, (1, .21), 5, .019)


@cue('goal', 1.74)
def goal(m):
    note(m, 0, .23, .42, lambda u: 118-54*u, noise=1.9, cutoff=.41)
    note(m, .035, 1.7, .76, 0, attack=.27, decay=2.6, noise=1.85, cutoff=.095)
    for i, f in enumerate((523.25, 659.26, 783.99, 1046.5)):
        note(m, .07+.103*i, 1.33, .31, f, (1, .22, .08), 5, .012)
        note(m, .11+.103*i, .9, .18, f/2, (1, .36), 4, .024)


@cue('keeper-save', .39)
def save(m):
    note(m, 0, .32, .94, lambda u: 93+124*exp(-12*u), (1, .48), 6, .002, .63, .44)
    note(m, .025, .24, .61, 245, noise=1.4, cutoff=.32)
    note(m, .122, .22, .23, 102, noise=.53)


@cue('club-drop', .95)
def drop(m):
    for start, freq in ((0, 382), (.087, 532), (.205, 447)):
        for t, gain in ((start, 1), (start+.217, .47), (start+.342, .19)):
            note(m, t, .31, gain, freq, (1, .27), 8, .001, 1.15, .41)
            note(m, t, .17, gain*.51, freq*2.73, decay=8, attack=.001)
            note(m, t, .24, gain*.78, freq*.36, decay=6, attack=.003)
