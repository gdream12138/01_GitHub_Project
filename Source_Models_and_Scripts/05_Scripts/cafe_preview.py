# 咖啡店：临时街景背景 + 椅背收窄，出终稿预览（临时物体渲染后删除）
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def box(name, x0, x1, y0, y1, z0, z1, m):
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


# 椅背略收窄（围绕原点缩放）
for o in bpy.data.objects:
    if o.name.startswith("SM_Cafe_ChairBack"):
        o.scale = (0.80, 1.0, 0.82)

# 临时街景
tmps = []
tmps.append(box("BG_Temp_Ground", -10, 20, 3.15, 22, -0.05, 0.0, "M_Block_Wall"))
tmps.append(box("BG_Temp_OppositeWall", -10, 20, 13.0, 13.4, 0.0, 7.5, "M_Block_Wall"))
tmps.append(box("BG_Temp_SideWallL", -10.2, -9.9, 3.15, 13.4, 0.0, 7.5, "M_Block_Wall"))
tmps.append(box("BG_Temp_SideWallR", 19.9, 20.2, 3.15, 13.4, 0.0, 7.5, "M_Block_Wall"))

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved-with-temp")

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


shoot("cafe_g_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_g_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_g_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_g_04_座位区", (5.30, -0.90, 1.55), (6.60, 2.60, 1.15), 26)

# 清理临时物体，恢复干净工程文件
for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("cleaned", bpy.data.objects.get("BG_Temp_Ground"))
print("DONE")
