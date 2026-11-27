using System.Text;
using Tilika.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Displays detailed educational information and external reference links for a selected component.
    /// </summary>
    public class ComponentInfoModal : MonoBehaviour
    {
        [Header("Modal Root & Controls")]
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Button _closeButton;

        [Header("Content Texts")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _categoryText;
        [SerializeField] private TMP_Text _functionText;
        [SerializeField] private TMP_Text _maintenanceText;
        [SerializeField] private TMP_Text _damageSymptomsText;

        [Header("References Section")]
        [SerializeField] private Transform _referencesContainer;
        [SerializeField] private Button _referenceButtonTemplate;

        private System.Action _onClosedCallback;

        private void Awake()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Hide);
            }

            if (_referenceButtonTemplate != null)
            {
                _referenceButtonTemplate.gameObject.SetActive(false);
            }

            if (_modalRoot != null)
            {
                _modalRoot.SetActive(false);
            }
        }

        /// <summary>
        /// Opens the modal populated with educational data for the specified component.
        /// </summary>
        public void Show(ComponentInfo info, System.Action onClosed = null)
        {
            if (info == null)
            {
                return;
            }

            _onClosedCallback = onClosed;

            if (_titleText != null) _titleText.text = info.name;
            if (_categoryText != null) _categoryText.text = info.category;
            if (_functionText != null) _functionText.text = info.function;
            if (_maintenanceText != null) _maintenanceText.text = FormatBullets(info.maintenance);
            if (_damageSymptomsText != null) _damageSymptomsText.text = FormatBullets(info.damageSymptoms);

            PopulateReferences(info);

            if (_modalRoot != null)
            {
                _modalRoot.SetActive(true);
            }
        }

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
