using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>Fills the scroll viewport and hides optional art when the viewport is too small.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class IllustratedViewport : MonoBehaviour
    {
        [SerializeField] private LayoutElement _content;
        [SerializeField] private LayoutElement _art;
        [SerializeField] private float _minimumArtWidth;
        [SerializeField] private float _minimumArtHeight;

        /// <summary>Sets the content and the minimum viewport dimensions for its illustration.</summary>
        public void Configure(LayoutElement content, LayoutElement art, float minimumWidth, float minimumHeight)
        {
            _content = content;
            _art = art;
            _minimumArtWidth = minimumWidth;
            _minimumArtHeight = minimumHeight;
        }

        private void OnEnable() => ApplyViewportSize();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                ApplyViewportSize();
        }

        private void ApplyViewportSize()
        {
            if (_content == null)
                return;

            Rect viewport = ((RectTransform)transform).rect;
            _content.minHeight = Mathf.Max(0, viewport.height);

            if (_art != null)
                _art.gameObject.SetActive(viewport.width >= _minimumArtWidth && viewport.height >= _minimumArtHeight);
        }
    }
}
