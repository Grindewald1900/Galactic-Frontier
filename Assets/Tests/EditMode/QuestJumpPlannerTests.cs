using System.Collections.Generic;
using System.IO;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Cond;
using Assets.Resources.Scripts.Unlock.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>gf jump_quest v2 planning, and the Explore (Battle) unlock it must satisfy.</summary>
    public class QuestJumpPlannerTests
    {
        private const string StaticSweep = "m13_static_sweep";

        private static FeatureUnlockDef ExploreDef()
        {
            var path = Path.Combine(Path.GetDirectoryName(QuestCatalogTestUtil.FindQuestsPath()), "FeatureUnlockCatalog.json");
            var file = JsonUtility.FromJson<FeatureUnlockCatalogFile>(File.ReadAllText(path));
            foreach (var def in file.features)
                if (def != null && def.navScreen == "Battle") return def;
            Assert.Fail("FeatureUnlockCatalog.json has no Battle row.");
            return null;
        }

        private static bool ExploreUnlocked(QuestStateV2 state, QuestCatalogFileV2 catalog)
        {
            var ctx = new FeatureUnlockContext { ChainCompleted = LegacyQuestBridge.IsOnboardingChainComplete(state) };
            ctx.ClaimedStepIds.AddRange(LegacyQuestBridge.FeatureUnlockClaimedIds(state, catalog));
            return FeatureUnlockRules.IsConditionMet(ExploreDef(), ctx);
        }

        private static CondEvalContext Context(QuestStateV2 state, FakeQuestWorld world) =>
            new CondEvalContext { World = world, State = state };

        private static QuestCardView FindCard(QuestCategoryView view, string id)
        {
            if (view?.Cards == null) return null;
            foreach (var card in view.Cards)
                if (card != null && card.Id == id) return card;
            return null;
        }

        [Test]
        public void Resolve_AcceptsV2IdDisplayIdAndLegacyId()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            Assert.AreEqual(StaticSweep, QuestJumpPlanner.Resolve(cat, StaticSweep).id);
            Assert.AreEqual(StaticSweep, QuestJumpPlanner.Resolve(cat, "m-13").id);
            Assert.AreEqual(StaticSweep, QuestJumpPlanner.FindByLegacyId(cat, QuestIds.ChStaticClear).id);
            Assert.IsNull(QuestJumpPlanner.Resolve(cat, "no_such_quest"));
        }

        [Test]
        public void Plan_StaticSweep_ClaimsWholeTriggerChainInDependencyOrder()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var plan = QuestJumpPlanner.Plan(cat, StaticSweep);

            Assert.IsNotNull(plan);
            Assert.IsFalse(plan.ClaimIds.Contains(StaticSweep), "target itself must not be claimed");
            foreach (var id in new[] { "p07_line_tier", "p06_line_online", "m12_pressure_beacon", "m09_open_the_lock",
                         "p02_hull_leak", "g02_let_machines_work", "m03_patchwork_fleet", "m01_runaway_return" })
                Assert.IsTrue(plan.ClaimIds.Contains(id), "missing predecessor " + id);
            Assert.Less(plan.ClaimIds.IndexOf("m01_runaway_return"), plan.ClaimIds.IndexOf("m02_personnel_beacon"));
            Assert.Less(plan.ClaimIds.IndexOf("p06_line_online"), plan.ClaimIds.IndexOf("p07_line_tier"));
            Assert.IsTrue(plan.LegacyClaimIds.Contains(QuestIds.ObFormation));
            Assert.IsTrue(plan.LegacyClaimIds.Contains(QuestIds.ChLineTier));
            Assert.IsTrue(plan.FlagNames.Contains("midLineTierUpgraded"));
            Assert.IsFalse(plan.FlagNames.Contains("midStaticCleared"), "target goal flag must stay unset");
            Assert.AreEqual(5, plan.Chapter);
            Assert.AreEqual(0, plan.UnresolvedTriggerTerms.Count);
        }

        [Test]
        public void ApplyPlan_FreshState_StaticSweepShowsOnMainBoardAndCanLaunch()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var state = new QuestStateV2();
            var world = new FakeQuestWorld();
            QuestBoardRules.Refresh(cat, state, Context(state, world));
            Assert.IsNull(FindCard(QuestBoardRules.GetCategory(cat, state, Context(state, world), QuestCategory.Main), StaticSweep));

            QuestJumpPlanner.Apply(cat, state, QuestJumpPlanner.Plan(cat, StaticSweep));
            QuestBoardRules.Refresh(cat, state, Context(state, world));

            var card = FindCard(QuestBoardRules.GetCategory(cat, state, Context(state, world), QuestCategory.Main), StaticSweep);
            Assert.IsNotNull(card, "m13_static_sweep not on the Main board after the jump plan");
            Assert.IsTrue(card.Lifecycle == QuestLifecycle.Available || card.Lifecycle == QuestLifecycle.Active,
                "unexpected lifecycle " + card.Lifecycle);
            Assert.IsTrue(card.CanAccept);
            Assert.AreEqual("launchEncounter", card.Action.type);
            Assert.AreEqual("enc_mid_static", card.Action.encounterId);
            Assert.IsTrue(QuestBoardRules.TryAccept(cat, state, StaticSweep).Success);
            Assert.AreEqual((int)QuestLifecycle.Claimed, QuestBoardRules.FindRecord(state, "p07_line_tier").status);
            Assert.IsTrue(ExploreUnlocked(state, cat), "Explore must be open after jumping to M-13");
        }

        [Test]
        public void ApplyPlan_TriggerWithWorldTerms_StillOpensTarget()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var plan = QuestJumpPlanner.Plan(cat, "m09_open_the_lock");
            Assert.Greater(plan.UnresolvedTriggerTerms.Count, 0);

            var state = new QuestStateV2();
            var world = new FakeQuestWorld();
            QuestJumpPlanner.Apply(cat, state, plan);
            QuestBoardRules.Refresh(cat, state, Context(state, world));
            Assert.IsNotNull(FindCard(QuestBoardRules.GetCategory(cat, state, Context(state, world), QuestCategory.Main), "m09_open_the_lock"));
        }

        [Test]
        public void Plan_FeatureTrigger_UsesFeatureRequiredStep()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var plan = QuestJumpPlanner.Plan(cat, "p01_first_craft", f => f == "feat_crafting" ? QuestIds.ObGather : "");
            Assert.IsTrue(plan.LegacyGateIds.Contains(QuestIds.ObGather));
            Assert.AreEqual(0, plan.UnresolvedTriggerTerms.Count);
        }

        [Test]
        public void NormalPlay_ClaimingV2FormationQuest_UnlocksExplore()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var state = new QuestStateV2();
            var world = new FakeQuestWorld { DeckHasMember = true };
            QuestBoardRules.Refresh(cat, state, Context(state, world));
            Assert.IsFalse(ExploreUnlocked(state, cat), "Explore open before any claim");

            state.flags.prologueWon = true;
            state.flags.formationReady = true;
            QuestBoardRules.Refresh(cat, state, Context(state, world));
            Assert.AreEqual((int)QuestLifecycle.Completable, QuestBoardRules.FindRecord(state, "m01_runaway_return").status);
            Assert.IsTrue(QuestBoardRules.TryClaim(cat, state, Context(state, world), "m01_runaway_return").Success);

            Assert.IsTrue(ExploreUnlocked(state, cat), "claiming the v2 formation quest must open Explore");
        }

        [Test]
        public void V1JumpClaims_OnlyInV1State_LeaveExploreLocked_UntilMirrored()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var v1Claimed = new HashSet<string> { QuestIds.ChPrologue, QuestIds.ChRecruitCole, QuestIds.ChFormation };
            var state = new QuestStateV2();
            Assert.IsFalse(ExploreUnlocked(state, cat), "v2 state never sees v1-only claims");

            var mirrored = QuestJumpPlanner.MirrorLegacyClaims(cat, state, v1Claimed);

            Assert.IsTrue(ExploreUnlocked(state, cat), "mirrored v1 jump claims must open Explore");
            Assert.IsTrue(mirrored.Contains("m01_runaway_return"));
            Assert.IsTrue(mirrored.Contains("m03_patchwork_fleet"));
            Assert.IsFalse(mirrored.Contains("m04_outer_cleanup"));
        }
    }
}
