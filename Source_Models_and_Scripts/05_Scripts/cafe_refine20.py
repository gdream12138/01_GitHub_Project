# 咖啡店第十三轮：通道扩到1.07m + 立牌改挂左墙 + 细节精修
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

XB0, XB1 = 4.15, 8.05
YB0 = -4.50
CW0, CW1 = 4.40, 7.20
BACK_Y0, BACK_Y1 = -4.50, -3.85
FRONT_Y0, FRONT_Y1 = -2.78, -2.30
TOP_BACK, TOP_FRONT = 1.07, 1.06
BACK_YC = (BACK_Y0 + BACK_Y1) / 2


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


def cyl(name, cx, cy, z0, z1, r, m, rot=None):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    bpy.ops.mesh.primitive_cylinder_add(vertices=22, radius=r, depth=(z1 - z0),
                                        location=(cx, cy, (z0 + z1) / 2), rotation=rot or (0, 0, 0))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


def sph(name, c, r, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=r, location=c)
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    bpy.ops.object.shade_smooth()
    return ob


def gbounds(prefixes):
    obs = [o for o in bpy.data.objects if o.name.startswith(prefixes)]
    if not obs:
        return None, []
    bs = []
    for o in obs:
        m = o.matrix_world
        pts = [m @ Vector(c) for c in o.bound_box]
        bs.append((min(p.x for p in pts), max(p.x for p in pts), min(p.y for p in pts),
                   max(p.y for p in pts), min(p.z for p in pts), max(p.z for p in pts)))
    return (min(b[0] for b in bs), max(b[1] for b in bs), min(b[2] for b in bs),
            max(b[3] for b in bs), min(b[4] for b in bs), max(b[5] for b in bs)), obs


def place(prefixes, tx0=None, tyc=None, tz0=None, dy=None):
    gb, obs = gbounds(prefixes)
    if not gb:
        print("缺组", prefixes)
        return
    vx = (tx0 - gb[0]) if tx0 is not None else 0.0
    vy = (tyc - (gb[2] + gb[3]) / 2) if tyc is not None else (dy or 0.0)
    vz = (tz0 - gb[4]) if tz0 is not None else 0.0
    for o in obs:
        o.location = Vector(o.location) + Vector((vx, vy, vz))


# ============ 1. 壳体再加深 0.25 ============
box("SM_Cafe_Floor", XB0, XB1, YB0, 3.15, -0.05, 0.0, "M_Cafe_Floor")
box("SM_Cafe_Ceiling", XB0, XB1, YB0, 3.15, 3.00, 3.05, "M_Cafe_Ceiling")
box("SM_Cafe_Wall_L", XB0, XB0 + 0.05, YB0, 3.10, 0.0, 3.00, "M_Cafe_Wall")
box("SM_Cafe_Wall_R", XB1 - 0.05, XB1, YB0, 3.10, 0.0, 3.00, "M_Cafe_Wall")
box("SM_Cafe_Wall_Back", XB0, XB1, YB0 - 0.05, YB0, 0.0, 3.00, "M_Cafe_Wall")
box("SM_Cafe_Skirting_L", XB0 + 0.05, XB0 + 0.07, YB0, 3.10, 0.0, 0.11, "M_Cafe_Wood")
box("SM_Cafe_Skirting_R", XB1 - 0.07, XB1 - 0.05, YB0, 3.10, 0.0, 0.11, "M_Cafe_Wood")
box("SM_Cafe_Skirting_B", XB0 + 0.07, XB1 - 0.07, YB0, YB0 + 0.02, 0.0, 0.11, "M_Cafe_Wood")

for o in [o for o in bpy.data.objects if o.name.startswith("SM_Cafe_FloorSeam")]:
    bpy.data.objects.remove(o, do_unlink=True)
for i in range(6):
    x = 4.55 + i * 0.60
    box(f"SM_Cafe_FloorSeamV_{i+1}", x, x + 0.006, YB0, 3.10, 0.001, 0.004, "M_Cafe_Seam")
for i in range(6):
    y = -4.20 + i * 1.35
    box(f"SM_Cafe_FloorSeamH_{i+1}", XB0, XB1, y, y + 0.006, 0.001, 0.004, "M_Cafe_Seam")

# 墙面腰线（左/右墙）
box("SM_Cafe_ChairRail_L", XB0 + 0.05, XB0 + 0.065, YB0, 3.10, 0.94, 0.98, "M_Cafe_ShelfWood")
box("SM_Cafe_ChairRail_R", XB1 - 0.065, XB1 - 0.05, YB0, 3.10, 0.94, 0.98, "M_Cafe_ShelfWood")

