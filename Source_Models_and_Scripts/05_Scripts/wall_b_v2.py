# B 方案调亮重渲：墙裙 0.30、腰线更明显
import bpy, os
import numpy as np

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\wall"
OUT = r"D:\CS423期末项目资源\06_Preview"
RES = 1024
WALL_H = 2.8
WALLS = ["SM_Wall_Back", "SM_Wall_Front_L", "SM_Wall_Front_R",
         "SM_Wall_Front_Lintel", "SM_Wall_Left", "SM_Wall_Right"]


def save_png(name, rgb, colorspace='sRGB'):
    h, w, _ = rgb.shape
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0, 1).astype(np.float32)
    img = bpy.data.images.new(name, width=w, height=h, alpha=False, float_buffer=False)
    img.colorspace_settings.name = colorspace
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = os.path.join(TEXDIR, name + ".png")
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def noise2d(res, sx, sy, seed):
    rng = np.random.default_rng(seed)
    n = rng.random((int(res / sy) + 2, int(res / sx) + 2))
    return np.kron(n, np.ones((int(sy), int(sx))))[:res, :res]


yy, xx = np.mgrid[0:RES, 0:RES]
v = yy / (RES - 1.0)
H = WALL_H

img = np.tile(np.array([0.830, 0.820, 0.790]), (RES, RES, 1)).astype(np.float64)
img += ((noise2d(RES, 2, 5, 401) - 0.5) * 0.010)[:, :, None]
img += ((noise2d(RES, 64, 150, 402) - 0.5) * 0.016)[:, :, None]

skirt_top = 1.05 / H
rail_top = 1.16 / H
skirt = v <= skirt_top
rail = (v > skirt_top) & (v <= rail_top)
img[skirt] = np.array([0.300, 0.305, 0.310])
img[rail] = np.array([0.900, 0.895, 0.875])
# 墙裙竖向细纹
stripe = ((xx % 43) < 2).astype(np.float64) * 0.010
img += (stripe * skirt)[:, :, None]
save_png("wall_B_basecolor", img)

rough = np.full((RES, RES), 0.86)
rough[skirt] = 0.55
rough[rail] = 0.40
save_png("wall_B_roughness", np.dstack([rough] * 3), colorspace='Non-Color')
print("B 贴图重生成")

bpy.ops.wm.open_mainfile(filepath=BLEND)

mat = bpy.data.materials.get("M_Wall_B") or bpy.data.materials.new("M_Wall_B")
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (620, 0)
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (300, 0)
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-360, 170)
tb.image = bpy.data.images.load(os.path.join(TEXDIR, "wall_B_basecolor.png"), check_existing=True)
tb.image.colorspace_settings.name = 'sRGB'
nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-360, -160)
tr.image = bpy.data.images.load(os.path.join(TEXDIR, "wall_B_roughness.png"), check_existing=True)
tr.image.colorspace_settings.name = 'Non-Color'
nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])

# UV 需要重建（blend 未保存过 UV）
def wall_uv(ob):
    me = ob.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    mw = ob.matrix_world
    along_x = ob.dimensions.x >= ob.dimensions.y
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = mw @ me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = ((co.x if along_x else co.y) / 1.2, co.z / WALL_H)
    me.update()

for n in WALLS:
    ob = bpy.data.objects.get(n)
    if ob:
        wall_uv(ob)
        ob.data.materials.clear()
        ob.data.materials.append(mat)

sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 32
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

for cam_name, tag in [("CAM_Entry", "入口"), ("CAM_Aisle", "走道")]:
    sc.camera = bpy.data.objects[cam_name]
    sc.render.filepath = os.path.join(OUT, f"wall_B_{tag}.png")
    bpy.ops.render.render(write_still=True)
    print("rendered B", tag)
print("DONE")
