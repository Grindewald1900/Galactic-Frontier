using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Phase-2 equipment rules: stats (§8.5), passive XP (§8.3), ascension (§8.4), blueprints, drops.</summary>
    public static class EquipmentV2Rules
    {
        public const float WeaponXpShare = 1.0f;
        public const float ArmorAccessoryXpShare = 0.6f;
        public const int MaxAscensionPhase2 = 2;
        public const float IdleEquipDropChance = 0.015f;
        public const float IdleFragmentDropChance = 0.05f;

        /// <summary>
        /// Card XP-to-next curve. Phase 1 owns the card curve; wire this to its function
        /// (weapon curve = card curve × 0.5). Fallback is a placeholder.
        /// </summary>
        public static Func<int, float> CardXpToNext = lv => 100f * (float)Math.Pow(Math.Max(1, lv), 1.5);

        public static float RarityFactor(EquipRarity r) => r switch
        {
            EquipRarity.TierD => 1.15f,
            EquipRarity.TierC => 1.30f,
            EquipRarity.TierB => 1.50f,
            EquipRarity.TierA => 1.75f,
            EquipRarity.TierS => 2.05f,
            EquipRarity.TierSS => 2.40f,
            _ => 1.00f
        };

        public static int LevelCapForAscension(int star) => star switch
        {
            <= 0 => 10, 1 => 20, 2 => 35, 3 => 50, 4 => 70, _ => 90
        };

        /// <summary>Legacy saves: missing rarity → E, level → 1, ascension → 0, quality → default.</summary>
        public static EquipInstanceV2 Normalize(EquipInstanceV2 e)
        {
            if (e == null) return null;
            if (e.rarity == EquipRarity.None) e.rarity = EquipRarity.TierE;
            if (e.level < 1) e.level = 1;
            if (e.ascension < 0) e.ascension = 0;
            if (e.quality <= 0) e.quality = EconomyConstants.DefaultQuality;
            return e;
        }

        public static EquipInstanceV2 FromLegacy(InventoryStack s)
        {
            if (s == null) return null;
            return Normalize(new EquipInstanceV2
            {
                instanceId = s.itemInstanceId, itemDefId = s.itemDefId, quality = s.quality,
                durability = s.durability, equippedToCardId = s.equippedToCardId ?? ""
            });
        }

        public static bool HasAffinity(EquipDefV2 def, string archetype)
        {
            if (def == null || string.IsNullOrEmpty(archetype) || def.archetypeAffinity == null) return false;
            return Array.IndexOf(def.archetypeAffinity, archetype) >= 0;
        }

        /// <summary>Scalar multiplier from §8.5 (everything except the base value).</summary>
        public static float Multiplier(EquipDefV2 def, EquipInstanceV2 e, string archetype)
        {
            Normalize(e);
            float m = RarityFactor(e.rarity)
                      * EquipmentCombatRules.QualityScale(e.quality)
                      * (1f + 0.05f * (e.level - 1))
                      * (1f + 0.12f * e.ascension);
            if (def.equipSlot == EquipSlot.Weapon && HasAffinity(def, archetype)) m *= 1.10f;
            return m;
        }

        public static EquipStatBlock Stats(EquipInstanceV2 e, string archetype = null)
        {
            var def = e == null ? null : EquipmentV2Catalog.Get(e.itemDefId);
            var o = new EquipStatBlock();
            if (def == null) return o;
            float m = Multiplier(def, e, archetype);
            var b = def.baseStats;
            o.attack = b.attack * m; o.defense = b.defense * m; o.hp = b.hp * m;
            o.accuracy = b.accuracy * m; o.dodge = b.dodge * m; o.critical = b.critical * m;
            o.criticalDamage = b.criticalDamage * m; o.speed = b.speed * m; o.energyRate = b.energyRate * m;
            o.damageReduction = b.damageReduction * m;
            // Tool: scale the cut by quality like legacy, clamp 0.7–1.
            o.gatherCycleCut = Math.Min(0.3f, b.gatherCycleCut * EquipmentCombatRules.QualityScale(e.quality));
            return o;
        }

        /// <summary>Sums equipped, non-broken items for one card.</summary>
        public static EquipStatBlock ForCard(string cardId, IList<EquipInstanceV2> items, string archetype = null)
        {
            var sum = new EquipStatBlock();
            if (string.IsNullOrEmpty(cardId) || items == null) return sum;
            foreach (var e in items)
            {
                if (e == null || e.equippedToCardId != cardId) continue;
                var def = EquipmentV2Catalog.Get(e.itemDefId);
                if (def == null || def.equipSlot == EquipSlot.None) continue;
                if (def.baseMaxDurability > 0 && e.durability <= 0 && e.durability != 0) continue;
                var s = Stats(e, archetype);
                sum.attack += s.attack; sum.defense += s.defense; sum.hp += s.hp; sum.accuracy += s.accuracy;
                sum.dodge += s.dodge; sum.critical += s.critical; sum.criticalDamage += s.criticalDamage;
                sum.speed += s.speed; sum.energyRate += s.energyRate; sum.damageReduction += s.damageReduction;
                sum.gatherCycleCut = Math.Max(sum.gatherCycleCut, s.gatherCycleCut);
            }
            return sum;
        }

        public static float XpShare(EquipSlot slot) => slot switch
        {
            EquipSlot.Weapon => WeaponXpShare,
            EquipSlot.Armor => ArmorAccessoryXpShare,
            EquipSlot.Accessory => ArmorAccessoryXpShare,
            _ => 0f
        };

        public static float XpToNext(int level) => CardXpToNext(level) * 0.5f;

        /// <summary>
        /// Card gained combat XP (already after deploy share / KO 80%). Grants each equipped item its share.
        /// Returns total XP granted. Same path for active and idle combat.
        /// </summary>
        public static float GrantCombatXp(string cardId, float cardXp, IList<EquipInstanceV2> items)
        {
            if (cardXp <= 0f || items == null || string.IsNullOrEmpty(cardId)) return 0f;
            float total = 0f;
            foreach (var e in items)
            {
                if (e == null || e.equippedToCardId != cardId) continue;
                var def = EquipmentV2Catalog.Get(e.itemDefId);
                if (def == null) continue;
                float gain = cardXp * XpShare(def.equipSlot);
                if (gain <= 0f) continue;
                AddXp(e, gain);
                total += gain;
            }
            return total;
        }

        /// <summary>Adds XP, levels up to the ascension cap, banks the rest in storedXp.</summary>
        public static void AddXp(EquipInstanceV2 e, float gain)
        {
            Normalize(e);
            int cap = LevelCapForAscension(e.ascension);
            if (e.level >= cap) { e.storedXp += gain; return; }
            e.xp += gain;
            while (e.level < cap)
            {
                float need = XpToNext(e.level);
                if (e.xp < need) break;
                e.xp -= need;
                e.level++;
            }
            if (e.level >= cap) { e.storedXp += e.xp; e.xp = 0f; }
        }

        public enum AscendResult { Ok, MaxReached, NoTable, NotAtCap, MissingItems, MissingCredits }

        /// <summary>
        /// Checks costs without side effects. Spec: insufficient materials must deduct nothing.
        /// </summary>
        public static AscendResult CanAscend(EquipInstanceV2 e, Func<string, int> itemCount, long credits, bool requireLevelCap = false)
        {
            if (e == null) return AscendResult.NoTable;
            Normalize(e);
            if (e.ascension >= MaxAscensionPhase2) return AscendResult.MaxReached;
            var step = NextStep(e);
            if (step == null) return AscendResult.NoTable;
            if (requireLevelCap && e.level < LevelCapForAscension(e.ascension)) return AscendResult.NotAtCap;
            foreach (var c in step.items)
                if ((itemCount?.Invoke(c.itemDefId) ?? 0) < c.count) return AscendResult.MissingItems;
            if (credits < step.credits) return AscendResult.MissingCredits;
            return AscendResult.Ok;
        }

        public static AscensionStep NextStep(EquipInstanceV2 e)
        {
            var def = EquipmentV2Catalog.Get(e?.itemDefId);
            var table = def == null ? null : EquipmentV2Catalog.GetTable(def.ascensionTableId);
            if (table == null) return null;
            foreach (var s in table.steps) if (s.to == e.ascension + 1) return s;
            return null;
        }

        /// <summary>
        /// Ascends one star. consume(itemId, count) and spendCredits(amount) are only called after every check passes.
        /// Releases stored XP into the new cap and unlocks the step's NPC once (account-level).
        /// newlyUnlockedNpc is set only on first unlock.
        /// </summary>
        public static AscendResult Ascend(EquipInstanceV2 e, EquipmentSaveSection save, Func<string, int> itemCount,
            ref long credits, Action<string, int> consume, out string newlyUnlockedNpc)
        {
            newlyUnlockedNpc = null;
            var r = CanAscend(e, itemCount, credits);
            if (r != AscendResult.Ok) return r;
            var step = NextStep(e);
            foreach (var c in step.items) consume?.Invoke(c.itemDefId, c.count);
            credits -= step.credits;
            e.ascension = step.to;
            float banked = e.storedXp; e.storedXp = 0f;
            if (banked > 0f) AddXp(e, banked);
            if (save != null && !string.IsNullOrEmpty(step.unlockNpcId) && !save.unlockedNpcIds.Contains(step.unlockNpcId))
            {
                save.unlockedNpcIds.Add(step.unlockNpcId);
                newlyUnlockedNpc = step.unlockNpcId;
            }
            return AscendResult.Ok;
        }

        // ---------- Blueprints ----------

        /// <summary>Crafting equipment requires its blueprint to be learned. Non-equipment outputs are never gated.</summary>
        public static bool CanCraft(string outputItemDefId, EquipmentSaveSection save)
        {
            var bp = EquipmentV2Catalog.BlueprintForItem(outputItemDefId);
            if (bp == null) return true;
            return save != null && save.learnedBlueprints.Contains(bp.blueprintId);
        }

        public static bool Learn(EquipmentSaveSection save, string blueprintId)
        {
            if (save == null || EquipmentV2Catalog.GetBlueprint(blueprintId) == null) return false;
            if (save.learnedBlueprints.Contains(blueprintId)) return false;
            save.learnedBlueprints.Add(blueprintId);
            return true;
        }

        public static int FragmentCount(EquipmentSaveSection save, string fragmentId)
        {
            if (save == null) return 0;
            foreach (var f in save.blueprintFragments) if (f.itemDefId == fragmentId) return f.count;
            return 0;
        }

        public static void AddFragments(EquipmentSaveSection save, string fragmentId, int n)
        {
            foreach (var f in save.blueprintFragments)
                if (f.itemDefId == fragmentId) { f.count += n; return; }
            save.blueprintFragments.Add(new ItemCost(fragmentId, n));
        }

        /// <summary>10 fragments → blueprint learned. Already-learned blueprints do not consume fragments.</summary>
        public static bool CombineFragments(EquipmentSaveSection save, string blueprintId)
        {
            var bp = EquipmentV2Catalog.GetBlueprint(blueprintId);
            if (bp == null || save == null || save.learnedBlueprints.Contains(blueprintId)) return false;
            if (FragmentCount(save, bp.fragmentItemId) < bp.fragmentsToCombine) return false;
            AddFragments(save, bp.fragmentItemId, -bp.fragmentsToCombine);
            save.learnedBlueprints.Add(blueprintId);
            return true;
        }

        // ---------- Drops ----------

        public struct IdleDrop { public string equipDefId; public EquipRarity rarity; public string fragmentId; }

        /// <summary>One idle combat cycle. Deterministic for a given seed (2.7).</summary>
        public static IdleDrop RollIdleCycle(int seed)
        {
            var rng = new Random(seed);
            var d = new IdleDrop();
            var defs = new List<EquipDefV2>();
            foreach (var x in EquipmentV2Catalog.All) if (x.equipSlot != EquipSlot.None && x.equipSlot != EquipSlot.Tool) defs.Add(x);
            defs.Sort((a, b) => string.CompareOrdinal(a.itemDefId, b.itemDefId));
            if (rng.NextDouble() < IdleEquipDropChance && defs.Count > 0)
            {
                d.equipDefId = defs[rng.Next(defs.Count)].itemDefId;
                d.rarity = (EquipRarity)rng.Next((int)EquipRarity.TierE, (int)EquipRarity.TierC + 1);
            }
            if (rng.NextDouble() < IdleFragmentDropChance)
            {
                var bps = new List<string>();
                foreach (var x in defs) if (!string.IsNullOrEmpty(x.blueprintId)) bps.Add(x.blueprintId);
                if (bps.Count > 0) d.fragmentId = EquipmentV2Catalog.GetBlueprint(bps[rng.Next(bps.Count)]).fragmentItemId;
            }
            return d;
        }
    }

    /// <summary>
    /// Integration point for phase 1: ProgressionService.ApplyCombat should call
    /// EquipmentXpHook.NotifyCardCombatXp(cardId, xpAfterShare) once per card per battle/idle tick.
    /// </summary>
    public static class EquipmentXpHook
    {
        public static event Action<string, float> CardCombatXp;
        public static void NotifyCardCombatXp(string cardId, float xp) => CardCombatXp?.Invoke(cardId, xp);
    }
}
