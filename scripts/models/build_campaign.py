"""Winter locations and reusable props; metre-scale source models for Blockbench/Unity."""
import base64
import copy
import io
import json
import math
import random
import shutil
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / '.agents/skills/make-donetsk-object/scripts'))
from bbmodel import Model
from geometry import cylinder, disc, ellipsoid

COLORS = {
    'cp_snow': (232, 237, 239), 'cp_snow_shade': (230, 235, 237),
    'cp_path': (94, 91, 83), 'cp_paving': (142, 135, 120),
    'cp_roof': (120, 126, 128), 'cp_tile_joint': (75, 73, 68),
    'cp_asphalt': (47, 49, 51), 'cp_curtain': (93, 18, 30),
    'cp_ceiling': (21, 25, 30), 'cp_wall': (159, 147, 120),
    'cp_wood': (111, 77, 51), 'cp_wood_worn': (150, 128, 99),
    'cp_earth': (69, 61, 52), 'cp_dark': (16, 23, 28),
    'cp_metal': (67, 82, 88), 'cp_glass': (72, 112, 137),
    'cp_frame': (190, 196, 190), 'cp_concrete': (147, 153, 150),
    'cp_gold': (218, 175, 70), 'cp_bronze': (94, 74, 58),
    'cp_bronze_light': (124, 101, 75), 'cp_water': (48, 113, 143),
    'cp_jet': (169, 210, 223), 'cp_red': (159, 52, 48),
    'cp_metro_red': (212, 41, 30), 'cp_sign_old': (89, 39, 33),
    'cp_seat': (138, 44, 58), 'cp_seat_blue': (38, 91, 112),
    'cp_lamp_glow': (255, 234, 195), 'cp_sculpture': (196, 220, 233),
    'cp_arena': (191, 136, 73), 'cp_white': (239, 234, 213),
    'cp_rubber': (77, 115, 123), 'cp_play': (203, 141, 65),
}
CATALOG = []
FONT = next((str(p) for p in (Path('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'),
            Path('/usr/share/fonts/google-noto/NotoSans-Bold.ttf'), Path('C:/Windows/Fonts/arialbd.ttf'))
            if p.exists()), 'DejaVuSans.ttf')


def compact_model(model, folder, name):
    factor = .8 if folder in ('YugorskyPark', 'CentralPark') else .82 if name == 'circus_garden' else 1
    if factor == 1: return
    groups = {child: group['name'] for group, outline in zip(model.groups, model.outliner) for child in outline['children']}
    for element in model.elements:
        group = groups.get(element['uuid'], '')
        vertices = list(element.get('vertices', {}).values()) or [element['from'], element['to']]
        x = sum(v[0] for v in vertices) / len(vertices); z = sum(v[2] for v in vertices) / len(vertices)
        anchor = None
        if folder == 'CentralPark':
            if any(word in group for word in ('Palace architectural', 'Post office and theatre', 'Civic architecture')):
                if abs(x) > 82 and abs(z) > 75: anchor = (109 if x > 0 else -109, 105 if z > 0 else -105)
                elif x < -82: anchor = (-110, 15)
                elif x > 82: anchor = (105, 15)
                elif z > 95: anchor = (0, 117)
            if 'Lenin monument' in group: anchor = (0, 57)
            if '2026 light sculptures' in group:
                points = [(-23,-40),(26,-48),(-26,-58),(-22.5,-59),(-29,-59),(27,-27),(-24,14),(25,16),(-24,26),(25,28)]
                anchor = min(points, key=lambda a: (x-a[0])**2+(z-a[1])**2)
        def move(v):
            if anchor:
                # Preserve landmark and decorative dimensions; compress gaps between them.
                v[0] += anchor[0] * (.84 if abs(anchor[0]) > 80 else factor) - anchor[0]
                v[2] += anchor[1] * (.84 if anchor == (0,117) else factor) - anchor[1]
            else: v[0] *= factor; v[2] *= factor
        for key in ('from','to','origin'):
            if key in element: move(element[key])
        for v in element.get('vertices',{}).values():move(v)


def export(model, folder, name):
    compact_model(model, folder, name)
    path = ROOT / 'SourceAssets/models' / folder / name
    model.save(path.with_suffix('.bbmodel'))
    model.export_obj(path.with_suffix('.obj'))
    target = ROOT / 'Assets/Art/Models' / folder
    target.mkdir(parents=True, exist_ok=True)
    for suffix in ('.obj', '.mtl'):
        shutil.copy2(path.with_suffix(suffix), target / (name + suffix))
    CATALOG.append({'id': name, 'folder': folder, 'units': 'metres',
                    'license': 'CC0-1.0; original generated geometry',
                    'files': {s: name + '.' + s for s in ('bbmodel', 'obj', 'mtl')}})


def text(model, word, center, height, color, yaw=0):
    font = ImageFont.truetype(FONT, 22)
    box = font.getbbox(word)
    image = Image.new('L', (box[2] + 1, box[3] - box[1] + 1))
    ImageDraw.Draw(image).text((0, -box[1]), word, font=font, fill=255)
    pixel = height / image.height
    angle = math.radians(yaw)
    for y in range(image.height):
        x = 0
        while x < image.width:
            if image.getpixel((x, y)) < 100:
                x += 1
                continue
            first = x
            while x < image.width and image.getpixel((x, y)) >= 100:
                x += 1
            local = ((first + x) / 2 - image.width / 2) * pixel
            model.cube('Letter ' + word, (center[0] + local * math.cos(angle),
                       center[1] + (image.height / 2 - y) * pixel,
                       center[2] - local * math.sin(angle)),
                       ((x - first) * pixel, pixel, .10), color, rotation_y=yaw)


def wall_segment(model, name, radius, angle, width_angle, bottom, height, color):
    # Flat panels close the shell; their tangential width slightly overlaps neighbours.
    a = angle
    model.cube(name, (radius * math.cos(a), bottom + height / 2, radius * math.sin(a)),
               (radius * width_angle * 1.02, height, .24), color,
               rotation_y=90 - math.degrees(a))


def ring(model, name, inner, outer, y, color, sides=96, top_y=None):
    vertices = []
    for radius, level in ((inner, y), (outer, y if top_y is None else top_y)):
        vertices += [(radius * math.cos(i * math.tau / sides), level,
                      radius * math.sin(i * math.tau / sides)) for i in range(sides)]
    return model.mesh(name, vertices, [[i, (i + 1) % sides,
        (i + 1) % sides + sides, i + sides] for i in range(sides)], color)


LANDSCAPE_FLATS = []


def terrain_height(x, z, half):
    distance = min((math.hypot(max(0, abs(x - cx) - w / 2), max(0, abs(z - cz) - d / 2))
                    for cx, cz, w, d in LANDSCAPE_FLATS), default=20)
    blend = min(1, max(0, (distance - .9) / 8))
    blend = blend * blend * (3 - 2 * blend)
    return blend * (.65 + .55 * math.sin(x * .065) * math.cos(z * .045)
                    + .7 * math.sin(x * .022 + z * .031) ** 2)


def terrain(model, half, step=4):
    model.group('Graded snow on lawns only, continuous rolling terrain')
    for x in range(-half, half, step):
        for z in range(-half, half, step):
            v = [(a, terrain_height(a, b, half), b)
                 for a, b in ((x, z), (min(half, x + step), z),
                              (min(half, x + step), min(half, z + step)), (x, min(half, z + step)))]
            model.mesh('Snow covered lawn', v, [[0, 3, 2], [0, 2, 1]], 'cp_snow')


def path(model, x, z, width, length):
    model.group('Swept pavement, stone kerbs and paving joints')
    model.cube('Cleared walkway', (x, .115, z), (width, .22, length), 'cp_path')
    if length > width:
        for side in (-1, 1):
            model.cube('Stone path kerb', (x + side * (width / 2 + .12), .13, z), (.24, .26, length), 'cp_concrete')
        for dz in range(-int(length / 2) + 1, int(length / 2), 3):
            model.cube('Pavement transverse joint', (x, .228, z + dz), (width, .008, .025), 'cp_tile_joint')
    else:
        for side in (-1, 1):
            model.cube('Stone path kerb', (x, .13, z + side * (length / 2 + .12)), (width, .26, .24), 'cp_concrete')
        for dx in range(-int(width / 2) + 1, int(width / 2), 3):
            model.cube('Pavement transverse joint', (x + dx, .228, z), (.025, .008, length), 'cp_tile_joint')


