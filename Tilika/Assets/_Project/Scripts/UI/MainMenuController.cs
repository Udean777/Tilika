using Tilika.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Tilika.UI
{
    /// <summary>
    /// Controls navigation and runtime Light/Dark theme toggling on the Main Menu scene.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject _homePanel;
        [SerializeField] private GameObject _catalogPanel;
        [SerializeField] private GameObject _guidePanel;
        [SerializeField] private GameObject _aboutPanel;

        [Header("Home Buttons")]
        [SerializeField] private Button _openCatalogButton;
        [SerializeField] private Button _scanMitraButton;
        [SerializeField] private Button _openGuideButton;
        [SerializeField] private Button _openAboutButton;
        [SerializeField] private Button _quitButton;

        [Header("Theme Toggle")]
        [SerializeField] private Button _themeToggleButton;
        [SerializeField] private TMP_Text _themeToggleLabel;
        [SerializeField] private Image _themeToggleIcon;
        [SerializeField] private Sprite _lightModeIcon;
        [SerializeField] private Sprite _darkModeIcon;

        [Header("Back Buttons")]
        [SerializeField] private Button _catalogBackButton;
        [SerializeField] private Button _guideBackButton;
        [SerializeField] private Button _aboutBackButton;

        private void Awake()
        {
            if (_openCatalogButton != null) _openCatalogButton.onClick.AddListener(ShowCatalog);
            if (_scanMitraButton != null) _scanMitraButton.onClick.AddListener(AppSceneManager.LoadARScanMitra);
            if (_openGuideButton != null) _openGuideButton.onClick.AddListener(ShowGuide);
            if (_openAboutButton != null) _openAboutButton.onClick.AddListener(ShowAbout);
            if (_quitButton != null) _quitButton.onClick.AddListener(AppSceneManager.QuitApplication);
            if (_themeToggleButton != null) _themeToggleButton.onClick.AddListener(OnThemeToggleClicked);

            if (_catalogBackButton != null) _catalogBackButton.onClick.AddListener(ShowHome);
            if (_guideBackButton != null) _guideBackButton.onClick.AddListener(ShowHome);
            if (_aboutBackButton != null) _aboutBackButton.onClick.AddListener(ShowHome);
        }

        private void OnEnable()
        {
            NeoThemeManager.OnThemeChanged += HandleThemeChanged;
            UpdateThemeVisuals();
        }

        private void OnDisable()
        {
            NeoThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void HandleThemeChanged(bool _)
        {
            UpdateThemeVisuals();
        }

        private void Start()
        {
            UpdateThemeVisuals();
            ShowHome();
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
            if (_homePanel != null && _homePanel.activeSelf)
            {
                AppSceneManager.QuitApplication();
                return;
            }

            ShowHome();
        }

        private void OnThemeToggleClicked()
        {
            NeoThemeManager.ToggleTheme();
            UpdateThemeVisuals();
        }

        private void UpdateThemeVisuals()
        {
            bool dark = NeoThemeManager.IsDarkMode;
            if (_themeToggleLabel != null)
            {
                _themeToggleLabel.text = dark ? "Tema Gelap" : "Tema Terang";
            }

            if (_themeToggleIcon != null)
            {
                Sprite target = dark ? _darkModeIcon : _lightModeIcon;
                if (target != null)
                {
                    _themeToggleIcon.sprite = target;
                }
            }
        }

        /// <summary>
        /// Displays the main home navigation panel.
        /// </summary>
        public void ShowHome()
        {
            SetActivePanel(_homePanel);
        }

        /// <summary>
        /// Displays the laptop model selection catalog panel.
        /// </summary>
        public void ShowCatalog()
        {
            SetActivePanel(_catalogPanel);
        }

        /// <summary>
        /// Displays the usage guide panel.
        /// </summary>
        public void ShowGuide()
        {
            SetActivePanel(_guidePanel);
        }

        /// <summary>
        /// Displays the about application panel.
        /// </summary>
        public void ShowAbout()
        {
            SetActivePanel(_aboutPanel);
        }

        private void SetActivePanel(GameObject active)
        {
            if (_homePanel != null) _homePanel.SetActive(_homePanel == active);
            if (_catalogPanel != null) _catalogPanel.SetActive(_catalogPanel == active);
            if (_guidePanel != null) _guidePanel.SetActive(_guidePanel == active);
            if (_aboutPanel != null) _aboutPanel.SetActive(_aboutPanel == active);
        }
    }
}
