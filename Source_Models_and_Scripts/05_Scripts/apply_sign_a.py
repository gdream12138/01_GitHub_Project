# 落地招牌方案 A：现有浅灰蓝灯箱 + 墨绿 "Store" 字
# 写入 便利店_Store.blend，并渲染确认图
import bpy, os, math, shutil
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
BACKUP = r"D:\CS423期末项目资源\01_Blender\_backup\便利店_Store_before_sign.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
FONT = r"C:\Windows\Fonts\bahnschrift.ttf"

os.makedirs(os.path.dirname(BACKUP), exist_ok=True)
if not os.path.exists(BACKUP):
    shutil.copy2(BLEND, BACKUP)
    print("backup ->", BACKUP)

bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

# 清掉可能存在的旧字（可重复执行）
old = bpy.data.objects.get("SM_Facade_SignText")
if old:
    bpy.data.objects.remove(old, do_unlink=True)
    print("旧字已移除")

# ---------- 建 "Store" 字 ----------
font = bpy.data.fonts.load(FONT)
cu = bpy.data.curves.new("StoreText_c", type='FONT')
cu.body = "Store"
cu.font = font
cu.size = 0.5
cu.align_x = 'CENTER'
cu.align_y = 'CENTER'
cu.extrude = 0.004
cu.resolution_u = 8
ob = bpy.data.objects.new("SM_Facade_SignText", cu)
sc.collection.objects.link(ob)
ob.rotation_euler = (math.radians(90), 0, math.radians(180))

bpy.context.view_layer.objects.active = ob
ob.select_set(True)
bpy.ops.object.convert(target='MESH')
bpy.context.view_layer.update()

TARGET_W = 1.14
s = TARGET_W / max(ob.dimensions.x, 1e-6)
ob.scale = (s, s, s)
bpy.context.view_layer.update()
ob.location = (-0.44, 3.246, 2.52)
print(f"字已建好：宽 {ob.dimensions.x:.3f} 高 {ob.dimensions.z:.3f} 位置 {tuple(round(v,3) for v in ob.location)}")

# 字材质（墨绿，不发光）
mat = bpy.data.materials.get("M_Facade_SignText")
if mat is None:
    mat = bpy.data.materials.new("M_Facade_SignText")
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out_n = nt.nodes.new("ShaderNodeOutputMaterial"); out_n.location = (400, 0)
bsdf_n = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf_n.location = (100, 0)
nt.links.new(bsdf_n.outputs["BSDF"], out_n.inputs["Surface"])
bsdf_n.inputs["Base Color"].default_value = (0.020, 0.290, 0.270, 1.0)
bsdf_n.inputs["Roughness"].default_value = 0.45
bsdf_n.inputs["Metallic"].default_value = 0.0
bsdf_n.inputs["Emission Strength"].default_value = 0.0
ob.data.materials.clear()
ob.data.materials.append(mat)

# ---------- 灯箱与标记亮度（方案 A 的取值）----------
def bsdf_of(n):
    return next(x for x in bpy.data.materials[n].node_tree.nodes if x.type == 'BSDF_PRINCIPLED')

sb = bsdf_of("M_Facade_Sign")
sb.inputs["Base Color"].default_value = (0.90, 0.94, 1.00, 1.0)
sb.inputs["Emission Color"].default_value = (0.72, 0.86, 1.00, 1.0)
sb.inputs["Emission Strength"].default_value = 3.6
sb.inputs["Roughness"].default_value = 0.28

lb = bsdf_of("M_Facade_Logo")
lb.inputs["Emission Strength"].default_value = 1.4
print("灯箱亮度 3.6 / 标记 1.4")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved", BLEND)

# ---------- 渲染确认图 ----------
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

bg = next((n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg:
    bg.inputs["Color"].default_value = (0.035, 0.045, 0.07, 1.0)
    bg.inputs["Strength"].default_value = 3.0

ld = bpy.data.lights.new("SignPrev", type='AREA')
ld.energy = 260
ld.size = 3.0
ld.color = (1.0, 0.93, 0.82)
lamp = bpy.data.objects.new("SignPrev", ld)
sc.collection.objects.link(lamp)
lamp.location = (0.6, 8.6, 3.4)
lamp.rotation_euler = (math.radians(-58), 0, math.radians(6))

cam_d = bpy.data.cameras.new("TmpCamA_d")
cam = bpy.data.objects.new("TmpCamA", cam_d)
sc.collection.objects.link(cam)
sc.camera = cam


def shoot(name, loc, look, lens):
    cam_d.lens = lens
    cam.location = loc
    d = np.array(look) - np.array(loc)
    cam.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", name)


shoot("sign_A_final_01_正对", (-0.90, 10.6, 2.05), (-0.90, 3.15, 2.30), 42)
shoot("sign_A_final_02_门口抬头", (-0.90, 5.60, 1.62), (-0.90, 3.15, 2.55), 30)
shoot("sign_A_final_03_街道斜看", (5.60, 8.20, 1.95), (-0.60, 3.15, 2.15), 40)

bpy.data.objects.remove(cam, do_unlink=True)
bpy.data.objects.remove(lamp, do_unlink=True)
print("DONE（临时相机已移除，未再保存）")
