"""Keep the park footprint and clear paths; grade only the outer lawn corners."""
import json
import math
import sys
from pathlib import Path
import numpy as np
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / '.agents/skills/make-donetsk-object/scripts'))
from bbmodel import Model
folder = ROOT / 'SourceAssets/models/forged-figures-park'
paths = json.loads((folder / 'Pathways.bbmodel').read_text())['elements'][0]
vertices = paths['vertices']; boxes = []
for face in paths['faces'].values():
    p = [vertices[k] for k in face['vertices']]
    if max(v[1] for v in p) - min(v[1] for v in p) > .001 or max(v[1] for v in p) < .02: continue
    boxes.append([min(v[0] for v in p), max(v[0] for v in p), min(v[2] for v in p), max(v[2] for v in p)])
boxes = np.array(boxes)

def height(x, z):
    h = sum(.75 * math.exp(-((x - cx) / 9) ** 2 - ((z - cz) / 12) ** 2)
            for cx, cz in [(-90, -128), (108, -126), (-89, 117), (108, 116)])
    d = np.min(np.hypot(np.maximum(0, np.maximum(boxes[:, 0] - x, x - boxes[:, 1])),
                        np.maximum(0, np.maximum(boxes[:, 2] - z, z - boxes[:, 3]))))
    fade = min(1, max(0, (float(d) - 2) / 3))
    edge = min(1, max(0, min(x + 110, 130 - x, z + 155, 145 - z) / 5))
    return h * fade * fade * (3 - 2 * fade) * edge

model = Model('Lawns', {'Grass': (110, 145, 67)})
model.group('Graded lawns; original paths and exhibit coordinates preserved')
vs = [(x, height(x, z), z) for z in range(-155, 146, 2) for x in range(-110, 131, 2)]
faces = []
for row in range(150):
    for col in range(120):
        a = row * 121 + col
        faces.extend([[a, a + 121, a + 122], [a, a + 122, a + 1]])
model.mesh('Lawns', vs, faces, 'Grass')
model.save(folder / 'Lawns.bbmodel'); model.export_obj(folder / 'Lawns.obj')
p = folder / 'Lawns.obj'; p.write_text(p.read_text().replace('o model\n', 'o Lawns\n'))
for suffix in ('.obj', '.mtl'):
    import shutil
    shutil.copy2(folder / ('Lawns' + suffix), ROOT / 'Assets/Art/Models/ForgedFiguresPark' / ('Lawns' + suffix))
print('Forged park: original footprint, flat paths; lawn corner mounds below 0.75m')
