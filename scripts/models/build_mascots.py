"""Articulated low-poly actors in metres, native Blockbench hierarchy and Unity rigid-joint parts."""
import copy
import json
import math
import shutil
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / '.agents/skills/make-donetsk-object/scripts'))
from bbmodel import Model
from geometry import cylinder, ellipsoid

COLORS = {'fur': (101, 69, 46), 'fur_light': (140, 101, 66), 'fur_dark': (65, 45, 34),
          'ivory': (225, 214, 181), 'black': (26, 25, 26), 'white': (225, 225, 213),
          'grey': (124, 132, 134), 'grey_light': (150, 156, 153), 'pink': (181, 113, 104),
          'orange': (225, 100, 25), 'tiger': (189, 111, 45), 'eye': (174, 151, 59),
          'skin': (191, 142, 113), 'hair': (67, 45, 34), 'coat': (151, 31, 40),
          'coat_dark': (105, 23, 33), 'gold': (201, 168, 80), 'blue': (40, 62, 84)}
CATALOG = []


class Actor:
    def __init__(self, ident, title):
        self.ident = ident; self.model = Model(title, dict(COLORS)); self.parts = []; self.active = None

    def joint(self, name, pivot, parent=None):
        self.model.group(name)
        self.model.groups[-1]['origin'] = list(pivot)
        self.active = {'name': name, 'parent': parent or '', 'pivot': list(pivot), 'elements': []}
        self.parts.append(self.active)

    def blob(self, name, center, radii, color, sides=14, rings=6):
        if self.ident in ("mammoth","elephant","tiger","dog"): sides=max(sides,18); rings=max(rings,8)
        if self.ident == 'ugolyok': sides = max(sides, 24); rings = max(rings, 12)
        return ellipsoid(self.model, name, center, radii, color, 3, sides, rings, .005)

    def tube(self, name, start, end, radius, color, top=None, sides=10):
        return cylinder(self.model, name, start, end, radius, color, max(sides, 20) if self.ident == 'ugolyok' else sides, top)

    def export(self, height_hint):
        base = ROOT / 'SourceAssets/models/mascots' / self.ident
        target = ROOT / 'Assets/Art/Models/Mascots' / self.ident
        (base / 'parts').mkdir(parents=True, exist_ok=True); (target / 'parts').mkdir(parents=True, exist_ok=True)
        by_name = {g['name']: g for g in self.model.groups}
        outline = {p['name']: self.model.outliner[i] for i, p in enumerate(self.parts)}
        roots = []
        for p in self.parts:
            if p['parent']: outline[p['parent']]['children'].append(outline[p['name']])
            else: roots.append(outline[p['name']])
        # Each exported part is local to its anatomical joint; Unity assembles the same hierarchy.
        for i, p in enumerate(self.parts):
            ids = {x for x in outline[p['name']]['children'] if isinstance(x, str)}
            part = Model(p['name'], dict(self.model.colors)); part.group(p['name'])
            for e in self.model.elements:
                if e['uuid'] not in ids: continue
                e = copy.deepcopy(e)
                for key in ('from', 'to', 'origin'):
                    if key in e: e[key] = [e[key][k] - p['pivot'][k] for k in range(3)]
                if e['type'] == 'mesh': e['vertices'] = {key: [v[k] - p['pivot'][k] for k in range(3)] for key, v in e['vertices'].items()}
                part.elements.append(e); part.outliner[0]['children'].append(e['uuid'])
            part.export_obj(base / 'parts' / (p['name'] + '.obj'))
            for ext in ('.obj', '.mtl'): shutil.copy2(base / 'parts' / (p['name'] + ext), target / 'parts' / (p['name'] + ext))
        self.model.outliner = roots
        (base / (self.ident + '.bbmodel')).write_text(json.dumps(self.model.to_dict(), ensure_ascii=False))
        self.model.export_obj(base / (self.ident + '.obj'))
        manifest = {'id': self.ident, 'name': self.model.name, 'units': 'metres', 'heightApprox': height_hint,
                    'rig': 'rigid joints; head, limbs and appendages separate; idle and walk-in-place supported',
                    'parts': [{k: v for k, v in p.items() if k != 'elements'} for p in self.parts]}
        (base / 'rig.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2))
        shutil.copy2(base / 'rig.json', target / 'rig.json')
        for ext in ('.obj', '.mtl'): shutil.copy2(base / (self.ident + ext), target / (self.ident + ext))
        points = [v for e in self.model.elements for v in e.get('vertices', {}).values()]
        points += [e[k] for e in self.model.elements if e['type'] == 'cube' for k in ('from', 'to')]
        dimensions = [round(max(v[k] for v in points) - min(v[k] for v in points), 3) for k in range(3)]
        triangles = sum(sum(len(f['vertices']) - 2 for f in e['faces'].values()) if e['type'] == 'mesh' else 12 for e in self.model.elements)
        CATALOG.append({'id': self.ident, 'type': self.ident, 'dimensionsMetres': dimensions, 'pivot': [0, 0, 0], 'triangles': triangles, 'heightMetres': dimensions[1], 'source': 'Original generated mesh; reference notes in docs/research/mascots.md',
                        'license': 'CC0-1.0 geometry; Ugolyok character identity belongs to FC Shakhtar',
                        'partsFolder': self.ident + '/parts', 'files': [self.ident + '/' + n for n in (self.ident + '.bbmodel', self.ident + '.obj', self.ident + '.mtl', 'rig.json')]})


def tusk(model, points):
    # A single tapering surface avoids gaps where the ivory bends back on itself.
    rings, vertices, faces = [], [], []
    knots = [points[0], *points, points[-1]]
    for i in range(len(points)-1):
        for j in range(4):
            t = j / 4
            rings.append([.5 * (2*b + (c-a)*t + (2*a-5*b+4*c-d)*t*t +
                                (3*b-a-3*c+d)*t*t*t) for a,b,c,d in zip(*knots[i:i+4])])
    rings.append(points[-1])
    sides = 10
    for i, center in enumerate(rings):
        tangent = [b-a for a,b in zip(rings[max(0,i-1)], rings[min(i+1,len(rings)-1)])]
        length = math.hypot(*tangent)
        x,y,z = [v/length for v in tangent]
        yz = math.hypot(y,z)
        u,v = (0,z/yz,-y/yz), (-yz,x*y/yz,x*z/yz)
        radius = .148 - .138 * (i/(len(rings)-1))**1.25
        for j in range(sides):
            angle = j * math.tau / sides
            vertices.append([p+radius*(a*math.cos(angle)+b*math.sin(angle)) for p,a,b in zip(center,u,v)])
            if i:
                a = (i-1)*sides + j
                b = (i-1)*sides + (j+1)%sides
                faces.append([a,b,b+sides,a+sides])
    faces.extend([list(reversed(range(sides))),list(range(len(vertices)-sides,len(vertices)))])
    model.mesh('Swept ivory tusk',vertices,faces,'ivory')


def proboscidean(ident, mammoth):
    a = Actor(ident, 'Woolly mammoth — articulated anatomy' if mammoth else 'Circus Asian elephant — articulated anatomy')
    fur = 'fur' if mammoth else 'grey'; light = 'fur_light' if mammoth else 'grey_light'
    y = 2.15 if mammoth else 1.9
    a.joint('Body', (0, y, 0))
    a.blob('Heavy ribcage', (0, y, .15), (1.0, 1.10, 1.60), fur, 18, 8)
    a.blob('Shoulder mass', (0, y + .42, -.68), (.93, 1.18 if mammoth else .9, 1.12), fur, 16, 7)
    a.blob('Rounded pelvis', (0, y, 1.1), (.88, .95, .88), fur)
    for side in (-1,1):
        a.blob('Anatomical shoulder blade',(side*.68,y+.10,-.77),(.35,.91,.72),fur,20,10)
        a.blob('Anatomical hip muscle',(side*.64,y-.12,1.0),(.38,.75,.66),fur,20,10)
    if mammoth:
        # Continuous undercoat follows the belly and tucks into the shoulders.
        a.blob('Winter undercoat', (0, 1.57, .13), (.87, .64, 1.36), 'fur_dark', 22, 10)
        a.blob('Sloping mantle', (0, 2.85, -.44), (.91, .98, 1.27), fur, 24, 10)
        for side in (-1, 1):
            a.blob('Rounded winter flank', (side * .68, 1.91, .11), (.34, .80, 1.16), fur, 22, 10)
            a.blob('Shoulder ruff', (side * .65, 2.77, -.89), (.29, .66, .64), light)
    a.joint('Head', (0, y + .45, -1.15), 'Body')
    a.blob('High domed forehead', (0, y + .70, -1.5), (.75, .91, .78), fur, 16, 7)
    a.blob('Muzzle and trunk root', (0, y + .12, -1.95), (.55, .55, .48), light)
    if mammoth:
        for i in range(-2, 3):
            a.blob('Swept forelock', (i * .17, 3.40 - abs(i) * .055, -1.99 + i*i * .03),
                   (.18, .24, .24), light)
    for side in (-1, 1):
        a.blob('Eye socket', (side * .60, y + .56, -1.94), (.15, .12, .10), 'fur_dark' if mammoth else 'grey_light')
        a.blob('Dark eye with catchlight', (side * .665, y + .58, -1.99), (.076, .081, .071) if mammoth else (.067, .071, .056), 'black', 10, 4)
        if mammoth:
            a.blob('Eye glint', (side * .705, y + .613, -2.045), (.021, .023, .017), 'white', 7, 3)
        else:
            a.blob('Eye glint', (side * .687, y + .602, -2.041), (.015, .016, .009), 'white', 7, 3)
            a.tube('Curved lid', (side * .54, y+.673, -2.026), (side * .72, y+.66, -1.982), .029, 'grey_light', .017)
        if mammoth:
            a.blob('Soft cheek', (side * .52, 2.43, -1.91), (.202, .177, .172), fur)
            pts = [(side * .42, y + .02, -2.06), (side * .64, y - .35, -2.55),
                   (side * .88, y - .42, -3.08), (side * 1.0, y - .12, -3.45),
                   (side * .80, y + .36, -3.58), (side * .43, y + .58, -3.38)]
            tusk(a.model, pts)
            continue
        pts = [(side * .35, y + .02, -2.08), (side * .42, y - .13, -2.52), (side * .39, y -.03, -2.82)]
        for j in range(len(pts) - 1):
            a.tube('Curved ivory tusk', pts[j], pts[j+1], max(.025, .14 - j * .023), 'ivory', max(.008, .117 - j * .023), 12)
    for side in (-1, 1):
        a.joint('Ear' + ('L' if side < 0 else 'R'), (side * .65, y + .5, -1.25), 'Head')
        a.blob('Ear outer lobe', (side * .85, y + .38, -1.24), (.19, .45 if mammoth else .73, .4 if mammoth else .66), fur)
        a.blob('Ear inner crease', (side * 1.015, y + .38, -1.29), (.035, .28 if mammoth else .49, .24 if mammoth else .43), light)
    pts = [(0, y + .1, -2.12), (0, y - .65, -2.40), (.03, .52, -2.63), (.15, .38, -2.99)]
    for i in range(3):
        a.joint('Trunk' + str(i), pts[i], 'Head' if i == 0 else 'Trunk' + str(i-1))
        a.tube('Flexible trunk segment', pts[i], pts[i+1], .27 - i * .065, light, .205 - i * .065, 14)
        for j in range(4):
            t = (j + 1) / 5; q = tuple(pts[i][k] * (1-t) + pts[i+1][k] * t for k in range(3))
            a.blob('Trunk skin crease', q, (.24 - i * .06, .024, .20 - i * .05), fur, 12, 3)
    for side in (-1, 1):
        for front, z in ((True, -.9), (False, 1.12)):
            suffix = ('Front' if front else 'Hind') + ('L' if side < 0 else 'R')
            a.joint('Leg' + suffix, (side * .64, 1.72, z), 'Body')
            a.tube('Thick upper leg', (side * .64, 1.85, z), (side * .70, .83, z + .05), .37, fur, .29, 12)
            a.joint('Shin' + suffix, (side * .70, .83, z + .05), 'Leg' + suffix)
            a.tube('Lower leg', (side * .70, .88, z + .05), (side * .72, .20, z - .02), .29, light, .28, 12)
            a.blob('Padded foot', (side * .72, .20, z - .09), (.34, .20, .43), fur, 14, 5)
            for dx in (-.17, 0, .17): a.blob('Toenail', (side * .72 + dx, .13, z - .46), (.065, .075, .035), 'ivory', 7, 3)
    a.joint('Tail', (0, 2.15, 1.55), 'Body')
    a.tube('Tail', (0, 2.15, 1.55), (.08, 1.0, 1.87), .055, fur, .035, 8)
    a.blob('Tail tuft', (.08, .95, 1.87), (.10, .19, .10), 'fur_dark')
    a.export(3.9 if mammoth else 3.25)


def quadruped(ident, tiger):
    a = Actor(ident, 'Bengal tiger — articulated circus animal' if tiger else 'Circus collie — articulated dog')
    scale = 1 if tiger else .60
    a.joint('Body', (0, 1.0 * scale, 0))
    # Anatomical longitudinal torso with stripes following curved skin, pale underside.
    verts=[]; faces={'tiger': [], 'black': [], 'white': []}
    for row in range(17):
        z = -1.0 + row / 16 * 2.1; w = .28 + .15 * math.sin(row / 16 * math.pi)
        for j in range(18):
            t = j * math.tau / 18
            verts.append((math.cos(t)*w*scale, (1.01 + math.sin(t)*.43)*scale, z*scale))
    for row in range(16):
        for j in range(18):
            t = (j+.5)*math.tau/18
            pale = math.sin(t) < -.45
            stripe = (row + int(1.7*math.sin(t*3))) % 4 == 0
            color = 'white' if pale else 'black' if (stripe if tiger else abs(math.cos(t)) > .2) else 'tiger'
            x=row*18+j; y=row*18+(j+1)%18
            faces[color].extend([[x,y,x+18],[y,y+18,x+18]])
    for color, fs in faces.items():
        if fs: a.model.mesh('Anatomical torso ' + color, verts, fs, color)
    for side in (-1,1):
        a.blob('Defined shoulder muscle',(side*.26*scale,1.0*scale,-.64*scale),(.22*scale,.44*scale,.40*scale),'tiger' if tiger else 'black',20,10)
        a.blob('Powerful hindquarter',(side*.24*scale,.99*scale,.71*scale),(.25*scale,.40*scale,.40*scale),'tiger' if tiger else 'black',20,10)
    a.joint('Head', (0, 1.26*scale, -.94*scale), 'Body')
    a.blob('Skull', (0, 1.35*scale, -1.15*scale), (.36*scale,.36*scale,.37*scale), 'tiger' if tiger else 'black')
    for side in (-1,1):
        a.blob('White muzzle pad', (side*.13*scale,1.20*scale,-1.47*scale),(.18*scale,.15*scale,.19*scale),'white')
        a.blob('Eye', (side*.255*scale,1.43*scale,-1.39*scale),(.055*scale,.057*scale,.04*scale),'eye',10,4)
        a.blob('Pupil', (side*.255*scale,1.43*scale,-1.425*scale),(.028*scale,.041*scale,.016*scale),'black',8,3)
        a.blob('Ear', (side*.25*scale,1.64*scale,-1.05*scale),(.13*scale,.18*scale,.10*scale),'black')
        a.blob('Ear inset', (side*.25*scale,1.65*scale,-1.13*scale),(.075*scale,.11*scale,.025*scale),'white')
        if not tiger:
            a.blob('Collie blaze',(0,1.486*scale,-1.467*scale),(.067*scale,.14*scale,.04*scale),'white')
            a.blob('Drop ear tip',(side*.325*scale,1.55*scale,-1.105*scale),(.119*scale,.165*scale,.088*scale),'black')
        if tiger:
            for j in range(3):
                a.tube('Tapered brow stripe',(side*(.04+j*.083),1.64-j*.014,-1.37),
                       (side*(.017+j*.076),1.5-j*.013,-1.504+.024*j),.027,'black',.004,8)
            for i in range(3): a.tube('Cheek stripe',(side*.31*scale,(1.24+i*.1)*scale,-1.13*scale),(side*.24*scale,(1.22+i*.1)*scale,-1.40*scale),.025*scale,'black',.012*scale,5)
    for side in (-1,1):
        a.tube('Upper expressive eyelid',(side*.22*scale,1.465*scale,-1.408*scale),(side*.29*scale,1.455*scale,-1.39*scale),.016*scale,'black',None,8)
        a.blob('Eye glint',(side*.25*scale,1.44*scale,-1.441*scale),(.008*scale,.008*scale,.006*scale),'white',8,4)
        for j in range(3):
            a.tube('Muzzle whisker',(side*.16*scale,(1.20-j*.035)*scale,-1.61*scale),(side*(.43+j*.035)*scale,(1.24-j*.045)*scale,-1.64*scale),.0035*scale,'white',None,5)
    a.blob('Nose', (0,1.27*scale,-1.63*scale),(.07*scale,.045*scale,.055*scale),'pink' if tiger else 'black')
    for side in (-1,1):
        for front,z in ((True,-.73),(False,.82)):
            suffix=('Front' if front else 'Hind')+('L' if side<0 else 'R')
            a.joint('Leg'+suffix,(side*.29*scale,.95*scale,z*scale),'Body')
            a.tube('Upper limb',(side*.29*scale,1.0*scale,z*scale),(side*.31*scale,.44*scale,(z+.04)*scale),.14*scale,'tiger' if tiger else 'black',.10*scale)
            a.joint('Shin'+suffix,(side*.31*scale,.44*scale,(z+.04)*scale),'Leg'+suffix)
            a.tube('Lower limb',(side*.31*scale,.46*scale,(z+.04)*scale),(side*.32*scale,.12*scale,(z-.03)*scale),.10*scale,'tiger' if tiger else 'white',.085*scale)
            a.blob('Paw',(side*.32*scale,.105*scale,(z-.13)*scale),(.15*scale,.105*scale,.23*scale),'white')
            if tiger:
                for y in (.63,.78): a.tube('Limb stripe',(side*.29*scale,(y-.025)*scale,z*scale),(side*.29*scale,(y+.025)*scale,z*scale),.142*scale,'black',None,10)
    a.joint('Tail',(0,1.07*scale,1.02*scale),'Body')
    pts=[(0,1.07*scale,1.02*scale),(.1*scale,.85*scale,1.5*scale),(.24*scale,.9*scale,1.95*scale),(.38*scale,1.13*scale,2.1*scale)]
    for i in range(3):
        for j in range(4):
            lo=tuple(pts[i][k]+(pts[i+1][k]-pts[i][k])*j/4 for k in range(3));hi=tuple(pts[i][k]+(pts[i+1][k]-pts[i][k])*(j+1)/4 for k in range(3))
            a.tube('Ringed tail',lo,hi,.065*scale,'black' if j%2 else 'tiger' if tiger else 'white',.055*scale,8)
    for element in a.model.elements:
        if 'origin' in element: element['origin'][1] *= .72; element['origin'][2] *= .87
        for v in element.get('vertices', {}).values(): v[1] *= .72; v[2] *= .87
    for part in a.parts: part['pivot'][1] *= .72; part['pivot'][2] *= .87
    for group in a.model.groups: group['origin'][1] *= .72; group['origin'][2] *= .87
    a.export(1.31*scale)


def person(ident, kind):
    a=Actor(ident, {'santa':'Ded Moroz — winter park mascot','trainer':'Circus ringmaster — trainer','mole':'Ugolyok — Shakhtar 2012 mascot'}.get(kind, kind.title() + ' — apartment actor'))
    mole=kind=='mole'; santa=kind=='santa'; coat='orange' if mole else 'coat'
    a.model.colors.update({'coat': {'girl':(114,58,98),'boy':(57,106,141),'mother':(80,113,91),'father':(73,89,109),'grandmother':(133,105,143)}.get(kind,COLORS['coat'])})
    a.joint('Body',(0,1.05,0))
    a.blob('Tailored torso',(0,1.18,0),(.39,.50,.23),coat)
    if santa:
        a.tube('Long fur-lined coat',(0,.30,0),(0,1.40,0),.43,'coat',.34,18)
        a.tube('White coat hem',(0,.27,0),(0,.39,0),.45,'white',.45,18)
    if mole:
        for x in (-.226,0,.226):
            strip=[]
            for j in range(13):
                y=.94+j*.047
                for xx in (x-.046,x+.046):
                    z=-.234*math.sqrt(max(.02,1-(xx/.39)**2-((y-1.18)/.5)**2))
                    strip.append((xx,y,z-.005))
            a.model.mesh('Jersey woven stripe',strip,[[i,i+2,i+3,i+1] for i in range(0,24,2)],'black')
        a.model.cube('Club chest badge',( -.17,1.396,-.199),(.11,.14,.025),'gold')
    else:
        a.model.cube('Coat opening gold braid',(0,1.10,-.235),(.035,.80,.025),'gold')
        for y in (.85,1.03,1.21,1.39): a.blob('Gold button',(.08,y,-.248),(.026,.026,.018),'gold',8,3)
    a.model.cube('Waist belt',(0,.91,-.01),(.69,.09,.46),'black')
    a.model.cube('Belt buckle',(0,.91,-.255),(.13,.10,.03),'gold')
    if mole:
        for side in (-1,1):
            a.tube('Football shorts',(side*.18,.85,0),(side*.18,.60,0),.17,'black',.15)
        a.tube('Jersey round collar',(0,1.52,0),(0,1.58,0),.22,'black',.20)
    a.joint('Head',(0,1.58,0),'Body')
    if mole:
        a.blob('Large mascot mole head',(0,1.85,0),(.48,.43,.42),'grey')
        a.blob('Mole long muzzle',(0,1.73,-.36),(.30,.20,.38),'grey_light')
        a.blob('Mole pink nose',(0,1.78,-.69),(.18,.12,.12),'pink')
        for side in (-1,1):
            a.blob('White eye',(side*.19,1.97,-.36),(.11,.12,.07),'white')
            a.blob('Eye pupil',(side*.19,1.97,-.425),(.04,.06,.02),'black')
        for x in (-.15,0,.15): a.tube('Tuft of hair',(x,2.12,.03),(x*.7,2.39,.02),.085,'black',.01,6)
    else:
        a.blob('Head',(0,1.73,0),(.19,.235,.18),'skin')
        a.blob('Nose',(0,1.73,-.19),(.045,.065,.065),'skin')
        for side in (-1,1):
            a.blob('Ear',(side*.19,1.72,0),(.045,.075,.05),'skin')
            a.blob('Eye',(side*.075,1.79,-.17),(.024,.022,.018),'black',8,3)
        if santa:
            a.blob('White beard',(0,1.47,-.15),(.22,.31,.16),'white')
            a.blob('White moustache',(0,1.69,-.22),(.17,.055,.05),'white')
            a.tube('Ded Moroz hat',(0,1.91,0),(.03,2.17,.02),.215,'coat',.06,14)
            a.tube('Hat fur band',(0,1.90,0),(0,1.98,0),.23,'white',.23,14)
        elif kind == 'trainer':
            a.tube('Ringmaster top hat brim',(0,1.94,0),(0,1.98,0),.25,'black',None,16)
            a.tube('Ringmaster top hat',(0,1.98,0),(0,2.25,0),.175,'black',.19,16)
            a.tube('Hat ribbon',(0,1.99,0),(0,2.04,0),.18,'gold',None,16)
    if kind in ('girl','mother','grandmother'):
        a.blob('Styled hair',(0,1.84,.025),(.22,.20,.19),'hair',20,8)
        if kind == 'girl':
            for side in (-1,1):a.blob('Hair braid',(side*.21,1.57,.03),(.065,.25,.07),'hair')
        if kind == 'grandmother':
            a.blob('Silver hair bun',(0,1.88,.16),(.12,.12,.11),'white')
            for side in (-1,1):a.tube('Spectacle lens rim',(side*.075,1.80,-.17),(side*.075,1.80,-.19),.05,'gold',None,12)
    elif kind in ('boy','father'):
        a.blob('Short hair',(0,1.91,.015),(.195,.08,.18),'hair')
    if mole:
        for side in (-1,1):
            a.blob('Upper cheek',(side*.31,1.73,-.31),(.16,.18,.17),'grey_light')
            a.blob('Mole ear',(side*.43,1.99,.04),(.11,.15,.075),'grey')
            a.blob('Catchlight',(side*.183,1.995,-.444),(.014,.019,.008),'white')
            a.blob('Nostril',(side*.068,1.81,-.797),(.025,.018,.009),'black')
            for i in range(3):
                a.tube('Whisker',(side*.21,1.715-i*.037,-.613),(side*.47,1.73-i*.061,-.502),.006,'black',.002)
        for x in (-.30,.30):a.tube('Costume brow',(x,2.08,-.28),(x*.4,2.10,-.36),.045,'grey',.035)
    for side in (-1,1):
        suffix='L' if side<0 else 'R'
        a.joint('Arm'+suffix,(side*.35,1.44,0),'Body')
        if mole:
            a.tube('Sleeve',(side*.35,1.45,0),(side*.46,1.17,-.01),.148,'orange',.125)
            a.tube('Gold trim',(side*.422,1.257,-.009),(side*.44,1.209,-.01),.141,'gold',.137)
            a.tube('White trim',(side*.44,1.209,-.01),(side*.451,1.18,-.01),.137,'white',.133)
            a.joint('Forearm'+suffix,(side*.46,1.17,-.01),'Arm'+suffix)
            a.blob('Sleeve elbow',(side*.46,1.17,-.01),(.135,.138,.135),'orange')
            a.tube('Mole forearm',(side*.46,1.17,-.01),(side*.55,.89,-.03),.12,'grey',.095,18)
            a.blob('Padded goalkeeper glove',(side*.55,.84,-.044),(.139,.17,.121),'ivory')
            a.blob('Thumb',(side*.44,.86,-.10),(.064,.101,.063),'ivory')
            for i in range(3):
                a.blob('Gloved finger',(side*(.475+i*.075),.734,-.098),(.051,.098,.064),'ivory')
        else:
            a.tube('Sleeve',(side*.35,1.45,0),(side*.52,.98,-.015),.145,coat,.11)
            a.tube('Sleeve cuff',(side*.50,1.03,-.015),(side*.54,.93,-.02),.13,'white' if santa else 'gold',.13)
            a.blob('Glove or hand',(side*.55,.85,-.03),(.13,.16,.12),'white' if santa else 'skin')
        a.joint('Leg'+suffix,(side*.18,.82,0),'Body')
        a.tube('Trouser leg',(side*.18,.85,0),(side*.19,.22,.01),.14,'black' if not mole else 'white',.105)
        a.blob('Boot',(side*.19,.13,-.09),(.15,.13,.28),'black' if not mole else 'white')
    if santa:
        a.joint('Staff',(.6,.9,-.03),'ArmR')
        a.tube('Frost staff',(.67,.05,-.10),(.67,2.2,-.10),.035,'gold',None,8)
        a.blob('Staff crystal',(.67,2.29,-.10),(.11,.18,.11),'white')
    a.export(2.4 if mole else 2.3)


if __name__=='__main__':
    proboscidean('mammoth',True); proboscidean('elephant',False)
    quadruped('tiger',True); quadruped('dog',False)
    person('ugolyok','mole')
    from build_people import story_person
    for kind in ('ded-moroz','girl','boy','mother','father','grandmother','traveller','trainer'):story_person(Actor,kind)
    for kind,variant in [('girl','park-child'),('boy','football-child'),('girl','mammoth-child'),('boy','circus-child')]:story_person(Actor,kind,variant)
    (ROOT/'SourceAssets/models/mascots/catalog.json').write_text(json.dumps({'units':'metres','assets':CATALOG},ensure_ascii=False,indent=2))
    print('Articulated actor models, joint manifests and Unity mesh parts exported')
