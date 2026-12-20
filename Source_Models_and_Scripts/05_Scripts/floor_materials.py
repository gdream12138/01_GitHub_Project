# 便利店地面材质方案：程序化生成贴图 + 赋给 SM_Floor + 渲染三张对比图
# 每套贴图对应 1.2m × 1.2m 的地面，靠 UV 平铺
import bpy, os, math
import numpy as np

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\floor"
OUT = r"D:\CS423期末项目资源\06_Preview"
RES = 1024
os.makedirs(TEXDIR, exist_ok=True)
os.makedirs(OUT, exist_ok=True)


def srgb2lin(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def save_png(name, rgb, colorspace='sRGB'):
    """rgb: HxWx3 in display(sRGB) values for color maps, or raw for data maps"""
    h, w, _ = rgb.shape
    if colorspace == 'sRGB':
        data = srgb2lin(np.clip(rgb, 0, 1))
    else:
        data = np.clip(rgb, 0, 1)
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[:, :, :3] = data.astype(np.float32)
    img = bpy.data.images.new(name, width=w, height=h, alpha=False, float_buffer=False)
    img.colorspace_settings.name = colorspace
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = os.path.join(TEXDIR, name + ".png")
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    return os.path.join(TEXDIR, name + ".png")


def grid_mask(res, cells, mortar_px):
    """返回 (tile id 图, 砖缝 mask) ；cells=每个方向几块砖"""
    yy, xx = np.mgrid[0:res, 0:res]
    step = res / cells
    ix = (xx / step).astype(np.int32)
    iy = (yy / step).astype(np.int32)
    fx = xx - ix * step
    fy = yy - iy * step
    mortar = (fx < mortar_px) | (fy < mortar_px) | (fx > step - mortar_px) | (fy > step - mortar_px)
    tile_id = iy * cells + ix
    return tile_id, mortar.astype(np.float64)


def fine_noise(res, scale, seed):
    rng = np.random.default_rng(seed)
    n = rng.random((res // scale + 2, res // scale + 2))
    n = np.kron(n, np.ones((scale, scale)))[:res, :res]
    return n


def blur(a, k=3):
    out = a.copy()
    for _ in range(k):
        out = (out + np.roll(out, 1, 0) + np.roll(out, -1, 0) + np.roll(out, 1, 1) + np.roll(out, -1, 1)) / 5.0
    return out


# ───────────────── 方案 A：浅灰哑光方砖 600×600 ─────────────────
def variant_a():
    res = RES
    cells = 2                     # 1.2m 画布 → 2×2 块 600mm 砖
    tile_id, mortar = grid_mask(res, cells, 3)
    rng = np.random.default_rng(11)
    tint = rng.normal(0, 0.018, size=cells * cells)
    base = np.array([0.545, 0.545, 0.525])
    img = np.zeros((res, res, 3))
    for i in range(3):
        layer = base[i] + tint[tile_id]
        img[:, :, i] = layer
    speck = (fine_noise(res, 2, 7) - 0.5) * 0.05
    img += speck[:, :, None]
    cloud = blur(rng.random((res, res)), 2) - 0.5
    img += (cloud * 0.02)[:, :, None]
    grout_col = np.array([0.40, 0.395, 0.385])
    img = img * (1 - mortar[:, :, None]) + grout_col * mortar[:, :, None]

    rough = np.full((res, res), 0.30)
    rough += (fine_noise(res, 4, 21) - 0.5) * 0.10
    rough = np.clip(rough, 0.05, 1.0) * (1 - mortar) + 0.78 * mortar
    save_png("floor_A_basecolor", img)
    save_png("floor_A_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


# ───────────────── 方案 B：米白水磨石 ─────────────────
def variant_b():
    res = RES
    yy, xx = np.mgrid[0:res, 0:res]
    base = np.array([0.735, 0.725, 0.700])
    img = np.tile(base, (res, res, 1)).astype(np.float64)
    # 云状色差
    rng = np.random.default_rng(31)
    cloud = blur(rng.random((res, res)), 3) - 0.5
    img += (cloud * 0.05)[:, :, None]
    # 骨料：随机椭圆色斑（环绕平铺保证接缝无缝）
    palette = np.array([
        [0.86, 0.85, 0.82], [0.62, 0.62, 0.60], [0.45, 0.45, 0.44],
        [0.30, 0.30, 0.31], [0.70, 0.66, 0.58], [0.80, 0.74, 0.66],
    ])
    for _ in range(2600):
        cx, cy = rng.integers(0, res), rng.integers(0, res)
        rx = rng.integers(2, 9)
        ry = rng.integers(2, 9)
        ang = rng.random() * math.pi
        col = palette[rng.integers(0, len(palette))] * (0.9 + 0.2 * rng.random())
        x0, x1 = cx - rx - 1, cx + rx + 2
        y0, y1 = cy - ry - 1, cy + ry + 2
        sx = np.arange(x0, x1)
        sy = np.arange(y0, y1)
        gx, gy = np.meshgrid(sx, sy)
        dx, dy = gx - cx, gy - cy
        ca, sa = math.cos(ang), math.sin(ang)
        u = (dx * ca + dy * sa) / rx
        v = (-dx * sa + dy * ca) / ry
        mask = (u * u + v * v) <= 1.0
        gxw = np.mod(gx, res)
        gyw = np.mod(gy, res)
        sub = img[gyw, gxw]
        sub[mask] = col
        img[gyw, gxw] = sub
    speck = (fine_noise(res, 2, 41) - 0.5) * 0.03
    img += speck[:, :, None]
    rough = np.full((res, res), 0.22) + (fine_noise(res, 3, 51) - 0.5) * 0.08
    rough = np.clip(rough, 0.05, 1.0)
    save_png("floor_B_basecolor", img)
    save_png("floor_B_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


# ───────────────── 方案 C：深灰防滑砖 300×300 ─────────────────
def variant_c():
    res = RES
    cells = 4                     # 1.2m → 4×4 块 300mm 砖
    tile_id, mortar = grid_mask(res, cells, 2)
    rng = np.random.default_rng(61)
    tint = rng.normal(0, 0.012, size=cells * cells)
    base = np.array([0.175, 0.180, 0.190])
    img = np.zeros((res, res, 3))
    for i in range(3):
        img[:, :, i] = base[i] + tint[tile_id]
    img += ((fine_noise(res, 2, 71) - 0.5) * 0.03)[:, :, None]
    grout_col = np.array([0.11, 0.115, 0.12])
    img = img * (1 - mortar[:, :, None]) + grout_col * mortar[:, :, None]
    rough = np.full((res, res), 0.62) + (fine_noise(res, 4, 81) - 0.5) * 0.12
    rough = np.clip(rough, 0.05, 1.0) * (1 - mortar) + 0.85 * mortar
    save_png("floor_C_basecolor", img)
    save_png("floor_C_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


variant_a()
variant_b()
variant_c()
print("纹理生成完成")

# ───────────────── 材质 + 赋给 SM_Floor ─────────────────
bpy.ops.wm.open_mainfile(filepath=BLEND)
floor = bpy.data.objects["SM_Floor"]


def make_floor_mat(name, base_png, rough_png, tile_m=1.2):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (600, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (280, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    tex_b = nt.nodes.new("ShaderNodeTexImage")
    tex_b.location = (-320, 160)
    tex_b.image = bpy.data.images.load(base_png, check_existing=True)
    tex_b.image.colorspace_settings.name = 'sRGB'
    nt.links.new(tex_b.outputs["Color"], bsdf.inputs["Base Color"])

    tex_r = nt.nodes.new("ShaderNodeTexImage")
    tex_r.location = (-320, -140)
    tex_r.image = bpy.data.images.load(rough_png, check_existing=True)
    tex_r.image.colorspace_settings.name = 'Non-Color'
    nt.links.new(tex_r.outputs["Color"], bsdf.inputs["Roughness"])

    bsdf.inputs["Metallic"].default_value = 0.0
    if "IOR" in bsdf.inputs:
        bsdf.inputs["IOR"].default_value = 1.45
    return mat


mats = {
    "A": make_floor_mat("M_Floor_A_Tile", os.path.join(TEXDIR, "floor_A_basecolor.png"), os.path.join(TEXDIR, "floor_A_roughness.png")),
    "B": make_floor_mat("M_Floor_B_Terrazzo", os.path.join(TEXDIR, "floor_B_basecolor.png"), os.path.join(TEXDIR, "floor_B_roughness.png")),
    "C": make_floor_mat("M_Floor_C_DarkTile", os.path.join(TEXDIR, "floor_C_basecolor.png"), os.path.join(TEXDIR, "floor_C_roughness.png")),
}

# UV：立方投影，cube_size=1.2 → 1 个 UV 单元 = 1.2 米
for o in bpy.context.view_layer.objects:
    o.select_set(False)
floor.select_set(True)
bpy.context.view_layer.objects.active = floor
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.cube_project(cube_size=1.2)
bpy.ops.object.mode_set(mode='OBJECT')

# ───────────────── 相机 ─────────────────
sc = bpy.context.scene


def make_cam(name, loc, look, lens):
    cam_data = bpy.data.cameras.get(name + "_data") or bpy.data.cameras.new(name + "_data")
    cam_data.lens = lens
    ob = bpy.data.objects.get(name)
    if ob is None:
        ob = bpy.data.objects.new(name, cam_data)
        sc.collection.objects.link(ob)
    ob.location = loc
    d = (np.array(look) - np.array(loc))
    d = d / np.linalg.norm(d)
    import mathutils
    ob.rotation_euler = mathutils.Vector(d).to_track_quat('-Z', 'Y').to_euler()
    return ob


cam_wide = make_cam("CAM_Floor_Wide", (3.3, 2.45, 1.58), (-1.6, -2.6, 0.35), 22)
cam_low = make_cam("CAM_Floor_Low", (2.2, 1.9, 0.95), (-0.8, -0.6, 0.02), 28)

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 28
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.render.film_transparent = False
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

# 只保留需要的集合可见性：冻结参考人体
for ob in bpy.data.objects:
    if ob.type == 'MESH' and ob.name.startswith("REF_"):
        ob.hide_render = True

for key, mat in mats.items():
    floor.data.materials.clear()
    floor.data.materials.append(mat)
    sc.camera = cam_wide
    sc.render.filepath = os.path.join(OUT, f"floor_{key}_广角.png")
    bpy.ops.render.render(write_still=True)
    sc.camera = cam_low
    sc.render.filepath = os.path.join(OUT, f"floor_{key}_近景.png")
    bpy.ops.render.render(write_still=True)
    print("rendered", key)

print("全部完成")
