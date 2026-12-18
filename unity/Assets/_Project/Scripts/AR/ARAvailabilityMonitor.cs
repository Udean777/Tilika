using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Tilika.AR
{
    /// <summary>
    /// High-level availability state for AR camera permission and ARCore support.
    /// </summary>
    public enum ARAvailabilityStatus
    {
        Checking,
        Ready,
        CameraPermissionDenied,
        NeedsInstall,
        Unsupported
    }

    /// <summary>
    /// Monitors Android camera permission and ARSession state so the HUD can display
    /// friendly guidance or fallback actions when ARCore is unavailable or permission is denied.
    /// </summary>
    public class ARAvailabilityMonitor : MonoBehaviour
    {
        public ARAvailabilityStatus CurrentStatus { get; private set; } = ARAvailabilityStatus.Checking;

        /// <summary>
        /// Fired when AR availability changes: (status, title, message).
        /// </summary>
        public event Action<ARAvailabilityStatus, string, string> OnAvailabilityChanged;

        private bool _permissionRequested;

        private void OnEnable()
        {
            ARSession.stateChanged += HandleARSessionStateChanged;
            EvaluateAvailability(requestPermissionIfNeeded: true);
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= HandleARSessionStateChanged;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                EvaluateAvailability(requestPermissionIfNeeded: false);
            }
        }

        /// <summary>
        /// Requests Android camera permission or opens app settings if permanently denied.
        /// </summary>
        public void RequestCameraPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                EvaluateAvailability(requestPermissionIfNeeded: false);
                return;
            }

            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => EvaluateAvailability(requestPermissionIfNeeded: false);
            callbacks.PermissionDenied += _ => SetStatus(
                ARAvailabilityStatus.CameraPermissionDenied,
                "IZIN KAMERA DIPERLUKAN",
                "Tilika membutuhkan akses kamera untuk menampilkan tampilan Augmented Reality. Tekan 'IZINKAN KAMERA' untuk memberikan izin.");
            callbacks.PermissionDeniedAndDontAskAgain += _ =>
            {
                SetStatus(
                    ARAvailabilityStatus.CameraPermissionDenied,
                    "IZIN KAMERA DITOLAK",
                    "Izin kamera ditolak permanen. Buka Pengaturan Aplikasi Android untuk mengaktifkan izin Kamera bagi Tilika.");
                OpenAndroidAppSettings();
            };

            Permission.RequestUserPermission(Permission.Camera, callbacks);
#else
            EvaluateAvailability(requestPermissionIfNeeded: false);
#endif
        }

        /// <summary>
        /// Triggers ARCore installation via ARSession.Install() or Play Store fallback.
        /// </summary>
        public void OpenARCoreInstall()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(InstallARCoreRoutine());
#else
            EvaluateAvailability(requestPermissionIfNeeded: false);
#endif
        }

        private void HandleARSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            EvaluateAvailability(requestPermissionIfNeeded: false);
        }

        /// <summary>
        /// Re-evaluates camera permission and ARSession.state and notifies listeners on change.
        /// </summary>
        public void EvaluateAvailability(bool requestPermissionIfNeeded)
        {
#if UNITY_EDITOR
            SetStatus(ARAvailabilityStatus.Ready, string.Empty, string.Empty);
            return;
#else
#if UNITY_ANDROID
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                if (requestPermissionIfNeeded && !_permissionRequested)
                {
                    _permissionRequested = true;
                    RequestCameraPermission();
                    return;
                }

                SetStatus(
                    ARAvailabilityStatus.CameraPermissionDenied,
                    "IZIN KAMERA DIPERLUKAN",
                    "Tilika membutuhkan akses kamera untuk menampilkan tampilan Augmented Reality. Berikan izin kamera agar pemindaian AR dapat berjalan.");
                return;
            }
#endif

            switch (ARSession.state)
            {
                case ARSessionState.Unsupported:
                    SetStatus(
                        ARAvailabilityStatus.Unsupported,
                        "ARCORE TIDAK DIDUKUNG",
                        "Perangkat ini tidak mendukung Google Play Services for AR (ARCore). Anda tetap dapat mempelajari komponen laptop menggunakan Mode Preview 3D.");
                    break;

                case ARSessionState.NeedsInstall:
                    SetStatus(
                        ARAvailabilityStatus.NeedsInstall,
                        "PASANG GOOGLE ARCORE",
                        "Layanan Google Play Services for AR (ARCore) perlu dipasang atau diperbarui agar kamera AR dapat berjalan.");
                    break;

                case ARSessionState.None:
                case ARSessionState.CheckingAvailability:
                case ARSessionState.Installing:
                    SetStatus(
                        ARAvailabilityStatus.Checking,
                        "MEMERIKSA ARCORE",
                        "Memeriksa dukungan ARCore dan akses kamera...");
                    break;

                case ARSessionState.Ready:
                case ARSessionState.SessionInitializing:
                case ARSessionState.SessionTracking:
                default:
                    SetStatus(ARAvailabilityStatus.Ready, string.Empty, string.Empty);
                    break;
            }
#endif
        }

        private void SetStatus(ARAvailabilityStatus status, string title, string message)
        {
            CurrentStatus = status;
            OnAvailabilityChanged?.Invoke(status, title, message);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private System.Collections.IEnumerator InstallARCoreRoutine()
        {
            yield return ARSession.Install();
            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                Application.OpenURL("market://details?id=com.google.ar.core");
            }
            EvaluateAvailability(requestPermissionIfNeeded: false);
        }

        private static void OpenAndroidAppSettings()
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS"))
                {
                    string packageName = currentActivity.Call<string>("getPackageName");
                    var uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", packageName, null);
                    intent.Call<AndroidJavaObject>("setData", uri);
                    currentActivity.Call("startActivity", intent);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ARAvailabilityMonitor] Failed to open Android app settings: {ex.Message}");
            }
        }
#endif
    }
}
