# -*- coding: utf-8 -*-
"""
CS423 期末项目 - 便利店商品建模与铺货（L1）
运行：blender --background 便利店_Blockout_v01.blend --python build_products.py

做的事情：
  1. 建立 5 种商品基础形态（罐 / 瓶 / 袋 / 纸盒 / 杯面），尺寸取真实商品规格；
  2. 所有商品共用一张 1024x1024 标签图集，靠 UV 选格子，因此全场商品只有一个材质
     —— 这一步直接决定了 Quest 上的 Draw Call 不会爆；
  3. 按货架结构自动铺货，每件商品都是独立物体，原点在几何中心（便于抓取与碰撞体生成）。

命名规范：PROP_CAN_01 / PROP_BOTTLE_03 / PROP_BAG_12 ...
"""

import bpy
import bmesh
import math
import json
import os
from mathutils import Vector

OUT_DIR = r"D:\CS423期末项目资源"
BLEND_OUT = os.path.join(OUT_DIR, "01_Blender", "便利店_Store.blend")   # 固定文件名，每次覆盖，不产生 v03/v04
FBX_OUT = os.path.join(OUT_DIR, "02_Export", "SM_Store_WithProducts.fbx")
PREVIEW_DIR = os.path.join(OUT_DIR, "06_Preview")
ATLAS = os.path.join(OUT_DIR, "03_Textures", "labels_atlas_24.png")

# ----------------------------------------------------------------------------
# 1. 材质：一张图集 + 两种辅助材质（金属罐盖 / 铝箔）
# ----------------------------------------------------------------------------
img = bpy.data.images.load(ATLAS, check_existing=True)
img.colorspace_settings.name = 'sRGB'


