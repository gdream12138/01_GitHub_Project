# 咖啡店第七轮：两段式吧台 + 点单屏 + 椅子正对桌子 + 窗台板
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector, Euler

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def bsdf(name):
    m = bpy.data.materials.get(name)
    return next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m else None


def newmat(name, base, rough=0.6, metal=0.0, emis=0.0, emis_col=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(b.outputs["BSDF"], o.inputs["Surface"])
    b.inputs["Base Color"].default_value = (*base, 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emis > 0:
        b.inputs["Emission Strength"].default_value = emis
        b.inputs["Emission Color"].default_value = (*(emis_col or base), 1.0)
    return m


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


def cube(name, loc, size, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[1], size[2])
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(bpy.data.materials[m])
    return ob


def cyl(name, cx, cy, z0, z1, r, m):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0), location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


newmat("M_Cafe_Cabinet", (0.135, 0.155, 0.145), rough=0.50)
newmat("M_Cafe_ScreenBody", (0.10, 0.11, 0.11), rough=0.40, metal=0.5)
newmat("M_Cafe_ScreenUI", (0.62, 0.80, 0.78), rough=0.25, emis=2.6, emis_col=(0.55, 0.85, 0.80))

# ================= 1. 椅子重做（背板朝外，正对桌子） =================
for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_ChairBack", "SM_Cafe_ChairSeat", "SM_Cafe_ChairLeg"))]:
    o = bpy.data.objects.get(n)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)

SEAT_Z = 0.44
chairs = [("A1", 5.05, 0.73, -1), ("A2", 5.05, 2.17, 1), ("B1", 7.05, 0.73, -1), ("B2", 7.05, 2.17, 1)]
for tag, cx, cy, sy in chairs:
    # 座板 + 软垫
    box(f"SM_Cafe_ChairSeat_{tag}", cx - 0.21, cx + 0.21, cy - 0.21, cy + 0.21, SEAT_Z - 0.04, SEAT_Z, "M_Cafe_Wood")
    box(f"SM_Cafe_ChairCushion_{tag}", cx - 0.19, cx + 0.19, cy - 0.19, cy + 0.19, SEAT_Z, SEAT_Z + 0.04, "M_Cafe_Cloth")
    # 四条腿
    for i, (sx, syy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        box(f"SM_Cafe_ChairLeg_{tag}{i+1}", cx + sx * 0.17 - 0.02, cx + sx * 0.17 + 0.02,
            cy + syy * 0.17 - 0.02, cy + syy * 0.17 + 0.02, 0.0, SEAT_Z - 0.04, "M_Cafe_Metal")
    # 背板（朝远离桌心的一侧）+ 内侧软包
    by = cy + sy * 0.185
    box(f"SM_Cafe_ChairBack_{tag}", cx - 0.21, cx + 0.21,
        by - 0.025, by + 0.025, SEAT_Z + 0.06, SEAT_Z + 0.42, "M_Cafe_Wood")
    box(f"SM_Cafe_ChairBackPad_{tag}", cx - 0.17, cx + 0.17,
        by - sy * 0.025 - 0.012, by - sy * 0.025 + 0.012, SEAT_Z + 0.16, SEAT_Z + 0.38, "M_Cafe_Cloth")
    # 后腿延伸成靠背立柱
    for i, sx in enumerate((-1, 1)):
        box(f"SM_Cafe_ChairPost_{tag}{i+1}", cx + sx * 0.185 - 0.018, cx + sx * 0.185 + 0.018,
            by - 0.02, by + 0.02, SEAT_Z - 0.04, SEAT_Z + 0.42, "M_Cafe_Metal")

# ================= 2. 两段式吧台 =================
# 旧台面/柜体/装饰件全部清掉
for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_Counter",))]:
    o = bpy.data.objects.get(n)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)

# 后操作台（靠墙，矮一点，深一点）
box("SM_Cafe_BackCounter", 4.45, 7.75, -2.85, -2.36, 0.0, 0.85, "M_Cafe_Cabinet")
box("SM_Cafe_BackCounterTop", 4.42, 7.78, -2.85, -2.33, 0.85, 0.90, "M_Cafe_Stone")
box("SM_Cafe_BackCounterKick", 4.45, 7.75, -2.36, -2.34, 0.0, 0.08, "M_Cafe_Frame")

# 前柜台（顾客侧，高一点，浅一点）
box("SM_Cafe_FrontCounter", 4.40, 7.80, -2.05, -1.66, 0.0, 1.00, "M_Cafe_Wood")
box("SM_Cafe_FrontCounterTop", 4.37, 7.83, -2.05, -1.62, 1.00, 1.06, "M_Cafe_Stone")
box("SM_Cafe_FrontCounterKick", 4.42, 7.78, -1.66, -1.64, 0.0, 0.09, "M_Cafe_Frame")
# 前柜台收银小方块 + 取杯架
box("SM_Cafe_Register", 7.15, 7.52, -1.98, -1.70, 1.06, 1.24, "M_Cafe_Frame")
box("SM_Cafe_RegisterScreen", 7.18, 7.49, -1.72, -1.70, 1.12, 1.21, "M_Cafe_ScreenUI")
box("SM_Cafe_CupHolder", 4.60, 4.92, -1.98, -1.72, 1.06, 1.30, "M_Cafe_Metal")

