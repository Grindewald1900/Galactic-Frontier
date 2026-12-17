using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestTrackingRulesTests
    {
        private static QuestDef Def(string id, QuestLoopKind loop = QuestLoopKind.None) =>
            new QuestDef { questId = id, loopKind = loop };

        [Test]
        public void MaxThree_DoesNotEvictExisting()
        {
            var state = new QuestState();
            Assert.IsTrue(QuestTrackingRules.TryTrack(state, Def("a"), QuestStatus.Active).Success);
            Assert.IsTrue(QuestTrackingRules.TryTrack(state, Def("b"), QuestStatus.Ready).Success);
            Assert.IsTrue(QuestTrackingRules.TryTrack(state, Def("c"), QuestStatus.Active).Success);
            Assert.IsFalse(QuestTrackingRules.TryTrack(state, Def("d"), QuestStatus.Active).Success);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, state.trackedIds);
        }

        [Test]
        public void ToggleAndInvalidStatuses()
        {
            var state = new QuestState(); var def = Def("a");
            Assert.IsFalse(QuestTrackingRules.TryTrack(state, def, QuestStatus.Locked).Success);
            Assert.IsFalse(QuestTrackingRules.TryTrack(state, def, QuestStatus.Claimed).Success);
            Assert.IsTrue(QuestTrackingRules.TryToggle(state, def, QuestStatus.Active).Success);
            Assert.IsTrue(QuestTrackingRules.TryToggle(state, def, QuestStatus.Active).Success);
            Assert.IsEmpty(state.trackedIds);
        }

        [Test]
        public void Prune_DeduplicatesAndKeepsOnlyTrackable()
        {
            var state = new QuestState { trackedIds = new List<string> { "a", "a", "gone", "b", "c" } };
            QuestTrackingRules.PruneTracked(state, id => id != "gone");
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, state.trackedIds);
        }

        [Test]
        public void ResolveMapBody_UsesBodyThenRegion()
        {
            var known = QuestIds.BodyOuter;
            Assert.AreEqual(known, QuestTrackingRules.ResolveMapBodyId(new QuestDef { bodyId = known }));
            Assert.AreEqual(known, QuestTrackingRules.ResolveMapBodyId(new QuestDef { regionId = Assets.Resources.Scripts.World.Domain.WorldConstants.OuterBeltId }));
            Assert.AreEqual("", QuestTrackingRules.ResolveMapBodyId(new QuestDef { bodyId = "missing", gatherNodeId = "missing", regionId = "missing" }));
        }

        [Test]
        public void SaveWithoutTrackedIds_IsBackwardCompatibleAndDoesNotInferActiveStory()
        {
            var state = JsonUtility.FromJson<QuestState>("{\"activeStoryId\":\"story_a\"}");
            Assert.NotNull(state);
            Assert.IsTrue(state.trackedIds == null || state.trackedIds.Count == 0);
            state.trackedIds ??= new List<string>();
            Assert.IsEmpty(state.trackedIds);

            var roundTrip = JsonUtility.FromJson<QuestState>(JsonUtility.ToJson(
                new QuestState { trackedIds = new List<string> { "a", "b" } }));
            CollectionAssert.AreEqual(new[] { "a", "b" }, roundTrip.trackedIds);
        }

        [Test]
        public void ResolveMapBody_UsesGatherNodeFallback()
        {
            Assert.AreEqual(QuestIds.BodyOuter,
                QuestTrackingRules.ResolveMapBodyId(new QuestDef { bodyId = "unknown", gatherNodeId = QuestIds.BodyOuter }));
        }

        [Test]
        public void Prune_KeepsActiveLoopAndCapsValidIds()
        {
            var state = new QuestState { trackedIds = new List<string> { "loop", "claimed", "b", "c", "d" } };
            QuestTrackingRules.PruneTracked(state, id => id != "claimed");
            CollectionAssert.AreEqual(new[] { "loop", "b", "c" }, state.trackedIds);
            Assert.IsTrue(QuestTrackingRules.IsTrackable(Def("loop", QuestLoopKind.Gather), QuestStatus.Active));
        }
    }
}
