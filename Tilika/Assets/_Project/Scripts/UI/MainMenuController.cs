using Tilika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Controls navigation on the Main Menu scene (Catalog, Scan Mitra, Guide, About, Exit).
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

            if (_catalogBackButton != null) _catalogBackButton.onClick.AddListener(ShowHome);
            if (_guideBackButton != null) _guideBackButton.onClick.AddListener(ShowHome);
            if (_aboutBackButton != null) _aboutBackButton.onClick.AddListener(ShowHome);
        }

        private void Start()
        {
            ShowHome();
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
