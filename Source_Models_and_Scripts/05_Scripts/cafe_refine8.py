# 咖啡店第九轮：后操作台抬高+深色台面 + 后墙置物架，强化两段层次
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def newmat(name, base, rough=0.6, metal=0.0):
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


def cyl(name, cx, cy, z0, z1, r, m):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0), location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


newmat("M_Cafe_DarkTop", (0.185, 0.180, 0.170), rough=0.30)
newmat("M_Cafe_ShelfWood", (0.215, 0.152, 0.100), rough=0.50)

# ---------- 1. 后操作台重建：柜体 0..1.06 + 深色台面 1.06..1.11 ----------
box("SM_Cafe_BackCounter", 4.45, 7.75, -2.85, -2.36, 0.0, 1.06, "M_Cafe_Cabinet")
box("SM_Cafe_BackCounterTop", 4.42, 7.78, -2.85, -2.33, 1.06, 1.11, "M_Cafe_DarkTop")
box("SM_Cafe_BackCounterKick", 4.45, 7.75, -2.365, -2.345, 0.0, 0.09, "M_Cafe_Frame")

# ---------- 2. 后台设备整体抬高到 1.11 ----------
for o in bpy.data.objects:
    if o.type != 'MESH':
        continue
    if o.name.startswith(("SM_Cafe_Grinder", "SM_Cafe_Cup_", "SM_Cafe_Sink", "SM_Cafe_Faucet", "SM_Cafe_CupTower")):
        b = bounds(o)
        o.location.z += (1.11 - b[4])

# 水槽/龙头单独重定位（嵌入新台面）
box("SM_Cafe_Sink", 4.55, 5.20, -2.80, -2.45, 1.075, 1.115, "M_Cafe_Metal")
box("SM_Cafe_SinkBowl", 4.62, 5.13, -2.75, -2.50, 1.065, 1.080, "M_Cafe_ScreenBody")
cyl("SM_Cafe_Faucet", 4.88, -2.78, 1.11, 1.37, 0.012, "M_Cafe_Metal")
box("SM_Cafe_FaucetArm", 4.868, 4.892, -2.78, -2.62, 1.345, 1.37, "M_Cafe_Metal")

# ---------- 3. 后墙两层置物架 + 瓶罐 ----------
for i, z in enumerate((1.98, 2.30)):
    box(f"SM_Cafe_Shelf_{i+1}", 4.60, 7.60, -2.845, -2.665, z, z + 0.035, "M_Cafe_ShelfWood")
    box(f"SM_Cafe_ShelfLip_{i+1}", 4.60, 7.60, -2.665, -2.645, z + 0.035, z + 0.075, "M_Cafe_ShelfWood")
    for k in range(6):
        cx = 4.85 + k * 0.48
        cyl(f"SM_Cafe_ShelfCup_{i+1}{k+1}", cx, -2.76, z + 0.035, z + 0.135, 0.037, "M_Cafe_Wall")
    for k in range(2):
        cx = 5.95 + k * 1.05
        cyl(f"SM_Cafe_ShelfJar_{i+1}{k+1}", cx, -2.76, z + 0.035, z + 0.175, 0.055, "M_Cafe_Hopper")

# 架子下照灯（灯带）
box("SM_Cafe_ShelfLightStrip", 4.65, 7.55, -2.70, -2.68, 1.945, 1.96, "M_Cafe_Sign")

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


shoot("cafe_m_01_门面", (6.10, 9.20, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_m_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.30), 22)
shoot("cafe_m_03_柜台正面", (5.95, 0.10, 1.62), (5.95, -2.10, 1.25), 28)
shoot("cafe_m_04_柜台斜看", (7.55, -0.45, 1.62), (5.05, -2.45, 1.05), 30)
shoot("cafe_m_05_座位区", (5.30, -0.80, 1.55), (6.60, 2.60, 1.15), 26)

for o in tmps:
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
