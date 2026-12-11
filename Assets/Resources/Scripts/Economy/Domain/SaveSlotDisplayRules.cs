using System;
using System.Globalization;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Load-save slot display: which avatar to show for a save and how the summary lines read.
    /// The saved avatar is the per-save <c>avatar.png</c> path (<c>DataUtil.GetPlayerAvatarPath</c>);
    /// anything unusable falls back to a bundled character portrait key.
    /// </summary>
    public static class SaveSlotDisplayRules
    {
        /// <summary>Resources key under <c>Images/Cards/Characters/</c>; same preset the profile portrait falls back to.</summary>
        public const string DefaultAvatarKey = "Asra_01";
        public const string LastPlayedFormat = "yyyy-MM-dd HH:mm";
        public const string ProgressSeparator = "  ·  ";

        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

        /// <summary>
        /// <paramref name="saved"/> when it names an image file, otherwise <paramref name="fallback"/>
        /// (or <see cref="DefaultAvatarKey"/> when the fallback is blank).
        /// </summary>
        public static string ResolveAvatarKey(string saved, string fallback) =>
            ResolveAvatarKey(saved, fallback, null);

        /// <summary>
        /// Like <see cref="ResolveAvatarKey(string, string)"/>, and <paramref name="isKnown"/> (e.g. File.Exists)
        /// must also accept the saved value; null skips that check.
        /// </summary>
        public static string ResolveAvatarKey(string saved, string fallback, Func<string, bool> isKnown)
        {
            string safeFallback = string.IsNullOrWhiteSpace(fallback) ? DefaultAvatarKey : fallback.Trim();
            if (string.IsNullOrWhiteSpace(saved))
                return safeFallback;
            string trimmed = saved.Trim();
            if (!IsFileAvatar(trimmed))
                return safeFallback;
            if (isKnown != null && !isKnown(trimmed))
                return safeFallback;
            return trimmed;
        }

        /// <summary>True when the key is an on-disk image path rather than a Resources portrait key.</summary>
        public static bool IsFileAvatar(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return false;
            foreach (var ext in ImageExtensions)
            {
                if (key.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Local wall-clock time like <c>2026-12-10 21:05</c>; empty when the timestamp is unknown.</summary>
        public static string FormatLastPlayed(long unixSeconds, TimeSpan utcOffset)
        {
            if (unixSeconds <= 0)
                return string.Empty;
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds)
                .ToOffset(utcOffset)
                .ToString(LastPlayedFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>Level text, then the chapter text when one is known.</summary>
        public static string FormatProgress(string levelText, string chapterText)
        {
            string level = levelText ?? string.Empty;
            if (string.IsNullOrWhiteSpace(chapterText))
                return level;
            if (string.IsNullOrWhiteSpace(level))
                return chapterText;
            return level + ProgressSeparator + chapterText;
        }
    }
}
