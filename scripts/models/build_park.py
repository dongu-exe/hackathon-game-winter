"""Park assembly using saved reusable trees and a researched, approximate site layout."""
import copy
import tempfile
import base64
import io
import json
import math
import random
import sys
from pathlib import Path

PROJECT=Path(__file__).resolve().parents[2]
ROOT=PROJECT/'SourceAssets'/'models'/'donbass-arena'
TREE_DIR=PROJECT/'SourceAssets'/'models'/'trees'
sys.path.insert(0,str(PROJECT/'.agents'/'skills'/'make-donetsk-object'/'scripts'))
from bbmodel import Model
from geometry import cylinder,disc,ellipsoid,ribbon
from preview import render

stadium=json.loads((ROOT/'donbass_arena_1to1.bbmodel').read_text())
trees={name:json.loads((TREE_DIR/f'{name}.bbmodel').read_text())
       for name in ('oak','maple','birch','pine','spruce')}
from PIL import Image
palette_image=Image.open(io.BytesIO(base64.b64decode(stadium['textures'][0]['source'].split(',')[1])))
STADIUM_COLORS={name:palette_image.getpixel((i,0))[:3] for i,name in enumerate(stadium['asset_palette'])}
from build_trees import COLORS as TREE_COLORS

COLORS={**STADIUM_COLORS,**TREE_COLORS,'grass':(110,145,67),'grass_light':(126,157,76),
        'paving':(190,187,172),'path':(213,200,170),'granite':(146,153,149),
        'water':(53,139,157),'waterfall':(133,197,203),'flower_red':(191,63,74),
        'flower_gold':(219,173,60),'hedge':(67,107,48),'bench_wood':(139,95,58),
        'lamp':(58,63,63),'lamp_glass':(235,229,182),'ball_light':(181,183,170),
        'ball_dark':(66,74,73),'road':(88,93,91),'line':(221,218,191)}
m=Model('Донбасс Арена — парк 1:1',COLORS)
rng=random.Random(2431)
paths=[]
surface_names=set()
ball_placements=[(0,2.51,-161,1.35),(-15,1.04,-181,.6),(15,1.04,-181,.6)]


def smooth01(value):
    t=max(0,min(1,value))
    return t*t*(3-2*t)


def raw_terrain_height(x,z):
    # Deliberate gameplay landscaping, not a reconstruction of the surveyed site.
    hills=sum(h*math.exp(-((x-cx)/rx)**2-((z-cz)/rz)**2)
              for cx,cz,h,rx,rz in ((-151,-265,9,49,60),(-185,181,7,48,54),
                                     (139,213,8,66,41),(222,-331,5,36,37)))
    arena=smooth01((math.sqrt((x/180)**2+(z/158)**2)-1.03)/.22)
    plaza=smooth01((abs(x)-29)/22) if z < -125 else 1
    lake_distance=max(10-x,x-188,-328-z,z+156,0)
    lake=smooth01(lake_distance/20)
    cascade_distance=max(-226-x,x+139,-70-z,z+18,0)
    cascade=smooth01(cascade_distance/18)
    return hills*arena*plaza*lake*cascade



def terrain_height(x,z):
    # Match the actual triangulated ground, so paths and props do not sink into hills.
    x0=-240+math.floor((x+240)/8)*8
    z0=-360+math.floor((z+360)/8)*8
    x1=x0+8; z1=min(260,z0+8)
    if z1 <= z0: return raw_terrain_height(x,z)
    fx=(x-x0)/8; fz=(z-z0)/(z1-z0)
    h00=raw_terrain_height(x0,z0); h11=raw_terrain_height(x1,z1)
    if fz >= fx:
        return h00+fz*(raw_terrain_height(x0,z1)-h00)+fx*(h11-raw_terrain_height(x0,z1))
    return h00+fx*(raw_terrain_height(x1,z0)-h00)+fz*(h11-raw_terrain_height(x1,z0))


