# -*- coding: utf-8 -*-
"""
CS423 便利店 —— 门外街区（第 9 轮）
解决「踏出门掉下去」：店前人行道 + 路面 + 对面街区，并为画廊预留门面
前缀：SM_Street_ / SM_Block_ / SM_Facade_
运行：blender.exe -b -P build_street.py
"""
import bpy
import bmesh
import os
import math
import json

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
FBX_OUT = r"D:\CS423期末项目资源\02_Export\SM_Street.fbx"
PREVIEW_DIR = r"D:\CS423期末项目资源\06_Preview"

# 店体参数（与 build_blockout.py 一致）
ROOM_W, ROOM_D, ROOM_H, WALL_T = 8.0, 6.0, 2.8, 0.15
DOOR_W, DOOR_H, DOOR_CX = 1.8, 2.1, -0.9
FRONT_OUTER_Y = ROOM_D / 2 + WALL_T          # 3.15 墙的室外侧表面

bpy.ops.wm.open_mainfile(filepath=BLEND)
scene = bpy.context.scene

PREFIXES = ["SM_Street_", "SM_Block_", "SM_Facade_", "SM_Shop_"]
for obj in list(bpy.data.objects):
    if any(obj.name.startswith(p) for p in PREFIXES):
        bpy.data.objects.remove(obj, do_unlink=True)

coll = bpy.data.collections.get("COL_Street")
if coll is None:
    coll = bpy.data.collections.new("COL_Street")
    scene.collection.children.link(coll)


# ---------------------------------------------------------------- 工具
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


# ---------------------------------------------------------------- 材质
M_PAVEMENT = get_material("M_Street_Pavement", (0.42, 0.41, 0.40), roughness=0.82)
M_ASPHALT = get_material("M_Street_Asphalt", (0.105, 0.105, 0.115), roughness=0.90)
M_CURB = get_material("M_Street_Curb", (0.58, 0.57, 0.55), roughness=0.72)
M_MARK = get_material("M_Street_Mark", (0.82, 0.81, 0.76), roughness=0.62)
M_BLOCK = get_material("M_Block_Wall", (0.56, 0.54, 0.51), roughness=0.80)
M_BLOCK_DARK = get_material("M_Block_Dark", (0.16, 0.17, 0.19), roughness=0.60)
M_GLASS = get_material("M_Block_Glass", (0.30, 0.36, 0.42), roughness=0.26, metallic=0.20)
M_SIGN = get_material("M_Facade_Sign", (0.90, 0.94, 1.00), roughness=0.35,
                      emission=(0.70, 0.84, 1.00), emission_strength=1.8)
M_FRAME = get_material("M_Facade_Frame", (0.17, 0.19, 0.21), roughness=0.35, metallic=0.45)
M_AWNING = get_material("M_Facade_Awning", (0.32, 0.10, 0.12), roughness=0.62)
# 邻店用色：卷帘门金属灰 + 四色招牌，把整条街的门面对比拉开
M_SHUTTER = get_material("M_Shop_Shutter", (0.34, 0.35, 0.37), roughness=0.42, metallic=0.55)
M_SHOP_A = get_material("M_Shop_Sign_A", (0.72, 0.44, 0.22), roughness=0.48)
M_SHOP_B = get_material("M_Shop_Sign_B", (0.26, 0.42, 0.40), roughness=0.48)
M_SHOP_C = get_material("M_Shop_Sign_C", (0.46, 0.24, 0.30), roughness=0.48)
M_SHOP_D = get_material("M_Shop_Sign_D", (0.30, 0.34, 0.52), roughness=0.48)
# 品牌标记：方块 + 两条横杠，与店内柜台灯箱同一套视觉
M_LOGO = get_material("M_Facade_Logo", (0.02, 0.30, 0.28), roughness=0.40,
                      emission=(0.05, 0.55, 0.50), emission_strength=1.2)

WALK_FRONT_Y0, WALK_FRONT_Y1 = FRONT_OUTER_Y, 4.65
CURB_Y0, CURB_Y1 = 4.65, 4.77
ROAD_Y0, ROAD_Y1 = 4.77, 11.20
WALK_OPP_Y0, WALK_OPP_Y1 = 11.20, 12.80
SIDE_X = 18.0

# ---------------------------------------------------------------- 1. 店前人行道
add_box_object("SM_Street_Walk_Front",
               [(-SIDE_X, SIDE_X, WALK_FRONT_Y0, WALK_FRONT_Y1, -0.12, 0.0)],
               (0, 0, 0), M_PAVEMENT)
