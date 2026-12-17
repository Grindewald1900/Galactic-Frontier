namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Presentation tokens for Coffee.UIEffects on cards/buttons.
    /// Intensities stay in ranges that remain readable inside Mask/ScrollRect.
    /// </summary>
    public static class UiEffectRules
    {
        public const float RarityGlowIntensityMin = 0.15f;
        public const float RarityGlowIntensityMax = 0.85f;
        public const float GrayscaleIntensity = 1f;
        public const float SelectedOutlineDistance = 2.5f;
        public const float SelectedOutlineFade = 0.55f;

        /// <summary>0–1 glow strength by tier rank (E=1 … SS=7). None/unknown → 0.</summary>
        public static float RarityGlowIntensity(int tierRank)
        {
            if (tierRank <= 0)
                return 0f;
            if (tierRank > 7)
                tierRank = 7;
            float t = (tierRank - 1) / 6f;
            return RarityGlowIntensityMin + t * (RarityGlowIntensityMax - RarityGlowIntensityMin);
        }

        public static bool IntensityInRange(float intensity)
        {
            return intensity >= 0f && intensity <= 1f;
        }

        public static bool OutlineDistanceReadable(float distance)
        {
            return distance >= 1f && distance <= 6f;
        }

        /// <summary>
        /// UIEffect modifies Graphic materials and implements maskable uGUI paths;
        /// keep sampling/blur low so ScrollRect/Mask clipping stays crisp.
        /// </summary>
        public const float MaxSamplingForMaskedUi = 0.35f;

        public static bool IsMaskScrollCompatibleSampling(float samplingIntensity)
        {
            return samplingIntensity >= 0f && samplingIntensity <= MaxSamplingForMaskedUi + 0.001f;
        }
    }
}
