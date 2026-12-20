# 落地天花/顶灯方案 A（矿棉板 600 + 磨砂扩散灯板）到 便利店_Store.blend
import bpy, os, shutil
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
BACKUP = r"D:\CS423期末项目资源\01_Blender\_backup\便利店_Store_before_ceiling.blend"
TEXDIR = r"D:\CS423期末项目资源\03_Textures\ceiling"
OUT = r"D:\CS423期末项目资源\06_Preview"
PANELS = ["SM_LightPanel_01", "SM_LightPanel_02", "SM_LightPanel_03", "SM_LightPanel_04"]

os.makedirs(os.path.dirname(BACKUP), exist_ok=True)
if not os.path.exists(BACKUP):
    shutil.copy2(BLEND, BACKUP)
    print("backup ->", BACKUP)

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
    me = ob.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    mw = ob.matrix_world
    xs = [(mw @ v.co).x for v in me.vertices]
    ys = [(mw @ v.co).y for v in me.vertices]
    minx, maxx, miny, maxy = min(xs), max(xs), min(ys), max(ys)
    sx, sy = max(maxx - minx, 1e-5), max(maxy - miny, 1e-5)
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


def rebuild(mat, base_png=None, rough_png=None, emit_png=None, emit_strength=0.0):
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
        tb.interpolation = 'Smart'
        nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    if rough_png:
        tr = nt.nodes.new("ShaderNodeTexImage"); tr.location = (-320, -120)
        tr.image = bpy.data.images.load(rough_png, check_existing=True)
        tr.image.colorspace_settings.name = 'Non-Color'
        nt.links.new(tr.outputs["Color"], bsdf.inputs["Roughness"])
    if emit_png:
        te = nt.nodes.new("ShaderNodeTexImage"); te.location = (-320, -420)
        te.image = bpy.data.images.load(emit_png, check_existing=True)
        te.image.colorspace_settings.name = 'sRGB'
        nt.links.new(te.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    bsdf.inputs["Metallic"].default_value = 0.0
    return bsdf


# 天花：直接改造 M_Ceiling
mceil = bpy.data.materials.get("M_Ceiling")
rebuild(mceil,
        base_png=os.path.join(TEXDIR, "ceiling_mineral_basecolor.png"),
        rough_png=os.path.join(TEXDIR, "ceiling_mineral_roughness.png"))
print("天花材质改好, users:", mceil.users)

# 灯板：直接改造 M_Light_Panel（4 块共用）
mpanel = bpy.data.materials.get("M_Light_Panel")
panel_bsdf = rebuild(mpanel,
                     base_png=None, rough_png=None,
                     emit_png=os.path.join(TEXDIR, "panel_P1_soft.png"),
                     emit_strength=4.5)
panel_bsdf.inputs["Base Color"].default_value = (0.95, 0.95, 0.92, 1.0)
panel_bsdf.inputs["Roughness"].default_value = 0.22
print("灯板材质改好, users:", mpanel.users)

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved", BLEND)

# 渲染确认图
sc = bpy.context.scene


def get_cam(name, loc, look, lens):
    cd = bpy.data.cameras.get(name + "_d") or bpy.data.cameras.new(name + "_d")
    cd.lens = lens
    ob = bpy.data.objects.get(name)
    created = False
    if ob is None:
        ob = bpy.data.objects.new(name, cd)
        sc.collection.objects.link(ob)
        created = True
    ob.location = loc
    d = np.array(look) - np.array(loc)
    ob.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    return ob, created


cam_up, created = get_cam("CAM_LookUp", (0.8, 1.9, 1.45), (-1.2, -1.0, 2.75), 24)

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

for cam, tag in ((cam_up, "ceil_A_final_01_仰视"),
                 (bpy.data.objects.get("CAM_Entry"), "ceil_A_final_02_入口"),
                 (bpy.data.objects.get("CAM_Aisle"), "ceil_A_final_03_走道")):
    if cam is None:
        continue
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, tag + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", tag)

# 临时相机用完删除，保持场景干净
if created:
    ob = bpy.data.objects.get("CAM_LookUp")
    if ob:
        bpy.data.objects.remove(ob, do_unlink=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print("临时相机已移除并重新保存")
print("DONE")
