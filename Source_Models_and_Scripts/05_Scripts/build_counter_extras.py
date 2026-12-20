# -*- coding: utf-8 -*-
"""
CS423 便利店 —— 收银台配件（第 8 轮迭代，v3）
补：垃圾桶、塑料袋挂架、口香糖陈列架、员工凳
v3 修正点：
  · 垃圾桶加粗压低（r 0.175 / 高 0.44），顶口挖深、内袋更暗
  · 口香糖架去掉原先那块压住整个架身的大顶盖
  · 塑料袋改有厚度的袋形（顶部薄、底部厚），不再像白纸板
  · 员工凳抬到 0.60 m（原来 0.45 太矮），段数 24 减少棱感
  · 员工侧相机退回墙内，避免穿墙黑角
运行：blender.exe -b -P build_counter_extras.py
"""
import bpy
import bmesh
import os
import math
import json
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
PREVIEW_DIR = r"D:\CS423期末项目资源\06_Preview"

CX, CY = 2.75, 1.60
BODY_W, BODY_D = 0.58, 1.96
HIGH_Z = 0.95
FACE_X = CX - BODY_W / 2          # 2.46 顾客侧柜面
END_Y = CY - BODY_D / 2           # 0.62 柜体朝店内深处的端面

bpy.ops.wm.open_mainfile(filepath=BLEND)
scene = bpy.context.scene

PREFIXES = ["SM_Bin_", "SM_BagRack", "SM_Bag_", "SM_GumRack", "SM_Gum_",
            "PROP_GUM_", "SM_Stool_", "SM_Basket_Pile_", "SM_Basket_Stack"]
for obj in list(bpy.data.objects):
    if any(obj.name.startswith(p) for p in PREFIXES):
        bpy.data.objects.remove(obj, do_unlink=True)

coll = bpy.data.collections.get("COL_Fixtures")
if coll is None:
    coll = bpy.data.collections.new("COL_Fixtures")
    scene.collection.children.link(coll)


# ---------------------------------------------------------------- 工具
def set_socket(bsdf, identifier, value):
    sock = bsdf.inputs.get(identifier)
    if sock is not None:
        sock.default_value = value


