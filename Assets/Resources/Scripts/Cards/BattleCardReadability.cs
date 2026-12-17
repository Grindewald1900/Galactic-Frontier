using Assets.Resources.Scripts.Economy.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.Cards
{
    /// <summary>
    /// Battle-only presentation for <see cref="Card"/>: light outlined name, thicker HP/energy bars
    /// drawn on a nested canvas above hit VFX, a "current/max" HP number on the health bar, and the
    /// shared / boss HP bar look (<see cref="UI.Nexus.GfBattleHpBar"/>).
    /// Runtime-only; CardBase.prefab is untouched so collection screens keep their layout.
    /// </summary>
    public static class BattleCardReadability
    {
        const string HpLabelName = "HpValue";
        static readonly Color NameColor = new Color(0.97f, 0.96f, 0.90f, 1f);
        static readonly Color32 OutlineColor = new Color32(0, 0, 0, 235);

        public static void Apply(Card card)
        {
            if (card == null)
                return;
            StyleName(card.nameText);
            var hp = BarRect(card.healthBarBackground);
            var energy = BarRect(card.energyBarBackground);
            Resize(hp, CardReadabilityRules.BarWidth, CardReadabilityRules.HealthBarHeight,
                CardReadabilityRules.HealthBarCenterY);
            Resize(energy, CardReadabilityRules.BarWidth, CardReadabilityRules.EnergyBarHeight,
                CardReadabilityRules.EnergyBarCenterY);
            LiftAboveVfx(hp, card);
            LiftAboveVfx(energy, card);
            EnsureHpLabel(hp);
            // Shared HP green (allies + normal enemies) or the boss bar (BattleHpBarRules).
            UI.Nexus.GfBattleHpBar.Apply(card);
            RefreshHp(card);
        }

        /// <summary>Updates the HP number; call wherever the health fill changes.</summary>
        public static void RefreshHp(Card card)
        {
            if (card == null || card.cardEntity == null)
                return;
            var hp = BarRect(card.healthBarBackground);
            if (hp == null)
                return;
            var label = hp.Find(HpLabelName);
            if (label == null)
                return;
            var text = label.GetComponent<TextMeshProUGUI>();
            if (text != null)
                text.text = CardReadabilityRules.HpLabel(card.currentHealth, card.cardEntity.Health);
        }

        static RectTransform BarRect(GameObject go)
        {
            return go != null ? go.transform as RectTransform : null;
        }

        static void StyleName(TextMeshProUGUI text)
        {
            if (text == null)
                return;
            text.color = NameColor;
            text.fontStyle |= FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = CardReadabilityRules.NameFontMin;
            text.fontSizeMax = CardReadabilityRules.NameFontMax;
            text.alignment = TextAlignmentOptions.Center;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = text.rectTransform;
            rt.sizeDelta = new Vector2(CardReadabilityRules.NameWidth, CardReadabilityRules.NameHeight);
            rt.anchoredPosition = new Vector2(CardReadabilityRules.NameOffsetX, rt.anchoredPosition.y);
            text.outlineColor = OutlineColor;
            text.outlineWidth = CardReadabilityRules.NameOutlineWidth;
        }

        static void Resize(RectTransform rt, float width, float height, float centerY)
        {
            if (rt == null)
                return;
            rt.sizeDelta = new Vector2(width, height);
            if (Mathf.Approximately(rt.anchorMin.y, rt.anchorMax.y))
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, centerY + (rt.pivot.y - 0.5f) * height);
        }

        static void LiftAboveVfx(RectTransform rt, Card card)
        {
            if (rt == null)
                return;
            Canvas parentCanvas = card.transform.parent != null
                ? card.transform.parent.GetComponentInParent<Canvas>()
                : null;
            Canvas root = parentCanvas != null ? parentCanvas.rootCanvas : null;
            var canvas = rt.GetComponent<Canvas>();
            if (canvas == null)
                canvas = rt.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerID = root != null ? root.sortingLayerID : 0;
            canvas.sortingOrder = (root != null ? root.sortingOrder : 0) + CardReadabilityRules.BarSortingOffset;
        }

        static void EnsureHpLabel(RectTransform hp)
        {
            if (hp == null || hp.Find(HpLabelName) != null)
                return;
            var go = new GameObject(HpLabelName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(hp, false);
            go.transform.SetAsLastSibling();
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var text = go.GetComponent<TextMeshProUGUI>();
            var font = UI.Nexus.NexusUiFactory.GetRuntimeFont();
            if (font != null)
                text.font = font;
            text.fontSize = CardReadabilityRules.HpLabelFontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.outlineColor = OutlineColor;
            text.outlineWidth = 0.25f;
        }
    }
}
