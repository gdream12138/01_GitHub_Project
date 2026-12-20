import bpy, os

OUT = r'D:\CS423期末项目资源\02_Export\Cafe'
os.makedirs(OUT, exist_ok=True)

GROUPS = {
    'Shell': ('SM_SelfWall_Cafe', 'SM_Cafe_Wall', 'SM_Cafe_Ceiling', 'SM_Cafe_Floor',
              'SM_Cafe_Skirting', 'SM_Cafe_ChairRail', 'SM_Cafe_WinFrame', 'SM_Cafe_WinGlass',
              'SM_Cafe_WinSill', 'SM_Cafe_Door', 'SM_Cafe_Awning', 'SM_Cafe_Sign',
              'SM_Cafe_Seam', 'SM_Cafe_FloorSeam'),
    'Counter': ('SM_Cafe_FrontCounter', 'SM_Cafe_BackCounter', 'SM_Cafe_FrontHandle',
                'SM_Cafe_BackHandle', 'SM_Cafe_Shelf_1', 'SM_Cafe_Shelf_2', 'SM_Cafe_ShelfLip',
                'SM_Cafe_ShelfBracket'),
    'Equipment': ('SM_Cafe_Machine', 'SM_Cafe_Register', 'SM_Cafe_OrderScreen', 'SM_Cafe_OrderStand',
                  'SM_Cafe_Pastry', 'SM_Cafe_Grinder', 'SM_Cafe_Faucet', 'SM_Cafe_Sink',
                  'SM_Cafe_CupTower', 'SM_Cafe_CupTray', 'SM_Cafe_CupWarmer', 'SM_Cafe_WarmCup',
                  'SM_Cafe_Cup_', 'SM_Cafe_CupStand', 'SM_Cafe_DrainBar', 'SM_Cafe_CuttingBoard',
                  'SM_Cafe_Syrup', 'SM_Cafe_DripBar', 'SM_Cafe_Mat', 'SM_Cafe_Towel',
                  'SM_Cafe_ShelfCup', 'SM_Cafe_ShelfJar', 'SM_Cafe_ShelfLightStrip',
                  'SM_Cafe_PressureGauge', 'SM_Cafe_Portafilter', 'SM_Cafe_Steam', 'SM_Cafe_Shelf'),
    'Furniture': ('SM_Cafe_Table', 'SM_Cafe_Chair', 'SM_Cafe_Stool'),
    'Decor': ('SM_Cafe_Art', 'SM_Cafe_RWall', 'SM_Cafe_Menu', 'SM_Cafe_WallMenu', 'SM_Cafe_Plant',
              'SM_Cafe_Vase', 'SM_Cafe_Stem', 'SM_Cafe_Napkin', 'SM_Cafe_SugarBowl',
              'SM_Cafe_Downlight', 'SM_Cafe_Lamp', 'SM_Cafe_Sconce', 'SM_Cafe_WinCup'),
}

allobjs = [o for o in bpy.data.objects if o.type == 'MESH'
           and (o.name.startswith('SM_Cafe') or o.name.startswith('SM_SelfWall_Cafe'))]
print('TOTAL', len(allobjs))

assigned = {}
for g, prefixes in GROUPS.items():
    assigned[g] = []
rest = []
for o in allobjs:
    hit = None
    for g, prefixes in GROUPS.items():
        if any(o.name.startswith(p) for p in prefixes):
            hit = g
            break
    if hit:
        assigned[hit].append(o)
    else:
        rest.append(o)

print('REST', [o.name for o in rest])
assigned['Decor'].extend(rest)

for o in allobjs:
    o.select_set(False)

def export_group(name, objs):
    if not objs:
        return
    for o in bpy.data.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT, 'SM_Cafe_%s.fbx' % name)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, use_mesh_modifiers=True,
        mesh_smooth_type='FACE', add_leaf_bones=False,
        path_mode='STRIP', embed_textures=False)
    print('EXPORTED %s  count=%d' % (path, len(objs)))

for g in GROUPS:
    export_group(g, assigned[g])
    print('  group %s -> %d objs' % (g, len(assigned[g])))

print('DONE_NO_SAVE')
