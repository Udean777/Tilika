using System.Collections;
using UnityEngine;

namespace Tilika.Interaction
{
    /// <summary>
    /// Smoothly animates all InteractableComponent children between assembled and exploded states.
    /// </summary>
    public class ExplodedViewController : MonoBehaviour
    {
        [SerializeField] private float _transitionDuration = 0.55f;

        private InteractableComponent[] _parts;
        private Coroutine _activeRoutine;

        /// <summary>
        /// True when components are currently separated in exploded view.
        /// </summary>
        public bool IsExploded { get; private set; }

        private void Awake()
        {
            _parts = GetComponentsInChildren<InteractableComponent>(true);
        }

        /// <summary>
        /// Toggles between assembled and exploded view.
        /// </summary>
        public void ToggleExploded()
        {
            SetExploded(!IsExploded);
        }

        /// <summary>
        /// Animates components toward the requested exploded state.
        /// </summary>
        public void SetExploded(bool exploded)
        {
            if (_parts == null || _parts.Length == 0)
            {
                _parts = GetComponentsInChildren<InteractableComponent>(true);
            }

            IsExploded = exploded;
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            _activeRoutine = StartCoroutine(AnimatePartsRoutine(exploded));
        }

        private IEnumerator AnimatePartsRoutine(bool targetExploded)
        {
            Vector3[] startPositions = new Vector3[_parts.Length];
            Vector3[] targetPositions = new Vector3[_parts.Length];

            for (int i = 0; i < _parts.Length; i++)
            {
                startPositions[i] = _parts[i].transform.localPosition;
                targetPositions[i] = targetExploded
                    ? _parts[i].ExplodedLocalPosition
                    : _parts[i].OriginalLocalPosition;
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, _transitionDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

                for (int i = 0; i < _parts.Length; i++)
                {
                    _parts[i].transform.localPosition = Vector3.Lerp(startPositions[i], targetPositions[i], t);
                }

                yield return null;
            }

            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i].transform.localPosition = targetPositions[i];
            }

            _activeRoutine = null;
        }
    }
}
