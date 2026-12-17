using System.Linq;
using Assets.Resources.Scripts.Battle.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class LunaCardTests
    {
        [Test]
        public void Luna_KitMatchesSpec()
        {
            var kits = CardBalanceRules.RosterKits();
            var luna = kits.FirstOrDefault(k => k.Name == "Luna");
            var cole = kits.FirstOrDefault(k => k.Name == "Cole");
            Assert.IsNotNull(luna, "Luna kit row");
            Assert.AreEqual("Assassin", luna.Archetype);
            Assert.AreEqual("D–SS", luna.TierRange);
            Assert.AreEqual(cole.PowerLv1E, luna.PowerLv1E, "same expected power as Cole");
        }

        [Test]
        public void Luna_SourceRegisteredInRosterAndEnum()
        {
            var src = System.IO.File.ReadAllText("Assets/Resources/Scripts/CharacterPanel/CharacterSkillController.cs");
            StringAssert.Contains("new Luna()", src);
            StringAssert.Contains("Luna,", src);
            var lunaSrc = System.IO.File.ReadAllText("Assets/Resources/Scripts/Characters/Roster/Luna.cs");
            StringAssert.Contains("GetBackRowCards", lunaSrc);
            StringAssert.Contains("SpawnWeight = 6", lunaSrc);
        }
    }
}
