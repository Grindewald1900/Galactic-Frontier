namespace Assets.Resources.Scripts.Quest.Domain
{
    public interface IQuestWorldQuery
    {
        bool QuestClaimed(string id); double Credits { get; } double PlayerLevel { get; } double IdlePendingCount { get; }
        double ItemCount(string defId); double ItemEquipped(string defId); double ShipLevel { get; } double ModuleLevel(string moduleId); double ModuleSum { get; }
        bool ShipMeetsRegion(string regionId); double RegionStage(string r); double RegionStageCount(string r); bool RegionBeacon(string r); bool RegionCanChallenge(string r);
        bool GatherUnlocked(string r); bool FarmUnlocked(string r); double RegionClearCount(string r); double BodyState(string bodyId); bool OnMap(string id); double LaneTier(string laneId); double LanesStable { get; }
        double BodiesAtLeast(int state); bool ChartOwned { get; } double ExploreProgress { get; } bool LineBuilt(string lineId); double LineTier(string lineId); double LinesBuilt { get; } double LineMaxTier { get; }
        bool DeckHasMember { get; } double DecksUnlocked { get; } bool DeckHasCharacter(string name); bool OwnsCharacter(string name); bool AsraFront { get; } bool ColeBack { get; } bool FeatureUnlocked(string featId);
    }
}
