# 咖啡店第十二轮：店内加深1.4m + 前后通道0.86m + 右侧店员通道0.85m + 立牌挪位
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

XB0, XB1 = 4.15, 8.05
YB0 = -4.25
CW0, CW1 = 4.40, 7.20
BACK_Y0, BACK_Y1 = -4.25, -3.58
FRONT_Y0, FRONT_Y1 = -2.72, -2.32
TOP_BACK = 1.07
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


def gbounds(prefixes):
    obs = [o for o in bpy.data.objects if o.name.startswith(prefixes)]
    if not obs:
        return None, []
    bs = []
    for o in obs:
        m = o.matrix_world
        pts = [m @ Vector(c) for c in o.bound_box]
        bs.append((min(p.x for p in pts), max(p.x for p in pts),
                   min(p.y for p in pts), max(p.y for p in pts),
                   min(p.z for p in pts), max(p.z for p in pts)))
    return (min(b[0] for b in bs), max(b[1] for b in bs), min(b[2] for b in bs),
            max(b[3] for b in bs), min(b[4] for b in bs), max(b[5] for b in bs)), obs


def place(prefixes, tx0=None, tyc=None, tz0=None, dy=None, dx=None):
    gb, obs = gbounds(prefixes)
    if not gb:
        print("缺组", prefixes)
        return
    vx = (tx0 - gb[0]) if tx0 is not None else (dx or 0.0)
    vy = (tyc - (gb[2] + gb[3]) / 2) if tyc is not None else (dy or 0.0)
    vz = (tz0 - gb[4]) if tz0 is not None else 0.0
    for o in obs:
        o.location = Vector(o.location) + Vector((vx, vy, vz))
    print("placed", str(prefixes)[:40], round(vx, 3), round(vy, 3), round(vz, 3))


# ---------- 1. 壳体加深 ----------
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
    box(f"SM_Cafe_FloorSeamV_{i+1}", x, x + 0.008, YB0, 3.10, 0.0, 0.003, "M_Cafe_Seam")
for i in range(6):
    y = -3.95 + i * 1.35
    box(f"SM_Cafe_FloorSeamH_{i+1}", XB0, XB1, y, y + 0.008, 0.0, 0.003, "M_Cafe_Seam")

# ---------- 2. 贴后墙物件后移 1.40 ----------
place(("SM_Cafe_MenuBoard",), dy=-1.40)
place(("SM_Cafe_MenuLine_",), dy=-1.40)
place(("SM_Cafe_Shelf",), dy=-1.40)

# ---------- 3. 后操作台 ----------
box("SM_Cafe_BackCounter", CW0, CW1, BACK_Y0, BACK_Y1, 0.0, 1.02, "M_Cafe_Cabinet")
box("SM_Cafe_BackCounterTop", CW0 - 0.02, CW1 + 0.02, BACK_Y0 - 0.02, BACK_Y1 + 0.08, 1.02, TOP_BACK, "M_Cafe_DarkTop")
box("SM_Cafe_BackCounterKick", CW0, CW1, BACK_Y1 - 0.02, BACK_Y1, 0.0, 0.09, "M_Cafe_Frame")

BACK_YC = -3.92
place(("SM_Cafe_Grinder",), tx0=5.55, tyc=BACK_YC, tz0=TOP_BACK)
place(("SM_Cafe_Cup_",), tx0=6.95, tyc=BACK_YC, tz0=TOP_BACK)
place(("SM_Cafe_CupTower",), tx0=6.35, tyc=BACK_YC, tz0=TOP_BACK)

box("SM_Cafe_Sink", 4.55, 5.25, -4.18, -3.80, TOP_BACK - 0.035, TOP_BACK + 0.005, "M_Cafe_Metal")
box("SM_Cafe_SinkBowl", 4.63, 5.17, -4.13, -3.85, TOP_BACK - 0.045, TOP_BACK - 0.030, "M_Cafe_ScreenBody")
bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.013, depth=0.26, location=(4.89, -4.19, TOP_BACK + 0.13))
fc = bpy.context.object
fc.name = "SM_Cafe_Faucet"
fc.data.materials.append(bpy.data.materials["M_Cafe_Metal"])
box("SM_Cafe_FaucetArm", 4.877, 4.903, -4.19, -4.02, TOP_BACK + 0.245, TOP_BACK + 0.27, "M_Cafe_Metal")

# ---------- 4. 前柜台 ----------
box("SM_Cafe_FrontCounter", CW0, CW1, FRONT_Y0, FRONT_Y1, 0.0, 1.00, "M_Cafe_Wood")
box("SM_Cafe_FrontCounterTop", CW0 - 0.03, CW1 + 0.03, FRONT_Y0 + 0.00, FRONT_Y1 + 0.03, 1.00, TOP_FRONT, "M_Cafe_Stone")
box("SM_Cafe_FrontCounterKick", CW0 + 0.02, CW1 - 0.02, FRONT_Y1 + 0.019, FRONT_Y1 + 0.021, 0.0, 0.09, "M_Cafe_Frame")
for i in range(3):
    x = CW0 + 0.70 + i * 0.70
    box(f"SM_Cafe_FrontCounterSeam_{i+1}", x, x + 0.008, FRONT_Y1 + 0.019, FRONT_Y1 + 0.021, 0.09, 1.00, "M_Cafe_Frame")

# ---------- 5. 前台设备 ----------
FRONT_YC = (FRONT_Y0 + FRONT_Y1) / 2
place(("SM_Cafe_OrderScreen", "SM_Cafe_OrderStand"), tx0=4.55, tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_CupHolder",), tx0=5.05, tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_Pastry",), tx0=5.42, tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_Register",), tx0=5.88, tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_Machine", "SM_Cafe_Steam", "SM_Cafe_DripBar", "SM_Cafe_CupWarmer", "SM_Cafe_WarmCup"),
      tx0=6.32, tyc=FRONT_YC, tz0=TOP_FRONT)
place(("LGT_Cafe_OrderSpot",), tx0=4.75, tyc=FRONT_YC)

# ---------- 6. 凳子/吊灯/筒灯 ----------
place(("SM_Cafe_StoolSeat", "SM_Cafe_StoolLeg", "SM_Cafe_StoolBase"), dy=-0.61)
place(("LGT_Cafe_01", "LGT_Cafe_02", "SM_Cafe_LampCord_1", "SM_Cafe_LampCord_2",
       "SM_Cafe_LampShade_1", "SM_Cafe_LampShade_2"), dy=-1.33)
place(("SM_Cafe_Downlight_1", "SM_Cafe_Downlight_2"), dy=-1.33)

# ---------- 7. 立式菜单牌挪出窗台 ----------
place(("SM_Cafe_MenuStand",), tx0=7.45, tyc=1.98)

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ---------- 渲染 ----------
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 72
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


shoot("cafe_t_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_t_02_门口向内", (6.15, 3.60, 1.62), (6.05, -2.30, 1.30), 22)
shoot("cafe_t_03_俯视布局", (6.10, 2.85, 2.72), (6.10, -2.40, 0.60), 20)
shoot("cafe_t_04_店员位", (7.60, -3.00, 1.62), (4.60, -2.55, 1.20), 26)
shoot("cafe_t_05_柜台正面", (5.80, -0.70, 1.60), (5.80, -2.90, 1.25), 26)

for ob in tmps:
    bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
