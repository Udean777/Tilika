using System.Collections;
using System.Threading;
using UnityEngine;

namespace Tilika.UI
{
    /// <summary>
    /// Keeps Android Status Bar and Navigation Bar permanently visible (non-fullscreen native app feel)
    /// with a black status bar and a navigation bar styled for the active theme or AR HUD.
    /// </summary>
    public class AndroidSystemBarsController : MonoBehaviour
    {
        [Tooltip("When true (e.g., on AR camera scenes), keeps dark HUD system bars with light icons.")]
        [SerializeField] private bool _forceDarkHudStyle;

        private Coroutine _refresh;
#if UNITY_ANDROID && !UNITY_EDITOR
        private int _nativeRequest;
#endif

        private void OnEnable()
        {
            NeoThemeManager.OnThemeChanged += HandleThemeChanged;
            RefreshSystemBars();
        }

        private void OnDisable()
        {
            NeoThemeManager.OnThemeChanged -= HandleThemeChanged;
            if (_refresh != null)
            {
                StopCoroutine(_refresh);
                _refresh = null;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            Interlocked.Increment(ref _nativeRequest);
#endif
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && isActiveAndEnabled)
            {
                RefreshSystemBars();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused && isActiveAndEnabled)
            {
                RefreshSystemBars();
            }
        }

        private void HandleThemeChanged(bool _) => RefreshSystemBars();

        private void RefreshSystemBars()
        {
            if (_refresh != null)
            {
                StopCoroutine(_refresh);
            }

            ApplySystemBars();
            _refresh = StartCoroutine(RefreshAfterWindowUpdate());
        }

        private IEnumerator RefreshAfterWindowUpdate()
        {
            // Unity can update its window flags after scene activation or camera resume.
            yield return new WaitForEndOfFrame();
            ApplySystemBars();
            yield return new WaitForSecondsRealtime(0.15f);
            ApplySystemBars();
            _refresh = null;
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
            if (Screen.fullScreen)
            {
                Screen.fullScreen = false;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            ApplyAndroidSystemBarsNative();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void ApplyAndroidSystemBarsNative()
        {
            try
            {
                bool useDarkNavigationBar = _forceDarkHudStyle || NeoThemeManager.IsDarkMode;
                Color navigationBarColor = _forceDarkHudStyle
                    ? NeoThemeManager.HudSurface
                    : NeoThemeManager.GetColor(NeoColorRole.CanvasBg);
                int navigationArgb = ColorToAndroidArgb(navigationBarColor);
                int request = Interlocked.Increment(ref _nativeRequest);

                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) return;

                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        try
                        {
                            if (request != Volatile.Read(ref _nativeRequest))
                            {
                                return;
                            }

                            // The posting call can dispose its JNI wrappers before this callback runs.
                            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                            using (var currentActivity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                            using (var window = currentActivity?.Call<AndroidJavaObject>("getWindow"))
                            using (var decorView = window?.Call<AndroidJavaObject>("getDecorView"))
                            {
                                if (window == null || decorView == null)
                                {
                                    return;
                                }

                                const int FlagFullscreen = 0x00000400;
                                const int FlagForceNotFullscreen = 0x00000800;
                                const int FlagTranslucentStatus = 0x04000000;
                                const int FlagTranslucentNavigation = 0x08000000;
                                const int FlagDrawsSystemBarBackgrounds = unchecked((int)0x80000000);

                                window.Call("clearFlags", FlagFullscreen | FlagTranslucentStatus | FlagTranslucentNavigation);
                                window.Call("addFlags", FlagForceNotFullscreen | FlagDrawsSystemBarBackgrounds);
                                int sdkInt = GetAndroidSdkInt();
                                if (sdkInt >= 29)
                                {
                                    window.Call("setStatusBarContrastEnforced", false);
                                }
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

                                            // Light-bar appearance requests dark icons. Clear it for the status bar.
                                            const int LightStatusBars = 8;
                                            const int LightNavBars = 16;
                                            int appearanceMask = LightStatusBars | LightNavBars;
                                            int appearanceValue = useDarkNavigationBar ? 0 : LightNavBars;
                                            insetsController.Call("setSystemBarsAppearance", appearanceValue, appearanceMask);
                                        }
                                    }
                                }
                                else
                                {
                                    // API 24-29 fallback: clear immersive/fullscreen flags and set light bar icons
                                    const int LightNavigationBar = 0x00000010;
                                    int flags = !useDarkNavigationBar && sdkInt >= 26 ? LightNavigationBar : 0;
                                    decorView.Call("setSystemUiVisibility", flags);
                                }

                                window.Call("setStatusBarColor", unchecked((int)0xFF000000));
                                window.Call("setNavigationBarColor", navigationArgb);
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
