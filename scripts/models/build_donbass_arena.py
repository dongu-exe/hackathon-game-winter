"""Low-poly Donbass Arena shell, seating bowl and pitch; one metre per unit."""

import math
import sys
from pathlib import Path

PROJECT=next(p for p in Path(__file__).resolve().parents if (p/'.agents').is_dir())
sys.path.insert(0, str(PROJECT / '.agents' / 'skills' / 'make-donetsk-object' / 'scripts'))
from bbmodel import Model
from geometry import cylinder, disc, ribbon

OUT = PROJECT/'SourceAssets'/'models'/'donbass-arena'
PALETTE = {
    "glass_dark": (32, 53, 65),
    "glass_blue": (53, 85, 100),
    "glass_light": (74, 112, 128),
    "steel": (187, 196, 195),
    "roof": (211, 218, 210),
    "roof_shadow": (132, 145, 145),
    "plinth": (85, 90, 90),
    "door": (21, 33, 40),
    "orange": (235, 105, 35),
    "orange_light": (255, 143, 50),
    "pitch": (48, 108, 48), "pitch_light": (63, 125, 53),
    "field_white": (224, 225, 214), "concrete": (87, 91, 91),
}
model = Model("Донбасс Арена — фасад, трибуны и поле, 1:1", PALETTE)


def point(t, rx, rz):
    return rx * math.cos(t), rz * math.sin(t)


def panel(name, t, rx0, rz0, rx1, rz1, y0, y1, color, count=72):
    midrx, midrz = (rx0 + rx1) / 2, (rz0 + rz1) / 2
    x, z = point(t, midrx, midrz)
    nx, nz = math.cos(t) / midrx, math.sin(t) / midrz
    norm = math.hypot(nx, nz)
    nx, nz = nx / norm, nz / norm
    yaw = math.degrees(math.atan2(nx, nz))
    dt = 2 * math.pi / count
    tangent = math.hypot(midrx * math.sin(t) * dt, midrz * math.cos(t) * dt)
    depth = math.hypot((rx1-rx0)*math.cos(t), (rz1-rz0)*math.sin(t))
    model.cube(name, (x, (y0+y1)/2, z), (tangent+0.38, y1-y0, max(0.35, depth)), color, yaw)


# The 274 x 224 m roof footprint is inferred from the published 34,764 m²
# roof area and exterior photographs; it is not a surveyed footprint.
N = 72
model.group("01 · Цоколь и входы")
for i in range(N):
    t = 2 * math.pi * (i + 0.5) / N
    panel(f"Цоколь {i+1:02d}", t, 113, 90, 115, 92, 0, 7, "plinth")
    if i % 3 == 0:
        panel(f"Входной проём {i//3+1:02d}", t, 115, 92, 116, 93, 1, 5, "door")

model.group("02 · Стеклянный фасад")
for i in range(N):
    t = 2 * math.pi * (i + 0.5) / N
    # Facade expands gently outward toward the eaves.
    for level, (base, top, rx, rz) in enumerate(((7, 18, 117, 94), (18, 30, 122, 98), (30, 41, 126, 102))):
        tint = ("glass_blue", "glass_dark", "glass_light")[(i + level) % 3]
        panel(f"Остекление {i+1:02d}.{level+1}", t, rx-1.1, rz-1.1, rx, rz, base, top, tint)

model.group("03 · Рёбра фасада")
for i in range(0, N, 2):
    t = 2 * math.pi * i / N
    x0,z0=point(t, 115, 92)
    x1,z1=point(t, 128, 104)
    dx,dz=x1-x0,z1-z0
    height=39
    length=math.hypot(height, dx, dz)
    model.cube(f"Наклонная стойка {i//2+1:02d}", ((x0+x1)/2, 26.5, (z0+z1)/2),
               (1.25, length, 1.25), "steel",
               rotation=(math.degrees(math.atan2(dz,height)),0,-math.degrees(math.atan2(dx,height))))