def paved_plaza(model, x, z, width, depth):
    model.cube('Swept stone plaza', (x, .075, z), (width, .15, depth), 'cp_paving')
    for dx in range(-int(width / 2) + 2, int(width / 2), 4):
        model.cube('Stone slab joint', (x + dx, .152, z), (.024, .006, depth), 'cp_tile_joint')
    for dz in range(-int(depth / 2) + 2, int(depth / 2), 4):
        model.cube('Stone slab joint', (x, .152, z + dz), (width, .006, .024), 'cp_tile_joint')


def street(model, x, z, width, length):
    model.cube('Cleared asphalt road', (x, .09, z), (width, .18, length), 'cp_asphalt')
    for dz in range(-int(length / 2) + 2, int(length / 2), 7):
        model.cube('Road centre dashed marking', (x, .184, z + dz), (.13, .008, 3), 'cp_white')
    for side in (-1, 1):
        model.cube('Road kerb', (x + side * (width / 2 + .2), .21, z), (.4, .4, length), 'cp_concrete')


def pavilion(model, name, x, z, width, depth, toilet=False):
    model.group(name)
    model.cube(name + ' wall', (x, 1.65, z), (width, 3.3, depth), 'cp_wood')
    model.cube('Flat metal roof', (x, 3.42, z), (width + .7, .3, depth + .7), 'cp_roof')
    for dx in (-width * .3, width * .3):
        model.cube('Front glazing', (x + dx, 1.6, z - depth / 2 - .02),
                   (width * .27, 2.3, .10), 'cp_glass')
    model.cube('Entrance door', (x, 1.2, z - depth / 2 - .10), (1.5, 2.4, .14), 'cp_dark')
    model.cube('Sign backing', (x, 2.9, z - depth / 2 - .18), (width * .65, .65, .13), 'cp_metal')
    text(model, 'WC' if toilet else 'КАФЕ', (x, 2.9, z - depth / 2 - .28), .45, 'cp_white')
    for a in range(int(width)):
        model.cube('Vertical timber facade batten', (x - width / 2 + a, 1.65, z + depth / 2 + .05),
                   (.08, 3.3, .1), 'cp_wood_worn')


def fountain(model, x, z, radius):
    model.group('Winter fountain and raised stone rim')
    cylinder(model, 'Fountain pedestal', (x, .04, z), (x, .4, z), radius + .5, 'cp_concrete', 48)
    disc(model, 'Water surface', (x, .42, z), radius, radius, 'cp_water', 48)
    for i in range(12):
        a = i * math.tau / 12
        cylinder(model, 'Coloured fountain jet', (x + radius * .55 * math.cos(a), .43,
                 z + radius * .55 * math.sin(a)), (x + radius * .55 * math.cos(a), 1.6 + i % 3 * .3,
                 z + radius * .55 * math.sin(a)), .045, 'cp_jet', 5)
    return {'id': 'fountain', 'surfaceY': .42,
            'outline': [[x + (radius + .7) * math.cos(i * math.tau / 48),
                         z + (radius + .7) * math.sin(i * math.tau / 48)] for i in range(48)]}


def reusable_furniture():
    # The canonical furniture comes from the teammate's Forged Figures Park library.
    source = ROOT / 'SourceAssets/models/forged-figures-park'
    destination = ROOT / 'SourceAssets/models/SharedWinter'; destination.mkdir(parents=True, exist_ok=True)
    target = ROOT / 'Assets/Art/Models/SharedWinter'; target.mkdir(parents=True, exist_ok=True)
    for original, name in [('Bench','park_bench'),('Light','park_lamp')]:
        for ext in ('bbmodel','obj','mtl'):
            data = (source / (original + '.' + ext)).read_text()
            if ext == 'obj': data = data.replace('mtllib '+original+'.mtl','mtllib '+name+'.mtl')
            (destination / (name+'.'+ext)).write_text(data)
            if ext != 'bbmodel': (target / (name+'.'+ext)).write_text(data)
        CATALOG.append({'id':name,'folder':'SharedWinter','source':'Reused from Forged Figures Park','units':'metres','files':{e:name+'.'+e for e in ('bbmodel','obj','mtl')}})


def mammoth():
    model = Model('Bronze park mammoth, adult 1:1', COLORS)
    model.group('Faceted bronze body and head')
    ellipsoid(model, 'Heavy body', (0, 2.4, .1), (1.06, 1.30, 1.66), 'cp_bronze', 11, 12, 5, .04)
    ellipsoid(model, 'Shoulder hump', (0, 3.25, -.65), (.93, 1.05, 1.1), 'cp_bronze', 12, 10, 4, .03)
    ellipsoid(model, 'Head', (0, 2.9, -1.55), (.77, .87, .83), 'cp_bronze', 13, 10, 4, .03)
    for sign in (-1, 1):
        ellipsoid(model, 'Small ear', (sign * .77, 2.9, -1.32), (.18, .56, .42), 'cp_bronze_light', 19, 7, 3, 0)
        for z in (-.95, 1.1):
            cylinder(model, 'Leg', (sign * .62, .18, z), (sign * .65, 1.9, z), .32, 'cp_bronze', 7, .4)
        ellipsoid(model, 'Eye', (sign * .60, 3.2, -2.02), (.065, .065, .045), 'cp_dark', 0, 6, 2, 0)
        points = [(sign * .4, 2.68, -2.12), (sign * .65, 2.30, -2.65),
                  (sign * .99, 2.42, -3.32), (sign * 1.14, 2.88, -3.70), (sign * 1.08, 3.22, -3.65)]
        for i in range(len(points) - 1):
            cylinder(model, 'Sweeping bronze tusk', points[i], points[i + 1], .14 - i * .027,
                     'cp_bronze_light', 6, .11 - i * .027)
    trunk = [(0, 2.65, -2.13), (0, 1.9, -2.40), (0, 1.0, -2.64), (0, .35, -2.93), (0, .55, -3.24)]
    for i in range(len(trunk) - 1):
        cylinder(model, 'Trunk', trunk[i], trunk[i + 1], .28 - i * .04, 'cp_bronze', 8, .24 - i * .04)
    cylinder(model, 'Tail', (0, 2.6, 1.65), (.1, 1.35, 2.0), .075, 'cp_bronze', 5, .045)
    export(model, 'SharedWinter', 'bronze_mammoth')


def snow_crown():
    cap = Model('Reusable faceted snow crown', COLORS)
    ellipsoid(cap, 'Snow cap', (0, 0, 0), (1, .24, 1), 'cp_snow', 2, 9, 3, .06)
    export(cap, 'SharedWinter', 'snow_crown')


def layout_common(half, seed):
    rng = random.Random(seed)
    trees = []
    # Two tree-lined perimeter promenades; random islands kept outside central attractions.
    for side in (-1, 1):
        for z in range(-half + 12, half - 10, 13):
            for x in (side * (half - 12), side * (half - 27)):
                trees.append({'assetId': rng.choice(['oak', 'birch', 'pine', 'spruce', 'maple']),
                              'x': x, 'y': terrain_height(x, z, half), 'z': z,
                              'yaw': rng.randrange(360), 'scale': rng.uniform(.48, .72)})
    return {'trees': trees, 'benches': [], 'lamps': [], 'waterBodies': [], 'mammoths': [], 'labels': []}


