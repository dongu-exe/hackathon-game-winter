"""Render an original instrumental arrangement of Bekman's public-domain melody."""
from generate_walk_music import Score, SOUNDS

LINES = [([60, 69, 69, 67, 69, 65, 60, 60], [1]*8),
         ([60, 69, 69, 67, 74, 72], [1, 1, 1, 1, 2, 2]),
         ([72, 62, 62, 70, 70, 69, 67, 65], [1]*8),
         ([60, 69, 69, 67, 69, 65], [1, 1, 1, 1, 2, 2])]
PHRASES = (LINES + LINES[2:]) * 2
CHORDS = ((53, 57, 60), (53, 57, 60), (48, 52, 55), (53, 57, 60))


def render():
    score = Score(80, sum(sum(d) for _, d in PHRASES))
    clock = 0
    for i, (notes, durations) in enumerate(PHRASES):
        chord = CHORDS[(0, 1, 2, 3, 2, 3)[i % 6]]
        for pitch in chord:
            score.note("pad", pitch, clock, 6.75, .15)
        for j, index in enumerate((0, 2, 1, 2, 0, 2, 1, 2)):
            score.note("pulse", chord[index], clock + j, .8, .15 if j % 2 == 0 else .09)
        for pitch, beats in zip(notes, durations):
            score.note("bell" if i < 6 else "keys", pitch + 12, clock, beats * .81, .47)
            score.note("keys", pitch, clock, beats * .75, .13)
            clock += beats
    score.write(SOUNDS / "CentralPark/Resources/FinaleMusic/yolochka-instrumental.wav", 4350)


if __name__ == "__main__":
    render()
