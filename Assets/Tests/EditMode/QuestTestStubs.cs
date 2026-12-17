using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;

namespace GalacticFrontier.Tests.EditMode
{
    public sealed class FakeQuestWorld : IQuestWorldQuery
    {
        public readonly HashSet<string> Claimed = new HashSet<string>();
        public readonly Dictionary<string, double> Items = new Dictionary<string, double>();
        public readonly Dictionary<string, double> Equipped = new Dictionary<string, double>();
        public readonly Dictionary<string, double> Modules = new Dictionary<string, double>();
        public readonly Dictionary<string, double> RegionStages = new Dictionary<string, double>();
        public readonly Dictionary<string, double> RegionStageCounts = new Dictionary<string, double>();
        public readonly Dictionary<string, double> RegionClears = new Dictionary<string, double>();
        public readonly HashSet<string> Beacons = new HashSet<string>();
        public readonly HashSet<string> Challenges = new HashSet<string>();
        public readonly HashSet<string> GatherNodes = new HashSet<string>();
        public readonly HashSet<string> FarmRegions = new HashSet<string>();
        public readonly Dictionary<string, double> Bodies = new Dictionary<string, double>();
        public readonly HashSet<string> OnMapIds = new HashSet<string>();
        public readonly Dictionary<string, double> Lanes = new Dictionary<string, double>();
        public readonly HashSet<string> BuiltLines = new HashSet<string>();
        public readonly Dictionary<string, double> LineTiers = new Dictionary<string, double>();
        public readonly HashSet<string> Characters = new HashSet<string>();
        public readonly HashSet<string> Owned = new HashSet<string>();
        public readonly HashSet<string> Features = new HashSet<string>();
        public readonly HashSet<string> MeetRegions = new HashSet<string>();

        public double Credits { get; set; }
        public double PlayerLevel { get; set; }
        public double IdlePendingCount { get; set; }
        public double ShipLevel { get; set; }
        public double ModuleSum { get; set; }
        public double LanesStable { get; set; }
        public bool ChartOwned { get; set; }
        public double ExploreProgress { get; set; }
        public double LinesBuilt => BuiltLines.Count;
        public double LineMaxTier { get; set; }
        public bool DeckHasMember { get; set; }
        public double DecksUnlocked { get; set; }
        public bool AsraFront { get; set; }
        public bool ColeBack { get; set; }

        public bool QuestClaimed(string id) => Claimed.Contains(id ?? "");
        public double ItemCount(string defId) => Get(Items, defId);
        public double ItemEquipped(string defId) => Get(Equipped, defId);
        public double ModuleLevel(string moduleId) => Get(Modules, moduleId);
        public bool ShipMeetsRegion(string regionId) => MeetRegions.Contains(regionId ?? "");
        public double RegionStage(string r) => Get(RegionStages, r);
        public double RegionStageCount(string r) => Get(RegionStageCounts, r);
        public bool RegionBeacon(string r) => Beacons.Contains(r ?? "");
        public bool RegionCanChallenge(string r) => Challenges.Contains(r ?? "");
        public bool GatherUnlocked(string r) => GatherNodes.Contains(r ?? "");
        public bool FarmUnlocked(string r) => FarmRegions.Contains(r ?? "");
        public double RegionClearCount(string r) => Get(RegionClears, r);
        public double BodyState(string bodyId) => Get(Bodies, bodyId);
        public bool OnMap(string id) => OnMapIds.Contains(id ?? "");
        public double LaneTier(string laneId) => Get(Lanes, laneId);
        public double BodiesAtLeast(int state)
        {
            int n = 0;
            foreach (var kv in Bodies) if (kv.Value >= state) n++;
            return n;
        }
        public bool LineBuilt(string lineId) => BuiltLines.Contains(lineId ?? "");
        public double LineTier(string lineId) => Get(LineTiers, lineId);
        public bool DeckHasCharacter(string name) => Characters.Contains(name ?? "");
        public bool OwnsCharacter(string name) => Owned.Contains(name ?? "");
        public bool FeatureUnlocked(string featId) => Features.Contains(featId ?? "");

        private static double Get(Dictionary<string, double> map, string key) =>
            key != null && map.TryGetValue(key, out var v) ? v : 0;
    }
}
