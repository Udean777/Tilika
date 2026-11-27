using System.Collections.Generic;
using UnityEngine;

namespace Tilika.Data
{
    /// <summary>
    /// Loads and caches laptop component educational data from local JSON.
    /// </summary>
    public static class ComponentRepository
    {
        private const string JsonResourcePath = "Data/laptop_components";

        private static Dictionary<string, ComponentInfo> _cache;

        /// <summary>
        /// Ensures JSON data is loaded once and cached in memory.
        /// </summary>
        public static void EnsureLoaded()
        {
            if (_cache != null)
            {
                return;
            }

            _cache = new Dictionary<string, ComponentInfo>();
            TextAsset jsonAsset = Resources.Load<TextAsset>(JsonResourcePath);
            if (jsonAsset == null)
            {
                Debug.LogError($"[ComponentRepository] Missing JSON asset at Resources/{JsonResourcePath}.json");
                return;
            }

            ComponentDatabase db = JsonUtility.FromJson<ComponentDatabase>(jsonAsset.text);
            if (db == null || db.components == null)
            {
                Debug.LogError("[ComponentRepository] Failed to parse laptop_components.json.");
                return;
            }

            foreach (ComponentInfo item in db.components)
            {
                if (!string.IsNullOrEmpty(item.id))
                {
                    _cache[item.id] = item;
                }
            }
        }

        /// <summary>
        /// Retrieves component information by its standard ID (e.g. Processor, RAM, Storage).
        /// </summary>
        public static ComponentInfo GetById(string componentId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(componentId))
            {
                return null;
            }

            _cache.TryGetValue(componentId, out ComponentInfo info);
            return info;
        }

        /// <summary>
        /// Returns all loaded components for inspection or validation.
        /// </summary>
        public static IReadOnlyCollection<ComponentInfo> GetAll()
        {
            EnsureLoaded();
            return _cache.Values;
        }

        /// <summary>
        /// Clears the cached dictionary (useful for Editor validation reloads).
        /// </summary>
        public static void ClearCache()
        {
            _cache = null;
        }
    }
}
