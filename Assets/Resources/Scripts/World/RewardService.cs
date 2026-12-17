using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.World
{
    /// <summary>Grants region FirstClear / Repeat / Farm loot into warehouse or pending.</summary>
    public static class RewardService
    {
        public sealed class GrantResult
        {
            public bool Success = true;
            public string TableId = "";
            public int CreditsGranted;
            public int ItemsGranted;
            public int ItemsPending;
            public string Message = "";
            public string EquipmentDropId = "";
            public string BlueprintFragmentId = "";
        }

        public static GrantResult GrantForRegionVictory(string regionId, bool wasFirstClear)
        {
            return GrantForRegionVictory(regionId, new WorldCommandResult { WasFirstClear = wasFirstClear });
        }

        public static GrantResult GrantForRegionVictory(string regionId, WorldCommandResult victory)
        {
            var cfg = RegionCatalog.Get(regionId);
            if (cfg == null)
                return new GrantResult { Success = false, Message = "Unknown region." };

            if (victory != null && victory.WasFirstClear)
                return AddEncounterDrop(GrantTable(cfg.firstClearRewardId, preferPending: false), victory, 101);

            if (victory != null && victory.WasStageFirstClear && !string.IsNullOrEmpty(victory.StageRewardTableId))
                return AddEncounterDrop(GrantTable(victory.StageRewardTableId, preferPending: false), victory, 103);

            if (WorldService.IsLoaded && WorldRules.IsRegionBeaconRestored(WorldService.State, regionId))
                return AddEncounterDrop(GrantTable(cfg.repeatClearRewardId, preferPending: false), victory, 107);

            return new GrantResult { Success = true, Message = "No campaign reward." };
        }

        public static GrantResult GrantForFarmCycle(string regionId)
            => GrantForFarmCycle(regionId, Environment.TickCount);

        public static GrantResult GrantForFarmCycle(string regionId, int seed)
        {
            var cfg = RegionCatalog.Get(regionId);
            if (cfg == null)
                return new GrantResult { Success = false, Message = "Unknown region." };

            var result = GrantTable(cfg.farmRewardId, preferPending: false);
            var drop = EquipmentV2Service.GrantIdleCycle(seed);
            return AddDrop(result, drop);
        }

        private static GrantResult AddEncounterDrop(GrantResult result, WorldCommandResult victory, int salt)
        {
            if (victory == null || string.IsNullOrEmpty(victory.EncounterId)) return result;
            var stage = EnemyTierRules.InferStageType(EncounterCatalog.Get(victory.EncounterId));
            var seed = unchecked(victory.EncounterId.GetHashCode() ^ salt ^ Environment.TickCount);
            var drop = stage == BattleStageType.Boss
                ? EquipmentV2Service.GrantBoss(victory.EncounterId, seed)
                : stage == BattleStageType.Elite
                    ? EquipmentV2Service.GrantElite(victory.EncounterId, seed)
                    : null;
            return AddDrop(result, drop);
        }

        private static GrantResult AddDrop(GrantResult result, EquipmentV2Service.DropGrant drop)
        {
            if (result == null || drop == null || !drop.HasAny) return result;
            result.EquipmentDropId = drop.EquipmentId;
            result.BlueprintFragmentId = drop.FragmentId;
            result.ItemsGranted++;
            var feedback = Assets.Resources.Scripts.UI.Nexus.UiText.EquipmentDropFeedback(drop.Summary);
            result.Message = string.IsNullOrEmpty(result.Message)
                ? feedback
                : result.Message + " " + feedback;
            return result;
        }

        public static GrantResult GrantTable(string tableId, bool preferPending, int? seed = null)
        {
            var result = new GrantResult { TableId = tableId ?? "" };
            var table = RewardCatalog.Get(tableId);
            if (table == null)
            {
                result.Success = false;
                result.Message = "Missing reward table: " + tableId;
                return result;
            }

            var rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random(Environment.TickCount);
            var grants = RewardRules.Resolve(table, rng);
            IdleSettlementService.EnsureLoaded();

            foreach (var grant in grants)
            {
                if (grant == null) continue;
                if (grant.IsCredit)
                {
                    CurrencyService.AddCredits(grant.quantity);
                    result.CreditsGranted += grant.quantity;
                    continue;
                }

                var item = ItemFactory.FromDef(grant.itemDefId, grant.quantity, grant.quality);
                if (preferPending || !ProductionService.TryAddLocal(item))
                {
                    IdleSettlementService.EnqueuePending(
                        grant.itemDefId, grant.quantity, grant.quality, "region_reward");
                    result.ItemsPending++;
                }
                else
                {
                    result.ItemsGranted++;
                }
            }

            IdleSettlementService.Save();
            Debug.Log(
                $"[REWARD] table={tableId} credits={result.CreditsGranted} items={result.ItemsGranted} pending={result.ItemsPending}");
            return result;
        }
    }
}
