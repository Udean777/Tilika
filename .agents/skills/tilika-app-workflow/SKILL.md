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
| **Component JSON Data** | `Tilika/Assets/_Project/Resources/Data/laptop_components.json` (fallback) & `Models/<laptopId>.json` (per-model) |
| **ScriptableObjects & Mitra Lib** | `Tilika/Assets/_Project/ScriptableObjects/` (`LaptopCatalogSO.asset`, `MitraReferenceLibrary.asset`) |
| **C# Scripts — Core** | `Tilika/Assets/_Project/Scripts/Core/` (`AppSceneManager.cs`, `SelectedLaptopContext.cs`) |
| **C# Scripts — Data** | `Tilika/Assets/_Project/Scripts/Data/` (`ComponentModels.cs`, `ComponentRepository.cs`, `LaptopCatalogSO.cs`) |
| **C# Scripts — AR** | `Tilika/Assets/_Project/Scripts/AR/` (`PlanePlacementController.cs`, `ObjectTransformGesture.cs`, `MitraScanController.cs`) |
| **C# Scripts — Interaction** | `Tilika/Assets/_Project/Scripts/Interaction/` (`InteractableComponent.cs`, `ExplodedViewController.cs`, `ComponentRaycaster.cs`) |
| **C# Scripts — UI** | `Tilika/Assets/_Project/Scripts/UI/` (`MainMenuController.cs`, `LaptopCatalogUI.cs`, `ARHudController.cs`, `ComponentInfoModal.cs`) |
| **Editor Scene/Asset Builder** | `Tilika/Assets/_Project/Scripts/Editor/TilikaProjectBuilder.cs` |
| **Unity Scenes (Build Order 0..2)** | `Tilika/Assets/_Project/Scenes/01_MainMenu.unity`, `02_AR_Markerless.unity`, `03_AR_ScanMitra.unity` |
| **Android APK Output** | `Tilika/Builds/Tilika_AR_Test.apk` (gitignored) |
| **Project Docs** | `docs/PRD.md`, `docs/ARCHITECTURE.md`, `docs/COMPONENT_DATA_SPEC.md`, `docs/LAPTOP_CATALOG_ROADMAP.md` |

## 2. End-to-End Execution Flow

### Step A — 3D Laptop Asset (Blender 5.3.0 → Unity FBX)
1. **Research Hardware First:** Check official specs & teardown (iFixit/Notebookcheck/LaptopMedia) for exact dimensions, corner radii, port order, cooling variant (fanless vs single-fan vs dual-fan), RAM (soldered vs SO-DIMM), and storage (soldered NAND vs M.2 2280).
2. **Build via Blender CLI (Preferred for Complex Meshes):** If `blender` MCP socket drops on large scripts, write a scratch Python script and run `/Applications/Blender.app/Contents/MacOS/Blender --background --python <script.py>`.
3. **Enforce `AGENTS.md` 3D Contract & Geometry Standards:**
   - Scale `1 unit = 1 meter`, `-Y` forward (`+Z` Unity), `+Z` up (`+Y` Unity), Apply Transform (`scale=1`, `rot=0`).
   - Use true rounded slabs (`XY`/`XZ`) for body/lid corners, open-intake hollow rings for blower fans (so blades are visible), and zero overlap between battery/BMS/mainboard/cooling/cases.
   - Exact 10 meshes: `Case_Top`, `Case_Bottom`, `Part_Processor`, `Part_RAM`, `Part_Storage`, `Part_Battery`, `Part_Mainboard`, `Part_Cooling`, `Part_LCD`, `Part_KeyboardIO`.
4. **Save & Visual Audit:** Remove all cameras/lights before saving `.blend` (`Assets_Raw/`) and exporting `.fbx` (`Tilika/Assets/_Project/Models/`). Then render in-memory EEVEE previews (**front 3/4**, **top-down internal** with top/keyboard/LCD hidden, and **exploded**) and inspect them before moving to Unity.

### Step B — Per-Model Data & Catalog Registration
1. Create a dedicated per-model JSON file at `Tilika/Assets/_Project/Resources/Data/Models/<laptop_id>.json` (matching `ComponentModels.cs` & `docs/COMPONENT_DATA_SPEC.md`: 8 components, ≥3 maintenance, ≥3 damageSymptoms, ≥2 verified official/YouTube references tailored to that exact laptop's hardware).
2. Register the new laptop entry in `TilikaProjectBuilder.cs` (`RegisteredLaptops`) and update `docs/LAPTOP_CATALOG_ROADMAP.md`.

### Step C — C# Edits, Prefab Parity & Automated Scene Wiring
1. Edit modular scripts in `Tilika/Assets/_Project/Scripts/{Core,Data,AR,Interaction,UI,Editor}/`.
2. In Unity (via `unityMCP`):
   - Call `refresh_unity` (`compile: "request"`, `mode: "force"`) to import the new `.fbx` and compile scripts.
   - Run `Tilika.Editor.TilikaProjectBuilder.BuildAll()` via `execute_code` (handles `ExtractModelMaterialsIfNeeded`, prefab creation, `ExplodedViewController`, `10× InteractableComponent`, `7× BoxCollider + 1× MeshCollider`, `LaptopCatalogSO`, 3 scenes, and `ValidateJsonData()` for fallback + every registered model).
   - Verify parity via `execute_code` against `MacBookAir_M4_13.prefab`: `BoxColliders == 7`, `MeshColliders == 1`, `InteractableComponents == 10` (`8` selectable), `nullMats == 0`, `ExtractedMats > 0`, and `dedicated=True` for all models.

### Step D — Compile Check & Android APK Build
1. Check `read_console` via `unityMCP` for 0 compile errors (ignore harmless `[NoSubscription]` logs from `generators.ai.unity.com`).
2. Build Android APK to `Tilika/Builds/Tilika_AR_Test.apk` (`API 24+`, `IL2CPP`, `ARM64`, package `com.tilika.arlaptop`).
3. Deploy/verify via Unity's bundled `adb` (`/Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb`). On MediaTek/Infinix devices showing only MTP (`0x2008`), toggle MTP/PTP or use Wireless Debugging (`adb pair` / `adb connect`).

## 3. Critical Project Gotchas (Verified)
- **New Input System (`activeInputHandler: 1`):** Do NOT use legacy `UnityEngine.Input` or `EventSystem.current.IsPointerOverGameObject(touchId)`. Always use `UnityEngine.InputSystem.EnhancedTouch.Touch`, `Mouse.current`, and `EventSystem.current.RaycastAll(...)`.
- **Android ARCore `TrackedPoseDriver`:** Must explicitly bind `<HandheldARInputDevice>/devicePosition`, `deviceRotation`, and `trackingState` (plus `<XRHMD>`), otherwise AR camera tracking freezes on Android devices.
- **Catalog ScrollRect (`01_MainMenu.unity`):** `CatalogPanel` & `CardContainer` must keep `childControlHeight = true` (`childForceExpandHeight = false`) with `RectMask2D` on `CatalogScrollView`, and `LaptopCatalogUI` rebuilds cards in `OnEnable()` + `ForceRebuildLayoutImmediate`; otherwise new laptop cards clip invisibly.
- **`unityMCP` `execute_code`:** Executes inside a method body — do NOT write top-level `using` statements, and qualify `UnityEngine.Object` vs `object`.
