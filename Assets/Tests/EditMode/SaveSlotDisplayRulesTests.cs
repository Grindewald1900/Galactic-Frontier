using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class SaveSlotDisplayRulesTests
    {
        private const string Saved = "C:/saves/p1/avatar.png";

        [Test]
        public void ResolveAvatarKey_ValidSavedPath_ReturnsSaved()
        {
            Assert.AreEqual(Saved, SaveSlotDisplayRules.ResolveAvatarKey(Saved, "Cole_01"));
            Assert.AreEqual(Saved, SaveSlotDisplayRules.ResolveAvatarKey(Saved, "Cole_01", _ => true));
        }

        [Test]
        public void ResolveAvatarKey_MissingValue_ReturnsFallback()
        {
            Assert.AreEqual("Cole_01", SaveSlotDisplayRules.ResolveAvatarKey(null, "Cole_01"));
            Assert.AreEqual("Cole_01", SaveSlotDisplayRules.ResolveAvatarKey("", "Cole_01"));
            Assert.AreEqual("Cole_01", SaveSlotDisplayRules.ResolveAvatarKey("   ", "Cole_01"));
        }

        [Test]
        public void ResolveAvatarKey_UnknownValue_ReturnsFallback()
        {
            // Not an image file, or a file the lookup does not know (e.g. deleted avatar.png).
            Assert.AreEqual("Cole_01", SaveSlotDisplayRules.ResolveAvatarKey("portrait_42", "Cole_01"));
            Assert.AreEqual("Cole_01", SaveSlotDisplayRules.ResolveAvatarKey(Saved, "Cole_01", _ => false));
        }

        [Test]
        public void ResolveAvatarKey_BlankFallback_UsesDefaultKey()
        {
            Assert.AreEqual(SaveSlotDisplayRules.DefaultAvatarKey, SaveSlotDisplayRules.ResolveAvatarKey(null, null));
            Assert.AreEqual(SaveSlotDisplayRules.DefaultAvatarKey, SaveSlotDisplayRules.ResolveAvatarKey("x.txt", " "));
        }

        [Test]
        public void IsFileAvatar_ImageExtensionsOnly()
        {
            Assert.IsTrue(SaveSlotDisplayRules.IsFileAvatar("a/avatar.PNG"));
            Assert.IsTrue(SaveSlotDisplayRules.IsFileAvatar("a/b.jpeg"));
            Assert.IsFalse(SaveSlotDisplayRules.IsFileAvatar(SaveSlotDisplayRules.DefaultAvatarKey));
            Assert.IsFalse(SaveSlotDisplayRules.IsFileAvatar(null));
        }

        [Test]
        public void FormatLastPlayed_LocalOffset_ReadableMinutes()
        {
            long utc = new DateTimeOffset(2026, 12, 11, 2, 5, 30, TimeSpan.Zero).ToUnixTimeSeconds();
            Assert.AreEqual("2026-12-10 21:05", SaveSlotDisplayRules.FormatLastPlayed(utc, TimeSpan.FromHours(-5)));
            Assert.AreEqual("2026-12-11 02:05", SaveSlotDisplayRules.FormatLastPlayed(utc, TimeSpan.Zero));
            Assert.AreEqual("", SaveSlotDisplayRules.FormatLastPlayed(0, TimeSpan.Zero));
        }

        [Test]
        public void FormatProgress_JoinsLevelAndChapter()
        {
            Assert.AreEqual("Lv.12  ·  Ch.3", SaveSlotDisplayRules.FormatProgress("Lv.12", "Ch.3"));
            Assert.AreEqual("Lv.12", SaveSlotDisplayRules.FormatProgress("Lv.12", null));
            Assert.AreEqual("Ch.3", SaveSlotDisplayRules.FormatProgress("", "Ch.3"));
        }

        [Test]
        public void HighestReachedChapter_UsesActiveOrLaterMainQuests()
        {
            var file = new QuestCatalogFileV2
            {
                quests = new List<QuestDefV2>
                {
                    new QuestDefV2 { id = "m1", category = "Main", chapter = 1 },
                    new QuestDefV2 { id = "m2", category = "Main", chapter = 2 },
                    new QuestDefV2 { id = "m3", category = "Main", chapter = 3 },
                    new QuestDefV2 { id = "p9", category = "Production", chapter = 6 }
                }
            };
            var state = new QuestStateV2
            {
                records = new List<QuestRecord>
                {
                    new QuestRecord { id = "m1", status = (int)QuestLifecycle.Claimed },
                    new QuestRecord { id = "m2", status = (int)QuestLifecycle.Active },
                    new QuestRecord { id = "m3", status = (int)QuestLifecycle.Available },
                    new QuestRecord { id = "p9", status = (int)QuestLifecycle.Claimed }
                }
            };
            Assert.AreEqual(2, QuestChapterRules.HighestReachedChapter(file, state));
        }

        [Test]
        public void HighestReachedChapter_NoStateOrCatalog_IsZero()
        {
            Assert.AreEqual(0, QuestChapterRules.HighestReachedChapter(null, new QuestStateV2()));
            Assert.AreEqual(0, QuestChapterRules.HighestReachedChapter(new QuestCatalogFileV2(), null));
        }
    }
}
