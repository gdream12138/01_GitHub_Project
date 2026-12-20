# 咖啡店第十轮：后操作台深色台面前探 + 置物架避开菜单板 + 柜体分缝
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def bounds(ob):
    m = ob.matrix_world
    pts = [m @ Vector(c) for c in ob.bound_box]
    return (min(p.x for p in pts), max(p.x for p in pts),
            min(p.y for p in pts), max(p.y for p in pts),
            min(p.z for p in pts), max(p.z for p in pts))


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


# ---------- 1. 后操作台台面前探加厚：1.06..1.15，向前伸到 -2.28 ----------
box("SM_Cafe_BackCounterTop", 4.42, 7.78, -2.88, -2.28, 1.06, 1.15, "M_Cafe_DarkTop")

# 台上设备抬到 1.15
for o in bpy.data.objects:
    if o.type != 'MESH':
        continue
    if o.name.startswith(("SM_Cafe_Grinder", "SM_Cafe_Cup_", "SM_Cafe_Sink", "SM_Cafe_Faucet", "SM_Cafe_CupTower")):
        b = bounds(o)
        o.location.z += (1.15 - b[4])
box("SM_Cafe_Sink", 4.55, 5.20, -2.80, -2.45, 1.115, 1.155, "M_Cafe_Metal")
box("SM_Cafe_SinkBowl", 4.62, 5.13, -2.75, -2.50, 1.105, 1.120, "M_Cafe_ScreenBody")

# ---------- 2. 置物架只放两侧，避开菜单板（菜单板 5.20..7.00） ----------
for i in range(1, 3):
    for suf in ("", "Lip", "Cup_", "Jar_"):
        for k in range(1, 7):
            o = bpy.data.objects.get(f"SM_Cafe_Shelf{suf}{i}{k}")
            if o:
                bpy.data.objects.remove(o, do_unlink=True)
        o = bpy.data.objects.get(f"SM_Cafe_Shelf{suf}{i}")
        if o:
            bpy.data.objects.remove(o, do_unlink=True)

for i, z in enumerate((2.02, 2.34)):
    for side, xa, xb in (("L", 4.55, 5.15), ("R", 7.05, 7.65)):
        box(f"SM_Cafe_Shelf_{side}{i+1}", xa, xb, -2.845, -2.665, z, z + 0.035, "M_Cafe_ShelfWood")
        box(f"SM_Cafe_ShelfLip_{side}{i+1}", xa, xb, -2.665, -2.645, z + 0.035, z + 0.07, "M_Cafe_ShelfWood")
        cyl_cx = (xa + xb) / 2
        bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.036, depth=0.10,
                                            location=(cyl_cx, -2.76, z + 0.085))
        ob = bpy.context.object
        ob.name = f"SM_Cafe_ShelfCup_{side}{i+1}"
        ob.data.materials.append(bpy.data.materials["M_Cafe_Wall"])

# 灯带改到菜单板两侧
box("SM_Cafe_ShelfLightStrip", 4.60, 5.10, -2.70, -2.68, 1.985, 2.0, "M_Cafe_Sign")
box("SM_Cafe_ShelfLightStrip_R", 7.10, 7.60, -2.70, -2.68, 1.985, 2.0, "M_Cafe_Sign")

# ---------- 3. 前台柜体竖分缝 ----------
for i in range(3):
    x = 5.20 + i * 0.85
    box(f"SM_Cafe_FrontCounterSeam_{i+1}", x, x + 0.008, -1.665, -1.660, 0.09, 1.00, "M_Cafe_Frame")

# ---------- 4. 咖啡机略右移，别贴墙 ----------
gb = [bounds(o) for o in bpy.data.objects if o.name.startswith(("SM_Cafe_Machine", "SM_Cafe_Steam", "SM_Cafe_DripBar", "SM_Cafe_CupWarmer", "SM_Cafe_WarmCup"))]
if gb:
    cur_x1 = max(b[1] for b in gb)
    dx = 7.55 - cur_x1
    for o in bpy.data.objects:
        if o.name.startswith(("SM_Cafe_Machine", "SM_Cafe_Steam", "SM_Cafe_DripBar", "SM_Cafe_CupWarmer", "SM_Cafe_WarmCup")):
            o.location.x += dx
    print("machine dx", round(dx, 3))

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ---------- 渲染 ----------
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


shoot("cafe_n_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_n_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.30), 22)
shoot("cafe_n_03_柜台正面", (5.95, 0.10, 1.62), (5.95, -2.10, 1.25), 28)
shoot("cafe_n_04_柜台斜看", (7.55, -0.45, 1.62), (5.05, -2.45, 1.05), 30)
shoot("cafe_n_05_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
