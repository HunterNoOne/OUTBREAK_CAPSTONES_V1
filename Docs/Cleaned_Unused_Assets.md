# Unused Assets Cleanup Report (BFS Tree-Shaking)

## Summary

| Metric | Value |
| :--- | ---: |
| `Assets/` Size Before | 1155.23 MB |
| `Assets/` Size After | 788.08 MB |
| Total Moved to `_UnusedBackup/Assets/` (incl. `.meta`) | 367.13 MB |
| Unreachable Asset Files Moved | 765 |
| Empty Directories Cleaned (with `.meta` backed up) | 72 |
| Broken GUID References Remaining | 0 |
| Missing `.meta` Files in `Assets/` | 0 |
| Orphaned `.meta` Files in `Assets/` | 0 |

## Active Roots Protected
- Build scenes in `ProjectSettings/EditorBuildSettings.asset`: `Trieu_Login_V2.unity`, `Trieu_Lobby_V3.unity`, `Map_bio_1_V4.unity`, `Map_Forest.unity`
- All `ProjectSettings/*.asset` references
- All `**/Resources/**` folders, `Assets/Settings/**`, `Assets/HDRPDefaultResources/**`, `Assets/Photon/**`, `Assets/Firebase/**`, `Assets/Plugins/**`, `Assets/Fonts/**`, `Assets/StreamingAssets/**`, `Assets/Script/**`, `Assets/Scripts/**`, `Assets/Editor/**`
- All scripts, shaders, assemblies, configs (`.cs`, `.shader`, `.shadergraph`, `.dll`, `.asmdef`, `.json`, `.xml`, etc.) and sibling textures/materials of live 3D models

## Breakdown by Asset Category

| Category | Files Moved | Size (MB) |
| :--- | ---: | ---: |
| Textures | 242 | 170.96 |
| 3D Models | 76 | 131.54 |
| Scenes | 46 | 39.39 |
| Audio | 28 | 11.26 |
| Animations & Controllers | 20 | 8.03 |
| Prefabs | 129 | 2.79 |
| Materials | 202 | 1.62 |
| Fonts & Other Media | 1 | 0.42 |
| Unity Assets & Terrain | 18 | 0.11 |
| Other (.rtf) | 1 | 0.05 |
| Other (.html) | 1 | 0.04 |
| Other (no-ext) | 1 | 0.01 |

## Top 50 Largest Moved Assets