def yugorsky():
    model = Model('Yugorsky Park — winter approximate reconstruction, metres', COLORS)
    global LANDSCAPE_FLATS
    LANDSCAPE_FLATS = [(0, 0, 10, 220), *[(0, z, 202, 5) for z in (-75, -15, 48, 85)],
                       *[(x, 0, 5, 194) for x in (-92, 92)], (0, -15, 45, 41), (-47, 53, 58, 53),
                       (65, -68, 34, 35), (-70, -68, 15, 13), (-57, -18, 38, 35),
                       (59, 1, 26, 42), (61, 76, 46, 22), (0, 79, 45, 8), (41, 42, 23, 23),
                       (-18, 95, 10, 10), (40, -42, 24, 16), (-42, 13, 30, 20)]
    terrain(model, 110)
    model.group('Wide pedestrian axes and central plazas')
    path(model, 0, 0, 10, 210)
    path(model, 0, -75, 194, 5)
    for z in (-15, 48): path(model, 0, z, 38, 5)
    path(model, 0, 85, 70, 5)
    for x in (-92, 92): path(model, x, 0, 5, 180)
    paved_plaza(model, 0, -15, 43, 39)
    paved_plaza(model, -47, 53, 55, 50)
    data = layout_common(110, 233)
    paved_plaza(model, -24, -28, 44, 21)
    data['mammoths'] = [{'x': -15, 'z': -27, 'scale': 1.0, 'yaw': 90},
                        {'x': -25, 'z': -29, 'scale': .90, 'yaw': 90},
                        {'x': -34, 'z': -26, 'scale': .82, 'yaw': 85},
                        {'x': -20, 'z': -36, 'scale': .42, 'yaw': 100},
                        {'x': -29, 'z': -37, 'scale': .46, 'yaw': 75}]
    # Walk-in shop is a separate reusable model with real wall openings.
    pavilion(model, 'Public toilet block', -70, -68, 10, 6, True)
    for x in (55, 62, 69, 76):
        for z in (-84, -89):
            cylinder(model, 'Cafe table', (x, .05, z), (x, .73, z), .08, 'cp_metal', 6)
            cylinder(model, 'Round table top', (x, .73, z), (x, .82, z), .8, 'cp_wood', 8)
    model.group('Fan-shaped amphitheatre')
    for row in range(7):
        radius = 8 + row * 1.8
        for i in range(25):
            a = math.radians(15 + i * 6)
            model.cube('Amphitheatre timber tier', (-48 + radius * math.cos(a), .26 + row * .20,
                       46 + radius * math.sin(a)), (1.75, .32, 1.3), 'cp_wood', rotation_y=90 - math.degrees(a))
    cylinder(model, 'Low stage', (-48, .05, 46), (-48, .24, 46), 7.5, 'cp_wood', 32)
    data['waterBodies'].append(fountain(model, 41, 42, 8))
    model.group('Children playground, swings and climbing pyramid')
    model.cube('Playground impact mat', (-57, .07, -18), (34, .10, 27), 'cp_rubber')
    for x, z in ((-65, -22), (-51, -14)):
        for dx in (-1.6, 1.6):
            cylinder(model, 'Climbing timber strut', (x + dx, .1, z), (x, 5.2, z), .12, 'cp_wood', 6)
        cylinder(model, 'Play tower', (x, .1, z), (x, 3.1, z), 1.5, 'cp_wood_worn', 6)
        model.cube('Slide', (x, 1.7, z - 2.1), (1.0, .15, 4.7), 'cp_play', rotation=(40, 0, 0))
    for x in (-72, -67):
        cylinder(model, 'Swing upright', (x, .1, -3), (x, 3.3, -3), .09, 'cp_metal', 6)
    cylinder(model, 'Swing crossbar', (-72, 3.3, -3), (-67, 3.3, -3), .1, 'cp_metal', 6)
    for x in (-70.7, -68.3):
        for dx in (-.25, .25): cylinder(model, 'Swing cable', (x + dx, 3.2, -3), (x + dx, .7, -3), .018, 'cp_metal', 4)
        model.cube('Swing seat', (x, .68, -3), (.7, .10, .45), 'cp_wood')
    model.group('Sports court, skate park, table tennis')
    model.cube('Padel court', (59, .08, 1), (20, .12, 36), 'cp_rubber')
    for dx in (-10, 10):
        for z in range(-17, 20, 6): cylinder(model, 'Court fence post', (59 + dx, .1, z), (59 + dx, 3, z), .045, 'cp_metal', 4)
    model.cube('Court centre net', (59, .54, 1), (20, 1.0, .045), 'cp_frame')
    for z in (-16, 18): model.cube('Court end line', (59, .15, z), (18, .02, .10), 'cp_white')
    model.cube('Skate park concrete pad', (61, .10, 76), (43, .18, 19), 'cp_concrete')
    for x in (48, 63, 75):
        model.cube('Skate bank ramp', (x, .6, 76), (4.5, .25, 7), 'cp_metal', rotation=(16, 0, 0))
    for x in (-27, -17, 17, 27):
        model.cube('Table tennis top', (x, .84, 79), (2.74, .10, 1.525), 'cp_rubber')
        model.cube('Table tennis net', (x, .97, 79), (.03, .15, 1.525), 'cp_white')
        for dx in (-.8, .8): model.cube('Table support', (x + dx, .4, 79), (.15, .8, 1), 'cp_metal')
    model.group('Preserved memorial, quiet northern garden')
    model.cube('Memorial base', (-18, .22, 95), (6, .44, 4), 'cp_concrete')
    model.cube('Plain memorial stone', (-18, 1.75, 96), (2.6, 3.2, .6), 'cp_dark')
    text(model, 'ПАМЯТИ МИРНЫХ ЖИТЕЛЕЙ', (-18, 2.4, 95.65), .20, 'cp_white')
    for z in (-72, -48, 13, 75):
        for x in (-12, 12):
            data['benches'].append({'x': x, 'z': z, 'yaw': 90 if x < 0 else -90})
    for x in range(-78, 89, 16):
        for z in (-81, 91): data['lamps'].append({'x': x, 'z': z})
    for z in range(-55, 73, 20):
        for x in (-12, 12): data['lamps'].append({'x': x, 'z': z})
    data['labels'] = [{'text': 'ЮГОРСКИЙ ПАРК', 'x': 0, 'y': 3.4, 'z': -94},
                      {'text': 'ДРУЖБА ЮГРЫ И МАКЕЕВКИ', 'x': 0, 'y': 1.2, 'z': -36}]
    model.group('Workout zone with horizontal bars, parallel bars and exercise stations')
    model.cube('Workout resilient floor', (40, .1, -42), (23, .18, 15), 'cp_rubber')
    for x in (32, 36, 40, 44):
        for z in (-46, -43):
            cylinder(model, 'Workout upright', (x, .2, z), (x, 2.8, z), .065, 'cp_metal', 6)
        cylinder(model, 'Pull-up bar', (x, 2.75, -46), (x, 2.75, -43), .04, 'cp_play', 6)
    for x in (46, 48):
        for z in (-41, -37): cylinder(model, 'Parallel bar upright', (x, .2, z), (x, 1.3, z), .055, 'cp_metal', 6)
        cylinder(model, 'Parallel handrail', (x, 1.3, -41), (x, 1.3, -37), .055, 'cp_play', 6)
    model.group('Timber pergola and social seating garden')
    paved_plaza(model, -42, 13, 27, 18)
    for x in (-52, -32):
        for z in (7, 19): cylinder(model, 'Pergola timber post', (x, .15, z), (x, 3.1, z), .15, 'cp_wood', 4)
    for x in range(-53, -30, 2):
        model.cube('Pergola shade slat', (x, 3.1, 13), (.16, .22, 15), 'cp_wood_worn')
    for z in (7, 19):
        model.cube('Pergola lintel', (-42, 3, z), (23, .35, .28), 'cp_wood')
        for x in (-48, -39): data['benches'].append({'x': x, 'z': z, 'yaw': 0 if z < 13 else 180})
    for x in (55, 62, 69, 76):
        for z in (-84, -89):
            for dx in (-1.25, 1.25):
                model.cube('Cafe terrace chair seat', (x + dx, .47, z), (.48, .09, .48), 'cp_wood')
                model.cube('Cafe terrace chair back', (x + dx * 1.16, .79, z), (.09, .64, .48), 'cp_wood')
                for dz in (-.18, .18):
                    cylinder(model, 'Cafe chair leg', (x + dx, .15, z + dz), (x + dx, .46, z + dz), .025, 'cp_metal', 4)
    model.group('Court markings and wire mesh enclosure')
    for x in (49, 69):
        for z in range(-16, 20, 2):
            cylinder(model, 'Court mesh vertical', (x, .3, z), (x, 3, z), .012, 'cp_frame', 4)
        for y in (.7, 1.4, 2.1, 2.8): cylinder(model, 'Court mesh horizontal', (x, y, -17), (x, y, 19), .012, 'cp_frame', 4)
    for x in (54, 64): model.cube('Court service line', (x, .155, 1), (.09, .014, 34), 'cp_white')
    model.group('Rope climbing nets and low balance course')
    for y in (1, 1.5, 2, 2.5):
        cylinder(model, 'Playground horizontal rope', (-68, y, -27), (-62, y, -27), .024, 'cp_gold', 5)
    for x in range(-68, -61):
        cylinder(model, 'Playground vertical rope', (x, .5, -27), (x, 3, -27), .024, 'cp_gold', 5)
    for i in range(10):
        cylinder(model, 'Balance stepping log', (-45 + i * 1.3, .15, -28), (-45 + i * 1.3, .45 + i % 3 * .15, -28), .32, 'cp_wood', 8)
    model.group('Street furniture, recycling bins, bicycle racks and visitor maps')
    for z in (-63, -43, 9, 29, 66):
        for x in (-11, 11):
            data['benches'].append({'x': x, 'z': z, 'yaw': 90 if x < 0 else -90})
            h = terrain_height(x, z + 2.3, 110)
            cylinder(model, 'Park litter bin', (x, h + .05, z + 2.3), (x, h + .95, z + 2.3), .25, 'cp_metal', 8)
            cylinder(model, 'Bin rim', (x, h + .95, z + 2.3), (x, h + 1.01, z + 2.3), .28, 'cp_wood_worn', 8)
    for x in (-22, -20.5, -19, -17.5):
        for z in (-88, -87): cylinder(model, 'Bicycle stand upright', (x, .1, z), (x, .85, z), .035, 'cp_metal', 6)
        cylinder(model, 'Bicycle stand crossbar', (x, .85, -88), (x, .85, -87), .035, 'cp_metal', 6)
    for x in (-18, 18):
        for dx in (-.8, .8): cylinder(model, 'Visitor map upright', (x + dx, .1, -86), (x + dx, 2.6, -86), .06, 'cp_metal', 6)
        model.cube('Park information map frame', (x, 1.8, -86), (1.85, 1.5, .15), 'cp_wood')
        model.cube('Park information green map', (x, 1.8, -86.09), (1.65, 1.3, .025), 'cp_rubber')
        for dx in (-.5, 0, .5): model.cube('Map pathways', (x + dx, 1.8, -86.11), (.035, 1.05, .02), 'cp_gold')
    model.group('Planting groups in graded lawns')
    rng = random.Random(919)
    for x in range(-80, 85, 12):
        for z in range(-60, 75, 12):
            xx, zz = x + rng.uniform(-2, 2), z + rng.uniform(-2, 2)
            distance = min(math.hypot(max(0, abs(xx - cx) - w / 2), max(0, abs(zz - cz) - d / 2))
                           for cx, cz, w, d in LANDSCAPE_FLATS)
            if distance < 3: continue
            data['trees'].append({'assetId': rng.choice(['birch', 'pine', 'spruce', 'maple']),
                                  'x': xx, 'y': terrain_height(xx, zz, 110), 'z': zz,
                                  'scale': rng.uniform(.38, .68), 'yaw': rng.randrange(360)})
            for dx, dz in ((2, 1), (-2, -1)):
                h = terrain_height(xx + dx, zz + dz, 110)
                ellipsoid(model, 'Dormant ornamental grass clump', (xx + dx, h + .35, zz + dz),
                          (.65, .35, .65), 'cp_wood_worn', int(abs(xx)), 6, 3, 0)
    data['lamps'] = [p for p in data['lamps'] if all(math.hypot(p['x']-m['x'], p['z']-m['z']) > 13 for m in data['mammoths'])]
    data['trees'] = [p for p in data['trees'] if not (-48 < p['x'] < 1 and -43 < p['z'] < -15)]
    export(model, 'YugorskyPark', 'yugorsky_park')
    save_layout('YugorskyPark', data)


