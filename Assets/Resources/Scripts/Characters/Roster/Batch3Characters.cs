using System.Collections.Generic;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Characters.Templates;

namespace Assets.Resources.Scripts.Characters.Roster
{
    /// <summary>Late-content (Ch5–6) roster fillers — lower spawn weight for midgame pool diversity.</summary>
    public static class Batch3Characters
    {
        public static IEnumerable<Character> CreateAll()
        {
            // weight 6 = rarer than Batch2 defaults (10) so early pool stays familiar.
            yield return new RosterStun(CharacterName.Pax, Archetype.Warrior, 6);
            yield return new RosterFreeze(CharacterName.Ion, Archetype.Magician, 6);
            yield return new RosterBurn(CharacterName.Seraph, Archetype.Mechanician, 6);
            yield return new RosterBurn(CharacterName.Flint, Archetype.Assassin, 6);
        }
    }
}
