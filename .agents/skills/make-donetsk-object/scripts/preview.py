"""Orthographic shaded OBJ preview, useful for visual checks without an editor."""
import math
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np


def unit(v):
    n=math.sqrt(sum(x*x for x in v))
    return tuple(x/n for x in v) if n>1e-10 else (0,1,0)


def cross(a,b):
    return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])


def dot(a,b): return sum(x*y for x,y in zip(a,b))


def render(obj_path,out_path,title='',camera=(1,1.3,-1.7),size=(1600,1100),edges=False):
    obj_path=Path(obj_path)
    colors={}; material=None
    for line in obj_path.with_suffix('.mtl').read_text().splitlines():
        p=line.split()
        if p[:1]==['newmtl']: material=p[1]
        elif p[:1]==['Kd']: colors[material]=[float(x)*255 for x in p[1:4]]
    vertices=[]; faces=[]
    for line in obj_path.read_text().splitlines():
        p=line.split()
        if p[:1]==['v']: vertices.append(tuple(map(float,p[1:4])))
        elif p[:1]==['usemtl']: material=p[1]
        elif p[:1]==['f']: faces.append(([int(x.split('/')[0])-1 for x in p[1:]],material))
    forward=unit(tuple(-v for v in camera)); right=unit(cross((0,1,0),forward)); up=cross(forward,right)
    project=[(dot(v,right),dot(v,up),dot(v,forward)) for v in vertices]
    minx,maxx=min(v[0] for v in project),max(v[0] for v in project)
    miny,maxy=min(v[1] for v in project),max(v[1] for v in project)
    width,height=size
    scale=min((width-130)/(maxx-minx),(height-160)/(maxy-miny))
    midx,midy=(maxx+minx)/2,(maxy+miny)/2
    light=unit((-.6,1,-.4))
    pixels=np.empty((height,width,3),dtype=np.uint8); pixels[:]=(229,236,237)
    depth=np.full((height,width),np.inf,dtype=np.float32)
    for inds,mat in faces:
        points=[vertices[i] for i in inds]
        a=[points[1][j]-points[0][j] for j in range(3)]
        b=[points[2][j]-points[0][j] for j in range(3)]
        normal=unit(cross(a,b))
        if dot(normal,forward)>=-.00001: continue
        shade=.62+.38*max(0,dot(normal,light))
        rgb=tuple(max(0,min(255,round(c*shade))) for c in colors[mat])
        poly=[(width/2+(project[i][0]-midx)*scale,height/2+40-(project[i][1]-midy)*scale,project[i][2]) for i in inds]
        for j in range(1,len(poly)-1):
            a,b,c=poly[0],poly[j],poly[j+1]
            xmin=max(0,int(min(a[0],b[0],c[0]))); xmax=min(width-1,int(max(a[0],b[0],c[0]))+1)
            ymin=max(0,int(min(a[1],b[1],c[1]))); ymax=min(height-1,int(max(a[1],b[1],c[1]))+1)
            denominator=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
            if abs(denominator)<1e-8 or xmin>xmax or ymin>ymax: continue
            yy,xx=np.mgrid[ymin:ymax+1,xmin:xmax+1]
            wa=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/denominator
            wb=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/denominator
            wc=1-wa-wb
            z=wa*a[2]+wb*b[2]+wc*c[2]
            region=depth[ymin:ymax+1,xmin:xmax+1]
            mask=(wa>=-1e-6)&(wb>=-1e-6)&(wc>=-1e-6)&(z<region)
            region[mask]=z[mask]
            pixels[ymin:ymax+1,xmin:xmax+1][mask]=rgb
    im=Image.fromarray(pixels); draw=ImageDraw.Draw(im)
    draw.text((40,26),title,fill=(32,49,56))
    im.save(out_path)
    return im


if __name__=='__main__':
    import sys
    render(sys.argv[1],sys.argv[2],title=sys.argv[3] if len(sys.argv)>3 else '')
