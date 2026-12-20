# -*- coding: utf-8 -*-
"""
CS423 便利店 —— 收银台精修 v2
在 v1 结构上补细节：木条饰面、品牌灯箱、POS 屏框 + 键盘、倾斜读卡器、后挡板、边角倒角
只替换 SM_Counter / SM_POS / SM_CustDisplay / SM_CardReader / SM_Printer / SM_Scanner 开头的物体
运行：blender.exe -b -P build_counter.py
"""
import bpy
import bmesh
import os
import math
import json
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
PREVIEW_DIR = r"D:\CS423期末项目资源\06_Preview"

# ----------------------------------------------------------------------------
# 0. 尺寸（外轮廓与 blockout 一致）
# ----------------------------------------------------------------------------
CX, CY = 2.75, 1.60
BODY_W, BODY_D = 0.58, 1.96
BASE_H = 0.90
TOP_H = 0.05
TOP_W, TOP_D = 0.70, 2.10
KICK_H = 0.10
HIGH_Z = BASE_H + TOP_H          # 0.95

bpy.ops.wm.open_mainfile(filepath=BLEND)
scene = bpy.context.scene

PREFIXES = ["SM_Counter", "SM_Register", "SM_POS", "SM_Checkout", "SM_CardReader",
            "SM_Printer", "SM_Scanner", "SM_CustDisplay"]
for obj in list(bpy.data.objects):
    if any(obj.name.startswith(p) for p in PREFIXES):
        bpy.data.objects.remove(obj, do_unlink=True)

coll = bpy.data.collections.get("COL_Fixtures")
if coll is None:
    coll = bpy.data.collections.new("COL_Fixtures")
    scene.collection.children.link(coll)


# ----------------------------------------------------------------------------
# 1. 工具
# ----------------------------------------------------------------------------
def set_socket(bsdf, identifier, value):
    sock = bsdf.inputs.get(identifier)
    if sock is not None:
        sock.default_value = value


