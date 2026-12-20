# -*- coding: utf-8 -*-
"""
CS423 便利店 —— 可交互的环境道具（第 9 轮：店门 / 冷柜门 / 灯开关）
· 店门：左侧固定玻璃 + 右侧单扇平开玻璃门（向内开，铰链在门洞中线偏右）
· 冷柜门：两扇双开玻璃门，贴在冷柜前缘（原固定玻璃保留在柜内当背板）
· 灯开关：前墙内侧墙面上的双联面板（按钮是两个独立对象，方便各自挂交互）
导出：02_Export/SM_EnvProps.fbx
运行：blender.exe -b -P build_envprops.py
"""
import bpy
import bmesh
import os
import json
import math

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
PREVIEW_DIR = r"D:\CS423期末项目资源\06_Preview"
FBX_OUT = r"D:\CS423期末项目资源\02_Export\SM_EnvProps.fbx"

# ---- 与 build_blockout.py 对齐的尺寸
DOOR_LEFT, DOOR_RIGHT = -1.80, 0.00      # 门洞 x 范围
WALL_INNER_Y = 3.00                       # 前墙内表面
DOOR_H = 2.10

FRIDGE_X0, FRIDGE_X1 = -2.40, 0.60        # 冷柜 x 范围
FRIDGE_CX = (FRIDGE_X0 + FRIDGE_X1) / 2.0
FRIDGE_FRONT_Y = -2.25                    # 冷柜前缘
FRIDGE_GLASS_Z0, FRIDGE_GLASS_Z1 = 0.16, 1.96

bpy.ops.wm.open_mainfile(filepath=BLEND)
scene = bpy.context.scene

PREFIXES = ["SM_FrontDoor_", "SM_FridgeDoor_", "SM_FridgeTrack_", "SM_SwitchPanel"]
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


def parent_keep_world(child, parent):
    bpy.context.view_layer.update()
    mw = child.matrix_world.copy()
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()
    child.matrix_world = mw
    bpy.context.view_layer.update()


# ---------------------------------------------------------------- 材质
M_ALU = get_material("M_Env_Alu", (0.70, 0.72, 0.74), roughness=0.28, metallic=0.75)
M_GLASS_DOOR = get_material("M_Env_Glass", (0.60, 0.72, 0.78), roughness=0.12, metallic=0.0)
M_HANDLE = get_material("M_Env_Handle", (0.15, 0.16, 0.18), roughness=0.35, metallic=0.6)
M_SWITCH = get_material("M_Env_Switch", (0.93, 0.93, 0.90), roughness=0.42)
M_SWITCH_BTN = get_material("M_Env_SwitchBtn", (0.86, 0.86, 0.83), roughness=0.30)


def make_glass_door(tag, hinge, width, height, thick, direction,
                    frame_w=0.045, handle=True, z0=0.02):
    """
    以铰链为原点建一扇玻璃门：
      direction = -1 → 门扇沿 -x 延伸；+1 → 沿 +x 延伸
      width 门扇总宽、height 门扇高、thick 厚度
    返回 pivot 对象（框），子件已父化
    """
    w = width * direction      # 带方向
    xa, xb = 0.0, w
    y0, y1 = -thick / 2, thick / 2

    # 四边框
    parts = [
        (xa, xb, y0, y1, z0, z0 + frame_w),                 # 下框
        (xa, xb, y0, y1, z0 + height - frame_w, z0 + height),  # 上框
        (xa, xa + frame_w * direction, y0, y1, z0, z0 + height),  # 铰链侧立框
        (xb - frame_w * direction, xb, y0, y1, z0, z0 + height),  # 远端立框
    ]
    pivot = add_box_object(tag, parts, hinge, M_ALU, bevel=0.004)

    # 玻璃
    gx0 = xa + frame_w * direction
    gx1 = xb - frame_w * direction
    glass = add_box_object(tag + "_Glass",
                           [(min(gx0, gx1), max(gx0, gx1),
                             y0 + 0.004, y1 - 0.004,
                             z0 + frame_w, z0 + height - frame_w)],
                           hinge, M_GLASS_DOOR)
    parent_keep_world(glass, pivot)

    # 竖向拉手（贴在远端、朝店内一侧）
    if handle:
        hx = xb - frame_w * direction * 1.6
        hy = y0 - 0.028
        handle_obj = add_box_object(tag + "_Handle",
                                    [(hx - 0.016, hx + 0.016, hy, hy + 0.030,
                                      0.72, 1.32)],
                                    hinge, M_HANDLE, bevel=0.006)
        parent_keep_world(handle_obj, pivot)

    return pivot


def make_slide_door(tag, x0, width, height, y, thick=0.040,
                    frame_w=0.035, handle=True, z0=0.02):
    """
    一扇推拉玻璃门：对象原点在门扇左端 (x0, y, 0)，门扇沿 +x 延伸。
    Unity 侧整体沿 -x 平移即"滑开"（Blender +x 对应 Unity -x）。
    """
    xa, xb = 0.0, width
    y0, y1 = -thick / 2, thick / 2

    parts = [
        (xa, xb, y0, y1, z0, z0 + frame_w),                       # 下框
        (xa, xb, y0, y1, z0 + height - frame_w, z0 + height),     # 上框
        (xa, xa + frame_w, y0, y1, z0, z0 + height),              # 左立框
        (xb - frame_w, xb, y0, y1, z0, z0 + height),              # 右立框
    ]
    pivot = add_box_object(tag, parts, (x0, y, 0.0), M_ALU, bevel=0.004)

    glass = add_box_object(tag + "_Glass",
                           [(xa + frame_w, xb - frame_w,
                             y0 + 0.004, y1 - 0.004,
                             z0 + frame_w, z0 + height - frame_w)],
                           (x0, y, 0.0), M_GLASS_DOOR)
    parent_keep_world(glass, pivot)

    if handle:
        # 竖拉手贴在门扇靠店内的那一侧（+y）
        hx = xb - 0.075
        hy = y1 + 0.024
        handle_obj = add_box_object(tag + "_Handle",
                                    [(hx - 0.017, hx + 0.017, hy, hy + 0.030,
                                      0.72, 1.32)],
                                    (x0, y, 0.0), M_HANDLE, bevel=0.006)
        parent_keep_world(handle_obj, pivot)

    return pivot


