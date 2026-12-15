"""Original short reward cues, generated without third-party samples (CC0)."""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 44100
ROOT = Path(__file__).resolve().parents[1]
TARGET = ROOT / 'Assets/sounds/Rewards/Resources/RewardSounds'


def bell(t, start, frequency, decay=.3):
    t -= start
    if t < 0: return 0
    return min(1, t * 450) * math.exp(-t / decay) * sum(
        gain * math.sin(math.tau * frequency * ratio * t)
        for ratio, gain in ((1, 1), (2.76, .35), (5.4, .11)))


def generate():
    TARGET.mkdir(parents=True, exist_ok=True)
    for name in ('keyring', 'football', 'mammoth', 'circus-club'):
        rng = random.Random(20261215)
        samples = []
        for frame in range(int(RATE * 1.65)):
            t = frame / RATE
            if name == 'keyring':
                value = sum(bell(t, start, frequency, .23) * gain for start, frequency, gain in
                            ((0, 1870, 1), (.075, 2510, .7), (.16, 2120, .6), (.27, 3160, .4)))
            elif name == 'football':
                value = 0
                for start, gain in ((0, 1), (.28, .65), (.48, .35)):
                    u = t - start
                    if u >= 0:
                        value += gain * math.exp(-u * 28) * (math.sin(math.tau * (98 * u + 35 * u * math.exp(-u * 30))) + rng.uniform(-.28, .28) * math.exp(-u * 100))
                value += .15 * bell(t, .7, 660, .15) + .1 * bell(t, .82, 880, .18)
            elif name == 'mammoth':
                value = 0
                for start, gain in ((0, 1), (.38, .7)):
                    u = t - start
                    if 0 <= u < .32:
                        envelope = math.sin(math.pi * u / .32) ** 2
                        phase = math.tau * (520 * u + 650 * u * u)
                        value += gain * envelope * (math.sin(phase) + .16 * math.sin(phase * 2))
                value += .12 * bell(t, .78, 1047, .14)
            else:
                value = sum(bell(t, start, frequency, .065) * gain for start, frequency, gain in
                            ((0, 330, 1), (.16, 494, .8), (.32, 659, .65)))
                value += .25 * bell(t, .48, 1318, .26)
            samples.append(value)
        scale = .82 / max(abs(v) for v in samples)
        with wave.open(str(TARGET / (name + '.wav')), 'wb') as audio:
            audio.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
            audio.writeframes(b''.join(struct.pack('<h', round(v * scale * 32767)) for v in samples))
    print('Generated four distinct mono reward cues at 44.1 kHz')


if __name__ == '__main__': generate()
