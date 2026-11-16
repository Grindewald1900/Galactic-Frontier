using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Display-only head-and-shoulders crop of full-body card portraits for small avatars.
    /// Uses RawImage.uvRect on the sprite's texture; the source images are never modified.
    /// Falls back to a plain icon when the sprite cannot be addressed by rect (tight-packed atlas).
    /// </summary>
    public static class GfPortraitCrop
    {
        public static Graphic CreateBust(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            if (!TryBustUv(sprite, out Rect uv))
                return NexusUiFactory.CreateIcon(parent, name, sprite, position, size, Color.white);

            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;

            var raw = go.GetComponent<RawImage>();
            raw.texture = sprite.texture;
            raw.uvRect = uv;
            raw.color = Color.white;
            raw.raycastTarget = false;
            return raw;
        }

        public static bool TryBustUv(Sprite sprite, out Rect uv)
        {
            uv = new Rect(0f, 0f, 1f, 1f);
            if (sprite == null || sprite.texture == null)
                return false;
            if (sprite.packed && (sprite.packingMode == SpritePackingMode.Tight
                                  || sprite.packingRotation != SpritePackingRotation.None))
                return false;

            Rect r = sprite.textureRect;
            CardReadabilityRules.PortraitBustUv(
                sprite.texture.width, sprite.texture.height, r.x, r.y, r.width, r.height,
                out float u, out float v, out float uw, out float vh);
            uv = new Rect(u, v, uw, vh);
            return true;
        }
    }
}
