using System.Collections.Generic;
using System.Linq;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Cond;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestBoardRulesTests
    {
        private static QuestDefV2 Def(string id, QuestCategory cat, string trigger, string goal, int priority, bool auto = false, bool repeat = false, string status = "P1-Ready")
        {
            return new QuestDefV2
            {
                id = id, displayId = id.ToUpperInvariant(), category = cat.ToString(), name = id, summary = id,
                trigger = trigger, goal = goal, priority = priority, autoAccept = auto, repeatable = repeat,
                resetPolicy = repeat ? "onClaim" : "never", maxClaims = repeat ? 0 : 1, p1Status = status,
                featureGate = status == "P2-Reserved" ? "poi_investigate" : ""
            };
        }

        private static QuestCatalogFileV2 Cat(params QuestDefV2[] quests) =>
            new QuestCatalogFileV2 { schemaVersion = 1, catalogVersion = "test", quests = new List<QuestDefV2>(quests) };

        private static (QuestStateV2 state, CondEvalContext ctx, FakeQuestWorld world) Boot(QuestCatalogFileV2 file, long now = 0)
        {
            var state = new QuestStateV2();
            var world = new FakeQuestWorld();
            var ctx = new CondEvalContext { World = world, State = state };
            QuestBoardRules.Refresh(file, state, ctx, now);
            return (state, ctx, world);
        }

        [Test]
        public void HiddenBecomesAvailable_WhenTriggerTrue_AndDoesNotFallBack()
        {
            var file = Cat(Def("m01_test_one", QuestCategory.Main, "flag.prologueWon", "true", 100));
            var (state, ctx, _) = Boot(file);
            Assert.AreEqual((int)QuestLifecycle.Hidden, QuestBoardRules.FindRecord(state, "m01_test_one").status);
            ctx.State.flags.prologueWon = true;
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.AreEqual((int)QuestLifecycle.Available, QuestBoardRules.FindRecord(state, "m01_test_one").status);
            int seq = QuestBoardRules.FindRecord(state, "m01_test_one").unlockSeq;
            ctx.State.flags.prologueWon = false;
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.AreEqual((int)QuestLifecycle.Available, QuestBoardRules.FindRecord(state, "m01_test_one").status);
            Assert.AreEqual(seq, QuestBoardRules.FindRecord(state, "m01_test_one").unlockSeq);
        }

        [Test]
        public void AutoAccept_MovesToActive()
        {
            var file = Cat(Def("p01_auto", QuestCategory.Production, "true", "false", 80, auto: true));
            var (state, _, _) = Boot(file);
            Assert.AreEqual((int)QuestLifecycle.Active, QuestBoardRules.FindRecord(state, "p01_auto").status);
        }

        [Test]
        public void GoalTrue_MovesActiveToCompletable()
        {
            var file = Cat(Def("g01_x", QuestCategory.Gathering, "true", "flag.craftedOnce", 50, auto: true));
            var (state, ctx, _) = Boot(file);
            Assert.AreEqual((int)QuestLifecycle.Active, QuestBoardRules.FindRecord(state, "g01_x").status);
            state.flags.craftedOnce = true;
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.AreEqual((int)QuestLifecycle.Completable, QuestBoardRules.FindRecord(state, "g01_x").status);
        }

        [Test]
        public void GoalVolatile_CanFallBackFromCompletable()
        {
            var def = Def("n08x", QuestCategory.Npc, "true", "item.count('mat_alloy_plate') >= 4", 10, auto: true);
            var file = Cat(def);
            var (state, ctx, world) = Boot(file);
            world.Items["mat_alloy_plate"] = 4;
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.AreEqual((int)QuestLifecycle.Completable, QuestBoardRules.FindRecord(state, "n08x").status);
            world.Items["mat_alloy_plate"] = 1;
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.AreEqual((int)QuestLifecycle.Active, QuestBoardRules.FindRecord(state, "n08x").status);
        }

        [Test]
        public void TryAcceptAndTryClaim_NonRepeatable()
        {
            var file = Cat(Def("e01x", QuestCategory.Exploration, "true", "true", 10));
            var (state, ctx, _) = Boot(file);
            Assert.IsTrue(QuestBoardRules.TryAccept(file, state, "e01x").Success);
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.AreEqual((int)QuestLifecycle.Completable, QuestBoardRules.FindRecord(state, "e01x").status);
            Assert.IsTrue(QuestBoardRules.TryClaim(file, state, ctx, "e01x").Success);
            Assert.AreEqual((int)QuestLifecycle.Claimed, QuestBoardRules.FindRecord(state, "e01x").status);
            Assert.IsFalse(QuestBoardRules.TryClaim(file, state, ctx, "e01x").Success);
        }

        [Test]
        public void Repeatable_OnClaimResetsAndRespectsCooldown()
        {
            var def = Def("g03x", QuestCategory.Gathering, "true", "true", 10, repeat: true);
            def.cooldownSeconds = 10;
            var file = Cat(def);
            var (state, ctx, _) = Boot(file);
            Assert.IsTrue(QuestBoardRules.TryAccept(file, state, "g03x").Success);
            QuestBoardRules.Refresh(file, state, ctx);
            var rec = QuestBoardRules.FindRecord(state, "g03x");
            rec.counters.Add(new QuestCounter { key = "gather:*", value = 3 });
            Assert.IsTrue(QuestBoardRules.TryClaim(file, state, ctx, "g03x", nowUtc: 5).Success);
            Assert.AreEqual((int)QuestLifecycle.Hidden, rec.status);
            Assert.AreEqual(0, rec.counters.Count);
            Assert.AreEqual(1, rec.claimCount);
            QuestBoardRules.Refresh(file, state, ctx, nowUtc: 10);
            Assert.AreEqual((int)QuestLifecycle.Hidden, rec.status);
            QuestBoardRules.Refresh(file, state, ctx, nowUtc: 15);
            Assert.AreEqual((int)QuestLifecycle.Available, rec.status);
        }

        [Test]
        public void P2Reserved_ExcludedFromPool()
        {
            var file = Cat(Def("e19x", QuestCategory.Exploration, "true", "true", 10, status: "P2-Reserved"));
            var (state, _, _) = Boot(file);
            var rec = QuestBoardRules.FindRecord(state, "e19x");
            Assert.IsTrue(rec == null || rec.status == (int)QuestLifecycle.Hidden);
            var view = QuestBoardRules.GetCategory(file, state, new CondEvalContext { State = state }, QuestCategory.Exploration);
            Assert.AreEqual(0, view.Cards.Count);
        }

        [Test]
        public void Queue_SortsAndCapsAtThree()
        {
            var quests = new List<QuestDefV2>();
            for (int i = 0; i < 5; i++)
                quests.Add(Def("g0" + i + "_q", QuestCategory.Gathering, "true", "false", 100 - i));
            var file = Cat(quests.ToArray());
            var (state, ctx, _) = Boot(file);
            var view = QuestBoardRules.GetCategory(file, state, ctx, QuestCategory.Gathering);
            Assert.AreEqual(3, view.Cards.Count);
            Assert.AreEqual(2, view.Queued);
            Assert.AreEqual("g00_q", view.Cards[0].Id);
            Assert.AreEqual("g02_q", view.Cards[2].Id);
        }

        [Test]
        public void OnMainSpine_BypassesQueueCap()
        {
            var quests = new List<QuestDefV2>();
            for (int i = 0; i < 3; i++)
                quests.Add(Def("p1" + i + "_q", QuestCategory.Production, "true", "false", 80 - i));
            quests.Add(Def("p02_hull_leak", QuestCategory.Production, "true", "false", 1));
            quests.Add(Def("m07_pick_a_spur", QuestCategory.Main, "quest.claimed('p02_hull_leak')", "false", 900));
            var file = Cat(quests.ToArray());
            var (state, ctx, _) = Boot(file);
            var prod = QuestBoardRules.GetCategory(file, state, ctx, QuestCategory.Production);
            Assert.AreEqual(4, prod.Cards.Count, "spine Available is visible in addition to the 3-slot queue");
            Assert.AreEqual(0, prod.Queued);
            Assert.IsTrue(prod.Cards.Any(c => c.Id == "p02_hull_leak"));
        }

        [Test]
        public void RedDot_UnseenOrCompletable_MarkCategorySeenKeepsCompletable()
        {
            var avail = Def("p01x", QuestCategory.Production, "true", "false", 10);
            var claim = Def("p02x", QuestCategory.Production, "true", "true", 9, auto: true);
            var file = Cat(avail, claim);
            var (state, ctx, _) = Boot(file);
            var view = QuestBoardRules.GetCategory(file, state, ctx, QuestCategory.Production);
            Assert.IsTrue(view.RedDot);
            Assert.IsTrue(view.Cards.Any(c => c.CanClaim));
            QuestBoardRules.MarkCategorySeen(file, state, QuestCategory.Production);
            view = QuestBoardRules.GetCategory(file, state, ctx, QuestCategory.Production);
            Assert.IsFalse(view.Cards.Any(c => c.IsNew));
            Assert.IsTrue(view.RedDot, "Completable keeps the category red-dot after seen");
        }

        [Test]
        public void Tracking_CapThreeAndPruneClaimed()
        {
            var file = Cat(
                Def("e01x", QuestCategory.Exploration, "true", "true", 3),
                Def("e02x", QuestCategory.Exploration, "true", "false", 2),
                Def("e03x", QuestCategory.Exploration, "true", "false", 1),
                Def("e04x", QuestCategory.Exploration, "true", "false", 0));
            var (state, ctx, _) = Boot(file);
            Assert.IsTrue(QuestBoardRules.SetTracked(file, state, "e01x", true).Success);
            Assert.IsTrue(QuestBoardRules.SetTracked(file, state, "e02x", true).Success);
            Assert.IsTrue(QuestBoardRules.SetTracked(file, state, "e03x", true).Success);
            var fourth = QuestBoardRules.SetTracked(file, state, "e04x", true);
            Assert.IsFalse(fourth.Success);
            Assert.AreEqual(QuestTrackingRules.TrackFullMessage, fourth.Message);
            Assert.IsTrue(QuestBoardRules.TryAccept(file, state, "e01x").Success);
            QuestBoardRules.Refresh(file, state, ctx);
            Assert.IsTrue(QuestBoardRules.TryClaim(file, state, ctx, "e01x").Success);
            QuestBoardRules.PruneTracked(file, state);
            Assert.IsFalse(state.trackedIds.Contains("e01x"));
            Assert.AreEqual(2, state.trackedIds.Count);
        }

        [Test]
        public void ProgressLines_FromGoal()
        {
            var def = Def("g03x", QuestCategory.Gathering, "true", "qc.gather('node_outer_iron') >= 3", 10, auto: true);
            var file = Cat(def);
            var (state, ctx, _) = Boot(file);
            CondEvaluator.SetCounter(QuestBoardRules.FindRecord(state, "g03x").counters, QuestCounterKeys.Gather("node_outer_iron"), 2);
            var view = QuestBoardRules.GetCategory(file, state, ctx, QuestCategory.Gathering);
            Assert.AreEqual(1, view.Cards[0].Progress.Count);
            Assert.AreEqual(2, view.Cards[0].Progress[0].Current);
            Assert.AreEqual(3, view.Cards[0].Progress[0].Target);
            Assert.IsFalse(view.Cards[0].Progress[0].Done);
        }

        [Test]
        public void MainHeadline_PrefersCompletableThenActive()
        {
            var file = Cat(
                Def("m01x", QuestCategory.Main, "true", "false", 100, auto: true),
                Def("m02x", QuestCategory.Main, "true", "true", 90, auto: true));
            var (state, ctx, _) = Boot(file);
            var head = QuestBoardRules.GetMainHeadline(file, state, ctx);
            Assert.AreEqual("m02x", head.Id);
            Assert.AreEqual(QuestLifecycle.Completable, head.Lifecycle);
        }
    }
}
