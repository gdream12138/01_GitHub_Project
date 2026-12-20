import bpy, os
objs=[o for o in bpy.data.objects if o.type=='MESH' and (o.name.startswith('SM_Cafe') or o.name.startswith('SM_SelfWall_Cafe'))]
print('COUNT',len(objs))
for o in sorted(objs,key=lambda x:x.name):
    m=o.material_slots[0].material.name if o.material_slots and o.material_slots[0].material else 'NONE'
    print('OBJ|%s|%s'%(o.name,m))
print('MATLIST', sorted(set([ (o.material_slots[0].material.name if o.material_slots and o.material_slots[0].material else 'NONE') for o in objs])))
