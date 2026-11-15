using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class UiChromeRulesTests
    {
        [Test]
        public void StarfieldKey_IsStable()
        {
            Assert.AreEqual("ui_starfield", UiChromeRules.StarfieldKey);
            Assert.AreEqual("Images/Placeholder/ui_starfield", UiChromeRules.StarfieldResourcePath);
        }

        [Test]
        public void MenuButtonRoles_MatchNexusHierarchy()
        {
            Assert.AreEqual("Primary", UiChromeRules.RoleForMenuButton("ButtonNewGame"));
            Assert.AreEqual("Secondary", UiChromeRules.RoleForMenuButton("ButtonLoad"));
            Assert.AreEqual("Secondary", UiChromeRules.RoleForMenuButton("ButtonSettings"));
            Assert.AreEqual("Danger", UiChromeRules.RoleForMenuButton("ButtonQuit"));
            Assert.AreEqual("Secondary", UiChromeRules.RoleForMenuButton(null));
        }

        [Test]
        public void MenuLayoutTokens_AreReadableAtDefaultRes()
        {
            Assert.GreaterOrEqual(UiChromeRules.MenuButtonWidth, 280f);
            Assert.LessOrEqual(UiChromeRules.MenuButtonWidth, 400f);
            Assert.GreaterOrEqual(UiChromeRules.MenuButtonHeight, 40f);
            Assert.LessOrEqual(UiChromeRules.MenuPanelHeight, 400f);
        }

        [Test]
        public void BattleHudTokens_FitDefaultRes()
        {
            Assert.AreEqual(340f, UiChromeRules.BattleLogWidth);
            Assert.Greater(UiChromeRules.BattleTeamStripHeight, 0f);
            Assert.Greater(UiChromeRules.BattleIntentHeight, 0f);
            Assert.Greater(UiChromeRules.BattleHitPulseScale, 1f);
        }

        [Test]
        public void AggregateHpRatio_ClampsAndGuards()
        {
            Assert.AreEqual(0f, UiChromeRules.AggregateHpRatio(0f, 0f));
            Assert.AreEqual(0f, UiChromeRules.AggregateHpRatio(-5f, 100f));
            Assert.AreEqual(0.5f, UiChromeRules.AggregateHpRatio(50f, 100f));
            Assert.AreEqual(1f, UiChromeRules.AggregateHpRatio(200f, 100f));
        }
    }
}
