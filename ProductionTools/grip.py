"""Run from the project root with Blender 4.5 -b -P ProductionTools/grip.py.
The Mixamo source has one shared chain for all four fingers. Rebuild just
the distal region around the measured stock and fore-end cross sections.
Coordinates in mm, right/up/forward from each wrist, Unity handedness.
"""
import bpy, bmesh, math, struct
from mathutils import Vector as V
from pathlib import Path
from mathutils.bvhtree import BVHTree
import numpy as np
from math import sin, cos, tau

def surface(rows):
    rings=[]
    for row in rows:
        rings.append([bm.verts.new(p) for p in row])
    for a,b in zip(rings,rings[1:]):
        for i in range(len(a)):
            bm.faces.new((a[i-1],a[i],b[i],b[i-1]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])

def finger(points, radius):
    # Parallel transport the cross section along the phalanges.
    rows=[]
    pts=[V(p[:3]) for p in points]
    for i,(p,data) in enumerate(zip(pts,points)):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        x=t.orthogonal().normalized() if not i else (x-t*x.dot(t)).normalized()
        y=t.cross(x)
        r=radius*data[3]
        rows.append([p+(x*cos(a)+y*sin(a))*r for a in angles])
    surface(rows)

angles=[i*tau/12 for i in range(12)]
def palm(sections):
    def power(x):return math.copysign(abs(x)**.82,x)
    surface([[(x+rx*power(cos(a)),y+ry*power(sin(a)),z+tilt*sin(a)) for a in angles]
             for x,y,z,rx,ry,tilt in sections])

def trigger(w):
    # Heel, thenar eminence, and knuckle arch on the outside of the stock.
    palm([(0,0,-31,9,10,0),(0,0,-21,26,24,0),(0,0,-5,34,32,0),
          (-3,3,16,32,37,3),(-8,6,41,25,44,7),(-9,5,65,20,44,10),
          (-10,4,80,16,41,11),(-11,6,86,10,34,10)])
    # Three lower fingers return around the leading edge of the grip.
    for i in range(3):
        y=14-21*i
        z=[109,114,122][w]-i*6
        if w==2:z-=i*3
        finger([(-8,y,67-i*5,1.14),(-11,y,83-i*5,1.09),
                (-16,y,z-12,.91),(-21,y,z,1),(-34,y-1,z+6,.87),
                (-50,y-1,z+7,.89),(-61,y,z+5,.93),(-72,y+2,z,.82),
                (-78+i*3,y+4,z-8,.73),(-80+i*3,y+5,z-12,.4)],10.6-i*.48)
    # Index rests alongside the guard, with its tip curved towards the trigger.
    index=[
        [(-14,40,112,1),(-17,39,130,.97),(-19,35,147,.89),(-25,32,164,.91),(-38,31,177,.78),(-48,32,181,.46)],
        [(-13,44,111,1),(-15,47,124,.97),(-19,46,139,.89),(-26,44,156,.91),(-36,43,168,.78),(-46,43,171,.46)],
        [(-12,51,104,1),(-16,64,117,.99),(-20,73,131,.9),(-29,78,142,.92),(-40,79,150,.78),(-49,79,151,.46)]
    ]
    finger([(-9,36,68,1.17),(-11,39,88,1.1)]+index[w],10.9)
    finger([(-2,13,6,1.46),(-6,32,24,1.3),(-9,49,42,1.13),
            (-13,62,55,1),(-19,70,70,.95),(-22,73,84,.87),
            (-23,72,94,.76),(-23,71,99,.38)],13)
def support(w):
    # Palm under the fore-end. The thumb opposes the fingers along the left rail.
    palm([(0,0,-29,9,10,0),(0,0,-18,25,24,0),(0,0,0,32,30,0),
          (8,6,22,37,28,0),(26,12,42,44,23,1),(42,16,61,46,19,0),
          (50,17,80,42,17,0),(50,18,97,36,14,0),(47,20,108,23,10,0)])
    for i in range(4):
        z=103-i*22
        x=94-(4 if w==1 else 0)-max(0,i-2)
        h=[85,91,85,73][i]
        finger([(48,17,z-5,1.08),(65,18,z-2,1),(x-12,21,z,.98),
                (x-3,29,z+1,1),(x,43,z+1,.87),(x,57,z,.96),
                (x-1,h-11,z-2,.83),(x-4,h-3,z-5,.77),(x-7,h,z-6,.43)],10.6-i*.48)
    finger([(-4,9,12,1.42),(-6,23,28,1.28),(-5,38,38,1.12),
            (-5,58,45,1),(-5,74,58,.94),(-4,82,74,.87),
            (-2,84,85,.74),(0,84,90,.4)],13)

