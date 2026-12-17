using System;

namespace Assets.Resources.Scripts.Battle.Domain
{
    public readonly struct BattleWinRateEstimate
    {
        public readonly float Prior, Display, Delta;
        public readonly int Wins, Samples;
        public readonly bool IsSwing, IsFinal;
        public BattleWinRateEstimate(float prior, float display, float delta, int wins, int samples, bool swing, bool final) { Prior = prior; Display = display; Delta = delta; Wins = wins; Samples = samples; IsSwing = swing; IsFinal = final; }
    }

    public static class BattleWinRateEstimator
    {
        public const float LanchesterExponent = 1.5f;
        public const int DefaultSampleCount = 128;
        public const float MinInProgress = 0.01f;
        public const float MaxInProgress = 0.99f;
        public const float SwingThreshold = 0.15f;
        private const float Epsilon = 0.0001f;

        public static float ClampInProgress(float rate) => Clamp(rate, MinInProgress, MaxInProgress);

        public static float LanchesterPrior(System.Collections.Generic.IReadOnlyList<BattleSimulator.Fighter> allies, System.Collections.Generic.IReadOnlyList<BattleSimulator.Fighter> enemies)
        {
            float ah = 0, eh = 0, ad = 0, ed = 0;
            foreach (var f in allies) if (f != null && f.Hp > 0) { ah += f.Hp; ad += Math.Max(0f, f.Attack); }
            foreach (var f in enemies) if (f != null && f.Hp > 0) { eh += f.Hp; ed += Math.Max(0f, f.Attack); }
            if (eh <= 0) return 1f;
            if (ah <= 0) return 0f;
            // Zero-DPS edge: neither side can deal damage → uninformative prior (epsilon would also yield 0.5).
            if (ad <= 0 && ed <= 0) return 0.5f;
            if (ad <= 0) return 0f;
            if (ed <= 0) return 1f;
            var s = (eh * ed) / Math.Max(Epsilon, ah * ad);
            return Clamp01(1f / (1f + (float)Math.Pow(s, LanchesterExponent)));
        }

        public static BattleWinRateEstimate Combine(float prior, int wins, int samples, float previousDisplay, bool isFinal)
        {
            if (isFinal) { var v = wins > samples / 2 ? 1f : 0f; return new BattleWinRateEstimate(prior, v, v - previousDisplay, wins, samples, false, true); }
            var posterior = (wins + 1f) / (Math.Max(0, samples) + 2f);
            var display = ClampInProgress(previousDisplay * 0.6f + posterior * 0.4f);
            var delta = display - previousDisplay;
            return new BattleWinRateEstimate(prior, display, delta, wins, samples, Math.Abs(delta) >= SwingThreshold && samples > 0, false);
        }
        private static float Clamp01(float v) => Clamp(v, 0f, 1f);
        private static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
    }
}
