# CS423 Final Project — One Street, Three Spaces

A walk-in VR street with three enterable scenes, modelled by the group in Blender and built in Unity:
a corner **convenience store** (near side), a **café** beside it, and a two-storey **gallery** across the road.
All three required interactions are implemented — inspecting objects, changing the environment, and
selecting objects into a backpack — and the scenes are joined by a portal across the street.

- **Course:** CS423 Designing for Virtual Environments · Group3 · December 2026
- **Group members:** Cai Fengjun (24127388) · Du Sihan (24126179) · Wang Yexiang (24126250) · Xian Yan (24125610)


---

## What is in this repository

| Folder | Contents |
|---|---|
| `Unity_Project/StoreGallery/` | The runnable Unity 6 project (`Assets/`, `Packages/`, `ProjectSettings/`). Everything needed to run the build is in here. |
| `Source_Models_and_Scripts/` | Modelling sources: Blender files (`01_Blender/`), exported FBX sets (`02_Export/`), floor/wall/ceiling textures and label atlases (`03_Textures/`), the Python modelling and export scripts (`05_Scripts/`), and `Reference_Store_Modeling_Notes.md`. |

The project report (PDF) and the full run instructions are submitted together with this project link.

---

## Requirements

- **Unity 6000.6.3f1** (Unity 6) with **URP 17.6.0**
- Packages are declared in `Unity_Project/StoreGallery/Packages/manifest.json` and restored automatically by Unity on first open (a network connection is needed the first time):
  - `com.unity.render-pipelines.universal` 17.6.0
  - `com.unity.xr.interaction.toolkit` 3.6.0
  - `com.unity.inputsystem` 1.20.0
  - `com.unity.xr.management` 4.7.0, `com.unity.xr.openxr` 1.18.0
  - `com.unity.ugui` 2.6.0
- **No VR headset is required.** Head and hands are simulated with the XR Device Simulator (keyboard + mouse). The project is configured for OpenXR, so a headset also works if connected.

## How to open and run

1. Unity Hub → **Add** → **Add project from disk** → select the `Unity_Project/StoreGallery` folder → open with **Unity 6000.6.3f1**. The first import takes a few minutes while Unity builds the `Library` folder.
2. The entry scene `Assets/Store/Scenes/Store.unity` (convenience store + café + street) opens automatically once the project finishes loading. If the editor is still on an empty scene, open `Assets/Store/Scenes/Store.unity` from the Project window.
3. Press **Play**. Click once inside the Game view so the window receives keyboard input.
4. Walk across the road to the portal (the doorway on the far side) to load `Assets/Gallery/Scenes/SampleScene.unity` (the gallery). Both scenes are already registered in Build Settings; the return door in the gallery leads back to the convenience store.

## Controls (keyboard + mouse)

| Scene | Action | Key / gesture |
|---|---|---|
| Global | Walk | `W` `A` `S` `D` |
| Global | Look around | Arrow keys, or hold right mouse button and drag; scroll wheel to zoom |
| Global | Switch simulated device / reset pose | `Tab` cycles the simulated controller; `R` resets the pose |
| Global | Pick up / put down (toggle — press once to grab, press again to release) | `G`, or point the ray at an object and press the trigger (left mouse button) |
| Store | Grab a product → name and price card appears; `F` puts it in the backpack | `F` |
| Store | Open / close the backpack (item list + total price) | `I` |
| Store | Wall light switch (4 ceiling panels, emissive boards, ambient light and the "Store" sign together) | Point the ray at the wall switch and click |
| Store | Double glass shop door; two sliding fridge doors (mutually exclusive — the half you click opens) | Point the ray at a door leaf and click |
| Store | Checkout (settles all backpack items at once) | Point the ray at the cash register and press `G` / click |
| Store | Mech ornament and Deadpool figure: pick up to inspect, free rotation (cannot go in the backpack) | `G` or click; hold right mouse button and drag or use the arrow keys to rotate |
| Café | Order: pick one of three drinks (Americano ¥18 / Latte ¥22 / Cappuccino ¥24) on the order screen → confirm → pay (wallet ¥100) → collect the cup | Point the ray and click |
| Café | Sit on a chair; taste the coffee once seated | Click the chair; press `Space` after sitting down |
| Café | Automatic glass door: opens when you approach, closes when you walk away | — |
| Gallery | Name plate appears on hover | Aim at the painting |
| Gallery | Take / put back a painting | `G` (toggle) or trigger |
| Gallery | Inspect the current painting / put it down | `T` |
| Gallery | Put a painting in the backpack | `F` |
| Gallery | Backpack panel: `I` opens / closes; `1`–`9` / `0` select items; `←` / `→` previous / next painting; `Q` / `E` previous / next page; `Enter` returns it to its original wall; `Esc` closes | See left |
| Gallery | Garden swing door | Look at the door and press `E`, or point the ray at the door leaf and click |

## Notes

- **Keys do nothing:** click once inside the Game view to give keyboard focus back to the game window.
- **Packages reported missing on first open:** stay online — Package Manager downloads the dependencies from `manifest.json`.
- **Scene list:** `ProjectSettings/EditorBuildSettings.asset` already lists `Assets/Store/Scenes/Store.unity` and `Assets/Gallery/Scenes/SampleScene.unity` in that order.
- **Viewing the gallery directly:** open `Assets/Gallery/Scenes/SampleScene.unity` on its own and press Play.
- **Gallery artworks:** collection textures of the gallery model plus classical-painting images, coursework use only.

## Source models and rebuilding (optional)

The Unity project already contains every asset needed to run; there is no need to re-run Blender.

- `Source_Models_and_Scripts/01_Blender/` — `Store.blend`, `Store_Blockout_v01/v02.blend`, `Cafe.blend`, `Mech.blend` (Blender 5.2.1 LTS); `_backup/` keeps earlier copies of `Store.blend`.
- `Source_Models_and_Scripts/02_Export/` — the FBX files imported into Unity (`SM_Store_WithProducts.fbx`, `SM_Street.fbx`, `SM_EnvProps.fbx`, `SM_FrontProps.fbx`, `SM_Counter_WithExtras.fbx`, `SM_Mech.fbx`, the five `Cafe/` sets, `Deadpool/Deadpool_Prop.fbx`) and `blockout_manifest.csv`.
- `Source_Models_and_Scripts/03_Textures/` — floor, wall and ceiling textures plus `labels_atlas_16/24.png`.
- `Source_Models_and_Scripts/05_Scripts/` — Python scripts for modelling, export and rendering (`build_*.py`, `cafe_refine*.py`, etc.), 2 PowerShell label scripts and build logs.
- `Reference_Store_Modeling_Notes.md` — notes on the convenience-store modelling and export pipeline.

> The Deadpool working file `Deadpool_Prop.blend` (about 128 MB) exceeds GitHub's 100 MB single-file limit and is not in this repository; the exported `Deadpool_Prop.fbx` is included in both the Unity project and `02_Export/Deadpool/`.
