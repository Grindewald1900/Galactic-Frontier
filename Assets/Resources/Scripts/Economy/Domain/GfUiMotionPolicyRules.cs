namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Engine-free policy shared by every UI motion helper: reduced-motion scaling and which
    /// interactables get the global hover/press treatment.
    /// </summary>
    public static class GfUiMotionPolicyRules
    {
        public const string ReducedMotionPrefKey = GfGameSettingsRules.ReducedMotionKey;

        /// <summary>Page-to-page transition (content fade + small rise).</summary>
        public const float PageTransitionSeconds = 0.20f;
        public const float PageTransitionOffsetY = 14f;

        /// <summary>Panel / modal open-close.</summary>
        public const float ModalOpenSeconds = 0.18f;
        public const float ModalCloseSeconds = 0.12f;
        public const float ModalStartScale = 0.96f;

        /// <summary>Hover glow (outline) peak alpha.</summary>
        public const float HoverGlowAlpha = 0.55f;

        public static float ScaleDuration(float seconds, bool reducedMotion) =>
            reducedMotion ? 0f : (seconds < 0f ? 0f : seconds);

        public static float ScaleOffset(float pixels, bool reducedMotion) =>
            reducedMotion ? 0f : pixels;

        /// <summary>
        /// Global auto-attach rule: add hover/press motion to a Button only when nothing else already
        /// animates it (existing NexusUiMotion, card hover lift, battle VFX riders).
        /// </summary>
        public static bool ShouldAutoAttach(bool hasMotionComponent, bool hasCardHoverLift, bool isBattleVfx)
        {
            return !hasMotionComponent && !hasCardHoverLift && !isBattleVfx;
        }
    }
}
