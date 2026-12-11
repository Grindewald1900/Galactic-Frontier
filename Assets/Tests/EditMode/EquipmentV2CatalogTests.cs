using System.Collections.Generic;
using System.IO;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EquipmentV2CatalogTests
    {
        [Test]
        public void CatalogJson_MatchesCSharpCatalog()
        {
            var path = EquipmentV2CatalogJson.ProjectRelativePath;
            Assert.IsTrue(File.Exists(path), "run from project root: " + path);
            var r = EquipmentV2CatalogJson.Parse(File.ReadAllText(path));
            int n = 0; foreach (var _ in EquipmentV2Catalog.All) n++;
            Assert.AreEqual(n, r.items.Count);
            foreach (var j in r.items)
            {
                var c = EquipmentV2Catalog.Get(j.itemDefId);
                Assert.IsNotNull(c, j.itemDefId);
                Assert.AreEqual(c.equipSlot, j.equipSlot, j.itemDefId);
                Assert.AreEqual(c.weaponClass, j.weaponClass, j.itemDefId);
                Assert.AreEqual(c.blueprintId, j.blueprintId, j.itemDefId);
                Assert.AreEqual(c.ascensionTableId, j.ascensionTableId, j.itemDefId);
                Assert.AreEqual(c.rarityMin, j.rarityMin, j.itemDefId);
                Assert.AreEqual(c.rarityMax, j.rarityMax, j.itemDefId);
                CollectionAssert.AreEqual(c.archetypeAffinity, j.archetypeAffinity, j.itemDefId);
                Assert.AreEqual(c.baseStats.attack, j.baseStats.attack, 1e-5, j.itemDefId);
                Assert.AreEqual(c.baseStats.defense, j.baseStats.defense, 1e-5, j.itemDefId);
                Assert.AreEqual(c.baseStats.hp, j.baseStats.hp, 1e-5, j.itemDefId);
                Assert.AreEqual(c.baseStats.accuracy, j.baseStats.accuracy, 1e-5, j.itemDefId);
                Assert.AreEqual(c.baseStats.dodge, j.baseStats.dodge, 1e-5, j.itemDefId);
                Assert.AreEqual(c.baseStats.critical, j.baseStats.critical, 1e-5, j.itemDefId);
                Assert.AreEqual(c.baseStats.gatherCycleCut, j.baseStats.gatherCycleCut, 1e-5, j.itemDefId);
            }
            foreach (var jt in r.tables)
            {
                var ct = EquipmentV2Catalog.GetTable(jt.ascensionTableId);
                Assert.IsNotNull(ct, jt.ascensionTableId);
                Assert.AreEqual(ct.steps.Count, jt.steps.Count);
                for (int i = 0; i < ct.steps.Count; i++)
                {
                    Assert.AreEqual(ct.steps[i].to, jt.steps[i].to);
                    Assert.AreEqual(ct.steps[i].levelCap, jt.steps[i].levelCap);
                    Assert.AreEqual(ct.steps[i].credits, jt.steps[i].credits);
                    Assert.AreEqual(ct.steps[i].unlockNpcId, jt.steps[i].unlockNpcId);
                    Assert.AreEqual(ct.steps[i].items.Count, jt.steps[i].items.Count);
                    for (int k = 0; k < ct.steps[i].items.Count; k++)
                    {
                        Assert.AreEqual(ct.steps[i].items[k].itemDefId, jt.steps[i].items[k].itemDefId);
                        Assert.AreEqual(ct.steps[i].items[k].count, jt.steps[i].items[k].count);
                    }
                }
            }
        }

        [Test]
        public void MiniJson_ParsesEscapesAndNumbers()
        {
            var o = (Dictionary<string, object>)MiniJson.Parse("{\"a\":[1,-2.5e1,true,null],\"b\":\"x\\u00e9\\\"\"}");
            var a = (List<object>)o["a"];
            Assert.AreEqual(1.0, (double)a[0]);
            Assert.AreEqual(-25.0, (double)a[1]);
            Assert.AreEqual(true, a[2]);
            Assert.IsNull(a[3]);
            Assert.AreEqual("x\u00e9\"", o["b"]);
        }

        [Test]
        public void AscensionMaterials_AllDefined()
        {
            foreach (var id in new[] { "asc_rifle", "asc_blade", "asc_gear" })
                foreach (var s in EquipmentV2Catalog.GetTable(id).steps)
                    foreach (var c in s.items)
                        Assert.IsTrue(EquipmentV2ItemDefs.Exists(c.itemDefId), id + " needs " + c.itemDefId);
        }

        [Test]
        public void BlueprintFragments_AllDefined()
        {
            foreach (var d in EquipmentV2Catalog.All)
            {
                var bp = EquipmentV2Catalog.GetBlueprint(d.blueprintId);
                if (bp == null) continue;
                Assert.IsNotNull(EquipmentV2ItemDefs.Get(bp.fragmentItemId), bp.fragmentItemId);
                Assert.IsTrue(bp.fragmentItemId.StartsWith("bpf_"), bp.fragmentItemId);
            }
        }

        [Test]
        public void AscensionCosts_DifferPerFamily_AndRiflesMatchSpec()
        {
            var rifle = EquipmentV2Catalog.GetTable("asc_rifle").steps;
            Assert.AreEqual(300, rifle[0].credits);
            Assert.AreEqual(1200, rifle[1].credits);
            Assert.AreEqual("int_reactor_coil", rifle[0].items[0].itemDefId);
            Assert.AreEqual("int_cobalt_cell", rifle[1].items[0].itemDefId);
            var blade = EquipmentV2Catalog.GetTable("asc_blade").steps;
            var gear = EquipmentV2Catalog.GetTable("asc_gear").steps;
            Assert.IsFalse(rifle[0].items[1].itemDefId == blade[0].items[1].itemDefId);
            Assert.Less(gear[0].credits, rifle[0].credits);
            Assert.Less(gear[1].credits, rifle[1].credits);
            foreach (var t in new[] { blade, gear })
            {
                Assert.AreEqual(EquipmentV2Catalog.NpcRivet, t[0].unlockNpcId);
                Assert.AreEqual(EquipmentV2Catalog.NpcCobaltClaw, t[1].unlockNpcId);
                Assert.AreEqual(20, t[0].levelCap);
                Assert.AreEqual(35, t[1].levelCap);
            }
        }

        [Test]
        public void EliteDrops_AreBToA_AndDeterministic()
        {
            int eq = 0;
            for (int s = 0; s < 10000; s++)
            {
                var a = EquipmentV2DropRules.RollElite(s);
                var b = EquipmentV2DropRules.RollElite(s);
                Assert.AreEqual(a.equipDefId, b.equipDefId);
                Assert.AreEqual(a.fragmentId, b.fragmentId);
                if (a.equipDefId == null) continue;
                eq++;
                Assert.IsTrue(a.rarity == EquipRarity.TierB || a.rarity == EquipRarity.TierA);
            }
            Assert.GreaterOrEqual(eq, 800); Assert.LessOrEqual(eq, 1200);
        }

        [Test]
        public void BossFirstClear_GuaranteesA_OncePerBoss()
        {
            var save = new EquipmentSaveSection();
            var first = EquipmentV2DropRules.RollBoss("boss_ch1", 7, save);
            Assert.IsNotNull(first.equipDefId);
            Assert.AreEqual(EquipRarity.TierA, first.rarity);
            Assert.IsTrue(save.clearedBossIds.Contains("boss_ch1"));
            int s = 0, drops = 0;
            for (int i = 0; i < 5000; i++)
            {
                var d = EquipmentV2DropRules.RollBoss("boss_ch1", i, save);
                if (d.equipDefId == null) continue;
                drops++;
                Assert.IsTrue(d.rarity == EquipRarity.TierA || d.rarity == EquipRarity.TierS);
                if (d.rarity == EquipRarity.TierS) s++;
            }
            Assert.AreEqual(1, save.clearedBossIds.Count);
            Assert.Greater(s, 0);
            Assert.Less(drops, 5000);
            Assert.AreEqual(EquipRarity.TierA, EquipmentV2DropRules.RollBoss("boss_ch2", 7, save).rarity);
        }
    }
}
