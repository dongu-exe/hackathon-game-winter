"""Photo study of Yugorsky Park in Makeyevka. Coordinates match the compact winter terrain."""
import json
import math
import random

from build_campaign import ROOT, cylinder, ellipsoid, ring, text

WOOD, HONEY, DARK, STEEL = 'cp_wood', 'cp_play', 'cp_dark', 'cp_frame'
GOLD, ICE, METAL = 'cp_light_gold', 'cp_light_ice', 'cp_metal'
SIDES = (-1, 1)


def park_lamps():
    # Heights of the paved amphitheatre forecourt and the skate slab above the snow.
    lights = [(x,0,24.3) for x in (-62,12,23,36,49,62)]
    lights += [(x,.15,24.3) for x in (-49,-38,-27,-18)]
    lights += [(x,.19,-39) for x in (32,47,62)]
    lights += [(-60.9,0,-12),(-61.2,0,-25),(-64.5,0,-36),(-65,0,45),(-55,.15,33),
               (31.4,0,-12),(31.4,0,6),(56,0,-11),(56,0,6),(26,0,46.6),(46,0,46.6)]
    return [dict(x=x,y=y,z=z) for x,y,z in lights]


# Circumscribed crown radii measured from the five tree meshes, before instance scaling.
CROWNS = dict(birch=3.18, maple=4.16, oak=5.84, pine=4.84, spruce=3.51)


def clear_of_lamps(x, z, tree, lamps):
    radius = CROWNS[tree['assetId']] * tree['scale'] + 1.05
    return all(math.hypot(x-lamp['x'], z-lamp['z']) >= radius for lamp in lamps)


