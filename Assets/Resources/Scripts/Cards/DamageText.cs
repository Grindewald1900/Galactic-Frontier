using UnityEngine;
using TMPro;
using LitMotion;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.UI.Nexus;

namespace Assets.Resources.Scripts.Cards
{
    /// <summary>
    /// One pooled damage number on a card. Pops start above the card top (staggered per DamageInfo index),
    /// rise and fade from the card's rest slot; white with a dark outline, crit yellow, heal green.
    /// Timings come from <see cref="GfUiMotionTheme"/> (DamagePopSeconds / DamagePopStartScale).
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
        private MotionHandle motion;
        private bool completing;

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
            index = DamageNumberRules.IndexFromName(name);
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

        /// <summary>
        /// Rise + fade measured from the card's rest slot each frame, so the number stays over its card
        /// when the card flies to attack or the board re-lays out (log drawer, window resize).
        /// </summary>
        private void PlayDamageAnimation()
        {
            if (motion.IsActive())
                motion.Cancel();
            var theme = GfUiMotion.Theme;
            float seconds = theme != null && theme.DamagePopSeconds > 0f ? theme.DamagePopSeconds : 0.8f;
            float startScale = (theme != null ? theme.DamagePopStartScale : 1.2f) * Mathf.Max(1f, criticalScaleMultiplier);
            var card = GetComponentInParent<Card>();
            Vector3 rest = transform.localPosition;
            var color = textMesh.color;
            color.a = 1f;
            textMesh.color = color;
            Place(card, rest, 0f, startScale);

            motion = LMotion.Create(0f, 1f, seconds)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (this == null)
                        return;
                    completing = true;
                    gameObject.SetActive(false);
                    completing = false;
                })
                .Bind(progress =>
                {
                    if (this == null || textMesh == null)
                        return;
                    Place(card, rest, progress, startScale);
                    var c = textMesh.color;
                    c.a = DamageNumberRules.FadeAlpha(progress);
                    textMesh.color = c;
                }).AddTo(gameObject);
        }

        private void Place(Card card, Vector3 rest, float progress, float startScale)
        {
            float eased = 1f - (1f - progress) * (1f - progress);
            var local = rest + Vector3.up * (DamageNumberRules.RiseUnits * eased);
            if (card != null)
                transform.position = card.RestWorldPoint(local);
            else
                transform.localPosition = local;
            transform.localScale = originalScale * Mathf.Lerp(startScale, 1f, eased);
        }

        void OnDisable()
        {
            if (!completing && motion.IsActive())
                motion.Cancel();
        }
    }
}
