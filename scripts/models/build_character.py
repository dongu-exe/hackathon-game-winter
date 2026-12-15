"""Original reusable male character; Y-up, feet at zero, height exactly 1.90 m."""
import copy
import json
import shutil
import sys
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(PROJECT / '.agents/skills/make-donetsk-object/scripts'))
from bbmodel import Model
from geometry import cylinder, ellipsoid
from preview import render

OUT = PROJECT / 'SourceAssets/models/characters/male-190'
UNITY = PROJECT / 'Assets/Art/Models/Characters/Male190'
COLORS = {'skin': (198, 149, 112), 'hair': (52, 39, 31), 'shirt': (44, 104, 139),
          'jeans': (43, 58, 76), 'shoes': (42, 43, 45), 'sole': (192, 190, 177),
          'eyes': (36, 34, 30)}
m = Model('Male 190 cm', COLORS)
parts = []

def part(name, pivot, build):
    m.group(name)
    start = len(m.elements)
    build()
    piece = Model(name, COLORS)
    piece.group(name)
    for element in copy.deepcopy(m.elements[start:]):
        element['vertices'] = {k: [v[i] - pivot[i] for i in range(3)]
                               for k, v in element['vertices'].items()}
        piece.elements.append(element)
    piece.outliner[0]['children'] = [e['uuid'] for e in piece.elements]
    piece.export_obj(OUT / 'parts' / f'{name}.obj')
    parts.append({'name': name, 'pivot': pivot})

def torso():
    cylinder(m, 'Blue T-shirt', (0, 1.00, 0), (0, 1.53, 0), .20, 'shirt', 8, .255)
    cylinder(m, 'Neck', (0, 1.51, 0), (0, 1.62, 0), .075, 'skin', 8)
    cylinder(m, 'Jeans waist', (0, .90, 0), (0, 1.06, 0), .18, 'jeans', 8, .20)

def head():
    ellipsoid(m, 'Face', (0, 1.735, .01), (.115, .145, .105), 'skin', sides=8, rings=3, rough=0)
    ellipsoid(m, 'Short hair', (0, 1.835, -.014), (.119, .065, .108), 'hair', sides=8, rings=2, rough=0)
    ellipsoid(m, 'Nose', (0, 1.73, .113), (.024, .031, .025), 'skin', sides=5, rings=2, rough=0)
    for x in (-.045, .045):
        ellipsoid(m, 'Eye', (x, 1.766, .105), (.014, .009, .008), 'eyes', sides=5, rings=2, rough=0)

part('Torso', [0, 1.02, 0], torso)
part('Head', [0, 1.59, 0], head)
for side, sign in (('Left', -1), ('Right', 1)):
    x = sign * .235
    def arm(x=x, sign=sign):
        cylinder(m, 'Sleeve', (x, 1.47, 0), (x + sign * .035, 1.26, 0), .088, 'shirt', 7, .075)
        cylinder(m, 'Arm', (x + sign * .035, 1.27, 0), (x + sign * .05, .96, .01), .063, 'skin', 7, .045)
        ellipsoid(m, 'Hand', (x + sign * .05, .915, .015), (.052, .075, .044), 'skin', sides=7, rings=2, rough=0)
    part(side + 'Arm', [x, 1.47, 0], arm)
    x = sign * .105
    def leg(x=x):
        cylinder(m, 'Trouser leg', (x, .99, 0), (x, .17, 0), .099, 'jeans', 7, .073)
        ellipsoid(m, 'Shoe', (x, .092, .055), (.085, .075, .17), 'shoes', sides=8, rings=2, rough=0)
        cylinder(m, 'Sole', (x, 0, .055), (x, .035, .055), .083, 'sole', 8)
    part(side + 'Leg', [x, .98, 0], leg)

m.save(OUT / 'male-190.bbmodel')
m.export_obj(OUT / 'male-190.obj')
(OUT / 'catalog.json').write_text(json.dumps({
    'id': 'male-190', 'units': 'metres', 'height_m': 1.90, 'pivot': [0, 0, 0],
    'license': 'CC0-1.0; original generated geometry', 'parts': parts,
    'files': {ext: f'male-190.{ext}' for ext in ('bbmodel', 'obj', 'mtl')}
}, indent=2))
for path in OUT.rglob('*'):
    if path.suffix not in ('.obj', '.mtl', '.json'):
        continue
    target = UNITY / path.relative_to(OUT)
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(path, target)
render(OUT / 'male-190.obj', PROJECT / 'docs/previews/male-190.png',
       'MALE 190 CM  |  1 UNIT = 1 METRE', camera=(1, .4, 2), size=(650, 950))
print('CHARACTER_CREATED: height 1.90 m, six movable parts')