def build(m):
    boxes = []
    trees = []

    def solid(x, y, z, width, height, depth):
        boxes.append(dict(x=x, y=y, z=z, width=width, height=height, depth=depth))

    def plank(name, p, size, material, **kw):
        m.cube(name, p, size, material, **kw)

    def column(x, z, y, top, radius, mat, name="Support"):
        cylinder(m, name, (x, y, z), (x, top, z), radius, mat, 10)

    def bin_by_seat(side, z):
        x = side * 4.7
        column(x,z+1.55,0,.96,.255,DARK,"Waste basket")
        for j in range(12):
            a = math.tau*j/12
            column(x+.244*math.cos(a),z+1.55+.244*math.sin(a),.18,.88,.042,WOOD,"Bin slat")
        solid(x,.5,z+1.55,.5,1,.5)

    m.group("Entry | larch portal with recessed joints")
    for side in SIDES:
        x = side*5.25
        plank('Lintel post',(x,2.46,-68),(.84,5.04,.92),WOOD)
        for j in range(35):
            plank('Horizontal cladding',(x,.085+j*.142,-68),(.89,.134,.96),HONEY if j%5 else 'cp_wood_worn')
        solid(x,2.5,-68,.89,5,.96)
    plank('Glulam beam',(0,4.42,-68),(9.64,1.12,.87),WOOD)
    for i in range(67):
        plank('Vertical larch board',((i-33)*.144,4.42,-68),(.139,1.12,.94),HONEY if i%7 else 'cp_wood_worn')
    plank('Snow on lintel',(0,5.02,-68),(11.43,.10,.98),'cp_snow')
    text(m, 'ЮГОРСКИЙ ПАРК', (-1.36,4.42,-68.505),.65,DARK)
    for x in (-4,-2,0,2,4):
        column(x,-68,3.825,3.855,.077,GOLD)

    m.group('Main avenue | staggered pavers and litter bins')
    for i in range(18):
        x = (i-8.5)*.443
        plank('Granite soldier course',(x,.239,-52.7),(.433,.012,54.6),'cp_concrete' if i%6 else 'cp_paving')
    for i in range(91):
        z = -79.8+i*.6
        plank('Pavement joint',(0,.246,z),(7.98,.004,.014),'cp_path')
    for side in SIDES:
        for z in (-64,-55,-46,-37):
            bin_by_seat(side, z)
        for j in range(15):
            x = side*(8.9+.46*math.sin(j*.19))
            plank('Stepping stone',(x,.103,-70+j*.48),(.82,.09,.38),'cp_concrete',rotation_y=side*math.cos(j*.19)*11)

    # Drooping garlands across the gate walk and recessed lighting beside the bronze herd.
    m.group('Warm festival lights along the entrance avenue')
    for z in (-65.85,-56.85,-47.85,-38.85):
        last = None
        for i in range(25):
            x = 4.7*(i/12-1)
            p = (x,3.35-.39*(1-(x/4.7)**2),z)
            if last:
                cylinder(m,'Suspension cord',last,p,.015,METAL,5)
            if 0<i<24:
                column(x,z,p[1]-.12,p[1],.015,DARK)
                ellipsoid(m,'Amber bulb',(x,p[1]-.15,z),(.047,.06,.047),GOLD,4,6,3,0)
            last = p
    for px,pz in ((-12,-21.6),(-20,-23.2),(-27.2,-20.8),(-23.2,-29)):
        for side in SIDES:
            column(px+side*1.35,pz,.146,.164,.205,METAL)
            column(px+side*1.35,pz,.164,.172,.158,GOLD)

    m.group('Dry winter fountain | stainless channels and recessed lights')
    x,z = 9.6,-19.8
    plank('Light plaza paving',(x,.219,z),(14.6,.126,15.2),'cp_concrete')
    solid(x,.214,z,14.6,.13,15.2)
    for i in range(-4,5):
        plank('Saw cut',(x+i*1.6,.284,z),(.014,.003,15.2),'cp_paving')
        plank('Saw cut',(x,.284,z+i*1.6),(14.6,.003,.014),'cp_paving')
    for r, count in ((1.65,60),(3.75,124),(6.13,196)):
        ring(m,'Curved drainage slot',r-.125,r+.125,.289,METAL,96,center=(x,z))
        for i in range(count):
            angle = 360*i/count
            a = math.radians(angle)
            px,pz = x+r*math.sin(a), z+r*math.cos(a)
            plank('Radial grille',(px,.292,pz),(.034,.009,.217),DARK,rotation_y=angle)
            if i%5 == 0:
                column(px,pz,.295,.316,.079,STEEL,"Nozzle housing")
                column(px,pz,.316,.33,.045,ICE if i%10 else GOLD,"Inset lens")
    for dx in (-.72,.72):
        plank("Linear drainage",(x+dx,.291,z),(.22,.015,15.1),METAL)
        for i in range(139):
            plank("Grate",(x+dx,.303,z-7.45+i*.108),(.18,.01,.036),DARK)
    column(x,z,.285,.321,.45,STEEL,'Winter fountain cover')
    m.group('Covered swing gallery | folded steel sides and slatted roofs')
    for j in range(5):
        x,z = 21.65,-25.5+j*4.12
        for dz in (-1.91,1.91):
            plank('Trapezoid base',(x,.52,z+dz),(1.2,.72,.14),DARK)
            for side in SIDES:
                cylinder(m,'Raked frame',(x+side*.4,.66,z+dz),(x+side*1.08,3.21,z+dz),.088,METAL,6)
            solid(x,1.3,z+dz,1.43,2.6,.14)
        plank('Steel canopy',(x,3.22,z),(2.36,.2,4.09),DARK)
        for i in range(12):
            plank('Roof joist',(x-1.1+i*.2,3.36,z),(.18,.14,4.09),HONEY)
        plank('Snow on canopy',(x,3.47,z),(2.4,.09,4.09),'cp_snow')
        for dz in (-1.37,1.37):
            for dx in (-.28,.28):
                cylinder(m,'Suspension',(x,3.18,z+dz),(x+dx,.67,z+dz),.024,DARK,5)
        for i in range(6):
            plank('Swing seat',(x-.3+i*.12,.69,z),(.108,.08,2.98),WOOD)
            plank('Swing back',(x+.31+i*.023,.8+i*.119,z),(.064,.105,2.98),HONEY,rotation=(0,0,-11))
        solid(x,1,z,.8,1,3)

    m.group('Playground | ochre islands on red rubber')
    plank('Safety surface',(-26,.105,-11.2),(15.96,.21,9.3),'cp_red')
    solid(-26,.105,-11.2,15.96,.21,9.3)
    for x,z,r in ((-24,-11,3.93),(-30,-12.1,3.04),(-27.6,-9.6,1.95)):
        column(x,z,.21,.219+(x+31)*.001,r,HONEY,"Ochre rubber")
    for x,z in ((-48,-13.6),(-39,-17.4)):
        column(x,z,.125,.146,4.3,'cp_red',"Play area")
        column(x,z,.146,.15,3.7,HONEY,"Rubber insert")
    tower(m, -24,-11,solid)
    bear(m,-30,-12,solid)
    play(m,solid)
    skate(m,solid)
    kiosk(m,solid)
    planting(trees)
    paths = garden_paths()
    trees[:] = [t for t in trees if path_margin(paths,t['x'],t['z']) > 1.15
                and math.hypot(t['x']+11.2,t['z']-28.8) > 6.5]
    skyline(m)
    data = ROOT / 'SourceAssets/models/Details/yugorsky-layout.json'
    lamps = park_lamps()
    data.write_text(json.dumps(dict(trees=trees, boxes=boxes, lamps=lamps),indent=2),encoding='utf8')

