using System.Linq;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestCatalogV2ValidatorTests
    {
        [Test]
        public void RealCatalog_PassesAllSixRules()
        {
            var file = QuestCatalogTestUtil.LoadCatalog();
            var ids = QuestCatalogTestUtil.DefaultIds(file);
            var report = QuestCatalogValidatorV2.Validate(file, ids);
            Assert.AreEqual(75, file.quests.Count);
            Assert.AreEqual(1, file.schemaVersion);
            Assert.AreEqual("2026.11-p1", file.catalogVersion);
            Assert.AreEqual(0, report.ErrorCount, report.ToMarkdown());
            Assert.IsFalse(report.Issues.Exists(i => i.Message.Contains("region.beacon")));
            Assert.AreEqual(63, QuestCatalogValidatorV2.CollectLegacyQuestIds().Count);
            Assert.IsFalse(QuestCatalogValidatorV2.CollectLegacyQuestIds().Contains("body_outer_haven"));
            foreach (var id in new[] { "g02_let_machines_work", "p02_hull_leak", "p06_line_online", "p07_line_tier", "p09_module_push", "p10_sortie_rations", "g16_rare_stockpile" })
                Assert.IsTrue(report.OnMainSpine.Contains(id), id);
            var n08 = file.quests.Find(q => q.id == "n08_asra_weld_mesh");
            Assert.AreEqual("qc.craft('mat_alloy_plate') >= 4 && item.count('mat_alloy_plate') >= 4", n08.goal);
            Assert.IsTrue(n08.trigger.Contains("quest.claimed('p04_stamp_alloy')"));
        }

        [Test]
        public void DuplicateId_IsError()
        {
            var file = Clone();
            file.quests[1].id = file.quests[0].id;
            var report = QuestCatalogValidatorV2.Validate(file, QuestCatalogTestUtil.DefaultIds(file));
            Assert.IsTrue(report.Issues.Any(i => i.Message.Contains("Duplicate")));
        }

        [Test]
        public void BadExpression_IsError()
        {
            var file = Clone();
            file.quests[0].goal = "this is not a cond";
            var report = QuestCatalogValidatorV2.Validate(file);
            Assert.IsTrue(report.ErrorCount > 0);
        }

        [Test]
        public void ClaimCycle_IsError()
        {
            var file = Clone();
            var a = file.quests.Find(q => q.id == "m01_runaway_return");
            var b = file.quests.Find(q => q.id == "m02_personnel_beacon");
            a.trigger = "quest.claimed('m02_personnel_beacon')";
            b.trigger = "quest.claimed('m01_runaway_return')";
            var report = QuestCatalogValidatorV2.Validate(file);
            Assert.IsTrue(report.Issues.Any(i => i.Message.Contains("cycle")), report.ToMarkdown());
        }

        [Test]
        public void MissingLegacyCoverage_IsError()
        {
            var file = Clone();
            foreach (var q in file.quests)
            {
                q.legacyIds.Clear();
                if (q.unlockEffects != null) q.unlockEffects.Clear();
            }
            var report = QuestCatalogValidatorV2.Validate(file);
            Assert.IsTrue(report.Issues.Any(i => i.Message.Contains("not covered")), report.ToMarkdown());
        }

        [Test]
        public void ReservedWithoutFeatureGate_IsError()
        {
            var file = Clone();
            var reserved = file.quests.Find(q => q.P1Status == QuestP1Status.Reserved);
            Assert.IsNotNull(reserved);
            reserved.featureGate = "";
            var report = QuestCatalogValidatorV2.Validate(file);
            Assert.IsTrue(report.Issues.Any(i => i.QuestId == reserved.id && i.Message.Contains("featureGate")));
        }

        [Test]
        public void LaunchEncounter_MissingIds_IsError_MissingBeacon_IsOk()
        {
            var file = Clone();
            var q = file.quests.Find(x => x.action != null && x.action.type == "launchEncounter");
            Assert.IsNotNull(q);
            q.trigger = "true";
            var ok = QuestCatalogValidatorV2.Validate(file);
            Assert.IsFalse(ok.Issues.Exists(i => i.QuestId == q.id && i.Message.Contains("region.beacon")), ok.ToMarkdown());
            q.action.encounterId = "";
            q.action.regionId = "";
            var report = QuestCatalogValidatorV2.Validate(file);
            Assert.IsTrue(report.Issues.Any(i => i.QuestId == q.id && i.Message.Contains("encounterId")), report.ToMarkdown());
            Assert.IsTrue(report.Issues.Any(i => i.QuestId == q.id && i.Message.Contains("regionId")), report.ToMarkdown());
        }

        [Test]
        public void GoalVolatile_ForN08()
        {
            var file = QuestCatalogTestUtil.LoadCatalog();
            var n08 = file.quests.Find(q => q.id == "n08_asra_weld_mesh");
            Assert.IsTrue(QuestCatalogValidatorV2.IsGoalVolatile(n08));
        }

        private static QuestCatalogFileV2 Clone()
        {
            var original = QuestCatalogTestUtil.LoadCatalog();
            return JsonUtility.FromJson<QuestCatalogFileV2>(JsonUtility.ToJson(original));
        }
    }
}
