# 咖啡店第三轮：配色分层 + 咖啡机细节归位 + 氛围装饰
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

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


# ---------- 配色分层 ----------
b = bsdf("M_Cafe_Floor")
b.inputs["Base Color"].default_value = (0.255, 0.180, 0.125, 1.0)
b.inputs["Roughness"].default_value = 0.60

b = bsdf("M_Cafe_Cloth")
b.inputs["Base Color"].default_value = (0.145, 0.052, 0.045, 1.0)
b.inputs["Roughness"].default_value = 0.88

b = bsdf("M_Cafe_Wood")
b.inputs["Base Color"].default_value = (0.230, 0.145, 0.088, 1.0)

b = bsdf("M_Cafe_Menu")
b.inputs["Base Color"].default_value = (0.048, 0.082, 0.072, 1.0)
b.inputs["Roughness"].default_value = 0.55

b = bsdf("M_Cafe_Trim")
b.inputs["Metallic"].default_value = 0.0
b.inputs["Base Color"].default_value = (0.52, 0.47, 0.38, 1.0)
b.inputs["Roughness"].default_value = 0.42

b = bsdf("M_Cafe_Stone")
b.inputs["Base Color"].default_value = (0.42, 0.42, 0.41, 1.0)
b.inputs["Roughness"].default_value = 0.30

# 拼缝单独深色材质
seam = newmat("M_Cafe_Seam", (0.075, 0.055, 0.042), rough=0.85)
for o in bpy.data.objects:
    if o.name.startswith("SM_Cafe_FloorSeam"):
        o.data.materials.clear()
        o.data.materials.append(seam)

newmat("M_Cafe_Leaf", (0.085, 0.205, 0.095), rough=0.72)
newmat("M_Cafe_Pot", (0.32, 0.30, 0.27), rough=0.55)
newmat("M_Cafe_ArtFrame", (0.135, 0.092, 0.062), rough=0.55)
newmat("M_Cafe_Art", (0.72, 0.68, 0.60), rough=0.85)

# 灯光暖白
for n in ("LGT_Cafe_01", "LGT_Cafe_02", "LGT_Cafe_03", "LGT_Cafe_Entry"):
    ob = bpy.data.objects.get(n)
    if ob and ob.data:
        ob.data.color = (1.0, 0.87, 0.72)


def bounds(ob):
    m = ob.matrix_world
    pts = [m @ Vector(c) for c in ob.bound_box]
    xs = [p.x for p in pts]; ys = [p.y for p in pts]; zs = [p.z for p in pts]
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))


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


def cyl(name, cx, cy, z0, z1, r, m, rot=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0),
                                        location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    if rot:
        ob.rotation_euler = rot
    return ob


def sph(name, cx, cy, cz, r, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=r, location=(cx, cy, cz))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    bpy.ops.object.shade_smooth()
    return ob


# ---------- 清掉上一轮放错位置的咖啡机零件 ----------
for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_MachineSpout", "SM_Cafe_MachineDrip",
                                                                "SM_Cafe_SteamWand", "SM_Cafe_CupWarmer",
                                                                "SM_Cafe_WarmCup"))]:
    ob = bpy.data.objects.get(n)
    if ob:
        bpy.data.objects.remove(ob, do_unlink=True)

mb = bpy.data.objects.get("SM_Cafe_MachineBody")
x0, x1, y0, y1, z0, z1 = bounds(mb)
print("machine bounds", [round(v, 3) for v in (x0, x1, y0, y1, z0, z1)])
front = y0  # 朝店内的那一面是 y 小的一侧（吧台在店后部，面向 +Y）
window = bpy.data.objects.get("SM_Cafe_MachinePanel")
wy0, wy1 = bounds(window)[2], bounds(window)[3]
front = min(front, wy0, wy1) if wy0 < 0 else front

# 出水口 + 滴水盘（从机身朝店内一侧伸出）
sx = [x0 + 0.22, x0 + 0.62]
for i, cx in enumerate(sx):
    box(f"SM_Cafe_MachineSpout_{i+1}", cx - 0.030, cx + 0.030, front - 0.085, front - 0.005, z0 + 0.055, z0 + 0.135, "M_Cafe_Metal")
    box(f"SM_Cafe_MachineSpoutTip_{i+1}", cx - 0.014, cx + 0.014, front - 0.10, front - 0.075, z0 + 0.035, z0 + 0.058, "M_Cafe_Frame")
    box(f"SM_Cafe_MachineDrip_{i+1}", cx - 0.085, cx + 0.085, front - 0.115, front - 0.005, z0 + 0.004, z0 + 0.016, "M_Cafe_Frame")
    for k in range(3):
        box(f"SM_Cafe_DripBar_{i+1}_{k+1}", cx - 0.085, cx + 0.085,
            front - 0.105 + k * 0.035, front - 0.10 + k * 0.035, z0 + 0.016, z0 + 0.021, "M_Cafe_Metal")