# ============ 2. 后操作台重排（通道 1.07） ============
box("SM_Cafe_BackCounter", CW0, CW1, BACK_Y0, BACK_Y1, 0.0, 1.02, "M_Cafe_Cabinet")
box("SM_Cafe_BackCounterTop", CW0 - 0.02, CW1 + 0.02, BACK_Y0 - 0.02, BACK_Y1 + 0.08, 1.02, TOP_BACK, "M_Cafe_DarkTop")
box("SM_Cafe_BackCounterKick", CW0, CW1, BACK_Y1, BACK_Y1 + 0.02, 0.0, 0.09, "M_Cafe_Frame")
# 后柜门缝 + 把手
for i in range(3):
    x = CW0 + 0.70 + i * 0.70
    box(f"SM_Cafe_BackCounterSeam_{i+1}", x, x + 0.008, BACK_Y1 - 0.001, BACK_Y1 + 0.001, 0.09, 1.00, "M_Cafe_Frame")
for i in range(4):
    cx = CW0 + 0.35 + i * 0.70
    box(f"SM_Cafe_BackHandle_{i+1}", cx - 0.09, cx + 0.09, BACK_Y1 - 0.002, BACK_Y1 + 0.014, 0.86, 0.878, "M_Cafe_Metal")

place(("SM_Cafe_MenuBoard",), dy=-0.25)
place(("SM_Cafe_MenuLine_",), dy=-0.25)
place(("SM_Cafe_Shelf",), dy=-0.25)
place(("SM_Cafe_Grinder",), tx0=5.55, tyc=BACK_YC, tz0=TOP_BACK)
place(("SM_Cafe_Cup_",), tx0=6.98, tyc=BACK_YC, tz0=TOP_BACK)
place(("SM_Cafe_CupTower",), tx0=6.455, tyc=BACK_YC, tz0=TOP_BACK)

box("SM_Cafe_Sink", 4.55, 5.25, BACK_Y0 + 0.07, BACK_Y0 + 0.45, TOP_BACK - 0.035, TOP_BACK + 0.005, "M_Cafe_Metal")
box("SM_Cafe_SinkBowl", 4.63, 5.17, BACK_Y0 + 0.12, BACK_Y0 + 0.40, TOP_BACK - 0.045, TOP_BACK - 0.030, "M_Cafe_ScreenBody")
cyl("SM_Cafe_Faucet", 4.89, BACK_Y0 + 0.055, TOP_BACK, TOP_BACK + 0.26, 0.012, "M_Cafe_Metal")
box("SM_Cafe_FaucetArm", 4.877, 4.903, BACK_Y0 + 0.055, BACK_Y0 + 0.22, TOP_BACK + 0.245, TOP_BACK + 0.268, "M_Cafe_Metal")

# ============ 3. 后吧台杂物 ============
# 沥水架
for i in range(4):
    box(f"SM_Cafe_DrainBar_{i+1}", 4.60, 5.12, BACK_Y0 + 0.10 + i * 0.07, BACK_Y0 + 0.115 + i * 0.07,
        TOP_BACK + 0.002, TOP_BACK + 0.012, "M_Cafe_Metal")
# 砧板
box("SM_Cafe_CuttingBoard", 5.30, 5.55, BACK_Y0 + 0.13, BACK_Y0 + 0.38, TOP_BACK, TOP_BACK + 0.028, "M_Cafe_ShelfWood")
# 糖浆瓶
for i in range(3):
    cyl(f"SM_Cafe_Syrup_{i+1}", 4.68 + i * 0.11, BACK_Y0 + 0.22, TOP_BACK, TOP_BACK + 0.13, 0.032, "M_Cafe_Hopper")
    cyl(f"SM_Cafe_SyrupCap_{i+1}", 4.68 + i * 0.11, BACK_Y0 + 0.22, TOP_BACK + 0.13, TOP_BACK + 0.16, 0.016, "M_Cafe_Frame")
# 柜沿毛巾
box("SM_Cafe_Towel", 6.02, 6.22, BACK_Y1 - 0.012, BACK_Y1 + 0.006, 0.88, 1.02, "M_Cafe_Wall")

