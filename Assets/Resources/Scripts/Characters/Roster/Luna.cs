using System.Collections;
using System.Collections.Generic;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Characters.Templates;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Props;
using Assets.Resources.Scripts.Utils;
using UnityEngine;
using static Assets.Resources.Scripts.Cards.CardDataManager;

namespace Assets.Resources.Scripts.Characters.Roster
{
    /// <summary>Luna — starport guide, pullable assassin (spec 31 §9.4). Burn kit; card art reuses hand-drawn Luna.png.</summary>
    public sealed class Luna : BurnStrikeTemplate
    {
        /// <summary>Same as Batch3 rare pool (6) so early pull odds are unchanged.</summary>
        public const int SpawnWeight = 6;
        public const string NormalSkillZh = "星尾爪击";
        public const string NormalSkillEn = "Star-tail Claw";
        public const string SpecialSkillZh = "猫耳闪燃";
        public const string SpecialSkillEn = "Cat-ear Flare";
        public const string PassiveSkillZh = "竖耳警戒";
        public const string PassiveSkillEn = "Pricked Ears";
        private const float ClawMultiplier = 0.6f;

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

        /// <summary>星尾爪击: two hits on the back row, each target gets Burning (assassin targeting).</summary>
        public override IEnumerator NormalAttack(Card player, List<Card> target)
        {
            var selectedTargets = TargetSelector.GetBackRowCards(target);
            if (selectedTargets == null)
                yield break;
            player.PlayAttackAnimation();
            foreach (var enemy in selectedTargets)
            {
                var damageEntities = new List<DamageEntity>
                {
                    BattleController.Instance.CalculateDamage(player, enemy, ClawMultiplier),
                    BattleController.Instance.CalculateDamage(player, enemy, ClawMultiplier),
                };
                enemy.TakeDamage(player, damageEntities);
                enemy.debuffManager.AddDebuff(Burn(player), enemy);
            }
            yield return new WaitForSeconds(DefaultProperty.defaultAttackTime);
        }

        // 猫耳闪燃 (special): inherited BurnStrikeTemplate.SpecialAttack — up to 5 random targets, one special hit + Burning.
        // 竖耳警戒 (passive): reserved dodge bonus; empty like the template.

        private static DebuffEntity Burn(Card player) =>
            new DebuffEntity().SetDebuffType(Status.DebuffType.Damage)
                .SetDamageType(Status.DamageType.Burning)
                .SetDamage(player.cardEntity.Attack * 0.15f)
                .ChangeRounds(DefaultProperty.defaultDebuffRound)
                .SetIcon(ImageUtil.GetSpriteByName(ImageUtil.statusImagePath, "Burning"));
    }
}
