import bpy, sys, json

path = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
bpy.ops.wm.open_mainfile(filepath=path)

out = []
for ob in bpy.data.objects:
    if ob.type != 'MESH':
        continue
    mats = [m.name if m else "None" for m in ob.data.materials]
    out.append({
        "name": ob.name,
        "loc": [round(v, 3) for v in ob.location],
        "dim": [round(v, 3) for v in ob.dimensions],
        "verts": len(ob.data.vertices),
        "mats": mats,
    })

print("=== MESH OBJECTS ===")
for r in sorted(out, key=lambda x: -max(x["dim"])):
    print(f'{r["name"]:36s} dim={r["dim"]} verts={r["verts"]} mats={r["mats"]}')

print("=== MATERIALS ===")
for m in bpy.data.materials:
    users = m.users
    nodes = []
    if m.use_nodes:
        for n in m.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED':
                bc = n.inputs['Base Color'].default_value
                rough = n.inputs['Roughness'].default_value
                metal = n.inputs['Metallic'].default_value
                nodes.append(("PRINCIPLED", tuple(round(x, 3) for x in bc), round(rough, 3), round(metal, 3)))
            else:
                nodes.append(n.type)
    print(f'{m.name:28s} users={users} nodes={nodes}')
