using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Configurable LitMotion timings for battle/UI chrome. Defaults mirror <see cref="UiMotionRules"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "GfUiMotionTheme", menuName = "Galactic Frontier/UI/Motion Theme")]
    public sealed class GfUiMotionTheme : ScriptableObject
    {
        [Header("Card hover")]
        public float HoverLiftPixels = UiMotionRules.HoverLiftPixels;
        public float HoverLiftSeconds = UiMotionRules.HoverLiftSeconds;
        public float HoverScale = UiMotionRules.HoverScale;

        [Header("Play flight")]
        public float PlayFlightSeconds = UiMotionRules.PlayFlightSeconds;
        public float PlayFlightArcPixels = UiMotionRules.PlayFlightArcPixels;

        [Header("Hit feedback")]
        public float HitShakeSeconds = UiMotionRules.HitShakeSeconds;
        public float HitShakeStrength = UiMotionRules.HitShakeStrength;
        public float HitPulseScale = UiMotionRules.HitPulseScale;
        public float HitPulseSeconds = UiMotionRules.HitPulseSeconds;

        [Header("Damage number")]
        public float DamagePopSeconds = UiMotionRules.DamagePopSeconds;
        public float DamagePopRisePixels = UiMotionRules.DamagePopRisePixels;
        public float DamagePopStartScale = UiMotionRules.DamagePopStartScale;
        [Tooltip("Start delay between pops that land on the same card in the same moment.")]
        public float DamagePopStaggerSeconds = UiMotionRules.DamagePopStaggerSeconds;

        [Header("Panel")]
        public float PanelEnterSeconds = UiMotionRules.PanelEnterSeconds;
        public float PanelEnterOffsetY = UiMotionRules.PanelEnterOffsetY;

        [Header("Battle result breakdown")]
        public float ResultBarFillSeconds = UiMotionRules.ResultBarFillSeconds;
        public float ResultBarStaggerSeconds = UiMotionRules.ResultBarStaggerSeconds;
        public float ResultTabSlideSeconds = UiMotionRules.ResultTabSlideSeconds;

        [Header("Battle start banner")]
        public float BattleBannerDashSeconds = UiMotionRules.BattleBannerDashSeconds;
        public float BattleBannerFlashSeconds = UiMotionRules.BattleBannerFlashSeconds;
        public float BattleBannerHoldSeconds = UiMotionRules.BattleBannerHoldSeconds;
        public float BattleBannerExitSeconds = UiMotionRules.BattleBannerExitSeconds;

        [Header("Battle win-rate bar")]
        public float WinRateFillSeconds = UiMotionRules.WinRateFillSeconds;
        public float WinRateFlashSeconds = UiMotionRules.WinRateFlashSeconds;

        [Header("Battle log drawer")]
        public float BattleLogSlideSeconds = BattleLayoutRules.LogSlideSeconds;

        public bool IsValid()
        {
            return UiMotionRules.IsValid(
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

        public void ResetToDefaults()
        {
            HoverLiftPixels = UiMotionRules.HoverLiftPixels;
            HoverLiftSeconds = UiMotionRules.HoverLiftSeconds;
            HoverScale = UiMotionRules.HoverScale;
            PlayFlightSeconds = UiMotionRules.PlayFlightSeconds;
            PlayFlightArcPixels = UiMotionRules.PlayFlightArcPixels;
            HitShakeSeconds = UiMotionRules.HitShakeSeconds;
            HitShakeStrength = UiMotionRules.HitShakeStrength;
            HitPulseScale = UiMotionRules.HitPulseScale;
            HitPulseSeconds = UiMotionRules.HitPulseSeconds;
            DamagePopSeconds = UiMotionRules.DamagePopSeconds;
            DamagePopRisePixels = UiMotionRules.DamagePopRisePixels;
            DamagePopStartScale = UiMotionRules.DamagePopStartScale;
            DamagePopStaggerSeconds = UiMotionRules.DamagePopStaggerSeconds;
            PanelEnterSeconds = UiMotionRules.PanelEnterSeconds;
            PanelEnterOffsetY = UiMotionRules.PanelEnterOffsetY;
            BattleLogSlideSeconds = BattleLayoutRules.LogSlideSeconds;
            ResultBarFillSeconds = UiMotionRules.ResultBarFillSeconds;
            ResultBarStaggerSeconds = UiMotionRules.ResultBarStaggerSeconds;
            ResultTabSlideSeconds = UiMotionRules.ResultTabSlideSeconds;
            BattleBannerDashSeconds = UiMotionRules.BattleBannerDashSeconds;
            BattleBannerFlashSeconds = UiMotionRules.BattleBannerFlashSeconds;
            BattleBannerHoldSeconds = UiMotionRules.BattleBannerHoldSeconds;
            BattleBannerExitSeconds = UiMotionRules.BattleBannerExitSeconds;
            WinRateFillSeconds = UiMotionRules.WinRateFillSeconds;
            WinRateFlashSeconds = UiMotionRules.WinRateFlashSeconds;
        }
    }
}
