# CS423 期末项目 —— 便利店/画廊 桌面机甲摆件
# 阶段 4：结构版 v5（按正面参考图逐段标定比例；导弹槽口朝前）
# 输出：01_Blender\机甲_Mech.blend
# 约定：Z 向上，机体正面朝 -Y（导出 FBX 后在 Unity 里朝 +Z）
# 正面图标定（总高 3.5 m）：
#   帽檐顶 3.34 / 帽檐下沿 3.02 / 舱球心 2.62(r0.38) / 胸甲发光 1.92 / 髋 1.64
#   膝轴 0.96 / 踝轴 0.48 / 脚顶 0.40
#   腿只占 0.46H（短粗），头肩占 0.28H —— 整机“重型”观感的关键
import bpy, bmesh, math, os
from mathutils import Vector

BLEND = r"D:\CS423期末项目资源\01_Blender\机甲_Mech.blend"
PREVIEW = r"D:\CS423期末项目资源\06_Preview"
RAD = math.radians

# ---------------------------------------------------------------- 基础
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def _bsdf(m):
    return next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')

def mat(name, color, metallic=0.0, rough=0.5, emit=None, emit_str=0.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = _bsdf(m)
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    if emit is not None:
        b.inputs["Emission Color"].default_value = (*emit, 1.0)
        b.inputs["Emission Strength"].default_value = emit_str
    return m

def finish(ob, m, bevel=0.012, seg=2, name=None):
    if name:
        ob.name = name
    if m:
        ob.data.materials.append(m)
    if bevel > 0:
        md = ob.modifiers.new("Bevel", 'BEVEL')
        md.width = bevel
        md.segments = seg
        md.limit_method = 'ANGLE'
        md.angle_limit = RAD(30)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.shade_flat()
    return ob

def box(name, size, loc, rot=(0, 0, 0), m=None, bevel=0.012, seg=2):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    ob = bpy.context.object
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(ob, m, bevel, seg, name)

def cyl(name, r, depth, loc, axis='Z', m=None, verts=32, bevel=0.006, seg=2):
    rot = (0, 0, 0)
    if axis == 'X':
        rot = (0, RAD(90), 0)
    elif axis == 'Y':
        rot = (RAD(90), 0, 0)
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts,
                                        location=loc, rotation=rot)
    return finish(bpy.context.object, m, bevel, seg, name)

def sphere(name, r, loc, scale=(1, 1, 1), m=None, seg=48, rings=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=r, location=loc)
    ob = bpy.context.object
    ob.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(ob, m, 0.0, 1, name)