def circus():
    global LANDSCAPE_FLATS
    model = Model('Kosmos circus — 60m overall diameter, 30m high, 1:1 metres', COLORS)
    def roof_y(x, z): return 24 + z * .1
    model.group('Closed opaque reflected glazing and continuous facade')
    sides = 128
    for i in range(sides):
        a, b = i * math.tau / sides, (i + 1) * math.tau / sides
        x, z = 27.1 * math.cos(a), 27.1 * math.sin(a)
        top = roof_y(x, z) - 2
        for low, high in ((.1, 4.2), (4.2, 10.1), (10.1, top)):
            wall_segment(model, 'Opaque exterior glass — no view into auditorium', 27.1, a,
                         math.tau / sides * 1.02, low, high - low, 'cp_glass')
        wall_segment(model, 'Aluminium vertical mullion', 27.3, a, .004, .1, top, 'cp_frame')
        for y in (4.2, 7.2, 10.1, 13.1, 16.1, 19.1):
            if y < top:
                model.cube('Window transom', (x * 1.01, y, z * 1.01), (1.38, .08, .14),
                           'cp_frame', rotation_y=90 - math.degrees(a))
        outer = [(r * math.cos(t), roof_y(r * math.cos(t), r * math.sin(t)) + dy,
                  r * math.sin(t)) for r, t, dy in ((27.1, a, -2), (30, a, 0), (30, b, 0), (27.1, b, -2))]
        model.mesh('Deep overhanging soffit', outer, [[0, 1, 2, 3]], 'cp_wood_worn')
        rim = [(30 * math.cos(t), roof_y(0, 30 * math.sin(t)) + dy, 30 * math.sin(t))
               for t, dy in ((a, 0), (b, 0), (b, .65), (a, .65))]
        model.mesh('Metal roof edge', rim, [[0, 1, 2, 3]], 'cp_frame')
        model.mesh('Sloping closed circular roof', [(0, 24.65, 0),
                   (30 * math.cos(a), roof_y(0, 30 * math.sin(a)) + .65, 30 * math.sin(a)),
                   (30 * math.cos(b), roof_y(0, 30 * math.sin(b)) + .65, 30 * math.sin(b))],
                   [[0, 2, 1]], 'cp_roof')
    cylinder(model, 'Low technical lantern', (0, 25, 12), (0, 29.7, 12), 4, 'cp_roof', 24, 3.2)
    cylinder(model, 'Lantern weather cap', (0, 29.7, 12), (0, 30, 12), 3.4, 'cp_frame', 24)
    for i in range(8):
        a = i * math.tau / 8
        wall_segment(model, 'Opaque ground-floor plinth', 27.35, a, .78, .08, .65, 'cp_concrete')
    text(model, 'ЦИРК КОСМОС', (0, 23.6, -29.8), 1.9, 'cp_gold')
    for x in (-17.8, -16.3):
        points = [(x, 24, -27.8)]
        for i in range(8):
            a = i * math.pi / 4; r = 1.5 if i % 2 == 0 else .3
            points.append((x + math.cos(a) * r, 24 + math.sin(a) * r, -27.8))
        model.mesh('Four-point Kosmos roof star', points, [[0, 1 + i, 1 + (i + 1) % 8] for i in range(8)], 'cp_gold')
    model.group('Closed entrance doors, show posters and ticket windows')
    for x in (-4.2, -2.1, 0, 2.1, 4.2):
        model.cube('Entrance metal door frame', (x, 1.45, -27.35), (1.95, 2.8, .26), 'cp_frame')
        model.cube('Closed smoked glass door', (x, 1.45, -27.52), (1.65, 2.55, .08), 'cp_dark')
        model.cube('Door pull handle', (x + .55, 1.4, -27.64), (.05, .6, .05), 'cp_gold')
    for x in (-13, 13):
        model.cube('Circus poster frame', (x, 3.3, -23.9), (5, 5.2, .28), 'cp_gold')
        model.cube('Circus poster blue board', (x, 3.3, -24.1), (4.65, 4.9, .06), 'cp_seat_blue')
        text(model, 'КОСМОС', (x, 4.7, -24.18), .52, 'cp_gold')
        text(model, 'ЦИРК', (x, 2.4, -24.18), .85, 'cp_white')
    for row in range(5):
        model.cube('Broad entrance stair', (0, .08 * (5 - row), -28.1 - row * .5),
                   (18, .16 * (5 - row), .55), 'cp_concrete')
    export(model, 'CircusKosmos', 'circus_kosmos_exterior')

    interior = Model('Kosmos circus interior — foyer, auditorium, expanded 18m ring and accessible seating', COLORS)
    interior.group('Continuous floor, separate foyer and closed auditorium shell')
    disc(interior, 'Interior stone floor', (0, .13, 0), 26.9, 26.9, 'cp_wall', 128)
    disc(interior, 'Closed auditorium ceiling', (0, 22.2, 0), 23.3, 23.3, 'cp_ceiling', 128)
    for i in range(128):
        a = i * math.tau / 128
        if abs(math.cos(a)) < .082 and math.sin(a) < 0: continue
        wall_segment(interior, 'Auditorium wall separating foyer from arena', 23.1, a, math.tau / 128,
                     .13, 21.9, 'cp_wall' if math.sin(a) < -.65 else 'cp_ceiling')
        if math.sin(a) > -.65:
            radius = 22.85 + .12 * (i % 2)
            wall_segment(interior, 'Pleated full-height acoustic curtain', radius, a, math.tau / 128,
                         6.6, 15, 'cp_curtain' if i % 3 else 'cp_seat')
    interior.cube('Entrance passage lintel', (0, 4, -23), (4.2, 1.8, .45), 'cp_wall')
    for x in (-2.05, 2.05):
        interior.cube('Arena entry portal jamb', (x, 1.55, -22.95), (.25, 2.9, .6), 'cp_gold')
    interior.group('18 metre sand ring with four accessible entry gaps')
    cylinder(interior, 'Expanded eighteen metre ring', (0, .14, 0), (0, .21, 0), 9, 'cp_arena', 128)
    for i in range(128):
        a = i * math.tau / 128
        if min(abs(math.sin(a)), abs(math.cos(a))) < .20: continue
        wall_segment(interior, 'Padded ring barrier', 9.15, a, math.tau / 128, .15, .35, 'cp_curtain')
        wall_segment(interior, 'White ring edge piping', 9.15, a, math.tau / 128, .50, .045, 'cp_white')
    interior.group('1850 individual seats, tier floors, numbered sections and radial aisles')
    for row in range(21):
        radius, height = 10.7 + row * .53, .25 + row * .235
        for i in range(104):
            if i % 13 < 3: continue
            a = i * math.tau / 104
            interior.cube('Auditorium tier', (radius * math.cos(a), height / 2,
                          radius * math.sin(a)), (radius * math.tau / 104 * 1.04, height, .68),
                          'cp_concrete', rotation_y=90 - math.degrees(a))
            seat = 'cp_seat_blue' if row < 13 else 'cp_seat'
            interior.cube('Seat cushion', (radius * math.cos(a), height + .25, radius * math.sin(a)),
                          (.46, .10, .45), seat, rotation_y=90 - math.degrees(a))
            interior.cube('Seat back', ((radius + .21) * math.cos(a), height + .49, (radius + .21) * math.sin(a)),
                          (.46, .48, .10), seat, rotation_y=90 - math.degrees(a))
        for aisle in range(8):
            if aisle == 6: continue  # Front entrance is a level, accessible vomitory to the ring.
            a = (aisle * 13 + .5) * math.tau / 104
            for half in (0, 1):
                r = radius - .16 + half * .32
                h = max(.13, height - .13 + half * .13)
                interior.cube('Radial aisle stair tread', (r * math.cos(a), h / 2, r * math.sin(a)),
                              (max(1.0, r * .11), h, .34), 'cp_wall', rotation_y=90 - math.degrees(a))
    for x in (-1.6, 1.6):
        interior.cube('Accessible companion seat cushion', (x, .6, -7.5), (.46, .10, .45), 'cp_seat_blue')
        interior.cube('Accessible companion seat back', (x, .84, -7.72), (.46, .48, .10), 'cp_seat_blue')
    for aisle in range(8):
        a = (aisle * 13 + .5) * math.tau / 104
        if aisle == 6: continue
        for side in (-1, 1):
            start = (10.9 * math.cos(a) + side * .65 * math.sin(a), 1.18,
                     10.9 * math.sin(a) - side * .65 * math.cos(a))
            end = (21.5 * math.cos(a) + side * .65 * math.sin(a), 6.5,
                   21.5 * math.sin(a) - side * .65 * math.cos(a))
            cylinder(interior, 'Auditorium aisle handrail', start, end, .035, 'cp_gold', 5)
    interior.group('Foyer cloakroom, ticket control and refreshment counter')
    for x, label in ((-10, 'ГАРДЕРОБ'), (10, 'БУФЕТ')):
        interior.cube(label + ' counter', (x, .77, -23.3), (6.2, 1.25, 1.05), 'cp_wood')
        interior.cube('Counter top', (x, 1.43, -23.3), (6.4, .10, 1.15), 'cp_gold')
        text(interior, label, (x, 2.5, -23.9), .38, 'cp_gold')
        for dx in (-2, -1, 0, 1, 2):
            cylinder(interior, 'Foyer brass coat rack', (x + dx, 1.6, -22.6), (x + dx, 2.4, -22.6), .026, 'cp_gold', 5)
    for x in (-20, 20):
        interior.cube('Foyer settee', (x, .52, -15), (3.4, .5, 1), 'cp_seat')
        interior.cube('Foyer settee back', (x, .97, -14.6), (3.4, .65, .18), 'cp_seat')
    for x in (-10, 0, 10):
        cylinder(interior, 'Foyer pendant suspension', (x, 3.2, -24.8), (x, 4.5, -24.8), .025, 'cp_gold', 5)
        cylinder(interior, 'Warm luminous foyer pendant', (x, 3, -24.8), (x, 3.2, -24.8), .48, 'cp_lamp_glow', 12)
    text(interior, 'МАНЕЖ' , (0, 3, -23.3), .42, 'cp_gold')
    text(interior, 'ВЫХОД', (0, 2.8, -26.65), .42, 'cp_gold', 180)
    interior.group('Backstage red curtain, overhead rig, aerial hoops and trapeze')
    for x in range(-4, 5):
        interior.cube('Backstage curtain fold', (x * .44, 2.5, 10.1 + (x % 2) * .1), (.5, 4.6, .32), 'cp_curtain')
    ring(interior, 'Circular overhead lighting truss', 9.7, 10.1, 14.7, 'cp_metal', 64)
    for i in range(16):
        a = i * math.tau / 16
        cylinder(interior, 'Truss suspension wire', (10 * math.cos(a), 14.7, 10 * math.sin(a)),
                 (10 * math.cos(a), 22, 10 * math.sin(a)), .028, 'cp_metal', 5)
        cylinder(interior, 'Ceiling radial structural rib', (0, 22, 0), (22 * math.cos(a), 20.7, 22 * math.sin(a)), .075, 'cp_metal', 6)
    for x in (-2.5, 2.5):
        cylinder(interior, 'Trapeze rope', (x, 11, 0), (x, 21.8, 0), .024, 'cp_gold', 5)
    cylinder(interior, 'Trapeze bar', (-2.5, 11, 0), (2.5, 11, 0), .045, 'cp_gold', 6)
    export(interior, 'CircusKosmos', 'circus_kosmos_interior')

    park = Model('Kosmos circus — graded lawns, clear promenade and fountain forecourt', COLORS)
    LANDSCAPE_FLATS = [(0, 0, 76, 76), (0, -51, 67, 40), (0, 0, 5, 190),
                       *[(0, z, 185, 5) for z in (-75, -41, 49)], *[(x, 0, 5, 160) for x in (-56, 56)]]
    terrain(park, 95)
    paved_plaza(park, 0, -51, 65, 38)
    path(park, 0, -63.9, 5, 52.2)
    path(park, 0, 63.9, 5, 52.2)
    for z in (-75, -41, 49): path(park, 0, z, 175, 5)
    for x in (-56, 56): path(park, x, 0, 5, 150)
    data = layout_common(95, 694)
    for x in (-18, 18): data['waterBodies'].append(fountain(park, x, -53, 5))
    for x in (-45, 45):
        for z in (-65, -42, -13, 21, 49): data['benches'].append({'x': x, 'z': z, 'yaw': 90 if x < 0 else -90})
    for x in (-35, 35, -64, 64):
        for z in (-72, -40, 10, 48): data['lamps'].append({'x': x, 'z': z})
    for x in (-36, 36):
        for z in (-30, -12, 12, 30):
            data['trees'].append({'assetId': 'spruce', 'x': x, 'y': terrain_height(x, z, 95), 'z': z, 'scale': .43, 'yaw': 0})
    export(park, 'CircusKosmos', 'circus_garden')
    save_layout('CircusKosmos', data)


