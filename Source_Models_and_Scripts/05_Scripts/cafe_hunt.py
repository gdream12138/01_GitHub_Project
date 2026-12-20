import bpy
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend")

def bounds(ob):
    m = ob.matrix_world
    pts = [m @ Vector(c) for c in ob.bound_box]
    return (min(p.x for p in pts), max(p.x for p in pts),
            min(p.y for p in pts), max(p.y for p in pts),
            min(p.z for p in pts), max(p.z for p in pts))

print("=== 疑似悬空板：z 中心 1.7~2.4 且 x 6.0~8.1 ===")
for o in bpy.data.objects:
    if o.type != 'MESH':
        continue
    b = bounds(o)
    cz = (b[4] + b[5]) / 2
    if 1.7 < cz < 2.45 and 6.0 < (b[0] + b[1]) / 2 < 8.1:
        print(f"{o.name:34s} x={b[0]:.2f}..{b[1]:.2f} y={b[2]:.2f}..{b[3]:.2f} z={b[4]:.2f}..{b[5]:.2f}")
