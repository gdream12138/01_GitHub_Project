import bpy
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend")

for o in bpy.data.objects:
    if o.type != 'MESH':
        continue
    m = o.matrix_world
    p = [m @ Vector(c) for c in o.bound_box]
    x0, x1 = min(q.x for q in p), max(q.x for q in p)
    y0, y1 = min(q.y for q in p), max(q.y for q in p)
    z0, z1 = min(q.z for q in p), max(q.z for q in p)
    if 4.4 < (x0 + x1) / 2 < 7.3 and y0 < -3.5 and z0 > 0.95 and z1 < 1.9:
        mat = o.material_slots[0].material.name if o.material_slots and o.material_slots[0].material else "-"
        print(f"{o.name}\tx{x0:.2f}..{x1:.2f}\ty{y0:.2f}..{y1:.2f}\tz{z0:.2f}..{z1:.2f}\t{mat}")
