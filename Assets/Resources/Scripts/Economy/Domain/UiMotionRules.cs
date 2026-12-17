namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Default LitMotion UI timing/easing tokens. ScriptableObject themes may override;
    /// EditMode locks these ranges so polish stays readable at 1600×900.
    /// </summary>
    public static class UiMotionRules
    {
        public const string ThemeResourcePath = "Ui/GfUiMotionTheme";

        public const float HoverLiftPixels = 18f;
        public const float HoverLiftSeconds = 0.14f;
        public const float HoverScale = 1.06f;

        public const float PlayFlightSeconds = 0.28f;
        public const float PlayFlightArcPixels = 48f;

        public const float HitShakeSeconds = 0.18f;
        public const float HitShakeStrength = 10f;
        public const float HitPulseScale = 1.08f;
        public const float HitPulseSeconds = 0.12f;

        public const float DamagePopSeconds = 0.55f;
        public const float DamagePopRisePixels = 36f;
        public const float DamagePopStartScale = 1.15f;
        /// <summary>Extra start delay per pop when several land on one card in the same moment.</summary>
        public const float DamagePopStaggerSeconds = 0.12f;

        public const float PanelEnterSeconds = 0.22f;
        public const float PanelEnterOffsetY = 24f;

        /// <summary>Battle result breakdown: bar fill, per-row stagger and tab chip slide.</summary>
        public const float ResultBarFillSeconds = 0.35f;
        public const float ResultBarStaggerSeconds = 0.05f;
        public const float ResultTabSlideSeconds = 0.16f;

        /// <summary>Battle-start banner: dash-in, landing flash, hold, exit (BattleBannerRules.Pose).</summary>
        public const float BattleBannerDashSeconds = 0.26f;
        public const float BattleBannerFlashSeconds = 0.1f;
        public const float BattleBannerHoldSeconds = 0.75f;
        public const float BattleBannerExitSeconds = 0.22f;

        /// <summary>Bottom win-rate bar: fill/divider glide and the reversal flash on the centre line.</summary>
        public const float WinRateFillSeconds = 0.3f;
        public const float WinRateFlashSeconds = 0.6f;

        public static bool IsValid(
            float hoverLiftPixels,
            float hoverLiftSeconds,
            float hoverScale,
            float playFlightSeconds,
            float hitShakeSeconds,
            float hitShakeStrength,
            float hitPulseScale,
            float hitPulseSeconds,
            float damagePopSeconds,
            float damagePopRisePixels,
            float panelEnterSeconds)
        {
            if (hoverLiftPixels < 4f || hoverLiftPixels > 48f) return false;
            if (hoverLiftSeconds < 0.05f || hoverLiftSeconds > 0.5f) return false;
            if (hoverScale < 1.01f || hoverScale > 1.25f) return false;
            if (playFlightSeconds < 0.08f || playFlightSeconds > 0.8f) return false;
            if (hitShakeSeconds < 0.05f || hitShakeSeconds > 0.6f) return false;
            if (hitShakeStrength < 2f || hitShakeStrength > 40f) return false;
            if (hitPulseScale < 1.01f || hitPulseScale > 1.3f) return false;
            if (hitPulseSeconds < 0.04f || hitPulseSeconds > 0.4f) return false;
            if (damagePopSeconds < 0.2f || damagePopSeconds > 1.5f) return false;
            if (damagePopRisePixels < 8f || damagePopRisePixels > 120f) return false;
            if (panelEnterSeconds < 0.08f || panelEnterSeconds > 0.6f) return false;
            return true;
        }

        public static bool DefaultsAreValid()
        {
            return IsValid(
                HoverLiftPixels,
                HoverLiftSeconds,
                HoverScale,
                PlayFlightSeconds,
                HitShakeSeconds,
                HitShakeStrength,
                HitPulseScale,
                HitPulseSeconds,
                DamagePopSeconds,
                DamagePopRisePixels,
                PanelEnterSeconds);
        }
    }
}
