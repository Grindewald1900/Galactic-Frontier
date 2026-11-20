using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestTrackingPinTests
    {
        [Test]
        public void ResolveMapBodyId_Pin_BodyAndPoiUseId()
        {
            Assert.AreEqual("body_outer_haven",
                QuestTrackingRules.ResolveMapBodyId(new QuestPin { kind = "body", id = "body_outer_haven" }));
            Assert.AreEqual("poi_trade_post",
                QuestTrackingRules.ResolveMapBodyId(new QuestPin { kind = "poi", id = "poi_trade_post" }));
        }

        [Test]
        public void ResolveMapBodyId_Pin_EmptyOrUnknown_IsBlank()
        {
            Assert.AreEqual("", QuestTrackingRules.ResolveMapBodyId((QuestPin)null));
            Assert.AreEqual("", QuestTrackingRules.ResolveMapBodyId(new QuestPin { kind = "", id = "x" }));
            Assert.AreEqual("", QuestTrackingRules.ResolveMapBodyId(new QuestPin { kind = "body", id = "" }));
            Assert.AreEqual("", QuestTrackingRules.ResolveMapBodyId(new QuestPin { kind = "warp", id = "x" }));
        }

        [Test]
        public void ResolveMapBodyId_Pin_Region_UsesSectorCatalog()
        {
            string body = QuestTrackingRules.ResolveMapBodyId(
                new QuestPin { kind = "region", id = "sec01_outer_belt" });
            Assert.AreEqual("body_outer_haven", body);
        }
    }
}
