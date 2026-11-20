using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Which small tag sits next to the ally percentage.</summary>
    public enum WinRateBarTag
    {
        None,
        /// <summary>Instant Lanchester prior while the Monte-Carlo batch is still running.</summary>
        Estimate,
        Victory,
        Defeat
    }

    /// <summary>
    /// P1 #4 bottom win-rate bar: green ally share from the left, red enemy share from the right, percentages at
    /// both ends, divider at the split. Presentation-only rules over BattleWinRateSnapshot fields so EditMode can
    /// lock them without the engine.
    /// </summary>
    public static class WinRateBarRules
    {
        /// <summary>Mirrors BattleWinRateEstimator.SwingThreshold (a test keeps them equal).</summary>
        public const float SwingThreshold = 0.15f;
        public const float BarHeight = 12f;
        public const float DividerWidth = 3f;
        public const float FlashWidth = 22f;
        public const float SideMargin = 16f;
        /// <summary>Caption + percentage block at each end, at font scale 1.0.</summary>
        public const float SideBlockWidth = 112f;
        public const float SideGap = 10f;
        public const float MinBarWidth = 240f;
        public const float PercentFontSize = 14f;
        public const float CaptionFontSize = 12f;
        public const float TagFontSize = 11f;
        public const float EstimateFillAlpha = 0.55f;
        public const float SettledFillAlpha = 1f;
        public const string AllyHex = "#34D399";
        public const string EnemyHex = "#F87171";

        /// <summary>
        /// A default (never published) snapshot is all zeros: show a neutral 50/50 instead of a false 0%.
        /// </summary>
        public static bool HasData(float allyRate, bool isPrior, bool isFinal, int samples, int turn) =>
            isPrior || isFinal || samples > 0 || turn > 0 || allyRate > 0f;

        /// <summary>Green fill amount (0–1). In-progress values stay inside 1–99% so both colours stay visible.</summary>
        public static float AllyFill(float allyRate, bool isFinal, bool hasData)
        {
            if (!hasData)
                return 0.5f;
            if (float.IsNaN(allyRate))
                return 0.5f;
            float r = Clamp01(allyRate);
            return isFinal ? (r >= 0.5f ? 1f : 0f) : Math.Max(0.01f, Math.Min(0.99f, r));
        }

        public static int AllyPercent(float allyFill) => (int)Math.Round(Clamp01(allyFill) * 100f, MidpointRounding.AwayFromZero);
        public static int EnemyPercent(float allyFill) => 100 - AllyPercent(allyFill);

        /// <summary>"63%", "~63%" while it is only the prior, "--" before anything is known.</summary>
        public static string PercentLabel(int percent, bool isPrior, bool hasData)
        {
            if (!hasData)
                return "--";
            percent = Math.Max(0, Math.Min(100, percent));
            return (isPrior ? "~" : "") + percent + "%";
        }

        public static WinRateBarTag Tag(bool isPrior, bool isFinal, float allyRate, bool hasData)
        {
            if (!hasData)
                return WinRateBarTag.None;
            if (isFinal)
                return allyRate >= 0.5f ? WinRateBarTag.Victory : WinRateBarTag.Defeat;
            return isPrior ? WinRateBarTag.Estimate : WinRateBarTag.None;
        }

        public static float FillAlpha(bool isPrior, bool hasData) => !hasData || isPrior ? EstimateFillAlpha : SettledFillAlpha;

        /// <summary>
        /// Reversal flash: the backend's swing flag, or any single move of at least 15 points. Not on the final
        /// result, and not on the instant prior the tracker publishes before each Monte-Carlo batch (prior↔batch
        /// jitter is not a reversal).
        /// </summary>
        public static bool ShouldFlash(bool isSwing, float delta, bool isFinal, bool isPrior = false) =>
            !isFinal && !isPrior && (isSwing || Math.Abs(delta) >= SwingThreshold - 1e-4f);

        /// <summary>The divider disappears once the result is final (one colour fills the bar).</summary>
        public static bool ShowDivider(bool isFinal) => !isFinal;

        /// <summary>Divider centre in bar-local pixels.</summary>
        public static float DividerX(float allyFill, float barWidth) => Clamp01(allyFill) * Math.Max(0f, barWidth);

        /// <summary>Width of each end block at the current global font scale.</summary>
        public static float SideBlockWidthAt(float fontScale) =>
            (float)Math.Ceiling(SideBlockWidth * Math.Max(1f, fontScale));

        /// <summary>
        /// Horizontal inset of the bar from each strip edge. The bar stretches with the strip (log open/closed,
        /// 16:9/4:3); end blocks shrink back to their 1.0 width if the strip would leave less than MinBarWidth.
        /// </summary>
        public static float BarInset(float stripWidth, float fontScale)
        {
            float block = SideBlockWidthAt(fontScale);
            float inset = SideMargin + block + SideGap;
            if (stripWidth - 2f * inset < MinBarWidth)
                inset = SideMargin + SideBlockWidth + SideGap;
            return inset;
        }

        public static float BarWidth(float stripWidth, float fontScale) =>
            Math.Max(0f, stripWidth - 2f * BarInset(stripWidth, fontScale));

        /// <summary>Flash alpha over its lifetime u in [0,1]: quick rise, slower fall.</summary>
        public static float FlashAlpha(float u)
        {
            u = Clamp01(u);
            return u < 0.2f ? u / 0.2f : 1f - (u - 0.2f) / 0.8f;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
