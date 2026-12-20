# 清理残留横贯置物架
import bpy
BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
bpy.ops.wm.open_mainfile(filepath=BLEND)

kill = []
for o in bpy.data.objects:
    n = o.name
    if n in ("SM_Cafe_Shelf_1", "SM_Cafe_Shelf_2", "SM_Cafe_ShelfLip_1", "SM_Cafe_ShelfLip_2",
             "SM_Cafe_ShelfLightStrip"):
        kill.append(n)
for n in kill:
    o = bpy.data.objects.get(n)
    bpy.data.objects.remove(o, do_unlink=True)
print("removed", kill)

# 报告仍在吧台区高处的横长物件
from mathutils import Vector
for o in bpy.data.objects:
    if o.type != 'MESH' or not o.name.startswith("SM_Cafe_"):
        continue
    m = o.matrix_world
    pts = [m @ Vector(c) for c in o.bound_box]
    x0 = min(p.x for p in pts); x1 = max(p.x for p in pts)
    z0 = min(p.z for p in pts); z1 = max(p.z for p in pts)
    if z0 > 1.7 and (x1 - x0) > 0.9:
        print("WIDE-HIGH:", o.name, round(x0, 2), round(x1, 2), round(z0, 2), round(z1, 2))

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")