out=Path('Temp/Grips')
out.mkdir(parents=True,exist_ok=True)
for w in range(3):
    for side,build in enumerate([trigger,support]):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bm=bmesh.new()
        build(w)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        mesh=bpy.data.meshes.new('Grip')
        bm.to_mesh(mesh);bm.free()
        ob=bpy.data.objects.new('Grip',mesh)
        bpy.context.collection.objects.link(ob)
        bpy.context.view_layer.objects.active=ob
        ob.select_set(True)
        # Weld the web spaces and remove internal faces before simplifying.
        mesh.remesh_voxel_size=2.1
        bpy.ops.object.voxel_remesh()
        for kind in ['SMOOTH','DECIMATE']:
            mod=ob.modifiers.new(kind,kind)
            if kind=='SMOOTH':mod.iterations=4;mod.factor=.67
            else:mod.ratio=min(1,1550/len(ob.data.polygons))
            bpy.ops.object.modifier_apply(modifier=mod.name)
        mesh=ob.data
        mesh.calc_loop_triangles()
        # Fit the pads against the actual imported triangles, including their
        # asymmetric pivots. Use majority parity for the multi-part props.
        data=np.loadtxt(f"Temp/g{w}.txt")[:,[2,1,0]]
        stock=BVHTree.FromPolygons(data.tolist(),np.arange(len(data)).reshape(-1,3).tolist(),all_triangles=True)
        offsets=[((38,49,-411),(-66,70,-42)),((43,45,-430),(-55,77,-40)),((8,42,-376),(-95,148,-31))]
        offset=V(offsets[w][side])
        def inside(point):
            votes=0
            for r in (V((1,.12,.15)),V((-1,.16,.04)),V((.1,-1,.1))):
                q=point
                for k in range(40):
                    hit=stock.ray_cast(q,r)[0]
                    if hit is None:break
                    q=hit+r*.02
                votes+=k%2
            return votes>=2

        for actor,size in enumerate([1,1,1.24,.89]):
            fit=mesh.copy()
            for v in fit.vertices:
                p=v.co
                u=max(0,min(1,p.z/65))
                heel=1-u*u*(3-2*u)
                p.x*=1+(size-1)*heel
                p.y*=1+(size-1)*heel
                for k in range(4):
                    point=p+offset
                    near,_,_,d=stock.find_nearest(point)
                    if d>20 or not inside(point):break
                    p+=(near-point).normalized()*(d+.7)
            fit.update()
            fit.calc_loop_triangles()
            tree=BVHTree.FromPolygons([v.co for v in fit.vertices],[t.vertices for t in fit.loop_triangles],all_triangles=True)
            def shade(v):
                # Bake short-range occlusion between fingers, thumb and stock.
                n=v.normal
                x=n.orthogonal().normalized()
                y=n.cross(x)
                p=v.co+n*.3
                value=0
                for a in angles:
                    r=n*.54+x*cos(a)+y*sin(a)
                    hit=tree.ray_cast(p,r,23)[3]
                    gun=stock.ray_cast(p+offset,r,16)[3]
                    value+=max(1-hit/23 if hit else 0,1-gun/16 if gun else 0)
                # Short ink strokes in the two flexion creases.
                x,y,z=v.co
                if side:
                    ridge=min(abs(y-38),abs(y-60))
                    seam=max(0,min(1,(x-80)/9))*max(0,1-ridge/4.5)
                else:
                    ridge=min(abs(z-94),abs(z-119))
                    seam=max(0,min(1,(x+19)/12))*max(0,1-ridge/4.5) if y<49 else 0
                # Tapered knuckle folds, with quieter values near the heel.
                if side:
                    crease=max(0,1-abs(y+1-.14*(x-36))/5)*max(0,1-abs(z-67)/23) if x>35 else 0
                else:
                    crease=max(0,1-abs(y-21+.075*z)/5)*max(0,1-abs(z-59)/28) if x>5 else 0
                return min(1,value/9+.34*seam+.27*crease)
            with open(out/f'{actor}{w}{side}.bin','wb') as f:
                f.write(struct.pack('<ii',len(fit.vertices),len(fit.loop_triangles)))
                for v in fit.vertices:f.write(struct.pack('<7f',*v.co,*v.normal,shade(v)))
                for t in fit.loop_triangles:f.write(struct.pack('<3i',*t.vertices))