| # | Size (MB) | Relative Path |
| ---: | ---: | :--- |
| 1 | 66.03 | `Assets/Prefab/E-Box/E-Box.glb` |
| 2 | 22.72 | `Assets/Prefab/MAY/cau-tao-may-phat-ien-xoay-chieu-ba-pha/source/three-phase+generator+3d+model.glb` |
| 3 | 9.30 | `Assets/Scenes/Khoa/Map_bio_1_V2.unity` |
| 4 | 8.94 | `Assets/Scenes/Trieu/Map_bio_1.unity` |
| 5 | 8.18 | `Assets/Scenes/Khoa/Map_bio_1_V3 1.unity` |
| 6 | 8.18 | `Assets/Scenes/Khoa/Map_bio_1_V3.unity` |
| 7 | 6.78 | `Assets/Laboratory/LabKit/Lab kit.glb` |
| 8 | 6.28 | `Assets/Audio/Login_Soundtrack.mp3` |
| 9 | 5.61 | `Assets/Polytope Studio/Lowpoly_Environments/Sources/Textures/PT_Ground_Grass_Green_01.png` |
| 10 | 4.83 | `Assets/Laboratory/LabKit/steel_rough.001_Color Bake_5.png` |
| 11 | 3.85 | `Assets/Prefab/Door/Parts/New Folder/texture_pbr_20250901_roughness 2.png` |
| 12 | 3.83 | `Assets/Prefab/Door/Parts/New Folder/texture_pbr_20250901_metallic 1.png` |
| 13 | 3.47 | `Assets/Prefab/Door/Parts/New Folder/texture_pbr_20250901_roughness 1.png` |
| 14 | 3.37 | `Assets/Prefab/Door/Parts/New Folder/texture_pbr_20250901_metallic 2.png` |
| 15 | 3.35 | `Assets/Prefabs/Material/texture_pbr_20250901.png` |
| 16 | 3.21 | `Assets/Prefabs/Material/texture_pbr_20250901_normal.png` |
| 17 | 3.18 | `Assets/Prefabs/Material/texture_pbr_20250901_roughness.png` |
| 18 | 3.02 | `Assets/Prefab/Door/Parts/New Folder/texture_pbr_20250901_metallic.png` |
| 19 | 2.79 | `Assets/Prefabs/Material/texture_pbr_20250901_metallic.png` |
| 20 | 2.75 | `Assets/Material/JPEG/Stylized_StarTiles_01/Stylized_StarTiles_01_MaskMap.png` |
| 21 | 2.73 | `Assets/Prefab/Door/Parts/New Folder/texture_pbr_20250901_roughness.png` |
| 22 | 2.68 | `Assets/Material/JPEG/Stylized_Rounded_Bricks_03/Stylized_Rounded_Bricks_03_MaskMap.png` |
| 23 | 2.67 | `Assets/Laboratory/test-tube-mutations/textures/Rack_Normal_OpenGl.png` |
| 24 | 2.67 | `Assets/Material/JPEG/Stylized_Rounded_Bricks_01/Stylized_Rounded_Bricks_01_MaskMap.png` |
| 25 | 2.66 | `Assets/Material/JPEG/Stylized_Rounded_Bricks_02/Stylized_Rounded_Bricks_02_MaskMap.png` |
| 26 | 2.66 | `Assets/Laboratory/Clipboard/FormulaClipboard_02.png` |
| 27 | 2.66 | `Assets/Laboratory/Clipboard/FormulaClipboard_01.png` |
| 28 | 2.65 | `Assets/Laboratory/Clipboard/FormulaClipboard_03.png` |
| 29 | 2.62 | `Assets/Laboratory/Clipboard/0_Tablet_L_ALBEDO_empty.png` |
| 30 | 2.61 | `Assets/Material/JPEG/Stylized_RandomTiles_01/Stylized_RandomTiles_01_MaskMap.png` |
| 31 | 2.38 | `Assets/Laboratory/LabKit/rubber_04_Normal Bake_8.png` |
| 32 | 2.34 | `Assets/Material/JPEG/Stylized_StoneTiles_02/Stylized_StoneTiles_02_MaskMap.png` |
| 33 | 2.20 | `Assets/Prefab/MAY/cau-tao-may-phat-ien-xoay-chieu-ba-pha/textures/tripo_image_8f4f6835-5ff3-4e39-9226-078d720393fc_0_1.jpeg` |
| 34 | 2.17 | `Assets/Materials/plastered_wall/plastered_wall_nor_gl_1k.exr` |
| 35 | 2.12 | `Assets/Material/JPEG/Stylized_StoneTiles_01/Stylized_StoneTiles_01_MaskMap.png` |
| 36 | 2.10 | `Assets/UI/Infected V2/textures/Roughness.png` |
| 37 | 2.10 | `Assets/Laboratory/LabKit/rubber_04_Color Bake_9.png` |
| 38 | 2.05 | `Assets/Laboratory/Clipboard/Tablet_L_Roughtness.png` |
| 39 | 1.95 | `Assets/Prefabs/item/battery-fallout/textures/Battery_Battery_Roughness.png` |
| 40 | 1.85 | `Assets/Materials/plastered_wall/plastered_wall_disp_1k.png` |
| 41 | 1.80 | `Assets/Audio/Heroes Theme.mp3` |
| 42 | 1.72 | `Assets/Laboratory/Survivor_DieuChe/display-terminal/textures/Display tesxtured from 3d coat_diffuse_1.png` |
| 43 | 1.68 | `Assets/Laboratory/test-tube-mutations/textures/Rack_Rough.png` |
| 44 | 1.64 | `Assets/Polytope Studio/Lowpoly_Environments/Sources/Textures/PT_Ground_Generic_03.png` |
| 45 | 1.55 | `Assets/Prefabs/MAP/Model/fancy_picture_frame_02_1k.fbx` |
| 46 | 1.52 | `Assets/Laboratory/LabShelfCart/Utility_cart/T_Utility_cart_metal_R.png` |
| 47 | 1.52 | `Assets/Laboratory/test-tube-mutations/textures/Phial_Roughness.png` |
| 48 | 1.49 | `Assets/Prefabs/MAP/textures/plastic_crate_03_nor_gl_1k.exr` |
| 49 | 1.47 | `Assets/Prefab/Character/Sur/Player V2/Amin/Picking Up.anim` |
| 50 | 1.45 | `Assets/Scenes/Khoa/Khoa_Lobby_V2.unity` |