# 铺装分缝（沿门面方向的浅色条，破掉一大块混凝土的闷感）
for i in range(13):
    sx = -12 + i * 2.0
    add_box_object("SM_Street_WalkJoint_%02d" % (i + 1),
                   [(sx - 0.02, sx + 0.02, WALK_FRONT_Y0, WALK_FRONT_Y1, -0.001, 0.001)],
                   (0, 0, 0), M_CURB)

# ---------------------------------------------------------------- 2. 路缘石 + 路面
add_box_object("SM_Street_Curb_Front",
               [(-SIDE_X, SIDE_X, CURB_Y0, CURB_Y1, -0.16, 0.01)],
               (0, 0, 0), M_CURB)
add_box_object("SM_Street_Road",
               [(-SIDE_X, SIDE_X, ROAD_Y0, ROAD_Y1, -0.16, -0.145)],
               (0, 0, 0), M_ASPHALT)
add_box_object("SM_Street_Curb_Opposite",
               [(-SIDE_X, SIDE_X, WALK_OPP_Y0, WALK_OPP_Y0 + 0.12, -0.16, 0.01)],
               (0, 0, 0), M_CURB)
add_box_object("SM_Street_Walk_Opposite",
               [(-SIDE_X, SIDE_X, WALK_OPP_Y0 + 0.12, WALK_OPP_Y1, -0.12, 0.0)],
               (0, 0, 0), M_PAVEMENT)

# 路面中心虚线
MARK_Y = (ROAD_Y0 + ROAD_Y1) / 2
for i in range(19):
    mx = -17 + i * 1.8
    add_box_object("SM_Street_Mark_%02d" % (i + 1),
                   [(mx - 0.45, mx + 0.45, MARK_Y - 0.06, MARK_Y + 0.06, -0.1445, -0.1400)],
                   (0, 0, 0), M_MARK)

# ---------------------------------------------------------------- 3. 街道两端封口（避免看到尽头是虚空）
for side, sx in (("L", -SIDE_X - 0.9), ("R", SIDE_X + 0.9)):
    add_box_object("SM_Street_End_%s" % side,
                   [(sx - 0.9, sx + 0.9, WALK_FRONT_Y0, WALK_OPP_Y1, 0.0, 9.0)],
                   (0, 0, 0), M_BLOCK)

# ---------------------------------------------------------------- 4. 对面街区（含画廊预留门面）
OPP_Y0, OPP_Y1 = WALK_OPP_Y1, 19.5

# 左侧楼
add_box_object("SM_Block_Opp_01",
               [(-SIDE_X, -6.4, OPP_Y0, OPP_Y1, 0.0, 9.2)],
               (0, 0, 0), M_BLOCK)
# 画廊门面（预留）：3.6 宽门洞 + 门楣，等同学模型替换
GAL_X0, GAL_X1 = -6.4, -0.4
GAL_DOOR_W = 3.6
GAL_CX = (GAL_X0 + GAL_X1) / 2
GAL_LEFT = GAL_CX - GAL_DOOR_W / 2
GAL_RIGHT = GAL_CX + GAL_DOOR_W / 2
add_box_object("SM_Block_Gallery_Left",
               [(GAL_X0, GAL_LEFT, OPP_Y0, OPP_Y1 - 1.2, 0.0, 7.4)],
               (0, 0, 0), M_BLOCK)
add_box_object("SM_Block_Gallery_Right",
               [(GAL_RIGHT, GAL_X1, OPP_Y0, OPP_Y1 - 1.2, 0.0, 7.4)],
               (0, 0, 0), M_BLOCK)
add_box_object("SM_Block_Gallery_Lintel",
               [(GAL_LEFT, GAL_RIGHT, OPP_Y0, OPP_Y1 - 1.2, 2.6, 7.4)],
               (0, 0, 0), M_BLOCK)
# 门洞里的深色玻璃（表示里面还有空间，暂不进入）
add_box_object("SM_Block_Gallery_Glass",
               [(GAL_LEFT + 0.05, GAL_RIGHT - 0.05, OPP_Y0 + 0.35, OPP_Y0 + 0.40, 0.0, 2.6)],
               (0, 0, 0), M_GLASS)
# 画廊门头板（留白，等同学的招牌）
add_box_object("SM_Block_Gallery_SignBoard",
               [(GAL_LEFT + 0.2, GAL_RIGHT - 0.2, OPP_Y0 - 0.06, OPP_Y0 - 0.01, 2.75, 3.55)],
               (0, 0, 0), M_BLOCK_DARK)

