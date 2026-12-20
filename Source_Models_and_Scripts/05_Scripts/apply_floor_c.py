# 落地方案 C（深灰防滑砖 300mm）到 便利店_Store.blend，并渲染确认图
import bpy, os, shutil
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
BACKUP_DIR = r"D:\CS423期末项目资源\01_Blender\_backup"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\floor"
OUT = r"D:\CS423期末项目资源\06_Preview"
os.makedirs(BACKUP_DIR, exist_ok=True)

# 1) 备份原始文件（仅在本轮首次执行时生成）
bak = os.path.join(BACKUP_DIR, "便利店_Store_before_floor.blend")
if not os.path.exists(bak):
    shutil.copy2(BLEND, bak)
    print("backup ->", bak)
else:
    print("backup exists, skip")

bpy.ops.wm.open_mainfile(filepath=BLEND)
floor = bpy.data.objects["SM_Floor"]
print("floor mat before:", [m.name for m in floor.data.materials])

# 2) 方案 C 材质
base_png = os.path.join(TEXDIR, "floor_C_basecolor.png")
rough_png = os.path.join(TEXDIR, "floor_C_roughness.png")
assert os.path.exists(base_png) and os.path.exists(rough_png), "贴图缺失，请先跑 floor_materials_v2.py"

name = "M_Floor_DarkTile"
mat = bpy.data.materials.get(name)
if mat is None:
    mat = bpy.data.materials.new(name)
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (620, 0)
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (300, 0)
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-360, 170)
tb.image = bpy.data.images.load(base_png, check_existing=True)
tb.image.colorspace_settings.name = 'sRGB'
tb.interpolation = 'Smart'
nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])

tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-360, -160)
tr.image = bpy.data.images.load(rough_png, check_existing=True)
tr.image.colorspace_settings.name = 'Non-Color'
tr.interpolation = 'Smart'
nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])

bsdf.inputs["Metallic"].default_value = 0.0
if "IOR" in bsdf.inputs:
    bsdf.inputs["IOR"].default_value = 1.45

# 3) UV：世界坐标 / 1.2 米
me = floor.data
uv_layer = me.uv_layers.active or me.uv_layers.new(name="UVMap")
mw = floor.matrix_world
TILE = 1.2
for poly in me.polygons:
    for li in poly.loop_indices:
        co = mw @ me.vertices[me.loops[li].vertex_index].co
        uv_layer.data[li].uv = (co.x / TILE, co.y / TILE)
me.update()

# 4) 赋材质
old = floor.data.materials[0].name if floor.data.materials else None
floor.data.materials.clear()
floor.data.materials.append(mat)
print("floor mat after:", [m.name for m in floor.data.materials], "| old:", old)

# 5) 干净地保存（清掉本轮实验用的临时相机以外的杂物）
for ob in list(bpy.data.objects):
    if ob.name.startswith("CAM_Floor_"):
        bpy.data.objects.remove(ob, do_unlink=True)
for im in list(bpy.data.images):
    if im.name.endswith("_basecolor") or im.name.endswith("_roughness"):
        pass  # 贴图要保留

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved:", BLEND)

# 6) 渲染确认图（用场景自带的实战机位）
sc = bpy.context.scene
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

for cam_name, out_name in [("CAM_Entry", "floor_C_01_入口视角"), ("CAM_Aisle", "floor_C_02_货架走道"),
                           ("CAM_Env_Fridge", "floor_C_03_冷柜区")]:
    ob = bpy.data.objects.get(cam_name)
    if ob is None:
        print("missing cam", cam_name)
        continue
    sc.camera = ob
    sc.render.filepath = os.path.join(OUT, out_name + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", out_name)
print("DONE")
