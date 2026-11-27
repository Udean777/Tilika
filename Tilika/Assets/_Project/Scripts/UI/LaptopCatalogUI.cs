using Tilika.Core;
using Tilika.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Dynamically populates laptop catalog cards from LaptopCatalogSO.
    /// </summary>
    public class LaptopCatalogUI : MonoBehaviour
    {
        [SerializeField] private LaptopCatalogSO _catalog;
        [SerializeField] private Transform _cardContainer;
        [SerializeField] private Button _cardTemplateButton;

        private void Start()
        {
            BuildCatalogCards();
        }

        /// <summary>
        /// Instantiates one selectable card button for each entry in LaptopCatalogSO.
        /// </summary>
        public void BuildCatalogCards()
        {
            if (_catalog == null || _cardContainer == null || _cardTemplateButton == null)
            {
                return;
            }

            _cardTemplateButton.gameObject.SetActive(false);

            for (int i = _cardContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _cardContainer.GetChild(i);
                if (child.gameObject != _cardTemplateButton.gameObject)
                {
                    Destroy(child.gameObject);
                }
            }

            foreach (LaptopCatalogEntry entry in _catalog.Laptops)
            {
                Button card = Instantiate(_cardTemplateButton, _cardContainer);
                card.gameObject.SetActive(true);
                card.name = "Card_" + entry.id;

                TMP_Text titleText = card.transform.Find("TitleText")?.GetComponent<TMP_Text>();
                TMP_Text subtitleText = card.transform.Find("SubtitleText")?.GetComponent<TMP_Text>();
                TMP_Text specsText = card.transform.Find("SpecsText")?.GetComponent<TMP_Text>();

                if (titleText != null) titleText.text = entry.displayName;
                if (subtitleText != null) subtitleText.text = entry.subtitle;
                if (specsText != null) specsText.text = entry.specsSummary;

                LaptopCatalogEntry captured = entry;
                card.onClick.RemoveAllListeners();
                card.onClick.AddListener(() => SelectLaptopAndLaunchAR(captured));
            }
        }

        private static void SelectLaptopAndLaunchAR(LaptopCatalogEntry entry)
        {
            SelectedLaptopContext.SetSelected(entry);
            AppSceneManager.LoadARMarkerless();
        }
    }
}
