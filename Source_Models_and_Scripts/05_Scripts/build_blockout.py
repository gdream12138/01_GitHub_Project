# -*- coding: utf-8 -*-
"""
CS423 期末项目 - 便利店场景 L0 灰盒(Blockout) 生成脚本
用途：按真实公制尺寸搭建便利店空间骨架，用于验证比例、动线与交互落点。
运行：blender --background <file.blend> --python build_blockout.py

设计约束：
  1 单位 = 1 米；Z 轴向上；所有物体原点置于"底面中心"，缩放保持 1.0。
  命名前缀：SM_ = 结构件(Static Mesh)，REF_ = 参照物，LGT_/CAM_ = 灯光与相机。
  每个可独立编辑的部件都是独立 Object，便于后续在 Unity 中分别挂 Collider 与交互组件。
"""

import bpy
import bmesh
import json
import os
from mathutils import Vector

# ----------------------------------------------------------------------------
# 0. 全局尺寸参数（改这里即可整体调整，无需重做模型）
# ----------------------------------------------------------------------------
ROOM_W = 8.0          # 店内净宽 (X)
ROOM_D = 6.0          # 店内净深 (Y)
ROOM_H = 2.8          # 净层高 (Z)
WALL_T = 0.15         # 墙厚
DOOR_W = 1.8          # 门洞净宽
DOOR_H = 2.1          # 门洞净高
DOOR_CX = -0.9        # 门洞中心 X（与主通道对齐，进门即见通道与冷柜）

SHELF_D = 0.45        # 货架进深
SHELF_L = 2.4         # 货架长度 (沿 Y)，2 个 1.2 模数段
SHELF_H = 1.5         # 货架高度
AISLE_W = 1.35        # 两排货架之间的通道净宽

OUT_DIR = r"D:\CS423期末项目资源"
BLEND_OUT = os.path.join(OUT_DIR, "01_Blender", "便利店_Blockout_v01.blend")
FBX_OUT = os.path.join(OUT_DIR, "02_Export", "SM_Store_Blockout.fbx")
PREVIEW_DIR = os.path.join(OUT_DIR, "06_Preview")
MANIFEST_OUT = os.path.join(OUT_DIR, "02_Export", "blockout_manifest.csv")

# 由门洞反推货架 X 位置，保证"门 — 通道 — 冷柜"形成一条直线动线
DOOR_LEFT = DOOR_CX - DOOR_W / 2          # -3.6
# 通道中心对齐门洞中心偏右一点，避免进门直接撞货架端头
AISLE_CX = -0.9
SHELF_A_CX = AISLE_CX - AISLE_W / 2 - SHELF_D / 2
SHELF_B_CX = AISLE_CX + AISLE_W / 2 + SHELF_D / 2
SHELF_CY = -0.2       # 货架沿 Y 的中心
SHELF_Y0 = SHELF_CY - SHELF_L / 2
SHELF_Y1 = SHELF_CY + SHELF_L / 2

FRIDGE_W = 3.0
FRIDGE_D = 0.75
FRIDGE_H = 2.0
FRIDGE_CX = -0.9

COUNTER_W = 0.6       # 沿 X 进深
COUNTER_D = 2.0       # 沿 Y 长度
COUNTER_H = 0.9
COUNTER_CX = 2.75      # 离右墙 0.95 m，留出店员站位（原来贴墙贴死，店员没地方站）
COUNTER_CY = 1.6      # 贴右墙，身后留 0.8 m 店员区

# ----------------------------------------------------------------------------
# 1. 清空场景（保留用户文件本身的设置，只清物体）
# ----------------------------------------------------------------------------
for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for coll in list(bpy.data.collections):
    bpy.data.collections.remove(coll)

scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0
scene.unit_settings.length_unit = 'METERS'

# ----------------------------------------------------------------------------
# 2. 工具函数
# ----------------------------------------------------------------------------
def make_collection(name):
    """新建集合并挂到场景根下，用于分类管理物体。"""
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


def set_socket(bsdf, identifier, value):
    """按 socket 标识符赋值。用 identifier 而非显示名，避免中文界面下取不到端口。"""
    for sock in bsdf.inputs:
        if sock.identifier == identifier:
            sock.default_value = value
            return True
    return False