for y in (17.7,29.8,40.5):
    for i in range(N):
        t=2*math.pi*(i+0.5)/N
        rx,rz=(117,94) if y<18 else ((122,98) if y<30 else (126,102))
        panel(f"Горизонтальный пояс {int(y)}-{i+1:02d}",t,rx,rz,rx+0.45,rz+0.45,y,y+0.55,"steel")

model.group("04 · Кровля")
for i in range(N):
    t=2*math.pi*(i+0.5)/N
    # North (+Z) is higher than south; published maximum is 54 m.
    roof_y=49.5+4.5*math.sin(t)
    panel(f"Кровля наружная {i+1:02d}",t,105,82,137,112,roof_y-2.7,roof_y+0.3,"roof")
    panel(f"Кровля внутренняя {i+1:02d}",t,85,64,105,82,roof_y-2.4,roof_y+0.1,"roof_shadow")
    panel(f"Светопрозрачная полоса {i+1:02d}",t,76,56,85,64,roof_y-2.1,roof_y+0.15,"glass_light")
    panel(f"Светлый край кровли {i+1:02d}",t,135,110,137.5,112.5,roof_y-3.1,roof_y+0.4,"steel")

model.group("05 · Главный вход и эмблема")
# South entrance: dark glazing, orange Shakhtar-colored accent and a simplified sign.
model.cube("Главный вход — тёмное стекло",(0,8,-94.5),(32,13,1.3),"door")
for x in (-17.5,17.5):
    model.cube("Стойка главного входа",(x,8,-95),(1,16,1.2),"steel")
model.cube("Оранжевый фриз",(0,16,-98),(37,1.5,1.4),"orange")
model.cube("Подложка эмблемы",(0,31,-106),(14,8,1.1),"door")
model.cube("Эмблема — верх",(0,33.2,-106.8),(11,1.4,0.5),"orange_light")
model.cube("Эмблема — центр",(0,30.7,-106.9),(8.4,3.8,0.5),"orange")
model.cube("Эмблема — низ",(0,28.2,-106.9),(4.5,1.2,0.5),"orange_light")
for x in (-34,34):
    model.cube("Клубный баннер",(x,25,-105),(6,15,0.7),"orange")
    model.cube("Полоса клубного баннера",(x,25,-105.4),(1.6,15,0.3),"door")

# Continuous backing closes the gaps between separate facade and roof panels.
model.group('06 · Непрерывная оболочка и подшивка крыши')
levels=[(0,112.8,89.8),(7,114.8,91.8),(18,116.8,93.8),(30,121.8,97.8),(41,125.8,101.8)]
for i in range(N):
    a,b=i*math.tau/N,(i+1)*math.tau/N
    for j in range(len(levels)-1):
        y0,rx0,rz0=levels[j]; y1,rx1,rz1=levels[j+1]
        verts=[(rx0*math.cos(t),y0,rz0*math.sin(t)) for t in (a,b)]+[
               (rx1*math.cos(t),y1,rz1*math.sin(t)) for t in (b,a)]
        model.mesh('Closed facade backing',verts,[[0,3,2,1]],'plinth' if j==0 else 'glass_dark')
    def roof_vertex(t,rx,rz,offset=0):
        return (rx*math.cos(t),49.5+4.5*math.sin(t)+offset,rz*math.sin(t))
    model.mesh('Upper facade infill',[(125.8*math.cos(a),41,101.8*math.sin(a)),
        (125.8*math.cos(b),41,101.8*math.sin(b)),roof_vertex(b,130,106,-3),roof_vertex(a,130,106,-3)],
        [[0,3,2,1]],'glass_dark')
    verts=[roof_vertex(t,rx,rz,dy) for dy in (0,-2.8) for rx,rz in ((137,112),(76,56)) for t in (a,b)]
    model.mesh('Continuous roof ring',verts,[[0,2,3,1],[4,5,7,6],[0,1,5,4],[2,6,7,3]],'roof_shadow')

