"""Four distinct Christmas apartments and a reusable walk-in shop, in metres."""
import json,sys,shutil,math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'.agents/skills/make-donetsk-object/scripts'))
from bbmodel import Model
from geometry import cylinder,ellipsoid
from build_campaign import text
BASE={'wall':(204,186,159),'trim':(222,212,191),'floor':(113,76,45),'wood':(91,53,31),'fabric':(99,51,43),'green':(36,80,54),'glass':(92,135,150),'metal':(51,58,62),'gold':(213,166,64),'red':(171,43,40),'white':(230,225,209),'light':(255,215,146),'bulb2':(112,202,223),'bulb3':(229,104,75),'bulb4':(169,145,224),'dark':(28,30,35),'paper':(211,200,179),'helmet':(218,170,41)}
CATALOG=[]
def export(m,folder,name):
 m.colors={name+'_'+k:v for k,v in m.colors.items()}
 p=ROOT/'SourceAssets/models'/folder;p.mkdir(parents=True,exist_ok=True)
 m.save(p/(name+'.bbmodel'));m.export_obj(p/(name+'.obj'))
 t=ROOT/'Assets/Art/Models'/folder;t.mkdir(parents=True,exist_ok=True)
 for e in ('obj','mtl'):shutil.copy2(p/(name+'.'+e),t/(name+'.'+e))
 CATALOG.append({'id':name,'folder':folder,'units':'metres','source':'Original generated geometry','license':'CC0-1.0','files':{e:name+'.'+e for e in ('bbmodel','obj','mtl')}})
def box(m,n,p,s,c):m.cube(n,p,s,c)
def table(m,x,z,w=1.5,d=.8,h=.5):
 box(m,'Table top',(x,h,z),(w,.09,d),'wood')
 for sx in (-1,1):
  for sz in (-1,1):box(m,'Table leg',(x+sx*(w/2-.09),h/2,z+sz*(d/2-.09)),(.08,h,.08),'wood')
def sofa(m,x,z,w=2.3,c='fabric',yaw=0):
 m.group('Upholstered sofa')
 for name,p,s in [('Seat',(x,.43,z),(w,.4,.9)),('Back',(x,.89,z+.38),(w,1.05,.2)),('Arm L',(x-w/2,.67,z),(.23,.72,.95)),('Arm R',(x+w/2,.67,z),(.23,.72,.95))]:box(m,name,p,s,c)
 for dx in (-w/4,w/4):box(m,'Sofa cushion',(x+dx,.68,z-.05),(w/2-.08,.15,.68),'trim')
