# 咖啡店简模第二轮：玻璃通透 + 提亮 + 咖啡机细节 + 地面拼缝
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"

bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def bsdf(name):
    m = bpy.data.materials.get(name)
    if not m:
        print("缺材质", name)
        return None
    return next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)


# ---- 玻璃：通透
g = bsdf("M_Cafe_Glass")
if g:
    g.inputs["Base Color"].default_value = (0.86, 0.92, 0.94, 1.0)
    g.inputs["Roughness"].default_value = 0.03
    g.inputs["Alpha"].default_value = 0.12
    g.inputs["Transmission Weight"].default_value = 0.85
    g.inputs["IOR"].default_value = 1.45

# ---- 椅面颜色压深
c = bsdf("M_Cafe_Cloth")
if c:
    c.inputs["Base Color"].default_value = (0.30, 0.11, 0.09, 1.0)

# ---- 招牌字更深、灯箱更亮
lg = bsdf("M_Cafe_Logo")
if lg:
    lg.inputs["Base Color"].default_value = (0.028, 0.20, 0.17, 1.0)
sg = bsdf("M_Cafe_Sign")
if sg:
    sg.inputs["Emission Strength"].default_value = 3.2

# ---- 吧台装饰条改成浅木色（原来那条黑的）
f = bsdf("M_Cafe_Trim")
if f is None:
    m = bpy.data.materials.new("M_Cafe_Trim")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(b.outputs["BSDF"], o.inputs["Surface"])
    b.inputs["Base Color"].default_value = (0.62, 0.58, 0.50, 1.0)
    b.inputs["Roughness"].default_value = 0.40
    b.inputs["Metallic"].default_value = 0.5
    f = b
else:
    f.inputs["Base Color"].default_value = (0.62, 0.58, 0.50, 1.0)

trim = bpy.data.objects.get("SM_Cafe_CounterTrim")
if trim:
    trim.data.materials.clear()
    trim.data.materials.append(bpy.data.materials["M_Cafe_Trim"])

# ---- 灯光提亮
for name, e in (("LGT_Cafe_01", 55), ("LGT_Cafe_02", 55), ("LGT_Cafe_03", 60), ("LGT_Cafe_Entry", 40)):
    ob = bpy.data.objects.get(name)
    if ob and ob.data:
        ob.data.energy = e

# ---- 吊灯球罩略缩小
for i in (1, 2, 3):
    ob = bpy.data.objects.get(f"SM_Cafe_LampShade_{i}")
    if ob:
        ob.scale = (0.78, 0.78, 0.78)


def box(name, x0, x1, y0, y1, z0, z1, m):
    mesh = bpy.data.meshes.new(name)
    verts = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
             (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    sc.collection.objects.link(ob)
    if m:
        ob.data.materials.append(bpy.data.materials[m])
    return ob


def cyl(name, cx, cy, z0, z1, r, mname, rot=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0),
                                        location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[mname])
    if rot:
        ob.rotation_euler = rot
    return ob


# ---- 咖啡机细节
# 出水口（两组）
for i, cx in enumerate((6.70, 7.22)):
    box(f"SM_Cafe_MachineSpout_{i+1}", cx - 0.035, cx + 0.035, -2.46, -2.38, 1.12, 1.20, "M_Cafe_Frame")
    box(f"SM_Cafe_MachineDrip_{i+1}", cx - 0.09, cx + 0.09, -2.50, -2.34, 1.085, 1.10, "M_Cafe_Metal")
# 前面板按钮
for i, cx in enumerate((6.70, 6.80, 6.90)):
    box(f"SM_Cafe_MachineBtn_{i+1}", cx - 0.02, cx + 0.02, -2.302, -2.29, 1.38, 1.42, "M_Cafe_Sign")
# 蒸汽棒
bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.016, depth=0.30,
                                    location=(7.34, -2.34, 1.28))
st = bpy.context.object
st.name = "SM_Cafe_SteamWand"
st.rotation_euler = (math.radians(12), 0, 0)
st.data.materials.append(bpy.data.materials["M_Cafe_Metal"])
# 顶部温杯盘 + 两个杯子
box("SM_Cafe_CupWarmer", 6.60, 7.40, -2.72, -2.36, 1.72, 1.75, "M_Cafe_Stone")
for i, (cx, cy) in enumerate(((6.75, -2.62), (6.95, -2.62))):
    cyl(f"SM_Cafe_WarmCup_{i+1}", cx, cy, 1.75, 1.85, 0.042, "M_Cafe_Wall")

# ---- 地面拼缝（沿 Y 向每 0.6 m 一条细缝）
for i in range(9):
    x = 4.15 + 0.45 + i * 0.60
    box(f"SM_Cafe_FloorSeam_{i+1}", x, x + 0.008, -2.85, 3.10, 0.0, 0.003, "M_Cafe_Trim")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved", BLEND)

# ---- 重渲染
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


shoot("cafe_v2_01_门面", (6.10, 9.40, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_v2_02_门口向内", (6.15, 3.55, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_v2_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_v2_04_吧台", (5.35, 0.30, 1.60), (6.90, -2.55, 1.30), 32)
shoot("cafe_v2_05_座位区", (5.30, -0.90, 1.55), (6.60, 2.60, 1.15), 26)

bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")