def walkway(name,points,width,color='path',y=.06):
    paths.append((points,width))
    surface_names.add(name)
    refined=[]
    for a,b in zip(points,points[1:]):
        n=max(1,math.ceil(math.dist(a,b)/8))
        refined.extend(tuple(a[k]+(b[k]-a[k])*i/n for k in range(2)) for i in range(n))
    refined.append(points[-1])
    ribbon(m,name,refined,width,color,y+.10)


def smooth(points,subdivisions=8,closed=False):
    p=([points[-1]]+points+[points[0],points[1]]) if closed else ([points[0]]+points+[points[-1]])
    out=[]
    for i in range(1,len(p)-2):
        a,b,c,d=p[i-1:i+3]
        for j in range(subdivisions):
            t=j/subdivisions
            out.append(tuple(.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+
                                  (-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t) for k in range(2)))
    out.append(out[0] if closed else points[-1])
    return out


def polygon(name,points,y,color):
    # Ear clipping keeps concave water outlines inside their banks.
    area=sum(points[i][0]*points[(i+1)%len(points)][1]-points[(i+1)%len(points)][0]*points[i][1] for i in range(len(points)))
    pts=list(points if area>0 else reversed(points)); remaining=list(range(len(pts))); faces=[]
    def cross(a,b,c): return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    while len(remaining)>3:
        for j,b in enumerate(remaining):
            a,c=remaining[j-1],remaining[(j+1)%len(remaining)]
            if cross(pts[a],pts[b],pts[c])<=1e-8:
                continue
            if any(cross(pts[a],pts[b],pts[k])>=-1e-8 and cross(pts[b],pts[c],pts[k])>=-1e-8 and
                   cross(pts[c],pts[a],pts[k])>=-1e-8 for k in remaining if k not in (a,b,c)):
                continue
            faces.append([a,c,b]); remaining.pop(j)
            break
        else:
            raise ValueError(f'Cannot triangulate {name}')
    faces.append(list(reversed(remaining)))
    m.mesh(name,[(x,y,z) for x,z in pts],faces,color)


def distance_segment(p,a,b):
    dx,dz=b[0]-a[0],b[1]-a[1]
    t=max(0,min(1,((p[0]-a[0])*dx+(p[1]-a[1])*dz)/(dx*dx+dz*dz))) if dx or dz else 0
    return math.hypot(p[0]-a[0]-t*dx,p[1]-a[1]-t*dz)


def in_polygon(p,poly):
    inside=False
    for i,a in enumerate(poly):
        b=poly[(i+1)%len(poly)]
        if (a[1]>p[1])!=(b[1]>p[1]) and p[0]<(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0]:
            inside=not inside
    return inside


def football(name,center,radius):
    phi=(1+math.sqrt(5))/2
    base=[]
    for a in (-1,1):
        for b in (-phi,phi): base.extend([(0,a,b),(a,b,0),(b,0,a)])
    edge=min(math.dist(a,b) for i,a in enumerate(base) for j,b in enumerate(base) if i!=j)
    neighbors={i:[j for j in range(12) if abs(math.dist(base[i],base[j])-edge)<1e-6] for i in range(12)}
    directed={(i,j):tuple((2*base[i][k]+base[j][k])/3 for k in range(3)) for i in range(12) for j in neighbors[i]}
    radius0=math.sqrt(sum(v*v for v in next(iter(directed.values()))))
    verts=[tuple(center[k]+p[k]/radius0*radius for k in range(3)) for p in directed.values()]
    keys=list(directed)
    def outward(ids):
        a,b,c=[verts[i] for i in ids[:3]]
        u=[b[k]-a[k] for k in range(3)]; v=[c[k]-a[k] for k in range(3)]
        normal=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
        return ids if sum(normal[k]*(a[k]-center[k]) for k in range(3))>0 else list(reversed(ids))
    hexes=[]
    for i in range(12):
        for j in neighbors[i]:
            for k in neighbors[j]:
                if i<j<k and k in neighbors[i]:
                    hexes.append(outward([keys.index(p) for p in ((i,j),(j,i),(j,k),(k,j),(k,i),(i,k))]))
    pentagons=[]
    for i in range(12):
        n=base[i]; norm=math.sqrt(sum(v*v for v in n)); n=[v/norm for v in n]
        first=directed[(i,neighbors[i][0])]
        dot=sum(first[k]*n[k] for k in range(3)); u=[first[k]-n[k]*dot for k in range(3)]
        v=[n[1]*u[2]-n[2]*u[1],n[2]*u[0]-n[0]*u[2],n[0]*u[1]-n[1]*u[0]]
        ordered=sorted(neighbors[i],key=lambda j:math.atan2(sum(directed[(i,j)][k]*v[k] for k in range(3)),sum(directed[(i,j)][k]*u[k] for k in range(3))))
        pentagons.append(outward([keys.index((i,j)) for j in ordered]))
    m.mesh(name+' · hexagonal panels',verts,hexes,'ball_light')
    m.mesh(name+' · pentagonal panels',verts,pentagons,'ball_dark')


