using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Shared horizontal big-avatar deck slot used by the Bridge deck strip and the Formation bottom
    /// slots (design Page a3e0a58f, Yi decision 3). Horizontal box: circular 64 px bust on the left,
    /// tier badge bottom-right of the avatar, name (16 bold), Lv (cyan) and a position-label chip on the
    /// right. Selected = gold outline + 3 px gold left bar; empty = "+" and the empty label.
    /// Returns the root box; callers attach Button / DeckSlotDragDrop / tutorial anchors to it.
    /// </summary>
    internal static class GfDeckSlotView
    {
        public const float Height = DeckSlotLayoutRules.SlotHeight;

        public static GameObject Create(
            Transform parent,
            string name,
            Vector2 position,
            float width,
            CardEntity occupant,
            string positionLabel,
            bool selected,
            string emptyLabel)
        {
            const float h = Height;
            Color outline = selected
                ? NexusTheme.Gold
                : occupant != null
                    ? NexusTheme.WithAlpha(NexusTheme.Cyan, 0.28f)
                    : NexusTheme.Border;
            var slot = NexusUiFactory.CreateBox(
                parent, name, position, new Vector2(width, h),
                occupant != null
                    ? NexusTheme.SurfaceRaised
                    : NexusTheme.WithAlpha(NexusTheme.SurfaceRaised, 0.45f),
                outline);
            if (selected)
            {
                NexusUiFactory.CreateBox(
                    slot.transform, "SelectedBar",
                    new Vector2(0f, 0f), new Vector2(3f, h),
                    NexusTheme.Gold);
            }

            const float avatar = DeckSlotLayoutRules.Avatar;
            float ax = NexusTheme.SpaceMd;
            float ay = (h - avatar) * 0.5f;

            // Position chip on the bottom row, right side, so the name keeps the full text width.
            const float chipW = 44f;
            if (occupant != null)
            {
                CreateCircleAvatar(slot.transform, occupant, new Vector2(ax, ay), avatar);
                var badge = NexusCardVisual.TierBadgeSprite(occupant);
                if (badge != null)
                {
                    const float b = DeckSlotLayoutRules.TierBadge;
                    NexusUiFactory.CreateIcon(
                        slot.transform, "TierBadge", badge,
                        new Vector2(ax + avatar - b + 4f, ay + avatar - b + 4f), new Vector2(b, b), Color.white);
                }

                float tx = ax + avatar + NexusTheme.SpaceMd;
                float tw = Mathf.Max(40f, width - tx - NexusTheme.SpaceSm);
                string display = string.IsNullOrEmpty(occupant.cardName)
                    ? occupant.characterName.ToString()
                    : occupant.cardName;
                var nameText = NexusUiFactory.CreateText(
                    slot.transform, "Name", display,
                    new Vector2(tx, 12f), new Vector2(tw, 26f), 16f, NexusTheme.Text,
                    TextAlignmentOptions.Left, FontStyles.Bold);
                nameText.overflowMode = TextOverflowModes.Ellipsis;
                NexusUiFactory.CreateText(
                    slot.transform, "Level",
                    $"{UiText.LevelAbbrev}{occupant.Level}",
                    new Vector2(tx, 44f), new Vector2(Mathf.Max(30f, tw - chipW - 6f), 24f), 13f, NexusTheme.Cyan);
                var chip = NexusUiFactory.CreateBox(
                    slot.transform, "PositionChip",
                    new Vector2(width - chipW - NexusTheme.SpaceSm, 45f), new Vector2(chipW, 20f),
                    NexusTheme.WithAlpha(NexusTheme.Cyan, 0.12f));
                NexusUiFactory.CreateText(
                    chip.transform, "Label", positionLabel ?? "",
                    Vector2.zero, new Vector2(chipW, 20f), 11f, NexusTheme.Cyan, TextAlignmentOptions.Center);
            }
            else
            {
                var ring = NexusUiFactory.CreateIcon(
                    slot.transform, "EmptyRing", NexusCardVisual.UiIcon("circle"),
                    new Vector2(ax, ay), new Vector2(avatar, avatar),
                    NexusTheme.WithAlpha(NexusTheme.Cyan, 0.10f));
                NexusUiFactory.CreateText(
                    ring.transform, "Plus", "+",
                    Vector2.zero, new Vector2(avatar, avatar), 28f, NexusTheme.Cyan,
                    TextAlignmentOptions.Center);

                float tx = ax + avatar + NexusTheme.SpaceMd;
                float tw = Mathf.Max(40f, width - tx - NexusTheme.SpaceSm);
                var empty = NexusUiFactory.CreateText(
                    slot.transform, "Empty", emptyLabel ?? "",
                    new Vector2(tx, 22f), new Vector2(tw, 24f), 13f, NexusTheme.DimText,
                    TextAlignmentOptions.Left);
                empty.overflowMode = TextOverflowModes.Ellipsis;
                NexusUiFactory.CreateText(
                    slot.transform, "EmptyHint", positionLabel ?? "",
                    new Vector2(tx, 46f), new Vector2(tw, 18f), 11f, NexusTheme.MutedText);
            }

            return slot;
        }

        /// <summary>Circular bust: circle sprite as stencil Mask, dedicated bust sprite (or uv crop fallback).</summary>
        private static void CreateCircleAvatar(Transform parent, CardEntity occupant, Vector2 position, float size)
        {
            Sprite circle = NexusCardVisual.UiIcon("circle");
            var maskGo = NexusUiFactory.CreateBox(
                parent, "Avatar", position, new Vector2(size, size), Color.white);
            var maskImage = maskGo.GetComponent<Image>();
            if (circle != null)
            {
                maskImage.sprite = circle;
                var mask = maskGo.AddComponent<Mask>();
                mask.showMaskGraphic = false;
            }
            else
            {
                maskImage.color = new Color(1f, 1f, 1f, 0f);
            }
            // Rim behind the portrait.
            var rim = NexusUiFactory.CreateIcon(
                parent, "AvatarRim", circle,
                new Vector2(position.x - 2f, position.y - 2f), new Vector2(size + 4f, size + 4f),
                NexusTheme.WithAlpha(NexusTheme.Cyan, 0.35f));
            rim.transform.SetSiblingIndex(maskGo.transform.GetSiblingIndex());

            var bust = GfPortraitCrop.CreateBust(
                maskGo.transform, "Bust",
                NexusCardVisual.CharacterSprite(occupant),
                Vector2.zero, new Vector2(size, size));
            var rect = bust.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
