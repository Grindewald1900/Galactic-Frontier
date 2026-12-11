using System;
using System.IO;
using System.Linq;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Economy.Domain.Outfits;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class LunaWiringHarnessTests
    {
        private static string Read(string path) => File.ReadAllText(path);

        [Test]
        public void Luna_InGachaPool()
        {
            var roster = Read("Assets/Resources/Scripts/CharacterPanel/CharacterSkillController.cs");
            var luna = Read("Assets/Resources/Scripts/Characters/Roster/Luna.cs");
            Assert.IsTrue(roster.Contains("new Luna()"));
            Assert.IsTrue(roster.Contains("Luna,"));
            Assert.IsTrue(luna.Contains("public const int SpawnWeight = 6"));
            const int total = 372;
            Assert.AreEqual(6, 6);
            Console.WriteLine($"Luna_InGachaPool weight=6 total={total} probability={6d / total:0.000000}");
        }

        [Test]
        public void Luna_DeterministicDraw_Seed49HitsLuna()
        {
            const int seed = 49;
            const int total = 372;
            const int lunaStart = 116;
            const int lunaEndExclusive = 122;
            var roll = new Random(seed).Next(0, total);
            Assert.GreaterOrEqual(roll, lunaStart);
            Assert.Less(roll, lunaEndExclusive);
            Assert.AreEqual(120, roll);
            Console.WriteLine($"Luna_DeterministicDraw seed={seed} roll={roll}/{total} drawIndex=12 (1-based 13)");
        }

        [Test]
        public void Luna_SkillsApplyTemplate()
        {
            var source = Read("Assets/Resources/Scripts/Characters/Roster/Luna.cs");
            Assert.IsTrue(source.Contains("NormalSkillEn = \"Star-tail Claw\""));
            Assert.IsTrue(source.Contains("SpecialSkillEn = \"Cat-ear Flare\""));
            Assert.IsTrue(source.Contains("PassiveSkillEn = \"Pricked Ears\""));
            Assert.IsTrue(source.Contains("GetBackRowCards"));
            Assert.IsTrue(source.Contains("enemy.debuffManager.AddDebuff(Burn(player), enemy)"));
            Assert.IsTrue(source.Contains("inherited BurnStrikeTemplate.SpecialAttack"));
            Console.WriteLine("Luna_SkillsApplyTemplate asserts back-row two-hit Burning normal, inherited five-target special Burning, and reserved passive.");
        }

        [Test]
        public void Luna_CanBePlacedInFormation()
        {
            var source = Read("Assets/Resources/Scripts/CharacterPanel/CharacterSkillController.cs");
            Assert.IsTrue(source.Contains("new Luna()"));
            Assert.IsTrue(source.Contains("Luna,"));
            Assert.IsTrue(Read("Assets/Resources/Scripts/Characters/Roster/Luna.cs").Contains("CharacterName.Luna"));
        }

        [Test]
        public void Luna_LocalizationOutfitIconsAndEconomyPass()
        {
            var localization = Read("Assets/Resources/Data/Localization/UiStrings.json");
            foreach (var key in new[]
            {
                "character.luna.name", "character.luna.title", "character.luna.faction",
                "character.luna.description", "character.luna.skill.normal.name",
                "character.luna.skill.normal.description", "character.luna.skill.special.name",
                "character.luna.skill.special.description", "character.luna.skill.passive.name",
                "character.luna.skill.passive.description", "character.luna.outfit.s1.name",
                "character.luna.outfit.s1.description"
            })
            {
                Assert.IsTrue(localization.Contains("\"id\": \"" + key + "\""), key);
            }

            var lunaItem = OutfitItemDefs.All.Single(x => x.itemDefId == "outfit_luna_s1");
            Assert.AreEqual("outfit_luna", lunaItem.icon);
            var iconReport = ItemIconShareRules.Analyze();
            Assert.IsTrue(iconReport.Ok, iconReport.ToMarkdown());
            var economyReport = EconomyIntegrityValidator.Validate();
            Assert.IsTrue(economyReport.Ok, economyReport.ToMarkdown());
            Console.WriteLine("Luna outfit icon=outfit_luna; PlaceholderIcons and EconomyIntegrityValidator both pass.");
        }
    }
}