# 右侧楼
add_box_object("SM_Block_Opp_03",
               [(-0.4, SIDE_X, OPP_Y0, OPP_Y1, 0.0, 10.4)],
               (0, 0, 0), M_BLOCK)

# 对面二层的窗（横条窗，给立面一点层次）
for i in range(8):
    wx = -16 + i * 4.0
    add_box_object("SM_Block_Window_%02d" % (i + 1),
                   [(wx - 1.1, wx + 1.1, OPP_Y0 - 0.03, OPP_Y0 + 0.01, 4.6, 5.9)],
                   (0, 0, 0), M_GLASS)


# ---------------------------------------------------------------- 4b. 邻店门面
# 整条街只有自家便利店太冷清，两侧各排几家邻店，只做"卷帘门 + 招牌 + 竖框"
def add_shopfront(tag, x0, x1, wall_y, facing, sign_mat):
    # facing = +1 门面朝 +y（便利店这一侧）；-1 门面朝 -y（对面那一侧）
    y_in = wall_y if facing > 0 else wall_y - 0.08
    y_out = wall_y + 0.08 if facing > 0 else wall_y

    # 卷帘门：一道金属板 + 三条横缝（用略缩的薄板叠出层次，不用真纹理）
    add_box_object("SM_Shop_%s_Shutter" % tag,
                   [(x0 + 0.18, x1 - 0.18, y_in, y_out - 0.02 * facing, 0.04, 2.44)],
                   (0, 0, 0), M_SHUTTER)
    for k in range(3):
        z = 0.62 + k * 0.60
        add_box_object("SM_Shop_%s_Seam_%d" % (tag, k + 1),
                       [(x0 + 0.20, x1 - 0.20, y_out - 0.02 * facing, y_out, z, z + 0.035)],
                       (0, 0, 0), M_BLOCK_DARK)

    # 招牌板：比门面窄一点，向街道再凸出
    sy0 = y_out if facing > 0 else y_out - 0.06
    sy1 = y_out + 0.06 if facing > 0 else y_out
    add_box_object("SM_Shop_%s_Sign" % tag,
                   [(x0 + 0.10, x1 - 0.10, sy0, sy1, 2.52, 3.18)],
                   (0, 0, 0), sign_mat)

    # 两侧竖框
    for side, xa in (("L", x0), ("R", x1)):
        add_box_object("SM_Shop_%s_Trim_%s" % (tag, side),
                       [(xa, xa + 0.16, y_in, y_out, 0.0, 2.52)],
                       (0, 0, 0), M_FRAME)


# 对面那一侧（墙面朝 -y）
for tag, x0, x1, mat in (
    ("OppA", -17.0, -12.6, M_SHOP_A),
    ("OppB", -11.8, -8.2, M_SHOP_B),
    ("OppC", 5.0, 8.8, M_SHOP_C),
    ("OppD", 9.6, 13.4, M_SHOP_D),
    ("OppE", 14.2, 17.6, M_SHOP_B),
):
    add_shopfront(tag, x0, x1, OPP_Y0, -1, mat)

# 便利店两侧这条街的建筑立面底墙：店铺本身只有 8 m 宽，两侧补上连片外墙，
# 邻店门面才有依托，从街上斜看也不会是悬空的一排招牌
add_box_object("SM_Block_SelfWall_L",
               [(-SIDE_X, -4.0, FRONT_OUTER_Y - 0.05, FRONT_OUTER_Y, 0.0, 3.60)],
               (0, 0, 0), M_BLOCK)
add_box_object("SM_Block_SelfWall_R",
               [(4.0, SIDE_X, FRONT_OUTER_Y - 0.05, FRONT_OUTER_Y, 0.0, 3.60)],
               (0, 0, 0), M_BLOCK)

# 便利店两侧（墙面朝 +y），隔着门面的分缝排开
for tag, x0, x1, mat in (
    ("SelfL1", -17.0, -11.0, M_SHOP_D),
    ("SelfL2", -10.2, -5.0, M_SHOP_B),
    ("SelfR1", 5.4, 10.6, M_SHOP_A),
    ("SelfR2", 11.4, 17.4, M_SHOP_C),
):
    add_shopfront(tag, x0, x1, FRONT_OUTER_Y, +1, mat)

# 画廊门头板上的画框图形（两条叠边，代替空白板）
GAL_SIGN_CX = (GAL_LEFT + GAL_RIGHT) / 2
add_box_object("SM_Block_Gallery_FrameOuter",
               [(GAL_SIGN_CX - 0.75, GAL_SIGN_CX + 0.75, OPP_Y0 - 0.10, OPP_Y0 - 0.06, 2.86, 3.44)],
               (0, 0, 0), M_LOGO)
