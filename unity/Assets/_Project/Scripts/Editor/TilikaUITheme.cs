using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Tilika.Editor
{
    /// <summary>
    /// Manages 2x-supersampled 9-slice rounded fill/border sprites, Material Symbols icons,
    /// mascot sprites, and Google Fonts TMP Font Assets for the Tilika Stitch Design System.
    /// </summary>
    public static class TilikaUITheme
    {
        private const string SpriteFolder   = "Assets/_Project/Sprites/UI";
        private const string IconFolder     = "Assets/_Project/Sprites/UI/Icons";
        private const string MascotFolder   = "Assets/_Project/Sprites/UI/Mascot";
        private const string BrandingFolder = "Assets/_Project/Sprites/UI/Branding";
        private const string FontFolder     = "Assets/_Project/Fonts";

        // Legacy aliases kept for compatibility
        public static Sprite NeoBoxSprite  => FillMd;
        public static Sprite NeoChipSprite => FillSm;

        // 2x-supersampled Fill 9-slice sprites (exact Stitch border radii: sm=8, md=16, lg=20, pill=full, sheetTop=24)
        public static Sprite FillSm       { get; private set; }
        public static Sprite FillMd       { get; private set; }
        public static Sprite FillLg       { get; private set; }
        public static Sprite FillPill     { get; private set; }
        public static Sprite FillSheetTop { get; private set; }

        // Matching 2px (4px @ 2x) crisp SDF Border 9-slice sprites
        public static Sprite BorderSm2       { get; private set; }
        public static Sprite BorderMd2       { get; private set; }
        public static Sprite BorderLg2       { get; private set; }
        public static Sprite BorderPill2     { get; private set; }
        public static Sprite BorderPill1     { get; private set; }
        public static Sprite BorderMd1       { get; private set; }
        public static Sprite BorderSm1       { get; private set; }
        public static Sprite BorderSheetTop2 { get; private set; }

        // Dashed 2px cyan reticle sprite for Scan Unit Mitra (256x256 @ 2x = 512x512)
        public static Sprite DashedReticleSprite { get; private set; }

        // Vector Tilika logo mark sprite for runtime Splash Overlay
        public static Sprite LogoMarkSprite { get; private set; }

        // Google Fonts TMP Assets (Radio Canada Big, Red Hat Text, Source Code Pro)
        public static TMP_FontAsset HeadingFont    { get; private set; }
        public static TMP_FontAsset DisplayFont    { get; private set; }
        public static TMP_FontAsset BodyFont       { get; private set; }
        public static TMP_FontAsset BodyMediumFont { get; private set; }
        public static TMP_FontAsset BodyBoldFont   { get; private set; }
        public static TMP_FontAsset MonoFont       { get; private set; }

        private static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> MascotCache = new Dictionary<string, Sprite>();

        /// <summary>
        /// Ensures all 9-slice sprites, icons, mascots, and TMP font assets exist and are imported cleanly.
        /// </summary>
        public static void EnsureSprites()
        {
            EnsureFolders();

            // Generate 2x supersampled sprites (spritePixelsPerUnit = 200 -> 2 texture px = 1 Canvas unit)
            FillSm       = CreateOrLoadRoundedFill("UI_Fill_Sm_8.png",       64,  16, 20);
            FillMd       = CreateOrLoadRoundedFill("UI_Fill_Md_16.png",      96,  32, 36);
            FillLg       = CreateOrLoadRoundedFill("UI_Fill_Lg_20.png",     112,  40, 44);
            FillPill     = CreateOrLoadRoundedFill("UI_Fill_Pill_Compact.png", 48, 20, 21);
            FillSheetTop = CreateOrLoadTopRoundedFill("UI_Fill_SheetTop_24.png", 128, 48);

            BorderSm2       = CreateOrLoadRoundedBorder("UI_Border_Sm_2px.png",       64,  16, 20, 4f);
            BorderSm1       = CreateOrLoadRoundedBorder("UI_Border_Sm_1px.png",       64,  16, 20, 2.2f);
            BorderMd2       = CreateOrLoadRoundedBorder("UI_Border_Md_2px.png",       96,  32, 36, 4f);
            BorderMd1       = CreateOrLoadRoundedBorder("UI_Border_Md_1px.png",       96,  32, 36, 2.2f);
            BorderLg2       = CreateOrLoadRoundedBorder("UI_Border_Lg_2px.png",      112,  40, 44, 4f);
            BorderPill2     = CreateOrLoadRoundedBorder("UI_Border_Pill_Compact_2px.png", 48, 20, 21, 4f);
            BorderPill1     = CreateOrLoadRoundedBorder("UI_Border_Pill_Compact_1px.png", 48, 20, 21, 2.2f);
            BorderSheetTop2 = CreateOrLoadTopRoundedBorder("UI_Border_SheetTop_2px.png", 128, 48, 4f);

            DashedReticleSprite = CreateOrLoadDashedReticle("UI_Dashed_Reticle.png", 512, 40, 4f);

            EnsureIconsAndMascots();
            EnsureBrandingAssets();
            EnsureFonts();
        }

        private static void EnsureBrandingAssets()
        {
            string logoPath = $"{BrandingFolder}/Tilika_LogoMark.png";
            if (File.Exists(logoPath))
            {
                TextureImporter ti = AssetImporter.GetAtPath(logoPath) as TextureImporter;
                if (ti == null)
                {
                    AssetDatabase.ImportAsset(logoPath, ImportAssetOptions.ForceUpdate);
                    ti = AssetImporter.GetAtPath(logoPath) as TextureImporter;
                }
                if (ti != null)
                {
                    bool dirty = ti.textureType != TextureImporterType.Sprite ||
                                 ti.spriteImportMode != SpriteImportMode.Single ||
                                 !ti.alphaIsTransparency ||
                                 ti.mipmapEnabled;
                    if (dirty)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.alphaIsTransparency = true;
                        ti.mipmapEnabled = false;
                        ti.filterMode = FilterMode.Bilinear;
                        ti.textureCompression = TextureImporterCompression.Uncompressed;
                        ti.SaveAndReimport();
                    }
                }
                LogoMarkSprite = AssetDatabase.LoadAssetAtPath<Sprite>(logoPath);
            }

            ConfigureRawBrandingTexture($"{BrandingFolder}/Tilika_AppIcon.png");
            ConfigureRawBrandingTexture($"{BrandingFolder}/Tilika_Icon_Background.png");
            ConfigureRawBrandingTexture($"{BrandingFolder}/Tilika_Icon_Foreground.png");
            ConfigureRawBrandingTexture($"{BrandingFolder}/Tilika_Splash_Portrait.png");
        }

        private static void ConfigureRawBrandingTexture(string assetPath)
        {
            if (!File.Exists(assetPath)) return;
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }
            if (ti == null) return;

            bool dirty = ti.textureType != TextureImporterType.Default ||
                         ti.mipmapEnabled ||
                         ti.npotScale != TextureImporterNPOTScale.None ||
                         ti.textureCompression != TextureImporterCompression.Uncompressed;
            if (dirty)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        public static Sprite GetIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            if (IconCache.TryGetValue(iconName, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string path = $"{IconFolder}/ic_{iconName}.png";
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) IconCache[iconName] = s;
            return s;
        }

        public static Sprite GetMascot(string mascotName)
        {
            if (string.IsNullOrEmpty(mascotName)) return null;
            if (MascotCache.TryGetValue(mascotName, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string path = $"{MascotFolder}/{mascotName}.png";
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) MascotCache[mascotName] = s;
            return s;
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets/_Project", "Sprites");
            CreateFolderIfMissing("Assets/_Project/Sprites", "UI");
            CreateFolderIfMissing(SpriteFolder, "Icons");
            CreateFolderIfMissing(SpriteFolder, "Mascot");
            CreateFolderIfMissing("Assets/_Project", "Fonts");
        }

        private static void CreateFolderIfMissing(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void EnsureIconsAndMascots()
        {
            IconCache.Clear();
            MascotCache.Clear();

            ConfigureFolderAsSprites(IconFolder, 100f);
            ConfigureFolderAsSprites(MascotFolder, 100f);
        }

        private static void ConfigureFolderAsSprites(string folder, float ppu)
        {
            if (!Directory.Exists(folder)) return;
            string[] files = Directory.GetFiles(folder, "*.png");
            foreach (string file in files)
            {
                string assetPath = file.Replace('\\', '/');
                TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null)
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                }
                if (ti == null) continue;

                bool dirty = ti.textureType != TextureImporterType.Sprite ||
                             ti.spriteImportMode != SpriteImportMode.Single ||
                             Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.1f ||
                             !ti.alphaIsTransparency ||
                             ti.mipmapEnabled;
                if (dirty)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = ppu;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
            }
        }

        private static void EnsureFonts()
        {
            HeadingFont    = LoadOrCreateTmpFont("ArchivoBlack-Regular");
            DisplayFont    = LoadOrCreateTmpFont("RadioCanadaBig-700");
            BodyFont       = LoadOrCreateTmpFont("RedHatText-400");
            BodyMediumFont = LoadOrCreateTmpFont("RedHatText-500");
            BodyBoldFont   = LoadOrCreateTmpFont("RedHatText-700");
            MonoFont       = LoadOrCreateTmpFont("SourceCodePro-600");
        }

        private static TMP_FontAsset LoadOrCreateTmpFont(string baseName)
        {
            string assetPath = $"{FontFolder}/{baseName} SDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            string ttfPath = $"{FontFolder}/{baseName}.ttf";
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceUpdate);
                font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            }

            if (font == null)
            {
                Debug.LogWarning($"[TilikaUITheme] Font not found at {ttfPath}, falling back to default TMP font.");
                return TMP_Settings.defaultFontAsset;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{baseName} SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = $"{baseName} SDF Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        // Procedural 2x supersampled sdf sprite generators
        private static Sprite CreateOrLoadRoundedFill(string fileName, int size, int radius, int slice)
        {
            string assetPath = $"{SpriteFolder}/{fileName}";
            Texture2D tex = GenerateRoundedRectTexture(size, radius, false, 0f);
            return SaveAndImport9Slice(assetPath, tex, new Vector4(slice, slice, slice, slice), 200f);
        }

        private static Sprite CreateOrLoadRoundedBorder(string fileName, int size, int radius, int slice, float strokePx)
        {
            string assetPath = $"{SpriteFolder}/{fileName}";
            Texture2D tex = GenerateRoundedRectTexture(size, radius, true, strokePx);
            return SaveAndImport9Slice(assetPath, tex, new Vector4(slice, slice, slice, slice), 200f);
        }

        private static Sprite CreateOrLoadTopRoundedFill(string fileName, int size, int radius)
        {
            string assetPath = $"{SpriteFolder}/{fileName}";
            Texture2D tex = GenerateTopRoundedTexture(size, radius, false, 0f);
            return SaveAndImport9Slice(assetPath, tex, new Vector4(radius + 4, 8, radius + 4, radius + 4), 200f);
        }

        private static Sprite CreateOrLoadTopRoundedBorder(string fileName, int size, int radius, float strokePx)
        {
            string assetPath = $"{SpriteFolder}/{fileName}";
            Texture2D tex = GenerateTopRoundedTexture(size, radius, true, strokePx);
            return SaveAndImport9Slice(assetPath, tex, new Vector4(radius + 4, 8, radius + 4, radius + 4), 200f);
        }

        private static Sprite CreateOrLoadDashedReticle(string fileName, int size, int radius, float strokePx)
        {
            string assetPath = $"{SpriteFolder}/{fileName}";
            Texture2D tex = GenerateDashedReticleTexture(size, radius, strokePx);
            return SaveAndImport9Slice(assetPath, tex, Vector4.zero, 200f);
        }

        private static Sprite SaveAndImport9Slice(string assetPath, Texture2D tex, Vector4 border, float ppu)
        {
            if (!File.Exists(assetPath))
            {
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            Object.DestroyImmediate(tex);

            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                bool dirty = ti.textureType != TextureImporterType.Sprite ||
                             ti.spriteImportMode != SpriteImportMode.Single ||
                             ti.spriteBorder != border ||
                             Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.1f ||
                             !ti.alphaIsTransparency ||
                             ti.mipmapEnabled;
                if (dirty)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spriteBorder = border;
                    ti.spritePixelsPerUnit = ppu;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D GenerateRoundedRectTexture(int size, int radius, bool borderOnly, float strokePx)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 1.5f);
            float innerHalf = half - r - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) - innerHalf;
                    float py = Mathf.Abs((y + 0.5f) - half) - innerHalf;
                    float dx = Mathf.Max(px, 0f);
                    float dy = Mathf.Max(py, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;

                    float alpha;
                    if (borderOnly)
                    {
                        float outer = Mathf.Clamp01(0.5f - dist / 1.1f);
                        float inner = Mathf.Clamp01(0.5f - (dist + strokePx) / 1.1f);
                        alpha = Mathf.Clamp01(outer - inner);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.5f - dist / 1.1f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateTopRoundedTexture(int size, int radius, bool borderOnly, float strokePx)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 1.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = x + 0.5f;
                    float cy = y + 0.5f;
                    // Bottom half has sharp corners (radius = 0), top half has rounded corners (radius = r)
                    float cornerR = cy > half ? r : 0f;
                    float innerHalfX = half - cornerR - 1f;
                    float innerHalfY = half - cornerR - 1f;

                    float px = Mathf.Abs(cx - half) - innerHalfX;
                    float py = (cy > half) ? (cy - half - innerHalfY) : (half - cy - (half - 1f));
                    float dx = Mathf.Max(px, 0f);
                    float dy = Mathf.Max(py, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Min(Mathf.Max(px, py), 0f) - cornerR;

                    float alpha;
                    if (borderOnly)
                    {
                        // Bottom sheet has border-t-2 border-x-2 (no bottom border)
                        if (cy < strokePx + 2f)
                        {
                            // Keep only left and right vertical edges near bottom
                            bool onLeftOrRight = cx <= strokePx + 1.5f || cx >= size - strokePx - 1.5f;
                            alpha = onLeftOrRight ? Mathf.Clamp01(0.5f - dist / 1.1f) : 0f;
                        }
                        else
                        {
                            float outer = Mathf.Clamp01(0.5f - dist / 1.1f);
                            float inner = Mathf.Clamp01(0.5f - (dist + strokePx) / 1.1f);
                            alpha = Mathf.Clamp01(outer - inner);
                        }
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.5f - dist / 1.1f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateDashedReticleTexture(int size, int radius, float strokePx)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 2f);
            float innerHalf = half - r - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = x + 0.5f;
                    float cy = y + 0.5f;
                    float px = Mathf.Abs(cx - half) - innerHalf;
                    float py = Mathf.Abs(cy - half) - innerHalf;
                    float dx = Mathf.Max(px, 0f);
                    float dy = Mathf.Max(py, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;

                    float outer = Mathf.Clamp01(0.5f - dist / 1.2f);
                    float inner = Mathf.Clamp01(0.5f - (dist + strokePx) / 1.2f);
                    float ring = Mathf.Clamp01(outer - inner);

                    // Dash pattern along perimeter using angle/coordinate modulation
                    float perimeterPos;
                    if (Mathf.Abs(cx - half) > Mathf.Abs(cy - half))
                        perimeterPos = cy;
                    else
                        perimeterPos = cx;

                    float dash = ((perimeterPos % 28f) < 16f) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring * dash));
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
