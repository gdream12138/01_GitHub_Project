# 只导出招牌文字 SM_Facade_SignText 为独立 FBX（不动 SM_Street.fbx）
import bpy, os

BLEND = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
OUT = r"D:\CS423期末项目资源\04_Unity\StoreGallery\Assets\Store\Models\Sign\SM_Facade_SignText.fbx"

os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=BLEND)

bpy.ops.object.select_all(action='DESELECT')
ob = bpy.data.objects.get("SM_Facade_SignText")
if ob is None:
    raise RuntimeError("blend 里没有 SM_Facade_SignText")

bpy.context.view_layer.objects.active = ob
ob.select_set(True)

bpy.ops.export_scene.fbx(
    filepath=OUT,
    use_selection=True,
    object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=True,
    bake_space_transform=True,
)

sz = os.path.getsize(OUT)
print(f"导出完成 {OUT}  {sz/1024:.1f} KB")
print("世界位置", tuple(round(v, 3) for v in ob.matrix_world.translation))
print("尺寸", tuple(round(v, 3) for v in ob.dimensions))
print("DONE")
