using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace Assets.Tests.EditMode
{
    public class ArtPassRulesTests
    {
        [Test]
        public void EnemyPortrait_UsesFactionPlates()
        {
            Assert.AreEqual(
                "enemy_outer_guard",
                EnemyPortraitRules.PortraitKey("Guard", false, null, "enc_outer_main", "outer_escort_guard"));
            Assert.AreEqual(
                "enemy_mining_raider",
                EnemyPortraitRules.PortraitKey("Raider", false, null, "enc_mining_s5", "mining_elite_spotter"));
            Assert.AreEqual(
                "enemy_rift_hunter",
                EnemyPortraitRules.PortraitKey("Hunter", false, null, "enc_rift_main", "rift_elite_mirror"));
            Assert.AreEqual(
                "enemy_boss",
                EnemyPortraitRules.PortraitKey("Guard", true, null, "enc_outer_boss", "outer_flagship"));
            Assert.AreEqual(
                "enemy_anchor_boss",
                EnemyPortraitRules.PortraitKey("Guard", true, null, "enc_frontier_boss", "frontier_anchor_core"));
            Assert.AreEqual(
                "enemy_mid_static",
                EnemyPortraitRules.PortraitKey("Guard", false, null, "enc_mid_static", "mid_static_pylon"));
            Assert.AreEqual(
                "enemy_mid_overcharge",
                EnemyPortraitRules.PortraitKey("Raider", false, null, "enc_mid_overcharge", "mid_overcharge_core"));
            Assert.AreEqual(
                "enemy_mid_echo",
                EnemyPortraitRules.PortraitKey("Hunter", false, null, "enc_mid_echo", "mid_echo_scout"));
        }

        [Test]
        public void CardArt_MapsArchetypes()
        {
            Assert.AreEqual("card_attack", CardArtRules.KeyForArchetypeName("Warrior"));
            Assert.AreEqual("card_attack", CardArtRules.KeyForArchetypeName("Assassin"));
            Assert.AreEqual("card_skill", CardArtRules.KeyForArchetypeName("Magician"));
            Assert.AreEqual("card_tech", CardArtRules.KeyForArchetypeName("Mechanician"));
            Assert.AreEqual("card_defense", CardArtRules.KeyForArchetypeName("Default"));
            Assert.AreEqual("attack", CardArtRules.RoleLabelForArchetypeName("Warrior"));
        }

        [Test]
        public void RegionBackground_MapsRegionsAndEncounters()
        {
            Assert.AreEqual("bg_outer", RegionBackgroundRules.KeyForRegion(WorldConstants.OuterBeltId));
            Assert.AreEqual("bg_mining", RegionBackgroundRules.KeyForRegion(WorldConstants.MiningSpurId));
            Assert.AreEqual("bg_convoy", RegionBackgroundRules.KeyForRegion(WorldConstants.ConvoyLaneId));
            Assert.AreEqual("bg_rift", RegionBackgroundRules.KeyForRegion(WorldConstants.QuantumRiftId));
            Assert.AreEqual("bg_abyss", RegionBackgroundRules.KeyForRegion(WorldConstants.AbyssalEdgeId));
            Assert.AreEqual("bg_anchor", RegionBackgroundRules.KeyForRegion(WorldConstants.FrontierBossId));
            Assert.AreEqual("bg_rift", RegionBackgroundRules.KeyForEncounter("enc_rift_s7"));
            Assert.AreEqual("bg_anchor", RegionBackgroundRules.KeyForEncounter("enc_mid_signal"));
        }

        [Test]
        public void EnemyCatalog_PortraitKeyFor_DelegatesToRules()
        {
            Assert.AreEqual(
                "enemy_convoy_hunter",
                EnemyCatalog.PortraitKeyFor("Hunter", false, null, "enc_convoy_main", "convoy_elite_cruiser"));
        }
    }
}