def tower(m,x,z,solid):
    m.group("Timber chum | tapered open staves and observation deck")
    for j in range(52):
        a = j * math.tau/52
        width = .30
        def at(r,y,w):
            return (x + r*math.sin(a)+w*math.cos(a),y,z+r*math.cos(a)-w*math.sin(a))
        points = [at(r+dr,y,s*w) for r,y,w in ((2.93,.2,width/2),(.26,8.85,.016))
                  for dr in (-.11,0) for s in SIDES]
        m.mesh('Tapered weatherboard',points,[[0,1,3,2],[4,6,7,5],[2,3,7,6],[1,0,4,5],[0,2,6,4],[3,1,5,7]],
               (WOOD,HONEY,'cp_wood_worn',HONEY,WOOD)[j%5])
    for h in (.45,2.1,3.8,5.75,7.8):
        r=2.93-.31*(h-.2)
        cylinder(m,'Platform',(x,h-.15,z),(x,h,z),r-.05,WOOD,24)
    cylinder(m,'Silver cap',(x,8.4,z),(x,9.79,z),.51,STEEL,16,.035)
    cylinder(m,'Mast',(x,9.63,z),(x,10.18,z),.037,METAL)
    ellipsoid(m,'Finial',(x,10.18,z),(.11,.11,.11),'cp_gold',1,10,5,0)
    solid(x,3.5,z,4.7,7,4.7)

    m.group('Stainless spiral tube | formed panels and raised collars')
    def axis(t):
        theta = -2.04 + 4.77*t
        r = 1.12 + 2.43*min(t*4,1)
        return x+r*math.cos(theta), 6.56-5.8*t, z+r*math.sin(theta)

    def edge(t,r):
        cx,cy,cz = axis(t)
        before,after = axis(t-.002),axis(t+.002)
        dx,dy,dz = (b-a for a,b in zip(before,after))
        yaw,pitch = math.atan2(dz,dx),math.atan2(dy,math.hypot(dx,dz))
        points = []
        for j in range(16):
            a = math.tau*j/16
            u,v = r*math.cos(a), r*math.sin(a)
            points.append((cx-u*math.sin(yaw)-v*math.sin(pitch)*math.cos(yaw),
                           cy+v*math.cos(pitch), cz+u*math.cos(yaw)-v*math.sin(pitch)*math.sin(yaw)))
        return points
    faces = [[i,16+i,16+(i+1)%16,(i+1)%16] for i in range(16)]
    for i in range(44):
        t=i/44
        m.mesh('Bent steel segment',edge(t,.55)+edge(t+1/44,.55),faces,STEEL if i%7 else 'cp_roof')
        if i%2==0:
            m.mesh('Lock seam',edge(t-.0016,.576)+edge(t+.0016,.576),faces,METAL)
        if i in (9,17,25,33,40):
            px,y,pz=axis(t)
            cylinder(m,'Galvanized upright',(px,.215,pz),(px,y-.5,pz),.10,STEEL,10)
            solid(px,y/2,pz,.23,y,.23)
        if i>=27:
            px,y,pz=axis(t)
            solid(px,y,pz,.91,.94,.91)
    m.mesh('Recessed exit',edge(.986,.543),[list(range(16))],DARK)
    m.mesh('Rolled rim',edge(.996,.58)+edge(1.002,.58),faces,'cp_roof')


