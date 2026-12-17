using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Quest.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Resolves placeholder sprites under <c>Resources/Images/Placeholder/</c>
    /// (canonical copies in <c>Assets/Art/Placeholder/</c>).
    /// </summary>
    public static class PlaceholderIcons
    {
        public const string ResourceFolder = "Images/Placeholder/";
        public static int StandardSize => PlaceholderIconRules.StandardSize;

        public static Sprite Load(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            string path = ResourceFolder + name;
            var sprite = UnityEngine.Resources.Load<Sprite>(path);
            if (sprite != null)
                return sprite;

            // Fresh PNGs may still be TextureType=Default until the Editor importer runs.
            var tex = UnityEngine.Resources.Load<Texture2D>(path);
            if (tex == null)
                return null;
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        public static Sprite ResourceIcon(string key)
        {
            string mapped = PlaceholderIconRules.CanonicalResourceKey(key);
            var sprite = Load(mapped);
            if (sprite != null)
                return sprite;
            return Load("item_generic");
        }

        /// <summary>Prefer catalog icon art; fall back to placeholder by legacy icon name.</summary>
        public static Sprite ItemSprite(string catalogIconOrDefHint)
        {
            if (!string.IsNullOrEmpty(catalogIconOrDefHint))
            {
                var existing = UnityEngine.Resources.Load<Sprite>(
                    "Images/Items/" + catalogIconOrDefHint);
                if (existing != null)
                    return existing;
            }

            return ResourceIcon(catalogIconOrDefHint);
        }

        public static Sprite TierBadge(string tier) =>
            Load(PlaceholderIconRules.TierBadgeKey(tier)) ?? Load("tier_E");

        public static Sprite QuestTypeIcon(QuestType type) =>
            Load(PlaceholderIconRules.QuestTypeKey(type.ToString())) ?? Load("quest_story");

        public static string CanonicalResourceKey(string icon) =>
            PlaceholderIconRules.CanonicalResourceKey(icon);
    }
}
