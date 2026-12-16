"""Render an original instrumental arrangement of Bekman's public-domain melody."""
from generate_walk_music import Score, SOUNDS

LINES = [([60, 69, 69, 67, 69, 65, 60, 60], [1]*8),
         ([60, 69, 69, 67, 74, 72], [1, 1, 1, 1, 2, 2]),
         ([72, 62, 62, 70, 70, 69, 67, 65], [1]*8),
         ([60, 69, 69, 67, 69, 65], [1, 1, 1, 1, 2, 2])]
PHRASES = LINES * 3
CHORDS = ((53,57,60), (53,57,60), (48,52,55), (53,57,60))


def render():
    score = Score(86, sum(sum(d) for _, d in PHRASES))
    clock = 0
    for i, (notes, durations) in enumerate(PHRASES):
        chord = CHORDS[i % 4]
        for j in (0, 4):
            score.note("pizz", chord[0]-12, clock+j, .82, .31)
            score.note("pizz", chord[2]-12, clock+j+2, .82, .23)
        for j in (1, 3, 5, 7):
            for pitch in chord:
                score.note("guitar", pitch, clock+j, .48, .13)
        if i >= 4:
            score.note("strings", chord[1], clock, 7.55, .19)
        for pitch, beats in zip(notes, durations):
            score.note("flute" if 4 <= i < 8 else "bell", pitch + 12, clock, beats * .88, .43)
            if i >= 8:
                score.note("felt", pitch, clock, beats * .82, .21)
            clock += beats
    score.write(SOUNDS / "CentralPark/Resources/FinaleMusic/yolochka-instrumental.wav", 4070)


if __name__ == "__main__":
    render()
