# Convenience Store Scene Notes (Current Version · Fully Stocked)

CS423 final project · Convenience store part · 2026-12-06

> Reference note: the English translation of the group's store modelling working notes. File paths have been aligned with this submission package (`01_Blender`, `02_Export`, `03_Textures`, `05_Scripts`); Blender is run as `blender`.

**Current state**: 8×6 m store plus **457 products** (A–F six shelves / label groups + four fridge shelves + counter candy + window stickers), counter appliances, four-wall environment props and front-of-store props; later work added the café, the gallery and the street (opposite shopfronts, 12 m wide asphalt road, lane markings, roadside bollards, street lamps, tree pits, distant city backdrop). All of the above is saved in `01_Blender/Store.blend`. The style is low-poly, texture-free and mobile-friendly; 3D text product names are replaced by text labels generated from the label atlas `03_Textures/labels_atlas_24.png`.

Blender 5.2.1 LTS, scripted headless builds. The exported FBX is not overwritten after first export (re-importing would overwrite the Unity scene setup); re-export is triggered manually with `export_counter.py` and the other export scripts.

The core data used for grading is in `02_Export/blockout_manifest.csv`.

---

## 0. Overall positioning (requirements locked 2026-12-06)

- 8 × 6 m store, single floor, interior clear height ~2.8 m; one double glass entrance door and one glass display window on the front façade; a **double-door glass fridge** on the right inside wall.
- The player can walk around inside the store freely (no steep slopes, no low obstacles).
- Three grading interactions: **examine / change the environment / select an object** (10 marks each).
- All assets are group-original and made in Blender; Unity only carries out assembly, materials and interaction.

---

## 1. Store shell

| Part | Dimensions / position | Object name in Blender |
|---|---|---|
| Concrete foundation | 8.4 × 6.4 m, thickness 0.10 m (`Base_Concrete`) | single mesh |
| Floor | 8×6 m, thickness 0.10 m, at Z 0–0.10 m; `Floor` |
| Four walls | 0.2 m thick bricks, height 2.8 m on top of the floor (old `Wall_Front/Back/Left/Right` set removed) | `Wall_Front/Back/Left/Right` |
| Front façade opening | door opening 1.8 m wide × 2.2 m high (double glass door), display window opening 3.5 m wide × 1.6 m high, sill 0.9 m | inside `Wall_Front` only |
| Ceiling + roof | roof slab at Z 3.05 m (`Roof`) | `Roof_Ceiling` |

---

## 2. Fixtures

