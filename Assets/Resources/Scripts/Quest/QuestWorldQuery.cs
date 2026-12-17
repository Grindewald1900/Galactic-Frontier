using System;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Market;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Unlock;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.World;
using Assets.Resources.Scripts.World.Domain;

namespace Assets.Resources.Scripts.Quest
{
    /// <summary>Live <see cref="IQuestWorldQuery"/> over runtime services. Defensive: missing services → 0 / false.</summary>
    public sealed class QuestWorldQuery : IQuestWorldQuery
    {
        public static readonly QuestWorldQuery Instance = new QuestWorldQuery();

        public bool QuestClaimed(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id) || !QuestServiceV2.IsLoaded) return false;
                var rec = QuestBoardRules.FindRecord(QuestServiceV2.State, id);
                return rec != null && (QuestLifecycle)rec.status == QuestLifecycle.Claimed;
            }
            catch { return false; }
        }

        public double Credits
        {
            get { try { return CurrencyService.Credits; } catch { return 0; } }
        }

        public double PlayerLevel
        {
            get
            {
                try { return Math.Max(1, DataUtil.Instance?.currentPlayer?.level ?? 1); }
                catch { return 1; }
            }
        }

        public double IdlePendingCount
        {
            get { try { return IdleSettlementService.PendingCount; } catch { return 0; } }
        }

        public double ItemCount(string defId)
        {
            try { return QuestRules.CountItem(defId); }
            catch { return 0; }
        }

        public double ItemEquipped(string defId)
        {
            try
            {
                if (string.IsNullOrEmpty(defId)) return 0;
                var items = ProductionService.GetLocalItems();
                if (items == null) return 0;
                int n = 0;
                foreach (var it in items)
                {
                    if (it == null) continue;
                    if (!string.Equals(it.itemDefId, defId, StringComparison.Ordinal)) continue;
                    if (!string.IsNullOrEmpty(it.equippedToCardId))
                        n += Math.Max(1, it.quantity);
                }
                return n;
            }
            catch { return 0; }
        }

        public double ShipLevel
        {
            get
            {
                try
                {
                    ShipService.EnsureReady();
                    return ShipService.State != null ? Math.Max(1, ShipService.State.level) : 1;
                }
                catch { return 1; }
            }
        }

        public double ModuleLevel(string moduleId)
        {
            try
            {
                ShipService.EnsureReady();
                return ShipService.GetModuleLevel(moduleId);
            }
            catch { return 0; }
        }

        public double ModuleSum
        {
            get { try { return QuestRules.ShipModuleLevelSum(); } catch { return 0; } }
        }

        public bool ShipMeetsRegion(string regionId)
        {
            try { return QuestRules.ShipMeetsRegion(regionId); }
            catch { return false; }
        }

        public double RegionStage(string r)
        {
            try
            {
                WorldService.EnsureReady();
                var rt = WorldRules.FindRuntime(WorldService.State, r);
                return rt?.highestClearedStage ?? 0;
            }
            catch { return 0; }
        }

        public double RegionStageCount(string r)
        {
            try
            {
                var campaign = NodeCampaignCatalog.Get(r);
                return campaign?.StageCount ?? 0;
            }
            catch { return 0; }
        }

        public bool RegionBeacon(string r)
        {
            try { return QuestRules.BeaconRestored(r); }
            catch { return false; }
        }

        public bool RegionCanChallenge(string r)
        {
            try { return QuestRules.CanChallenge(r); }
            catch { return false; }
        }

        public bool GatherUnlocked(string r)
        {
            try { return WorldService.IsGatherUnlocked(r); }
            catch { return false; }
        }

        public bool FarmUnlocked(string r)
        {
            try { return WorldService.IsFarmUnlocked(r); }
            catch { return false; }
        }

        public double RegionClearCount(string r)
        {
            try
            {
                WorldService.EnsureReady();
                var rt = WorldRules.FindRuntime(WorldService.State, r);
                return rt?.clearCount ?? 0;
            }
            catch { return 0; }
        }

        public double BodyState(string bodyId)
        {
            try
            {
                GridService.EnsureReady();
                return (int)GridService.GetState(bodyId);
            }
            catch { return 0; }
        }

        public bool OnMap(string id)
        {
            try { return GridService.IsBodyOnMap(id); }
            catch { return false; }
        }

        public double LaneTier(string laneId)
        {
            try
            {
                GridService.EnsureReady();
                return (int)GridService.GetEdgeTier(laneId);
            }
            catch { return 0; }
        }

        public double LanesStable
        {
            get
            {
                try
                {
                    WorldService.EnsureReady();
                    var edges = WorldService.State?.gridEdges;
                    if (edges == null) return 0;
                    int n = 0;
                    foreach (var e in edges)
                    {
                        if (e != null && e.tier == GridEdgeTier.Stable)
                            n++;
                    }
                    return n;
                }
                catch { return 0; }
            }
        }

        public double BodiesAtLeast(int state)
        {
            try
            {
                WorldService.EnsureReady();
                var nodes = WorldService.State?.gridNodes;
                if (nodes == null) return 0;
                int n = 0;
                foreach (var node in nodes)
                {
                    if (node != null && (int)node.state >= state)
                        n++;
                }
                return n;
            }
            catch { return 0; }
        }

        public bool ChartOwned
        {
            get { try { return GridService.HasChart(); } catch { return false; } }
        }

        public double ExploreProgress
        {
            get
            {
                try
                {
                    WorldService.EnsureReady();
                    return WorldService.State?.explorationProgress ?? 0;
                }
                catch { return 0; }
            }
        }

        public bool LineBuilt(string lineId)
        {
            try
            {
                ProductionLineService.EnsureLoaded();
                foreach (var line in ProductionLineService.Lines)
                {
                    if (line != null && line.built && line.lineId == lineId)
                        return true;
                }
                return false;
            }
            catch { return false; }
        }

        public double LineTier(string lineId)
        {
            try
            {
                ProductionLineService.EnsureLoaded();
                foreach (var line in ProductionLineService.Lines)
                {
                    if (line != null && line.built && line.lineId == lineId)
                        return line.tier;
                }
                return 0;
            }
            catch { return 0; }
        }

        public double LinesBuilt
        {
            get
            {
                try
                {
                    ProductionLineService.EnsureLoaded();
                    int n = 0;
                    foreach (var line in ProductionLineService.Lines)
                    {
                        if (line != null && line.built) n++;
                    }
                    return n;
                }
                catch { return 0; }
            }
        }

        public double LineMaxTier
        {
            get
            {
                try
                {
                    ProductionLineService.EnsureLoaded();
                    int max = 0;
                    foreach (var line in ProductionLineService.Lines)
                    {
                        if (line != null && line.built && line.tier > max)
                            max = line.tier;
                    }
                    return max;
                }
                catch { return 0; }
            }
        }

        public bool DeckHasMember
        {
            get { try { return QuestRules.HasFormationMember(); } catch { return false; } }
        }

        public double DecksUnlocked
        {
            get
            {
                try
                {
                    DeckService.EnsureReady();
                    int n = 0;
                    foreach (var deck in DeckService.GetDecks())
                    {
                        if (deck != null && deck.unlocked) n++;
                    }
                    return n;
                }
                catch { return 0; }
            }
        }

        public bool DeckHasCharacter(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(name) || !DeckService.IsLoaded) return false;
                var cards = CardListManager.Instance?.cardEntities;
                var deck = DeckService.GetActiveCombatDeck();
                if (deck?.slotCardIds == null) return false;
                foreach (var id in deck.slotCardIds)
                {
                    if (string.IsNullOrEmpty(id) || cards == null) continue;
                    foreach (var c in cards)
                    {
                        if (c != null && c.id == id && string.Equals(c.characterName.ToString(), name, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                return false;
            }
            catch { return false; }
        }

        public bool OwnsCharacter(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(name)) return false;
                var cards = CardListManager.Instance?.cardEntities;
                if (cards == null) return false;
                foreach (var c in cards)
                {
                    if (c != null && string.Equals(c.characterName.ToString(), name, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }
            catch { return false; }
        }

        public bool AsraFront
        {
            get
            {
                try { return QuestRules.AsraInFrontRow(CardListManager.Instance?.cardEntities); }
                catch { return false; }
            }
        }

        public bool ColeBack
        {
            get
            {
                try { return QuestRules.ColeInBackRow(CardListManager.Instance?.cardEntities); }
                catch { return false; }
            }
        }

        public bool FeatureUnlocked(string featId)
        {
            try { return FeatureUnlockService.IsFeatureUnlocked(featId); }
            catch { return false; }
        }
    }
}
