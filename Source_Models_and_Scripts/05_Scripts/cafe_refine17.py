# 前柜台加厚到0.48 + 咖啡机归位 + 点心柜加边框 + 凳子微调
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

CW0, CW1 = 4.40, 7.20
FRONT_Y0, FRONT_Y1 = -2.78, -2.30
TOP_FRONT = 1.06
FRONT_YC = (FRONT_Y0 + FRONT_Y1) / 2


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


def place(prefixes, tyc=None, tz0=None):
    obs = [o for o in bpy.data.objects if o.name.startswith(prefixes)]
    if not obs:
        print("缺组", prefixes)
        return
    bs = []
    for o in obs:
        m = o.matrix_world
        pts = [m @ Vector(c) for c in o.bound_box]
        bs.append((min(p.y for p in pts), max(p.y for p in pts), min(p.z for p in pts)))
    dy = (tyc - (min(b[0] for b in bs) + max(b[1] for b in bs)) / 2) if tyc is not None else 0.0
    dz = (tz0 - min(b[2] for b in bs)) if tz0 is not None else 0.0
    for o in obs:
        o.location = Vector(o.location) + Vector((0, dy, dz))


# ---------- 前柜台加厚 ----------
box("SM_Cafe_FrontCounter", CW0, CW1, FRONT_Y0, FRONT_Y1, 0.0, 1.00, "M_Cafe_Wood")
box("SM_Cafe_FrontCounterTop", CW0 - 0.03, CW1 + 0.03, FRONT_Y0 - 0.03, FRONT_Y1 + 0.03, 1.00, TOP_FRONT, "M_Cafe_Stone")
box("SM_Cafe_FrontCounterKick", CW0 + 0.02, CW1 - 0.02, FRONT_Y1 - 0.001, FRONT_Y1 + 0.018, 0.0, 0.09, "M_Cafe_Frame")
for i in range(3):
    x = CW0 + 0.70 + i * 0.70
    box(f"SM_Cafe_FrontCounterSeam_{i+1}", x, x + 0.008, FRONT_Y1 - 0.002, FRONT_Y1, 0.09, 1.00, "M_Cafe_Frame")

# ---------- 台上设备对齐新柜台 ----------
place(("SM_Cafe_OrderScreen", "SM_Cafe_OrderStand"), tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_CupHolder",), tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_Pastry",), tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_Register",), tyc=FRONT_YC, tz0=TOP_FRONT)
place(("SM_Cafe_Machine", "SM_Cafe_Steam", "SM_Cafe_DripBar", "SM_Cafe_CupWarmer", "SM_Cafe_WarmCup"),
      tyc=FRONT_YC, tz0=TOP_FRONT)
place(("LGT_Cafe_OrderSpot",), tyc=FRONT_YC)

# ---------- 点心柜加金属细框 ----------
gb = [o for o in bpy.data.objects if o.name.startswith("SM_Cafe_Pastry")]
if gb:
    xs, ys, zs = [], [], []
    for o in gb:
        m = o.matrix_world
        pts = [m @ Vector(c) for c in o.bound_box]
        xs += [min(p.x for p in pts), max(p.x for p in pts)]
        zs += [min(p.z for p in pts), max(p.z for p in pts)]
    y0, y1 = FRONT_YC - 0.155, FRONT_YC + 0.155
    x0, x1 = min(xs), max(xs)
    z0, z1 = min(zs), max(zs)
    t = 0.012
    box("SM_Cafe_PastryFrameTop", x0, x1, y0, y1, z1 - t, z1, "M_Cafe_Metal")
    box("SM_Cafe_PastryFrameFL", x0, x0 + t, y0, y1, z0, z1, "M_Cafe_Metal")
    box("SM_Cafe_PastryFrameFR", x1 - t, x1, y0, y1, z0, z1, "M_Cafe_Metal")
    box("SM_Cafe_PastryFrameBL", x0, x1, y0, y0 + t, z0, z1, "M_Cafe_Metal")
    box("SM_Cafe_PastryFrameBR", x0, x1, y1 - t, y1, z0, z1, "M_Cafe_Metal")
    print("pastry frame", round(x0, 2), round(x1, 2), round(z0, 2), round(z1, 2))

# ---------- 凳子前移 ----------
place(("SM_Cafe_StoolSeat", "SM_Cafe_StoolLeg", "SM_Cafe_StoolBase"), tyc=-1.95)

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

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


shoot("cafe_w_01_吧台区俯视", (7.85, -1.30, 2.58), (5.90, -4.05, 0.85), 22)
shoot("cafe_w_02_门口向内", (6.15, 3.60, 1.62), (6.05, -2.40, 1.30), 22)
shoot("cafe_w_03_柜台近景", (5.95, -1.05, 1.58), (5.95, -2.70, 1.15), 30)
shoot("cafe_w_04_座位区", (5.35, -0.55, 1.58), (6.85, 2.75, 1.15), 26)

for ob in tmps:
    bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
