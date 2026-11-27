using System;
using System.Collections.Generic;
using Tilika.Core;
using Tilika.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Tilika.AR
{
    /// <summary>
    /// Detects horizontal AR planes and spawns the selected laptop 3D prefab on tap.
    /// </summary>
    public class PlanePlacementController : MonoBehaviour
    {
        [SerializeField] private ARRaycastManager _raycastManager;
        [SerializeField] private ARPlaneManager _planeManager;
        [SerializeField] private LaptopCatalogSO _fallbackCatalog;
        [SerializeField] private Camera _arCamera;
        [SerializeField] private float _fallbackDistance = 0.65f;

        private static readonly List<ARRaycastHit> RaycastHits = new List<ARRaycastHit>();
        private static readonly List<RaycastResult> UiRaycastHits = new List<RaycastResult>();

        private int _lastPlaneCount = -1;

        /// <summary>
        /// Currently spawned laptop instance in the AR scene.
        /// </summary>
        public GameObject SpawnedLaptop { get; private set; }

        /// <summary>
        /// Number of currently tracked AR planes.
        /// </summary>
        public int DetectedPlaneCount => _planeManager != null ? _planeManager.trackables.count : 0;

        /// <summary>
        /// Fired when a laptop prefab is placed on a detected plane.
        /// </summary>
        public event Action<GameObject> OnLaptopPlaced;

        /// <summary>
        /// Fired when placement is reset so the user can place the laptop again.
        /// </summary>
        public event Action OnPlacementReset;

        /// <summary>
        /// Fired when the number of detected planes changes (for live HUD feedback).
        /// </summary>
        public event Action<int> OnPlaneCountChanged;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void Awake()
        {
            if (_arCamera == null)
            {
                _arCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (SpawnedLaptop != null)
            {
                return;
            }

            int planeCount = DetectedPlaneCount;
            if (planeCount != _lastPlaneCount)
            {
                _lastPlaneCount = planeCount;
                OnPlaneCountChanged?.Invoke(planeCount);
            }

            if (_raycastManager == null)
            {
                return;
            }

            if (TryGetPlacementTap(out Vector2 screenPos))
            {
                TryPlaceAtScreenPosition(screenPos);
            }
        }

        private bool TryGetPlacementTap(out Vector2 screenPos)
        {
            screenPos = Vector2.zero;

            if (Touch.activeTouches.Count == 1)
            {
                Touch touch = Touch.activeTouches[0];
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began && !IsScreenPositionOverUI(touch.screenPosition))
                {
                    screenPos = touch.screenPosition;
                    return true;
                }
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 pos = Mouse.current.position.ReadValue();
                if (!IsScreenPositionOverUI(pos))
                {
                    screenPos = pos;
                    return true;
                }
            }

            return false;
        }

        private void TryPlaceAtScreenPosition(Vector2 screenPos)
        {
            // Try exact plane polygon first, then broader plane/feature-point fallback for fast responsiveness
            bool hit = _raycastManager.Raycast(screenPos, RaycastHits, TrackableType.PlaneWithinPolygon)
                || _raycastManager.Raycast(screenPos, RaycastHits, TrackableType.PlaneWithinBounds | TrackableType.PlaneEstimated | TrackableType.FeaturePoint);

            if (!hit || RaycastHits.Count == 0)
            {
                return;
            }

            Pose hitPose = RaycastHits[0].pose;
            SpawnLaptopAt(hitPose.position);
        }

        /// <summary>
        /// Places the laptop directly in front of the camera as a convenient fallback in low-texture rooms.
        /// </summary>
        public void PlaceInFrontOfCamera()
        {
            if (SpawnedLaptop != null)
            {
                return;
            }

            if (_arCamera == null)
            {
                _arCamera = Camera.main;
            }

            if (_arCamera == null)
            {
                return;
            }

            Vector3 forward = _arCamera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }
            forward.Normalize();

            Vector3 targetPos = _arCamera.transform.position + forward * _fallbackDistance + Vector3.down * 0.22f;
            SpawnLaptopAt(targetPos);
        }

        private void SpawnLaptopAt(Vector3 worldPosition)
        {
            GameObject prefab = ResolveLaptopPrefab();
            if (prefab == null)
            {
                Debug.LogError("[PlanePlacementController] No laptop prefab configured.");
                return;
            }

            Quaternion facingRotation = ComputeFacingCameraRotation(worldPosition);
            SpawnedLaptop = Instantiate(prefab, worldPosition, facingRotation);
            SetPlanesVisible(false);
            OnLaptopPlaced?.Invoke(SpawnedLaptop);
        }

        /// <summary>
        /// Removes the current laptop instance and re-enables plane visualization.
        /// </summary>
        public void ResetPlacement()
        {
            if (SpawnedLaptop != null)
            {
                Destroy(SpawnedLaptop);
                SpawnedLaptop = null;
            }

            _lastPlaneCount = -1;
            SetPlanesVisible(true);
            OnPlacementReset?.Invoke();
        }

        private GameObject ResolveLaptopPrefab()
        {
            if (SelectedLaptopContext.Current != null && SelectedLaptopContext.Current.laptopPrefab != null)
            {
                return SelectedLaptopContext.Current.laptopPrefab;
            }

            if (_fallbackCatalog != null)
            {
                LaptopCatalogEntry fallback = _fallbackCatalog.GetDefault();
                if (fallback != null)
                {
                    return fallback.laptopPrefab;
                }
            }

            return null;
        }

        private Quaternion ComputeFacingCameraRotation(Vector3 spawnPos)
        {
            if (_arCamera == null)
            {
                return Quaternion.identity;
            }

            Vector3 toCamera = _arCamera.transform.position - spawnPos;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 0.001f)
            {
                return Quaternion.identity;
            }

            return Quaternion.LookRotation(toCamera.normalized, Vector3.up);
        }

        private void SetPlanesVisible(bool visible)
        {
            if (_planeManager == null)
            {
                return;
            }

            _planeManager.enabled = visible;
            foreach (ARPlane plane in _planeManager.trackables)
            {
                plane.gameObject.SetActive(visible);
            }
        }

        private static bool IsScreenPositionOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            PointerEventData eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };
            UiRaycastHits.Clear();
            EventSystem.current.RaycastAll(eventData, UiRaycastHits);
            return UiRaycastHits.Count > 0;
        }
    }
}
