import bpy, mathutils
bpy.ops.wm.open_mainfile(filepath=r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend")
meshes=[o for o in bpy.data.objects if o.type=='MESH']
print("=== GUM ===")
for o in meshes:
    if o.name.startswith("SM_Gum"):
        print(o.name, tuple(round(v,3) for v in o.location), tuple(round(v,3) for v in o.dimensions), "parent=", o.parent.name if o.parent else None)
print("=== AREA x[1.4,3.2] y[1.8,3.2] ===")
for o in meshes:
    l=o.location
    if 1.4<=l.x<=3.2 and 1.8<=l.y<=3.2:
        print(o.name, tuple(round(v,3) for v in l), tuple(round(v,3) for v in o.dimensions))
print("=== BASKET STACK ===")
for o in meshes:
    if "Basket" in o.name:
        print(o.name, tuple(round(v,3) for v in o.location), tuple(round(v,3) for v in o.dimensions), len(o.data.vertices))
print("=== TOTAL MESH ===", len(meshes))
