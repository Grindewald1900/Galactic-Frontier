using System;
using Assets.Resources.Scripts.Economy.Domain.Outfits;
using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.Outfits
{
    /// <summary>Loads Resources/Data/Outfits.json once into an OutfitCatalog (JsonUtility; uGUI-layer code consumes it).</summary>
    public static class OutfitCatalogLoader
    {
        private static OutfitCatalog cached;

        public static OutfitCatalog Catalog
        {
            get
            {
                if (cached != null) return cached;
                var asset = UnityEngine.Resources.Load<TextAsset>("Data/Outfits");
                OutfitCatalogFile file = null;
                try { file = asset != null ? JsonUtility.FromJson<OutfitCatalogFile>(asset.text) : null; }
                catch (Exception e) { Debug.LogWarning("[Outfits] parse failed: " + e.Message); }
                cached = new OutfitCatalog(file?.outfits);
                if (file?.outfits != null)
                    foreach (var outfit in file.outfits)
                        ItemCatalog.RegisterOutfit(outfit);
                return cached;
            }
        }

        public static void ResetForTests() => cached = null;
    }
}
