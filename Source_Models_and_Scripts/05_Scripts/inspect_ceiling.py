import bpy
p = r"D:\CS423期末项目资源\01_Blender\便利店_Store.blend"
bpy.ops.wm.open_mainfile(filepath=p)

print("=== 天花 / 灯板对象 ===")
for ob in bpy.data.objects:
    n = ob.name
    if any(k in n for k in ("Ceiling", "LightPanel", "Light_Panel", "LGT_")) and ob.type in ('MESH', 'LIGHT'):
        if ob.type == 'MESH':
            mats = [s.material.name if s.material else "None" for s in ob.material_slots]
            print(f"MESH {n:24s} loc={tuple(round(v,3) for v in ob.location)} dim={tuple(round(v,3) for v in ob.dimensions)} mats={mats}")
        else:
            d = ob.data
            print(f"LIGHT {n:24s} type={d.type} loc={tuple(round(v,3) for v in ob.location)} "
                  f"energy={getattr(d,'energy',None)} size={getattr(d,'size',None)} "
                  f"size_y={getattr(d,'size_y',None)} shape={getattr(d,'shape',None)} "
                  f"color={tuple(round(c,3) for c in d.color)} shadow={'on' if getattr(d,'use_shadow',True) else 'off'}")

print("\n=== 材质节点 ===")
def dump(mn):
    m = bpy.data.materials.get(mn)
    if not m:
        print(f"-- {mn}: 不存在")
        return
    print(f"-- {mn} users={m.users}")
    if not m.use_nodes:
        print("   (无节点)"); return
    for n in m.node_tree.nodes:
        t = n.type
        if t == 'BSDF_PRINCIPLED':
            for k in ("Base Color", "Roughness", "Metallic", "Emission Color", "Emission Strength", "Alpha"):
                if k in n.inputs:
                    v = n.inputs[k].default_value
                    try: v = tuple(round(x, 3) for x in v)
                    except TypeError: v = round(v, 3) if isinstance(v, float) else v
                    print(f"   {k} = {v}")
        elif t in ('EMISSION', 'OUTPUT_MATERIAL', 'MIX_SHADER', 'TEX_IMAGE'):
            extra = n.image.name if t == 'TEX_IMAGE' and n.image else ""
            print(f"   [{t}] {extra}")

for mn in ("M_Ceiling", "M_Light_Panel", "M_Sign_Lightbox"):
    dump(mn)

print("\n=== 场景渲染设置 ===")
sc = bpy.context.scene
print("engine:", sc.render.engine, "| view:", sc.view_settings.view_transform)
w = bpy.context.scene.world
if w and w.use_nodes:
    for n in w.node_tree.nodes:
        if n.type == 'BACKGROUND':
            print("world bg:", tuple(round(x,3) for x in n.inputs[0].default_value), "strength:", round(n.inputs[1].default_value,3))
