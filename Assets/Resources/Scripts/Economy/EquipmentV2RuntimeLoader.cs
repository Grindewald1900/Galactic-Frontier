using UnityEngine;
using Assets.Resources.Scripts.Economy.Domain;

namespace Assets.Resources.Scripts.Economy
{
    /// <summary>Loads the authored equipment catalog from Resources before live systems consume it.</summary>
    public static class EquipmentV2RuntimeLoader
    {
        private static bool loaded;

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            var asset = UnityEngine.Resources.Load<TextAsset>(EquipmentV2CatalogJson.ResourcePath);
            if (asset != null)
                EquipmentV2Catalog.LoadFromResourcesJson(asset.text);
        }
    }
}