add_box_object("SM_Block_Gallery_FrameInner",
               [(GAL_SIGN_CX - 0.59, GAL_SIGN_CX + 0.59, OPP_Y0 - 0.06, OPP_Y0 - 0.04, 2.94, 3.36)],
               (0, 0, 0), M_BLOCK_DARK)


# ---------------------------------------------------------------- 5. 店铺门头
# 店招标牌：门洞上方，向外凸出
add_box_object("SM_Facade_Sign",
               [(DOOR_CX - 1.55, DOOR_CX + 1.55, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.09, 2.22, 2.82)],
               (0, 0, 0), M_SIGN)
# 品牌标记：方块 + 两条横杠，与店内柜台灯箱同一套视觉
add_box_object("SM_Facade_LogoMark",
               [(DOOR_CX - 1.18, DOOR_CX - 1.00, FRONT_OUTER_Y + 0.09, FRONT_OUTER_Y + 0.11, 2.38, 2.56)],
               (0, 0, 0), M_LOGO)
add_box_object("SM_Facade_LogoBar_01",
               [(DOOR_CX - 0.90, DOOR_CX - 0.32, FRONT_OUTER_Y + 0.09, FRONT_OUTER_Y + 0.11, 2.49, 2.54)],
               (0, 0, 0), M_LOGO)
add_box_object("SM_Facade_LogoBar_02",
               [(DOOR_CX - 0.90, DOOR_CX - 0.48, FRONT_OUTER_Y + 0.09, FRONT_OUTER_Y + 0.11, 2.40, 2.44)],
               (0, 0, 0), M_LOGO)
add_box_object("SM_Facade_SignFrame",
               [(DOOR_CX - 1.62, DOOR_CX + 1.62, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.06, 2.16, 2.30)],
               (0, 0, 0), M_FRAME)
add_box_object("SM_Facade_SignTop",
               [(DOOR_CX - 1.62, DOOR_CX + 1.62, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.06, 2.76, 2.88)],
               (0, 0, 0), M_FRAME)

# 雨棚：门洞上方外伸
add_box_object("SM_Facade_Awning",
               [(DOOR_CX - 1.75, DOOR_CX + 1.75, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.95, 1.98, 2.06)],
               (0, 0, 0), M_AWNING, bevel=0.02)
add_box_object("SM_Facade_AwningEdge",
               [(DOOR_CX - 1.75, DOOR_CX + 1.75, FRONT_OUTER_Y + 0.87, FRONT_OUTER_Y + 0.95, 1.90, 2.00)],
               (0, 0, 0), M_FRAME)
# 雨棚两侧支杆
for sg, gx in ((-1, DOOR_CX - 1.62), (1, DOOR_CX + 1.62)):
    add_box_object("SM_Facade_AwningRod_%s" % ("L" if sg < 0 else "R"),
                   [(gx - 0.025, gx + 0.025, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.90, 2.00, 2.06)],
                   (0, 0, 0), M_FRAME)

# 门框加宽（让门洞在街上更醒目）
add_box_object("SM_Facade_DoorJamb_L",
               [(DOOR_CX - DOOR_W / 2 - 0.10, DOOR_CX - DOOR_W / 2, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.06, 0.0, 2.16)],
               (0, 0, 0), M_FRAME)
add_box_object("SM_Facade_DoorJamb_R",
               [(DOOR_CX + DOOR_W / 2, DOOR_CX + DOOR_W / 2 + 0.10, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.06, 0.0, 2.16)],
               (0, 0, 0), M_FRAME)
add_box_object("SM_Facade_DoorHead",
               [(DOOR_CX - DOOR_W / 2 - 0.10, DOOR_CX + DOOR_W / 2 + 0.10,
                 FRONT_OUTER_Y, FRONT_OUTER_Y + 0.06, 2.10, 2.18)],
               (0, 0, 0), M_FRAME)

# 立面分缝（店铺左右两段墙上几道竖线）
for i, sx in enumerate((-3.2, -2.4, 1.2, 2.2, 3.2)):
    add_box_object("SM_Facade_Seam_%02d" % (i + 1),
                   [(sx - 0.015, sx + 0.015, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.02, 0.0, 2.7)],
                   (0, 0, 0), M_FRAME)

# 门口台阶：把 0.12 m 的地面高差做出可见的踏步
add_box_object("SM_Facade_Step",
               [(DOOR_CX - 1.05, DOOR_CX + 1.05, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.26, -0.005, 0.005)],
               (0, 0, 0), M_CURB)