model.group('07 · Поле 105 × 68 м и разметка')
model.cube('Stadium floor',(0,-.20,0),(226,.35,182),'concrete')
model.cube('Pitch 105 x 68m',(0,.015,0),(105,.03,68),'pitch')
for i in range(10):
    model.cube('Mown pitch stripe',(-47.25+i*10.5,.034,0),(5.25,.015,68),'pitch_light')
for z in (-34,34): model.cube('Touch line',(0,.05,z),(105,.03,.12),'field_white')
for x in (-52.5,0,52.5): model.cube('Goal/halfway line',(x,.05,0),(.12,.03,68),'field_white')
ribbon(model,'Centre circle',[(9.15*math.cos(i*math.tau/64),9.15*math.sin(i*math.tau/64))
       for i in range(65)],.12,'field_white',.07)
for side in (-1,1):
    for depth,width in ((16.5,40.32),(5.5,18.32)):
        x=side*(52.5-depth)
        model.cube('Penalty/goal area line',(x,.06,0),(.12,.03,width),'field_white')
        for z in (-width/2,width/2):
            model.cube('Penalty/goal area side',(side*(52.5-depth/2),.06,z),(depth,.03,.12),'field_white')
    for z in (-3.66,3.66):
        cylinder(model,'Goal post',(side*52.5,.07,z),(side*52.5,2.51,z),.06,'field_white',6)
        cylinder(model,'Goal frame base',(side*52.5,.08,z),(side*54.5,.08,z),.04,'field_white',5)
    cylinder(model,'Goal crossbar',(side*52.5,2.51,-3.66),(side*52.5,2.51,3.66),.06,'field_white',6)
    for i in range(19):
        z=-3.66+i*7.32/18
        cylinder(model,'Back net vertical',(side*54.5,.08,z),(side*54.5,2.2,z),.014,'field_white',4)
    for y in (.1,.5,.9,1.3,1.7,2.2):
        cylinder(model,'Back net horizontal',(side*54.5,y,-3.66),(side*54.5,y,3.66),.014,'field_white',4)

model.group('08 · Чаша трибун и оранжевые сиденья')
seat_vertices={c:[] for c in ('orange','door')}; seat_faces={c:[] for c in seat_vertices}
for row in range(28):
    innerx,innerz=65+row*1.52,43+row*1.37
    outerx,outerz=innerx+1.52,innerz+1.37
    y=2+row*.98
    for i in range(96):
        a,b=i*math.tau/96,(i+1)*math.tau/96
        verts=[(rx*math.cos(t),h,rz*math.sin(t)) for h,rx,rz in
               ((y,innerx,innerz),(y,outerx,outerz),(y-.98,innerx,innerz)) for t in (a,b)]
        model.mesh('Terrace tread and riser',verts,[[0,1,3,2],[0,4,5,1]],'concrete')
    for i in range(384):
        if i%24 in (0,1): continue  # Radial aisles.
        t=(i+.5)*math.tau/384
        x,z=(innerx+.7)*math.cos(t),(innerz+.65)*math.sin(t)
        color='door' if row in (9,18) else 'orange'
        verts=seat_vertices[color]; faces=seat_faces[color]; start=len(verts)
        for tx,dy,r in ((-.27,0,-.24),(.27,0,-.24),(.27,0,.24),(-.27,0,.24),
                        (-.27,.44,.24),(.27,.44,.24)):
            verts.append((x-tx*math.sin(t)+r*math.cos(t),y+.32+dy,z+tx*math.cos(t)+r*math.sin(t)))
        for face in ((0,1,2,3),(3,2,5,4)):
            indices=[start+j for j in face]; faces.extend((indices,list(reversed(indices))))
for color in seat_vertices:
    model.mesh('Low-poly individual seats '+color,seat_vertices[color],seat_faces[color],color)

data=model.save(OUT/"donbass_arena_1to1.bbmodel")
model.export_obj(OUT/"donbass_arena_1to1.obj")
print(f"Saved {len(data['elements'])} editable cubes to {OUT}")