# ============ 4. 前柜台细节 ============
box("SM_Cafe_FrontCounterCove", CW0 - 0.03, CW1 + 0.03, FRONT_Y0 - 0.04, FRONT_Y0 - 0.02, 0.96, 1.00, "M_Cafe_ShelfWood")
for i in range(4):
    cx = CW0 + 0.35 + i * 0.70
    box(f"SM_Cafe_FrontHandle_{i+1}", cx - 0.09, cx + 0.09, FRONT_Y1 - 0.014, FRONT_Y1 + 0.002, 0.86, 0.878, "M_Cafe_Metal")

# ============ 5. 咖啡机细节 ============
gb, _ = gbounds(("SM_Cafe_MachineBody",))
if gb:
    x0, x1, y0, y1, z0, z1 = gb
    F = y1
    print("machine", [round(v, 3) for v in gb])
    for i, cx in enumerate((x0 + 0.15, x0 + 0.60)):
        # 滤把手（portafilter）：从正面斜向下伸出
        bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.011, depth=0.15,
                                            location=(cx, F + 0.055, z0 + 0.075),
                                            rotation=(math.radians(70), 0, 0))
        pf = bpy.context.object
        pf.name = f"SM_Cafe_Portafilter_{i+1}"
        pf.data.materials.append(bpy.data.materials["M_Cafe_Frame"])
        cyl(f"SM_Cafe_PortafilterHead_{i+1}", cx, F + 0.012, z0 + 0.045, z0 + 0.085, 0.032, "M_Cafe_Metal")
    # 压力表
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.038, depth=0.014,
                                        location=(x0 + 0.375, F + 0.006, z1 - 0.16),
                                        rotation=(math.radians(90), 0, 0))
    gg = bpy.context.object
    gg.name = "SM_Cafe_PressureGauge"
    gg.data.materials.append(bpy.data.materials["M_Cafe_Metal"])
    # 侧面散热格栅
    for i in range(3):
        box(f"SM_Cafe_MachineVent_{i+1}", x1, x1 + 0.004, F - 0.30, F - 0.14, z0 + 0.10 + i * 0.05,
            z0 + 0.12 + i * 0.05, "M_Cafe_Frame")

# ============ 6. 左墙挂菜单牌（替换立牌） ============
for o in [o for o in bpy.data.objects if o.name.startswith("SM_Cafe_MenuStand")]:
    bpy.data.objects.remove(o, do_unlink=True)
box("SM_Cafe_WallMenuFrame", 4.20, 4.235, 2.24, 2.88, 1.28, 2.14, "M_Cafe_ArtFrame")
box("SM_Cafe_WallMenuBoard", 4.235, 4.245, 2.28, 2.84, 1.33, 2.09, "M_Cafe_Menu")
for i in range(3):
    box(f"SM_Cafe_WallMenuLine_{i+1}", 4.245, 4.252, 2.34, 2.78, 1.90 - i * 0.22, 1.94 - i * 0.22, "M_Cafe_MenuLine")

# ============ 7. 桌面小物 ============
for tag, tx in (("A", 5.05), ("B", 7.05)):
    ty = 1.45
    cyl(f"SM_Cafe_Vase_{tag}", tx - 0.16, ty + 0.10, 0.76, 0.88, 0.028, "M_Cafe_Stone")
    sph(f"SM_Cafe_VaseFlower_{tag}", (tx - 0.16, ty + 0.10, 0.93), 0.045, "M_Cafe_Leaf")
    cyl(f"SM_Cafe_SugarBowl_{tag}", tx + 0.15, ty - 0.11, 0.76, 0.83, 0.038, "M_Cafe_Wall")
    box(f"SM_Cafe_Napkin_{tag}", tx + 0.02, tx + 0.11, ty + 0.02, ty + 0.09, 0.76, 0.775, "M_Cafe_MenuLine")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ============ 渲染 ============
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


shoot("cafe_z_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_z_02_门口向内", (6.15, 3.60, 1.62), (6.05, -2.60, 1.30), 22)
shoot("cafe_z_03_吧台区俯视", (7.85, -1.20, 2.60), (5.85, -4.30, 0.85), 20)
shoot("cafe_z_04_柜台近景", (5.95, -1.10, 1.58), (5.95, -2.85, 1.15), 30)
shoot("cafe_z_05_座位区", (5.35, -0.55, 1.58), (6.85, 2.75, 1.15), 26)
shoot("cafe_z_06_左墙菜单", (5.40, 1.30, 1.65), (4.20, 2.55, 1.70), 30)

for ob in tmps:
    bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
