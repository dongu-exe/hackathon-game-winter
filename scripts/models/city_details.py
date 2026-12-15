"""Recognisable architectural silhouettes for the compact Lenin Square scene."""
import math
from geometry import cylinder, ellipsoid


def civic_landmarks(model, text):
    model.group('Post office and theatre — articulated historic facades')
    model.cube('Three-storey post office wing', (105, 6.7, 15), (25, 13.4, 76), 'cp_palace')
    model.cube('Post office corner return', (111, 6.7, -25), (37, 13.4, 12), 'cp_palace')
    for y, h, depth in ((.6,1.2,.35),(4.5,.25,.35),(8.5,.24,.25),(12.8,.4,.55),(13.5,.3,.8)):
        model.cube('Post office horizontal stone band', (92.3, y, 15), (depth,h,76.8), 'cp_white')
    for floor in range(3):
        for z in range(-18,50,5):
            y = 2.4 + floor*4.05
            model.cube('Post office recessed glazing', (92.38,y,z), (.14,2.4,2.25), 'cp_glass')
            for side in (-1,1):
                model.cube('Post office stone jamb', (92.15,y,z+side*1.25), (.3,2.7,.16), 'cp_white')
            model.cube('Post office window sill', (92.05,y-1.3,z), (.55,.18,2.8), 'cp_frame')
            model.cube('Post office glazing mullion', (92.15,y,z), (.22,2.35,.065), 'cp_frame')
    for z in (-22,-2,23):
        model.cube('Post office entrance surround', (91.9,1.95,z), (.6,3.8,3.3), 'cp_frame')
        model.cube('Post office timber door', (91.55,1.8,z), (.13,3.5,2.5), 'cp_wood')
        model.cube('Post office door glass', (91.45,2.25,z), (.06,1.9,1.7), 'cp_glass')
    cylinder(model,'Post office clock rim',(92.0,10.6,-21),(91.7,10.6,-21),1.25,'cp_dark',32)
    cylinder(model,'Clock face',(91.65,10.6,-21),(91.6,10.6,-21),1.08,'cp_white',32)
    for i in range(12):
        a=i*math.tau/12
        model.cube('Clock hour marker',(91.55,10.6+math.cos(a)*.89,-21+math.sin(a)*.89),(.06,.12,.08),'cp_dark')
    cylinder(model,'Clock minute hand',(91.5,10.6,-21),(91.5,11.38,-21),.035,'cp_dark',5)
    cylinder(model,'Clock hour hand',(91.48,10.6,-21),(91.48,10.35,-20.47),.045,'cp_dark',5)
    text(model,'ГЛАВПОЧТАМТ',(91.45,14.4,15),.9,'cp_gold',90)
    model.cube('Drama theatre auditorium', (0,10.6,118),(65,21.2,27),'cp_palace')
    model.cube('Theatre dark recessed entrance', (0,6.6,104.35),(42,11.5,.3),'cp_wall')
    for step in range(6):
        model.cube('Theatre broad shallow entrance step',(0,.1+step*.16,100+step*.7),(47,.2,9-step*1.3),'cp_granite')
    for x in (-18,-10.8,-3.6,3.6,10.8,18):
        cylinder(model,'Column square plinth',(x,1.05,101),(x,1.45,101),1.05,'cp_white',4)
        cylinder(model,'Column moulded base',(x,1.45,101),(x,1.8,101),.95,'cp_white',24,.78)
        cylinder(model,'Six Corinthian column shafts',(x,1.8,101),(x,16.3,101),.72,'cp_frame',24,.58)
        for j in range(12):
            a=j*math.tau/12
            cylinder(model,'Column fluting shadow',(x+.66*math.cos(a),2.2,101+.66*math.sin(a)),(x+.54*math.cos(a),15.9,101+.54*math.sin(a)),.045,'cp_palace',4)
        cylinder(model,'Corinthian leafy capital',(x,16.3,101),(x,17.1,101),.7,'cp_white',12,1.08)
        for side in (-1,1):
            ellipsoid(model,'Capital volute',(x+side*.82,16.85,100.9),(.33,.32,.5),'cp_white',2,8,4,0)
        model.cube('Capital abacus',(x,17.2,101),(2.3,.24,2.2),'cp_white')
    for y,h,w in ((17.6,.6,43),(18.2,.45,44),(18.7,.35,45)):
        model.cube('Theatre entablature',(0,y,101),(w,h,6.7),'cp_white')
    vertices=[(-23,19,97.55),(23,19,97.55),(0,25.3,97.55),(-23,19,104.3),(23,19,104.3),(0,25.3,104.3)]
    model.mesh('Triangular theatre pediment',vertices,[[0,2,1],[3,4,5],[0,1,4,3],[0,3,5,2],[1,2,5,4]],'cp_frame')
    for side in (-1,1):
        cylinder(model,'Pediment sloping cornice',(side*23.4,19,97.25),(0,25.5,97.25),.22,'cp_white',8)
    for x in (-14,-7,0,7,14):
        model.cube('Theatre entrance door',(x,3.2,104),(3.1,4.7,.2),'cp_wood')
        model.cube('Theatre door glazing',(x,3.7,103.85),(2.35,3.2,.1),'cp_glass')
        cylinder(model,'Theatre entrance arch',(x,6.1,104),(x,6.1,103.7),1.65,'cp_white',24)
        model.cube('Upper theatre window',(x,11.5,104),(2.8,4,.2),'cp_glass')
    # Melpomene silhouette above the roof: flowing dress, head and theatrical mask.
    cylinder(model,'Melpomene draped robe',(0,25.35,101),(0,28.5,101),.7,'cp_white',12,.38)
    ellipsoid(model,'Melpomene head',(0,29,101),(.35,.47,.35),'cp_white',2,12,6,0)
    cylinder(model,'Melpomene raised arm',(-.4,28.1,101),(-1.3,29.4,101),.12,'cp_white',8)
    ellipsoid(model,'Melpomene theatre mask',(-1.35,29.65,101),(.25,.36,.15),'cp_gold',2,10,5,0)
    text(model,'ТЕАТР',(0,18,97.45),.65,'cp_gold')


