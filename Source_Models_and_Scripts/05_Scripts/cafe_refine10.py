# 置物架整体移到菜单板右侧（6.45..7.70）+ 重渲染
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def box(name, x0, x1, y0, y1, z0, z1, m):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name)
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
         (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    me.from_pydata(v, [], f)
    me.update()
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    if m:
        ob.data.materials.append(bpy.data.materials[m])
    return ob


# 清掉现有架子相关
for o in [o for o in bpy.data.objects if o.name.startswith(("SM_Cafe_Shelf_", "SM_Cafe_ShelfLip_",
                                                            "SM_Cafe_ShelfCup_", "SM_Cafe_ShelfLightStrip"))]:
    bpy.data.objects.remove(o, do_unlink=True)

# 菜单板右侧做两层置物架
for i, z in enumerate((1.86, 2.22)):
    box(f"SM_Cafe_Shelf_{i+1}", 6.45, 7.70, -2.845, -2.665, z, z + 0.035, "M_Cafe_ShelfWood")
    box(f"SM_Cafe_ShelfLip_{i+1}", 6.45, 7.70, -2.665, -2.645, z + 0.035, z + 0.07, "M_Cafe_ShelfWood")
    for k in range(3):
        cx = 6.60 + k * 0.38
        bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.036, depth=0.10, location=(cx, -2.76, z + 0.085))
        ob = bpy.context.object
        ob.name = f"SM_Cafe_ShelfCup_{i+1}_{k+1}"
        ob.data.materials.append(bpy.data.materials["M_Cafe_Wall"])
    bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.052, depth=0.15, location=(7.35, -2.76, z + 0.11))
    jar = bpy.context.object
    jar.name = f"SM_Cafe_ShelfJar_{i+1}"
    jar.data.materials.append(bpy.data.materials["M_Cafe_Hopper"])

box("SM_Cafe_ShelfLightStrip", 6.50, 7.65, -2.70, -2.68, 1.825, 1.84, "M_Cafe_Sign")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

ld = bpy.data.lights.new("LGT_Preview_Street", type='AREA')
ld.energy = 260
ld.size = 3.0
ld.color = (1.0, 0.93, 0.82)
lamp = bpy.data.objects.new("LGT_Preview_Street", ld)
sc.collection.objects.link(lamp)
lamp.location = (6.4, 7.6, 3.6)
lamp.rotation_euler = (math.radians(-58), 0, 0)
tmps = [lamp]
tmps.append(box("BG1", -10, 20, 3.15, 22, -0.05, 0.0, "M_Block_Wall"))
tmps.append(box("BG2", -10, 20, 13.0, 13.4, 0.0, 7.5, "M_Block_Wall"))


def shoot(name, loc, look, lens):
    cd = bpy.data.cameras.new("Tmp_" + name)
    cd.lens = lens
    cam = bpy.data.objects.new("Tmp_" + name, cd)
    sc.collection.objects.link(cam)
    cam.location = loc
    d = np.array(look) - np.array(loc)
    cam.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    print("rendered", name)


shoot("cafe_p_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_p_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.30), 22)
shoot("cafe_p_03_柜台正面", (6.00, 0.20, 1.62), (6.00, -2.20, 1.28), 26)
shoot("cafe_p_04_柜台斜看", (7.60, -0.50, 1.62), (5.00, -2.45, 1.05), 30)
shoot("cafe_p_05_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
