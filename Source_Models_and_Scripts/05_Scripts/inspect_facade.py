import bpy, os
import numpy as np
import mathutils

OUT = r"D:\CS423期末项目资源\06_Preview"
REPORT = r"D:\CS423期末项目资源\06_Preview\facade_inspect.txt"
lines = []

facade = [o for o in bpy.data.objects if o.name.startswith("SM_Facade") or o.name.startswith("SM_Promo") or o.name.startswith("SM_SwitchPanel")]
for o in sorted(facade, key=lambda x: x.name):
    ws = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    xs = [v.x for v in ws]; ys = [v.y for v in ws]; zs = [v.z for v in ws]
    mats = [ms.material.name if ms.material else "None" for ms in o.material_slots]
    lines.append(f"{o.name}: X {min(xs):.3f}..{max(xs):.3f}  Y {min(ys):.3f}..{max(ys):.3f}  Z {min(zs):.3f}..{max(zs):.3f}  父={o.parent.name if o.parent else '无'}  材质={mats}")

lines.append("")
lines.append("=== 文字/曲线对象 ===")
for o in bpy.data.objects:
    if o.type in {'FONT', 'CURVE'}:
        lines.append(f"{o.name}: {o.type} loc=({o.location.x:.2f},{o.location.y:.2f},{o.location.z:.2f}) body={getattr(o.data, 'body', '')!r}")

lines.append("")
lines.append("=== 与招牌相关的材质节点概况 ===")
for mn in ["M_Facade_Sign", "M_Facade_Logo", "M_Facade_Frame", "M_Facade_Awning", "M_Sign_Lightbox"]:
    m = bpy.data.materials.get(mn)
    if not m:
        lines.append(f"{mn}: 不存在")
        continue
    if not m.use_nodes:
        lines.append(f"{mn}: use_nodes=False color={tuple(round(c,3) for c in m.diffuse_color)}")
        continue
    nodes = [n.type for n in m.node_tree.nodes]
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    info = ""
    if bsdf:
        info = f"base={tuple(round(v,3) for v in bsdf.inputs['Base Color'].default_value)} emit={tuple(round(v,3) for v in bsdf.inputs['Emission Color'].default_value)} estr={bsdf.inputs['Emission Strength'].default_value}"
    lines.append(f"{mn}: nodes={nodes} users={m.users} {info}")

open(REPORT, "w", encoding="utf-8").write("\n".join(lines))
print("\n".join(lines))

# 现状渲染（门面正对 + 斜侧）
sc = bpy.context.scene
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


def shoot(name, loc, look, lens):
    cd = bpy.data.cameras.new("TmpCam_d")
    cd.lens = lens
    ob = bpy.data.objects.new("TmpCam", cd)
    sc.collection.objects.link(ob)
    ob.location = loc
    d = np.array(look) - np.array(loc)
    ob.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = ob
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(ob, do_unlink=True)
    print("rendered", name)


shoot("facade_now_01_正对", (0.0, 8.2, 1.70), (0.0, 3.10, 1.95), 45)
shoot("facade_now_02_斜侧", (4.2, 6.6, 1.75), (0.0, 3.10, 2.00), 45)
print("DONE")