m.group('10 · Газоны и контур участка')
for stripe,color in enumerate(('grass','grass_light')):
    vertices=[]; faces=[]
    for x in range(-240,240,8):
        if ((x+240)//24)%2 != stripe: continue
        for z in range(-360,260,8):
            end=min(260,z+8); offset=len(vertices)
            vertices.extend(((x,-.05,z),(x+8,-.05,z),(x+8,-.05,end),(x,-.05,end)))
            faces.append([offset,offset+3,offset+2,offset+1])
    name=f'Rolling terrain {stripe}'
    m.mesh(name,vertices,faces,color)
    surface_names.add(name)

m.group('11 · Площади и аллеи')
ring=[(158*math.cos(i*math.tau/120),137*math.sin(i*math.tau/120)) for i in range(121)]
walkway('Stadium perimeter concourse',ring,32,'paving',.025)
walkway('South entrance promenade',[(0,-110),(0,-345)],28,'paving',.035)
walkway('Eastern promenade',[(206,-340),(206,240)],12,'paving')
walkway('Western entrance axis',[(-235,0),(-120,0)],26,'paving')
walkway('Western boundary walk',[(-226,-344),(-226,205),(-130,244),(200,244)],7)
walkway('Mira avenue frontage',[(-226,-344),(214,-344)],10)
walkway('Northern curved avenue',smooth([(-217,125),(-135,205),(0,222),(150,194),(208,128)]),12,'paving')
walkway('North secondary avenue',smooth([(-202,115),(-120,181),(0,197),(130,170),(200,121)]),5)
walkway('West garden loop',smooth([(-214,-55),(-172,-115),(-186,-190),(-204,-258),(-143,-314),(-60,-314)]),5)
walkway('Southern garden meander',smooth([(-205,-300),(-152,-241),(-105,-214),(-57,-231),(-24,-286),(48,-317),(188,-312)]),5)
walkway('Southwest diagonal',smooth([(-222,-90),(-175,-154),(-113,-170),(-55,-147),(0,-143)]),6)
walkway('Rock garden trail',smooth([(-215,-215),(-162,-192),(-104,-245),(-130,-280),(-56,-305)]),3)
walkway('Northwest cross path',[(-219,130),(-158,120)],6)
walkway('Northern cross path',[(0,215),(0,138)],6)

m.group('12 · Южное озеро и набережная')
lake=smooth([(42,-196),(75,-180),(139,-183),(164,-203),(158,-231),(174,-272),
             (152,-295),(127,-287),(119,-249),(80,-232),(42,-230),(25,-212)],4,True)[:-1]
polygon('Lake water',lake,.045,'water')
walkway('Lake granite edge',lake+[lake[0]],2,'granite',.065)
shore=[(28,-183),(77,-164),(147,-168),(180,-196),(177,-237),(191,-276),(161,-312),(113,-303),(102,-263),(69,-249),(26,-246),(10,-213)]
walkway('Lake promenade',smooth(shore,6,True),7,'paving',.07)
for i in range(5):
    m.cube('Lakeside amphitheatre step',(-30-i*2.2,.12+i*.22,-208),(2.3,.24,42+i*2),'granite')

m.group('13 · Западный каскад 20 × 60 м')
for i in range(6):
    x=-211+i*10; y=.3+(5-i)*.32
    m.cube('Cascade basin', (x,y/2,-44),(10,y,20),'granite')
    m.cube('Cascade water surface',(x,y+.025,-44),(9.7,.05,19.5),'water')
    m.cube('Cascade overflow',(x+4.8,y-.12,-44),(.14,.34,19.4),'waterfall')
    for z in (-54.5,-33.5): m.cube('Cascade coping',(x,y+.12,z),(10,.25,.65),'granite')
for side in (-1,1):
    for i in range(12):
        m.cube('Cascade adjacent steps',(-214+i*5,.12+(11-i)*.14,-44+side*14),(5,.25,6),'paving')

m.group('14 · Мяч-фонтан южного входа')
disc(m,'Circular fountain apron',(0,.09,-161),6.5,6.5,'granite')
cylinder(m,'Ball fountain basin',(0,.1,-161),(0,.55,-161),2.6,'granite',32)
disc(m,'Fountain basin water',(0,.58,-161),2.35,2.35,'water',32)
cylinder(m,'Granite pedestal Ø3.6 m',(0,.59,-161),(0,1.2,-161),1.8,'ball_light',24,1.5)

m.group('15 · Дополнительные декоративные мячи — по запросу')
for x,z in ((-15,-181),(15,-181)):
    cylinder(m,'Decorative ball plinth',(x,.08,z),(x,.45,z),.7,'granite',12)


m.group('16 · Цветники и кустарники')
for side in (-1,1):
    for i in range(7):
        z=-190-i*18
        disc(m,'Rose bed',(side*22,.085,z),3.7,6,'hedge',16)
        disc(m,'Flower mass',(side*22,.14,z),3.1,5.3,'flower_red' if i%2 else 'flower_gold',16)
for rx,rz in ((182,156),(193,167)):
    points=[(rx*math.cos(t),rz*math.sin(t)) for t in [i*math.pi/70 for i in range(71)]]
    ribbon(m,'Curved planting border',points,2.3,'hedge',.1)
shrubs=[]
for i in range(42):
    a=i*math.tau/42; x,z=177*math.cos(a),154*math.sin(a)
    if z<-80: continue
    shrubs.append((x,z))
    ellipsoid(m,'Low shrub',(x,.7,z),(1.4,.65,1.2),'hedge',seed=i,sides=6,rings=2)

m.group('17 · Сад камней')
for i in range(85):
    x,z=rng.uniform(-214,-65),rng.uniform(-302,-182)
    if any(min(distance_segment((x,z),a,b) for a,b in zip(p,p[1:]))<w/2+1 for p,w in paths): continue
    r=rng.uniform(.25,.75)
    ellipsoid(m,'Garden boulder',(x,r*.4,z),(r,r*.7,r*.8),'granite',seed=i,sides=6,rings=2,rough=.2)

# Keep street furniture outside walkways, including bends and intersections.
furniture=[]
def furniture_position(x,z,radius):
    for _ in range(20):
        moved=False
        for points,width in paths:
            for a,b in zip(points,points[1:]):
                dx,dz=b[0]-a[0],b[1]-a[1]
                length=dx*dx+dz*dz
                if length<1e-8: continue
                t=max(0,min(1,((x-a[0])*dx+(z-a[1])*dz)/length))
                qx,qz=a[0]+t*dx,a[1]+t*dz
                distance=math.hypot(x-qx,z-qz)
                required=width/2+radius+.65
                if distance>=required: continue
                nx,nz=((x-qx)/distance,(z-qz)/distance) if distance>.01 else (-dz/math.sqrt(length),dx/math.sqrt(length))
                x,z=qx+nx*(required+.1),qz+nz*(required+.1)
                moved=True
        if not moved: break
    if not (-237<x<237 and -354<z<253): return None
    if (x/143)**2+(z/119)**2<1: return None
    if in_polygon((x,z),lake) or min(distance_segment((x,z),a,b) for a,b in zip(lake,lake[1:]+lake[:1]))<radius+3: return None
    clearance=min(distance_segment((x,z),a,b)-width/2 for points,width in paths for a,b in zip(points,points[1:]))
    if clearance<radius+.6: return None
    return x,z,clearance

m.group('18 · Скамейки, урны и освещение')
for i in range(56):
    if i<28:
        x,z=(-18 if i%2 else 18),-192-(i//2)*10
    else:
        a=(i-28)*math.tau/28; x,z=183*math.cos(a),160*math.sin(a)
    position=furniture_position(x,z,2.1)
    if position is None: continue
    x,z,clearance=position
    furniture.append({'type':'bench','x':x,'z':z,'radius':2.1,'pathClearance':clearance})
    if i%3==0: cylinder(m,'Waste bin',(x+1.6,.08,z),(x+1.6,.85,z),.23,'lamp',6)
for i in range(76):
    if i<36:
        x,z=(-19 if i%2 else 19),-181-(i//2)*9
    else:
        a=(i-36)*math.tau/40; x,z=178*math.cos(a),154*math.sin(a)
    position=furniture_position(x,z,.35)
    if position is None: continue
    x,z,clearance=position
    furniture.append({'type':'lamp','x':x,'y':terrain_height(x,z)+4.65,'z':z,'radius':.35,'pathClearance':clearance})

# Warp surfaces continuously and move rigid props to their local ground height.
for element in m.elements:
    if element['type']=='cube':
        x,z=element['origin'][0],element['origin'][2]
        height=terrain_height(x,z)
        for key in ('from','to','origin'): element[key][1]+=height
    else:
        vertices=list(element['vertices'].values())
        x=sum(v[0] for v in vertices)/len(vertices)
        z=sum(v[2] for v in vertices)/len(vertices)
        height=terrain_height(x,z)
        for v in vertices:
            v[1]+=terrain_height(v[0],v[2]) if element['name'] in surface_names else height

# Save static park before instancing movable balls and reusable trees.
m.save(ROOT/'park_environment.bbmodel'); m.export_obj(ROOT/'park_environment.obj')

# Extract the original football panels as a reusable, centre-pivoted prop.
park=m
m=Model('Football, centre pivot, unit radius',COLORS)
m.group('Football panels')
football('Football',(0,0,0),1)
prop=PROJECT/'SourceAssets/models/props/football'
ball_data=m.save(prop/'football.bbmodel'); m.export_obj(prop/'football.obj')
(prop/'catalog.json').write_text(json.dumps({'id':'football','units':'metres',
    'radius_m':1,'pivot':[0,0,0],'pivot_type':'centre','license':'CC0-1.0; original geometry'},indent=2))
m=park
for x,y,z,radius in ball_placements:
    m.instance(ball_data,(x,y+terrain_height(x,z),z),scale=radius,name='Rotating football')

placements=[]
def plant(name,x,z,scale,yaw):
    placements.append({'assetId':name,'x':round(x,3),'y':round(terrain_height(x,z),3),'z':round(z,3),
                       'yaw':round(yaw,3),'scale':round(scale,3)})
    m.instance(trees[name],(x,terrain_height(x,z),z),yaw,scale,f'Tree {len(placements):03d} · {name}')

# Formal avenues first, then garden groups. Counts follow the published 281 trees;
# individual species, maturity and coordinates are approximations, not a planting survey.
for i in range(37):
    z=-325+i*15
    for x in (194,219): plant('maple',x,z,.5,rng.uniform(0,360))
for i in range(36):
    t=.10+(math.pi-.20)*i/35
    plant('oak',185*math.cos(t),162*math.sin(t),.45,rng.uniform(0,360))
for i in range(24):
    z=-325+i*23
    plant('birch',-234,z,.55,rng.uniform(0,360))

def valid_tree(x,z):
    if (x/174)**2+(z/151)**2<1: return False
    if in_polygon((x,z),shore): return False
    if -225<x<-143 and -67<z<-22: return False
    if -25<x<25 and z<-145: return False
    if any(min(distance_segment((x,z),a,b) for a,b in zip(p,p[1:]))<w/2+3.4 for p,w in paths): return False
    if any(math.hypot(p['x']-x,p['z']-z)<7.5 for p in placements): return False
    return True

for attempt in range(50000):
    if len(placements)>=281: break
    x,z=rng.uniform(-215,180),rng.uniform(-329,232)
    if not valid_tree(x,z): continue
    name=rng.choices(['oak','maple','birch','pine','spruce'],weights=[25,30,20,10,15])[0]
    plant(name,x,z,rng.uniform(.45,.8),rng.uniform(0,360))
assert len(placements)==281

# Resolve conflicts with the cascade, planting and other furniture after the tree layout is known.
def place_furniture():
    bins = [(item['x']+1.6,item['z']) for i,item in enumerate(furniture)
            if item['type']=='bench' and i%3==0]

    def clear(item,x,z):
        bench = item['type']=='bench'
        if -219 < x < -153 and -64 < z < -24: return False
        # Both arcs of the northern hedge and the beds of the southern walk.
        if z > -2 and any(abs(math.hypot(x/rx,z/rz)-1)*rz < 1.95 for rx,rz in ((182,156),(193,167))):
            return False
        if any(((abs(x)-22)/4.3)**2+((z+190+i*18)/7.1)**2 < 1 for i in range(7)):
            return False
        if any(math.hypot(x-a,z-b) < (2.5 if bench else 1.95) for a,b in shrubs): return False
        if any(math.hypot(x-p['x'],z-p['z']) < (1.7 if bench else 1.1) for p in placements): return False
        if any(math.hypot(x-a,z-b) < (1.4 if bench else .95) for a,b in bins): return False
        return all(p is item or math.hypot(x-p['x'],z-p['z']) >= (2.6 if p['type']==item['type'] else 2.15)
                   for p in furniture)

    for item in reversed(furniture):
        x,z=item['x'],item['z']
        if clear(item,x,z): continue
        for distance in range(1,21):
            for i in range(12):
                a=math.tau*i/12
                pos=furniture_position(x+distance*math.sin(a),z+distance*math.cos(a),item['radius'])
                if pos and clear(item,*pos[:2]):
                    item['x'],item['z'],item['pathClearance']=pos
                    if item['type']=='lamp': item['y']=terrain_height(*pos[:2])+4.65
                    break
            else: continue
            break
        else: raise ValueError(f"No clear position near {x}, {z}")


place_furniture()
(ROOT/'park_layout.json').write_text(json.dumps({'units':'metres','trees':placements,'furniture':furniture,'terrain':'gameplay rolling hills, not surveyed','waterBodies':[{'id':'Lake','outline':lake,'surfaceY':.045},{'id':'Cascade','outline':[[-216,-54],[-156,-54],[-156,-34],[-216,-34]],'surfaceY':2.0},{'id':'Ball fountain','outline':[[2.6*math.cos(i*math.tau/32),-161+2.6*math.sin(i*math.tau/32)] for i in range(32)],'surfaceY':.58}],'balls':[{'x':x,'y':y+terrain_height(x,z),'z':z,'radius':r} for x,y,z,r in ball_placements]},indent=2))

# Import the existing stadium rather than regenerating its shape.
for g in stadium['groups']:
    m.groups.append(copy.deepcopy(g))
m.outliner.extend(copy.deepcopy(stadium['outliner']))
m.elements.extend(copy.deepcopy(stadium['elements']))
if '--combined' in sys.argv:
    m.save(ROOT/'donbass_arena_with_park_1to1.bbmodel')
preview_directory=tempfile.TemporaryDirectory(prefix='donbass-park-')
preview_obj=Path(preview_directory.name)/'park.obj'
m.export_obj(preview_obj)
render(preview_obj,PROJECT/'docs'/'previews'/'park_preview.png',
       'DONBASS ARENA + PARK  |  1 UNIT = 1 METRE  |  281 REUSED TREES',camera=(1,1.6,-1.6),size=(1900,1500))
render(preview_obj,PROJECT/'docs'/'previews'/'park_plan.png',
       'SITE PLAN  |  NORTH UP  |  APPROXIMATE PLANTING AND PATH GEOMETRY',camera=(0,5,-.001),size=(1400,1700))
print('Park built:',len(placements),'tree instances;',len(m.elements),'elements')

preview_directory.cleanup()
