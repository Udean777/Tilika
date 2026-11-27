---
name: tilika-app-workflow
description: >-
  End-to-end development, scene/prefab generation, and Android APK build workflow
  for the Tilika AR laptop component recognition project. Use when adding or updating
  3D laptop models, editing AR/UI/Interaction scripts, regenerating scenes via
  TilikaProjectBuilder, or building/testing the Android APK.
---

# Tilika App Development Workflow

Quick-reference file map and execution runbook for the Tilika AR Unity project.
All paths are relative to the repository root (`/Users/sajudinmaruf/Documents/My Projects/Tilika`).

## 1. Direct File Map (No Repo Search Needed)

| Area | Exact Path |
| :--- | :--- |
| **Raw 3D Models (Blender 5.3.0)** | `Assets_Raw/*.blend` (e.g., `Assets_Raw/MacBookAir_M4_13.blend`) |
| **Exported FBX Models** | `Tilika/Assets/_Project/Models/*.fbx` |
| **Materials** | `Tilika/Assets/_Project/Materials/` (`Mat_ComponentHighlight.mat`, `Mat_ARPlane.mat`, model subfolders) |
| **Laptop Prefabs** | `Tilika/Assets/_Project/Prefabs/Laptops/*.prefab` |
| **AR Plane Prefab** | `Tilika/Assets/_Project/Prefabs/UI/ARPlaneVisualizer.prefab` |
| **Component JSON Data** | `Tilika/Assets/_Project/Resources/Data/laptop_components.json` |
| **ScriptableObjects & Mitra Lib** | `Tilika/Assets/_Project/ScriptableObjects/` (`LaptopCatalogSO.asset`, `MitraReferenceLibrary.asset`) |
| **C# Scripts — Core** | `Tilika/Assets/_Project/Scripts/Core/` (`AppSceneManager.cs`, `SelectedLaptopContext.cs`) |
| **C# Scripts — Data** | `Tilika/Assets/_Project/Scripts/Data/` (`ComponentModels.cs`, `ComponentRepository.cs`, `LaptopCatalogSO.cs`) |
| **C# Scripts — AR** | `Tilika/Assets/_Project/Scripts/AR/` (`PlanePlacementController.cs`, `ObjectTransformGesture.cs`, `MitraScanController.cs`) |
| **C# Scripts — Interaction** | `Tilika/Assets/_Project/Scripts/Interaction/` (`InteractableComponent.cs`, `ExplodedViewController.cs`, `ComponentRaycaster.cs`) |
| **C# Scripts — UI** | `Tilika/Assets/_Project/Scripts/UI/` (`MainMenuController.cs`, `LaptopCatalogUI.cs`, `ARHudController.cs`, `ComponentInfoModal.cs`) |
| **Editor Scene/Asset Builder** | `Tilika/Assets/_Project/Scripts/Editor/TilikaProjectBuilder.cs` |
| **Unity Scenes (Build Order 0..2)** | `Tilika/Assets/_Project/Scenes/01_MainMenu.unity`, `02_AR_Markerless.unity`, `03_AR_ScanMitra.unity` |
| **Android APK Output** | `Tilika/Builds/Tilika_AR_Test.apk` (gitignored) |
| **Project Docs** | `docs/PRD.md`, `docs/ARCHITECTURE.md`, `docs/COMPONENT_DATA_SPEC.md` |

## 2. End-to-End Execution Flow

### Step A — 3D Laptop Asset (Blender 5.3.0 → Unity FBX)
1. Author or edit the model in Blender via `blender` MCP (`execute_blender_code`, verify visually with `look`).
2. Enforce `AGENTS.md` 3D contract:
   - Scale: `1 Blender unit = 1 meter` (realistic laptop width ~0.30–0.36 m).
   - Orientation: `-Y` forward in Blender (`+Z` Unity), `+Z` up in Blender (`+Y` Unity); Apply Transform (Rotation & Scale).
   - Naming: `Case_Top`, `Case_Bottom`, and the 8 interactive meshes `Part_Processor`, `Part_RAM`, `Part_Storage`, `Part_Battery`, `Part_Mainboard`, `Part_Cooling`, `Part_LCD`, `Part_KeyboardIO`.
3. Remove default camera/lights, save `.blend` to `Assets_Raw/`, and export `.fbx` to `Tilika/Assets/_Project/Models/`.

### Step B — Data & Catalog Updates
1. Update component metadata in `Tilika/Assets/_Project/Resources/Data/laptop_components.json` (never hardcode text in C#).
2. If adding a new laptop or mitra target, register it in `TilikaProjectBuilder.cs` (`LaptopCatalogSO.asset` / `MitraReferenceLibrary.asset`).

### Step C — C# Edits & Automated Scene/Prefab Wiring
1. Edit modular scripts in `Tilika/Assets/_Project/Scripts/{Core,Data,AR,Interaction,UI,Editor}/`.
2. In Unity (via `unityMCP`):
   - Call `refresh_unity` to compile scripts.
   - Run `Tilika.Editor.TilikaProjectBuilder.BuildAll()` via `execute_code` (or Unity menu `Tilika/Build All Assets & Scenes`) whenever prefabs, catalog, or scenes need regeneration.
   - Run `Tilika.Editor.TilikaProjectBuilder.ValidateJsonData()` (already called by `BuildAll()`) to verify all 8 components pass validation.

### Step D — Compile Check & Android APK Build
1. Check `read_console` via `unityMCP` for 0 compile errors (ignore harmless `[NoSubscription]` logs from `generators.ai.unity.com`).
2. Build Android APK to `Tilika/Builds/Tilika_AR_Test.apk` (`API 24+`, `IL2CPP`, `ARM64`, package `com.tilika.arlaptop`).
3. If an Android device is connected, deploy/verify via `adb install -r Tilika/Builds/Tilika_AR_Test.apk`.

## 3. Critical Project Gotchas (Verified)
- **New Input System (`activeInputHandler: 1`):** Do NOT use legacy `UnityEngine.Input` or `EventSystem.current.IsPointerOverGameObject(touchId)`. Always use `UnityEngine.InputSystem.EnhancedTouch.Touch`, `Mouse.current`, and `EventSystem.current.RaycastAll(...)`.
- **Android ARCore `TrackedPoseDriver`:** Must explicitly bind `<HandheldARInputDevice>/devicePosition`, `deviceRotation`, and `trackingState` (plus `<XRHMD>`), otherwise AR camera tracking freezes on Android devices.
- **`unityMCP` `execute_code`:** Executes inside a method body — do NOT write top-level `using` statements, and qualify `UnityEngine.Object` vs `object`.
