# 右墙挂画 + 出交付图
import bpy, os, math
import numpy as np
import mathutils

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


# 右墙（内表面 x=8.05）两幅画
for i, (cy, artmat) in enumerate(((0.65, "M_Cafe_ArtB"), (1.75, "M_Cafe_ArtA"))):
    box(f"SM_Cafe_RWallFrame_{i+1}", 8.025, 8.045, cy - 0.30, cy + 0.30, 1.55, 2.25, "M_Cafe_ArtFrame")
    box(f"SM_Cafe_RWallArt_{i+1}", 8.012, 8.025, cy - 0.25, cy + 0.25, 1.60, 2.20, artmat)

# 右墙小壁灯
box("SM_Cafe_RWallLampArm", 7.86, 8.025, 1.20, 1.22, 2.05, 2.07, "M_Cafe_Frame")
bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.05, depth=0.12, location=(7.82, 1.21, 1.99))
sl = bpy.context.object
sl.name = "SM_Cafe_RWallLamp"
sl.data.materials.append(bpy.data.materials["M_Cafe_Lamp"])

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


shoot("cafe_s_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_s_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.30), 22)
shoot("cafe_s_03_进门斜看", (5.95, 2.55, 1.60), (8.0, -1.60, 1.35), 22)
shoot("cafe_s_04_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for ob in tmps:
    bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
