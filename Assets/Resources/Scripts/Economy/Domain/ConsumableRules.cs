namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Pure rules for consumable uses (rations, kits). No Unity services.</summary>
    public static class ConsumableRules
    {
        public const string FieldRationDefId = "con_field_ration";

        /// <summary>ATK multiplier bonus for the next battle after eating a ration.</summary>
        public const float SortiePrepAtkBonus = 0.12f;

        /// <summary>Max stacked sortie-prep charges from rations.</summary>
        public const int MaxSortiePrepCharges = 3;

        public static int ClampCharges(int charges) =>
            charges < 0 ? 0 : (charges > MaxSortiePrepCharges ? MaxSortiePrepCharges : charges);

        public static int AfterUseRation(int currentCharges) =>
            ClampCharges(currentCharges + 1);

        public static bool TryConsumeCharge(int currentCharges, out int remaining, out float atkBonus)
        {
            if (currentCharges <= 0)
            {
                remaining = 0;
                atkBonus = 0f;
                return false;
            }

            remaining = currentCharges - 1;
            atkBonus = SortiePrepAtkBonus;
            return true;
        }
    }
}
