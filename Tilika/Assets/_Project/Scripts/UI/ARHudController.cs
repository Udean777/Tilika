using Tilika.AR;
using Tilika.Core;
using Tilika.Data;
using Tilika.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Coordinates AR HUD buttons, status guidance text, Exploded View toggle, and ComponentInfoModal.
    /// Supports both AR Markerless and Scan Unit Mitra scenes.
    /// </summary>
    public class ARHudController : MonoBehaviour
    {
        [Header("Scene Controllers (Optional per Mode)")]
        [SerializeField] private PlanePlacementController _placementController;
        [SerializeField] private MitraScanController _mitraScanController;
        [SerializeField] private ObjectTransformGesture _transformGesture;
        [SerializeField] private ComponentRaycaster _componentRaycaster;

        [Header("UI Elements")]
        [SerializeField] private TMP_Text _statusBannerText;
        [SerializeField] private Button _explodedViewButton;
        [SerializeField] private TMP_Text _explodedButtonLabel;
        [SerializeField] private Button _resetPositionButton;
        [SerializeField] private TMP_Text _resetButtonLabel;
        [SerializeField] private Button _backToMenuButton;
        [SerializeField] private ComponentInfoModal _infoModal;

        [Header("Mode Configuration")]
        [SerializeField] private bool _isMitraScanMode;

        private ExplodedViewController _activeExplodedController;

        private void Awake()
        {
            if (_explodedViewButton != null) _explodedViewButton.onClick.AddListener(OnExplodedButtonClicked);
            if (_resetPositionButton != null) _resetPositionButton.onClick.AddListener(OnResetButtonClicked);
            if (_backToMenuButton != null) _backToMenuButton.onClick.AddListener(AppSceneManager.LoadMainMenu);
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
        }

        private void Start()
        {
            ComponentRepository.EnsureLoaded();
            HandleLaptopCleared();

            if (_resetPositionButton != null)
            {
                _resetPositionButton.gameObject.SetActive(!_isMitraScanMode);
            }
        }

        private void HandleLaptopActive(GameObject laptopInstance)
        {
            _activeExplodedController = laptopInstance != null
                ? laptopInstance.GetComponent<ExplodedViewController>()
                : null;

            if (_transformGesture != null && laptopInstance != null)
            {
                _transformGesture.SetTarget(laptopInstance.transform);
            }

            if (_explodedViewButton != null)
            {
                _explodedViewButton.interactable = _activeExplodedController != null;
            }

            UpdateExplodedButtonLabel();
            UpdateResetButtonLabel(true);
            SetStatusBanner("Ketuk komponen 3D untuk info, geser 1 jari untuk putar, cubit 2 jari untuk zoom.");
        }

        private void HandleLaptopCleared()
        {
            _activeExplodedController = null;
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

            UpdateExplodedButtonLabel();
            UpdateResetButtonLabel(false);
            if (_isMitraScanMode)
            {
                SetStatusBanner("Arahkan kamera ke area terdaftar pada unit laptop mitra.");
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

            if (count > 0)
            {
                SetStatusBanner($"Bidang datar terdeteksi ({count}). Ketuk bidang biru di layar untuk menempatkan laptop.");
            }
            else
            {
                SetStatusBanner("Gerakkan kamera perlahan ke permukaan meja/lantai, atau tekan 'Taruh di Depan'.");
            }
        }

        private void HandleComponentSelected(InteractableComponent part)
        {
            if (part == null || _infoModal == null)
            {
                return;
            }

            ComponentInfo info = ComponentRepository.GetById(part.ComponentId);
            if (info == null)
            {
                Debug.LogWarning($"[ARHudController] Component data not found for ID: {part.ComponentId}");
                return;
            }

            _infoModal.Show(info, () =>
            {
                if (_componentRaycaster != null)
                {
                    _componentRaycaster.ClearSelection();
                }
            });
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

        private void OnResetButtonClicked()
        {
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
            _explodedButtonLabel.text = exploded ? "Tutup Komponen" : "Buka Komponen";
        }

        private void SetStatusBanner(string message)
        {
            if (_statusBannerText != null)
            {
                _statusBannerText.text = message;
            }
        }
    }
}
