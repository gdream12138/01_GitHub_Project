# 墙面材质三方案：贴图生成 + 墙面 UV(世界坐标) + 三套材质渲染对比
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\wall"
OUT = r"D:\CS423期末项目资源\06_Preview"
RES = 1024
WALL_H = 2.8     # 竖向 1 UV = 整面墙高
TILE_U = 1.2     # 横向 1 UV = 1.2 米
os.makedirs(TEXDIR, exist_ok=True)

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
    """各向异性值噪声：sx/sy 为像素块尺寸"""
    rng = np.random.default_rng(seed)
    hh = int(res / sy) + 2
    ww = int(res / sx) + 2
    n = rng.random((hh, ww))
    n = np.kron(n, np.ones((int(sy), int(sx))))[:res, :res]
    return n


def paint_grain(res, base_rgb, seed, grain=0.012, cloud=0.02):
    yy, xx = np.mgrid[0:res, 0:res]
    img = np.tile(np.array(base_rgb), (res, res, 1)).astype(np.float64)
    g = noise2d(res, 2, 5, seed) - 0.5           # 像素颗粒（竖向补偿拉伸）
    c = noise2d(res, 64, 150, seed + 1) - 0.5    # 大尺度云斑
    img += (g * grain)[:, :, None]
    img += (c * cloud)[:, :, None]
    # 顶部略暗（模拟灯下渐变），底部略暗
    v = yy / (res - 1.0)
    shade = 1.0 - 0.045 * (1.0 - np.sin(np.pi * v))
    img *= shade[:, :, None]
    return img


def add_band(img, v0, v1, color, feather=2):
    """在 V 区间加一条颜色带（V 从下往上 0..1）"""
    res = img.shape[0]
    yy = np.mgrid[0:res, 0:res][0]
    v = yy / (res - 1.0)
    m = np.zeros((res, res))
    m[(v >= v0) & (v <= v1)] = 1.0
    if feather > 0:
        m = np.clip(m, 0, 1)
    # 轻噪声边缘，避免像贴纸
    edge_n = (noise2d(res, 2, 2, 77) - 0.5) * 0.004
    vv = v + edge_n
    m = ((vv >= v0) & (vv <= v1)).astype(np.float64)
    img[:] = img * (1 - m[:, :, None]) + np.array(color) * m[:, :, None]
    return img


# ── 方案 A：暖白细磨砂 ──
imgA = paint_grain(RES, (0.815, 0.805, 0.775), 101, grain=0.010, cloud=0.018)
save_png("wall_A_basecolor", imgA)
save_png("wall_A_roughness", np.dstack([np.full((RES, RES), 0.88)] * 3), colorspace='Non-Color')

# ── 方案 B：深灰墙裙（0–1.05m）+ 白腰线（1.05–1.14m）+ 暖白上墙 ──
imgB = paint_grain(RES, (0.830, 0.820, 0.790), 201, grain=0.010, cloud=0.016)
imgB = add_band(imgB, 0.0, 1.05 / WALL_H, (0.225, 0.235, 0.240))     # 墙裙
imgB = add_band(imgB, 1.05 / WALL_H, 1.14 / WALL_H, (0.880, 0.875, 0.855))  # 腰线
# 墙裙自身加一点竖向细纹（护墙板的观感）
yy = np.mgrid[0:RES, 0:RES][0] / (RES - 1.0)
skirt = (yy <= 1.05 / WALL_H).astype(np.float64)
stripe = ((np.mgrid[0:RES, 0:RES][1] % 43) < 2).astype(np.float64) * 0.012
imgB += (stripe * skirt)[:, :, None]
save_png("wall_B_basecolor", imgB)
roughB = np.full((RES, RES), 0.86)
roughB[yy <= 1.05 / WALL_H] = 0.52
roughB[(yy > 1.05 / WALL_H) & (yy <= 1.14 / WALL_H)] = 0.42
save_png("wall_B_roughness", np.dstack([roughB] * 3), colorspace='Non-Color')

# ── 方案 C：暖白墙 + 品牌绿腰线带（2.34–2.56m）──
imgC = paint_grain(RES, (0.820, 0.810, 0.780), 301, grain=0.010, cloud=0.016)
imgC = add_band(imgC, 2.34 / WALL_H, 2.56 / WALL_H, (0.020, 0.260, 0.240))
# 绿带上沿一条细白线
imgC = add_band(imgC, 2.56 / WALL_H, 2.60 / WALL_H, (0.90, 0.90, 0.88))
save_png("wall_C_basecolor", imgC)
roughC = np.full((RES, RES), 0.86)
roughC[(yy > 2.34 / WALL_H) & (yy <= 2.60 / WALL_H)] = 0.40
save_png("wall_C_roughness", np.dstack([roughC] * 3), colorspace='Non-Color')

print("墙贴图生成完成")

# ── 应用 UV + 材质 ──
bpy.ops.wm.open_mainfile(filepath=BLEND)


def wall_uv(ob):
    me = ob.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    mw = ob.matrix_world
    along_x = ob.dimensions.x >= ob.dimensions.y
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = mw @ me.vertices[me.loops[li].vertex_index].co
            u = (co.x if along_x else co.y) / TILE_U
            v = co.z / WALL_H
            uv.data[li].uv = (u, v)
    me.update()


for n in WALLS:
    ob = bpy.data.objects.get(n)
    if ob is None:
        print("缺对象", n)
        continue
    wall_uv(ob)
    print("uv set", n, tuple(round(v, 3) for v in ob.dimensions))


def make_mat(name, bc, rc):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (620, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (300, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-360, 170)
    tb.image = bpy.data.images.load(bc, check_existing=True)
    tb.image.colorspace_settings.name = 'sRGB'
    nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-360, -160)
    tr.image = bpy.data.images.load(rc, check_existing=True)
    tr.image.colorspace_settings.name = 'Non-Color'
    nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


mats = {}
for key in ("A", "B", "C"):
    mats[key] = make_mat(f"M_Wall_{key}",
                         os.path.join(TEXDIR, f"wall_{key}_basecolor.png"),
                         os.path.join(TEXDIR, f"wall_{key}_roughness.png"))

sc = bpy.context.scene


def get_cam(name):
    ob = bpy.data.objects.get(name)
    return ob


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

cams = [("CAM_Entry", "入口"), ("CAM_Aisle", "走道")]

for key, mat in mats.items():
    for n in WALLS:
        ob = bpy.data.objects.get(n)
        if ob:
            ob.data.materials.clear()
            ob.data.materials.append(mat)
    for cam_name, tag in cams:
        cam = get_cam(cam_name)
        if cam is None:
            continue
        sc.camera = cam
        sc.render.filepath = os.path.join(OUT, f"wall_{key}_{tag}.png")
        bpy.ops.render.render(write_still=True)
        print("rendered", key, tag)

print("DONE")
