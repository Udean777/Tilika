using Tilika.AR;
using Tilika.Interaction;
using Tilika.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.Editor
{
    public static partial class TilikaProjectBuilder
    {
        // ---------------------------------------------------------
        // SCREENS 5, 6, 7: AR MARKERLESS, SCAN MITRA & INFO MODAL
        // ---------------------------------------------------------
        private static void BuildARHudCanvas(
            PlanePlacementController placementCtrl,
            MitraScanController mitraCtrl,
            ObjectTransformGesture gestureCtrl,
            ComponentRaycaster raycaster,
            ARAvailabilityMonitor availabilityMonitor,
            bool isMitraMode)
        {
            Canvas canvas = CreateStitchMobileCanvas("ARHudCanvas");

            // Keep Android Status Bar & Navigation Bar visible with dark HUD styling over AR camera
            AndroidSystemBarsController sysBars = canvas.gameObject.AddComponent<AndroidSystemBarsController>();
            SerializedObject sbSo = new SerializedObject(sysBars);
            sbSo.FindProperty("_forceDarkHudStyle").boolValue = true;
            sbSo.ApplyModifiedPropertiesWithoutUndo();

            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform, "SafeAreaRoot");

            // TOP HEADER CONTAINER (px-16 pt-20 gap-8)
            GameObject topGroup = new GameObject("TopHudGroup", typeof(RectTransform));
            topGroup.transform.SetParent(safeRoot, false);
            RectTransform topRt = topGroup.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = Vector2.zero;
            topRt.sizeDelta = Vector2.zero;
            ConfigureVStack(topGroup.AddComponent<VerticalLayoutGroup>(), 16, 20, 0, 8f);
            topGroup.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Row 1: Back Button (Coral for Markerless, Blue for Mitra) + Dark Hint Card w/ Mascot Avatar
            GameObject topRow1 = new GameObject("TopRow", typeof(RectTransform));
            topRow1.transform.SetParent(topGroup.transform, false);
            ConfigureHRow(topRow1.AddComponent<HorizontalLayoutGroup>(), 0, 0, 8f, TextAnchor.UpperLeft);

            Button btnBack = CreateStitchIconButton(
                topRow1.transform,
                "BtnBack",
                "arrow_back",
                isMitraMode ? NeoColorRole.PopBlue : NeoColorRole.PopRed,
                NeoColorRole.OnPopText,
                48f,
                22f,
                NeoColorRole.LightOutlineFixed,
                3f);

            Image hintBox = CreateStitchBox(topRow1.transform, "HintCard", NeoColorRole.HudBar, StitchRadius.Md, NeoColorRole.HudOutline, 3f);
            hintBox.raycastTarget = false;
            LayoutElement hintLe = hintBox.gameObject.AddComponent<LayoutElement>();
            hintLe.minWidth = 0f; hintLe.preferredWidth = 0f; hintLe.flexibleWidth = 1f;
            hintLe.minHeight = 48f;
            ConfigureHRow(hintBox.gameObject.AddComponent<HorizontalLayoutGroup>(), 10, 8, 8f, TextAnchor.MiddleLeft);

            // 36x36 Mascot Avatar
            Image avatarFrame = CreateStitchBox(hintBox.transform, "MascotAvatar", NeoColorRole.PopCyan, StitchRadius.Sm, NeoColorRole.None, 0f);
            avatarFrame.raycastTarget = false;
            avatarFrame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            LayoutElement avLe = avatarFrame.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 36f; avLe.preferredWidth = 36f;
            avLe.minHeight = 36f; avLe.preferredHeight = 36f;
            Image avPhoto = CreatePanel(avatarFrame.transform, "Photo", Color.white);
            avPhoto.sprite = TilikaUITheme.GetMascot("StitchCatLaptop");
            avPhoto.preserveAspect = true;
            avPhoto.raycastTarget = false;
            StretchFull(avPhoto.rectTransform);
            AddStitchBorder(avatarFrame.transform, StitchRadius.Sm, NeoColorRole.HudOutline, thin1px: true, onTop: true);

            TMP_Text statusText = CreateStitchText(
                hintBox.transform,
                "StatusBanner",
                isMitraMode
                    ? "Arahkan kamera ke stiker penanda resmi pada unit laptop mitra terdaftar."
                    : "Gerakkan kamera ke meja/lantai datar, atau tekan Taruh di Depan.",
                12f,
                TilikaUITheme.BodyMediumFont,
                NeoColorRole.OnHudText,
                TextAlignmentOptions.MidlineLeft,
                2f);
            LayoutElement stLe = statusText.gameObject.AddComponent<LayoutElement>();
            stLe.minWidth = 0f; stLe.preferredWidth = 0f; stLe.flexibleWidth = 1f;

            // Row 2: Two Status Pills (left & right)
            GameObject topRow2 = new GameObject("StatusPillsRow", typeof(RectTransform));
            topRow2.transform.SetParent(topGroup.transform, false);
            ConfigureHRow(topRow2.AddComponent<HorizontalLayoutGroup>(), 0, 0, 8f, TextAnchor.MiddleLeft);

            TMP_Text activeLaptopPillText = null;
            TMP_Text planeStatusPillText = null;

            if (isMitraMode)
            {
                CreateStitchPill(topRow2.transform, "TrackedPill", "AR Tracked Image", "center_focus_strong",
                    NeoColorRole.HudBar, NeoColorRole.PopCyan, NeoColorRole.PopCyan,
                    NeoColorRole.HudOutline, thin1pxBorder: true, height: 28f, fontSize: 12f, padX: 12);

                CreateFlexibleSpacer(topRow2.transform, "Spacer");

                CreateStitchPill(topRow2.transform, "OfflinePill", "Database Luring", "offline_pin",
                    NeoColorRole.HudBar, NeoColorRole.PopGreen, NeoColorRole.PopGreen,
                    NeoColorRole.HudOutline, thin1pxBorder: true, height: 28f, fontSize: 12f, padX: 12);
            }
            else
            {
                GameObject laptopPill = CreateStitchPill(topRow2.transform, "ActiveLaptopPill", "MacBook Air M4 13\"", "laptop_mac",
                    NeoColorRole.HudBar, NeoColorRole.OnHudText, NeoColorRole.PopCyan,
                    NeoColorRole.HudOutline, thin1pxBorder: true, height: 28f, fontSize: 12f, padX: 12);
                activeLaptopPillText = laptopPill.transform.Find("Label")?.GetComponent<TMP_Text>();

                CreateFlexibleSpacer(topRow2.transform, "Spacer");

                GameObject planePill = CreateStitchPill(topRow2.transform, "PlaneStatusPill", "Mencari Bidang...", "grid_on",
                    NeoColorRole.HudBar, NeoColorRole.PopGreen, NeoColorRole.PopGreen,
                    NeoColorRole.HudOutline, thin1pxBorder: true, height: 28f, fontSize: 12f, padX: 12);
                planeStatusPillText = planePill.transform.Find("Label")?.GetComponent<TMP_Text>();
            }

            // CENTER RETICLE (Scan Unit Mitra only)
            GameObject mitraReticle = null;
            if (isMitraMode)
            {
                mitraReticle = CreateMitraScanReticle(safeRoot);
            }

            // BOTTOM FOOTER CONTAINER
            GameObject bottomGroup = new GameObject("BottomHudGroup", typeof(RectTransform));
            bottomGroup.transform.SetParent(safeRoot, false);
            RectTransform botRt = bottomGroup.GetComponent<RectTransform>();
            botRt.anchorMin = new Vector2(0f, 0f);
            botRt.anchorMax = new Vector2(1f, 0f);
            botRt.pivot = new Vector2(0.5f, 0f);
            botRt.anchoredPosition = Vector2.zero;
            botRt.sizeDelta = Vector2.zero;
            ConfigureVStack(bottomGroup.AddComponent<VerticalLayoutGroup>(), 16, 0, 20, 8f);
            bottomGroup.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Button btnExplode;
            TMP_Text explodeLabel;
            Button btnMove = null;
            TMP_Text moveLabel = null;
            Button btnReset = null;
            TMP_Text resetLabel = null;
            GameObject mitraActionContainer = null;

            if (isMitraMode)
            {
                // Dark Info Card at bottom (scan_unit_mitra_ar/code.html)
                Image footerCard = CreateStitchBox(bottomGroup.transform, "MitraFooterCard", NeoColorRole.HudBar, StitchRadius.Lg, NeoColorRole.HudOutline, 4f);
                ConfigureVStack(footerCard.gameObject.AddComponent<VerticalLayoutGroup>(), 16, 16, 16, 8f);

                GameObject hdrRow = new GameObject("FooterHeader", typeof(RectTransform));
                hdrRow.transform.SetParent(footerCard.transform, false);
                ConfigureHRow(hdrRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 12f, TextAnchor.MiddleLeft);

                TMP_Text fTitle = CreateStitchText(hdrRow.transform, "Title", "Pemindaian Unit Mitra Riset", 16f, TilikaUITheme.DisplayFont, NeoColorRole.OnHudText);
                fTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                // Compact Explode Action button (visible once mitra unit is detected)
                btnExplode = CreateStitchDockButton(hdrRow.transform, "BtnExplodedView", "Buka Komponen", "layers", NeoColorRole.PopYellow, out explodeLabel, horizontalCompact: true);
                mitraActionContainer = btnExplode.gameObject;
                mitraActionContainer.SetActive(false);

                CreateStitchText(footerCard.transform, "Desc",
                    "Setelah penanda terdeteksi, overlay komponen 3D dan modal informasi interaktif akan muncul langsung di atas unit laptop mitra.",
                    12f, TilikaUITheme.BodyMediumFont, NeoColorRole.HudMuted, TextAlignmentOptions.Left, 2f);
            }
            else
            {
                // Gesture Hint Pills Row ("1 Jari Putar" & "2 Jari Zoom")
                GameObject gestureRow = new GameObject("GesturePills", typeof(RectTransform));
                gestureRow.transform.SetParent(bottomGroup.transform, false);
                ConfigureHRow(gestureRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 12f, TextAnchor.MiddleCenter);
                CreateFlexibleSpacer(gestureRow.transform, "LeftSp");
                CreateStitchPill(gestureRow.transform, "RotateHint", "1 Jari Putar", "swipe",
                    NeoColorRole.HudBar, NeoColorRole.OnHudText, NeoColorRole.PopYellow,
                    NeoColorRole.HudOutline, thin1pxBorder: true, height: 26f, fontSize: 12f, padX: 12);
                CreateStitchPill(gestureRow.transform, "ZoomHint", "2 Jari Zoom", "pinch",
                    NeoColorRole.HudBar, NeoColorRole.OnHudText, NeoColorRole.PopCyan,
                    NeoColorRole.HudOutline, thin1pxBorder: true, height: 26f, fontSize: 12f, padX: 12);
                CreateFlexibleSpacer(gestureRow.transform, "RightSp");

                // 3-Column Dark Action Dock (ar_markerless_view/code.html)
                Image dock = CreateStitchBox(bottomGroup.transform, "BottomDock", NeoColorRole.HudBar, StitchRadius.Lg, NeoColorRole.HudOutline, 4f);
                HorizontalLayoutGroup dockHlg = dock.gameObject.AddComponent<HorizontalLayoutGroup>();
                dockHlg.padding = new RectOffset(8, 8, 8, 8);
                dockHlg.spacing = 8f;
                dockHlg.childControlWidth = true;
                dockHlg.childControlHeight = true;
                dockHlg.childForceExpandWidth = true;
                dockHlg.childForceExpandHeight = true;

                btnExplode = CreateStitchDockButton(dock.transform, "BtnExplodedView", "Buka Komponen", "layers", NeoColorRole.PopYellow, out explodeLabel);
                btnMove    = CreateStitchDockButton(dock.transform, "BtnMovePosition", "Pindah",        "open_with", NeoColorRole.PopGreen, out moveLabel);
                btnReset   = CreateStitchDockButton(dock.transform, "BtnResetPosition", "Taruh di Depan", "restart_alt", NeoColorRole.PopBlue, out resetLabel);
            }

            // Tabbed Bottom-Sheet Component Info Modal (modal_info_komponen/code.html)
            ComponentInfoModal infoModal = CreateComponentInfoModal(canvas.transform);

            // AR Availability / Permission Overlay
            CreateARAvailabilityOverlay(
                canvas.transform,
                out GameObject availOverlay,
                out TMP_Text availTitle,
                out TMP_Text availMessage,
                out Button availActionBtn,
                out TMP_Text availActionLabel,
                out Button availBackBtn);

            // Wire ARHudController
            ARHudController hud = canvas.gameObject.AddComponent<ARHudController>();
            SerializedObject hSo = new SerializedObject(hud);
            hSo.FindProperty("_placementController").objectReferenceValue = placementCtrl;
            hSo.FindProperty("_mitraScanController").objectReferenceValue = mitraCtrl;
            hSo.FindProperty("_transformGesture").objectReferenceValue = gestureCtrl;
            hSo.FindProperty("_componentRaycaster").objectReferenceValue = raycaster;
            hSo.FindProperty("_availabilityMonitor").objectReferenceValue = availabilityMonitor;
            hSo.FindProperty("_topHudGroup").objectReferenceValue = topGroup;
            hSo.FindProperty("_bottomHudGroup").objectReferenceValue = bottomGroup;
            hSo.FindProperty("_statusBannerText").objectReferenceValue = statusText;
            hSo.FindProperty("_activeLaptopPillText").objectReferenceValue = activeLaptopPillText;
            hSo.FindProperty("_planeStatusPillText").objectReferenceValue = planeStatusPillText;
            hSo.FindProperty("_mitraReticleOverlay").objectReferenceValue = mitraReticle;
            hSo.FindProperty("_mitraActionContainer").objectReferenceValue = mitraActionContainer;
            hSo.FindProperty("_explodedViewButton").objectReferenceValue = btnExplode;
            hSo.FindProperty("_explodedButtonLabel").objectReferenceValue = explodeLabel;
            hSo.FindProperty("_movePositionButton").objectReferenceValue = btnMove;
            hSo.FindProperty("_moveButtonLabel").objectReferenceValue = moveLabel;
            hSo.FindProperty("_resetPositionButton").objectReferenceValue = btnReset;
            hSo.FindProperty("_resetButtonLabel").objectReferenceValue = resetLabel;
            hSo.FindProperty("_backToMenuButton").objectReferenceValue = btnBack;
            hSo.FindProperty("_infoModal").objectReferenceValue = infoModal;
            hSo.FindProperty("_availabilityOverlay").objectReferenceValue = availOverlay;
            hSo.FindProperty("_availabilityTitleText").objectReferenceValue = availTitle;
            hSo.FindProperty("_availabilityMessageText").objectReferenceValue = availMessage;
            hSo.FindProperty("_availabilityActionButton").objectReferenceValue = availActionBtn;
            hSo.FindProperty("_availabilityActionLabel").objectReferenceValue = availActionLabel;
            hSo.FindProperty("_availabilityBackButton").objectReferenceValue = availBackBtn;
            hSo.FindProperty("_isMitraScanMode").boolValue = isMitraMode;
            hSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateMitraScanReticle(Transform parent)
        {
            Image box = CreateStitchBox(parent, "MitraScanReticle", NeoColorRole.HudSurfaceTranslucent, StitchRadius.Lg, NeoColorRole.None, 0f);
            box.raycastTarget = false;
            RectTransform rt = box.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(256f, 256f);
            rt.anchoredPosition = Vector2.zero;

            // Dashed Cyan Border Overlay
            Image dashed = CreatePanel(box.transform, "DashedBorder", NeoThemeManager.PopCyan);
            dashed.sprite = TilikaUITheme.DashedReticleSprite;
            dashed.raycastTarget = false;
            StretchFull(dashed.rectTransform);
            dashed.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            VerticalLayoutGroup vlg = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 16, 16);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject qrRow = new GameObject("QrRow", typeof(RectTransform));
            qrRow.transform.SetParent(box.transform, false);
            ConfigureHRow(qrRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 0f, TextAnchor.MiddleCenter);
            CreateFlexibleSpacer(qrRow.transform, "L");
            CreateStitchIcon(qrRow.transform, "qr_code_2", 38f, NeoColorRole.PopCyan, "QrIcon");
            CreateFlexibleSpacer(qrRow.transform, "R");

            CreateStitchText(box.transform, "ScanStatus", "Sejajarkan Penanda", 14f, TilikaUITheme.DisplayFont, NeoColorRole.OnHudText, TextAlignmentOptions.Center);
            CreateStitchText(box.transform, "ScanHint", "Jarak ideal 20–40 cm dengan cahaya ruangan cukup", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.OnHudText, TextAlignmentOptions.Center, 2f);

            return box.gameObject;
        }

        private static Button CreateStitchDockButton(
            Transform parent,
            string name,
            string label,
            string iconName,
            NeoColorRole fillRole,
            out TMP_Text labelOut,
            bool horizontalCompact = false)
        {
            Image img = CreateStitchBox(parent, name, fillRole, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 0f);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.disabledColor = new Color(0.88f, 0.88f, 0.88f, 0.72f);
            btn.colors = cb;
            img.gameObject.AddComponent<NeoBrutalButtonEffect>();

            if (horizontalCompact)
            {
                ConfigureHRow(img.gameObject.AddComponent<HorizontalLayoutGroup>(), 10, 6, 4f, TextAnchor.MiddleCenter);
                img.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 32f; le.preferredHeight = 32f;
                CreateStitchIcon(img.transform, iconName, 14f, NeoColorRole.OnPopText, "Icon");
                labelOut = CreateStitchText(img.transform, "Label", label, 12f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
                return btn;
            }

            LayoutElement dockLe = img.gameObject.AddComponent<LayoutElement>();
            dockLe.minHeight = 56f; dockLe.preferredHeight = 56f;
            dockLe.flexibleWidth = 1f;

            VerticalLayoutGroup vlg = img.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 4, 6, 6);
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            CreateStitchIcon(img.transform, iconName, 18f, NeoColorRole.OnPopText, "Icon");
            labelOut = CreateStitchText(img.transform, "Label", label, 11.5f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
            return btn;
        }

        // ---------------------------------------------------------
        // SCREEN 6: MODAL INFO KOMPONEN (modal_info_komponen/code.html)
        // ---------------------------------------------------------
        private static ComponentInfoModal CreateComponentInfoModal(Transform canvasRoot)
        {
            Image scrim = CreatePanel(canvasRoot, "ComponentInfoModal", new Color(0.078f, 0.094f, 0.114f, 0.72f));
            StretchFull(scrim.rectTransform);
            RectTransform modalSafe = CreateSafeAreaRoot(scrim.transform, "ModalSafeArea");

            // Bottom-aligned column: Spacer -> Component Pills Strip -> Bottom Sheet
            VerticalLayoutGroup rootVlg = modalSafe.gameObject.AddComponent<VerticalLayoutGroup>();
            rootVlg.padding = new RectOffset(0, 0, 12, 0);
            rootVlg.spacing = 8f;
            rootVlg.childAlignment = TextAnchor.LowerCenter;
            rootVlg.childControlWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childForceExpandHeight = false;

            GameObject topSpacer = new GameObject("TopSpacer", typeof(RectTransform));
            topSpacer.transform.SetParent(modalSafe, false);
            topSpacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // Horizontal Scrollable Component Quick-Switcher Pills
            GameObject pillScroll = new GameObject("ComponentPillsScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            pillScroll.transform.SetParent(modalSafe, false);
            pillScroll.GetComponent<Image>().color = Color.clear;
            LayoutElement psLe = pillScroll.AddComponent<LayoutElement>();
            psLe.minHeight = 36f; psLe.preferredHeight = 36f;

            GameObject pillRow = new GameObject("PillRow", typeof(RectTransform));
            pillRow.transform.SetParent(pillScroll.transform, false);
            RectTransform prRt = pillRow.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0f, 0.5f); prRt.anchorMax = new Vector2(0f, 0.5f); prRt.pivot = new Vector2(0f, 0.5f);
            prRt.sizeDelta = new Vector2(0f, 34f);
            ConfigureHRow(pillRow.AddComponent<HorizontalLayoutGroup>(), 16, 2, 6f, TextAnchor.MiddleLeft);
            pillRow.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect psSr = pillScroll.GetComponent<ScrollRect>();
            psSr.content = prRt; psSr.viewport = pillScroll.GetComponent<RectTransform>();
            psSr.horizontal = true; psSr.vertical = false;

            string[] pillIds    = { "LCD", "Processor", "RAM", "Storage", "Battery", "Mainboard", "Cooling", "KeyboardIO" };
            string[] pillLabels = { "Layar / LCD", "CPU", "RAM", "SSD", "Baterai", "Mainboard", "Pendingin", "Keyboard & I/O" };
            Button[] pillButtons = new Button[pillIds.Length];
            for (int i = 0; i < pillIds.Length; i++)
            {
                bool active = i == 0;
                Image pImg = CreateStitchBox(pillRow.transform, "Pill_" + pillIds[i],
                    active ? NeoColorRole.PopYellow : NeoColorRole.HudBar,
                    StitchRadius.Pill,
                    active ? NeoColorRole.LightOutlineFixed : NeoColorRole.HudOutline,
                    0f, thin1pxBorder: !active);
                Button pBtn = pImg.gameObject.AddComponent<Button>();
                pBtn.targetGraphic = pImg;
                ConfigureHRow(pImg.gameObject.AddComponent<HorizontalLayoutGroup>(), 12, 4, 0f, TextAnchor.MiddleCenter);
                pImg.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                pImg.gameObject.AddComponent<LayoutElement>().minHeight = 32f;

                CreateStitchText(pImg.transform, "Label", pillLabels[i], 12f, TilikaUITheme.DisplayFont,
                    active ? NeoColorRole.OnPopText : NeoColorRole.OnHudText, TextAlignmentOptions.Center, 0f, wrap: false);
                pillButtons[i] = pBtn;
            }

            // BOTTOM SHEET (rounded-t-xl, light-surface, border-t-2 border-x-2)
            Image sheet = CreateStitchBox(modalSafe, "BottomSheet", NeoColorRole.SurfaceCard, StitchRadius.SheetTop, NeoColorRole.Outline, 0f);
            sheet.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            sheet.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0f;
            VerticalLayoutGroup sheetVlg = sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVStack(sheetVlg, 0, 0, 0, 0f);

            // Yellow Sheet Header
            Image header = CreateThemedPanel(sheet.transform, "SheetHeader", NeoColorRole.PopYellow);
            ConfigureHRow(header.gameObject.AddComponent<HorizontalLayoutGroup>(), 16, 16, 12f, TextAnchor.UpperLeft);

            GameObject hdrLeft = new GameObject("HeaderCopy", typeof(RectTransform));
            hdrLeft.transform.SetParent(header.transform, false);
            LayoutElement hlLe = hdrLeft.AddComponent<LayoutElement>();
            hlLe.minWidth = 0f; hlLe.preferredWidth = 0f; hlLe.flexibleWidth = 1f;
            ConfigureVStack(hdrLeft.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 6f);

            GameObject catRow = new GameObject("CategoryRow", typeof(RectTransform));
            catRow.transform.SetParent(hdrLeft.transform, false);
            ConfigureHRow(catRow.AddComponent<HorizontalLayoutGroup>(), 0, 0, 0f, TextAnchor.MiddleLeft);
            GameObject catPill = CreateStitchPill(catRow.transform, "CategoryPill", "Kategori", null,
                NeoColorRole.LightSurfaceFixed, NeoColorRole.OnPopText, NeoColorRole.OnPopText,
                NeoColorRole.LightOutlineFixed, thin1pxBorder: true, height: 22f, fontSize: 11f, padX: 8);
            TMP_Text category = catPill.transform.Find("Label")?.GetComponent<TMP_Text>();

            TMP_Text title = CreateStitchText(hdrLeft.transform, "TitleText", "Nama Komponen", 20f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Left, -2f);

            Button headerCloseBtn = CreateStitchIconButton(header.transform, "BtnHeaderClose", "close", NeoColorRole.LightSurfaceFixed, NeoColorRole.OnPopText, 40f, 18f, NeoColorRole.LightOutlineFixed, 0f);

            // 2px Header Bottom Border Divider
            Image hdrDiv = CreateThemedPanel(sheet.transform, "HeaderDivider", NeoColorRole.LightOutlineFixed);
            LayoutElement hdLe = hdrDiv.gameObject.AddComponent<LayoutElement>();
            hdLe.minHeight = 2f; hdLe.preferredHeight = 2f;

            // Body Area (p-16 gap-12)
            GameObject body = new GameObject("SheetBody", typeof(RectTransform));
            body.transform.SetParent(sheet.transform, false);
            ConfigureVStack(body.AddComponent<VerticalLayoutGroup>(), 16, 16, 16, 12f);

            // 4-Tab Bar (Fungsi / Rawat / Gejala / Rujukan)
            Image tabBar = CreateStitchBox(body.transform, "TabBar", NeoColorRole.SurfaceContainer, StitchRadius.Md, NeoColorRole.Outline, 0f);
            HorizontalLayoutGroup tabHlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.padding = new RectOffset(4, 4, 4, 4);
            tabHlg.spacing = 4f;
            tabHlg.childControlWidth = true; tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true; tabHlg.childForceExpandHeight = true;
            LayoutElement tbLe = tabBar.gameObject.AddComponent<LayoutElement>();
            tbLe.minHeight = 40f; tbLe.preferredHeight = 40f; tbLe.flexibleHeight = 0f;

            string[] tabLabels = { "Fungsi", "Rawat", "Gejala", "Rujukan" };
            Button[] tabButtons = new Button[tabLabels.Length];
            for (int i = 0; i < tabLabels.Length; i++)
            {
                bool active = i == 0;
                Image tabImg = CreatePanel(tabBar.transform, "Tab_" + tabLabels[i], active ? NeoThemeManager.PopCyan : Color.clear);
                tabImg.sprite = TilikaUITheme.FillSm;
                tabImg.type = Image.Type.Sliced;
                Button tBtn = tabImg.gameObject.AddComponent<Button>();
                tBtn.targetGraphic = tabImg;

                Image tBorder = AddStitchBorder(tabImg.transform, StitchRadius.Sm, NeoColorRole.LightOutlineFixed, thin1px: true, onTop: false);
                tBorder.gameObject.SetActive(active);

                TMP_Text tLbl = CreateStitchText(tabImg.transform, "Label", tabLabels[i], 12f, TilikaUITheme.DisplayFont,
                    active ? NeoColorRole.OnPopText : NeoColorRole.MutedText, TextAlignmentOptions.Center, 0f, wrap: false);
                StretchFull(tLbl.rectTransform);
                tabButtons[i] = tBtn;
            }

            // Tab Panel Scroll Viewport (max height ~270px so bottom sheet fits cleanly on 915px screens)
            GameObject tabScroll = new GameObject("TabContentScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            tabScroll.transform.SetParent(body.transform, false);
            Image tsImg = tabScroll.GetComponent<Image>();
            tsImg.sprite = TilikaUITheme.FillMd;
            tsImg.type = Image.Type.Sliced;
            tsImg.color = NeoThemeManager.GetColor(NeoColorRole.SurfaceAlt);
            tabScroll.AddComponent<NeoThemeTarget>().Configure(NeoColorRole.SurfaceAlt, true, false, false);
            AddStitchBorder(tabScroll.transform, StitchRadius.Md, NeoColorRole.Outline, thin1px: false, onTop: true);
            LayoutElement tsLe = tabScroll.AddComponent<LayoutElement>();
            tsLe.minHeight = 160f; tsLe.preferredHeight = 195f; tsLe.flexibleHeight = 0f;

            GameObject tabContentRoot = new GameObject("TabPanelsRoot", typeof(RectTransform));
            tabContentRoot.transform.SetParent(tabScroll.transform, false);
            RectTransform tcrRt = tabContentRoot.GetComponent<RectTransform>();
            tcrRt.anchorMin = new Vector2(0f, 1f); tcrRt.anchorMax = new Vector2(1f, 1f);
            tcrRt.pivot = new Vector2(0.5f, 1f); tcrRt.sizeDelta = Vector2.zero;
            ConfigureVStack(tabContentRoot.AddComponent<VerticalLayoutGroup>(), 12, 12, 12, 8f);
            tabContentRoot.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect tabSr = tabScroll.GetComponent<ScrollRect>();
            tabSr.content = tcrRt; tabSr.viewport = tabScroll.GetComponent<RectTransform>();
            tabSr.horizontal = false; tabSr.vertical = true; tabSr.scrollSensitivity = 35f;

            // Panel 0: Fungsi
            GameObject panelFungsi = CreateTabPanelContainer(tabContentRoot.transform, "Panel_Fungsi");
            CreateStitchText(panelFungsi.transform, "Heading", "Fungsi Utama", 16f, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            TMP_Text fnText = CreateStitchText(panelFungsi.transform, "FunctionText", "-", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText, TextAlignmentOptions.Left, 3f);

            // Panel 1: Rawat
            GameObject panelRawat = CreateTabPanelContainer(tabContentRoot.transform, "Panel_Rawat");
            CreateStitchText(panelRawat.transform, "Heading", "Cara Perawatan", 16f, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            TMP_Text maintText = CreateStitchText(panelRawat.transform, "MaintenanceText", "-", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText, TextAlignmentOptions.Left, 3f);
            panelRawat.SetActive(false);

            // Panel 2: Gejala
            GameObject panelGejala = CreateTabPanelContainer(tabContentRoot.transform, "Panel_Gejala");
            GameObject gjHdr = new GameObject("GejalaHeader", typeof(RectTransform));
            gjHdr.transform.SetParent(panelGejala.transform, false);
            ConfigureHRow(gjHdr.AddComponent<HorizontalLayoutGroup>(), 0, 0, 8f, TextAnchor.MiddleLeft);
            TMP_Text gjTitle = CreateStitchText(gjHdr.transform, "Heading", "Ciri Kerusakan", 16f, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            gjTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            CreateStitchPill(gjHdr.transform, "EduBadge", "Edukatif", null, NeoColorRole.PopRed, NeoColorRole.OnPopText, NeoColorRole.OnPopText, NeoColorRole.LightOutlineFixed, thin1pxBorder: true, height: 22f, fontSize: 11f, padX: 8);
            TMP_Text dmgText = CreateStitchText(panelGejala.transform, "DamageText", "-", 14f, TilikaUITheme.BodyMediumFont, NeoColorRole.InkText, TextAlignmentOptions.Left, 3f);
            CreateStitchText(panelGejala.transform, "Disclaimer", "Catatan: Informasi bersifat deskriptif untuk pembelajaran, bukan alat diagnosis otomatis.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText, TextAlignmentOptions.Left, 2f);
            panelGejala.SetActive(false);

            // Panel 3: Rujukan
            GameObject panelRujukan = CreateTabPanelContainer(tabContentRoot.transform, "Panel_Rujukan");
            CreateStitchText(panelRujukan.transform, "Heading", "Rujukan Belajar Daring", 16f, TilikaUITheme.DisplayFont, NeoColorRole.InkText);
            GameObject refsContainer = new GameObject("ReferencesContainer", typeof(RectTransform));
            refsContainer.transform.SetParent(panelRujukan.transform, false);
            ConfigureVStack(refsContainer.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 8f);

            // Reference Card Template
            Image refCard = CreateStitchBox(refsContainer.transform, "RefButtonTemplate", NeoColorRole.PopOrange, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 0f);
            Button refBtnTemplate = refCard.gameObject.AddComponent<Button>();
            refBtnTemplate.targetGraphic = refCard;
            refCard.gameObject.AddComponent<NeoBrutalButtonEffect>();
            ConfigureHRow(refCard.gameObject.AddComponent<HorizontalLayoutGroup>(), 12, 12, 8f, TextAnchor.MiddleLeft);
            TMP_Text refLbl = CreateStitchText(refCard.transform, "Label", "[Artikel] Tautan Rujukan", 13f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText);
            LayoutElement rlLe = refLbl.gameObject.AddComponent<LayoutElement>();
            rlLe.minWidth = 0f; rlLe.preferredWidth = 0f; rlLe.flexibleWidth = 1f;
            CreateStitchIcon(refCard.transform, "open_in_new", 18f, NeoColorRole.OnPopText, "Icon");

            CreateStitchText(panelRujukan.transform, "OfflineNote", "Koneksi internet hanya dibutuhkan saat membuka tautan artikel atau video eksternal.", 12f, TilikaUITheme.BodyMediumFont, NeoColorRole.MutedText, TextAlignmentOptions.Left, 2f);
            panelRujukan.SetActive(false);

            // Bottom Full-Width Blue "Tutup" Button
            Image closeImg = CreateStitchBox(body.transform, "BtnCloseModal", NeoColorRole.PopBlue, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 3f);
            Button btnClose = closeImg.gameObject.AddComponent<Button>();
            btnClose.targetGraphic = closeImg;
            closeImg.gameObject.AddComponent<NeoBrutalButtonEffect>();
            LayoutElement clLe = closeImg.gameObject.AddComponent<LayoutElement>();
            clLe.minHeight = 48f; clLe.preferredHeight = 48f;
            TMP_Text clLbl = CreateStitchText(closeImg.transform, "Label", "Tutup", 14f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
            StretchFull(clLbl.rectTransform);

            // Wire ComponentInfoModal
            ComponentInfoModal modal = scrim.gameObject.AddComponent<ComponentInfoModal>();
            SerializedObject mSo = new SerializedObject(modal);
            mSo.FindProperty("_modalRoot").objectReferenceValue = scrim.gameObject;
            mSo.FindProperty("_closeButton").objectReferenceValue = btnClose;
            mSo.FindProperty("_headerCloseButton").objectReferenceValue = headerCloseBtn;
            mSo.FindProperty("_titleText").objectReferenceValue = title;
            mSo.FindProperty("_categoryText").objectReferenceValue = category;
            mSo.FindProperty("_functionText").objectReferenceValue = fnText;
            mSo.FindProperty("_maintenanceText").objectReferenceValue = maintText;
            mSo.FindProperty("_damageSymptomsText").objectReferenceValue = dmgText;
            mSo.FindProperty("_referencesContainer").objectReferenceValue = refsContainer.transform;
            mSo.FindProperty("_referenceButtonTemplate").objectReferenceValue = refBtnTemplate;
            mSo.FindProperty("_articleIcon").objectReferenceValue = TilikaUITheme.GetIcon("open_in_new");
            mSo.FindProperty("_videoIcon").objectReferenceValue = TilikaUITheme.GetIcon("play_circle");

            SerializedProperty pBtns = mSo.FindProperty("_componentPillButtons");
            pBtns.arraySize = pillButtons.Length;
            for (int i = 0; i < pillButtons.Length; i++) pBtns.GetArrayElementAtIndex(i).objectReferenceValue = pillButtons[i];

            SerializedProperty pIds = mSo.FindProperty("_componentPillIds");
            pIds.arraySize = pillIds.Length;
            for (int i = 0; i < pillIds.Length; i++) pIds.GetArrayElementAtIndex(i).stringValue = pillIds[i];

            SerializedProperty tBtns = mSo.FindProperty("_tabButtons");
            tBtns.arraySize = tabButtons.Length;
            for (int i = 0; i < tabButtons.Length; i++) tBtns.GetArrayElementAtIndex(i).objectReferenceValue = tabButtons[i];

            GameObject[] panels = { panelFungsi, panelRawat, panelGejala, panelRujukan };
            SerializedProperty tPanels = mSo.FindProperty("_tabPanels");
            tPanels.arraySize = panels.Length;
            for (int i = 0; i < panels.Length; i++) tPanels.GetArrayElementAtIndex(i).objectReferenceValue = panels[i];

            mSo.ApplyModifiedPropertiesWithoutUndo();
            return modal;
        }

        private static GameObject CreateTabPanelContainer(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ConfigureVStack(go.AddComponent<VerticalLayoutGroup>(), 0, 0, 0, 8f);
            return go;
        }

        // ---------------------------------------------------------
        // AR AVAILABILITY / PERMISSION OVERLAY (Stitch Styled)
        // ---------------------------------------------------------
        private static void CreateARAvailabilityOverlay(
            Transform canvasRoot,
            out GameObject overlayRoot,
            out TMP_Text titleText,
            out TMP_Text messageText,
            out Button actionButton,
            out TMP_Text actionLabel,
            out Button backButton)
        {
            Image scrim = CreatePanel(canvasRoot, "ARAvailabilityOverlay", new Color(0.078f, 0.094f, 0.114f, 0.84f));
            StretchFull(scrim.rectTransform);
            RectTransform safe = CreateSafeAreaRoot(scrim.transform, "OverlaySafeArea");

            Image card = CreateStitchBox(safe, "AvailabilityCard", NeoColorRole.SurfaceCard, StitchRadius.Lg, NeoColorRole.Outline, 4f);
            RectTransform cardRt = card.rectTransform;
            cardRt.anchorMin = new Vector2(0.06f, 0.5f);
            cardRt.anchorMax = new Vector2(0.94f, 0.5f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            ConfigureVStack(card.gameObject.AddComponent<VerticalLayoutGroup>(), 16, 16, 16, 12f);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image hdr = CreateStitchBox(card.transform, "AvailabilityHeader", NeoColorRole.PopRed, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 2f);
            ConfigureVStack(hdr.gameObject.AddComponent<VerticalLayoutGroup>(), 12, 10, 10, 0f);
            titleText = CreateStitchText(hdr.transform, "TitleText", "Peringatan AR", 18f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center);

            messageText = CreateStitchText(card.transform, "MessageText", "Memeriksa status kamera dan ARCore...", 14f, TilikaUITheme.BodyFont, NeoColorRole.InkText, TextAlignmentOptions.Center, 3f);

            Image actImg = CreateStitchBox(card.transform, "BtnAvailabilityAction", NeoColorRole.PopYellow, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 3f);
            actionButton = actImg.gameObject.AddComponent<Button>();
            actionButton.targetGraphic = actImg;
            actImg.gameObject.AddComponent<NeoBrutalButtonEffect>();
            LayoutElement aLe = actImg.gameObject.AddComponent<LayoutElement>();
            aLe.minHeight = 48f; aLe.preferredHeight = 48f;
            actionLabel = CreateStitchText(actImg.transform, "Label", "Izinkan Kamera", 14f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
            StretchFull(actionLabel.rectTransform);

            Image backImg = CreateStitchBox(card.transform, "BtnAvailabilityBack", NeoColorRole.PopBlue, StitchRadius.Md, NeoColorRole.LightOutlineFixed, 3f);
            backButton = backImg.gameObject.AddComponent<Button>();
            backButton.targetGraphic = backImg;
            backImg.gameObject.AddComponent<NeoBrutalButtonEffect>();
            LayoutElement bLe = backImg.gameObject.AddComponent<LayoutElement>();
            bLe.minHeight = 48f; bLe.preferredHeight = 48f;
            TMP_Text bLbl = CreateStitchText(backImg.transform, "Label", "Kembali ke Menu", 14f, TilikaUITheme.DisplayFont, NeoColorRole.OnPopText, TextAlignmentOptions.Center, 0f, wrap: false);
            StretchFull(bLbl.rectTransform);

            overlayRoot = scrim.gameObject;
            overlayRoot.SetActive(false);
        }
    }
}
