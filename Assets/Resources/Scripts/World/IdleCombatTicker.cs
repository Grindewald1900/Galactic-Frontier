using System;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Inventory;
using Assets.Resources.Scripts.Onboarding;
using Assets.Resources.Scripts.Progression;
using Assets.Resources.Scripts.Progression.Domain;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Utils.Save;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.World
{
        /// <summary>Online settlement for AutoCombat, Gather, and craft cycles (P2+P3).
        /// AutoCombat continues on MainScene while the player uses Nexus; challenge is blocked until Stop.</summary>
        public sealed class IdleEconomyTicker : MonoBehaviour
    {
        public static IdleEconomyTicker Instance { get; private set; }

        private float seenAcc;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void Update()
        {
            if (!DeckService.IsLoaded)
                return;

            IdleSettlementService.EnsureLoaded();
            seenAcc += Time.unscaledDeltaTime;
            if (seenAcc >= 30f)
            {
                seenAcc = 0f;
                IdleSettlementService.TickOnlineSeen();
                IdleSettlementService.Save();
            }

            var cards = CardListManager.Instance?.cardEntities;

            // Manual craft is fleet-free and must settle even when no deck is busy.
            ProductionService.SettleManualOnline();

            // Automated production lines settle every tick (they manage their own occupancy + timing,
            // so this must run even when no deck is otherwise busy).
            ProductionLineService.SettleOnline(cards);

            var busy = DeckService.GetBusyDecks();
            if (busy == null || busy.Count == 0)
                return;

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var deck in busy)
            {
                if (deck?.action == null) continue;
                if (deck.action.status != DeckActionStatus.Running) continue;
                var cycle = Math.Max(1, (int)Math.Round(ProductionService.ResolveJobCycleSeconds(deck, cards)));
                var last = deck.action.lastSettledAtUtc > 0 ? deck.action.lastSettledAtUtc : now;
                if (now - last < cycle) continue;

                if (deck.action.actionType == DeckActionType.AutoCombat)
                {
                    // Live round sim owns farm XP while a background AutoCombat session is active.
                    if (Assets.Resources.Scripts.Battle.BackgroundBattleHost.IsHandlingAutoCombat)
                        continue;
                    TickFarm(deck);
                }
                else if (deck.action.actionType == DeckActionType.Gather)
                    TickGather(deck);
                else if (deck.action.actionType == DeckActionType.Train)
                    TickTraining(deck);
                else if (deck.action.actionType == DeckActionType.Process
                         || deck.action.actionType == DeckActionType.Manufacture)
                {
                    ProductionService.TrySettleCraftCycle(deck, cards);
                }
            }
        }

        private void TickFarm(DeckEntity deck)
        {
            var regionId = deck.action.targetId;
            if (string.IsNullOrEmpty(regionId) || !WorldService.IsFarmUnlocked(regionId))
            {
                DeckService.TryStop(deck.deckId);
                return;
            }

            if (Economy.DurabilityService.HasCriticalBrokenEquipped())
            {
                ActionScheduler.TryPauseBlock(
                    DeckService.State, deck.deckId, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                DeckService.Save();
                return;
            }

            var cards = CardListManager.Instance?.cardEntities;
            var members = DeckService.GetOrderedMembers(deck.deckId, cards);
            float playerPower = 0f;
            var maxWear = false;
            foreach (var m in members)
            {
                if (m == null) continue;
                playerPower += m.power;
                if (m.farmWear >= WorldConstants.FarmWearPauseThreshold)
                    maxWear = true;
            }

            if (maxWear || members.Count == 0)
            {
                ActionScheduler.TryPauseAtCap(
                    DeckService.State, deck.deckId, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                DeckService.Save();
                return;
            }

            var region = RegionCatalog.Get(regionId);
            var encounter = EncounterCatalog.Get(region?.farmEncounterId ?? "");
            float enemyPower = FarmCombatResolver.EstimateEncounterPower(encounter);
            Debug.Log(
                $"[FARM] encounter={encounter?.encounterId} enemyPower={enemyPower:0} " +
                $"playerPower={playerPower:0}");
            long seed = unchecked(regionId.GetHashCode() * 9176L ^ DateTime.UtcNow.Ticks);
            var result = FarmCombatResolver.Resolve(
                playerPower, enemyPower, encounter?.lootScrap ?? WorldConstants.FarmLootQuantity, seed);

            foreach (var m in members)
            {
                if (m == null) continue;
                m.farmWear += WorldConstants.FarmWearPerCycle;
            }

            if (result.Victory)
            {
                Economy.DurabilityService.ApplyCombatWearToEquipped(cards);
                var grant = RewardService.GrantForFarmCycle(regionId, unchecked((int)seed));
                if (!grant.Success && result.LootScrap > 0)
                    GrantScrap(result.LootScrap);
                QuestService.NotifyFarmVictory(regionId);
            }

            ProgressionService.BeginGrant();
            ProgressionService.GrantCombatToParty(
                members, null, ProgressionCatalog.FarmCombatXpPerCycle, regionId);
            ProgressionService.GrantCommander(ProgressionCatalog.CommanderFarmXp);
            ProgressionService.EndGrant(presentUi: false);

            deck.action.lastSettledAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            WorldService.MarkFarmTick(regionId);
            DataUtil.Instance?.SaveCardData(cards);
            DeckService.Save();
        }

        private void TickGather(DeckEntity deck)
        {
            var node = GatherNodeCatalog.Get(deck.action.targetId);
            if (node == null)
            {
                DeckService.TryStop(deck.deckId);
                return;
            }

            Economy.IdleSettlementService.EnsureLoaded();

            // Output is banked on the job rather than dropped into the warehouse, so the player
            // collects it from Explore and sees exactly what the run produced.
            if (Economy.IdleSettlementService.IsGatherBankFull
                || Economy.DurabilityService.HasCriticalBrokenEquipped())
            {
                ActionScheduler.TryPauseBlock(
                    DeckService.State, deck.deckId, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                DeckService.Save();
                return;
            }

            Economy.IdleSettlementService.BankGather(node.outputDefId, node.outputQuality, node.outputQty);
            Economy.DurabilityService.ApplyGatherWear(node.riskLevel);
            var cards = CardListManager.Instance?.cardEntities;
            var members = DeckService.GetOrderedMembers(deck.deckId, cards);
            ProgressionService.BeginGrant();
            ProgressionService.GrantProfessionToParty(
                members, ProfessionSkill.Gather, node.requiredSkillLevel, Math.Max(1, node.cycleSeconds));
            if (node.riskLevel >= 2)
                ProgressionService.GrantCombatToParty(members, null, ProgressionCatalog.DangerousGatherCombatXp);
            ProgressionService.GrantCommander(ProgressionCatalog.CommanderGatherXp);
            ProgressionService.EndGrant(presentUi: false);
            deck.action.lastSettledAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            DeckService.Save();
            QuestService.NotifyGatherCycle(node.nodeId);
            Debug.Log($"[GATHER] {node.nodeId} +{node.outputQty} {node.outputDefId}");
        }

        private void TickTraining(DeckEntity deck)
        {
            var regionId = deck?.action?.targetId ?? "";
            if (string.IsNullOrEmpty(regionId) || !WorldService.IsFarmUnlocked(regionId))
            {
                DeckService.TryStop(deck.deckId);
                return;
            }

            var cards = CardListManager.Instance?.cardEntities;
            var members = DeckService.GetOrderedMembers(deck.deckId, cards);
            if (members.Count == 0 || deck.trainingCardIds == null || deck.trainingCardIds.Count == 0)
            {
                ActionScheduler.TryPauseAtCap(
                    DeckService.State, deck.deckId, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                DeckService.Save();
                return;
            }

            var trainees = new System.Collections.Generic.List<CardEntity>();
            foreach (var id in deck.trainingCardIds)
            {
                foreach (var card in cards ?? new System.Collections.Generic.List<CardEntity>())
                {
                    if (card != null && card.id == id)
                    {
                        trainees.Add(card);
                        break;
                    }
                }
            }

            // Training is deliberately not routed through FarmCombatResolver or BackgroundBattleHost.
            ProgressionService.BeginGrant();
            ProgressionService.GrantCombatToParty(
                members, null, ProgressionCatalog.FarmCombatXpPerCycle, regionId);
            ProgressionService.GrantCombatToParty(
                trainees, null,
                ProgressionCatalog.FarmCombatXpPerCycle * OfflineXpRules.TrainingShare,
                regionId);
            ProgressionService.EndGrant(presentUi: false);
            deck.action.lastSettledAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            DataUtil.Instance?.SaveCardData(cards);
            DeckService.Save();
        }

        private static void GrantScrap(int qty)
        {
            if (qty <= 0) return;
            var created = Economy.ItemFactory.FromDef(EconomyConstants.ScrapDefId, qty, EconomyConstants.DefaultQuality);
            Economy.ProductionService.TryAddLocal(created);
        }
    }
}
