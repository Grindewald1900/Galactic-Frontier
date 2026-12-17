using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Inventory;

namespace Assets.Resources.Scripts.Economy
{
    /// <summary>Spends warehouse consumables and tracks sortie-prep buff charges.</summary>
    public static class ConsumableService
    {
        public static int SortiePrepCharges
        {
            get
            {
                IdleSettlementService.EnsureLoaded();
                return ConsumableRules.ClampCharges(IdleSettlementService.State?.sortiePrepCharges ?? 0);
            }
        }

        public static EconomyCommandResult TryUseFieldRation(int quantity = 1)
        {
            quantity = quantity < 1 ? 1 : quantity;
            IdleSettlementService.EnsureLoaded();
            var state = IdleSettlementService.State;
            if (state == null)
                return EconomyCommandResult.Fail("Idle state missing.");

            if (ItemManager.Instance == null)
                return EconomyCommandResult.Fail("Inventory not ready.");

            var owned = ItemManager.Instance.CountDef(ConsumableRules.FieldRationDefId);
            if (owned < quantity)
                return EconomyCommandResult.Fail("Not enough field rations.");

            if (state.sortiePrepCharges >= ConsumableRules.MaxSortiePrepCharges)
                return EconomyCommandResult.Fail("Sortie prep already maxed.");

            if (!ItemManager.Instance.TryConsumeDef(ConsumableRules.FieldRationDefId, quantity))
                return EconomyCommandResult.Fail("Could not consume field ration.");

            state.sortiePrepCharges = ConsumableRules.AfterUseRation(state.sortiePrepCharges);
            IdleSettlementService.Save();
            Assets.Resources.Scripts.Quest.QuestService.NotifyMidRationPrepped();
            return EconomyCommandResult.Ok(
                "Sortie prep ready (+" + (int)(ConsumableRules.SortiePrepAtkBonus * 100f) +
                "% ATK next battle). Charges=" + state.sortiePrepCharges);
        }

        /// <summary>Call once when a battle starts. Returns ATK bonus fraction (0 if none).</summary>
        public static float BeginBattleSortiePrep()
        {
            IdleSettlementService.EnsureLoaded();
            var state = IdleSettlementService.State;
            if (state == null) return 0f;
            if (!ConsumableRules.TryConsumeCharge(state.sortiePrepCharges, out var remaining, out var bonus))
                return 0f;
            state.sortiePrepCharges = remaining;
            IdleSettlementService.Save();
            return bonus;
        }
    }
}
