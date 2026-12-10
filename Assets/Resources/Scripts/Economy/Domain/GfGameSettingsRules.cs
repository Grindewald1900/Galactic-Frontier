using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Engine-free rules for the system settings (display / audio / gameplay / motion) persisted in PlayerPrefs.
    /// The Unity side (<c>GfGameSettings</c>) reads/writes the keys and applies the values.
    /// </summary>
    public static class GfGameSettingsRules
    {
        public const string MasterVolumeKey = "gf_settings_master_volume";
        public const string MusicVolumeKey = "gf_settings_music_volume";
        public const string SfxVolumeKey = "gf_settings_sfx_volume";
        public const string FullscreenKey = "gf_settings_fullscreen";
        public const string VSyncKey = "gf_settings_vsync";
        public const string FrameCapKey = "gf_settings_frame_cap";
        public const string ResolutionWidthKey = "gf_settings_resolution_w";
        public const string ResolutionHeightKey = "gf_settings_resolution_h";
        public const string BattleSpeedKey = "gf_settings_battle_speed";
        public const string DamageNumbersKey = "gf_settings_damage_numbers";
        public const string ReducedMotionKey = "gf_settings_reduced_motion";

        public const float DefaultVolume = 1f;
        public const int DefaultFrameCap = 0; // 0 = unlimited
        public const float DefaultBattleSpeed = 1f;

        public static readonly int[] FrameCapOptions = { 0, 30, 60, 120 };
        public static readonly float[] BattleSpeedOptions = { 1f, 2f };

        public static float ClampVolume(float value)
        {
            if (float.IsNaN(value))
                return DefaultVolume;
            return Math.Max(0f, Math.Min(1f, value));
        }

        public static int SanitizeFrameCap(int value)
        {
            foreach (int option in FrameCapOptions)
                if (option == value)
                    return value;
            return DefaultFrameCap;
        }

        public static float SanitizeBattleSpeed(float value)
        {
            foreach (float option in BattleSpeedOptions)
                if (Math.Abs(option - value) < 0.01f)
                    return option;
            return DefaultBattleSpeed;
        }

        /// <summary>Effective source volume = master × channel.</summary>
        public static float ChannelVolume(float master, float channel) =>
            ClampVolume(master) * ClampVolume(channel);

        /// <summary>Unique resolutions (w,h) sorted ascending, dropping tiny ones and duplicates by size.</summary>
        public static List<(int w, int h)> UniqueResolutions(IEnumerable<(int w, int h)> source)
        {
            var result = new List<(int w, int h)>();
            if (source == null)
                return result;
            var seen = new HashSet<long>();
            foreach (var r in source)
            {
                if (r.w < 1024 || r.h < 576)
                    continue;
                long key = ((long)r.w << 32) | (uint)r.h;
                if (seen.Add(key))
                    result.Add(r);
            }
            result.Sort((a, b) => a.w != b.w ? a.w.CompareTo(b.w) : a.h.CompareTo(b.h));
            return result;
        }

        /// <summary>Index of the resolution matching (w,h), else the closest by pixel count, else -1.</summary>
        public static int FindResolutionIndex(List<(int w, int h)> list, int w, int h)
        {
            if (list == null || list.Count == 0)
                return -1;
            for (int i = 0; i < list.Count; i++)
                if (list[i].w == w && list[i].h == h)
                    return i;
            int best = 0;
            long target = (long)w * h;
            long bestDiff = long.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                long diff = Math.Abs((long)list[i].w * list[i].h - target);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = i;
                }
            }
            return best;
        }

        public static string ResolutionLabel(int w, int h) => w + "×" + h;

        public static string PercentLabel(float value) => ((int)Math.Round(ClampVolume(value) * 100f)) + "%";
    }
}
