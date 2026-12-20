# 从 机甲_Mech.blend 导出 FBX
# 流程：打开 blend -> 应用倒角 -> 按材质合并（154 件 -> 7 件，降低 VR draw call）-> 导出
# 不动原 blend，分件结构保留
import bpy, os

BLEND = r"D:\CS423期末项目资源\01_Blender\机甲_Mech.blend"
FBX = r"D:\CS423期末项目资源\02_Export\SM_Mech.fbx"

bpy.ops.wm.open_mainfile(filepath=BLEND)
os.makedirs(os.path.dirname(FBX), exist_ok=True)

root = bpy.data.objects.get("Mech")
assert root is not None, "找不到 Mech 根节点"

meshes = [o for o in root.children_recursive if o.type == 'MESH']

# 1) 应用倒角
for o in meshes:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    for md in list(o.modifiers):
        try:
            bpy.ops.object.modifier_apply(modifier=md.name)
        except Exception as e:
            print("[EXPORT] 应用修改器失败", o.name, md.name, e)

# 2) 按材质分组合并
groups = {}
for o in meshes:
    key = o.data.materials[0].name if o.data.materials else "none"
    groups.setdefault(key, []).append(o)

merged = []
for key, objs in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    ob = bpy.context.object
    ob.name = "SM_Mech_" + key.replace("M_Mech_", "")
    merged.append(ob)

# 3) 新根节点，把合并件挂上去
new_root = bpy.data.objects.new("SM_Mech", None)
bpy.context.collection.objects.link(new_root)
bpy.context.view_layer.update()
for ob in merged:
    mw = ob.matrix_world.copy()
    ob.parent = new_root
    ob.matrix_world = mw

tri = 0
for ob in merged:
    tri += sum(max(0, len(p.vertices) - 2) for p in ob.data.polygons)
print("[EXPORT] 合并后对象 =", len(merged), " 三角面(已含倒角) =", tri)
for ob in merged:
    print("   -", ob.name)

bpy.ops.object.select_all(action='DESELECT')
new_root.select_set(True)
for ob in merged:
    ob.select_set(True)
bpy.context.view_layer.objects.active = new_root

bpy.ops.export_scene.fbx(
    filepath=FBX,
    use_selection=True,
    object_types={'MESH', 'EMPTY'},
    apply_scale_options='FBX_SCALE_NONE',
    apply_unit_scale=True,
    global_scale=1.0,
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    bake_anim=False,
    axis_forward='-Z',
    axis_up='Y',
    path_mode='COPY',
)

print("[EXPORT] -> %s  (%.1f KB)" % (FBX, os.path.getsize(FBX) / 1024.0))
