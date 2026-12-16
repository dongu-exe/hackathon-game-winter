"""Expressive faceted story characters; helpers use the existing rigid-joint actor exporter."""
import math

def loft(model, name, rings, material, sides=24):
    '''Elliptical cross sections from bottom to top, displaced along the sagittal axis.'''
    vertices=[]
    for y,width,depth,z in rings:
        for i in range(sides):
            a=math.tau*i/sides
            vertices.append((width*math.sin(a),y,z-depth*math.cos(a)))
    faces=[list(range(sides)),list(reversed(range(len(vertices)-sides,len(vertices))))]
    for j in range(len(rings)-1):
        for i in range(sides):
            p=j*sides+i
            q=j*sides+(i+1)%sides
            faces.append([p,p+sides,q+sides,q])
    model.mesh(name,vertices,faces,material)


def story_face(a,kind,variant):
    child=kind in ('girl','boy')
    santa=kind=='ded-moroz'
    silver=santa or kind=='grandmother'
    blob,tube=a.blob,a.tube
    scale=1 if child else .93
    profile=[(1.465,.074,.110,-.034),(1.485,.144,.158,-.031),(1.535,.205,.191,-.024),
             (1.60,.245,.21,-.019),(1.69,.258,.225,-.012),(1.79,.258,.227,-.005),
             (1.875,.245,.221,.004),(1.95,.212,.191,.011),(2.01,.147,.14,.012),(2.045,.056,.06,.012)]
    loft(a.model,'Continuous rounded cheeks and jaw',[(y,x*scale,d*scale,z) for y,x,d,z in profile],'skin',32)
    for side in (-1,1):
        x=side*.25*scale
        blob('Ear',(x,1.707,-.008),(.045,.065,.037),'skin',14,8)
        blob('Concha',(x+side*.015,1.707,-.034),(.022,.037,.011),'blush',12,6)
        if child and variant != 'circus-child':
            # A single flush oval follows the cheek instead of beads protruding from the face.
            points=[]
            for j in range(16):
                angle=j*math.tau/16
                xx=side*(.157+.028*math.cos(angle))
                yy=1.682+.011*math.sin(angle)
                z=-.016-.225*math.sqrt(1-(xx/.258)**2)
                points.append((xx,yy,z))
            a.model.mesh('Warm cheek',points,[list(range(16))[::-side]],'blush')
        x=side*.098*scale
        size=.94 if child else .76
        depth=-.214*scale
        blob('Eye white',(x,1.773,depth),(.062*size,.070*size,.025),'white',22,10)
        blob('Iris',(x-side*.003,1.772,depth-.019),(.040*size,.050*size,.013),'iris',20,10)
        blob('Pupil',(x-side*.004,1.774,depth-.029),(.025*size,.035*size,.007),'black',16,8)
        blob('Catchlight',(x-.011,1.793,depth-.035),(.009,.011,.004),'white',10,5)
        blob('Reflected snow',(x+.012,1.755,depth-.035),(.0045,.0045,.002),'white',8,4)
        brow='fur' if silver else 'hair'
        for i in range(8):
            def arc(j):
                t=j/8
                xx=(.049+t*.105)*scale
                y=1.859+.020*math.sin(t*math.pi)+.009*(1-t)
                return (side*xx,y,.003-.223*scale*math.sqrt(1-(xx/(.248*scale))**2))
            tube('Tapered brow',arc(i),arc(i+1),.0125-i*.0008,brow,.0117-i*.0008,8)
    blob('Nose',(0,1.703,-.232*scale),(.034,.026,.031),'skin',20,9)
    # A narrow smiling arc conforms to the face, including at the corners.
    for i in range(12):
        def smile(j):
            t=(j-6)/6
            return .067*t,1.609+.022*t*t,-.019-.213*scale+.005*t*t
        tube('Smile',smile(i),smile(i+1),.006 if i in (0,11) else .007,'lips',None,8)
    if variant in ('football-child','mammoth-child'):
        blob('Open smile',(0,1.611,-.02-.213*scale),(.052,.021,.005),'lips',16,7)
        blob('Teeth',(0,1.621,-.024-.213*scale),(.044,.008,.003),'white',16,6)

    if santa:
        return
    hair='white' if silver else 'hair'
    # Rounded nape, temples and individual swept locks, with a different part for each child.
    blob('Nape',(0,1.794,.093),(.263*scale,.198 if kind=='traveller' else .241,.164),hair,24,12)
    if kind=='traveller':
        blob('Under cap',(0,1.877,.035),(.256,.111,.201),hair,24,10)
        return
    blob('Crown',(0,1.933,.036),(.282*scale,.162,.245),hair,26,12)
    if variant=='mammoth-child':
        blob('Ponytail',(0,1.667,.266),(.201,.314,.118),'hair',20,10)
    for side in (-1,1):
        blob('Temple lock',(side*.222*scale,1.839,-.052),(.056,.118,.10),hair,16,8)
    direction=-1 if variant in ('mammoth-child','football-child') else 1
    count=9 if variant=='circus-child' else 6
    for i in range(count):
        u=i/(count-1)*2-1
        x=u*.204*scale*direction
        y=1.996-.066*u*u
        z=-.163*scale+.084*u*u
        if variant=='circus-child':
            blob('Curl',(x,y+.013*math.cos(i*3),z),(.068,.086,.084),hair,14,8)
        else:
            lock=blob('Side swept fringe',(x,y,z),(.078,.097,.068),hair,16,8)
            angle=direction*(.72 if u<.48 else -.64)
            for point in lock['vertices'].values():
                dx,dy=point[0]-x,point[1]-y
                point[0]=x+dx*math.cos(angle)+dy*math.sin(angle)
                point[1]=y+dy*math.cos(angle)-dx*math.sin(angle)
    if variant=='circus-child':
        for side in (-1,1):
            for j in range(3):
                x=.12+j*.026
                z=-.016-.225*math.sqrt(1-(x/.258)**2)
                blob('Freckle',(side*x,1.695-j%2*.013,z),(.006,.006,.004),'hair',8,4)


