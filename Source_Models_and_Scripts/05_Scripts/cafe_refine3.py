# 咖啡店第四轮：招牌发光/橱窗展示/吧台黑缝/咖啡机归位/软装收尾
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


def setm(name, **kw):
    b = bsdf(name)
    if not b:
        return
    if "base" in kw:
        b.inputs["Base Color"].default_value = (*kw["base"], 1.0)
    if "rough" in kw:
        b.inputs["Roughness"].default_value = kw["rough"]
    if "metal" in kw:
        b.inputs["Metallic"].default_value = kw["metal"]
    if "alpha" in kw:
        b.inputs["Alpha"].default_value = kw["alpha"]
    if "trans" in kw:
        b.inputs["Transmission Weight"].default_value = kw["trans"]
    if "emis" in kw:
        b.inputs["Emission Strength"].default_value = kw["emis"]
    if "emis_col" in kw:
        b.inputs["Emission Color"].default_value = (*kw["emis_col"], 1.0)


def newmat(name, base, rough=0.6, metal=0.0, emis=0.0):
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
        b.inputs["Emission Color"].default_value = (*base, 1.0)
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
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=(z1 - z0), location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(bpy.data.materials[m])
    return ob


# ---------- 材质 ----------
setm("M_Cafe_Sign", base=(0.96, 0.97, 1.0), rough=0.30, emis=5.0, emis_col=(0.96, 0.98, 1.0))
setm("M_Cafe_Floor", base=(0.225, 0.160, 0.112), rough=0.62)
setm("M_Cafe_Cloth", base=(0.072, 0.130, 0.100), rough=0.90)   # 墨绿绒布
setm("M_Cafe_Seam", base=(0.150, 0.110, 0.082), rough=0.86)
setm("M_Cafe_Stone", base=(0.50, 0.48, 0.45), rough=0.32)
setm("M_Cafe_Art", base=(0.62, 0.58, 0.50), rough=0.88)
newmat("M_Cafe_Btn", (0.16, 0.17, 0.16), rough=0.35, metal=0.5)
newmat("M_Cafe_ArtA", (0.10, 0.21, 0.17), rough=0.86)
newmat("M_Cafe_ArtB", (0.42, 0.24, 0.13), rough=0.86)

# 橱窗玻璃：略带反射的透玻璃
wg = newmat("M_Cafe_WinGlass", (0.88, 0.93, 0.95), rough=0.05)
b = bsdf("M_Cafe_WinGlass")
b.inputs["Alpha"].default_value = 0.16
b.inputs["Transmission Weight"].default_value = 0.90
b.inputs["IOR"].default_value = 1.45
for n in ("SM_Cafe_WinGlass_L", "SM_Cafe_WinGlass_R"):
    o = bpy.data.objects.get(n)
    if o:
        o.data.materials.clear()
        o.data.materials.append(wg)

# 按钮不再自发光
for o in bpy.data.objects:
    if o.name.startswith("SM_Cafe_MachineBtn"):
        o.data.materials.clear()
        o.data.materials.append(bpy.data.materials["M_Cafe_Btn"])

# 挂画内容区分两色
for i, mn in ((1, "M_Cafe_ArtA"), (2, "M_Cafe_ArtB")):
    o = bpy.data.objects.get(f"SM_Cafe_Art_{i}")
    if o:
        o.data.materials.clear()
        o.data.materials.append(bpy.data.materials[mn])

# ---------- 吧台台面重建（消除悬挑黑缝）+ 去掉多余装饰条 ----------
ct = bpy.data.objects.get("SM_Cafe_CounterTop")
cn = bpy.data.objects.get("SM_Cafe_Counter")
if ct and cn:
    cx0, cx1, cy0, cy1, cz0, cz1 = bounds(cn)
    bpy.data.objects.remove(ct, do_unlink=True)
    box("SM_Cafe_CounterTop", cx0 - 0.02, cx1 + 0.02, cy0 - 0.0, cy1 + 0.012, cz1, cz1 + 0.06, "M_Cafe_Stone")
    print("counter rebuilt", round(cx0, 2), round(cx1, 2), round(cy0, 2), round(cy1, 2), round(cz1, 2))
trim = bpy.data.objects.get("SM_Cafe_CounterTrim")
if trim:
    bpy.data.objects.remove(trim, do_unlink=True)

# ---------- 咖啡机正面细节（朝店内 y 增大一侧）----------
for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_MachineSpout", "SM_Cafe_MachineDrip",
                                                                "SM_Cafe_DripBar", "SM_Cafe_SteamWand", "SM_Cafe_SteamKnob"))]:
    o = bpy.data.objects.get(n)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)

