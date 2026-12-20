import bpy
for n in ["SM_Block_SelfWall_R", "SM_Block_SelfWall_L", "SM_Block_Gallery_Left"]:
    o = bpy.data.objects.get(n)
    if not o:
        print(n, "不存在")
        continue
    print("---", n, "type=", o.type, "loc=", tuple(round(v, 2) for v in o.location))
    for ms in o.material_slots:
        m = ms.material
        if not m:
            print("   槽位无材质")
            continue
        print("   材质:", m.name, "use_nodes=", m.use_nodes, "users=", m.users)
        if m.use_nodes:
            for nd in m.node_tree.nodes:
                extra = ""
                if nd.type == 'TEX_IMAGE' and nd.image:
                    extra = f" image={nd.image.name} size={tuple(nd.image.size)}"
                if nd.type == 'BSDF_PRINCIPLED':
                    bc = tuple(round(v, 3) for v in nd.inputs['Base Color'].default_value)
                    extra = f" base={bc} rough={nd.inputs['Roughness'].default_value:.2f}"
                print("     node:", nd.type, extra)
