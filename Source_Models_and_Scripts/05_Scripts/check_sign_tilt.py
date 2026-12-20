import bpy
import mathutils

for name in ["SM_Facade_Sign", "SM_Facade_SignFrame", "SM_Facade_Awning", "SM_Facade_LogoBar_01", "SM_Facade_LogoMark"]:
    o = bpy.data.objects.get(name)
    if not o:
        continue
    rot = tuple(round(a * 57.29578, 2) for a in o.rotation_euler)
    ws = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    zs = sorted(v.z for v in ws)
    xs = sorted(v.x for v in ws)
    ys = sorted(v.y for v in ws)
    print(f"{name}: rot={rot}  X {xs[0]:.3f}..{xs[-1]:.3f}  Y {ys[0]:.3f}..{ys[-1]:.3f}  Z {zs[0]:.3f}..{zs[-1]:.3f}")
    # 顶点两端高度
    me = o.data
    mw = o.matrix_world
    left = [ (mw @ v.co).z for v in me.vertices if (mw @ v.co).x < xs[0] + 0.02 ]
    right = [ (mw @ v.co).z for v in me.vertices if (mw @ v.co).x > xs[-1] - 0.02 ]
    if left and right:
        print(f"    左端 Z {min(left):.3f}..{max(left):.3f}   右端 Z {min(right):.3f}..{max(right):.3f}")
