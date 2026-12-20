import bpy, os
import mathutils

OUT = r"D:\CS423期末项目资源\06_Preview\street_layout.txt"
lines = []


def wb(o):
    ws = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    xs = [v.x for v in ws]; ys = [v.y for v in ws]; zs = [v.z for v in ws]
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))


lines.append("=== 街道/店铺相关对象（按名字）===")
for o in sorted(bpy.data.objects, key=lambda x: x.name):
    if o.type != 'MESH':
        continue
    n = o.name
    if not (n.startswith("SM_Shop") or n.startswith("SM_Block") or n.startswith("SM_Street")
            or n.startswith("SM_Facade") or n.startswith("SM_Gallery") or n.startswith("SM_Opp")):
        continue
    a, b, c, d, e, f = wb(o)
    lines.append(f"{n:34s} X {a:7.2f}..{b:7.2f}  Y {c:7.2f}..{d:7.2f}  Z {e:5.2f}..{f:5.2f}")

lines.append("")
lines.append("=== 所有 MESH 的整体范围 ===")
xs = []; ys = []; zs = []
for o in bpy.data.objects:
    if o.type == 'MESH':
        a, b, c, d, e, f = wb(o)
        xs += [a, b]; ys += [c, d]; zs += [e, f]
lines.append(f"X {min(xs):.2f}..{max(xs):.2f}  Y {min(ys):.2f}..{max(ys):.2f}  Z {min(zs):.2f}..{max(zs):.2f}")

lines.append("")
lines.append("=== 街道对象里 X 区间分布（用于挑空铺位）===")
buckets = {}
for o in bpy.data.objects:
    if o.type == 'MESH' and (o.name.startswith("SM_Shop") or o.name.startswith("SM_Block")):
        a, b, c, d, e, f = wb(o)
        key = (round(a, 1), round(b, 1))
        buckets.setdefault(key, []).append(o.name)
for k in sorted(buckets):
    lines.append(f"X {k[0]:6.1f}..{k[1]:6.1f} : {len(buckets[k])} 个 -> {sorted(buckets[k])[:6]}")

open(OUT, "w", encoding="utf-8").write("\n".join(lines))
print("\n".join(lines))
