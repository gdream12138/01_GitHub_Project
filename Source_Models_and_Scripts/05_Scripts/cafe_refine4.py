# 咖啡店第五轮：外墙开橱窗洞 + 收尾配色
import bpy, os, math
import numpy as np
import mathutils
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene


def bsdf(name):
    m = bpy.data.materials.get(name)
    return next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m else None


def setm(name, **kw):
    b = bsdf(name)
    if not b:
        return
    if "base" in kw:
        b.inputs["Base Color"].default_value = (*kw["base"], 1.0)
    if "rough" in kw:
        b.inputs["Roughness"].default_value = kw["rough"]
    if "metal" in kw:
        b.inputs["Metallic"].default_value = kw["metal"]


def bounds(ob):
    m = ob.matrix_world
    pts = [m @ Vector(c) for c in ob.bound_box]
    return (min(p.x for p in pts), max(p.x for p in pts),
            min(p.y for p in pts), max(p.y for p in pts),
            min(p.z for p in pts), max(p.z for p in pts))


def box(name, x0, x1, y0, y1, z0, z1, m):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name)
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
         (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    me.from_pydata(v, [], f)
    me.update()
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    if m:
        ob.data.materials.append(bpy.data.materials[m])
    return ob


# ---------- 外墙开窗洞 ----------
wins = [(4.35, 5.10), (7.20, 7.95)]   # 窗洞 X 范围
WZ0, WZ1 = 0.66, 2.34                 # 窗洞 Z 范围

for seg in ("SM_SelfWall_Cafe_L", "SM_SelfWall_Cafe_R"):
    o = bpy.data.objects.get(seg)
    if not o:
        print("缺外墙", seg)
        continue
    x0, x1, y0, y1, z0, z1 = bounds(o)
    mat = o.material_slots[0].material.name if o.material_slots and o.material_slots[0].material else "M_Block_Wall"
    print(seg, "bounds", [round(v, 3) for v in (x0, x1, y0, y1, z0, z1)], "mat", mat)
    # 找出落在该段内的窗洞
    inside = [w for w in wins if w[0] >= x0 - 0.01 and w[1] <= x1 + 0.01]
    bpy.data.objects.remove(o, do_unlink=True)
    if not inside:
        box(seg, x0, x1, y0, y1, z0, z1, mat)
        continue
    # 按窗洞切分：垛 / 窗下墙 / 窗上墙
    cuts = [x0]
    for a, b2 in inside:
        cuts += [a, b2]
    cuts.append(x1)
    idx = 1
    # 墙垛（窗左右）
    piers = [(x0, inside[0][0]), (inside[-1][1], x1)]
    for i, (a, b2) in enumerate(piers):
        if b2 - a > 0.001:
            box(f"{seg}_Pier{i+1}", a, b2, y0, y1, z0, z1, mat)
    # 每个窗洞上下补墙
    for i, (a, b2) in enumerate(inside):
        box(f"{seg}_Sill{i+1}", a, b2, y0, y1, z0, WZ0, mat)
        box(f"{seg}_Head{i+1}", a, b2, y0, y1, WZ1, z1, mat)
    # 两窗之间的墙垛（如有）
    for i in range(len(inside) - 1):
        a, b2 = inside[i][1], inside[i + 1][0]
        if b2 - a > 0.001:
            box(f"{seg}_Mid{i+1}", a, b2, y0, y1, z0, z1, mat)

# ---------- 配色收尾 ----------
setm("M_Cafe_Floor", base=(0.190, 0.135, 0.095))
setm("M_Cafe_Wood", base=(0.190, 0.128, 0.082))
setm("M_Cafe_Metal", base=(0.145, 0.155, 0.160), rough=0.35, metal=0.80)
setm("M_Cafe_Stone", base=(0.46, 0.45, 0.43))

# ---------- A 字牌改小成靠墙斜牌 ----------
for n in [o.name for o in bpy.data.objects if o.name.startswith("SM_Cafe_Aframe")]:
    o = bpy.data.objects.get(n)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)

box("SM_Cafe_MenuStand", 7.52, 8.02, 2.90, 2.94, 0.02, 1.02, "M_Cafe_ArtFrame")
box("SM_Cafe_MenuStandBoard", 7.55, 7.99, 2.87, 2.90, 0.16, 0.94, "M_Cafe_Menu")
for i in range(3):
    box(f"SM_Cafe_MenuStandLine_{i+1}", 7.60, 7.94, 2.862, 2.872, 0.74 - i * 0.15, 0.795 - i * 0.15, "M_Cafe_Sign")

# ---------- 研磨机料斗归位 ----------
gb = bpy.data.objects.get("SM_Cafe_Grinder")
if gb:
    g = bounds(gb)
    print("grinder bounds", [round(v, 3) for v in g])
    cxm, cym = (g[0] + g[1]) / 2, (g[2] + g[3]) / 2
    for n in [o.name for o in bpy.data.objects if o.name.startswith(("SM_Cafe_GrinderHopper", "SM_Cafe_GrinderLid"))]:
        o = bpy.data.objects.get(n)
        if o:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.mesh.primitive_cone_add(vertices=18, radius1=(g[1] - g[0]) * 0.40, radius2=(g[1] - g[0]) * 0.30,
                                    depth=0.16, location=(cxm, cym, g[5] + 0.08))
    hp = bpy.context.object
    hp.name = "SM_Cafe_GrinderHopper"
    hp.data.materials.append(bpy.data.materials["M_Cafe_WinGlass"])
    bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=(g[1] - g[0]) * 0.32, depth=0.03,
                                        location=(cxm, cym, g[5] + 0.175))
    lid = bpy.context.object
    lid.name = "SM_Cafe_GrinderLid"
    lid.data.materials.append(bpy.data.materials["M_Cafe_Frame"])

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved")

# ---------- 渲染 ----------
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 48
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


shoot("cafe_v5_01_门面", (6.10, 9.40, 1.80), (6.10, 3.15, 1.95), 38)
shoot("cafe_v5_02_门口向内", (6.15, 3.55, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_v5_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_v5_04_吧台", (5.35, 0.30, 1.60), (6.90, -2.50, 1.30), 32)
shoot("cafe_v5_05_橱窗", (5.55, 5.60, 1.70), (6.30, 3.05, 1.55), 34)

bpy.data.objects.remove(lamp, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("DONE")
