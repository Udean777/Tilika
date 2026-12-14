using Tilika.Data;
using Tilika.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tilika.Editor
{
    public static partial class TilikaProjectBuilder
    {
        // ---------------------------------------------------------
        // SCENE 1: 01_MainMenu.unity (1:1 Stitch Slicing)
        // ---------------------------------------------------------
        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = NeoThemeManager.GetColor(NeoColorRole.CanvasBg);

            CreateEventSystem();
            Canvas canvas = CreateStitchMobileCanvas("MainMenuCanvas");

            // Keep Android Status Bar & Navigation Bar visible and synced with Light/Dark theme
            AndroidSystemBarsController sysBars = canvas.gameObject.AddComponent<AndroidSystemBarsController>();
            SerializedObject sbSo = new SerializedObject(sysBars);
            sbSo.FindProperty("_forceDarkHudStyle").boolValue = false;
            sbSo.ApplyModifiedPropertiesWithoutUndo();

            Image bg = CreateThemedPanel(canvas.transform, "Background", NeoColorRole.CanvasBg);
            StretchFull(bg.rectTransform);

            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform, "SafeAreaRoot");

            // 1. HOME PANEL
            GameObject homePanel = BuildStitchHomePanel(
                safeRoot,
                out Button btnThemeToggle,
                out TMP_Text themeToggleLabel,
                out Image themeToggleIcon,
                out Button btnCatalog,
                out Button btnScanMitra,
                out Button btnGuide,
                out Button btnAbout,
                out Button btnQuit);

            // 2. CATALOG PANEL
            GameObject catalogPanel = BuildStitchCatalogPanel(safeRoot, out Button btnCatBack);

            // 3. GUIDE PANEL
            GameObject guidePanel = BuildStitchGuidePanel(safeRoot, out Button btnGuideBack);

            // 4. ABOUT PANEL
            GameObject aboutPanel = BuildStitchAboutPanel(safeRoot, out Button btnAboutBack);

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
            ctrlSo.FindProperty("_themeToggleButton").objectReferenceValue = btnThemeToggle;
            ctrlSo.FindProperty("_themeToggleLabel").objectReferenceValue = themeToggleLabel;
            ctrlSo.FindProperty("_themeToggleIcon").objectReferenceValue = themeToggleIcon;
            ctrlSo.FindProperty("_lightModeIcon").objectReferenceValue = TilikaUITheme.GetIcon("light_mode");
            ctrlSo.FindProperty("_darkModeIcon").objectReferenceValue = TilikaUITheme.GetIcon("dark_mode");
            ctrlSo.FindProperty("_catalogBackButton").objectReferenceValue = btnCatBack;
            ctrlSo.FindProperty("_guideBackButton").objectReferenceValue = btnGuideBack;
            ctrlSo.FindProperty("_aboutBackButton").objectReferenceValue = btnAboutBack;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            catalogPanel.SetActive(false);
            guidePanel.SetActive(false);
            aboutPanel.SetActive(false);

            // Native-style vector Tilika Splash Overlay (plays once on cold start, fades out smoothly)
            BuildStitchSplashOverlay(canvas.transform);

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/01_MainMenu.unity");
        }

        private static void BuildStitchSplashOverlay(Transform canvasRoot)
        {
            Image overlay = CreateThemedPanel(canvasRoot, "AppSplashOverlay", NeoColorRole.CanvasBg);
            StretchFull(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            AppSplashOverlay splashCtrl = overlay.gameObject.AddComponent<AppSplashOverlay>();

            // Fixed full-screen content layer (no SafeAreaFitter) so logo never jumps when system bars appear
            GameObject contentLayer = new GameObject("SplashContent", typeof(RectTransform), typeof(CanvasGroup));
            contentLayer.transform.SetParent(overlay.transform, false);
            StretchFull(contentLayer.GetComponent<RectTransform>());
            CanvasGroup contentGroup = contentLayer.GetComponent<CanvasGroup>();

            // Center Stack (Logo Mark + Title + Subtitle)
            GameObject centerStack = new GameObject("CenterBrand", typeof(RectTransform));
            centerStack.transform.SetParent(contentLayer.transform, false);
            RectTransform csRt = centerStack.GetComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0.5f, 0.53f);
            csRt.anchorMax = new Vector2(0.5f, 0.53f);
            csRt.pivot = new Vector2(0.5f, 0.5f);
            csRt.sizeDelta = new Vector2(320f, 220f);
            csRt.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup vlg = centerStack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            if (TilikaUITheme.LogoMarkSprite != null)
            {
                Image logo = CreatePanel(centerStack.transform, "LogoMark", Color.white);
                logo.sprite = TilikaUITheme.LogoMarkSprite;
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                LayoutElement logoLe = logo.gameObject.AddComponent<LayoutElement>();
                logoLe.minWidth = 112f; logoLe.preferredWidth = 112f;
                logoLe.minHeight = 112f; logoLe.preferredHeight = 112f;
            }

            CreateStitchText(centerStack.transform, "Title", "Tilika", 36f, TilikaUITheme.DisplayFont, NeoColorRole.InkText, TextAlignmentOptions.Center, 0f, wrap: false);
            CreateStitchText(centerStack.transform, "Subtitle", "AR Edukasi Laptop", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText, TextAlignmentOptions.Center, 0f, wrap: false);

            // Subtle Bottom Pill ("100% Offline • Markerless AR")
            GameObject bottomPill = CreateStitchPill(
                contentLayer.transform,
                "SplashFooterPill",
                "100% Offline  •  Markerless AR",
                null,
                NeoColorRole.SurfaceCard,
                NeoColorRole.PrimaryText,
                NeoColorRole.PrimaryText,
                NeoColorRole.Outline,
                thin1pxBorder: false,
                height: 30f,
                fontSize: 12f,
                padX: 16);
            RectTransform bpRt = bottomPill.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.5f, 0f);
            bpRt.anchorMax = new Vector2(0.5f, 0f);
            bpRt.pivot = new Vector2(0.5f, 0f);
            bpRt.anchoredPosition = new Vector2(0f, 64f);

            SerializedObject spSo = new SerializedObject(splashCtrl);
            spSo.FindProperty("_contentGroup").objectReferenceValue = contentGroup;
            spSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------
        // SCREEN 1: TILIKA HOME (tilika_home/code.html)
        // ---------------------------------------------------------
        private static GameObject BuildStitchHomePanel(
            Transform parent,
            out Button btnThemeToggle,
            out TMP_Text themeToggleLabel,
            out Image themeToggleIcon,
            out Button btnCatalog,
            out Button btnScanMitra,
            out Button btnGuide,
            out Button btnAbout,
            out Button btnQuit)
        {
            GameObject scrollPanel = CreateVerticalScrollScreen(parent, "HomePanel", out Transform content, 16, 16, 28, 12f);

            // HEADER: Cyan 40x40 icon box + "Tilika / AR Edukasi Laptop" + Green Theme Toggle
            GameObject header = new GameObject("Header", typeof(RectTransform));
            header.transform.SetParent(content, false);
            HorizontalLayoutGroup hdrHlg = header.AddComponent<HorizontalLayoutGroup>();
            ConfigureHRow(hdrHlg, 0, 0, 8f, TextAnchor.MiddleLeft);

            // Brand Icon Box (40x40, brand-cyan, rounded-md, 2px border, 0 2px 0 shadow)
            Image brandBox = CreateStitchBox(header.transform, "BrandIconBox", NeoColorRole.PopCyan, StitchRadius.Md, NeoColorRole.Outline, 2f);
            LayoutElement brandBoxLe = brandBox.gameObject.AddComponent<LayoutElement>();
            brandBoxLe.minWidth = 40f; brandBoxLe.preferredWidth = 40f;
            brandBoxLe.minHeight = 40f; brandBoxLe.preferredHeight = 40f;
            Image arIcon = CreateStitchIcon(brandBox.transform, "view_in_ar", 20f, NeoColorRole.OnPopText, "Icon");
            arIcon.rectTransform.anchorMin = arIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arIcon.rectTransform.sizeDelta = new Vector2(20f, 20f);

            // Brand Title + Subtitle
            GameObject brandCopy = new GameObject("BrandCopy", typeof(RectTransform));
            brandCopy.transform.SetParent(header.transform, false);
            brandCopy.AddComponent<LayoutElement>().flexibleWidth = 1f;
            ConfigureVStack(brandCopy.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 1f);
            CreateStitchText(brandCopy.transform, "Title", "Tilika", 20f, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            CreateStitchText(brandCopy.transform, "Subtitle", "AR Edukasi Laptop", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText);

            // Theme Toggle Button (min-h 44, rounded-md, brand-green, 2px border, 0 3px 0 shadow)
            Image themeBtnImg = CreateStitchBox(header.transform, "BtnThemeToggle", NeoColorRole.PopGreen, StitchRadius.Md, NeoColorRole.Outline, 3f);
            btnThemeToggle = themeBtnImg.gameObject.AddComponent<Button>();
            btnThemeToggle.targetGraphic = themeBtnImg;
            themeBtnImg.gameObject.AddComponent<NeoBrutalButtonEffect>();
            LayoutElement themeLe = themeBtnImg.gameObject.AddComponent<LayoutElement>();
            themeLe.minHeight = 44f; themeLe.preferredHeight = 44f;
            HorizontalLayoutGroup themeHlg = themeBtnImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            ConfigureHRow(themeHlg, 12, 6, 6f, TextAnchor.MiddleCenter);
            themeBtnImg.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            themeToggleIcon = CreateStitchIcon(themeBtnImg.transform, "light_mode", 16f, NeoColorRole.OnPopText, "ThemeIcon");
            themeToggleLabel = CreateStitchText(themeBtnImg.transform, "ThemeLabel", "Tema Terang", 12f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);

            // HERO CARD (rounded-lg, brand-cyan, 2px outline border, 0 4px 0 shadow, p-16, 7/5 grid)
            Image heroCard = CreateStitchBox(content, "HeroCard", NeoColorRole.PopCyan, StitchRadius.Lg, NeoColorRole.Outline, 4f);
            HorizontalLayoutGroup heroHlg = heroCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            ConfigureHRow(heroHlg, 16, 16, 12f, TextAnchor.MiddleLeft);

            GameObject heroLeft = new GameObject("HeroCopy", typeof(RectTransform));
            heroLeft.transform.SetParent(heroCard.transform, false);
            LayoutElement heroLeftLe = heroLeft.AddComponent<LayoutElement>();
            heroLeftLe.minWidth = 0f; heroLeftLe.preferredWidth = 0f; heroLeftLe.flexibleWidth = 1f;
            ConfigureVStack(heroLeft.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 8f);

            // "100% Offline" pill badge
            GameObject offlineRow = new GameObject("BadgeRow", typeof(RectTransform));
            offlineRow.transform.SetParent(heroLeft.transform, false);
            ConfigureHRow(offlineRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 0f, TextAnchor.MiddleLeft);
            CreateStitchPill(offlineRow.transform, "OfflineBadge", "100% Offline", "offline_pin",
                NeoColorRole.LightSurfaceFixed, NeoColorRole.OnPopText, NeoColorRole.LightPrimaryFixed,
                NeoColorRole.LightOutlineFixed, thin1pxBorder: false, height: 24f, fontSize: 12f, padX: 8);

            CreateStitchText(heroLeft.transform, "AppTitle", "Kenali Isi Laptop", 28f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, -4f);
            CreateStitchText(heroLeft.transform, "AppSubtitle", "Jelajahi 8 komponen laptop dalam 3D lewat kamera—tanpa unit fisik atau login.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, 2f);

            // Right Mascot Frame (120x120 rounded-md with 2px ink border)
            CreateFramedMascot(heroCard.transform, "StitchCatLaptop", 120f);

            // PRIMARY BENTO CARD: "Pilih Model Laptop" (brand-yellow, rounded-lg, 0 4px 0 shadow)
            Image catalogCard = CreateStitchBox(content, "BtnCatalog", NeoColorRole.PopYellow, StitchRadius.Lg, NeoColorRole.Outline, 4f);
            btnCatalog = catalogCard.gameObject.AddComponent<Button>();
            btnCatalog.targetGraphic = catalogCard;
            catalogCard.gameObject.AddComponent<NeoBrutalButtonEffect>();
            HorizontalLayoutGroup catHlg = catalogCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            ConfigureHRow(catHlg, 16, 16, 12f, TextAnchor.MiddleLeft);

            GameObject catCopy = new GameObject("Copy", typeof(RectTransform));
            catCopy.transform.SetParent(catalogCard.transform, false);
            LayoutElement catCopyLe = catCopy.AddComponent<LayoutElement>();
            catCopyLe.minWidth = 0f; catCopyLe.preferredWidth = 0f; catCopyLe.flexibleWidth = 1f;
            ConfigureVStack(catCopy.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 4f);

            CreateStitchText(catCopy.transform, "Eyebrow", "MARKERLESS AR", 12f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText);
            CreateStitchText(catCopy.transform, "Title", "Pilih Model Laptop", 24f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, -2f);
            CreateStitchText(catCopy.transform, "Detail", "8 model siap dieksplorasi di meja atau lantai", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.OnPopText);

            Image arrowSquare = CreateStitchBox(catalogCard.transform, "ArrowSquare", NeoColorRole.LightSurfaceFixed, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 0f);
            LayoutElement arrowSqLe = arrowSquare.gameObject.AddComponent<LayoutElement>();
            arrowSqLe.minWidth = 48f; arrowSqLe.preferredWidth = 48f;
            arrowSqLe.minHeight = 48f; arrowSqLe.preferredHeight = 48f;
            Image arrowIco = CreateStitchIcon(arrowSquare.transform, "arrow_forward", 22f, NeoColorRole.OnPopText, "Icon");
            arrowIco.rectTransform.anchorMin = arrowIco.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrowIco.rectTransform.sizeDelta = new Vector2(22f, 22f);

            // ACTION GRID (12-col split: 7 cols Scan Unit Mitra + 5 cols Panduan/Tentang stack)
            GameObject actionGrid = new GameObject("ActionGrid", typeof(RectTransform));
            actionGrid.transform.SetParent(content, false);
            LayoutElement gridLe = actionGrid.AddComponent<LayoutElement>();
            gridLe.minHeight = 176f; gridLe.preferredHeight = 176f;
            HorizontalLayoutGroup gridHlg = actionGrid.AddComponent<HorizontalLayoutGroup>();
            gridHlg.spacing = 12f;
            gridHlg.childControlWidth = true;
            gridHlg.childControlHeight = true;
            gridHlg.childForceExpandWidth = false;
            gridHlg.childForceExpandHeight = true;

            // Left 7-col card: Scan Unit Mitra (brand-blue)
            Image scanCard = CreateStitchBox(actionGrid.transform, "BtnScanMitra", NeoColorRole.PopBlue, StitchRadius.Lg, NeoColorRole.Outline, 4f);
            btnScanMitra = scanCard.gameObject.AddComponent<Button>();
            btnScanMitra.targetGraphic = scanCard;
            scanCard.gameObject.AddComponent<NeoBrutalButtonEffect>();
            LayoutElement scanLe = scanCard.gameObject.AddComponent<LayoutElement>();
            scanLe.minWidth = 0f; scanLe.preferredWidth = 0f; scanLe.flexibleWidth = 7f;
            ConfigureVStack(scanCard.gameObject.AddComponent<VerticalLayoutGroup>(), 16, 16, 16, 10f);

            GameObject scanIconRow = new GameObject("IconRow", typeof(RectTransform));
            scanIconRow.transform.SetParent(scanCard.transform, false);
            ConfigureHRow(scanIconRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 0f, TextAnchor.MiddleLeft);
            Image scanIconBox = CreateStitchBox(scanIconRow.transform, "QrBox", NeoColorRole.LightSurfaceFixed, StitchRadius.Sm, NeoColorRole.LightOutlineFixed, 0f);
            LayoutElement scanIconBoxLe = scanIconBox.gameObject.AddComponent<LayoutElement>();
            scanIconBoxLe.minWidth = 40f; scanIconBoxLe.preferredWidth = 40f;
            scanIconBoxLe.minHeight = 40f; scanIconBoxLe.preferredHeight = 40f;
            Image qrIco = CreateStitchIcon(scanIconBox.transform, "qr_code_scanner", 20f, NeoColorRole.OnPopText, "Icon");
            qrIco.rectTransform.anchorMin = qrIco.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            qrIco.rectTransform.sizeDelta = new Vector2(20f, 20f);

            GameObject scanSpacer = new GameObject("Spacer", typeof(RectTransform));
            scanSpacer.transform.SetParent(scanCard.transform, false);
            scanSpacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

            CreateStitchText(scanCard.transform, "Title", "Scan Unit Mitra", 20f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, -2f);
            CreateStitchText(scanCard.transform, "Detail", "Pindai penanda pada unit laptop mitra terdaftar", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.OnPopText);

            // Right 5-col stack: Panduan (brand-purple) & Tentang (brand-orange)
            GameObject rightCol = new GameObject("UtilityActions", typeof(RectTransform));
            rightCol.transform.SetParent(actionGrid.transform, false);
            LayoutElement rightLe = rightCol.AddComponent<LayoutElement>();
            rightLe.minWidth = 0f; rightLe.preferredWidth = 0f; rightLe.flexibleWidth = 5f;
            VerticalLayoutGroup rightVlg = rightCol.AddComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 12f;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandWidth = true;
            rightVlg.childForceExpandHeight = true;

            btnGuide = CreateStitchUtilityTile(rightCol.transform, "BtnGuide", "menu_book", "Panduan", NeoColorRole.PopPurple);
            btnAbout = CreateStitchUtilityTile(rightCol.transform, "BtnAbout", "info", "Tentang", NeoColorRole.PopOrange);

            // EXIT BUTTON (w-full min-h 48, rounded-md, light-surface, logout icon + "Keluar")
            Image quitImg = CreateStitchBox(content, "BtnQuit", NeoColorRole.SurfaceCard, StitchRadius.Md, NeoColorRole.Outline, 3f);
            btnQuit = quitImg.gameObject.AddComponent<Button>();
            btnQuit.targetGraphic = quitImg;
            quitImg.gameObject.AddComponent<NeoBrutalButtonEffect>();
            LayoutElement quitLe = quitImg.gameObject.AddComponent<LayoutElement>();
            quitLe.minHeight = 48f; quitLe.preferredHeight = 48f;
            HorizontalLayoutGroup quitHlg = quitImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            ConfigureHRow(quitHlg, 16, 10, 8f, TextAnchor.MiddleCenter);
            CreateStitchIcon(quitImg.transform, "logout", 18f, NeoColorRole.InkText, "Icon");
            CreateStitchText(quitImg.transform, "Label", "Keluar", 14f, TilikaUITheme.DisplayFont, NeoColorRole.InkText, TextAlignmentOptions.Center, 0f, wrap: false);

            // FOOTER DISCLAIMER (rounded-md, surface-container-low, 1px outline-variant)
            Image footerBox = CreateStitchBox(content, "FooterNote", NeoColorRole.SurfaceAlt, StitchRadius.Md, NeoColorRole.OutlineVariant, 0f, thin1pxBorder: true);
            ConfigureVStack(footerBox.gameObject.AddComponent<VerticalLayoutGroup>(), 12, 12, 12, 0f);
            CreateStitchText(footerBox.transform, "Disclaimer",
                "Media edukasi luring tanpa akun. Bukan layanan servis berbayar atau alat diagnosis kerusakan otomatis.",
                12f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText, TextAlignmentOptions.Center, 2f);

            return scrollPanel;
        }

        private static Button CreateStitchUtilityTile(Transform parent, string name, string iconName, string title, NeoColorRole fillRole)
        {
            Image card = CreateStitchBox(parent, name, fillRole, StitchRadius.Lg, NeoColorRole.Outline, 4f);
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            card.gameObject.AddComponent<NeoBrutalButtonEffect>();

            ConfigureVStack(card.gameObject.AddComponent<VerticalLayoutGroup>(), 12, 12, 12, 4f);
            GameObject iconRow = new GameObject("IconRow", typeof(RectTransform));
            iconRow.transform.SetParent(card.transform, false);
            ConfigureHRow(iconRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 0f, TextAnchor.MiddleLeft);
            CreateStitchIcon(iconRow.transform, iconName, 22f, NeoColorRole.OnPopText, "Icon");

            GameObject sp = new GameObject("Spacer", typeof(RectTransform));
            sp.transform.SetParent(card.transform, false);
            sp.AddComponent<LayoutElement>().flexibleHeight = 1f;

            CreateStitchText(card.transform, "Title", title, 16f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText);
            return btn;
        }

        private static void CreateFramedMascot(Transform parent, string mascotName, float size)
        {
            Image frame = CreateStitchBox(parent, "MascotFrame", NeoColorRole.LightSurfaceFixed, StitchRadius.Md, NeoColorRole.None, 0f);
            frame.raycastTarget = false;
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            LayoutElement frameLe = frame.gameObject.AddComponent<LayoutElement>();
            frameLe.minWidth = size; frameLe.preferredWidth = size;
            frameLe.minHeight = size; frameLe.preferredHeight = size;
            frameLe.flexibleWidth = 0f; frameLe.flexibleHeight = 0f;

            Image photo = CreatePanel(frame.transform, "Mascot", Color.white);
            photo.sprite = TilikaUITheme.GetMascot(mascotName);
            photo.preserveAspect = true;
            photo.raycastTarget = false;
            StretchFull(photo.rectTransform);

            // Crisp 2px border drawn on top of photo corners
            AddStitchBorder(frame.transform, StitchRadius.Md, NeoColorRole.LightOutlineFixed, thin1px: false, onTop: true);
        }

        // ---------------------------------------------------------
        // SCREEN 2: KATALOG LAPTOP (katalog_laptop_8_model/code.html)
        // ---------------------------------------------------------
        private static GameObject BuildStitchCatalogPanel(Transform parent, out Button btnBack)
        {
            Image panel = CreatePanel(parent, "CatalogPanel", Color.clear);
            StretchFull(panel.rectTransform);
            ConfigureVStack(panel.gameObject.AddComponent<VerticalLayoutGroup>(), 16, 16, 16, 12f);

            // Header: Green 48x48 Back Button + Surface Header Card ("Katalog Laptop" + Cyan "8 Model" pill)
            btnBack = CreateStitchScreenHeader(panel.transform, "Katalog Laptop", "8 Model");

            // Horizontal Filter Chips Row
            GameObject filterScroll = new GameObject("FilterScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            filterScroll.transform.SetParent(panel.transform, false);
            filterScroll.GetComponent<Image>().color = Color.clear;
            LayoutElement fLe = filterScroll.AddComponent<LayoutElement>();
            fLe.minHeight = 40f; fLe.preferredHeight = 40f;

            GameObject filterRow = new GameObject("FilterRow", typeof(RectTransform));
            filterRow.transform.SetParent(filterScroll.transform, false);
            RectTransform fRt = filterRow.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0.5f); fRt.anchorMax = new Vector2(0f, 0.5f); fRt.pivot = new Vector2(0f, 0.5f);
            fRt.sizeDelta = new Vector2(0f, 38f);
            ConfigureHRow(filterRow.AddComponent<HorizontalLayoutGroup>(), 0, 2, 8f, TextAnchor.MiddleLeft);
            filterRow.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect fSr = filterScroll.GetComponent<ScrollRect>();
            fSr.content = fRt; fSr.viewport = filterScroll.GetComponent<RectTransform>();
            fSr.horizontal = true; fSr.vertical = false;

            string[] filterLabels = { "Semua (8)", "Ultrabook", "Gaming", "Bisnis & Pelajar" };
            string[] filterKeys   = { "all", "ultrabook", "gaming", "bisnis" };
            Button[] filterButtons = new Button[filterLabels.Length];
            for (int i = 0; i < filterLabels.Length; i++)
            {
                bool active = i == 0;
                Image chip = CreateStitchBox(filterRow.transform, "Filter_" + filterKeys[i],
                    active ? NeoColorRole.PopYellow : NeoColorRole.SurfaceCard,
                    StitchRadius.Pill, NeoColorRole.Outline, 0f, thin1pxBorder: false);
                Button chipBtn = chip.gameObject.AddComponent<Button>();
                chipBtn.targetGraphic = chip;
                HorizontalLayoutGroup chHlg = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                ConfigureHRow(chHlg, 12, 6, 0f, TextAnchor.MiddleCenter);
                chip.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                LayoutElement chLe = chip.gameObject.AddComponent<LayoutElement>();
                chLe.minHeight = 36f; chLe.preferredHeight = 36f;

                CreateStitchText(chip.transform, "Label", filterLabels[i], 12f, TilikaUITheme.DisplayFont,
                    active ? NeoColorRole.OnPopText : NeoColorRole.InkText, TextAlignmentOptions.Center, 0f, wrap: false);
                filterButtons[i] = chipBtn;
            }

            // Catalog ScrollView
            GameObject scrollGo = new GameObject("CatalogScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(panel.transform, false);
            scrollGo.GetComponent<Image>().color = Color.clear;
            scrollGo.AddComponent<LayoutElement>().flexibleHeight = 1f;

            GameObject cardContainer = new GameObject("CardContainer", typeof(RectTransform));
            cardContainer.transform.SetParent(scrollGo.transform, false);
            RectTransform cardContainerRt = cardContainer.GetComponent<RectTransform>();
            cardContainerRt.anchorMin = new Vector2(0f, 1f); cardContainerRt.anchorMax = new Vector2(1f, 1f);
            cardContainerRt.pivot = new Vector2(0.5f, 1f); cardContainerRt.sizeDelta = Vector2.zero;
            ConfigureVStack(cardContainer.AddComponent<VerticalLayoutGroup>(), 0, 2, 16, 12f);
            cardContainer.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect catalogSr = scrollGo.GetComponent<ScrollRect>();
            catalogSr.content = cardContainerRt;
            catalogSr.viewport = scrollGo.GetComponent<RectTransform>();
            catalogSr.horizontal = false; catalogSr.vertical = true; catalogSr.scrollSensitivity = 35f;

            Button cardTemplate = CreateStitchCatalogCardTemplate(cardContainer.transform);
            cardTemplate.gameObject.SetActive(false);

            LaptopCatalogUI catalogUI = panel.gameObject.AddComponent<LaptopCatalogUI>();
            SerializedObject catSo = new SerializedObject(catalogUI);
            catSo.FindProperty("_catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LaptopCatalogSO>(CatalogPath);
            catSo.FindProperty("_cardContainer").objectReferenceValue = cardContainer.transform;
            catSo.FindProperty("_cardTemplateButton").objectReferenceValue = cardTemplate;

            SerializedProperty btnsProp = catSo.FindProperty("_filterButtons");
            btnsProp.arraySize = filterButtons.Length;
            for (int i = 0; i < filterButtons.Length; i++) btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = filterButtons[i];

            SerializedProperty keysProp = catSo.FindProperty("_filterKeys");
            keysProp.arraySize = filterKeys.Length;
            for (int i = 0; i < filterKeys.Length; i++) keysProp.GetArrayElementAtIndex(i).stringValue = filterKeys[i];
            catSo.ApplyModifiedPropertiesWithoutUndo();

            return panel.gameObject;
        }

        private static Button CreateStitchCatalogCardTemplate(Transform parent)
        {
            Image card = CreateStitchBox(parent, "LaptopCardTemplate", NeoColorRole.SurfaceCard, StitchRadius.Lg, NeoColorRole.Outline, 3f);
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            card.gameObject.AddComponent<NeoBrutalButtonEffect>();

            HorizontalLayoutGroup row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            ConfigureHRow(row, 16, 16, 12f, TextAnchor.MiddleLeft);

            // Left Copy Column
            GameObject copy = new GameObject("Copy", typeof(RectTransform));
            copy.transform.SetParent(card.transform, false);
            LayoutElement copyLe = copy.AddComponent<LayoutElement>();
            copyLe.minWidth = 0f; copyLe.preferredWidth = 0f; copyLe.flexibleWidth = 1f;
            ConfigureVStack(copy.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 4f);

            // Category Pill Badge Row
            GameObject badgeRow = new GameObject("BadgeRow", typeof(RectTransform));
            badgeRow.transform.SetParent(copy.transform, false);
            ConfigureHRow(badgeRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 6f, TextAnchor.MiddleLeft);
            Image badge = CreateStitchBox(badgeRow.transform, "CategoryBadge", NeoColorRole.PopCyan, StitchRadius.Pill, NeoColorRole.LightOutlineFixed, 0f, thin1pxBorder: true);
            ConfigureHRow(badge.gameObject.AddComponent<HorizontalLayoutGroup>(), 8, 3, 0f, TextAnchor.MiddleCenter);
            badge.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            badge.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            CreateStitchText(badge.transform, "BadgeText", "Ultrabook", 11f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);

            CreateStitchText(copy.transform, "TitleText", "MacBook Air M4 13\"", 16f, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            CreateStitchText(copy.transform, "SubtitleText", "Apple M4 • 16GB • 512GB SSD", 12f, TilikaUITheme.MonoFont, NeoColorRole.PrimaryText);
            CreateStitchText(copy.transform, "SpecsText", "Pendingin pasif fanless, baterai 53,8 Wh.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText, TextAlignmentOptions.Left, 2f);

            // Right Yellow "AR ->" Button (min-h 48, rounded-md, 2px border, 0 2px 0 shadow)
            Image arBtnImg = CreateStitchBox(card.transform, "BtnOpenAR", NeoColorRole.PopYellow, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 2f);
            Button arBtn = arBtnImg.gameObject.AddComponent<Button>();
            arBtn.targetGraphic = arBtnImg;
            LayoutElement arLe = arBtnImg.gameObject.AddComponent<LayoutElement>();
            arLe.minWidth = 68f; arLe.preferredWidth = 68f;
            arLe.minHeight = 48f; arLe.preferredHeight = 48f;
            arLe.flexibleWidth = 0f;
            ConfigureHRow(arBtnImg.gameObject.AddComponent<HorizontalLayoutGroup>(), 10, 8, 4f, TextAnchor.MiddleCenter);
            CreateStitchText(arBtnImg.transform, "Label", "AR", 14f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
            CreateStitchIcon(arBtnImg.transform, "arrow_forward", 16f, NeoColorRole.OnPopText, "Icon");

            return btn;
        }

        // ---------------------------------------------------------
        // SCREEN 3: PANDUAN PENGGUNA (panduan_pengguna/code.html)
        // ---------------------------------------------------------
        private static GameObject BuildStitchGuidePanel(Transform parent, out Button btnBack)
        {
            GameObject panel = CreateInfoScrollScreen(parent, "GuidePanel", "Panduan Pengguna", out Transform content, out btnBack);

            // Purple Hero Card
            Image hero = CreateStitchBox(content, "GuideHero", NeoColorRole.PopPurple, StitchRadius.Lg, NeoColorRole.LightOutlineFixed, 4f);
            ConfigureHRow(hero.gameObject.AddComponent<HorizontalLayoutGroup>(), 16, 16, 12f, TextAnchor.MiddleLeft);

            GameObject copy = new GameObject("Copy", typeof(RectTransform));
            copy.transform.SetParent(hero.transform, false);
            LayoutElement cLe = copy.AddComponent<LayoutElement>();
            cLe.minWidth = 0f; cLe.preferredWidth = 0f; cLe.flexibleWidth = 1f;
            ConfigureVStack(copy.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 4f);
            CreateStitchText(copy.transform, "Title", "Eksplorasi Laptop", 20f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText);
            CreateStitchText(copy.transform, "Desc", "Pilih model virtual atau pindai unit laptop mitra secara offline.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, 2f);

            CreateFramedMascot(hero.transform, "StitchCatLaptop", 108f);

            // Step Cards
            Transform s1 = CreateStitchElevatedCard(content, "CardMarkerless", "1. Mulai Markerless AR", 12f);
            CreateStitchStepRow(s1, "1", NeoColorRole.PopCyan, "Pilih salah satu dari 8 model laptop di menu Katalog Laptop.");
            CreateStitchStepRow(s1, "2", NeoColorRole.PopCyan, "Arahkan kamera ke meja atau lantai datar bercahaya cukup, lalu ketuk bidang atau tekan Taruh di Depan.");

            Transform s2 = CreateStitchElevatedCard(content, "CardExploded", "2. Kontrol 3D & Exploded View", 12f);
            CreateStitchStepRow(s2, "3", NeoColorRole.PopYellow, "Ketuk Buka Komponen untuk memisahkan lapisan internal laptop (Exploded View).");
            CreateStitchStepRow(s2, "4", NeoColorRole.PopYellow, "Geser 1 jari untuk memutar objek, cubit 2 jari untuk zoom, dan ketuk komponen untuk membuka info serta rujukan.");

            Transform s3 = CreateStitchElevatedCard(content, "CardMitra", "3. Scan Unit Mitra", 12f);
            CreateStitchStepRow(s3, "5", NeoColorRole.PopBlue, "Arahkan kamera ke stiker penanda terdaftar pada unit laptop mitra untuk memunculkan komponen 3D.");

            return panel;
        }

        // ---------------------------------------------------------
        // SCREEN 4: TENTANG TILIKA (tentang_tilika/code.html)
        // ---------------------------------------------------------
        private static GameObject BuildStitchAboutPanel(Transform parent, out Button btnBack)
        {
            GameObject panel = CreateInfoScrollScreen(parent, "AboutPanel", "Tentang Tilika", out Transform content, out btnBack);

            // Orange Hero Card
            Image hero = CreateStitchBox(content, "AboutHero", NeoColorRole.PopOrange, StitchRadius.Lg, NeoColorRole.LightOutlineFixed, 4f);
            ConfigureHRow(hero.gameObject.AddComponent<HorizontalLayoutGroup>(), 16, 16, 12f, TextAnchor.MiddleLeft);

            GameObject copy = new GameObject("Copy", typeof(RectTransform));
            copy.transform.SetParent(hero.transform, false);
            LayoutElement cLe = copy.AddComponent<LayoutElement>();
            cLe.minWidth = 0f; cLe.preferredWidth = 0f; cLe.flexibleWidth = 1f;
            ConfigureVStack(copy.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 4f);
            CreateStitchText(copy.transform, "Title", "Tilika AR", 24f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText);
            CreateStitchText(copy.transform, "Desc", "Media edukasi pengenalan komponen internal laptop berbasis Markerless AR.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, 2f);

            CreateFramedMascot(hero.transform, "StitchCatRam", 108f);

            Transform c1 = CreateStitchElevatedCard(content, "CardTarget", "Tujuan & Sasaran", 4f, titleSize: 16f);
            CreateStitchText(c1, "Body", "Membantu mahasiswa IT/Informatika, siswa SMK, teknisi pemula, masyarakat umum, serta mitra riset memahami struktur dan perawatan 8 komponen laptop secara interaktif tanpa unit fisik.", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText, TextAlignmentOptions.Left, 3f);

            Transform c2 = CreateStitchElevatedCard(content, "CardTech", "Teknologi Pengembangan", 4f, titleSize: 16f);
            CreateStitchText(c2, "Body", "Aplikasi Android berbasis Unity AR Foundation dan Google ARCore (Markerless & Tracked Image), dikembangkan menggunakan metode MDLC.", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText, TextAlignmentOptions.Left, 3f);

            Transform c3 = CreateStitchElevatedCard(content, "CardResearcher", "Peneliti", 4f, titleSize: 16f);
            CreateStitchText(c3, "Name", "Sajudin Ma'ruf", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText);
            CreateStitchText(c3, "NPM", "NPM 2314372028", 12f, TilikaUITheme.MonoFont, NeoColorRole.PrimaryText);

            Transform c4 = CreateStitchElevatedCard(content, "CardOffline", "Sifat Edukatif & Luring", 4f, titleSize: 16f, bgRole: NeoColorRole.SurfaceAlt);
            CreateStitchText(c4, "Body", "Tilika berjalan offline tanpa akun/login atau server backend. Internet hanya digunakan saat membuka tautan rujukan luar. Ciri kerusakan bersifat deskriptif—bukan alat diagnosis otomatis atau layanan servis berbayar.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText, TextAlignmentOptions.Left, 3f);

            return panel;
        }

        // ---------------------------------------------------------
        // SHARED SUB-SCREEN HELPERS
        // ---------------------------------------------------------
        private static Button CreateStitchScreenHeader(Transform parent, string title, string trailingBadge = null)
        {
            GameObject header = new GameObject("Header", typeof(RectTransform));
            header.transform.SetParent(parent, false);
            ConfigureHRow(header.AddComponent<HorizontalLayoutGroup>(), 0, 0, 12f, TextAnchor.MiddleLeft);

            Button back = CreateStitchIconButton(header.transform, "BtnBack", "arrow_back", NeoColorRole.PopGreen, NeoColorRole.OnPopText, 48f, 22f, NeoColorRole.LightOutlineFixed, 3f);

            Image titleBox = CreateStitchBox(header.transform, "TitleBox", NeoColorRole.SurfaceCard, StitchRadius.Md, NeoColorRole.Outline, 3f);
            LayoutElement tbLe = titleBox.gameObject.AddComponent<LayoutElement>();
            tbLe.minWidth = 0f; tbLe.preferredWidth = 0f; tbLe.flexibleWidth = 1f;
            tbLe.minHeight = 48f; tbLe.preferredHeight = 48f;
            ConfigureHRow(titleBox.gameObject.AddComponent<HorizontalLayoutGroup>(), 16, 8, 8f, TextAnchor.MiddleLeft);

            TMP_Text h1 = CreateStitchText(titleBox.transform, "Title", title, 20f, TilikaUITheme.DisplayFont, NeoColorRole.InkText, TextAlignmentOptions.MidlineLeft, 0f, wrap: false);
            h1.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            if (!string.IsNullOrEmpty(trailingBadge))
            {
                CreateStitchPill(titleBox.transform, "CountBadge", trailingBadge, null,
                    NeoColorRole.PopCyan, NeoColorRole.OnPopText, NeoColorRole.OnPopText,
                    NeoColorRole.LightOutlineFixed, thin1pxBorder: true, height: 24f, fontSize: 12f, padX: 8);
            }

            return back;
        }

        private static GameObject CreateVerticalScrollScreen(Transform parent, string name, out Transform content, int padX, int padTop, int padBottom, float spacing)
        {
            GameObject root = CreatePanel(parent, name, Color.clear).gameObject;
            StretchFull(root.GetComponent<RectTransform>());

            GameObject scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(root.transform, false);
            scrollGo.GetComponent<Image>().color = Color.clear;
            StretchFull(scrollGo.GetComponent<RectTransform>());

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform rt = contentGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = Vector2.zero;
            ConfigureVStack(contentGo.AddComponent<VerticalLayoutGroup>(), padX, padTop, padBottom, spacing);
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = rt; sr.viewport = scrollGo.GetComponent<RectTransform>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;

            content = contentGo.transform;
            return root;
        }

        private static GameObject CreateInfoScrollScreen(Transform parent, string name, string title, out Transform content, out Button btnBack)
        {
            Image panel = CreatePanel(parent, name, Color.clear);
            StretchFull(panel.rectTransform);
            ConfigureVStack(panel.gameObject.AddComponent<VerticalLayoutGroup>(), 16, 16, 12, 12f);

            btnBack = CreateStitchScreenHeader(panel.transform, title);

            GameObject scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(panel.transform, false);
            scrollGo.GetComponent<Image>().color = Color.clear;
            scrollGo.AddComponent<LayoutElement>().flexibleHeight = 1f;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform rt = contentGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = Vector2.zero;
            ConfigureVStack(contentGo.AddComponent<VerticalLayoutGroup>(), 0, 2, 28, 12f);
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = rt; sr.viewport = scrollGo.GetComponent<RectTransform>();
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 35f;

            content = contentGo.transform;
            return panel.gameObject;
        }

        private static Transform CreateStitchElevatedCard(Transform parent, string name, string heading, float spacing, float titleSize = 20f, NeoColorRole bgRole = NeoColorRole.SurfaceCard)
        {
            Image card = CreateStitchBox(parent, name, bgRole, StitchRadius.Lg, NeoColorRole.Outline, 3f);
            ConfigureVStack(card.gameObject.AddComponent<VerticalLayoutGroup>(), 16, 16, 16, spacing);
            CreateStitchText(card.transform, "Heading", heading, titleSize, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            return card.transform;
        }

        private static void CreateStitchStepRow(Transform parent, string number, NeoColorRole badgeRole, string text)
        {
            GameObject row = new GameObject("Step" + number, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            ConfigureHRow(row.AddComponent<HorizontalLayoutGroup>(), 0, 0, 12f, TextAnchor.UpperLeft);

            Image badge = CreateStitchBox(row.transform, "NumBadge", badgeRole, StitchRadius.Sm, NeoColorRole.LightOutlineFixed, 2f);
            LayoutElement bLe = badge.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 32f; bLe.preferredWidth = 32f;
            bLe.minHeight = 32f; bLe.preferredHeight = 32f;
            bLe.flexibleWidth = 0f;
            TMP_Text num = CreateStitchText(badge.transform, "Num", number, 12f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
            StretchFull(num.rectTransform);

            TMP_Text body = CreateStitchText(row.transform, "Text", text, 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText, TextAlignmentOptions.Left, 3f);
            LayoutElement tLe = body.gameObject.AddComponent<LayoutElement>();
            tLe.minWidth = 0f; tLe.preferredWidth = 0f; tLe.flexibleWidth = 1f;
        }
    }
}
