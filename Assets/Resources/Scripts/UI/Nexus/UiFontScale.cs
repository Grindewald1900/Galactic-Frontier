using System;
using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Player-chosen global UI text scale (Settings → Text size). Saved in PlayerPrefs; <see cref="Changed"/>
    /// lets every <see cref="GfScaledText"/> re-apply immediately, so the change is live without a rebuild.
    /// </summary>
    public static class UiFontScale
    {
        static float? current;

        public static event Action Changed;

        public static float Current
        {
            get
            {
                if (!current.HasValue)
                    current = UiFontScaleRules.Sanitize(PlayerPrefs.GetFloat(UiFontScaleRules.PrefKey, UiFontScaleRules.Default));
                return current.Value;
            }
        }

        public static void Set(float scale)
        {
            scale = UiFontScaleRules.Sanitize(scale);
            if (current.HasValue && Mathf.Approximately(current.Value, scale))
                return;
            current = scale;
            PlayerPrefs.SetFloat(UiFontScaleRules.PrefKey, scale);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Changed = null;
        }
    }
}
