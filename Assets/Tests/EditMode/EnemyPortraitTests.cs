using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EnemyPortraitTests
    {
        [Test]
        public void PortraitKey_DiffersByRole()
        {
            Assert.AreEqual("enemy_guard", EnemyCatalog.PortraitKeyFor("Guard"));
            Assert.AreEqual("enemy_hunter", EnemyCatalog.PortraitKeyFor("Hunter"));
            Assert.AreEqual("enemy_raider", EnemyCatalog.PortraitKeyFor("Raider"));
            Assert.AreEqual("enemy_support", EnemyCatalog.PortraitKeyFor("Support"));
            Assert.AreEqual("enemy_boss", EnemyCatalog.PortraitKeyFor("Guard", boss: true));
            Assert.AreNotEqual(
                EnemyCatalog.PortraitKeyFor("Guard"),
                EnemyCatalog.PortraitKeyFor("Hunter"));
        }
    }
}