def save_layout(folder, data):
    for body in data.get('waterBodies', []):
        body['boundary'] = [{'x': x, 'y': z} for x, z in body['outline']]
    for kind in ('benches', 'lamps'):
        for item in data.get(kind, []): item['y'] = terrain_height(item['x'], item['z'], 140)
    factor = .8 if folder in ('YugorskyPark','CentralPark') else .82
    for category in ('trees','benches','lamps','mammoths','holidayTrees','labels'):
        for item in data.get(category,[]): item['x'] *= factor; item['z'] *= factor
    for body in data.get('waterBodies',[]):
        body['outline'] = [[x * factor,z * factor] for x,z in body['outline']]
        body['boundary'] = [{'x':x,'y':z} for x,z in body['outline']]
    source = ROOT / 'SourceAssets/models' / folder / 'layout.json'
    source.write_text(json.dumps(data, ensure_ascii=False, indent=2))
    shutil.copy2(source, ROOT / 'Assets/Art/Models' / folder / 'layout.json')



def holiday_tree():
    model = Model('Decorated New Year spruce 22 metres', {**COLORS,
        'cp_fir': (31, 77, 62), 'cp_light_gold': (255, 213, 122), 'cp_light_ice': (177, 225, 247)})
    model.group('Evergreen tiers with snow edges')
    cylinder(model, 'Trunk', (0, 0, 0), (0, 4, 0), .42, 'cp_wood', 8)
    for i in range(10):
        y = 1.0 + i * 1.85
        radius = 6.6 * (1 - i / 11)
        cylinder(model, 'Fir crown tier', (0, y, 0), (0, y + 4.0, 0), radius, 'cp_fir', 14, .05)

    model.group('Gold garlands and red gold ornaments')
    for i in range(120):
        y = 1.8 + i / 119 * 18.5
        radius = max(.5, 6.2 * (1 - y / 23))
        a = i / 120 * math.tau * 6
        pos = (radius * math.cos(a), y, radius * math.sin(a))
        ellipsoid(model, 'Warm garland bulb', pos, (.105, .105, .105), 'cp_light_gold', i, 5, 2, 0)
        if i % 4 == 0:
            ellipsoid(model, 'Christmas bauble', (pos[0] * 1.03, y - .35, pos[2] * 1.03),
                      (.24, .28, .24), 'cp_red' if i % 8 else 'cp_gold', i, 7, 3, 0)
    points = [(0, 22.4, -.05)]
    for i in range(10):
        a = math.pi / 2 + i * math.pi / 5
        radius = 1.10 if i % 2 == 0 else .46
        points.append((radius * math.cos(a), 22.4 + radius * math.sin(a), -.05))
    model.mesh('Golden star', points, [[0, 1 + i, 1 + (i + 1) % 10] for i in range(10)], 'cp_light_gold')
    export(model, 'SharedWinter', 'holiday_spruce')


