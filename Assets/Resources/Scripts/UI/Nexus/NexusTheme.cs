using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Visual tokens aligned with the Figma Make command theme (index.css).
    /// Optional overrides load from <see cref="GfUiVisualTheme"/> (feel-pass).
    /// </summary>
    public static class NexusTheme
    {
        static GfUiVisualTheme visualCached;

        /// <summary>Consolidated feel-pass visual theme asset (colors / type / radius / spacing).</summary>
        public static GfUiVisualTheme Visual
        {
            get
            {
                if (visualCached != null)
                    return visualCached;
                visualCached = UnityEngine.Resources.Load<GfUiVisualTheme>(UiFeedbackRules.VisualThemeResourcePath);
                if (visualCached == null)
                {
                    visualCached = ScriptableObject.CreateInstance<GfUiVisualTheme>();
                    visualCached.ResetToDefaults();
                }
                return visualCached;
            }
        }

        public static void ClearVisualCache() => visualCached = null;

        /// <summary>True when content fits both 1600×900 and 1920×1080 with chrome pads.</summary>
        public static bool LayoutFitsReferenceResolutions() =>
            Visual.LayoutFits(1600f, 900f) && Visual.LayoutFits(1920f, 1080f);

        public const float NavCollapsedWidth = 64f;
        public const float NavExpandedWidth = 220f;
        public const float TopBarHeight = 80f;
        public const float BreadcrumbHeight = 32f;
        public const float StatusBarHeight = 22f;
        /// <summary>Top marquee is parked; keep 0 so chrome/content offsets stay aligned.</summary>
        public const float NotificationBarHeight = 0f;
        public const bool NotificationBarEnabled = false;
        public static float ChromeHeaderHeight => TopBarHeight + NotificationBarHeight + BreadcrumbHeight;

        public static readonly Color Background = Hex("#07091A");
        public static readonly Color Surface = Hex("#0D1228");
        public static readonly Color SurfaceRaised = Hex("#111830");
        public static readonly Color SurfaceHover = Hex("#182040");
        public static readonly Color Border = Hex("#28324D");
        public static readonly Color BorderSoft = new Color(148f / 255f, 163f / 255f, 184f / 255f, 0.1f);
        public static readonly Color Gold = Hex("#E8A832");
        public static readonly Color Cyan = Hex("#38BDF8");
        public static readonly Color Green = Hex("#34D399");
        public static readonly Color Purple = Hex("#A78BFA");
        public static readonly Color Red = Hex("#F87171");
        /// <summary>NPC quest category accent (P1 §5.3 — pink/orange).</summary>
        public static readonly Color Npc = Hex("#FB923C");
        public static readonly Color Text = Hex("#E2E8F0");
        public static readonly Color MutedText = Hex("#64748B");
        public static readonly Color DimText = Hex("#94A3B8");

        // Highlighted (claimable) quest card: opaque plate + text/button pairs that clear 4.5:1.
        public static readonly Color QuestHighlightPlate = Hex(QuestCardContrastRules.HighlightPlateHex);
        public static readonly Color QuestHighlightText = Hex(QuestCardContrastRules.HighlightTextHex);
        public static readonly Color QuestCardBodyText = Hex(QuestCardContrastRules.BodyTextHex);
        public static readonly Color SecondarySolidPlate = Hex(QuestCardContrastRules.SecondaryPlateHex);
        public static readonly Color SecondarySolidLabel = Hex(QuestCardContrastRules.SecondaryLabelHex);

        /// <summary>Category colour bar for quest tracker / bridge entries (P1 §5.3).</summary>
        public static Color QuestCategoryColor(Assets.Resources.Scripts.Quest.Domain.QuestCategory category) =>
            category switch
            {
                Assets.Resources.Scripts.Quest.Domain.QuestCategory.Main => Gold,
                Assets.Resources.Scripts.Quest.Domain.QuestCategory.Production => Cyan,
                Assets.Resources.Scripts.Quest.Domain.QuestCategory.Gathering => Green,
                Assets.Resources.Scripts.Quest.Domain.QuestCategory.Exploration => Purple,
                Assets.Resources.Scripts.Quest.Domain.QuestCategory.Npc => Npc,
                _ => MutedText
            };

        // --- Typography (TMP point sizes) ---
        /// <summary>Global text scale (Settings → Text size). Font* constants are 1.0 design sizes; CreateText multiplies.</summary>
        public static float FontScale => UiFontScale.Current;

        public const float FontHero = 58f;
        public const float FontPageTitle = 22f;
        public const float FontSection = 15f;
        public const float FontBody = 14f;
        public const float FontBodySmall = 12f;
        public const float FontCaption = 11f;
        public const float FontButton = 14f;
        public const float FontButtonSmall = 12f;
        public const float FontGoalTitle = 17f;
        public const float FontNextStep = 13f;

        // --- Spacing / chrome ---
        public const float SpaceXs = 4f;
        public const float SpaceSm = 8f;
        public const float SpaceMd = 12f;
        public const float SpaceLg = 16f;
        public const float SpaceXl = 24f;
        public const float SpacePagePad = 28f;
        /// <summary>8 px grid tokens (design Page a3e0a58f item 1): 32 px page padding and 32 px section gap.</summary>
        public const float Space2xl = 32f;
        public const float PagePad = 32f;
        public const float ButtonHeight = 40f;
        public const float ButtonHeightSm = 30f;
        public const float IconSm = 28f;
        public const float IconMd = 48f;
        public const float IconLg = 64f;
        public const float RowGap = 8f;

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>Name color for quality grades F / D / C / B / S (Q1–Q5).</summary>
        public static Color QualityGradeColor(int quality) => quality switch
        {
            1 => Hex("#94A3B8"),
            2 => Hex("#E2E8F0"),
            3 => Hex("#34D399"),
            4 => Hex("#60A5FA"),
            5 => Hex("#E8A832"),
            _ => Text
        };

        private static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out Color color) ? color : Color.white;
        }
    }
}
