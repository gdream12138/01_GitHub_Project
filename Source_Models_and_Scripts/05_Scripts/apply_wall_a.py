# 落地墙面方案 A（暖白细磨砂）到 便利店_Store.blend
import bpy, os, shutil

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
BACKUP = r"D:\CS423期末项目资源\01_Blender\_backup\便利店_Store_before_wall.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\wall"
OUT = r"D:\CS423期末项目资源\06_Preview"
WALL_H, TILE_U = 2.8, 1.2
WALLS = ["SM_Wall_Back", "SM_Wall_Front_L", "SM_Wall_Front_R",
         "SM_Wall_Front_Lintel", "SM_Wall_Left", "SM_Wall_Right"]

os.makedirs(os.path.dirname(BACKUP), exist_ok=True)
if not os.path.exists(BACKUP):
    shutil.copy2(BLEND, BACKUP)
    print("backup ->", BACKUP)

bpy.ops.wm.open_mainfile(filepath=BLEND)

bc = os.path.join(TEXDIR, "wall_A_basecolor.png")
rc = os.path.join(TEXDIR, "wall_A_roughness.png")
assert os.path.exists(bc) and os.path.exists(rc), "墙贴图缺失"

mat = bpy.data.materials.get("M_Wall_Paint")
print("原材质节点:", mat.name if mat else None, "users:", mat.users if mat else 0)

# 直接改造现有 M_Wall_Paint，保持所有引用的对象不变
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (620, 0)
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (300, 0)
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-360, 170)
tb.image = bpy.data.images.load(bc, check_existing=True)
tb.image.colorspace_settings.name = 'sRGB'
tb.interpolation = 'Smart'
nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])

tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-360, -160)
tr.image = bpy.data.images.load(rc, check_existing=True)
tr.image.colorspace_settings.name = 'Non-Color'
tr.interpolation = 'Smart'
nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])

bsdf.inputs["Metallic"].default_value = 0.0
if "IOR" in bsdf.inputs:
    bsdf.inputs["IOR"].default_value = 1.45


def wall_uv(ob):
    me = ob.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    mw = ob.matrix_world
    along_x = ob.dimensions.x >= ob.dimensions.y
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = mw @ me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = ((co.x if along_x else co.y) / TILE_U, co.z / WALL_H)
    me.update()


for n in WALLS:
    ob = bpy.data.objects.get(n)
    if not ob:
        print("缺对象", n)
        continue
    wall_uv(ob)
    if not ob.data.materials:
        ob.data.materials.append(mat)
    print("done", n, "| mats:", [m.name for m in ob.data.materials])

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved", BLEND)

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

for cam_name, tag in [("CAM_Entry", "wall_A_final_01_入口"),
                      ("CAM_Aisle", "wall_A_final_02_走道"),
                      ("CAM_Env_Door", "wall_A_final_03_门口外看")]:
    cam = bpy.data.objects.get(cam_name)
    if cam is None:
        print("缺相机", cam_name)
        continue
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, tag + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", tag)
print("DONE")
