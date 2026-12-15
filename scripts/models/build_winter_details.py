"""Architectural and lighting additions to the existing winter sets, in world metres."""
import json
import math

from build_campaign import COLORS, ROOT, Model, cylinder, ellipsoid, text

PALETTE = dict(COLORS, cp_granite=(92, 83, 80), cp_light_gold=(255, 213, 122), cp_light_ice=(161, 220, 255),
               orange=(240, 94, 29), orange_light=(255, 116, 35), glass_dark=(32, 54, 72))
GOLD, ICE, DARK = 'cp_light_gold', 'cp_light_ice', 'cp_dark'
SIDES = (-1, 1)


def beam(m, a, b, r, color, name='Trim'):
    cylinder(m, name, a, b, r, color, 5)


def bulb(m, p, color=GOLD, r=.085):
    ellipsoid(m, 'Lamp globe', p, (r, r, r), color, 1, 6, 2, 0)


def festoon(m, a, b, drop, colors, n=14):
    for i in range(n + 1):
        t = i / n
        x, y, z = (u + (v-u)*t for u, v in zip(a, b))
        p = x, y - 4*drop*t*(1-t), z
        if i:
            beam(m, prev, p, .022, 'cp_metal', 'Suspension cable')
        bulb(m, p, colors[i % len(colors)])
        prev = p


def star(m, x, y, z, r, color):
    pts = [(x, y, z-.12)]
    for i in range(10):
        a = i * math.pi / 5
        d = r if i % 2 == 0 else .44*r
        pts.append((x + d*math.sin(a), y + d*math.cos(a), z))
    m.mesh('Faceted star', pts, [[0, 1+i, 1+(i+1)%10] for i in range(10)], color)


