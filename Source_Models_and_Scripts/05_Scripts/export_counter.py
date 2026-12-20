# -*- coding: utf-8 -*-
"""CS423 —— 导出精修收银台 + 柜台配件（只导这两组，商品与结构件不动）"""
import bpy

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
FBX_OUT = r"D:\CS423期末项目资源\02_Export\SM_Counter_WithExtras.fbx"

bpy.ops.wm.open_mainfile(filepath=BLEND)

SELECT = (
    "SM_Counter", "SM_Register", "SM_POS", "SM_Checkout", "SM_CardReader",
    "SM_Printer", "SM_Scanner", "SM_CustDisplay",
    "SM_Bin_", "SM_BagRack", "SM_Bag_", "SM_GumRack", "PROP_GUM_", "SM_Stool_",
)

bpy.ops.object.select_all(action='DESELECT')
picked = []
for obj in bpy.data.objects:
    if obj.type != 'MESH':
        continue
    if any(obj.name.startswith(p) for p in SELECT):
        obj.select_set(True)
        picked.append(obj.name)

if not picked:
    raise RuntimeError("没有匹配到任何柜台物体")

bpy.context.view_layer.objects.active = bpy.data.objects[picked[0]]
bpy.ops.export_scene.fbx(
    filepath=FBX_OUT,
    use_selection=True,
    object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=True,
    bake_space_transform=True,
)
print("COUNTER_FBX_ITEMS %d" % len(picked))
print("COUNTER_FBX_PATH " + FBX_OUT)
