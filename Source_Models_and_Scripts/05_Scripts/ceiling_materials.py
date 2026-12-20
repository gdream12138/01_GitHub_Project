# 天花板 + 顶灯 三方案：矿棉板 / 石膏平整 + 三种灯板扩散贴图
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\ceiling"
OUT = r"D:\CS423期末项目资源\06_Preview"
RES = 1024
os.makedirs(TEXDIR, exist_ok=True)

PANELS = ["SM_LightPanel_01", "SM_LightPanel_02", "SM_LightPanel_03", "SM_LightPanel_04"]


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


# ───────── 天花贴图 1：矿棉吸音板 600×600 ─────────
def ceiling_mineral():
    res = RES
    cells = 2                       # 1.2m 画布 → 2×2 块 600mm 板
    yy, xx = np.mgrid[0:res, 0:res]
    step = res / cells
    ix = (xx / step).astype(int)
    iy = (yy / step).astype(int)
    fx = xx - ix * step
    fy = yy - iy * step
    seam = (fx < 2) | (fy < 2)
    rng = np.random.default_rng(901)
    tint = rng.normal(0, 0.012, size=cells * cells)
    base = np.array([0.845, 0.842, 0.826])
    img = np.zeros((res, res, 3))
    for i in range(3):
        img[:, :, i] = base[i] + tint[iy * cells + ix]
    # 矿棉孔点：细密随机小点
    for _ in range(26000):
        cx, cy = rng.integers(0, res), rng.integers(0, res)
        r = rng.integers(0, 2)
        img[max(0, cy - r):cy + r + 1, max(0, cx - r):cx + r + 1] *= (0.90 + 0.10 * rng.random())
    img += ((noise2d(res, 2, 2, 902) - 0.5) * 0.02)[:, :, None]
    seam_col = np.array([0.655, 0.655, 0.640])
    img = img * (1 - seam[:, :, None]) + seam_col * seam[:, :, None]
    save_png("ceiling_mineral_basecolor", img)
    rough = np.clip(np.full((res, res), 0.94) + (noise2d(res, 4, 4, 903) - 0.5) * 0.04, 0.05, 1.0)
    save_png("ceiling_mineral_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


# ───────── 天花贴图 2：石膏板平整（大板缝 1.2m）─────────
def ceiling_plaster():
    res = RES
    yy, xx = np.mgrid[0:res, 0:res]
    img = np.tile(np.array([0.878, 0.875, 0.860]), (res, res, 1)).astype(np.float64)
    img += ((noise2d(res, 3, 3, 911) - 0.5) * 0.014)[:, :, None]
    img += ((noise2d(res, 120, 120, 912) - 0.5) * 0.030)[:, :, None]
    seam = (xx < 2) | (yy < 2)
    img = img * (1 - seam[:, :, None]) + np.array([0.775, 0.775, 0.765]) * seam[:, :, None]
    save_png("ceiling_plaster_basecolor", img)
    save_png("ceiling_plaster_roughness", np.dstack([np.full((res, res), 0.95)] * 3), colorspace='Non-Color')


# ───────── 灯板贴图：P1 磨砂渐变 ─────────
def panel_soft(name, frame=None, stripes=0):
    res = RES
    yy, xx = np.mgrid[0:res, 0:res]
    u = xx / (res - 1.0) * 2 - 1
    v = yy / (res - 1.0) * 2 - 1
    # 边缘柔和衰减（扩散板观感）
    edge = np.maximum(np.abs(u), np.abs(v))
    falloff = np.clip(1.0 - 0.35 * np.clip((edge - 0.55) / 0.45, 0, 1) ** 1.6, 0.55, 1.0)
    lum = falloff
    if stripes:
        # 两条纵向亮带
        band1 = np.exp(-((u + 0.55) ** 2) / 0.020)
        band2 = np.exp(-((u - 0.55) ** 2) / 0.020)
        lum = 0.32 + 0.68 * np.clip(band1 + band2, 0, 1) * falloff
    # 微棱镜纹理（竖向细纹）
    prism = 0.985 + 0.015 * np.sin(v * math.pi * 60)
    lum = lum * prism
    img = np.dstack([lum * 1.00, lum * 0.975, lum * 0.935])   # 暖白 4000K 观感
    if frame is not None:
        f = 0.035
        border = (np.abs(u) > 1 - f * 2) | (np.abs(v) > 1 - f * 2)
        img[border] = np.array(frame)
    save_png(name, img)


def panel_twin(name):
    """双联灯盘：1.2×0.6 面板拆成两格 600×600，中间与四周有深灰边框"""
    res = RES
    yy, xx = np.mgrid[0:res, 0:res]
    u = xx / (res - 1.0)
    v = yy / (res - 1.0)
    edge = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))
    lum = np.full((res, res), 0.92)
    # 每格中心的柔和扩散衰减
    cu = np.abs(u - 0.25)
    cu2 = np.abs(u - 0.75)
    cv = np.abs(v - 0.5)
    fall = np.clip(1.0 - 0.30 * (np.maximum(cu / 0.25, cv / 0.5) ** 1.5), 0.6, 1.0)
    fall2 = np.clip(1.0 - 0.30 * (np.maximum(cu2 / 0.25, cv / 0.5) ** 1.5), 0.6, 1.0)
    lum = np.where(u < 0.5, fall, fall2)
    lum = lum * (0.985 + 0.015 * np.sin(v * math.pi * 60))
    img = np.dstack([lum * 1.00, lum * 0.975, lum * 0.945])
    border = (edge < 0.018) | (np.abs(u - 0.5) < 0.010)
    img[border] = np.array([0.42, 0.43, 0.44])
    save_png(name, img)


