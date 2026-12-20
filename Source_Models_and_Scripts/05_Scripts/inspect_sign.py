import bpy, os

out = r"D:\CS423期末项目资源\06_Preview\sign_inspect.txt"
lines = []
lines.append("=== 场景对象（类型 / 位置 / 尺寸）===")
for o in sorted(bpy.data.objects, key=lambda x: x.name):
    if o.type == 'MESH':
        d = o.dimensions
        lines.append(f"{o.name:24s} MESH loc=({o.location.x:.2f},{o.location.y:.2f},{o.location.z:.2f}) dim=({d.x:.2f},{d.y:.2f},{d.z:.2f})")
    elif o.type in {'LIGHT', 'CAMERA', 'EMPTY', 'FONT'}:
        lines.append(f"{o.name:24s} {o.type:6s} loc=({o.location.x:.2f},{o.location.y:.2f},{o.location.z:.2f})")

lines.append("")
lines.append("=== 门头相关对象的世界包围盒 ===")
for name in ["SM_Wall_Front_L", "SM_Wall_Front_R", "SM_Wall_Front_Lintel", "SM_Wall_Left", "SM_Wall_Right", "SM_Wall_Back", "SM_Ceiling", "SM_Floor"]:
    o = bpy.data.objects.get(name)
    if not o:
        lines.append(f"{name}: 不存在")
        continue
    import mathutils
    ws = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    xs = [v.x for v in ws]; ys = [v.y for v in ws]; zs = [v.z for v in ws]
    lines.append(f"{name}: X {min(xs):.3f}..{max(xs):.3f}  Y {min(ys):.3f}..{max(ys):.3f}  Z {min(zs):.3f}..{max(zs):.3f}")

lines.append("")
lines.append("=== 材质清单 ===")
for m in sorted(bpy.data.materials, key=lambda x: x.name):
    lines.append(m.name)

lines.append("")
lines.append("=== 灯光 ===")
for o in bpy.data.objects:
    if o.type == 'LIGHT':
        l = o.data
        lines.append(f"{o.name}: type={l.type} energy={l.energy} loc=({o.location.x:.2f},{o.location.y:.2f},{o.location.z:.2f})")

lines.append("")
lines.append("=== 相机 ===")
for o in bpy.data.objects:
    if o.type == 'CAMERA':
        lines.append(f"{o.name}: loc=({o.location.x:.2f},{o.location.y:.2f},{o.location.z:.2f})")

os.makedirs(os.path.dirname(out), exist_ok=True)
open(out, "w", encoding="utf-8").write("\n".join(lines))
print("\n".join(lines))
