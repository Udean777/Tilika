using UnityEngine;

namespace Tilika.Interaction
{
    /// <summary>
    /// Marks a laptop 3D mesh part with its JSON component ID, exploded view offset, and highlight state.
    /// </summary>
    public class InteractableComponent : MonoBehaviour
    {
        [SerializeField] private string _componentId;
        [SerializeField] private bool _isSelectable = true;
        [SerializeField] private Vector3 _explodedOffset = Vector3.zero;

        private Renderer _renderer;
        private Material[] _originalMaterials;
        private Vector3 _originalLocalPosition;
        private bool _initialized;

        /// <summary>
        /// Standard component ID matching laptop_components.json (e.g., Processor, RAM).
        /// </summary>
        public string ComponentId => _componentId;

        /// <summary>
        /// Whether this part can be tapped to show component information.
        /// </summary>
        public bool IsSelectable => _isSelectable && !string.IsNullOrEmpty(_componentId);

        /// <summary>
        /// Cached assembled local position of this part.
        /// </summary>
        public Vector3 OriginalLocalPosition
        {
            get
            {
                EnsureInitialized();
                return _originalLocalPosition;
            }
        }

        /// <summary>
        /// Target local position when exploded view is active.
        /// </summary>
        public Vector3 ExplodedLocalPosition
        {
            get
            {
                EnsureInitialized();
                return _originalLocalPosition + _explodedOffset;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _originalLocalPosition = transform.localPosition;
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _originalMaterials = _renderer.sharedMaterials;
            }

            _initialized = true;
        }

        /// <summary>
        /// Toggles visual highlight material on this component.
        /// </summary>
        public void SetHighlighted(bool highlighted, Material highlightMaterial)
        {
            EnsureInitialized();
            if (_renderer == null || _originalMaterials == null)
            {
                return;
            }

            if (highlighted && highlightMaterial != null)
            {
                Material[] hlMats = new Material[_originalMaterials.Length];
                for (int i = 0; i < hlMats.Length; i++)
                {
                    hlMats[i] = highlightMaterial;
                }
                _renderer.sharedMaterials = hlMats;
            }
            else
            {
                _renderer.sharedMaterials = _originalMaterials;
            }
        }

        /// <summary>
        /// Configures serialized metadata from Editor setup tools.
        /// </summary>
        public void Configure(string componentId, bool isSelectable, Vector3 explodedOffset)
        {
            _componentId = componentId;
            _isSelectable = isSelectable;
            _explodedOffset = explodedOffset;
        }
    }
}
