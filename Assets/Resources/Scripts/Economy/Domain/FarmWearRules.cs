namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Pure reset rule used by the repair/claim service path.</summary>
    public static class FarmWearRules
    {
        public static int ResetAfterService(int farmWear) => 0;
    }
}
