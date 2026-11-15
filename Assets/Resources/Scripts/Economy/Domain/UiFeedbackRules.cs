namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Canonical feel-pass feedback vocabulary. Colors are hex strings;
    /// duration / scale / particle density live here as defaults.
    /// <c>GfUiFeedbackTheme</c> may override at runtime.
    /// </summary>
    public static class UiFeedbackRules
    {
        public const string ThemeResourcePath = "Ui/GfUiFeedbackTheme";
        public const string VisualThemeResourcePath = "Ui/GfUiVisualTheme";

        public enum Kind
        {
            NormalAttack = 0,
            CriticalHit = 1,
            ShieldAbsorb = 2,
            DebuffApply = 3,
            ResourceGain = 4,
            CardUpgrade = 5,
            BossWarning = 6,
            RegionUnlock = 7,
            QuestComplete = 8
        }

        public readonly struct Spec
        {
            public readonly string ColorHex;
            public readonly float DurationSeconds;
            public readonly float PeakScale;
            public readonly float ParticleDensity;
            public readonly float ShakeStrength;

            public Spec(string colorHex, float durationSeconds, float peakScale, float particleDensity, float shakeStrength)
            {
                ColorHex = colorHex;
                DurationSeconds = durationSeconds;
                PeakScale = peakScale;
                ParticleDensity = particleDensity;
                ShakeStrength = shakeStrength;
            }
        }

        // Hex aligned with NexusTheme / art style-guide.
        public static readonly Spec NormalAttack = new Spec(
            "#E2E8F0", 0.28f, 1.06f, 0.35f, 8f);
        public static readonly Spec CriticalHit = new Spec(
            "#F87171", 0.42f, 1.22f, 0.85f, 16f);
        public static readonly Spec ShieldAbsorb = new Spec(
            "#38BDF8", 0.32f, 1.10f, 0.45f, 4f);
        public static readonly Spec DebuffApply = new Spec(
            "#A78BFA", 0.36f, 1.14f, 0.55f, 6f);
        public static readonly Spec ResourceGain = new Spec(
            "#E8A832", 0.55f, 1.08f, 0.70f, 0f);
        public static readonly Spec CardUpgrade = new Spec(
            "#34D399", 0.48f, 1.16f, 0.60f, 0f);
        public static readonly Spec BossWarning = new Spec(
            "#F87171", 0.90f, 1.05f, 0.40f, 12f);
        public static readonly Spec RegionUnlock = new Spec(
            "#38BDF8", 0.70f, 1.12f, 0.65f, 0f);
        public static readonly Spec QuestComplete = new Spec(
            "#E8A832", 0.60f, 1.10f, 0.75f, 0f);

        public const float ListStaggerSeconds = 0.045f;
        public const float ListItemEnterSeconds = 0.18f;
        public const float ListItemOffsetY = 16f;
        public const float ButtonPressScale = 0.94f;
        public const float ButtonPressSeconds = 0.06f;
        public const float ButtonHoverScale = 1.03f;
        public const float ButtonHoverSeconds = 0.10f;
        public const float JumpFadeSeconds = 0.35f;
        public const float NodeUnlockSeconds = 0.40f;
        public const float BranchPulseSeconds = 0.80f;
        public const float OutcomeBannerSeconds = 0.55f;
        public const float ResourceFlySeconds = 0.50f;

        public static Spec For(Kind kind)
        {
            switch (kind)
            {
                case Kind.CriticalHit: return CriticalHit;
                case Kind.ShieldAbsorb: return ShieldAbsorb;
                case Kind.DebuffApply: return DebuffApply;
                case Kind.ResourceGain: return ResourceGain;
                case Kind.CardUpgrade: return CardUpgrade;
                case Kind.BossWarning: return BossWarning;
                case Kind.RegionUnlock: return RegionUnlock;
                case Kind.QuestComplete: return QuestComplete;
                default: return NormalAttack;
            }
        }

        public static bool IsValid(Spec spec)
        {
            if (string.IsNullOrEmpty(spec.ColorHex) || spec.ColorHex[0] != '#') return false;
            if (spec.ColorHex.Length != 7) return false;
            if (spec.DurationSeconds < 0.05f || spec.DurationSeconds > 2.5f) return false;
            if (spec.PeakScale < 1f || spec.PeakScale > 1.5f) return false;
            if (spec.ParticleDensity < 0f || spec.ParticleDensity > 1f) return false;
            if (spec.ShakeStrength < 0f || spec.ShakeStrength > 40f) return false;
            return true;
        }

        public static bool DefaultsAreValid()
        {
            return IsValid(NormalAttack)
                && IsValid(CriticalHit)
                && IsValid(ShieldAbsorb)
                && IsValid(DebuffApply)
                && IsValid(ResourceGain)
                && IsValid(CardUpgrade)
                && IsValid(BossWarning)
                && IsValid(RegionUnlock)
                && IsValid(QuestComplete)
                && ListStaggerSeconds > 0f && ListStaggerSeconds <= 0.2f
                && ButtonPressScale >= 0.85f && ButtonPressScale < 1f
                && JumpFadeSeconds >= 0.1f && JumpFadeSeconds <= 1.2f
                && OutcomeBannerSeconds >= 0.2f && OutcomeBannerSeconds <= 1.5f;
        }
    }
}
