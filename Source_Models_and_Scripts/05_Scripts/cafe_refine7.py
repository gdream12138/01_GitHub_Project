# 咖啡店第八轮：咖啡机上前台 + 后操作台设备 + 点单屏移位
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


def group_bounds(prefixes):
    obs = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(prefixes)]
    if not obs:
        return None, []
    bs = [bounds(o) for o in obs]
    return (min(b[0] for b in bs), max(b[1] for b in bs),
            min(b[2] for b in bs), max(b[3] for b in bs),
            min(b[4] for b in bs), max(b[5] for b in bs)), obs


def move_group(prefixes, target_x0=None, target_yc=None, target_z0=None):
    gb, obs = group_bounds(prefixes)
    if not gb:
        print("组为空", prefixes)
        return
    dx = (target_x0 - gb[0]) if target_x0 is not None else 0.0
    dy = (target_yc - (gb[2] + gb[3]) / 2) if target_yc is not None else 0.0
    dz = (target_z0 - gb[4]) if target_z0 is not None else 0.0
    for o in obs:
        o.location = Vector(o.location) + Vector((dx, dy, dz))
    print("moved", len(obs), "objs", round(dx, 3), round(dy, 3), round(dz, 3))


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
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0), location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


# ---------- 1. 咖啡机整组上到前柜台面（顶 1.06） ----------
move_group(("SM_Cafe_Machine", "SM_Cafe_Steam", "SM_Cafe_DripBar", "SM_Cafe_CupWarmer", "SM_Cafe_WarmCup"),
           target_x0=6.45, target_yc=-1.82, target_z0=1.06)

# ---------- 2. 研磨机、纸杯留后操作台（顶 0.90） ----------
move_group(("SM_Cafe_Grinder",), target_x0=5.50, target_yc=-2.58, target_z0=0.90)
move_group(("SM_Cafe_Cup_",), target_x0=6.85, target_yc=-2.60, target_z0=0.90)

# ---------- 3. 后操作台加设备：水槽 + 龙头 + 杯塔 ----------
box("SM_Cafe_Sink", 4.55, 5.20, -2.80, -2.45, 0.855, 0.885, "M_Cafe_Metal")
box("SM_Cafe_SinkBowl", 4.62, 5.13, -2.75, -2.50, 0.845, 0.860, "M_Cafe_ScreenBody")
bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.012, depth=0.26, location=(4.88, -2.78, 1.02))
fc = bpy.context.object
fc.name = "SM_Cafe_Faucet"
fc.data.materials.append(bpy.data.materials["M_Cafe_Metal"])
box("SM_Cafe_FaucetArm", 4.868, 4.892, -2.78, -2.62, 1.13, 1.155, "M_Cafe_Metal")
cyl("SM_Cafe_CupTowerBase", 6.30, -2.62, 0.90, 0.93, 0.105, "M_Cafe_Metal")
for i in range(3):
    cyl(f"SM_Cafe_CupTower_{i+1}", 6.30, -2.62, 0.93 + i * 0.10, 1.00 + i * 0.10, 0.085, "M_Cafe_Wall")

# ---------- 4. 前台重排：点心柜 / 收银机 / 取杯架 ----------
box("SM_Cafe_Register", 5.20, 5.54, -1.98, -1.72, 1.06, 1.24, "M_Cafe_Frame")
box("SM_Cafe_RegisterScreen", 5.23, 5.51, -1.73, -1.71, 1.12, 1.21, "M_Cafe_ScreenUI")
box("SM_Cafe_CupHolder", 5.72, 6.04, -1.98, -1.72, 1.06, 1.30, "M_Cafe_Metal")
box("SM_Cafe_PastryCase", 4.45, 5.10, -1.99, -1.70, 1.06, 1.32, "M_Cafe_WinGlass")
box("SM_Cafe_PastryCaseBase", 4.45, 5.10, -1.99, -1.70, 1.06, 1.09, "M_Cafe_Wood")
for i in range(3):
    box(f"SM_Cafe_Pastry_{i+1}", 4.54 + i * 0.18, 4.66 + i * 0.18, -1.92, -1.78, 1.09, 1.15, "M_Cafe_ArtB")

# ---------- 5. 点单屏移到前台左端 ----------
dxs = 4.72 - 5.30
for o in bpy.data.objects:
    if o.name.startswith("SM_Cafe_OrderScreen") or o.name.startswith("SM_Cafe_OrderStand"):
        o.location.x += dxs
sp = bpy.data.objects.get("LGT_Cafe_OrderSpot")
if sp:
    sp.location.x += dxs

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


shoot("cafe_k_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_k_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_k_03_柜台正面", (5.95, -0.10, 1.60), (5.95, -2.10, 1.22), 28)
shoot("cafe_k_04_柜台斜看", (7.60, -0.55, 1.62), (5.10, -2.45, 1.05), 30)
shoot("cafe_k_05_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
