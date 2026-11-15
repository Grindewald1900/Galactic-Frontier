using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Utils;
using UnityEngine;

namespace Assets.Resources.Scripts.Battle
{
    /// <summary>Runtime sprite lookup for buff/debuff UI; key rules live in <see cref="StatusIconRules"/>.</summary>
    public static class StatusIconResolver
    {
        public static string ResolveDebuffKey(DebuffEntity debuff)
        {
            if (debuff == null) return StatusIconRules.QuestionKey;
            return StatusIconRules.ResolveDebuffKey(
                debuff.damageType.ToString(),
                debuff.controllType.ToString(),
                debuff.attributeType.ToString(),
                debuff.name);
        }

        public static string ResolveBuffKey(BuffEntity buff)
        {
            if (buff == null) return StatusIconRules.QuestionKey;
            return StatusIconRules.ResolveBuffKey(
                buff.attributeType.ToString(),
                buff.name);
        }

        public static Sprite ResolveDebuffSprite(DebuffEntity debuff)
        {
            if (debuff?.icon != null && !StatusIconRules.IsFallbackDefaultName(debuff.icon.name))
                return debuff.icon;

            var key = ResolveDebuffKey(debuff);
            var sprite = ImageUtil.GetSpriteByName(ImageUtil.statusImagePath, key);
            if (sprite == null || StatusIconRules.IsFallbackDefaultName(sprite.name))
                sprite = ImageUtil.GetSpriteByName(ImageUtil.statusImagePath, StatusIconRules.QuestionKey);
            return sprite;
        }

        public static Sprite ResolveBuffSprite(BuffEntity buff)
        {
            if (buff?.icon != null && !StatusIconRules.IsFallbackDefaultName(buff.icon.name))
                return buff.icon;

            var key = ResolveBuffKey(buff);
            var sprite = ImageUtil.GetSpriteByName(ImageUtil.statusImagePath, key);
            if (sprite == null || StatusIconRules.IsFallbackDefaultName(sprite.name))
                sprite = ImageUtil.GetSpriteByName(ImageUtil.statusImagePath, StatusIconRules.QuestionKey);
            return sprite;
        }
    }
}
