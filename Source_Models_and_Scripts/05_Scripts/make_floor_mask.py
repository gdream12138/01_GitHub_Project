# 由 roughness 图生成 URP Lit 的 MetallicGlossMap（R=金属度0，A=光滑度=1-粗糙度）
import bpy, os
import numpy as np

TEX = r"D:\CS423期末项目资源\03_Textures\floor"
src = os.path.join(TEX, "floor_C_roughness.png")
img = bpy.data.images.load(src)
w, h = img.size
px = np.empty(w * h * 4, dtype=np.float32)
img.pixels.foreach_get(px)
px = px.reshape(h, w, 4)
rough = px[:, :, 0]
smooth = np.clip(1.0 - rough, 0, 1)

out = np.zeros((h, w, 4), dtype=np.float32)
out[:, :, 3] = smooth
mask = bpy.data.images.new("floor_C_mask", width=w, height=h, alpha=True, float_buffer=False)
mask.colorspace_settings.name = 'Non-Color'
mask.pixels.foreach_set(out.ravel())
mask.filepath_raw = os.path.join(TEX, "floor_C_mask.png")
mask.file_format = 'PNG'
mask.save()
print("mask saved", os.path.join(TEX, "floor_C_mask.png"),
      "smooth range", float(smooth.min()), float(smooth.max()))