def arena(m):
    m.group('South entrance | sliding doors and suspended canopy')
    for i in range(-5, 6):
        x = i * 2.85
        m.cube('Door glass', (x, 2.15, -95.6), (2.76, 4.3, .18), 'glass_dark')
        for side in SIDES:
            m.cube('Door jamb', (x+side*1.35, 2.15, -95.74), (.09, 4.3, .14), 'cp_frame')
            m.cube('Door pull', (x+side*.17, 1.45, -95.86), (.055, .86, .08), 'cp_frame')
        m.cube('Threshold light', (x, 4.37, -95.78), (2.52, .11, .13), ICE)
        m.cube('Canopy glass pane', (x, 5.32, -99), (2.84, .18, 8), 'glass_dark')
        m.cube('Canopy rib', (x+1.4, 5.45, -99), (.14, .28, 8), 'cp_frame')
        beam(m, (x, 5.42, -102.8), (x, 10.1, -96), .055, 'cp_frame', 'Tension rod')
        m.cube('Entry lighting', (x, 5.16, -100), (1.7, .07, .42), GOLD)
    m.cube('Fascia', (0, 5.35, -103.06), (31.7, .58, .24), 'orange_light')
    m.cube('Nameplate', (0, 12.35, -98.1), (32, 4.1, .6), DARK)
    text(m, 'ДОНБАСС АРЕНА', (0, 12.3, -98.55), 2.55, ICE)
    m.group('Fan shop and cafe frontage')
    for side, sign in ((-1, 'МАГАЗИН'), (1, 'КАФЕ')):
        x = side*27
        m.cube('Storefront',(x,2.7,-91.7),(16,5.4,.6),'glass_dark')
        for i in range(-4,5):
            m.cube('Glazing seam',(x+i*1.95,2.55,-92.1),(.12,5.1,.22),'cp_frame')
            m.cube('Window glow',(x+i*1.95,4.6,-92.24),(1.54,.18,.07),GOLD)
        m.cube('Cantilever',(x,5.7,-93.5),(16.4,.42,4),'cp_metal')
        m.cube('Shop sign',(x,6.85,-95.48),(16.4,2.3,.32),DARK)
        text(m,sign,(x,6.8,-95.72),1.46,'orange_light')
    m.group('South promenade | star inlays')
    for side in SIDES:
        for i in range(10):
            x,z = side*5,-150+i*4
            cylinder(m,'Granite medallion',(x,.132,z),(x,.161,z),.89,DARK,12)
            pts = [(x,.173,z)]
            for j in range(10):
                a = j*math.pi/5
                d = .76 if j%2==0 else .34
                pts.append((x+d*math.sin(a),.173,z+d*math.cos(a)))
            m.mesh('Star inlay',pts,[[0,j+1,(j+1)%10+1] for j in range(10)],'cp_gold')
    m.group('Curtain wall | illuminated mullions and roof edge')
    for i in range(96):
        a, b = i*math.tau/96, (i+1)*math.tau/96
        def point(t, x, h, z):
            return x*math.cos(t), h, z*math.sin(t)
        beam(m, point(a, 116, 7, 93), point(a, 128, 40.7, 104), .13,
             ICE if i % 4 == 0 else 'cp_frame')
        for h, x, z in ((12, 118, 95), (23, 123, 99), (35, 127, 103)):
            beam(m, point(a,x,h,z), point(b,x,h,z), .095, 'cp_metal')
        beam(m, point(a,137.6,47+4.5*math.sin(a),112.6),
             point(b,137.6,47+4.5*math.sin(b),112.6), .25, ICE, 'Roof light')
    m.group('Tier ribbons, pitchside boards and match lighting')
    for i in range(64):
        a,b = i*math.tau/64, (i+1)*math.tau/64
        for x,z,h in ((63,41,1.08),(78,55,10.8),(92,67,19.65)):
            color = ('orange_light', DARK, 'orange', DARK)[i%4]
            pts = [point(t,x,y,z) for t,y in ((a,h-.85),(b,h-.85),(b,h),(a,h))]
            m.mesh('LED board', pts, [[0,1,2,3]], color)
            beam(m, pts[2], pts[3], .05, GOLD)
        if i % 2 == 0:
            beam(m, point(a,77,43,57),point(a,77,46.6+4.5*math.sin(a),57), .14, 'cp_frame')
            for j in range(4):
                t = a + (j-1.5)*.021
                m.cube('Floodlight array', point(t,77,42.6,57), (1.15,.85,.32), ICE, rotation_y=90-math.degrees(t))
    m.group('Aisle nosings, terrace railings and alternating seat backs')
    for sector in range(16):
        t = (sector+.04)*math.tau/16
        for row in range(28):
            h = 2+row*.98
            rx,rz=65+row*1.52,43+row*1.37
            a = (rx*math.cos(t),h+.14,rz*math.sin(t))
            b = ((rx+1.52)*math.cos(t),h+1.12,(rz+1.37)*math.sin(t))
            beam(m,a,b,.084,'cp_frame','Aisle centre stripe')
            if row%3==0:
                x,y,z=a
                beam(m,a,(x,y+1,z),.048,'cp_metal','Railing support')
                if row:
                    beam(m,last,(x,y+1,z),.055,'cp_frame','Railing')
                last=x,y+1,z
        for side in SIDES:
            u=t+side*.046
            x,z=64.7*math.cos(u),42.65*math.sin(u)
            beam(m,(x,2,z),(x,3.8,z),.09,'cp_frame')
            m.cube('Sector marker',(x,3.55,z),(1.72,.72,.13),'orange_light',rotation_y=90-math.degrees(u))
    m.group('South entrance | granite joints and channel lighting')
    for i in range(15):
        m.cube('Joint',(0,.154,-150+i*3),(27,.015,.052),'cp_metal')
    for side in SIDES:
        for i in range(6):
            x=side*(1.9+i*2)
            m.cube('Joint',(x,.152,-131),(.047,.014,42),'cp_metal')
        for i in range(15):
            m.cube('Promenade edge light',(side*8.6,.165,-150+i*3),(.11,.028,2.4),'orange_light')
    m.group('Complete goal net and corner flags')
    for side in SIDES:
        for i in range(25):
            z = -3.66 + 7.32*i/24
            beam(m,(side*52.5,2.51,z),(side*54.5,2.2,z),.012,'cp_white')
        for sign in SIDES:
            z=sign*3.66
            for i in range(1,9):
                t=i/9
                beam(m,(side*52.5,2.51*t,z),(side*54.5,2.2*t,z),.012,'cp_white')
            for i in range(1,7):
                x = side*(52.5+i*2/7)
                beam(m,(x,.08,z),(x,2.51-.31*i/7,z),.012,'cp_white')
            x,z = side*52.5,sign*34
            beam(m,(x,.07,z),(x,1.65,z),.024,'cp_white')
            m.mesh('Corner pennant',[(x,1.65,z),(x,1.28,z),(x+.54*side,1.43,z+.14)],[[0,1,2]],'orange_light')


