"""Five original reusable low-poly tree assets. No external asset dependencies."""
import json
import tempfile
import math
import sys
from pathlib import Path

PROJECT=Path(__file__).resolve().parents[2]
ROOT=PROJECT/'SourceAssets'/'models'/'trees'
sys.path.insert(0,str(PROJECT/'.agents'/'skills'/'make-donetsk-object'/'scripts'))
from bbmodel import Model
from geometry import cylinder,ellipsoid

COLORS={"bark":(102,72,48),"bark_light":(142,110,72),"birch_white":(220,218,191),
        "birch_dark":(63,57,51),"oak_leaf":(68,111,46),"oak_light":(100,139,58),
        "maple_leaf":(91,141,54),"maple_light":(127,158,62),"birch_leaf":(121,160,63),
        "birch_light":(154,182,85),"pine_leaf":(45,99,69),"pine_light":(66,124,80),
        "spruce_leaf":(37,87,68),"spruce_light":(54,113,89)}


def make_tree(kind):
    m=Model(kind,COLORS)
    m.group('Trunk and branches')
    height={'oak':15,'maple':10,'birch':14,'pine':18,'spruce':16}[kind]
    radius={'oak':.48,'maple':.27,'birch':.19,'pine':.31,'spruce':.28}[kind]
    trunk_top=height*(.84 if kind in ('spruce','pine') else .71)
    cylinder(m,'Trunk',(0,0,0),(0,trunk_top,0),radius,'birch_white' if kind=='birch' else 'bark',8, radius*.28)
    if kind=='birch':
        for i in range(14):
            y=.5+i*.62
            cylinder(m,'Birch bark mark',(0.02,y,0.01),(.03,y+.12,.02),radius*(1-y/trunk_top*.6)+.008,'birch_dark',7)
    if kind in ('oak','maple','birch'):
        for i in range(7):
            a=i*2.4; y=height*(.32+i*.045)
            r=height*(.19 if kind!='birch' else .12)
            end=(math.cos(a)*r,y+height*.18,math.sin(a)*r)
            cylinder(m,'Branch',(0,y,0),end,radius*.48,'birch_white' if kind=='birch' else 'bark',5,.055)
        m.group('Faceted canopy')
        dims={'oak':(4.5,4.7,4.2),'maple':(3.2,3.2,3.0),'birch':(2.45,4.3,2.25)}[kind]
        ellipsoid(m,'Main crown',(0,height-dims[1],0),dims,kind+'_leaf',seed=42,rough=.12)
        for i in range(5):
            a=i*math.tau/5
            r=dims[0]*.63
            ellipsoid(m,'Crown lobe',(math.cos(a)*r,height-dims[1]*1.37,math.sin(a)*r),
                      (dims[0]*.59,dims[1]*.6,dims[2]*.59),kind+('_light' if i%2 else '_leaf'),seed=i+20,sides=7,rings=3,rough=.17)
    elif kind=='pine':
        m.group('High pine canopy')
        for i in range(6):
            a=i*2.4
            end=(math.cos(a)*2.5,11.3+(i%3)*1.5,math.sin(a)*2.5)
            cylinder(m,'Exposed pine branch',(0,8.5+i*.4,0),end,.12,'bark_light',5,.05)
            ellipsoid(m,'Pine crown',end,(2.3,2.15,2.05),'pine_light' if i%2 else 'pine_leaf',seed=i+7,sides=8,rings=3)
        ellipsoid(m,'Pine top',(0,15.8,0),(2.6,2.2,2.2),'pine_leaf',seed=66)
    else:
        m.group('Layered conifer canopy')
        for i in range(7):
            y=2.1+i*1.65
            r=3.5*(1-i*.115)
            cylinder(m,'Spruce tier',(0,y,0),(0,min(height,y+4.0),0),r,'spruce_leaf' if i%2 else 'spruce_light',9,.04)
        cylinder(m,'Spruce tip',(0,12.7,0),(0,height,0),.9,'spruce_leaf',7,0.01)
    return m


def build():
    gallery=Model('Tree library — 1 metre per unit',COLORS)
    catalog={'units':'metres','up_axis':'Y','pivot':[0,0,0],
             'license':'CC0-1.0; original generated geometry dedicated to the public domain', 'assets':[]}
    for kind in ('oak','maple','birch','pine','spruce'):
        model=make_tree(kind)
        path=ROOT/f'{kind}.bbmodel'
        data=model.save(path); model.export_obj(path.with_suffix('.obj'))
        gallery.instance(data,((len(catalog['assets'])-2)*16,0,0),name=kind)
        vertices=[v for e in data['elements'] for v in e['vertices'].values()]
        bounds=[[round(min(v[i] for v in vertices),3),round(max(v[i] for v in vertices),3)] for i in range(3)]
        triangles=sum(len(f['vertices'])-2 for e in data['elements'] for f in e['faces'].values())
        catalog['assets'].append({'id':kind,'type':'tree','species':kind,'dimensions_m':[round(b-a,3) for a,b in bounds],
            'bounds_m':bounds,'pivot':[0,0,0],'triangles':triangles,'source':'original procedural mesh',
            'files':{ext:f'{kind}.{ext}' for ext in ('bbmodel','obj','mtl')}})
        print(kind,bounds,triangles,'triangles')
    if (ROOT/'catalog.json').exists():
        existing = json.loads((ROOT/'catalog.json').read_text())
        entries = existing if isinstance(existing, list) else existing.get('assets', [])
        names = {entry['id'] for entry in catalog['assets']}
        catalog['assets'].extend(entry for entry in entries if entry['id'] not in names)
    (ROOT/'catalog.json').write_text(json.dumps(catalog,indent=2),encoding='utf-8')
    temporary=tempfile.TemporaryDirectory(prefix='tree-gallery-')
    gallery_obj=Path(temporary.name)/'trees.obj'
    gallery.export_obj(gallery_obj)
    from preview import render
    render(gallery_obj,PROJECT/'docs'/'previews'/'trees_preview.png',
           'OAK  /  MAPLE  /  BIRCH  /  PINE  /  SPRUCE  |  1 UNIT = 1 METRE',camera=(.25,.4,-1.7),size=(1700,680))

    temporary.cleanup()

if __name__=='__main__': build()