def add_palace(model):
    model.group('Donbass Palace architectural backdrop — measured 52x44x34m')
    # Historic L-shaped five-storey wings and rounded seven-storey corner turret.
    model.cube('Palace long wing', (-112, 11.7, 15), (22, 23.4, 52), 'cp_palace')
    model.cube('Palace south return wing', (-101, 11.7, -7), (44, 23.4, 10), 'cp_palace')
    for y in (.8,4.7,8.9,13.1,17.3,21.8,23.5):
        model.cube('Projecting east stone cornice',(-100.6,y,15),(.8,.32,52.4),'cp_white')
        model.cube('South wing continuous cornice',(-101,y,-12.1),(44,.32,.6),'cp_white')
    cylinder(model,'Rounded corner turret',(-101,.1,-7),(-101,29,-7),10.2,'cp_palace',48)
    for floor in range(5):
        y=2.7+floor*4.2
        for row in range(10):
            z=-7+row*4.5
            model.cube('Recessed east window',(-100.85,y,z),(.14,2.55,1.55),'cp_glass')
            for dz in (-.88,.88):model.cube('White window jamb',(-100.65,y,z+dz),(.20,2.9,.13),'cp_white')
            model.cube('Window stone sill',(-100.5,y-1.42,z),(.55,.17,2),'cp_white')
            model.cube('Window transom',(-100.60,y+.45,z),(.2,.08,1.6),'cp_frame')
        for col in range(8):
            x=-121+col*5.2
            model.cube('South wing window',(x,y,-12.13),(2.0,2.55,.13),'cp_glass')
            for dx in (-1.1,1.1):model.cube('South window jamb',(x+dx,y,-12.25),(.16,2.8,.22),'cp_white')
    for i in range(13):
        a=-math.pi*.55+i*math.pi/12
        for floor in range(7):
            y=2.8+floor*3.9
            x,z=-101+math.cos(a)*10.22,-7+math.sin(a)*10.22
            model.cube('Curved turret window',(x,y,z),(1.6,2.2,.12),'cp_glass',rotation_y=90-math.degrees(a))
        x,z=-101+math.cos(a)*10.3,-7+math.sin(a)*10.3
        cylinder(model,'Turret pilaster',(x,.7,z),(x,29.3,z),.14,'cp_white',8)
    for y in (4.8,9,13.2,17.4,21.6,25.8,29.3):
        ring(model,'Turret moulded cornice',10.15,10.6,y,'cp_white',48)
    model.cube('Green mansard east wing',(-112,24.5,15),(23,2,52.5),'cp_roof')
    for row in range(10):
        z=-6+row*4.6
        cylinder(model,'Curved dormer pediment',(-99.8,24.7,z),(-99.65,24.7,z),1.25,'cp_white',16,1.25)
        model.cube('Dormer glazing',(-99.5,24.9,z),(.15,1.6,1.5),'cp_glass')
    for j in range(10):
        y=29.4+j*.43;r=10.4*math.sqrt(max(.02,1-(j/10)**2))
        cylinder(model,'Segmented green dome',(-101,y,-7),(-101,y+.45,-7),r,'cp_roof',48,10.4*math.sqrt(max(.01,1-((j+1)/10)**2)))
    cylinder(model,'Dome finial',(-101,33.5,-7),(-101,34,-7),.12,'cp_gold',8,.025)
    model.cube('Stone entrance portico',(-97,3.8,-18),(10,.6,3),'cp_white')
    for x in (-101,-93):cylinder(model,'Portico columns',(x,.1,-18),(x,3.5,-18),.27,'cp_white',12)
    # Requested decorative coat of arms. Location on facade is an artistic placement, not photo verified.
    model.group('Palace architectural requested heraldic panel')
    model.cube('Heraldic backdrop',(-89.8,19.5,-7),(.2,5.3,5.2),'cp_palace')
    for side in (-1,1):
        for i in range(8):
            z=-7+side*(.7+i*.22);y=20.1+math.sin(i/8*math.pi)*1.25
            model.cube('Silver eagle feather',(-89.6,y,z),(.12,1.7-i*.08,.18),'cp_white',rotation=(side*15,0,side*(15+i*4)))
        ellipsoid(model,'Eagle head',(-89.5,21.1,-7+side*.52),(.12,.27,.25),'cp_white',1,10,5,0)
        cylinder(model,'Eagle curved neck',(-89.5,19.7,-7),(-89.5,21.0,-7+side*.5),.17,'cp_white',8)
    model.cube('Red heraldic breast shield',(-89.4,19.3,-7),(.15,1.1,.85),'cp_red')
    model.cube('Heraldic silver ribbon',(-89.45,17.9,-7),(.12,.27,3.3),'cp_white')
    text(model,'ДОНБАСС ПАЛАС',(-89.7,27,-7),.65,'cp_gold',-90)


