import bpy
from mathutils import Vector

names = ["SM_FridgeDoor_L1", "SM_FridgeDoor_L2", "SM_FridgeDoor_R1", "SM_FridgeDoor_R2",
         "SM_FridgeTrack_Up", "SM_FridgeTrack_Down"]
for n in names:
    ob = bpy.data.objects.get(n)
    if ob is None:
        print("MISS %s" % n)
        continue
    ws = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    mn = Vector((min(v.x for v in ws), min(v.y for v in ws), min(v.z for v in ws)))
    mx = Vector((max(v.x for v in ws), max(v.y for v in ws), max(v.z for v in ws)))
    print("%-24s x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f" % (n, mn.x, mx.x, mn.y, mx.y, mn.z, mx.z))
    for c in ob.children:
        if c.type == 'MESH':
            cs = [c.matrix_world @ Vector(bb) for bb in c.bound_box]
            print("   child %-26s x %.3f..%.3f y %.3f..%.3f" % (
                c.name, min(v.x for v in cs), max(v.x for v in cs),
                min(v.y for v in cs), max(v.y for v in cs)))
print("total objects:", len(bpy.data.objects))
