using System.Collections.Generic;
using System.Linq;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Cond;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestSaveMigratorTests
    {
        private static QuestCatalogFileV2 Cat() => QuestCatalogTestUtil.LoadCatalog();

        private static QuestState V1(params string[] claimed)
        {
            var s = QuestSaveMigrator.CreateDefaultV1();
            s.claimedIds = new List<string>(claimed);
            s.activeStoryId = "";
            s.activeOnboardingId = "";
            return QuestSaveMigrator.Normalize(s);
        }

        private static QuestRecord Rec(QuestStateV2 v2, string id) =>
            QuestSaveMigrator.FindRecord(v2, id);

        private static QuestDefV2 Def(QuestCatalogFileV2 cat, string id) =>
            QuestSaveMigrator.FindDef(cat, id);

        [Test]
        public void T1_NewSave_M01ActiveAndTracked()
        {
            var cat = Cat();
            var v2 = QuestSaveMigrator.Migrate(QuestSaveMigrator.CreateDefaultV1(), cat);
            Assert.AreEqual((int)QuestLifecycle.Active, Rec(v2, "m01_runaway_return").status);
            Assert.AreEqual(0, Rec(v2, "m01_runaway_return").grantedLegacyIds.Count);
            Assert.AreEqual(1, v2.trackedIds.Count);
            Assert.AreEqual("m01_runaway_return", v2.trackedIds[0]);
            Assert.AreEqual(0, v2.legacyClaimedIds.Count);
            Assert.AreEqual(0, v2.unseenIds.Count);
        }

        [Test]
        public void T2_PrologueInProgress_M01ActiveAllRewardsDue()
        {
            var cat = Cat();
            var v1 = QuestSaveMigrator.CreateDefaultV1();
            v1.activeStoryId = QuestIds.ChPrologue;
            v1.activeOnboardingId = QuestIds.ObFormation;
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            var rec = Rec(v2, "m01_runaway_return");
            Assert.AreEqual((int)QuestLifecycle.Active, rec.status);
            Assert.AreEqual(0, rec.grantedLegacyIds.Count);
            var due = QuestSaveMigrator.RewardsDue(Def(cat, "m01_runaway_return"), rec);
            Assert.AreEqual(Def(cat, "m01_runaway_return").rewards.Count, due.Count);
        }

        [Test]
        public void T3_ChapterOneMid_M01ToM04Claimed_M05Active_Gates()
        {
            var cat = Cat();
            var v1 = V1(
                QuestIds.ObFormation, QuestIds.ObFirstBattle,
                QuestIds.ChPrologue, QuestIds.ChRecruitCole, QuestIds.ChFormation, QuestIds.ChOuterCleanup);
            v1.activeStoryId = QuestIds.ChScanSignal;
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            foreach (var id in new[] { "m01_runaway_return", "m02_personnel_beacon", "m03_patchwork_fleet", "m04_outer_cleanup" })
                Assert.AreEqual((int)QuestLifecycle.Claimed, Rec(v2, id).status, id);
            Assert.AreEqual((int)QuestLifecycle.Active, Rec(v2, "m05_scan_signal").status);
            CollectionAssert.Contains(v2.legacyGateIds.ToArray(), QuestIds.ObFormation);
            CollectionAssert.Contains(v2.legacyGateIds.ToArray(), QuestIds.ObFirstBattle);
        }

        [Test]
        public void T4_MidgameFork_PartialMergeAndLoopCounters()
        {
            var cat = Cat();
            var v2 = QuestSaveMigrator.Migrate(MidgameV1(), cat);
            Assert.AreEqual((int)QuestLifecycle.Active, Rec(v2, "m08_expedition_prep").status);
            var e03 = Rec(v2, "e03_mining_foothold");
            Assert.AreEqual((int)QuestLifecycle.Active, e03.status);
            CollectionAssert.Contains(e03.grantedLegacyIds.ToArray(), "ex_mining_r1");
            Assert.IsFalse(e03.grantedLegacyIds.Contains("ex_mining_r2"));
            var due = QuestSaveMigrator.RewardsDue(Def(cat, "e03_mining_foothold"), e03);
            Assert.IsTrue(due.All(r => r.sourceLegacyId != "ex_mining_r1"));
            Assert.IsTrue(due.Any(r => r.sourceLegacyId == "ex_mining_r2") || due.Count >= 1);
            var g03 = Rec(v2, "g03_outer_iron");
            Assert.AreEqual((int)QuestLifecycle.Active, g03.status);
            Assert.AreEqual(2, g03.counters.First(c => c.key == QuestCounterKeys.Gather("node_outer_iron")).value);
            var n02 = Rec(v2, "n02_starport_resupply");
            Assert.AreEqual((int)QuestLifecycle.Active, n02.status);
            Assert.AreEqual(1, n02.counters.First(c => c.key == QuestCounterKeys.Trades).value);
            CollectionAssert.Contains(v2.trackedIds.ToArray(), "m08_expedition_prep");
            CollectionAssert.Contains(v2.trackedIds.ToArray(), "g03_outer_iron");
            Assert.LessOrEqual(v2.trackedIds.Count, 3);
        }

        [Test]
        public void T5_Endgame_AllOneShotClaimed_LoopsCarryCount()
        {
            var cat = Cat();
            var v1 = V1(AllOneShotLegacyIds());
            v1.onboardingComplete = true;
            v1.loops.Add(new QuestLoopProgress { questId = "lp_gather_outer", count = 2 });
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            int claimed = v2.records.Count(r => r.status == (int)QuestLifecycle.Claimed);
            Assert.Greater(claimed, 40);
            foreach (var rec in v2.records)
            {
                var def = Def(cat, rec.id);
                if (def != null && !def.repeatable && def.legacyIds != null && def.legacyIds.Count > 0
                    && def.legacyIds.All(id => v1.claimedIds.Contains(id) || v1.onboardingComplete && id.StartsWith("ob_")))
                    Assert.AreEqual((int)QuestLifecycle.Claimed, rec.status, rec.id);
            }
            var g03 = Rec(v2, "g03_outer_iron");
            Assert.AreEqual((int)QuestLifecycle.Active, g03.status);
            Assert.AreEqual(2, g03.counters[0].value);
            Assert.IsTrue(LegacyQuestBridge.IsLegacyClaimed(v2, QuestIds.ChOpenTheLock));
            Assert.IsTrue(LegacyQuestBridge.IsLegacyClaimed(v2, QuestIds.ChLineOnline));
            Assert.IsTrue(LegacyQuestBridge.IsLegacyClaimed(v2, QuestIds.ChSecondSignal));
        }

        [Test]
        public void T6_PartialMerges_GrantedLegacyAndRewardsDue()
        {
            var cat = Cat();
            var v1 = V1(QuestIds.ChPrologue, QuestIds.ObFirstBattle, "ex_outer_r1");
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            var m01 = Rec(v2, "m01_runaway_return");
            var m04 = Rec(v2, "m04_outer_cleanup");
            var e01 = Rec(v2, "e01_outer_foothold");
            Assert.AreEqual((int)QuestLifecycle.Active, m01.status);
            CollectionAssert.Contains(m01.grantedLegacyIds.ToArray(), QuestIds.ChPrologue);
            Assert.IsFalse(m01.grantedLegacyIds.Contains(QuestIds.ObFormation));
            Assert.AreEqual((int)QuestLifecycle.Active, m04.status);
            CollectionAssert.Contains(m04.grantedLegacyIds.ToArray(), QuestIds.ObFirstBattle);
            Assert.AreEqual((int)QuestLifecycle.Active, e01.status);
            CollectionAssert.Contains(e01.grantedLegacyIds.ToArray(), "ex_outer_r1");
            var dueM01 = QuestSaveMigrator.RewardsDue(Def(cat, "m01_runaway_return"), m01);
            Assert.IsTrue(dueM01.All(r => r.sourceLegacyId != QuestIds.ChPrologue));
            Assert.IsTrue(dueM01.Any(r => r.sourceLegacyId == QuestIds.ObFormation || string.IsNullOrEmpty(r.sourceLegacyId) == false));
        }

        [Test]
        public void T7_Idempotent_SameCanonicalHash()
        {
            var cat = Cat();
            var v1 = MidgameV1();
            var a = QuestSaveMigrator.Migrate(v1, cat);
            var b = QuestSaveMigrator.Migrate(v1, cat);
            Assert.AreEqual(a.migrationHash, b.migrationHash);
            Assert.AreEqual(QuestSaveMigrator.CanonicalJson(v1), QuestSaveMigrator.CanonicalJson(v1));
            Assert.AreEqual(a.records.Count, b.records.Count);
            for (int i = 0; i < a.records.Count; i++)
            {
                Assert.AreEqual(a.records[i].id, b.records[i].id);
                Assert.AreEqual(a.records[i].status, b.records[i].status);
                Assert.AreEqual(a.records[i].unlockSeq, b.records[i].unlockSeq);
            }
        }

        [Test]
        public void T8_ChapterSkipped_AllStoryClaimed()
        {
            var cat = Cat();
            var v1 = QuestSaveMigrator.CreateDefaultV1();
            v1.onboardingComplete = true;
            v1.chapterSkipped = true;
            v1.activeStoryId = "";
            v1.claimedIds.Clear();
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            foreach (var id in LegacyIds.AllStory)
                Assert.IsTrue(v2.legacyClaimedIds.Contains(id), id);
            Assert.AreEqual((int)QuestLifecycle.Claimed, Rec(v2, "m16_second_signal").status);
            Assert.AreEqual((int)QuestLifecycle.Claimed, Rec(v2, "m01_runaway_return").status);
        }

        [Test]
        public void T9_Ch16StuckSave_M13ActiveLaunchEncounter()
        {
            var cat = Cat();
            var through = new[]
            {
                QuestIds.ObFormation, QuestIds.ObFirstBattle, QuestIds.ObGather, QuestIds.ObCraft, QuestIds.ObNpcShop,
                QuestIds.ChPrologue, QuestIds.ChRecruitCole, QuestIds.ChFormation, QuestIds.ChOuterCleanup,
                QuestIds.ChScanSignal, QuestIds.ChMiningSpur, QuestIds.ChIdleGather, QuestIds.ChHullLeak,
                QuestIds.ChTwoRoutes, QuestIds.ChExpeditionPrep, QuestIds.ChOpenTheLock,
                QuestIds.ChSecondSpur, QuestIds.ChAbyssEdge, QuestIds.ChAbyssBeacon, QuestIds.ChLineOnline,
                QuestIds.ChLineTier
            };
            var v1 = V1(through);
            v1.activeStoryId = QuestIds.ChStaticClear;
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            var rec = Rec(v2, "m13_static_sweep");
            Assert.AreEqual((int)QuestLifecycle.Active, rec.status);
            var def = Def(cat, "m13_static_sweep");
            Assert.AreEqual("launchEncounter", def.action.type);
            Assert.AreEqual("enc_mid_static", def.action.encounterId);
        }

        [Test]
        public void T10_MigrateFromLegacyMirrors_MatchesDirectV1()
        {
            var cat = Cat();
            var ob = new OnboardingMirror
            {
                chainCompleted = true,
                activeStepId = "",
                claimedStepIds = new List<string>(LegacyIds.AllOnboarding),
                flags = new QuestFlags { formationReady = true, firstBattleWon = true }
            };
            var ch = new ChapterMirror
            {
                activeStepId = QuestIds.ChScanSignal,
                claimedStepIds = new List<string> { QuestIds.ChPrologue, QuestIds.ChRecruitCole, QuestIds.ChFormation, QuestIds.ChOuterCleanup }
            };
            var fromMirror = QuestSaveMigrator.MigrateFromLegacy(ob, ch);
            var direct = V1();
            direct.onboardingComplete = true;
            direct.activeStoryId = QuestIds.ChScanSignal;
            direct.flags.formationReady = true;
            direct.flags.firstBattleWon = true;
            foreach (var id in LegacyIds.AllOnboarding) direct.claimedIds.Add(id);
            foreach (var id in ch.claimedStepIds) direct.claimedIds.Add(id);
            var a = QuestSaveMigrator.Migrate(fromMirror, cat);
            var b = QuestSaveMigrator.Migrate(direct, cat);
            Assert.AreEqual(a.migrationHash, QuestSaveMigrator.Sha1Hex(QuestSaveMigrator.CanonicalJson(QuestSaveMigrator.Normalize(fromMirror))));
            Assert.AreEqual(Rec(a, "m05_scan_signal").status, Rec(b, "m05_scan_signal").status);
            Assert.AreEqual(Rec(a, "m01_runaway_return").status, Rec(b, "m01_runaway_return").status);
        }

        [Test]
        public void T11_EmptyOrNullV1_TreatedAsNewSave()
        {
            var cat = Cat();
            var a = QuestSaveMigrator.Migrate(null, cat);
            var b = QuestSaveMigrator.Migrate(new QuestState(), cat);
            var c = QuestSaveMigrator.Migrate(QuestSaveMigrator.CreateDefaultV1(), cat);
            Assert.AreEqual(c.records.Count, a.records.Count);
            Assert.AreEqual((int)QuestLifecycle.Active, Rec(a, "m01_runaway_return").status);
            Assert.AreEqual((int)QuestLifecycle.Active, Rec(b, "m01_runaway_return").status);
        }

        [Test]
        public void T12_UnlockEquivalence_T2ThroughT8()
        {
            var cat = Cat();
            void Check(QuestState v1)
            {
                var v2 = QuestSaveMigrator.Migrate(v1, cat);
                var fromV2 = LegacyQuestBridge.FeatureUnlockClaimedIds(v2, cat);
                var fromV1 = SimulateV1FeatureClaims(v1);
                foreach (var id in LegacyQuestBridge.FeatureUnlockRequiredIds)
                    Assert.AreEqual(fromV1.Contains(id), fromV2.Contains(id), "feat " + id);
                var chainV1 = LegacyIds.AllOnboarding.All(id => v1.claimedIds.Contains(id) || v1.onboardingComplete);
                Assert.AreEqual(chainV1, LegacyQuestBridge.IsOnboardingChainComplete(v2));
            }
            Check(QuestSaveMigrator.CreateDefaultV1());
            var t3 = V1(QuestIds.ObFormation, QuestIds.ObFirstBattle, QuestIds.ChPrologue, QuestIds.ChRecruitCole, QuestIds.ChFormation, QuestIds.ChOuterCleanup);
            t3.activeStoryId = QuestIds.ChScanSignal;
            Check(t3);
            Check(MidgameV1());
            var t6 = V1(QuestIds.ChPrologue, QuestIds.ObFirstBattle, "ex_outer_r1");
            Check(t6);
            var t8 = QuestSaveMigrator.CreateDefaultV1();
            t8.onboardingComplete = true;
            t8.chapterSkipped = true;
            t8.claimedIds.Clear();
            Check(t8);
        }

        [Test]
        public void T13_CatalogCoversEachLegacyIdExactlyOnce()
        {
            var cat = Cat();
            var known = QuestCatalogValidatorV2.CollectLegacyQuestIds();
            Assert.AreEqual(63, known.Count);
            var seen = new Dictionary<string, string>();
            foreach (var q in cat.quests)
            {
                if (q?.legacyIds == null) continue;
                foreach (var id in q.legacyIds)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    Assert.IsFalse(seen.ContainsKey(id), "duplicate legacy " + id + " on " + q.id);
                    seen[id] = q.id;
                }
            }
            foreach (var id in known)
                Assert.IsTrue(seen.ContainsKey(id), "uncovered " + id);
            Assert.AreEqual(63, seen.Count);
        }

        [Test]
        public void T14_BackfillFlags_MonotoneOr()
        {
            var cat = Cat();
            var v1 = QuestSaveMigrator.CreateDefaultV1();
            v1.flags.firstBattleWon = false;
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            var world = new FakeQuestWorld();
            world.RegionStages["sec01_outer_belt"] = 2;
            QuestSaveMigrator.BackfillFlags(v2, world);
            Assert.IsTrue(v2.flags.firstBattleWon);
            QuestSaveMigrator.BackfillFlags(v2, new FakeQuestWorld());
            Assert.IsTrue(v2.flags.firstBattleWon, "backfill never clears a flag");
        }

        [Test]
        public void DryRun_NewSave()
        {
            var v2 = QuestSaveMigrator.Migrate(QuestSaveMigrator.CreateDefaultV1(), Cat());
            Assert.AreEqual("m01_runaway_return", v2.trackedIds[0]);
            Assert.AreEqual(QuestSaveMigrator.SchemaV2, v2.schema);
            Assert.AreEqual("quest_v1", v2.migratedFrom);
            Assert.IsFalse(string.IsNullOrEmpty(v2.migrationHash));
        }

        [Test]
        public void DryRun_MidgamePartialMerge()
        {
            var v2 = QuestSaveMigrator.Migrate(MidgameV1(), Cat());
            Assert.AreEqual((int)QuestLifecycle.Claimed, Rec(v2, "m07_pick_a_spur").status);
            Assert.AreEqual((int)QuestLifecycle.Active, Rec(v2, "e03_mining_foothold").status);
            Assert.AreEqual(2, v2.trackedIds.Count);
        }

        [Test]
        public void DryRun_NearEndgame()
        {
            var v1 = V1(AllOneShotLegacyIds());
            v1.onboardingComplete = true;
            v1.trackedIds.Add(QuestIds.ChSecondSignal);
            var v2 = QuestSaveMigrator.Migrate(v1, Cat());
            Assert.AreEqual((int)QuestLifecycle.Claimed, Rec(v2, "m16_second_signal").status);
            Assert.IsFalse(v2.trackedIds.Contains("m16_second_signal"), "claimed quests are not tracked");
            Assert.IsTrue(LegacyQuestBridge.IsLegacyClaimed(v2, QuestIds.ChSecondSignal));
        }

        [Test]
        public void ExportV1_RoundTripClaimedIds()
        {
            var cat = Cat();
            var v2 = QuestSaveMigrator.Migrate(MidgameV1(), cat);
            var exported = QuestSaveMigrator.ExportV1(v2, cat);
            foreach (var id in MidgameV1().claimedIds)
                Assert.IsTrue(exported.claimedIds.Contains(id), id);
        }

        private static QuestState MidgameV1()
        {
            var v1 = V1(
                "ob_formation","ob_first_battle","ob_gather","ob_craft","ob_npc_shop",
                "ch1_prologue","ch1_recruit_cole","ch1_formation","ch1_outer_cleanup","ch1_scan_signal",
                "ch1_mining_spur","ch1_idle_gather","ch1_hull_leak","ch1_two_routes",
                "ex_outer_r1","ex_outer_r2","ex_outer_r3","ex_mining_r1","sh_range_cargo");
            v1.completedGuideIds = new List<string> { "ob_guide_formation_nav", "ob_guide_battle_nav" };
            v1.playedDialogueIds = new List<string> { "ch1_wake","ch1_prologue_clear","ch1_mita_recruit","ch1_asra_formation","ch1_sernia_signal","ch1_magki_armor" };
            v1.loops = new List<QuestLoopProgress>
            {
                new QuestLoopProgress { questId = "lp_gather_outer", count = 2 },
                new QuestLoopProgress { questId = "lp_farm_mining", count = 1 },
                new QuestLoopProgress { questId = "lp_shop_restock", count = 1 }
            };
            v1.activeLoopIds = new List<string> { "lp_gather_outer", "lp_farm_mining" };
            v1.trackedIds = new List<string> { "ch1_expedition_prep", "lp_gather_outer" };
            v1.activeStoryId = "ch1_expedition_prep";
            v1.activeOnboardingId = "";
            v1.routeChoice = "mining";
            v1.onboardingComplete = true;
            v1.flags.formationReady = true;
            v1.flags.firstBattleWon = true;
            v1.flags.gatherStartedOrLooted = true;
            v1.flags.craftedOnce = true;
            v1.flags.shopTradedOnce = true;
            v1.flags.prologueWon = true;
            v1.flags.emergencyRecruitDone = true;
            v1.flags.chapterFormationReady = true;
            v1.flags.formationLessonSeen = true;
            v1.flags.coleFrontAdjusted = true;
            v1.flags.outerCleanupWon = true;
            v1.flags.miningSignalScanned = true;
            v1.flags.miningSpurWon = true;
            v1.flags.strategyCompareShown = true;
            v1.flags.gatherCycleSettled = true;
            v1.flags.heldRepairKit = true;
            v1.flags.routeChoiceMade = true;
            return v1;
        }

        private static string[] AllOneShotLegacyIds()
        {
            var list = new List<string>();
            list.AddRange(LegacyIds.AllOnboarding);
            list.AddRange(LegacyIds.AllStory);
            list.AddRange(new[]
            {
                "ex_outer_r1","ex_outer_r2","ex_outer_r3","ex_mining_r1","ex_mining_r2","ex_mining_r3",
                "ex_rift_r1","ex_rift_r2","ex_rift_r3","ex_abyss_r1","ex_abyss_r2","ex_abyss_r3",
                "ex_convoy_r1","ex_convoy_r2","ex_convoy_r3","ex_anchor_r1","ex_anchor_r2","ex_anchor_r3",
                "sh_range_cargo","sh_rift_gate","sh_abyss_gate","sh_anchor_gate"
            });
            return list.ToArray();
        }

        private static HashSet<string> SimulateV1FeatureClaims(QuestState v1)
        {
            var set = new HashSet<string>(v1.claimedIds ?? new List<string>());
            if (v1.onboardingComplete) foreach (var id in LegacyIds.AllOnboarding) set.Add(id);
            if (v1.chapterSkipped) foreach (var id in LegacyIds.AllStory) set.Add(id);
            var extra = new List<string>();
            foreach (var id in set)
            {
                var linked = QuestCatalog.Get(id)?.linkedOnboardingStepId;
                if (!string.IsNullOrEmpty(linked)) extra.Add(linked);
            }
            foreach (var id in extra) set.Add(id);
            return set;
        }
    }
}
