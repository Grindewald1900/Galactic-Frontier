using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EquipmentV2Tests
    {
        private static EquipInstanceV2 Inst(string id, string card = "c1") =>
            EquipmentV2Rules.Normalize(new EquipInstanceV2 { instanceId = "i_" + id, itemDefId = id, equippedToCardId = card, durability = 100 });

        [Test]
        public void EquipInstance_LegacyDefaults()
        {
            var e = EquipmentV2Rules.FromLegacy(new InventoryStack { itemDefId = "eq_pulse_rifle", itemInstanceId = "x", quality = 0, durability = 50 });
            Assert.AreEqual(EquipRarity.TierE, e.rarity);
            Assert.AreEqual(1, e.level);
            Assert.AreEqual(0, e.ascension);
            Assert.AreEqual(EconomyConstants.DefaultQuality, e.quality);
        }

        [Test]
        public void EquipRarity_UsesCharacterTierOrdinals()
        {
            Assert.AreEqual(1, (int)EquipRarity.TierE);
            Assert.AreEqual(7, (int)EquipRarity.TierSS);
            Assert.AreEqual("TierSS", EquipRarity.TierSS.ToString());
        }

        [Test]
        public void EquipStats_LegacyGearParity()
        {
            foreach (var id in new[] { "eq_pulse_rifle", "eq_plasma_blade", "eq_composite_armor", "eq_shield_vest", "eq_scope", "eq_synth_cloak" })
            {
                var e = Inst(id);
                var s = EquipmentV2Rules.Stats(e);
                var old = EquipmentCombatRules.QualityScale(e.quality);
                var b = EquipmentV2Catalog.Get(id).baseStats;
                Assert.AreEqual(b.attack * old, s.attack, 1e-4, id);
                Assert.AreEqual(b.defense * old, s.defense, 1e-4, id);
                Assert.AreEqual(b.accuracy * old, s.accuracy, 1e-4, id);
                Assert.AreEqual(b.dodge * old, s.dodge, 1e-4, id);
            }
            Assert.AreEqual(4f * 0.95f, EquipmentV2Rules.Stats(Inst("eq_pulse_rifle")).attack, 1e-4);
        }

        [Test]
        public void EquipStats_FormulaBoundaries()
        {
            var e = Inst("eq_rail_rifle");
            e.rarity = EquipRarity.TierA; e.quality = 3; e.level = 50; e.ascension = 3;
            float atk = EquipmentV2Rules.Stats(e, "Assassin").attack;
            Assert.AreEqual(6f * 1.75f * 1.05f * 3.45f * 1.36f * 1.10f, atk, 0.05f); // spec example ≈ 57
            Assert.Greater(atk, EquipmentV2Rules.Stats(e, "Magician").attack);
            e.rarity = EquipRarity.TierSS; e.quality = 5;
            Assert.AreEqual(6f * 2.40f * 1.25f * 3.45f * 1.36f * 1.10f, EquipmentV2Rules.Stats(e, "Assassin").attack, 0.05f);
            Assert.AreEqual(0f, EquipmentV2Rules.Stats(new EquipInstanceV2 { itemDefId = "nope" }).attack);
        }

        [Test]
        public void EquipXp_WeaponFull_ArmorAccessory60()
        {
            var items = new List<EquipInstanceV2> { Inst("eq_pulse_rifle"), Inst("eq_shield_vest"), Inst("eq_scope"), Inst("eq_gather_drill"), Inst("eq_plasma_blade", "other") };
            EquipmentV2Rules.GrantCombatXp("c1", 10f, items);
            Assert.AreEqual(10f, items[0].xp, 1e-4);
            Assert.AreEqual(6f, items[1].xp, 1e-4);
            Assert.AreEqual(6f, items[2].xp, 1e-4);
            Assert.AreEqual(0f, items[3].xp, 1e-4);
            Assert.AreEqual(0f, items[4].xp, 1e-4);
        }

        [Test]
        public void EquipXp_StoredAtCap()
        {
            var e = Inst("eq_pulse_rifle");
            EquipmentV2Rules.AddXp(e, 1e9f);
            Assert.AreEqual(10, e.level);
            Assert.Greater(e.storedXp, 0f);
            Assert.AreEqual(0f, e.xp);
        }

        [Test]
        public void Blueprint_RequiredForCraft()
        {
            var save = new EquipmentSaveSection();
            Assert.IsFalse(EquipmentV2Rules.CanCraft("eq_rail_rifle", save));
            Assert.IsTrue(EquipmentV2Rules.CanCraft("mat_alloy_plate", save));
            Assert.IsTrue(EquipmentV2Rules.Learn(save, "bp_rail_rifle"));
            Assert.IsTrue(EquipmentV2Rules.CanCraft("eq_rail_rifle", save));
            Assert.IsFalse(EquipmentV2Rules.Learn(save, "bp_rail_rifle"));
        }

        [Test]
        public void Blueprint_FragmentCombine()
        {
            var save = new EquipmentSaveSection();
            var bp = EquipmentV2Catalog.GetBlueprint("bp_rail_rifle");
            EquipmentV2Rules.AddFragments(save, bp.fragmentItemId, 9);
            Assert.IsFalse(EquipmentV2Rules.CombineFragments(save, "bp_rail_rifle"));
            EquipmentV2Rules.AddFragments(save, bp.fragmentItemId, 2);
            Assert.IsTrue(EquipmentV2Rules.CombineFragments(save, "bp_rail_rifle"));
            Assert.AreEqual(1, EquipmentV2Rules.FragmentCount(save, bp.fragmentItemId));
            Assert.IsTrue(EquipmentV2Rules.CanCraft("eq_rail_rifle", save));
        }

        [Test]
        public void Blueprint_SourcesCoverDropQuestNpc()
        {
            var kinds = new HashSet<EquipSourceKind>();
            foreach (var s in EquipmentV2Catalog.Sources) kinds.Add(s.kind);
            Assert.IsTrue(kinds.Contains(EquipSourceKind.Drop) && kinds.Contains(EquipSourceKind.Quest) && kinds.Contains(EquipSourceKind.NpcShop) && kinds.Contains(EquipSourceKind.Craft));
        }

        [Test]
        public void Ascend_ConsumesAndRaisesCap()
        {
            var inv = new Dictionary<string, int> { ["int_reactor_coil"] = 2, ["mat_alloy_plate"] = 4 };
            var save = new EquipmentSaveSection();
            var e = Inst("eq_pulse_rifle");
            EquipmentV2Rules.AddXp(e, 1e9f);
            long credits = 1000;
            var r = EquipmentV2Rules.Ascend(e, save, id => inv.TryGetValue(id, out var n) ? n : 0, ref credits, (id, n) => inv[id] -= n, out _);
            Assert.AreEqual(EquipmentV2Rules.AscendResult.MissingItems, r);
            Assert.AreEqual(1000, credits);
            Assert.AreEqual(2, inv["int_reactor_coil"]);
            inv["mat_alloy_plate"] = 5;
            r = EquipmentV2Rules.Ascend(e, save, id => inv.TryGetValue(id, out var n) ? n : 0, ref credits, (id, n) => inv[id] -= n, out _);
            Assert.AreEqual(EquipmentV2Rules.AscendResult.Ok, r);
            Assert.AreEqual(700, credits);
            Assert.AreEqual(0, inv["int_reactor_coil"]);
            Assert.AreEqual(1, e.ascension);
            Assert.AreEqual(20, e.level); // stored XP released into new cap
        }

        [Test]
        public void Ascend_UnlocksNpcOnce()
        {
            var save = new EquipmentSaveSection();
            long credits = 100000;
            System.Func<string, int> plenty = _ => 99;
            var a = Inst("eq_pulse_rifle");
            var b = Inst("eq_plasma_blade");
            EquipmentV2Rules.Ascend(a, save, plenty, ref credits, null, out var n1);
            EquipmentV2Rules.Ascend(b, save, plenty, ref credits, null, out var n2);
            Assert.AreEqual(EquipmentV2Catalog.NpcRivet, n1);
            Assert.IsNull(n2);
            EquipmentV2Rules.Ascend(a, save, plenty, ref credits, null, out var n3);
            Assert.AreEqual(EquipmentV2Catalog.NpcCobaltClaw, n3);
            Assert.AreEqual(EquipmentV2Rules.AscendResult.MaxReached, EquipmentV2Rules.Ascend(a, save, plenty, ref credits, null, out _));
            Assert.AreEqual(2, save.unlockedNpcIds.Count);
        }

        [Test]
        public void Drop_DeterministicBySeed()
        {
            int equip = 0, frag = 0;
            for (int s = 0; s < 20000; s++)
            {
                var a = EquipmentV2Rules.RollIdleCycle(s);
                var b = EquipmentV2Rules.RollIdleCycle(s);
                Assert.AreEqual(a.equipDefId, b.equipDefId);
                Assert.AreEqual(a.fragmentId, b.fragmentId);
                if (a.equipDefId != null) { equip++; Assert.LessOrEqual((int)a.rarity, (int)EquipRarity.TierC); }
                if (a.fragmentId != null) frag++;
            }
            Assert.GreaterOrEqual(equip, 200); Assert.LessOrEqual(equip, 420);
            Assert.GreaterOrEqual(frag, 800); Assert.LessOrEqual(frag, 1200);
        }
    }
}
