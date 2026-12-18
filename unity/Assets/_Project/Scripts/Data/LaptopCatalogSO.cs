using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tilika.Data
{
    /// <summary>
    /// Metadata and prefab reference for a selectable laptop model in the catalog.
    /// </summary>
    [Serializable]
    public class LaptopCatalogEntry
    {
        public string id;
        public string displayName;
        public string subtitle;
        [TextArea(2, 4)]
        public string specsSummary;
        public string categoryFilter;
        public string badgeLabel;
        public GameObject laptopPrefab;
    }

    /// <summary>
    /// ScriptableObject storing all available laptop models for AR Markerless mode.
    /// </summary>
    [CreateAssetMenu(fileName = "LaptopCatalogSO", menuName = "Tilika/Laptop Catalog")]
    public class LaptopCatalogSO : ScriptableObject
    {
        [SerializeField] private List<LaptopCatalogEntry> _laptops = new List<LaptopCatalogEntry>();

        /// <summary>
        /// Read-only list of available laptop catalog entries.
        /// </summary>
        public IReadOnlyList<LaptopCatalogEntry> Laptops => _laptops;

        /// <summary>
        /// Returns the first valid laptop entry as default fallback.
        /// </summary>
        public LaptopCatalogEntry GetDefault()
        {
            return _laptops.Count > 0 ? _laptops[0] : null;
        }
    }
}