def make_material(name, color, roughness=0.6, metallic=0.0,
                  emission=None, emission_strength=0.0, alpha=1.0):
    """建立 Principled BSDF 材质；参数命名与 Unity URP/Lit 一一对应，方便后续还原。"""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    # 按节点类型查找，不依赖节点显示名（界面语言会影响 name）
    bsdf = next((n for n in mat.node_tree.nodes
                 if n.bl_idname == "ShaderNodeBsdfPrincipled"), None)
    set_socket(bsdf, "Base Color", (*color, 1.0))
    set_socket(bsdf, "Roughness", roughness)
    set_socket(bsdf, "Metallic", metallic)
    set_socket(bsdf, "Alpha", alpha)
    if emission is not None:
        set_socket(bsdf, "Emission Color", (*emission, 1.0))
        set_socket(bsdf, "Emission Strength", emission_strength)
    if alpha < 1.0 and hasattr(mat, "blend_method"):
        mat.blend_method = 'BLEND'
    return mat


def add_box_object(name, boxes, loc, coll, mat=None):
    """
    用一组长方体（局部坐标）合成一个 Object。
    boxes 元素格式：(x0, x1, y0, y1, z0, z1)，单位米。
    物体原点 = 传入的 loc，箱体坐标均相对该原点，保证原点落在底面中心。
    """
    verts, faces = [], []
    for (x0, x1, y0, y1, z0, z1) in boxes:
        b = len(verts)
        verts += [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                  (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        faces += [(b + 0, b + 3, b + 2, b + 1),   # 底面
                  (b + 4, b + 5, b + 6, b + 7),   # 顶面
                  (b + 0, b + 1, b + 5, b + 4),   # -Y
                  (b + 1, b + 2, b + 6, b + 5),   # +X
                  (b + 2, b + 3, b + 7, b + 6),   # +Y
                  (b + 3, b + 0, b + 4, b + 7)]   # -X

    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()

    # 统一重算法线，避免手写顶点顺序导致的翻面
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
    return obj


def box(w, d, h, cx, cy, z0=0.0):
    """快捷构造：以中心 (cx,cy)、底部高度 z0 生成长方体局部坐标。"""
    return (cx - w / 2, cx + w / 2, cy - d / 2, cy + d / 2, z0, z0 + h)


# ----------------------------------------------------------------------------
# 3. 材质（颜色仅用于区分构件，正式美术阶段会替换）
# ----------------------------------------------------------------------------
COL_ARCH = make_collection("COL_Architecture")
COL_FIX = make_collection("COL_Fixtures")
COL_REF = make_collection("COL_Reference")
COL_LGT = make_collection("COL_Lights")
COL_CAM = make_collection("COL_Cameras")

M_FLOOR = make_material("M_Floor_Tile", (0.42, 0.42, 0.40), roughness=0.55)
M_WALL = make_material("M_Wall_Paint", (0.85, 0.84, 0.80), roughness=0.9)
M_CEIL = make_material("M_Ceiling", (0.90, 0.90, 0.88), roughness=0.95)
M_METAL = make_material("M_Shelf_Metal", (0.70, 0.72, 0.74), roughness=0.55, metallic=0.25)
M_WOOD = make_material("M_Counter_Wood", (0.42, 0.28, 0.18), roughness=0.5)
M_DARK = make_material("M_Fridge_Shell", (0.09, 0.10, 0.12), roughness=0.35, metallic=0.3)
M_GLASS = make_material("M_Glass_Pane", (0.62, 0.78, 0.85), roughness=0.06, alpha=0.28)
M_PANEL = make_material("M_Light_Panel", (0.95, 0.95, 0.92), roughness=0.2,
                        emission=(1.0, 0.96, 0.90), emission_strength=6.0)
M_SIGN = make_material("M_Sign_Lightbox", (1.0, 0.55, 0.30), roughness=0.3,
                       emission=(1.0, 0.62, 0.35), emission_strength=6.0)
M_REF = make_material("M_Reference_Human", (0.85, 0.12, 0.30), roughness=0.7)
M_REG = make_material("M_Register", (0.16, 0.18, 0.20), roughness=0.4)
M_BASKET = make_material("M_Basket", (0.20, 0.35, 0.55), roughness=0.6)

# ----------------------------------------------------------------------------
# 4. 建筑外壳（地面 / 天花 / 四面墙，前墙留门洞）
# ----------------------------------------------------------------------------
add_box_object("SM_Floor", [box(ROOM_W, ROOM_D, 0.10, 0, 0)], (0, 0, -0.10), COL_ARCH, M_FLOOR)
add_box_object("SM_Ceiling", [box(ROOM_W, ROOM_D, 0.10, 0, 0)], (0, 0, ROOM_H), COL_ARCH, M_CEIL)
add_box_object("SM_Wall_Back", [box(ROOM_W, WALL_T, ROOM_H, 0, 0)], (0, -ROOM_D / 2 - WALL_T / 2, 0), COL_ARCH, M_WALL)
add_box_object("SM_Wall_Left", [box(WALL_T, ROOM_D + WALL_T * 2, ROOM_H, 0, 0)], (-ROOM_W / 2 - WALL_T / 2, 0, 0), COL_ARCH, M_WALL)
add_box_object("SM_Wall_Right", [box(WALL_T, ROOM_D + WALL_T * 2, ROOM_H, 0, 0)], (ROOM_W / 2 + WALL_T / 2, 0, 0), COL_ARCH, M_WALL)

# 前墙拆成左右两段 + 门楣，门洞范围内保持通透
front_y = ROOM_D / 2 + WALL_T / 2
left_w = DOOR_LEFT - (-ROOM_W / 2)                      # 门左段宽
right_w = (ROOM_W / 2) - (DOOR_LEFT + DOOR_W)           # 门右段宽
add_box_object("SM_Wall_Front_L",
               [box(left_w, WALL_T, ROOM_H, 0, 0)],
               (-ROOM_W / 2 + left_w / 2, front_y, 0), COL_ARCH, M_WALL)
add_box_object("SM_Wall_Front_R",
               [box(right_w, WALL_T, ROOM_H, 0, 0)],
               (DOOR_LEFT + DOOR_W + right_w / 2, front_y, 0), COL_ARCH, M_WALL)
add_box_object("SM_Wall_Front_Lintel",
               [box(DOOR_W, WALL_T, ROOM_H - DOOR_H, 0, 0)],
               (DOOR_CX, front_y, DOOR_H), COL_ARCH, M_WALL)

# 门框：三根细条，厚 0.06，进深 0.2，帮助在 VR 中定位门洞
add_box_object("SM_DoorFrame", [
    box(0.06, 0.20, DOOR_H, -DOOR_W / 2 + 0.03, 0, 0),
    box(0.06, 0.20, DOOR_H, DOOR_W / 2 - 0.03, 0, 0),
    box(DOOR_W, 0.20, 0.06, 0, 0, DOOR_H - 0.06),
], (DOOR_CX, ROOM_D / 2 - 0.05, 0), COL_ARCH, M_METAL)

# 门口地垫，作为"入口"的视觉锚点，也方便后续放 Teleportation Anchor
add_box_object("SM_DoorMat", [box(1.60, 0.90, 0.02, 0, 0)],
               (DOOR_CX, ROOM_D / 2 - 0.60, 0.0), COL_ARCH, M_DARK)

# ----------------------------------------------------------------------------
# 5. 道具类结构件
# ----------------------------------------------------------------------------
def build_shelf(name, center_x, center_y, face_dir=0):
    """
    双面货架（gondola）：中间一道中央背板当脊柱，两侧各 3 层隔板 + 顶端封板。
    两面都能陈列，柜顶那块封板不放货。face_dir 仅为兼容旧调用，双面货架不分朝向。
    隔板向脊柱内缩一个板厚，避免板端面与背板共面产生接缝闪烁。
    """
    hw, hl = SHELF_D / 2, SHELF_L / 2
    t = 0.02                      # 板厚
    sp = 0.015                    # 脊柱半厚
    parts = [
        (-sp, sp, -hl + t, hl - t, 0.0, SHELF_H),                     # 中央背板（脊柱）
        (-hw, hw, -hl, -hl + t, 0.0, SHELF_H),                        # 侧板 -Y（整深，兼端头）
        (-hw, hw, hl - t, hl, 0.0, SHELF_H),                          # 侧板 +Y
        (-hw, -sp, -hl + t, hl - t, 0.0, 0.10),                       # 踢脚 -X 侧
        (sp, hw, -hl + t, hl - t, 0.0, 0.10),                         # 踢脚 +X 侧
    ]
    for z in (0.10, 0.55, 1.00, SHELF_H - 0.03):                      # 3 层隔板 + 柜顶封板
        parts.append((-hw, -sp, -hl + t, hl - t, z, z + 0.03))        # 朝 -X 一侧
        parts.append((sp, hw, -hl + t, hl - t, z, z + 0.03))          # 朝 +X 一侧
    return add_box_object(name, parts, (center_x, center_y, 0.0), COL_FIX, M_METAL)


# 两排货架面对面，中间形成 1.35 米主通道
build_shelf("SM_Shelf_A", SHELF_A_CX, SHELF_CY, face_dir=+1)
build_shelf("SM_Shelf_B", SHELF_B_CX, SHELF_CY, face_dir=-1)

# 左右墙靠墙货架（单面、进深 0.35），补足两侧陈列面
WALL_SHELF_D = 0.35
WALL_SHELF_L = 4.4
WALL_SHELF_H = 1.6


def build_wall_shelf(name, center_x, face_dir):
    """靠墙单面货架；face_dir = +1 朝 +X（贴左墙），-1 朝 -X（贴右墙）。"""
    hw, hl = WALL_SHELF_D / 2, WALL_SHELF_L / 2
    t = 0.02
    if face_dir > 0:
        back, span = (-hw, -hw + t), (-hw + t, hw)
    else:
        back, span = (hw - t, hw), (-hw, hw - t)
    parts = [
        (back[0], back[1], -hl + t, hl - t, 0.0, WALL_SHELF_H),
        (-hw, hw, -hl, -hl + t, 0.0, WALL_SHELF_H),
        (-hw, hw, hl - t, hl, 0.0, WALL_SHELF_H),
        (-hw, hw, -hl + t, hl - t, 0.0, 0.10),
    ]
    for z in (0.10, 0.50, 0.90, WALL_SHELF_H - 0.03):
        parts.append((span[0], span[1], -hl + t, hl - t, z, z + 0.03))
    return add_box_object(name, parts, (center_x, 0.0, 0.0), COL_FIX, M_METAL)


build_wall_shelf("SM_Shelf_Wall_L", -ROOM_W / 2 + WALL_SHELF_D / 2, face_dir=+1)

# 促销堆头（前区右），既是陈列也是视觉遮挡，避免右半区一片空
add_box_object("SM_Promo_Table", [box(1.00, 0.60, 0.75, 0, 0)],
               (1.60, 2.35, 0.0), COL_FIX, M_WOOD)

# 冷柜：柜体做"壳"（背板 / 侧板 / 顶底 / 层板），正面开敞后装三扇玻璃门
FR_Y0 = -ROOM_D / 2                      # 贴背墙的 Y
FR_LOC = (FRIDGE_CX, FR_Y0 + FRIDGE_D / 2, 0)
_hw, _hd = FRIDGE_W / 2, FRIDGE_D / 2

shell_parts = [
    (-_hw, _hw, -_hd, -_hd + 0.02, 0.0, FRIDGE_H),        # 背板
    (-_hw, -_hw + 0.04, -_hd, _hd, 0.0, FRIDGE_H),        # 左侧板
    (_hw - 0.04, _hw, -_hd, _hd, 0.0, FRIDGE_H),          # 右侧板
    (-_hw, _hw, -_hd, _hd, 0.0, 0.15),                     # 底板
    (-_hw, _hw, -_hd, _hd, FRIDGE_H - 0.06, FRIDGE_H),     # 顶板
]
for z in (0.55, 1.00, 1.45):                              # 柜内层板
    shell_parts.append((-_hw + 0.04, _hw - 0.04, -_hd + 0.02, _hd, z, z + 0.02))
add_box_object("SM_Fridge_Body", shell_parts, FR_LOC, COL_FIX, M_DARK)

# 三扇玻璃门：每扇 0.9 宽，中间夹竖向门框条，让"三门冷柜"一眼可读
pane_parts, mullion_parts = [], []
for gx in (-1.05, -0.10, 0.85):
    pane_parts.append((gx - 0.43, gx + 0.43, -_hd + 0.010, -_hd + 0.030, 0.15, FRIDGE_H - 0.06))
for mx in (-1.50, -0.585, 0.365, 1.30):
    mullion_parts.append((mx - 0.025, mx + 0.025, -_hd + 0.005, -_hd + 0.045, 0.15, FRIDGE_H - 0.06))
add_box_object("SM_Fridge_Glass", pane_parts, FR_LOC, COL_FIX, M_GLASS)
add_box_object("SM_Fridge_Mullion", mullion_parts, FR_LOC, COL_FIX, M_METAL)

add_box_object("SM_Fridge_Lightbox",
               [box(FRIDGE_W, 0.12, 0.20, 0, 0)],
               (FRIDGE_CX, -ROOM_D / 2 + FRIDGE_D - 0.06, FRIDGE_H), COL_FIX, M_SIGN)

# 收银台：台身 + 台面挑檐 + 收银机
add_box_object("SM_Counter", [
    box(COUNTER_W, COUNTER_D, COUNTER_H, 0, 0),
    box(COUNTER_W + 0.10, COUNTER_D + 0.10, 0.05, 0, 0, COUNTER_H),
], (COUNTER_CX, COUNTER_CY, 0), COL_FIX, M_WOOD)

add_box_object("SM_Register", [box(0.34, 0.30, 0.32, 0, 0)],
               (COUNTER_CX, COUNTER_CY + 0.60, COUNTER_H + 0.05), COL_FIX, M_REG)

# 购物篮堆叠区：进门右手边，对应"选择对象"交互的收口位置
add_box_object("SM_Basket_Stack", [box(0.52, 0.36, 0.42, 0, 0)],
               (-2.30, ROOM_D / 2 - 0.50, 0), COL_FIX, M_BASKET)

# 天花灯盘（4 组），同时作为烘焙/实时光源的定位参照
panel_positions = [(-2.0, -1.4), (2.0, -1.4), (-2.0, 1.4), (2.0, 1.4)]
for idx, (px, py) in enumerate(panel_positions, start=1):
    add_box_object("SM_LightPanel_%02d" % idx,
                   [box(1.20, 0.60, 0.05, 0, 0)],
                   (px, py, ROOM_H - 0.09), COL_LGT, M_PANEL)

# ----------------------------------------------------------------------------
# 6. 人形参照物（1.70 m，用于判断尺度，不参与导出）
# ----------------------------------------------------------------------------
add_box_object("REF_Human_Body", [box(0.45, 0.30, 1.52, 0, 0)],
               (-2.84, 1.40, 0), COL_REF, M_REF)
add_box_object("REF_Human_Head", [box(0.18, 0.20, 0.18, 0, 0)],
               (-2.84, 1.40, 1.52), COL_REF, M_REF)

# ----------------------------------------------------------------------------
# 7. 灯光与相机（仅为预览服务，导入 Unity 时会重新搭建）
# ----------------------------------------------------------------------------
for idx, (px, py) in enumerate(panel_positions, start=1):
    light_data = bpy.data.lights.new("LGT_Area_%02d" % idx, type='AREA')
    light_data.shape = 'RECTANGLE'
    light_data.size, light_data.size_y = 1.2, 0.6
    light_data.energy = 45.0
    light_data.color = (1.0, 0.95, 0.88)
    light_obj = bpy.data.objects.new("LGT_Area_%02d" % idx, light_data)
    light_obj.location = (px, py, ROOM_H - 0.12)
    light_obj.visible_camera = False
    COL_LGT.objects.link(light_obj)


def add_camera(name, loc, target, lens=35.0, ortho_scale=None):
    cam_data = bpy.data.cameras.new(name)
    cam_data.lens = lens
    if ortho_scale:
        cam_data.type = 'ORTHO'
        cam_data.ortho_scale = ortho_scale
    cam = bpy.data.objects.new(name, cam_data)
    cam.location = Vector(loc)
    direction = Vector(target) - Vector(loc)
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    COL_CAM.objects.link(cam)
    return cam


cam_entry = add_camera("CAM_Entry", (-0.90, 2.48, 1.62),
                       (0.20, -1.80, 1.10), lens=22.0)
cam_checkout = add_camera("CAM_Checkout", (-0.20, 1.60, 1.60),
                          (2.75, 1.62, 0.90), lens=24.0)
cam_aisle = add_camera("CAM_Aisle", (-0.90, -1.00, 1.60),
                       (-0.55, 2.95, 1.10), lens=20.0)
cam_top = add_camera("CAM_Top", (0, 0, 6.0), (0, 0, 0), ortho_scale=9.6)
cam_doll = add_camera("CAM_Dollhouse", (10.5, 9.5, 8.0), (0.0, -0.3, 0.6), lens=55.0)

scene.world = scene.world or bpy.data.worlds.new("World")
scene.world.use_nodes = True
bg = scene.world.node_tree.nodes.get("Background")
if bg:
    bg.inputs[0].default_value = (0.035, 0.038, 0.042, 1.0)
    bg.inputs[1].default_value = 1.0

# ----------------------------------------------------------------------------
# 8. 渲染设置 + 保存 + 导出
# ----------------------------------------------------------------------------
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 48
scene.cycles.use_denoising = True
scene.cycles.denoiser = 'OPENIMAGEDENOISE'
scene.cycles.max_bounces = 6
scene.render.resolution_x = 1600
scene.render.resolution_y = 900
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
try:
    scene.view_settings.view_transform = 'AgX'
except Exception:
    pass

scene.camera = cam_entry
bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)

# 导出 FBX：仅选网格，排除参照物；Y 轴向上、-Z 朝前，符合 Unity 约定
bpy.ops.object.select_all(action='DESELECT')
export_objs = []
for obj in bpy.data.objects:
    if obj.type == 'MESH' and not obj.name.startswith("REF_"):
        obj.select_set(True)
        export_objs.append(obj.name)
bpy.context.view_layer.objects.active = bpy.data.objects[export_objs[0]]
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

# ----------------------------------------------------------------------------
# 9. 三视图预览渲染
# ----------------------------------------------------------------------------
render_jobs = [
    # (相机, 文件名, 需要隐藏的物体名前缀, 宽, 高)
    ("CAM_Entry", "blockout_01_进门视角.png", [], 1600, 900),
    ("CAM_Checkout", "blockout_02_收银台视角.png", [], 1600, 900),
    ("CAM_Aisle", "blockout_03_通道回望入口.png", [], 1600, 900),
    ("CAM_Top", "blockout_04_顶视布局.png", ["SM_Ceiling", "SM_LightPanel"], 1300, 1300),
    # 切角鸟瞰：隐藏天花与近侧两面墙，相当于把店面剖开看
    ("CAM_Dollhouse", "blockout_05_切角鸟瞰.png",
     ["SM_Ceiling", "SM_LightPanel", "SM_Wall_Front", "SM_Wall_Right", "SM_DoorFrame"], 1600, 1100),
]

for cam_name, filename, hide_prefixes, res_x, res_y in render_jobs:
    scene.camera = bpy.data.objects[cam_name]
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    for obj in bpy.data.objects:
        obj.hide_render = any(obj.name.startswith(p) for p in hide_prefixes)
    scene.render.filepath = os.path.join(PREVIEW_DIR, filename)
    bpy.ops.render.render(write_still=True)

for obj in bpy.data.objects:
    obj.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)

# ----------------------------------------------------------------------------
# 10. 输出清单（供报告"资源来源"一节与 Unity 导入核对）
# ----------------------------------------------------------------------------
rows = ["name,collection,size_x,size_y,size_z,pos_x,pos_y,pos_z"]
for obj in sorted(bpy.data.objects, key=lambda o: o.name):
    if obj.type != 'MESH':
        continue
    d = obj.dimensions
    rows.append("%s,%s,%.3f,%.3f,%.3f,%.3f,%.3f,%.3f" % (
        obj.name, obj.users_collection[0].name if obj.users_collection else "-",
        d.x, d.y, d.z, obj.location.x, obj.location.y, obj.location.z))
with open(MANIFEST_OUT, "w", encoding="utf-8-sig") as f:
    f.write("\n".join(rows))

summary = {
    "blend": BLEND_OUT,
    "fbx": FBX_OUT,
    "objects_exported": len(export_objs),
    "total_objects": len([o for o in bpy.data.objects if o.type == 'MESH']),
    "triangles": sum(len(o.data.polygons) * 2 for o in bpy.data.objects if o.type == 'MESH'),
}
print("BUILD_SUMMARY_JSON " + json.dumps(summary, ensure_ascii=False))








