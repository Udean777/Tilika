using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tilika.UI
{
    /// <summary>
    /// Adds tactile neo-educational press feedback: compresses vertical offset shadow to (0, -1) on pointer down.
    /// </summary>
    public class NeoBrutalButtonEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Vector2 _pressedShadowDistance = new Vector2(0f, -1f);
        [SerializeField] private float _pressedScale = 0.985f;

        private Shadow _hardShadow;
        private Vector2 _defaultShadowDistance = new Vector2(0f, -3f);
        private Vector3 _defaultScale = Vector3.one;
        private bool _initialized;

        private void Awake()
        {
            EnsureInit();
        }

        private void EnsureInit()
        {
            if (_initialized)
            {
                return;
            }

            _defaultScale = transform.localScale;
            Shadow[] shadows = GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
            {
                if (!(shadows[i] is Outline))
                {
                    _hardShadow = shadows[i];
                    _defaultShadowDistance = _hardShadow.effectDistance;
                    break;
                }
            }

            _initialized = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            EnsureInit();
            transform.localScale = _defaultScale * _pressedScale;
            if (_hardShadow != null)
            {
                _hardShadow.effectDistance = _pressedShadowDistance;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetVisual();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetVisual();
        }

        private void ResetVisual()
        {
            if (!_initialized)
            {
                return;
            }

            transform.localScale = _defaultScale;
            if (_hardShadow != null)
            {
                _hardShadow.effectDistance = _defaultShadowDistance;
            }
        }
    }
}
