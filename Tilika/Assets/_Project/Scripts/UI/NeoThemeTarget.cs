using UnityEngine;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Automatically applies Light/Dark Neobrutalism colors to Graphic, Outline, and hard Shadow.
    /// </summary>
    public class NeoThemeTarget : MonoBehaviour
    {
        [SerializeField] private NeoColorRole _role = NeoColorRole.None;
        [SerializeField] private bool _applyGraphicColor = true;
        [SerializeField] private bool _applyOutlineColor;
        [SerializeField] private bool _applyShadowColor;

        private Graphic _graphic;
        private Outline _outline;
        private Shadow _hardShadow;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnEnable()
        {
            CacheComponents();
            NeoThemeManager.OnThemeChanged += HandleThemeChanged;
            ApplyCurrentTheme();
        }

        private void OnDisable()
        {
            NeoThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void CacheComponents()
        {
            if (_graphic == null)
            {
                _graphic = GetComponent<Graphic>();
            }

            if (_outline == null)
            {
                _outline = GetComponent<Outline>();
            }

            if (_hardShadow == null)
            {
                Shadow[] shadows = GetComponents<Shadow>();
                for (int i = 0; i < shadows.Length; i++)
                {
                    if (!(shadows[i] is Outline))
                    {
                        _hardShadow = shadows[i];
                        break;
                    }
                }
            }
        }

        private void HandleThemeChanged(bool isDark)
        {
            ApplyCurrentTheme();
        }

        /// <summary>
        /// Applies the active theme colors immediately to this element.
        /// </summary>
        public void ApplyCurrentTheme()
        {
            if (_applyGraphicColor && _graphic != null && _role != NeoColorRole.None)
            {
                _graphic.color = NeoThemeManager.GetColor(_role);
            }

            if (_applyOutlineColor && _outline != null)
            {
                _outline.effectColor = NeoThemeManager.GetBorderColor();
            }

            if (_applyShadowColor && _hardShadow != null)
            {
                _hardShadow.effectColor = NeoThemeManager.GetShadowColor();
            }
        }

        /// <summary>
        /// Configures theme bindings from Editor builder scripts.
        /// </summary>
        public void Configure(NeoColorRole role, bool applyGraphic, bool applyOutline, bool applyShadow)
        {
            _role = role;
            _applyGraphicColor = applyGraphic;
            _applyOutlineColor = applyOutline;
            _applyShadowColor = applyShadow;
            CacheComponents();
            ApplyCurrentTheme();
        }
    }
}
