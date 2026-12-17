using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain.Outfits
{
    /// <summary>One stat bonus line on an outfit (pct values are fractions, e.g. 0.08 = +8%).</summary>
    [Serializable]
    public class OutfitStatBonus
    {
        public string stat;
        public float value;
    }

    /// <summary>Catalog row for one outfit item (spec 31 §9.1/§9.2). Rarity reuses CharacterTier names (TierE..TierSS).</summary>
    [Serializable]
    public class OutfitDef
    {
        public string outfitId;
        public string itemDefId;
        public string characterName;
        public string rarity;
        public string nameZh;
        public string conceptZh;
        public List<OutfitStatBonus> bonus = new List<OutfitStatBonus>();
        public string portraitKey;
        public string promptRef;
        public List<string> sources = new List<string>();
        public string sourceNoteZh;
        public int shopLimit;
    }

    [Serializable]
    public class OutfitCatalogFile
    {
        public int version = 1;
        public List<OutfitDef> outfits = new List<OutfitDef>();
    }

    [Serializable]
    public class OwnedOutfit
    {
        public string outfitId;
        /// <summary>0..3; each star adds +25% to the character-specific bonus.</summary>
        public int star;
    }

    [Serializable]
    public class EquippedOutfit
    {
        public string characterName;
        public string outfitId;
    }

    /// <summary>Save section for outfits (add to the save root as "outfits"; see integration notes).</summary>
    [Serializable]
    public class OutfitSaveState
    {
        public int version = 1;
        public List<OwnedOutfit> unlocked = new List<OwnedOutfit>();
        public List<EquippedOutfit> equipped = new List<EquippedOutfit>();
        public int tailorTickets;
    }

    public enum OutfitUseResult
    {
        Invalid,
        Unlocked,
        StarRaised,
        AtMaxStar
    }

    public enum OutfitSourceKind
    {
        Unknown,
        Quest,
        Shop,
        Drop,
        Event
    }

    public readonly struct OutfitSource
    {
        public readonly OutfitSourceKind Kind;
        public readonly string Id;
        public OutfitSource(OutfitSourceKind kind, string id) { Kind = kind; Id = id; }
    }

    /// <summary>Base stat block the modifier hook works on (mirrors CardEntity hp/attack/defense/speed).</summary>
    public struct OutfitStatBlock
    {
        public float Hp;
        public float Attack;
        public float Defense;
        public float Speed;
        public OutfitStatBlock(float hp, float attack, float defense, float speed) { Hp = hp; Attack = attack; Defense = defense; Speed = speed; }
    }
}
