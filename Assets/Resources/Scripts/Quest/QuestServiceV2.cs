using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Cosmetics;
using Assets.Resources.Scripts.Dialogue;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.Progression;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Cond;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Utils.Save;
using Assets.Resources.Scripts.World;
using UnityEngine;

namespace Assets.Resources.Scripts.Quest
{
    /// <summary>Live v2 quest board: catalog, save/migrate, claim/turn-in, dirty Tick (§4.2–4.6).</summary>
    public sealed class QuestServiceV2 : IQuestBoard
    {
        private static readonly QuestServiceV2 Instance = new QuestServiceV2();
        public static IQuestBoard Board => Instance;

        public static QuestStateV2 State { get; private set; }
        public static QuestCatalogFileV2 Catalog { get; private set; }
        public static bool IsLoaded => State != null && Catalog != null;

        private static QuestCatalogFileV2 peekedCatalog;

        /// <summary>Catalog for read-only views (e.g. save slots) without binding a player or touching State.</summary>
        public static QuestCatalogFileV2 PeekCatalog() => Catalog ?? (peekedCatalog ??= LoadCatalog());

        private static string boundPlayerId;
        private static bool loading;
        private static bool saving;
        private static bool migrationAuthoritative;
        private static bool persistDirty;

        public event Action Changed;

        public static void Clear()
        {
            State = null;
            Catalog = null;
            boundPlayerId = null;
            migrationAuthoritative = false;
            persistDirty = false;
            QuestEvents.RebuildIndex(null);
        }

        public static void EnsureLoaded(DataUtil dataUtil = null)
        {
            if (loading) return;
            var util = dataUtil ?? DataUtil.Instance;
            var playerId = util?.currentPlayer?.playerID;
            if (State != null
                && !string.IsNullOrEmpty(boundPlayerId)
                && !string.IsNullOrEmpty(playerId)
                && boundPlayerId != playerId)
                Clear();

            if (IsLoaded)
                return;

            loading = true;
            try
            {
                Catalog = LoadCatalog();
                QuestEvents.RebuildIndex(Catalog);

                var loaded = util?.LoadQuestStateV2();
                if (loaded != null && loaded.schema == QuestSaveMigrator.SchemaV2)
                {
                    State = Normalize(loaded);
                    migrationAuthoritative = true;
                }
                else
                {
                    var v1 = util?.LoadQuestState();
                    if (v1 == null)
                        v1 = QuestSaveMigrator.MigrateFromLegacy(
                            ReadOnboardingMirror(util),
                            ReadChapterMirror(util)) ?? QuestSaveMigrator.CreateDefaultV1();
                    State = QuestSaveMigrator.Migrate(v1, Catalog);
                    QuestSaveMigrator.BackfillFlags(State, QuestWorldQuery.Instance);
                    RefreshInternal(full: true, nowUtc: NowUtc());
                    // First successful v2 persist + bak; keep v1 authoritative until then.
                    if (util != null && TryPersistV2(util, touchMeta: false))
                    {
                        util.BackupQuestStateV1Once();
                        migrationAuthoritative = true;
                    }
                    else
                    {
                        migrationAuthoritative = false;
                    }
                }

                boundPlayerId = playerId;
                if (migrationAuthoritative)
                {
                    QuestSaveMigrator.BackfillFlags(State, QuestWorldQuery.Instance);
                    RefreshInternal(full: true, nowUtc: NowUtc());
                }
            }
            finally
            {
                loading = false;
            }
        }

        public static void Save(DataUtil dataUtil = null)
        {
            if (!IsLoaded || saving) return;
            var util = dataUtil ?? DataUtil.Instance;
            if (util == null) return;
            if (GameSaveService.ShouldDeferWrites)
            {
                persistDirty = true;
                GameSaveService.MarkDirty();
                return;
            }

            saving = true;
            try
            {
                if (TryPersistV2(util, touchMeta: true))
                {
                    migrationAuthoritative = true;
                    persistDirty = false;
                }
            }
            finally
            {
                saving = false;
            }
        }