# 两侧橱窗：让店面不只是两片白墙
WINDOWS = [(-3.45, -2.15), (1.15, 2.45)]
for i, (x0, x1) in enumerate(WINDOWS, start=1):
    add_box_object("SM_Facade_WindowFrame_%02d" % i,
                   [(x0 - 0.07, x1 + 0.07, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.05, 0.90, 2.16)],
                   (0, 0, 0), M_FRAME)
    add_box_object("SM_Facade_WindowGlass_%02d" % i,
                   [(x0, x1, FRONT_OUTER_Y + 0.05, FRONT_OUTER_Y + 0.065, 0.97, 2.09)],
                   (0, 0, 0), M_GLASS)
    add_box_object("SM_Facade_WindowSill_%02d" % i,
                   [(x0 - 0.10, x1 + 0.10, FRONT_OUTER_Y, FRONT_OUTER_Y + 0.16, 0.84, 0.90)],
                   (0, 0, 0), M_CURB)

# ---------------------------------------------------------------- 6. 太阳光（仅用于预览，渲染后移除）
sun_data = bpy.data.lights.new("LGT_Street_Sun", 'SUN')
sun_data.energy = 3.2
sun_data.angle = math.radians(3.5)
sun_data.color = (1.0, 0.95, 0.88)
sun = bpy.data.objects.new("LGT_Street_Sun", sun_data)
sun.rotation_euler = (math.radians(52), 0, math.radians(28))
scene.collection.objects.link(sun)

# 天空色（预览用）
world = scene.world
bg = world.node_tree.nodes.get("Background")
old_color = tuple(bg.inputs[0].default_value)
bg.inputs[0].default_value = (0.52, 0.64, 0.82, 1.0)
bg.inputs[1].default_value = 1.2

# ---------------------------------------------------------------- 7. 相机
COL_CAM = bpy.data.collections.get("COL_Cameras")
if COL_CAM is None:
    COL_CAM = bpy.data.collections.new("COL_Cameras")
    scene.collection.children.link(COL_CAM)


def add_camera(name, loc, target, lens=30.0):
    from mathutils import Vector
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


add_camera("CAM_Street_Out", (-8.50, 5.20, 1.66), (0.60, 3.00, 1.35), lens=28.0)
add_camera("CAM_Street_Look", (-1.2, 9.6, 1.58), (-1.0, 3.0, 1.20), lens=30.0)
add_camera("CAM_Street_Top", (2.0, 1.5, 17.0), (-1.0, 7.5, 0.0), lens=26.0)

scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 40
scene.cycles.use_denoising = True
scene.cycles.denoiser = 'OPENIMAGEDENOISE'
scene.cycles.max_bounces = 6
scene.render.image_settings.file_format = 'PNG'
try:
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = -0.6
except Exception:
    pass

JOBS = [("CAM_Street_Out", "street_01_门口向外.png", 1500, 950),
        ("CAM_Street_Look", "street_02_街上回望店铺.png", 1500, 950),
        ("CAM_Street_Top", "street_03_街区鸟瞰.png", 1500, 1000)]

for cam_name, filename, rx, ry in JOBS:
    cam_obj = bpy.data.objects.get(cam_name)
    if cam_obj is None:
        continue
    scene.camera = cam_obj
    scene.render.resolution_x = rx
    scene.render.resolution_y = ry
    scene.render.resolution_percentage = 100
    scene.render.filepath = os.path.join(PREVIEW_DIR, filename)
    bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- 8. 清理预览光、恢复世界、导出
bpy.data.objects.remove(sun, do_unlink=True)
bg.inputs[0].default_value = old_color
bg.inputs[1].default_value = 1.0

bpy.ops.object.select_all(action='DESELECT')
picked = []
for obj in bpy.data.objects:
    if obj.type == 'MESH' and any(obj.name.startswith(p) for p in PREFIXES):
        obj.select_set(True)
        picked.append(obj.name)

if picked:
    bpy.context.view_layer.objects.active = bpy.data.objects[picked[0]]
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

scene.camera = bpy.data.objects.get("CAM_Counter_Close")
bpy.ops.wm.save_as_mainfile(filepath=BLEND)

tris = 0
for nm in picked:
    tris += len(bpy.data.objects[nm].data.polygons) * 2
print("STREET_SUMMARY_JSON " + json.dumps({
    "objects": len(picked), "triangles": tris, "fbx": FBX_OUT}, ensure_ascii=False))
