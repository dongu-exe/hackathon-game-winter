"""Expressive faceted story characters; helpers use the existing rigid-joint actor exporter."""
import math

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
        blob('Tailored soft torso',(0,1.13,0),(.31 if child else .34,.38,.20),'coat',20,10)
        blob('Rounded shoulder line',(0,1.37,.01),(.36,.16,.20),'coat',18,8)
        tube('Sweater ribbed hem',(0,.82,0),(0,.89,0),.295 if child else .32,'coat',None,18)
        if kind=='trainer':
            for side in (-1,1):
                tube('Ringmaster gold braided lapel',(side*.06,1.42,-.19),(side*.19,1.02,-.18),.022,'gold',None,10)
                a.model.cube('Long ringmaster tailcoat panel',(side*.17,.70,.13),(.23,.55,.13),'coat',rotation=(side*4,0,0))
            blob('White shirtfront',(0,1.33,-.192),(.085,.17,.018),'cream',14,7)
            for side in (-1,1):blob('Black bow tie',(side*.045,1.43,-.221),(.052,.031,.022),'black',12,6)
        if traveller:
            blob('Folded hood',(0,1.46,.13),(.23,.14,.18),'coat')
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
    if variant=='park-child':
        blob('Green hoodie hood',(0,1.43,.10),(.26,.17,.19),'coat',20,8)
        for side in (-1,1):tube('Hood drawstring',(side*.08,1.42,-.19),(side*.09,1.18,-.21),.009,'cream',None,8)
    if variant=='mammoth-child':
        for side in (-1,1):tube('Teal backpack strap',(side*.20,1.42,-.18),(side*.22,.84,-.19),.035,'strap',None,10)
        blob('School backpack',(0,1.12,.27),(.25,.32,.11),'strap')
    if variant=='circus-child':
        blob('Cream shirt front',(0,1.20,-.192),(.115,.25,.024),'sleeve',16,8)
        for y in (.91,1.05,1.19):blob('Gold waistcoat button',(.02,y,-.229),(.018,.018,.012),'gold',9,4)
        for side in (-1,1):blob('Red bow tie',(side*.047,1.43,-.221),(.055,.034,.022),'ribbon',12,6)
    # Separate hips and lower legs with shoes, not single rectangular pillars.
    for side in (-1,1):
        suffix='L' if side<0 else 'R';a.joint('Leg'+suffix,(side*.145,.83,0),'Body')
        tube('Trouser upper leg',(side*.145,.82,0),(side*.16,.43,.015),.125,'trouser',.105,16)
        a.joint('Shin'+suffix,(side*.16,.43,.015),'Leg'+suffix)
        tube('Trouser lower leg',(side*.16,.44,.015),(side*.165,.15,.015),.108,'trouser',.085,16)
        blob('Rounded leather shoe',(side*.165,.105,-.075),(.115,.105,.23),'black',18,8)
        blob('Shoe stitched sole',(side*.165,.043,-.078),(.118,.038,.232),'sole',16,5)
    a.joint('Head',(0,1.56,0),'Body')
    head=(.245,.285,.215) if child else (.215,.257,.203)
    blob('Faceted expressive face',(0,1.74,-.015),head,'skin',24,12)
    blob('Soft jaw',(0,1.60,-.045),(.17,.14,.155),'skin',20,10)
    for side in (-1,1):
        blob('Cheek',(side*.135,1.68,-.158),(.073,.064,.027),'skin',16,8)
        blob('Warm cheek tint',(side*.154,1.67,-.186),(.035,.025,.009),'blush',12,6)
        blob('Ear',(side*(.244 if child else .213),1.73,.005),(.045,.078,.045),'skin',16,7)
        blob('Inner ear',(side*(.272 if child else .241),1.73,-.009),(.012,.042,.022),'blush',12,6)
        x=side*.088
        eye_scale=1.04 if child else .72
        blob('Upper eyelid',(x,1.805,-.191),(.072*eye_scale,.080*eye_scale,.028),'skin',18,8)
        blob('Eye white',(x,1.79,-.213),(.063*eye_scale,.075*eye_scale,.019),'white',20,10)
        blob('Brown iris',(x,1.793,-.231),((.043 if variant else .034)*eye_scale,(.052 if variant else .047)*eye_scale,.009),'iris',16,8)
        blob('Dark pupil',(x,1.793,-.240),((.024 if variant else .018)*eye_scale,(.036 if variant else .031)*eye_scale,.006),'black',14,8)
        blob('Eye catchlight',(x-.008,1.808,-.246),(.009*eye_scale,.012*eye_scale,.004),'white',9,5)
        tube('Expressive brow',(x-side*.054,1.883,-.195),(x+side*.045,1.873,-.189),.021,'fur' if santa or grandmother else 'hair',.015,10)
    blob('Nose bridge',(0,1.745,-.202),(.042,.068,.045),'skin',16,8)
    blob('Rounded nose',(0,1.708,-.247),(.057,.045,.052),'skin',18,9)
    if variant:
        previous=None
        for i in range(9):
            x=-.065+i*.01625;y=1.626+.022*(abs(x)/.065)**1.5
            point=(x,y,-.235)
            if previous:tube('Continuous soft smile',previous,point,.0055,'lips',None,8)
            previous=point
        blob('Lower lip',(0,1.614,-.233),(.040,.008,.006),'blush',14,5)
    else:
        for i in range(7):
            x=-.067+i*.0223;y=1.626+.026*(abs(x)/.067)**1.5
            blob('Smile line',(x,y,-.207),(.016,.010,.009),'lips',8,4)
        blob('Lower lip',(0,1.614,-.209),(.042,.011,.011),'blush',12,5)
    if santa:
        for side in (-1,1):
            blob('White temple hair',(side*.18,1.77,.018),(.09,.20,.16),'fur',18,9)
            blob('Arched divided moustache',(side*.09,1.655,-.225),(.105,.044,.035),'fur',18,8)
            for i in range(4):
                blob('Layered beard side locks',(side*(.16-i*.025),1.55-i*.09,-.22-i*.05),(.085-i*.006,.13,.07),'fur',14,7)
        for i in range(8):
            y=1.56-i*.092;r=.245*(1-i/8)+.018
            z=-.255-min(i,4)*.060
            blob('Long sculpted beard',(0,y,z),(r,.145,.092),'fur',18,8)
            for side in (-1,1):
                blob('Overlapping beard facet',(side*r*.50,y-.035,z-.049),(.074*(1-i/10),.12,.055),'cream',12,6)
        tube('Soft red hat',(0,1.93,.01),(.09,2.18,.025),.24,'coat',.055,24)
        tube('Wide white hat brim',(0,1.91,.01),(0,2.005,.01),.255,'fur',.25,24)
        blob('Hat white pompon',(.10,2.18,.025),(.075,.075,.075),'fur',14,7)
    else:
        # Hair cap covers the rear cranium, leaving eyes and brows unobstructed.
        blob('Sculpted hair mass',(0,1.91,.043),(.251 if child else .225,.16,.205),'white' if grandmother else 'hair',22,10)
        for i in range(5):
            x=-.17+i*.075
            blob('Swept faceted fringe',(x,1.949-abs(x)*.25,-.12),(.075,.08,.08),'white' if grandmother else 'hair',12,6)
        if kind in ('girl','mother'):
            for side in (-1,1):
                blob('Side hair',(side*.20,1.70,.07),(.075,.20,.11),'hair',14,8)
                if kind=='girl':
                    for i in range(3):blob('Braided hair',(side*.23,1.53-i*.07,.04),(.047,.06,.045),'hair',12,6)
                    tube('Ribbon in braid',(side*.23,1.44,.04),(side*.23,1.47,.04),.055,'gold',None,10)
        if variant=='park-child':
            for side in (-1,1):blob('Blonde side ponytail',(side*.27,1.68,.04),(.09,.16,.09),'hair',16,8)
            for side in (-1,1):blob('Pink hair bow',(-.26+side*.035,1.89,-.09),(.045,.033,.025),'ribbon',12,6)
        if variant=='mammoth-child':
            for side in (-1,1):
                cx=side*.09
                for j in range(24):
                    t=j*math.tau/24;u=(j+1)*math.tau/24
                    tube('Round navy glasses',(cx+.082*math.cos(t),1.79+.092*math.sin(t),-.255),(cx+.082*math.cos(u),1.79+.092*math.sin(u),-.255),.007,'strap',None,6)
            tube('Glasses bridge',(-.02,1.79,-.26),(.02,1.79,-.26),.007,'strap',None,6)
            for j in range(5):
                t=j*math.tau/5;blob('Yellow hair flower petal',(.19+.035*math.cos(t),1.96+.035*math.sin(t),-.13),(.027,.027,.014),'gold',10,5)
        if variant=='circus-child':
            for j in range(9):
                x=-.20+j*.05;blob('Orange curly fringe',(x,1.95+.025*math.sin(j),-.14),(.046,.060,.045),'hair',12,6)
            for side in (-1,1):
                for j in range(3):blob('Freckle',(side*(.12+j*.025),1.69-(j%2)*.018,-.206),(.005,.005,.003),'hair',6,3)
        if grandmother:
            blob('Silver hair bun',(0,1.94,.18),(.115,.12,.105),'white',18,8)
            for side in (-1,1):
                cx=side*.09
                for j in range(16):
                    t=j*math.tau/16;u=(j+1)*math.tau/16
                    tube('Thin glasses frame',(cx+.071*math.cos(t),1.79+.085*math.sin(t),-.242),(cx+.071*math.cos(u),1.79+.085*math.sin(u),-.242),.005,'gold',None,6)
            tube('Glasses bridge',(-.02,1.79,-.246),(.02,1.79,-.246),.005,'gold',None,6)
        if kind=='trainer':
            tube('Ringmaster broad hat brim',(0,1.98,.025),(0,2.025,.025),.28,'black',None,24)
            tube('Ringmaster felt top hat',(0,2.02,.025),(0,2.29,.025),.19,'black',.21,24)
            tube('Hat gold silk ribbon',(0,2.035,.025),(0,2.09,.025),.195,'gold',None,24)
        if traveller:
            a.joint('Cap',(0,1.985,.025),'Head')
            blob('Beige baseball cap crown',(0,1.985,.025),(.257,.14,.232),'cap',22,10)
            blob('Ochre curved cap brim',(0,1.975,-.235),(.25,.028,.20),'brim',22,6)
            tube('Cap top button',(0,2.105,.025),(0,2.13,.025),.025,'cap',None,10)
    if traveller:
        a.joint('Backpack',(0,1.14,.28),'Body')
        blob('Canvas backpack body',(0,1.11,.275),(.28,.35,.15),'pack',16,8)
        a.model.cube('Backpack outside pocket',(0,1.01,.421),(.34,.24,.055),'wood' if 'wood' in a.model.colors else 'fur_dark')
        blob('Backpack rounded flap',(0,1.37,.29),(.28,.10,.17),'pack',14,6)
        for side in (-1,1):
            tube('Shoulder backpack strap',(side*.21,1.43,.2),(side*.23,1.02,-.16),.034,'pack',None,10)
            tube('Backpack side seam',(side*.265,.89,.34),(side*.265,1.28,.34),.009,'fur_dark',None,8)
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