        public static void Tick()
        {
            if (!IsLoaded) return;
            if (!QuestEvents.HasPending && !persistDirty) return;
            string before = JsonUtility.ToJson(State);

            var pending = QuestEvents.DrainPendingOrNullForFull();
            if (pending == null)
                RefreshInternal(full: true, nowUtc: NowUtc());
            else if (pending.Count > 0)
                RefreshInternal(full: false, nowUtc: NowUtc(), onlyIds: pending);

            if (persistDirty || !GameSaveService.ShouldDeferWrites)
                Save();
            if (!string.Equals(before, JsonUtility.ToJson(State), StringComparison.Ordinal))
                Instance.Changed?.Invoke();
        }

        public static void RefreshAllStatic()
        {
            EnsureLoaded();
            if (!IsLoaded) return;
            string before = JsonUtility.ToJson(State);
            RefreshInternal(full: true, nowUtc: NowUtc());
            Save();
            if (!string.Equals(before, JsonUtility.ToJson(State), StringComparison.Ordinal))
                Instance.Changed?.Invoke();
        }

        public static CondEvalContext CreateContext()
        {
            EnsureLoaded();
            return new CondEvalContext
            {
                World = QuestWorldQuery.Instance,
                State = State
            };
        }

        public static void SyncFlagsFrom(QuestState v1)
        {
            EnsureLoaded();
            if (!IsLoaded || v1?.flags == null) return;
            State.flags = QuestSaveMigrator.CloneFlags(v1.flags);
            if (!string.IsNullOrEmpty(v1.routeChoice))
                State.routeChoice = v1.routeChoice;
            State.chapterSkipped = v1.chapterSkipped;
        }

        public static void BumpGather(string nodeId, int cycles)
        {
            EnsureLoaded();
            if (!IsLoaded || cycles <= 0) return;
            BumpStatAndActive(QuestCounterKeys.Gather(nodeId), cycles);
            try
            {
                var node = GatherNodeCatalog.Get(nodeId);
                if (node != null && !string.IsNullOrEmpty(node.regionId))
                    BumpStatAndActive(QuestCounterKeys.GatherIn(node.regionId), cycles);
            }
            catch { /* catalog optional */ }
        }

        public static void BumpFarm(string regionId, int cycles)
        {
            EnsureLoaded();
            if (!IsLoaded || cycles <= 0) return;
            BumpStatAndActive(QuestCounterKeys.Farm(regionId), cycles);
        }

        public static void BumpCraft(string outputDefId, int cycles = 1)
        {
            EnsureLoaded();
            if (!IsLoaded || cycles <= 0) return;
            BumpStatAndActive(QuestCounterKeys.Craft(outputDefId ?? ""), cycles);
        }

        public static void BumpTrades(int cycles = 1)
        {
            EnsureLoaded();
            if (!IsLoaded || cycles <= 0) return;
            BumpStatAndActive(QuestCounterKeys.Trades, cycles);
        }

        public static void BumpEncounterWins(string encounterId, int cycles = 1)
        {
            EnsureLoaded();
            if (!IsLoaded || cycles <= 0 || string.IsNullOrEmpty(encounterId)) return;
            BumpStatAndActive(QuestCounterKeys.EncounterWins(encounterId), cycles);
        }

        public static bool HasPlayedDialogue(string dialogueId) =>
            State?.playedDialogueIds != null
            && !string.IsNullOrEmpty(dialogueId)
            && State.playedDialogueIds.Contains(dialogueId);

        public static void MarkDialoguePlayed(string dialogueId)
        {
            EnsureLoaded();
            if (!IsLoaded || string.IsNullOrEmpty(dialogueId)) return;
            State.playedDialogueIds ??= new List<string>();
            if (State.playedDialogueIds.Contains(dialogueId)) return;
            State.playedDialogueIds.Add(dialogueId);
            Save();
        }

        public static bool TryLaunchQuestEncounter(string questId)
        {
            EnsureLoaded();
            if (!IsLoaded || string.IsNullOrEmpty(questId)) return false;
            var def = QuestBoardRules.FindDef(Catalog, questId);
            var action = def?.action;
            if (action == null || action.type != "launchEncounter") return false;
            if (string.IsNullOrEmpty(action.regionId) || string.IsNullOrEmpty(action.encounterId))
                return false;
            Assets.Resources.Scripts.Battle.BattleController.LaunchEncounter(
                action.regionId, action.encounterId, suppressRegionProgression: true);
            return true;
        }

