using Tilika.Data;

namespace Tilika.Core
{
    /// <summary>
    /// Lightweight cross-scene context storing the currently selected laptop model.
    /// </summary>
    public static class SelectedLaptopContext
    {
        /// <summary>
        /// Currently selected laptop entry from the catalog.
        /// </summary>
        public static LaptopCatalogEntry Current { get; private set; }

        /// <summary>
        /// Sets the active laptop model before loading the AR scene.
        /// </summary>
        public static void SetSelected(LaptopCatalogEntry entry)
        {
            Current = entry;
        }
    }
}
