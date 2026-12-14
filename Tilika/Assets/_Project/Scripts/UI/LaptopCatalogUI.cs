using System.Collections.Generic;
using Tilika.Core;
using Tilika.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Dynamically populates laptop catalog cards from LaptopCatalogSO with category chip filtering.
    /// </summary>
    public class LaptopCatalogUI : MonoBehaviour
    {
        [SerializeField] private LaptopCatalogSO _catalog;
        [SerializeField] private Transform _cardContainer;
        [SerializeField] private Button _cardTemplateButton;
        [SerializeField] private Button[] _filterButtons;
        [SerializeField] private string[] _filterKeys;

        private readonly List<(GameObject card, string category)> _spawnedCards = new List<(GameObject, string)>();
        private string _activeFilter = "all";
        private bool _filtersWired;

        private void Awake()
        {
            WireFilterButtons();
        }

        private void OnEnable()
        {
            WireFilterButtons();
            NeoThemeManager.OnThemeChanged += HandleThemeChanged;
            BuildCatalogCards();
            ApplyFilter(_activeFilter);
        }

        private void OnDisable()
        {
            NeoThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void HandleThemeChanged(bool _)
        {
            UpdateFilterChipVisuals();
        }

        private void WireFilterButtons()
        {
            if (_filtersWired || _filterButtons == null || _filterKeys == null)
            {
                return;
            }

            int count = Mathf.Min(_filterButtons.Length, _filterKeys.Length);
            for (int i = 0; i < count; i++)
            {
                Button btn = _filterButtons[i];
                string key = _filterKeys[i];
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => ApplyFilter(key));
            }

            _filtersWired = true;
        }

        /// <summary>
        /// Filters the displayed catalog cards by category key ("all", "ultrabook", "gaming", "bisnis").
        /// </summary>
        public void ApplyFilter(string filterKey)
        {
            _activeFilter = string.IsNullOrEmpty(filterKey) ? "all" : filterKey;

            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                var item = _spawnedCards[i];
                if (item.card == null) continue;
                bool visible = _activeFilter == "all" ||
                               string.Equals(item.category, _activeFilter, System.StringComparison.OrdinalIgnoreCase);
                item.card.SetActive(visible);
            }

            UpdateFilterChipVisuals();

            if (_cardContainer is RectTransform containerRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
            }
        }

        private void UpdateFilterChipVisuals()
        {
            if (_filterButtons == null || _filterKeys == null)
            {
                return;
            }

            int count = Mathf.Min(_filterButtons.Length, _filterKeys.Length);
            for (int i = 0; i < count; i++)
            {
                Button btn = _filterButtons[i];
                if (btn == null) continue;

                bool isActive = string.Equals(_filterKeys[i], _activeFilter, System.StringComparison.OrdinalIgnoreCase);
                NeoThemeTarget bgTarget = btn.GetComponent<NeoThemeTarget>();
                if (bgTarget != null)
                {
                    bgTarget.Configure(isActive ? NeoColorRole.PopYellow : NeoColorRole.SurfaceCard, true, false, false);
                }

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    NeoThemeTarget lblTarget = label.GetComponent<NeoThemeTarget>();
                    if (lblTarget != null)
                    {
                        lblTarget.Configure(isActive ? NeoColorRole.OnPopText : NeoColorRole.InkText, true, false, false);
                    }
                }
            }
        }

        /// <summary>
        /// Instantiates one selectable card for each entry in LaptopCatalogSO.
        /// </summary>
        public void BuildCatalogCards()
        {
            if (_catalog == null || _cardContainer == null || _cardTemplateButton == null)
            {
                return;
            }

            _cardTemplateButton.gameObject.SetActive(false);
            _spawnedCards.Clear();

            for (int i = _cardContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _cardContainer.GetChild(i);
                if (child.gameObject != _cardTemplateButton.gameObject)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            for (int i = 0; i < _catalog.Laptops.Count; i++)
            {
                LaptopCatalogEntry entry = _catalog.Laptops[i];
                Button card = Instantiate(_cardTemplateButton, _cardContainer);
                card.gameObject.SetActive(true);
                card.name = "Card_" + entry.id;

                Transform badgeObj = card.transform.Find("Copy/BadgeRow/CategoryBadge");
                if (badgeObj != null)
                {
                    Image badgeImg = badgeObj.GetComponent<Image>();
                    if (badgeImg != null)
                    {
                        badgeImg.color = NeoThemeManager.GetCatalogAccentColor(i);
                    }

                    TMP_Text badgeText = badgeObj.Find("BadgeText")?.GetComponent<TMP_Text>();
                    if (badgeText != null)
                    {
                        badgeText.text = string.IsNullOrEmpty(entry.badgeLabel) ? "Laptop" : entry.badgeLabel;
                    }
                }

                Transform copy = card.transform.Find("Copy") ?? card.transform;
                TMP_Text titleText = copy.Find("TitleText")?.GetComponent<TMP_Text>();
                TMP_Text subtitleText = copy.Find("SubtitleText")?.GetComponent<TMP_Text>();
                TMP_Text specsText = copy.Find("SpecsText")?.GetComponent<TMP_Text>();

                if (titleText != null) titleText.text = entry.displayName;
                if (subtitleText != null) subtitleText.text = entry.subtitle;
                if (specsText != null) specsText.text = entry.specsSummary;

                LaptopCatalogEntry captured = entry;
                card.onClick.RemoveAllListeners();
                card.onClick.AddListener(() => SelectLaptopAndLaunchAR(captured));

                Button arBtn = card.transform.Find("BtnOpenAR")?.GetComponent<Button>();
                if (arBtn != null)
                {
                    arBtn.onClick.RemoveAllListeners();
                    arBtn.onClick.AddListener(() => SelectLaptopAndLaunchAR(captured));
                }

                _spawnedCards.Add((card.gameObject, entry.categoryFilter));
            }

            if (_cardContainer is RectTransform containerRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
            }
        }

        private static void SelectLaptopAndLaunchAR(LaptopCatalogEntry entry)
        {
            SelectedLaptopContext.SetSelected(entry);
            AppSceneManager.LoadARMarkerless();
        }
    }
}
