using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Minimum viable gear → combat/gather effects. Broken durability grants nothing.
    /// Quality scales the bonus lightly (Q1 = 0.85× … Q5 = 1.25×).
    /// </summary>
    public static class EquipmentCombatRules
    {
        public struct Bonuses
        {
            public float attack;
            public float defense;
            public float hp;
            public float accuracy;
            public float dodge;
            public float critical;
            public float criticalDamage;
            public float speed;
            public float energyRate;
            public float damageReduction;
            /// <summary>Multiplies gather cycle length; 1 = unchanged, lower is faster.</summary>
            public float gatherCycleMul;
        }

        public static Bonuses ForCard(string cardId, IList<InventoryStack> items)
        {
            if (EquipmentV2RuntimeState.Instances != null)
            {
                var v2 = EquipmentV2Rules.ForCard(
                    cardId,
                    EquipmentV2RuntimeState.Instances,
                    EquipmentV2RuntimeState.ArchetypeForCard?.Invoke(cardId));
                return new Bonuses
                {
                    attack = v2.attack,
                    defense = v2.defense,
                    hp = v2.hp,
                    accuracy = v2.accuracy,
                    dodge = v2.dodge,
                    critical = v2.critical,
                    criticalDamage = v2.criticalDamage,
                    speed = v2.speed,
                    energyRate = v2.energyRate,
                    damageReduction = v2.damageReduction,
                    gatherCycleMul = Math.Clamp(1f - v2.gatherCycleCut, 0.7f, 1f)
                };
            }
            var result = new Bonuses { gatherCycleMul = 1f };
            if (string.IsNullOrEmpty(cardId) || items == null) return result;

            foreach (var item in items)
            {
                if (item == null || item.equippedToCardId != cardId) continue;
                if (DurabilityRules.IsBroken(item.durability)) continue;
                var defId = item.itemDefId;
                var def = ItemCatalog.Get(defId);
                if (def == null || def.equipSlot == EquipSlot.None) continue;

                float scale = QualityScale(item.quality);
                switch (def.equipSlot)
                {
                    case EquipSlot.Weapon:
                        result.attack += WeaponAttack(defId) * scale;
                        break;
                    case EquipSlot.Armor:
                        result.defense += ArmorDefense(defId) * scale;
                        break;
                    case EquipSlot.Accessory:
                        result.accuracy += AccessoryAccuracy(defId) * scale;
                        result.dodge += AccessoryDodge(defId) * scale;
                        break;
                    case EquipSlot.Tool:
                        result.gatherCycleMul *= GatherCycleMultiplier(defId, scale);
                        break;
                }
            }

            if (result.gatherCycleMul <= 0f)
                result.gatherCycleMul = 1f;
            return result;
        }

        public static float QualityScale(int quality)
        {
            int q = Math.Clamp(quality <= 0 ? EconomyConstants.DefaultQuality : quality, 1, 5);
            return 0.75f + q * 0.1f; // Q1=0.85 … Q5=1.25
        }

        private static float WeaponAttack(string defId) => defId switch
        {
            "eq_pulse_rifle" => 4f,
            "eq_plasma_blade" => 5f,
            _ => 3f
        };

        private static float ArmorDefense(string defId) => defId switch
        {
            "eq_composite_armor" => 4f,
            "eq_shield_vest" => 3f,
            _ => 2f
        };

        private static float AccessoryAccuracy(string defId) => defId switch
        {
            "eq_scope" => 0.06f,
            "eq_energy_pack" => 0.02f,
            _ => 0f
        };

        private static float AccessoryDodge(string defId) => defId switch
        {
            "eq_synth_cloak" => 0.05f,
            _ => 0f
        };

        private static float GatherCycleMultiplier(string defId, float qualityScale)
        {
            if (defId != "eq_gather_drill") return 1f;
            float cut = 0.15f * qualityScale;
            return Math.Clamp(1f - cut, 0.7f, 1f);
        }
    }
}
