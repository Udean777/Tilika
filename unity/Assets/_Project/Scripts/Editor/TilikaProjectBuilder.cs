using System.Collections.Generic;
using System.IO;
using Tilika.AR;
using Tilika.Data;
using Tilika.Interaction;
using Tilika.UI;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Tilika.Editor
{
    /// <summary>
    /// Automates Prefab wiring, ScriptableObject setup, AR Plane/Reference assets, and 3 Scene builds.
    /// </summary>
    public static partial class TilikaProjectBuilder
    {
        private const string HighlightMatPath = "Assets/_Project/Materials/Mat_ComponentHighlight.mat";
        private const string CatalogPath = "Assets/_Project/ScriptableObjects/LaptopCatalogSO.asset";
        private const string MitraLibPath = "Assets/_Project/ScriptableObjects/MitraReferenceLibrary.asset";
        private const string MitraTexPath = "Assets/_Project/ScriptableObjects/MitraTargetPlaceholder.png";
        private const string PlanePrefabPath = "Assets/_Project/Prefabs/UI/ARPlaneVisualizer.prefab";
        private const string PlaneMatPath = "Assets/_Project/Materials/Mat_ARPlane.mat";

        private readonly struct LaptopBuildSpec
        {
            public readonly string Id;
            public readonly string AssetName;
            public readonly string DisplayName;
            public readonly string Subtitle;
            public readonly string SpecsSummary;
            public readonly string CategoryFilter;
            public readonly string BadgeLabel;

            public string ModelPath => $"Assets/_Project/Models/{AssetName}.fbx";
            public string PrefabPath => $"Assets/_Project/Prefabs/Laptops/{AssetName}.prefab";

            public LaptopBuildSpec(
                string id,
                string assetName,
                string displayName,
                string subtitle,
                string specsSummary,
                string categoryFilter,
                string badgeLabel)
            {
                Id = id;
                AssetName = assetName;
                DisplayName = displayName;
                Subtitle = subtitle;
                SpecsSummary = specsSummary;
                CategoryFilter = categoryFilter;
                BadgeLabel = badgeLabel;
            }
        }

        private static readonly LaptopBuildSpec[] RegisteredLaptops =
        {
            new LaptopBuildSpec(
                "macbook_air_m4_13",
                "MacBookAir_M4_13",
                "MacBook Air M4 13\"",
                "Apple M4 • 16GB • 512GB SSD",
                "Pendingin pasif fanless, baterai 53,8 Wh, layar 13,6\" Liquid Retina.",
                "ultrabook",
                "Ultrabook"
            ),
            new LaptopBuildSpec(
                "macbook_pro_m4_14",
                "MacBookPro_M4_14",
                "MacBook Pro M4 14\"",
                "Apple M4 • 16GB • 512GB SSD",
                "Pendingin aktif single-fan, baterai 72,4 Wh, layar 14,2\" XDR.",
                "ultrabook",
                "Pro Kreator"
            ),
            new LaptopBuildSpec(
                "asus_vivobook_14",
                "AsusVivobook_14",
                "ASUS Vivobook 14",
                "Core i5 / Ryzen 5 • SO-DIMM • 512GB NVMe",
                "Single-fan heatpipe, baterai 42 Wh 3-cell, layar 14\" FHD NanoEdge.",
                "bisnis",
                "Pelajar"
            ),
            new LaptopBuildSpec(
                "asus_tuf_a15",
                "AsusTUF_A15",
                "ASUS TUF A15",
                "Ryzen + RTX • Dual DDR5 • Dual M.2",
                "Dual Arc Flow Fan (5 heatpipe), baterai 90 Wh, layar 15,6\" 144Hz.",
                "gaming",
                "Gaming"
            ),
            new LaptopBuildSpec(
                "lenovo_ideapad_slim3",
                "LenovoIdeaPad_Slim3",
                "Lenovo IdeaPad Slim 3",
                "LPDDR5 Onboard • 512GB M.2 2242",
                "Single-fan heatpipe, baterai 47 Wh 3-cell, layar 14\" FHD shutter.",
                "bisnis",
                "Harian"
            ),
            new LaptopBuildSpec(
                "lenovo_thinkpad_t14",
                "LenovoThinkPad_T14",
                "Lenovo ThinkPad T14",
                "vPro / PRO • Onboard + SO-DIMM • 512GB",
                "Kipas samping/belakang, baterai 52,5 Wh, layar 14\" 16:10 + TrackPoint.",
                "bisnis",
                "Bisnis"
            ),
            new LaptopBuildSpec(
                "acer_aspire_lite14",
                "AcerAspire_Lite14",
                "Acer Aspire Lite 14",
                "Upgradable SO-DIMM • 512GB M.2 2280",
                "Single-fan heatpipe, baterai 58 Wh 3-cell, layar 14\" 16:10 WUXGA.",
                "ultrabook",
                "Ringkas"
            ),
            new LaptopBuildSpec(
                "acer_nitro_v15",
                "AcerNitro_V15",
                "Acer Nitro V15",
                "Core H + RTX • Dual DDR5 • Dual M.2",
                "Dual-fan 3-heatpipe, baterai 57 Wh 4-cell, layar 15,6\" 144Hz.",
                "gaming",
                "Gaming"
            )
        };

        private static readonly Color BgDark = NeoThemeManager.GetColor(NeoColorRole.CanvasBg);
        private static readonly Color CardDark = NeoThemeManager.GetColor(NeoColorRole.SurfaceCard);
        private static readonly Color AccentBlue = NeoThemeManager.PopBlue;
        private static readonly Color AccentSlate = NeoThemeManager.PopPurple;
        private static readonly Color DangerRed = NeoThemeManager.PopRed;
        private static readonly Color TextPrimary = NeoThemeManager.GetColor(NeoColorRole.InkText);
        private static readonly Color TextMuted = NeoThemeManager.GetColor(NeoColorRole.MutedText);

        [MenuItem("Tilika/Build All Assets & Scenes")]
        public static void BuildAllFromMenu()
        {
            BuildAll();
        }

        public static string BuildAll()
        {
            EnsureFolders();
            TilikaUITheme.EnsureSprites();
            WireAllLaptopPrefabs();
            CreateOrUpdateCatalog();
            CreateOrUpdateARPlanePrefab();
            CreateOrUpdateMitraReferenceLibrary();
            AssetDatabase.SaveAssets();

            BuildScenes();

            ConfigureBuildScenes();
            ConfigureAndroidAppExperience();
            string validation = ValidateJsonData();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string report = "Tilika BuildAll completed.\n" + validation;
            Debug.Log(report);
            return report;
        }

        /// <summary>Rebuilds the three scenes using the current project assets.</summary>
        [MenuItem("Tilika/Rebuild Scenes")]
        public static void RebuildScenes()
        {
            LaptopCatalogSO catalog = AssetDatabase.LoadAssetAtPath<LaptopCatalogSO>(CatalogPath);
            GameObject planePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlanePrefabPath);
            XRReferenceImageLibrary mitraLib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(MitraLibPath);
            if (catalog == null || planePrefab == null || mitraLib == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(RegisteredLaptops[0].PrefabPath) == null)
            {
                Debug.LogError("Tilika: aset scene belum lengkap. Jalankan Build All Assets & Scenes.");
                return;
            }

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            TilikaUITheme.EnsureSprites();
            BuildScenes();
        }

        private static void BuildScenes()
        {
            BuildMainMenuScene();
            BuildARMarkerlessScene();
            BuildARScanMitraScene();
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Project/ScriptableObjects",
                "Assets/_Project/Scenes",
                "Assets/_Project/Prefabs/Laptops",
                "Assets/_Project/Prefabs/UI",
                "Assets/_Project/Materials"
            };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
                    string name = Path.GetFileName(folder);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        private static void WireAllLaptopPrefabs()
        {
            foreach (LaptopBuildSpec laptop in RegisteredLaptops)
            {
                EnsureAndWireLaptopPrefab(laptop);
            }
        }

        private static void ExtractModelMaterialsIfNeeded(LaptopBuildSpec laptop)
        {
            string matFolder = $"Assets/_Project/Materials/{laptop.AssetName}";
            if (!AssetDatabase.IsValidFolder(matFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Materials", laptop.AssetName);
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(laptop.ModelPath);
            bool extractedAny = false;
            foreach (Object sub in subAssets)
            {
                if (sub is Material && AssetDatabase.IsSubAsset(sub))
                {
                    string targetPath = $"{matFolder}/{sub.name}.mat";
                    if (!File.Exists(targetPath))
                    {
                        string err = AssetDatabase.ExtractAsset(sub, targetPath);
                        if (string.IsNullOrEmpty(err))
                        {
                            extractedAny = true;
                        }
                    }
                }
            }

            if (extractedAny)
            {
                AssetDatabase.WriteImportSettingsIfDirty(laptop.ModelPath);
                AssetDatabase.ImportAsset(laptop.ModelPath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void EnsureAndWireLaptopPrefab(LaptopBuildSpec laptop)
        {
            ExtractModelMaterialsIfNeeded(laptop);

            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(laptop.PrefabPath);
            if (existingPrefab == null)
            {
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(laptop.ModelPath);
                if (fbxAsset == null)
                {
                    Debug.LogError("[TilikaProjectBuilder] FBX model not found at " + laptop.ModelPath);
                    return;
                }

                GameObject instance = PrefabUtility.InstantiatePrefab(fbxAsset) as GameObject;
                if (instance == null)
                {
                    Debug.LogError("[TilikaProjectBuilder] Failed to instantiate FBX at " + laptop.ModelPath);
                    return;
                }

                instance.name = laptop.AssetName;
                PrefabUtility.SaveAsPrefabAsset(instance, laptop.PrefabPath);
                Object.DestroyImmediate(instance);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(laptop.PrefabPath);
            if (root == null)
            {
                Debug.LogError("[TilikaProjectBuilder] Prefab not found at " + laptop.PrefabPath);
                return;
            }

            if (root.GetComponent<ExplodedViewController>() == null)
            {
                root.AddComponent<ExplodedViewController>();
            }

            // Tuned exploded offsets (meters, Unity Y-up, +Z front)
            var config = new Dictionary<string, (string id, bool selectable, Vector3 offset)>
            {
                { "Case_Bottom",     ("",           false, new Vector3(0f, -0.035f,  0f)) },
                { "Part_Battery",    ("Battery",    true,  new Vector3(0f,  0.020f,  0.050f)) },
                { "Part_Mainboard",  ("Mainboard",  true,  new Vector3(0f,  0.030f, -0.020f)) },
                { "Part_Processor",  ("Processor",  true,  new Vector3(0f,  0.075f, -0.020f)) },
                { "Part_RAM",        ("RAM",        true,  new Vector3(-0.030f, 0.075f, -0.020f)) },
                { "Part_Storage",    ("Storage",    true,  new Vector3(-0.040f, 0.065f, -0.020f)) },
                { "Part_Cooling",    ("Cooling",    true,  new Vector3(0f,  0.110f, -0.020f)) },
                { "Case_Top",        ("",           false, new Vector3(0f,  0.145f,  0f)) },
                { "Part_KeyboardIO", ("KeyboardIO", true,  new Vector3(0f,  0.175f,  0f)) },
                { "Part_LCD",        ("LCD",        true,  new Vector3(0f,  0.200f, -0.060f)) },
            };

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (config.TryGetValue(t.name, out var spec))
                {
                    if (spec.selectable && t.GetComponent<Collider>() == null)
                    {
                        if (t.name == "Part_LCD")
                        {
                            t.gameObject.AddComponent<MeshCollider>();
                        }
                        else
                        {
                            t.gameObject.AddComponent<BoxCollider>();
                        }
                    }

                    InteractableComponent ic = t.GetComponent<InteractableComponent>();
                    if (ic == null) ic = t.gameObject.AddComponent<InteractableComponent>();
                    ic.Configure(spec.id, spec.selectable, spec.offset);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, laptop.PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static LaptopCatalogSO CreateOrUpdateCatalog()
        {
            LaptopCatalogSO catalog = AssetDatabase.LoadAssetAtPath<LaptopCatalogSO>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LaptopCatalogSO>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty listProp = so.FindProperty("_laptops");
            listProp.ClearArray();

            for (int i = 0; i < RegisteredLaptops.Length; i++)
            {
                LaptopBuildSpec spec = RegisteredLaptops[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                listProp.InsertArrayElementAtIndex(i);
                SerializedProperty entry = listProp.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("id").stringValue = spec.Id;
                entry.FindPropertyRelative("displayName").stringValue = spec.DisplayName;
                entry.FindPropertyRelative("subtitle").stringValue = spec.Subtitle;
                entry.FindPropertyRelative("specsSummary").stringValue = spec.SpecsSummary;
                entry.FindPropertyRelative("categoryFilter").stringValue = spec.CategoryFilter;
                entry.FindPropertyRelative("badgeLabel").stringValue = spec.BadgeLabel;
                entry.FindPropertyRelative("laptopPrefab").objectReferenceValue = prefab;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GameObject CreateOrUpdateARPlanePrefab()
        {
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PlaneMatPath);
            if (mat == null && urpUnlit != null)
            {
                mat = new Material(urpUnlit);
                AssetDatabase.CreateAsset(mat, PlaneMatPath);
            }
            if (mat != null && urpUnlit != null)
            {
                mat.shader = urpUnlit;
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetColor("_BaseColor", new Color(0.15f, 0.78f, 1.0f, 0.42f));
                EditorUtility.SetDirty(mat);
            }

            GameObject go = new GameObject("ARPlaneVisualizer");
            go.AddComponent<ARPlane>();
            go.AddComponent<ARPlaneMeshVisualizer>();
            go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            go.AddComponent<MeshCollider>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PlanePrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static XRReferenceImageLibrary CreateOrUpdateMitraReferenceLibrary()
        {
            // Generate a high-feature placeholder target image (checker + geometric pattern for ARCore tracking)
            if (!File.Exists(MitraTexPath))
            {
                Texture2D tex = new Texture2D(512, 360, TextureFormat.RGBA32, false);
                for (int y = 0; y < 360; y++)
                {
                    for (int x = 0; x < 512; x++)
                    {
                        bool border = x < 24 || x > 488 || y < 24 || y > 336;
                        bool grid = ((x / 32) + (y / 32)) % 2 == 0;
                        bool diag = ((x + y * 2) % 48) < 10;
                        Color c = border
                            ? new Color(0.10f, 0.14f, 0.22f, 1f)
                            : (grid ? new Color(0.22f, 0.48f, 0.82f, 1f) : new Color(0.92f, 0.94f, 0.97f, 1f));
                        if (diag && !border) c = Color.Lerp(c, new Color(0.08f, 0.12f, 0.20f, 1f), 0.65f);
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(MitraTexPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(MitraTexPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter ti = AssetImporter.GetAtPath(MitraTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.isReadable = true;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }

            Texture2D targetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MitraTexPath);
            XRReferenceImageLibrary lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(MitraLibPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
                AssetDatabase.CreateAsset(lib, MitraLibPath);
            }

            if (lib.count == 0 && targetTex != null)
            {
                lib.Add();
                lib.SetName(0, "MacBookAir_M4_Mitra");
                lib.SetTexture(0, targetTex, false);
                lib.SetSpecifySize(0, true);
                lib.SetSize(0, new Vector2(0.3041f, 0.2150f));
                EditorUtility.SetDirty(lib);
            }

            return lib;
        }

        // Scene 1 (01_MainMenu.unity) is implemented in TilikaProjectBuilder.MenuUI.cs
        // SCENE 2: 02_AR_Markerless.unity
        private static void BuildARMarkerlessScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateDirectionalLight();
            CreateEventSystem();
            CreateARBaseRig(out GameObject xrOriginObj, out Camera arCamera);

            ARPlaneManager planeMgr = xrOriginObj.AddComponent<ARPlaneManager>();
            planeMgr.planePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlanePrefabPath);
            planeMgr.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;

            ARRaycastManager raycastMgr = xrOriginObj.AddComponent<ARRaycastManager>();
            ARAnchorManager anchorMgr = xrOriginObj.AddComponent<ARAnchorManager>();

            GameObject managers = new GameObject("ARManagers");
            PlanePlacementController placementCtrl = managers.AddComponent<PlanePlacementController>();
            SerializedObject pSo = new SerializedObject(placementCtrl);
            pSo.FindProperty("_raycastManager").objectReferenceValue = raycastMgr;
            pSo.FindProperty("_planeManager").objectReferenceValue = planeMgr;
            pSo.FindProperty("_anchorManager").objectReferenceValue = anchorMgr;
            pSo.FindProperty("_fallbackCatalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LaptopCatalogSO>(CatalogPath);
            pSo.FindProperty("_arCamera").objectReferenceValue = arCamera;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            ObjectTransformGesture gestureCtrl = managers.AddComponent<ObjectTransformGesture>();
            SerializedObject gSo = new SerializedObject(gestureCtrl);
            gSo.FindProperty("_arCamera").objectReferenceValue = arCamera;
            gSo.FindProperty("_placementController").objectReferenceValue = placementCtrl;
            gSo.ApplyModifiedPropertiesWithoutUndo();
            ComponentRaycaster raycaster = CreateComponentRaycaster(managers, arCamera);
            ARAvailabilityMonitor availabilityMonitor = managers.AddComponent<ARAvailabilityMonitor>();

            BuildARHudCanvas(placementCtrl, null, gestureCtrl, raycaster, availabilityMonitor, isMitraMode: false);

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/02_AR_Markerless.unity");
        }

        // SCENE 3: 03_AR_ScanMitra.unity
        private static void BuildARScanMitraScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateDirectionalLight();
            CreateEventSystem();
            CreateARBaseRig(out GameObject xrOriginObj, out Camera arCamera);

            ARTrackedImageManager trackedMgr = xrOriginObj.AddComponent<ARTrackedImageManager>();
            trackedMgr.referenceLibrary = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(MitraLibPath);
            trackedMgr.requestedMaxNumberOfMovingImages = 1;

            GameObject managers = new GameObject("ARManagers");
            MitraScanController mitraCtrl = managers.AddComponent<MitraScanController>();
            SerializedObject mSo = new SerializedObject(mitraCtrl);
            mSo.FindProperty("_trackedImageManager").objectReferenceValue = trackedMgr;
            mSo.FindProperty("_mitraLaptopPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(RegisteredLaptops[0].PrefabPath);
            mSo.ApplyModifiedPropertiesWithoutUndo();

            ComponentRaycaster raycaster = CreateComponentRaycaster(managers, arCamera);
            ARAvailabilityMonitor availabilityMonitor = managers.AddComponent<ARAvailabilityMonitor>();
            BuildARHudCanvas(null, mitraCtrl, null, raycaster, availabilityMonitor, isMitraMode: true);

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/03_AR_ScanMitra.unity");
        }

        // Shared ar rig & hud helpers
        private static void CreateARBaseRig(out GameObject xrOriginObj, out Camera arCamera)
        {
            GameObject sessionObj = new GameObject("AR Session");
            sessionObj.AddComponent<ARSession>();
            sessionObj.AddComponent<ARInputManager>();

            xrOriginObj = new GameObject("XR Origin (Mobile AR)");
            XROrigin xrOrigin = xrOriginObj.AddComponent<XROrigin>();

            GameObject camOffset = new GameObject("Camera Offset");
            camOffset.transform.SetParent(xrOriginObj.transform, false);
            xrOrigin.CameraFloorOffsetObject = camOffset;

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(camOffset.transform, false);

            arCamera = camObj.AddComponent<Camera>();
            arCamera.clearFlags = CameraClearFlags.SolidColor;
            arCamera.backgroundColor = Color.black;
            arCamera.nearClipPlane = 0.05f;
            arCamera.farClipPlane = 30f;

            ARCameraManager camMgr = camObj.AddComponent<ARCameraManager>();
            camMgr.autoFocusRequested = true;
            camMgr.requestedLightEstimation = LightEstimation.None;
            camObj.AddComponent<ARCameraBackground>();

            TrackedPoseDriver tpd = camObj.AddComponent<TrackedPoseDriver>();
            InputAction posAction = new InputAction("Position", InputActionType.Value, expectedControlType: "Vector3");
            posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            posAction.AddBinding("<XRHMD>/centerEyePosition");

            InputAction rotAction = new InputAction("Rotation", InputActionType.Value, expectedControlType: "Quaternion");
            rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            rotAction.AddBinding("<XRHMD>/centerEyeRotation");

            InputAction stateAction = new InputAction("TrackingState", InputActionType.Value, expectedControlType: "Integer");
            stateAction.AddBinding("<HandheldARInputDevice>/trackingState");
            stateAction.AddBinding("<XRHMD>/trackingState");

            tpd.positionInput = new InputActionProperty(posAction);
            tpd.rotationInput = new InputActionProperty(rotAction);
            tpd.trackingStateInput = new InputActionProperty(stateAction);

            xrOrigin.Camera = arCamera;
        }

        private static ComponentRaycaster CreateComponentRaycaster(GameObject host, Camera arCamera)
        {
            ComponentRaycaster raycaster = host.AddComponent<ComponentRaycaster>();
            SerializedObject rSo = new SerializedObject(raycaster);
            rSo.FindProperty("_arCamera").objectReferenceValue = arCamera;
            rSo.FindProperty("_highlightMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(HighlightMatPath);
            rSo.ApplyModifiedPropertiesWithoutUndo();
            return raycaster;
        }

        // BuildARHudCanvas, CreateARAvailabilityOverlay, and CreateComponentInfoModal
        // are implemented in TilikaProjectBuilder.ARUI.cs

        // Ui primitive builders
        private static void CreateDirectionalLight()
        {
            GameObject lightGo = new GameObject("Directional Light");
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreateMobileCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static Image CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, FontStyles style, Color color, float preferredHeight, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            LayoutElement le = go.AddComponent<LayoutElement>();
            if (preferredHeight > 0f)
            {
                le.preferredHeight = preferredHeight;
            }

            return tmp;
        }

        private static RectTransform CreateSafeAreaRoot(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(SafeAreaFitter));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            return rt;
        }

        private static Image CreateThemedPanel(Transform parent, string name, NeoColorRole role)
        {
            Image img = CreatePanel(parent, name, NeoThemeManager.GetColor(role));
            img.gameObject.AddComponent<NeoThemeTarget>().Configure(role, true, false, false);
            return img;
        }

        private static TMP_Text CreateThemedLabel(Transform parent, string name, string text, float fontSize, FontStyles style, NeoColorRole role, float preferredHeight, TextAlignmentOptions align)
        {
            TMP_Text tmp = CreateLabel(parent, name, text, fontSize, style, NeoThemeManager.GetColor(role), preferredHeight, align);
            tmp.gameObject.AddComponent<NeoThemeTarget>().Configure(role, true, false, false);
            return tmp;
        }

        private static void AddNeoOutline(GameObject go, float thickness)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = NeoThemeManager.GetBorderColor();
            outline.effectDistance = new Vector2(thickness, -thickness);
            outline.useGraphicAlpha = true;
        }

        private static void AddNeoHardShadow(GameObject go, Vector2 offset)
        {
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = NeoThemeManager.GetShadowColor();
            shadow.effectDistance = offset;
            shadow.useGraphicAlpha = true;
        }

        private static Image CreateNeoCard(Transform parent, string name, NeoColorRole fillRole, Vector2 shadowOffset)
        {
            Image img = CreatePanel(parent, name, NeoThemeManager.GetColor(fillRole));
            if (TilikaUITheme.NeoBoxSprite != null)
            {
                img.sprite = TilikaUITheme.NeoBoxSprite;
                img.type = Image.Type.Sliced;
            }
            AddNeoOutline(img.gameObject, 5f);
            AddNeoHardShadow(img.gameObject, shadowOffset);
            img.gameObject.AddComponent<NeoThemeTarget>().Configure(fillRole, true, true, true);
            return img;
        }

        private static GameObject CreateNeoChip(Transform parent, string name, string text, NeoColorRole bgRole, float height)
        {
            Image chip = CreatePanel(parent, name, NeoThemeManager.GetColor(bgRole));
            if (TilikaUITheme.NeoChipSprite != null)
            {
                chip.sprite = TilikaUITheme.NeoChipSprite;
                chip.type = Image.Type.Sliced;
            }
            AddNeoOutline(chip.gameObject, 4f);
            AddNeoHardShadow(chip.gameObject, new Vector2(5f, -5f));
            chip.gameObject.AddComponent<NeoThemeTarget>().Configure(bgRole, true, true, true);

            LayoutElement le = chip.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            TMP_Text label = CreateThemedLabel(chip.transform, "Label", text, 24, FontStyles.Bold, NeoColorRole.OnPopText, -1, TextAlignmentOptions.Center);
            StretchFull(label.rectTransform);
            label.margin = new Vector4(20, 6, 20, 6);
            return chip.gameObject;
        }

        private static void CreateDivider(Transform parent, string name)
        {
            Image div = CreateThemedPanel(parent, name, NeoColorRole.Divider);
            LayoutElement le = div.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 4;
            le.preferredHeight = 4;
        }

        private static Button CreateNeoButton(Transform parent, string name, string label, NeoColorRole bgRole, float height, float fontSize)
        {
            Image img = CreateNeoCard(parent, name, bgRole, new Vector2(9f, -9f));
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            img.gameObject.AddComponent<NeoBrutalButtonEffect>();

            LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            TMP_Text txt = CreateThemedLabel(img.transform, "Label", label, fontSize, FontStyles.Bold, NeoColorRole.OnPopText, -1, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            txt.margin = new Vector4(24, 10, 24, 10);
            return btn;
        }

        private static GameObject CreateHorizontalRow(Transform parent, string name, float spacing, float minHeight)
        {
            GameObject row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            return row;
        }

        private static void CreateFlexibleSpacer(Transform parent, string name)
        {
            GameObject sp = new GameObject(name, typeof(RectTransform));
            sp.transform.SetParent(parent, false);
            LayoutElement le = sp.AddComponent<LayoutElement>();
            le.flexibleWidth = 1;
        }

        private static void CreateLeftAlignedChip(Transform parent, string name, string text, NeoColorRole bgRole, float height, float width)
        {
            GameObject row = CreateHorizontalRow(parent, name + "_Row", 0, height);
            GameObject chip = CreateNeoChip(row.transform, name, text, bgRole, height);
            LayoutElement le = chip.GetComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0;
            CreateFlexibleSpacer(row.transform, name + "_Spacer");
        }

        private static void ConfigureBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/01_MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/02_AR_Markerless.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/03_AR_ScanMitra.unity", true),
            };
        }

        private static void ConfigureAndroidAppExperience()
        {
            // Keep Android Status Bar & Navigation Bar permanently visible, and render behind cutout (prevents black top bar)
            PlayerSettings.Android.requestedVisibleInsets =
                AndroidWindowInsetsType.StatusBars | AndroidWindowInsetsType.NavigationBars;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // Remove "Made with Unity" splash screen (supported in Unity 6) and match Warm Cream background
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(1f, 248f / 255f, 231f / 255f, 1f);

            // Assign production-ready Tilika App Launcher Icons (Default, Legacy, Round, and Android Adaptive API 26+)
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Sprites/UI/Branding/Tilika_AppIcon.png");
            Texture2D adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Sprites/UI/Branding/Tilika_Icon_Background.png");
            Texture2D adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Sprites/UI/Branding/Tilika_Icon_Foreground.png");

            if (iconTex != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Android, new[] { iconTex }, IconKind.Any);
            }

            if (adaptiveBg != null && adaptiveFg != null)
            {
                PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(
                    UnityEditor.Build.NamedBuildTarget.Android,
                    UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
                for (int i = 0; i < adaptiveIcons.Length; i++)
                {
                    adaptiveIcons[i].SetTextures(new[] { adaptiveBg, adaptiveFg });
                }
                PlayerSettings.SetPlatformIcons(
                    UnityEditor.Build.NamedBuildTarget.Android,
                    UnityEditor.Android.AndroidPlatformIconKind.Adaptive,
                    adaptiveIcons);
            }

            // Assign vector Portrait Splash with ScaleToFit (preserves exact 1:1 ratio on every Android screen; #FFF8E7 fills edges)
            Texture2D splashTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Sprites/UI/Branding/Tilika_Splash_Portrait.png");
            if (splashTex != null)
            {
                PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFit;
                UnityEngine.Object[] psAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (psAssets != null && psAssets.Length > 0)
                {
                    SerializedObject psSo = new SerializedObject(psAssets[0]);
                    SerializedProperty splashProp = psSo.FindProperty("androidSplashScreen");
                    if (splashProp != null)
                    {
                        splashProp.objectReferenceValue = splashTex;
                        psSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        private static string ValidateJsonData()
        {
            ComponentRepository.ClearCache();
            string[] requiredIds = { "Processor", "RAM", "Storage", "Battery", "Mainboard", "Cooling", "LCD", "KeyboardIO" };
            var report = new System.Text.StringBuilder();

            int fallbackOk = CountValidComponents(requiredIds, null);
            report.AppendLine($"JSON Validation (Fallback): {fallbackOk}/{requiredIds.Length} complete.");

            foreach (LaptopBuildSpec laptop in RegisteredLaptops)
            {
                bool dedicated = ComponentRepository.HasDedicatedModelData(laptop.Id);
                int ok = CountValidComponents(requiredIds, laptop.Id);
                report.AppendLine($"JSON Validation ({laptop.Id}): {ok}/{requiredIds.Length} complete (dedicated={dedicated}).");
            }

            return report.ToString().TrimEnd();
        }

        private static int CountValidComponents(string[] requiredIds, string laptopId)
        {
            int ok = 0;
            foreach (string id in requiredIds)
            {
                ComponentInfo info = ComponentRepository.GetById(id, laptopId);
                if (info != null &&
                    !string.IsNullOrEmpty(info.function) &&
                    info.maintenance.Count >= 3 &&
                    info.damageSymptoms.Count >= 3 &&
                    info.references.Count >= 2)
                {
                    ok++;
                }
            }
            return ok;
        }
    }
}
