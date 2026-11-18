namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Screenshot / gf-verify determinism. Only applies while capture mode is on (set by the gf debug
    /// tooling); normal play passes <c>deterministic = false</c> and keeps its random rolls and seeds.
    /// </summary>
    public static class CaptureDeterminismRules
    {
        /// <summary>Base seed for capture-mode starter tier rolls.</summary>
        public const int StarterTierSeed = 20261117;

        /// <summary>Stable 32-bit FNV-1a (string.GetHashCode is not stable across runtimes).</summary>
        public static uint Fnv1a(string text)
        {
            unchecked
            {
                uint hash = 2166136261u;
                foreach (char c in text ?? "")
                {
                    hash ^= c;
                    hash *= 16777619u;
                }
                return hash;
            }
        }

        /// <summary>Capture mode rolls starter tiers from a fixed per-character seed; null = game's own random roll.</summary>
        public static int? StarterTierRngSeed(bool deterministic, string characterName)
        {
            if (!deterministic)
                return null;
            return unchecked((int)(Fnv1a("starter:" + characterName) ^ (uint)StarterTierSeed));
        }

        /// <summary>Battle RNG seed: per-encounter constant in capture mode, else the caller's (time-based) seed.</summary>
        public static long ResolveBattleSeed(bool deterministic, string encounterId, long randomSeed)
        {
            if (!deterministic)
                return randomSeed;
            return Fnv1a("battle:" + (encounterId ?? ""));
        }

        /// <summary>Capture mode holds combat after the Round 1 banner so every capture shows the same frame.</summary>
        public static bool HoldBeforeFirstAction(bool deterministic, int round) => deterministic && round == 1;
    }
}
