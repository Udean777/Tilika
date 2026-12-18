using System;
using UnityEngine;

namespace Tilika.UI
{
    /// <summary>
    /// Semantic color roles aligned 1:1 with the Tilika AR Stitch Design System (Light, Dark, Brand, HUD).
    /// </summary>
    public enum NeoColorRole
    {
        None,
        CanvasBg,
        SurfaceCard,
        SurfaceAlt,
        SurfaceContainer,
        HudBar,
        HudSurfaceTranslucent,
        OnHudText,
        HudMuted,
        HudOutline,
        PrimaryText,
        InkText,
        MutedText,
        OnPopText,
        Outline,
        OutlineVariant,
        Divider,
        LightSurfaceFixed,
        LightOutlineFixed,
        LightPrimaryFixed,
        PopYellow,
        PopBlue,
        PopGreen,
        PopPurple,
        PopRed,
        PopOrange,
        PopPink,
        PopCyan
    }

    /// <summary>
    /// Runtime Light & Dark Mode manager for Tilika's tactile neo-educational UI.
    /// Persists user preference in PlayerPrefs and broadcasts changes via OnThemeChanged.
    /// </summary>
    public static class NeoThemeManager
    {
        private const string PrefKey = "tilika_neo_dark_mode";
        private static bool _initialized;
        private static bool _isDarkMode;

        // Shared Ink & Brand Accents (exact hex from tilika_ar_design_system.md)
        public static readonly Color InkBlack               = Hex(0x111315); // #111315
        public static readonly Color LightSurfaceFixedColor = Hex(0xFFFDF7); // #FFFDF7

        // Light Mode Surfaces & Neutrals
        private static readonly Color LightCanvas           = Hex(0xFFF8E7); // #FFF8E7
        private static readonly Color LightSurface          = Hex(0xFFFDF7); // #FFFDF7
        private static readonly Color LightContainerLow     = Hex(0xFAF3E0); // #FAF3E0
        private static readonly Color LightContainer        = Hex(0xF3EBD4); // #F3EBD4
        private static readonly Color LightPrimary          = Hex(0x00647C); // #00647C
        private static readonly Color LightMuted            = Hex(0x3E484D); // #3E484D
        private static readonly Color LightOutline          = Hex(0x111315); // #111315
        private static readonly Color LightOutlineVariant   = Hex(0xD5CCB4); // #D5CCB4

        // Dark Mode Surfaces & Neutrals
        private static readonly Color DarkCanvas            = Hex(0x121518); // #121518
        private static readonly Color DarkSurface           = Hex(0x1A1E23); // #1A1E23
        private static readonly Color DarkContainerLow      = Hex(0x1F242A); // #1F242A
        private static readonly Color DarkContainer         = Hex(0x252B32); // #252B32
        private static readonly Color DarkPrimary           = Hex(0x6CD3F7); // #6CD3F7
        private static readonly Color DarkOnBackground      = Hex(0xF2F5F7); // #F2F5F7
        private static readonly Color DarkMuted             = Hex(0xBDC8CE); // #BDC8CE
        private static readonly Color DarkOutline           = Hex(0xE6ECEF); // #E6ECEF
        private static readonly Color DarkOutlineVariant    = Hex(0x3E484D); // #3E484D

        // AR HUD High-Contrast Surfaces
        public static readonly Color HudSurface             = Hex(0x14181D); // #14181D
        public static readonly Color HudSurface85           = Hex(0x14181D, 0.85f);
        public static readonly Color OnHudSurface           = Hex(0xF6FAFD); // #F6FAFD
        public static readonly Color HudMutedColor          = Hex(0xC5D1DC); // crisp light slate on dark HUD
        public static readonly Color HudOutlineColor        = Hex(0xE6ECEF); // #E6ECEF

        // Brand Accents (exact hex from tilika_ar_design_system.md)
        public static readonly Color PopCyan                = Hex(0x17D4F3); // #17D4F3
        public static readonly Color PopYellow              = Hex(0xFDE02F); // #FDE02F
        public static readonly Color PopBlue                = Hex(0x38B6FF); // #38B6FF
        public static readonly Color PopPurple              = Hex(0xB97CFF); // #B97CFF
        public static readonly Color PopOrange              = Hex(0xFF9F1C); // #FF9F1C
        public static readonly Color PopGreen               = Hex(0x3DDC84); // #3DDC84
        public static readonly Color PopRed                 = Hex(0xFF5C5C); // #FF5C5C (brand-coral)
        public static readonly Color PopPink                = Hex(0xFF5C5C); // alias to brand-coral

        private static readonly Color[] CatalogCycle =
        {
            PopCyan, PopPurple, PopGreen, PopOrange, PopGreen, PopBlue, PopCyan, PopRed
        };

