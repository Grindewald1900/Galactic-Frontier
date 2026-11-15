namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Layout / resource keys for main-menu and other chrome screens that share Nexus tokens.
    /// Keep numeric chrome sizes here so EditMode can lock them without loading scenes.
    /// </summary>
    public static class UiChromeRules
    {
        public const string StarfieldKey = "ui_starfield";
        public const string StarfieldResourcePath = "Images/Placeholder/ui_starfield";

        public const float MenuButtonWidth = 320f;
        public const float MenuButtonHeight = 48f;
        public const float MenuButtonGap = 14f;
        public const float MenuPanelWidth = 360f;
        public const float MenuPanelHeight = 280f;
        public const float MenuPanelTop = 160f;
        public const float BrandLeft = 116f;
        public const float BrandTop = 96f;

        // Battle HUD chrome (1920×1080 reference)
        public const float BattleLogWidth = 340f;
        public const float BattleTeamStripHeight = 36f;
        public const float BattleIntentHeight = 28f;
        public const float BattleHitPulseScale = 1.08f;
        public const float BattleHitPulseSeconds = 0.12f;

        /// <summary>Maps legacy MainMenuScene button object names to Nexus roles.</summary>
        public static string RoleForMenuButton(string buttonName)
        {
            if (string.IsNullOrEmpty(buttonName))
                return "Secondary";
            switch (buttonName)
            {
                case "ButtonNewGame":
                    return "Primary";
                case "ButtonLoad":
                    return "Secondary";
                case "ButtonSettings":
                    return "Secondary";
                case "ButtonQuit":
                    return "Danger";
                default:
                    return "Secondary";
            }
        }

        /// <summary>0–1 fill for aggregate HP strip; empty parties report 0.</summary>
        public static float AggregateHpRatio(float currentSum, float maxSum)
        {
            if (maxSum <= 0f)
                return 0f;
            if (currentSum <= 0f)
                return 0f;
            float ratio = currentSum / maxSum;
            if (ratio < 0f) return 0f;
            if (ratio > 1f) return 1f;
            return ratio;
        }
    }
}
