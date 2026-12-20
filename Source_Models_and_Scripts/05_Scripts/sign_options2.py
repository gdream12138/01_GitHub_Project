# 便利店招牌方案 v2：正对招牌中心渲染，灯箱自发光加强
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
FONT = r"C:\Windows\Fonts\bahnschrift.ttf"

bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene

font = bpy.data.fonts.load(FONT)
cu = bpy.data.curves.new("StoreText_c", type='FONT')
cu.body = "Store"
cu.font = font
cu.size = 0.5
cu.align_x = 'CENTER'
cu.align_y = 'CENTER'
cu.extrude = 0.004
cu.resolution_u = 8
ob = bpy.data.objects.new("SM_Facade_SignText", cu)
sc.collection.objects.link(ob)
ob.rotation_euler = (math.radians(90), 0, math.radians(180))
bpy.context.view_layer.objects.active = ob
ob.select_set(True)
bpy.ops.object.convert(target='MESH')
bpy.context.view_layer.update()

TARGET_W = 1.14
s = TARGET_W / max(ob.dimensions.x, 1e-6)
ob.scale = (s, s, s)
bpy.context.view_layer.update()
print(f"文字尺寸 -> {ob.dimensions.x:.3f} x {ob.dimensions.y:.3f} x {ob.dimensions.z:.3f}")
ob.location = (-0.44, 3.246, 2.52)

mt = bpy.data.materials.new("M_Facade_SignText")
mt.use_nodes = True
nt = mt.node_tree
nt.nodes.clear()
o1 = nt.nodes.new("ShaderNodeOutputMaterial")
b1 = nt.nodes.new("ShaderNodeBsdfPrincipled")
nt.links.new(b1.outputs["BSDF"], o1.inputs["Surface"])
ob.data.materials.append(mt)


def bsdf_of(n):
    return next(x for x in bpy.data.materials[n].node_tree.nodes if x.type == 'BSDF_PRINCIPLED')


sign_b, logo_b = bsdf_of("M_Facade_Sign"), bsdf_of("M_Facade_Logo")


def set_pbr(b, base, emit=(0, 0, 0, 1), estr=0.0, rough=0.35):
    b.inputs["Base Color"].default_value = base
    b.inputs["Emission Color"].default_value = emit
    b.inputs["Emission Strength"].default_value = estr
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = 0.0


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

bg = next((n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg:
    bg.inputs["Color"].default_value = (0.035, 0.045, 0.07, 1.0)
    bg.inputs["Strength"].default_value = 3.0

ld = bpy.data.lights.new("SignPrev", type='AREA')
ld.energy = 260
ld.size = 3.0
ld.color = (1.0, 0.93, 0.82)
lamp = bpy.data.objects.new("SignPrev", ld)
sc.collection.objects.link(lamp)
lamp.location = (0.6, 8.6, 3.4)
lamp.rotation_euler = (math.radians(-58), 0, math.radians(6))


def shoot(name, loc, look, lens):
    cd = bpy.data.cameras.new("TmpCam_d")
    cd.lens = lens
    cam = bpy.data.objects.new("TmpCam", cd)
    sc.collection.objects.link(cam)
    cam.location = loc
    d = np.array(look) - np.array(loc)
    cam.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    print("rendered", name)


def scheme_A():
    set_pbr(sign_b, (0.90, 0.94, 1.00, 1), emit=(0.72, 0.86, 1.00, 1), estr=3.6, rough=0.28)
    set_pbr(logo_b, (0.020, 0.300, 0.280, 1), emit=(0.05, 0.55, 0.50, 1), estr=1.4, rough=0.35)
    set_pbr(b1, (0.020, 0.290, 0.270, 1), estr=0.0, rough=0.45)


def scheme_B():
    set_pbr(sign_b, (0.080, 0.090, 0.100, 1), estr=0.0, rough=0.42)
    set_pbr(logo_b, (0.85, 0.95, 1.00, 1), emit=(0.85, 0.95, 1.00, 1), estr=4.0, rough=0.30)
    set_pbr(b1, (0.88, 0.96, 1.00, 1), emit=(0.88, 0.96, 1.00, 1), estr=4.6, rough=0.30)


def scheme_C():
    set_pbr(sign_b, (0.030, 0.360, 0.310, 1), emit=(0.030, 0.40, 0.34, 1), estr=2.0, rough=0.30)
    set_pbr(logo_b, (0.92, 0.98, 1.00, 1), emit=(0.90, 0.97, 1.00, 1), estr=2.6, rough=0.30)
    set_pbr(b1, (0.94, 0.99, 1.00, 1), emit=(0.92, 0.98, 1.00, 1), estr=4.0, rough=0.30)


FACE = (-0.90, 10.6, 2.05)
FACE_LOOK = (-0.90, 3.15, 2.30)
LOW = (-0.90, 5.60, 1.62)
LOW_LOOK = (-0.90, 3.15, 2.55)

for tag, fn in (("A", scheme_A), ("B", scheme_B), ("C", scheme_C)):
    fn()
    shoot(f"signv2_{tag}_01_正对", FACE, FACE_LOOK, 42)
    shoot(f"signv2_{tag}_02_门口抬头", LOW, LOW_LOOK, 30)

bpy.data.objects.remove(lamp, do_unlink=True)
print("DONE（未保存 blend）")
