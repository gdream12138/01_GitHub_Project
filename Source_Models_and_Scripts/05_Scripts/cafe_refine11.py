# 咖啡店第十一轮：前台布局消除重叠 + 架子托架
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


# 前台布局：点单屏 4.72 | 杯架 5.10-5.42 | 收银 5.60-5.94 | 点心柜 6.02-6.40 | 咖啡机 6.56-7.55
box("SM_Cafe_CupHolder", 5.10, 5.42, -1.98, -1.72, 1.06, 1.30, "M_Cafe_Metal")
box("SM_Cafe_Register", 5.60, 5.94, -1.98, -1.72, 1.06, 1.24, "M_Cafe_Frame")
box("SM_Cafe_RegisterScreen", 5.63, 5.91, -1.73, -1.71, 1.12, 1.21, "M_Cafe_ScreenUI")

# 点心柜挪到 6.02..6.40
for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_Pastry",))]:
    o = bpy.data.objects.get(n)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)
box("SM_Cafe_PastryCase", 6.02, 6.40, -2.00, -1.70, 1.06, 1.30, "M_Cafe_WinGlass")
box("SM_Cafe_PastryCaseBase", 6.02, 6.40, -2.00, -1.70, 1.06, 1.09, "M_Cafe_Wood")
box("SM_Cafe_PastryCaseShelf", 6.02, 6.40, -2.00, -1.70, 1.18, 1.20, "M_Cafe_Wall")
for i in range(3):
    box(f"SM_Cafe_Pastry_{i+1}", 6.06 + i * 0.11, 6.15 + i * 0.11, -1.92, -1.80, 1.09, 1.16, "M_Cafe_ArtB")

# 置物架托架
for i, z in enumerate((1.86, 2.22)):
    for j, x in enumerate((6.50, 7.62)):
        box(f"SM_Cafe_ShelfBracket_{i+1}_{j+1}", x - 0.015, x + 0.015, -2.845, -2.685, z - 0.10, z, "M_Cafe_Frame")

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


shoot("cafe_q_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_q_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.30), 22)
shoot("cafe_q_03_柜台正面", (6.00, 0.20, 1.62), (6.00, -2.20, 1.28), 26)
shoot("cafe_q_04_柜台斜看", (7.60, -0.50, 1.62), (5.00, -2.45, 1.05), 30)
shoot("cafe_q_05_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
