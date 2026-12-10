using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>Runtime access to the reduced-motion preference for every UI motion helper.</summary>
    public static class GfUiMotionPolicy
    {
        public static bool ReducedMotion => GfGameSettings.ReducedMotion;

        public static float Seconds(float seconds) =>
            GfUiMotionPolicyRules.ScaleDuration(seconds, ReducedMotion);

        public static float Pixels(float pixels) =>
            GfUiMotionPolicyRules.ScaleOffset(pixels, ReducedMotion);
    }
}
