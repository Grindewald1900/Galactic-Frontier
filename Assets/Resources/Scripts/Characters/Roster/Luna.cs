using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Characters.Templates;

namespace Assets.Resources.Scripts.Characters.Roster
{
    /// <summary>Luna — starport guide, pullable assassin (spec 31 §9.4). BurnStrike template; card art reuses hand-drawn Luna.png.</summary>
    public sealed class Luna : BurnStrikeTemplate
    {
        /// <summary>Same as Batch3 rare pool (6) so early pull odds are unchanged.</summary>
        public const int SpawnWeight = 6;

        public Luna() : base(CharacterName.Luna, Archetype.Assassin, SpawnWeight)
        {
            possibleTiers = new Dictionary<CharacterTier, int>
            {
                { CharacterTier.TierSS, 10 },
                { CharacterTier.TierS, 100 },
                { CharacterTier.TierA, 500 },
                { CharacterTier.TierB, 1000 },
                { CharacterTier.TierC, 2000 },
                { CharacterTier.TierD, 5000 }
            };
        }
    }
}
