using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain.Outfits
{
    /// <summary>Pure rules for outfit items: use-to-unlock, duplicate star, dismantle, equip, bonuses, sources (spec 31 §9, phase 3).</summary>
    public static class OutfitRules
    {
        public const int MaxStar = 3;
        public const float StarBonusStep = 0.25f;
        public const float CollectionHpPerOutfit = 0.001f;
        public const float CollectionHpCap = 0.05f;
        public const string TailorShopSource = "shop:npc_tailor";

        /// <summary>Rarity rank 1..7 for TierE..TierSS (same ordering as CharacterTier); 0 if unknown.</summary>
        public static int RarityRank(string tier)
        {
            switch (tier)
            {
                case "TierE": return 1;
                case "TierD": return 2;
                case "TierC": return 3;
                case "TierB": return 4;
                case "TierA": return 5;
                case "TierS": return 6;
                case "TierSS": return 7;
                default: return 0;
            }
        }

        /// <summary>Spec §9.2 main-stat bonus by rarity: E1% D2% C3% B4% A6% S8% SS10%.</summary>
        public static float MainStatPctForRarity(string tier)
        {
            switch (RarityRank(tier))
            {
                case 1: return 0.01f;
                case 2: return 0.02f;
                case 3: return 0.03f;
                case 4: return 0.04f;
                case 5: return 0.06f;
                case 6: return 0.08f;
                case 7: return 0.10f;
                default: return 0f;
            }
        }

        /// <summary>Tailor tickets returned when dismantling an unused outfit item (draft values, tune in phase 4).</summary>
        public static int DismantleTickets(string tier)
        {
            switch (RarityRank(tier))
            {
                case 1: case 2: return 1;
                case 3: return 2;
                case 4: return 3;
                case 5: return 5;
                case 6: return 8;
                case 7: return 12;
                default: return 0;
            }
        }

        public static OwnedOutfit FindOwned(OutfitSaveState state, string outfitId)
        {
            if (state?.unlocked == null) return null;
            foreach (var o in state.unlocked)
                if (o != null && o.outfitId == outfitId) return o;
            return null;
        }

        public static bool IsUnlocked(OutfitSaveState state, string outfitId) => FindOwned(state, outfitId) != null;

        /// <summary>Consumes one outfit item: first use unlocks, later uses raise star up to MaxStar.
        /// Caller removes the item from inventory only when the result is Unlocked or StarRaised.</summary>
        public static OutfitUseResult Use(OutfitSaveState state, OutfitDef def)
        {
            if (state == null || def == null || string.IsNullOrEmpty(def.outfitId))
                return OutfitUseResult.Invalid;
            state.unlocked ??= new List<OwnedOutfit>();
            var owned = FindOwned(state, def.outfitId);
            if (owned == null)
            {
                state.unlocked.Add(new OwnedOutfit { outfitId = def.outfitId, star = 0 });
                return OutfitUseResult.Unlocked;
            }
            if (owned.star >= MaxStar)
                return OutfitUseResult.AtMaxStar;
            owned.star++;
            return OutfitUseResult.StarRaised;
        }

        /// <summary>Dismantles one unused outfit item into tailor tickets. Returns tickets granted.</summary>
        public static int Dismantle(OutfitSaveState state, OutfitDef def)
        {
            if (state == null || def == null) return 0;
            var t = DismantleTickets(def.rarity);
            state.tailorTickets += t;
            return t;
        }

        /// <summary>Equips an unlocked outfit on its own character. Fails for locked or other-character outfits.</summary>
        public static bool Equip(OutfitSaveState state, OutfitDef def, string characterName)
        {
            if (state == null || def == null || !IsUnlocked(state, def.outfitId)) return false;
            if (!string.Equals(def.characterName, characterName, StringComparison.Ordinal)) return false;
            state.equipped ??= new List<EquippedOutfit>();
            state.equipped.RemoveAll(e => e == null || e.characterName == characterName);
            state.equipped.Add(new EquippedOutfit { characterName = characterName, outfitId = def.outfitId });
            return true;
        }

        public static void Unequip(OutfitSaveState state, string characterName)
        {
            state?.equipped?.RemoveAll(e => e == null || e.characterName == characterName);
        }

        public static string EquippedOutfitId(OutfitSaveState state, string characterName)
        {
            if (state?.equipped == null) return null;
            foreach (var e in state.equipped)
                if (e != null && e.characterName == characterName) return e.outfitId;
            return null;
        }

        /// <summary>Account wardrobe collection: +0.1% team HP per unlocked outfit, capped at +5%.</summary>
        public static float CollectionHpPct(OutfitSaveState state)
        {
            var n = state?.unlocked?.Count ?? 0;
            return Math.Min(CollectionHpCap, n * CollectionHpPerOutfit);
        }

        /// <summary>Character-specific bonuses of the equipped outfit, star-scaled (×(1+0.25·star)). Empty if none.</summary>
        public static Dictionary<string, float> CharacterBonuses(OutfitSaveState state, OutfitCatalog catalog, string characterName)
        {
            var result = new Dictionary<string, float>(StringComparer.Ordinal);
            var id = EquippedOutfitId(state, characterName);
            if (id == null || catalog == null || !catalog.TryGet(id, out var def)) return result;
            if (!string.Equals(def.characterName, characterName, StringComparison.Ordinal)) return result;
            var owned = FindOwned(state, id);
            if (owned == null) return result;
            var mult = 1f + StarBonusStep * Math.Max(0, Math.Min(MaxStar, owned.star));
            foreach (var b in def.bonus)
            {
                if (b == null || string.IsNullOrEmpty(b.stat)) continue;
                result.TryGetValue(b.stat, out var cur);
                result[b.stat] = cur + b.value * mult;
            }
            return result;
        }

        /// <summary>Stat-modifier hook: applies equipped-outfit pct bonuses (own character only) and the account collection HP bonus.
        /// Non-core stats (burn/stun/crit/dodge/...) are returned via CharacterBonuses for the battle layer.</summary>
        public static OutfitStatBlock Apply(OutfitStatBlock baseStats, OutfitSaveState state, OutfitCatalog catalog, string characterName)
        {
            var b = CharacterBonuses(state, catalog, characterName);
            float Get(string k) => b.TryGetValue(k, out var v) ? v : 0f;
            var hpPct = Get("hpPct") + CollectionHpPct(state);
            return new OutfitStatBlock(
                baseStats.Hp * (1f + hpPct),
                baseStats.Attack * (1f + Get("attackPct")),
                baseStats.Defense * (1f + Get("defensePct")),
                baseStats.Speed * (1f + Get("speedPct")));
        }

        public static OutfitSource ParseSource(string token)
        {
            if (string.IsNullOrEmpty(token)) return new OutfitSource(OutfitSourceKind.Unknown, null);
            var i = token.IndexOf(':');
            var kind = i < 0 ? token : token.Substring(0, i);
            var id = i < 0 ? "" : token.Substring(i + 1);
            switch (kind)
            {
                case "quest": return new OutfitSource(OutfitSourceKind.Quest, id);
                case "shop": return new OutfitSource(OutfitSourceKind.Shop, id);
                case "drop": return new OutfitSource(OutfitSourceKind.Drop, id);
                case "event": return new OutfitSource(OutfitSourceKind.Event, id);
                default: return new OutfitSource(OutfitSourceKind.Unknown, id);
            }
        }

        public static bool HasSource(OutfitDef def, OutfitSourceKind kind, string id = null)
        {
            if (def?.sources == null) return false;
            foreach (var s in def.sources)
            {
                var p = ParseSource(s);
                if (p.Kind == kind && (id == null || p.Id == id)) return true;
            }
            return false;
        }

        /// <summary>Deterministic weekly tailor stock: rotates through outfits sourced from shop:npc_tailor.</summary>
        public static List<OutfitDef> TailorWeeklyStock(OutfitCatalog catalog, int weekIndex, int count = 4)
        {
            var pool = new List<OutfitDef>();
            if (catalog != null)
                foreach (var d in catalog.All)
                    if (HasSource(d, OutfitSourceKind.Shop, "npc_tailor")) pool.Add(d);
            var result = new List<OutfitDef>();
            if (pool.Count == 0 || count <= 0) return result;
            var start = ((weekIndex % pool.Count) + pool.Count) % pool.Count * count % pool.Count;
            for (var k = 0; k < Math.Min(count, pool.Count); k++)
                result.Add(pool[(start + k) % pool.Count]);
            return result;
        }
    }
}
