namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>Shared quest numeric targets. Lives in Domain so World/Ship can reference them without depending on QuestRules (R10).</summary>
    public static class QuestTuning
    {
        public const int MidModuleLevelTarget = 10;
        public const int RareStockMin = 5;
        public const int ExpeditionPrepRepairKitMin = 3;
    }
}
