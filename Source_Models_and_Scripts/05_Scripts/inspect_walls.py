import bpy
p = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
bpy.ops.wm.open_mainfile(filepath=p)

print("=== 墙体 / 天花 对象 ===")
for ob in bpy.data.objects:
    if ob.type != 'MESH':
        continue
    n = ob.name
    if not any(k in n for k in ("Wall", "Ceiling", "Lintel", "DoorFrame", "Skirting", "Base")):
        continue
    mats = [s.material.name if s.material else "None" for s in ob.material_slots]
    print(f"{n:26s} loc={tuple(round(v,3) for v in ob.location)} dim={tuple(round(v,3) for v in ob.dimensions)} mats={mats}")

print("\n=== 相关材质参数 ===")
def dump(mat):
    print(f"-- {mat.name} users={mat.users}")
    if not mat.use_nodes:
        print("   (无节点)")
        return
    for n in mat.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            for k in ("Base Color", "Roughness", "Metallic", "IOR", "Specular IOR Level", "Alpha"):
                if k in n.inputs:
                    v = n.inputs[k].default_value
                    try:
                        v = tuple(round(x, 3) for x in v)
                    except TypeError:
                        v = round(v, 3) if isinstance(v, float) else v
                    print(f"   {k} = {v}")
        elif n.type == 'TEX_IMAGE':
            print(f"   [Image] {n.image.name if n.image else None}")

for mn in ("M_Wall_Paint", "M_Ceiling", "M_Block_Wall", "M_Shelf_Metal", "M_Counter_Accent", "M_Counter_Logo"):
    m = bpy.data.materials.get(mn)
    if m:
        dump(m)

print("\n=== 全部材质名 ===")
print(", ".join(sorted(m.name for m in bpy.data.materials)))
