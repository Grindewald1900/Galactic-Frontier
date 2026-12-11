using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Offline XP decay only; resource yield continues to use the full capped duration.</summary>
    public static class OfflineXpRules
    {
        public const double FullRateHours = 8d;
        public const float TrainingShare = 0.30f;

        public static double EffectiveHours(double hours)
        {
            if (hours <= 0d) return 0d;
            return Math.Min(hours, FullRateHours) + Math.Max(0d, hours - FullRateHours) * 0.5d;
        }

        public static double EffectiveSeconds(long elapsedSeconds) =>
            EffectiveHours(Math.Max(0L, elapsedSeconds) / 3600d) * 3600d;

        public static float TrainingXp(float farmingXp) => Math.Max(0f, farmingXp) * TrainingShare;
    }
}
