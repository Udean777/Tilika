using Tilika.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.Editor
{
    public static partial class TilikaProjectBuilder
    {
        protected enum StitchRadius
        {
            Sm,       // 8px
            Md,       // 16px
            Lg,       // 20px
            Pill,     // 9999px
            SheetTop  // 24px top only
        }

        private static Sprite GetFillSprite(StitchRadius radius)
        {
            switch (radius)
            {
                case StitchRadius.Sm:       return TilikaUITheme.FillSm;
                case StitchRadius.Lg:       return TilikaUITheme.FillLg;
                case StitchRadius.Pill:     return TilikaUITheme.FillPill;
                case StitchRadius.SheetTop: return TilikaUITheme.FillSheetTop;
                default:                    return TilikaUITheme.FillMd;
            }
        }

        private static Sprite GetBorderSprite(StitchRadius radius, bool thin1px = false)
        {
            switch (radius)
            {
                case StitchRadius.Sm:       return thin1px ? TilikaUITheme.BorderSm1 : TilikaUITheme.BorderSm2;
                case StitchRadius.Lg:       return TilikaUITheme.BorderLg2;
                case StitchRadius.Pill:     return thin1px ? TilikaUITheme.BorderPill1 : TilikaUITheme.BorderPill2;
                case StitchRadius.SheetTop: return TilikaUITheme.BorderSheetTop2;
                default:                    return thin1px ? TilikaUITheme.BorderMd1 : TilikaUITheme.BorderMd2;
            }
        }

        /// <summary>
        /// Creates a portrait Android Canvas scaled 1:1 to Stitch's 412x915 reference grid (matchWidth = 0).
        /// </summary>
        private static Canvas CreateStitchMobileCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(412f, 915f);
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        /// <summary>
        /// Creates a crisp Stitch rounded card with exact 2px (or 1px) border overlay and solid vertical offset shadow.
        /// </summary>
        private static Image CreateStitchBox(
            Transform parent,
            string name,
            NeoColorRole fillRole,
            StitchRadius radius,
            NeoColorRole borderRole = NeoColorRole.Outline,
            float shadowY = 3f,
            bool thin1pxBorder = false)
        {
            Image img = CreatePanel(parent, name, NeoThemeManager.GetColor(fillRole));
            img.sprite = GetFillSprite(radius);
            img.type = Image.Type.Sliced;

            bool hasShadow = shadowY > 0.01f;
            if (hasShadow)
            {
                Shadow sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = NeoThemeManager.GetShadowColor();
                sh.effectDistance = new Vector2(0f, -shadowY);
                sh.useGraphicAlpha = true;
            }

            img.gameObject.AddComponent<NeoThemeTarget>().Configure(fillRole, true, false, hasShadow);

            if (borderRole != NeoColorRole.None)
            {
                AddStitchBorder(img.transform, radius, borderRole, thin1pxBorder, onTop: false);
            }

            return img;
        }

        private static Image AddStitchBorder(Transform parent, StitchRadius radius, NeoColorRole borderRole, bool thin1px = false, bool onTop = true)
        {
            Image border = CreatePanel(parent, "Border", NeoThemeManager.GetColor(borderRole));
            border.sprite = GetBorderSprite(radius, thin1px);
            border.type = Image.Type.Sliced;
            border.raycastTarget = false;
            StretchFull(border.rectTransform);

            LayoutElement le = border.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            border.gameObject.AddComponent<NeoThemeTarget>().Configure(borderRole, true, false, false);
            if (onTop) border.transform.SetAsLastSibling();
            else border.transform.SetAsFirstSibling();
            return border;
        }

        private enum HeadingScale
        {
            Display = 56,
            Feature = 28
        }

        private static TMP_Text CreateStitchHeading(
            Transform parent,
            string name,
            string text,
            HeadingScale scale,
            NeoColorRole colorRole,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            float fontSize = (float)scale;
            TMP_Text heading = CreateStitchText(parent, name, text, fontSize,
                TilikaUITheme.HeadingFont, colorRole, align, lineSpacing: -fontSize * 0.12f);
            heading.characterSpacing = -fontSize * 0.025f;
            return heading;
        }

        private static TMP_Text CreateStitchText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            TMP_FontAsset font,
            NeoColorRole colorRole,
            TextAlignmentOptions align = TextAlignmentOptions.Left,
            float lineSpacing = 0f,
            bool wrap = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            if (font != null) tmp.font = font;
            tmp.color = NeoThemeManager.GetColor(colorRole);
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.lineSpacing = lineSpacing;
            tmp.margin = Vector4.zero;

            go.AddComponent<NeoThemeTarget>().Configure(colorRole, true, false, false);
            return tmp;
        }

        private static Image CreateStitchIcon(Transform parent, string iconName, float size, NeoColorRole colorRole, string goName = null)
        {
            GameObject go = new GameObject(goName ?? ("Icon_" + iconName), typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = TilikaUITheme.GetIcon(iconName);
            img.color = NeoThemeManager.GetColor(colorRole);
            img.preserveAspect = true;
            img.raycastTarget = false;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;

            go.AddComponent<NeoThemeTarget>().Configure(colorRole, true, false, false);
            return img;
        }

        private static Button CreateStitchIconButton(
            Transform parent,
            string name,
            string iconName,
            NeoColorRole fillRole,
            NeoColorRole iconRole,
            float boxSize = 48f,
            float iconSize = 22f,
            NeoColorRole borderRole = NeoColorRole.LightOutlineFixed,
            float shadowY = 3f)
        {
            Image box = CreateStitchBox(parent, name, fillRole, StitchRadius.Md, borderRole, shadowY);
            Button btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = box;
            box.gameObject.AddComponent<NeoBrutalButtonEffect>();

            LayoutElement le = box.gameObject.AddComponent<LayoutElement>();
            le.minWidth = boxSize;
            le.preferredWidth = boxSize;
            le.minHeight = boxSize;
            le.preferredHeight = boxSize;
            le.flexibleWidth = 0f;

            Image icon = CreateStitchIcon(box.transform, iconName, iconSize, iconRole, "Icon");
            RectTransform rt = icon.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(iconSize, iconSize);
            rt.anchoredPosition = Vector2.zero;

            return btn;
        }

        private static GameObject CreateStitchPill(
            Transform parent,
            string name,
            string text,
            string iconName,
            NeoColorRole fillRole,
            NeoColorRole textRole,
            NeoColorRole iconRole,
            NeoColorRole borderRole = NeoColorRole.LightOutlineFixed,
            bool thin1pxBorder = true,
            float height = 28f,
            float fontSize = 12f,
            int padX = 10)
        {
            Image pill = CreateStitchBox(parent, name, fillRole, StitchRadius.Pill, borderRole, 0f, thin1pxBorder);
            HorizontalLayoutGroup hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(padX, padX, 4, 4);
            hlg.spacing = 4f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            ContentSizeFitter csf = pill.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;

            if (!string.IsNullOrEmpty(iconName))
            {
                CreateStitchIcon(pill.transform, iconName, 14f, iconRole, "Icon");
            }

            CreateStitchText(pill.transform, "Label", text, fontSize, TilikaUITheme.DisplayFont, textRole, TextAlignmentOptions.Center, 0f, wrap: false);
            return pill.gameObject;
        }

        private static void ConfigureVStack(VerticalLayoutGroup vlg, int padX, int padTop, int padBottom, float spacing)
        {
            vlg.padding = new RectOffset(padX, padX, padTop, padBottom);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        private static void ConfigureHRow(HorizontalLayoutGroup hlg, int padX, int padY, float spacing, TextAnchor align = TextAnchor.MiddleLeft)
        {
            hlg.padding = new RectOffset(padX, padX, padY, padY);
            hlg.spacing = spacing;
            hlg.childAlignment = align;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }
    }
}