def yugorsky(m):
    m.group('Carved gateway | paired ivory curves and northern diamonds')
    for z in (-68,-48,-36):
        for side in SIDES:
            x = side*3.85
            m.cube('Carved timber', (x, 2.15, z), (.48, 4.3, .52), 'cp_wood')
            for i in range(6):
                m.cube('Inlaid rhombus', (x, .55 + i*.59, z-.27), (.29,.29,.04),
                       ICE if i%2 else 'cp_play', rotation=(0,0,45))
            for i in range(12):
                a, b = i*math.pi/24, (i+1)*math.pi/24
                def arc(t):
                    return x*math.cos(t), 3.25 + 2.3*math.sin(t), z
                cylinder(m,'Tusk arch',arc(a),arc(b),.23-i*.014,'cp_white',8,.216-i*.014)
                bulb(m,arc(a),ICE,.1)
        m.cube('Pendant', (0,4.78,z), (.86,.86,.20), 'cp_seat_blue', rotation=(0,0,45))
        m.cube('Diamond light', (0,4.78,z-.12), (.55,.55,.09), ICE, rotation=(0,0,45))
    m.group('Mammoth promenade | winter garlands')
    for side in SIDES:
        x = 3.85*side
        for a,b in ((-68,-48),(-48,-36)):
            festoon(m,(x,4.1,a),(x,4.1,b),.76,[GOLD,ICE,ICE],24)
    m.group('Snow-capped market awning and illuminated display')
    m.cube('Snow cornice',(52,3.54,-51.2),(10.7,.18,7.8),'cp_snow')
    for i in range(21):
        x=47+i*.5
        m.cube('Awning stripe',(x,3.05,-55.24),(.502,.11,1.4),
               'cp_red' if i%2 else 'cp_white', rotation=(-20,0,0))
        bulb(m,(x,2.74,-55.91),GOLD,.064)
    m.cube('Sign frame',(52,4.12,-54.82),(7.7,1.22,.3),'cp_wood')
    text(m,'ПАРКОВАЯ ЛАВКА',(52,4.1,-55.02),.67,GOLD)
    for x in (49,55):
        for i in range(8):
            m.cube('Sill trim',(x-1.6+i*.46,.46,-54.81),(.25,.25,.05),ICE,rotation=(0,0,45))
    m.group('Paving | stepped ornaments on the main axis')
    for side in SIDES:
        for i in range(24):
            x,z = side*2.99,-73+i*2.4
            m.cube('Pale granite panel',(x,.233,z),(1.15,.011,2.35),'cp_concrete')
            m.cube('Diamond mosaic',(x,.241,z),(.68,.012,.68),'cp_seat_blue',rotation_y=45)
            m.cube('Ochre centre',(x,.249,z),(.34,.012,.34),'cp_play',rotation_y=45)
    m.group('Herd plaza | bronze relief and split rail backdrop')
    for i in range(7):
        x,z = -34+4*i,-15.65
        for y in (.5,.95):
            m.cube('Timber rail',(x,y,z),(4,.16,.15),'cp_wood')
        for dx in (-2,2):
            m.cube('Mortised post',(x+dx, .58,z),(.22,1.16,.22),'cp_wood_worn')
            m.cube('Snow cap',(x+dx,1.2,z),(.26,.09,.26),'cp_snow')
    for i in range(9):
        x=-34+i*3.2
        m.cube('Light granite band',(x,.159,-26.4),(3.16,.01,.77),'cp_concrete')
        for dx in (-1,0,1):
            m.cube('Border mosaic',(x+dx,.168,-26.4),(.38,.01,.38),'cp_bronze',rotation_y=45)