Re-read from the original script that generated `Store_Blockout_v02`; all present in `Store_Blockout_v02.blend` (no change compared with v01's dimensions):

| Object name | Outer dimensions (X × Y × Z) | Position | Remarks |
|---|---|---|---|
| `SM_Refrigerator` | 1.90 × 0.70 × 2.05 | right side of the back wall, X 2.75–4.65 | four shelf layers: 0.23 / 0.68 / 1.13 / 1.58 m |
| `SM_CheckoutCounter` | 2.00 × 0.65 × 1.05 | X 2.15–4.15, Y = 0.37…0.47 (near the front wall) | countertop height 1.05 |
| `SM_CounterBack` | 2.00 × 0.38 × 1.32 | behind the counter | back cabinet |
| `SM_BlindBoxGacha` | 0.55 × 0.45 × 0.52 | counter top left | removed from the final scene (kept only as a record) |
| `SM_ShelfGondola` | 1.2 × 0.5 × 1.5 | on the left inside wall, X 0.03–0.53 | set as an example |

Old v01 had 6 fixtures; the final `Store.blend` keeps **5** (`SM_Refrigerator`, `SM_CheckoutCounter`, `SM_CounterBack`, `SM_ShelfGondola` and `SM_LineFacade_01`).

---

## 3. Products & shelves (final, 457 items)

`Store_Blockout_v02` product generation is scripted exclusively by `build_products.py`; each shelf board / fridge layer randomly generates boxes.
**Final counts**: the A–F six shelves have **255** items + the four fridge layers have **150** items + counter candy **4** + window stickers **48**.

| Shelf / display | Facing | Number of rows | Clear height | Items | Contents |
|---|---|---|---|---|---|
| A | +X | 4 | 0.36 | 96 | Chocolate (B01–B06), biscuits (B07), confectionery (B09) |
| B | +X | 4 | 0.36 | 96 | Puffed snacks (B04), instant noodles (B02), snacks (B03/B05), gum (B08) |
| C | −X | 4 | 0.36 | 96 | Beverages (B12), water (B11) |
| D | −X | 4 | 0.36 | 96 | Daily/health (B14), stationery (B13) |
| E | +Y | 4 | 0.36 | 96 | Daily/health (B14), snack bags (B15) |
| F | +Y | 4 | 0.36 | 96 | Puffed snacks (B04), snack bags (B15) |

> Note: (above table shows the shelf capacity per shelf; final placed numbers equal the numbers reached after the "fill all shelves" pass).

Fridge four layers: 0.23 / 0.68 / 1.13 / 1.58 m, facing −X, 150 items in total (bottles, cans, cartons); below the counter: candy 4 items.

Label textures: generated from `gen_labels.ps1` to `03_Textures/labels_atlas_24.png` (24 names) and used by Unity `ProductsAtlas` material; the legacy 16-label version `labels_atlas_16.png` is kept for reference.

Products have the custom property `product` (name + price); Unity reads it to build the info card and checkout total.

---

## 4. Player / interaction skeleton (done)

- **Teleport locomotion**: XR Interaction Toolkit `Locomotion` — Teleportation Provider + Teleportation Area (floor & store interior) + Teleportation Anchor to the street & gallery door.
- **Grab / select**: ray interactor (left hand) + near interaction; grabbing uses toggle mode (press once to grab, press again to release), trigger = G key in the simulator.
- **Sockets**: the backpack is a "socket-like" data structure (list of items + total price), showing item list in the backpack panel; checkout clears the backpack.
- **Light switch**: wall switch uses a toggle interactor to flip the ceiling light + light panel emission + ambient light; the store sign `Store` is switched on and off together with the interior lights.

---

## 5. Scripts and pipeline (working method)

All modelling scripts are in `05_Scripts/`. The workflow:

```powershell
# step 1: build the blockout
blender --background --python 05_Scripts\build_blockout.py
# step 2: add products & labels
blender --background --python 05_Scripts\build_products.py
# step 3: export the OBJ/FBX used by Unity (after manual import into Unity, no re-export)
```

**Key rule**: after importing into Unity, never re-export the same FBX into the same path (it would overwrite the Unity scene references / materials). If the model must be changed, edit a copy in the `.blend`, export to a **new** FBX file name, then swap it inside Unity.

### File list

| File | Purpose | Status |
|---|---|---|
| `build_blockout.py` | Create store shell, fixtures, counter, shelves | committed |
| `build_products.py` | Generate products on all shelves and the fridge | committed |
| `export_counter.py` | Export counter & props FBX (SM_Counter_WithExtras) | committed |
| `gen_labels.ps1` | Generate label atlas PNG | committed |
| `build_cafe.py` + `cafe_refine*.py` | Build and refine the café | committed |
| `build_mech.py` | Build the mech ornament | committed |
| `apply_wall_a.py`, `apply_floor_c.py`, `apply_ceiling_a.py`, `apply_sign_a.py` | Apply material variants selected in review | committed |
| `inspect_*.py`, `*_materials*.py` | Auxiliary inspect / experiment scripts | kept in the folder |

---

## 6. Later revisions (materials, café, gallery, street)

- **Environment material selection (2026-12-12)**: floor → C (wood grain), wall → A (warm grey), ceiling & light panels → A (mineral board + soft-light panel). Applied by the `apply_*` and `*_materials*.py` scripts in `05_Scripts`.
- **Store sign (2026-12-13)**: the sign reads **Store**, modelled in Blender (`sign_options.py` / `apply_sign_a.py`), attached to the front façade and exported as its own mesh; switches on and off together with the interior lights in Unity.
- **Café (2026-12-13, built by Wang Yexiang)**: separate `Cafe.blend`, exported as five FBX files under `02_Export/Cafe/` (`SM_Cafe_Shell`, `SM_Cafe_Counter`, `SM_Cafe_Furniture`, `SM_Cafe_Equipment`, `SM_Cafe_Decor`); ordering screen at the counter (three drinks ¥18 / ¥22 / ¥24), sit down on chairs and press Space to taste.
- **Mech ornament & Deadpool figure (2026-12-12 / 2026-12-14)**: `Mech.blend` → `SM_Mech.fbx`; Deadpool FBX and source under `02_Export/Deadpool/` (`Deadpool_Prop.fbx`, `Deadpool_Prop.blend`). Both sit on the counter, can be picked up and rotated for inspection, and cannot be put in the backpack.
- **Street (2026-12-08)**: `build_street.py` → `SM_Street.fbx`; opposite shopfronts, road, street lamps, tree pits, portal to the gallery.

---

## 7. Import into Unity (points to watch)

1. FBX export: apply transforms; unit scale 1, axis Y up, forward −Z; no embedded camera / light.
2. Textures: place `03_Textures` under `Assets/Store/Textures/` with the intended folder structure; set wrap mode Repeat, filter Bilinear.
3. Materials: use URP Lit; metallic 0, smoothness from the roughness maps (inverted); the product atlas uses the `ProductsAtlas` material.
4. Do not re-export the FBX in place after the scene references are set.

---

## 8. Known constraints

- Keep the 8×6 m footprint and the walkable interior clear of obstructions.
- Keep all display faces at a readable height for the player (0.9–1.6 m).
- Each object keeps a single working `.blend`; modifications overwrite in place, exports use fixed FBX names.

---

## 9. Re-running the build (three steps, all writing to fixed file names)

```powershell
blender --background --python 05_Scripts\build_blockout.py   # rebuilds 01_Blender/Store_Blockout_v01.blend
blender --background --python 05_Scripts\build_products.py   # rebuilds 01_Blender/Store_Blockout_v02.blend
blender --background --python 05_Scripts\export_counter.py   # exports 02_Export/SM_Counter_WithExtras.fbx
```

`01_Blender/_backup/` keeps earlier copies of `Store.blend` taken before the ceiling, floor, wall and sign revisions.