# 蒸汽棒（机器右侧前方，斜向下）
bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.012, depth=0.26,
                                    location=(x1 + 0.03, front - 0.03, z0 - 0.02))
sw = bpy.context.object
sw.name = "SM_Cafe_SteamWand"
sw.rotation_euler = (math.radians(10), 0, math.radians(-8))
sw.data.materials.append(bpy.data.materials["M_Cafe_Metal"])
box("SM_Cafe_SteamKnob", x1 - 0.01, x1 + 0.07, front - 0.07, front + 0.01, z1 - 0.10, z1 - 0.04, "M_Cafe_Metal")

# 顶部温杯盘 + 两个杯
box("SM_Cafe_CupWarmer", x0 + 0.06, x1 - 0.06, y0 + 0.04, y1 - 0.04, z1, z1 + 0.022, "M_Cafe_Stone")
for i, cx in enumerate((x0 + 0.26, x0 + 0.46)):
    cyl(f"SM_Cafe_WarmCup_{i+1}", cx, (y0 + y1) / 2, z1 + 0.022, z1 + 0.105, 0.036, "M_Cafe_Wall")

# 研磨机料斗归位
gb = bpy.data.objects.get("SM_Cafe_Grinder")
if gb:
    gr = bounds(gb)
    gh = bpy.data.objects.get("SM_Cafe_GrinderHopper")
    if gh:
        bpy.data.objects.remove(gh, do_unlink=True)
    cyl("SM_Cafe_GrinderHopper", (gr[0] + gr[1]) / 2, (gr[2] + gr[3]) / 2, gr[5], gr[5] + 0.14,
        (gr[1] - gr[0]) * 0.42, "M_Cafe_Glass")
    cyl("SM_Cafe_GrinderLid", (gr[0] + gr[1]) / 2, (gr[2] + gr[3]) / 2, gr[5] + 0.14, gr[5] + 0.165,
        (gr[1] - gr[0]) * 0.44, "M_Cafe_Frame")

# 地板横向拼缝（沿 X，每 1.2 m）
for i in range(4):
    y = -2.55 + i * 1.20
    box(f"SM_Cafe_FloorSeamH_{i+1}", 4.15, 8.05, y, y + 0.008, 0.0, 0.003, "M_Cafe_Seam")

# 左墙挂画 x2
for i, cy in enumerate((0.55, 1.75)):
    box(f"SM_Cafe_ArtFrame_{i+1}", 4.20, 4.235, cy - 0.36, cy + 0.36, 1.62, 2.34, "M_Cafe_ArtFrame")
    box(f"SM_Cafe_Art_{i+1}", 4.235, 4.243, cy - 0.30, cy + 0.30, 1.68, 2.28, "M_Cafe_Art")

# 左墙壁灯（座位区）
box("SM_Cafe_SconceArm", 4.20, 4.34, 2.55, 2.57, 2.02, 2.04, "M_Cafe_Frame")
cyl("SM_Cafe_SconceBody", 4.38, 2.56, 1.92, 2.04, 0.055, "M_Cafe_Lamp")
# 壁灯配一盏小点光
ld = bpy.data.lights.new("LGT_Cafe_Sconce", type='POINT')
ld.energy = 18
ld.color = (1.0, 0.84, 0.66)
ld.shadow_soft_size = 0.06
lo = bpy.data.objects.new("LGT_Cafe_Sconce", ld)
sc.collection.objects.link(lo)
lo.location = (4.42, 2.56, 1.95)

# 角落绿植
cyl("SM_Cafe_PlantPot", 7.72, -2.58, 0.0, 0.34, 0.145, "M_Cafe_Pot")
sph("SM_Cafe_PlantLeaf_1", 7.72, -2.58, 0.52, 0.21, "M_Cafe_Leaf")
sph("SM_Cafe_PlantLeaf_2", 7.66, -2.62, 0.70, 0.16, "M_Cafe_Leaf")
sph("SM_Cafe_PlantLeaf_3", 7.78, -2.52, 0.78, 0.13, "M_Cafe_Leaf")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ---------- 渲染 ----------
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 40
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

ld = bpy.data.lights.new("LGT_Preview_Street", type='AREA')
ld.energy = 300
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


shoot("cafe_v3_01_门面", (6.10, 9.40, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_v3_02_门口向内", (6.15, 3.55, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_v3_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_v3_04_吧台", (5.35, 0.30, 1.60), (6.90, -2.55, 1.30), 32)
shoot("cafe_v3_05_座位区", (5.30, -0.90, 1.55), (6.60, 2.60, 1.15), 26)

bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
