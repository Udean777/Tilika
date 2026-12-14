using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Tilika.AR
{
    /// <summary>
    /// Handles full 360-degree 1-finger rotation (yaw + pitch around object center)
    /// and 2-finger pinch-to-zoom scaling on the placed 3D laptop.
    /// </summary>
    public class ObjectTransformGesture : MonoBehaviour
    {
        [SerializeField] private Camera _arCamera;
        [SerializeField] private PlanePlacementController _placementController;
        [SerializeField] private float _rotationSpeed = 0.35f;
        [SerializeField] private float _dragStartThresholdPixels = 6f;
        [SerializeField] private float _moveSmoothSpeed = 14f;
        [SerializeField] private float _pinchScaleSensitivity = 0.0025f;
        [SerializeField] private float _minScale = 0.5f;
        [SerializeField] private float _maxScale = 2.5f;

        private static readonly List<RaycastResult> UiRaycastHits = new List<RaycastResult>();

        private Transform _targetTransform;
        private Vector3 _initialScale = Vector3.one;
        private Vector3 _localPivotOffset = new Vector3(0f, 0.08f, 0f);

        private int _activeFingerId = -1;
        private Vector2 _touchStartPos;
        private Vector2 _lastTouchPos;
        private bool _isDraggingRotation;
        private bool _isDraggingMove;
        private bool _hasMoveTarget;
        private Vector3 _moveTargetPos;
        private ARPlane _lastMoveHitPlane;
        private float _previousPinchDistance;

        /// <summary>
        /// When true, 1-finger drag repositions the laptop on the ground instead of rotating it.
        /// </summary>
        public bool IsMoveMode { get; private set; }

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

        /// <summary>
        /// Assigns the spawned laptop transform to be manipulated by gestures.
        /// </summary>
        public void SetTarget(Transform target)
        {
            _targetTransform = target;
            _initialScale = target != null ? target.localScale : Vector3.one;
            _localPivotOffset = ComputeLocalBoundsCenter(target);
            if (target == null)
            {
                IsMoveMode = false;
            }
            ResetTouchState();
        }

        /// <summary>
        /// Switches 1-finger drag between ground repositioning (true) and 360-degree rotation (false).
        /// </summary>
        public void SetMoveMode(bool moveModeEnabled)
        {
            if (IsMoveMode == moveModeEnabled)
            {
                return;
            }

            if (!moveModeEnabled && _isDraggingMove)
            {
                CommitMoveDrag();
            }

            IsMoveMode = moveModeEnabled;
            ResetTouchState();
        }

        private void Update()
        {
            if (_targetTransform == null)
            {
                return;
            }

            if (_arCamera == null)
            {
                _arCamera = Camera.main;
            }

            int touchCount = Touch.activeTouches.Count;
            if (touchCount == 1)
            {
                _previousPinchDistance = 0f;
                if (IsMoveMode)
                {
                    HandleSingleFingerMove(Touch.activeTouches[0]);
                }
                else
                {
                    HandleSingleFingerRotation(Touch.activeTouches[0]);
                }
            }
            else if (touchCount >= 2)
            {
                if (_isDraggingMove)
                {
                    CommitMoveDrag();
                }

                _activeFingerId = -1;
                _isDraggingRotation = false;
                HandlePinchZoom(Touch.activeTouches[0], Touch.activeTouches[1]);
            }
            else
            {
                if (_isDraggingMove && (Mouse.current == null || !Mouse.current.leftButton.isPressed))
                {
                    CommitMoveDrag();
                }

                ResetTouchState();
                if (Mouse.current != null)
                {
                    HandleEditorMouseFallback();
                }
            }
        }

        private void HandleSingleFingerMove(Touch touch)
        {
            if (_placementController == null)
            {
                return;
            }

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                if (IsPointerOverUI(touch.screenPosition))
                {
                    _activeFingerId = -1;
                    return;
                }

                _activeFingerId = touch.touchId;
                _isDraggingMove = true;
                _hasMoveTarget = false;
                _lastMoveHitPlane = null;
                _placementController.DetachForMove();
                UpdateMoveTarget(touch.screenPosition);
                return;
            }

            if (touch.touchId != _activeFingerId || !_isDraggingMove)
            {
                return;
            }

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                CommitMoveDrag();
                return;
            }

            if (UpdateMoveTarget(touch.screenPosition))
            {
                SmoothMoveTowardsTarget();
            }
        }

        private bool UpdateMoveTarget(Vector2 screenPosition)
        {
            if (_placementController != null && _placementController.RaycastGround(screenPosition, out Pose hitPose, out ARPlane hitPlane))
            {
                _moveTargetPos = hitPose.position;
                _lastMoveHitPlane = hitPlane;
                _hasMoveTarget = true;
                return true;
            }

            return _hasMoveTarget;
        }

        private void SmoothMoveTowardsTarget()
        {
            if (_targetTransform == null || !_hasMoveTarget)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-_moveSmoothSpeed * Time.deltaTime);
            _targetTransform.position = Vector3.Lerp(_targetTransform.position, _moveTargetPos, t);
        }

        private void CommitMoveDrag()
        {
            if (!_isDraggingMove)
            {
                return;
            }

            _isDraggingMove = false;
            _activeFingerId = -1;

            if (_targetTransform != null && _placementController != null)
            {
                Vector3 finalPos = _hasMoveTarget ? _moveTargetPos : _targetTransform.position;
                _placementController.MoveTo(finalPos, _lastMoveHitPlane);
            }

            _hasMoveTarget = false;
            _lastMoveHitPlane = null;
        }

        private void HandleSingleFingerRotation(Touch touch)
        {
            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                if (IsPointerOverUI(touch.screenPosition))
                {
                    _activeFingerId = -1;
                    return;
                }

                _activeFingerId = touch.touchId;
                _touchStartPos = touch.screenPosition;
                _lastTouchPos = touch.screenPosition;
                _isDraggingRotation = false;
                return;
            }

            if (touch.touchId != _activeFingerId)
            {
                return;
            }

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                _activeFingerId = -1;
                _isDraggingRotation = false;
                return;
            }

            Vector2 currentPos = touch.screenPosition;
            if (!_isDraggingRotation)
            {
                if (Vector2.Distance(_touchStartPos, currentPos) < _dragStartThresholdPixels)
                {
                    return;
                }

                _isDraggingRotation = true;
                _lastTouchPos = currentPos;
                return;
            }

            Vector2 delta = currentPos - _lastTouchPos;
            _lastTouchPos = currentPos;

            if (delta.sqrMagnitude > 0.001f)
            {
                ApplyFull360Rotation(delta);
            }
        }

        private void HandlePinchZoom(Touch first, Touch second)
        {
            if (IsPointerOverUI(first.screenPosition) || IsPointerOverUI(second.screenPosition))
            {
                return;
            }

            float currentDistance = Vector2.Distance(first.screenPosition, second.screenPosition);
            if (_previousPinchDistance > 0.01f)
            {
                float delta = currentDistance - _previousPinchDistance;
                ApplyScaleDelta(delta * _pinchScaleSensitivity);
            }

            _previousPinchDistance = currentDistance;
        }

        private void HandleEditorMouseFallback()
        {
            Mouse mouse = Mouse.current;
            Vector2 mousePos = mouse.position.ReadValue();

            if (IsMoveMode && _placementController != null)
            {
                if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI(mousePos))
                {
                    _isDraggingMove = true;
                    _hasMoveTarget = false;
                    _lastMoveHitPlane = null;
                    _placementController.DetachForMove();
                    UpdateMoveTarget(mousePos);
                }
                else if (mouse.leftButton.isPressed && _isDraggingMove)
                {
                    if (UpdateMoveTarget(mousePos))
                    {
                        SmoothMoveTowardsTarget();
                    }
                }
                else if (mouse.leftButton.wasReleasedThisFrame && _isDraggingMove)
                {
                    CommitMoveDrag();
                }
            }

            if (IsPointerOverUI(mousePos))
            {
                return;
            }

            if (!IsMoveMode && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude > 0.001f)
                {
                    ApplyFull360Rotation(delta * 1.4f);
                }
            }

            float scrollY = mouse.scroll.y.ReadValue();
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                ApplyScaleDelta(scrollY * 0.001f);
            }
        }

        private void ApplyFull360Rotation(Vector2 screenDelta)
        {
            Vector3 worldPivot = _targetTransform.TransformPoint(_localPivotOffset);
            Vector3 camRight = _arCamera != null ? _arCamera.transform.right : Vector3.right;
            Vector3 camUp = _arCamera != null ? _arCamera.transform.up : Vector3.up;

            // Horizontal drag -> 360° yaw around camera up axis
            _targetTransform.RotateAround(worldPivot, camUp, -screenDelta.x * _rotationSpeed);
            // Vertical drag -> 360° pitch around camera right axis (view top, bottom, sides)
            _targetTransform.RotateAround(worldPivot, camRight, screenDelta.y * _rotationSpeed);
        }

        private void ApplyScaleDelta(float scaleDelta)
        {
            float currentFactor = _targetTransform.localScale.x / Mathf.Max(0.0001f, _initialScale.x);
            float nextFactor = Mathf.Clamp(currentFactor + scaleDelta, _minScale, _maxScale);
            _targetTransform.localScale = _initialScale * nextFactor;
        }

        private void ResetTouchState()
        {
            _activeFingerId = -1;
            _isDraggingRotation = false;
            _previousPinchDistance = 0f;
        }

        private static Vector3 ComputeLocalBoundsCenter(Transform target)
        {
            if (target == null)
            {
                return Vector3.zero;
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Vector3(0f, 0.08f, 0f);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return target.InverseTransformPoint(bounds.center);
        }

        private static bool IsPointerOverUI(Vector2 screenPosition)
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
