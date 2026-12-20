# 便利店招牌方案对比：在现有 SM_Facade_Sign 灯箱上做 "Store" 字
# 只渲染对比图，不写回 blend
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
FONT = r"C:\Windows\Fonts\bahnschrift.ttf"

bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

# ---------- 1) 文字 "Store" ----------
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
ob.rotation_mode = 'XYZ'
ob.rotation_euler = (math.radians(90), 0, math.radians(180))

bpy.context.view_layer.objects.active = ob
ob.select_set(True)
bpy.ops.object.convert(target='MESH')
bpy.context.view_layer.update()

TARGET_W = 1.28
dim = ob.dimensions
s = TARGET_W / max(dim.x, 1e-6)
ob.scale = (s, s, s)
bpy.context.view_layer.update()
dim2 = ob.dimensions
print(f"文字尺寸: 原始 {dim.x:.3f}x{dim.y:.3f}x{dim.z:.3f} -> 缩放{s:.3f} -> {dim2.x:.3f}x{dim2.y:.3f}x{dim2.z:.3f}")

TEXT_X = -0.38
TEXT_Z = 2.52
ob.location = (TEXT_X, 3.246, TEXT_Z)

# 文字材质
mt = bpy.data.materials.new("M_Facade_SignText")
mt.use_nodes = True
nt = mt.node_tree
nt.nodes.clear()
o1 = nt.nodes.new("ShaderNodeOutputMaterial")
b1 = nt.nodes.new("ShaderNodeBsdfPrincipled")
nt.links.new(b1.outputs["BSDF"], o1.inputs["Surface"])
ob.data.materials.append(mt)


def bsdf_of(matname):
    m = bpy.data.materials[matname]
    return next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')


sign_b = bsdf_of("M_Facade_Sign")
logo_b = bsdf_of("M_Facade_Logo")


def set_pbr(b, base, emit=(0, 0, 0, 1), estr=0.0, rough=0.35):
    b.inputs["Base Color"].default_value = base
    b.inputs["Emission Color"].default_value = emit
    b.inputs["Emission Strength"].default_value = estr
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = 0.0


# ---------- 2) 渲染前环境（仅预览用，不保存）----------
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

world = sc.world
bg = next((n for n in world.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg:
    bg.inputs["Color"].default_value = (0.035, 0.045, 0.07, 1.0)
    bg.inputs["Strength"].default_value = 3.0

ld = bpy.data.lights.new("SignPreview_Street", type='AREA')
ld.energy = 260
ld.size = 3.0
ld.color = (1.0, 0.93, 0.82)
lamp = bpy.data.objects.new("SignPreview_Street", ld)
sc.collection.objects.link(lamp)
lamp.location = (1.2, 8.6, 3.6)
lamp.rotation_euler = (math.radians(-58), 0, math.radians(8))


def shoot(name, loc, look, lens):
    cd = bpy.data.cameras.new("TmpCam_d")
    cd.lens = lens
    cam = bpy.data.objects.new("TmpCam", cd)
    sc.collection.objects.link(cam)
    cam.location = loc
    d = np.array(look) - np.array(loc)
    cam.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    print("rendered", name)


# ---------- 3) 三方案 ----------
# A：保留现有浅灰蓝灯箱，墨绿字（不发光）
def scheme_A():
    set_pbr(sign_b, (0.90, 0.94, 1.00, 1), emit=(0.70, 0.84, 1.00, 1), estr=1.8, rough=0.30)
    set_pbr(logo_b, (0.020, 0.300, 0.280, 1), emit=(0.05, 0.55, 0.50, 1), estr=1.2, rough=0.35)
    set_pbr(b1, (0.020, 0.290, 0.270, 1), emit=(0, 0, 0, 1), estr=0.0, rough=0.45)


# B：深灰底灯箱 + 白色发光字/标记
def scheme_B():
    set_pbr(sign_b, (0.085, 0.095, 0.105, 1), emit=(0, 0, 0, 1), estr=0.0, rough=0.42)
    set_pbr(logo_b, (0.85, 0.95, 1.00, 1), emit=(0.85, 0.95, 1.00, 1), estr=3.2, rough=0.30)
    set_pbr(b1, (0.88, 0.96, 1.00, 1), emit=(0.88, 0.96, 1.00, 1), estr=3.6, rough=0.30)


# C：品牌绿灯箱 + 白色发光字
def scheme_C():
    set_pbr(sign_b, (0.030, 0.360, 0.310, 1), emit=(0.030, 0.40, 0.34, 1), estr=1.1, rough=0.32)
    set_pbr(logo_b, (0.92, 0.98, 1.00, 1), emit=(0.90, 0.97, 1.00, 1), estr=2.2, rough=0.30)
    set_pbr(b1, (0.94, 0.99, 1.00, 1), emit=(0.92, 0.98, 1.00, 1), estr=3.0, rough=0.30)


FACE = (0.0, 11.0, 1.90)
FACE_LOOK = (-0.90, 3.15, 1.90)
CLOSE = (-0.55, 6.70, 2.30)
CLOSE_LOOK = (-0.55, 3.20, 2.50)

for tag, fn in (("A", scheme_A), ("B", scheme_B), ("C", scheme_C)):
    fn()
    shoot(f"sign_{tag}_01_正对", FACE, FACE_LOOK, 38)
    shoot(f"sign_{tag}_02_近景", CLOSE, CLOSE_LOOK, 55)

bpy.data.objects.remove(lamp, do_unlink=True)
print("DONE（未保存 blend）")