def get_material(name, color, roughness=0.6, metallic=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
    bsdf = next((n for n in mat.node_tree.nodes
                 if n.bl_idname == "ShaderNodeBsdfPrincipled"), None)
    set_socket(bsdf, "Base Color", (*color, 1.0))
    set_socket(bsdf, "Roughness", roughness)
    set_socket(bsdf, "Metallic", metallic)
    return mat


def _finish(name, verts, faces, loc, mat, bevel=0.0):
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
    return _finish(name, verts, faces, loc, mat, bevel)


def box(w, d, h, cx, cy, z0=0.0):
    return (cx - w / 2, cx + w / 2, cy - d / 2, cy + d / 2, z0, z0 + h)


def add_rot_box(name, w, d, h, loc, mat, rx=0.0, ry=0.0, rz=0.0, bevel=0.0):
    """单块盒体，可绕自身中心旋转（用来做篮筐外扩的斜壁）"""
    o = add_box_object(name, [box(w, d, h, 0, 0)], loc, mat, bevel)
    o.rotation_euler = (rx, ry, rz)
    return o


def parent_keep_world(child, parent):
    """父化后保持世界位置：先把父的 matrix_world 刷新到最新，再回写子对象矩阵"""
    bpy.context.view_layer.update()
    mw = child.matrix_world.copy()
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()
    child.matrix_world = mw
    bpy.context.view_layer.update()


def add_basket_shell(name, w0, d0, w1, d1, z0, z1, t, loc, mat):
    """购物篮筒身：上宽下窄的方锥形壳，四角天然闭合（没有拼板缝）"""
    hw0, hd0, hw1, hd1 = w0 / 2, d0 / 2, w1 / 2, d1 / 2
    verts = [
        (-hw0, -hd0, z0), (hw0, -hd0, z0), (hw0, hd0, z0), (-hw0, hd0, z0),
        (-hw1, -hd1, z1), (hw1, -hd1, z1), (hw1, hd1, z1), (-hw1, hd1, z1),
        (-hw0 + t, -hd0 + t, z0 + t), (hw0 - t, -hd0 + t, z0 + t),
        (hw0 - t, hd0 - t, z0 + t), (-hw0 + t, hd0 - t, z0 + t),
        (-hw1 + t, -hd1 + t, z1), (hw1 - t, -hd1 + t, z1),
        (hw1 - t, hd1 - t, z1), (-hw1 + t, hd1 - t, z1),
    ]
    faces = [
        (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7),        # 外壁
        (8, 12, 13, 9), (9, 13, 14, 10), (10, 14, 15, 11), (11, 15, 12, 8),  # 内壁
        (4, 5, 13, 12), (5, 6, 14, 13), (6, 7, 15, 14), (7, 4, 12, 15),      # 口沿
    ]
    return _finish(name, verts, faces, loc, mat)


def add_cyl(name, r, z0, z1, segs, loc, mat):
    verts, faces = [], []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        c, s = math.cos(a), math.sin(a)
        verts += [(r * c, r * s, z0), (r * c, r * s, z1)]
    for i in range(segs):
        j = (i + 1) % segs
        faces.append((i * 2, j * 2, j * 2 + 1, i * 2 + 1))
    top = len(verts); verts.append((0.0, 0.0, z1))
    bot = len(verts); verts.append((0.0, 0.0, z0))
    for i in range(segs):
        j = (i + 1) % segs
        faces.append((top, i * 2 + 1, j * 2 + 1))
        faces.append((bot, j * 2, i * 2))
    return _finish(name, verts, faces, loc, mat)


def add_tube(name, r_out, r_in, z0, z1, segs, loc, mat):
    verts, faces = [], []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        c, s = math.cos(a), math.sin(a)
        verts += [(r_out * c, r_out * s, z0), (r_out * c, r_out * s, z1),
                  (r_in * c, r_in * s, z0), (r_in * c, r_in * s, z1)]
    for i in range(segs):
        j = (i + 1) % segs
        b0, b1 = i * 4, j * 4
        faces += [(b0 + 0, b1 + 0, b1 + 1, b0 + 1),
                  (b0 + 2, b0 + 3, b1 + 3, b1 + 2),
                  (b0 + 1, b1 + 1, b1 + 3, b0 + 3),
                  (b0 + 0, b0 + 2, b1 + 2, b1 + 0)]
    return _finish(name, verts, faces, loc, mat)


def add_bag_body(name, half_w_top, half_w_bot, half_t_top, half_t_bot,
                 z0, z1, loc, mat):
    """有体积的袋身：顶部窄而薄、底部宽而厚"""
    verts = [
        (-half_w_top, -half_t_top, z1), (half_w_top, -half_t_top, z1),
        (half_w_bot, -half_t_bot, z0), (-half_w_bot, -half_t_bot, z0),
        (-half_w_top, half_t_top, z1), (half_w_top, half_t_top, z1),
        (half_w_bot, half_t_bot, z0), (-half_w_bot, half_t_bot, z0),
    ]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7),
             (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return _finish(name, verts, faces, loc, mat)


# ---------------------------------------------------------------- 材质
M_BIN = get_material("M_Bin_Body", (0.155, 0.165, 0.185), roughness=0.44)
M_BIN_LID = get_material("M_Bin_Lid", (0.68, 0.70, 0.72), roughness=0.26, metallic=0.70)
M_BIN_LINER = get_material("M_Bin_Liner", (0.035, 0.038, 0.045), roughness=0.85)
M_RACK = get_material("M_BagRack_Metal", (0.56, 0.57, 0.59), roughness=0.30, metallic=0.60)
M_BAG = get_material("M_Bag_Plastic", (0.92, 0.93, 0.945), roughness=0.68)
M_GUM_RACK = get_material("M_GumRack_Body", (0.60, 0.61, 0.63), roughness=0.45)
M_BAG_FOLD = get_material("M_Bag_Fold", (0.80, 0.81, 0.835), roughness=0.75)
M_STOOL = get_material("M_Stool", (0.12, 0.13, 0.15), roughness=0.55)

M_GUM = [
    get_material("M_Gum_01", (0.66, 0.08, 0.13), roughness=0.38),
    get_material("M_Gum_02", (0.08, 0.36, 0.66), roughness=0.38),
    get_material("M_Gum_03", (0.88, 0.66, 0.08), roughness=0.38),
    get_material("M_Gum_04", (0.10, 0.48, 0.28), roughness=0.38),
    get_material("M_Gum_05", (0.80, 0.30, 0.08), roughness=0.38),
    get_material("M_Gum_06", (0.50, 0.18, 0.58), roughness=0.38),
]
M_GUM_LID = get_material("M_Gum_Lid", (0.96, 0.96, 0.955), roughness=0.30)
M_GUM_LABEL = get_material("M_Gum_Label", (0.965, 0.965, 0.955), roughness=0.44)
M_GUM_INK = get_material("M_Gum_Ink", (0.055, 0.055, 0.065), roughness=0.55)
M_BASKET = get_material("M_Basket", (0.20, 0.35, 0.55), roughness=0.55)
M_BASKET_DARK = get_material("M_Basket_Dark", (0.13, 0.24, 0.40), roughness=0.50)

# ---------------------------------------------------------------- 3. 垃圾桶
# 放店员侧（柜台背后、靠右墙的角落），顾客侧看不到；只给柜员用
BIN_X, BIN_Y = 3.66, 1.12
BIN_R, BIN_H = 0.175, 0.440

add_cyl("SM_Bin_Liner", BIN_R - 0.011, 0.022, BIN_H - 0.075, 20,
        (BIN_X, BIN_Y, 0.0), M_BIN_LINER)
add_cyl("SM_Bin_Base", BIN_R, 0.0, 0.020, 20, (BIN_X, BIN_Y, 0.0), M_BIN)
add_tube("SM_Bin_Body", BIN_R, BIN_R - 0.014, 0.020, BIN_H, 20,
         (BIN_X, BIN_Y, 0.0), M_BIN)
# 顶口：宽金属环 + 深口（看到内袋）
add_tube("SM_Bin_Rim", BIN_R + 0.006, BIN_R - 0.020, BIN_H - 0.012, BIN_H + 0.018, 20,
         (BIN_X, BIN_Y, 0.0), M_BIN_LID)
add_tube("SM_Bin_Throat", BIN_R - 0.020, BIN_R - 0.030, BIN_H - 0.090, BIN_H - 0.012, 20,
         (BIN_X, BIN_Y, 0.0), M_BIN)

# ---------------------------------------------------------------- 4. 塑料袋挂架
RACK_Y = END_Y - 0.026
RACK_Z = 0.70
RACK_X0, RACK_X1 = CX - 0.30, CX + 0.30
HOOK_XS = (RACK_X0 + 0.075, CX, RACK_X1 - 0.075)

add_box_object("SM_BagRack_Bar", [box(0.024, 0.024, 0.022, 0, 0)],
               ((RACK_X0 + RACK_X1) / 2, RACK_Y, RACK_Z), M_RACK, bevel=0.004)
add_box_object("SM_BagRack_Bracket",
               [box(0.020, 0.055, 0.150, 0, 0),
                box(0.060, 0.020, 0.016, 0, 0, 0.150)],
               (CX, RACK_Y + 0.014, RACK_Z - 0.090), M_RACK, bevel=0.003)

for i, gx in enumerate(HOOK_XS, start=1):
    by = RACK_Y - 0.042
    add_box_object("SM_BagRack_Hook_%02d" % i, [box(0.014, 0.048, 0.014, 0, 0)],
                   (gx, RACK_Y - 0.020, RACK_Z - 0.010), M_RACK)
    # 袋口提手（两条细带）
    add_box_object("SM_Bag_%02d_Handle" % i, [
        box(0.009, 0.011, 0.068, -0.078, 0, 0.0),
        box(0.009, 0.011, 0.068, 0.078, 0, 0.0),
    ], (gx, by, RACK_Z - 0.076), M_BAG)
    # 袋身：顶窄薄 → 底宽厚
    add_bag_body("SM_Bag_%02d" % i, 0.092, 0.108, 0.015, 0.042,
                 RACK_Z - 0.380, RACK_Z - 0.070, (gx, by, 0.0), M_BAG)
    # 袋面竖褶（两条内凹细条，破掉白纸板感）
    for f_i, fx in enumerate((-0.044, 0.044), start=1):
        add_box_object("SM_Bag_%02d_Fold_%02d" % (i, f_i),
                       [box(0.007, 0.006, 0.250, 0, 0)],
                       (gx + fx, by - 0.036, RACK_Z - 0.330), M_BAG_FOLD)

# ---------------------------------------------------------------- 5. 口香糖架
GUM_CY = 1.62
GUM_WIDE = 0.340
GUM_FRONT = FACE_X + 0.008
GUM_DEEP = 0.100
GUM_MID = GUM_FRONT + GUM_DEEP / 2
TIER_Z = [0.972, 1.050, 1.128]
GUM_H = 0.054
GUM_D = 0.019
GUM_W = 0.052

add_box_object("SM_GumRack_Base", [box(GUM_DEEP, GUM_WIDE, 0.012, 0, 0)],
               (GUM_MID, GUM_CY, HIGH_Z), M_GUM_RACK, bevel=0.003)
for s, sy in (("L", GUM_CY - GUM_WIDE / 2 + 0.005), ("R", GUM_CY + GUM_WIDE / 2 - 0.005)):
    add_box_object("SM_GumRack_Side_%s" % s, [box(GUM_DEEP, 0.010, 0.215, 0, 0)],
                   (GUM_MID, sy, HIGH_Z + 0.012), M_GUM_RACK)
add_box_object("SM_GumRack_Back", [box(0.010, GUM_WIDE - 0.020, 0.165, 0, 0)],
               (GUM_FRONT + GUM_DEEP - 0.008, GUM_CY, HIGH_Z + 0.012), M_GUM_RACK)

for t_i, tz in enumerate(TIER_Z, start=1):
    add_box_object("SM_GumRack_Shelf_%02d" % t_i,
                   [box(GUM_DEEP - 0.008, GUM_WIDE - 0.020, 0.006, 0, 0)],
                   (GUM_MID - 0.002, GUM_CY, tz), M_GUM_RACK)
    add_box_object("SM_GumRack_Lip_%02d" % t_i,
                   [box(0.007, GUM_WIDE - 0.020, 0.009, 0, 0)],
                   (GUM_FRONT + 0.009, GUM_CY, tz + 0.004), M_GUM_RACK)

for t_i, tz in enumerate(TIER_Z, start=1):
    for c in range(5):
        serial = (t_i - 1) * 5 + c + 1
        gy = GUM_CY - 0.128 + c * 0.064
        mat = M_GUM[(t_i * 5 + c) % 6]
        base = (GUM_FRONT + 0.040, gy, tz + 0.006)
        root = "PROP_GUM_%02d" % serial

        # 盒体（带小圆角），作为整盒的父节点
        body = add_box_object(root, [box(GUM_D, GUM_W, GUM_H, 0, 0)],
                              base, mat, bevel=0.0018)

        kids = []
        # 顶盖（浅色，模拟翻盖压边）
        kids.append(add_box_object(root + "_Lid",
                                   [box(GUM_D + 0.0006, GUM_W - 0.0014, 0.011, 0, 0, GUM_H - 0.012)],
                                   base, M_GUM_LID, bevel=0.0008))
        # 正面白标签底（顾客站在 -x 侧，所以标签朝 -x）
        kids.append(add_box_object(root + "_Label",
                                   [box(0.0024, 0.044, 0.031, -GUM_D / 2, 0, 0.013)],
                                   base, M_GUM_LABEL))
        # 标签上部的品牌色带（跟盒体同色，压深一点）
        kids.append(add_box_object(root + "_Band",
                                   [box(0.0028, 0.044, 0.009, -GUM_D / 2, 0, 0.034)],
                                   base, mat))
        # 两条"文字"墨条
        kids.append(add_box_object(root + "_Ink1",
                                   [box(0.0030, 0.033, 0.0026, -GUM_D / 2, 0, 0.018)],
                                   base, M_GUM_INK))
        kids.append(add_box_object(root + "_Ink2",
                                   [box(0.0030, 0.027, 0.0020, -GUM_D / 2, 0, 0.0235)],
                                   base, M_GUM_INK))
        # 侧面条码：白底 + 两根黑条（放 -y 侧，从通道里能扫到）
        kids.append(add_box_object(root + "_Code",
                                   [box(0.013, 0.0026, 0.023, -0.0015, -GUM_W / 2, 0.009)],
                                   base, M_GUM_LABEL))
        kids.append(add_box_object(root + "_CodeBar",
                                   [box(0.0022, 0.0030, 0.021, -0.0060, -GUM_W / 2, 0.010),
                                    box(0.0016, 0.0030, 0.021, 0.0010, -GUM_W / 2, 0.010)],
                                   base, M_GUM_INK))

        for k in kids:
            parent_keep_world(k, body)

# ---------------------------------------------------------------- 5b. 门口右手边篮筐堆
# 位置沿用原来那个方块篮筐（店内靠前墙、进门右手侧），改成 4 个真实手篮往上叠
BASKET_X, BASKET_Y = -2.30, 2.50
BASKET_W, BASKET_D, BASKET_H = 0.380, 0.280, 0.200
BASKET_TILT = math.radians(9.0)
BASKET_STEP = 0.150
BASKET_COUNT = 4

for i in range(BASKET_COUNT):
    tag = "SM_Basket_Pile_%02d" % (i + 1)
    bz = i * BASKET_STEP
    z_rim = bz + BASKET_H - 0.010

    # 筒身（上宽下窄的方锥壳）
    add_basket_shell(tag + "_Shell", 0.340, 0.240, 0.430, 0.330,
                     0.0, BASKET_H, 0.010, (BASKET_X, BASKET_Y, bz), M_BASKET)
    # 底板
    add_box_object(tag + "_Base", [box(0.326, 0.226, 0.010, 0, 0)],
                   (BASKET_X, BASKET_Y, bz + 0.008), M_BASKET_DARK)
    # 口沿一圈（比筒口略宽，像真篮子的翻边）
    add_box_object(tag + "_Rim_F", [box(0.452, 0.014, 0.013, 0, 0)],
                   (BASKET_X, BASKET_Y - 0.165, z_rim := bz + BASKET_H - 0.010), M_BASKET_DARK, bevel=0.003)
    add_box_object(tag + "_Rim_B", [box(0.452, 0.014, 0.013, 0, 0)],
                   (BASKET_X, BASKET_Y + 0.165, z_rim), M_BASKET_DARK, bevel=0.003)
    add_box_object(tag + "_Rim_L", [box(0.014, 0.352, 0.013, 0, 0)],
                   (BASKET_X - 0.219, BASKET_Y, z_rim), M_BASKET_DARK, bevel=0.003)
    add_box_object(tag + "_Rim_R", [box(0.014, 0.352, 0.013, 0, 0)],
                   (BASKET_X + 0.219, BASKET_Y, z_rim), M_BASKET_DARK, bevel=0.003)
    # 两侧提手耳（短边各一个，略高，能穿手）
    add_box_object(tag + "_Handle_L", [box(0.018, 0.062, 0.088, 0, 0)],
                   (BASKET_X - 0.234, BASKET_Y, bz + 0.128), M_BASKET_DARK, bevel=0.005)
    add_box_object(tag + "_Handle_R", [box(0.018, 0.062, 0.088, 0, 0)],
                   (BASKET_X + 0.234, BASKET_Y, bz + 0.128), M_BASKET_DARK, bevel=0.005)
    # 两道横向加强筋（锥面按高度插值算出该高度的截面尺寸）
    for k, kz in enumerate((0.062, 0.124), start=1):
        kw = 0.340 + (0.430 - 0.340) * (kz / BASKET_H)
        kd = 0.240 + (0.330 - 0.240) * (kz / BASKET_H)
        add_box_object(tag + "_Rib%d_F" % k, [box(kw + 0.014, 0.007, 0.010, 0, 0)],
                       (BASKET_X, BASKET_Y - kd / 2, bz + kz), M_BASKET_DARK)
        add_box_object(tag + "_Rib%d_B" % k, [box(kw + 0.014, 0.007, 0.010, 0, 0)],
                       (BASKET_X, BASKET_Y + kd / 2, bz + kz), M_BASKET_DARK)
        add_box_object(tag + "_Rib%d_L" % k, [box(0.007, kd + 0.014, 0.010, 0, 0)],
                       (BASKET_X - kw / 2, BASKET_Y, bz + kz), M_BASKET_DARK)
        add_box_object(tag + "_Rib%d_R" % k, [box(0.007, kd + 0.014, 0.010, 0, 0)],
                       (BASKET_X + kw / 2, BASKET_Y, bz + kz), M_BASKET_DARK)

# ---------------------------------------------------------------- 6. 员工凳
STOOL_X, STOOL_Y, STOOL_H = 3.48, 1.80, 0.600
add_cyl("SM_Stool_Base", 0.160, 0.0, 0.028, 24, (STOOL_X, STOOL_Y, 0.0), M_STOOL)
add_tube("SM_Stool_Ring", 0.060, 0.030, 0.200, 0.230, 20, (STOOL_X, STOOL_Y, 0.0), M_STOOL)
add_cyl("SM_Stool_Pole", 0.030, 0.028, STOOL_H - 0.065, 20, (STOOL_X, STOOL_Y, 0.0), M_STOOL)
add_cyl("SM_Stool_Seat", 0.170, STOOL_H - 0.065, STOOL_H - 0.020, 24, (STOOL_X, STOOL_Y, 0.0), M_STOOL)
add_cyl("SM_Stool_Pad", 0.152, STOOL_H - 0.020, STOOL_H, 24, (STOOL_X, STOOL_Y, 0.0), M_BIN)

# ---------------------------------------------------------------- 7. 相机 + 渲染
COL_CAM = bpy.data.collections.get("COL_Cameras")
if COL_CAM is None:
    COL_CAM = bpy.data.collections.new("COL_Cameras")
    scene.collection.children.link(COL_CAM)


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


add_camera("CAM_Extras_End", (1.34, -0.70, 1.58), (2.44, 0.56, 0.55), lens=27.0)
add_camera("CAM_Extras_Top", (2.04, 1.30, 1.70), (2.50, 1.62, 1.06), lens=46.0)
add_camera("CAM_Extras_Staff", (3.90, 0.35, 1.70), (3.32, 1.60, 0.52), lens=24.0)
# 店员位看柜尾角落（验证垃圾桶只从店员侧可见）
add_camera("CAM_Extras_Bin", (3.62, -0.92, 1.68), (3.68, 1.15, 0.24), lens=25.0)
# 口香糖架近景（顾客侧）
add_camera("CAM_Extras_Gum", (1.86, 1.58, 1.24), (2.49, 1.62, 1.03), lens=58.0)
# 门口篮筐堆
add_camera("CAM_Basket_Pile", (-1.28, 1.48, 1.42), (-2.30, 2.50, 0.30), lens=34.0)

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

JOBS = [("CAM_Basket_Pile", "basket_01_门口篮筐堆.png")]

for cam_name, filename in JOBS:
    cam_obj = bpy.data.objects.get(cam_name)
    if cam_obj is None:
        continue
    scene.camera = cam_obj
    scene.render.resolution_x = 1500
    scene.render.resolution_y = 950
    scene.render.filepath = os.path.join(PREVIEW_DIR, filename)
    bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- 7b. 单独导出篮筐堆
FRONT_OUT = r"D:\CS423期末项目资源\02_Export\SM_FrontProps.fbx"
bpy.ops.object.select_all(action='DESELECT')
picked = [o for o in bpy.data.objects
          if o.type == 'MESH' and o.name.startswith("SM_Basket_Pile_")]
if not picked:
    raise RuntimeError("没有生成篮筐对象")
for o in picked:
    o.select_set(True)
bpy.context.view_layer.objects.active = picked[0]
bpy.ops.export_scene.fbx(
    filepath=FRONT_OUT,
    use_selection=True,
    object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=True,
    bake_space_transform=True,
)
print("FRONT_FBX_ITEMS %d" % len(picked))
print("FRONT_FBX_PATH " + FRONT_OUT)

# ---------------------------------------------------------------- 8. 保存 + 清单
scene.camera = bpy.data.objects.get("CAM_Counter_Close")
bpy.ops.wm.save_as_mainfile(filepath=BLEND)

extras = [o for o in bpy.data.objects if o.type == 'MESH' and any(o.name.startswith(p) for p in PREFIXES)]
print("EXTRAS_SUMMARY_JSON " + json.dumps({
    "objects": len(extras),
    "triangles": sum(len(o.data.polygons) * 2 for o in extras),
}, ensure_ascii=False))

# 自检：确认口香糖子件贴在盒体上、篮筐件都在
g = bpy.data.objects.get("PROP_GUM_01")
if g is not None:
    print("GUM_CHECK body", tuple(round(v, 3) for v in g.matrix_world.translation),
          "kids", len(g.children))
    for c in g.children:
        print("  GUM_KID", c.name, tuple(round(v, 3) for v in c.matrix_world.translation))



