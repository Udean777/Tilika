using System.Collections.Generic;
using UnityEngine;

namespace Tilika.Data
{
    /// <summary>
    /// Loads and caches laptop component educational data from local JSON,
    /// supporting per-laptop-model overrides under Resources/Data/Models/{laptopId}.json
    /// with automatic fallback to Resources/Data/laptop_components.json.
    /// </summary>
    public static class ComponentRepository
    {
        private const string FallbackResourcePath = "Data/laptop_components";
        private const string ModelResourcePrefix = "Data/Models/";

        private static Dictionary<string, ComponentInfo> _fallbackCache;
        private static readonly Dictionary<string, Dictionary<string, ComponentInfo>> _modelCaches =
            new Dictionary<string, Dictionary<string, ComponentInfo>>();

        /// <summary>
        /// Ensures fallback JSON data is loaded once and cached in memory.
        /// </summary>
        public static void EnsureLoaded()
        {
            if (_fallbackCache != null)
            {
                return;
            }

            _fallbackCache = LoadDictionaryFromResource(FallbackResourcePath, logErrorIfMissing: true);
        }

        /// <summary>
        /// Ensures per-model JSON data is loaded and cached for the specified laptop ID.
        /// </summary>
        public static void EnsureModelLoaded(string laptopId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(laptopId) || _modelCaches.ContainsKey(laptopId))
            {
                return;
            }

            Dictionary<string, ComponentInfo> modelMap = LoadDictionaryFromResource(
                ModelResourcePrefix + laptopId,
                logErrorIfMissing: false);

            _modelCaches[laptopId] = modelMap;
        }

        /// <summary>
        /// Retrieves component information by standard ID, prioritizing the model-specific JSON
        /// for <paramref name="laptopId"/> before falling back to the generic database.
        /// </summary>
        public static ComponentInfo GetById(string componentId, string laptopId = null)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(componentId))
            {
                return null;
            }

            if (!string.IsNullOrEmpty(laptopId))
            {
                EnsureModelLoaded(laptopId);
                if (_modelCaches.TryGetValue(laptopId, out Dictionary<string, ComponentInfo> modelMap) &&
                    modelMap != null &&
                    modelMap.TryGetValue(componentId, out ComponentInfo modelInfo))
                {
                    return modelInfo;
                }
            }

            _fallbackCache.TryGetValue(componentId, out ComponentInfo fallbackInfo);
            return fallbackInfo;
        }

        /// <summary>
        /// Returns whether a dedicated per-model JSON file exists and loaded components for <paramref name="laptopId"/>.
        /// </summary>
        public static bool HasDedicatedModelData(string laptopId)
        {
            if (string.IsNullOrEmpty(laptopId))
            {
                return false;
            }

            EnsureModelLoaded(laptopId);
            return _modelCaches.TryGetValue(laptopId, out Dictionary<string, ComponentInfo> map) &&
                   map != null &&
                   map.Count > 0;
        }

        /// <summary>
        /// Returns all loaded components for the given model (or fallback if omitted).
        /// </summary>
        public static IReadOnlyCollection<ComponentInfo> GetAll(string laptopId = null)
        {
            EnsureLoaded();
            if (!string.IsNullOrEmpty(laptopId))
            {
                EnsureModelLoaded(laptopId);
                if (_modelCaches.TryGetValue(laptopId, out Dictionary<string, ComponentInfo> modelMap) &&
                    modelMap != null &&
                    modelMap.Count > 0)
                {
                    return modelMap.Values;
                }
            }

            return _fallbackCache.Values;
        }

        /// <summary>
        /// Clears all cached dictionaries (useful for Editor validation reloads).
        /// </summary>
        public static void ClearCache()
        {
            _fallbackCache = null;
            _modelCaches.Clear();
        }

        private static Dictionary<string, ComponentInfo> LoadDictionaryFromResource(string resourcePath, bool logErrorIfMissing)
        {
            Dictionary<string, ComponentInfo> result = new Dictionary<string, ComponentInfo>();
            TextAsset jsonAsset = Resources.Load<TextAsset>(resourcePath);
            if (jsonAsset == null)
            {
                if (logErrorIfMissing)
                {
                    Debug.LogError($"[ComponentRepository] Missing JSON asset at Resources/{resourcePath}.json");
                }
                return result;
            }

            ComponentDatabase db = JsonUtility.FromJson<ComponentDatabase>(jsonAsset.text);
            if (db == null || db.components == null)
            {
                Debug.LogError($"[ComponentRepository] Failed to parse Resources/{resourcePath}.json.");
                return result;
            }

            foreach (ComponentInfo item in db.components)
            {
                if (!string.IsNullOrEmpty(item.id))
                {
                    result[item.id] = item;
                }
            }

            return result;
        }
    }
}
