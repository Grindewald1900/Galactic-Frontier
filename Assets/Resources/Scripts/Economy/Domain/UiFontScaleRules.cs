using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Global UI text scale (P0 #1). Design sizes in NexusTheme / CreateText stay at their 1.0 values;
    /// every factory text is multiplied by the player's choice. Above 1.0, bounded labels auto-fit
    /// between the design size and the scaled size so fixed-width chrome never overflows.
    /// </summary>
    public static class UiFontScaleRules
    {
        public const string PrefKey = "gf_ui_font_scale";
        public const float Default = 1.25f;
        public static readonly float[] Options = { 1f, 1.25f, 1.4f };

        /// <summary>Stored values snap to the nearest option; garbage falls back to the default.</summary>
        public static float Sanitize(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
                return Default;
            float best = Default;
            float bestDelta = float.MaxValue;
            foreach (var option in Options)
            {
                float delta = Math.Abs(option - value);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    best = option;
                }
            }
            return bestDelta <= 0.05f ? best : Default;
        }

        public static int IndexOf(float scale) => Array.IndexOf(Options, Sanitize(scale));

        /// <summary>Scaled size rounded to half points so glyph metrics stay stable between frames.</summary>
        public static float Scaled(float baseSize, float scale)
        {
            if (baseSize <= 0f)
                return baseSize;
            return (float)Math.Round(baseSize * Sanitize(scale) * 2f, MidpointRounding.AwayFromZero) / 2f;
        }

        /// <summary>Auto-fit only when text is actually enlarged; at 1.0 layouts are the design layouts.</summary>
        public static bool UsesAutoFit(float scale) => Sanitize(scale) > 1.001f;

        /// <summary>Auto-fit never shrinks below the 1.0 design size.</summary>
        public static float MinFitSize(float baseSize) => baseSize;

        /// <summary>Settings chip label, e.g. "125%".</summary>
        public static string Percent(float scale) => ((int)Math.Round(Sanitize(scale) * 100f)) + "%";
    }
}
