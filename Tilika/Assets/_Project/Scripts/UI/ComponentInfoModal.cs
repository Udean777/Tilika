using System.Text;
using Tilika.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Tabbed bottom-sheet modal displaying educational information, component quick-switcher pills,
    /// and external reference links for a selected 3D laptop component.
    /// </summary>
    public class ComponentInfoModal : MonoBehaviour
    {
        [Header("Modal Root & Controls")]
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _headerCloseButton;

        [Header("Header Texts")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _categoryText;

        [Header("Component Quick-Switcher Pills")]
        [SerializeField] private Button[] _componentPillButtons;
        [SerializeField] private string[] _componentPillIds;

        [Header("Tabs (Fungsi / Rawat / Gejala / Rujukan)")]
        [SerializeField] private Button[] _tabButtons;
        [SerializeField] private GameObject[] _tabPanels;

        [Header("Content Texts")]
        [SerializeField] private TMP_Text _functionText;
        [SerializeField] private TMP_Text _maintenanceText;
        [SerializeField] private TMP_Text _damageSymptomsText;

        [Header("References Section")]
        [SerializeField] private Transform _referencesContainer;
        [SerializeField] private Button _referenceButtonTemplate;
        [SerializeField] private Sprite _articleIcon;
        [SerializeField] private Sprite _videoIcon;

        private System.Action _onClosedCallback;
        private string _activeLaptopId;
        private string _activeComponentId;
        private int _activeTabIndex;
        private bool _wired;

        private void Awake()
        {
            WireControls();

            if (_referenceButtonTemplate != null)
            {
                _referenceButtonTemplate.gameObject.SetActive(false);
            }

            if (_modalRoot != null)
            {
                _modalRoot.SetActive(false);
            }
        }

        private void WireControls()
        {
            if (_wired) return;

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Hide);
            }

            if (_headerCloseButton != null)
            {
                _headerCloseButton.onClick.AddListener(Hide);
            }

            if (_tabButtons != null)
            {
                for (int i = 0; i < _tabButtons.Length; i++)
                {
                    int idx = i;
                    if (_tabButtons[i] != null)
                    {
                        _tabButtons[i].onClick.AddListener(() => SelectTab(idx));
                    }
                }
            }

            if (_componentPillButtons != null && _componentPillIds != null)
            {
                int count = Mathf.Min(_componentPillButtons.Length, _componentPillIds.Length);
                for (int i = 0; i < count; i++)
                {
                    string compId = _componentPillIds[i];
                    if (_componentPillButtons[i] != null)
                    {
                        _componentPillButtons[i].onClick.AddListener(() => SwitchComponent(compId));
                    }
                }
            }

            _wired = true;
        }

        /// <summary>
        /// Opens the modal populated with educational data for the specified component.
        /// </summary>
        public void Show(ComponentInfo info, System.Action onClosed = null)
        {
            Show(info, null, onClosed);
        }

        /// <summary>
        /// Opens the modal populated with educational data for the specified component and active laptop model.
        /// </summary>
        public void Show(ComponentInfo info, string activeLaptopId, System.Action onClosed = null)
        {
            if (info == null)
            {
                return;
            }

            WireControls();
            _activeLaptopId = activeLaptopId;
            _onClosedCallback = onClosed;

            BindComponent(info);
            SelectTab(0);

            if (_modalRoot != null)
            {
                _modalRoot.SetActive(true);
            }
        }

        /// <summary>
        /// Switches the currently displayed component via the quick-switcher pill strip.
        /// </summary>
        public void SwitchComponent(string componentId)
        {
            if (string.IsNullOrEmpty(componentId))
            {
                return;
            }

            ComponentInfo info = ComponentRepository.GetById(componentId, _activeLaptopId);
            if (info != null)
            {
                BindComponent(info);
            }
        }

        /// <summary>
        /// Selects one of the 4 detail tabs (0=Fungsi, 1=Rawat, 2=Gejala, 3=Rujukan).
        /// </summary>
        public void SelectTab(int index)
        {
            _activeTabIndex = index;

            if (_tabPanels != null)
            {
                for (int i = 0; i < _tabPanels.Length; i++)
                {
                    if (_tabPanels[i] != null)
                    {
                        _tabPanels[i].SetActive(i == index);
                    }
                }
            }

            if (_tabButtons != null)
            {
                for (int i = 0; i < _tabButtons.Length; i++)
                {
                    Button btn = _tabButtons[i];
                    if (btn == null) continue;
                    bool active = i == index;

                    Image bg = btn.GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = active ? NeoThemeManager.PopCyan : new Color(0f, 0f, 0f, 0f);
                    }

                    Transform border = btn.transform.Find("Border");
                    if (border != null)
                    {
                        border.gameObject.SetActive(active);
                    }

                    TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                    if (label != null)
                    {
                        label.color = active
                            ? NeoThemeManager.GetColor(NeoColorRole.OnPopText)
                            : NeoThemeManager.GetColor(NeoColorRole.MutedText);
                    }
                }
            }
        }

        /// <summary>Whether the component information modal is visible.</summary>
        public bool IsOpen => _modalRoot != null && _modalRoot.activeInHierarchy;

        /// <summary>
        /// Hides the component information modal.
        /// </summary>
        public void Hide()
        {
            if (_modalRoot != null)
            {
                _modalRoot.SetActive(false);
            }

            _onClosedCallback?.Invoke();
            _onClosedCallback = null;
        }

        private void BindComponent(ComponentInfo info)
        {
            _activeComponentId = info.id;

            if (_titleText != null) _titleText.text = info.name;
            if (_categoryText != null) _categoryText.text = info.category;
            if (_functionText != null) _functionText.text = info.function;
            if (_maintenanceText != null) _maintenanceText.text = FormatBullets(info.maintenance);
            if (_damageSymptomsText != null) _damageSymptomsText.text = FormatBullets(info.damageSymptoms);

            PopulateReferences(info);
            UpdateComponentPillsVisual();
        }

        private void UpdateComponentPillsVisual()
        {
            if (_componentPillButtons == null || _componentPillIds == null)
            {
                return;
            }

            int count = Mathf.Min(_componentPillButtons.Length, _componentPillIds.Length);
            for (int i = 0; i < count; i++)
            {
                Button btn = _componentPillButtons[i];
                if (btn == null) continue;

                bool active = string.Equals(_componentPillIds[i], _activeComponentId, System.StringComparison.OrdinalIgnoreCase);

                Image bg = btn.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = active ? NeoThemeManager.PopYellow : NeoThemeManager.HudSurface;
                }

                Transform border = btn.transform.Find("Border");
                if (border != null)
                {
                    Image borderImg = border.GetComponent<Image>();
                    if (borderImg != null)
                    {
                        borderImg.color = active ? NeoThemeManager.InkBlack : NeoThemeManager.HudOutlineColor;
                    }
                }

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.color = active ? NeoThemeManager.InkBlack : NeoThemeManager.OnHudSurface;
                }
            }
        }

        private void PopulateReferences(ComponentInfo info)
        {
            if (_referencesContainer == null || _referenceButtonTemplate == null)
            {
                return;
            }

            for (int i = _referencesContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _referencesContainer.GetChild(i);
                if (child.gameObject != _referenceButtonTemplate.gameObject)
                {
                    Destroy(child.gameObject);
                }
            }

            if (info.references == null)
            {
                return;
            }

            foreach (ReferenceLink link in info.references)
            {
                Button btn = Instantiate(_referenceButtonTemplate, _referencesContainer);
                btn.gameObject.SetActive(true);

                bool isVideo = !string.IsNullOrEmpty(link.type) &&
                               (link.type.IndexOf("video", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                link.type.IndexOf("youtube", System.StringComparison.OrdinalIgnoreCase) >= 0);

                Image bg = btn.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = isVideo ? NeoThemeManager.PopPurple : NeoThemeManager.PopOrange;
                }

                Image iconImg = btn.transform.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null)
                {
                    Sprite iconSprite = isVideo ? _videoIcon : _articleIcon;
                    if (iconSprite != null)
                    {
                        iconImg.sprite = iconSprite;
                    }
                }

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = $"[{link.type}] {link.title}";
                }

                string targetUrl = link.url;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrEmpty(targetUrl))
                    {
                        Application.OpenURL(targetUrl);
                    }
                });
            }
        }

        private static string FormatBullets(System.Collections.Generic.List<string> items)
        {
            if (items == null || items.Count == 0)
            {
                return "-";
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                sb.Append("• ").Append(items[i]);
                if (i < items.Count - 1)
                {
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }
    }
}