# ================= 3. 点单屏 =================
cxs, cys, czs = 5.30, -1.86, 1.44
tilt = math.radians(-14)
cube("SM_Cafe_OrderStandBase", (cxs, cys, 1.075), (0.20, 0.15, 0.03), "M_Cafe_ScreenBody")
cube("SM_Cafe_OrderStandPole", (cxs, cys - 0.01, 1.20), (0.045, 0.045, 0.22), "M_Cafe_ScreenBody")
cube("SM_Cafe_OrderScreenBody", (cxs, cys, czs), (0.38, 0.035, 0.26), "M_Cafe_ScreenBody", rot=(tilt, 0, 0))
off = Euler((tilt, 0, 0), 'XYZ').to_matrix() @ Vector((0, 0.020, 0))
cube("SM_Cafe_OrderScreenUI", (cxs + off.x, cys + off.y, czs + off.z), (0.33, 0.006, 0.21),
     "M_Cafe_ScreenUI", rot=(tilt, 0, 0))

# ================= 4. 后台物件整体后移下移 =================
shift = Vector((-0.06, -0.14, -0.18))  # (dx, dy, dz)：往墙方向 + 落到 0.90 台面
for o in bpy.data.objects:
    nm = o.name
    if nm.startswith(("SM_Cafe_Machine", "SM_Cafe_Steam", "SM_Cafe_DripBar", "SM_Cafe_Grinder",
                      "SM_Cafe_WarmCup", "SM_Cafe_CupWarmer", "SM_Cafe_Cup_")):
        o.location = Vector(o.location) + shift
print("shifted backend props")

# 高脚凳挪到前柜台外面
for nm, ny in (("SM_Cafe_StoolSeat_1", -1.34), ("SM_Cafe_StoolSeat_2", -1.34)):
    o = bpy.data.objects.get(nm)
    if o:
        o.location.y = ny
for idx, nx in ((1, 5.10), (2, 6.10)):
    for pre in ("SM_Cafe_StoolLeg_", "SM_Cafe_StoolBase_"):
        o = bpy.data.objects.get(f"{pre}{idx}")
        if o:
            o.location.y = -1.34

# ================= 5. 窗台板替换悬空木板 =================
for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_WinDisplay", "SM_Cafe_WinTray", "SM_Cafe_WinCup"))]:
    o = bpy.data.objects.get(n)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)

for tag, wx0, wx1 in (("L", 4.35, 5.10), ("R", 7.20, 7.95)):
    box(f"SM_Cafe_WinSill_{tag}", wx0 - 0.03, wx1 + 0.03, 2.78, 3.12, 0.66, 0.71, "M_Cafe_Stone")
    box(f"SM_Cafe_WinSillApron_{tag}", wx0 - 0.03, wx1 + 0.03, 2.78, 2.80, 0.55, 0.66, "M_Cafe_Wall")
    for i, cx in enumerate((wx0 + 0.16, wx0 + 0.40)):
        cyl(f"SM_Cafe_WinCup_{tag}{i+1}", cx, 2.97, 0.71, 0.80, 0.038, "M_Cafe_Wall")

# 点单屏引一盏小射灯
if not bpy.data.objects.get("LGT_Cafe_OrderSpot"):
    ld = bpy.data.lights.new("LGT_Cafe_OrderSpot", type='SPOT')
    ld.energy = 12
    ld.color = (1.0, 0.90, 0.78)
    ld.spot_size = math.radians(70)
    lo = bpy.data.objects.new("LGT_Cafe_OrderSpot", ld)
    sc.collection.objects.link(lo)
    lo.location = (5.30, -1.85, 2.85)
    lo.rotation_euler = (0, 0, 0)

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ================= 渲染 =================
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

tmps = []
ld = bpy.data.lights.new("LGT_Preview_Street", type='AREA')
ld.energy = 260
ld.size = 3.0
ld.color = (1.0, 0.93, 0.82)
lamp = bpy.data.objects.new("LGT_Preview_Street", ld)
sc.collection.objects.link(lamp)
lamp.location = (6.4, 7.6, 3.6)
lamp.rotation_euler = (math.radians(-58), 0, 0)
for nm, a, b2, c, d, e, f in (("BG1", -10, 20, 3.15, 22, -0.05, 0.0),
                              ("BG2", -10, 20, 13.0, 13.4, 0.0, 7.5)):
    tmps.append(box(nm, a, b2, c, d, e, f, "M_Block_Wall"))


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


shoot("cafe_h_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_h_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_h_03_柜台与点单屏", (6.05, 0.60, 1.58), (5.60, -2.00, 1.30), 30)
shoot("cafe_h_04_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_h_05_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
