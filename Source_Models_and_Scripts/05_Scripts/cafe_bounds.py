import bpy
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend")

def bb(o):
    m = o.matrix_world
    p = [m @ Vector(c) for c in o.bound_box]
    return (min(q.x for q in p), max(q.x for q in p), min(q.y for q in p), max(q.y for q in p),
            min(q.z for q in p), max(q.z for q in p))

for o in sorted(bpy.data.objects, key=lambda x: x.name):
    if o.type != 'MESH' and o.type != 'LIGHT':
        continue
    b = bb(o)
    print(f"{o.name}\t{o.type}\tx{b[0]:.2f}..{b[1]:.2f}\ty{b[2]:.2f}..{b[3]:.2f}\tz{b[4]:.2f}..{b[5]:.2f}")
