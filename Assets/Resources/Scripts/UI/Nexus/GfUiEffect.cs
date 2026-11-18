using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Economy.Domain;
using Coffee.UIEffects;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Applies UIEffect (MIT) presets: rarity glow, unavailable grayscale, selection outline.
    /// Safe under uGUI Mask / ScrollRect when sampling stays within <see cref="UiEffectRules.MaxSamplingForMaskedUi"/>.
    /// </summary>
    public static class GfUiEffect
    {
        public static UIEffect Ensure(Graphic graphic)
        {
            if (graphic == null)
                return null;
            var fx = graphic.GetComponent<UIEffect>();
            if (fx == null)
                fx = graphic.gameObject.AddComponent<UIEffect>();
            return fx;
        }

        public static void Clear(Graphic graphic)
        {
            var fx = graphic != null ? graphic.GetComponent<UIEffect>() : null;
            if (fx == null)
                return;
            fx.toneFilter = ToneFilter.None;
            fx.toneIntensity = 0f;
            fx.colorFilter = ColorFilter.None;
            fx.colorIntensity = 0f;
            fx.colorGlow = false;
            fx.shadowMode = ShadowMode.None;
            fx.edgeMode = EdgeMode.None;
            fx.samplingFilter = SamplingFilter.None;
            fx.samplingIntensity = 0f;
        }

        public static void ApplyRarityGlow(Graphic graphic, CharacterTier tier)
        {
            var fx = Ensure(graphic);
            if (fx == null)
                return;

            int rank = TierRank(tier);
            float intensity = UiEffectRules.RarityGlowIntensity(rank);
            if (intensity <= 0.001f)
            {
                Clear(graphic);
                return;
            }

            fx.toneFilter = ToneFilter.None;
            fx.colorFilter = ColorFilter.MultiplyAdditive;
            fx.color = RarityColor(tier);
            fx.colorIntensity = intensity;
            fx.colorGlow = rank >= 5; // A / S / SS
            fx.samplingFilter = rank >= 6 ? SamplingFilter.BlurFast : SamplingFilter.None;
            fx.samplingIntensity = rank >= 6 ? UiEffectRules.MaxSamplingForMaskedUi : 0f;
            fx.shadowMode = ShadowMode.None;
            fx.edgeMode = EdgeMode.None;
        }

        /// <summary>Soft full-strength blur for large opaque backdrops (not used under masks).</summary>
        public static void ApplySoftBlur(Graphic graphic, float intensity = 1f)
        {
            var fx = Ensure(graphic);
            if (fx == null)
                return;
            fx.samplingFilter = SamplingFilter.BlurMedium;
            fx.samplingIntensity = Mathf.Clamp01(intensity);
            fx.samplingWidth = 2f;
            fx.colorGlow = false;
        }

        /// <summary>Settings → 战斗画面 blur step on the battle backdrop (Medium = <see cref="ApplySoftBlur"/>).</summary>
        public static void ApplyBattleBlur(Graphic graphic, BattleBlurLevel level)
        {
            var fx = Ensure(graphic);
            if (fx == null)
                return;
            switch (BattleVisualSettingsRules.Filter(level))
            {
                case BattleBlurFilter.None: fx.samplingFilter = SamplingFilter.None; break;
                case BattleBlurFilter.Fast: fx.samplingFilter = SamplingFilter.BlurFast; break;
                case BattleBlurFilter.Detail: fx.samplingFilter = SamplingFilter.BlurDetail; break;
                default: fx.samplingFilter = SamplingFilter.BlurMedium; break;
            }
            fx.samplingIntensity = BattleVisualSettingsRules.BlurIntensity(level);
            fx.samplingWidth = BattleVisualSettingsRules.BlurWidth(level);
            fx.colorGlow = false;
        }

        public static void ApplyGrayscale(Graphic graphic, bool on)
        {
            var fx = Ensure(graphic);
            if (fx == null)
                return;
            if (!on)
            {
                fx.toneFilter = ToneFilter.None;
                fx.toneIntensity = 0f;
                return;
            }

            fx.toneFilter = ToneFilter.Grayscale;
            fx.toneIntensity = UiEffectRules.GrayscaleIntensity;
            fx.colorGlow = false;
            fx.samplingFilter = SamplingFilter.None;
            fx.shadowMode = ShadowMode.None;
        }

        public static void ApplySelectedOutline(Graphic graphic, bool selected, Color? outlineColor = null)
        {
            var fx = Ensure(graphic);
            if (fx == null)
                return;
            if (!selected)
            {
                fx.shadowMode = ShadowMode.None;
                fx.edgeMode = EdgeMode.None;
                return;
            }

            var c = outlineColor ?? NexusTheme.Gold;
            fx.shadowMode = ShadowMode.Outline8;
            fx.shadowDistance = new Vector2(UiEffectRules.SelectedOutlineDistance, -UiEffectRules.SelectedOutlineDistance);
            fx.shadowFade = UiEffectRules.SelectedOutlineFade;
            fx.shadowColorFilter = ColorFilter.MultiplyAdditive;
            fx.shadowColor = c;
            fx.shadowColorGlow = true;
            fx.edgeMode = EdgeMode.None;
            fx.samplingFilter = SamplingFilter.None;
            fx.samplingIntensity = 0f;
        }

        public static void ApplyButtonState(Graphic graphic, bool interactable, bool selected)
        {
            if (graphic == null)
                return;
            if (!interactable)
            {
                ApplyGrayscale(graphic, true);
                ApplySelectedOutline(graphic, false);
                return;
            }

            ApplyGrayscale(graphic, false);
            ApplySelectedOutline(graphic, selected);
        }

        static int TierRank(CharacterTier tier)
        {
            switch (tier)
            {
                case CharacterTier.TierE: return 1;
                case CharacterTier.TierD: return 2;
                case CharacterTier.TierC: return 3;
                case CharacterTier.TierB: return 4;
                case CharacterTier.TierA: return 5;
                case CharacterTier.TierS: return 6;
                case CharacterTier.TierSS: return 7;
                default: return 0;
            }
        }

        static Color RarityColor(CharacterTier tier)
        {
            switch (tier)
            {
                case CharacterTier.TierE: return NexusTheme.MutedText;
                case CharacterTier.TierD: return NexusTheme.Green;
                case CharacterTier.TierC: return NexusTheme.Cyan;
                case CharacterTier.TierB: return new Color(0.45f, 0.55f, 1f, 1f);
                case CharacterTier.TierA: return NexusTheme.Gold;
                case CharacterTier.TierS: return new Color(1f, 0.55f, 0.2f, 1f);
                case CharacterTier.TierSS: return new Color(1f, 0.35f, 0.75f, 1f);
                default: return Color.white;
            }
        }
    }
}