ceiling_mineral()
ceiling_plaster()
panel_soft("panel_P1_soft")
panel_soft("panel_P2_framed", frame=(0.58, 0.59, 0.60))
panel_twin("panel_P3_twin")
print("贴图生成完成")

# ───────── 应用 ─────────
bpy.ops.wm.open_mainfile(filepath=BLEND)

ceil = bpy.data.objects["SM_Ceiling"]


def ceil_uv(ob):
    me = ob.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    mw = ob.matrix_world
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = mw @ me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (co.x / 1.2, co.y / 1.2)
    me.update()


def panel_uv(ob):
    """灯板：把每个面的 UV 拉伸到 0..1（顶/底面按长宽归一）"""
    me = ob.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    mw = ob.matrix_world
    xs = [ (mw @ v.co).x for v in me.vertices ]
    ys = [ (mw @ v.co).y for v in me.vertices ]
    minx, maxx = min(xs), max(xs)
    miny, maxy = min(ys), max(ys)
    sx = max(maxx - minx, 1e-5)
    sy = max(maxy - miny, 1e-5)
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = mw @ me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = ((co.x - minx) / sx, (co.y - miny) / sy)
    me.update()


ceil_uv(ceil)
for n in PANELS:
    ob = bpy.data.objects.get(n)
    if ob:
        panel_uv(ob)


def make_mat(name, base_png=None, rough_png=None, base_rgb=None, rough=0.9,
             emit_png=None, emit_strength=0.0, emit_rgb=(1, 1, 1)):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (700, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (380, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if base_png:
        tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-320, 220)
        tb.image = bpy.data.images.load(base_png, check_existing=True)
        tb.image.colorspace_settings.name = 'sRGB'
        nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = (*base_rgb, 1.0)

    if rough_png:
        tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-320, -120)
        tr.image = bpy.data.images.load(rough_png, check_existing=True)
        tr.image.colorspace_settings.name = 'Non-Color'
        nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])
    else:
        bsdf.inputs["Roughness"].default_value = rough

    if emit_png:
        te = nt.nodes.new("ShaderNodeTexImage"); te.location = (-320, -420)
        te.image = bpy.data.images.load(emit_png, check_existing=True)
        te.image.colorspace_settings.name = 'sRGB'
        nt.links.new(te.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    elif emit_strength > 0:
        bsdf.inputs["Emission Color"].default_value = (*emit_rgb, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength

    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


ceil_mats = {
    "mineral": make_mat("M_Ceiling_Mineral",
                        os.path.join(TEXDIR, "ceiling_mineral_basecolor.png"),
                        os.path.join(TEXDIR, "ceiling_mineral_roughness.png")),
    "plaster": make_mat("M_Ceiling_Plaster",
                        os.path.join(TEXDIR, "ceiling_plaster_basecolor.png"),
                        os.path.join(TEXDIR, "ceiling_plaster_roughness.png")),
}
panel_mats = {
    "P1": make_mat("M_LightPanel_P1",
                   base_rgb=(0.95, 0.95, 0.92), rough=0.22,
                   emit_png=os.path.join(TEXDIR, "panel_P1_soft.png"), emit_strength=4.5),
    "P2": make_mat("M_LightPanel_P2",
                   base_rgb=(0.95, 0.95, 0.92), rough=0.22,
                   emit_png=os.path.join(TEXDIR, "panel_P2_framed.png"), emit_strength=4.2),
    "P3": make_mat("M_LightPanel_P3",
                   base_rgb=(0.95, 0.95, 0.92), rough=0.22,
                   emit_png=os.path.join(TEXDIR, "panel_P3_twin.png"), emit_strength=4.6),
}

sc = bpy.context.scene
# 临时仰视机位
def get_cam(name, loc, look, lens):
    cd = bpy.data.cameras.get(name + "_d") or bpy.data.cameras.new(name + "_d")
    cd.lens = lens
    ob = bpy.data.objects.get(name)
    if ob is None:
        ob = bpy.data.objects.new(name, cd)
        sc.collection.objects.link(ob)
    ob.location = loc
    d = np.array(look) - np.array(loc)
    ob.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    return ob


cam_up = get_cam("CAM_LookUp", (0.8, 1.9, 1.45), (-1.2, -1.0, 2.75), 24)
cam_wide = bpy.data.objects.get("CAM_Entry")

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

variants = {
    "A": ("mineral", "P1"),
    "B": ("plaster", "P2"),
    "C": ("mineral", "P3"),
}
for key, (ck, pk) in variants.items():
    ceil.data.materials.clear()
    ceil.data.materials.append(ceil_mats[ck])
    for n in PANELS:
        ob = bpy.data.objects.get(n)
        if ob:
            ob.data.materials.clear()
            ob.data.materials.append(panel_mats[pk])
    for cam, tag in ((cam_up, "仰视"), (cam_wide, "入口")):
        if cam is None:
            continue
        sc.camera = cam
        sc.render.filepath = os.path.join(OUT, f"ceil_{key}_{tag}.png")
        bpy.ops.render.render(write_still=True)
        print("rendered", key, tag)
print("DONE")
