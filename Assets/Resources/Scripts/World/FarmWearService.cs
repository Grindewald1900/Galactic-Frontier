using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;

namespace Assets.Resources.Scripts.World
{
    /// <summary>Service action that restores farm wear after the player services a run.</summary>
    public static class FarmWearService
    {
        public static void ResetAfterService(IList<CardEntity> cards)
        {
            if (cards == null) return;
            foreach (var card in cards)
                if (card != null)
                    card.farmWear = FarmWearRules.ResetAfterService(card.farmWear);
        }
    }
}
