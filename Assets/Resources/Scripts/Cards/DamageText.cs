using UnityEngine;
using TMPro;
using Assets.Resources.Scripts.UI.Nexus;

namespace Assets.Resources.Scripts.Cards
{
    public class DamageText : MonoBehaviour
    {
        public TextMeshProUGUI textMesh;
        public float floatSpeed = 1f;
        public float duration = 1f;
        public float fadeSpeed = 2f;
        private Vector3 originalPosition;
        private Vector3 originalScale;
        private float criticalScaleMultiplier = 3f;

        void Start()
        {
            if (textMesh == null)
            {
                textMesh = GetComponentInChildren<TextMeshProUGUI>();
            }
            originalPosition = transform.position;
            originalScale = transform.localScale;
            gameObject.SetActive(false);
        }

        public void SetDamageText(string damageText, Color textColor, float scale = 1f)
        {
            gameObject.SetActive(true);
            transform.position = originalPosition;
            textMesh.color = textColor;
            transform.localScale = originalScale;
            criticalScaleMultiplier = scale;

            if (textMesh != null)
            {
                textMesh.text = damageText;
                PlayDamageAnimation();
            }
        }

        private void PlayDamageAnimation()
        {
            var popScale = originalScale * Mathf.Max(1f, criticalScaleMultiplier * 0.35f + 0.65f);
            transform.localScale = popScale;
            GfUiMotion.DamagePop(transform, textMesh, originalPosition, originalScale);
        }
    }
}
