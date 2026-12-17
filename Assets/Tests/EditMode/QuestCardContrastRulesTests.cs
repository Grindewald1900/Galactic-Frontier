using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestCardContrastRulesTests
    {
        private const string Background = "#07091A";
        private const string Gold = "#E8A832";
        private const string OldMutedText = "#64748B";
        private const string SurfaceRaised = "#111830";

        [Test]
        public void ContrastRatio_KnownExtremes()
        {
            Assert.AreEqual(21.0, QuestCardContrastRules.ContrastRatio("#000000", "#FFFFFF"), 0.01);
            Assert.AreEqual(1.0, QuestCardContrastRules.ContrastRatio("#777777", "#777777"), 0.0001);
        }

        [Test]
        public void OldGoldWash_WithMutedText_FailsAA()
        {
            string washed = QuestCardContrastRules.Blend(Background, Gold, 0.16);
            Assert.Less(QuestCardContrastRules.ContrastRatio(OldMutedText, washed), QuestCardContrastRules.MinTextContrast);
        }

        [Test]
        public void HighlightPlate_TextPasses()
        {
            Assert.GreaterOrEqual(
                QuestCardContrastRules.ContrastRatio(QuestCardContrastRules.HighlightTextHex, QuestCardContrastRules.HighlightPlateHex),
                QuestCardContrastRules.MinTextContrast);
        }

        [Test]
        public void SecondarySolidButton_LabelPasses()
        {
            Assert.GreaterOrEqual(
                QuestCardContrastRules.ContrastRatio(QuestCardContrastRules.SecondaryLabelHex, QuestCardContrastRules.SecondaryPlateHex),
                QuestCardContrastRules.MinTextContrast);
        }

        [Test]
        public void RegularCard_BodyTextPasses()
        {
            Assert.GreaterOrEqual(
                QuestCardContrastRules.ContrastRatio(QuestCardContrastRules.BodyTextHex, SurfaceRaised),
                QuestCardContrastRules.MinTextContrast);
            string cyanWash = QuestCardContrastRules.Blend(Background, "#38BDF8", 0.12);
            Assert.GreaterOrEqual(
                QuestCardContrastRules.ContrastRatio(QuestCardContrastRules.BodyTextHex, cyanWash),
                QuestCardContrastRules.MinTextContrast);
        }

        [Test]
        public void DismissGate_FiresOnce()
        {
            int calls = 0;
            var gate = new UiDismissGate(() => calls++);
            Assert.IsFalse(gate.Fired);
            Assert.IsTrue(gate.TryFire());
            Assert.IsFalse(gate.TryFire());
            Assert.IsTrue(gate.Fired);
            Assert.AreEqual(1, calls);
            Assert.IsTrue(new UiDismissGate(null).TryFire());
        }
    }
}
