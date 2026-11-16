using UnityEngine;
using TMPro;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.UI.Nexus;

namespace Assets.Resources.Scripts.Cards
{
    /// <summary>
    /// One pooled damage number on a card. Pops start above the card top (staggered per DamageInfo index),
    /// rise and fade via <see cref="GfUiMotion.DamagePop"/>; white with a dark outline, crit yellow, heal green.
    /// Positions are card-local so the number follows the card when the battle board moves or scales.
    /// </summary>
    public class DamageText : MonoBehaviour
    {
        public TextMeshProUGUI textMesh;
        public float floatSpeed = 1f;
        public float duration = 1f;
        public float fadeSpeed = 2f;
        private Vector3 originalScale;
        private float criticalScaleMultiplier = 3f;
        private int index;
        private bool styled;

        void Start()
        {
            if (textMesh == null)
            {
                textMesh = GetComponentInChildren<TextMeshProUGUI>();
            }
            originalScale = transform.localScale;
            index = DamageNumberRules.IndexFromName(name);
            gameObject.SetActive(false);
        }

        public void SetDamageText(string damageText, Color textColor, float scale = 1f)
        {
            gameObject.SetActive(true);
            if (originalScale.sqrMagnitude < 0.0001f)
                originalScale = Vector3.one;
            transform.localPosition = RestLocalPosition();
            transform.localScale = originalScale;
            transform.SetAsLastSibling();
            criticalScaleMultiplier = scale;

            if (textMesh != null)
            {
                ApplyStyle();
                textMesh.color = textColor;
                textMesh.text = damageText;
                PlayDamageAnimation();
            }
        }

        private Vector3 RestLocalPosition()
        {
            var card = transform.parent as RectTransform;
            float height = card != null && card.rect.height > 1f ? card.rect.height : BattleLayoutRules.CardHeight;
            DamageNumberRules.StartOffset(index, height, out float x, out float y);
            return new Vector3(x, y, 0f);
        }

        private void ApplyStyle()
        {
            if (styled || textMesh == null)
                return;
            styled = true;
            textMesh.raycastTarget = false;
            textMesh.fontStyle |= FontStyles.Bold;
            if (ColorUtility.TryParseHtmlString(DamageNumberRules.OutlineHex, out var outline))
            {
                textMesh.outlineColor = outline;
                textMesh.outlineWidth = DamageNumberRules.OutlineWidth;
            }
        }

        private void PlayDamageAnimation()
        {
            var popScale = originalScale * Mathf.Max(1f, criticalScaleMultiplier);
            transform.localScale = popScale;
            // Anchor to the card's rest pose: a hit landing mid attack-flight still pops over the card's slot.
            var card = GetComponentInParent<Card>();
            var restWorld = card != null
                ? card.RestWorldPoint(transform.localPosition)
                : transform.position;
            GfUiMotion.DamagePop(transform, textMesh, restWorld, originalScale);
        }
    }
}