def circus(m):
    m.group('Kosmos | entrance canopy with chaser lights')
    m.cube('Marquee',(0,3.98,-28.3),(16,.4,4.55),'cp_red')
    for y in (3.77,4.22):
        m.cube('Brass trim',(0,y,-30.56),(16.1,.085,.12),'cp_gold')
    for i in range(41):
        bulb(m,(-7.8+i*.39,4,-30.63),GOLD,.115)
    for x in range(-7,8,2):
        m.cube('Marquee soffit',(x,3.73,-28.7),(.72,.08,3.5),GOLD)
    m.group('Illuminated window ribs')
    for i in range(-28,29):
        a=i*math.tau/128
        x,z=27.65*math.sin(a),-27.65*math.cos(a)
        h=15.4+3.4*math.cos(a)
        beam(m,(x,4.35,z),(x,h,z),.045,'cp_frame')
        for y in (7.2,10.1,13.1):
            bulb(m,(x,y,z),GOLD,.072)
        bulb(m,(x,h,z),ICE,.11)
    m.group('Fountain promenade | warm and cool string lights')
    for side in SIDES:
        x=6.9*side
        for i in range(4):
            z=-55+i*7
            beam(m,(x,.08,z),(x,4.9,z),.09,'cp_metal')
            star(m,x,5,z,.54,GOLD)
            if i:
                festoon(m,(x,4.65,z-7),(x,4.65,z),.98,[ICE,GOLD],12)
    m.group('Manège | sand compass rose and gold ring braid')
    for i in range(72):
        a,b = i*math.tau/72,(i+1)*math.tau/72
        def polar(t,r,y):
            return (math.cos(t)*r,y,math.sin(t)*r)
        for r in (6.25,8.52):
            beam(m,polar(a,r,.222),polar(b,r,.222),.026,'cp_gold')
        pts = [polar(a,8.45,.224),polar(b,8.45,.224),polar((a+b)/2,6.45,.224)]
        m.mesh('Ring diamond',pts,[[0,1,2]],'cp_red' if i%2==0 else 'cp_white')
        if min(abs(math.sin(a)),abs(math.cos(a)))>.24:
            bulb(m,polar(a,9.04,.42),GOLD,.062)
    for i in range(8):
        x=-7+i*2
        star(m,x,4.8+.105*x*x,19,.78,GOLD)
        beam(m,(x,4.9+.105*x*x,19),(x,14.4,19),.018,'cp_gold')


