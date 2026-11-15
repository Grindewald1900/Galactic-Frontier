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
    }
}
