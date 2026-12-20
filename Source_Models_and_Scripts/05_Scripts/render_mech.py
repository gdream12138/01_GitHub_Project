# CS423 —— 机甲灰模三机位渲染（打开 机甲_Mech.blend，加相机/灯光，出 3 张图）
import bpy, math, os, sys
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\机甲_Mech.blend"
PREVIEW = r"D:\CS423期末项目资源\06_Preview"
RAD = math.radians
TAG = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "v1"

def look_at(ob, target):
    d = Vector(target) - ob.location
    ob.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

def mat(name, color, metallic=0.0, rough=0.5):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    return m

def main():
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 5
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    try:
        scene.view_settings.look = 'AgX - Punchy'
    except Exception:
        pass

    w = scene.world
    if w is None:
        w = bpy.data.worlds.new("W")
        scene.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    nt = w.node_tree
    if nt is None:
        w.use_nodes = True
        nt = w.node_tree
    bg = nt.nodes.get("Background")
    if bg is None:
        bg = nt.nodes.new("ShaderNodeBackground")
        out = nt.nodes.get("World Output")
        if out is None:
            out = nt.nodes.new("ShaderNodeOutputWorld")
        nt.links.new(bg.outputs[0], out.inputs[0])
    bg.inputs[0].default_value = (0.014, 0.017, 0.028, 1)
    bg.inputs[1].default_value = 0.55

    # 地面
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -0.001))
    floor = bpy.context.object
    floor.name = "ShotFloor"
    floor.data.materials.append(mat("M_ShotFloor", (0.02, 0.02, 0.025), 0.4, 0.5))

    def area(name, loc, energy, size, color=(1, 1, 1), target=(0, 0, 1.7)):
        bpy.ops.object.light_add(type='AREA', location=loc)
        lt = bpy.context.object
        lt.name = name
        lt.data.energy = energy
        lt.data.size = size
        lt.data.color = color
        look_at(lt, target)
        return lt

    area("Key", (-4.0, -5.0, 6.4), 3200, 5.5, (1.0, 0.97, 0.93))
    area("Fill", (4.8, -3.4, 3.2), 900, 4.5, (0.70, 0.80, 1.0))
    area("Rim", (0.6, 5.6, 5.0), 2800, 4.5, (0.60, 0.74, 1.0))

    bpy.ops.object.camera_add(location=(0, -7.6, 2.0))
    cam = bpy.context.object
    cam.data.lens = 55
    scene.camera = cam

    shots = [
        ("mech_%s_01_正前.png" % TAG, (0.0, -7.4, 1.95), (0, 0, 1.80)),
        ("mech_%s_02_侧面.png" % TAG, (7.6, 0.2, 1.95), (0, 0, 1.78)),
        ("mech_%s_03_三分之四.png" % TAG, (5.2, -5.6, 2.75), (0, 0, 1.75)),
        ("mech_%s_04_背面.png" % TAG, (-2.6, 6.9, 2.35), (0, 0, 1.80)),
    ]
    for name, loc, tgt in shots:
        cam.location = loc
        look_at(cam, tgt)
        scene.render.resolution_x = 900
        scene.render.resolution_y = 1260
        scene.render.filepath = os.path.join(PREVIEW, name)
        bpy.ops.render.render(write_still=True)
        print("[MECH] shot ->", name)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print("[MECH] blend saved with camera/lights")

main()
