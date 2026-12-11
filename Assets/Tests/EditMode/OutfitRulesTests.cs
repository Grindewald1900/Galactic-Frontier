using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Assets.Resources.Scripts.Economy.Domain.Outfits;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class OutfitRulesTests
    {
        private static OutfitDef Def(string id, string ch, string tier, params (string stat, float v)[] b) => new OutfitDef
        {
            outfitId = id, itemDefId = id, characterName = ch, rarity = tier,
            bonus = b.Select(x => new OutfitStatBonus { stat = x.stat, value = x.v }).ToList(),
            sources = new List<string> { "shop:npc_tailor", "quest:m_ch_end" }
        };

        [Test]
        public void Outfit_UseUnlocks()
        {
            var s = new OutfitSaveState();
            var d = Def("outfit_asra_s1", "Asra", "TierS", ("attackPct", 0.08f));
            Assert.IsFalse(OutfitRules.IsUnlocked(s, d.outfitId));
            Assert.IsFalse(OutfitRules.Equip(s, d, "Asra"), "locked outfit cannot be worn");
            Assert.AreEqual(OutfitUseResult.Unlocked, OutfitRules.Use(s, d));
            Assert.IsTrue(OutfitRules.IsUnlocked(s, d.outfitId));
            Assert.IsTrue(OutfitRules.Equip(s, d, "Asra"));
            Assert.IsFalse(OutfitRules.Equip(s, d, "Cole"), "outfit is character-specific");
            Assert.AreEqual(d.outfitId, OutfitRules.EquippedOutfitId(s, "Asra"));
        }

        [Test]
        public void Outfit_DuplicateRaisesStar()
        {
            var s = new OutfitSaveState();
            var d = Def("outfit_cole_s1", "Cole", "TierA", ("speedPct", 0.06f));
            OutfitRules.Use(s, d);
            for (var i = 1; i <= OutfitRules.MaxStar; i++)
            {
                Assert.AreEqual(OutfitUseResult.StarRaised, OutfitRules.Use(s, d));
                Assert.AreEqual(i, OutfitRules.FindOwned(s, d.outfitId).star);
            }
            Assert.AreEqual(OutfitUseResult.AtMaxStar, OutfitRules.Use(s, d));
            Assert.AreEqual(5, OutfitRules.Dismantle(s, d));
            Assert.AreEqual(5, s.tailorTickets);
        }

        [Test]
        public void Outfit_CharacterBonus()
        {
            var s = new OutfitSaveState();
            var asra = Def("outfit_asra_s1", "Asra", "TierS", ("attackPct", 0.08f), ("burnDamagePct", 0.05f));
            var cat = new OutfitCatalog(new[] { asra });
            OutfitRules.Use(s, asra);
            OutfitRules.Equip(s, asra, "Asra");
            var b = new OutfitStatBlock(1000, 100, 50, 10);
            var a = OutfitRules.Apply(b, s, cat, "Asra");
            Assert.AreEqual(108f, a.Attack, 1e-3);
            Assert.AreEqual(1001f, a.Hp, 1e-3, "collection +0.1% hp");
            var other = OutfitRules.Apply(b, s, cat, "Cole");
            Assert.AreEqual(100f, other.Attack, 1e-3, "other characters only get collection bonus");
            Assert.AreEqual(1001f, other.Hp, 1e-3);
            OutfitRules.Use(s, asra); // star 1 → ×1.25
            Assert.AreEqual(110f, OutfitRules.Apply(b, s, cat, "Asra").Attack, 1e-3);
            Assert.AreEqual(0.0625f, OutfitRules.CharacterBonuses(s, cat, "Asra")["burnDamagePct"], 1e-4);
            Assert.AreEqual(0.08f, OutfitRules.MainStatPctForRarity("TierS"), 1e-6);
            Assert.AreEqual(0.10f, OutfitRules.MainStatPctForRarity("TierSS"), 1e-6);
            Assert.AreEqual(0.01f, OutfitRules.MainStatPctForRarity("TierE"), 1e-6);
        }

        [Test]
        public void Outfit_CollectionBonusCap()
        {
            var s = new OutfitSaveState();
            for (var i = 0; i < 80; i++) OutfitRules.Use(s, Def("outfit_x" + i, "Asra", "TierC"));
            Assert.AreEqual(0.05f, OutfitRules.CollectionHpPct(s), 1e-6);
            var s2 = new OutfitSaveState();
            for (var i = 0; i < 12; i++) OutfitRules.Use(s2, Def("outfit_y" + i, "Asra", "TierC"));
            Assert.AreEqual(0.012f, OutfitRules.CollectionHpPct(s2), 1e-6);
        }

        [Test]
        public void Outfit_Sources()
        {
            var d = Def("outfit_asra_s1", "Asra", "TierS");
            Assert.IsTrue(OutfitRules.HasSource(d, OutfitSourceKind.Shop, "npc_tailor"));
            Assert.IsTrue(OutfitRules.HasSource(d, OutfitSourceKind.Quest));
            Assert.IsFalse(OutfitRules.HasSource(d, OutfitSourceKind.Drop));
            var p = OutfitRules.ParseSource("quest:m_ch_end");
            Assert.AreEqual(OutfitSourceKind.Quest, p.Kind);
            Assert.AreEqual("m_ch_end", p.Id);
            var cat = new OutfitCatalog(Enumerable.Range(0, 6).Select(i => Def("outfit_t" + i, "Asra", "TierC")));
            var w0 = OutfitRules.TailorWeeklyStock(cat, 0, 4);
            var w1 = OutfitRules.TailorWeeklyStock(cat, 1, 4);
            Assert.AreEqual(4, w0.Count);
            Assert.AreEqual(4, w0.Select(x => x.outfitId).Distinct().Count());
            Assert.IsTrue(w0[0].outfitId != w1[0].outfitId, "stock rotates weekly");
            CollectionAssert.AreEqual(w0.Select(x => x.outfitId), OutfitRules.TailorWeeklyStock(cat, 0, 4).Select(x => x.outfitId));
        }

        [Test]
        public void Outfit_CatalogJsonHas42UniqueOutfits()
        {
            var path = Path.Combine("Assets", "Resources", "Data", "Outfits.json");
            Assert.IsTrue(File.Exists(path), path);
            var text = File.ReadAllText(path);
            var ids = Regex.Matches(text, "\"outfitId\"\\s*:\\s*\"(outfit_[a-z]+_s1)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            Assert.AreEqual(42, ids.Count);
            Assert.AreEqual(42, ids.Distinct().Count());
            Assert.IsTrue(ids.Contains("outfit_luna_s1"));
            foreach (Match m in Regex.Matches(text, "\"rarity\"\\s*:\\s*\"(\\w+)\""))
                Assert.Greater(OutfitRules.RarityRank(m.Groups[1].Value), 0, m.Value);
        }

        [Test]
        public void ProtectedArt_Unchanged()
        {
            var expected = new Dictionary<string, string>
            {
                { "Assets/Resources/Images/Cards/Characters/Luna.png", "5FD3002330404775534099EF59EE6BEB296437C75F3F167DCB4138F0C343FEFF" },
                { "Assets/Resources/Images/Cards/Characters/Luna2.png", "364436B0A56093D0C42C741C3CC07B097CA47F14DDC58378C68D5837E07A2DD0" },
                { "Assets/Resources/Images/Cards/Characters/Asra_01.png", "BC8BDE2570181FE80EFD4082B48460D0D0A3973DE62496B5F0494C3254C5B9B5" },
                { "Assets/Resources/Images/Cards/Characters/Sernia_01.png", "082AEBFAE1D77D9043DA6E54DC1139A0D1349B92E32D8BEBBF7E7D86400231D7" },
                { "Assets/Resources/Images/Cards/Characters/Magki_01.png", "89D619D465341A5BBF241DB29AEC55EB53A2703287A99C8EEF0CA9E97EC37D2F" },
                { "Assets/Resources/Images/Cards/Characters/Ibalon_01.png", "088907940683CF4B8D96E5968BFFF3B860E606E2C3D067F6C84B868051143498" },
                { "Assets/Resources/Images/Cards/Characters/Ibalon.png", "088907940683CF4B8D96E5968BFFF3B860E606E2C3D067F6C84B868051143498" },
            };
            using var sha = SHA256.Create();
            foreach (var kv in expected)
            {
                var hash = System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(kv.Key))).Replace("-", "");
                Assert.AreEqual(kv.Value, hash, kv.Key);
            }
        }
    }
}
