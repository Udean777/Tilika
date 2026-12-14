using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Tilika.Interaction
{
    /// <summary>
    /// Detects single taps on 3D laptop parts via Physics.Raycast using the New Input System.
    /// </summary>
    public class ComponentRaycaster : MonoBehaviour
    {
        [SerializeField] private Camera _arCamera;
        [SerializeField] private Material _highlightMaterial;
        [SerializeField] private float _maxTapMovePixels = 18f;
        [SerializeField] private float _maxTapDuration = 0.35f;
        [SerializeField] private float _raycastMaxDistance = 15f;

        private InteractableComponent _selectedComponent;
        private Vector2 _pressStartPos;
        private float _pressStartTime;
        private bool _trackingPress;
        private int _trackedFingerId = -1;
        private float _suppressUntilTime;

        /// <summary>
        /// Fired when the user taps a selectable laptop component.
        /// </summary>
        public event Action<InteractableComponent> OnComponentSelected;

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
            if (Time.unscaledTime < _suppressUntilTime)
            {
                _trackingPress = false;
                _trackedFingerId = -1;
                return;
            }

            if (_arCamera == null)
            {
                _arCamera = Camera.main;
                if (_arCamera == null) return;
            }

            if (Touch.activeTouches.Count > 0)
            {
                HandleTouchInput();
            }
            else if (Mouse.current != null)
            {
                HandleMouseInput();
            }
        }

        private void HandleTouchInput()
        {
            if (Touch.activeTouches.Count > 1)
            {
                _trackingPress = false;
                return;
            }

            Touch touch = Touch.activeTouches[0];
            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                if (IsPointerOverUI(touch.screenPosition))
                {
                    _trackingPress = false;
                    return;
                }

                _trackingPress = true;
                _trackedFingerId = touch.touchId;
                _pressStartPos = touch.screenPosition;
                _pressStartTime = Time.unscaledTime;
            }
            else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended && _trackingPress && touch.touchId == _trackedFingerId)
            {
                _trackingPress = false;
                float dist = Vector2.Distance(_pressStartPos, touch.screenPosition);
                float dur = Time.unscaledTime - _pressStartTime;
                if (dist <= _maxTapMovePixels && dur <= _maxTapDuration && !IsPointerOverUI(touch.screenPosition))
                {
                    TrySelectAtScreenPosition(touch.screenPosition);
                }
            }
            else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                _trackingPress = false;
            }
        }

        private void HandleMouseInput()
        {
            Mouse mouse = Mouse.current;
            Vector2 pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (IsPointerOverUI(pos))
                {
                    _trackingPress = false;
                    return;
                }

                _trackingPress = true;
                _pressStartPos = pos;
                _pressStartTime = Time.unscaledTime;
            }
            else if (mouse.leftButton.wasReleasedThisFrame && _trackingPress)
            {
                _trackingPress = false;
                float dist = Vector2.Distance(_pressStartPos, pos);
                float dur = Time.unscaledTime - _pressStartTime;
                if (dist <= _maxTapMovePixels && dur <= _maxTapDuration && !IsPointerOverUI(pos))
                {
                    TrySelectAtScreenPosition(pos);
                }
            }
        }

        private void TrySelectAtScreenPosition(Vector2 screenPosition)
        {
            Ray ray = _arCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, _raycastMaxDistance))
            {
                return;
            }

            InteractableComponent part = hit.collider.GetComponentInParent<InteractableComponent>();
            if (part == null || !part.IsSelectable)
            {
                return;
            }

            SelectComponent(part);
        }

        /// <summary>
        /// Highlights the given component and raises OnComponentSelected.
        /// </summary>
        public void SelectComponent(InteractableComponent part)
        {
            if (_selectedComponent != null && _selectedComponent != part)
            {
                _selectedComponent.SetHighlighted(false, _highlightMaterial);
            }

            _selectedComponent = part;
            if (_selectedComponent != null)
            {
                _selectedComponent.SetHighlighted(true, _highlightMaterial);
                OnComponentSelected?.Invoke(_selectedComponent);
            }
        }

        /// <summary>
        /// Cancels any in-progress tap and ignores new taps briefly (e.g., right after placing an AR laptop).
        /// </summary>
        public void SuppressCurrentTap(float cooldownSeconds = 0.25f)
        {
            _trackingPress = false;
            _trackedFingerId = -1;
            _suppressUntilTime = Mathf.Max(_suppressUntilTime, Time.unscaledTime + Mathf.Max(0f, cooldownSeconds));
        }

        /// <summary>
        /// Clears any active component highlight.
        /// </summary>
        public void ClearSelection()
        {
            if (_selectedComponent != null)
            {
                _selectedComponent.SetHighlighted(false, _highlightMaterial);
                _selectedComponent = null;
            }
        }

        private static readonly System.Collections.Generic.List<RaycastResult> UiRaycastHits =
            new System.Collections.Generic.List<RaycastResult>();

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