def square(m):
    m.group('Illuminated windows of the post office, theatre and Palace')
    for floor in range(3):
        for i in range(14):
            z=-21+i*5
            if (i+floor*3)%4 in (0,1):
                for dz in (-.57,.57):
                    m.cube('Office panes',(75.45,2.4+floor*4.05,z+dz),(.065,2.12,.98),GOLD)
    for floor in range(5):
        for row in range(4,10):
            if (row+floor)%3==0:
                continue
            z = -10+row*4.5
            for y,h in ((2.3,1.44),(3.50,.54)):
                m.cube('Hotel panes',(-83.10,y+floor*4.2,z),(.06,h,1.28),GOLD)
    for x in (-14,-7,0,7,14):
        for dx in (-.61,.61):
            m.cube('Theatre windows',(x+dx,11.5,85.1),(1.07,3.55,.09),GOLD)
            m.cube('Theatre transom',(x+dx,4.4,85.03),(.92,.9,.09),GOLD)
    m.group('Illumination canopy | illuminated snowflake avenue')
    for i in range(6):
        z=-48+i*4
        for side in SIDES:
            x=side*7.9
            beam(m,(x,.1,z),(x,7.25,z),.11,'cp_metal')
            for y in (.55,1.25,6.7):
                cylinder(m,'Brass collar',(x,y,z),(x,y+.17,z),.17,'cp_gold',8)
            bulb(m,(x,7.35,z),GOLD,.2)
            if i:
                festoon(m,(x,7.1,z-4),(x,7.1,z),1,[GOLD,ICE],10)
        festoon(m,(-7.9,7.15,z),(7.9,7.15,z),1.4,[ICE,ICE,GOLD],26)
        for x in (-6.2,-4.3,4.3,6.2):
            y = 4.65 + .029*x*x
            beam(m,(x,y+.68,z),(x,5.75+.0224*x*x,z),.018,'cp_metal')
            for j in range(6):
                a = j*math.pi/3
                p = (x+.41*math.cos(a),y+.41*math.sin(a),z)
                beam(m,(x,y,z),(x+.69*math.cos(a),y+.69*math.sin(a),z),.031,ICE)
                for side in SIDES:
                    b = a + side*.94
                    beam(m,p,(p[0]+.23*math.cos(b),p[1]+.23*math.sin(b),z),.024,ICE)
    m.group('Main spruce | strings of ice lights and gold stars')
    for i in range(16):
        a = i*math.tau/16
        for j in range(1,28):
            h = 1.15+j*.74
            r = 6.53*(1-h/23)
            x,z = r*math.cos(a), -8+r*math.sin(a)
            if j%7==3 and i%2==0:
                star(m,x,h,z,.29,GOLD)
            else:
                bulb(m,(x,h,z),ICE if i%4 else GOLD,.084)
    m.group('Square | concentric mosaic around the tree')
    for i in range(64):
        a,b = i*math.tau/64,(i+1)*math.tau/64
        pts = [(r*math.cos(t),.133,-8+r*math.sin(t)) for t,r in
               ((a,10.8),(b,10.8),(b,11.9),(a,11.9))]
        m.mesh('Stone border',pts,[[0,1,2,3]],'cp_granite' if i%2 else 'cp_gold')
    m.group('Winter square | light curtain behind the dance')
    for side in SIDES:
        for i in range(5):
            x = side*(3+4*i)
            beam(m,(x,.1,8),(x,6,8),.085,'cp_metal')
            if not i:
                continue
            festoon(m,(x,5.9,8),(x-side*4,5.9,8),.67,[GOLD],9)
            for k in range(5):
                u=x-side*(k+.5)*.8
                y=2.3+1.15*math.cos(k*1.57)
                beam(m,(u,5.9,8),(u,y,8),.021,ICE)
                star(m,u,y,8,.35,GOLD)


def build():
    folder = ROOT / 'SourceAssets/models/Details'
    catalog = []
    for name, generator in (('donbass-arena-base',arena),('yugorsky-park',yugorsky),
                            ('circus-kosmos',circus),('central-park',square)):
        m = Model(name + ' | winter details', PALETTE)
        generator(m)
        model = folder / (name+'.bbmodel')
        data = m.save(model)
        model.write_text(json.dumps(data,ensure_ascii=False),encoding='utf8')
        obj, mtl = m.export_obj(folder / (name+'.obj'),chunk_size=32)
        # Unity's OBJ importer splits groups, while object records alone are merged.
        obj.write_text(obj.read_text(encoding='utf8').replace('o tile_', 'g tile_'),encoding='utf8')
        lines = obj.read_text(encoding='utf8').splitlines()
        points = [list(map(float,line.split()[1:])) for line in lines if line.startswith('v ')]
        entry = dict(id=name, type='scene details', pivot=[0,0,0], units='metres',
                     dimensionsMetres=[round(max(v)-min(v),3) for v in zip(*points)],
                     triangles=sum(line.startswith('f ') for line in lines),
                     source='Original geometry. References and estimates in docs/research/winter-details.md',
                     license='CC0-1.0', files=[name+'.bbmodel',obj.name,mtl.name])
        catalog.append(entry)
        print(name, entry['triangles'])
    (folder/'catalog.json').write_text(json.dumps(catalog,indent=2),encoding='utf8')


if __name__ == '__main__':
    build()
