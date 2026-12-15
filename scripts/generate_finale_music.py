"""Render an original instrumental arrangement of Bekman's public-domain melody."""
from pathlib import Path
import wave
import numpy as np

RATE = 44100
BEAT = 60 / 112
LINES = [([60, 69, 69, 67, 69, 65, 60, 60], [1]*8),
         ([60, 69, 69, 67, 74, 72], [1, 1, 1, 1, 2, 2]),
         ([72, 62, 62, 70, 70, 69, 67, 65], [1]*8),
         ([60, 69, 69, 67, 69, 65], [1, 1, 1, 1, 2, 2])]
PHRASES = (LINES + LINES[2:]) * 2
length = sum(sum(d) for _, d in PHRASES) * BEAT
sound = np.zeros((round(length * RATE), 2), dtype=np.float64)

def note(midi, start, duration, gain, bell=False, pan=0):
    n = round(duration * RATE)
    t = np.arange(n) / RATE
    frequency = 440 * 2**((midi - 69) / 12)
    decay = np.exp(-t * (3.4 if bell else 2.4))
    signal = np.sin(2*np.pi*frequency*t) + .23*np.sin(2*np.pi*frequency*2*t) + .08*np.sin(2*np.pi*frequency*3*t)
    if bell: signal += .12*np.sin(2*np.pi*frequency*4.01*t)
    envelope = np.minimum(t / .008, 1) * np.minimum((duration-t) / .04, 1) * decay
    sample = signal * envelope * gain
    begin = round(start * RATE)
    count = min(n, len(sound) - begin)
    if count > 0:
        sound[begin:begin+count, 0] += sample[:count] * (1-pan*.35)
        sound[begin:begin+count, 1] += sample[:count] * (1+pan*.35)

clock = 0
for notes, durations in PHRASES:
    for pitch, beats in zip(notes, durations):
        note(pitch+12, clock, beats*BEAT*.95, .18, True, -.2)
        note(pitch, clock, beats*BEAT*.9, .09, False, .2)
        clock += beats*BEAT
chords = [[41, 53, 57, 60], [41, 53, 57, 60], [48, 55, 58, 64], [41, 53, 57, 60]]
for beat in range(round(length / BEAT)):
    chord = chords[(beat//8)%4]
    if beat%2 == 0: note(chord[0], beat*BEAT, BEAT*1.7, .12, pan=-.25)
    else:
        for pitch in chord[1:]: note(pitch, beat*BEAT, BEAT*.8, .035, pan=.25)
# Quiet stereo room reflections, wrapped to keep the loop continuous.
for delay, gain in [(.071, .12), (.139, .08), (.223, .04)]:
    sound += np.roll(sound[:, ::-1], round(delay*RATE), axis=0)*gain
sound *= .82 / max(1, abs(sound).max())
edge = round(.015*RATE)
sound[:edge] *= np.linspace(0, 1, edge)[:, None]
sound[-edge:] *= np.linspace(1, 0, edge)[:, None]
path = Path('Assets/sounds/CentralPark/Resources/FinaleMusic/yolochka-instrumental.wav')
path.parent.mkdir(parents=True, exist_ok=True)
with wave.open(str(path), 'wb') as audio:
    audio.setnchannels(2); audio.setsampwidth(2); audio.setframerate(RATE)
    audio.writeframes((sound*32767).astype('<i2').tobytes())
print(path, round(length, 2), 'seconds')
