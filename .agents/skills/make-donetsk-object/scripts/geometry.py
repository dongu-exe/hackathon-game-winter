"""Faceted geometry in metres; all faces have outward winding."""
import math
import random


def cylinder(model, name, start, end, radius, color, sides=7, top_radius=None):
    direction = [end[i]-start[i] for i in range(3)]
    length = math.sqrt(sum(x*x for x in direction))
    w = [v/length for v in direction]
    axis = [1,0,0] if abs(w[0]) < 0.9 else [0,0,1]
    u = [w[1]*axis[2]-w[2]*axis[1], w[2]*axis[0]-w[0]*axis[2], w[0]*axis[1]-w[1]*axis[0]]
    n = math.sqrt(sum(v*v for v in u)); u = [v/n for v in u]
    v = [w[1]*u[2]-w[2]*u[1], w[2]*u[0]-w[0]*u[2], w[0]*u[1]-w[1]*u[0]]
    verts=[]
    for center, r in ((start,radius),(end, radius if top_radius is None else top_radius)):
        for i in range(sides):
            a=i*math.tau/sides
            verts.append([center[j]+r*(u[j]*math.cos(a)+v[j]*math.sin(a)) for j in range(3)])
    faces=[list(reversed(range(sides))),list(range(sides,2*sides))]
    for i in range(sides):
        j=(i+1)%sides
        faces.append([i,j,j+sides,i+sides])
    return model.mesh(name,verts,faces,color)


def ellipsoid(model, name, center, radii, color, seed=0, sides=9, rings=4, rough=0.1):
    rng=random.Random(seed)
    verts=[(center[0],center[1]+radii[1],center[2])]
    for ring in range(1,rings+1):
        phi=math.pi*ring/(rings+1)
        for i in range(sides):
            a=math.tau*(i+(ring%2)*0.3)/sides
            d=1+rng.uniform(-rough,rough)
            verts.append((center[0]+math.sin(phi)*math.cos(a)*radii[0]*d,
                          center[1]+math.cos(phi)*radii[1]*d,
                          center[2]+math.sin(phi)*math.sin(a)*radii[2]*d))
    bottom=len(verts); verts.append((center[0],center[1]-radii[1],center[2]))
    faces=[]
    for i in range(sides):
        j=(i+1)%sides
        faces.append([0,1+j,1+i])
        for ring in range(rings-1):
            a=1+ring*sides+i; b=1+ring*sides+j
            faces.extend([[a,b,a+sides],[b,b+sides,a+sides]])
        faces.append([bottom,1+(rings-1)*sides+i,1+(rings-1)*sides+j])
    return model.mesh(name,verts,faces,color)


def disc(model,name,center,rx,rz,color,sides=48):
    verts=[center]+[(center[0]+rx*math.cos(i*math.tau/sides),center[1],center[2]+rz*math.sin(i*math.tau/sides)) for i in range(sides)]
    return model.mesh(name,verts,[[0,1+(i+1)%sides,1+i] for i in range(sides)],color)


def ribbon(model,name,points,width,color,y=0.06):
    verts=[]
    for i,(x,z) in enumerate(points):
        before=points[max(0,i-1)]; after=points[min(len(points)-1,i+1)]
        dx,dz=after[0]-before[0],after[1]-before[1]
        n=math.hypot(dx,dz)
        verts.extend([(x-dz/n*width/2,y,z+dx/n*width/2),(x+dz/n*width/2,y,z-dx/n*width/2)])
    return model.mesh(name,verts,[[2*i,2*i+2,2*i+3,2*i+1] for i in range(len(points)-1)],color)
