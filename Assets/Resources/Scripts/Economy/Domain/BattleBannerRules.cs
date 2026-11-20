using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Pose of the 「战斗开始」 banner at one moment; every field is already eased.</summary>
    public struct BattleBannerPose
    {
        public bool Visible;
        public float TitleAlpha;
        public float TitleScaleX;
        public float TitleOffsetX;
        public float TitleSpacing;
        public float Flash;
        public float SubtitleAlpha;
        public float SubtitleSpacing;
        public float BandAlpha;
        public float BandScaleX;
    }

    /// <summary>
    /// P0 #1 battle-start banner: horizontal stretch dash-in, letter-spacing collapse, 0.1s white flash on landing,
    /// short hold, quick exit. Pure function of time so captures can freeze any frame deterministically.
    /// Timings come from GfUiMotionTheme (defaults in UiMotionRules).
    /// </summary>
    public static class BattleBannerRules
    {
        public const string TitleId = "ui.battle.start_title";
        public const string SubtitleId = "ui.battle.start_subtitle";
        /// <summary>BattleController's legacy cue that the banner replaces.</summary>
        public const string LegacyCue = "Battle Start";

        public const string TitleFontPath = "Fonts/TMP/SmileySans-Oblique SDF";
        public const string SubtitleFontPath = "Fonts/TMP/Orbitron-ExtraBold SDF";

        public const float TitleSize = 104f;
        public const float SubtitleSize = 26f;
        public const float BandHeight = 190f;
        public const float DashStartScaleX = 1.9f;
        public const float DashStartOffsetX = 320f;
        public const float SpacingStart = 70f;
        public const float SpacingEnd = 6f;
        public const float SubtitleSpacingStart = 48f;
        public const float SubtitleSpacingEnd = 22f;
        public const float ExitOffsetX = -180f;
        public const float BandAlphaMax = 0.62f;

        public static float TotalSeconds(float dash, float flash, float hold, float exit) =>
            Math.Max(0f, dash) + Math.Max(0f, flash) + Math.Max(0f, hold) + Math.Max(0f, exit);

        public static BattleBannerPose Pose(float t, float dash, float flash, float hold, float exit)
        {
            dash = Math.Max(0.01f, dash);
            flash = Math.Max(0.01f, flash);
            hold = Math.Max(0f, hold);
            exit = Math.Max(0.01f, exit);
            var pose = new BattleBannerPose { TitleScaleX = 1f, TitleSpacing = SpacingEnd, SubtitleSpacing = SubtitleSpacingEnd, BandScaleX = 1f };
            float total = dash + flash + hold + exit;
            if (t < 0f || t >= total)
                return pose;
            pose.Visible = true;

            if (t < dash)
            {
                float u = OutCubic(t / dash);
                pose.TitleAlpha = Clamp01(t / (dash * 0.45f));
                pose.TitleScaleX = Lerp(DashStartScaleX, 1f, u);
                pose.TitleOffsetX = Lerp(DashStartOffsetX, 0f, u);
                pose.TitleSpacing = Lerp(SpacingStart, SpacingEnd, OutQuint(t / dash));
                pose.BandAlpha = BandAlphaMax * Clamp01(t / (dash * 0.6f));
                pose.BandScaleX = OutCubic(Clamp01(t / (dash * 0.8f)));
                pose.SubtitleSpacing = SubtitleSpacingStart;
                return pose;
            }

            pose.TitleAlpha = 1f;
            pose.BandAlpha = BandAlphaMax;
            float sinceLand = t - dash;
            // Subtitle settles over the flash plus the first part of the hold.
            float subWindow = flash + Math.Min(hold, 0.25f);
            float s = Clamp01(sinceLand / Math.Max(0.01f, subWindow));
            pose.SubtitleAlpha = OutCubic(s);
            pose.SubtitleSpacing = Lerp(SubtitleSpacingStart, SubtitleSpacingEnd, OutCubic(s));

            if (sinceLand < flash)
            {
                pose.Flash = 1f - sinceLand / flash;
                return pose;
            }
            if (sinceLand < flash + hold)
                return pose;

            float e = InCubic(Clamp01((sinceLand - flash - hold) / exit));
            pose.TitleAlpha = 1f - e;
            pose.SubtitleAlpha *= 1f - e;
            pose.TitleOffsetX = Lerp(0f, ExitOffsetX, e);
            pose.BandAlpha = BandAlphaMax * (1f - e);
            pose.BandScaleX = 1f - 0.35f * e;
            return pose;
        }

        static float Lerp(float a, float b, float u) => a + (b - a) * u;
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float OutCubic(float u) { u = 1f - Clamp01(u); return 1f - u * u * u; }
        static float OutQuint(float u) { u = 1f - Clamp01(u); return 1f - u * u * u * u * u; }
        static float InCubic(float u) { u = Clamp01(u); return u * u * u; }
    }
}
