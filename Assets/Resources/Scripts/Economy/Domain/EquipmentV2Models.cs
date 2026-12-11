using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Equipment rarity. Ordinals and names mirror CharacterTier (None, TierE … TierSS) so UI can cast
    /// (CharacterTier)(int)rarity and reuse tier colours/badges (spec 31 §8.1, phase 2.2).
    /// </summary>
    public enum EquipRarity { None = 0, TierE = 1, TierD = 2, TierC = 3, TierB = 4, TierA = 5, TierS = 6, TierSS = 7 }

    public enum EquipSourceKind { Drop = 0, Quest = 1, NpcShop = 2, Craft = 3 }

    [Serializable]
    public class EquipStatBlock
    {
        public float attack, defense, hp, accuracy, dodge, critical, criticalDamage, speed, energyRate, damageReduction;
        /// <summary>Tool only: fractional gather cycle cut (0.08 = −8%).</summary>
        public float gatherCycleCut;
    }

    /// <summary>Static equipment definition (ItemDef extension, spec 31 §8.6).</summary>
    [Serializable]
    public class EquipDefV2
    {
        public string itemDefId = "";
        public EquipSlot equipSlot;
        public string weaponClass = "";
        public string[] archetypeAffinity = Array.Empty<string>();
        public EquipStatBlock baseStats = new EquipStatBlock();
        public EquipRarity rarityMin = EquipRarity.TierE;
        public EquipRarity rarityMax = EquipRarity.TierE;
        public string blueprintId = "";
        public string ascensionTableId = "";
        public int baseMaxDurability = 100;
        public string icon = "";
    }

    /// <summary>Saved equipment instance (spec 31 §8.6). Missing fields read as E / Lv1 / ★0.</summary>
    [Serializable]
    public class EquipInstanceV2
    {
        public string instanceId = "";
        public string itemDefId = "";
        public EquipRarity rarity = EquipRarity.None;
        public int quality;
        public int level;
        public float xp;
        public float storedXp;
        public int ascension;
        public int durability;
        public bool bound;
        public string equippedToCardId = "";
    }

    [Serializable]
    public class AscensionStep
    {
        public int to;
        public int levelCap;
        public List<ItemCost> items = new List<ItemCost>();
        public long credits;
        public string unlockNpcId = "";
    }

    [Serializable]
    public class ItemCost
    {
        public string itemDefId = "";
        public int count;
        public ItemCost() { }
        public ItemCost(string id, int n) { itemDefId = id; count = n; }
    }

    [Serializable]
    public class AscensionTable
    {
        public string ascensionTableId = "";
        public List<AscensionStep> steps = new List<AscensionStep>();
    }

    [Serializable]
    public class BlueprintDef
    {
        public string blueprintId = "";
        public string fragmentItemId = "";
        public int fragmentsToCombine = 10;
        public string recipeId = "";
        public string producesItemDefId = "";
    }

    [Serializable]
    public class EquipSourceEntry
    {
        public string itemOrBlueprintId = "";
        public EquipSourceKind kind;
        /// <summary>Quest id, NPC id, drop table id, or recipe id depending on kind.</summary>
        public string sourceRef = "";
        public string note = "";
    }

    /// <summary>New save section for equipment v2. Lives beside the legacy inventory; does not change it.</summary>
    [Serializable]
    public class EquipmentSaveSection
    {
        public int version = 1;
        public List<EquipInstanceV2> instances = new List<EquipInstanceV2>();
        public List<string> learnedBlueprints = new List<string>();
        public List<ItemCost> blueprintFragments = new List<ItemCost>();
        public List<string> unlockedNpcIds = new List<string>();
        /// <summary>Boss ids whose first-clear guaranteed drop was already granted.</summary>
        public List<string> clearedBossIds = new List<string>();
    }

    /// <summary>Runtime publication point used by panels, battle, and simulation bridges.</summary>
    public static class EquipmentV2RuntimeState
    {
        public static IList<EquipInstanceV2> Instances;
        public static System.Func<string, string> ArchetypeForCard;
    }
}