def bear(m,x,z,solid):
    m.group('Timber bear | shaped ribs, projecting muzzle and bronze fittings')
    # Each board follows a section through the body, shoulders and four legs.
    for j in range(26):
        t = j/25
        px = x-2+4*t
        top = 2.82-.36*(2*t-1)**2-.39*t**9
        foot = t<.24 or .63<t<.87
        low = .23 if foot else 1.16+.31*(2*t-1)**2
        depth = .34 + .38*math.sin(t*math.pi)**.62
        for side in SIDES:
            pz=z+side*depth
            m.cube('Larch rib',(px,(low+top)/2,pz),(.133,top-low,.126),HONEY if j%4 else 'cp_wood_worn')
        m.cube('Curved back',(px,top,z),(.13,.11,depth*2+.09),WOOD)
        if foot:
            m.cube('Bear paw',(px,.32,z),(.14,.20,depth*2+.15),WOOD)
    for side in SIDES:
        cylinder(m,'Ear',(x+1.31,2.55,z+.44*side),(x+1.3,2.55,z+.54*side),.25,WOOD,12)
        cylinder(m,'Eye',(x+1.79,2.16,z+.49*side),(x+1.79,2.16,z+.61*side),.085,DARK,12)
        cylinder(m,'Eye glint',(x+1.82,2.19,z+.61*side),(x+1.82,2.19,z+.62*side),.024,'cp_white')
    for j in range(4):
        m.cube('Chamfered snout',(x+2.03+j*.12,1.919-j*.012,z),(.114,.68-j*.095,.85-j*.084),HONEY)
    ellipsoid(m,'Nose',(x+2.48,1.98,z),(.16,.14,.27),DARK,3,10,6,0)
    solid(x,1.4,z,4.22,2.52,1.48)


def play(m,solid):
    m.group('Basket swings | peeled log A frames and woven rope seats')
    for x,z in ((-47,-18),(-45,-8)):
        for dx in (-2.85,0,2.85):
            for side in SIDES:
                cylinder(m,'Swing leg',(x+dx,.08,z+side*1.35),(x+dx,3.35,z),.123,HONEY,10)
                solid(x+dx,1.22,z+.8*side,.23,2.4,.91)
        cylinder(m,'Steel beam',(x-3.1,3.24,z),(x+3.1,3.24,z),.11,DARK,10)
        for side in SIDES:
            px=x+side*1.42
            for sign in SIDES:
                for dz in SIDES:
                    cylinder(m,'Chain',(px+sign*.8,3.2,z),(px+sign*.48,.74,z+dz*.43),.022,DARK,5)
            for i in range(20):
                def rim(j):
                    a=math.tau*j/20
                    return px+.68*math.cos(a),.73,z+.68*math.sin(a)
                cylinder(m,'Woven rim',rim(i),rim(i+1),.072,DARK,6)
                cylinder(m,'Basket cord',rim(i),(px,.55,z),.019,METAL,5)
            ring(m,'Webbing',.22,.25,.605,DARK,20,center=(px,z))
            solid(px,.65,z,1.21,.2,1.21)
    m.group('Log scramble | cargo hammock and rope ladder')
    for j in range(5):
        x,z = -56+j*1.88,-9.6+j%2*.85
        for dz in (-1.24,1.24):
            cylinder(m,'Log post',(x,.1,z+dz),(x,2.34+j%3*.45,z+dz),.152,HONEY,9)
            solid(x,1.4,z+dz,.31,2.8,.31)
        cylinder(m,'Balance log',(x,.56,z-1.6),(x,1.15,z+1.6),.15,WOOD,10)
        if j==4:
            continue
        for k in range(8):
            y=.76+1.45*abs(k-3.5)/3.5
            dz=(k-3.5)*.352
            cylinder(m,'Net strand',(x,y,z+dz),(x+1.88,y-.12,-9.6+(j+1)%2*.85+dz),.028,DARK,5)
        for k in range(7):
            px=x+.3*k
            pz=z+(-1 if j%2 else 1)*k*.135
            for sign in SIDES:
                cylinder(m,'Net crossing',(px,.67,pz),(px,2.2,pz+sign*1.24),.023,DARK,5)
        solid(x+.93,1.1,-9.17,1.84,.85,1.14)