def make_principled(name, color, rough, metal=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
    for sock in bsdf.inputs:
        if sock.identifier == "Base Color":
            sock.default_value = (*color, 1.0)
        elif sock.identifier == "Roughness":
            sock.default_value = rough
        elif sock.identifier == "Metallic":
            sock.default_value = metal
    return mat


M_LABEL = bpy.data.materials.new("M_Label_Atlas")
M_LABEL.use_nodes = True
_nt = M_LABEL.node_tree
_bsdf = next(n for n in _nt.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
_tex = _nt.nodes.new("ShaderNodeTexImage")
_tex.image = img
_tex.location = (-400, 200)
_nt.links.new(_tex.outputs["Color"], _bsdf.inputs["Base Color"])
for sock in _bsdf.inputs:
    if sock.identifier == "Roughness":
        sock.default_value = 0.42

M_METAL = make_principled("M_Can_Metal", (0.78, 0.79, 0.80), 0.28, metal=0.85)
M_PLASTIC = make_principled("M_Bottle_Plastic", (0.92, 0.93, 0.94), 0.30)

# ----------------------------------------------------------------------------
# 2. 网格拼装工具
# ----------------------------------------------------------------------------
class Builder:
    """收集顶点 / 面 / 每面 UV / 每面材质槽，最后一次性生成 Mesh。"""

    def __init__(self):
        self.verts, self.faces, self.uvs, self.mats, self.smooth = [], [], [], [], []

    def add(self, verts, faces, uvs, mat=0, smooth=False):
        base = len(self.verts)
        self.verts.extend(verts)
        for f, uv in zip(faces, uvs):
            self.faces.append(tuple(base + i for i in f))
            self.uvs.append(uv)
            self.mats.append(mat)
            self.smooth.append(smooth)

    def to_object(self, name, loc):
        mesh = bpy.data.meshes.new(name + "_Mesh")
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.update()
        uv_layer = mesh.uv_layers.new(name="UVMap")
        for poly, uv, mi, sm in zip(mesh.polygons, self.uvs, self.mats, self.smooth):
            poly.material_index = mi
            for li, coord in zip(poly.loop_indices, uv):
                uv_layer.data[li].uv = coord
            poly.use_smooth = sm
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(M_LABEL)
        mesh.materials.append(M_METAL)
        mesh.materials.append(M_PLASTIC)
        obj = bpy.data.objects.new(name, mesh)
        obj.location = loc
        return obj


ATLAS_COLS, ATLAS_ROWS = 6, 4        # 图集是 6 列 x 4 行 = 24 个 SKU


def cell_uv(cell):
    """返回该标签格子在图集中的 UV 范围 (u0, u1, v0, v1)。"""
    col, row = cell % ATLAS_COLS, cell // ATLAS_COLS
    return (col / ATLAS_COLS, (col + 1) / ATLAS_COLS,
            1.0 - (row + 1) / ATLAS_ROWS, 1.0 - row / ATLAS_ROWS)


def add_lathe(b, r0, r1, z0, z1, segs, cell, cap_mat=1, side_mat=0, body_uv=True):
    """旋转体：r0 底半径、r1 顶半径，可做圆柱或圆台（瓶肩、杯身）。"""
    u0, u1, v0, v1 = cell_uv(cell) if body_uv else (0, 1, 0, 1)
    verts, faces, uvs = [], [], []
    for i in range(segs):
        a = 2 * math.pi * i / segs - math.pi
        verts.append((r0 * math.cos(a), r0 * math.sin(a), z0))
    for i in range(segs):
        a = 2 * math.pi * i / segs - math.pi
        verts.append((r1 * math.cos(a), r1 * math.sin(a), z1))
    for i in range(segs):
        j = (i + 1) % segs
        faces.append((i, j, segs + j, segs + i))
        uu0 = u0 + (u1 - u0) * (i / segs)
        uu1 = u0 + (u1 - u0) * ((i + 1) / segs)
        uvs.append([(uu0, v0), (uu1, v0), (uu1, v1), (uu0, v1)])
    b.add(verts, faces, uvs, mat=side_mat, smooth=True)

    # 顶盖 / 底盖用金属或塑料材质，UV 落在格子中心即可
    cu = (u0 + u1) / 2
    cv = (v0 + v1) / 2
    for z, r, flip in ((z0, r0, True), (z1, r1, False)):
        if r <= 0.0005:
            continue
        cbase = len(b.verts)
        b.verts.append((0.0, 0.0, z))
        for i in range(segs):
            a = 2 * math.pi * i / segs - math.pi
            b.verts.append((r * math.cos(a), r * math.sin(a), z))
        for i in range(segs):
            j = (i + 1) % segs
            if flip:
                f = (cbase, cbase + 1 + j, cbase + 1 + i)
            else:
                f = (cbase, cbase + 1 + i, cbase + 1 + j)
            b.faces.append(f)
            b.uvs.append([(cu, cv)] * 3)
            b.mats.append(cap_mat)
            b.smooth.append(False)


def side_patch_uv(cell):
    """取标签格子顶部一小块纯色区域做侧面 UV —— 侧面和正面同色，又没有压扁的文字。"""
    u0, u1, v0, v1 = cell_uv(cell)
    sw, sh = (u1 - u0), (v1 - v0)
    a, b_ = u0 + 0.03 * sw, u0 + 0.13 * sw      # 文字左侧的纯色竖条
    c, d = v0 + 0.42 * sh, v0 + 0.58 * sh
    return [(a, c), (b_, c), (b_, d), (a, d)]


def add_box(b, w, d, h, z0, cell, mat=0, side_mat=0):
    """长方体：只有朝向 ±X 的两个大面贴标签，其余面取标签的纯色区域，
    避免整张标签被压进窄边（侧面不会出现被挤扁的文字）。"""
    u0, u1, v0, v1 = cell_uv(cell)
    quad = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    flat = side_patch_uv(cell)
    x, y = w / 2, d / 2
    faces_v = [(-x, -y, z0), (x, -y, z0), (x, y, z0), (-x, y, z0),
               (-x, -y, z0 + h), (x, -y, z0 + h), (x, y, z0 + h), (-x, y, z0 + h)]
    b.add(faces_v[:4], [(0, 3, 2, 1)], [flat], mat=side_mat)          # 底面
    b.add(faces_v[4:], [(0, 1, 2, 3)], [flat], mat=side_mat)          # 顶面
    b.add([faces_v[0], faces_v[1], faces_v[5], faces_v[4]], [(0, 1, 2, 3)], [flat], mat=side_mat)   # -Y
    b.add([faces_v[2], faces_v[3], faces_v[7], faces_v[6]], [(0, 1, 2, 3)], [flat], mat=side_mat)   # +Y
    b.add([faces_v[1], faces_v[2], faces_v[6], faces_v[5]], [(0, 1, 2, 3)], [quad], mat=mat)        # +X 正面
    b.add([faces_v[3], faces_v[0], faces_v[4], faces_v[7]], [(0, 1, 2, 3)], [quad], mat=mat)        # -X 背面


def center_and_shift(b):
    """把几何体原点从底部中心移到几何中心（可抓取物的标准做法）。"""
    zs = [v[2] for v in b.verts]
    dz = -(min(zs) + max(zs)) / 2
    b.verts = [(v[0], v[1], v[2] + dz) for v in b.verts]
    return max(zs) - min(zs)


# ----------------------------------------------------------------------------
# 3. 五种基础形态（尺寸取真实商品规格，单位米）
# ----------------------------------------------------------------------------
def make_can(cell, name, loc):
    b = Builder()
    add_lathe(b, 0.033, 0.033, 0.0, 0.122, 20, cell)
    add_lathe(b, 0.028, 0.028, 0.122, 0.128, 20, cell, cap_mat=1, side_mat=1, body_uv=False)  # 罐口收边（金属）
    h = center_and_shift(b)
    return b.to_object(name, loc), h


def make_bottle(cell, name, loc):
    b = Builder()
    add_lathe(b, 0.0325, 0.0325, 0.0, 0.145, 20, cell)                 # 瓶身
    add_lathe(b, 0.0325, 0.014, 0.145, 0.178, 20, cell, cap_mat=2, side_mat=2, body_uv=False)  # 瓶肩（白色塑料）
    add_lathe(b, 0.014, 0.014, 0.178, 0.196, 12, cell, cap_mat=2, side_mat=2, body_uv=False)   # 瓶颈
    add_lathe(b, 0.016, 0.016, 0.196, 0.212, 12, cell, cap_mat=2, side_mat=2, body_uv=False)   # 瓶盖
    h = center_and_shift(b)
    return b.to_object(name, loc), h


def make_bag(cell, name, loc):
    """袋装：150 宽的正面朝 +X 面对顾客，厚度沿 X，宽度沿 Y。"""
    b = Builder()
    add_box(b, 0.058, 0.150, 0.200, 0.0, cell)                          # 袋身（厚 x 宽 x 高）
    add_box(b, 0.012, 0.150, 0.035, 0.200, cell)                        # 顶部封口
    h = center_and_shift(b)
    return b.to_object(name, loc), h


def make_carton(cell, name, loc):
    b = Builder()
    add_box(b, 0.065, 0.065, 0.165, 0.0, cell)
    h = center_and_shift(b)
    return b.to_object(name, loc), h


def make_cup(cell, name, loc):
    b = Builder()
    add_lathe(b, 0.050, 0.060, 0.0, 0.100, 20, cell)                    # 杯身
    add_lathe(b, 0.062, 0.062, 0.100, 0.106, 20, cell, cap_mat=1, side_mat=1)       # 杯盖
    h = center_and_shift(b)
    return b.to_object(name, loc), h


FORMS = {"CAN": make_can, "BOTTLE": make_bottle, "BAG": make_bag,
         "CARTON": make_carton, "CUP": make_cup}


def make_onigiri(cell, name, loc):
    """三角饭团：三角面朝 +X（正对顾客），沿 X 挤出厚度。105 x 40 x 100 mm。"""
    b = Builder()
    w, t, h = 0.105, 0.040, 0.100
    u0, u1, v0, v1 = cell_uv(cell)
    mid_u = (u0 + u1) / 2
    flat = side_patch_uv(cell)
    tri = [(u0, v0), (u1, v0), (mid_u, v1)]
    xf, xb = t / 2, -t / 2
    b.add([(xf, -w / 2, 0.0), (xf, w / 2, 0.0), (xf, 0.0, h)], [(0, 1, 2)], [tri])          # 前三角
    b.add([(xb, w / 2, 0.0), (xb, -w / 2, 0.0), (xb, 0.0, h)], [(0, 1, 2)], [tri])          # 后三角
    b.add([(xf, -w / 2, 0.0), (xb, -w / 2, 0.0), (xb, w / 2, 0.0), (xf, w / 2, 0.0)],
          [(0, 1, 2, 3)], [flat], mat=2)                                                    # 底面
    b.add([(xf, -w / 2, 0.0), (xf, 0.0, h), (xb, 0.0, h), (xb, -w / 2, 0.0)],
          [(0, 1, 2, 3)], [flat], mat=2)                                                    # 左斜面
    b.add([(xf, w / 2, 0.0), (xb, w / 2, 0.0), (xb, 0.0, h), (xf, 0.0, h)],
          [(0, 1, 2, 3)], [flat], mat=2)                                                    # 右斜面
    hh = center_and_shift(b)
    return b.to_object(name, loc), hh


def make_bento(cell, name, loc):
    """便当盒：180 宽 x 130 深 x 45 高，平放。"""
    b = Builder()
    add_box(b, 0.130, 0.180, 0.045, 0.0, cell)
    h = center_and_shift(b)
    return b.to_object(name, loc), h


FORMS["ONIGIRI"] = make_onigiri
FORMS["BENTO"] = make_bento

coll = bpy.data.collections.get("COL_Products")
if coll is None:
    coll = bpy.data.collections.new("COL_Products")
    bpy.context.scene.collection.children.link(coll)

counter = {k: 0 for k in FORMS}
created = []


def place(form, cell, loc, rot=0.0):
    """在指定位置生成一件商品；rot 控制标签朝向（绕 Z 旋转弧度）。"""
    counter[form] += 1
    name = "PROP_%s_%03d" % (form, counter[form])
    obj, _ = FORMS[form](cell, name, loc)
    obj.rotation_euler[2] = rot
    coll.objects.link(obj)
    created.append(obj)
    return obj


# ----------------------------------------------------------------------------
# 4. 铺货：按货架几何自动排布
# ----------------------------------------------------------------------------
SHELF_A_FRONT_X = -1.575      # A 架朝 +X 的一侧（对着主通道）
SHELF_A_BACK_X = -2.025       # A 架朝 -X 的一侧（对着左墙货架之间的副通道）
SHELF_B_FRONT_X = -0.225      # B 架朝 -X 的一侧（对着主通道）
SHELF_B_BACK_X = 0.225        # B 架朝 +X 的一侧（对着收银区）
SHELF_Y0, SHELF_Y1 = -1.4, 1.0
BOARD_TOPS = [0.13, 0.58, 1.03]   # 3 层可陈列隔板；柜顶封板（1.47）不放货

WALL_SHELF_FRONT_X = -3.65
WALL_BOARD_TOPS = [0.13, 0.53, 0.93, 1.57]
WALL_Y0, WALL_Y1 = -2.2, 2.2

PITCH = {"CAN": 0.080, "BOTTLE": 0.078, "BAG": 0.158, "CARTON": 0.082,
         "CUP": 0.132, "ONIGIRI": 0.118, "BENTO": 0.196}   # 含 1~2 cm 间隙，不要紧贴
DEPTH = {"CAN": 0.033, "BOTTLE": 0.033, "BAG": 0.058, "CARTON": 0.033,
         "CUP": 0.060, "ONIGIRI": 0.040, "BENTO": 0.130}
HEIGHT = {"CAN": 0.128, "BOTTLE": 0.212, "BAG": 0.235, "CARTON": 0.165,
          "CUP": 0.106, "ONIGIRI": 0.100, "BENTO": 0.045}


def fill_block(front_x, face_dir, z_top, y_high, plan, cell_seed):
    """
    沿货架长度方向按"品牌区块"铺货：一个区块内是同一种形态、不同口味，
    区块之间换形态 —— 真实便利店就是这种陈列逻辑，比整层单一形态自然得多。
    plan = [(形态, 区块长度米), ...]，从靠门一侧往深处依次排列。
    """
    y = y_high - 0.01
    for form, block_len in plan:
        pitch = PITCH[form]
        n = max(1, int(block_len / pitch))
        for i in range(n):
            y -= pitch
            cell = (cell_seed + i + n * 3) % 24
            x = front_x - face_dir * (DEPTH[form] + 0.02)
            place(form, cell, (x, y, z_top + HEIGHT[form] / 2),
                  rot=0.0 if face_dir > 0 else math.pi)
        cell_seed += 5


# 双面货架：每面 3 层，4 个区块；两面用不同排布，走一圈不会有重复感
A_PLAN = [
    [("CAN", 0.72), ("BAG", 0.66), ("CARTON", 0.50), ("CUP", 0.40)],
    [("BOTTLE", 0.80), ("CAN", 0.48), ("BAG", 0.66), ("CARTON", 0.34)],
    [("BAG", 0.66), ("CARTON", 0.58), ("CAN", 0.56), ("CUP", 0.48)],
]
A_BACK_PLAN = [
    [("CARTON", 0.58), ("CAN", 0.72), ("BAG", 0.66), ("CUP", 0.34)],
    [("BAG", 0.72), ("CARTON", 0.62), ("BOTTLE", 0.66), ("CAN", 0.30)],
    [("CAN", 0.66), ("BAG", 0.66), ("CARTON", 0.56), ("CUP", 0.40)],
]
B_PLAN = [
    [("BOTTLE", 0.72), ("BAG", 0.66), ("CAN", 0.48), ("CARTON", 0.42)],
    [("BAG", 0.66), ("BOTTLE", 0.68), ("CARTON", 0.52), ("CUP", 0.42)],
    [("CARTON", 0.60), ("CAN", 0.62), ("BAG", 0.66), ("CUP", 0.40)],
]
B_BACK_PLAN = [
    [("BAG", 0.70), ("CARTON", 0.60), ("CAN", 0.62), ("CUP", 0.36)],
    [("CAN", 0.74), ("BAG", 0.66), ("CARTON", 0.52), ("CUP", 0.38)],
    [("BOTTLE", 0.74), ("CAN", 0.50), ("BAG", 0.66), ("CARTON", 0.38)],
]
for bi, z in enumerate(BOARD_TOPS):
    fill_block(SHELF_A_FRONT_X, +1, z, SHELF_Y1, A_PLAN[bi], bi * 3)
    fill_block(SHELF_A_BACK_X, -1, z, SHELF_Y1, A_BACK_PLAN[bi], bi * 5 + 7)
    fill_block(SHELF_B_FRONT_X, -1, z, SHELF_Y1, B_PLAN[bi], bi * 7 + 11)
    fill_block(SHELF_B_BACK_X, +1, z, SHELF_Y1, B_BACK_PLAN[bi], bi * 9 + 17)

# 左墙货架：三层，柜体 4.4 米，基本铺满（留两端各约 0.2 米空位）
W_PLAN = [
    [("CARTON", 1.20), ("BAG", 1.12), ("CAN", 0.90), ("CUP", 0.66)],
    [("BAG", 1.30), ("CARTON", 1.15), ("BOTTLE", 0.80), ("CAN", 0.60)],
    [("CARTON", 1.20), ("BAG", 1.10), ("CUP", 0.70), ("CAN", 0.80)],
]
for bi, z in enumerate(WALL_BOARD_TOPS[:3]):
    fill_block(WALL_SHELF_FRONT_X, +1, z, WALL_Y1, W_PLAN[bi], bi * 5 + 2)

# 冷柜：底层便当、中层饭团、上层瓶装 —— 生鲜区才有"逛冷柜"的感觉
FRIDGE_BACK_Y = -2.25          # 冷柜门内平面


def stock_fridge_row(z_top, form, count, pitch, x0=-2.28):
    y = FRIDGE_BACK_Y - DEPTH[form] / 2 - 0.06
    for i in range(count):
        place(form, (i * 3 + 1) % 24, (x0 + i * pitch, y, z_top + HEIGHT[form] / 2),
              rot=math.pi / 2)


stock_fridge_row(0.17, "BENTO", 13, 0.196)
stock_fridge_row(0.59, "ONIGIRI", 22, 0.118)
stock_fridge_row(1.04, "BOTTLE", 19, 0.130)
stock_fridge_row(1.475, "CAN", 24, 0.100)

# 促销堆头：6 盒
for i in range(6):
    x = 1.25 + (i % 3) * 0.24
    y = 2.22 + (i // 3) * 0.26
    place("CARTON", (i * 4 + 2) % 24, (x, y, 0.75 + 0.0825), rot=-math.pi / 2)

# ----------------------------------------------------------------------------
# 5. 保存 / 导出 / 预览
# ----------------------------------------------------------------------------
bpy.context.view_layer.update()

scene = bpy.context.scene
cam_shelf = bpy.data.objects.get("CAM_Shelf")
if cam_shelf is None:
    cd = bpy.data.cameras.new("CAM_Shelf")
    cd.lens = 40.0
    cam_shelf = bpy.data.objects.new("CAM_Shelf", cd)
    cam_shelf.location = Vector((-0.95, 0.75, 1.45))
    d = Vector((-1.75, 0.05, 1.05)) - cam_shelf.location
    cam_shelf.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    bpy.data.collections["COL_Cameras"].objects.link(cam_shelf)

scene.camera = bpy.data.objects["CAM_Entry"]
bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)

# 导出：商品 + 结构件，排除参照物
bpy.ops.object.select_all(action='DESELECT')
exported = 0
for obj in bpy.data.objects:
    if obj.type == 'MESH' and not obj.name.startswith("REF_"):
        obj.select_set(True)
        exported += 1
bpy.context.view_layer.objects.active = created[0]
bpy.ops.export_scene.fbx(
    filepath=FBX_OUT,
    use_selection=True,
    object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=True,
    bake_space_transform=True,
)

render_jobs = [
    ("CAM_Entry", "products_01_进门货架.png", 1600, 900, []),
    ("CAM_Shelf", "products_02_货架近景.png", 1600, 900, []),
    ("CAM_Dollhouse", "products_03_切角鸟瞰.png", 1600, 1100,
     ["SM_Ceiling", "SM_LightPanel", "SM_Wall_Front", "SM_Wall_Right", "SM_DoorFrame"]),
]
for cam_name, filename, rx, ry, hide in render_jobs:
    scene.camera = bpy.data.objects[cam_name]
    scene.render.resolution_x, scene.render.resolution_y = rx, ry
    for obj in bpy.data.objects:
        obj.hide_render = any(obj.name.startswith(p) for p in hide)
    scene.render.filepath = os.path.join(PREVIEW_DIR, filename)
    bpy.ops.render.render(write_still=True)

for obj in bpy.data.objects:
    obj.hide_render = False
scene.camera = bpy.data.objects["CAM_Entry"]
bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)

tris = sum(len(o.data.polygons) for o in created if o.type == 'MESH')
print("PRODUCT_SUMMARY " + json.dumps({
    "total_products": len(created),
    "by_form": counter,
    "objects_exported": exported,
    "product_polys": tris,
}, ensure_ascii=False))




