# CS423 —— 咖啡店简模（新文件 咖啡店_Cafe.blend）
# 位置沿用街道世界坐标：门面 y=3.15，店内向 -Y 延伸；x 4.00..8.20（便利店右侧空墙段）
import bpy, os, math
import numpy as np
import mathutils

BLEND = r"D:\CS423期末项目资源\01_Blender\咖啡店_Cafe.blend"
OUT = r"D:\CS423期末项目资源\06_Preview"
FONT = r"C:\Windows\Fonts\bahnschrift.ttf"

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.unit_settings.system = 'METRIC'

# ---------------- 材质 ----------------
def mat(name, base, rough=0.6, metal=0.0, emit=None, estr=0.0, alpha=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (400, 0)
    b = nt.nodes.new("ShaderNodeBsdfPrincipled"); b.location = (100, 0)
    nt.links.new(b.outputs["BSDF"], out.inputs["Surface"])
    b.inputs["Base Color"].default_value = (*base, 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1.0)
        b.inputs["Emission Strength"].default_value = estr
    if alpha < 1.0:
        b.inputs["Alpha"].default_value = alpha
        m.blend_method = 'BLEND'
    return m


M_WALL = mat("M_Block_Wall", (0.56, 0.54, 0.51), 0.80)
M_FLOOR = mat("M_Cafe_Floor", (0.40, 0.28, 0.19), 0.55)
M_WALLIN = mat("M_Cafe_Wall", (0.84, 0.82, 0.77), 0.85)
M_CEIL = mat("M_Cafe_Ceiling", (0.90, 0.90, 0.88), 0.90)
M_WOOD = mat("M_Cafe_Wood", (0.28, 0.19, 0.12), 0.55)
M_STONE = mat("M_Cafe_Stone", (0.19, 0.19, 0.20), 0.35)
M_METAL = mat("M_Cafe_Metal", (0.24, 0.25, 0.26), 0.38, metal=0.85)
M_GLASS = mat("M_Cafe_Glass", (0.72, 0.80, 0.84), 0.10, alpha=0.30)
M_FRAME = mat("M_Cafe_Frame", (0.12, 0.13, 0.13), 0.45, metal=0.4)
M_SIGN = mat("M_Cafe_Sign", (0.91, 0.90, 0.85), 0.35, emit=(0.62, 0.58, 0.48), estr=2.6)
M_LOGO = mat("M_Cafe_Logo", (0.045, 0.27, 0.23), 0.45)
M_LAMP = mat("M_Cafe_Lamp", (0.95, 0.90, 0.80), 0.30, emit=(1.0, 0.86, 0.66), estr=4.0)
M_MENU = mat("M_Cafe_Menu", (0.09, 0.10, 0.11), 0.55)
M_CLOTH = mat("M_Cafe_Cloth", (0.55, 0.20, 0.16), 0.75)   # 椅面/软垫


def box(name, x0, x1, y0, y1, z0, z1, m):
    mesh = bpy.data.meshes.new(name)
    verts = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
             (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    sc.collection.objects.link(ob)
    if m:
        ob.data.materials.append(m)
    return ob


def cyl(name, cx, cy, z0, z1, r, m, seg=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=seg, radius=r, depth=(z1 - z0),
                                        location=(cx, cy, (z0 + z1) / 2))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(m)
    return ob


def sphere(name, cx, cy, cz, r, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=r, location=(cx, cy, cz))
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(m)
    return ob


# ---------------- 尺寸 ----------------
X0, X1 = 4.00, 8.20        # 店面外宽
IX0, IX1 = 4.15, 8.05      # 室内净宽
FY0, FY1 = 3.10, 3.15      # 门面墙厚度（与街道一致）
DY0, DY1 = -2.85, 3.10     # 室内深度
DH = 3.00                  # 室内层高
FH = 3.60                  # 立面总高
DX0, DX1 = 5.45, 6.85      # 门洞
DHOLE = 2.35

# ---------------- 1. 替换外墙（原 SM_Block_SelfWall_R 在 Unity 里要禁用） ----------------
box("SM_SelfWall_Cafe_L", X0, DX0, FY0, FY1, 0, FH, M_WALL)
box("SM_SelfWall_Cafe_R", DX1, 18.0, FY0, FY1, 0, FH, M_WALL)
box("SM_SelfWall_Cafe_Lintel", DX0, DX1, FY0, FY1, DHOLE, FH, M_WALL)

# ---------------- 2. 门面：门框、玻璃门、橱窗、雨棚 ----------------
box("SM_Cafe_DoorJamb_L", DX0 - 0.06, DX0, FY0, FY1 + 0.02, 0, DHOLE + 0.06, M_FRAME)
box("SM_Cafe_DoorJamb_R", DX1, DX1 + 0.06, FY0, FY1 + 0.02, 0, DHOLE + 0.06, M_FRAME)
box("SM_Cafe_DoorHead", DX0 - 0.06, DX1 + 0.06, FY0, FY1 + 0.02, DHOLE, DHOLE + 0.06, M_FRAME)

# 双开玻璃门（各向外开 32°，留出通行宽度）
for side in ("L", "R"):
    w = (DX1 - DX0) / 2 - 0.02
    if side == "L":
        leaf = box("SM_Cafe_DoorGlass_L", 0, w, -0.02, 0.02, 0.02, DHOLE - 0.05, M_GLASS)
        leaf.location = (DX0, FY1 + 0.05, 0)
        leaf.rotation_euler = (0, 0, math.radians(32))
    else:
        leaf = box("SM_Cafe_DoorGlass_R", -w, 0, -0.02, 0.02, 0.02, DHOLE - 0.05, M_GLASS)
        leaf.location = (DX1, FY1 + 0.05, 0)
        leaf.rotation_euler = (0, 0, math.radians(-32))

# 橱窗
def window(tag, wx0, wx1):
    box("SM_Cafe_WinGlass_" + tag, wx0, wx1, FY1 - 0.01, FY1 + 0.01, 0.72, 2.28, M_GLASS)
    box("SM_Cafe_WinFrame_" + tag, wx0 - 0.05, wx1 + 0.05, FY0, FY1 + 0.02, 0.66, 0.72, M_FRAME)
    box("SM_Cafe_WinFrame_" + tag, wx0 - 0.05, wx1 + 0.05, FY0, FY1 + 0.02, 2.28, 2.34, M_FRAME)
    box("SM_Cafe_WinFrame_" + tag, wx0 - 0.05, wx0, FY0, FY1 + 0.02, 0.66, 2.34, M_FRAME)
    box("SM_Cafe_WinFrame_" + tag, wx1, wx1 + 0.05, FY0, FY1 + 0.02, 0.66, 2.34, M_FRAME)


window("L", X0 + 0.35, DX0 - 0.35)
window("R", DX1 + 0.35, X1 - 0.25)

# 雨棚（薄板 + 前缘）
box("SM_Cafe_Awning", X0 + 0.12, X1 - 0.10, FY1, FY1 + 0.55, 2.36, 2.42, M_LOGO)
box("SM_Cafe_AwningEdge", X0 + 0.12, X1 - 0.10, FY1 + 0.50, FY1 + 0.55, 2.28, 2.42, M_LOGO)

# 门垫
box("SM_Cafe_Mat", DX0 + 0.05, DX1 - 0.05, FY1, FY1 + 0.62, 0.0, 0.012, M_MENU)

# 招牌灯箱 + 字
box("SM_Cafe_Sign", X0 + 0.30, X1 - 0.30, FY1, FY1 + 0.08, 2.47, 3.06, M_SIGN)
box("SM_Cafe_SignFrame", X0 + 0.25, X1 - 0.25, FY1, FY1 + 0.05, 2.41, 2.47, M_FRAME)

font = bpy.data.fonts.load(FONT)
cu = bpy.data.curves.new("CafeText_c", type='FONT')
cu.body = "Cafe"
cu.font = font
cu.size = 0.5
cu.align_x = 'CENTER'
cu.align_y = 'CENTER'
cu.extrude = 0.004
cu.resolution_u = 8
txt = bpy.data.objects.new("SM_Cafe_SignText", cu)
sc.collection.objects.link(txt)
txt.rotation_euler = (math.radians(90), 0, math.radians(180))
bpy.context.view_layer.objects.active = txt
txt.select_set(True)
bpy.ops.object.convert(target='MESH')
bpy.context.view_layer.update()
s = 0.92 / max(txt.dimensions.x, 1e-6)
txt.scale = (s, s, s)
txt.location = (6.10, FY1 + 0.086, 2.755)
txt.data.materials.append(M_LOGO)

# ---------------- 3. 室内壳体 ----------------
box("SM_Cafe_Floor", IX0, IX1, DY0, FY1, -0.05, 0.0, M_FLOOR)
box("SM_Cafe_Ceiling", IX0, IX1, DY0, FY1, DH, DH + 0.05, M_CEIL)
box("SM_Cafe_Wall_L", X0 + 0.10, IX0, DY0, FY1, 0, DH, M_WALLIN)
box("SM_Cafe_Wall_R", IX1, X1 - 0.10, DY0, FY1, 0, DH, M_WALLIN)
box("SM_Cafe_Wall_Back", IX0, IX1, DY0 - 0.05, DY0, 0, DH, M_WALLIN)

# 踢脚线
box("SM_Cafe_Skirting_L", IX0, IX0 + 0.02, DY0, FY1, 0, 0.11, M_WOOD)
box("SM_Cafe_Skirting_R", IX1 - 0.02, IX1, DY0, FY1, 0, 0.11, M_WOOD)
box("SM_Cafe_Skirting_B", IX0, IX1, DY0, DY0 + 0.02, 0, 0.11, M_WOOD)

# ---------------- 4. 吧台 + 后场 ----------------
CX0, CX1 = 4.40, 7.80
CY0, CY1 = -2.78, -2.18
box("SM_Cafe_Counter", CX0, CX1, CY0, CY1, 0, 1.02, M_WOOD)
box("SM_Cafe_CounterTop", CX0 - 0.03, CX1 + 0.03, CY0 - 0.03, CY1 + 0.06, 1.02, 1.08, M_STONE)
# 前立面装饰条
box("SM_Cafe_CounterTrim", CX0, CX1, CY1 - 0.02, CY1, 0.90, 0.94, M_STONE)

# 咖啡机
box("SM_Cafe_MachineBody", 6.55, 7.45, -2.74, -2.30, 1.08, 1.66, M_METAL)
box("SM_Cafe_MachineTop", 6.62, 7.38, -2.70, -2.34, 1.66, 1.72, M_METAL)
box("SM_Cafe_MachineGroup", 6.62, 6.86, -2.62, -2.42, 1.20, 1.22, M_FRAME)
box("SM_Cafe_MachineGroup2", 7.14, 7.38, -2.62, -2.42, 1.20, 1.22, M_FRAME)
box("SM_Cafe_MachinePanel", 6.95, 7.10, -2.32, -2.30, 1.30, 1.52, M_FRAME)
# 研磨机 / 小设备
box("SM_Cafe_Grinder", 5.95, 6.25, -2.66, -2.36, 1.08, 1.46, M_METAL)
cyl("SM_Cafe_GrinderHopper", 6.10, -2.51, 1.46, 1.62, 0.085, M_GLASS)
# 杯堆
for i, (dx, dy) in enumerate([(5.55, -2.55), (5.68, -2.55), (5.55, -2.42)]):
    cyl(f"SM_Cafe_Cup_{i+1}", dx, dy, 1.08, 1.20, 0.045, M_WALL)

# 菜单板（后墙）
box("SM_Cafe_MenuBoard", 4.55, 6.35, DY0, DY0 + 0.04, 1.70, 2.60, M_MENU)
for i, z in enumerate([2.36, 2.12, 1.88]):
    box(f"SM_Cafe_MenuLine_{i+1}", 4.72, 6.10, DY0 + 0.04, DY0 + 0.055, z, z + 0.055, M_SIGN)

# ---------------- 5. 座位区 ----------------
def chair(tag, cx, cy, rot):
    parts = []
    parts.append(box(f"SM_Cafe_ChairSeat_{tag}", -0.21, 0.21, -0.20, 0.20, 0.44, 0.50, M_CLOTH))
    parts.append(box(f"SM_Cafe_ChairBack_{tag}", -0.21, 0.21, 0.14, 0.20, 0.50, 0.90, M_WOOD))
    for i, (lx, ly) in enumerate([(-0.18, -0.16), (0.14, -0.16), (-0.18, 0.12), (0.14, 0.12)]):
        parts.append(box(f"SM_Cafe_ChairLeg_{tag}{i}", lx, lx + 0.04, ly, ly + 0.04, 0.0, 0.44, M_METAL))
    for p in parts:
        p.location = (cx, cy, 0)
        p.rotation_euler = (0, 0, math.radians(rot))


def table(tag, cx, cy):
    cyl(f"SM_Cafe_TableTop_{tag}", cx, cy, 0.72, 0.76, 0.36, M_WOOD)
    cyl(f"SM_Cafe_TableLeg_{tag}", cx, cy, 0.0, 0.72, 0.05, M_METAL)
    cyl(f"SM_Cafe_TableBase_{tag}", cx, cy, 0.0, 0.03, 0.22, M_METAL)


for tag, cx, cy in (("A", 5.05, 1.45), ("B", 7.05, 1.45)):
    table(tag, cx, cy)
    chair(tag + "1", cx, cy - 0.72, 0)
    chair(tag + "2", cx, cy + 0.72, 180)

# 吧台前高脚凳 2 个
for i, cx in enumerate((5.10, 6.10)):
    cyl(f"SM_Cafe_StoolSeat_{i+1}", cx, -1.72, 0.66, 0.72, 0.17, M_CLOTH)
    cyl(f"SM_Cafe_StoolLeg_{i+1}", cx, -1.72, 0.0, 0.66, 0.035, M_METAL)
    cyl(f"SM_Cafe_StoolBase_{i+1}", cx, -1.72, 0.0, 0.025, 0.18, M_METAL)

# ---------------- 6. 吊灯 ----------------
for i, (cx, cy) in enumerate(((5.10, -1.72), (6.10, -1.72), (6.05, 1.45))):
    cyl(f"SM_Cafe_LampCord_{i+1}", cx, cy, 2.52, DH, 0.008, M_FRAME)
    sphere(f"SM_Cafe_LampShade_{i+1}", cx, cy, 2.46, 0.115, M_LAMP)

# ---------------- 7. 灯光 + 世界 ----------------
def area(name, loc, rot, energy, size, color=(1.0, 0.92, 0.80)):
    ld = bpy.data.lights.new(name, type='AREA')
    ld.energy = energy
    ld.size = size
    ld.color = color
    ob = bpy.data.objects.new(name, ld)
    sc.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = rot
    return ob


area("LGT_Cafe_01", (5.10, -1.72, 2.35), (0, 0, 0), 40, 0.4)
area("LGT_Cafe_02", (6.10, -1.72, 2.35), (0, 0, 0), 40, 0.4)
area("LGT_Cafe_03", (6.05, 1.45, 2.35), (0, 0, 0), 45, 0.5)
area("LGT_Cafe_Entry", (6.10, 2.60, 2.60), (math.radians(-70), 0, 0), 30, 1.2)

world = bpy.data.worlds.new("World_Cafe")
sc.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
bg.inputs[0].default_value = (0.035, 0.045, 0.07, 1.0)
bg.inputs[1].default_value = 1.0

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("saved", BLEND)

# ---------------- 8. 渲染预览 ----------------
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 40
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 720
sc.view_settings.view_transform = 'AgX'
try:
    sc.view_settings.look = 'AgX - Punchy'
except Exception:
    pass

# 街道侧补一盏弱光，让门面可见（仅预览）
area("LGT_Preview_Street", (6.4, 7.6, 3.6), (math.radians(-58), 0, 0), 260, 3.0)


def shoot(name, loc, look, lens, fstop=8.0):
    cd = bpy.data.cameras.new("TmpCam_d_" + name)
    cd.lens = lens
    cam = bpy.data.objects.new("TmpCam_" + name, cd)
    sc.collection.objects.link(cam)
    cam.location = loc
    d = np.array(look) - np.array(loc)
    cam.rotation_euler = mathutils.Vector(d / np.linalg.norm(d)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    print("rendered", name)


shoot("cafe_01_门面", (6.10, 9.60, 1.85), (6.10, 3.15, 1.95), 38)
shoot("cafe_02_门口向内", (6.15, 3.60, 1.62), (6.05, -1.60, 1.35), 22)
shoot("cafe_03_室内广角", (7.62, -1.92, 1.58), (4.95, 2.55, 1.20), 24)
shoot("cafe_04_吧台", (5.35, 0.10, 1.55), (6.85, -2.60, 1.20), 30)

print("DONE")
