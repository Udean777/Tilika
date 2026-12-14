using UnityEngine;

namespace Tilika.UI
{
    /// <summary>
    /// Keeps Android Status Bar and Navigation Bar permanently visible (non-fullscreen native app feel)
    /// and synchronizes their background color and icon contrast with Light/Dark theme or AR HUD mode.
    /// </summary>
    public class AndroidSystemBarsController : MonoBehaviour
    {
        [Tooltip("When true (e.g., on AR camera scenes), keeps dark HUD system bars with light icons.")]
        [SerializeField] private bool _forceDarkHudStyle;

        private void Awake()
        {
            ApplySystemBars();
        }

        private void OnEnable()
        {
            NeoThemeManager.OnThemeChanged += HandleThemeChanged;
            ApplySystemBars();
        }

        private void OnDisable()
        {
            NeoThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                ApplySystemBars();
            }
        }

        private void HandleThemeChanged(bool _)
        {
            ApplySystemBars();
        }

        /// <summary>
        /// Configures whether this scene forces dark HUD system bars (used by Editor scene builder).
        /// </summary>
        public void SetForceDarkHudStyle(bool forceDark)
        {
            _forceDarkHudStyle = forceDark;
            ApplySystemBars();
        }

        /// <summary>
        /// Ensures system bars remain visible and styled to match the active theme.
        /// </summary>
        public void ApplySystemBars()
        {
            Screen.fullScreen = false;

#if UNITY_ANDROID && !UNITY_EDITOR
            ApplyAndroidSystemBarsNative();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void ApplyAndroidSystemBarsNative()
        {
            try
            {
                bool useDarkBar = _forceDarkHudStyle || NeoThemeManager.IsDarkMode;
                Color barColor = _forceDarkHudStyle
                    ? NeoThemeManager.HudSurface
                    : NeoThemeManager.GetColor(NeoColorRole.CanvasBg);
                int argb = ColorToAndroidArgb(barColor);

                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) return;

                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        try
                        {
                            using (AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow"))
                            using (AndroidJavaObject decorView = window.Call<AndroidJavaObject>("getDecorView"))
                            {
                                const int FlagFullscreen = 0x00000400;
                                const int FlagForceNotFullscreen = 0x00000800;
                                const int FlagTranslucentStatus = 0x04000000;
                                const int FlagTranslucentNavigation = 0x08000000;
                                const int FlagDrawsSystemBarBackgrounds = unchecked((int)0x80000000);

                                window.Call("clearFlags", FlagFullscreen | FlagTranslucentStatus | FlagTranslucentNavigation);
                                window.Call("addFlags", FlagForceNotFullscreen | FlagDrawsSystemBarBackgrounds);
                                window.Call("setStatusBarColor", argb);
                                window.Call("setNavigationBarColor", argb);

                                int sdkInt = GetAndroidSdkInt();
                                if (sdkInt >= 30)
                                {
                                    using (AndroidJavaObject insetsController = window.Call<AndroidJavaObject>("getInsetsController"))
                                    using (AndroidJavaClass insetsType = new AndroidJavaClass("android.view.WindowInsets$Type"))
                                    {
                                        if (insetsController != null)
                                        {
                                            int barsMask = insetsType.CallStatic<int>("statusBars")
                                                         | insetsType.CallStatic<int>("navigationBars");
                                            insetsController.Call("show", barsMask);

                                            // APPEARANCE_LIGHT_STATUS_BARS (8) | APPEARANCE_LIGHT_NAVIGATION_BARS (16)
                                            const int LightStatusBars = 8;
                                            const int LightNavBars = 16;
                                            int appearanceMask = LightStatusBars | LightNavBars;
                                            int appearanceValue = useDarkBar ? 0 : appearanceMask;
                                            insetsController.Call("setSystemBarsAppearance", appearanceValue, appearanceMask);
                                        }
                                    }
                                }
                                else
                                {
                                    // API 24-29 fallback: clear immersive/fullscreen flags and set light bar icons
                                    int flags = 0;
                                    if (!useDarkBar)
                                    {
                                        flags |= 0x00002000; // SYSTEM_UI_FLAG_LIGHT_STATUS_BAR (API 23+)
                                        if (sdkInt >= 26)
                                        {
                                            flags |= 0x00000010; // SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR (API 26+)
                                        }
                                    }
                                    decorView.Call("setSystemUiVisibility", flags);
                                }
                            }
                        }
                        catch (System.Exception innerEx)
                        {
                            Debug.LogWarning($"[AndroidSystemBarsController] UI thread update skipped: {innerEx.Message}");
                        }
                    }));
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[AndroidSystemBarsController] Native bar update skipped: {ex.Message}");
            }
        }

        private static int GetAndroidSdkInt()
        {
            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                return version.GetStatic<int>("SDK_INT");
            }
        }

        private static int ColorToAndroidArgb(Color color)
        {
            Color32 c = color;
            return (c.a << 24) | (c.r << 16) | (c.g << 8) | c.b;
        }
#endif
    }
}
