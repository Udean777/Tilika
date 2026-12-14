using System.Collections;
using UnityEngine;

namespace Tilika.UI
{
    /// <summary>
    /// Displays a crisp native-style Tilika vector splash overlay once per app launch,
    /// gliding in smoothly over the solid Warm Cream boot background with zero layout snap.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class AppSplashOverlay : MonoBehaviour
    {
        private static bool _hasShownThisSession;

        [SerializeField] private CanvasGroup _contentGroup;
        [SerializeField] private float _holdDuration = 0.25f;
        [SerializeField] private float _fadeOutDuration = 0.22f;

        private CanvasGroup _canvasGroup;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_hasShownThisSession)
            {
                gameObject.SetActive(false);
                return;
            }

            _hasShownThisSession = true;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = false;

            if (_contentGroup != null)
            {
                _contentGroup.alpha = 1f;
            }
        }

        private void Start()
        {
            if (gameObject.activeSelf)
            {
                StartCoroutine(SplashRoutine());
            }
        }

        /// <summary>
        /// Immediately shows the splash overlay at full opacity (useful for Editor/QA preview).
        /// </summary>
        public void ShowImmediateForPreview()
        {
            StopAllCoroutines();
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            gameObject.SetActive(true);
            _canvasGroup.alpha = 1f;
            if (_contentGroup != null) _contentGroup.alpha = 1f;
        }

        private IEnumerator SplashRoutine()
        {
            if (_holdDuration > 0f)
            {
                yield return new WaitForSecondsRealtime(_holdDuration);
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, _fadeOutDuration);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Clamp01(1f - (elapsed / duration));
                yield return null;
            }

            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        }
    }
}