        public QuestCategoryView GetCategory(QuestCategory c)
        {
            EnsureLoaded();
            return QuestBoardRules.GetCategory(Catalog, State, CreateContext(), c);
        }

        public IReadOnlyList<QuestCardView> GetTracked()
        {
            EnsureLoaded();
            return QuestBoardRules.GetTracked(Catalog, State, CreateContext());
        }

        public QuestCardView GetMainHeadline()
        {
            EnsureLoaded();
            return QuestBoardRules.GetMainHeadline(Catalog, State, CreateContext());
        }

        public QuestCommandResult TryAccept(string id)
        {
            EnsureLoaded();
            var result = QuestBoardRules.TryAccept(Catalog, State, id);
            if (!result.Success) return result;
            var def = QuestBoardRules.FindDef(Catalog, id);
            if (def != null && !string.IsNullOrEmpty(def.dialogueOnAccept) && !HasPlayedDialogue(def.dialogueOnAccept))
            {
                try { DialogueService.Play(def.dialogueOnAccept); } catch { /* UI optional */ }
                MarkDialoguePlayed(def.dialogueOnAccept);
            }
            Save();
            Changed?.Invoke();
            return result;
        }

        public QuestCommandResult TryClaim(string id)
        {
            EnsureLoaded();
            if (!IsLoaded) return QuestCommandResult.Fail("Quest board not loaded.");
            var def = QuestBoardRules.FindDef(Catalog, id);
            var record = QuestBoardRules.FindRecord(State, id);
            if (def == null || record == null)
                return QuestCommandResult.Fail("Quest is not completable.");
            if ((QuestLifecycle)record.status != QuestLifecycle.Completable)
                return QuestCommandResult.Fail("Quest is not completable.");

            var ctx = CreateContext();
            ctx.CurrentQuestId = id;

            // Turn-in: lowest quality first (minQuality respected). Consume before board claim mutates state.
            if (def.turnIn != null)
            {
                foreach (var need in def.turnIn)
                {
                    if (need == null || string.IsNullOrEmpty(need.itemDefId)) continue;
                    int minQ = need.minQuality > 0 ? need.minQuality : 1;
                    if (QuestWorldQuery.Instance.ItemCount(need.itemDefId) < need.quantity)
                        return QuestCommandResult.Fail("Missing turn-in items.");
                    if (!ProductionService.TryConsumeLocalLowestQuality(need.itemDefId, need.quantity, minQ))
                        return QuestCommandResult.Fail("Missing turn-in items.");
                }
            }

            var due = QuestSaveMigrator.RewardsDue(def, record);
            var boardResult = QuestBoardRules.TryClaim(Catalog, State, ctx, id, NowUtc());
            if (!boardResult.Success)
                return boardResult;

            GrantRewards(def, record, due);

            if (def.unlockEffects != null)
            {
                foreach (var effect in def.unlockEffects)
                {
                    if (effect == null) continue;
                    if (effect.type == "dialogue" && !string.IsNullOrEmpty(effect.id))
                    {
                        try { DialogueService.Play(effect.id); } catch { /* optional */ }
                        MarkDialoguePlayed(effect.id);
                    }
                }
            }

            if (!string.IsNullOrEmpty(def.dialogueOnClaim) && !HasPlayedDialogue(def.dialogueOnClaim))
            {
                try { DialogueService.Play(def.dialogueOnClaim); } catch { /* optional */ }
                MarkDialoguePlayed(def.dialogueOnClaim);
            }

            Save();
            try
            {
                FeatureUnlockService.Evaluate();
                AvatarFrameService.Evaluate();
                ProgressionService.RefreshDeckScaleUnlocks();
            }
            catch { /* unlock services may not be ready in EditMode */ }

            QuestEvents.MarkDirty(CondDict.DomainQuest);
            QuestEvents.MarkDirty(CondDict.DomainFeature);
            Changed?.Invoke();
            return boardResult;
        }

