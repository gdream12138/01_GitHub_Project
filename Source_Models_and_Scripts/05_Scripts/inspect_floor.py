import bpy

path = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
bpy.ops.wm.open_mainfile(filepath=path)
sc = bpy.context.scene

print("=== 场景概况 ===")
print("engine:", sc.render.engine, "res:", sc.render.resolution_x, sc.render.resolution_y)
print("camera:", sc.camera.name if sc.camera else None)
print("world:", sc.world.name if sc.world else None)

print("=== 大件对象 / 疑似地面 ===")
for ob in bpy.data.objects:
    if ob.type != 'MESH':
        continue
    d = ob.dimensions
    if max(d) > 1.5 or 'Floor' in ob.name or 'Ground' in ob.name:
        mats = [m.name if m else 'None' for m in ob.data.materials]
        print(f'{ob.name:32s} loc={tuple(round(v,2) for v in ob.location)} dim={tuple(round(v,2) for v in d)} mats={mats}')

print("=== 灯光 / 相机 ===")
for ob in bpy.data.objects:
    if ob.type in {'LIGHT', 'CAMERA'}:
        print(f'{ob.type:8s} {ob.name:24s} loc={tuple(round(v,2) for v in ob.location)}')

print("=== 集合 ===")
for c in bpy.data.collections:
    print(f'{c.name}  objs={len(c.objects)}')
