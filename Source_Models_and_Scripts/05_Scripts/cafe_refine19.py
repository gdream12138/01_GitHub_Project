# 清理重复龙头 + 杯塔分层 + 纸杯材质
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


def cyl(name, cx, cy, z0, z1, r, m):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    bpy.ops.mesh.primitive_cylinder_add(vertices=22, radius=r, depth=(z1 - z0), location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


# 1. 删掉所有龙头，重建一个
for o in [o for o in bpy.data.objects if o.name.startswith("SM_Cafe_Faucet")]:
    bpy.data.objects.remove(o, do_unlink=True)
cyl("SM_Cafe_Faucet", 4.89, -4.19, 1.07, 1.33, 0.013, "M_Cafe_Metal")
box("SM_Cafe_FaucetArm", 4.877, 4.903, -4.19, -4.02, 1.315, 1.34, "M_Cafe_Metal")

# 2. 杯塔分层
for i in range(3):
    cyl(f"SM_Cafe_CupTower_{i+1}", 6.455, -3.925, 1.10 + i * 0.10, 1.20 + i * 0.10, 0.085, "M_Cafe_Wall")
cyl("SM_Cafe_CupTowerBase", 6.455, -3.925, 1.07, 1.10, 0.105, "M_Cafe_Metal")

# 3. 纸杯材质
for i in range(1, 4):
    o = bpy.data.objects.get(f"SM_Cafe_Cup_{i}")
    if o:
        o.data.materials.clear()
        o.data.materials.append(bpy.data.materials["M_Cafe_Wall"])

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 80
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


shoot("cafe_y_01_柜台近景", (5.95, -1.05, 1.58), (5.95, -2.70, 1.15), 30)
shoot("cafe_y_02_吧台区俯视", (7.85, -1.30, 2.58), (5.90, -4.05, 0.85), 22)
shoot("cafe_y_03_门口向内", (6.15, 3.60, 1.62), (6.05, -2.40, 1.30), 22)

for ob in tmps:
    bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
