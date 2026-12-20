# 修地面：贴图按 sRGB 直写 + 手算 UV（1 UV 单元 = 1.2m）+ 重新渲染
import bpy, os, math, sys
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\floor"
OUT = r"D:\CS423期末项目资源\06_Preview"
RES = 1024
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
os.makedirs(TEXDIR, exist_ok=True)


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


def grid_mask(res, cells, mortar_px):
    yy, xx = np.mgrid[0:res, 0:res]
    step = res / cells
    ix = (xx / step).astype(np.int32)
    iy = (yy / step).astype(np.int32)
    fx = xx - ix * step
    fy = yy - iy * step
    mortar = (fx < mortar_px) | (fy < mortar_px) | (fx > step - mortar_px) | (fy > step - mortar_px)
    return iy * cells + ix, mortar.astype(np.float64)


def fine_noise(res, scale, seed):
    rng = np.random.default_rng(seed)
    n = rng.random((res // scale + 2, res // scale + 2))
    return np.kron(n, np.ones((scale, scale)))[:res, :res]


def blur(a, k=3):
    out = a.copy()
    for _ in range(k):
        out = (out + np.roll(out, 1, 0) + np.roll(out, -1, 0) + np.roll(out, 1, 1) + np.roll(out, -1, 1)) / 5.0
    return out


def variant_a():
    res, cells = RES, 2
    tile_id, mortar = grid_mask(res, cells, 3)
    rng = np.random.default_rng(11)
    tint = rng.normal(0, 0.018, size=cells * cells)
    base = np.array([0.560, 0.560, 0.540])
    img = np.zeros((res, res, 3))
    for i in range(3):
        img[:, :, i] = base[i] + tint[tile_id]
    img += ((fine_noise(res, 2, 7) - 0.5) * 0.05)[:, :, None]
    img += ((blur(rng.random((res, res)), 2) - 0.5) * 0.02)[:, :, None]
    grout_col = np.array([0.415, 0.410, 0.400])
    img = img * (1 - mortar[:, :, None]) + grout_col * mortar[:, :, None]
    rough = np.full((res, res), 0.28) + (fine_noise(res, 4, 21) - 0.5) * 0.10
    rough = np.clip(rough, 0.05, 1.0) * (1 - mortar) + 0.75 * mortar
    save_png("floor_A_basecolor", img)
    save_png("floor_A_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


def variant_b():
    res = RES
    base = np.array([0.760, 0.750, 0.725])
    img = np.tile(base, (res, res, 1)).astype(np.float64)
    rng = np.random.default_rng(31)
    cloud = blur(rng.random((res, res)), 3) - 0.5
    img += (cloud * 0.045)[:, :, None]
    palette = np.array([
        [0.88, 0.87, 0.84], [0.64, 0.64, 0.62], [0.47, 0.47, 0.46],
        [0.32, 0.32, 0.33], [0.72, 0.68, 0.60], [0.82, 0.76, 0.68],
    ])
    for _ in range(2600):
        cx, cy = rng.integers(0, res), rng.integers(0, res)
        rx, ry = rng.integers(2, 9), rng.integers(2, 9)
        ang = rng.random() * math.pi
        col = palette[rng.integers(0, len(palette))] * (0.9 + 0.2 * rng.random())
        gx, gy = np.meshgrid(np.arange(cx - rx - 1, cx + rx + 2), np.arange(cy - ry - 1, cy + ry + 2))
        dx, dy = gx - cx, gy - cy
        ca, sa = math.cos(ang), math.sin(ang)
        u = (dx * ca + dy * sa) / rx
        v = (-dx * sa + dy * ca) / ry
        mask = (u * u + v * v) <= 1.0
        gxw, gyw = np.mod(gx, res), np.mod(gy, res)
        sub = img[gyw, gxw]
        sub[mask] = col
        img[gyw, gxw] = sub
    img += ((fine_noise(res, 2, 41) - 0.5) * 0.03)[:, :, None]
    rough = np.clip(np.full((res, res), 0.22) + (fine_noise(res, 3, 51) - 0.5) * 0.08, 0.05, 1.0)
    save_png("floor_B_basecolor", img)
    save_png("floor_B_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


def variant_c():
    res, cells = RES, 4
    tile_id, mortar = grid_mask(res, cells, 2)
    rng = np.random.default_rng(61)
    tint = rng.normal(0, 0.012, size=cells * cells)
    base = np.array([0.255, 0.262, 0.272])
    img = np.zeros((res, res, 3))
    for i in range(3):
        img[:, :, i] = base[i] + tint[tile_id]
    img += ((fine_noise(res, 2, 71) - 0.5) * 0.03)[:, :, None]
    grout_col = np.array([0.16, 0.165, 0.17])
    img = img * (1 - mortar[:, :, None]) + grout_col * mortar[:, :, None]
    rough = np.clip(np.full((res, res), 0.62) + (fine_noise(res, 4, 81) - 0.5) * 0.12, 0.05, 1.0)
    rough = rough * (1 - mortar) + 0.85 * mortar
    save_png("floor_C_basecolor", img)
    save_png("floor_C_roughness", np.dstack([rough] * 3), colorspace='Non-Color')


variant_a()
variant_b()
variant_c()
print("纹理重生成完成")

bpy.ops.wm.open_mainfile(filepath=BLEND)
floor = bpy.data.objects["SM_Floor"]
print("FLOOR scale", tuple(floor.scale), "dim", tuple(floor.dimensions),
      "rot", tuple(floor.rotation_euler), "loc", tuple(floor.location))

# ── 手算 UV：用世界坐标 / 1.2，保证 1 个 UV 单元 = 1.2 米，砖 = 0.6 / 0.3 米 ──
me = floor.data
uv_layer = me.uv_layers.active or me.uv_layers.new(name="UVMap")
mw = floor.matrix_world
TILE = 1.2
for poly in me.polygons:
    for li in poly.loop_indices:
        vi = me.loops[li].vertex_index
        co = mw @ me.vertices[vi].co
        uv_layer.data[li].uv = (co.x / TILE, co.y / TILE)
me.update()
print("UV done, sample", uv_layer.data[0].uv[:], uv_layer.data[1].uv[:])


def make_mat(name, base_png, rough_png):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (600, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (280, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-320, 160)
    tb.image = bpy.data.images.load(base_png, check_existing=True)
    tb.image.colorspace_settings.name = 'sRGB'
    nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-320, -140)
    tr.image = bpy.data.images.load(rough_png, check_existing=True)
    tr.image.colorspace_settings.name = 'Non-Color'
    nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


mats = {
    "A": make_mat("M_Floor_A_Tile", os.path.join(TEXDIR, "floor_A_basecolor.png"), os.path.join(TEXDIR, "floor_A_roughness.png")),
    "B": make_mat("M_Floor_B_Terrazzo", os.path.join(TEXDIR, "floor_B_basecolor.png"), os.path.join(TEXDIR, "floor_B_roughness.png")),
    "C": make_mat("M_Floor_C_DarkTile", os.path.join(TEXDIR, "floor_C_basecolor.png"), os.path.join(TEXDIR, "floor_C_roughness.png")),
}

sc = bpy.context.scene


def get_cam(name, loc, look, lens):
    cam_data = bpy.data.cameras.get(name + "_data") or bpy.data.cameras.new(name + "_data")
    cam_data.lens = lens
    ob = bpy.data.objects.get(name)
    if ob is None:
        ob = bpy.data.objects.new(name, cam_data)
        sc.collection.objects.link(ob)
    ob.location = loc
    d = np.array(look) - np.array(loc)
    ob.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    return ob


cam_wide = get_cam("CAM_Floor_Wide", (3.3, 2.45, 1.58), (-1.6, -2.6, 0.35), 22)
cam_low = get_cam("CAM_Floor_Low", (2.2, 1.9, 0.95), (-0.8, -0.6, 0.02), 28)

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 28
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

for ob in bpy.data.objects:
    if ob.type == 'MESH' and ob.name.startswith("REF_"):
        ob.hide_render = True

todo = ONLY or ["A", "B", "C"]
for key in todo:
    floor.data.materials.clear()
    floor.data.materials.append(mats[key])
    sc.camera = cam_wide
    sc.render.filepath = os.path.join(OUT, f"floor_{key}_广角.png")
    bpy.ops.render.render(write_still=True)
    sc.camera = cam_low
    sc.render.filepath = os.path.join(OUT, f"floor_{key}_近景.png")
    bpy.ops.render.render(write_still=True)
    print("rendered", key)
print("DONE")
