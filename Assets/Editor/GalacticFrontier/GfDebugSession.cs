using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Scene;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Unlock.Domain;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GalacticFrontier.DebugTools
{
    /// <summary>
    /// Editor-only debug operations. Lives under Assets/Editor so it is not in player builds.
    /// Mutating calls redirect <see cref="DataUtil"/> saves into Temp/gf-debug-saves first.
    /// </summary>
    public static partial class GfDebugSession
    {
        public const string SandboxFolderName = "gf-debug-saves";

        public static GfDebugResult QueryQuest()
        {
            var error = RequirePlay(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);

            var bound = BoundPlayerDirectory(data);
            if (data.currentPlayer == null || string.IsNullOrWhiteSpace(data.currentPlayer.playerID))
            {
                return GfDebugResult.Ok("No player is loaded.", new Dictionary<string, object>
                {
                    ["playing"] = true,
                    ["scene"] = SceneManager.GetActiveScene().name,
                    ["savePath"] = SaveRoot(data),
                    ["sandbox"] = IsSandbox(SaveRoot(data)),
                    ["playerId"] = null,
                    ["mainQuestId"] = null,
                    ["story"] = null,
                    ["onboarding"] = null,
                    ["features"] = new List<object>(),
                    ["deck"] = null,
                    ["cards"] = new List<object>()
                });
            }

            if (!IsSandbox(bound))
            {
                var message = string.IsNullOrEmpty(bound)
                    ? "A player id is selected, but no save directory is bound. Services were not loaded."
                    : "Official save is loaded. Quest services were not evaluated or saved.";
                return GfDebugResult.Ok(message, new Dictionary<string, object>
                {
                    ["playing"] = true,
                    ["scene"] = SceneManager.GetActiveScene().name,
                    ["savePath"] = string.IsNullOrEmpty(bound) ? SaveRoot(data) : bound,
                    ["sandbox"] = false,
                    ["playerId"] = data.currentPlayer.playerID,
                    ["mainQuestId"] = QuestService.IsLoaded ? QuestService.State.activeStoryId : null,
                    ["activeStoryId"] = QuestService.IsLoaded ? QuestService.State.activeStoryId : null,
                    ["activeOnboardingId"] = QuestService.IsLoaded ? QuestService.State.activeOnboardingId : null,
                    ["story"] = null,
                    ["onboarding"] = null,
                    ["features"] = new List<object>(),
                    ["deck"] = null,
                    ["cards"] = new List<object>(),
                    ["officialSaveUntouched"] = true
                });
            }

            QuestService.EnsureLoaded(data);
            FeatureUnlockService.EnsureLoaded(data);
            var story = QuestService.GetActive(QuestType.Story);
            var onboarding = QuestService.GetActive(QuestType.Onboarding);
            var storyId = QuestService.State?.activeStoryId ?? "";
            var onboardingId = QuestService.State?.activeOnboardingId ?? "";
            var mainId = !string.IsNullOrEmpty(storyId) ? storyId : onboardingId;
            return GfDebugResult.Ok("Quest state.", new Dictionary<string, object>
            {
                ["playing"] = true,
                ["scene"] = SceneManager.GetActiveScene().name,
                ["savePath"] = SaveRoot(data),
                ["sandbox"] = IsSandbox(SaveRoot(data)),
                ["playerId"] = data.currentPlayer.playerID,
                ["mainQuestId"] = mainId,
                ["activeStoryId"] = storyId,
                ["activeOnboardingId"] = onboardingId,
                ["story"] = Describe(story),
                ["onboarding"] = Describe(onboarding),
                ["features"] = FeatureRows(),
                ["deck"] = DeckSnapshot(data),
                ["cards"] = CardRows()
            });
        }

        public static GfDebugResult NewPlayer()
        {
            var error = RequirePlay(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);
            error = RedirectSandbox(data);
            if (error != null)
                return GfDebugResult.Fail(error);
            var root = SaveRoot(data);
            if (IsOfficialSave(root))
                return GfDebugResult.Fail("Refusing to create a player while the save path is the official saves directory.");

            // Drop the previous in-memory player without flushing it. CreatePlayerData
            // would otherwise write that player's services back to their bound directory.
            data.currentPlayer = null;
            bool created;
            try
            {
                created = data.CreatePlayerData();
            }
            catch (Exception ex)
            {
                return GfDebugResult.Fail("CreatePlayerData threw: " + ex.Message);
            }

            if (!created)
                return GfDebugResult.Fail(string.IsNullOrEmpty(data.LastSaveError)
                    ? "CreatePlayerData returned false."
                    : data.LastSaveError);

            LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.MainScene));
            return GfDebugResult.Ok("Created a sandbox player and started loading MainScene.", new Dictionary<string, object>
            {
                ["playerId"] = data.currentPlayer != null ? data.currentPlayer.playerID : "",
                ["savePath"] = root,
                ["sandbox"] = true,
                ["scene"] = nameof(SceneLoader.SceneName.MainScene)
            });
        }

        public static GfDebugResult JumpToQuest(string questId)
        {
            var error = RequirePlayer(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);
            if (string.IsNullOrWhiteSpace(questId))
                return GfDebugResult.Fail("quest_id is required.");

            error = EnsureSandboxWrites(data);
            if (error != null)
                return GfDebugResult.Fail(error);

            QuestService.EnsureLoaded(data);
            var target = ResolveCatalogQuest(questId.Trim());
            if (target == null && QuestService.UseV2 && QuestServiceV2.IsLoaded)
            {
                var v2Target = QuestJumpPlanner.Resolve(QuestServiceV2.Catalog, questId);
                if (v2Target != null)
                    return JumpToQuestV2(v2Target);
            }
            if (target == null)
                return GfDebugResult.Fail("Unknown quest id: " + questId);
            if (target.type != QuestType.Loop && Claimed(target.questId))
                return GfDebugResult.Fail("Target quest is already claimed: " + target.questId);

            var ancestors = Ancestors(target);
            foreach (var prereq in ancestors)
            {
                error = ClaimPrerequisite(prereq);
                if (error != null)
                    return GfDebugResult.Fail(error);
            }

            if (target.type != QuestType.Loop && Claimed(target.questId))
                return GfDebugResult.Fail("Target quest was claimed while preparing prerequisites.");

            // When the target itself is the formation lesson, place Asra/Cole so the sandbox
            // screenshot and completion check match the official layout without a live fight.
            if (target.questId == QuestIds.ChFormation)
                SatisfyFormationLayout();

            // v1 claims land only in the in-memory v1 state while the v2 board is live, and feature unlocks
            // read v2 legacy ids, so mirror them (and the v2 equivalent's chain) into the v2 state.
            List<string> mirroredV2 = null;
            string v2Equivalent = "";
            if (QuestService.UseV2 && QuestServiceV2.IsLoaded)
            {
                mirroredV2 = QuestJumpPlanner.MirrorLegacyClaims(
                    QuestServiceV2.Catalog, QuestServiceV2.State, QuestService.State?.claimedIds);
                var equivalent = QuestJumpPlanner.FindByLegacyId(QuestServiceV2.Catalog, target.questId);
                if (equivalent != null && !V2Claimed(equivalent))
                {
                    v2Equivalent = equivalent.id;
                    ApplyV2Plan(QuestJumpPlanner.Plan(QuestServiceV2.Catalog, equivalent.id, FeatureRequiredStep));
                }
            }

            QuestService.Evaluate(true);
            FeatureUnlockService.Evaluate();
            if (mirroredV2 != null)
                Assets.Resources.Scripts.Progression.ProgressionService.RefreshDeckScaleUnlocks();
            var view = FindView(target);
            bool current = IsCurrent(target, view);
            var payload = new Dictionary<string, object>
            {
                ["questId"] = target.questId,
                ["titleEn"] = target.titleEn,
                ["titleZh"] = target.titleZh,
                ["status"] = view != null ? view.Status.ToString() : "Missing",
                ["conditionsMet"] = QuestRules.IsCompleteWhen(QuestService.State, target, Cards()),
                ["claimed"] = Claimed(target.questId),
                ["isCurrentTarget"] = current,
                ["activeStoryId"] = QuestService.State?.activeStoryId ?? "",
                ["activeOnboardingId"] = QuestService.State?.activeOnboardingId ?? "",
                ["claimedPrerequisites"] = ClaimedIds(ancestors),
                ["v2Equivalent"] = v2Equivalent,
                ["v2MirroredClaims"] = mirroredV2 ?? new List<string>(),
                ["exploreUnlocked"] = FeatureUnlockService.IsScreenUnlocked("Battle")
            };
            if (!current)
                return GfDebugResult.Fail("Quest did not become the current target.", payload);
            return GfDebugResult.Ok("Quest is the current target.", payload);
        }

        /// <summary>v2 id (Quests.json): claim the trigger chain, set flags / legacy gates, open the target on the board.</summary>
        private static GfDebugResult JumpToQuestV2(QuestDefV2 target)
        {
            if (!QuestBoardRules.IsRepeatable(target) && V2Claimed(target))
                return GfDebugResult.Fail("Target quest is already claimed: " + target.id);

            var plan = QuestJumpPlanner.Plan(QuestServiceV2.Catalog, target.id, FeatureRequiredStep);
            ApplyV2Plan(plan);
            QuestService.Evaluate(true);
            FeatureUnlockService.Evaluate();
            Assets.Resources.Scripts.Progression.ProgressionService.RefreshDeckScaleUnlocks();

            QuestCardView card = null;
            var board = QuestServiceV2.Board;
            var category = board.GetCategory(target.Category);
            if (category?.Cards != null)
            {
                foreach (var c in category.Cards)
                    if (c != null && c.Id == target.id) card = c;
            }

            var lifecycle = card != null ? card.Lifecycle : QuestLifecycle.Hidden;
            bool onBoard = card != null && (lifecycle == QuestLifecycle.Available
                || lifecycle == QuestLifecycle.Active || lifecycle == QuestLifecycle.Completable);
            var payload = new Dictionary<string, object>
            {
                ["questId"] = target.id,
                ["displayId"] = target.displayId,
                ["board"] = "v2",
                ["category"] = target.Category.ToString(),
                ["chapter"] = plan.Chapter,
                ["status"] = lifecycle.ToString(),
                ["onBoard"] = onBoard,
                ["claimedPrerequisites"] = plan.ClaimIds,
                ["legacyClaims"] = plan.LegacyClaimIds,
                ["legacyGates"] = plan.LegacyGateIds,
                ["flags"] = plan.FlagNames,
                ["unresolvedTriggerTerms"] = plan.UnresolvedTriggerTerms,
                ["actionType"] = target.action?.type ?? "",
                ["regionId"] = target.action?.regionId ?? "",
                ["encounterId"] = target.action?.encounterId ?? "",
                ["exploreUnlocked"] = FeatureUnlockService.IsScreenUnlocked("Battle")
            };
            if (!onBoard)
                return GfDebugResult.Fail("Quest did not land on the v2 board.", payload);
            return GfDebugResult.Ok("Quest is on the v2 board (" + lifecycle + ").", payload);
        }

        private static void ApplyV2Plan(QuestJumpPlan plan)
        {
            QuestJumpPlanner.Apply(QuestServiceV2.Catalog, QuestServiceV2.State, plan);
            // QuestService.Evaluate copies v1 flags over v2 flags; keep both in step.
            if (QuestService.State?.flags != null)
                QuestJumpPlanner.ApplyFlags(QuestService.State.flags, plan);
        }

        private static string FeatureRequiredStep(string featureId) =>
            FeatureUnlockCatalog.Get(featureId)?.requiredStepId ?? "";

        private static bool V2Claimed(QuestDefV2 def)
        {
            var record = QuestBoardRules.FindRecord(QuestServiceV2.State, def?.id);
            return record != null && (QuestLifecycle)record.status == QuestLifecycle.Claimed;
        }

        /// <summary>
        /// Screenshot / verify determinism: fixed starter tiers, per-encounter battle seed, combat held after
        /// the Round 1 banner. Off by default and reset on Play Mode start; normal play never turns it on.
        /// </summary>
        public static GfDebugResult SetCaptureDeterminism(string enabled)
        {
            var v = (enabled ?? "").Trim().ToLowerInvariant();
            bool on = v == "" || v == "true" || v == "1" || v == "on";
            if (!on && v != "false" && v != "0" && v != "off")
                return GfDebugResult.Fail("enabled must be true or false.");
            CaptureDeterminism.Active = on;
            return GfDebugResult.Ok("Capture determinism " + (on ? "on" : "off") + ".", new Dictionary<string, object>
            {
                ["active"] = on,
                ["starterTierSeed"] = CaptureDeterminismRules.StarterTierSeed,
                ["note"] = "Applies to starters granted and battles launched after this call. Create the sandbox player afterwards."
            });
        }

        public static GfDebugResult JumpToBattle(string encounterId, string regionId)
        {
            var error = RequirePlayer(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);
            if (string.IsNullOrWhiteSpace(encounterId))
                return GfDebugResult.Fail("encounter_id is required.");
            error = EnsureSandboxWrites(data);
            if (error != null)
                return GfDebugResult.Fail(error);
            encounterId = encounterId.Trim();
            if (EncounterCatalog.Get(encounterId) == null)
                return GfDebugResult.Fail("Unknown encounter id: " + encounterId);

            if (encounterId == ChapterQuestService.PrologueEncounterId)
            {
                // The starter fleet needs MainScene's card managers. Chained from another battle, leave it
                // cleanly (Bridge) and wait for MainScene before starting the prologue.
                bool returnedToMain = false;
                if (CardListManager.Instance == null || CardDataManager.Instance == null)
                {
                    if (SceneManager.GetActiveScene().name == nameof(SceneLoader.SceneName.BattleScene))
                    {
                        BattleSceneExit.ReturnToBridge();
                        returnedToMain = true;
                        var back = Pump(SceneChangeSteps, () =>
                            SceneManager.GetActiveScene().name == nameof(SceneLoader.SceneName.MainScene)
                            && CardListManager.Instance != null && CardDataManager.Instance != null
                            && !LoadingCoverVisible());
                        if (back != null)
                            return GfDebugResult.Fail(
                                "Prologue needs MainScene card managers; returning from BattleScene failed: " + back);
                        Advance(30);
                    }
                }

                if (!ChapterQuestService.TryStartPrologueBattle(out var reason))
                    return GfDebugResult.Fail(reason, new Dictionary<string, object>
                    {
                        ["encounterId"] = encounterId,
                        ["started"] = false,
                        ["returnedToMainScene"] = returnedToMain,
                        ["scene"] = SceneManager.GetActiveScene().name
                    });
                return GfDebugResult.Ok("Started the prologue battle.", new Dictionary<string, object>
                {
                    ["encounterId"] = encounterId,
                    ["regionId"] = ChapterQuestService.PrologueRegionId,
                    ["started"] = true,
                    ["returnedToMainScene"] = returnedToMain,
                    ["scene"] = nameof(SceneLoader.SceneName.BattleScene)
                });
            }

            if (string.IsNullOrWhiteSpace(regionId))
                regionId = FindRegionForEncounter(encounterId);
            if (string.IsNullOrEmpty(regionId))
                return GfDebugResult.Fail("Could not resolve a region for encounter " + encounterId + ". Pass region_id.");

            var cards = Cards();
            if (DataUtil.Instance != null)
                DeckService.EnsureLoaded(DataUtil.Instance, cards);
            var deck = DeckService.GetActiveCombatDeck();
            if (deck == null || deck.MemberCount < 1)
                return GfDebugResult.Fail("Combat deck has no members.");

            // Chain midgame residual jumps: leave any in-flight MainCombat / BattleScene first.
            bool stopped = false;
            var stop = DeckService.TryStop(deck.deckId);
            if (stop.Success)
                stopped = true;
            LiveBattleSession.Clear();

            bool alreadyInBattle =
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                == nameof(SceneLoader.SceneName.BattleScene);

            if (!alreadyInBattle)
            {
                var start = DeckService.TryStart(deck.deckId, DeckActionType.MainCombat, regionId, cards);
                if (!start.Success && start.Error == DeckCommandError.DeckBusy)
                {
                    stop = DeckService.TryStop(deck.deckId);
                    if (!stop.Success)
                        return GfDebugResult.Fail(stop.Message);
                    stopped = true;
                    start = DeckService.TryStart(deck.deckId, DeckActionType.MainCombat, regionId, cards);
                }

                if (!start.Success)
                    return GfDebugResult.Fail(string.IsNullOrEmpty(start.Message) ? "Could not start combat." : start.Message);
            }

            BattleController.LaunchEncounter(regionId, encounterId);
            return GfDebugResult.Ok("Launching battle.", new Dictionary<string, object>
            {
                ["encounterId"] = encounterId,
                ["regionId"] = regionId,
                ["stoppedPreviousAction"] = stopped,
                ["relaunchedFromBattle"] = alreadyInBattle,
                ["scene"] = nameof(SceneLoader.SceneName.BattleScene)
            });
        }

        public static GfDebugResult SetDeckSlot(int slotIndex, string cardId)
        {
            var error = RequirePlayer(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);
            error = RedirectSandbox(data);
            if (error != null)
                return GfDebugResult.Fail(error);
            error = EnsureSandboxWrites(data);
            if (error != null)
                return GfDebugResult.Fail(error);

            cardId ??= "";
            var cards = Cards();
            if (cards == null)
                return GfDebugResult.Fail("Card list is not loaded.");
            if (!string.IsNullOrEmpty(cardId) && FindCard(cards, cardId) == null)
                return GfDebugResult.Fail("Card id is not in the owned collection: " + cardId);

            DeckService.EnsureLoaded(data, cards);
            bool stopped = false;
            var result = DeckService.TryAssignToActiveCombat(slotIndex, cardId, cards);
            if (!result.Success && result.Error == DeckCommandError.DeckBusy)
            {
                var deck = DeckService.GetActiveCombatDeck();
                var stop = deck != null ? DeckService.TryStop(deck.deckId) : null;
                if (stop == null || !stop.Success)
                    return GfDebugResult.Fail(stop != null ? stop.Message : result.Message);
                stopped = true;
                result = DeckService.TryAssignToActiveCombat(slotIndex, cardId, cards);
            }

            if (!result.Success)
                return GfDebugResult.Fail(string.IsNullOrEmpty(result.Message) ? "Slot assign failed." : result.Message);

            var slots = CurrentSlots();
            if (slotIndex < 0 || slotIndex >= slots.Length || (slots[slotIndex] ?? "") != cardId)
                return GfDebugResult.Fail("Slot write did not stick.", new Dictionary<string, object>
                {
                    ["slotIndex"] = slotIndex,
                    ["cardId"] = cardId,
                    ["slots"] = slots
                });

            return GfDebugResult.Ok("Deck slot updated.", new Dictionary<string, object>
            {
                ["slotIndex"] = slotIndex,
                ["cardId"] = cardId,
                ["stoppedPreviousAction"] = stopped,
                ["slots"] = slots
            });
        }

        public static GfDebugResult GrantResource(string itemId, int quantity, int credits)
        {
            var error = RequirePlayer(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);
            if (string.IsNullOrWhiteSpace(itemId) && credits <= 0)
                return GfDebugResult.Fail("Pass item_id and quantity, or credits greater than zero.");
            error = EnsureSandboxWrites(data);
            if (error != null)
                return GfDebugResult.Fail(error);

            int creditsBefore = CurrencyService.Credits;
            if (credits > 0)
            {
                CurrencyService.AddCredits(credits);
                if (CurrencyService.Credits != creditsBefore + credits)
                    return GfDebugResult.Fail("Credits were not added.");
            }
            else if (credits < 0)
            {
                return GfDebugResult.Fail("credits cannot be negative.");
            }

            int owned = 0;
            if (!string.IsNullOrWhiteSpace(itemId))
            {
                if (quantity <= 0)
                    return GfDebugResult.Fail("quantity must be greater than zero.");
                if (ItemCatalog.Get(itemId) == null)
                    return GfDebugResult.Fail("Unknown item id: " + itemId);
                if (!ProductionService.TryAddLocal(ItemFactory.FromDef(itemId, quantity)))
                    return GfDebugResult.Fail("Warehouse rejected " + itemId + ".");
                owned = ProductionService.CountLocal(itemId);
            }

            return GfDebugResult.Ok("Resources updated.", new Dictionary<string, object>
            {
                ["itemId"] = itemId ?? "",
                ["quantity"] = string.IsNullOrWhiteSpace(itemId) ? 0 : quantity,
                ["owned"] = owned,
                ["creditsAdded"] = Math.Max(0, credits),
                ["credits"] = CurrencyService.Credits
            });
        }

        public static GfDebugResult SetStage(string regionId, int stageIndex)
        {
            var error = RequirePlayer(out var data);
            if (error != null)
                return GfDebugResult.Fail(error);
            if (string.IsNullOrWhiteSpace(regionId))
                return GfDebugResult.Fail("region_id is required.");
            error = EnsureSandboxWrites(data);
            if (error != null)
                return GfDebugResult.Fail(error);

            WorldService.EnsureLoaded(data);
            error = AdvanceRegion(regionId.Trim(), stageIndex);
            if (error != null)
                return GfDebugResult.Fail(error);
            FeatureUnlockService.Evaluate();
            return GfDebugResult.Ok("Stage progress updated.", new Dictionary<string, object>
            {
                ["regionId"] = regionId.Trim(),
                ["stageIndex"] = stageIndex,
                ["highestClearedStage"] = HighestCleared(regionId.Trim())
            });
        }

        private static string ClaimPrerequisite(QuestDef def)
        {
            if (def == null)
                return "Missing prerequisite.";
            if (def.type != QuestType.Loop && Claimed(def.questId))
                return null;

            var signalError = ApplyProgress(def);
            if (signalError != null)
                return def.questId + ": " + signalError;
            if (def.type != QuestType.Loop && Claimed(def.questId))
                return null;

            QuestService.Evaluate(false);
            if (!QuestRules.IsCompleteWhen(QuestService.State, def, Cards()))
                return def.questId + ": completion conditions are still unmet.";

            var claim = QuestService.TryClaim(def.questId, playDialogues: false);
            if (!claim.Success && (def.type == QuestType.Loop || !Claimed(def.questId)))
                return def.questId + ": " + (string.IsNullOrEmpty(claim.Message) ? "Claim failed." : claim.Message);
            return null;
        }

        private static string ApplyProgress(QuestDef def)
        {
            if (QuestRules.IsCompleteWhen(QuestService.State, def, Cards()))
                return null;

            switch (def.questId)
            {
                case QuestIds.ObFormation:
                    QuestService.NotifyFormationReady();
                    return null;
                case QuestIds.ObFirstBattle:
                    QuestService.NotifyFirstBattleWon();
                    return null;
                case QuestIds.ObGather:
                    QuestService.NotifyGatherProgress();
                    return null;
                case QuestIds.ObCraft:
                    QuestService.NotifyCraftedOnce();
                    return null;
                case QuestIds.ObNpcShop:
                    QuestService.NotifyShopTraded();
                    return null;
                case QuestIds.ChPrologue:
                    QuestService.NotifyPrologueWon();
                    return null;
                case QuestIds.ChRecruitCole:
                    GrantCharacterIfMissing(CharacterName.Cole);
                    QuestService.NotifyEmergencyRecruit();
                    return null;
                case QuestIds.ChFormation:
                    SatisfyFormationLayout();
                    return QuestRules.IsCompleteWhen(QuestService.State, def, Cards())
                        ? null
                        : "Formation lesson is not met (Asra front + Cole back after the battle hint).";
                case QuestIds.ChOuterCleanup:
                    QuestService.NotifyOuterCleanupWon();
                    return null;
                case QuestIds.ChScanSignal:
                    QuestService.NotifyMiningSignalScanned();
                    return null;
                case QuestIds.ChMiningSpur:
                    QuestService.NotifyMiningSpurWon();
                    return null;
                case QuestIds.ChIdleGather:
                    var stageError = AdvanceRegion(WorldConstants.OuterBeltId, 2);
                    if (stageError != null)
                        return stageError;
                    QuestService.NotifyGatherCycle("node_outer_iron");
                    return null;
                case QuestIds.ChHullLeak:
                    if (!QuestRules.HasItem(EconomyConstants.RepairKitDefId)
                        && !ProductionService.TryAddLocal(ItemFactory.FromDef(EconomyConstants.RepairKitDefId, 1)))
                        return "Could not add a repair kit through the warehouse.";
                    QuestService.NotifyCraftedOnce(EconomyConstants.RepairKitDefId);
                    return null;
                case QuestIds.ChTwoRoutes:
                {
                    var rift = NodeCampaignCatalog.Get(WorldConstants.QuantumRiftId);
                    int stages = rift != null ? rift.StageCount : 0;
                    return stages > 0
                        ? AdvanceRegion(WorldConstants.QuantumRiftId, stages)
                        : "Quantum Rift campaign is missing.";
                }
                case QuestIds.ChExpeditionPrep:
                    if (!QuestRules.HasExpeditionSupplies())
                    {
                        int need = QuestRules.ExpeditionPrepRepairKitMin
                            - QuestRules.CountItem(EconomyConstants.RepairKitDefId);
                        if (need > 0
                            && !ProductionService.TryAddLocal(
                                ItemFactory.FromDef(EconomyConstants.RepairKitDefId, need)))
                            return "Could not stock repair kits for expedition prep.";
                    }
                    QuestService.NotifyPendingLootClaimed();
                    QuestService.NotifyShopTraded();
                    return null;
                case QuestIds.ChOpenTheLock:
                    QuestService.NotifyRegionVictory(WorldConstants.FrontierBossId);
                    return null;
                case QuestIds.ChSecondSpur:
                {
                    // Ensure a second mid-lane beacon beyond the rift restored for CH-08.
                    if (QuestRules.MidLaneBeaconCount() >= 2)
                        return null;
                    string second = WorldConstants.MiningSpurId;
                    if (QuestRules.BeaconRestored(WorldConstants.MiningSpurId))
                        second = WorldConstants.ConvoyLaneId;
                    var camp = NodeCampaignCatalog.Get(second);
                    int stages = camp != null ? camp.StageCount : 0;
                    return stages > 0
                        ? AdvanceRegion(second, stages)
                        : "Second mid-lane campaign is missing.";
                }
                case QuestIds.ChAbyssEdge:
                    return AdvanceRegion(WorldConstants.AbyssalEdgeId, 1);
                case QuestIds.ChAbyssBeacon:
                {
                    var abyss = NodeCampaignCatalog.Get(WorldConstants.AbyssalEdgeId);
                    int stages = abyss != null ? abyss.StageCount : 0;
                    return stages > 0
                        ? AdvanceRegion(WorldConstants.AbyssalEdgeId, stages)
                        : "Abyssal Edge campaign is missing.";
                }
                case QuestIds.ChLineOnline:
                    QuestService.NotifyProductionLineBuilt();
                    return null;
                case QuestIds.ChLineTier:
                    QuestService.NotifyMidLineTierUpgraded();
                    return null;
                case QuestIds.ChStaticClear:
                    QuestService.NotifyMidStaticCleared();
                    return null;
                case QuestIds.ChModulePush:
                    QuestService.NotifyMidModulesPushed();
                    return null;
                case QuestIds.ChRationPrep:
                    QuestService.NotifyMidRationPrepped();
                    return null;
                case QuestIds.ChRareStock:
                {
                    int have = QuestRules.CountItem(EconomyConstants.NavShardDefId);
                    int need = QuestRules.RareStockMin - have;
                    if (need > 0
                        && !ProductionService.TryAddLocal(
                            ItemFactory.FromDef(EconomyConstants.NavShardDefId, need)))
                        return "Could not grant nav shards for rare stockpile.";
                    QuestService.NotifyRareStocked();
                    return null;
                }
                case QuestIds.ChOverchargeClear:
                    QuestService.NotifyMidOverchargeCleared();
                    return null;
                case QuestIds.ChEchoScout:
                    QuestService.NotifyMidEchoCleared();
                    return null;
                case QuestIds.ChSecondSignal:
                    QuestService.NotifySecondSignalHeard();
                    return null;
            }

            if (def.type == QuestType.Expedition)
                return AdvanceRegion(def.regionId, ExpeditionStageTarget(def));
            if (def.type == QuestType.Loop)
            {
                int need = Math.Max(1, def.loopTarget);
                int have = QuestRules.LoopCount(QuestService.State, def.questId);
                if (have < need)
                    QuestRules.AddLoopCount(QuestService.State, def.questId, need - have);
                QuestService.Save();
                return null;
            }

            if (def.type == QuestType.Ship && !QuestRules.ShipMeetsRegion(def.regionId))
                return "Ship gate is not met. This tool will not bypass ship upgrades.";
            if (!QuestRules.IsCompleteWhen(QuestService.State, def, Cards()))
                return "No official progress signal for " + def.questId + ".";
            return null;
        }

        private static void SatisfyFormationLayout()
        {
            var cards = Cards();
            if (cards == null || QuestRules.IsCompleteWhen(QuestService.State, QuestCatalog.Get(QuestIds.ChFormation), cards))
                return;

            GrantCharacterIfMissing(CharacterName.Cole);
            cards = Cards();
            if (QuestService.State?.flags != null)
            {
                QuestService.State.flags.formationLessonSeen = true;
                QuestService.Save();
            }

            string cole = null;
            string asra = null;
            foreach (var card in cards)
            {
                if (card == null) continue;
                if (cole == null && card.characterName == CharacterName.Cole)
                    cole = card.id;
                if (asra == null && card.characterName == CharacterName.Asra)
                    asra = card.id;
            }

            if (string.IsNullOrEmpty(cole))
                return;

            if (!string.IsNullOrEmpty(asra))
                Place(cards, asra, 0);
            Place(cards, cole, 3);

            // Official play sets these via NotifyColePlacedInBack after a formation battle hint.
            // Sandbox jump skips that fight, so stamp the same flags once the layout matches.
            if (QuestRules.MeetsFormationLayout(cards) && QuestService.State?.flags != null)
            {
                QuestService.State.flags.coleFrontAdjusted = true;
                QuestService.State.flags.chapterFormationReady = true;
                QuestService.Save();
            }
        }

        private static void GrantCharacterIfMissing(CharacterName name)
        {
            var cards = Cards();
            if (cards != null)
            {
                foreach (var card in cards)
                {
                    if (card != null && card.characterName == name)
                        return;
                }
            }

            var character = CharacterSkillController.GetCharacter(name);
            if (character == null || CardDataManager.Instance == null || CardListManager.Instance == null)
                return;
            var entity = CardDataManager.Instance.GetGachaCardEntity(
                character, false, CaptureDeterminism.StarterTierRng(name.ToString()));
            if (entity == null)
                return;
            CardListManager.Instance.AddCardEntity(entity);
        }

        private static void Place(IList<CardEntity> cards, string cardId, int slot)
        {
            var deck = DeckService.GetActiveCombatDeck();
            if (deck?.slotCardIds == null)
                return;
            for (int i = 0; i < deck.slotCardIds.Length; i++)
            {
                if (i != slot && deck.slotCardIds[i] == cardId)
                    DeckService.TryAssignToActiveCombat(i, "", cards);
            }

            if (deck.slotCardIds[slot] != cardId)
                DeckService.TryAssignToActiveCombat(slot, cardId, cards);
        }

        private static string AdvanceRegion(string regionId, int stageIndex)
        {
            if (string.IsNullOrEmpty(regionId))
                return "Region id is required.";
            WorldService.EnsureReady();
            var campaign = NodeCampaignCatalog.Get(regionId);
            if (campaign == null || campaign.StageCount <= 0 || RegionCatalog.Get(regionId) == null)
                return "Unknown region: " + regionId;
            if (stageIndex < 0 || stageIndex > campaign.StageCount)
                return "stage_index " + stageIndex + " is outside 0.." + campaign.StageCount + ".";

            int guard = 0;
            while (HighestCleared(regionId) < stageIndex && guard++ < 16)
            {
                int cleared = HighestCleared(regionId);
                var stage = campaign.stages[cleared];
                var encounterId = stage != null ? stage.encounterId : "";
                if (string.IsNullOrEmpty(encounterId))
                    return "Stage " + (cleared + 1) + " has no encounter.";
                var result = WorldService.RegisterBattleVictory(regionId, encounterId);
                if (!result.Success)
                    return string.IsNullOrEmpty(result.Message) ? "Victory was rejected." : result.Message;
                QuestService.NotifyRegionVictory(regionId);
                RewardService.GrantForRegionVictory(regionId, result);
                if (regionId == WorldConstants.OuterBeltId)
                    ChapterQuestService.NotifyOuterCleanupWon();
                else if (regionId == WorldConstants.MiningSpurId)
                    ChapterQuestService.NotifyMiningSpurWon();
                if (HighestCleared(regionId) <= cleared)
                    return "Stage did not advance for encounter " + encounterId + ".";
            }

            return HighestCleared(regionId) >= stageIndex
                ? null
                : "Stopped at stage " + HighestCleared(regionId) + ".";
        }

        private static int ExpeditionStageTarget(QuestDef def)
        {
            var campaign = NodeCampaignCatalog.Get(def.regionId);
            if (def.ring <= 1)
                return NodeCampaignCatalog.GatherIdleMinStage(campaign);
            if (def.ring == 2)
                return NodeCampaignCatalog.CombatIdleMinStage(campaign);
            return campaign?.StageCount ?? 1;
        }

        private static int HighestCleared(string regionId)
        {
            var runtime = WorldRules.FindRuntime(WorldService.State, regionId);
            return runtime != null ? runtime.highestClearedStage : 0;
        }

        private static string FindRegionForEncounter(string encounterId)
        {
            foreach (var region in RegionCatalog.All)
            {
                if (region == null) continue;
                if (region.mainEncounterId == encounterId || region.farmEncounterId == encounterId)
                    return region.regionId;
                var campaign = NodeCampaignCatalog.Get(region.regionId);
                if (campaign?.stages == null) continue;
                foreach (var stage in campaign.stages)
                {
                    if (stage != null && stage.encounterId == encounterId)
                        return region.regionId;
                }
            }

            // Midgame residual fights are not stage-bound; host under the frontier anchor.
            if (!string.IsNullOrEmpty(encounterId) && encounterId.Contains("mid_"))
                return WorldConstants.FrontierBossId;

            return null;
        }

        /// <summary>Resolve by questId or displayId (e.g. CH-11).</summary>
        private static QuestDef ResolveCatalogQuest(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            var byId = QuestCatalog.Get(raw);
            if (byId != null) return byId;
            foreach (var def in QuestCatalog.All)
            {
                if (def != null && string.Equals(def.displayId, raw, System.StringComparison.OrdinalIgnoreCase))
                    return def;
            }

            return null;
        }

        private static List<QuestDef> Ancestors(QuestDef target)
        {
            var seen = new HashSet<string>();
            var list = new List<QuestDef>();
            Walk(target);
            return list;

            void Walk(QuestDef def)
            {
                if (def?.dependsOn == null) return;
                foreach (var id in def.dependsOn)
                {
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    var dep = QuestCatalog.Get(id);
                    if (dep == null) continue;
                    Walk(dep);
                    list.Add(dep);
                }
            }
        }

        private static bool IsCurrent(QuestDef def, QuestView view)
        {
            if (def == null || view == null)
                return false;
            if (view.Status != QuestStatus.Active && view.Status != QuestStatus.Ready)
                return false;
            var state = QuestService.State;
            if (state == null) return false;
            switch (def.type)
            {
                case QuestType.Story:
                    return state.activeStoryId == def.questId;
                case QuestType.Onboarding:
                    return state.activeOnboardingId == def.questId;
                case QuestType.Loop:
                    return state.activeLoopIds != null && state.activeLoopIds.Contains(def.questId);
                default:
                    return true;
            }
        }

        private static QuestView FindView(QuestDef def)
        {
            if (def == null) return null;
            foreach (var view in QuestService.GetViews(def.type))
            {
                if (view?.Def != null && view.Def.questId == def.questId)
                    return view;
            }

            return null;
        }

        private static bool Claimed(string questId) =>
            QuestService.State?.claimedIds != null && QuestService.State.claimedIds.Contains(questId);

        private static List<string> ClaimedIds(List<QuestDef> defs)
        {
            var ids = new List<string>();
            if (defs == null) return ids;
            foreach (var def in defs)
            {
                if (def != null && Claimed(def.questId))
                    ids.Add(def.questId);
            }

            return ids;
        }

        private static object Describe(QuestView view)
        {
            if (view?.Def == null) return null;
            return new Dictionary<string, object>
            {
                ["questId"] = view.Def.questId,
                ["titleEn"] = view.Def.titleEn ?? "",
                ["titleZh"] = view.Def.titleZh ?? "",
                ["status"] = view.Status.ToString(),
                ["conditionsMet"] = QuestRules.IsCompleteWhen(QuestService.State, view.Def, Cards()),
                ["canClaim"] = view.CanClaim,
                ["hintEn"] = view.Def.hintEn ?? "",
                ["hintZh"] = view.Def.hintZh ?? ""
            };
        }

        private static List<object> FeatureRows()
        {
            var rows = new List<object>();
            foreach (var def in FeatureUnlockCatalog.All)
            {
                if (def == null || string.IsNullOrEmpty(def.featureId)) continue;
                rows.Add(new Dictionary<string, object>
                {
                    ["featureId"] = def.featureId,
                    ["navScreen"] = def.navScreen ?? "",
                    ["unlocked"] = FeatureUnlockService.IsFeatureUnlocked(def.featureId),
                    ["titleEn"] = def.titleEn ?? ""
                });
            }

            return rows;
        }

        private static Dictionary<string, object> DeckSnapshot(DataUtil data)
        {
            DeckService.EnsureLoaded(data, Cards());
            return new Dictionary<string, object>
            {
                ["deckId"] = DeckService.GetActiveCombatDeck()?.deckId ?? "",
                ["slots"] = CurrentSlots()
            };
        }

        private static string[] CurrentSlots()
        {
            var slots = DeckRules.BattleStations(DeckService.GetActiveCombatDeck());
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                    slots[i] = "";
            }

            return slots;
        }

        private static List<object> CardRows()
        {
            var rows = new List<object>();
            var cards = Cards();
            if (cards == null) return rows;
            foreach (var card in cards)
            {
                if (card == null) continue;
                rows.Add(new Dictionary<string, object>
                {
                    ["id"] = card.id ?? "",
                    ["name"] = card.characterName.ToString()
                });
            }

            return rows;
        }

        private static IList<CardEntity> Cards() => CardListManager.Instance?.cardEntities;

        private static CardEntity FindCard(IList<CardEntity> cards, string cardId)
        {
            if (cards == null) return null;
            foreach (var card in cards)
            {
                if (card != null && card.id == cardId)
                    return card;
            }

            return null;
        }

        private static string RequirePlay(out DataUtil data)
        {
            data = null;
            if (!Application.isPlaying)
                return "Not in Play Mode.";
            Application.runInBackground = true;
            data = DataUtil.Instance;
            if (data == null)
                return "DataUtil is not loaded.";
            return null;
        }

        private static string RequirePlayer(out DataUtil data)
        {
            var error = RequirePlay(out data);
            if (error != null) return error;
            if (data.currentPlayer == null || string.IsNullOrWhiteSpace(data.currentPlayer.playerID))
                return "No player loaded.";
            return null;
        }

        private static string RedirectSandbox(DataUtil data)
        {
            var sandbox = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", SandboxFolderName));
            Directory.CreateDirectory(sandbox);
            var field = typeof(DataUtil).GetField("savePath", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                return "DataUtil.savePath was not found.";
            field.SetValue(data, sandbox);
            var root = SaveRoot(data);
            if (!string.Equals(Path.GetFullPath(root ?? ""), sandbox, StringComparison.OrdinalIgnoreCase))
                return "Failed to redirect DataUtil.savePath.";
            if (IsOfficialSave(root))
                return "Sandbox path resolved inside the official saves directory.";
            return null;
        }

        private static string EnsureSandboxWrites(DataUtil data)
        {
            var error = RedirectSandbox(data);
            if (error != null)
                return error;
            var bound = BoundPlayerDirectory(data);
            if (string.IsNullOrEmpty(bound))
                return "No player save directory is bound.";
            if (IsOfficialSave(bound))
                return "Current player is bound to the official saves directory. Use gf_new_player first.";
            if (!IsSandbox(bound))
                return "Refusing to write outside the sandbox save folder.";
            return null;
        }

        private static string BoundPlayerDirectory(DataUtil data)
        {
            if (data == null) return "";
            var field = typeof(DataUtil).GetField("playerSavePath", BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(data) as string ?? "";
        }

        private static string SaveRoot(DataUtil data)
        {
            if (data == null) return "";
            var field = typeof(DataUtil).GetField("savePath", BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(data) as string ?? "";
        }

        public static bool IsOfficialSave(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var official = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "saves"));
            var full = Path.GetFullPath(path);
            return full.StartsWith(official, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsSandbox(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            return path.IndexOf(SandboxFolderName, StringComparison.OrdinalIgnoreCase) >= 0
                && !IsOfficialSave(path);
        }

        /// <summary>EditMode-safe: validate quest catalog refs, DAG, and reward reachability.</summary>
        public static GfDebugResult ValidateQuests()
        {
            var report = QuestCatalogValidator.Validate();
            var issues = new List<object>();
            foreach (var issue in report.Issues)
            {
                issues.Add(new Dictionary<string, object>
                {
                    ["code"] = issue.Code,
                    ["questId"] = issue.QuestId ?? "",
                    ["message"] = issue.Message
                });
            }

            var data = new Dictionary<string, object>
            {
                ["ok"] = report.Ok,
                ["issueCount"] = report.Issues.Count,
                ["issues"] = issues,
                ["markdown"] = report.ToMarkdown()
            };
            return report.Ok
                ? GfDebugResult.Ok("QuestCatalog validation passed.", data)
                : GfDebugResult.Fail("QuestCatalog validation failed (" + report.Issues.Count + ").", data);
        }

        /// <summary>EditMode-safe: validate economy sources/sinks and acquire tips.</summary>
        public static GfDebugResult ValidateEconomy()
        {
            var report = EconomyIntegrityValidator.Validate();
            var issues = new List<object>();
            foreach (var issue in report.Issues)
            {
                issues.Add(new Dictionary<string, object>
                {
                    ["code"] = issue.Code,
                    ["itemId"] = issue.ItemId ?? "",
                    ["message"] = issue.Message
                });
            }

            var data = new Dictionary<string, object>
            {
                ["ok"] = report.Ok,
                ["issueCount"] = report.Issues.Count,
                ["issues"] = issues,
                ["markdown"] = report.ToMarkdown()
            };
            return report.Ok
                ? GfDebugResult.Ok("Economy integrity passed.", data)
                : GfDebugResult.Fail("Economy integrity failed (" + report.Issues.Count + ").", data);
        }

        /// <summary>EditMode-safe: report catalog items that share the same icon key.</summary>
        public static GfDebugResult ValidateIcons()
        {
            var report = ItemIconShareRules.Analyze();
            var shared = new List<object>();
            foreach (var g in report.Shared)
            {
                shared.Add(new Dictionary<string, object>
                {
                    ["icon"] = g.IconKey,
                    ["itemIds"] = g.ItemIds,
                    ["count"] = g.ItemIds.Count
                });
            }

            var data = new Dictionary<string, object>
            {
                ["ok"] = report.Ok,
                ["itemCount"] = report.ItemCount,
                ["uniqueIconCount"] = report.UniqueIconCount,
                ["sharedGroupCount"] = report.Shared.Count,
                ["shared"] = shared,
                ["markdown"] = report.ToMarkdown()
            };
            return report.Ok
                ? GfDebugResult.Ok("Item icon share check passed.", data)
                : GfDebugResult.Fail("Shared icons detected (" + report.Shared.Count + " groups).", data);
        }

        /// <summary>EditMode-safe: ensure Locale assets cover project locale (no "No Locale" startup error).</summary>
        public static GfDebugResult ValidateLocales()
        {
            var report = LocaleIntegrityValidator.Validate();
            var issues = new List<object>();
            foreach (var issue in report.Issues)
            {
                issues.Add(new Dictionary<string, object>
                {
                    ["code"] = issue.Code,
                    ["message"] = issue.Message
                });
            }

            var data = new Dictionary<string, object>
            {
                ["ok"] = report.Ok,
                ["issueCount"] = report.Issues.Count,
                ["issues"] = issues,
                ["projectLocale"] = report.ProjectLocaleCode,
                ["selectedLocale"] = report.SelectedLocaleCode,
                ["locales"] = report.LocaleCodes,
                ["markdown"] = report.ToMarkdown()
            };
            return report.Ok
                ? GfDebugResult.Ok("Locale integrity passed.", data)
                : GfDebugResult.Fail("Locale integrity failed (" + report.Issues.Count + ").", data);
        }

        /// <summary>EditMode-safe: simulate early resource curve for N hours; writes CSV under Temp/gf-economy.</summary>
        public static GfDebugResult SimulateEconomy(int hours = 6)
        {
            var report = EconomySimulator.Run(hours);
            var dir = Path.Combine(Application.dataPath, "..", "Temp", "gf-economy");
            Directory.CreateDirectory(dir);
            var stamp = System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            var csvPath = Path.GetFullPath(Path.Combine(dir, "sim-" + stamp + ".csv"));
            var mdPath = Path.GetFullPath(Path.Combine(dir, "sim-" + stamp + ".md"));
            File.WriteAllText(csvPath, report.Csv);
            File.WriteAllText(mdPath, report.Markdown);
            return GfDebugResult.Ok("Economy simulation for " + hours + "h.", new Dictionary<string, object>
            {
                ["hours"] = hours,
                ["csvPath"] = csvPath,
                ["markdownPath"] = mdPath,
                ["markdown"] = report.Markdown,
                ["last"] = report.Samples.Count > 0 ? report.Samples[report.Samples.Count - 1] : null
            });
        }

        /// <summary>EditMode-safe: validate universe + Frontier VII map design contracts.</summary>
        public static GfDebugResult ValidateMap(int seed = 0)
        {
            var report = MapDesignValidator.Validate(seed);
            var issues = new List<object>();
            foreach (var issue in report.Issues)
            {
                issues.Add(new Dictionary<string, object>
                {
                    ["code"] = issue.Code,
                    ["targetId"] = issue.TargetId ?? "",
                    ["message"] = issue.Message
                });
            }

            var data = new Dictionary<string, object>
            {
                ["ok"] = report.Ok,
                ["seed"] = seed,
                ["issueCount"] = report.Issues.Count,
                ["issues"] = issues,
                ["markdown"] = report.ToMarkdown()
            };
            return report.Ok
                ? GfDebugResult.Ok("Map design validation passed.", data)
                : GfDebugResult.Fail("Map design validation failed (" + report.Issues.Count + ").", data);
        }

        /// <summary>
        /// EditMode-safe: write Markdown + universe/sector PNG overview under Temp/gf-map.
        /// </summary>
        public static GfDebugResult ReportMap(int seed = 0, int size = 900)
        {
            var overview = MapOverviewReport.Build(seed);
            var dir = Path.Combine(Application.dataPath, "..", "Temp", "gf-map");
            Directory.CreateDirectory(dir);
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            var prefix = "map-s" + overview.Seed + "-" + stamp;
            var mdPath = Path.GetFullPath(Path.Combine(dir, prefix + ".md"));
            var universePng = Path.GetFullPath(Path.Combine(dir, prefix + "-universe.png"));
            var sectorPng = Path.GetFullPath(Path.Combine(dir, prefix + "-sector.png"));
            File.WriteAllText(mdPath, overview.Markdown);
            MapOverviewPng.WriteUniversePng(overview, universePng, size);
            MapOverviewPng.WriteSectorPng(overview, sectorPng, size);
            return GfDebugResult.Ok(
                overview.ValidationOk ? "Map overview written." : "Map overview written (validation FAIL).",
                new Dictionary<string, object>
                {
                    ["ok"] = overview.ValidationOk,
                    ["seed"] = overview.Seed,
                    ["markdownPath"] = mdPath,
                    ["universePng"] = universePng,
                    ["sectorPng"] = sectorPng,
                    ["markdown"] = overview.Markdown
                });
        }

        /// <summary>
        /// EditMode-safe: batch-simulate battles. Empty encounter-id runs the chapter curve table.
        /// Writes CSV/Markdown under Temp/gf-battle.
        /// </summary>
        public static GfDebugResult SimulateBattle(string encounterId = "", int fights = 80, long seed = 42)
        {
            var dir = Path.Combine(Application.dataPath, "..", "Temp", "gf-battle");
            Directory.CreateDirectory(dir);
            var stamp = System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");

            if (string.IsNullOrWhiteSpace(encounterId))
            {
                var chapter = EncounterBattleSim.SimulateChapterCurve(Math.Max(20, fights), seed);
                var csvPath = Path.GetFullPath(Path.Combine(dir, "chapter-" + stamp + ".csv"));
                var mdPath = Path.GetFullPath(Path.Combine(dir, "chapter-" + stamp + ".md"));
                File.WriteAllText(csvPath, chapter.Csv);
                File.WriteAllText(mdPath, chapter.Markdown);
                return GfDebugResult.Ok(
                    chapter.TargetsOk ? "Chapter battle curve OK." : "Chapter battle curve needs tune.",
                    new Dictionary<string, object>
                    {
                        ["mode"] = "chapter",
                        ["targetsOk"] = chapter.TargetsOk,
                        ["csvPath"] = csvPath,
                        ["markdownPath"] = mdPath,
                        ["markdown"] = chapter.Markdown,
                        ["rowCount"] = chapter.Rows.Count
                    });
            }

            var batch = EncounterBattleSim.SimulateEncounter(encounterId.Trim(), fights, seed);
            var oneCsv = Path.GetFullPath(Path.Combine(dir, encounterId.Trim() + "-" + stamp + ".csv"));
            var oneMd = Path.GetFullPath(Path.Combine(dir, encounterId.Trim() + "-" + stamp + ".md"));
            File.WriteAllText(oneCsv, batch.Report.Csv);
            File.WriteAllText(oneMd, batch.Report.Markdown + "\n\nencounter=" + batch.EncounterId
                + " stage=" + batch.StageType
                + " rec=" + batch.RecommendedPower
                + " player=" + batch.PlayerPower);
            return GfDebugResult.Ok("Battle sim " + encounterId + " winRate="
                + (batch.Report.WinRate * 100f).ToString("0.0") + "%.",
                new Dictionary<string, object>
                {
                    ["mode"] = "encounter",
                    ["encounterId"] = batch.EncounterId,
                    ["stageType"] = batch.StageType.ToString(),
                    ["recommendedPower"] = batch.RecommendedPower,
                    ["playerPower"] = batch.PlayerPower,
                    ["winRate"] = batch.Report.WinRate,
                    ["avgRounds"] = batch.Report.AvgRounds,
                    ["csvPath"] = oneCsv,
                    ["markdownPath"] = oneMd,
                    ["markdown"] = batch.Report.Markdown
                });
        }
    }

    public sealed class GfDebugResult
    {
        public bool Success;
        public string Message;
        public object Data;

        public static GfDebugResult Ok(string message, object data = null) =>
            new GfDebugResult { Success = true, Message = message ?? "", Data = data };

        public static GfDebugResult Fail(string message, object data = null) =>
            new GfDebugResult { Success = false, Message = message ?? "", Data = data };
    }
}
