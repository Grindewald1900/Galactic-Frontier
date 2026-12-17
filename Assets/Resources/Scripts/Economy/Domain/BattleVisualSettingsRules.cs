using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Settings → 战斗画面: background blur step.</summary>
    public enum BattleBlurLevel
    {
        Off = 0,
        Light = 1,
        Medium = 2,
        Strong = 3
    }

    /// <summary>UIEffect sampling for one blur step (engine-free mirror of the filter choice).</summary>
    public enum BattleBlurFilter
    {
        None,
        Fast,
        Medium,
        Detail
    }

    /// <summary>
    /// Player-tunable battle backdrop: blur in four steps (default Medium, the pre-settings look) and
    /// dim 30–80% in 5% steps (default 40%). Catalog entries may override the dim; null keeps the player's.
    /// </summary>
    public static class BattleVisualSettingsRules
    {
        public const string BlurPrefKey = "gf_battle_bg_blur";
        public const string DimPrefKey = "gf_battle_bg_dim";

        public const BattleBlurLevel DefaultBlur = BattleBlurLevel.Medium;
        public const int MinDimPercent = 30;
        public const int MaxDimPercent = 80;
        public const int DimStepPercent = 5;
        public const int DefaultDimPercent = 40;

        public static readonly BattleBlurLevel[] BlurLevels =
        {
            BattleBlurLevel.Off, BattleBlurLevel.Light, BattleBlurLevel.Medium, BattleBlurLevel.Strong
        };

        public static BattleBlurLevel ClampBlur(int raw)
        {
            if (raw < (int)BattleBlurLevel.Off || raw > (int)BattleBlurLevel.Strong)
                return DefaultBlur;
            return (BattleBlurLevel)raw;
        }

        /// <summary>Clamp to 30–80 and snap to the nearest 5%.</summary>
        public static int ClampDimPercent(float raw)
        {
            if (float.IsNaN(raw))
                return DefaultDimPercent;
            float clamped = Math.Max(MinDimPercent, Math.Min(MaxDimPercent, raw));
            int steps = (int)Math.Round((clamped - MinDimPercent) / DimStepPercent, MidpointRounding.AwayFromZero);
            return MinDimPercent + steps * DimStepPercent;
        }

        public static float DimAlpha(int percent) => ClampDimPercent(percent) / 100f;

        /// <summary>The dim actually drawn: a catalog override wins, else the player's setting.</summary>
        public static float EffectiveDim(float? overrideAlpha, int playerPercent)
        {
            if (overrideAlpha.HasValue)
                return Math.Max(0f, Math.Min(1f, overrideAlpha.Value));
            return DimAlpha(playerPercent);
        }

        public static BattleBlurFilter Filter(BattleBlurLevel level)
        {
            switch (level)
            {
                case BattleBlurLevel.Off: return BattleBlurFilter.None;
                case BattleBlurLevel.Light: return BattleBlurFilter.Fast;
                case BattleBlurLevel.Strong: return BattleBlurFilter.Detail;
                default: return BattleBlurFilter.Medium;
            }
        }

        /// <summary>UIEffect samplingIntensity (0–1).</summary>
        public static float BlurIntensity(BattleBlurLevel level)
        {
            switch (level)
            {
                case BattleBlurLevel.Off: return 0f;
                case BattleBlurLevel.Light: return 0.6f;
                default: return 1f;
            }
        }

        /// <summary>UIEffect samplingWidth (0.5–10). Medium = 2, the look before the setting existed.</summary>
        public static float BlurWidth(BattleBlurLevel level)
        {
            switch (level)
            {
                case BattleBlurLevel.Off: return 1f;
                case BattleBlurLevel.Light: return 1.5f;
                case BattleBlurLevel.Strong: return 3.5f;
                default: return 2f;
            }
        }

        public static string DimLabel(int percent) => ClampDimPercent(percent) + "%";
    }
}