def tree(m,x,z,kind):
 m.group('Decorated tree '+str(kind+1));cylinder(m,'Tree trunk',(x,.04,z),(x,.65,z),.11,'wood',8)
 if kind==0:
  for i in range(5):cylinder(m,'Dense classic crown',(x,.45+i*.36,z),(x,1.45+i*.36,z),.81-i*.13,'green',14,.035)
 elif kind==1:
  for i in range(9):
   y=.48+i*.22;r=.84-i*.075
   for j in range(6):
    a=j*math.tau/6+i*.4;cylinder(m,'Spruce drooping branch',(x,y+.25,z),(x+math.cos(a)*r,y,z+math.sin(a)*r),.15,'green',7,.025)
 elif kind==2:
  for i in range(6):
   y=.5+i*.32;cylinder(m,'Snow-white designer fir',(x,y,z),(x,y+.8,z),.85-i*.13,'trim',10,.02)
 else:
  for i in range(6):
   for j in range(7):
    a=j*math.tau/7+i*.25;y=.5+i*.32;r=.87-i*.13
    ellipsoid(m,'Blue fir bough',(x+math.cos(a)*r*.55,y,z+math.sin(a)*r*.55),(r*.48,.30,r*.48),'green',1,8,4,0)
 for i in range(52):
  y=.65+i/51*1.95;r=max(.08,.81*(1-y/3));a=i/51*math.tau*(3+kind*.3);p=(x+math.cos(a)*r,y,z+math.sin(a)*r)
  ellipsoid(m,'Garland bulb '+str(i),p,(.035,.035,.035),['light','bulb2','bulb3','bulb4'][kind],1,6,3,0)
  if i%4==0:
   q=(p[0],p[1]-.12,p[2]);c=['red','gold','bulb2','white'][kind]
   if kind==0:ellipsoid(m,'Red spherical bauble',q,(.09,.09,.09),c,1,8,4,0)
   elif kind==1:box(m,'Golden ribbon ornament',q,(.12,.15,.035),c)
   elif kind==2:ellipsoid(m,'Blue icicle',q,(.045,.16,.045),c,1,6,3,0)
   else:box(m,'Handmade white wooden snow ornament',q,(.12,.12,.06),c)
 if kind==0:
  pts=[(x,2.95,z)]
  for i in range(10):a=math.pi/2+i*math.pi/5;r=.19 if i%2==0 else .085;pts.append((x+math.cos(a)*r,2.95+math.sin(a)*r,z))
  m.mesh('Gold star topper',pts,[[0,i+1,(i+1)%10+1]for i in range(10)],'gold')
 elif kind==1:ellipsoid(m,'Silver finial topper',(x,2.91,z),(.055,.24,.055),'trim',1,10,5,0)
 elif kind==2:box(m,'Velvet bow topper',(x,2.93,z),(.32,.18,.1),'bulb2')
 else:ellipsoid(m,'Handmade angel topper',(x,2.97,z),(.12,.19,.06),'gold',1,8,4,0)
 for i in range(3):
  p=(x-.5+i*.42,.16,z-.65);box(m,'Gift box',p,(.36,.3,.3),['red','gold','bulb2','white'][kind]);box(m,'Gift ribbon',(p[0],.17,p[2]),(.055,.32,.32),'trim')