def loft(name, bottom, top, z0, z1, m=None, bevel=0.012, seg=2):
    """bottom/top = (cx, cy, w, d)；几何以两环中心为原点，便于镜像复制"""
    ox = (bottom[0] + top[0]) / 2.0
    oy = (bottom[1] + top[1]) / 2.0

    def ring(z, r):
        cx, cy, w, d = r
        cx -= ox
        cy -= oy
        return [Vector((cx - w / 2, cy - d / 2, z)), Vector((cx + w / 2, cy - d / 2, z)),
                Vector((cx + w / 2, cy + d / 2, z)), Vector((cx - w / 2, cy + d / 2, z))]
    bm = bmesh.new()
    vb = [bm.verts.new(p) for p in ring(z0, bottom)]
    vt = [bm.verts.new(p) for p in ring(z1, top)]
    bm.faces.new(list(reversed(vb)))
    bm.faces.new(vt)
    for i in range(4):
        bm.faces.new([vb[i], vb[(i + 1) % 4], vt[(i + 1) % 4], vt[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    ob.location = (ox, oy, 0.0)
    bpy.context.collection.objects.link(ob)
    return finish(ob, m, bevel, seg)

def torus(name, major, minor, loc, rot=(0, 0, 0), m=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=40, minor_segments=10,
                                     location=loc, rotation=rot)
    return finish(bpy.context.object, m, 0.0, 1, name)

def mirror_dup(objs, root):
    out = []
    for ob in objs:
        new = ob.copy()
        new.data = ob.data.copy()
        new.name = ob.name[:-2] + "_R" if ob.name.endswith("_L") else ob.name + "_R"
        bpy.context.collection.objects.link(new)
        new.parent = root
        new.location = ob.location.copy()
        new.location.x *= -1
        new.rotation_euler = ob.rotation_euler.copy()
        new.rotation_euler.y *= -1
        new.rotation_euler.z *= -1
        out.append(new)
    return out

# ---------------------------------------------------------------- 材质
def gradient_mat(name, c1, c2, metallic=0.85, rough=0.25, noise_scale=2.6, coat=0.45):
    """蓝紫渐变金属漆：噪波 + 色带驱动 Base Color（每块板件各自生成花纹）"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = _bsdf(m)
    tex = nt.nodes.new("ShaderNodeTexCoord")
    mapp = nt.nodes.new("ShaderNodeMapping")
    mapp.inputs["Scale"].default_value = (1.4, 1.4, 1.4)
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = noise_scale
    noise.inputs["Detail"].default_value = 5.0
    noise.inputs["Roughness"].default_value = 0.55
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    e = ramp.color_ramp.elements
    e[0].position = 0.34
    e[0].color = (*c1, 1)
    e[1].position = 0.70
    e[1].color = (*c2, 1)
    nt.links.new(tex.outputs["Object"], mapp.inputs["Vector"])
    nt.links.new(mapp.outputs["Vector"], noise.inputs["Vector"])
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    for key in ("Coat Weight", "Coat IOR", "Coat Roughness"):
        if key in bsdf.inputs and key == "Coat Weight":
            bsdf.inputs[key].default_value = coat
    return m

def build_materials():
    return {
        'armor':  gradient_mat("M_Mech_Armor", (0.105, 0.035, 0.34), (0.030, 0.235, 0.66),
                               metallic=0.80, rough=0.28, coat=0.25),
        'armor2': gradient_mat("M_Mech_ArmorLight", (0.16, 0.055, 0.46), (0.055, 0.36, 0.80),
                               metallic=0.75, rough=0.22, noise_scale=3.2, coat=0.30),
        'dark':   mat("M_Mech_Dark", (0.020, 0.021, 0.024), 0.35, 0.52),
        'steel':  mat("M_Mech_Steel", (0.36, 0.38, 0.41), 0.95, 0.30),
        'gold':   mat("M_Mech_Gold", (0.52, 0.37, 0.10), 0.92, 0.32),
        'glow':   mat("M_Mech_Glow", (0.05, 0.32, 0.48), 0.0, 0.30,
                      emit=(0.10, 0.78, 1.0), emit_str=7.0),
        'base':   mat("M_Mech_Base", (0.045, 0.045, 0.055), 0.55, 0.45),
    }

# ---------------------------------------------------------------- 单侧肢体（左，再镜像）
def build_side(M, left):
    def L(ob):
        left.append(ob)
        return ob

    # ---------- 脚（大而厚，趾部前伸）----------
    L(box("FootSole_L", (0.66, 1.16, 0.14), (0.50, -0.18, 0.17), m=M['dark'], bevel=0.018))
    L(loft("FootTop_L", (0.50, -0.20, 0.64, 0.98), (0.50, -0.10, 0.58, 0.72),
           0.24, 0.40, M['armor'], 0.014))
    L(loft("FootToe_L", (0.50, -0.66, 0.60, 0.40), (0.50, -0.58, 0.48, 0.26),
           0.14, 0.26, M['armor'], 0.010))
    L(box("FootHeel_L", (0.48, 0.26, 0.26), (0.50, 0.42, 0.26), m=M['dark'], bevel=0.012))
    L(box("FootStrap_L", (0.68, 0.12, 0.10), (0.50, 0.06, 0.42), m=M['steel'], bevel=0.006))

    # ---------- 踝 ----------
    L(cyl("AnkleDisc_L", 0.20, 0.42, (0.50, -0.02, 0.48), 'X', M['dark'], 32, 0.008))
    L(cyl("AnkleCover_L", 0.155, 0.46, (0.50, -0.02, 0.48), 'X', M['gold'], 32, 0.006))
    L(box("AnkleHousing_L", (0.34, 0.44, 0.24), (0.50, -0.02, 0.60), m=M['dark'], bevel=0.012))

    # ---------- 小腿（短，上宽下窄）----------
    L(loft("Shin_L", (0.50, 0.02, 0.44, 0.52), (0.51, 0.00, 0.62, 0.78),
           0.60, 0.90, M['armor'], 0.014))
    L(loft("ShinPlate_L", (0.50, -0.30, 0.36, 0.16), (0.51, -0.42, 0.54, 0.20),
           0.64, 0.88, M['armor2'], 0.010))
    L(box("ShinSlotA_L", (0.28, 0.06, 0.05), (0.50, -0.44, 0.70), m=M['gold'], bevel=0.004))
    L(box("ShinSlotB_L", (0.28, 0.06, 0.05), (0.50, -0.46, 0.79), m=M['gold'], bevel=0.004))

    # ---------- 膝（大圆盘 + 前盖）----------
    L(cyl("KneeDisc_L", 0.275, 0.50, (0.53, 0.00, 0.96), 'X', M['dark'], 32, 0.01))
    L(cyl("KneeCover_L", 0.225, 0.54, (0.53, 0.00, 0.96), 'X', M['steel'], 32, 0.008))
    L(cyl("KneeHub_L", 0.075, 0.58, (0.53, 0.00, 0.96), 'X', M['dark'], 20, 0.004))
    L(box("KneeCap_L", (0.40, 0.24, 0.30), (0.53, -0.32, 1.00), m=M['armor'], bevel=0.014))

    # ---------- 大腿（粗短）----------
    L(loft("Thigh_L", (0.50, 0.00, 0.60, 0.72), (0.47, 0.02, 0.68, 0.86),
           1.06, 1.60, M['armor'], 0.016))
    L(loft("ThighPlate_L", (0.50, -0.34, 0.46, 0.16), (0.47, -0.42, 0.56, 0.18),
           1.12, 1.56, M['armor2'], 0.012))
    L(box("ThighSide_L", (0.10, 0.46, 0.36), (0.83, 0.02, 1.34), m=M['dark'], bevel=0.01))

    # ---------- 髋 ----------
    L(cyl("HipDisc_L", 0.26, 0.34, (0.42, 0.02, 1.64), 'X', M['dark'], 32, 0.01))
    L(cyl("HipCover_L", 0.21, 0.38, (0.42, 0.02, 1.64), 'X', M['steel'], 32, 0.008))
    # 髋部裙甲（参考图里大腿外侧那两块大装甲）
    L(loft("HipSkirt_L", (0.66, -0.04, 0.34, 0.74), (0.60, -0.02, 0.30, 0.64),
           1.72, 2.16, M['armor'], 0.016))
    L(box("HipSkirtTrim_L", (0.30, 0.10, 0.06), (0.64, -0.36, 1.80), m=M['steel'], bevel=0.004))

    # ---------- 肩 ----------
    L(loft("ShoulderHousing_L", (0.86, 0.04, 0.60, 0.92), (0.84, 0.04, 0.64, 0.98),
           2.26, 3.00, M['armor'], 0.016))
    L(cyl("ShoulderDisc_L", 0.335, 0.38, (1.10, 0.04, 2.70), 'X', M['dark'], 40, 0.012))
    L(cyl("ShoulderRim_L", 0.35, 0.14, (1.21, 0.04, 2.70), 'X', M['armor'], 40, 0.01))
    L(cyl("ShoulderHub_L", 0.13, 0.12, (1.28, 0.04, 2.70), 'X', M['steel'], 28, 0.006))
    L(box("ShoulderSeam_L", (0.05, 0.66, 0.04), (1.27, 0.04, 2.70), m=M['dark'], bevel=0.003))
    L(box("ShoulderPad_L", (0.26, 0.86, 0.14), (0.80, 0.02, 3.04), m=M['armor2'], bevel=0.01))

    # ---------- 上臂 ----------
    L(cyl("ShoulderJoint_L", 0.17, 0.28, (1.02, 0.04, 2.28), 'Z', M['steel'], 24, 0.008))
    L(box("UpperArm_L", (0.42, 0.48, 0.42), (1.06, 0.02, 2.12), m=M['dark'], bevel=0.012))
    L(cyl("ElbowDisc_L", 0.15, 0.42, (1.06, 0.02, 1.96), 'X', M['steel'], 24, 0.006))

    # ---------- 前臂武器箱 ----------
    L(box("Forearm_L", (0.46, 0.90, 0.44), (1.06, -0.20, 1.82), m=M['dark'], bevel=0.016))
    L(box("ForearmTop_L", (0.40, 0.78, 0.10), (1.06, -0.20, 2.08), m=M['armor'], bevel=0.008))
    L(box("ForearmGrille_L", (0.06, 0.40, 0.22), (1.30, -0.12, 1.84), m=M['steel'], bevel=0.006))
    L(cyl("Barrel_L", 0.070, 0.52, (1.06, -0.84, 1.82), 'Y', M['steel'], 20, 0.006))
    L(cyl("Muzzle_L", 0.088, 0.12, (1.06, -1.12, 1.82), 'Y', M['dark'], 20, 0.008))
    L(box("BarrelSlit_L", (0.03, 0.10, 0.03), (1.06, -0.72, 1.92), m=M['glow'], bevel=0.002))

    # 4 个武器舱（2x2，外侧；镜头朝前 -Y，与正面参考一致）
    for iy, py in enumerate((-0.46, -0.10)):
        for iz, pz in enumerate((1.94, 1.72)):
            L(box("Pod_L_%d%d" % (iy, iz), (0.22, 0.28, 0.20), (1.32, py, pz),
                  m=M['steel'], bevel=0.01))
            L(cyl("PodLens_L_%d%d" % (iy, iz), 0.062, 0.06, (1.32, py - 0.16, pz), 'Y',
                  M['glow'], 20, 0.004))
            L(cyl("PodTube_L_%d%d" % (iy, iz), 0.028, 0.09, (1.32, py, pz + 0.13), 'Z',
                  M['gold'], 12, 0.003))

# ---------------------------------------------------------------- 主装配
def build_mech(M):
    root = bpy.data.objects.new("Mech", None)
    bpy.context.collection.objects.link(root)
    left = []
    build_side(M, left)
    mirror_dup(left, root)
    for ob in left:
        ob.parent = root

    # ---------- 底座 ----------
    cyl("BasePlate", 1.42, 0.10, (0, 0, 0.05), 'Z', M['base'], 64, 0.02).parent = root
    cyl("BaseRing", 1.18, 0.04, (0, 0, 0.11), 'Z', M['steel'], 64, 0.006).parent = root

    # ---------- 骨盆 / 腰 ----------
    box("Pelvis", (1.02, 0.68, 0.22), (0, 0.02, 1.74), m=M['dark'], bevel=0.014).parent = root
    loft("Waist", (0, 0.02, 0.88, 0.62), (0, 0.02, 0.96, 0.68),
         1.84, 1.98, M['dark'], 0.014).parent = root

    # ---------- 腰腹装甲（T 形发光）----------
    box("BellyPlate", (0.86, 0.18, 0.34), (0, -0.30, 1.92), m=M['armor'], bevel=0.012).parent = root
    box("BellyBar", (0.50, 0.06, 0.08), (0, -0.40, 1.98), m=M['glow'], bevel=0.003).parent = root
    box("BellyStem", (0.10, 0.06, 0.16), (0, -0.40, 1.88), m=M['glow'], bevel=0.003).parent = root

    # ---------- 躯干 ----------
    loft("TorsoLower", (0, 0.02, 1.12, 0.88), (0, 0.04, 1.32, 0.98),
         1.96, 2.62, M['armor'], 0.018).parent = root
    loft("TorsoUpper", (0, 0.04, 1.32, 0.98), (0, 0.06, 1.24, 0.90),
         2.62, 2.94, M['dark'], 0.016).parent = root
    box("ChestBack", (0.94, 0.46, 0.66), (0, 0.40, 2.48), m=M['dark'], bevel=0.014).parent = root

    # ---------- 驾驶舱球 ----------
    sphere("Cockpit", 0.38, (0, -0.20, 2.62), (1.0, 1.02, 1.0), M['armor2']).parent = root
    torus("CockpitRing", 0.385, 0.05, (0, 0.00, 2.62), (RAD(90), 0, 0), M['dark']).parent = root
    torus("CockpitRing2", 0.335, 0.027, (0, -0.44, 2.62), (RAD(90), 0, 0), M['steel']).parent = root
    box("CockpitGrille", (0.16, 0.06, 0.10), (-0.22, -0.48, 2.80), m=M['dark'], bevel=0.005).parent = root
    box("ChinCollar", (0.56, 0.28, 0.20), (0, -0.26, 2.28), m=M['dark'], bevel=0.01).parent = root

    # 舱球两侧竖向机械框（黑色立柱 + 青色缝 + 金点）
    for sx in (-1, 1):
        box("ChestStack", (0.22, 0.32, 0.62), (sx * 0.44, -0.32, 2.50), m=M['dark'], bevel=0.01).parent = root
        box("ChestSlit", (0.05, 0.06, 0.30), (sx * 0.44, -0.50, 2.50), m=M['glow'], bevel=0.003).parent = root
        box("ChestGold", (0.05, 0.05, 0.05), (sx * 0.44, -0.50, 2.24), m=M['gold'], bevel=0.003).parent = root

    # ---------- 顶甲（前伸斜檐 + 侧翼下压）----------
    loft("BrimBase", (0, -0.14, 1.52, 1.16), (0, -0.02, 1.02, 0.70),
         2.94, 3.34, M['armor'], 0.018).parent = root
    loft("BrimLip", (0, -0.60, 1.40, 0.36), (0, -0.46, 1.16, 0.30),
         2.86, 3.02, M['armor2'], 0.012).parent = root
    box("BrimRidge", (0.18, 0.96, 0.09), (0, -0.12, 3.36), m=M['steel'], bevel=0.008).parent = root
    box("BrimMark", (0.09, 0.09, 0.05), (0, -0.64, 2.96), m=M['gold'], bevel=0.003).parent = root
    for sx in (-1, 1):
        box("BrimWing", (0.28, 0.62, 0.08), (sx * 0.80, 0.12, 2.98),
            rot=(0, RAD(sx * -22), 0), m=M['armor'], bevel=0.008).parent = root

    # ---------- 背包 + 散热 ----------
    box("Backpack", (0.98, 0.48, 0.92), (0, 0.64, 2.50), m=M['armor'], bevel=0.016).parent = root
    for sx in (-1, 1):
        box("BackVent", (0.24, 0.06, 0.34), (sx * 0.20, 0.90, 2.50), m=M['dark'], bevel=0.006).parent = root
        for i in range(4):
            box("BackVentFin", (0.22, 0.04, 0.025), (sx * 0.20, 0.93, 2.37 + i * 0.10),
                m=M['steel'], bevel=0.002).parent = root

    # ---------- 左肩顶导弹箱（槽口朝前 -Y）----------
    box("MissileBox", (0.72, 0.56, 0.32), (0.72, 0.34, 3.22), m=M['steel'], bevel=0.012).parent = root
    box("MissileLid", (0.66, 0.44, 0.06), (0.72, 0.36, 3.40), m=M['dark'], bevel=0.006).parent = root
    for ix in range(4):
        for iz in range(3):
            cyl("MissileTube", 0.032, 0.10,
                (0.48 + ix * 0.16, 0.05, 3.12 + iz * 0.10), 'Y', M['gold'], 14, 0.003).parent = root

    # ---------- 天线 ----------
    cyl("Antenna", 0.016, 0.24, (0.32, 0.46, 3.42), 'Z', M['steel'], 8, 0.002).parent = root

    return root

# ---------------------------------------------------------------- 主流程
def main():
    reset()
    M = build_materials()
    build_mech(M)

    objs = [o for o in bpy.data.objects if o.type == 'MESH']
    xs, ys, zs = [], [], []
    for o in objs:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            xs.append(p.x); ys.append(p.y); zs.append(p.z)
    tris = 0
    for o in objs:
        tris += sum(max(0, len(p.vertices) - 2) for p in o.data.polygons)
    print("[MECH] 零件数 =", len(objs))
    print("[MECH] 包围盒 X %.2f..%.2f  Y %.2f..%.2f  Z %.2f..%.2f" %
          (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)))
    print("[MECH] 尺寸 = %.2f x %.2f x %.2f m（含底座）" %
          (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)))
    print("[MECH] 基础三角面 =", tris)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print("[MECH] saved", BLEND)

if __name__ == "__main__":
    main()