def story_person(Actor, kind, variant=None):
    santa=kind=='ded-moroz'; child=kind in ('girl','boy'); traveller=kind=='traveller'; grandmother=kind=='grandmother'
    a=Actor(variant or kind,kind.title()+' — expressive winter story character')
    a.model.colors.update({'skin':(213,161,122),'coat':{'girl':(166,49,56),'boy':(177,43,47),'mother':(73,112,89),'father':(66,86,109),'grandmother':(117,91,127),'traveller':(28,101,121),'ded-moroz':(160,28,40),'trainer':(143,29,39)}[kind],
        'iris':(103,69,39),'blush':(192,119,94),'lips':(119,65,56),'hair':(72,43,27),'cream':(236,222,193),'cap':(201,188,153),'brim':(189,117,43),'pack':(117,76,37),'seam':(27,76,90),'trouser':(39,53,64),'sole':(31,28,27),'fur':(231,224,205)})
    if variant:
        outfits={'park-child':((35,155,79),(237,187,68),(41,127,162)),
                 'football-child':((183,36,43),(87,48,30),(109,74,43)),
                 'mammoth-child':((242,187,40),(56,35,68),(48,112,151)),
                 'circus-child':((40,72,111),(209,101,28),(45,141,111))}
        coat,hair,iris=outfits[variant];a.model.colors.update({'coat':coat,'hair':hair,'iris':iris,'sleeve':(239,227,198),'ribbon':(171,36,79),'strap':(30,110,117)})
    def blob(n,p,r,c,s=16,k=8):return a.blob(n,p,r,c,s,k)
    def tube(n,p,q,r,c,t=None,s=14):return a.tube(n,p,q,r,c,t,s)
    a.joint('Body',(0,1.05,0))
    if santa:
        tube('Long flared velvet shuba',(0,.20,0),(0,1.35,0),.48,'coat',.36,24)
        blob('Rounded warm coat shoulders',(0,1.25,0),(.46,.31,.29),'coat',20,10)
        tube('Wide fur coat hem',(0,.20,0),(0,.31,0),.50,'fur',.49,24)
        # Front fur opening follows the front contour rather than floating off the coat.
        for i in range(13):
            y=.33+i*.075;z=-.46+(y-.33)*.085
            blob('Scalloped front fur trim',(0,y,z),(.066,.065,.028),'fur',10,5)
        for side in (-1,1):
            for i in range(7):
                y=.36+i*.125;z=-.43+(y-.36)*.08
                for j in range(6):
                    t=j*math.pi/5;x=side*(.14+.055*math.sin(t));yy=y+.05*math.cos(t)
                    blob('Ivory coat embroidery',(x,yy,z),(.017,.018,.011),'cream',7,3)
        tube('Fur neck shawl',(0,1.40,0),(0,1.50,0),.38,'fur',.28,20)
    else:
        width=.30 if child else .318
        loft(a.model,'Soft fitted winter jacket',[
            (.805,width*.89,.167,0),(.84,width,.183,0),(.925,width,.19,0),
            (1.11,width*.99,.204,0),(1.25,width,.203,0),(1.35,.35,.19,0),
            (1.417,.32,.175,0),(1.46,.222,.152,0),(1.51,.158,.147,0)],'coat')
        loft(a.model,'Ribbed knit hem',[(.797,width*.90,.171,0),(.817,width*.96,.18,0),
            (.877,width*1.012,.192,0),(.89,width,.186,0)],'coat')
        loft(a.model,'Rolled collar',[(1.397,.189,.176,0),(1.426,.217,.207,0),
            (1.50,.218,.204,0),(1.528,.192,.172,0)],'coat')
        if kind=='trainer':
            for side in (-1,1):
                tube('Ringmaster gold braided lapel',(side*.06,1.42,-.19),(side*.19,1.02,-.18),.022,'gold',None,10)
                a.model.cube('Long ringmaster tailcoat panel',(side*.17,.70,.13),(.23,.55,.13),'coat',rotation=(side*4,0,0))
            blob('White shirtfront',(0,1.33,-.192),(.085,.17,.018),'cream',14,7)
            for side in (-1,1):blob('Black bow tie',(side*.045,1.43,-.221),(.052,.031,.022),'black',12,6)
        if traveller:
            blob('Folded hood',(0,1.46,.10),(.20,.12,.12),'coat')
            for side in (-1,1):
                tube('Jacket hood drawstring',(side*.08,1.43,-.17),(side*.09,1.25,-.2),.012,'cream',None,8)
                tube('Jacket pocket welt',(side*.1,.99,-.191),(side*.24,1.04,-.16),.014,'seam',None,8)
            tube('Jacket zipper',(0,.88,-.198),(0,1.41,-.184),.012,'seam',None,8)
        elif child and variant in (None,'football-child'):
            # Knitted snowflake, cuffs and hem distinguish children from formal adults.
            for x in (-.17,.17):
                for j in range(3):
                    t=j*math.pi/3;dx,dz=math.cos(t)*.05,math.sin(t)*.05
                    tube('Sweater embroidered snowflake',(x-dx,1.15-dz,-.197),(x+dx,1.15+dz,-.197),.009,'cream',None,6)
        elif not variant:
            for y in (.96,1.13,1.30):blob('Cardigan button',(.035,y,-.201),(.021,.021,.012),'gold',8,4)
            tube('Cardigan edge',(0,.86,-.2),(0,1.39,-.19),.013,'cream',None,8)
    if variant=='football-child':
        for y in (1.063,1.244):
            for j in range(-5,6):
                x=j*.039
                z=-.205*math.sqrt(1-(x/.30)**2)
                blob('Knitted stitch',(x,y,z),(.014,.007,.006),'cream',8,4)
    if variant=='park-child':
        blob('Green hoodie hood',(0,1.43,.10),(.286,.16,.206),'coat',20,8)
        for side in (-1,1):tube('Hood drawstring',(side*.08,1.42,-.19),(side*.09,1.18,-.21),.009,'cream',None,8)
    if variant=='mammoth-child':
        for side in (-1,1):
            tube('Teal backpack strap',(side*.20,1.42,-.141),(side*.213,.84,-.136),.036,'strap',None,10)
            tube('Shoulder strap',(side*.20,1.42,-.141),(side*.19,1.39,.216),.036,'strap',None,10)
        blob('School backpack',(0,1.12,.27),(.25,.32,.11),'strap')
    if variant=='circus-child':
        blob('Cream shirt front',(0,1.20,-.192),(.115,.25,.024),'sleeve',16,8)
        for y in (.91,1.05,1.19):blob('Gold waistcoat button',(.02,y,-.229),(.018,.018,.012),'gold',9,4)
        for side in (-1,1):blob('Red bow tie',(side*.047,1.43,-.221),(.055,.034,.022),'ribbon',12,6)
    # Separate hips and lower legs with shoes, not single rectangular pillars.
    for side in (-1,1):
        suffix='L' if side<0 else 'R';a.joint('Leg'+suffix,(side*.145,.83,0),'Body')
        blob('Tailored hip',(side*.145,.811,0),(.136,.134,.139),'trouser',14,7)
        tube('Trouser upper leg',(side*.145,.82,0),(side*.16,.43,.015),.125,'trouser',.105,16)
        a.joint('Shin'+suffix,(side*.16,.43,.015),'Leg'+suffix)
        blob('Rounded knee',(side*.16,.434,.015),(.11,.112,.107),'trouser',14,7)
        tube('Trouser lower leg',(side*.16,.44,.015),(side*.165,.15,.015),.108,'trouser',.085,16)
        blob('Rounded leather shoe',(side*.165,.105,-.075),(.115,.105,.23),'black',18,8)
        blob('Shoe stitched sole',(side*.165,.043,-.078),(.118,.038,.232),'sole',16,5)
    a.joint('Head',(0,1.56,0),'Body')
    head_start=len(a.model.elements)
    story_face(a,kind,variant)
    if santa:
        for side in (-1,1):
            blob('White temple hair',(side*.18,1.77,.018),(.09,.20,.16),'fur',18,9)
            blob('Arched divided moustache',(side*.09,1.655,-.225),(.108,.039,.036),'fur',18,8)
            for i in range(4):
                blob('Layered beard side locks',(side*(.16-i*.025),1.55-i*.09,-.22-i*.05),(.085-i*.006,.13,.07),'fur',14,7)
        loft(a.model,'Tapered snowy beard',[(.873,.011,.022,-.475),(.99,.068,.066,-.449),
            (1.155,.139,.087,-.401),(1.33,.202,.110,-.335),(1.512,.239,.102,-.242),
            (1.596,.207,.09,-.183),(1.62,.127,.072,-.145)],'fur')
        for side in (-1,1):
            for i in range(6):
                t=i/5
                blob('Soft beard curl',(side*(.142-.119*t),1.496-.47*t,-.294-.197*t),
                     (.087-.053*t,.136-.036*t,.055-.019*t),'cream',14,8)
        tube('Soft red hat',(0,1.93,.01),(.09,2.18,.025),.24,'coat',.055,24)
        tube('Wide white hat brim',(0,1.91,.01),(0,2.005,.01),.255,'fur',.25,24)
        blob('Hat white pompon',(.10,2.18,.025),(.075,.075,.075),'fur',14,7)
    else:
        if kind in ('girl','mother'):
            for side in (-1,1):
                blob('Side hair',(side*.20,1.70,.07),(.075,.20,.11),'hair',14,8)
                if kind=='girl':
                    for i in range(3):blob('Braided hair',(side*.23,1.53-i*.07,.04),(.047,.06,.045),'hair',12,6)
                    tube('Ribbon in braid',(side*.23,1.44,.04),(side*.23,1.47,.04),.055,'gold',None,10)
        if variant=='park-child':
            for side in (-1,1):blob('Blonde side ponytail',(side*.27,1.68,.04),(.086,.145,.104),'hair',16,8)
            for side in (-1,1):blob('Pink hair bow',(-.236+side*.038,1.898,-.16),(.049,.04,.034),'ribbon',12,6)
        if variant=='mammoth-child':
            for side in (-1,1):
                cx=side*.098
                for j in range(24):
                    t=j*math.tau/24;u=(j+1)*math.tau/24
                    tube('Round navy glasses',(cx+.082*math.cos(t),1.775+.086*math.sin(t),-.255),(cx+.082*math.cos(u),1.775+.086*math.sin(u),-.255),.009,'strap',None,6)
                tube('Glasses temple',(side*.18,1.779,-.255),(side*.252,1.765,-.04),.009,'strap',None,8)
            tube('Glasses bridge',(-.02,1.775,-.256),(.02,1.775,-.256),.009,'strap',None,6)
            for j in range(5):
                t=j*math.tau/5;blob('Yellow hair flower petal',(.175+.038*math.cos(t),1.94+.038*math.sin(t),-.226),(.028,.028,.019),'gold',10,5)
        if grandmother:
            blob('Silver hair bun',(0,1.94,.18),(.115,.12,.105),'white',18,8)
            for side in (-1,1):
                cx=side*.09
                for j in range(16):
                    t=j*math.tau/16;u=(j+1)*math.tau/16
                    tube('Thin glasses frame',(cx+.071*math.cos(t),1.79+.085*math.sin(t),-.242),(cx+.071*math.cos(u),1.79+.085*math.sin(u),-.242),.005,'gold',None,6)
                tube('Glasses temple',(side*.18,1.779,-.255),(side*.252,1.765,-.04),.006,'gold',None,8)
            tube('Glasses bridge',(-.02,1.79,-.246),(.02,1.79,-.246),.005,'gold',None,6)
        if kind=='trainer':
            tube('Ringmaster broad hat brim',(0,1.98,.025),(0,2.025,.025),.28,'black',None,24)
            tube('Ringmaster felt top hat',(0,2.02,.025),(0,2.29,.025),.19,'black',.21,24)
            tube('Hat gold silk ribbon',(0,2.035,.025),(0,2.09,.025),.195,'gold',None,24)
        if traveller:
            a.joint('Cap',(0,1.985,.025),'Head')
            blob('Beige baseball cap crown',(0,1.985,.025),(.276,.138,.265),'cap',22,10)
            blob('Ochre curved cap brim',(0,1.962,-.235),(.257,.024,.187),'brim',22,6)
            tube('Cap top button',(0,2.105,.025),(0,2.130,.025),.025,'cap',None,10)
    if child:
        # Keep the neck pivot fixed while bringing children's proportions closer to the films.
        for element in a.model.elements[head_start:]:
            for point in element.get('vertices',{}).values():
                point[0]*=1.085
                point[1]=1.56+(point[1]-1.56)*1.075
                point[2]*=1.085
    if traveller:
        # Keep the rigid bag behind the jacket and hood; straps follow the outside of the coat.
        a.joint('Backpack',(0,1.14,.41),'Body')
        blob('Padded backpack back panel',(0,1.10,.229),(.22,.28,.028),'fur_dark',16,8)
        blob('Canvas backpack body',(0,1.11,.405),(.28,.35,.15),'pack',16,8)
        blob('Rounded outer pocket',(0,1.018,.526),(.225,.151,.078),'fur_dark',20,8)
        blob('Leather pocket flap',(0,1.113,.55),(.224,.083,.061),'pack',20,8)
        for side in (-1,1):
            tube('Leather strap',(side*.14,1.399,.534),(side*.14,1.192,.56),.022,'fur_dark',None,8)
            blob('Brass clasp',(side*.14,1.207,.578),(.035,.024,.016),'pack',12,6)
        blob('Backpack rounded flap',(0,1.37,.42),(.28,.10,.17),'pack',14,6)
        for side in (-1,1):
            route=[(side*.18,1.39,.40),(side*.24,1.43,.18),(side*.245,1.45,.025),
                   (side*.20,1.42,-.125),(side*.17,1.30,-.178),(side*.21,1.04,-.16),
                   (side*.30,.96,.01),(side*.24,.94,.36)]
            for i,(start,end) in enumerate(zip(route,route[1:])):
                tube('Shoulder backpack strap '+str(i),start,end,.025,'pack',None,10)
            tube('Backpack side seam',(side*.265,.89,.47),(side*.265,1.28,.47),.009,'fur_dark',None,8)
    # Rounded upper and lower sleeves, jointed open hands and individual fingers.
    for side in (-1,1):
        suffix='L' if side<0 else 'R';a.joint('Arm'+suffix,(side*.34,1.38,0),'Body')
        shoulder=(side*.35,1.37,0);elbow=(side*.46,1.10,-.035)
        tube('Rounded upper sleeve',shoulder,elbow,.14,('sleeve' if variant=='circus-child' else 'coat'),.12,18)
        blob('Sleeve shoulder',shoulder,(.145,.145,.145),('sleeve' if variant=='circus-child' else 'coat'),16,8)
        blob('Soft sleeve elbow',elbow,(.119,.12,.12),('sleeve' if variant=='circus-child' else 'coat'),16,8)
        a.joint('Forearm'+suffix,elbow,'Arm'+suffix)
        wrist=(side*.48,.86,-.12)
        tube('Shaped forearm sleeve',elbow,wrist,.12,('sleeve' if variant=='circus-child' else 'coat'),.09,18)
        tube('Soft knitted cuff',(side*.478,.92,-.10),wrist,.10,'fur' if santa else ('sleeve' if variant=='circus-child' else 'coat'),.095,18)
        a.joint('Hand'+suffix,wrist,'Forearm'+suffix)
        color='coat' if santa else 'skin'
        blob('Palm',(side*.48,.79,-.13),(.085,.095,.043),color,16,8)
        if santa:
            blob('Velvet mitten fingers',(side*.48,.72,-.14),(.084,.075,.044),'coat',16,8)
        else:
            for i in range(4):
                x=side*(.423+i*.035);length=(.075,.105,.10,.075)[i]
                tube('Individual finger',(x,.77,-.137),(x,.77-length,-.15),.017,'skin',.014,10)
                blob('Finger tip',(x,.77-length,-.15),(.015,.021,.016),'skin',10,5)
        blob('Thumb',(side*.40,.80,-.155),(.035,.055,.033),color,12,6)
    if santa:
        a.joint('Staff',(-.55,.8,-.12),'HandL')
        tube('Carved gold staff',(-.55,.03,-.12),(-.55,1.95,-.12),.027,'gold',None,12)
        for i in range(10):
            t=i*math.tau/10
            tube('Staff ornate crystal cage',(-.55+math.cos(t)*.11,2.10,-.12),(-.55,2.31,-.12),.014,'gold',None,8)
        blob('Warm glowing staff crystal',(-.55,2.12,-.12),(.075,.15,.075),'cream',14,8)
    if traveller:
        points=[v for e in a.model.elements for v in e.get('vertices',{}).values()]
        points += [e[k] for e in a.model.elements if e['type']=='cube' for k in ('from','to')]
        bottom=min(v[1] for v in points);factor=1.90/(max(v[1] for v in points)-bottom)
        def move(v):
            for k in range(3):v[k]=(v[k]-(bottom if k==1 else 0))*factor
        for e in a.model.elements:
            for k in ('from','to','origin'):
                if k in e:move(e[k])
            for v in e.get('vertices',{}).values():move(v)
        for g in a.model.groups:move(g['origin'])
        for p in a.parts:move(p['pivot'])
    a.export(1.90 if traveller else 2.3 if santa else 2.05)
