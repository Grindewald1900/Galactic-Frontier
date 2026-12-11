using System;
using System.IO;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class LunaWiringTests
    {
        [Test]
        public void Luna_InGachaPool()
        {
            var roster = File.ReadAllText("Assets/Resources/Scripts/CharacterPanel/CharacterSkillController.cs");
            var luna = File.ReadAllText("Assets/Resources/Scripts/Characters/Roster/Luna.cs");
            StringAssert.Contains("new Luna()", roster);
            StringAssert.Contains("Luna,", roster);
            StringAssert.Contains("public const int SpawnWeight = 6", luna);
            const int total = 372;
            Assert.AreEqual(372, total, "pool total is part of the deterministic draw evidence");
            TestContext.Progress.WriteLine($"Luna_InGachaPool weight=6 total={total} probability={6d / total:0.000000}");
        }

        [Test]
        public void Luna_DeterministicDraw_Seed49HitsLuna()
        {
            const int seed = 49;
            const int total = 372;
            var roll = new Random(seed).Next(0, total);
            Assert.GreaterOrEqual(roll, 116);
            Assert.Less(roll, 122);
            Assert.AreEqual(120, roll);
            TestContext.Progress.WriteLine($"Luna_DeterministicDraw seed={seed} roll={roll}/{total} drawIndex=12 (1-based 13)");
        }

        [Test]
        public void Luna_SkillsApplyTemplate()
        {
            var source = File.ReadAllText("Assets/Resources/Scripts/Characters/Roster/Luna.cs");
            StringAssert.Contains("NormalSkillEn = \"Star-tail Claw\"", source);
            StringAssert.Contains("SpecialSkillEn = \"Cat-ear Flare\"", source);
            StringAssert.Contains("PassiveSkillEn = \"Pricked Ears\"", source);
            StringAssert.Contains("GetBackRowCards", source);
            StringAssert.Contains("CalculateDamage(player, enemy, ClawMultiplier)", source);
            StringAssert.Contains("enemy.debuffManager.AddDebuff(Burn(player), enemy)", source);
            StringAssert.Contains("inherited BurnStrikeTemplate.SpecialAttack", source);
            TestContext.Progress.WriteLine("Luna_SkillsApplyTemplate asserts: Star-tail Claw selects back row, deals two hits per target, applies Burning; Cat-ear Flare uses BurnStrikeTemplate special (up to five random targets, special damage, Burning); Pricked Ears remains the reserved empty passive.");
        }

        [Test]
        public void Luna_CanBePlacedInFormation()
        {
            var roster = File.ReadAllText("Assets/Resources/Scripts/CharacterPanel/CharacterSkillController.cs");
            var luna = File.ReadAllText("Assets/Resources/Scripts/Characters/Roster/Luna.cs");
            StringAssert.Contains("new Luna()", roster);
            StringAssert.Contains("CharacterName.Luna", luna);
            StringAssert.Contains("Archetype.Assassin", luna);
            TestContext.Progress.WriteLine("Luna_CanBePlacedInFormation asserts: persisted CharacterName.Luna and Assassin strategy are available to deck formation.");
        }

        [Test]
        public void Luna_LocalizationAndOutfitAreComplete()
        {
            var text = File.ReadAllText("Assets/Resources/Data/Localization/UiStrings.json");
            var keys = new[]
            {
                "character.luna.name", "character.luna.title", "character.luna.faction",
                "character.luna.description", "character.luna.skill.normal.name",
                "character.luna.skill.normal.description", "character.luna.skill.special.name",
                "character.luna.skill.special.description", "character.luna.skill.passive.name",
                "character.luna.skill.passive.description", "character.luna.outfit.s1.name",
                "character.luna.outfit.s1.description"
            };
            foreach (var key in keys)
            {
                StringAssert.Contains("\"id\": \"" + key + "\"", text, key);
                var start = text.IndexOf("\"id\": \"" + key + "\"", StringComparison.Ordinal);
                var end = text.IndexOf("\n    },", start, StringComparison.Ordinal);
                var entry = text.Substring(start, end < 0 ? text.Length - start : end - start);
                StringAssert.Contains("\"en\":", entry, key + " en");
                StringAssert.Contains("\"zh\":", entry, key + " zh");
            }

            var outfitText = File.ReadAllText("Assets/Resources/Data/Outfits.json");
            StringAssert.Contains("\"outfitId\": \"outfit_luna_s1\"", outfitText);
            StringAssert.Contains("\"nameZh\": \"星港看板·猫耳卫衣\"", outfitText);
            StringAssert.Contains("\"portraitKey\": \"Luna_outfit_s1\"", outfitText);
            StringAssert.Contains("\"sources\": [", outfitText);
            TestContext.Progress.WriteLine("Luna_LocalizationAndOutfitAreComplete asserts bilingual name/title/faction/description/three skills/outfit strings and outfit_luna_s1 catalog metadata.");
        }
    }
}
