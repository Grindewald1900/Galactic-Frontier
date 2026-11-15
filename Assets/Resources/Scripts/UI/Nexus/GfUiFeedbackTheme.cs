using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Data asset for feel-pass feedback vocabulary (color / rhythm / particle density / duration).
    /// Defaults mirror <see cref="UiFeedbackRules"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "GfUiFeedbackTheme", menuName = "Galactic Frontier/UI/Feedback Theme")]
    public sealed class GfUiFeedbackTheme : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public Color Color;
            public float DurationSeconds;
            public float PeakScale;
            public float ParticleDensity;
            public float ShakeStrength;

            public UiFeedbackRules.Spec ToSpec() =>
                new UiFeedbackRules.Spec(ToHex(Color), DurationSeconds, PeakScale, ParticleDensity, ShakeStrength);

            public static Entry From(UiFeedbackRules.Spec spec) => new Entry
            {
                Color = ParseHex(spec.ColorHex),
                DurationSeconds = spec.DurationSeconds,
                PeakScale = spec.PeakScale,
                ParticleDensity = spec.ParticleDensity,
                ShakeStrength = spec.ShakeStrength
            };

            static Color ParseHex(string hex)
            {
                return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
            }

            static string ToHex(Color c)
            {
                return "#" + ColorUtility.ToHtmlStringRGB(c);
            }
        }

        public Entry NormalAttack = Entry.From(UiFeedbackRules.NormalAttack);
        public Entry CriticalHit = Entry.From(UiFeedbackRules.CriticalHit);
        public Entry ShieldAbsorb = Entry.From(UiFeedbackRules.ShieldAbsorb);
        public Entry DebuffApply = Entry.From(UiFeedbackRules.DebuffApply);
        public Entry ResourceGain = Entry.From(UiFeedbackRules.ResourceGain);
        public Entry CardUpgrade = Entry.From(UiFeedbackRules.CardUpgrade);
        public Entry BossWarning = Entry.From(UiFeedbackRules.BossWarning);
        public Entry RegionUnlock = Entry.From(UiFeedbackRules.RegionUnlock);
        public Entry QuestComplete = Entry.From(UiFeedbackRules.QuestComplete);

        [Header("Chrome (also on GfUiMotionTheme)")]
        public float ListStaggerSeconds = UiFeedbackRules.ListStaggerSeconds;
        public float ListItemEnterSeconds = UiFeedbackRules.ListItemEnterSeconds;
        public float ListItemOffsetY = UiFeedbackRules.ListItemOffsetY;
        public float ButtonPressScale = UiFeedbackRules.ButtonPressScale;
        public float ButtonPressSeconds = UiFeedbackRules.ButtonPressSeconds;
        public float ButtonHoverScale = UiFeedbackRules.ButtonHoverScale;
        public float ButtonHoverSeconds = UiFeedbackRules.ButtonHoverSeconds;
        public float JumpFadeSeconds = UiFeedbackRules.JumpFadeSeconds;
        public float NodeUnlockSeconds = UiFeedbackRules.NodeUnlockSeconds;
        public float BranchPulseSeconds = UiFeedbackRules.BranchPulseSeconds;
        public float OutcomeBannerSeconds = UiFeedbackRules.OutcomeBannerSeconds;
        public float ResourceFlySeconds = UiFeedbackRules.ResourceFlySeconds;

        public Entry Get(UiFeedbackRules.Kind kind)
        {
            switch (kind)
            {
                case UiFeedbackRules.Kind.CriticalHit: return CriticalHit;
                case UiFeedbackRules.Kind.ShieldAbsorb: return ShieldAbsorb;
                case UiFeedbackRules.Kind.DebuffApply: return DebuffApply;
                case UiFeedbackRules.Kind.ResourceGain: return ResourceGain;
                case UiFeedbackRules.Kind.CardUpgrade: return CardUpgrade;
                case UiFeedbackRules.Kind.BossWarning: return BossWarning;
                case UiFeedbackRules.Kind.RegionUnlock: return RegionUnlock;
                case UiFeedbackRules.Kind.QuestComplete: return QuestComplete;
                default: return NormalAttack;
            }
        }

        public bool IsValid()
        {
            return UiFeedbackRules.IsValid(NormalAttack.ToSpec())
                && UiFeedbackRules.IsValid(CriticalHit.ToSpec())
                && UiFeedbackRules.IsValid(ShieldAbsorb.ToSpec())
                && UiFeedbackRules.IsValid(DebuffApply.ToSpec())
                && UiFeedbackRules.IsValid(ResourceGain.ToSpec())
                && UiFeedbackRules.IsValid(CardUpgrade.ToSpec())
                && UiFeedbackRules.IsValid(BossWarning.ToSpec())
                && UiFeedbackRules.IsValid(RegionUnlock.ToSpec())
                && UiFeedbackRules.IsValid(QuestComplete.ToSpec());
        }

        public void ResetToDefaults()
        {
            NormalAttack = Entry.From(UiFeedbackRules.NormalAttack);
            CriticalHit = Entry.From(UiFeedbackRules.CriticalHit);
            ShieldAbsorb = Entry.From(UiFeedbackRules.ShieldAbsorb);
            DebuffApply = Entry.From(UiFeedbackRules.DebuffApply);
            ResourceGain = Entry.From(UiFeedbackRules.ResourceGain);
            CardUpgrade = Entry.From(UiFeedbackRules.CardUpgrade);
            BossWarning = Entry.From(UiFeedbackRules.BossWarning);
            RegionUnlock = Entry.From(UiFeedbackRules.RegionUnlock);
            QuestComplete = Entry.From(UiFeedbackRules.QuestComplete);
            ListStaggerSeconds = UiFeedbackRules.ListStaggerSeconds;
            ListItemEnterSeconds = UiFeedbackRules.ListItemEnterSeconds;
            ListItemOffsetY = UiFeedbackRules.ListItemOffsetY;
            ButtonPressScale = UiFeedbackRules.ButtonPressScale;
            ButtonPressSeconds = UiFeedbackRules.ButtonPressSeconds;
            ButtonHoverScale = UiFeedbackRules.ButtonHoverScale;
            ButtonHoverSeconds = UiFeedbackRules.ButtonHoverSeconds;
            JumpFadeSeconds = UiFeedbackRules.JumpFadeSeconds;
            NodeUnlockSeconds = UiFeedbackRules.NodeUnlockSeconds;
            BranchPulseSeconds = UiFeedbackRules.BranchPulseSeconds;
            OutcomeBannerSeconds = UiFeedbackRules.OutcomeBannerSeconds;
            ResourceFlySeconds = UiFeedbackRules.ResourceFlySeconds;
        }
    }
}
