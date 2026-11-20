using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestV2ContractTests
    {
        [Test]
        public void CatalogFieldsMatchJsonContract()
        {
            AssertFields(typeof(QuestCatalogFileV2), "schemaVersion", "catalogVersion", "quests");
            AssertFields(typeof(QuestDefV2),
                "id", "displayId", "category", "chapter", "titleKey", "summaryKey", "name", "summary",
                "trigger", "goal", "priority", "autoAccept", "repeatable", "cooldownSeconds", "resetPolicy",
                "maxClaims", "rewards", "turnIn", "unlockEffects", "dialogueOnAccept", "dialogueOnClaim",
                "action", "pinTarget", "legacyIds", "p1Status", "featureGate");
            AssertFields(typeof(QuestRewardV2), "kind", "credits", "itemDefId", "quantity", "quality", "sourceLegacyId");
            AssertFields(typeof(QuestTurnIn), "itemDefId", "quantity", "minQuality");
            AssertFields(typeof(QuestEffect), "type", "id");
            AssertFields(typeof(QuestAction), "type", "regionId", "encounterId");
            AssertFields(typeof(QuestPin), "kind", "id");
            AssertFields(typeof(QuestCounter), "key", "value");
            AssertFields(typeof(QuestRecord), "id", "status", "claimCount", "unlockSeq", "cooldownUntilUtc", "counters", "grantedLegacyIds");
            AssertFields(typeof(QuestStateV2),
                "schema", "catalogVersion", "migratedFrom", "migrationHash", "nextSeq", "records",
                "legacyClaimedIds", "legacyGateIds", "flags", "stats", "playedDialogueIds",
                "completedGuideIds", "trackedIds", "unseenIds", "routeChoice", "chapterSkipped");
        }

        [Test]
        public void JsonUtilityRoundTripsFrozenFieldsAndParsers()
        {
            const string json = @"{
                ""schemaVersion"":1,
                ""catalogVersion"":""2026.11-p1"",
                ""quests"":[
                    {""id"":""m01_runaway_return"",""displayId"":""M-01"",""category"":""Main"",""chapter"":1,""titleKey"":""title"",""summaryKey"":""summary"",""name"":""Name"",""summary"":""Summary"",""trigger"":""true"",""goal"":""flag.x"",""priority"":1000,""autoAccept"":true,""repeatable"":false,""cooldownSeconds"":0,""resetPolicy"":""never"",""maxClaims"":1,""rewards"":[{""kind"":""item"",""credits"":0,""itemDefId"":""ore"",""quantity"":2,""quality"":3,""sourceLegacyId"":""old""}],""turnIn"":[{""itemDefId"":""ore"",""quantity"":4,""minQuality"":2}],""unlockEffects"":[{""type"":""legacyClaim"",""id"":""old""}],""dialogueOnAccept"":""d1"",""dialogueOnClaim"":""d2"",""action"":{""type"":""launchEncounter"",""regionId"":""r1"",""encounterId"":""e1""},""pinTarget"":{""kind"":""body"",""id"":""b1""},""legacyIds"":[""old""],""p1Status"":""P1-Adapted"",""featureGate"":""feat""},
                    {""id"":""g03_outer_iron"",""displayId"":""G-03"",""category"":""Gathering"",""chapter"":0,""titleKey"":""t"",""summaryKey"":""s"",""name"":""n"",""summary"":""sum"",""trigger"":""true"",""goal"":""qc.gather('node_outer_iron') >= 3"",""priority"":500,""autoAccept"":false,""repeatable"":true,""cooldownSeconds"":0,""resetPolicy"":""onClaim"",""maxClaims"":0,""rewards"":[],""turnIn"":[],""unlockEffects"":[],""dialogueOnAccept"":"""",""dialogueOnClaim"":"""",""action"":{""type"":"""",""regionId"":"""",""encounterId"":""""},""pinTarget"":{""kind"":""body"",""id"":""body_outer_haven""},""legacyIds"":[],""p1Status"":""P1-Ready"",""featureGate"":""""},
                    {""id"":""e19_reserved"",""displayId"":""E-19"",""category"":""Exploration"",""chapter"":0,""titleKey"":""t"",""summaryKey"":""s"",""name"":""n"",""summary"":""sum"",""trigger"":""feature.flag('poi_investigate')"",""goal"":""true"",""priority"":100,""autoAccept"":false,""repeatable"":false,""cooldownSeconds"":0,""resetPolicy"":""never"",""maxClaims"":1,""rewards"":[],""turnIn"":[],""unlockEffects"":[],""dialogueOnAccept"":"""",""dialogueOnClaim"":"""",""action"":{""type"":"""",""regionId"":"""",""encounterId"":""""},""pinTarget"":{""kind"":"""",""id"":""""},""legacyIds"":[],""p1Status"":""P2-Reserved"",""featureGate"":""poi_investigate""}
                ]
            }";
            var file = JsonUtility.FromJson<QuestCatalogFileV2>(json);
            Assert.AreEqual(1, file.schemaVersion);
            Assert.AreEqual("2026.11-p1", file.catalogVersion);
            Assert.AreEqual(3, file.quests.Count);

            var q = file.quests[0];
            Assert.AreEqual("m01_runaway_return", q.id);
            Assert.AreEqual("M-01", q.displayId);
            Assert.AreEqual("Main", q.category);
            Assert.AreEqual(QuestCategory.Main, q.Category);
            Assert.AreEqual(1, q.chapter);
            Assert.AreEqual("title", q.titleKey);
            Assert.AreEqual("true", q.trigger);
            Assert.AreEqual(1000, q.priority);
            Assert.IsTrue(q.autoAccept);
            Assert.AreEqual("never", q.resetPolicy);
            Assert.AreEqual(1, q.rewards.Count);
            Assert.AreEqual("item", q.rewards[0].kind);
            Assert.AreEqual("ore", q.rewards[0].itemDefId);
            Assert.AreEqual(2, q.rewards[0].quantity);
            Assert.AreEqual(3, q.rewards[0].quality);
            Assert.AreEqual("old", q.rewards[0].sourceLegacyId);
            Assert.AreEqual(4, q.turnIn[0].quantity);
            Assert.AreEqual(2, q.turnIn[0].minQuality);
            Assert.AreEqual("legacyClaim", q.unlockEffects[0].type);
            Assert.AreEqual("old", q.unlockEffects[0].id);
            Assert.AreEqual("d1", q.dialogueOnAccept);
            Assert.AreEqual("d2", q.dialogueOnClaim);
            Assert.AreEqual("launchEncounter", q.action.type);
            Assert.AreEqual("r1", q.action.regionId);
            Assert.AreEqual("e1", q.action.encounterId);
            Assert.AreEqual("body", q.pinTarget.kind);
            Assert.AreEqual("b1", q.pinTarget.id);
            CollectionAssert.Contains(q.legacyIds, "old");
            Assert.AreEqual("P1-Adapted", q.p1Status);
            Assert.AreEqual(QuestP1Status.Adapted, q.P1Status);
            Assert.AreEqual("feat", q.featureGate);

            Assert.AreEqual(QuestCategory.Gathering, file.quests[1].Category);
            Assert.AreEqual(QuestP1Status.Ready, file.quests[1].P1Status);
            Assert.AreEqual("onClaim", file.quests[1].resetPolicy);
            Assert.AreEqual(QuestCategory.Exploration, file.quests[2].Category);
            Assert.AreEqual(QuestP1Status.Reserved, file.quests[2].P1Status);
            Assert.AreEqual("poi_investigate", file.quests[2].featureGate);
        }

        [Test]
        public void FakeBoardCoversContractBehaviors()
        {
            var board = new FakeQuestBoard();
            int changes = 0;
            board.Changed += () => changes++;

            foreach (QuestCategory c in Enum.GetValues(typeof(QuestCategory)))
            {
                var v = board.GetCategory(c);
                Assert.IsTrue(v.Visible);
                Assert.Greater(v.Cards.Count + v.Claimed.Count, 0);
            }

            Assert.IsNotNull(board.GetMainHeadline());
            Assert.AreEqual(QuestCategory.Main, board.GetMainHeadline().Category);
            Assert.AreEqual("fake_m01", board.GetMainHeadline().Id);
            Assert.Greater(board.GetCategory(QuestCategory.Gathering).Queued, 0);
            Assert.AreEqual(2, board.GetTracked().Count);
            CollectionAssert.AreEqual(new[] { "fake_m01", "fake_g01" }, board.GetTracked().Select(c => c.Id).ToArray());
            Assert.IsTrue(board.GetTracked().All(c => c.IsTracked));

            Assert.IsTrue(board.TryAccept("fake_p01").Success);
            Assert.IsFalse(board.TryAccept("fake_p01").Success);
            Assert.IsTrue(board.TryClaim("fake_m02").Success);
            Assert.IsFalse(board.TryClaim("fake_m02").Success);

            Assert.IsTrue(board.SetTracked("fake_p01", true).Success);
            Assert.AreEqual(3, board.GetTracked().Count);
            Assert.IsFalse(board.SetTracked("fake_e01", true).Success);
            Assert.AreEqual("Already tracking 3 quests. Untrack one first.", board.SetTracked("fake_n01", true).Message);
            Assert.LessOrEqual(board.GetTracked().Count, 3);

            Assert.IsTrue(board.GetCategory(QuestCategory.Gathering).RedDot);
            board.MarkCategorySeen(QuestCategory.Gathering);
            Assert.IsTrue(board.GetCategory(QuestCategory.Gathering).RedDot, "Completable cards keep the category red-dot after seen.");

            board.MarkCategorySeen(QuestCategory.Main);
            Assert.IsFalse(board.GetCategory(QuestCategory.Main).Cards.Any(c => c.IsNew));
            Assert.IsFalse(board.GetCategory(QuestCategory.Main).RedDot, "Main has no remaining completable/unseen cards.");
            Assert.Greater(changes, 0);
        }

        private static void AssertFields(Type type, params string[] expected)
        {
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name).ToArray();
            CollectionAssert.AreEquivalent(expected, fields);
        }
    }
}