def city_edges(model):
    model.group('Civic architecture — varied residential street edges')
    for i,(x,z) in enumerate(((-109,-105),(109,-105),(-109,95),(109,95))):
        height=15+i*2.1
        model.cube('Surrounding masonry building',(x,height/2,z),(33,height,30),'cp_palace' if i%2 else 'cp_wall')
        model.cube('Masonry ground-floor plinth',(x,.65,z),(33.5,1.3,30.5),'cp_granite')
        model.cube('Projecting street roof cornice',(x,height-.1,z),(34.2,.65,31.2),'cp_frame')
        model.cube('Recessed shallow roof',(x,height+.25,z),(32,.25,28),'cp_roof')
        for floor in range(int(height/3.5)):
            y=2.2+floor*3.4
            model.cube('Facade string course',(x,y-1.5,z-15.15),(33.5,.17,.3),'cp_frame')
            for dx in range(-13,15,4):
                model.cube('Recessed city window',(x+dx,y,z-15.05),(1.6,2,.15),'cp_glass')
                model.cube('Stone window sill',(x+dx,y-1.1,z-15.25),(2.05,.15,.55),'cp_frame')
                for side in (-1,1): model.cube('Window stone reveal',(x+dx+side*.91,y,z-15.2),(.14,2.2,.3),'cp_frame')
        for dx in (-9,0,9):
            model.cube('Street shopfront glazing',(x+dx,1.5,z-15.28),(3.8,2.7,.2),'cp_glass')
            model.cube('Shopfront canopy',(x+dx,3.1,z-15.8),(4.4,.15,1.5),'cp_wood')
        for dx in (-10,10):
            model.cube('Roof chimney',(x+dx,height+1.1,z+4),(1.4,2.2,1.8),'cp_granite')