def skate(m,solid):
    m.group('Skate plaza | opposing quarter pipes, coping, funbox and rails')
    for side in SIDES:
        x=48.8+side*13.4
        for j in range(12):
            t=j/12
            y=.22+1.83*(1-math.cos(t*math.pi/2))
            m.cube('Quarter pipe',(x+side*3.1*t,.19+(y-.19)/2,-33.6),(.27,y-.19,6),'cp_bronze')
        m.cube('Roll-in deck',(x+side*3.7,1.025,-33.6),(1.6,1.7,6),WOOD)
        cylinder(m,'Coping',(x+side*3,1.91,-36.6),(x+side*3,1.91,-30.6),.055,STEEL)
        solid(x+side*2.9,1,-33.6,3,1.8,6)
    for x in (43,55):
        for j in range(3):
            cylinder(m,'Rail post',(x,.18,-36.6+j*2.2),(x,.9,-36.6+j*2.2),.047,DARK)
        cylinder(m,'Grind rail',(x,.91,-37.0),(x,.91,-31.8),.057,DARK)
        solid(x,.57,-34.6,.11,.8,5.2)


def kiosk(m,solid):
    m.group('Coffee trailer | MAMONT')
    x,z=-34,-19.8
    m.cube('Coffee trailer',(x,1.59,z),(4.5,2.42,2.36),'cp_bronze')
    m.cube('Kiosk roof',(x,2.87,z),(4.62,.21,2.48),DARK)
    m.cube('Frost',(x,3,z),(4.63,.085,2.5),'cp_snow')
    m.cube('Serving hatch',(x,1.83,z-1.19),(3.3,1.1,.12),DARK)
    m.cube('Canopy',(x,2.42,z-1.53),(3.57,.087,.82),WOOD,rotation=(-14,0,0))
    m.cube('Counter',(x,1.23,z-1.43),(3.46,.1,.59),HONEY)
    for i in range(8):
        px=x-1.28+i*.36
        cylinder(m,'Cup',(px,1.29,z-1.47),(px,1.46,z-1.47),.061,'cp_white',8,.085)
        cylinder(m,'Lid',(px,1.46,z-1.47),(px,1.49,z-1.47),.088,DARK,8)
    for side in SIDES:
        for xx in (-1.47,1.47):
            cylinder(m,'Trailer wheel',(x+xx,.52,z+side*1.03),(x+xx,.52,z+side*1.3),.38,DARK,14)
            cylinder(m,'Hub',(x+xx,.52,z+side*1.3),(x+xx,.52,z+side*1.33),.21,STEEL,12)
    text(m,'МАМОНТ',(x,3.28,z-1.17),.47,GOLD)
    solid(x,1.54,z,4.55,2.85,2.54)

def planting(trees):
    # Interpolate the actual two triangles of each 3.2 m snow tile, including the graded plaza.
    base = ROOT / 'SourceAssets/models/YugorskyPark'
    heights = {}
    snow = False
    for line in (base/'yugorsky_park.obj').read_text(encoding="utf8").splitlines():
        if line.startswith("usemtl "):
            snow = line == "usemtl cp_snow"
        if snow and line.startswith("v "):
            x,y,z = map(float,line.split()[1:])
            heights[round((x+88)/3.2),round((z+88)/3.2)] = y

    def ground(x,z):
        a,b = (x+88)/3.2,(z+88)/3.2
        i,j = int(a),int(b)
        u,v = a-i,b-j
        return (heights[i,j]*(1-max(u,v)) + heights[i+1,j+1]*min(u,v)
                + heights[i+1,j]*max(0,u-v) + heights[i,j+1]*max(0,v-u))

    layout = json.loads((base/'layout.json').read_text(encoding='utf8'))
    occupied = layout['trees']
    lamps = layout['lamps'] + park_lamps()
    rng = random.Random(484)
    def plant(x,z):
        # Keep the south approach to the shop clear of low spruce branches.
        if x == 38 and z == -57:
            z = -52
        x,z = round(x + rng.uniform(-.45,.45),2),round(z + rng.uniform(-.5,.5),2)
        if 19<x<25 and -29<z<-6 or 26<x<60 and -19<z<-15: return
        if abs(x-29)<2.5 and -43<z<23 or -61<x<-21 and -26<z<3: return
        if any(math.hypot(x-p['x'],z-p['z'])<2.8 for p in occupied+trees):
            return
        trees.append(dict(assetId=rng.choice(('birch','birch','maple','pine','spruce')),
                          x=x,y=round(ground(x,z)-.06,3),z=z,yaw=rng.randint(0,359),scale=round(rng.uniform(.64,.99),2)))
    for side in SIDES:
        for x in (9.6,12.5,19,25,32,38):
            for z in (-79,-74,-69,-57):
                plant(x*side, -53 if x == 25 and z == -57 else z)
        for z in (-50,-44,-39,-35):
            plant(side*10.4,z)
        for z in (12,18,24,30,34,43,50,56):
            plant(side*10.6,z)
        for z in range(-48,27,6):
            plant(side*65,z)
    for x in (-62,-57,-51,-45,-40,-35,-30,-24):
        for z in (-30,-35,1):
            plant(x,z)
    for x in (21,25,30,35):
        for z in range(-24,25,6):
            plant(x,z)
    trees[:] = [t for t in trees if clear_of_lamps(t['x'], t['z'], t, lamps)]


