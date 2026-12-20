import bpy
bpy.ops.wm.open_mainfile(filepath=r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend")
for n in ["SM_Fridge_Body","SM_Fridge_Glass","SM_Fridge_Mullion","SM_DoorFrame","SM_Wall_Front","SM_LightPanel_01"]:
    o = bpy.data.objects.get(n)
    if o is None:
        print("MISS", n); continue
    ws = [o.matrix_world @ v.co for v in o.data.vertices]
    xs=[p.x for p in ws]; ys=[p.y for p in ws]; zs=[p.z for p in ws]
    print(n, "X %.2f..%.2f  Y %.2f..%.2f  Z %.2f..%.2f" % (min(xs),max(xs),min(ys),max(ys),min(zs),max(zs)))