        public QuestCommandResult SetTracked(string id, bool on)
        {
            EnsureLoaded();
            var result = QuestBoardRules.SetTracked(Catalog, State, id, on);
            if (result.Success)
            {
                Save();
                Changed?.Invoke();
            }
            return result;
        }

        public void MarkCategorySeen(QuestCategory c)
        {
            EnsureLoaded();
            QuestBoardRules.MarkCategorySeen(Catalog, State, c);
            Save();
            Changed?.Invoke();
        }

        public void RefreshAll() => RefreshAllStatic();

        private static void RefreshInternal(bool full, long nowUtc, List<string> onlyIds = null)
        {
            if (!IsLoaded) return;
            var ctx = new CondEvalContext { World = QuestWorldQuery.Instance, State = State };
            if (full || onlyIds == null)
            {
                QuestBoardRules.Refresh(Catalog, State, ctx, nowUtc);
                return;
            }

            // Targeted refresh: temporarily hide unrelated non-Claimed records' evaluation by
            // running full Refresh — index sizes are small (~75). Full is correct & cheap.
            QuestBoardRules.Refresh(Catalog, State, ctx, nowUtc);
        }

        private static void BumpStatAndActive(string key, int delta)
        {
            if (string.IsNullOrEmpty(key) || delta == 0 || State == null) return;
            State.stats ??= new List<QuestCounter>();
            CondEvaluator.SetCounter(State.stats, key, (int)CondEvaluator.ReadCounter(State.stats, key) + delta);
            if (State.records == null) return;
            foreach (var rec in State.records)
            {
                if (rec == null) continue;
                var status = (QuestLifecycle)rec.status;
                if (status != QuestLifecycle.Active && status != QuestLifecycle.Completable)
                    continue;
                rec.counters ??= new List<QuestCounter>();
                CondEvaluator.SetCounter(rec.counters, key, (int)CondEvaluator.ReadCounter(rec.counters, key) + delta);
            }
        }

        private static void GrantRewards(QuestDefV2 def, QuestRecord record, List<QuestRewardV2> due)
        {
            if (due == null || due.Count == 0) return;
            record.grantedLegacyIds ??= new List<string>();
            int overflow = 0;
            int credits = 0;
            foreach (var reward in due)
            {
                if (reward == null) continue;
                if (reward.kind == "credits" || reward.credits > 0)
                    credits += Math.Max(0, reward.credits);
                else if (reward.kind == "item" && !string.IsNullOrEmpty(reward.itemDefId))
                {
                    int qty = Math.Max(1, reward.quantity);
                    int quality = reward.quality > 0 ? reward.quality : EconomyConstants.DefaultQuality;
                    if (!ProductionService.TryAddLocal(ItemFactory.FromDef(reward.itemDefId, qty, quality)))
                    {
                        IdleSettlementService.EnqueuePending(reward.itemDefId, qty, quality, "quest:" + def.id);
                        overflow++;
                    }
                }

                if (!string.IsNullOrEmpty(reward.sourceLegacyId)
                    && !record.grantedLegacyIds.Contains(reward.sourceLegacyId))
                    record.grantedLegacyIds.Add(reward.sourceLegacyId);
            }

            if (overflow > 0)
                IdleSettlementService.Save();
            if (credits > 0)
                CurrencyService.AddCredits(credits);
        }

        private static bool TryPersistV2(DataUtil util, bool touchMeta)
        {
            if (util == null || State == null) return false;
            try
            {
                return util.SaveQuestStateV2(State, touchMeta);
            }
            catch (Exception ex)
            {
                Debug.LogError("[QUEST_V2] Persist failed: " + ex.Message);
                return false;
            }
        }