def skyline(m):
    m.group("Distant residential blocks behind the tree line")
    for x,z in ((-48,-99),(7,-102),(55,-97),(-65,98),(-8,105),(48,99)):
        m.cube('Brick residential wing',(x,8,z),(38,18,12),'cp_granite')
        m.cube('Snow cornice',(x,17.09,z),(38.6,.25,12.7),'cp_snow')
        side = 1 if z<0 else -1
        for floor in range(5):
            for i in range(12):
                px = x-16.5+3*i
                y = 2.4+floor*3.1
                m.cube('Window reveal',(px,y,z+side*6.03),(1.54,1.71,.14),METAL)
                m.cube('Window',(px,y,z+side*6.11),(1.39,1.53,.04),GOLD if (i*7+floor+x)%9<2 else 'cp_glass')
                if i%4==1:
                    m.cube('Balcony',(px,y-.5,z+side*6.61),(2.9,1,1.25),'cp_wall')
                    m.cube('Sill',(px,y+.04,z+side*6.65),(3,.085,1.29),'cp_snow')


# Map distances below are in game metres. The main terrain is exported at 80% scale.
def garden_paths():
    # From the south gate, the two western paths fan out towards the station.
    arc = [(21 * math.cos(i*math.pi/48), 21.6 - 19.6*math.sin(i*math.pi/48)) for i in range(49)]
    paths = [
        (3.4, [(-73.6,21.6),(73.6,21.6)]),
        (2.8, arc),
        (2.75, [(-73.6,55),(-64,39),(-50,21.6)]),
        (2.75, [(-73.6,-53),(-61,-35),(-58.6,-24),(-58.6,-6),(-49,1),(-23,1),(-14,7)]),
        (2.6, [(-35,17.4),(-35,31)]),
        (2.6, [(29,-30),(29,21.6)]),
        (2.4, [(13,-27),(19,-30),(29,-30)]),
        (2.6, [(29,-29),(31,-29)]),
        (2.4, [(29,-17),(58,-17)]),
        (2.4, [(58,-17),(58,21.6)]),
        (2.4, [(58,21.6),(58,49),(58,56)]),
        (2.4, [(16,21.6),(16,44),(58,44)]),
        (2.4, [(16,44),(16,56),(0,61)]),
        (2.4, [(16,56),(54,56)]),
        (2.6, [(0,38.4),(-25,38.4)]),
    ]
    return paths


def path_margin(paths,x,z):
    def distance(x,z,a,b):
        dx,dz = b[0]-a[0], b[1]-a[1]
        u = max(0,min(1, ((x-a[0])*dx+(z-a[1])*dz)/(dx*dx+dz*dz)))
        return math.hypot(x-a[0]-u*dx,z-a[1]-u*dz)

    return min(distance(x,z,a,b)-width/2 for width,points in paths for a,b in zip(points,points[1:]))


