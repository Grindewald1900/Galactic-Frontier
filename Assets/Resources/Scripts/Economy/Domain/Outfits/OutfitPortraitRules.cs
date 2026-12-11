namespace Assets.Resources.Scripts.Economy.Domain.Outfits
{
    /// <summary>Portrait selection rule: missing outfit art always falls back to the default character portrait.</summary>
    public static class OutfitPortraitRules
    {
        public static string Resolve(string outfitPortraitKey, string defaultPortraitKey, bool outfitArtExists) =>
            outfitArtExists && !string.IsNullOrEmpty(outfitPortraitKey)
                ? outfitPortraitKey
                : defaultPortraitKey;
    }
}
