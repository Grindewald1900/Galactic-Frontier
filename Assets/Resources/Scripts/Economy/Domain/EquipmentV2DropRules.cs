using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Elite and boss equipment drops (spec 31 §8.2). Deterministic per seed.</summary>
    public static class EquipmentV2DropRules
    {
        public const float EliteEquipChance = 0.10f;
        public const float EliteFragmentChance = 0.15f;
        public const float BossRepeatEquipChance = 0.50f;
        public const float BossRepeatSChance = 0.10f;

        private static List<EquipDefV2> CombatDefs()
        {
            var defs = new List<EquipDefV2>();
            foreach (var x in EquipmentV2Catalog.All)
                if (x.equipSlot != EquipSlot.None && x.equipSlot != EquipSlot.Tool) defs.Add(x);
            defs.Sort((a, b) => string.CompareOrdinal(a.itemDefId, b.itemDefId));
            return defs;
        }

        /// <summary>Elite: 10% equipment at B–A, 15% blueprint fragment.</summary>
        public static EquipmentV2Rules.IdleDrop RollElite(int seed)
        {
            var rng = new Random(seed);
            var defs = CombatDefs();
            var d = new EquipmentV2Rules.IdleDrop();
            if (rng.NextDouble() < EliteEquipChance)
            {
                d.equipDefId = defs[rng.Next(defs.Count)].itemDefId;
                d.rarity = rng.NextDouble() < 0.7 ? EquipRarity.TierB : EquipRarity.TierA;
            }
            if (rng.NextDouble() < EliteFragmentChance)
            {
                var bp = EquipmentV2Catalog.GetBlueprint(defs[rng.Next(defs.Count)].blueprintId);
                if (bp != null) d.fragmentId = bp.fragmentItemId;
            }
            return d;
        }

        /// <summary>
        /// Boss: first clear (per bossId, recorded in save) always drops A. Repeat clears: 50% drop,
        /// of which 10% are S, otherwise A.
        /// </summary>
        public static EquipmentV2Rules.IdleDrop RollBoss(string bossId, int seed, EquipmentSaveSection save)
        {
            var rng = new Random(seed);
            var defs = CombatDefs();
            var d = new EquipmentV2Rules.IdleDrop();
            bool first = save != null && !string.IsNullOrEmpty(bossId) && !save.clearedBossIds.Contains(bossId);
            if (first)
            {
                save.clearedBossIds.Add(bossId);
                d.equipDefId = defs[rng.Next(defs.Count)].itemDefId;
                d.rarity = EquipRarity.TierA;
                return d;
            }
            if (rng.NextDouble() < BossRepeatEquipChance)
            {
                d.equipDefId = defs[rng.Next(defs.Count)].itemDefId;
                d.rarity = rng.NextDouble() < BossRepeatSChance ? EquipRarity.TierS : EquipRarity.TierA;
            }
            return d;
        }
    }
}
