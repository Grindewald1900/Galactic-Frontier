using System;
using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Settings → 战斗画面 values in PlayerPrefs. The battle reads them at start and listens to
    /// <see cref="Changed"/> so edits apply live.
    /// </summary>
    public static class BattleVisualSettings
    {
        public static event Action Changed;

        public static BattleBlurLevel Blur
        {
            get => BattleVisualSettingsRules.ClampBlur(
                PlayerPrefs.GetInt(BattleVisualSettingsRules.BlurPrefKey, (int)BattleVisualSettingsRules.DefaultBlur));
            set
            {
                var v = BattleVisualSettingsRules.ClampBlur((int)value);
                if (v == Blur && PlayerPrefs.HasKey(BattleVisualSettingsRules.BlurPrefKey))
                    return;
                PlayerPrefs.SetInt(BattleVisualSettingsRules.BlurPrefKey, (int)v);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static int DimPercent
        {
            get => BattleVisualSettingsRules.ClampDimPercent(
                PlayerPrefs.GetInt(BattleVisualSettingsRules.DimPrefKey, BattleVisualSettingsRules.DefaultDimPercent));
            set
            {
                int v = BattleVisualSettingsRules.ClampDimPercent(value);
                if (v == DimPercent && PlayerPrefs.HasKey(BattleVisualSettingsRules.DimPrefKey))
                    return;
                PlayerPrefs.SetInt(BattleVisualSettingsRules.DimPrefKey, v);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(BattleVisualSettingsRules.BlurPrefKey);
            PlayerPrefs.DeleteKey(BattleVisualSettingsRules.DimPrefKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
