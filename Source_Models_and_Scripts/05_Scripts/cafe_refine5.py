# 咖啡店第六轮：料斗可见 + 菜单线不发光 + 台面压暗
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def bsdf(name):
    m = bpy.data.materials.get(name)
    return next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m else None


def newmat(name, base, rough=0.6, metal=0.0, alpha=1.0, trans=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(b.outputs["BSDF"], o.inputs["Surface"])
    b.inputs["Base Color"].default_value = (*base, 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Alpha"].default_value = alpha
    if trans:
        b.inputs["Transmission Weight"].default_value = trans
    return m


# 料斗：半透明白亚克力，能看清形体
hop = newmat("M_Cafe_Hopper", (0.80, 0.78, 0.74), rough=0.25, alpha=0.62, trans=0.20)
o = bpy.data.objects.get("SM_Cafe_GrinderHopper")
if o:
    o.data.materials.clear()
    o.data.materials.append(hop)

# 菜单线条：不发光
ml = newmat("M_Cafe_MenuLine", (0.86, 0.87, 0.84), rough=0.55)
for ob in bpy.data.objects:
    if ob.name.startswith(("SM_Cafe_MenuLine", "SM_Cafe_MenuStandLine")):
        ob.data.materials.clear()
        ob.data.materials.append(ml)

# 台面略压暗
b = bsdf("M_Cafe_Stone")
b.inputs["Base Color"].default_value = (0.40, 0.39, 0.37, 1.0)

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

ld = bpy.data.lights.new("LGT_Preview_Street", type='AREA')
ld.energy = 260
ld.size = 3.0
ld.color = (1.0, 0.93, 0.82)
lamp = bpy.data.objects.new("LGT_Preview_Street", ld)
sc.collection.objects.link(lamp)
lamp.location = (6.4, 7.6, 3.6)
lamp.rotation_euler = (math.radians(-58), 0, 0)


def shoot(name, loc, look, lens):
    cd = bpy.data.cameras.new("Tmp_" + name)
    cd.lens = lens
    cam = bpy.data.objects.new("Tmp_" + name, cd)
    sc.collection.objects.link(cam)
    cam.location = loc
    d = np.array(look) - np.array(loc)
    cam.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    print("rendered", name)


shoot("cafe_f_01_门面", (6.10, 9.40, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_f_02_门口向内", (6.15, 3.55, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_f_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_f_04_吧台", (5.35, 0.30, 1.60), (6.90, -2.50, 1.30), 32)
shoot("cafe_f_05_座位区", (5.30, -0.90, 1.55), (6.60, 2.60, 1.15), 26)

bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