def get_material(name, color, roughness=0.6, metallic=0.0,
                 emission=None, emission_strength=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
    bsdf = next((n for n in mat.node_tree.nodes
                 if n.bl_idname == "ShaderNodeBsdfPrincipled"), None)
    set_socket(bsdf, "Base Color", (*color, 1.0))
    set_socket(bsdf, "Roughness", roughness)
    set_socket(bsdf, "Metallic", metallic)
    if emission is not None:
        set_socket(bsdf, "Emission Color", (*emission, 1.0))
        set_socket(bsdf, "Emission Strength", emission_strength)
    return mat


def add_box_object(name, boxes, loc, mat=None, bevel=0.0):
    verts, faces = [], []
    for (x0, x1, y0, y1, z0, z1) in boxes:
        b = len(verts)
        verts += [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                  (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        faces += [(b + 0, b + 3, b + 2, b + 1),
                  (b + 4, b + 5, b + 6, b + 7),
                  (b + 0, b + 1, b + 5, b + 4),
                  (b + 1, b + 2, b + 6, b + 5),
                  (b + 2, b + 3, b + 7, b + 6),
                  (b + 3, b + 0, b + 4, b + 7)]

    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    coll.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)

    if bevel > 0.0:
        mod = obj.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = 'ANGLE'
        mod.angle_limit = math.radians(40)

    return obj


def box(w, d, h, cx, cy, z0=0.0):
    return (cx - w / 2, cx + w / 2, cy - d / 2, cy + d / 2, z0, z0 + h)


# ----------------------------------------------------------------------------
# 2. 材质
# ----------------------------------------------------------------------------
M_BODY = get_material("M_Counter_Body", (0.72, 0.70, 0.66), roughness=0.45)
M_DARK = get_material("M_Counter_Shadow", (0.05, 0.05, 0.06), roughness=0.6)
M_TOP = get_material("M_Counter_Top", (0.055, 0.06, 0.075), roughness=0.34, metallic=0.05)
M_ACCENT = get_material("M_Counter_Accent", (0.02, 0.26, 0.24), roughness=0.4)
M_INSET = get_material("M_Counter_Inset", (0.62, 0.60, 0.57), roughness=0.7)
M_WOOD = get_material("M_Counter_Wood", (0.26, 0.13, 0.07), roughness=0.45)
M_DEV = get_material("M_POS_Device", (0.035, 0.038, 0.045), roughness=0.28, metallic=0.35)
M_KEY = get_material("M_POS_Key", (0.16, 0.17, 0.18), roughness=0.5)
M_SCREEN = get_material("M_POS_Screen", (0.02, 0.04, 0.08), roughness=0.1,
                        emission=(0.22, 0.55, 1.00), emission_strength=3.0)
M_LED = get_material("M_POS_Led", (0.05, 0.30, 0.12), roughness=0.3,
                     emission=(0.20, 1.00, 0.40), emission_strength=3.0)
M_SIGN = get_material("M_Counter_SignBox", (0.90, 0.94, 1.00), roughness=0.3,
                      emission=(0.72, 0.86, 1.00), emission_strength=1.1)
M_UI = get_material("M_POS_Ui", (0.85, 0.92, 1.00), roughness=0.4,
                    emission=(0.80, 0.92, 1.00), emission_strength=1.4)

# ----------------------------------------------------------------------------
# 3. 柜体
# ----------------------------------------------------------------------------
add_box_object("SM_Counter_Kick", [box(0.50, 1.86, KICK_H, 0, 0)],
               (CX, CY, 0.0), M_DARK)

add_box_object("SM_Counter_Body", [box(BODY_W, BODY_D, BASE_H - KICK_H, 0, 0)],
               (CX, CY, KICK_H), M_BODY, bevel=0.006)

add_box_object("SM_Counter_Top", [box(TOP_W, TOP_D, TOP_H, 0, 0)],
               (CX, CY, BASE_H), M_TOP, bevel=0.010)

face_x = CX - BODY_W / 2 - 0.004

# 品牌色腰带（全长）
add_box_object("SM_Counter_Accent", [box(0.012, BODY_D - 0.06, 0.075, 0, 0)],
               (face_x, CY, 0.775), M_ACCENT)

# 左段：竖向木条饰面（9 根，铺满左半）
slat_w, gap = 0.044, 0.084
for i in range(9):
    y = 0.62 + i * gap
    add_box_object("SM_Counter_Slat_%02d" % (i + 1),
                   [box(0.014, slat_w, 0.52, 0, 0)],
                   (face_x - 0.003, y, 0.20), M_WOOD, bevel=0.003)

# 右段：发光灯箱（品牌标记）+ 外框
add_box_object("SM_Counter_SignFrame", [box(0.016, 0.74, 0.34, 0, 0)],
               (face_x - 0.002, 1.95, 0.29), M_ACCENT, bevel=0.004)
add_box_object("SM_Counter_Sign", [box(0.006, 0.68, 0.28, 0, 0)],
               (face_x - 0.012, 1.95, 0.32), M_SIGN)

# 灯箱里的品牌标记：方块 + 两条横杠
add_box_object("SM_Counter_Logo", [box(0.005, 0.085, 0.085, 0, 0)],
               (face_x - 0.017, 1.83, 0.40), M_ACCENT)
add_box_object("SM_Counter_LogoBar_01", [box(0.005, 0.22, 0.020, 0, 0)],
               (face_x - 0.017, 2.04, 0.44), M_ACCENT)
add_box_object("SM_Counter_LogoBar_02", [box(0.005, 0.160, 0.018, 0, 0)],
               (face_x - 0.017, 2.01, 0.395), M_ACCENT)

# 台面前沿金属压条
add_box_object("SM_Counter_Trim", [box(0.024, TOP_D, 0.014, 0, 0)],
               (CX - TOP_W / 2 + 0.012, CY, BASE_H - 0.008), M_DEV)

# 店员侧后挡板（遮住线缆，从侧面看更完整）
add_box_object("SM_Counter_BackPanel", [box(0.02, BODY_D - 0.02, 0.14, 0, 0)],
               (CX + BODY_W / 2 + 0.005, CY, BASE_H - 0.16), M_DARK)

# ----------------------------------------------------------------------------
# 4. 台面设备
# ----------------------------------------------------------------------------
# --- POS 屏（框 + 屏面，同一原点整体后倾 10°）---
pos_o = Vector((CX + 0.10, CY + 0.58, HIGH_Z + 0.23))
frame = add_box_object("SM_POS_Screen", [box(0.05, 0.34, 0.25, 0, 0)],
                       pos_o, M_DEV, bevel=0.006)
face = add_box_object("SM_POS_ScreenFace", [(0.026, 0.031, -0.145, 0.145, 0.018, 0.232)],
                      pos_o, M_SCREEN)

# 屏幕里的简易界面：顶栏 + 三行条目 + 一个按钮块
ui = [
    (0.031, 0.033, -0.135, 0.135, 0.200, 0.224),
    (0.031, 0.033, -0.135, -0.020, 0.160, 0.182),
    (0.031, 0.033, 0.020, 0.135, 0.160, 0.182),
    (0.031, 0.033, -0.135, -0.030, 0.118, 0.140),
    (0.031, 0.033, -0.135, -0.060, 0.076, 0.098),
    (0.031, 0.033, 0.045, 0.135, 0.045, 0.092),
]
uiface = add_box_object("SM_POS_ScreenUI", ui, pos_o, M_UI)
frame.rotation_euler = (0.0, math.radians(10), 0.0)
face.rotation_euler = (0.0, math.radians(10), 0.0)
uiface.rotation_euler = (0.0, math.radians(10), 0.0)

add_box_object("SM_POS_Base", [box(0.26, 0.24, 0.028, 0, 0)],
               (CX + 0.10, CY + 0.58, HIGH_Z), M_DEV, bevel=0.004)
add_box_object("SM_POS_Stand", [box(0.065, 0.065, 0.21, 0, 0)],
               (CX + 0.10, CY + 0.58, HIGH_Z + 0.028), M_DEV)

# --- 键盘 / 称重台（底座 + 6x4 按键）---
kb_x, kb_y = CX + 0.02, CY - 0.42
add_box_object("SM_POS_Keypad", [box(0.34, 0.23, 0.026, 0, 0)],
               (kb_x, kb_y, HIGH_Z), M_DEV, bevel=0.003)
keys = []
for r in range(4):
    for c in range(6):
        kx = -0.12 + c * 0.048
        ky = -0.075 + r * 0.05
        keys.append((kx - 0.019, kx + 0.019, ky - 0.017, ky + 0.017, 0.0, 0.009))
add_box_object("SM_POS_Keys", keys, (kb_x, kb_y, HIGH_Z + 0.026), M_KEY)

# --- 客显（朝顾客）---
cd_o = Vector((CX - 0.17, CY + 0.58, HIGH_Z + 0.05))
add_box_object("SM_CustDisplay_Stand", [box(0.05, 0.10, 0.05, 0, 0)],
               (CX - 0.17, CY + 0.58, HIGH_Z), M_DEV)
body = add_box_object("SM_CustDisplay_Body", [box(0.04, 0.20, 0.14, 0, 0)],
                      cd_o, M_DEV, bevel=0.005)
cface = add_box_object("SM_CustDisplay_Face", [(-0.028, -0.022, -0.070, 0.070, 0.022, 0.102)],
                       cd_o, M_SCREEN)
cui = add_box_object("SM_CustDisplay_Ui", [
    (-0.032, -0.029, -0.058, 0.058, 0.070, 0.088),
    (-0.032, -0.029, -0.058, 0.010, 0.046, 0.062),
    (-0.032, -0.029, -0.058, 0.030, 0.030, 0.044),
], cd_o, M_UI)
for o in (body, cface, cui):
    o.rotation_euler = (0.0, math.radians(-12), 0.0)

# --- 读卡器（顾客侧，整体前倾 12°）---
cr_o = Vector((CX - 0.19, CY - 0.62, HIGH_Z))
addle = add_box_object("SM_CardReader_Body", [box(0.14, 0.11, 0.034, 0, 0)],
                       cr_o, M_DEV, bevel=0.004)
addled = add_box_object("SM_CardReader_Led", [(-0.055, -0.045, -0.05, -0.042, 0.034, 0.040)],
                        cr_o, M_LED)
for o in (addle, addled):
    o.rotation_euler = (0.0, math.radians(12), 0.0)

# --- 小票打印机（含出纸）---
pr_x, pr_y = CX + 0.09, CY + 0.02
add_box_object("SM_Printer_Body", [box(0.18, 0.22, 0.10, 0, 0)],
               (pr_x, pr_y, HIGH_Z), M_DEV, bevel=0.005)
add_box_object("SM_Printer_Slot", [box(0.14, 0.012, 0.010, 0, 0)],
               (pr_x, pr_y - 0.105, HIGH_Z + 0.082), M_KEY)
add_box_object("SM_Printer_Paper", [box(0.128, 0.006, 0.055, 0, 0)],
               (pr_x, pr_y - 0.108, HIGH_Z + 0.086), M_BODY)

# --- 扫码枪 + 枪座 ---
sc_x, sc_y = CX + 0.13, CY - 0.75
add_box_object("SM_Scanner_Cradle", [box(0.075, 0.12, 0.06, 0, 0)],
               (sc_x, sc_y, HIGH_Z), M_DEV, bevel=0.004)
add_box_object("SM_Scanner_Body", [box(0.05, 0.165, 0.05, 0, 0)],
               (sc_x, sc_y - 0.015, HIGH_Z + 0.055), M_DEV, bevel=0.006)
add_box_object("SM_Scanner_Tip", [box(0.032, 0.022, 0.032, 0, 0)],
               (sc_x, sc_y - 0.098, HIGH_Z + 0.062), M_LED)

# ----------------------------------------------------------------------------
# 5. 相机 + 一盏柜台顶光
# ----------------------------------------------------------------------------
COL_CAM = bpy.data.collections.get("COL_Cameras")
if COL_CAM is None:
    COL_CAM = bpy.data.collections.new("COL_Cameras")
    scene.collection.children.link(COL_CAM)

COL_LGT = bpy.data.collections.get("COL_Lights")
if COL_LGT is None:
    COL_LGT = bpy.data.collections.new("COL_Lights")
    scene.collection.children.link(COL_LGT)

old_light = bpy.data.objects.get("LGT_Counter_Area")
if old_light:
    bpy.data.objects.remove(old_light, do_unlink=True)
ld = bpy.data.lights.new("LGT_Counter_Area", type='AREA')
ld.shape = 'RECTANGLE'
ld.size, ld.size_y = 1.6, 1.0
ld.energy = 120.0
ld.color = (1.0, 0.95, 0.88)
lo = bpy.data.objects.new("LGT_Counter_Area", ld)
lo.location = (2.35, 1.60, 2.45)
lo.rotation_euler = (0.0, 0.0, 0.0)
lo.visible_camera = False
COL_LGT.objects.link(lo)


def add_camera(name, loc, target, lens=35.0):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    data = bpy.data.cameras.new(name)
    data.lens = lens
    cam = bpy.data.objects.new(name, data)
    cam.location = Vector(loc)
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    COL_CAM.objects.link(cam)
    return cam


add_camera("CAM_Counter_Close", (1.58, 0.50, 1.46), (2.74, 1.55, 0.96), lens=30.0)
add_camera("CAM_Counter_Staff", (3.52, 2.85, 1.62), (2.64, 1.34, 0.98), lens=24.0)

# ----------------------------------------------------------------------------
# 6. 渲染
# ----------------------------------------------------------------------------
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 40
scene.cycles.use_denoising = True
scene.cycles.denoiser = 'OPENIMAGEDENOISE'
scene.cycles.max_bounces = 6
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
try:
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = -1.2
except Exception:
    pass

for cam_name, filename in [("CAM_Counter_Close", "counter_01_近景.png"),
                           ("CAM_Counter_Staff", "counter_02_店员视角.png")]:
    cam_obj = bpy.data.objects.get(cam_name)
    if cam_obj is None:
        continue
    scene.camera = cam_obj
    scene.render.resolution_x = 1500
    scene.render.resolution_y = 950
    scene.render.filepath = os.path.join(PREVIEW_DIR, filename)
    bpy.ops.render.render(write_still=True)

# ----------------------------------------------------------------------------
# 7. 保存 + 清单
# ----------------------------------------------------------------------------
scene.camera = bpy.data.objects.get("CAM_Checkout") or bpy.data.objects.get("CAM_Counter_Front")
bpy.ops.wm.save_as_mainfile(filepath=BLEND)

new_objs = [o for o in bpy.data.objects if o.type == 'MESH' and any(o.name.startswith(p) for p in PREFIXES)]
summary = {
    "objects": len(new_objs),
    "triangles": sum(len(o.data.polygons) * 2 for o in new_objs),
    "counter_height": HIGH_Z,
}
print("COUNTER_SUMMARY_JSON " + json.dumps(summary, ensure_ascii=False))
