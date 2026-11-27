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
    public static class TilikaProjectBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Laptops/MacBookAir_M4_13.prefab";
        private const string HighlightMatPath = "Assets/_Project/Materials/Mat_ComponentHighlight.mat";
        private const string CatalogPath = "Assets/_Project/ScriptableObjects/LaptopCatalogSO.asset";
        private const string MitraLibPath = "Assets/_Project/ScriptableObjects/MitraReferenceLibrary.asset";
        private const string MitraTexPath = "Assets/_Project/ScriptableObjects/MitraTargetPlaceholder.png";
        private const string PlanePrefabPath = "Assets/_Project/Prefabs/UI/ARPlaneVisualizer.prefab";
        private const string PlaneMatPath = "Assets/_Project/Materials/Mat_ARPlane.mat";

        private static readonly Color BgDark = new Color(0.07f, 0.09f, 0.14f, 1f);
        private static readonly Color CardDark = new Color(0.12f, 0.16f, 0.24f, 0.96f);
        private static readonly Color AccentBlue = new Color(0.18f, 0.56f, 0.96f, 1f);
        private static readonly Color AccentSlate = new Color(0.20f, 0.25f, 0.35f, 1f);
        private static readonly Color DangerRed = new Color(0.75f, 0.22f, 0.26f, 1f);
        private static readonly Color TextPrimary = new Color(0.95f, 0.97f, 1.0f, 1f);
        private static readonly Color TextMuted = new Color(0.72f, 0.78f, 0.88f, 1f);

        [MenuItem("Tilika/Build All Assets & Scenes")]
        public static string BuildAll()
        {
            EnsureFolders();
            WireMacBookPrefab();
            LaptopCatalogSO catalog = CreateOrUpdateCatalog();
            GameObject planePrefab = CreateOrUpdateARPlanePrefab();
            XRReferenceImageLibrary mitraLib = CreateOrUpdateMitraReferenceLibrary();

            BuildMainMenuScene(catalog);
            BuildARMarkerlessScene(catalog, planePrefab);
            BuildARScanMitraScene(mitraLib);

            ConfigureBuildScenes();
            string validation = ValidateJsonData();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Tilika BuildAll completed.\n" + validation;
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Project/ScriptableObjects",
                "Assets/_Project/Scenes",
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

        private static void WireMacBookPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null)
            {
                Debug.LogError("[TilikaProjectBuilder] Prefab not found at " + PrefabPath);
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
                    InteractableComponent ic = t.GetComponent<InteractableComponent>();
                    if (ic == null) ic = t.gameObject.AddComponent<InteractableComponent>();
                    ic.Configure(spec.id, spec.selectable, spec.offset);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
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

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty listProp = so.FindProperty("_laptops");
            listProp.ClearArray();
            listProp.InsertArrayElementAtIndex(0);
            SerializedProperty entry = listProp.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("id").stringValue = "macbook_air_m4_13";
            entry.FindPropertyRelative("displayName").stringValue = "MacBook Air M4 13\"";
            entry.FindPropertyRelative("subtitle").stringValue = "Midnight • 16GB Unified Memory • 512GB SSD";
            entry.FindPropertyRelative("specsSummary").stringValue = "Apple M4 SoC • Fanless Passive Cooling • 53.8 Wh Li-Po • 13.6\" Liquid Retina";
            entry.FindPropertyRelative("laptopPrefab").objectReferenceValue = prefab;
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

        // ---------------------------------------------------------
        // SCENE 1: 01_MainMenu.unity
        // ---------------------------------------------------------
        private static void BuildMainMenuScene(LaptopCatalogSO catalog)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgDark;

            CreateEventSystem();
            Canvas canvas = CreateMobileCanvas("MainMenuCanvas");

            // Background
            Image bg = CreatePanel(canvas.transform, "Background", BgDark);
            StretchFull(bg.rectTransform);

            // 1. HOME PANEL
            GameObject homePanel = CreatePanel(canvas.transform, "HomePanel", Color.clear).gameObject;
            StretchFull(homePanel.GetComponent<RectTransform>());
            VerticalLayoutGroup homeVlg = homePanel.AddComponent<VerticalLayoutGroup>();
            homeVlg.padding = new RectOffset(72, 72, 200, 120);
            homeVlg.spacing = 36;
            homeVlg.childAlignment = TextAnchor.UpperCenter;
            homeVlg.childControlWidth = true;
            homeVlg.childControlHeight = false;

            CreateLabel(homePanel.transform, "AppTitle", "TILIKA AR", 84, FontStyles.Bold, TextPrimary, 110, TextAlignmentOptions.Center);
            CreateLabel(homePanel.transform, "AppSubtitle", "Pengenalan Komponen Laptop Berbasis Augmented Reality", 34, FontStyles.Normal, TextMuted, 110, TextAlignmentOptions.Center);

            Button btnCatalog = CreateButton(homePanel.transform, "BtnCatalog", "Pilih Model Laptop (AR Markerless)", AccentBlue, 120, 36);
            Button btnScanMitra = CreateButton(homePanel.transform, "BtnScanMitra", "Scan Unit Mitra", AccentBlue, 120, 36);
            Button btnGuide = CreateButton(homePanel.transform, "BtnGuide", "Panduan Penggunaan", AccentSlate, 110, 34);
            Button btnAbout = CreateButton(homePanel.transform, "BtnAbout", "Tentang Aplikasi", AccentSlate, 110, 34);
            Button btnQuit = CreateButton(homePanel.transform, "BtnQuit", "Keluar", DangerRed, 105, 34);

            // 2. CATALOG PANEL
            GameObject catalogPanel = CreatePanel(canvas.transform, "CatalogPanel", BgDark).gameObject;
            StretchFull(catalogPanel.GetComponent<RectTransform>());
            VerticalLayoutGroup catVlg = catalogPanel.AddComponent<VerticalLayoutGroup>();
            catVlg.padding = new RectOffset(60, 60, 120, 80);
            catVlg.spacing = 32;
            catVlg.childControlWidth = true;
            catVlg.childControlHeight = false;

            CreateLabel(catalogPanel.transform, "CatalogTitle", "Pilih Model Laptop", 56, FontStyles.Bold, TextPrimary, 80, TextAlignmentOptions.Left);

            GameObject cardContainer = new GameObject("CardContainer", typeof(RectTransform));
            cardContainer.transform.SetParent(catalogPanel.transform, false);
            VerticalLayoutGroup cardVlg = cardContainer.AddComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 24;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = false;
            LayoutElement containerLe = cardContainer.AddComponent<LayoutElement>();
            containerLe.flexibleHeight = 1;
            containerLe.minHeight = 900;

            // Template Card Button
            Button cardTemplate = CreateCatalogCardTemplate(cardContainer.transform);
            Button btnCatBack = CreateButton(catalogPanel.transform, "BtnCatalogBack", "Kembali ke Menu", AccentSlate, 105, 34);

            LaptopCatalogUI catalogUI = catalogPanel.AddComponent<LaptopCatalogUI>();
            SerializedObject catSo = new SerializedObject(catalogUI);
            catSo.FindProperty("_catalog").objectReferenceValue = catalog;
            catSo.FindProperty("_cardContainer").objectReferenceValue = cardContainer.transform;
            catSo.FindProperty("_cardTemplateButton").objectReferenceValue = cardTemplate;
            catSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. GUIDE PANEL
            GameObject guidePanel = CreateInfoOverlayPanel(
                canvas.transform, "GuidePanel", "Panduan Penggunaan",
                "1. Pilih 'AR Markerless' lalu pilih model laptop dari katalog.\n\n" +
                "2. Arahkan kamera ke meja atau permukaan datar dengan pencahayaan cukup hingga bidang deteksi muncul, lalu ketuk layar untuk menempatkan laptop.\n\n" +
                "3. Gunakan tombol 'Buka Komponen' (Exploded View) untuk melihat komponen internal laptop.\n\n" +
                "4. Geser 1 jari untuk memutar objek, cubit 2 jari untuk memperbesar/memperkecil, dan ketuk komponen 3D untuk membuka detail edukatif & tautan rujukan.\n\n" +
                "5. Gunakan 'Scan Unit Mitra' untuk memindai area terdaftar pada unit laptop mitra.",
                out Button btnGuideBack
            );

            // 4. ABOUT PANEL
            GameObject aboutPanel = CreateInfoOverlayPanel(
                canvas.transform, "AboutPanel", "Tentang Aplikasi",
                "Tilika AR — Media Edukasi Pengenalan Komponen Laptop\n\n" +
                "Aplikasi Android berbasis Augmented Reality (AR Foundation + Google ARCore) yang dikembangkan menggunakan metode MDLC.\n\n" +
                "Peneliti: Sajudin Ma'ruf (NPM: 2314372028)\n\n" +
                "Catatan: Seluruh informasi ciri kerusakan bersifat edukatif dan deskriptif, bukan merupakan sistem diagnosis otomatis.",
                out Button btnAboutBack
            );

            // Wire MainMenuController
            MainMenuController controller = canvas.gameObject.AddComponent<MainMenuController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("_homePanel").objectReferenceValue = homePanel;
            ctrlSo.FindProperty("_catalogPanel").objectReferenceValue = catalogPanel;
            ctrlSo.FindProperty("_guidePanel").objectReferenceValue = guidePanel;
            ctrlSo.FindProperty("_aboutPanel").objectReferenceValue = aboutPanel;
            ctrlSo.FindProperty("_openCatalogButton").objectReferenceValue = btnCatalog;
            ctrlSo.FindProperty("_scanMitraButton").objectReferenceValue = btnScanMitra;
            ctrlSo.FindProperty("_openGuideButton").objectReferenceValue = btnGuide;
            ctrlSo.FindProperty("_openAboutButton").objectReferenceValue = btnAbout;
            ctrlSo.FindProperty("_quitButton").objectReferenceValue = btnQuit;
            ctrlSo.FindProperty("_catalogBackButton").objectReferenceValue = btnCatBack;
            ctrlSo.FindProperty("_guideBackButton").objectReferenceValue = btnGuideBack;
            ctrlSo.FindProperty("_aboutBackButton").objectReferenceValue = btnAboutBack;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/01_MainMenu.unity");
        }

        // ---------------------------------------------------------
        // SCENE 2: 02_AR_Markerless.unity
        // ---------------------------------------------------------
        private static void BuildARMarkerlessScene(LaptopCatalogSO catalog, GameObject planePrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateDirectionalLight();
            CreateEventSystem();
            CreateARBaseRig(out GameObject xrOriginObj, out Camera arCamera);

            ARPlaneManager planeMgr = xrOriginObj.AddComponent<ARPlaneManager>();
            planeMgr.planePrefab = planePrefab;
            planeMgr.requestedDetectionMode = PlaneDetectionMode.Horizontal;

            ARRaycastManager raycastMgr = xrOriginObj.AddComponent<ARRaycastManager>();

            GameObject managers = new GameObject("ARManagers");
            PlanePlacementController placementCtrl = managers.AddComponent<PlanePlacementController>();
            SerializedObject pSo = new SerializedObject(placementCtrl);
            pSo.FindProperty("_raycastManager").objectReferenceValue = raycastMgr;
            pSo.FindProperty("_planeManager").objectReferenceValue = planeMgr;
            pSo.FindProperty("_fallbackCatalog").objectReferenceValue = catalog;
            pSo.FindProperty("_arCamera").objectReferenceValue = arCamera;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            ObjectTransformGesture gestureCtrl = managers.AddComponent<ObjectTransformGesture>();
            ComponentRaycaster raycaster = CreateComponentRaycaster(managers, arCamera);

            BuildARHudCanvas(placementCtrl, null, gestureCtrl, raycaster, isMitraMode: false);

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/02_AR_Markerless.unity");
        }

        // ---------------------------------------------------------
        // SCENE 3: 03_AR_ScanMitra.unity
        // ---------------------------------------------------------
        private static void BuildARScanMitraScene(XRReferenceImageLibrary mitraLib)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateDirectionalLight();
            CreateEventSystem();
            CreateARBaseRig(out GameObject xrOriginObj, out Camera arCamera);

            ARTrackedImageManager trackedMgr = xrOriginObj.AddComponent<ARTrackedImageManager>();
            trackedMgr.referenceLibrary = mitraLib;
            trackedMgr.requestedMaxNumberOfMovingImages = 1;

            GameObject managers = new GameObject("ARManagers");
            MitraScanController mitraCtrl = managers.AddComponent<MitraScanController>();
            SerializedObject mSo = new SerializedObject(mitraCtrl);
            mSo.FindProperty("_trackedImageManager").objectReferenceValue = trackedMgr;
            mSo.FindProperty("_mitraLaptopPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            mSo.ApplyModifiedPropertiesWithoutUndo();

            ComponentRaycaster raycaster = CreateComponentRaycaster(managers, arCamera);
            BuildARHudCanvas(null, mitraCtrl, null, raycaster, isMitraMode: true);

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/03_AR_ScanMitra.unity");
        }

        // ---------------------------------------------------------
        // SHARED AR RIG & HUD HELPERS
        // ---------------------------------------------------------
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

            camObj.AddComponent<ARCameraManager>();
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

        private static void BuildARHudCanvas(
            PlanePlacementController placementCtrl,
            MitraScanController mitraCtrl,
            ObjectTransformGesture gestureCtrl,
            ComponentRaycaster raycaster,
            bool isMitraMode)
        {
            Canvas canvas = CreateMobileCanvas("ARHudCanvas");

            // Top bar: Back button + Status banner
            Image topBar = CreatePanel(canvas.transform, "TopBar", new Color(0.06f, 0.09f, 0.15f, 0.85f));
            RectTransform topRt = topBar.rectTransform;
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.sizeDelta = new Vector2(0f, 190f);
            topRt.anchoredPosition = Vector2.zero;

            HorizontalLayoutGroup topHlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.padding = new RectOffset(30, 30, 55, 25);
            topHlg.spacing = 20;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;

            Button btnBack = CreateButton(topBar.transform, "BtnBack", "< Menu", AccentSlate, 95, 30);
            LayoutElement backLe = btnBack.GetComponent<LayoutElement>();
            backLe.minWidth = 200;
            backLe.flexibleWidth = 0;

            TMP_Text statusText = CreateLabel(topBar.transform, "StatusBanner", "Mendeteksi permukaan...", 28, FontStyles.Normal, TextPrimary, 95, TextAlignmentOptions.MidlineLeft);
            LayoutElement stLe = statusText.gameObject.GetComponent<LayoutElement>();
            stLe.flexibleWidth = 1;

            // Bottom bar: Exploded View + Reset Position
            Image bottomBar = CreatePanel(canvas.transform, "BottomBar", new Color(0.06f, 0.09f, 0.15f, 0.88f));
            RectTransform botRt = bottomBar.rectTransform;
            botRt.anchorMin = new Vector2(0f, 0f);
            botRt.anchorMax = new Vector2(1f, 0f);
            botRt.pivot = new Vector2(0.5f, 0f);
            botRt.sizeDelta = new Vector2(0f, 170f);
            botRt.anchoredPosition = Vector2.zero;

            HorizontalLayoutGroup botHlg = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            botHlg.padding = new RectOffset(36, 36, 30, 35);
            botHlg.spacing = 24;
            botHlg.childControlWidth = true;
            botHlg.childControlHeight = true;

            Button btnExplode = CreateButton(bottomBar.transform, "BtnExplodedView", "Buka Komponen", AccentBlue, 100, 34);
            TMP_Text explodeLabel = btnExplode.GetComponentInChildren<TMP_Text>();
            Button btnReset = CreateButton(bottomBar.transform, "BtnResetPosition", "Taruh di Depan", AccentSlate, 100, 34);
            TMP_Text resetLabel = btnReset.GetComponentInChildren<TMP_Text>();

            // Component Info Modal (Scrollable sheet)
            ComponentInfoModal infoModal = CreateComponentInfoModal(canvas.transform);

            // Wire ARHudController
            ARHudController hud = canvas.gameObject.AddComponent<ARHudController>();
            SerializedObject hSo = new SerializedObject(hud);
            hSo.FindProperty("_placementController").objectReferenceValue = placementCtrl;
            hSo.FindProperty("_mitraScanController").objectReferenceValue = mitraCtrl;
            hSo.FindProperty("_transformGesture").objectReferenceValue = gestureCtrl;
            hSo.FindProperty("_componentRaycaster").objectReferenceValue = raycaster;
            hSo.FindProperty("_statusBannerText").objectReferenceValue = statusText;
            hSo.FindProperty("_explodedViewButton").objectReferenceValue = btnExplode;
            hSo.FindProperty("_explodedButtonLabel").objectReferenceValue = explodeLabel;
            hSo.FindProperty("_resetPositionButton").objectReferenceValue = btnReset;
            hSo.FindProperty("_resetButtonLabel").objectReferenceValue = resetLabel;
            hSo.FindProperty("_backToMenuButton").objectReferenceValue = btnBack;
            hSo.FindProperty("_infoModal").objectReferenceValue = infoModal;
            hSo.FindProperty("_isMitraScanMode").boolValue = isMitraMode;
            hSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ComponentInfoModal CreateComponentInfoModal(Transform canvasRoot)
        {
            Image modalRoot = CreatePanel(canvasRoot, "ComponentInfoModal", new Color(0f, 0f, 0f, 0.72f));
            StretchFull(modalRoot.rectTransform);

            Image card = CreatePanel(modalRoot.transform, "ModalCard", CardDark);
            RectTransform cardRt = card.rectTransform;
            cardRt.anchorMin = new Vector2(0.05f, 0.08f);
            cardRt.anchorMax = new Vector2(0.95f, 0.90f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup cardVlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(40, 40, 36, 36);
            cardVlg.spacing = 20;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = false;

            TMP_Text title = CreateLabel(card.transform, "TitleText", "Nama Komponen", 44, FontStyles.Bold, TextPrimary, 60, TextAlignmentOptions.Left);
            TMP_Text category = CreateLabel(card.transform, "CategoryText", "Kategori", 28, FontStyles.Italic, AccentBlue, 40, TextAlignmentOptions.Left);

            // ScrollView for body content
            GameObject scrollGo = new GameObject("ContentScroll", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(card.transform, false);
            scrollGo.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.17f, 0.65f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = true;
            LayoutElement scrollLe = scrollGo.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1;
            scrollLe.minHeight = 900;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup contentVlg = contentGo.AddComponent<VerticalLayoutGroup>();
            contentVlg.padding = new RectOffset(24, 24, 24, 24);
            contentVlg.spacing = 18;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = true;
            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = scrollGo.GetComponent<RectTransform>();
            sr.horizontal = false;
            sr.vertical = true;

            CreateLabel(contentGo.transform, "HdrFunction", "Fungsi Utama", 30, FontStyles.Bold, AccentBlue, -1, TextAlignmentOptions.Left);
            TMP_Text fnText = CreateLabel(contentGo.transform, "FunctionText", "-", 28, FontStyles.Normal, TextPrimary, -1, TextAlignmentOptions.Left);

            CreateLabel(contentGo.transform, "HdrMaintenance", "Cara Perawatan", 30, FontStyles.Bold, AccentBlue, -1, TextAlignmentOptions.Left);
            TMP_Text maintText = CreateLabel(contentGo.transform, "MaintenanceText", "-", 26, FontStyles.Normal, TextPrimary, -1, TextAlignmentOptions.Left);

            CreateLabel(contentGo.transform, "HdrDamage", "Ciri-Ciri Kerusakan (Edukatif)", 30, FontStyles.Bold, AccentBlue, -1, TextAlignmentOptions.Left);
            TMP_Text dmgText = CreateLabel(contentGo.transform, "DamageText", "-", 26, FontStyles.Normal, TextPrimary, -1, TextAlignmentOptions.Left);

            CreateLabel(contentGo.transform, "HdrRefs", "Rujukan Daring", 30, FontStyles.Bold, AccentBlue, -1, TextAlignmentOptions.Left);
            GameObject refsContainer = new GameObject("ReferencesContainer", typeof(RectTransform));
            refsContainer.transform.SetParent(contentGo.transform, false);
            VerticalLayoutGroup refsVlg = refsContainer.AddComponent<VerticalLayoutGroup>();
            refsVlg.spacing = 14;
            refsVlg.childControlWidth = true;
            refsVlg.childControlHeight = false;

            Button refBtnTemplate = CreateButton(refsContainer.transform, "RefButtonTemplate", "[Artikel] Tautan Rujukan", AccentSlate, 82, 26);

            Button btnClose = CreateButton(card.transform, "BtnCloseModal", "Tutup", AccentBlue, 96, 34);

            ComponentInfoModal modal = modalRoot.gameObject.AddComponent<ComponentInfoModal>();
            SerializedObject mSo = new SerializedObject(modal);
            mSo.FindProperty("_modalRoot").objectReferenceValue = modalRoot.gameObject;
            mSo.FindProperty("_closeButton").objectReferenceValue = btnClose;
            mSo.FindProperty("_titleText").objectReferenceValue = title;
            mSo.FindProperty("_categoryText").objectReferenceValue = category;
            mSo.FindProperty("_functionText").objectReferenceValue = fnText;
            mSo.FindProperty("_maintenanceText").objectReferenceValue = maintText;
            mSo.FindProperty("_damageSymptomsText").objectReferenceValue = dmgText;
            mSo.FindProperty("_referencesContainer").objectReferenceValue = refsContainer.transform;
            mSo.FindProperty("_referenceButtonTemplate").objectReferenceValue = refBtnTemplate;
            mSo.ApplyModifiedPropertiesWithoutUndo();

            return modal;
        }

        // ---------------------------------------------------------
        // UI PRIMITIVE BUILDERS
        // ---------------------------------------------------------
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
            tmp.textWrappingMode = TextWrappingModes.Normal;

            LayoutElement le = go.AddComponent<LayoutElement>();
            if (preferredHeight > 0f)
            {
                le.preferredHeight = preferredHeight;
            }

            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bgColor, float height, float fontSize)
        {
            Image img = CreatePanel(parent, name, bgColor);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            TMP_Text txt = CreateLabel(img.transform, "Label", label, fontSize, FontStyles.Bold, TextPrimary, -1, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            txt.margin = new Vector4(20, 8, 20, 8);
            return btn;
        }

        private static Button CreateCatalogCardTemplate(Transform parent)
        {
            Image img = CreatePanel(parent, "LaptopCardTemplate", CardDark);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 260;

            VerticalLayoutGroup vlg = img.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 28, 28);
            vlg.spacing = 10;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            CreateLabel(img.transform, "TitleText", "MacBook Air M4 13\"", 40, FontStyles.Bold, TextPrimary, 54, TextAlignmentOptions.Left);
            CreateLabel(img.transform, "SubtitleText", "Midnight • 16GB / 512GB", 28, FontStyles.Bold, AccentBlue, 40, TextAlignmentOptions.Left);
            CreateLabel(img.transform, "SpecsText", "Apple M4 SoC • Fanless • Liquid Retina", 25, FontStyles.Normal, TextMuted, 80, TextAlignmentOptions.Left);

            return btn;
        }

        private static GameObject CreateInfoOverlayPanel(Transform parent, string name, string title, string body, out Button backBtn)
        {
            Image panel = CreatePanel(parent, name, BgDark);
            StretchFull(panel.rectTransform);

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(64, 64, 120, 90);
            vlg.spacing = 32;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            CreateLabel(panel.transform, "Header", title, 52, FontStyles.Bold, TextPrimary, 80, TextAlignmentOptions.Left);
            TMP_Text bodyTxt = CreateLabel(panel.transform, "Body", body, 30, FontStyles.Normal, TextMuted, 1100, TextAlignmentOptions.TopLeft);
            bodyTxt.GetComponent<LayoutElement>().flexibleHeight = 1;

            backBtn = CreateButton(panel.transform, "BtnBack", "Kembali ke Menu", AccentSlate, 105, 34);
            return panel.gameObject;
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

        private static string ValidateJsonData()
        {
            ComponentRepository.ClearCache();
            string[] requiredIds = { "Processor", "RAM", "Storage", "Battery", "Mainboard", "Cooling", "LCD", "KeyboardIO" };
            int ok = 0;
            foreach (string id in requiredIds)
            {
                ComponentInfo info = ComponentRepository.GetById(id);
                if (info != null && info.maintenance.Count >= 3 && info.damageSymptoms.Count >= 3 && info.references.Count >= 2)
                {
                    ok++;
                }
            }
            return $"JSON Validation: {ok}/{requiredIds.Length} components complete (3+ maintenance, 3+ symptoms, 2+ references).";
        }
    }
}
