using UnityEngine;
using Screen = UnityEngine.Device.Screen;

namespace Tilika.UI
{
    /// <summary>
    /// Adjusts a RectTransform to stay inside Screen.safeArea (Android punch-hole, status bar, gesture bar).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                ApplySafeArea();
            }
        }

        /// <summary>
        /// Applies normalized Screen.safeArea anchors to this RectTransform.
        /// </summary>
        public void ApplySafeArea()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (_rectTransform == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            // The editor can report the previous preview's safe area after a resolution change.
            bool valid = safe.width > 0 && safe.height > 0 &&
                         safe.xMin >= 0 && safe.yMin >= 0 &&
                         safe.xMax <= _lastScreenSize.x && safe.yMax <= _lastScreenSize.y;
            Vector2 size = _lastScreenSize;
            _rectTransform.anchorMin = valid ? safe.min / size : Vector2.zero;
            _rectTransform.anchorMax = valid ? safe.max / size : Vector2.one;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