def square():
    palette = {**COLORS, 'cp_palace': (210, 197, 175), 'cp_granite': (119, 72, 59),
               'cp_light_gold': (255, 213, 122), 'cp_light_ice': (177, 225, 247)}
    model = Model('Donetsk Lenin Square — festive winter reconstruction', palette)
    global LANDSCAPE_FLATS
    LANDSCAPE_FLATS = [(0, 0, 162, 172), (-87, 0, 12, 280), (86, 0, 12, 280),
                       (-110, 15, 35, 85), (105, 15, 30, 85), (0, 117, 75, 35)]
    terrain(model, 140)
    model.group('Large stone square and landscaped borders')
    for x in range(-78, 80, 4):
        for z in range(-83, 85, 4):
            if any(abs(x - cx) < 11 and abs(z - cz) < 15 for cx in (-60, 60) for cz in (4, 52)): continue
            model.cube('Swept square granite slab', (x, .06, z), (3.97, .12, 3.97), 'cp_paving')
    for x in (-64, -32, 0, 32, 64): path(model, x, 0, 3, 170)
    for z in (-72, -40, 0, 40, 72): path(model, 0, z, 160, 3)
    add_palace(model)
    model.group('Post office and theatre city edges, approximate massing')
    model.cube('Post office main wing', (105, 12, 15), (25, 24, 76), 'cp_concrete')
    model.cube('Post office tower', (105, 17, -25), (22, 34, 20), 'cp_palace')
    model.cube('Post office snow cornice', (105, 34.2, -25), (24, .8, 22), 'cp_frame')
    for floor in range(6):
        for row in range(13):
            model.cube('Post office window', (92.4, 3 + floor * 3.5, -18 + row * 5.2),
                       (.1, 1.9, 1.4), 'cp_glass')
    model.cube('Theatre back volume', (0, 11, 117), (65, 22, 25), 'cp_palace')
    for x in range(-27, 30, 6): cylinder(model, 'Theatre portico column', (x, .1, 102), (x, 17, 102), .65, 'cp_frame', 8)
    model.cube('Theatre snow pediment', (0, 18, 102), (68, 2, 8), 'cp_frame')
    model.group('Lenin monument, granite pedestal and pylon')
    model.cube('Monument lower base', (0, .5, 57), (12, 1, 10), 'cp_granite')
    model.cube('Tall granite pedestal', (0, 4.2, 57), (4.7, 7.4, 4), 'cp_granite')
    model.cube('Bronze overcoat silhouette', (0, 10, 57), (2.6, 4.4, 1.45), 'cp_bronze')
    for x in (-.6, .6): model.cube('Statue leg', (x, 8.15, 57), (.65, 2.4, .75), 'cp_bronze')
    ellipsoid(model, 'Statue head', (0, 13.05, 57), (.70, .83, .67), 'cp_bronze', 4, 8, 4, 0)
    cylinder(model, 'Statue lowered arm', (-1.25, 11.6, 57), (-1.25, 9.3, 56.9), .35, 'cp_bronze', 6)
    cylinder(model, 'Statue extended arm', (1.1, 11.6, 57), (2.6, 11.0, 56.8), .33, 'cp_bronze', 6)
    cylinder(model, '42 metre three-sided stainless steel pylon', (10, .15, 60), (10, 42.15, 60), 1.6, 'cp_frame', 3)
    model.group('Gift boxes and festive illumination arches')
    for i in range(8):
        x, z = (-11 if i % 2 else 11), -18 + (i // 2) * 2.3
        size = 1.2 + i % 3 * .4
        model.cube('Large wrapped Christmas present', (x, size / 2, z), (size, size, size), 'cp_red' if i % 2 else 'cp_gold')
        model.cube('Gift ribbon', (x, size / 2 + .02, z), (.16, size + .1, size + .1), 'cp_light_gold')
    for x in (-39, 39):
        for z in (-55, -34, -13, 8, 29):
            for i in range(18):
                a = i * math.pi / 17
                ellipsoid(model, 'Warm arch fairy light', (x + 3.2 * math.cos(a), 2 + 3.2 * math.sin(a), z),
                          (.12, .12, .12), 'cp_light_gold', 1, 5, 2, 0)
            for side in (-1, 1): cylinder(model, 'Arch upright', (x + side * 3.2, .1, z),
                                         (x + side * 3.2, 2.1, z), .07, 'cp_light_gold', 5)

    for side in (-1, 1):
        x, z = side * 23, -35
        ellipsoid(model, 'Festive light reindeer body', (x, 1.4, z), (.5, .65, 1.2), 'cp_light_ice', 2, 7, 3, .04)
        ellipsoid(model, 'Reindeer head', (x, 2.35, z - .9), (.33, .45, .5), 'cp_light_ice', 3, 6, 3, 0)
        for dx in (-.3, .3):
            for dz in (-.6, .6): cylinder(model, 'Reindeer leg', (x + dx, .1, z + dz), (x + dx, 1.4, z + dz), .06, 'cp_light_ice', 5)
            cylinder(model, 'Reindeer antler', (x + dx, 2.5, z - .9), (x + dx * 2, 3.2, z - .8), .045, 'cp_light_ice', 4)
    data = layout_common(140, 2027)
    data['holidayTrees'] = [{'x': 0, 'z': -10, 'scale': 1.0}]
    for x in (-55, 55):
        for z in (-65, -12, 40): data['holidayTrees'].append({'x': x, 'z': z, 'scale': .28})
    data['trees'] = [t for t in data['trees'] if abs(t['x']) > 120 or abs(t['z']) > 70]
    for z in (-64, -30, 12, 45, 80):
        for x in (-76, 76):
            data['benches'].append({'x': x, 'z': z, 'yaw': 90 if x < 0 else -90})
            data['lamps'].append({'x': x - (5 if x > 0 else -5), 'z': z + 4})
    data['labels'] = [{'text': 'ПЛОЩАДЬ ЛЕНИНА', 'x': 0, 'y': 3.1, 'z': -86}]
    model.group('2026 light sculptures — polar bear with ball, penguins and swans')
    for x, z, scale in ((-23, -40, 1.0), (26, -48, .72)):
        def ep(name, offset, radii, material='cp_sculpture'):
            ellipsoid(model, name, (x + offset[0] * scale, offset[1] * scale, z + offset[2] * scale),
                      tuple(r * scale for r in radii), material, 3, 10, 5, 0)
        ep('Faceted illuminated polar bear body', (0, 1.8, 0), (1.3, 1.9, .92))
        ep('Polar bear head', (0, 3.7, -.1), (.95, .88, .8))
        ep('Polar bear muzzle', (0, 3.5, -.8), (.62, .42, .4))
        ep('Polar bear black nose', (0, 3.6, -1.12), (.23, .16, .15), 'cp_dark')
        for side in (-1, 1):
            ep('Polar bear round ear', (side * .68, 4.35, 0), (.3, .32, .22))
            ep('Polar bear paw foot', (side * .66, .35, -.15), (.48, .35, .7))
            ep('Polar bear holding arm', (side * 1.10, 2.15, -.4), (.42, .85, .45))
            ep('Polar bear eye', (side * .38, 3.92, -.81), (.07, .08, .045), 'cp_dark')
        ep('Golden glowing ball held by bear', (0, 1.9, -1.15), (.76, .76, .76), 'cp_light_gold')
    for x, z, scale in ((-26, -58, 1), (-22.5, -59, .72), (-29, -59, .65), (27, -27, 1)):
        ellipsoid(model, 'Penguin glowing body', (x, 1.0 * scale, z), (.6 * scale, .95 * scale, .5 * scale), 'cp_sculpture', 2, 9, 4, 0)
        ellipsoid(model, 'Penguin belly', (x, .9 * scale, z - .39 * scale), (.43 * scale, .66 * scale, .15 * scale), 'cp_white', 2, 8, 4, 0)
        ellipsoid(model, 'Penguin head', (x, 1.95 * scale, z), (.43 * scale, .44 * scale, .42 * scale), 'cp_sculpture', 2, 9, 4, 0)
        cylinder(model, 'Penguin golden beak', (x, 1.9 * scale, z - .35 * scale), (x, 1.86 * scale, z - .72 * scale), .14 * scale, 'cp_gold', 5, .02)
        for side in (-1, 1):
            ellipsoid(model, 'Penguin flipper', (x + side * .59 * scale, 1.05 * scale, z), (.18 * scale, .62 * scale, .24 * scale), 'cp_sculpture', 2, 7, 3, 0)
            ellipsoid(model, 'Penguin eye', (x + side * .18 * scale, 2.05 * scale, z - .37 * scale), (.045, .045, .04), 'cp_dark', 2, 6, 3, 0)
    for x, z, side in ((-24, 14, 1), (25, 16, -1), (-24, 26, -1), (25, 28, 1)):
        ellipsoid(model, 'Illuminated swan body', (x, .7, z), (1.1, .6, 1.75), 'cp_sculpture', 5, 10, 4, 0)
        points = [(x, .8, z - 1.1), (x + side * .30, 1.5, z - 1.6),
                  (x + side * .4, 2.5, z - 1.5), (x, 3, z - 1.8), (x - side * .35, 2.7, z - 2)]
        for i in range(len(points) - 1): cylinder(model, 'Swan S-shaped neck', points[i], points[i + 1], .14, 'cp_sculpture', 7)
        cylinder(model, 'Swan golden beak', points[-1], (points[-1][0], 2.6, z - 2.45), .13, 'cp_gold', 5, .025)
        for side_wing in (-1, 1):
            for i in range(5):
                cylinder(model, 'Swan wing light rib', (x + side_wing * .55, .7, z + .7),
                         (x + side_wing * (1.5 + i * .12), 1.2 + i * .16, z - .8 + i * .45), .045, 'cp_light_gold', 5)
    model.group('Snowflake avenue, light curtain canopy and geometric photo frames')
    for x in (-37, 37):
        for z in range(-65, 48, 16):
            for side in (-1, 1): cylinder(model, 'Light canopy column', (x + side * 3.4, .1, z), (x + side * 3.4, 5.2, z), .055, 'cp_metal', 5)
            cylinder(model, 'Canopy overhead cable', (x - 3.4, 5.2, z), (x + 3.4, 5.2, z), .018, 'cp_metal', 4)
            for dx in range(-3, 4):
                for dy in (0, .35, .7, 1.05):
                    ellipsoid(model, 'Cool-white light curtain bulb', (x + dx, 5.2 - dy - abs(dx) * .1, z),
                              (.065, .065, .065), 'cp_light_ice', 1, 5, 2, 0)
            for angle in range(0, 360, 60):
                a = math.radians(angle)
                start = (x, 4.5, z - .08); end = (x + .9 * math.cos(a), 4.5 + .9 * math.sin(a), z - .08)
                cylinder(model, 'Six-arm luminous snowflake', start, end, .035, 'cp_light_ice', 5)
                for side in (-1, 1):
                    b = a + side * math.radians(130)
                    q = (x + .65 * math.cos(a), 4.5 + .65 * math.sin(a), z - .08)
                    cylinder(model, 'Snowflake branch', q, (q[0] + .24 * math.cos(b), q[1] + .24 * math.sin(b), q[2]), .025, 'cp_light_ice', 5)
    for x, z in ((-48, -42), (48, -43), (-48, 15), (48, 15)):
        for a in range(6):
            t, u = (a * math.tau / 6), ((a + 1) * math.tau / 6)
            cylinder(model, 'Hexagonal illuminated photo frame', (x + 2.4 * math.cos(t), 2.4 + 2.4 * math.sin(t), z),
                     (x + 2.4 * math.cos(u), 2.4 + 2.4 * math.sin(u), z), .08, 'cp_light_gold', 6)
    text(model, 'С НОВЫМ ГОДОМ!', (0, 4.7, -65), 1.3, 'cp_light_ice')
    for x in (-12, 12): cylinder(model, 'New Year greeting arch support', (x, .15, -65), (x, 5.8, -65), .075, 'cp_metal', 6)
    text(model, 'РОССИЯ', (0, 1.8, 32), 2.2, 'cp_light_ice')
    model.group('Civic architecture — articulated windows, cornices, doors and shopfronts')
    for x in (-110, 105):
        front = -94.6 if x < 0 else 92.15
        for floor in range(7 if x < 0 else 6):
            y = 1.6 + floor * 3.5
            model.cube('Continuous facade cornice', (front, y, 15), (.32, .18, 75), 'cp_frame')
            for z in range(-17, 48, 5):
                for side in (-1, 1): model.cube('Classical window side trim', (front + (.03 if x < 0 else -.03), y + 1.5, z + side * .9), (.22, 2.2, .14), 'cp_frame')
                model.cube('Projecting window sill', (front + (.1 if x < 0 else -.1), y + .5, z), (.5, .15, 2), 'cp_frame')
        for z in (-12, 4, 20, 36):
            model.cube('Ground-floor shop glazing', (front, 1.65, z), (.17, 2.7, 4), 'cp_glass')
            model.cube('Entrance awning', (front + (1.0 if x < 0 else -1), 3.5, z), (2.1, .18, 4.6), 'cp_wood')
    for x in (-125, -95):
        model.cube('Palace corner pavilion', (x, 17, -23), (7, 34, 9), 'cp_palace')
        cylinder(model, 'Palace corner roof lantern', (x, 34, -23), (x, 37, -23), 4, 'cp_roof', 8, 1)
    for z in (-105, 95):
        for x in (-109, 109):
            model.cube('Surrounding city block', (x, 10, z), (38, 20, 36), 'cp_palace' if x < 0 else 'cp_concrete')
            for floor in range(5):
                for dx in range(-15, 17, 5):
                    model.cube('City block window', (x + dx, 2.5 + floor * 3.5, z - 18.1), (1.8, 2, .12), 'cp_glass')
    street(model, -87, 0, 11, 265)
    street(model, 86, 0, 11, 265)
    for x in (-87, 86):
        for z in (-73, 78):
            for dz in range(-3, 4): model.cube('Pedestrian zebra crossing', (x, .19, z + dz), (9.5, .01, .5), 'cp_white')
    model.group('Snowy lawn islands, ornamental planting and winter fountain')
    for x in (-60, 60):
        for z in (4, 52):
            ellipsoid(model, 'Graded snow covered lawn', (x, -.12, z), (10.7, .65, 14.5), 'cp_snow', 2, 16, 5, 0)
    data['waterBodies'].append(fountain(model, -53, 70, 5.5))
    for x in (-60, 60):
        for z in (-3, 8, 45, 59):
            data['trees'].append({'assetId': 'spruce' if z % 2 else 'birch', 'x': x + (3 if z % 2 else -3),
                                  'y': .3, 'z': z, 'scale': .43, 'yaw': z})
    for z in (-53, -29, -2, 23, 45, 76):
        for x in (-71, 71):
            data['lamps'].append({'x': x, 'z': z})
    export(model, 'CentralPark', 'lenin_square_winter')
    save_layout('CentralPark', data)


if __name__ == '__main__':
    reusable_furniture(); mammoth(); holiday_tree(); yugorsky(); circus(); square()
    path = ROOT / 'SourceAssets/models/campaign_catalog.json'
    path.write_text(json.dumps({'units': 'metres', 'assets': CATALOG}, ensure_ascii=False, indent=2))
    print('Generated', len(CATALOG), 'editable Blockbench models and Unity OBJ/MTL exports')
