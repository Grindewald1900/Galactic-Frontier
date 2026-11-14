using System;

namespace Assets.Resources.Scripts.Battle.Domain
{
    /// <summary>
    /// Shared combat-power score used by player cards, enemies, and recommended-stage hints.
    /// Contract: HP + 5·ATK + 5·DEF + accuracy + dodge + crit + critDmg + DR + energy + speed.
    /// </summary>
    public static class CombatPowerRules
    {
        public const float AtkWeight = 5f;
        public const float DefWeight = 5f;

        /// <summary>Default secondaries for authored enemies (see EnemyCatalog).</summary>
        public const float EnemyAccuracy = 0.9f;
        public const float EnemyDodge = 0.05f;
        public const float EnemyCritical = 0.05f;
        public const float EnemyCriticalDamage = 1.2f;
        public const float EnemyEnergy = 10f;

        public static int Score(
            float health,
            float attack,
            float defense,
            float speed,
            float accuracy = EnemyAccuracy,
            float dodge = EnemyDodge,
            float critical = EnemyCritical,
            float criticalDamage = EnemyCriticalDamage,
            float damageReduction = 0f,
            float energyRate = EnemyEnergy)
        {
            var raw = health
                + attack * AtkWeight
                + defense * DefWeight
                + accuracy
                + dodge
                + critical
                + criticalDamage
                + damageReduction
                + energyRate
                + speed;
            return (int)Math.Round(raw);
        }
    }
}
