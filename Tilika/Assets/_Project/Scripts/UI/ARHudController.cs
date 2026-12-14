using Tilika.AR;
using Tilika.Core;
using Tilika.Data;
using Tilika.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Tilika.UI
{
    /// <summary>
    /// Coordinates AR HUD buttons, status guidance text, status pills, Exploded View toggle, and ComponentInfoModal.
    /// Supports both AR Markerless and Scan Unit Mitra scenes.
    /// </summary>
    public class ARHudController : MonoBehaviour
    {
        [Header("Scene Controllers (Optional per Mode)")]
        [SerializeField] private PlanePlacementController _placementController;
        [SerializeField] private MitraScanController _mitraScanController;
        [SerializeField] private ObjectTransformGesture _transformGesture;
        [SerializeField] private ComponentRaycaster _componentRaycaster;
        [SerializeField] private ARAvailabilityMonitor _availabilityMonitor;

        [Header("UI Elements")]
        [SerializeField] private GameObject _topHudGroup;
        [SerializeField] private GameObject _bottomHudGroup;
        [SerializeField] private TMP_Text _statusBannerText;
        [SerializeField] private TMP_Text _activeLaptopPillText;
        [SerializeField] private TMP_Text _planeStatusPillText;
        [SerializeField] private GameObject _mitraReticleOverlay;
        [SerializeField] private GameObject _mitraActionContainer;
        [SerializeField] private Button _explodedViewButton;
        [SerializeField] private TMP_Text _explodedButtonLabel;
        [SerializeField] private Button _movePositionButton;
        [SerializeField] private TMP_Text _moveButtonLabel;
        [SerializeField] private Button _resetPositionButton;
        [SerializeField] private TMP_Text _resetButtonLabel;
        [SerializeField] private Button _backToMenuButton;
        [SerializeField] private ComponentInfoModal _infoModal;

        [Header("AR Availability Overlay")]
        [SerializeField] private GameObject _availabilityOverlay;
        [SerializeField] private TMP_Text _availabilityTitleText;
        [SerializeField] private TMP_Text _availabilityMessageText;
        [SerializeField] private Button _availabilityActionButton;
        [SerializeField] private TMP_Text _availabilityActionLabel;
        [SerializeField] private Button _availabilityBackButton;

        [Header("Mode Configuration")]
        [SerializeField] private bool _isMitraScanMode;

        private ExplodedViewController _activeExplodedController;
        private ARAvailabilityStatus _currentAvailability = ARAvailabilityStatus.Ready;

        private void Awake()
        {
            if (_explodedViewButton != null) _explodedViewButton.onClick.AddListener(OnExplodedButtonClicked);
            if (_movePositionButton != null) _movePositionButton.onClick.AddListener(OnMoveButtonClicked);
            if (_resetPositionButton != null) _resetPositionButton.onClick.AddListener(OnResetButtonClicked);
            if (_backToMenuButton != null) _backToMenuButton.onClick.AddListener(NavigateBack);
            if (_availabilityBackButton != null) _availabilityBackButton.onClick.AddListener(NavigateBack);
            if (_availabilityActionButton != null) _availabilityActionButton.onClick.AddListener(OnAvailabilityActionClicked);
            if (_availabilityOverlay != null) _availabilityOverlay.SetActive(false);
        }

        private void OnEnable()
        {
            if (_placementController != null)
            {
                _placementController.OnLaptopPlaced += HandleLaptopActive;
                _placementController.OnPlacementReset += HandleLaptopCleared;
                _placementController.OnPlaneCountChanged += HandlePlaneCountChanged;
            }

            if (_mitraScanController != null)
            {
                _mitraScanController.OnMitraUnitDetected += HandleLaptopActive;
                _mitraScanController.OnMitraUnitLost += HandleLaptopCleared;
            }

            if (_componentRaycaster != null)
            {
                _componentRaycaster.OnComponentSelected += HandleComponentSelected;
            }

            if (_availabilityMonitor != null)
            {
                _availabilityMonitor.OnAvailabilityChanged += HandleAvailabilityChanged;
                HandleAvailabilityChanged(_availabilityMonitor.CurrentStatus, string.Empty, string.Empty);
            }
        }

        private void OnDisable()
        {
            if (_placementController != null)
            {
                _placementController.OnLaptopPlaced -= HandleLaptopActive;
                _placementController.OnPlacementReset -= HandleLaptopCleared;
                _placementController.OnPlaneCountChanged -= HandlePlaneCountChanged;
            }

            if (_mitraScanController != null)
            {
                _mitraScanController.OnMitraUnitDetected -= HandleLaptopActive;
                _mitraScanController.OnMitraUnitLost -= HandleLaptopCleared;
            }

            if (_componentRaycaster != null)
            {
                _componentRaycaster.OnComponentSelected -= HandleComponentSelected;
            }

            if (_availabilityMonitor != null)
            {
                _availabilityMonitor.OnAvailabilityChanged -= HandleAvailabilityChanged;
            }
        }

        private void Start()
        {
            string activeLaptopId = ResolveActiveLaptopId();
            ComponentRepository.EnsureModelLoaded(activeLaptopId);
            UpdateActiveLaptopPill();
            HandleLaptopCleared();

            if (_resetPositionButton != null)
            {
                _resetPositionButton.gameObject.SetActive(!_isMitraScanMode);
            }

            if (_movePositionButton != null)
            {
                _movePositionButton.gameObject.SetActive(!_isMitraScanMode);
            }
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                NavigateBack();
            }
        }

        private void NavigateBack()
        {
            if (_infoModal != null && _infoModal.IsOpen)
            {
                _infoModal.Hide();
                return;
            }

            AppSceneManager.LoadMainMenu();
        }

        private void UpdateActiveLaptopPill()
        {
            if (_activeLaptopPillText == null || _isMitraScanMode)
            {
                return;
            }

            string name = SelectedLaptopContext.Current != null && !string.IsNullOrEmpty(SelectedLaptopContext.Current.displayName)
                ? SelectedLaptopContext.Current.displayName
                : "MacBook Air M4 13\"";
            _activeLaptopPillText.text = name;
        }

        private void HandleLaptopActive(GameObject laptopInstance)
        {
            _activeExplodedController = laptopInstance != null
                ? laptopInstance.GetComponent<ExplodedViewController>()
                : null;

            if (_componentRaycaster != null)
            {
                _componentRaycaster.SuppressCurrentTap(0.25f);
            }

            if (_transformGesture != null && laptopInstance != null)
            {
                _transformGesture.SetTarget(laptopInstance.transform);
            }

            if (_explodedViewButton != null)
            {
                _explodedViewButton.interactable = _activeExplodedController != null;
            }

            if (_movePositionButton != null)
            {
                _movePositionButton.interactable = !_isMitraScanMode;
            }

            if (_mitraReticleOverlay != null)
            {
                _mitraReticleOverlay.SetActive(false);
            }

            if (_mitraActionContainer != null)
            {
                _mitraActionContainer.SetActive(true);
            }

            if (_planeStatusPillText != null && !_isMitraScanMode)
            {
                _planeStatusPillText.text = "Model Terpasang";
            }

            SetMoveModeActive(false);
            UpdateExplodedButtonLabel();
            UpdateResetButtonLabel(true);
            SetStatusBanner("Ketuk komponen 3D untuk info, geser 1 jari untuk putar, cubit 2 jari untuk zoom.");
        }

        private void HandleLaptopCleared()
        {
            _activeExplodedController = null;
            SetMoveModeActive(false);
            if (_transformGesture != null)
            {
                _transformGesture.SetTarget(null);
            }

            if (_componentRaycaster != null)
            {
                _componentRaycaster.ClearSelection();
            }

            if (_explodedViewButton != null)
            {
                _explodedViewButton.interactable = false;
            }

            if (_movePositionButton != null)
            {
                _movePositionButton.interactable = false;
            }

            if (_mitraReticleOverlay != null)
            {
                _mitraReticleOverlay.SetActive(_isMitraScanMode);
            }

            if (_mitraActionContainer != null)
            {
                _mitraActionContainer.SetActive(false);
            }

            UpdateExplodedButtonLabel();
            UpdateResetButtonLabel(false);
            if (_isMitraScanMode)
            {
                SetStatusBanner("Arahkan kamera ke stiker penanda resmi pada unit laptop mitra terdaftar.");
            }
            else
            {
                HandlePlaneCountChanged(_placementController != null ? _placementController.DetectedPlaneCount : 0);
            }
        }

        private void HandlePlaneCountChanged(int count)
        {
            if (_isMitraScanMode || (_placementController != null && _placementController.SpawnedLaptop != null))
            {
                return;
            }

            if (_planeStatusPillText != null)
            {
                _planeStatusPillText.text = count > 0 ? "Bidang Terdeteksi" : "Mencari Bidang...";
            }

            if (count > 0)
            {
                SetStatusBanner($"Bidang datar terdeteksi ({count}). Ketuk bidang di layar untuk menaruh laptop.");
            }
            else
            {
                SetStatusBanner("Gerakkan kamera ke meja/lantai datar, atau tekan Taruh di Depan.");
            }
        }

        private void HandleComponentSelected(InteractableComponent part)
        {
            if (part == null || _infoModal == null)
            {
                return;
            }

            string activeLaptopId = ResolveActiveLaptopId();
            ComponentInfo info = ComponentRepository.GetById(part.ComponentId, activeLaptopId);
            if (info == null)
            {
                Debug.LogWarning($"[ARHudController] Component data not found for ID: {part.ComponentId} (laptop: {activeLaptopId})");
                return;
            }

            SetHudVisible(false);
            _infoModal.Show(info, activeLaptopId, () =>
            {
                SetHudVisible(true);
                if (_componentRaycaster != null)
                {
                    _componentRaycaster.ClearSelection();
                }
            });
        }

        private void SetHudVisible(bool visible)
        {
            if (_topHudGroup != null) _topHudGroup.SetActive(visible);
            if (_bottomHudGroup != null) _bottomHudGroup.SetActive(visible);
        }

        private string ResolveActiveLaptopId()
        {
            if (_isMitraScanMode)
            {
                return "macbook_air_m4_13";
            }

            return SelectedLaptopContext.Current != null ? SelectedLaptopContext.Current.id : null;
        }

        private void OnExplodedButtonClicked()
        {
            if (_activeExplodedController == null)
            {
                return;
            }

            _activeExplodedController.ToggleExploded();
            UpdateExplodedButtonLabel();
        }

        private void OnMoveButtonClicked()
        {
            if (_transformGesture == null || _placementController == null || _placementController.SpawnedLaptop == null)
            {
                return;
            }

            if (_infoModal != null)
            {
                _infoModal.Hide();
            }

            SetMoveModeActive(!_transformGesture.IsMoveMode);
        }

        private void SetMoveModeActive(bool active)
        {
            if (_transformGesture != null)
            {
                _transformGesture.SetMoveMode(active);
            }

            if (_componentRaycaster != null)
            {
                if (active)
                {
                    _componentRaycaster.ClearSelection();
                }

                _componentRaycaster.enabled = !active;
            }

            if (_moveButtonLabel != null)
            {
                _moveButtonLabel.text = active ? "Selesai" : "Pindah";
            }

            if (_placementController != null && _placementController.SpawnedLaptop != null)
            {
                _placementController.SetPlaneVisualsVisible(active);
                SetStatusBanner(active
                    ? "Mode Pindah: seret 1 jari di lantai/meja untuk memindahkan laptop, tekan Selesai jika sudah."
                    : "Ketuk komponen 3D untuk info, geser 1 jari untuk putar, cubit 2 jari untuk zoom.");
            }
        }

        private void OnResetButtonClicked()
        {
            SetMoveModeActive(false);

            if (_infoModal != null)
            {
                _infoModal.Hide();
            }

            if (_placementController == null)
            {
                return;
            }

            if (_placementController.SpawnedLaptop != null)
            {
                _placementController.ResetPlacement();
            }
            else
            {
                _placementController.PlaceInFrontOfCamera();
            }
        }

        private void UpdateResetButtonLabel(bool hasLaptop)
        {
            if (_resetButtonLabel != null)
            {
                _resetButtonLabel.text = hasLaptop ? "Reset Posisi" : "Taruh di Depan";
            }
        }

        private void UpdateExplodedButtonLabel()
        {
            if (_explodedButtonLabel == null)
            {
                return;
            }

            bool exploded = _activeExplodedController != null && _activeExplodedController.IsExploded;
            _explodedButtonLabel.text = exploded ? "Tutup Lapis" : "Buka Komponen";
        }

        private void SetStatusBanner(string message)
        {
            if (_statusBannerText != null)
            {
                _statusBannerText.text = message;
            }
        }

        private void HandleAvailabilityChanged(ARAvailabilityStatus status, string title, string message)
        {
            _currentAvailability = status;

            if (status == ARAvailabilityStatus.Ready)
            {
                if (_availabilityOverlay != null) _availabilityOverlay.SetActive(false);
                if (_placementController == null || _placementController.SpawnedLaptop == null)
                {
                    HandleLaptopCleared();
                }
                return;
            }

            if (status == ARAvailabilityStatus.Checking)
            {
                if (_availabilityOverlay != null) _availabilityOverlay.SetActive(false);
                SetStatusBanner(string.IsNullOrEmpty(message) ? "Memeriksa dukungan ARCore & kamera..." : message);
                return;
            }

            if (_availabilityOverlay == null)
            {
                SetStatusBanner($"{title}: {message}");
                return;
            }

            _availabilityOverlay.SetActive(true);
            if (_availabilityTitleText != null) _availabilityTitleText.text = title;
            if (_availabilityMessageText != null) _availabilityMessageText.text = message;

            bool showAction = false;
            string actionText = string.Empty;

            if (status == ARAvailabilityStatus.CameraPermissionDenied)
            {
                showAction = true;
                actionText = "Izinkan Kamera";
            }
            else if (status == ARAvailabilityStatus.NeedsInstall)
            {
                showAction = true;
                actionText = "Pasang ARCore";
            }
            else if (status == ARAvailabilityStatus.Unsupported && !_isMitraScanMode && _placementController != null)
            {
                showAction = true;
                actionText = "Mode Preview 3D";
            }

            if (_availabilityActionButton != null) _availabilityActionButton.gameObject.SetActive(showAction);
            if (_availabilityActionLabel != null && showAction) _availabilityActionLabel.text = actionText;
        }

        private void OnAvailabilityActionClicked()
        {
            if (_currentAvailability == ARAvailabilityStatus.CameraPermissionDenied)
            {
                if (_availabilityMonitor != null) _availabilityMonitor.RequestCameraPermission();
            }
            else if (_currentAvailability == ARAvailabilityStatus.NeedsInstall)
            {
                if (_availabilityMonitor != null) _availabilityMonitor.OpenARCoreInstall();
            }
            else if (_currentAvailability == ARAvailabilityStatus.Unsupported && !_isMitraScanMode && _placementController != null)
            {
                if (_availabilityOverlay != null) _availabilityOverlay.SetActive(false);
                _placementController.PlaceInFrontOfCamera();
            }
        }
    }
}
