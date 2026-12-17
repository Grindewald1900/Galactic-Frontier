using Assets.Resources.Scripts.Battle.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class StatusIconResolverTests
    {
        [Test]
        public void ResolveDebuffKey_UsesDamageTypeNotCategory()
        {
            // Callers used to pass DebuffType.Damage ("Damage") which has no art —
            // keys must come from DamageType.Burning etc.
            Assert.AreEqual(
                "Burning",
                StatusIconRules.ResolveDebuffKey("Burning", "None", "None", "Burning"));
            Assert.AreNotEqual(
                "Damage",
                StatusIconRules.ResolveDebuffKey("Burning", "None", "None", "Burning"));
        }

        [Test]
        public void ResolveDebuffKey_UsesControllTypeForStunAndFreeze()
        {
            Assert.AreEqual(
                "Stunned",
                StatusIconRules.ResolveDebuffKey("None", "Stunned", "None", "Stunned"));
            Assert.AreEqual(
                "Frozen",
                StatusIconRules.ResolveDebuffKey(null, "Frozen", null, "Frozen"));
        }

        [Test]
        public void ResolveDebuffKey_FallsBackToQuestionWhenEmpty()
        {
            Assert.AreEqual(
                StatusIconRules.QuestionKey,
                StatusIconRules.ResolveDebuffKey("None", "None", "None", null));
            Assert.AreEqual(
                StatusIconRules.QuestionKey,
                StatusIconRules.ResolveDebuffKey(null, null, null, "  "));
        }

        [Test]
        public void ResolveDebuffKey_MapsAttributeDownIcons()
        {
            Assert.AreEqual(
                "AttackDown",
                StatusIconRules.ResolveDebuffKey("None", "None", "Attack", "AtkDown"));
            Assert.AreEqual(
                "DefenseDown",
                StatusIconRules.ResolveDebuffKey("None", "None", "Defense", null));
        }

        [Test]
        public void ResolveBuffKey_MapsAttributeUpIcons()
        {
            Assert.AreEqual("AttackUp", StatusIconRules.ResolveBuffKey("Attack", "AttackUp"));
            Assert.AreEqual("SpeedUp", StatusIconRules.ResolveBuffKey("Speed", null));
            Assert.AreEqual(StatusIconRules.QuestionKey, StatusIconRules.ResolveBuffKey("None", null));
        }

        [Test]
        public void IsFallbackDefaultName_DetectsDefaultSprite()
        {
            Assert.IsTrue(StatusIconRules.IsFallbackDefaultName(null));
            Assert.IsTrue(StatusIconRules.IsFallbackDefaultName("Default"));
            Assert.IsTrue(StatusIconRules.IsFallbackDefaultName("TierS_Default"));
            Assert.IsFalse(StatusIconRules.IsFallbackDefaultName("Burning"));
        }
    }
}
