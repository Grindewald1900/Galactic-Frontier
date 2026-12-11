using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Inventory;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World.Domain;

namespace Assets.Resources.Scripts.Economy
{
    /// <summary>Runtime bridge for the phase-2 domain rules and the player save/inventory/UI.</summary>
    public static class EquipmentV2Service
    {
        public static EquipmentSaveSection State { get; private set; }
        private static bool loaded;
        private static bool dirty;

        static EquipmentV2Service()
        {
            EquipmentXpHook.CardCombatXp += OnCardCombatXp;
        }

        public static void EnsureLoaded()
        {
            EquipmentV2RuntimeLoader.EnsureLoaded();
            if (loaded) return;
            var data = DataUtil.Instance;
            if (data == null || data.currentPlayer == null) return;
            State = data.LoadEquipmentV2() ?? new EquipmentSaveSection();
            State.instances ??= new List<EquipInstanceV2>();
            State.learnedBlueprints ??= new List<string>();
            State.blueprintFragments ??= new List<ItemCost>();
            State.unlockedNpcIds ??= new List<string>();
            State.clearedBossIds ??= new List<string>();
            foreach (var instance in State.instances) EquipmentV2Rules.Normalize(instance);
            EquipmentV2RuntimeState.Instances = State.instances;
            EquipmentV2RuntimeState.ArchetypeForCard = ArchetypeForCard;
            loaded = true;
            if (!FileExistsForCurrentSave(data))
            {
                dirty = true;
                Save();
            }
        }

        public static void Save()
        {
            if (!loaded || DataUtil.Instance == null || State == null || !dirty) return;
            if (DataUtil.Instance.SaveEquipmentV2(State)) dirty = false;
        }

        public static bool IsNpcUnlocked(string npcId)
        {
            EnsureLoaded();
            return State != null && !string.IsNullOrEmpty(npcId) && State.unlockedNpcIds.Contains(npcId);
        }

        public static IReadOnlyList<string> UnlockedNpcIds()
        {
            EnsureLoaded();
            return State?.unlockedNpcIds ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        public static string BlueprintHint(string outputItemDefId) =>
            EquipmentV2Rules.CanCraft(outputItemDefId, State) ? "" : "blueprint_required";

        private static void OnCardCombatXp(string cardId, float xp)
        {
            EnsureLoaded();
            if (State == null) return;
            if (EquipmentV2Rules.GrantCombatXp(cardId, xp, State.instances) > 0f) dirty = true;
        }

        public static DropGrant GrantIdleCycle(int seed)
        {
            EnsureLoaded();
            var d = EquipmentV2Rules.RollIdleCycle(seed);
            return Grant(d, "idle_cycle");
        }

        public static DropGrant GrantElite(string encounterId, int seed)
        {
            EnsureLoaded();
            return Grant(EquipmentV2DropRules.RollElite(seed), encounterId);
        }

        public static DropGrant GrantBoss(string encounterId, int seed)
        {
            EnsureLoaded();
            return Grant(EquipmentV2DropRules.RollBoss(encounterId, seed, State), encounterId);
        }

        public sealed class DropGrant
        {
            public string EquipmentId = "";
            public string FragmentId = "";
            public bool Pending;
            public bool HasAny => !string.IsNullOrEmpty(EquipmentId) || !string.IsNullOrEmpty(FragmentId);
            public string Summary => HasAny
                ? (EquipmentId ?? "") + (string.IsNullOrEmpty(FragmentId) ? "" : ", " + FragmentId)
                : "";
        }

        private static DropGrant Grant(EquipmentV2Rules.IdleDrop drop, string source)
        {
            var result = new DropGrant { EquipmentId = drop.equipDefId ?? "", FragmentId = drop.fragmentId ?? "" };
            if (State == null) return result;
            if (!string.IsNullOrEmpty(drop.equipDefId))
            {
                var item = ItemFactory.FromDef(drop.equipDefId, 1, EconomyConstants.DefaultQuality);
                var instance = State.instances.Find(x => x != null && x.instanceId == item.itemInstanceId);
                if (instance == null)
                {
                    instance = new EquipInstanceV2
                    {
                        instanceId = item.itemInstanceId,
                        itemDefId = drop.equipDefId,
                        rarity = drop.rarity,
                        quality = item.quality,
                        level = 1,
                        durability = item.durability
                    };
                    State.instances.Add(instance);
                }
                result.Pending = !ProductionService.TryAddLocal(item);
                if (result.Pending)
                    IdleSettlementService.EnqueuePending(drop.equipDefId, 1, item.quality, source);
            }
            if (!string.IsNullOrEmpty(drop.fragmentId))
            {
                EquipmentV2Rules.AddFragments(State, drop.fragmentId, 1);
                if (ProductionService.TryAddLocal(ItemFactory.FromDef(drop.fragmentId, 1, EconomyConstants.DefaultQuality)) == false)
                    IdleSettlementService.EnqueuePending(drop.fragmentId, 1, EconomyConstants.DefaultQuality, source);
            }
            dirty = true;
            Save();
            return result;
        }

        private static string ArchetypeForCard(string cardId)
        {
            foreach (var card in CardListManager.Instance?.cardEntities ?? new List<CardEntity>())
                if (card != null && card.id == cardId) return card.archetype.ToString();
            return "";
        }

        private static bool FileExistsForCurrentSave(DataUtil data) =>
            data.ReadEquipmentV2FromDirectory(data.GetPlayerSavePath(data.currentPlayer.playerID)) != null;
    }
}