def link_gardens(m, trees, lamps):
    from geometry import ribbon
    paths = garden_paths()
    arc = paths[1][1]
    memorial = (-11.2,28.8)

    def clearing(x,z,extra):
        return (path_margin(paths,x,z)<extra or math.hypot(x-memorial[0],z-memorial[1]) < 6+extra
                or (18-extra < x < 24+extra and -29-extra < z < -6+extra)
                or (28-extra < x < 68+extra and -43-extra < z < -25+extra)
                or (-60-extra < x < -17+extra and -24-extra < z < 0+extra)
                or (-11-extra < x < 0 and 19 < z < 35))

    # Grade the terrain below walks, keeping a smooth transition to the surrounding snow.
    heights = {}
    for part in m.elements:
        if part['name'] != 'Snow covered lawn':
            continue
        for v in part['vertices'].values():
            x,z = v[0]*.8,v[2]*.8
            if clearing(x,z,3.8):
                v[1] = 0
            elif clearing(x,z,6):
                v[1] *= .35
            heights[round((x+88)/3.2),round((z+88)/3.2)] = v[1]

    def ground(x,z):
        i,u = divmod((x+88)/3.2,1)
        j,v = divmod((z+88)/3.2,1)
        return (heights[i,j]*(1-max(u,v))+heights[i+1,j+1]*min(u,v)
                +heights[i+1,j]*max(0,u-v)+heights[i,j+1]*max(0,v-u))

    omitted = set()
    for part in m.elements:
        if part['name'] not in ('Dormant ornamental grass clump', 'Park litter bin', 'Bin rim'):
            continue
        vs = list(part['vertices'].values())
        x, y, z = (sum(axis)/len(vs) for axis in zip(*vs))
        x *= .8
        z *= .8
        if clearing(x,z,1.05):
            omitted.add(part['uuid'])
            continue
        offset = {'Dormant ornamental grass clump':.35,'Park litter bin':.5,'Bin rim':.98}[part['name']]
        dy = ground(x,z) + offset - y
        for v in vs:
            v[1] += dy
    m.elements[:] = [p for p in m.elements if p['uuid'] not in omitted]
    for group in m.outliner:
        group['children'] = [uid for uid in group['children'] if uid not in omitted]

    lamps = lamps + park_lamps()
    occupied = [(t['x']*.8,t['z']*.8) for t in trees]
    for i,tree in enumerate(trees):
        x,z = occupied[i]
        if clearing(x,z,1.35) or not clear_of_lamps(x,z,tree,lamps):
            # Keep each displaced tree on the nearest free verge away from attractions.
            for radius in range(2,34,2):
                found = False
                for j in range(24):
                    a = j*math.pi/12
                    u,v = round(x+radius*math.cos(a),2),round(z+radius*math.sin(a),2)
                    if abs(u)<9 or abs(u)>69 or abs(v)>74 or clearing(u,v,1.6): continue
                    if not clear_of_lamps(u,v,tree,lamps): continue
                    if -61<u<-21 and -34<v<59 or 23<u<42 and 24<v<43: continue
                    if 35<u<57 and -16<v<17 or 27<u<69 and 49<v<71: continue
                    if -40<v<-14 and u<23 or -61<v<-42 and 34<u<69: continue
                    if min(math.hypot(u-tx,v-tz) for tx,tz in occupied)<3.2: continue
                    x,z = occupied[i] = (u,v)
                    tree['x'],tree['z'] = u/.8,v/.8
                    found = True
                    break
                if found: break
            else: raise ValueError(f'No clear planting site for {tree}')
        tree['y'] = round(ground(x,z),4)

    m.group('Station paths, cross avenue and semicircular memorial walk')
    for index,(width,points) in enumerate(paths):
        coords = [(x/.8,z/.8) for x,z in points]
        y = .173 + index*.001
        ribbon(m,'Granite edge',coords,(width+.32)/.8,'cp_concrete',y)
        ribbon(m,'Garden walk',coords,width/.8,'cp_path',y+.002)
    for i in range(0,49,2):
        x,z = arc[i]
        a = i*math.pi/48
        for side in SIDES:
            m.cube('Radial paving inset',((x+side*1.14*math.cos(a))/.8,.182,(z-side*1.14*math.sin(a))/.8),
                   (.47,.009,.14),'cp_paving',rotation_y=math.degrees(a))

    # The memorial faces the public walk with space for visitors on all sides.
    m.group('Central memorial garden')
    x,z = memorial[0]/.8,memorial[1]/.8
    m.cube('Memorial forecourt',(x,.08,z-2),(12,.16,14),'cp_paving')
    for i in range(3):
        m.cube('Granite plinth',(x,.215+i*.13,z),(6-i*.65,.135,4-i*.53),'cp_concrete')
    m.cube('Dark polished memorial stone',(x,1.99,z),(3.25,2.95,.62),'cp_dark')
    text(m, 'ПАМЯТИ', (x,2.62,z-.33),.33,'cp_gold')
    text(m, 'МИРНЫХ ЖИТЕЛЕЙ', (x,2.06,z-.33),.265,'cp_gold')
    for side in SIDES:
        for i in range(6):
            cylinder(m,'Memorial garden edging',(x+side*4.9,.15,z+3-i*1.65),
                     (x+side*4.9,.49,z+3-i*1.65),.56,'cp_wood_worn',8,.46)