print("== 店门（双扇对开）==")# 门洞 -1.80 .. 0.00，两扇各 0.86 宽，铰链分别贴左右门框，中间对开
DOOR_Y = WALL_INNER_Y - 0.03
FRAME_W = 0.045

make_glass_door("SM_FrontDoor_Swing_A", (DOOR_LEFT + 0.02, DOOR_Y, 0.0),
                width=0.86, height=2.03, thick=0.048, direction=+1)
make_glass_door("SM_FrontDoor_Swing_B", (-0.02, DOOR_Y, 0.0),
                width=0.86, height=2.03, thick=0.048, direction=-1)

print("== 冷柜门（双层推拉，2 扇）==")
# 柜正面 y=FRIDGE_FRONT_Y，店内方向 +y。柜口 Blender x = FRIDGE_X0..FRIDGE_X1（3.00 m）。
# 外层（靠店内 OUT_Y）占 Blender 右半，内层（靠柜内 IN_Y）占左半，各 1.47 m。
# Unity 侧 x = -blender_x，于是外层落在画面左侧（Unity -0.56..0.91），内层落在右侧（0.91..2.38）。
SLIDE_W = 1.47
SLIDE_H = FRIDGE_GLASS_Z1 - FRIDGE_GLASS_Z0
OUT_Y = FRIDGE_FRONT_Y + 0.024
IN_Y = FRIDGE_FRONT_Y - 0.028

make_slide_door("SM_FridgeDoor_Outer", -0.91, SLIDE_W, SLIDE_H, OUT_Y,
                z0=FRIDGE_GLASS_Z0)
make_slide_door("SM_FridgeDoor_Inner", -2.38, SLIDE_W, SLIDE_H, IN_Y,
                z0=FRIDGE_GLASS_Z0)

# 轨道（上下两根细条，压在外层门上下，暗示推拉结构）
TRACK_T = 0.026
add_box_object("SM_FridgeTrack_Up", [box(3.00, 0.030, TRACK_T, 0, 0)],
               (FRIDGE_CX, FRIDGE_FRONT_Y, FRIDGE_GLASS_Z1 + 0.012), M_ALU, bevel=0.003)
add_box_object("SM_FridgeTrack_Down", [box(3.00, 0.030, TRACK_T, 0, 0)],
               (FRIDGE_CX, FRIDGE_FRONT_Y, FRIDGE_GLASS_Z0 - 0.012), M_ALU, bevel=0.003)

print("== 灯开关 ==")
SW_Y = WALL_INNER_Y - 0.006
SW_X, SW_Z = -2.25, 1.15
# 单联面板（只一个按钮，控店内顶灯）。做成 13 × 16.5 cm 的大面板，按钮 8.5 × 10.2 cm
add_box_object("SM_SwitchPanel", [box(0.130, 0.017, 0.165, 0, 0)],
               (SW_X, SW_Y, SW_Z - 0.0825), M_SWITCH, bevel=0.006)
add_box_object("SM_SwitchPanel_Btn01", [box(0.085, 0.014, 0.102, 0, 0)],
               (SW_X, SW_Y - 0.014, SW_Z - 0.051), M_SWITCH_BTN, bevel=0.004)

# ---------------------------------------------------------------- 导出
bpy.ops.object.select_all(action='DESELECT')
picked = [o for o in bpy.data.objects
          if o.type == 'MESH' and any(o.name.startswith(p) for p in PREFIXES)]
for o in picked:
    o.select_set(True)
bpy.context.view_layer.objects.active = picked[0]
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
print("ENV_FBX_ITEMS %d" % len(picked))

# ---------------------------------------------------------------- 预览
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
    cam.location = loc
    from mathutils import Vector
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    COL_CAM.objects.link(cam)
    return cam


add_camera("CAM_Env_Door", (-1.30, 5.20, 1.62), (-0.85, 3.00, 1.30), lens=32.0)
add_camera("CAM_Env_Fridge", (-0.90, -0.60, 1.55), (-0.90, -2.30, 1.10), lens=30.0)
add_camera("CAM_Env_Switch", (-1.55, 2.10, 1.28), (-2.25, 2.99, 1.15), lens=52.0)

scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 32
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

JOBS = []

for cam_name, filename in JOBS:
    cam_obj = bpy.data.objects.get(cam_name)
    if cam_obj is None:
        continue
    scene.camera = cam_obj
    scene.render.resolution_x = 1400
    scene.render.resolution_y = 900
    scene.render.filepath = os.path.join(PREVIEW_DIR, filename)
    bpy.ops.render.render(write_still=True)

scene.camera = bpy.data.objects.get("CAM_Counter_Close") or bpy.data.objects.get("CAM_Env_Door")
bpy.ops.wm.save_as_mainfile(filepath=BLEND)

items = [o for o in bpy.data.objects if o.type == 'MESH' and any(o.name.startswith(p) for p in PREFIXES)]
print("ENV_SUMMARY_JSON " + json.dumps({
    "objects": len(items),
    "triangles": sum(len(o.data.polygons) * 2 for o in items),
}, ensure_ascii=False))
