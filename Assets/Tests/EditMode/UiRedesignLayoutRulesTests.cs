using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class UiRedesignLayoutRulesTests
    {
        [Test]
        public void DeckSlots_FillInnerWidth_WithFrontBackGap()
        {
            foreach (float inner in new[] { 1008f, 820f })
            {
                float w = DeckSlotLayoutRules.SlotWidth(inner);
                float first = DeckSlotLayoutRules.SlotX(inner, 0);
                float last = DeckSlotLayoutRules.SlotX(inner, 4) + w;
                Assert.AreEqual(first, inner - last, 1.5f, "row is centred");
                float frontGap = DeckSlotLayoutRules.SlotX(inner, 1) - DeckSlotLayoutRules.SlotX(inner, 0) - w;
                float fbGap = DeckSlotLayoutRules.SlotX(inner, 2) - DeckSlotLayoutRules.SlotX(inner, 1) - w;
                float backGap = DeckSlotLayoutRules.SlotX(inner, 3) - DeckSlotLayoutRules.SlotX(inner, 2) - w;
                Assert.AreEqual(DeckSlotLayoutRules.SlotGap, frontGap, 0.01f);
                Assert.AreEqual(DeckSlotLayoutRules.FrontBackGap, fbGap, 0.01f);
                Assert.AreEqual(DeckSlotLayoutRules.SlotGap, backGap, 0.01f);
                float divider = DeckSlotLayoutRules.DividerX(inner);
                Assert.Greater(divider, DeckSlotLayoutRules.SlotX(inner, 1) + w);
                Assert.Less(divider, DeckSlotLayoutRules.SlotX(inner, 2));
            }
        }

        [Test]
        public void FleetCard_StatusPillClearsProgressBar()
        {
            Assert.IsTrue(FleetCardLayoutRules.StatusClearsBar());
            Assert.AreEqual(112f, FleetCardLayoutRules.CardHeight);
        }

        [Test]
        public void StarMap_PanClampsWithElasticOverscroll()
        {
            // content wider than viewport: hard range [-200, 0], overscroll 15 % of 1000 = 150
            Assert.AreEqual(0f, StarMapViewRules.ClampPan(50f, 1000f, 1200f, false));
            Assert.AreEqual(-200f, StarMapViewRules.ClampPan(-500f, 1000f, 1200f, false));
            Assert.AreEqual(150f, StarMapViewRules.ClampPan(500f, 1000f, 1200f, true));
            Assert.AreEqual(-350f, StarMapViewRules.ClampPan(-900f, 1000f, 1200f, true));
            Assert.AreEqual(-80f, StarMapViewRules.ClampPan(-80f, 1000f, 1200f, true));
        }

        [Test]
        public void StarMap_SmallContentIsCentred()
        {
            Assert.AreEqual(200f, StarMapViewRules.RestingPan(0f, 1000f, 600f));
            Assert.AreEqual(200f, StarMapViewRules.RestingPan(900f, 1000f, 600f));
        }

        [Test]
        public void StarMap_InertiaDecaysAndSnapsBack()
        {
            float v = StarMapViewRules.DecayVelocity(1000f, 0.5f);
            Assert.Less(v, 1000f);
            Assert.Greater(v, 0f);
            Assert.AreEqual(1000f, StarMapViewRules.DecayVelocity(1000f, 0f), 0.001f);
            float p = 150f;
            for (int i = 0; i < 120; i++)
                p = StarMapViewRules.SnapBack(p, 0f, 1f / 60f);
            Assert.AreEqual(0f, p, 0.3f);
        }
    }
}
