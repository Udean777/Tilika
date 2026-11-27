using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Tilika.AR
{
    /// <summary>
    /// Tracks registered partner laptop reference images and spawns the 3D overlay on detection.
    /// </summary>
    public class MitraScanController : MonoBehaviour
    {
        [SerializeField] private ARTrackedImageManager _trackedImageManager;
        [SerializeField] private GameObject _mitraLaptopPrefab;
        [SerializeField] private Vector3 _overlayLocalOffset = new Vector3(0f, 0.01f, 0f);

        private readonly Dictionary<TrackableId, GameObject> _spawnedOverlays = new Dictionary<TrackableId, GameObject>();

        /// <summary>
        /// Active tracked laptop overlay instance (if any).
        /// </summary>
        public GameObject ActiveOverlay { get; private set; }

        /// <summary>
        /// Fired when a registered partner unit image is detected and overlay is active.
        /// </summary>
        public event Action<GameObject> OnMitraUnitDetected;

        /// <summary>
        /// Fired when the tracked partner unit is removed or lost.
        /// </summary>
        public event Action OnMitraUnitLost;

        private void OnEnable()
        {
            if (_trackedImageManager != null)
            {
                _trackedImageManager.trackablesChanged.AddListener(OnTrackablesChanged);
            }
        }

        private void OnDisable()
        {
            if (_trackedImageManager != null)
            {
                _trackedImageManager.trackablesChanged.RemoveListener(OnTrackablesChanged);
            }
        }

        private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
        {
            foreach (ARTrackedImage added in args.added)
            {
                UpdateOverlayForImage(added);
            }

            foreach (ARTrackedImage updated in args.updated)
            {
                UpdateOverlayForImage(updated);
            }

            foreach (KeyValuePair<TrackableId, ARTrackedImage> removed in args.removed)
            {
                if (_spawnedOverlays.TryGetValue(removed.Key, out GameObject overlay))
                {
                    if (ActiveOverlay == overlay)
                    {
                        ActiveOverlay = null;
                        OnMitraUnitLost?.Invoke();
                    }

                    Destroy(overlay);
                    _spawnedOverlays.Remove(removed.Key);
                }
            }
        }

        private void UpdateOverlayForImage(ARTrackedImage trackedImage)
        {
            if (_mitraLaptopPrefab == null)
            {
                return;
            }

            bool isTracking = trackedImage.trackingState == TrackingState.Tracking;
            if (!_spawnedOverlays.TryGetValue(trackedImage.trackableId, out GameObject overlay))
            {
                overlay = Instantiate(_mitraLaptopPrefab, trackedImage.transform);
                overlay.transform.localPosition = _overlayLocalOffset;
                overlay.transform.localRotation = Quaternion.identity;
                _spawnedOverlays[trackedImage.trackableId] = overlay;
            }

            overlay.SetActive(isTracking);

            if (isTracking && ActiveOverlay != overlay)
            {
                ActiveOverlay = overlay;
                OnMitraUnitDetected?.Invoke(ActiveOverlay);
            }
            else if (!isTracking && ActiveOverlay == overlay)
            {
                ActiveOverlay = null;
                OnMitraUnitLost?.Invoke();
            }
        }
    }
}
