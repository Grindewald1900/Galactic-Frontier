using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Economy.Domain.Outfits;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class OutfitWiringTests
    {
        [Test]
        public void Outfit_ItemCatalogHasOwnIconKey()
        {
            var outfitDefs = OutfitItemDefs.All.Where(x => x != null && x.itemDefId.StartsWith("outfit_", System.StringComparison.Ordinal)).ToList();
            Assert.IsTrue(outfitDefs.Count > 0);
            Assert.IsTrue(outfitDefs.Count == outfitDefs.Select(x => x.icon).Distinct().Count());
            foreach (var def in outfitDefs)
            {
                ItemCatalog.RegisterOutfit(new OutfitDef
                {
                    outfitId = def.itemDefId,
                    itemDefId = def.itemDefId,
                    characterName = def.itemDefId,
                    nameZh = def.itemDefId
                });
                var catalogDef = ItemCatalog.Get(def.itemDefId);
                Assert.IsNotNull(catalogDef, def.itemDefId);
                Assert.AreEqual(6, (int)catalogDef.category);
                Assert.IsTrue(catalogDef.icon.StartsWith("outfit_"), catalogDef.itemDefId);
            }
            Assert.AreEqual(2, (int)ItemCatalog.Get(OutfitItemDefs.TailorVoucherDefId).category);
        }

        [Test]
        public void Outfit_PortraitMissingFallsBackToDefault()
        {
            Assert.AreEqual(
                "Asra_01",
                OutfitPortraitRules.Resolve("Asra_outfit_s1", "Asra_01", false));
            Assert.AreEqual(
                "Asra_outfit_s1",
                OutfitPortraitRules.Resolve("Asra_outfit_s1", "Asra_01", true));
        }

        [Test]
        public void Outfit_QuestSourcesResolveAndRewardItem()
        {
            var outfitsPath = Path.Combine("Assets", "Resources", "Data", "Outfits.json");
            var questsPath = Path.Combine("Assets", "Resources", "Data", "Quests.json");
            var outfitsText = File.ReadAllText(outfitsPath);
            var questsText = File.ReadAllText(questsPath);
            var checkedSources = 0;
            foreach (Match outfit in Regex.Matches(
                outfitsText,
                @"(?s)\{\s*""outfitId""\s*:\s*""(?<id>outfit_[^""]+)""(?<body>.*?)(?=\n\s*\},\s*\n\s*\{\s*""outfitId""|\n\s*\]\s*\n\s*\})"))
            {
                var outfitId = outfit.Groups["id"].Value;
                foreach (Match source in Regex.Matches(outfit.Groups["body"].Value, @"""quest:(?<quest>[^""]+)"""))
                {
                    checkedSources++;
                    var questId = source.Groups["quest"].Value;
                    var quest = Regex.Match(
                        questsText,
                        @"(?s)\{\s*""id""\s*:\s*""" + Regex.Escape(questId)
                        + @"""(?<body>.*?)(?=\n\s*\},\s*\n\s*\{\s*""id""|\n\s*\]\s*\n\s*\})");
                    Assert.IsTrue(quest.Success, "Missing quest for " + outfitId + ": " + questId);
                    Assert.IsTrue(
                        quest.Groups["body"].Value.Contains("\"itemDefId\": \"" + outfitId + "\""),
                        "Quest " + questId + " does not reward " + outfitId);
                }
            }
            Assert.Greater(checkedSources, 0);
        }

        [Test]
        public void Outfit_EconomySourcesAndSinksAreValidatedFromRules()
        {
            var report = EconomyIntegrityValidator.Validate();
            Assert.IsTrue(report.Ok, report.ToMarkdown());
        }
    }
}
