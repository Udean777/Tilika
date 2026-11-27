using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tilika.Core
{
    /// <summary>
    /// Centralized scene navigation and application exit controller.
    /// </summary>
    public static class AppSceneManager
    {
        public const string MainMenuScene = "01_MainMenu";
        public const string ARMarkerlessScene = "02_AR_Markerless";
        public const string ARScanMitraScene = "03_AR_ScanMitra";

        /// <summary>
        /// Loads the Home / Main Menu scene.
        /// </summary>
        public static void LoadMainMenu()
        {
            SceneManager.LoadScene(MainMenuScene);
        }

        /// <summary>
        /// Loads the Markerless Plane Detection AR scene.
        /// </summary>
        public static void LoadARMarkerless()
        {
            SceneManager.LoadScene(ARMarkerlessScene);
        }

        /// <summary>
        /// Loads the Partner Unit Tracked Image AR scene.
        /// </summary>
        public static void LoadARScanMitra()
        {
            SceneManager.LoadScene(ARScanMitraScene);
        }

        /// <summary>
        /// Exits the Android application cleanly.
        /// </summary>
        public static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