        /// <summary>
        /// Fired whenever the active theme switches between Light (false) and Dark (true).
        /// </summary>
        public static event Action<bool> OnThemeChanged;

        /// <summary>
        /// True when Dark mode is active; false for Warm Cream Light mode.
        /// </summary>
        public static bool IsDarkMode
        {
            get
            {
                EnsureInitialized();
                return _isDarkMode;
            }
        }

        private static Color Hex(int rgb, float alpha = 1f)
        {
            float r = ((rgb >> 16) & 0xFF) / 255f;
            float g = ((rgb >> 8) & 0xFF) / 255f;
            float b = (rgb & 0xFF) / 255f;
            return new Color(r, g, b, alpha);
        }

        private static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _isDarkMode = PlayerPrefs.GetInt(PrefKey, 0) == 1;
            _initialized = true;
        }

        /// <summary>
        /// Toggles between Light and Dark mode and notifies all active UI elements.
        /// </summary>
        public static void ToggleTheme()
        {
            SetDarkMode(!IsDarkMode);
        }

        /// <summary>
        /// Explicitly sets Light or Dark mode and persists it to PlayerPrefs.
        /// </summary>
        public static void SetDarkMode(bool dark)
        {
            EnsureInitialized();
            if (_isDarkMode == dark)
            {
                return;
            }

            _isDarkMode = dark;
            PlayerPrefs.SetInt(PrefKey, dark ? 1 : 0);
            PlayerPrefs.Save();
            OnThemeChanged?.Invoke(_isDarkMode);
        }

        /// <summary>
        /// Resolves a semantic role color for the current Light/Dark mode.
        /// </summary>
        public static Color GetColor(NeoColorRole role)
        {
            bool dark = IsDarkMode;
            switch (role)
            {
                case NeoColorRole.CanvasBg:              return dark ? DarkCanvas        : LightCanvas;
                case NeoColorRole.SurfaceCard:           return dark ? DarkSurface       : LightSurface;
                case NeoColorRole.SurfaceAlt:            return dark ? DarkContainerLow  : LightContainerLow;
                case NeoColorRole.SurfaceContainer:      return dark ? DarkContainer     : LightContainer;
                case NeoColorRole.HudBar:                return HudSurface;
                case NeoColorRole.HudSurfaceTranslucent: return HudSurface85;
                case NeoColorRole.OnHudText:             return OnHudSurface;
                case NeoColorRole.HudMuted:              return HudMutedColor;
                case NeoColorRole.HudOutline:            return HudOutlineColor;
                case NeoColorRole.PrimaryText:           return dark ? DarkPrimary       : LightPrimary;
                case NeoColorRole.InkText:               return dark ? DarkOnBackground  : InkBlack;
                case NeoColorRole.MutedText:             return dark ? DarkMuted         : LightMuted;
                case NeoColorRole.OnPopText:             return InkBlack;
                case NeoColorRole.Outline:               return dark ? DarkOutline       : LightOutline;
                case NeoColorRole.OutlineVariant:        return dark ? DarkOutlineVariant: LightOutlineVariant;
                case NeoColorRole.Divider:               return dark ? DarkOutlineVariant: LightOutlineVariant;
                case NeoColorRole.LightSurfaceFixed:     return LightSurfaceFixedColor;
                case NeoColorRole.LightOutlineFixed:     return InkBlack;
                case NeoColorRole.LightPrimaryFixed:     return LightPrimary;
                case NeoColorRole.PopYellow:             return PopYellow;
                case NeoColorRole.PopBlue:               return PopBlue;
                case NeoColorRole.PopGreen:              return PopGreen;
                case NeoColorRole.PopPurple:             return PopPurple;
                case NeoColorRole.PopRed:                return PopRed;
                case NeoColorRole.PopOrange:             return PopOrange;
                case NeoColorRole.PopPink:               return PopPink;
                case NeoColorRole.PopCyan:               return PopCyan;
                default:                                 return Color.white;
            }
        }

        /// <summary>
        /// Returns the crisp border outline color for the current mode.
        /// </summary>
        public static Color GetBorderColor() => IsDarkMode ? DarkOutline : LightOutline;

        /// <summary>
        /// Returns the solid vertical offset shadow color (always #111315).
        /// </summary>
        public static Color GetShadowColor() => InkBlack;

        /// <summary>
        /// Returns the exact Stitch category badge color for a catalog laptop by index.
        /// </summary>
        public static Color GetCatalogAccentColor(int index)
        {
            if (index < 0) index = 0;
            return CatalogCycle[index % CatalogCycle.Length];
        }
    }
}
