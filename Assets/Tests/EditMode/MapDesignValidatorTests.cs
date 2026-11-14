using System.Linq;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class MapDesignValidatorTests
    {
        [SetUp]
        public void SetUp()
        {
            SectorMapCatalog.ResetCache();
            UniverseMapCatalog.ResetCache();
        }

        [Test]
        public void Validate_DefaultFrontierMap_Passes()
        {
            var report = MapDesignValidator.Validate(42);
            Assert.IsTrue(report.Ok, report.ToMarkdown());
        }

        [Test]
        public void SectorPois_CoverMeaningfulChoiceKinds()
        {
            var kinds = SectorMapCatalog.PointsOfInterest.Select(p => p.bodyType).ToHashSet();
            Assert.IsTrue(kinds.Contains(StellarBodyType.Shop));
            Assert.IsTrue(kinds.Contains(StellarBodyType.Belt));
            Assert.IsTrue(kinds.Contains(StellarBodyType.Event));
            Assert.IsTrue(kinds.Contains(StellarBodyType.Relic));
            Assert.IsTrue(kinds.Contains(StellarBodyType.Wormhole));
            Assert.IsTrue(kinds.Contains(StellarBodyType.Npc));
            Assert.GreaterOrEqual(SectorMapCatalog.PointsOfInterest.Count, 6);
        }

        [Test]
        public void MiningBeacon_RevealsResourceBeltPoi()
        {
            var world = WorldRules.CreateNewPlayerWorld();
            GridVisibility.SeedLaneGrid(world);
            Assert.IsFalse(GridVisibility.IsPoiOnMap(world, "poi_scrap_belt"));

            GridVisibility.MarkStableAndUnlockAdjacent(world, "body_mining_spur");
            Assert.IsTrue(GridVisibility.IsPoiOnMap(world, "poi_scrap_belt"));
            Assert.IsTrue(GridVisibility.IsPoiOnMap(world, "poi_mine_flare"));
        }

        [Test]
        public void OverviewReport_IsDeterministicForSeed()
        {
            var a = MapOverviewReport.Build(77);
            var b = MapOverviewReport.Build(77);
            Assert.AreEqual(a.Markdown, b.Markdown);
            Assert.AreEqual(a.UniversePoints.Count, b.UniversePoints.Count);
            Assert.IsTrue(a.ValidationOk, a.Markdown);
        }
    }
}
