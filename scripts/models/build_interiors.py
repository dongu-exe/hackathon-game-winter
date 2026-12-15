"""A reusable walk-in park shop, in metres."""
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
 shop()
 (ROOT/'SourceAssets/models/interiors_catalog.json').write_text(json.dumps({'assets':CATALOG},ensure_ascii=False,indent=2))
 print('Reusable walk-in shop exported')