        private static QuestCatalogFileV2 LoadCatalog()
        {
            try
            {
                var ta = UnityEngine.Resources.Load<TextAsset>("Data/Quests");
                if (ta != null && !string.IsNullOrEmpty(ta.text))
                {
                    var file = JsonUtility.FromJson<QuestCatalogFileV2>(ta.text);
                    if (file?.quests != null) return file;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[QUEST_V2] Resources catalog load failed: " + ex.Message);
            }

            try
            {
                var path = System.IO.Path.Combine(Application.dataPath, "Resources/Data/Quests.json");
                if (System.IO.File.Exists(path))
                {
                    var json = System.IO.File.ReadAllText(path);
                    var file = JsonUtility.FromJson<QuestCatalogFileV2>(json);
                    if (file?.quests != null) return file;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[QUEST_V2] File catalog load failed: " + ex.Message);
            }

            return new QuestCatalogFileV2 { schemaVersion = 1, catalogVersion = "", quests = new List<QuestDefV2>() };
        }

        private static QuestStateV2 Normalize(QuestStateV2 state)
        {
            state ??= QuestSaveMigrator.EmptyV2("");
            state.schema = QuestSaveMigrator.SchemaV2;
            state.records ??= new List<QuestRecord>();
            state.legacyClaimedIds ??= new List<string>();
            state.legacyGateIds ??= new List<string>();
            state.flags ??= new QuestFlags();
            state.stats ??= new List<QuestCounter>();
            state.playedDialogueIds ??= new List<string>();
            state.completedGuideIds ??= new List<string>();
            state.trackedIds ??= new List<string>();
            state.unseenIds ??= new List<string>();
            return state;
        }

        private static long NowUtc() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private static OnboardingMirror ReadOnboardingMirror(DataUtil util)
        {
            try
            {
                var ob = util?.LoadOnboardingState();
                if (ob == null) return null;
                var flags = new QuestFlags();
                if (ob.flags != null)
                {
                    flags.formationReady = ob.flags.formationReady;
                    flags.firstBattleWon = ob.flags.firstBattleWon;
                    flags.gatherStartedOrLooted = ob.flags.gatherStartedOrLooted;
                    flags.craftedOnce = ob.flags.craftedOnce;
                    flags.shopTradedOnce = ob.flags.shopTradedOnce;
                }
                return new OnboardingMirror
                {
                    chainCompleted = ob.chainCompleted,
                    activeStepId = ob.activeStepId ?? "",
                    claimedStepIds = ob.claimedStepIds ?? new List<string>(),
                    completedStepIds = ob.completedStepIds ?? new List<string>(),
                    completedGuideIds = ob.completedGuideIds ?? new List<string>(),
                    flags = flags
                };
            }
            catch { return null; }
        }

        private static ChapterMirror ReadChapterMirror(DataUtil util)
        {
            try
            {
                var ch = util?.LoadChapterQuestState();
                if (ch == null) return null;
                return new ChapterMirror
                {
                    chapterCompleted = ch.chapterCompleted,
                    chapterSkipped = ch.chapterSkipped,
                    activeStepId = ch.activeStepId ?? "",
                    claimedStepIds = ch.claimedStepIds ?? new List<string>(),
                    completedStepIds = ch.completedStepIds ?? new List<string>(),
                    completedGuideIds = ch.completedGuideIds ?? new List<string>(),
                    flags = ch.flags == null ? null : new ChapterMirrorFlags
                    {
                        prologueWon = ch.flags.prologueWon,
                        emergencyRecruitDone = ch.flags.emergencyRecruitDone,
                        formationReady = ch.flags.formationReady,
                        outerCleanupWon = ch.flags.outerCleanupWon,
                        miningSignalScanned = ch.flags.miningSignalScanned,
                        miningSpurWon = ch.flags.miningSpurWon,
                        strategyCompareShown = ch.flags.strategyCompareShown,
                        gatherCycleSettled = ch.flags.gatherCycleSettled,
                        craftedOnce = ch.flags.craftedOnce,
                        heldRepairKit = ch.flags.heldRepairKit,
                        routeChoiceMade = ch.flags.routeChoiceMade,
                        routeChoice = ch.flags.routeChoice ?? "",
                        pendingLootClaimed = ch.flags.pendingLootClaimed,
                        frontierBossWon = ch.flags.frontierBossWon
                    }
                };
            }
            catch { return null; }
        }
    }
}