def apartment(index):
 colors=dict(BASE)
 colors.update([{'wall':(158,152,132),'fabric':(107,73,56),'floor':(102,68,42)}, {'wall':(220,207,181),'fabric':(40,84,86),'floor':(137,101,63)}, {'wall':(162,186,197),'fabric':(170,117,73),'floor':(165,141,111)}, {'wall':(150,129,161),'fabric':(55,88,121),'floor':(102,87,72)}][index])
 m=Model('Christmas apartment '+str(index+1),colors);w,d=[(8,7),(10,8),(11,8.5),(9,9)][index]
 m.group('Room shell, doorway and window reveals')
 box(m,'Wood floor',(0,-.08,0),(w,.16,d),'floor');box(m,'Plaster ceiling',(0,3.35,0),(w,.16,d),'trim')
 box(m,'Rear wall',(0,1.65,d/2),(w,3.3,.16),'wall');box(m,'Left wall',(-w/2,1.65,0),(.16,3.3,d),'wall');box(m,'Right wall',(w/2,1.65,0),(.16,3.3,d),'wall')
 # Front windows are genuine openings with transparent panes added in Unity.
 for x in (-w/2+1.1,w/2-1.1):box(m,'Front side pier',(x,1.65,-d/2),(2.2,3.3,.18),'wall')
 box(m,'Window sill',(0,.72,-d/2),(w-4.4,1.44,.2),'wall');box(m,'Window lintel',(0,3.02,-d/2),(w-4.4,.56,.2),'wall')
 for x in (-.9,0,.9):box(m,'Window mullion',(x,2.08,-d/2),(.07,1.85,.14),'trim')
 for z in (-d/2+.11,d/2-.11):box(m,'Skirting',(0,.10,z),(w,.15,.06),'trim')
 for x in (-w/2+.11,w/2-.11):box(m,'Skirting',(x,.10,0),(.06,.15,d),'trim')
 # Different floor patterns, wall details and furnishings.
 m.group('Individual apartment furnishings')
 if index==0:
  for i in range(14):box(m,'Worn timber floor seam',(-3.8+i*.55,.008,0),(.018,.012,d-.2),'wood')
  sofa(m,1.4,2.1,2.4);table(m,1.3,1,.95,.6,.48)
  for x in (-2.8,-1.7):box(m,'Bookcase upright',(x,1.2,2.9),(.10,2.4,.4),'wood')
  for y in (.2,.7,1.2,1.7,2.2):box(m,'Bookcase shelf',(-2.25,y,2.9),(1.2,.06,.42),'wood')
  for i in range(18):box(m,'Old book spine',(-2.7+(i%6)*.17,.44+(i//6)*.5,2.86),(.12,.38,.28),['red','green','paper'][i%3])
  box(m,'Woven rug',(0,.02,0),(3.9,.025,3.2),'fabric')
  for i in range(9):box(m,'Rug motif',(-1.6+i*.4,.04,0),(.12,.014,2.7),'trim')
  box(m,'Grandmother armchair',(-2,.45,.65),(.9,.6,1),'fabric');box(m,'Armchair back',(-2,.95,1.05),(.95,.9,.18),'fabric')
  cylinder(m,'Reading floor lamp stand',(-2.7,.1,.9),(-2.7,1.8,.9),.035,'metal',8);cylinder(m,'Linen lampshade',(-2.7,1.55,.9),(-2.7,1.98,.9),.32,'paper',12,.2)
 elif index==1:
  sofa(m,1.6,2.6,3.3);table(m,1.5,1.35,1.6,.8,.48)
  # Miner helmet on the COFFEE table, away from the festive dining table.
  ellipsoid(m,'Miner hard hat shell',(1.5,.65,1.35),(.24,.17,.20),'helmet',1,14,6,0)
  cylinder(m,'Miner helmet brim',(1.5,.535,1.35),(1.5,.56,1.35),.27,'helmet',14,.27)
  box(m,'Headlamp casing',(1.5,.66,1.14),(.12,.10,.08),'metal');box(m,'Headlamp lens',(1.5,.66,1.09),(.085,.075,.015),'light')
  table(m,-3,1.6,2,1.3,.8)
  for i in range(3):ellipsoid(m,'Festive plate',(-3.55+i*.55,.86,1.6),(.2,.025,.20),'white',1,10,3,0)
  for i in range(5):box(m,'Framed family photograph',(-3.4+i*1.4,2.25,3.88),(.7,.5,.08),'wood');box(m,'Photo mat',(-3.4+i*1.4,2.25,3.82),(.6,.4,.025),'paper')
 elif index==2:
  sofa(m,3,2.6,3);table(m,3,1.3,1.3,.7,.5)
  for x in (-4.2,-2.5):box(m,'Toy storage cabinet',(x,.6,2.9),(1.4,1.2,.7),'trim')
  for i in range(7):box(m,'Colourful building block',(-3.8+(i%4)*.35,.17,-1.8+(i//4)*.4),(.25,.3,.25),['red','gold','bulb2'][i%3])
  box(m,'Round play rug',(0,.018,.1),(5,.03,4),'fabric')
  for i in range(4):box(m,'Child drawing on wall',(-3+i*1.9,2.2,4.14),(1.1,.8,.035),'paper')
 else:
  sofa(m,-2.4,2.7,2.6);table(m,-2.3,1.5,1.2,.75,.55)
  box(m,'Modern television screen',(3.7,1.65,1),(.12,1.1,1.9),'dark');box(m,'Media unit',(3.5,.45,1),(.65,.8,2.5),'wood')
  for i in range(5):box(m,'Geometric acoustic wall panel',(-2.8+i*1.4,2.2,4.36),(.7,1,.10),'trim')
  cylinder(m,'Contemporary rug',(0,.015,0),(0,.035,0),2.3,'fabric',40)
  box(m,'Piano body',(-3.5,1,-1.7),(1.1,1.7,1.8),'wood')
  for i in range(14):box(m,'Piano ivory key',(-2.88,.96,-2.45+i*.11),(.22,.045,.10),'white')
 m.group('Child stool in every apartment')
 cylinder(m,'Stool seat',(0,.49,.5),(0,.57,.5),.30,'wood',12)
 for dx in (-.19,.19):
  for dz in (-.19,.19):box(m,'Stool leg',(dx,.25,.5+dz),(.065,.5,.065),'wood')
 tree(m,-w/2+1.35,-d/2+1.5,index)
 m.group('Different ceiling fixtures')
 if index==1:
  cylinder(m,'Chandelier stem',(0,2.7,0),(0,3.3,0),.035,'gold',8)
  for i in range(8):
   a=i*math.tau/8;x,z=math.cos(a)*.75,math.sin(a)*.75;cylinder(m,'Chandelier arm',(0,2.8,0),(x,2.7,z),.025,'gold',7);ellipsoid(m,'Chandelier crystal',(x,2.6,z),(.12,.22,.12),'light',1,10,5,0)
 elif index==0:box(m,'Old ceiling dome',(0,3.2,0),(.5,.12,.5),'paper')
 elif index==2:
  for x in (-2,2):cylinder(m,'Colourful pendant',(x,2.7,0),(x,3.24,0),.3,'bulb2',12,.13)
 else:
  for x in (-1,0,1):box(m,'Modern ceiling light strip',(x,3.2,0),(.08,.06,2.3),'light')
 export(m,'Apartments','apartment-'+str(index+1))
def shop():
 m=Model('Park shop with open doorway, display windows and complete interior',BASE)
 m.group('Shop shell and window openings')
 box(m,'Store floor',(0,.04,0),(10,.08,7),'floor');box(m,'Back wall',(0,1.6,3.5),(10,3.2,.18),'wall')
 for x in (-5,5):box(m,'Side wall',(x,1.6,0),(.18,3.2,7),'wall')
 box(m,'Roof',(0,3.3,0),(10.5,.22,7.5),'metal')
 box(m,'Front low plinth',(0,.36,-3.5),(10,.72,.18),'wood')
 # Doorway is open from floor to lintel: no hidden solid block across it.
 # Remove central segment of front plinth by keeping only two halves instead.
 m.elements.pop();m.outliner[-1]['children'].pop()
 for x in (-3,3):box(m,'Front sill',(x,.36,-3.5),(4,.72,.18),'wood')
 box(m,'Front lintel',(0,2.95,-3.5),(10,.5,.20),'wood')
 for x in (-5,-1,1,5):box(m,'Window and door post',(x,1.6,-3.5),(.12,3.2,.25),'wood')
 for x in (-3,3):
  box(m,'Window frame mullion',(x,1.8,-3.5),(.07,2.1,.13),'trim')
 m.group('Shop display shelves and goods')
 for z in (2.9,):
  for x in (-3,-1,1,3):
   for y in (.35,1,1.65,2.3):
    box(m,'Stock shelf',(x,y,z),(1.85,.07,.5),'wood')
    for i in range(5):box(m,'Packaged grocery item',(x-.7+i*.34,y+.2,z),(.23,.32,.30),['red','gold','green','paper','bulb2'][i])
 for x in (-4.4,4.4):
  for y in (.4,1.15,1.9):box(m,'Side display shelf',(x,y,.8),(.65,.06,2.5),'wood')
 box(m,'Checkout counter',(2.7,.55,-.25),(2.7,1.1,.85),'wood');box(m,'Checkout countertop',(2.7,1.14,-.25),(2.8,.1,.95),'trim')
 box(m,'Cash register',(2.7,1.38,-.2),(.48,.4,.45),'metal');box(m,'Register screen',(2.7,1.60,-.04),(.42,.28,.05),'dark')
 box(m,'Store welcome mat',(0,.10,-2.1),(1.8,.02,1.6),'fabric')
 text(m,'ПАРКОВАЯ ЛАВКА',(0,2.98,-3.64),.33,'gold')
 export(m,'Shops','park-shop')
if __name__=='__main__':
 for i in range(4):apartment(i)
 shop()
 (ROOT/'SourceAssets/models/interiors_catalog.json').write_text(json.dumps({'assets':CATALOG},ensure_ascii=False,indent=2))
 print('Four unique apartments and reusable walk-in shop exported')
