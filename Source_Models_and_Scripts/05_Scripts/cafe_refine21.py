# 收尾：把手改竖向/浅色、桌面花瓶比例
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

CW0, CW1 = 4.40, 7.20
FRONT_Y1 = -2.30
BACK_Y1 = -3.85
TOP_FRONT = 1.06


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


def cyl(name, cx, cy, z0, z1, r, m):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0), location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


def sph(name, c, r, m):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=r, location=c)
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    bpy.ops.object.shade_smooth()
    return ob


# ---- 前柜台竖向把手 ----
for i in range(4):
    base = CW0 + i * 0.70
    hx = base + 0.60
    box(f"SM_Cafe_FrontHandle_{i+1}", hx - 0.008, hx + 0.008, FRONT_Y1 + 0.002, FRONT_Y1 + 0.018, 0.70, 0.86, "M_Cafe_Stone")

# ---- 后柜台竖向把手 ----
for i in range(4):
    base = CW0 + i * 0.70
    hx = base + 0.60
    box(f"SM_Cafe_BackHandle_{i+1}", hx - 0.008, hx + 0.008, BACK_Y1 + 0.002, BACK_Y1 + 0.018, 0.70, 0.86, "M_Cafe_Stone")

# ---- 桌面花瓶重做 ----
for tag, tx in (("A", 5.05), ("B", 7.05)):
    ty = 1.45
    cyl(f"SM_Cafe_Vase_{tag}", tx - 0.155, ty + 0.09, 0.76, 0.88, 0.021, "M_Cafe_Stone")
    for k, (ox, oy, h) in enumerate(((-0.02, 0.01, 0.13), (0.015, -0.012, 0.11), (0.0, 0.02, 0.09))):
        cyl(f"SM_Cafe_Stem_{tag}{k+1}", tx - 0.155 + ox, ty + 0.09 + oy, 0.86, 0.86 + h, 0.003, "M_Cafe_Leaf")
    sph(f"SM_Cafe_VaseFlower_{tag}", (tx - 0.165, ty + 0.10, 0.99), 0.030, "M_Cafe_Leaf")
    sph(f"SM_Cafe_VaseFlower2_{tag}", (tx - 0.135, ty + 0.075, 0.965), 0.026, "M_Cafe_Leaf")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 88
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


shoot("cafe_final_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_final_02_门口向内", (6.15, 3.60, 1.62), (6.05, -2.60, 1.30), 22)
shoot("cafe_final_03_吧台区俯视", (7.85, -1.20, 2.60), (5.85, -4.30, 0.85), 20)
shoot("cafe_final_04_柜台近景", (5.95, -1.10, 1.58), (5.95, -2.85, 1.15), 30)
shoot("cafe_final_05_座位区", (5.35, -0.50, 1.55), (6.85, 2.75, 1.10), 26)

for ob in tmps:
    bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")


