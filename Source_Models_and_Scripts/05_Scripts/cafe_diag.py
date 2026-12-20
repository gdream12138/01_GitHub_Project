import bpy
bpy.ops.wm.open_mainfile(filepath=r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend")
for o in sorted(bpy.data.objects, key=lambda x: x.name):
    if not o.name.startswith("SM_Cafe") and not o.name.startswith("LGT_Cafe"):
        continue
    mats = ",".join(s.material.name if s.material else "-" for s in o.material_slots)
    print(f"{o.name} | {o.type} | {mats} | loc=({o.location.x:.2f},{o.location.y:.2f},{o.location.z:.2f}) dim=({o.dimensions.x:.2f},{o.dimensions.y:.2f},{o.dimensions.z:.2f})")
print("---MATS---")
for m in sorted(bpy.data.materials, key=lambda x: x.name):
    if not m.name.startswith("M_Cafe"):
        continue
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b:
        c = b.inputs["Base Color"].default_value
        print(f"{m.name} base=({c[0]:.3f},{c[1]:.3f},{c[2]:.3f}) rough={b.inputs['Roughness'].default_value:.2f} metal={b.inputs['Metallic'].default_value:.2f} alpha={b.inputs['Alpha'].default_value:.2f} emis={b.inputs['Emission Strength'].default_value:.2f}")
