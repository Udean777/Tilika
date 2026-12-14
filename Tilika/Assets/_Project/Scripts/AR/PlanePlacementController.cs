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
        [SerializeField] private ARAnchorManager _anchorManager;
        [SerializeField] private LaptopCatalogSO _fallbackCatalog;
        [SerializeField] private Camera _arCamera;
        [SerializeField] private float _fallbackDistance = 0.65f;
        [SerializeField] private float _assumedCameraHeight = 1.2f;
        [SerializeField] private float _maxFallbackFloorDistance = 3f;

        private static readonly List<ARRaycastHit> RaycastHits = new List<ARRaycastHit>();
        private static readonly List<RaycastResult> UiRaycastHits = new List<RaycastResult>();

        private int _lastPlaneCount = -1;
        private const float AnchorFollowTime = 0.12f;

        private ARAnchor _activeAnchor;
        private Transform _placementRoot;
        private int _anchorRequestVersion;
        private bool _planesVisible = true;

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
            if (_planeManager != null)
            {
                _planeManager.trackablesChanged.AddListener(OnPlanesChanged);
            }
        }

        private void OnDisable()
        {
            if (_planeManager != null)
            {
                _planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
            }
        }

        private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            if (_planesVisible)
            {
                return;
            }

            foreach (ARPlane plane in args.added)
            {
                SetPlaneRendererVisible(plane, false);
            }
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

        private void LateUpdate()
        {
            if (_activeAnchor == null || _placementRoot == null ||
                _activeAnchor.trackingState != TrackingState.Tracking)
            {
                return;
            }

            Transform anchorTransform = _activeAnchor.transform;
            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / AnchorFollowTime);
            _placementRoot.SetPositionAndRotation(
                Vector3.Lerp(_placementRoot.position, anchorTransform.position, blend),
                Quaternion.Slerp(_placementRoot.rotation, anchorTransform.rotation, blend));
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
            if (RaycastGround(screenPos, out Pose hitPose, out ARPlane hitPlane))
            {
                SpawnLaptopAt(hitPose.position, hitPlane);
                return;
            }

            PlaceInFrontOfCamera();
        }

        /// <summary>
        /// Raycasts against AR planes/feature points first, falling back to an estimated horizontal floor.
        /// </summary>
        public bool RaycastGround(Vector2 screenPos, out Pose pose, out ARPlane hitPlane)
        {
            pose = Pose.identity;
            hitPlane = null;

            if (_raycastManager != null)
            {
                bool hit = _raycastManager.Raycast(screenPos, RaycastHits, TrackableType.PlaneWithinPolygon)
                    || _raycastManager.Raycast(screenPos, RaycastHits, TrackableType.AllTypes);

                if (hit && RaycastHits.Count > 0)
                {
                    ARRaycastHit firstHit = RaycastHits[0];
                    pose = firstHit.pose;
                    hitPlane = firstHit.trackable as ARPlane;
                    return true;
                }
            }

            if (_arCamera == null)
            {
                _arCamera = Camera.main;
            }

            if (_arCamera == null)
            {
                return false;
            }

            Ray ray = _arCamera.ScreenPointToRay(screenPos);
            float floorY = LowestPlaneHeight(_arCamera.transform.position.y - _assumedCameraHeight);
            Plane floor = new Plane(Vector3.up, new Vector3(0f, floorY, 0f));

            if (floor.Raycast(ray, out float distance) && distance <= _maxFallbackFloorDistance)
            {
                pose = new Pose(ray.GetPoint(distance), Quaternion.identity);
                return true;
            }

            return false;
        }

        private float LowestPlaneHeight(float defaultHeight)
        {
            if (_planeManager == null || _planeManager.trackables.count == 0)
            {
                return defaultHeight;
            }

            float lowest = float.MaxValue;
            foreach (ARPlane plane in _planeManager.trackables)
            {
                lowest = Mathf.Min(lowest, plane.transform.position.y);
            }

            return lowest;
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
            SpawnLaptopAt(targetPos, null);
        }

        /// <summary>
        /// Detaches the laptop from its current anchor while the user is dragging it to a new spot.
        /// </summary>
        public void DetachForMove()
        {
            ClearActiveAnchor();
        }

        /// <summary>
        /// Moves the spawned laptop to a new world position and re-anchors it while preserving rotation and scale.
        /// </summary>
        public void MoveTo(Vector3 worldPosition, ARPlane hitPlane = null)
        {
            if (SpawnedLaptop == null)
            {
                return;
            }

            ClearActiveAnchor();
            SpawnedLaptop.transform.position = worldPosition;
            AttachLaptopToAnchor(worldPosition, hitPlane);
        }

        /// <summary>
        /// Shows or hides AR plane meshes while keeping ARPlaneManager tracking active in the background.
        /// </summary>
        public void SetPlaneVisualsVisible(bool visible)
        {
            _planesVisible = visible;
            if (_planeManager == null)
            {
                return;
            }

            foreach (ARPlane plane in _planeManager.trackables)
            {
                SetPlaneRendererVisible(plane, visible);
            }
        }

        private static void SetPlaneRendererVisible(ARPlane plane, bool visible)
        {
            if (plane != null && plane.TryGetComponent(out MeshRenderer renderer))
            {
                renderer.forceRenderingOff = !visible;
            }
        }

        private void SpawnLaptopAt(Vector3 worldPosition, ARPlane hitPlane)
        {
            GameObject prefab = ResolveLaptopPrefab();
            if (prefab == null)
            {
                Debug.LogError("[PlanePlacementController] No laptop prefab configured.");
                return;
            }

            Quaternion facingRotation = ComputeFacingCameraRotation(worldPosition);
            SpawnedLaptop = Instantiate(prefab, worldPosition, facingRotation);
            SetPlaneVisualsVisible(false);
            AttachLaptopToAnchor(worldPosition, hitPlane);
            OnLaptopPlaced?.Invoke(SpawnedLaptop);
        }

        /// <summary>
        /// Removes the current laptop instance and re-enables plane visualization.
        /// </summary>
        public void ResetPlacement()
        {
            ClearActiveAnchor();
            if (SpawnedLaptop != null)
            {
                Destroy(SpawnedLaptop);
                SpawnedLaptop = null;
            }

            _lastPlaneCount = -1;
            SetPlaneVisualsVisible(true);
            OnPlacementReset?.Invoke();
        }

        private void AttachLaptopToAnchor(Vector3 worldPosition, ARPlane hitPlane)
        {
            if (SpawnedLaptop == null || _anchorManager == null || !_anchorManager.enabled || _anchorManager.subsystem == null)
            {
                return;
            }

            int requestVersion = ++_anchorRequestVersion;
            Pose anchorPose = new Pose(worldPosition, Quaternion.identity);

            if (hitPlane != null)
            {
                try
                {
                    ARAnchor attached = _anchorManager.AttachAnchor(hitPlane, anchorPose);
                    if (attached != null)
                    {
                        BindAnchor(attached);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PlanePlacementController] AttachAnchor fallback to async: {ex.Message}");
                }
            }

            AttachAsyncAnchor(anchorPose, requestVersion);
        }

        private async void AttachAsyncAnchor(Pose anchorPose, int requestVersion)
        {
            try
            {
                var result = await _anchorManager.TryAddAnchorAsync(anchorPose);
                if (!result.status.IsSuccess() || result.value == null)
                {
                    return;
                }

                if (this == null || requestVersion != _anchorRequestVersion || SpawnedLaptop == null)
                {
                    RemoveAnchorInstance(result.value);
                    return;
                }

                BindAnchor(result.value);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlanePlacementController] TryAddAnchorAsync skipped: {ex.Message}");
            }
        }

        private void BindAnchor(ARAnchor anchor)
        {
            _activeAnchor = anchor;
            _placementRoot = new GameObject("Laptop Placement Root").transform;
            _placementRoot.SetParent(transform, false);
            _placementRoot.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
            SpawnedLaptop.transform.SetParent(_placementRoot, true);
        }

        private void ClearActiveAnchor()
        {
            _anchorRequestVersion++;
            if (_placementRoot != null)
            {
                if (SpawnedLaptop != null && SpawnedLaptop.transform.parent == _placementRoot)
                {
                    SpawnedLaptop.transform.SetParent(null, true);
                }

                Destroy(_placementRoot.gameObject);
                _placementRoot = null;
            }

            RemoveAnchorInstance(_activeAnchor);
            _activeAnchor = null;
        }

        private void RemoveAnchorInstance(ARAnchor anchor)
        {
            if (anchor == null)
            {
                return;
            }

            if (_anchorManager != null && _anchorManager.enabled && _anchorManager.subsystem != null)
            {
                _anchorManager.TryRemoveAnchor(anchor);
            }

            if (anchor != null)
            {
                Destroy(anchor.gameObject);
            }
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
