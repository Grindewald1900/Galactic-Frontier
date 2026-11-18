using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.Utils
{
    /// <summary>
    /// Screenshot / verify mode switch. Off by default and reset on every Play Mode start; only the
    /// gf debug tooling (<c>gf capture_determinism</c>, gf-verify) turns it on. See <see cref="CaptureDeterminismRules"/>.
    /// </summary>
    public static class CaptureDeterminism
    {
        public static bool Active { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Active = false;

        /// <summary>Fixed-seed RNG for a starter tier roll in capture mode; null keeps the game's random roll.</summary>
        public static System.Random StarterTierRng(string characterName)
        {
            var seed = CaptureDeterminismRules.StarterTierRngSeed(Active, characterName);
            return seed.HasValue ? new System.Random(seed.Value) : null;
        }
    }
}