mb = bpy.data.objects.get("SM_Cafe_MachineBody")
x0, x1, y0, y1, z0, z1 = bounds(mb)
F = y1  # 朝店内
print("machine", round(x0, 2), round(x1, 2), round(y0, 2), round(y1, 2), round(z0, 2), round(z1, 2))
for i, cx in enumerate((x0 + 0.20, x0 + 0.62)):
    box(f"SM_Cafe_MachineSpout_{i+1}", cx - 0.030, cx + 0.030, F - 0.005, F + 0.075, z0 + 0.055, z0 + 0.135, "M_Cafe_Metal")
    box(f"SM_Cafe_MachineSpoutTip_{i+1}", cx - 0.013, cx + 0.013, F + 0.070, F + 0.092, z0 + 0.032, z0 + 0.055, "M_Cafe_Frame")
    box(f"SM_Cafe_MachineDrip_{i+1}", cx - 0.085, cx + 0.085, F - 0.005, F + 0.105, z0 + 0.004, z0 + 0.016, "M_Cafe_Frame")
    for k in range(3):
        box(f"SM_Cafe_DripBar_{i+1}_{k+1}", cx - 0.085, cx + 0.085,
            F + 0.012 + k * 0.031, F + 0.017 + k * 0.031, z0 + 0.016, z0 + 0.021, "M_Cafe_Metal")

bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.011, depth=0.24,
                                    location=(x1 + 0.035, F + 0.02, z0 + 0.10))
sw = bpy.context.object
sw.name = "SM_Cafe_SteamWand"
sw.rotation_euler = (math.radians(-10), 0, math.radians(6))
sw.data.materials.append(bpy.data.materials["M_Cafe_Metal"])
box("SM_Cafe_SteamKnob", x1 - 0.02, x1 + 0.09, F - 0.06, F + 0.03, z1 - 0.11, z1 - 0.05, "M_Cafe_Metal")

# ---------- 橱窗内展示台（让橱窗有内容）----------
box("SM_Cafe_WinDisplay_L", 4.36, 5.09, 2.72, 3.06, 0.95, 1.00, "M_Cafe_Wood")
box("SM_Cafe_WinDisplay_R", 7.21, 7.94, 2.72, 3.06, 0.95, 1.00, "M_Cafe_Wood")
for i, (cx, cy) in enumerate(((4.55, 2.92), (4.92, 2.86), (7.40, 2.90), (7.75, 2.84))):
    cyl(f"SM_Cafe_WinCup_{i+1}", cx, cy, 1.00, 1.10, 0.040, "M_Cafe_Wall")
box("SM_Cafe_WinTray_L", 4.36, 5.09, 2.92, 3.04, 1.00, 1.03, "M_Cafe_Frame")

# ---------- 立式 A 字菜单牌（门内右侧）----------
box("SM_Cafe_Aframe_A", 7.42, 7.86, 2.05, 2.08, 0.02, 1.05, "M_Cafe_ArtFrame")
box("SM_Cafe_Aframe_B", 7.86, 7.89, 2.05, 2.44, 0.02, 1.05, "M_Cafe_ArtFrame")
box("SM_Cafe_Aframe_Board", 7.45, 7.84, 2.09, 2.40, 0.15, 0.95, "M_Cafe_Menu")
for i in range(3):
    box(f"SM_Cafe_AframeLine_{i+1}", 7.50, 7.79, 2.085, 2.09, 0.72 - i * 0.14, 0.775 - i * 0.14, "M_Cafe_Sign")

# ---------- 天花筒灯 4 个 ----------
for i, (cx, cy) in enumerate(((4.85, -1.70), (7.35, -1.70), (4.85, 1.45), (7.35, 1.45))):
    cyl(f"SM_Cafe_Downlight_{i+1}", cx, cy, 2.95, 2.97, 0.075, "M_Cafe_Sign")

# ---------- 灯光微调 ----------
for n, e in (("LGT_Cafe_01", 45), ("LGT_Cafe_02", 45), ("LGT_Cafe_03", 50), ("LGT_Cafe_Entry", 32)):
    ob = bpy.data.objects.get(n)
    if ob and ob.data:
        ob.data.energy = e

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ---------- 渲染 ----------
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 48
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


shoot("cafe_v4_01_门面", (6.10, 9.40, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_v4_02_门口向内", (6.15, 3.55, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_v4_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_v4_04_吧台", (5.35, 0.30, 1.60), (6.90, -2.50, 1.30), 32)
shoot("cafe_v4_05_座位区", (5.30, -0.90, 1.55), (6.60, 2.60, 1.15), 26)

bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
